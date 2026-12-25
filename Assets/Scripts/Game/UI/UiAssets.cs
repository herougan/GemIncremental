using System;
using System.Collections.Generic;
using UnityEngine;

namespace GemTD.UI
{
	/// <summary>Pictures by name, looked up once. A missing one is null and whoever asked shows a word or a drawing instead.</summary>
	public static class UiAssets
	{
		/// <summary>Replaceable, so a test can hand out pictures.</summary>
		public static Func<string, Texture2D> Loader = path => Resources.Load<Texture2D>(path);

		static readonly Dictionary<string, Texture2D> cache = new();

		public static Texture2D Icon(string name) => string.IsNullOrEmpty(name) ? null : Load("Icons/UI/" + name);
		public static Texture2D Gem(string id) => Load("Icons/Gems/" + id);
		public static Texture2D Enemy(string id) => Load("Icons/Enemies/" + id);
		public static Texture2D Splash(string name) => Load("Splash/" + name);
		public static Texture2D Logo(string name) => Load("Logo/" + name);

		static Texture2D Load(string path)
		{
			if (!cache.TryGetValue(path, out Texture2D texture)) cache[path] = texture = Loader(path);
			return texture;
		}

		/// <summary>Splash pictures fill a screen, so they leave memory once they've been seen.</summary>
		public static void ReleaseSplash(string name)
		{
			string path = "Splash/" + name;
			if (cache.TryGetValue(path, out Texture2D texture) && texture != null) Resources.UnloadAsset(texture);
			cache.Remove(path);
		}

		public static void Forget() => cache.Clear();
	}
}
