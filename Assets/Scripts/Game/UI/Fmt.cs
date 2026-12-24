using System;
using System.Globalization;
using Util.Maths;

namespace GemTD.UI
{
	/// <summary>Numbers and times as the player reads them. Always rounds down, so nobody is shown a thousand they don't have.</summary>
	public static class Fmt
	{
		static readonly string[] Short = { "", "K", "M", "B", "T" };
		static readonly CultureInfo C = CultureInfo.InvariantCulture;

		public static string Num(ddouble value)
		{
			if (value.Mantissa == 0) return "0";
			string sign = value.Mantissa < 0 ? "-" : "";
			double log = Math.Log10(Math.Abs(value.Mantissa)) + value.Exponent + 1e-9; // 1000 must not come out as 999
			if (log < 4) return sign + Math.Floor(Math.Pow(10, log)).ToString("#,##0", C);
			if (UiPrefs.Scientific) return sign + Down(Math.Pow(10, log - Math.Floor(log)), 2) + "e" + Math.Floor(log).ToString("0", C);
			double group = Math.Floor(log / 3);
			double lead = Math.Pow(10, log - group * 3);
			return sign + Down(lead, lead < 10 ? 2 : lead < 100 ? 1 : 0) + Suffix((int)group);
		}

		/// <summary>K, M, B, T, then aa, ab ... zz, aaa: enough letters for any round anyone will reach.</summary>
		static string Suffix(int group)
		{
			if (group < Short.Length) return Short[group];
			int n = group - Short.Length;
			string letters = "";
			int length = 2;
			for (int size = 26 * 26; n >= size; size *= 26) { n -= size; length++; }
			for (int i = 0; i < length; i++) { letters = (char)('a' + n % 26) + letters; n /= 26; }
			return letters;
		}

		static string Down(double value, int decimals)
		{
			double step = Math.Pow(10, decimals);
			return (Math.Floor(value * step + 1e-6) / step).ToString(decimals == 0 ? "0" : decimals == 1 ? "0.0" : "0.00", C);
		}

		/// <summary>Small measured values: 1.32, 3.4, 12.</summary>
		public static string Fine(double value) => value.ToString(value < 10 ? "0.##" : value < 100 ? "0.#" : "#,##0", C);

		public static string Percent(double fraction) => Fine(fraction * 100) + "%";

		/// <summary>The two units that matter: 3 days, 9 h 12 min, 4 min, 38 s.</summary>
		public static string Time(TimeSpan time)
		{
			if (time < TimeSpan.Zero) time = TimeSpan.Zero;
			if (time.TotalDays >= 2) return $"{(int)time.TotalDays} days";
			if (time.TotalHours >= 1) return time.Minutes == 0 ? $"{(int)time.TotalHours} h" : $"{(int)time.TotalHours} h {time.Minutes} min";
			return time.TotalMinutes >= 1 ? $"{(int)time.TotalMinutes} min" : $"{(int)time.TotalSeconds} s";
		}

		public static string Count(int n, string one, string many) => $"{n.ToString("#,##0", C)} {(n == 1 ? one : many)}";
	}
}
