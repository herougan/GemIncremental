using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	// Tricks for staying alive.

	/// <summary>Regularly out of reach for a moment: underground, or out of phase.</summary>
	public sealed class Vanish : EnemyBehaviour
	{
		readonly EnemyPose pose;
		readonly string signal;
		Clock clock;
		public Vanish(EnemyPose pose, string signal) { this.pose = pose; this.signal = signal; }

		public override void Begin() => clock = Spread(Arg("every"));
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			Unit.GoAway(Arg("seconds"));
			Unit.Look?.Hold(pose, Arg("seconds"));
			Unit.Signal(signal, Arg("seconds"));
		}
	}

	/// <summary>Gems only notice it once it's close to one of them. Then all of them see it.</summary>
	public sealed class Unseen : EnemyBehaviour
	{
		const float Every = 0.2f;
		Clock clock;
		public override void Begin() => Look();
		public override void Tick(float dt)
		{
			if (clock.Rings(dt, Every)) Look();
		}

		void Look()
		{
			if (!EnemyField.AnyTowerWithin(Unit.Position, Arg("within"))) Unit.TakeCover(Every * 1.5f, rests: false);
		}
	}

	/// <summary>Easy to overlook: gems only aim at it when nothing else is in range.</summary>
	public sealed class Overlooked : EnemyBehaviour
	{
		public override void Begin() => Unit.Monster.TargetedLast = true;
	}

	/// <summary>Several thin shields, one inside the other. A hit takes off one at most, however hard it is.</summary>
	public sealed class Layers : EnemyBehaviour
	{
		int left;
		double layer; // what's left of the outermost, as a share of a full one

		public override void Begin()
		{
			left = Count("count");
			layer = 1;
		}

		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (left <= 0) return incoming;
			layer -= ddouble.Ratio(incoming, Unit.MaxHealth) / Spec["share"];
			if (layer <= 0)
			{
				left--;
				layer = 1;
				Unit.Look?.Flash(EnemyFx.White);
			}
			return 0;
		}

		public int Left => left;
		public override double ExtraShield => left <= 0 ? 0 : (left - 1 + layer) * Spec["share"];
	}

	/// <summary>Built in segments: no single hit does more than finish the one it's on.</summary>
	public sealed class Segments : EnemyBehaviour
	{
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			double size = 1.0 / Count("count");
			double health = Unit.HealthFraction, left = health % size;
			if (left < 1e-6) left = size; // exactly on a joint: the next whole segment
			return health - left < 1e-6 ? incoming : ddouble.Min(incoming, Unit.MaxHealth * left); // the last one can be finished off
		}
	}

	/// <summary>A shield carried in front: shots that come from ahead mostly stop there, shots from behind don't.</summary>
	public sealed class FrontShield : EnemyBehaviour
	{
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			Transform attacker = damage.Attacker == null || !isHit ? null : EntityManager.GetTransform(damage.Attacker);
			if (attacker == null) return incoming;
			Vector3 toAttacker = attacker.position - Unit.Position, heading = Unit.Body.Heading;
			bool fromAhead = toAttacker.x * heading.x + toAttacker.z * heading.z > 0f;
			return fromAhead ? incoming * (1 - Spec["share"]) : incoming;
		}
	}

	/// <summary>Curls up now and then: everything bounces off until it uncurls.</summary>
	public sealed class Deflect : EnemyBehaviour
	{
		Clock clock;
		float curled;
		public override void Begin() => clock = Spread(Arg("every"));

		public override void Tick(float dt)
		{
			if (curled > 0f) curled -= dt;
			if (!clock.Rings(dt, Arg("every"))) return;
			curled = Arg("seconds");
			Unit.Look?.Hold(EnemyPose.Curled, curled);
			Unit.Signal(EnemySignals.Block, curled);
		}

		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (curled <= 0f || !isHit) return incoming;
			damage.Evade();
			return 0;
		}
	}

	/// <summary>Stops every Nth hit dead.</summary>
	public sealed class Block : EnemyBehaviour
	{
		int hits;
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (!isHit || ++hits % Count("every") != 0) return incoming;
			damage.Evade();
			Unit.Look?.Flash(EnemyFx.White);
			return 0;
		}
	}

	/// <summary>Every hit that lands leaves it a little better armoured.</summary>
	public sealed class Gild : EnemyBehaviour
	{
		double armour;
		public override void Hit(Damage damage)
		{
			if (armour >= Spec["most"]) return;
			armour = System.Math.Min(Spec["most"], armour + Spec["each"]);
			Unit.Modify("gild", StatType.Defence, MathOperation.Add, armour);
			Unit.Modify("gild", StatType.MagicResist, MathOperation.Add, armour);
		}
	}

	/// <summary>Every hit that lands makes it faster.</summary>
	public sealed class Rage : EnemyBehaviour
	{
		float rage;
		public override void Hit(Damage damage)
		{
			if (rage >= Arg("most")) return;
			rage = Mathf.Min(Arg("most"), rage + Arg("each"));
			Unit.Haste.Set("rage", 1f + rage);
			Unit.Look?.Tint(EnemyFx.Red, rage / Arg("most") * 0.6f);
		}
	}

	/// <summary>Hurt it enough and it puffs up: slower, and much harder to hurt.</summary>
	public sealed class Inflate : EnemyBehaviour
	{
		bool inflated;
		public override void Tick(float dt)
		{
			if (inflated || Unit.HealthFraction > Spec["below"]) return;
			inflated = true;
			Unit.Modify("inflate", StatType.Defence, MathOperation.Add, Spec["armour"]);
			Unit.Modify("inflate", StatType.MagicResist, MathOperation.Add, Spec["armour"]);
			Unit.Haste.Set("inflate", Arg("factor"));
			Unit.Look?.Resize(1.35f);
		}
	}

	/// <summary>Its shell comes off when it's hurt enough: soft from then on, but quicker without the weight.</summary>
	public sealed class Crack : EnemyBehaviour
	{
		bool cracked;
		public override void Tick(float dt)
		{
			if (cracked || Unit.HealthFraction > Spec["below"]) return;
			cracked = true;
			Unit.Modify("crack", StatType.Defence, MathOperation.Multiply, Spec["keep"]);
			Unit.Modify("crack", StatType.MagicResist, MathOperation.Multiply, Spec["keep"]);
			Unit.Haste.Set("crack", Arg("factor"));
			Unit.Look?.Flash(EnemyFx.White);
			EnemyFx.Puff(Unit.Position, EnemyFx.Orange);
			Unit.Signal(EnemySignals.Phase);
		}
	}

	/// <summary>Freezes on the spot while it's being shot, and is hard as china while it does. Only for so long in all, or a gem that can't kill it could hold a wave for ever.</summary>
	public sealed class Porcelain : EnemyBehaviour
	{
		float nerve;
		public override void Begin() => nerve = Arg("nerve");

		public override void Tick(float dt)
		{
			if (Unit.Body.Halted) nerve -= dt;
		}

		public override void Hit(Damage damage)
		{
			if (nerve <= 0f) return;
			Unit.Body.HaltFor(Arg("seconds"));
			Unit.DamageTaken.Set("porcelain", 1f - Arg("guard"), Arg("seconds"));
		}
	}

	/// <summary>Leave it alone for a moment and it puts itself back together.</summary>
	public sealed class Rebuild : EnemyBehaviour
	{
		const float Every = 0.25f;
		Clock clock;
		public override void Tick(float dt)
		{
			if (clock.Rings(dt, Every) && Unit.SinceHit >= Arg("after")) Unit.Heal(Unit.MaxHealth * (Spec["share"] * Every));
		}
	}

	/// <summary>Falls, lies there out of reach, and gets up again. Once.</summary>
	public sealed class Revive : EnemyBehaviour
	{
		bool used;
		public override bool RefuseDeath()
		{
			if (used) return false;
			used = true;
			Unit.Heal(Unit.MaxHealth * Spec["health"]);
			Unit.GoAway(Arg("seconds"));
			Unit.Body.HaltFor(Arg("seconds"));
			Unit.Look?.Hold(EnemyPose.Heap, Arg("seconds"));
			Unit.Signal(EnemySignals.Revive, Arg("seconds"));
			return true;
		}
	}

	/// <summary>The first hit from each gem goes straight through it.</summary>
	public sealed class FirstHit : EnemyBehaviour
	{
		readonly HashSet<IEntity> met = new();
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (!isHit || damage.Attacker == null || !met.Add(damage.Attacker)) return incoming;
			damage.Evade();
			return 0;
		}
	}

	/// <summary>Weak to one element at a time, and every few seconds to a different one. It wears the colour it's weak to.</summary>
	public sealed class Shift : EnemyBehaviour
	{
		ElementType[] cycle;
		int at;
		Clock clock;

		public override void Begin()
		{
			cycle = Spec.Elements("cycle");
			at = (Unit.Seed & 0xFFFF) % cycle.Length;
			clock.Start(Arg("every"));
			Unit.Weakness = new Dictionary<ElementType, double>();
			Become();
		}

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			at = (at + 1) % cycle.Length;
			Become();
		}

		void Become()
		{
			for (int i = 0; i < cycle.Length; i++) Unit.Weakness[cycle[i]] = i == at ? Spec["weak"] : Spec["strong"];
			Unit.Look?.Tint(EnemyFx.ColourOf(cycle[at]), 0.6f);
		}

		public ElementType WeakTo => cycle[at];
	}

	/// <summary>Gets used to whatever has been hurting it most.</summary>
	public sealed class Adapt : EnemyBehaviour
	{
		static readonly int elements = System.Enum.GetValues(typeof(ElementType)).Length;
		readonly double[] taken = new double[elements];
		Clock clock;

		public ElementType UsedTo { get; private set; } = ElementType.None;

		public override void Begin() => clock.Start(Arg("every"));

		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			taken[(int)damage.Element] += ddouble.Ratio(incoming, Unit.MaxHealth);
			return damage.Element == UsedTo && UsedTo != ElementType.None ? incoming * (1 - Spec["resist"]) : incoming;
		}

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			int most = 0;
			for (int i = 1; i < elements; i++) if (taken[i] > taken[most] || most == 0) most = i;
			if (taken[most] > 0)
			{
				UsedTo = (ElementType)most;
				Unit.Look?.Tint(EnemyFx.ColourOf(UsedTo), 0.5f);
			}
			System.Array.Clear(taken, 0, elements);
		}
	}

	/// <summary>Takes on the element that last hit it and shrugs off more of the same.</summary>
	public sealed class Mirror : EnemyBehaviour
	{
		ElementType last = ElementType.None;
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (damage.Element == ElementType.None) return incoming;
			if (damage.Element == last) return incoming * Spec["take"];
			if (!isHit) return incoming;
			last = damage.Element;
			Unit.Look?.Tint(EnemyFx.ColourOf(last), 0.5f);
			return incoming;
		}
	}

	/// <summary>One element heals it instead of hurting it.</summary>
	public sealed class Drink : EnemyBehaviour
	{
		ElementType element;
		public override void Begin() => element = Spec.Elements("element")[0];
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (damage.Element != element) return incoming;
			// Never more than a sip a hit, or one strong gem of the wrong colour makes it immortal.
			Unit.Heal(ddouble.Min(incoming * Spec["share"], Unit.MaxHealth * Spec["sip"]));
			damage.Evade();
			return 0;
		}
	}

	/// <summary>Several heads, each a share of its Health and each shrugging off its own element. The head in front is the one that counts.</summary>
	public sealed class Heads : EnemyBehaviour
	{
		ElementType[] heads;
		int front = -1;
		public ElementType Front => heads[Mathf.Max(0, front)];

		public override void Begin()
		{
			heads = Spec.Elements("cycle");
			Turn();
		}

		public override void Tick(float dt) => Turn();

		void Turn()
		{
			int now = System.Math.Min(heads.Length - 1, (int)((1 - Unit.HealthFraction) * heads.Length));
			if (now <= front) return;
			front = now;
			Unit.Look?.Tint(EnemyFx.ColourOf(heads[front]), 0.45f);
			if (front > 0) Unit.Signal(EnemySignals.Phase);
		}

		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit) => damage.Element == Front ? incoming * (1 - Spec["resist"]) : incoming;
	}
}
