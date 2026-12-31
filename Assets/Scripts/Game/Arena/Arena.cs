using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Manager;
using TowerDefence.Stages;
using UnityEngine;
using Util.Events;
using Util.Maths;

namespace GemTD
{
	public enum ArenaStep
	{
		/// <summary>At home: gems, rocks and the warband can be changed.</summary>
		Camp,
		/// <summary>My warband against their field.</summary>
		Attack,
		/// <summary>Theirs against mine.</summary>
		Defend,
		/// <summary>The result is on the table.</summary>
		Over,
	}

	/// <summary>
	/// Battles against setups that other players saved, with nobody else online. A battle has two halves: my warband walks
	/// into their defence, then theirs into mine. Whoever does more damage to the other's Core wins. Nobody touches
	/// anything during it; the fight is won in the planning.
	///
	/// The dice are set by the two setups (see SetDice), so a battle always ends the same way, for both players, however fast it's
	/// watched. That's what makes a result worth anything without a server.
	///
	/// This is the run (Game.Run) of its mode, so the board, the camera, the sounds and the pictures follow it as they
	/// follow RunLoop. See GameMode for how the scene gets here, and GameBootstrap.BootArena for what's in it.
	/// </summary>
	public class Arena : IRunLoop, ISaveable
	{
		readonly Board board;
		readonly Inventory inventory;
		readonly ArenaForm form = new();

		public Arena(Board board, Inventory inventory)
		{
			this.board = board;
			this.inventory = inventory;
			board.Held = () => Step == ArenaStep.Camp ? null : "The gems stay where they are until the battle is over.";
			Book = new ArenaBook();
		}

		/// <summary>Setups, rivals, results and rating: everything that's kept.</summary>
		public ArenaBook Book { get; private set; }
		public ArenaStep Step { get; private set; }
		public bool Fighting => Step == ArenaStep.Attack || Step == ArenaStep.Defend;

		public event Action Changed;
		void Say() => Changed?.Invoke();

		#region At home

		/// <summary>What I send and stand behind now, on the ground I'm looking at.</summary>
		public ArenaSetup Mine => Book.Mine;

		/// <summary>True while the arena itself is moving things, so none of it is taken for the player's doing.</summary>
		bool laying;

		/// <summary>Every gem I know, one of each, with those of my setup on their plots.</summary>
		void ShowHome() => Lay(Mine, Book.Gems);

		void Lay(ArenaSetup setup, IEnumerable<GemDef> all)
		{
			laying = true;
			try
			{
				RunLoop.ClearField();
				Dictionary<string, int> plots = setup.Gems.ToDictionary(g => g.gem, g => g.plot);
				List<GemInstance> gems = all.Select(def => new GemInstance { Uid = def.Id, DefId = def.Id, OnBoard = plots.ContainsKey(def.Id), IsNew = false }).ToList();
				string key = ArenaGrounds.KeyOf(setup.Ground);
				// The board first: until it's asked for a map, it doesn't follow the inventory.
				board.Load(Json.Write(new JsonMap
				{
					["Layouts"] = new List<object>
					{
						new JsonMap { ["Map"] = key, ["Gems"] = setup.Gems.Select(g => g.gem).ToList(), ["Plots"] = setup.Gems.Select(g => g.plot).ToList(), ["Rocks"] = setup.Rocks },
					},
				}));
				inventory.Load(JsonUtility.ToJson(new Bag { Gems = gems }));
				ground = setup.Ground;
				board.EnterStage(ArenaGrounds.StageOf(setup.Ground));
			}
			finally { laying = false; }
		}

		[Serializable]
		class Bag { public List<GemInstance> Gems = new(); }

		string ground = "forest";

		void OnBoardChanged()
		{
			if (laying || Step != ArenaStep.Camp || board.Map == null) return;
			Mine.Gems = inventory.OnBoard.Select(g => (g.DefId, board.Marks.ToName(g.Tile))).ToList();
			Mine.Rocks = board.Rocks.Select(board.Marks.ToName).ToList();
			Keep();
			Say();
		}

