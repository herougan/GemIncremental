// The Arena as the player gets it: in from the main game's menu, battles fought by tapping, codes between two
// devices, quitting half way, and what comes back to the main game. "dump <folder>" writes its screens as HTML for
// Docs/ui/tools/shoot_unity.py instead.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using UnityEngine;
using UnityEngine.UIElements;
using static Play;

static class ArenaTest
{
	static Arena A => Game.Arena;

	static int Main(string[] args)
	{
		Shows = false;
		GameMode.Reload = () => { Close(save: false); Open(); };
		if (args.Length > 1 && args[0] == "dump") return Dump(args[1]);
		Door();
		ByFinger();
		Planning();
		TwoDevices();
		Quitting();
		Codes();
		Pay();
		Child();
		T("nothing went wrong", Faults.Count == 0, FaultList);
		Forget();
		return Bad;
	}

	#region Help

	static void Settle()
	{
		for (int i = 0; i < 8; i++) { if (App.Splash.Showing) App.Splash.Dismiss(); UiSim.Pass(App.App, 100); }
	}

	static void MainAt(int best) => Game.Run.GetType().GetMethod("Load").Invoke(Game.Run, new object[] { $"{{\"Stage\":1,\"Round\":0,\"BestRound\":{best},\"Core\":1,\"Speed\":1}}" });

	/// <summary>A device with the Arena open and a name given.</summary>
	static void Fresh(string name = "Tester")
	{
		GameMode.Go(Mode.Main);
		NewDevice();
		GameMode.Go(Mode.Arena);
		Settle();
		App.Cards.Close();
		A.Book.Name = name;
	}

	static void Watch(double most = 400) { for (double s = 0; s < most && A.Fighting; s++) Pass(1); }
	static void Skip() { A.Skipping = true; while (A.Rush(1000)) { } }

	static bool Hit(Button button) { Tap(button); return true; }

	static string Told(ArenaResult r) => string.Join(" ", new[] { r.Mine, r.Theirs, r.MyGround, r.TheirGround }.Select(v => v.ToString("0.######", CultureInfo.InvariantCulture)));

	#endregion Help

	static void Door()
	{
		NewDevice();
		App.Splash.Dismiss();
		App.Open(new MenuSheet());
		T("the way in is shut at first, and says when it opens", Says($"Opens when you clear round {Balance.ArenaOpensAt}", App.Sheet.Root));
		MainAt(Balance.ArenaOpensAt);
		App.Open(new MenuSheet());
		T("then it opens", Tap("Arena", App.Sheet.Root) && A != null && App != null);
		Settle();
		T("and asks who you are", App.Cards.Name == "duellist");
		Tap("That's me", App.Cards.Layer);
		T("an empty name isn't one", App.Cards.Showing);
		UiSim.Everything(App.Cards.Layer).OfType<TextField>().First().value = "  Jo<b> ";
		Tap("That's me", App.Cards.Layer);
		T("a name is cleaned of markup", A.Book.Name == "Job" && !App.Cards.Showing, A.Book.Name);
		App.Open(new MenuSheet());
		T("there's a way back", Tap("Back to your main game", App.Sheet.Root) && A == null && Game.Run is RunLoop && Run.BestRound == Balance.ArenaOpensAt);
		App.Splash.Dismiss();
		GameMode.Go(Mode.Arena);
		Settle();
		T("and it isn't asked twice", A.Book.Name == "Job" && !App.Cards.Showing);
	}

