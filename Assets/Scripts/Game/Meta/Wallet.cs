using System;
using System.Linq;
using Incremental.Currency;
using TowerDefence.Manager;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The player's money. Gold isn't kept here: it's Player.Gold, the object the engine already pays into and
	/// spends from, so there is only ever one amount. Without a GameManager (a test, or before one has woken
	/// up) it uses its own stand-in, and hands that over as soon as the real one appears.
	/// </summary>
	public class Wallet : IWallet, ISaveable
	{
		Currency gold;
		readonly Currency dust = new("Dust", "D"), prisms = new("Prisms", "P");
		/// <summary>What the machines make, from Crystal on.</summary>
		readonly Currency[] made = Enumerable.Range((int)CurrencyKind.Crystal, Kinds - (int)CurrencyKind.Crystal).Select(k => new Currency(((CurrencyKind)k).ToString(), ((CurrencyKind)k).ToString().Substring(0, 1))).ToArray();
		const int Kinds = (int)CurrencyKind.Light + 1;

		/// <summary>All the gold ever earned, for achievements and quests: spending doesn't lower it.</summary>
		public ddouble GoldEarned { get; private set; }

		public event Action<CurrencyKind> Changed;
		/// <summary>Gold coming in, whatever the source.</summary>
		public event Action<ddouble> Earned;

		public Wallet()
		{
			Adopt(EngineGold ?? new Currency("Gold", "G"));
			dust.Changed += () => Changed?.Invoke(CurrencyKind.Dust);
			prisms.Changed += () => Changed?.Invoke(CurrencyKind.Prism);
			for (int i = 0; i < made.Length; i++)
			{
				CurrencyKind kind = CurrencyKind.Crystal + i;
				made[i].Changed += () => Changed?.Invoke(kind);
			}
		}

		static Currency EngineGold => GameManager.Instance != null ? GameManager.Instance.Player?.Gold : null;

		Currency Of(CurrencyKind kind)
		{
			if (kind == CurrencyKind.Dust) return dust;
			if (kind == CurrencyKind.Prism) return prisms;
			if (kind >= CurrencyKind.Crystal) return made[kind - CurrencyKind.Crystal];

			Currency engine = EngineGold;
			if (engine != null && engine != gold)
			{
				ddouble carried = gold.Amount;
				Adopt(engine);
				gold.Add(carried);
			}
			return gold;
		}

		void Adopt(Currency currency)
		{
			if (gold != null) gold.Changed -= GoldChanged;
			gold = currency;
			gold.Changed += GoldChanged;
		}

		void GoldChanged() => Changed?.Invoke(CurrencyKind.Gold);

		// Prisms are counted by hand, so they stay whole: 5 is stored as exactly 5, never 4.999999.
		static ddouble Tidy(CurrencyKind kind, ddouble amount) =>
			kind == CurrencyKind.Prism ? new ddouble(Math.Round((double)amount), 0) : amount;

		public ddouble Get(CurrencyKind kind) => Of(kind).Amount;

		public bool CanAfford(CurrencyKind kind, ddouble amount)
		{
			if (!amount.IsFinite) return false;
			ddouble have = Get(kind), cost = Tidy(kind, amount);
			return have >= cost || have == cost; // == forgives the last digits, see Currency.Subtract.
		}

		public void Add(CurrencyKind kind, ddouble amount)
		{
			if (!amount.IsFinite || amount < 0)
			{
				// One bad sum somewhere must cost the player nothing, least of all the whole purse.
				Util.Debug.LogManager.Instance.LogWarning($"Ignored {amount} {kind}");
				return;
			}
			if (amount == 0) return;
			Currency currency = Of(kind);
			currency.Set(Tidy(kind, currency.Amount + amount));
			if (kind != CurrencyKind.Gold) return;
			GoldEarned += amount;
			Earned?.Invoke(amount);
		}

		public bool TrySpend(CurrencyKind kind, ddouble amount)
		{
			if (amount < 0 || !CanAfford(kind, amount)) return false;
			return Of(kind).Subtract(Tidy(kind, amount));
		}

		#region Save

		public string SaveKey => "wallet";

		public string Save()
		{
			JsonMap map = new() { ["gold"] = Get(CurrencyKind.Gold), ["dust"] = dust.Amount, ["prisms"] = prisms.Amount, ["goldEarned"] = GoldEarned };
			foreach (Currency currency in made) if (currency.Amount > 0) map[currency.Name.ToLowerInvariant()] = currency.Amount;
			return Json.Write(map);
		}

		public void Load(string json)
		{
			JsonMap map = Json.ReadMap(json);
			GoldEarned = map.Big("goldEarned");
			dust.Set(map.Big("dust"));
			prisms.Set(map.Big("prisms"));
			foreach (Currency currency in made) currency.Set(map.Big(currency.Name.ToLowerInvariant()));
			Of(CurrencyKind.Gold).Set(map.Big("gold", json == null ? (ddouble)Balance.StartingGold : default(ddouble)));
		}

		#endregion Save
	}
}
