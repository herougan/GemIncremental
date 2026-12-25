// The whole game played from a controller, with nothing touched.
using System; using System.Collections.Generic; using System.Linq;
using GemTD; using GemTD.UI; using Headless; using UiFakes; using UnityEngine; using UnityEngine.UIElements;

static class UiPadTest
{
	static int bad;
	static void T(string name, bool ok, string got = null) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(ok || got == null ? "" : ": " + got)}"); if (!ok) bad++; }
	static GameUi ui; static GameObject eye; static PadState held;

	static void Boot(bool cards = false)
	{
		if (ui != null) World.Kill(ui.gameObject); if (eye != null) World.Kill(eye);
		PlayerPrefs.Kept.Clear(); held = default; Pad.Read = () => held;
		(Screen.width, Screen.height, Screen.dpi) = (1920, 1080, 96); Screen.safeArea = new Rect(0, 0, 1920, 1080);
		Fake.Everything(false); if (!cards) { Fake.Offline.Pending = null; Fake.Daily.IsReady = false; }
		eye = new GameObject("eye"); Camera.main = eye.AddComponent<Camera>();
		ui = GameUi.Create(); UiSim.Scale = Screen.width / ui.Units.x;
		UiSim.Layout(ui.App, new Rect(0, 0, ui.Units.x, ui.Units.y)); UiSim.Pass(ui.App, 500); Frame();
	}
	static void Frame() => ui.Pad.Tick(0.02f);
	/// <summary>Pressed for a frame, let go for a frame.</summary>
	static void Press(PadState what) { held = what; Frame(); held = default; Frame(); UiSim.Pass(ui.App, 100); }
	static readonly PadState A = new() { Confirm = true }, B = new() { Back = true }, X = new() { Grab = true }, Y = new() { Rocks = true };
	static PadState Dir(int x, int y) => new() { Move = new Vector2(x, y) };
	static VisualElement On => UiSim.Everything(ui.App).FirstOrDefault(e => e.ClassListContains("pad"));
	static string Hint => ui.Pad.Hint.text;
	static void Go(Vector2Int to)
	{
		for (int i = 0; i < 60 && ui.Field.Overlay.Cursor is Vector2Int at && at != to; i++) Press(at.x != to.x ? Dir(Math.Sign(to.x - at.x), 0) : Dir(0, Math.Sign(to.y - at.y)));
	}

	static int Main()
	{
		Boot(); T("nothing shows until a controller is used", !ui.Pad.InUse && ui.Field.Overlay.Cursor == null && ui.Pad.Hint.ClassListContains("gone"));
		Press(A); T("the first press only takes over", ui.Pad.InUse && ui.Sheet == null && !ui.Pad.Hint.ClassListContains("gone"));
		GemInstance first = Game.Inventory.OnBoard.First(); T("the cursor starts on a gem", ui.Field.Overlay.Cursor == first.Tile, $"{ui.Field.Overlay.Cursor}");

		Vector2Int from = ui.Field.Overlay.Cursor.Value; Press(Dir(1, 0)); T("right is one tile right", ui.Field.Overlay.Cursor == from + Vector2Int.right, $"{ui.Field.Overlay.Cursor}");
		Press(Dir(0, 1)); T("up is one tile up", ui.Field.Overlay.Cursor == from + Vector2Int.right + Vector2Int.up, $"{ui.Field.Overlay.Cursor}");
		Go(new Vector2Int(0, from.y)); held = Dir(1, 0); for (int i = 0; i < 40; i++) Frame(); held = default; Frame(); int ran = ui.Field.Overlay.Cursor.Value.x; T("held, it runs on after a moment", ran is >= 4 and <= 7, $"{ran}");
		for (int i = 0; i < 60; i++) Press(Dir(-1, 0)); T("and stops at the edge", ui.Field.Overlay.Cursor.Value.x == 0);

		Go(first.Tile); T("on a gem the line says what the buttons do", Hint.Contains("Look") && Hint.Contains("Pick up"), Hint);
		Press(A); T("A looks at the gem", ui.Sheet is GemSheet && On != null, On == null ? "nothing focused" : UiSim.Path(On)); T("and the cursor waits", ui.Field.Overlay.Cursor == null);
		Press(B); T("B goes back out", !(ui.Sheet is GemSheet)); while (ui.Sheet != null) Press(B); T("to the same tile", ui.Field.Overlay.Cursor == first.Tile);

		Press(X); T("X picks the gem up", ui.Field.Holding == first && Hint.Contains("Put down"), Hint); Press(B); T("B puts it back", ui.Field.Holding == null && ui.Sheet == null);
		Vector2Int free = default; bool any = false; for (int y = 0; y < Game.Board.Map.Height && !any; y++) for (int x = 0; x < Game.Board.Map.Width && !any; x++) if (Game.Board.WhyNotPlace(first, new Vector2Int(x, y)) == null) { free = new Vector2Int(x, y); any = true; }
		Press(X); Go(free); Press(A); T("A sets it down somewhere else", ui.Field.Holding == null && first.Tile == free, $"{first.Tile} for {free}, {string.Join("; ", Fake.Log.TakeLast(3))}");

		Press(Y); T("Y takes out the rocks", ui.Field.Rocks && Hint.Contains("Lay or lift"), Hint); Go(new Vector2Int(5, 8)); Press(A); T("A lays one", Fake.Log.Contains("rock (5,8)"), string.Join("; ", Fake.Log.TakeLast(3)));
		Press(B); T("B puts them away", !ui.Field.Rocks);

		bool frozen = Game.Run.Frozen; Press(new PadState { Freeze = true }); T("the left trigger is the big button", Game.Run.Frozen != frozen || Fake.Did("start run"));

		Press(new PadState { Later = true }); T("R opens the first page", ui.Sheet is GemsSheet && On != null); Press(new PadState { Later = true }); T("then the next", ui.Sheet is FuseSheet);
		Press(new PadState { Earlier = true }); Press(new PadState { Earlier = true }); T("L goes the other way, and round", ui.Sheet is GoalsSheet);
		Press(new PadState { Menu = true }); T("+ opens the menu", ui.Sheet is MenuSheet);

		// Three buttons laid out by hand: the test's panel has no layout of its own.
		Press(new PadState { Earlier = true }); while (!(ui.Sheet is ForgesSheet)) Press(new PadState { Later = true });
		List<VisualElement> taps = UiSim.Everything(ui.Sheet.Root).Where(e => e.ClassListContains("tap") && UiSim.CanClick(e)).ToList(); for (int i = 0; i < taps.Count; i++) UiSim.Layout(taps[i], new Rect(20 + i % 2 * 200, 100 + i / 2 * 60, 180, 50));
		int Here() => taps.IndexOf(On); while (Here() > 1) Press(Dir(0, 1)); if (Here() == 1) Press(Dir(-1, 0)); T("up and left lead to the first", Here() == 0, $"{Here()}");
		Press(Dir(1, 0)); T("right is the one beside it", Here() == 1, $"{Here()}"); Press(Dir(0, -1)); T("down is the one under that", Here() == 3, $"{Here()}"); Press(Dir(1, 0)); T("with nothing that way it stays", Here() == 3, $"{Here()}");
		T("only one thing is lit", UiSim.Everything(ui.App).Count(e => e.ClassListContains("pad")) == 1);
		Sheet was = ui.Sheet; Press(A); T("A does what a tap would", ui.Sheet != was, UiSim.Path(taps[3]));

		UiSim.Down(ui.App, new Vector2(5, 5), "mouse"); T("a touch puts the controller aside", !ui.Pad.InUse && On == null && ui.Field.Overlay.Cursor == null && ui.Pad.Hint.ClassListContains("gone"));

		Boot(cards: true); string card = ui.Cards.Name; T("the news is up", ui.Cards.Showing); Press(A); T("the first press doesn't answer it", ui.Cards.Name == card && On != null);
		for (int i = 0; i < 10 && ui.Cards.Showing; i++) Press(A); T("A answers one card after another", !ui.Cards.Showing, ui.Cards.Name);

		Console.WriteLine(bad == 0 ? "PASS all" : $"{bad} failed"); return bad;
	}
}
