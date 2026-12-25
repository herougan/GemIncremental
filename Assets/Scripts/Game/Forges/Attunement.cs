using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// Player-wide damage by element: all Fire gems, all Ice gems, and so on. A gem of two elements uses
	/// whichever is stronger, so a mixed gem is never a worse home for an upgrade than a pure one, and never
	/// counts twice.
	/// </summary>
	public class Attunement : Player.Forge
	{
		/// <summary>Every element a gem can have, and the round it opens at: about when its first gems can be fused. The row is the same for all, so a late one catches up in minutes.</summary>
		static readonly (ElementType element, string name, int round)[] elements =
		{
			(ElementType.Fire, "Ember", 0), (ElementType.Ice, "Frost", 0), (ElementType.Nature, "Bloom", 0), (ElementType.Electric, "Storm", 0), (ElementType.Dark, "Dusk", 0),
			(ElementType.Water, "Tide", 72), (ElementType.Earth, "Stone", 124), (ElementType.Metal, "Anvil", 195), (ElementType.Light, "Dawn", 275), (ElementType.Poison, "Venom", 500), (ElementType.Gold, "Midas", 640),
		};

		public Attunement() : base(ForgeId.Attunement, "Attunement Altar", "Raise a whole element at once", Rows()) { }

		public static string NodeOf(ElementType element) => element.ToString().ToLowerInvariant();

		static IEnumerable<NodeRow> Rows() => elements.Select(e => new NodeRow
		{
			Id = NodeOf(e.element), Name = $"{e.name} Attunement", Description = $"All {e.element} gems hit harder.",
			Text = $"+{{0}} {e.element} damage", UnlockRound = e.round,
			Price = Price.Grow(8, 1.3), Curve = Curve.Growing(0.05, 25, 1.1),
		}).Concat(new[]
		{
			new NodeRow
			{
				Id = "harmony", Name = "Harmony", Description = "Every element rises together.", UnlockRound = 230,
				Text = "+{0} damage of every element", Stat = StatType.Attack,
				Price = Price.Rounds(10, 1.4), Curve = Curve.Growing(0.02, 10, 1.4),
			},
			new NodeRow
			{
				Id = "duality", Name = "Duality", Description = "Gems of two elements hit harder.", Currency = CurrencyKind.Dust, UnlockRound = 1100,
				Text = "+{0} attack for two-element gems", Stat = StatType.Attack, Per = Share.HasTwoElements,
				Price = Price.Elites(25, 1.18), Curve = Curve.Linear(0.03, 10, 0.1),
			},
			new NodeRow
			{
				Id = "weakness", Name = "Raw Nerve", Description = "Hitting an enemy with the element it fears hurts even more.", Currency = CurrencyKind.Dust, UnlockRound = 2450,
				Text = "+{0} damage to an enemy weak to the element", When = Share.HitsWeakness,
				Price = Price.Elites(30, 1.18), Curve = Curve.Linear(0.05, 10, 0.2),
			},
		});

		/// <summary>The bonus to every gem of this element, as a fraction.</summary>
		public double Bonus(ElementType element) => element == ElementType.None ? 0 : Value(NodeOf(element));

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;
			double best = Math.Max(Bonus(gem.Def.Element), Bonus(gem.Def.Secondary));
			if (best > 0) yield return Mod(StatType.Attack, best);
		}
	}
}
