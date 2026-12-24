using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Tower;
using UnityEngine;

namespace GemTD
{
	// Tricks played on gems. TowerHexes holds all of them to the limits in Balance.

	/// <summary>Prickly: a gem that hits it attacks slower for a moment.</summary>
	public sealed class Thorns : EnemyBehaviour
	{
		public override void Hit(Damage damage)
		{
			if (damage.Attacker is Tower tower) TowerHexes.Slow(tower, Spec["slow"], Arg("seconds"));
		}
	}

	/// <summary>Now and then answers the gem that hit it last.</summary>
	public sealed class Spit : EnemyBehaviour
	{
		Clock clock;
		Tower last;
		public override void Begin() => clock = Spread(Arg("every"));
		public override void Hit(Damage damage)
		{
			if (damage.Attacker is Tower tower) last = tower;
		}
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every")) || last == null) return;
			TowerHexes.Slow(last, Spec["slow"], Arg("seconds"));
			Transform at = EntityManager.GetTransform(last);
			if (at != null) EnemyFx.Puff(at.position, EnemyFx.Green);
			last = null;
		}
	}

	/// <summary>Gems close to it see less far, or attack slower, for as long as it stays close.</summary>
	public sealed class TowerAura : EnemyBehaviour
	{
		const float Every = 0.25f;
		Clock clock;
		int beat;
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			double range = Spec.Or("range", 0), slow = Spec.Or("slow", 0);
			if (range > 0) TowerHexes.ShortenNear(Unit.Position, Arg("radius"), range, Every * 1.5f);
			if (slow > 0) TowerHexes.SlowNear(Unit.Position, Arg("radius"), slow, Every * 1.5f);
			if (beat++ % 4 == 0) EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Pink, Every * 4);
		}
	}

	/// <summary>Leaves a cloud where it dies: gems in it see less far until it settles.</summary>
	public sealed class Cloud : EnemyBehaviour
	{
		public override void Died()
		{
			TowerHexes.ShortenNear(Unit.Position, Arg("radius"), Spec["range"], Arg("seconds"));
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Grey, Arg("seconds"));
			Unit.Signal(EnemySignals.Cloud, Arg("seconds"));
		}
	}

	/// <summary>
	/// A shot at a gem that everyone can see coming: the spot is marked first, and it's the spot that gets
	/// hit, not the gem. Move the gem, or kill the shooter, and nothing happens.
	/// </summary>
	public sealed class MarkedShot
	{
		readonly EnemyUnit unit;
		Vector3 spot;
		float left, radius, seconds;

		public MarkedShot(EnemyUnit unit) => this.unit = unit;
		public bool Active => left > 0f;

		public void Aim(Vector3 at, float windup, float radius, float seconds)
		{
			spot = at;
			left = windup;
			this.radius = radius;
			this.seconds = seconds;
			EnemyFx.Mark(at, radius, windup);
			GameEvents.RaiseEnemySignal(unit.Def, EnemySignals.Windup, at, windup);
		}

		/// <summary>True on the step it goes off.</summary>
		public bool Tick(float dt)
		{
			if (left <= 0f || (left -= dt) > 0f) return false;
			if (TowerHexes.DisableNear(spot, radius, seconds)) GameEvents.RaiseEnemySignal(unit.Def, EnemySignals.Disable, spot, seconds);
			EnemyFx.Puff(spot, EnemyFx.Orange);
			return true;
		}
	}

	/// <summary>Picks the closest gem within reach, marks it, and knocks it out for a moment. Snipers, grenadiers and rocket bushes are all this with different numbers.</summary>
	public sealed class AimedShot : EnemyBehaviour
	{
		Clock clock;
		MarkedShot shot;
		int shots;

		public override void Begin()
		{
			shot = new MarkedShot(Unit);
			clock = Spread(Arg("every"));
		}

		/// <summary>With nothing to shoot at it keeps looking, rather than sitting out a whole turn.</summary>
		public const float LookAgain = 0.5f;

		public override void Tick(float dt)
		{
			if (shot.Tick(dt) || shot.Active || !clock.Rings(dt, Arg("every"))) return;

			Tower target = EnemyField.NearestTower(Unit.Position, Arg("reach"));
			if (target == null)
			{
				clock.Start(LookAgain);
				return;
			}

			int backfire = (int)Spec.Or("backfire", 0);
			if (backfire > 0 && ++shots % backfire == 0)
			{
				Unit.Body.HaltFor(Arg("windup") + Arg("seconds"));
				Unit.Look?.Flash(EnemyFx.White);
				EnemyFx.Puff(Unit.Position, EnemyFx.White);
				return;
			}

			float windup = Arg("windup");
			shot.Aim(EntityManager.GetTransform(target).position, windup, Balance.MarkRadius, Arg("seconds"));
			if (Spec.Or("halts", 0) > 0) Unit.Body.HaltFor(windup);
			if (Spec.Or("hides", 0) > 0) Unit.TakeCover(windup, rests: false);
		}
	}

	/// <summary>The ground around it glows, then wells up: gems there attack slower for a while, and the others get hot feet.</summary>
	public sealed class Lava : EnemyBehaviour
	{
		Clock clock;
		float rising;
		Vector3 at;
		public override void Begin() => clock.Start(Arg("every") * 0.5f);

		public override void Tick(float dt)
		{
			if (rising > 0f)
			{
				if ((rising -= dt) > 0f) return;
				TowerHexes.SlowNear(at, Arg("radius"), Spec["slow"], Arg("seconds"));
				foreach (EnemyUnit ally in EnemyField.Near(at, Arg("radius"))) ally.Haste.Set("lava", Arg("factor"), Arg("seconds"));
				EnemyFx.Ring(at, Arg("radius"), EnemyFx.Orange, Arg("seconds"));
			}
			else if (clock.Rings(dt, Arg("every")))
			{
				rising = Arg("windup");
				at = Unit.Position;
				EnemyFx.Mark(at, Arg("radius"), rising);
				Unit.Signal(EnemySignals.Windup, rising);
			}
		}
	}
}
