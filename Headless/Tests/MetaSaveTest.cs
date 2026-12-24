using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GemTD;
using MetaTests;
using Util.Maths;

/// <summary>A save has to survive whatever happens to it.</summary>
static class MetaSaveTest
{
	static readonly Checks t = new();

	class Part : ISaveable
	{
		public string Key, Text, Loaded = "never";
		public bool FailsToLoad, FailsToSave;
		public int Loads;
		public string SaveKey => Key;
		public string Save() => FailsToSave ? throw new InvalidOperationException("broken") : Text;
		public void Load(string json)
		{
			Loads++;
			if (FailsToLoad && json != null) throw new KeyNotFoundException("No gem 'from_the_future'");
			Loaded = json;
			Text = json ?? "{}";
		}
	}

	static string folder;
	static string Main_ => Path.Combine(folder, "save.json");
	static string Backup => Path.Combine(folder, "save.backup.json");
	static string Temp => Path.Combine(folder, "save.writing.json");
	static int Aside => Directory.GetFiles(folder, "save.damaged-*").Length;

	static void Fresh(string name)
	{
		folder = Path.Combine(Path.GetTempPath(), "gemtd-meta", "save-" + name);
		if (Directory.Exists(folder)) Directory.Delete(folder, true);
	}

	static SaveSystem Open(params Part[] parts)
	{
		SaveSystem save = new(folder);
		foreach (Part part in parts) save.Register(part);
		return save;
	}

	/// <summary>A folder with two good saves in it, "one" as the backup and "two" as the latest.</summary>
	static void TwoSaves(string name)
	{
		Fresh(name);
		Part a = new() { Key = "a" };
		SaveSystem save = Open(a);
		save.Load();
		a.Text = "one"; save.SaveNow();
		a.Text = "two"; save.SaveNow();
	}

	static string Reopen(out bool found, out SaveSystem save)
	{
		Part a = new() { Key = "a" };
		save = Open(a);
		found = save.Load();
		return a.Loaded;
	}

	static int Main()
	{
		JsonText();
		Basics();
		Damage();
		Strangers();
		MovingHouse();
		Timing();
		WholeGame();
		return t.Failed;
	}

	static void JsonText()
	{
		Random random = new(3);
		bool exact = true;
		for (int i = 0; i < 20000; i++)
		{
			ddouble big = new ddouble(BitConverter.Int64BitsToDouble(random.NextInt64()), BitConverter.Int64BitsToDouble(random.NextInt64()));
			if (!big.IsFinite) continue;
			ddouble back = Json.ReadMap(Json.Write(new JsonMap { ["x"] = big })).Big("x");
			exact &= BitConverter.DoubleToInt64Bits(back.Mantissa) == BitConverter.DoubleToInt64Bits(big.Mantissa) && BitConverter.DoubleToInt64Bits(back.Exponent) == BitConverter.DoubleToInt64Bits(big.Exponent);
		}
		t.That("any ddouble comes back bit for bit", exact);

		JsonMap map = new() { ["s"] = "a \"quote\" \\ \n\t\u0001 é 宝石 😀", ["n"] = -12.5, ["i"] = 9007199254740991, ["yes"] = true, ["none"] = null, ["list"] = new List<object> { 1.0, "two", new JsonMap() }, ["when"] = new DateTime(2026, 12, 25, 1, 2, 3, DateTimeKind.Utc) };
		JsonMap read = Json.ReadMap(Json.Write(map));
		t.That("text, numbers, lists and times survive", read.Text("s") == (string)map["s"] && read.Number("n") == -12.5 && read.Number("i") == 9007199254740991 && read.Flag("yes") && read["none"] == null && read.List("list").Count == 3 && read.Time("when") == (DateTime)map["when"]);
		System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
		t.That("in any language setting", Json.ReadMap(Json.Write(map)).Number("n") == -12.5);
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

		string[] bad = { "{", "{\"a\":}", "[1,]", "{\"a\":1}x", "tru", "\"open", "{\"a\" 1}", "nope", new string('[', 100000), "\"\\u12\"", "{a:1}", "-" };
		t.That("anything else is refused cleanly", bad.All(text => { try { Json.Read(text); return false; } catch (FormatException) { return true; } }));
	}

