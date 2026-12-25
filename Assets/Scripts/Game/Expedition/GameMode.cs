using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GemTD
{
	public enum Mode
	{
		/// <summary>The endless game: what the app always opens on.</summary>
		Main,
		/// <summary>The rogue-lite: one run at a time, with its own gems, money and save.</summary>
		Expedition,
	}

	/// <summary>
	/// Which of the two games the scene boots into. They share the engine, the gems, the enemies and the
	/// maps, and nothing that's owned: each has its own save, and only one is ever in memory. Going from one
	/// to the other saves the first and loads the scene again, so to the main game an expedition is simply
	/// time away, and its idle earnings are waiting on the way back.
	/// </summary>
	public static class GameMode
	{
		public static Mode Now { get; private set; } = Mode.Main;

		/// <summary>Replaceable, because a test has no scenes.</summary>
		public static Action Reload = () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

		public static void Go(Mode to)
		{
			if (Now == to) return;
			if (Now == Mode.Main) MetaSystems.SaveNow();
			else Game.Expedition?.SaveNow();
			Now = to;
			Reload();
		}

		// With domain reload off in the Editor, statics outlive Play Mode.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		static void Fresh() => Now = Mode.Main;
	}
}
