using System;
using System.Collections.Generic;
using System.Linq;
using Player;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Game;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The test lab: any gem at any level on any map, against any round, as often as one likes, and a report of
	/// how it went. Gems come from GemLibrary and enemies from EnemyLibrary, so whatever is added to those is here too.
	///
	/// The rules aren't its own. A test is a real RunLoop told to fight so many rounds and stop (Drill), so what
	/// holds in the lab holds in the game. What is its own is the setup, the searches (how far does it hold, how
	/// strong would it have to be) and the results.
	/// </summary>
	public class Lab : IRunLoop, ISaveable, IGemEnhancement
	{
		/// <summary>In place of every limit on gems, storage and rocks.</summary>
		public const int Room = 999;
		public const int MostResults = 12, MostSetups = 24, DummySeconds = 60;
		/// <summary>Speeds on offer. A search runs at the last.</summary>
		public static readonly int[] Speeds = { 1, 3, 5, 10, 20 };
		/// <summary>So tough that no gem gets anywhere, and still a number everything can count with.</summary>
		const double DummyHealth = 1e250;

		readonly Board board;
		readonly RunLoop loop;
		readonly LabCompendium known;
		static Inventory Bag => (Inventory)Game.Inventory;

		public Lab(Board board, LabCompendium known)
		{
			this.board = board;
			this.known = known;
			loop = new RunLoop(board) { Drill = true, Compose = Compose };
			loop.Changed += () => Changed?.Invoke();
		}

		/// <summary>The fight has moved on.</summary>
		public event Action Changed;
		/// <summary>The setup, the kept setups or the results are different now.</summary>
		public event Action Edited;
		public event Action<LabResult> Finished;

		#region The setup

		LabSetup setup = new();
		/// <summary>To read. Everything that changes it is a method here. Gems and rocks are only brought up to date by Now.</summary>
		public LabSetup Setup => setup;

		/// <summary>The setup with the board as it stands this moment.</summary>
		public LabSetup Now()
		{
			if (board.Marks != null) setup.TakeBoard(board, Bag.OnBoard);
			return setup.Copy();
		}

		/// <summary>Everything but the gems is part of what a test measures, so changing it ends the one that's running.</summary>
		void Change(Action change)
		{
			Stop();
			change();
			setup.Tidy();
			Edited?.Invoke();
		}

		public void SetRound(int round) => Change(() =>
		{
			setup.Round = Math.Clamp(round, 0, LabSetup.MostRound);
			if (setup.OwnMap) return;
			setup.Stage = setup.Round / Balance.RoundsPerStage;
			setup.Size = setup.Round;
			EnterMap();
		});

		public void SetRounds(int rounds) => Change(() => setup.Rounds = rounds);
		public void SetWaves(LabWaves waves) => Change(() =>
		{
			setup.Waves = waves;
			if (waves == LabWaves.Own && setup.Rows.Count == 0) setup.Rows.Add(NewRow());
			if (waves == LabWaves.Dummies && setup.Dummy == "") setup.Dummy = PlainEnemy().Id;
		});
		public void SetDummy(string enemy) => Change(() => setup.Dummy = enemy);
		public void SetDummies(int count) => Change(() => setup.Dummies = count);
		public void SetPower(double power) => Change(() => { setup.Power = Math.Round(power, 2); Strengthen(setup.Power); });
		public void SetMine(bool mine) => Change(() => { setup.Mine = mine && LabCopy.Latest != null; Borrow(); });

		public void AddRow() => Change(() => { if (setup.Rows.Count < LabSetup.MostRows) setup.Rows.Add(NewRow()); });
		public void DropRow(LabRow row) => Change(() => setup.Rows.Remove(row));
		public void ChangeRow(LabRow row, Action<LabRow> change) => Change(() => change(row));

		LabRow NewRow() => new() { Enemy = setup.Rows.Count > 0 ? setup.Rows[^1].Enemy : PlainEnemy().Id };
		/// <summary>The first common walker of the biome the round is in.</summary>
		EnemyDef PlainEnemy()
		{
			string zone = ZoneLibrary.ForRound(setup.Round).Id;
			return EnemyLibrary.All.Where(e => e.Role == EnemyRole.Common && !e.Flying && e.Shield <= 0).OrderByDescending(e => e.Zone == zone).First();
		}

		/// <summary>Every map there is, by the first stage it's played on in the first lap.</summary>
		public static IReadOnlyList<int> Maps => maps ??= Enumerable.Range(0, Balance.ZoneCount * Balance.StagesPerZone).GroupBy(Board.MapKeyFor).Select(g => g.First()).ToList();
		static List<int> maps;
		public int MapIndex => Maps.TakeWhile(stage => Board.MapKeyFor(stage) != Board.MapKeyFor(setup.Stage)).Count();

		/// <summary>Another map, as large as it is by the round tested, but never smaller than it was drawn.</summary>
		public void SetMap(int index) => Change(() =>
		{
			setup.OwnMap = true;
			setup.Stage = Maps[(index % Maps.Count + Maps.Count) % Maps.Count];
			setup.Size = Math.Max(setup.Round, Balance.MapWholeRound);
			EnterMap();
		});

		public void FollowRound() { setup.OwnMap = false; SetRound(setup.Round); }

		/// <summary>The board moves the gems along by itself. A small map may not have a plot for each: those left over go.</summary>
		void EnterMap()
		{
			board.EnterStage(setup.Stage);
			HashSet<Vector2Int> taken = new();
			List<GemInstance> lost = Bag.All.Where(g => !g.OnBoard || !IsPlot(g.Tile) || !taken.Add(g.Tile)).ToList();
			if (lost.Count > 0) Bag.Swap(lost, Array.Empty<GemInstance>());
		}

		bool IsPlot(Vector2Int tile) => board.Map.InBounds(tile) && board.Map.GetTile(tile).Type == TileType.Buildable;

		/// <summary>Puts all of a setup in place of what's here.</summary>
		public void Restore(LabSetup from)
		{
			Stop();
			setup = from.Copy();
			if (LabCopy.Latest == null) setup.Mine = false;
			Bag.Swap(Bag.All, Array.Empty<GemInstance>());
			board.Load(null); // forgets the layouts too: this one says where everything goes
			Borrow();
			Strengthen(setup.Power);
			board.EnterStage(setup.Stage);

			HashSet<Vector2Int> taken = new();
			List<GemInstance> gems = new();
			foreach (LabGem gem in setup.Gems)
			{
				if (!board.Marks.TryFind(gem.Plot, out Vector2Int tile) || !IsPlot(tile) || !taken.Add(tile)) continue;
				GemInstance made = new() { DefId = gem.Id, Level = gem.Level, Runes = gem.Runes.ToList(), OnBoard = true, X = tile.x, Y = tile.y, IsNew = false };
				if (!string.IsNullOrEmpty(gem.Uid) && gems.All(g => g.Uid != gem.Uid)) made.Uid = gem.Uid;
				gems.Add(made);
			}
			Bag.Swap(Array.Empty<GemInstance>(), gems);
			foreach (int rock in setup.Rocks) if (board.Marks.TryFind(rock, out Vector2Int tile)) board.PlaceRock(tile);
			EntityManager.MarkEnhancementsDirty();
			Edited?.Invoke();
		}

		#endregion The setup

		#region Gems

		int level = 10;
		/// <summary>What the next gem put down comes at.</summary>
		public int Level
		{
			get => level;
			set
			{
				level = Math.Clamp(value, 1, LabSetup.MostLevel);
				foreach (GemInstance sample in samples.Values) sample.Level = level;
				Edited?.Invoke();
			}
		}

		readonly Dictionary<GemDef, GemInstance> samples = new();

		/// <summary>One of each kind that belongs to nobody, for picking up: putting it down leaves a copy (Stamp).</summary>
		public GemInstance Sample(GemDef def)
		{
			if (!samples.TryGetValue(def, out GemInstance sample)) samples[def] = sample = new GemInstance { DefId = def.Id, Level = level, IsNew = false };
			return sample;
		}

		public bool IsSample(GemInstance gem) => gem != null && samples.TryGetValue(gem.Def, out GemInstance sample) && sample == gem;

		/// <summary>A new gem like the sample on this plot, in place of whatever stood there.</summary>
		public bool Stamp(GemInstance sample, Vector2Int tile)
		{
			if (board.WhyNotPlace(sample, tile) != null) return false;
			GemInstance there = board.GemAt(tile), made = Another(sample.Def);
			Bag.Swap(there == null ? Array.Empty<GemInstance>() : new[] { there }, new[] { made });
			bool placed = board.Place(made, tile);
			Touch();
			return placed;
		}

		GemInstance Another(GemDef def) => new() { DefId = def.Id, Level = level, IsNew = false };

		/// <summary>One more of these, wherever the board thinks it does most. Null if every plot is taken.</summary>
		public GemInstance AddBest(GemDef def)
		{
			GemInstance made = Another(def);
			Bag.Swap(Array.Empty<GemInstance>(), new[] { made });
			board.AutoFill();
			if (!made.OnBoard || !IsPlot(made.Tile))
			{
				Bag.Swap(new[] { made }, Array.Empty<GemInstance>());
				return null;
			}
			Touch();
			return made;
		}

		public void Remove(GemInstance gem)
		{
			Bag.Swap(new[] { gem }, Array.Empty<GemInstance>());
			Touch();
		}

		public void Clear()
		{
			Bag.Swap(Bag.All, Array.Empty<GemInstance>());
			foreach (Vector2Int rock in board.Rocks.ToList()) board.RemoveRock(rock);
			Touch();
		}

		public void SetLevel(IEnumerable<GemInstance> gems, int to)
		{
			foreach (GemInstance gem in gems.ToList())
			{
				gem.Level = Math.Clamp(to, 1, LabSetup.MostLevel);
				GemFactory.ApplyLevel(gem);
			}
			EntityManager.MarkEnhancementsDirty(); // some bonuses go by level
			Touch();
		}

		/// <summary>The board has changed. In the middle of a test that's allowed, but the result has to own up to it.</summary>
		void Touch()
		{
			if (Testing) touched = true;
			Edited?.Invoke();
		}

		#endregion Gems

		#region Strength

		double strength;

		void Strengthen(double power)
		{
			if (strength == power) return;
			strength = power;
			EntityManager.MarkEnhancementsDirty();
		}

		public IEnumerable<IStatMod> GetMods(IEntity entity) => entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();
		public IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			if (strength != 0) yield return new StatMod(new ddouble(1, strength), StatType.Attack, MathOperation.Multiply);
		}

		/// <summary>The player's own upgrades, or none at all. Machines and places grow while a test runs, so every test starts by doing this again.</summary>
		void Borrow()
		{
			LabCopy from = setup.Mine ? LabCopy.Latest : null;
			foreach (ISaveable part in LabCopy.Borrowed()) part.Load(from?.For(part.SaveKey));
			known.Load(from);
			Bag.KnowOnly(from?.Discovered ?? new List<string>());
			EntityManager.MarkEnhancementsDirty();
		}

		#endregion Strength

		#region Testing

		public bool Testing { get; private set; }
		/// <summary>What the running test is for.</summary>
		public LabKind Kind { get; private set; }
		/// <summary>From 1, while searching.</summary>
		public int Try { get; private set; }
		int tryRound, cleared, killed, leaked, wave;
		double tryPower, seconds;
		public double TryPower => tryPower;
		/// <summary>Of fighting so far, in this try.</summary>
		public double Seconds => seconds;
		bool touched, over;
		readonly Dictionary<string, int> through = new();
		LabSetup tested;

		/// <summary>Null if a test can start, else why not.</summary>
		public string WhyNotTest() => Bag.OnBoard.Any() ? null : "Put a gem on the field first";

		public bool Test(LabKind kind = LabKind.Test)
		{
			if (WhyNotTest() != null) return false;
			Stop();
			Kind = kind;
			tested = Now();
			// A search asks about rounds; dummies never lose.
			if (kind != LabKind.Test && tested.Waves == LabWaves.Dummies) tested.Waves = setup.Waves = LabWaves.Game;
			touched = false;
			Try = 1;
			tryRound = setup.Round;
			tryPower = setup.Power;
			low = high = null;
			step = kind == LabKind.Climb ? Balance.RoundsPerStage : 1;
			if (kind != LabKind.Test)
			{
				slower = speed;
				speed = Speeds[^1];
			}
			Begin();
			Edited?.Invoke();
			return true;
		}

		/// <summary>Ends a running test with nothing to show for it.</summary>
		public void Stop()
		{
			if (!Testing) return;
			End();
			Edited?.Invoke();
		}

		void Begin()
		{
			Borrow();
			Strengthen(tryPower);
			cleared = killed = leaked = wave = 0;
			seconds = 0;
			over = false;
			through.Clear();
			loop.Unbreakable = setup.Waves == LabWaves.Dummies;
			Ready(tryRound);
			BattleTracker.Reset();
			Testing = true;
			loop.StartRun();
		}

		/// <summary>The loop at the top of a round, on a clear field and with the Core whole.</summary>
		void Ready(int round)
		{
			loop.Load($"{{\"Stage\":{round / Balance.RoundsPerStage},\"Round\":{round % Balance.RoundsPerStage},\"BestRound\":{round},\"Core\":1,\"Speed\":1}}");
			TickManager.Speed = speed;
		}

		void End()
		{
			Testing = false;
			if (slower > 0) speed = slower;
			slower = 0;
			Ready(setup.Round);
			Strengthen(setup.Power);
			// A goal met next door may have handed out a gem.
			List<GemInstance> gifts = Bag.All.Where(g => !g.OnBoard).ToList();
			if (gifts.Count > 0) Bag.Swap(gifts, Array.Empty<GemInstance>());
			Changed?.Invoke();
		}

		List<WaveSpawn> Compose(int round, int turn)
		{
			switch (setup.Waves)
			{
				case LabWaves.Dummies: return new List<WaveSpawn> { Row(setup.Dummy, setup.Dummies, "", DummyHealth) };
				case LabWaves.Own when setup.Rows.Count > 0:
					LabRow row = setup.Rows[turn % setup.Rows.Count];
					return new List<WaveSpawn> { Row(row.Enemy, row.Count, row.Affix, 1) };
				default: return WaveComposer.Compose(round, turn);
			}
		}

		static WaveSpawn Row(string enemy, int count, string affix, double health) => new()
		{
			// Spread out like a wave of the game's own, however many there are.
			Enemy = EnemyLibrary.Get(enemy), Count = count, Period = Math.Min(0.8f, Balance.WaveSecondsLarge / count), HealthFactor = health,
			Affixes = affix == "" ? new List<string>() : new List<string> { affix },
		};

		/// <summary>Who leads a wave of the test, for showing what's coming.</summary>
		public EnemyDef LeadOf(int round, int turn) => setup.Waves == LabWaves.Game ? WaveComposer.LeadOf(round, turn) : Compose(round, turn)[0].Enemy;

		void OnCleared(int round)
		{
			if (!Testing) return;
			cleared++;
			over |= cleared >= (Kind == LabKind.Test ? setup.Rounds : 1);
		}
		void OnDefeated() => over |= Testing;
		void OnKilled(EnemyDef def, Vector3 at) => killed++;
		void OnLeaked(EnemyDef def, Vector3 at)
		{
			leaked++;
			through[def.Id] = through.GetValueOrDefault(def.Id) + 1;
		}

		/// <summary>After the loop's own step, so a round that has just ended has ended for everyone.</summary>
		void Tick(float dt)
		{
			if (!Testing) return;
			if (loop.Phase == RunPhase.Fighting)
			{
				seconds += dt;
				wave = loop.WaveInRound + 1;
				if (setup.Waves == LabWaves.Dummies && seconds >= DummySeconds) over = true;
			}
			if (over) Over();
		}

		void Over()
		{
			bool held = setup.Waves == LabWaves.Dummies || loop.Phase != RunPhase.Defeated;
			LabResult result = Report(held);
			if (Kind != LabKind.Test && Try < MostTries && Next(held))
			{
				Try++;
				Begin();
				return;
			}
			if (Kind == LabKind.Climb) result.Answer = low ?? -1;
			if (Kind == LabKind.Strength) result.Answer = high ?? tryPower;
			result.Open = Kind == LabKind.Climb ? high == null : Kind == LabKind.Strength && (high == null || low == null);
			result.Tries = Try;
			End();
			results.Insert(0, result);
			// The oldest go, but never the one the others are held against.
			while (results.Count > MostResults) results.Remove(results.Last(r => r.Number != against));
			(Game.Save as SaveSystem)?.Request();
			Edited?.Invoke();
			Finished?.Invoke(result);
		}

		LabResult Report(bool held)
		{
			LabResult result = new()
			{
				Kind = Kind, Setup = tested, Held = held, Touched = touched, Cleared = cleared, Wave = wave, Killed = killed, Leaked = leaked, Seconds = seconds,
				Core = loop.CoreHealth / loop.CoreMaxHealth, Number = results.Count == 0 ? 1 : results.Max(r => r.Number) + 1,
				Leaks = through.OrderByDescending(p => p.Value).Take(5).Select(p => new LabLeak { Enemy = p.Key, Count = p.Value }).ToList(),
			};
			Dictionary<GemInstance, LabShare> by = Bag.OnBoard.ToDictionary(g => g, g => new LabShare { Id = g.DefId, Level = g.Level });
			foreach ((IEntity attacker, string _, BattleTracker.Entry entry) in BattleTracker.GetReport())
			{
				if ((attacker as Tower)?.Gem is not GemInstance gem) continue;
				if (!by.TryGetValue(gem, out LabShare share)) by[gem] = share = new LabShare { Id = gem.DefId, Level = gem.Level }; // taken off half way
				share.Damage += entry.TotalDamage;
				share.Hits += entry.Hits;
				result.Damage += entry.TotalDamage;
			}
			result.Gems = by.Values.OrderByDescending(s => s.Damage, Comparer<ddouble>.Create((a, b) => a < b ? -1 : b < a ? 1 : 0)).ToList();
			return result;
		}

		#endregion Testing

		#region Searching

		/// <summary>Enough to double the way up to the last round there is and halve it down to one again.</summary>
		const int MostTries = 40;
		/// <summary>Strengths closer together than this (in powers of ten) aren't told apart: about 5%.</summary>
		const double FineEnough = 0.02;

		// Climbing, low is the last round that held and high the first that didn't. For strength it's the other way
		// round: low wasn't enough and high was.
		double? low, high;
		double step;

		/// <summary>Whether there's another try to make, and which. Out from the start in growing steps until it lies between two tries, then halving.</summary>
		bool Next(bool held)
		{
			bool climbing = Kind == LabKind.Climb;
			double now = climbing ? tryRound : tryPower;
			if (held == climbing) low = now; else high = now;

			double least = climbing ? 0 : -LabSetup.MostPower, most = climbing ? LabSetup.MostRound : LabSetup.MostPower, next;
			if (low is double a && high is double b)
			{
				if (b - a <= (climbing ? 1 : FineEnough)) return false;
				next = (a + b) / 2;
				if (climbing) next = Math.Floor(next);
			}
			else
			{
				next = Math.Clamp(low != null ? now + step : now - step, least, most);
				if (next == now) return false;
				step *= 2;
			}
			if (climbing) tryRound = (int)next;
			else tryPower = next;
			return true;
		}

		#endregion Searching

		#region Results and kept setups

		readonly List<LabResult> results = new();
		/// <summary>Newest first.</summary>
		public IReadOnlyList<LabResult> Results => results;

		int against;
		/// <summary>The result new ones are held against, or null for whichever came before.</summary>
		public LabResult Against => results.Find(r => r.Number == against);
		public void HoldAgainst(LabResult result)
		{
			against = result == null || against == result.Number ? 0 : result.Number;
			Edited?.Invoke();
		}

		/// <summary>What a result is best compared with: the chosen one, else the last of its kind before it. Null for none.</summary>
		public LabResult Rival(LabResult result)
		{
			if (Against is LabResult chosen && chosen != result) return chosen;
			return results.Where(r => r.Number < result.Number && r.Kind == result.Kind && r.Setup.Waves == result.Setup.Waves).OrderByDescending(r => r.Number).FirstOrDefault();
		}

		public void Forget(LabResult result)
		{
			results.Remove(result);
			Edited?.Invoke();
		}

		List<LabSetup> kept = new();
		public IReadOnlyList<LabSetup> Kept => kept;

		/// <summary>Null if there's no room for another.</summary>
		public LabSetup Keep(LabSetup what = null)
		{
			if (kept.Count >= MostSetups) return null;
			LabSetup copy = (what ?? Now()).Copy();
			int number = 1;
			while (kept.Any(k => k.Name == $"Setup {number}")) number++;
			if (copy.Name == "" || kept.Any(k => k.Name == copy.Name) || copy.Name == "My board") copy.Name = $"Setup {number}";
			setup.Name = copy.Name;
			kept.Add(copy);
			(Game.Save as SaveSystem)?.Request();
			Edited?.Invoke();
			return copy;
		}

		public void Drop(LabSetup what)
		{
			kept.Remove(what);
			Edited?.Invoke();
		}

		#endregion Results and kept setups

		#region As a run, for the rest of the game

		public int GlobalRound => Testing ? loop.GlobalRound : setup.Round;
		public int World => GlobalRound / Balance.RoundsPerWorld;
		/// <summary>The biome of the map, whoever walks on it.</summary>
		public ZoneDef Zone => board.Zone ?? ZoneLibrary.ForRound(setup.Stage * Balance.RoundsPerStage);
		public int StageInZone => GlobalRound / Balance.RoundsPerStage % Balance.StagesPerZone;
		public int RoundInStage => GlobalRound % Balance.RoundsPerStage;
		public int WaveInRound => Testing ? loop.WaveInRound : 0;
		/// <summary>With the player's own upgrades it's the player's own, whichever round is tried: the forges ask it what's open and what it's worth.</summary>
		public int BestRound => setup.Mine && LabCopy.Latest != null ? LabCopy.Latest.Best : setup.Size;
		public int GrownTo => setup.Size;
		public RunPhase Phase => Testing ? loop.Phase : RunPhase.Idle;
		public int EnemiesLeft => Testing ? loop.EnemiesLeft : 0;
		public double CoreHealth => loop.CoreHealth;
		public double CoreMaxHealth => loop.CoreMaxHealth;
		public bool Frozen { get => loop.Frozen; set => loop.Frozen = value; }

		int speed = 3, slower;
		public int MaxSpeed => Speeds[^1];
		public int Speed
		{
			get => speed;
			set
			{
				speed = Math.Clamp(value, 1, MaxSpeed);
				if (slower > 0) slower = speed;
				TickManager.Speed = speed;
				Changed?.Invoke();
			}
		}

		public bool Farming { get => false; set { } }
		public void StartRun() => Test();
		public bool GoToStage(int globalStage) => false;
		public ddouble GoldPerMinute => 0;

		#endregion As a run, for the rest of the game

		#region Wiring and saving

		public void Attach()
		{
			loop.Attach();
			TickManager.OnTick += Tick;
			EntityManager.RegisterEnhancementSystem(this);
			GameEvents.RoundCleared += OnCleared;
			GameEvents.Defeated += OnDefeated;
			GameEvents.EnemyKilled += OnKilled;
			GameEvents.EnemyLeaked += OnLeaked;
		}

		public void Detach()
		{
			loop.Detach();
			TickManager.OnTick -= Tick;
			EntityManager.UnregisterEnhancementSystem(this);
			GameEvents.RoundCleared -= OnCleared;
			GameEvents.Defeated -= OnDefeated;
			GameEvents.EnemyKilled -= OnKilled;
			GameEvents.EnemyLeaked -= OnLeaked;
		}

		/// <summary>Brings up what was here last time; the first time, the player's own board if they have one.</summary>
		public void Open()
		{
			LabSetup mine = LabCopy.Latest?.Board;
			Restore(fresh && mine != null && mine.Gems.Count > 0 ? mine : setup);
			fresh = false;
			Ready(setup.Round);
		}

		bool fresh = true;

		[Serializable]
		class Saved
		{
			public LabSetup Setup = new();
			public List<LabSetup> Kept = new();
			public List<LabResult> Results = new();
			public int Against, Level = 10, Speed = 3;
		}

		public string SaveKey => "lab";
		public string Save() => JsonUtility.ToJson(new Saved { Setup = Now(), Kept = kept, Results = results, Against = against, Level = level, Speed = slower > 0 ? slower : speed });

		/// <summary>Waits for Open: the board isn't there yet.</summary>
		public void Load(string json)
		{
			fresh = string.IsNullOrEmpty(json);
			Saved saved = fresh ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			setup = (saved.Setup ?? new LabSetup()).Tidy();
			kept = (saved.Kept ?? new()).Where(k => k != null).Select(k => k.Tidy()).ToList();
			results.Clear();
			results.AddRange((saved.Results ?? new()).Where(r => r?.Setup != null));
			foreach (LabResult result in results)
			{
				result.Setup.Tidy();
				result.Gems = (result.Gems ?? new()).Where(g => GemLibrary.TryGet(g.Id ?? "", out _)).ToList();
				result.Leaks = (result.Leaks ?? new()).Where(l => EnemyLibrary.All.Any(e => e.Id == l.Enemy)).ToList();
			}
			against = saved.Against;
			level = Math.Clamp(saved.Level, 1, LabSetup.MostLevel);
			speed = Math.Clamp(saved.Speed, 1, MaxSpeed);
		}

		#endregion Wiring and saving
	}
}
