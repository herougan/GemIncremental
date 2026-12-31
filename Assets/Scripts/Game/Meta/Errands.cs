using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	public static partial class Balance
	{
		/// <summary>The furthest round from which so many errands can be out at once: one, two, three, four.</summary>
		public static int[] ErrandRounds = { 300, 900, 2300, 3700 };
		public const int ErrandOffers = 3, ErrandParty = 3;
		/// <summary>What each gem adds to what an errand pays: a share per tier, and so many times over if its element is the one asked for.</summary>
		public static double ErrandPerTier = 0.1, ErrandRight = 2;
		/// <summary>After so many errands run, then twice as many more, then three times, all of them pay a little more, for good.</summary>
		public static int ErrandStep = 10;
		public static double ErrandSkill = 0.04;
	}

	/// <summary>A kind of errand: how long it takes, in real hours, and what it pays per share.</summary>
	public class ErrandDef
	{
		public string Id, Title, Text, Icon;
		public double Hours;
		public int FromRound = Balance.ErrandRounds[0];
		/// <summary>What so many shares are worth now.</summary>
		public Func<double, Reward> Pay;
		/// <summary>One that's asked for only so often: days from being sent out to coming up again. It waits to be taken; the others change every day.</summary>
		public int EveryDays;
		/// <summary>It brings a gem, so more shares make for a better level and not for more of them.</summary>
		public bool BringsGem;
	}

	public class Errand
	{
		public ErrandDef Def;
		public ElementType Wants;
		public int Serial;
		/// <summary>Uids of who went. A gem that's placed, fused or scrapped meanwhile has come home early.</summary>
		public List<string> Party = new();
		public DateTime StartedUtc, BackUtc;
	}

	/// <summary>
	/// Something for the gems in storage to do: they go off for hours of real time and bring something back. The only
	/// system whose clock the player picks: a short errand for whoever looks in often, a long one for overnight.
	/// Nothing is ever lost, and a gem that's out can still be taken back and used at once.
	/// </summary>
	public class Errands : IErrands, ISaveable
	{
		public static readonly IReadOnlyList<ErrandDef> All = new List<ErrandDef>
		{
			new() { Id = "berries", Title = "Berry Picking", Text = "Just past the gate. Back before the kettle boils.", Icon = "bounty", Hours = 1, Pay = s => Rewards.DustRounds(0.6 * s) },
			new() { Id = "quarry", Title = "The Old Quarry", Text = "There's good dust down there, if you sweep.", Icon = "rock", Hours = 4, Pay = s => Rewards.DustRounds(1.6 * s) },
			new() { Id = "luggage", Title = "Lost Luggage", Text = "A traveller's trunk, somewhere along the road. Finder's fee.", Icon = "gold", Hours = 8, Pay = s => Rewards.GoldMinutes(12 * s) },
			new() { Id = "parts", Title = "Loose Screws", Text = "The machines have been dropping things all over the hills.", Icon = "forge_works", Hours = 8, FromRound = 600, Pay = s => Machines(s) },
			new() { Id = "stray", Title = "A Gem Alone", Text = "Someone saw a light in the woods. Bring it home.", Icon = "gem", Hours = 20, EveryDays = 4, BringsGem = true, Pay = _ => Rewards.FittingGem() },
			new() { Id = "summit", Title = "To the Summit", Text = "Three days up and down. The view is said to be worth it.", Icon = "prism", Hours = 72, EveryDays = 14, FromRound = 1800, Pay = s => Rewards.Prisms((int)Math.Max(1, Math.Round(s * 0.3))) },
			new() { Id = "far_shore", Title = "The Far Shore", Text = "Nobody has drawn a map of it yet. Pack for five days.", Icon = "travel", Hours = 120, EveryDays = 14, FromRound = 3600, BringsGem = true, Pay = _ => Rewards.FittingGem(1) },
		};

		readonly GameCalendar calendar;
		readonly Tally tally;
		readonly List<Errand> offers = new(), away = new();
		/// <summary>The day each rare kind may be asked for again.</summary>
		readonly Dictionary<string, int> again = new();
		int serial, done, seen;

		public event Action Changed;
		public event Action<Errand> CameBack;

		public Errands(GameCalendar calendar, Tally tally)
		{
			this.calendar = calendar;
			this.tally = tally;
			calendar.DayStarted += _ => { offers.RemoveAll(o => o.Def.EveryDays == 0); Fill(); Changed?.Invoke(); };
			// Whoever left in a future that never was has only just left.
			calendar.Rewound += now =>
			{
				foreach (string id in again.Keys.ToList()) again[id] = Math.Min(again[id], GameCalendar.DayOf(now) + All.First(d => d.Id == id).EveryDays);
				foreach (Errand errand in away)
				{
					if (errand.StartedUtc <= now) continue;
					errand.BackUtc = now + (errand.BackUtc - errand.StartedUtc);
					errand.StartedUtc = now;
				}
				Changed?.Invoke();
			};
		}

		public bool IsOpen => Rewards.BestRound >= Balance.ErrandRounds[0];
		public int Slots => Balance.ErrandRounds.Count(r => Rewards.BestRound >= r);
		public int Done => done;
		public double Skill => 1 + Balance.ErrandSkill * Math.Floor((Math.Sqrt(1 + 8.0 * done / Balance.ErrandStep) - 1) / 2);
		public IReadOnlyList<Errand> Offers { get { calendar.Observe(); Fill(); return offers; } }
		public IReadOnlyList<Errand> Away => away;

		public IReadOnlyList<GemInstance> PartyOf(Errand errand) => Game.Inventory == null ? new List<GemInstance>() : Game.Inventory.All.Where(g => !g.OnBoard && errand.Party.Contains(g.Uid)).ToList();
		public bool IsAway(GemInstance gem) => gem != null && !gem.OnBoard && away.Any(e => e.Party.Contains(gem.Uid));
		public bool IsBack(Errand errand) => away.Contains(errand) && calendar.Now >= errand.BackUtc;
		public TimeSpan TimeLeft(Errand errand) => errand.BackUtc > calendar.Now ? errand.BackUtc - calendar.Now : TimeSpan.Zero;

		static bool Suits(Errand errand, GemDef def) => def.Element == errand.Wants || def.Secondary == errand.Wants;
		/// <summary>What one gem adds to the errand's pay.</summary>
		public double Share(Errand errand, GemInstance gem) => gem.Def.Tier * Balance.ErrandPerTier * (Suits(errand, gem.Def) ? Balance.ErrandRight : 1);
		public Reward Pay(Errand errand, IEnumerable<GemInstance> party)
		{
			double shares = party.Sum(g => Share(errand, g)) * Skill;
			Reward reward = errand.Def.Pay(shares);
			if (errand.Def.BringsGem) reward.Text += $", level {Rewards.GiftLevel(LevelShare(shares))}";
			return reward;
		}
		/// <summary>The level of a gem it brings, as a share of the player's best.</summary>
		static double LevelShare(double shares) => Math.Min(Balance.BigGiftLevelShare, 0.4 + 0.1 * shares);

		/// <summary>Everyone who could go: in storage, and not out already.</summary>
		public IEnumerable<GemInstance> Free => Game.Inventory == null ? Enumerable.Empty<GemInstance>() : Game.Inventory.Stored.Where(g => !IsAway(g));
		public List<GemInstance> Best(Errand errand) => Free.OrderByDescending(g => Share(errand, g)).ThenByDescending(g => g.Level).Take(Balance.ErrandParty).ToList();

		public bool Send(Errand errand, IReadOnlyList<GemInstance> party)
		{
			if (!offers.Contains(errand) || away.Count >= Slots || party.Count == 0 || party.Count > Balance.ErrandParty) return false;
			List<GemInstance> free = Free.ToList();
			if (party.Distinct().Count() != party.Count || party.Any(g => !free.Contains(g))) return false;
			offers.Remove(errand);
			if (errand.Def.EveryDays > 0) again[errand.Def.Id] = calendar.Day + errand.Def.EveryDays;
			errand.Party = party.Select(g => g.Uid).ToList();
			errand.StartedUtc = calendar.Now;
			errand.BackUtc = errand.StartedUtc.AddHours(errand.Def.Hours);
			away.Add(errand);
			Fill();
			Changed?.Invoke();
			return true;
		}

		/// <summary>Home early, with nothing.</summary>
		public bool Recall(Errand errand)
		{
			if (!away.Remove(errand)) return false;
			again.Remove(errand.Def.Id); // Nothing came of it, so a rare one may be asked for again.
			Changed?.Invoke();
			return true;
		}

		/// <summary>What they brought. Null if they aren't back, or if nobody was left to go.</summary>
		public Reward Collect(Errand errand)
		{
			if (!IsBack(errand)) return null;
			IReadOnlyList<GemInstance> party = PartyOf(errand);
			away.Remove(errand);
			Reward reward = null;
			if (party.Count > 0)
			{
				reward = Pay(errand, party);
				double shares = party.Sum(g => Share(errand, g)) * Skill;
				done++;
				tally.Add("errands");
				GemInstance brought = Rewards.Pay(reward, GrantReason.Other, $"errand {errand.Serial}", LevelShare(shares));
				if (brought != null) reward.Text = $"{brought.Def.Name}, level {brought.Level}";
			}
			Changed?.Invoke();
			return reward;
		}

		/// <summary>Tells once of each party that's back.</summary>
		public void Tick()
		{
			if (away.Count == 0) { seen = 0; return; }
			int back = away.Count(IsBack);
			if (back > seen) { Errand last = away.Where(IsBack).OrderBy(e => e.BackUtc).Last(); seen = back; CameBack?.Invoke(last); Changed?.Invoke(); }
			seen = back;
		}

		/// <summary>Three to choose from, no two alike and one rare one at most, for elements the player has.</summary>
		void Fill()
		{
			if (!IsOpen || Game.Inventory == null) return;
			while (offers.Count < Balance.ErrandOffers)
			{
				Random random = Seed.Random($"errand {serial} {calendar.Day}");
				List<ErrandDef> kinds = All.Where(d => Rewards.BestRound >= d.FromRound && calendar.Day >= again.GetValueOrDefault(d.Id, int.MinValue) && offers.All(o => o.Def != d && (o.Def.EveryDays == 0 || d.EveryDays == 0))).ToList();
				if (kinds.Count == 0) return;
				if (kinds.Where(d => away.All(e => e.Def != d)).ToList() is { Count: > 0 } others) kinds = others;
				List<ElementType> elements = Game.Inventory.All.Select(g => g.Def.Element).Where(e => e != ElementType.None).Distinct().OrderBy(e => e).ToList();
				offers.Add(new Errand { Def = random.Pick(kinds), Wants = random.Pick(elements), Serial = serial++ });
			}
		}

		/// <summary>A few loops' worth of whatever machine is furthest behind: the one that has gone round least of those that make something.</summary>
		static Reward Machines(double shares)
		{
			Machine machine = Game.Works?.Machines.Where(m => m.IsOpen && m.Product != null).OrderBy(m => m.Loops).FirstOrDefault();
			if (machine == null) return Rewards.DustRounds(2 * shares);
			double pace = machine.PerMinute * 10 / Math.Max(1, machine.Size()); // Ten minutes of play.
			return Rewards.Money(machine.Product.Value, machine.Yield() * (ddouble)(Math.Max(0.25, pace) * shares));
		}

		#region Save

		public string SaveKey => "errands";

		static JsonMap Save(Errand errand) => new()
		{
			["id"] = errand.Def.Id, ["wants"] = errand.Wants.ToString(), ["serial"] = errand.Serial, ["party"] = errand.Party.Cast<object>().ToList(), ["from"] = errand.StartedUtc, ["back"] = errand.BackUtc,
		};

		static Errand Load(JsonMap map)
		{
			ErrandDef def = All.FirstOrDefault(d => d.Id == map.Text("id"));
			if (def == null || !Enum.TryParse(map.Text("wants"), out ElementType wants)) return null;
			return new Errand { Def = def, Wants = wants, Serial = map.Int("serial"), Party = map.List("party").OfType<string>().ToList(), StartedUtc = map.Time("from"), BackUtc = map.Time("back") };
		}

		public string Save() => Json.Write(new JsonMap { ["serial"] = serial, ["done"] = done, ["again"] = again, ["offers"] = offers.Select(Save).Cast<object>().ToList(), ["away"] = away.Select(Save).Cast<object>().ToList() });

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			serial = map.Int("serial");
			done = map.Int("done");
			seen = 0;
			again.Clear();
			JsonMap days = map.Map("again");
			foreach (ErrandDef def in All) if (days.ContainsKey(def.Id)) again[def.Id] = days.Int(def.Id);
			offers.Clear();
			away.Clear();
			offers.AddRange(map.List("offers").OfType<JsonMap>().Select(Load).Where(e => e != null));
			away.AddRange(map.List("away").OfType<JsonMap>().Select(Load).Where(e => e != null));
			Changed?.Invoke();
		}

		#endregion Save
	}
}
