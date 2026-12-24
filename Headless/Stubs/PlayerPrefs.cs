// PlayerPrefs in memory. Test-only.
using System.Collections.Generic;
namespace UnityEngine
{
	public static class PlayerPrefs
	{
		static readonly Dictionary<string, object> kept = new();
		public static int GetInt(string key, int defaultValue = 0) => kept.TryGetValue(key, out object v) && v is int i ? i : defaultValue;
		public static void SetInt(string key, int value) => kept[key] = value;
		public static float GetFloat(string key, float defaultValue = 0) => kept.TryGetValue(key, out object v) && v is float f ? f : defaultValue;
		public static void SetFloat(string key, float value) => kept[key] = value;
		public static string GetString(string key, string defaultValue = "") => kept.TryGetValue(key, out object v) && v is string s ? s : defaultValue;
		public static void SetString(string key, string value) => kept[key] = value;
		public static bool HasKey(string key) => kept.ContainsKey(key);
		public static void DeleteKey(string key) => kept.Remove(key);
		public static void DeleteAll() => kept.Clear();
		public static void Save() { }
	}
}
