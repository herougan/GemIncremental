using System;
using System.Collections.Generic;
using System.Reflection;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stages;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

/// <summary>A bare field for the Enemies tests: the real managers, one route, and guns that follow the targeting rules without needing the gems.</summary>
static class EnemiesRig
{
	public static int Bad;
	public static void T(string name, bool ok, string detail = "")
	{
		if (!ok) Bad++;
		Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || detail == "" ? "" : "  (" + detail + ")")}");
	}

	public static EntityWaveManager Waves;
	static TickManager ticker;
	static MethodInfo fixedUpdate;
	public static readonly List<Gun> Guns = new();
	public static int Killed, Leaked;
	public static readonly Dictionary<string, int> Signals = new();
	/// <summary>What Unity does once per rendered frame rather than once per step: destroying things and Update. More steps per frame is a slower phone or a higher speed.</summary>
	public static int StepsPerFrame = 1;
	static int sinceFrame;
	public static float Now;

	public static readonly List<Node> Straight = Route((0, 0), (30, 0));
	public static readonly List<Node> Bent = Route((0, 0), (10, 0), (10, 6), (2, 6), (2, 12), (14, 12));

	public static List<Node> Route(params (int x, int y)[] corners)
	{
		List<Node> nodes = new();
		(int x, int y) at = corners[0];
		void Add() => nodes.Add(new Node(new Vector2Int(at.x, at.y), new Vector3(at.x, 0, at.y)));
		Add();
		foreach (var corner in corners)
		{
			while (at != corner)
			{
				at = (at.x + Math.Sign(corner.x - at.x), at.y + Math.Sign(corner.y - at.y));
				Add();
			}
		}
		return nodes;
	}

	public static void Boot(List<Node> route = null)
	{
		Clear();
		if (ticker == null)
		{
			GameObject root = new GameObject("Managers");
			ticker = root.AddComponent<TickManager>();
			root.AddComponent<EntityManager>();
			Waves = root.AddComponent<EntityWaveManager>();
			fixedUpdate = typeof(TickManager).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
		}
		Waves.SetRoutes(new List<List<Node>> { route ?? Straight });
		GameEvents.EnemyKilled += (d, at) => Killed++;
		GameEvents.EnemyLeaked += (d, at) => Leaked++;
		GameEvents.EnemySignal += (d, what, at, s) => Signals[what] = Signals.GetValueOrDefault(what) + 1;
	}

	/// <summary>Everything off the field, as the run loop does between runs.</summary>
	public static void Clear()
	{
		if (Waves != null) Waves.ClearWave();
		foreach (IEntity entity in EntityManager.GetAllEntities()) EntityManager.Despawn(entity);
		Guns.Clear();
		Game.Reset();
		World.Frame();
		Killed = Leaked = 0;
		Signals.Clear();
		Now = 0;
	}

	static readonly object[] none = new object[0];

	public static void Step(int steps = 1)
	{
		for (int i = 0; i < steps; i++)
		{
			fixedUpdate.Invoke(ticker, none);
			Now += Time.fixedDeltaTime;
			for (int g = 0; g < Guns.Count; g++) Guns[g].Tick(Time.fixedDeltaTime);
			if (++sinceFrame < StepsPerFrame) continue;
			sinceFrame = 0;
			foreach (UnityEngine.Object doomed in World.Doomed.ToArray()) World.Kill(doomed);
			World.Doomed.Clear();
		}
	}

	public static void Seconds(double seconds) => Step((int)Math.Round(seconds / Time.fixedDeltaTime));

	/// <summary>Steps until `done`, or gives up. True if it happened.</summary>
	public static bool Until(Func<bool> done, double seconds)
	{
		for (int i = (int)(seconds / Time.fixedDeltaTime); i > 0; i--)
		{
			if (done()) return true;
			Step();
		}
		return done();
	}

	public static EnemyUnit Spawn(string id, int round = 0, int seed = 7, float ahead = 0f, List<Node> route = null, params string[] affixes)
	{
		WaveSpawn group = new WaveSpawn { Enemy = EnemyLibrary.Get(id), Affixes = new List<string>(affixes) };
		EnemyUnit unit = EnemyFactory.Spawn(group, round, route ?? Straight, seed);
		if (ahead > 0f) unit.Body.Leap(ahead);
		return unit;
	}

	#region Hitting things

	public static Damage Hit(EnemyUnit unit, double shareOfMax, ElementType element = ElementType.None, Tower from = null, params Tag[] tags)
	{
		Damage damage = new Damage(StatType.Health, unit.MaxHealth * shareOfMax, from);
		damage.SetTarget(unit.Monster);
		damage.SetElement(element);
		foreach (Tag tag in tags) damage.AddTag(tag);
		unit.Monster.ApplyDamage(damage);
		return damage;
	}

	/// <summary>Straight off its health, past armour and tricks.</summary>
	public static void SetHealth(EnemyUnit unit, double share) => unit.Monster.StatBlock.Health.Current = unit.MaxHealth * share;

	public static Tower Tower(float x, float z, double range = 3, double attackSpeed = 1)
	{
		TowerPlan plan = ScriptableObject.CreateInstance<TowerPlan>();
		plan.Name = "Test gem";
		Tower tower = new Tower(plan);
		foreach (var (stat, value) in new[] { (StatType.Range, range), (StatType.AttackSpeed, attackSpeed) })
		{
			tower.StatBlock.SetBase(stat, value);
			tower.StatBlock.SetStat(stat, value);
		}
		tower.Spawn();
		GameObject root = new GameObject("Test gem");
		root.transform.position = new Vector3(x, 0, z);
		root.AddComponent<EntityController>().Initiate(tower);
		return tower;
	}

	/// <summary>A gem that shoots: instant hits, and the same choice of target a real one makes.</summary>
	public sealed class Gun
	{
		public Tower Tower;
		public ddouble Damage;
		public ElementType Element;
		public bool Magic;
		public int Shots;
		float cooldown;

		public void Tick(float dt)
		{
			if (Tower.HasLeftField || Tower.Disabled) return;
			if ((cooldown -= dt) > 0f) return;
			EnemyUnit target = Target();
			if (target == null) { cooldown = 0f; return; }
			cooldown = (float)(1 / (double)Tower.GetStat(StatType.AttackSpeed));
			Shots++;
			Damage damage = new Damage(StatType.Health, Damage, Tower);
			damage.SetTarget(target.Monster);
			damage.SetElement(Element);
			if (Magic) damage.AddTag(Tag.Magic);
			target.Monster.ApplyDamage(damage);
		}

		public EnemyUnit Target()
		{
			float range = (float)(double)Tower.GetStat(StatType.Range);
			Vector3 at = EntityManager.GetTransform(Tower).position;
			EnemyUnit best = null;
			foreach (EnemyUnit unit in EnemyField.Units)
			{
				if (unit.HasLeft || !unit.Monster.Targetable || EnemyUnit.FlatDistance(unit.Position, at) > range) continue;
				if (best == null || Before(unit, best)) best = unit;
			}
			return best;
		}

		static bool Before(EnemyUnit a, EnemyUnit b) =>
			a.Monster.TargetedLast != b.Monster.TargetedLast ? b.Monster.TargetedLast : a.Body.RemainingDistance < b.Body.RemainingDistance;
	}

	public static Gun AddGun(float x, float z, ddouble damage, double range = 3, double attackSpeed = 2, ElementType element = ElementType.None, bool magic = false)
	{
		Gun gun = new Gun { Tower = Tower(x, z, range, attackSpeed), Damage = damage, Element = element, Magic = magic };
		Guns.Add(gun);
		return gun;
	}

	#endregion Hitting things

	public static int Objects(string named = null)
	{
		int count = 0;
		foreach (GameObject o in World.All) if (named == null || o.name == named) count++;
		return count;
	}
}
