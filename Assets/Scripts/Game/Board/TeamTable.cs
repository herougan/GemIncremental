using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>What a team of one element does. Three make it, six double it: that's the whole rule.</summary>
	public class TeamDef
	{
		public ElementType Element;
		public string Name, Text;
		/// <summary>Everything Text says comes from here: per step of the team, 1 or 2.</summary>
		public double Value;
		/// <summary>Works on the enemies within Balance.TeamReach of any of its gems, rather than on the gems.</summary>
		public bool Around;
		public string Icon => "element_" + Element.ToString().ToLowerInvariant();
		/// <summary>In words, at one step or the other.</summary>
		public string Says(int step) => string.Format(Text, Element == ElementType.Water ? Worth(step).ToString("0.#") : Math.Round(Worth(step) * 100) + "%");
		/// <summary>Value at a step, with what the Crucible and the champion add to every team.</summary>
		public double Worth(int step) => Value * step * (1 + Game.NodeValue(ForgeId.Crucible, "teams")) * (1 + (Game.Champion?.Gem is { OnBoard: true } ? Game.NodeValue(ForgeId.Champion, "captain") : 0));
	}

	/// <summary>Gems that touch, corners included, and share an element.</summary>
	public class Team
	{
		public TeamDef Def;
		public List<GemInstance> Gems = new();
		/// <summary>0 while it's too small to do anything, then 1, then 2.</summary>
		public int Step => Gems.Count >= Balance.TeamDouble ? 2 : Gems.Count >= Balance.TeamSize ? 1 : 0;
		/// <summary>How many it takes for the next step, or 0 when there is none.</summary>
		public int Next => Step switch { 0 => Balance.TeamSize, 1 => Balance.TeamDouble, _ => 0 };
	}

	/// <summary>The eleven teams, and finding them in any set of gems. Knows nothing of the game around it, so every mode can use it.</summary>
	public static class TeamTable
	{
		public static readonly TeamDef[] All =
		{
			new() { Element = ElementType.Fire, Name = "Bonfire", Around = true, Value = 0.15, Text = "Enemies near it burn: {0} of the team's attack every second." },
			new() { Element = ElementType.Poison, Name = "Miasma", Around = true, Value = 0.12, Text = "A cloud poisons enemies near it: {0} of the team's attack every second, straight through armour." },
			new() { Element = ElementType.Ice, Name = "Cold Snap", Around = true, Value = 0.15, Text = "Enemies near it are {0} slower." },
			new() { Element = ElementType.Water, Name = "Undertow", Around = true, Value = 0.5, Text = "Every 6 seconds a wave pushes enemies near it back {0} tiles." },
			new() { Element = ElementType.Earth, Name = "Bedrock", Around = true, Value = 0.25, Text = "Enemies near it lose {0} of their armour." },
			new() { Element = ElementType.Dark, Name = "Eclipse", Around = true, Value = 0.12, Text = "Enemies near it take {0} more damage from everything." },
			new() { Element = ElementType.Gold, Name = "Treasury", Around = true, Value = 0.25, Text = "Enemies that fall near it pay {0} more Gold." },
			new() { Element = ElementType.Nature, Name = "Overgrowth", Value = 0.2, Text = "Its gems hit {0} harder." },
			new() { Element = ElementType.Electric, Name = "Live Wire", Value = 0.18, Text = "Its gems attack {0} faster." },
			new() { Element = ElementType.Light, Name = "Halo", Value = 0.1, Text = "Its gems have {0} more critical chance." },
			new() { Element = ElementType.Metal, Name = "Phalanx", Value = 0.5, Text = "Critical hits of its gems do {0} more damage." },
		};

		static readonly Dictionary<ElementType, TeamDef> byElement = All.ToDictionary(t => t.Element);
		public static TeamDef For(ElementType element) => byElement.GetValueOrDefault(element);

		public static bool Touch(Vector2Int a, Vector2Int b) => a != b && Math.Abs(a.x - b.x) <= 1 && Math.Abs(a.y - b.y) <= 1;

		/// <summary>Every team these gems make, the unfinished pairs too, largest first. A gem of two elements can be in two.</summary>
		public static List<Team> Find(IEnumerable<(GemInstance Gem, Vector2Int Tile)> standing)
		{
			List<(GemInstance Gem, Vector2Int Tile)> gems = standing.ToList();
			List<Team> teams = new();
			foreach (TeamDef def in All)
			{
				List<(GemInstance Gem, Vector2Int Tile)> left = gems.Where(g => Share.IsOf(g.Gem.Def, def.Element)).ToList();
				while (left.Count > 1)
				{
					List<(GemInstance Gem, Vector2Int Tile)> group = new() { left[^1] };
					left.RemoveAt(left.Count - 1);
					for (int i = 0; i < group.Count; i++)
					{
						for (int j = left.Count - 1; j >= 0; j--)
						{
							if (!Touch(group[i].Tile, left[j].Tile)) continue;
							group.Add(left[j]);
							left.RemoveAt(j);
						}
					}
					if (group.Count > 1) teams.Add(new Team { Def = def, Gems = group.Select(g => g.Gem).ToList() });
				}
			}
			return teams.OrderByDescending(t => t.Gems.Count).ToList();
		}
	}
}
