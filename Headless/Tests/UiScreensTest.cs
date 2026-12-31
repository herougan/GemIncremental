// Opens every screen in every arrangement, with everything there and with each system missing, and taps
// everything that can be tapped. With "dump <folder>" it writes the screens out as HTML instead, for
// Docs/ui/tools/shoot_unity.py to photograph.
using System; using System.Collections.Generic; using System.IO; using System.Linq;
using GemTD; using GemTD.UI; using Headless; using TowerDefence.Stats; using UiFakes; using UnityEngine; using UnityEngine.UIElements;

static class UiScreensTest
{
	static int bad;
	static void T(string name, bool ok, string more = "") { if (!ok || more == "say") Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name} {(ok ? "" : more)}"); if (!ok) bad++; }

	static readonly (string name, int w, int h, float dpi)[] Shapes = { ("phone", 1170, 2532, 460), ("landscape", 2532, 1170, 460), ("desktop", 1920, 1080, 96) };
	/// <summary>More screens the computer's layout must fit, or fold up for: photographed on a few pages only.</summary>
	static readonly (string name, int w, int h, float dpi)[] Others = { ("laptop", 1366, 768, 112), ("small", 1280, 720, 96), ("old", 1024, 768, 96), ("ultrawide", 3440, 1440, 110), ("deck", 1280, 800, 215), ("tablet", 2360, 1640, 264), ("upright", 1640, 2360, 264) };
	static readonly Dictionary<string, Action> Screens = new()
	{
		["hud"] = () => { }, ["gems"] = () => Ui.Open(new GemsSheet()), ["gem"] = () => Ui.Open(new GemSheet(Game.Inventory?.All.FirstOrDefault() ?? new GemInstance { DefId = "opal" })), ["gem_stored"] = () => Ui.Open(new GemSheet(Game.Inventory?.All.LastOrDefault() ?? new GemInstance { DefId = "ruby" })),
		["fuse"] = () => Ui.Open(new FuseSheet()), ["fuse_away"] = () => { Ui.Open(new FuseSheet()); Tap("One away"); }, ["fuse_tree"] = () => Ui.Open(new FuseSheet(GemLibrary.Get("frostfire"))),
		["forges"] = () => Ui.Open(new ForgesSheet()), ["foundry"] = () => Ui.Open(ForgesSheet.For(ForgeId.Foundry)), ["attunement"] = () => Ui.Open(ForgesSheet.For(ForgeId.Attunement)), ["architect"] = () => Ui.Open(ForgesSheet.For(ForgeId.Architect)), ["cutter"] = () => Ui.Open(ForgesSheet.For(ForgeId.GemCutter)), ["treasury"] = () => Ui.Open(ForgesSheet.For(ForgeId.Treasury)), ["runeforge"] = () => Ui.Open(ForgesSheet.For(ForgeId.Runeforge)), ["rune_upgrades"] = () => { Ui.Open(ForgesSheet.For(ForgeId.Runeforge)); Tap("Upgrades"); }, ["rune_open"] = () => { if (Game.Runeforge != null) Ui.Open(new RuneforgeSheet(null, Game.Runeforge.Runes.FirstOrDefault())); }, ["rune_gem"] = () => { if (Game.Runeforge != null) Ui.Open(new RuneforgeSheet(Game.Inventory?.All[0], Game.Runeforge.Runes.LastOrDefault())); }, ["rune_wearer"] = () => { if (Game.Runeforge != null) Ui.Open(new RuneWearerSheet(Game.Runeforge.Runes.Last())); }, ["research"] = () => Ui.Open(ForgesSheet.For(ForgeId.Research)), ["sanctum"] = () => Ui.Open(ForgesSheet.For(ForgeId.Sanctum)), ["works"] = () => Ui.Open(ForgesSheet.For(ForgeId.Works)),
		["champion_choose"] = () => Ui.Open(ForgesSheet.For(ForgeId.Champion)), ["champion"] = () => { Game.Champion?.Name(Game.Inventory?.All.FirstOrDefault()); Ui.Open(ForgesSheet.For(ForgeId.Champion)); }, ["starchart"] = () => { Game.StarChart?.Follow(TowerDefence.Stats.ElementType.Fire); Ui.Open(ForgesSheet.For(ForgeId.StarChart)); }, ["crucible"] = () => Ui.Open(ForgesSheet.For(ForgeId.Crucible)), ["dawn"] = () => Ui.Open(ForgesSheet.For(ForgeId.Dawn)),
		["goals"] = () => Ui.Open(new GoalsSheet()), ["goals_week"] = () => Ui.Open(new GoalsSheet(1)), ["achievements"] = () => Ui.Open(new GoalsSheet(2)), ["errands"] = () => { Fake.Run.BestRound = 320; if (Game.Errands?.Offers.FirstOrDefault() is Errand first) Game.Errands.Send(first, Game.Errands.Best(first)); Ui.Open(new GoalsSheet(3)); },
		["menu"] = () => Ui.Open(new MenuSheet()), ["travel"] = () => Ui.Open(new TravelSheet()), ["places"] = () => Ui.Open(new PlacesSheet()), ["teams"] = () => Ui.Open(new TeamsSheet()), ["collection"] = () => Ui.Open(new CollectionSheet()), ["bestiary"] = () => Ui.Open(new BestiarySheet()), ["settings"] = () => Ui.Open(new SettingsSheet()),
		["card_offline"] = () => Ui.Cards.Welcome(), ["card_daily"] = () => Ui.Cards.ShowDaily(), ["card_pick"] = () => Ui.Cards.Pick(), ["card_zone"] = () => Ui.Cards.ZoneCleared(2), ["card_defeat"] = () => { if (Fake.Run != null && Game.Run != null) Fake.Run.Break(); else Ui.Cards.Defeated(); }, ["card_wipe"] = () => Ui.Cards.Wipe(), ["card_import"] = () => Ui.Cards.Import(),
	};

