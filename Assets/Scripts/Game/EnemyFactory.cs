using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Map;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>Turns an EnemyDef into a live Monster scaled to a round. OWNER: enemies agent. This first version has no behaviours.</summary>
	public static partial class EnemyFactory
	{
		static readonly Dictionary<Monster, EnemyDef> defs = new();

		/// <summary>The table row a live Monster came from, or null for one spawned some other way.</summary>
		public static EnemyDef DefOf(IEntity entity) => entity is Monster monster && defs.TryGetValue(monster, out EnemyDef def) ? def : null;

		public static Monster Spawn(EnemyDef def, int globalRound, List<Node> route)
		{
			MonsterPlan plan = ScriptableObject.CreateInstance<MonsterPlan>();
			plan.Name = def.Name;
			plan.IsBoss = def.Role == EnemyRole.Boss;
			plan.StartingHealth = Balance.HealthScale(globalRound) * (ddouble)(Balance.BaseHealth * def.Health);
			plan.StatEntries.Add(new StatEntry { Type = StatType.Speed, Value = def.Speed });
			plan.StatEntries.Add(new StatEntry { Type = StatType.Attack, Value = (double)Balance.AttackScale(globalRound) * Balance.BaseAttack * def.Attack });
			plan.StatEntries.Add(new StatEntry { Type = StatType.Reward, Value = (double)Balance.GoldScale(globalRound) * Balance.BaseGold * def.Gold });

			Monster monster = EntityManager.SpawnMonster(plan);
			defs[monster] = def;

			GameObject root = new GameObject(def.Name);
			ModelLibrary.Enemy(def.Id, root.transform);
			MonsterController controller = root.AddComponent<MonsterController>();
			controller.Init(monster);
			controller.SetPath(route);
			return monster;
		}

		/// <summary>Call when the monster is gone, so the lookup doesn't grow forever.</summary>
		public static void Forget(IEntity entity)
		{
			if (entity is Monster monster) defs.Remove(monster);
		}
	}

	/// <summary>One group inside a wave.</summary>
	public class WaveSpawn
	{
		public EnemyDef Enemy;
		public int Count = 1;
		/// <summary>Seconds between spawns, and before the first.</summary>
		public float Period = 1f, Offset;
		/// <summary>Extra modifiers on this group, by key: armoured, swift, ...</summary>
		public List<string> Affixes = new();
	}

	/// <summary>Decides who turns up. OWNER: enemies agent.</summary>
	public static partial class WaveComposer
	{
		/// <summary>The groups in one wave. The same round and wave always give the same answer, so a retry is the same fight and the balance simulator sees what the player sees.</summary>
		public static List<WaveSpawn> Compose(int globalRound, int wave)
		{
			List<WaveSpawn> groups = new();
			ComposeInto(groups, globalRound, wave);
			return groups;
		}

		static partial void ComposeInto(List<WaveSpawn> groups, int globalRound, int wave);
	}
}
