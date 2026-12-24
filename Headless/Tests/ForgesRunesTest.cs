using System; using System.Collections.Generic; using System.Linq;
using ForgesTests; using GemTD; using TowerDefence.Entity.Monster; using TowerDefence.Entity.Tower; using TowerDefence.Stats; using Util.Maths; using static ForgesTests.Check;

/// <summary>Runes: making them, wearing them, what they do, and that none is ever lost or doubled.</summary>
static class ForgesRunesTest
{
	static double Attack(Tower tower) => (double)tower.GetStat(StatType.Attack);
	static Rune Make(Bench b, string key, double value, ElementType element = ElementType.None, int rarity = 0)
	{
		Rune rune = b.Set.Runeforge.Gain();
		AffixRow row = RuneTable.Get(key);
		rune.Rarity = rarity; rune.Affixes.Clear(); rune.Affixes.Add(new RuneAffix { Key = key, Stat = row.Stat, Element = element, Value = value });
		return rune;
	}

	static int Main()
	{
		Making(); Wearing(); Effects(); Saving(); NeverLost();
		return Bad;
	}

	static void Making()
	{
		Bench b = new Bench(best: 400); Runeforge forge = b.Set.Runeforge; forge.Random = new System.Random(3);
		int crafted = 0; GameEvents.RuneCrafted += r => crafted++;
		ddouble dust = 1e6; b.Wallet.Set(CurrencyKind.Dust, dust); double price = (double)forge.CraftCost;
		Rune rune = forge.Craft();
		T("forging costs what it says and tells everyone", rune != null && Near((double)b.Wallet.Get(CurrencyKind.Dust), 1e6 - price) && crafted == 1 && forge.Runes.Count == 1);
		T("a rune has a name, a power and lines with text", !string.IsNullOrEmpty(rune.Name) && rune.Power == 20 && rune.Affixes.Count >= 1 && rune.Affixes.All(a => a.Text.Any(char.IsDigit) && !a.Text.Contains("{")), rune.Name);
		while (forge.Runes.Count < forge.RuneCapacity) forge.Craft();
		double before = (double)b.Wallet.Get(CurrencyKind.Dust);
		T("a full rack stops forging, free of charge", forge.Craft() == null && (double)b.Wallet.Get(CurrencyKind.Dust) == before && forge.RuneCapacity == RuneTable.StartingCapacity);
		T("but never turns away a rune that was found", forge.Gain() != null && forge.Runes.Count == forge.RuneCapacity + 1);
		b.Buy(forge, "rune_capacity", 2);
		T("Rune Rack makes room", forge.RuneCapacity == RuneTable.StartingCapacity + 10 && forge.Craft() != null);
		T("no line twice on one rune", forge.Runes.All(r => r.Affixes.Select(a => a.Key).Distinct().Count() == r.Affixes.Count));
		T("elemental lines name an element, others don't", forge.Runes.SelectMany(r => r.Affixes).All(a => (a.Element != ElementType.None) == RuneTable.Get(a.Key).Elemental));

		b.Wallet.Fill();
		Rune target = forge.Runes.First(r => r.Rarity >= 1); b.Run.Best = 800; string old = string.Join("|", target.Affixes.Select(a => a.Text)); int lines = target.Affixes.Count;
		T("a reroll keeps the rune, its rarity and its number of lines, at today's power", forge.Reroll(target) && target.Power == 40 && target.Affixes.Count == lines && string.Join("|", target.Affixes.Select(a => a.Text)) != old);
		target.Locked = true;
		T("a locked rune can't be rerolled or melted", !forge.Reroll(target) && !forge.Melt(target) && forge.Runes.Contains(target));
		target.Locked = false;
		b.Buy(forge, "careful_hands");
		bool kept = true;
		for (int i = 0; i < 40; i++)
		{
			RuneAffix best = target.Affixes.OrderByDescending(a => a.Value / RuneTable.Get(a.Key).Max).First();
			kept &= forge.Reroll(target) && target.Affixes.Contains(best);
		}
		T("Careful Hands keeps the best line, reroll after reroll", kept && target.Affixes.Count == lines);

		int count = forge.Runes.Count; b.Wallet.Set(CurrencyKind.Dust, 0); double melt = (double)forge.MeltValue(target);
		T("melting pays what it says, once", forge.Melt(target) && !forge.Melt(target) && Near((double)b.Wallet.Get(CurrencyKind.Dust), melt) && forge.Runes.Count == count - 1);

		b.Wallet.Fill(); double plain = Expected(b);
		b.Buy(forge, "rune_luck", 40); b.Buy(forge, "thrift", 20); double lucky = Expected(b);
		T("forging just to melt always loses Dust, even at the best odds", plain < 0.6 && lucky < 0.95, $"{plain:0.##}, {lucky:0.##}");
		double[] odds = forge.RarityOdds(); int[] seen = new int[5]; b.Buy(forge, "rune_capacity", 28);
		for (int i = 0; i < 20000; i++) { Rune r = forge.Gain(); seen[r.Rarity]++; forge.Melt(r); }
		T("rarities turn up as often as the odds say", Enumerable.Range(0, 5).All(i => Math.Abs(seen[i] / 20000.0 - odds[i]) < 0.015) && Near(odds.Sum(), 1), string.Join(" ", seen));
		b.Set.Runeforge.Random = new System.Random(1); b.Buy(forge, "rune_finder", 20); int had = forge.Runes.Count;
		for (int i = 0; i < 1000; i++) GameEvents.RaiseStageCleared(i);
		T("Runefinder turns up runes as often as it says", Math.Abs((forge.Runes.Count - had) / 1000.0 - 0.6) < 0.05, $"{forge.Runes.Count - had}");
	}

