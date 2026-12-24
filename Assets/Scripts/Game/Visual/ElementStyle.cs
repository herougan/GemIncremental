using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>What an element looks like in effects: its colours and the thing that flies off when it hits.</summary>
	public readonly struct ElementStyle
	{
		/// <summary>The element's own colour, a near-white for hot centres, and a shade for smoke.</summary>
		public readonly Color Main, Hot, Deep;
		public readonly FxKind Bit;
		/// <summary>Lightning jumps in a jagged line; everything else shoots straight.</summary>
		public readonly bool Jagged;

		ElementStyle(uint main, uint hot, uint deep, FxKind bit, bool jagged = false)
		{
			Main = Hex(main);
			Hot = Hex(hot);
			Deep = Hex(deep);
			Bit = bit;
			Jagged = jagged;
		}

		public static Color Hex(uint rgb, float alpha = 1) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

		static readonly ElementStyle
			fire = new(0xFF6A22, 0xFFE08A, 0x4A3430, FxKind.Dot),
			ice = new(0x74D2FF, 0xF2FCFF, 0x9CC8DE, FxKind.Shard),
			nature = new(0x55CC5E, 0xE0FFA0, 0x4E7B45, FxKind.Leaf),
			electric = new(0xFFC814, 0xFFF6A0, 0x8A7B4A, FxKind.Spark, jagged: true),
			dark = new(0x9450E0, 0xEBBDFF, 0x352448, FxKind.Dot),
			light = new(0xFFEFA8, 0xFFFFFF, 0xCFC3A0, FxKind.Glint),
			earth = new(0xB5814E, 0xF0D0A2, 0x7A6148, FxKind.Chunk),
			metal = new(0xB4C2D2, 0xFFFFFF, 0x6D7782, FxKind.Spark),
			water = new(0x35A0F0, 0xD0F4FF, 0x5B8FB8, FxKind.Drop),
			gold = new(0xFFC02C, 0xFFF3B4, 0x9A7430, FxKind.Coin),
			poison = new(0x97DA2C, 0xEEFFA2, 0x56702C, FxKind.Bubble),
			air = new(0xBDEEDD, 0xFFFFFF, 0xA9C4BC, FxKind.Puff),
			none = new(0xF0E6D2, 0xFFFFFF, 0x9A9288, FxKind.Dot);

		public static ElementStyle Of(ElementType element) => element switch
		{
			ElementType.Fire => fire,
			ElementType.Ice => ice,
			ElementType.Nature => nature,
			ElementType.Electric => electric,
			ElementType.Dark => dark,
			ElementType.Light => light,
			ElementType.Earth => earth,
			ElementType.Metal => metal,
			ElementType.Water => water,
			ElementType.Gold => gold,
			ElementType.Poison or ElementType.Toxic => poison,
			ElementType.Wind or ElementType.Air => air,
			_ => none,
		};
	}
}
