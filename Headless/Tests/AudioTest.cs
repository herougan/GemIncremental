using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GemTD;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using Random = System.Random;

/// <summary>AudioDirector and GameSounds against the real sound files on disk: coverage, crossfades, ducking, crowding and event mapping.</summary>
static class AudioTest
{
	static int bad;
	static void T(string name, bool ok, string note = "") { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(note == "" ? "" : $"  ({note})")}"); if (!ok) bad++; }

	const string Root = "../Assets/Resources/";
	static double clock;
	static readonly Dictionary<string, AudioClip> clips = new();
	static readonly List<(double At, string Name, float Volume, float Pan)> heard = new();
	static readonly List<string> missing = new();

	static AudioClip Load(string path)
	{
		if (clips.TryGetValue(path, out AudioClip known)) return known;
		string file = File.Exists(Root + path + ".wav") ? Root + path + ".wav" : Root + path + ".ogg";
		if (!File.Exists(file)) { missing.Add(path); return clips[path] = null; }
		AudioClip clip = new AudioClip { name = path.Substring(path.LastIndexOf('/') + 1) };
		// 16-bit mono at 44.1 kHz for effects; for music any length will do.
		AudioSource.Lengths[clip] = file.EndsWith(".wav") ? (new FileInfo(file).Length - 44) / 88200f : path.Contains("zone_unlock") || path.Contains("victory") || path.Contains("defeat") ? 9 : 110;
		return clips[path] = clip;
	}

	static AudioDirector Fresh()
	{
		if (AudioDirector.Instance != null) World.Kill(AudioDirector.Instance.gameObject);
		GemTD.Game.Reset();
		heard.Clear();
		AudioDirector audio = AudioDirector.Boot();
		Run(1.5);
		return audio;
	}

	static void Run(double seconds) { for (double t = 0; t < seconds; t += 1 / 60.0) { clock += 1 / 60.0; World.Frame(); } }

	/// <summary>What played while `act` and the next while ran, without the take numbers.</summary>
	static List<string> After(System.Action act, double seconds = 0.1)
	{
		int from = heard.Count;
		act();
		Run(seconds);
		return heard.Skip(from).Select(h => Regex.Replace(h.Name, @"_\d$", "")).ToList();
	}

	static List<AudioSource> MusicOn() => AudioSource.All.Where(s => !s.dead && s.isPlaying && s.loop).ToList();
	static string List(IEnumerable<string> names) => string.Join(", ", names);

	static int Main()
	{
		AudioDirector.Now = () => clock;
		AudioSource.Now = () => clock;
		AudioDirector.LoadClip = Load;
		AudioSource.Started = s => heard.Add((clock, s.clip.name, s.volume, s.panStereo));
		foreach (string line in new[] { "ruby Fire 1", "opal Light 4", "star Light 7" })
		{
			string[] p = line.Split(' ');
			AddGem(new GemDef { Id = "test_" + p[0], Element = Enum.Parse<ElementType>(p[1]), Tier = int.Parse(p[2]) });
		}

		Files();
		MusicPlays();
		Settings();
		Focus();
		Crowds();
		Events();
		Board();
		return bad;
	}

	static void AddGem(GemDef def)
	{
		_ = GemLibrary.All;
		((Dictionary<string, GemDef>)typeof(GemLibrary).GetField("byId", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null))[def.Id] = def;
	}

	#region Files

