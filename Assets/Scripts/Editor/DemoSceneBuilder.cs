#if UNITY_EDITOR
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Tower;
using TowerDefence.Manager;
using TowerDefence.Map;
using TowerDefence.Stages;
using UnityEditor;
using UnityEngine;

namespace TowerDefence.Editor
{
	/// <summary>
	/// Does the by-hand scene setup from CLAUDE.md's "Testing / MVP demo" in one click: every manager on
	/// one GameObject, every MvpDemoSpawner field assigned, and the camera looking straight down at the
	/// map. Reuses the GameObject an existing GameManager is on (filling in whatever it's missing), so
	/// it's safe to re-run and to use on SampleScene. Changes the open scene but doesn't save it.
	/// </summary>
	public static class DemoSceneBuilder
	{
		const string ROOT = "Assets/Examples";

		[MenuItem("Tools/TowerDefence/Set Up Demo In Open Scene")]
		public static void Build()
		{
			if (Load<GameObject>("Prefabs/MapContainer.prefab") == null) ExampleContentGenerator.Generate();

			GameManager existing = Object.FindAnyObjectByType<GameManager>();
			GameObject host = existing != null ? existing.gameObject : new GameObject("TowerDefence Demo");
			if (existing == null) Undo.RegisterCreatedObjectUndo(host, "Set Up Demo");

			Ensure<TickManager>(host);
			Ensure<EntityManager>(host);
			Ensure<GameManager>(host);
			Ensure<EntityWaveManager>(host);
			Ensure<RoundManager>(host);
			Ensure<HudDisplay>(host);
			UpgradeMenu upgradeMenu = Ensure<UpgradeMenu>(host);
			MainMenu mainMenu = Ensure<MainMenu>(host);
			MvpDemoSpawner spawner = Ensure<MvpDemoSpawner>(host);

			Undo.RecordObject(mainMenu, "Set Up Demo");
			mainMenu.UpgradeMenu = upgradeMenu;

			Undo.RecordObject(spawner, "Set Up Demo");
			spawner.UpgradeMenu = upgradeMenu;
			spawner.TowerPrefab = Load<GameObject>("Prefabs/BasicTower.prefab");
			spawner.TowerPlan = null; // No free Tower on a wall tile at (0,0) - place them from the Mulligan.
			spawner.MonsterPrefab = Load<GameObject>("Prefabs/BasicMonster.prefab");
			spawner.MonsterPlan = null; // Nor a stationary target dummy - the waves are the targets.
			spawner.MapContainer = Load<GameObject>("Prefabs/MapContainer.prefab");
			spawner.MapPlan = Load<MapPlan>("Maps/TestMap.asset");
			spawner.WaveMonster = Load<MonsterPlan>("Monsters/Slimey.asset");
			spawner.WaveElite = Load<MonsterPlan>("Monsters/DireWolf.asset");
			spawner.AvailableTowers = AssetDatabase.FindAssets("t:TowerPlan", new[] { $"{ROOT}/Towers" })
				.Select(guid => AssetDatabase.LoadAssetAtPath<TowerPlan>(AssetDatabase.GUIDToAssetPath(guid)))
				.ToList();

			FrameCamera(spawner.MapPlan);
			Selection.activeGameObject = host;
			Debug.Log($"Demo set up on '{host.name}' with {spawner.AvailableTowers.Count} Towers. Press Play, Reroll, place a few Towers, then Start Next Wave.");
		}

		static void FrameCamera(MapPlan plan)
		{
			Camera camera = Camera.main;
			if (camera == null) return;

			// `TowerDefence.Map.Map` spelled out - see MapSmokeTest's MapGrid alias for why.
			TowerDefence.Map.Map map = MapGenerator.LoadMap(plan);
			Undo.RecordObject(camera, "Set Up Demo");
			Undo.RecordObject(camera.transform, "Set Up Demo");
			camera.transform.position = new Vector3((map.Width - 1) / 2f, 20f, (map.Height - 1) / 2f);
			camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
			camera.orthographic = true;
			camera.orthographicSize = map.Height / 2f + 1f;
		}

		static T Ensure<T>(GameObject host) where T : Component
		{
			T component = host.GetComponent<T>();
			return component != null ? component : Undo.AddComponent<T>(host);
		}

		static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{ROOT}/{path}");
	}
}
#endif
