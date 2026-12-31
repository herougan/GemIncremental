// The Arena's own boot, minus the screen, and a way to play one half of a battle between any two setups.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Manager;
using TowerDefence.Stages;
using UnityEngine;

static class ArenaRig
{
	public static Arena Arena;
	public static double Seconds;

	public static void Boot()
	{
		Application.persistentDataPath = Path.Combine(Path.GetTempPath(), $"gemtd-arena-{Environment.ProcessId}");
		Directory.CreateDirectory(Application.persistentDataPath);
		AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(Application.persistentDataPath, true);
		EnemyFx.Enabled = ShotArt.Enabled = false;
		GameObject game = new("Game");
		game.AddComponent<EntityManager>();
		game.AddComponent<TickManager>();
		game.AddComponent<GameManager>();
		GameManager.Instance.Player.Forges.Uninstall();
		Inventory inventory = new();
		Game.Wallet = new Wallet();
		Game.Inventory = inventory;
		Game.Levels = new GemLevels();
		Board board = new();
		Game.Board = board;
		Game.Run = Game.Arena = Arena = new Arena(board, inventory);
		board.Attach();
		Teams teams = new();
		Game.Teams = teams;
		teams.Attach(board);
		Arena.Attach();
		game.AddComponent<EntityWaveManager>();
		Arena.Load(null);
		Arena.Open();
	}

	public static void Pass()
	{
		TickManager.Step(0.02f);
		if (World.Doomed.Count == 0) return;
		foreach (UnityEngine.Object gone in World.Doomed.ToArray()) World.Kill(gone);
		World.Doomed.Clear();
	}

	/// <summary>What the warband of one does to the field of the other.</summary>
	public static ArenaHalf Half(ArenaSetup attacker, ArenaSetup defender)
	{
		Arena.Bench(attacker, defender);
		Seconds = 0;
		while (Arena.Step == ArenaStep.Attack) { Pass(); Seconds += 0.02; }
		ArenaHalf half = Arena.Out;
		Arena.GiveUp();
		Arena.GoHome();
		return half;
	}
}
