using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Effects;
using TowerDefence.Entity.Skills.Effects.Types.Attack;
using TowerDefence.Entity.Tower;
using TowerDefence.Projectile;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>Turns an owned GemInstance into a live Tower on the field. OWNER: gems agent. This first version only shoots bolts.</summary>
	public static partial class GemFactory
	{
		static readonly Dictionary<GemInstance, Tower> live = new();

		public static Tower TowerOf(GemInstance gem) => live.TryGetValue(gem, out Tower tower) && !tower.HasLeftField ? tower : null;

		public static Tower Create(GemInstance gem, Vector3 position)
		{
			Tower tower = new Tower(BuildPlan(gem));
			tower.Spawn();
			EntityManager.ApplyEnhancements(tower);

			GameObject root = new GameObject(gem.Def.Name);
			root.transform.position = position;
			ModelLibrary.Gem(gem.DefId, root.transform);
			root.AddComponent<TowerController>().Init(tower);
			live[gem] = tower;
			return tower;
		}

		/// <summary>Moves the gem's Tower, if it has one.</summary>
		public static void Move(GemInstance gem, Vector3 position)
		{
			Tower tower = TowerOf(gem);
			Transform place = tower != null ? EntityManager.GetTransform(tower) : null;
			if (place != null) place.position = position;
		}

		/// <summary>Takes the gem's Tower off the field; the gem itself is untouched.</summary>
		public static void Remove(GemInstance gem)
		{
			if (live.TryGetValue(gem, out Tower tower)) EntityManager.Despawn(tower);
			live.Remove(gem);
		}

		static TowerPlan BuildPlan(GemInstance gem)
		{
			GemDef def = gem.Def;
			TowerPlan plan = ScriptableObject.CreateInstance<TowerPlan>();
			plan.Name = def.Name;
			plan.Targetting = Tower.Targetting.distance;
			plan.StatEntries.Add(new StatEntry { Type = StatType.Attack, Value = (double)Balance.GemAttack(def, gem.Level) });
			plan.StatEntries.Add(new StatEntry { Type = StatType.AttackSpeed, Value = def.AttacksPerSecond });
			plan.StatEntries.Add(new StatEntry { Type = StatType.Range, Value = def.Range });

			ProjectilePlan shot = ScriptableObject.CreateInstance<ProjectilePlan>();
			shot.Speed = 9;
			shot.Size = 0.25f;
			shot.TimeToDie = 3;
			shot.Homing = true;
			shot.ProjectilePrefab = ProjectileTemplate(def.Element);

			SkillPlan attack = ScriptableObject.CreateInstance<SkillPlan>();
			attack.Name = "Shot";
			attack.Effects.Add(new Effect(new List<ITrigger>(), actions: new List<IAction> { new ProjectileAction { Plan = shot, Element = def.Element } }));
			plan.InitSkills.Add(attack);
			return plan;
		}

		static readonly Dictionary<ElementType, GameObject> projectiles = new();

		static GameObject ProjectileTemplate(ElementType element)
		{
			if (projectiles.TryGetValue(element, out GameObject template) && template != null) return template;
			template = new GameObject($"{element} shot");
			template.AddComponent<ProjectileController>();
			ModelLibrary.Projectile(element, template.transform);
			template.transform.position = new Vector3(0, -100, 0); // parked out of sight; Launch moves each copy
			Object.DontDestroyOnLoad(template);
			projectiles[element] = template;
			return template;
		}
	}
}
