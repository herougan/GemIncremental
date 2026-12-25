using System;
using TowerDefence.Entity.Skills.Buffs;
using Util.Maths;

namespace GemTD
{
	// Everything about gems that is tuned as a whole. What one gem does is in GemTable.
	public static partial class Balance
	{
		#region Attacks

		/// <summary>What a splash does to everything but the enemy it was thrown at.</summary>
		public static double SplashShare = 0.7;
		/// <summary>What each further jump of a chain keeps of the one before.</summary>
		public static double ChainKeeps = 0.85;
		/// <summary>How far a beam reaches to either side of its line, in tiles, unless the gem says otherwise.</summary>
		public static float BeamHalfWidth = 0.35f;
		public static float ShotSpeed = 9f;
		/// <summary>Close enough to count as landed, in tiles.</summary>
		public static float ShotSize = 0.2f;

		#endregion Attacks

		#region Statuses

		public const int PoisonStacks = 5;
		/// <summary>Seconds of burn or poison dealt at a time.</summary>
		public const float StatusTick = 0.5f;

		/// <summary>Being frozen or stunned makes an enemy shrug off more of it for this long after it ends...</summary>
		public static float ControlImmunity = 1.2f;
		/// <summary>...and makes the next one last only this much as long, and the one after that this much again...</summary>
		public static double FatiguePerControl = 0.7;
		/// <summary>...with one step of that wearing off for every so many seconds left alone.</summary>
		public static float FatigueSeconds = 4f;
		/// <summary>Anything shorter doesn't take at all. Seconds, and tiles.</summary>
		public static float ShortestControl = 0.15f, ShortestShove = 0.05f;
		public static float KnockbackImmunity = 1f;

		/// <summary>The most a weakening status can come to, however strong the gem.</summary>
		public static double StatusCap(StatusType type) => type switch
		{
			StatusType.Slow => 0.6,
			StatusType.Curse => 0.5,
			_ => 0.8,
		};

		#endregion Statuses

		#region Levels

		/// <summary>What an aura is worth at a level, as a share of its table value: 1 at level 1, on its way to 2. A fraction can't grow like attack does, or a board of support gems would outrun everything.</summary>
		public static double AuraGrowth(int level) => 1 + (level - 1) / (level - 1 + AuraHalfway);
		public static double AuraHalfway = 100;

		/// <summary>The cost of a level goes up with the gem's tier as fast as what the level adds does.</summary>
		public static ddouble GemLevelCost(GemDef def, int level) =>
			TierPower(def.Tier) * GemLevelBaseCost * new ddouble(1, (level - 1) * Math.Log10(GemLevelCostGrowth));

		/// <summary>The cap follows the furthest round, so gold can't all go into one gem, but never holds back a player who spreads it.</summary>
		public static double LevelCapStart = 10, LevelCapPerTier = 5, LevelCapPerRound = 0.5;
		public static int GemLevelCap(int tier, int bestRound) => (int)(LevelCapStart + LevelCapPerTier * tier + LevelCapPerRound * bestRound);

		#endregion Levels

		#region Fusion and scrap

		/// <summary>
		/// Furthest round needed to fuse a gem of tier 1, 2, ... 7: a little ahead of when gifts reach that tier. Fusing
		/// climbs a tier for every two or three gems, so left alone a player with three gems a day is at the top in a month.
		/// </summary>
		public static readonly int[] FusionRounds = { 0, 0, 25, 118, 465, 1425, 2815 };

		public static bool CanFuseTier(int tier, int bestRound) => bestRound >= FusionRounds[Math.Clamp(tier, 1, MaxTier) - 1];

		/// <summary>The next tier that can't be fused yet, or 0 once all can.</summary>
		public static int NextFusionTier(int bestRound)
		{
			for (int tier = 1; tier <= MaxTier; tier++) if (!CanFuseTier(tier, bestRound)) return tier;
			return 0;
		}

		/// <summary>Levels a fusion loses off its best ingredient: one in this many, and never more than the most.</summary>
		public const int FusionLossOneIn = 20, FusionLossMost = 5;

		/// <summary>Dust for a level 1 basic; each tier is worth this much more, and each level a little.</summary>
		public static double ScrapBase = 1, ScrapPerTier = 2.2, ScrapPerLevel = 0.05;
		public static ddouble GemScrap(GemDef def, int level) => Math.Round(ScrapBase * Math.Pow(ScrapPerTier, def.Tier - 1) * (1 + ScrapPerLevel * (level - 1)));

		/// <summary>How strong a gem of this tier and level is meant to be, whatever its job: what fusion promises never to lower.</summary>
		public static ddouble GemStrength(GemDef def, int level) => TierPower(def.Tier) * new ddouble(1, (level - 1) * Math.Log10(GemAttackPerLevel));

		#endregion Fusion and scrap
	}
}
