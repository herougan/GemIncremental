using System;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Every tuning number and curve that more than one system reads. Costs and effects of single forge
	/// nodes, gems and enemies live in their own tables; anything about pace lives here, so balancing the
	/// year (see Docs/GDD.md) is an edit to this file and those tables, never to logic.
	/// </summary>
	public static partial class Balance
	{
		#region Structure

		// The owner's numbers: 20 waves a round, 20 rounds a stage, 20 stages a biome ("zone" in the code), 5 biomes a world.
		public const int WavesPerRound = 20;
		public const int RoundsPerStage = 20;
		public const int StagesPerZone = 20;
		public const int RoundsPerZone = RoundsPerStage * StagesPerZone;
		public const int ZonesPerWorld = 5;
		public const int RoundsPerWorld = RoundsPerZone * ZonesPerWorld;
		/// <summary>Biomes there are to visit. After the last the first comes round again, harder: a lap.</summary>
		public const int ZoneCount = 12;
		public const int RoundsPerLap = RoundsPerZone * ZoneCount;

		#endregion Structure

		#region Enemies

		/// <summary>Rounds it takes the late game to double enemy health.</summary>
		public const double RoundsPerDoubling = 10;

		public static double BaseHealth = 20;
		public static double BaseAttack = 1;
		public static double BaseGold = 1;

		/// <summary>2^(rounds/10), safe at any round: built from its log rather than through Math.Pow, which overflows near round 10,000.</summary>
		public static ddouble Doublings(double rounds) => new ddouble(1, rounds / RoundsPerDoubling * Math.Log10(2));

		/// <summary>Health multiplier at global round g (0-based). The polynomial leads early; past about round 60 the exponential does, and growth tends to exactly 2x per 10 rounds.</summary>
		public static ddouble HealthScale(double g) => (ddouble)(0.15 * g + 0.01 * g * g) + Doublings(g) * FirstMonth(g) * SecondMonth(g);

		/// <summary>
		/// Health climbs faster than its final pace for its first thousand rounds or so, by this many times in all. That's when slots,
		/// tiers, runes and research all arrive together, and without it the player runs through three zones in a weekend.
		/// </summary>
		public static double EarlyRise = 95, EarlyRiseRounds = 600;
		static double FirstMonth(double g) => 1 + (EarlyRise - 1) * (1 - Math.Exp(-(g / EarlyRiseRounds) * (g / EarlyRiseRounds)));

		/// <summary>The same again around the second month, for what gem teams, the champion and the star chart bring. Steep, so the first month hardly feels it.</summary>
		public static double MidRise = 100, MidRiseRounds = 1050;
		static double SecondMonth(double g) => 1 + (MidRise - 1) * (1 - Math.Exp(-Math.Pow(g / MidRiseRounds, 6)));

		/// <summary>1.1x per 10 rounds once the small linear head start has washed out.</summary>
		public static ddouble AttackScale(double g) => (ddouble)(0.02 * g) + new ddouble(1, g / RoundsPerDoubling * Math.Log10(1.1));

		/// <summary>Gold multiplier per kill at global round g. Grows a little slower than health, which is what makes each step take longer than the last.</summary>
		public static ddouble GoldScale(double g) => (ddouble)(0.12 * g) + new ddouble(1, g / RoundsPerDoubling * Math.Log10(1.9));

		#endregion Enemies

		#region Run

		public const double StartingCoreHealth = 20;
		public const double StartingGold = 50;
		public const string StarterGem = "ruby";
		public const int StartingBoardSlots = 4;
		public const int StartingStorageSlots = 12;
		public const int StartingRocks = 3;

		#endregion Run

		#region Gems

		public const int MaxTier = 7;
		/// <summary>Power of a gem relative to the tier below it at the same level.</summary>
		public static double PowerPerTier = 2.2;

		public static double GemAttackPerLevel = 1.10;
		public static double GemLevelCostGrowth = 1.31;
		public static double GemLevelBaseCost = 5;

		public static double GemBaseAttack = 6;

		/// <summary>A gem's own Attack before any forge, rune or aura.</summary>
		public static ddouble GemAttack(GemDef def, int level) =>
			TierPower(def.Tier) * (ddouble)(GemBaseAttack * def.Power) * new ddouble(1, (level - 1) * Math.Log10(GemAttackPerLevel));

		public static ddouble TierPower(int tier) => new ddouble(1, (tier - 1) * Math.Log10(PowerPerTier));

		#endregion Gems

		#region Offline

		public const double OfflineEfficiency = 0.5;
		public const double OfflineCapHours = 8;

		#endregion Offline
	}
}
