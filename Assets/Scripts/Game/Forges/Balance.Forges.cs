using Util.Maths;

namespace GemTD
{
	/// <summary>Income the forge tables are priced against. The year behind these numbers is in Docs/balance/power-budget.md.</summary>
	public static partial class Balance
	{
		/// <summary>Average kills in one round, counted in common-enemy gold. Only used to price nodes and estimate income.</summary>
		public const double KillsPerRound = 90;

		/// <summary>What every kill's Gold is multiplied by, all upgrades together.</summary>
		public static double GoldGain => (1 + Game.NodeValue(ForgeId.Treasury, "gold_gain")) * (1 + Game.NodeValue(ForgeId.Works, "wheel_gold")) * (1 + Places.Gift(PlaceTable.Garden));

		/// <summary>Dust from one elite at global round g. Climbs steadily rather than exponentially, so Dust stays a number a player can weigh up: about 45x over the first world.</summary>
		public static ddouble DustScale(double g) => 1 + g / DustRounds;
		public const double DustRounds = 25;

		/// <summary>Dust per kill, in elites.</summary>
		public const double EliteDust = 1, CaptainDust = 5, BossDust = 15;
	}
}
