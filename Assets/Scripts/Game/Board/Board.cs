using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Tower;
using TowerDefence.Map;
using TowerDefence.Stages;
using UnityEngine;
using Util.Maths;
// TowerDefence.Map is both a namespace and a class - see CLAUDE.md's note on this.
using MapGrid = TowerDefence.Map.Map;

namespace GemTD
{
	/// <summary>
	/// The map being played, what stands on it and the way enemies walk across it.
	///
	/// Which gems are on the board, and where, lives on the gems themselves (GemInstance.OnBoard/X/Y): they
	/// belong to the inventory, which can change them from under the board by fusing or scrapping. So the
	/// board never keeps a second list of gems, and Refresh makes the live Towers match whatever the
	/// inventory says. What the board does own is the rocks and one remembered layout per map.
	/// </summary>
	public class Board : IBoard, ISaveable
	{
		#region Map

		public MapGrid Map { get; private set; }
		public ZoneDef Zone { get; private set; }

		/// <summary>Raised after a different map is in place, gems and rocks included. Changed follows.</summary>
		public event Action MapChanged;
		public event Action Changed;

		string mapKey;
		Ways ways;
		Landmarks marks;
		readonly List<Vector2Int> rocks = new();
		List<IReadOnlyList<Vector2Int>> routes = new();
		List<IReadOnlyList<Vector3>> skyRoads = new();

