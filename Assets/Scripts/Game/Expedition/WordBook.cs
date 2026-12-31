using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	public enum WordGrade { None, Bronze, Silver, Gold }

	/// <summary>What the player has made of one word.</summary>
	[Serializable]
	public class WordRecord
	{
		public string Word;
		public int Tries, Wins, BestRooms, BestScore;
		/// <summary>The hottest win, -1 without one.</summary>
		public int BestHeat = -1;
	}

	/// <summary>
	/// Runs grown from a word, and the words earned that way. A word is a whole run: its route, its fights, its
	/// shops and what its rooms hold are the same for everyone who types it, every time, so a word can be learned,
	/// passed on and raced. Winning it earns it, and an earned word can be worn for a small lasting bonus.
	///
	/// What a word gives can be read off the word: its first letter says which gems, its length says what they get,
	/// and the hottest win says how much. Any number can be earned but only a few worn, so the collection never
	/// outgrows the heat.
	/// </summary>
	public class WordBook : ISaveable
	{
		public const int Shortest = 3, Longest = 14;

		#region A word

		/// <summary>Capitals only, without spaces and signs, so two people who tell each other a word get the same run.</summary>
		public static string Clean(string typed)
		{
			string letters = new((typed ?? "").Normalize(System.Text.NormalizationForm.FormC).ToUpperInvariant().Where(char.IsLetter).ToArray());
			return letters.Length > Longest ? letters.Substring(0, Longest) : letters;
		}

		public static bool IsWord(string clean) => clean.Length >= Shortest;

		/// <summary>FNV-1a. string.GetHashCode differs from one start to the next, and between devices.</summary>
		public static int SeedOf(string clean)
		{
			uint hash = 2166136261;
			foreach (char c in clean) hash = unchecked((hash ^ c) * 16777619);
			return unchecked((int)hash);
		}

		static readonly ElementType[] elements = { ElementType.Fire, ElementType.Ice, ElementType.Nature, ElementType.Electric, ElementType.Dark };
		public const string ElementRule = "The first letter says which gems: A to E Fire, F to J Ice, K to O Nature, P to T Electric, U to Z Dark.";
		public const string StatRule = "The length says what they get: 3 or 4 letters crits, 5 attack, 6 speed, 7 or more reach.";

		public static ElementType ElementOf(string clean) => clean.Length == 0 ? ElementType.None : clean[0] is >= 'A' and <= 'Z' ? elements[Math.Min(4, (clean[0] - 'A') / 5)] : elements[clean[0] % 5];
		public static StatType StatOf(string clean) => clean.Length <= 4 ? StatType.CritChance : clean.Length == 5 ? StatType.Attack : clean.Length == 6 ? StatType.AttackSpeed : StatType.Range;

		public static WordGrade GradeAt(int heat) => heat < 0 ? WordGrade.None : heat >= Balance.WordGoldHeat ? WordGrade.Gold : heat >= Balance.WordSilverHeat ? WordGrade.Silver : WordGrade.Bronze;

		public static double ValueOf(StatType stat, WordGrade grade) => grade == WordGrade.None ? 0 : Balance.WordGift[stat == StatType.Attack ? 0 : 1][(int)grade - 1];

		/// <summary>In player words, such as "Fire gems have 5% more attack".</summary>
		public static string Gift(string clean, WordGrade grade)
		{
			StatType stat = StatOf(clean);
			string much = $"{ValueOf(stat, grade) * 100:0}%";
			return $"{ElementOf(clean)} gems " + stat switch { StatType.CritChance => $"have {much} more chance to crit", StatType.Attack => $"have {much} more attack", StatType.AttackSpeed => $"attack {much} faster", _ => $"reach {much} further" };
		}

		public static RelicEffect EffectOf(string clean, WordGrade grade)
		{
			ElementType element = ElementOf(clean);
			return new RelicEffect { Stat = StatOf(clean), Value = ValueOf(StatOf(clean), grade), Per = gem => Share.IsOf(gem.Def, element) ? 1 : 0 };
		}

		#endregion A word

		#region Words to find

		/// <summary>For whoever has none in mind. Every one is as good as any other word.</summary>
		static readonly string[] ideas = ("ACORN AMBER ANCHOR ANTLER APPLE ARROW ATTIC AUTUMN BADGER BAMBOO BASKET BEACON BEETLE BISCUIT BLANKET BLOSSOM BONFIRE BOTTLE BRAMBLE BREAD BRIDGE BUBBLE BUTTON CACTUS CANDLE CANYON CARAMEL CASTLE CHERRY CHIMNEY CINDER "
			+ "CLOCK CLOVER COBWEB COMET COPPER CORAL CRYSTAL DAISY DESERT DONKEY DRAGON DREAM DUSK EAGLE ECHO EMBER ENGINE FALCON FEATHER FERN FIDDLE FINCH FLINT FOREST FOSSIL FOUNTAIN FOX FROST GARDEN GARLIC GHOST GINGER GLACIER GOBLIN GRAVEL "
			+ "HAMMER HARBOUR HARVEST HAZEL HEDGEHOG HERON HONEY HORIZON HORNET ICICLE INKWELL ISLAND IVORY IVY JACKDAW JASMINE JELLY JIGSAW JUNIPER KETTLE KINGDOM KITE KNIGHT LADDER LANTERN LAUREL LEMON LIGHTHOUSE LILAC LIZARD LOBSTER MAGNET MAPLE MARBLE "
			+ "MEADOW METEOR MIDNIGHT MIRROR MITTEN MOON MOSS MOTH MOUNTAIN MUSTARD NEEDLE NETTLE NIGHT NUTMEG OAK OCEAN OLIVE ONION ORCHARD OTTER OWL OYSTER PANCAKE PAPER PARROT PEBBLE PEPPER PICKLE PIGEON PILGRIM PILLOW PIRATE PLUM POCKET POTATO "
			+ "PUDDLE PUMPKIN PUZZLE QUARRY QUARTZ QUILT RABBIT RAIN RAVEN RIBBON RIDDLE RIVER ROCKET ROSE SADDLE SAFFRON SAILOR SALT SATURN SHADOW SHELL SILVER SNAIL SNOW SPARROW SPICE SPIDER SPINDLE SPOON STAR STORM SUGAR SUMMER SWAN "
			+ "TEACUP TEMPLE THISTLE THUNDER TIDE TIGER TIMBER TOAD TORCH TOWER TREASURE TROUT TULIP TURNIP TURTLE TWILIGHT UMBRELLA UNICORN VALLEY VELVET VIOLET VIOLIN VOLCANO WAFFLE WALNUT WALRUS WEASEL WHALE WHISKER WHISPER WILLOW WINDOW WINTER WIZARD WOLF YARROW ZEBRA ZEPHYR").Split(' ');

		public static IReadOnlyList<string> Ideas => ideas;

		/// <summary>The same for everybody on the same date, wherever they are. A year and more goes by before one comes back.</summary>
		public static string Daily(DateTime day)
		{
			int number = (int)(day.Date - new DateTime(2026, 1, 1)).TotalDays;
			// A step that shares no factor with the length walks through all of them before repeating.
			int step = 97;
			while (Gcd(step, ideas.Length) != 1) step++;
			return ideas[(int)(((long)number * step % ideas.Length + ideas.Length) % ideas.Length)];
		}

		static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

		/// <summary>One the player hasn't earned yet, while there are any.</summary>
		public string Idea(System.Random random)
		{
			List<string> fresh = ideas.Where(w => GradeOf(w) == WordGrade.None).ToList();
			return fresh.Count == 0 ? ideas[random.Next(ideas.Length)] : fresh[random.Next(fresh.Count)];
		}

		#endregion Words to find

		#region The player's

		[Serializable]
		class Saved
		{
			public List<WordRecord> Words = new();
			public List<string> Worn = new();
			/// <summary>Days since 2000 of the last daily word that paid out, and how many in a row have.</summary>
			public int LastDaily, Streak;
		}

		Saved saved = new();
		/// <summary>More places from the Hall.</summary>
		public Func<int> Extra = () => 0;
		public event Action Changed;

		public IReadOnlyList<WordRecord> All => saved.Words;
		public WordRecord Find(string word) => saved.Words.Find(w => w.Word == word);
		public WordGrade GradeOf(string word) => GradeAt(Find(word)?.BestHeat ?? -1);
		public IEnumerable<WordRecord> Earned => saved.Words.Where(w => w.BestHeat >= 0);
		public int EarnedCount => saved.Words.Count(w => w.BestHeat >= 0);
		/// <summary>One more place for every few earned, up to a point.</summary>
		public int Places => Math.Min(Balance.WordPlacesMost, Balance.WordPlaces + EarnedCount / Balance.WordsPerPlace + Extra());
		public IReadOnlyList<string> Worn => saved.Worn;
		public bool IsWorn(string word) => saved.Worn.Contains(word);

		/// <summary>Null if it can be worn, else why not.</summary>
		public string WhyNotWear(string word) =>
			GradeOf(word) == WordGrade.None ? $"Win {word} first" : IsWorn(word) ? "You're wearing it" : saved.Worn.Count >= Places ? $"You can wear {Places}. Take one off first" : null;

		public bool Wear(string word)
		{
			if (WhyNotWear(word) != null) return false;
			saved.Worn.Add(word);
			Changed?.Invoke();
			return true;
		}

		public bool TakeOff(string word)
		{
			if (!saved.Worn.Remove(word)) return false;
			Changed?.Invoke();
			return true;
		}

		public IEnumerable<RelicEffect> Effects => saved.Worn.Take(Places).Select(w => EffectOf(w, GradeOf(w)));

		/// <summary>A run on this word has ended for the first time. True if that earned it, or a better grade of it.</summary>
		internal bool Record(string word, bool won, int heat, int rooms, int score)
		{
			WordRecord record = Find(word);
			if (record == null) saved.Words.Add(record = new WordRecord { Word = word });
			WordGrade was = GradeAt(record.BestHeat);
			record.Tries++;
			if (won) { record.Wins++; record.BestHeat = Math.Max(record.BestHeat, heat); }
			Better(record, rooms, score);
			if (record.Wins == 1 && won && saved.Worn.Count < Places && !IsWorn(word)) saved.Worn.Add(word);
			Trim();
			Changed?.Invoke();
			return GradeAt(record.BestHeat) != was;
		}

		/// <summary>The same run went on after its win and got further.</summary>
		internal void Further(string word, int rooms, int score)
		{
			if (Find(word) is WordRecord record) Better(record, rooms, score);
			Changed?.Invoke();
		}

		static void Better(WordRecord record, int rooms, int score)
		{
			record.BestRooms = Math.Max(record.BestRooms, rooms);
			record.BestScore = Math.Max(record.BestScore, score);
		}

		/// <summary>Words tried and never won don't pile up in the save for ever. Those earned are never dropped.</summary>
		void Trim()
		{
			while (saved.Words.Count(w => w.BestHeat < 0) > Balance.WordsRemembered) saved.Words.Remove(saved.Words.First(w => w.BestHeat < 0));
		}

		#region The word of the day

		static int DayOf(DateTime now) => (int)(now.Date - new DateTime(2000, 1, 1)).TotalDays;
		public bool DailyDone(DateTime now) => saved.LastDaily == DayOf(now);
		/// <summary>Days in a row, 0 once one was missed.</summary>
		public int Streak(DateTime now) => saved.LastDaily >= DayOf(now) - 1 ? saved.Streak : 0;

		/// <summary>Echoes for playing the word of the day, once a day: more for each day in a row, up to a week.</summary>
		internal int PayDaily(DateTime now)
		{
			if (DailyDone(now)) return 0;
			saved.Streak = Streak(now) + 1;
			saved.LastDaily = DayOf(now);
			Changed?.Invoke();
			return DailyPay(saved.Streak);
		}

		public static int DailyPay(int streak) => Balance.DailyEchoes + Balance.DailyEchoesPerDay * Math.Min(6, Math.Max(0, streak - 1));

		#endregion The word of the day

		public string SaveKey => "expedition_words";
		public string Save() => JsonUtility.ToJson(saved);
		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			saved.Words ??= new List<WordRecord>();
			saved.Worn ??= new List<string>();
			saved.Words.RemoveAll(w => w == null || !IsWord(w.Word ?? ""));
			saved.Worn.RemoveAll(w => GradeOf(w) == WordGrade.None);
			Changed?.Invoke();
		}

		#endregion The player's
	}
}
