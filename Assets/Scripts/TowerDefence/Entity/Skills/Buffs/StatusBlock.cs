using System;
using System.Collections.Generic;
using TowerDefence.Context;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using Util.Maths;
using Balance = GemTD.Balance;
using MonsterEntity = TowerDefence.Entity.Monster.Monster;

namespace TowerDefence.Entity.Skills.Buffs
{
	/// <summary>
	/// The statuses on one Entity and the rules they follow. Built the first time something is inflicted.
	///
	/// Each inflictor has its own copy of a status, so two poisoners both count and one gem hitting twice
	/// doesn't get two burns. What the copies do together depends on the kind:
	///  - Damage (Burn, Poison): every copy ticks. Value is damage a second. Poison also piles up, to
	///    Balance.PoisonStacks per inflictor, and goes through armour.
	///  - Weakening (Slow, Weak, Blind, Curse): only the strongest counts, up to a cap. Value is a fraction.
	///  - Control (Freeze, Stun, Paralyse): stops the Entity. Never extended while it lasts; afterwards the
	///    Entity shrugs off more for a while, and each one soon after the last is shorter. That's what
	///    keeps anything from being held for good, however many gems try.
	///  - Knockback: a shove, over at once, that tires the same way.
	/// </summary>
	public class StatusBlock
	{
		readonly Entity owner;
		readonly List<StatusBuff> live;
		readonly double[] strength = new double[Enum.GetValues(typeof(StatusType)).Length];
		readonly Dictionary<StatusType, List<IStatMod>> mods = new();

		public StatusBlock(Entity owner)
		{
			this.owner = owner;
			live = owner.Statuses;
		}

		public double Strength(StatusType type) => strength[(int)type];
		public bool Has(StatusType type) => strength[(int)type] > 0;

		public bool HasFrom(IEntity source)
		{
			foreach (StatusBuff status in live) if (status.Caster == source) return true;
			return false;
		}

		public static bool IsDamage(StatusType type) => type == StatusType.Burn || type == StatusType.Poison;
		public static bool IsControl(StatusType type) => type == StatusType.Freeze || type == StatusType.Stun || type == StatusType.Paralyse;

		#region Inflict

		public bool Apply(StatusType type, ddouble value, float seconds, IEntity source, ElementType element)
		{
			if (owner.HasLeftField) return false;

			double taken = owner is MonsterEntity monster ? 1 - Math.Clamp(monster.StatusResist(type), 0, 1) : 1;
			if (taken <= 0) return false;

			if (type == StatusType.Knockback) return Shove((float)(double)value); // PushBack takes the resistance off.
			if (IsControl(type)) return Hold(type, (float)(seconds * taken), source);
			if (value <= 0 || seconds <= 0) return false;

			value *= taken;
			if (!IsDamage(type)) value = Math.Min((double)value, Balance.StatusCap(type));

			StatusBuff mine = live.Find(s => s.StatusType == type && s.Caster == source);
			if (mine == null) Add(new StatusBuff(type, value, seconds, source, element));
			else
			{
				if (IsDamage(type)) mine.Dose(value, seconds, type == StatusType.Poison ? Balance.PoisonStacks : 1);
				else mine.Renew(value, seconds);
				Settle(type);
			}
			return true;
		}

		void Add(StatusBuff status)
		{
			status.SetBearer(owner);
			live.Add(status);
			Settle(status.StatusType);
			owner.RaiseEvent(TriggerType.OnDebuffApplied, new TriggerContext { Entity = owner, Expirable = status });
		}

		#endregion Inflict

		#region Control

		// How worn out the Entity is by being held or shoved: each step shortens the next, and one step
		// wears off for every Balance.FatigueSeconds left alone.
		struct Fatigue
		{
			public float Immune, Calm;
			public int Steps;

			public double Share => Math.Pow(Balance.FatiguePerControl, Steps);

			public void Tire(float immuneFor)
			{
				Steps++;
				Immune = immuneFor;
				Calm = 0;
			}

			public void Tick(float t)
			{
				if (Immune > 0) { Immune -= t; return; }
				if (Steps == 0) return;
				Calm += t;
				if (Calm < Balance.FatigueSeconds) return;
				Calm = 0;
				Steps--;
			}
		}

		Fatigue held, shoved;

		bool Hold(StatusType type, float seconds, IEntity source)
		{
			if (held.Immune > 0) return false;
			seconds *= (float)held.Share;
			if (seconds < Balance.ShortestControl) return false;

			held.Tire(seconds + Balance.ControlImmunity);
			Add(new StatusBuff(type, 1, seconds, source));
			return true;
		}