		// Tiles are one unit and the map's ground is y = 0, for the camera, the picking and the pathing alike.
		public Vector3 TileToWorld(Vector2Int tile) => new Vector3(tile.x, 0, tile.y);
		/// <summary>Where a gem stands: on top of its plot (BUILDABLE_TOP in ArtSource/env/kit.py).</summary>
		public Vector3 PlotToWorld(Vector2Int tile) => new Vector3(tile.x, 0.14f, tile.y);
		public Vector2Int WorldToTile(Vector3 world) => new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.z));

		public static string MapKeyFor(int globalStage)
		{
			ZoneDef zone = ZoneLibrary.ForRound(globalStage * Balance.RoundsPerStage);
			return $"{zone.Id}/{MapIndexFor(zone, globalStage)}";
		}

		/// <summary>A biome's maps follow each other, each for an equal part of its stages.</summary>
		static int MapIndexFor(ZoneDef zone, int globalStage) => globalStage % Balance.StagesPerZone * zone.Maps.Length / Balance.StagesPerZone;

		/// <summary>How many strips larger than its smallest a map is by now. It goes by the furthest round, so it never shrinks.</summary>
		static int StepsFor(string map, int bestRound)
		{
			int whole = MapSize.StepsToWhole(map);
			return bestRound < Balance.MapWholeRound ? whole * bestRound / Balance.MapWholeRound : whole + bestRound / Balance.RoundsPerZone;
		}

		MapSize size;

		/// <summary>Brings up the map this stage is played on. Coming back to one puts everything back where it was left, also when it has grown since; on a new one the gems find good plots themselves. The field must be clear of enemies.</summary>
		public void EnterStage(int globalStage)
		{
			string key = MapKeyFor(globalStage);
			ZoneDef zone = ZoneLibrary.ForRound(globalStage * Balance.RoundsPerStage);
			string drawn = zone.Maps[MapIndexFor(zone, globalStage)];
			MapSize now = MapSize.Of(drawn, StepsFor(drawn, Game.Run?.BestRound ?? 0));
			if (key == mapKey && now == size) return;

			Zone = zone;
			size = now;
			// The place next door belongs to the second of a biome's maps.
			marks = new Landmarks(size, drawn, Game.Run?.BestRound ?? 0, MapIndexFor(zone, globalStage) == 1 ? PlaceTable.ForZone(zone) : null);
			Map = marks.Map;
			mapKey = key;
			rocks.Clear();
			LayOut();
			LayRoads();
			Refresh();
			MapChanged?.Invoke();
			Changed?.Invoke();
		}

		void RebuildRoutes()
		{
			ways = new Ways(marks);
			routes = RoutesIn(ways);
			if (EntityWaveManager.Instance != null) EntityWaveManager.Instance.SetRoutes(InTurn(routes.Select(r => ToNodes(r)).ToList()));
		}

		/// <summary>The main ways in take turns, and now and then somebody comes through the place next door.</summary>
		List<List<Node>> InTurn(List<List<Node>> all)
		{
			if (marks.NextDoor == null) return all;
			List<List<Node>> main = all.Where(r => !marks.InPlace(r[0].GridPosition)).ToList(), turns = new();
			while (turns.Count < Balance.PlaceShare - 1) turns.AddRange(main);
			turns.AddRange(all.Where(r => marks.InPlace(r[0].GridPosition)));
			return turns;
		}

		/// <summary>One from each way in, next door's last.</summary>
		List<IReadOnlyList<Vector2Int>> RoutesIn(Ways through) =>
			Map.GetTilesOfType(TileType.Source).OrderBy(s => marks.InPlace(s.Position)).Select(source => (IReadOnlyList<Vector2Int>)through.RouteFrom(source.Position)).ToList();

		List<Node> ToNodes(IReadOnlyList<Vector2Int> route, bool fed = false)
		{
			List<Node> nodes = new(route.Count);
			for (int i = 0; i < route.Count; i++)
			{
				nodes.Add(new Node(route[i], TileToWorld(route[i]))
				{
					Jump = i > 0 && marks.Gate is (Vector2Int, Vector2Int) gate && gate.from == route[i - 1] && gate.to == route[i],
					Lure = !fed && marks.Lure == route[i],
				});
			}
			return nodes;
		}

		/// <summary>The air over a map doesn't change with what's built on it, so this is only done when there's a new one.</summary>
		void LayRoads()
		{
			Vector3 middle = new((size.Width - 1) / 2f, 0, (size.Height - 1) / 2f);
			skyRoads = routes.Select(r => (IReadOnlyList<Vector3>)Landmarks.SkyRoad(TileToWorld(r[0]), TileToWorld(r[^1]), middle)).ToList();
			Underfoot.Set(marks, skyRoads.Select((road, i) => road.Select((at, n) => new Node(n == 0 ? routes[i][0] : WorldToTile(at), at)).ToList()));
		}

		public IReadOnlyList<IReadOnlyList<Vector3>> SkyRoads => skyRoads;
		public Spot? SpotAt(Vector2Int tile) => marks?.At(tile);
		public Landmarks Marks => marks;

		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => routes;

		#endregion Map

		#region Gems

		/// <summary>Says, in player words, why nothing on the board may be moved just now. Null for no reason, which is always so in the main game.</summary>
		public Func<string> Held = () => null;

		static IEnumerable<GemInstance> GemsOnBoard() => Game.Inventory?.OnBoard ?? Enumerable.Empty<GemInstance>();

		public int GemSlots => Balance.StartingBoardSlots + (int)Game.NodeValue(ForgeId.Architect, "slots");

		public GemInstance GemAt(Vector2Int tile)
		{
			foreach (GemInstance gem in GemsOnBoard())
			{
				if (gem.X == tile.x && gem.Y == tile.y) return gem;
			}
			return null;
		}

		public string WhyNotPlace(GemInstance gem, Vector2Int tile)
		{
			if (gem == null) return "Pick a gem first.";
			if (Held() is string held) return held;
			if (Map == null || !Map.InBounds(tile)) return "That's off the map.";
			switch (Map.GetTile(tile).Type)
			{
				case TileType.Buildable: break;
				case TileType.Destination: return "That's your Core.";
				case TileType.Wall: return "Nothing can stand there.";
				case TileType.Floor when marks.At(tile) is Spot spot: return spot.Says;
				default: return "Enemies walk there. Gems go on the raised plots.";
			}

			GemInstance other = GemAt(tile);
			if (gem.OnBoard) return other == gem ? "It's already there." : null;
			// A swap leaves as many gems off the board as before, so it's fine even with storage overflowing.
			return other != null || GemsOnBoard().Count() < GemSlots ? null : $"All {GemSlots} gem slots are in use. Swap one out{(Game.Arena == null ? ", or open a slot at the Architect's Table" : "")}.";
		}

		public bool Place(GemInstance gem, Vector2Int tile)
		{
			if (WhyNotPlace(gem, tile) != null) return false;

			GemInstance other = GemAt(tile);
			if (other != null)
			{
				if (gem.OnBoard) SetTile(other, gem.Tile);
				else other.OnBoard = false;
			}
			SetTile(gem, tile);
			Remember();
			Refresh();
			GameEvents.RaiseGemPlaced(gem);
			Changed?.Invoke();
			return true;
		}

		static void SetTile(GemInstance gem, Vector2Int tile)
		{
			gem.OnBoard = true;
			gem.X = tile.x;
			gem.Y = tile.y;
		}

		const string FullStorage = "Your storage is full. Fuse or scrap a gem to make room.";

		static bool StorageIsFull => Game.Inventory != null && Game.Inventory.Stored.Count() >= Game.Inventory.StorageSlots;

		public string WhyNotStore(GemInstance gem)
		{
			if (gem == null) return "Pick a gem first.";
			if (!gem.OnBoard) return "It's already in storage.";
			if (Held() is string held) return held;
			return StorageIsFull ? FullStorage : null;
		}

		public bool Store(GemInstance gem)
		{
			if (WhyNotStore(gem) != null) return false;
			gem.OnBoard = false;
			Remember();
			Refresh();
			Changed?.Invoke();
			return true;
		}

		/// <summary>So nobody who's away, or new, meets a wave with nothing standing.</summary>
		public void FillIfEmpty()
		{
			if (!GemsOnBoard().Any()) AutoFill();
		}

		/// <summary>Puts the strongest stored gems into the free slots, on the best plots left. False if there was nothing to do.</summary>
		public bool AutoFill()
		{
			if (Map == null || Game.Inventory == null) return false;
			int room = GemSlots - GemsOnBoard().Count();
			List<GemInstance> chosen = Game.Inventory.Stored.OrderByDescending(Strength).Take(Math.Max(0, room)).ToList();
			HashSet<Vector2Int> free = FreePlots();
			foreach (GemInstance gem in chosen)
			{
				if (free.Count == 0) break;
				// Now and then one for the flyers: the best plots along the path can all be out of their way.
				int standing = GemsOnBoard().Count();
				SetTile(gem, TakeBest(gem, free, LooksUp(standing)));
			}
			if (chosen.Count == 0) return false;
			Remember();
			Refresh();
			Changed?.Invoke();
			return true;
		}

		/// <summary>Whether the gem that goes down after this many others is one for the flyers.</summary>
		static bool LooksUp(int standing) => standing >= 5 && standing % 3 == 2;

		bool ReachesSky(GemInstance gem) => gem.Def.Shape != AttackShape.Support
			&& skyRoads.Any(road => road.Any(at => { Vector2Int gap = WorldToTile(at) - gem.Tile; return gap.x * gap.x + gap.y * gap.y <= gem.Def.Range * gem.Def.Range; }));

		/// <summary>How many more gems ought to reach the flyers' road: a quarter of those that shoot, one at least. 0 when enough do.</summary>
		public int SkyGap
		{
			get
			{
				if (Map == null || skyRoads.Count == 0) return 0;
				List<GemInstance> armed = GemsOnBoard().Where(g => g.Def.Shape != AttackShape.Support).ToList();
				return armed.Count == 0 ? 0 : Math.Max(0, (armed.Count + 3) / 4 - armed.Count(ReachesSky));
			}
		}

		/// <summary>Moves as many gems as are missing to the free plots that see the most of the flyers' road. The strongest stays where it is, unless it's the only one.</summary>
		public bool GuardSky()
		{
			int gap = SkyGap;
			if (gap == 0) return false;
			List<GemInstance> idle = GemsOnBoard().Where(g => g.Def.Shape != AttackShape.Support && !ReachesSky(g)).OrderByDescending(Strength).ToList();
			HashSet<Vector2Int> free = FreePlots();
			bool moved = false;
			foreach (GemInstance gem in idle.Skip(idle.Count > gap ? 1 : 0).Take(gap))
			{
				if (free.Count == 0) break;
				Vector2Int from = gem.Tile;
				SetTile(gem, TakeBest(gem, free, true));
				if (ReachesSky(gem)) { free.Add(from); moved = true; }
				else { free.Add(gem.Tile); SetTile(gem, from); }
			}
			if (!moved) return false;
			Remember();
			Refresh();
			Changed?.Invoke();
			return true;
		}

		bool Minds(GemInstance gem) => gem.Def.Shape != AttackShape.Support && marks.InPlace(gem.Tile);

		/// <summary>With fewer than four that shoot, none can be spared.</summary>
		public bool NextDoorEmpty => Map != null && marks.NextDoor != null && GemsOnBoard().Count(g => g.Def.Shape != AttackShape.Support) >= 4 && !GemsOnBoard().Any(Minds);

		/// <summary>The second strongest goes: good enough to bring someone down there, and the big map keeps its best. One the flyers' road needs stays.</summary>
		public GemInstance MindNextDoor()
		{
			if (!NextDoorEmpty) return null;
			List<GemInstance> armed = GemsOnBoard().Where(g => g.Def.Shape != AttackShape.Support).OrderByDescending(Strength).ToList();
			int gap = SkyGap;
			foreach (GemInstance gem in armed.Skip(1))
			{
				HashSet<Vector2Int> free = FreePlots();
				free.RemoveWhere(plot => !marks.InPlace(plot));
				if (free.Count == 0) return null;
				Vector2Int from = gem.Tile;
				SetTile(gem, TakeBest(gem, free));
				if (SkyGap > gap) { SetTile(gem, from); continue; }
				Remember();
				Refresh();
				Changed?.Invoke();
				return gem;
			}
			return null;
		}

		HashSet<Vector2Int> FreePlots()
		{
			HashSet<Vector2Int> free = new(Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position));
			foreach (GemInstance gem in GemsOnBoard()) free.Remove(gem.Tile);
			return free;
		}

		/// <summary>How much a gem is worth on the board, as a power of ten. Support gems do nothing alone, so they come last.</summary>
		static double Strength(GemInstance gem)
		{
			GemDef def = gem.Def;
			if (def.Shape == AttackShape.Support) return -1;
			return (double)MathsLib.Log10(Balance.GemAttack(def, gem.Level) * (ddouble)Math.Max(0.01, def.AttacksPerSecond * Math.Max(1, def.Count)));
		}

		/// <summary>The plot that watches the most of the route, or for a support gem the one with the most company. With sky, the roads through the air count double.</summary>
		Vector2Int TakeBest(GemInstance gem, HashSet<Vector2Int> free, bool sky = false)
		{
			List<Vector2Int> watched = gem.Def.Shape == AttackShape.Support
				? GemsOnBoard().Where(g => g != gem).Select(g => g.Tile).ToList()
				: routes.SelectMany(r => r).ToList();
			int ground = watched.Count;
			if (sky && gem.Def.Shape != AttackShape.Support) watched.AddRange(skyRoads.SelectMany(road => road.Select(WorldToTile).Distinct()));
			double reach = gem.Def.Shape == AttackShape.Support ? gem.Def.Auras.Select(a => a.Radius).DefaultIfEmpty(2.5).Max() : gem.Def.Range;

			Vector2Int best = default;
			double bestScore = double.NegativeInfinity;
			foreach (Vector2Int plot in free)
			{
				// Whole tiles in reach decide; how close they are only breaks ties, and the tile order the rest,
				// so the same board always arranges itself the same way.
				double score = 0;
				for (int i = 0; i < watched.Count; i++)
				{
					Vector2Int gap = watched[i] - plot;
					double distance = Math.Sqrt(gap.x * gap.x + gap.y * gap.y);
					if (distance <= reach) score += (1 - distance * 0.01) * (i < ground ? 1 : 2);
				}
				// Company of its own element is worth a little watching less: see Teams.
				score *= 1 + Balance.KinPull * Math.Min(2, GemsOnBoard().Count(g => g != gem && TeamTable.Touch(g.Tile, plot) && (Share.IsOf(g.Def, gem.Def.Element) || Share.IsOf(g.Def, gem.Def.Secondary))));
				score -= (plot.y * Map.Width + plot.x) * 1e-6;
				if (score <= bestScore) continue;
				bestScore = score;
				best = plot;
			}
			free.Remove(best);
			return best;
		}

		/// <summary>Makes the live Towers match the inventory. Safe to call at any time; does nothing where nothing changed.</summary>
		public void Refresh()
		{
			if (Map == null) return;
			HashSet<GemInstance> wanted = new(GemsOnBoard());
			foreach (GemInstance gem in shown.Where(g => !wanted.Contains(g)).ToList())
			{
				GemFactory.Remove(gem);
				shown.Remove(gem);
			}
			foreach (GemInstance gem in wanted)
			{
				shown.Add(gem);
				Tower tower = GemFactory.TowerOf(gem);
				Vector3 plot = PlotToWorld(gem.Tile);
				if (tower == null) GemFactory.Create(gem, plot);
				else
				{
					Transform place = EntityManager.GetTransform(tower);
					if (place != null && place.position != plot) GemFactory.Move(gem, plot);
				}
			}
		}

		// Gems this board has put a Tower on the field for: the only way to find the Tower of one that has since been fused away.
		readonly HashSet<GemInstance> shown = new();

		#endregion Gems

		#region Rocks

		public int RocksPlaced => rocks.Count;
		public IReadOnlyList<Vector2Int> Rocks => rocks;
		public int RockLimit => Balance.StartingRocks + (int)Game.NodeValue(ForgeId.Architect, "rocks");
		public bool HasRock(Vector2Int tile) => Map != null && Map.InBounds(tile) && Map.GetTile(tile).Type == TileType.Rock;

		public string WhyNotRock(Vector2Int tile) => WhyNotRock(tile, out _);

		string WhyNotRock(Vector2Int tile, out Ways after)
		{
			after = null;
			if (Held() is string held) return held;
			if (Map == null || !Map.InBounds(tile)) return "That's off the map.";
			switch (Map.GetTile(tile).Type)
			{
				case TileType.Floor: break;
				case TileType.Rock: return "There's a rock here already.";
				case TileType.Source: return "Enemies come in here. It has to stay open.";
				case TileType.Destination: return "That's your Core.";
				case TileType.Buildable: return "That's a gem plot. Rocks go on the path.";
				default: return "There's no path here to block.";
			}
			if (marks.At(tile) is Spot spot) return spot.Says;
			if (marks.Gate is (Vector2Int, Vector2Int) gate && (gate.from == tile || gate.to == tile)) return "That's the gate. It has to stay open.";
			if (rocks.Count >= RockLimit) return $"All {RockLimit} rocks are down. Pick one up first{(Game.Arena == null ? ", or get more at the Architect's Table" : "")}.";

			Ways blocked = new Ways(marks, tile);
			foreach (TileData source in Map.GetTilesOfType(TileType.Source))
			{
				if (!blocked.Reaches(source.Position)) return "That would close the last way to your Core.";
			}
			foreach (MonsterController walker in Walkers())
			{
				Vector2Int at = WorldToTile(walker.transform.position);
				if (at == tile) return "An enemy is standing there.";
				if (ways.Reaches(at) && !blocked.Reaches(at)) return "That would trap an enemy.";
			}
			after = blocked;
			return null;
		}

		public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int tile) =>
			WhyNotRock(tile, out Ways after) == null ? RoutesIn(after) : null;

		public bool PlaceRock(Vector2Int tile)
		{
			if (WhyNotRock(tile) != null) return false;
			Map.SetTile(tile.x, tile.y, TileType.Rock);
			rocks.Add(tile);
			PathChanged();
			GameEvents.RaiseRockPlaced(tile);
			Changed?.Invoke();
			return true;
		}

		public bool RemoveRock(Vector2Int tile)
		{
			if (Held() != null || !rocks.Remove(tile)) return false;
			Map.SetTile(tile.x, tile.y, TileType.Floor);
			PathChanged();
			Changed?.Invoke();
			return true;
		}

		void PathChanged()
		{
			RebuildRoutes();
			foreach (MonsterController walker in Walkers()) Reroute(walker);
			Remember();
		}

		/// <summary>Everything alive that has to walk. Flyers ignore the ground, so they're never in the way and never sent round.</summary>
		static IEnumerable<MonsterController> Walkers()
		{
			foreach (IEntity entity in EntityManager.Registered)
			{
				if (entity is not Monster || entity.HasLeftField || EnemyFactory.DefOf(entity)?.Flying == true) continue;
				Transform place = EntityManager.GetTransform(entity);
				MonsterController walker = place != null ? place.GetComponent<MonsterController>() : null;
				if (walker != null && !walker.Airborne) yield return walker;
			}
		}

		/// <summary>A fresh route from where this enemy stands. It heads for the middle of its own tile first, or it would cut the corner of whatever it has to turn round, unless it's already on its way out in the right direction.</summary>
		void Reroute(MonsterController walker)
		{
			Vector3 position = walker.transform.position;
			if (!ways.TryNearest(WorldToTile(position), out Vector2Int from)) return;
			List<Node> route = ToNodes(ways.RouteFrom(from, walker.Fed), walker.Fed);
			if (route.Count > 1)
			{
				Vector3 leg = route[1].WorldPosition - route[0].WorldPosition;
				Vector3 offset = position - route[0].WorldPosition;
				float along = offset.x * leg.x + offset.z * leg.z;
				if (along >= 0)
				{
					if (route[0].Lure) walker.Fed = true;
					route.RemoveAt(0);
				}
			}
			// Where it stands comes first: a knockback walks the route backwards and has to find it behind, not ahead.
			route.Insert(0, new Node(from, position));
			walker.Reroute(route);
		}

		#endregion Rocks

		#region Remembered layouts

		[Serializable]
		class Layout
		{
			public string Map;
			/// <summary>Gem uids, and the plot each stands on.</summary>
			public List<string> Gems = new();
			public List<int> Plots = new();
			public List<int> Rocks = new();
		}

		[Serializable]
		class Saved
		{
			public List<Layout> Layouts = new();
		}

		Saved saved = new();

		// Tiles are remembered by a name that stays the same when the map grows.
		int Pack(Vector2Int tile) => marks.ToName(tile);

		void Remember()
		{
			Layout layout = saved.Layouts.Find(l => l.Map == mapKey);
			if (layout == null) saved.Layouts.Add(layout = new Layout { Map = mapKey });
			layout.Gems.Clear();
			layout.Plots.Clear();
			foreach (GemInstance gem in GemsOnBoard())
			{
				if (!Map.InBounds(gem.Tile) || !marks.Has(gem.Tile)) continue; // While a save is going in, the new gems are here before their map is.
				layout.Gems.Add(gem.Uid);
				layout.Plots.Add(Pack(gem.Tile));
			}
			layout.Rocks.Clear();
			layout.Rocks.AddRange(rocks.Select(Pack));
		}

		/// <summary>
		/// Sets up a map just loaded: rocks as they were, then each gem on the plot it had here. A gem that's new
		/// since then takes a plot one of the gone ones left before picking its own: the player chose
		/// those, and a fused gem belongs where its ingredients stood.
		/// </summary>
		void LayOut()
		{
			Layout layout = saved.Layouts.Find(l => l.Map == mapKey) ?? new Layout();

			ways = new Ways(marks);
			foreach (int packed in layout.Rocks)
			{
				if (!marks.TryFind(packed, out Vector2Int tile) || WhyNotRock(tile) != null) continue; // The map was redrawn since, or there are fewer rocks to go round.
				Map.SetTile(tile.x, tile.y, TileType.Rock);
				rocks.Add(tile);
				ways = new Ways(marks);
			}
			RebuildRoutes();

			List<GemInstance> gems = GemsOnBoard().OrderByDescending(Strength).ToList();
			// More than the slots can only come from an edited or older save.
			foreach (GemInstance extra in gems.Skip(GemSlots)) extra.OnBoard = false;
			gems = gems.Take(GemSlots).ToList();

			HashSet<Vector2Int> free = new(Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position));
			List<GemInstance> homeless = new();
			Dictionary<string, Vector2Int> plots = new();
			for (int i = 0; i < layout.Gems.Count && i < layout.Plots.Count; i++) if (marks.TryFind(layout.Plots[i], out Vector2Int stood)) plots[layout.Gems[i]] = stood;
			foreach (GemInstance gem in gems)
			{
				if (plots.TryGetValue(gem.Uid, out Vector2Int plot) && free.Remove(plot)) SetTile(gem, plot);
				else homeless.Add(gem);
			}

			HashSet<Vector2Int> vacated = new(plots.Where(p => gems.All(g => g.Uid != p.Key)).Select(p => p.Value).Where(free.Contains));
			int standing = gems.Count - homeless.Count;
			foreach (GemInstance gem in homeless)
			{
				Vector2Int plot = TakeBest(gem, vacated.Count > 0 ? vacated : free, LooksUp(standing++));
				free.Remove(plot);
				SetTile(gem, plot);
			}
			Remember();
		}

		public string SaveKey => "board";
		public string Save() => JsonUtility.ToJson(saved);

		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			saved.Layouts ??= new List<Layout>();
			mapKey = null; // Whatever is on screen belongs to the game before this one.
		}

		#endregion Remembered layouts

		/// <summary>Follows the inventory from here on. Call once every system is on Game.</summary>
		public void Attach()
		{
			if (Game.Inventory != null) Game.Inventory.Changed += OnInventoryChanged;
		}

		public void Detach()
		{
			if (Game.Inventory != null) Game.Inventory.Changed -= OnInventoryChanged;
		}

		void OnInventoryChanged()
		{
			if (Map == null || mapKey == null) return;
			Refresh();
			Remember();
			Changed?.Invoke();
		}
	}
}
