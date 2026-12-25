using System;
using Util.Maths;

namespace GemTD
{
	/// <summary>The machine hall's share of the tuning numbers. What its upgrades cost and give is in Works.cs.</summary>
	public static partial class Balance
	{
		/// <summary>What each machine counts to before it goes round once, before any upgrade.</summary>
		public static double CrushLoop = 10000, PressLoop = 3, WheelLoop = 25000, BenchLoop = 100, DialLoop = 60, OrreryLoop = 500;

		/// <summary>The rounds at which the machines are wheeled in.</summary>
		public const int CrushRound = 25, PressRound = 45, WheelRound = 90, BenchRound = 150, DialRound = 260, OrreryRound = 600;

		/// <summary>An elite is this many ordinary kills to the Crushinator, a boss that many.</summary>
		public const double EliteCrush = 10, BossCrush = 250;

		/// <summary>A loop yields twice as much for every so many rounds of progress: work at the frontier is worth more.</summary>
		public static double YieldRounds = 40;
		public static ddouble YieldScale(double bestRound) => new ddouble(1, bestRound / YieldRounds * Math.Log10(2));

		/// <summary>The machines' pace while the player is away is a fading average over this many seconds of play.</summary>
		public const double WorksRateWindow = 600;
	}
}
