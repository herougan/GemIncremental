
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;

namespace Util.Maths
{
	public static class MathsLib
	{

		#region Random
		/// <summary>
		/// Returns a index pick based on a (positive) probabiltiy distribution.
		/// </summary>
		/// <param name="prob"></param>
		/// <returns></returns>
		public static int WeightedRandomPick(List<int> prob)
		{
			int t = 0;
			for (int i = 0; i < prob.Count; ++i)
			{
				t += prob[i];
			}

			int r = UnityEngine.Random.Range(0, t);
			t = 0;
			for (int i = 0; i < prob.Count; ++i)
			{
				t += prob[i];
				if (r < t) return t;
			}
			return -1;
		}

		public static List<int> RandomPickFromN(int n, int m)
		{
			List<int> vec = new List<int>(n);
			for (int i = 0; i < n; ++i)
			{
				vec.Add(i);
			}

			while (vec.Count > m)
			{
				vec.RemoveAt(UnityEngine.Random.Range(0, vec.Count));
			}

			return vec;
		}

		public static List<int> RandomWeightedPickFromN(int n, List<int> v)
		{
			List<int> vec = new List<int>(n);
			List<int> weights = new List<int>(v);
			int r = 0;

			for (int i = 0; i < weights.Count; ++i)
			{
				r = WeightedRandomPick(weights);
				vec.Add(weights[r]);
				weights.RemoveAt(r);
			}

			return vec;
		}

		public static bool RandomLessThan(double bar)
		{
			return UnityEngine.Random.Range(0.0f, 1.0f) < bar;
		}

		#endregion Random

		#region Game Space

		public static void PointTo(GameObject source, GameObject target, float speed = 0.01f)
		{
			PointTo(source, target.transform.position, speed);
		}
		public static void PointTo(GameObject source, Vector3 target, float speed = 0.01f)
		{
			float angle = Mathf.Atan2(target.y - source.transform.position.y, target.x - source.transform.position.x) * Mathf.Rad2Deg;
			Quaternion targetRotation = Quaternion.Euler(new Vector3(0, 0, angle - 90));
			source.transform.rotation = Quaternion.Slerp(source.transform.rotation, targetRotation, speed);
		}
		public static float AngleBetween(Vector2 v, Vector2 w)
		{
			return Vector2.Angle(v, w);
		}

		#endregion Game Space

		#region Operations

		/// <summary>
		/// e^x, computed directly in ddouble's mantissa/exponent form rather than through
		/// System.Math.Exp(x) - that overflows to double.PositiveInfinity once x passes ~709, which
		/// defeats the entire point of ddouble (representing numbers far beyond what a double can hold).
		/// Anything stat-related uses ddouble specifically to avoid that ceiling, so exponential scaling
		/// (e.g. EntityManager's spawn-time wave-progression multiplier) needs an Exp that doesn't
		/// reintroduce it.
		///
		/// Works by converting to base 10 instead of e (e^x = 10^(x/ln 10)), then splitting that into an
		/// integer exponent and a fractional mantissa in [1, 10) - the same normalized shape ddouble's
		/// own double-&gt;ddouble implicit conversion already produces. The intermediate double math
		/// (math.pow(10, frac)) never exceeds single digits regardless of how large x is, so it can't
		/// overflow - only the final ddouble's Exponent field grows, and that's a double itself, with a
		/// vastly larger usable range than the number it would have represented directly.
		/// </summary>
		public static ddouble Exp(double x)
		{
			double y = x / math.log(10.0); // e^x = 10^y
			double exponent = math.floor(y);
			double mantissa = math.pow(10.0, y - exponent); // in [1, 10)
			return new ddouble(mantissa, exponent);
		}

		/// <summary>
		/// log10(d), computed directly from d's mantissa/exponent - log10(mantissa * 10^exp) =
		/// log10(mantissa) + exp - rather than converting the whole ddouble to a double first (which
		/// overflows for a large-exponent ddouble, since ddouble's own implicit conversion to double
		/// computes Mantissa * 10^Exponent directly and that pow can itself overflow). The result is
		/// always a normal-sized number - taking a log shrinks scale, it doesn't need ddouble's range -
		/// but returns ddouble anyway for API consistency with everything else here.
		/// </summary>
		public static ddouble Log10(ddouble d) => math.log10(d.Mantissa) + d.Exponent;

