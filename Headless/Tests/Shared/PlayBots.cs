// Players. Those here only tap what's on the screen; PlayHands.cs has the ones that go straight to the systems.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using TowerDefence.Map;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Someone new who does what the guide says, reads cards, and otherwise watches. Sees nothing the screen doesn't show.</summary>
class Beginner
{
	/// <summary>How long they look at the screen between one tap and the next.</summary>
	public double Pause = 2;
	/// <summary>Never looks at the guide.</summary>
	public bool IgnoresGuide;

	string lastGuide, lastStatus, lastToasts = "";
	public int Refusals;
	public readonly Dictionary<string, double> StepAt = new();
	double idleSince;
	public double LongestIdle;

	public void Play(double seconds, Func<bool> until = null)
	{
		for (double end = global::Play.Played + seconds; global::Play.Played < end && !(until?.Invoke() ?? false);)
		{
			Observe();
			bool did = Act();
			if (did) idleSince = global::Play.Played;
			LongestIdle = Math.Max(LongestIdle, global::Play.Played - idleSince);
			global::Play.Pass(Pause);
		}
	}

	static GameUi Ui => global::Play.App;

	void Observe()
	{
		string guide = Ui.Guide.Layer.Q(null, "guide__say") is VisualElement say && UiSim.Shown(say) ? UiSim.Texts(say) : "";
		string head = guide.Split('|')[0];
		if (head != lastGuide) { lastGuide = head; if (guide != "") { global::Play.Note("GUIDE  " + guide); StepAt.TryAdd(head.Trim(), global::Play.Played); } }
		string status = System.Text.RegularExpressions.Regex.Replace(UiSim.Texts(Ui.Hud.Open), @"\d+ left", "n left");
		if (status != lastStatus) { lastStatus = status; global::Play.Note("       " + status + "   [" + UiSim.Texts(Ui.Hud.Root.Q(null, "top")) + "]"); }
		string toasts = UiSim.Texts(Ui.App.Q(null, "toasts"));
		if (toasts != lastToasts) { if (toasts != "") global::Play.Note("TOAST  " + toasts); lastToasts = toasts; }
	}

	static bool Did(string what) { global::Play.Note("TAP    " + what); return true; }

	bool Tap(string text, VisualElement root = null) => global::Play.Tap(text, root) && Did(text);

	bool Act()
	{
		if (Ui.Cards.Showing) return Card();
		if (Ui.Sheet != null) return Sheet();
		Goal step = Game.Quests.Journey;
		if (!IgnoresGuide && step != null)
		{
			if (step.IsDone && global::Play.Tap("Take", Ui.Guide.Layer)) return Did("Take (guide)");
			if (Follow(step.Id.Replace("journey_", ""))) return true;
		}
		return Potter();
	}

	/// <summary>What anyone would do unprompted: place what's in the tray, start, look into what has a badge.</summary>
	bool Potter()
	{
		if (Game.Inventory.OnBoard.Count() < Game.Inventory.BoardSlots && PlaceOne()) return true;
		if (Game.Run.Phase == RunPhase.Idle) return Tap("Start");
		if (Game.Run.Frozen) return Tap("Resume");
		if (Game.Mulligan.PendingPicks > 0 && global::Play.Tap("Pick a gem")) return Did("Pick a gem");
		if (Game.Run.MaxSpeed > Game.Run.Speed && Ui.Hud.Target("speed") is Button speed && UiSim.CanClick(speed)) { global::Play.Tap(speed); return Did("speed"); }
		Button badge = global::Play.Buttons(Ui.Hud.Root).FirstOrDefault(b => b.ClassListContains("bar__item") && b.Q(null, "badge") is VisualElement n && UiSim.Shown(n) && !visited.Contains(Name(b)));
		if (badge != null)
		{
			visited.Add(Name(badge));
			global::Play.Tap(badge);
			return Did(Name(badge));
		}
		// Nothing asks for a tap, so what does the gem do if I tap it?
		if (visited.Add("a gem") && OpenGem(Game.Inventory.OnBoard.OrderBy(g => g.Level).FirstOrDefault())) return true;
		if (global::Play.Played - lookedAt > 30) { visited.Clear(); lookedAt = global::Play.Played; }
		return false;
	}
	readonly HashSet<string> visited = new();
	double lookedAt;
	static string Name(Button button) => button.Q(null, "bar__label") is Label label ? label.text : button.text;

