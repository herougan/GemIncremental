using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity.Monster;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using static BoardFakes;

/// <summary>What a map has besides path and plots: the honeypot, the stones, the garden and its gate, the roads through the air.</summary>
static class BoardLandmarksTest
{
	static readonly List<(int stage, int best)> everywhere = Enumerable.Range(0, 12).SelectMany(z => new[] { z * Balance.StagesPerZone, z * Balance.StagesPerZone + 10 })
		.SelectMany(s => new[] { Balance.LureRound, Balance.MapWholeRound, 300, 900, 2400, 4800 }.Select(b => (s, b))).ToList();

	static void Enter(int stage, int best)
	{
		Run.Load("{\"BestRound\":" + best + "}");
		TheBoard.EnterStage(stage);
	}

	static int Main()
	{
		OnEveryMap();
		Seeking();
		Stepping();
		ThroughTheGate();
		Flying();
		return Bad;
	}

	static void OnEveryMap()
	{
		NewGame("ruby", "topaz");
		int lures = 0, gardens = 0, stones = 0, longer = 0;
		List<string> wrong = new();
		HashSet<SpotKind> kinds = new();
		Dictionary<int, int> names = new();
		foreach ((int stage, int best) in everywhere)
		{
			Enter(stage, best);
			Landmarks marks = TheBoard.Marks;
			string at = $"stage {stage} at {best}";
			if (marks.Lure is Vector2Int lure)
			{
				lures++;
				if (!TheBoard.Routes.All(r => r.Contains(lure))) wrong.Add(at + ": a route misses the pot");
				DistanceField straight = new(TheBoard.Map, null, marks.Gate);
				if (TheBoard.Routes.Average(r => r.Count - 1.0 - straight.StepsFrom(r[0])) >= 2) longer++;
				int name = marks.ToName(lure);
				if (names.TryGetValue(stage, out int before) && before != name) wrong.Add(at + ": the pot moved");
				names[stage] = name;
			}
			foreach (Spot spot in marks.Spots)
			{
				kinds.Add(spot.Kind);
				if (spot.Kind != SpotKind.Lure) stones++;
				if (TheBoard.Map.GetTile(spot.Tile).Type != TileType.Floor) wrong.Add($"{at}: a {spot.Kind} off the path");
				if (TheBoard.WhyNotRock(spot.Tile) != spot.Says || TheBoard.PlaceRock(spot.Tile)) wrong.Add($"{at}: a rock on a {spot.Kind}");
			}
			if (marks.Garden is RectInt garden)
			{
				gardens++;
				(Vector2Int from, Vector2Int to) = marks.Gate.Value;
				if (!marks.InGarden(from) || marks.InGarden(to) || TheBoard.Map.GetTile(to).Type != TileType.Floor) wrong.Add(at + ": the gate leads nowhere");
				if (TheBoard.WhyNotRock(from) == null || TheBoard.WhyNotRock(to) == null) wrong.Add(at + ": a rock in the gate");
				if (TheBoard.Routes.Count(r => marks.InGarden(r[0])) != 1 || !marks.InGarden(TheBoard.Routes[^1][0])) wrong.Add(at + ": not one way through the garden, last");
				int plots = TheBoard.Map.GetTilesOfType(TileType.Buildable).Count(t => marks.InGarden(t.Position));
				if (plots < 6) wrong.Add($"{at}: only {plots} plots in the garden");
			}
			foreach (TileData tile in TheBoard.Map.AllTiles())
				if (marks.IsGround(tile.Position) && (!marks.TryFind(marks.ToName(tile.Position), out Vector2Int back) || back != tile.Position)) { wrong.Add($"{at}: {tile.Position} lost its name"); break; }
			foreach (var road in TheBoard.SkyRoads)
				if (road.Any(p => p.x < -1.5f || p.z < -1.5f || p.x > TheBoard.Map.Width + .5f || p.z > TheBoard.Map.Height + .5f)) wrong.Add(at + ": a road leaves the sky over the map");
		}
		T("everything fits on every map, at every size", wrong.Count == 0, string.Join("; ", wrong.Take(6)));
		T("every map has its honeypot, and it's out of the way", lures == everywhere.Count && longer >= lures * 0.9, $"{lures} of {everywhere.Count}, {longer} longer");
		T("every second map has the garden once it's whole", gardens == everywhere.Count(e => e.stage % 20 == 10 && e.best >= Balance.MapWholeRound), gardens.ToString());
		T("all kinds of stones turn up, more of them later", kinds.Count == 4 && stones > 90, stones.ToString());
	}

