using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Manager;
using TowerDefence.Stages;
using TowerDefence.Stats;
using UnityEngine;
using Util.Events;
using Util.Maths;
using Random = System.Random;

namespace GemTD
{
	/// <summary>What the player is in the middle of.</summary>
	public enum ExpeditionStep
	{
		/// <summary>No run: choosing a satchel, spending echoes.</summary>
		Hall,
		/// <summary>Choosing the next room, once whatever the last one gave has been picked.</summary>
		Route,
		Fight, Shop, Camp, Curio,
		/// <summary>The run has ended, one way or the other, and its summary is up.</summary>
		Over,
	}

	/// <summary>A price tag in a shop.</summary>
	[Serializable]
	public class ShopItem
	{
		/// <summary>One of the three.</summary>
		public string Gem = "", Relic = "", Flask = "";
		public int Level = 1;
		public double Price;
		public bool Sold;
	}

	/// <summary>
	/// The rogue-lite: the run in progress and everything that can be done with it. To the engine, the sounds
	/// and the field it's a run like RunLoop's; what comes when, and what follows, is its own.
	///
	/// A run is three acts of nine rooms. The Core doesn't mend between fights, and once it breaks the run is
	/// over: gems, relics, gold and dust are gone, and only echoes and the Hall remain. Everything random
	/// comes from the run's seed and a saved count of rolls, so closing the game changes nothing.
	/// </summary>
	public class Expedition : IRunLoop, ISaveable
	{
		[Serializable]
		class Snapshot { public string Wallet, Inventory, Board; public double Core; public bool CameBack; public List<string> Flasks = new(); public List<CutMark> Cuts = new(); }

		/// <summary>A gem, by its uid, and how it's cut.</summary>
		[Serializable]
		public class CutMark { public string Gem, Cut; }

		[Serializable]
		class Saved
		{
			public ExpeditionStep Step = ExpeditionStep.Hall;
			public int Seed, Rolls, Heat, Act, Row = -1, Lane, Echoes, Rooms, Kills, Speed = 1;
			public string Satchel = "", Word = "";
			/// <summary>Whether this is the first run of the day on the day's word, for which it was paid.</summary>
			public bool Daily, Beyond;
			public bool Earned;
			public int Bosses, Elites, Flawless, Dares, Leaks, Paid, SinceRare;
			public List<string> Flasks = new(), CutOffer = new();
			public List<CutMark> Cuts = new();
			public bool Won, CameBack;
			public double Core;
			public List<string> Zones = new(), Relics = new(), RelicOffer = new();
			public List<int> Path = new();
			public string Curio = "", Outcome = "";
			public List<ShopItem> Shop = new();
			/// <summary>As things stood when the fight began, so leaving in the middle of one replays it from the start.</summary>
			public Snapshot Before = new();
			public bool Fighting;
		}

		readonly Board board;
		Saved run = new();
		ExpeditionRoute route;

		public ExpeditionHall Hall { get; } = new();
		public WordBook Words { get; } = new();
		public ExpeditionPicks Picks { get; }
		public ExpeditionPerks Perks { get; }

		public Expedition(Board board)
		{
			this.board = board;
			Picks = new ExpeditionPicks(this);
			Perks = new ExpeditionPerks(this);
			Words.Extra = () => (int)Hall.Sum(Knob.Lexicon);
			Words.Changed += Raise;
			Hall.Changed += () =>
			{
				if (!Running) CoreHealth = CoreMaxHealth; // nothing has hurt it yet, however much thicker it has just become
				Raise();
			};
		}

		public event Action Changed;
		void Raise()
		{
			(Game.Save as SaveSystem)?.Request();
			Changed?.Invoke();
		}

		#region Where we are

		public ExpeditionStep Step => run.Step;
		/// <summary>A run is under way, or its summary is still up.</summary>
		public bool Running => run.Step != ExpeditionStep.Hall;
		public int Seed => run.Seed;
		/// <summary>What the run grew from. Empty only for one begun before there were words.</summary>
		public string Word => run.Word;
		public bool Daily => run.Daily;
		public int Heat => run.Heat;
		/// <summary>From 0.</summary>
		public int Act => run.Act;
		/// <summary>-1 before the act's first room.</summary>
		public int Row => run.Row;
		public int Lane => run.Lane;
		/// <summary>The lane taken in each row of this act so far.</summary>
		public IReadOnlyList<int> Path => run.Path;
		/// <summary>Rooms from the start of the run to this one.</summary>
		public int Depth => run.Act * Balance.ExpeditionRows + Math.Max(0, run.Row);
		public RoomKind Room => run.Row < 0 ? RoomKind.Fight : Route[run.Row, run.Lane];
		public ExpeditionRoute Route => route ??= new ExpeditionRoute(run.Seed, run.Act, run.Heat);
		/// <summary>What's odd about the fight here, or null.</summary>
		public OmenDef Omen => run.Row < 0 || Step != ExpeditionStep.Fight ? null : Route.OmenAt(run.Row, run.Lane);
		public Satchel Satchel => ExpeditionHall.Satchels.FirstOrDefault(s => s.Id == run.Satchel) ?? ExpeditionHall.Satchels[0];
		public ZoneDef Zone => ZoneLibrary.All.FirstOrDefault(z => z.Id == run.Zones.ElementAtOrDefault(run.Act)) ?? ZoneLibrary.All[0];
		public string ZoneOf(int act) => run.Zones.ElementAtOrDefault(act);
		public bool Won => run.Won;
		public int RoomsCleared => run.Rooms;
		public int Kills => run.Kills;
		/// <summary>What the run has earned so far. Paid out when it ends, however it ends.</summary>
		public int Echoes => (int)Math.Round(run.Echoes * Balance.HeatEchoes(run.Heat) * (1 + Perks.Sum(Knob.EchoGain)));
		/// <summary>The part of them that hasn't been handed over yet: all of it, unless the run went on after its win.</summary>
		public int EchoesDue => Math.Max(0, Echoes - run.Paid);

