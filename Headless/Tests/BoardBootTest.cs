using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GemTD;
using TowerDefence.Manager;
using UnityEngine;
using static BoardFakes;

/// <summary>Booting from nothing but the scene's one component, framing the map, and turning a finger into a tile.</summary>
static class BoardBootTest
{
	static int Main()
	{
		Framing();
		Boot();
		Fingers();
		SceneFile();
		return Bad;
	}

	#region Framing

	/// <summary>Where a point lands on the screen, 0 to 1, worked out the long way round.</summary>
	static (double x, double y, double depth) Project(Vector3 p, Vector3 eye, float yaw, float pitch, float fov, float aspect)
	{
		double a = yaw * Math.PI / 180, b = pitch * Math.PI / 180;
		double x = p.x - eye.x, y = p.y - eye.y, z = p.z - eye.z;
		(x, z) = (x * Math.Cos(a) - z * Math.Sin(a), x * Math.Sin(a) + z * Math.Cos(a)); // undo the heading
		(y, z) = (y * Math.Cos(b) + z * Math.Sin(b), -y * Math.Sin(b) + z * Math.Cos(b)); // then the tilt
		double half = Math.Tan(fov * Math.PI / 360) * z;
		return (x / (half * aspect) / 2 + 0.5, y / half / 2 + 0.5, z);
	}

	static void Framing()
	{
		List<Vector3> corners = BoardCamera.Corners(16, 12);
		bool inside = true, snug = true;
		foreach ((string name, float width, float height, float yaw) in new[] { ("phone upright", 1080f, 2340f, 90f), ("phone on its side", 2340f, 1080f, 0f), ("tablet", 2048f, 1536f, 0f), ("desktop", 1920f, 1080f, 0f) })
		{
			foreach (Rect free in new[] { new Rect(0, 0, 1, 1), new Rect(0.02f, 0.3f, 0.96f, 0.55f), new Rect(0, 0.1f, 0.6f, 0.8f) })
			{
				float aspect = width / height;
				Vector3 eye = BoardCamera.Fit(corners, yaw, 56, 30, aspect, free);
				var seen = corners.Select(c => Project(c, eye, yaw, 56, 30, aspect)).ToList();
				double left = seen.Min(s => s.x), right = seen.Max(s => s.x), bottom = seen.Min(s => s.y), top = seen.Max(s => s.y);
				const double Hair = 1e-4;
				inside &= seen.All(s => s.depth > 1) && left > free.x - Hair && right < free.x + free.width + Hair && bottom > free.y - Hair && top < free.y + free.height + Hair;
				double fillsX = (right - left) / free.width, fillsY = (top - bottom) / free.height;
				snug &= Math.Max(fillsX, fillsY) > 0.93;
				if (free.width == 1)
				{
					var a = Project(new Vector3(7, 0, 5), eye, yaw, 56, 30, aspect);
					var b = yaw == 90 ? Project(new Vector3(7, 0, 6), eye, yaw, 56, 30, aspect) : Project(new Vector3(8, 0, 5), eye, yaw, 56, 30, aspect);
					Console.WriteLine($"  {name}: a tile in the middle is {Math.Abs(a.x - b.x) * width:0} of {width:0} pixels across");
				}
			}
		}
		T("the whole map is inside the free part of the screen, on every shape of it", inside);
		T("and as large as it can be there", snug);
	}

	#endregion Framing

	static void Boot()
	{
		NewGame();
		foreach (GameObject old in World.All.ToList()) World.Kill(old);
		foreach (Type manager in new[] { typeof(TickManager), typeof(TowerDefence.Stages.EntityWaveManager), typeof(GameManager) }) manager.GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
		TowerDefence.Entity.EntityManager.Instance = null;
		Run.Detach();
		TheBoard.Detach();
		RealTables();
		Camera.main = null;
		TickManager.Speed = 3;
		TickManager.Frozen = true;
		List<string> errors = new();
		Debug.Listener = line => { if (line != null && line.StartsWith("ERROR")) errors.Add(line); };

		GameObject scene = new GameObject("Game");
		GameBootstrap boot = scene.AddComponent<GameBootstrap>();
		T("the game boots from one component, whatever else is there or not", Game.Board == boot.Board && Game.Run == boot.Run && Game.Mulligan == boot.Mulligan && errors.Count == 0, string.Join("; ", errors));
		string missing = string.Join(", ", typeof(Game).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType.IsInterface && f.GetValue(null) == null).Select(f => f.Name));
		Console.WriteLine($"  empty slots: {(missing == "" ? "none" : missing)}; forges: {Game.Forges.Count}");
		T("every manager is up, at normal speed and thawed", TickManager.Instance != null && GameManager.Instance != null && !TickManager.Frozen && TickManager.Speed == 1);
		T("the map is on screen", OnScreen(boot.Board));
		// A save from an earlier run may have brought any stage and any number of rocks, so nothing here counts on a new game.
		while (boot.Board.RocksPlaced > 0) boot.Board.RemoveRock(boot.Board.Rocks[0]);
		World.Frame();
		Vector2Int spot = boot.Board.Map.GetTilesOfType(TowerDefence.Map.TileType.Floor).Select(t => t.Position).First(t => boot.Board.WhyNotRock(t) == null);
		T("a rock shows up", boot.Board.PlaceRock(spot) && OnScreen(boot.Board));
		string home = Board.MapKeyFor(boot.Run.GlobalStage);
		boot.Run.Load("{\"Stage\":3,\"BestRound\":30,\"Core\":1}");
		World.Frame();
		T("another stage replaces the map, rocks and all", OnScreen(boot.Board));
		boot.Run.Load("{\"Stage\":2,\"BestRound\":30,\"Core\":1}");
		World.Frame();
		T("coming back brings the rock back", (home != Board.MapKeyFor(2) || boot.Board.HasRock(spot)) && OnScreen(boot.Board));
		while (boot.Board.RocksPlaced > 0) boot.Board.RemoveRock(boot.Board.Rocks[0]);
		World.Frame();
		T("and it goes again", OnScreen(boot.Board));

