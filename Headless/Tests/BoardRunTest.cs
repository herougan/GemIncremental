using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using static BoardFakes;

/// <summary>The run loop: order of play, defeat, farming, freeze, speed, the gold rate and saving.</summary>
static class BoardRunTest
{
	const float Step = 0.02f;

	/// <summary>Runs until `done` or for so many simulated seconds. Returns the seconds it took.</summary>
	static double Until(Func<bool> done, double limit = 2000)
	{
		double start = TickManager.Elapsed;
		while (!done() && TickManager.Elapsed - start < limit && !TickManager.Frozen) World.Frame();
		return TickManager.Elapsed - start;
	}

	static bool Seconds(double seconds) { Until(() => false, seconds); return true; }

	/// <summary>A game whose gems hit this many times harder than new ones.</summary>
	static void Strong(double power, params string[] gems)
	{
		NewGame(gems.Length > 0 ? gems : new[] { "ruby", "sapphire", "emerald", "topaz", "amethyst", "ruby" });
		foreach (GemInstance gem in Bag.Gems) gem.Level = (int)Math.Round(1 + Math.Log(power) / Math.Log(Balance.GemAttackPerLevel));
	}

	static int Main()
	{
		Order();
		Losing();
		FarmAndJump();
		Falling();
		FreezeAndSpeed();
		SameFight();
		Trophies();
		Saving();
		return Bad;
	}

	static void Order()
	{
		Strong(60);
		List<string> log = new();
		GameEvents.RoundStarted += g => log.Add($"start {g}");
		GameEvents.RoundCleared += g => log.Add($"clear {g}");
		GameEvents.StageCleared += s => log.Add($"stage {s}");
		int kills = 0, bestSeen = -1;
		GameEvents.EnemyKilled += (def, at) => { if (def != null && at != Vector3.zero) kills++; };
		GameEvents.RoundCleared += g => bestSeen = Run.BestRound;

		T("nothing happens before the run starts", Run.Phase == RunPhase.Idle && Seconds(3) && Run.Phase == RunPhase.Idle && !Enemies().Any());
		Run.StartRun();
		T("starting it puts gems on the board and gives a breather", Run.Phase == RunPhase.Between && Bag.OnBoard.Count() == 4);

		bool fiveEach = true;
		List<double> rounds = new();
		for (int round = 0; round < 3; round++)
		{
			HashSet<int> waves = new();
			rounds.Add(Until(() =>
			{
				if (Run.Phase == RunPhase.Fighting) waves.Add(Run.WaveInRound);
				return Run.BestRound > round;
			}));
			fiveEach &= waves.SetEquals(Enumerable.Range(0, Balance.WavesPerRound));
		}
		T("twenty waves to a round", fiveEach);
		T("events come in order, after the state has changed", string.Join(", ", log.Take(5)) == "start 0, clear 0, start 1, clear 1, start 2" && bestSeen == 3, string.Join(", ", log));
		T("every kill is told, with where it was", kills == 3 * (Balance.WavesPerRound * 5 + 1) + Balance.WavesPerRound / 2 * 3, $"{kills}");
		T("a strong board's first rounds take a minute and a half or so", rounds.All(r => r > 60 && r < 110), string.Join(" s, ", rounds.Select(r => r.ToString("0"))) + " s");

		List<Vector2Int> stood = Bag.OnBoard.Select(g => g.Tile).ToList();
		int width = TheBoard.Map.Width, height = TheBoard.Map.Height;
		bool stopped = false;
		Until(() => { stopped |= Run.Phase == RunPhase.Idle; return Run.GlobalStage == 1; }, 4000);
		T("twenty rounds are a stage, and it runs on into the next", !stopped && log.Contains("stage 0") && Run.RoundInStage == 0 && Run.BestRound == Balance.RoundsPerStage && Bag.OnBoard.Count() == stood.Count);
		T("the ground has grown a little by then", TheBoard.Map.Width * TheBoard.Map.Height > width * height, $"{width}x{height} to {TheBoard.Map.Width}x{TheBoard.Map.Height}");
	}

