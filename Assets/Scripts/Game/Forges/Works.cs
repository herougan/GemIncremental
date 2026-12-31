using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity.Monster;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	public enum MachineId { Crushinator, Press, Wheel, Bench, Dial, Orrery, Bell, Box, Loom }

	/// <summary>One machine of the hall: it counts something, and each time the count is full it goes round once.</summary>
	public class Machine
	{
		public MachineId Id;
		public string Name;
		/// <summary>What it counts, in player words: "kills".</summary>
		public string Counts;
		public string Description;
		public string Icon;
		public int UnlockRound;
		/// <summary>What a loop brings, or null for a machine that only drives others.</summary>
		public CurrencyKind? Product;
		/// <summary>The part of the count that's done.</summary>
		public double Progress;
		/// <summary>How often it has gone round in all.</summary>
		public double Loops;
		/// <summary>What it counts to now, upgrades included.</summary>
		public Func<double> Size;
		/// <summary>What one loop brings now.</summary>
		public Func<ddouble> Yield;
		/// <summary>What it has been counting per minute of play lately, which is how it goes on while the player is away.</summary>
		public double PerMinute;
		/// <summary>The part it's fitted with, or null.</summary>
		public Fitting Fitted;

		public bool IsOpen => (Game.Run?.BestRound ?? 0) >= UnlockRound || Loops > 0 || Progress > 0;
		public double Fraction => Math.Clamp(Progress / Size(), 0, 1);
	}

	/// <summary>
	/// The machine hall: clocks that don't run on time. Each machine counts something else the player does (kills, tiles
	/// walked, upgrades bought, real minutes, or how often other machines have gone round), and each can be sped up in its
	/// own way, so there's nearly always one about to go round. The first of them, the Crushinator, is the beat the others keep.
	///
	/// Everything here only listens. A machine is one row in Machines and a call to Feed; a loop pays its product and may
	/// feed another machine, never one before it in the list, so a chain always ends.
	/// </summary>
	public class Works : Player.Forge, IWorks
	{
		static readonly int Kinds = Enum.GetValues(typeof(MachineId)).Length;
		readonly List<Machine> machines = new();
		public IReadOnlyList<Machine> Machines => machines;
		public Machine this[MachineId id] => machines[(int)id];

		/// <summary>A machine has gone round, this many times at once.</summary>
		public event Action<Machine, double> Looped;

		public Works() : base(ForgeId.Works, "Machine Hall", "Every loop counts", Rows())
		{
			void Add(MachineId id, string name, string counts, string description, int round, CurrencyKind? product, Func<double> size, Func<double> more)
			{
				machines.Add(new Machine
				{
					Id = id, Name = name, Counts = counts, Description = description, Icon = "machine_" + id.ToString().ToLowerInvariant(), UnlockRound = round, Product = product,
					Size = () => Math.Max(1, size()), Yield = () => product == null ? 0 : Balance.YieldScale(BestRound) * (ddouble)((1 + more()) * (1 + Value("star_all")) * (1 + Places.Gift(PlaceTable.Clockworks)) * (1 + BoxGift) * (this[id].Fitted?.More?.Invoke() ?? 1)),
				});
			}
			Add(MachineId.Crushinator, "The Slime Crushinator", "kills", "Everything you defeat goes in the vat. When it's full, it goes round.", Balance.CrushRound, null,
				() => Balance.CrushLoop / (1 + Value("crush_size")), () => 0);
			Add(MachineId.Press, "Crystal Press", "Crushinator loops", "Squeezes what the Crushinator leaves into crystals.", Balance.PressRound, CurrencyKind.Crystal,
				() => Balance.PressLoop / (1 + Value("press_need")), () => Value("press_yield"));
			Add(MachineId.Wheel, "Wayfarer's Wheel", "tiles walked", "Turns under the feet of whoever is on the path. A longer way round turns it further.", Balance.WheelRound, CurrencyKind.Mile,
				() => Balance.WheelLoop / (1 + Value("wheel_size")), () => Value("wheel_yield"));
			Add(MachineId.Bench, "Apprentice's Bench", "upgrades bought", "Watches you work. Every level you buy, of a gem or at a forge, teaches it something.", Balance.BenchRound, CurrencyKind.Spark,
				() => Balance.BenchLoop / (1 + Value("bench_size")), () => Value("bench_yield"));
			Add(MachineId.Dial, "Moon Dial", "minutes", $"Real minutes, whether you're here or not, but each one you play counts as {1 + Balance.DialPlaying:0}. Every time it comes round your gems are stronger for good, a little more so for each biome behind you, and every machine before it goes round once.", Balance.DialRound, null,
				() => Balance.DialLoop / (1 + Value("dial_speed")), () => 0);
			Add(MachineId.Orrery, "The Orrery", "loops of any machine", "Every turn of every other machine moves the planets a little.", Balance.OrreryRound, CurrencyKind.Star,
				() => Balance.OrreryLoop / (1 + Value("orrery_size")), () => Value("star_yield"));
			// The late ones make no money of their own. Each does something else no other does.
			Add(MachineId.Bell, "The Echo Bell", "critical hits", $"Every critical hit makes it hum. When it rings, one other machine answers: it goes round as often as in half a minute of play.", Balance.BellRound, null,
				() => Balance.BellLoop / (1 + Value("bell_size")), () => 0);
			Add(MachineId.Box, "The Music Box", "notes", $"A round in which nobody reaches your Core plays a note. The next plays two, then three, up to {Balance.BoxRun}, until somebody gets through. Every time its loops double, all machines make more.", Balance.BoxRound, null,
				() => Balance.BoxLoop / (1 + Value("box_size")), () => 0);
			Add(MachineId.Loom, "The Loom", "threads", "In every round you clear, each kind of gem that lands a hit spins a thread. When there are enough, it weaves you a gem.", Balance.LoomRound, null,
				() => Balance.LoomLoop / (1 + Value("loom_size")), () => 0);
		}

		#region Upgrades

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "crush_size", Name = "Smaller Vat", Description = "The Crushinator needs fewer kills to go round.", UnlockRound = Balance.CrushRound, MaxLevel = 100,
				Text = "+{0} Crushinator speed",
				Price = Price.Rounds(2, 1.9), Curve = Curve.Growing(0.1, 10, 1.5),
			},
			new NodeRow
			{
				Id = "crush_big", Name = "Wider Jaws", Description = "Elites and bosses fill the vat by more.", Currency = CurrencyKind.Dust, UnlockRound = Balance.CrushRound + 10, MaxLevel = 60,
				Text = "+{0} from elites and bosses",
				Price = Price.Elites(8, 1.2), Curve = Curve.Linear(0.5, 10, 2.5),
			},
			new NodeRow
			{
				Id = "press_need", Name = "Tighter Screw", Description = "The Press needs fewer Crushinator loops.", Currency = CurrencyKind.Dust, UnlockRound = Balance.PressRound, MaxLevel = 40,
				Text = "+{0} Press speed",
				Price = Price.Elites(12, 1.3), Curve = Curve.Linear(0.1, 10, 0.5),
			},
			new NodeRow
			{
				Id = "press_yield", Name = "Seed Crystals", Description = "Every pressing brings more crystals.", Currency = CurrencyKind.Crystal, UnlockRound = Balance.PressRound,
				Text = "+{0} crystals",
				Price = Price.Grow(4, 1.6), Curve = Curve.Growing(0.2, 10, Balance.WorksMore),
			},
			new NodeRow
			{
				Id = "press_power", Name = "Crystal Lattice", Description = "Crystal set behind every gem makes it hit harder.", Currency = CurrencyKind.Crystal, UnlockRound = Balance.PressRound,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Grow(5, 1.3), Curve = Curve.Growing(Balance.WorksStep, 10, Balance.WorksJump),
			},
			new NodeRow
			{
				Id = "crush_rhythm", Name = "In the Rhythm", Description = "Gems fall in with the beat: stronger each time the Crushinator's loops double.", Currency = CurrencyKind.Crystal, UnlockRound = Balance.PressRound + 25,
				Text = "+{0} attack per doubling", Stat = StatType.Attack, Per = gem => Doublings(MachineId.Crushinator),
				Price = Price.Grow(20, 1.8), Curve = Curve.Linear(0.01, 10, 0.05),
			},
			new NodeRow
			{
				Id = "wheel_size", Name = "Oiled Axle", Description = "The Wheel needs fewer tiles to go round.", UnlockRound = Balance.WheelRound, MaxLevel = 100,
				Text = "+{0} Wheel speed",
				Price = Price.Rounds(2, 1.9), Curve = Curve.Growing(0.1, 10, 1.5),
			},
			new NodeRow
			{
				Id = "wheel_yield", Name = "Long Memory", Description = "Every turn of the Wheel brings more miles.", Currency = CurrencyKind.Mile, UnlockRound = Balance.WheelRound,
				Text = "+{0} miles",
				Price = Price.Grow(4, 1.6), Curve = Curve.Growing(0.2, 10, Balance.WorksMore),
			},
			new NodeRow
			{
				Id = "wheel_gold", Name = "Toll Road", Description = "Whoever walks your path pays for it: kills bring more Gold.", Currency = CurrencyKind.Mile, UnlockRound = Balance.WheelRound,
				Text = "+{0} Gold",
				Price = Price.Grow(5, 1.3), Curve = Curve.Growing(0.05, 10, Balance.WorksToll),
			},
			new NodeRow
			{
				Id = "wheel_power", Name = "Sore Feet", Description = "The further they've come, the harder they fall.", Currency = CurrencyKind.Mile, UnlockRound = Balance.WheelRound + 30,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Grow(6, 1.35), Curve = Curve.Growing(Balance.WorksStep, 10, Balance.WorksJump),
			},
			new NodeRow
			{
				Id = "bench_size", Name = "Quick Study", Description = "The Apprentice learns from fewer upgrades.", Currency = CurrencyKind.Dust, UnlockRound = Balance.BenchRound, MaxLevel = 40,
				Text = "+{0} Bench speed",
				Price = Price.Elites(12, 1.3), Curve = Curve.Linear(0.1, 10, 0.5),
			},
			new NodeRow
			{
				Id = "bench_yield", Name = "Bright Ideas", Description = "Every lesson strikes more sparks.", Currency = CurrencyKind.Spark, UnlockRound = Balance.BenchRound,
				Text = "+{0} sparks",
				Price = Price.Grow(4, 1.6), Curve = Curve.Growing(0.2, 10, Balance.WorksMore),
			},
			new NodeRow
			{
				Id = "bench_power", Name = "Second Pair of Hands", Description = "The Apprentice finishes what you began, on every gem.", Currency = CurrencyKind.Spark, UnlockRound = Balance.BenchRound,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Grow(5, 1.3), Curve = Curve.Growing(Balance.WorksStep, 10, Balance.WorksJump),
			},
			new NodeRow
			{
				Id = "dial_speed", Name = "Early Moonrise", Description = "The Moon Dial comes round sooner.", Currency = CurrencyKind.Dust, UnlockRound = Balance.DialRound, MaxLevel = 20,
				Text = "+{0} Dial speed",
				Price = Price.Elites(20, 1.6), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "orrery_size", Name = "Closer Orbits", Description = "The Orrery needs fewer loops to come round.", Currency = CurrencyKind.Star, UnlockRound = Balance.OrreryRound, MaxLevel = 60,
				Text = "+{0} Orrery speed",
				Price = Price.Grow(3, 1.5), Curve = Curve.Growing(0.1, 10, 1.5),
			},
			new NodeRow
			{
				Id = "star_yield", Name = "Bright Nights", Description = "Every turn of the Orrery brings more stars.", Currency = CurrencyKind.Star, UnlockRound = Balance.OrreryRound,
				Text = "+{0} stars",
				Price = Price.Grow(4, 1.6), Curve = Curve.Growing(0.2, 10, Balance.WorksMore),
			},
			new NodeRow
			{
				Id = "star_all", Name = "Tides", Description = "Every machine brings more of what it makes.", Currency = CurrencyKind.Star, UnlockRound = Balance.OrreryRound,
				Text = "+{0} from every machine",
				Price = Price.Grow(5, 1.5), Curve = Curve.Growing(0.1, 10, 1.6),
			},
			new NodeRow
			{
				Id = "star_power", Name = "Written in the Stars", Description = "Every gem, everywhere, for good.", Currency = CurrencyKind.Star, UnlockRound = Balance.OrreryRound,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Grow(5, 1.3), Curve = Curve.Growing(Balance.WorksStep, 10, Balance.WorksJump),
			},
			new NodeRow
			{
				Id = "bell_size", Name = "Thinner Bronze", Description = "The Bell rings after fewer critical hits.", Currency = CurrencyKind.Dust, UnlockRound = Balance.BellRound, MaxLevel = 40,
				Text = "+{0} Bell speed",
				Price = Price.Elites(20, 1.3), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "bell_ring", Name = "Heavier Clapper", Description = "Whoever answers the Bell goes round more often.", Currency = CurrencyKind.Star, UnlockRound = Balance.BellRound, MaxLevel = 40,
				Text = "+{0} turns from every ring",
				Price = Price.Grow(20, 1.8), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "box_size", Name = "Shorter Tune", Description = "The Music Box comes round after fewer notes.", Currency = CurrencyKind.Dust, UnlockRound = Balance.BoxRound, MaxLevel = 40,
				Text = "+{0} Music Box speed",
				Price = Price.Elites(20, 1.3), Curve = Curve.Linear(0.1),
			},
			new NodeRow
			{
				Id = "box_voice", Name = "Second Voice", Description = "Each doubling of its loops is worth more.", Currency = CurrencyKind.Star, UnlockRound = Balance.BoxRound, MaxLevel = 40,
				Text = "+{0} from every machine per doubling",
				Price = Price.Grow(20, 1.8), Curve = Curve.Linear(0.01),
			},
			new NodeRow
			{
				Id = "loom_size", Name = "Quick Shuttle", Description = "The Loom weaves with fewer threads.", Currency = CurrencyKind.Dust, UnlockRound = Balance.LoomRound, MaxLevel = 20,
				Text = "+{0} Loom speed",
				Price = Price.Elites(25, 1.5), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "loom_thread", Name = "Finer Thread", Description = "What it weaves may turn out a tier better.", Currency = CurrencyKind.Star, UnlockRound = Balance.LoomRound, MaxLevel = 10,
				Text = "{0} chance of a better gem",
				Price = Price.Grow(200, 3), Curve = Curve.Linear(0.05),
			},
		};

		/// <summary>What the Music Box makes of every machine, and what it will at the next doubling.</summary>
		public double BoxGift => Doublings(this[MachineId.Box].Loops) * (Balance.BoxGift + Value("box_voice"));
		public double BoxNext => (Doublings(this[MachineId.Box].Loops) + 1) * (Balance.BoxGift + Value("box_voice"));
		/// <summary>How often the machine it's tied to goes round when the Bell rings.</summary>
		public double RingTurns => TurnsFor(Rung);
		/// <summary>The same if it were tied to this machine.</summary>
		public double TurnsFor(MachineId machine) => Math.Max(1, Math.Floor(this[machine].PerMinute / Math.Max(1e-9, this[machine].Size()) * Balance.BellMinutes * (1 + Value("bell_ring"))));
		public MachineId Rung => this[MachineId.Bell].Fitted?.Rings ?? MachineId.Crushinator;

		/// <summary>Whole doublings only: gems are brought up to date when one is reached, not with every loop.</summary>
		static double Doublings(MachineId id) => Game.Works == null ? 0 : Doublings(Game.Works.Machines[(int)id].Loops);
		static double Doublings(double loops) => Math.Floor(Math.Log(1 + loops, 2));

		/// <summary>The Dial's gift so far, as a power of ten. Kept as it was given: the gift grows, and what was given before stays what it was.</summary>
		double moon;
		/// <summary>What the Dial's loops have made of every gem's attack so far. The one bonus in the game that grows with the calendar: it compounds, and playing hurries it, up to a point.</summary>
		public ddouble MoonPower => new ddouble(1, moon);
		/// <summary>What its next loop adds.</summary>
		public double MoonGift => Balance.DialGift * (1 + Balance.DialPerBiome * (BestRound / Balance.RoundsPerZone));

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;
			if (moon > 0) yield return new StatMod(MoonPower, StatType.Attack, MathOperation.Multiply);
		}

		/// <summary>Which machine an upgrade belongs to, by the front of its id.</summary>
		public static MachineId MachineOf(ForgeNode node) => node.Id.Split('_')[0] switch
		{
			"crush" => MachineId.Crushinator, "press" => MachineId.Press, "wheel" => MachineId.Wheel, "bench" => MachineId.Bench, "dial" => MachineId.Dial, "bell" => MachineId.Bell, "box" => MachineId.Box, "loom" => MachineId.Loom, _ => MachineId.Orrery,
		};

		#endregion Upgrades

		#region Fittings

		/// <summary>What each watched fitting would have counted lately, whether it's in or not, and what there was to count. By the same fading window as the pace.</summary>
		readonly Dictionary<string, double> tried = new();
		readonly double[] bare = new double[Kinds];
		static readonly string[] watched = Fittings.All.Where(f => f.Watched).Select(f => f.Id).ToArray();

		/// <summary>How many times over a fitting makes its machine work as things are: 1 is no better than nothing. NaN if that can't be said, or not yet.</summary>
		public double Worth(Fitting fitting)
		{
			if (fitting.Speed != null) return fitting.Speed();
			if (fitting.More != null) return fitting.More();
			if (!fitting.Watched || bare[(int)fitting.Machine] <= 0) return double.NaN;
			return tried.GetValueOrDefault(fitting.Id) / bare[(int)fitting.Machine];
		}

		/// <summary>Puts a part in its machine. Taking one out for another empties the machine: its count starts over.</summary>
		public bool Fit(Fitting fitting)
		{
			Machine machine = this[fitting.Machine];
			if (!machine.IsOpen || machine.Fitted == fitting) return false;
			// The pace it had was with the old part.
			double was = Pace(machine.Fitted), now = Pace(fitting);
			recent[(int)machine.Id] *= now / was;
			machine.PerMinute *= now / was;
			if (machine.Fitted != null) machine.Progress = 0;
			machine.Fitted = fitting;
			GameEvents.RaiseMachineFitted(fitting);
			return true;
		}

		/// <summary>How much faster a machine counts with this part in.</summary>
		double Pace(Fitting fitting)
		{
			if (fitting == null || fitting.More != null || fitting.Does != null) return 1;
			double worth = Worth(fitting);
			return worth > 0 ? worth : 1;
		}

		/// <summary>Something to count that the machine's parts see differently: how much of it, and what each watched part makes of that. A part that isn't named counts it plain.</summary>
		void Count(MachineId id, double amount, bool pace, (string Fitting, double Times) a, (string Fitting, double Times) b, (string Fitting, double Times) c = default)
		{
			bare[(int)id] += amount;
			double times = this[id].Fitted?.Speed?.Invoke() ?? 1;
			Try(a); Try(b); Try(c);
			amount *= times;
			if (pace) recent[(int)id] += amount;
			Feed(id, amount);

			void Try((string Fitting, double Times) part)
			{
				if (part.Fitting == null) return;
				tried[part.Fitting] = tried.GetValueOrDefault(part.Fitting) + amount * part.Times;
				if (this[id].Fitted?.Id == part.Fitting) times = part.Times;
			}
		}

		#endregion Fittings

		#region Counting

		/// <summary>This much more of what a machine counts.</summary>
		public void Feed(MachineId id, double amount)
		{
			Machine machine = this[id];
			if (amount <= 0 || !machine.IsOpen) return;
			double size = machine.Size();
			machine.Progress += amount;
			if (machine.Progress < size) return;
			double loops = Math.Floor(machine.Progress / size);
			machine.Progress = Math.Max(0, machine.Progress - loops * size);
			GoRound(machine, loops);
		}

		void GoRound(Machine machine, double loops)
		{
			double before = Doublings(machine.Loops);
			machine.Loops += loops;
			if (machine.Product is CurrencyKind kind) Game.Wallet?.Add(kind, machine.Yield() * loops);
			if (machine.Id == MachineId.Crushinator && Doublings(machine.Loops) > before && Value("crush_rhythm") > 0) TowerDefence.Entity.EntityManager.MarkEnhancementsDirty();
			Looped?.Invoke(machine, loops);

			switch (machine.Id)
			{
				case MachineId.Crushinator: Feed(MachineId.Press, loops); break;
				case MachineId.Dial:
					moon += loops * Math.Log10(1 + MoonGift);
					TowerDefence.Entity.EntityManager.MarkEnhancementsDirty();
					// The press gets its turn from the Crushinator's, like any other.
					double turns = machine.Fitted?.Id == "dial_drive" ? loops * 2 : loops;
					foreach (MachineId other in new[] { MachineId.Crushinator, MachineId.Wheel, MachineId.Bench }) if (this[other].IsOpen) GoRound(this[other], turns);
					break;
				case MachineId.Bell:
					if (this[Rung].IsOpen) GoRound(this[Rung], loops * RingTurns);
					break;
				case MachineId.Loom:
					for (int i = 0; i < Math.Min(loops, 20); i++) Weave(machine.Loops - i);
					break;
			}
			if (machine.Id == MachineId.Orrery || !this[MachineId.Orrery].IsOpen) return;
			bool inner = machine.Id is MachineId.Crushinator or MachineId.Press;
			Count(MachineId.Orrery, loops, false, ("orrery_inner", inner ? Balance.FitInner : 1), ("orrery_outer", inner ? 1 : Balance.FitOuter));
		}

		// What came in since the last look, so the pace can be measured. By machine.
		readonly double[] recent = new double[Kinds];
		double recentSeconds;

		double walkedBefore = MonsterController.TilesWalked, flownBefore = MonsterController.TilesFlown;

		void Tick(float dt)
		{
			if (Game.Run == null || Game.Run.Sweeping) return;
			double walked = MonsterController.TilesWalked - walkedBefore;
			double flown = MonsterController.TilesFlown - flownBefore;
			walkedBefore += walked;
			flownBefore += flown;
			if (!looked) Look();
			if (walked > 0) Count(MachineId.Wheel, walked, true, ("wheel_wings", 1 + flown / walked * (Balance.FitWings - 1)), default);

			if (Game.Run.Phase == RunPhase.Idle) return;
			double keep = Math.Exp(-dt / Balance.WorksRateWindow);
			recentSeconds = recentSeconds * keep + dt;
			for (int i = 0; i < bare.Length; i++) bare[i] *= keep;
			foreach (string fitting in watched) if (tried.TryGetValue(fitting, out double had)) tried[fitting] = had * keep;
			foreach (Machine machine in machines)
			{
				recent[(int)machine.Id] *= keep;
				machine.PerMinute = recent[(int)machine.Id] * 60 / Math.Max(60, recentSeconds);
			}
		}

		void Weave(double number)
		{
			string seed = "loom" + number;
			if (this[MachineId.Loom].Fitted?.Id == "loom_dust") { Rewards.Pay(Rewards.DustRounds(Balance.LoomDust), GrantReason.Woven, seed); return; }
			Rewards.Pay(Rewards.FittingGem(Seed.Random(seed + "fine").NextDouble() < Value("loom_thread") ? 1 : 0), GrantReason.Woven, seed);
		}

		/// <summary>Rounds in a row in which nobody reached the Core.</summary>
		public int CleanRun { get; private set; }
		int fought = -1;
		bool leaked;
		readonly HashSet<GemDef> spinning = new();

		void OnRound(int round)
		{
			fought = round;
			leaked = false;
			spinning.Clear();
		}

		void OnLeak(EnemyDef enemy, Vector3 at)
		{
			// Several may get through in one round; that's one round spoiled.
			if (leaked) return;
			leaked = true;
			CleanRun = this[MachineId.Box].Fitted?.Id == "box_soft" ? CleanRun / 2 : 0;
		}

		void OnHit(GemInstance gem, EnemyDef enemy, ddouble amount, bool crit, Vector3 at)
		{
			if (gem?.Def != null) spinning.Add(gem.Def);
			if (!crit || !this[MachineId.Bell].IsOpen) return;
			recent[(int)MachineId.Bell]++;
			Feed(MachineId.Bell, 1);
		}

		void OnCleared(int round)
		{
			if (round != fought) return; // It began before the game was opened: nobody saw all of it.
			fought = -1;
			if (!leaked)
			{
				string part = this[MachineId.Box].Fitted?.Id;
				CleanRun = Math.Min(CleanRun + 1, part == "box_long" ? Balance.FitLongRun : Balance.BoxRun);
				Feed(MachineId.Box, CleanRun * (part == "box_finale" && round % Balance.RoundsPerStage == Balance.RoundsPerStage - 1 ? Balance.FitFinale : 1));
			}
			Spin(spinning);
		}

		/// <summary>The threads of one round, from the kinds that did something in it.</summary>
		public void Spin(IReadOnlyCollection<GemDef> kinds)
		{
			string part = this[MachineId.Loom].Fitted?.Id;
			Feed(MachineId.Loom, kinds.Count + (part == "loom_fine" ? kinds.Count(k => k.Tier >= Balance.FitFineTier) : part == "loom_colour" ? kinds.Select(k => k.Element).Distinct().Count() : 0));
		}

		void OnKill(EnemyDef enemy, Vector3 at)
		{
			double big = enemy.Role == EnemyRole.Boss ? Balance.BossCrush : enemy.Role == EnemyRole.Elite ? Balance.EliteCrush : 0;
			(bool gate, bool core) = Fittings.Near(at);
			Count(MachineId.Crushinator, (big > 0 ? big * (1 + Value("crush_big")) : 1) * Places.CountsFor(at), true,
				("crush_gate", gate ? Balance.FitGate : 1), ("crush_core", core ? Balance.FitCore : 1), ("crush_big", big > 0 ? Balance.FitBig : 1));
		}

		// Levels as last seen: neither event says how many were bought at once.
		readonly Dictionary<string, int> levels = new();
		bool looked;

		/// <summary>Takes note of every level there is, so the next purchase is counted for what it is and not for what was there already.</summary>
		void Look()
		{
			levels.Clear();
			looked = true;
			if (Game.Inventory != null) foreach (GemInstance gem in Game.Inventory.All) levels[gem.Uid] = gem.Level;
			foreach (IForge forge in Game.Forges.Values) foreach (ForgeNode node in forge.Nodes) levels[Key(forge, node)] = node.Level;
		}

		static string Key(IForge forge, ForgeNode node) => forge.Id + ":" + node.Id;

		void Seen(string key, int level, int before, bool forge)
		{
			int known = levels.TryGetValue(key, out int last) ? last : before;
			levels[key] = level;
			if (level <= known) return;
			// Not part of its pace: nobody buys anything while they're away.
			Count(MachineId.Bench, level - known, false, ("bench_gems", forge ? 0.5 : Balance.FitLesson), ("bench_forge", forge ? Balance.FitLesson : 0.5));
		}

		void OnLevelled(GemInstance gem) => Seen(gem.Uid, gem.Level, gem.Level - 1, false);
		void OnGained(GemInstance gem, GrantReason reason) => levels[gem.Uid] = gem.Level;
		void OnBought(IForge forge, ForgeNode node) => Seen(Key(forge, node), node.Level, node.Level - 1, true);
		void OnFused(GemInstance gem)
		{
			if (this[MachineId.Bench].Fitted?.Id == "bench_fuse") Feed(MachineId.Bench, this[MachineId.Bench].Size() * Balance.FitFusion);
		}

		/// <summary>
		/// Minutes of play that still count for more on the Dial. They're used up by playing and come back by the clock, a full
		/// day's worth in a day, so long sittings pay but leaving the game open day and night doesn't.
		/// </summary>
		public double Moonlight { get; private set; } = Balance.DialPlayDay;

		/// <summary>Real time with the game open.</summary>
		public void Minutes(double minutes)
		{
			if (!(minutes > 0)) return;
			Refill(minutes);
			double lit = Math.Min(minutes, Moonlight);
			// Nothing is used up before there's a Dial to use it.
			if (this[MachineId.Dial].IsOpen) Moonlight -= lit;
			Hours(minutes + lit * Balance.DialPlaying, true);
		}

		void Hours(double minutes, bool here) => Count(MachineId.Dial, minutes, false, ("dial_here", here ? 1 + Balance.FitHere : 1), ("dial_away", here ? 1 : 1 + Balance.FitAway));

		void Refill(double minutes) => Moonlight = Math.Min(Balance.DialPlayDay, Moonlight + Math.Max(0, minutes) * Balance.DialPlayDay / (24 * 60));

		/// <summary>Time away: the machines go on at the pace they had, for as much of it as the farm is paid for. The Dial needs no one, so it counts every minute.</summary>
		public void Away(double paidMinutes, double allMinutes)
		{
			foreach (MachineId id in new[] { MachineId.Crushinator, MachineId.Wheel, MachineId.Bell }) Feed(id, this[id].PerMinute * paidMinutes);
			Refill(allMinutes);
			if (allMinutes > 0) Hours(allMinutes, false);
		}

		public override void Listen(bool on)
		{
			TickManager.OnTick -= Tick;
			GameEvents.EnemyKilled -= OnKill;
			GameEvents.EnemyLeaked -= OnLeak;
			GameEvents.HitLanded -= OnHit;
			GameEvents.RoundStarted -= OnRound;
			GameEvents.RoundCleared -= OnCleared;
			GameEvents.GemLevelled -= OnLevelled;
			GameEvents.GemFused -= OnFused;
			GameEvents.GemGained -= OnGained;
			GameEvents.ForgeBought -= OnBought;
			if (!on) return;
			walkedBefore = MonsterController.TilesWalked;
			flownBefore = MonsterController.TilesFlown;
			looked = false; // Other forges may still be on their way in: the first step looks.
			TickManager.OnTick += Tick;
			GameEvents.EnemyKilled += OnKill;
			GameEvents.EnemyLeaked += OnLeak;
			GameEvents.HitLanded += OnHit;
			GameEvents.RoundStarted += OnRound;
			GameEvents.RoundCleared += OnCleared;
			GameEvents.GemLevelled += OnLevelled;
			GameEvents.GemFused += OnFused;
			GameEvents.GemGained += OnGained;
			GameEvents.ForgeBought += OnBought;
		}

		#endregion Counting

		#region Save

		[Serializable]
		class MachineState { public string Id, Fitted; public double Progress, Loops, Recent, Bare; }
		[Serializable]
		class PartState { public string Id; public double Tried; }
		[Serializable]
		class WorksState : ForgeState { public List<MachineState> Machines = new(); public List<PartState> Parts = new(); public int CleanRun; public double RecentSeconds, Moon, Moonlight = Balance.DialPlayDay; }

		public override string Save()
		{
			WorksState state = WriteLevels(new WorksState { CleanRun = CleanRun, RecentSeconds = recentSeconds, Moon = moon, Moonlight = Moonlight });
			foreach (Machine machine in machines)
				state.Machines.Add(new MachineState { Id = machine.Id.ToString(), Fitted = machine.Fitted?.Id, Progress = machine.Progress, Loops = machine.Loops, Recent = recent[(int)machine.Id], Bare = bare[(int)machine.Id] });
			foreach (string part in watched) if (tried.TryGetValue(part, out double had)) state.Parts.Add(new PartState { Id = part, Tried = had });
			return JsonUtility.ToJson(state);
		}

		public override void Load(string json)
		{
			WorksState state = string.IsNullOrEmpty(json) ? new WorksState() : JsonUtility.FromJson<WorksState>(json) ?? new WorksState();
			levels.Clear();
			looked = false;
			recentSeconds = Math.Max(0, state.RecentSeconds);
			tried.Clear();
			foreach (PartState part in state.Parts ?? new()) if (part?.Id != null) tried[part.Id] = Sane(part.Tried);
			moon = Sane(state.Moon);
			CleanRun = Math.Clamp(state.CleanRun, 0, Balance.FitLongRun);
			fought = -1;
			Moonlight = Math.Min(Balance.DialPlayDay, Sane(state.Moonlight));
			foreach (Machine machine in machines)
			{
				MachineState saved = state.Machines?.FirstOrDefault(m => m.Id == machine.Id.ToString()) ?? new MachineState();
				machine.Progress = Sane(saved.Progress);
				machine.Loops = Sane(saved.Loops);
				machine.Fitted = Fittings.For(machine.Id).FirstOrDefault(f => f.Id == saved.Fitted);
				recent[(int)machine.Id] = Sane(saved.Recent);
				bare[(int)machine.Id] = Sane(saved.Bare);
				machine.PerMinute = recent[(int)machine.Id] * 60 / Math.Max(60, recentSeconds);
			}
			ReadLevels(state);
		}

		static double Sane(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, value);

		#endregion Save
	}
}
