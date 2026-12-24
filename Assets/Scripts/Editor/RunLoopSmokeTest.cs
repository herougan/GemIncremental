#if UNITY_EDITOR
using System.Collections.Generic;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Tower;
using TowerDefence.Stages;
using TowerDefence.Stats;
using UnityEditor;
using UnityEngine;
using Util.Game;
using Util.Maths;
using PlayerModel = Player.Player;

namespace TowerDefence.Editor
{
	/// <summary>
	/// The rules a run depends on, with no scene/Play Mode - same shape as EntityEventChainSmokeTest:
	/// ddouble arithmetic (zero and negatives included, which used to be NaN), dying exactly once, losing
	/// Lives, and which Towers a field fusion consumes and what it carries over.
	/// </summary>
	public static class RunLoopSmokeTest
	{
		[MenuItem("Tools/TowerDefence/Run Loop Smoke Test")]
		public static void Run()
		{
			bool pass = true;
			pass &= Check("ddouble", TestDdouble());
			pass &= Check("Stat defaults", TestStatDefaults());
			pass &= Check("Death", TestDeath());
			pass &= Check("Lives", TestLives());
			pass &= Check("Fusion", TestFusion());

			Debug.Log(pass ? "[RunLoopSmokeTest] ALL SECTIONS PASSED" : "[RunLoopSmokeTest] AT LEAST ONE SECTION FAILED - see above");
		}

		static bool Check(string section, bool pass)
		{
			Debug.Log($"[RunLoopSmokeTest] {section} -> {(pass ? "PASS" : "FAIL")}");
			return pass;
		}

		static bool Near(ddouble actual, double expected) => System.Math.Abs((double)actual - expected) < 1e-6 * System.Math.Max(1, System.Math.Abs(expected));

		static bool TestDdouble()
		{
			ddouble ten = 10, zero = 0, negative = -2.5;
			ddouble huge = new ddouble(1, 400); // Far past double's own range - equality must still work.
			return Near(zero, 0) && Near(negative, -2.5) && Near(ten + ten, 20) && Near(ten - 30, -20) && Near(ten + negative, 7.5)
				&& Near(ten * negative, -25) && Near(ten / 4, 2.5) && Near(zero * ten, 0) && Near(ten - ten, 0)
				&& ten + ten == 20 && ten - ten == 0 && ten != negative && huge == new ddouble(10, 399) && huge != new ddouble(2, 400);
		}

		static bool TestStatDefaults()
		{
			Tower tower = MakeTower(MakePlan("Plain"));
			return Near(tower.GetStat(StatType.Accuracy), 100) && Near(tower.GetStat(StatType.Range), 0);
		}

		static bool TestDeath()
		{
			MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
			plan.StartingHealth = 10;
			Monster monster = EntityManager.SpawnMonster(plan);
			Tower tower = MakeTower(MakePlan("Killer"));

			int deaths = 0;
			void CountDeath(TriggerContext ctx) => deaths++;
			monster.SubscribeEvent(TriggerType.OnDeath, CountDeath);

			monster.ApplyDamage(new Damage(StatType.Health, 4, tower));
			bool survivedFirst = deaths == 0 && Near(monster.StatBlock.Health.Current, 6);
			monster.ApplyDamage(new Damage(StatType.Health, 50, tower)); // Overkill
			monster.ApplyDamage(new Damage(StatType.Health, 50, tower)); // Same frame, already dead
			return survivedFirst && deaths == 1 && monster.HasLeftField;
		}

		static bool TestLives()
		{
			RunState run = new RunState(3);
			bool first = run.LoseLives(1), ending = run.LoseLives(5), after = run.LoseLives(1);
			return !first && ending && !after && run.Lives == 0 && run.IsOver;
		}

		static bool TestFusion()
		{
			TowerPlan a = MakePlan("A"), b = MakePlan("B"), result = MakePlan("Result");
			result.ingredients.AddRange(new[] { a, a, b });

			Tower upgraded = MakeTower(a), plain = MakeTower(a), clicked = MakeTower(a);
			PlayerModel player = new PlayerModel();
			player.Gold.Add(1000);
			TowerUpgradeUtil.PurchaseStat(upgraded, StatType.Range, player);
			TowerUpgradeUtil.PurchaseStat(clicked, StatType.Range, player);
			TowerUpgradeUtil.PurchaseStat(clicked, StatType.Range, player);

			// B from the hand, both As from the field: the clicked one, plus the least-upgraded other.
			List<Tower> field = new() { upgraded, plain, clicked };
			List<FusionMatch> matches = FusionUtil.FindCombinables(new List<TowerPlan> { b }, field, new[] { a, b, result });
			if (matches.Count != 1 || matches[0].FromField.Count != 2) return false;

			List<Tower> consumed = FusionUtil.ChooseFieldTowers(matches[0], clicked);
			bool choseRight = consumed != null && consumed.Count == 2 && consumed[0] == clicked && consumed[1] == plain;

			Tower fused = MakeTower(result);
			TowerUpgradeUtil.TransferUpgrades(upgraded, fused);
			TowerUpgradeUtil.TransferUpgrades(clicked, fused);
			bool carriedOver = Near(fused.GetStat(StatType.Range), 1.5) && TowerUpgradeUtil.GetTotalPurchases(fused) == 3;

			plain.LeaveField();
			upgraded.LeaveField();
			bool refusesMissing = FusionUtil.ChooseFieldTowers(matches[0], clicked) == null;
			return choseRight && carriedOver && refusesMissing;
		}

		static TowerPlan MakePlan(string name)
		{
			TowerPlan plan = ScriptableObject.CreateInstance<TowerPlan>();
			plan.Name = name;
			return plan;
		}

		static Tower MakeTower(TowerPlan plan)
		{
			Tower tower = new Tower(plan);
			tower.Spawn();
			return tower;
		}
	}
}
#endif
