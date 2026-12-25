#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace GemTD.EditorTools
{
	/// <summary>
	/// Turns the 2D template this project started from into one that draws the 3D game: a 3D renderer beside
	/// the 2D one, picture quality that suits phones, the app's name, and the game's scene first in the build.
	/// Runs by itself the first time the project is opened with a new Version, then never again, so whatever
	/// is changed by hand afterwards stays changed. The menu item runs it at any time; running it twice
	/// changes nothing the second time.
	/// </summary>
	public static class ProjectSetup
	{
		/// <summary>Raise it when the steps below change and everyone should get them once.</summary>
		const int Version = 1;
		// Beside the settings it speaks for, and in git, so a second machine doesn't do it all over.
		const string Stamp = "ProjectSettings/GemTDSetup.txt";

		const string UrpPackage = "Packages/com.unity.render-pipelines.universal";
		const string RendererPath = "Assets/Settings/Renderer3D.asset", ScenePath = "Assets/Scenes/Game.unity";

		[InitializeOnLoadMethod]
		static void WhenLoaded()
		{
			// A build server should build what's in git, not edit it. It can call Run itself.
			if (!Application.isBatchMode && DoneVersion() < Version) EditorApplication.delayCall += RunWhenIdle;
		}

		static void RunWhenIdle()
		{
			if (DoneVersion() >= Version) return;
			if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				EditorApplication.delayCall += RunWhenIdle;
				return;
			}
			Run();
		}

		static int DoneVersion() => File.Exists(Stamp) && int.TryParse(File.ReadAllText(Stamp).Trim(), out int done) ? done : 0;

		[MenuItem("Tools/GemTD/Set Up Project")]
		public static void Run()
		{
			List<string> done = new(), problems = new();
			// Each on its own: one that fails shouldn't take the rest with it.
			Try("3D renderer", () => SetUpRenderer(done, problems));
			Try("Fog", () => KeepFog(done));
			Try("App name", () => NameApp(done));
			Try("App icon", () => SetIcon(done, problems));
			Try("Build list", () => PutSceneFirst(done, problems));
			Try("Models", () => ReimportGreyModels(done));
			AssetDatabase.SaveAssets();
			// Left unstamped if something went wrong, so that it's tried again next time.
			if (problems.Count == 0) File.WriteAllText(Stamp, Version + "\n");

			string report = done.Count > 0 ? "Gem TD project setup: " + string.Join("; ", done) + "." : "Gem TD project setup: everything was already in place.";
			if (problems.Count == 0) Debug.Log(report);
			else Debug.LogWarning(report + "\nStill to do: " + string.Join("; ", problems) + ".\nRun it again from Tools > GemTD > Set Up Project.");

			void Try(string what, Action step)
			{
				try
				{
					step();
				}
				catch (Exception e)
				{
					problems.Add($"{what} ({e.Message})");
					Debug.LogException(e);
				}
			}
		}

		#region Renderer

		static void SetUpRenderer(List<string> done, List<string> problems)
		{
			if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset pipeline)
			{
				problems.Add("no URP asset is set in Project Settings > Graphics");
				return;
			}

			UniversalRendererData renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
			if (renderer == null)
			{
				renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
				renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UrpPackage + "/Runtime/Data/PostProcessData.asset");
				renderer.renderingMode = RenderingMode.Forward; // One sun and a few vertex-lit lamps: cheaper than Forward+ on a phone.
				AssetDatabase.CreateAsset(renderer, RendererPath);
				ResourceReloader.ReloadAllNullIn(renderer, UrpPackage);
				EditorUtility.SetDirty(renderer);
				done.Add("made a 3D renderer");
			}

			// The renderer list and several of the settings have no public setter.
			SerializedObject settings = new SerializedObject(pipeline);
			SerializedProperty renderers = Property(settings, "m_RendererDataList");
			int index = IndexOf(renderers, renderer);
			if (index < 0)
			{
				index = renderers.arraySize;
				// Growing the array copies its last entry, which is why the new one is set right after.
				renderers.arraySize = index + 1;
				renderers.GetArrayElementAtIndex(index).objectReferenceValue = renderer;
			}
			Property(settings, "m_DefaultRendererIndex").intValue = index;

			Property(settings, "m_SupportsHDR").boolValue = true; // Bloom needs values above 1.
			Property(settings, "m_MSAA").intValue = 4; // Hard, chunky edges are the look, and phones resolve this in tile memory.
			Property(settings, "m_RenderScale").floatValue = 1;
			Property(settings, "m_RequireDepthTexture").boolValue = false;
			Property(settings, "m_RequireOpaqueTexture").boolValue = false;

			Property(settings, "m_MainLightRenderingMode").intValue = (int)LightRenderingMode.PerPixel;
			Property(settings, "m_MainLightShadowsSupported").boolValue = true;
			Property(settings, "m_MainLightShadowmapResolution").intValue = 2048;
			Property(settings, "m_ShadowDistance").floatValue = 70; // The far corner of the board from an upright phone's camera. A build tightens it: see SceneMood.Measure.
			Property(settings, "m_ShadowCascadeCount").intValue = 1;
			Property(settings, "m_SoftShadowsSupported").boolValue = true;
			Property(settings, "m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Low;
			Property(settings, "m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.PerVertex; // As GemTD.hlsl lights them.
			Property(settings, "m_AdditionalLightShadowsSupported").boolValue = false;

			if (!settings.ApplyModifiedPropertiesWithoutUndo()) return;
			EditorUtility.SetDirty(pipeline);
			done.Add($"set '{pipeline.name}' to the 3D renderer, with 4x MSAA, HDR and soft shadows");
		}

		/// <summary>Left on Automatic, a build drops the shader variants for any fog the scenes don't have switched on, and ours is switched on in code: there would be fog in the Editor and none on the phone.</summary>
		static void KeepFog(List<string> done)
		{
			const int Automatic = 0, Custom = 1;
			SerializedObject settings = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
			SerializedProperty stripping = Property(settings, "m_FogStripping");
			if (stripping.intValue != Automatic && Property(settings, "m_FogKeepExp2").boolValue) return;
			stripping.intValue = Custom;
			Property(settings, "m_FogKeepExp2").boolValue = true;
			settings.ApplyModifiedPropertiesWithoutUndo();
			done.Add("kept fog in builds");
		}

		static int IndexOf(SerializedProperty list, Object item)
		{
			for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == item) return i;
			return -1;
		}

		static SerializedProperty Property(SerializedObject settings, string name) =>
			settings.FindProperty(name) ?? throw new MissingFieldException($"'{settings.targetObject.name}' no longer has '{name}'");

		#endregion Renderer

		#region Player and build

		static void NameApp(List<string> done)
		{
			// Only over the template's own names. An identifier can't be changed once the app is in a store, so one that's been chosen is never touched.
			if (PlayerSettings.companyName == "DefaultCompany")
			{
				PlayerSettings.companyName = "Gem Incremental";
				done.Add("set the company name");
			}
			if (string.IsNullOrWhiteSpace(PlayerSettings.productName) || PlayerSettings.productName == "2D-URP" || PlayerSettings.productName == "My project")
			{
				PlayerSettings.productName = "Gem Incremental TD";
				done.Add("set the app name");
			}
			foreach (NamedBuildTarget target in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS })
			{
				string id = PlayerSettings.GetApplicationIdentifier(target);
				if (!string.IsNullOrEmpty(id) && id.IndexOf("DefaultCompany", StringComparison.OrdinalIgnoreCase) < 0) continue;
				PlayerSettings.SetApplicationIdentifier(target, "com.gemincremental.td");
				done.Add($"set the {target.TargetName} identifier");
			}
		}

		/// <summary>The default icon, for every platform that has none of its own. Android's layered one is in Assets/AppIcon, for Player Settings > Icon > Adaptive.</summary>
		static void SetIcon(List<string> done, List<string> problems)
		{
			if (PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).Any(each => each != null)) return;
			Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Splash/app_icon.png");
			if (icon == null) { problems.Add("app icon (Assets/Resources/Splash/app_icon.png is missing)"); return; }
			PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
			done.Add("set the app icon");
		}

		static void PutSceneFirst(List<string> done, List<string> problems)
		{
			if (!File.Exists(ScenePath))
			{
				problems.Add($"{ScenePath} isn't there to put first in the build list");
				return;
			}
			List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
			if (scenes.Count > 0 && scenes[0].path == ScenePath && scenes[0].enabled) return;
			scenes.RemoveAll(scene => scene.path == ScenePath);
			scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
			EditorBuildSettings.scenes = scenes.ToArray();
			done.Add("put Game.unity first in the build list");
		}

		#endregion Player and build

		#region Models

		static IEnumerable<string> Models() =>
			AssetDatabase.IsValidFolder("Assets/Resources/Art")
				? AssetDatabase.FindAssets("t:Model", new[] { "Assets/Resources/Art" }).Select(AssetDatabase.GUIDToAssetPath)
				: Enumerable.Empty<string>();

		static bool WearsOurs(string path)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
			return model == null || model.GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials)
				.All(material => material != null && AssetDatabase.GetAssetPath(material).StartsWith(ArtImport.MaterialFolder));
		}

		/// <summary>On the very first import a model may come in before the materials it wants. A second go puts that right.</summary>
		static void ReimportGreyModels(List<string> done)
		{
			List<string> grey = Models().Where(path => !WearsOurs(path)).ToList();
			if (grey.Count == 0) return;
			AssetDatabase.StartAssetEditing();
			try
			{
				foreach (string path in grey) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
			}
			finally
			{
				AssetDatabase.StopAssetEditing();
			}
			done.Add($"imported {grey.Count} models again to give them the shared materials");
		}

		/// <summary>The first thing to run when something looks wrong. Changes nothing.</summary>
		[MenuItem("Tools/GemTD/Check The Look")]
		public static void Check()
		{
			List<string> wrong = new();
			foreach (string name in new[] { "Toy", "Gem", "Glow", "Fx", "Sky", "Wash" })
			{
				Shader shader = VisualAssets.FindShader(name);
				if (shader == null) wrong.Add($"shader GemTD/{name} isn't in Resources/Shaders");
				else if (ShaderUtil.ShaderHasError(shader))
				{
					string first = ShaderUtil.GetShaderMessages(shader).Select(message => $"{message.message} (line {message.line})").FirstOrDefault();
					wrong.Add($"shader GemTD/{name} doesn't compile: {first}");
				}
			}
			foreach (string role in VisualAssets.Roles)
			{
				Material material = AssetDatabase.LoadAssetAtPath<Material>($"{ArtImport.MaterialFolder}{role}.mat");
				if (material == null) wrong.Add($"{ArtImport.MaterialFolder}{role}.mat is missing");
				else if (material.shader == null || !material.shader.name.StartsWith("GemTD/")) wrong.Add($"material {role} has lost its shader");
			}

			UniversalRenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
			if (pipeline == null) wrong.Add("no URP asset is set in Project Settings > Graphics");
			else
			{
				SerializedObject settings = new SerializedObject(pipeline);
				SerializedProperty list = settings.FindProperty("m_RendererDataList"), chosen = settings.FindProperty("m_DefaultRendererIndex");
				if (list == null || chosen == null || chosen.intValue >= list.arraySize || list.GetArrayElementAtIndex(chosen.intValue).objectReferenceValue is not UniversalRendererData)
					wrong.Add($"the default renderer on '{pipeline.name}' isn't a 3D one: run Tools > GemTD > Set Up Project");
			}
			if (PlayerSettings.colorSpace != ColorSpace.Linear) wrong.Add("the colour space isn't Linear (Project Settings > Player > Other Settings)");

			List<string> models = Models().ToList(), grey = models.Where(path => !WearsOurs(path)).ToList();
			if (grey.Count > 0) wrong.Add($"{grey.Count} models don't wear the shared materials, {string.Join(", ", grey.Take(5).Select(Path.GetFileNameWithoutExtension))}...: right-click Resources/Art > Reimport");
			List<string> bare = GemLibrary.All.Where(gem => !ModelLibrary.Exists($"Art/Gems/{gem.Id}")).Select(gem => gem.Id)
				.Concat(EnemyLibrary.All.Where(enemy => !ModelLibrary.Exists($"Art/Enemies/{enemy.Id}")).Select(enemy => enemy.Id)).ToList();
			if (bare.Count > 0) wrong.Add($"{bare.Count} gems or enemies have no model and show a plain shape: {string.Join(", ", bare.Take(8))}{(bare.Count > 8 ? "..." : "")}");

			if (wrong.Count == 0) Debug.Log($"Gem TD look: all in order ({models.Count} models).");
			else Debug.LogWarning("Gem TD look:\n- " + string.Join("\n- ", wrong));
		}

		#endregion Models
	}
}
#endif
