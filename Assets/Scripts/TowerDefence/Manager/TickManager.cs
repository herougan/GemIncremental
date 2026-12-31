using TowerDefence.Entity;
using UnityEngine;

namespace TowerDefence.Manager
{
	/// <summary>
	/// The global tick loop: drives every registered Entity's Tick(dt) (EntityManager.GetAllEntities -
	/// the Position Registry, Monsters and Towers alike) plus anything else that needs the exact same
	/// per-step dt, via OnTick, from FixedUpdate rather than Update.
	///
	/// Why FixedUpdate: it's Unity's own fixed-timestep callback (Time.fixedDeltaTime, default 0.02s -
	/// Project Settings > Time), which is exactly the "decouple simulation steps from render framerate"
	/// accumulator pattern this needed, for free, with no hand-rolled accumulator - normally reserved for
	/// physics, but nothing here touches Rigidbodies/PhysX (see CLAUDE.md: no physics system exists), so
	/// there's no competing use for it. Every machine runs the same number of equal-size steps per second
	/// of game time no matter how fast/slow it renders - this is what makes Buff/Status expiry, StatMod
	/// periodic ticks, AND Monster movement (MonsterController subscribes to OnTick - see SetPath/Move)
	/// all framerate-independent: a monster crosses the same distance in the same number of ticks whether
	/// the game renders at 30fps or 300fps, not just "on average" the way scaling movement by Time.
	/// deltaTime in Update alone would (deltaTime-scaled Update movement keeps the *average* speed
	/// constant, but the exact step boundaries - and therefore exactly when a waypoint is reached - still
	/// shift with framerate; a fixed step size doesn't have that wobble). It also means a future "fast
	/// forward" (run N ticks back-to-back with no frame render in between, for the "simulate a billion
	/// battles in minutes" idea from earlier) is just calling the same Tick method in a loop - the
	/// simulation was never coupled to wall-clock rendering to begin with.
	/// This is the "sync strategy" the TickManager was waiting on - see the memory this resolves.
	///
	/// Freeze and speed live here too, because this is the only clock the simulation has. Speed runs more
	/// steps, never longer ones, so 3x is the same fight sooner; freezing runs none. Neither touches
	/// Time.timeScale, which would take every menu animation along with it. The price: anything that is a
	/// game rule has to run from Tick/OnTick. Something left on Update keeps moving while frozen and falls
	/// behind at 3x.
	/// </summary>
	public class TickManager : MonoBehaviour
	{
		public static TickManager Instance { get; private set; }

		/// <summary>No steps run while this is set. Everything else in the game keeps working.</summary>
		public static bool Frozen;
		/// <summary>Steps per FixedUpdate.</summary>
		public static int Speed = 1;
		/// <summary>Simulated seconds so far: what a cooldown should compare against instead of Time.time, which knows nothing of freezing or speed.</summary>
		public static double Elapsed { get; private set; }

		void Awake()
		{
			if (Instance == null) Instance = this;
			else if (Instance != this) Destroy(this);
		}

		/// <summary>Fires every fixed step, after every Entity's own Tick - for anything (MonsterController movement, tower attack timers, projectiles, wave spawning) that wants the same synced dt without going through the Entity/Tick pipeline.</summary>
		public static event System.Action<float> OnTick = delegate { };

		/// <summary>Before anything moves in a step: for whoever has to set the dice, so that a fight can be played again (see GemTD.Arena).</summary>
		public static event System.Action BeforeStep;

		void FixedUpdate()
		{
			// Frozen is read every step: a tick may be what froze the game.
			for (int step = 0; step < Speed && !Frozen; step++) Step(Time.fixedDeltaTime);
		}

		/// <summary>
		/// One step of the simulation. FixedUpdate is the usual caller; a test or a fast-forward can call it
		/// directly. Several steps can run before Unity destroys anything (at 2x and 3x, and at 1x on a slow
		/// frame), so an Entity that left the field is dropped from the registry here, on the step it left,
		/// rather than whenever its GameObject goes: otherwise the outcome would depend on the frame rate.
		/// </summary>
		public static void Step(float dt)
		{
			BeforeStep?.Invoke();
			foreach (IEntity entity in EntityManager.GetAllEntities())
			{
				if (!entity.HasLeftField) entity.Tick(dt);
			}
			OnTick.Invoke(dt);
			EntityManager.ForgetLeavers();
			Elapsed += dt;
		}
	}
}
