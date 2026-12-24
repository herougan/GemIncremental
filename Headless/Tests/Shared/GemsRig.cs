using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

/// <summary>A bare field to try gems on: the real engine and the real tick, with plain walkers of the test's own making.</summary>
static class GemsRig
{
	static readonly MethodInfo tick = typeof(TickManager).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
	static TickManager clock;

	public static readonly Dictionary<IEntity, double> Dealt = new();
	public static double Seconds { get; private set; }
	static readonly List<GemInstance> placed = new();
	static readonly List<Monster> walkers = new();

	static GemsRig()
	{
		ShotArt.Enabled = false;
		clock = new GameObject("clock").AddComponent<TickManager>();
		void Count(TowerDefence.Context.TriggerContext context)
		{
			IEntity by = context.Damage?.Attacker;
			if (by != null) Dealt[by] = Dealt.GetValueOrDefault(by) + (double)context.Damage.FinalValue;
		}
		Util.Events.EntityEventBus.Subscribe(TriggerType.OnHit, Count);
		Util.Events.EntityEventBus.Subscribe(TriggerType.OnDOT, Count);
	}

	/// <summary>An empty field, and the dice back where they were.</summary>
	public static void Clear(int seed = 1)
	{
		foreach (GemInstance gem in placed) GemFactory.Remove(gem);
		foreach (Monster walker in walkers) EntityManager.Despawn(walker);
		placed.Clear();
		walkers.Clear();
		Step(20); // Lets anything still in the air come down.
		Dealt.Clear();
		Seconds = 0;
		UnityEngine.Random.R = new System.Random(seed);
	}

	/// <summary>How many steps run before Unity gets round to destroying things: 1 on a good day, 3 at triple speed.</summary>
	public static int StepsPerFrame = 1;

	public static void Step(int steps = 1)
	{
		for (int i = 0; i < steps; i++)
		{
			tick.Invoke(clock, null);
			Seconds += Time.fixedDeltaTime;
			if (i % StepsPerFrame != StepsPerFrame - 1 && i != steps - 1) continue;
			foreach (UnityEngine.Object gone in World.Doomed.ToList()) World.Kill(gone);
			World.Doomed.Clear();
		}
	}

	public static void Run(double seconds) => Step((int)Math.Round(seconds / Time.fixedDeltaTime));

	public static GemInstance Gem(string id, float x, float z, int level = 1)
	{
		GemInstance gem = new GemInstance { DefId = id, Level = level, OnBoard = true };
		GemFactory.Create(gem, new Vector3(x, 0, z));
		placed.Add(gem);
		return gem;
	}

	public static double DealtBy(GemInstance gem) => GemFactory.TowerOf(gem) is { } tower ? Dealt.GetValueOrDefault(tower) : 0;

	public static Monster Walker(Vector3 from, Vector3 to, double health = 1e18, double speed = 1.2, double armour = 0, double magicResist = 0, bool boss = false, params (StatusType, double)[] resists)
	{
		MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
		plan.Name = "Walker";
		plan.IsBoss = boss;
		plan.StartingHealth = health;
		void Stat(StatType type, double value) => plan.StatEntries.Add(new StatEntry { Type = type, Value = value });
		Stat(StatType.Speed, speed);
		Stat(StatType.Attack, 1);
		Stat(StatType.Reward, 10);
		if (armour > 0) Stat(StatType.Defence, armour);
		if (magicResist > 0) Stat(StatType.MagicResist, magicResist);
		foreach (var (status, resist) in resists) plan.StatusEntries.Add(new StatusEntry { Type = status, Resist = resist });

		Monster monster = EntityManager.SpawnMonster(plan);
		MonsterController controller = new GameObject("walker").AddComponent<MonsterController>();
		controller.Init(monster);
		// A node a tile, like a real route: being pushed back goes from node to node.
		int tiles = Math.Max(1, (int)Math.Round((to - from).magnitude));
		controller.SetPath(Enumerable.Range(0, tiles + 1).Select(i => new Node(new Vector2Int(i, 0), from + (to - from) * (i / (float)tiles))).ToList());
		walkers.Add(monster);
		return monster;
	}

	/// <summary>Stands still, `ahead` tiles from the end of its road.</summary>
	public static Monster Dummy(float x, float z, double health = 1e18, double armour = 0, double magicResist = 0, bool boss = false, float ahead = 10) =>
		Walker(new Vector3(x, 0, z), new Vector3(x + ahead, 0, z), health, 0, armour, magicResist, boss);

	public static Vector3 Where(IEntity entity) => EntityManager.GetTransform(entity).position;

	static readonly FieldInfo byId = typeof(GemLibrary).GetField("byId", BindingFlags.Static | BindingFlags.NonPublic);

	public static Tower Tower(GemInstance gem) => GemFactory.TowerOf(gem);

	/// <summary>Puts a gem of the test's own design on the field.</summary>
	public static GemInstance Gem(GemDef def, float x, float z, int level = 1) => Gem(Known(def).Id, x, z, level);

	/// <summary>Makes a gem of the test's own known to the library, without it showing up in GemLibrary.All.</summary>
	public static GemDef Known(GemDef def)
	{
		_ = GemLibrary.All;
		((Dictionary<string, GemDef>)byId.GetValue(null))[def.Id] = def;
		return def;
	}

	/// <summary>The yardstick: no element, nothing special, average in everything.</summary>
	public static GemDef Plain(int tier) => Known(new GemDef { Id = $"plain{tier}", Name = "Plain", Tier = tier, Shape = AttackShape.Bolt, Range = 3 });
}
