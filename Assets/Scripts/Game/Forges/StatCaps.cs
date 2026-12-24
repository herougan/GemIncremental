using System;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Limits on the stats that would break the simulation if they ran away: shots per second (each one is
	/// an object in flight) and range (which would cover the map). Applied by Entity.GetStat after every
	/// bonus is in, whatever it came from, so no forge, rune, aura or buff has to know about them.
	///
	/// Soft first: up to Soft times the gem's own value a bonus counts in full, then less and less, never
	/// passing Hard. A late bonus still does something, and the most anything can reach is known.
	/// </summary>
	public static class StatCaps
	{
		public const double SpeedSoft = 2.0, SpeedHard = 4.0;
		/// <summary>Shots a second. TickManager steps at 50 a second and the game runs at up to 3x.</summary>
		public const double SpeedMost = 12;
		public const double RangeSoft = 1.4, RangeHard = 2.0;
		/// <summary>Tiles.</summary>
		public const double RangeMost = 8;
		public const double CritChanceMost = 1;

		/// <summary>value after its caps, given what it was before any bonus.</summary>
		public static ddouble Limit(StatType type, ddouble raw, ddouble value)
		{
			switch (type)
			{
				case StatType.AttackSpeed: return Squeeze((double)raw, (double)value, SpeedSoft, SpeedHard, SpeedMost);
				case StatType.Range: return Squeeze((double)raw, (double)value, RangeSoft, RangeHard, RangeMost);
				case StatType.CritChance: return Math.Min(CritChanceMost, (double)value);
				default: return value;
			}
		}

		static double Squeeze(double raw, double value, double soft, double hard, double most)
		{
			// Never below raw: a gem whose own table value is past the ceiling keeps it.
			double ceiling = Math.Max(raw, most);
			if (raw <= 0 || value <= raw * soft) return Math.Min(value, ceiling);
			double room = hard - soft;
			double over = value / raw - soft;
			return Math.Min(raw * (soft + room * (1 - Math.Exp(-over / room))), ceiling);
		}
	}
}
