using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using UnityEngine;
using MapGrid = TowerDefence.Map.Map;

namespace GemTD
{
	/// <summary>
	/// A hand-made map at any size: smaller by leaving rows and columns out, larger by repeating some. That way a
	/// place grows by a strip at a time while keeping its shape, and every tile keeps its name (ToName), so the gems and
	/// rocks on it stay where the player put them, however often a strip opens up beside them.
	///
	/// Which strip goes or comes next is worked out once a map, by trying them all: it never closes the way, never
	/// touches the lines the Core and the entrances are on, and always grows the walk before the scenery.
	/// </summary>
	public class MapSize
	{
		/// <summary>Of each line shown: the line of the hand-made map it comes from, and which copy of it this is.</summary>
		readonly List<int> columns, rows;
		readonly string[] text;
		const int Copies = 100;

		MapSize(string[] text, List<int> columns, List<int> rows)
		{
			this.text = text;
			this.columns = columns;
			this.rows = rows;
		}

		public int Width => columns.Count;
		public int Height => rows.Count;

		public string Text => string.Join("\n", rows.Select(r => new string(columns.Select(c => text[r / Copies][c / Copies]).ToArray())));
		public MapGrid Load() => MapGenerator.LoadMap(Text);

		#region Names

		/// <summary>A number for this tile that stays the same at every size.</summary>
		public int ToName(Vector2Int tile) => rows[tile.y] * 100000 + columns[tile.x];

		/// <summary>False if this size doesn't have the tile.</summary>
		public bool TryFind(int name, out Vector2Int tile)
		{
			tile = new Vector2Int(columns.IndexOf(name % 100000), rows.IndexOf(name / 100000));
			return tile.x >= 0 && tile.y >= 0;
		}

		#endregion Names

		#region Sizes

		static readonly Dictionary<string, List<MapSize>> known = new();

		/// <summary>The map `steps` strips larger than its smallest.</summary>
		public static MapSize Of(string map, int steps)
		{
			if (!known.TryGetValue(map, out List<MapSize> sizes)) known[map] = sizes = Smaller(map);
			while (sizes.Count <= steps && Grow(sizes[^1]) is MapSize next) sizes.Add(next);
			return sizes[Math.Clamp(steps, 0, sizes.Count - 1)];
		}

		/// <summary>How many strips the map as it was drawn is above its smallest.</summary>
		public static int StepsToWhole(string map)
		{
			Of(map, 0);
			return known[map].FindIndex(s => s.columns.All(c => c % Copies == 0) && s.rows.All(r => r % Copies == 0) && s.Width == s.text[0].Length && s.Height == s.text.Length);
		}

		/// <summary>From the smallest up to the map as drawn.</summary>
		static List<MapSize> Smaller(string map)
		{
			string[] text = map.Replace("\r", "").Split('\n').Where(line => line.Length > 0).ToArray();
			MapSize size = new(text, Enumerable.Range(0, text[0].Length).Select(i => i * Copies).ToList(), Enumerable.Range(0, text.Length).Select(i => i * Copies).ToList());
			List<MapSize> sizes = new() { size };
			while (size.Width > Balance.MapStartWidth || size.Height > Balance.MapStartHeight)
			{
				bool wide = size.Width - Balance.MapStartWidth >= size.Height - Balance.MapStartHeight;
				// Of all it could do without, the one that shortens the walk least for the plots that are left.
				// On a map with too many ways round for a rock or two to matter, that can't be asked.
				List<MapSize> able = Without(size, wide).Concat(Without(size, !wide && size.Width > Balance.MapStartWidth)).Where(Works).OrderByDescending(Worth).ToList();
				MapSize next = able.FirstOrDefault(s => RoomForRocks(s.Load())) ?? able.FirstOrDefault();
				if (next == null) break;
				sizes.Insert(0, size = next);
			}
			return sizes;
		}

		static IEnumerable<MapSize> Without(MapSize size, bool column)
		{
			List<int> lines = column ? size.columns : size.rows;
			if (lines.Count <= (column ? Balance.MapStartWidth : Balance.MapStartHeight)) yield break;
			for (int i = 1; i < lines.Count - 1; i++)
			{
				if (size.Special(column, i)) continue;
				List<int> left = new(lines);
				left.RemoveAt(i);
				yield return column ? new MapSize(size.text, left, size.rows) : new MapSize(size.text, size.columns, left);
			}
		}

