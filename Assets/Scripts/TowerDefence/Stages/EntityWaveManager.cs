using System.Collections.Generic;
using System.Linq;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Manager;
using TowerDefence.Map;
using UnityEngine;
using Util.Game;

namespace TowerDefence.Stages
{
	/// <summary>
	/// The spawner - decides when and which Monsters get spawned, and is the one place that answers "how
	/// many monsters are left" (see MonstersRemainingToSpawn/MonstersAlive below). EntityManager.
	/// SpawnMonster is the mechanism it calls into (builds one Monster and runs its lifecycle) but
	/// EntityManager itself doesn't decide timing/quantity/waves - that's this class.
	///
	/// Two kinds of wave go through here. The full game's is a List&lt;GemTD.WaveSpawn&gt; from
	/// GemTD.WaveComposer, scaled by global round. The older one, which the demo scene still uses,
	/// is a List&lt;SpawnChain&gt; (Monster/quantity/period/offset/tags - see Util.Game.WaveUtil),
	/// loaded either from the in-code matrix (WaveUtil.ENEMIETRIX, keyed by WorldProgress - the
	/// designer-authored path) or from WaveData ScriptableObject assets via WaveUtil.LoadWaveData (the
	/// data-file path - the one to build on for player-made content later). SpawnWave doesn't care which
	/// produced the list, since both paths converge on the same SpawnChain shape.
	/// </summary>
	public class EntityWaveManager : MonoBehaviour
	{
		public static EntityWaveManager Instance { get; private set; }

		void Awake()
		{
			if (Instance == null) Instance = this;
			else if (Instance != this) Destroy(this);
		}

		// Subscribe(type, ...) twice, not OnAnyEvent - this only ever cared about two TriggerTypes, so it
		// no longer runs on every other event in the game (stat changes, attacks, buff ticks, ...) just
		// to immediately discard almost all of them.
		void OnEnable()
		{
			Util.Events.EntityEventBus.Subscribe(TriggerType.OnDeath, OnMonsterLeftTheField);
			Util.Events.EntityEventBus.Subscribe(TriggerType.OnReached, OnMonsterLeftTheField);
			TickManager.OnTick += Step;
		}

		void OnDisable()
		{
			Util.Events.EntityEventBus.Unsubscribe(TriggerType.OnDeath, OnMonsterLeftTheField);
			Util.Events.EntityEventBus.Unsubscribe(TriggerType.OnReached, OnMonsterLeftTheField);
			TickManager.OnTick -= Step;
		}

		// Current wave's bookkeeping - SpawnChains/MonsterCount are the existing RoundContext fields,
		// reused rather than duplicated. RoundContext used to have a Resolve(string) stub for loading a
		// whole round from a serialized blob - deleted (it was an empty no-op nothing called); the
		// per-wave file-loading path is EntityWaveManager.LoadFromFile below instead.
		public RoundContext CurrentRound { get; private set; } = new RoundContext();

		/// <summary>How many of this wave's Monsters haven't been spawned yet - what RoundManager waits on before it's even possible for the wave to be "cleared."</summary>
		public int MonstersRemainingToSpawn
		{
			get
			{
				int remaining = 0;
				for (int i = 0; i < pending.Count; i++) remaining += pending[i].Remaining;
				for (int i = 0; i < groups.Count; i++) remaining += groups[i].Remaining;
				return remaining;
			}
		}

		// The Monsters themselves, not a bare counter: Monsters that were never part of a wave (a debug
		// spawn, a hand-placed prefab) also raise OnDeath/OnReached, and used to drive the count negative.
		readonly HashSet<Monster> alive = new();

		/// <summary>How many currently-spawned Monsters from this wave are still alive - removed via the same EntityEventBus everything else listens to, not a per-monster callback this class has to wire by hand.</summary>
		public int MonstersAlive => alive.Count;

		/// <summary>Counts `spawned` toward the current wave if `parent` was part of it (split-on-death copies). OnDeath reaches the dying Monster's own Skills before the bus, so the wave never looks clear in between.</summary>
		public void TrackSpawnOf(Monster parent, Monster spawned)
		{
			if (alive.Contains(parent)) alive.Add(spawned);
		}

