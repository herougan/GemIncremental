using Util.Maths;

namespace GemTD
{
	/// <summary>Income the forge tables are priced against. The year behind these numbers is in Docs/balance/power-budget.md.</summary>
	public static partial class Balance
	{
		/// <summary>
		/// The round each upgrade system arrives at, spread over the whole year: one every few minutes at first, then after two
		/// hours, days, weeks and months. What a round means in time for an ordinary player is measured by YearTest and
		/// PlayFirstDayTest; the times below are theirs.
		/// </summary>
		public static int ForgeOpens(ForgeId id) => id switch
		{
			ForgeId.Foundry => 2, // two and a half minutes
			ForgeId.Treasury => 6, // eight minutes
			ForgeId.Sanctum => 10, // twelve
			ForgeId.Attunement => 14, // a quarter of an hour
			ForgeId.Architect => 22, // twenty-one minutes
			ForgeId.Research => 45, // thirty-five minutes
			ForgeId.GemCutter => 104, // two hours
			ForgeId.Works => 140, // the fourth day
			ForgeId.Runeforge => 230, // two weeks
			ForgeId.Champion => 420, // a month
			ForgeId.StarChart => 920, // two months
			ForgeId.Crucible => 2440, // six months
			ForgeId.Dawn => 4600, // the last weeks of the year
			_ => 0,
		};

		/// <summary>What falls in its reach before a champion's first level, and how that grows with the square of its level; an elite counts for ten and a boss for a hundred.</summary>
		public static double ChampionFirst = 200, ChampionMore = 2;
		/// <summary>Attack it gains with every level.</summary>
		public static double ChampionPerLevel = 0.1;

		/// <summary>What a star gives its element for each tier of its gem; and every so many stars make a figure, which multiplies the lot.</summary>
		public static double StarLight = 0.015, StarFigure = 1.1;
		public const int StarsInFigure = 6;

		/// <summary>The lowest tier that leaves Essence.</summary>
		public const int MeltTier = 4;

		/// <summary>Light for a New Dawn, one more for every so many rounds past the least it takes, and how much further the next one asks for.</summary>
		public static double DawnLight = 10, DawnRounds = 25;
		public static int DawnEvery = 150;

		/// <summary>Average kills in one round, counted in common-enemy gold. Only used to price nodes and estimate income.</summary>
		public const double KillsPerRound = 90;

		/// <summary>What every kill's Gold is multiplied by, all upgrades together.</summary>
		public static double GoldGain => (1 + Game.NodeValue(ForgeId.Treasury, "gold_gain")) * (1 + Game.NodeValue(ForgeId.Works, "wheel_gold")) * (1 + Places.Gift(PlaceTable.Garden)) * (1 + Game.NodeValue(ForgeId.Dawn, "dawn_gold"));

		/// <summary>Dust from one elite at global round g. Climbs steadily rather than exponentially, so Dust stays a number a player can weigh up: about 45x over the first world.</summary>
		public static ddouble DustScale(double g) => 1 + g / DustRounds;
		public const double DustRounds = 25;

		/// <summary>Dust per kill, in elites.</summary>
		public const double EliteDust = 1, CaptainDust = 5, BossDust = 15;
	}
}
