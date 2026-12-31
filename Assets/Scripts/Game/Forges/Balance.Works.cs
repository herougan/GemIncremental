using System;
using Util.Maths;

namespace GemTD
{
	/// <summary>The machine hall's share of the tuning numbers. What its upgrades cost and give is in Works.cs.</summary>
	public static partial class Balance
	{
		/// <summary>What each machine counts to before it goes round once, before any upgrade.</summary>
		public static double CrushLoop = 10000, PressLoop = 3, WheelLoop = 25000, BenchLoop = 100, DialLoop = 60, OrreryLoop = 500, BellLoop = 4000, BoxLoop = 120, LoomLoop = 250;

		/// <summary>The rounds at which the machines are wheeled in.</summary>
		public static int CrushRound = 140, PressRound = 148, WheelRound = 160, BenchRound = 180, DialRound = 200, OrreryRound = 600, BellRound = 1500, BoxRound = 2200, LoomRound = 3200;

		/// <summary>A ring of the Bell sends another machine round as often as so many minutes of play do. By its pace and not by its loops, or it would feed on itself.</summary>
		public static double BellMinutes = 0.5;
		/// <summary>The longest run of clean rounds the Music Box counts, and how much more every machine makes for each doubling of its loops.</summary>
		public static int BoxRun = 20;
		public static double BoxGift = 0.15;
		/// <summary>What the Loom weaves with its ragman's part in: Dust worth this many rounds.</summary>
		public static double LoomDust = 12;

		/// <summary>What each loop of the Moon Dial adds to every gem's attack, on top of all the loops before it, and how much bigger that is for each biome cleared. This sets how many rounds a day the year runs at: the first number its spring, the second its autumn.</summary>
		public static double DialGift = 0.0037, DialPerBiome = 0.093;

		/// <summary>A minute with the game open counts on the Dial as itself and this many more, for up to so many minutes a day. This is what a long daily sitting is worth: 40 minutes a day turn it 1.14 times as fast as none, three hours 1.6 times, and never being away 1.8 times.</summary>
		public static double DialPlaying = 5, DialPlayDay = 240;

		/// <summary>An elite is this many ordinary kills to the Crushinator, a boss that many.</summary>
		public const double EliteCrush = 10, BossCrush = 250;

		/// <summary>A loop yields twice as much for every so many rounds of progress: work at the frontier is worth more.</summary>
		public static double YieldRounds = 500;
		public static ddouble YieldScale(double bestRound) => WorksYield * new ddouble(1, bestRound / YieldRounds * Math.Log10(2));
		/// <summary>What every loop brings is this much of the plain amount: the rest is what choosing the right part makes up for.</summary>
		public static double WorksYield = 0.45;

		/// <summary>What the four upgrades that turn machine money into attack add per level, and how many times over every tenth level makes it. The dial for the whole year: see Docs/balance/power-budget.md.</summary>
		public static double WorksStep = 0.05, WorksJump = 1.15;
		/// <summary>The same tenth-level jump for the upgrades that bring more of a machine's own money, and for the Wheel's Gold.</summary>
		public static double WorksMore = 1.5, WorksToll = 1.1;

		/// <summary>What the parts that go in the machines are worth (Fittings.cs). Played its own way, a part should be worth about half as much again early on and two to three times late; played against its grain, next to nothing.</summary>
		public const int FitNear = 3;
		public static double FitGate = 2, FitCore = 3, FitBig = 2.5, FitColour = 0.12, FitSpare = 0.03, FitRock = 0.08, FitNoRock = 0.16, FitWings = 4,
			FitLesson = 2, FitFusion = 0.2, FitHere = 0.1, FitAway = 0.05, FitInner = 2, FitOuter = 3, FitKind = 0.01, FitFinale = 3;
		/// <summary>The longest run with the Long Cylinder in, and the tier from which gems spin double with the Gold Shuttle.</summary>
		public const int FitLongRun = 40, FitFineTier = 6;

		/// <summary>The machines' pace while the player is away is a fading average over this many seconds of play.</summary>
		public const double WorksRateWindow = 600;
	}
}
