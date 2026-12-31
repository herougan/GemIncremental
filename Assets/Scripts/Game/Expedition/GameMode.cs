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
		/// <summary>Battles against setups other players saved.</summary>
		Arena,
		/// <summary>The sandbox.</summary>
		Lab,
	}

	/// <summary>
	/// Which game the scene boots into. The modes share the engine, the gems, the enemies and the
	/// maps, and nothing that's owned: each has its own save, and only one is ever in memory. Going from one
	/// to another saves the first and loads the scene again, so to the main game any of the others is simply
	/// time away, and its idle earnings are waiting on the way back.
	/// </summary>
	public static class GameMode
	{
		public static Mode Now { get; private set; } = Mode.Main;

		/// <summary>Replaceable, because a test has no scenes.</summary>
		public static Action Reload = () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

		/// <summary>How the mode that's on saves itself. Its boot sets this; the main game doesn't need to.</summary>
		public static Action Save;

		public static void Go(Mode to)
		{
			if (Now == to) return;
			if (Now == Mode.Main) MetaSystems.SaveNow();
			else Save?.Invoke();
			Save = null;
			Now = to;
			Reload();
		}

		// With domain reload off in the Editor, statics outlive Play Mode.
		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		static void Fresh()
		{
			Now = Mode.Main;
			Save = null;
		}
	}
}
