// The test lab, played the way a player would, in the whole real game: the way in and out, building, testing,
// searching, results, setups. Above all: nothing done in it may reach the main save.
//   run.sh LabTest                     everything
//   run.sh LabTest dump <folder>       the lab's screens on a PC, for Docs/ui/tools/shoot_unity.py
//   run.sh LabTest code <line> [test|climb|strength]   runs a setup copied from the lab and prints its report
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;
using static Play;

static class LabTest
{
	static Lab Lab => Game.Lab;

	static int Main(string[] args)
	{
		GameMode.Reload = () => { Close(save: false); Open(); };
		Shows = false;
		NewDevice();
		if (args.Length > 1 && args[0] == "code") return Code(args);
		if (args.Length > 1 && args[0] == "dump") return Dump(args[1]);

		Section("The way in", WayIn);
		Section("Building", Building);
		Section("Testing", Testing);
		Section("Searching", Searching);
		Section("Setups", Setups);
		Section("The player's own board", OwnBoard);
		Section("By hand", ByHand);
		T("nothing went wrong on the way", Faults.Count == 0, FaultList);
		Forget();
		Console.WriteLine(Bad == 0 ? "\nALL PASS" : $"\n{Bad} FAILED");
		return Bad == 0 ? 0 : 1;
	}

	static void Section(string name, Action what)
	{
		Console.WriteLine($"\n== {name}");
		try { what(); }
		catch (Exception e) { T(name, false, e.ToString()); }
	}

	static void Enter() { LabCopy.Take(); GameMode.Go(Mode.Lab); }

