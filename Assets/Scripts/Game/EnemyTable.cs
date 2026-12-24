using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>
	/// The 108 enemies, nine to a zone, in the order of Docs/content/enemies.json. Zones 1 to 4 are in
	/// EnemyTable1.cs, 5 to 8 in EnemyTable2.cs, 9 to 12 in EnemyTable3.cs.
	///
	/// Health, attack and gold in a row are next to an average enemy of the same role; Balance's role
	/// multipliers go on top, so in the finished EnemyDef 1 is an average common, as its comment says. `does`
	/// lists behaviours, separated by |. A blurb says what the player will see and has to match `does`.
	/// </summary>
	public static partial class EnemyLibrary
	{
		const EnemyRole Common = EnemyRole.Common, Special = EnemyRole.Special, Elite = EnemyRole.Elite, Boss = EnemyRole.Boss;

		static partial void AddRows(List<EnemyDef> rows)
		{
			table = rows;
			Forest(); Orchard(); Desert(); Hive();
			Ocean(); Marble(); Ice(); Haunted();
			Security(); Techno(); FalseBeings(); Hell();
			table = null;
		}

		static List<EnemyDef> table;
		static string zone;

		static void Row(string id, string name, EnemyRole role, string body, int stage, double health, double speed,
			ElementType element, string blurb, string lore,
			double attack = 1, double gold = 1, double armour = 0, double magic = 0, double dodge = 0, double shield = 0, double regen = 0,
			bool flying = false, string weak = null, string resists = null, string immune = null, string unmoved = null, string does = null)
		{
			EnemyDef def = new EnemyDef
			{
				Id = id, Name = name, Zone = zone, Role = role, Body = body, FirstStage = stage,
				Health = health * Balance.RoleHealth(role), Attack = attack * Balance.RoleAttack(role), Gold = gold * Balance.RoleGold(role),
				Speed = speed, Armour = armour, MagicResist = magic, Dodge = dodge, Shield = shield, Regen = regen, Flying = flying,
				Element = element, Blurb = blurb, Lore = lore,
			};
			foreach (ElementType type in Elements(weak)) def.Weakness.Add(type, Balance.WeakTakes);
			foreach (ElementType type in Elements(resists)) def.Weakness.Add(type, Balance.ResistTakes);
			foreach (ElementType type in Elements(immune)) def.Weakness.Add(type, 0);
			foreach (string status in Words(unmoved, ' ')) def.StatusResist.Add((StatusType)Enum.Parse(typeof(StatusType), status), 1);
			def.Behaviours = Words(does, '|');
			def.Tags.Add(TagOf(body));
			table.Add(def);
		}

		static IEnumerable<ElementType> Elements(string text)
		{
			foreach (string word in Words(text, ' ')) yield return (ElementType)Enum.Parse(typeof(ElementType), word);
		}

		static string[] Words(string text, char separator)
		{
			if (string.IsNullOrEmpty(text)) return Array.Empty<string>();
			string[] words = text.Split(separator);
			for (int i = 0; i < words.Length; i++) words[i] = words[i].Trim();
			return words;
		}

		static Tag TagOf(string body) => body == "robot" || body == "vehicle" ? Tag.Mechanic : body == "ghost" ? Tag.Undead : body == "quadruped" ? Tag.Furry : Tag.Biological;
	}
}