	static void Basics()
	{
		Fresh("basics");
		Part a = new() { Key = "a" }, b = new() { Key = "b" };
		SaveSystem save = Open(a, b);
		t.That("no save: false, and every part gets null", !save.Load() && a.Loaded == null && b.Loaded == null && save.Problem == null);
		a.Text = "{\"x\":1}"; b.Text = "plain words, not even JSON \"\\\n";
		save.SaveNow();
		Part a2 = new() { Key = "a" }, b2 = new() { Key = "b" };
		t.That("both parts come back character for character", Open(a2, b2).Load() && a2.Loaded == a.Text && b2.Loaded == b.Text);

		Part late = new() { Key = "b" };
		SaveSystem early = Open(new Part { Key = "a" });
		early.Load();
		early.Register(late);
		t.That("a part that registers after Load still gets its section", late.Loaded == b.Text);

		Part eager = new() { Key = "a", Text = "empty new game" };
		Open(eager).SaveNow();
		t.That("saving before loading can't replace a real save", Reopen(out _, out _) == a.Text);
	}

	static void Damage()
	{
		TwoSaves("cut");
		string whole = File.ReadAllText(Main_);
		bool safe = true;
		for (int length = 0; length < whole.Length; length += Math.Max(1, whole.Length / 40))
		{
			TwoSaves("cut");
			File.WriteAllText(Main_, whole.Substring(0, length));
			safe &= Reopen(out bool found, out SaveSystem save) == "one" && found && save.Problem != null && Aside == 1;
			save.SaveNow();
			save.SaveNow();
			safe &= Reopen(out found, out _) == "one" && found && Aside == 1;
		}
		t.That("cut off anywhere: the backup is used and the damaged file kept", safe);

		TwoSaves("rot");
		File.WriteAllText(Main_, whole.Replace("two", "tw0"));
		t.That("still valid JSON, but not what was saved: caught", Reopen(out bool ok, out _) == "one" && ok && Aside == 1);

		TwoSaves("both");
		File.WriteAllText(Main_, "garbage");
		File.WriteAllBytes(Backup, new byte[500]);
		t.That("both damaged: false, a new game, and both kept", Reopen(out ok, out SaveSystem fresh) == null && !ok && Aside == 2);
		fresh.SaveNow();
		t.That("and the new game saves beside them", Reopen(out ok, out _) == "{}" && ok && Aside == 2);

		TwoSaves("died1"); // While writing the new file.
		File.WriteAllText(Temp, whole.Substring(0, 30));
		t.That("died while writing: the last save stands", Reopen(out ok, out _) == "two" && ok && Aside == 0);
		TwoSaves("died2"); // Between the two renames.
		File.Move(Main_, Temp);
		t.That("died between the renames: the new file is found", Reopen(out ok, out SaveSystem found2) == "two" && ok && File.Exists(Main_));
		TwoSaves("died3");
		File.Delete(Main_);
		t.That("latest gone altogether: the backup", Reopen(out ok, out _) == "one" && ok);

		TwoSaves("full");
		Reopen(out _, out SaveSystem full);
		Directory.CreateDirectory(Temp); // Nothing can be written there now.
		full.SaveNow();
		t.That("a failed write is reported and harms nothing", full.Problem != null && Reopen(out ok, out _) == "two" && ok);
	}

