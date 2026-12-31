// The whole real game, booted the way the scene boots it, with the real interface, a clock and a time zone the
// test holds, and a save folder of its own. Nothing here is faked but Unity: what a bot can do, a player can.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

static class Play
{
	#region Telling

	public static int Bad;
	public static void T(string name, bool ok, object detail = null)
	{
		Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(detail == null || (ok && detail is string { Length: 0 }) ? "" : $" ({detail})")}");
		if (!ok) Bad++;
	}

	/// <summary>Things that went wrong while playing: each kind once, with how often.</summary>
	public static readonly Dictionary<string, int> Faults = new();
	public static void Fault(string what) => Faults[what] = Faults.GetValueOrDefault(what) + 1;
	public static string FaultList => string.Join("; ", Faults.OrderByDescending(f => f.Value).Take(6).Select(f => $"{f.Key} x{f.Value}"));

	/// <summary>A line per thing a player would notice, with the time, for reading afterwards. Null for none.</summary>
	public static List<string> Diary;
	public static void Note(string what) => Diary?.Add($"{TimeSpan.FromSeconds(Played):hh\\:mm\\:ss} {what}");

	#endregion Telling

	#region Clock and folder

	public static DateTime Now = new(2027, 3, 1, 17, 0, 0, DateTimeKind.Utc);
	public static TimeSpan Zone = TimeSpan.FromHours(1);
	/// <summary>Real seconds this game has been open, over all sessions.</summary>
	public static double Played, Total;
	public static string Folder;

	static Play()
	{
		Clock.Source = () => Now;
		Clock.Offset = _ => Zone;
	}

	#endregion Clock and folder

	#region Opening and closing

	public static GameBootstrap Boot;
	public static GameUi App => GameUi.Instance;
	public static IRunLoop Run => Game.Run;

	/// <summary>A device nobody has played on yet.</summary>
	public static void NewDevice(int seed = 1)
	{
		// The menu leads to other modes, and a scene is loaded on the way: here that's closing the app and opening it.
		GameMode.Reload = () => { };
		GameMode.Go(Mode.Main);
		GameMode.Reload = () => { Close(save: false); Open(); };
		Close(save: false);
		Folder = Path.Combine(Path.GetTempPath(), $"gemtd-play-{Environment.ProcessId}-{Guid.NewGuid():N}");
		Directory.CreateDirectory(Folder);
		Application.persistentDataPath = Folder;
		PlayerPrefs.Kept.Clear();
		UnityEngine.Random.R = new System.Random(seed);
		Now = new DateTime(2027, 3, 1, 17, 0, 0, DateTimeKind.Utc);
		Zone = TimeSpan.FromHours(1);
		Played = 0;
		Open();
	}

	public static void Forget()
	{
		Close(save: false);
		if (Folder != null && Directory.Exists(Folder)) Directory.Delete(Folder, true);
	}

	/// <summary>Starts the app on whatever save the device has. Upright phone.</summary>
	public static void Open()
	{
		(Screen.width, Screen.height, Screen.dpi) = (1170, 2532, 460);
		Screen.safeArea = new Rect(0, 0, Screen.width, Screen.height);
		Debug.Listener = line => { if (line != null && line.StartsWith("ERROR")) Fault(line.Split('\n')[0]); };
		Debug.W.Clear();
		Camera.main = new GameObject("Main Camera").AddComponent<Camera>();
		Boot = new GameObject("Game").AddComponent<GameBootstrap>();
		foreach (GameObject thing in World.All.ToList()) foreach (MonoBehaviour part in thing.comps.OfType<MonoBehaviour>().ToList()) Start(part);
		if (App == null) throw new InvalidOperationException("no interface");
		// No layout engine here: the few rectangles the game reads are laid out by hand. The board is at the bottom left
		// of the stub camera's screen, so the tray goes to the top.
		UiSim.Layout(App.App, new Rect(0, 0, App.Units.x, App.Units.y));
		UiSim.Layout(App.Hud.Tray, new Rect(0, 0, App.Units.x, 60));
		UiSim.Scale = Screen.width / App.Units.x;
		UiSim.Pass(App.App, 500);
	}

	static void Start(MonoBehaviour part)
	{
		if (part == null || part.dead) return;
		part.GetType().GetMethod("Start", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public, null, Type.EmptyTypes, null)?.Invoke(part, null);
	}

	/// <summary>The app goes away: politely, or killed by the system with nothing saved since the last autosave.</summary>
	public static void Close(bool save = true)
	{
		if (save) { MetaSystems.SaveNow(); if (GameMode.Now != Mode.Main) GameMode.Save?.Invoke(); }
		foreach (GameObject thing in World.All.ToList()) World.Kill(thing);
		World.Doomed.Clear();
		Camera.main = null;
	}

	/// <summary>Closed for this long, then opened again.</summary>
	public static void Away(TimeSpan time, bool save = true)
	{
		Close(save);
		Now += time;
		Open();
	}

	#endregion Opening and closing

	#region Time passing

	const float Step = 0.02f;
	static int frame;
	/// <summary>Off for long runs: the shows (bodies, flashes) are what takes the time.</summary>
	public static bool Shows { set => EnemyFx.Enabled = ShotArt.Enabled = value; }
	/// <summary>Runs Update and everything else a frame has, not only the simulation. Slow: for tests of the frame itself.</summary>
	public static bool WholeFrames;

	/// <summary>Real seconds with the app open. Simulation runs at whatever speed the player has set.</summary>
	public static void Pass(double seconds)
	{
		for (int i = (int)Math.Round(seconds / Step); i > 0; i--)
		{
			frame++;
			if (WholeFrames) World.Frame();
			else
			{
				for (int step = 0; step < TickManager.Speed && !TickManager.Frozen; step++) TickManager.Step(Step);
				if (World.Doomed.Count > 0)
				{
					foreach (UnityEngine.Object gone in World.Doomed.ToArray()) World.Kill(gone);
					World.Doomed.Clear();
				}
				Time.time += Step;
			}
			Now = Now.AddSeconds(Step);
			Played += Step;
			Total += Step;
			if (frame % 5 == 0) UiSim.Pass(App.App, 100);
			if (frame % 13 == 0) MetaSystems.Tick(13 * Step);
		}
	}

	#endregion Time passing

	#region Hands

	public static IEnumerable<Button> Buttons(VisualElement root = null) => UiSim.Everything(root ?? App.App).OfType<Button>().Where(UiSim.CanClick);
	public static bool Says(string text, VisualElement root = null) => UiSim.Texts(root ?? App.App).Contains(text);

	/// <summary>Taps the first button that says exactly this, or has a label that does.</summary>
	public static bool Tap(string text, VisualElement root = null)
	{
		Button button = Buttons(root).FirstOrDefault(b => b.text == text) ?? Buttons(root).FirstOrDefault(b => UiSim.Everything(b).OfType<TextElement>().Any(t => t.text == text && UiSim.Shown(t)));
		if (button == null) return false;
		Tap(button);
		return true;
	}

	public static void Tap(Button button) => UiSim.Click(button);

	/// <summary>A finger isn't instant: it's down for about a tenth of a second, and the click only counts if the button is still there when it lifts.</summary>
	public static bool SlowTap(Button button, double seconds = 0.12)
	{
		Vector2 at = new(button.worldBound.x, button.worldBound.y);
		UiSim.Down(button, at);
		Pass(seconds);
		if (button.panel == null) return false;
		UiSim.Click(button);
		return true;
	}

	/// <summary>Where the stub camera shows a tile, in interface units.</summary>
	public static Vector2 At(Vector2Int tile) => new((tile.x * 40 + 300) / UiSim.Scale, (Screen.height - (tile.y * 40 + 100)) / UiSim.Scale);

	public static void TapTile(Vector2Int tile)
	{
		UiSim.Down(App.Field.Surface, At(tile));
		UiSim.Up(App.Field.Surface, At(tile));
	}

	/// <summary>Pulls a gem out of the tray and drops it on a tile, with a finger.</summary>
	public static bool DragOut(GemInstance gem, Vector2Int to)
	{
		GemWell well = UiSim.Everything(App.Hud.Tray).OfType<GemWell>().FirstOrDefault(w => w.Gem == gem);
		if (well == null) return false;
		Vector2 from = new(100, 30), over = At(to);
		UiSim.Down(well, from);
		UiSim.Move(well, new Vector2(from.x, from.y + 20));
		UiSim.Move(App.App, new Vector2(over.x, over.y + 44)); // the gem rides that far above the finger
		UiSim.Up(App.App, new Vector2(over.x, over.y + 44));
		return gem.OnBoard && gem.Tile == to;
	}

	#endregion Hands

	#region What must always hold

	public static Board Ground => (Board)Game.Board;

	/// <summary>Everything that has to be true at any moment of any game. Cheap enough for every few seconds of play.</summary>
	public static void Look()
	{
		IInventory bag = Game.Inventory;
		foreach (CurrencyKind kind in Enum.GetValues(typeof(CurrencyKind)))
		{
			ddouble have = Game.Wallet.Get(kind);
			if (!have.IsFinite || have < 0) Fault($"{kind} is {have}");
		}

		// Board and bag
		List<GemInstance> placed = bag.OnBoard.ToList();
		if (placed.Count > bag.BoardSlots) Fault($"{placed.Count} gems on {bag.BoardSlots} slots");
		if (placed.Select(g => g.Tile).Distinct().Count() != placed.Count) Fault("two gems on one tile");
		if (bag.All.Select(g => g.Uid).Distinct().Count() != bag.All.Count) Fault("a gem owned twice");
		if (bag.Stored.Count() > bag.StorageSlots) Fault("storage over its limit");
		if (placed.Count + bag.Stored.Count() + bag.Overflow.Count != bag.All.Count) Fault("a gem is nowhere");
		if (Ground.Map != null)
		{
			foreach (GemInstance gem in placed)
			{
				if (!Ground.Map.InBounds(gem.Tile) || Ground.Map.GetTile(gem.Tile).Type != TileType.Buildable) Fault($"{gem.DefId} stands on {gem.Tile}, no plot");
				Tower tower = GemFactory.TowerOf(gem);
				if (tower == null) { Fault("a placed gem has no Tower"); continue; }
				Vector3 at = EntityManager.GetTransform(tower).position;
				if (Ground.WorldToTile(at) != gem.Tile) Fault("a Tower stands beside its gem's tile");
			}
			int towers = EntityManager.GetAllEntities().Count(e => e is Tower && !e.HasLeftField);
			if (towers != placed.Count) Fault($"{towers} Towers for {placed.Count} placed gems");
			if (CombatLoop.Towers.Count(t => !t.tower.HasLeftField) != placed.Count) Fault("a Tower that isn't placed still shoots");

			// The way in is always open, for everyone.
			DistanceField field = new(Ground.Map, null, (Ground as Board)?.Marks?.Gate);
			foreach (TileData source in Ground.Map.GetTilesOfType(TileType.Source)) if (!field.Reaches(source.Position)) Fault("a source is sealed in");
			if (Ground.RocksPlaced > Ground.RockLimit) Fault("more rocks than allowed");
			foreach (EnemyUnit unit in EnemyField.Units)
			{
				if (unit.HasLeft || unit.Body.Airborne) continue;
				if (!field.TryNearest(Ground.WorldToTile(unit.Position), out Vector2Int near) || (near - Ground.WorldToTile(unit.Position)) is var gap && gap.x * gap.x + gap.y * gap.y > 2) Fault($"{unit.Def.Id} is off the path at {unit.Position}");
			}
		}

		// Run
		if (!(Run.CoreHealth >= 0) || Run.CoreHealth > Run.CoreMaxHealth * 1.0000001) Fault($"Core {Run.CoreHealth} of {Run.CoreMaxHealth}");
		if (Game.Arena == null && Run.GlobalRound > Run.BestRound) Fault($"fighting round {Run.GlobalRound} with {Run.BestRound} the furthest");
		if (!Run.GoldPerMinute.IsFinite || Run.GoldPerMinute < 0) Fault($"gold per minute {Run.GoldPerMinute}");
		foreach (EnemyUnit unit in EnemyField.Units)
		{
			if (unit.HasLeft) continue;
			if (!unit.Health.IsFinite || !unit.MaxHealth.IsFinite || unit.Health > unit.MaxHealth * 1.0001) Fault($"{unit.Def.Id} has {unit.Health} of {unit.MaxHealth}");
		}

		// Runes
		HashSet<string> worn = new();
		foreach (GemInstance gem in bag.All)
		{
			foreach (string uid in gem.Runes)
			{
				if (!worn.Add(uid)) Fault("a rune in two gems");
				if (Game.Runeforge.Runes.All(r => r.Uid != uid)) Fault("a gem wears a rune that isn't there");
			}
			if (gem.Runes.Count > Game.Runeforge.SocketsOf(gem)) Fault("more runes than sockets");
		}
		Fresh();
	}

	static readonly StatType[] shown = { StatType.Attack, StatType.AttackSpeed, StatType.Range, StatType.CritChance, StatType.CritDamage };

	/// <summary>Working every bonus out again must change nothing: if it does, someone forgot to say that something had changed.</summary>
	static void Fresh()
	{
		List<(Tower tower, ddouble[] was)> before = new();
		foreach (GemInstance gem in Game.Inventory.OnBoard)
		{
			if (GemFactory.TowerOf(gem) is Tower tower) before.Add((tower, shown.Select(s => tower.GetStat(s)).ToArray()));
		}
		EntityManager.MarkEnhancementsDirty();
		AuraPropagationService.PropagateNow();
		foreach ((Tower tower, ddouble[] was) in before)
		{
			for (int i = 0; i < shown.Length; i++)
			{
				ddouble now = tower.GetStat(shown[i]);
				if (!now.IsFinite) Fault($"{tower.Gem.DefId} {shown[i]} is {now}");
				if (Math.Abs(ddouble.Ratio(now, was[i]) - 1) > 1e-6 && !(now == 0 && was[i] == 0)) Fault($"stale {shown[i]}: {was[i]} on the field, {now} when worked out again");
			}
		}
	}

	/// <summary>Drawing the whole interface again must change nothing on it either: if it does, something moved and the screen wasn't told.</summary>
	public static void Redraw()
	{
		bool was = Run.Frozen;
		Run.Frozen = true;
		Pass(1.2); // badges are only counted once a second
		string before = Drawn();
		App.Mark(Dirty.All);
		App.Flush();
		string after = Drawn();
		if (before != after)
		{
			string[] a = before.Split('|'), b = after.Split('|');
			int at = 0;
			while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
			Fault($"the screen was behind: '{string.Join("|", a.Skip(at).Take(4)).Trim()}' should have been '{string.Join("|", b.Skip(at).Take(4)).Trim()}' ({App.Sheet?.GetType().Name ?? "no sheet"})");
		}
		Run.Frozen = was;
	}

	static string Drawn() => UiSim.Texts(App.Hud.Root) + (App.Sheet == null ? "" : " | " + UiSim.Texts(App.Sheet.Root));

	static readonly string[] nonsense = { "NaN", "Infinity", "∞", "{0}", "{1}", "System.", "GemTD.", "-1 " };
	/// <summary>Nothing on screen a player shouldn't read.</summary>
	public static void Read()
	{
		foreach (TextElement text in UiSim.Everything(App.App).OfType<TextElement>())
		{
			if (!string.IsNullOrEmpty(text.text) && UiSim.Shown(text) && nonsense.Any(text.text.Replace("Infinity Prism", "").Contains)) Fault($"the screen says '{text.text}'");
		}
	}

	#endregion What must always hold
}
