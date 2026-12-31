using System;
using System.Collections.Generic;
using System.Linq;
using Player;
using TowerDefence.Entity;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// Puts everybody's gems on the same footing: all of them level 1, no forges or runes, and the tiers brought close
	/// together. It goes by the roads the forges use in the main game, a stand-in for the Architect's Table and
	/// StatMods, so nothing else has to know.
	/// </summary>
	public class ArenaForm : IGemEnhancement
	{
		public IEnumerable<IStatMod> GetMods(IEntity entity) => entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();

		public IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			yield return new StatMod(TierFactor(gem.Def.Tier), StatType.Attack, MathOperation.Multiply);
		}

		public static double TierFactor(int tier) => Math.Pow(Balance.ArenaPerTier / Balance.PowerPerTier, tier - 1);

		/// <summary>A gem whose whole point is gold does nothing extra here.</summary>
		public static bool IsIdle(GemDef gem) => gem.Special == "bounty";

		public void Attach()
		{
			Game.Forges[ForgeId.Architect] = new Stand();
			EntityManager.RegisterEnhancementSystem(this);
		}

		public void Detach() => EntityManager.UnregisterEnhancementSystem(this);

		/// <summary>Can be read like a forge, but there's nothing to buy.</summary>
		class Stand : IForge
		{
			public ForgeId Id => ForgeId.Architect;
			public string Name => "Arena";
			public string Tagline => "";
			// The board starts from the main game's numbers, so what's given here is the difference.
			public IReadOnlyList<ForgeNode> Nodes { get; } = new[]
			{
				Node("slots", Balance.ArenaGems - Balance.StartingBoardSlots),
				Node("rocks", Balance.ArenaRocks - Balance.StartingRocks),
				Node("storage", 1000), // Every gem the player knows waits there.
			};

			static ForgeNode Node(string id, double value) => new() { Id = id, Name = id, MaxLevel = 1, Level = 1, ValueAt = _ => value, EffectAt = _ => "", CostAt = _ => 0 };

			public bool IsUnlocked(ForgeNode node) => false;
			public ddouble Cost(ForgeNode node, int levels = 1) => 0;
			public int Affordable(ForgeNode node) => 0;
			public bool Buy(ForgeNode node, int levels = 1) => false;
			public event Action Changed { add { } remove { } }
		}
	}
}