	bool PlaceOne()
	{
		GemInstance gem = UiSim.Everything(Ui.Hud.Tray).OfType<GemWell>().Select(w => w.Gem).FirstOrDefault(g => g != null);
		if (gem == null) return false;
		// Next to the path, somewhere: a beginner's idea of a good spot is "where they walk by".
		HashSet<Vector2Int> path = new(Game.Board.Routes.SelectMany(r => r));
		Vector2Int spot = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).Where(t => Game.Board.GemAt(t) == null)
			.OrderByDescending(t => path.Count(p => Math.Abs(p.x - t.x) <= 1 && Math.Abs(p.y - t.y) <= 1)).ThenBy(t => t.x).First();
		return global::Play.DragOut(gem, spot) && Did($"drags {gem.Def.Name} onto {spot}");
	}

	bool Follow(string step)
	{
		switch (step)
		{
			case "place": case "three": return Game.Inventory.OnBoard.Count() < Game.Inventory.BoardSlots && PlaceOne();
			case "round_1": return Game.Run.Phase == RunPhase.Idle && Tap("Start");
			case "level": case "level_5": return OpenGem(Game.Inventory.OnBoard.OrderByDescending(g => g.Level).FirstOrDefault(g => Game.Levels.Affordable(g) > 0));
			case "freeze": return !Game.Run.Frozen && Tap("Freeze");
			case "frozen_place":
				if (!Game.Run.Frozen) return Tap("Freeze");
				return MoveOne();
			case "rock": return LayRock();
			case "fuse": case "fuse_3": return Game.Fusion.Available().Count > 0 && Tap("Fuse", Ui.Hud.Root);
			case "mulligan": return Game.Mulligan.PendingPicks > 0 && Tap("Pick a gem");
			case "daily": case "quest": case "achievements": return !visited.Contains("goal " + step) && visited.Add("goal " + step) && Tap("Goals", Ui.Hud.Root);
			case "foundry": case "attunement": case "sanctum": case "treasury": case "architect": case "cutter": case "rune": case "research": case "machine":
				return !visited.Contains("forge " + step) && visited.Add("forge " + step) && Tap("Forges", Ui.Hud.Root);
			case "store": return OpenGem(Game.Inventory.OnBoard.FirstOrDefault());
			case "speed": return Game.Run.Speed < 2 && Ui.Hud.Target("speed") is Button s && UiSim.CanClick(s) && Click(s, "speed");
			case "farm": return !Game.Run.Farming && Ui.Hud.Target("farm") is Button f && UiSim.CanClick(f) && Click(f, "farm");
			default: return step.StartsWith("round_") && Game.Run.Farming && Ui.Hud.Target("farm") is Button on && UiSim.CanClick(on) && Click(on, "push");
		}
	}

	static bool Click(Button button, string what) { global::Play.Tap(button); return Did(what); }

	static bool OpenGem(GemInstance gem)
	{
		if (gem == null) return false;
		if (gem.OnBoard) global::Play.TapTile(gem.Tile); else return false;
		return Did($"the {gem.Def.Name} on the field");
	}

	static bool MoveOne()
	{
		GemInstance gem = Game.Inventory.OnBoard.FirstOrDefault();
		if (gem == null) return false;
		Vector2Int to = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).First(t => Game.Board.GemAt(t) == null);
		Vector2 from = global::Play.At(gem.Tile), over = global::Play.At(to);
		UiSim.Down(Ui.Field.Surface, from);
		UiSim.Move(Ui.Field.Surface, new Vector2(from.x, from.y + 30));
		UiSim.Move(Ui.App, new Vector2(over.x, over.y + 44));
		UiSim.Up(Ui.App, new Vector2(over.x, over.y + 44));
		return Did($"drags {gem.Def.Name} to {gem.Tile}");
	}

	static bool LayRock()
	{
		if (!Ui.Field.Rocks) { if (Ui.Hud.Target("rock") is Button tool && UiSim.CanClick(tool)) return Click(tool, "the rock"); return false; }
		Vector2Int? spot = Game.Board.Routes[0].Skip(2).Select(t => (Vector2Int?)t).FirstOrDefault(t => Game.Board.WhyNotRock(t.Value) == null);
		if (spot == null) return false;
		global::Play.TapTile(spot.Value);
		Did($"the path at {spot}");
		UiSim.Key(Ui.App, KeyCode.Escape);
		return true;
	}

	bool Card()
	{
		VisualElement card = Ui.Cards.Layer;
		global::Play.Note($"CARD   {Ui.Cards.Name}: {UiSim.Texts(card)}");
		switch (Ui.Cards.Name)
		{
			case "offline": return Tap("Collect", card);
			case "daily": return Tap("Take it", card);
			case "pick":
				Button pick = global::Play.Buttons(card).FirstOrDefault(b => b.ClassListContains("pick"));
				if (pick == null) { UiSim.Key(Ui.App, KeyCode.Escape); return true; }
				global::Play.Tap(pick);
				Button take = global::Play.Buttons(card).FirstOrDefault(b => b.text.StartsWith("Take "));
				if (take != null) { string what = take.text; global::Play.Tap(take); Did(what); }
				return true;
			case "defeat": return Tap("Try again", card);
			default:
				Button go = global::Play.Buttons(card).FirstOrDefault(b => b.ClassListContains("btn--go"));
				if (go == null) return false;
				Did(go.text);
				global::Play.Tap(go);
				return true;
		}
	}

	int onSheet;
	bool Sheet()
	{
		VisualElement root = Ui.Sheet.Root;
		if (onSheet == 0) global::Play.Note("SHEET  " + Short(UiSim.Texts(root)));
		string step = Game.Quests.Journey?.Id.Replace("journey_", "");
		if (++onSheet > 6) return Leave();
		switch (Ui.Sheet)
		{
			case GemSheet when step == "store" && Game.Inventory.OnBoard.Count() > 1 && Tap("Store", root): return true;
			case FuseSheet when Tap("Fuse", UiSim.Everything(root).FirstOrDefault(e => e.ClassListContains("sheet__body"))): return true;
			case GoalsSheet when Tap("Take", root) || Tap("Take all 2", root) || Tap("Take all 3", root): return true;
			case WorksSheet when step == "machine" && global::Play.Buttons(root).FirstOrDefault(b => b.ClassListContains("row") && Fittings.All.Any(f => UiSim.Texts(b).Contains(f.Name))) is Button part: return Click(part, "part " + UiSim.Texts(part));
			case ForgesSheet:
				string wanted = step switch { "attunement" => "Attunement Altar", "sanctum" => "Core Sanctum", "treasury" => "Treasury", "architect" => "Architect's Table", "cutter" => "Gem Cutter", "rune" => "Runeforge", "research" => "Research Lab", "machine" => "Machine Hall", "foundry" => "Foundry", _ => null };
				if (wanted != null && Tap(wanted, root)) { onSheet = 0; return true; }
				Button worth = global::Play.Buttons(root).FirstOrDefault(b => b.ClassListContains("tile") && b.Q(null, "badge") is VisualElement n && UiSim.Shown(n));
				if (worth == null) return Leave();
				onSheet = 0;
				return Click(worth, "forge " + UiSim.Texts(worth));
		}
		CostButton buy = UiSim.Everything(root).OfType<CostButton>().FirstOrDefault(b => b.CanBuy && UiSim.CanClick(b));
		if (buy == null) return Leave();
		string price = UiSim.Texts(buy);
		global::Play.Tap(buy);
		return Did(price);
	}

	bool Leave()
	{
		onSheet = 0;
		Ui.Close();
		return Did("X");
	}

	static string Short(string text) => text.Length > 420 ? text.Substring(0, 420) + "..." : text;
}