	static MonsterController Send(EnemyDef who, int route = 0)
	{
		List<Node> nodes = TheBoard.Routes[route].Select((t, i) => new Node(t, TheBoard.TileToWorld(t)) { Jump = i > 0 && TheBoard.Marks.Gate == (TheBoard.Routes[route][i - 1], t), Lure = t == TheBoard.Marks.Lure }).ToList();
		return EnemyFactory.UnitOf(EnemyFactory.Spawn(who, 0, nodes)).Body;
	}

	static void Seeking()
	{
		NewGame("ruby");
		Enter(0, Balance.LureRound);
		Vector2Int pot = TheBoard.Marks.Lure.Value;
		MonsterController walker = Send(Walker);
		bool visited = false, waited = false;
		for (int i = 0; i < 3000 && !walker.monster.HasLeftField; i++)
		{
			World.Frame();
			visited |= !walker.monster.HasLeftField && TheBoard.WorldToTile(walker.transform.position) == pot;
			waited |= walker.Halted;
		}
		T("a walker goes by the pot, stops, and goes on to the Core", visited && waited && walker.Fed && walker.monster.HasLeftField);

		// A rock dropped after it has fed must not send it back for more.
		walker = Send(Walker);
		for (int i = 0; i < 3000 && !walker.Fed; i++) World.Frame();
		Frames(80);
		float before = walker.RemainingDistance;
		Vector2Int? free = Tiles(TileType.Floor).Where(t => TheBoard.WhyNotRock(t) == null).Select(t => (Vector2Int?)t).FirstOrDefault();
		TheBoard.PlaceRock(free.Value);
		T("once fed, never again, whatever is built", walker.RemainingDistance < before + 6, $"{before} to {walker.RemainingDistance}");
	}

	static void Stepping()
	{
		NewGame("ruby");
		int seen = 0;
		foreach (int stage in Enumerable.Range(0, 12).Select(z => z * Balance.StagesPerZone))
		{
			Enter(stage, 2400);
			foreach (Spot spot in TheBoard.Marks.Spots.Where(s => s.Kind != SpotKind.Lure))
			{
				MonsterController walker = Send(Walker);
				EnemyUnit unit = EnemyFactory.UnitOf(walker.monster);
				unit.Monster.StatBlock.Health.Current = unit.MaxHealth * 0.3;
				bool worked = false;
				for (int i = 0; i < 4000 && !unit.HasLeft && !worked; i++)
				{
					World.Frame();
					if (TheBoard.WorldToTile(walker.transform.position) != spot.Tile) continue;
					Frames(20);
					worked = spot.Kind switch { SpotKind.Quick => unit.Haste.Total > 1.2f, SpotKind.Ward => unit.ShieldFraction > 0.1, _ => unit.HealthFraction > 0.31 };
				}
				if (worked) seen |= 1 << (int)spot.Kind;
				else T($"a {spot.Kind} works on whoever steps on it (stage {stage})", !TheBoard.Routes[0].Contains(spot.Tile));
			}
		}
		T("each kind of stone does what it says", seen == 7, seen.ToString());
	}

