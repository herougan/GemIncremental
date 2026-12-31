// Every system on Game as a small, honest fake: enough rules to play with, and a log of what was asked.
// Content tables that are still empty are filled from Docs/content, so the interface can be seen with the
// real roster before the real tables exist.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text.Json;
using GemTD; using TowerDefence.Map; using TowerDefence.Stats; using UnityEngine; using Util.Maths;

namespace UiFakes
{
	public static class Fake
	{
		public static readonly List<string> Log = new();
		public static bool Did(string start) => Log.Any(l => l.StartsWith(start));
		public static DateTime Now = new(2026, 12, 25, 9, 0, 0, DateTimeKind.Utc);

		public static Places Places; public static StandIn Teams;
		public static Wallet Wallet; public static Inventory Inventory; public static Run Run; public static Board Board; public static Mulligan Mulligan; public static Quests Quests; public static Daily Daily; public static Offline Offline; public static Save Save; public static Audio Audio; public static Runeforge Runeforge; public static Lab Lab; public static Cutter Cutter;

		/// <summary>The real thing, already begun, so it's open whatever the round.</summary>
		static IForge Late(Player.Forge forge, string node) { forge.Load($"{{\"Nodes\":[{{\"Id\":\"{node}\",\"Level\":2}}]}}"); forge.Listen(true); return forge; }

		/// <summary>day 1: one gem, nothing else yet. Otherwise a player three and a half weeks in.</summary>
		public static void Everything(bool dayOne = false)
		{
			Tables();
			Game.Reset(); Log.Clear(); Clock.Source = () => Now;
			Game.Wallet = Wallet = new Wallet(); Game.Inventory = Inventory = new Inventory(); Game.Levels = new Levels(); Game.Fusion = new Fusion(); Game.Board = Board = new Board(); Game.Run = Run = new Run(); Game.Mulligan = Mulligan = new Mulligan();
			foreach (ForgeId id in Enum.GetValues(typeof(ForgeId))) Game.Forges[id] = id switch { ForgeId.Runeforge => Runeforge = new Runeforge(), ForgeId.Research => Lab = new Lab(), ForgeId.GemCutter => Cutter = new Cutter(), ForgeId.Champion => Late(new Champion(), "champ_might"), ForgeId.StarChart => Late(new StarChart(), "star_telescope"), ForgeId.Crucible => Late(new Crucible(), "flux"), ForgeId.Dawn => Late(new Dawn(), "dawn_first"), _ => new Forge(id) };
			Game.Runeforge = Runeforge; Game.Research = Lab; Game.GemCutter = Cutter;
			Game.Quests = Quests = new Quests(); Game.Achievements = new Achievements(); Game.Daily = Daily = new Daily(); Game.Offline = Offline = new Offline(); if (!dayOne) { Game.Errands = new Errands(new GameCalendar(), new Tally()); Errand first = Game.Errands.Offers.FirstOrDefault(); if (first != null) Game.Errands.Send(first, Game.Errands.Best(first)); } Game.Compendium = new Compendium(); if (!dayOne) Game.Places = Places = new Places(); Game.Teams = Teams = new StandIn(); Game.Save = Save = new Save(); Game.Audio = Audio = new Audio();
			if (dayOne)
			{
				Wallet.Have[CurrencyKind.Gold] = 64; Inventory.Own("ruby", 1).IsNew = true; Run.GlobalRound = Run.BestRound = 0; Run.Phase = RunPhase.Idle; Run.MaxSpeed = 1; Run.WaveInRound = 0; Run.CoreHealth = Run.CoreMaxHealth = 20; Inventory.BoardSlots = 4; Mulligan.PendingPicks = 0; Offline.Pending = null; Daily.IsReady = true; Daily.Streak = 0; Runeforge.All.Clear(); Lab.Now.Clear();
				Quests.Journey = new Goal { Id = "journey_place", Title = "A Gem on the Board", Description = "Put a gem on one of the raised tiles.", Icon = "place", Target = 1, Rewards = { new Reward { RandomGemTier = 1 } } };
				return;
			}
			Wallet.Have[CurrencyKind.Gold] = 1.284e9; Wallet.Have[CurrencyKind.Dust] = 14230; Wallet.Have[CurrencyKind.Prism] = 37;
			(string, int, int, int)[] placed = { ("opal", 48, 5, 4), ("garnet", 46, 5, 7), ("citrine", 41, 9, 4), ("moonstone", 44, 9, 7), ("hematite", 39, 12, 7), ("malachite", 40, 2, 2) };
			foreach (var (id, level, x, y) in placed) { GemInstance g = Inventory.Own(id, level); g.OnBoard = true; g.X = x; g.Y = y; }
			foreach (var (id, level) in new[] { ("jade", 21), ("ruby", 12), ("ruby", 3), ("topaz", 8), ("amethyst", 5), ("tanzanite", 18), ("zircon", 9), ("emerald", 1), ("sapphire", 2) }) Inventory.Own(id, level);
			Inventory.All.First(g => g.DefId == "jade").IsNew = true; Inventory.All.First(g => g.DefId == "tanzanite").Locked = true;
			Inventory.All[0].Runes.Add(Runeforge.All[0].Uid); Inventory.All[3].Runes.Add(Runeforge.All[1].Uid);
		}

		#region Tables

