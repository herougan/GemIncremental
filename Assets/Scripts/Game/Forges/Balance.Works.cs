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
		public static int CrushRound = 25, PressRound = 45, WheelRound = 90, BenchRound = 150, DialRound = 190, OrreryRound = 600;

		/// <summary>What each loop of the Moon Dial adds to every gem's attack, on top of all the loops before it, and how much bigger that is for each biome cleared. This sets how many rounds a day the year runs at: the first number its spring, the second its autumn.</summary>
		public static double DialGift = 0.0038, DialPerBiome = 0.11;

		/// <summary>A minute with the game open counts on the Dial as itself and this many more, for up to so many minutes a day. This is what a long daily sitting is worth: 40 minutes a day turn it 1.14 times as fast as none, three hours 1.6 times, and never being away 1.8 times.</summary>
		public static double DialPlaying = 5, DialPlayDay = 240;

		/// <summary>An elite is this many ordinary kills to the Crushinator, a boss that many.</summary>
		public const double EliteCrush = 10, BossCrush = 250;

		/// <summary>A loop yields twice as much for every so many rounds of progress: work at the frontier is worth more.</summary>
		public static double YieldRounds = 500;
		public static ddouble YieldScale(double bestRound) => new ddouble(1, bestRound / YieldRounds * Math.Log10(2));

		/// <summary>What the four upgrades that turn machine money into attack add per level, and how many times over every tenth level makes it. The dial for the whole year: see Docs/balance/power-budget.md.</summary>
		public static double WorksStep = 0.05, WorksJump = 1.15;
		/// <summary>The same tenth-level jump for the upgrades that bring more of a machine's own money, and for the Wheel's Gold.</summary>
		public static double WorksMore = 1.5, WorksToll = 1.1;

		/// <summary>The machines' pace while the player is away is a fading average over this many seconds of play.</summary>
		public const double WorksRateWindow = 600;
	}
}
