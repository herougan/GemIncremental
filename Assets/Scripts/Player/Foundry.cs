using System.Collections.Generic;
using GemTD;
using TowerDefence.Stats;

namespace Player
{
	/// <summary>
	/// Permanent growth for every gem at once, paid in Gold. The first of the eight forges and the one a
	/// player leans on daily: Gold grows exponentially, so its uncapped rows do too.
	/// </summary>
	public class Foundry : Forge
	{
		public Foundry() : base(ForgeId.Foundry, "Foundry", "Every gem, a little better", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "attack", Name = "Sharper Facets", Description = "Every gem hits harder.",
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Grow(6, 1.3), Curve = Curve.Growing(0.05, 25, 1.1),
			},
			new NodeRow
			{
				Id = "attack_speed", Name = "Quick Release", Description = "Every gem attacks faster.",
				Text = "+{0} attack speed", Stat = StatType.AttackSpeed, MaxLevel = 100,
				Price = Price.Grow(20, 2.1), Curve = Curve.Linear(0.01),
			},
			new NodeRow
			{
				Id = "crit_chance", Name = "Lucky Cut", Description = "Every gem lands critical hits more often.",
				Text = "+{0} critical chance", Stat = StatType.CritChance, MaxLevel = 50,
				Price = Price.Grow(30, 3.2), Curve = Curve.Linear(0.005),
			},
			new NodeRow
			{
				Id = "crit_damage", Name = "Deep Cut", Description = "Critical hits do more.", UnlockRound = 15,
				Text = "+{0} critical damage", Stat = StatType.CritDamage,
				Price = Price.Grow(60, 1.5), Curve = Curve.Linear(0.02, 10, 0.05),
			},
			new NodeRow
			{
				Id = "range", Name = "Long Sight", Description = "Every gem reaches further.", UnlockRound = 32,
				Text = "+{0} range", Stat = StatType.Range, MaxLevel = 40,
				Price = Price.Rounds(5, 3.5), Curve = Curve.Linear(0.005),
			},
			new NodeRow
			{
				Id = "giant_slayer", Name = "Giant Slayer", Description = "More damage to elites and bosses.", UnlockRound = 65,
				Text = "+{0} damage to elites and bosses", When = Share.IsBig,
				Price = Price.Rounds(5, 2), Curve = Curve.Linear(0.02, 10, 0.1),
			},
			new NodeRow
			{
				Id = "tempering", Name = "Tempering", Description = "Gems grow stronger for every 10 levels they have.", UnlockRound = 118,
				Text = "+{0} attack per 10 gem levels", Stat = StatType.Attack, Per = Share.PerTenLevels,
				Price = Price.Rounds(5, 2.2), Curve = Curve.Linear(0.0005),
			},
			new NodeRow
			{
				Id = "medley", Name = "Medley", Description = "Every gem gains for each different type on the board.", UnlockRound = 180,
				Text = "+{0} attack per type on the board", Stat = StatType.Attack, Per = Share.PerTypeOnBoard,
				Price = Price.Rounds(5, 2.2), Curve = Curve.Linear(0.0015),
			},
			new NodeRow
			{
				Id = "opening_blow", Name = "Opening Blow", Description = "The first hit on an unhurt enemy lands much harder.", UnlockRound = 3335,
				Text = "+{0} damage to unhurt enemies", When = Share.IsUnhurt,
				Price = Price.Rounds(5, 2.2), Curve = Curve.Linear(0.1, 10, 0.5),
			},
			new NodeRow
			{
				Id = "masterwork", Name = "Masterwork", Description = "Past skill, craft: every gem hits harder again.", UnlockRound = 146,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Rounds(10, 1.4), Curve = Curve.Growing(0.02, 10, 1.4),
			},
			new NodeRow
			{
				Id = "perfection", Name = "Perfection", Description = "The last word in gemcraft, and there's always one more.", UnlockRound = 890,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.Rounds(10, 1.4), Curve = Curve.Growing(0.02, 10, 1.35),
			},
			new NodeRow
			{
				Id = "momentum", Name = "Hard-Won Edge", Description = "Critical hits do more for every zone behind you.", UnlockRound = 4235,
				Text = "+{0} critical damage per zone cleared", Stat = StatType.CritDamage, Per = Share.PerZoneCleared,
				Price = Price.Rounds(10, 1.9), Curve = Curve.Linear(0.02, 10, 0.1),
			},
		};
	}
}
