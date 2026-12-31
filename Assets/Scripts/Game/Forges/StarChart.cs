using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// The collection, written in the sky. Every kind of gem ever found is a star in its element's constellation, brighter the
	/// higher its tier, and a constellation makes all gems of its element stronger. The one the player has chosen to follow
	/// counts double. Nothing here is bought with Gold: it's what finding things is for.
	/// </summary>
	public class StarChart : Player.Forge, IStarChart
	{
		static readonly Dictionary<ElementType, string> names = new()
		{
			[ElementType.Fire] = "The Phoenix", [ElementType.Ice] = "The White Bear", [ElementType.Nature] = "The Great Oak", [ElementType.Electric] = "The Eel", [ElementType.Dark] = "The Raven",
			[ElementType.Light] = "The Lantern", [ElementType.Earth] = "The Tortoise", [ElementType.Water] = "The Whale", [ElementType.Metal] = "The Anvil", [ElementType.Poison] = "The Serpent", [ElementType.Gold] = "The Crown",
		};

		readonly List<ElementType> followed = new();
		public IReadOnlyList<Constellation> All { get; private set; }
		public IReadOnlyList<ElementType> Followed => followed;
		public int Signs => 1 + (int)Value("star_signs");

		public StarChart() : base(ForgeId.StarChart, "Star Chart", "Every gem you find is a star", Rows()) { }

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "star_telescope", Icon = "range", Name = "Telescope", Description = "Every star shines a little brighter.", Currency = CurrencyKind.Dust,
				Text = "+{0} from every star", Price = Price.Elites(20, 1.2), Curve = Curve.Linear(0.04, 10, 0.1),
			},
			new NodeRow
			{
				Id = "star_figures", Name = "Fine Lines", Description = $"Every {Balance.StarsInFigure} stars of a constellation make a figure, and figures multiply.", Currency = CurrencyKind.Dust, MaxLevel = 15,
				Text = "x{0} more for every figure", Icon = "chorus", Price = Price.Elites(120, 1.6), Curve = Curve.Linear(0.01),
			},
			new NodeRow
			{
				Id = "star_twins", Name = "Two Skies", Description = "A gem of two elements stands under both constellations, not just the better one.", Currency = CurrencyKind.Dust, MaxLevel = 10,
				Text = "{0} of the other one too", Icon = "duality", Price = Price.Elites(200, 1.7), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "star_signs", Icon = "starlight", Name = "Rising Sign", Description = "Follow one more constellation.", Currency = CurrencyKind.Prism, MaxLevel = 2,
				Text = "+{0} to follow", Unit = Unit.Count, Price = Price.List(15, 40), Curve = Curve.Linear(1),
			},
		};

		int counted = -1;

		/// <summary>Counted again whenever something new has been found.</summary>
		void Count()
		{
			int found = Game.Inventory?.DiscoveredCount ?? 0;
			if (All != null && found == counted) return;
			counted = found;
			All = GemLibrary.All.GroupBy(g => g.Element).Where(g => names.ContainsKey(g.Key)).Select(g => new Constellation
			{
				Element = g.Key, Name = names[g.Key], Gems = g.OrderBy(d => d.Tier).ThenBy(d => d.Name).ToList(),
				Lit = g.Where(d => Game.Inventory?.HasDiscovered(d.Id) ?? false).Select(d => d.Id).ToHashSet(),
				Light = g.Where(d => Game.Inventory?.HasDiscovered(d.Id) ?? false).Sum(d => d.Tier),
			}).OrderByDescending(c => c.Gems.Count).ToList();
		}

		public IReadOnlyList<Constellation> Sky { get { Count(); return All; } }

		/// <summary>What a constellation gives every gem of its element, as a share.</summary>
		public double Worth(ElementType element)
		{
			if (!IsOpen) return 0;
			Constellation it = Sky.FirstOrDefault(c => c.Element == element);
			if (it == null || it.Lit.Count == 0) return 0;
			double worth = (1 + it.Light * Balance.StarLight * (1 + Value("star_telescope"))) * Math.Pow(Balance.StarFigure + Value("star_figures"), it.Lit.Count / Balance.StarsInFigure) - 1;
			return followed.Contains(element) ? worth * 2 : worth;
		}

		public bool Follow(ElementType element)
		{
			if (!IsOpen || followed.Contains(element) || !names.ContainsKey(element)) return false;
			followed.Add(element);
			while (followed.Count > Signs) followed.RemoveAt(0);
			NotifyChanged();
			return true;
		}

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;
			double one = Worth(gem.Def.Element), two = gem.Def.Secondary == gem.Def.Element ? 0 : Worth(gem.Def.Secondary);
			double best = Math.Max(one, two) + Math.Min(one, two) * Value("star_twins");
			if (best > 0) yield return Mod(StatType.Attack, best);
		}

		public override void Listen(bool on)
		{
			if (on) Game.StarChart = this;
			else if (ReferenceEquals(Game.StarChart, this)) Game.StarChart = null;
		}

		[Serializable]
		class ChartState : ForgeState { public List<string> Followed = new(); }

		public override string Save() => JsonUtility.ToJson(WriteLevels(new ChartState { Followed = followed.Select(f => f.ToString()).ToList() }));

		public override void Load(string json)
		{
			ChartState state = string.IsNullOrEmpty(json) ? new ChartState() : JsonUtility.FromJson<ChartState>(json) ?? new ChartState();
			followed.Clear();
			counted = -1;
			foreach (string name in state.Followed ?? new()) if (Enum.TryParse(name, out ElementType element) && names.ContainsKey(element)) followed.Add(element);
			ReadLevels(state);
		}
	}
}
