using System;
using UnityEngine;

namespace GemTD.UI
{
	public enum DamageNumbers { All, Crits, Off }

	/// <summary>How this player likes the interface on this device. Kept in PlayerPrefs, not the save: a phone and a laptop want different sizes.</summary>
	public static class UiPrefs
	{
		public static event Action Changed;

		/// <summary>Fades only: no sliding, no confetti, no growing or shaking.</summary>
		public static bool Calm { get => Get("calm", 0) == 1; set => Set("calm", value ? 1 : 0); }
		public static bool Scientific { get => Get("scientific", 0) == 1; set => Set("scientific", value ? 1 : 0); }
		public static DamageNumbers Numbers { get => (DamageNumbers)Get("numbers", 0); set => Set("numbers", (int)value); }
		/// <summary>Percent on top of what suits the screen.</summary>
		public static int Size { get => Get("size", 100); set => Set("size", value); }

		static int Get(string key, int fallback) => PlayerPrefs.GetInt("ui." + key, fallback);

		static void Set(string key, int value)
		{
			PlayerPrefs.SetInt("ui." + key, value);
			PlayerPrefs.Save();
			Changed?.Invoke();
		}
	}
}
