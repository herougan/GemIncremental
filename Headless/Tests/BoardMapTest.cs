using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Map;
using UnityEngine;
using static BoardFakes;
using MapGrid = TowerDefence.Map.Map;

/// <summary>Every hand-made map, held to what a map is for: it works, rocks matter on it, and where a gem stands matters.</summary>
static class BoardMapTest
{
	static int Main(string[] args)
	{
		string[] order = { "forest", "orchard", "desert", "hive", "ocean", "marble", "ice", "haunted", "security", "techno", "false_beings", "hell" };
		T("twelve zones, in order", ZoneLibrary.All.Select(z => z.Id).SequenceEqual(order) && ZoneLibrary.All.Select((z, i) => z.Index == i && (int)z.Biome == i).All(x => x));
		T("round 4400 opens the last biome, and after it the first comes round again", ZoneLibrary.ForRound(4400).Id == "hell" && ZoneLibrary.ForRound(4800).Id == "forest");

		bool valid = true, routes = true, plots = true, spots = true, open = true, rocks = true, gentle = true;
		foreach (ZoneDef zone in ZoneLibrary.All)
		{
			for (int i = 0; i < zone.Maps.Length; i++)
			{
				string raw = zone.Maps[i];
				MapGrid map = MapGenerator.LoadMap(raw);
				List<TileData> sources = map.GetTilesOfType(TileType.Source).ToList();
				List<Vector2Int> floor = map.GetTilesOfType(TileType.Floor).Select(t => t.Position).ToList();
				List<Vector2Int> gemPlots = map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).ToList();
				DistanceField field = new DistanceField(map);
				int[] lengths = sources.Select(s => field.StepsFrom(s.Position)).ToArray();

				bool thisValid = map.Width == 16 && map.Height == 12 && raw.Split('\n').All(r => r.Length == 16 && r.All(c => ".#BSD".Contains(c)))
					&& sources.Count is 1 or 2 && map.GetTilesOfType(TileType.Destination).Count() == 1;
				bool thisRoutes = lengths.All(l => l >= 15 && l <= 32) && floor.All(field.Reaches)
					&& sources.All(s => field.RouteFrom(s.Position).Count == field.StepsFrom(s.Position) + 1);
				int[] watched = gemPlots.Select(p => sources.SelectMany(s => field.RouteFrom(s.Position)).Distinct().Count(t => (t - p).x * (t - p).x + (t - p).y * (t - p).y <= 9)).OrderByDescending(x => x).ToArray();
				bool thisSpots = watched[2] >= 6 && watched[^4] <= 3;
				int legal = floor.Count(f => { DistanceField f2 = new DistanceField(map, f); return sources.All(s => f2.Reaches(s.Position)); });
				double three = Gain(map, 3), six = Gain(map, 6), ten = Gain(map, 10);
				bool thisRocks = three >= 0.08 && six >= 0.25 && ten >= 0.35 && legal >= 60;

				Console.WriteLine($"  {zone.Id}/{i}: route {string.Join("+", lengths)}, {gemPlots.Count} plots, best sees {watched[0]}, {legal} rock tiles, rocks 3/6/10: +{three:P0} +{six:P0} +{ten:P0}{(thisValid && thisRoutes && thisSpots && thisRocks ? "" : "  <--")}");
				valid &= thisValid;
				routes &= thisRoutes;
				plots &= gemPlots.Count >= 26;
				spots &= thisSpots;
				open &= legal >= 60;
				rocks &= thisRocks;
				if (zone.Index == 0 && i == 0) gentle = sources.Count == 1 && lengths[0] >= 20 && three >= 0.4;
			}
		}
		T("every map is 16 x 12 with one Core and one or two ways in", valid);
		T("every way in reaches the Core, 15 to 32 steps out, with no floor cut off", routes);
		T("room for well over 20 gems everywhere", plots);
		T("good and bad plots on every map", spots);
		T("at least 60 tiles take a rock on every map", open);
		T("rocks make the walk worth-while longer on every map", rocks);
		T("the first map has one way in, a long walk, and a gap that three rocks close to great effect", gentle);
		T("two maps a zone", ZoneLibrary.All.All(z => z.Maps.Length == 2 && z.Blurb != ""));
		return Bad;
	}

	/// <summary>How much longer the best placement found makes the walk. A search with a fixed seed: it may miss the best, never invent one.</summary>
	static double Gain(MapGrid map, int limit)
	{
		System.Random random = new System.Random(5);
		List<Vector2Int> floor = map.GetTilesOfType(TileType.Floor).Select(t => t.Position).ToList();
		List<Vector2Int> sources = map.GetTilesOfType(TileType.Source).Select(t => t.Position).ToList();
		int Length()
		{
			DistanceField field = new DistanceField(map);
			return sources.All(field.Reaches) ? sources.Sum(field.StepsFrom) : -1;
		}
		int start = Length(), current = start, best = start;
		List<Vector2Int> rocks = new();
		const int Tries = 2500;
		for (int i = 0; i < Tries; i++)
		{
			List<Vector2Int> before = new(rocks);
			if (rocks.Count >= limit || rocks.Count > 0 && random.NextDouble() < 0.3) Lift(rocks[random.Next(rocks.Count)]);
			if (rocks.Count < limit)
			{
				Vector2Int tile = rocks.Count > 0 && random.NextDouble() < 0.6
					? rocks[random.Next(rocks.Count)] + new Vector2Int(random.Next(3) - 1, random.Next(3) - 1)
					: floor[random.Next(floor.Count)];
				if (map.InBounds(tile) && map.GetTile(tile).Type == TileType.Floor) { map.SetTile(tile.x, tile.y, TileType.Rock); rocks.Add(tile); }
			}
			int length = Length();
			double heat = 2.0 * (1 - i / (double)Tries) + 0.05;
			if (length >= 0 && (length >= current || random.NextDouble() < Math.Exp((length - current) / heat))) current = length;
			else
			{
				foreach (Vector2Int rock in rocks.ToList()) Lift(rock);
				foreach (Vector2Int rock in before) { map.SetTile(rock.x, rock.y, TileType.Rock); rocks.Add(rock); }
			}
			best = Math.Max(best, current);
		}
		foreach (Vector2Int rock in rocks.ToList()) Lift(rock);
		return (best - start) / (double)start;

		void Lift(Vector2Int rock) { map.SetTile(rock.x, rock.y, TileType.Floor); rocks.Remove(rock); }
	}
}
