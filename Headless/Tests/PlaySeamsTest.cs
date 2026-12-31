// Where one part of the game meets another: loading over a game in play, coming back from the background,
// clocks, and everything that must happen exactly once. Each case is something a player could do.
using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using GemTD.UI;
using Headless;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.UIElements;
using Util.Maths;
using static Play;

static class PlaySeamsTest
{
	static int Main(string[] args)
	{
		Shows = false;
		(string, Action)[] cases = { ("wipe", Wiping), ("import", Importing), ("background", Background), ("guide", Guiding), ("farm", FarmingAZone), ("fingers", Fingers), ("clock", WrongClock), ("days", Days), ("huge", Huge), ("chance", SecondChance), ("splash", Splashes) };
		foreach ((string name, Action test) in cases)
		{
			if (args.Length > 0 && !args.Contains(name)) continue;
			test();
			T($"{name}: nothing else went wrong", Faults.Count == 0, FaultList);
			Faults.Clear();
		}
		Forget();
		return Bad;
	}

	static void Wiping()
	{
		NewDevice();
		Deep.Place(205);
		Deep.Forge(ForgeId.Sanctum, ("core_health", 30), ("second_chance", 2));
		new Regular().Play(60);
		Run.Speed = 3;
		Run.Frozen = true;
		App.Open(new SettingsSheet());
		Tap("Erase everything");
		App.Cards.Layer.Q<TextField>().value = "erase";
		Tap("Erase");
		Pass(1);
		T("erased, there is a gem to begin with, as in any new game", Game.Inventory.All.Count == 1 && Game.Inventory.All[0].DefId == "ruby", Game.Inventory.All.Count);
		T("and a whole Core of the new size", Run.CoreHealth == Run.CoreMaxHealth && Run.CoreMaxHealth == Balance.StartingCoreHealth, $"{Run.CoreHealth} of {Run.CoreMaxHealth}");
		T("at normal speed, not frozen", !Run.Frozen && Run.Speed == 1);
		T("with nothing of the old game left", Run.BestRound == 0 && Run.GoldPerMinute == 0 && Game.Wallet.Get(CurrencyKind.Gold) == Balance.StartingGold && Game.Wallet.Get(CurrencyKind.Dust) == 0 && Game.Wallet.Get(CurrencyKind.Prism) == 0
			&& Game.Inventory.DiscoveredCount == 1 && Game.Runeforge.Runes.Count == 0 && EnemyField.Count == 0 && Game.Board.RocksPlaced == 0, $"{Run.BestRound}, {Run.GoldPerMinute}, {Game.Inventory.DiscoveredCount} types, {Game.Wallet.Get(CurrencyKind.Gold)} gold, {Game.Board.RocksPlaced} rocks, {EnemyField.Count} enemies");
		string kept = string.Join(", ", Game.Forges.Values.SelectMany(f => f.Nodes).Where(n => n.Level != 0).Select(n => n.Id).Concat(Game.Achievements.All.Where(g => g.Claimed || g.IsDone).Select(g => g.Id)));
		T("no upgrade and no achievement either", kept == "", kept);
		Beginner player = new();
		player.Play(150);
		T("and it can be played", Run.BestRound >= 1, Run.BestRound);
		Look();
	}

	static void Importing()
	{
		NewDevice();
		Deep.Place(405);
		Deep.Forge(ForgeId.Sanctum, ("core_health", 30));
		Regular player = new();
		player.Play(40);
		Run.Frozen = true;
		foreach (Vector2Int tile in Game.Board.Map.GetTilesOfType(TileType.Floor).Select(t => t.Position).ToList()) if (Game.Board.RocksPlaced < Game.Board.RockLimit) Game.Board.PlaceRock(tile);
		string save = Game.Save.Export(), placed = Picture();
		int slots = Game.Inventory.OnBoard.Count(), rocks = Game.Board.RocksPlaced;
		double most = Run.CoreMaxHealth, share = Run.CoreHealth / most;

		NewDevice(2); // another device, already started on
		new Regular().Play(120);
		T("a save goes into a game already running", Game.Save.Import(save));
		Pass(0.5);
		T("with every gem and rock where it stood", Picture() == placed && slots > 6 && rocks > 5, $"{Game.Inventory.OnBoard.Count()} of {slots} gems, {Game.Board.RocksPlaced} of {rocks} rocks");
		T("and the Core as it was", Math.Abs(Run.CoreMaxHealth - most) < 1e-6 && Math.Abs(Run.CoreHealth / Run.CoreMaxHealth - share) < 0.02, $"{Run.CoreHealth} of {Run.CoreMaxHealth}, was {share:P0} of {most}");
		Look();
		new Regular().Play(60);
		Close();
		Open();
		T("and it lasts", Run.BestRound >= 405 && Game.Inventory.OnBoard.Count() >= slots);
	}

