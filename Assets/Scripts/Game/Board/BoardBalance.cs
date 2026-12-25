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
		public static double WaveSeconds = 12;
		/// <summary>With the field already clear the next wave comes early, but never sooner than this after the last kill.</summary>
		public static double EarlyWaveSeconds = 3;
		/// <summary>Breather between rounds, and the longer one after a stage.</summary>
		public static double RoundBreather = 4, StageBreather = 6;
		/// <summary>How long the cracked Core stays on screen before the stage starts over.</summary>
		public static double DefeatPause = 4;
		/// <summary>
		/// A round this long after its last wave arrived starts wearing the Core down, this share of its
		/// maximum per second. Without it, a boss that can't be killed but is always pushed back or frozen
		/// would hold an idle player on one round for ever.
		/// </summary>
		public static double OvertimeAfter = 180, OvertimeDrain = 0.02;

		/// <summary>What a common enemy takes at the least, as a share of the Core's full health; others in proportion to their attack.</summary>
		public static double LeakShare = 0.015;
		/// <summary>Seconds before the Core's thorn pulse can go off again.</summary>
		public static double ThornRest = 8;

		/// <summary>Furthest round needed for each speed: 1x, 2x, 3x.</summary>
		public static readonly int[] SpeedUnlockRounds = { 0, 10, 30 };

		/// <summary>Seconds of play that gold per minute looks back over, fading: long enough to smooth out bosses, short enough to notice an upgrade.</summary>
		public static double GoldRateWindow = 180;

		#endregion Round pace

		#region Mulligan

		public const int MulliganChoices = 3;
		public const int MulliganRerolls = 1;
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
