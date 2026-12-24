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

		ZonePalette(string zone, int sky, int ambientSky, int ambientEquator, int ambientGround, int fog, float fogDensity,
			int light, float lightIntensity, float lightPitch, float lightYaw, int accent)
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
		}

		static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

		public static readonly IReadOnlyList<ZonePalette> All = new[]
		{
			new ZonePalette("forest", 0xBFE3BD, 0xA8C8C0, 0x90A986, 0x5E5A44, 0xC4E2B8, 0.016f, 0xFFE6A6, 1.25f, 46f, -38f, 0x8DFFB4),
			new ZonePalette("orchard", 0xA5DCFF, 0xB4CFE6, 0xC9BD98, 0x8F7A4C, 0xDFF1FB, 0.010f, 0xFFF0C4, 1.35f, 54f, 32f, 0xFF5D4A),
			new ZonePalette("desert", 0xFFD79C, 0xD2B4A8, 0xCF9E76, 0x95603F, 0xFFD9A6, 0.018f, 0xFFCF8C, 1.40f, 36f, -52f, 0x2FD6C8),
			new ZonePalette("hive", 0x4A260C, 0xA0785C, 0x80563C, 0x5C3A30, 0x6E3A16, 0.020f, 0xFFDC9C, 1.05f, 58f, 24f, 0xFFB52E),
			new ZonePalette("ocean", 0x13657F, 0x6FB0C4, 0x4A8A9C, 0x34586C, 0x1F8098, 0.026f, 0xF0FFF2, 1.10f, 66f, 18f, 0xFF8A70),
			new ZonePalette("marble", 0xF3E6CD, 0xBDBDD2, 0xB9AA98, 0x85705C, 0xF7EAD0, 0.012f, 0xFFF0CF, 1.20f, 48f, -28f, 0xFFCC4A),
			new ZonePalette("ice", 0x28467E, 0x86A8DC, 0x6F8CC4, 0x4D5F94, 0x7FA9E0, 0.018f, 0xDCEBFF, 1.00f, 40f, 42f, 0xFF9D4D),
			new ZonePalette("haunted", 0x130D20, 0x5C4D80, 0x4D3D60, 0x3A2838, 0x1D1334, 0.020f, 0xA9AEFF, 0.70f, 50f, -46f, 0xFFB347),
			new ZonePalette("security", 0x18202C, 0x66748A, 0x596372, 0x43454C, 0x26303F, 0.017f, 0xE2EAFF, 0.95f, 62f, -22f, 0xFF4136),
			new ZonePalette("techno", 0x0F1433, 0x5C69AD, 0x4D5194, 0x3A3466, 0x1D2256, 0.019f, 0xD4DCFF, 0.85f, 56f, 30f, 0x2FF5E0),
			new ZonePalette("false_beings", 0xE39AA2, 0xD3A4B0, 0xBD8290, 0x7C4560, 0xEAA6AC, 0.021f, 0xFFF0E6, 1.05f, 60f, 12f, 0x5FDCFF),
			new ZonePalette("hell", 0x5A130C, 0x8C4A40, 0x8F3A26, 0xA8421C, 0x7D1F10, 0.020f, 0xFFAB74, 1.10f, 44f, -34f, 0xFF6A1A),
		};

		/// <summary>A zone's palette by id; the first zone's for an id nobody knows.</summary>
		public static ZonePalette Get(string zone)
		{
			foreach (ZonePalette palette in All) if (palette.Zone == zone) return palette;
			return All[0];
		}
	}
}
