using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Map;
using UnityEngine;
using static BoardFakes;

/// <summary>Placing, swapping, storing, rocks, refusals and remembered layouts.</summary>
static class BoardRulesTest
{
	static bool Refused(string reason, string word) => reason != null && reason.Contains(word) && reason.EndsWith(".");

	static int Main()
	{
		Balance.LureRound = int.MaxValue; // BoardLandmarksTest is about that.
		Gems();
		Rocks();
		Layouts();
		InventoryLeads();
		return Bad;
	}

	/// <summary>Far enough that the maps are as they were drawn.</summary>
	static void Whole() => Run.Load("{\"BestRound\":" + Balance.MapWholeRound + "}");

	static void Gems()
	{
		NewGame("ruby", "sapphire", "emerald", "topaz", "amethyst", "ruby"); Whole();
		TheBoard.EnterStage(0);
		T("a new map waits for its first gem", !Bag.OnBoard.Any() && TheBoard.Routes[0].Count > 0);
		TheBoard.FillIfEmpty();
		T("an empty board fills itself up to its slots", Bag.OnBoard.Count() == 4 && Bag.OnBoard.All(g => GemFactory.TowerOf(g) != null));
		T("each on a plot of its own", Bag.OnBoard.Select(g => g.Tile).Distinct().Count() == 4 && Bag.OnBoard.All(g => TheBoard.Map.GetTile(g.Tile).Type == TileType.Buildable));
		HashSet<Vector2Int> path = new(TheBoard.Routes[0]);
		int Sees(Vector2Int p) => path.Count(t => (t - p).x * (t - p).x + (t - p).y * (t - p).y <= 9);
		int bestSeen = Tiles(TileType.Buildable).Max(Sees);
		T("on plots that watch the path", Bag.OnBoard.All(g => Sees(g.Tile) >= bestSeen - 1), $"{string.Join(",", Bag.OnBoard.Select(g => Sees(g.Tile)))} of {bestSeen}");

		GemInstance spare = Bag.Stored.First(), placed = Bag.OnBoard.First();
		Vector2Int free = Tiles(TileType.Buildable).First(t => TheBoard.GemAt(t) == null);
		T("a fifth gem is refused, and says why", !TheBoard.Place(spare, free) && Refused(TheBoard.WhyNotPlace(spare, free), "slots") && !spare.OnBoard);
		T("not on the path, the Core, a wall or off the map",
			Refused(TheBoard.WhyNotPlace(placed, Tiles(TileType.Floor)[0]), "walk") && Refused(TheBoard.WhyNotPlace(placed, Tiles(TileType.Destination)[0]), "Core")
			&& Refused(TheBoard.WhyNotPlace(placed, Tiles(TileType.Wall)[0]), "Nothing") && Refused(TheBoard.WhyNotPlace(placed, new Vector2Int(-1, 3)), "map") && Refused(TheBoard.WhyNotPlace(null, free), "gem"));

		GemInstance heard = null;
		GameEvents.GemPlaced += gem => heard = gem;
		TowerDefence.Entity.Tower.Tower tower = GemFactory.TowerOf(placed);
		Vector2Int from = placed.Tile;
		T("a gem moves, Tower and all", TheBoard.Place(placed, free) && placed.Tile == free && TheBoard.GemAt(from) == null && GemFactory.TowerOf(placed) == tower
			&& EntityManager.GetTransform(tower).position == TheBoard.PlotToWorld(free) && heard == placed);
		T("dropping it where it stands does nothing", !TheBoard.Place(placed, free));

		GemInstance other = Bag.OnBoard.First(g => g != placed);
		Vector2Int otherTile = other.Tile;
		T("two placed gems swap", TheBoard.Place(placed, otherTile) && placed.Tile == otherTile && other.Tile == free);
		T("a stored gem swaps in for a placed one", TheBoard.Place(spare, otherTile) && spare.Tile == otherTile && !placed.OnBoard && GemFactory.TowerOf(placed) == null && GemFactory.TowerOf(spare) != null);

		T("storing takes the Tower off the field", TheBoard.Store(spare) && !spare.OnBoard && GemFactory.TowerOf(spare) == null && Refused(TheBoard.WhyNotStore(spare), "already"));
		Bag.Storage = Bag.Stored.Count();
		T("storage that's full refuses, and says why", !TheBoard.Store(other) && Refused(TheBoard.WhyNotStore(other), "full") && other.OnBoard);
		T("but a swap still fits", TheBoard.Place(spare, other.Tile) && !other.OnBoard);

		Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("slots", 2), ("rocks", 4));
		T("the Architect opens slots and rocks", TheBoard.GemSlots == 6 && TheBoard.RockLimit == 7 && TheBoard.AutoFill() && Bag.OnBoard.Count() == 6);
		T("world and tile agree", Tiles(TileType.Buildable).All(t => TheBoard.WorldToTile(TheBoard.TileToWorld(t) + new Vector3(0.3f, 0, -0.4f)) == t));
	}

	static void Rocks()
	{
		NewGame("ruby"); Whole();
		TheBoard.EnterStage(0);
		int before = TheBoard.Routes[0].Count;
		Vector2Int gapLeft = new Vector2Int(8, 5), gapRight = new Vector2Int(9, 5);
		T("the preview shows the route a rock would make", TheBoard.RoutesWithRock(gapLeft)?[0].Count >= before && TheBoard.Routes[0].Count == before && TheBoard.RocksPlaced == 0);
		Vector2Int? heard = null;
		GameEvents.RockPlaced += tile => heard = tile;
		T("two rocks close the gap and send them the long way", TheBoard.PlaceRock(gapLeft) && TheBoard.PlaceRock(gapRight) && TheBoard.Routes[0].Count >= before + 8 && heard == gapRight, $"{before} to {TheBoard.Routes[0].Count}");
		T("a rock can't go on a rock, a plot, a way in or the Core",
			Refused(TheBoard.WhyNotRock(gapLeft), "already") && Refused(TheBoard.WhyNotRock(Tiles(TileType.Buildable)[0]), "plot")
			&& Refused(TheBoard.WhyNotRock(Tiles(TileType.Source)[0]), "come in") && Refused(TheBoard.WhyNotRock(Tiles(TileType.Destination)[0]), "Core"));
		T("gems can't stand on a rock's tile", TheBoard.WhyNotPlace(Bag.Gems[0], gapLeft) != null);
		TheBoard.PlaceRock(new Vector2Int(3, 3));
		T("a fourth rock is refused, and says why", !TheBoard.PlaceRock(new Vector2Int(5, 3)) && Refused(TheBoard.WhyNotRock(new Vector2Int(5, 3)), "rocks"));
		T("picking rocks up opens the way again", TheBoard.RemoveRock(gapLeft) && TheBoard.RemoveRock(gapRight) && !TheBoard.RemoveRock(gapRight) && TheBoard.Routes[0].Count == before && TheBoard.RocksPlaced == 1);

		// The other way round is 3 wide: with the gap shut, its third rock would be the last straw.
		Game.Forges[ForgeId.Architect] = new Forge(ForgeId.Architect, ("rocks", 10));
		TheBoard.PlaceRock(gapLeft); TheBoard.PlaceRock(gapRight);
		TheBoard.PlaceRock(new Vector2Int(12, 6)); TheBoard.PlaceRock(new Vector2Int(13, 6));
		Vector2Int last = new Vector2Int(14, 6);
		T("the last way through can't be closed", !TheBoard.PlaceRock(last) && Refused(TheBoard.WhyNotRock(last), "last way") && TheBoard.RoutesWithRock(last) == null && TheBoard.Routes[0].Count > 0);
	}

	static void Layouts()
	{
		NewGame("ruby", "sapphire", "emerald", "topaz", "amethyst"); Whole();
		TheBoard.EnterStage(0);
		TheBoard.FillIfEmpty();
		GemInstance gem = Bag.OnBoard.First();
		Vector2Int chosen = new Vector2Int(1, 10);
		TheBoard.Place(gem, chosen);
		TheBoard.PlaceRock(new Vector2Int(8, 5));
		int maps = 0;
		TheBoard.MapChanged += () => maps++;

		TheBoard.EnterStage(10);
		T("the next stage has another map, its own rocks, and the same gems on good plots", maps == 1 && TheBoard.RocksPlaced == 0 && Bag.OnBoard.Count() == 4 && Bag.OnBoard.All(g => TheBoard.Map.GetTile(g.Tile).Type == TileType.Buildable));
		T("their Towers stand where the gems do", Bag.OnBoard.All(g => EntityManager.GetTransform(GemFactory.TowerOf(g)).position == TheBoard.PlotToWorld(g.Tile)));
		TheBoard.PlaceRock(Tiles(TileType.Floor)[5]);

		TheBoard.EnterStage(2);
		T("coming back finds everything where it was", gem.Tile == chosen && TheBoard.HasRock(new Vector2Int(8, 5)) && TheBoard.RocksPlaced == 1);

		string save = TheBoard.Save();
		GemInstance fused = null;
		TheBoard.EnterStage(10);
		Bag.Gems.Remove(gem);
		fused = Bag.Grant("opal", GrantReason.Fusion);
		TheBoard.Place(fused, Tiles(TileType.Buildable).First(t => TheBoard.GemAt(t) == null));
		TheBoard.EnterStage(2);
		T("a new gem takes the plot a lost one left", fused.Tile == chosen, $"{fused.Tile}");

		List<(string uid, Vector2Int tile)> was = Bag.OnBoard.Select(g => (g.Uid, g.Tile)).ToList();
		save = TheBoard.Save();
		BoardFakes.Inventory bag = Bag;
		Board loaded = new Board();
		loaded.Load(save);
		loaded.EnterStage(2);
		T("a loaded game puts every gem and rock back", was.All(w => bag.Gems.Find(g => g.Uid == w.uid).Tile == w.tile) && loaded.HasRock(new Vector2Int(8, 5)));

		// All of them in the corners furthest from the flyers: nothing up there is shot at until some are moved.
		loaded.EnterStage(2);
		List<Vector2Int> far = Tiles(TileType.Buildable).OrderByDescending(t => loaded.SkyRoads.Min(r => r.Min(at => Vector3.Distance(at, loaded.TileToWorld(t))))).Take(bag.OnBoard.Count()).ToList();
		foreach ((GemInstance g, Vector2Int to) in bag.OnBoard.ToList().Zip(far, (g, to) => (g, to))) loaded.Place(g, to);
		int gap = loaded.SkyGap;
		T("a board that can't reach the flyers says so, and puts it right", gap > 0 && loaded.GuardSky() && loaded.SkyGap == 0 && !loaded.GuardSky() && bag.OnBoard.Select(g => g.Tile).Distinct().Count() == bag.OnBoard.Count(), $"{gap}, {loaded.SkyGap}");

		loaded.Load(null);
		loaded.EnterStage(2);
		T("a wiped one starts clean", loaded.RocksPlaced == 0);
		foreach (GemInstance g in Bag.Gems) g.OnBoard = true;
		loaded.EnterStage(13);
		T("a save with too many gems out keeps the slots it has", Bag.OnBoard.Count() == 4);
	}

	static void InventoryLeads()
	{
		NewGame("ruby", "sapphire", "emerald", "topaz"); Whole();
		TheBoard.EnterStage(0);
		TheBoard.FillIfEmpty();
		GemInstance gone = Bag.OnBoard.First();
		TowerDefence.Entity.Tower.Tower tower = GemFactory.TowerOf(gone);
		Bag.Lose(gone);
		T("a gem fused away takes its Tower with it", tower.HasLeftField && TheBoard.GemAt(gone.Tile) == null);

		// What a fusion that lands on the board looks like from here: the inventory places the gem itself.
		GemInstance result = new GemInstance { DefId = "opal", OnBoard = true, X = gone.X, Y = gone.Y };
		Bag.Gems.Add(result);
		Bag.Touch();
		T("and one that appears on the board gets one", GemFactory.TowerOf(result) != null);
	}
}