	static void ThroughTheGate()
	{
		NewGame("ruby");
		Enter(10, 300);
		Landmarks marks = TheBoard.Marks;
		int last = TheBoard.Routes.Count - 1;
		MonsterController walker = Send(Walker, last);
		T("the garden's come in at its own gate", marks.InGarden(TheBoard.WorldToTile(walker.transform.position)) && Underfoot.GoldFactor(walker.monster) == Balance.GardenGold);
		bool inside = true, gap = false;
		Vector2Int cameOut = default;
		for (int i = 0; i < 4000 && !walker.monster.HasLeftField; i++)
		{
			World.Frame();
			if (walker.monster.HasLeftField) break;
			Vector2Int at = TheBoard.WorldToTile(walker.transform.position);
			gap |= !marks.IsGround(at);
			if (inside && !marks.InGarden(at)) { inside = false; cameOut = at; walker.PushBack(3); gap |= !marks.IsGround(TheBoard.WorldToTile(walker.transform.position)); }
		}
		T("and go through it into the big map, never across the gap", !inside && !gap && cameOut == marks.Gate.Value.to && walker.monster.HasLeftField, $"{cameOut}");
		T("where they're worth what anyone is", Underfoot.GoldFactor(Send(Walker).monster) == 1);

		// Layouts next door are kept like any other.
		GemInstance gem = Bag.Gems[0];
		Vector2Int plot = Tiles(TileType.Buildable).First(marks.InGarden);
		Vector2Int rock = Tiles(TileType.Floor).First(t => marks.InGarden(t) && TheBoard.WhyNotRock(t) == null);
		T("gems and rocks go in the garden", TheBoard.Place(gem, plot) && TheBoard.PlaceRock(rock));
		int gemName = marks.ToName(plot), rockName = marks.ToName(rock);
		Enter(0, 300);
		Enter(10, 1200);
		T("and are there again when the map has grown", TheBoard.Marks.TryFind(gemName, out Vector2Int now) && gem.OnBoard && gem.Tile == now && TheBoard.Marks.TryFind(rockName, out now) && TheBoard.HasRock(now));

		// About one in four comes this way.
		Run.GoToStage(10);
		Run.Farming = true; // Long outgrown, so it would only be swept.
		Run.StartRun();
		int garden = 0, all = 0;
		HashSet<MonsterController> met = new();
		for (int i = 0; i < 1500; i++)
		{
			World.Frame();
			foreach (MonsterController enemy in Enemies())
				if (met.Add(enemy)) { all++; if (TheBoard.Marks.InGarden(TheBoard.WorldToTile(enemy.transform.position))) garden++; }
		}
		T("some of every wave comes through the garden", garden > 0 && garden <= all * 0.45, $"{garden} of {all}");
	}

	static void Flying()
	{
		NewGame("ruby");
		Enter(0, 300);
		IReadOnlyList<Vector3> road = TheBoard.SkyRoads[0];
		MonsterController bird = Send(Bird);
		double off = 0;
		for (int i = 0; i < 4000 && !bird.monster.HasLeftField; i++)
		{
			World.Frame();
			if (bird.monster.HasLeftField) break;
			off = Math.Max(off, Enumerable.Range(0, road.Count - 1).Min(k => Away(bird.transform.position, road[k], road[k + 1])));
		}
		double straight = Vector3.Distance(road[0], road[^1]), length = Enumerable.Range(0, road.Count - 1).Sum(k => Vector3.Distance(road[k], road[k + 1]));
		T("a flyer keeps to its road, all the way to the Core", off < 0.05 && bird.monster.HasLeftField && bird.Airborne, off.ToString());
		T("which bends over the map, and isn't much longer than the straight way", length > straight * 1.05 && length < straight * 1.35, $"{length:0.0} for {straight:0.0}");
	}

	static double Away(Vector3 p, Vector3 a, Vector3 b)
	{
		Vector3 leg = b - a, to = p - a;
		double along = Math.Clamp((to.x * leg.x + to.z * leg.z) / Math.Max(1e-9, leg.x * leg.x + leg.z * leg.z), 0, 1);
		return Vector3.Distance(p, a + leg * (float)along);
	}
}
