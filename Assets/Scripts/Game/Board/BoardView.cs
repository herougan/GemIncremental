using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Map;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// What the board looks like: tiles, rocks, scenery, the ways in and the Core. Only ever reads the Board;
	/// gems and enemies bring their own models (GemFactory, EnemyFactory). Any model that's missing falls
	/// back to a tinted block of the right size, so a zone without art is plain but still plays.
	/// </summary>
	public class BoardView : MonoBehaviour
	{
		/// <summary>Heights the environment models are built to (ArtSource/env/kit.py).</summary>
		const float PlotTop = 0.14f, WallTop = 0.42f, SlabBottom = -0.25f;
		/// <summary>Share of wall tiles with something growing or standing on them.</summary>
		const double Scenery = 0.45;
		/// <summary>Below this share of its health the Core shows its cracks.</summary>
		const double Cracked = 0.35;
		/// <summary>Lamps are lit per vertex and every one costs, so only the few nearest the path are.</summary>
		const int Lamps = 4;

		Board board;
		Transform map;
		readonly Dictionary<Vector2Int, GameObject> rocks = new();
		GameObject core, crackedCore;

		public static BoardView Create(Board board)
		{
			BoardView view = new GameObject("Board").AddComponent<BoardView>();
			view.board = board;
			board.MapChanged += view.Rebuild;
			board.Changed += view.ShowRocks;
			if (board.Map != null) view.Rebuild();
			return view;
		}

		void OnDestroy()
		{
			if (board == null) return;
			board.MapChanged -= Rebuild;
			board.Changed -= ShowRocks;
		}

		void Rebuild()
		{
			if (map != null) Destroy(map.gameObject);
			rocks.Clear();
			map = Child("Map", transform, Vector3.zero);

			string zone = board.Zone.Id;
			// Seeded by the map, so a place looks the same every time the player comes back to it.
			System.Random random = new System.Random(StableHash(zone + board.Map.Width + board.Routes[0][0]));
			string[] floors = Variants(zone, "floor", 3), walls = Variants(zone, "wall", 2);
			string[] props = Props(zone), placeProps = NextDoor == null ? Array.Empty<string>() : Props(NextDoor);

			List<Transform> scenery = new();
			foreach (TileData tile in board.Map.AllTiles())
			{
				if (!board.Marks.IsGround(tile.Position)) continue;
				Vector3 at = board.TileToWorld(tile.Position);
				if (board.Marks.InPlace(tile.Position))
				{
					PlaceTile(tile, at, placeProps, random);
					continue;
				}
				switch (tile.Type)
				{
					case TileType.Wall:
						Piece(zone, Pick(walls, random), at, random.Next(4) * 90, new Vector3(1, WallTop - SlabBottom, 1), WallTop, WallTint);
						if (props.Length > 0 && random.NextDouble() < Scenery) scenery.Add(Prop(zone, props[random.Next(props.Length)], at, random));
						break;
					case TileType.Buildable:
						Piece(zone, "buildable", at, 0, new Vector3(0.94f, PlotTop - SlabBottom, 0.94f), PlotTop, PlotTint);
						break;
					default:
						Piece(zone, Pick(floors, random), at, random.Next(4) * 90, new Vector3(1, -SlabBottom, 1), 0, FloorTint);
						break;
				}
			}

			PlaceLamps(zone, scenery);

			foreach (IReadOnlyList<Vector2Int> route in board.Routes)
			{
				Vector2Int first = route.Count > 1 ? route[1] - route[0] : Vector2Int.up;
				Piece(board.Marks.InPlace(route[0]) ? NextDoor : zone, "source", board.TileToWorld(route[0]), Mathf.Atan2(first.x, first.y) * Mathf.Rad2Deg, new Vector3(0.8f, 0.5f, 0.2f), 0.5f, SourceTint);
			}
			PlaceMarks();
			Vector3 heart = board.TileToWorld(board.Map.GetTilesOfType(TileType.Destination).First().Position);
			core = Piece("common", "core", heart, 0, new Vector3(0.6f, 0.9f, 0.6f), 0.9f, CoreTint);
			crackedCore = Piece("common", "core_cracked", heart, 0, new Vector3(0.6f, 0.6f, 0.6f), 0.6f, CoreTint);
			ShowCore();
			ShowRocks();
		}

		// A look, not a rule, so once a frame is fine.
		void Update() => ShowCore();

		void ShowCore()
		{
			if (core == null || crackedCore == null) return;
			bool broken = Game.Run != null && Game.Run.CoreHealth < Game.Run.CoreMaxHealth * Cracked;
			if (crackedCore.activeSelf == broken && core.activeSelf != broken) return;
			crackedCore.SetActive(broken);
			core.SetActive(!broken);
		}

		void ShowRocks()
		{
			if (map == null || board.Zone == null) return;
			foreach (Vector2Int tile in rocks.Keys.Where(t => !board.HasRock(t)).ToList())
			{
				Destroy(rocks[tile]);
				rocks.Remove(tile);
			}
			foreach (Vector2Int tile in board.Rocks)
			{
				if (!rocks.ContainsKey(tile)) rocks[tile] = Piece(board.Marks.InPlace(tile) ? NextDoor : board.Zone.Id, "rock", board.TileToWorld(tile), (tile.x * 7 + tile.y * 13) % 4 * 90, new Vector3(0.8f, 0.6f, 0.8f), 0.6f, RockTint);
			}
		}

		#region The place next door, the stones and the honeypot

		/// <summary>The place next door keeps its own look, whichever biome it's beside.</summary>
		string NextDoor => board.Marks.Place?.Id;

		static string[] Props(string set) => Enumerable.Range(1, 9).Select(i => $"prop_{i}").Where(p => ModelLibrary.Exists($"Art/Env/{set}/{p}")).ToArray();

		void PlaceTile(TileData tile, Vector3 at, string[] props, System.Random random)
		{
			switch (tile.Type)
			{
				case TileType.Wall:
					Piece(NextDoor, "wall", at, random.Next(4) * 90, new Vector3(1, WallTop - SlabBottom, 1), WallTop, WallTint);
					if (props.Length > 0) Prop(NextDoor, props[random.Next(props.Length)], at, random);
					break;
				case TileType.Buildable:
					Piece(NextDoor, "buildable", at, 0, new Vector3(0.94f, PlotTop - SlabBottom, 0.94f), PlotTop, PlotTint);
					break;
				default:
					Piece(NextDoor, "floor", at, random.Next(4) * 90, new Vector3(1, -SlabBottom, 1), 0, PlaceTint);
					break;
			}
		}

		void PlaceMarks()
		{
			foreach (Spot spot in board.Marks.Spots)
			{
				(string piece, Color tint) = spot.Kind switch
				{
					SpotKind.Quick => ("stone_quick", new Color(1f, 0.62f, 0.24f)), SpotKind.Ward => ("stone_ward", new Color(0.36f, 0.62f, 1f)),
					SpotKind.Mend => ("stone_mend", new Color(0.42f, 0.86f, 0.45f)), _ => ("honeypot", new Color(0.96f, 0.72f, 0.20f)),
				};
				bool pot = spot.Kind == SpotKind.Lure;
				Piece("common", piece, board.TileToWorld(spot.Tile), 0, pot ? new Vector3(0.45f, 0.45f, 0.45f) : new Vector3(0.7f, 0.05f, 0.7f), pot ? 0.45f : 0.05f, tint);
			}
			if (board.Marks.Gate is not (Vector2Int, Vector2Int) gate) return;
			// Both ends of the gate: whoever goes in at the one comes out at the other.
			Piece(NextDoor, "gate", board.TileToWorld(gate.from), 90, new Vector3(0.9f, 0.9f, 0.15f), 0.9f, SourceTint);
			Piece(NextDoor, "gate", board.TileToWorld(gate.to), 0, new Vector3(0.9f, 0.9f, 0.15f), 0.9f, SourceTint);
		}

		#endregion The place next door, the stones and the honeypot

		#region Pieces

		static readonly Color FloorTint = new(0.80f, 0.72f, 0.56f), WallTint = new(0.36f, 0.42f, 0.38f), PlotTint = new(0.58f, 0.66f, 0.70f),
			SourceTint = new(0.65f, 0.25f, 0.30f), CoreTint = new(0.45f, 0.80f, 0.95f), PlaceTint = new(0.86f, 0.84f, 0.76f), RockTint = new(0.48f, 0.45f, 0.43f);

		/// <summary>One model at a spot. `size`, `top` and `tint` only shape the block that stands in for a missing one.</summary>
		GameObject Piece(string set, string piece, Vector3 at, float yaw, Vector3 size, float top, Color tint)
		{
			Transform holder = Child(piece, map, at);
			holder.rotation = Quaternion.Euler(0, yaw, 0);
			GameObject model = ModelLibrary.Env(set, piece, holder);
			if (!ModelLibrary.Exists($"Art/Env/{set}/{piece}"))
			{
				model.transform.localScale = size;
				model.transform.localPosition = new Vector3(0, top - size.y / 2, 0);
				Renderer renderer = model.GetComponentInChildren<Renderer>();
				if (renderer != null) renderer.material.color = tint;
			}
			return holder.gameObject;
		}

		/// <summary>What gives light in this zone (candles in the attic, tubes in the laboratory) does, where it's close enough to the path to be seen doing it.</summary>
		void PlaceLamps(string zone, List<Transform> scenery)
		{
			ZonePalette palette = ZonePalette.Get(zone);
			if (string.IsNullOrEmpty(palette.LampProp) || VisualSettings.Quality == VisualQuality.Low) return;
			List<Vector3> path = board.Routes.SelectMany(r => r).Select(board.TileToWorld).ToList();
			foreach (Transform prop in scenery.Where(p => p.gameObject.name == palette.LampProp).OrderBy(p => path.Min(tile => (tile - p.position).magnitude)).Take(Lamps))
			{
				Light lamp = Child("Lamp", prop, prop.position + new Vector3(0, 0.9f, 0)).gameObject.AddComponent<Light>();
				lamp.type = LightType.Point;
				lamp.color = palette.Lamp;
				lamp.range = 4;
				lamp.intensity = 2;
			}
		}

		Transform Prop(string zone, string prop, Vector3 at, System.Random random)
		{
			Vector3 spot = new Vector3(at.x + (float)(random.NextDouble() - 0.5) * 0.2f, WallTop, at.z + (float)(random.NextDouble() - 0.5) * 0.2f);
			Transform holder = Child(prop, map, spot);
			// Models face +Z and the camera looks that way, so half a turn shows their front; a little off, so a row of trees isn't a row of copies.
			holder.rotation = Quaternion.Euler(0, 180 + (float)(random.NextDouble() - 0.5) * 80, 0);
			float scale = 0.85f + (float)random.NextDouble() * 0.3f;
			holder.localScale = new Vector3(scale, scale, scale);
			ModelLibrary.Env(zone, prop, holder);
			return holder;
		}

		static Transform Child(string name, Transform parent, Vector3 at)
		{
			Transform child = new GameObject(name).transform;
			child.SetParent(parent, false);
			child.position = at;
			return child;
		}

		/// <summary>The plain piece mostly, and its other versions (floor_2, floor_3) now and then.</summary>
		static string[] Variants(string zone, string piece, int count)
		{
			List<string> names = new() { piece, piece, piece };
			for (int i = 2; i <= count; i++)
			{
				if (ModelLibrary.Exists($"Art/Env/{zone}/{piece}_{i}")) names.Add($"{piece}_{i}");
			}
			return names.ToArray();
		}

		static string Pick(string[] from, System.Random random) => from[random.Next(from.Length)];

		/// <summary>string.GetHashCode differs from one launch to the next.</summary>
		static int StableHash(string text)
		{
			int hash = 17;
			foreach (char c in text) hash = unchecked(hash * 31 + c);
			return hash;
		}

		#endregion Pieces
	}
}
