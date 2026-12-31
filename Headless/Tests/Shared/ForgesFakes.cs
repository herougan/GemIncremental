// Stand-ins for the systems other areas own, just real enough to run the forges against.
using System; using System.Collections.Generic; using System.Linq; using System.Reflection;
using GemTD; using TowerDefence.Entity; using TowerDefence.Entity.Attack.Damage; using TowerDefence.Entity.Monster; using TowerDefence.Entity.Tower; using TowerDefence.Manager; using TowerDefence.Stats; using UnityEngine; using Util.Maths;

namespace ForgesTests
{
	class FakeWallet : IWallet
	{
		readonly Dictionary<CurrencyKind, ddouble> have = new() { [CurrencyKind.Gold] = 0, [CurrencyKind.Dust] = 0, [CurrencyKind.Prism] = 0, [CurrencyKind.Crystal] = 0, [CurrencyKind.Mile] = 0, [CurrencyKind.Spark] = 0, [CurrencyKind.Star] = 0, [CurrencyKind.Valor] = 0, [CurrencyKind.Essence] = 0, [CurrencyKind.Light] = 0 };
		public ddouble Get(CurrencyKind kind) => have[kind];
		public void Set(CurrencyKind kind, ddouble amount) => have[kind] = amount;
		public bool CanAfford(CurrencyKind kind, ddouble amount) => Big.AtLeast(have[kind], amount);
		public void Add(CurrencyKind kind, ddouble amount) { have[kind] += amount; Changed?.Invoke(kind); }
		public bool TrySpend(CurrencyKind kind, ddouble amount)
		{
			if (!CanAfford(kind, amount)) return false;
			ddouble left = have[kind] - amount;
			have[kind] = left.Mantissa < 0 ? 0 : left;
			Changed?.Invoke(kind);
			return true;
		}
		public event Action<CurrencyKind> Changed;
		public FakeWallet Fill() { foreach (var kind in have.Keys.ToList()) have[kind] = new ddouble(1, 200); return this; }
	}

	class FakeRun : IRunLoop
	{
		public int Best, Round;
		public int GlobalRound => Round; public int World => 0; public ZoneDef Zone => null; public int StageInZone => 0; public int RoundInStage => 0; public int WaveInRound => 0;
		public int BestRound => Best; public RunPhase Phase => RunPhase.Fighting; public int EnemiesLeft => 0;
		public double CoreHealth { get; set; } = 20; public double CoreMaxHealth { get; set; } = 20;
		public bool Frozen { get; set; } public int Speed { get; set; } = 1; public int MaxSpeed => 3; public bool Farming { get; set; }
		public void StartRun() { } public bool GoToStage(int stage) => true;
		public ddouble GoldPerMinute { get; set; } = 100;
		public event Action Changed { add { } remove { } }
	}

	class FakeInventory : IInventory
	{
		public readonly List<GemInstance> Gems = new(), Waiting = new(); public readonly HashSet<string> Found = new();
		public IReadOnlyList<GemInstance> All => Gems; public IEnumerable<GemInstance> OnBoard => Gems.Where(g => g.OnBoard); public IEnumerable<GemInstance> Stored => Gems.Where(g => !g.OnBoard);
		public int BoardSlots => 20; public int StorageSlots => 60; public IReadOnlyList<GemInstance> Overflow => Waiting;
		public GemInstance Grant(string id, GrantReason reason, int level = 1) { var gem = new GemInstance { DefId = id, Level = level }; Gems.Add(gem); Found.Add(id); Changed?.Invoke(); return gem; }
		public bool HasDiscovered(string id) => Found.Contains(id); public int DiscoveredCount => Found.Count;
		public ddouble ScrapValue(GemInstance gem) => 1;
		public bool Scrap(GemInstance gem) { if (!Gems.Remove(gem)) return false; Changed?.Invoke(); GameEvents.RaiseGemScrapped(gem); return true; }
		public event Action Changed;
		public void Touch() => Changed?.Invoke();
	}