		/// <summary>For a Monster that goes without dying or arriving: cleared away, or merged into another.</summary>
		public void StopTracking(Monster monster) => alive.Remove(monster);

		// Every walkable Source -> Destination route on the current map - see SetRoutes.
		readonly List<List<Node>> routes = new();
		int nextRoute;

		/// <summary>Where wave Monsters enter and what they walk - call with MapGenerator.Paths whenever the map is (re)built. With several Sources, spawns take turns between them.</summary>
		public void SetRoutes(IEnumerable<List<Node>> paths)
		{
			routes.Clear();
			routes.AddRange(paths.Where(p => p.Count > 0));
			nextRoute = 0;
		}

		/// <summary>Drops everything still queued or alive from the current wave's books - the run ended or restarted. Doesn't remove Monsters from the field; see GameManager.ClearMonsters.</summary>
		public void ClearWave()
		{
			pending.Clear();
			groups.Clear();
			alive.Clear();
		}

		void OnMonsterLeftTheField(TriggerContext ctx)
		{
			// OnDeath (killed) and OnReached (walked to the Destination - see MonsterController.
			// ReachedDestination) are both "no longer active on the field," so both decrement - this one
			// handler is subscribed to both TriggerTypes above rather than checking ctx.TriggerType itself.
			if (ctx.Entity is not Monster monster) return;
			alive.Remove(monster);

			GemTD.EnemyUnit unit = GemTD.EnemyFactory.UnitOf(monster);
			if (unit == null) return;
			if (ctx.TriggerType == TriggerType.OnDeath) GemTD.GameEvents.RaiseEnemyKilled(unit.Def, unit.Position);
			else GemTD.GameEvents.RaiseEnemyLeaked(unit.Def, unit.Position);
		}

		/// <summary>
		/// Drills into WaveUtil.ENEMIETRIX[Biome][Stage][Round][Wave] using WorldProgress's own indices,
		/// bounds-checking at every level rather than assuming exactly 20 entries always exist (nothing's
		/// authored yet - see ENEMIETRIX's own doc comment) - returns an empty wave instead of throwing
		/// if progression has gone further than the authored content covers.
		/// </summary>
		public List<SpawnChain> LoadFromMatrix(WorldProgress world)
		{
			if (!WaveUtil.ENEMIETRIX.TryGetValue(world.Biome, out var stages)) return new List<SpawnChain>();
			if (world.Stage < 0 || world.Stage >= stages.Count) return new List<SpawnChain>();

			List<WaveRound> rounds = stages[world.Stage].Rounds;
			if (world.Round < 0 || world.Round >= rounds.Count) return new List<SpawnChain>();

			List<Wave> waves = rounds[world.Round].Waves;
			if (world.Wave < 0 || world.Wave >= waves.Count) return new List<SpawnChain>();

			return waves[world.Wave].Chains;
		}

		public List<SpawnChain> LoadFromFile(List<WaveData> waveDataAssets)
		{
			List<SpawnChain> chains = new();
			foreach (WaveData data in waveDataAssets) chains.Add(WaveUtil.LoadWaveData(data));
			return chains;
		}

		class PendingSpawn
		{
			public SpawnChain Chain;
			public WorldProgress World;
			public float TimeUntilNext;
			public int Remaining;
		}
		readonly List<PendingSpawn> pending = new();

		/// <summary>
		/// Schedules every SpawnChain in the wave: Chain.quantity spawns of Chain.monster, the first
		/// Chain.offset seconds from now, Chain.period seconds apart after that. Actual spawning happens
		/// in Update() via EntityManager.SpawnMonster(plan, world), so each one is scaled to the current
		/// WorldProgress on the way in - see that overload.
		/// </summary>
		public void SpawnWave(List<SpawnChain> wave, WorldProgress world)
		{
			CurrentRound.SpawnChains = wave;
			CurrentRound.MonsterCount = 0;
			foreach (SpawnChain chain in wave)
			{
				CurrentRound.MonsterCount += chain.quantity;
				pending.Add(new PendingSpawn { Chain = chain, World = world, TimeUntilNext = chain.offset, Remaining = chain.quantity });
			}
		}