	/// <summary>What melting a new rune returns on average, as a share of its price.</summary>
	static double Expected(Bench b)
	{
		Runeforge forge = b.Set.Runeforge; double[] odds = forge.RarityOdds(); double back = 0;
		for (int i = 0; i < odds.Length; i++) back += odds[i] * (double)forge.MeltValue(new Rune { Rarity = i, Power = (int)(b.Run.Best / RuneTable.RoundsPerPower) });
		return back / (double)forge.CraftCost;
	}

	static void Wearing()
	{
		Bench b = new Bench(); Runeforge forge = b.Set.Runeforge;
		GemInstance ruby = b.Gem("ruby", 1, 1), high = b.Gem("high7", 2, 2, 100);
		Rune one = Make(b, "keen", 0.5), two = Make(b, "keen", 0.25);
		T("sockets follow tier and level", forge.SocketsOf(ruby) == 1 && forge.SocketsOf(b.Gem("opal")) == 2 && forge.SocketsOf(high) == 5);
		T("a rune goes in, once", forge.Socket(ruby, one) && !forge.Socket(ruby, one) && forge.WornBy(one) == ruby);
		T("a full gem takes no more", !forge.Socket(ruby, two) && forge.WornBy(two) == null);
		T("a worn rune can't be melted", !forge.Melt(one));
		T("setting it elsewhere moves it", forge.Socket(high, one) && forge.WornBy(one) == high && ruby.Runes.Count == 0);
		T("and it comes out again", forge.Unsocket(high, one) && !forge.Unsocket(high, one) && forge.WornBy(one) == null);
		T("a rune that isn't the player's is refused", !forge.Socket(ruby, new Rune()) && !forge.Socket(new GemInstance { DefId = "ruby" }, one));

		forge.Socket(high, one); forge.Socket(high, two); int all = forge.Runes.Count, changed = 0; forge.Changed += () => changed++;
		b.Inventory.Scrap(high);
		T("scrapping a gem frees its runes", forge.WornBy(one) == null && forge.WornBy(two) == null && forge.Runes.Count == all && changed > 0 && forge.Socket(ruby, one));

		GemInstance other = b.Gem("ruby"); forge.Socket(other, two);
		b.Inventory.Gems.Remove(ruby); b.Inventory.Gems.Remove(other); GemInstance fused = b.Gem("carnelian", 1, 1); GameEvents.RaiseGemFused(fused);
		T("fusing frees the ingredients' runes", forge.WornBy(one) == null && forge.WornBy(two) == null && forge.Socket(fused, two));
		b.Inventory.Gems.Remove(fused); GemInstance heir = b.Gem("carnelian"); heir.Runes.AddRange(new[] { one.Uid, two.Uid, two.Uid, "no such rune" }); GameEvents.RaiseGemFused(heir);
		T("a result that inherits too many keeps what fits and the rest are free", heir.Runes.SequenceEqual(new[] { one.Uid }) && forge.WornBy(one) == heir && forge.WornBy(two) == null);
		GemInstance thief = b.Gem("high7"); thief.Runes.Add(one.Uid);
		T("two gems claiming one rune: one wearer", forge.WornBy(one) == heir && forge.WornIn(thief).Count() == 0);
		b.Inventory.Gems.Remove(heir); b.Inventory.Waiting.Add(heir);
		T("a gem waiting in overflow still wears its rune", forge.WornBy(one) == thief || forge.WornBy(one) == heir);

		GemInstance level = b.Gem("opal", level: 100); Rune[] three = { Make(b, "keen", 0.1), Make(b, "keen", 0.1), Make(b, "keen", 0.1) };
		foreach (Rune r in three) forge.Socket(level, r);
		level.Level = 90;
		T("a gem that loses a socket lets the last rune go", forge.WornBy(three[2]) == null && forge.WornBy(three[1]) == level && forge.Socket(thief, three[2]));
	}

