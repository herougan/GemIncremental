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
		/// <summary>One of the two.</summary>
		public string Gem = "", Relic = "";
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
		class Snapshot { public string Wallet, Inventory, Board; public double Core; public bool CameBack; }

		[Serializable]
		class Saved
		{
			public ExpeditionStep Step = ExpeditionStep.Hall;
			public int Seed, Rolls, Heat, Act, Row = -1, Lane, Echoes, Rooms, Kills, Speed = 1;
			public string Satchel = "";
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
		public ExpeditionPicks Picks { get; }
		public ExpeditionPerks Perks { get; }

		public Expedition(Board board)
		{
			this.board = board;
			Picks = new ExpeditionPicks(this);
			Perks = new ExpeditionPerks(this);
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
		public ExpeditionRoute Route => route ??= new ExpeditionRoute(run.Seed, run.Act);
		public Satchel Satchel => ExpeditionHall.Satchels.FirstOrDefault(s => s.Id == run.Satchel) ?? ExpeditionHall.Satchels[0];
		public ZoneDef Zone => ZoneLibrary.All.FirstOrDefault(z => z.Id == run.Zones.ElementAtOrDefault(run.Act)) ?? ZoneLibrary.All[0];
		public string ZoneOf(int act) => run.Zones.ElementAtOrDefault(act);
		public bool Won => run.Won;
		public int RoomsCleared => run.Rooms;
		public int Kills => run.Kills;
		/// <summary>What the run has earned so far. Paid out when it ends, however it ends.</summary>
		public int Echoes => (int)Math.Round(run.Echoes * Balance.HeatEchoes(run.Heat));

		// The rest of the game asks where it is in rounds. The zone comes out right, and a boss room looks like the end of one.
		int Stage => ZoneIndex(Zone.Id) * Balance.StagesPerZone + (run.Seed & 0xffff) / 7 % Math.Max(1, Zone.Maps.Length) * Balance.StagesPerZone / Math.Max(1, Zone.Maps.Length);
		static int ZoneIndex(string id) { for (int i = 0; i < ZoneLibrary.All.Count; i++) if (ZoneLibrary.All[i].Id == id) return i; return 0; }
		public int GlobalRound => Stage * Balance.RoundsPerStage;
		public int World => 0;
		public int StageInZone => Running && Room == RoomKind.Boss ? Balance.StagesPerZone - 1 : 0;
		public int RoundInStage => Running && Room == RoomKind.Boss ? Balance.RoundsPerStage - 1 : 0;
		public int WaveInRound => Room is RoomKind.Boss or RoomKind.Elite && wavesSent == Waves ? Balance.WavesPerRound - 1 : Math.Min(Balance.WavesPerRound - 2, Math.Max(0, wavesSent - 1));
		public int BestRound => GlobalRound;
		/// <summary>Whole maps from the start, a little larger each act, and with one more stone for the enemies in each.</summary>
		public int GrownTo => run.Act == 0 ? Balance.MapWholeRound : Balance.StoneRounds[Math.Min(run.Act, Balance.StoneRounds.Length) - 1];

		public int Waves => ExpeditionWaves.Count(Room);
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

		public bool SetOut(string satchel, int heat, int? seed = null)
		{
			if (Running) return false;
			Satchel with = Hall.OpenSatchels.FirstOrDefault(s => s.Id == satchel);
			if (with == null || heat < 0 || heat > Hall.OpenHeat) return false;

			run = new Saved { Seed = seed ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue), Heat = heat, Satchel = satchel, Step = ExpeditionStep.Route, Speed = Speed };
			Hall.Remember(satchel, heat);
			route = null;
			Empty();
			Random random = Dice();
			foreach (string[] zones in ZonesOfAct) run.Zones.Add(zones[random.Next(zones.Length)]);

			Game.Wallet.Add(CurrencyKind.Gold, Balance.ExpeditionStartGold + Perks.Sum(Knob.StartGold));
			AddRelic(RelicLibrary.Get(with.Relic));
			for (int i = (int)Perks.Sum(Knob.StartRelics); i > 0; i--) GiveRandomRelic(RelicRarity.Common);
			CoreHealth = CoreMaxHealth;
			cameBack = false;
			foreach (string gem in with.Gems) Game.Inventory.Grant(gem, GrantReason.Starter);
			Phase = RunPhase.Between;
			EnterAct();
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
			run.Won = won;
			run.Step = ExpeditionStep.Over;
			run.Fighting = false;
			if (won) run.Echoes += Balance.EchoesForWin;
			Phase = RunPhase.Defeated;
			Frozen = false;
			Hall.Finish(Echoes, run.Rooms, won, run.Heat);
			if (won) GameEvents.RaiseZoneCleared(Stage / Balance.StagesPerZone);
			else GameEvents.RaiseDefeated();
			Raise();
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
			board.EnterStage(Stage);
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
			run.Echoes += Balance.EchoesForRoom(run.Act);
			run.Step = ExpeditionStep.Route;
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
		}

		public bool Buy(ShopItem item)
		{
			if (Step != ExpeditionStep.Shop || item.Sold || !run.Shop.Contains(item) || !Game.Wallet.TrySpend(CurrencyKind.Dust, PriceOf(item))) return false;
			item.Sold = true;
			if (item.Relic != "") AddRelic(RelicLibrary.Get(item.Relic));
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
			return Leave();
		}

		public bool Train()
		{
			if (Step != ExpeditionStep.Camp) return false;
			Temper(Balance.CampLevels);
			return Leave();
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
			Raise();
			return true;
		}

		#endregion Curio

		#endregion Rooms

		#region What can happen to a run

		/// <summary>A fresh source for one decision. The count is saved, so it can't be asked twice.</summary>
		internal Random Dice() => new(unchecked(run.Seed * 92821 + ++run.Rolls * 68917));

		public void Heal(double amount)
		{
			CoreHealth = Math.Min(CoreMaxHealth, CoreHealth + Math.Max(0, amount));
			Raise();
		}

		/// <summary>From a curio: it never takes the last of the Core.</summary>
		public void Hurt(double amount)
		{
			CoreHealth = Math.Max(1, CoreHealth - amount);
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

		/// <summary>One gem turned into another where it stands.</summary>
		internal GemInstance Recast(GemInstance old, GemDef into)
		{
			GemInstance made = Inventory.Make(into.Id, old.Level);
			(made.OnBoard, made.X, made.Y) = (old.OnBoard, old.X, old.Y);
			((Inventory)Game.Inventory).Replace(new List<GemInstance> { old }, made, GrantReason.Other);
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
		public bool HasPick => run.RelicOffer.Count > 0 || Picks.PendingPicks > 0;

		RelicDef RollRelic(RelicRarity rarity, Random random, ICollection<string> besides)
		{
			List<RelicDef> pool = RelicLibrary.All.Where(r => r.Rarity == rarity && !run.Relics.Contains(r.Id) && !besides.Contains(r.Id)).ToList();
			// All of the common ones found: a rare one then, rather than nothing.
			if (pool.Count == 0 && rarity == RelicRarity.Common) return RollRelic(RelicRarity.Rare, random, besides);
			return pool.Count == 0 ? null : pool[random.Next(pool.Count)];
		}

		/// <summary>Three to choose from. Common offers have rare ones among them; an elite's (rare) have more.</summary>
		void OfferRelics(RelicRarity rarity)
		{
			Random random = Dice();
			run.RelicOffer.Clear();
			for (int i = 0; i < Balance.ExpeditionChoices; i++)
			{
				RelicRarity roll = rarity == RelicRarity.Boss ? rarity : random.NextDouble() < (rarity == RelicRarity.Rare ? 0.55 : 0.3) ? RelicRarity.Rare : RelicRarity.Common;
				RelicDef relic = RollRelic(roll, random, run.RelicOffer);
				if (relic != null) run.RelicOffer.Add(relic.Id);
			}
		}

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

		void AddRelic(RelicDef relic)
		{
			double before = CoreMaxHealth;
			run.Relics.Add(relic.Id);
			Hall.See(relic.Id);
			// A bigger Core comes with the extra in it. A smaller one only spills what no longer fits.
			CoreHealth = Math.Clamp(CoreHealth + Math.Max(0, CoreMaxHealth - before), 1, CoreMaxHealth);
			EntityManager.MarkEnhancementsDirty();
		}

		#endregion Relics

		#region Core

		public double CoreHealth { get; private set; } = Balance.ExpeditionCore;
		public double CoreMaxHealth => Math.Max(5, Balance.ExpeditionCore + Perks.Sum(Knob.Core));
		/// <summary>Phoenix Ash has been used in this act.</summary>
		bool cameBack;

		void HurtCore(double amount)
		{
			if (Phase != RunPhase.Fighting || amount <= 0) return;
			CoreHealth = Math.Max(0, CoreHealth - amount);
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
			coming = ExpeditionWaves.Compose(run.Seed, Zone.Id, run.Act, run.Row, run.Lane, Room, run.Heat);
			wavesSent = 0;
			Phase = RunPhase.Idle;
		}

		/// <summary>Starts the fight that has been prepared.</summary>
		public void StartRun()
		{
			if (Step != ExpeditionStep.Fight || Phase != RunPhase.Idle) return;
			board.FillIfEmpty();
			run.Before = new Snapshot
			{
				Wallet = ((Wallet)Game.Wallet).Save(), Inventory = ((Inventory)Game.Inventory).Save(), Board = board.Save(), Core = CoreHealth, CameBack = cameBack,
			};
			run.Fighting = true;
			Util.Game.BattleTracker.Reset();
			Phase = RunPhase.Fighting;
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
			double mending = Perks.Sum(Knob.CoreRegen);
			if (mending > 0) CoreHealth = Math.Min(CoreMaxHealth, CoreHealth + CoreMaxHealth * mending * dt);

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
			run.Fighting = false;
			run.Before = new Snapshot();
			Phase = RunPhase.Between;
			coming.Clear();
			GemFactory.ClearGround();
			EnemyField.ClearGround();

			Heal(Perks.Sum(Knob.HealAfterFight));
			Game.Wallet.Add(CurrencyKind.Dust, (room == RoomKind.Boss ? Balance.BossFightDust : room == RoomKind.Elite ? Balance.EliteFightDust : Balance.FightDust) + Perks.Sum(Knob.DustAfterFight));
			run.Echoes += room == RoomKind.Boss ? Balance.EchoesForBoss : room == RoomKind.Elite ? Balance.EchoesForElite : 0;
			Cleared();
			GameEvents.RaiseRoundCleared(GlobalRound);

			if (room == RoomKind.Boss && run.Act == Balance.ExpeditionActs - 1)
			{
				End(true);
				return;
			}
			Picks.Add(1);
			if (room == RoomKind.Elite) OfferRelics(RelicRarity.Rare);
			if (room == RoomKind.Boss)
			{
				OfferRelics(RelicRarity.Boss);
				Heal(CoreMaxHealth * Balance.BossHeal);
				GameEvents.RaiseStageCleared(Stage);
				run.Act++;
				run.Row = -1;
				run.Lane = 0;
				run.Path.Clear();
				cameBack = false;
				EnterAct();
			}
			Raise();
		}

		void OnDeath(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase != RunPhase.Fighting) return;
			gone.Add(monster);
			run.Kills++;
			Game.Wallet.Add(CurrencyKind.Gold, monster.GetStat(StatType.Reward) * (ddouble)(1 + Perks.Sum(Knob.GoldGain)));
		}

		void OnReached(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase != RunPhase.Fighting) return;
			gone.Add(monster);
			HurtCore((double)monster.GetStat(StatType.Attack));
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
		}

		public void Detach()
		{
			TickManager.OnTick -= Tick;
			EntityEventBus.Unsubscribe(TriggerType.OnDeath, OnDeath);
			EntityEventBus.Unsubscribe(TriggerType.OnReached, OnReached);
			Perks.Detach();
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
			run.Shop.RemoveAll(i => i.Relic != "" ? !RelicLibrary.TryGet(i.Relic, out _) : !GemLibrary.TryGet(i.Gem, out _));
			route = null;
			Frozen = false;
			Speed = run.Speed;
			cameBack = run.CameBack;
			double core = run.Core;
			if (run.Fighting)
			{
				((Wallet)Game.Wallet).Load(run.Before.Wallet);
				((Inventory)Game.Inventory).Load(run.Before.Inventory);
				board.Load(run.Before.Board);
				core = run.Before.Core;
				cameBack = run.Before.CameBack;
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
