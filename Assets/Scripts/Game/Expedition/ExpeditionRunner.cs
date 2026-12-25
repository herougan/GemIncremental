using System.Diagnostics;
using UnityEngine;

namespace GemTD
{
	/// <summary>What MetaRunner is to the main game: saves now and then, and when the app goes away.</summary>
	public class ExpeditionRunner : MonoBehaviour
	{
		const double Interval = 0.25;
		readonly Stopwatch watch = Stopwatch.StartNew();

		void Update()
		{
			double seconds = watch.Elapsed.TotalSeconds;
			if (seconds < Interval) return;
			watch.Restart();
			(Game.Save as SaveSystem)?.Tick(seconds);
		}

		void OnApplicationPause(bool paused)
		{
			if (paused) Game.Expedition?.SaveNow();
		}

		void OnApplicationQuit() => Game.Expedition?.SaveNow();
	}
}