		static void Tables()
		{
			string root = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(root, "Docs", "content"))) root = Path.GetDirectoryName(root);
			if (GemLibrary.All.Count == 0)
			{
				List<GemDef> gems = new();
				foreach (JsonElement row in JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Docs/content/gems.json"))).RootElement.EnumerateArray())
				{
					string source = row.GetProperty("source").GetString();
					Enum.TryParse(row.GetProperty("element").GetString(), out ElementType element); Enum.TryParse(row.GetProperty("secondary").GetString() ?? "None", out ElementType second);
					AttackShape shape = (AttackShape)(gems.Count % 7);
					gems.Add(new GemDef { Id = row.GetProperty("id").GetString(), Name = row.GetProperty("name").GetString(), Tier = row.GetProperty("tier").GetInt32(), Element = element, Secondary = second, Source = source == "basic" ? GemSource.Basic : source == "trophy" ? GemSource.Trophy : GemSource.Fusion, Shape = shape, Range = 3.4, Blurb = Blurbs[(int)shape], Lore = "Cut by a jeweller who never said where the stone came from." });
				}
				foreach (GemDef def in gems.Where(g => g.Source == GemSource.Fusion))
				{
					List<GemDef> below = gems.Where(g => g.Tier == def.Tier - 1 && g.Source != GemSource.Trophy).ToList();
					GemDef Pick(ElementType e, int salt) { List<GemDef> fit = below.Where(g => g.Element == e || g.Secondary == e).ToList(); if (fit.Count == 0) fit = below; return fit[(def.Id.Sum(c => c) + salt) % fit.Count]; }
					ElementType other = def.Secondary == ElementType.None ? def.Element : def.Secondary;
					def.Recipe = def.Id == "opal" ? new[] { "ruby", "sapphire", "emerald" } : def.Id == "garnet" ? new[] { "topaz", "amethyst", "ruby" } : def.Tier == 2 ? new[] { Pick(def.Element, 0).Id, Pick(other, 1).Id } : new[] { Pick(def.Element, 0).Id, Pick(other, 1).Id, gems[def.Id.Length % 5].Id };
				}
				gems.First(g => g.Id == "frostfire").AltRecipe = new[] { "everfrost", "opal" };
				int z = 0; foreach (GemDef def in gems.Where(g => g.Source == GemSource.Trophy)) def.TrophyZone = new[] { "forest", "orchard", "desert", "hive", "ocean", "marble", "ice", "haunted", "security", "techno", "false_beings", "hell" }[z++];
				Fill(typeof(GemLibrary), gems, gems.ToDictionary(g => g.Id));
			}
			JsonElement content = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "Docs/content/enemies.json"))).RootElement;
			if (ZoneLibrary.All.Count == 0) Fill(typeof(ZoneLibrary), content.GetProperty("zones").EnumerateArray().Select(r => new ZoneDef { Index = r.GetProperty("index").GetInt32(), Id = r.GetProperty("id").GetString(), Name = r.GetProperty("name").GetString(), Blurb = Sentence(r.GetProperty("mood").GetString()) }).ToList(), null);
			if (EnemyLibrary.All.Count == 0)
			{
				List<EnemyDef> enemies = content.GetProperty("enemies").EnumerateArray().Select(r => { Enum.TryParse(r.GetProperty("role").GetString(), true, out EnemyRole role); return new EnemyDef { Id = r.GetProperty("id").GetString(), Name = r.GetProperty("name").GetString(), Zone = r.GetProperty("zone").GetString(), Role = role, Body = r.GetProperty("body").GetString(), Flying = r.GetProperty("body").GetString() == "flyer", Blurb = Sentence(r.GetProperty("idea").GetString()) }; }).ToList();
				enemies[2].Weakness[ElementType.Fire] = 1.5; enemies[2].Weakness[ElementType.Nature] = 0.5;
				Fill(typeof(EnemyLibrary), enemies, enemies.ToDictionary(e => e.Id));
			}
		}
		static readonly string[] Blurbs = { "One hard shot at a time.", "Splashes everything near its target.", "Jumps to three more, each a little weaker.", "A line through everything in its way.", "Hits all in reach at once.", "Five shots at five targets.", "Never shoots. Its neighbours hit harder." };
		static string Sentence(string s) => char.ToUpper(s[0]) + s[1..] + ".";
		static void Fill(Type library, object all, object byId)
		{
			const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic;
			library.GetField("all", F).SetValue(null, all); library.GetField("byId", F)?.SetValue(null, byId);
		}

		#endregion Tables
	}

	public class Wallet : IWallet
	{
		public readonly Dictionary<CurrencyKind, ddouble> Have = new() { [CurrencyKind.Gold] = 0, [CurrencyKind.Dust] = 0, [CurrencyKind.Prism] = 0, [CurrencyKind.Crystal] = 0, [CurrencyKind.Mile] = 0, [CurrencyKind.Spark] = 0, [CurrencyKind.Star] = 0, [CurrencyKind.Valor] = 5, [CurrencyKind.Essence] = 14, [CurrencyKind.Light] = 11 };
		public event Action<CurrencyKind> Changed;
		public ddouble Get(CurrencyKind kind) => Have[kind]; public bool CanAfford(CurrencyKind kind, ddouble amount) => Have[kind] >= amount;
		public void Add(CurrencyKind kind, ddouble amount) { Have[kind] += amount; Changed?.Invoke(kind); }
		public bool TrySpend(CurrencyKind kind, ddouble amount) { if (!CanAfford(kind, amount)) return false; Have[kind] -= amount; Fake.Log.Add($"spend {kind}"); Changed?.Invoke(kind); return true; }
	}

	public class Inventory : IInventory
	{
		readonly List<GemInstance> all = new(); readonly HashSet<string> found = new();
		public event Action Changed; public void Raise() => Changed?.Invoke();
		public GemInstance Own(string id, int level) { GemInstance g = new() { DefId = id, Level = level, IsNew = false }; all.Add(g); found.Add(id); return g; }
		public IReadOnlyList<GemInstance> All => all; public IEnumerable<GemInstance> OnBoard => all.Where(g => g.OnBoard); public IEnumerable<GemInstance> Stored => all.Where(g => !g.OnBoard).Take(StorageSlots);
		public int BoardSlots { get; set; } = 7; public int StorageSlots { get; set; } = 18; public IReadOnlyList<GemInstance> Overflow => all.Where(g => !g.OnBoard).Skip(StorageSlots).ToList();
		public GemInstance Grant(string defId, GrantReason reason, int level = 1) { bool isNew = !found.Contains(defId); GemInstance g = Own(defId, level); g.IsNew = true; Changed?.Invoke(); GameEvents.RaiseGemGained(g, reason); if (isNew) GameEvents.RaiseGemDiscovered(defId); return g; }
		public bool HasDiscovered(string defId) => found.Contains(defId) || (GemLibrary.TryGet(defId, out GemDef d) && d.Tier < 3 && all.Count > 5); public int DiscoveredCount => GemLibrary.All.Count(g => HasDiscovered(g.Id));
		public ddouble ScrapValue(GemInstance gem) => 120 * gem.Level;
		public bool Scrap(GemInstance gem) { if (gem.OnBoard || gem.Locked) return false; Fake.Log.Add("scrap " + gem.DefId); all.Remove(gem); Game.Wallet?.Add(CurrencyKind.Dust, ScrapValue(gem)); Changed?.Invoke(); return true; }
		public void Remove(GemInstance gem) => all.Remove(gem);
	}

	public class Levels : IGemLevels
	{
		public int MaxLevel(GemInstance gem) => 60;
		public ddouble Cost(GemInstance gem, int levels = 1) { double sum = 0; for (int i = 0; i < levels; i++) sum += 10 * Math.Pow(1.32, gem.Level + i); return sum; }
		public int Affordable(GemInstance gem) { int n = 0; while (gem.Level + n < MaxLevel(gem) && Game.Wallet != null && Game.Wallet.CanAfford(CurrencyKind.Gold, Cost(gem, n + 1))) n++; return n; }
		public bool LevelUp(GemInstance gem, int levels = 1) { if (gem.Level + levels > MaxLevel(gem) || Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Gold, Cost(gem, levels))) return false; gem.Level += levels; Fake.Log.Add($"level {gem.DefId} {levels}"); GameEvents.RaiseGemLevelled(gem); return true; }
		public ddouble Stat(GemInstance gem, StatType stat) => stat switch { StatType.Attack => 1.84e6, StatType.AttackSpeed => 1.32, StatType.Range => 3.4, StatType.CritChance => 0.17, StatType.CritDamage => 1.85, _ => 0 };
		public ddouble DamagePerSecond(GemInstance gem) => 2.78e6;
	}

	public class Fusion : IFusion
	{
		IEnumerable<GemInstance> Free => Game.Inventory == null ? Enumerable.Empty<GemInstance>() : Game.Inventory.All.Where(g => !g.Locked);
		public IReadOnlyList<FusionOption> Available()
		{
			List<FusionOption> list = new();
			foreach (GemDef def in GemLibrary.All) foreach (string[] way in new[] { def.Recipe, def.AltRecipe }) if (way.Length > 0 && way.GroupBy(i => i).All(n => Free.Count(g => g.DefId == n.Key) >= n.Count())) list.Add(new FusionOption { Result = def, Slots = way.Select(i => Free.Where(g => g.DefId == i).ToList()).ToList() });
			return list;
		}
		public IReadOnlyList<GemDef> UsesOf(string defId) => GemLibrary.All.Where(d => d.Recipe.Contains(defId) || d.AltRecipe.Contains(defId)).ToList();
		public List<GemInstance> Preview(FusionOption option, GemInstance anchor = null)
		{
			List<GemInstance> used = new();
			foreach (List<GemInstance> slot in option.Slots) { GemInstance g = anchor != null && slot.Contains(anchor) && !used.Contains(anchor) ? anchor : slot.Where(s => !used.Contains(s) && s != anchor).OrderBy(s => s.OnBoard).ThenBy(s => s.Level).FirstOrDefault(); if (g == null) return null; used.Add(g); }
			return used;
		}
		public int ResultLevel(FusionOption option, GemInstance anchor = null) => Math.Max(1, (Preview(option, anchor)?.Max(g => g.Level) ?? 1) - 1);
		public GemInstance Fuse(FusionOption option, GemInstance anchor = null)
		{
			List<GemInstance> used = Preview(option, anchor); if (used == null || used.Any(g => !Game.Inventory.All.Contains(g))) return null;
			int level = ResultLevel(option, anchor); foreach (GemInstance g in used) ((Inventory)Game.Inventory).Remove(g);
			GemInstance made = Game.Inventory.Grant(option.Result.Id, GrantReason.Fusion, level); if (anchor != null && anchor.OnBoard) { made.OnBoard = true; made.X = anchor.X; made.Y = anchor.Y; }
			Fake.Log.Add($"fuse {option.Result.Id}{(made.OnBoard ? " on board" : "")}"); GameEvents.RaiseGemFused(made); return made;
		}
	}

	public class Board : IBoard
	{
		public int SkyGap { get; set; }
		public bool NextDoorEmpty { get; set; }
		public GemInstance MindNextDoor() { NextDoorEmpty = false; return Game.Inventory.OnBoard.First(); }
		public bool GuardSky() { bool gap = SkyGap > 0; SkyGap = 0; return gap; }
		public static readonly string[] Rows = { "wwwwwwwwwwww", "wbbbbbbbbbSw", "wbbfffffffff", "wbffffbbbbfw", "wbfbbbbbbbfw", "wbffbbfffffw", "wbbfbbfbbbbw", "wbffffffbbbw", "wbfbbbbfffbw", "wbffbbbbbfbw", "wbbfffbbffbw", "wwbbbffffbbw", "wbbbbbbbffbw", "wbffffffffbw", "wbCbbbbbbbbw", "wwwwwwwwwwww" };
		public Board()
		{
			Map = new Map(16, 12);
			for (int x = 0; x < 16; x++) for (int y = 0; y < 12; y++) Map.SetTile(x, y, Rows[x][y] switch { 'b' => TileType.Buildable, 'f' => TileType.Floor, 'S' => TileType.Source, 'C' => TileType.Destination, _ => TileType.Wall });
			rocks.Add(new Vector2Int(2, 4)); rocks.Add(new Vector2Int(3, 2));
		}
		readonly HashSet<Vector2Int> rocks = new(); public event Action Changed; public void Raise() => Changed?.Invoke();
		public Map Map { get; } public Vector3 TileToWorld(Vector2Int t) => new(t.x, 0, t.y); public Vector2Int WorldToTile(Vector3 w) => new((int)Math.Round(w.x), (int)Math.Round(w.z));
		public GemInstance GemAt(Vector2Int tile) => Game.Inventory?.OnBoard.FirstOrDefault(g => g.Tile == tile);
		public string WhyNotPlace(GemInstance gem, Vector2Int tile) => !Map.InBounds(tile) ? "That's off the map." : Map.GetTile(tile).Type != TileType.Buildable ? "Enemies walk there. Gems go on the raised plots." : gem.OnBoard || Game.Inventory == null || GemAt(tile) != null || Game.Inventory.OnBoard.Count() < Game.Inventory.BoardSlots ? null : $"All {Game.Inventory.BoardSlots} gem slots are in use.";
		public bool Place(GemInstance gem, Vector2Int tile)
		{
			if (WhyNotPlace(gem, tile) != null) return false; GemInstance other = GemAt(tile);
			if (other != null && other != gem) { if (gem.OnBoard) { other.X = gem.X; other.Y = gem.Y; } else other.OnBoard = false; }
			gem.OnBoard = true; gem.X = tile.x; gem.Y = tile.y; Fake.Log.Add($"place {gem.DefId} {tile}{(other != null ? " swap" : "")}"); GameEvents.RaiseGemPlaced(gem); Changed?.Invoke(); return true;
		}
		public string WhyNotStore(GemInstance gem) => gem.OnBoard ? null : "It's already in storage."; public bool Store(GemInstance gem) { if (!gem.OnBoard) return false; gem.OnBoard = false; Fake.Log.Add("store " + gem.DefId); Changed?.Invoke(); return true; }
		public int RocksPlaced => rocks.Count; public int RockLimit { get; set; } = 5; public bool HasRock(Vector2Int tile) => rocks.Contains(tile);
		public string WhyNotRock(Vector2Int tile) => !Map.InBounds(tile) || Map.GetTile(tile).Type != TileType.Floor ? "Rocks go on the path." : tile == new Vector2Int(2, 10) ? "That would close the only way to the Core." : RocksPlaced >= RockLimit ? "Every rock is in use." : null;
		public bool PlaceRock(Vector2Int tile) { if (WhyNotRock(tile) != null) return false; rocks.Add(tile); Fake.Log.Add($"rock {tile}"); GameEvents.RaiseRockPlaced(tile); Changed?.Invoke(); return true; }
		public bool RemoveRock(Vector2Int tile) { if (!rocks.Remove(tile)) return false; Fake.Log.Add($"unrock {tile}"); Changed?.Invoke(); return true; }
		static List<Vector2Int> Walk(params int[] xy) { List<Vector2Int> all = new() { new(xy[0], xy[1]) }; for (int i = 2; i < xy.Length; i += 2) { Vector2Int to = new(xy[i], xy[i + 1]); while (all[^1] != to) all.Add(new(all[^1].x + Math.Sign(to.x - all[^1].x), all[^1].y + (to.x == all[^1].x ? Math.Sign(to.y - all[^1].y) : 0))); } return all; }
		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => new[] { Walk(1, 10, 5, 10, 5, 6, 7, 6, 7, 2, 9, 2, 9, 3, 10, 3, 10, 5, 11, 5, 11, 8, 13, 8, 13, 2, 14, 2) };
		public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int tile) => WhyNotRock(tile) != null ? null : new[] { Walk(1, 10, 2, 10, 2, 3, 5, 3, 7, 3, 7, 2, 9, 2, 9, 3, 10, 3, 10, 5, 11, 5, 11, 8, 13, 8, 13, 2, 14, 2) };
	}

	public class Run : IRunLoop
	{
		public event Action Changed; public void Raise() => Changed?.Invoke();
		public int GlobalRound { get; set; } = 236; public int World => GlobalRound / Balance.RoundsPerWorld; public ZoneDef Zone => ZoneLibrary.All.Count == 0 ? null : ZoneLibrary.ForRound(GlobalRound); public int StageInZone => GlobalRound / Balance.RoundsPerStage % Balance.StagesPerZone; public int RoundInStage => GlobalRound % Balance.RoundsPerStage; public int WaveInRound { get; set; } = 3;
		public int BestRound { get; set; } = 236; public RunPhase Phase { get; set; } = RunPhase.Fighting; public int EnemiesLeft { get; set; } = 12; public double CoreHealth { get; set; } = 34; public double CoreMaxHealth { get; set; } = 38;
		bool frozen; public bool Frozen { get => frozen; set { if (frozen == value) return; frozen = value; Fake.Log.Add(value ? "freeze" : "resume"); GameEvents.RaiseFrozenChanged(value); Changed?.Invoke(); } }
		int speed = 2; public int Speed { get => speed; set { speed = Math.Clamp(value, 1, MaxSpeed); Fake.Log.Add("speed " + speed); Changed?.Invoke(); } } public int MaxSpeed { get; set; } = 3;
		bool farming; public bool Farming { get => farming; set { farming = value; Fake.Log.Add(value ? "farm" : "push"); Changed?.Invoke(); } }
		public void StartRun() { Phase = RunPhase.Fighting; CoreHealth = CoreMaxHealth; Fake.Log.Add("start run"); Changed?.Invoke(); }
		public bool GoToStage(int globalStage) { if (globalStage * Balance.RoundsPerStage > BestRound) return false; GlobalRound = globalStage * Balance.RoundsPerStage; Phase = RunPhase.Idle; Fake.Log.Add("go to stage " + globalStage); Changed?.Invoke(); return true; }
		public ddouble GoldPerMinute => 2.1e7; public void Break() { Phase = RunPhase.Defeated; CoreHealth = 0; GameEvents.RaiseDefeated(); Changed?.Invoke(); }
	}

	public class Mulligan : IMulligan
	{
		public event Action Changed; int deal; static readonly string[][] Deals = { new[] { "peridot", "onyx", "moonstone" }, new[] { "carnelian", "zircon", "beryl" }, new[] { "ruby", "topaz", "iolite" } };
		public IReadOnlyList<GemDef> Choices => PendingPicks == 0 ? Array.Empty<GemDef>() : Deals[deal % 3].Select(GemLibrary.Get).ToList(); public int PendingPicks { get; set; } = 2; public int RerollsLeft { get; set; } = 1;
		public bool Reroll() { if (RerollsLeft <= 0) return false; RerollsLeft--; deal++; Fake.Log.Add("reroll"); Changed?.Invoke(); return true; }
		public GemInstance Pick(int index) { if (PendingPicks == 0) return null; string id = Choices[index].Id; PendingPicks--; deal++; Fake.Log.Add("pick " + id); Changed?.Invoke(); return Game.Inventory?.Grant(id, GrantReason.Mulligan); }
	}

	public class Forge : IForge
	{
		static readonly Dictionary<ForgeId, (string, string, string)> Names = new() { [ForgeId.Foundry] = ("Foundry", "Makes every gem better", "attack,attack_speed,crit_chance,crit_damage,range"), [ForgeId.Attunement] = ("Attunement Altar", "One element at a time", "fire,ice,nature,electric,dark"), [ForgeId.Architect] = ("Architect's Table", "Room for more", "slots,storage,rocks,mulligan_choices,cornerstone"), [ForgeId.GemCutter] = ("Gem Cutter", "Master one gem at a time", "lineage"), [ForgeId.Treasury] = ("Treasury", "More from everything", "gold,offline_rate,dust"), [ForgeId.Runeforge] = ("Runeforge", "Strike a rune, set it in a gem", "rune_capacity,rune_luck"), [ForgeId.Research] = ("Research Lab", "Good things take time", "attack_theory,core_theory,fusion_theory,gold_theory"), [ForgeId.Sanctum] = ("Core Sanctum", "Keeps the Core standing", "core_health,core_mend,thorns"), [ForgeId.Works] = ("Machine Hall", "Every loop counts", "crush_size,press_power") };
		static readonly Dictionary<string, (string, string)> Lines = new() { ["attack"] = ("Heavier Facets", "attack"), ["attack_speed"] = ("Quick Settings", "attack speed"), ["crit_chance"] = ("Keen Edges", "crit chance"), ["crit_damage"] = ("Deep Cuts", "crit damage"), ["range"] = ("Clear Sight", "range"), ["slots"] = ("Plinths", "board slots"), ["storage"] = ("Cabinets", "storage"), ["rocks"] = ("Quarry", "rocks"), ["mulligan_choices"] = ("Wider Tray", "gems to pick from"), ["cornerstone"] = ("Cornerstones", "attack beside a rock") };
		public Forge(ForgeId id) { Id = id; Name = Names[id].Item1; Tagline = Names[id].Item2; int i = 0; foreach (string n in Names[id].Item3.Split(',')) Lineup.Add(Make(n, 12 * ++i)); }
		public readonly List<ForgeNode> Lineup = new();
		protected ForgeNode Make(string id, int level)
		{
			bool count = Id == ForgeId.Architect; (string name, string what) = Lines.TryGetValue(id, out var l) ? l : (char.ToUpper(id[0]) + id[1..].Replace('_', ' '), id.Replace('_', ' ')); CurrencyKind money = Id == ForgeId.Architect ? CurrencyKind.Prism : Id is ForgeId.Foundry or ForgeId.Attunement ? CurrencyKind.Gold : CurrencyKind.Dust;
			return new ForgeNode { Id = id, Name = name, Description = $"Every gem gets more {what}.", Icon = null, Currency = money, Level = count ? 3 : level, MaxLevel = count ? 20 : id == "range" ? 60 : 0, UnlockRound = id is "cornerstone" or "thorns" or "gold_theory" ? 470 : 0, CostAt = n => money switch { CurrencyKind.Gold => 3e5 * Math.Pow(1.14, n), CurrencyKind.Dust => 900 * Math.Pow(1.05, n), _ => 6 + 3 * n }, EffectAt = n => count ? $"+{n} {what}" : $"+{n * 2}% {what}", ValueAt = n => n * 0.02 };
		}
		public event Action Changed; protected void Raise() => Changed?.Invoke();
		public ForgeId Id { get; } public string Name { get; } public string Tagline { get; } public virtual IReadOnlyList<ForgeNode> Nodes => Lineup; public bool IsUnlocked(ForgeNode node) => (Game.Run?.BestRound ?? 0) >= node.UnlockRound;
		public ddouble Cost(ForgeNode node, int levels = 1) { ddouble sum = 0; for (int i = 0; i < levels; i++) sum += node.CostAt(node.Level + i); return sum; }
		public int Affordable(ForgeNode node) { int n = 0; while (n < 100 && (node.MaxLevel == 0 || node.Level + n < node.MaxLevel) && Game.Wallet != null && Game.Wallet.CanAfford(node.Currency, Cost(node, n + 1))) n++; return n; }
		public virtual bool Buy(ForgeNode node, int levels = 1) { if (node.IsMaxed || !IsUnlocked(node) || Game.Wallet == null || !Game.Wallet.TrySpend(node.Currency, Cost(node, levels))) return false; node.Level += levels; Fake.Log.Add($"buy {Id} {node.Id} {levels}"); GameEvents.RaiseForgeBought(this, node); Raise(); return true; }
	}

	public class Cutter : Forge, IGemCutter
	{
		readonly Dictionary<string, ForgeNode> mastery = new(); readonly HashSet<string> pins = new(); public Cutter() : base(ForgeId.GemCutter) { }
		public ForgeNode MasteryOf(string id) { if (!mastery.TryGetValue(id, out ForgeNode n)) { n = Make(id, 3 + id.Length); n.Name = GemLibrary.Get(id).Name + " Mastery"; n.EffectAt = l => $"+{l * 5}% {GemLibrary.Get(id).Name} attack"; mastery[id] = n; } return n; }
		public IReadOnlyList<ForgeNode> Find(string text = null, ElementType element = ElementType.None, int tier = 0) => Game.Inventory == null ? new List<ForgeNode>() : Game.Inventory.All.Select(g => g.DefId).Distinct().Where(i => element == ElementType.None || GemLibrary.Get(i).Element == element).Select(MasteryOf).ToList();
		public bool IsPinned(string id) => pins.Contains(id); public void Pin(string id, bool on) { if (on) pins.Add(id); else pins.Remove(id); Fake.Log.Add($"pin {id} {on}"); Raise(); } public int Rank(string id) => MasteryOf(id).Level / 10; public IReadOnlyList<string> Marks(string id) => new[] { "At 10: +10% critical chance", "At 25: +12% range", "At 50: +50% attack" };
	}

	public class Runeforge : Forge, IRuneforge
	{
		public readonly List<Rune> All = new(); int made;
		public Runeforge() : base(ForgeId.Runeforge) { Rune R(string name, int rarity, params string[] lines) => new() { Name = name, Rarity = rarity, Power = 10 * rarity, Affixes = lines.Select(l => new RuneAffix { Text = l }).ToList() }; All.Add(R("Ember Rune", 3, "+18% fire damage", "+9% attack speed", "+4% crit chance")); All.Add(R("Long Rune", 2, "+0.4 tiles range", "+11% attack")); All.Add(R("Glint Rune", 2, "+22% crit damage", "+6% attack")); All.Add(R("Plain Rune", 0, "+5% attack")); }
		public IReadOnlyList<Rune> Runes => All; public int RuneCapacity => 30; public ddouble CraftCost => 450; public ddouble RerollCost(Rune rune) => 300; public ddouble MeltValue(Rune rune) => 120;
		public Rune Craft() { if (Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Dust, CraftCost)) return null; Rune r = new() { Name = "Fresh Rune", Rarity = ++made % 5, Affixes = { new RuneAffix { Text = "+7% attack" } } }; All.Add(r); Fake.Log.Add("craft"); GameEvents.RaiseRuneCrafted(r); Raise(); return r; }
		public bool Reroll(Rune rune) { if (Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Dust, 300)) return false; rune.Affixes[0].Text = "+8% attack"; Fake.Log.Add("reroll rune"); Raise(); return true; }
		public bool Melt(Rune rune) { if (rune.Locked || !All.Remove(rune)) return false; Fake.Log.Add("melt"); Raise(); return true; }
		public int SocketsOf(GemInstance gem) => gem.Def.Tier >= 3 ? 2 : 1; public GemInstance WornBy(Rune rune) => Game.Inventory?.All.FirstOrDefault(g => g.Runes.Contains(rune.Uid));
		public bool Socket(GemInstance gem, Rune rune) { if (gem.Runes.Count >= SocketsOf(gem)) return false; WornBy(rune)?.Runes.Remove(rune.Uid); gem.Runes.Add(rune.Uid); Fake.Log.Add("socket " + gem.DefId); Raise(); return true; }
		public bool Unsocket(GemInstance gem, Rune rune) { if (!gem.Runes.Remove(rune.Uid)) return false; Fake.Log.Add("unsocket " + gem.DefId); Raise(); return true; }
	}

	public class Lab : Forge, IResearchLab
	{
		public readonly List<ResearchProject> Now = new(); public Lab() : base(ForgeId.Research) { Now.Add(new ResearchProject { Node = Lineup[0], StartedUtc = Fake.Now.AddHours(-3), DoneUtc = Fake.Now.AddMinutes(134) }); }
		public int QueueSlots => 2; public IReadOnlyList<ResearchProject> Running => Now; public TimeSpan Duration(ForgeNode node) => TimeSpan.FromHours(4 + node.Level / 6); public TimeSpan TimeLeft(ResearchProject p) => p.DoneUtc - Clock.UtcNow;
		public bool Start(ForgeNode node) { if (Now.Count >= QueueSlots || Now.Any(p => p.Node == node) || Game.Wallet == null || !Game.Wallet.TrySpend(node.Currency, Cost(node))) return false; Now.Add(new ResearchProject { Node = node, StartedUtc = Clock.UtcNow, DoneUtc = Clock.UtcNow + Duration(node) }); Fake.Log.Add("research " + node.Id); Raise(); return true; }
		public override bool Buy(ForgeNode node, int levels = 1) => Start(node);
	}

	public class Quests : IQuests
	{
		static Goal G(string id, string icon, string title, string text, double progress, double target, Reward reward) => new() { Id = id, Icon = icon, Title = title, Description = text, Progress = progress, Target = target, Rewards = { reward } };
		static Reward Money(CurrencyKind kind, ddouble n) => new() { Currency = kind, Amount = n };
		public List<Goal> Day = new() { G("d1", "fuse", "Two Become One", "Fuse gems twice", 2, 2, Money(CurrencyKind.Dust, 600)), G("d2", "round", "The Long Shift", "Clear 20 rounds", 20, 20, Money(CurrencyKind.Gold, 4e7)), G("d3", "kill", "Rush Hour", "Defeat 300 enemies", 214, 300, new Reward { RandomGemTier = 2, Text = "A tier 2 gem" }) };
		public List<Goal> Week = new() { G("w1", "boss", "Regicide", "Defeat 5 captains", 5, 5, Money(CurrencyKind.Prism, 6)), G("w2", "level", "Mirror Finish", "Raise gems by 200 levels", 131, 200, Money(CurrencyKind.Prism, 4)), G("w3", "rune", "The Small Print", "Craft 10 runes", 2, 10, Money(CurrencyKind.Dust, 2000)) };
		public IReadOnlyList<Goal> Daily => Day; public IReadOnlyList<Goal> Weekly => Week; public Goal Journey { get; set; } public DateTime DailyResetUtc => Fake.Now.AddMinutes(552); public DateTime WeeklyResetUtc => Fake.Now.AddDays(3); public event Action Changed; public void Raise() => Changed?.Invoke();
		public bool Claim(Goal goal) { if (!goal.IsDone || goal.Claimed) return false; goal.Claimed = true; Fake.Log.Add("claim " + goal.Id); foreach (Reward r in goal.Rewards) if (r.Currency is CurrencyKind k) Game.Wallet?.Add(k, r.Amount); if (goal == Journey) Journey = null; GameEvents.RaiseGoalClaimed(goal); Changed?.Invoke(); return true; }
	}

	public class Achievements : IAchievements
	{
		readonly List<Goal> all = new(); public event Action Changed; public IReadOnlyList<Goal> All => all; public int Unclaimed => all.Count(g => g.IsDone && !g.Claimed);
		public Achievements() { string[] names = { "Forty Kinds", "Quarryman", "One Big Hit", "A Month of Gems", "First Light" }; for (int i = 0; i < 40; i++) all.Add(new Goal { Id = "a" + i, Icon = "trophy", Title = i < 5 ? names[i] : "Achievement " + (i + 1), Description = "Do the thing, many times over", Progress = i == 4 ? 10 : 3 + i, Target = i == 4 ? 10 : 50, Claimed = i > 34, Rewards = { new Reward { Currency = CurrencyKind.Prism, Amount = 5 } } }); }
		public bool Claim(Goal goal) { if (!goal.IsDone || goal.Claimed) return false; goal.Claimed = true; Fake.Log.Add("claim " + goal.Id); Changed?.Invoke(); return true; }
	}

	public class Daily : IDailyGem
	{
		public bool IsReady { get; set; } = true; public TimeSpan TimeLeft => TimeSpan.FromMinutes(552); public int Streak { get; set; } = 24; public event Action Changed;
		public IReadOnlyList<Reward> Calendar => new[] { new Reward { GemId = "beryl" }, new Reward { GemId = "peridot" }, new Reward { Currency = CurrencyKind.Dust, Amount = 900 }, new Reward { GemId = "onyx" }, new Reward { RandomGemTier = 2 }, new Reward { Currency = CurrencyKind.Prism, Amount = 5 }, new Reward { GemId = "jasper" } };
		public GemInstance Claim() { if (!IsReady) return null; IsReady = false; Streak++; Fake.Log.Add("daily"); GemInstance g = Game.Inventory?.Grant("beryl", GrantReason.Daily); Changed?.Invoke(); return g; }
	}
	public class Offline : IOffline { public OfflineReport Pending { get; set; } = new() { Away = TimeSpan.FromMinutes(624), Counted = TimeSpan.FromHours(8), Gold = 4.12e8, Dust = 380 }; public void Collect() { if (Pending == null) return; Fake.Log.Add("collect"); Game.Wallet?.Add(CurrencyKind.Gold, Pending.Gold); Pending = null; } }
	public class Compendium : ICompendium { public event Action Changed; int N(string id) => EnemyLibrary.All.ToList().FindIndex(e => e.Id == id); public long Kills(string id) => 21700 / (N(id) + 1); public int Level(string id) => 9 - N(id) / 4; public double DamageBonus(string id) => 0.02 * Level(id); public bool IsSeen(string id) => N(id) < 29 && N(id) % 9 != 5; public void Raise() => Changed?.Invoke(); }
	public class Places : IPlaces
	{
		public PlaceDef Here { get; set; } = PlaceTable.All[0];
		public Dictionary<string, int> Levels = new() { ["garden"] = 7, ["market"] = 2 };
		public HashSet<string> Finished = new() { "garden_rocks", "garden_level" };
		public int Level(PlaceDef place) => Levels.GetValueOrDefault(place.Id);
		public double Fallen(PlaceDef place) => Level(place) == 0 ? 0 : NextAt(place) * 0.4;
		public double NextAt(PlaceDef place) => Math.Round(250 * Math.Pow(1.4, Level(place)));
		public double Progress(PlaceDef place, PlaceGoal goal) => IsDone(place, goal) ? goal.Target : Math.Floor(goal.Target * 0.6);
		public bool IsDone(PlaceDef place, PlaceGoal goal) => Finished.Contains(goal.Id);
		public event Action Changed; public event Action<PlaceDef> Levelled; public event Action<PlaceDef, PlaceGoal, Reward> GoalDone;
		public void Raise() => Changed?.Invoke();
		public void LevelUp() { Levels[Here.Id] = Level(Here) + 1; Levelled?.Invoke(Here); Changed?.Invoke(); }
		public void Finish(PlaceGoal goal) { Finished.Add(goal.Id); GoalDone?.Invoke(Here, goal, goal.Reward()); Changed?.Invoke(); }
	}
	public class StandIn : ITeams
	{
		IEnumerable<GemInstance> Placed => Game.Inventory?.OnBoard ?? new List<GemInstance>();
		public IReadOnlyList<Team> Live => TeamTable.Find(Placed.Select(g => (g, g.Tile)));
		public IEnumerable<Team> Of(GemInstance gem) => Live.Where(t => t.Gems.Contains(gem));
		public List<Team> With(GemInstance gem, Vector2Int tile) => TeamTable.Find(Placed.Where(g => g != gem && g.Tile != tile).Select(g => (g, g.Tile)).Append((gem, tile))).Where(t => t.Gems.Contains(gem)).ToList();
		public int Best(TeamDef team) => Math.Max(team.Element == ElementType.Poison ? 1 : 0, Live.Where(t => t.Def == team).Select(t => t.Step).DefaultIfEmpty(0).Max());
		public event Action Changed; public event Action<Team, bool> Lit;
		public void Light(Team team) { Lit?.Invoke(team, true); Changed?.Invoke(); }
	}
	public class Save : ISaveSystem { public void Register(ISaveable part) { } public void SaveNow() => Fake.Log.Add("save"); public bool Load() => true; public void Wipe() => Fake.Log.Add("wipe"); public string Export() => "GEMTD1:abc"; public bool Import(string text) { bool ok = text.StartsWith("GEMTD1:"); Fake.Log.Add("import " + ok); return ok; } }
	public class Audio : IAudio { public readonly List<string> Played = new(); public void Music(string name) { } public void Sfx(string name, float volume = 1) => Played.Add(name); public float MusicVolume { get; set; } = 0.6f; public float SfxVolume { get; set; } = 0.8f; }
}
