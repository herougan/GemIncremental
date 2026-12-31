using System.Diagnostics;
using UnityEngine;

namespace GemTD
{
	/// <summary>What MetaRunner is to the main game: saves now and then, and when the app goes away. Also plays the battles nobody wants to watch.</summary>
	public class ArenaRunner : MonoBehaviour
	{
		const double Interval = 0.25;
		/// <summary>Of each frame, for skipping: the bar still moves, and the phone doesn't freeze.</summary>
		const double RushMilliseconds = 24;
		readonly Stopwatch watch = Stopwatch.StartNew();

		void Update()
		{
			Game.Arena?.Rush(RushMilliseconds);
			double seconds = watch.Elapsed.TotalSeconds;
			if (seconds < Interval) return;
			watch.Restart();
			(Game.Save as SaveSystem)?.Tick(seconds);
		}

		void OnApplicationPause(bool paused)
		{
			if (paused) Game.Arena?.SaveNow();
		}

		void OnApplicationQuit() => Game.Arena?.SaveNow();
	}
}
