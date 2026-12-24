using System;

namespace TowerDefence.Stages
{
	/// <summary>
	/// What belongs to one attempt and is thrown away with it - as opposed to Player (persistent,
	/// cross-run) and WorldProgress (where in the world the attempt is happening). Plain C#, owned and
	/// replaced by GameManager.StartNewRun.
	/// </summary>
	public class RunState
	{
		public int MaxLives { get; }
		public int Lives { get; private set; }
		public bool HasStarted { get; private set; }
		public bool IsOver => Lives <= 0;

		public RunState(int maxLives)
		{
			MaxLives = Math.Max(1, maxLives);
			Lives = MaxLives;
		}

		/// <summary>The first wave has been sent - from here RoundManager keeps them coming.</summary>
		public void Start() => HasStarted = true;

		/// <summary>True only for the leak that actually ends the run, so its caller reacts exactly once however many Monsters leak on the same tick.</summary>
		public bool LoseLives(int amount)
		{
			if (IsOver || amount <= 0) return false;
			Lives = Math.Max(0, Lives - amount);
			return IsOver;
		}
	}
}