		bool Shove(float tiles)
		{
			if (shoved.Immune > 0) return false;
			tiles *= (float)shoved.Share;
			if (tiles < Balance.ShortestShove) return false;

			Battlefield.Walker walker = Battlefield.Of(owner);
			if (walker?.Controller == null) return false;
			shoved.Tire(Balance.KnockbackImmunity);
			walker.Controller.PushBack(tiles);
			owner.RaiseEvent(TriggerType.OnPushback, new TriggerContext { Entity = owner, Value = tiles });
			return true;
		}

		#endregion Control

		#region Effects

		/// <summary>Works out what the copies of one status now come to, and changes the Entity's stats to match.</summary>
		void Settle(StatusType type)
		{
			double was = strength[(int)type], now = 0;
			foreach (StatusBuff status in live)
			{
				// Damage a second can be past what a double holds, and nothing needs its size here.
				if (status.StatusType == type) now = Math.Max(now, IsDamage(type) ? 1 : (double)status.Value);
			}
			if (now == was) return;
			strength[(int)type] = now;

			if (mods.TryGetValue(type, out List<IStatMod> old))
			{
				foreach (IStatMod mod in old) owner.DeregisterStatMod(mod);
				old.Clear();
			}
			if (now > 0)
			{
				switch (type)
				{
					case StatusType.Freeze:
					case StatusType.Stun:
					case StatusType.Paralyse:
						Scale(type, StatType.Speed, 0);
						Scale(type, StatType.AttackSpeed, 0);
						break;
					case StatusType.Slow:
						Scale(type, StatType.Speed, 1 - now);
						Scale(type, StatType.AttackSpeed, 1 - now);
						break;
					case StatusType.Weak:
						Scale(type, StatType.Defence, 1 - now);
						Scale(type, StatType.MagicResist, 1 - now);
						break;
					case StatusType.Blind:
						Scale(type, StatType.Attack, 1 - now);
						Scale(type, StatType.DodgeChance, 0);
						break;
				}
			}
			if ((was > 0) != (now > 0)) GemTD.GameEvents.RaiseStatusChanged(owner, type, now > 0);
		}

		void Scale(StatusType type, StatType stat, double by)
		{
			if (!mods.TryGetValue(type, out List<IStatMod> list)) mods[type] = list = new List<IStatMod>();
			StatMod mod = new StatMod(by, stat, MathOperation.Multiply);
			list.Add(mod);
			owner.RegisterStatMod(mod);
		}

		/// <summary>Steps don't add up to exactly half a second; without this a tick now and then came a step late, or in two parts.</summary>
		const float Slack = 0.001f;

		public void Tick(float t)
		{
			held.Tick(t);
			shoved.Tick(t);

			for (int i = live.Count - 1; i >= 0; i--)
			{
				if (i >= live.Count) continue; // The Entity was cleansed from inside this loop.
				StatusBuff status = live[i];
				float step = Math.Min(t, status.Left);
				status.Pass(t);
				bool over = status.Left < Slack;

				if (IsDamage(status.StatusType))
				{
					status.Owed += step;
					// Dealt in lumps: sixty burning Monsters don't need fifty hits a second each.
					if (over || status.Owed > Balance.StatusTick - Slack)
					{
						Hurt(status, status.Owed);
						status.Owed = 0;
						if (owner.HasLeftField) return;
					}
				}
				if (over) Remove(status);
			}
		}

		void Hurt(StatusBuff status, float seconds)
		{
			Damage damage = new Damage(StatType.Health, status.Value * (ddouble)((double)status.Stacks * seconds), status.Caster);
			damage.SetTarget(owner);
			damage.SetElement(status.Element);
			damage.AddTag(Tag.OverTime);
			if (status.StatusType == StatusType.Poison) damage.AddTag(Tag.ArmorPiercing);
			else damage.AddTag(Tag.Magic);
			owner.ApplyDamage(damage);
			owner.RaiseEvent(TriggerType.OnDOT, new TriggerContext { Entity = owner, Target = status.Caster, Damage = damage });
			GemTD.GameEvents.RaiseStatusHurt(status.Caster, owner, status.StatusType, damage.FinalValue);
		}

		void Remove(StatusBuff status)
		{
			if (!live.Remove(status)) return;
			Settle(status.StatusType);
			owner.RaiseEvent(TriggerType.OnDebuffExpired, new TriggerContext { Entity = owner, Expirable = status });
		}

		public void Cleanse(StatusType type)
		{
			for (int i = live.Count - 1; i >= 0; i--) if (live[i].StatusType == type) live.RemoveAt(i);
			Settle(type);
		}

		#endregion Effects

		/// <summary>What one Damage does extra for the state its target is in: Curse, for now. Goes into every hit through DamageCalculator.</summary>
		public class Modifier : IDamageModifier
		{
			public ddouble GetMultiplier(Damage damage)
			{
				double curse = damage.Target?.StatusStrength(StatusType.Curse) ?? 0;
				return curse > 0 ? 1 + curse : 1;
			}
			public IEnumerable<IDamageModifier> Children => Array.Empty<IDamageModifier>();
		}
	}
}
