using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using UnityEngine;
using MapGrid = TowerDefence.Map.Map;

namespace GemTD
{
	/// <summary>The first three help whoever steps on them; the lure is what enemies go out of their way for.</summary>
	public enum SpotKind { Quick, Ward, Mend, Lure }

	/// <summary>A tile of the path that does something. No rock can cover one.</summary>
	public readonly struct Spot
	{
		public readonly SpotKind Kind;
		public readonly Vector2Int Tile;
		public Spot(SpotKind kind, Vector2Int tile) { Kind = kind; Tile = tile; }

		public string Name => Kind switch { SpotKind.Quick => "Quickstone", SpotKind.Ward => "Wardstone", SpotKind.Mend => "Mendstone", _ => "Honeypot" };
		public string Says => Kind switch
		{
			SpotKind.Quick => "Whoever steps on this Quickstone runs faster for a while. It can't be covered.",
			SpotKind.Ward => "Whoever steps on this Wardstone gets a shield. It can't be covered.",
			SpotKind.Mend => "Whoever steps on this Mendstone heals for a while. It can't be covered.",
			_ => "Everyone on foot goes past the Honeypot first. Better not to cover it.",
		};
	}

	/// <summary>
	/// What a map has besides path and plots: stones that help enemies, the honeypot they can't resist, the roads through
	/// the air, and the small place next door (PlaceTable) with the gate its enemies come through.
	///
	/// All of it is worked out from the map itself, the same way every time, and by tiles that are there at every size
	/// from then on: a map growing never moves anything.
	/// </summary>
	public class Landmarks
	{
		/// <summary>The map with the place next door beside it, if there is one.</summary>
		public MapGrid Map { get; private set; }
		public readonly List<Spot> Spots = new();
		public Vector2Int? Lure { get; private set; }
		/// <summary>Next door's way out, and where in the main map that leads.</summary>
		public (Vector2Int from, Vector2Int to)? Gate { get; private set; }
		public RectInt? NextDoor { get; private set; }
		/// <summary>Which place that is, or null.</summary>
		public PlaceDef Place { get; private set; }

		readonly MapSize size;
		readonly int width;

		public Landmarks(MapSize size, string drawn, int bestRound, PlaceDef place)
		{
			this.size = size;
			width = size.Width;
			MapSize smallest = MapSize.Of(drawn, 0), whole = MapSize.Of(drawn, MapSize.StepsToWhole(drawn));

			if (bestRound >= Balance.LureRound && Here(LureOn(drawn), smallest) is Vector2Int lure)
			{
				Lure = lure;
				Spots.Add(new Spot(SpotKind.Lure, lure));
			}
			// The rest waits for the map to be whole, so there's room, and so that what's chosen on it is always there.
			bool grown = bestRound >= Balance.MapWholeRound;
			if (grown && place != null && Here(LandingOn(whole), whole) is Vector2Int landing) AddPlace(place, landing);
			else Map = size.Load();
			if (!grown) return;
			SpotKind[] kinds = { SpotKind.Quick, SpotKind.Ward, SpotKind.Mend };
			int first = drawn.Count(c => c == 'B') % kinds.Length;
			for (int i = 0; i < Balance.StoneRounds.Length && bestRound >= Balance.StoneRounds[i]; i++)
			{
				if (Here(StoneOn(whole, Balance.StonePlaces[i]), whole) is Vector2Int tile && Free(tile)) Spots.Add(new Spot(kinds[(first + i) % kinds.Length], tile));
			}
		}

		/// <summary>This tile of another size of the map, on this one.</summary>
		Vector2Int? Here(Vector2Int? tile, MapSize from) => tile is Vector2Int there && size.TryFind(from.ToName(there), out Vector2Int here) ? here : null;

		bool Free(Vector2Int tile) => Gate?.to != tile && Spots.All(s => s.Tile != tile);

		/// <summary>The stone or pot on this tile.</summary>
		public Spot? At(Vector2Int tile)
		{
			foreach (Spot spot in Spots) if (spot.Tile == tile) return spot;
			return null;
		}

		/// <summary>Part of a place, rather than of the gap between the two.</summary>
		public bool IsGround(Vector2Int tile) => tile.x < width ? tile.y < size.Height : InPlace(tile);
		public bool InPlace(Vector2Int tile) => NextDoor is RectInt there && there.Contains(tile);

		#region Choosing

		static List<Vector2Int> Floor(MapGrid map) => map.GetTilesOfType(TileType.Floor).Select(t => t.Position).ToList();
		static List<Vector2Int> Sources(MapGrid map) => map.GetTilesOfType(TileType.Source).Select(t => t.Position).ToList();

		static readonly Dictionary<string, Vector2Int?> lures = new();

