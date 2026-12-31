using System;
using System.Collections.Generic;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD.UI
{
	/// <summary>Colours, names and icon names for the things the game has. Colours that belong to surfaces are in gem.uss.</summary>
	public static class Look
	{
		public static readonly Color Cream = Hex("#FFF3D9"), Ink = Hex("#3B2218"), Go = Hex("#1F7A45"), Stop = Hex("#BF332B"), Frost = Hex("#2368C4"), Flag = Hex("#FFC531"), Felt = Hex("#1D4046"), FeltDeep = Hex("#12292E");

		/// <summary>The gem's own body colour.</summary>
		public static Color Body(ElementType element) => element switch
		{
			ElementType.Fire => Hex("#E32B40"), ElementType.Ice => Hex("#2F82F0"), ElementType.Nature => Hex("#1DA75B"), ElementType.Electric => Hex("#FFC01E"),
			ElementType.Dark => Hex("#8C48DC"), ElementType.Light => Hex("#FFE8AE"), ElementType.Earth => Hex("#B87A3D"), ElementType.Water => Hex("#17A5B5"),
			ElementType.Metal => Hex("#92A3B1"), ElementType.Gold => Hex("#EDA01C"), ElementType.Poison or ElementType.Toxic => Hex("#97C91D"),
			ElementType.Wind or ElementType.Air => Hex("#7FDDB8"), _ => Hex("#B9C4C8"),
		};

		/// <summary>The element's symbol colour, light enough to read on felt.</summary>
		public static Color Tint(ElementType element) => element switch
		{
			ElementType.Fire => Hex("#FF8A63"), ElementType.Ice => Hex("#8ADCFF"), ElementType.Nature => Hex("#6FD873"), ElementType.Electric => Hex("#FFD640"),
			ElementType.Dark => Hex("#C79BFF"), ElementType.Light => Hex("#FFF6CC"), ElementType.Earth => Hex("#DDAE7C"), ElementType.Water => Hex("#5FB0FF"),
			ElementType.Metal => Hex("#C3CED6"), ElementType.Gold => Hex("#F5B938"), ElementType.Poison or ElementType.Toxic => Hex("#BFE84A"),
			ElementType.Wind or ElementType.Air => Hex("#B4F1DA"), _ => Cream,
		};

		/// <summary>Gold is a currency too, so elements have a name of their own.</summary>
		public static string Icon(ElementType element) => "element_" + (element switch { ElementType.Toxic => "poison", ElementType.Air => "wind", _ => element.ToString().ToLowerInvariant() });
		/// <summary>"star" is the shape that marks a gem's tier, so the money has a name of its own.</summary>
		public static string Icon(CurrencyKind kind) => kind == CurrencyKind.Star ? "starlight" : kind == CurrencyKind.Light ? "dawnlight" : kind.ToString().ToLowerInvariant();
		public static string Icon(ForgeId forge) => "forge_" + forge.ToString().ToLowerInvariant();

		public static string Name(CurrencyKind kind, bool one = false) => kind.ToString().ToLowerInvariant() + (one || kind is CurrencyKind.Gold or CurrencyKind.Dust or CurrencyKind.Valor or CurrencyKind.Essence or CurrencyKind.Light ? "" : "s");

		/// <summary>Stats a gem sheet shows, in order: icon, name, how to write the value.</summary>
		public static readonly (StatType Stat, string Icon, string Name, Func<Util.Maths.ddouble, string> Show)[] Stats =
		{
			(StatType.Attack, "attack", "Attack", v => Fmt.Num(v)),
			(StatType.AttackSpeed, "attack_speed", "Speed", v => Fmt.Fine((double)v) + " a sec"),
			(StatType.Range, "range", "Range", v => Fmt.Fine((double)v) + " tiles"),
			(StatType.CritChance, "crit", "Crit chance", v => Fmt.Percent((double)v)),
			(StatType.CritDamage, "crit_damage", "Crit damage", v => "x" + Fmt.Fine((double)v)),
		};

		/// <summary>Whom a gem shoots first, in player words. By name, so a rule added later only goes unsaid.</summary>
		public static string Aim(GemDef def) => def.Shape == AttackShape.Support ? null : def.Targets.ToString() switch
		{
			"health" => "Aims at the weakest first",
			"strongest" => "Aims at the toughest first",
			"percentageHealth" => "Aims at the most hurt first",
			"debuffed" => "Aims at those already slowed, burning or cursed first",
			"fresh" => "Aims at those it hasn't touched yet",
			"distance" => "Aims at whoever is closest to your Core",
			"proximity" => "Aims at whoever is nearest to it",
			_ => null,
		};

		/// <summary>A gem in two lines, for the mouse to rest on.</summary>
		public static (string, string) About(GemInstance gem)
		{
			if (gem == null) return ("", "");
			string does = Game.Levels == null || gem.Def.Shape == AttackShape.Support ? "" : $"\n{Fmt.Num(Game.Levels.DamagePerSecond(gem))} damage a second";
			return (Game.Arena != null ? gem.Def.Name : $"{gem.Def.Name}, level {gem.Level}", $"Tier {gem.Def.Tier}, {Elements(gem.Def).ToLowerInvariant()}{does}\n{gem.Def.Blurb}");
		}

		public static (string Name, string From) Purse(CurrencyKind kind) => kind switch
		{
			CurrencyKind.Gold => ("Gold", "From every monster beaten, and while you're away. Levels gems and most of the forges."),
			CurrencyKind.Dust => ("Dust", "From elites, bosses, goals and scrapped gems."),
			_ => ("Prisms", "From achievements, goals and your streak. Opens board slots and storage."),
		};

		static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };
		public static string Rarity(int rarity) => Rarities[Math.Clamp(rarity, 0, Rarities.Length - 1)];

		public static string Roman(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => n.ToString() };

		public static string Elements(GemDef def) => def.Secondary == ElementType.None || def.Secondary == def.Element ? def.Element.ToString() : $"{def.Element} and {def.Secondary.ToString().ToLowerInvariant()}";

		public static Color Mix(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
		public static Color Fade(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

		static Color Hex(string hex) => new Color(Convert.ToInt32(hex.Substring(1, 2), 16) / 255f, Convert.ToInt32(hex.Substring(3, 2), 16) / 255f, Convert.ToInt32(hex.Substring(5, 2), 16) / 255f, 1);
	}
}
