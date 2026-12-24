#!/usr/bin/env python3
"""Writes Assets/Scripts/Game/ZonePalette.cs from palettes.json, so the renders and the game share one set of colours."""
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Game', 'ZonePalette.cs'))
HEAD = '''// Written by ArtSource/env/make_palette_cs.py from palettes.json: change colours there, then run it.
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
'''
TAIL = '''		};

		/// <summary>A zone's palette by id; the first zone's for an id nobody knows.</summary>
		public static ZonePalette Get(string zone)
		{
			foreach (ZonePalette palette in All) if (palette.Zone == zone) return palette;
			return All[0];
		}
	}
}
'''

rows = []
for zone, p in json.load(open(os.path.join(HERE, 'palettes.json'))).items():
    if zone.startswith('_'): continue
    h = lambda k: '0x' + p[k][1:].upper()
    rows.append(f'\t\t\tnew ZonePalette("{zone}", {h("sky")}, {h("ambientSky")}, {h("ambientEquator")}, {h("ambientGround")}, {h("fog")}, {p["fogDensity"]:.3f}f, '
                f'{h("light")}, {p["lightIntensity"]:.2f}f, {p["lightPitch"]}f, {p["lightYaw"]}f, {h("accent")}, "{p["lampProp"]}", {h("lamp")}),\n')
open(OUT, 'w').write(HEAD + ''.join(rows) + TAIL)
print(OUT)
