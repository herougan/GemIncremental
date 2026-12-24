using System;
using UnityEngine;

namespace GemTD
{
	public enum VisualQuality { Low, Medium, High }

	/// <summary>How much show this device and this player want. Kept with the device (PlayerPrefs), not in the save: it belongs to the screen, not to the game. A settings screen reads and writes these directly.</summary>
	public static class VisualSettings
	{
		const string QualityKey = "visual.quality", MotionKey = "visual.reducedMotion", ShakeKey = "visual.shake";

		static bool read;
		static VisualQuality quality;
		static bool reducedMotion, shake;

		public static event Action Changed;

		public static VisualQuality Quality
		{
			get { Read(); return quality; }
			set { Read(); quality = value; Write(QualityKey, (int)value); }
		}

		/// <summary>For anyone movement makes unwell: no camera shake, no squash, no flashing, steady tints, far fewer particles. Everything the player has to know still shows.</summary>
		public static bool ReducedMotion
		{
			get { Read(); return reducedMotion; }
			set { Read(); reducedMotion = value; Write(MotionKey, value ? 1 : 0); }
		}

		/// <summary>Camera shake on its own, for players who like everything else.</summary>
		public static bool Shake
		{
			get { Read(); return shake && !reducedMotion; }
			set { Read(); shake = value; Write(ShakeKey, value ? 1 : 0); }
		}

		/// <summary>Share of the designed number of particles.</summary>
		public static float Particles
		{
			get
			{
				float share = Quality switch { VisualQuality.Low => 0.4f, VisualQuality.Medium => 0.75f, _ => 1f };
				return ReducedMotion ? share * 0.4f : share;
			}
		}

		public static bool PostProcessing => Quality != VisualQuality.Low;
		public static bool SoftShadows => Quality != VisualQuality.Low;

		static void Read()
		{
			if (read) return;
			read = true;
			// A phone starts in the middle and can be turned up; anything else starts with everything.
			VisualQuality usual = Application.isMobilePlatform ? VisualQuality.Medium : VisualQuality.High;
			quality = (VisualQuality)Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, (int)usual), 0, 2);
			reducedMotion = PlayerPrefs.GetInt(MotionKey, 0) != 0;
			shake = PlayerPrefs.GetInt(ShakeKey, 1) != 0;
		}

		static void Write(string key, int value)
		{
			PlayerPrefs.SetInt(key, value);
			PlayerPrefs.Save();
			Changed?.Invoke();
		}
	}
}
