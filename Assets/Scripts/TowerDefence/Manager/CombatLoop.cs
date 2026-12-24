using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Projectile;

namespace TowerDefence.Manager
{
	/// <summary>
	/// Everything that shoots, on the simulation's clock: look at where the Monsters are, let every Tower
	/// have its turn, then move every shot. One subscriber to TickManager rather than one per object, so
	/// the order is always the same - and with it the outcome, at any speed and frame rate.
	/// </summary>
	public static class CombatLoop
	{
		static readonly List<TowerController> towers = new();
		static readonly List<ProjectileController> shots = new();

		static CombatLoop() => TickManager.OnTick += Step;

		/// <summary>Every Tower on the field.</summary>
		public static IReadOnlyList<TowerController> Towers => towers;

		public static void Add(TowerController tower) => towers.Add(tower);
		public static void Remove(TowerController tower) => towers.Remove(tower);

		/// <summary>It leaves by itself once it has landed.</summary>
		public static void Add(ProjectileController shot) => shots.Add(shot);
		public static void Remove(ProjectileController shot) => shots.Remove(shot);

		/// <summary>Shots in the air.</summary>
		public static int ShotCount => shots.Count;

		static void Step(float dt)
		{
			Battlefield.Refresh();
			for (int i = 0; i < towers.Count; i++) towers[i].Step(dt);

			int flying = shots.Count; // One launched by another landing starts on the next step.
			for (int i = 0; i < flying && i < shots.Count; i++) shots[i].Step(dt);

			// Only now, so a shot that lands can't be handed out again while it's still in the list.
			int kept = 0;
			for (int i = 0; i < shots.Count; i++)
			{
				if (shots[i].IsFlying) shots[kept++] = shots[i];
				else shots[i].Retire();
			}
			shots.RemoveRange(kept, shots.Count - kept);
		}
	}
}