		/// <summary>The three acts are done and this is what comes after them.</summary>
		public bool Beyond => run.Beyond;
		public int Bosses => run.Bosses;
		public int Elites => run.Elites;
		public int FlawlessFights => run.Flawless;
		public int DaresKept => run.Dares;
		public IEnumerable<(string What, int Count, int Points)> ScoreLines
		{
			get
			{
				yield return ("Rooms", run.Rooms, run.Rooms * Balance.ScoreRoom);
				yield return ("Elites", run.Elites, run.Elites * Balance.ScoreElite);
				yield return ("Bosses", run.Bosses, run.Bosses * Balance.ScoreBoss);
				yield return ("Fights nobody got through", run.Flawless, run.Flawless * Balance.ScoreFlawless);
				yield return ("Dares kept", run.Dares, run.Dares * Balance.ScoreDare);
				if (run.Won) yield return ("Won", 1, Balance.ScoreWin);
			}
		}
		public int Score => (int)Math.Round(ScoreLines.Sum(l => l.Points) * (1 + Balance.ScorePerHeat * run.Heat));

		// The rest of the game asks where it is in rounds. The zone comes out right, and a boss room looks like the end of one.
		int Stage => ZoneIndex(Zone.Id) * Balance.StagesPerZone + (run.Seed & 0xffff) / 7 % Math.Max(1, Zone.Maps.Length) * Balance.StagesPerZone / Math.Max(1, Zone.Maps.Length);
		static int ZoneIndex(string id) { for (int i = 0; i < ZoneLibrary.All.Count; i++) if (ZoneLibrary.All[i].Id == id) return i; return 0; }
		public int GlobalRound => Stage * Balance.RoundsPerStage;
		public int World => 0;
		public int StageInZone => Running && Room == RoomKind.Boss ? Balance.StagesPerZone - 1 : 0;
		public int RoundInStage => Running && Room == RoomKind.Boss ? Balance.RoundsPerStage - 1 : 0;
		public int WaveInRound => Room is RoomKind.Boss or RoomKind.Elite && wavesSent == Waves ? Balance.WavesPerRound - 1 : Math.Min(Balance.WavesPerRound - 2, Math.Max(0, wavesSent - 1));
		/// <summary>Past everything the main game opens by its rounds: in here every gem turns up and every tier can be fused from the start.</summary>
		public int BestRound => Balance.RoundsPerLap;
		/// <summary>Whole maps from the start, a little larger each act, and with one more stone for the enemies in each.</summary>
		public int GrownTo => run.Act == 0 ? Balance.MapWholeRound : Balance.StoneRounds[Math.Min(run.Act, Balance.StoneRounds.Length) - 1];

		public int Waves => ExpeditionWaves.Count(Room, Omen, run.Heat);
		/// <summary>From 1 once the first is on its way.</summary>
		public int WavesSent => wavesSent;
		/// <summary>What the coming fight brings, for the player to prepare for. Empty outside of fights.</summary>
		public IReadOnlyList<List<WaveSpawn>> Coming => coming;
		List<List<WaveSpawn>> coming = new();

		#endregion Where we are

		#region Setting out and ending

		/// <summary>Zones each act can be set in, from the gentle ones to the last.</summary>
		static readonly string[][] ZonesOfAct =
		{
			new[] { "forest", "orchard", "desert", "hive" },
			new[] { "ocean", "marble", "ice", "haunted" },
			new[] { "security", "techno", "false_beings", "hell" },
		};

		/// <summary>On a word: the same one always gives the same run. Without one it's a surprise, and the word is told anyway.</summary>
		public bool SetOut(string satchel, int heat, string word)
		{
			word = WordBook.Clean(word);
			if (!WordBook.IsWord(word)) word = Words.Idea(new Random(UnityEngine.Random.Range(int.MinValue, int.MaxValue)));
			return SetOut(satchel, heat, WordBook.SeedOf(word), word);
		}

		/// <summary>From a bare number, for tests. Runs without a word earn none.</summary>
		public bool SetOut(string satchel, int heat, int seed, string word = "")
		{
			if (Running) return false;
			Satchel with = Hall.OpenSatchels.FirstOrDefault(s => s.Id == satchel);
			if (with == null || heat < 0 || heat > Hall.OpenHeat) return false;

			run = new Saved { Seed = seed, Word = word, Daily = word == WordBook.Daily(Now()) && !Words.DailyDone(Now()), Heat = heat, Satchel = satchel, Step = ExpeditionStep.Route, Speed = Speed };
			Hall.Remember(satchel, heat);
			route = null;
			Empty();
			Random random = Dice();
			foreach (string[] zones in ZonesOfAct) run.Zones.Add(zones[random.Next(zones.Length)]);

			Game.Wallet.Add(CurrencyKind.Gold, Balance.ExpeditionStartGold + Perks.Sum(Knob.StartGold));
			AddRelic(RelicLibrary.Get(with.Relic));
			if (with.Cursed) GiveRandomRelic(RelicRarity.Cursed);
			foreach (string flask in with.Flasks) GiveFlask(flask);
			for (int i = (int)Perks.Sum(Knob.StartRelics); i > 0; i--) GiveRandomRelic(RelicRarity.Common);
			CoreHealth = CoreMaxHealth;
			cameBack = false;
			foreach (string gem in with.Gems) Game.Inventory.Grant(gem, GrantReason.Starter);
			Phase = RunPhase.Between;
			if (run.Daily)
			{
				Hall.Give(Words.PayDaily(Now()));
				Hall.Reached("best_streak", Words.Streak(Now()));
			}
			EnterAct();
			if (with.Id == "chisel") OfferCuts();
			Raise();
			return true;
		}

		/// <summary>Takes everything a run owns away.</summary>
		void Empty()
		{
			Picks.Clear();
			((Inventory)Game.Inventory).Load(NoGems);
			((Wallet)Game.Wallet).Load(NoMoney);
			board.Load(null);
		}

		// A null would be a new game's, and that comes with a gem and some gold.
		internal const string NoGems = "{\"Gems\":[]}", NoMoney = "{\"gold\":\"0\"}";

		void EnterAct()
		{
			route = null;
			board.EnterStage(Stage);
			board.AutoFill();
			EntityManager.MarkEnhancementsDirty();
		}

		/// <summary>Gives the run up. What it earned is kept.</summary>
		public void Abandon()
		{
			if (Running && Step != ExpeditionStep.Over) End(false);
		}