	static void ByFinger()
	{
		Fresh();
		T("a first defence and warband are there to start from", A.WhyNotFight == null, A.WhyNotFight);
		T("the big button leads to the rivals", Tap("Fight", App.Hud.Root) && App.Sheet is RivalsSheet);
		int rating = A.Book.Rating;
		T("a battle begins with one tap", A.Step == ArenaStep.Camp && Hit(Buttons(App.Sheet.Root).Last(b => b.text == "Fight")) && A.Step == ArenaStep.Attack, A.Step);
		Pass(4);
		T("the status says what's going on", Says("You attack. Wave 1", App.Hud.Root), UiSim.Texts(App.Hud.Root));
		T("nothing may be moved now", Game.Board.WhyNotPlace(Game.Inventory.All[0], default) != null && Tap("Freeze") && Run.Frozen && Tap("Resume") && !Run.Frozen);
		if (App.Sheet == null) App.Open(new BattleSheet());
		Look();
		Watch();
		Settle();
		T("watched to the end, the card says how it went", A.Step == ArenaStep.Over && App.Cards.Name == "outcome" && Says(A.Result.Outcome > 0 ? "You won" : A.Result.Outcome < 0 ? "You lost" : "A draw", App.Cards.Layer), A.Step);
		T("a rated battle moves the rating", A.Book.Rating == rating + A.Result.Change && A.Result.Change != 0, A.Result.Change);
		Tap("Go on", App.Cards.Layer);
		Settle();
		T("and then it's home again, with my own gems", A.Step == ArenaStep.Camp && !App.Cards.Showing && Game.Inventory.OnBoard.Count() == A.Mine.Gems.Count);
		T("the result is kept", A.Book.History.Count == 1);
		Read();
		void Tapped(Func<bool> tap) { if (!tap()) Fault("a tap that found nothing"); }
		App.Open(new RivalsSheet());
		Tapped(() => Tap("Results", App.Sheet.Root));
		Tapped(() => Tap("Again", App.Sheet.Root));
		T("a past rival can be looked over again", App.Sheet is RivalSheet, ArenaSetup.TryRead(A.Book.History[0].Code, out _, out string broken) ? UiSim.Texts(App.App) : broken);
	}

	static void Planning()
	{
		Fresh();
		App.Open(new WarbandSheet());
		string first = A.Mine.Band[0].Enemy;
		Tap(Buttons(App.Sheet.Root).First(b => b.ClassListContains("row")));
		T("a wave opens", App.Sheet is WaveSheet);
		EnemyAffix charm = A.Book.Charms.First(c => c.Fits(A.Mine.Band[0].Def));
		Tap(charm.Name, App.Sheet.Root);
		T("a charm goes on", A.Mine.Band[0].Charm == charm.Id);
		EnemyDef other = A.Book.Enemies.First(e => e.Role == EnemyRole.Common && A.Mine.Band.All(w => w.Enemy != e.Id));
		Tap(other.Name, App.Sheet.Root);
		T("another enemy leads it", A.Mine.Band[0].Enemy == other.Id);
		string second = A.Mine.Band[1].Enemy;
		A.Send(0, second);
		T("one that's in the band already swaps", A.Mine.Band[0].Enemy == second && A.Mine.Band[1].Enemy == other.Id);

		GemInstance gem = Game.Inventory.OnBoard.First();
		int had = A.Mine.Gems.Count;
		Game.Board.Store(gem);
		T("what's taken off the field is off the setup", A.Mine.Gems.Count == had - 1);
		T("grounds keep their own gems", A.GoTo("desert") && A.Mine.Gems.Count > 0 && A.GoTo("forest") && A.Mine.Gems.Count == had - 1, $"{A.Mine.Ground} {A.Mine.Gems.Count}");
		T("a ground of a higher league stays shut", !A.GoTo(ArenaGrounds.All[11].Id));
		string code = A.Mine.Code();
		Away(TimeSpan.FromDays(3));
		Settle();
		T("all of it is there three days later", A.Mine.Code() == code && GameMode.Now == Mode.Arena);
		foreach (GemInstance g in Game.Inventory.OnBoard.ToList()) Game.Board.Store(g);
		App.Open(new RivalsSheet());
		Tap("To fight", App.Sheet.Root);
		Tap(Buttons(App.Sheet.Root).First(b => b.text == "Fight"));
		T("no battle with an empty field", A.Step == ArenaStep.Camp);
	}

