using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GemTD;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Events;
using Util.Maths;
using static EnemiesRig;

/// <summary>Every enemy comes, goes exactly once and leaves nothing behind; waves always end; the frame rate has no say; and the numbers hold however late it gets.</summary>
static class EnemiesLifeTest
{
	static readonly Dictionary<IEntity, int> exits = new();
	static readonly HashSet<IEntity> born = new();

	static void Watch()
	{
		EntityEventBus.Subscribe(TriggerType.OnSpawn, ctx => { if (ctx.Entity is Monster) born.Add(ctx.Entity); });
		EntityEventBus.Subscribe(TriggerType.OnDeath, ctx => { if (ctx.Entity is Monster) exits[ctx.Entity] = exits.GetValueOrDefault(ctx.Entity) + 1; });
		EntityEventBus.Subscribe(TriggerType.OnReached, ctx => { if (ctx.Entity is Monster) exits[ctx.Entity] = exits.GetValueOrDefault(ctx.Entity) + 1; });
	}

	/// <summary>Null if the field is as clean as before anything was on it.</summary>
	static string Mess(int objects, List<Gun> guns)
	{
		Step(StepsPerFrame);
		if (born.Any(m => !m.HasLeftField)) return "someone never left";
		foreach (IEntity m in born)
		{
			int times = exits.GetValueOrDefault(m);
			bool merges = EnemyFactory.DefOf(m).Id == "dust_bunny";
			if (times > 1 || times == 0 && !merges) return $"{EnemyFactory.DefOf(m).Id} left {times} times";
		}
		if (Waves.MonstersAlive != 0 || Waves.MonstersRemainingToSpawn != 0) return "the wave still counts someone";
		if (Killed + Leaked != exits.Count) return $"{exits.Count} left but {Killed} kills and {Leaked} leaks were reported";
		Seconds(Balance.DisableRest + 8.1);
		if (EnemyField.Units.Count != 0 || EnemyField.GroundEffects != 0 || EnemyFx.Showing != 0) return $"{EnemyField.Units.Count} units, {EnemyField.GroundEffects} ground effects, {EnemyFx.Showing} rings left";
		if (TowerHexes.Count != 0) return "a gem is still hexed";
		foreach (Gun gun in guns) if ((double)gun.Tower.GetStat(StatType.Range) != 4 || (double)gun.Tower.GetStat(StatType.AttackSpeed) != 2 || gun.Tower.Disabled) return "a gem isn't back to normal";
		int left = Objects() - Objects("Enemy ring") * (EnemyFx.Beads + 1);
		if (left != objects) return $"{left - objects} GameObjects left over";
		if (EntityManager.GetAllEntities().Any(e => e is Monster)) return "still registered";
		return null;
	}

	static List<Gun> Fort(ddouble damage, List<TowerDefence.Map.Node> route)
	{
		ElementType[] elements = { ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric };
		for (int i = 0; i < 4; i++)
		{
			Vector3 at = route[(int)((i + 0.7f) * route.Count / 4.5f)].WorldPosition;
			AddGun(at.x + 1, at.z + 1, damage, range: 4, attackSpeed: 2, element: elements[i], magic: i % 2 == 0);
		}
		return Guns.ToList();
	}

	static void Fresh(List<TowerDefence.Map.Node> route)
	{
		Boot(route);
		born.Clear();
		exits.Clear();
	}

	static bool Over => Waves.MonstersRemainingToSpawn == 0 && Waves.MonstersAlive == 0;

	static int Main(string[] args)
	{
		Watch();
		EachAlone();
		WholeRounds();
		FrameRate();
		NothingLasts();
		Memory();
		LateNumbers();
		OldWaves();
		Honesty();
		Speed();
		Clear();
		return Bad;
	}

