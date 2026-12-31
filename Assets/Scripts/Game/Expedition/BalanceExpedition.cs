using System;

namespace GemTD
{
	// Everything about the rogue-lite that is tuned as a whole. Relics, curios and the Hall have their own
	// tables. Nothing here reads the main game's curves for health, attack or gold, so tuning the year can't
	// move an expedition's difficulty. Checked by Headless/run.sh ExpeditionBalanceTest.
	public static partial class Balance
	{
		#region The route

		/// <summary>The main game's round that opens the mode: by then placing, fusing and rocks are familiar.</summary>
		public const int ExpeditionOpensAt = 10;
		public const int ExpeditionActs = 3;
		/// <summary>Rooms from the first fight of an act to its boss, both counted.</summary>
		public const int ExpeditionRows = 9;
		public const int ExpeditionLanes = 3;
		/// <summary>The row where every lane has a chest, and the one before the boss, where every lane has a camp.</summary>
		public const int ExpeditionChestRow = 4, ExpeditionCampRow = 7;
		/// <summary>Chance that a room also leads one lane over.</summary>
		public static double ExpeditionCrossing = 0.45;
		/// <summary>How the other rooms are dealt: fight, elite, shop, curio.</summary>
		public static readonly double[] ExpeditionRooms = { 0.46, 0.18, 0.14, 0.22 };

		#endregion The route

		#region Fights

		/// <summary>Enemy health at a depth (rooms from the start, 0 to 26), next to the first fight's.</summary>
		public static double ExpeditionHealth(int depth) => Math.Pow(ExpeditionHealthGrowth, depth) * (1 + 0.05 * depth) * (depth < ExpeditionRows ? 1 + ExpeditionEarly * depth / ExpeditionRows : 1 + ExpeditionLater);
		public static double ExpeditionHealthGrowth = 1.20;
		/// <summary>On top of that: up to the first over the first act, and the second from then on. By then there are relics, cuts and fused gems.</summary>
		public static double ExpeditionEarly = 0.15, ExpeditionLater = 0.6;
		public static double ExpeditionAttack(int depth) => 1 + 0.045 * depth;
		/// <summary>Gold for a wave, next to the first fight's. Levels cost a third more each time, so this has to grow as well.</summary>
		public static double ExpeditionGold(int depth) => Math.Pow(ExpeditionGoldGrowth, depth);
		public static double ExpeditionGoldGrowth = 1.20, ExpeditionGoldBase = 1.7;

		/// <summary>Waves in a fight, an elite's and a boss's; the last wave of the latter two is the big one.</summary>
		public const int FightWaves = 3, EliteWaves = 4, BossWaves = 5;
		/// <summary>Seconds from one wave to the next at the most, and at the least once the field is clear.</summary>
		public static double ExpeditionWaveSeconds = 12, ExpeditionEarlyWave = 3;
		/// <summary>A wave's size in average commons, on the first row and the last.</summary>
		public static double ExpeditionWaveFirst = 13, ExpeditionWaveLast = 18;
		/// <summary>The very first fight, met with three gems and nothing else, is this much of its size.</summary>
		public static double FirstFight = 0.65;
		public static double EliteWaveSize = 1.3, BossWaveSize = 2.1;
		/// <summary>Enemies quicker than this (tiles a second) count for more of a wave, by how much quicker to this power.</summary>
		public static double ExpeditionWalk = 1.2, ExpeditionHaste = 1.2;
		/// <summary>What the rank and file do to the Core, next to elites and bosses: a few getting through should hurt, not end it.</summary>
		public static double CommonAttack = 0.6;

		#endregion Fights

		#region What a run starts with and earns