	/// <summary>Two players, each with the other's code: one watches at 1x with everything shown, the other skips. They must agree.</summary>
	static void TwoDevices()
	{
		Fresh("Ann");
		ArenaSetup ann = ArenaRivals.OfWord("ann"), bob = ArenaRivals.OfWord("bob");
		ArenaResult Fight(ArenaSetup me, ArenaSetup them, bool watch)
		{
			Fresh("Me");
			A.Book.Ground = me.Ground;
			A.Mine.Gems = new(me.Gems);
			A.Mine.Rocks = new(me.Rocks);
			for (int i = 0; i < me.Band.Length; i++) { A.Mine.Band[i].Enemy = me.Band[i].Enemy; A.Mine.Band[i].Charm = me.Band[i].Charm; }
			if (!A.Fight(A.Book.Invite(them.Code(), out string why))) { Fault("can't fight a code: " + why + A.WhyNotFight); return new ArenaResult(); }
			if (watch) { Shows = true; Run.Speed = 1; Watch(); Shows = false; }
			else Skip();
			return A.Result ?? new ArenaResult();
		}
		ArenaResult a = Fight(ann, bob, true), b = Fight(bob, ann, false), c = Fight(ann, bob, false);
		T("watched or skipped, it ends the same", Told(a) == Told(c), $"{Told(a)} / {Told(c)}");
		T("and both players see the same battle", a.Mine == b.Theirs && a.Theirs == b.Mine && a.Outcome == -b.Outcome, $"{Told(a)} / {Told(b)}");
		T("a friend's battle moves no rating", a.Change == 0 && A.Book.Rating == Balance.ArenaStartRating);
	}

	static void Quitting()
	{
		Fresh();
		ArenaRival rival = A.Book.House[3];
		string name = rival.Name;
		A.Fight(rival);
		Pass(20);
		Away(TimeSpan.FromMinutes(5), save: false);
		Settle();
		T("killed half way, the battle is on again from its start", A.Step == ArenaStep.Attack && A.Rival.Name == name && A.WavesSent <= 1, $"{A.Step} {A.Rival?.Name}");
		T("and it's counted once", A.Book.History.Count == 0);
		A.GiveUp();
		T("giving up is losing", A.Result.Outcome < 0 && A.Result.Change < 0 && A.Book.Lost == 1);
		Settle();
		App.Cards.Close();
		Settle();
		Away(TimeSpan.FromMinutes(5));
		Settle();
		T("then it's over for good", A.Step == ArenaStep.Camp && A.Book.Lost == 1 && A.Book.House.All(r => r.Name != name || r.Setup.Rating != rival.Setup.Rating));
	}

	static void Codes()
	{
		Fresh();
		int good = 0, all = 0;
		foreach (string word in new[] { "slime", "42", "日本", "Straße", "opal", "zz top", "a", "The Longest Name 18" })
		{
			ArenaSetup setup = ArenaRivals.OfWord(word);
			all++;
			if (setup.Problem() == null && ArenaSetup.TryRead("look: \n " + setup.Code().Insert(40, "\n") + " beat me!", out ArenaSetup back, out _) && back.Code() == setup.Code()) good++;
			else Console.WriteLine($"  {word}: {setup.Problem()}");
		}
		T("any word makes a fair setup, and it survives a messenger", good == all, $"{good} of {all}");
		string code = A.Mine.Code();
		System.Random dice = new(5);
		int fooled = 0;
		for (int i = 0; i < 3000; i++)
		{
			char[] broken = code.ToCharArray();
			for (int k = dice.Next(1, 4); k > 0; k--) broken[dice.Next(9, broken.Length)] = (char)dice.Next(33, 126);
			string text = new(broken);
			if (text != code && ArenaSetup.TryRead(text.Substring(0, dice.Next(8) == 0 ? dice.Next(text.Length) : text.Length), out ArenaSetup read, out _) && read.Problem() != null) fooled++;
		}
		T("three thousand damaged codes, and none gets a bad setup in", fooled == 0, fooled);
		T("a damaged code isn't taken for a word", A.Book.Invite(code.Substring(0, code.Length - 9), out string why) == null && why != null, why);
		ArenaRival again = A.Book.Invite("slime", out _);
		T("the same word is the same rival", again == A.Book.Invite("Slime ", out _) && A.Book.Friends.Count == 1, A.Book.Friends.Count);
		App.Open(new FriendsSheet());
		GUIUtility.systemCopyBuffer = "";
		Tap("Copy my code", App.Sheet.Root);
		T("my code is copied", GUIUtility.systemCopyBuffer == A.Mine.Code());
		T("the rival of the day is the same for everyone", ArenaRivals.OfDay(Now).Code() == ArenaRivals.OfDay(Now.Date).Code() && ArenaRivals.OfDay(Now).Code() != ArenaRivals.OfDay(Now.AddDays(1)).Code());
	}

