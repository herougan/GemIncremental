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
		public Pad Pad { get; private set; }
		/// <summary>What a hint calls it: a mouse clicks, a finger taps.</summary>
		public string Press => Desk ? "Click" : "Tap";
		public Side Side { get; private set; }
		public Tips Tips { get; private set; }
		/// <summary>On a computer the panel at the right is never empty: with nothing asked for, this is what stays in it.</summary>
		public Sheet Rest { get; private set; }
		/// <summary>Whichever sheet can be seen.</summary>
		public Sheet Visible => Sheet ?? Rest;

		/// <summary>Upright: bar at the bottom. Otherwise the bar is a rail at the right.</summary>
		public bool Tall { get; private set; } = true;
		/// <summary>A phone on its side: little height.</summary>
		public bool Low { get; private set; }
		/// <summary>A computer's screen, the arrangement the game is designed in first: an overview at the left, the field in the middle, a panel that's always open at the right.</summary>
		public bool Desk { get; private set; }
		/// <summary>Widths of the two columns in that arrangement.</summary>
		public float SideWidth { get; private set; }
		public float PanelWidth { get; private set; }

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
			Side = new Side(this);
			Hud = new Hud(this);
			dock = Ui.Box("dock");
			toasts = Ui.Box("toasts");
			Cards = new Cards(this);
			Guide = new Guide(this);
			Splash = new Splash(this);
			foreach (VisualElement see in new[] { dock, toasts }) see.pickingMode = PickingMode.Ignore;
			Pad = new Pad(this);
			Tips = new Tips(this);
			App.Put(Field.Surface, Field.Overlay, Floaters.Layer, Hud.Root, dock, Guide.Layer, Cards.Layer, Field.DragLayer, toasts, Tips.Box, Pad.Hint, Splash.Layer);
			document.rootVisualElement.style.flexGrow = 1; // the default theme stretches it too, but only if it loaded
			document.rootVisualElement.Add(App);

			App.RegisterCallback<GeometryChangedEvent>(e => Arrange());
			App.RegisterCallback<KeyDownEvent>(OnKey);
			UiPrefs.Changed += OnPrefs;
			Bind();
			Arrange();
			if (Game.Lab == null) Splash.Title();
			Flush();
			App.schedule.Execute(Beat).Every(100);
			App.schedule.Execute(() => { App.Focus(); Cards.Welcome(); }).StartingIn(300);
		}

		void Update() => Pad.Tick(Time.unscaledDeltaTime);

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
			// A phone keeps its physical size within reason; anything larger is laid out as 800 units high, a monitor as up to 900.
			float units = inches < 5.2f ? Math.Clamp(small * 160 / (dpi > 0 ? dpi : 160), 360, 430) : height > width ? 800 : Math.Clamp(inches * 100, 800, 900);
			float scale = small / units * UiPrefs.Size / 100f;
			panel.scale = scale;

			Tall = height > width;
			Low = !Tall && height / scale < 500;
			bool desk = !Tall && !Low && width / scale >= DeskFrom;
			bool turned = desk != Desk;
			Desk = desk;
			App.EnableInClassList("desk", Desk);
			// Too narrow for everything its layout would like to show: a small laptop, a handheld.
			App.EnableInClassList("snug", Units.x < (Desk ? 1500 : Low ? 760 : 0));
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
			toasts.style.top = Safe.Top + (Tall ? 132 : Desk ? 100 : 78);
			Cards.Layer.style.paddingBottom = Safe.Bottom;
			Units = new Vector2(width / scale, height / scale);
			SideWidth = Math.Clamp(Units.x * 0.165f, 228, 290);
			PanelWidth = Math.Clamp(Units.x * 0.285f, 404, 540);
			toasts.style.left = Desk ? Safe.Left + SideWidth : 0;
			toasts.style.right = Desk ? Safe.Right + PanelWidth : 0;
			Hud.Arrange();
			if (turned) Settle();
			PlaceSheet();
			Splash.Arrange();
			Mark(Dirty.Prefs);
		}

		public (float Left, float Top, float Right, float Bottom) Safe { get; private set; }
		/// <summary>The screen's size in interface units.</summary>
		public Vector2 Units { get; private set; }

		/// <summary>Narrower than this there's no room for two columns and a field worth looking at between them.</summary>
		const float DeskFrom = 1180;

		static Sheet Resting() => Game.Lab != null ? new LabGemsSheet() : ForgesSheet.AreLit ? ForgesSheet.Start() : new GemsSheet();

		/// <summary>The window has become a computer's, or stopped being one: sheets have other parts there.</summary>
		void Settle()
		{
			Tips?.Hide();
			if (!Desk) SetRest(null);
			else if (Rest == null) SetRest(Resting());
			Sheet?.Rebuild();
			Hud.Docked(Sheet);
		}

		/// <summary>Leaves a sheet standing in the panel. One that was open already just stays where it is.</summary>
		void SetRest(Sheet sheet)
		{
			if (Rest != null && Rest != sheet && Rest != Sheet) Drop(Rest, false);
			Rest = sheet;
			if (sheet == null) return;
			if (sheet.Root == null)
			{
				dock.Insert(0, sheet.Build());
				sheet.Root.AddToClassList("sheet--in");
			}
			sheet.Root.Show(Sheet == null);
			Place(sheet);
		}

		void PlaceSheet()
		{
			Place(Sheet);
			if (Rest != Sheet) Place(Rest);
		}

		void Place(Sheet sheet)
		{
			if (sheet?.Root == null) return;
			IStyle style = sheet.Root.style;
			style.top = style.height = style.maxHeight = style.left = style.width = StyleKeyword.Null;
			sheet.Root.EnableInClassList("sheet--broad", Desk && sheet.Broad);
			if (Desk)
			{
				style.right = Safe.Right + 8;
				style.top = Safe.Top + 8 + Hud.TabsHeight + 8;
				style.bottom = Safe.Bottom + 8;
				if (sheet.Broad) { style.left = Safe.Left + 8 + SideWidth + 8; style.width = StyleKeyword.Auto; }
				else style.width = PanelWidth;
				return;
			}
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
			if (sheet.Size == SheetSize.Half) style.height = Math.Min(410, Units.y * 0.5f);
			else if (sheet.Size == SheetSize.Fit) style.maxHeight = Units.y - top - bottom;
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
		IPlaces places;
		ITeams teams;
		IErrands errands;
		Lab lab;
		readonly List<IForge> forges = new();

		/// <summary>Listens to whatever systems exist now. Called again every second, because one may be added or replaced after us.</summary>
		void Bind()
		{
			bool same = ReferenceEquals(wallet, Game.Wallet) && ReferenceEquals(inventory, Game.Inventory) && ReferenceEquals(board, Game.Board) && ReferenceEquals(run, Game.Run)
				&& ReferenceEquals(mulligan, Game.Mulligan) && ReferenceEquals(quests, Game.Quests) && ReferenceEquals(achievements, Game.Achievements)
				&& ReferenceEquals(daily, Game.Daily) && ReferenceEquals(compendium, Game.Compendium) && ReferenceEquals(places, Game.Places) && ReferenceEquals(teams, Game.Teams) && ReferenceEquals(errands, Game.Errands) && ReferenceEquals(lab, Game.Lab) && forges.Count == Game.Forges.Count && forges.TrueForAll(f => Game.Forges.TryGetValue(f.Id, out IForge now) && now == f);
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
			if ((errands = Game.Errands) != null)
			{
				errands.Changed += OnErrands;
				errands.CameBack += OnErrand;
			}
			if ((teams = Game.Teams) != null)
			{
				teams.Changed += OnBoard;
				teams.Lit += OnTeam;
			}
			if ((lab = Game.Lab) != null)
			{
				lab.Edited += OnLab;
				lab.Finished += OnTested;
			}
			if ((places = Game.Places) != null)
			{
				places.Changed += OnPlaces;
				places.Levelled += OnPlaceLevel;
				places.GoalDone += OnPlaceGoal;
			}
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
			GameEvents.RoundCleared += OnOpened;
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
			if (errands != null)
			{
				errands.Changed -= OnErrands;
				errands.CameBack -= OnErrand;
			}
			if (inventory != null) inventory.Changed -= OnGems;
			if (board != null) board.Changed -= OnBoard;
			if (run != null) run.Changed -= OnRun;
			if (mulligan != null) mulligan.Changed -= OnPicks;
			if (quests != null) quests.Changed -= OnQuests;
			if (achievements != null) achievements.Changed -= OnAchievements;
			if (daily != null) daily.Changed -= OnDaily;
			if (compendium != null) compendium.Changed -= OnCompendium;
			if (teams != null)
			{
				teams.Changed -= OnBoard;
				teams.Lit -= OnTeam;
			}
			if (lab != null)
			{
				lab.Edited -= OnLab;
				lab.Finished -= OnTested;
			}
			if (places != null)
			{
				places.Changed -= OnPlaces;
				places.Levelled -= OnPlaceLevel;
				places.GoalDone -= OnPlaceGoal;
			}
			foreach (IForge forge in forges) forge.Changed -= OnForge;
			forges.Clear();
			GameEvents.GemLevelled -= OnLevelled;
			GameEvents.GemFused -= OnFused;
			GameEvents.GemDiscovered -= OnDiscovered;
			GameEvents.GemGained -= OnGained;
			GameEvents.FrozenChanged -= OnFrozen;
			GameEvents.StageCleared -= OnStage;
			GameEvents.RoundCleared -= OnOpened;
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
		void OnErrands() => Mark(Dirty.Daily | Dirty.Quests | Dirty.Gems);
		void OnErrand(Errand errand) => Toast(errand.Def.Icon, $"Back from {errand.Def.Title}", true);
		void OnCompendium() => Mark(Dirty.Compendium);
		void OnForge() => Mark(Dirty.Forges);

		/// <summary>The first time the best round reaches a forge. Worked out from the round alone, so there's nothing to save.</summary>
		void OnOpened(int round)
		{
			IForge opened = System.Linq.Enumerable.FirstOrDefault(Game.Forges.Values, f => f.OpensAt == round + 1 && f.IsOpen && (Game.Run?.BestRound ?? 0) == round + 1);
			if (opened == null || Game.Lab != null) return;
			Toast(Look.Icon(opened.Id), $"New: {opened.Name}. {opened.Tagline}.");
			Mark(Dirty.Forges);
		}
		void OnLab() => Mark(Dirty.Lab | Dirty.Run | Dirty.Board | Dirty.Gems);

		void OnTested(LabResult result)
		{
			Mark(Dirty.Lab | Dirty.Run);
			Toast(LabUi.Icon(result), LabUi.Outcome(result), true);
			// Not over what the player is in the middle of.
			if (!Field.Busy && !Cards.Showing) Open(new LabResultsSheet(result));
		}

		/// <summary>Asks the lab a question of the board as it stands.</summary>
		public void LabTest(LabKind kind)
		{
			string why = Game.Lab.WhyNotTest();
			if (why != null) { Refuse(why); return; }
			Field.StopTools();
			Game.Lab.Frozen = false;
			Game.Lab.Test(kind);
			if (!Desk) Close(); // to see it
		}

		/// <summary>The sheet about one owned gem.</summary>
		public Sheet SheetOf(GemInstance gem) => Game.Lab != null ? new LabGemSheet(gem) : new GemSheet(gem);

		PlaceDef besideLast;

		void OnPlaces()
		{
			Mark(Dirty.Places);
			PlaceDef here = places.Here;
			if (here == besideLast || Game.Lab != null) return; // the lab only borrows it
			besideLast = here;
			// The first time only: after that it's an old acquaintance.
			if (here != null && places.Level(here) == 0 && places.Fallen(here) == 0) Toast("map", $"There's a gate to {here.Name}. {here.Rule}");
		}

		void OnTeam(Team team, bool first)
		{
			if (first && Game.Lab == null) Toast(team.Def.Icon, $"{team.Def.Name}{(team.Step == 2 ? " doubled" : "")}! {team.Def.Says(team.Step)}");
		}

		void OnPlaceLevel(PlaceDef place) { if (Game.Lab == null) Toast(place.Icon, $"{place.Name} is level {places.Level(place)}. {PlacesSheet.Gift(place, places.Level(place))}"); }
		void OnPlaceGoal(PlaceDef place, PlaceGoal goal, Reward reward) { if (Game.Lab == null) Toast("trophy", $"{goal.Title}: {Ui.RewardText(reward)}"); }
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
			if (Game.Lab == null) Cards.Defeated();
		}

		void OnFused(GemInstance gem)
		{
			Mark(Dirty.Gems);
			Floaters.Confetti(gem.OnBoard && Field.TileToPanel(gem.Tile, out Vector2 at) ? at : new Vector2(Units.x * (Tall ? 0.5f : 0.35f), Units.y * 0.4f));
		}

		void OnDiscovered(string id)
		{
			if (Game.Lab == null && GemLibrary.TryGet(id, out GemDef def)) Toast("collection", $"New in your collection: {def.Name}");
		}

		void OnGained(GemInstance gem, GrantReason reason)
		{
			Mark(Dirty.Gems);
			if (Game.Lab != null) return;
			if (reason == GrantReason.Trophy) wonZone = true;
			if (reason == GrantReason.Woven && gem != null) Toast("machine_loom", $"The Loom wove a gem: {gem.Def.Name}");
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
				Visible?.Second();
				Hud.Second();
				Side.Second();
				Cards.Returned();
			}
			Flush();
			Frame();
			Field.Watch();
			Tips.Watch();
			Guide.Follow();
			Cards.Next();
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
					// What can't be seen is brought up to date when it can.
					Visible?.Refresh(what);
					Side.Refresh(what);
					Cards.Refresh(what);
					Field.Refresh(what);
					Guide.Refresh(what);
				}
			}
			finally { flushing = false; }
		}

		#endregion Following the game

		#region Sheets

		/// <summary>To another mode or back. This outlives scenes, and the other mode needs another one of it.</summary>
		public void Leave(Mode to)
		{
			if (to == Mode.Lab) LabCopy.Take();
			Destroy(gameObject);
			GameMode.Go(to);
		}

		public void Open(Sheet sheet)
		{
			if (sheet == null) { Close(); return; }
			bool first = Visible == null;
			if (Sheet != Rest) Drop(Sheet, first);
			Sheet = sheet;
			Tips.Hide();
			if (sheet.Stays) SetRest(null);
			else Rest?.Root.Show(false);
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
			Tips.Hide();
			Sheet = null;
			if (Desk && closing.Stays) SetRest(closing);
			else
			{
				Game.Audio?.Sfx("close");
				// What stands behind it is there already, so there's nothing to slide away from.
				Drop(closing, Rest == null);
				if (Rest != null) { Rest.Root.Show(true); Rest.Refresh(Dirty.All); }
				else if (Desk) SetRest(Resting());
			}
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

		/// <summary>One step out of whatever is open: to the sheet before, or to the field.</summary>
		public void StepBack()
		{
			if (Sheet != null && !Sheet.GoBack()) Close();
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

		/// <summary>Moves gems under the flyers' road and says how it went.</summary>
		public bool CoverSky()
		{
			bool moved = Game.Board != null && Game.Board.GuardSky();
			Toast("range", moved ? "Your gems now cover the flyers' road" : "No free plot reaches the flyers' road", true);
			return moved;
		}

		/// <summary>Sends a gem to the place next door, where none stands, and says which.</summary>
		public void MindNextDoor()
		{
			GemInstance sent = Game.Board?.MindNextDoor();
			Toast("map", sent != null ? $"{sent.Def.Name} now stands in {Game.Places?.Here?.Name ?? "the place next door"}" : "No gem can be spared", true);
			Mark(Dirty.Board | Dirty.Places);
		}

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

		/// <summary>True if the key means something else in the lab, or nothing.</summary>
		bool LabKey(KeyCode key)
		{
			switch (key)
			{
				case KeyCode.G: Toggle("gems", () => new LabGemsSheet()); return true;
				case KeyCode.W: Toggle("waves", () => new LabWavesSheet()); return true;
				case KeyCode.E: Toggle("results", () => new LabResultsSheet()); return true;
				case KeyCode.Q: Toggle("setups", () => new LabSetupsSheet()); return true;
				case KeyCode.F: case KeyCode.T: case KeyCode.C: case KeyCode.N: return true;
				default: return false;
			}
		}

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
			if (e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha5) { Hud.SpeedKey(e.keyCode - KeyCode.Alpha0); Flush(); return; }
			if (Game.Lab != null && LabKey(e.keyCode)) { Flush(); return; }
			switch (e.keyCode)
			{
				case KeyCode.Space: Hud.BigButton(); break;
				case KeyCode.R: Field.ToggleRocks(); break;
				case KeyCode.G: Toggle("gems", () => new GemsSheet()); break;
				case KeyCode.F: Toggle("fuse", () => new FuseSheet()); break;
				case KeyCode.E: Toggle("forges", ForgesSheet.Start); break;
				case KeyCode.T: Toggle("menu", () => new TravelSheet()); break;
				case KeyCode.C: Toggle("menu", () => new CollectionSheet()); break;
				case KeyCode.N: if (PlacesSheet.AreOpen) Toggle("menu", () => new PlacesSheet()); break;
				case KeyCode.M: if (Game.Teams != null) Toggle("menu", () => new TeamsSheet()); break;
				case KeyCode.B: Toggle("menu", () => new BestiarySheet()); break;
				case KeyCode.Q: Toggle("goals", () => new GoalsSheet()); break;
				default: return;
			}
			Flush();
		}
	}
}