	static void Losing()
	{
		NewGame("ruby");
		Run.Compose = (g, wave) => g < 2 ? new List<WaveSpawn> { new WaveSpawn { Enemy = Walker, Period = 0.5f } } : new List<WaveSpawn> { new WaveSpawn { Enemy = Runner, Count = 40, Period = 0.2f } };
		Bag.Gems[0].Level = 20;
		int defeats = 0, leaks = 0;
		GameEvents.Defeated += () => defeats++;
		double coreSeen = 0;
		GameEvents.EnemyLeaked += (def, at) => { leaks++; coreSeen = Run.CoreHealth; };
		Run.StartRun();
		Until(() => leaks > 0);
		T("whoever hears of a leak finds the Core already hit", coreSeen < Run.CoreMaxHealth);
		T("a leak costs the enemy's Attack", Math.Abs(Run.CoreMaxHealth - Run.CoreHealth - (double)Balance.AttackScale(2)) < 0.01, $"{Run.CoreHealth:0.###} of {Run.CoreMaxHealth}");
		Until(() => Run.Phase == RunPhase.Defeated);
		T("an empty Core is a defeat, told once, and clears the field", defeats == 1 && Run.CoreHealth == 0 && !Enemies().Any() && Run.EnemiesLeft == 0 && Run.GlobalRound == 2);
		T("the gems stay", Bag.OnBoard.Count() == 1 && GemFactory.TowerOf(Bag.Gems[0]) != null);
		double pause = Until(() => Run.Phase == RunPhase.Fighting);
		T("ten stages down from the first is the first, and it starts by itself after a short pause", Run.GlobalRound == 0 && Run.CoreHealth == Run.CoreMaxHealth && pause > 3 && pause < 10, $"{pause:0.0} s");
		T("and what was reached stays reached", Run.BestRound == 2);

		Sanctum();

		// Something no gem can kill and nothing brings to the Core.
		NewGame("ruby");
		EnemyDef stuck = new EnemyDef { Body = "blob", Id = "stuck", Name = "Stuck", Speed = 0, Health = 1e9 };
		Run.Compose = (g, wave) => wave < Balance.WavesPerRound - 1 ? new List<WaveSpawn>() : new List<WaveSpawn> { new WaveSpawn { Enemy = stuck } };
		Run.StartRun();
		double held = Until(() => Run.Phase == RunPhase.Defeated, 1000);
		T("a fight that can't end ends anyway", Run.Phase == RunPhase.Defeated && held > Balance.OvertimeAfter && held < 330, $"{held:0} s");
	}

	static void Sanctum()
	{
		NewGame("ruby");
		Bag.Gems[0].Level = 1;
		Game.Forges[ForgeId.Sanctum] = new Forge(ForgeId.Sanctum, ("core_health", 0.5), ("core_regen", 0.01), ("second_chance", 0.4), ("thorn_pulse", 0.25));
		T("the Sanctum toughens the Core", Run.CoreMaxHealth == 30);
		EnemyDef slow = new EnemyDef { Body = "blob", Id = "slow", Name = "Slow", Speed = 0.2, Health = 1e6 }, hammer = new EnemyDef { Body = "blob", Id = "hammer", Name = "Hammer", Speed = 8, Health = 1e6, Attack = 20 };
		Run.Compose = (g, wave) => wave > 0 ? new List<WaveSpawn>() : new List<WaveSpawn> { new WaveSpawn { Enemy = slow }, new WaveSpawn { Enemy = hammer, Count = 3, Period = 5, Offset = 1 } };
		int leaks = 0;
		GameEvents.EnemyLeaked += (def, at) => leaks++;
		Run.Load(null);
		Run.StartRun();
		Until(() => leaks == 1);
		double hurt = Run.CoreHealth;
		T("a leak sets off the thorns on everyone else", Enemies().All(e => Math.Abs((double)e.monster.StatBlock.GetCurrent(StatType.Health) / (double)e.monster.GetStat(StatType.Health) - 0.75) < 0.01) && Enemies().Any());
		Seconds(2);
		T("it mends a share of itself every second", Math.Abs(Run.CoreHealth - hurt - 0.6) < 0.05, $"{hurt:0.00} to {Run.CoreHealth:0.00}");
		Until(() => leaks == 2);
		T("it comes back once", Run.Phase == RunPhase.Fighting && Math.Abs(Run.CoreHealth - 12) < 0.01);
		Until(() => leaks == 3 || Run.Phase == RunPhase.Defeated);
		T("and only once", Run.Phase == RunPhase.Defeated);
	}

	static void FarmAndJump()
	{
		Strong(400);
		Run.Compose = (g, wave) => new List<WaveSpawn> { new WaveSpawn { Enemy = Walker, Count = 1 } };
		Run.StartRun();
		T("no jumping ahead", !Run.GoToStage(1) && !Run.GoToStage(-1));
		Until(() => Run.BestRound == 43, 20000);
		int stages = 0;
		GameEvents.StageCleared += s => stages++;
		Run.Farming = true;
		T("farming goes to the best cleared stage", Run.GlobalStage == 1 && Run.RoundInStage == 0);
		Until(() => stages == 2, 20000);
		Seconds(1);
		T("and stays there", Run.GlobalStage == 1 && Run.BestRound == 43);
		T("while farming, another stage can be picked", Run.GoToStage(0) && Run.GlobalStage == 0 && Run.Farming);
		Until(() => stages == 3, 20000);
		Seconds(1);
		T("and that one repeats", Run.GlobalStage == 0);
		Run.Farming = false;
		T("pushing picks up at the furthest stage", Run.GlobalStage == 2);
		T("and any stage reached can be gone back to", Run.GoToStage(0) && Run.GoToStage(2) && !Run.GoToStage(3));
		Until(() => Run.GlobalStage == 3, 20000);
		T("and it moves on from there", Run.BestRound == 60);
	}

