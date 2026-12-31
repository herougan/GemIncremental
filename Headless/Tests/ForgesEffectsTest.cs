using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Text.RegularExpressions;
using ForgesTests; using GemTD; using TowerDefence.Entity; using TowerDefence.Entity.Monster; using TowerDefence.Entity.Skills; using TowerDefence.Entity.Skills.Buffs; using TowerDefence.Entity.Tower; using TowerDefence.Stats; using UnityEngine; using Util.Maths; using static ForgesTests.Check;

/// <summary>What a purchase does to gems already on the field, to hits, and to income.</summary>
static class ForgesEffectsTest
{
	static readonly EnemyDef common = new() { Id = "c", Name = "Common", Role = EnemyRole.Common, Gold = 2 }, boss = new() { Id = "b", Name = "Boss", Role = EnemyRole.Boss }, elite = new() { Id = "e", Name = "Elite", Role = EnemyRole.Elite },
		flyer = new() { Id = "f", Name = "Flyer", Flying = true }, icy = new() { Id = "i", Name = "Icy", Weakness = { [ElementType.Fire] = 1.5, [ElementType.Ice] = 0.5 } };

	static double Attack(Tower tower) => (double)tower.GetStat(StatType.Attack);
	/// <summary>The first number in an effect line, as a fraction if it's a percentage.</summary>
	static double Shown(ForgeNode node)
	{
		Match match = Regex.Match(node.EffectAt(node.Level), @"([\d,.]+)(%?)");
		double number = double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
		return match.Groups[2].Value == "%" ? number / 100 : number;
	}

	static int Main()
	{
		CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
		Generic(); ByElement(); ByType(); ByPlace(); OnHit(); Caps(); Upkeep(); Income(); Saving();
		return Bad;
	}

	static void Generic()
	{
		Bench b = new Bench();
		GemInstance ruby = b.Gem("ruby", 1, 1, 35); Tower tower = b.Field(ruby);
		b.Gem("sapphire", 5, 5);
		Near("an untouched gem has its own numbers", Attack(tower), 100);

		// Every node with a stat that applies to this gem as it stands: the change on the live Tower is what the text says.
		foreach (var (forge, id, stat, times) in new (IForge, string, StatType, double)[]
		{
			(b.Set.Foundry, "attack", StatType.Attack, 1), (b.Set.Foundry, "attack_speed", StatType.AttackSpeed, 1), (b.Set.Foundry, "range", StatType.Range, 1), (b.Set.Foundry, "masterwork", StatType.Attack, 1),
			(b.Set.Foundry, "tempering", StatType.Attack, 3), (b.Set.Foundry, "medley", StatType.Attack, 2), (b.Set.Attunement, "harmony", StatType.Attack, 1), (b.Set.Attunement, "fire", StatType.Attack, 1),
			(b.Set.Architect, "grand_design", StatType.Attack, 1), (b.Set.Research, "curator", StatType.Attack, 2), (b.Set.Research, "cartography", StatType.Attack, 5000 / Balance.RoundsPerZone), (b.Set.Research, "theory", StatType.Attack, 1), (b.Set.Research, "solitude", StatType.Attack, 1),
		})
		{
			ForgeNode node = ((Player.Forge)forge).Node(id);
			double before = (double)tower.GetStat(stat);
			bool bought = b.Buy(forge, id);
			if (forge == b.Set.Research) { Near($"{id}: nothing yet while it's being studied", (double)tower.GetStat(stat), before); b.Now += TimeSpan.FromDays(5); b.Set.Research.Settle(); }
			double after = (double)tower.GetStat(stat);
			T($"{id}: \"{node.EffectAt(1)}\" is what a live gem gets, at once", bought && Near(after / before, 1 + Shown(node) * times, 1e-4), $"x{after / before}");
			EntityManager.MarkEnhancementsDirty(); EntityManager.MarkEnhancementsDirty(); b.Inventory.Touch();
			Near($"{id}: and only once", (double)tower.GetStat(stat), after);
		}
		foreach (var (id, stat, times) in new[] { ("crit_chance", StatType.CritChance, 1), ("crit_damage", StatType.CritDamage, 1), ("momentum", StatType.CritDamage, 5000 / Balance.RoundsPerZone) })
		{
			double before = (double)tower.GetStat(stat);
			b.Buy(b.Set.Foundry, id, 3);
			Near($"{id}: adds what it says", (double)tower.GetStat(stat) - before, Shown(b.Set.Foundry.Node(id)) * times, 1e-4);
		}
		Near("a gem fielded later gets the same as one that was there", Attack(b.Field(ruby)), Attack(tower));
		Near("a gem can be read without a Tower", (double)GemBonuses.Stat(ruby, StatType.Attack, 100), Attack(tower));

		Monster monster = b.Enemy(common);
		Near("enemies get none of it", (double)monster.GetStat(StatType.Attack), 0);

		Bench poor = new Bench(false);
		Tower idle = poor.Field(poor.Gem("ruby", 1, 1));
		T("no money, no level, no change", !poor.Set.Foundry.Buy(poor.Set.Foundry.Node("attack")) && poor.Set.Foundry.Node("attack").Level == 0 && Attack(idle) == 100);
		Bench early = new Bench(true, 10);
		T("a node that hasn't opened can't be bought", !early.Set.Foundry.Buy(early.Set.Foundry.Node("masterwork")) && early.Set.Foundry.Affordable(early.Set.Foundry.Node("masterwork")) == 0);
		T("a capped node stops at its cap", early.Set.Foundry.Buy(early.Set.Foundry.Node("attack_speed"), 100) && !early.Set.Foundry.Buy(early.Set.Foundry.Node("attack_speed")) && !early.Set.Architect.Buy(early.Set.Architect.Node("slots"), 21));
	}

