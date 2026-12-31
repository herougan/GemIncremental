using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The end of the road, and what's after it: walk back to the very first round of your own free will, for Light that no
	/// other way brings. Gold, gem levels and what Gold bought are left behind; gems, and everything paid for with anything
	/// else, come along. Rounds already won are passed over in a second each, so the way back takes minutes.
	/// </summary>
	public class Dawn : Player.Forge, IDawn
	{
		public int Dawns { get; private set; }
		int last;

		public Dawn() : base(ForgeId.Dawn, "New Dawn", "Begin again, but brighter", Rows()) { }

		static IEnumerable<NodeRow> Rows()
		{
			NodeRow Row(string id, string name, string description, string text, Price price, Curve curve, int most = 0, string icon = null) =>
				new() { Id = id, Name = name, Description = description, Text = text, Currency = CurrencyKind.Light, Price = price, Curve = curve, MaxLevel = most, Icon = icon };
			NodeRow first = Row("dawn_first", "First Light", "Every gem hits harder, for good.", "+{0} attack", Price.Grow(3, 1.35), Curve.Growing(1, 5, 2), icon: "dawnlight");
			first.Stat = StatType.Attack;
			return new[]
			{
				first,
				Row("dawn_gold", "Golden Hour", "Everything that falls pays more Gold.", "+{0} Gold", Price.Grow(2, 1.35), Curve.Growing(0.5, 5, 2), icon: "gold"),
				Row("dawn_keep", "Long Shadow", "Gems and Gold upgrades keep part of their levels through a dawn.", "{0} of levels kept", Price.Grow(3, 1.5), Curve.Linear(0.08), 10, "vigil"),
				Row("dawn_legend", "Old Songs", "Your champion learns faster.", "+{0} learned", Price.Grow(3, 1.4), Curve.Linear(0.5), 10, "forge_champion"),
			};
		}

		/// <summary>The furthest round it takes for the next one.</summary>
		public int NextAt => Dawns == 0 ? OpensAt : last + Balance.DawnEvery;
		public bool CanRise => IsOpen && Game.Run != null && BestRound >= NextAt;
		public double Brings => Balance.DawnLight + Math.Max(0, BestRound - NextAt) / Balance.DawnRounds;

		public bool Rise()
		{
			if (!CanRise || Game.Wallet == null) return false;
			double light = Brings, keep = Value("dawn_keep");
			last = BestRound;
			Dawns++;
			Game.Wallet.TrySpend(CurrencyKind.Gold, Game.Wallet.Get(CurrencyKind.Gold));
			foreach (GemInstance gem in Game.Inventory?.All ?? Array.Empty<GemInstance>())
			{
				gem.Level = Math.Max(1, (int)(gem.Level * keep));
				GemFactory.ApplyLevel(gem);
			}
			foreach (Player.Forge forge in Game.Forges.Values.OfType<Player.Forge>()) forge.Fade(keep);
			Game.Wallet.Add(CurrencyKind.Light, light);
			Game.Run.StartOver();
			NotifyChanged();
			return true;
		}

		public override bool IsOpen => Dawns > 0 || base.IsOpen;

		public override void Listen(bool on)
		{
			if (on) Game.Dawn = this;
			else if (ReferenceEquals(Game.Dawn, this)) Game.Dawn = null;
		}

		[Serializable]
		class DawnState : ForgeState { public int Dawns, Last; }

		public override string Save() => JsonUtility.ToJson(WriteLevels(new DawnState { Dawns = Dawns, Last = last }));

		public override void Load(string json)
		{
			DawnState state = string.IsNullOrEmpty(json) ? new DawnState() : JsonUtility.FromJson<DawnState>(json) ?? new DawnState();
			Dawns = Math.Max(0, state.Dawns);
			last = Math.Max(0, state.Last);
			ReadLevels(state);
		}
	}
}