		/// <summary>Natural log - ln(x) = log10(x) * ln(10). Same safety reasoning as Log10.</summary>
		public static ddouble Ln(ddouble d) => Log10(d) * math.log(10.0);

		/// <summary>Log to an arbitrary base - log_b(x) = log10(x) / log10(b). Same safety reasoning as Log10.</summary>
		public static ddouble Log(ddouble d, double newBase) => Log10(d) / math.log10(newBase);

		/// <summary>
		/// sin/cos/tan of a ddouble angle - thin wrappers through the existing ddouble&lt;-&gt;double
		/// conversion, not reimplemented in mantissa/exponent form like Exp/Log10 are. Deliberate: trig
		/// functions are periodic and only meaningful for normal-sized arguments in the first place -
		/// nothing should ever be calling Sin on a googol-scale ddouble angle, that's a bug at the call
		/// site, not a case worth engineering around. Not safe for arbitrarily large input the way Exp/
		/// Log10/Ln/Log are; that's a non-goal here, not an oversight.
		/// </summary>
		public static ddouble Sin(ddouble angle) => math.sin((double)angle);
		public static ddouble Cos(ddouble angle) => math.cos((double)angle);
		public static ddouble Tan(ddouble angle) => math.tan((double)angle);

		public static double Operate(double a, double b, MathOperation op)
		{
			switch (op)
			{
				case MathOperation.Multiply:
					return a * b;
				case MathOperation.Add:
					return a + b;
				case MathOperation.Exponent:
					return math.pow(a, b);
				case MathOperation.Logarithm:
					return math.log(a) / math.log(b);
				case MathOperation.Max:
					return math.max(a, b);
				case MathOperation.Min:
					return math.min(a, b);
				case MathOperation.Equal:
					return a == b ? 1 : 0;
				case MathOperation.NotEqual:
					return a != b ? 1 : 0;
				case MathOperation.Greater:
					return a > b ? 1 : 0;
				case MathOperation.Lesser:
					return a < b ? 1 : 0;
				case MathOperation.Nothing:
					return a; // b does nothing happens to a.
				case MathOperation.Percent:
					return a * (1 + b);
				default:
					throw new System.Exception("Invalid operation");
			}
		}

		/// <summary>The same for numbers past what a double holds. Anything but plain arithmetic is about ordinary numbers anyway.</summary>
		public static ddouble Operate(ddouble a, ddouble b, MathOperation op)
		{
			switch (op)
			{
				case MathOperation.Multiply: return a * b;
				case MathOperation.Add: return a + b;
				case MathOperation.Exponent: return a ^ b;
				case MathOperation.Max: return ddouble.Max(a, b);
				case MathOperation.Min: return ddouble.Min(a, b);
				case MathOperation.Nothing: return a;
				case MathOperation.Percent: return a * (1 + b);
				default: return Operate((double)a, (double)b, op);
			}
		}

		public static double Mean(List<double> values, MathJoin join)
		{
			double sum = 0;

			switch (join)
			{
				case MathJoin.Arithmetic:
					values.ForEach(x => sum += x);
					return sum / values.Count;
				case MathJoin.Product:
					sum = 1;
					values.ForEach(x => sum *= x);
					return sum;
				case MathJoin.Geometric:
					sum = 1;
					values.ForEach(x => sum *= x);
					return Mathf.Pow((float)sum, 1.0f / (float)values.Count);
				case MathJoin.Harmonic:
					sum = 0;
					values.ForEach(x => sum += 1.0f / x);
					return values.Count / sum;
				case MathJoin.Power:
					sum = 0;
					foreach (var (x, i) in values.Select((x, i) => (x, i)))
					{
						sum += Mathf.Pow((float)x, i);
					}
					return sum / values.Count;
				case MathJoin.Alternating:
					sum = 0;
					foreach (var (x, i) in values.Select((x, i) => (x, i)))
					{
						sum += (i % 2 == 0 ? x : -x);
					}

					return sum;
				case MathJoin.AlternatingPower:
					sum = 0;
					foreach (var (x, i) in values.Select((x, i) => (x, i)))
					{
						sum += (i % 2 == 0 ? x : -x) * Mathf.Pow((float)x, i);
					}
					return sum;
				default:
					throw new System.Exception("Invalid operation");
			}
		}

