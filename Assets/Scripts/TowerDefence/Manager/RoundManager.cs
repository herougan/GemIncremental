using TowerDefence.Stages;
using UnityEngine;

namespace TowerDefence.Manager
{
	/// <summary>
	/// Owns the timing GameManager sits on top of: how long to wait before the next wave begins, and -
	/// separately - how much longer a respite between whole Rounds (20 Waves each, see WorldProgress)
	/// should be. Watches EntityWaveManager's counts rather than owning any monster bookkeeping itself:
	/// a wave is "defeated" once nothing's left to spawn AND nothing spawned is still alive.
	///
	/// State machine is deliberately just two states - waiting for the current wave to clear, or
	/// counting down to the next one - not a general-purpose FSM (see Entity.EntityState for that
	/// pattern elsewhere); this doesn't need more than two.
	/// </summary>
	public class RoundManager : MonoBehaviour
	{
		public static RoundManager Instance { get; private set; }

		[Header("Timing")]
		public float SecondsBeforeNextWave = 5f;
		public float SecondsRespiteBetweenRounds = 30f;

		bool waitingForWaveClear = true;
		float countdown;

		/// <summary>Seconds until the next wave sends itself, or 0 while one is still in progress - for the HUD.</summary>
		public float SecondsToNextWave => waitingForWaveClear ? 0f : Mathf.Max(0f, countdown);

		void Awake()
		{
			if (Instance == null) Instance = this;
			else if (Instance != this) Destroy(this);
		}

		void OnEnable() => TickManager.OnTick += Step;
		void OnDisable() => TickManager.OnTick -= Step;

		void Step(float dt)
		{
			Stages.EntityWaveManager waveManager = Stages.EntityWaveManager.Instance;
			if (waveManager == null || GameManager.Instance == null) return;

			// The first wave of a run is the player's to start (once they've placed something), and a
			// finished run waits for a new one - everything after that runs itself.
			RunState run = GameManager.Instance.Run;
			if (!run.HasStarted || run.IsOver)
			{
				waitingForWaveClear = true;
				return;
			}

			if (waitingForWaveClear)
			{
				if (waveManager.MonstersRemainingToSpawn > 0 || waveManager.MonstersAlive > 0) return;

				// Wave's clear - decide which countdown to start. WorldProgress already points at the NEXT
				// wave (StartNextWave advances it right after queueing this one's spawns), so having rolled
				// over to 0 is what says the wave that just cleared was its round's last.
				bool wasLastWaveOfRound = GameManager.Instance.WorldProgress.Wave == 0;
				countdown = wasLastWaveOfRound ? SecondsRespiteBetweenRounds : SecondsBeforeNextWave;
				waitingForWaveClear = false;
				return;
			}

			// The player sent the next wave early - go back to waiting on it instead of stacking another.
			if (waveManager.MonstersRemainingToSpawn > 0)
			{
				waitingForWaveClear = true;
				return;
			}

			countdown -= dt;
			if (countdown > 0) return;

			waitingForWaveClear = true;
			GameManager.Instance.StartNextWave();
		}
	}
}
