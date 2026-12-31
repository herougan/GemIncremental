using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;
using UnityEngine;

namespace GemTD
{
	/// <summary>
	/// Mastery of one gem type at a time, enjoyed by every copy. There are 256 types, so the lines are made
	/// as they're asked for and Nodes shows only what matters now: the few general nodes, then the types on
	/// the board or pinned. The rest is reached from the gem itself (MasteryOf) or by searching (Find).
	///
	/// Fusing uses up the gems a player has mastered, so Lineage hands part of a type's mastery on to
	/// whatever is made from it: early Dust is never thrown away.
	/// </summary>
	public class GemCutter : Player.Forge, IGemCutter
	{
		#region Tables

		/// <summary>Mastery levels at which a type earns its marks.</summary>
		public static readonly int[] MarkLevels = { 10, 25, 50 };

		static NodeRow MasteryRow(GemDef gem) => new NodeRow
		{
			Id = gem.Id, Name = $"{gem.Name} Mastery", Icon = gem.Id, Currency = CurrencyKind.Dust,
			Description = IsSupport(gem) ? $"Every {gem.Name} helps its neighbours more." : $"Every {gem.Name} hits harder.",
			Text = IsSupport(gem) ? $"+{{0}} {gem.Name} aura strength" : $"+{{0}} {gem.Name} attack",
			Price = Price.Grow(8 * Math.Pow(1.6, gem.Tier - 1), 1.13), Curve = Curve.Growing(0.06, 10, 1.15),
		};

		/// <summary>The first mark follows how the gem attacks.</summary>
		static readonly Dictionary<AttackShape, (StatType stat, double value, string text)> firstMark = new()
		{
			[AttackShape.Bolt] = (StatType.CritChance, 0.10, "+10% critical chance"),
			[AttackShape.Splash] = (StatType.Attack, 0.20, "+20% attack"),
			[AttackShape.Chain] = (StatType.AttackSpeed, 0.15, "+15% attack speed"),
			[AttackShape.Beam] = (StatType.CritDamage, 0.50, "+50% critical damage"),
			[AttackShape.Nova] = (StatType.Range, 0.12, "+12% range"),
			[AttackShape.Volley] = (StatType.CritChance, 0.08, "+8% critical chance"),
		};

		/// <summary>The second follows its element. Elements not listed get plain attack.</summary>
		static readonly Dictionary<ElementType, (StatType stat, double value, string text)> secondMark = new()
		{
			[ElementType.Fire] = (StatType.CritDamage, 0.50, "+50% critical damage"),
			[ElementType.Ice] = (StatType.Range, 0.12, "+12% range"),
			[ElementType.Nature] = (StatType.AttackSpeed, 0.15, "+15% attack speed"),
			[ElementType.Electric] = (StatType.AttackSpeed, 0.20, "+20% attack speed"),
			[ElementType.Dark] = (StatType.CritChance, 0.10, "+10% critical chance"),
			[ElementType.Water] = (StatType.Range, 0.12, "+12% range"),
		};
		static readonly (StatType stat, double value, string text) plainSecond = (StatType.Attack, 0.25, "+25% attack");
		static readonly (StatType stat, double value, string text) thirdMark = (StatType.Attack, 0.50, "+50% attack");

		/// <summary>A gem that never attacks has use for nothing but a stronger aura.</summary>
		static readonly double[] supportMarks = { 0.25, 0.35, 0.50 };