		public static bool Compare(double a, double b, MathOperation comparative)
		{
			switch (comparative)
			{
				case MathOperation.Equal:
					return a == b;
				case MathOperation.Greater:
					return a > b;
				case MathOperation.Lesser:
					return a < b;
				case MathOperation.Geq:
					return a >= b;
				case MathOperation.Leq:
					return a <= b;
				case MathOperation.NotEqual:
					return a != b;
				case MathOperation.AbsGreater:
					return math.abs(a) > math.abs(b); // Maths.Abs(b) >= b
				case MathOperation.AbsLesser:
					return math.abs(a) < math.abs(b);
				case MathOperation.Ageq:
					return math.abs(a) >= math.abs(b);
				case MathOperation.Aleq:
					return math.abs(a) <= math.abs(b);
				default:
					throw new System.Exception("Invalid operation");
			}
		}

		public static bool Compare(ddouble a, ddouble b, MathOperation comparative)
		{
			switch (comparative)
			{
				case MathOperation.Equal:
					return a == b;
				case MathOperation.Greater:
					return a > b;
				case MathOperation.Lesser:
					return a < b;
				case MathOperation.Geq:
					return a >= b;
				case MathOperation.Leq:
					return a <= b;
				case MathOperation.NotEqual:
					return a != b;
				case MathOperation.AbsGreater:
					return ddouble.Abs(a) > ddouble.Abs(b); // Maths.Abs(b) >= b
				case MathOperation.AbsLesser:
					return ddouble.Abs(a) < ddouble.Abs(b);
				case MathOperation.Ageq:
					return ddouble.Abs(a) >= ddouble.Abs(b);
				case MathOperation.Aleq:
					return ddouble.Abs(a) <= ddouble.Abs(b);
				default:
					throw new System.Exception("Invalid operation");
			}
		}

		public static bool Compare(float a, float b, MathOperation comparative)
		{
			return Compare((double)a, (double)b, comparative);
		}

		public static bool Compare(int a, int b, MathOperation comparative)
		{
			switch (comparative)
			{
				case MathOperation.Equal:
					return a == b;
				case MathOperation.Greater:
					return a > b;
				case MathOperation.Lesser:
					return a < b;
				case MathOperation.Geq:
					return a >= b;
				case MathOperation.Leq:
					return a <= b;
				case MathOperation.NotEqual:
					return a != b;
				case MathOperation.AbsGreater:
					return math.abs(a) > math.abs(b);
				case MathOperation.AbsLesser:
					return math.abs(a) < math.abs(b);
				case MathOperation.Ageq:
					return math.abs(a) >= math.abs(b);
				case MathOperation.Aleq:
					return math.abs(a) <= math.abs(b);
				default:
					throw new System.Exception("Invalid operation");
			}
		}

		#endregion Operations

		#region Util

		public static bool IsPositive(MathOperation op)
		{
			if (op == MathOperation.Add) return true;
			if (op == MathOperation.Exponent) return true;
			if (op == MathOperation.Multiply) return true;
			if (op == MathOperation.Percent) return true;

			return false;
		}

		#endregion Util
	}

	#region Objects and Interfaces
	// ===== Objects =====
	[System.Serializable]
	public struct ddouble : System.IComparable<ddouble>
	{
		// ===== Fields =====
		public double Mantissa;
		public double /*BigInteger*/ Exponent;
		public int Precision;