		class PendingGroup
		{
			public GemTD.WaveSpawn Spawn;
			public int GlobalRound, Remaining, Seed;
			public float TimeUntilNext;
		}
		readonly List<PendingGroup> groups = new();
		System.Action<Monster> track;

		/// <summary>The full game's waves (see GemTD.WaveComposer), scaled by global round instead of WorldProgress. Waves may overlap: a second call adds to whatever is still coming.</summary>
		public void SpawnWave(List<GemTD.WaveSpawn> wave, int globalRound)
		{
			if (groups.Count == 0) nextRoute = 0;
			for (int i = 0; i < wave.Count; i++)
			{
				if (wave[i].Count <= 0) continue;
				// The seed is the enemy's place in its wave and nothing else, so a retry is the same fight.
				groups.Add(new PendingGroup { Spawn = wave[i], GlobalRound = globalRound, Remaining = wave[i].Count, Seed = (i + 1) * 101, TimeUntilNext = wave[i].Offset });
			}
		}

		/// <summary>Spawning runs on the simulation's own steps, like movement: frozen means frozen, 3x is three times as many steps, and the frame rate has no say in who turns up when.</summary>
		void Step(float dt)
		{
			if (routes.Count > 0)
			{
				for (int i = 0; i < groups.Count; i++)
				{
					PendingGroup group = groups[i];
					group.TimeUntilNext -= dt;
					// A while: a period shorter than a step still gets everyone out on time.
					while (group.TimeUntilNext <= 0f && group.Remaining > 0)
					{
						group.Remaining--;
						group.TimeUntilNext += group.Spawn.Period;
						GemTD.EnemyFactory.Spawn(group.Spawn, group.GlobalRound, NextRoute(), group.Seed + group.Remaining, track ??= monster => alive.Add(monster));
					}
				}
				for (int i = groups.Count - 1; i >= 0; i--) if (groups[i].Remaining <= 0) groups.RemoveAt(i);
			}

			for (int i = pending.Count - 1; i >= 0; i--)
			{
				PendingSpawn spawn = pending[i];
				spawn.TimeUntilNext -= dt;
				if (spawn.TimeUntilNext > 0) continue;

				SpawnOne(spawn);

				spawn.Remaining--;
				spawn.TimeUntilNext = spawn.Chain.period;

				if (spawn.Remaining <= 0) pending.RemoveAt(i);
			}
		}

		List<Node> NextRoute()
		{
			List<Node> route = routes[nextRoute];
			nextRoute = (nextRoute + 1) % routes.Count;
			return route;
		}

		/// <summary>Plain Entity first, GameObject wrapper second, then the route. A Monster that couldn't be shown or couldn't move would never leave the field, so those are refused up front rather than counted and waited on forever.</summary>
		void SpawnOne(PendingSpawn spawn)
		{
			MonsterPlan plan = spawn.Chain.monster;
			if (plan == null || plan.Prefab == null)
			{
				Debug.LogWarning($"EntityWaveManager: {(plan == null ? "a SpawnChain has no Monster" : $"{plan.Name} has no Prefab")} - skipping this spawn.");
				return;
			}
			if (routes.Count == 0)
			{
				Debug.LogWarning("EntityWaveManager: no routes set (see SetRoutes) - skipping this spawn.");
				return;
			}

			List<Node> route = NextRoute();
			Monster monster = EntityManager.SpawnMonster(plan, spawn.World);
			EntityManager.ApplyEnhancements(monster); // Foundry etc. - see EntityManager's Enhancement Systems region
			if (spawn.Chain.tags != null)
			{
				foreach (Tag tag in spawn.Chain.tags) monster.AddTag(tag);
			}
			alive.Add(monster);

			MonsterController controller = Instantiate(plan.Prefab, route[0].WorldPosition, Quaternion.identity).GetComponent<MonsterController>();
			controller.Init(monster);
			controller.SetPath(route);
		}
	}
}