	static GameUi Ui;
	static GameObject eye;

	static void Boot((string name, int w, int h, float dpi) shape, Action after = null, bool dayOne = false, Action before = null)
	{
		if (Ui != null) World.Kill(Ui.gameObject);
		if (eye != null) World.Kill(eye);
		PlayerPrefs.Kept.Clear();
		Screen.width = shape.w; Screen.height = shape.h; Screen.dpi = shape.dpi;
		Screen.safeArea = shape.name == "phone" ? new Rect(0, 102, shape.w, shape.h - 102 - 141) : shape.name == "landscape" ? new Rect(132, 63, shape.w - 264, shape.h - 63) : new Rect(0, 0, shape.w, shape.h);
		Fake.Everything(dayOne);
		eye = new GameObject("eye"); Camera.main = eye.AddComponent<Camera>();
		before?.Invoke();
		Ui = GameUi.Create();
		UiSim.Scale = Screen.width / Ui.Units.x;
		UiSim.Layout(Ui.App, new Rect(0, 0, Ui.Units.x, Ui.Units.y));
		UiSim.Pass(Ui.App, 150);
		after?.Invoke();
		Ui.Flush();
		UiSim.Pass(Ui.App, 100);
	}

	static List<Button> Buttons() => UiSim.Everything(Ui.App).OfType<Button>().Where(UiSim.CanClick).Where(b => !Ui.Cards.Showing || Ui.Cards.Layer.Contains(b)).ToList();
	static void Tap(string text) { Button b = Buttons().FirstOrDefault(x => x.text == text); if (b != null) UiSim.Click(b); }
	static string Say(VisualElement e) => string.Join(" ", e is TextElement t && t.text != "" ? new[] { t.text } : UiSim.Everything(e).OfType<TextElement>().Select(x => x.text).Where(x => x != "").Take(3));