		// ===== Constructors =====
		public ddouble(double mantissa = 0, double exponent = 0, int precision = 10)
		{
			Mantissa = mantissa;
			Exponent = exponent;
			Precision = precision;
		}
		public ddouble(int value)
		{
			this = (double)value;
		}
		// Implicit
		public override string ToString()
		{
			return $"{Mantissa:F3}e{Exponent}";
		}
		public static implicit operator ddouble(double d)
		{
			// Zero has no logarithm (log10(0) = -infinity, and 0/0 = NaN), and neither does a negative -
			// so zero is its own case and the exponent always comes from the magnitude, with the sign
			// left on the mantissa. Without this 0 and every negative number silently became NaN.
			if (d == 0) return new ddouble(0, 0);
			if (d == 1) return new ddouble(1, 0); // the usual multiplier, and the same answer without two logs
			double exponent = math.log10(math.abs(d));
			return new ddouble(d / math.pow(10, exponent), exponent);
		}
		public static implicit operator ddouble(int i)
		{
			return (double)i;
		}
		public static implicit operator double(ddouble d)
		{
			// Plain mantissa * 10^exponent. This used to fold log10(Mantissa) into the exponent as well,
			// which counted the mantissa twice: 10 + 10 (mantissa 2) read back as 40.
			// Zero first: spending the last of a 1e400 hoard leaves (0, 400), and 0 * infinity is NaN.
			return d.Mantissa == 0 ? 0 : d.Mantissa * math.pow(10, d.Exponent);
		}
		public static implicit operator string(ddouble d)
		{
			return d.ToString();
		}
		public static bool operator ==(ddouble a, ddouble b)
		{
			// Compares values, not representations: mantissas aren't normalised after arithmetic, so 20 can
			// be stored as (2, 1) or (1, 1.301). Magnitudes are compared as logs so this holds at any scale.
			if (a.Mantissa == 0 || b.Mantissa == 0) return a.Mantissa == b.Mantissa;
			if ((a.Mantissa < 0) != (b.Mantissa < 0)) return false;
			double logA = math.log10(math.abs(a.Mantissa)) + a.Exponent;
			double logB = math.log10(math.abs(b.Mantissa)) + b.Exponent;
			return math.abs(logA - logB) < math.pow(0.1, math.max(a.Precision, b.Precision));
		}
		public static bool operator !=(ddouble a, ddouble b)
		{
			return !(a == b);
		}
		// Ordering without going through double: past 1e308 that turned both sides into infinity, so a
		// late World's Health was never "greater than" the hit it had just taken. Scaling b to a's
		// exponent keeps it exact when they match, and still right when one side dwarfs the other.
		static double Difference(ddouble a, ddouble b)
		{
			if (b.Mantissa == 0) return a.Mantissa;
			if (a.Mantissa == 0) return -b.Mantissa;
			return a.Exponent == b.Exponent ? a.Mantissa - b.Mantissa : a.Mantissa - b.Mantissa * math.pow(10, b.Exponent - a.Exponent);
		}
		public static bool operator <(ddouble a, ddouble b) => Difference(a, b) < 0;
		public static bool operator >(ddouble a, ddouble b) => Difference(a, b) > 0;
		public static bool operator <=(ddouble a, ddouble b) => Difference(a, b) <= 0;
		public static bool operator >=(ddouble a, ddouble b) => Difference(a, b) >= 0;
		public static ddouble Min(ddouble a, ddouble b) => a < b ? a : b;
		public static ddouble Max(ddouble a, ddouble b) => a > b ? a : b;
		/// <summary>a / b as a plain number, for bars and thresholds: safe however large both are. 0 if b is 0.</summary>
		public static double Ratio(ddouble a, ddouble b) => b.Mantissa == 0 ? 0 : a.Mantissa / b.Mantissa * math.pow(10, a.Exponent - b.Exponent);

		public override bool Equals(object obj)
		{
			if (!(obj is ddouble)) return false;
			return this == (ddouble)obj;
		}
		public override int GetHashCode()
		{
			return (Mantissa.GetHashCode() * 397) ^ Exponent.GetHashCode();
		}

		/// <summary>For sorting: by value, at any scale.</summary>
		public int CompareTo(ddouble other) => this < other ? -1 : this > other ? 1 : 0;
		/// <summary>False for anything a game rule should never store: NaN, or infinite in either field.</summary>
		public bool IsFinite => !double.IsNaN(Mantissa) && !double.IsNaN(Exponent) && !double.IsInfinity(Mantissa) && !double.IsInfinity(Exponent);
		public static ddouble Abs(ddouble a) => new ddouble(math.abs(a.Mantissa), a.Exponent, a.Precision);