	/// <summary>Wins are paid in the main game, once.</summary>
	static void Pay()
	{
		GameMode.Go(Mode.Main);
		NewDevice();
		MainAt(Balance.ArenaOpensAt);
		double Dust() => (double)Game.Wallet.Get(CurrencyKind.Dust);
		double before = Dust();
		GameMode.Go(Mode.Arena);
		Settle();
		App.Cards.Close();
		A.Book.Name = "Payee";
		int fights = 0, paid = 0;
		for (; fights < 40 && paid < Balance.ArenaPaidWins + 1; fights++)
		{
			int left = A.Book.PaidLeft;
			A.Fight(A.Book.House[0]);
			Skip();
			if (A.Result.Outcome > 0) paid++;
			if (A.Result.Paid != (A.Result.Outcome > 0 && left > 0)) Fault("paid wrongly");
			A.GoHome();
		}
		T("only the first wins of a day pay", A.Book.PaidWins == Balance.ArenaPaidWins && A.Book.PaidLeft == 0, $"{A.Book.PaidWins} of {paid} wins in {fights} battles");
		App.Open(new MenuSheet());
		Tap("Back to your main game", App.Sheet.Root);
		App.Splash.Dismiss();
		double after = Dust();
		T("the main game pays for them", after > before, $"{before} to {after} dust");
		Pass(3);
		T("and says so", UiSim.Texts(App.App).Contains("From the Arena"));
		Away(TimeSpan.Zero);
		T("once", Dust() == after, $"{after} to {Dust()}");
		GameMode.Go(Mode.Arena);
		GameMode.Go(Mode.Main);
		T("also after another visit", Dust() == after);
		Now += TimeSpan.FromDays(1);
		GameMode.Go(Mode.Arena);
		T("a new day pays again", A.Book.PaidLeft == Balance.ArenaPaidWins);
	}

	/// <summary>Taps anything, anywhere, for a long while, on a phone and on a computer. Only leaving is held back.</summary>
	static void Child()
	{
		int battles = 0;
		foreach (bool desk in new[] { false, true })
		{
			Fresh();
			if (desk) Desktop();
			System.Random dice = new(3);
			string last = "";
			try
			{
				for (int i = 0; i < 2500; i++)
				{
					List<Button> now = Buttons().Where(b => !UiSim.Texts(b).Contains("Back to your main game")).ToList();
					if (now.Count > 0)
					{
						Button button = now[dice.Next(now.Count)];
						last = $"{App.Visible?.GetType().Name ?? "field"}: {UiSim.Texts(button)}";
						Tap(button);
					}
					if (i % 3 == 0) Pass(1);
					if (i % 40 == 0) { Look(); Read(); }
					if (A.Fighting && dice.Next(40) == 0) Skip();
				}
			}
			catch (Exception e) { Fault($"after '{last}': {e.GetType().Name} {e.Message} {e.StackTrace.Split('\n').FirstOrDefault()}"); }
			battles += A.Book.Won + A.Book.Lost + A.Book.Drawn;
		}
		T("five thousand taps wherever they land", battles > 20, $"{battles} battles");
	}

	static void Desktop()
	{
		(Screen.width, Screen.height, Screen.dpi) = (1920, 1080, 96);
		Screen.safeArea = new Rect(0, 0, Screen.width, Screen.height);
		UiSim.Layout(App.App, new Rect(0, 0, App.Units.x, App.Units.y));
		UiSim.Scale = Screen.width / App.Units.x;
		UiSim.Layout(App.App, new Rect(0, 0, App.Units.x, App.Units.y));
		UiSim.Pass(App.App, 500);
	}

	#region Pictures

