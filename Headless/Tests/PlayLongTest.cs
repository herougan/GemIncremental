// All sorts of people playing the whole game for a long time, with everything that must always hold checked as
// they go (Play.Look). Quick by default; `long` plays many hours of each, and a name plays only that one.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GemTD;
using GemTD.UI;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Map;
using UnityEngine;
using Util.Maths;
using static Play;

static class PlayLongTest
{
	static bool far;
	static double hours;

	static int Main(string[] args)
	{
		far = args.Contains("long");
		Shows = false;
		(string, Action)[] people =
		{
			("ignorer", Ignorer), ("monkey", Monkeys), ("regular", () => Someone("regular", new Regular())), ("fidgeter", () => Someone("fidgeter", new Regular { Fidgets = true, Speed = 2 })), ("fuser", () => Someone("fuser", new Regular { FusesAnything = true })),
			("hoarder", () => Someone("hoarder", new Regular { Hoards = true })), ("farmer", () => Someone("farmer", new Regular { Farms = true })), ("quitter", Quitter), ("absent", Absent), ("traveller", Traveller), ("tour", Tour), ("edge", Edge), ("whole", WholeFramesAndLeaks),
		};
		List<string> names = args.Where(a => a != "long").ToList();
		foreach ((string name, Action play) in people)
		{
			if (names.Count > 0 && !names.Contains(name)) continue;
			Stopwatch watch = Stopwatch.StartNew();
			double before = hours; Total = 0;
			play();
			hours += Total / 3600; Total = 0;
			T($"{name}: nothing went wrong", Faults.Count == 0, FaultList);
			Faults.Clear();
			foreach (KeyValuePair<string, int> warning in UnityEngine.Debug.W.Where(w => !w.Key.Contains("LogManager")).Take(5)) Console.WriteLine($"  warned: {warning.Key} x{warning.Value}");
			Console.WriteLine($"  {hours - before:0.0} h, {watch.Elapsed.TotalSeconds:0} s here: best round {Run?.BestRound}, {Game.Inventory?.All.Count} gems, {Game.Inventory?.DiscoveredCount} kinds, {Game.Inventory?.BoardSlots} slots");
		}
		Forget();
		Console.WriteLine($"  {hours:0.0} hours with the app open");
		return Bad;
	}

	/// <summary>Follows what the game says happened, and objects when it says it twice, or skips something.</summary>
	class Ledger
	{
		int started = -1;
		bool open;
		readonly HashSet<int> firstClears = new();
		public int Rounds, Stages, Trophies, Defeats;
		int best = Game.Run.BestRound;
		readonly double prisms = (double)Game.Wallet.Get(CurrencyKind.Prism);
		double earned, spent;

		public Ledger()
		{
			GameEvents.RoundStarted += g => { if (open) Fault("a round started inside another"); open = true; started = g; if (g != Game.Run.GlobalRound) Fault("a round started that isn't this one"); };
			GameEvents.RoundCleared += g =>
			{
				if (!open || g != started) Fault($"round {g} cleared, {started} was started");
				open = false;
				Rounds++;
				if (Game.Run.BestRound > best + 1) Fault("the furthest round jumped");
				best = Game.Run.BestRound;
			};
			GameEvents.StageCleared += s => { Stages++; if (s != started / Balance.RoundsPerStage || started % Balance.RoundsPerStage != Balance.RoundsPerStage - 1) Fault($"stage {s} cleared after round {started}"); };
			GameEvents.Defeated += () => { Defeats++; if (!open) Fault("beaten outside a round"); open = false; };
			GameEvents.GemGained += (gem, reason) => { if (reason == GrantReason.Trophy && !firstClears.Add(started / Balance.RoundsPerZone)) Fault("a trophy twice"); if (reason == GrantReason.Trophy) Trophies++; };
		}

		/// <summary>The player went somewhere else or the game was closed: the round that was on is off.</summary>
		public void Left() => open = false;
	}

