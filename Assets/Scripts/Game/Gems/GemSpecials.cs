using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using Random = UnityEngine.Random;

namespace GemTD
{
	/// <summary>
	/// What a gem does beyond its shape, statuses and auras. One per live gem, so it can remember things.
	/// Override only the moments that matter; Value and Count are the gem's SpecialValue and SpecialCount.
	/// </summary>
	public abstract class GemSpecial
	{
		public GemWeapon Weapon;
		public GemDef Def;
		protected double Value => Def.SpecialValue;
		protected int Count => Def.SpecialCount;
		protected ddouble Attack => Weapon.Tower.GetStat(StatType.Attack);

		/// <summary>Every simulation step.</summary>
		public virtual void Tick(float dt) { }
		/// <summary>About to attack: how strong this one is.</summary>
		public virtual double Firing(Battlefield.Walker target) => 1;
		/// <summary>Multiplier against one enemy.</summary>
		public virtual double Against(Battlefield.Walker victim) => 1;
		public virtual bool SureToCrit(Battlefield.Walker victim) => false;
		/// <summary>Goes through armour and magic resistance.</summary>
		public virtual bool Pierces => false;
		/// <summary>Just before a hit is dealt.</summary>
		public virtual void Striking(Battlefield.Walker victim) { }
		/// <summary>After a hit the enemy survived.</summary>
		public virtual void Struck(Battlefield.Walker victim, ddouble raw) { }
		/// <summary>A hit that finished the enemy off, and how much of it was more than needed.</summary>
		public virtual void Finished(Battlefield.Walker victim, ddouble spare) { }
		/// <summary>A projectile has come down. target is null if it was too late.</summary>
		public virtual void Landed(Battlefield.Walker target, Vector3 at, double power) { }
		/// <summary>Every enemy has been taken off the field: whatever it left lying about goes too.</summary>
		public virtual void Cleared() { }
		/// <summary>Something died of this gem's damage, burns and poison included.</summary>
		public virtual void Killed(Battlefield.Walker victim) { }

		/// <summary>What it's worth against one tough enemy over time, as a multiplier, for the damage-per-second readout. Has to work without a Weapon.</summary>
		public virtual double Usually => 1;
		/// <summary>The same for the burn and poison it leaves. Differs where a Special adds hits instead of making them stronger: more doses, but only so many count.</summary>
		public virtual double UsuallyPerDose => Usually;
		/// <summary>Damage it adds that isn't a hit, in Attacks a second.</summary>
		public virtual double Besides => 0;

		protected static double HealthLeft(Battlefield.Walker walker) => ddouble.Ratio(walker.Monster.StatBlock.Health.Current, walker.Monster.StatBlock.Health.Value);

		protected static bool IsBig(Battlefield.Walker walker)
		{
			EnemyDef def = EnemyFactory.DefOf(walker.Monster);
			return def != null ? def.Role == EnemyRole.Boss || def.Role == EnemyRole.Elite : walker.Monster.Plan is MonsterPlan { IsBoss: true };
		}

		/// <summary>The gems on the tiles around this one, corners included.</summary>
		protected IEnumerable<Tower> Neighbours()
		{
			Vector3 here = Weapon.Position;
			var towers = CombatLoop.Towers;
			for (int i = 0; i < towers.Count; i++)
			{
				Tower other = towers[i].tower;
				if (other == null || other == Weapon.Tower || other.HasLeftField) continue;
				if (Battlefield.SqrDistance(towers[i].transform.position, here) <= 1.5f * 1.5f) yield return other;
			}
		}

		// The gem's own attack speed bonus, for specials that have one that comes and goes.
		IStatMod haste;
		protected void SetHaste(double share)
		{
			if ((haste == null ? 0 : (double)haste.Value) == share) return;
			if (haste != null) Weapon.Tower.DeregisterStatMod(haste);
			haste = share > 0 ? new StatMod(share, StatType.AttackSpeed, MathOperation.Percent) : null;
			if (haste != null) Weapon.Tower.RegisterStatMod(haste);
		}
	}

