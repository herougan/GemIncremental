using System;
using System.Collections.Generic;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace Player
{
	/// <summary>
	/// What all the upgrade systems share: a table of NodeRows, buying levels, and turning what's been
	/// bought into bonuses. A forge is mostly its table; only what a table can't say (runes, real time,
	/// one line per gem type) is code in the subclass. Foundry sits beside this file; the others are in
	/// Game/Forges, and ForgeSet holds one of each.
	///
	/// A bonus reaches a gem by one of two roads, and a row takes only one of them (see NodeRow):
	///  - GetMods: StatMods that EntityManager puts on the gem's Tower and replaces whenever anything
	///    changes, so an upgrade is felt by gems already on the field.
	///  - GetMultiplier: this forge as a node in the damage-modifier tree under Player, for bonuses that
	///    depend on who is being hit.
	/// </summary>
	public abstract class Forge : IForge, ISaveable, IGemEnhancement, IDamageModifier
	{
		/// <summary>A ForgeNode that remembers its row.</summary>
		protected class RowNode : ForgeNode
		{
			public readonly NodeRow Row;
			public RowNode(NodeRow row)
			{
				Row = row;
				row.Price.OpensAt(row.UnlockRound);
				Id = row.Id; Name = row.Name; Description = row.Description; Icon = row.Icon ?? row.Id;
				Currency = row.Currency; MaxLevel = row.MaxLevel; UnlockRound = row.UnlockRound;
				ValueAt = row.Curve.At;
				EffectAt = level => row.Show(ValueAt(level));
				MilestoneEvery = row.Curve.Every;
				MilestoneText = row.Curve.Milestone;
			}
		}

		readonly List<ForgeNode> nodes = new();
		readonly Dictionary<string, RowNode> byId = new();
		// Split once, so a hit or a refresh only walks the rows that can matter to it.
		readonly List<RowNode> statNodes = new(), hitNodes = new();

		public ForgeId Id { get; }
		public string Name { get; }
		public string Tagline { get; }
		public virtual IReadOnlyList<ForgeNode> Nodes => nodes;
		public event Action Changed;

		protected Forge(ForgeId id, string name, string tagline, IEnumerable<NodeRow> rows)
		{
			Id = id; Name = name; Tagline = tagline;
			foreach (NodeRow row in rows) nodes.Add(AddRow(row));
		}

		protected RowNode AddRow(NodeRow row)
		{
			RowNode node = new RowNode(row);
			node.CostAt = level => Priced(node, row.Price.At(level));
			byId.Add(row.Id, node);
			if (row.Stat != null) statNodes.Add(node);
			if (row.When != null) hitNodes.Add(node);
			return node;
		}

		/// <summary>Null if there's no such node.</summary>
		public virtual ForgeNode Node(string id) => byId.TryGetValue(id, out RowNode node) ? node : null;
		public double Value(string id) => Node(id)?.Value ?? 0;
		/// <summary>Every node there is, including any that Nodes leaves out to keep the screen clear.</summary>
		protected IEnumerable<ForgeNode> AllNodes => byId.Values;

		#region Buying

		protected static int BestRound => GemTD.Game.Run?.BestRound ?? 0;

		// Once bought, always open: a table edit that moves an unlock later never locks someone out.
		public virtual bool IsUnlocked(ForgeNode node) => LevelAhead(node) > 0 || (IsOpen && BestRound >= node.UnlockRound);

		public int OpensAt => Balance.ForgeOpens(Id);
		/// <summary>Same here: whoever has used it keeps it.</summary>
		public virtual bool IsOpen
		{
			get
			{
				if (BestRound >= OpensAt) return true;
				foreach (RowNode node in byId.Values) if (node.Level > 0) return true;
				return false;
			}
		}

		/// <summary>The level the next purchase starts from. Research counts what's already in its queue.</summary>
		protected virtual int LevelAhead(ForgeNode node) => node.Level;

		/// <summary>What part of its table price a node costs, for upgrades that make others cheaper.</summary>
		protected virtual double PriceFactor(ForgeNode node) => 1;

		ddouble Priced(ForgeNode node, ddouble price)
		{
			double factor = PriceFactor(node);
			if (factor == 1) return price;
			price *= (ddouble)factor;
			return Big.Log(price) < 6 ? Math.Max(1, Math.Round((double)price)) : price;
		}

		public ddouble Cost(ForgeNode node, int levels = 1) => Priced(node, ((RowNode)node).Row.Price.Sum(LevelAhead(node), levels));

		/// <summary>Levels still to buy before the cap, or a number too big to matter.</summary>
		protected int LevelsLeft(ForgeNode node) => node.MaxLevel > 0 ? Math.Max(0, node.MaxLevel - LevelAhead(node)) : 100000;

		public virtual int Affordable(ForgeNode node)
		{
			if (GemTD.Game.Wallet == null || !IsUnlocked(node)) return 0;
			ddouble money = GemTD.Game.Wallet.Get(node.Currency);
			double factor = PriceFactor(node);
			int count = ((RowNode)node).Row.Price.Affordable(LevelAhead(node), factor == 1 ? money : money * (ddouble)(1 / factor), LevelsLeft(node));
			while (count > 0 && !Big.AtLeast(money, Cost(node, count))) count--; // a rounded-up discount can be one short
			return count;
		}

		public virtual bool Buy(ForgeNode node, int levels = 1)
		{
			if (levels < 1 || levels > LevelsLeft(node) || !IsUnlocked(node)) return false;
			if (GemTD.Game.Wallet == null || !GemTD.Game.Wallet.TrySpend(node.Currency, Cost(node, levels))) return false;
			Raise(node, levels);
			return true;
		}

		/// <summary>Adds levels that are already paid for, and tells everyone.</summary>
		protected void Raise(ForgeNode node, int levels)
		{
			node.Level += levels;
			NotifyChanged();
			GameEvents.RaiseForgeBought(this, node);
		}

		/// <summary>A New Dawn: whatever Gold bought keeps only this share of its levels.</summary>
		public void Fade(double keep)
		{
			foreach (ForgeNode node in AllNodes) if (node.Currency == CurrencyKind.Gold && node.Level > 0) node.Level = (int)(node.Level * keep);
			NotifyChanged();
		}

		/// <summary>Bonuses may differ now: refresh the gems on the field, then the UI.</summary>
		protected void NotifyChanged()
		{
			EntityManager.MarkEnhancementsDirty();
			Changed?.Invoke();
		}

		#endregion Buying

		#region Bonuses

		public IEnumerable<IStatMod> GetMods(IEntity entity) =>
			entity is Tower { Gem: not null } tower ? GetMods(tower.Gem) : Array.Empty<IStatMod>();

		public virtual IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (RowNode node in statNodes)
			{
				if (node.Level == 0) continue;
				double value = node.Value * (node.Row.Per?.Invoke(gem) ?? 1);
				if (value != 0) yield return Mod(node.Row.Stat.Value, value);
			}
		}

		/// <summary>Crit chance and crit damage are fractions already, so a bonus adds to them; anything else is a percentage of what the gem has.</summary>
		protected static IStatMod Mod(StatType stat, double value) =>
			stat == StatType.CritChance || stat == StatType.CritDamage
				? new StatMod(value, stat, MathOperation.Add)
				: new StatMod(1 + value, stat, MathOperation.Multiply);

		public ddouble GetMultiplier(Damage damage) =>
			damage.Attacker is Tower { Gem: not null } tower ? HitMultiplier(tower.Gem, damage) : 1;

		protected virtual double HitMultiplier(GemInstance gem, Damage damage)
		{
			double total = 1;
			foreach (RowNode node in hitNodes)
			{
				if (node.Level > 0) total *= 1 + node.Value * node.Row.When(gem, damage);
			}
			return total;
		}

		IEnumerable<IDamageModifier> IDamageModifier.Children => Array.Empty<IDamageModifier>();

		#endregion Bonuses

		#region Lifecycle

		/// <summary>Called by ForgeSet when this forge comes into or out of play: the place to subscribe to GameEvents.</summary>
		public virtual void Listen(bool on) { }

		[Serializable]
		protected class NodeState { public string Id; public int Level; }
		[Serializable]
		protected class ForgeState { public List<NodeState> Nodes = new(); }

		public string SaveKey => "forge_" + Id.ToString().ToLowerInvariant();
		public virtual string Save() => JsonUtility.ToJson(WriteLevels(new ForgeState()));
		public virtual void Load(string json) => ReadLevels(string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<ForgeState>(json));

		protected T WriteLevels<T>(T state) where T : ForgeState
		{
			foreach (ForgeNode node in AllNodes) if (node.Level > 0) state.Nodes.Add(new NodeState { Id = node.Id, Level = node.Level });
			return state;
		}

		/// <summary>Null starts from nothing. Ids this version doesn't know are skipped, and a level past a cap that has since come down is trimmed to it.</summary>
		protected void ReadLevels(ForgeState state)
		{
			foreach (ForgeNode node in AllNodes) node.Level = 0;
			foreach (NodeState saved in state?.Nodes ?? new List<NodeState>())
			{
				ForgeNode node = Node(saved.Id);
				if (node != null) node.Level = Math.Max(0, node.MaxLevel > 0 ? Math.Min(saved.Level, node.MaxLevel) : saved.Level);
			}
			NotifyChanged();
		}

		#endregion Lifecycle
	}
}