	static void Someone(string name, Regular player)
	{
		NewDevice(name.Length * 31 + name[0]);
		Ledger ledger = new();
		bool was = Run.Farming;
		Run.Changed += () => { if (Run.Farming != was) { was = Run.Farming; ledger.Left(); } };
		player.Play((far ? 10 : 0.6) * 3600);
		Read();
		T($"{name} gets on", ledger.Rounds > (far ? 300 : 15), $"{ledger.Rounds} rounds cleared, {ledger.Defeats} lost, {player.Fusions} fusions, {player.Moves} moves, {ledger.Trophies} trophies");
	}

	static void Ignorer()
	{
		NewDevice(77);
		Beginner player = new() { IgnoresGuide = true, Pause = 3 };
		for (int i = 0; i < (far ? 240 : 20); i++) { player.Play(60); Look(); Read(); Redraw(); }
		T("someone who ignores every hint still gets somewhere", Run.BestRound >= 5 && player.LongestIdle < 600, $"round {Run.BestRound}, longest without a reason to touch anything {player.LongestIdle:0} s");
	}

	/// <summary>On a new game and on old ones.</summary>
	static void Monkeys()
	{
		int taps = 0, drags = 0;
		for (int i = 0; i < (far ? 24 : 5); i++)
		{
			NewDevice(100 + i);
			int round = new[] { 0, 15, 120, 930, 4390 }[i % 5];
			if (round > 0) { Deep.Place(round, rich: 3); new Regular().Turn(); }
			Monkey monkey = new(i);
			for (int k = 0; k < (far ? 40 : 6); k++) { monkey.Play(30); Look(); Read(); Redraw(); }
			if (Run.Frozen) Run.Frozen = false;
			taps += monkey.Taps; drags += monkey.Drags;
		}
		(Screen.width, Screen.height) = (1170, 2532);
		T("taps and drags all over the place", taps > 100 && drags > 50, $"{taps} taps, {drags} drags");
	}

	/// <summary>Closes the app whenever, politely or not, in the middle of a wave, a fusion, a drag or a card.</summary>
	static void Quitter()
	{
		NewDevice(5);
		System.Random dice = new(5);
		Regular player = new();
		int sessions = far ? 400 : 40, worse = 0;
		for (int i = 0; i < sessions; i++)
		{
			player.Play(dice.Next(5, far ? 400 : 150));
			switch (dice.Next(4))
			{
				case 0: Run.Frozen = true; break;
				case 1:
					FusionOption option = Game.Fusion.Available().FirstOrDefault();
					if (option != null) Game.Fusion.Fuse(option, option.Slots[0].FirstOrDefault(g => g.OnBoard));
					break;
				case 2:
					GemInstance held = Game.Inventory.Stored.FirstOrDefault();
					if (held != null) App.Field.Hold(held);
					break;
				default: App.Open(new FuseSheet()); break;
			}
			bool polite = dice.Next(3) > 0;
			string bag = Bag();
			int best = Run.BestRound;
			(ddouble gold, ddouble dust, ddouble prisms) = (Game.Wallet.Get(CurrencyKind.Gold), Game.Wallet.Get(CurrencyKind.Dust), Game.Wallet.Get(CurrencyKind.Prism));
			Away(TimeSpan.FromMinutes(dice.Next(0, 4)), polite);
			if (polite && (Bag() != bag || Run.BestRound != best || Game.Wallet.Get(CurrencyKind.Prism) != prisms || Game.Wallet.Get(CurrencyKind.Gold) < gold * 0.999)) worse++;
			Look();
			if (Run.Phase == RunPhase.Idle) Fault("the game doesn't carry on after a restart");
		}
		T("nothing is lost or gained by closing the app", worse == 0, $"{worse} of {sessions} times");
	}

	static string Bag() => string.Join(" ", Game.Inventory.All.Select(g => $"{g.Uid}{g.DefId}{g.Level}{(g.OnBoard ? g.Tile.ToString() : "")}{string.Join("", g.Runes)}")) + string.Join(" ", ((Board)Game.Board).Rocks.Select(r => r.ToString()).OrderBy(r => r));

