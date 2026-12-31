using System;
using System.Collections.Generic;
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

namespace GemTD
{
	/// <summary>
	/// Plays the game forward: waves into rounds, rounds into stages, stages into zones and worlds, for as
	/// long as anyone leaves it running. Decides when, never what: WaveComposer picks who comes,
	/// EntityWaveManager brings them in, the Board says where they walk.
	///
	/// Runs entirely on TickManager's step, so freezing stops it and speed only gets it there sooner.
	/// Stages don't end, they run on into the next. Defeat costs ten of them and nothing else, and the way back up is
	/// swept rather than fought; it all goes on by itself.
	/// </summary>
	public class RunLoop : IRunLoop, ISaveable
	{
		readonly Board board;

		public RunLoop(Board board)
		{
			this.board = board;
		}

		#region Where we are

		int stage;
		public int GlobalRound => stage * Balance.RoundsPerStage + RoundInStage;
		public int GlobalStage => stage;
		public int World => GlobalRound / Balance.RoundsPerWorld;
		public int Lap => GlobalRound / Balance.RoundsPerLap;
		public ZoneDef Zone => ZoneLibrary.ForRound(GlobalRound);
		public int StageInZone => stage % Balance.StagesPerZone;
		public int RoundInStage { get; private set; }
		public int WaveInRound => Math.Max(0, wavesSent - 1);
		public int BestRound { get; private set; }
		/// <summary>The stage the furthest uncleared round is in: the last one that can be jumped to.</summary>
		public int FurthestStage => BestRound / Balance.RoundsPerStage;

		/// <summary>The furthest stage since the last defeat: how far back up the player has climbed, and as far as they can jump.</summary>
		public int Reach { get; private set; }

		public RunPhase Phase { get; private set; } = RunPhase.Idle;
		public int EnemiesLeft => Waves == null ? 0 : Waves.MonstersRemainingToSpawn + Waves.MonstersAlive;
		static EntityWaveManager Waves => EntityWaveManager.Instance;

		public event Action Changed;

		/// <summary>For the test lab: rounds are fought by all the same rules, but the map stays the one it was given and nothing is won.</summary>
		public bool Drill;
		/// <summary>For the test lab's dummies: whatever reaches the Core does it no harm.</summary>
		public bool Unbreakable;

		void Enter()
		{
			if (!Drill) board.EnterStage(stage);
		}

		#endregion Where we are

		#region Core

		public double CoreHealth { get; private set; } = Balance.StartingCoreHealth;
		public double CoreMaxHealth => Balance.StartingCoreHealth * (1 + Game.NodeValue(ForgeId.Sanctum, "core_health"));

		/// <summary>The Sanctum's second chance has been used since this stage began.</summary>
		bool cameBack;

		void HurtCore(double amount)
		{
			if (Phase != RunPhase.Fighting || amount <= 0 || Unbreakable) return;
			CoreHealth = Math.Max(0, CoreHealth - amount);
			if (CoreHealth > 0) return;

			double secondChance = Game.NodeValue(ForgeId.Sanctum, "second_chance");
			if (secondChance > 0 && !cameBack)
			{
				cameBack = true;
				CoreHealth = CoreMaxHealth * Math.Min(1, secondChance);
			}
			else Defeat();
		}

		double nextThorn;

		/// <summary>The Sanctum's answer to a leak: everything still on the field loses a share of its full Health.</summary>
		void ThornPulse()
		{
			// Now and then, not at every leak: a share of full Health doesn't care how strong the enemies are, so a
			// crowd running in together would wipe itself out and no gem would be needed at any round.
			if (TickManager.Elapsed < nextThorn) return;
			double share = Game.NodeValue(ForgeId.Sanctum, "thorn_pulse");
			if (share <= 0 || Phase != RunPhase.Fighting) return;
			nextThorn = TickManager.Elapsed + Balance.ThornRest;
			foreach (IEntity entity in EntityManager.GetAllEntities())
			{
				if (entity is Monster && !entity.HasLeftField) entity.Hurt(entity.GetStat(StatType.Health) * (ddouble)share);
			}
		}

		#endregion Core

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

		public int MaxSpeed
		{
			get
			{
				int speed = 1;
				while (speed < Balance.SpeedUnlockRounds.Length && BestRound >= Balance.SpeedUnlockRounds[speed]) speed++;
				return speed;
			}
		}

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