	/// <summary>Ten stages lost, and the way back up.</summary>
	static void Falling()
	{
		Strong(400);
		int wall = 13 * Balance.RoundsPerStage + 7;
		bool hard = true;
		Run.Compose = (g, wave) => new List<WaveSpawn> { hard && g >= wall ? new WaveSpawn { Enemy = Runner, Count = 40, Period = 0.05f } : new WaveSpawn { Enemy = Walker, Count = 1 } };
		Run.Load($"{{\"Stage\":13,\"Round\":7,\"BestRound\":{wall},\"Core\":0.01}}");
		foreach (GemInstance gem in Bag.Gems) gem.Level = 1;
		int rounds = 0, kills = 0;
		GameEvents.RoundCleared += g => rounds++;
		GameEvents.EnemyKilled += (def, at) => kills++;
		Run.StartRun();
		Until(() => Run.Phase == RunPhase.Defeated);
		hard = false;
		(rounds, kills) = (0, 0);
		ddouble gold = Game.Wallet?.Get(CurrencyKind.Gold) ?? 0;
		Until(() => Run.Phase != RunPhase.Defeated);
		T("a defeat costs ten stages, not what was reached", Run.GlobalStage == 3 && Run.RoundInStage == 0 && Run.BestRound == wall);
		T("and there's no jumping back over them", !Run.GoToStage(4) && Run.Reach == 3);
		double climb = Until(() => !Run.Sweeping && Run.Phase == RunPhase.Fighting, 1000);
		T("what was long outgrown is swept past, not fought", Run.GlobalRound == wall - Balance.SweepMargin && rounds == 0 && kills == 0, $"{climb:0} s to round {Run.GlobalRound} of {wall}, {rounds} rounds, {kills} kills");
		T("in a few minutes at 1x", climb < 300, $"{climb:0} s");
	}

	static void FreezeAndSpeed()
	{
		Strong(3);
		int told = 0;
		GameEvents.FrozenChanged += f => told++;
		Run.StartRun();
		Until(() => Enemies().Count() >= 3);
		Run.Frozen = true;
		List<Vector3> stood = Enemies().Select(e => e.transform.position).ToList();
		double time = TickManager.Elapsed, core = Run.CoreHealth;
		int shots = Shots();
		Frames(200);
		T("frozen, nothing moves, spawns, shoots or counts", told == 1 && TickManager.Elapsed == time && Enemies().Select(e => e.transform.position).SequenceEqual(stood) && Shots() == shots && Run.CoreHealth == core);
		GemInstance gem = Bag.OnBoard.First();
		Vector2Int free = Tiles(TowerDefence.Map.TileType.Buildable).First(t => TheBoard.GemAt(t) == null);
		Vector2Int rock = Tiles(TowerDefence.Map.TileType.Floor).First(t => TheBoard.WhyNotRock(t) == null);
		T("but the board still works", TheBoard.Place(gem, free) && TheBoard.PlaceRock(rock) && TheBoard.RemoveRock(rock) && TheBoard.Store(gem) && TheBoard.Place(gem, free) && Run.GoToStage(0));
		Run.Frozen = false;
		Until(() => Enemies().Any(), 10);
		T("and thawing carries on", told == 2 && TickManager.Elapsed > time && Enemies().Any());

		Run.Speed = 3;
		T("speeds open with progress", Run.MaxSpeed == 1 && Run.Speed == 1);
		Run.Load("{\"BestRound\":30}");
		Run.Speed = 9;
		T("up to three", Run.MaxSpeed == 3 && Run.Speed == 3);
		time = TickManager.Elapsed;
		Frames(50);
		T("three times the steps, never longer ones", Math.Abs(TickManager.Elapsed - time - 3) < 0.01);
	}

	static int Shots() => World.All.Count(g => g.live && g.name.EndsWith("shot(Clone)"));