	/// <summary>Every file of the main game's save, by content.</summary>
	static Dictionary<string, string> MainSave() => Directory.GetFiles(Folder, "*", SearchOption.AllDirectories)
		.Where(f => !Path.GetRelativePath(Folder, f).StartsWith("lab")).ToDictionary(f => f, f => Convert.ToBase64String(File.ReadAllBytes(f)));
	static bool Same(Dictionary<string, string> a, Dictionary<string, string> b) => a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out string v) && v == p.Value);

	static LabResult Run(LabKind kind = LabKind.Test, double most = 4000)
	{
		LabResult result = null;
		void Take(LabResult r) => result = r;
		Lab.Finished += Take;
		if (!Lab.Test(kind)) { Lab.Finished -= Take; return null; }
		for (double t = 0; result == null && t < most; t += 1) Pass(1);
		Lab.Finished -= Take;
		return result;
	}

	static void Fill(string id, int count, int level)
	{
		Lab.Level = level;
		for (int i = 0; i < count; i++) Lab.AddBest(GemLibrary.Get(id));
	}

	static List<string> Common(int tier) => GemLibrary.All.Where(g => g.Tier == tier && g.Shape != AttackShape.Support).Select(g => g.Id).ToList();

	static void WayIn()
	{
		T("the app opens on the main game", GameMode.Now == Mode.Main && Lab == null);
		Pass(20);
		Enter();
		Dictionary<string, string> before = MainSave();
		T("the lab is open", GameMode.Now == Mode.Lab && Lab != null && Game.Run == Lab);
		T("nothing to win here", Game.Quests == null && Game.Daily == null && Game.Fusion == null && Game.Offline == null && Game.Errands == null);
		Lab.Clear();
		T("no test without a tower", !Lab.Test() && !Lab.Testing);
		Fill(Common(1)[0], 3, 10);
		Run();
		Pass(30);
		MetaSystems.Tick(60);
		Lab.Keep();
		Away(TimeSpan.FromHours(3), save: false);
		T("the app opens where it was left in this process", GameMode.Now == Mode.Lab);
		T("the main save is untouched, byte for byte", before.Count > 0 && Same(before, MainSave()), $"{before.Count} files");
		GameMode.Go(Mode.Main);
		T("and back to the main game", GameMode.Now == Mode.Main && Lab == null && Game.Run is RunLoop && Game.Quests != null);
	}

	static void Building()
	{
		Enter();
		Lab.Clear();
		Vector2Int[] plots = Plots(6);
		int made = 0;
		foreach (GemDef def in GemLibrary.All)
		{
			Lab.Level = 7;
			made += Lab.Stamp(Lab.Sample(def), plots[0]) ? 1 : 0;
			GemInstance there = Ground.GemAt(plots[0]);
			if (there?.Def != def || there.Level != 7 || Lab.IsSample(there)) Fault($"{def.Id} didn't go down");
		}
		T("every gem in the game can be put down", made == GemLibrary.All.Count, $"{made} of {GemLibrary.All.Count}, tiers {GemLibrary.All.Min(g => g.Tier)} to {GemLibrary.All.Max(g => g.Tier)}");
		T("each in place of the last", Game.Inventory.All.Count == 1);
		GemInstance one = Game.Inventory.OnBoard.First();
		ddouble was = GemFactory.TowerOf(one).GetStat(StatType.Attack);
		Lab.SetLevel(new[] { one }, 50);
		T("its level can be set", one.Level == 50 && was < GemFactory.TowerOf(one).GetStat(StatType.Attack));
		ddouble plain = GemFactory.TowerOf(one).GetStat(StatType.Attack);
		Lab.SetPower(3);
		T("strength is a power of ten", Math.Abs(ddouble.Ratio(GemFactory.TowerOf(one).GetStat(StatType.Attack), plain) - 1000) < 1, ddouble.Ratio(GemFactory.TowerOf(one).GetStat(StatType.Attack), plain));
		Lab.SetPower(0);
		T("and comes off again", Math.Abs(ddouble.Ratio(GemFactory.TowerOf(one).GetStat(StatType.Attack), plain) - 1) < 1e-9);
		Lab.Remove(one);
		T("a gem can be taken off", Game.Inventory.All.Count == 0);

		Lab.SetRound(300);
		Lab.Level = 20;
		int most = 0;
		while (Lab.AddBest(GemLibrary.Get(Common(1)[0])) != null) most++;
		T("the board fills to its last plot", most > Balance.StartingBoardSlots, most);
		Look();
		int maps = 0;
		for (int i = 0; i < Lab.Maps.Count; i++)
		{
			Lab.SetMap(i);
			Look();
			maps += Lab.MapIndex == i ? 1 : 0;
		}
		T("every map can be chosen", maps == Lab.Maps.Count, $"{maps} maps");
		Lab.FollowRound();
		GameMode.Go(Mode.Main);
	}

	static Vector2Int[] Plots(int count)
	{
		List<Vector2Int> found = new();
		for (int y = 0; y < Ground.Map.Height; y++) for (int x = 0; x < Ground.Map.Width; x++)
			if (Ground.WhyNotPlace(Lab?.Sample(GemLibrary.All[0]) ?? Game.Inventory.All[0], new Vector2Int(x, y)) == null) found.Add(new Vector2Int(x, y));
		return found.Take(count).ToArray();
	}

	static void Testing()
	{
		Enter();
		Lab.Clear();
		Lab.SetRound(10);
		Lab.SetRounds(1);
		Lab.SetWaves(LabWaves.Game);
		Lab.Speed = 20;
		Fill(Common(1)[0], 4, 400);
		LabResult strong = Run();
		Tell(strong);
		T("a strong board holds the round", strong is { Held: true, Cleared: 1, Leaked: 0, Core: 1 });
		T("its damage is told gem by gem", strong.Gems.Count == 4 && strong.Damage > 0);
		LabResult again = Run();
		T("the same test gives the same kills", again.Killed == strong.Killed && again.Held == strong.Held, $"{again.Killed} and {strong.Killed}, damage x{ddouble.Ratio(again.Damage, strong.Damage):0.000}");
		Lab.SetLevel(Game.Inventory.OnBoard, 1);
		Lab.SetRound(200);
		LabResult weak = Run();
		Tell(weak);
		T("a weak one falls to a later round", weak is { Held: false, Cleared: 0, Core: 0 } && weak.Leaks.Count > 0);
		T("losing leaves the lab ready", !Lab.Testing && Lab.Phase == RunPhase.Idle && EnemyField.Units.Count(u => !u.HasLeft) == 0 && Lab.CoreHealth == Lab.CoreMaxHealth);
		T("a result is compared with the last", Lab.Rival(weak) == again);

		Lab.SetRound(10);
		Lab.SetWaves(LabWaves.Dummies);
		LabResult dummies = Run();
		Tell(dummies);
		T("dummies take a minute of it and none die", dummies.Killed == 0 && Math.Abs(dummies.Seconds - Lab.DummySeconds) < 0.1 && dummies.Damage > 0 && dummies.Held);

		Lab.SetWaves(LabWaves.Own);
		string plain = EnemyLibrary.All.First(e => e.Role == EnemyRole.Common && e.Behaviours.Length == 0 && !e.Flying).Id;
		Lab.AddRow();
		Lab.ChangeRow(Lab.Setup.Rows[0], r => { r.Count = 3; r.Enemy = plain; });
		Lab.ChangeRow(Lab.Setup.Rows[1], r => { r.Count = 5; r.Enemy = plain; r.Affix = EnemyAffixes.All[0].Id; });
		Lab.SetLevel(Game.Inventory.OnBoard, 2000);
		LabResult own = Run();
		Tell(own);
		T("waves of one's own come in turn", own.Held && own.Killed == Balance.WavesPerRound / 2 * 8, own.Killed);

		Lab.SetWaves(LabWaves.Game);
		Lab.Test();
		Pass(1);
		Lab.Remove(Game.Inventory.OnBoard.First());
		T("the board can be changed in the middle", Lab.Testing);
		Lab.SetRound(12);
		T("the round can't: that ends the test", !Lab.Testing);
		GameMode.Go(Mode.Main);
	}

	static void Searching()
	{
		Enter();
		Lab.Clear();
		Lab.SetRound(10);
		Fill(Common(1)[0], 4, 40);
		LabResult climb = Run(LabKind.Climb);
		Tell(climb);
		int last = (int)climb.Answer;
		T("how far it holds is found", !climb.Open && last >= 0 && climb.Tries > 1, $"round {last + 1} in {climb.Tries} tries");
		T("the setup is as it was", Lab.Setup.Round == 10 && Lab.Speed == 20);

		LabResult need = Run(LabKind.Strength);
		Tell(need);
		Lab.SetPower(need.Answer + 0.05);
		bool enough = Run().Held;
		Lab.SetPower(need.Answer - 0.3);
		T("the strength a round needs is found, and is about right", !need.Open && enough && !Run().Held, $"10^{need.Answer:0.00} in {need.Tries} tries");
		Lab.SetPower(0);
		GameMode.Go(Mode.Main);
	}

	static void Setups()
	{
		Enter();
		Lab.Clear();
		Lab.SetRound(150);
		Fill(Common(2)[0], 5, 33);
		Fill(Common(3)[0], 2, 12);
		LabSetup kept = Lab.Keep();
		string code = kept.ToCode();
		string wrapped = string.Join("\n", Enumerable.Range(0, code.Length / 60 + 1).Select(i => code.Substring(i * 60, Math.Min(60, code.Length - i * 60))));
		Lab.Clear();
		LabSetup back = LabSetup.FromCode(wrapped);
		T("a setup survives as a line of text", back != null && back.ToCode() == code, $"{code.Length} characters");
		Lab.Restore(back);
		T("and brings the board back", Lab.Now().ToCode() == code && Game.Inventory.OnBoard.Count() == 7);
		foreach (string junk in new[] { null, "", "hello", "GEMLAB1.", "GEMLAB1.!!!", "GEMLAB1.aGVsbG8=", code.Substring(0, code.Length / 2) }) if (LabSetup.FromCode(junk) != null) Fault("junk read as a setup");
		int results = Lab.Results.Count, setups = Lab.Kept.Count;
		GameMode.Go(Mode.Main);
		Enter();
		T("everything is still here next time", Lab.Now().ToCode() == code && Lab.Results.Count == results && Lab.Kept.Count == setups, $"{results} results, {setups} setups");
		GameMode.Go(Mode.Main);
	}

	static void OwnBoard()
	{
		Game.Wallet.Add(CurrencyKind.Gold, new ddouble(1, 12));
		foreach (IForge forge in Game.Forges.Values) foreach (ForgeNode node in forge.Nodes.ToList()) for (int i = 0; i < 5 && forge.Buy(node); i++) { }
		((Inventory)Game.Inventory).Grant(Common(2)[0], default, 30);
		Ground.AutoFill();
		// A champion with two companions of its element, in a game that has come far enough for one.
		((RunLoop)Game.Run).Load("{\"Stage\":3,\"Round\":4,\"BestRound\":1900,\"Core\":1,\"Speed\":1}");
		List<GemInstance> three = new();
		foreach (GemInstance placed in Game.Inventory.OnBoard.ToList()) Ground.Store(placed);
		List<Vector2Int> plots = Plots(400).ToList();
		Vector2Int middle = plots.First(p => plots.Count(q => q != p && TeamTable.Touch(p, q)) >= 2);
		foreach (Vector2Int plot in plots.Where(q => TeamTable.Touch(middle, q) && q != middle).Take(2).Prepend(middle))
		{
			GemInstance ruby = Game.Inventory.Grant("ruby", default, 40);
			Ground.Place(ruby, plot);
			three.Add(ruby);
		}
		Game.Wallet.Add(CurrencyKind.Valor, 50);
		T("the main game has a champion", ((Champion)Game.Champion).Name(three[0]) && Game.Forges[ForgeId.Champion].Buy(Game.Forges[ForgeId.Champion].Nodes.First(n => n.Id == "champ_might")));
		T("and a team", Game.Teams.Live.Any(t => t.Step > 0));
		Pass(5);
		Dictionary<string, string> main = Stats();
		int round = Game.Run.GlobalRound;
		Enter();
		Lab.Restore(LabCopy.Latest.Board);
		Dictionary<string, string> lab = Stats();
		T("my board is here as it stands in the main game, as strong", main.Count > 0 && Same(main, lab), $"{main.Count} gems: {string.Join(" ", main.Values.Take(2))} / {string.Join(" ", lab.Values.Take(2))}");
		T("at the round I'm on", Lab.Setup.Round == round && Lab.Setup.Mine);
		T("its champion is still the champion", Game.Champion.Gem is { OnBoard: true } it && it.Uid == three[0].Uid && !ReferenceEquals(it, three[0]));
		T("the team stands here too", Game.Teams.Live.Any(t => t.Step > 0));
		List<string> before = Stats().Values.OrderBy(v => v).ToList();
		Lab.SetRound(round + 7);
		T("upgrades are worth as much on an earlier round", Game.Run.BestRound == 1900 && before.SequenceEqual(Stats().Values.OrderBy(v => v)));
		T("a shared line doesn't say whose gems they were", LabSetup.FromCode(Lab.Now().ToCode()).Gems.All(g => g.Uid == ""));
		Lab.SetMine(false);
		T("without my upgrades it's weaker", !Same(main, Stats()));
		GameMode.Go(Mode.Main);
		T("the main game's board is still its own", Same(main.Keys.ToDictionary(k => k, k => ""), Stats().Keys.ToDictionary(k => k, k => "")));
	}

	/// <summary>The screen of a computer, which the rig's phone isn't.</summary>
	static void Monitor()
	{
		(Screen.width, Screen.height, Screen.dpi) = (1920, 1080, 96);
		Screen.safeArea = new Rect(0, 0, 1920, 1080);
		UiPrefs.Size = 115; // any change makes it look at the screen again
		UiPrefs.Size = 100;
		UiSim.Layout(App.App, new Rect(0, 0, App.Units.x, App.Units.y));
		UiSim.Layout(App.Hud.Tray, new Rect(0, 0, App.Units.x, 60));
		UiSim.Scale = Screen.width / App.Units.x;
		UiSim.Pass(App.App, 500);
	}

	static void ByHand()
	{
		foreach (bool desk in new[] { false, true })
		{
			string on = desk ? "PC" : "phone";
			App.Open(new MenuSheet());
			Button way = Buttons().First(b => UiSim.Everything(b).OfType<TextElement>().Any(t => t.text == "Test lab"));
			Tap(way);
			T($"{on}: the menu leads to the lab", GameMode.Now == Mode.Lab);
			if (desk) Monitor();
			T($"{on}: laid out for it", App.Desk == desk);
			Lab.Clear();
			App.Open(new LabGemsSheet());
			Tap("1", App.Visible.Root);
			Pass(0.5);
			GemInstance sample = Lab.Sample(GemLibrary.All.First(g => g.Tier == 1));
			GemWell well = UiSim.Everything(App.Visible.Root).OfType<GemWell>().First(w => w.Gem == sample);
			UiSim.Down(well, new Vector2(100, 30));
			UiSim.Up(App.App, new Vector2(100, 30));
			T($"{on}: a gem can be picked up in the list", App.Field.Holding == sample);
			foreach (Vector2Int plot in Plots(3)) TapTile(plot);
			T($"{on}: and put down as often as one likes", Game.Inventory.OnBoard.Count() == 3 && App.Field.Holding == sample, Game.Inventory.OnBoard.Count());
			App.Field.StopTools();
			Vector2Int free = Plots(1)[0];
			App.Close();
			Pass(0.5);
			T($"{on}: or dragged from the tray", DragStamp(sample, free));
			TapTile(free);
			T($"{on}: a tap on it opens it", App.Sheet is LabGemSheet);
			Tap("+100");
			T($"{on}: and its level goes up", Ground.GemAt(free).Level == Lab.Level + 100);
			Tap("Take off");
			T($"{on}: and off it goes", Ground.GemAt(free) == null);
			Tap("Test");
			T($"{on}: the big button tests", Lab.Testing);
			Pass(2);
			Tap("Stop");
			T($"{on}: and Stop stops", !Lab.Testing);
			Lab.Speed = 20;
			App.Hud.BigButton();
			for (int i = 0; i < 100 && Lab.Testing; i++) Pass(1);
			T($"{on}: the result comes up by itself", App.Sheet is LabResultsSheet && Says("Who did the work"));
			Look();
			Read();

			// Every button of every sheet, once each.
			LabSetup before = Lab.Now();
			Lab.Keep();
			int taps = 0;
			foreach (Func<Sheet> make in new Func<Sheet>[] { () => new LabGemsSheet(), () => new LabGemSheet(Game.Inventory.OnBoard.First()), () => new LabWavesSheet(), () => { Lab.SetWaves(LabWaves.Own); return new LabWavesSheet(); }, () => { Lab.SetWaves(LabWaves.Dummies); return new LabWavesSheet(); }, () => new LabFoeSheet(e => { }), () => new LabResultsSheet(), () => new LabSetupsSheet(), () => new MenuSheet(), () => new BestiarySheet(), () => new SettingsSheet() })
			{
				for (int i = 0; ; i++)
				{
					while (App.Cards.Dismiss()) { }
					Lab.Restore(before);
					App.Open(make());
					Pass(0.1);
					List<Button> all = Buttons(App.Sheet.Root).ToList();
					if (i >= all.Count) break;
					string what = UiSim.Texts(all[i]);
					if (what.Contains("Back to my game")) continue;
					try { Tap(all[i]); Pass(0.1); taps++; Read(); }
					catch (Exception e) { Fault($"{on}: '{what}' in {App.Sheet?.GetType().Name}: {e.Message} {e.StackTrace.Split('\n').FirstOrDefault()}"); }
				}
			}
			T($"{on}: every button answers", taps > 60, $"{taps} taps");
			while (App.Cards.Dismiss()) { }
			App.Open(new MenuSheet());
			Tap("Back to my game");
			T($"{on}: and the menu leads back", GameMode.Now == Mode.Main && Game.Lab == null);
			App.Open(new MenuSheet());
			Pass(1);
			App.Close();
		}
	}

	static bool DragStamp(GemInstance sample, Vector2Int to)
	{
		GemWell well = UiSim.Everything(App.Hud.Tray).OfType<GemWell>().FirstOrDefault(w => w.Gem == sample);
		if (well == null) return false;
		Vector2 from = new(100, 30), over = At(to);
		UiSim.Down(well, from);
		UiSim.Move(well, new Vector2(from.x, from.y + 20));
		UiSim.Move(App.App, new Vector2(over.x, over.y + 44));
		UiSim.Up(App.App, new Vector2(over.x, over.y + 44));
		return Ground.GemAt(to)?.Def == sample.Def;
	}

	/// <summary>The lab's screens on a PC, on a board that has something to show.</summary>
	static int Dump(string folder)
	{
		Directory.CreateDirectory(folder);
		UiAssets.Loader = path => path.StartsWith("Icons/") && File.Exists($"../Assets/Resources/{path}.png") ? new Texture2D { name = path } : null;
		UiAssets.Forget(); // what the first screens looked for in vain
		Pass(5);
		Ground.AutoFill();
		Enter();
		Monitor();
		Lab.Clear();
		Lab.SetRound(449);
		foreach ((string id, int count, int level) in Show) { if (GemLibrary.TryGet(id, out _)) Fill(id, count, level); }
		Lab.Keep();
		Lab.Speed = 20;
		Run();
		Lab.SetLevel(Game.Inventory.OnBoard.Take(4), 160);
		Run();
		Run(LabKind.Climb);
		void Shot(string name, Sheet sheet = null)
		{
			if (sheet != null) App.Open(sheet);
			Pass(4); // toasts go
			UiSim.Pass(App.App, 1200);
			App.Flush();
			File.WriteAllText(Path.Combine(folder, $"lab_{name}.html"), UiSim.Html(App.App));
			File.WriteAllText(Path.Combine(folder, $"lab_{name}.size"), FormattableString.Invariant($"{App.Units.x} {App.Units.y}"));
			Console.WriteLine($"  {name}");
		}
		Shot("results_climb");
		Shot("results", new LabResultsSheet(Lab.Results[1]));
		Shot("waves", new LabWavesSheet());
		Shot("setups", new LabSetupsSheet());
		Shot("gems", new LabGemsSheet());
		Shot("gem", new LabGemSheet(Game.Inventory.OnBoard.First()));
		Lab.SetWaves(LabWaves.Own);
		Lab.AddRow();
		Lab.ChangeRow(Lab.Setup.Rows[1], r => { r.Enemy = EnemyLibrary.All.First(e => e.Role == EnemyRole.Boss).Id; r.Count = 1; r.Affix = EnemyAffixes.All[1].Id; });
		Shot("waves_own", new LabWavesSheet());
		GameMode.Go(Mode.Main);
		Monitor();
		Shot("menu", new MenuSheet());
		Forget();
		return 0;
	}

	static readonly (string, int, int)[] Show = { ("opal", 3, 90), ("garnet", 3, 90), ("moonstone", 2, 90), ("ruby", 3, 120), ("sapphire", 2, 120), ("citrine", 2, 90), ("malachite", 2, 90) };

	static Dictionary<string, string> Stats() => Game.Inventory.OnBoard.ToDictionary(g => $"{g.DefId}@{g.Tile}", g => string.Join("/", new[] { StatType.Attack, StatType.AttackSpeed, StatType.Range }.Select(s => GemFactory.TowerOf(g).GetStat(s).PrettyPrint())));

	static void Tell(LabResult r) => Console.WriteLine(r == null ? "  no result" : $"  {r.Kind} {(r.Held ? "held" : "fell")} wave {r.Wave}, killed {r.Killed}, leaked {r.Leaked}, core {r.Core:P0}, {r.Seconds:0.0}s, {r.PerSecond.PrettyPrint()}/s, answer {r.Answer:0.00}{(r.Open ? "+" : "")} in {r.Tries}; {string.Join(", ", r.Gems.Take(4).Select(g => $"{g.Id} {g.Level}: {g.Damage.PrettyPrint()}"))}");

	static int Code(string[] args)
	{
		Enter();
		LabSetup setup = LabSetup.FromCode(args[1]);
		if (setup == null) { Console.WriteLine("That isn't a setup."); return 1; }
		Lab.Restore(setup);
		Lab.Speed = 20;
		Tell(Run(args.Length > 2 ? Enum.Parse<LabKind>(args[2], true) : LabKind.Test, 40000));
		Forget();
		return 0;
	}
}