/// <summary>Taps, drags, turns the phone and presses keys without a thought in its head.</summary>
class Monkey
{
	readonly System.Random dice;
	public int Taps, Drags;
	public string Last;
	public Monkey(int seed) => dice = new System.Random(seed);

	static GameUi Ui => global::Play.App;
	static readonly KeyCode[] keys = { KeyCode.Space, KeyCode.Escape, KeyCode.R, KeyCode.G, KeyCode.F, KeyCode.E, KeyCode.Q, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3 };

	Vector2Int Tile() => new(dice.Next(-1, Game.Board.Map.Width + 1), dice.Next(-1, Game.Board.Map.Height + 1));

	public void Play(double seconds)
	{
		for (double end = global::Play.Played + seconds; global::Play.Played < end;)
		{
			Once();
			global::Play.Pass(dice.Next(1, 12) * 0.1);
		}
	}

	void Once()
	{
		try { Act(); }
		catch (Exception e) { global::Play.Fault($"{e.GetType().Name} {e.Message.Split('\n')[0]} after {Last} at {e.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("GemTD"))?.Trim()}"); }
	}

	void Act()
	{
		switch (dice.Next(20))
		{
			case 0:
				KeyCode key = keys[dice.Next(keys.Length)];
				Last = $"key {key}";
				UiSim.Key(Ui.App, key);
				break;
			case 1:
				Last = "turning the phone";
				(Screen.width, Screen.height) = (Screen.height, Screen.width);
				Screen.safeArea = new Rect(0, 0, Screen.width, Screen.height);
				UiSim.Layout(Ui.App, new Rect(0, 0, Ui.Units.x, Ui.Units.y));
				UiSim.Layout(Ui.Hud.Tray, new Rect(0, 0, Ui.Units.x, 60));
				UiSim.Scale = Screen.width / Ui.Units.x;
				break;
			case 2: case 3: case 4: case 5:
				Drag();
				break;
			case 6: case 7:
				Vector2Int at = Tile();
				Last = $"tapping {at}";
				global::Play.TapTile(at);
				break;
			default:
				List<Button> buttons = global::Play.Buttons().ToList();
				if (Ui.Cards.Showing) buttons = global::Play.Buttons(Ui.Cards.Layer).ToList();
				if (buttons.Count == 0) return;
				Button button = buttons[dice.Next(buttons.Count)];
				if (Ui.Cards.Name == "wipe" || button.text == "Erase everything") { UiSim.Key(Ui.App, KeyCode.Escape); return; }
				// Each test is about one of the two games; ExpeditionScreensTest goes from one to the other.
				if (UiSim.Texts(button) is string says && (says.Contains("A run through three acts") || says.Contains("Back to your main game"))) return;
				Last = "tapping " + UiSim.Path(button).Split('>').Last() + " " + UiSim.Texts(button);
				Taps++;
				if (dice.Next(3) == 0) global::Play.SlowTap(button); else global::Play.Tap(button);
				break;
		}
	}

