using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	public enum RelicRarity { Common, Rare,
		/// <summary>One of three after an act's boss.</summary>
		Boss,
		/// <summary>Only from curios: a gift with a price.</summary>
		Cursed }

	/// <summary>What a relic or a Hall upgrade can change about a run, besides the gems' own numbers.</summary>
	public enum Knob
	{
		Slots, Storage, Rocks, Core,
		/// <summary>Share of the Core's maximum mended each second of a fight.</summary>
		CoreRegen,
		/// <summary>Share of its health everything on the field loses when something reaches the Core.</summary>
		Thorns,
		/// <summary>Share of the Core that comes back the first time it breaks in an act.</summary>
		SecondChance,
		GoldGain, HealAfterFight, DustAfterFight, Choices, Rerolls,
		/// <summary>Fraction off (or, below zero, onto) every price in a shop.</summary>
		Discount,
		FoundLevels, CampHeal, StartGold, StartRelics, Kits,
	}

	/// <summary>One bonus: either to a stat of the gems it fits, or to a Knob.</summary>
	public class RelicEffect
	{
		public StatType? Stat;
		/// <summary>How many times over a gem gets it; null for once.</summary>
		public Func<GemInstance, double> Per;
		public Knob Knob;
		public double Value;
	}

	public class RelicDef
	{
		public string Id, Name, Text, Icon;
		public RelicRarity Rarity;
		public RelicEffect[] Effects;
	}

	/// <summary>
	/// Every relic. Ids are fixed: saved runs use them. A run holds at most one of each.
	///
	/// What makes one good: it changes which gems you'd pick or where you'd put them. Plain "more damage"
	/// is kept to a few, small ones.
	/// </summary>
	public static class RelicLibrary
	{
		static RelicEffect Gem(StatType stat, double value, Func<GemInstance, double> per = null) => new() { Stat = stat, Value = value, Per = per };
		static RelicEffect Of(StatType stat, double value, ElementType element) => Gem(stat, value, gem => Share.IsOf(gem.Def, element) ? 1 : 0);
		static RelicEffect Run(Knob knob, double value) => new() { Knob = knob, Value = value };
		static RelicDef Row(RelicRarity rarity, string id, string name, string icon, string text, params RelicEffect[] effects) =>
			new() { Id = id, Name = name, Icon = icon, Text = text, Rarity = rarity, Effects = effects };

		static double Neighbours(GemInstance gem)
		{
			if (!gem.OnBoard || Game.Inventory == null) return 0;
			int beside = 0;
			foreach (GemInstance other in Game.Inventory.OnBoard) if (Math.Abs(other.X - gem.X) + Math.Abs(other.Y - gem.Y) == 1) beside++;
			return beside;
		}

		static double ElementsOnBoard(GemInstance gem) =>
			!gem.OnBoard || Game.Inventory == null ? 0 : Game.Inventory.OnBoard.SelectMany(g => new[] { g.Def.Element, g.Def.Secondary }).Where(e => e != ElementType.None).Distinct().Count();

		static readonly List<RelicDef> all = new()
		{
			#region Common

			Row(RelicRarity.Common, "ember_charm", "Ember Charm", "element_fire", "Fire gems have 35% more attack.", Of(StatType.Attack, 0.35, ElementType.Fire)),
			Row(RelicRarity.Common, "frost_charm", "Frost Charm", "element_ice", "Ice gems have 35% more attack.", Of(StatType.Attack, 0.35, ElementType.Ice)),
			Row(RelicRarity.Common, "leaf_charm", "Leaf Charm", "element_nature", "Nature gems have 35% more attack.", Of(StatType.Attack, 0.35, ElementType.Nature)),
			Row(RelicRarity.Common, "storm_charm", "Storm Charm", "element_electric", "Electric gems have 35% more attack.", Of(StatType.Attack, 0.35, ElementType.Electric)),
			Row(RelicRarity.Common, "dusk_charm", "Dusk Charm", "element_dark", "Dark gems have 35% more attack.", Of(StatType.Attack, 0.35, ElementType.Dark)),
			Row(RelicRarity.Common, "whetstone", "Whetstone", "attack", "Every gem has 15% more attack.", Gem(StatType.Attack, 0.15)),
			Row(RelicRarity.Common, "metronome", "Metronome", "attack_speed", "Every gem attacks 12% faster.", Gem(StatType.AttackSpeed, 0.12)),
			Row(RelicRarity.Common, "spyglass", "Spyglass", "range", "Every gem reaches 12% further.", Gem(StatType.Range, 0.12)),
			Row(RelicRarity.Common, "loaded_die", "Loaded Die", "crit", "Every gem has 10% more chance to crit.", Gem(StatType.CritChance, 0.10)),
			Row(RelicRarity.Common, "cobble_sack", "Sack of Cobbles", "rock", "Three more rocks to lay.", Run(Knob.Rocks, 3)),
			Row(RelicRarity.Common, "warm_moss", "Warm Moss", "heart", "The Core mends by 1 after every fight.", Run(Knob.HealAfterFight, 1)),
			Row(RelicRarity.Common, "fat_purse", "Fat Purse", "gold", "Enemies drop 25% more gold.", Run(Knob.GoldGain, 0.25)),
			Row(RelicRarity.Common, "little_broom", "Little Broom", "dust", "Sweep up 3 more dust after every fight.", Run(Knob.DustAfterFight, 3)),
			Row(RelicRarity.Common, "second_look", "Second Look", "reroll", "One more reroll with every pick.", Run(Knob.Rerolls, 1)),

			#endregion Common

			#region Rare

			Row(RelicRarity.Rare, "spare_plinth", "Spare Plinth", "slot", "Room for one more gem on the field.", Run(Knob.Slots, 1)),
			Row(RelicRarity.Rare, "hermits_bell", "Hermit's Bell", "solitude", "A gem with no gem beside it has 50% more attack.", Gem(StatType.Attack, 0.50, Share.Alone)),
			Row(RelicRarity.Rare, "choir_robe", "Choir Robe", "chorus", "A gem attacks 12% faster for each gem beside it.", Gem(StatType.AttackSpeed, 0.12, Neighbours)),
			Row(RelicRarity.Rare, "beginners_luck", "Beginner's Luck", "star", "Tier 1 gems have 90% more attack.", Gem(StatType.Attack, 0.90, gem => gem.Def.Tier == 1 ? 1 : 0)),
			Row(RelicRarity.Rare, "gemini_ring", "Gemini Ring", "twin_cut", "A gem has 25% more attack for each other of its kind on the field.", Gem(StatType.Attack, 0.25, Share.PerTwin)),
			Row(RelicRarity.Rare, "prism_wheel", "Prism Wheel", "medley", "Every gem has 6% more attack for each element on the field.", Gem(StatType.Attack, 0.06, ElementsOnBoard)),
			Row(RelicRarity.Rare, "masons_mark", "Mason's Mark", "forge_architect", "A gem beside a rock attacks 30% faster. One more rock.", Gem(StatType.AttackSpeed, 0.30, Share.BesideRock), Run(Knob.Rocks, 1)),
			Row(RelicRarity.Rare, "last_line", "The Last Line", "last_stand", "Gems close to the Core have 40% more attack.", Gem(StatType.Attack, 0.40, Share.NearCore)),
			Row(RelicRarity.Rare, "split_crown", "Split Crown", "duality", "Gems of two elements have 35% more attack.", Gem(StatType.Attack, 0.35, Share.HasTwoElements)),
			Row(RelicRarity.Rare, "phoenix_ash", "Phoenix Ash", "second_chance", "The first time the Core breaks in an act, it comes back at 40%.", Run(Knob.SecondChance, 0.40)),
			Row(RelicRarity.Rare, "bramble_heart", "Bramble Heart", "thorn_pulse", "When something reaches the Core, everything else on the field loses 12% of its health.", Run(Knob.Thorns, 0.12)),
			Row(RelicRarity.Rare, "wide_net", "Wide Net", "gem", "One more gem to choose from with every pick.", Run(Knob.Choices, 1)),
			Row(RelicRarity.Rare, "merchants_seal", "Merchant's Seal", "thrift", "Shops take 30% less.", Run(Knob.Discount, 0.30)),
			Row(RelicRarity.Rare, "tutors_cane", "Tutor's Cane", "level", "Gems you find have 3 more levels.", Run(Knob.FoundLevels, 3)),
			Row(RelicRarity.Rare, "glass_eye", "Glass Eye", "crit_damage", "Crits do half as much again.", Gem(StatType.CritDamage, 0.50), Gem(StatType.CritChance, 0.05)),

			#endregion Rare

			#region Boss

			Row(RelicRarity.Boss, "grand_plinth", "Grand Plinth", "grand_design", "Room for two more gems on the field.", Run(Knob.Slots, 2)),
			Row(RelicRarity.Boss, "titans_core", "Titan's Core", "core", "The Core has 12 more health.", Run(Knob.Core, 12)),
			Row(RelicRarity.Boss, "time_crystal", "Time Crystal", "clock", "Every gem attacks 30% faster.", Gem(StatType.AttackSpeed, 0.30)),
			Row(RelicRarity.Boss, "glass_heart", "Glass Heart", "opening_blow", "Every gem has 65% more attack. The Core has 6 less health.", Gem(StatType.Attack, 0.65), Run(Knob.Core, -6)),
			Row(RelicRarity.Boss, "golden_idol", "Golden Idol", "mint", "Enemies drop twice the gold. Shops charge half as much again.", Run(Knob.GoldGain, 1.0), Run(Knob.Discount, -0.5)),
			Row(RelicRarity.Boss, "open_gate", "The Open Gate", "wing", "Two more gems to choose from with every pick, each with 2 more levels.", Run(Knob.Choices, 2), Run(Knob.FoundLevels, 2)),
			Row(RelicRarity.Boss, "living_core", "Living Core", "heart", "The Core mends by 3 after every fight, and a little all the time.", Run(Knob.HealAfterFight, 3), Run(Knob.CoreRegen, 0.0008)),

			#endregion Boss

			#region Cursed

			Row(RelicRarity.Cursed, "cracked_lens", "Cracked Lens", "status_blind", "Every gem has 45% more attack and reaches 15% less far.", Gem(StatType.Attack, 0.45), Gem(StatType.Range, -0.15)),
			Row(RelicRarity.Cursed, "greedy_ring", "Greedy Ring", "bounty", "Enemies drop 80% more gold. The Core has 5 less health.", Run(Knob.GoldGain, 0.8), Run(Knob.Core, -5)),
			Row(RelicRarity.Cursed, "leaden_crown", "Leaden Crown", "shield", "The Core has 10 more health. Every gem attacks 12% slower.", Run(Knob.Core, 10), Gem(StatType.AttackSpeed, -0.12)),
			Row(RelicRarity.Cursed, "crowded_shelf", "Crowded Shelf", "shelf", "Room for two more gems on the field. Every gem has 15% less attack.", Run(Knob.Slots, 2), Gem(StatType.Attack, -0.15)),

			#endregion Cursed
		};

		static readonly Dictionary<string, RelicDef> byId = all.ToDictionary(r => r.Id);

		public static IReadOnlyList<RelicDef> All => all;
		public static RelicDef Get(string id) => byId.TryGetValue(id, out RelicDef def) ? def : throw new KeyNotFoundException($"No relic '{id}'");
		public static bool TryGet(string id, out RelicDef def) => byId.TryGetValue(id ?? "", out def);
	}
}