		// ===== Operators =====
		public static ddouble operator *(ddouble a, ddouble b)
		{
			if (a.Mantissa * b.Mantissa > 10) { a.Mantissa /= 10; a.Exponent += 1; }
			else if (a.Mantissa * b.Mantissa < 1) { a.Mantissa *= 10; a.Exponent -= 1; }
			return new ddouble(a.Mantissa * b.Mantissa, a.Exponent + b.Exponent);
		}
		public static ddouble operator /(ddouble a, ddouble b)
		{
			if (a.Mantissa / b.Mantissa < 10) { a.Mantissa *= 10; a.Exponent -= 1; }
			return new ddouble(a.Mantissa / b.Mantissa, a.Exponent - b.Exponent);
		}
		public static ddouble operator -(ddouble a)
		{
			return new ddouble(-a.Mantissa, a.Exponent);
		}
		public static ddouble operator *(ddouble a, double b)
		{
			ddouble _b = b;
			return a * _b;
		}

		public static ddouble operator +(ddouble a, ddouble b)
		{
			// A zero keeps whatever exponent it was left with, so it can't take part in the scaling below:
			// (0, 400) + 5 would drown the 5.
			if (a.Mantissa == 0) return b;
			if (b.Mantissa == 0) return a;
			if (a.Exponent == b.Exponent)
			{
				return new ddouble(a.Mantissa + b.Mantissa, a.Exponent);
			}
			else if (a.Exponent > b.Exponent)
			{
				double scale = math.pow(10, b.Exponent - a.Exponent);
				// Optimisation
				if (scale > math.max(a.Precision, b.Precision)) return b;
				return new ddouble(a.Mantissa + b.Mantissa * scale, a.Exponent);
			}
			else
			{
				double scale = math.pow(10, a.Exponent - b.Exponent);
				// Optimisation
				if (scale > math.max(a.Precision, b.Precision)) return a;
				return new ddouble(a.Mantissa * scale + b.Mantissa, b.Exponent);
			}
		}
		public static ddouble operator -(ddouble a, ddouble b)
		{
			if (a.Mantissa == 0) return -b;
			if (b.Mantissa == 0) return a;
			if (a.Exponent == b.Exponent)
			{
				return new ddouble(a.Mantissa - b.Mantissa, a.Exponent);
			}
			else if (a.Exponent > b.Exponent)
			{
				double scale = math.pow(10, b.Exponent - a.Exponent);
				// Optimisation
				if (scale > math.max(a.Precision, b.Precision)) { return -b; }
				return new ddouble(a.Mantissa - b.Mantissa * scale, a.Exponent);
			}
			else
			{
				double scale = math.pow(10, a.Exponent - b.Exponent);
				// Optimisation
				if (scale > math.max(a.Precision, b.Precision)) return a;
				return new ddouble(a.Mantissa * scale - b.Mantissa, b.Exponent);
			}
		}
		public static ddouble operator %(ddouble a, ddouble b) // Modulus
		{
			double scale = math.pow(10, a.Exponent - b.Exponent);
			double mantissaMod = a.Mantissa * scale % b.Mantissa;
			return new ddouble(mantissaMod / scale, b.Exponent);
		}
		public static ddouble operator &(ddouble a, ddouble b) // Quotient (integer division)
		{
			double scale = math.pow(10, a.Exponent - b.Exponent);
			double mantissaQuotient = math.floor(a.Mantissa * scale / b.Mantissa);
			return new ddouble(mantissaQuotient / scale, b.Exponent);
		}

