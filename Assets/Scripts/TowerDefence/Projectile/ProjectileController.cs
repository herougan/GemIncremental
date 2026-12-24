using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Manager;
using UnityEngine;

namespace TowerDefence.Projectile
{
	/// <summary>Told when a shot comes down.</summary>
	public interface IShotReceiver
	{
		/// <summary>target is null if what it was aimed at has gone: the shot still lands where that last was, which matters to a splash.</summary>
		void Land(ProjectileController shot, Battlefield.Walker target, Vector3 at);
	}

	/// <summary>
	/// Drives one live projectile's flight. Launch() decides whether this shot will actually connect
	/// (once, up front - see ComputeWillHit) rather than discovering it via real collision each step;
	/// flying just plays toward whatever outcome was already decided. This is deliberate: the same
	/// ComputeWillHit formula can be called directly by a bulk balance simulation.
	///
	/// A shot that will connect steers at its target's live position (Battlefield) and, if the target goes
	/// first, carries on to where it last was. One that will miss just flies on at the angle it left with.
	///
	/// It flies on the simulation's steps (CombatLoop) and is drawn in between by Update, so what it does
	/// never depends on the frame rate and it still moves smoothly.
	///
	/// Two ways to launch: with an IShotReceiver, which is what gems use - pooled, nothing allocated - or
	/// the older one with events (see ProjectileActionHandler), where the projectile is destroyed after.
	/// Either way whoever launches is responsible for what the hit does; this only knows about flight.
	/// </summary>
	public class ProjectileController : MonoBehaviour
	{
		// Projectile Info
		public GameObject ProjectileObject { get; set; }
		public Projectile Projectile { get; set; }

		// Events
		public event Action<IProjectile, IEntity> OnReach;
		public event Action<IProjectile, IEntity> OnPassthrough;
		public event Action<IProjectile> OnDestroy;
		public event Action<IProjectile, IEntity> OnExpire;

		/// <summary>Shots fly at about the height of what they're thrown at and from, not along the floor.</summary>
		static readonly Vector3 height = new Vector3(0, 0.4f, 0);

		ProjectilePlan plan;
		IEntity target;
		Battlefield.Walker walker;
		IShotReceiver receiver;
		Vector3 at, before, goal, direction;
		bool steers;
		float elapsed, sinceStep;

		public bool IsFlying { get; private set; }
		/// <summary>Set by whoever launched it, for their own use on landing: how much of a full hit it carries.</summary>
		public double Power;

		/// <summary>
		/// initialAngleDegrees is a flat angle (around Y, in a top-down 2D-on-a-plane setup) - whoever
		/// calls Launch decides how to compute it (typically aimed at the target's position at the
		/// moment of firing - see ProjectileActionHandler), this class doesn't care where it came from.
		/// </summary>
		public void Launch(ProjectilePlan plan, IEntity source, IEntity target, Vector3 sourcePosition, float initialAngleDegrees)
		{
			Projectile = new Projectile { ProjectileObject = gameObject, Speed = plan.Speed };
			ProjectileObject = gameObject;
			if (plan.ReleaseEffect != null) Instantiate(plan.ReleaseEffect, sourcePosition, Quaternion.identity);
			if (plan.TrailEffect != null) Instantiate(plan.TrailEffect, sourcePosition, Quaternion.identity, transform);

			this.target = target;
			direction = Quaternion.Euler(0, initialAngleDegrees, 0) * Vector3.forward;
			Take(plan, Battlefield.Of(target), sourcePosition, plan.Homing || ComputeWillHit(source, target, plan));
		}

		public void Launch(ProjectilePlan plan, Battlefield.Walker target, Vector3 from, IShotReceiver receiver, double power = 1)
		{
			this.receiver = receiver;
			this.target = target.Monster;
			Power = power;
			Take(plan, target, from, steers: true);
		}

		void Take(ProjectilePlan plan, Battlefield.Walker walker, Vector3 from, bool steers)
		{
			this.plan = plan;
			this.walker = walker;
			this.steers = steers && walker != null;
			at = before = from + height;
			goal = walker != null ? walker.Position + height : at;
			elapsed = sinceStep = 0;
			IsFlying = true;
			enabled = true;
			transform.position = at;
			if (this.steers) direction = (goal - at).normalized;
			transform.rotation = Quaternion.LookRotation(direction);
			CombatLoop.Add(this);
		}

