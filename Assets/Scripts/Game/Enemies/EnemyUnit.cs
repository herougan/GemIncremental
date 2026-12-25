using System.Collections.Generic;
using TowerDefence.Context;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// One live enemy from the table: the engine's Monster plus everything its EnemyDef adds. It hangs off
	/// Monster.Rules, so there is no lookup to keep in step, and once the Monster has left the field nothing
	/// holds on to it.
	///
	/// Rule for behaviours: anything done to someone else is a short timed effect that the source keeps
	/// renewing (Factors, Cover, TowerHexes). Then a source that dies, leaks or is cleared away needs no
	/// clean-up, and nothing can be left behind.
	/// </summary>
	public sealed class EnemyUnit : IMonsterRules
	{
		public EnemyDef Def { get; }
		public Monster Monster { get; }
		public MonsterController Body { get; }
		public EnemyBody Look { get; internal set; }
		public int Round { get; }
		/// <summary>Who it split off from or was called by. Null for the ones that came with the wave.</summary>
		public EnemyUnit Parent { get; }
		/// <summary>Fixed by the wave, not by chance, so a retried wave plays out the same.</summary>
		public int Seed { get; }
		public IReadOnlyList<string> Affixes { get; }
		/// <summary>How many have come out of it so far.</summary>
		internal int Offspring;

		public float Age { get; private set; }
		/// <summary>Seconds since something last hurt it.</summary>
		public float SinceHit { get; private set; } = 1000f;
		public bool HasLeft => Monster.HasLeftField;
		public bool IsBoss => Def.Role == EnemyRole.Boss && Parent == null;

		public readonly Factors Haste = new(Balance.MaxHaste);
		public readonly Factors DamageTaken = new();

		readonly List<EnemyBehaviour> behaviours = new();
		float dodge, dodgeMeter, regenClock;
		double regen;

		public EnemyUnit(EnemyDef def, Monster monster, MonsterController body, int round, int seed, EnemyUnit parent, IReadOnlyList<string> affixes)
		{
			Def = def;
			Monster = monster;
			Body = body;
			Round = round;
			Seed = seed;
			Parent = parent;
			Affixes = affixes;
			// Spreads a group's dodges out instead of having every one of them dodge the same volley.
			dodgeMeter = (seed & 0xFFFF) * 0.618034f % 1f;

			monster.Rules = this;
			monster.SubscribeEvent(TriggerType.OnDeath, Died);
			monster.SubscribeEvent(TriggerType.OnReached, Leaked);
		}

		#region Behaviours

		public void Add(EnemyBehaviour behaviour) => behaviours.Add(behaviour);

		/// <summary>Everything is in place: stats, position, route.</summary>
		public void Begin()
		{
			for (int i = 0; i < behaviours.Count && !HasLeft; i++) behaviours[i].Begin();
			Refresh();
		}

		public T Find<T>() where T : EnemyBehaviour
		{
			for (int i = 0; i < behaviours.Count; i++) if (behaviours[i] is T found) return found;
			return null;
		}

		#endregion Behaviours

		#region Health

		public ddouble MaxHealth => Monster.StatBlock.Health.Value;
		public ddouble Health => Monster.StatBlock.Health.Current;
		public double HealthFraction => ddouble.Ratio(Health, MaxHealth);

		public void Heal(ddouble amount)
		{
			if (HasLeft || amount <= 0 || Health >= MaxHealth) return;
			Monster.StatBlock.Health.Current = ddouble.Min(MaxHealth, Health + amount);
		}

		/// <summary>Current and maximum Health together, for things that grow.</summary>
		public void Grow(ddouble amount)
		{
			DepletableStat health = Monster.StatBlock.Health;
			health.Base += amount;
			health.Value += amount;
			health.Current += amount;
		}

		public ddouble ShieldLeft => Monster.StatBlock.GetCurrent(StatType.Shield);
		/// <summary>Shield left as a share of maximum Health, layered shields included: what a health bar draws.</summary>
		public double ShieldFraction
		{
			get
			{
				double share = ddouble.Ratio(ShieldLeft, MaxHealth);
				for (int i = 0; i < behaviours.Count; i++) share += behaviours[i].ExtraShield;
				return share;
			}
		}

		/// <summary>Tops the shield up to this much. A bigger one already there stays.</summary>
		public void GiveShield(ddouble amount)
		{
			if (HasLeft || amount <= ShieldLeft) return;
			Monster.StatBlock.SetStat(StatType.Shield, amount);
			((DepletableStat)Monster.StatBlock.StatMap[StatType.Shield]).Current = amount;
		}

		float mendLeft, bloodLeft, bloodRadius;
		double mend, blood;

		/// <summary>Healed a share of maximum Health per second for this long. Several healers don't add up: the best one counts.</summary>
		public void Mended(double sharePerSecond, float seconds)
		{
			if (mendLeft > 0f && sharePerSecond < mend) return;
			mend = sharePerSecond;
			mendLeft = seconds;
		}

		/// <summary>For this long, a share of what each hit does to it goes to the worst-off enemy near it.</summary>
		public void BindBlood(double share, float radius, float seconds)
		{
			blood = share;
			bloodRadius = radius;
			bloodLeft = seconds;
		}

		void ShareBlood(ddouble damage)
		{
			EnemyUnit worst = null;
			double least = 1;
			foreach (EnemyUnit ally in EnemyField.Near(Position, bloodRadius, this))
			{
				double fraction = ally.HealthFraction;
				if (fraction >= least) continue;
				least = fraction;
				worst = ally;
			}
			worst?.Heal(damage * blood);
		}

		#endregion Health

		#region Stats

		readonly List<(string name, IStatMod mod)> mods = new();

		/// <summary>A named change to one of its stats, replacing the last one of that name. Goes through the engine's StatMods, so it adds up properly with what Towers do to the same stat.</summary>
		public void Modify(string name, StatType stat, MathOperation operation, double value)
		{
			Unmodify(name, stat);
			IStatMod mod = new StatMod(value, stat, operation);
			mods.Add((name, mod));
			Monster.RegisterStatMod(mod);
		}

		public void Unmodify(string name, StatType stat)
		{
			for (int i = mods.Count - 1; i >= 0; i--)
			{
				if (mods[i].name != name || mods[i].mod.StatType != stat) continue;
				Monster.DeregisterStatMod(mods[i].mod);
				mods.RemoveAt(i);
			}
		}

		public double Stat(StatType stat) => (double)Monster.GetStat(stat);

		public void SetDodge(double chance) => dodge = (float)chance;
		public void SetRegen(double sharePerSecond) => regen = sharePerSecond;

		/// <summary>Damage multiplier for an element, once a behaviour has taken over from the table (a wisp that changes its mind).</summary>
		public Dictionary<ElementType, double> Weakness;

		public double WeaknessTo(ElementType element)
		{
			if (element == ElementType.None) return 1;
			return (Weakness ?? Def.Weakness).TryGetValue(element, out double multiplier) ? multiplier : 1;
		}

		#endregion Stats

		#region Out of reach

		float awayLeft, coverLeft, coverRest;

		/// <summary>Out of reach altogether: can't be aimed at, and no hit does anything. Burrowed, phased out, reforming. A burn or poison it already has goes on working.</summary>
		public bool Away => awayLeft > 0f;
		public void GoAway(float seconds)
		{
			awayLeft = Mathf.Max(awayLeft, seconds);
			RefreshTargeting();
		}

		/// <summary>Can't be aimed at, but whatever hits it anyway (a splash, a shot already in the air) still counts.</summary>
		public bool Covered => coverLeft > 0f;

		/// <summary>Hidden by smoke or by standing behind something. With `rests`, refused while it's already hidden and for a while after, so a string of smokers can't hide a group for good.</summary>
		public bool TakeCover(float seconds, bool rests = true)
		{
			if (rests && (Covered || coverRest > 0f)) return false;
			coverLeft = Mathf.Max(coverLeft, seconds);
			if (rests) coverRest = Balance.CoverRest;
			RefreshTargeting();
			return true;
		}

		void RefreshTargeting() => Monster.Targetable = awayLeft <= 0f && coverLeft <= 0f;

		#endregion Out of reach

		#region Position

		/// <summary>Where it is, or where it was last seen: it's listed for a moment after its body has gone.</summary>
		public Vector3 Position => Body != null ? seen = Body.transform.position : seen;
		Vector3 seen;

		public static float FlatDistance(Vector3 a, Vector3 b)
		{
			float x = a.x - b.x, z = a.z - b.z;
			return (float)System.Math.Sqrt(x * x + z * z);
		}

		#endregion Position

		#region Engine hooks (IMonsterRules, OnDeath, OnReached)

		public void Tick(float dt)
		{
			Age += dt;
			SinceHit += dt;
			if (Underfoot.HasStones && !Body.Airborne) Feel();
			Haste.Tick(dt);
			DamageTaken.Tick(dt);

			if (awayLeft > 0f) awayLeft -= dt;
			if (coverLeft > 0f) coverLeft -= dt;
			else if (coverRest > 0f) coverRest -= dt;

			if (bloodLeft > 0f) bloodLeft -= dt;
			if (mendLeft > 0f) mendLeft -= dt;
			if ((regen > 0 || mendLeft > 0f) && (regenClock += dt) >= RegenEvery)
			{
				if (!Away) Heal(MaxHealth * ((regen + (mendLeft > 0f ? mend : 0)) * regenClock));
				regenClock = 0f;
			}

			for (int i = 0; i < behaviours.Count; i++)
			{
				behaviours[i].Tick(dt);
				if (HasLeft) return;
			}
			Refresh();
		}

		Vector2Int underfoot = new(int.MinValue, 0);
		int stonesHad;

		void Feel()
		{
			Vector2Int tile = Underfoot.TileOf(Position);
			if (tile == underfoot) return;
			underfoot = tile;
			Underfoot.SteppedOn(this, tile, ref stonesHad);
		}

		const float RegenEvery = 0.25f;

		void Refresh()
		{
			Body.SpeedFactor = Haste.Total;
			RefreshTargeting();
		}

		public ddouble AlterIncoming(Damage damage, ddouble incoming)
		{
			// A burn or a poison is already in the blood: hiding doesn't stop it, and there's no hit to dodge.
			bool isHit = !damage.HasTag(Tag.OverTime);
			if (Away && isHit) return Nothing(damage);

			double multiplier = WeaknessTo(damage.Element);
			if (multiplier <= 0) return Nothing(damage);

			// Every hit adds its share, and a full meter dodges: 30% is three hits in ten, never a lucky
			// streak, and the same fight every time.
			if (dodge > 0f && isHit && !Monster.ContainStatus(StatusType.Blind) && (dodgeMeter += dodge) >= 1f)
			{
				dodgeMeter -= 1f;
				return Nothing(damage);
			}

			// Tricks come last and see the hit at its full strength: one that caps a hit has to cap what a
			// weakness makes of it, and a hit that was dodged mustn't use up a shield or a block.
			incoming *= multiplier * DamageTaken.Total;
			for (int i = 0; i < behaviours.Count; i++)
			{
				incoming = behaviours[i].Alter(damage, incoming, isHit);
				if (damage.Evaded) return 0;
			}
			return incoming;
		}

		static ddouble Nothing(Damage damage)
		{
			damage.Evade();
			return 0;
		}

		public void Suffered(Damage damage)
		{
			if (damage.Evaded) return;
			SinceHit = 0f;
			if (!damage.HasTag(Tag.OverTime)) for (int i = 0; i < behaviours.Count; i++) behaviours[i].Hit(damage);
			if (bloodLeft > 0f && damage.FinalValue > 0) ShareBlood(damage.FinalValue);
		}

		public bool RefusesDeath()
		{
			for (int i = 0; i < behaviours.Count; i++) if (behaviours[i].RefuseDeath()) return true;
			return EnemyField.RaisedByAnAlly(this);
		}

		public void Left() => EnemyField.Remove(this);

		void Died(TriggerContext context)
		{
			for (int i = 0; i < behaviours.Count; i++) behaviours[i].Died();
			EnemyField.AnnounceDeath(this);
		}

		void Leaked(TriggerContext context)
		{
			for (int i = 0; i < behaviours.Count; i++) behaviours[i].Leaked();
		}

		internal void AllyDied(EnemyUnit ally)
		{
			for (int i = 0; i < behaviours.Count && !HasLeft; i++) behaviours[i].AllyDied(ally);
		}

		internal bool Raise(EnemyUnit fallen)
		{
			for (int i = 0; i < behaviours.Count; i++) if (behaviours[i].Raise(fallen)) return true;
			return false;
		}

		#endregion Engine hooks (IMonsterRules, OnDeath, OnReached)

		/// <summary>Tells the UI and the sound that this enemy is up to something. See EnemySignals.</summary>
		public void Signal(string signal, float seconds = 0f) => GameEvents.RaiseEnemySignal(Def, signal, Position, seconds);
	}
}
