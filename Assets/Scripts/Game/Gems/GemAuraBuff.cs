using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// A gem's bonus to its neighbours, as an engine Aura. Two gems of one type don't add up (the higher
	/// level counts), different types do - by adding, not multiplying, so a ring of support gems is good
	/// and not absurd. The gem giving it gets nothing from it.
	/// </summary>
	public class GemAuraBuff : Aura
	{
		readonly GemAura aura;

		GemAuraBuff(BuffPlan plan, GemAura aura, double value, IEntity caster, bool isInstance) : base(plan, caster, (float)aura.Radius, isInstance: isInstance)
		{
			this.aura = aura;
			Value = value;
		}

		public static void GiveTo(Tower tower)
		{
			GemDef def = tower.Gem.Def;
			for (int i = 0; i < def.Auras.Count; i++)
			{
				tower.ApplyBuff(new GemAuraBuff(PlanOf(def, i), def.Auras[i], ValueAt(def.Auras[i], tower.Gem.Level), tower, isInstance: false));
			}
		}

		public static double ValueAt(GemAura aura, int level) => aura.Value * Balance.AuraGrowth(level);

		/// <summary>Brings a live gem's aura up to its level, for it and everyone who has it.</summary>
		public static void Relevel(Tower tower)
		{
			foreach (IBuff buff in tower.Buffs)
			{
				if (buff is not GemAuraBuff { IsInstance: false } mine) continue;
				mine.Value = ValueAt(mine.aura, tower.Gem.Level);
				mine.RevokeAll(); // Handed out again, at the new strength, on the next propagation.
			}
		}

		protected override bool Accepts(IEntity candidate) =>
			candidate is Tower { HasLeftField: false, Gem: not null } tower && (aura.Element == ElementType.None || tower.Gem.Def.IsOf(aura.Element));

		protected override Aura CreateInstance(IEntity source) => new GemAuraBuff(Plan, aura, (double)Value, source, isInstance: true);

		/// <summary>Crit chance and crit damage are fractions already, so a bonus adds to them; anything else is a percentage of what the gem has.</summary>
		public static bool IsFlat(StatType stat) => stat == StatType.CritChance || stat == StatType.CritDamage;

		public override void ApplyPassive()
		{
			if (IsInstance) AddStatMod(new StatMod(Value, aura.Stat, IsFlat(aura.Stat) ? MathOperation.Add : MathOperation.Percent, this));
		}

		// One Plan per aura in the table: Plan identity is what makes two gems of a type count as the same aura.
		static readonly Dictionary<GemAura, BuffPlan> plans = new();

		static BuffPlan PlanOf(GemDef def, int index)
		{
			GemAura aura = def.Auras[index];
			if (plans.TryGetValue(aura, out BuffPlan plan) && plan != null) return plan;
			plan = ScriptableObject.CreateInstance<BuffPlan>();
			plan.Name = def.Name;
			plan.IsPositive = true;
			plan.IsAura = true;
			plan.AuraRange = (float)aura.Radius;
			plan.AuraTargets = AuraTargets.Towers;
			plans[aura] = plan;
			return plan;
		}
	}
}
