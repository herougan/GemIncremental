using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	/// <summary>Making, describing, paying and storing a Reward: shared by quests, achievements and the daily gem.</summary>
	public static class Rewards
	{
		public static Reward Prisms(int count) => Money(CurrencyKind.Prism, count);

		/// <summary>Gold worth this many minutes of the player's own farming, so it means the same in week one and month ten.</summary>
		public static Reward GoldMinutes(double minutes) => Money(CurrencyKind.Gold, GoldPerMinute * (ddouble)minutes);

		/// <summary>Dust worth this many rounds at the furthest point reached.</summary>
		public static Reward DustRounds(double rounds) => Money(CurrencyKind.Dust, Balance.DustPerRound(BestRound) * (ddouble)rounds);

		public static Reward Money(CurrencyKind kind, ddouble amount)
		{
			if (amount < 1000) amount = new ddouble(Math.Max(1, Math.Round((double)amount)), 0); // Nobody wants 13.6 dust.
			return new Reward { Currency = kind, Amount = amount, Text = $"{amount.PrettyPrint()} {Name(kind, amount)}" };
		}

		static string Name(CurrencyKind kind, ddouble amount) => kind != CurrencyKind.Prism ? kind.ToString() : amount == 1 ? "Prism" : "Prisms";

		public static Reward RandomGem(int tier) => new() { RandomGemTier = tier, Text = $"A tier {tier} gem" };

		public static Reward Gem(string id) => new() { GemId = id, Text = GemLibrary.TryGet(id, out GemDef def) ? def.Name : "A gem" };

		/// <summary>A gem of about what the player can use now, plus or minus a tier.</summary>
		public static Reward FittingGem(int offset = 0) => RandomGem(Math.Clamp(Balance.GiftTier(BestRound) + offset, 1, Balance.MaxTier));

		public static int BestRound => Game.Run?.BestRound ?? 0;

		public static ddouble GoldPerMinute
		{
			get
			{
				ddouble guess = Balance.GoldPerMinuteGuess(BestRound);
				return Game.Offline is Offline offline ? ddouble.Max(guess, offline.Rate) : guess;
			}
		}

		/// <summary>Hands it over. The seed decides a random gem, so reloading can't reroll it.</summary>
		public static GemInstance Pay(Reward reward, GrantReason reason, string seed, double levelShare = Balance.GiftLevelShare)
		{
			if (reward.Currency != null) Game.Wallet?.Add(reward.Currency.Value, reward.Amount);
			string id = reward.GemId;
			if (string.IsNullOrEmpty(id) && reward.RandomGemTier > 0) id = GemPicker.OfTier(reward.RandomGemTier, Seed.Random(seed))?.Id;
			if (string.IsNullOrEmpty(id) || Game.Inventory == null) return null;
			return Game.Inventory.Grant(id, reason, GiftLevel(levelShare));
		}

		/// <summary>A share of the player's best level.</summary>
		public static int GiftLevel(double share)
		{
			int best = 1;
			if (Game.Inventory != null) foreach (GemInstance gem in Game.Inventory.All) best = Math.Max(best, gem.Level);
			return Math.Max(1, (int)(best * share));
		}

		#region Save

		public static JsonMap Save(Reward reward)
		{
			JsonMap map = new() { ["text"] = reward.Text };
			if (reward.Currency != null) { map["currency"] = reward.Currency.ToString(); map["amount"] = reward.Amount; }
			if (!string.IsNullOrEmpty(reward.GemId)) map["gem"] = reward.GemId;
			if (reward.RandomGemTier > 0) map["tier"] = reward.RandomGemTier;
			return map;
		}

		public static Reward Load(JsonMap map) => new()
		{
			Text = map.Text("text"),
			Currency = Enum.TryParse(map.Text("currency"), out CurrencyKind kind) ? kind : null,
			Amount = map.Big("amount"),
			GemId = map.Text("gem"),
			RandomGemTier = map.Int("tier"),
		};

		#endregion Save
	}

	/// <summary>The same words always give the same dice, on every device and in every run.</summary>
	public static class Seed
	{
		public static Random Random(string words)
		{
			// string.GetHashCode differs between runs, so not that.
			uint hash = 2166136261;
			foreach (char c in words) hash = (hash ^ c) * 16777619;
			return new Random((int)(hash & 0x7fffffff));
		}

		public static T Pick<T>(this Random random, IReadOnlyList<T> from) => from.Count == 0 ? default : from[random.Next(from.Count)];
	}

	/// <summary>Chooses gems worth getting. Trophies are never among them: those are won from their zones.</summary>
	public static class GemPicker
	{
		public static bool IsNew(GemDef def) => Game.Inventory == null || !Game.Inventory.HasDiscovered(def.Id);

		static List<GemDef> Tier(int tier) => GemLibrary.All.Where(d => d.Source != GemSource.Trophy && d.Tier == tier).ToList();
		static List<GemDef> Open(int tier) => Tier(tier).Where(GemLibrary.IsOpen).ToList();

		/// <summary>A gem of exactly this tier: even odds of a new type while there are any, else whatever helps most.</summary>
		public static GemDef OfTier(int tier, Random random)
		{
			List<GemDef> pool = Open(tier);
			for (int lower = tier - 1; pool.Count == 0 && lower > 0; lower--) pool = Open(lower);
			List<GemDef> fresh = pool.Where(IsNew).ToList();
			if (fresh.Count > 0 && random.Next(2) == 0) return random.Pick(fresh);
			return MostUseful(pool, random);
		}

		/// <summary>Every type never owned that a daily gem may bring at this point.</summary>
		public static List<GemDef> Unseen(int bestRound)
		{
			List<GemDef> unseen = new();
			for (int tier = 1; tier <= Balance.MaxTier; tier++)
			{
				List<GemDef> pool = Tier(tier);
				for (int i = 0; i < pool.Count; i++)
				{
					if (bestRound >= Math.Max(Balance.GiftRound(tier, i, pool.Count), GemLibrary.OpensAt(pool[i])) && IsNew(pool[i])) unseen.Add(pool[i]);
				}
			}
			return unseen;
		}

		/// <summary>The missing piece: a type that completes a recipe with what's already owned, best of all one never made. Any type if there's none.</summary>
		public static GemDef MostUseful(IReadOnlyList<GemDef> pool, Random random, ElementType favoured = ElementType.None)
		{
			if (pool.Count == 0) return null;
			Dictionary<string, int> owned = new();
			if (Game.Inventory != null)
			{
				foreach (GemInstance gem in Game.Inventory.All) owned[gem.DefId] = owned.TryGetValue(gem.DefId, out int n) ? n + 1 : 1;
			}
			int top = -1;
			List<GemDef> best = new();
			foreach (GemDef def in pool)
			{
				int score = favoured != ElementType.None && def.Element == favoured ? 1 : 0;
				foreach (GemDef result in GemLibrary.All)
				{
					if (result.Recipe.Length == 0 || !Completes(def.Id, result, owned)) continue;
					score = Math.Max(score, IsNew(result) ? 4 : 2);
				}
				if (score < top) continue;
				if (score > top) best.Clear();
				top = score;
				best.Add(def);
			}
			return random.Pick(best);
		}

		static bool Completes(string id, GemDef result, Dictionary<string, int> owned)
		{
			if (Array.IndexOf(result.Recipe, id) < 0) return false;
			foreach (IGrouping<string, string> need in result.Recipe.GroupBy(r => r))
			{
				int have = (owned.TryGetValue(need.Key, out int n) ? n : 0) + (need.Key == id ? 1 : 0);
				if (have < need.Count()) return false;
			}
			return true;
		}
	}
}
