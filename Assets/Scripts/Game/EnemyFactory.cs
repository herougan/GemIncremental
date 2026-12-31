using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Map;
using TowerDefence.Stages;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Turns an EnemyDef into a live Monster scaled to a round. Anything that grows with the round (Health,
	/// Attack, Reward) stays a ddouble from Balance to the StatBlock; only the numbers that don't (speed,
	/// armour) ever are a double.
	/// </summary>
	public static class EnemyFactory
	{
		#region Lookups

		public static EnemyUnit UnitOf(IEntity entity) => (entity as Monster)?.Rules as EnemyUnit;

		/// <summary>The table row a live Monster came from, or null for one spawned some other way.</summary>
		public static EnemyDef DefOf(IEntity entity) => UnitOf(entity)?.Def;

		/// <summary>Nothing to forget any more: what used to be a lookup hangs off the Monster itself. Kept so callers don't have to care.</summary>
		public static void Forget(IEntity entity) { }

		#endregion Lookups

		#region Spawning

		public static Monster Spawn(EnemyDef def, int globalRound, List<Node> route) => Spawn(new WaveSpawn { Enemy = def }, globalRound, route, globalRound).Monster;

		static readonly string[] noAffixes = Array.Empty<string>();

		/// <summary>One enemy of a wave's group. `seed` is its place in the wave: it spreads the group's timers out, the same way every time. `track` hears of it before it gets to do anything, since some arrive with company.</summary>
		public static EnemyUnit Spawn(WaveSpawn group, int globalRound, List<Node> route, int seed, Action<Monster> track = null)
		{
			EnemyDef def = group.Enemy;
			Scaling scale = new Scaling
			{
				Health = Balance.HealthScale(globalRound) * (Balance.BaseHealth * def.Health * group.HealthFactor),
				Attack = Balance.AttackScale(globalRound) * (Balance.BaseAttack * def.Attack * group.AttackFactor),
				Reward = Balance.GoldScale(globalRound) * (Balance.BaseGold * def.Gold * group.GoldFactor),
				Size = 1f,
			};
			return Build(def, scale, globalRound, seed, null, group.Affixes, true, body =>
			{
				body.SetPath(route);
				if (def.Flying)
				{
					if (Underfoot.SkyFrom(route[0].GridPosition) is List<Node> road) body.FlyAlong(road);
					else body.FlyStraight();
				}
				track?.Invoke(body.monster);
			});
		}

		/// <summary>
		/// One enemy out of another: split off, dropped, called up. It stands where its parent stands and
		/// walks on from there after `delay`. Its Health is a share of the parent's maximum, so whatever made
		/// the parent strong carries over; it brings no gold; and it counts as part of the parent's wave.
		/// </summary>
		public static EnemyUnit SpawnFrom(EnemyUnit parent, EnemyDef def, double health, float size, float delay = 0f, bool withTricks = false)
		{
			health = Math.Max(health, Balance.SmallestSpawn);
			Scaling scale = new Scaling
			{
				Health = parent.MaxHealth * health,
				Attack = parent.Monster.GetStat(StatType.Attack) * Math.Min(1, health * 1.5),
				Reward = 0,
				Size = size,
			};
			int seed = parent.Seed * 31 + ++parent.Offspring;
			return Build(def, scale, parent.Round, seed, parent, noAffixes, withTricks, body =>
			{
				body.transform.position = parent.Position;
				body.ContinuePathOf(parent.Body, delay);
				if (parent.Body.Airborne) body.KeepFlying();
				else if (def.Flying) body.FlyStraight();
				if (EntityWaveManager.Instance != null) EntityWaveManager.Instance.TrackSpawnOf(parent.Monster, body.monster);
			});
		}
		struct Scaling
		{
			public ddouble Health, Attack, Reward;
			public float Size;
		}

		static EnemyUnit Build(EnemyDef def, Scaling scale, int round, int seed, EnemyUnit parent, IReadOnlyList<string> affixes, bool withTricks, Action<MonsterController> place)
		{
			Monster monster = new Monster(PlanOf(def));
			double speed = def.Speed, armour = def.Armour, magicResist = def.MagicResist, dodge = def.Dodge, shield = def.Shield, regen = def.Regen;
			for (int i = 0; i < affixes.Count; i++)
			{
				EnemyAffix affix = EnemyAffixes.Get(affixes[i]);
				scale.Health *= affix.Health;
				scale.Attack *= affix.Attack;
				scale.Size *= affix.Size;
				speed *= affix.Speed;
				armour += affix.Armour;
				magicResist += affix.MagicResist;
				dodge = Math.Min(0.75, dodge + affix.Dodge);
				shield += affix.Shield;
				regen += affix.Regen;
			}

			// Before Spawn, so the first thing anyone hears about this Monster is already the finished one.
			SetStat(monster, StatType.Health, scale.Health);
			monster.StatBlock.Health.Current = scale.Health;
			SetStat(monster, StatType.Attack, scale.Attack);
			SetStat(monster, StatType.Reward, scale.Reward);
			SetStat(monster, StatType.Speed, speed);
			SetStat(monster, StatType.Defence, armour);
			SetStat(monster, StatType.MagicResist, magicResist);
			ResistControl(monster, def, parent == null);
			if (def.Flying) monster.AddTag(Tag.Flying);
			foreach (Tag tag in def.Tags) monster.AddTag(tag);
			monster.Spawn();

			GameObject root = new GameObject(def.Name);
			MonsterController body = root.AddComponent<MonsterController>();
			EnemyUnit unit = new EnemyUnit(def, monster, body, round, seed, parent, affixes);
			EnemyField.Add(unit);
			body.Init(monster);
			place(body);

			// The model hangs under a pivot, and the pivot is what gets animated: an imported model can come
			// with a rotation and scale of its own, and those have to survive.
			GameObject pivot = new GameObject("Body");
			pivot.transform.SetParent(root.transform, false);
			ModelLibrary.Enemy(def.Id, pivot.transform);
			unit.Look = root.AddComponent<EnemyBody>();
			unit.Look.Init(unit, pivot.transform, scale.Size);

			unit.SetDodge(dodge);
			if (regen > 0) unit.SetRegen(regen);
			if (shield > 0) unit.GiveShield(scale.Health * shield);
			if (withTricks) foreach (string trick in def.Behaviours) unit.Add(EnemyBehaviours.Create(unit, trick));
			for (int i = 0; i < affixes.Count; i++)
			{
				EnemyAffix affix = EnemyAffixes.Get(affixes[i]);
				foreach (string trick in affix.Behaviours) unit.Add(EnemyBehaviours.Create(unit, trick));
				unit.Look.Tint(affix.Tint, 0.45f);
			}
			unit.Begin();
			return unit;
		}

		// One Plan per enemy type, not per enemy: a ScriptableObject made at runtime is never collected, and
		// a year of play is millions of them. Nothing that differs between two enemies may go in here.
		static readonly Dictionary<EnemyDef, MonsterPlan> plans = new();

		static MonsterPlan PlanOf(EnemyDef def)
		{
			if (plans.TryGetValue(def, out MonsterPlan plan) && plan != null) return plan;
			plan = ScriptableObject.CreateInstance<MonsterPlan>();
			plan.Name = def.Name;
			plan.IsBoss = def.Role == EnemyRole.Boss;
			return plans[def] = plan;
		}

		static readonly StatusType[] control = { StatusType.Slow, StatusType.Freeze, StatusType.Stun, StatusType.Paralyse, StatusType.Knockback };

		static void ResistControl(Monster monster, EnemyDef def, bool fullSize)
		{
			double byRole = !fullSize ? 0 : def.Role == EnemyRole.Boss ? Balance.BossResist : def.Role == EnemyRole.Elite ? Balance.EliteResist : 0;
			if (byRole > 0) foreach (StatusType type in control) monster.SetStatusResist(type, byRole);
			foreach (KeyValuePair<StatusType, double> own in def.StatusResist) monster.SetStatusResist(own.Key, own.Value);
		}

		#endregion Spawning

		#region Stats

		/// <summary>Base and Value together, so StatMods from Towers have the right number to work from.</summary>
		public static void SetStat(Monster monster, StatType type, ddouble value)
		{
			monster.StatBlock.SetBase(type, value);
			monster.StatBlock.SetStat(type, value);
		}

		public static void AddTo(Monster monster, StatType type, ddouble amount) => SetStat(monster, type, monster.StatBlock.GetBase(type) + amount);

		#endregion Stats
	}

	/// <summary>One group inside a wave.</summary>
	public class WaveSpawn
	{
		public EnemyDef Enemy;
		public int Count = 1;
		/// <summary>Seconds between spawns, and before the first.</summary>
		public float Period = 1f, Offset;
		/// <summary>Extra modifiers on this group, by key: armoured, swift, ... See EnemyAffixes.</summary>
		public List<string> Affixes = new();
		/// <summary>On top of the round's scaling and the enemy's own numbers. WaveComposer uses them to make every round of the same kind add up to the same amount.</summary>
		public double HealthFactor = 1, GoldFactor = 1, AttackFactor = 1;
	}
}