		void End(bool won)
		{
			RunLoop.ClearField();
			bool again = run.Won;
			run.Won |= won;
			run.Step = ExpeditionStep.Over;
			run.Fighting = false;
			Perks.EndBoosts();
			if (won) run.Echoes += Balance.EchoesForWin;
			Phase = RunPhase.Defeated;
			Frozen = false;
			int due = EchoesDue, rooms = run.Rooms, score = Score;
			run.Paid += due;
			Hall.Finish(due, new RunNote { Word = run.Word, Satchel = run.Satchel, Heat = run.Heat, Rooms = rooms, Act = run.Act, Score = score, Won = run.Won, When = Now().Ticks }, again);
			if (run.Word != "")
			{
				if (again) Words.Further(run.Word, rooms, score);
				else if (Words.Record(run.Word, won, run.Heat, rooms, score)) run.Earned = true;
				Hall.Reached("words", Words.EarnedCount);
			}
			if (won && !again)
			{
				if (run.Relics.Count(id => RelicLibrary.Get(id).Rarity == RelicRarity.Cursed) >= 2) Hall.Count("cursed_wins");
				if (run.Relics.Count <= 6) Hall.Count("light_wins");
			}
			if (won) GameEvents.RaiseZoneCleared(Stage / Balance.StagesPerZone);
			else GameEvents.RaiseDefeated();
			Raise();
		}

		/// <summary>The date, for the word of the day. Replaceable for a test.</summary>
		public static Func<DateTime> Now = () => DateTime.Now;

		/// <summary>This run earned its word, or a better grade of it.</summary>
		public bool EarnedWord => run.Earned;

		/// <summary>After a win: on past the last act, for as long as it lasts. The win and everything it paid are safe.</summary>
		public bool GoOn()
		{
			if (Step != ExpeditionStep.Over || !run.Won || run.Beyond) return false;
			run.Beyond = true;
			run.Step = ExpeditionStep.Route;
			Phase = RunPhase.Between;
			Picks.Add(1);
			NextAct();
			Raise();
			return true;
		}

		/// <summary>What the boss of an act leaves behind, and the start of the next.</summary>
		void NextAct()
		{
			OfferRelics(RelicRarity.Boss);
			OfferCuts();
			Heal(CoreMaxHealth * Balance.BossHeal);
			GameEvents.RaiseStageCleared(Stage);
			run.Act++;
			run.Row = -1;
			run.Lane = 0;
			run.Path.Clear();
			cameBack = false;
			while (run.Zones.Count <= run.Act)
			{
				// Anywhere but where the last act was.
				List<string> anywhere = ZonesOfAct.SelectMany(z => z).Where(z => z != run.Zones[^1]).ToList();
				run.Zones.Add(anywhere[Dice().Next(anywhere.Count)]);
			}
			EnterAct();
		}

		/// <summary>From the summary back to the Hall.</summary>
		public void GoHome()
		{
			if (Step != ExpeditionStep.Over) return;
			Empty();
			run = new Saved { Speed = Speed };
			route = null;
			coming.Clear();
			Phase = RunPhase.Idle;
			CoreHealth = CoreMaxHealth; // without the relics that made it bigger
			board.EnterStage(Stage);
			EntityManager.MarkEnhancementsDirty();
			Raise();
		}

		#endregion Setting out and ending

		#region Rooms

		/// <summary>Null if that lane of the next row can be entered now, else why not.</summary>
		public string WhyNotEnter(int lane)
		{
			if (Step != ExpeditionStep.Route) return "Finish here first.";
			if (HasPick) return "There's something to pick first.";
			return Route.Onward(run.Row, run.Lane).Contains(lane) ? null : "No path leads there from here.";
		}

		public bool Enter(int lane)
		{
			if (WhyNotEnter(lane) != null) return false;
			run.Row++;
			run.Rolls = 0;
			run.Lane = lane;
			run.Path.Add(lane);
			run.Outcome = "";
			switch (Room)
			{
				case RoomKind.Shop:
					StockShop();
					run.Step = ExpeditionStep.Shop;
					break;
				case RoomKind.Camp:
					run.Step = ExpeditionStep.Camp;
					break;
				case RoomKind.Curio:
					run.Curio = CurioLibrary.All[Dice().Next(CurioLibrary.All.Count)].Id;
					run.Step = ExpeditionStep.Curio;
					break;
				case RoomKind.Chest:
					OfferRelics(RelicRarity.Common);
					Cleared();
					break;
				default:
					run.Step = ExpeditionStep.Fight;
					Prepare();
					break;
			}
			Raise();
			return true;
		}

		/// <summary>Out of a shop, a camp or a curio, and back to the route.</summary>
		public bool Leave()
		{
			if (Step is not (ExpeditionStep.Shop or ExpeditionStep.Camp or ExpeditionStep.Curio)) return false;
			// A curio always has a choice that costs nothing; walking off without one would be a third.
			if (Step == ExpeditionStep.Curio && run.Outcome == "") return false;
			Cleared();
			Raise();
			return true;
		}

		void Cleared()
		{
			run.Rooms++;
			Earn(Balance.EchoesForRoom(Math.Min(run.Act, Balance.ExpeditionActs - 1)));
			run.Step = ExpeditionStep.Route;
			run.Rolls = 100; // What the room leaves behind is rolled apart from what was in it.
		}

		void Earn(double echoes)
		{
			run.Echoes += (int)Math.Ceiling(run.Beyond ? echoes * Balance.BeyondEchoes : echoes);
		}

		#region Shop

		public IReadOnlyList<ShopItem> Shop => run.Shop;

		double Priced(double price) => Math.Max(1, Math.Round(price * (1 - Perks.Sum(Knob.Discount)) * (run.Heat >= Balance.HeatPrices ? 1.2 : 1)));
		/// <summary>Asked for fresh, so a relic bought here already counts for the next thing.</summary>
		public double PriceOf(ShopItem item) => Priced(item.Price);
		public double HealPrice => Priced(Balance.HealPrice);