	static void ByElement()
	{
		Bench b = new Bench();
		Tower fire = b.Field(b.Gem("ruby")), ice = b.Field(b.Gem("sapphire")), both = b.Field(b.Gem("tanzanite"));
		b.Buy(b.Set.Attunement, "ice", 5);
		double five = 1 + b.Set.Attunement.Bonus(ElementType.Ice);
		T("all Ice damage up reaches Ice gems and not Fire ones", Near(Attack(ice), 100 * five) && Attack(fire) == 100);
		Near("a Fire and Ice gem uses its Ice", Attack(both), 100 * five);
		b.Buy(b.Set.Attunement, "fire", 9);
		Near("or whichever is stronger, not both", Attack(both), 100 * (1 + b.Set.Attunement.Bonus(ElementType.Fire)));
		double before = Attack(both), pure = Attack(fire);
		b.Buy(b.Set.Attunement, "duality");
		T("Duality is for two-element gems", Attack(both) > before && Attack(fire) == pure);
	}

	static void ByType()
	{
		Bench b = new Bench(best: 104); var cutter = b.Set.GemCutter;
		GemInstance ruby = b.Gem("ruby", 1, 1); Tower tower = b.Field(ruby), twin = b.Field(b.Gem("ruby")), other = b.Field(b.Gem("sapphire", 9, 9));
		T("the cutter lists types on the board, not all of them", cutter.Nodes.Select(n => n.Id).Intersect(GemLibrary.All.Select(g => g.Id)).OrderBy(id => id).SequenceEqual(new[] { "ruby", "sapphire" }));
		cutter.Buy(cutter.MasteryOf("ruby"), 9);
		Near("mastery reaches every copy", Attack(tower), 100 * (1 + Shown(cutter.MasteryOf("ruby"))), 1e-4);
		T("in storage too, and no other type", Attack(twin) == Attack(tower) && Attack(other) == 100);
		double nine = Attack(tower);
		cutter.Buy(cutter.MasteryOf("ruby"));
		T("the tenth level earns the first mark", cutter.Rank("ruby") == 1 && Near(Attack(tower), 100 * (1 + cutter.MasteryOf("ruby").Value) * 1.2) && Attack(tower) > nine * 1.2, $"{Attack(tower)}");
		cutter.Buy(cutter.MasteryOf("sapphire"), 25);
		T("marks follow shape and element: Sapphire crits, then reaches further", Near((double)other.GetStat(StatType.CritChance), 0.15) && Near((double)other.GetStat(StatType.Range), 3 * 1.12) && cutter.Rank("sapphire") == 2);
		T("a type never found can't be mastered", !cutter.IsUnlocked(cutter.MasteryOf("carnelian")) && !cutter.Buy(cutter.MasteryOf("carnelian")));
		T("an unknown type is null, not an error", cutter.MasteryOf("no_such_gem") == null && cutter.Rank("no_such_gem") == 0);

		b.Gem("opal"); b.Gem("carnelian");
		string Ids(IEnumerable<ForgeNode> nodes) => string.Join(",", nodes.Select(n => n.Id));
		T("Find with nothing given: all found, board first, best mastered first", Ids(cutter.Find()) == "sapphire,ruby,opal,carnelian", Ids(cutter.Find()));
		T("Find by part of a name, element, tier", Ids(cutter.Find("PAL")) == "opal" && Ids(cutter.Find(element: ElementType.Fire)) == "ruby,carnelian" && Ids(cutter.Find(tier: 2)) == "carnelian" && cutter.Find("zzz").Count == 0);
		cutter.Pin("opal", true);
		T("a pinned type stays on the front page", cutter.IsPinned("opal") && cutter.Nodes.Any(n => n.Id == "opal"));
		T("Game.NodeValue finds a listed type", Game.NodeValue(ForgeId.GemCutter, "ruby") == cutter.MasteryOf("ruby").Value);

		// A support gem never attacks, so its mastery has to be felt by the gems around it.
		GemInstance opal = b.Gem("opal", 1, 3), far = b.Gem("sapphire", 9, 1); Tower out_ = b.Field(far); double near = Attack(tower), distant = Attack(out_);
		cutter.Buy(cutter.MasteryOf("opal"), 4);
		T("a support gem's mastery strengthens what its aura gives its neighbours, and only them", Near(Attack(tower) / near, 1 + 0.2 * cutter.MasteryOf("opal").Value) && Attack(out_) == distant, $"{Attack(tower) / near}");
		b.Gem("opal", 1, 2); Near("a second of the same type adds nothing", Attack(tower) / near, 1 + 0.2 * cutter.MasteryOf("opal").Value);
		cutter.Buy(cutter.MasteryOf("opal"), 6);
		T("its marks are aura strength too, and say so", Near(Attack(tower) / near, 1 + 0.2 * (cutter.MasteryOf("opal").Value + 0.25)) && cutter.Marks("opal").All(m => m.Contains("aura")), $"{Attack(tower) / near}");
		foreach (GemInstance gem in b.Inventory.Gems.Where(g => g.DefId == "opal")) gem.OnBoard = false; b.Inventory.Touch();
		Near("and it goes when they do", Attack(tower), near);

		b.Run.Best = 5000;
		double unsigned = Attack(other); b.Buy(cutter, "signature"); b.Buy(cutter, "grand_cut");
		Near("Signature counts Sapphire's two marks, Grand Cut waits for the third", Attack(other) / unsigned, 1.06);
		cutter.Buy(cutter.MasteryOf("sapphire"), 24); unsigned = Attack(other); cutter.Buy(cutter.MasteryOf("sapphire"));
		T("which brings half as much attack again, one more Signature and Grand Cut", cutter.Rank("sapphire") == 3 && Attack(other) / unsigned > 1.5 * 1.05 * 1.09 / 1.06, $"{Attack(other) / unsigned}");
		Tower child = b.Field(b.Gem("tanzanite")); double bare = Attack(child);
		b.Buy(cutter, "lineage", 10);
		Near("Lineage hands on half of the best ingredient, not the sum", Attack(child) / bare, 1 + 0.5 * Math.Max(cutter.MasteryOf("ruby").Value, cutter.MasteryOf("sapphire").Value));
		double full = (double)cutter.Cost(cutter.MasteryOf("opal"), 30);
		b.Buy(cutter, "fine_tools", 25);
		T("Fine Tools halves the price it shows and the price it takes", Near((double)cutter.Cost(cutter.MasteryOf("opal"), 30), full / 2, 0.01) && Near((double)cutter.MasteryOf("opal").CostAt(20), (double)cutter.MasteryOf("carnelian").CostAt(20) * 1.6, 0.02));
	}