	/// <summary>Everything that happened in a fight the player can lose, to the hundredth of a second.</summary>
	static string Fight(int speed, out double real)
	{
		Strong(38, "ruby", "sapphire", "emerald");
		Run.Load("{\"BestRound\":30,\"Core\":1,\"Speed\":" + speed + "}");
		List<string> log = new();
		double start = TickManager.Elapsed;
		string Now() => (TickManager.Elapsed - start).ToString("0.00");
		GameEvents.EnemyKilled += (def, at) => log.Add($"{Now()} killed {def.Id} at {at}");
		GameEvents.EnemyLeaked += (def, at) => log.Add($"{Now()} leaked {def.Id}, Core {Run.CoreHealth:0.0000}");
		GameEvents.RoundCleared += g => log.Add($"{Now()} cleared {g}");
		GameEvents.Defeated += () => log.Add($"{Now()} defeated");
		Run.StartRun();
		int frames = 0;
		// A whole number of frames at every speed: 21,000 steps.
		for (; frames < 21000 / speed; frames++) World.Frame();
		real = frames * Step;
		T($"the {speed}x fight has kills, leaks and cleared rounds to compare", log.Any(l => l.Contains("killed")) && log.Any(l => l.Contains("leaked")) && log.Any(l => l.Contains("cleared")), $"{log.Count} events, {log.Count(l => l.Contains("leaked"))} leaks, {log.Count(l => l.Contains("defeated"))} defeats");
		return string.Join("\n", log) + $"\nrate {(double)Run.GoldPerMinute:0.000000}";
	}

	static void SameFight()
	{
		string one = Fight(1, out double slow), two = Fight(2, out _), three = Fight(3, out double fast);
		string[] a = one.Split('\n'), b = three.Split('\n');
		int differs = Enumerable.Range(0, Math.Min(a.Length, b.Length)).Where(i => a[i] != b[i]).DefaultIfEmpty(-1).First();
		T("the same fight at 1x, 2x and 3x ends the same, kill for kill", one == two && one == three, differs < 0 ? $"{slow:0} s against {fast:0} s of real time" : $"1x: {a[differs]} / 3x: {b[differs]}");
	}

	static void Trophies()
	{
		Strong(400);
		InstallGems(Gem("ruby"), new GemDef { Id = "acorn", Tier = 4, Source = GemSource.Trophy, TrophyZone = "forest" }, new GemDef { Id = "quartz", Tier = 4, Source = GemSource.Trophy, TrophyZone = "orchard" });
		Bag.Gems.RemoveAll(g => g.DefId != "ruby");
		Run.Compose = (g, wave) => new List<WaveSpawn>();
		Run.Load("{\"Stage\":19,\"Round\":19,\"BestRound\":399,\"Core\":1}");
		int zones = 0;
		GameEvents.ZoneCleared += z => zones += z == 0 ? 1 : 100;
		Run.StartRun();
		Until(() => Run.GlobalStage == 20);
		T("the first clear of a zone brings its trophy", zones == 1 && Bag.Gems.Count(g => g.DefId == "acorn") == 1 && !Bag.Gems.Any(g => g.DefId == "quartz") && Run.Zone.Id == "orchard");
		Run.GoToStage(19);
		Until(() => Run.GlobalStage == 20);
		T("and only the first", zones == 2 && Bag.Gems.Count(g => g.DefId == "acorn") == 1);
	}

	static void Saving()
	{
		Strong(40);
		Run.Compose = (g, wave) => new List<WaveSpawn> { new WaveSpawn { Enemy = Walker, Count = 6, Period = 1f } };
		Run.StartRun();
		Until(() => Run.BestRound == 4);
		ddouble rate = Run.GoldPerMinute;
		// Six walkers a wave, twenty waves a round, a round about two minutes.
		double perRound = 6 * Balance.WavesPerRound * (double)Balance.GoldScale(2);
		T("gold per minute is what kills have been paying", (double)rate > perRound * 0.3 && (double)rate < perRound * 0.9, $"{(double)rate:0} a minute, {perRound:0} a round");
		string save = Run.Save();
		RunLoop loaded = new RunLoop(TheBoard);
		loaded.Load(save);
		T("a save comes back to the same round, waiting", loaded.GlobalRound == Run.GlobalRound && loaded.BestRound == 4 && loaded.Phase == RunPhase.Idle && Math.Abs((double)(loaded.GoldPerMinute / rate) - 1) < 1e-6);
		loaded.Load(null);
		T("a new game starts at the beginning", loaded.GlobalRound == 0 && loaded.BestRound == 0 && loaded.CoreHealth == Balance.StartingCoreHealth);
		loaded.Load("{\"Stage\":99,\"Reach\":99,\"BestRound\":245,\"Round\":44,\"Core\":-3}");
		T("a save that doesn't add up is put right", loaded.GlobalStage == 2 && loaded.RoundInStage == 0 && loaded.CoreHealth > 0);
	}
}