	static void Files()
	{
		HashSet<string> files = Directory.GetFiles(Root + "Audio/Sfx", "*.wav").Select(Path.GetFileNameWithoutExtension).ToHashSet();
		List<string> absent = new();
		HashSet<string> used = new();
		foreach (string name in SfxLoudness.Names)
		{
			for (int i = 1; i <= SfxLoudness.TakesOf(name); i++)
			{
				string file = SfxLoudness.TakesOf(name) == 1 ? name : $"{name}_{i}";
				used.Add(file);
				if (!files.Contains(file)) absent.Add(file);
			}
		}
		T("every sound in the table has its file", absent.Count == 0, List(absent));
		T("every file is in the table", files.IsSubsetOf(used), List(files.Except(used)));
		T("every sound has a mix row of its own", SfxLoudness.Names.All(n => SfxRules.For(n).Prefix != ""), List(SfxLoudness.Names.Where(n => SfxRules.For(n).Prefix == "")));
		T("every mix row has a sound", SfxRules.All.All(r => SfxLoudness.Names.Any(n => n.StartsWith(r.Prefix))));
		T("no sound has to be louder than its file", SfxLoudness.Names.All(n => SfxRules.For(n).Loudness <= SfxLoudness.Of(n) + 0.5), List(SfxLoudness.Names.Where(n => SfxRules.For(n).Loudness > SfxLoudness.Of(n) + 0.5)));

		string enemies = File.ReadAllText("../Docs/content/enemies.json"), gems = File.ReadAllText("../Docs/content/gems.json");
		string[] bodies = Regex.Matches(enemies, "\"body\": *\"(\\w+)\"").Select(m => m.Groups[1].Value).Distinct().ToArray();
		T("every enemy body has a death", bodies.Length > 10 && bodies.All(b => SfxLoudness.TakesOf("death_" + b) == 3), List(bodies));
		string[] elements = Regex.Matches(gems, "\"element\": *\"(\\w+)\"").Select(m => m.Groups[1].Value).Distinct().ToArray();
		T("every gem element has a shot and a hit", elements.Length > 8 && elements.All(e => SfxLoudness.TakesOf("shot_" + e.ToLower()) == 3 && SfxLoudness.TakesOf("hit_" + e.ToLower()) == 3), List(elements));
		T("every element in the engine finds a sound", Enum.GetValues<ElementType>().All(e => SfxLoudness.TakesOf("shot_" + GameSounds.Material(e)) == 3));
		string[] zones = Regex.Matches(enemies.Substring(0, enemies.IndexOf("\"enemies\"")), "\"id\": *\"(\\w+)\"").Select(m => "zone_" + m.Groups[1].Value).Concat(new[] { "menu", "boss", "victory", "defeat", "zone_unlock" }).ToArray();
		T("every zone and moment has music", zones.Length == 17 && zones.All(z => File.Exists(Root + "Audio/Music/" + z + ".ogg")), List(zones.Where(z => !File.Exists(Root + "Audio/Music/" + z + ".ogg"))));
	}

	#endregion Files

	#region Music

	static void MusicPlays()
	{
		AudioDirector audio = Fresh();
		T("Boot registers itself", ReferenceEquals(GemTD.Game.Audio, audio));
		T("the menu tune is on", MusicOn().Count == 1 && MusicOn()[0].clip.name == "menu");
		Run(3);
		float full = MusicOn()[0].volume;
		T("at the slider's square", Math.Abs(full - 0.36f) < 0.01f, full.ToString());
		T("something can hear it", UnityEngine.Object.FindAnyObjectByType<AudioListener>() != null);

		GemTD.Game.Audio.Music("zone_forest");
		Run(1.25);
		List<AudioSource> both = MusicOn();
		double power = Math.Sqrt(both.Sum(s => s.volume * s.volume));
		T("two tracks overlap at equal power half way", both.Count == 2 && Math.Abs(power - full) < 0.02, $"{power:F3}");
		Run(1.5);
		T("then only the new one", MusicOn().Count == 1 && MusicOn()[0].clip.name == "zone_forest");

		int starts = heard.Count;
		GemTD.Game.Audio.Music("zone_forest");
		Run(1);
		T("asking again doesn't restart it", heard.Count == starts);

		Run(20);
		float at = MusicOn()[0].time;
		GemTD.Game.Audio.Music("boss");
		Run(10);
		GemTD.Game.Audio.Music("zone_forest");
		Run(0.1);
		float back = AudioSource.All.First(s => s.isPlaying && s.clip.name == "zone_forest").time;
		T("a zone's tune goes on from where the boss cut in", back > at && back < at + 5, $"{at:F1} then {back:F1}");

		// Turning round in the middle of a crossfade must not restart or jump.
		Run(5);
		GemTD.Game.Audio.Music("boss");
		Run(1);
		float before = AudioSource.All.First(s => s.isPlaying && s.clip?.name == "zone_forest").volume;
		starts = heard.Count;
		GemTD.Game.Audio.Music("zone_forest");
		Run(1 / 60.0);
		float after = AudioSource.All.First(s => s.isPlaying && s.clip?.name == "zone_forest").volume;
		T("changing its mind half way turns round smoothly", heard.Count == starts && Math.Abs(after - before) < 0.02f, $"{before:F3} to {after:F3}");
		Run(3);
		T("and lands on one track", MusicOn().Count == 1 && MusicOn()[0].clip.name == "zone_forest");

		// Rapid changes never leave stray tracks.
		foreach (string n in new[] { "zone_ice", "zone_hell", "zone_ocean", "menu", "zone_hive", "zone_ice" }) { GemTD.Game.Audio.Music(n); Run(0.3); }
		Run(4);
		T("a flurry of changes ends on the last", MusicOn().Count == 1 && MusicOn()[0].clip.name == "zone_ice");

		full = MusicOn()[0].volume;
		After(() => GemTD.Game.Audio.Music("victory"), 1);
		T("a sting plays over the music, which steps back", heard.Last().Name == "victory" && MusicOn()[0].clip.name == "zone_ice" && MusicOn()[0].volume < full * 0.2f, $"{MusicOn()[0].volume / full:F2}");
		Run(12);
		T("and comes back after it", Math.Abs(MusicOn()[0].volume - full) < 0.001f);

		float lowest = 1, highest = 0;
		clock += 235;
		for (int i = 0; i < 1300; i++) { clock += 1; World.Frame(); lowest = Math.Min(lowest, MusicOn()[0].volume / full); highest = Math.Max(highest, MusicOn()[0].volume / full); }
		T("left on for long it drifts down by half and back", lowest > 0.48f && lowest < 0.55f && highest > 0.99f, $"{lowest:F2} to {highest:F2}");

		int warned = Debug.warns;
		GemTD.Game.Audio.Music("zone_nowhere");
		GemTD.Game.Audio.Sfx("nothing_like_this");
		GemTD.Game.Audio.Sfx(null);
		GemTD.Game.Audio.Music(null);
		Run(4);
		T("missing names are silence, not errors", MusicOn().Count == 0 && Debug.warns == warned);
	}