	static void Absent()
	{
		foreach (double days in new[] { 1.0, 7, 31 })
		{
			NewDevice(9);
			Regular player = new();
			player.Play(2400);
			player.Farms = true;
			player.Play(300);
			ddouble rate = ddouble.Max(Run.GoldPerMinute, ((Offline)Game.Offline).Rate);
			int gems = Game.Inventory.All.Count, best = Run.BestRound;
			ddouble gold = Game.Wallet.Get(CurrencyKind.Gold);
			Away(TimeSpan.FromDays(days));
			OfflineReport report = Game.Offline.Pending;
			double hoursPaid = report == null ? 0 : ddouble.Ratio(report.Gold, rate * 60.0);
			T($"{days} days away pay eight hours at half rate", report != null && report.Counted == TimeSpan.FromHours(Balance.OfflineCapHours + Game.NodeValue(ForgeId.Treasury, "offline_cap")) && hoursPaid is > 2.5 and < 9, $"{hoursPaid:0.0} hours' worth, {report?.Counted} of {report?.Away}");
			T("and the game says so once", App.Cards.Name == "offline");
			new Regular().Turn();
			T("and pays once", Game.Offline.Pending == null && Game.Wallet.Get(CurrencyKind.Gold) >= gold);
			Away(TimeSpan.FromSeconds(30));
			T("reopening pays nothing more", Game.Offline.Pending == null);
			new Regular().Play(300);
			Look();
		}
	}

	/// <summary>Flies about, changes the clock both ways, and plays on.</summary>
	static void Traveller()
	{
		NewDevice(12);
		System.Random dice = new(12);
		Regular player = new();
		DateTime real = Now;
		int daily = 0;
		void Count() => GameEvents.GemGained += (_, reason) => { if (reason == GrantReason.Daily) daily++; };
		Count();
		int days = far ? 60 : 12;
		for (int day = 0; day < days; day++)
		{
			DateTime morning = real;
			for (int session = 0; session < 3; session++)
			{
				Zone = TimeSpan.FromHours(dice.Next(-12, 15));
				DateTime truth = Now;
				if (dice.Next(3) == 0) Now += TimeSpan.FromHours(dice.Next(-60, 60)); // the clock is changed
				double before = Played;
				player.Play(60);
				real = morning + TimeSpan.FromHours(8 * (session + 1));
				Close(dice.Next(4) > 0);
				Now = real;
				Open();
				Count();
			}
		}
		T("a gem a day, whatever the clock says", daily <= days + 3, $"{daily} in {days} days");
		T("and the game still runs", Run.BestRound > 5);
		Look();
	}

	/// <summary>Every zone from its last stages into the next, with all sorts of gems, so every enemy, boss and gem gets its turn.</summary>
	static void Tour()
	{
		HashSet<string> met = new(), used = new();
		System.Random dice = new(3);
		for (int zone = 0; zone < Balance.ZoneCount; zone++)
		{
			foreach (int stage in far ? new[] { 0, 2, 4, 6, 9 } : new[] { 4, 9 })
			{
				int round = zone * Balance.RoundsPerZone + stage * 2 * Balance.RoundsPerStage + 3;
				NewDevice(round);
				Deep.Place(round, slots: Math.Max(8, Math.Min(20, 4 + round / 200)), rich: 30);
				List<GemDef> all = GemLibrary.All.ToList();
				foreach (GemInstance gem in Game.Inventory.OnBoard.ToList()) { Ground.Store(gem); Game.Inventory.Scrap(gem); }
				while (Game.Inventory.All.Count < Game.Inventory.BoardSlots) Game.Inventory.Grant(all.OrderBy(d => used.Contains(d.Id)).ThenBy(_ => dice.Next()).First().Id, GrantReason.Other, Math.Max(1, round / 2));
				foreach (GemInstance gem in Game.Inventory.All) used.Add(gem.DefId);
				GameEvents.EnemyKilled += (def, _) => met.Add(def.Id);
				GameEvents.EnemyLeaked += (def, _) => met.Add(def.Id);
				Ledger ledger = new();
				Regular player = new() { FarmsAfter = 0, Hoards = true };
				player.Spend(0.3);
				player.Play(far ? 600 : 170);
				Read();
			}
		}
		T("the tour meets the enemies", met.Count >= (far ? 105 : 70), $"{met.Count} of {EnemyLibrary.All.Count}; not {string.Join(", ", EnemyLibrary.All.Where(e => !met.Contains(e.Id)).Select(e => e.Id))}");
		T("and uses every gem", used.Count >= (far ? 117 : 110), used.Count);
	}

