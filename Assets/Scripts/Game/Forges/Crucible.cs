using System.Collections.Generic;
using System.Linq;
using System;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// Where good gems go when there are too many of them. Melting one of tier 4 or more leaves Essence, three times as much for
	/// every tier, and Essence makes a whole element stronger for good, or every team. It turns the pile of spares a long
	/// game leaves behind into a choice.
	/// </summary>
	public class Crucible : Player.Forge, ICrucible
	{
		public Crucible() : base(ForgeId.Crucible, "The Crucible", "Melt what you don't need into what you do", Rows()) { }

		static string NodeOf(ElementType element) => "essence_" + element.ToString().ToLowerInvariant();

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "teams", Icon = "medley", Name = "Common Ground", Description = "Every gem team does more.", Currency = CurrencyKind.Essence, MaxLevel = 40,
				Text = "+{0} team effects", Price = Price.Grow(5, 1.25), Curve = Curve.Linear(0.04),
			},
			new NodeRow
			{
				Id = "flux", Icon = "essence", Name = "Better Flux", Description = "Every gem melted leaves more Essence.", Currency = CurrencyKind.Essence, MaxLevel = 30,
				Text = "+{0} Essence", Price = Price.Grow(4, 1.3), Curve = Curve.Linear(0.1),
			},
		}.Concat(TeamTable.All.Select(team => new NodeRow
		{
			Id = NodeOf(team.Element), Name = $"Essence of {team.Element}", Description = $"All {team.Element} gems hit harder, for good.", Icon = team.Icon, Currency = CurrencyKind.Essence,
			Text = $"+{{0}} {team.Element} damage", Price = Price.Grow(3, 1.35), Curve = Curve.Growing(0.15, 5, 1.5),
		}));

		public string WhyNotMelt(GemInstance gem)
		{
			if (!IsOpen) return "The Crucible isn't lit yet.";
			if (gem == null) return "Pick a gem first.";
			if (gem.Def.Tier < Balance.MeltTier) return $"Only gems of tier {Balance.MeltTier} and up leave anything behind.";
			if (gem.OnBoard) return "It's on the board. Store it first.";
			if (Game.Errands != null && Game.Errands.IsAway(gem)) return "It's out on an errand.";
			return gem.Locked ? "It's locked." : null;
		}

		public double Leaves(GemInstance gem) => Math.Round(Math.Pow(3, gem.Def.Tier - Balance.MeltTier) * (1 + Value("flux")));

		public bool Melt(GemInstance gem)
		{
			if (WhyNotMelt(gem) != null || Game.Inventory == null || Game.Wallet == null) return false;
			double essence = Leaves(gem);
			if (!Game.Inventory.Scrap(gem)) return false; // Its Dust comes as well.
			Game.Wallet.Add(CurrencyKind.Essence, essence);
			return true;
		}

		double Bonus(ElementType element) => element == ElementType.None ? 0 : Value(NodeOf(element));

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;
			double best = Math.Max(Bonus(gem.Def.Element), Bonus(gem.Def.Secondary));
			if (best > 0) yield return Mod(StatType.Attack, best);
		}

		public override void Listen(bool on)
		{
			if (on) Game.Crucible = this;
			else if (ReferenceEquals(Game.Crucible, this)) Game.Crucible = null;
		}
	}
}
