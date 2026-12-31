using System;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>Raising one gem with Gold, and what a gem's numbers come to with everything counted.</summary>
	public class GemLevels : IGemLevels, ISaveable
	{
		#region Levels

		public int MaxLevel(GemInstance gem) => Game.Expedition != null ? Balance.ExpeditionLevelCap(Game.Expedition.Depth) + (int)Game.Expedition.Perks.Sum(Knob.LevelCap) : Balance.GemLevelCap(gem.Def.Tier, Game.Run?.BestRound ?? 0);

		/// <summary>A geometric series, summed in one go, so asking for a hundred levels costs no more than asking for one.</summary>
		public ddouble Cost(GemInstance gem, int levels = 1)
		{
			if (levels <= 0) return 0;
			ddouble next = Balance.GemLevelCost(gem.Def, gem.Level);
			return Whole(levels == 1 ? next : next * Series(levels));
		}

		/// <summary>1 + r + r^2 + ... for so many terms.</summary>
		static ddouble Series(int terms)
		{
			double growth = Balance.GemLevelCostGrowth;
			return (new ddouble(1, terms * Math.Log10(growth)) - 1) * (ddouble)(1 / (growth - 1));
		}

		/// <summary>Rounded up while the number is one a player reads digit by digit.</summary>
		static ddouble Whole(ddouble cost) => cost < 1e9 ? Math.Ceiling((double)cost - 1e-6) : cost;

		public int Affordable(GemInstance gem)
		{
			int room = MaxLevel(gem) - gem.Level;
			if (room <= 0 || Game.Wallet == null) return 0;
			ddouble gold = Game.Wallet.Get(CurrencyKind.Gold);
			if (gold < Cost(gem)) return 0;

			// gold = next * (r^n - 1) / (r - 1), solved for n; rounding can put it one off, hence the looks to either side.
			double growth = Balance.GemLevelCostGrowth;
			double ratio = LogOf(gold) - LogOf(Balance.GemLevelCost(gem.Def, gem.Level)) + Math.Log10(growth - 1);
			double power = ratio > 15 ? ratio : Math.Log10(1 + Math.Pow(10, ratio));
			int levels = (int)Math.Clamp(power / Math.Log10(growth), 1, room);
			while (levels < room && Cost(gem, levels + 1) <= gold) levels++;
			while (levels > 1 && Cost(gem, levels) > gold) levels--;
			return levels;
		}

		static double LogOf(ddouble value) => value.Mantissa <= 0 ? double.NegativeInfinity : Math.Log10(value.Mantissa) + value.Exponent;

		public bool LevelUp(GemInstance gem, int levels = 1)
		{
			if (gem == null || levels <= 0 || gem.Level + levels > MaxLevel(gem)) return false;
			if (Game.Wallet == null || !Game.Wallet.TrySpend(CurrencyKind.Gold, Cost(gem, levels))) return false;
			gem.Level += levels;
			bought += levels;
			GemFactory.ApplyLevel(gem);
			GameEvents.RaiseGemLevelled(gem);
			return true;
		}

		#endregion Levels

		#region Numbers

		/// <summary>On the board this is the live Tower's own number, auras and passing effects included. In storage it's what the gem would have standing alone.</summary>
		public ddouble Stat(GemInstance gem, StatType stat) => TowerFor(gem).GetStat(stat);

		static Tower TowerFor(GemInstance gem) => GemFactory.TowerOf(gem) ?? GemFactory.Sketch(gem);

		/// <summary>
		/// What it does to one tough enemy a second, once it has been at it for a while: hits, crits, its own
		/// burn, poison and curse, its special on average, and every bonus that doesn't depend on who is hit. Armour,
		/// weaknesses and the rest of a crowd aren't in it. 0 for a gem that never attacks.
		/// </summary>
		public ddouble DamagePerSecond(GemInstance gem)
		{
			GemDef def = gem.Def;
			if (!def.Shoots) return 0;
			Tower tower = TowerFor(gem);

			double speed = (double)tower.GetStat(StatType.AttackSpeed);
			double crit = 1 + Math.Clamp((double)tower.GetStat(StatType.CritChance), 0, 1) * ((double)tower.GetStat(StatType.CritDamage) - 1);
			GemSpecial special = tower.Weapon is GemWeapon weapon ? weapon.Special : GemSpecials.Create(def);
			double attacks = crit * (speed * (special?.Usually ?? 1) + Lasting(def, speed) * (special?.UsuallyPerDose ?? 1)) + (special?.Besides ?? 0);

			Damage sample = new Damage(StatType.Health, tower.GetStat(StatType.Attack), tower);
			sample.SetElement(def.Element);
			if (def.IsMagic) sample.AddTag(TowerDefence.Entity.Tag.Magic);
			return DamageCalculator.Calculate(sample) * (ddouble)(attacks * OwnCurse(def, speed));
		}

		/// <summary>A gem that curses hurts its target more itself, once the curse is on.</summary>
		static double OwnCurse(GemDef def, double speed)
		{
			double most = 1;
			foreach (OnHit hit in def.OnHits)
			{
				if (hit.Status == StatusType.Curse) most = Math.Max(most, 1 + hit.Value * Math.Min(1, speed * hit.Chance * hit.Seconds));
			}
			return most;
		}

		/// <summary>Burn and poison a second at steady fire, in hits.</summary>
		static double Lasting(GemDef def, double speed)
		{
			double total = 0;
			foreach (OnHit hit in def.OnHits)
			{
				if (!StatusBlock.IsDamage(hit.Status)) continue;
				// How many of its doses are on the enemy at a time: burn never more than one, poison up to its stacks.
				double doses = speed * hit.Chance * hit.Seconds;
				if (hit.Status == StatusType.Poison)
				{
					// Stacks stay for as long as new doses keep coming, so it's full or it's nowhere near.
					total += hit.Value * (doses >= 1 ? Balance.PoisonStacks : doses);
				}
				else total += hit.Value * Math.Min(1, doses);
			}
			return total;
		}

		#endregion Numbers

		#region Save

		// Levels are saved with the gems. This is only the count of them, for goals.
		[Serializable]
		class Saved { public long Bought; }

		long bought;
		/// <summary>Levels bought ever, over all gems.</summary>
		public long Bought => bought;

		public string SaveKey => "gem_levels";
		public string Save() => JsonUtility.ToJson(new Saved { Bought = bought });
		public void Load(string json) => bought = string.IsNullOrEmpty(json) ? 0 : JsonUtility.FromJson<Saved>(json)?.Bought ?? 0;

		#endregion Save
	}
}
