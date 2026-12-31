using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The player's own game as the lab may borrow it: the board, and everything that makes gems stronger. It's
	/// taken as text on the way in and never handed back, so nothing done in the lab can reach the real save.
	/// </summary>
	[Serializable]
	public class LabCopy
	{
		[Serializable]
		public class Part { public string Key, Json; }
		[Serializable]
		public class Bonus { public string Enemy; public double Value; }

		public LabSetup Board = new();
		/// <summary>The forges and the places next door, each as it saves itself.</summary>
		public List<Part> Parts = new();
		public List<Bonus> Bestiary = new();
		public List<string> Discovered = new();
		/// <summary>The furthest round, which opens forges and which some upgrades grow with.</summary>
		public int Best;

		/// <summary>From the last time the lab was entered. Null if there was no game to copy.</summary>
		public static LabCopy Latest { get; private set; }

		public string For(string key) => Parts.Find(p => p.Key == key)?.Json;

		public static void Take()
		{
			Latest = null;
			if (Game.Board is not Board board || board.Marks == null || Game.Run == null || Game.Inventory == null) return;
			LabCopy copy = new() { Board = LabSetup.Of(board, Game.Inventory.OnBoard) };
			copy.Board.Name = "My board";
			copy.Board.Round = Game.Run.GlobalRound;
			copy.Board.Stage = Game.Run.GlobalRound / Balance.RoundsPerStage;
			copy.Board.Size = Game.Run.BestRound;
			copy.Board.Mine = true;
			copy.Best = Game.Run.BestRound;
			foreach (ISaveable part in Borrowed()) copy.Parts.Add(new Part { Key = part.SaveKey, Json = part.Save() });
			if (Game.Compendium != null)
			{
				foreach (EnemyDef def in EnemyLibrary.All)
				{
					double bonus = Game.Compendium.DamageBonus(def.Id);
					if (bonus > 0) copy.Bestiary.Add(new Bonus { Enemy = def.Id, Value = bonus });
				}
			}
			copy.Discovered = GemLibrary.All.Where(g => Game.Inventory.HasDiscovered(g.Id)).Select(g => g.Id).ToList();
			Latest = copy;
		}

		/// <summary>Whatever of the game now in memory makes gems stronger. The same list on the way out and on the way in.</summary>
		public static IEnumerable<ISaveable> Borrowed()
		{
			foreach (IForge forge in Game.Forges.Values.OrderBy(f => f.Id)) if (forge is ISaveable part) yield return part;
			if (Game.Places is ISaveable places) yield return places;
		}

		// With domain reload off in the Editor, statics outlive Play Mode.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		static void Fresh() => Latest = null;
	}

	/// <summary>What the borrowed game's bestiary is worth, for the damage it adds. In the lab every enemy is known.</summary>
	public class LabCompendium : ICompendium
	{
		readonly Dictionary<string, double> bonuses = new();

		public void Load(LabCopy copy)
		{
			bonuses.Clear();
			if (copy != null) foreach (LabCopy.Bonus bonus in copy.Bestiary) bonuses[bonus.Enemy] = bonus.Value;
			Changed?.Invoke();
		}

		public long Kills(string enemyId) => 0;
		public int Level(string enemyId) => 0;
		public double DamageBonus(string enemyId) => enemyId != null && bonuses.TryGetValue(enemyId, out double bonus) ? bonus : 0;
		public bool IsSeen(string enemyId) => true;
		public event Action Changed;
	}
}
