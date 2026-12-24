using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Manager;
using UnityEngine;

namespace TowerDefence.Entity.Skills.Buffs
{
	/// <summary>
	/// The "responsible party" for spatial Aura propagation - NOT every Entity in the game polling its
	/// own surroundings for nearby Auras, and NOT one EntityManager.GetEntitiesInRange scan per Aura.
	/// Only entities that actually own a live (non-instance) Aura are ever visited (see Register/
	/// Unregister, called from Aura.RegisterCallbacks/Deregister - the same "only place a Skill goes
	/// live/dies" hook everything else in this codebase uses), and each visited source gets exactly ONE
	/// spatial query per tick interval covering every Aura it owns at once (sized to the widest Range
	/// among them) - "1 round of checking to satisfy all of them," per the design discussion. Each
	/// individual Aura then filters that shared candidate list down to its own (possibly smaller) Range
	/// and does its own conditional-grant/enter/exit bookkeeping (see Aura.Propagate) - this class only
	/// ever does the spatial batching, never the grant/remove decision itself.
	///
	/// Ticked on its own slower interval (TickInterval), not every TickManager.OnTick step - aura range
	/// doesn't need per-fixed-tick precision, and this is exactly the kind of O(sources * range) work
	/// worth throttling independently of the main simulation tick.
	/// </summary>
	public static class AuraPropagationService
	{
		public static float TickInterval = 0.25f;
		static float accumulator;

		// Reference-counted, not a plain HashSet - a source with 2+ Auras must stay registered as long
		// as ANY of them is still alive, so one Aura expiring can't evict a source that still has
		// another one active.
		static readonly Dictionary<IEntity, int> sourceCounts = new();

		static AuraPropagationService()
		{
			TickManager.OnTick += Tick;
		}

		public static void Register(IEntity source)
		{
			if (source == null) return;
			sourceCounts[source] = sourceCounts.GetValueOrDefault(source) + 1;
		}

		public static void Unregister(IEntity source)
		{
			if (source == null || !sourceCounts.TryGetValue(source, out int count)) return;
			if (count <= 1) sourceCounts.Remove(source);
			else sourceCounts[source] = count - 1;
		}

		static void Tick(float dt)
		{
			accumulator += dt;
			if (accumulator < TickInterval) return;
			accumulator = 0f;
			PropagateNow();
		}

		// Reused between ticks, so a full board of auras makes no garbage.
		static readonly List<IEntity> sources = new();
		static readonly List<IAura> auras = new();
		static readonly List<IEntity> candidates = new();
		static readonly List<IEntity> inRange = new();

		/// <summary>One round of propagation right away - for a change made while the game is frozen, when no tick is coming to pick it up.</summary>
		public static void PropagateNow()
		{
			// Snapshot - a Propagate call below can cause an Aura to expire/Deregister mid-loop (Grant/
			// Leave can fire OnExpired synchronously, same reentrancy concern Entity.Tick's own loops
			// already guard against), which would otherwise mutate sourceCounts while it's enumerated.
			sources.Clear();
			sources.AddRange(sourceCounts.Keys);
			foreach (IEntity source in sources) PropagateFrom(source);
		}

		static void PropagateFrom(IEntity source)
		{
			auras.Clear();
			float maxRange = 0;
			foreach (IBuff buff in source.Buffs)
			{
				if (buff is not IAura { IsInstance: false } aura) continue;
				auras.Add(aura);
				maxRange = Mathf.Max(maxRange, aura.Range);
			}

			// A killed Monster never deregisters its Skills, so without this its Aura outlived it.
			if (source.HasLeftField)
			{
				foreach (IAura aura in auras) aura.RevokeAll();
				sourceCounts.Remove(source);
				return;
			}
			if (auras.Count == 0) return; // Every Aura this source had has since expired - Unregister just hasn't caught up; nothing to do either way.

			Transform sourceTransform = EntityManager.GetTransform(source);
			if (sourceTransform == null) return; // No live Transform (not spawned as a real GameObject) - can't do a spatial query.

			Vector3 centre = sourceTransform.position;
			EntityManager.GetEntitiesInRange(centre, maxRange, candidates);

			foreach (IAura aura in auras)
			{
				inRange.Clear();
				foreach (IEntity candidate in candidates)
				{
					if (candidate != source && WithinRange(candidate, centre, aura.Range)) inRange.Add(candidate);
				}
				aura.Propagate(source, inRange);
			}
		}

		static bool WithinRange(IEntity entity, Vector3 sourcePosition, float range)
		{
			Transform entityTransform = EntityManager.GetTransform(entity);
			return entityTransform != null && Vector3.Distance(entityTransform.position, sourcePosition) <= range;
		}
	}
}
