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
		/// <summary>Room for flasks, how many an elite leaves behind, and how much stronger each is.</summary>
		FlaskSlots, FlaskAfterElite, FlaskForce,
		CutChoices, Lexicon,
		/// <summary>Share of the gold in hand that comes on top after a fight.</summary>
		Interest,
		/// <summary>Leaks in each fight that don't hurt.</summary>
		FreeLeaks,
		/// <summary>Fraction on top of what a kept dare pays, and of what enemies take: the big ones, the flying ones, and those that come in the last wave.</summary>
		DareDust, BigHurt, FlyerHurt, LastWaveHurt,
		/// <summary>Fraction off every enemy's speed.</summary>
		Slowdown,
		/// <summary>Attack speed for the first ten seconds of a fight.</summary>
		OpeningSpeed,
		/// <summary>Health the Core mends for every hundred kills.</summary>
		KillMend,
		/// <summary>Enemies below this share of their health fall at once. The big ones don't.</summary>
		Execute,
		LevelCap, SkipDust, CampTrains, TrainLevels, EchoGain,
		/// <summary>Fraction on top of what a leak does.</summary>
		LeakHurt,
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
		/// <summary>The feat (FeatTable) that has to be done before it turns up anywhere; null for one that's there from the start.</summary>
		public string Feat;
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

		internal static double Neighbours(GemInstance gem)
		{
			if (!gem.OnBoard || Game.Inventory == null) return 0;
			int beside = 0;
			foreach (GemInstance other in Game.Inventory.OnBoard) if (Math.Abs(other.X - gem.X) + Math.Abs(other.Y - gem.Y) == 1) beside++;
			return beside;
		}

		static double ElementsOnBoard(GemInstance gem) =>
			!gem.OnBoard || Game.Inventory == null ? 0 : Game.Inventory.OnBoard.SelectMany(g => new[] { g.Def.Element, g.Def.Secondary }).Where(e => e != ElementType.None).Distinct().Count();

		static RelicDef Behind(this RelicDef relic, string feat) { relic.Feat = feat; return relic; }

		static Expedition Here => Game.Expedition;
		static double CoreLost => Here == null ? 0 : Math.Clamp(1 - Here.CoreHealth / Here.CoreMaxHealth, 0, 1);
		static double Dust => (double)(Game.Wallet?.Get(CurrencyKind.Dust) ?? 0);
		static double Kinds => Game.Inventory == null ? 0 : Game.Inventory.OnBoard.Select(g => g.DefId).Distinct().Count();
		static double FreeSlots => Game.Inventory == null ? 0 : Math.Max(0, Game.Inventory.BoardSlots - Game.Inventory.OnBoard.Count());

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

			Row(RelicRarity.Common, "flask_belt", "Flask Belt", "slot", "Room for one more flask.", Run(Knob.FlaskSlots, 1)),
			Row(RelicRarity.Common, "tin_whistle", "Tin Whistle", "opening_blow", "Gems attack 50% faster for the first ten seconds of a fight.", Run(Knob.OpeningSpeed, 0.50)),
			Row(RelicRarity.Common, "burrs", "Pocket Full of Burrs", "status_slow", "Enemies are 8% slower.", Run(Knob.Slowdown, 0.08)),
			Row(RelicRarity.Common, "fly_paper", "Fly Paper", "wing", "Flyers take 45% more damage.", Run(Knob.FlyerHurt, 0.45)),
			Row(RelicRarity.Common, "slingshot", "Slingshot", "giant_slayer", "Elites and bosses take 25% more damage.", Run(Knob.BigHurt, 0.25)),
			Row(RelicRarity.Common, "door_mat", "Door Mat", "perfection", "The first to get through in each fight does no harm.", Run(Knob.FreeLeaks, 1)),
			Row(RelicRarity.Common, "savings_book", "Savings Book", "book", "After a fight, 8% more on the gold you didn't spend.", Run(Knob.Interest, 0.08)),
			Row(RelicRarity.Common, "dare_devil", "Daredevil's Scarf", "flawless", "Dares pay twice the dust.", Run(Knob.DareDust, 1)),
			Row(RelicRarity.Common, "field_kitchen", "Field Kitchen", "farm", "Training at a camp gives 2 more levels.", Run(Knob.TrainLevels, 2)),
			Row(RelicRarity.Common, "picky_eater", "Picky Eater's Spoon", "scrap", "Turning down a gem pays 6 more dust.", Run(Knob.SkipDust, 6)),
			Row(RelicRarity.Common, "ladder", "Folding Ladder", "level", "Gems can go 4 levels higher.", Run(Knob.LevelCap, 4)),
			Row(RelicRarity.Common, "odd_socks", "Odd Socks", "medley", "Every gem has 4% more attack for each kind of gem on the field.", Gem(StatType.Attack, 0.04, _ => Kinds)),
			Row(RelicRarity.Common, "elder_twig", "Elder Twig", "ancient", "Gems of tier 3 and up have 22% more attack.", Gem(StatType.Attack, 0.22, gem => gem.Def.Tier >= 3 ? 1 : 0)),
			Row(RelicRarity.Common, "corner_stone", "Cornerstone", "place", "Gems beside a rock reach 20% further.", Gem(StatType.Range, 0.20, Share.BesideRock)),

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

			Row(RelicRarity.Rare, "scarves", "Matching Scarves", "kinship", "Gems in a team have 30% more attack.", Gem(StatType.Attack, 0.30, gem => Game.Teams?.Of(gem).Any(t => t.Step > 0) == true ? 1 : 0)),
			Row(RelicRarity.Rare, "alembic", "Alembic", "flask", "Flasks work half as much again.", Run(Knob.FlaskForce, 0.50)),
			Row(RelicRarity.Rare, "dregs", "Bottle of Dregs", "royalties", "Every elite leaves a flask behind.", Run(Knob.FlaskAfterElite, 1)),
			Row(RelicRarity.Rare, "headsmans_coin", "Headsman's Coin", "executioner", "Enemies with less than 10% of their health left fall at once. The big ones don't.", Run(Knob.Execute, 0.10)),
			Row(RelicRarity.Rare, "red_thread", "Red Thread", "open_wounds", "Gems have more attack the more the Core is hurt: up to 80%.", Gem(StatType.Attack, 0.80, _ => CoreLost)),
			Row(RelicRarity.Rare, "dust_devil", "Dust Devil", "dust", "Every gem has 1% more attack for each 2 dust you hold, up to 40%.", Gem(StatType.Attack, 0.01, _ => Math.Min(40, Math.Floor(Dust / 2)))),
			Row(RelicRarity.Rare, "empty_chair", "Empty Chair", "shelf", "Every gem has 30% more attack for each gem slot left empty.", Gem(StatType.Attack, 0.30, _ => FreeSlots)),
			Row(RelicRarity.Rare, "leech_stone", "Leech Stone", "second_chance", "The Core mends by 1 for every hundred enemies beaten.", Run(Knob.KillMend, 1)),
			Row(RelicRarity.Rare, "encore", "The Encore", "last_fire", "Whoever comes in the last wave takes 35% more damage.", Run(Knob.LastWaveHurt, 0.35)),
			Row(RelicRarity.Rare, "bedroll", "Good Bedroll", "tempering", "Resting at a camp trains the gems by 2 levels as well.", Run(Knob.CampTrains, 2)),
			Row(RelicRarity.Rare, "magpie", "Magpie's Nest", "curator", "Every gem has 3% more attack for each relic you carry.", Gem(StatType.Attack, 0.03, _ => Here?.Relics.Count ?? 0)).Behind("magpie"),
			Row(RelicRarity.Rare, "fourth_facet", "Fourth Facet", "fine_tools", "One more cut to choose from.", Run(Knob.CutChoices, 1)).Behind("cutter"),
			Row(RelicRarity.Rare, "still_life", "Still Life", "vigil", "Every gem reaches 10% further and has 20% more attack. One rock less.", Gem(StatType.Range, 0.10), Gem(StatType.Attack, 0.20), Run(Knob.Rocks, -1)).Behind("flawless"),
			Row(RelicRarity.Rare, "storm_glass", "Storm Glass", "beacon", "Every gem has 12% more attack for each flask you carry.", Gem(StatType.Attack, 0.12, _ => Here?.Flasks.Count ?? 0)).Behind("chemist"),
			Row(RelicRarity.Rare, "family_tree", "Family Tree", "lineage", "Fused gems have 25% more attack.", Gem(StatType.Attack, 0.25, gem => gem.Def.Source == GemSource.Fusion ? 1 : 0)).Behind("fuser"),
			Row(RelicRarity.Rare, "heavy_hand", "Heavy Hand", "hit", "Every gem has 45% more attack and attacks 15% slower.", Gem(StatType.Attack, 0.45), Gem(StatType.AttackSpeed, -0.15)).Behind("elites"),
			Row(RelicRarity.Rare, "echo_shell", "Echo Shell", "momentum", "A run with this in it earns 25% more echoes.", Run(Knob.EchoGain, 0.25)).Behind("veteran"),

			#endregion Rare

			#region Boss

			Row(RelicRarity.Boss, "grand_plinth", "Grand Plinth", "grand_design", "Room for two more gems on the field.", Run(Knob.Slots, 2)),
			Row(RelicRarity.Boss, "titans_core", "Titan's Core", "core", "The Core has 12 more health.", Run(Knob.Core, 12)),
			Row(RelicRarity.Boss, "time_crystal", "Time Crystal", "clock", "Every gem attacks 30% faster.", Gem(StatType.AttackSpeed, 0.30)),
			Row(RelicRarity.Boss, "glass_heart", "Glass Heart", "opening_blow", "Every gem has 65% more attack. The Core has 6 less health.", Gem(StatType.Attack, 0.65), Run(Knob.Core, -6)),
			Row(RelicRarity.Boss, "golden_idol", "Golden Idol", "mint", "Enemies drop twice the gold. Shops charge half as much again.", Run(Knob.GoldGain, 1.0), Run(Knob.Discount, -0.5)),
			Row(RelicRarity.Boss, "open_gate", "The Open Gate", "wing", "Two more gems to choose from with every pick, each with 2 more levels.", Run(Knob.Choices, 2), Run(Knob.FoundLevels, 2)),
			Row(RelicRarity.Boss, "living_core", "Living Core", "heart", "The Core mends by 3 after every fight, and a little all the time.", Run(Knob.HealAfterFight, 3), Run(Knob.CoreRegen, 0.0008)),

			Row(RelicRarity.Boss, "philosophers_flask", "Philosopher's Flask", "crystal", "Room for two more flasks, and they work twice as well.", Run(Knob.FlaskSlots, 2), Run(Knob.FlaskForce, 1.0)),
			Row(RelicRarity.Boss, "iron_harvest", "Iron Harvest", "bounty", "Elites and bosses take 60% more damage.", Run(Knob.BigHurt, 0.60)),
			Row(RelicRarity.Boss, "mountain_pass", "Mountain Pass", "forge_architect", "Five more rocks. Enemies are 10% slower.", Run(Knob.Rocks, 5), Run(Knob.Slowdown, 0.10)),
			Row(RelicRarity.Boss, "eagles_nest", "Eagle's Nest", "skyward", "Every gem reaches 25% further.", Gem(StatType.Range, 0.25)),
			Row(RelicRarity.Boss, "crown_of_ones", "Crown of Ones", "signature", "The only gem of its kind on the field has 60% more attack.", Gem(StatType.Attack, 0.60, gem => gem.OnBoard && Share.PerTwin(gem) == 0 ? 1 : 0)).Behind("words"),
			Row(RelicRarity.Boss, "perpetual_ember", "Perpetual Ember", "zone", "Every gem has 12% more attack for each act behind you, and 12% now.", Gem(StatType.Attack, 0.12, _ => 1 + (Here?.Act ?? 0))).Behind("beyond"),
			Row(RelicRarity.Boss, "midas_pick", "Midas Pick", "gold", "After a fight, a quarter more on the gold you didn't spend.", Run(Knob.Interest, 0.25)).Behind("heat"),

			#endregion Boss

			#region Cursed

			Row(RelicRarity.Cursed, "cracked_lens", "Cracked Lens", "status_blind", "Every gem has 45% more attack and reaches 15% less far.", Gem(StatType.Attack, 0.45), Gem(StatType.Range, -0.15)),
			Row(RelicRarity.Cursed, "greedy_ring", "Greedy Ring", "bounty", "Enemies drop 80% more gold. The Core has 5 less health.", Run(Knob.GoldGain, 0.8), Run(Knob.Core, -5)),
			Row(RelicRarity.Cursed, "leaden_crown", "Leaden Crown", "shield", "The Core has 10 more health. Every gem attacks 12% slower.", Run(Knob.Core, 10), Gem(StatType.AttackSpeed, -0.12)),
			Row(RelicRarity.Cursed, "crowded_shelf", "Crowded Shelf", "shelf", "Room for two more gems on the field. Every gem has 15% less attack.", Run(Knob.Slots, 2), Gem(StatType.Attack, -0.15)),

			Row(RelicRarity.Cursed, "loud_boots", "Loud Boots", "speed", "Every gem attacks 30% faster. Enemies are 10% faster too.", Gem(StatType.AttackSpeed, 0.30), Run(Knob.Slowdown, -0.10)),
			Row(RelicRarity.Cursed, "thin_walls", "Thin Walls", "alert", "Every gem has 40% more attack. Leaks hurt half as much again.", Gem(StatType.Attack, 0.40), Run(Knob.LeakHurt, 0.5)),
			Row(RelicRarity.Cursed, "stuck_drawer", "Stuck Drawer", "storage", "Gems you find have 5 more levels. Room for 6 fewer in storage.", Run(Knob.FoundLevels, 5), Run(Knob.Storage, -6)),
			Row(RelicRarity.Cursed, "blindfold", "Blindfold", "status_confuse", "Every gem has 25% more chance to crit. One gem fewer to choose from.", Gem(StatType.CritChance, 0.25), Run(Knob.Choices, -1)),
			Row(RelicRarity.Cursed, "debt", "The Debt", "mint", "Shops take half. The Core has 7 less health.", Run(Knob.Discount, 0.5), Run(Knob.Core, -7)),

			#endregion Cursed
		};

		static readonly Dictionary<string, RelicDef> byId = all.ToDictionary(r => r.Id);

		public static IReadOnlyList<RelicDef> All => all;
		public static RelicDef Get(string id) => byId.TryGetValue(id, out RelicDef def) ? def : throw new KeyNotFoundException($"No relic '{id}'");
		public static bool TryGet(string id, out RelicDef def) => byId.TryGetValue(id ?? "", out def);
	}
}