	class FakeBoard : IBoard
	{
		public readonly HashSet<Vector2Int> Rocks = new(); public Vector2Int Core = new(100, 100);
		public TowerDefence.Map.Map Map => null; public Vector3 TileToWorld(Vector2Int t) => new(t.x, 0, t.y); public Vector2Int WorldToTile(Vector3 w) => new((int)w.x, (int)w.z);
		public GemInstance GemAt(Vector2Int t) => null; public string WhyNotPlace(GemInstance g, Vector2Int t) => null; public bool Place(GemInstance g, Vector2Int t) => true; public string WhyNotStore(GemInstance g) => null; public bool Store(GemInstance g) => true;
		public int RocksPlaced => Rocks.Count; public int RockLimit => 9; public bool HasRock(Vector2Int t) => Rocks.Contains(t); public string WhyNotRock(Vector2Int t) => null;
		public bool PlaceRock(Vector2Int t) { Rocks.Add(t); Changed?.Invoke(); return true; } public bool RemoveRock(Vector2Int t) { bool had = Rocks.Remove(t); Changed?.Invoke(); return had; }
		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => new[] { new[] { new Vector2Int(50, 50), Core } }; public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int t) => Routes;
		public event Action Changed;
	}

	class FakeSave : ISaveSystem
	{
		public readonly List<ISaveable> Parts = new();
		public void Register(ISaveable part) => Parts.Add(part);
		public void SaveNow() { } public bool Load() => false; public void Wipe() { } public string Export() => ""; public bool Import(string text) => false;
	}

	/// <summary>A fresh game around a fresh set of forges, with a small roster of gems and enemies whatever the real tables hold.</summary>
	class Bench
	{
		public readonly FakeWallet Wallet = new(); public readonly FakeRun Run = new(); public readonly FakeInventory Inventory = new(); public readonly FakeBoard Board = new();
		public readonly ForgeSet Set; public DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
		static readonly List<GemDef> gems = new();

		/// <summary>The star chart gives every found gem's element something, so only its own test has it shine.</summary>
		public Bench(bool rich = true, int best = 5000, bool stars = false)
		{
			Balance.StarLight = stars ? 0.03 : 0;
			World.All.Clear(); World.Doomed.Clear();
			Game.Reset();
			UseRoster();
			Clock.Source = () => Now;
			Game.Wallet = Wallet; Game.Run = Run; Game.Inventory = Inventory; Game.Board = Board;
			Run.Best = best;
			if (rich) Wallet.Fill();
			// Awake claims the static Instance only when it's free, so the last test's is taken down first.
			typeof(GameManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
			typeof(TickManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
			GameObject host = new GameObject("host");
			host.AddComponent<TickManager>();
			Set = host.AddComponent<GameManager>().Player.Forges;
		}

		static void UseRoster()
		{
			if (gems.Count == 0)
			{
				void Add(string id, string name, int tier, ElementType element, ElementType second, AttackShape shape, params string[] recipe) =>
					gems.Add(new GemDef { Id = id, Name = name, Tier = tier, Element = element, Secondary = second, Shape = shape, Recipe = recipe, Range = 3, AttacksPerSecond = 1, Source = tier == 1 ? GemSource.Basic : GemSource.Fusion });
				Add("ruby", "Ruby", 1, ElementType.Fire, ElementType.None, AttackShape.Splash);
				Add("sapphire", "Sapphire", 1, ElementType.Ice, ElementType.None, AttackShape.Bolt);
				Add("emerald", "Emerald", 1, ElementType.Nature, ElementType.None, AttackShape.Bolt);
				Add("topaz", "Topaz", 1, ElementType.Electric, ElementType.None, AttackShape.Chain);
				Add("amethyst", "Amethyst", 1, ElementType.Dark, ElementType.None, AttackShape.Beam);
				Add("carnelian", "Carnelian", 2, ElementType.Fire, ElementType.None, AttackShape.Volley, "ruby", "ruby");
				Add("tanzanite", "Tanzanite", 2, ElementType.Fire, ElementType.Ice, AttackShape.Nova, "ruby", "sapphire");
				Add("opal", "Opal", 3, ElementType.Light, ElementType.None, AttackShape.Support, "tanzanite", "emerald");
				gems[^1].Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.2, Radius = 2.3 });
				for (int tier = 4; tier <= 7; tier++) Add($"high{tier}", $"High {tier}", tier, ElementType.Dark, ElementType.Metal, AttackShape.Bolt, tier == 4 ? "opal" : $"high{tier - 1}");
			}
			foreach (string field in new[] { "all", "byId" })
				typeof(GemLibrary).GetField(field, BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, field == "all" ? gems : gems.ToDictionary(g => g.Id));
		}

		public GemInstance Gem(string id, int x = -1, int y = -1, int level = 1)
		{
			GemInstance gem = Inventory.Grant(id, GrantReason.Other, level);
			if (x >= 0) { gem.OnBoard = true; gem.X = x; gem.Y = y; Inventory.Touch(); }
			return gem;
		}

		/// <summary>A live Tower for the gem, as the factory would make it.</summary>
		public Tower Field(GemInstance gem)
		{
			TowerPlan plan = ScriptableObject.CreateInstance<TowerPlan>();
			plan.Name = gem.DefId;
			foreach (var (type, value) in new[] { (StatType.Attack, 100.0), (StatType.AttackSpeed, 1.0), (StatType.Range, 3.0), (StatType.CritChance, 0.05), (StatType.CritDamage, 1.5) }) plan.StatEntries.Add(new StatEntry { Type = type, Value = value });
			Tower tower = new Tower(plan) { Gem = gem };
			tower.Spawn();
			EntityManager.ApplyEnhancements(tower);
			return tower;
		}

		public Monster Enemy(EnemyDef def, double health = 1000)
		{
			MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
			plan.Name = def.Name; plan.StartingHealth = health; plan.IsBoss = def.Role == EnemyRole.Boss;
			Monster monster = EntityManager.SpawnMonster(plan);
			EntityManager.ApplyEnhancements(monster);
			// Its link to its table row, as the factory would make it.
			def.Zone ??= "forest"; def.Body ??= "blob";
			MonsterController body = new GameObject(def.Name).AddComponent<MonsterController>();
			body.Init(monster);
			monster.Rules = new EnemyUnit(def, monster, body, 0, 1, null, Array.Empty<string>());
			return monster;
		}

		/// <summary>What the whole damage tree makes of 100 damage from this Tower.</summary>
		public double Hit(Tower tower, Monster target, ElementType element = ElementType.None)
		{
			Damage damage = new Damage(StatType.Health, 100, tower);
			damage.SetTarget(target); damage.SetElement(element);
			return (double)DamageCalculator.Calculate(damage) / 100;
		}

		/// <summary>Buys, checking the shop agrees that it can be bought.</summary>
		public bool Buy(IForge forge, string id, int levels = 1) { ForgeNode node = ((Player.Forge)forge).Node(id); return forge.Affordable(node) >= levels && forge.Buy(node, levels); }
		public static void Tick() => World.Frame();
	}

	static class Check
	{
		public static int Bad;
		public static void T(string name, bool ok, string detail = null) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || detail == null ? "" : ": " + detail)}"); if (!ok) Bad++; }
		public static bool Near(double a, double b, double tolerance = 1e-6) => Math.Abs(a - b) <= tolerance * Math.Max(1, Math.Abs(b));
		public static void Near(string name, double got, double want, double tolerance = 1e-6) => T(name, Near(got, want, tolerance), $"got {got}, wanted {want}");
	}
}
