using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Projectile;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>Turns an owned GemInstance into a live Tower on the field, and keeps the two in step.</summary>
	public static partial class GemFactory
	{
		static readonly Dictionary<GemInstance, Tower> live = new();

		/// <summary>Null if the gem isn't on the field - including when its scene was unloaded under it, which nothing announces.</summary>
		public static Tower TowerOf(GemInstance gem) =>
			gem != null && live.TryGetValue(gem, out Tower tower) && !tower.HasLeftField && EntityManager.GetTransform(tower) != null ? tower : null;
		public static GemInstance GemOf(IEntity entity) => (entity as Tower)?.Gem;

		public static Tower Create(GemInstance gem, Vector3 position)
		{
			Remove(gem);
			Tower tower = Build(gem);
			GemWeapon weapon = new GemWeapon(tower, ShotOf(gem.Def));
			tower.Weapon = weapon;
			tower.Spawn();
			EntityManager.ApplyEnhancements(tower);

			GameObject root = new GameObject(gem.Def.Name);
			root.transform.position = position;
			weapon.Body = root.AddComponent<GemBody>();
			weapon.Body.Init(ModelLibrary.Gem(gem.DefId, root.transform).transform);
			ModelLibrary.GemPlace(gem.DefId, root.transform);
			root.AddComponent<TowerController>().Init(tower);
			live[gem] = tower;

			GemAuraBuff.GiveTo(tower);
			AuraPropagationService.PropagateNow(); // Not left to the next tick: there may be none for a while, if the game is frozen.
			return tower;
		}

		/// <summary>Takes the gem's Tower off the field; the gem itself is untouched.</summary>
		public static void Remove(GemInstance gem)
		{
			if (!live.Remove(gem, out Tower tower)) return;
			EntityManager.Despawn(tower);
		}

		/// <summary>The field has been cleared: what gems left burning on it goes out.</summary>
		public static void ClearGround()
		{
			foreach (Tower tower in live.Values) (tower.Weapon as GemWeapon)?.Special?.Cleared();
		}

		/// <summary>Puts a live gem somewhere else. It keeps its charge, statuses and everything it was doing.</summary>
		public static void Move(GemInstance gem, Vector3 position)
		{
			Tower tower = TowerOf(gem);
			Transform place = tower != null ? EntityManager.GetTransform(tower) : null;
			if (place == null) return;
			place.position = position;
			AuraPropagationService.PropagateNow();
		}

		/// <summary>Brings a live Tower up to its gem's level. Nothing is rebuilt, so an attack on its way isn't lost. Does nothing if the gem isn't on the field.</summary>
		public static void ApplyLevel(GemInstance gem)
		{
			Tower tower = TowerOf(gem);
			if (tower == null) return;
			SetLevel(tower);
			if (gem.Def.Auras.Count == 0) return;
			GemAuraBuff.Relevel(tower);
			AuraPropagationService.PropagateNow();
		}

		/// <summary>A Tower for looking things up on, with the forges' bonuses but no place on the field - for a gem in storage. Not one to keep: the next forge upgrade won't reach it.</summary>
		public static Tower Sketch(GemInstance gem)
		{
			Tower tower = Build(gem);
			EntityManager.ApplyEnhancements(tower);
			tower.LeaveField(); // It was never there, and this is how EntityManager knows not to keep it up to date.
			return tower;
		}

		static Tower Build(GemInstance gem)
		{
			Tower tower = new Tower(PlanOf(gem.Def)) { Gem = gem };
			SetLevel(tower);
			return tower;
		}

		static void SetLevel(Tower tower) => tower.SetBaseStat(StatType.Attack, tower.Gem.Def.Shoots ? Balance.GemAttack(tower.Gem.Def, tower.Gem.Level) : 0);

		#region Plans

		static readonly Dictionary<GemDef, TowerPlan> plans = new();

		static TowerPlan PlanOf(GemDef def)
		{
			if (plans.TryGetValue(def, out TowerPlan plan) && plan != null) return plan;
			plan = ScriptableObject.CreateInstance<TowerPlan>();
			plan.Name = def.Name;
			plan.Targetting = def.Targets;
			plan.StatEntries.Add(new StatEntry { Type = StatType.AttackSpeed, Value = def.Shoots ? def.AttacksPerSecond : 0 });
			plan.StatEntries.Add(new StatEntry { Type = StatType.Range, Value = def.Range });
			plan.StatEntries.Add(new StatEntry { Type = StatType.CritChance, Value = def.CritChance });
			plan.StatEntries.Add(new StatEntry { Type = StatType.CritDamage, Value = def.CritDamage });
			plans[def] = plan;
			return plan;
		}

		// One per element: gems differ in what a shot does, not in how it flies.
		static readonly Dictionary<ElementType, ProjectilePlan> shots = new();

		static ProjectilePlan ShotOf(GemDef def)
		{
			if (shots.TryGetValue(def.Element, out ProjectilePlan shot) && shot != null && shot.ProjectilePrefab != null) return shot;
			shot = ScriptableObject.CreateInstance<ProjectilePlan>();
			shot.Speed = Balance.ShotSpeed;
			shot.Size = Balance.ShotSize;
			shot.TimeToDie = 5;
			shot.Homing = true;
			shot.ProjectilePrefab = ProjectileTemplate(def.Element);
			shots[def.Element] = shot;
			return shot;
		}

		static GameObject ProjectileTemplate(ElementType element)
		{
			GameObject template = new GameObject($"{element} shot");
			template.AddComponent<ProjectileController>().enabled = false;
			ModelLibrary.Projectile(element, template.transform);
			template.transform.position = new Vector3(0, -100, 0); // parked out of sight; Launch moves each copy
			Object.DontDestroyOnLoad(template);
			return template;
		}

		#endregion Plans
	}
}
