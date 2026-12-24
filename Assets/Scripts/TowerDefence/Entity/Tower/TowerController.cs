using System.Linq;
using TowerDefence.Context;
using TowerDefence.Entity.Skills.ActionHandler;
using TowerDefence.Entity.Skills.Effects;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;

namespace TowerDefence.Entity.Tower
{
	/// <summary>
	/// The Unity-side wrapper for a Tower (see EntityController) - AND its targeting/attack timing loop.
	///
	/// An attack is charged up at AttackSpeed, on the simulation's steps (see CombatLoop). It's a charge
	/// rather than a countdown so that a change of AttackSpeed counts from the moment it happens: an aura,
	/// a slow or a level speeds up or slows down the attack already on its way, and never resets it. Once
	/// charged with nothing in range it stays ready, so the next Monster to walk in is shot at once.
	///
	/// How the attack is delivered is Tower.Weapon's business. A Tower without one (built from a plain
	/// TowerPlan) uses the first ProjectileAction among its Skills, through EffectController directly:
	/// there's no TriggerType that means "the attack timer just rang and picked a target," and OnAttack is
	/// reserved for when a shot actually *lands* (see ProjectileActionHandler).
	/// </summary>
	public class TowerController : EntityController
	{
		public Tower tower { get; private set; }

		/// <summary>If Init(Tower) is never called explicitly, Start builds one from this instead - see MonsterController.DefaultPlan for the same reasoning.</summary>
		[Header("Default (used only if Init isn't called first)")]
		public TowerPlan DefaultPlan;

		/// <summary>0 to 1: how close the next attack is.</summary>
		public double Charge { get; private set; }

		/// <summary>Sets the typed tower reference and runs the base EntityController wiring (Position Registry). The first attack takes a full charge, so picking a Tower up and putting it down again gains nothing.</summary>
		public void Init(Tower tower)
		{
			this.tower = tower;
			tower.Weapon ??= new SkillWeapon(tower);
			Initiate(tower);
		}

		void Start()
		{
			if (tower == null && DefaultPlan != null)
			{
				Tower defaultTower = new Tower(DefaultPlan);
				defaultTower.Spawn();
				Init(defaultTower);
			}
		}

		void OnEnable() => CombatLoop.Add(this);
		void OnDisable() => CombatLoop.Remove(this);

		/// <summary>One simulation step - see CombatLoop.</summary>
		public void Step(float dt)
		{
			if (tower == null || tower.HasLeftField || tower.Disabled) return;
			tower.Weapon.Tick(dt);

			double speed = (double)tower.GetStat(StatType.AttackSpeed);
			if (speed <= 0) return; // Stunned, or it never attacks

			Charge += speed * dt;
			while (Charge >= 1)
			{
				Battlefield.Walker target = FindTarget();
				if (target == null)
				{
					Charge = 1;
					return;
				}
				Charge -= 1;
				tower.Weapon.Fire(target);
			}
		}

		/// <summary>Whom it would shoot right now, or null.</summary>
		public Battlefield.Walker FindTarget()
		{
			TowerPlan plan = (TowerPlan)tower.Plan;
			float range = (float)(double)tower.GetStat(StatType.Range);
			float reach = range * range;
			Vector3 here = transform.position;

			Battlefield.Walker best = null;
			double bestScore = 0;
			var walkers = Battlefield.Walkers;
			for (int i = 0; i < walkers.Count; i++)
			{
				Battlefield.Walker walker = walkers[i];
				float distance = Battlefield.SqrDistance(walker.Position, here);
				if (distance > reach || !walker.CanBeHit || !MayTarget(plan, walker.Monster)) continue;

				double score = Score(plan.Targetting, walker, distance);
				if (best != null)
				{
					if (walker.Monster.TargetedLast != best.Monster.TargetedLast)
					{
						if (walker.Monster.TargetedLast) continue;
					}
					else if (score > bestScore || (score == bestScore && walker.Left >= best.Left)) continue;
				}
				best = walker;
				bestScore = score;
			}
			return best;
		}

		static bool MayTarget(TowerPlan plan, Monster.Monster monster)
		{
			if (plan.TargetingTags.Count == 0) return true;
			foreach (Tag tag in plan.TargetingTags) if (monster.HasTag(tag)) return true;
			return false;
		}

		/// <summary>Lowest wins; whoever is closest to the Core breaks a tie.</summary>
		double Score(Tower.Targetting targetting, Battlefield.Walker walker, float sqrDistance)
		{
			DepletableStat health = walker.Monster.StatBlock.Health;
			switch (targetting)
			{
				// As logs, which order the same and can't overflow.
				case Tower.Targetting.health: return LogHealth(health);
				case Tower.Targetting.strongest: return -LogHealth(health);
				case Tower.Targetting.percentageHealth: return Util.Maths.ddouble.Ratio(health.Current, health.Value);
				case Tower.Targetting.debuffed: return walker.Monster.Statuses.Count > 0 || HasDebuff(walker.Monster) ? 0 : 1;
				case Tower.Targetting.fresh: return walker.Monster.HasStatusFrom(tower) ? 1 : 0;
				case Tower.Targetting.proximity: return sqrDistance;
				default: return walker.Left;
			}
		}

		static double LogHealth(DepletableStat health) =>
			health.Current.Mantissa <= 0 ? double.MinValue : System.Math.Log10(health.Current.Mantissa) + health.Current.Exponent;

		static bool HasDebuff(Monster.Monster monster)
		{
			foreach (var buff in monster.Buffs) if (!buff.IsPositive) return true;
			return false;
		}

		/// <summary>The attack of a Tower that has only Skills to go by - STUB: with several attack Skills there's no way to pick "the" basic attack yet, this just grabs whichever comes first.</summary>
		class SkillWeapon : IWeapon
		{
			readonly Tower tower;
			public SkillWeapon(Tower tower) => this.tower = tower;

			public void Tick(float dt) { }

			public void Fire(Battlefield.Walker target)
			{
				IAction attack = tower.Skills.SelectMany(skill => skill.Plan.Effects).SelectMany(effect => effect.Actions).FirstOrDefault(action => action.ActionType == ActionType.Projectile);
				if (attack == null) return;
				EffectController.ApplyAction(new TriggerContext
				{
					Entity = tower,
					Target = target.Monster,
					SourcePosition = EntityManager.GetTransform(tower)?.position ?? target.Position,
					TargetPosition = target.Position,
				}, tower, attack);
			}
		}
	}
}
