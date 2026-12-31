using System.Collections.Generic;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// The key system: how many gems can stand at once, how many wait in storage, how much of the map can be
	/// reshaped. Paid in Prisms, which are few enough to count, so every purchase here is an event. The board
	/// and the inventory read the values by node id.
	/// </summary>
	public class Architect : Player.Forge
	{
		public Architect() : base(ForgeId.Architect, "Architect's Table", "Room for more", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "slots", Name = "Plinths", Description = "Place one more gem on the board.", Currency = CurrencyKind.Prism, MaxLevel = 20,
				Text = "+{0} board slots", Unit = Unit.Count,
				Price = Price.List(2, 5, 9, 13, 17, 20, 23, 26, 29, 32, 36, 40, 45, 50, 57, 64, 72, 81, 90, 100), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "storage", Name = "Cabinets", Description = "Keep more spare gems.", Currency = CurrencyKind.Prism, MaxLevel = 12,
				Text = "+{0} storage", Unit = Unit.Count,
				Price = Price.List(1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 18, 22), Curve = Curve.Linear(4),
			},
			new NodeRow
			{
				Id = "rocks", Name = "Quarry", Description = "Lay one more rock to bend the path.", Currency = CurrencyKind.Prism, MaxLevel = 12,
				Text = "+{0} rocks", Unit = Unit.Count,
				Price = Price.List(2, 3, 4, 6, 8, 10, 13, 16, 20, 24, 28, 33), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "mulligan_choices", Name = "Wider Tray", Description = "One more gem to choose from after a stage.", Currency = CurrencyKind.Prism, MaxLevel = 2, UnlockRound = 38,
				Text = "+{0} gems to choose from", Unit = Unit.Count,
				Price = Price.List(8, 25), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "mulligan_rerolls", Name = "Second Look", Description = "One more reroll of the gems on offer.", Currency = CurrencyKind.Prism, MaxLevel = 2, UnlockRound = 730,
				Text = "+{0} rerolls", Unit = Unit.Count,
				Price = Price.List(12, 30), Curve = Curve.Linear(1),
			},
			new NodeRow
			{
				Id = "cornerstone", Name = "Cornerstones", Description = "Gems standing beside a rock hit harder.", Currency = CurrencyKind.Prism, MaxLevel = 20, UnlockRound = 155,
				Text = "+{0} attack beside a rock", Stat = StatType.Attack, Per = Share.BesideRock,
				Price = Price.List(3, 4), Curve = Curve.Linear(0.05, 10, 0.25),
			},
			new NodeRow
			{
				Id = "grand_design", Name = "Grand Design", Description = "The whole board works as one.", Currency = CurrencyKind.Prism, UnlockRound = 1185,
				Text = "+{0} attack", Stat = StatType.Attack,
				Price = Price.List(5, 6), Curve = Curve.Growing(0.05, 10, 1.25),
			},
			new NodeRow
			{
				Id = "sockets", Name = "Second Setting", Description = "Every gem holds one more rune.", Currency = CurrencyKind.Prism, MaxLevel = 2, UnlockRound = 1935,
				Text = "+{0} rune sockets on every gem", Unit = Unit.Count,
				Price = Price.List(40, 90), Curve = Curve.Linear(1),
			},
		};
	}
}
