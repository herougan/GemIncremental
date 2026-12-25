using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Manager;
using TowerDefence.Stages;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

/// <summary>Stand-ins for the systems the board leans on, so its tests don't depend on real gem or enemy numbers.</summary>
static class BoardFakes
{
	public static int Bad;
	public static void T(string name, bool ok, string detail = null)
	{
		Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(detail == null ? "" : $" ({detail})")}");
		if (!ok) Bad++;
	}

	public class Inventory : IInventory
	{
		public readonly List<GemInstance> Gems = new(), Waiting = new();
		public int Storage = 12;
		public IReadOnlyList<GemInstance> All => Gems;
		public IEnumerable<GemInstance> OnBoard => Gems.Where(g => g.OnBoard);
		public IEnumerable<GemInstance> Stored => Gems.Where(g => !g.OnBoard);
		public int BoardSlots => Balance.StartingBoardSlots + (int)Game.NodeValue(ForgeId.Architect, "slots");
		public int StorageSlots => Storage;
		public GemInstance Grant(string defId, GrantReason reason, int level = 1)
		{
			GemInstance gem = new GemInstance { DefId = defId, Level = level };
			Gems.Add(gem);
			Changed?.Invoke();
			return gem;
		}
		public void Lose(GemInstance gem) { Gems.Remove(gem); Changed?.Invoke(); }
		public void Touch() => Changed?.Invoke();
		public IReadOnlyList<GemInstance> Overflow => Waiting;
		public bool HasDiscovered(string defId) => Gems.Any(g => g.DefId == defId);
		public int DiscoveredCount => Gems.Select(g => g.DefId).Distinct().Count();
		public ddouble ScrapValue(GemInstance gem) => 1;
		public bool Scrap(GemInstance gem) { Lose(gem); return true; }
		public event Action Changed;
	}

	public class Forge : IForge
	{
		public Forge(ForgeId id, params (string id, double value)[] nodes)
		{
			Id = id;
			foreach (var (nodeId, value) in nodes) list.Add(new ForgeNode { Id = nodeId, ValueAt = _ => value });
		}
		readonly List<ForgeNode> list = new();
		public ForgeId Id { get; }
		public string Name => Id.ToString();
		public string Tagline => "";
		public IReadOnlyList<ForgeNode> Nodes => list;
		public bool IsUnlocked(ForgeNode node) => true;
		public ddouble Cost(ForgeNode node, int levels = 1) => 1;
		public int Affordable(ForgeNode node) => 0;
		public bool Buy(ForgeNode node, int levels = 1) => false;
		public event Action Changed { add { } remove { } }
	}

	/// <summary>Puts these rows in place of the real gem or enemy table.</summary>
	static void Install(Type library, Array rows, Func<object, string> id)
	{
		const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;
		FieldInfo all = library.GetField("all", Hidden), byId = library.GetField("byId", Hidden);
		var list = (System.Collections.IList)Activator.CreateInstance(all.FieldType);
		var map = (System.Collections.IDictionary)Activator.CreateInstance(byId.FieldType);
		foreach (object row in rows) { list.Add(row); map.Add(id(row), row); }
		all.SetValue(null, list);
		byId.SetValue(null, map);
	}

	/// <summary>Back to the game's own rows, whatever there are.</summary>
	public static void RealTables()
	{
		foreach (Type library in new[] { typeof(GemLibrary), typeof(EnemyLibrary) })
		{
			foreach (string field in new[] { "all", "byId" }) library.GetField(field, BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
		}
	}

	public static void InstallGems(params GemDef[] gems) => Install(typeof(GemLibrary), gems, g => ((GemDef)g).Id);
	public static void InstallEnemies(params EnemyDef[] enemies) => Install(typeof(EnemyLibrary), enemies, e => ((EnemyDef)e).Id);

	public static GemDef Gem(string id, int tier = 1, double range = 3, params string[] recipe) => new GemDef
	{
		Id = id, Name = id, Tier = tier, Range = range, Recipe = recipe,
		Source = recipe.Length == 0 ? GemSource.Basic : GemSource.Fusion,
	};

	public static readonly EnemyDef Walker = new EnemyDef { Body = "blob", Id = "walker", Name = "Walker", Speed = 1.2 };
	public static readonly EnemyDef Runner = new EnemyDef { Body = "blob", Id = "runner", Name = "Runner", Speed = 2.4, Health = 0.6 };
	public static readonly EnemyDef Brute = new EnemyDef { Body = "blob", Id = "brute", Name = "Brute", Speed = 0.8, Health = 8, Attack = 4, Gold = 6, Role = EnemyRole.Elite };
	public static readonly EnemyDef Bird = new EnemyDef { Body = "blob", Id = "bird", Name = "Bird", Speed = 1.5, Flying = true };

	public static Inventory Bag;
	public static Board TheBoard;
	public static RunLoop Run;

	/// <summary>A fresh game with every manager in place, a few basic gems in storage and nothing left over from the last one.</summary>
	public static void NewGame(params string[] gems)
	{
		Run?.Detach();
		TheBoard?.Detach();
		foreach (GameObject old in World.All.ToList()) World.Kill(old);
		World.Doomed.Clear();
		foreach (IEntity entity in EntityManager.GetAllEntities()) EntityManager.UnregisterTransform(entity);
		// Emptied for good, not one by one: a Dictionary fills the holes it's left with first, so what was on the
		// field last game would decide the order of this one's Towers, and with it who shoots first on a tie.
		((System.Collections.IDictionary)typeof(EntityManager).GetField("entityTransforms", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Clear();
		foreach (Type singleton in new[] { typeof(TickManager), typeof(EntityWaveManager), typeof(GameManager), typeof(EntityManager) })
		{
			singleton.GetProperty("Instance")?.GetSetMethod(true)?.Invoke(null, new object[] { null });
			singleton.GetField("Instance")?.SetValue(null, null);
		}
		Game.Reset();
		UnityEngine.Random.R = new System.Random(1);
		Debug.W.Clear();

		InstallGems(
			Gem("ruby"), Gem("sapphire"), Gem("emerald"), Gem("topaz"), Gem("amethyst"),
			Gem("opal", 2, 3, "ruby", "sapphire", "emerald"), Gem("garnet", 2, 3, "ruby", "topaz", "amethyst"),
			Gem("star", 3, 3.5, "opal", "garnet"));
		InstallEnemies(Walker, Runner, Brute, Bird);

		GameObject managers = new GameObject("Managers");
		managers.AddComponent<EntityManager>();
		managers.AddComponent<TickManager>();
		managers.AddComponent<GameManager>();

		Game.Inventory = Bag = new Inventory();
		foreach (string gem in gems) Bag.Grant(gem, GrantReason.Starter);
		Game.Board = TheBoard = new Board();
		Game.Run = Run = new RunLoop(TheBoard) { Compose = Waves };
		TheBoard.Attach();
		Run.Attach();
		managers.AddComponent<EntityWaveManager>();
	}

	/// <summary>Plain waves: a growing crowd, runners from the third round, a brute to finish each round.</summary>
	public static List<WaveSpawn> Waves(int globalRound, int wave)
	{
		List<WaveSpawn> groups = new() { new WaveSpawn { Enemy = Walker, Count = 5 + globalRound % 10 / 3, Period = 1f, Offset = 0.5f } };
		if (globalRound >= 2 && wave % 2 == 1) groups.Add(new WaveSpawn { Enemy = Runner, Count = 3, Period = 0.7f, Offset = 3f });
		if (wave == Balance.WavesPerRound - 1) groups.Add(new WaveSpawn { Enemy = Brute, Count = 1, Offset = 2f });
		return groups;
	}

	public static void Frames(int count) { for (int i = 0; i < count; i++) World.Frame(); }

	public static IEnumerable<MonsterController> Enemies() => EntityManager.GetAllEntities()
		.Where(e => e is Monster && !e.HasLeftField)
		.Select(e => EntityManager.GetTransform(e)?.GetComponent<MonsterController>())
		.Where(c => c != null);

	public static Vector2Int[] Tiles(TowerDefence.Map.TileType type) => TheBoard.Map.GetTilesOfType(type).Select(t => t.Position).ToArray();
}
