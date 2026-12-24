using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>One kind of line a rune can carry. Same rule as NodeRow: a Stat bonus goes on the gem, a When bonus on the hit.</summary>
	public class AffixRow
	{
		public string Key;
		/// <summary>Used to name the rune: "Keen Rune", "Keen Rune of Giants".</summary>
		public string First, Last;
		/// <summary>{0} is the amount, {1} the element.</summary>
		public string Text;
		public StatType Stat = StatType.Attack;
		/// <summary>Rolls an element too, and only works in a gem of it. That's why it's worth more.</summary>
		public bool Elemental;
		public Func<GemInstance, double> Per;
		public Func<GemInstance, Damage, double> When;
		/// <summary>The roll on a common rune of Power 0.</summary>
		public double Min, Max;
		/// <summary>What each point of rune Power adds, as a fraction of the roll. Low on the stats that have caps.</summary>
		public double Growth = 0.05;
		public int Weight = 10;
	}

	/// <summary>Every number behind runes.</summary>
	public static class RuneTable
	{
		public static readonly AffixRow[] Affixes =
		{
			new AffixRow { Key = "keen", First = "Keen", Last = "Edges", Text = "+{0} attack", Min = 0.06, Max = 0.12 },
			new AffixRow { Key = "swift", First = "Swift", Last = "Haste", Text = "+{0} attack speed", Stat = StatType.AttackSpeed, Min = 0.03, Max = 0.06, Growth = 0.015, Weight = 8 },
			new AffixRow { Key = "far", First = "Far", Last = "Distance", Text = "+{0} range", Stat = StatType.Range, Min = 0.02, Max = 0.04, Growth = 0.01, Weight = 5 },
			new AffixRow { Key = "lucky", First = "Lucky", Last = "Fortune", Text = "+{0} critical chance", Stat = StatType.CritChance, Min = 0.02, Max = 0.04, Growth = 0.01, Weight = 6 },
			new AffixRow { Key = "cruel", First = "Cruel", Last = "Cruelty", Text = "+{0} critical damage", Stat = StatType.CritDamage, Min = 0.10, Max = 0.20, Weight = 6 },

			new AffixRow { Key = "attuned", First = "Attuned", Last = "Attunement", Text = "+{0} attack in a gem of {1}", Elemental = true, Min = 0.12, Max = 0.22, Weight = 16 },

			new AffixRow { Key = "giant", First = "Giant's", Last = "Giants", Text = "+{0} damage to elites and bosses", When = Share.IsBig, Min = 0.12, Max = 0.24, Weight = 7 },
			new AffixRow { Key = "hawk", First = "Hawk's", Last = "Hawks", Text = "+{0} damage to flyers", When = Share.IsFlying, Min = 0.18, Max = 0.36, Weight = 4 },
			new AffixRow { Key = "reaper", First = "Reaper's", Last = "Reaping", Text = "+{0} damage to enemies below 30% health", When = Share.IsWounded, Min = 0.15, Max = 0.30, Weight = 6 },
			new AffixRow { Key = "jackal", First = "Jackal's", Last = "Jackals", Text = "+{0} damage to afflicted enemies", When = Share.IsAfflicted, Min = 0.10, Max = 0.20, Weight = 7 },
			new AffixRow { Key = "herald", First = "Herald's", Last = "Heralds", Text = "+{0} damage to unhurt enemies", When = Share.IsUnhurt, Min = 0.25, Max = 0.50, Weight = 4 },
			new AffixRow { Key = "hermit", First = "Hermit's", Last = "Solitude", Text = "+{0} attack with no gem beside it", Per = Share.Alone, Min = 0.12, Max = 0.24, Weight = 5 },
			new AffixRow { Key = "kindred", First = "Kindred", Last = "Kinship", Text = "+{0} attack beside a gem of its element", Per = Share.BesideKin, Min = 0.12, Max = 0.24, Weight = 5 },
		};

		static readonly Dictionary<string, AffixRow> byKey = Affixes.ToDictionary(row => row.Key);
		public static AffixRow Get(string key) => byKey.TryGetValue(key ?? "", out AffixRow row) ? row : null;

		/// <summary>Elements an elemental line can roll: those gems have, the five basics twice as often.</summary>
		public static readonly ElementType[] Elements =
		{
			ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark,
			ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark,
			ElementType.Water, ElementType.Earth, ElementType.Metal, ElementType.Light, ElementType.Poison, ElementType.Gold,
		};

		public static readonly string[] RarityNames = { "Common", "Fine", "Rare", "Epic", "Legendary" };
		// Common to legendary.
		public static readonly double[] RarityWeight = { 64, 25, 8, 2.5, 0.5 };
		public static readonly int[] AffixCount = { 1, 2, 3, 3, 4 };
		public static readonly double[] RarityStrength = { 1, 1.2, 1.45, 1.75, 2.2 };
		/// <summary>Dust back from melting, as a share of what a rune of that Power costs to craft. Even the luckiest forge loses on melting everything it makes (ForgesTest checks).</summary>
		public static readonly double[] MeltShare = { 0.2, 0.3, 0.5, 0.8, 1.6 };

		/// <summary>Rounds per point of Power on a new or rerolled rune.</summary>
		public const double RoundsPerPower = 20;
		public const int StartingCapacity = 30;
		/// <summary>Crafting, in elites' worth of Dust at the best round. A reroll costs part of that, more for rarer runes.</summary>
		public const double CraftElites = 10, RerollShare = 0.4, RerollPerRarity = 0.25;

		/// <summary>Sockets by tier, 1 to 7. A gem earns one more at SocketLevel.</summary>
		public static readonly int[] SocketsByTier = { 1, 1, 2, 2, 3, 3, 4 };
		public const int SocketLevel = 100;
	}
}