		static MapSize Grow(MapSize size)
		{
			// Kept at about four to three, which is what the camera has room for.
			bool column = size.Width * 3 <= size.Height * 4;
			return Grow(size, column) ?? Grow(size, !column);
		}

		static MapSize Grow(MapSize size, bool column)
		{
			if (column ? size.Width >= Balance.MapMostWidth : size.Height >= Balance.MapMostHeight) return null;
			List<int> lines = column ? size.columns : size.rows;
			List<MapSize> larger = new();
			for (int i = 1; i < lines.Count - 1; i++)
			{
				if (size.Special(column, i)) continue;
				int from = lines[i] / Copies, copy = lines.Count(l => l / Copies == from);
				List<int> more = new(lines);
				more.Insert(i + 1, from * Copies + copy);
				MapSize next = column ? new MapSize(size.text, more, size.rows) : new MapSize(size.text, size.columns, more);
				if (Works(next)) larger.Add(next);
			}
			// The strip repeated least often first, so growth spreads over the map instead of stretching one corridor.
			return larger.OrderBy(s => (column ? s.columns : s.rows).GroupBy(l => l / Copies).Max(g => g.Count())).ThenByDescending(Worth).FirstOrDefault();
		}

		/// <summary>The Core or a way in is on this line.</summary>
		bool Special(bool column, int line) => column
			? rows.Any(r => text[r / Copies][columns[line] / Copies] is 'S' or 'D')
			: columns.Any(c => text[rows[line] / Copies][c / Copies] is 'S' or 'D');

		static bool Works(MapSize size)
		{
			MapGrid map = size.Load();
			DistanceField field = new(map);
			return map.GetTilesOfType(TileType.Source).All(s => field.StepsFrom(s.Position) >= 4) && map.GetTilesOfType(TileType.Buildable).Count() >= Balance.MapLeastPlots;
		}

		/// <summary>Enough places where a rock is allowed, and somewhere two of them make the walk longer: without that there's nothing to do with a rock.</summary>
		static bool RoomForRocks(MapGrid map)
		{
			List<Vector2Int> sources = map.GetTilesOfType(TileType.Source).Select(t => t.Position).ToList();
			int Walk()
			{
				DistanceField field = new(map);
				return sources.All(field.Reaches) ? sources.Sum(field.StepsFrom) : -1;
			}
			int walk = Walk(), open = 0;
			bool longer = false;
			List<Vector2Int> floor = map.GetTilesOfType(TileType.Floor).Select(t => t.Position).ToList(), free = new();
			foreach (Vector2Int tile in floor)
			{
				map.SetTile(tile.x, tile.y, TileType.Rock);
				int now = Walk();
				map.SetTile(tile.x, tile.y, TileType.Floor);
				if (now < 0) continue;
				open++;
				free.Add(tile);
				longer |= now > walk;
				if (longer && open >= Balance.MapLeastRocks) return true;
			}
			if (open < Balance.MapLeastRocks) return false;
			// No single rock does it; two side by side often do.
			foreach (Vector2Int one in free)
			{
				foreach (Vector2Int step in new[] { Vector2Int.right, Vector2Int.up, new Vector2Int(1, 1), new Vector2Int(1, -1) })
				{
					Vector2Int two = one + step;
					if (!free.Contains(two)) continue;
					map.SetTile(one.x, one.y, TileType.Rock);
					map.SetTile(two.x, two.y, TileType.Rock);
					int now = Walk();
					map.SetTile(one.x, one.y, TileType.Floor);
					map.SetTile(two.x, two.y, TileType.Floor);
					if (now > walk) return true;
				}
			}
			return false;
		}

		/// <summary>The walk, and a little for every plot.</summary>
		static double Worth(MapSize size)
		{
			MapGrid map = size.Load();
			DistanceField field = new(map);
			return map.GetTilesOfType(TileType.Source).Average(s => field.StepsFrom(s.Position)) + 0.2 * map.GetTilesOfType(TileType.Buildable).Count();
		}

		#endregion Sizes
	}
}
