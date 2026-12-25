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
	/// Turns relics and Hall upgrades into bonuses, by the roads the forges use in the main game: StatMods
	/// for the gems' numbers, and forge nodes for everything the board, the inventory and the rest read by
	/// name (Game.NodeValue). The forges themselves aren't there in this mode.
	/// </summary>
	public class ExpeditionPerks : IGemEnhancement
	{
		readonly Expedition expedition;
		readonly Stand[] stands;

		public ExpeditionPerks(Expedition expedition)
		{
			this.expedition = expedition;
			stands = new[]
			{
				// The board starts from the main game's numbers, so what's given here is the difference.
				new Stand(ForgeId.Architect,
					("slots", () => Balance.ExpeditionSlots + expedition.Act + Sum(Knob.Slots) - Balance.StartingBoardSlots),
					("storage", () => Balance.ExpeditionStorage + Sum(Knob.Storage) - Balance.StartingStorageSlots),
					("rocks", () => Balance.ExpeditionRocks + Sum(Knob.Rocks) - Balance.StartingRocks)),
			};
		}

		public double Sum(Knob knob)
		{
			double total = expedition.Hall.Sum(knob);
			foreach (string id in expedition.Relics)
			{
				if (!RelicLibrary.TryGet(id, out RelicDef relic)) continue;
				foreach (RelicEffect effect in relic.Effects) if (effect.Stat == null && effect.Knob == knob) total += effect.Value;
			}
			return total;
		}

		public IEnumerable<IStatMod> GetMods(IEntity entity) => entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();

		public IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (HallRow row in ExpeditionHall.Rows)
			{
				int level = row.Stat == null ? 0 : expedition.Hall.LevelOf(row);
				if (level > 0) yield return Mod(row.Stat.Value, row.PerLevel * level);
			}
			foreach (string id in expedition.Relics)
			{
				if (!RelicLibrary.TryGet(id, out RelicDef relic)) continue;
				foreach (RelicEffect effect in relic.Effects)
				{
					if (effect.Stat == null) continue;
					double value = effect.Value * (effect.Per?.Invoke(gem) ?? 1);
					if (value != 0) yield return Mod(effect.Stat.Value, value);
				}
			}
		}

		static IStatMod Mod(StatType stat, double value) => stat == StatType.CritChance || stat == StatType.CritDamage
			? new StatMod(value, stat, MathOperation.Add)
			: new StatMod(1 + value, stat, MathOperation.Multiply);

		public void Attach()
		{
			foreach (Stand stand in stands) Game.Forges[stand.Id] = stand;
			EntityManager.RegisterEnhancementSystem(this);
			GameEvents.GemPlaced += OnGem;
			GameEvents.GemFused += OnGem;
			GameEvents.RockPlaced += OnRock;
			if (Game.Board != null) Game.Board.Changed += EntityManager.MarkEnhancementsDirty;
		}

		public void Detach()
		{
			EntityManager.UnregisterEnhancementSystem(this);
			GameEvents.GemPlaced -= OnGem;
			GameEvents.GemFused -= OnGem;
			GameEvents.RockPlaced -= OnRock;
			if (Game.Board != null) Game.Board.Changed -= EntityManager.MarkEnhancementsDirty;
		}

		static void OnGem(GemInstance gem) => EntityManager.MarkEnhancementsDirty();
		static void OnRock(UnityEngine.Vector2Int tile) => EntityManager.MarkEnhancementsDirty();

		/// <summary>Stands in for a forge: it can be read, but there's nothing to buy.</summary>
		class Stand : IForge
		{
			public ForgeId Id { get; }
			public string Name => "Expedition";
			public string Tagline => "";
			public IReadOnlyList<ForgeNode> Nodes { get; }

			public Stand(ForgeId id, params (string id, Func<double> value)[] nodes)
			{
				Id = id;
				Nodes = nodes.Select(n => new ForgeNode { Id = n.id, Name = n.id, MaxLevel = 1, Level = 1, ValueAt = _ => n.value(), EffectAt = _ => "", CostAt = _ => 0 }).ToList();
			}

			public bool IsUnlocked(ForgeNode node) => false;
			public ddouble Cost(ForgeNode node, int levels = 1) => 0;
			public int Affordable(ForgeNode node) => 0;
			public bool Buy(ForgeNode node, int levels = 1) => false;
			public event Action Changed { add { } remove { } }
		}
	}
}
