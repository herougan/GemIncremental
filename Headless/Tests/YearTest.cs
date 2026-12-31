// The year of Docs/GDD.md, played: a bot with ordinary habits plays the real game day after day, two sessions a day,
// with the real clock, offline earnings, quests and calendar in between. Fights that decide something are fought for
// real. Once a stage has beaten the player, the time until they next try is paid out as repeats of the stage before
// (the same kills, events and rewards, without the walking), which is what makes a year affordable.
//   Headless/run.sh YearTest <days> [minutes a session] [sessions a day] [share of days played] [seed]
// Any Name=value among them changes that number of Balance for this run only: GemLevelCostGrowth=1.4 BaseHealth=25
// Without arguments it plays three days, as a check that the whole loop holds together. Set TIMEOUT (seconds) for long ones.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Map;
using UnityEngine;
using Util.Maths;
using static Play;

static class YearTest
{
	static int seed = 1;
	static double minutes = 20, played = 1;
	static int sessions = 2;

	static int defeats, cleared, attempts;
	static double kills, leaks;
	/// <summary>Who got through in the round being fought, and where the player lost how often, for finding walls.</summary>
	static readonly Dictionary<string, int> through = new();
	static readonly Dictionary<int, (int times, string where)> walls = new();
	static double fought, skipped, roundSeconds = 122, startedAt;
	static Regular player;

	static int Main(string[] args)
	{
		double Arg(int i, double otherwise) => args.Length > i ? double.Parse(args[i], System.Globalization.CultureInfo.InvariantCulture) : otherwise;
		foreach (string set in args.Where(a => a.Contains('=')))
		{
			FieldInfo field = typeof(Balance).GetField(set.Split('=')[0], BindingFlags.Static | BindingFlags.Public);
			field.SetValue(null, Convert.ChangeType(set.Split('=')[1], field.FieldType, System.Globalization.CultureInfo.InvariantCulture));
		}
		args = args.Where(a => !a.Contains('=')).ToArray();
		int days = (int)Arg(0, 3);
		minutes = Arg(1, 20); sessions = (int)Arg(2, 2); played = Arg(3, 1); seed = (int)Arg(4, 1);
		Shows = false;
		NewDevice(seed);
		System.Random dice = new(seed);
		player = new Regular { Dice = new System.Random(seed), FarmsAfter = 0 };
		Listen();
		Stopwatch watch = Stopwatch.StartNew();
		List<(int day, int best)> path = new();
		int first = 1;
		if (Environment.GetEnvironmentVariable("FROM") is string kept) { first = int.Parse(kept.Split('_')[^1]) + 1; Resume(kept); Listen(); }
		string keep = Environment.GetEnvironmentVariable("KEEP");
		for (int day = first; day <= days; day++)
		{
			for (int session = 0; session < sessions; session++)
			{
				DateTime from = Now;
				if (dice.NextDouble() < played) Session(minutes * 60);
				double gap = 24.0 / sessions * 3600 - (Now - from).TotalSeconds;
				Away(TimeSpan.FromSeconds(Math.Max(1, gap)));
				Listen();
			}
			path.Add((day, Run.BestRound));
			if (keep != null && day % 50 == 0) Keep($"{keep}_{day}");
			if (days <= 10 || day <= 7 || day % 10 == 0 || day == 14 || day == 365) Report(day, watch);
		}
		if (args.Length > 0)
		{
			foreach (IForge forge in Game.Forges.Values) Console.WriteLine($"  {forge.Name}: {string.Join(", ", forge.Nodes.Where(n => n.Level > 0).Select(n => $"{n.Id} {n.Level}"))}");
			Console.WriteLine("  gems: " + string.Join(", ", Game.Inventory.OnBoard.OrderByDescending(g => g.Def.Tier).Select(g => $"{g.DefId} t{g.Def.Tier} l{g.Level}")));
		}
		if (args.Length > 0) foreach (var wall in walls.Values.OrderByDescending(w => w.times).Take(12)) Console.WriteLine($"  lost {wall.times} times at {wall.where}");
		Look();
		T("nothing went wrong on the way", Faults.Count == 0, FaultList);
		if (days >= 3 && first == 1) T("three days in, near the plan", path[2].best is > 40 and < 130, $"{path[2].best} for {Balance.TargetRound(3):0}");
		foreach ((int day, int best) in path.Where(p => p.day is 7 or 14 or 30 or 60 or 90 or 180 or 270 or 365))
			if (minutes == 20 && sessions == 2 && played == 1) T($"day {day} is within a tenth of the plan", Math.Abs(best / Balance.TargetRound(day) - 1) <= 0.1, $"{best} for {Balance.TargetRound(day):0}");
		Forget();
		return Bad;
	}

	/// <summary>Who was still standing when the last round ran out of time.</summary>
	static string late = "";
	static void Late()
	{
		if (!((RunLoop)Run).Overtime) return;
		late = " out of time, left: " + string.Join(", ", EntityManager.GetAllEntities().OfType<TowerDefence.Entity.Monster.Monster>().Where(m => !m.HasLeftField).Take(4).Select(m => $"{m.Plan?.Name} at {EntityManager.GetTransform(m)?.position} health {(double)(m.StatBlock.Health.Current / m.GetStat(TowerDefence.Stats.StatType.Health)):0.00} targetable {m.Targetable}"));
	}