	static string Picture() => string.Join(" ", Game.Inventory.OnBoard.Select(g => $"{g.Uid}@{g.Tile}").OrderBy(s => s)) + " / " + string.Join(" ", ((Board)Game.Board).Rocks.Select(r => r.ToString()).OrderBy(s => s));

	/// <summary>On a phone the app is mostly put aside, not closed.</summary>
	static void Background()
	{
		NewDevice();
		new Regular { Speed = 1 }.Play(1200);
		while (App.Cards.Showing) new Regular().Turn();
		ddouble gold = Game.Wallet.Get(CurrencyKind.Gold);
		MetaSystems.SaveNow(); // what OnApplicationPause does
		Now += TimeSpan.FromHours(9);
		Pass(2);
		T("back from the background, the night's earnings are shown", App.Cards.Name == "offline" && Says("While you were away"), UiSim.Texts(App.Cards.Layer));
		Tap("Collect", App.Cards.Layer);
		T("and collected", Game.Wallet.Get(CurrencyKind.Gold) > gold && Game.Offline.Pending == null);
		Pass(2);
		T("then the new day's gem", App.Cards.Name == "daily", App.Cards.Name);
		Tap("Take it", App.Cards.Layer);
		Pass(30);
		T("once", !App.Cards.Showing, App.Cards.Name);
	}

	/// <summary>No step of the guide may wait for something that can't happen yet.</summary>
	static void Guiding()
	{
		NewDevice();
		Beginner player = new();
		player.Play(640);
		List<string> steps = player.StepAt.Keys.ToList();
		double longest = 0;
		string where = "";
		List<double> times = player.StepAt.Values.Append(Played).ToList();
		// "Clear the first stage" does itself while they watch.
		for (int i = 0; i + 1 < times.Count; i++) if (steps[i] != "Stage One" && times[i + 1] - times[i] > longest) { longest = times[i + 1] - times[i]; where = steps[i]; }
		T("in the first ten minutes the guide always has something to do now", longest < 200, $"{longest:0} s at '{where}'");
		T("and gets past fusing and the Foundry", player.StepAt.ContainsKey("Hot Metal"), string.Join(", ", steps));
	}

	/// <summary>The zone's end comes round again and again for someone farming it.</summary>
	static void FarmingAZone()
	{
		NewDevice();
		Deep.Place(398, slots: 10, rich: 50);
		Regular player = new();
		player.Spend(0.3);
		int cleared = 0, trophies = 0, cards = 0;
		GameEvents.ZoneCleared += _ => cleared++;
		GameEvents.GemGained += (_, reason) => { if (reason == GrantReason.Trophy) trophies++; };
		string last = null;
		void Watch() { string now = App.Cards.Name; if (now != last && now != null && now.StartsWith("zone")) cards++; last = now; }
		for (int i = 0; i < 4000 && cleared < 1; i++) { player.Turn(); Pass(1); Watch(); }
		T("the first zone falls and its trophy is won", cleared == 1 && trophies == 1 && Run.BestRound == 400, $"{cleared}, {trophies}, {Run.BestRound}");
		Pass(1); Watch(); while (App.Cards.Showing) { player.Turn(); Watch(); }
		ddouble prisms = Game.Wallet.Get(CurrencyKind.Prism);
		player.Farms = true;
		for (int i = 0; i < 4000 && cleared < 3; i++) { Pass(1); Watch(); if (App.Cards.Showing) break; if (!Run.Farming) Run.Farming = true; Run.Speed = 3; }
		T("farming it again pays no second trophy", trophies == 1);
		T("and doesn't stop the game to say it was won", cards == 1 && cleared == 3, $"{cards} cards for {cleared} clears");
		Close(); Open();
		T("nor after a restart", Game.Inventory.All.Count(g => g.Def.Source == GemSource.Trophy) == 1);
	}