		static void Keep() => (Game.Save as SaveSystem)?.Request();

		/// <summary>Each ground remembers its own gems and rocks. The warband is the same everywhere.</summary>
		public bool GoTo(string id)
		{
			if (Step != ArenaStep.Camp || !Book.Grounds.Any(z => z.Id == id)) return false;
			if (id == Mine.Ground) return true;
			Book.Ground = id;
			ShowHome();
			Keep();
			Say();
			return true;
		}

		/// <summary>Null if this enemy can lead this wave, else the reason in player words. One that's in another wave already swaps places.</summary>
		public string WhyNotSend(int wave, string enemy)
		{
			if (Step != ArenaStep.Camp) return "The warband is out. Wait for the battle to end.";
			if (!Book.Knows(enemy)) return "You haven't met that one yet.";
			EnemyDef def = EnemyLibrary.Get(enemy);
			bool swap = Mine.Band.Any(w => w.Enemy == enemy);
			bool Another(EnemyRole role) => def.Role == role && !swap && Mine.Band.Where((_, i) => i != wave).Any(w => w.Def?.Role == role);
			if (Another(EnemyRole.Elite)) return "One elite is the most a warband can have.";
			if (Another(EnemyRole.Boss)) return "One boss is the most a warband can have.";
			return null;
		}

		public bool Send(int wave, string enemy)
		{
			if (wave < 0 || wave >= Mine.Band.Length || WhyNotSend(wave, enemy) != null) return false;
			ArenaWave now = Mine.Band[wave];
			int other = Array.FindIndex(Mine.Band, w => w.Enemy == enemy);
			if (other == wave) return true;
			if (other >= 0) (Mine.Band[wave], Mine.Band[other]) = (Mine.Band[other], now);
			else
			{
				now.Enemy = enemy;
				if (!now.CharmFits) now.Charm = "";
			}
			Keep();
			Say();
			return true;
		}

		/// <summary>Puts a charm on a wave, taking it off the one that had it; "" takes it off.</summary>
		public bool Charm(int wave, string charm)
		{
			if (Step != ArenaStep.Camp || wave < 0 || wave >= Mine.Band.Length) return false;
			if (charm != "" && (!Book.Charms.Any(c => c.Id == charm) || !new ArenaWave(Mine.Band[wave].Enemy, charm).CharmFits)) return false;
			foreach (ArenaWave had in Mine.Band) if (had.Charm == charm) had.Charm = "";
			Mine.Band[wave].Charm = charm;
			Keep();
			Say();
			return true;
		}

		/// <summary>What's to be done before a battle can begin, or null.</summary>
		public string WhyNotFight => Step != ArenaStep.Camp ? "One battle at a time." : inventory.OnBoard.Any() ? Mine.BandProblem() : "Put a gem on the field first.";

		#endregion At home

		#region The battle

		public ArenaRival Rival { get; private set; }
		/// <summary>The two halves: damage I did, and damage done to me.</summary>
		public ArenaHalf Out { get; private set; } = new();
		public ArenaHalf Home { get; private set; } = new();
		/// <summary>The half being fought.</summary>
		public ArenaHalf Half => Step == ArenaStep.Defend ? Home : Out;
		public ArenaResult Result { get; private set; }

		/// <summary>As it was when the battle began. Sorted, so both players see the same one.</summary>
		ArenaSetup mine;

		double clock, sinceWave, wavesOverAt;
		int step, sent;
		uint seed;

		public int WavesSent => sent;
		/// <summary>The setup whose gems are on the field, and the one whose enemies are.</summary>
		public ArenaSetup Defender => Step == ArenaStep.Attack ? Rival.Setup : mine;
		public ArenaSetup Attacker => Step == ArenaStep.Attack ? mine : Rival.Setup;

