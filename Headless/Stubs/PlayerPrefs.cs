using System.Collections.Generic;
namespace UnityEngine
{
	public static class PlayerPrefs
	{
		public static readonly Dictionary<string, object> Kept = new();
		public static void SetFloat(string key, float value) => Kept[key] = value;
		public static float GetFloat(string key, float fallback = 0) => Kept.TryGetValue(key, out object v) && v is float f ? f : fallback;
		public static void SetInt(string key, int value) => Kept[key] = value;
		public static int GetInt(string key, int fallback = 0) => Kept.TryGetValue(key, out object v) && v is int i ? i : fallback;
		public static void SetString(string key, string value) => Kept[key] = value;
		public static string GetString(string key, string fallback = "") => Kept.TryGetValue(key, out object v) && v is string s ? s : fallback;
		public static bool HasKey(string key) => Kept.ContainsKey(key);
		public static void DeleteKey(string key) => Kept.Remove(key);
		public static void Save() { }
	}
}
