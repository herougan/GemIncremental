using System;
using Util.Maths;

namespace Incremental.Currency
{
	/// <summary>
	/// Currency is a fungible resource used for transactions. Amount is ddouble, not double - see
	/// CLAUDE.md/MathsLib.cs: gold is intended to scale enormously (copper -> silver -> gold at 1e6 each,
	/// eventually toward 1e10,000), exactly the range ddouble exists for. Barely used anywhere yet
	/// (Item.Cost is the only other reference) before this, so converting from the original double was
	/// low-risk - this is what actually wires a Currency into real gameplay for the first time (Player.
	/// Gold, awarded on Monster death - see GameManager.HandleEntityEvent).
	/// </summary>
	public class Currency
	{
		public string Name { get; private set; }
		public string Symbol { get; private set; }
		public ddouble Amount { get; private set; }

		/// <summary>Whatever changed it: the wallet, the old Upgrade Menu, a load. GemTD.Wallet passes it on, so the UI hears about gold however it moved.</summary>
		public event Action Changed;

		public Currency(string name, string symbol, ddouble amount = default(ddouble))
		{
			if (string.IsNullOrEmpty(name))
			{
				throw new ArgumentException("Currency name cannot be null or empty", nameof(name));
			}
			if (string.IsNullOrEmpty(symbol))
			{
				throw new ArgumentException("Currency symbol cannot be null or empty", nameof(symbol));
			}
			if (amount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative");
			}
			Name = name;
			Symbol = symbol;
			Amount = amount;
		}

		public void Add(ddouble amount)
		{
			if (amount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(amount), "Amount to add cannot be negative");
			}
			Set(Amount + amount);
		}

		public bool Subtract(ddouble amount)
		{
			if (amount < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(amount), "Amount to subtract cannot be negative");
			}
			// == forgives the last digits, < doesn't: 50 has to buy something that costs 50, however each came about.
			bool all = Amount == amount;
			if (Amount < amount && !all) return false; // Not enough currency
			Set(all ? 0 : Amount - amount);
			return true;
		}

		/// <summary>Replaces the amount outright: loading a save, not playing.</summary>
		public void Set(ddouble amount)
		{
			// One NaN would poison every later sum and then the save file, so it stops here.
			if (!amount.IsFinite || amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), $"{Name} cannot be {amount.Mantissa}e{amount.Exponent}");
			Amount = amount;
			Changed?.Invoke();
		}

		/// <summary>Human-facing display - see ddouble.PrettyPrint (plain+commas below a million, K/M/B/T/... above).</summary>
		public string PrettyPrint() => Amount.PrettyPrint();

		public override string ToString()
		{
			return $"{Amount} {Symbol} ({Name})";
		}
	}
}
