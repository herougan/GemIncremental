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

		/// <summary>How many Nodes are left before this Monster reaches the Destination. int.MaxValue (sorts last, never picked over any real Monster) if no path was ever assigned. Flyers have a two-Node path, so compare RemainingDistance to ask who is closest.</summary>
		public int RemainingNodes => path == null ? int.MaxValue : path.Count - nodeIndex;

		/// <summary>Assigns the path this Monster walks (typically MapGenerator.Paths[sourcePosition] - the whole resolved Source -> Destination route, handed in whole at spawn time rather than looked up per-frame) and snaps to its first Node so it starts exactly on the Source tile rather than wherever it happened to be instantiated.</summary>
		public void SetPath(List<Node> path)
		{
			this.path = path;
			nodeIndex = 0;
			if (path != null && path.Count > 0) transform.position = path[0].WorldPosition;
		}

		/// <summary>Swaps the rest of the route for a new one and walks on from wherever this Monster stands, without snapping: the map changed under it (see GemTD.Board).</summary>
		public void Reroute(List<Node> route)
		{
			path = route;
			nodeIndex = 0;
		}

		float moveDelay;

		/// <summary>Picks up `other`'s route from wherever it had got to - how a split-off Monster keeps walking its parent's path. `delay` holds it in place that many seconds first, so siblings spawned on one spot spread out instead of walking as one.</summary>
		public void ContinuePathOf(MonsterController other, float delay = 0f)
		{
			path = other.path;
			nodeIndex = other.nodeIndex;
			Fed = other.Fed;
			moveDelay = delay;
		}

		// Subscribed for exactly this GameObject's lifetime (OnEnable/OnDisable, not Init/OnDestroy) - a
		// MonsterController with no Path yet (Init not called, or SetPath never called) just no-ops every
		// tick in Move below, so subscribing early is harmless.
		void OnEnable() => TickManager.OnTick += Step;
		void OnDisable() => TickManager.OnTick -= Step;

		void Step(float dt)
		{
			// Several steps can run before Unity destroys a dead Monster's GameObject.
			if (monster == null || monster.HasLeftField) return;
			monster.Rules?.Tick(dt); // may well kill it, or send it somewhere else
			if (!monster.HasLeftField) Move(dt);
		}

		/// <summary>
		/// Steps this Monster along `path` by Speed*dt, called from TickManager's fixed-timestep OnTick -
		/// NOT Update - specifically so movement advances by the same fixed distance every logic step
		/// regardless of render framerate (see TickManager's own doc comment for why that's not the same
		/// guarantee plain Time.deltaTime-scaled Update movement gives you).
		/// </summary>
		void Move(float dt)
		{
			if (path == null || nodeIndex >= path.Count) return;
			if (moveDelay > 0f)
			{
				moveDelay -= dt;
				return;
			}
			afield += dt;
			if (haltLeft > 0f) haltLeft -= dt;

			// Walk along the route itself, then step back off it by however much it's swaying.
			Vector3 before = transform.position - swayOffset;
			if (swayOffset != Vector3.zero) transform.position = before;
			Walk(CurrentSpeed() * dt);
			if (monster.HasLeftField) return;

			Vector3 moved = transform.position - before;
			float distance = moved.magnitude;
			Walked += distance;
			TilesWalked += distance;
			if (Airborne) TilesFlown += distance;
			if (distance > 1e-5f) Heading = moved / distance;

			swayOffset = Sway == 0f ? Vector3.zero : new Vector3(Heading.z, 0f, -Heading.x) * Sway;
			if (Sway != 0f) transform.position += swayOffset;
		}

		/// <summary>How far to the right of its route it is, for things that zigzag. Tiles; negative is left.</summary>
		public float Sway;
		Vector3 swayOffset;

		#region Pace

		/// <summary>What the Monster's own tricks make of its Speed stat: sprinting, rolling, rage. Slows from Towers are StatMods on Speed and multiply with this.</summary>
		public float SpeedFactor = 1f;

		/// <summary>Ignores everything that would slow, stop or push it.</summary>
		public bool Unstoppable;

		float haltLeft;
		/// <summary>Stands still for this long, of its own accord. Doesn't add up: the longest wins.</summary>
		public void HaltFor(float seconds) => haltLeft = Mathf.Max(haltLeft, seconds);
		public bool Halted => haltLeft > 0f;

		// Time spent on the road so far. A Monster that a slow or a trick keeps pinned for longer than
		// Balance.EnemyPatience starts to push through, a little more every second, so no wave lasts forever.
		float afield;

		/// <summary>Tiles per second right now, everything included.</summary>
		public float CurrentSpeed()
		{
			float own = (float)(double)monster.StatBlock.GetBase(StatType.Speed);
			float speed = (float)(double)monster.GetStat(StatType.Speed);

			// Slow, Freeze and Stun are all mods on Speed, so this is where being unstoppable happens.
			if (Unstoppable) speed = Mathf.Max(speed, own);
			speed *= haltLeft > 0f ? 0f : SpeedFactor;

			float stubborn = Mathf.Clamp01((afield - GemTD.Balance.EnemyPatience) / GemTD.Balance.EnemyPatienceFades);
			return Mathf.Max(speed, own * stubborn);
		}

		#endregion Pace

		/// <summary>Unit vector of the last step taken. What the model faces, and what counts as its front.</summary>
		public Vector3 Heading { get; private set; } = Vector3.forward;
		/// <summary>Tiles covered so far, for animation.</summary>
		public float Walked { get; private set; }
		/// <summary>By every enemy there has been, since the program started. What the Wayfarer's Wheel turns on.</summary>
		public static double TilesWalked { get; private set; }
		/// <summary>The part of TilesWalked that was through the air.</summary>
		public static double TilesFlown { get; private set; }

		/// <summary>Consumes the whole distance across as many Nodes as it covers, rather than capping at one Node per tick - otherwise a fast Monster or a low tick rate could stall against a Node it should have already passed.</summary>
		void Walk(float remaining)
		{
			while (remaining > 0f && nodeIndex < path.Count)
			{
				Vector3 target = path[nodeIndex].WorldPosition;
				if (path[nodeIndex].Jump)
				{
					transform.position = target;
					nodeIndex++;
					GemTD.GameEvents.RaiseGatePassed(GemTD.EnemyFactory.DefOf(monster));
					continue;
				}
				Vector3 toTarget = target - transform.position;
				float distance = toTarget.magnitude;

				if (distance <= remaining)
				{
					transform.position = target;
					remaining -= distance;
					if (path[nodeIndex++].Lure && !Fed)
					{
						Fed = true;
						HaltFor(GemTD.Balance.LureSeconds);
						return;
					}
				}
				else
				{
					transform.position += toTarget / distance * remaining;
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
			for (int i = path.Count - 2; i >= 0; i--) fromNode[i] = fromNode[i + 1] + (path[i + 1].Jump ? 0f : Vector3.Distance(path[i].WorldPosition, path[i + 1].WorldPosition));
		}

		#endregion Distance left

		#region Leaving the usual step

		/// <summary>Leaves the route and heads straight for its end, over rocks and walls: how flyers travel.</summary>
		public void FlyStraight()
		{
			if (path == null || nodeIndex >= path.Count) return;
			path = new List<Node> { new Node(path[nodeIndex].GridPosition, transform.position), path[path.Count - 1] };
			nodeIndex = 1;
			Airborne = true;
		}

		/// <summary>Takes a road through the air from its first Node on.</summary>
		public void FlyAlong(List<Node> road)
		{
			SetPath(road);
			nodeIndex = 1;
			Airborne = true;
		}

		/// <summary>For what comes out of a flyer: it has the parent's road already.</summary>
		public void KeepFlying() => Airborne = true;

		/// <summary>Has been to what lures them, so a new route needn't go by there.</summary>
		public bool Fed;

		/// <summary>Off the ground: a map change means nothing to it, so don't reroute it.</summary>
		public bool Airborne { get; private set; }

		/// <summary>Jumps ahead along the route at once. Always lands short of the Core, so a jump alone never leaks.</summary>
		public void Leap(float tiles)
		{
			float room = RemainingDistance - 1f;
			if (path != null && room > 0f) Walk(Mathf.Min(tiles, room));
		}

		/// <summary>Knocked back the way it came, along its own route rather than through walls. Knockback resistance shortens it.</summary>
		public void PushBack(float tiles)
		{
			if (path == null || Unstoppable) return;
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
				if (nodeIndex <= 1 || path[nodeIndex - 1].Jump) return; // not back through a gate
				nodeIndex--;
			}
		}

		#endregion Leaving the usual step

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
