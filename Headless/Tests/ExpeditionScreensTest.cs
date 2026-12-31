using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using UnityEngine;
using UnityEngine.UIElements;
using static Play;

/// <summary>
/// The rogue-lite's screens, by finger only: a whole run played through its buttons, then thousands of taps
/// wherever they land. "dump [folder]" writes every screen as HTML for Docs/ui/tools/shoot_unity.py.
/// </summary>
static class ExpeditionScreensTest
{
	static Expedition E => Game.Expedition;

	static int Main(string[] args)
	{
		Shows = false;
		GameMode.Reload = () => { Close(save: false); Open(); };
		if (args.Length > 1 && args[0] == "dump") return Dump(args[1]);
		Door();
		ByFinger();
		Child();
		T("nothing went wrong", Faults.Count == 0, FaultList);
		Forget();
		return Bad;
	}

	static void Door()
	{
		NewDevice();
		GameMode.Go(Mode.Main);
		Open();
		App.Splash.Dismiss();
		App.Open(new MenuSheet());
		T("the way in is shut at first, and says when it opens", Says($"Opens when you clear round {Balance.ExpeditionOpensAt}", App.Sheet.Root));
		Game.Run.GetType().GetMethod("Load").Invoke(Game.Run, new object[] { $"{{\"Stage\":1,\"Round\":0,\"BestRound\":{Balance.ExpeditionOpensAt},\"Core\":1,\"Speed\":1}}" });
		App.Open(new MenuSheet());
		T("then it opens", Tap("Expedition", App.Sheet.Root) && E != null && App != null);
		Settle();
		T("onto the Hall", App.Sheet is HallSheet);
		App.Open(new MenuSheet());
		T("and there's a way back", Tap("Back to your main game", App.Sheet.Root) && E == null);
		App.Splash.Dismiss();
		App.Open(new MenuSheet());
		Tap("Expedition", App.Sheet.Root);
		Settle();
	}

	/// <summary>Until everything that was going to open has.</summary>
	static void Settle()
	{
		for (int i = 0; i < 12; i++) { if (App.Splash.Showing) App.Splash.Dismiss(); UiSim.Pass(App.App, 100); }
	}

	static void ByFinger()
	{
		E.Hall.Give(5000);
		App.Flush();
		Tap("Upgrades", App.Sheet.Root);
		for (int i = 0; i < 60; i++) if (Buttons(App.Sheet.Root).FirstOrDefault(b => b.ClassListContains("btn--go") && b.ClassListContains("btn--cost")) is Button buy) Tap(buy);
		T("every upgrade can be bought by tapping", ExpeditionHall.Rows.All(E.Hall.IsFull), string.Join(",", ExpeditionHall.Rows.Where(r => !E.Hall.IsFull(r)).Select(r => r.Id)));
		Tap("Set out", App.Sheet.Tools());
		HashSet<string> seen = new();
		string[] all = { "RouteSheet", "ComingSheet", "ShopSheet", "CampSheet", "CurioSheet", "card relic", "card cut", "card pick", "card over" };
		// One run may well miss a shop, or end early.
		for (int run = 0; run < 6 && (run == 0 || !all.All(seen.Contains) || E.Hall.BestDepth < 10); run++)
		{
			Settle();
			OneRun(seen);
			if (E.Hall.Runs != run + 1) break;
		}
		T("whole runs by finger, back to the Hall", E.Step == ExpeditionStep.Hall && E.Hall.BestDepth > 9, $"{E.Hall.Runs} runs, {E.Hall.BestDepth} rooms");
		T("and every screen was seen", all.All(seen.Contains), string.Join(", ", all.Where(a => !seen.Contains(a))));
	}

