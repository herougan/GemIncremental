using System.Collections.Generic;
using System.Linq;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>A way to cut one gem. A gem has one at a time; what it's fused into keeps it.</summary>
	public class CutDef
	{
		public string Id, Name, Text, Icon;
		public RelicEffect[] Effects;
	}

	/// <summary>The cuts. Big, because each is for one gem only: this is where a run gets its star.</summary>
	public static class CutLibrary
	{
		static RelicEffect Gem(StatType stat, double value, System.Func<GemInstance, double> per = null) => new() { Stat = stat, Value = value, Per = per };
		static CutDef Row(string id, string name, string icon, string text, params RelicEffect[] effects) => new() { Id = id, Name = name, Icon = icon, Text = text, Effects = effects };

		static readonly CutDef[] all =
		{
			Row("keen", "Keen Cut", "attack", "70% more attack.", Gem(StatType.Attack, 0.70)),
			Row("brisk", "Brisk Cut", "attack_speed", "Attacks 45% faster.", Gem(StatType.AttackSpeed, 0.45)),
			Row("long", "Long Cut", "range", "Reaches 40% further, with 20% more attack.", Gem(StatType.Range, 0.40), Gem(StatType.Attack, 0.20)),
			Row("lucky", "Lucky Cut", "crit", "25% more chance to crit.", Gem(StatType.CritChance, 0.25)),
			Row("cruel", "Cruel Cut", "crit_damage", "Crits do as much again, and come 10% more often.", Gem(StatType.CritDamage, 1.0), Gem(StatType.CritChance, 0.10)),
			Row("heavy", "Heavy Cut", "giant_slayer", "Two and a half times the attack, a third slower.", Gem(StatType.Attack, 1.50), Gem(StatType.AttackSpeed, -0.33)),
			Row("frantic", "Frantic Cut", "momentum", "Attacks twice as fast, with a quarter less attack.", Gem(StatType.AttackSpeed, 1.0), Gem(StatType.Attack, -0.25)),
			Row("lonely", "Lonely Cut", "solitude", "120% more attack with no gem beside it.", Gem(StatType.Attack, 1.20, Share.Alone)),
			Row("sociable", "Sociable Cut", "chorus", "Attacks 25% faster for each gem beside it.", Gem(StatType.AttackSpeed, 0.25, RelicLibrary.Neighbours)),
			Row("humble", "Humble Cut", "star", "150% more attack while the gem is tier 1 or 2.", Gem(StatType.Attack, 1.50, gem => gem.Def.Tier <= 2 ? 1 : 0)),
			Row("proud", "Proud Cut", "masterwork", "15% more attack for each tier of the gem.", Gem(StatType.Attack, 0.15, gem => gem.Def.Tier)),
			Row("patient", "Patient Cut", "level", "3% more attack for each of the gem's levels.", Gem(StatType.Attack, 0.03, gem => gem.Level)),
			Row("mason", "Mason's Cut", "rock", "Beside a rock: 60% more attack, and 20% faster.", Gem(StatType.Attack, 0.60, Share.BesideRock), Gem(StatType.AttackSpeed, 0.20, Share.BesideRock)),
			Row("sentry", "Sentry Cut", "last_stand", "Close to the Core: 110% more attack.", Gem(StatType.Attack, 1.10, Share.NearCore)),
		};

		public static IReadOnlyList<CutDef> All => all;
		public static CutDef Get(string id) => all.FirstOrDefault(c => c.Id == id);
	}
}