		bool farming;
		public bool Farming
		{
			get => farming;
			set
			{
				if (farming == value) return;
				farming = value;
				if (Phase != RunPhase.Idle) StartStage(farming ? Math.Min(Reach, Math.Max(0, FurthestStage - 1)) : Reach);
				Changed?.Invoke();
			}
		}

		/// <summary>Brings up the map without starting anything, so a new player can place a first gem in peace.</summary>
		public void ShowStage() => Enter();

		/// <summary>Starts, or carries on, from the round the save left off at. After a defeat it skips the rest of the pause.</summary>
		public void StartRun()
		{
			if (Phase == RunPhase.Defeated) FallBack();
			if (Phase != RunPhase.Idle) return;
			Enter();
			board.FillIfEmpty();
			Rest(Balance.RoundBreather);
			Changed?.Invoke();
		}

		/// <summary>While farming, this picks the stage to repeat.</summary>
		public bool GoToStage(int globalStage)
		{
			if (globalStage < 0 || globalStage > Reach) return false;
			StartStage(globalStage);
			return true;
		}

		public void StartOver()
		{
			farming = false;
			Reach = 0;
			StartStage(0);
		}

		#endregion Player's controls

		#region Rounds

		/// <summary>Who comes in a wave (global round, wave from 0). Replaceable, so a test can bring its own.</summary>
		public Func<int, int, List<WaveSpawn>> Compose = WaveComposer.Compose;

		// Simulated seconds.
		double timer;
		double sinceWave;
		int wavesSent;
		/// <summary>The wave a loaded game picks its round up at.</summary>
		int resumeAt;

		/// <summary>From the top of a stage, on a clear field with the Core whole.</summary>
		void StartStage(int globalStage)
		{
			ClearField();
			stage = globalStage;
			RoundInStage = resumeAt = 0;
			Enter();
			board.FillIfEmpty();
			CoreHealth = CoreMaxHealth;
			cameBack = false;
			Util.Game.BattleTracker.Reset(); // it holds on to every gem that ever dealt damage until told to forget
			Rest(Balance.RoundBreather);
			Changed?.Invoke();
		}

		/// <summary>Ten stages down after a defeat, on a whole Core. A farm that turns out too hard only moves down one.</summary>
		void FallBack()
		{
			if (!farming) Reach = Math.Max(0, stage - Balance.DefeatStages);
			StartStage(farming ? Math.Max(0, stage - 1) : Reach);
		}

		void Rest(double seconds)
		{
			Phase = RunPhase.Between;
			timer = seconds;
			wavesSent = 0;
			Sweeping = false;
		}

		static void ClearField()
		{
			if (Waves != null) Waves.ClearWave();
			foreach (IEntity entity in EntityManager.GetAllEntities())
			{
				if (entity is not Monster) continue;
				EntityManager.Despawn(entity);
				EnemyFactory.Forget(entity);
			}
			EnemyField.ClearGround();
			GemFactory.ClearGround();
		}

		void Step(float dt)
		{
			if (Phase == RunPhase.Idle) return;
			if (!Sweeping) FadeGoldRate(dt);

			switch (Phase)
			{
				case RunPhase.Between:
					timer -= dt;
					if (timer <= 0) BeginRound();
					break;
				case RunPhase.Fighting:
					Fight(dt);
					break;
				case RunPhase.Defeated:
					timer -= dt;
					if (timer <= 0) FallBack();
					break;
			}

			foreach (IEntity entity in gone) EnemyFactory.Forget(entity);
			gone.Clear();
		}

		/// <summary>This round is so far behind the best that it's passed over instead of fought. See Balance.SweepMargin.</summary>
		public bool Sweeping { get; private set; }

		void BeginRound()
		{
			if (!farming && GlobalRound < BestRound - Balance.SweepMargin)
			{
				Sweeping = true;
				Game.Wallet?.Add(CurrencyKind.Gold, WaveComposer.TotalGold(GlobalRound) * (ddouble)Balance.GoldGain);
				NextRound();
				timer = Balance.SweepSeconds;
				Changed?.Invoke();
				return;
			}
			Sweeping = false;
			Phase = RunPhase.Fighting;
			wavesSent = resumeAt;
			resumeAt = 0;
			SendWave();
			GameEvents.RaiseRoundStarted(GlobalRound);
		}

		void SendWave()
		{
			if (Waves != null) Waves.SpawnWave(Compose(GlobalRound, wavesSent), GlobalRound);
			wavesSent++;
			sinceWave = 0;
			timer = Balance.EarlyWaveSeconds;
			Changed?.Invoke();
		}

