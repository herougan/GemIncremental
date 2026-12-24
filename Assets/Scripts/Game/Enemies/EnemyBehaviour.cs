using System;
using System.Collections.Generic;
using System.Globalization;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// One trick an enemy knows. EnemyTable names them by key with their numbers ("split count=2
	/// health=0.35") and EnemyBehaviours turns that into one of these per live enemy.
	/// </summary>
	public abstract class EnemyBehaviour
	{
		protected EnemyUnit Unit { get; private set; }
		protected BehaviourSpec Spec { get; private set; }

		internal void Attach(EnemyUnit unit, BehaviourSpec spec)
		{
			Unit = unit;
			Spec = spec;
		}

		protected float Arg(string name) => Spec.Float(name);
		protected int Count(string name) => (int)Spec[name];

		/// <summary>Once, when the enemy is fully built and standing on its route.</summary>
		public virtual void Begin() { }
		public virtual void Tick(float dt) { }
		/// <summary>Damage on its way in, before armour. Return what's left of it, or call damage.Evade() to turn it away whole. isHit is false for a burn or poison ticking, which can't be blocked or bounced.</summary>
		public virtual ddouble Alter(Damage damage, ddouble incoming, bool isHit) => incoming;
		/// <summary>A hit has landed; damage.FinalValue is what it did to Health. Not called for one that was evaded, nor for a burn or poison.</summary>
		public virtual void Hit(Damage damage) { }
		/// <summary>At 0 Health: restore some and return true to stay in play.</summary>
		public virtual bool RefuseDeath() => false;
		public virtual void Died() { }
		public virtual void Leaked() { }
		public virtual void AllyDied(EnemyUnit ally) { }
		/// <summary>Bring back someone else who has just hit 0 Health.</summary>
		public virtual bool Raise(EnemyUnit fallen) => false;
		/// <summary>Shield it keeps itself rather than in the Shield stat, as a share of maximum Health, for the health bar.</summary>
		public virtual double ExtraShield => 0;

		/// <summary>A repeating countdown. The first ring comes at a point set by the enemy's seed, so a group doesn't act in unison.</summary>
		protected struct Clock
		{
			float left;
			public void Start(float first) => left = first;
			public bool Rings(float dt, float every)
			{
				if ((left -= dt) > 0f) return false;
				left += every;
				if (left <= 0f) left = every; // a step longer than the period rings once, not in a burst
				return true;
			}
		}

		protected Clock Spread(float every)
		{
			Clock clock = new Clock();
			clock.Start(every * (0.4f + 0.6f * ((Unit.Seed & 0xFFFF) * 0.381966f % 1f)));
			return clock;
		}

		/// <summary>Calls something up where this enemy stands. It walks on from here, carries no gold, and has none of its kind's tricks unless asked for.</summary>
		protected EnemyUnit Call(EnemyDef def, double health, float size, float delay = 0f, bool withTricks = false) =>
			EnemyFactory.SpawnFrom(Unit, def, health, size, delay, withTricks);
	}

	/// <summary>One entry of EnemyDef.Behaviours, read once: a key and its numbers.</summary>
	public sealed class BehaviourSpec
	{
		public string Key { get; private set; }
		readonly Dictionary<string, string> args = new();
		readonly Dictionary<string, double> numbers = new();

		static readonly Dictionary<string, BehaviourSpec> read = new();

		public static BehaviourSpec Of(string text)
		{
			if (read.TryGetValue(text, out BehaviourSpec spec)) return spec;
			string[] parts = text.Split(' ');
			spec = new BehaviourSpec { Key = parts[0] };
			for (int i = 1; i < parts.Length; i++)
			{
				int equals = parts[i].IndexOf('=');
				if (equals < 1) throw new FormatException($"'{parts[i]}' in '{text}' isn't name=value");
				string name = parts[i].Substring(0, equals), value = parts[i].Substring(equals + 1);
				spec.args.Add(name, value);
				if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) spec.numbers.Add(name, number);
			}
			return read[text] = spec;
		}

		/// <summary>Throws if the table left it out: a trick with a number missing is a typo, not a default.</summary>
		public double this[string name] => numbers.TryGetValue(name, out double value) ? value : throw new KeyNotFoundException($"'{Key}' needs {name}=");
		public float Float(string name) => (float)this[name];
		public double Or(string name, double otherwise) => numbers.TryGetValue(name, out double value) ? value : otherwise;
		public string Text(string name) => args.TryGetValue(name, out string value) ? value : throw new KeyNotFoundException($"'{Key}' needs {name}=");
		/// <summary>A comma-separated list of elements.</summary>
		public ElementType[] Elements(string name)
		{
			string[] names = Text(name).Split(',');
			ElementType[] elements = new ElementType[names.Length];
			for (int i = 0; i < names.Length; i++) elements[i] = (ElementType)Enum.Parse(typeof(ElementType), names[i]);
			return elements;
		}
	}

	/// <summary>Every trick there is, by key.</summary>
	public static class EnemyBehaviours
	{
		sealed class Kind
		{
			public Func<EnemyBehaviour> Make;
			/// <summary>How much more damage an enemy takes to put down because of this, as a share of its Health. A fair guess for an ordinary defence: WaveComposer uses it to keep rounds even.</summary>
			public Func<BehaviourSpec, double> Extra;
			/// <summary>For a trick whose worth has nothing to do with its owner's own Health: the same, counted in average commons.</summary>
			public Func<BehaviourSpec, double> ExtraFlat;
			/// <summary>For shells that come off: how much of its armour it has on average over the fight.</summary>
			public Func<BehaviourSpec, double> ArmourKept;
		}

		static readonly Func<BehaviourSpec, double> nothing = _ => 0, everything = _ => 1;

		static readonly Dictionary<string, Kind> kinds = new()
		{
			// Movement
			["sprint"] = K<Sprint>(),
			["bursts"] = K<Bursts>(),
			["charge"] = K<Charge>(),
			["hop"] = K<Hop>(),
			["roll"] = K<Roll>(),
			["pack"] = K<Pack>(),
			["zigzag"] = K<Zigzag>(),
			["blink"] = K<Blink>(),
			["leap"] = K<LeapOnce>(),
			["startle"] = K<Startle>(),
			["grind"] = K<Grind>(),
			// Defence
			["burrow"] = K(() => new Vanish(EnemyPose.Buried, EnemySignals.Burrow), Uptime),
			["phase"] = K(() => new Vanish(EnemyPose.Faded, EnemySignals.Vanish), Uptime),
			["unseen"] = K<Unseen>(_ => 0.1),
			["overlooked"] = K<Overlooked>(_ => 0.1),
			["layers"] = K<Layers>(s => s["count"] * s["share"] * 1.3),
			["segments"] = K<Segments>(_ => 0.15),
			["front"] = K<FrontShield>(s => s["share"]),
			["deflect"] = K<Deflect>(Uptime),
			["block"] = K<Block>(s => 1 / (s["every"] - 1)),
			["gild"] = K<Gild>(s => s["most"] / Balance.ArmourHalf * 0.35),
			["rage"] = K<Rage>(),
			["inflate"] = K<Inflate>(s => s["below"] * s["armour"] / Balance.ArmourHalf / 2),
			["crack"] = K<Crack>(kept: s => 1 - s["below"] * (1 - s["keep"])),
			["porcelain"] = K<Porcelain>(s => s["guard"] * 0.6),
			["rebuild"] = K<Rebuild>(_ => 0.15),
			["revive"] = K<Revive>(s => s["health"]),
			["first_hit"] = K<FirstHit>(_ => 0.15),
			["shift"] = K<Shift>(),
			["adapt"] = K<Adapt>(s => s["resist"] * 0.6),
			["mirror"] = K<Mirror>(s => (1 - s["take"]) * 0.7),
			["drink"] = K<Drink>(_ => 0.05),
			["heads"] = K<Heads>(s => s["resist"] * 0.3),
			// Helping each other
			["chant"] = K<Chant>(_ => 0.2),
			["mend"] = K<Mend>(_ => 0.25),
			["bless"] = K<Bless>(flat: s => s["share"] * System.Math.Min(s["count"], 5) * 8 / s["every"]),
			["bubble"] = K<Bubble>(_ => 0.4),
			["rally"] = K<Rally>(_ => 0.2),
			["blood"] = K<BloodBond>(_ => 0.2),
			["raise"] = K<RaiseAlly>(_ => 0.4),
			["grief"] = K<Grief>(_ => 0.15),
			["devour"] = K<Devour>(s => s["share"] * 2.5),
			["merge"] = K<Merge>(),
			["guarded"] = K<Guarded>(),
			["popcorn"] = K<Popcorn>(),
			["smoke"] = K<Smoke>(_ => 0.2),
			["hide"] = K<HideOthers>(_ => 0.1),
			["steal"] = K<Steal>(),
			// Bothering gems
			["thorns"] = K<Thorns>(s => s["slow"] * 0.6),
			["spit"] = K<Spit>(_ => 0.05),
			["tower_aura"] = K<TowerAura>(_ => 0.1),
			["cloud"] = K<Cloud>(),
			["shot"] = K<AimedShot>(_ => 0.05),
			["lava"] = K<Lava>(_ => 0.1),
			// Bodies from bodies
			["split"] = K<Split>(s => s["count"] * s["health"]),
			["hatch"] = K<Hatch>(s => s["count"] * s["health"]),
			["drop"] = K<Drop>(s => s["most"] * s["health"]),
			["shed"] = K<Shed>(s => s["count"] * s["health"]),
			["twin"] = K<Twin>(s => s["health"]),
			["linked"] = K<Linked>(),
			// Bosses
			["treant"] = K<ElderTreant>(s => s["calls"] * s["health"], kept: s => 1 - s["bark"] * (1 - s["keep"])),
			["melon"] = K<MelonKing>(kept: _ => 0.5),
			["pharaoh"] = K<SunkenPharaoh>(s => (s["most"] + s["guard"]) * s["health"] + 0.1),
			["queen"] = K<HiveQueen>(s => s["most"] * s["health"], kept: s => 1 - s["wings"] * (1 - s["keep"])),
			["leviathan"] = K<Leviathan>(_ => 0.1),
			["colossus"] = K<Colossus>(kept: _ => 0.5),
			["wyrm"] = K<FrostWyrm>(),
			["landlord"] = K<Landlord>(s => 0.7 * s["most"] * s["count"] * s["health"]),
			["siege"] = K<SiegeTank>(_ => 0.1),
			["scientist"] = K<MadScientist>(s => (1 - s["second"]) * s["armour"] / Balance.ArmourHalf + (s["second"] - s["third"]) * (1 / (1 - s["guard"]) - 1) + 0.05),
			["draft"] = K<FirstDraft>(_ => 0.3),
			["archfiend"] = K<Archfiend>(s => s["shades"] * s["health"]),
		};

		static double Uptime(BehaviourSpec spec) => spec["seconds"] / spec["every"] * 0.5;

		static Kind K<T>(Func<BehaviourSpec, double> extra = null, Func<BehaviourSpec, double> flat = null, Func<BehaviourSpec, double> kept = null) where T : EnemyBehaviour, new() => K(() => new T(), extra, flat, kept);
		static Kind K(Func<EnemyBehaviour> make, Func<BehaviourSpec, double> extra = null, Func<BehaviourSpec, double> flat = null, Func<BehaviourSpec, double> kept = null) =>
			new Kind { Make = make, Extra = extra ?? nothing, ExtraFlat = flat ?? nothing, ArmourKept = kept ?? everything };

		public static IEnumerable<string> Keys => kinds.Keys;

		public static EnemyBehaviour Create(EnemyUnit unit, string text)
		{
			BehaviourSpec spec = BehaviourSpec.Of(text);
			EnemyBehaviour behaviour = KindOf(spec).Make();
			behaviour.Attach(unit, spec);
			return behaviour;
		}

		static Kind KindOf(BehaviourSpec spec) => kinds.TryGetValue(spec.Key, out Kind kind) ? kind : throw new KeyNotFoundException($"No behaviour '{spec.Key}'");

		/// <summary>What a trick adds to the damage it takes to kill an enemy with this much Health, in average commons. See WaveComposer.Toughness.</summary>
		public static double ExtraHealth(string text, double health)
		{
			BehaviourSpec spec = BehaviourSpec.Of(text);
			Kind kind = KindOf(spec);
			return kind.Extra(spec) * health + kind.ExtraFlat(spec);
		}

		public static double ArmourKept(string text)
		{
			BehaviourSpec spec = BehaviourSpec.Of(text);
			return KindOf(spec).ArmourKept(spec);
		}
	}

	/// <summary>What GameEvents.EnemySignal can say. The number that comes with it is how many seconds until it happens, or how long it lasts.</summary>
	public static class EnemySignals
	{
		/// <summary>About to do something to the marked spot.</summary>
		public const string Windup = "windup";
		public const string Disable = "disable", Phase = "phase", Burrow = "burrow", Vanish = "vanish", Surface = "surface",
			Summon = "summon", Revive = "revive", Shield = "shield", Heal = "heal", Leap = "leap", Charge = "charge",
			Smoke = "smoke", Cloud = "cloud", Block = "block", Rage = "rage", Steal = "steal", Hatch = "hatch";
	}
}