	static readonly (string, Action)[] Without =
	{
		("everything there", () => { }), ("no wallet", () => Game.Wallet = null), ("no inventory", () => Game.Inventory = null), ("no levels", () => Game.Levels = null), ("no fusion", () => Game.Fusion = null), ("no board", () => Game.Board = null), ("no run", () => Game.Run = null),
		("no mulligan", () => Game.Mulligan = null), ("no forges", () => { Game.Forges.Clear(); Game.Runeforge = null; Game.Research = null; Game.GemCutter = null; }), ("no special forges", () => { Game.Runeforge = null; Game.Research = null; Game.GemCutter = null; }), ("no quests", () => Game.Quests = null), ("no achievements", () => Game.Achievements = null),
		("no daily", () => Game.Daily = null), ("no offline", () => Game.Offline = null), ("no compendium", () => Game.Compendium = null), ("no save", () => Game.Save = null), ("no places", () => Game.Places = null), ("no teams", () => Game.Teams = null), ("no audio", () => Game.Audio = null), ("no camera", () => Camera.main = null), ("nothing at all", () => { GameEvents.Clear(); Game.Reset(); }),
	};

	static int Main(string[] args)
	{
		if (args.Length > 1 && args[0] == "dump") return Dump(args[1]);
		int taps = 0, screens = 0;
		foreach (var shape in Shapes)
		{
			foreach (var (lack, remove) in Without)
			{
				if (shape.name != "phone" && lack != "everything there" && lack != "nothing at all") continue;
				foreach (var (name, open) in Screens)
				{
					string where = $"{shape.name}, {lack}, {name}";
					try { Boot(shape, open, false, remove); screens++; } catch (Exception e) { T(where + " opens", false, e.GetType().Name + ": " + e.Message + e.StackTrace.Split('\n').FirstOrDefault()); continue; }
					bool wantsSheet = Ui.Sheet != null;
					T(where + " shows something", !wantsSheet || UiSim.Texts(Ui.Sheet.Root).Length > 5, "an empty sheet");
					if (wantsSheet) T(where + " can be closed", Buttons().Any(b => b.ClassListContains("sheet__close")), "no close button");
					// Every button once, each from a fresh start: the first tap often changes what the others mean.
					int count = Buttons().Count; int step = lack == "everything there" ? 1 : 3;
					for (int i = 0; i < count; i += step)
					{
						string what = "";
						try
						{
							if (i > 0) Boot(shape, open, false, remove);
							List<Button> now = Buttons(); if (i >= now.Count) break;
							what = Say(now[i]); UiSim.Click(now[i]); UiSim.Pass(Ui.App, 300); taps++;
						}
						catch (Exception e) { T($"{where}: tap '{what}' ({i})", false, e.GetType().Name + ": " + e.Message + e.StackTrace.Split('\n').FirstOrDefault()); }
					}
				}
			}
		}
		T($"{screens} openings and {taps} single taps without an exception", bad == 0, "say");

		// A child with the phone: ten thousand taps, wherever they land.
		System.Random random = new(5);
		foreach (var shape in Shapes)
		{
			Boot(shape);
			string last = "";
			try
			{
				for (int i = 0; i < 3500; i++)
				{
					if (i % 97 == 0) { Fake.Wallet.Add(CurrencyKind.Gold, 1e9); Fake.Wallet.Add(CurrencyKind.Dust, 5000); Fake.Wallet.Add(CurrencyKind.Prism, 20); Fake.Mulligan.PendingPicks = 2; }
					if (i % 311 == 0) Fake.Run.Break();
					List<Button> all = Buttons(); if (all.Count == 0) { UiSim.Pass(Ui.App, 400); continue; }
					Button b = all[random.Next(all.Count)]; last = Say(b); UiSim.Click(b);
					if (random.Next(4) == 0) UiSim.Pass(Ui.App, 200);
					if (random.Next(6) == 0) { Vector2 p = new((float)random.NextDouble() * Ui.Units.x, (float)random.NextDouble() * Ui.Units.y); UiSim.Down(Ui.Field.Surface, p); UiSim.Move(Ui.Field.Surface, new Vector2(p.x + random.Next(-90, 90), p.y + random.Next(-90, 90))); UiSim.Up(Ui.Field.Surface, p); }
				}
				T($"random tapping, {shape.name}", true, "say");
			}
			catch (Exception e) { T($"random tapping, {shape.name}, at '{last}'", false, e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
		}
		Console.WriteLine(bad == 0 ? "PASS all" : $"{bad} failed");
		return Math.Min(bad, 100);
	}

	static int Dump(string folder)
	{
		(string Id, double Share)[] work = { ("opal", 5.2e9), ("garnet", 3.9e9), ("moonstone", 2.1e9), ("citrine", 1.6e9), ("malachite", 0.7e9) };
		Side.Dealt = () => work.Select(w => (Game.Inventory?.All.FirstOrDefault(g => g.DefId == w.Id), (Util.Maths.ddouble)w.Share));
		Directory.CreateDirectory(folder);
		GemTD.UI.UiAssets.Loader = path => path.StartsWith("Icons/") && File.Exists($"../Assets/Resources/{path}.png") ? new Texture2D { name = path } : null;
		// Second time round, the browser's own layout of the first pictures is here: what's placed by measuring gets measured.
		void Write(string name)
		{
			string rects = Path.Combine(folder, name + ".rects");
			if (File.Exists(rects))
			{
				List<VisualElement> all = UiSim.Everything(Ui.App).Prepend(Ui.App).ToList(); string[] lines = File.ReadAllLines(rects);
				for (int i = 0; i < Math.Min(all.Count, lines.Length); i++) { float[] r = lines[i].Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); if (all[i] != Ui.App) UiSim.Layout(all[i], new Rect(r[0], r[1], r[2], r[3])); }
				UiSim.Pass(Ui.App, 200);
				Console.WriteLine($"{name}: field shows in {GameUi.FieldViewport.x:0.00} {GameUi.FieldViewport.y:0.00} {GameUi.FieldViewport.width:0.00} x {GameUi.FieldViewport.height:0.00}");
			}
			File.WriteAllText(Path.Combine(folder, name + ".html"), UiSim.Html(Ui.App));
			File.WriteAllText(Path.Combine(folder, name + ".size"), FormattableString.Invariant($"{Ui.Units.x} {Ui.Units.y}"));
		}
		void Quiet() { Fake.Offline.Pending = null; Fake.Daily.IsReady = false; }
		foreach (var shape in Shapes)
		{
			foreach (var (name, open) in Screens)
			{
				if (shape.name == "landscape" && !new[] { "hud", "gem", "fuse", "foundry", "goals", "card_pick", "cutter", "card_daily", "card_defeat", "card_zone", "card_offline", "card_wipe", "menu", "forges" }.Contains(name)) continue;
				Boot(shape, () => { open(); Give(); }, false, name.StartsWith("card_") ? null : Quiet);
				UiSim.Pass(Ui.App, shape.name == "desktop" && !name.StartsWith("card_") ? 1200 : 400); Write($"{shape.name}_{name}");
			}
		}
		foreach (var shape in Others)
		{
			foreach (string name in new[] { "hud", "gem", "collection", "card_pick" })
			{
				Boot(shape, () => { Screens[name](); Give(); }, false, name.StartsWith("card_") ? null : Quiet);
				UiSim.Pass(Ui.App, 1200); Write($"{shape.name}_{name}");
			}
		}
		Boot(Shapes[0], Give, true, Quiet); UiSim.Pass(Ui.App, 400); Write("phone_day_one");
		Boot(Shapes[0], () => { Give(); Ui.Hud.BigButton(); }, false, Quiet); Write("phone_frozen");
		Boot(Shapes[2], () => { Give(); Ui.Field.ToggleRocks(); Ui.Field.Overlay.Trial(new Vector2Int(5, 8)); }, false, Quiet); Write("desktop_rocks");
		Boot(Shapes[2], () => { Give(); Ui.Field.Hold(Game.Inventory.All.Last()); for (int i = 0; i < 5; i++) GameEvents.RaiseHitLanded(null, null, 1.8e6 * (i + 1), i == 2, new Vector3(3 + i * 2, 0, 3 + i)); }, false, Quiet); Write("desktop_placing");
		return 0;
	}

	/// <summary>The painter needs sizes; the browser does the real layout.</summary>
	static void Give() { foreach (GemGlyph g in UiSim.Everything(Ui.App).OfType<GemGlyph>()) UiSim.Layout(g, new Rect(0, 0, 100, 100)); }
}
