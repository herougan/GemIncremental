using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Every table enemy in play, and the questions enemies ask about each other and about nearby gems.
	/// Nothing here allocates per tick: enemies are walked in place, and one that leaves mid-walk is only
	/// marked and swept up at the start of the next step.
	/// </summary>
	public static class EnemyField
	{
		static readonly List<EnemyUnit> units = new();
		static bool sweep;

		static EnemyField() => TickManager.OnTick += Step;

		/// <summary>For health bars and the like. May hold a unit that left during this step: check HasLeft.</summary>
		public static IReadOnlyList<EnemyUnit> Units => units;

		public static int Count
		{
			get
			{
				int count = 0;
				for (int i = 0; i < units.Count; i++) if (!units[i].HasLeft) count++;
				return count;
			}
		}

		/// <summary>The zone boss on the field, or null: for the boss bar.</summary>
		public static EnemyUnit Boss
		{
			get
			{
				for (int i = 0; i < units.Count; i++) if (units[i].IsBoss && !units[i].HasLeft) return units[i];
				return null;
			}
		}

		public static void Add(EnemyUnit unit) => units.Add(unit);
		public static void Remove(EnemyUnit unit) => sweep = true;

		// First on the tick, before any enemy moves: this class is up before the first Monster is.
		static void Step(float dt)
		{
			Sweep();
			towersFresh = false;
			TowerHexes.Tick(dt);
			for (int i = grounds.Count - 1; i >= 0; i--)
			{
				if (!grounds[i].Tick(dt)) grounds.RemoveAt(i);
			}
			EnemyFx.Tick(dt);
		}

		static void Sweep()
		{
			if (!sweep) return;
			sweep = false;
			units.RemoveAll(hasLeft);
		}
		static readonly Predicate<EnemyUnit> hasLeft = unit => unit.HasLeft;

		/// <summary>Forgets everything, for a fresh boot or a test. Doesn't touch GameObjects.</summary>
		public static void Reset()
		{
			units.Clear();
			grounds.Clear();
			towers.Clear();
			towersFresh = false;
			TowerHexes.Reset();
			EnemyFx.Reset();
		}

		#region Enemies near a point

		/// <summary>foreach over every enemy within `radius` tiles, except `except`. Safe to nest, and to kill or spawn enemies inside.</summary>
		public static NearQuery Near(Vector3 at, float radius, EnemyUnit except = null) => new NearQuery(at, radius, except);

		public readonly struct NearQuery
		{
			readonly Vector3 at;
			readonly float radius;
			readonly EnemyUnit except;
			public NearQuery(Vector3 at, float radius, EnemyUnit except) { this.at = at; this.radius = radius; this.except = except; }
			public Enumerator GetEnumerator() => new Enumerator(at, radius, except);
		}

		public struct Enumerator
		{
			readonly Vector3 at;
			readonly float radius;
			readonly EnemyUnit except;
			readonly int end;
			int index;

			public Enumerator(Vector3 at, float radius, EnemyUnit except)
			{
				this.at = at;
				this.radius = radius;
				this.except = except;
				end = units.Count; // whoever is spawned during the walk isn't part of it
				index = -1;
			}

			public EnemyUnit Current => units[index];

			public bool MoveNext()
			{
				while (++index < end)
				{
					EnemyUnit unit = units[index];
					if (unit != except && !unit.HasLeft && EnemyUnit.FlatDistance(unit.Position, at) <= radius) return true;
				}
				return false;
			}
		}

		#endregion Enemies near a point

		#region Deaths

		internal static void AnnounceDeath(EnemyUnit fallen)
		{
			int end = units.Count;
			for (int i = 0; i < end; i++)
			{
				if (!units[i].HasLeft && units[i] != fallen) units[i].AllyDied(fallen);
			}
		}

		/// <summary>Whether someone on the field brings this one back. A boss, or a thing that was itself called up, stays dead.</summary>
		internal static bool RaisedByAnAlly(EnemyUnit fallen)
		{
			if (fallen.Def.Role == EnemyRole.Boss || fallen.Parent != null) return false;
			int end = units.Count;
			for (int i = 0; i < end; i++)
			{
				if (!units[i].HasLeft && units[i] != fallen && units[i].Raise(fallen)) return true;
			}
			return false;
		}

		#endregion Deaths

		#region Gems near a point

		static readonly List<Tower> towers = new();
		static bool towersFresh;

		/// <summary>Every gem on the field, gathered at most once per step.</summary>
		public static List<Tower> Towers
		{
			get
			{
				if (towersFresh) return towers;
				towersFresh = true;
				towers.Clear();
				foreach (IEntity entity in EntityManager.Registered)
				{
					if (entity is Tower tower && !tower.HasLeftField) towers.Add(tower);
				}
				return towers;
			}
		}

		public static float DistanceTo(Tower tower, Vector3 from)
		{
			Transform at = EntityManager.GetTransform(tower);
			return at == null ? float.MaxValue : EnemyUnit.FlatDistance(at.position, from);
		}

		/// <summary>The closest gem that could be knocked out right now, or null.</summary>
		public static Tower NearestTower(Vector3 from, float radius)
		{
			Tower nearest = null;
			List<Tower> all = Towers;
			for (int i = 0; i < all.Count; i++)
			{
				float distance = DistanceTo(all[i], from);
				if (distance > radius || TowerHexes.IsResting(all[i])) continue;
				radius = distance;
				nearest = all[i];
			}
			return nearest;
		}

		public static bool AnyTowerWithin(Vector3 from, float radius)
		{
			List<Tower> all = Towers;
			for (int i = 0; i < all.Count; i++) if (DistanceTo(all[i], from) <= radius) return true;
			return false;
		}

		#endregion Gems near a point

		#region Ground effects

		static readonly List<HealingGround> grounds = new();

		/// <summary>A patch of ground that outlives whoever left it.</summary>
		public static void AddHealingGround(Vector3 at, float radius, float seconds, double healthPerSecond) =>
			grounds.Add(new HealingGround(at, radius, seconds, healthPerSecond));

		public static int GroundEffects => grounds.Count;

		/// <summary>The field is being cleared: the next enemies to walk here owe nothing to the last ones.</summary>
		public static void ClearGround() => grounds.Clear();

		sealed class HealingGround
		{
			const float Every = 0.5f;
			readonly Vector3 at;
			readonly float radius;
			readonly double healthPerSecond;
			float left, clock;

			public HealingGround(Vector3 at, float radius, float seconds, double healthPerSecond)
			{
				this.at = at;
				this.radius = radius;
				this.healthPerSecond = healthPerSecond;
				left = seconds;
			}

			public bool Tick(float dt)
			{
				left -= dt;
				if ((clock += dt) >= Every)
				{
					foreach (EnemyUnit unit in Near(at, radius)) unit.Heal(unit.MaxHealth * (healthPerSecond * clock));
					EnemyFx.Ring(at, radius, EnemyFx.Green, Every);
					clock = 0f;
				}
				return left > 0f;
			}
		}

		#endregion Ground effects
	}
}
