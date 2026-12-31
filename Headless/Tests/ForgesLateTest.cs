using System; using System.Linq;
using ForgesTests; using GemTD; using TowerDefence.Stats; using UnityEngine; using Util.Maths; using static ForgesTests.Check;

/// <summary>The four forges of the later year: the champion, the star chart, the crucible and the new dawn.</summary>
static class ForgesLateTest
{
	static int Main() { Champions(); Stars(); Pot(); Dawns(); return Bad; }

	static void Champions()
	{
		Bench b = new Bench(best: 419); Champion hall = b.Set.Champion; GemInstance ruby = b.Gem("ruby", 5, 5), beside = b.Gem("topaz", 6, 5), far = b.Gem("sapphire", 20, 20);
		b.Wallet.Set(CurrencyKind.Valor, 0);
		T("a round too early there's no naming one", !hall.IsOpen && !hall.Name(ruby));
		b.Run.Best = 420;
		T("then any gem can be it", hall.IsOpen && hall.Name(ruby) && hall.Gem == ruby && !hall.Name(ruby));
		var tower = b.Field(ruby); double range = (double)tower.GetStat(StatType.Range);
		EnemyDef small = new() { Id = "a", Role = EnemyRole.Common }, elite = new() { Id = "b", Role = EnemyRole.Elite }, boss = new() { Id = "c", Role = EnemyRole.Boss };
		GameEvents.RaiseEnemyKilled(small, new Vector3(5 + (float)range + 0.5f, 0, 5));
		Near("out of its reach it learns nothing", hall.Learned, 0);
		GameEvents.RaiseEnemyKilled(small, new Vector3(6, 0, 5)); GameEvents.RaiseEnemyKilled(elite, new Vector3(6, 0, 5));
		Near("a small one is one, an elite ten", hall.Learned, 11);
		GameEvents.RaiseEnemyKilled(boss, new Vector3(6, 0, 5)); GameEvents.RaiseEnemyKilled(boss, new Vector3(6, 0, 5));
		T("two bosses and it's level 1, with a Valor, the rest kept", hall.Level == 1 && Near(hall.Learned, 11) && Near((double)b.Wallet.Get(CurrencyKind.Valor), 1), $"{hall.Level} {hall.Learned}");
		double Attack(GemInstance gem) => (double)b.Field(gem).GetStat(StatType.Attack);
		Near("stronger by its level", Attack(ruby), 110); Near("and only it", Attack(beside), 100);
		b.Wallet.Set(CurrencyKind.Valor, 10);
		T("Valor buys talents", b.Buy(hall, "champ_banner") && b.Buy(hall, "champ_inspire"));
		T("a neighbour gets the cry and the song, the rest the song", Attack(beside) > Attack(far) && Attack(far) > 100, $"{Attack(beside)} {Attack(far)}");
		hall.Forget();
		T("all Valor comes back, and the talents are gone", Near((double)b.Wallet.Get(CurrencyKind.Valor), 1) && hall.Nodes.All(n => n.Level == 0) && Near(Attack(far), 100));
		string saved = hall.Save();
		b.Inventory.Gems.Remove(ruby); GemInstance made = b.Gem("carnelian", 5, 5); GameEvents.RaiseGemFused(made);
		T("fused, it passes the title on", hall.Gem == made && hall.Level == 1);
		Champion next = new(); next.Load(saved);
		T("saved and loaded", next.Level == 1 && Near(next.Learned, 11));
		made.OnBoard = false; GameEvents.RaiseEnemyKilled(boss, new Vector3(5, 0, 5));
		Near("in storage it learns nothing", hall.Learned, 11);
	}

	static void Stars()
	{
		Bench b = new Bench(best: 920, stars: true); StarChart chart = b.Set.StarChart;
		GemInstance ruby = b.Gem("ruby", 1, 1);
		Near("one star of tier 1", chart.Worth(ElementType.Fire), 0.03); Near("reaches the gem", (double)b.Field(ruby).GetStat(StatType.Attack), 103);
		b.Gem("carnelian");
		Near("a tier 2 one adds twice that", chart.Worth(ElementType.Fire), 0.09);
		T("following doubles it", chart.Follow(ElementType.Fire) && Near(chart.Worth(ElementType.Fire), 0.18));
		T("only one at first: the next takes its place", chart.Follow(ElementType.Ice) && !chart.Followed.Contains(ElementType.Fire));
		b.Buy(chart, "star_signs");
		T("two with a rising sign", chart.Follow(ElementType.Fire) && chart.Followed.Count == 2);
		StarChart next = new(); next.Load(chart.Save());
		T("saved and loaded", next.Followed.SequenceEqual(chart.Followed) && next.Signs == 2);
		b.Run.Best = 0;
		T("once begun it stays open", chart.IsOpen);
		Balance.StarLight = 0;
	}

	static void Pot()
	{
		Bench b = new Bench(best: 2440); Crucible pot = b.Set.Crucible; b.Wallet.Set(CurrencyKind.Essence, 0);
		GemInstance low = b.Gem("opal"), four = b.Gem("high4"), six = b.Gem("high6"), placed = b.Gem("high5", 2, 2), locked = b.Gem("high5"); locked.Locked = true;
		T("not tier 3, not on the board, not locked", !pot.Melt(low) && !pot.Melt(placed) && !pot.Melt(locked) && b.Inventory.Gems.Count == 5);
		T("a tier 4 leaves one, a tier 6 nine", pot.Melt(four) && pot.Melt(six) && Near((double)b.Wallet.Get(CurrencyKind.Essence), 10) && b.Inventory.Gems.Count == 3);
		T("and it goes into an element", b.Buy(pot, "essence_dark") && Near((double)b.Field(placed).GetStat(StatType.Attack), 115), $"{b.Field(placed).GetStat(StatType.Attack)}");
		TeamDef team = TeamTable.All[0]; double before = team.Worth(1);
		b.Wallet.Fill(); pot.Buy(pot.Node("teams"), 5);
		Near("teams do more", team.Worth(1), before * 1.2);
	}

	static void Dawns()
	{
		Bench b = new Bench(best: 4599); Dawn dawn = b.Set.Dawn; GemInstance ruby = b.Gem("ruby", 1, 1, 40);
		T("not before the year is nearly out", !dawn.CanRise && !dawn.Rise());
		b.Run.Best = 4700; b.Wallet.Set(CurrencyKind.Light, 0);
		b.Set.Foundry.Node("attack").Level = 50; b.Set.Architect.Node("slots").Level = 3;
		Near("a little more Light for going further", dawn.Brings, 14);
		T("it can be done", dawn.Rise() && dawn.Dawns == 1 && Near((double)b.Wallet.Get(CurrencyKind.Light), 14));
		T("Gold and what it bought are gone, the rest stays", Near((double)b.Wallet.Get(CurrencyKind.Gold), 0) && ruby.Level == 1 && b.Set.Foundry.Node("attack").Level == 0 && b.Set.Architect.Node("slots").Level == 3 && b.Inventory.Gems.Count == 1);
		T("the next one is further on", dawn.NextAt == 4850 && !dawn.Rise());
		dawn.Buy(dawn.Node("dawn_keep"), 1); b.Run.Best = 4850; ruby.Level = 100; b.Set.Foundry.Node("attack").Level = 50; dawn.Rise();
		T("a long shadow keeps a share", ruby.Level == 8 && b.Set.Foundry.Node("attack").Level == 4, $"{ruby.Level}");
		Dawn next = new(); next.Load(dawn.Save());
		T("saved and loaded", next.Dawns == 2 && next.NextAt == 5000);
	}
}