	static void ByPlace()
	{
		Bench b = new Bench();
		GemInstance ruby = b.Gem("ruby", 5, 5); Tower tower = b.Field(ruby);
		b.Buy(b.Set.Architect, "cornerstone");
		Near("no rock, no Cornerstone", Attack(tower), 100);
		b.Board.PlaceRock(new Vector2Int(5, 6));
		Near("a rock beside it counts the moment it's laid", Attack(tower), 105);
		b.Board.RemoveRock(new Vector2Int(5, 6));
		Near("and stops when it's lifted", Attack(tower), 100);

		b.Buy(b.Set.Sanctum, "hallowed_ground");
		Near("far from the Core, nothing", Attack(tower), 100);
		b.Board.Core = new Vector2Int(7, 5); b.Inventory.Touch();
		Near("near the Core, Hallowed Ground", Attack(tower), 102);

		double pace = (double)tower.GetStat(StatType.AttackSpeed); b.Buy(b.Set.Sanctum, "beacon", 2);
		Near("and Beacon", (double)tower.GetStat(StatType.AttackSpeed), pace * 1.01);

		b.Buy(b.Set.GemCutter, "twin_cut", 5);
		Near("one of a kind, no Twin Cut", Attack(tower), 102);
		GemInstance second = b.Gem("ruby", 5, 9);
		Near("a second copy strengthens the first", Attack(tower), 102 * 1.05);
		second.OnBoard = false; b.Inventory.Touch();
		Near("until it goes back to storage", Attack(tower), 102);

		b.Buy(b.Set.Research, "kinship"); b.Buy(b.Set.Research, "solitude"); b.Now += TimeSpan.FromDays(9); b.Set.Research.Settle();
		Near("alone, a gem has Solitude", Attack(tower), 102 * 1.08);
		b.Gem("tanzanite", 6, 5);
		Near("beside a gem sharing Fire, Kinship instead", Attack(tower), 102 * 1.03);
	}

