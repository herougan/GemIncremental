using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using MetaTests;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Monster;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

/// <summary>Big numbers, the wallet, and what fighting pays.</summary>
static class MetaMoneyTest
{
	static readonly Checks t = new();

	static int Main()
	{
		Numbers();
		Purse();
		OneTruth();
		Kills();
		return t.Failed;
	}

	static bool Near(ddouble a, double b) => Math.Abs((double)a - b) <= 1e-9 * Math.Max(1, Math.Abs(b));

	static void Numbers()
	{
		ddouble big = new ddouble(1, 400), bigger = new ddouble(2, 400), huge = new ddouble(1, 5000);
		t.That("1e400 < 2e400 < 1e5000", big < bigger && bigger < huge && huge > big && !(bigger < big) && !(big > bigger) && big <= bigger && huge >= bigger);
		t.That("the same number written two ways is neither less nor more", !(new ddouble(10, 399) < big) && !(new ddouble(10, 399) > big) && new ddouble(10, 399) >= big && new ddouble(10, 399) == big);
		t.That("signs and zero order", new ddouble(-1, 400) < 0 && new ddouble(-2, 400) < new ddouble(-1, 400) && (ddouble)0 < new ddouble(1, -400) && new ddouble(1, 400) > 5 && 5 < new ddouble(1, 400) && !((ddouble)0 < 0) && (ddouble)0 >= 0);

		System.Random random = new(7);
		bool agrees = true;
		for (int i = 0; i < 20000; i++)
		{
			double a = (random.NextDouble() - 0.5) * Math.Pow(10, random.Next(-20, 20)), b = random.Next(4) == 0 ? a * 2 : (random.NextDouble() - 0.5) * Math.Pow(10, random.Next(-20, 20));
			ddouble x = a, y = b;
			agrees &= (x < y) == (a < b) && (x > y) == (a > b) && x.CompareTo(y) == a.CompareTo(b);
		}
		t.That("agrees with double wherever double can tell", agrees);
		t.That("sorts", new[] { huge, 3, big, -1, bigger }.OrderBy(d => d).SequenceEqual(new[] { -1, 3, big, bigger, huge }));

		ddouble left = big - big;
		t.That("spending the last of 1e400 leaves a real zero", left == 0 && (double)left == 0 && !(left > 0));
		t.That("and small change still counts after it", Near(left + 5, 5) && Near(5 + left, 5) && Near(5 - left, 5) && Near(left - 5, -5));
		t.That("Abs comparisons past double", MathsLib.Compare(new ddouble(-2, 400), big, MathOperation.AbsGreater) && !MathsLib.Compare(big, new ddouble(-2, 400), MathOperation.AbsGreater));

		string[] shown = { ((ddouble)0).PrettyPrint(), ((ddouble)1234).PrettyPrint(), ((ddouble)(-2.5)).PrettyPrint(), ((ddouble)1e6).PrettyPrint(), ((ddouble)2.5e9).PrettyPrint(), ((ddouble)1e15).PrettyPrint(), new ddouble(3.4, 34).PrettyPrint(), new ddouble(1.234, 45).PrettyPrint(), new ddouble(5, 4000).PrettyPrint(), new ddouble(double.NaN, 1).PrettyPrint() };
		t.That("reads well at every size", string.Join(" ", shown) == "0 1,234 -2.5 1M 2.5B 1Qa 34Dc 1.23e45 5.00e4000 ?", string.Join(" ", shown));
	}

	static void Purse()
	{
		Pretend p = new Pretend("purse").Boot();
		IWallet w = Game.Wallet;
		t.That("a new game starts with some gold and nothing else", Near(w.Get(CurrencyKind.Gold), Balance.StartingGold) && w.Get(CurrencyKind.Dust) == 0 && w.Get(CurrencyKind.Prism) == 0);

		List<CurrencyKind> changes = new();
		w.Changed += changes.Add;
		w.Add(CurrencyKind.Prism, 5);
		t.That("spends what there is, not more", !w.TrySpend(CurrencyKind.Prism, 6) && w.TrySpend(CurrencyKind.Prism, 2) && (double)w.Get(CurrencyKind.Prism) == 3 && w.TrySpend(CurrencyKind.Prism, 3) && !w.TrySpend(CurrencyKind.Prism, 1));
		t.That("says so each time", changes.SequenceEqual(Enumerable.Repeat(CurrencyKind.Prism, 3)));
		for (int i = 0; i < 1000; i++) w.Add(CurrencyKind.Prism, 7);
		for (int i = 0; i < 999; i++) w.TrySpend(CurrencyKind.Prism, 7);
		t.That("Prisms stay whole", (double)w.Get(CurrencyKind.Prism) == 7 && (int)(double)w.Get(CurrencyKind.Prism) == 7);

		w.TrySpend(CurrencyKind.Gold, w.Get(CurrencyKind.Gold));
		foreach (double part in new[] { 0.1, 0.2, 0.3 }) w.Add(CurrencyKind.Gold, part);
		t.That("0.6 made of parts buys what costs 0.6", w.TrySpend(CurrencyKind.Gold, 0.6) && w.Get(CurrencyKind.Gold) == 0);

		w.Add(CurrencyKind.Gold, new ddouble(1, 400));
		t.That("can't afford 2e400 with 1e400", !w.CanAfford(CurrencyKind.Gold, new ddouble(2, 400)) && !w.TrySpend(CurrencyKind.Gold, new ddouble(2, 400)) && w.TrySpend(CurrencyKind.Gold, new ddouble(1, 400)) && w.Get(CurrencyKind.Gold) == 0);
		w.Add(CurrencyKind.Gold, 12);
		w.Add(CurrencyKind.Gold, new ddouble(double.NaN, 0));
		w.Add(CurrencyKind.Gold, new ddouble(double.PositiveInfinity, 0));
		w.Add(CurrencyKind.Gold, -5);
		t.That("nonsense is ignored, not banked", Near(w.Get(CurrencyKind.Gold), 12) && !w.TrySpend(CurrencyKind.Gold, -5) && !w.CanAfford(CurrencyKind.Gold, new ddouble(double.NaN, 0)) && Near(w.Get(CurrencyKind.Gold), 12));
	}