		void StockShop()
		{
			Random random = Dice();
			run.Shop.Clear();
			foreach (GemDef gem in ExpeditionPicks.Deal(4, run.Act, random)) run.Shop.Add(new ShopItem { Gem = gem.Id, Level = FoundLevel, Price = Balance.GemPrice(gem.Tier) });
			List<string> relics = new();
			foreach (RelicRarity rarity in new[] { RelicRarity.Common, RelicRarity.Common, RelicRarity.Rare })
			{
				RelicDef relic = RollRelic(rarity, random, relics);
				if (relic == null) continue;
				relics.Add(relic.Id);
				run.Shop.Add(new ShopItem { Relic = relic.Id, Price = Balance.RelicPrice(relic.Rarity) });
			}
			foreach (FlaskDef flask in FlaskLibrary.All.OrderBy(_ => random.Next()).Take(2)) run.Shop.Add(new ShopItem { Flask = flask.Id, Price = Balance.FlaskPrice });
		}

		public bool Buy(ShopItem item)
		{
			if (Step != ExpeditionStep.Shop || item.Sold || !run.Shop.Contains(item) || (item.Flask != "" && run.Flasks.Count >= FlaskSlots) || !Game.Wallet.TrySpend(CurrencyKind.Dust, PriceOf(item))) return false;
			item.Sold = true;
			Hall.Count("bought");
			EntityManager.MarkEnhancementsDirty(); // some relics count dust
			if (item.Flask != "") GiveFlask(item.Flask);
			else if (item.Relic != "") AddRelic(RelicLibrary.Get(item.Relic));
			else Game.Inventory.Grant(item.Gem, GrantReason.Other, item.Level);
			Raise();
			return true;
		}

		public bool BuyHealing()
		{
			if (Step != ExpeditionStep.Shop || CoreHealth >= CoreMaxHealth || !Game.Wallet.TrySpend(CurrencyKind.Dust, HealPrice)) return false;
			Heal(Balance.HealBought);
			return true;
		}

		#endregion Shop

		#region Camp

		/// <summary>What a rest here would mend.</summary>
		public double CampMends => Math.Min(CoreMaxHealth - CoreHealth, CoreMaxHealth * ((run.Heat >= Balance.HeatCamps ? 0.7 : 1) * (Balance.CampHeal + Perks.Sum(Knob.CampHeal))));

		public bool Rest()
		{
			if (Step != ExpeditionStep.Camp) return false;
			Heal(CampMends);
			int along = (int)Perks.Sum(Knob.CampTrains);
			if (along > 0) Temper(along);
			return Leave();
		}

		public bool Train()
		{
			if (Step != ExpeditionStep.Camp) return false;
			Temper(CampLevels);
			return Leave();
		}

		/// <summary>Levels a training gives.</summary>
		public int CampLevels => Balance.CampLevels + (int)Perks.Sum(Knob.TrainLevels);

		/// <summary>The third thing a camp is good for: time to cut a gem.</summary>
		public bool Cut()
		{
			if (Step != ExpeditionStep.Camp || !Leave()) return false;
			OfferCuts();
			Raise();
			return true;
		}

		#endregion Camp

		#region Curio

		public CurioDef Curio => CurioLibrary.Get(run.Curio);
		/// <summary>What came of the choice, or empty while there's still one to make.</summary>
		public string Outcome => run.Outcome;

		public bool Choose(int choice)
		{
			if (Step != ExpeditionStep.Curio || run.Outcome != "" || choice < 0 || choice >= Curio.Choices.Length) return false;
			CurioChoice chosen = Curio.Choices[choice];
			if (chosen.WhyNot(this) != null) return false;
			run.Outcome = chosen.Do(this);
			Hall.Count("curios");
			EntityManager.MarkEnhancementsDirty();
			Raise();
			return true;
		}

		#endregion Curio

		#endregion Rooms

		#region What can happen to a run

		/// <summary>
		/// A fresh source for one decision. It goes by the room and how many have been made in it, and the count is
		/// saved. So closing the game can't ask twice, and a word's rooms hold the same things whichever way led there.
		/// </summary>
		internal Random Dice() => new(unchecked(run.Seed * 92821 + (run.Act * 1000 + (run.Row + 1) * 10 + run.Lane) * 7368787 + ++run.Rolls * 68917));

		public void Heal(double amount)
		{
			CoreHealth = Math.Min(CoreMaxHealth, CoreHealth + Math.Max(0, amount));
			EntityManager.MarkEnhancementsDirty(); // some relics go by how hurt it is
			Raise();
		}

		/// <summary>From a curio: it never takes the last of the Core.</summary>
		public void Hurt(double amount)
		{
			CoreHealth = Math.Max(1, CoreHealth - amount);
			EntityManager.MarkEnhancementsDirty();
			Raise();
		}

		/// <summary>Free levels for everything on the field, past the usual cap if need be.</summary>
		internal void Temper(int levels)
		{
			foreach (GemInstance gem in Game.Inventory.OnBoard.ToList())
			{
				gem.Level += levels;
				GemFactory.ApplyLevel(gem);
			}
			EntityManager.MarkEnhancementsDirty();
		}

		/// <summary>Free levels for one gem, wherever it is.</summary>
		internal void Raise(GemInstance gem, int levels)
		{
			gem.Level += levels;
			if (gem.OnBoard) GemFactory.ApplyLevel(gem);
			EntityManager.MarkEnhancementsDirty();
		}

		internal void AddEchoes(int echoes) => run.Echoes += echoes;

		/// <summary>One gem turned into another where it stands.</summary>
		internal GemInstance Recast(GemInstance old, GemDef into)
		{
			GemInstance made = Inventory.Make(into.Id, old.Level);
			(made.OnBoard, made.X, made.Y) = (old.OnBoard, old.X, old.Y);
			((Inventory)Game.Inventory).Replace(new List<GemInstance> { old }, made, GrantReason.Other);
			Inherit(made);
			board.Refresh();
			EntityManager.MarkEnhancementsDirty();
			return made;
		}

		public int FoundLevel => Balance.ExpeditionGemLevel(Depth) + (int)Perks.Sum(Knob.FoundLevels);
		internal GemInstance Find(GemDef gem) => Game.Inventory.Grant(gem.Id, GrantReason.Other, FoundLevel);

