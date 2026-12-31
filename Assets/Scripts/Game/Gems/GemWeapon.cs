using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Projectile;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// How a gem attacks: delivers its AttackShape, and turns each touch into Damage, crits, statuses and
	/// events (Strike). Everything a gem does to an enemy goes through here, specials included.
	/// </summary>
	public class GemWeapon : IWeapon, IShotReceiver
	{
		public readonly GemInstance Gem;
		public readonly GemDef Def;
		public readonly Tower Tower;
		readonly GemSpecial special;
		readonly ProjectilePlan shot;

		/// <summary>The model's own reactions. Null without one.</summary>
		public GemBody Body;

		Vector3 lastPosition;
		public Vector3 Position
		{
			get
			{
				Transform place = EntityManager.GetTransform(Tower);
				return place != null ? lastPosition = place.position : lastPosition; // A shot can land after its gem has been picked up.
			}
		}

		public double Range => (double)Tower.GetStat(StatType.Range);

		public GemWeapon(Tower tower, ProjectilePlan shot)
		{
			Tower = tower;
			Gem = tower.Gem;
			Def = Gem.Def;
			this.shot = shot;
			special = GemSpecials.Create(Def);
			if (special == null) return;
			special.Weapon = this;
			tower.SubscribeEvent(TriggerType.OnKill, context =>
			{
				Battlefield.Walker victim = Battlefield.Of(context.Target);
				if (victim != null) special.Killed(victim);
			});
		}

		#region Attack

		public void Tick(float dt) => special?.Tick(dt);

		public void Fire(Battlefield.Walker target)
		{
			double power = special?.Firing(target) ?? 1;
			Deliver(target, power);
			GameEvents.RaiseShotFired(Gem, Position);
			if (Body != null) Body.Kick(target.Position - Position);
		}

		/// <summary>One attack of the gem's own shape. A special may call this for an extra one.</summary>
		public void Deliver(Battlefield.Walker target, double power)
		{
			switch (Def.Shape)
			{
				case AttackShape.Bolt:
				case AttackShape.Splash:
				case AttackShape.Chain:
					Throw(target, power);
					break;
				case AttackShape.Volley:
				{
					List<Battlefield.Walker> targets = Choose(target, Def.Count);
					foreach (Battlefield.Walker each in targets) Throw(each, power);
					Battlefield.Return(targets);
					break;
				}
				case AttackShape.Beam:
				{
					List<Battlefield.Walker> targets = Choose(target, Def.Count), struck = Battlefield.Borrow();
					foreach (Battlefield.Walker each in targets) Pierce(each, power, struck);
					Battlefield.Return(struck);
					Battlefield.Return(targets);
					break;
				}
				case AttackShape.Nova:
					Pulse(power);
					break;
			}
		}

		/// <summary>Up to count different targets in range, the given one first, then whoever is closest to the Core.</summary>
		List<Battlefield.Walker> Choose(Battlefield.Walker first, int count)
		{
			List<Battlefield.Walker> chosen = Battlefield.Borrow();
			if (count > 1)
			{
				Battlefield.InRange(Position, (float)Range, chosen);
				chosen.Sort(byDistanceLeft);
				chosen.Remove(first);
				if (chosen.Count > count - 1) chosen.RemoveRange(count - 1, chosen.Count - (count - 1));
			}
			chosen.Insert(0, first);
			return chosen;
		}

		static readonly System.Comparison<Battlefield.Walker> byDistanceLeft = (a, b) => a.Left.CompareTo(b.Left);

		void Throw(Battlefield.Walker target, double power) =>
			ProjectileController.Rent(shot.ProjectilePrefab).Launch(shot, target, Position, this, power);

		/// <summary>The gem's shot has come down.</summary>
		public void Land(ProjectileController projectile, Battlefield.Walker target, Vector3 at)
		{
			double power = projectile.Power;
			if (target != null) Strike(target, power, Def.Shape == AttackShape.Splash);
			if (Def.Shape == AttackShape.Splash) Splash(at, (float)Def.Radius, power * Balance.SplashShare, target);
			else if (Def.Shape == AttackShape.Chain) Jump(target, at, power);
			special?.Landed(target, at, power);
		}

		/// <summary>Hits everything around a spot except one.</summary>
		public void Splash(Vector3 at, float radius, double power, Battlefield.Walker except = null)
		{
			List<Battlefield.Walker> near = Battlefield.Borrow();
			Battlefield.InRange(at, radius, near);
			foreach (Battlefield.Walker each in near) if (each != except) Strike(each, power, area: true);
			Battlefield.Return(near);
			ShotArt.Burst(Def.Element, at, radius);
		}

		void Jump(Battlefield.Walker from, Vector3 at, double power)
		{
			List<Battlefield.Walker> struck = Battlefield.Borrow();
			if (from != null) struck.Add(from);
			for (int jumps = 0; jumps < Def.Count; jumps++)
			{
				Battlefield.Walker next = Nearest(at, (float)Def.Radius, struck);
				if (next == null) break;
				power *= Balance.ChainKeeps;
				ShotArt.Line(Def.Element, at, next.Position);
				struck.Add(next);
				at = next.Position;
				Strike(next, power, area: false);
			}
			Battlefield.Return(struck);
		}

		static Battlefield.Walker Nearest(Vector3 at, float radius, List<Battlefield.Walker> except)
		{
			Battlefield.Walker nearest = null;
			float best = radius * radius;
			var walkers = Battlefield.Walkers;
			for (int i = 0; i < walkers.Count; i++)
			{
				float distance = Battlefield.SqrDistance(walkers[i].Position, at);
				if (distance > best || !walkers[i].CanBeHit || except.Contains(walkers[i])) continue;
				best = distance;
				nearest = walkers[i];
			}
			return nearest;
		}

		/// <summary>A line from the gem through its target and on to the end of its range. No enemy is hit twice by one attack, however many beams cross on it.</summary>
		void Pierce(Battlefield.Walker target, double power, List<Battlefield.Walker> struck)
		{
			Vector3 from = Position, way = target.Position - from;
			way.y = 0;
			float range = (float)Range, length = way.magnitude;
			way = length > 1e-4f ? way / length : Vector3.forward;
			float halfWidth = Def.Radius > 0 ? (float)Def.Radius : Balance.BeamHalfWidth;

			List<Battlefield.Walker> near = Battlefield.Borrow();
			Battlefield.InRange(from, range, near);
			foreach (Battlefield.Walker each in near)
			{
				Vector3 to = each.Position - from;
				float along = to.x * way.x + to.z * way.z, aside = to.x * way.z - to.z * way.x;
				// Its own target always counts: one standing on top of the gem has no direction to speak of.
				if (each != target && (along < 0 || Mathf.Abs(aside) > halfWidth)) continue;
				if (struck.Contains(each)) continue;
				struck.Add(each);
				Strike(each, power, area: true);
			}
			Battlefield.Return(near);
			ShotArt.Line(Def.Element, from, from + way * range);
		}

		/// <summary>Hits everything in range.</summary>
		public void Pulse(double power)
		{
			List<Battlefield.Walker> near = Battlefield.Borrow();
			Vector3 here = Position;
			float range = (float)Range;
			Battlefield.InRange(here, range, near);
			foreach (Battlefield.Walker each in near) Strike(each, power, area: true);
			Battlefield.Return(near);
			ShotArt.Burst(Def.Element, here, range);
		}

		#endregion Attack

		#region Hit

		/// <summary>
		/// One touch on one enemy: `power` times the gem's Attack, perhaps a crit, then whatever the gem
		/// leaves behind. False if it was dodged or the enemy had already gone.
		/// </summary>
		public bool Strike(Battlefield.Walker victim, double power, bool area)
		{
			TowerDefence.Entity.Monster.Monster monster = victim.Monster;
			if (monster.HasLeftField) return false;

			if (special != null) power *= special.Against(victim);
			bool crit = (special != null && special.SureToCrit(victim)) || Random.value < (double)Tower.GetStat(StatType.CritChance);
			ddouble raw = Tower.GetStat(StatType.Attack) * (ddouble)power;
			if (crit) raw *= Tower.GetStat(StatType.CritDamage);
			special?.Striking(victim);
			ddouble before = monster.StatBlock.Health.Current;

			// Same order as every other hit in the engine: the damage first, so that whatever reacts to the
			// hit can see what it came to.
			Damage damage = Deal(monster, raw, special != null && special.Pierces, area);
			Tower.Attack(monster, damage);
			monster.GotHit(Tower, damage);
			GameEvents.RaiseHitLanded(Gem, EnemyFactory.DefOf(monster), damage.FinalValue, crit, victim.Position);

			if (damage.Evaded) return false;
			if (monster.HasLeftField)
			{
				if (special != null && damage.FinalValue > before) special.Finished(victim, damage.FinalValue - before);
				return true;
			}
			Inflict(monster, raw);
			special?.Struck(victim, raw);
			return true;
		}

		/// <summary>Damage of a given size with no crit, status or special of its own: explosions, burning ground, finishing blows.</summary>
		public void Hurt(Battlefield.Walker victim, ddouble amount, bool pierces = false)
		{
			if (victim.Monster.HasLeftField) return;
			Damage damage = Deal(victim.Monster, amount, pierces, area: true);
			victim.Monster.GotHit(Tower, damage);
			GameEvents.RaiseHitLanded(Gem, EnemyFactory.DefOf(victim.Monster), damage.FinalValue, false, victim.Position);
		}

		Damage Deal(TowerDefence.Entity.Monster.Monster monster, ddouble amount, bool pierces, bool area)
		{
			Damage damage = new Damage(StatType.Health, amount, Tower);
			damage.SetTarget(monster);
			damage.SetElement(Def.Element);
			if (Def.IsMagic) damage.AddTag(Tag.Magic);
			if (pierces) damage.AddTag(Tag.ArmorPiercing);
			damage.AddTag(area ? Tag.AoE : Tag.Ranged);
			monster.ApplyDamage(damage);
			return damage;
		}

		void Inflict(TowerDefence.Entity.Monster.Monster monster, ddouble raw)
		{
			foreach (OnHit hit in Def.OnHits)
			{
				if (hit.Chance < 1 && Random.value >= hit.Chance) continue;
				// A burn is a share of the hit that lit it; the forges' bonuses join in as it ticks, like for any other damage.
				ddouble value = StatusBlock.IsDamage(hit.Status) ? raw * (ddouble)hit.Value : hit.Value;
				monster.ApplyStatus(hit.Status, value, (float)hit.Seconds, Tower, Def.Element);
			}
		}

		#endregion Hit

		/// <summary>For what it's usually worth, as things stand. Null if the gem has none.</summary>
		public GemSpecial Special => special;
	}
}
