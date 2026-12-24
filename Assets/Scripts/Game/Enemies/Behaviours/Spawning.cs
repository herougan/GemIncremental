using TowerDefence.Entity;
using Util.Maths;

namespace GemTD
{
	// Tricks that put more bodies on the road. What they leave carries no gold of its own: the price of an
	// enemy is paid once, when the one that came with the wave dies, so nothing here can be farmed.

	/// <summary>Falls apart into smaller copies of itself.</summary>
	public sealed class Split : EnemyBehaviour
	{
		public override void Died()
		{
			for (int i = 0; i < Count("count"); i++) Call(Unit.Def, Spec["health"], Arg("size"), i * 0.25f);
			Unit.Signal(EnemySignals.Hatch);
		}
	}

	/// <summary>Something else climbs out of it when it dies.</summary>
	public sealed class Hatch : EnemyBehaviour
	{
		public override void Died()
		{
			EnemyDef who = EnemyLibrary.Get(Spec.Text("who"));
			for (int i = 0; i < Count("count"); i++)
			{
				EnemyUnit out_ = Call(who, Spec["health"], Arg("size"), i * 0.25f);
				float haste = (float)Spec.Or("factor", 1);
				if (haste != 1f) out_.Haste.Set("hatch", haste);
			}
			Unit.Signal(EnemySignals.Hatch);
		}
	}

	/// <summary>Drops a small one behind it every few steps, until it runs out.</summary>
	public sealed class Drop : EnemyBehaviour
	{
		Clock clock;
		int dropped;
		public override void Begin() => clock = Spread(Arg("every"));
		public override void Tick(float dt)
		{
			if (dropped >= Count("most") || !clock.Rings(dt, Arg("every"))) return;
			dropped++;
			Call(Unit.Def, Spec["health"], Arg("size"), 0.4f);
		}
	}

	/// <summary>Loses a segment each time it's hurt enough, and the segment keeps walking.</summary>
	public sealed class Shed : EnemyBehaviour
	{
		int shed;
		public override void Tick(float dt)
		{
			int count = Count("count");
			while (shed < count && Unit.HealthFraction <= 1.0 - (shed + 1.0) / (count + 1))
			{
				shed++;
				Call(Unit.Def, Spec["health"], Arg("size"), 0.2f * shed);
				Unit.Signal(EnemySignals.Hatch);
			}
		}
	}

	/// <summary>Arrives with a poorer copy of itself at its heels.</summary>
	public sealed class Twin : EnemyBehaviour
	{
		public override void Begin() => Call(Unit.Def, Spec["health"], Arg("size"), 0.35f);
	}

	/// <summary>Two bodies on one life: what hurts either hurts both, and they fall together.</summary>
	public sealed class Linked : EnemyBehaviour
	{
		EnemyUnit other;
		Linked otherLink;
		ddouble shared; // Health both had when last compared

		public override void Begin()
		{
			if (other != null) return; // this is the second body
			EnemyUnit twin = Call(Unit.Def, 1, 1f, 0.35f);
			otherLink = new Linked();
			otherLink.Attach(twin, Spec);
			otherLink.other = Unit;
			otherLink.otherLink = this;
			other = twin;
			shared = otherLink.shared = Unit.Health;
			twin.Add(otherLink);
		}

		public override void Tick(float dt)
		{
			if (other == null || other.HasLeft) return;
			ddouble left = Unit.Health + other.Health - shared;
			if (left == shared) return;
			if (left <= 0)
			{
				Unit.Monster.Die(); // takes the other with it, see AllyDied
				return;
			}
			Unit.Monster.StatBlock.Health.Current = other.Monster.StatBlock.Health.Current = shared = otherLink.shared = ddouble.Min(left, Unit.MaxHealth);
		}

		public override void AllyDied(EnemyUnit ally)
		{
			if (ally == other) Unit.Monster.Die();
		}
	}
}
