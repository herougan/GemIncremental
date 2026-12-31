using System;
using System.Collections.Generic;
using Player;
using TowerDefence.Entity;
using TowerDefence.Manager;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// One of each forge, and what connects them to the game. Player owns the set, one per save; Install puts it into play.
	///
	/// Boot order: Game.Reset, then the wallet, save, inventory, board and run, then Install, then
	/// Game.Save.Load. Installing again is safe (it replaces whatever was installed), and a board or
	/// inventory that turns up later is noticed on the next tick.
	/// </summary>
	public class ForgeSet
	{
		static ForgeSet installed;

		public readonly Foundry Foundry = new();
		public readonly Attunement Attunement = new();
		public readonly Architect Architect = new();
		public readonly GemCutter GemCutter = new();
		public readonly Treasury Treasury = new();
		public readonly Runeforge Runeforge = new();
		public readonly ResearchLab Research = new();
		public readonly Sanctum Sanctum = new();
		public readonly Works Works = new();
		public readonly Champion Champion = new();
		public readonly StarChart StarChart = new();
		public readonly Crucible Crucible = new();
		public readonly Dawn Dawn = new();

		/// <summary>In the order a menu should list them.</summary>
		public IReadOnlyList<Forge> All { get; }

		IBoard board;
		IInventory inventory;
		ISaveSystem save;

		public ForgeSet() => All = new Forge[] { Foundry, Attunement, Architect, GemCutter, Treasury, Runeforge, Research, Sanctum, Works, Champion, StarChart, Crucible, Dawn };

		public void Install()
		{
			installed?.Uninstall();
			installed = this;

			foreach (Forge forge in All)
			{
				Game.Forges[forge.Id] = forge;
				EntityManager.RegisterEnhancementSystem(forge);
				forge.Listen(true);
			}
			Game.Runeforge = Runeforge;
			Game.GemCutter = GemCutter;
			Game.Research = Research;
			Game.Works = Works;

			// Whatever a Share can read: a gem's level or place, its neighbours, rocks, discoveries, zones cleared.
			GameEvents.GemLevelled += OnGem;
			GameEvents.GemPlaced += OnGem;
			GameEvents.GemFused += OnGem;
			GameEvents.GemDiscovered += OnDiscovered;
			GameEvents.RockPlaced += OnRock;
			GameEvents.ZoneCleared += OnZone;
			TickManager.OnTick += Tick;
			Connect();
		}

		public void Uninstall()
		{
			if (installed == this) installed = null;
			foreach (Forge forge in All)
			{
				if (Game.Forges.TryGetValue(forge.Id, out IForge current) && current == forge) Game.Forges.Remove(forge.Id);
				EntityManager.UnregisterEnhancementSystem(forge);
				forge.Listen(false);
			}
			GameEvents.GemLevelled -= OnGem;
			GameEvents.GemPlaced -= OnGem;
			GameEvents.GemFused -= OnGem;
			GameEvents.GemDiscovered -= OnDiscovered;
			GameEvents.RockPlaced -= OnRock;
			GameEvents.ZoneCleared -= OnZone;
			TickManager.OnTick -= Tick;
			if (board != null) board.Changed -= Refresh;
			if (inventory != null) inventory.Changed -= Refresh;
			board = null; inventory = null; save = null;
		}

		void Tick(float dt)
		{
			Connect();
			Research.Settle();
		}

		/// <summary>Follows the board and inventory now in play, and joins the save. A handful of comparisons when nothing is new.</summary>
		void Connect()
		{
			if (board != Game.Board)
			{
				if (board != null) board.Changed -= Refresh;
				board = Game.Board;
				if (board != null) board.Changed += Refresh;
				Refresh();
			}
			if (inventory != Game.Inventory)
			{
				if (inventory != null) inventory.Changed -= Refresh;
				inventory = Game.Inventory;
				if (inventory != null) inventory.Changed += Refresh;
				Refresh();
			}
			if (save != Game.Save)
			{
				save = Game.Save;
				if (save != null) foreach (Forge forge in All) save.Register(forge);
			}
		}

		static void Refresh() => EntityManager.MarkEnhancementsDirty();
		static void OnGem(GemInstance gem) => Refresh();
		static void OnDiscovered(string gemId) => Refresh();
		static void OnRock(Vector2Int tile) => Refresh();
		static void OnZone(int zone) => Refresh();
	}
}
