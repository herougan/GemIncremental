using System;
using TowerDefence.Entity.Skills.Buffs;
using UnityEngine;

namespace TowerDefence.Entity.Monster
{
	[Serializable]
	public class Monster : Entity
	{
		#region Information

		[SerializeField]
		MonsterPlan _plan;
		public new IEntityPlan Plan => _plan;

		public Monster(MonsterPlan plan) : base(plan)
		{
			_plan = plan;
		}

		#endregion Information

		#region Game

		/// <summary>False while Towers can't aim at it: burrowed, in smoke, not spotted yet.</summary>
		public bool Targetable = true;
		/// <summary>Towers only pick it when nothing else is in range.</summary>
		public bool TargetedLast;

		/// <summary>0 takes the full effect of a status, 1 is immune. From the Plan's StatusEntries, or changed during a fight with SetStatusResist.</summary>
		public double StatusResist(StatusType type) =>
			StatBlock.StatusMap.TryGetValue(type, out var resistance) ? resistance.Resist : 0;

		#endregion Game

		#region Event
		#endregion Event

		#region Stats

		#endregion Stats

		#region Behaviour
		#endregion Behaviour
		#region Util

		#endregion Util

		#region Calculation

		#endregion Calculation

		#region Enum

		public enum Race
		{
			Slime,
			Beast,
			Undead,
			Elf,
			Ork,
			Dwarf,
			Human,
			Kobold,
			Gnome,
			Spirit,
			Robot,
			Mollusc,
		}
		public enum Category
		{
			/* Basic */
			Common,
			Uncommon,

			/* Rare */
			Rare,
			SuperRare,
			Epic,

			/* Individual */
			Heroic,
			Legendary,
			Mythic,
		}

		#endregion Enum
	}

	public enum MonsterType
	{
		None,
		Bloodo,
		Bubbling,
		Dewy,
		Drippie,
		Ferro,
		Gooey,
		Grimeo,
		Melta,
		Muddy,
		Oily,
		Plasma,
		Riverling,
		Rotto,
		Slimey,
		Splashy,
		Sticky,
		Sweetie,
		Toxa,
		// Beast
		Bat,
		DireWolf,
		Felid,
		Werewolf,
		// Spirit
		Incarnation,
		Ghost,
		Avatar,
		// Robot
		RobotWalker,
		// None,
		// // Forest(s)
		// Slime,
		// Bat,
		// // Cave(s)
		// Undead,
		Skeleton,
		Pumpkin,
		Ghoul,
		// Milkbool,
		// // Techno
		// Electromite,
		// Mollusc
		Octopus,
	}

}