	static void OnHit()
	{
		Bench b = new Bench();
		Tower tower = b.Field(b.Gem("ruby", 1, 1)); Tower stranger = new Tower(ScriptableObject.CreateInstance<TowerPlan>());
		Monster plain = b.Enemy(common), big = b.Enemy(boss), middling = b.Enemy(elite), high = b.Enemy(flyer), cold = b.Enemy(icy);
		foreach (Monster m in new[] { plain, big, middling, high, cold }) m.StatBlock.Health.Deplete(500); // neither unhurt nor nearly dead
		Near("a bare hit is a bare hit", b.Hit(tower, plain), 1);

		void Case(IForge forge, string id, Monster yes, Monster no, ElementType element = ElementType.None)
		{
			double yesBefore = b.Hit(tower, yes, element), noBefore = no == null ? 1 : b.Hit(tower, no, element);
			b.Buy(forge, id);
			if (forge == b.Set.Research) { b.Now += TimeSpan.FromDays(5); b.Set.Research.Settle(); }
			ForgeNode node = ((Player.Forge)forge).Node(id);
			T($"{id}: \"{node.EffectAt(1)}\", and only then", node.Level == 1 && Near(b.Hit(tower, yes, element) / yesBefore, 1 + Shown(node), 1e-4) && (no == null || Near(b.Hit(tower, no, element), noBefore)));
		}
		Case(b.Set.Foundry, "giant_slayer", big, plain);
		Case(b.Set.Research, "last_fire", middling, plain);
		Case(b.Set.Research, "skyward", high, plain);
		Case(b.Set.Attunement, "weakness", cold, plain, ElementType.Fire);
		Near("Raw Nerve does nothing with an element it isn't weak to", b.Hit(tower, cold, ElementType.Ice), 1);
		Monster fresh = b.Enemy(common), dying = b.Enemy(common); dying.StatBlock.Health.Deplete(750);
		Case(b.Set.Foundry, "opening_blow", fresh, plain);
		Case(b.Set.Research, "executioner", dying, plain);
		Monster burning = b.Enemy(common); burning.StatBlock.Health.Deplete(500);
		BuffPlan ailment = ScriptableObject.CreateInstance<BuffPlan>(); ailment.Name = "Ailment"; ailment.IsPositive = false; ailment.Duration = 5;
		burning.ApplyBuff(Buff.Create(ailment, tower));
		Case(b.Set.Research, "open_wounds", burning, plain);
		Near("none of it changes the attack on the stat panel", Attack(tower), 100);

		b.Buy(b.Set.Sanctum, "last_stand"); b.Buy(b.Set.Sanctum, "vigil");
		Near("a whole Core: Vigil, no Last Stand", b.Hit(tower, plain), 1.03);
		b.Run.CoreHealth = 5;
		Near("three quarters gone: that much of Last Stand, no Vigil", b.Hit(tower, plain), 1 + 0.05 * 0.75);
		Near("a Tower that stands for no gem gets nothing", b.Hit(stranger, big), 1);

		b.Run.CoreHealth = 5; double core = 1 + 0.05 * 0.75; // the Core's state is no business of the enemy's, so it stays
		Near("a readout with no enemy in it counts nothing about the enemy", b.Hit(tower, null), core);
		GemInstance gem = tower.Gem; Runeforge forge = b.Set.Runeforge;
		foreach (AffixRow row in RuneTable.Affixes.Where(row => row.When != null))
		{
			Rune rune = forge.Gain(); rune.Affixes.Clear(); rune.Affixes.Add(new RuneAffix { Key = row.Key, Stat = row.Stat, Value = 1 }); forge.Socket(gem, rune);
			Near($"nor does a rune's \"{row.Key}\" line", b.Hit(tower, null), core);
			forge.Unsocket(gem, rune);
		}
	}

