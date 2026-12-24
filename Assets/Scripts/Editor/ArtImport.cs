#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GemTD.EditorTools
{
	/// <summary>
	/// Import settings for everything under Resources/Art, Icons and Splash, set in code so that a model
	/// dropped in by a script needs no visit to the Inspector. They're set again on every import: change
	/// them here, not there. Other folders are left alone.
	/// </summary>
	public class ArtImport : AssetPostprocessor
	{
		public const string ArtFolder = "Assets/Resources/Art/", MaterialFolder = ArtFolder + "Materials/";
		const string IconFolder = "Assets/Resources/Icons/", SplashFolder = "Assets/Resources/Splash/";

		/// <summary>Raise it after changing anything below, and Unity imports the affected files again.</summary>
		public override uint GetVersion() => 1;

		bool IsArt => assetPath.StartsWith(ArtFolder);

		#region Models

		void OnPreprocessModel()
		{
			if (!IsArt) return;
			ModelImporter importer = (ModelImporter)assetImporter;

			// The Blender scripts export 1 unit = 1 tile with Unity's axes already baked in, so nothing is scaled or turned here.
			importer.globalScale = 1;
			importer.useFileScale = true;
			importer.bakeAxisConversion = false;
			// A file with one part would otherwise lose that part's name, and code looks parts up by name.
			importer.preserveHierarchy = true;

			// Everything moves in code.
			importer.importAnimation = false;
			importer.animationType = ModelImporterAnimationType.None;
			importer.importBlendShapes = false;
			importer.importConstraints = false;
			importer.importCameras = false;
			importer.importLights = false;
			importer.importVisibility = false;
			importer.addCollider = false;

			importer.importNormals = ModelImporterNormals.Import; // Flat facets and bevels are modelled on purpose.
			importer.importTangents = ModelImporterTangents.None;
			importer.importUVs = ModelImporterUVs.None; // No textures anywhere.
			importer.importVertexColors = true;
			importer.generateSecondaryUV = false;
			importer.weldVertices = true;
			importer.meshOptimizationFlags = MeshOptimizationFlags.Everything;
			importer.meshCompression = ModelImporterMeshCompression.Low; // More than that visibly bends a gem's facets.
			importer.isReadable = false;

			importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
			importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
		}

		// Diffuse colours as modelled, per renderer and in submesh order: needed for a mesh without vertex colours.
		readonly Dictionary<Renderer, List<Color>> modelled = new();

		/// <summary>Every modelled material becomes one of our five shared ones, by name. Without this, 230 models would bring several hundred materials.</summary>
		Material OnAssignMaterialModel(Material source, Renderer renderer)
		{
			if (!IsArt) return null;
			if (!modelled.TryGetValue(renderer, out List<Color> colours)) modelled[renderer] = colours = new List<Color>();
			colours.Add(source.HasProperty("_Color") || source.HasProperty("_BaseColor") ? source.color : Color.white);
			return Shared(source.name);
		}

		void OnPostprocessModel(GameObject root)
		{
			if (!IsArt) return;
			foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
			{
				// Normally done above already. Kept because not every import mode is documented to ask.
				Material[] worn = renderer.sharedMaterials;
				bool changed = false;
				for (int i = 0; i < worn.Length; i++)
				{
					if (worn[i] != null && AssetDatabase.GetAssetPath(worn[i]).StartsWith(MaterialFolder)) continue;
					Material shared = Shared(worn[i] != null ? worn[i].name : null);
					if (shared == null) continue;
					worn[i] = shared;
					changed = true;
				}
				if (changed) renderer.sharedMaterials = worn;

				MeshFilter filter = renderer.GetComponent<MeshFilter>();
				if (filter != null && filter.sharedMesh != null) ColourIfPlain(filter.sharedMesh, renderer);
			}
		}

		/// <summary>The shared materials are white, and the colour is in the mesh. A mesh that came without any gets its material's.</summary>
		void ColourIfPlain(Mesh mesh, Renderer renderer)
		{
			if (mesh.colors32.Length > 0 || !modelled.TryGetValue(renderer, out List<Color> colours)) return;
			Color[] painted = new Color[mesh.vertexCount];
			for (int i = 0; i < painted.Length; i++) painted[i] = Color.white;
			for (int part = 0; part < mesh.subMeshCount && part < colours.Count; part++)
			{
				foreach (int corner in mesh.GetIndices(part)) painted[corner] = colours[part];
			}
			mesh.colors = painted;
		}

		Material Shared(string name)
		{
			string path = MaterialFolder + VisualAssets.RoleOf(name) + ".mat";
			if (!File.Exists(path)) return null;
			// If the material hasn't been imported yet this brings the model round again once it has.
			context.DependsOnArtifact(path);
			return AssetDatabase.LoadAssetAtPath<Material>(path);
		}

		#endregion Models

		#region Pictures

		void OnPreprocessTexture()
		{
			bool icon = assetPath.StartsWith(IconFolder), splash = assetPath.StartsWith(SplashFolder);
			if (!icon && !splash) return;
			TextureImporter importer = (TextureImporter)assetImporter;

			// A sprite can be loaded as a Sprite or as a Texture2D, so either way of asking for it works.
			importer.textureType = TextureImporterType.Sprite;
			importer.spriteImportMode = SpriteImportMode.Single;
			TextureImporterSettings settings = new TextureImporterSettings();
			importer.ReadTextureSettings(settings);
			settings.spriteMeshType = SpriteMeshType.FullRect;
			settings.spriteGenerateFallbackPhysicsShape = false;
			importer.SetTextureSettings(settings);

			importer.sRGBTexture = true;
			importer.isReadable = false;
			importer.wrapMode = TextureWrapMode.Clamp;
			importer.filterMode = icon ? FilterMode.Trilinear : FilterMode.Bilinear;
			importer.npotScale = TextureImporterNPOTScale.None;
			importer.alphaSource = icon ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
			importer.alphaIsTransparency = icon;
			// Icons are drawn anywhere from 32 to 256 pixels wide; splash art always fills the screen.
			importer.mipmapEnabled = icon;
			importer.maxTextureSize = icon ? 256 : 2048;
			importer.textureCompression = icon ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
		}

		#endregion Pictures
	}
}
#endif
