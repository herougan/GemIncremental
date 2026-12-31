using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Every gem the player owns. One list, in the order they were got; where a gem is follows from it:
	/// OnBoard says the board has it, the first StorageSlots of the rest are in storage and whatever is
	/// left over waits in Overflow. Nothing is moved when room appears, and nothing can fall between two
	/// lists. Being given a gem always works.
	/// </summary>
	public class Inventory : IInventory, ISaveable
	{
		readonly List<GemInstance> all = new();
		readonly HashSet<string> discovered = new();

		public event Action Changed;

		#region What's where

		public IReadOnlyList<GemInstance> All => all;
		public IEnumerable<GemInstance> OnBoard => all.Where(g => g.OnBoard);
		public IEnumerable<GemInstance> Stored => OffBoard.Take(StorageSlots);
		public IReadOnlyList<GemInstance> Overflow => OffBoard.Skip(StorageSlots).ToList();
		IEnumerable<GemInstance> OffBoard => all.Where(g => !g.OnBoard);

		public int BoardSlots => Game.Lab != null ? Lab.Room : Balance.StartingBoardSlots + (int)Game.NodeValue(ForgeId.Architect, "slots");
		public int StorageSlots => Game.Lab != null ? Lab.Room : Balance.StartingStorageSlots + (int)Game.NodeValue(ForgeId.Architect, "storage");

		public GemInstance Find(string uid) => all.Find(g => g.Uid == uid);

		#endregion What's where

		#region In and out

		public GemInstance Grant(string defId, GrantReason reason, int level = 1)
		{
			GemInstance gem = Make(defId, level);
			Add(gem, reason);
			Changed?.Invoke();
			return gem;
		}

		internal static GemInstance Make(string defId, int level) => new GemInstance { DefId = GemLibrary.Get(defId).Id, Level = Math.Max(1, level) };

		void Add(GemInstance gem, GrantReason reason)
		{
			all.Add(gem);
			bool isNew = discovered.Add(gem.DefId);
			GameEvents.RaiseGemGained(gem, reason);
			if (isNew) GameEvents.RaiseGemDiscovered(gem.DefId);
		}

		/// <summary>Swaps some gems for one in a single step: listeners see before and after, never a gem missing in between.</summary>
		internal void Replace(List<GemInstance> gone, GemInstance made, GrantReason reason)
		{
			foreach (GemInstance gem in gone) Drop(gem);
			Add(made, reason);
			Changed?.Invoke();
		}

		/// <summary>For the test lab: gems come and go there without anyone being told they were won or lost.</summary>
		internal void Swap(IEnumerable<GemInstance> gone, IEnumerable<GemInstance> come)
		{
			foreach (GemInstance gem in gone.ToList()) all.Remove(gem);
			all.AddRange(come);
			Changed?.Invoke();
		}

		/// <summary>For the test lab: some upgrades count the kinds of gem that were found.</summary>
		internal void KnowOnly(IEnumerable<string> ids)
		{
			discovered.Clear();
			foreach (string id in ids) if (GemLibrary.TryGet(id, out _)) discovered.Add(id);
		}

		void Drop(GemInstance gem)
		{
			all.Remove(gem);
			gem.OnBoard = false;
			GemFactory.Remove(gem);
		}

		#endregion In and out

		#region Discovery

		public bool HasDiscovered(string defId) => discovered.Contains(defId);
		public int DiscoveredCount => discovered.Count;

		#endregion Discovery

		#region Scrap

		public ddouble ScrapValue(GemInstance gem) => Balance.GemScrap(gem.Def, gem.Level);

		public bool Scrap(GemInstance gem)
		{
			if (gem == null || gem.Locked || gem.OnBoard || !all.Contains(gem)) return false;
			ddouble worth = ScrapValue(gem);
			GemRunes.TakeOff(gem);
			Drop(gem);
			Game.Wallet?.Add(CurrencyKind.Dust, worth);
			GameEvents.RaiseGemScrapped(gem);
			Changed?.Invoke();
			return true;
		}

		#endregion Scrap

		#region Save

		[Serializable]
		class Saved
		{
			public List<GemInstance> Gems = new();
			public List<string> Discovered = new();
			/// <summary>Gems this version has no row for. Kept, so going back to a newer version brings them back.</summary>
			public List<GemInstance> Unknown = new();
		}

		List<GemInstance> unknown = new();

		public string SaveKey => "inventory";
		public string Save() => JsonUtility.ToJson(new Saved { Gems = all, Discovered = discovered.OrderBy(id => id).ToList(), Unknown = unknown });

		public void Load(string json)
		{
			Saved saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			foreach (GemInstance gem in all) GemFactory.Remove(gem);
			all.Clear();
			discovered.Clear();
			unknown.Clear();

			foreach (GemInstance gem in saved.Gems.Concat(saved.Unknown))
			{
				gem.Level = Math.Max(1, gem.Level);
				gem.Runes ??= new List<string>();
				if (!GemLibrary.TryGet(gem.DefId, out _))
				{
					gem.OnBoard = false;
					unknown.Add(gem);
					continue;
				}
				all.Add(gem);
				discovered.Add(gem.DefId);
			}
			foreach (string id in saved.Discovered) if (GemLibrary.TryGet(id, out _)) discovered.Add(id);
			// Like the first gold in the wallet: part of a new game, and "Erase everything" makes one without a boot.
			if (string.IsNullOrEmpty(json) && GemLibrary.TryGet(Balance.StarterGem, out _)) Add(Make(Balance.StarterGem, 1), GrantReason.Starter);
			Changed?.Invoke();
		}

		#endregion Save
	}

	/// <summary>What happens to the runes of a gem that's about to go.</summary>
	static class GemRunes
	{
		static List<Rune> Of(GemInstance gem) =>
			Game.Runeforge?.Runes.Where(rune => gem.Runes.Contains(rune.Uid)).ToList() ?? new List<Rune>();

		/// <summary>Back into the player's hands.</summary>
		public static List<Rune> TakeOff(GemInstance gem)
		{
			List<Rune> runes = Of(gem);
			foreach (Rune rune in runes) Game.Runeforge.Unsocket(gem, rune);
			gem.Runes.Clear();
			return runes;
		}

		/// <summary>As many as fit, best first.</summary>
		public static void PutOn(GemInstance gem, IEnumerable<Rune> runes)
		{
			if (Game.Runeforge == null) return;
			int free = Game.Runeforge.SocketsOf(gem);
			foreach (Rune rune in runes.OrderByDescending(r => r.Rarity).ThenByDescending(r => r.Power).Take(Math.Max(0, free))) Game.Runeforge.Socket(gem, rune);
		}
	}
}