	static void OneTruth()
	{
		new Pretend("truth").Boot();
		Game.Wallet.Add(CurrencyKind.Gold, 50);
		new GameObject("Game").AddComponent<GameManager>(); // Wakes up after the wallet has been loaded.
		var gold = GameManager.Instance.Player.Gold;
		t.That("gold moves over to Player.Gold when the engine appears", Near(Game.Wallet.Get(CurrencyKind.Gold), 100) && Near(gold.Amount, 100));

		int told = 0;
		Game.Wallet.Changed += kind => { if (kind == CurrencyKind.Gold) told++; };
		gold.Subtract(30); // As the old Upgrade Menu does.
		Game.Wallet.Add(CurrencyKind.Gold, 5);
		t.That("either side's change is the other's", Near(Game.Wallet.Get(CurrencyKind.Gold), 75) && Near(gold.Amount, 75) && told == 2, told);
		Game.Save.SaveNow();
		Game.Wallet.TrySpend(CurrencyKind.Gold, 75);
		Game.Save.Load();
		t.That("loading sets Player.Gold too", Near(gold.Amount, 75));
	}

	static void Kills()
	{
		Pretend p = new Pretend("kills").Boot();
		World.Frame(); // GameManager subscribes in Start.
		Game.Forges[ForgeId.Treasury] = Fake.Of<IForge>(new()
		{
			["Id"] = _ => ForgeId.Treasury,
			["Nodes"] = _ => new List<ForgeNode> { new() { Id = "gold_gain", ValueAt = _ => 0.5 }, new() { Id = "boss_dust", ValueAt = _ => 1 } },
		});
		ddouble before = Game.Wallet.Get(CurrencyKind.Gold);
		MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
		plan.StartingHealth = 10;
		plan.StatEntries.Add(new StatEntry { Type = StatType.Reward, Value = 8 });
		Monster monster = TowerDefence.Entity.EntityManager.SpawnMonster(plan);
		ddouble reward = monster.GetStat(StatType.Reward);
		Monster attacker = TowerDefence.Entity.EntityManager.SpawnMonster(plan);
		monster.ApplyDamage(new Damage(StatType.Health, 50, attacker));
		t.That("a kill pays its Reward once, with the Treasury's half on top", reward > 0 && Near(Game.Wallet.Get(CurrencyKind.Gold) - before, (double)reward * 1.5), $"{(double)(Game.Wallet.Get(CurrencyKind.Gold) - before)} for {(double)reward}");

		EnemyDef Role(EnemyRole role) => EnemyLibrary.All.First(e => e.Role == role);
		double Dust(EnemyRole role, int round)
		{
			p.Round = round;
			ddouble had = Game.Wallet.Get(CurrencyKind.Dust);
			GameEvents.RaiseEnemyKilled(Role(role), default);
			return (double)(Game.Wallet.Get(CurrencyKind.Dust) - had) / (double)Balance.DustScale(round) / 2;
		}
		t.That("dust: nothing for a common, more for an elite, a captain, a boss", Dust(EnemyRole.Common, 5) == 0 && Near(Dust(EnemyRole.Elite, 5), Balance.EliteDust) && Near(Dust(EnemyRole.Elite, 19), Balance.CaptainDust) && Near(Dust(EnemyRole.Boss, 99), Balance.BossDust));

		double Prisms(Action act) { double had = (double)Game.Wallet.Get(CurrencyKind.Prism); act(); return (double)Game.Wallet.Get(CurrencyKind.Prism) - had; }
		t.That("a stage's first clear pays Prisms, farming it doesn't", Prisms(() => GameEvents.RaiseStageCleared(0)) == Balance.StagePrisms && Prisms(() => GameEvents.RaiseStageCleared(0)) == 0);
		for (int i = 1; i < Balance.StagesPerZone - 1; i++) GameEvents.RaiseStageCleared(i);
		t.That("the last stage of a zone pays more", Prisms(() => GameEvents.RaiseStageCleared(Balance.StagesPerZone - 1)) == Balance.ZonePrisms);
		p.Tick();
		Game.Save.SaveNow();
		p.Boot();
		t.That("and a restart doesn't make it a first clear again", Prisms(() => GameEvents.RaiseStageCleared(9)) == 0);

		EnemyDef slimey = EnemyLibrary.Get("slimey");
		for (int i = 0; i < 80; i++) GameEvents.RaiseEnemyKilled(slimey, default);
		Monster known = EnemyFactory.Spawn(slimey, 0, new List<TowerDefence.Map.Node>());
		Damage hit = new(StatType.Health, 100, attacker);
		hit.SetTarget(known);
		int zoneLevels = EnemyLibrary.All.Where(e => e.Zone == "forest").Sum(e => Game.Compendium.Level(e.Id)); // The Treant from the last test is in there too.
		double bonus = Game.Compendium.DamageBonus("slimey"), dealt = (double)DamageCalculator.Calculate(hit);
		t.That("the Compendium's lesson reaches the damage dealt", Game.Compendium.Level("slimey") == 3 && Near(bonus, 3 * Balance.CompendiumOwnBonus + zoneLevels * Balance.CompendiumZoneBonus) && Near(dealt, 100 * (1 + bonus)), $"{bonus} {dealt}");
	}
}