	/// <summary>Over the edge of the first World and on.</summary>
	static void Edge()
	{
		NewDevice(4798);
		Deep.Place(4798, rich: 1000);
		foreach (GemInstance gem in Game.Inventory.All) gem.Level += 150;
		Deep.Forge(ForgeId.Foundry, ("attack", 400), ("masterwork", 120));
		Ledger ledger = new();
		Regular player = new() { FarmsAfter = 0 };
		player.Spend(0.3);
		int worlds = 0;
		Run.Changed += () => worlds = Math.Max(worlds, Run.World);
		for (int i = 0; i < 40 && Run.BestRound < (far ? 4920 : 4812); i++) { player.Play(60); Read(); }
		T("from the last biome round to the first again", Run.BestRound > 4805 && ((IRunLoop)Run).Lap == 1 && Run.Zone.Index == 0, $"best {Run.BestRound}, world {Run.World}, {Run.Zone.Id}");
		T("with the last zone's trophy", ledger.Trophies >= 1 && Game.Inventory.HasDiscovered("brimstone"));
		App.Open(new TravelSheet());
		Read();
		T("the map of the second time round is there to travel", Says("Mystic Forest II"), Headless.UiSim.Texts(App.Sheet.Root));
		App.Close();
		Away(TimeSpan.FromHours(10));
		T("and it's where they left it", ((IRunLoop)Run).Lap == 1);
		Look();
	}

	/// <summary>Real frames, with everything that moves for show, for objects and listeners left behind.</summary>
	static void WholeFramesAndLeaks()
	{
		NewDevice(21);
		Shows = WholeFrames = true;
		Deep.Place(520, rich: 20);
		Regular player = new() { Fidgets = true, FarmsAfter = 0 };
		player.Spend(0.3);
		player.Play(far ? 600 : 60);
		(int things, int listeners, long memory) = Weigh();
		player.Play(far ? 3600 : 120);
		(int later, int more, long heavier) = Weigh();
		Shows = WholeFrames = false;
		T("play leaves no objects behind", later < things * 1.2 + 60, $"{things} then {later}");
		T("nor listeners", more <= listeners + 5, $"{listeners} then {more}");
		T("nor memory", heavier < memory * 1.35 + 4_000_000, $"{memory / 1e6:0.0} MB then {heavier / 1e6:0.0} MB");
		Look();
	}

	static (int things, int listeners, long memory) Weigh()
	{
		// Between waves, so the enemies of the moment don't count.
		for (int i = 0; i < 6000 && !(Run.Phase == RunPhase.Between && CombatLoop.ShotCount == 0); i++) Pass(0.1);
		int listeners = 0;
		foreach (System.Reflection.FieldInfo field in typeof(GameEvents).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Concat(typeof(TickManager).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)))
			if (field.GetValue(null) is Delegate list) listeners += list.GetInvocationList().Length;
		foreach (object system in new object[] { Game.Inventory, Game.Board, Game.Run, Game.Wallet, Game.Quests })
			foreach (System.Reflection.FieldInfo field in system.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
				if (field.GetValue(system) is Delegate list) listeners += list.GetInvocationList().Length;
		GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
		return (World.All.Count, listeners, GC.GetTotalMemory(true));
	}
}
