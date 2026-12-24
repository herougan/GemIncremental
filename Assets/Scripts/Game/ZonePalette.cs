// Written by ArtSource/env/make_palette_cs.py from palettes.json: change colours there, then run it.
using System.Collections.Generic;
using UnityEngine;

namespace GemTD
{
	/// <summary>The light and air of one zone, and the tile heights every zone's models share.</summary>
	public sealed class ZonePalette
	{
		/// <summary>Where feet, gems and decoration rest, in units above the tile's origin.</summary>
		public const float FloorTop = 0f, BuildableTop = 0.14f, WallTop = 0.42f;

		public readonly string Zone;
		/// <summary>Camera background.</summary>
		public readonly Color Sky;
		/// <summary>Three-colour ambient (AmbientMode.Trilight).</summary>
		public readonly Color AmbientSky, AmbientEquator, AmbientGround;
		public readonly Color Fog;
		/// <summary>For FogMode.ExponentialSquared, with the camera 15 to 25 units away.</summary>
		public readonly float FogDensity;
		/// <summary>The main directional light. Its rotation is Quaternion.Euler(LightPitch, LightYaw, 0).</summary>
		public readonly Color Light;
		public readonly float LightIntensity, LightPitch, LightYaw;
		/// <summary>The zone's signature colour: its entrance glow, and highlights in the interface.</summary>
		public readonly Color Accent;
		/// <summary>The decoration that gives light here ("prop_2"), or empty: a small point light of colour Lamp, about one unit up, range 4, on the few nearest the path.</summary>
		public readonly string LampProp;
		public readonly Color Lamp;

		ZonePalette(string zone, int sky, int ambientSky, int ambientEquator, int ambientGround, int fog, float fogDensity,
			int light, float lightIntensity, float lightPitch, float lightYaw, int accent, string lampProp, int lamp)
		{
			Zone = zone;
			Sky = Rgb(sky);
			AmbientSky = Rgb(ambientSky);
			AmbientEquator = Rgb(ambientEquator);
			AmbientGround = Rgb(ambientGround);
			Fog = Rgb(fog);
			FogDensity = fogDensity;
			Light = Rgb(light);
			LightIntensity = lightIntensity;
			LightPitch = lightPitch;
			LightYaw = lightYaw;
			Accent = Rgb(accent);
			LampProp = lampProp;
			Lamp = Rgb(lamp);
		}

		static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

		public static readonly IReadOnlyList<ZonePalette> All = new[]
		{
			new ZonePalette("forest", 0xBFE3BD, 0x84AB9F, 0x6F8A70, 0x4A4A3C, 0xC4E2B8, 0.016f, 0xFFE6A6, 1.00f, 46f, -38f, 0x8DFFB4, "", 0xFFFFFF),
			new ZonePalette("orchard", 0xA5DCFF, 0x93ABC8, 0xA39A80, 0x7A6A48, 0xDFF1FB, 0.010f, 0xFFF0C4, 1.10f, 54f, 32f, 0xFF5D4A, "", 0xFFFFFF),
			new ZonePalette("desert", 0xFFD79C, 0xA48F9C, 0xAB8670, 0x80523A, 0xFFD9A6, 0.018f, 0xFFCF8C, 1.20f, 36f, -52f, 0x2FD6C8, "", 0xFFFFFF),
			new ZonePalette("hive", 0x4A260C, 0x7C5E54, 0x6A4436, 0x4A2C28, 0x6E3A16, 0.020f, 0xFFDC9C, 0.85f, 58f, 24f, 0xFFB52E, "prop_4", 0xFFB52E),
			new ZonePalette("ocean", 0x13657F, 0x4F91A8, 0x356C82, 0x264A5E, 0x15687F, 0.028f, 0xF0FFF2, 0.88f, 66f, 18f, 0xFF8A70, "prop_3", 0xFFD9F0),
			new ZonePalette("marble", 0xF3E6CD, 0xA3A5BC, 0xA09484, 0x75624F, 0xF7EAD0, 0.012f, 0xFFF0CF, 1.00f, 48f, -28f, 0xFFCC4A, "prop_5", 0xFFB35A),
			new ZonePalette("ice", 0x28467E, 0x6F92CC, 0x5F7AB4, 0x43548A, 0x7FA9E0, 0.018f, 0xD6ECFF, 0.80f, 40f, 42f, 0xFF9D4D, "prop_5", 0xFF9D4D),
			new ZonePalette("haunted", 0x130D20, 0x5C4D80, 0x4D3D60, 0x3A2838, 0x1D1334, 0.020f, 0xA9AEFF, 0.70f, 50f, -46f, 0xFFB347, "prop_2", 0xFFB060),
			new ZonePalette("security", 0x18202C, 0x66748A, 0x596372, 0x43454C, 0x26303F, 0.017f, 0xE2EAFF, 0.95f, 62f, -22f, 0xFF4136, "prop_1", 0xFFF0C4),
			new ZonePalette("techno", 0x0F1433, 0x5C69AD, 0x4D5194, 0x3A3466, 0x1D2256, 0.019f, 0xD4DCFF, 0.85f, 56f, 30f, 0x2FF5E0, "prop_2", 0xA4FF4A),
			new ZonePalette("false_beings", 0xE39AA2, 0xAE8A9C, 0xA06C80, 0x6C3C58, 0xEAA6AC, 0.021f, 0xFFF0E6, 0.92f, 60f, 12f, 0x5FDCFF, "", 0xFFFFFF),
			new ZonePalette("hell", 0x5A130C, 0x5D4054, 0x643440, 0x8E3C22, 0x7D1F10, 0.020f, 0xFFC09A, 1.05f, 44f, -34f, 0xFF6A1A, "prop_5", 0xFF8A3A),
		};

		/// <summary>A zone's palette by id; the first zone's for an id nobody knows.</summary>
		public static ZonePalette Get(string zone)
		{
			foreach (ZonePalette palette in All) if (palette.Zone == zone) return palette;
			return All[0];
		}
	}
}