		/// <summary>True once the last wave has been out so long that the Core has begun to give way. See Balance.OvertimeAfter.</summary>
		public bool Overtime => Phase == RunPhase.Fighting && wavesSent == Balance.WavesPerRound && sinceWave > Balance.OvertimeAfter;

		void Fight(float dt)
		{
			sinceWave += dt;
			double mending = Game.NodeValue(ForgeId.Sanctum, "core_regen");
			if (mending > 0) CoreHealth = Math.Min(CoreMaxHealth, CoreHealth + CoreMaxHealth * mending * dt);

			bool arriving = Waves != null && Waves.MonstersRemainingToSpawn > 0;
			if (arriving) return;
			bool clear = Waves == null || Waves.MonstersAlive == 0;

			if (wavesSent < Balance.WavesPerRound)
			{
				timer = clear ? timer - dt : Balance.EarlyWaveSeconds;
				if (timer <= 0 || sinceWave >= Balance.WaveSeconds(GlobalRound)) SendWave();
			}
			else if (clear) ClearRound();
			else if (Overtime) HurtCore(CoreMaxHealth * Balance.OvertimeDrain * dt);
		}

		void ClearRound()
		{
			int cleared = GlobalRound;
			bool lastOfStage = RoundInStage == Balance.RoundsPerStage - 1;
			bool lastOfZone = lastOfStage && StageInZone == Balance.StagesPerZone - 1;
			int clearedStage = stage;
			ZoneDef zone = Zone;
			bool first = cleared >= BestRound;

			BestRound = Math.Max(BestRound, cleared + 1);
			CoreHealth = Math.Min(CoreMaxHealth, CoreHealth + CoreMaxHealth * Balance.RoundMend);
			Rest(Balance.RoundBreather);
			// A listener may send the player somewhere else, so where this round leads is settled first.
			NextRound();

			GameEvents.RaiseRoundCleared(cleared);
			if (lastOfStage)
			{
				GameEvents.RaiseStageCleared(clearedStage);
				if (lastOfZone)
				{
					if (first && !Drill) GrantTrophy(zone);
					GameEvents.RaiseZoneCleared(clearedStage / Balance.StagesPerZone);
				}
			}
			Changed?.Invoke();
		}

		/// <summary>On to the next round, over the end of a stage as if there were none: the Core stays as it is, and the map only changes where a biome does, or when it grows.</summary>
		void NextRound()
		{
			if (RoundInStage < Balance.RoundsPerStage - 1) RoundInStage++;
			else
			{
				RoundInStage = 0;
				if (!farming) stage++;
				Reach = Math.Max(Reach, stage);
				cameBack = false;
				if (!Drill) Util.Game.BattleTracker.Reset(); // it holds on to every gem that ever dealt damage until told to forget
			}
			Enter();
		}

		static void GrantTrophy(ZoneDef zone)
		{
			foreach (GemDef def in GemLibrary.All)
			{
				if (def.Source == GemSource.Trophy && def.TrophyZone == zone.Id) Game.Inventory?.Grant(def.Id, GrantReason.Trophy);
			}
		}

		void Defeat()
		{
			ClearField();
			Phase = RunPhase.Defeated;
			timer = Balance.DefeatPause;
			GameEvents.RaiseDefeated();
			Changed?.Invoke();
		}

		#endregion Rounds

		#region Kills and leaks

		// EntityWaveManager tells the rest of the game about both (GameEvents.EnemyKilled, EnemyLeaked). It hears
		// of them after this does, being made later, so by then the Core has already taken the hit.

		void OnDeath(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase == RunPhase.Idle) return;
			gone.Add(monster);
			// Bounties pays it out; this only measures. Same bonus, so the rate is what lands in the wallet.
			recentGold += monster.GetStat(StatType.Reward) * (ddouble)(Balance.GoldGain * Underfoot.GoldFactor(monster) * Teams.GoldFactor(monster));
		}

		void OnReached(TriggerContext context)
		{
			if (context.Entity is not Monster monster || Phase != RunPhase.Fighting) return;
			gone.Add(monster);
			// However thick the walls, a leak always costs a share of them. Otherwise enough Core health and mending
			// lets a whole round walk past, and rounds are cleared that no gem could win. And however thin, one is never the end:
			// a lone flyer that always slips by would hold the player on one round for good.
			double attack = (double)monster.GetStat(StatType.Attack);
			double common = Balance.BaseAttack * (double)Balance.AttackScale(GlobalRound);
			HurtCore(attack / common * Math.Clamp(common, CoreMaxHealth * Balance.LeakShare, CoreMaxHealth * Balance.LeakCap));
			ThornPulse();
			Changed?.Invoke();
		}

