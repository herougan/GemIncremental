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
	public enum MachineId { Crushinator, Press, Wheel, Bench, Dial, Orrery }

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
					Size = () => Math.Max(1, size()), Yield = () => product == null ? 0 : Balance.YieldScale(BestRound) * (ddouble)((1 + more()) * (1 + Value("star_all"))),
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
		};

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
			"crush" => MachineId.Crushinator, "press" => MachineId.Press, "wheel" => MachineId.Wheel, "bench" => MachineId.Bench, "dial" => MachineId.Dial, _ => MachineId.Orrery,
		};

		#endregion Upgrades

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
					foreach (MachineId other in new[] { MachineId.Crushinator, MachineId.Wheel, MachineId.Bench }) if (this[other].IsOpen) GoRound(this[other], loops);
					break;
			}
			if (machine.Id != MachineId.Orrery) Feed(MachineId.Orrery, loops);
		}

		// What came in since the last look, so the pace can be measured. By machine.
		readonly double[] recent = new double[6];
		double recentSeconds;

		void Count(MachineId id, double amount)
		{
			recent[(int)id] += amount;
			Feed(id, amount);
		}

		double walkedBefore = MonsterController.TilesWalked;

		void Tick(float dt)
		{
			if (Game.Run == null || Game.Run.Sweeping) return;
			double walked = MonsterController.TilesWalked - walkedBefore;
			walkedBefore += walked;
			if (!looked) Look();
			if (walked > 0) Count(MachineId.Wheel, walked);

			if (Game.Run.Phase == RunPhase.Idle) return;
			double keep = Math.Exp(-dt / Balance.WorksRateWindow);
			recentSeconds = recentSeconds * keep + dt;
			foreach (Machine machine in machines)
			{
				recent[(int)machine.Id] *= keep;
				machine.PerMinute = recent[(int)machine.Id] * 60 / Math.Max(60, recentSeconds);
			}
		}

		void OnKill(EnemyDef enemy, Vector3 at)
		{
			double big = enemy.Role == EnemyRole.Boss ? Balance.BossCrush : enemy.Role == EnemyRole.Elite ? Balance.EliteCrush : 0;
			Count(MachineId.Crushinator, big > 0 ? big * (1 + Value("crush_big")) : 1);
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

		void Seen(string key, int level, int before)
		{
			int known = levels.TryGetValue(key, out int last) ? last : before;
			levels[key] = level;
			// Not remembered for being away: nobody buys anything then.
			Feed(MachineId.Bench, Math.Max(0, level - known));
		}

		void OnLevelled(GemInstance gem) => Seen(gem.Uid, gem.Level, gem.Level - 1);
		void OnGained(GemInstance gem, GrantReason reason) => levels[gem.Uid] = gem.Level;
		void OnBought(IForge forge, ForgeNode node) => Seen(Key(forge, node), node.Level, node.Level - 1);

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
			Feed(MachineId.Dial, minutes + lit * Balance.DialPlaying);
		}

		void Refill(double minutes) => Moonlight = Math.Min(Balance.DialPlayDay, Moonlight + Math.Max(0, minutes) * Balance.DialPlayDay / (24 * 60));

		/// <summary>Time away: the machines go on at the pace they had, for as much of it as the farm is paid for. The Dial needs no one, so it counts every minute.</summary>
		public void Away(double paidMinutes, double allMinutes)
		{
			foreach (MachineId id in new[] { MachineId.Crushinator, MachineId.Wheel }) Feed(id, this[id].PerMinute * paidMinutes);
			Refill(allMinutes);
			Feed(MachineId.Dial, allMinutes);
		}

		public override void Listen(bool on)
		{
			TickManager.OnTick -= Tick;
			GameEvents.EnemyKilled -= OnKill;
			GameEvents.GemLevelled -= OnLevelled;
			GameEvents.GemGained -= OnGained;
			GameEvents.ForgeBought -= OnBought;
			if (!on) return;
			walkedBefore = MonsterController.TilesWalked;
			looked = false; // Other forges may still be on their way in: the first step looks.
			TickManager.OnTick += Tick;
			GameEvents.EnemyKilled += OnKill;
			GameEvents.GemLevelled += OnLevelled;
			GameEvents.GemGained += OnGained;
			GameEvents.ForgeBought += OnBought;
		}

		#endregion Counting

		#region Save

		[Serializable]
		class MachineState { public string Id; public double Progress, Loops, Recent; }
		[Serializable]
		class WorksState : ForgeState { public List<MachineState> Machines = new(); public double RecentSeconds, Moon, Moonlight = Balance.DialPlayDay; }

		public override string Save()
		{
			WorksState state = WriteLevels(new WorksState { RecentSeconds = recentSeconds, Moon = moon, Moonlight = Moonlight });
			foreach (Machine machine in machines)
				state.Machines.Add(new MachineState { Id = machine.Id.ToString(), Progress = machine.Progress, Loops = machine.Loops, Recent = recent[(int)machine.Id] });
			return JsonUtility.ToJson(state);
		}

		public override void Load(string json)
		{
			WorksState state = string.IsNullOrEmpty(json) ? new WorksState() : JsonUtility.FromJson<WorksState>(json) ?? new WorksState();
			levels.Clear();
			looked = false;
			recentSeconds = Math.Max(0, state.RecentSeconds);
			moon = Sane(state.Moon);
			Moonlight = Math.Min(Balance.DialPlayDay, Sane(state.Moonlight));
			foreach (Machine machine in machines)
			{
				MachineState saved = state.Machines?.FirstOrDefault(m => m.Id == machine.Id.ToString()) ?? new MachineState();
				machine.Progress = Sane(saved.Progress);
				machine.Loops = Sane(saved.Loops);
				recent[(int)machine.Id] = Sane(saved.Recent);
				machine.PerMinute = recent[(int)machine.Id] * 60 / Math.Max(60, recentSeconds);
			}
			ReadLevels(state);
		}

		static double Sane(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, value);

		#endregion Save
	}
}