		/// <summary>Off the way, by about the share of the walk that Balance asks for. On the smallest size, but somewhere that can be walked to at every size up to the whole map: a strip added in between can cut a corner off.</summary>
		static Vector2Int? LureOn(string drawn)
		{
			if (lures.TryGetValue(drawn, out Vector2Int? found)) return found;
			MapSize size = MapSize.Of(drawn, 0);
			List<(MapSize size, MapGrid map, DistanceField home)> later = Enumerable.Range(0, MapSize.StepsToWhole(drawn) + 1).Select(i => MapSize.Of(drawn, i)).Select(s => (s, s.Load())).Select(s => (s.s, s.Item2, new DistanceField(s.Item2))).ToList();
			MapGrid map = size.Load();
			DistanceField home = new(map);
			List<Vector2Int> sources = Sources(map);
			double wanted = Math.Max(4, sources.Average(home.StepsFrom) * Balance.LureDetour);
			double Detour(MapGrid on, DistanceField back, Vector2Int tile)
			{
				DistanceField field = new(on, goal: tile);
				List<Vector2Int> from = Sources(on);
				return from.All(field.Reaches) && back.Reaches(tile) ? from.Average(s => field.StepsFrom(s) + back.StepsFrom(tile) - back.StepsFrom(s)) : -1;
			}
			// How much longer the way by this tile is, at the size where that's least: ways round open up as a map grows.
			double Least(Vector2Int tile) => later.Min(l => l.size.TryFind(size.ToName(tile), out Vector2Int there) ? Detour(l.map, l.home, there) : -1);

			Vector2Int? best = null;
			double bestScore = double.PositiveInfinity;
			foreach (Vector2Int tile in Floor(map))
			{
				if (home.StepsFrom(tile) < 3) continue; // Not on the Core's doorstep.
				double detour = Detour(map, home, tile);
				if (detour < 1) continue;
				double least = Least(tile);
				if (least < 0) continue;
				double score = Math.Abs(detour - wanted) + Math.Max(0, 4 - least) * 3 + tile.y * 1e-3 + tile.x * 1e-4;
				if (score >= bestScore) continue;
				bestScore = score;
				best = tile;
			}
			return lures[drawn] = best;
		}

		/// <summary>On the side the place next door is, and about as far from the Core as the other ways in, without being one of them.</summary>
		static Vector2Int? LandingOn(MapSize size)
		{
			MapGrid map = size.Load();
			DistanceField home = new(map);
			List<Vector2Int> sources = Sources(map);
			double walk = sources.Average(home.StepsFrom);
			return Floor(map).Where(t => home.StepsFrom(t) >= 4 && sources.All(s => Math.Abs(s.x - t.x) + Math.Abs(s.y - t.y) >= 4))
				.OrderByDescending(t => t.x * 0.5 - Math.Abs(home.StepsFrom(t) - walk * 0.7) - t.y * 1e-3).Select(t => (Vector2Int?)t).FirstOrDefault();
		}

		/// <summary>On the way of the first source, this far along it.</summary>
		static Vector2Int? StoneOn(MapSize size, double along)
		{
			MapGrid map = size.Load();
			List<Vector2Int> route = new DistanceField(map).RouteFrom(Sources(map)[0]);
			return route.Count < 8 ? null : route[(int)(route.Count * along)];
		}

		#endregion Choosing

		#region Next door

		void AddPlace(PlaceDef place, Vector2Int landing)
		{
			string[] rows = size.Text.Split('\n'), plan = place.Rows;
			int left = width + 1, top = (rows.Length - plan.Length) / 2;
			Place = place;
			NextDoor = new RectInt(left, top, plan[0].Length, plan.Length);
			for (int y = 0; y < rows.Length; y++)
			{
				int row = y - top;
				bool here = row >= 0 && row < plan.Length;
				rows[y] += "#" + (here ? plan[row].Replace('G', '.') : new string('#', plan[0].Length));
				if (here && plan[row].IndexOf('G') is int x && x >= 0) Gate = (new Vector2Int(left + x, y), landing);
			}
			Map = MapGenerator.LoadMap(string.Join("\n", rows));
		}

		#endregion Next door

		#region Names

		/// <summary>A number for a tile that stays the same when the map grows. Next door's are below zero, by their place in it.</summary>
		public int ToName(Vector2Int tile) => InPlace(tile) ? -1 - ((tile.y - NextDoor.Value.y) * 100 + tile.x - NextDoor.Value.x) : size.ToName(tile);

		public bool TryFind(int name, out Vector2Int tile)
		{
			if (name >= 0) return size.TryFind(name, out tile);
			tile = default;
			if (NextDoor is not RectInt there) return false;
			tile = new Vector2Int(there.x + (-1 - name) % 100, there.y + (-1 - name) / 100);
			return there.Contains(tile);
		}

		public bool Has(Vector2Int tile) => tile.x < width || InPlace(tile);

