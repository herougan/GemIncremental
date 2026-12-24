using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GemTD
{
	/// <summary>The light, air and colour of a place.</summary>
	public struct Mood
	{
		public Color SkyTop, SkyHorizon, SkyGround;
		/// <summary>Light from above, from the sides and off the ground.</summary>
		public Color AmbientSky, AmbientSide, AmbientGround;
		public Color Sun;
		public float SunStrength;
		/// <summary>Degrees: how high it stands, and from which side it comes.</summary>
		public float SunHeight, SunSide;
		public Color Fog;
		public float FogStart, FogEnd;
		/// <summary>-100 to 100, like the post-processing they end up in.</summary>
		public float Saturation, Contrast;
		public float Bloom, Vignette;
		/// <summary>What drifts about in the air, and how much of it; 0 for nothing.</summary>
		public FxKind Air;
		public Color AirColor;
		public float AirPerSecond;

		public static Mood Lerp(in Mood a, in Mood b, float t) => new Mood
		{
			SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t),
			SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t),
			SkyGround = Color.Lerp(a.SkyGround, b.SkyGround, t),
			AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
			AmbientSide = Color.Lerp(a.AmbientSide, b.AmbientSide, t),
			AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
			Sun = Color.Lerp(a.Sun, b.Sun, t),
			SunStrength = Mathf.Lerp(a.SunStrength, b.SunStrength, t),
			SunHeight = Mathf.Lerp(a.SunHeight, b.SunHeight, t),
			SunSide = Mathf.LerpAngle(a.SunSide, b.SunSide, t),
			Fog = Color.Lerp(a.Fog, b.Fog, t),
			FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t),
			FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t),
			Saturation = Mathf.Lerp(a.Saturation, b.Saturation, t),
			Contrast = Mathf.Lerp(a.Contrast, b.Contrast, t),
			Bloom = Mathf.Lerp(a.Bloom, b.Bloom, t),
			Vignette = Mathf.Lerp(a.Vignette, b.Vignette, t),
			// What's in the air can't be half one thing and half another.
			Air = b.Air,
			AirColor = b.AirColor,
			AirPerSecond = b.AirPerSecond,
		};
	}

	/// <summary>Holds the scene to a zone's mood and moves it smoothly to the next one. Uses the scene's own sun if it has one, and adds what's missing.</summary>
	public class SceneMood
	{
		const float ChangeSeconds = 2.5f, WashedSaturation = -45;

		readonly Transform parent;
		Mood from, to, now;
		float progress = 1;
		bool entered, wasWashed, dressed;
		float washed, airDue;

		Material sky;
		Light sun;
		Volume volume;
		Bloom bloom;
		Vignette vignette;
		ColorAdjustments grade;
		Camera camera;

		public SceneMood(Transform parent) => this.parent = parent;

		public Mood Now => now;
		public bool Changing => progress < 1;
		public string Zone { get; private set; }

		public void Enter(string zone, bool instantly)
		{
			Zone = zone;
			from = now;
			to = Moods.Of(zone);
			progress = instantly || !entered ? 1 : 0;
			entered = true;
			if (progress < 1) return;
			now = to;
			Apply();
		}

		public void Tick(float dt, bool frozen)
		{
			if (!entered) return;
			// A scene reload, or a camera made after us, needs dressing again.
			if (camera == null || sun == null) dressed = false;
			if (!dressed) Dress();

			washed = Mathf.MoveTowards(washed, frozen ? 1 : 0, dt / 0.35f);
			bool moving = progress < 1;
			if (moving)
			{
				progress = Mathf.Min(1, progress + dt / ChangeSeconds);
				now = Mood.Lerp(from, to, Mathf.SmoothStep(0, 1, progress));
			}
			if (moving || washed > 0 || wasWashed) Apply();
			wasWashed = washed > 0;
			if (!frozen) Drift(dt);
		}

		void Dress()
		{
			dressed = true;
			if (sun == null) sun = RenderSettings.sun != null ? RenderSettings.sun : Object.FindAnyObjectByType<Light>();
			if (sun == null || sun.type != LightType.Directional)
			{
				GameObject holder = new GameObject("Sun");
				holder.transform.SetParent(parent, false);
				sun = holder.AddComponent<Light>();
				sun.type = LightType.Directional;
			}
			RenderSettings.sun = sun;

			if (sky == null) sky = VisualAssets.New("Sky");
			if (sky != null) RenderSettings.skybox = sky;
			if (volume == null) MakeVolume();
			camera = Camera.main;
			ApplyQuality();
			Apply();
		}

		void MakeVolume()
		{
			GameObject holder = new GameObject("Mood volume");
			holder.transform.SetParent(parent, false);
			volume = holder.AddComponent<Volume>();
			volume.isGlobal = true;
			volume.priority = 10; // Over the project's default profile.
			VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
			volume.sharedProfile = profile;

			Tonemapping tones = profile.Add<Tonemapping>();
			tones.mode.Override(TonemappingMode.Neutral); // Keeps the palette's hues; ACES would push the reds and yellows about.
			bloom = profile.Add<Bloom>();
			bloom.threshold.Override(1);
			bloom.scatter.Override(0.6f);
			bloom.maxIterations.Override(4);
			vignette = profile.Add<Vignette>();
			vignette.smoothness.Override(0.5f);
			grade = profile.Add<ColorAdjustments>();
		}

		/// <summary>After the player changes the picture quality.</summary>
		public void ApplyQuality()
		{
			bool post = VisualSettings.PostProcessing;
			if (volume != null) volume.enabled = post;
			if (sun != null) sun.shadows = VisualSettings.SoftShadows ? LightShadows.Soft : LightShadows.Hard;
			if (camera != null)
			{
				camera.clearFlags = sky != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
				camera.allowMSAA = VisualSettings.Quality != VisualQuality.Low;
				UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
				if (data != null) data.renderPostProcessing = post;
			}
#if !UNITY_EDITOR
			// On the pipeline asset itself, which only a build may touch: in the Editor this would be saved into the project.
			if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
				pipeline.renderScale = VisualSettings.Quality == VisualQuality.Low ? 0.8f : 1;
#endif
		}

		void Apply()
		{
			if (!dressed) return;
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = now.AmbientSky;
			RenderSettings.ambientEquatorColor = now.AmbientSide;
			RenderSettings.ambientGroundColor = now.AmbientGround;
			RenderSettings.fog = now.FogEnd > now.FogStart;
			RenderSettings.fogMode = FogMode.Linear;
			RenderSettings.fogColor = now.Fog;
			RenderSettings.fogStartDistance = now.FogStart;
			RenderSettings.fogEndDistance = now.FogEnd;

			Quaternion aim = Quaternion.Euler(now.SunHeight, now.SunSide, 0);
			sun.transform.rotation = aim;
			sun.color = now.Sun;
			sun.intensity = now.SunStrength;
			sun.shadowStrength = 0.85f;

			if (sky != null)
			{
				sky.SetColor("_Top", now.SkyTop);
				sky.SetColor("_Horizon", now.SkyHorizon);
				sky.SetColor("_Ground", now.SkyGround);
				sky.SetColor("_Sun", now.Sun * 0.3f);
				Vector3 towardsSun = aim * new Vector3(0, 0, -1);
				sky.SetVector("_SunDirection", new Vector4(towardsSun.x, towardsSun.y, towardsSun.z, 0));
			}
			if (camera != null) camera.backgroundColor = now.SkyHorizon;

			if (volume == null) return;
			bloom.intensity.Override(now.Bloom);
			vignette.intensity.Override(now.Vignette);
			// Frozen time drains the colour a little and leaves it cold.
			grade.saturation.Override(Mathf.Lerp(now.Saturation, WashedSaturation, washed));
			grade.contrast.Override(now.Contrast);
			grade.colorFilter.Override(Color.Lerp(Color.white, ElementStyle.Hex(0xCDE4FF), washed));
		}

		/// <summary>Pollen, snow, embers: a few specks at a time, drifting where the camera is looking.</summary>
		void Drift(float dt)
		{
			if (now.AirPerSecond <= 0 || camera == null || !Effects.Live || VisualSettings.ReducedMotion || VisualSettings.Quality == VisualQuality.Low) return;
			airDue += now.AirPerSecond * dt;
			if (airDue < 1) return;
			int count = (int)airDue;
			airDue -= count;
			Vector3 view = camera.transform.rotation * new Vector3(0, 0, 1), eye = camera.transform.position;
			// Where the view meets the floor; a camera that never meets it is looking at something else.
			if (view.y > -0.05f || eye.y <= 0) return;
			Vector3 middle = eye + view * (eye.y / -view.y);
			bool falls = now.Air == FxKind.Leaf || now.Air == FxKind.Drop;
			Visuals.Live.Particles.Emit(new FxBurst
			{
				Kind = now.Air, At = middle + new Vector3(0, falls ? 4 : 1.2f, 0), Count = count, Color = now.AirColor,
				Size = 0.09f, Speed = 0.35f, Life = 4, Radius = 7, Flat = 0.85f, Push = new Vector3(0.25f, falls ? -0.8f : 0.1f, 0.1f),
			});
		}
	}

	/// <summary>Moods by zone id.</summary>
	public static class Moods
	{
		static readonly Dictionary<string, Mood> table = new()
		{
			// top, horizon, ground; ambient sky, side, ground; sun, strength, height, side; fog; saturation, bloom, vignette; air
			["forest"] = Make(0x5FA8C8, 0xCBE8CF, 0x5E7F56, 0x8FB9A8, 0x86A070, 0x46563A, 0xFFF0C4, 1.55f, 52, -35, 0xBFE0CC, 10, 0.45f, 0.2f, FxKind.Dot, 0xEAFFB0, 5),
			["orchard"] = Make(0x63B7F0, 0xFFF0C8, 0x8FA050, 0xA8CBE0, 0xC4B585, 0x6A6236, 0xFFEBB0, 1.75f, 58, -20, 0xFFEFC9, 14, 0.4f, 0.16f, FxKind.Leaf, 0xF7B7C9, 2),
			["desert"] = Make(0x6BB0D8, 0xFFDFA8, 0xC08A4C, 0xB8C4C8, 0xD9AF78, 0x8A5E34, 0xFFDC9C, 1.85f, 46, 40, 0xFBD9A0, 8, 0.45f, 0.2f, FxKind.Dot, 0xFFE3B0, 4),
			["hive"] = Make(0x5A3512, 0xE89A2C, 0x4A2A0E, 0xB07A3A, 0x9A6428, 0x4A2C12, 0xFFC45C, 1.4f, 60, 15, 0xC47E28, 8, 0.6f, 0.3f, FxKind.Dot, 0xFFD070, 6),
			["ocean"] = Make(0x0B4A72, 0x3FB0B8, 0x0A3A4C, 0x5FB0C4, 0x3A8898, 0x1C4A58, 0xBFF4F0, 1.3f, 66, -10, 0x2F8FA0, 10, 0.5f, 0.28f, FxKind.Bubble, 0xC8FFF8, 4),
			["marble"] = Make(0x8FB4DC, 0xFFF6E4, 0xC8B89C, 0xC8D2E4, 0xD8CCB8, 0x8C8070, 0xFFF2D8, 1.5f, 50, 30, 0xF6ECDC, 2, 0.45f, 0.18f, FxKind.Glint, 0xFFE9A8, 2),
			["ice"] = Make(0x3B6FB4, 0xDDF2FF, 0x8FB2CC, 0xA8CCEC, 0xA4C0D8, 0x6C88A4, 0xF0F8FF, 1.45f, 40, -50, 0xD4ECFB, 0, 0.5f, 0.2f, FxKind.Dot, 0xFFFFFF, 12),
			["haunted"] = Make(0x120E1C, 0x3A2C44, 0x140E14, 0x4C4468, 0x4E3C4C, 0x2A1E22, 0xFFB870, 1.1f, 44, 60, 0x2C2234, -4, 0.65f, 0.38f, FxKind.Dot, 0xE8C9A0, 5),
			["security"] = Make(0x2A3038, 0x8A8F94, 0x3A3C40, 0x8C98A4, 0x80807E, 0x484644, 0xF4F0E8, 1.35f, 55, -60, 0x7C8288, -6, 0.5f, 0.3f, FxKind.Dot, 0xD0D4D8, 3),
			["techno"] = Make(0x0C1030, 0x3A2A78, 0x0A1424, 0x5C68B4, 0x44508C, 0x20344C, 0xB8D8FF, 1.2f, 58, 25, 0x2A2460, 14, 0.75f, 0.32f, FxKind.Glint, 0x7CF4FF, 4),
			["false_beings"] = Make(0xB06C84, 0xFFD2CC, 0x9C5464, 0xD8A0B0, 0xC88C94, 0x784450, 0xFFE4D8, 1.35f, 48, 10, 0xF4BCB8, 0, 0.55f, 0.28f, FxKind.Bubble, 0xFFD8E0, 3),
			["hell"] = Make(0x2A0A0C, 0xC03A18, 0x3A0C08, 0x80403C, 0x8C4028, 0x64200E, 0xFFA060, 1.5f, 42, -30, 0x7A2414, 10, 0.75f, 0.35f, FxKind.Dot, 0xFF8A30, 10),
		};

		public static IEnumerable<string> Known => table.Keys;

		/// <summary>The first zone's for one that isn't in the table: a new zone should look unfinished, not black.</summary>
		public static Mood Of(string zone) => zone != null && table.TryGetValue(zone, out Mood mood) ? mood : table["forest"];

		static Mood Make(uint top, uint horizon, uint ground, uint ambientSky, uint ambientSide, uint ambientGround, uint sun, float strength, float height, float side, uint fog,
			float saturation, float bloom, float vignette, FxKind air, uint airColor, float airPerSecond) => new Mood
		{
			SkyTop = ElementStyle.Hex(top), SkyHorizon = ElementStyle.Hex(horizon), SkyGround = ElementStyle.Hex(ground),
			AmbientSky = ElementStyle.Hex(ambientSky), AmbientSide = ElementStyle.Hex(ambientSide), AmbientGround = ElementStyle.Hex(ambientGround),
			Sun = ElementStyle.Hex(sun), SunStrength = strength, SunHeight = height, SunSide = side,
			Fog = ElementStyle.Hex(fog), FogStart = 18, FogEnd = 55,
			Saturation = saturation, Contrast = 10, Bloom = bloom, Vignette = vignette,
			Air = air, AirColor = ElementStyle.Hex(airColor, 0.8f), AirPerSecond = airPerSecond,
		};
	}
}