	public static class GemSpecials
	{
		static readonly Dictionary<string, Func<GemSpecial>> all = new()
		{
			["execute"] = () => new Execute(),
			["reap"] = () => new Reap(),
			["charged"] = () => new Charged(),
			["storm"] = () => new Storm(),
			["meteor"] = () => new Meteor(),
			["tidal"] = () => new Tidal(),
			["burst"] = () => new Burst(),
			["focus"] = () => new Focus(),
			["afflicted"] = () => new Afflicted(),
			["shatter"] = () => new Shatter(),
			["pierce"] = () => new Pierce(),
			["first_strike"] = () => new FirstStrike(),
			["loner"] = () => new Loner(),
			["giant"] = () => new Giant(),
			["grow"] = () => new Grow(),
			["twin"] = () => new Twin(),
			["bounty"] = () => new Bounty(),
			["sentinel"] = () => new Sentinel(),
			["sniper"] = () => new Sniper(),
			["crowd"] = () => new Crowd(),
			["mimic"] = () => new Mimic(),
			["pool"] = () => new Pool(),
			["gather"] = () => new Gather(),
			["devour"] = () => new Devour(),
			["frenzy"] = () => new Frenzy(),
			["timestop"] = () => new TimeStop(),
			["judgement"] = () => new Judgement(),
			["windup"] = () => new Windup(),
			["patience"] = () => new Patience(),
			["gamble"] = () => new Gamble(),
			["overkill"] = () => new Overkill(),
			["bomb"] = () => new Bomb(),
			["opener"] = () => new Opener(),
			["duel"] = () => new Duel(),
			["kin"] = () => new Kin(),
			["mosaic"] = () => new Mosaic(),
		};

		public static IEnumerable<string> Keys => all.Keys;

		/// <summary>Null if the gem has none. An unknown key throws: that's a typo in the table.</summary>
		public static GemSpecial Create(GemDef def)
		{
			if (string.IsNullOrEmpty(def.Special)) return null;
			GemSpecial special = all[def.Special]();
			special.Def = def;
			return special;
		}

		#region Finishing

		/// <summary>Value times the damage to enemies under 30% health.</summary>
		class Execute : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => HealthLeft(victim) < 0.3 ? Value : 1;
			public override double Usually => 1 + (Value - 1) * 0.3;
		}