	static void Settings()
	{
		AudioDirector audio = Fresh();
		audio.MusicVolume = 0.3f;
		audio.SfxVolume = 1.7f;
		T("volumes stay within 0 and 1", audio.SfxVolume == 1);
		audio = Fresh();
		T("volumes are remembered", Math.Abs(audio.MusicVolume - 0.3f) < 1e-6 && audio.SfxVolume == 1);
		audio.SfxVolume = 0;
		T("effects off means none are played", After(() => { audio.Sfx("tap"); audio.Sfx("fuse_grand"); }).Count == 0);
		audio.MusicVolume = 0;
		Run(0.1);
		T("music off is silent", MusicOn().All(s => s.volume == 0));
		audio.MusicVolume = 0.6f;
		audio.SfxVolume = 0.8f;
	}

	static void Focus()
	{
		AudioDirector audio = Fresh();
		void Tell(string method, bool value) => typeof(AudioDirector).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(audio, new object[] { value });
		Tell("OnApplicationFocus", false);
		Run(0.05);
		T("silent when the player looks away", AudioListener.volume == 0);
		T("and no effects pile up meanwhile", After(() => audio.Sfx("tap")).Count == 0);
		Tell("OnApplicationFocus", true);
		Run(0.1);
		bool easing = AudioListener.volume > 0 && AudioListener.volume < 1;
		Run(1);
		T("eases back in", easing && AudioListener.volume == 1);
		Tell("OnApplicationPause", true);
		Run(0.05);
		T("silent when a phone puts it in the background", AudioListener.volume == 0);
		Tell("OnApplicationPause", false);
		audio.PlayInBackground = true;
		Tell("OnApplicationFocus", false);
		Run(1);
		T("unless the player wants it on", AudioListener.volume == 1);
		audio.PlayInBackground = false;
		Tell("OnApplicationFocus", true);
	}

	#endregion Music

	#region Crowds

