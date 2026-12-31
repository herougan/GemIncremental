using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The gems offered after a fight: one of a few, from the tiers that belong to the act, leaning towards
	/// what completes a recipe. Unlike the main game's (Mulligan), a pick has to be settled before moving on,
	/// and can be turned down for a little dust, because every slot in a run is worth something.
	/// </summary>
	public class ExpeditionPicks : IMulligan, ISaveable
	{
		const int SkipBase = 4;
		/// <summary>What turning a pick down pays.</summary>
		public int SkipDust => SkipBase + (int)expedition.Perks.Sum(Knob.SkipDust);

		[Serializable]
		class Saved
		{
			public int Pending, RerollsUsed;
			public List<string> Offered = new();
		}

		readonly Expedition expedition;
		Saved saved = new();
		List<GemDef> choices = new();

		public ExpeditionPicks(Expedition expedition) => this.expedition = expedition;

		public event Action Changed;
		public IReadOnlyList<GemDef> Choices => choices;
		public int PendingPicks => saved.Pending;
		public int RerollsLeft => saved.Pending == 0 ? 0 : Math.Max(0, Balance.ExpeditionRerolls + (int)expedition.Perks.Sum(Knob.Rerolls) - (expedition.Heat >= Balance.HeatRerolls ? 1 : 0) - saved.RerollsUsed);

		internal void Add(int picks)
		{
			bool first = saved.Pending == 0;
			saved.Pending += picks;
			if (first) Offer();
			Changed?.Invoke();
		}

		internal void Clear()
		{
			saved = new Saved();
			choices.Clear();
			Changed?.Invoke();
		}

		public bool Reroll()
		{
			if (RerollsLeft <= 0) return false;
			saved.RerollsUsed++;
			Offer();
			Changed?.Invoke();
			return true;
		}

		public GemInstance Pick(int index)
		{
			if (index < 0 || index >= choices.Count) return null;
			GemInstance gem = expedition.Find(choices[index]);
			Next();
			return gem;
		}

		public bool Skip()
		{
			if (saved.Pending == 0) return false;
			Game.Wallet.Add(CurrencyKind.Dust, SkipDust);
			Next();
			return true;
		}

		void Next()
		{
			saved.Pending--;
			saved.RerollsUsed = 0;
			Offer();
			Changed?.Invoke();
		}

		void Offer()
		{
			choices = saved.Pending == 0 ? new() : Deal(Math.Max(2, Balance.ExpeditionChoices + (int)expedition.Perks.Sum(Knob.Choices)), expedition.Act, expedition.Dice());
			saved.Offered = choices.Select(c => c.Id).ToList();
		}

		internal static List<GemDef> Deal(int count, int act, System.Random random)
		{
			double[] odds = Balance.ExpeditionTiers[Math.Clamp(act, 0, Balance.ExpeditionTiers.Length - 1)];
			List<GemDef> pool = GemLibrary.All.Where(g => g.Source != GemSource.Trophy && g.Tier <= odds.Length).ToList();
			HashSet<string> wanted = Mulligan.Missing(Mulligan.Owned());
			List<GemDef> dealt = new();
			while (dealt.Count < count && pool.Count > 0)
			{
				int tier = Mulligan.Weighted(Enumerable.Range(1, odds.Length).ToList(), t => odds[t - 1], random);
				List<GemDef> fit = pool.Where(g => g.Tier == tier).ToList();
				// Tier 1 has only a handful, and a wide offer can use them up.
				if (fit.Count == 0) fit = pool.Where(g => g.Tier == pool.Min(p => p.Tier)).ToList();
				GemDef gem = Mulligan.Weighted(fit, g => wanted.Contains(g.Id) ? Balance.PickFitsRecipe : 1, random);
				dealt.Add(gem);
				pool.Remove(gem);
			}
			return dealt;
		}

		public string SaveKey => "expedition_picks";
		public string Save() => JsonUtility.ToJson(saved);
		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? new Saved() : JsonUtility.FromJson<Saved>(json) ?? new Saved();
			choices = saved.Offered.Where(id => GemLibrary.TryGet(id, out _)).Select(GemLibrary.Get).ToList();
			// Every gem on offer has left the game since. Whatever was waiting goes with them.
			if (choices.Count == 0) saved.Pending = 0;
			Changed?.Invoke();
		}
	}
}
