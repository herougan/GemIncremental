using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The pick after a stage clear: choose one of a few gems. Picks wait in a queue, so an evening's farming
	/// or a night away loses nothing, and what a pick offers is settled and saved when it comes up, so
	/// closing the game isn't a free reroll.
	///
	/// A first clear always earns one, as do a few rounds along the first two stages (Balance.EarlyPicks), from the better end of what the player can use. A repeat clear earns
	/// one only near the furthest stage and only every so many real hours, a few steps down. Without those
	/// two limits the best way to play would be to sit on the easiest stage for its gems.
	/// </summary>
	public class Mulligan : IMulligan, ISaveable
	{
		[Serializable]
		class Saved
		{
			/// <summary>One entry per waiting pick: true for a first clear.</summary>
			public List<bool> Waiting = new();
			/// <summary>Gem ids offered by the first of them.</summary>
			public List<string> Offered = new();
			public int RerollsUsed;
			/// <summary>Stages whose first clear has paid out. They're only ever reached in order, so a count is enough.</summary>
			public int StagesPaid;
			/// <summary>The furthest of Balance.EarlyPicks that has paid out.</summary>
			public int EarlyPaid;
			/// <summary>Repeat picks saved up count from here, in UTC ticks.</summary>
			public long RepeatsSince;
			public int Seed;
		}

		Saved saved = Fresh();
		readonly List<GemDef> choices = new();

		static Saved Fresh() => new Saved
		{
			Seed = Guid.NewGuid().GetHashCode(),
			RepeatsSince = (Clock.UtcNow - Wait).Ticks, // The first repeat clear of a new game pays at once.
		};

		static TimeSpan Wait => TimeSpan.FromHours(Balance.RepeatPickHours);

		public event Action Changed;
		public IReadOnlyList<GemDef> Choices => choices;
		public int PendingPicks => saved.Waiting.Count;
		public int RerollsLeft => PendingPicks == 0 ? 0 : Math.Max(0, Balance.MulliganRerolls + (int)Game.NodeValue(ForgeId.Architect, "mulligan_rerolls") - saved.RerollsUsed);
		/// <summary>Whether the pick on offer is a first clear's, for the UI to make more of.</summary>
		public bool IsFirstClear => PendingPicks > 0 && saved.Waiting[0];

		public void Attach() => Listen(true);
		public void Detach() => Listen(false);

		void Listen(bool on)
		{
			GameEvents.StageCleared -= OnStageCleared;
			GameEvents.RoundCleared -= OnRoundCleared;
			if (!on) return;
			GameEvents.StageCleared += OnStageCleared;
			GameEvents.RoundCleared += OnRoundCleared;
		}

		void OnRoundCleared(int g)
		{
			int round = g + 1;
			// Whoever has the stage's own pick already was there before these picks were.
			if (round <= saved.EarlyPaid || saved.StagesPaid > g / Balance.RoundsPerStage || Array.IndexOf(Balance.EarlyPicks, round) < 0) return;
			saved.EarlyPaid = round;
			Queue(true);
		}

		void OnStageCleared(int globalStage)
		{
			bool first = globalStage >= saved.StagesPaid;
			if (first) saved.StagesPaid = globalStage + 1;
			else if (globalStage < saved.StagesPaid - Balance.RepeatPickStages || !SpendRepeat()) return;

			Queue(first);
		}

		void Queue(bool first)
		{
			saved.Waiting.Add(first);
			if (PendingPicks == 1) Deal();
			Changed?.Invoke();
		}

		bool SpendRepeat()
		{
			DateTime now = Clock.UtcNow;
			DateTime since = new DateTime(Math.Max(0, saved.RepeatsSince), DateTimeKind.Utc);
			if (since > now) since = now; // The clock was wrong when this was saved. Start counting from today.
			DateTime oldest = now - TimeSpan.FromHours(Balance.RepeatPickHours * Balance.RepeatPickBank);
			if (since < oldest) since = oldest;

			bool ready = now - since >= Wait;
			saved.RepeatsSince = (ready ? since + Wait : since).Ticks;
			return ready;
		}

		public bool Reroll()
		{
			if (RerollsLeft <= 0) return false;
			saved.RerollsUsed++;
			Deal();
			Changed?.Invoke();
			return true;
		}

		public GemInstance Pick(int index)
		{
			if (index < 0 || index >= choices.Count || Game.Inventory == null) return null;
			GemInstance gem = Game.Inventory.Grant(choices[index].Id, GrantReason.Mulligan);
			saved.Waiting.RemoveAt(0);
			saved.RerollsUsed = 0;
			Deal();
			Changed?.Invoke();
			return gem;
		}

		#region What turns up

		void Deal()
		{
			choices.Clear();
			if (PendingPicks > 0) Fill(choices, saved.Waiting[0], new System.Random(saved.Seed++));
			saved.Offered = choices.Select(c => c.Id).ToList();
		}

		static void Fill(List<GemDef> into, bool firstClear, System.Random random)
		{
			int count = Balance.MulliganChoices + (int)Game.NodeValue(ForgeId.Architect, "mulligan_choices");
			// Trophies are each zone's own prize, and never turn up here.
			List<GemDef> pool = GemLibrary.All.Where(def => def.Source != GemSource.Trophy && GemLibrary.IsOpen(def)).ToList();
			Dictionary<string, int> owned = Owned();
			HashSet<string> wanted = Missing(owned);
			int best = owned.Keys.Select(id => GemLibrary.TryGet(id, out GemDef def) ? def.Tier : 1).DefaultIfEmpty(1).Max();
			// Never past what other gifts may bring by now: with only the best gem owned to go by, one lucky fusion
			// lifts every pick after it, those feed the next fusion, and the last tier is in reach within two weeks.
			if (Game.Run != null) best = Math.Min(best, Balance.GiftTier(Game.Run.BestRound));
			int top = best - (firstClear ? 0 : Balance.RepeatPickStepsDown);

			while (into.Count < count && pool.Count > 0)
			{
				int tier = RollTier(top, random);
				List<GemDef> tierPool = pool.Where(def => def.Tier == tier).ToList();
				// Every gem of that tier is on offer already: take the nearest tier that has any left.
				if (tierPool.Count == 0) tierPool = pool.GroupBy(def => def.Tier).OrderBy(g => Math.Abs(g.Key - tier)).ThenBy(g => g.Key).First().ToList();

				GemDef pick = Weighted(tierPool, def => wanted.Contains(def.Id) ? Balance.PickFitsRecipe : 1, random);
				into.Add(pick);
				pool.Remove(pick);
			}
		}

		static int RollTier(int top, System.Random random)
		{
			double roll = random.NextDouble() * Balance.PickTierWeights.Sum();
			int down = 0;
			while (down < Balance.PickTierWeights.Length - 1 && (roll -= Balance.PickTierWeights[down]) > 0) down++;
			return Math.Clamp(top - down, 1, Balance.MaxTier);
		}

		internal static T Weighted<T>(List<T> from, Func<T, double> weight, System.Random random)
		{
			double roll = random.NextDouble() * from.Sum(weight);
			foreach (T item in from)
			{
				roll -= weight(item);
				if (roll <= 0) return item;
			}
			return from[from.Count - 1];
		}

		internal static Dictionary<string, int> Owned()
		{
			Dictionary<string, int> owned = new();
			if (Game.Inventory == null) return owned;
			foreach (GemInstance gem in Game.Inventory.All.Concat(Game.Inventory.Overflow).Distinct())
			{
				owned[gem.DefId] = owned.GetValueOrDefault(gem.DefId) + 1;
			}
			return owned;
		}

		/// <summary>Gems that are the one thing standing between the player and a recipe.</summary>
		internal static HashSet<string> Missing(Dictionary<string, int> owned)
		{
			HashSet<string> wanted = new();
			foreach (GemDef recipe in GemLibrary.All)
			{
				string missing = null;
				int shortBy = 0;
				foreach (IGrouping<string, string> need in recipe.Recipe.GroupBy(id => id))
				{
					int lacking = need.Count() - owned.GetValueOrDefault(need.Key);
					if (lacking <= 0) continue;
					shortBy += lacking;
					missing = need.Key;
				}
				if (shortBy == 1) wanted.Add(missing);
			}
			return wanted;
		}

		#endregion What turns up

		public string SaveKey => "mulligan";
		public string Save() => JsonUtility.ToJson(saved);

		public void Load(string json)
		{
			saved = string.IsNullOrEmpty(json) ? Fresh() : JsonUtility.FromJson<Saved>(json) ?? Fresh();
			saved.Waiting ??= new List<bool>();
			saved.Offered ??= new List<string>();

			choices.Clear();
			foreach (string id in saved.Offered)
			{
				if (GemLibrary.TryGet(id, out GemDef def)) choices.Add(def);
			}
			if (PendingPicks > 0 && choices.Count == 0) Deal();
			Changed?.Invoke();
		}
	}
}
