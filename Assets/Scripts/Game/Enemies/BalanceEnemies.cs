using System;
using Util.Maths;

namespace GemTD
{
	// Everything about enemies that is tuned as a whole. What one enemy does is in EnemyTable.
	public static partial class Balance
	{
		#region Enemy roles

		/// <summary>Health, damage to the Core and gold of each role, next to an average common of the same round. EnemyTable's own numbers are on top of these.</summary>
		public static double SpecialHealth = 1.5, EliteHealth = 7, BossHealth = 38;
		public static double SpecialAttack = 1.5, EliteAttack = 4, BossAttack = 10;
		public static double SpecialGold = 1.5, EliteGold = 6, BossGold = 30;

		public static double RoleHealth(EnemyRole role) => ByRole(role, SpecialHealth, EliteHealth, BossHealth);
		public static double RoleAttack(EnemyRole role) => ByRole(role, SpecialAttack, EliteAttack, BossAttack);
		public static double RoleGold(EnemyRole role) => ByRole(role, SpecialGold, EliteGold, BossGold);

		static double ByRole(EnemyRole role, double special, double elite, double boss) =>
			role == EnemyRole.Common ? 1 : role == EnemyRole.Special ? special : role == EnemyRole.Elite ? elite : boss;

		/// <summary>Damage multipliers for the elements an enemy is listed as weak to, or as resisting. Immune is 0.</summary>
		public static double WeakTakes = 1.5, ResistTakes = 0.6;

		/// <summary>How much of a slow, freeze, stun or push the big ones shrug off, unless the table says more.</summary>
		public static double EliteResist = 0.4, BossResist = 0.7;

		/// <summary>
		/// How much tougher a flyer counts than the same thing on foot: straight over the walls and rocks it spends far less
		/// time in anyone's range. Counted as equals, the first zone's bats were a wall that held players for weeks.
		/// </summary>
		public static double FlightToughness = 2;

		/// <summary>Defence at which a hit is halved, as in Entity.ApplyDamage.</summary>
		public const double ArmourHalf = 100;

		#endregion Enemy roles

		#region Rounds

		/// <summary>Enemies in a round, counted in average commons: starts at RoundSizeStart and settles at RoundSizeFull, most of the way there after RoundSizeRise rounds.</summary>
		public static double RoundSizeStart = 60, RoundSizeFull = 130, RoundSizeRise = 40;

		public static double RoundSize(double g) => RoundSizeFull - (RoundSizeFull - RoundSizeStart) * Math.Exp(-g / RoundSizeRise);

		/// <summary>Share of RoundSize in each of the waves before the last.</summary>
		public static double WaveShare = 0.045;
		/// <summary>Share of RoundSize in the last wave: with an elite, with a stage's captain, with the zone's boss. The first makes the round add up to 1.</summary>
		public static double EliteWaveShare = 0.145, CaptainWaveShare = 0.22, BossWaveShare = 0.45;

		public const int WaveMinCount = 3, WaveMaxCount = 12;
		/// <summary>Seconds a wave takes to arrive at 1x, from the smallest to the largest.</summary>
		public static float WaveSecondsSmall = 2.5f, WaveSecondsLarge = 4.5f;

		/// <summary>From World 2: chance that a group carries a modifier, and how much each further World adds. Two at most.</summary>
		public static double AffixChance = 0.45, AffixChancePerWorld = 0.2;
		/// <summary>Chance that one wave of a round brings back an enemy from an earlier zone.</summary>
		public static double ReturningChance = 0.35;

		#endregion Rounds

		#region Pressure on gems

		// The owner's rule: players can't aim, so nothing an enemy does to a gem may be long, stacked or a
		// surprise. TowerHexes enforces these whatever the enemy table asks for.
		public const double MaxRangeLoss = 0.4, MaxSpeedLoss = 0.4;
		public const float MaxDisable = 2f;
		/// <summary>After being knocked out a gem can't be knocked out again for this long.</summary>
		public const float DisableRest = 6f;
		/// <summary>How close to the marked spot a gem has to stand to be hit. Moving it one tile away is a dodge.</summary>
		public const float MarkRadius = 0.6f;

		#endregion Pressure on gems

		#region Fair play

		/// <summary>Seconds on the road before an enemy starts to ignore whatever holds it, and how long until it ignores it fully: no wave can last forever.</summary>
		public const float EnemyPatience = 90f, EnemyPatienceFades = 60f;
		/// <summary>After leaving smoke or a hiding place an enemy can't be hidden again for this long.</summary>
		public const float CoverRest = 2.5f;
		public const float MaxHaste = 4f;
		/// <summary>Health of the smallest thing that can split off or be summoned, as a share of its parent's.</summary>
		public const double SmallestSpawn = 0.02;

		#endregion Fair play
	}
}