	/// <summary>A tap takes a tenth of a second, and the lists behind it are redrawn several times a second in a fight.</summary>
	static void Fingers()
	{
		NewDevice();
		new Regular { Speed = 1 }.Play(700);
		int lost = 0, tried = 0;
		foreach (Func<Sheet> make in new Func<Sheet>[] { () => new GoalsSheet(), () => new GoalsSheet(2), () => new GemsSheet(), () => ForgesSheet.For(ForgeId.Research), () => ForgesSheet.For(ForgeId.Runeforge), () => ForgesSheet.For(ForgeId.GemCutter), () => new FuseSheet() })
		{
			App.Cards.Dismiss();
			App.Open(make());
			Pass(0.5);
			string name = App.Sheet.GetType().Name;
			int gone = 0;
			for (int i = 0; i < 20; i++)
			{
				if (App.Sheet == null || App.Sheet.GetType().Name != name) App.Open(make());
				Button button = Buttons(App.Sheet.Root).LastOrDefault(b => b.ClassListContains("seg__item"));
				if (button == null) break;
				tried++;
				if (!SlowTap(button)) gone++;
				Pass(0.13);
			}
			lost += gone;
			if (gone > 0) Console.WriteLine($"  {name}: {gone} of 20 taps lost");
		}
		T("no tap is lost because the list was redrawn under the finger", lost == 0, $"{lost} of {tried}");
	}

	/// <summary>A flat battery: the phone wakes up years ahead, the player starts something, then the clock is put right.</summary>
	static void WrongClock()
	{
		NewDevice();
		new Regular { Speed = 1 }.Play(300);
		Game.Wallet.Add(CurrencyKind.Dust, 500);
		foreach (GemTD.ResearchProject p in Game.Research.Running.ToList()) { }
		Now += TimeSpan.FromDays(3650);
		Pass(1);
		foreach (string part in new[] { "stage", "BestRound" }) typeof(RunLoop).GetProperty(part)?.SetValue(Game.Run, 60); // the lab is a few stages in
		ForgeNode node = Game.Research.Nodes.First(n => Game.Research.IsUnlocked(n));
		T("a project started under a wrong clock", Game.Research.Start(node));
		int level = node.Level;
		Now -= TimeSpan.FromDays(3650);
		Pass(1);
		TimeSpan left = Game.Research.TimeLeft(Game.Research.Running[0]);
		T("doesn't take ten years once it's right again", left < TimeSpan.FromHours(1), left);
		Now += TimeSpan.FromHours(1);
		Pass(1);
		T("and finishes", node.Level == level + 1);
	}

	/// <summary>One gem per real day, whatever the player does with the clock or the map.</summary>
	static void Days()
	{
		NewDevice();
		new Regular { Speed = 1 }.Play(120);
		int gems = 0;
		GameEvents.GemGained += (_, reason) => { if (reason == GrantReason.Daily) gems++; };
		void Claim() { Pass(0.6); if (Game.Daily.IsReady) Game.Daily.Claim(); }
		Claim();
		gems = 0;
		// Round the world twice in a day, both ways.
		for (int i = 0; i < 48; i++) { Zone = TimeSpan.FromHours(i % 24 < 12 ? 14 - i % 24 : i % 24 - 24); Now += TimeSpan.FromMinutes(30); Claim(); }
		T("a day of changing time zones is a day", gems <= 2, gems);
		Zone = TimeSpan.FromHours(1);
		int before = gems;
		DateTime start = Now;
		for (int day = 0; day < 10; day++) { Now += TimeSpan.FromDays(1); Claim(); }
		int ahead = gems - before;
		Now = start + TimeSpan.FromHours(1);
		for (int day = 0; day < 10; day++) { Claim(); Now += TimeSpan.FromDays(1); }
		T("days taken in advance are used up", gems - before <= 11, $"{ahead} taken ahead, {gems - before} in ten days");
		for (int i = 0; i < 6; i++) { Close(); Open(); GameEvents.GemGained += (_, reason) => { if (reason == GrantReason.Daily) gems++; }; }
		before = gems;
		Claim(); Claim();
		T("and reopening doesn't bring another", gems - before <= 1);
	}

