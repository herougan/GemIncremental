using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>
	/// The whole interface. GameUi.Create() builds it from code and Resources/UI; nothing needs to be in a
	/// scene. It talks only to the interfaces on Game, any of which may be null or turn up later.
	///
	/// Systems raise events; those only mark what's stale. Ten times a second, and right after every tap,
	/// Flush redraws the parts that care. So a hundred kills a second cost ten label updates.
	/// </summary>
	public class GameUi : MonoBehaviour
	{
		public static GameUi Instance { get; private set; }

		public static GameUi Create()
		{
			if (Instance != null) return Instance;
			GameObject host = new GameObject("Game UI");
			DontDestroyOnLoad(host);
			return host.AddComponent<GameUi>();
		}

		/// <summary>The part of the screen nothing covers, in viewport units (0 to 1, from the bottom left), for whoever frames the board with a camera. It shrinks when a gem's sheet opens.</summary>
		public static Rect FieldViewport { get; private set; } = new Rect(0, 0, 1, 1);
		public static event Action FieldViewportChanged;

		public VisualElement App { get; private set; }
		public Hud Hud { get; private set; }
		public Field Field { get; private set; }
		public Floaters Floaters { get; private set; }
		public Cards Cards { get; private set; }
		public Guide Guide { get; private set; }
		public Splash Splash { get; private set; }
		public Sheet Sheet { get; private set; }
		/// <summary>Leads through a run of the rogue-lite. Does nothing in the main game.</summary>
		public ExpeditionFlow Flow { get; private set; }

		/// <summary>Upright: bar at the bottom. Otherwise the bar is a rail at the right.</summary>
		public bool Tall { get; private set; } = true;
		/// <summary>A phone on its side: little height.</summary>
		public bool Low { get; private set; }

		PanelSettings panel;
		VisualElement dock, toasts;
		Dirty stale = Dirty.All;
		bool flushing;
		int beat;

		#region Building

		void Awake()
		{
			Instance = this;
			PanelSettings ready = Resources.Load<PanelSettings>("UI/panel");
			panel = ready != null ? Instantiate(ready) : ScriptableObject.CreateInstance<PanelSettings>();
			panel.name = "Game UI";
			panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/theme");
			panel.scaleMode = PanelScaleMode.ConstantPixelSize;
			UIDocument document = gameObject.AddComponent<UIDocument>();
			document.panelSettings = panel;

			App = Ui.Box("app tall");
			StyleSheet own = Resources.Load<StyleSheet>("UI/gem");
			if (own != null) App.styleSheets.Add(own);
			App.focusable = true;
			App.pickingMode = PickingMode.Ignore;

			Field = new Field(this);
			Floaters = new Floaters();
			Hud = new Hud(this);
			dock = Ui.Box("dock");
			toasts = Ui.Box("toasts");
			Cards = new Cards(this);
			Guide = new Guide(this);
			Splash = new Splash(this);
			Flow = new ExpeditionFlow(this);
			foreach (VisualElement see in new[] { dock, toasts }) see.pickingMode = PickingMode.Ignore;
			App.Put(Field.Surface, Field.Overlay, Floaters.Layer, Hud.Root, dock, Guide.Layer, Cards.Layer, Field.DragLayer, toasts, Splash.Layer);
			document.rootVisualElement.style.flexGrow = 1; // the default theme stretches it too, but only if it loaded
			document.rootVisualElement.Add(App);

			App.RegisterCallback<GeometryChangedEvent>(e => Arrange());
			App.RegisterCallback<KeyDownEvent>(OnKey);
			UiPrefs.Changed += OnPrefs;
			Bind();
			Arrange();
			if (Game.Expedition == null) Splash.Title(); // else it has been seen, a moment or an evening ago
			Flush();
			App.schedule.Execute(Beat).Every(100);
			App.schedule.Execute(() => { App.Focus(); Cards.Welcome(); }).StartingIn(300);
		}

		void OnDestroy()
		{
			UiPrefs.Changed -= OnPrefs;
			Unbind();
			if (Instance == this) Instance = null;
		}

		void OnPrefs()
		{
			Mark(Dirty.Prefs);
			Arrange();
		}

		/// <summary>Sizes, safe area and which arrangement: everything that depends on the screen's shape.</summary>
		void Arrange()
		{
			float width = Screen.width, height = Screen.height, small = Math.Min(width, height);
			float dpi = Screen.dpi;
			float inches = dpi > 0 ? small / dpi : small == width && height > width * 1.6f ? 2.7f : 8;
			// A phone keeps its physical size within reason; anything larger is laid out as 800 units high.
			float units = inches < 5.2f ? Math.Clamp(small * 160 / (dpi > 0 ? dpi : 160), 360, 430) : 800;
			float scale = small / units * UiPrefs.Size / 100f;
			panel.scale = scale;

			Tall = height > width;
			Low = !Tall && height / scale < 500;
			App.EnableInClassList("tall", Tall);
			App.EnableInClassList("wide", !Tall);
			App.EnableInClassList("short", Low);
			App.EnableInClassList("calm", UiPrefs.Calm);

			Rect safe = Screen.safeArea;
			Safe = (safe.x / scale, (height - safe.y - safe.height) / scale, (width - safe.x - safe.width) / scale, safe.y / scale);
			Hud.Padded.style.paddingLeft = 8 + Safe.Left;
			Hud.Padded.style.paddingTop = 8 + Safe.Top;
			Hud.Padded.style.paddingRight = 8 + Safe.Right;
			Hud.Padded.style.paddingBottom = 8 + Safe.Bottom;
			toasts.style.top = Safe.Top + (Tall ? 132 : 78);
			Cards.Layer.style.paddingBottom = Safe.Bottom;
			Units = new Vector2(width / scale, height / scale);
			Hud.Arrange();
			PlaceSheet();
			Splash.Arrange();
			Mark(Dirty.Prefs);
		}

		public (float Left, float Top, float Right, float Bottom) Safe { get; private set; }
		/// <summary>The screen's size in interface units.</summary>
		public Vector2 Units { get; private set; }

		void PlaceSheet()
		{
			if (Sheet?.Root == null) return;
			IStyle style = Sheet.Root.style;
			style.top = style.height = style.maxHeight = StyleKeyword.Null;
			if (!Tall)
			{
				style.right = Safe.Right + 8 + (Low ? 72 : 84) + 6;
				style.top = Safe.Top + 8;
				style.bottom = Safe.Bottom + 8;
				return;
			}
			float bottom = Safe.Bottom + 8 + 62 + 14, top = Safe.Top + 50;
			style.right = StyleKeyword.Null;
			style.bottom = bottom;
			if (Sheet.Size == SheetSize.Half) style.height = Math.Min(410, Units.y * 0.5f);
			else if (Sheet.Size == SheetSize.Fit) style.maxHeight = Units.y - top - bottom;
			else style.top = top;
		}

		/// <summary>Read from the laid-out HUD, so it's always what the player really sees.</summary>
		void Frame()
		{
			Rect all = App.worldBound, open = Hud.Open.worldBound;
			if (!(all.width > 1) || !(open.width > 1)) return; // not laid out yet
			float bottom = open.y + open.height;
			if (Tall && Sheet != null && Sheet.Size == SheetSize.Half && Sheet.Root.worldBound.height > 1) bottom = Math.Min(bottom, Sheet.Root.worldBound.y);
			Rect now = new Rect(open.x / all.width, 1 - bottom / all.height, open.width / all.width, (bottom - open.y) / all.height);
			Rect was = FieldViewport;
			if (Math.Abs(now.x - was.x) + Math.Abs(now.y - was.y) + Math.Abs(now.width - was.width) + Math.Abs(now.height - was.height) < 0.002f) return;
			FieldViewport = now;
			FieldViewportChanged?.Invoke();
		}

		#endregion Building

		#region Following the game

		IWallet wallet;
		IInventory inventory;
		IBoard board;
		IRunLoop run;
		IMulligan mulligan;
		IQuests quests;
		IAchievements achievements;
		IDailyGem daily;
		ICompendium compendium;
		readonly List<IForge> forges = new();

		/// <summary>Listens to whatever systems exist now. Called again every second, because one may be added or replaced after us.</summary>
		void Bind()
		{
			bool same = ReferenceEquals(wallet, Game.Wallet) && ReferenceEquals(inventory, Game.Inventory) && ReferenceEquals(board, Game.Board) && ReferenceEquals(run, Game.Run)
				&& ReferenceEquals(mulligan, Game.Mulligan) && ReferenceEquals(quests, Game.Quests) && ReferenceEquals(achievements, Game.Achievements)
				&& ReferenceEquals(daily, Game.Daily) && ReferenceEquals(compendium, Game.Compendium) && forges.Count == Game.Forges.Count && forges.TrueForAll(f => Game.Forges.TryGetValue(f.Id, out IForge now) && now == f);
			if (same && bound) return;
			Unbind();
			bound = true;
			if ((wallet = Game.Wallet) != null) wallet.Changed += OnMoney;
			if ((inventory = Game.Inventory) != null) inventory.Changed += OnGems;
			if ((board = Game.Board) != null) board.Changed += OnBoard;
			if ((run = Game.Run) != null) run.Changed += OnRun;
			if ((mulligan = Game.Mulligan) != null) mulligan.Changed += OnPicks;
			if ((quests = Game.Quests) != null) quests.Changed += OnQuests;
			if ((achievements = Game.Achievements) != null) achievements.Changed += OnAchievements;
			if ((daily = Game.Daily) != null) daily.Changed += OnDaily;
			if ((compendium = Game.Compendium) != null) compendium.Changed += OnCompendium;
			foreach (IForge forge in Game.Forges.Values)
			{
				forges.Add(forge);
				forge.Changed += OnForge;
			}
			GameEvents.GemLevelled += OnLevelled;
			GameEvents.GemFused += OnFused;
			GameEvents.GemDiscovered += OnDiscovered;
			GameEvents.GemGained += OnGained;
			GameEvents.FrozenChanged += OnFrozen;
			GameEvents.StageCleared += OnStage;
			GameEvents.ZoneCleared += OnZone;
			GameEvents.Defeated += OnDefeated;
			GameEvents.GoalDone += OnGoalDone;
			GameEvents.HitLanded += OnHit;
			Mark(Dirty.All);
		}

		bool bound;

		void Unbind()
		{
			if (wallet != null) wallet.Changed -= OnMoney;
			if (inventory != null) inventory.Changed -= OnGems;
			if (board != null) board.Changed -= OnBoard;
			if (run != null) run.Changed -= OnRun;
			if (mulligan != null) mulligan.Changed -= OnPicks;
			if (quests != null) quests.Changed -= OnQuests;
			if (achievements != null) achievements.Changed -= OnAchievements;
			if (daily != null) daily.Changed -= OnDaily;
			if (compendium != null) compendium.Changed -= OnCompendium;
			foreach (IForge forge in forges) forge.Changed -= OnForge;
			forges.Clear();
			GameEvents.GemLevelled -= OnLevelled;
			GameEvents.GemFused -= OnFused;
			GameEvents.GemDiscovered -= OnDiscovered;
			GameEvents.GemGained -= OnGained;
			GameEvents.FrozenChanged -= OnFrozen;
			GameEvents.StageCleared -= OnStage;
			GameEvents.ZoneCleared -= OnZone;
			GameEvents.Defeated -= OnDefeated;
			GameEvents.GoalDone -= OnGoalDone;
			GameEvents.HitLanded -= OnHit;
		}

		void OnMoney(CurrencyKind kind) => Mark(Dirty.Money);
		void OnGems() => Mark(Dirty.Gems);
		void OnBoard() => Mark(Dirty.Board);
		void OnRun() => Mark(Dirty.Run);
		void OnPicks() => Mark(Dirty.Picks);
		void OnQuests() => Mark(Dirty.Quests);
		void OnAchievements() => Mark(Dirty.Achievements);
		void OnDaily() => Mark(Dirty.Daily);
		void OnCompendium() => Mark(Dirty.Compendium);
		void OnForge() => Mark(Dirty.Forges);
		void OnLevelled(GemInstance gem) => Mark(Dirty.Gems);
		void OnFrozen(bool frozen) => Mark(Dirty.Run);
		void OnStage(int stage) => Mark(Dirty.Run | Dirty.Picks);

		/// <summary>A trophy has just been handed over. It comes with a zone's first clear, right before the zone is announced; whoever farms its last stage clears the zone again every few minutes, and that's no news.</summary>
		bool wonZone;

		void OnZone(int zone)
		{
			if (wonZone) Cards.ZoneCleared(zone);
			wonZone = false;
		}

		void OnDefeated()
		{
			Mark(Dirty.Run);
			if (Game.Expedition != null) return; // its Flow has a card of its own
			Cards.Defeated();
		}

		void OnFused(GemInstance gem)
		{
			Mark(Dirty.Gems);
			Floaters.Confetti(gem.OnBoard && Field.TileToPanel(gem.Tile, out Vector2 at) ? at : new Vector2(Units.x * (Tall ? 0.5f : 0.35f), Units.y * 0.4f));
		}

		void OnDiscovered(string id)
		{
			// A run starts with an empty bag, so in there everything would be new.
			if (Game.Expedition == null && GemLibrary.TryGet(id, out GemDef def)) Toast("collection", $"New in your collection: {def.Name}");
		}

		void OnGained(GemInstance gem, GrantReason reason)
		{
			Mark(Dirty.Gems);
			if (reason == GrantReason.Trophy) wonZone = true;
			if (Game.Inventory != null && Game.Inventory.Overflow.Count > 0 && gem != null && Contains(Game.Inventory.Overflow, gem)) Toast("storage", $"Storage is full. {gem.Def.Name} waits for room");
		}

		static bool Contains(IReadOnlyList<GemInstance> list, GemInstance gem)
		{
			for (int i = 0; i < list.Count; i++) if (list[i] == gem) return true;
			return false;
		}

		void OnGoalDone(Goal goal)
		{
			Mark(Dirty.Quests | Dirty.Achievements);
			if (goal != Game.Quests?.Journey) Toast(goal.Icon, $"Done: {goal.Title}");
		}

		void OnHit(GemInstance gem, EnemyDef enemy, ddouble amount, bool crit, Vector3 at)
		{
			if (UiPrefs.Numbers != DamageNumbers.Off && Field.WorldToPanel(at, out Vector2 point)) Floaters.Hit(amount, crit, point);
		}

		public void Mark(Dirty what) => stale |= what;

		void Beat()
		{
			beat++;
			if (beat % 10 == 0)
			{
				Bind();
				Sheet?.Second();
				Hud.Second();
				Cards.Returned();
			}
			Flush();
			Frame();
			Field.Watch();
			Guide.Follow();
			Cards.Next();
			Flow.Look();
		}

		/// <summary>Redraws what's stale. Runs right after every tap too, so its effect shows in the same frame.</summary>
		public void Flush()
		{
			if (flushing) return;
			flushing = true;
			try
			{
				// A redraw may mark more (a sheet clearing a "new" flag); two rounds settle it and can't loop.
				for (int round = 0; round < 2 && stale != Dirty.None; round++)
				{
					Dirty what = stale;
					stale = Dirty.None;
					Hud.Refresh(what);
					Sheet?.Refresh(what);
					Cards.Refresh(what);
					Field.Refresh(what);
					Guide.Refresh(what);
				}
			}
			finally { flushing = false; }
		}

		#endregion Following the game

		#region Sheets

		/// <summary>To the rogue-lite or back. This outlives scenes, and the other mode needs another one of it.</summary>
		public void Leave(Mode to)
		{
			Destroy(gameObject);
			GameMode.Go(to);
		}

		public void Open(Sheet sheet)
		{
			if (sheet == null) { Close(); return; }
			bool first = Sheet == null;
			Drop(Sheet, first);
			Sheet = sheet;
			Field.StopTools();
			VisualElement root = sheet.Build();
			root.With(first ? "sheet--out" : "sheet--in");
			dock.Add(root);
			PlaceSheet();
			// The first frame has to show it in its start place, or there's nothing to move from.
			if (first)
			{
				Game.Audio?.Sfx("open");
				root.schedule.Execute(() => { root.RemoveFromClassList("sheet--out"); root.AddToClassList("sheet--in"); }).StartingIn(20);
			}
			Hud.Docked(sheet);
			Field.About(sheet.About);
			Guide.Refresh(Dirty.All);
		}

		public void Close()
		{
			if (Sheet == null) return;
			Sheet closing = Sheet;
			Game.Audio?.Sfx("close");
			Sheet = null;
			Drop(closing, true);
			Hud.Docked(null);
			Field.About(null);
			Guide.Refresh(Dirty.All);
			App.Focus();
		}

		static void Drop(Sheet sheet, bool slide)
		{
			if (sheet == null) return;
			sheet.Closed();
			VisualElement root = sheet.Root;
			if (!slide) { root.RemoveFromHierarchy(); return; }
			root.pickingMode = PickingMode.Ignore;
			root.SetEnabled(false);
			root.RemoveFromClassList("sheet--in");
			root.AddToClassList("sheet--out");
			root.schedule.Execute(root.RemoveFromHierarchy).StartingIn(180);
		}

		/// <summary>Bar items: a second tap closes.</summary>
		public void Toggle(string tab, Func<Sheet> make)
		{
			if (Sheet != null && Sheet.Tab == tab) Close();
			else Open(make());
		}

		#endregion Sheets

		#region Telling

		readonly Queue<(string Icon, string Text)> waiting = new();

		/// <summary>News waits its turn; an answer to what the player just did (now) takes the oldest one's place.</summary>
		public void Toast(string icon, string text, bool now = false)
		{
			foreach (VisualElement showing in toasts.Children()) if ((string)showing.userData == text) return;
			if (toasts.childCount >= 2)
			{
				if (!now)
				{
					if (waiting.Count < 4) waiting.Enqueue((icon, text));
					return;
				}
				toasts.RemoveAt(0);
			}
			VisualElement toast = Ui.Box("toast toast--out", Ui.Icon(icon), Ui.Text(text, "toast__text"));
			toast.userData = text;
			toast.pickingMode = PickingMode.Ignore;
			toasts.Add(toast);
			toast.schedule.Execute(() => toast.RemoveFromClassList("toast--out")).StartingIn(20);
			toast.schedule.Execute(() => toast.AddToClassList("toast--out")).StartingIn(2400);
			toast.schedule.Execute(() =>
			{
				toast.RemoveFromHierarchy();
				if (waiting.Count > 0) { (string nextIcon, string nextText) = waiting.Dequeue(); Toast(nextIcon, nextText); }
			}).StartingIn(2600);
		}

		/// <summary>Why something didn't happen.</summary>
		public void Refuse(string why)
		{
			Game.Audio?.Sfx("refuse");
			Toast("alert", why, true);
		}

		#endregion Telling

		/// <summary>Only while nothing else has the keyboard: a focused button uses Space itself, a text field uses everything.</summary>
		void OnKey(KeyDownEvent e)
		{
			if (Splash.Dismiss()) return;
			if (e.keyCode == KeyCode.Escape)
			{
				if (!Cards.Dismiss()) { if (Field.Busy) Field.StopTools(); else if (Sheet != null) Close(); else Open(new MenuSheet()); }
				Flush();
				return;
			}
			if (e.target != App || Cards.Showing) return;
			switch (e.keyCode)
			{
				case KeyCode.Space: Hud.BigButton(); break;
				case KeyCode.Alpha1: Hud.SetSpeed(1); break;
				case KeyCode.Alpha2: Hud.SetSpeed(2); break;
				case KeyCode.Alpha3: Hud.SetSpeed(3); break;
				case KeyCode.R: Field.ToggleRocks(); break;
				case KeyCode.G: Toggle("gems", () => new GemsSheet()); break;
				case KeyCode.F: Toggle("fuse", () => new FuseSheet()); break;
				case KeyCode.E: if (Game.Expedition != null) Toggle("relics", () => new RelicsSheet()); else Toggle("forges", () => new ForgesSheet()); break;
				case KeyCode.Q: if (Game.Expedition != null) Toggle("route", Trek.Here); else Toggle("goals", () => new GoalsSheet()); break;
				default: return;
			}
			Flush();
		}
	}
}