		static IEnumerable<NodeRow> Rows() => new[]
		{
			new NodeRow
			{
				Id = "lineage", Name = "Lineage", Description = "A gem inherits part of the best mastery among the gems it's fused from.", Currency = CurrencyKind.Dust, UnlockRound = 81, MaxLevel = 10,
				Text = "{0} of an ingredient's mastery",
				Price = Price.Elites(12, 1.7), Curve = Curve.Linear(0.05),
			},
			new NodeRow
			{
				Id = "twin_cut", Name = "Twin Cut", Description = "Copies of the same gem on the board strengthen each other.", Currency = CurrencyKind.Dust, UnlockRound = 760, MaxLevel = 40,
				Text = "+{0} attack for each other copy", Stat = StatType.Attack, Per = Share.PerTwin,
				Price = Price.Elites(25, 1.2), Curve = Curve.Linear(0.01),
			},
			new NodeRow
			{
				Id = "fine_tools", Name = "Fine Tools", Description = "Mastery costs less.", Currency = CurrencyKind.Dust, UnlockRound = 2165, MaxLevel = 25,
				Text = "-{0} mastery cost",
				Price = Price.Elites(40, 1.3), Curve = Curve.Linear(0.02),
			},
			new NodeRow
			{
				Id = "grand_cut", Name = "Grand Cut", Description = "Gems whose type has all three marks hit harder.", Currency = CurrencyKind.Dust, UnlockRound = 3765,
				Text = "+{0} attack for fully marked gems", Stat = StatType.Attack, Per = gem => Game.GemCutter?.Rank(gem.DefId) >= MarkLevels.Length ? 1 : 0,
				Price = Price.Elites(60, 1.18), Curve = Curve.Linear(0.05, 10, 0.25),
			},
			new NodeRow
			{
				Id = "signature", Name = "Signature", Description = "Every mark a gem's type has earned makes it hit harder.", Currency = CurrencyKind.Dust, UnlockRound = 3945,
				Text = "+{0} attack for each mark", Stat = StatType.Attack, Per = gem => Game.GemCutter?.Rank(gem.DefId) ?? 0,
				Price = Price.Elites(60, 1.18), Curve = Curve.Linear(0.03, 10, 0.1),
			},
		};

		#endregion Tables

		readonly HashSet<string> pinned = new();

		public GemCutter() : base(ForgeId.GemCutter, "Gem Cutter", "Master one gem at a time", Rows()) { }

		#region Finding a type

		public ForgeNode MasteryOf(string gemId)
		{
			ForgeNode node = base.Node(gemId);
			return node ?? (GemLibrary.TryGet(gemId, out GemDef gem) ? AddRow(MasteryRow(gem)) : null);
		}

		public override ForgeNode Node(string id) => MasteryOf(id);

		static bool IsMastery(ForgeNode node) => GemLibrary.TryGet(node.Id, out _);
		static HashSet<string> TypesOnBoard() => new((Game.Inventory?.OnBoard ?? Array.Empty<GemInstance>()).Select(gem => gem.DefId));

		public override IReadOnlyList<ForgeNode> Nodes
		{
			get
			{
				HashSet<string> shown = TypesOnBoard();
				shown.UnionWith(pinned);
				return base.Nodes.Concat(Sorted(shown)).ToList();
			}
		}

		public IReadOnlyList<ForgeNode> Find(string text = null, ElementType element = ElementType.None, int tier = 0) => Sorted(GemLibrary.All
			.Where(gem => Game.Inventory != null && Game.Inventory.HasDiscovered(gem.Id))
			.Where(gem => tier == 0 || gem.Tier == tier)
			.Where(gem => element == ElementType.None || Share.IsOf(gem, element))
			.Where(gem => string.IsNullOrWhiteSpace(text) || gem.Name.IndexOf(text.Trim(), StringComparison.OrdinalIgnoreCase) >= 0)
			.Select(gem => gem.Id));

		List<ForgeNode> Sorted(IEnumerable<string> gemIds)
		{
			HashSet<string> onBoard = TypesOnBoard();
			return gemIds.Where(id => GemLibrary.TryGet(id, out _)).Select(MasteryOf)
				.OrderByDescending(node => onBoard.Contains(node.Id)).ThenByDescending(node => node.Level)
				.ThenByDescending(node => GemLibrary.Get(node.Id).Tier).ThenBy(node => node.Name, StringComparer.Ordinal).ToList();
		}

		public bool IsPinned(string gemId) => pinned.Contains(gemId);

		public void Pin(string gemId, bool pin)
		{
			if (pin ? pinned.Add(gemId) : pinned.Remove(gemId)) NotifyChanged();
		}

		#endregion Finding a type

		#region Mastery

		public override bool IsUnlocked(ForgeNode node) =>
			IsMastery(node) ? node.Level > 0 || IsOpen && (Game.Inventory?.HasDiscovered(node.Id) ?? false) : base.IsUnlocked(node);

		protected override double PriceFactor(ForgeNode node) => IsMastery(node) ? 1 - Value("fine_tools") : 1;

		public int Rank(string gemId)
		{
			int level = base.Node(gemId)?.Level ?? 0;
			return MarkLevels.Count(mark => level >= mark);
		}