		#endregion What can happen to a run

		#region Relics

		public IReadOnlyList<string> Relics => run.Relics;
		/// <summary>One of these may be taken; empty when none are on offer.</summary>
		public IReadOnlyList<string> RelicOffer => run.RelicOffer;
		/// <summary>Something has to be picked, or turned down, before moving on.</summary>
		public bool HasPick => run.RelicOffer.Count > 0 || run.CutOffer.Count > 0 || Picks.PendingPicks > 0;

		RelicDef RollRelic(RelicRarity rarity, Random random, ICollection<string> besides)
		{
			List<RelicDef> pool = RelicLibrary.All.Where(r => Hall.IsOpen(r) && r.Rarity == rarity && !run.Relics.Contains(r.Id) && !besides.Contains(r.Id)).ToList();
			// All of the common ones found: a rare one then, rather than nothing.
			if (pool.Count == 0 && rarity == RelicRarity.Common) return RollRelic(RelicRarity.Rare, random, besides);
			return pool.Count == 0 ? null : pool[random.Next(pool.Count)];
		}

		/// <summary>Three to choose from. Common offers have rare ones among them; an elite's (rare) have more.</summary>
		void OfferRelics(RelicRarity rarity)
		{
			Random random = Dice();
			run.RelicOffer.Clear();
			// Counted in ordinary offers, and settled before rolling, so it can be said on the card and be true.
			bool sure = rarity != RelicRarity.Boss && ++run.SinceRare >= Balance.RareAtLatest;
			for (int i = 0; i < Balance.ExpeditionChoices; i++)
			{
				RelicRarity roll = rarity == RelicRarity.Boss ? rarity : sure && i == 0 ? RelicRarity.Rare : random.NextDouble() < (rarity == RelicRarity.Rare ? 0.55 : 0.3) ? RelicRarity.Rare : RelicRarity.Common;
				RelicDef relic = RollRelic(roll, random, run.RelicOffer);
				if (relic != null) run.RelicOffer.Add(relic.Id);
			}
			if (run.RelicOffer.Any(id => RelicLibrary.Get(id).Rarity == RelicRarity.Rare)) run.SinceRare = 0;
		}

		/// <summary>Offers until one is sure to have a rare relic in it, this one not counted.</summary>
		public int RareWithin => Balance.RareAtLatest - run.SinceRare;

		public bool TakeRelic(string id)
		{
			if (!run.RelicOffer.Contains(id)) return false;
			run.RelicOffer.Clear();
			AddRelic(RelicLibrary.Get(id));
			Raise();
			return true;
		}

		public bool SkipRelic()
		{
			if (run.RelicOffer.Count == 0) return false;
			run.RelicOffer.Clear();
			Raise();
			return true;
		}

		/// <summary>Null if there's none of that rarity left to find.</summary>
		internal RelicDef GiveRandomRelic(RelicRarity rarity)
		{
			RelicDef relic = RollRelic(rarity, Dice(), Array.Empty<string>());
			if (relic != null) AddRelic(relic);
			return relic;
		}

		internal void LoseRelic(string id)
		{
			if (!run.Relics.Remove(id)) return;
			CoreHealth = Math.Clamp(CoreHealth, 1, CoreMaxHealth);
			while (board.RocksPlaced > board.RockLimit && board.RemoveRock(board.Rocks[^1])) { }
			EntityManager.MarkEnhancementsDirty();
		}

		void AddRelic(RelicDef relic)
		{
			double before = CoreMaxHealth;
			run.Relics.Add(relic.Id);
			Hall.See(relic.Id);
			Hall.Reached("best_relics", run.Relics.Count);
			// A bigger Core comes with the extra in it. A smaller one only spills what no longer fits.
			CoreHealth = Math.Clamp(CoreHealth + Math.Max(0, CoreMaxHealth - before), 1, CoreMaxHealth);
			while (board.RocksPlaced > board.RockLimit && board.RemoveRock(board.Rocks[^1])) { }
			EntityManager.MarkEnhancementsDirty();
		}

		#endregion Relics

		#region Flasks

		public IReadOnlyList<string> Flasks => run.Flasks;
		public int FlaskSlots => Balance.FlaskPockets + (int)Perks.Sum(Knob.FlaskSlots);

		/// <summary>With no pocket left for it, it's worth a little dust instead. False then.</summary>
		internal bool GiveFlask(string id)
		{
			if (run.Flasks.Count >= FlaskSlots)
			{
				Game.Wallet.Add(CurrencyKind.Dust, 3);
				return false;
			}
			run.Flasks.Add(id);
			EntityManager.MarkEnhancementsDirty();
			return true;
		}

		/// <summary>Null if the flask in this pocket would do something now.</summary>
		public string WhyNotUse(int pocket)
		{
			if (pocket < 0 || pocket >= run.Flasks.Count || Step is ExpeditionStep.Hall or ExpeditionStep.Over) return "There's no flask in that pocket";
			FlaskDef flask = FlaskLibrary.Get(run.Flasks[pocket]);
			return flask.InFight && (Phase != RunPhase.Fighting || EnemiesLeft == 0) ? "Keep it for a fight" : flask.WhyNot(this);
		}

		public bool UseFlask(int pocket)
		{
			if (WhyNotUse(pocket) != null) return false;
			FlaskDef flask = FlaskLibrary.Get(run.Flasks[pocket]);
			run.Flasks.RemoveAt(pocket);
			flask.Do(this, 1 + Perks.Sum(Knob.FlaskForce));
			Hall.Count("flasks");
			EntityManager.MarkEnhancementsDirty();
			Raise();
			return true;
		}

		/// <summary>More to pick: now, or once the fight that's on is over.</summary>
		internal void OwePick(int picks)
		{
			if (Step == ExpeditionStep.Fight) owed += picks;
			else Picks.Add(picks);
		}

		#endregion Flasks

		#region Cuts

		/// <summary>One of these may be given to a gem; empty when none are on offer.</summary>
		public IReadOnlyList<string> CutOffer => run.CutOffer;

		public CutDef CutOf(GemInstance gem)
		{
			if (gem == null) return null;
			foreach (CutMark mark in run.Cuts) if (mark.Gem == gem.Uid) return CutLibrary.Get(mark.Cut);
			return null;
		}