	static void Crowds()
	{
		AudioDirector audio = Fresh();
		string last = "";
		bool repeated = false;
		HashSet<string> seen = new();
		for (int i = 0; i < 60; i++)
		{
			int from = heard.Count;
			audio.Sfx("shot_ice");
			Run(0.4);
			string now = heard[from].Name;
			repeated |= now == last;
			seen.Add(last = now);
		}
		T("three takes, never the same twice running", !repeated && seen.Count == 3);

		// Loudness of a fight, in power summed over every sound started, per second.
		(double Power, double PerSecond, int Most) Fight(double rate, double seconds)
		{
			AudioDirector a = Fresh();
			Random r = new(4);
			string[] elements = { "fire", "ice", "nature", "electric", "dark", "light" }, bodies = { "blob", "biped", "insect", "flyer" };
			double shots = 0, kills = 0;
			int from = heard.Count, most = 0;
			for (double t = 0; t < seconds; t += 1 / 60.0)
			{
				for (shots += rate / 60; shots >= 1; shots--)
				{
					string e = elements[r.Next(elements.Length)];
					a.Sfx("shot_" + e);
					a.Sfx("hit_" + e);
					if (r.Next(8) == 0) a.Sfx("crit");
				}
				for (kills += rate / 360; kills >= 1; kills--) a.Sfx("death_" + bodies[r.Next(bodies.Length)]);
				clock += 1 / 60.0;
				World.Frame();
				most = Math.Max(most, a.VoicesPlaying);
			}
			List<(double At, string Name, float Volume, float Pan)> played = heard.Skip(from).ToList();
			double power = played.Sum(h => Math.Pow(10, (SfxLoudness.Of(Regex.Replace(h.Name, @"_\d$", "")) + 20 * Math.Log10(h.Volume)) / 10) * 0.4) / seconds;
			return (10 * Math.Log10(power), played.Count / seconds, most);
		}
		(double Power, double PerSecond, int Most) calm = Fight(4, 10), busy = Fight(20, 10), storm = Fight(90, 10);
		string Show((double Power, double PerSecond, int Most) f) => $"{f.Power:F0} LUFS, {f.PerSecond:F0}/s, {f.Most} voices";
		Console.WriteLine($"      4 shots/s: {Show(calm)}   20/s: {Show(busy)}   90/s, twenty gems at 3x: {Show(storm)}");
		T("a storm of shots is capped", storm.PerSecond < 35 && storm.Most <= 14);
		T("and stays about as loud as a busy fight", storm.Power < busy.Power + 3 && storm.Power < calm.Power + 9);
		T("and under the music", storm.Power < -18 + 20 * Math.Log10(0.36) + 1, $"music {-18 + 20 * Math.Log10(0.36):F0}");

		audio = Fresh();
		for (int i = 0; i < 200; i++) { audio.Sfx("shot_fire"); audio.Sfx("hit_fire"); audio.Sfx("death_blob"); Run(1 / 60.0); }
		T("a boss is heard over all of it", After(() => audio.Sfx("boss_arrive")).Contains("boss_arrive"));

		audio = Fresh();
		Run(3);
		float full = MusicOn()[0].volume;
		audio.Sfx("fuse_grand");
		Run(0.5);
		float dipped = MusicOn()[0].volume;
		Run(5);
		T("the music makes room for a grand fusion", dipped < full * 0.5f && Math.Abs(MusicOn()[0].volume - full) < 0.001f, $"{dipped / full:F2}");
		T("other names work too", After(() => audio.Sfx("ui_tap", 0.6f)).SequenceEqual(new[] { "tap" }) && After(() => audio.Sfx("button")).SequenceEqual(new[] { "tap" }));
		T("twenty taps in a second are twenty taps", After(() => { for (int i = 0; i < 20; i++) { audio.Sfx("tap"); Run(0.05); } }).Count == 20);
	}

	#endregion Crowds

	#region Events

	static GemInstance Gem(string id) => new() { DefId = "test_" + id };
	static readonly EnemyDef slime = new() { Id = "slimey", Body = "blob" }, king = new() { Id = "king", Body = "blob", Role = EnemyRole.Boss };

