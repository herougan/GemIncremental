using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GemTD;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Util.Maths;

/// <summary>Effects only answer the game: they stop, they stay within their caps, and nothing breaks with parts missing. What they look like can only be judged in Unity.</summary>
static class VisualTest
{
	static int bad;
	static void T(string name, bool ok) { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}"); if (!ok) bad++; }

	class FakeBoard : IBoard
	{
		public List<List<Vector2Int>> Way = new() { new() { new(0, 0), new(1, 0), new(2, 0), new(2, 1) } };
		public Map Map => null;
		public Vector3 TileToWorld(Vector2Int t) => new(t.x, 0, t.y);
		public Vector2Int WorldToTile(Vector3 w) => new((int)w.x, (int)w.z);
		public GemInstance GemAt(Vector2Int t) => null;
		public string WhyNotPlace(GemInstance g, Vector2Int t) => null;
		public bool Place(GemInstance g, Vector2Int t) => true;
		public string WhyNotStore(GemInstance g) => null;
		public bool Store(GemInstance g) => true;
		public int RocksPlaced => 0;
		public int RockLimit => 3;
		public bool HasRock(Vector2Int t) => false;
		public string WhyNotRock(Vector2Int t) => null;
		public bool PlaceRock(Vector2Int t) => true;
		public bool RemoveRock(Vector2Int t) => true;
		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => Way;
		public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int t) => t.x == 9 ? null : Way;
		public event Action Changed;
		public void Raise() => Changed?.Invoke();
	}

	class FakeRun : IRunLoop
	{
		public int GlobalRound => 0;
		public int World => 0;
		public ZoneDef Zone { get; set; } = new ZoneDef { Id = "forest" };
		public int StageInZone => 0;
		public int RoundInStage => 0;
		public int WaveInRound => 0;
		public int BestRound => 0;
		public RunPhase Phase { get; set; } = RunPhase.Fighting;
		public int EnemiesLeft => 0;
		public double CoreHealth => 1;
		public double CoreMaxHealth => 1;
		public bool Frozen { get; set; }
		public int Speed { get; set; } = 1;
		public int MaxSpeed => 3;
		public bool Farming { get; set; }
		public void StartRun() { }
		public bool GoToStage(int s) => true;
		public ddouble GoldPerMinute => default;
		public event Action Changed;
		public void Raise() => Changed?.Invoke();
	}

	static readonly GemDef ruby = new() { Id = "ruby", Name = "Ruby", Element = ElementType.Fire, Tier = 1 };
	static readonly EnemyDef slime = new() { Id = "slimey", Name = "Slimey", Element = ElementType.Nature, Role = EnemyRole.Common };
	static readonly EnemyDef boss = new() { Id = "big", Name = "Big", Element = ElementType.Dark, Role = EnemyRole.Boss };

	static void Frames(int count) { for (int i = 0; i < count; i++) { World.Frame(); World.LateFrame(); } }
	static int Objects => World.All.Count;

	/// <summary>Everything a run can raise, once.</summary>
	static void Everything(System.Random dice)
	{
		Vector3 at = new(dice.Next(16), 0, dice.Next(12));
		ElementType element = (ElementType)dice.Next(15);
		GameEvents.RaiseHitLanded(null, slime, 5, dice.Next(5) == 0, at);
		GameEvents.RaiseEnemyKilled(dice.Next(20) == 0 ? boss : slime, at);
		GameEvents.RaiseEnemyKilled(null, at);
		GameEvents.RaiseEnemyLeaked(slime, at);
		GameEvents.RaiseRockPlaced(new Vector2Int(1, 1));
		GameEvents.RaiseStageCleared(0);
		GameEvents.RaiseZoneCleared(0);
		GameEvents.RaiseDefeated();
		GameEvents.RaiseLineFired(element, at, at + new Vector3(0, 0, 4));
		GameEvents.RaiseAreaStruck(element, at, 1.5f);
		Effects.StatusHurt(StatusType.Burn, at);
		GameEvents.RaiseStatusChanged(null, StatusType.Slow, true);
		Effects.Muzzle(element, at);
		Effects.Impact(element, at, true);
		Effects.Line(element, at, at + new Vector3(3, 0, 1));
		Effects.Chain(element, new[] { at, at + Vector3.one, at + Vector3.forward * 3 });
		Effects.Burst(element, at, 2);
		Effects.Arrived(boss, at);
		Effects.ShowRange(at, 3, element);
		Effects.PreviewRock(new Vector2Int(3, 3));
	}

	static void NothingRunning()
	{
		bool fine = true;
		try
		{
			Everything(new System.Random(1));
			Effects.HideRange();
			Effects.HideRockPreview();
			Effects.Status(StatusType.Burn, null);
		}
		catch (Exception e) { fine = false; Console.WriteLine(e); }
		T("with no VisualDirector every call is harmless", fine && !Effects.Live);
	}

	static void MissingShaders()
	{
		Resources.Loader = null;
		VisualAssets.Clear();
		VisualDirector.Boot();
		VisualDirector.Boot();
		T("it boots once", World.All.Count(g => g.name == "Visuals") == 1 && Effects.Live);
		bool fine = true;
		try
		{
			System.Random dice = new(2);
			for (int i = 0; i < 50; i++) { Frames(1); Everything(dice); }
			Game.Run.Frozen = true;
			Frames(40);
			Game.Run.Frozen = false;
			Frames(40);
		}
		catch (Exception e) { fine = false; Console.WriteLine(e); }
		T("with every shader missing nothing throws and nothing is drawn", fine && VisualDirector.Live.Particles.Alive == 0 && VisualDirector.Live.Lines.Made == 0);
		World.Kill(VisualDirector.Live.gameObject);
		Frames(2);
		T("it can be taken down", !Effects.Live);
	}

	static void LoadShaders() => Resources.Loader = (path, type) => type == typeof(Shader) && path.StartsWith("Shaders/") ? new Shader { name = "GemTD/" + path[8..] } : null;

	static void StopsAndStaysCapped()
	{
		LoadShaders();
		VisualAssets.Clear();
		VisualDirector.Boot();
		Frames(3);
		System.Random dice = new(3);
		int most = 0;
		for (int i = 0; i < 1500; i++)
		{
			Everything(dice);
			Everything(dice);
			Frames(1);
			most = Math.Max(most, VisualDirector.Live.Particles.Alive);
		}
		int objects = Objects;
		for (int i = 0; i < 3000; i++) { Everything(dice); Frames(1); }
		T("a long mess makes no more objects", Objects == objects);
		T($"at most one system per kind and clock ({VisualDirector.Live.Particles.SystemCount})", VisualDirector.Live.Particles.SystemCount <= 22);
		T($"particles stay under their caps ({most})", most > 100 && most <= 600 * VisualDirector.Live.Particles.SystemCount);
		T("lines stay under their cap", VisualDirector.Live.Lines.Made <= FxLines.Most && VisualDirector.Live.Lines.Busy > 0);
		Effects.HideRange();
		Effects.HideRockPreview();
		((FakeRun)Game.Run).Zone = null;
		Frames(300);
		T("everything has ended a few seconds later", VisualDirector.Live.Particles.Alive - Drifting() == 0 && VisualDirector.Live.Lines.Busy == 0 && VisualDirector.Live.Shake.Strength == 0 && VisualDirector.Live.Wash.HurtAmount == 0);
		T("and nothing is left lit on the board", !VisualDirector.Live.Marks.RangeShown && VisualDirector.Live.Marks.DetoursShown == 0 && VisualDirector.Live.Marks.PathsShown == 0);
		((FakeRun)Game.Run).Zone = new ZoneDef { Id = "forest" };
	}

	/// <summary>Pollen in the air never ends; it's the only thing that shouldn't.</summary>
	static int Drifting() => World.All.SelectMany(g => g.comps).OfType<ParticleSystem>().Where(p => p.gameObject.name == "Dot").Sum(p => p.particleCount);

	static int Sent(string kind) => World.All.SelectMany(g => g.comps).OfType<ParticleSystem>().Where(p => p.gameObject.name == kind).Sum(p => p.Log.Count);

	static void SurvivesReboot()
	{
		int hears() { int before = VisualDirector.Live.Particles.Alive; GameEvents.RaiseEnemyKilled(slime, Vector3.zero); return VisualDirector.Live.Particles.Alive - before; }
		Frames(300);
		int once = hears();
		// What a scene reload does: the old one goes, the game drops its listeners, the new scene boots.
		World.Kill(VisualDirector.Live.gameObject);
		GameEvents.Clear();
		VisualDirector.Boot();
		Frames(3);
		int again = hears();
		T("after a reload it hears the game again, and only once", once > 0 && again > 0 && Math.Abs(again - once) <= 1);
	}

	static void Freezing()
	{
		Frames(300);
		FakeRun run = (FakeRun)Game.Run;
		Effects.Line(ElementType.Fire, Vector3.zero, Vector3.one);
		Effects.Death(boss, Vector3.zero);
		Frames(2);
		run.Frozen = true;
		Frames(1);
		int hanging = VisualDirector.Live.Particles.Alive;
		Frames(200);
		T("the world's effects hang while time is frozen", hanging > 0 && VisualDirector.Live.Particles.Alive == hanging && VisualDirector.Live.Lines.Busy == 1);
		T("the frost is up and the way is marked", VisualDirector.Live.Wash.Frost == 1 && VisualDirector.Live.Marks.PathsShown == 1);
		Effects.RockPlaced(Vector3.zero);
		int more = VisualDirector.Live.Particles.Alive;
		Frames(200);
		T("the player's own effects still run", more > hanging && VisualDirector.Live.Particles.Alive == hanging);
		((FakeBoard)Game.Board).Way.Add(new() { new(5, 5), new(5, 6) });
		((FakeBoard)Game.Board).Raise();
		Frames(1);
		T("a new route shows at once", VisualDirector.Live.Marks.PathsShown == 2);
		run.Frozen = false;
		Frames(300);
		T("and all of it goes when time runs on", VisualDirector.Live.Particles.Alive - Drifting() == 0 && VisualDirector.Live.Wash.Frost == 0 && VisualDirector.Live.Marks.PathsShown == 0);
	}

	static void Enemies()
	{
		Monster monster = Spawn(out GameObject body);
		Frames(2);
		EnemyLook look = EnemyLook.Of(monster);
		T("a live enemy has a look", look != null);
		if (look == null) return;
		MeshRenderer skin = look.gameObject.AddComponent<MeshRenderer>();
		look.Measure();

		monster.RaiseEvent(TriggerType.OnHit, new TriggerContext { Entity = monster });
		Frames(1);
		T("a hit flashes and squashes it", look.Flash > 0 && look.Squash > 0 && (skin.User & 31) > 0);
		Frames(150);
		T("and it settles", look.Flash == 0 && look.Squash == 0 && skin.User == 0);

		int before = Sent("Glint");
		GameEvents.RaiseStatusChanged(monster, StatusType.Slow, true);
		GameEvents.RaiseStatusChanged(monster, StatusType.Freeze, true);
		Frames(20);
		T("the worst status is the one shown", look.Showing == StatusType.Freeze && skin.User != 0);
		Frames(60);
		T("a status gives off particles", Sent("Glint") > before);
		GameEvents.RaiseStatusChanged(monster, StatusType.Freeze, false);
		Frames(1);
		T("when it wears off the next one shows", look.Showing == StatusType.Slow && skin.User != 0);
		GameEvents.RaiseStatusChanged(monster, StatusType.Slow, false);
		Frames(1);
		T("and then none", look.Showing == null && skin.User == 0);
		before = Sent("Drop");
		GameEvents.RaiseStatusHurt(null, monster, StatusType.Poison, 1);
		T("a poison tick drips", Sent("Drop") > before);

		Monster fresh = Spawn(out GameObject freshBody);
		GameEvents.RaiseStatusChanged(fresh, StatusType.Burn, true);
		T("a status in an enemy's first step isn't missed", EnemyLook.Of(fresh)?.Showing == StatusType.Burn);
		World.Kill(freshBody);

		World.Kill(body);
		Frames(1);
		T("a gone enemy leaves nothing behind", EnemyLook.Count == 0);

		for (int i = 0; i < 60; i++) { Spawn(out GameObject each); Frames(2); World.Kill(each); }
		T("nor do sixty", EnemyLook.Count == 0);
	}

	static Monster Spawn(out GameObject body)
	{
		Monster monster = new Monster(ScriptableObject.CreateInstance<MonsterPlan>());
		body = new GameObject("enemy");
		ModelLibrary.Enemy("slimey", body.transform);
		body.AddComponent<MonsterController>().Init(monster);
		return monster;
	}

	static void Shots()
	{
		GameObject root = new("shot");
		root.AddComponent<TowerDefence.Projectile.ProjectileController>();
		GameObject model = ModelLibrary.Projectile(ElementType.Fire, root.transform);
		ProjectileLook look = model.GetComponent<ProjectileLook>();
		model.transform.position = new Vector3(0, -100, 0);
		Frames(3);
		int quiet = VisualDirector.Live.Particles.Alive;
		T("a parked shot shows nothing", !look.Flying);
		model.transform.position = new Vector3(1, 0.4f, 1);
		Frames(1);
		TrailRenderer trail = model.GetComponentsInChildren<TrailRenderer>().FirstOrDefault();
		T("a launched one flashes and trails", look.Flying && trail != null && trail.emitting && VisualDirector.Live.Particles.Alive > quiet);
		model.transform.position = new Vector3(0, -100, 0);
		Frames(1);
		T("and stops when it's parked again", !trail.emitting);
		model.transform.position = new Vector3(5, 0.4f, 1);
		Frames(1);
		T("the next launch reuses the trail", trail.emitting && model.GetComponentsInChildren<TrailRenderer>().Length == 1);
		World.Kill(root);

		GameObject other = new("not a shot");
		GameObject borrowed = ModelLibrary.Projectile(ElementType.Ice, other.transform);
		borrowed.transform.position = new Vector3(5, 0.4f, 1);
		Frames(2);
		T("the model used for something else has no trail", !borrowed.GetComponent<ProjectileLook>().Flying);
		World.Kill(other);
	}

	static void Camera_()
	{
		Camera camera = Camera.main;
		Vector3 home = new(3, 9, -4);
		camera.transform.position = home;
		VisualDirector.Live.Shake.Knock(1);
		bool moved = false;
		for (int i = 0; i < 100; i++)
		{
			Frames(1);
			RenderPipelineManager.Draw(camera, () => moved |= camera.transform.position != home);
			if (camera.transform.position != home) { T("the camera is always put back", false); return; }
		}
		T("the camera shakes only while it's drawn", moved);
	}

	static void Settings()
	{
		VisualSettings.ReducedMotion = true;
		VisualDirector.Live.Shake.Knock(1);
		T("reduced motion: no shake", VisualDirector.Live.Shake.Strength == 0 && !VisualSettings.Shake);
		GameObject body = new("gem");
		GemLook look = ModelLibrary.Gem("ruby", body.transform).GetComponentInParent<GemLook>();
		look.Land();
		Frames(1);
		T("reduced motion: no squash", look.Squash == 0);
		VisualSettings.ReducedMotion = false;
		look.Land();
		Frames(1);
		T("and with it off there is", look.Squash > 0);
		World.Kill(body);

		VisualSettings.Quality = VisualQuality.Low;
		Frames(1);
		Volume volume = World.All.SelectMany(g => g.comps).OfType<Volume>().First();
		T("low quality turns post-processing off", !volume.enabled && !Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing);
		VisualSettings.Quality = VisualQuality.High;
		Frames(1);
		T("high quality turns it on", volume.enabled && Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing);
		T("the choice is kept", PlayerPrefs.GetInt("visual.quality", -1) == (int)VisualQuality.High);
	}

	static void Zones()
	{
		string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../Docs/content/enemies.json"));
		string zones = json[..json.IndexOf("\"enemies\"")];
		List<string> ids = Regex.Matches(zones, "\"id\": \"(\\w+)\"").Select(m => m.Groups[1].Value).ToList();
		T($"every zone has a mood ({ids.Count})", ids.Count == 12 && ids.All(id => Moods.Known.Contains(id) && ZonePalette.Get(id).Zone == id));

		SceneMood mood = VisualDirector.Live.Mood;
		((FakeRun)Game.Run).Zone = new ZoneDef { Id = "hell" };
		Color was = mood.Now.Fog;
		Frames(10);
		Color midway = mood.Now.Fog;
		T("the next zone comes in gradually", mood.Changing && midway.r != was.r && midway.r != Moods.Of("hell").Fog.r);
		Frames(200);
		T("and gets there", !mood.Changing && Math.Abs(RenderSettings.fogColor.r - Moods.Of("hell").Fog.r) < 1e-4);
		// The stand-in rotation knows no pitch, so the camera can't look down here: only that it copes with looking elsewhere.
		Camera.main.transform.position = new Vector3(8, 45, -20);
		Frames(3);
		T("a camera that looks past the board changes nothing", RenderSettings.fogDensity > 0);
		T("an unknown zone still has a sky", Moods.Of("nowhere").SunStrength > 0 && Moods.Of(null).SunStrength > 0);
	}

	static void Tints()
	{
		uint word = ModelTint.Pack(1, new Color(1, 0, 1), 0.5f);
		T("tint packs into place", (word & 31) == 31 && (word >> 5 & 31) is 15 or 16 && (word >> 10 & 15) == 15 && (word >> 14 & 15) == 0 && (word >> 18 & 15) == 15);
		T("no tint is no word at all", ModelTint.Pack(0, new Color(0, 0, 0), 0) == 0);
		// Read as a float it must be an ordinary number, whatever is packed: the GPU may change any other kind.
		bool ordinary = true;
		System.Random dice = new(5);
		for (int i = 0; i < 5000; i++)
		{
			float seen = BitConverter.UInt32BitsToSingle(ModelTint.Pack((float)dice.NextDouble(), new Color((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble()), (float)dice.NextDouble()));
			ordinary &= float.IsNormal(seen);
		}
		T("a packed word is an ordinary float", ordinary);
	}

	static void Roles()
	{
		T("material names map to shared materials", VisualAssets.RoleOf("Gem") == "Gem" && VisualAssets.RoleOf("Gem.001") == "Gem" && VisualAssets.RoleOf("glow (Instance)") == "Glow" && VisualAssets.RoleOf("Gold") == "Metal" && VisualAssets.RoleOf("Eye") == "Gloss" && VisualAssets.RoleOf("Ground") == "Stone" && VisualAssets.RoleOf("Body") == "Toy" && VisualAssets.RoleOf(null) == "Toy");
		string art = Path.Combine(AppContext.BaseDirectory, "../../../Assets/Resources/Art/Materials/");
		bool whole = true;
		foreach (string role in VisualAssets.Roles)
		{
			// The material's shader is a guid in a text file: worth knowing it still points at one.
			string guid = File.Exists(art + role + ".mat") ? Regex.Match(File.ReadAllText(art + role + ".mat"), "m_Shader: .*guid: (\\w+)").Groups[1].Value : "none";
			bool found = Directory.GetFiles(art + "../../Shaders", "*.shader.meta").Any(meta => File.ReadAllText(meta).Contains("guid: " + guid));
			if (!found) Console.WriteLine($"  {role}.mat has no shader");
			whole &= found;
		}
		T("every shared material exists and knows its shader", whole);
		GameObject holder = new("holder");
		GameObject model = ModelLibrary.Env("forest", "nothing_here", holder.transform);
		T("a missing model is a painted stand-in", model.name == "Model" && model.GetComponent<Renderer>().sharedMaterial?.shader?.name == "GemTD/Toy");
		World.Kill(holder);
	}

	/// <summary>The real game this time, started the way the scene starts it.</summary>
	static void WholeGame()
	{
		foreach (GameObject old in World.All.ToList()) World.Kill(old);
		foreach (Type manager in new[] { typeof(TowerDefence.Manager.TickManager), typeof(TowerDefence.Stages.EntityWaveManager), typeof(TowerDefence.Manager.GameManager) }) manager.GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
		EntityManager.Instance = null;
		Camera.main = null;
		List<string> errors = new();
		Debug.Listener = line => { if (line != null && line.StartsWith("ERROR")) errors.Add(line); };
		new GameObject("Game").AddComponent<GameBootstrap>();
		T("the bootstrap starts the visuals", Effects.Live && errors.Count == 0);
		Frames(5);
		if (Game.Run.Phase == RunPhase.Idle)
		{
			T("the way is marked before the first wave", VisualDirector.Live.Marks.PathsShown > 0);
			Game.Run.StartRun();
		}
		Frames(1500);
		T("the zone's light is on", RenderSettings.sun != null && RenderSettings.sun.intensity > 0 && VisualDirector.Live.Mood.Zone == Game.Run.Zone.Id);
		Game.Run.Frozen = true;
		Frames(60);
		T("freezing shows", VisualDirector.Live.Wash.Frost == 1 && VisualDirector.Live.Marks.PathsShown > 0);
		Game.Run.Frozen = false;
		Frames(600);
		RealFight();
		T("it plays on without a complaint", errors.Count == 0);
		foreach (string error in errors.Take(3)) Console.WriteLine("  " + error);
		Debug.Listener = null;
	}

	/// <summary>Three gems of every way of attacking, and one for every status they leave, against a crowd from the real tables.</summary>
	static void RealFight()
	{
		int hits = 0, lines = 0, areas = 0, on = 0, ticks = 0, tinted = 0, drawn = 0, most = 0;
		GameEvents.HitLanded += (gem, def, amount, crit, at) => hits++;
		GameEvents.LineFired += (element, from, to) => lines++;
		GameEvents.AreaStruck += (element, centre, radius) => areas++;
		GameEvents.StatusChanged += (entity, status, begins) => { if (begins) on++; };
		GameEvents.StatusHurt += (gem, def, status, amount, at) => ticks++;
		List<GemDef> gems = GemLibrary.All.GroupBy(g => g.Shape).SelectMany(g => g.Take(3))
			.Concat(GemLibrary.All.Where(g => g.OnHits.Count > 0).GroupBy(g => g.OnHits[0].Status).Select(g => g.First())).Distinct().ToList();
		List<Vector2Int> plots = Game.Board.Map.AllTiles().Where(t => t.Type == TowerDefence.Map.TileType.Buildable && Game.Board.GemAt(t.Position) == null).Select(t => t.Position).ToList();
		for (int i = 0; i < gems.Count && i < plots.Count; i++)
			GemFactory.Create(new GemInstance { DefId = gems[i].Id, OnBoard = true, X = plots[i].x, Y = plots[i].y }, Game.Board.TileToWorld(plots[i]));
		EnemyDef[] crowd = EnemyLibrary.All.Where((def, i) => i % 9 == 0).ToArray();
		GameBootstrap.Instance.Run.Compose = (round, wave) => crowd.Skip(wave * 4 % crowd.Length).Take(4).Select(def => new WaveSpawn { Enemy = def, Count = 3, Period = 0.5f }).ToList();
		for (int i = 0; i < 160; i++)
		{
			Frames(15);
			most = Math.Max(most, VisualDirector.Live.Particles.Alive);
			drawn = Math.Max(drawn, VisualDirector.Live.Lines.Busy);
			tinted = Math.Max(tinted, World.All.SelectMany(o => o.comps).OfType<EnemyLook>().Count(look => look.Showing != null));
		}
		Console.WriteLine($"  {gems.Count} gems, {crowd.Length} kinds of enemy: {hits} hits, {lines} lines, {areas} areas, {on} statuses, {ticks} ticks; at once {most} particles, {drawn} lines, {tinted} tinted");
		T("hits, beams and areas from the real gems are drawn", hits > 0 && lines > 0 && areas > 0 && drawn > 0 && most > 0);
		T("their statuses show on the enemies", on > 0 && tinted > 0);
		T("the gems' stand-in streaks stay out of it", !World.All.Any(o => o.name.EndsWith(" flash")));
	}

	static int Main()
	{
		Camera.main = new GameObject("Main Camera").AddComponent<Camera>();
		Camera.main.transform.position = new Vector3(8, 12, -4);
		Game.Board = new FakeBoard();
		Game.Run = new FakeRun();
		NothingRunning();
		MissingShaders();
		StopsAndStaysCapped();
		SurvivesReboot();
		Freezing();
		Enemies();
		Shots();
		Camera_();
		Settings();
		Zones();
		Tints();
		Roles();
		WholeGame();
		return bad;
	}
}
