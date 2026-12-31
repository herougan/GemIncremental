// Films real fights for a page that plays them back with the real models: where every enemy was, what hit
// it, and when. The whole game runs as it does in the scene; only the drawing is left to the page.
//   Headless/run.sh ReplayTest content <file>      the names and descriptions of everything, as JSON
//   Headless/run.sh ReplayTest record <folder> <Assets/Resources> <name:round:slots:rich:seconds[:photograph the interface at]>...
//                                                  a name that starts with "lab" is fought in the test lab, by a mixed board of its own
// Without arguments it films a few seconds and checks the film.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using GemTD;
using GemTD.UI;
using Headless;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

static class ReplayTest
{
	const int PerSecond = 10;

	static string Quoted(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
	static string Row(IEnumerable<string> items) => "[" + string.Join(",", items) + "]";

	static string Content() =>
		"{\"gems\":" + Row(GemLibrary.All.Select(g => $"{{\"id\":\"{g.Id}\",\"name\":{Quoted(g.Name)},\"tier\":{g.Tier},\"element\":\"{g.Element}\",\"second\":\"{(g.Secondary == ElementType.None ? "" : g.Secondary.ToString())}\",\"shape\":\"{g.Shape}\",\"does\":{Quoted(g.Blurb)},\"lore\":{Quoted(g.Lore)},\"from\":{Row(g.Recipe.Select(Quoted))},\"trophy\":\"{g.TrophyZone}\"}}"))
		+ ",\"enemies\":" + Row(EnemyLibrary.All.Select(e => $"{{\"id\":\"{e.Id}\",\"name\":{Quoted(e.Name)},\"zone\":\"{e.Zone}\",\"role\":\"{e.Role}\",\"body\":\"{e.Body}\",\"does\":{Quoted(e.Blurb)},\"lore\":{Quoted(e.Lore)}}}"))
		+ ",\"zones\":" + Row(ZoneLibrary.All.Select(z => $"{{\"id\":\"{z.Id}\",\"name\":{Quoted(z.Name)},\"says\":{Quoted(z.Blurb)}}}")) + "}";

	static int Main(string[] args)
	{
		if (args.Length == 2 && args[0] == "content") { File.WriteAllText(args[1], Content()); return 0; }
		if (args.Length >= 4 && args[0] == "record")
		{
			UiAssets.Loader = path => File.Exists(Path.Combine(args[2], path + ".png")) || File.Exists(Path.Combine(args[2], path + ".jpg")) ? new Texture2D { name = path } : null;
			foreach (string scene in args.Skip(3))
			{
				string[] part = scene.Split(':');
				double Number(int i) => double.Parse(part[i], CultureInfo.InvariantCulture);
				photograph = part.Length > 5 ? Number(5) : -1;
				lab = part[0].StartsWith("lab");
				string film = Film(args[2], (int)Number(1), (int)Number(2), Number(3), Number(4), out string said);
				File.WriteAllText(Path.Combine(args[1], $"film_{part[0]}.json"), film);
				foreach (var (screen, html) in photographs) File.WriteAllText(Path.Combine(args[1], $"ui_{part[0]}{screen}.html"), html);
				Console.WriteLine($"{part[0]}: {said}, {film.Length / 1024} KB");
			}
			Play.Forget();
			return 0;
		}
		string sample = Film(null, 14, 0, 1, 12, out string told);
		Play.Forget();
		Play.T("a fight can be filmed", sample.Contains("\"enemies\":[{") && sample.Contains("\"hits\":[["), told);
		Play.T("and nothing went wrong in it", Play.Faults.Count == 0, Play.FaultList);
		return Play.Bad;
	}

	/// <summary>When to write down the interface as HTML too, in seconds into the film, and what each screen was.</summary>
	static double photograph = -1;
	static bool lab;

	/// <summary>A board only the lab could have, with some rocks: as many gems as asked for, two of a kind, all with models of their own.</summary>
	static void InTheLab(string resources, int round, int gems, int level)
	{
		GameMode.Reload = () => { Play.Close(save: false); Play.Open(); };
		LabCopy.Take();
		GameMode.Go(Mode.Lab);
		Game.Lab.SetRound(round);
		Game.Lab.SetMine(false);
		Game.Lab.Level = level;
		string[] kinds = { "opal", "garnet", "moonstone", "citrine", "malachite", "frostfire", "sapphire", "emerald", "topaz", "amethyst" };
		for (int i = 0; i < gems; i++) Game.Lab.AddBest(GemLibrary.Get(kinds[i / 2 % kinds.Length]));
		if (photograph < 0) return;
		// Something to read on the results page: the same board a little weaker, then as it is.
		void Until(LabKind kind) { Game.Lab.Speed = 20; Game.Lab.Test(kind); while (Game.Lab.Testing) Play.Pass(1); Game.Lab.Speed = 1; }
		Until(LabKind.Climb);
		Game.Lab.SetLevel(Game.Inventory.OnBoard, level - 5);
		Until(LabKind.Test);
		Game.Lab.SetLevel(Game.Inventory.OnBoard, level);
		Until(LabKind.Test);
	}

	/// <summary>The lab's own pages, over a fight that's still going on.</summary>
	static void PhotographLab(Action<string, Sheet> sheet)
	{
		sheet("gems", new LabGemsSheet());
		sheet("waves", new LabWavesSheet());
		sheet("results", new LabResultsSheet());
	}
	static readonly Dictionary<string, string> photographs = new();

	static void Photograph()
	{
		GameUi app = Play.App;
		void Shape(int width, int height, float dpi)
		{
			(Screen.width, Screen.height, Screen.dpi) = (width, height, dpi);
			Screen.safeArea = new Rect(0, 0, width, height);
			UiSim.Pass(app.App, 300);
			UiSim.Layout(app.App, new Rect(0, 0, app.Units.x, app.Units.y));
			UiSim.Scale = width / app.Units.x;
		}
		(int, int, float) before = (Screen.width, Screen.height, Screen.dpi);
		Shape(1920, 1080, 96); // the computer is what the game is shown on
		Camera.Eye = Through(new Rect(0.175f, 0.0978f, 0.53f, 0.8167f)); // what gem.uss leaves free on a computer
		while (app.Cards.Showing) app.Cards.Close();
		if (lab)
		{
			PhotographLab((name, sheet) => { app.Open(sheet); app.Flush(); UiSim.Pass(app.App, 3000); photographs["_" + name] = UiSim.Html(app.App); });
			Camera.Eye = null;
			Shape(before.Item1, before.Item2, before.Item3);
			return;
		}
		app.Guide.Layer.Show(false); // the first steps are over for anyone this far in
		void Take(string name) { app.Flush(); UiSim.Pass(app.App, 1200); photographs[name] = UiSim.Html(app.App); }
		void Sheet(string name, Sheet sheet) { app.Open(sheet); Take("_" + name); }
		// Placed straight here, nobody has fallen next door yet either: what a player this far has made of it.
		ISaveable places = (ISaveable)Game.Places;
		string untouched = places.Save();
		places.Load("{\"Places\":[{\"Id\":\"garden\",\"Fallen\":1310,\"Level\":7,\"Goals\":[\"garden_shut\"],\"Progress\":[6],\"Done\":[\"garden_rocks\",\"garden_level\"]},{\"Id\":\"market\",\"Fallen\":212,\"Level\":3,\"Goals\":[\"market_elites\",\"market_shut\",\"market_level\"],\"Progress\":[8,3,3],\"Done\":[]}]}");
		// Placed straight into round so-and-so, nothing has gone round yet: some weeks' worth.
		Works hall = (Works)Game.Works;
		foreach ((MachineId id, double loops) in new[] { (MachineId.Crushinator, 412.6), (MachineId.Wheel, 233.3), (MachineId.Bench, 38.7), (MachineId.Dial, 96.4), (MachineId.Bell, 21.6), (MachineId.Box, 9.3), (MachineId.Loom, 4.7) }) hall.Feed(id, hall[id].Size() * loops);
		app.Flush(); UiSim.Pass(app.App, 9000); // until what the Loom has to say is over
		Take("");
		Sheet("gem", new GemSheet(Game.Inventory.OnBoard.OrderByDescending(g => g.Def.Tier).First()));
		Sheet("gems", new GemsSheet());
		Sheet("fuse", new FuseSheet());
		Sheet("forges", new ForgesSheet());
		Sheet("foundry", ForgesSheet.For(ForgeId.Foundry));
		Sheet("works", hall[MachineId.Bell].IsOpen ? WorksSheet.At(MachineId.Bell) : ForgesSheet.For(ForgeId.Works));
		Sheet("teams", new TeamsSheet());
		if (Game.Champion.IsOpen)
		{
			((ISaveable)Game.Champion).Load("{\"Nodes\":[{\"Id\":\"champ_might\",\"Level\":4},{\"Id\":\"champ_banner\",\"Level\":2}],\"Level\":19,\"Learned\":412}");
			Game.Champion.Name(Game.Inventory.OnBoard.Where(g => g.Def.Shape != AttackShape.Support).OrderByDescending(g => g.Def.Tier).First());
			Sheet("champion", ForgesSheet.For(ForgeId.Champion));
		}
		if (Game.StarChart.IsOpen) { Game.StarChart.Follow(Game.StarChart.Sky.OrderByDescending(c => c.Lit.Count).First().Element); Sheet("starchart", ForgesSheet.For(ForgeId.StarChart)); }
		if (Game.Crucible.IsOpen) Sheet("crucible", ForgesSheet.For(ForgeId.Crucible));
		Sheet("research", ForgesSheet.For(ForgeId.Research));
		Sheet("goals", new GoalsSheet());
		if (Game.Errands.IsOpen)
		{
			while (Game.Errands.Away.Count > 0 && Game.Errands.Away.Count > Game.Errands.Slots - 2) Game.Errands.Recall(Game.Errands.Away[^1]);
			Errand first = Game.Errands.Offers.OrderBy(o => o.Def.Hours).First();
			Game.Errands.Send(first, Game.Errands.Best(first));
			Play.Now += TimeSpan.FromMinutes(25);
			app.Open(new GoalsSheet(3)); app.Flush(); UiSim.Pass(app.App, 300);
			Play.Tap("Choose"); Take("_errands");
		}
		Sheet("runeforge", ForgesSheet.For(ForgeId.Runeforge));
		Sheet("travel", new TravelSheet());
		Sheet("places", new PlacesSheet());
		Sheet("bestiary", new BestiarySheet());
		Sheet("collection", new CollectionSheet());
		app.Close();
		UiSim.Pass(app.App, 300);

		app.Splash.Title(); Take("_title");
		app.Splash.Zone(ZoneLibrary.All[7], 0); Take("_zone");
		app.Splash.Dismiss(); UiSim.Pass(app.App, 600);
		void Card(string name, Action show) { show(); UiSim.Pass(app.App, 300); Take("_" + name); while (app.Cards.Showing) app.Cards.Close(); }
		Card("zonecleared", () => app.Cards.ZoneCleared(3));
		Card("victory", () => app.Cards.ZoneCleared(11));
		Play.Now += TimeSpan.FromDays(1); // for a new daily gem; nothing else minds
		MetaSystems.Tick(1);
		Card("daily", () => app.Cards.ShowDaily());
		places.Load(untouched);
		Camera.Eye = null;
		Shape(before.Item1, before.Item2, before.Item3);
	}

	/// <summary>Where things come out on the screen with the game's own framing (BoardCamera), so that rings and numbers lie where the board is.</summary>
	static Func<Vector3, Vector3> Through(Rect free)
	{
		const float Field = 30, Pitch = 56;
		(int width, int height) = (Screen.width, Screen.height);
		Vector3 eye = BoardCamera.Fit(BoardCamera.Corners(Game.Board.Map.Width, Game.Board.Map.Height), 0, Pitch, Field, width / (float)height, free);
		double sin = Math.Sin(Pitch * Math.PI / 180), cos = Math.Cos(Pitch * Math.PI / 180), tall = Math.Tan(Field * Math.PI / 360);
		return at =>
		{
			double y = at.y - eye.y, z = at.z - eye.z, deep = z * cos - y * sin;
			return new Vector3((float)(((at.x - eye.x) / deep / tall * height / width + 1) / 2 * width), (float)(((y * cos + z * sin) / deep / tall + 1) / 2 * height), (float)deep);
		};
	}

	sealed class Track
	{
		public int Def, Start;
		public double Size;
		public bool Boss;
		public readonly List<int> Points = new();
	}

	static string Film(string resources, int round, int slots, double rich, double seconds, out string said)
	{
		Resources.Loader = null;
		Play.NewDevice(round + 3);
		// Models only have to exist, for the board to choose among its floors and props.
		GameObject any = new GameObject("model") { live = false };
		Resources.Loader = (path, type) => resources != null && type == typeof(GameObject) && File.Exists(Path.Combine(resources, path + ".fbx")) ? any : null;
		((System.Collections.IDictionary)typeof(ModelLibrary).GetField("cache", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null)).Clear();
		Regular hands = new() { Speed = 1 };
		if (lab) InTheLab(resources, round, slots, (int)rich);
		else if (round > 3)
		{
			Deep.Place(round, slots, rich);
			hands.Spend(0.5);
			hands.Turn();
			hands.Spend(0.5);
			((Board)Game.Board).AutoFill();
		}
		else ((Board)Game.Board).FillIfEmpty();
		// A few rocks where they lengthen the way the most, as a player would lay them.
		for (int i = 0; i < Math.Min(Game.Board.RockLimit, 5); i++)
		{
			int now = Game.Board.Routes.Sum(r => r.Count);
			var best = Game.Board.Map.GetTilesOfType(TileType.Floor).Select(t => (t.Position, way: Game.Board.WhyNotRock(t.Position) == null ? Game.Board.RoutesWithRock(t.Position)?.Sum(r => r.Count) ?? 0 : 0)).OrderByDescending(t => t.way).First();
			if (best.way <= now) break;
			Game.Board.PlaceRock(best.Position);
		}
		if (!lab && Game.Inventory.OnBoard.Count() < Game.Inventory.BoardSlots) ((Board)Game.Board).AutoFill();
		// Somebody has to mind the place next door too: a few of them, by the way through it.
		if (((Board)Game.Board).Marks is { NextDoor: not null } marks)
		{
			var way = Game.Board.Routes.Where(r => marks.InPlace(r[0])).SelectMany(r => r).Where(marks.InPlace).ToList();
			var plots = Game.Board.Map.GetTilesOfType(TileType.Buildable).Select(t => t.Position).Where(marks.InPlace).OrderBy(p => way.Min(w => Math.Abs(w.x - p.x) + Math.Abs(w.y - p.y))).ToList();
			foreach ((GemInstance gem, Vector2Int plot) in Game.Inventory.OnBoard.OrderByDescending(g => g.Def.Tier).Skip(3).Take(3).ToList().Zip(plots, (g, p) => (g, p))) Game.Board.Place(gem, plot);
		}
		if (!lab) ((RunLoop)Game.Run).Load($"{{\"Stage\":{round / Balance.RoundsPerStage},\"Round\":{round % Balance.RoundsPerStage},\"BestRound\":{round},\"Core\":1,\"Speed\":1}}");
		BoardView view = World.All.SelectMany(g => g.comps).OfType<BoardView>().First();
		typeof(BoardView).GetMethod("Rebuild", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(view, null);

		// All of it now: clearing a stage puts the next one on the board.
		Board board = (Board)Game.Board;
		ZoneDef zone = board.Zone;
		(int width, int height) = (board.Map.Width, board.Map.Height);
		List<string> pieces = Pieces(view).ToList();
		List<GemInstance> gems = Game.Inventory.OnBoard.ToList();
		string Text(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
		List<string> stood = gems.Select(g => $"{{\"id\":\"{g.DefId}\",\"name\":{Text(g.Def.Name)},\"tier\":{g.Def.Tier},\"level\":{g.Level},\"shape\":\"{g.Def.Shape}\",\"element\":\"{g.Def.Element}\",\"x\":{g.Tile.x},\"y\":{g.Tile.y}}}").ToList();
		List<EnemyDef> defs = new();
		Dictionary<EnemyUnit, Track> tracks = new();
		List<string> hits = new(), lines = new(), areas = new(), deaths = new(), leaks = new(), beats = new(), core = new(), gold = new();
		int tick = 0;
		string At(Vector3 p) => $"{Math.Round(p.x * 100)},{Math.Round(p.z * 100)}";
		int Kind(EnemyDef def) { int i = defs.IndexOf(def); if (i < 0) { defs.Add(def); i = defs.Count - 1; } return i; }

		void Hit(GemInstance gem, EnemyDef enemy, ddouble amount, bool crit, Vector3 at) => hits.Add($"[{tick},{gems.IndexOf(gem)},{At(at)},{(crit ? 1 : 0)},\"{Fmt.Num(amount)}\"]");
		void Line(ElementType element, Vector3 from, Vector3 to) => lines.Add($"[{tick},\"{element}\",{At(from)},{At(to)}]");
		void Area(ElementType element, Vector3 centre, float radius) => areas.Add($"[{tick},\"{element}\",{At(centre)},{Math.Round(radius * 100)}]");
		void Death(EnemyDef enemy, Vector3 at) => deaths.Add($"[{tick},{Kind(enemy)},{At(at)}]");
		void Leak(EnemyDef enemy, Vector3 at) => leaks.Add($"[{tick},{Kind(enemy)},{At(at)}]");
		bool over = false;
		void Cleared(int g) { if (!over) beats.Add($"[{tick},\"cleared\"]"); over = true; }
		void Lost() { beats.Add($"[{tick},\"lost\"]"); over = true; }
		GameEvents.HitLanded += Hit; GameEvents.LineFired += Line; GameEvents.AreaStruck += Area; GameEvents.EnemyKilled += Death; GameEvents.EnemyLeaked += Leak; GameEvents.RoundCleared += Cleared; GameEvents.Defeated += Lost;

		photographs.Clear();
		Play.App.Splash.Dismiss();
		Game.Run.StartRun();
		int wave = -1;
		double tail = 0;
		for (int sample = 0; sample < seconds * PerSecond && tail < 2.5; sample++)
		{
			tick = sample * 5;
			if (photograph >= 0 && sample == (int)(photograph * PerSecond))
			{
				Photograph();
			}
			foreach (EnemyUnit unit in EnemyField.Units)
			{
				if (unit.HasLeft) continue;
				if (!tracks.TryGetValue(unit, out Track track)) tracks[unit] = track = new Track { Def = Kind(unit.Def), Start = sample, Boss = unit.IsBoss, Size = SizeOf(unit) };
				if (sample - track.Start != track.Points.Count / 4) continue; // out of sight for a moment: rare, and the film is only for show
				track.Points.Add((int)Math.Round(unit.Position.x * 100));
				track.Points.Add((int)Math.Round(unit.Position.z * 100));
				track.Points.Add((int)Math.Ceiling(Math.Clamp(ddouble.Ratio(unit.Health, unit.MaxHealth), 0, 1) * 100));
				track.Points.Add(Marks(unit));
			}
			core.Add(Math.Round(Game.Run.CoreHealth / Game.Run.CoreMaxHealth * 100).ToString(CultureInfo.InvariantCulture));
			if (sample % PerSecond == 0) gold.Add($"\"{Fmt.Num(Game.Wallet.Get(CurrencyKind.Gold))}\"");
			if (Game.Run.WaveInRound != wave && !over) { wave = Game.Run.WaveInRound; beats.Add($"[{tick},\"wave\",{wave + 1}]"); }
			for (int i = 0; i < 5; i++) { tick = sample * 5 + i; Play.Pass(0.02); }
			if (over) tail += 1.0 / PerSecond;
		}
		GameEvents.HitLanded -= Hit; GameEvents.LineFired -= Line; GameEvents.AreaStruck -= Area; GameEvents.EnemyKilled -= Death; GameEvents.EnemyLeaked -= Leak; GameEvents.RoundCleared -= Cleared; GameEvents.Defeated -= Lost;

		StringBuilder json = new();
		string List(IEnumerable<string> items) => "[" + string.Join(",", items) + "]";
		json.Append($"{{\"place\":\"{Game.Places?.Here?.Id}\",\"zone\":\"{zone.Id}\",\"zoneName\":{Text(zone.Name)},\"round\":{round},\"stage\":{round / Balance.RoundsPerStage % Balance.StagesPerZone + 1},\"inStage\":{round % Balance.RoundsPerStage + 1},\"width\":{width},\"height\":{height},\"perSecond\":{PerSecond},\"samples\":{core.Count},");
		json.Append($"\"defs\":{List(defs.Select(d => $"{{\"id\":\"{d.Id}\",\"name\":{Text(d.Name)},\"body\":\"{d.Body}\",\"role\":\"{d.Role}\"}}"))},");
		json.Append($"\"gems\":{List(stood)},");
		json.Append($"\"pieces\":{List(pieces)},");
		json.Append($"\"enemies\":{List(tracks.Values.Select(t => $"{{\"d\":{t.Def},\"s\":{t.Start},\"k\":{t.Size.ToString("0.##", CultureInfo.InvariantCulture)},\"b\":{(t.Boss ? 1 : 0)},\"p\":{List(t.Points.Select(p => p.ToString()))}}}"))},");
		json.Append($"\"hits\":{List(hits)},\"lines\":{List(lines)},\"areas\":{List(areas)},\"deaths\":{List(deaths)},\"leaks\":{List(leaks)},\"beats\":{List(beats)},\"core\":{List(core)},\"gold\":{List(gold)}}}");
		said = $"{zone.Name} round {round + 1}, {gems.Count} gems ({string.Join(" ", gems.Select(g => g.DefId + g.Level))}), {tracks.Count} enemies, {deaths.Count} killed, {leaks.Count} through, {hits.Count} hits, Core {core[^1]}%, {core.Count / PerSecond} s, {(over ? beats[^1] : "still going")}";
		return json.ToString();
	}

	static double SizeOf(EnemyUnit unit) => (float)typeof(EnemyBody).GetField("targetSize", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(unit.Look);

	/// <summary>1 burn, 2 poison, 4 slow, 8 freeze or stun; and 16 for one that's airborne.</summary>
	static int Marks(EnemyUnit unit) =>
		(unit.Monster.ContainStatus(StatusType.Burn) ? 1 : 0) | (unit.Monster.ContainStatus(StatusType.Poison) ? 2 : 0) | (unit.Monster.ContainStatus(StatusType.Slow) ? 4 : 0)
		| (unit.Monster.ContainStatus(StatusType.Freeze) || unit.Monster.ContainStatus(StatusType.Stun) ? 8 : 0) | (unit.Body.Airborne ? 16 : 0);

	static IEnumerable<string> Pieces(BoardView view)
	{
		Transform map = view.transform.GetChild(view.transform.childCount - 1);
		Vector3 at = Game.Board.TileToWorld(default);
		for (int i = 0; i < map.childCount; i++)
		{
			Transform piece = map.GetChild(i);
			string name = piece.gameObject.name;
			if (name == "core_cracked") continue;
			string N(float v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
			yield return $"[\"{name}\",{N(piece.position.x)},{N(piece.position.y)},{N(piece.position.z)},{N(piece.rotation.yaw)},{N(piece.localScale.x == 0 ? 1 : piece.localScale.x)},{(((Board)Game.Board).Marks.InPlace(new Vector2Int((int)Math.Round(piece.position.x - at.x), (int)Math.Round(piece.position.z - at.z))) ? 1 : 0)}]";
		}
	}
}
