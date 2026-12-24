using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Monster;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	// Tricks one enemy does for the others.

	/// <summary>Stops to chant, and heals everyone else around when it's done. A hard enough hit breaks it off.</summary>
	public sealed class Chant : EnemyBehaviour
	{
		Clock clock;
		float chanting;
		public bool Chanting => chanting > 0f;
		public override void Begin() => clock = Spread(Arg("every"));

		public override void Tick(float dt)
		{
			if (chanting > 0f)
			{
				if ((chanting -= dt) > 0f) return;
				foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) ally.Heal(ally.MaxHealth * Spec["heal"]);
				EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Green, 0.6f);
				Unit.Signal(EnemySignals.Heal);
			}
			else if (clock.Rings(dt, Arg("every")))
			{
				chanting = Arg("seconds");
				Unit.Body.HaltFor(chanting);
				Unit.Look?.Hold(EnemyPose.Casting, chanting);
				Unit.Signal(EnemySignals.Windup, chanting);
			}
		}

		public override void Hit(Damage damage)
		{
			if (chanting > 0f && damage.FinalValue >= Unit.MaxHealth * Spec["breaks"]) chanting = 0f;
		}
	}

	/// <summary>A steady trickle of health for everyone else close by. Two of them don't heal twice as fast.</summary>
	public sealed class Mend : EnemyBehaviour
	{
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) ally.Mended(Spec["share"], Every * 1.5f);
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Green, Every);
		}
		const float Every = 0.5f;
		Clock clock;
	}

	/// <summary>Hands out shields to those who have none, up to so many at a time.</summary>
	public sealed class Bless : EnemyBehaviour
	{
		Clock clock;
		public override void Begin() => clock.Start(1.5f);

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			int given = 0;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit))
			{
				if (given >= Count("count")) break;
				if (ally.ShieldLeft > 0 || ally.IsBoss) continue;
				ally.GiveShield(ally.MaxHealth * Spec["share"]);
				ally.Look?.Flash(EnemyFx.Cyan);
				given++;
			}
			if (given == 0) return;
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Cyan, 0.5f);
			Unit.Signal(EnemySignals.Shield);
		}
	}

	/// <summary>Everyone else under its bubble takes less.</summary>
	public sealed class Bubble : EnemyBehaviour
	{
		const float Every = 0.25f;
		Clock clock;
		int beat;
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) ally.DamageTaken.Set("bubble", 1f - Arg("guard"), Every * 1.5f);
			if (beat++ % 4 == 0) EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Cyan, Every * 4);
		}
	}

	/// <summary>While one of these is anywhere on the field, everyone who isn't one is faster and tougher.</summary>
	public sealed class Rally : EnemyBehaviour
	{
		const float Every = 0.5f;
		Clock clock;
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			for (int i = 0; i < EnemyField.Units.Count; i++)
			{
				EnemyUnit ally = EnemyField.Units[i];
				if (ally.HasLeft || ally.Def == Unit.Def) continue;
				ally.Haste.Set("rally", Arg("factor"), Every * 1.5f);
				ally.DamageTaken.Set("rally", 1f - Arg("guard"), Every * 1.5f);
			}
		}
	}

	/// <summary>Whatever is done to one of them near her, the worst-off of the others gets part of it back as health.</summary>
	public sealed class BloodBond : EnemyBehaviour
	{
		const float Every = 0.25f;
		Clock clock;
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) ally.BindBlood(Spec["share"], Arg("radius"), Every * 1.5f);
		}
	}

	/// <summary>Catches the first of the others to fall near it and sets it back on its feet. Once.</summary>
	public sealed class RaiseAlly : EnemyBehaviour
	{
		bool used;
		public override bool Raise(EnemyUnit fallen)
		{
			if (used || EnemyUnit.FlatDistance(fallen.Position, Unit.Position) > Arg("radius")) return false;
			used = true;
			fallen.Heal(fallen.MaxHealth * Spec["health"]);
			fallen.Look?.Flash(EnemyFx.White);
			EnemyFx.Ring(fallen.Position, 0.8f, EnemyFx.White, 0.6f);
			Unit.Signal(EnemySignals.Revive);
			return true;
		}
	}

	/// <summary>Angrier for each of its own kind that dies near it.</summary>
	public sealed class Grief : EnemyBehaviour
	{
		int seen;
		public override void AllyDied(EnemyUnit ally)
		{
			if (ally.Def != Unit.Def || seen >= Count("most") || EnemyUnit.FlatDistance(ally.Position, Unit.Position) > Arg("radius")) return;
			seen++;
			Unit.Haste.Set("grief", 1f + seen * Arg("haste"));
			Unit.DamageTaken.Set("grief", Mathf.Pow(1f - Arg("guard"), seen));
			Unit.Look?.Tint(EnemyFx.Red, 0.5f * seen / Count("most"));
			Unit.Signal(EnemySignals.Rage);
		}
	}

	/// <summary>Takes in part of whoever falls close to it, and grows.</summary>
	public sealed class Devour : EnemyBehaviour
	{
		ddouble room;
		public override void Begin() => room = Unit.MaxHealth * Spec["most"];

		public override void AllyDied(EnemyUnit ally)
		{
			if (room <= 0 || EnemyUnit.FlatDistance(ally.Position, Unit.Position) > Arg("radius")) return;
			ddouble meal = ddouble.Min(room, ally.MaxHealth * Spec["share"]);
			room -= meal;
			Unit.Grow(meal);
			Unit.Look?.Resize(1.06f);
		}
	}

	/// <summary>Two that touch become one, with everything both of them had.</summary>
	public sealed class Merge : EnemyBehaviour
	{
		const float Every = 0.3f;
		Clock clock;
		int bodies = 1;
		public int Bodies => bodies;
		public override void Begin() => clock = Spread(Arg("after"));

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit))
			{
				if (ally.Def != Unit.Def || ally.Away) continue;
				Merge other = ally.Find<Merge>();
				if (other == null || other.bodies + bodies > Count("most")) continue;
				Absorb(ally, other);
				return;
			}
		}

		void Absorb(EnemyUnit ally, Merge other)
		{
			ddouble missing = ally.MaxHealth - ally.Health;
			Unit.Grow(ally.MaxHealth);
			Unit.Monster.StatBlock.Health.Current = Unit.Health - missing;
			EnemyFactory.AddTo(Unit.Monster, StatType.Reward, ally.Monster.GetStat(StatType.Reward));
			EnemyFactory.AddTo(Unit.Monster, StatType.Attack, ally.Monster.GetStat(StatType.Attack));
			bodies += other.bodies;
			Unit.Look?.Resize(1.18f);
			EnemyFx.Puff(Unit.Position, EnemyFx.White);
			EntityManager.Despawn(ally.Monster); // neither killed nor leaked: its gold and its bite live on in this one
		}
	}

	/// <summary>Whoever is closest takes the hit for him, for as long as someone is.</summary>
	public sealed class Guarded : EnemyBehaviour
	{
		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (!isHit) return incoming; // nobody can step in front of a poison
			EnemyUnit guard = null;
			float nearest = Arg("radius");
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, nearest, Unit))
			{
				float distance = EnemyUnit.FlatDistance(ally.Position, Unit.Position);
				if (ally.Away || ally.IsBoss || ally.Def == Unit.Def || distance > nearest) continue;
				nearest = distance;
				guard = ally;
			}
			if (guard == null) return incoming;
			damage.Evade();
			guard.Look?.Flash(EnemyFx.White);
			guard.Monster.Hurt(incoming);
			return 0;
		}
	}

	/// <summary>Goes off like a firework when it dies, and everyone near takes off with it.</summary>
	public sealed class Popcorn : EnemyBehaviour
	{
		public override void Died()
		{
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit)) ally.Haste.Set("popcorn", Arg("factor"), Arg("seconds"));
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Yellow, 0.5f);
			Unit.Signal(EnemySignals.Cloud);
		}
	}

	/// <summary>A smoke bomb: nobody inside can be aimed at until it clears.</summary>
	public sealed class Smoke : EnemyBehaviour
	{
		Clock clock;
		public override void Begin() => clock.Start(Arg("first") * (1f + 0.5f * (Unit.Seed & 3)));
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"))) if (!ally.IsBoss) ally.TakeCover(Arg("seconds"));
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Grey, Arg("seconds"));
			Unit.Signal(EnemySignals.Smoke, Arg("seconds"));
		}
	}

	/// <summary>So big that nobody just behind it can be aimed at.</summary>
	public sealed class HideOthers : EnemyBehaviour
	{
		const float Every = 0.2f;
		Clock clock;
		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Every)) return;
			float here = Unit.Body.RemainingDistance;
			foreach (EnemyUnit ally in EnemyField.Near(Unit.Position, Arg("radius"), Unit))
			{
				// Two of these never hide each other: something has to be left to shoot at.
				if (ally.Body.RemainingDistance >= here && !ally.IsBoss && ally.Find<HideOthers>() == null) ally.TakeCover(Every * 1.5f, rests: false);
			}
		}
	}

	/// <summary>If it gets through, it takes gold with it: so many times what killing it would have paid, and never more than there is.</summary>
	public sealed class Steal : EnemyBehaviour
	{
		public override void Leaked()
		{
			if (Game.Wallet == null) return;
			ddouble loot = ddouble.Min(Game.Wallet.Get(CurrencyKind.Gold), Unit.Monster.GetStat(StatType.Reward) * Spec["times"]);
			if (loot > 0 && Game.Wallet.TrySpend(CurrencyKind.Gold, loot)) Unit.Signal(EnemySignals.Steal);
		}
	}
}