		// Dropped from the factory's books at the end of the step, so every listener to the same event can still look them up.
		readonly List<IEntity> gone = new();

		#endregion Kills and leaks

		#region Gold rate

		// Two fading sums, gold and the time it took: their ratio is a true average from the first minute on,
		// where fading the rate itself would start at zero and take several minutes to catch up.
		ddouble recentGold;
		double recentSeconds;

		void FadeGoldRate(float dt)
		{
			double keep = Math.Exp(-dt / Balance.GoldRateWindow);
			recentGold *= (ddouble)keep;
			recentSeconds = recentSeconds * keep + dt;
		}

		/// <summary>What kills have really been paying, per minute of play at 1x: speed and freezing don't move it, so it's a fair base for offline earnings. Over the first half minute it reads low rather than wild.</summary>
		public ddouble GoldPerMinute => recentGold * (ddouble)(60 / Math.Max(30, recentSeconds));

		#endregion Gold rate

		#region Wiring and saving

		public void Attach()
		{
			TickManager.OnTick += Step;
			EntityEventBus.Subscribe(TriggerType.OnDeath, OnDeath);
			EntityEventBus.Subscribe(TriggerType.OnReached, OnReached);
		}

		public void Detach()
		{
			TickManager.OnTick -= Step;
			EntityEventBus.Unsubscribe(TriggerType.OnDeath, OnDeath);
			EntityEventBus.Unsubscribe(TriggerType.OnReached, OnReached);
			TickManager.Frozen = false;
			TickManager.Speed = 1;
		}

		[Serializable]
		class Saved
		{
			public int Stage, Round, Wave, BestRound, Reach = -1, Speed = 1;
			public bool Farming;
			/// <summary>Share of the Core left, so quitting isn't a way to mend it.</summary>
			public double Core = 1;
			/// <summary>The second chance is once a stage, not once a visit.</summary>
			public bool CameBack;
			public ddouble RecentGold;
			public double RecentSeconds;
		}

		public string SaveKey => "run";

		public string Save() => JsonUtility.ToJson(new Saved
		{
			Stage = stage, Round = RoundInStage, Wave = Phase == RunPhase.Fighting ? wavesSent : resumeAt, BestRound = BestRound, Reach = Reach, Speed = Speed, Farming = farming,
			Core = Phase == RunPhase.Defeated ? 0 : CoreHealth / CoreMaxHealth,
			CameBack = cameBack, RecentGold = recentGold, RecentSeconds = recentSeconds,
		});

		/// <summary>Back to the round the save was in, a few waves earlier, waiting for StartRun.</summary>
		public void Load(string json)
		{
			Saved saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			if (Phase != RunPhase.Idle) ClearField();
			Phase = RunPhase.Idle;
			wavesSent = 0;
			// A round takes a couple of minutes, and a look at the phone may not last that long: it goes on nearly where it was. The
			// waves that may still have been walking come again, so closing the game is no way past them.
			resumeAt = Math.Clamp(saved.Wave - Balance.WavesAgain, 0, Balance.WavesPerRound - 1);
			cameBack = saved.CameBack;
			Frozen = false;
			BestRound = Math.Max(0, saved.BestRound);
			stage = Math.Clamp(saved.Stage, 0, FurthestStage);
			Reach = saved.Reach < 0 ? FurthestStage : Math.Clamp(saved.Reach, stage, FurthestStage);
			RoundInStage = Math.Clamp(saved.Round, 0, Balance.RoundsPerStage - 1);
			farming = saved.Farming;
			recentGold = saved.RecentGold;
			recentSeconds = Math.Max(0, saved.RecentSeconds);
			CoreHealth = CoreMaxHealth * Math.Clamp(saved.Core, 0, 1);
			if (CoreHealth <= 0)
			{
				// Closed on the defeat card: the fall still counts.
				if (!farming) Reach = Math.Max(0, stage - Balance.DefeatStages);
				stage = farming ? Math.Max(0, stage - 1) : Reach;
				RoundInStage = resumeAt = 0;
				CoreHealth = CoreMaxHealth;
				cameBack = false;
			}
			Speed = saved.Speed;
			if (board.Map != null) ShowStage(); // Imported or wiped mid-game: the map on screen is the old game's.
			Changed?.Invoke();
		}

		#endregion Wiring and saving
	}
}
