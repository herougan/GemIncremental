using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Manager;
using TowerDefence.Map;
using UnityEngine;
using static BoardFakes;

/// <summary>
/// A player who can't leave the board alone: random rocks up and down, gems moved, swapped, stored, fused
/// away and granted, freezing, speeding and jumping about, through live fights on every map. After every
/// single action: each way in has a route, nobody is sealed in, nobody stands in a rock, no gem is lost.
/// Pass a seed count to run longer.
/// </summary>
static class BoardStressTest
{
	static System.Random random;
	static readonly Dictionary<string, int> tally = new();
	static readonly List<string> broken = new();
	static string last = "";

	static void Broke(string what) { if (broken.Count < 12) broken.Add($"{what} (after {last}, stage {Run.GlobalStage}, {TickManager.Elapsed:0.0} s)"); }
	static TItem Any<TItem>(IReadOnlyList<TItem> from) => from[random.Next(from.Count)];

	static int Main(string[] args)
	{
		int seeds = args.Length > 0 ? int.Parse(args[0]) : 6;
		HashSet<string> maps = new();
		int actions = 0, reroutedWalkers = 0, leaks = 0, kills = 0;
		for (int seed = 0; seed < seeds; seed++)
		{
			random = new System.Random(seed);
			NewGame("ruby", "sapphire", "emerald", "topaz", "amethyst", "opal", "garnet", "ruby", "ruby");
			// Weak gems, a Core that shrugs, and rocks to spare: long walks through a maze that never holds still.
			Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("slots", 3), ("rocks", 25));
			Game.Forges[ForgeId.Sanctum] = new Forge(ForgeId.Sanctum, ("core_health", 1e9));
			Run.Load("{\"BestRound\":4799,\"Core\":1}");
			GameEvents.EnemyLeaked += (def, at) => leaks++;
			GameEvents.EnemyKilled += (def, at) => kills++;
			Run.Compose = (g, wave) => new List<WaveSpawn>
			{
				new WaveSpawn { Enemy = Tame(Walker, g), Count = 6, Period = 0.8f }, new WaveSpawn { Enemy = Tame(Runner, g), Count = 3, Period = 1.1f, Offset = 1 },
				new WaveSpawn { Enemy = Tame(Brute, g), Count = 1, Offset = 2 }, new WaveSpawn { Enemy = Tame(Bird, g), Count = 1, Offset = 3 },
			};
			Run.StartRun();
			Run.Farming = true; // or every round would be swept past
			owned = Bag.Gems.Count;
			still.Clear();

			for (int i = 0; i < 1500; i++)
			{
				if (i % 125 == 0) { last = "GoToStage"; Run.GoToStage((i / 125 * 10 + seed * 17 + i / 125) % 240); still.Clear(); }
				maps.Add(Board.MapKeyFor(Run.GlobalStage));
				Act();
				actions++;
				Check(false);
				if (random.Next(4) == 0) reroutedWalkers += Enemies().Count();
				Frames(random.Next(12));
				last = "running on";
				Check(!Run.Frozen);
			}
			Run.Frozen = false;
		}
		Console.WriteLine("  " + string.Join(", ", tally.OrderBy(t => t.Key).Select(t => $"{t.Key} {t.Value}")));
		foreach (string line in broken) Console.WriteLine("  " + line);
		T($"{actions} random actions in live fights on {maps.Count} maps broke nothing", broken.Count == 0, $"{kills} kills, {leaks} leaks");
		// Few get through: the honeypot is out of the way and holds everyone up, so a walk through a changing maze takes long.
		T("and it really was a mess", maps.Count >= 20 && tally["rock down"] > 300 * seeds / 6 && tally["rock up"] > 100 * seeds / 6 && tally["rock refused"] > 100 * seeds / 6 && tally["gem moved"] > 200 * seeds / 6 && leaks > 12 && kills > 30);
		return Bad;
	}

	static int owned;

	/// <summary>The same enemy with first-round Health in any round, so new gems can kill some of them on every map.</summary>
	static EnemyDef Tame(EnemyDef def, int g) => new EnemyDef { Body = "blob", Id = def.Id, Name = def.Name, Speed = def.Speed, Flying = def.Flying, Health = def.Health * 2 / (double)Balance.HealthScale(g) };

	static void Did(string what) { last = what; tally[what] = tally.GetValueOrDefault(what) + 1; }

	static void Act()
	{
		Vector2Int[] floor = Tiles(TileType.Floor), plots = Tiles(TileType.Buildable);
		switch (random.Next(14))
		{
			case 0: case 1: case 2: case 3: case 4:
				// Mostly near the walkers, where it hurts.
				List<MonsterController> near = Enemies().ToList();
				Vector2Int tile = near.Count > 0 && random.Next(3) > 0
					? TheBoard.WorldToTile(Any(near).transform.position) + new Vector2Int(random.Next(5) - 2, random.Next(5) - 2)
					: Any(floor);
				var preview = TheBoard.RoutesWithRock(tile);
				string why = TheBoard.WhyNotRock(tile);
				int rocks = TheBoard.RocksPlaced;
				bool placed = TheBoard.PlaceRock(tile);
				Did(placed ? "rock down" : "rock refused");
				if (placed != (why == null) || placed != (preview != null) || TheBoard.RocksPlaced != rocks + (placed ? 1 : 0)) Broke("the reason, the preview and the result disagree");
				if (placed && !preview.Zip(TheBoard.Routes, (a, b) => a.SequenceEqual(b)).All(x => x)) Broke("the preview wasn't the route it made");
				break;
			case 5: case 6:
				if (TheBoard.RocksPlaced > 0) Did(TheBoard.RemoveRock(Any(TheBoard.Rocks)) ? "rock up" : "rock stuck");
				break;
			case 7: case 8: case 9:
				GemInstance gem = Any(Bag.Gems);
				Vector2Int plot = Any(plots);
				bool free = TheBoard.WhyNotPlace(gem, plot) == null;
				bool moved = TheBoard.Place(gem, plot);
				Did(moved ? "gem moved" : "gem refused");
				if (moved != free || moved && gem.Tile != plot) Broke("a gem isn't where it was put");
				break;
			case 10:
				GemInstance out_ = Bag.OnBoard.FirstOrDefault();
				if (out_ != null) Did(TheBoard.Store(out_) ? "gem stored" : "gem not stored");
				break;
			case 11:
				// A fusion: two gems gone, one made, on the board or in storage.
				if (Bag.Gems.Count < 5) { Bag.Grant("ruby", GrantReason.Other); Bag.Grant("topaz", GrantReason.Other); owned += 2; Did("gems granted"); break; }
				GemInstance first = Any(Bag.Gems);
				GemInstance made = new GemInstance { DefId = "opal", OnBoard = first.OnBoard, X = first.X, Y = first.Y };
				Bag.Gems.Remove(first);
				Bag.Gems.Remove(Any(Bag.Gems));
				Bag.Gems.Add(made);
				Bag.Touch();
				owned--;
				Did("fused");
				break;
			case 12:
				Run.Frozen = !Run.Frozen;
				Did("freeze or thaw");
				break;
			case 13:
				Run.Speed = 1 + random.Next(3);
				Did("speed");
				break;
		}
	}

	// Where each walker last made progress, and when.
	static readonly Dictionary<MonsterController, (Vector3 at, double when)> still = new();

	static void Check(bool running)
	{
		DistanceField field = new DistanceField(TheBoard.Map, null, TheBoard.Marks.Gate);
		foreach (Vector2Int source in Tiles(TileType.Source)) if (!field.Reaches(source)) Broke("a way in has no route");
		foreach (var route in TheBoard.Routes)
		{
			for (int i = 0; i < route.Count; i++)
			{
				if (!PathUtil.IsWalkable(TheBoard.Map.GetTile(route[i]).Type)) Broke($"the route runs through {route[i]}");
				if (i > 0 && Math.Abs(route[i].x - route[i - 1].x) + Math.Abs(route[i].y - route[i - 1].y) != 1 && TheBoard.Marks.Gate != (route[i - 1], route[i])) Broke("the route jumps");
			}
			if (route.Count == 0 || TheBoard.Map.GetTile(route[^1]).Type != TileType.Destination) Broke("a route doesn't end at the Core");
		}

		foreach (MonsterController enemy in Enemies())
		{
			if (EnemyFactory.DefOf(enemy.monster).Flying) continue;
			Vector2Int at = TheBoard.WorldToTile(enemy.transform.position);
			TileType type = TheBoard.Map.GetTile(at).Type;
			if (!PathUtil.IsWalkable(type)) Broke($"a walker stands in a {type} at {enemy.transform.position}");
			else if (!field.Reaches(at)) Broke($"a walker is sealed in at {at}");
			if (!still.TryGetValue(enemy, out var seen) || enemy.Halted || Vector3.Distance(seen.at, enemy.transform.position) > 0.05f) still[enemy] = (enemy.transform.position, TickManager.Elapsed);
			else if (TickManager.Elapsed - seen.when > 1) Broke($"a walker has stood still for a second at {at}");
		}

		List<GemInstance> board = Bag.OnBoard.ToList();
		if (Bag.Gems.Count != owned) Broke($"{Bag.Gems.Count} gems, not {owned}");
		if (board.Count > TheBoard.GemSlots) Broke($"{board.Count} gems out");
		if (board.Select(g => g.Tile).Distinct().Count() != board.Count) Broke("two gems on one plot");
		foreach (GemInstance gem in board)
		{
			if (TheBoard.Map.GetTile(gem.Tile).Type != TileType.Buildable) Broke("a gem off its plot");
			var tower = GemFactory.TowerOf(gem);
			if (tower == null || EntityManager.GetTransform(tower)?.position != TheBoard.PlotToWorld(gem.Tile)) Broke("a gem whose Tower is somewhere else");
		}
		int towers = EntityManager.GetAllEntities().Count(e => e is TowerDefence.Entity.Tower.Tower && !e.HasLeftField);
		if (towers != board.Count) Broke($"{towers} Towers for {board.Count} gems");
	}
}
