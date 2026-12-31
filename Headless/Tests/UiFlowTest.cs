// What the player does, and what the game is asked to do because of it.
using System; using System.Collections.Generic; using System.Linq;
using GemTD; using GemTD.UI; using NodeRow = GemTD.UI.NodeRow; using FakeWallet = UiFakes.Wallet; using FakeInventory = UiFakes.Inventory; using Headless; using TowerDefence.Map; using TowerDefence.Stats; using UiFakes; using UnityEngine; using Util.Maths; using UnityEngine.UIElements;

static class UiFlowTest
{
	static int bad;
	static void T(string name, bool ok, string got = null) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || got == null ? "" : ": " + got)}"); if (!ok) bad++; }
	static GameUi ui; static GameObject eye;

	/// <summary>A desktop at scale 1.35, where the test camera puts tile (x, y) at world * 40 + (300, 100) pixels from the bottom left.</summary>
	static void Boot(bool dayOne = false, bool phone = false, Action before = null, bool cards = false)
	{
		if (ui != null) World.Kill(ui.gameObject); if (eye != null) World.Kill(eye);
		PlayerPrefs.Kept.Clear();
		(Screen.width, Screen.height, Screen.dpi) = phone ? (1170, 2532, 460) : (1920, 1080, 96); Screen.safeArea = new Rect(0, 0, Screen.width, Screen.height);
		Fake.Everything(dayOne); if (!cards) { Fake.Offline.Pending = null; Fake.Daily.IsReady = false; }
		eye = new GameObject("eye"); Camera.main = eye.AddComponent<Camera>(); before?.Invoke();
		ui = GameUi.Create(); UiSim.Scale = Screen.width / ui.Units.x;
		UiSim.Layout(ui.App, new Rect(0, 0, ui.Units.x, ui.Units.y)); UiSim.Layout(ui.Hud.Tray, new Rect(8, ui.Units.y - 82, 600, 74)); UiSim.Pass(ui.App, 500);
	}
	static Vector2 At(int x, int y) => new((x * 40 + 300) / UiSim.Scale, (Screen.height - (y * 40 + 100)) / UiSim.Scale);
	static IEnumerable<Button> Buttons(VisualElement root = null) => UiSim.Everything(root ?? ui.App).OfType<Button>().Where(UiSim.CanClick);
	static bool Has(string text, VisualElement root = null) => UiSim.Texts(root ?? ui.App).Contains(text);
	static bool Tap(string text, VisualElement root = null)
	{
		Button b = Buttons(root).FirstOrDefault(x => x.text == text) ?? Buttons(root).FirstOrDefault(x => UiSim.Everything(x).OfType<TextElement>().Any(t => t.text == text)); if (b == null) { T($"there is a '{text}' to tap", false, UiSim.Texts(root ?? ui.App)); return false; }
		UiSim.Click(b); return true;
	}
	static GemWell InTray(string id) => UiSim.Everything(ui.Hud.Tray).OfType<GemWell>().FirstOrDefault(w => w.Gem?.DefId == id);
	static GemInstance Own(string id) => Game.Inventory.All.First(g => g.DefId == id);
	/// <summary>Finger on the well, up out of the tray, over to the tile. A touch carries the gem 44 above the finger.</summary>
	static void Drag(VisualElement from, Vector2 start, Vector2 to, string type = "mouse") { UiSim.Down(from, start, type); UiSim.Move(from, new Vector2(start.x, start.y - 15), type); UiSim.Move(ui.App, to, type); UiSim.Up(ui.App, to, type); }

	static int Main()
	{
		Placing(); Rocks(); Running(); NextDoor(); Levelling(); Fusing(); TwoWays(); ForgesAndRunes(); Coming(); Goals(); OnErrands(); Saves(); Refreshing(); Desk(); Looks(); Guiding(); Scenes();
		Console.WriteLine(bad == 0 ? "PASS all" : $"{bad} failed"); return bad;
	}

	/// <summary>The painted pictures: they come at the right moments, go by themselves, hold nothing up and don't stay in memory.</summary>
	static void Scenes()
	{
		Func<string, Texture2D> was = UiAssets.Loader; List<string> asked = new();
		bool logo = false; void Paint() { UiAssets.Forget(); asked.Clear(); Resources.Unloaded.Clear(); UiAssets.Loader = path => { asked.Add(path); return path.StartsWith("Splash/") || logo && path.StartsWith("Logo/") ? new Texture2D { name = path } : null; }; }
		try
		{
			Boot(before: () => { UiAssets.Forget(); UiAssets.Loader = path => null; }, cards: true); T("without pictures there is no title, and the cards come as before", !ui.Splash.Showing && ui.Cards.Name == "offline");

			Boot(before: Paint, cards: true); T("the title is up when the game opens", ui.Splash.Showing && Has("Gem Incremental", ui.Splash.Layer) && asked.Contains("Splash/title")); T("and today's news waits behind it", !ui.Cards.Showing);
			UiSim.Down(ui.Splash.Layer, new Vector2(200, 200)); T("a tap sends it off", !ui.Splash.Showing); UiSim.Pass(ui.App, 600); T("then the news comes", ui.Cards.Name == "offline"); T("and the picture leaves memory", Resources.Unloaded.Contains("Splash/title"), string.Join(", ", Resources.Unloaded));
			Boot(before: Paint, phone: true); T("upright it takes the tall picture", asked.Contains("Splash/title_p") && !asked.Contains("Splash/title"), string.Join(", ", asked));
			logo = true; Boot(before: Paint, phone: true); T("with the logo drawn, the words make way for it", asked.Contains("Logo/logo_stacked") && !Has("Gem Incremental", ui.Splash.Layer)); logo = false;
			UiSim.Pass(ui.App, 4000); T("left alone it goes by itself", !ui.Splash.Showing && ui.Splash.Layer.ClassListContains("gone"));

			Boot(before: Paint); UiSim.Key(ui.App, KeyCode.Space); T("a key sends it off and does nothing else", !ui.Splash.Showing && !Game.Run.Frozen); UiSim.Pass(ui.App, 600);
			Win(0); UiSim.Pass(ui.App, 200); ZoneDef next = ZoneLibrary.All[1]; T("a cleared zone names the next one", ui.Cards.Name == "zone0" && Has("Next: " + next.Name), UiSim.Texts(ui.Cards.Layer));
			Tap("Go to " + next.Name, ui.Cards.Layer); T("and going there shows it", ui.Splash.Showing && Has(next.Name, ui.Splash.Layer) && asked.Contains("Splash/zone_" + next.Id), string.Join(", ", asked)); T("with its picture behind the words", ui.Splash.Layer.style.backgroundImage.value.texture?.name == "Splash/zone_" + next.Id);
			UiSim.Pass(ui.App, 5000); T("then the field is back", !ui.Splash.Showing && ui.Splash.Layer.ClassListContains("gone") && !ui.Cards.Showing);

			Win(ZoneLibrary.All.Count - 1); UiSim.Pass(ui.App, 200); T("the last zone ends the world", Has("World 1 is yours") && Has("Next: " + ZoneLibrary.All[0].Name + " II") && asked.Contains("Splash/victory"), UiSim.Texts(ui.Cards.Layer));
			Tap("Go to " + ZoneLibrary.All[0].Name + " II", ui.Cards.Layer); UiSim.Pass(ui.App, 5000);
			Fake.Run.Break(); UiSim.Pass(ui.App, 200); T("a broken Core has its picture", ui.Cards.Name == "defeat" && asked.Contains("Splash/defeat") && UiSim.Everything(ui.Cards.Layer).Any(e => e.ClassListContains("card__banner")));
		}
		finally { UiAssets.Loader = was; UiAssets.Forget(); }
	}

	static void Placing()
	{
		Boot();
		Drag(InTray("jade"), new Vector2(100, 760), At(3, 6)); T("a gem dragged out of the tray lands on the tile", Fake.Log.Contains("place jade (3,6)"), string.Join(", ", Fake.Log));
		T("and leaves the tray", InTray("jade") == null); T("and its slot is counted", Has("7 of 7"));
		Fake.Log.Clear(); Drag(InTray("zircon"), new Vector2(100, 760), At(3, 9)); T("with every slot full it is refused", !Fake.Did("place") && Has("All 7 gem slots are in use."), UiSim.Texts(ui.App)); T("a refusal has a sound", Fake.Audio.Played.Contains("refuse"));
		Fake.Log.Clear(); Drag(InTray("zircon"), new Vector2(100, 760), At(5, 4)); T("onto another gem it swaps", Fake.Log.Contains("place zircon (5,4) swap"), string.Join(", ", Fake.Log)); T("and the other is back in the tray", InTray("opal") != null);
		Fake.Log.Clear(); Drag(ui.Field.Surface, At(9, 4), At(9, 5)); T("a gem on the field can be dragged to another tile", Fake.Log.Contains("place citrine (9,5)"), string.Join(", ", Fake.Log));
		Fake.Log.Clear(); Drag(ui.Field.Surface, At(9, 7), new Vector2(300, ui.Units.y - 40)); T("and into the tray to store it", Fake.Log.Contains("store moonstone"), string.Join(", ", Fake.Log));

		Boot(); Fake.Inventory.BoardSlots = 9;
		Drag(InTray("ruby"), new Vector2(100, 760), new Vector2(At(3, 6).x, At(3, 6).y + 44), "touch"); T("under a finger the gem rides above it", Fake.Log.Contains("place ruby (3,6)"), string.Join(", ", Fake.Log));
		Fake.Log.Clear(); Vector2 near = At(3, 9), path = At(3, 10); Drag(InTray("zircon"), new Vector2(100, 760), new Vector2(near.x, near.y + (path.y - near.y) * 0.7f)); T("a near miss snaps to the lit tile beside it", Fake.Log.Contains("place zircon (3,9)"), string.Join(", ", Fake.Log));
		Fake.Log.Clear(); UiSim.Down(InTray("topaz"), new Vector2(100, 760), "touch"); UiSim.Move(ui.App, new Vector2(160, 758), "touch"); UiSim.Move(ui.App, At(3, 6), "touch"); UiSim.Up(ui.App, At(3, 6), "touch"); T("a sideways pull scrolls the tray instead", !ui.Field.Dragging && Fake.Log.Count == 0);
		UiSim.Down(InTray("topaz"), new Vector2(100, 760), "mouse"); UiSim.Move(ui.App, At(9, 9), "mouse"); T("a gem is on the finger", ui.Field.Dragging); UiSim.Cancel(ui.App); T("a cancelled touch puts it back", !ui.Field.Dragging && InTray("topaz") != null && Fake.Log.Count == 0);

		UiSim.Down(InTray("topaz"), new Vector2(100, 760), "touch"); UiSim.Up(InTray("topaz"), new Vector2(101, 760), "touch"); T("a tap on a gem in the tray opens its sheet", ui.Sheet is GemSheet && Has("Topaz", ui.Sheet.Root));
		Tap("Place"); T("Place closes the sheet and waits for a tile", ui.Sheet == null && ui.Field.Holding?.DefId == "topaz" && Has("Click a lit tile for Topaz"), UiSim.Texts(ui.App));
		UiSim.Down(ui.Field.Surface, At(3, 7)); UiSim.Up(ui.Field.Surface, At(3, 7)); T("and a tap puts it there", Fake.Log.Contains("place topaz (3,7)") && ui.Field.Holding == null, string.Join(", ", Fake.Log));
		UiSim.Down(ui.Field.Surface, At(5, 7)); UiSim.Up(ui.Field.Surface, At(5, 7)); T("a tap on a gem on the field opens its sheet", ui.Sheet is GemSheet && Has("Garnet", ui.Sheet.Root)); T("with its reach drawn", ui.Field.Overlay.About?.DefId == "garnet");
		UiSim.Down(ui.Field.Surface, At(4, 10)); UiSim.Up(ui.Field.Surface, At(4, 10)); T("a tap on bare ground closes it", ui.Sheet == null && ui.Field.Overlay.About == null);
	}

	static void Rocks()
	{
		Boot(); UiSim.Click(ui.Hud.Target("rock") as Button); T("the rock tool says what to do", ui.Field.Rocks && Has("Click the path to lay a rock"));
		int before = UiSim.Repaints(ui.Field.Overlay); UiSim.Down(ui.Field.Surface, At(5, 8)); T("the new route is drawn before anything is laid", UiSim.Repaints(ui.Field.Overlay) > before && !Fake.Did("rock"));
		UiSim.Up(ui.Field.Surface, At(5, 8)); T("lifting the finger lays it", Fake.Log.Contains("rock (5,8)")); T("and the count goes down", Has("2 left"), UiSim.Texts(ui.Hud.Tray));
		UiSim.Down(ui.Field.Surface, At(2, 10)); UiSim.Up(ui.Field.Surface, At(2, 10)); T("a rock that would seal the path is refused in words", Has("That would close the only way to the Core."));
		UiSim.Down(ui.Field.Surface, At(5, 8)); UiSim.Up(ui.Field.Surface, At(5, 8)); T("a tap on a rock lifts it again", Fake.Log.Contains("unrock (5,8)"));
		UiSim.Key(ui.App, KeyCode.Escape); T("Escape puts the tool away", !ui.Field.Rocks);
	}

	static void Running()
	{
		Boot(true); Button big = (Button)ui.Hud.Target("start"); T("a new game says Start", Has("Start", big)); UiSim.Click(big); T("with no gem placed it says what's missing", !Fake.Did("start") && Has("Put a gem on the field first"));
		Fake.Inventory.All[0].OnBoard = true; Fake.Inventory.Raise(); UiSim.Click(big); T("then it starts", Fake.Did("start run")); T("and turns into Freeze", Has("Freeze", big));
		UiSim.Click(big); T("which freezes", Game.Run.Frozen && Has("Resume", big) && Has("Frozen. Move anything you like")); UiSim.Key(ui.App, KeyCode.Space); T("Space does the same as the button", !Game.Run.Frozen);
		T("day one shows one currency", UiSim.Everything(ui.Hud.Root).Count(e => e.ClassListContains("coin") && UiSim.Shown(e)) == 1); T("no speed, farm or forge buttons yet", !Buttons().Any(b => Has("Forges", b)) && ui.Hud.Target("speed").ClassListContains("gone") && ui.Hud.Target("farm").ClassListContains("gone"));
		Fake.Run.BestRound = 1; Fake.Run.Raise(); UiSim.Pass(ui.App, 1100); T("forges wake after the first round", Buttons().Any(b => Has("Forges", b)));

		Boot(); UiSim.Click((Button)ui.Hud.Target("speed")); T("speed steps up", Game.Run.Speed == 3 && Has("3x")); UiSim.Click((Button)ui.Hud.Target("speed")); T("and round to 1x", Game.Run.Speed == 1); UiSim.Key(ui.App, KeyCode.Alpha2); T("2 sets 2x", Game.Run.Speed == 2);
		UiSim.Click((Button)ui.Hud.Target("farm")); T("in the middle of a stage Push asks first", !Game.Run.Farming && Has("Click again to farm"), UiSim.Texts(ui.App)); UiSim.Click((Button)ui.Hud.Target("farm")); T("push turns to farm", Game.Run.Farming && Has("Farm")); UiSim.Click((Button)ui.Hud.Target("farm")); T("and back at once: farming has nothing to lose", !Game.Run.Farming); Fake.Run.GlobalRound = 220; Fake.Run.Raise(); UiSim.Click((Button)ui.Hud.Target("farm")); T("nor has the first round", Game.Run.Farming);
		Fake.Run.Break(); UiSim.Pass(ui.App, 200); T("defeat shows its card with ways on", ui.Cards.Name == "defeat" && Has("The Core broke") && Buttons(ui.Cards.Layer).Count() >= 3); T("a tap beside it doesn't reach the game", ui.Cards.Showing);
		Tap("Try again", ui.Cards.Layer); T("Try again starts the run", Fake.Did("start run") && !ui.Cards.Showing);
		ui.Open(new TravelSheet()); Tap("2", ui.Sheet.Root); T("travel goes to a stage already reached", Fake.Log.Contains("go to stage 1"), string.Join(", ", Fake.Log)); T("and closes behind it", ui.Sheet == null);
	}

	static void NextDoor()
	{
		Boot(); ui.Open(new PlacesSheet());
		T("the places next door are listed with their level and gift", Has("The Paper Garden", ui.Sheet.Root) && Has("Level 7", ui.Sheet.Root) && Has("+70% Gold from every kill", ui.Sheet.Root), UiSim.Texts(ui.Sheet.Root));
		T("one not met yet says from where", Has("From ", ui.Sheet.Root) && !Has("The Observatory", ui.Sheet.Root), UiSim.Texts(ui.Sheet.Root));
		Fake.Places.LevelUp(); UiSim.Pass(ui.App, 200); T("a new level is told, and shows", Has("The Paper Garden is level 8") && Has("Level 8", ui.Sheet.Root), UiSim.Texts(ui.App));
		Fake.Places.Finish(PlaceTable.All[0].Goals[1]); UiSim.Pass(ui.App, 200); T("so is a goal, with what it paid", Has("Gate Shut: "), UiSim.Texts(ui.App));
		Fake.Places.Here = PlaceTable.Get("hothouse"); Fake.Places.Raise(); UiSim.Pass(ui.App, 2700); T("a place met for the first time says what it is", Has("There's a gate to The Hothouse"), UiSim.Texts(ui.App));
		ui.Close(); UiSim.Key(ui.App, KeyCode.N); T("N opens them", ui.Sheet is PlacesSheet);
		Boot(); Fake.Board.NextDoorEmpty = true; Fake.Places.Raise(); UiSim.Pass(ui.App, 1200); T("an empty place next door is pointed out", Has("No gem stands there"), UiSim.Texts(ui.App));
		UiSim.Click(Buttons().First(b => Has("Send one", b))); UiSim.Pass(ui.App, 200); T("one click sends a gem", !Fake.Board.NextDoorEmpty && Has(" now stands in The Paper Garden") && !Has("No gem stands there"), UiSim.Texts(ui.App));
		Boot(true); UiSim.Key(ui.App, KeyCode.N); T("on day one there are none", ui.Sheet is not PlacesSheet);
	}

	static void Levelling()
	{
		Boot(); GemInstance opal = Own("opal"); ui.Open(new GemSheet(opal)); CostButton raise = UiSim.Everything(ui.Sheet.Root).OfType<CostButton>().First();
		UiSim.Click(raise); T("one level", opal.Level == 49 && Has("Raise to level 50")); T("the same button is still under the finger", raise.panel != null); T("the purse shows it at once", !Has("1.28B", ui.Hud.Root));
		Fake.Wallet.Have[CurrencyKind.Gold] = 1e8; Tap("Max"); int can = Game.Levels.Affordable(opal); UiSim.Click(raise); T("Max buys all that can be paid", can > 1 && opal.Level == 49 + can, $"{can}, {opal.Level}");
		string log = string.Join(",", Fake.Log); UiSim.Click(raise); T("then it says what's missing and spends nothing", string.Join(",", Fake.Log) == log && Has("more gold"), UiSim.Texts(ui.App));
		ui.Open(new GemSheet(Own("emerald"))); Tap("Scrap"); T("scrapping asks first", !Fake.Did("scrap") && Has("Gone for good.")); Tap("Keep"); T("and can be called off", !Has("Gone for good.") && Game.Inventory.All.Any(g => g.DefId == "emerald"));
		Tap("Scrap"); UiSim.Click(Buttons(ui.Sheet.Root).First(b => b.ClassListContains("btn--stop"))); T("then it scraps", Fake.Log.Contains("scrap emerald") && ui.Sheet == null);
		ui.Open(new GemSheet(Own("tanzanite"))); Tap("Scrap"); T("a locked gem is refused with the way out", Has("It's locked. Unlock it first") && !Has("Gone for good.", ui.Sheet.Root));
	}

	static void Fusing()
	{
		Boot(); ui.Open(new FuseSheet()); T("what can be made comes first", Has("Garnet", ui.Sheet.Root) && Has("Opal", ui.Sheet.Root));
		VisualElement box = UiSim.Everything(ui.Sheet.Root).First(e => e.ClassListContains("box") && Has("Opal", e)); Tap("Fuse", box); T("fusing from storage", Fake.Log.Contains("fuse opal"), string.Join(", ", Fake.Log)); T("confetti for it", UiSim.Everything(ui.Floaters.Layer).Any(e => e.ClassListContains("chipping") && UiSim.Shown(e)));
		VisualElement placed = UiSim.Everything(ui.Sheet.Root).FirstOrDefault(e => e.ClassListContains("box") && Has("place on the field", e)); T("a recipe that uses a placed gem says where it lands", placed != null);
		string was = UiSim.Texts(placed); int same = Fake.Log.Count; Tap("Change spot", placed); T("and the spot can be changed without fusing", UiSim.Texts(UiSim.Everything(ui.Sheet.Root).First(e => e.ClassListContains("box") && Has(was.Split('|')[0].Trim(), e))) != was && Fake.Log.Count == same);
		Tap("One away"); T("one away names the missing gem", Has("Needs one more")); Tap("How"); T("and leads to its recipe", UiSim.Everything(ui.Sheet.Root).Any(e => e.ClassListContains("tree__row")));
		GemInstance lone = Own("tanzanite"); T("a locked gem is never spent", Game.Fusion.Available().All(o => o.Slots.All(s => !s.Contains(lone))));
	}

	/// <summary>Works on whichever gem has a second recipe: the fakes' table or the real one.</summary>
	static void TwoWays()
	{
		Boot(); ((UiFakes.Run)Game.Run).BestRound = 1200; GemDef two = GemLibrary.All.First(g => g.Recipe.Length > 0 && g.AltRecipe.Length > 0); string only = two.AltRecipe.First(i => !two.Recipe.Contains(i)), usual = two.Recipe.First(i => !two.AltRecipe.Contains(i));
		VisualElement Tree() => UiSim.Everything(ui.Sheet.Root).First(e => e.ClassListContains("tree__row")).parent;
		ui.Open(new FuseSheet(two)); T("a gem with two recipes offers both", Has("With a trophy") && Has(GemLibrary.Get(usual).Name, Tree())); Tap("With a trophy"); T("and shows the second", Has(GemLibrary.Get(only).Name, Tree()), UiSim.Texts(Tree()));
		T("the trophy knows what it's used in", Recipes.UsesOf(only).Contains(two)); ui.Open(new GemSheet(Game.Inventory.Grant(only, GrantReason.Trophy))); T("on its own sheet too", Has(two.Name, UiSim.Everything(ui.Sheet.Root).First(e => e.ClassListContains("sheet__pad"))));
		foreach (string id in two.AltRecipe.Skip(1)) Game.Inventory.Grant(id, GrantReason.Quest); foreach (GemInstance g in Game.Inventory.All) if (two.AltRecipe.Contains(g.DefId)) g.Locked = false;
		T("one trophy short of it is one away", new Func<bool>(() => { GemInstance t = Game.Inventory.All.First(g => g.DefId == two.AltRecipe[0]); ((FakeInventory)Game.Inventory).Remove(t); bool ok = Recipes.OneAway().Any(m => m.Result == two && m.Missing.Id == two.AltRecipe[0]); Game.Inventory.Grant(two.AltRecipe[0], GrantReason.Trophy); return ok; })());
		foreach (string id in two.Recipe) Game.Inventory.Grant(id, GrantReason.Quest); T("ready both ways it's offered both ways", Game.Fusion.Available().Count(o => o.Result == two) == 2); ui.Open(new FuseSheet()); T("side by side", UiSim.Everything(ui.Sheet.Root).Count(e => e.ClassListContains("box") && UiSim.Everything(e).OfType<Label>().Any(l => l.ClassListContains("row__name") && l.text == two.Name)) == 2);
		T("a gem says whom it shoots first", Look.Aim(two) != null || two.Shape == AttackShape.Support);
	}

	static void ForgesAndRunes()
	{
		Boot(); UiSim.Click(Buttons().First(b => Has("Forges", b))); T("on a computer the forges open on one, with the others a click away", Has("Heavier Facets") && Buttons(ui.Sheet.Root).Count(b => b.ClassListContains("strip__item")) == 13 && !UiSim.Shown(ui.Sheet.Root.Q(null, "sheet__back")));
		NodeRow row = UiSim.Everything(ui.Sheet.Root).OfType<NodeRow>().First(); UiSim.Click(row.Q<CostButton>()); T("buying one level", Fake.Log.Contains("buy Foundry attack 1")); T("shows in the same row", row.panel != null && Has("Now +26% attack", row), UiSim.Texts(row));
		Tap("x10"); UiSim.Click(row.Q<CostButton>()); T("and ten", Fake.Log.Contains("buy Foundry attack 10"));
		Fake.Wallet.Have[CurrencyKind.Gold] = 10; Fake.Wallet.Add(CurrencyKind.Gold, 0); ui.Flush(); Fake.Log.Clear(); UiSim.Click(row.Q<CostButton>()); T("without the money it buys nothing and says so", Fake.Log.Count == 0 && Has("more gold")); T("and isn't painted as if it could", !row.Q<CostButton>().ClassListContains("btn--go"));
		ui.Open(ForgesSheet.For(ForgeId.GemCutter)); Tap("Cut"); T("cutting a gem type", Fake.Log.Any(l => l.StartsWith("buy GemCutter opal")), string.Join(", ", Fake.Log));
		ui.Open(ForgesSheet.For(ForgeId.Research)); int running = Game.Research.Running.Count; UiSim.Click(UiSim.Everything(ui.Sheet.Root).OfType<CostButton>().First(c => c.CanBuy && !Has("Attack theory", c.parent))); T("research starts", Game.Research.Running.Count == running + 1 && Fake.Did("research")); T("with the queue full the rest say so", UiSim.Everything(ui.Sheet.Root).OfType<CostButton>().All(c => !c.CanBuy));
		Fake.Now = Fake.Now.AddMinutes(60); UiSim.Pass(ui.App, 1500); T("its clock runs", Has("Ready in 1 h 14 min"), UiSim.Texts(ui.Sheet.Root)); Fake.Now = Fake.Now.AddMinutes(-60);
		ui.Open(ForgesSheet.For(ForgeId.Runeforge)); Tap("Forge"); T("a rune is forged and shown open", Fake.Did("craft") && Has("Fresh Rune") && Has("Not worn")); Tap("Set in a gem"); T("setting asks which gem", ui.Sheet is RuneWearerSheet); UiSim.Click(Buttons(ui.Sheet.Root).First(b => b.ClassListContains("cell"))); T("and sets it", Fake.Did("socket")); T("then says who wears it", Has("Worn by"));
		Tap("Take out"); T("and takes it out again", Fake.Did("unsocket")); Tap("Melt"); T("melting asks first", !Fake.Did("melt")); UiSim.Click(Buttons(ui.Sheet.Root).First(b => b.ClassListContains("btn--stop"))); T("then melts", Fake.Did("melt"));
		ui.Open(new GemSheet(Own("garnet"))); Tap("Empty"); T("an empty socket leads to the runes, for this gem", ui.Sheet is RuneforgeSheet && Has("Runes for Garnet"));
	}

	static void Coming()
	{
		Boot(cards: true); T("coming back shows the earnings first", ui.Cards.Name == "offline" && Has("412M") && Has("8 h counted of the 10 h 24 min")); UiSim.Key(ui.App, KeyCode.Escape); T("which can't be waved away unseen", ui.Cards.Name == "offline");
		Tap("Collect"); T("collected", Fake.Did("collect")); T("then today's gem", ui.Cards.Name == "daily" && Has("Beryl") && Has("Day 25 in a row")); Tap("Take it"); T("taken", Fake.Did("daily") && !ui.Cards.Showing);
		UiSim.Click((Button)ui.Hud.Target("pick")); T("the pick waits until it's asked for", ui.Cards.Name == "pick"); Tap("Choose one"); T("nothing is taken by default", !Fake.Did("pick")); Tap("Reroll, 1 left"); T("one reroll", Fake.Did("reroll") && Has("No rerolls left"));
		UiSim.Click(Buttons(ui.Cards.Layer).Where(b => b.ClassListContains("pick")).ElementAt(1)); Tap("Take Zircon"); T("the chosen gem is picked", Fake.Log.Contains("pick zircon"), string.Join(", ", Fake.Log)); T("and the next pick is dealt", ui.Cards.Name == "pick"); Tap("Decide later"); T("or left for later", !ui.Cards.Showing && Has("Pick a gem"));
		Win(2); T("a cleared zone names its trophy and what's next", Has("Sunken Desert cleared") && Has("Mirage Topaz") && Has("Next: The Hive"));
		GameEvents.RaiseZoneCleared(2); Win(3); T("one card at a time", ui.Cards.Name == "zone2"); Tap("Go to The Hive"); T("the other waited", ui.Cards.Name == "zone3"); ui.Cards.Dismiss();
		UiSim.Down(InTray("jade"), new Vector2(100, 760), "mouse"); UiSim.Move(ui.App, At(9, 9), "mouse"); Win(4); UiSim.Pass(ui.App, 300); T("none opens while a gem is on the finger", !ui.Cards.Showing); UiSim.Cancel(ui.App); UiSim.Pass(ui.App, 200); T("it opens after", ui.Cards.Name == "zone4");
	}

	/// <summary>A zone's first clear: its trophy, then the news. A zone cleared again brings no trophy.</summary>
	static void Win(int zone) { GameEvents.RaiseGemGained(new GemInstance { DefId = GemLibrary.All.First(g => g.TrophyZone == ZoneLibrary.All[zone].Id).Id }, GrantReason.Trophy); GameEvents.RaiseZoneCleared(zone); }

	static void Goals()
	{
		Boot(before: () => Fake.Daily.IsReady = true); ui.Cards.Dismiss(); ui.Open(new GoalsSheet()); T("goals show today's gem ready", Has("It's here")); Tap("Take all 2"); T("take all takes what's done and nothing else", Fake.Log.Contains("claim d1") && Fake.Log.Contains("claim d2") && !Fake.Log.Contains("claim d3")); T("and they're marked", !Has("Take all"));
		Tap("Awards"); Tap("Take"); T("an achievement is taken", Fake.Log.Contains("claim a4"));
	}

	static void OnErrands()
	{
		Boot(before: () => Fake.Run.BestRound = 320); IErrands errands = Game.Errands; T("errands are open for this player", errands != null && errands.IsOpen);
		foreach (Errand gone in errands.Away.ToList()) errands.Recall(gone);
		ui.Cards.Dismiss(); ui.Open(new GoalsSheet()); Tap("Errands"); T("three ask", errands.Offers.All(o => Has(o.Def.Title)));
		Tap("Choose"); T("choosing shows who could go", Has(errands.Free.First().Def.Name)); Tap("Send"); T("they're off", errands.Away.Count == 1 && Has("Call back"));
		Errand first = errands.Away[0]; Fake.Now += TimeSpan.FromHours(first.Def.Hours + 0.1); for (int i = 0; i < 4; i++) UiSim.Pass(ui.App, 1100); ui.Flush();
		T("back, with something to take", Has("Back") && Has("Take")); Tap("Take"); T("taken", errands.Away.Count == 0 && errands.Done == 1);
	}

	static void Saves()
	{
		Boot(); ui.Open(new SettingsSheet()); Tap("Copy save"); T("the save is copied", GUIUtility.systemCopyBuffer == "GEMTD1:abc" && Fake.Did("save"));
		Tap("Load save"); TextField paste = ui.Cards.Layer.Q<TextField>(); paste.value = "nonsense"; Tap("Replace my game"); T("a bad save is refused and the card stays", Fake.Log.Contains("import False") && ui.Cards.Name == "import"); paste.value = " GEMTD1:xyz "; Tap("Replace my game"); T("a good one goes in", Fake.Log.Contains("import True") && !ui.Cards.Showing);
		ui.Open(new SettingsSheet()); Tap("Erase everything"); Tap("Erase"); T("erasing needs the word", !Fake.Did("wipe") && ui.Cards.Name == "wipe"); ui.Cards.Layer.Q<TextField>().value = "Erase"; Tap("Erase"); T("and then does it", Fake.Did("wipe"));
		ui.Open(new SettingsSheet()); UiSim.Everything(ui.Sheet.Root).OfType<Slider>().First().value = 0.25f; T("volume follows the slider", Math.Abs(Fake.Audio.MusicVolume - 0.25f) < 0.01 && Has("25%"));
		Tap("Scientific"); T("numbers change style everywhere at once", Has("1.28e9", ui.Hud.Root), UiSim.Texts(ui.Hud.Root)); Tap("Calm"); T("calm reaches the style sheet", ui.App.ClassListContains("calm"));
	}

	static void Refreshing()
	{
		Boot(); ui.Open(ForgesSheet.For(ForgeId.Foundry)); NodeRow row = UiSim.Everything(ui.Sheet.Root).OfType<NodeRow>().First(); VisualElement gem = InTray("jade");
		for (int i = 0; i < 500; i++) Fake.Wallet.Add(CurrencyKind.Gold, 1e7); T("money doesn't redraw by itself", Has("1.28B", ui.Hud.Root)); UiSim.Pass(ui.App, 100); T("but within a tenth of a second", Has("6.28B", ui.Hud.Root), UiSim.Texts(ui.Hud.Root)); T("and nothing was rebuilt for it", row.panel != null && InTray("jade") == gem);
		// Systems replaced after the interface was made, as a boot in another order or a loaded save would.
		FakeWallet other = new(); other.Have[CurrencyKind.Gold] = 777; Game.Wallet = other; UiSim.Pass(ui.App, 1100); T("a replaced system is picked up", Has("777", ui.Hud.Root)); other.Add(CurrencyKind.Gold, 1); UiSim.Pass(ui.App, 100); T("and listened to", Has("778", ui.Hud.Root));
		GameEvents.Clear(); Game.Wallet = new FakeWallet(); UiSim.Pass(ui.App, 1100); Win(1); T("and events cleared by a reset are heard again", ui.Cards.Name == "zone1");
		for (int i = 0; i < 9; i++) GameEvents.RaiseHitLanded(null, null, 1000, i == 5, new Vector3(3, 0, 3)); GameEvents.RaiseHitLanded(null, null, 0, false, new Vector3(9, 0, 9)); T("hits on one spot add up, and nothing says nothing", ui.Floaters.Showing == 1 && UiSim.Everything(ui.Floaters.Layer).OfType<Label>().Any(l => l.text == Fmt.Num(9000) && l.ClassListContains("num--crit"))); for (int i = 0; i < 200; i++) GameEvents.RaiseHitLanded(null, null, 1000, i % 9 == 0, new Vector3(i % 14, 0, i % 9)); T("damage numbers come from a pool", ui.Floaters.Showing == 24); UiSim.Pass(ui.App, 1500); T("and go", ui.Floaters.Showing == 0);
		UiPrefs.Numbers = DamageNumbers.Off; GameEvents.RaiseHitLanded(null, null, 1000, true, default); T("or stay off", ui.Floaters.Showing == 0);
		UiPrefs.Calm = true; ui.Floaters.Confetti(new Vector2(100, 100)); T("calm has no confetti", !UiSim.Everything(ui.Floaters.Layer).Any(e => e.ClassListContains("chipping") && UiSim.Shown(e))); UiPrefs.Calm = false;
		GemInstance[] many = Enumerable.Range(0, 12).Select(_ => Game.Inventory.Grant("ruby", GrantReason.Quest)).ToArray(); UiSim.Pass(ui.App, 200); T("gems beyond storage are said to be waiting", Has("Storage is full")); ui.Cards.Dismiss(); ui.Open(new GemsSheet()); T("and listed", Has("waiting for room"));
	}

	/// <summary>What only a computer's screen has: the overview, the panel that's never empty, and words for the mouse to rest on.</summary>
	static void Desk()
	{
		void Hover(VisualElement e) { UiSim.Send(e, new PointerEnterEvent()); UiSim.Pass(ui.App, 300); }
		Boot(); T("nothing asked for, the panel shows a forge", ui.Sheet == null && ui.Rest is ForgeSheet && Has("Heavier Facets", ui.Rest.Root)); T("whose buttons work", new Func<bool>(() => { UiSim.Click(UiSim.Everything(ui.Rest.Root).OfType<CostButton>().First()); return Fake.Log.Any(l => l.StartsWith("buy Foundry attack")); })());
		UiSim.Click(Buttons(ui.Rest.Root).Where(b => b.ClassListContains("strip__item")).ElementAt(4)); T("the row leads to another forge", ui.Sheet is ForgeSheet && ui.Visible == ui.Sheet && Has("Treasury", ui.Sheet.Root), UiSim.Texts(ui.Sheet.Root));
		ui.Open(new GemSheet(Own("opal"))); T("a gem's sheet takes the panel", UiSim.Everything(ui.App).Count(e => e.ClassListContains("sheet") && UiSim.Shown(e)) == 1 && Has("Opal", ui.Sheet.Root)); ui.Close(); UiSim.Pass(ui.App, 300); T("and gives it back", ui.Rest is ForgeSheet && Has("Treasury", ui.Rest.Root) && UiSim.Shown(ui.Rest.Root));
		T("the overview has the purse, what's coming, today and the machines", Has("Coming up", ui.Side.Root) && Has("Two Become One", ui.Side.Root) && Has("14.2K", ui.Side.Root) && UiSim.Everything(ui.Side.Root).Count(e => e.ClassListContains("foe")) == 5, UiSim.Texts(ui.Side.Root));
		int was = Fake.Run.GlobalRound; Fake.Board.SkyGap = 1;
		Fake.Run.GlobalRound = Enumerable.Range(0, 400).First(g => WaveComposer.LeadOf(g, 1).Flying); UiSim.Pass(ui.App, 1100);
		T("flyers on the way that few gems reach are pointed out", Has("Few gems reach the flyers", ui.Side.Root));
		Tap("Few gems reach the flyers", ui.Side.Root); UiSim.Pass(ui.App, 1100); T("and one tap covers their road", Fake.Board.SkyGap == 0 && !Has("Few gems reach the flyers", ui.Side.Root));
		Fake.Run.GlobalRound = was; UiSim.Pass(ui.App, 1100);
		Side.Dealt = () => new[] { (Own("opal"), (ddouble)3e9), (Own("garnet"), (ddouble)1e9), (null, (ddouble)5e9) }; UiSim.Pass(ui.App, 1100); T("and who does the damage", Has("75%", ui.Side.Root) && Has("25%", ui.Side.Root), UiSim.Texts(ui.Side.Root)); Side.Dealt = () => Array.Empty<(GemInstance, ddouble)>();
		Tap("Two Become One", ui.Side.Root); T("a finished goal is taken there", Fake.Log.Any(l => l.StartsWith("claim d")), string.Join(", ", Fake.Log));
		Hover(InTray("jade")); T("the mouse on a gem says what it is", ui.Tips.Showing && Has("Jade, level 21", ui.Tips.Box), UiSim.Texts(ui.Tips.Box)); UiSim.Send(InTray("jade"), new PointerLeaveEvent()); T("until it leaves", !ui.Tips.Showing);
		UiSim.Move(ui.Field.Surface, At(5, 7), "mouse"); T("on the field too", ui.Tips.Showing && Has("Garnet, level 46", ui.Tips.Box), UiSim.Texts(ui.Tips.Box)); UiSim.Move(ui.Field.Surface, At(4, 10), "mouse"); T("and not over bare ground", !ui.Tips.Showing);
		UiSim.Key(ui.App, KeyCode.C); T("C opens the collection over the field", ui.Sheet is CollectionSheet && ui.Sheet.Root.ClassListContains("sheet--broad")); UiSim.Key(ui.App, KeyCode.Escape); T("Escape closes it", ui.Sheet == null && UiSim.Shown(ui.Rest.Root));
		(Screen.width, Screen.height, Screen.dpi) = (1170, 2532, 460); UiSim.Layout(ui.App, new Rect(0, 0, 407, 880)); UiSim.Pass(ui.App, 200); T("in a tall window it's the phone's arrangement again", !ui.Desk && ui.Rest == null && !UiSim.Shown(ui.Side.Root) && ui.App.Q(null, "sheet") == null && UiSim.Shown(ui.Hud.Target("speed")), $"{ui.Desk} {ui.Rest} {ui.App.Q(null, "sheet") != null} {UiSim.Path(ui.Hud.Target("speed"))} {ui.Hud.Target("speed").ClassListContains("gone")}");
		(Screen.width, Screen.height, Screen.dpi) = (1920, 1080, 96); UiSim.Layout(ui.App, new Rect(0, 0, 1600, 900)); T("and back", ui.Desk && ui.Rest != null && UiSim.Shown(ui.Side.Root));
	}

	static void Looks()
	{
		Boot(phone: true); T("a phone upright", ui.Tall && ui.App.ClassListContains("tall") && ui.Units.x > 359 && ui.Units.x < 431, ui.Units.x.ToString());
		ui.Open(new FuseSheet()); T("a sheet takes the tray's place", !ui.Hud.Tray.visible); ui.Close(); T("and gives it back", ui.Hud.Tray.visible);
		(Screen.width, Screen.height) = (2532, 1170); Screen.safeArea = new Rect(132, 63, 2268, 1107); UiSim.Layout(ui.App, new Rect(0, 0, 900, 416)); T("turned on its side", !ui.Tall && ui.Low && ui.App.ClassListContains("short") && !ui.App.ClassListContains("tall")); T("clear of the notch", ui.Safe.Left > 40 && ui.Safe.Bottom > 15);
		Boot(); T("a monitor is laid out 900 high", ui.Desk && Math.Abs(ui.Units.y - 900) < 1); ui.Open(new FuseSheet()); T("where a sheet docks beside the tray", ui.Hud.Tray.visible); UiPrefs.Size = 130; T("size can be raised", ui.Units.y < 700, ui.Units.y.ToString()); UiPrefs.Size = 100;
		Button fuse = Buttons().First(b => b.ClassListContains("bar__item") && Has("Fuse", b)); T("the open tab is lit", fuse.ClassListContains("bar__item--on")); UiSim.Click(fuse); T("a second tap closes it", ui.Sheet == null); UiSim.Pass(ui.App, 400); T("but it stays in the panel, the only one there", ui.Rest is FuseSheet && UiSim.Everything(ui.App).Count(e => e.ClassListContains("sheet")) == 1);
		UiSim.Key(ui.App, KeyCode.Escape); T("Escape opens the menu", ui.Sheet is MenuSheet); UiSim.Key(ui.App, KeyCode.Escape); T("and closes it", ui.Sheet == null);
	}

	static void Guiding()
	{
		Boot(true); UiSim.Pass(ui.App, 200); T("the guide says the first step", Has("A Gem on the Board", ui.Guide.Layer)); GemWell first = InTray("ruby"); UiSim.Layout(first, new Rect(30, 700, 56, 56)); UiSim.Pass(ui.App, 200);
		VisualElement ring = ui.Guide.Layer.Q(null, "guide__ring"); T("and rings the gem it means", UiSim.Shown(ring) && ring.style.left.value.value == 24, ring.style.left.ToString()); Tap("Later"); T("it can be tucked away", !Has("A Gem on the Board", ui.Guide.Layer) && Has("What next?")); Tap("What next?"); T("and asked back", Has("A Gem on the Board", ui.Guide.Layer));
		Fake.Quests.Journey.Progress = 1; Fake.Quests.Raise(); UiSim.Pass(ui.App, 200); Tap("Take", ui.Guide.Layer); T("the reward is taken there", Fake.Log.Contains("claim journey_place"));
		Fake.Quests.Journey = new Goal { Id = "journey_foundry", Title = "Hot Metal", Description = "Buy an upgrade at the Foundry.", Target = 1 }; Fake.Quests.Raise(); UiSim.Pass(ui.App, 200); T("a step about a sleeping part wakes it", Buttons().Any(b => Has("Forges", b)));
		ui.Open(new ForgesSheet()); T("the guide keeps out of an open sheet", !Has("Hot Metal", ui.Guide.Layer)); ui.Close(); Fake.Quests.Journey = null; Fake.Quests.Raise(); UiSim.Pass(ui.App, 200); T("and is gone when the journey is over", !UiSim.Everything(ui.Guide.Layer).OfType<Label>().Any(UiSim.Shown));
	}
}
