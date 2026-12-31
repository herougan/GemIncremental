using System;
using System.Collections.Generic;
using System.Linq;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Manager;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>One use, at the moment of the player's choosing. The only thing in a fight that's done rather than built.</summary>
	public class FlaskDef
	{
		public string Id, Name, Text, Icon;
		/// <summary>Most only make sense with enemies on the field.</summary>
		public bool InFight = true;
		/// <summary>Does it, `force` times as strongly.</summary>
		public Action<Expedition, double> Do;
		/// <summary>Null if it would do something now, else why not.</summary>
		public Func<Expedition, string> WhyNot = _ => null;
	}

	public static class FlaskLibrary
	{
		static IEnumerable<EnemyUnit> Foes => EnemyField.Units.Where(u => !u.HasLeft && u.Body != null).ToList();
		static bool IsBig(EnemyUnit unit) => unit.Def.Role is EnemyRole.Boss or EnemyRole.Elite;

		static void Flash(ElementType element, float radius = 3)
		{
			foreach (EnemyUnit foe in Foes.Take(12)) GameEvents.RaiseAreaStruck(element, foe.Position, radius * 0.3f);
		}

		static RelicEffect[] Gems(StatType stat, double value) => new[] { new RelicEffect { Stat = stat, Value = value } };

		static readonly FlaskDef[] all =
		{
			new() { Id = "frost", Name = "Flask of Frost", Icon = "status_freeze", Text = "Freezes everyone on the field for 3 seconds.", Do = (e, force) =>
			{
				Flash(ElementType.Ice);
				foreach (EnemyUnit foe in Foes) foe.Monster.ApplyStatus(StatusType.Freeze, 1, (float)(3 * force), null, ElementType.Ice);
			} },
			new() { Id = "oil", Name = "Lamp Oil", Icon = "status_burn", Text = "Sets everyone on fire: a third of their health over 6 seconds, half that for the big ones.", Do = (e, force) =>
			{
				Flash(ElementType.Fire);
				foreach (EnemyUnit foe in Foes) foe.Monster.ApplyStatus(StatusType.Burn, foe.MaxHealth * (ddouble)((IsBig(foe) ? 0.165 : 0.33) / 6 * force), 6, null, ElementType.Fire);
			} },
			new() { Id = "thunder", Name = "Bottled Thunder", Icon = "element_electric", Text = "Takes a fifth of their health off everyone at once, a tenth for the big ones.", Do = (e, force) =>
			{
				Flash(ElementType.Electric);
				foreach (EnemyUnit foe in Foes) foe.Monster.Hurt(foe.MaxHealth * (ddouble)((IsBig(foe) ? 0.10 : 0.20) * force));
			} },
			new() { Id = "treacle", Name = "Black Treacle", Icon = "status_slow", Text = "Halves everyone's speed for 8 seconds.", Do = (e, force) =>
			{
				foreach (EnemyUnit foe in Foes) foe.Haste.Set("treacle", 0.5f, (float)(8 * force));
			} },
			new() { Id = "ink", Name = "Cursed Ink", Icon = "status_curse", Text = "Everyone on the field takes 40% more damage for 10 seconds.", Do = (e, force) =>
			{
				Flash(ElementType.Dark);
				foreach (EnemyUnit foe in Foes) foe.DamageTaken.Set("ink", 1.4f, (float)(10 * force));
			} },
			new() { Id = "gust", Name = "Bag of Wind", Icon = "status_knockback", Text = "Blows everyone 3 tiles back the way they came.", Do = (e, force) =>
			{
				foreach (EnemyUnit foe in Foes) if (!IsBig(foe)) foe.Body.PushBack((float)(3 * force)); else foe.Body.PushBack((float)(1.5 * force));
			} },
			new() { Id = "rush", Name = "Strong Coffee", Icon = "attack_speed", Text = "Every gem attacks 60% faster for 12 seconds.", Do = (e, force) => e.Perks.Boost("Strong Coffee", 12 * force, Gems(StatType.AttackSpeed, 0.6)) },
			new() { Id = "fury", Name = "Pepper Tonic", Icon = "attack", Text = "Every gem has 75% more attack for 12 seconds.", Do = (e, force) => e.Perks.Boost("Pepper Tonic", 12 * force, Gems(StatType.Attack, 0.75)) },
			new() { Id = "eagle", Name = "Eagle Drops", Icon = "range", Text = "Every gem reaches 40% further for 15 seconds.", Do = (e, force) => e.Perks.Boost("Eagle Drops", 15 * force, Gems(StatType.Range, 0.4)) },
			new() { Id = "salve", Name = "Core Salve", Icon = "heart", Text = "Mends 6 of the Core. Works any time.", InFight = false, Do = (e, force) => e.Heal(6 * force), WhyNot = e => e.CoreHealth >= e.CoreMaxHealth ? "The Core is whole already" : null },
			new() { Id = "polish", Name = "Gem Polish", Icon = "level", Text = "Two levels for every gem on the field. Works any time.", InFight = false, Do = (e, force) => e.Temper((int)Math.Round(2 * force)), WhyNot = _ => Game.Inventory.OnBoard.Any() ? null : "There's no gem on the field" },
			new() { Id = "dew", Name = "Morning Dew", Icon = "gem", Text = "A gem to pick, once the fight is over. Works any time.", InFight = false, Do = (e, force) => e.OwePick(Math.Max(1, (int)Math.Floor(force))) },
		};

		public static IReadOnlyList<FlaskDef> All => all;
		public static FlaskDef Get(string id) => all.FirstOrDefault(f => f.Id == id);
	}
}