		internal void OfferCuts()
		{
			Random random = Dice();
			run.CutOffer = CutLibrary.All.OrderBy(_ => random.Next()).Take(Balance.CutChoices + (int)Perks.Sum(Knob.CutChoices)).Select(c => c.Id).ToList();
		}

		public bool TakeCut(string cut, GemInstance gem)
		{
			if (!run.CutOffer.Contains(cut) || gem == null || !Game.Inventory.All.Contains(gem)) return false;
			run.CutOffer.Clear();
			run.Cuts.RemoveAll(c => c.Gem == gem.Uid);
			run.Cuts.Add(new CutMark { Gem = gem.Uid, Cut = cut });
			Hall.Count("cuts");
			EntityManager.MarkEnhancementsDirty();
			Raise();
			return true;
		}

		public bool SkipCut()
		{
			if (run.CutOffer.Count == 0) return false;
			run.CutOffer.Clear();
			Raise();
			return true;
		}

		/// <summary>A gem has gone into this one: the cut of whichever is gone goes on it. With two of them, the later one wins.</summary>
		void Inherit(GemInstance made)
		{
			HashSet<string> owned = new(Game.Inventory.All.Select(g => g.Uid));
			CutMark last = run.Cuts.LastOrDefault(c => !owned.Contains(c.Gem));
			run.Cuts.RemoveAll(c => !owned.Contains(c.Gem));
			if (last != null && made != null && CutOf(made) == null) run.Cuts.Add(new CutMark { Gem = made.Uid, Cut = last.Cut });
			EntityManager.MarkEnhancementsDirty();
		}

		void OnFused(GemInstance made)
		{
			Hall.Count("fused");
			Inherit(made);
		}
		void OnScrapped(GemInstance gem) => run.Cuts.RemoveAll(c => c.Gem == gem.Uid);

		#endregion Cuts

		#region Core

		public double CoreHealth { get; private set; } = Balance.ExpeditionCore;
		public double CoreMaxHealth => Math.Max(5, Balance.ExpeditionCore - (run.Heat >= Balance.HeatCore && Running ? Balance.HeatCoreLost : 0) + Perks.Sum(Knob.Core));
		/// <summary>Phoenix Ash has been used in this act.</summary>
		bool cameBack;

		void HurtCore(double amount)
		{
			if (Phase != RunPhase.Fighting || amount <= 0) return;
			CoreHealth = Math.Max(0, CoreHealth - amount);
			EntityManager.MarkEnhancementsDirty(); // some relics go by how hurt it is
			if (CoreHealth > 0) return;

			double secondChance = Perks.Sum(Knob.SecondChance);
			if (secondChance > 0 && !cameBack)
			{
				cameBack = true;
				CoreHealth = CoreMaxHealth * secondChance;
			}
			else End(false);
		}

		void Thorns()
		{
			double share = Perks.Sum(Knob.Thorns);
			if (share <= 0 || Phase != RunPhase.Fighting) return;
			foreach (IEntity entity in EntityManager.GetAllEntities())
			{
				if (entity is Monster && !entity.HasLeftField) entity.Hurt(entity.GetStat(StatType.Health) * (ddouble)share);
			}
		}

		#endregion Core

		#region The fight

		public RunPhase Phase { get; private set; } = RunPhase.Idle;
		static EntityWaveManager Field => EntityWaveManager.Instance;
		public int EnemiesLeft => Field == null ? 0 : Field.MonstersRemainingToSpawn + Field.MonstersAlive;

		// Simulated seconds.
		double timer, sinceWave;
		int wavesSent;

		/// <summary>The enemies are known and at the gate. They wait for StartRun.</summary>
		void Prepare()
		{
			coming = ExpeditionWaves.Compose(run.Seed, Zone.Id, run.Act, run.Row, run.Lane, Room, run.Heat, Omen);
			wavesSent = 0;
			EntityManager.MarkEnhancementsDirty(); // the omen counts from here, so the numbers on the gems are the fight's
			Phase = RunPhase.Idle;
		}

		/// <summary>Starts the fight that has been prepared.</summary>
		public void StartRun()
		{
			if (Step != ExpeditionStep.Fight || Phase != RunPhase.Idle) return;
			board.FillIfEmpty();
			run.Before = new Snapshot
			{
				Wallet = ((Wallet)Game.Wallet).Save(), Inventory = ((Inventory)Game.Inventory).Save(), Board = board.Save(), Core = CoreHealth, CameBack = cameBack, Flasks = run.Flasks.ToList(), Cuts = run.Cuts.ToList(),
			};
			run.Fighting = true;
			Util.Game.BattleTracker.Reset();
			Phase = RunPhase.Fighting;
			Notes = new FightNotes { Waves = Waves, Slots = Game.Inventory.BoardSlots };
			met.Clear();
			leaks = 0;
			double opening = Perks.Sum(Knob.OpeningSpeed);
			if (opening > 0) Perks.Boost("Opening", 10, new RelicEffect { Stat = StatType.AttackSpeed, Value = opening });
			SendWave();
			GameEvents.RaiseRoundStarted(GlobalRound);
			Raise();
		}

		void SendWave()
		{
			if (Field != null) Field.SpawnWave(coming[wavesSent], 0);
			wavesSent++;
			sinceWave = 0;
			timer = Balance.ExpeditionEarlyWave;
			Changed?.Invoke();
		}

		void Tick(float dt)
		{
			if (Phase == RunPhase.Fighting) Fight(dt);
			foreach (IEntity entity in gone) EnemyFactory.Forget(entity);
			gone.Clear();
		}

		void Fight(float dt)
		{
			sinceWave += dt;
			Perks.Tick(dt);
			Meet();
			Note(dt);
			double mending = Perks.Sum(Knob.CoreRegen);
			if (mending > 0 && CoreHealth < CoreMaxHealth) Heal(CoreMaxHealth * mending * dt);

			if (Field != null && Field.MonstersRemainingToSpawn > 0) return;
			bool clear = Field == null || Field.MonstersAlive == 0;
			if (wavesSent < Waves)
			{
				timer = clear ? timer - dt : Balance.ExpeditionEarlyWave;
				if (timer <= 0 || sinceWave >= Balance.ExpeditionWaveSeconds) SendWave();
			}
			else if (clear) WinFight();
			else if (sinceWave > Balance.OvertimeAfter) HurtCore(CoreMaxHealth * Balance.OvertimeDrain * dt);
		}