		public bool Fight(ArenaRival rival)
		{
			if (rival == null || WhyNotFight != null || rival.Setup.Problem() != null) return false;
			Rival = rival;
			mine = Mine.Sorted();
			mine.Rating = Book.Rating;
			// Written down before the first blow: quitting half way is no way out of losing, it's fought again from the start.
			Book.Begin(rival);
			Out = new ArenaHalf();
			Home = new ArenaHalf();
			Result = null;
			Begin(ArenaStep.Attack);
			SaveNow();
			return true;
		}

		/// <summary>One half between any two, without asking whether they may: for the test bench.</summary>
		public void Bench(ArenaSetup attacker, ArenaSetup defender)
		{
			Rival = new ArenaRival { Kind = RivalKind.Word, Setup = defender };
			mine = attacker;
			Out = new ArenaHalf();
			Home = new ArenaHalf();
			Begin(ArenaStep.Attack);
		}

		void Begin(ArenaStep half)
		{
			Step = half;
			Frozen = false;
			ArenaSetup field = Defender.Sorted();
			Lay(field, field.Gems.Select(g => GemLibrary.Get(g.gem)));
			seed = Hash(Attacker.Essence() + "|" + field.Essence());
			step = sent = 0;
			Util.Game.BattleTracker.Reset();
			(Game.Teams as Teams)?.Restart();
			clock = sinceWave = 0;
			wavesOverAt = double.PositiveInfinity;
			TowerDefence.Entity.Skills.Buffs.AuraPropagationService.PropagateNow();
			Say();
		}

		static uint Hash(string text)
		{
			uint hash = 2166136261;
			foreach (char c in text) hash = (hash ^ c) * 16777619;
			return hash;
		}

		/// <summary>New dice for every step, not one run of them for the battle: effects on screen throw the same dice, between steps, and must not change who wins.</summary>
		void SetDice()
		{
			if (Fighting) UnityEngine.Random.InitState((int)(seed + (uint)step * 2654435761u));
		}

		void Tick(float dt)
		{
			if (!Fighting) return;
			step++;
			clock += dt;
			sinceWave += dt;
			if (clock < Balance.ArenaLeadIn) return;

			Half.Follow();
			bool coming = Waves.MonstersRemainingToSpawn > 0, clear = !coming && Waves.MonstersAlive == 0;
			if (sent < Balance.ArenaWaves)
			{
				if (sent == 0 || sinceWave >= Balance.ArenaWaveGap || clear && sinceWave >= Balance.ArenaClearGap) SendWave();
			}
			else if (clear || sinceWave >= Balance.ArenaLastCall)
			{
				if (double.IsPositiveInfinity(wavesOverAt))
				{
					Half.Close();
					wavesOverAt = clock;
					Say();
				}
				if (clock - wavesOverAt >= Balance.ArenaPause || skipping) EndHalf();
			}
		}

		void SendWave()
		{
			ArenaWave wave = Attacker.Band[sent];
			List<WaveSpawn> groups = wave.Groups(sent, Defender.Ground);
			Half.Expect(sent, ArenaWave.HealthOf(groups, sent));
			// The wave's number goes in as the round, so everyone in it, and whatever splits off, knows which one it's from.
			Waves.SpawnWave(groups, sent);
			sent++;
			sinceWave = 0;
			Say();
		}

		void EndHalf()
		{
			if (Step == ArenaStep.Attack)
			{
				Begin(ArenaStep.Defend);
				return;
			}
			Step = ArenaStep.Over;
			Skipping = false;
			RunLoop.ClearField();
			Result = Book.End(Rival, mine, Out, Home);
			SaveNow();
			Finished?.Invoke(Result);
			Say();
		}

		/// <summary>The battle has been decided.</summary>
		public event Action<ArenaResult> Finished;

		/// <summary>Back home from the result.</summary>
		public void GoHome()
		{
			if (Step != ArenaStep.Over) return;
			Step = ArenaStep.Camp;
			Rival = null;
			ShowHome();
			Say();
		}

