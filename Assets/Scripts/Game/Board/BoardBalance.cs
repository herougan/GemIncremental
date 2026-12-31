using System;

namespace GemTD
{
	/// <summary>The board's and the run's share of the tuning numbers. Kept out of Balance.cs only so several people can tune at once.</summary>
	public static partial class Balance
	{
		#region Round pace

		/// <summary>
		/// A wave follows the last this many seconds after it started, or once it has finished arriving,
		/// whichever is later. Waves overlap on the field: waiting for each to die first leaves dead air and
		/// makes a weak board's rounds twice as long as a strong one's.
		/// </summary>
		public static double WaveSeconds(int round) => 6 - 3 * Math.Exp(-round / 20.0);
		/// <summary>With the field already clear the next wave comes early, but never sooner than this after the last kill.</summary>
		public static double EarlyWaveSeconds = 1.5;
		/// <summary>Breather between rounds. Stages roll into each other with no more than this.</summary>
		public static double RoundBreather = 3;
		/// <summary>Waves that come again when a round is picked up from a save.</summary>
		public const int WavesAgain = 5;
		/// <summary>Stages lost when the Core breaks.</summary>
		public const int DefeatStages = 10;
		/// <summary>
		/// Rounds further behind the best than this aren't fought again on the way back up: they're swept past in a moment
		/// each, for their Gold and nothing else. After losing ten stages the player is back at the wall in a minute or two,
		/// and losing on purpose is never a way to earn.
		/// </summary>
		public const int SweepMargin = 5;
		public static double SweepSeconds = 1;
		/// <summary>Share of its health the Core gets back after each round.</summary>
		public static double RoundMend = 0.1;
		/// <summary>How long the cracked Core stays on screen before the stage starts over.</summary>
		public static double DefeatPause = 4;
		/// <summary>
		/// A round this long after its last wave arrived starts wearing the Core down, this share of its
		/// maximum per second. Without it, a boss that can't be killed but is always pushed back or frozen
		/// would hold an idle player on one round for ever.
		/// </summary>
		public static double OvertimeAfter = 180, OvertimeDrain = 0.02;

		/// <summary>What a common enemy takes at the least and at the most, as shares of the Core's full health; others in proportion to their attack.</summary>
		public static double LeakShare = 0.015, LeakCap = 0.1;
		/// <summary>Seconds before the Core's thorn pulse can go off again.</summary>
		public static double ThornRest = 8;

		/// <summary>Furthest round needed for each speed: 1x, 2x, 3x.</summary>
		public static readonly int[] SpeedUnlockRounds = { 0, 10, 30 };

		/// <summary>Seconds of play that gold per minute looks back over, fading: long enough to smooth out bosses, short enough to notice an upgrade.</summary>
		public static double GoldRateWindow = 180;

		#endregion Round pace

		#region Map size

		/// <summary>The first map of the game starts this small, and MapSize never goes below.</summary>
		/// <summary>The honeypot appears at this round, about this share of the walk out of the way, and keeps everyone this long.</summary>
		public static int LureRound = 100;
		public static double LureDetour = 0.35;
		public const float LureSeconds = 1;

		/// <summary>The furthest round at which the first stone that helps enemies turns up, then the second and the third, and how far along the way each lies.</summary>
		public static readonly int[] StoneRounds = { 240, 800, 2000 };
		public static readonly double[] StonePlaces = { 0.4, 0.7, 0.2 };
		public const float QuickFactor = 1.35f, QuickSeconds = 4, MendSeconds = 4;
		public static double WardShare = 0.12, MendShare = 0.05;

		/// <summary>Gems it takes to make a team, and to double it.</summary>
		public const int TeamSize = 3, TeamDouble = 6;
		/// <summary>How much better a plot looks to a gem that finds its own place, for each of up to two neighbours of its element.</summary>
		public static double KinPull = 0.08;
		/// <summary>How far around each of its gems a team works, in tiles.</summary>
		public static float TeamReach = 2.5f;
		/// <summary>Half seconds between two waves of an Undertow.</summary>
		public const int UndertowTurns = 12;
		/// <summary>Prisms for the first team of an element, and for the first time it's doubled.</summary>
		public const int TeamPrisms = 1, TeamDoublePrisms = 2;

		/// <summary>One in so many of a wave comes through the place next door, on the maps that have one.</summary>
		public const int PlaceShare = 4;
		/// <summary>What each place does: Gold in the garden, Dust per head at the market (in elites), how many a kill in the clockworks counts for, attack in the hothouse and reach at the observatory.</summary>
		public static double GardenGold = 1.5, MarketDust = 0.03, ClockworkCount = 3, HothouseAttack = 0.5, ObservatoryRange = 0.3;
		/// <summary>How many must fall in a place for its first level, and how many times more for each one after.</summary>
		public static double PlaceFalls = 250, PlaceFallsGrowth = 1.4;
		/// <summary>What a level gives for good, everywhere.</summary>
		public static double GardenGift = 0.1, MarketGift = 0.1, ClockworkGift = 0.05, HothouseGift = 0.15, ObservatoryGift = 0.1;

		/// <summary>How far a road through the air bends aside, as a share of its length.</summary>
		public const float SkyBend = 0.22f;

		public const int MapStartWidth = 9, MapStartHeight = 8, MapLeastPlots = 10, MapLeastRocks = 8;
		public const int MapMostWidth = 28, MapMostHeight = 21;
		/// <summary>The map as drawn is reached at this round. From there on it's one strip a biome.</summary>
		public const int MapWholeRound = 200;

		#endregion Map size

		#region Mulligan

		public const int MulliganChoices = 3;
		public const int MulliganRerolls = 1;
		/// <summary>The first stages are long for someone new, so clearing these rounds for the first time earns a pick as well.</summary>
		public static readonly int[] EarlyPicks = { 5, 10, 15, 30 };
		/// <summary>Repeat clears earn a pick only this often in real time, and unused ones pile up only this high: that is what stops an easy stage being a gem mine.</summary>
		public static double RepeatPickHours = 12;
		public const int RepeatPickBank = 2;
		/// <summary>Repeat clears count only this close to the furthest stage.</summary>
		public const int RepeatPickStages = 3;
		/// <summary>
		/// How likely each tier is, counted down from the best tier the player owns: that tier, one below,
		/// two below, and so on. A repeat clear starts RepeatPickStepsDown lower.
		/// </summary>
		public static readonly double[] PickTierWeights = { 0.12, 0.38, 0.30, 0.14, 0.06 };
		public const int RepeatPickStepsDown = 2;
		/// <summary>A gem that completes a recipe the player otherwise has everything for is this many times likelier.</summary>
		public static double PickFitsRecipe = 3;

		#endregion Mulligan
	}
}
