using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>Everything that's always there: purse, plaque, chips, tray, bar and the big button.</summary>
	public class Hud
	{
		readonly GameUi ui;
		public readonly VisualElement Root;
		/// <summary>The gap between plaque and tray: where the field shows.</summary>
		public readonly VisualElement Open;
		public readonly VisualElement Tray;

		class Coin { public CurrencyKind Kind; public VisualElement Root; public Label Value; public string Shown; }
		class Item { public string Tab; public Button Button; public Label Badge; public Func<bool> Awake; public bool WasAwake; }

		readonly Coin[] coins = new Coin[3];
		readonly List<Item> items = new();
		readonly VisualElement purse, top, plaque, core, coreFill, chips, main, frame, frost, status, bar, controls, speeds;
		readonly VisualElement lastSide;
		readonly Button menu;
		/// <summary>Speeds on offer, each a button.</summary>
		static int[] Rates => Game.Lab != null ? Lab.Speeds : normal;
		static readonly int[] normal = { 1, 2, 3 };
		readonly Button[] paces = new Button[Rates.Length];
		readonly Label zone, stage, coreValue, statusText, rocksLeft, placed, bigLabel, trayNote;
		readonly BeadRail rounds = new BeadRail(Balance.RoundsPerStage, true);
		readonly Button speed, farm, picks, rocks, big;
		readonly Label speedText, farmText, picksText;
		readonly Icon farmIcon, bigIcon;
		readonly ScrollView wells;

		public Hud(GameUi ui)
		{
			this.ui = ui;
			purse = Ui.Box("purse");
			for (int i = 0; i < 3; i++)
			{
				CurrencyKind kind = (CurrencyKind)i;
				Label value = Ui.Text("0", "coin__value");
				coins[i] = new Coin { Kind = kind, Value = value, Root = Ui.Box(i == 0 ? "coin coin--main" : "coin", Ui.Icon(Look.Icon(kind)), value) };
				purse.Add(coins[i].Root.Tip(() => (Look.Purse(kind).Name, Look.Purse(kind).From)));
			}

			zone = Ui.Text("", "plaque__name");
			stage = Ui.Text("", "plaque__stage");
			coreValue = Ui.Text("", "core__value");
			core = Ui.Box("core", Ui.Icon("core", "icon--sm"), coreValue);
			coreFill = Ui.Box("core-bar__fill");
			plaque = Ui.Box("plaque", Ui.Box("line", zone, stage, Ui.Box("push"), core), Ui.Box("line", Ui.Box("grow", rounds), Ui.Box("core-bar", coreFill)));
			menu = Ui.IconBtn("menu", "menu-btn", () => ui.Toggle("menu", () => new MenuSheet()));
			top = Ui.Box("top", purse, plaque, menu);

			statusText = Ui.Text("");
			status = Ui.Box("status", statusText);
			speedText = Ui.Text("1x", "chip__text");
			farmText = Ui.Text("", "chip__text");
			picksText = Ui.Text("", "chip__text");
			farmIcon = new Icon().Of("push", "icon--sm");
			speed = Ui.Tap("chip", NextSpeed, Ui.Icon("speed", "icon--sm"), speedText);
			farm = Ui.Tap("chip", ToggleFarm, farmIcon, farmText);
			picks = Ui.Tap("chip chip--flag", () => ui.Cards.Pick(), Ui.Icon("gem", "icon--sm"), picksText);
			lastSide = Ui.Box("chips__side chips__side--end", farm);
			chips = Ui.Box("chips", Ui.Box("chips__side", speed), picks, lastSide);
			speeds = Ui.Box("seg speeds");
			for (int i = 0; i < paces.Length; i++)
			{
				int pace = Rates[i], key = i + 1;
				paces[i] = Ui.Tap("seg__item", () => SetSpeed(pace), Ui.Text(pace + "x"));
				speeds.Add(paces[i].Tip(() => ($"{pace}x speed", Game.Run != null && pace > Game.Run.MaxSpeed ? "Not open yet" : $"Press {key}")));
			}
			controls = Ui.Box(Game.Lab != null ? "controls controls--lab" : "controls", speeds);
			ui.Side.Command.Add(controls);
			Open = Ui.Box("mid", status, chips);

			rocksLeft = Ui.Text("", "tray__tool-text");
			rocks = Ui.Tap("tray__tool", () => ui.Field.ToggleRocks(), Ui.Icon("rock"), rocksLeft);
			wells = new ScrollView(ScrollViewMode.Horizontal).With("tray__strip");
			wells.horizontalScrollerVisibility = wells.verticalScrollerVisibility = ScrollerVisibility.Hidden;
			wells.contentContainer.With("tray__cells");
			trayNote = Ui.Text("", "tray__empty");
			placed = Ui.Text("", "tray__count-n");
			Tray = Ui.Box("tray", rocks, wells, trayNote, Ui.Box("tray__count", placed, Ui.Text("placed", "tray__count-t")));

			main = Ui.Box("hud__main", top, Open, Tray);
			bar = Ui.Box("bar");
			bool lab = Game.Lab != null;
			if (lab) AddItem(bar, "gems", "Gems", "gem", () => new LabGemsSheet(), () => true);
			else AddItem(bar, "gems", "Gems", "gem", () => new GemsSheet(), () => true);
			if (lab) AddItem(bar, "waves", "Waves", "kill", () => new LabWavesSheet(), () => true);
			else AddItem(bar, "fuse", "Fuse", "fuse", () => new FuseSheet(), () => Best > 0 || (Game.Inventory != null && Game.Inventory.All.Count >= 2));
			bigIcon = new Icon().Of("play", "icon--lg");
			bigLabel = Ui.Text("", "big__label");
			big = Ui.Tap("big", BigButton, bigIcon, bigLabel, Ui.Key("Space"));
			bar.Add(big);
			if (lab) AddItem(bar, "results", "Results", "dps", () => new LabResultsSheet(), () => true, "E");
			else AddItem(bar, "forges", "Forges", "forge", ForgesSheet.Start, () => Best >= 1, "E");
			if (lab) AddItem(bar, "setups", "Setups", "storage", () => new LabSetupsSheet(), () => true, "Q");
			else AddItem(bar, "goals", "Goals", "goals", () => new GoalsSheet(), () => Best >= 2, "Q");
			purse.Show(!lab);
			if (lab) ui.Side.Purse.Add(Ui.Box("side__lab", Ui.Text("Test lab", "display"), Ui.Text("Nothing here touches your game", "small"), Ui.Btn("Back to my game", "mt8", () => ui.Leave(Mode.Main))));

			frame = Ui.Box("layer hud", ui.Side.Root, main, bar);
			ui.Side.Root.Show(false);
			frost = Ui.Box("frost gone");
			Root = Ui.Box("layer", frost, frame);
			foreach (VisualElement see in new[] { Root, frame, frost, main, top, purse, plaque, Open, chips, status }) see.pickingMode = PickingMode.Ignore;
			foreach (VisualElement side in chips.Children()) if (!(side is Button)) side.pickingMode = PickingMode.Ignore;
		}

		static int Best => Game.Run?.BestRound ?? 0;

		void AddItem(VisualElement bar, string tab, string name, string icon, Func<Sheet> make, Func<bool> awake, string key = null)
		{
			Label badge = Ui.Text("", "badge");
			Button button = Ui.Tap("bar__item", () => ui.Toggle(tab, make), Ui.Icon(icon, "icon--lg"), Ui.Text(name, "bar__label"), Ui.Key(key ?? name.Substring(0, 1)), badge);
			items.Add(new Item { Tab = tab, Button = button, Badge = badge, Awake = awake });
			bar.Add(button);
		}

		/// <summary>Kept clear of notches and rounded corners; the frost behind it covers the whole screen.</summary>
		public VisualElement Padded => frame;

		public void Arrange()
		{
			// The same parts, moved to where a computer has room for them.
			bool there = big.parent == ui.Side.Command;
			if (ui.Desk != there)
			{
				if (ui.Desk)
				{
					ui.Side.Purse.Add(purse);
					ui.Side.Command.Insert(0, big);
					controls.Add(farm);
					bar.Add(menu);
				}
				else
				{
					top.Insert(0, purse);
					top.Add(menu);
					lastSide.Add(farm);
					bar.Insert(2, big);
				}
				ui.Side.Root.Show(ui.Desk);
			}
			ui.Side.Root.style.width = ui.SideWidth;
			if (ui.Desk)
			{
				main.style.marginRight = ui.PanelWidth + 8;
				bar.style.width = ui.PanelWidth;
				bar.style.top = 8 + ui.Safe.Top;
				bar.style.right = 8 + ui.Safe.Right;
			}
			else main.style.marginRight = bar.style.width = bar.style.top = bar.style.right = StyleKeyword.Null;
			wells.mode = ui.Low ? ScrollViewMode.Vertical : ScrollViewMode.Horizontal;
			Docked(ui.Sheet);
		}

		/// <summary>On a phone a sheet takes the place of the tray and chips, and a tall one of the plaque too. In wide view the HUD moves aside instead.</summary>
		public void Docked(Sheet sheet)
		{
			bool cover = sheet != null && ui.Tall;
			Tray.visible = !cover;
			chips.visible = !cover && !ui.Field.Dragging;
			status.visible = !cover || sheet.Size == SheetSize.Half;
			plaque.visible = !cover || sheet.Size == SheetSize.Half;
			frame.EnableInClassList("hud--docked", sheet != null && !ui.Tall && !ui.Desk);
			sheet ??= ui.Rest;
			menu.EnableInClassList("menu-btn--on", ui.Desk && sheet?.Tab == "menu");
			foreach (Item item in items) item.Button.EnableInClassList("bar__item--on", sheet != null && sheet.Tab == item.Tab);
		}

		#region Doing

		public void BigButton()
		{
			IRunLoop run = Game.Run;
			if (run == null) return;
			if (Game.Lab is { Testing: false }) { ui.LabTest(LabKind.Test); return; }
			if (run.Phase == RunPhase.Defeated) { ui.Cards.Dismiss(); run.StartRun(); }
			else if (run.Phase == RunPhase.Idle)
			{
				if (Game.Inventory != null && !Game.Inventory.OnBoard.Any()) { ui.Refuse("Put a gem on the field first"); return; }
				run.Frozen = false;
				run.StartRun();
			}
			else run.Frozen = !run.Frozen;
			if (!run.Frozen) ui.Field.StopTools();
			ui.Mark(Dirty.Run);
		}

		/// <summary>The next of the speeds that are open, round to the first.</summary>
		public void NextSpeed()
		{
			if (Game.Run == null) return;
			int next = Array.FindIndex(Rates, r => r > Game.Run.Speed);
			SetSpeed(next < 0 || Rates[next] > Game.Run.MaxSpeed ? Rates[0] : Rates[next]);
		}

		/// <summary>The one on this key, counted from 1.</summary>
		public void SpeedKey(int key) { if (key <= Rates.Length) SetSpeed(Rates[key - 1]); }

		public void SetSpeed(int value)
		{
			if (Game.Run == null) return;
			if (value > Game.Run.MaxSpeed) { ui.Refuse($"{value}x isn't open yet"); return; }
			Game.Run.Speed = value;
			ui.Mark(Dirty.Run);
		}

		/// <summary>When a tap on Push last asked whether the player means it.</summary>
		float askedToFarm = float.NegativeInfinity;

		void ToggleFarm()
		{
			if (Game.Run == null) return;
			if (Game.Lab != null) { Game.Lab.Stop(); return; }
			// Farming starts another stage, and coming back starts this one over: a slip would cost every round cleared in it.
			if (!Game.Run.Farming && Game.Run.RoundInStage > 0 && Time.unscaledTime - askedToFarm > 4)
			{
				askedToFarm = Time.unscaledTime;
				ui.Toast("farm", $"You'd leave this stage at round {Game.Run.RoundInStage + 1}. {ui.Press} again to farm", true);
				return;
			}
			askedToFarm = float.NegativeInfinity;
			Game.Run.Farming = !Game.Run.Farming;
			ui.Toast(Game.Run.Farming ? "farm" : "push", Game.Run.Farming ? "Repeating the best stage you've cleared" : "Pushing on");
			ui.Mark(Dirty.Run);
		}

		#endregion Doing

		#region Showing

		public void Refresh(Dirty what)
		{
			if ((what & (Dirty.Money | Dirty.Prefs)) != 0) Money();
			if ((what & (Dirty.Run | Dirty.Board | Dirty.Prefs | Dirty.Gems)) != 0) Run();
			// The forges too: a slot, a cabinet or a rock bought at the Architect's Table counts from then on.
			if ((what & (Dirty.Gems | Dirty.Board | Dirty.Prefs | Dirty.Forges)) != 0) Wells();
			if ((what & (Dirty.Run | Dirty.Board | Dirty.Prefs | Dirty.Forges | Dirty.Quests)) != 0) RockTool();
			if ((what & (Dirty.Picks | Dirty.Run)) != 0) Picks();
			Badges(what);
		}

		void Money()
		{
			int shown = 0;
			foreach (Coin coin in coins)
			{
				ddouble amount = Game.Wallet?.Get(coin.Kind) ?? 0;
				// Dust and Prisms appear with the first one earned, and stay.
				bool show = coin.Kind == CurrencyKind.Gold || amount > 0 || coin.Shown != null || Best > 5;
				coin.Root.Show(show);
				if (!show) continue;
				shown++;
				string text = Fmt.Num(amount);
				if (coin.Shown != null && text != coin.Shown && coin.Kind != CurrencyKind.Gold) Bump(coin.Root);
				coin.Shown = text;
				coin.Value.Say(text);
			}
			purse.EnableInClassList("purse--one", shown == 1);
		}

		static void Bump(VisualElement coin)
		{
			coin.AddToClassList("coin--bump");
			coin.schedule.Execute(() => coin.RemoveFromClassList("coin--bump")).StartingIn(120);
		}

		void Run()
		{
			IRunLoop run = Game.Run;
			big.Show(run != null);
			plaque.Show(run != null);
			status.Show(run != null);
			speed.Show(run != null && run.MaxSpeed > 1 && !ui.Desk);
			speeds.Show(run != null && run.MaxSpeed > 1);
			farm.Show(run != null && (Game.Lab != null ? Game.Lab.Testing : run.BestRound >= Balance.RoundsPerStage));
			if (run == null) return;

			zone.Say((run.Zone?.Name ?? "") + (run.Lap > 0 ? " " + Look.Roman(run.Lap + 1) : ""));
			if (Game.Lab != null) { zone.Say(run.Zone?.Name ?? ""); stage.Say(LabUi.Round(run.GlobalRound)); }
			else stage.Say($"{run.StageInZone + 1}-{run.RoundInStage + 1}");
			rounds.Set(run.RoundInStage, run.Phase == RunPhase.Fighting || run.Phase == RunPhase.Between ? (run.WaveInRound + 0.5f) / Balance.WavesPerRound : 0);
			double most = Math.Max(1, run.CoreMaxHealth);
			coreValue.Say($"{Fmt.Num(Math.Ceiling(Math.Max(0, run.CoreHealth)))} of {Fmt.Num(Math.Ceiling(most))}");
			core.EnableInClassList("core--low", run.CoreHealth < most * 0.35);
			Ui.SetMeter(coreFill, run.CoreHealth / most);

			(string label, string icon, string paint) = run.Phase switch
			{
				RunPhase.Defeated => ("Try again", "retry", "big--retry"),
				RunPhase.Idle => (Game.Lab != null ? "Test" : "Start", "play", ""),
				_ => run.Frozen ? ("Resume", "play", "") : ("Freeze", "freeze", "big--freeze"),
			};
			bigLabel.Say(label);
			bigIcon.Of(icon, "icon--lg");
			big.EnableInClassList("big--freeze", paint == "big--freeze");
			big.EnableInClassList("big--retry", paint == "big--retry");

			bool frozen = run.Frozen && run.Phase != RunPhase.Idle && run.Phase != RunPhase.Defeated;
			frost.Show(frozen);
			status.EnableInClassList("status--frozen", frozen || ui.Field.Rocks || ui.Field.Holding != null);
			statusText.Say(ui.Field.Prompt ?? (frozen ? "Frozen. Move anything you like" : Status(run)));

			speedText.Say(run.Speed + "x");
			for (int i = 0; i < paces.Length; i++)
			{
				paces[i].Show(run.MaxSpeed > 1);
				paces[i].EnableInClassList("seg__item--on", run.Speed == Rates[i]);
				paces[i].EnableInClassList("seg__item--shut", Rates[i] > run.MaxSpeed);
			}
			farmText.Say(Game.Lab != null ? "Stop" : run.Farming ? "Farm" : "Push");
			farmIcon.Of(Game.Lab != null ? "close" : run.Farming ? "farm" : "push", "icon--sm");
		}

		static string Status(IRunLoop run)
		{
			if (Game.Lab != null) return LabStatus(Game.Lab);
			switch (run.Phase)
			{
				case RunPhase.Idle: return Game.Inventory != null && !Game.Inventory.OnBoard.Any() ? "Place a gem, then start" : "Ready when you are";
				case RunPhase.Defeated: return "The Core broke";
				case RunPhase.Between: return run.Sweeping ? "Sweeping past what you've outgrown" : "Next round coming";
				default:
					string wave = $"{(run.RoundInStage == Balance.RoundsPerStage - 1 ? "Boss round, wave" : "Wave")} {run.WaveInRound + 1} of {Balance.WavesPerRound}";
					return run.EnemiesLeft > 0 ? $"{wave}, {run.EnemiesLeft} left" : wave;
			}
		}

		static string LabStatus(Lab lab)
		{
			if (!lab.Testing) return lab.WhyNotTest() ?? $"Ready to test against {LabUi.Against(lab.Setup).ToLowerInvariant()}";
			string wave = $"wave {lab.WaveInRound + 1} of {Balance.WavesPerRound}";
			return lab.Kind switch
			{
				LabKind.Climb => $"Try {lab.Try}: does it hold {LabUi.Round(lab.GlobalRound).ToLowerInvariant()}? {char.ToUpperInvariant(wave[0]) + wave.Substring(1)}",
				LabKind.Strength => $"Try {lab.Try}: is {LabUi.Times(lab.TryPower)} attack enough? {char.ToUpperInvariant(wave[0]) + wave.Substring(1)}",
				_ => lab.Setup.Waves == LabWaves.Dummies ? $"{Math.Ceiling(Math.Max(0, Lab.DummySeconds - lab.Seconds))} s to go" : $"Testing, {wave}, {lab.EnemiesLeft} left",
			};
		}

		const int MostWells = 40;

		static GemWell Hint(GemWell well) => well.Tip(() => Look.About(well.Gem));

		public const float TabsHeight = 56;
		public bool IsAwake(string tab) => items.Find(i => i.Tab == tab).WasAwake;

		void Wells()
		{
			IInventory inventory = Game.Inventory;
			Tray.Show(inventory != null);
			if (inventory == null) return;

			List<GemInstance> spare = inventory.Stored.OrderByDescending(g => g.IsNew).ThenByDescending(g => g.Def.Tier).ThenByDescending(g => g.Level).ToList();
			if (Game.Lab != null) spare = LabGemsSheet.Shown().Select(Game.Lab.Sample).ToList();
			foreach (GemInstance gem in inventory.Overflow) if (!spare.Contains(gem)) spare.Add(gem);
			// Nobody scrolls further along the tray than this; the Gems sheet has them all.
			int spares = spare.Count;
			if (spares > MostWells) spare.RemoveRange(MostWells, spares - MostWells);
			while (wells.childCount > spare.Count) wells.RemoveAt(wells.childCount - 1);
			while (wells.childCount < spare.Count) wells.Add(Hint(ui.Field.Draggable(new GemWell())));
			for (int i = 0; i < spare.Count; i++)
			{
				GemWell well = (GemWell)wells[i];
				well.Show(spare[i]);
				well.EnableInClassList("well--sel", ui.Field.Holding == spare[i]);
				well.EnableInClassList("well--held", ui.Field.Dragged == spare[i]);
			}
			wells.Show(spare.Count > 0);
			trayNote.Show(spare.Count == 0 && !ui.Low);
			trayNote.Say(inventory.All.Count == 0 ? "Your gems will wait here" : "Every gem is on the field");
			placed.Say(Game.Lab != null ? inventory.OnBoard.Count().ToString() : $"{inventory.OnBoard.Count()} of {inventory.BoardSlots}");
		}

		void RockTool()
		{
			rocks.Show(Game.Board != null && Game.Board.RockLimit > 0 && (Best > 0 || Game.Lab != null || ui.Guide.Wants("rock")));
			if (Game.Board != null) rocksLeft.Say(Game.Lab != null ? $"{Game.Board.RocksPlaced} laid" : $"{Math.Max(0, Game.Board.RockLimit - Game.Board.RocksPlaced)} left");
		}

		void Picks()
		{
			int waiting = Game.Mulligan?.PendingPicks ?? 0;
			picks.Show(waiting > 0);
			picksText.Say(waiting > 1 ? $"Pick {waiting} gems" : "Pick a gem");
		}

		Dirty badgesDue;

		/// <summary>Counting walks every forge and recipe, so what changes with every kill only gets it recounted once a second.</summary>
		void Badges(Dirty what)
		{
			badgesDue |= what;
			if ((what & ~(Dirty.Money | Dirty.Run | Dirty.Compendium)) != 0) Count();
		}

		public void Second()
		{
			if (badgesDue != Dirty.None) Count();
		}

		/// <summary>What can change each count. The rest is left as it was: a kill can't make a new fusion.</summary>
		static Dirty Behind(string tab) => tab switch
		{
			"gems" => Dirty.Gems,
			"fuse" => Dirty.Gems | Dirty.Forges,
			"forges" => Dirty.Money | Dirty.Gems | Dirty.Board | Dirty.Run | Dirty.Forges,
			_ => ~(Dirty.Gems | Dirty.Board | Dirty.Forges | Dirty.Prefs),
		};

		void Count()
		{
			Dirty changed = badgesDue;
			badgesDue = Dirty.None;
			foreach (Item item in items)
			{
				bool awake = item.Awake() || ui.Guide.Wants(item.Tab);
				item.Button.EnableInClassList("bar__item--asleep", !awake);
				item.Button.SetEnabled(awake);
				if (awake == item.WasAwake && (changed & Behind(item.Tab)) == 0) continue;
				item.WasAwake = awake;
				int n = !awake ? 0 : item.Tab switch
				{
					"gems" => Game.Inventory?.All.Count(g => g.IsNew) ?? 0,
					"fuse" => Game.Fusion?.Available().Count ?? 0,
					"forges" => Game.Forges.Values.Count(ForgesSheet.HasWork),
					"goals" => GoalsSheet.Waiting,
					_ => 0,
				};
				item.Badge.Show(n > 0);
				item.Badge.Say(n > 99 ? "99" : n.ToString());
			}
		}

		public VisualElement Target(string key) => key switch
		{
			"tray" => wells.childCount > 0 ? wells[0] : Tray,
			"start" or "freeze" => big,
			"rock" => rocks,
			"speed" => ui.Desk && Game.Run != null ? paces[Game.Run.Speed % Math.Clamp(Game.Run.MaxSpeed, 1, paces.Length)] : speed,
			"farm" => farm,
			"pick" => picks,
			_ => items.FirstOrDefault(i => i.Tab == key)?.Button,
		};

		public void Dragging(bool dragging)
		{
			chips.visible = !dragging && !(ui.Sheet != null && ui.Tall);
			Tray.EnableInClassList("tray--drop", dragging && ui.Field.Dragged != null && ui.Field.Dragged.OnBoard);
		}

		#endregion Showing
	}
}
