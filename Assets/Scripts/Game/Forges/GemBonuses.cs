using System.Collections.Generic;
using System.Linq;
using Player;
using TowerDefence.Entity;
using TowerDefence.Stats;
using Util.Game;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// What the forges and runes make of a gem's own numbers, for a gem in storage as well as one on the
	/// board: a stored gem has no Tower to ask. On the board, Tower.GetStat has all of this and any aura on top.
	/// </summary>
	public static class GemBonuses
	{
		public static IEnumerable<IStatMod> For(GemInstance gem) =>
			EntityManager.EnhancementSystems.OfType<IGemEnhancement>().SelectMany(system => system.GetMods(gem));

		/// <summary>The gem's own value (from its table row and level) with every lasting bonus and cap applied, exactly as its Tower would have it.</summary>
		public static ddouble Stat(GemInstance gem, StatType stat, ddouble own) =>
			StatCaps.Limit(stat, own, EntityUtil.ApplyStatMods(own, For(gem).Where(mod => mod.StatType == stat).ToList()));
	}
}
