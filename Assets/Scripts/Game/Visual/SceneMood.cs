using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GemTD
{
	/// <summary>The light, air and colour of a place: its ZonePalette, and what the picture is given on top.</summary>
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
		/// <summary>Exponential squared, per tile.</summary>
		public float FogDensity;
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
			FogDensity = Mathf.Lerp(a.FogDensity, b.FogDensity, t),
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
		/// <summary>The palettes' fog is meant for a camera about this far from the board.</summary>
		const float FogMeantFor = 20;

		readonly Transform parent;
		Mood from, to, now;
		float progress = 1;
		bool entered, wasWashed, dressed;
		float washed, airDue, distance = FogMeantFor;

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
			bool stepped = Measure();
			if (moving || stepped || washed > 0 || wasWashed) Apply();
			wasWashed = washed > 0;
			if (!frozen) Drift(dt);
		}

		/// <summary>Where the middle of the view meets the floor, or null if it doesn't: then the camera is looking at something else.</summary>
		Vector3? Focus()
		{
			if (camera == null) return null;
			Vector3 view = camera.transform.rotation * new Vector3(0, 0, 1), eye = camera.transform.position;
			if (view.y > -0.05f || eye.y <= 0) return null;
			return eye + view * (eye.y / -view.y);
		}

		/// <summary>An upright phone has to stand two or three times as far back as a wide screen to see the same board. True if the camera has moved enough to matter.</summary>
		bool Measure()
		{
			if (Focus() is not Vector3 focus) return false;
			float now = Vector3.Distance(focus, camera.transform.position);
			if (Mathf.Abs(now - distance) < 0.5f) return false;
			distance = now;
#if !UNITY_EDITOR
			// Shadows no further than the back of the board, so the map's texels go where they're seen. In the Editor this would be saved into the project.
			if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) pipeline.shadowDistance = distance + 14;
#endif
			return true;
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
			RenderSettings.fog = now.FogDensity > 0;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = now.Fog;
			// Kept to the same thickness over the board from however far back it's seen, or an upright phone would show only fog.
			RenderSettings.fogDensity = now.FogDensity * Mathf.Min(1, FogMeantFor / distance);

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
				sky.SetColor("_Sun", (now.Sun * 0.3f).linear); // [HDR], so not converted for us.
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
			if (now.AirPerSecond <= 0 || !Effects.Live || VisualSettings.ReducedMotion || VisualSettings.Quality == VisualQuality.Low) return;
			airDue += now.AirPerSecond * dt;
			if (airDue < 1) return;
			int count = (int)airDue;
			airDue -= count;
			if (Focus() is not Vector3 middle) return;
			bool falls = now.Air == FxKind.Leaf || now.Air == FxKind.Drop;
			VisualDirector.Live.Particles.Emit(new FxBurst
			{
				Kind = now.Air, At = middle + new Vector3(0, falls ? 4 : 1.2f, 0), Count = count, Color = now.AirColor,
				Size = 0.09f, Speed = 0.35f, Life = 4, Radius = 7, Flat = 0.85f, Push = new Vector3(0.25f, falls ? -0.8f : 0.1f, 0.1f),
			});
		}
	}

	/// <summary>Each zone's mood: the light comes from ZonePalette, which the models were coloured under, and the finish from here.</summary>
	public static class Moods
	{
		readonly struct Finish
		{
			public readonly float Saturation, Contrast, Bloom, Vignette, AirPerSecond;
			public readonly FxKind Air;
			public readonly Color AirColor;

			public Finish(float saturation, float contrast, float bloom, float vignette, FxKind air, uint airColor, float airPerSecond)
			{
				Saturation = saturation;
				Contrast = contrast;
				Bloom = bloom;
				Vignette = vignette;
				Air = air;
				AirColor = ElementStyle.Hex(airColor, 0.8f);
				AirPerSecond = airPerSecond;
			}
		}

		static readonly Dictionary<string, Finish> finishes = new()
		{
			["forest"] = new(8, 10, 0.4f, 0.2f, FxKind.Dot, 0xEAFFB0, 5),        // pollen in the light shafts
			["orchard"] = new(10, 8, 0.35f, 0.15f, FxKind.Leaf, 0xF7B7C9, 2),    // blossom
			["desert"] = new(6, 10, 0.4f, 0.2f, FxKind.Dot, 0xFFE3B0, 4),        // sand
			["hive"] = new(8, 8, 0.55f, 0.28f, FxKind.Dot, 0xFFD070, 6),         // pollen again, thicker
			["ocean"] = new(8, 10, 0.5f, 0.25f, FxKind.Bubble, 0xC8FFF8, 4),
			["marble"] = new(2, 10, 0.4f, 0.15f, FxKind.Glint, 0xFFE9A8, 2),     // gold leaf
			["ice"] = new(2, 10, 0.5f, 0.2f, FxKind.Dot, 0xFFFFFF, 12),          // snow
			["haunted"] = new(-4, 12, 0.6f, 0.32f, FxKind.Dot, 0xE8C9A0, 5),     // dust by candlelight
			["security"] = new(-4, 12, 0.5f, 0.28f, FxKind.Dot, 0xD0D4D8, 3),
			["techno"] = new(12, 12, 0.65f, 0.28f, FxKind.Glint, 0x7CF4FF, 4),   // stray sparks
			["false_beings"] = new(0, 6, 0.5f, 0.25f, FxKind.Bubble, 0xFFD8E0, 3),
			["hell"] = new(8, 12, 0.65f, 0.3f, FxKind.Dot, 0xFF8A30, 10),        // embers
		};

		public static IEnumerable<string> Known => finishes.Keys;

		/// <summary>An id nobody knows gets the first zone's: a new zone should look unfinished, not black.</summary>
		public static Mood Of(string zone)
		{
			ZonePalette light = ZonePalette.Get(zone);
			Finish finish = finishes[zone != null && finishes.ContainsKey(zone) ? zone : "forest"];
			return new Mood
			{
				// The palette names one sky colour, the one behind the board. From above it deepens, and down where the fog is it meets the fog.
				SkyTop = Color.Lerp(light.Sky, light.AmbientSky, 0.35f) * 0.8f,
				SkyHorizon = light.Sky,
				SkyGround = Color.Lerp(light.Fog, light.AmbientGround, 0.4f),
				AmbientSky = light.AmbientSky,
				AmbientSide = light.AmbientEquator,
				AmbientGround = light.AmbientGround,
				Sun = light.Light,
				SunStrength = light.LightIntensity,
				SunHeight = light.LightPitch,
				SunSide = light.LightYaw,
				Fog = light.Fog,
				FogDensity = light.FogDensity,
				Saturation = finish.Saturation,
				Contrast = finish.Contrast,
				Bloom = finish.Bloom,
				Vignette = finish.Vignette,
				Air = finish.Air,
				AirColor = finish.AirColor,
				AirPerSecond = finish.AirPerSecond,
			};
		}
	}
}