	/// <summary>The next two seconds as a film, in the form Docs/gallery plays (see ReplayTest), for the field behind the panels.</summary>
	static void Film(string folder, string name)
	{
		const string Art = "../Assets/Resources/";
		GameObject any = new GameObject("model") { live = false };
		Resources.Loader = (path, type) => type == typeof(GameObject) && File.Exists(Art + path + ".fbx") ? any : null; // the board chooses among the models there are
		const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		((System.Collections.IDictionary)typeof(ModelLibrary).GetField("cache", Inside).GetValue(null)).Clear();
		BoardView view = World.All.SelectMany(g => g.comps).OfType<BoardView>().First();
		typeof(BoardView).GetMethod("Rebuild", Inside).Invoke(view, null);
		string N(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
		string At(Vector3 v) => $"{Math.Round(v.x * 100)},{Math.Round(v.z * 100)}";
		string Row(IEnumerable<string> items) => "[" + string.Join(",", items) + "]";
		Transform map = view.transform.GetChild(view.transform.childCount - 1);
		List<string> pieces = Enumerable.Range(0, map.childCount).Select(map.GetChild).Where(c => c.gameObject.name != "core_cracked")
			.Select(c => $"[\"{c.gameObject.name}\",{N(c.position.x)},{N(c.position.y)},{N(c.position.z)},{N(c.rotation.yaw)},{N(c.localScale.x == 0 ? 1 : c.localScale.x)},0]").ToList();
		List<GemInstance> gems = Game.Inventory.OnBoard.ToList();
		List<EnemyDef> defs = new();
		Dictionary<EnemyUnit, (int start, List<string> points)> seen = new();
		List<string> hits = new(), lines = new(), areas = new(), deaths = new();
		int tick = 0, samples = 20;
		int Kind(EnemyDef def) { if (!defs.Contains(def)) defs.Add(def); return defs.IndexOf(def); }
		void Hit(GemInstance gem, EnemyDef enemy, Util.Maths.ddouble amount, bool crit, Vector3 at) => hits.Add($"[{tick},{gems.IndexOf(gem)},{At(at)},{(crit ? 1 : 0)},\"{Fmt.Num(amount)}\"]");
		void Line(TowerDefence.Stats.ElementType element, Vector3 from, Vector3 to) => lines.Add($"[{tick},\"{element}\",{At(from)},{At(to)}]");
		void Area(TowerDefence.Stats.ElementType element, Vector3 centre, float radius) => areas.Add($"[{tick},\"{element}\",{At(centre)},{Math.Round(radius * 100)}]");
		void Death(EnemyDef enemy, Vector3 at) => deaths.Add($"[{tick},{Kind(enemy)},{At(at)}]");
		GameEvents.HitLanded += Hit; GameEvents.LineFired += Line; GameEvents.AreaStruck += Area; GameEvents.EnemyKilled += Death;
		for (int sample = 0; sample < samples; sample++)
		{
			foreach (EnemyUnit unit in EnemyField.Units.Where(u => !u.HasLeft))
			{
				if (!seen.ContainsKey(unit)) seen[unit] = (sample, new());
				seen[unit].points.Add($"{At(unit.Position)},{Math.Ceiling(Math.Clamp(Util.Maths.ddouble.Ratio(unit.Health, unit.MaxHealth), 0, 1) * 100)},{(unit.Body.Airborne ? 16 : 0)}");
			}
			for (int i = 0; i < 5; i++) { tick = sample * 5 + i; Pass(0.02); }
		}
		GameEvents.HitLanded -= Hit; GameEvents.LineFired -= Line; GameEvents.AreaStruck -= Area; GameEvents.EnemyKilled -= Death;
		string enemies = Row(seen.Select(e => $"{{\"d\":{Kind(e.Key.Def)},\"s\":{e.Value.start},\"b\":{(e.Key.IsBoss ? 1 : 0)},\"p\":{Row(e.Value.points)}}}"));
		File.WriteAllText(Path.Combine(folder, $"film_{name}.json"), $"{{\"place\":\"\",\"zone\":\"{((Board)Game.Board).Zone.Id}\",\"zoneName\":\"\",\"round\":0,\"width\":{Game.Board.Map.Width},\"height\":{Game.Board.Map.Height},\"perSecond\":10,\"samples\":{samples},\"defs\":{Row(defs.Select(d => $"{{\"id\":\"{d.Id}\"}}"))},"
			+ $"\"gems\":{Row(gems.Select(g => $"{{\"id\":\"{g.DefId}\",\"element\":\"{g.Def.Element}\",\"x\":{g.Tile.x},\"y\":{g.Tile.y}}}"))},\"pieces\":{Row(pieces)},\"enemies\":{enemies},\"hits\":{Row(hits)},\"lines\":{Row(lines)},\"areas\":{Row(areas)},\"deaths\":{Row(deaths)}}}");
		Resources.Loader = null;
	}

	static int Dump(string folder)
	{
		Directory.CreateDirectory(folder);
		UiAssets.Loader = path => path.StartsWith("Icons/") && File.Exists($"../Assets/Resources/{path}.png") ? new Texture2D { name = path } : null;
		string only = Environment.GetEnvironmentVariable("SHAPE");
		foreach (string shape in new[] { "desktop", "phone" })
		{
			if (only != null && only != shape) continue;
			Fresh("Jo");
			if (shape == "desktop") Desktop();
			void Shoot(string name)
			{
				App.Mark(Dirty.All);
				UiSim.Pass(App.App, 1200);
				App.Flush();
				string at = Path.Combine(folder, $"{shape}_{name}");
				if (File.Exists(at + ".rects"))
				{
					List<VisualElement> all = UiSim.Everything(App.App).Prepend(App.App).ToList();
					string[] lines = File.ReadAllLines(at + ".rects");
					for (int i = 1; i < Math.Min(all.Count, lines.Length); i++)
					{
						float[] r = lines[i].Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
						UiSim.Layout(all[i], new Rect(r[0], r[1], r[2], r[3]));
					}
				}
				File.WriteAllText(at + ".html", UiSim.Html(App.App));
				File.WriteAllText(at + ".size", FormattableString.Invariant($"{App.Units.x} {App.Units.y}"));
			}
			App.Cards.Duellist(); Shoot("arena_welcome"); App.Cards.Close();
			// Somebody who has been here a while.
			foreach (GemDef gem in GemLibrary.All.Where(g => g.Tier <= 4 && UiAssets.Gem(g.Id) != null)) A.Book.Pass.Gems.Add(gem.Id);
			foreach (EnemyDef foe in EnemyLibrary.All.Take(40)) A.Book.Pass.Enemies.Add(foe.Id);
			A.Book.Rating = A.Book.Peak = 1236;
			A.Book.Deal();
			A.Book.Ground = "forest";
			ArenaRivals.Place(A.Mine, new[] { "diamond", "black_opal", "brimstone", "benitoite", "demantoid", "imperial_topaz", "grandidierite", "opal" }.Select(GemLibrary.Get).ToList());
			string[] band = { "dire_wolf", "gloom_bat", "slimey", "grape_cluster", "weird_shaman", "temple_guardian" };
			for (int i = 0; i < band.Length; i++) { A.Mine.Band[i].Enemy = band[i]; A.Mine.Band[i].Charm = ""; }
			A.Charm(0, "swift"); A.Charm(2, "splitting");
			A.Open();
			foreach (int house in new[] { 0, 2, 1, 1 }) { A.Fight(A.Book.House[house]); Skip(); A.GoHome(); }
			A.Book.Invite("babble", out _);
			A.Book.Invite("slime", out _);
			App.Cards.Close();
			Settle();
			App.Cards.Close();
			Film(folder, shape + "_arena_home");
			App.Open(new RivalsSheet()); Shoot("arena_rivals");
			App.Open(new RivalSheet(A.Book.House[2], () => new RivalsSheet())); Shoot("arena_scout");
			App.Open(new WarbandSheet()); Shoot("arena_warband");
			App.Open(new WaveSheet(0)); Shoot("arena_wave");
			App.Open(new GemsSheet()); Shoot("arena_gems");
			App.Open(new GroundsSheet()); Shoot("arena_grounds");
			App.Open(new FriendsSheet()); Shoot("arena_friends");
			App.Open(new MenuSheet()); Shoot("arena_menu");
			App.Close();
			if (!A.Fight(A.Book.House[2])) Console.WriteLine($"no battle: {A.WhyNotFight} {A.Book.House[2].Setup.Problem()}");
			Pass(32);
			Film(folder, shape + "_arena_fight");
			Shoot("arena_fight");
			while (A.Step == ArenaStep.Attack) Pass(1);
			Pass(23);
			Film(folder, shape + "_arena_defend");
			Shoot("arena_defend");
			Skip();
			Settle();
			Shoot("arena_result");
			Console.WriteLine($"{shape}: {Told(A.Result)}");
		}
		return 0;
	}

	#endregion Pictures
}
