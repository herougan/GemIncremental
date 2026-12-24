using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	// Tricks of pace. All of them work through Unit.Haste, so a slow from a gem still bites on top.

	/// <summary>Quick off the mark, then an ordinary walk.</summary>
	public sealed class Sprint : EnemyBehaviour
	{
		public override void Begin() => Unit.Haste.Set("sprint", Arg("factor"), Arg("seconds"));
	}

	/// <summary>Darts forward every so often.</summary>
	public sealed class Bursts : EnemyBehaviour
	{
		Clock clock;
		public override void Begin() => clock = Spread(Arg("every"));
		public override void Tick(float dt)
		{
			if (clock.Rings(dt, Arg("every"))) Unit.Haste.Set("burst", Arg("factor"), Arg("seconds"));
		}
	}

	/// <summary>Paws the ground, then runs, and nothing slows it while it does.</summary>
	public sealed class Charge : EnemyBehaviour
	{
		Clock clock;
		float windup, running;
		public override void Begin() => clock.Start(Arg("every"));

		public override void Tick(float dt)
		{
			if (running > 0f)
			{
				if ((running -= dt) <= 0f) Unit.Body.Unstoppable = false;
			}
			else if (windup > 0f)
			{
				if ((windup -= dt) > 0f) return;
				running = Arg("seconds");
				Unit.Haste.Set("charge", Arg("factor"), running);
				Unit.Body.Unstoppable = true;
				Unit.Signal(EnemySignals.Charge, running);
			}
			else if (clock.Rings(dt, Arg("every")))
			{
				windup = Arg("windup");
				Unit.Body.HaltFor(windup);
				Unit.Signal(EnemySignals.Windup, windup);
			}
		}
	}

	/// <summary>Sits, then covers ground in one bound.</summary>
	public sealed class Hop : EnemyBehaviour
	{
		float left;
		bool airborne;
		public override void Begin()
		{
			left = Arg("rest") * ((Unit.Seed & 7) / 8f);
			Unit.Haste.Set("hop", 0f);
		}

		public override void Tick(float dt)
		{
			if ((left -= dt) > 0f) return;
			airborne = !airborne;
			left += airborne ? Arg("air") : Arg("rest");
			Unit.Haste.Set("hop", airborne ? Arg("factor") : 0f);
			if (airborne) Unit.Look?.Bound(Arg("air"));
		}
	}

	/// <summary>Picks up speed for as long as nothing slows it.</summary>
	public sealed class Roll : EnemyBehaviour
	{
		float factor = 1f;
		public override void Tick(float dt)
		{
			bool held = Unit.Body.Halted || Unit.Stat(StatType.Speed) < 0.75 * (double)Unit.Monster.StatBlock.GetBase(StatType.Speed);
			factor = held ? 1f : Mathf.Min(Arg("most"), factor + Arg("gain") * dt);
			Unit.Haste.Set("roll", factor);
		}
	}

	/// <summary>Faster for every one of its own kind close by.</summary>
	public sealed class Pack : EnemyBehaviour
	{
		const float Every = 0.4f;
		Clock clock;
		public override void Begin() => clock = Spread(Every);

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			int others = 0;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) if (ally.Def == Unit.Def) others++;
			Unit.Haste.Set("pack", Mathf.Min(Arg("most"), 1f + others * Arg("each")));
		}
	}

	public sealed class Zigzag : EnemyBehaviour
	{
		public override void Tick(float dt) => Unit.Body.Sway = Arg("width") * (float)System.Math.Sin(Unit.Age * 2 * System.Math.PI / Arg("seconds") + Unit.Seed);
	}

	/// <summary>Gone from here, there a little further on.</summary>
	public sealed class Blink : EnemyBehaviour
	{
		Clock clock;
		public override void Begin() => clock = Spread(Arg("every"));
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			EnemyFx.Puff(Unit.Position, EnemyFx.Violet);
			Unit.Body.Leap(Arg("tiles"));
			Unit.Signal(EnemySignals.Leap);
		}
	}

	/// <summary>One surprise: a long jump ahead once it has been hurt enough.</summary>
	public sealed class LeapOnce : EnemyBehaviour
	{
		bool sprung;
		public override void Tick(float dt)
		{
			if (sprung || Unit.HealthFraction > Arg("below")) return;
			sprung = true;
			EnemyFx.Puff(Unit.Position, EnemyFx.Yellow);
			Unit.Body.Leap(Arg("tiles"));
			Unit.Signal(EnemySignals.Leap);
		}
	}

	/// <summary>Bolts the first time it's hit.</summary>
	public sealed class Startle : EnemyBehaviour
	{
		bool startled;
		public override void Hit(Damage damage)
		{
			if (startled) return;
			startled = true;
			Unit.Haste.Set("startle", Arg("factor"), Arg("seconds"));
		}
	}

	/// <summary>Comes off every rock it passes faster than it went in.</summary>
	public sealed class Grind : EnemyBehaviour
	{
		const float Every = 0.15f;
		static readonly Vector2Int[] sides = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
		Clock clock;

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every) || Game.Board == null || Game.Board.RocksPlaced == 0) return;
			Vector2Int here = Game.Board.WorldToTile(Unit.Position);
			for (int i = 0; i < sides.Length; i++)
			{
				if (!Game.Board.HasRock(here + sides[i])) continue;
				if (!Unit.Haste.Has("grind")) EnemyFx.Puff(Game.Board.TileToWorld(here + sides[i]), EnemyFx.Yellow);
				Unit.Haste.Set("grind", Arg("factor"), Arg("seconds"));
				return;
			}
		}
	}
}