		/// <summary>Walks away from a battle, which counts as losing it.</summary>
		public void GiveUp()
		{
			if (!Fighting) return;
			Skipping = false;
			RunLoop.ClearField();
			Frozen = false;
			Step = ArenaStep.Over;
			Result = Book.End(Rival, mine, null, null);
			SaveNow();
			Finished?.Invoke(Result);
			Say();
		}

		bool skipping, showed;
		/// <summary>Straight to the result: the same battle, with nobody waiting for it. ArenaRunner plays it as fast as the machine can.</summary>
		public bool Skipping
		{
			get => skipping;
			set
			{
				if (skipping == value || value && !Fighting) return;
				skipping = value;
				if (value)
				{
					Frozen = false;
					showed = EnemyFx.Enabled;
					EnemyFx.Enabled = ShotArt.Enabled = false;
				}
				else EnemyFx.Enabled = ShotArt.Enabled = showed;
				Say();
			}
		}

		const float StepLength = 0.02f;

		/// <summary>As much of the rest as fits into this many milliseconds. False once there's nothing left.</summary>
		public bool Rush(double milliseconds)
		{
			System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
			while (Skipping && Fighting && watch.Elapsed.TotalMilliseconds < milliseconds) TickManager.Step(StepLength);
			return Skipping && Fighting;
		}

		// Heard before EntityWaveManager takes the enemy off its books: see GameBootstrap.BootArena.
		void OnReached(TriggerContext context)
		{
			if (!Fighting || EnemyFactory.UnitOf(context.Entity) is not EnemyUnit unit) return;
			Half.GotThrough(unit);
			Say();
		}

		void OnDeath(TriggerContext context)
		{
			if (Fighting && EnemyFactory.UnitOf(context.Entity) is EnemyUnit unit) Half.Fell(unit);
		}

		#endregion The battle

		#region As a run

		static EntityWaveManager Waves => EntityWaveManager.Instance;

		public int GlobalRound => ArenaGrounds.Get(ground).Index * Balance.RoundsPerZone;
		public int World => 0;
		public int Lap => 0;
		public int Reach => 0;
		public ZoneDef Zone => ArenaGrounds.Get(ground);
		public int StageInZone => 0;
		public int RoundInStage => 0;
		public int WaveInRound => Math.Max(0, sent - 1);
		/// <summary>What the board goes by for the size of its maps: grown up, and without the later extras.</summary>
		public int BestRound => Balance.MapWholeRound;
		public RunPhase Phase => !Fighting ? RunPhase.Idle : sent == 0 ? RunPhase.Between : RunPhase.Fighting;
		public int EnemiesLeft => !Fighting || Waves == null ? 0 : Waves.MonstersRemainingToSpawn + Waves.MonstersAlive;
		public double CoreHealth => CoreMaxHealth - (Step == ArenaStep.Camp ? 0 : Half.Damage);
		public double CoreMaxHealth => Balance.ArenaCore;

		public bool Frozen
		{
			get => TickManager.Frozen;
			set
			{
				if (TickManager.Frozen == value) return;
				TickManager.Frozen = value;
				GameEvents.RaiseFrozenChanged(value);
				Say();
			}
		}

		public int MaxSpeed => Balance.SpeedUnlockRounds.Length;
		public int Speed
		{
			get => TickManager.Speed;
			set
			{
				int speed = Math.Clamp(value, 1, MaxSpeed);
				if (TickManager.Speed == speed) return;
				TickManager.Speed = speed;
				Say();
			}
		}

		public bool Farming { get => false; set { } }
		public void StartRun() { }
		public bool GoToStage(int globalStage) => false;
		public ddouble GoldPerMinute => 0;

		#endregion As a run

		#region Wiring and saving

		public void Attach()
		{
			form.Attach();
			TickManager.BeforeStep += SetDice;
			TickManager.OnTick += Tick;
			EntityEventBus.Subscribe(TriggerType.OnReached, OnReached);
			EntityEventBus.Subscribe(TriggerType.OnDeath, OnDeath);
			board.Changed += OnBoardChanged;
		}