	static void Listen()
	{
		GameEvents.Defeated += () =>
		{
			defeats++;
			string where = $"{Run.GlobalRound}{late} ({string.Join(" ", through.OrderByDescending(p => p.Value).Take(3).Select(p => $"{p.Key} {p.Value}"))})";
			walls[Run.GlobalRound] = (walls.GetValueOrDefault(Run.GlobalRound).times + 1, where);
			through.Clear();
			late = "";
		};
		GameEvents.RoundStarted += _ => through.Clear();
		GameEvents.EnemyKilled += (_, at) => { if (paying) return; kills++; if (fell.Count < 400) fell.Add(at); else fell[(int)kills % 400] = at; };
		GameEvents.EnemyLeaked += (def, _) => { leaks++; through[def.Id] = through.GetValueOrDefault(def.Id) + 1; };
		GameEvents.RoundStarted += _ => { if (!paying) startedAt = Game.Run.Speed > 0 ? Played : 0; };
		GameEvents.RoundCleared += _ => { if (paying) return; cleared++; roundSeconds += 0.05 * ((Played - startedAt) * Game.Run.Speed + Balance.RoundBreather - roundSeconds); };
	}

	/// <summary>KEEP=/tmp/name leaves the save of every 50th day in /tmp/name_50 and so on, and FROM=/tmp/name_150 goes on from one: a change to the late game needn't wait for the early one.</summary>
	static void Keep(string folder)
	{
		MetaSystems.SaveNow();
		Directory.CreateDirectory(folder);
		foreach (string file in Directory.GetFiles(Folder)) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)), true);
		File.WriteAllText(folder + ".now", $"{Now.Ticks} {roundSeconds:0.0}");
	}

	static void Resume(string folder)
	{
		Close(save: false);
		foreach (string file in Directory.GetFiles(folder)) File.Copy(file, Path.Combine(Folder, Path.GetFileName(file)), true);
		string[] kept = File.ReadAllText(folder + ".now").Split(' ');
		Now = new DateTime(long.Parse(kept[0]), DateTimeKind.Utc);
		roundSeconds = double.Parse(kept[1]);
		Open();
	}

	static void Report(int day, Stopwatch watch)
	{
		List<GemInstance> on = Game.Inventory.OnBoard.ToList();
		Console.WriteLine($"  day {day,3}: round {Run.BestRound,4} (plan {Balance.TargetRound(day):0}, {Run.BestRound / Balance.TargetRound(day):0.00}), {on.Count} slots, tier {on.Average(g => g.Def.Tier):0.0}, level {on.Average(g => g.Level):0}, kinds {Game.Inventory.DiscoveredCount}, "
			+ $"dust {Game.Wallet.Get(CurrencyKind.Dust).PrettyPrint()}, prisms {Game.Wallet.Get(CurrencyKind.Prism).PrettyPrint()}, {roundSeconds:0} s a round, tries {attempts}, leaked {leaks / Math.Max(1, kills + leaks) * 100:0}%, fought {fought / 3600:0.0} h, paid {skipped / 3600:0.0} h; {watch.Elapsed.TotalSeconds:0} s");
		if (Split) Console.WriteLine("       doublings: " + Sources(on));
		attempts = 0; kills = leaks = 0;
	}

	static readonly bool Split = Environment.GetEnvironmentVariable("SPLIT") != null;

	/// <summary>Where the board's power comes from, in doublings, beside the health it's up against. Only what's always on: bonuses that depend on the target are left out.</summary>
	static string Sources(List<GemInstance> on)
	{
		List<string> parts = new() { $"need {Math.Log2((double)Balance.HealthScale(Run.BestRound)):0.0}", $"level {on.Average(g => (g.Level - 1) * Math.Log2(Balance.GemAttackPerLevel)):0.0}", $"tier {on.Average(g => (g.Def.Tier - 1) * Math.Log2(Balance.PowerPerTier)):0.0}" };
		foreach (Player.Forge forge in Game.Forges.Values.OfType<Player.Forge>())
		{
			double all = on.Average(g => forge.GetMods(g).Where(m => m.Operation == MathOperation.Multiply && m.StatType is TowerDefence.Stats.StatType.Attack or TowerDefence.Stats.StatType.AttackSpeed).Sum(m => Math.Log2((double)m.Value)));
			if (all > 0.05) parts.Add($"{forge.Name} {all:0.0}");
		}
		return string.Join(", ", parts) + $"; gold x{(double)Balance.GoldGain:0.#e0}; loops {string.Join(" ", Game.Works.Machines.Select(m => $"{m.Loops:0.#e0}[{m.Fitted?.Id}{(m.Fitted == null ? 0 : Game.Works.Worth(m.Fitted)):0.0}]"))}; "
			+ string.Join(" ", Enum.GetValues(typeof(CurrencyKind)).Cast<CurrencyKind>().Select(c => $"{c} {Game.Wallet.Get(c).PrettyPrint()}"));
	}

	/// <summary>One sitting: collect, spend, push until beaten; then let it repeat while the money comes in, and try again.</summary>
	static void Session(double seconds)
	{
		double end = Played + seconds, idle = 0;
		attempts++;
		player.Turn();
		int lost = defeats;
		double shop = 0;
		while (Played < end)
		{
			double before = Played;
			Pass(1);
			fought += Played - before;
			Late();
			if ((shop += Played - before) >= 15) { shop = 0; Stopwatch w = Stopwatch.StartNew(); Rocks(); double r = w.Elapsed.TotalMilliseconds; player.Turn(); if (Trace) Console.WriteLine($"{Played:0} best {Run.BestRound} at {Run.GlobalRound} {Run.Phase} speed {Run.Speed} rocks {r:0} turn {w.Elapsed.TotalMilliseconds - r:0} core {Run.CoreHealth:0}"); }
			if (Run.Phase == RunPhase.Idle) player.Turn();
			if (defeats == lost) continue;
			// The way back up first: ten stages down, then swept to where they were.
			while (Played < end && (Run.Phase == RunPhase.Defeated || Run.Sweeping || Run.GlobalRound < Run.BestRound - Balance.SweepMargin)) { Pass(1); if (App.Cards.Showing) player.Turn(); }
			lost = defeats;
			// Beaten: some minutes of repeats, spending as it comes, then another go. Early on they go straight back in.
			double wait = Math.Min(end - Played, Run.BestRound < 40 ? 45 : Run.BestRound < 150 ? 120 : Math.Max(240, seconds / 3));
			while (wait > 1)
			{
				double slice = Math.Min(wait, 30);
				Repeat(slice);
				idle += slice; wait -= slice;
				player.Turn();
			}
			attempts++;
			lost = defeats;
		}
		if (Played % 7 < 1) Look();
		player.Turn();
	}

	/// <summary>Where the last few hundred fell in real fights, for the repeats.</summary>
	static readonly List<Vector3> fell = new();
	static int fallen;
	static bool paying, Trace = Environment.GetEnvironmentVariable("TRACE") != null;
	static double owed;
	static int next;
	static readonly FieldInfo stageField = typeof(RunLoop).GetField("stage", BindingFlags.Instance | BindingFlags.NonPublic);
	static readonly PropertyInfo roundField = typeof(RunLoop).GetProperty("RoundInStage");

	/// <summary>This many seconds of farming the last cleared stage, without the fight.</summary>
	static void Repeat(double seconds)
	{
		Now = Now.AddSeconds(seconds); Played += seconds; Total += seconds; skipped += seconds;
		MetaSystems.Tick(seconds);
		RunLoop run = (RunLoop)Game.Run;
		if (run.FurthestStage == 0) return;
		if (Game.Works is Works hall)
			foreach (MachineId steady in new[] { MachineId.Wheel, MachineId.Bell }) hall.Feed(steady, hall[steady].PerMinute * seconds * run.Speed / 60);
		(object stage, int round) = (stageField.GetValue(run), run.RoundInStage);
		int farm = Math.Min(run.Reach, run.FurthestStage - 1);
		stageField.SetValue(run, farm);
		paying = true;
		for (owed += seconds * run.Speed; owed >= roundSeconds; owed -= roundSeconds)
		{
			next = (next + 1) % Balance.RoundsPerStage;
			roundField.SetValue(run, next);
			int g = farm * Balance.RoundsPerStage + next;
			GameEvents.RaiseRoundStarted(g);
			Game.Wallet.Add(CurrencyKind.Gold, WaveComposer.TotalGold(g) * Balance.GoldGain);
			for (int wave = 0; wave < Balance.WavesPerRound; wave++)
				foreach (WaveSpawn group in WaveComposer.Compose(g, wave)) for (int i = 0; i < group.Count; i++) GameEvents.RaiseEnemyKilled(group.Enemy, fell.Count == 0 ? default : fell[fallen++ % fell.Count]);
			GameEvents.RaiseRoundCleared(g);
			(Game.Works as Works)?.Spin(Game.Inventory.OnBoard.Select(o => o.Def).Distinct().ToList());
			if (next == Balance.RoundsPerStage - 1) GameEvents.RaiseStageCleared(farm);
		}
		paying = false;
		stageField.SetValue(run, stage);
		roundField.SetValue(run, round);
	}

	/// <summary>Lays what rocks there are where they lengthen the way the most, like anyone who has seen the preview.</summary>
	static void Rocks()
	{
		Board board = Ground;
		for (int guard = 0; board.RocksPlaced < board.RockLimit && guard < 12; guard++)
		{
			int now = board.Routes.Sum(r => r.Count);
			(Vector2Int at, int way) = board.Map.GetTilesOfType(TileType.Floor).Select(t => (t.Position, way: board.WhyNotRock(t.Position) == null ? board.RoutesWithRock(t.Position)?.Sum(r => r.Count) ?? 0 : 0)).OrderByDescending(t => t.way).First();
			if (way <= now || !board.PlaceRock(at)) return;
		}
	}
}