	static void Caps()
	{
		Bench b = new Bench();
		Tower tower = b.Field(b.Gem("ruby", 1, 1));
		double Speed() => (double)tower.GetStat(StatType.AttackSpeed); double Range() => (double)tower.GetStat(StatType.Range);
		void Pile(StatType stat, double times) => tower.RegisterStatMod(new StatMod(times, stat, MathOperation.Multiply));
		b.Buy(b.Set.Foundry, "attack_speed", 100);
		Near("attack speed counts in full up to double", Speed(), 2);
		Pile(StatType.AttackSpeed, 1.5); double three = Speed();
		T("then less and less", three > 2.5 && three < 3, three.ToString());
		Pile(StatType.AttackSpeed, 1000);
		T("and never past four times", Speed() > three && Speed() <= StatCaps.SpeedHard, Speed().ToString());
		Pile(StatType.Range, 1000);
		T("range never past double", Range() > 5 && Range() <= 3 * StatCaps.RangeHard, Range().ToString());
		Pile(StatType.AttackSpeed, 1e-9);
		T("a slow still slows", Speed() < 0.01);
		tower.RegisterStatMod(new StatMod(5, StatType.CritChance, MathOperation.Add));
		Near("critical chance stops at certain", (double)tower.GetStat(StatType.CritChance), 1);
		Near("a fast gem keeps to the shot limit", (double)StatCaps.Limit(StatType.AttackSpeed, 5, 1000), StatCaps.SpeedMost);
		Near("unless it was born faster", (double)StatCaps.Limit(StatType.AttackSpeed, 15, 15), 15);
	}

