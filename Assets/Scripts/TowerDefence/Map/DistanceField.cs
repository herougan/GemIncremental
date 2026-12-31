using System.Collections.Generic;
using UnityEngine;

namespace TowerDefence.Map
{
	/// <summary>
	/// Steps to the nearest Destination from every walkable tile, from one flood outwards. PathUtil answers
	/// "what's the way from here"; this answers "does everyone still have a way" for all Sources and living
	/// Monsters at once, which a rock placement has to ask every time the player hovers a tile.
	/// Ignores Lanes: every Destination counts for everybody.
	/// </summary>
	public class DistanceField
	{
		static readonly Vector2Int[] Directions = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
		const int Unreachable = -1;

		readonly int width, height;
		readonly int[] steps;
		readonly (Vector2Int from, Vector2Int to)? link;

		/// <summary>Builds the field as the map is, or as it would be with a rock on `alsoBlocked`. `link` is a one-way passage between two tiles that aren't neighbours; with a `goal` it leads there instead of to the Destinations.</summary>
		public DistanceField(Map map, Vector2Int? alsoBlocked = null, (Vector2Int from, Vector2Int to)? link = null, Vector2Int? goal = null)
		{
			this.link = link;
			width = map.Width;
			height = map.Height;
			steps = new int[width * height];
			for (int i = 0; i < steps.Length; i++) steps[i] = Unreachable;

			Queue<Vector2Int> frontier = new();
			if (goal is Vector2Int only)
			{
				if (only != alsoBlocked)
				{
					steps[Index(only)] = 0;
					frontier.Enqueue(only);
				}
			}
			else foreach (TileData destination in map.GetTilesOfType(TileType.Destination))
			{
				steps[Index(destination.Position)] = 0;
				frontier.Enqueue(destination.Position);
			}
			while (frontier.Count > 0)
			{
				Vector2Int current = frontier.Dequeue();
				if (link is (Vector2Int, Vector2Int) passage && passage.to == current && steps[Index(passage.from)] == Unreachable && passage.from != alsoBlocked)
				{
					steps[Index(passage.from)] = steps[Index(current)] + 1;
					frontier.Enqueue(passage.from);
				}
				foreach (Vector2Int direction in Directions)
				{
					Vector2Int next = current + direction;
					if (!map.InBounds(next) || steps[Index(next)] != Unreachable || next == alsoBlocked) continue;
					if (!PathUtil.IsWalkable(map.GetTile(next).Type)) continue;
					steps[Index(next)] = steps[Index(current)] + 1;
					frontier.Enqueue(next);
				}
			}
		}

		int Index(Vector2Int tile) => tile.y * width + tile.x;

		/// <summary>Steps left from here, or -1 with no way through.</summary>
		public int StepsFrom(Vector2Int tile) => tile.x >= 0 && tile.x < width && tile.y >= 0 && tile.y < height ? steps[Index(tile)] : Unreachable;

		public bool Reaches(Vector2Int tile) => StepsFrom(tile) >= 0;

		/// <summary>A shortest way from `from`, both ends included, or empty. Open ground has many equally short ones: this keeps straight on wherever that's no longer, so a route is a few clean legs rather than a staircase.</summary>
		public List<Vector2Int> RouteFrom(Vector2Int from)
		{
			List<Vector2Int> route = new();
			if (!Reaches(from)) return route;

			route.Add(from);
			Vector2Int current = from;
			Vector2Int heading = default;
			while (StepsFrom(current) > 0)
			{
				if (link is (Vector2Int, Vector2Int) passage && passage.from == current)
				{
					current = passage.to;
					heading = default;
					route.Add(current);
					continue;
				}
				if (heading == default || StepsFrom(current + heading) != StepsFrom(current) - 1)
				{
					foreach (Vector2Int direction in Directions)
					{
						if (StepsFrom(current + direction) != StepsFrom(current) - 1) continue;
						heading = direction;
						break;
					}
				}
				current += heading;
				route.Add(current);
			}
			return route;
		}

		/// <summary>The closest tile with a way through, for something standing off the path (mid-leap, knocked aside). False only if there's none at all.</summary>
		public bool TryNearest(Vector2Int tile, out Vector2Int nearest)
		{
			nearest = tile;
			if (Reaches(tile)) return true;
			int best = int.MaxValue;
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					Vector2Int candidate = new Vector2Int(x, y);
					if (!Reaches(candidate)) continue;
					Vector2Int gap = candidate - tile;
					int distance = gap.x * gap.x + gap.y * gap.y;
					if (distance >= best) continue;
					best = distance;
					nearest = candidate;
				}
			}
			return best != int.MaxValue;
		}
	}
}