	static void OneRun(HashSet<string> seen)
	{
		if (App.Sheet is not HallSheet) App.Open(new HallSheet());
		Tap("Set out", App.Sheet.Root.Q<VisualElement>(className: "sheet__foot"));
		if (E.Step != ExpeditionStep.Route) Fault("can't set out");
		string last = "";
		int stuck = 0;
		for (int i = 0; i < 3000 && E.Step != ExpeditionStep.Hall && stuck < 6; i++)
		{
			Settle();
			string now = $"{E.Step} {E.Act} {E.Row} {E.HasPick} {E.Outcome.Length} {E.Phase}";
			stuck = now == last ? stuck + 1 : 0;
			last = now;
			seen.Add(App.Cards.Showing ? "card " + App.Cards.Name : App.Sheet?.GetType().Name ?? "field");
			if (App.Cards.Showing)
			{
				VisualElement card = App.Cards.Layer;
				if (App.Cards.Name is "relic" or "cut") Tap(Buttons(card).First(b => b.ClassListContains("row")));
				if (App.Cards.Name == "pick") Tap(Buttons(card).First(b => b.ClassListContains("pick")));
				if (App.Cards.Name == "over" && Buttons(card).FirstOrDefault(b => UiSim.Texts(b).Contains("Go further")) is Button on) { seen.Add("on"); Tap(on); }
				else Tap(Buttons(card).First(b => b.ClassListContains("btn--go")));
			}
			else if (App.Sheet is RouteSheet)
			{
				if (Buttons(App.Sheet.Root).FirstOrDefault(b => b.ClassListContains("room--open")) is Button room && !Says("Go", App.Sheet.Root)) Tap(room);
				if (!Tap("Go", App.Sheet.Root)) Fault("a route with no Go");
			}
			else if (App.Sheet is ShopSheet)
			{
				if (Buttons(App.Sheet.Root).FirstOrDefault(b => b.ClassListContains("btn--cost") && b.ClassListContains("btn--go")) is Button buy) Tap(buy);
				if (!Tap("Leave the shop", App.Sheet.Root)) Fault("no way out of the shop");
			}
			else if (App.Sheet is CampSheet) Tap(E.CoreHealth < E.CoreMaxHealth * 0.6 ? "Rest" : "Train", App.Sheet.Root);
			else if (App.Sheet is CurioSheet)
			{
				if (!Tap("Walk on", App.Sheet.Root)) Tap(Buttons(App.Sheet.Root).Last(b => b.ClassListContains("row") && !b.ClassListContains("row--asleep")));
			}
			else if (E.Step == ExpeditionStep.Fight)
			{
				if (E.Phase == RunPhase.Idle)
				{
					// Fusing and levelling have their own tests; here they only have to keep the run alive.
					new ExpeditionBot().Prepare();
					Tap("Route"); seen.Add(App.Sheet?.GetType().Name); Tap("Get ready");
					Tap("Start");
					if (E.Phase != RunPhase.Fighting) Fault("Start doesn't start");
					Run.Speed = 3;
				}
				for (int s = 0; s < 400 && E.Phase == RunPhase.Fighting; s++) Pass(1);
				Look();
			}
			else if (!Tap("Go on")) Fault($"nothing to tap in {now}");
		}
		if (E.Step != ExpeditionStep.Hall) Fault($"stuck in {last}");
	}

	/// <summary>Taps anything, anywhere, for a long while. Only leaving for the main game is held back.</summary>
	static void Child()
	{
		System.Random dice = new(3);
		string last = "";
		try
		{
			for (int i = 0; i < 6000; i++)
			{
				List<Button> now = Buttons().Where(b => !UiSim.Texts(b).Contains("Back to your main game")).ToList();
				if (now.Count > 0)
				{
					Button button = now[dice.Next(now.Count)];
					last = $"{App.Sheet?.GetType().Name ?? "field"}: {UiSim.Texts(button)}";
					Tap(button);
				}
				if (i % 3 == 0) Pass(1);
				if (i % 40 == 0) { Look(); if (E.Step == ExpeditionStep.Hall && App.Sheet == null) App.Open(new HallSheet()); }
			}
		}
		catch (Exception e) { Fault($"after '{last}': {e.GetType().Name} {e.Message} {e.StackTrace.Split('\n').FirstOrDefault()}"); }
		new Monkey(9).Play(900);
		Look();
		T("six thousand taps wherever they land", E.Hall.Runs > 3, $"{E.Hall.Runs} runs");
	}

	#region Pictures

