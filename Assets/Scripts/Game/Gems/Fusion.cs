using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Making gems out of gems. Ingredients may come from the board, storage and overflow in any mix; a
	/// Locked gem is never touched, or even offered.
	/// </summary>
	public class Fusion : IFusion, ISaveable
	{
		readonly Inventory inventory;
		public Fusion(Inventory inventory) => this.inventory = inventory;

		#region Recipes

		/// <summary>Every way to make every gem, the second ones that spend a trophy included.</summary>
		static IEnumerable<(GemDef result, string[] recipe)> Recipes()
		{
			foreach (GemDef def in GemLibrary.All)
			{
				if (def.Recipe.Length > 0) yield return (def, def.Recipe);
				if (def.AltRecipe.Length > 0) yield return (def, def.AltRecipe);
			}
		}

		public IReadOnlyList<GemDef> UsesOf(string defId) => Recipes().Where(r => r.recipe.Contains(defId)).Select(r => r.result).Distinct().ToList();

		#endregion Recipes

		#region What can be made

		public IReadOnlyList<FusionOption> Available()
		{
			Dictionary<string, List<GemInstance>> free = new();
			foreach (GemInstance gem in inventory.All)
			{
				if (gem.Locked || Game.Errands?.IsAway(gem) == true) continue;
				if (!free.TryGetValue(gem.DefId, out List<GemInstance> same)) free[gem.DefId] = same = new List<GemInstance>();
				same.Add(gem);
			}
			foreach (List<GemInstance> same in free.Values) same.Sort(CompareWorth);

			int best = Game.Run?.BestRound ?? int.MaxValue;
			List<FusionOption> options = new();
			foreach (var (result, recipe) in Recipes())
			{
				if (!Balance.CanFuseTier(result.Tier, best)) continue;
				if (recipe.Any(id => !free.TryGetValue(id, out List<GemInstance> have) || have.Count < recipe.Count(other => other == id))) continue;
				options.Add(new FusionOption { Result = result, Slots = recipe.Select(id => free[id].ToList()).ToList() });
			}
			return options;
		}

		/// <summary>Least valuable first: lower level, then fewer runes, then in storage before on the board. Within one recipe slot the type is always the same.</summary>
		static int CompareWorth(GemInstance a, GemInstance b)
		{
			int by = a.Level.CompareTo(b.Level);
			if (by == 0) by = a.Runes.Count.CompareTo(b.Runes.Count);
			if (by == 0) by = a.OnBoard.CompareTo(b.OnBoard);
			return by;
		}

		public List<GemInstance> Preview(FusionOption option, GemInstance anchor = null)
		{
			if (option == null || option.Slots.Count == 0) return null;

			// The option may be older than the last thing the player did, so what's owned and unlocked is checked again.
			List<GemInstance> chosen = new();
			int anchored = -1;
			if (anchor != null)
			{
				anchored = option.Slots.FindIndex(slot => slot.Contains(anchor));
				if (anchored < 0 || !IsFree(anchor)) return null;
				chosen.Add(anchor);
			}
			for (int i = 0; i < option.Slots.Count; i++)
			{
				if (i == anchored) continue;
				GemInstance least = null;
				foreach (GemInstance gem in option.Slots[i])
				{
					if (!chosen.Contains(gem) && IsFree(gem) && (least == null || CompareWorth(gem, least) < 0)) least = gem;
				}
				if (least == null) return null;
				chosen.Add(least);
			}
			return chosen;
		}

		bool IsFree(GemInstance gem) => !gem.Locked && Game.Errands?.IsAway(gem) != true && inventory.All.Contains(gem);

		#endregion What can be made

		#region Making it

		public int ResultLevel(FusionOption option, GemInstance anchor = null)
		{
			List<GemInstance> consumed = Preview(option, anchor);
			return consumed == null ? 0 : LevelOf(option.Result, consumed);
		}

		/// <summary>The best level that went in, less a little - but never so much less that the result has less power than any of them had.</summary>
		static int LevelOf(GemDef result, List<GemInstance> consumed)
		{
			int best = consumed.Max(g => g.Level);
			int level = best - Math.Min(Balance.FusionLossMost, best / Balance.FusionLossOneIn);
			ddouble needed = consumed.Select(g => Balance.GemStrength(g.Def, g.Level)).Aggregate(ddouble.Max);
			while (Balance.GemStrength(result, level) < needed) level++;
			return level;
		}

		public GemInstance Fuse(FusionOption option, GemInstance anchor = null)
		{
			List<GemInstance> consumed = Preview(option, anchor);
			if (consumed == null) return null;

			GemInstance made = Inventory.Make(option.Result.Id, LevelOf(option.Result, consumed));
			if (anchor is { OnBoard: true })
			{
				made.OnBoard = true;
				made.X = anchor.X;
				made.Y = anchor.Y;
			}
			List<Rune> runes = consumed.SelectMany(GemRunes.TakeOff).ToList();
			inventory.Replace(consumed, made, GrantReason.Fusion);
			GemRunes.PutOn(made, runes);

			this.made.Add(made.DefId);
			count++;
			GameEvents.RaiseGemFused(made);
			return made;
		}

		#endregion Making it

		#region Save

		[Serializable]
		class Saved
		{
			public List<string> Made = new();
			public long Count;
		}

		readonly HashSet<string> made = new();
		long count;

		/// <summary>Whether the player has ever fused this one, rather than been given it.</summary>
		public bool HasMade(string defId) => made.Contains(defId);
		/// <summary>Fusions ever.</summary>
		public long Count => count;

		public string SaveKey => "fusion";
		public string Save() => JsonUtility.ToJson(new Saved { Made = made.OrderBy(id => id).ToList(), Count = count });

		public void Load(string json)
		{
			Saved saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			made.Clear();
			made.UnionWith(saved.Made);
			count = saved.Count;
		}

		#endregion Save
	}
}