	static void Events()
	{
		Fresh();
		void Is(string what, System.Action act, double seconds, params string[] want)
		{
			List<string> got = After(act, seconds);
			T(what, got.SequenceEqual(want), List(got));
			Run(3);
		}
		Vector3 here = new(3, 0, 2);
		Is("a shot", () => GameEvents.RaiseShotFired(Gem("ruby"), here), .1, "shot_fire");
		Is("a hit", () => GameEvents.RaiseHitLanded(Gem("opal"), slime, (ddouble)5, false, here), .1, "hit_light");
		Is("a critical hit", () => GameEvents.RaiseHitLanded(Gem("ruby"), slime, (ddouble)5, true, here), .1, "crit", "hit_fire");
		Is("a hit by nothing in particular", () => GameEvents.RaiseHitLanded(null, slime, (ddouble)5, false, here), .1, "hit_none");
		Is("a death", () => GameEvents.RaiseEnemyKilled(slime, here), .1, "death_blob");
		Is("a boss's death", () => GameEvents.RaiseEnemyKilled(king, here), .1, "boss_death");
		Is("a leak", () => GameEvents.RaiseEnemyLeaked(slime, here), .1, "core_hit");
		Is("a boss winding up", () => GameEvents.RaiseEnemySignal(king, EnemySignals.Windup, here, 1), .1, "signal_warn");
		foreach (FieldInfo field in typeof(EnemySignals).GetFields()) if (After(() => GameEvents.RaiseEnemySignal(king, (string)field.GetValue(null), here, 1), 1).Count != 1) T("a sound for the signal " + field.Name, false);
		Is("a small fusion", () => { GameEvents.RaiseGemFused(Gem("ruby")); GameEvents.RaiseGemPlaced(Gem("ruby")); }, .1, "fuse_small");
		Is("a big one", () => GameEvents.RaiseGemFused(Gem("opal")), .1, "fuse_big");
		Is("a grand one that is also a discovery", () => { GameEvents.RaiseGemFused(Gem("star")); GameEvents.RaiseGemDiscovered("test_star"); }, 4, "fuse_grand", "discover");
		Is("the daily gem, a new type", () => { GameEvents.RaiseGemDiscovered("test_ruby"); GameEvents.RaiseGemGained(Gem("ruby"), GrantReason.Daily); }, 2, "daily_gem", "discover");
		Is("a gem set down", () => GameEvents.RaiseGemPlaced(Gem("ruby")), .1, "gem_place");
		Is("a level", () => GameEvents.RaiseGemLevelled(Gem("ruby")), .1, "level_up");
		Is("a rock", () => GameEvents.RaiseRockPlaced(new Vector2Int(1, 1)), .1, "rock_place");
		Is("freezing", () => GameEvents.RaiseFrozenChanged(true), .1, "freeze_on");
		Is("thawing", () => GameEvents.RaiseFrozenChanged(false), .1, "freeze_off");
		Is("a legendary rune", () => GameEvents.RaiseRuneCrafted(new Rune { Rarity = 4 }), 1, "rune_craft", "rune_legendary");
		Is("a claimed quest that pays gold", () => GameEvents.RaiseGoalClaimed(new Goal { Rewards = { new Reward { Currency = CurrencyKind.Gold } } }), 1, "claim", "coins");
		Is("a round", () => GameEvents.RaiseRoundCleared(3), .1, "round_clear");
		Is("only the biggest of round, stage and zone", () => { GameEvents.RaiseRoundCleared(9); GameEvents.RaiseStageCleared(0); }, .1, "stage_clear");
		Is("a zone's first clear: two stings, one after the other", () => { GameEvents.RaiseRoundCleared(99); GameEvents.RaiseStageCleared(9); GameEvents.RaiseZoneCleared(0); }, 20, "victory", "zone_unlock");
		Is("and only the first", () => { GameEvents.RaiseRoundCleared(99); GameEvents.RaiseStageCleared(9); GameEvents.RaiseZoneCleared(0); }, 20, "stage_clear");
		Is("defeat", () => GameEvents.RaiseDefeated(), 1, "core_break", "defeat");

		AudioDirector.Boot();
		AudioDirector.Boot();
		Run(1.5);
		Is("booting again doesn't double anything", () => GameEvents.RaiseGemPlaced(Gem("ruby")), .1, "gem_place");
		int from = heard.Count;
		GemTD.Game.Reset();
		AudioDirector.Boot();
		GameEvents.RaiseGemLevelled(Gem("ruby"));
		Run(0.1);
		T("a loading save makes no noise", heard.Count == from);
	}

	class FakeRun : IRunLoop
	{
		public int GlobalRound => 0; public int World => 0; public ZoneDef Zone { get; set; } = new() { Id = "forest" };
		public int StageInZone { get; set; } public int RoundInStage { get; set; } public int WaveInRound { get; set; } public int BestRound { get; set; }
		public RunPhase Phase { get; set; } public int EnemiesLeft => 0; public double CoreHealth => 1; public double CoreMaxHealth => 1;
		public bool Frozen { get; set; } public int Speed { get; set; } = 1; public int MaxSpeed => 3; public bool Farming { get; set; }
		public void StartRun() { } public bool GoToStage(int s) => false; public ddouble GoldPerMinute => default; public event System.Action Changed { add { } remove { } }
	}

