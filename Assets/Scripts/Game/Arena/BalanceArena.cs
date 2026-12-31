using System;

namespace GemTD
{
	// Everything about the battles that is tuned as a whole. How much health each enemy gets there is in ArenaWeights.
	public static partial class Balance
	{
		#region Arena

		/// <summary>What everyone fights with: this many gems, rocks and waves, each gem and each enemy only once.</summary>
		public const int ArenaGems = 8, ArenaRocks = 5, ArenaWaves = 6;
		/// <summary>At most, among the waves.</summary>
		public const int ArenaElites = 1, ArenaBosses = 1;

		/// <summary>A wave's size in average commons.</summary>
		public static double ArenaWaveSize = 10;
		/// <summary>Turns the size into health, so that a sensible defence lets a bit less than half of a sensible warband through. `ArenaBalanceTest level` measures it.</summary>
		public static double ArenaHealth = 5;

		/// <summary>
		/// How much stronger each tier is than the last. In the main game it's PowerPerTier, but there a tier takes weeks. Here a
		/// gem that took long to find is a nice thing to have, and never the reason somebody loses.
		/// </summary>
		public static double ArenaPerTier = 1.08;

		/// <summary>The Core's health in a battle, and so the most damage a warband can do: an equal part of it from each wave.</summary>
		public const double ArenaCore = 100;

		/// <summary>Seconds before the first wave, between waves at the most, and after one has been dealt with.</summary>
		public const double ArenaLeadIn = 2, ArenaWaveGap = 11, ArenaClearGap = 1.5;
		/// <summary>A minute after the last wave, whoever is still walking has been stopped.</summary>
		public const double ArenaLastCall = 60;
		public const double ArenaPause = 2;

		#endregion Arena

		#region Rating

		public const int ArenaStartRating = 1000, ArenaLowestRating = 100;
		/// <summary>The most a single battle can move a rating.</summary>
		public const int ArenaStakes = 32;

		/// <summary>The rating each league begins at. A league once reached is never lost.</summary>
		public static readonly int[] LeagueFrom = { 0, 1050, 1120, 1200, 1300, 1420, 1560, 1720 };
		public static readonly string[] LeagueNames = { "Pebble", "Quartz", "Amber", "Garnet", "Opal", "Sapphire", "Ruby", "Diamond" };

		/// <summary>How many grounds and charms are open in each league.</summary>
		public static readonly int[] LeagueGrounds = { 3, 4, 5, 7, 8, 9, 11, 12 }, LeagueCharms = { 3, 4, 6, 7, 9, 10, 11, 12 };

		public static int LeagueOf(int rating)
		{
			int league = 0;
			while (league + 1 < LeagueFrom.Length && rating >= LeagueFrom[league + 1]) league++;
			return league;
		}

		/// <summary>What a result does to the rating: the usual sum of chess, where beating someone stronger counts for more. Outcome is 1, 0.5 or 0.</summary>
		public static int RatingChange(int mine, int theirs, double outcome)
		{
			double expected = 1 / (1 + Math.Pow(10, (theirs - mine) / 400.0));
			int change = (int)Math.Round(ArenaStakes * (outcome - expected));
			return outcome >= 1 ? Math.Max(1, change) : outcome <= 0 ? Math.Min(-1, change) : change;
		}

		#endregion Rating

		#region Rewards for the main game

		/// <summary>The first wins of a day pay: enough to be worth a visit, too little to be a duty.</summary>
		public const int ArenaPaidWins = 3;
		/// <summary>Rounds' worth of Dust for each of them.</summary>
		public static double ArenaWinDust = 1;
		/// <summary>Prisms, once, for each league reached.</summary>
		public static int ArenaLeaguePrisms = 2;
		/// <summary>The main game's furthest round at which the Arena opens: by then the player has met rocks, fusing and a stage's captain.</summary>
		public static int ArenaOpensAt = 10;

		#endregion Rewards for the main game
	}
}