	static void Effects()
	{
		Bench b = new Bench(); Runeforge forge = b.Set.Runeforge;
		GemInstance gem = b.Gem("high7", 5, 5); Tower tower = b.Field(gem), bystander = b.Field(b.Gem("high7", 9, 9));
		Rune keen = Make(b, "keen", 0.5), fire = Make(b, "attuned", 1, ElementType.Fire), metal = Make(b, "attuned", 0.3, ElementType.Metal), giant = Make(b, "giant", 0.4), hermit = Make(b, "hermit", 0.2);
		forge.Socket(gem, keen);
		T("a rune strengthens its gem at once, and no other", Near(Attack(tower), 150) && Attack(bystander) == 100);
		forge.Socket(gem, fire);
		Near("an elemental line sleeps in the wrong gem", Attack(tower), 150);
		forge.Unsocket(gem, fire); forge.Socket(gem, metal);
		Near("and works by either element; lines on one stat add up", Attack(tower), 180);
		forge.Socket(gem, hermit);
		Near("a line about its place counts while it's true", Attack(tower), 200);
		GemInstance neighbour = b.Gem("ruby", 5, 6);
		Near("and stops when it isn't", Attack(tower), 180);
		neighbour.OnBoard = false; b.Inventory.Touch();

		EnemyDef bossDef = new() { Id = "b", Name = "Boss", Role = EnemyRole.Boss }, commonDef = new() { Id = "c", Name = "Common" };
		Monster boss = b.Enemy(bossDef), common = b.Enemy(commonDef);
		forge.Socket(gem, giant);
		T("a line about the enemy works on the hit, not the stat", Near(b.Hit(tower, boss), 1.4) && Near(b.Hit(tower, common), 1) && Near(Attack(tower), 200) && Near(b.Hit(bystander, boss), 1));
		b.Buy(forge, "rune_power", 1);
		T("Deeper Strokes strengthens every line and its text", Near(Attack(tower), 100 * (1 + 1.0 * 1.03)) && Near(b.Hit(tower, boss), 1 + 0.4 * 1.03) && keen.Affixes[0].Text == "+51.5% attack", keen.Affixes[0].Text);
		keen.Rarity = 4; b.Buy(forge, "ancient", 1);
		Near("Ancient Tongue only the legendary ones", Attack(tower), 100 * (1 + 1.03 * (0.5 * 1.05 + 0.3 + 0.2)));
		double solo = Attack(tower); b.Buy(forge, "chorus");
		Near("Rune Chorus counts the runes it wears", Attack(tower) / solo, 1 + 0.03 * forge.WornIn(gem).Count());
		forge.Unsocket(gem, giant);
		Near("a rune taken out stops working", b.Hit(tower, boss), 1);
		forge.Socket(gem, giant); Near("(back in)", b.Hit(tower, boss), 1 + 0.4 * 1.03); b.Inventory.Scrap(gem);
		Near("nothing is left on a scrapped gem", b.Hit(tower, boss), 1);
		b.Buy(b.Set.Architect, "sockets", 2);
		T("Second Setting opens sockets on every gem", forge.SocketsOf(b.Gem("ruby")) == 3);
	}

