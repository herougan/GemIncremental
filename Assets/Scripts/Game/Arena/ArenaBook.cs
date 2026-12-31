using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace GemTD
{
	public enum RivalKind
	{
		/// <summary>Made up by the game.</summary>
		House,
		/// <summary>From a code somebody sent.</summary>
		Friend,
		/// <summary>The rival of the day, the same for everyone.</summary>
		Daily,
		/// <summary>Made from a word somebody typed.</summary>
		Word,
	}

	/// <summary>Somebody to fight, and how that has gone so far.</summary>
	public class ArenaRival
	{
		public RivalKind Kind;
		public ArenaSetup Setup;
		public int Won, Lost, Drawn;
		/// <summary>The best I've done against them: my damage less theirs. NaN if we haven't met.</summary>
		public double Best = double.NaN;

		/// <summary>Only the house moves the rating: a friend's code could be anybody's, as often as they like.</summary>
		public bool Rated => Kind == RivalKind.House;
		public string Name => Setup.Name;
		public int Met => Won + Lost + Drawn;
	}

	/// <summary>How a battle went, kept with what's needed to fight it again.</summary>
	public class ArenaResult
	{
		public RivalKind Kind;
		public string Name = "", Code = "";
		/// <summary>Damage done to their Core and to mine.</summary>
		public double Mine, Theirs;
		/// <summary>How far the two warbands got, for a draw on damage.</summary>
		public double MyGround, TheirGround;
		/// <summary>1 won, 0 drawn, -1 lost.</summary>
		public int Outcome;
		public int Rating, Change;
		public bool GaveUp;
		public DateTime At;
		/// <summary>The league this battle opened, or -1.</summary>
		public int NewLeague = -1;
		/// <summary>One of the day's paid wins.</summary>
		public bool Paid;
		public bool Close => !GaveUp && Math.Abs(Mine - Theirs) < 0.05;
	}

	/// <summary>
	/// Everything the Arena keeps: my setups and rating, who I fight, how it went, and what the main game owes me for it.
	/// It has no idea how a battle works.
	/// </summary>
	public class ArenaBook
	{
		public string Name = "";
		public int Rating = Balance.ArenaStartRating, Peak = Balance.ArenaStartRating;
		public int Won, Lost, Drawn;
		/// <summary>In a row, of rated battles.</summary>
		public int Streak;

		public int League => Balance.LeagueOf(Peak);

		#region What I have

		readonly Dictionary<string, ArenaSetup> setups = new();
		ArenaWave[] band;
		string ground = "forest";

		public string Ground
		{
			get => ground;
			set => ground = ArenaGrounds.Has(value) ? value : ground;
		}

		/// <summary>My setup on the ground I've chosen. All grounds share one warband.</summary>
		public ArenaSetup Mine
		{
			get
			{
				if (!setups.TryGetValue(ground, out ArenaSetup mine)) setups[ground] = mine = Start(ground);
				mine.Name = Name == "" ? "Someone" : Name;
				mine.Rating = Rating;
				mine.Band = band ??= StarterBand();
				return mine;
			}
		}

		/// <summary>From the main game, by way of ArenaPass: what has been found and met there.</summary>
		public ArenaPass Pass = new();

		static readonly string[] starters = { "ruby", "sapphire", "emerald", "topaz", "amethyst" };
		// Enough to fill a warband six times over differently, whoever comes here first thing.
		static readonly string[] metAtOnce = { "slimey", "dire_wolf", "thornling", "gloom_bat", "jungle_spearman", "weird_shaman", "mushroom_hopper", "temple_guardian", "tomato_trooper", "grape_cluster" };

		public bool Knows(GemDef gem) => gem.Tier == 1 || starters.Contains(gem.Id) || Pass.Gems.Contains(gem.Id);
		public bool Knows(string enemy) => EnemyLibrary.TryGet(enemy, out _) && (metAtOnce.Contains(enemy) || Pass.Enemies.Contains(enemy));

		public IEnumerable<GemDef> Gems => GemLibrary.All.Where(Knows);
		public IEnumerable<EnemyDef> Enemies => EnemyLibrary.All.Where(e => Knows(e.Id));
		public IEnumerable<ZoneDef> Grounds => ArenaGrounds.All.Take(Balance.LeagueGrounds[League]);
		public IEnumerable<EnemyAffix> Charms => EnemyAffixes.All.Where(a => a.Rolls).Take(Balance.LeagueCharms[League]);

		static ArenaWave[] StarterBand() => new ArenaWave[]
		{
			new("slimey"), new("jungle_spearman"), new("dire_wolf"), new("thornling"), new("gloom_bat"), new("temple_guardian"),
		};

		/// <summary>A few gems where they do some good, so there's something to improve on instead of an empty field.</summary>
		static ArenaSetup Start(string ground)
		{
			ArenaSetup plan = new() { Ground = ground };
			ArenaRivals.Place(plan, starters.Where(id => GemLibrary.TryGet(id, out _)).Select(GemLibrary.Get).ToList());
			return plan;
		}

		#endregion What I have

		#region Rivals

		public const int Offers = 4;
		static readonly int[] spread = { -110, -30, 40, 130 };

		/// <summary>House rivals on offer, easiest first.</summary>
		public readonly List<ArenaRival> House = new();
		public readonly List<ArenaRival> Friends = new();
		public readonly List<ArenaResult> History = new();
		public const int MostFriends = 50, MostHistory = 20;
		int dealt;

		/// <summary>Four others. Each has a number of its own, so asking again never brings the same ones back.</summary>
		public void Deal()
		{
			House.Clear();
			for (int i = 0; i < Offers; i++) House.Add(NewRival(i));
		}

		ArenaRival NewRival(int place)
		{
			string words = $"house {++dealt}";
			int rating = Math.Clamp(Rating + spread[place] + Seed.Random(words).Next(-15, 16), Balance.ArenaLowestRating, 9999);
			return new ArenaRival { Kind = RivalKind.House, Setup = ArenaRivals.Make(words, rating) };
		}

		ArenaRival daily;
		string dailyFor = "";

		/// <summary>The rival of the day. A new day brings a new one, with nothing done against them yet.</summary>
		public ArenaRival Daily
		{
			get
			{
				string day = Today;
				if (daily == null || dailyFor != day)
				{
					daily = new ArenaRival { Kind = RivalKind.Daily, Setup = ArenaRivals.OfDay(Clock.UtcNow) };
					dailyFor = day;
				}
				return daily;
			}
		}

		// UTC on purpose, unlike the main game's days: it's the same rival for everyone at the same moment.
		static string Today => Clock.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

		/// <summary>Takes a pasted code, or any word, and gives who that is. Null, with the reason in player words, if it's neither.</summary>
		public ArenaRival Invite(string text, out string why)
		{
			why = null;
			text = (text ?? "").Trim();
			if (text == "") { why = "Paste a friend's code here, or type any word."; return null; }
			ArenaRival rival;
			if (ArenaSetup.TryRead(text, out ArenaSetup setup, out why)) rival = new ArenaRival { Kind = RivalKind.Friend, Setup = setup };
			// Anything code-like that can't be read is a broken code, not a word with a rival in it.
			else if (text.IndexOf("GEMDUEL", StringComparison.OrdinalIgnoreCase) >= 0 || text.Length > ArenaSetup.LongestName || ArenaSetup.Clean(text) == "") return null;
			else rival = new ArenaRival { Kind = RivalKind.Word, Setup = ArenaRivals.OfWord(text) };
			why = null;

			// The same person with a new setup, or the same word again, keeps their record.
			ArenaRival known = Friends.Find(f => f.Kind == rival.Kind && string.Equals(f.Name, rival.Name, StringComparison.OrdinalIgnoreCase));
			if (known != null)
			{
				known.Setup = rival.Setup;
				Friends.Remove(known);
				rival = known;
			}
			Friends.Insert(0, rival);
			if (Friends.Count > MostFriends) Friends.RemoveAt(Friends.Count - 1);
			return rival;
		}

		public void Forget(ArenaRival rival) => Friends.Remove(rival);

		/// <summary>Who a past battle was against, for another go. Nothing at stake: they've been beaten, or not, already.</summary>
		public ArenaRival Again(ArenaResult result)
		{
			ArenaRival known = Friends.Find(f => f.Kind == result.Kind && f.Name == result.Name);
			if (known != null) return known;
			return ArenaSetup.TryRead(result.Code, out ArenaSetup setup, out _) ? new ArenaRival { Kind = RivalKind.Word, Setup = setup } : null;
		}

		#endregion Rivals

		#region Results

		/// <summary>The battle that was on when the game was last saved.</summary>
		public ArenaRival Unfinished { get; internal set; }
		int wonToday;
		string dayWon = "";
		/// <summary>Of the day's paid wins.</summary>
		public int PaidLeft => dayWon == Today ? Math.Max(0, Balance.ArenaPaidWins - wonToday) : Balance.ArenaPaidWins;
		/// <summary>All paid wins and leagues there ever were. They only go up, and the main game pays for what's new since it last looked: see ArenaRewards.</summary>
		public int PaidWins { get; private set; }

		internal void Begin(ArenaRival rival) => Unfinished = rival;

		/// <summary>Writes a battle down. Without halves it was given up.</summary>
		internal ArenaResult End(ArenaRival rival, ArenaSetup mine, ArenaHalf mineDone, ArenaHalf theirsDone)
		{
			Unfinished = null;
			ArenaResult result = new()
			{
				Kind = rival.Kind, Name = rival.Name, Code = rival.Setup.Code(), At = Clock.UtcNow, GaveUp = mineDone == null,
				Mine = mineDone?.Damage ?? 0, Theirs = theirsDone?.Damage ?? 0, MyGround = mineDone?.Ground ?? 0, TheirGround = theirsDone?.Ground ?? 0,
			};
			result.Outcome = result.GaveUp ? -1 : result.Close ? Math.Abs(result.MyGround - result.TheirGround) < 0.0005 ? 0 : Math.Sign(result.MyGround - result.TheirGround) : Math.Sign(result.Mine - result.Theirs);

			if (result.Outcome > 0) { rival.Won++; Won++; } else if (result.Outcome < 0) { rival.Lost++; Lost++; } else { rival.Drawn++; Drawn++; }
			if (!result.GaveUp) rival.Best = double.IsNaN(rival.Best) ? result.Mine - result.Theirs : Math.Max(rival.Best, result.Mine - result.Theirs);

			if (rival.Rated)
			{
				int league = League, was = Rating;
				Rating = Math.Clamp(Rating + Balance.RatingChange(Rating, rival.Setup.Rating, (result.Outcome + 1) / 2.0), Balance.ArenaLowestRating, 9999);
				Peak = Math.Max(Peak, Rating);
				result.Change = Rating - was;
				if (League > league) result.NewLeague = League;
				Streak = result.Outcome > 0 ? Math.Max(1, Streak + 1) : 0;
				int place = House.IndexOf(rival);
				if (place >= 0) House[place] = NewRival(place); // Won or lost, they're gone: no farming the one that's easy.
			}
			result.Rating = Rating;

			if (result.Outcome > 0 && rival.Kind is RivalKind.House or RivalKind.Daily && result.Outcome > 0 && PaidLeft > 0)
			{
				wonToday = dayWon == Today ? wonToday + 1 : 1;
				dayWon = Today;
				PaidWins++;
				result.Paid = true;
			}
			History.Insert(0, result);
			if (History.Count > MostHistory) History.RemoveAt(History.Count - 1);
			return result;
		}

		#endregion Results

		#region Save

		static JsonMap Write(ArenaRival rival) => new()
		{
			["kind"] = rival.Kind.ToString(), ["code"] = rival.Setup.Code(), ["won"] = rival.Won, ["lost"] = rival.Lost, ["drawn"] = rival.Drawn,
			["met"] = !double.IsNaN(rival.Best), ["best"] = rival.Best,
		};

		/// <summary>Null if this version can't play it any more: a gem may have gone, or a map been redrawn.</summary>
		static ArenaRival ReadRival(JsonMap map)
		{
			if (!ArenaSetup.TryRead(map.Text("code"), out ArenaSetup setup, out _) || !Enum.TryParse(map.Text("kind"), out RivalKind kind)) return null;
			return new ArenaRival { Kind = kind, Setup = setup, Won = map.Int("won"), Lost = map.Int("lost"), Drawn = map.Int("drawn"), Best = map.Flag("met") ? map.Number("best") : double.NaN };
		}

		public string Write(int speed) => Json.Write(new JsonMap
		{
			["name"] = Name, ["rating"] = Rating, ["peak"] = Peak, ["won"] = Won, ["lost"] = Lost, ["drawn"] = Drawn, ["streak"] = Streak, ["speed"] = speed,
			["ground"] = ground, ["dealt"] = dealt, ["wonToday"] = wonToday, ["dayWon"] = dayWon, ["paidWins"] = PaidWins,
			["band"] = Mine.Band.Select(w => new List<object> { w.Enemy, w.Charm }).ToList(),
			["setups"] = setups.Values.Select(s => new JsonMap { ["ground"] = s.Ground, ["gems"] = s.Gems.Select(g => new List<object> { g.gem, g.plot }).ToList(), ["rocks"] = s.Rocks }).ToList(),
			["house"] = House.Select(Write).ToList(), ["friends"] = Friends.Select(Write).ToList(),
			["daily"] = daily == null ? null : Write(daily), ["dailyFor"] = dailyFor,
			["unfinished"] = Unfinished == null ? null : Write(Unfinished),
			["history"] = History.Select(r => new JsonMap
			{
				["kind"] = r.Kind.ToString(), ["name"] = r.Name, ["code"] = r.Code, ["mine"] = r.Mine, ["theirs"] = r.Theirs, ["outcome"] = r.Outcome,
				["rating"] = r.Rating, ["change"] = r.Change, ["gaveUp"] = r.GaveUp, ["at"] = r.At,
			}).ToList(),
		});

		public static ArenaBook Read(string json, out int speed)
		{
			JsonMap map = Json.ReadMap(json);
			ArenaBook book = new()
			{
				Name = ArenaSetup.Clean(map.Text("name", "")), Rating = map.Int("rating", Balance.ArenaStartRating), Won = map.Int("won"), Lost = map.Int("lost"), Drawn = map.Int("drawn"), Streak = map.Int("streak"),
				dealt = map.Int("dealt"), wonToday = map.Int("wonToday"), dayWon = map.Text("dayWon", ""), PaidWins = map.Int("paidWins"), dailyFor = map.Text("dailyFor", ""),
				Pass = ArenaPass.Read(),
			};
			book.Peak = Math.Max(book.Rating, map.Int("peak"));
			book.Ground = map.Text("ground", "forest");
			speed = map.Int("speed", 1);

			foreach (JsonMap setup in map.List("setups").OfType<JsonMap>())
			{
				string on = setup.Text("ground", "");
				if (!ArenaGrounds.Has(on)) continue;
				book.setups[on] = new ArenaSetup
				{
					Ground = on, Rocks = setup.List("rocks").OfType<double>().Select(d => (int)d).ToList(),
					Gems = Pairs(setup.List("gems")).Where(p => p.b is double && GemLibrary.TryGet(p.a, out _)).Select(p => (p.a, (int)(double)p.b)).GroupBy(g => g.a).Select(g => g.First()).Take(Balance.ArenaGems).ToList(),
				};
			}
			ArenaWave[] band = Pairs(map.List("band")).Select(p => EnemyLibrary.TryGet(p.a, out _) ? new ArenaWave(p.a, p.b as string) : new ArenaWave()).ToArray();
			if (band.Length == Balance.ArenaWaves) book.band = band;
			foreach (ArenaWave wave in band) if (!wave.CharmFits) wave.Charm = "";

			book.House.AddRange(map.List("house").OfType<JsonMap>().Select(ReadRival).Where(r => r != null));
			if (book.House.Count != Offers) book.Deal();
			book.Friends.AddRange(map.List("friends").OfType<JsonMap>().Select(ReadRival).Where(r => r != null));
			if (map.TryGetValue("daily", out object day) && day is JsonMap saved) book.daily = ReadRival(saved);
			if (map.TryGetValue("unfinished", out object fight) && fight is JsonMap going && ReadRival(going) is ArenaRival rival)
			{
				// The same one as on the list, so that the record goes where it belongs.
				string code = rival.Setup.Code();
				book.Unfinished = book.House.Concat(book.Friends).Append(book.daily).FirstOrDefault(r => r != null && r.Kind == rival.Kind && r.Setup.Code() == code) ?? rival;
			}
			foreach (JsonMap r in map.List("history").OfType<JsonMap>())
			{
				Enum.TryParse(r.Text("kind"), out RivalKind kind);
				book.History.Add(new ArenaResult
				{
					Kind = kind, Name = r.Text("name", ""), Code = r.Text("code", ""), Mine = r.Number("mine"), Theirs = r.Number("theirs"), Outcome = r.Int("outcome"),
					Rating = r.Int("rating"), Change = r.Int("change"), GaveUp = r.Flag("gaveUp"), At = r.Time("at"),
				});
			}
			return book;
		}

		static IEnumerable<(string a, object b)> Pairs(List<object> list) => list.OfType<List<object>>().Where(p => p.Count == 2 && p[0] is string).Select(p => ((string)p[0], p[1]));

		#endregion Save
	}
}