	static void EachAlone()
	{
		foreach (var (what, damage, steps) in new[] { ("walks in", 0.0, 1), ("is shot down", 6.0, 1), ("is shot at 3x on a slow phone", 3.0, 12) })
		{
			StepsPerFrame = steps;
			List<string> wrong = new();
			foreach (EnemyDef def in EnemyLibrary.All)
			{
				Fresh(Bent);
				List<Gun> guns = Fort(damage, Bent);
				World.Frame();
				int objects = Objects() - Objects("Enemy ring") * (EnemyFx.Beads + 1);
				Waves.SpawnWave(new List<WaveSpawn> { new WaveSpawn { Enemy = def, Count = 3, Period = 0.7f } }, 0);
				Step(3);
				string mess = !Until(() => Over, 240) ? "never ended" : Mess(objects, guns);
				if (mess == null && damage == 0 && Leaked < 1) mess = "didn't leak";
				if (mess != null) wrong.Add($"{def.Id}: {mess}");
			}
			T($"every enemy {what}, exactly once, and leaves nothing", wrong.Count == 0, string.Join("; ", wrong.Take(6)));
		}
		StepsPerFrame = 1;
	}

	static void WholeRounds()
	{
		List<string> wrong = new();
		int waves = 0;
		double longest = 0, killed = 0, leaked = 0;
		List<int> rounds = new() { 0, 19, 399 };
		for (int g = 23; g < 4800; g += 211) rounds.Add(g);
		rounds.AddRange(new[] { 799, 2399, 4799, 4807, 6007 });
		foreach (int g in rounds)
		{
			Fresh(Bent);
			// Enough to stop some and not all of them, the interesting case.
			List<Gun> guns = Fort(WaveComposer.TotalHealth(g) / 5 / 90, Bent);
			World.Frame();
			int objects = Objects() - Objects("Enemy ring") * (EnemyFx.Beads + 1);
			for (int w = 0; w < Balance.WavesPerRound; w++)
			{
				waves++;
				float began = Now;
				Waves.SpawnWave(WaveComposer.Compose(g, w), g);
				Step();
				if (!Until(() => Over, 200)) { wrong.Add($"g{g} w{w} never ended"); break; }
				longest = Math.Max(longest, Now - began);
			}
			killed += Killed; leaked += Leaked;
			string mess = Mess(objects, guns);
			if (mess != null) wrong.Add($"g{g}: {mess}");
		}
		T($"{waves} whole waves from rounds 0 to 6007 all end and leave nothing", wrong.Count == 0, string.Join("; ", wrong.Take(5)));
		T("some die, some get in", killed > 100 && leaked > 20, $"{killed} {leaked}");
		Console.WriteLine($"  longest wave {longest:F0} s, {killed} killed, {leaked} leaked");
	}

	static void FrameRate()
	{
		string Play(int stepsPerFrame, int g, int w)
		{
			StepsPerFrame = stepsPerFrame;
			Fresh(Bent);
			Fort(WaveComposer.TotalHealth(g) / 5 / 80, Bent);
			World.Frame();
			List<string> log = new();
			GameEvents.EnemyKilled += (d, at) => log.Add($"{Now:F2} -{d.Id}");
			GameEvents.EnemyLeaked += (d, at) => log.Add($"{Now:F2} !{d.Id}");
			Waves.SpawnWave(WaveComposer.Compose(g, w), g);
			Step();
			Until(() => Over, 200);
			StepsPerFrame = 1;
			return string.Join("\n", log);
		}
		bool same = true;
		foreach (var (g, w) in new[] { (46, 0), (99, 4), (222, 1), (399, 4), (733, 0), (799, 4), (899, 4), (1099, 4), (1199, 4), (1301, 2) })
		{
			string smooth = Play(1, g, w);
			if (Play(1, g, w) != smooth) { same = false; Console.WriteLine($"  g{g} w{w} isn't even the same twice"); }
			else if (Play(7, g, w) != smooth) { same = false; Console.WriteLine($"  g{g} w{w} depends on the frame rate"); }
		}
		T("a wave plays out the same every time, whatever the frame rate", same);
	}

