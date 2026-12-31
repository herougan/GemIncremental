using System.Collections.Generic;

namespace GemTD
{
	/// <summary>
	/// How much health each enemy gets in a battle, next to what its toughness says, so that every wave a player can pick is
	/// worth about the same. The main game doesn't mind if one enemy is a bit easier than its numbers; here everybody would
	/// send the other one.
	///
	/// Written by `Headless/run.sh ArenaBalanceTest tune`, which plays them all against a set of defences. One that isn't
	/// listed counts as its numbers say.
	/// </summary>
	public static partial class ArenaWeights
	{
		public static double Of(string enemy, string charm = "") =>
			(enemies.TryGetValue(enemy, out double weight) ? weight : 1) * (charms.TryGetValue(charm ?? "", out double with) ? with : 1);

		internal static readonly Dictionary<string, double> enemies = new(), charms = new();
	}
}