	static void Saving()
	{
		Bench b = new Bench(best: 700); Runeforge forge = b.Set.Runeforge; forge.Random = new System.Random(11);
		for (int i = 0; i < 25; i++) forge.Craft();
		b.Buy(forge, "rune_power", 12); GemInstance gem = b.Gem("high7", 1, 1); foreach (Rune r in forge.Runes.Take(4)) forge.Socket(gem, r);
		forge.Runes[3].Locked = true; double strength = Attack(b.Field(gem)); string saved = forge.Save();

		Bench next = new Bench(best: 700); next.Set.Runeforge.Load(saved);
		GemInstance back = next.Gem("high7", 1, 1); back.Runes.AddRange(gem.Runes); next.Inventory.Touch();
		string Line(Rune r) => $"{r.Uid} {r.Name} {r.Rarity} {r.Power} {r.Locked} {string.Join(";", r.Affixes.Select(a => a.Key + a.Element + a.Stat + a.Value.ToString("R") + a.Text))}";
		T("every rune comes back exactly", next.Set.Runeforge.Runes.Select(Line).SequenceEqual(forge.Runes.Select(Line)));
		T("still worn, and worth the same", next.Set.Runeforge.WornBy(next.Set.Runeforge.Runes[0]) == back && Near(Attack(next.Field(back)), strength));
		T("and saves the same", next.Set.Runeforge.Save() == saved);
		next.Set.Runeforge.Load(null);
		T("a new game has none", next.Set.Runeforge.Runes.Count == 0);
	}

	/// <summary>A few thousand random things done to gems and runes, checking after each that every rune is accounted for.</summary>
	static void NeverLost()
	{
		Bench b = new Bench(); Runeforge forge = b.Set.Runeforge; System.Random dice = new System.Random(42); forge.Random = new System.Random(7);
		b.Buy(forge, "rune_capacity", 30); HashSet<string> alive = new(); string trouble = null; string[] ids = { "ruby", "opal", "carnelian", "high5", "high7" };
		GemInstance AnyGem() => b.Inventory.Gems[dice.Next(b.Inventory.Gems.Count)]; Rune AnyRune() => forge.Runes[dice.Next(forge.Runes.Count)];
		for (int i = 0; i < 6; i++) b.Gem(ids[i % 5], level: 60 + 15 * i);
		for (int step = 0; step < 6000 && trouble == null; step++)
		{
			int what = dice.Next(10);
			if (what == 0) { if (forge.Runes.Count < 60 && forge.Craft() is { } made) alive.Add(made.Uid); }
			else if (what == 1 && forge.Runes.Count > 0) { Rune r = AnyRune(); if (forge.Melt(r)) alive.Remove(r.Uid); }
			else if (what == 2 && forge.Runes.Count > 0) forge.Reroll(AnyRune());
			else if (what <= 5 && forge.Runes.Count > 0) forge.Socket(AnyGem(), AnyRune());
			else if (what == 6 && forge.Runes.Count > 0) forge.Unsocket(AnyGem(), AnyRune());
			else if (what == 7 && b.Inventory.Gems.Count > 3) b.Inventory.Scrap(AnyGem());
			else if (what == 8 && b.Inventory.Gems.Count > 3)
			{
				GemInstance x = AnyGem(), y = AnyGem(); b.Inventory.Gems.Remove(x); b.Inventory.Gems.Remove(y);
				GemInstance result = b.Gem(ids[dice.Next(5)], level: dice.Next(1, 130)); if (dice.Next(2) == 0) result.Runes.AddRange(x.Runes.Concat(y.Runes)); GameEvents.RaiseGemFused(result);
			}
			else if (what == 9) { b.Gem(ids[dice.Next(5)], level: dice.Next(1, 130)); if (dice.Next(4) == 0) { string text = forge.Save(); forge.Load(text); } }

			if (!forge.Runes.Select(r => r.Uid).OrderBy(u => u).SequenceEqual(alive.OrderBy(u => u))) trouble = $"step {step}, action {what}: runes changed";
			var worn = b.Inventory.Gems.SelectMany(g => forge.WornIn(g)).ToList();
			if (worn.Distinct().Count() != worn.Count) trouble = $"step {step}, action {what}: worn twice";
			if (b.Inventory.Gems.Any(g => forge.WornIn(g).Count() > forge.SocketsOf(g))) trouble = $"step {step}, action {what}: too many in one gem";
		}
		T("6,000 random steps: no rune lost, doubled or worn twice", trouble == null, trouble);
	}
}
