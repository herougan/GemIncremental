using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Util.Maths;

namespace GemTD
{
	/// <summary>A JSON object. The typed getters never throw on a missing or odd value: they give the default, since a save may come from an older or newer version.</summary>
	public class JsonMap : Dictionary<string, object>
	{
		public double Number(string key, double fallback = 0) => TryGetValue(key, out object v) && v is double d ? d : fallback;
		public int Int(string key, int fallback = 0) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Number(key, fallback)));
		public string Text(string key, string fallback = null) => TryGetValue(key, out object v) && v is string s ? s : fallback;
		public bool Flag(string key) => TryGetValue(key, out object v) && v is true;
		public JsonMap Map(string key) => TryGetValue(key, out object v) && v is JsonMap m ? m : new JsonMap();
		public List<object> List(string key) => TryGetValue(key, out object v) && v is List<object> l ? l : new List<object>();
		public ddouble Big(string key, ddouble fallback = default(ddouble)) => Json.TryBig(Text(key), out ddouble big) ? big : fallback;
		public DateTime Time(string key, DateTime fallback = default) =>
			DateTime.TryParse(Text(key), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime t) ? t.ToUniversalTime() : fallback;
	}

	/// <summary>
	/// Just enough JSON for the save file. Not JsonUtility: that has no dictionaries, drops what it doesn't
	/// know, and doesn't promise to give a double back bit for bit. Same text on every device and in every
	/// language setting.
	/// </summary>
	public static class Json
	{
		#region Write

		public static string Write(object value)
		{
			StringBuilder text = new();
			Write(text, value);
			return text.ToString();
		}

		static void Write(StringBuilder text, object value)
		{
			switch (value)
			{
				case null: text.Append("null"); break;
				case bool b: text.Append(b ? "true" : "false"); break;
				case string s: WriteString(text, s); break;
				case ddouble big: WriteString(text, Big(big)); break;
				case DateTime time: WriteString(text, time.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture)); break;
				case double d: text.Append(double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("G17", CultureInfo.InvariantCulture)); break;
				case int or long: text.Append(Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture)); break;
				case System.Collections.IDictionary map:
					text.Append('{');
					bool first = true;
					foreach (System.Collections.DictionaryEntry entry in map)
					{
						if (!first) text.Append(',');
						first = false;
						WriteString(text, (string)entry.Key);
						text.Append(':');
						Write(text, entry.Value);
					}
					text.Append('}');
					break;
				case System.Collections.IEnumerable list:
					text.Append('[');
					int count = 0;
					foreach (object item in list)
					{
						if (count++ > 0) text.Append(',');
						Write(text, item);
					}
					text.Append(']');
					break;
				default: throw new ArgumentException($"Can't save a {value.GetType()}");
			}
		}

		static void WriteString(StringBuilder text, string s)
		{
			text.Append('"');
			foreach (char c in s)
			{
				if (c == '"' || c == '\\') text.Append('\\').Append(c);
				else if (c == '\n') text.Append("\\n");
				else if (c < ' ') text.Append("\\u").Append(((int)c).ToString("x4"));
				else text.Append(c);
			}
			text.Append('"');
		}

		#endregion Write

		#region Big numbers

		// The digits before the # are for whoever reads the file; the exact bits after it are what's loaded,
		// because printing and parsing a double isn't exact on every runtime Unity ships.
		public static string Big(ddouble value) =>
			$"{value.Mantissa.ToString("G17", CultureInfo.InvariantCulture)}e{value.Exponent.ToString("G17", CultureInfo.InvariantCulture)}"
			+ $"#{BitConverter.DoubleToInt64Bits(value.Mantissa):x16}{BitConverter.DoubleToInt64Bits(value.Exponent):x16}";

		public static bool TryBig(string text, out ddouble value)
		{
			value = default;
			int hash = text?.IndexOf('#') ?? -1;
			if (hash < 0 || text.Length != hash + 33) return false;
			if (!long.TryParse(text.Substring(hash + 1, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long mantissa)) return false;
			if (!long.TryParse(text.Substring(hash + 17, 16), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out long exponent)) return false;
			ddouble read = new ddouble(BitConverter.Int64BitsToDouble(mantissa), BitConverter.Int64BitsToDouble(exponent));
			if (!read.IsFinite) return false;
			value = read;
			return true;
		}

		#endregion Big numbers

		#region Read

		const int MaxDepth = 64; // An imported text is a stranger's: nesting deep enough to overflow the stack is refused.

		/// <summary>A JsonMap, List of object, string, double, bool or null. Throws FormatException on anything that isn't whole, valid JSON.</summary>
		public static object Read(string text)
		{
			int at = 0;
			object value = ReadValue(text ?? "", ref at, 0);
			Skip(text, ref at);
			if (at != text.Length) throw Bad(at);
			return value;
		}

		/// <summary>The same for a text that has to be an object. Null or empty gives an empty map.</summary>
		public static JsonMap ReadMap(string text)
		{
			if (string.IsNullOrEmpty(text)) return new JsonMap();
			return Read(text) as JsonMap ?? throw new FormatException("Not a JSON object");
		}

		static FormatException Bad(int at) => new($"Bad JSON at {at}");

		static void Skip(string text, ref int at)
		{
			while (at < text.Length && char.IsWhiteSpace(text[at])) at++;
		}

		static void Expect(string text, ref int at, string word)
		{
			if (string.CompareOrdinal(text, at, word, 0, word.Length) != 0) throw Bad(at);
			at += word.Length;
		}

		static object ReadValue(string text, ref int at, int depth)
		{
			if (depth > MaxDepth) throw Bad(at);
			Skip(text, ref at);
			if (at >= text.Length) throw Bad(at);
			switch (text[at])
			{
				case '{':
					JsonMap map = new();
					at++;
					Skip(text, ref at);
					if (at < text.Length && text[at] == '}') { at++; return map; }
					while (true)
					{
						Skip(text, ref at);
						string key = ReadString(text, ref at);
						Skip(text, ref at);
						Expect(text, ref at, ":");
						map[key] = ReadValue(text, ref at, depth + 1);
						if (EndsAfterItem(text, ref at, '}')) return map;
					}
				case '[':
					List<object> list = new();
					at++;
					Skip(text, ref at);
					if (at < text.Length && text[at] == ']') { at++; return list; }
					while (true)
					{
						list.Add(ReadValue(text, ref at, depth + 1));
						if (EndsAfterItem(text, ref at, ']')) return list;
					}
				case '"': return ReadString(text, ref at);
				case 't': Expect(text, ref at, "true"); return true;
				case 'f': Expect(text, ref at, "false"); return false;
				case 'n': Expect(text, ref at, "null"); return null;
				default:
					int from = at;
					while (at < text.Length && "+-.eE0123456789".IndexOf(text[at]) >= 0) at++;
					if (!double.TryParse(text.Substring(from, at - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) throw Bad(from);
					return number;
			}
		}

		static bool EndsAfterItem(string text, ref int at, char close)
		{
			Skip(text, ref at);
			if (at >= text.Length) throw Bad(at);
			char c = text[at++];
			if (c == close) return true;
			if (c != ',') throw Bad(at - 1);
			return false;
		}

		static string ReadString(string text, ref int at)
		{
			Expect(text, ref at, "\"");
			StringBuilder result = new();
			while (true)
			{
				if (at >= text.Length) throw Bad(at);
				char c = text[at++];
				if (c == '"') return result.ToString();
				if (c != '\\') { result.Append(c); continue; }
				if (at >= text.Length) throw Bad(at);
				c = text[at++];
				switch (c)
				{
					case 'n': result.Append('\n'); break;
					case 't': result.Append('\t'); break;
					case 'r': result.Append('\r'); break;
					case 'b': result.Append('\b'); break;
					case 'f': result.Append('\f'); break;
					case 'u':
						if (at + 4 > text.Length || !ushort.TryParse(text.Substring(at, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code)) throw Bad(at);
						result.Append((char)code);
						at += 4;
						break;
					case '"' or '\\' or '/': result.Append(c); break;
					default: throw Bad(at - 1);
				}
			}
		}

		#endregion Read
	}
}