	static int Dump(string folder)
	{
		Directory.CreateDirectory(folder);
		UiAssets.Loader = path => path.StartsWith("Icons/") && File.Exists($"../Assets/Resources/{path}.png") ? new Texture2D { name = path } : null;
		foreach (var shape in new[] { ("phone", 1170, 2532, 460f), ("landscape", 2532, 1170, 460f), ("desktop", 1920, 1080, 96f) })
		{
			NewDevice();
			GameMode.Go(Mode.Main);
			GameMode.Go(Mode.Expedition);
			(Screen.width, Screen.height, Screen.dpi) = (shape.Item2, shape.Item3, shape.Item4);
			Screen.safeArea = new Rect(0, 0, Screen.width, Screen.height);
			UiSim.Layout(App.App, new Rect(0, 0, App.Units.x, App.Units.y));
			Settle();
			void Shoot(string name)
			{
				Settle();
				App.Mark(Dirty.All);
				App.Flush();
				// The lines are drawn to the measured width, and nothing measures here.
				foreach (RouteMap map in UiSim.Everything(App.App).OfType<RouteMap>()) UiSim.Layout(map, new Rect(0, 0, App.Tall ? 352 : App.Low ? 344 : 392, 558));
				File.WriteAllText(Path.Combine(folder, $"{shape.Item1}_{name}.html"), UiSim.Html(App.App));
			}
			Expedition.Now = () => new DateTime(2026, 12, 31, 20, 0, 0);
			Shoot("exp_hall_first");
			E.Hall.Give(90);
			foreach (HallRow row in ExpeditionHall.Rows.Take(3)) E.Hall.Buy(row);
			string hall = E.Hall.Save();
			E.Hall.Load(hall.Replace("\"OpenHeat\":0", "\"OpenHeat\":2").Replace("\"Runs\":0", "\"Runs\":6").Replace("\"Wins\":0", "\"Wins\":2").Replace("\"BestDepth\":0", "\"BestDepth\":27"));
			foreach (string w in new[] { "EMBER", "OAK", "LANTERN", "PUZZLE" }) E.Words.GetType().GetMethod("Record", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(E.Words, new object[] { w, w != "PUZZLE", w == "OAK" ? 8 : w == "EMBER" ? 3 : 0, w == "PUZZLE" ? 14 : 27, 5200 + 317 * w.Length });
			App.Open(new HallSheet(0, "Ember")); Shoot("exp_hall");
			App.Open(new HallSheet(HallSheet.WordsTab)); Shoot("exp_words");
			App.Open(new HallSheet(HallSheet.FeatsTab)); Shoot("exp_feats");
			App.Open(new HallSheet(HallSheet.UpgradesTab)); Shoot("exp_upgrades");
			E.Hall.Give(5000); // so that the bot gets far enough to see everything
			foreach (HallRow row in ExpeditionHall.Rows) while (E.Hall.Buy(row)) { }
			E.SetOut("ember", 0, "Moonstone");
			App.Close();
			Shoot("exp_route_start");
			ExpeditionBot bot = new() { Dice = new System.Random(2) };
			HashSet<string> done = new();
			void Once(string name, Action open = null) { if (!done.Add(name)) return; open?.Invoke(); Shoot(name); }
			for (int i = 0; i < 300 && E.Step != ExpeditionStep.Over && done.Count < 11; i++)
			{
				if (E.RelicOffer.Count > 0) Once("exp_relic");
				else if (E.CutOffer.Count > 0) Once("exp_cut");
				else if (E.HasPick) Once("exp_pick");
				App.Cards.Close(); App.Cards.Close();
				bot.Pick();
				{
					if (E.Step == ExpeditionStep.Route && E.Act == 0 && E.Row == 3) Once("exp_route", () => App.Open(new RouteSheet()));
					if (E.Act == 1 && E.Row >= 3 && E.Flasks.Count > 0) Once("exp_relics", () => App.Open(new RelicsSheet()));
					if (E.Step == ExpeditionStep.Shop) Once("exp_shop", () => App.Open(new ShopSheet()));
					if (E.Step == ExpeditionStep.Camp) Once("exp_camp", () => App.Open(new CampSheet()));
					if (E.Step == ExpeditionStep.Curio) Once("exp_curio", () => App.Open(new CurioSheet()));
					if (E.Step == ExpeditionStep.Fight && (E.Omen != null || E.Act > 0)) { Once("exp_ready", App.Close); Once("exp_coming", () => App.Open(new ComingSheet())); }
				}
				App.Close();
				bot.Turn();
			}
			if (E.Step != ExpeditionStep.Over) { App.Open(new MenuSheet()); Shoot("exp_menu"); App.Close(); E.Abandon(); }
			App.Cards.Close();
			App.Cards.RunOver(); Shoot("exp_over");
			Close(save: false);
		}
		Console.WriteLine("written to " + folder);
		return 0;
	}

	static VisualElement Tools(this Sheet sheet) => sheet.Root.Q<VisualElement>(className: "sheet__tools");

	#endregion Pictures
}