		#endregion Names

		#region The air

		/// <summary>How flyers come from here: one wide bend over the map, the same one every time, whatever is built below.</summary>
		public static List<Vector3> SkyRoad(Vector3 from, Vector3 to, Vector3 middle)
		{
			Vector3 leg = to - from, side = new Vector3(leg.z, 0, -leg.x);
			// It bends towards the middle of the map, where there's something to fly over. Straight across the middle it goes left.
			Vector3 inward = middle - (from + to) * 0.5f;
			if (inward.x * side.x + inward.z * side.z < 0) side = side * -1f;
			Vector3 bend = (from + to) * 0.5f + side * (Balance.SkyBend * 2);
			const int Legs = 12;
			List<Vector3> road = new();
			for (int i = 0; i <= Legs; i++)
			{
				float t = i / (float)Legs;
				road.Add(from * ((1 - t) * (1 - t)) + bend * (2 * t * (1 - t)) + to * (t * t));
			}
			return road;
		}

		#endregion The air
	}

	/// <summary>Every way there is on foot, as the map is or as it would be with one more rock.</summary>
	public class Ways
	{
		readonly DistanceField home, toLure;
		readonly Landmarks marks;

		public Ways(Landmarks marks, Vector2Int? alsoBlocked = null)
		{
			this.marks = marks;
			home = new DistanceField(marks.Map, alsoBlocked, marks.Gate);
			if (marks.Lure is Vector2Int lure) toLure = new DistanceField(marks.Map, alsoBlocked, marks.Gate, lure);
		}

		public bool Reaches(Vector2Int tile) => home.Reaches(tile) && (toLure == null || toLure.Reaches(tile));
		public bool TryNearest(Vector2Int tile, out Vector2Int nearest) => home.TryNearest(tile, out nearest);

		/// <summary>By way of the honeypot, unless they've been.</summary>
		public List<Vector2Int> RouteFrom(Vector2Int tile, bool fed = false)
		{
			if (toLure == null || fed) return home.RouteFrom(tile);
			List<Vector2Int> route = toLure.RouteFrom(tile);
			if (route.Count > 0) route.AddRange(home.RouteFrom(marks.Lure.Value).Skip(1));
			return route;
		}
	}

	/// <summary>The ground under the enemies' feet, for them to ask: the board fills it in whenever the map changes.</summary>
	public static class Underfoot
	{
		static Landmarks marks;
		static readonly Dictionary<Vector2Int, int> stones = new();
		static readonly Dictionary<Vector2Int, List<Node>> skies = new();

		public static void Set(Landmarks now, IEnumerable<List<Node>> roads)
		{
			Clear();
			marks = now;
			for (int i = 0; i < now.Spots.Count; i++) if (now.Spots[i].Kind != SpotKind.Lure) stones[now.Spots[i].Tile] = i;
			foreach (List<Node> road in roads) skies[road[0].GridPosition] = road;
		}

		public static void Clear()
		{
			marks = null;
			stones.Clear();
			skies.Clear();
		}

		public static bool HasStones => stones.Count > 0;

		/// <summary>The road through the air from this way in, or null where there's none.</summary>
		public static List<Node> SkyFrom(Vector2Int source) => skies.TryGetValue(source, out List<Node> road) ? road : null;

		/// <summary>The place next door this spot is in, or null.</summary>
		public static PlaceDef PlaceAt(Vector3 at) => marks?.NextDoor != null && marks.InPlace(TileOf(at)) ? marks.Place : null;

		/// <summary>What the one who fell here pays extra: the garden is worth defending.</summary>
		public static double GoldFactor(TowerDefence.Entity.IEntity fallen)
		{
			if (marks?.NextDoor == null || EnemyFactory.UnitOf(fallen) is not EnemyUnit unit || unit.Body == null) return 1;
			return PlaceAt(unit.Position)?.Id == PlaceTable.Garden ? Balance.GardenGold : 1;
		}

		public static Vector2Int TileOf(Vector3 at) => new(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z));

		/// <summary>Whatever this tile does to somebody who steps on it. `had` remembers which stones it has had: each works once on everyone.</summary>
		public static void SteppedOn(EnemyUnit unit, Vector2Int tile, ref int had)
		{
			if (!stones.TryGetValue(tile, out int index) || (had & 1 << index) != 0) return;
			had |= 1 << index;
			switch (marks.Spots[index].Kind)
			{
				case SpotKind.Quick: unit.Haste.Set("quickstone", Balance.QuickFactor, Balance.QuickSeconds); break;
				case SpotKind.Ward: unit.GiveShield(unit.MaxHealth * Balance.WardShare); break;
				case SpotKind.Mend: unit.Mended(Balance.MendShare, Balance.MendSeconds); break;
			}
		}
	}
}
