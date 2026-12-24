using System.Collections.Generic;
using TowerDefence.Context;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;

namespace TowerDefence.Entity.Monster
{
	public class MonsterController : EntityController
	{
		public Monster monster { get; private set; }

		/// <summary>If Init(Monster) is never called explicitly (e.g. dropped straight into a scene by hand, not spawned via EntityManager/EntityWaveManager), Start builds one from this instead - a prefab that "just works" on its own rather than needing a spawner script for every quick test.</summary>
		[Header("Default (used only if Init isn't called first)")]
		public MonsterPlan DefaultPlan;

		/// <summary>Sets the typed monster reference and runs the base EntityController wiring (RegisterCallbacks + Position Registry) - nothing did either of these before, so a MonsterController on a real GameObject was never actually connected to its Monster.</summary>
		public void Init(Monster monster)
		{
			this.monster = monster;
			Initiate(monster);
		}

		void Start()
		{
			if (monster == null && DefaultPlan != null) Init(EntityManager.SpawnMonster(DefaultPlan));
		}

		#region Movement (follows a path handed in at spawn time - see MapGenerator.Paths)

		List<Node> path;
		int nodeIndex;

		/// <summary>How many Nodes are left before this Monster reaches the Destination - "closest to the end" for Tower.Targetting.distance (see TowerController.Prioritise). int.MaxValue (sorts last, never picked over any real Monster) if no path was ever assigned.</summary>
		public int RemainingNodes => path == null ? int.MaxValue : path.Count - nodeIndex;

		/// <summary>Assigns the path this Monster walks (typically MapGenerator.Paths[sourcePosition] - the whole resolved Source -> Destination route, handed in whole at spawn time rather than looked up per-frame) and snaps to its first Node so it starts exactly on the Source tile rather than wherever it happened to be instantiated.</summary>
		public void SetPath(List<Node> path)
		{
			this.path = path;
			nodeIndex = 0;
			if (path != null && path.Count > 0) transform.position = path[0].WorldPosition;
		}

		float moveDelay;

		/// <summary>Picks up `other`'s route from wherever it had got to - how a split-off Monster keeps walking its parent's path. `delay` holds it in place that many seconds first, so siblings spawned on one spot spread out instead of walking as one.</summary>
		public void ContinuePathOf(MonsterController other, float delay = 0f)
		{
			path = other.path;
			nodeIndex = other.nodeIndex;
			moveDelay = delay;
		}

		// Subscribed for exactly this GameObject's lifetime (OnEnable/OnDisable, not Init/OnDestroy) - a
		// MonsterController with no Path yet (Init not called, or SetPath never called) just no-ops every
		// tick in Move below, so subscribing early is harmless.
		void OnEnable() => TickManager.OnTick += Move;
		void OnDisable() => TickManager.OnTick -= Move;

		/// <summary>
		/// Steps this Monster along `path` by Speed*dt, called from TickManager's fixed-timestep OnTick -
		/// NOT Update - specifically so movement advances by the same fixed distance every logic step
		/// regardless of render framerate (see TickManager's own doc comment for why that's not the same
		/// guarantee plain Time.deltaTime-scaled Update movement gives you).
		/// Consumes the tick's whole movement budget across as many Nodes as it covers in one step
		/// (the `while`, not a single `if`) rather than capping at one Node per tick - otherwise a fast
		/// Monster or a low tick rate could stall against a Node it should have already passed.
		/// </summary>
		void Move(float dt)
		{
			if (path == null || nodeIndex >= path.Count || monster.HasLeftField) return;
			if (moveDelay > 0f)
			{
				moveDelay -= dt;
				return;
			}

			float speed = (float)(double)monster.GetStat(StatType.Speed);
			float remaining = speed * dt;

			while (remaining > 0f && nodeIndex < path.Count)
			{
				Vector3 target = path[nodeIndex].WorldPosition;
				Vector3 toTarget = target - transform.position;
				float distance = toTarget.magnitude;

				if (distance <= remaining)
				{
					transform.position = target;
					remaining -= distance;
					nodeIndex++;
				}
				else
				{
					transform.position += toTarget.normalized * remaining;
					remaining = 0f;
				}
			}

			if (nodeIndex >= path.Count) ReachedDestination();
		}

		#region Distance left

		// Distance from each Node to the end, worked out once per path. Keyed on the list itself, so
		// whoever swaps the path (a reroute, a split-off sibling) doesn't have to remember to refresh it.
		List<Node> measured;
		float[] fromNode;

		/// <summary>Tiles left to the Destination along the route - "closest to the end" for Tower.Targetting.distance, and comparable between walkers and flyers. float.MaxValue without a path.</summary>
		public float RemainingDistance
		{
			get
			{
				if (path == null) return float.MaxValue;
				if (nodeIndex >= path.Count) return 0f;
				if (measured != path) Measure();
				return Vector3.Distance(transform.position, path[nodeIndex].WorldPosition) + fromNode[nodeIndex];
			}
		}

		void Measure()
		{
			measured = path;
			fromNode = new float[path.Count];
			for (int i = path.Count - 2; i >= 0; i--) fromNode[i] = fromNode[i + 1] + Vector3.Distance(path[i].WorldPosition, path[i + 1].WorldPosition);
		}

		#endregion Distance left

		/// <summary>Knocked back the way it came, along its own route rather than through walls. Knockback resistance shortens it.</summary>
		public void PushBack(float tiles)
		{
			if (path == null) return;
			float remaining = tiles * (1f - Mathf.Clamp01((float)monster.StatusResist(StatusType.Knockback)));

			while (remaining > 0f)
			{
				Vector3 back = path[Mathf.Max(0, nodeIndex - 1)].WorldPosition;
				Vector3 toBack = back - transform.position;
				float distance = toBack.magnitude;
				if (distance > remaining)
				{
					transform.position += toBack / distance * remaining;
					return;
				}
				transform.position = back;
				remaining -= distance;
				if (nodeIndex <= 1) return;
				nodeIndex--;
			}
		}

		/// <summary>
		/// TriggerType.OnReached, not OnDeath - reaching the Destination is a distinct outcome from being
		/// killed: no Gold, no on-death Skills. GameManager listens for this and takes Lives off the
		/// current run (see RunState); EntityWaveManager stops counting it as alive on either.
		/// </summary>
		void ReachedDestination()
		{
			if (!monster.LeaveField()) return;
			monster.RaiseEvent(TriggerType.OnReached, new TriggerContext { Entity = monster });
			Destroy(gameObject);
		}

		#endregion Movement
	}
}
