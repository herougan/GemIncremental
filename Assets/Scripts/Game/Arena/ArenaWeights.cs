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
		/// <summary>The ground counts too, or everybody would defend the one with the longest walk.</summary>
		public static double Of(string enemy, string charm, string ground) => In(enemies, enemy) * In(charms, charm) * In(grounds, ground);

		static double In(Dictionary<string, double> table, string id) => table.TryGetValue(id ?? "", out double weight) ? weight : 1;

		static ArenaWeights() => Fill();
		static partial void Fill();

		public static readonly Dictionary<string, double> enemies = new(), charms = new(), grounds = new();
	}
}