		public void Detach()
		{
			Skipping = false;
			form.Detach();
			TickManager.BeforeStep -= SetDice;
			TickManager.OnTick -= Tick;
			EntityEventBus.Unsubscribe(TriggerType.OnReached, OnReached);
			EntityEventBus.Unsubscribe(TriggerType.OnDeath, OnDeath);
			board.Changed -= OnBoardChanged;
			TickManager.Frozen = false;
			TickManager.Speed = 1;
		}

		/// <summary>Once everything is loaded: shows home, or takes up the battle that was going on.</summary>
		public void Open()
		{
			ShowHome();
			ArenaRewards.Tell(Book);
			if (Book.Unfinished is ArenaRival rival)
			{
				Book.Unfinished = null;
				Fight(rival);
			}
		}

		public void SaveNow()
		{
			(Game.Save as SaveSystem)?.SaveNow();
			ArenaRewards.Tell(Book); // After the save, so the main game never pays for a win that isn't kept here.
		}

		public string SaveKey => "arena";
		public string Save() => Book.Write(TickManager.Speed);
		public void Load(string json)
		{
			Book = ArenaBook.Read(json, out int speed);
			Speed = speed;
		}

		#endregion Wiring and saving
	}

	/// <summary>One half of a battle, from the attacker's side.</summary>
	public class ArenaHalf
	{
		/// <summary>Damage to the Core by each wave.</summary>
		public readonly double[] Waves = new double[Balance.ArenaWaves];
		public double Damage => Math.Min(Balance.ArenaCore, Waves.Sum());
		/// <summary>How far they all got, on average, 0 to 1: what decides between equals.</summary>
		public double Ground => Math.Min(1, ground / Balance.ArenaWaves);
		public bool Done { get; private set; }

		readonly double[] health = new double[Balance.ArenaWaves];
		double ground;
		/// <summary>Everyone who set out: the length of the walk they had before them, and what's left of it. Kept up to date, because some go without a word, like one that merges into another.</summary>
		readonly Dictionary<EnemyUnit, (float whole, float left)> walks = new();

		internal void Expect(int wave, double total) => health[wave] = total;

		/// <summary>What part of its wave an enemy is, by health. Pieces that split off are part of whoever they were.</summary>
		double PartOf(EnemyUnit unit) => unit.Round < 0 || unit.Round >= health.Length || health[unit.Round] <= 0 ? 0 : Math.Min(1, (double)unit.MaxHealth / health[unit.Round]);

		internal void Follow()
		{
			foreach (EnemyUnit unit in EnemyField.Units)
			{
				if (unit.HasLeft || unit.Parent != null) continue;
				float left = unit.Body.RemainingDistance;
				walks[unit] = (walks.TryGetValue(unit, out var walk) ? walk.whole : Math.Max(0.1f, left), left);
			}
		}

		internal void GotThrough(EnemyUnit unit)
		{
			// One wave can't do more than its share, however many it called up on the way.
			double most = Balance.ArenaCore / Balance.ArenaWaves;
			if (unit.Round >= 0 && unit.Round < Waves.Length) Waves[unit.Round] = Math.Min(most, Waves[unit.Round] + most * PartOf(unit));
			if (walks.Remove(unit)) ground += PartOf(unit);
		}

		internal void Fell(EnemyUnit unit)
		{
			if (walks.Remove(unit, out var walk)) ground += PartOf(unit) * Math.Clamp(1 - walk.left / walk.whole, 0, 1);
		}

		/// <summary>Whoever is still on the way gets as far as they are.</summary>
		internal void Close()
		{
			foreach (EnemyUnit unit in walks.Keys.ToList()) Fell(unit);
			for (int i = 0; i < Waves.Length; i++) Waves[i] = Math.Round(Waves[i], 3);
			Done = true;
		}
	}
}