		void WinFight()
		{
			RoomKind room = Room;
			OmenDef omen = Omen;
			DareDef dare = Dare;
			run.Fighting = false;
			run.Before = new Snapshot();
			Phase = RunPhase.Between;
			Perks.EndBoosts();
			LastDare = dare != null && dare.Holds(Notes) ? dare : null;
			coming.Clear();
			GemFactory.ClearGround();
			EnemyField.ClearGround();

			Heal(Perks.Sum(Knob.HealAfterFight));
			double kept = run.Heat >= Balance.HeatDust ? Balance.HeatDustKept : 1;
			Game.Wallet.Add(CurrencyKind.Dust, Math.Round(kept * (room == RoomKind.Boss ? Balance.BossFightDust : room == RoomKind.Elite ? Balance.EliteFightDust : Balance.FightDust) + Perks.Sum(Knob.DustAfterFight) + (omen?.Dust ?? 0)) + (LastDare == null ? 0 : DarePays));
			double interest = Perks.Sum(Knob.Interest);
			if (interest > 0) Game.Wallet.Add(CurrencyKind.Gold, Game.Wallet.Get(CurrencyKind.Gold) * (ddouble)interest);
			Earn((room == RoomKind.Boss ? Balance.EchoesForBoss : room == RoomKind.Elite ? Balance.EchoesForElite : 0) + (omen?.Echoes ?? 0));
			if (room == RoomKind.Boss) { run.Bosses++; Hall.Count("bosses"); Hall.Reached("best_act", run.Act + 1); }
			if (room == RoomKind.Elite) { run.Elites++; Hall.Count("elites"); }
			if (!Notes.Leaked) { run.Flawless++; Hall.Count("flawless"); }
			if (LastDare != null) { run.Dares++; Hall.Count("dares"); }
			if (omen != null) Hall.Count("omens");
			Hall.Count("kills", kills);
			kills = 0;
			Cleared();
			EntityManager.MarkEnhancementsDirty();
			GameEvents.RaiseRoundCleared(GlobalRound);

			if (room == RoomKind.Boss && run.Act == Balance.ExpeditionActs - 1 && !run.Beyond)
			{
				End(true);
				return;
			}
			Picks.Add(1 + (omen?.Picks ?? 0) + owed);
			owed = 0;
			int flasks = (room == RoomKind.Elite ? 1 + (int)Perks.Sum(Knob.FlaskAfterElite) : 0) + (omen is { Flask: true } ? 1 : 0);
			if (room == RoomKind.Fight && Dice().NextDouble() < Balance.FlaskChance) flasks++;
			for (int i = 0; i < flasks; i++) GiveFlask(FlaskLibrary.All[Dice().Next(FlaskLibrary.All.Count)].Id);
			if (room == RoomKind.Elite) OfferRelics(RelicRarity.Rare);
			if (room == RoomKind.Boss)
			{
				NextAct();
			}
			Raise();
		}

		#region What happens in it

		int kills, leaks, owed;
		/// <summary>What a dare may ask about, of the fight that's on or was last.</summary>
		public FightNotes Notes { get; private set; } = new();
		/// <summary>The dare of the last fight, if it was kept.</summary>
		public DareDef LastDare { get; private set; }

		/// <summary>What this fight dares the player to do. The same for the same room of a word.</summary>
		public DareDef Dare
		{
			get
			{
				if (Step != ExpeditionStep.Fight) return null;
				List<DareDef> fit = DareLibrary.All.Where(d => run.Act <= d.LastAct).ToList();
				return fit[new Random(unchecked(run.Seed * 7919 + Depth * 389 + run.Lane * 53)).Next(fit.Count)];
			}
		}
		public double DarePays => Dare == null && LastDare == null ? 0 : Math.Round((Dare ?? LastDare).Dust * (1 + Balance.DarePerAct * run.Act) * (1 + Perks.Sum(Knob.DareDust)));

		readonly HashSet<EnemyUnit> met = new();

		/// <summary>Whatever the omen and the relics do to an enemy, once, as it comes in.</summary>
		void Meet()
		{
			double execute = Perks.Sum(Knob.Execute);
			foreach (EnemyUnit unit in EnemyField.Units.ToArray())
			{
				if (unit.HasLeft) continue;
				if (met.Add(unit))
				{
					bool big = unit.Def.Role is EnemyRole.Elite or EnemyRole.Boss;
					double speed = (Omen?.Speed ?? 1) * Math.Max(0.4, 1 - Perks.Sum(Knob.Slowdown));
					if (Math.Abs(speed - 1) > 1e-6) unit.Haste.Set("expedition", (float)speed);
					double taken = 1 + (big ? Perks.Sum(Knob.BigHurt) : 0) + (unit.Def.Flying ? Perks.Sum(Knob.FlyerHurt) : 0) + (wavesSent == Waves ? Perks.Sum(Knob.LastWaveHurt) : 0);
					if (taken != 1) unit.DamageTaken.Set("expedition", (float)taken);
					if (Omen is { Shield: > 0 } && unit.Parent == null) unit.GiveShield(unit.MaxHealth * (ddouble)Omen.Shield);
				}
				if (execute > 0 && unit.Def.Role is not (EnemyRole.Elite or EnemyRole.Boss) && unit.HealthFraction < execute) unit.Monster.Hurt(unit.MaxHealth);
			}
		}

		void Note(float dt)
		{
			Notes.Seconds += dt;
			int gems = 0, tier = 0, beside = 0;
			HashSet<ElementType> elements = new();
			foreach (GemInstance gem in Game.Inventory.OnBoard)
			{
				gems++;
				tier = Math.Max(tier, gem.Def.Tier);
				elements.Add(gem.Def.Element);
				if (gem.Def.Secondary != ElementType.None) elements.Add(gem.Def.Secondary);
				beside = Math.Max(beside, (int)RelicLibrary.Neighbours(gem));
			}
			Notes.MostGems = Math.Max(Notes.MostGems, gems);
			Notes.HighestTier = Math.Max(Notes.HighestTier, tier);
			Notes.MostBeside = Math.Max(Notes.MostBeside, beside);
			Notes.MostElements = Math.Max(Notes.MostElements, elements.Count);
			Notes.MostRocks = Math.Max(Notes.MostRocks, board.RocksPlaced);
		}

