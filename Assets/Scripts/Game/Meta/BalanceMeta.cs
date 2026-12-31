using System;
using Util.Maths;

namespace GemTD
{
	/// <summary>The meta side of Balance: what kills, clears and days are worth. Lists of rewards live in the quest, achievement and daily tables; what they add up to over a year is in Docs/balance/reward-budget.md.</summary>
	public static partial class Balance
	{
		#region Pace

		// The average player's furthest round by day (Docs/GDD.md, "The year"). Nothing in the game reads this:
		// it's what the reward budget and the year tests walk along.
		static readonly double[] paceDays = { 0, 1, 3, 7, 14, 30, 60, 90, 180, 270, 365 };
		static readonly double[] paceRounds = { 0, 40, 75, 130, 220, 430, 850, 1270, 2500, 3700, 4500 };

		public static double TargetRound(double day)
		{
			for (int i = 1; i < paceDays.Length; i++)
			{
				if (day > paceDays[i]) continue;
				double part = (day - paceDays[i - 1]) / (paceDays[i] - paceDays[i - 1]);
				return paceRounds[i - 1] + part * (paceRounds[i] - paceRounds[i - 1]);
			}
			return paceRounds[^1] + (day - paceDays[^1]) * 8.5;
		}

		/// <summary>First round at which a gift may be of tier 1, 2, ... 7: about when an average player can fuse that tier for themselves.</summary>
		static readonly int[] tierRounds = { 0, 10, 81, 430, 1270, 2500, 3700 };

		public static int GiftTier(int bestRound)
		{
			int tier = 1;
			while (tier < MaxTier && bestRound >= tierRounds[tier]) tier++;
			return tier;
		}

		/// <summary>Round from which the daily gem may bring the index-th of count types in a tier. Let out slowly, into the next tier's time, so there's still something never seen before in month ten.</summary>
		public static int GiftRound(int tier, int index, int count)
		{
			int from = tierRounds[tier - 1], to = tier + 1 < MaxTier ? tierRounds[tier + 1] : RoundsPerLap;
			return from + (to - from) * index / Math.Max(1, count);
		}

		/// <summary>A gift arrives part-levelled, so it can go straight on the board instead of starting over.</summary>
		public const double GiftLevelShare = 0.5, BigGiftLevelShare = 0.75;

		#endregion Pace

		#region Income

		// What an elite, a captain and a boss leave, and how it grows (DustScale), is in Balance.Forges.cs beside the prices it pays for.

		/// <summary>About what one cleared round brings in dust: its elite, and a tenth of a captain or boss. The unit dust rewards are written in.</summary>
		public static ddouble DustPerRound(double g) => DustScale(g) * (ddouble)(EliteDust + (CaptainDust * 0.9 + BossDust * 0.1) / RoundsPerStage);

		/// <summary>A cautious guess at gold per minute, for rewards before the run loop has measured a real rate.</summary>
		public static ddouble GoldPerMinuteGuess(double g) => GoldScale(g) * (ddouble)(BaseGold * KillsPerRound * 0.6);

		/// <summary>Prisms for the first clear of every second stage, and of the last stage of a zone.</summary>
		public const int StagePrisms = 1, ZonePrisms = 5, StagesPerPrism = 2;

		#endregion Income

		#region Offline

		/// <summary>A shorter gap than this is a slow frame or a phone call, not time away.</summary>
		public const double OfflineMinMinutes = 5;
		/// <summary>Of the dust the same time would have brought while playing, before OfflineEfficiency: a trickle.</summary>
		public const double OfflineDustShare = 0.05;
		public const double RoundMinutes = 2;
		/// <summary>However deep the Treasury goes, being away never beats playing.</summary>
		public const double OfflineMaxEfficiency = 1;

		#endregion Offline

		#region Compendium

		// Kills for levels 1 to 10. Bosses come one at a time and elites one a wave, so they have their own ladders.
		static readonly int[] commonKills = { 10, 30, 80, 200, 500, 1200, 3000, 7000, 15000, 30000 };
		static readonly int[] specialKills = { 5, 15, 40, 100, 250, 600, 1500, 3500, 7500, 15000 };
		static readonly int[] eliteKills = { 3, 8, 20, 50, 100, 200, 400, 800, 1500, 3000 };
		static readonly int[] bossKills = { 1, 2, 4, 7, 11, 16, 25, 40, 65, 100 };

		public const int CompendiumMaxLevel = 10;
		/// <summary>Extra damage per level against that enemy, and per level of anything from the same zone against all of that zone.</summary>
		public const double CompendiumOwnBonus = 0.04, CompendiumZoneBonus = 0.002;

		public static int[] CompendiumKills(EnemyRole role) => role switch
		{
			EnemyRole.Boss => bossKills,
			EnemyRole.Elite => eliteKills,
			EnemyRole.Special => specialKills,
			_ => commonKills,
		};

		#endregion Compendium
	}
}
