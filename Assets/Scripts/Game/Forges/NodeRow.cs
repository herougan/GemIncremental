using System;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// One line of a forge's table: what it costs, what it's worth at each level, and what it touches.
	/// Player.Forge turns rows into nodes, StatMods and damage multipliers, so most nodes need no code of
	/// their own and tuning is an edit to the table.
	///
	/// Stat bonuses that depend only on the gem (Stat, scaled by Per) become StatMods, so they show in
	/// every stat readout. Bonuses that depend on who is hit (When) go through the damage-modifier tree.
	/// A row uses one or the other, never both: that's what keeps a bonus from counting twice.
	/// </summary>
	public class NodeRow
	{
		public string Id, Name, Description, Icon;
		public CurrencyKind Currency = CurrencyKind.Gold;
		/// <summary>0 means no cap.</summary>
		public int MaxLevel;
		public int UnlockRound;
		public Price Price;
		public Curve Curve;
		/// <summary>Effect line, {0} being the value as Unit shows it.</summary>
		public string Text = "+{0}";
		public Unit Unit = Unit.Percent;

		/// <summary>The gem stat this raises. Crit stats are added; everything else multiplies.</summary>
		public StatType? Stat;
		/// <summary>How many times over this gem gets the bonus (0 for not at all). Null is once.</summary>
		public Func<GemInstance, double> Per;
		/// <summary>For damage bonuses: how much of it applies to this hit, 0 to 1.</summary>
		public Func<GemInstance, Damage, double> When;

		/// <summary>Research only: how long the first level takes, and how much longer each one after.</summary>
		public double Minutes, TimeGrowth = 1.5;

		public string Show(double value) => string.Format(Text, Units.Show(Unit, value));
	}

	/// <summary>What a node's price does as it climbs. Small prices are whole numbers, so Dust and Prisms can be counted by hand.</summary>
	public class Price
	{
		/// <summary>Below this a price is rounded, and sums add up level by level; above it the series is summed in one go.</summary>
		const double WholeBelow = 1e6;

		ddouble first;
		readonly double growth;
		readonly double[] list;
		readonly Func<int, ddouble> opening;

		Price(ddouble first, double growth, double[] list = null, Func<int, ddouble> opening = null)
		{
			this.first = first; this.growth = growth; this.list = list; this.opening = opening;
		}

		/// <summary>Settles a price that depends on when its node opens. Player.Forge calls it with the row's UnlockRound.</summary>
		public void OpensAt(int round)
		{
			if (opening != null) first = opening(round);
		}

		/// <summary>Each level costs growth times the last.</summary>
		public static Price Grow(ddouble first, double growth) => new Price(first, growth);
		/// <summary>Priced one by one. Past the end the last step repeats.</summary>
		public static Price List(params double[] prices) => new Price(0, 1, prices);
		/// <summary>For a Gold node that opens later: starts at so many rounds' worth of income at the round it opens.</summary>
		public static Price Rounds(double count, double growth) =>
			new Price(1, growth, opening: round => Balance.GoldScale(round) * (ddouble)(Balance.BaseGold * Balance.KillsPerRound * count));
		/// <summary>For a Dust node that opens later: starts at so many elites' worth of Dust at the round it opens.</summary>
		public static Price Elites(double count, double growth) => new Price(1, growth, opening: round => Balance.DustScale(round) * count);

		/// <summary>The price of going from this level to the next.</summary>
		public ddouble At(int level)
		{
			if (list != null)
			{
				int last = list.Length - 1;
				return level <= last ? list[level] : list[last] + (level - last) * (list[last] - list[Math.Max(0, last - 1)]);
			}
			ddouble price = first * new ddouble(1, level * Math.Log10(growth));
			return Big.Log(price) < Math.Log10(WholeBelow) ? Math.Round((double)price) : price;
		}

		public ddouble Sum(int level, int count)
		{
			ddouble total = 0;
			for (int i = 0; i < count; i++)
			{
				ddouble next = At(level + i);
				if (IsSeries(next)) return total + Series(next, count - i);
				total += next;
			}
			return total;
		}

		/// <summary>How many levels this much money buys, up to max. Works at any scale and never walks a long series.</summary>
		public int Affordable(int level, ddouble money, int max)
		{
			for (int n = 0; n < max; n++)
			{
				ddouble next = At(level + n);
				if (IsSeries(next))
				{
					// money = next * (growth^k - 1) / (growth - 1), solved for k.
					double ratio = Big.Log(money) + Math.Log10(growth - 1) - Big.Log(next);
					double k = (ratio > 15 ? ratio : Math.Log10(1 + Math.Pow(10, ratio))) / Math.Log10(growth);
					int count = (int)Math.Min(max - n, Math.Floor(k + 1e-9));
					while (count > 0 && !Big.AtLeast(money, Series(next, count))) count--;
					return n + count;
				}
				if (!Big.AtLeast(money, next)) return n;
				money -= next;
			}
			return max;
		}

		bool IsSeries(ddouble price) => list == null && growth > 1 && Big.Log(price) >= Math.Log10(WholeBelow);
		ddouble Series(ddouble from, int count) => from * (new ddouble(1, count * Math.Log10(growth)) - 1) * (ddouble)(1 / (growth - 1));
	}

	/// <summary>What a node is worth at each level.</summary>
	public class Curve
	{
		readonly Func<int, double> at;
		/// <summary>Levels between milestones, 0 for none, and what each one does.</summary>
		public readonly int Every;
		public readonly string Milestone;

		Curve(Func<int, double> at, int every, string milestone)
		{
			this.at = at; Every = every; Milestone = milestone;
		}

		public double At(int level) => level <= 0 ? 0 : at(level);

		/// <summary>The same amount each level, and a lump more at every milestone.</summary>
		public static Curve Linear(double step, int every = 0, double lump = 0) =>
			new Curve(level => step * level + (every > 0 ? lump * (level / every) : 0), every, every > 0 ? $"A bigger step every {every} levels" : null);

		/// <summary>Steady steps, with everything so far multiplied by jump at every milestone. The steps carry the early game; the jumps keep pace with exponential income.</summary>
		public static Curve Growing(double step, int every, double jump) =>
			new Curve(level => (1 + step * level) * Math.Pow(jump, level / every) - 1, every, $"x{jump:0.##} every {every} levels");
	}

	/// <summary>How a value reads.</summary>
	public enum Unit { Percent, Count, Hours }

	public static class Units
	{
		public static string Show(Unit unit, double value)
		{
			switch (unit)
			{
				case Unit.Count: return value.ToString("0.##");
				case Unit.Hours: return $"{value:0.#} h";
				default:
					double percent = value * 100;
					return percent < 1000000 ? $"{percent.ToString(percent < 10 ? "0.##" : percent < 100 ? "0.#" : "#,##0")}%" : $"{((ddouble)percent).PrettyPrint()}%";
			}
		}
	}

	/// <summary>Comparing ddoubles by their logs. Their own operators go through double, which reads everything past 1e308 as equal.</summary>
	public static class Big
	{
		public static double Log(ddouble value) => value.Mantissa <= 0 ? double.NegativeInfinity : Math.Log10(value.Mantissa) + value.Exponent;
		/// <summary>a is at least b, forgiving the last few digits that arithmetic loses.</summary>
		public static bool AtLeast(ddouble a, ddouble b) => Log(a) >= Log(b) - 1e-12;
	}
}