	static void Strangers()
	{
		Fresh("strangers");
		Part a = new() { Key = "a" }, news = new() { Key = "added_in_2028" };
		SaveSystem newer = Open(a, news);
		newer.Load();
		a.Text = "old friend"; news.Text = "something from \"later\"";
		newer.SaveNow();
		Reopen(out _, out SaveSystem older);
		for (int i = 0; i < 5; i++) older.SaveNow();
		Part back = new() { Key = "added_in_2028" };
		Open(new Part { Key = "a" }, back).Load();
		t.That("a section nobody knows is carried along", back.Loaded == news.Text);

		Part inventory = new() { Key = "a", FailsToLoad = true }, wallet = new() { Key = "wallet" };
		SaveSystem save = Open(inventory, wallet);
		t.That("a part that can't read its section starts clean, the rest loads", save.Load() && inventory.Loads == 2 && inventory.Loaded == null && save.Problem != null);
		inventory.Text = "an empty bag";
		wallet.Text = "still saving";
		for (int i = 0; i < 5; i++) save.SaveNow();
		Part healed = new() { Key = "a" }, wallet2 = new() { Key = "wallet" };
		Open(healed, wallet2).Load();
		t.That("its section is still there for a version that can", healed.Loaded == "old friend" && wallet2.Loaded == "still saving");

		Part moody = new() { Key = "a" };
		SaveSystem half = Open(moody);
		half.Load();
		moody.FailsToSave = true;
		half.SaveNow();
		t.That("a part that can't save keeps its last good section", Reopen(out _, out _) == "old friend");

		string text = File.ReadAllText(Main_).Replace("\"format\":1", "\"format\":9").Replace("\"check\":\"", "\"check\":\"x");
		File.WriteAllText(Main_, text);
		t.That("a newer format still gives what can be read", Reopen(out bool ok, out _) == "old friend" && ok && Aside == 0);
	}

	static void MovingHouse()
	{
		Fresh("phone");
		Part a = new() { Key = "a" };
		SaveSystem phone = Open(a);
		phone.Load();
		a.Text = "a year of play 宝石 " + new string('x', 5000);
		string text = phone.Export();
		t.That("exports as one line of plain letters", text.StartsWith("GEMTD1.") && text.All(c => c < 127 && !char.IsWhiteSpace(c)) && text.Length < 1000, text.Length);

		Fresh("tablet");
		Part b = new() { Key = "a" };
		SaveSystem tablet = Open(b);
		tablet.Load();
		b.Text = "the tablet's own game";
		int half = text.Length / 2;
		string[] bad = { null, "", "hello", "GEMTD1.", "GEMTD1.!!!!", text.Substring(0, half), text.Substring(0, half) + "A" + text.Substring(half + 1), "GEMTD9" + text.Substring(6), "GEMTD1." + Convert.ToBase64String(new byte[300]) };
		t.That("a bad text imports nothing", bad.All(s => !tablet.Import(s)) && b.Text == "the tablet's own game" && b.Loads == 1);
		string wrapped = "  " + string.Join("\r\n", Enumerable.Range(0, text.Length / 60 + 1).Select(i => text.Substring(i * 60, Math.Min(60, text.Length - i * 60)))) + " \n";
		t.That("a good one, wrapped by a chat app, imports whole", tablet.Import(wrapped) && b.Loaded == a.Text);
		t.That("it's on disk, and the game it replaced is kept beside it", Reopen(out _, out _) == a.Text && Directory.GetFiles(folder, "save.before-import-*").Any(f => File.ReadAllText(f).Contains("the tablet's own game")));

		tablet.Wipe();
		t.That("wiping starts over", b.Loaded == null && Reopen(out _, out _) == "{}");
	}