		/// <summary>Finishes off anything under Value of its health. Elites and bosses take double damage there instead.</summary>
		class Reap : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => IsBig(victim) && HealthLeft(victim) < Value ? 2 : 1;
			public override void Struck(Battlefield.Walker victim, ddouble raw)
			{
				if (!IsBig(victim) && HealthLeft(victim) < Value) Weapon.Hurt(victim, victim.Monster.StatBlock.Health.Current * 4.0, pierces: true);
			}
			public override double Usually => 1 + Value;
		}

		#endregion Finishing

		#region Every so many attacks

		/// <summary>Every Count-th attack hits Value times as hard.</summary>
		class Charged : GemSpecial
		{
			int attacks;
			public override double Firing(Battlefield.Walker target) => ++attacks % Count == 0 ? Value : 1;
			public override double Usually => (Count - 1 + Value) / Count;
		}

		/// <summary>Every Count-th attack also strikes everything in range, Value times as hard.</summary>
		class Storm : GemSpecial
		{
			int attacks;
			public override double Firing(Battlefield.Walker target)
			{
				if (++attacks % Count == 0) Weapon.Pulse(Value);
				return 1;
			}
			public override double Usually => 1 + Value / Count;
			public override double UsuallyPerDose => (Count + Value) / (Count + 1);
		}

		/// <summary>Every Count-th attack also drops a rock on the target: a wide splash, Value times as hard.</summary>
		class Meteor : GemSpecial
		{
			int attacks;
			public override double Firing(Battlefield.Walker target)
			{
				if (++attacks % Count == 0) Weapon.Splash(target.Position, 1.6f, Value);
				return 1;
			}
			public override double Usually => 1 + Value / Count;
			public override double UsuallyPerDose => (Count + Value) / (Count + 1);
		}

		/// <summary>Every Count-th attack pushes everything in range back by Value tiles.</summary>
		class Tidal : GemSpecial
		{
			int attacks;
			public override double Firing(Battlefield.Walker target)
			{
				if (++attacks % Count != 0) return 1;
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(Weapon.Position, (float)Weapon.Range, near);
				foreach (Battlefield.Walker each in near) each.Monster.ApplyStatus(StatusType.Knockback, Value, 0, Weapon.Tower);
				Battlefield.Return(near);
				ShotArt.Burst(Def.Element, Weapon.Position, (float)Weapon.Range);
				return 1;
			}
		}

		/// <summary>Attacks twice, with a chance of Value.</summary>
		class Twin : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				if (Random.value < Value) Weapon.Deliver(target, 1);
				return 1;
			}
			public override double Usually => 1 + Value;
			public override double UsuallyPerDose => 1;
		}

		/// <summary>Each attack in a row adds Value to its attack speed, up to Count times, until two seconds pass without one.</summary>
		class Windup : GemSpecial
		{
			int streak;
			float idle;
			public override double Firing(Battlefield.Walker target)
			{
				idle = 0;
				if (streak < Count) SetHaste(Value * ++streak);
				return 1;
			}
			public override void Tick(float dt)
			{
				if (streak == 0 || (idle += dt) < 2) return;
				streak = 0;
				SetHaste(0);
			}
		}

		/// <summary>Every second since its last attack makes the next one Value stronger, for up to Count seconds.</summary>
		class Patience : GemSpecial
		{
			float waited;
			public override void Tick(float dt) => waited += dt;
			public override double Firing(Battlefield.Walker target)
			{
				double strength = 1 + Value * Math.Min(waited, Count);
				waited = 0;
				return strength;
			}
			public override double Usually => 1 + Value * Math.Min(Count, 1 / Def.AttacksPerSecond);
		}

		/// <summary>Every attack is anything from Least to Value times as strong.</summary>
		class Gamble : GemSpecial
		{
			const double Least = 0.4;
			public override double Firing(Battlefield.Walker target) => Least + (Value - Least) * Random.value;
			public override double Usually => (Least + Value) / 2;
		}

		#endregion Every so many attacks

		#region On a kill

		/// <summary>What it kills bursts: everything near is hit for Value, and catches whatever this gem inflicts.</summary>
		class Burst : GemSpecial
		{
			// A burst doesn't set off another, or one death in a crowd would clear it.
			bool bursting;
			public override void Killed(Battlefield.Walker victim)
			{
				if (bursting) return;
				bursting = true;
				Weapon.Splash(victim.Position, 1.4f, Value, victim);
				bursting = false;
			}
		}

		/// <summary>Each kill adds Value to its damage, up to Count kills, for as long as it stays where it is.</summary>
		class Grow : GemSpecial
		{
			int kills;
			public override void Killed(Battlefield.Walker victim) => kills = Math.Min(kills + 1, Count);
			public override double Against(Battlefield.Walker victim) => Usually;
			public override double Usually => 1 + Value * kills;
		}

		/// <summary>Each kill adds Value to its attack speed, up to Count times, until 4 seconds pass without one.</summary>
		class Frenzy : GemSpecial
		{
			int kills;
			float left;
			public override void Killed(Battlefield.Walker victim)
			{
				kills = Math.Min(kills + 1, Count);
				left = 4;
				SetHaste(Value * kills);
			}
			public override void Tick(float dt)
			{
				if (kills == 0 || (left -= dt) > 0) return;
				kills = 0;
				SetHaste(0);
			}
		}

		/// <summary>What a killing blow had to spare jumps to the nearest enemy within two and a half tiles, Value times over.</summary>
		class Overkill : GemSpecial
		{
			public override void Finished(Battlefield.Walker victim, ddouble spare)
			{
				Battlefield.Walker next = null;
				float best = 2.5f * 2.5f;
				foreach (Battlefield.Walker each in Battlefield.Walkers)
				{
					float distance = Battlefield.SqrDistance(each.Position, victim.Position);
					if (each == victim || !each.CanBeHit || distance > best) continue;
					best = distance;
					next = each;
				}
				if (next == null) return;
				ShotArt.Line(Def.Element, victim.Position, next.Position);
				Weapon.Hurt(next, spare * (ddouble)Value, pierces: true); // armour has had its share of it already
			}
		}

		/// <summary>Leaves a charge on what it hits, one at a time. Count seconds later it goes off: a splash, Value times as hard, wherever the enemy got to.</summary>
		class Bomb : GemSpecial
		{
			class Charge { public Battlefield.Walker On; public float Left; }
			readonly List<Charge> charges = new();
			bool blowing;

			public override void Cleared() => charges.Clear();
			public override void Striking(Battlefield.Walker victim)
			{
				if (!blowing && !charges.Exists(c => c.On == victim)) charges.Add(new Charge { On = victim, Left = Count });
			}
			public override void Tick(float dt)
			{
				for (int i = charges.Count - 1; i >= 0; i--)
				{
					Charge charge = charges[i];
					if ((charge.Left -= dt) > 0.001f) continue;
					charges.RemoveAt(i);
					blowing = true;
					Weapon.Splash(charge.On.Position, 1.4f, Value);
					blowing = false;
				}
			}
			public override double Usually => 1 + Value * Math.Min(1, 1 / (Count * Def.AttacksPerSecond));
			public override double UsuallyPerDose => 1;
		}

		#endregion On a kill

		#region Depending on the enemy

		/// <summary>Each hit in a row on one enemy adds Value, up to Count times.</summary>
		class Focus : GemSpecial
		{
			Monster last;
			int streak;
			public override double Against(Battlefield.Walker victim)
			{
				streak = victim.Monster == last ? Math.Min(streak + 1, Count) : 0;
				last = victim.Monster;
				return 1 + Value * streak;
			}
			public override double Usually => 1 + Value * Count * 0.8;
		}

		/// <summary>Value times the damage to an enemy already suffering from any status.</summary>
		class Afflicted : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => victim.Monster.Statuses.Count > 0 ? Value : 1;
			public override double Usually => Def.OnHits.Count > 0 ? Value : 1;
		}

		/// <summary>Value times the damage to an enemy that's slowed, frozen or stunned.</summary>
		class Shatter : GemSpecial
		{
			public override double Against(Battlefield.Walker victim)
			{
				Monster monster = victim.Monster;
				bool held = monster.ContainStatus(StatusType.Slow) || monster.ContainStatus(StatusType.Freeze) || monster.ContainStatus(StatusType.Stun) || monster.ContainStatus(StatusType.Paralyse);
				return held ? Value : 1;
			}
			public override double Usually => Value;
		}

		/// <summary>Armour and magic resistance don't count.</summary>
		class Pierce : GemSpecial
		{
			public override bool Pierces => true;
		}

		/// <summary>The first time it hits an enemy is always a critical hit, Value times as hard.</summary>
		class FirstStrike : GemSpecial
		{
			bool IsFirst(Battlefield.Walker victim) => !((Entity)victim.Monster).DamageReceivedLog.ContainsKey(Weapon.Tower);
			public override double Against(Battlefield.Walker victim) => IsFirst(victim) ? Value : 1;
			public override bool SureToCrit(Battlefield.Walker victim) => IsFirst(victim);
		}

		/// <summary>Value times the damage to an enemy that still has more than 80% of its health.</summary>
		class Opener : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => HealthLeft(victim) > 0.8 ? Value : 1;
		}

		/// <summary>Value more damage while there's only one enemy in range.</summary>
		class Duel : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(Weapon.Position, (float)Weapon.Range, near);
				int count = near.Count;
				Battlefield.Return(near);
				return count <= 1 ? 1 + Value : 1;
			}
			public override double Usually => 1 + Value;
		}

		/// <summary>Value more damage to elites and bosses.</summary>
		class Giant : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => IsBig(victim) ? 1 + Value : 1;
		}

		/// <summary>Value more damage to an enemy within 5 tiles of the Core.</summary>
		class Sentinel : GemSpecial
		{
			public override double Against(Battlefield.Walker victim) => victim.Left <= 5 ? 1 + Value : 1;
		}

		/// <summary>The further away, the harder: up to Value more at the very edge of its range.</summary>
		class Sniper : GemSpecial
		{
			public override double Against(Battlefield.Walker victim)
			{
				double distance = Math.Sqrt(Battlefield.SqrDistance(victim.Position, Weapon.Position));
				return 1 + Value * Math.Min(1, distance / Math.Max(0.1, Weapon.Range));
			}
			public override double Usually => 1 + Value * 0.6;
		}

		/// <summary>Enemies it hits are worth Value more gold.</summary>
		class Bounty : GemSpecial
		{
			public override void Striking(Battlefield.Walker victim) => victim.Monster.RaiseBounty(Value);
		}

		/// <summary>Each hit also takes Value of the enemy's remaining health, but no more than Count times its Attack.</summary>
		class Devour : GemSpecial
		{
			public override void Struck(Battlefield.Walker victim, ddouble raw)
			{
				ddouble bite = victim.Monster.StatBlock.Health.Current * (ddouble)Value;
				Weapon.Hurt(victim, ddouble.Min(bite, Attack * (double)Count));
			}
			public override double Besides => Count * Def.AttacksPerSecond;
		}

		#endregion Depending on the enemy

		#region Depending on the board

		/// <summary>Value more damage with no other gem on the tiles around it.</summary>
		class Loner : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				foreach (Tower _ in Neighbours()) return 1;
				return 1 + Value;
			}
			public override double Usually => Weapon == null ? 1 + Value : Firing(null);
		}

		/// <summary>Value more damage for each touching gem that shares an element with it, up to Count.</summary>
		class Kin : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				int kin = 0;
				foreach (Tower other in Neighbours()) if (other.Gem != null && (other.Gem.Def.IsOf(Def.Element) || other.Gem.Def.IsOf(Def.Secondary))) kin++;
				return 1 + Value * Math.Min(kin, Count);
			}
			public override double Usually => Weapon == null ? 1 : Firing(null);
		}

		/// <summary>Value more damage for each different element among the touching gems, up to Count.</summary>
		class Mosaic : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				int seen = 0;
				void See(ElementType element) { if (element != ElementType.None) seen |= 1 << (int)element; }
				foreach (Tower other in Neighbours())
				{
					if (other.Gem == null) continue;
					See(other.Gem.Def.Element);
					See(other.Gem.Def.Secondary);
				}
				int kinds = 0;
				for (; seen != 0; seen &= seen - 1) kinds++;
				return 1 + Value * Math.Min(kinds, Count);
			}
			public override double Usually => Weapon == null ? 1 : Firing(null);
		}

		/// <summary>Borrows strength: attacks with at least Value of the strongest neighbour's Attack.</summary>
		class Mimic : GemSpecial
		{
			public override double Firing(Battlefield.Walker target)
			{
				double best = 1;
				foreach (Tower other in Neighbours())
				{
					// Not from another one of these, or two side by side would each borrow what the other borrowed.
					if (other.Gem == null || other.Gem.Def.Special == Def.Special) continue;
					best = Math.Max(best, Value * ddouble.Ratio(other.GetStat(StatType.Attack), Attack));
				}
				return best;
			}
			public override double Usually => Weapon == null ? 1 : Firing(null);
		}

		/// <summary>Value more attack speed for each enemy in range, up to Count.</summary>
		class Crowd : GemSpecial
		{
			float sinceLook;
			public override void Tick(float dt)
			{
				if ((sinceLook += dt) < 0.25f) return;
				sinceLook = 0;
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(Weapon.Position, (float)Weapon.Range, near);
				SetHaste(Value * Math.Min(near.Count, Count));
				Battlefield.Return(near);
			}
			public override double Usually => 1 + Value;
		}

		#endregion Depending on the board

		#region Ground and crowd

		/// <summary>Where a shot lands the ground burns for Count seconds: Value of its Attack a second to everything standing in it.</summary>
		class Pool : GemSpecial
		{
			const int Most = 3;
			const float Every = 0.5f;
			class Patch { public Vector3 At; public float Left, Clock; }
			readonly List<Patch> patches = new();

			public override void Cleared() => patches.Clear();

			public override void Landed(Battlefield.Walker target, Vector3 at, double power)
			{
				// A shot into a pool that's still burning tops it up; it doesn't make a second, hotter one.
				Patch patch = patches.Find(p => Battlefield.SqrDistance(p.At, at) < 0.5f);
				if (patch == null)
				{
					if (patches.Count == Most) patches.RemoveAt(0);
					patches.Add(patch = new Patch { At = at });
				}
				patch.Left = Count;
			}

			public override void Tick(float dt)
			{
				for (int i = patches.Count - 1; i >= 0; i--)
				{
					Patch patch = patches[i];
					patch.Left -= dt;
					patch.Clock += dt;
					if (patch.Clock > Every - 0.001f) // the steps don't add up to it exactly
					{
						patch.Clock = 0;
						List<Battlefield.Walker> near = Battlefield.Borrow();
						Battlefield.InRange(patch.At, (float)Def.Radius, near);
						foreach (Battlefield.Walker each in near) Weapon.Hurt(each, Attack * (ddouble)(Value * Every));
						Battlefield.Return(near);
						ShotArt.Burst(Def.Element, patch.At, (float)Def.Radius * 0.7f);
					}
					if (patch.Left < 0.001f) patches.RemoveAt(i);
				}
			}
			public override double Besides => Value;
		}

		/// <summary>Drags everything near its target that's further ahead back to it, by up to Value tiles.</summary>
		class Gather : GemSpecial
		{
			public override void Landed(Battlefield.Walker target, Vector3 at, double power)
			{
				if (target == null) return;
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(at, 2f, near);
				foreach (Battlefield.Walker each in near)
				{
					double ahead = target.Left - each.Left;
					if (each != target && ahead > 0.1) each.Monster.ApplyStatus(StatusType.Knockback, Math.Min(ahead, Value), 0, Weapon.Tower);
				}
				Battlefield.Return(near);
			}
		}

		/// <summary>Every Count seconds, everything in range is stunned for Value seconds.</summary>
		class TimeStop : GemSpecial
		{
			float clock;
			public override void Tick(float dt)
			{
				if ((clock += dt) < Count) return;
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(Weapon.Position, (float)Weapon.Range, near);
				if (near.Count > 0)
				{
					clock = 0; // Otherwise it stays ready for whoever comes next.
					foreach (Battlefield.Walker each in near) each.Monster.ApplyStatus(StatusType.Stun, 1, (float)Value, Weapon.Tower);
					ShotArt.Burst(Def.Element, Weapon.Position, (float)Weapon.Range);
				}
				Battlefield.Return(near);
			}
		}

		/// <summary>Every Count seconds a pillar comes down on the enemy in range with the most health left, for Value times its Attack.</summary>
		class Judgement : GemSpecial
		{
			float clock;
			public override void Tick(float dt)
			{
				if ((clock += dt) < Count) return;
				List<Battlefield.Walker> near = Battlefield.Borrow();
				Battlefield.InRange(Weapon.Position, (float)Weapon.Range, near);
				Battlefield.Walker strongest = null;
				foreach (Battlefield.Walker each in near)
				{
					if (strongest == null || each.Monster.StatBlock.Health.Current > strongest.Monster.StatBlock.Health.Current) strongest = each;
				}
				Battlefield.Return(near);
				if (strongest == null) return;
				clock = 0;
				ShotArt.Line(Def.Element, strongest.Position + new Vector3(0, 6, 0), strongest.Position);
				Weapon.Strike(strongest, Value, area: true);
			}
			public override double Usually => 1 + Value / (Count * Def.AttacksPerSecond);
			public override double UsuallyPerDose => 1;
		}

		#endregion Ground and crowd
	}
}