		void OnLevelled(GemInstance gem) { if (Phase == RunPhase.Fighting) Notes.Levelled = true; }

		#endregion What happens in it

		void OnDeath(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase != RunPhase.Fighting) return;
			gone.Add(monster);
			run.Kills++;
			kills++;
			double mend = Perks.Sum(Knob.KillMend);
			if (mend > 0 && run.Kills % 100 == 0) Heal(mend);
			Game.Wallet.Add(CurrencyKind.Gold, monster.GetStat(StatType.Reward) * (ddouble)((1 + Perks.Sum(Knob.GoldGain)) * Teams.GoldFactor(monster)));
		}

		void OnReached(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase != RunPhase.Fighting) return;
			gone.Add(monster);
			Notes.Leaked = true;
			if (++leaks > Perks.Sum(Knob.FreeLeaks)) HurtCore((double)monster.GetStat(StatType.Attack) * (Omen?.LeakHurt ?? 1) * (1 + Perks.Sum(Knob.LeakHurt)));
			Thorns();
			Changed?.Invoke();
		}

		// As in RunLoop: dropped at the end of the step, so every listener can still look them up.
		readonly List<IEntity> gone = new();

		#endregion The fight

		#region Player's controls

		public bool Frozen
		{
			get => TickManager.Frozen;
			set
			{
				if (TickManager.Frozen == value) return;
				TickManager.Frozen = value;
				GameEvents.RaiseFrozenChanged(value);
				Changed?.Invoke();
			}
		}

		/// <summary>All of them from the start: a run is short, and its fights are watched.</summary>
		public int MaxSpeed => 3;
		public int Speed
		{
			get => TickManager.Speed;
			set
			{
				int speed = Math.Clamp(value, 1, MaxSpeed);
				if (TickManager.Speed == speed) return;
				TickManager.Speed = speed;
				Changed?.Invoke();
			}
		}

		public bool Farming { get => false; set { } }
		public bool GoToStage(int globalStage) => false;
		public ddouble GoldPerMinute => 0;

		#endregion Player's controls

		#region Wiring and saving

		public void Attach()
		{
			TickManager.OnTick += Tick;
			EntityEventBus.Subscribe(TriggerType.OnDeath, OnDeath);
			EntityEventBus.Subscribe(TriggerType.OnReached, OnReached);
			Perks.Attach();
			GameEvents.GemFused += OnFused;
			GameEvents.GemScrapped += OnScrapped;
			GameEvents.GemLevelled += OnLevelled;
			Words.Changed += EntityManager.MarkEnhancementsDirty;
		}

		public void Detach()
		{
			TickManager.OnTick -= Tick;
			EntityEventBus.Unsubscribe(TriggerType.OnDeath, OnDeath);
			EntityEventBus.Unsubscribe(TriggerType.OnReached, OnReached);
			Perks.Detach();
			GameEvents.GemFused -= OnFused;
			GameEvents.GemScrapped -= OnScrapped;
			GameEvents.GemLevelled -= OnLevelled;
			Words.Changed -= EntityManager.MarkEnhancementsDirty;
			TickManager.Frozen = false;
			TickManager.Speed = 1;
		}

		/// <summary>Brings up the map of the act, or of a likely first one while in the Hall.</summary>
		public void ShowStage() => board.EnterStage(Stage);

		public void SaveNow() => Game.Save?.SaveNow();

		public string SaveKey => "expedition";
		public string Save()
		{
			run.Core = CoreHealth;
			run.CameBack = cameBack;
			run.Speed = Speed;
			return JsonUtility.ToJson(run);
		}

		/// <summary>Registered last: by now the gems, the money and the layout are back, and a fight that was cut short can put them as they were.</summary>
		public void Load(string json)
		{
			if (Phase == RunPhase.Fighting) RunLoop.ClearField();
			run = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			run.Relics.RemoveAll(id => !RelicLibrary.TryGet(id, out _));
			run.RelicOffer.RemoveAll(id => !RelicLibrary.TryGet(id, out _));
			run.Flasks.RemoveAll(id => FlaskLibrary.Get(id) == null);
			run.CutOffer.RemoveAll(id => CutLibrary.Get(id) == null);
			run.Cuts.RemoveAll(c => c == null || CutLibrary.Get(c.Cut) == null);
			run.Shop.RemoveAll(i => i.Flask != "" ? FlaskLibrary.Get(i.Flask) == null : i.Relic != "" ? !RelicLibrary.TryGet(i.Relic, out _) : !GemLibrary.TryGet(i.Gem, out _));
			route = null;
			Frozen = false;
			Speed = run.Speed;
			kills = owed = 0;
			Perks.EndBoosts();
			cameBack = run.CameBack;
			double core = run.Core;
			if (run.Fighting)
			{
				((Wallet)Game.Wallet).Load(run.Before.Wallet);
				((Inventory)Game.Inventory).Load(run.Before.Inventory);
				board.Load(run.Before.Board);
				core = run.Before.Core;
				cameBack = run.Before.CameBack;
				run.Flasks = run.Before.Flasks.ToList();
				run.Cuts = run.Before.Cuts.ToList();
				run.Fighting = false;
			}
			else if (!Running) Empty();
			CoreHealth = Running ? Math.Clamp(core, 0, CoreMaxHealth) : CoreMaxHealth;
			Phase = Step == ExpeditionStep.Over ? RunPhase.Defeated : Step is ExpeditionStep.Hall ? RunPhase.Idle : RunPhase.Between;
			if (Step == ExpeditionStep.Fight) Prepare();
			if (board.Map != null) ShowStage();
			EntityManager.MarkEnhancementsDirty();
			Changed?.Invoke();
		}

		#endregion Wiring and saving
	}
}