	static void NothingLasts()
	{
		// Pinned for good by a gem that can't kill them: every one of them still has to get there.
		List<string> stuck = new();
		foreach (EnemyDef def in EnemyLibrary.All)
		{
			Fresh(Straight);
			Waves.SpawnWave(new List<WaveSpawn> { new WaveSpawn { Enemy = def } }, 0);
			StatMod frozen = new StatMod(0, StatType.Speed, MathOperation.Multiply);
			Step(2);
			bool over = Until(() =>
			{
				foreach (EnemyUnit unit in EnemyField.Units) if (!unit.HasLeft && unit.Stat(StatType.Speed) > 0) unit.Monster.RegisterStatMod(frozen);
				return Over;
			}, 260);
			if (!over) stuck.Add(def.Id);
		}
		T("nothing can be held for ever: every wave ends", stuck.Count == 0, string.Join(" ", stuck));
	}

	static void Memory()
	{
		List<WeakReference> units = new();
		void Run()
		{
			for (int round = 0; round < 40; round++)
			{
				Fresh(Straight);
				foreach (string id in new[] { "slimey", "mummy", "aurora_wisp", "damned_soul", "yeti_cub", "dust_bunny", "clay_double", "sniper", "sheet_ghost", "homunculus", "elder_treant" })
				{
					Spawn(id);
				}
				Seconds(3);
				foreach (EnemyUnit unit in EnemyField.Units) units.Add(new WeakReference(unit));
				foreach (EnemyUnit unit in EnemyField.Units.ToList()) if (!unit.HasLeft) unit.Monster.Die();
				Step(3);
			}
			Fresh(Straight);
			Step(3);
		}
		Run();
		for (int i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
		int alive = units.Count(u => u.IsAlive);
		// EntityManager's "last ten events of each kind" log keeps a few around on purpose.
		T("dead enemies are let go of", units.Count > 400 && alive < 80, $"{alive} of {units.Count} still held");
	}

	static void LateNumbers()
	{
		List<string> wrong = new();
		foreach (int g in new[] { 0, 1200, 2400, 3000, 10_300, 25_000 })
		{
			Fresh(Straight);
			EnemyUnit spear = Spawn("jungle_spearman", round: g);
			double exact = Math.Log10(Balance.BaseHealth) + Math.Log10(1) + LogOf(Balance.HealthScale(g));
			void Check(string what, bool ok) { if (!ok) wrong.Add($"{what} at g={g}"); }
			Check("health", Math.Abs(LogOf(spear.MaxHealth) - exact) < 1e-9 && spear.Health == spear.MaxHealth);
			Check("attack", Math.Abs(LogOf(spear.Monster.GetStat(StatType.Attack)) - LogOf(Balance.AttackScale(g))) < 1e-9);
			Check("reward", Math.Abs(LogOf(spear.Monster.GetStat(StatType.Reward)) - LogOf(Balance.GoldScale(g))) < 1e-9);
			// A hundred hits of a hundredth and a hair: dead on the hundredth, not before.
			for (int i = 0; i < 99; i++) Hit(spear, 0.0100001);
			Check("ninety-nine hits", !spear.HasLeft && Math.Abs(spear.HealthFraction - 0.01) < 1e-4);
			Hit(spear, 0.0100001);
			Check("the hundredth", spear.HasLeft);
			// A hit too small to matter must not matter, and must not round to something that does.
			EnemyUnit beetle = Spawn("stag_beetle", round: g);
			Hit(beetle, 1e-30);
			Check("a speck", beetle.HealthFraction > 0.999999);
			Hit(beetle, 0.28);
			Check("armour", Math.Abs(beetle.HealthFraction - 0.9) < 1e-6);
			EnemyUnit slimey = Spawn("slimey", round: g, affixes: "shielded");
			Check("a shield", Math.Abs(slimey.ShieldFraction - 0.33) < 1e-6);
			Hit(slimey, 0.33 + 0.5);
			Check("shield then health", Math.Abs(slimey.HealthFraction - 0.5) < 1e-6);
			ddouble parent = slimey.MaxHealth;
			Hit(slimey, 3);
			Check("the halves", EnemyField.Units.Count(u => !u.HasLeft && u.Parent == slimey && Math.Abs(ddouble.Ratio(u.MaxHealth, parent) - 0.3) < 1e-6) == 2);
			EnemyUnit mummy = Spawn("mummy", round: g);
			SetHealth(mummy, 0.5);
			Seconds(2);
			Check("regeneration", Math.Abs(mummy.HealthFraction - 0.57) < 0.02);
		}
		T("health, attack, gold, armour, shields and healing hold up from round 0 to 25,000", wrong.Count == 0, string.Join("; ", wrong.Take(8)));

		ddouble big = new ddouble(3, 400), bigger = new ddouble(4, 400), same = new ddouble(30, 399), minus = -big;
		T("numbers past 1e308 still compare", big < bigger && bigger > big && big <= same && big >= same && !(big < same) && minus < big && minus < 0 && big > 0 && !(ddouble.ZERO > 0) && ddouble.Min(big, bigger) == big && Math.Abs(ddouble.Ratio(big, bigger) - 0.75) < 1e-12);
	}

	static double LogOf(ddouble value) => Math.Log10(value.Mantissa) + value.Exponent;

	static void OldWaves()
	{
		Fresh(Bent);
		MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
		plan.Name = "Old-style monster";
		plan.StartingHealth = 5;
		plan.StatEntries.Add(new StatEntry { Type = StatType.Speed, Value = 3 });
		plan.Prefab = new GameObject("Old prefab");
		plan.Prefab.AddComponent<MonsterController>();
		List<Util.Game.SpawnChain> wave = new() { new Util.Game.SpawnChain { monster = plan, quantity = 4, period = 0.5f, offset = 0.2f } };
		Waves.SpawnWave(wave, new TowerDefence.Stages.WorldProgress());
		Seconds(1);
		bool some = Waves.MonstersAlive == 2 && Waves.MonstersRemainingToSpawn == 2;
		// The rest of the frame, without a simulation step: that's what freezing is.
		for (int i = 0; i < 100; i++) foreach (GameObject o in World.All.ToList()) foreach (MonoBehaviour m in o.comps.OfType<MonoBehaviour>().ToList()) m.GetType().GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(m, null);
		bool held = Waves.MonstersAlive == 2 && Waves.MonstersRemainingToSpawn == 2;
		T("the demo's SpawnChain waves still work, and wait while nothing ticks", some && held && Until(() => Over, 60) && Leaked == 0, $"{some} {held} {Waves.MonstersAlive}");
	}

	/// <summary>
	/// WaveComposer.Toughness is a formula, and the economy is balanced on it. Here every enemy leads one of
	/// its own waves against a plain battery, half physical and half magic, no element, that sees the whole
	/// road from both ends; and what the battery had to put out is held against what the formula promised.
	/// Mirror Self and Amorph come out easy because this battery has no elements for them to get used to.
	/// </summary>
	static void Honesty()
	{
		List<string> off = new();
		List<(string id, double ratio)> ratios = new();
		foreach (EnemyDef def in EnemyLibrary.All)
		{
			int zone = EnemyLibrary.All.ToList().IndexOf(def) / 9, g = -1, w = -1;
			for (int at = zone * Balance.RoundsPerZone + (zone == 0 ? 240 : 0); at < (zone + 1) * Balance.RoundsPerZone && g < 0; at++)
				for (int wave = 0; wave < Balance.WavesPerRound; wave++)
					if (WaveComposer.LeadOf(at, wave) == def && (def.Role == EnemyRole.Boss || WaveComposer.KindOf(at) == WaveComposer.RoundKind.Ordinary)) { g = at; w = wave; break; }
			if (g < 0) { off.Add($"{def.Id} never leads"); continue; }

			Fresh(Route((0, 0), (300, 0)));
			ddouble promised = 0;
			foreach (var fact in WaveComposer.Breakdown(g)) if (fact.Wave == w) promised += fact.DamageNeeded * (double)fact.Count;
			double seconds = def.Role == EnemyRole.Boss ? 45 : 25;
			for (int i = 0; i < 6; i++) AddGun(i % 4 < 2 ? 60 + i : -6 + i, 1, promised * (1 / (seconds * 6 * 2)), range: 1000, attackSpeed: 2, magic: i % 2 == 0);
			for (int x = 1; x < 90; x += 4) Tower(x, 1.5f); // gems that only look on, so owls get spotted
			Waves.SpawnWave(WaveComposer.Compose(g, w), g);
			Step();
			Until(() => Over, 280);
			if (Leaked > 0) off.Add($"{def.Id} got through");
			double spent = Guns.Sum(gun => gun.Shots * ddouble.Ratio(gun.Damage, promised));
			ratios.Add((def.Id, spent));
			bool needsElements = def.Id is "mirror_self" or "amorph";
			if (spent < (needsElements ? 0.6 : 0.7) || spent > 1.3) off.Add($"{def.Id} {spent:F2}");
		}
		Console.WriteLine($"  damage it really took, against the formula: {ratios.Min(r => r.ratio):F2} to {ratios.Max(r => r.ratio):F2}, average {ratios.Average(r => r.ratio):F3}");
		if (Environment.GetEnvironmentVariable("ALL") != null) foreach (var (id, ratio) in ratios) Console.WriteLine($"    {id,-20}{ratio:F2}");
		T("every enemy is about as tough as the formula says", off.Count == 0, string.Join(", ", off));
	}

	static void Speed()
	{
		// Sixty of the busiest enemies there are, with gems to bother.
		List<TowerDefence.Map.Node> road = Route((0, 0), (400, 0));
		Fresh(road);
		EnemyFx.Enabled = true;
		string[] busy = { "glow_moth", "cherub", "petal_sprite", "siren", "mineral_miner", "shield_projector", "ember_witch", "closet_monster", "frost_owl", "yeti_cub", "dire_wolf", "bust_roller", "thornling", "hive_queen", "pit_lord" };
		for (int i = 0; i < 60; i++) Spawn(busy[i % busy.Length], seed: i, ahead: i % 9, route: road);
		for (int i = 0; i < 16; i++) Tower(4 + i * 4, 1 + i % 2);
		Seconds(3);
		int count = EnemyField.Count;
		const int steps = 200, runs = 8;
		for (int i = 0; i < 100; i++) Step();
		long bytes = GC.GetAllocatedBytesForCurrentThread();
		double micros = double.MaxValue; // the best run: the rest is whoever else is using this machine
		for (int run = 0; run < runs; run++)
		{
			Stopwatch clock = Stopwatch.StartNew();
			Step(steps);
			micros = Math.Min(micros, clock.Elapsed.TotalMilliseconds * 1000 / steps);
		}
		double perStep = (GC.GetAllocatedBytesForCurrentThread() - bytes) / (double)(steps * runs);
		Console.WriteLine($"  {count} enemies, {EnemyField.Count} at the end, and 16 gems: {micros:F1} microseconds and {perStep:F0} bytes a step");
		// About 30 us on a quiet machine, and 3x speed is 150 steps a second. The limit is loose because this
		// machine is rarely quiet: it's there to catch something that has started to grow with the square.
		T("sixty busy enemies cost next to nothing", EnemyField.Count >= 60 && micros < 1500 && perStep < 8_000 && Objects("Enemy ring") <= EnemyFx.MaxRings, $"{micros:F0} us, {perStep:F0} bytes");
	}
}