		int started = 0;
		GameEvents.RoundStarted += g => started++;
		if (Game.Run.Phase == RunPhase.Idle) Game.Run.StartRun();
		Frames(500);
		T("and it plays", started == 1 && Game.Run.Phase == RunPhase.Fighting && errors.Count == 0, string.Join("; ", errors.Take(2)));

		int ticks = 0;
		boot.Run.Compose = (g, wave) => { ticks++; return new List<WaveSpawn>(); };
		World.Kill(scene);
		foreach (GameObject old in World.All.ToList()) World.Kill(old);
		GameObject second = new GameObject("Game");
		GameBootstrap again = second.AddComponent<GameBootstrap>();
		Game.Run.StartRun();
		ticks = 0;
		Frames(400);
		T("reloading the scene leaves nothing of the old game running", Game.Run == again.Run && again.Run != boot.Run && ticks == 0 && errors.Count == 0, string.Join("; ", errors.Take(2)));
		new GameObject("Game too").AddComponent<GameBootstrap>();
		T("a second bootstrap steps aside", GameBootstrap.Instance == again && Game.Run == again.Run);
		World.Kill(second);
		Debug.Listener = null;
	}

	/// <summary>One piece for every tile, rock and way in, and a Core, whatever state the board is in.</summary>
	static bool OnScreen(Board board)
	{
		int Pieces(string name) => World.All.Count(g => g.name == name || g.name.StartsWith(name + "_"));
		int Of(params TowerDefence.Map.TileType[] types) => board.Map.AllTiles().Count(t => types.Contains(t.Type));
		return Pieces("floor") == Of(TowerDefence.Map.TileType.Floor, TowerDefence.Map.TileType.Rock, TowerDefence.Map.TileType.Source, TowerDefence.Map.TileType.Destination)
			&& Pieces("wall") == Of(TowerDefence.Map.TileType.Wall) && Pieces("buildable") == Of(TowerDefence.Map.TileType.Buildable)
			&& Pieces("rock") == board.RocksPlaced && Pieces("source") == Of(TowerDefence.Map.TileType.Source) && World.All.Count(g => g.name == "core") == 1;
	}

	static void Fingers()
	{
		NewGame("ruby", "sapphire");
		BoardInput.Clear();
		TheBoard.EnterStage(0);
		TheBoard.FillIfEmpty();
		Camera.main = new GameObject("Camera").AddComponent<Camera>();
		new GameObject("Input").AddComponent<BoardInput>();
		List<string> heard = new();
		BoardInput.Tapped += t => heard.Add($"tap {t}");
		BoardInput.Dragged += (a, b) => heard.Add($"drag {a} {b}");
		BoardInput.Dropped += (a, b) => heard.Add($"drop {a} {b}");
		// The stub camera puts a world unit at 40 pixels.
		void At(float x, float z) => Input.mousePosition = new Vector3(x * 40 + 300, z * 40 + 100, 0);
		void Down() { Input.click = true; World.Frame(); }
		void Up() { Input.released = true; World.Frame(); Input.released = false; }

		At(4.3f, 2.8f); Down(); Up();
		T("a tap names the tile under it", heard.SequenceEqual(new[] { "tap (4,3)" }), string.Join("; ", heard));
		heard.Clear();
		At(4, 3); Down(); At(5, 3); World.Frame(); At(5.2f, 3.1f); World.Frame(); At(6, 4); World.Frame(); Up();
		T("a drag is told tile by tile, and where it ends", heard.SequenceEqual(new[] { "drag (4,3) (5,3)", "drag (4,3) (6,4)", "drop (4,3) (6,4)" }), string.Join("; ", heard));
		heard.Clear();
		BoardInput.Blocked = p => p.x < 500;
		At(4, 3); Down(); Up();
		At(-3, 3); Down(); Up();
		At(40, 3); BoardInput.Blocked = _ => false; Down(); Up();
		T("nothing from behind the interface or off the map", heard.Count == 0, string.Join("; ", heard));
		BoardInput.Clear();
	}

	/// <summary>Unity isn't here to open it, but the references can be checked: every id used is defined, and the script is the bootstrap.</summary>
	static void SceneFile()
	{
		string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../.."));
		string scene = File.ReadAllText(Path.Combine(root, "Assets/Scenes/Game.unity"));
		string Guid(string meta) => File.ReadAllLines(Path.Combine(root, meta)).First(l => l.StartsWith("guid: ")).Substring(6).Trim();
		HashSet<string> defined = new(System.Text.RegularExpressions.Regex.Matches(scene, @"(?m)^--- !u!\d+ &(\d+)").Select(m => m.Groups[1].Value));
		List<string> used = System.Text.RegularExpressions.Regex.Matches(scene, @"\{fileID: (\d+)\}").Select(m => m.Groups[1].Value).Where(id => id != "0").ToList();
		T("the scene holds together and runs the bootstrap", used.Count >= 10 && used.All(defined.Contains) && scene.Contains(Guid("Assets/Scripts/Game/GameBootstrap.cs.meta")) && scene.Contains("m_TagString: MainCamera"));
		string settings = File.ReadAllText(Path.Combine(root, "ProjectSettings/EditorBuildSettings.asset"));
		T("it's the first scene in the build", settings.IndexOf("Game.unity") > 0 && settings.IndexOf("Game.unity") < settings.IndexOf("SampleScene") && settings.Contains(Guid("Assets/Scenes/Game.unity.meta")));
	}
}