	static void Upkeep()
	{
		Bench b = new Bench();
		Tower tower = b.Field(b.Gem("ruby", 1, 1));
		b.Buy(b.Set.Foundry, "attack", 10); double had = Attack(tower);
		b.Set.Install(); b.Set.Install();
		Near("installing again doesn't count anything twice", Attack(tower), had);
		b.Set.Uninstall();
		Near("uninstalling takes it all back", Attack(tower), 100);
		Bench next = new Bench();
		Tower fresh = next.Field(next.Gem("ruby", 1, 1));
		Near("a new game starts clean", Attack(fresh), 100);
		next.Buy(next.Set.Foundry, "attack");
		double left = Attack(fresh); EntityManager.Despawn(fresh); next.Buy(next.Set.Foundry, "attack", 5);
		var kept = (System.Collections.IDictionary)typeof(EntityManager).GetField("enhanced", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
		T("a Tower that has left the field is forgotten", Attack(fresh) == left && !kept.Contains(fresh));

		int bought = 0, changed = 0; GameEvents.ForgeBought += (f, n) => bought++; next.Set.Treasury.Changed += () => changed++;
		next.Buy(next.Set.Treasury, "gold_gain", 7);
		T("one purchase, one event", bought == 1 && changed == 1 && next.Set.Treasury.Node("gold_gain").Level == 7);

		var inventory = new FakeInventory(); Game.Inventory = inventory; Bench.Tick();
		int before = changed; GemInstance gem = inventory.Grant("ruby", GrantReason.Other); gem.OnBoard = true;
		T("an inventory that turns up late is followed from the next tick", next.Set.GemCutter.Nodes.Any(n => n.Id == "ruby"));
	}

	static void Income()
	{
		Bench b = new Bench(); double gold = 0, dust = 0;
		b.Wallet.Fill();
		foreach (var (forge, id, levels) in new (IForge, string, int)[] { (b.Set.Treasury, "stage_purse", 4), (b.Set.Treasury, "prospecting", 5), (b.Set.Treasury, "lucky_kills", 40), (b.Set.Sanctum, "flawless", 1) }) b.Buy(forge, id, levels);
		void Zero() { b.Wallet.Set(CurrencyKind.Gold, 0); b.Wallet.Set(CurrencyKind.Dust, 0); }
		void Read() { gold = (double)b.Wallet.Get(CurrencyKind.Gold); dust = (double)b.Wallet.Get(CurrencyKind.Dust); }

		Zero(); GameEvents.RaiseStageCleared(3); Read();
		Near("Stage Purse pays its minutes", gold, 100);
		Zero(); GameEvents.RaiseRoundStarted(100); GameEvents.RaiseRoundCleared(100); Read();
		T("a clean round pays Flawless, and Prospecting its Dust", Near(gold, 1) && Near(dust, 0.1 * (double)Balance.DustScale(100)), $"{gold} {dust}");
		Zero(); GameEvents.RaiseRoundStarted(100); GameEvents.RaiseEnemyLeaked(common, default); GameEvents.RaiseRoundCleared(100); Read();
		Near("a leak loses it", gold, 0);
		b.Set.Treasury.Random = new System.Random(5); b.Run.Round = 0; Zero();
		for (int i = 0; i < 20000; i++) GameEvents.RaiseEnemyKilled(common, default);
		Read();
		Near("Lucky Coin pays about a tenth of kills nine times over again", gold / (20000 * common.Gold), 0.1 * 9, 0.06);

		Bench c = new Bench(); c.Buy(c.Set.Treasury, "bounty", 3); c.Wallet.Set(CurrencyKind.Gold, 0);
		GameEvents.RaiseEnemyKilled(common, default); double nothing = (double)c.Wallet.Get(CurrencyKind.Gold); GameEvents.RaiseEnemyKilled(boss, default);
		T("Bounty pays its share of a boss and nothing for a common enemy", nothing == 0 && Near((double)c.Wallet.Get(CurrencyKind.Gold), 0.3 * boss.Gold), $"{c.Wallet.Get(CurrencyKind.Gold)}");
	}

	static void Saving()
	{
		Bench b = new Bench(); FakeSave save = new FakeSave(); Game.Save = save; Bench.Tick(); Bench.Tick();
		T("each forge joins the save once, under its own key", save.Parts.Count == 13 && save.Parts.Select(p => p.SaveKey).Distinct().Count() == 13);
		b.Gem("ruby"); b.Gem("opal");
		foreach (Player.Forge forge in b.Set.All) foreach (ForgeNode node in forge.Nodes.ToList()) if (forge != b.Set.Research) forge.Buy(node, node.MaxLevel == 1 ? 1 : 2);
		b.Set.GemCutter.Buy(b.Set.GemCutter.MasteryOf("opal"), 12); b.Set.GemCutter.Pin("opal", true);
		string[] saved = b.Set.All.Select(f => f.Save()).ToArray(); double strength = Attack(b.Field(b.Gem("ruby", 1, 1)));

		Bench next = new Bench();
		for (int i = 0; i < saved.Length; i++) next.Set.All[i].Load(saved[i]);
		next.Gem("opal"); Tower tower = next.Field(next.Gem("ruby", 1, 1));
		T("levels come back as they were", next.Set.All.Zip(b.Set.All, (x, y) => x.Nodes.Where(n => y.Node(n.Id) != null).All(n => n.Level == y.Node(n.Id).Level)).All(same => same) && next.Set.GemCutter.Rank("opal") == 1 && next.Set.GemCutter.IsPinned("opal"));
		Near("and so does what they give", Attack(tower), strength);
		T("saving again gives the same text", next.Set.All.Select(f => f.Save()).SequenceEqual(saved));
		next.Set.Foundry.Load(null);
		T("loading nothing starts from nothing, on the field too", next.Set.Foundry.Nodes.All(n => n.Level == 0) && Attack(tower) < strength);
		next.Set.Foundry.Load("{\"Nodes\":[{\"Id\":\"attack_speed\",\"Level\":900},{\"Id\":\"gone\",\"Level\":3},{\"Id\":\"attack\",\"Level\":-4}]}");
		T("a level past the cap is trimmed, an unknown node skipped", next.Set.Foundry.Node("attack_speed").Level == 100 && next.Set.Foundry.Node("attack").Level == 0);
	}
}