		static bool IsSupport(GemDef gem) => gem.Shape == AttackShape.Support;

		static (StatType stat, double value, string text) Mark(GemDef gem, int index)
		{
			switch (index)
			{
				case 0: return firstMark[gem.Shape];
				case 1: return secondMark.TryGetValue(gem.Element, out var mark) ? mark : plainSecond;
				default: return thirdMark;
			}
		}

		public IReadOnlyList<string> Marks(string gemId)
		{
			if (!GemLibrary.TryGet(gemId, out GemDef gem)) return Array.Empty<string>();
			string[] marks = new string[MarkLevels.Length];
			for (int i = 0; i < marks.Length; i++) marks[i] = IsSupport(gem) ? $"+{Units.Show(Unit.Percent, supportMarks[i])} aura strength" : Mark(gem, i).text;
			return marks;
		}

		/// <summary>What mastery is worth to one gem type: its own, plus Lineage's part of the best of its ingredients.</summary>
		public double Bonus(GemDef gem)
		{
			double own = base.Node(gem.Id)?.Value ?? 0;
			double handedOn = Value("lineage");
			if (handedOn <= 0 || gem.Recipe.Length == 0) return own;
			double best = 0;
			for (int i = 0; i < gem.Recipe.Length; i++)
			{
				if (Array.IndexOf(gem.Recipe, gem.Recipe[i]) < i) continue; // a second copy of an ingredient has nothing new to say
				if (GemLibrary.TryGet(gem.Recipe[i], out GemDef parent)) best = Math.Max(best, Bonus(parent));
			}
			return own + handedOn * best;
		}

		public override IEnumerable<IStatMod> GetMods(GemInstance gem)
		{
			foreach (IStatMod mod in base.GetMods(gem)) yield return mod;

			if (!IsSupport(gem.Def))
			{
				double bonus = Bonus(gem.Def);
				if (bonus > 0) yield return Mod(StatType.Attack, bonus);
				int rank = Rank(gem.DefId);
				for (int i = 0; i < rank; i++)
				{
					var mark = Mark(gem.Def, i);
					yield return Mod(mark.stat, mark.value);
				}
			}
			foreach (IStatMod mod in FromSupports(gem)) yield return mod;
		}

		/// <summary>How much stronger mastery makes a support gem's aura, as a fraction.</summary>
		public double AuraBonus(GemDef gem)
		{
			double total = Bonus(gem);
			for (int i = Rank(gem.Id) - 1; i >= 0; i--) total += supportMarks[i];
			return total;
		}

		/// <summary>
		/// Mastery of a support gem is felt by its neighbours: what it adds to each aura goes straight to the
		/// gems that aura reaches. Like the auras themselves, two of the same type don't add up.
		/// </summary>
		IEnumerable<IStatMod> FromSupports(GemInstance gem)
		{
			if (!gem.OnBoard || Game.Inventory == null) yield break;
			HashSet<string> counted = new();
			foreach (GemInstance support in Game.Inventory.OnBoard)
			{
				if (support == gem || !IsSupport(support.Def)) continue;
				double stronger = AuraBonus(support.Def);
				if (stronger <= 0) continue;
				double away = Math.Sqrt((support.X - gem.X) * (support.X - gem.X) + (support.Y - gem.Y) * (support.Y - gem.Y));
				bool reached = false;
				foreach (GemAura aura in support.Def.Auras)
				{
					if (away > aura.Radius || (aura.Element != ElementType.None && !Share.IsOf(gem.Def, aura.Element)) || counted.Contains(support.DefId)) continue;
					reached = true;
					yield return Mod(aura.Stat, aura.Value * stronger);
				}
				if (reached) counted.Add(support.DefId);
			}
		}

		#endregion Mastery

		#region Saving

		[Serializable]
		class CutterState : ForgeState { public List<string> Pinned = new(); }

		public override string Save() => JsonUtility.ToJson(WriteLevels(new CutterState { Pinned = pinned.ToList() }));

		public override void Load(string json)
		{
			CutterState state = string.IsNullOrEmpty(json) ? new CutterState() : JsonUtility.FromJson<CutterState>(json);
			pinned.Clear();
			pinned.UnionWith(state.Pinned.Where(id => GemLibrary.TryGet(id, out _)));
			ReadLevels(state);
		}

		#endregion Saving
	}
}