	void Drag()
	{
		List<GemWell> wells = UiSim.Everything(Ui.Hud.Tray).OfType<GemWell>().Where(w => w.Gem != null).ToList();
		List<GemInstance> placed = Game.Inventory.OnBoard.ToList();
		bool tray = wells.Count > 0 && (placed.Count == 0 || dice.Next(2) == 0);
		if (!tray && placed.Count == 0 || Ui.Cards.Showing) return;
		VisualElement from = tray ? wells[dice.Next(wells.Count)] : Ui.Field.Surface;
		Vector2 start = tray ? new Vector2(100, 30) : global::Play.At(placed[dice.Next(placed.Count)].Tile), to = dice.Next(6) == 0 ? new Vector2(120, 30) : global::Play.At(Tile());
		string kind = dice.Next(2) == 0 ? "touch" : "mouse";
		Last = $"dragging from {(tray ? "the tray" : "the field")} to {to.x:0},{to.y:0} by {kind}";
		Drags++;
		UiSim.Down(from, start, kind);
		UiSim.Move(from.panel != null ? from : Ui.App, new Vector2(start.x, start.y + 25), kind);
		global::Play.Pass(dice.Next(1, 40) * 0.1); // held for a while: rounds end, maps change
		UiSim.Move(Ui.App, to, kind);
		if (dice.Next(12) == 0) UiSim.Cancel(Ui.App); else UiSim.Up(Ui.App, to, kind);
	}
}
