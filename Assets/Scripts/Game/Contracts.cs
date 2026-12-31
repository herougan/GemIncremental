using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	// What the UI, quests, save and tests may call. Each interface has one implementer, registered on
	// Game at boot. The UI only ever talks to these, so it can be built and tested against fakes.

	#region Money

	/// <summary>The first three are money. Crystal to Star are what the machines of the Machine Hall make, and only spent there; the last three belong to the Champion, the Crucible and the New Dawn.</summary>
	public enum CurrencyKind { Gold, Dust, Prism, Crystal, Mile, Spark, Star, Valor, Essence, Light }

	public interface IWallet
	{
		ddouble Get(CurrencyKind kind);
		bool CanAfford(CurrencyKind kind, ddouble amount);
		void Add(CurrencyKind kind, ddouble amount);
		/// <summary>False, and nothing spent, if there isn't enough.</summary>
		bool TrySpend(CurrencyKind kind, ddouble amount);
		event Action<CurrencyKind> Changed;
	}

	#endregion Money

	#region Gems

	/// <summary>One gem the player owns. It outlives a lost run; the Tower on the field is built from it.</summary>
	[Serializable]
	public class GemInstance
	{
		public string Uid = Guid.NewGuid().ToString("N");
		public string DefId;
		public int Level = 1;
		public bool OnBoard;
		/// <summary>Tile, only meaningful while OnBoard.</summary>
		public int X, Y;
		/// <summary>Uids of socketed runes.</summary>
		public List<string> Runes = new();
		/// <summary>Never offered for fusing or scrapping while set.</summary>
		public bool Locked;
		public bool IsNew = true;

		public GemDef Def => GemLibrary.Get(DefId);
		public Vector2Int Tile => new Vector2Int(X, Y);
	}

	public enum GrantReason { Starter, Daily, Mulligan, Quest, Achievement, Trophy, Fusion, Other, Woven }

	public interface IInventory
	{
		IReadOnlyList<GemInstance> All { get; }
		IEnumerable<GemInstance> OnBoard { get; }
		IEnumerable<GemInstance> Stored { get; }
		int BoardSlots { get; }
		int StorageSlots { get; }
		/// <summary>Always succeeds: with storage full the gem waits in Overflow until there's room, never lost.</summary>
		GemInstance Grant(string defId, GrantReason reason, int level = 1);
		IReadOnlyList<GemInstance> Overflow { get; }
		bool HasDiscovered(string defId);
		int DiscoveredCount { get; }
		ddouble ScrapValue(GemInstance gem);
		/// <summary>Turns a stored, unlocked gem into Dust.</summary>
		bool Scrap(GemInstance gem);
		event Action Changed;
	}

	public interface IGemLevels
	{
		int MaxLevel(GemInstance gem);
		ddouble Cost(GemInstance gem, int levels = 1);
		/// <summary>How many levels the player can afford right now, up to the cap.</summary>
		int Affordable(GemInstance gem);
		bool LevelUp(GemInstance gem, int levels = 1);
		/// <summary>Effective values with every bonus in, for display: Attack, AttackSpeed, Range, CritChance, CritDamage.</summary>
		ddouble Stat(GemInstance gem, StatType stat);
		ddouble DamagePerSecond(GemInstance gem);
	}

	public class FusionOption
	{
		public GemDef Result;
		/// <summary>One entry per ingredient slot: every owned gem that could fill it.</summary>
		public List<List<GemInstance>> Slots = new();
	}

	public interface IFusion
	{
		/// <summary>Everything that can be fused right now from board, storage and overflow.</summary>
		IReadOnlyList<FusionOption> Available();
		/// <summary>Recipes that use this gem type, whether or not they can be made yet.</summary>
		IReadOnlyList<GemDef> UsesOf(string defId);
		/// <summary>The ingredients that would be consumed: the anchor if given, then the least valuable for each other slot. Null if it can't be made.</summary>
		List<GemInstance> Preview(FusionOption option, GemInstance anchor = null);
		int ResultLevel(FusionOption option, GemInstance anchor = null);
		/// <summary>Consumes and creates. Lands on the anchor's tile if it's on the board, else in storage.</summary>
		GemInstance Fuse(FusionOption option, GemInstance anchor = null);
	}

	#endregion Gems

	#region Board and run

	public interface IBoard
	{
		TowerDefence.Map.Map Map { get; }
		Vector3 TileToWorld(Vector2Int tile);
		Vector2Int WorldToTile(Vector3 world);

		GemInstance GemAt(Vector2Int tile);
		/// <summary>Null if allowed, else the reason in player words.</summary>
		string WhyNotPlace(GemInstance gem, Vector2Int tile);
		/// <summary>From storage or overflow, or a move if it's already on the board. Dropping onto another gem swaps the two.</summary>
		bool Place(GemInstance gem, Vector2Int tile);
		string WhyNotStore(GemInstance gem);
		bool Store(GemInstance gem);

		int RocksPlaced { get; }
		int RockLimit { get; }
		bool HasRock(Vector2Int tile);
		/// <summary>Null if allowed. A rock may never leave a source, or a living walker, without a route to the Core.</summary>
		string WhyNotRock(Vector2Int tile);
		bool PlaceRock(Vector2Int tile);
		bool RemoveRock(Vector2Int tile);

		/// <summary>The route ground enemies walk from each source, for the path preview.</summary>
		IReadOnlyList<IReadOnlyList<Vector2Int>> Routes { get; }
		/// <summary>The routes if a rock went here, or null if it's refused.</summary>
		IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int tile);
		/// <summary>The roads flyers take, one from each source.</summary>
		IReadOnlyList<IReadOnlyList<Vector3>> SkyRoads => Array.Empty<IReadOnlyList<Vector3>>();
		/// <summary>How many more gems ought to reach those roads, and moving that many there.</summary>
		int SkyGap => 0;
		bool GuardSky() => false;
		/// <summary>There's a place next door, and no gem in it that shoots.</summary>
		bool NextDoorEmpty => false;
		/// <summary>Moves one of the better gems there, and says which. Null if it's best left alone.</summary>
		GemInstance MindNextDoor() => null;
		/// <summary>The stone or the honeypot on this tile.</summary>
		Spot? SpotAt(Vector2Int tile) => null;

		event Action Changed;
	}

	/// <summary>One gem that learns from whoever falls in its reach.</summary>
	public interface IChampion : IForge
	{
		GemInstance Gem { get; }
		int Level { get; }
		double Learned { get; }
		double NextAt { get; }
		/// <summary>Makes this gem the champion; the level stays with the title.</summary>
		bool Name(GemInstance gem);
		/// <summary>Takes every talent back and returns its Valor.</summary>
		void Forget();
		event Action<int> Levelled;
	}

	/// <summary>All gems of one element, the found ones lit.</summary>
	public class Constellation
	{
		public ElementType Element;
		public string Name;
		public List<GemDef> Gems;
		public HashSet<string> Lit;
		/// <summary>Tiers of all lit stars added up.</summary>
		public int Light;
	}

	public interface IStarChart : IForge
	{
		IReadOnlyList<Constellation> Sky { get; }
		IReadOnlyList<ElementType> Followed { get; }
		/// <summary>How many can be followed at once.</summary>
		int Signs { get; }
		double Worth(ElementType element);
		bool Follow(ElementType element);
	}

	public interface ICrucible : IForge
	{
		/// <summary>Null if allowed, else the reason in player words.</summary>
		string WhyNotMelt(GemInstance gem);
		/// <summary>The Essence this gem would leave.</summary>
		double Leaves(GemInstance gem);
		bool Melt(GemInstance gem);
	}

	public interface IDawn : IForge
	{
		int Dawns { get; }
		int NextAt { get; }
		bool CanRise { get; }
		/// <summary>The Light a dawn would bring now.</summary>
		double Brings { get; }
		bool Rise();
	}

	/// <summary>The small places next door: see PlaceTable.</summary>
	public interface IPlaces
	{
		/// <summary>The one beside the map now, or null.</summary>
		PlaceDef Here { get; }
		int Level(PlaceDef place);
		/// <summary>Fallen there since its last level, and how many the next one takes.</summary>
		double Fallen(PlaceDef place);
		double NextAt(PlaceDef place);
		double Progress(PlaceDef place, PlaceGoal goal);
		bool IsDone(PlaceDef place, PlaceGoal goal);
		event Action Changed;
		event Action<PlaceDef> Levelled;
		event Action<PlaceDef, PlaceGoal, Reward> GoalDone;
	}

	/// <summary>Gems of one element that touch: see TeamTable.</summary>
	public interface ITeams
	{
		/// <summary>On the board now, pairs that lack a third too, largest first.</summary>
		IReadOnlyList<Team> Live { get; }
		IEnumerable<Team> Of(GemInstance gem);
		/// <summary>The teams this gem would be in if it went there.</summary>
		List<Team> With(GemInstance gem, Vector2Int tile);
		/// <summary>The furthest step it has ever been brought to: 0, 1 or 2.</summary>
		int Best(TeamDef team);
		event Action Changed;
		/// <summary>One has just come together or doubled; true if never before.</summary>
		event Action<Team, bool> Lit;
	}

	public enum RunPhase { Idle, Fighting, Between, Defeated }

	public interface IRunLoop
	{
		/// <summary>0-based global round being fought.</summary>
		int GlobalRound { get; }
		int World { get; }
		/// <summary>How often all the biomes have been gone through before: 0 the first time.</summary>
		int Lap => GlobalRound / Balance.RoundsPerLap;
		/// <summary>The last stage that can be jumped to: the furthest since the last defeat.</summary>
		int Reach => BestRound / Balance.RoundsPerStage;
		/// <summary>Passing over rounds long outgrown, on the way back up after a defeat.</summary>
		bool Sweeping => false;
		ZoneDef Zone { get; }
		int StageInZone { get; }
		int RoundInStage { get; }
		int WaveInRound { get; }
		/// <summary>Furthest round ever cleared, plus one: the pacing number everything is balanced on.</summary>
		int BestRound { get; }
		/// <summary>What the map's size and landmarks go by.</summary>
		int GrownTo => BestRound;
		RunPhase Phase { get; }
		int EnemiesLeft { get; }

		double CoreHealth { get; }
		double CoreMaxHealth { get; }

		/// <summary>Stops the simulation while every board, fusion and shop action keeps working.</summary>
		bool Frozen { get; set; }
		/// <summary>1, 2 or 3.</summary>
		int Speed { get; set; }
		int MaxSpeed { get; }
		/// <summary>Repeat the best cleared stage instead of pushing on.</summary>
		bool Farming { get; set; }

		void StartRun();
		/// <summary>Jump to the start of any stage already reached.</summary>
		bool GoToStage(int globalStage);
		/// <summary>Back to the very first round, the furthest one remembered. See Dawn.</summary>
		void StartOver() { }
		/// <summary>What kills have been paying, averaged over the last few minutes of play and counted at 1x: speed and freezing don't change it.</summary>
		ddouble GoldPerMinute { get; }
		event Action Changed;
	}

	/// <summary>Pick one of a few random gems after a stage clear.</summary>
	public interface IMulligan
	{
		IReadOnlyList<GemDef> Choices { get; }
		int PendingPicks { get; }
		int RerollsLeft { get; }
		bool Reroll();
		GemInstance Pick(int index);
		event Action Changed;
	}

	#endregion Board and run

	#region Forges

	public enum ForgeId { Foundry, Attunement, Architect, GemCutter, Treasury, Runeforge, Research, Sanctum, Works, Champion, StarChart, Crucible, Dawn }

	/// <summary>One upgradable line in a forge.</summary>
	public class ForgeNode
	{
		public string Id;
		public string Name;
		/// <summary>What it does, in player words, without numbers.</summary>
		public string Description;
		public string Icon;
		public CurrencyKind Currency;
		public int Level;
		/// <summary>0 means no cap.</summary>
		public int MaxLevel;
		public Func<int, ddouble> CostAt;
		/// <summary>The total effect at a level as display text, e.g. "+12% attack".</summary>
		public Func<int, string> EffectAt;
		/// <summary>Total effect at a level as a number, e.g. 0.12.</summary>
		public Func<int, double> ValueAt;
		/// <summary>Furthest round needed before it shows as buyable.</summary>
		public int UnlockRound;
		/// <summary>A noticeably bigger step every this many levels, 0 for none, and what it is in player words.</summary>
		public int MilestoneEvery;
		public string MilestoneText;
		public double Value => ValueAt(Level);
		public bool IsMaxed => MaxLevel > 0 && Level >= MaxLevel;
	}

	public interface IForge
	{
		ForgeId Id { get; }
		string Name { get; }
		string Tagline { get; }
		IReadOnlyList<ForgeNode> Nodes { get; }
		bool IsUnlocked(ForgeNode node);
		/// <summary>The round the whole system arrives at, and whether it has.</summary>
		int OpensAt => 0;
		bool IsOpen => true;
		ddouble Cost(ForgeNode node, int levels = 1);
		int Affordable(ForgeNode node);
		bool Buy(ForgeNode node, int levels = 1);
		event Action Changed;
	}

	[Serializable]
	public class Rune
	{
		public string Uid = Guid.NewGuid().ToString("N");
		/// <summary>0 common to 4 legendary.</summary>
		public int Rarity;
		public int Power;
		public List<RuneAffix> Affixes = new();
		public bool Locked;
		public string Name;
	}

	[Serializable]
	public class RuneAffix
	{
		public StatType Stat;
		public double Value;
		/// <summary>None applies to any gem.</summary>
		public ElementType Element = ElementType.None;
		public string Text;
		/// <summary>Row of RuneTable it was rolled from, which also knows when it applies.</summary>
		public string Key;
	}

	/// <summary>
	/// Mastery of single gem types: over a hundred of them, so Nodes holds only the general nodes and the
	/// types that matter now (on the board, or pinned). Everything else is one step away: from the gem
	/// itself (MasteryOf) or by Find.
	/// </summary>
	public interface IGemCutter : IForge
	{
		/// <summary>The mastery line of one gem type. Its Id is the gem id.</summary>
		ForgeNode MasteryOf(string gemId);
		/// <summary>Types the player has found, filtered, ready to list: on the board first, then best mastered, then highest tier.</summary>
		IReadOnlyList<ForgeNode> Find(string text = null, ElementType element = ElementType.None, int tier = 0);
		bool IsPinned(string gemId);
		void Pin(string gemId, bool pinned);
		/// <summary>0 to 3: how many of the type's marks are earned.</summary>
		int Rank(string gemId);
		/// <summary>What each mark gives this type, first to third, in player words.</summary>
		IReadOnlyList<string> Marks(string gemId);
	}

	public interface IRuneforge : IForge
	{
		IReadOnlyList<Rune> Runes { get; }
		int RuneCapacity { get; }
		ddouble CraftCost { get; }
		Rune Craft();
		ddouble RerollCost(Rune rune);
		bool Reroll(Rune rune);
		ddouble MeltValue(Rune rune);
		bool Melt(Rune rune);
		int SocketsOf(GemInstance gem);
		bool Socket(GemInstance gem, Rune rune);
		bool Unsocket(GemInstance gem, Rune rune);
		GemInstance WornBy(Rune rune);
	}

	public class ResearchProject
	{
		public ForgeNode Node;
		public DateTime StartedUtc;
		public DateTime DoneUtc;
	}

	public interface IResearchLab : IForge
	{
		/// <summary>How many projects fit in Running: those under way (Desks) and those lined up behind them.</summary>
		int QueueSlots { get; }
		/// <summary>How many are worked on at the same time.</summary>
		int Desks => QueueSlots;
		/// <summary>Under way and lined up, in order of finishing. One still waiting has StartedUtc in the future.</summary>
		IReadOnlyList<ResearchProject> Running { get; }
		TimeSpan Duration(ForgeNode node);
		bool Start(ForgeNode node);
		TimeSpan TimeLeft(ResearchProject project);
	}

	/// <summary>The machine hall: see Works.</summary>
	public interface IWorks : IForge
	{
		IReadOnlyList<Machine> Machines { get; }
		/// <summary>Real time with the game open, in minutes.</summary>
		void Minutes(double minutes);
		/// <summary>Time away, in minutes of play it's worth and in all.</summary>
		void Away(double paidMinutes, double allMinutes);
		/// <summary>Puts one of a machine's three parts in, in place of any other.</summary>
		bool Fit(Fitting fitting);
		/// <summary>How many times over a part makes its machine work as things are; NaN if that can't be said yet.</summary>
		double Worth(Fitting fitting);
	}

	#endregion Forges

	#region Meta

	/// <summary>Shared by quests and achievements.</summary>
	public class Goal
	{
		public string Id;
		public string Title;
		public string Description;
		public string Icon;
		public double Target;
		public double Progress;
		public bool Claimed;
		public List<Reward> Rewards = new();
		public bool IsDone => Progress >= Target;
	}

	public class Reward
	{
		public CurrencyKind? Currency;
		public ddouble Amount;
		public string GemId;
		/// <summary>A random gem of up to this tier, when GemId is empty.</summary>
		public int RandomGemTier;
		public string Text;
	}

	public interface IQuests
	{
		IReadOnlyList<Goal> Daily { get; }
		IReadOnlyList<Goal> Weekly { get; }
		/// <summary>The guided chain that teaches the game, one at a time.</summary>
		Goal Journey { get; }
		DateTime DailyResetUtc { get; }
		DateTime WeeklyResetUtc { get; }
		bool Claim(Goal goal);
		event Action Changed;
	}

	public interface IAchievements
	{
		IReadOnlyList<Goal> All { get; }
		bool Claim(Goal goal);
		int Unclaimed { get; }
		event Action Changed;
	}

	public interface IDailyGem
	{
		bool IsReady { get; }
		TimeSpan TimeLeft { get; }
		int Streak { get; }
		/// <summary>The next seven days, today first: what each will hold, as far as it can be shown.</summary>
		IReadOnlyList<Reward> Calendar { get; }
		GemInstance Claim();
		event Action Changed;
	}

	/// <summary>Gems in storage sent off for hours of real time: see Errands.</summary>
	public interface IErrands
	{
		bool IsOpen { get; }
		/// <summary>How many can be out at once.</summary>
		int Slots { get; }
		/// <summary>Errands ever finished, and what that has made all of them worth.</summary>
		int Done { get; }
		double Skill { get; }
		IReadOnlyList<Errand> Offers { get; }
		IReadOnlyList<Errand> Away { get; }
		bool IsAway(GemInstance gem);
		bool IsBack(Errand errand);
		TimeSpan TimeLeft(Errand errand);
		IReadOnlyList<GemInstance> PartyOf(Errand errand);
		/// <summary>What one gem adds to an errand's pay.</summary>
		double Share(Errand errand, GemInstance gem);
		Reward Pay(Errand errand, IEnumerable<GemInstance> party);
		IEnumerable<GemInstance> Free { get; }
		List<GemInstance> Best(Errand errand);
		bool Send(Errand errand, IReadOnlyList<GemInstance> party);
		bool Recall(Errand errand);
		Reward Collect(Errand errand);
		event Action Changed;
		event Action<Errand> CameBack;
	}

	public class OfflineReport
	{
		public TimeSpan Away;
		public TimeSpan Counted;
		public ddouble Gold;
		public ddouble Dust;
		/// <summary>Minutes of play the time away is worth, which is what the machines go on for.</summary>
		public double Minutes;
	}

	public interface IOffline
	{
		/// <summary>Null if there's nothing to collect.</summary>
		OfflineReport Pending { get; }
		void Collect();
	}

	public interface ICompendium
	{
		long Kills(string enemyId);
		int Level(string enemyId);
		double DamageBonus(string enemyId);
		bool IsSeen(string enemyId);
		event Action Changed;
	}

	/// <summary>Anything with state to keep. Save returns plain JSON; Load gets it back, or null on a new game.</summary>
	public interface ISaveable
	{
		string SaveKey { get; }
		string Save();
		void Load(string json);
	}

	public interface ISaveSystem
	{
		void Register(ISaveable part);
		void SaveNow();
		/// <summary>False if there was no save, or it couldn't be read (the bad file is kept aside, never overwritten).</summary>
		bool Load();
		void Wipe();
		string Export();
		bool Import(string text);
	}

	public interface IAudio
	{
		void Music(string name);
		void Sfx(string name, float volume = 1f);
		float MusicVolume { get; set; }
		float SfxVolume { get; set; }
	}

	#endregion Meta

	/// <summary>The one place systems find each other. Filled by GameBootstrap, or by a test.</summary>
	public static class Game
	{
		public static IWallet Wallet;
		public static IInventory Inventory;
		public static IGemLevels Levels;
		public static IFusion Fusion;
		public static IBoard Board;
		public static IRunLoop Run;
		public static IMulligan Mulligan;
		public static readonly Dictionary<ForgeId, IForge> Forges = new();
		public static IRuneforge Runeforge;
		public static IGemCutter GemCutter;
		public static IResearchLab Research;
		public static IWorks Works;
		public static IChampion Champion;
		public static IStarChart StarChart;
		public static ICrucible Crucible;
		public static IDawn Dawn;
		public static IPlaces Places;
		public static ITeams Teams;
		public static IQuests Quests;
		public static IAchievements Achievements;
		public static IDailyGem Daily;
		public static IOffline Offline;
		public static IErrands Errands;
		public static ICompendium Compendium;
		public static ISaveSystem Save;
		public static IAudio Audio;
		/// <summary>The rogue-lite run, and the sign that this is its mode: null in the main game. See GameMode.</summary>
		public static Expedition Expedition;

		/// <summary>A node's total effect by id, or 0 if that forge or node isn't there: the safe way for one system to read another's upgrade.</summary>
		public static double NodeValue(ForgeId forge, string nodeId)
		{
			if (!Forges.TryGetValue(forge, out IForge f)) return 0;
			// By index: the run loop asks on every step and the Core's bonuses on every hit, and an enumerator is garbage each time.
			IReadOnlyList<ForgeNode> nodes = f.Nodes;
			for (int i = 0; i < nodes.Count; i++)
			{
				if (nodes[i].Id == nodeId) return nodes[i].Value;
			}
			return 0;
		}

		public static void Reset()
		{
			Wallet = null; Inventory = null; Levels = null; Fusion = null; Board = null; Run = null; Mulligan = null;
			Forges.Clear(); Runeforge = null; GemCutter = null; Research = null; Works = null; Champion = null; StarChart = null; Crucible = null; Dawn = null; Places = null; Teams = null; Quests = null; Achievements = null; Daily = null;
			Offline = null; Errands = null; Compendium = null; Save = null; Audio = null; Expedition = null;
			EnemyField.Reset();
			Underfoot.Clear();
			GameEvents.Clear();
		}
	}

	/// <summary>Things that happened, for quests, achievements, audio, effects and the UI. Raise after the state has changed.</summary>
	public static class GameEvents
	{
		public static event Action<int> RoundStarted, RoundCleared, StageCleared, ZoneCleared;
		public static event Action<EnemyDef, Vector3> EnemyKilled, EnemyLeaked;
		/// <summary>Somebody came through the gate from the place next door.</summary>
		public static event Action<EnemyDef> GatePassed;
		/// <summary>An enemy is up to something: who, what (see EnemySignals), where, and for how many seconds. For warnings, sounds and the boss bar.</summary>
		public static event Action<EnemyDef, string, Vector3, float> EnemySignal;
		public static event Action<GemInstance, GrantReason> GemGained;
		public static event Action<GemInstance> GemFused, GemLevelled, GemPlaced, GemScrapped;
		public static event Action<string> GemDiscovered;
		public static event Action<IForge, ForgeNode> ForgeBought;
		public static event Action<Rune> RuneCrafted;
		public static event Action<Fitting> MachineFitted;
		public static event Action<Vector2Int> RockPlaced;
		/// <summary>An attack with nothing in flight reached from here to there, both on the ground: a beam, or one jump of a chain. For drawing and sound; HitLanded says who was hurt.</summary>
		public static event Action<ElementType, Vector3, Vector3> LineFired;
		/// <summary>Everything within this many tiles of a spot was struck at once: a pulse or a splash. For drawing and sound.</summary>
		public static event Action<ElementType, Vector3, float> AreaStruck;
		public static event Action<bool> FrozenChanged;
		public static event Action Defeated;
		public static event Action<Goal> GoalDone, GoalClaimed;
		/// <summary>Attacker's gem, victim, amount, crit, world position: damage numbers and hit effects.</summary>
		public static event Action<GemInstance, EnemyDef, ddouble, bool, Vector3> HitLanded;
		/// <summary>A burn or poison ticking, twice a second at most per gem and enemy: gem that inflicted it, victim, which, amount, world position. Not a HitLanded: no shot landed.</summary>
		public static event Action<GemInstance, EnemyDef, StatusType, ddouble, Vector3> StatusHurt;
		/// <summary>A status took hold of an Entity (true) or has worn off completely (false): for tints, icons and sounds.</summary>
		public static event Action<IEntity, StatusType, bool> StatusChanged;
		/// <summary>A gem let fly, from where: once per attack, however many shots are in it.</summary>
		public static event Action<GemInstance, Vector3> ShotFired;

		public static void RaiseRoundStarted(int g) => RoundStarted?.Invoke(g);
		public static void RaiseRoundCleared(int g) => RoundCleared?.Invoke(g);
		public static void RaiseStageCleared(int globalStage) => StageCleared?.Invoke(globalStage);
		public static void RaiseZoneCleared(int globalZone) => ZoneCleared?.Invoke(globalZone);
		public static void RaiseEnemyKilled(EnemyDef def, Vector3 at) => EnemyKilled?.Invoke(def, at);
		public static void RaiseEnemyLeaked(EnemyDef def, Vector3 at) => EnemyLeaked?.Invoke(def, at);
		public static void RaiseGatePassed(EnemyDef def) => GatePassed?.Invoke(def);
		public static void RaiseEnemySignal(EnemyDef def, string signal, Vector3 at, float seconds) => EnemySignal?.Invoke(def, signal, at, seconds);
		public static void RaiseGemGained(GemInstance gem, GrantReason reason) => GemGained?.Invoke(gem, reason);
		public static void RaiseGemFused(GemInstance gem) => GemFused?.Invoke(gem);
		public static void RaiseGemLevelled(GemInstance gem) => GemLevelled?.Invoke(gem);
		public static void RaiseGemPlaced(GemInstance gem) => GemPlaced?.Invoke(gem);
		public static void RaiseGemScrapped(GemInstance gem) => GemScrapped?.Invoke(gem);
		public static void RaiseGemDiscovered(string defId) => GemDiscovered?.Invoke(defId);
		public static void RaiseForgeBought(IForge forge, ForgeNode node) => ForgeBought?.Invoke(forge, node);
		public static void RaiseRuneCrafted(Rune rune) => RuneCrafted?.Invoke(rune);
		public static void RaiseMachineFitted(Fitting fitting) => MachineFitted?.Invoke(fitting);
		public static void RaiseRockPlaced(Vector2Int tile) => RockPlaced?.Invoke(tile);
		public static void RaiseFrozenChanged(bool frozen) => FrozenChanged?.Invoke(frozen);
		public static void RaiseDefeated() => Defeated?.Invoke();
		public static void RaiseGoalDone(Goal goal) => GoalDone?.Invoke(goal);
		public static void RaiseGoalClaimed(Goal goal) => GoalClaimed?.Invoke(goal);
		public static void RaiseLineFired(ElementType element, Vector3 from, Vector3 to) => LineFired?.Invoke(element, from, to);
		public static void RaiseAreaStruck(ElementType element, Vector3 centre, float radius) => AreaStruck?.Invoke(element, centre, radius);
		public static void RaiseHitLanded(GemInstance gem, EnemyDef def, ddouble amount, bool crit, Vector3 at) => HitLanded?.Invoke(gem, def, amount, crit, at);
		public static void RaiseShotFired(GemInstance gem, Vector3 from) => ShotFired?.Invoke(gem, from);
		public static void RaiseStatusHurt(IEntity source, IEntity victim, StatusType status, ddouble amount)
		{
			if (StatusHurt == null) return;
			StatusHurt.Invoke((source as Tower)?.Gem, EnemyFactory.DefOf(victim), status, amount, Battlefield.Of(victim)?.Position ?? default);
		}
		public static void RaiseStatusChanged(IEntity entity, StatusType status, bool on) => StatusChanged?.Invoke(entity, status, on);

		/// <summary>Static events survive a scene reload (and a test), so a fresh boot drops the old listeners.</summary>
		public static void Clear()
		{
			RoundStarted = RoundCleared = StageCleared = ZoneCleared = null;
			EnemyKilled = EnemyLeaked = null;
			EnemySignal = null;
			GatePassed = null;
			GemGained = null;
			GemFused = GemLevelled = GemPlaced = GemScrapped = null;
			GemDiscovered = null;
			ForgeBought = null;
			RuneCrafted = null;
			MachineFitted = null;
			RockPlaced = null;
			LineFired = null;
			AreaStruck = null;
			FrozenChanged = null;
			Defeated = null;
			GoalDone = GoalClaimed = null;
			HitLanded = null;
			StatusHurt = null;
			StatusChanged = null;
			ShotFired = null;
		}
	}

	/// <summary>Real time, replaceable in tests. Daily gems, research and offline earnings read this, never DateTime directly.</summary>
	public static class Clock
	{
		public static Func<DateTime> Source = () => DateTime.UtcNow;
		public static DateTime UtcNow => Source();
		/// <summary>The player's offset from UTC at a moment, so "a new day" can mean their midnight. Replaceable in tests too.</summary>
		public static Func<DateTime, TimeSpan> Offset = utc => TimeZoneInfo.Local.GetUtcOffset(utc);
	}
}
