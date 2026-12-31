using System;
using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stages;
using TowerDefence.Stats;

namespace GemTD
{
	/// <summary>How a gem's shot reaches its targets.</summary>
	public enum AttackShape
	{
		/// <summary>One projectile, one target.</summary>
		Bolt,
		/// <summary>Projectile that also hurts everything within Radius of where it lands.</summary>
		Splash,
		/// <summary>Jumps to Count further targets, each within Radius of the last.</summary>
		Chain,
		/// <summary>Instant line through everything out to range.</summary>
		Beam,
		/// <summary>Hits everything within range at once.</summary>
		Nova,
		/// <summary>Count projectiles at different targets.</summary>
		Volley,
		/// <summary>Never shoots; lives through its Aura.</summary>
		Support,
	}

	/// <summary>A status a hit can leave behind.</summary>
	public class OnHit
	{
		public StatusType Status;
		public double Chance = 1;
		public double Seconds = 2;
		/// <summary>Meaning depends on Status: slow fraction, damage per second as a fraction of the hit, ...</summary>
		public double Value;
	}

	/// <summary>A standing bonus to other gems within Radius tiles.</summary>
	public class GemAura
	{
		public StatType Stat;
		/// <summary>Fraction: 0.15 is +15%.</summary>
		public double Value;
		public double Radius = 2.5;
		/// <summary>Only gems of this element benefit; None means all.</summary>
		public ElementType Element = ElementType.None;
	}

	public enum GemSource { Basic, Fusion, Trophy }

	/// <summary>One gem type. The table is GemLibrary; ids match Docs/content/gems.json.</summary>
	public class GemDef
	{
		public string Id;
		public string Name;
		public int Tier = 1;
		public ElementType Element;
		public ElementType Secondary = ElementType.None;
		public GemSource Source = GemSource.Fusion;
		/// <summary>Ingredient ids, duplicates allowed. Empty for basics and trophies.</summary>
		public string[] Recipe = Array.Empty<string>();
		/// <summary>A second way to make it, which spends a zone trophy. Empty for most. FusionOption covers both alike.</summary>
		public string[] AltRecipe = Array.Empty<string>();
		/// <summary>Zone whose first clear grants it, for trophies.</summary>
		public string TrophyZone;
		/// <summary>Furthest round from which a basic turns up. 0 is from the start. For anything fused, ask GemLibrary.OpensAt.</summary>
		public int UnlockRound;

		public AttackShape Shape = AttackShape.Bolt;
		/// <summary>Relative to the tier's standard, before level: 1 is average. Tier power and level come from Balance.</summary>
		public double Power = 1;
		public double AttacksPerSecond = 1;
		public double Range = 3;
		public double Radius;
		public int Count = 1;
		public double CritChance = 0.05;
		public double CritDamage = 1.5;
		public List<OnHit> OnHits = new();
		public List<GemAura> Auras = new();
		/// <summary>Whom it shoots first.</summary>
		public Tower.Targetting Targets = Tower.Targetting.distance;
		/// <summary>Extra behaviour implemented in code, by key. Empty for most. See GemSpecials.</summary>
		public string Special;
		/// <summary>The Special's own numbers: how strong, and how often or how many. What they mean is up to each.</summary>
		public double SpecialValue;
		public int SpecialCount;
		/// <summary>One line: what it does, in player words.</summary>
		public string Blurb = "";
		/// <summary>One line of flavour.</summary>
		public string Lore = "";

		/// <summary>Either of its two elements: what "Fire gems" means for auras.</summary>
		public bool IsOf(ElementType element) => element != ElementType.None && (Element == element || Secondary == element);
		/// <summary>True if its hits are stopped by magic resistance, false if by armour.</summary>
		public bool IsMagic => GemRules.IsMagic(Element);
		public bool Shoots => Shape != AttackShape.Support;
	}

	public enum EnemyRole { Common, Special, Elite, Boss }

	/// <summary>One enemy type. The table is EnemyLibrary; ids match Docs/content/enemies.json.</summary>
	public class EnemyDef
	{
		public string Id;
		public string Name;
		public string Zone;
		public EnemyRole Role;
		public string Body;
		/// <summary>All relative: 1 is the average common enemy of that round.</summary>
		public double Health = 1, Attack = 1, Gold = 1;
		/// <summary>Tiles per second.</summary>
		public double Speed = 1.2;
		public double Armour, MagicResist, Dodge, Shield, Regen;
		public bool Flying;
		public ElementType Element = ElementType.None;
		/// <summary>Damage multiplier taken per element; absent means 1, 0 means immune.</summary>
		public Dictionary<ElementType, double> Weakness = new();
		public List<Tag> Tags = new();
		/// <summary>0 takes a status in full, 1 is immune. What's not listed gets the role's default from Balance.</summary>
		public Dictionary<StatusType, double> StatusResist = new();
		/// <summary>Behaviours implemented in code: a key, then its numbers. See EnemyBehaviours.</summary>
		public string[] Behaviours = Array.Empty<string>();
		/// <summary>First stage of its zone it shows up in, 0 to 9.</summary>
		public int FirstStage;
		public string Blurb = "";
		public string Lore = "";
	}

	/// <summary>One zone. The table is ZoneLibrary.</summary>
	public class ZoneDef
	{
		public int Index;
		public string Id;
		public string Name;
		public StageType Biome;
		public string Blurb = "";
		/// <summary>Map text, see MapGenerator.LoadMap. Several maps may rotate by stage.</summary>
		public string[] Maps = Array.Empty<string>();
	}
}
