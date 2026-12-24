using TowerDefence.Library;
using TowerDefence.Stats;
using Util.Maths;

namespace TowerDefence.Entity.Skills.Buffs
{
	/// <summary>One inflictor's status on one Entity. What it does, and how it stacks and wears off, is StatusBlock's business.</summary>
	public class StatusBuff : Buff
	{
		public StatusType StatusType { get; }
		/// <summary>What its damage counts as, for Burn and Poison.</summary>
		public ElementType Element { get; }

		/// <summary>Seconds of damage owed but not yet dealt.</summary>
		internal float Owed;

		public StatusBuff(StatusType statusType, ddouble value, float seconds, IEntity caster = null, ElementType element = ElementType.None) : base(SkillsLib.GetStatusPlan(statusType), caster)
		{
			StatusType = statusType;
			BuffType = BuffType.StatusBuff;
			Element = element;
			Value = value;
			Duration = seconds;
		}

		/// <summary>Inflicted again by the same source: the clock restarts, the stronger dose stays, and it piles up if this status does that.</summary>
		internal void Renew(ddouble value, float seconds, int maxStacks)
		{
			Value = ddouble.Max(Value, value);
			Duration = System.Math.Max(Duration - Time, seconds);
			Time = 0;
			if (Stacks < maxStacks) Stacks++;
		}

		internal float Left => Duration - Time;
		internal void Pass(float time) => Time += time;
	}

	public enum StatusType
	{
		Stun,
		Poison,
		Freeze,
		Slow,
		Blind,
		Knockback,
		Burn,
		Paralyse,
		Confuse,
		Silence,
		Weak,
		Charm,
		Curse,
	}
}