	static void Timing()
	{
		Pretend p = new Pretend("timing").Boot();
		string file = Path.Combine(p.Folder, "save.json");
		Game.Save.SaveNow();
		bool Saves(Action act, double seconds = 0.25)
		{
			File.Delete(file);
			act();
			bool atOnce = File.Exists(file);
			p.Tick(seconds);
			return !atOnce && File.Exists(file);
		}
		t.That("nothing special: waits for the timer", !Saves(() => { }) && Saves(() => { }, 60));
		t.That("a gem gained is saved on the next tick, not half way through", Saves(() => p.Grant("ruby", GrantReason.Other)));
		p.Grant("ruby", GrantReason.Other); p.Grant("ruby", GrantReason.Other); p.Tick();
		t.That("so is a fusion", Saves(() => p.Fuse()));
		t.That("and anything bought with Prisms", Saves(() => p.Buy(ForgeId.Architect)) && !Saves(() => p.Buy(ForgeId.Foundry)));

		MetaRunner runner = new UnityEngine.GameObject("Meta").AddComponent<MetaRunner>();
		void Call(string method, params object[] args) => typeof(MetaRunner).GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(runner, args);
		File.Delete(file); Call("OnApplicationPause", true);
		bool paused = File.Exists(file);
		File.Delete(file); Call("OnApplicationQuit");
		t.That("pausing and quitting save at once", paused && File.Exists(file));
	}

	static void WholeGame()
	{
		Pretend p = new Pretend("whole").Boot();
		p.GoldRate = 100;
		for (int day = 0; day < 12; day++)
		{
			Game.Daily.Claim();
			for (int r = 0; r < 12; r++) p.Play(day * 12 + r);
			p.Craft(); p.Buy(ForgeId.Treasury); p.Fuse();
			foreach (Goal goal in Game.Achievements.All.Where(g => g.IsDone && !g.Claimed).Take(2).ToList()) Game.Achievements.Claim(goal);
			while (Game.Quests.Claim(Game.Quests.Journey)) { }
			p.Wait(10);
			if (day % 2 == 0) Game.Offline.Collect();
			p.Wait(14);
		}
		string Picture() => string.Join("\n", new[]
		{
			Json.Write(Game.Wallet.Get(CurrencyKind.Gold)), Json.Write(Game.Wallet.Get(CurrencyKind.Dust)), Json.Write(Game.Wallet.Get(CurrencyKind.Prism)),
			$"{Game.Daily.Streak} {Game.Daily.IsReady} {string.Join("; ", Game.Daily.Calendar.Select(r => r.Text))}",
			string.Join("; ", Game.Quests.Daily.Concat(Game.Quests.Weekly).Append(Game.Quests.Journey).Select(g => $"{g.Id} {g.Description} {g.Progress}/{g.Target} {g.Claimed} {string.Join("+", g.Rewards.Select(r => r.Text + Json.Write(r.Amount) + r.RandomGemTier))}")),
			string.Join("; ", Game.Achievements.All.Select(g => $"{g.Progress}{g.Claimed}")) + Game.Achievements.Unclaimed,
			$"{Game.Offline.Pending?.Counted} {Json.Write(Game.Offline.Pending.Gold)} {Game.Quests.DailyResetUtc:o} {Game.Quests.WeeklyResetUtc:o}",
			string.Join("; ", EnemyLibrary.All.Select(e => $"{Game.Compendium.Kills(e.Id)} {Game.Compendium.Level(e.Id)} {Game.Compendium.IsSeen(e.Id)}")),
		});
		p.Tick(60);
		string before = Picture();
		string text = Game.Save.Export();
		p.Boot();
		t.That("the whole meta side comes back exactly as it was", Picture() == before, Diff(before, Picture()));

		p = new Pretend("other") { Now = p.Now, GoldRate = 100, Best = p.Best, Round = p.Round }.Boot(); // The run is the board's to save.
		t.That("and moves to another device the same way", Game.Save.Import(text), "refused");
		p.Tick();
		t.That("with everything in it", Picture() == before, Diff(before, Picture()));
	}

	static string Diff(string a, string b)
	{
		int i = 0;
		while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
		return $"at {i}: ...{a.Substring(Math.Max(0, i - 60), Math.Min(120, a.Length - Math.Max(0, i - 60)))}... became ...{b.Substring(Math.Max(0, Math.Min(i, b.Length) - 60), Math.Min(120, b.Length - Math.Max(0, Math.Min(i, b.Length) - 60)))}...";
	}
}