	/// <summary>Far past where a double gives up.</summary>
	static void Huge()
	{
		foreach (int round in new[] { 3000, 10500, 40000 })
		{
			NewDevice(round);
			Deep.Place(round, slots: 20);
			foreach (GemInstance gem in Game.Inventory.All) gem.Level = (int)(round * 0.75);
			Ground.Load(Ground.Save());
			Close(); Open();
			Deep.Forge(ForgeId.Research, ("executioner", 20), ("open_wounds", 20));
			Deep.Forge(ForgeId.Foundry, ("opening_blow", 20), ("attack", 200));
			Regular player = new();
			player.Spend(0.3);
			int wounded = 0, unhurt = 0, hits = 0;
			for (int i = 0; i < 90; i++)
			{
				player.Turn();
				Pass(1);
				Read();
				foreach (EnemyUnit unit in EnemyField.Units)
				{
					if (unit.HasLeft) continue;
					TowerDefence.Entity.Attack.Damage.Damage probe = new(StatType.Health, 1, null);
					probe.SetTarget(unit.Monster);
					hits++;
					bool low = unit.HealthFraction < Share.WoundedBelow, full = unit.HealthFraction >= 0.999;
					if (low && Share.IsWounded(null, probe) == 1) wounded++; else if (low) wounded -= 100000;
					if (full && Share.IsUnhurt(null, probe) == 1) unhurt++; else if (full) unhurt -= 100000;
				}
			}
			Look();
			T($"round {round}: enemies' health is still told apart", wounded >= 0 && unhurt > 0, $"{unhurt} unhurt, {wounded} wounded of {hits}");
			T($"round {round}: it plays", Run.BestRound > round || Game.Wallet.Get(CurrencyKind.Gold) > 0, $"best {Run.BestRound}, gold {Game.Wallet.Get(CurrencyKind.Gold)}");
			Close(); Open();
			T($"round {round}: and saves", Run.BestRound >= round && Game.Wallet.Get(CurrencyKind.Gold).IsFinite);
		}
	}

	/// <summary>The painted pictures, which every other test goes without: they come first, and what waits behind them isn't lost.</summary>
	static void Splashes()
	{
		Func<string, Texture2D> none = UiAssets.Loader;
		UiAssets.Loader = path => path.StartsWith("Splash/") ? new Texture2D { name = path } : null;
		UiAssets.Forget();
		NewDevice(4);
		Deep.Place(390, slots: 10, rich: 500);
		Regular player = new();
		player.Spend(0.3);
		player.Turn();
		player.Play(120);
		Away(TimeSpan.FromHours(20));
		T("the title comes up when the game opens", App.Splash.Showing && !App.Cards.Showing);
		Pass(6);
		T("goes by itself, and the night's earnings come after it", !App.Splash.Showing && App.Cards.Name == "offline", App.Cards.Name);
		Tap("Collect", App.Cards.Layer); Pass(1); Tap("Take it", App.Cards.Layer); Pass(1);
		bool seen = false;
		for (int i = 0; i < 3000 && !seen; i++)
		{
			if (App.Cards.Name != null && App.Cards.Name.StartsWith("zone")) { Tap(Buttons(App.Cards.Layer).First(b => b.ClassListContains("btn--go"))); seen = App.Splash.Showing; T("the next zone is shown when they go there", seen && Says("Orchard Uprising", App.Splash.Layer)); break; }
			player.Turn(); Pass(1);
		}
		GameEvents.RaiseDefeated();
		Pass(1);
		App.Splash.Dismiss();
		Pass(1);
		T("and leaves the game as it was", !App.Splash.Showing && seen);
		UiAssets.Loader = none;
		UiAssets.Forget();
	}

	static void SecondChance()
	{
		NewDevice();
		Deep.Place(200, rich: 50);
		Deep.Forge(ForgeId.Sanctum, ("second_chance", 5));
		new Regular().Play(20);
		int defeats = 0;
		GameEvents.Defeated += () => defeats++;
		RunLoop run = (RunLoop)Run;
		void Break() { for (int i = 0; i < 400 && defeats == 0 && Run.Phase != RunPhase.Defeated; i++) { typeof(RunLoop).GetMethod("HurtCore", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(run, new object[] { Run.CoreHealth }); if (Run.CoreHealth > 0) return; Pass(0.1); } }
		while (Run.Phase != RunPhase.Fighting) Pass(0.5);
		Break();
		T("the Core comes back once", defeats == 0 && Run.CoreHealth > 0);
		Break();
		T("and only once", defeats == 1);
	}
}