		/// <summary>One simulation step - see CombatLoop.</summary>
		public void Step(float dt)
		{
			if (!IsFlying) return;
			before = at;
			sinceStep = 0;
			elapsed += dt;
			float distance = plan.Speed * dt;

			if (steers)
			{
				if (!walker.Monster.HasLeftField) goal = walker.Position + height;
				Vector3 way = goal - at;
				float left = way.magnitude;
				if (left <= Mathf.Max(plan.Size, distance))
				{
					Arrive();
					return;
				}
				direction = way / left;
			}
			at += direction * distance;
			if (elapsed >= plan.TimeToDie) Expire();
		}

		void Update()
		{
			if (!IsFlying) return;
			sinceStep += Time.deltaTime;
			float share = Mathf.Clamp01(sinceStep / Time.fixedDeltaTime);
			transform.position = before + (at - before) * share;
		}

		void Arrive()
		{
			IsFlying = false;
			bool gone = walker.Monster.HasLeftField;
			if (receiver != null)
			{
				receiver.Land(this, gone ? null : walker, new Vector3(goal.x, 0, goal.z));
				return;
			}
			if (gone)
			{
				Expire();
				return;
			}
			if (plan.HitEffect != null) Instantiate(plan.HitEffect, at, Quaternion.identity);
			OnReach?.Invoke(Projectile, target);
			OnDestroy?.Invoke(Projectile);
		}

		void Expire()
		{
			IsFlying = false;
			if (receiver != null) return;
			// Either a miss or its target went before it got there.
			OnPassthrough?.Invoke(Projectile, target);
			OnExpire?.Invoke(Projectile, target);
			OnDestroy?.Invoke(Projectile);
		}

		#region Pool

		// By prefab. Parked far below the map rather than switched off: moving is cheaper than SetActive, and
		// nothing down there is drawn.
		static readonly Dictionary<GameObject, Stack<ProjectileController>> idle = new();
		static readonly Vector3 parked = new Vector3(0, -100, 0);
		GameObject prefab;

		/// <summary>A projectile to Launch with a receiver. It goes back by itself once it has landed.</summary>
		public static ProjectileController Rent(GameObject prefab)
		{
			if (idle.TryGetValue(prefab, out Stack<ProjectileController> waiting))
			{
				while (waiting.Count > 0)
				{
					ProjectileController shot = waiting.Pop();
					if (shot != null) return shot; // Null if the scene it was made in has been unloaded.
				}
			}
			ProjectileController made = Instantiate(prefab, parked, Quaternion.identity).GetComponent<ProjectileController>();
			made.prefab = prefab;
			return made;
		}

		/// <summary>Called by CombatLoop once the shot is out of its list.</summary>
		internal void Retire()
		{
			receiver = null;
			walker = null;
			target = null;
			if (prefab == null)
			{
				Destroy(gameObject);
				return;
			}
			transform.position = parked;
			enabled = false; // No Update while it waits.
			if (!idle.TryGetValue(prefab, out Stack<ProjectileController> waiting)) idle[prefab] = waiting = new Stack<ProjectileController>();
			waiting.Push(this);
		}

		void OnDisable()
		{
			// Destroyed in flight, with its scene.
			if (IsFlying) CombatLoop.Remove(this);
		}

		#endregion Pool

		/// <summary>
		/// Decides, once, whether this shot connects - combining a physics term (this projectile's
		/// Speed relative to the target's Speed stat: a slow shot against a fast target is more likely
		/// to miss) with a stat term (Accuracy vs DodgeChance). Static and side-effect-free so a bulk
		/// simulator can call this directly, a billion times, with no GameObject/Update loop involved.
		/// The exact curve here is a placeholder - structure, not balance; expect this to be reshaped
		/// once real numbers are in.
		/// </summary>
		public static bool ComputeWillHit(IEntity source, IEntity target, ProjectilePlan plan)
		{
			float targetSpeed = (float)(double)target.GetStat(TowerDefence.Stats.StatType.Speed);
			float speedFactor = Mathf.Clamp01(plan.Speed / Mathf.Max(0.01f, plan.Speed + targetSpeed));

			double accuracy = source.GetStat(TowerDefence.Stats.StatType.Accuracy);
			double dodge = target.GetStat(TowerDefence.Stats.StatType.DodgeChance);
			float statFactor = Mathf.Clamp01((float)((accuracy - dodge) / 100.0));

			float hitChance = speedFactor * statFactor;
			return UnityEngine.Random.value < hitChance;
		}
	}
}