		/// <summary>
		/// a^b, using b's *full* value (Mantissa AND Exponent) - the previous implementation used only
		/// b.Mantissa (always in [1, 10)), silently discarding b.Exponent, so raising to any power of 10
		/// or more (25, 100, ...) gave the wrong answer even though nothing was astronomically large.
		///
		/// Computed via logs so a huge base (a up to ~1e100+) never overflows: log10(a^b) = b * log10(a).
		/// log10(a.Mantissa) + a.Exponent is always a normal-sized double even for a huge a (see
		/// MathsLib.Log10's own reasoning), and b converted to a plain double is safe too since a stat
		/// mod's own exponent argument realistically never needs to be astronomically large itself (only
		/// the base/result do) - same tradeoff MathsLib.Sin/Cos/Tan make deliberately. The result's
		/// exponent (b * log10(a)) can itself be large (e.g. base 1e100 squared -> 200) - that's still
		/// just a plain double, comfortably within range, and splitting it into mantissa+exponent the
		/// same way Exp does keeps the final ddouble's own Exponent field as the only thing that grows.
		/// </summary>
		public static ddouble operator ^(ddouble a, ddouble b)
		{
			double log10A = math.log10(a.Mantissa) + a.Exponent;
			double resultLog10 = log10A * (double)b;

			double newExponent = math.floor(resultLog10);
			double newMantissa = math.pow(10.0, resultLog10 - newExponent); // in [1, 10)
			return new ddouble(newMantissa, newExponent);
		}
		public static ddouble operator ^(ddouble a, double b)
		{
			ddouble _b = b;
			return a ^ _b;
		}
		public static ddouble operator ~(ddouble a) // Log
		{
			double newMantissa = math.log10(a.Mantissa);
			double newExponent = a.Exponent - 1;
			if (newMantissa >= 10)
			{
				newMantissa /= 10;
				newExponent += 1;
			}
			else if (newMantissa < 1)
			{
				newMantissa *= 10;
				newExponent -= 1;
			}
			return new ddouble(newMantissa, newExponent);
		}
		public static ddouble operator |(ddouble a, ddouble b) // Root
		{
			double newMantissa = math.pow(a.Mantissa, 1.0 / b.Mantissa);
			double newExponent = a.Exponent / b.Mantissa;
			if (newMantissa >= 10)
			{
				newMantissa /= 10;
				newExponent += 1;
			}
			else if (newMantissa < 1)
			{
				newMantissa *= 10;
				newExponent -= 1;
			}
			return new ddouble(newMantissa, newExponent);
		}

		// Static Identities
		public static ddouble ZERO = new();

		/// <summary>
		/// Human-facing display string for game-balance numbers - plain with thousands separators below
		/// a million, abbreviated (M/B/T/Qa/... to Dc, 1e33) above, then 1.23e45. Distinct from ToString() (mantissa-e-exponent,
		/// meant for huge incremental-currency numbers, e.g. "1.000e12") - use this anywhere a player
		/// reads a normal number: damage, DPS, stat values, description placeholders.
		/// </summary>
		public string PrettyPrint()
		{
			if (!IsFinite) return "?";
			string sign = Mantissa < 0 ? "-" : "";
			double log = Mantissa == 0 ? 0 : math.log10(math.abs(Mantissa)) + Exponent;
			if (log < 6) return sign + math.abs((double)this).ToString("#,##0.##");

			// From the log, not the double: this has to keep working past 1e308. The nudge keeps an exact
			// power of ten (whose log can land a hair under the whole number) in the group it belongs to.
			int thousands = (int)math.floor((log + 1e-9) / 3);
			if (thousands - 2 < Suffixes.Length) return sign + math.pow(10, log - thousands * 3).ToString("0.##") + Suffixes[thousands - 2];
			double power = math.floor(log + 1e-9);
			return sign + math.pow(10, log - power).ToString("0.00") + "e" + power.ToString("0");
		}

		static readonly string[] Suffixes = { "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
	}

	// ===== Interfaces =====

	// ===== Enum =====
	public enum MathOperation
	{
		// The following are ordered by precedence
		Add,
		Exponent, // Inverse exponent is the Root. Take a^(1/n) instead of a^n
		Multiply, // For Divide and Deduct, simply use the inverse values aka n^-1 and -n; same for the rest.
		Logarithm,

		// Binary
		Or,
		And,
		Xor,

		// Comparative
		Equal,
		NotEqual,
		Greater,
		Lesser,
		Geq, // Greater or equal
		Leq,
		Max,
		Min,
		AbsGreater, // Absolutely greater
		AbsLesser,
		Ageq, // Absolutely greater or equal
		Aleq,

		// Mono
		Nothing,

		// Last, not beside Add: authored assets store these as numbers.
		Percent, // +b% of a, as a fraction. Percents on one stat add up with each other before anything multiplies.
	}

	public enum MathJoin
	{
		Arithmetic,
		Geometric,
		Harmonic,
		Power,
		Alternating,
		Product,
		AlternatingPower,
	}

	#endregion Objects and Interfaces
}