		public const double ExpeditionCore = 20;
		public const int ExpeditionSlots = 4, ExpeditionStorage = 12, ExpeditionRocks = 3;
		public const double ExpeditionStartGold = 60;
		/// <summary>Dust is the shops' money. Scrapping a gem gives some too.</summary>
		public static double FightDust = 5, EliteFightDust = 12, BossFightDust = 25;
		public const int ExpeditionChoices = 3, ExpeditionRerolls = 1;
		/// <summary>How likely each tier is to turn up, by act.</summary>
		public static readonly double[][] ExpeditionTiers =
		{
			new[] { 0.78, 0.22 },
			new[] { 0.30, 0.48, 0.20, 0.02 },
			new[] { 0.10, 0.38, 0.36, 0.13, 0.03 },
			new[] { 0.04, 0.20, 0.36, 0.26, 0.11, 0.03 },
		};
		/// <summary>Gems found later come with some levels on them, or the first ones would always be the best.</summary>
		public static int ExpeditionGemLevel(int depth) => 1 + depth * 2 / 3;
		/// <summary>The most a gem can be levelled at a depth.</summary>
		public static int ExpeditionLevelCap(int depth) => 6 + depth;
		/// <summary>Share of the Core that comes back at a camp, and after an act's boss.</summary>
		public static double CampHeal = 0.35, BossHeal = 0.5;
		public const int CampLevels = 3;

		public static double GemPrice(int tier) => 7 * Math.Pow(1.75, tier - 1);
		public static double RelicPrice(RelicRarity rarity) => rarity == RelicRarity.Rare ? 38 : 22;
		public const double HealPrice = 14, HealBought = 5;

		#endregion What a run starts with and earns

		#region Flasks, cuts, omens and dares

		public const int FlaskPockets = 2;
		/// <summary>Chance that an ordinary fight leaves a flask behind. An elite always does.</summary>
		public static double FlaskChance = 0.22;
		public const double FlaskPrice = 11;
		/// <summary>Without a rare relic in this many offers, the next one has one. Said on the card, so bad luck has an end in sight.</summary>
		public const int RareAtLatest = 3;
		public const int CutChoices = 3;
		/// <summary>Chance that a fight or an elite on the route has an omen, and at HeatOmens.</summary>
		public static double OmenChance = 0.30, OmenChanceHot = 0.75;
		/// <summary>How much more dust a dare pays for each act behind it.</summary>
		public static double DarePerAct = 0.35;

		#endregion Flasks, cuts, omens and dares

		#region Further on

		/// <summary>After the third act the road goes on for whoever wants to know how far. Every act of it is this much tougher on top of its depth, so it always ends.</summary>
		public static double BeyondHealth = 1.45;
		/// <summary>Share of the usual echoes earned out there.</summary>
		public static double BeyondEchoes = 0.5;

		public const int ScoreRoom = 100, ScoreElite = 150, ScoreBoss = 500, ScoreFlawless = 60, ScoreDare = 40, ScoreWin = 1000;
		public const double ScorePerHeat = 0.10;

		#endregion Further on

		#region Words

		/// <summary>What a worn word gives: attack first, then the other three, by grade.</summary>
		public static readonly double[][] WordGift = { new[] { 0.05, 0.08, 0.12 }, new[] { 0.03, 0.05, 0.08 } };
		public const int WordSilverHeat = 3, WordGoldHeat = 8;
		public const int WordPlaces = 1, WordPlacesMost = 5, WordsPerPlace = 3, WordsRemembered = 60;
		public const int DailyEchoes = 6, DailyEchoesPerDay = 2;

		#endregion Words

		#region Heat and echoes

		public static double HeatHealthEach = 0.15;
		public const int MostHeat = 15;
		public static double HeatHealth(int heat) => 1 + HeatHealthEach * heat;
		/// <summary>From this heat on: elites carry a modifier; shops charge more; camps mend less; ordinary waves may carry one too; the boss does; picks lose a reroll; the Core is smaller; most fights have an omen; fights leave less dust; and bring a wave more.</summary>
		public const int HeatElites = 2, HeatPrices = 3, HeatCamps = 5, HeatWaves = 7, HeatBosses = 9, HeatRerolls = 11, HeatCore = 12, HeatOmens = 13, HeatDust = 14, HeatWaveMore = 15;
		public const double HeatCoreLost = 4, HeatDustKept = 0.7;

		public static int EchoesForRoom(int act) => 1 + act;
		public const int EchoesForElite = 3, EchoesForBoss = 10, EchoesForWin = 30;
		public static double HeatEchoes(int heat) => 1 + 0.2 * heat;

		#endregion Heat and echoes
	}
}
