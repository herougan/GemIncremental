using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Map;
using UnityEngine;
using static BoardFakes;

/// <summary>Every map at every size it can have: always playable, never smaller than before, and nothing on it loses its place.</summary>
static class BoardMapSizeTest
{
	static int Main(string[] args)
	{
		List<string> wrong = new();
		int sizes = 0, fewest = 999;
		System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
		foreach (ZoneDef zone in ZoneLibrary.All)
		{
			for (int m = 0; m < zone.Maps.Length; m++)
			{
				string drawn = zone.Maps[m], name = $"{zone.Id} {m}";
				int whole = MapSize.StepsToWhole(drawn);
				if (whole < 4) wrong.Add($"{name} only shrinks {whole} times");
				MapSize before = null;
				for (int step = 0; step <= whole + 20; step++)
				{
					MapSize size = MapSize.Of(drawn, step);
					if (size == before) { wrong.Add($"{name} stops growing at {size.Width}x{size.Height}"); break; }
					sizes++;
					TowerDefence.Map.Map map = size.Load();
					if (args.Length > 0 && args[0] == zone.Id && step % 4 == 0) Console.WriteLine($"{name}, {size.Width}x{size.Height}\n{size.Text}\n");
					if (step == whole && size.Text != drawn.Replace("\r", "").Trim('\n')) wrong.Add($"{name} isn't itself when whole");
					DistanceField field = new(map);
					foreach (TileData source in map.GetTilesOfType(TileType.Source)) if (!field.Reaches(source.Position)) wrong.Add($"{name} step {step}: no way through");
					fewest = Math.Min(fewest, map.GetTilesOfType(TileType.Buildable).Count());
					if (before != null)
					{
						if (size.Width * size.Height <= before.Width * before.Height) wrong.Add($"{name} step {step} is no larger");
						TowerDefence.Map.Map old = before.Load();
						foreach (TileData tile in old.AllTiles())
							if (!size.TryFind(before.ToName(tile.Position), out Vector2Int now) || map.GetTile(now).Type != tile.Type) { wrong.Add($"{name} step {step}: {tile.Position} lost its place"); break; }
					}
					before = size;
				}
			}
		}
		T($"{sizes} sizes of {ZoneLibrary.All.Sum(z => z.Maps.Length)} maps are all playable, and every tile keeps its place", wrong.Count == 0, string.Join("; ", wrong.Take(8)));
		Console.WriteLine($"  fewest plots {fewest}, {watch.ElapsedMilliseconds} ms");
		return Bad;
	}
}