	class FakeBoard : IBoard
	{
		public Map Map => null; public Vector3 TileToWorld(Vector2Int t) => default; public Vector2Int WorldToTile(Vector3 w) => default; public GemInstance GemAt(Vector2Int t) => null;
		public string WhyNotPlace(GemInstance g, Vector2Int t) => null; public bool Place(GemInstance g, Vector2Int t) => true; public string WhyNotStore(GemInstance g) => null; public bool Store(GemInstance g) => true;
		public int RocksPlaced { get; set; } public int RockLimit => 3; public bool HasRock(Vector2Int t) => false; public string WhyNotRock(Vector2Int t) => null; public bool PlaceRock(Vector2Int t) => true; public bool RemoveRock(Vector2Int t) => true;
		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => null; public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int t) => null; public event System.Action Changed { add { } remove { } }
	}

	class FakeInventory : IInventory
	{
		public readonly List<GemInstance> Gems = new();
		public IReadOnlyList<GemInstance> All => Gems; public IEnumerable<GemInstance> OnBoard => Gems.Where(g => g.OnBoard); public IEnumerable<GemInstance> Stored => Gems.Where(g => !g.OnBoard);
		public int BoardSlots => 4; public int StorageSlots => 12; public GemInstance Grant(string id, GrantReason reason, int level = 1) => null; public IReadOnlyList<GemInstance> Overflow => null;
		public bool HasDiscovered(string id) => true; public int DiscoveredCount => 0; public ddouble ScrapValue(GemInstance gem) => default; public bool Scrap(GemInstance gem) => false; public event System.Action Changed { add { } remove { } }
	}

	static void Board()
	{
		AudioDirector audio = Fresh();
		FakeRun run = new();
		FakeBoard board = new() { RocksPlaced = 2 };
		GemTD.Game.Run = run;
		GemTD.Game.Board = board;
		AudioDirector.Boot();
		Run(1.5);
		T("the menu tune stays until a fight starts", audio.Playing == "menu");
		run.Phase = RunPhase.Fighting;
		Run(0.1);
		T("then the zone's", audio.Playing == "zone_forest");
		T("taking up a rock is noticed", After(() => board.RocksPlaced = 1).SequenceEqual(new[] { "rock_remove" }));
		T("so is the speed", After(() => run.Speed = 3).SequenceEqual(new[] { "speed_fast" }));
		FakeInventory bag = new();
		for (int i = 0; i < 3; i++) bag.Gems.Add(new GemInstance { DefId = "test_ruby", OnBoard = true });
		GemTD.Game.Inventory = bag;
		T("three gems turning up at once is silent", After(() => { }).Count == 0);
		T("one put away is noticed", After(() => bag.Gems[0].OnBoard = false).SequenceEqual(new[] { "gem_store" }));
		T("one spent in a fusion isn't mistaken for it", After(() => { bag.Gems[1].OnBoard = false; GameEvents.RaiseGemFused(Gem("ruby")); }).SequenceEqual(new[] { "fuse_small" }));
		Run(2);
		run.RoundInStage = Balance.RoundsPerStage - 1;
		T("a captain on the last wave of a stage", After(() => run.WaveInRound = Balance.WavesPerRound - 1).SequenceEqual(new[] { "boss_arrive" }) && audio.Playing == "zone_forest");
		run.WaveInRound = 0; Run(2);
		run.StageInZone = Balance.StagesPerZone - 1;
		After(() => run.WaveInRound = Balance.WavesPerRound - 1);
		T("the zone boss brings its own music", audio.Playing == "boss");
		run.Phase = RunPhase.Between; Run(0.1);
		T("which leaves with it", audio.Playing == "zone_forest");
		board.RocksPlaced = 0; run.WaveInRound = run.RoundInStage = run.StageInZone = 0; run.Zone = new ZoneDef { Id = "orchard" };
		T("a new zone has new music, and no phantom rocks", !After(() => run.Phase = RunPhase.Fighting).Contains("rock_remove") && audio.Playing == "zone_orchard");
		audio.Music("menu"); Run(0.1);
		T("in a fight the zone's tune wins", audio.Playing == "zone_orchard");
	}

	#endregion Events
}
