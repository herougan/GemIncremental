using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Monster;
using TowerDefence.Entity.Skills;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using E = TowerDefence.Stats.ElementType;

/// <summary>How gems fight: shapes, crits, statuses, auras, specials, and that none of it depends on the frame rate.</summary>
static class GemsCombatTest
{
	static int bad;
	static void T(string name, bool ok, string more = "") { Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}{(more == "" ? "" : "  (" + more + ")")}"); if (!ok) bad++; }
	static bool Near(double a, double b, double share = 0.001) => Math.Abs(a - b) <= share * Math.Max(1e-9, Math.Abs(b));

	static int made;
	/// <summary>A gem that hits for exactly 1, once a second, and never by luck.</summary>
	static GemDef Def(AttackShape shape, Action<GemDef> more = null)
	{
		GemDef def = new GemDef { Id = $"test{made++}", Name = "Test", Tier = 1, Shape = shape, Range = 4, Power = 1 / Balance.GemBaseAttack, CritChance = 0 };
		more?.Invoke(def);
		return def;
	}
	static OnHit Hit(StatusType status, double value, double seconds, double chance = 1) => new OnHit { Status = status, Value = value, Seconds = seconds, Chance = chance };
	static double Lost(Monster monster) => (double)(monster.StatBlock.Health.Value - monster.StatBlock.Health.Current);
	static double Stat(IEntity entity, StatType stat) => (double)entity.GetStat(stat);

	/// <summary>One attack's worth: charge up, fly, land.</summary>
	static void OneAttack() => GemsRig.Run(1.6);

	static int Main()
	{
		Plumbing();
		Shapes();
		Targeting();
		Statuses();
		Control();
		Auras();
		Levels();
		Specials();
		Clockwork();
		return bad;
	}

	static void Plumbing()
	{
		GemsRig.Clear();
		Monster dummy = GemsRig.Dummy(2, 0, 100);
		GemInstance gem = GemsRig.Gem(Def(AttackShape.Bolt, d => { d.CritChance = 1; d.CritDamage = 3; d.Element = E.Fire; }), 0, 0);
		int health = 0, hits = 0, landed = 0;
		bool rightHit = false;
		void Count(TowerDefence.Context.TriggerContext c) { if (c.Entity == dummy) health++; }
		void CountHit(TowerDefence.Context.TriggerContext c) { if (c.Entity == dummy) hits++; }
		void Landed(GemInstance by, EnemyDef def, ddouble amount, bool crit, Vector3 at) { landed++; rightHit = by == gem && Near((double)amount, 3) && crit && Near(at.x, 2); }
		Util.Events.EntityEventBus.Subscribe(TriggerType.OnCurrentValueDecreased, Count);
		Util.Events.EntityEventBus.Subscribe(TriggerType.OnHit, CountHit);
		GameEvents.HitLanded += Landed;
		OneAttack();
		T("a hit takes health once and is announced once", health == 1 && hits == 1 && landed == 1, $"{health} {hits} {landed}");
		T("a sure crit multiplies by crit damage, and HitLanded says who, how much and where", rightHit && Near(Lost(dummy), 3), $"{Lost(dummy)}");
		Util.Events.EntityEventBus.Unsubscribe(TriggerType.OnCurrentValueDecreased, Count);
		Util.Events.EntityEventBus.Unsubscribe(TriggerType.OnHit, CountHit);
		GameEvents.HitLanded -= Landed;

		GemsRig.Clear();
		Monster armoured = GemsRig.Dummy(2, 0, 1000, armour: 100, magicResist: 300);
		GemInstance fire = GemsRig.Gem(Def(AttackShape.Bolt, d => d.Element = E.Fire), 0, 0), earth = GemsRig.Gem(Def(AttackShape.Bolt, d => d.Element = E.Earth), 0, 1);
		OneAttack();
		T("fire is stopped by magic resistance, earth by armour", Near(GemsRig.DealtBy(fire), 0.25) && Near(GemsRig.DealtBy(earth), 0.5), $"{GemsRig.DealtBy(fire)} {GemsRig.DealtBy(earth)}");

		GemsRig.Clear();
		Monster weak = GemsRig.Dummy(2, 0, 2.5);
		int kills = 0;
		gem = GemsRig.Gem(Def(AttackShape.Bolt, d => d.AttacksPerSecond = 3), 0, 0);
		GemsRig.Tower(gem).SubscribeEvent(TriggerType.OnKill, c => { if (c.Target == weak) kills++; });
		GemsRig.Run(3);
		T("the killer is told once", weak.HasLeftField && kills == 1, $"{kills}");
	}

	static void Shapes()
	{
		(GemInstance gem, Monster[] near, Monster far) Group(GemDef def, float spacing = 0.5f, int count = 5)
		{
			GemsRig.Clear();
			Monster[] near = Enumerable.Range(0, count).Select(i => GemsRig.Dummy(1.5f + i * spacing, 0, 1000, ahead: 10 - i * spacing)).ToArray(); // first in line is furthest from the Core
			Monster far = GemsRig.Dummy(2, 6, 1000);
			return (GemsRig.Gem(def, 0, 0), near, far);
		}
		int Hit(Monster[] group) => group.Count(m => Lost(m) > 0);

		var (_, line, far) = Group(Def(AttackShape.Bolt));
		OneAttack();
		T("a bolt hits one", Hit(line) == 1 && Near(line.Sum(Lost), 1));

		(_, line, _) = Group(Def(AttackShape.Splash, d => d.Radius = 0.6));
		OneAttack();
		T("a splash hits its target in full and those beside it for less", line.Count(m => Near(Lost(m), 1)) == 1 && line.Count(m => Near(Lost(m), Balance.SplashShare)) == Hit(line) - 1 && Hit(line) is 2 or 3, string.Join(" ", line.Select(Lost)));

		(_, line, _) = Group(Def(AttackShape.Chain, d => { d.Radius = 0.7; d.Count = 2; }));
		OneAttack();
		T("a chain jumps on as often as it says, weaker each time", Hit(line) == 3 && Near(line.Sum(Lost), 1 + Balance.ChainKeeps + Balance.ChainKeeps * Balance.ChainKeeps), string.Join(" ", line.Select(Lost)));

		(_, line, far) = Group(Def(AttackShape.Beam));
		Monster aside = GemsRig.Dummy(2, 1, 1000, ahead: 20), behind = GemsRig.Dummy(-2, 0, 1000, ahead: 20);
		OneAttack();
		T("a beam goes through the whole line and nothing beside or behind it", Hit(line) == 5 && line.All(m => Near(Lost(m), 1)) && Lost(aside) == 0 && Lost(behind) == 0);

		(_, line, far) = Group(Def(AttackShape.Nova));
		behind = GemsRig.Dummy(-2, 0, 1000);
		OneAttack();
		T("a nova hits everything in range and nothing outside", Hit(line) == 5 && Lost(behind) > 0 && Lost(far) == 0);

		(_, line, _) = Group(Def(AttackShape.Volley, d => d.Count = 3));
		OneAttack();
		T("a volley picks different targets", Hit(line) == 3 && line.All(m => Lost(m) <= 1.0001), string.Join(" ", line.Select(Lost)));
		(_, line, _) = Group(Def(AttackShape.Volley, d => d.Count = 3), count: 1);
		OneAttack();
		T("and doesn't double up when there are too few", Near(Lost(line[0]), 1));

		(_, line, _) = Group(Def(AttackShape.Beam, d => d.Count = 3));
		OneAttack();
		T("several beams hit nobody twice", line.All(m => Lost(m) <= 1.0001));

		(_, line, _) = Group(Def(AttackShape.Support, d => d.Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.1 })));
		GemsRig.Run(5);
		T("a support gem never attacks", Hit(line) == 0);

		// The one it was thrown at dies on the way; the splash still comes down where that was.
		GemsRig.Clear();
		Monster doomed = GemsRig.Dummy(3.5f, 0, 1000, ahead: 1), beside = GemsRig.Dummy(3.5f, 0.4f, 1000, ahead: 9);
		GemInstance gem = GemsRig.Gem(Def(AttackShape.Splash, d => d.Radius = 1), 0, 0);
		GemsRig.Run(1.1);
		EntityManager.Despawn(doomed);
		GemsRig.Run(0.5);
		T("a splash lands even if its target is gone", Near(Lost(beside), Balance.SplashShare), $"{Lost(beside)}");
	}

	static void Targeting()
	{
		GemsRig.Clear();
		Monster close = GemsRig.Dummy(2, 0, 1000, ahead: 3), behind = GemsRig.Dummy(1, 0, 5000, ahead: 8);
		GemDef def = Def(AttackShape.Bolt);
		TowerController Aim(GemDef d) => EntityManager.GetTransform(GemsRig.Tower(GemsRig.Gem(d, 0, 0))).GetComponent<TowerController>();
		TowerController first = Aim(def), strongest = Aim(Def(AttackShape.Bolt, d => d.Targets = Tower.Targetting.strongest)), fresh = Aim(Def(AttackShape.Bolt, d => d.Targets = Tower.Targetting.fresh));
		GemsRig.Step();
		T("shoots whoever is closest to the Core", first.FindTarget().Monster == close);
		T("or the toughest, if that's its way", strongest.FindTarget().Monster == behind);
		close.ApplyStatus(StatusType.Poison, 0.0001, 5, fresh.tower);
		T("or one it hasn't afflicted yet", fresh.FindTarget().Monster == behind && first.FindTarget().Monster == close);
		close.Targetable = false;
		T("leaves alone what can't be targeted", first.FindTarget().Monster == behind);
		close.Targetable = true;
		close.TargetedLast = true;
		T("picks a decoy only when there's nothing else", first.FindTarget().Monster == behind);
		behind.Targetable = false;
		T("but then it does", first.FindTarget().Monster == close);

		GemsRig.Clear();
		Monster dummy = GemsRig.Dummy(2, 0, 1000);
		GemInstance gem = GemsRig.Gem(def, 0, 0);
		GemsRig.Tower(gem).Disabled = true;
		GemsRig.Run(3);
		T("doesn't fire while disabled", Lost(dummy) == 0);

		GemsRig.Clear();
		gem = GemsRig.Gem(def, 0, 0);
		GemsRig.Run(5);
		dummy = GemsRig.Dummy(2, 0, 1000);
		GemsRig.Run(0.4);
		double soon = Lost(dummy);
		GemsRig.Run(0.4);
		T("stays ready with nothing to shoot at, and saves up no more than one attack", Near(soon, 1) && Near(Lost(dummy), 1), $"{soon} {Lost(dummy)}");
	}

	static void Statuses()
	{
		GemsRig.Clear();
		Monster dummy = GemsRig.Dummy(2, 0, 1000);
		Tower source = GemsRig.Tower(GemsRig.Gem(Def(AttackShape.Support, d => d.Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.1 })), 0, 9));
		Tower other = GemsRig.Tower(GemsRig.Gem(Def(AttackShape.Support, d => d.Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.1 })), 0, 9));

		dummy.ApplyStatus(StatusType.Burn, 2, 3, source, E.Fire);
		GemsRig.Run(5);
		T("a burn deals its damage a second for as long as it lasts, then ends", Near(Lost(dummy), 6) && !dummy.ContainStatus(StatusType.Burn) && dummy.Statuses.Count == 0, $"{Lost(dummy)}");
		double before = Lost(dummy);
		for (int i = 0; i < 4; i++) dummy.ApplyStatus(StatusType.Burn, 2, 3, source, E.Fire);
		dummy.ApplyStatus(StatusType.Burn, 1, 3, other, E.Fire);
		GemsRig.Run(4);
		T("one gem's burns don't pile up, two gems' do", Near(Lost(dummy) - before, 9), $"{Lost(dummy) - before}");
		before = Lost(dummy);
		for (int i = 0; i < 9; i++) dummy.ApplyStatus(StatusType.Poison, 1, 2, source, E.Nature);
		GemsRig.Run(3);
		T("poison piles up, to a point", Near(Lost(dummy) - before, 2 * Balance.PoisonStacks), $"{Lost(dummy) - before}");
		before = Lost(dummy);
		dummy.ApplyStatus(StatusType.Burn, 10, 2, source, E.Fire);
		dummy.ApplyStatus(StatusType.Burn, 1, 2, source, E.Fire);
		GemsRig.Run(3);
		T("one big burn isn't kept going by small ones", Near(Lost(dummy) - before, 2), $"{Lost(dummy) - before}");

		GemsRig.Clear();
		Monster armoured = GemsRig.Dummy(2, 0, 1000, armour: 100, magicResist: 100);
		armoured.ApplyStatus(StatusType.Poison, 1, 2, source, E.Nature);
		GemsRig.Run(3);
		before = Lost(armoured);
		armoured.ApplyStatus(StatusType.Burn, 1, 2, source, E.Fire);
		GemsRig.Run(3);
		T("poison ignores armour, burn is stopped by magic resistance", Near(before, 2) && Near(Lost(armoured) - before, 1), $"{before} {Lost(armoured) - before}");

		GemsRig.Clear();
		Monster walker = GemsRig.Walker(new Vector3(0, 0, 0), new Vector3(20, 0, 0), speed: 1, armour: 100);
		walker.ApplyStatus(StatusType.Slow, 0.3, 2, source);
		walker.ApplyStatus(StatusType.Slow, 0.5, 1, other);
		double both = Stat(walker, StatType.Speed);
		GemsRig.Run(1.5);
		double one = Stat(walker, StatType.Speed);
		GemsRig.Run(1);
		T("only the strongest slow counts, and the weaker takes over when it ends", Near(both, 0.5) && Near(one, 0.7) && Near(Stat(walker, StatType.Speed), 1), $"{both} {one}");
		walker.ApplyStatus(StatusType.Slow, 0.99, 1, source);
		T("nothing is slowed past the cap", Near(Stat(walker, StatType.Speed), 1 - Balance.StatusCap(StatusType.Slow)));

		walker.ApplyStatus(StatusType.Weak, 0.5, 5, source);
		walker.ApplyStatus(StatusType.Blind, 0.5, 5, source);
		T("breaking halves armour, blinding halves the harm it does", Near(Stat(walker, StatType.Defence), 50) && Near(Stat(walker, StatType.Attack), 0.5));
		walker.CleanseStatus(StatusType.Weak);
		T("and it comes back whole", Near(Stat(walker, StatType.Defence), 100) && !walker.ContainStatus(StatusType.Weak));

		GemsRig.Clear();
		dummy = GemsRig.Dummy(2, 0, 1000);
		dummy.ApplyStatus(StatusType.Curse, 0.25, 9, source);
		GemsRig.Gem(Def(AttackShape.Bolt), 0, 0);
		OneAttack();
		T("a curse raises what everyone deals", Near(Lost(dummy), 1.25));

		GemsRig.Clear();
		Monster half = GemsRig.Walker(Vector3.zero, new Vector3(20, 0, 0), 1000, 1, resists: new[] { (StatusType.Slow, 0.5), (StatusType.Freeze, 1.0), (StatusType.Poison, 0.5) });
		half.ApplyStatus(StatusType.Slow, 0.4, 5, source);
		bool froze = half.ApplyStatus(StatusType.Freeze, 1, 2, source);
		half.ApplyStatus(StatusType.Poison, 2, 2, source);
		T("resistance weakens a status, and at 1 stops it", Near(Stat(half, StatType.Speed), 0.8) && !froze && !half.ContainStatus(StatusType.Freeze));
		GemsRig.Run(3);
		T("poison resistance cuts poison", Near(Lost(half), 2), $"{Lost(half)}");

		// What a gem's own hit leaves behind.
		GemsRig.Clear();
		dummy = GemsRig.Dummy(2, 0, 1000);
		int ticks = 0, on = 0, off = 0;
		void Ticked(GemInstance g, EnemyDef d, StatusType s, ddouble a, Vector3 at) => ticks++;
		void Turned(IEntity e, StatusType s, bool isOn) { if (isOn) on++; else off++; }
		GameEvents.StatusHurt += Ticked;
		GameEvents.StatusChanged += Turned;
		GemInstance burner = GemsRig.Gem(Def(AttackShape.Bolt, d => { d.AttacksPerSecond = 0.5; d.OnHits.Add(Hit(StatusType.Burn, 0.5, 1)); }), 0, 0);
		GemsRig.Run(3.8);
		T("a gem's burn is a share of its hit, credited to it and announced", Near(GemsRig.DealtBy(burner), 1.5) && ticks == 2 && on == 1 && off == 1, $"{GemsRig.DealtBy(burner)} {ticks} {on} {off}");
		GameEvents.StatusHurt -= Ticked;
		GameEvents.StatusChanged -= Turned;
	}

	static void Control()
	{
		/// Share of the time something spends unable to move with twenty gems all trying to hold it, every step.
		double Held(StatusType[] with, double resist)
		{
			GemsRig.Clear();
			Monster target = GemsRig.Walker(Vector3.zero, new Vector3(200, 0, 0), speed: 1, resists: with.Select(s => (s, resist)).ToArray());
			int held = 0, steps = 60 * 50;
			for (int i = 0; i < steps; i++)
			{
				foreach (StatusType status in with) target.ApplyStatus(status, 1, 2, null);
				if (Stat(target, StatType.Speed) == 0) held++;
				GemsRig.Step();
			}
			return held / (double)steps;
		}
		double frozen = Held(new[] { StatusType.Freeze }, 0), all = Held(new[] { StatusType.Freeze, StatusType.Stun, StatusType.Paralyse }, 0), boss = Held(new[] { StatusType.Freeze, StatusType.Stun }, 0.7);
		T("nothing can be frozen for good, however many try", frozen < 0.4 && all < 0.4, $"{frozen:P0}, {all:P0} with stuns on top");
		T("a boss resists most of it", boss < 0.2 && boss < frozen, $"{boss:P0}");

		GemsRig.Clear();
		Monster walker = GemsRig.Walker(Vector3.zero, new Vector3(200, 0, 0), speed: 1.2);
		for (int i = 0; i < 1500; i++) { walker.ApplyStatus(StatusType.Knockback, 1, 0, null); GemsRig.Step(); }
		float x = GemsRig.Where(walker).x;
		T("nothing can be pushed back for good either", x > 36 * 0.5 && x < 36, $"{x:0.0} of 36 tiles in 30 s");

		GemsRig.Clear();
		walker = GemsRig.Walker(Vector3.zero, new Vector3(20, 0, 0), speed: 1);
		GemsRig.Run(5);
		x = GemsRig.Where(walker).x;
		float left = Battlefield.Of(walker).Left;
		walker.ApplyStatus(StatusType.Knockback, 1.5, 0, null);
		GemsRig.Step();
		T("a push goes back along the road", Near(GemsRig.Where(walker).x, x - 1.5, 0.02) && Near(Battlefield.Of(walker).Left, left + 1.5, 0.02), $"{x} to {GemsRig.Where(walker).x}");
	}

	static void Auras()
	{
		GemAura attack = new GemAura { Stat = StatType.Attack, Value = 0.5, Radius = 2 };
		GemDef banner = Def(AttackShape.Support, d => d.Auras.Add(attack)), drum = Def(AttackShape.Support, d => d.Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.25, Radius = 2 }));
		GemDef fireOnly = Def(AttackShape.Support, d => d.Auras.Add(new GemAura { Stat = StatType.CritChance, Value = 0.2, Radius = 2, Element = E.Fire }));

		GemsRig.Clear();
		GemInstance bolt = GemsRig.Gem(Def(AttackShape.Bolt), 0, 0), first = GemsRig.Gem(banner, 1, 0), far = GemsRig.Gem(Def(AttackShape.Bolt), 5, 0);
		double Attack(GemInstance gem) => Stat(GemsRig.Tower(gem), StatType.Attack);
		T("an aura reaches its neighbour at once, without a tick, and nobody further off", Near(Attack(bolt), 1.5) && Near(Attack(far), 1));
		GemInstance second = GemsRig.Gem(banner, 0, 1);
		T("two of a kind count once", Near(Attack(bolt), 1.5));
		T("a gem gets nothing from its own aura, but does from another of its kind", GemsRig.Tower(first).TowerAuras.Count == 1);
		GemFactory.Remove(first);
		GemsRig.Run(1);
		T("when one leaves, the other carries on", Near(Attack(bolt), 1.5));
		GemInstance third = GemsRig.Gem(drum, 1, 0);
		T("different kinds add up rather than multiply", Near(Attack(bolt), 1.75), $"{Attack(bolt)}");
		GemFactory.Move(second, new Vector3(0, 0, 9));
		T("moving one away takes its bonus along", Near(Attack(bolt), 1.25), $"{Attack(bolt)}");
		GemFactory.Remove(third);
		T("nothing is left once it's gone", Near(Attack(bolt), 1) && GemsRig.Tower(bolt).TowerAuras.Count == 0);

		GemInstance high = GemsRig.Gem(banner, 1, 0, 101), low = GemsRig.Gem(banner, 0, 1, 1);
		T("the stronger of two of a kind is the one that counts", Near(Attack(bolt), 1 + 0.5 * Balance.AuraGrowth(101)), $"{Attack(bolt)}");
		low.Level = 401;
		GemFactory.ApplyLevel(low);
		T("levelling a support gem is felt by its neighbours", Near(Attack(bolt), 1 + 0.5 * Balance.AuraGrowth(401)), $"{Attack(bolt)}");

		GemsRig.Clear();
		GemInstance fire = GemsRig.Gem(Def(AttackShape.Bolt, d => d.Element = E.Fire), 0, 0), half = GemsRig.Gem(Def(AttackShape.Bolt, d => { d.Element = E.Ice; d.Secondary = E.Fire; }), 0, 1), ice = GemsRig.Gem(Def(AttackShape.Bolt, d => d.Element = E.Ice), 1, 1);
		GemsRig.Gem(fireOnly, 1, 0);
		double Crit(GemInstance gem) => Stat(GemsRig.Tower(gem), StatType.CritChance);
		T("an elemental aura asks for either element", Near(Crit(fire), 0.2) && Near(Crit(half), 0.2) && Crit(ice) == 0);
		Monster walker = GemsRig.Dummy(0.5f, 0.5f);
		GemsRig.Run(1);
		T("enemies get nothing from it", walker.TowerAuras.Count == 0);

		// The engine's own auras, which used to act on whoever cast them.
		BuffPlan ember = ScriptableObject.CreateInstance<BuffPlan>();
		ember.IsAura = true; ember.AuraRange = 3; ember.AuraTargets = AuraTargets.Towers; ember.AuraLingerDuration = 1;
		ember.Passives.Add(new TowerDefence.Entity.Skills.Passives.Passive(StatType.Range, 1.25f));
		GemsRig.Clear();
		bolt = GemsRig.Gem(Def(AttackShape.Bolt), 0, 0);
		Monster caster = GemsRig.Dummy(1, 0, 1000);
		caster.ApplyBuff(Buff.Create(ember, caster));
		AuraPropagationService.PropagateNow();
		T("an engine aura acts on who receives it", Near(Stat(GemsRig.Tower(bolt), StatType.Range), 5) && GemsRig.Tower(bolt).MonsterAuras.Count == 1 && Stat(caster, StatType.Range) == 0);
		GemFactory.Move(bolt, new Vector3(0, 0, 20));
		bool lingers = Near(Stat(GemsRig.Tower(bolt), StatType.Range), 5);
		GemsRig.Run(1.2);
		T("one that lingers wears off on time", lingers && Near(Stat(GemsRig.Tower(bolt), StatType.Range), 4));
		GemFactory.Move(bolt, Vector3.zero);
		caster.Die();
		GemsRig.Run(0.5);
		T("and it dies with its caster", Near(Stat(GemsRig.Tower(bolt), StatType.Range), 4));
	}

	static void Levels()
	{
		GemsRig.Clear();
		GemInstance gem = GemsRig.Gem(Def(AttackShape.Bolt), 0, 0);
		Tower tower = GemsRig.Tower(gem);
		TowerController controller = EntityManager.GetTransform(tower).GetComponent<TowerController>();
		tower.RegisterStatMod(new StatMod(2, StatType.Attack, MathOperation.Multiply));
		GemsRig.Run(0.5);
		double charge = controller.Charge;
		gem.Level = 11;
		GemFactory.ApplyLevel(gem);
		T("a level reaches the live gem, under its bonuses, and costs it no time", GemsRig.Tower(gem) == tower && controller.Charge == charge && charge > 0.4 && Near(Stat(tower, StatType.Attack), 2 * Math.Pow(Balance.GemAttackPerLevel, 10)));
		GemFactory.Move(gem, new Vector3(1, 0, 0));
		T("nor does moving", GemsRig.Tower(gem) == tower && controller.Charge == charge);
		tower.RegisterStatMod(new StatMod(2, StatType.AttackSpeed, MathOperation.Multiply));
		GemsRig.Dummy(2, 0, 1e9);
		GemsRig.Run(0.26);
		T("attack speed counts towards the attack already on its way", controller.Charge < charge);
		GemFactory.Remove(gem);
		T("a removed gem is off the field", GemFactory.TowerOf(gem) == null && tower.HasLeftField);
	}

	static void Specials()
	{
		GemDef With(string special, double value, int count, Action<GemDef> more = null, AttackShape shape = AttackShape.Bolt) =>
			Def(shape, d => { d.Special = special; d.SpecialValue = value; d.SpecialCount = count; d.AttacksPerSecond = 2; more?.Invoke(d); });

		/// Damage each of the first attacks does to a dummy that starts with this share of its health.
		List<double> Hits(GemDef def, int attacks, double health = 1, bool boss = false, Action setUp = null, float away = 2)
		{
			GemsRig.Clear();
			Monster dummy = GemsRig.Dummy(away, 0, 10000, boss: boss);
			dummy.StatBlock.Health.Current = 10000 * health;
			setUp?.Invoke();
			GemInstance gem = GemsRig.Gem(def, 0, 0);
			List<double> hits = new();
			void Landed(GemInstance by, EnemyDef d, ddouble amount, bool crit, Vector3 at) { if (by == gem) hits.Add((double)amount); }
			GameEvents.HitLanded += Landed;
			for (int i = 0; i < 2000 && hits.Count < attacks; i++) GemsRig.Step();
			GameEvents.HitLanded -= Landed;
			return hits;
		}
		bool Same(List<double> hits, params double[] expected) => hits.Count >= expected.Length && expected.Zip(hits, (e, h) => Near(h, e, 0.02)).All(ok => ok);
		string Show(List<double> hits) => string.Join(" ", hits.Select(h => h.ToString("0.##")));

		var healthy = Hits(With("execute", 2, 0), 1); var hurt = Hits(With("execute", 2, 0), 1, 0.2);
		T("execute: twice as hard once badly hurt", Same(healthy, 1) && Same(hurt, 2), Show(hurt));

		GemsRig.Clear();
		Monster prey = GemsRig.Dummy(2, 0, 100);
		prey.StatBlock.Health.Current = 11;
		GemsRig.Gem(With("reap", 0.12, 0), 0, 0);
		GemsRig.Run(1);
		T("reap: finishes off the nearly dead", prey.HasLeftField);
		T("reap: but only doubles against a boss", Same(Hits(With("reap", 0.12, 0), 2, 0.1, boss: true), 2, 2));

		T("charged: every third shot", Same(Hits(With("charged", 4, 3), 6), 1, 1, 4, 1, 1, 4));
		T("storm: every second attack strikes everything too", Same(Hits(With("storm", 1.5, 2), 3), 1, 1.5, 1) || Same(Hits(With("storm", 1.5, 2), 3), 1, 1, 1.5), Show(Hits(With("storm", 1.5, 2), 4)));
		T("meteor: every second shot brings one down", Hits(With("meteor", 2.5, 2), 3).Any(h => Near(h, 2.5)));
		T("focus: harder with each hit in a row, to a point", Same(Hits(With("focus", 0.5, 2), 4), 1, 1.5, 2, 2));
		T("first strike: the first hit is critical and harder", Same(Hits(With("first_strike", 2, 0), 3), 3, 1, 1));
		T("giant: more to bosses", Same(Hits(With("giant", 0.6, 0), 1, boss: true), 1.6) && Same(Hits(With("giant", 0.6, 0), 1), 1));
		T("sniper: more at a distance", Same(Hits(With("sniper", 1, 0), 1, away: 4), 2) && Same(Hits(With("sniper", 1, 0), 1, away: 1), 1.25));
		T("twin: a second attack along with the first", Hits(With("twin", 1, 0), 2).Count == 2 && GemsRig.Seconds < 0.8);
		T("devour: a bite of what's left, within reason", Same(Hits(With("devour", 0.01, 3), 2), 1, 3) && Near(Hits(With("devour", 0.0001, 3), 2)[1], 1, 0.01));

		T("opener: harder until a fifth of its health is gone", Same(Hits(With("opener", 2, 0), 1), 2) && Same(Hits(With("opener", 2, 0), 1, 0.79), 1));
		T("duel: more against one alone", Same(Hits(With("duel", 0.5, 0), 1), 1.5) && Same(Hits(With("duel", 0.5, 0), 1, setUp: () => GemsRig.Dummy(1, 1, 10000)), 1));
		var rolls = Hits(With("gamble", 3, 0), 60);
		T("gamble: anything from feeble to its best, and about the middle on average", rolls.Min() is > 0.39 and < 0.9 && rolls.Max() is > 2.4 and < 3.01 && Near(rolls.Average(), 1.7, 0.2), $"{rolls.Min():0.0} {rolls.Average():0.0} {rolls.Max():0.0}");
		T("patience: strength builds up while it waits", Same(Hits(With("patience", 1, 3, d => d.AttacksPerSecond = 0.5), 2).Skip(1).ToList(), 3) && Same(Hits(With("patience", 1, 1, d => d.AttacksPerSecond = 0.5), 2).Skip(1).ToList(), 2));

		int Shots(string special, double seconds)
		{
			GemsRig.Clear();
			GemsRig.Dummy(2, 0, 1e6);
			GemInstance gem = GemsRig.Gem(With(special, 0.1, 10, d => d.AttacksPerSecond = 1), 0, 0);
			GemsRig.Run(seconds);
			return (int)Math.Round(GemsRig.DealtBy(gem));
		}
		T("windup: faster with every shot in a row", Shots("windup", 10) >= Shots(null, 10) + 4, $"{Shots("windup", 10)} against {Shots(null, 10)}");

		GemsRig.Clear();
		Monster soft = GemsRig.Dummy(2, 0, 0.25, ahead: 1), next = GemsRig.Dummy(3, 0, 1000, ahead: 9), off = GemsRig.Dummy(2, 4, 1000, ahead: 9);
		GemsRig.Gem(With("overkill", 2, 0), 0, 0);
		GemsRig.Run(0.9);
		T("overkill: what's left over jumps to the next one, twice over", soft.HasLeftField && Near(Lost(next), 1.5) && Lost(off) == 0, $"{Lost(next)}");

		GemsRig.Clear();
		Monster charged = GemsRig.Dummy(2, 0, 1000, ahead: 1), beside = GemsRig.Dummy(2.8f, 0, 1000, ahead: 9);
		GemsRig.Gem(With("bomb", 1.5, 2, d => d.AttacksPerSecond = 1), 0, 0);
		GemsRig.Run(2.6);
		double early = Lost(beside);
		GemsRig.Run(0.8);
		T("bomb: goes off two seconds later, once, over everything near", early == 0 && Near(Lost(beside), 1.5), $"{early} {Lost(beside)}");

		double Among(string special, params E[] around)
		{
			GemsRig.Clear();
			GemsRig.Dummy(2, 0, 10000);
			(float x, float z)[] beside4 = { (-1, 0), (0, 1), (0, -1), (-1, 1), (-1, -1) };
			for (int k = 0; k < around.Length; k++) { E its = around[k]; GemsRig.Gem(Def(AttackShape.Support, d => { d.Element = its; d.Auras.Add(new GemAura { Stat = StatType.Range, Value = 0.01, Radius = 0.1 }); }), beside4[k].x, beside4[k].z); }
			GemInstance gem = GemsRig.Gem(With(special, 0.5, 3, d => d.Element = E.Fire), 0, 0);
			GemsRig.Run(0.9);
			return GemsRig.DealtBy(gem);
		}
		T("kin: more for each touching gem of its element, up to its limit", Near(Among("kin", E.Fire, E.Fire, E.Ice), 2) && Near(Among("kin", E.Fire, E.Fire, E.Fire, E.Fire), 2.5), $"{Among("kin", E.Fire, E.Fire, E.Ice)}");
		T("mosaic: more for each different element beside it", Near(Among("mosaic", E.Fire, E.Fire, E.Ice), 2) && Near(Among("mosaic", E.Fire, E.Dark, E.Ice, E.Water), 2.5), $"{Among("mosaic", E.Fire, E.Fire, E.Ice)}");

		double Afflicted(string special, StatusType status)
		{
			GemsRig.Clear();
			Monster dummy = GemsRig.Dummy(2, 0, 10000);
			dummy.ApplyStatus(status, 0.2, 30, null);
			GemInstance gem = GemsRig.Gem(With(special, 1.5, 0), 0, 0);
			GemsRig.Run(0.9);
			return GemsRig.DealtBy(gem);
		}
		T("afflicted: more to anything suffering", Near(Afflicted("afflicted", StatusType.Weak), 1.5));
		T("shatter: more to the slowed, not to the merely poisoned", Near(Afflicted("shatter", StatusType.Slow), 1.5) && Near(Afflicted("shatter", StatusType.Weak), 1));

		GemsRig.Clear();
		Monster plated = GemsRig.Dummy(2, 0, 1000, armour: 900, magicResist: 900);
		GemsRig.Gem(With("pierce", 0, 0), 0, 0);
		GemsRig.Run(0.9);
		T("pierce: armour counts for nothing", Near(Lost(plated), 1));

		GemsRig.Clear();
		Monster bomb = GemsRig.Dummy(2, 0, 0.5, ahead: 1), bystander = GemsRig.Dummy(2.8f, 0, 1000, ahead: 9);
		GemsRig.Gem(With("burst", 1.5, 0, d => d.OnHits.Add(Hit(StatusType.Poison, 0.0001, 5))), 0, 0);
		GemsRig.Run(0.9);
		T("burst: what it kills goes off and spreads its statuses", bomb.HasLeftField && Near(Lost(bystander), 1.5) && bystander.ContainStatus(StatusType.Poison), $"{Lost(bystander)}");

		GemsRig.Clear();
		for (int i = 0; i < 3; i++) GemsRig.Dummy(2, 0, 0.5, ahead: 1);
		GemInstance grower = GemsRig.Gem(With("grow", 0.1, 2), 0, 0);
		GemsRig.Run(2.2);
		Monster last = GemsRig.Dummy(2, 0, 1000);
		GemsRig.Run(0.5);
		T("grow: stronger with every kill, up to its limit", Near(Lost(last), 1.2), $"{Lost(last)}");

		GemsRig.Clear();
		for (int i = 0; i < 3; i++) GemsRig.Dummy(2, 0, 0.5, ahead: 1);
		GemInstance phoenix = GemsRig.Gem(With("frenzy", 0.5, 2), 0, 0);
		GemsRig.Run(2);
		double fast = Stat(GemsRig.Tower(phoenix), StatType.AttackSpeed);
		GemsRig.Run(5);
		T("frenzy: kills speed it up for a while", Near(fast, 4) && Near(Stat(GemsRig.Tower(phoenix), StatType.AttackSpeed), 2), $"{fast}");

		GemsRig.Clear();
		for (int i = 0; i < 5; i++) GemsRig.Dummy(2, 0, 1e6);
		GemInstance crowd = GemsRig.Gem(With("crowd", 0.1, 3), 0, 0);
		GemsRig.Run(0.5);
		T("crowd: faster for each enemy in range, up to its limit", Near(Stat(GemsRig.Tower(crowd), StatType.AttackSpeed), 2.6));

		T("loner: harder alone, not in company", Same(Hits(With("loner", 0.6, 0), 1), 1.6) && Same(Hits(With("loner", 0.6, 0), 1, setUp: () => GemsRig.Gem("ruby", 1, 1)), 1), Show(Hits(With("loner", 0.6, 0), 1)));
		T("mimic: borrows from the strongest neighbour", Same(Hits(With("mimic", 0.5, 0), 1, setUp: () => GemsRig.Gem(Def(AttackShape.Bolt, d => { d.Range = 1; d.Power *= 10; }), 0, 1)), 5));

		GemsRig.Clear();
		Monster atGate = GemsRig.Dummy(2, 0, 1000, ahead: 3), outside = GemsRig.Dummy(2, 0, 1000, ahead: 9);
		GemsRig.Gem(With("sentinel", 0.8, 0, shape: AttackShape.Nova), 0, 0);
		GemsRig.Run(0.6);
		T("sentinel: harder on what's close to the Core", Near(Lost(atGate), 1.8) && Near(Lost(outside), 1));

		GemsRig.Clear();
		Monster rich = GemsRig.Dummy(2, 0, 1000);
		GemsRig.Gem(With("bounty", 0.2, 0), 0, 0);
		GemsRig.Gem(With("bounty", 0.5, 0), 0, 1);
		GemsRig.Run(3);
		T("bounty: worth more gold, and only the best offer counts", Near(Stat(rich, StatType.Reward), 15), $"{Stat(rich, StatType.Reward)}");

		GemsRig.Clear();
		Monster target = GemsRig.Dummy(2, 0, 1000);
		GemInstance lava = GemsRig.Gem(With("pool", 0.5, 2, d => { d.Radius = 1; d.AttacksPerSecond = 0.4; }, AttackShape.Splash), 0, 0);
		GemsRig.Run(4.9);
		T("pool: the ground goes on hurting for as long as it says", Near(Lost(target), 2, 0.1), $"{Lost(target)}");

		GemsRig.Clear();
		Monster leader = GemsRig.Walker(new Vector3(0, 0, 1), new Vector3(20, 0, 1), speed: 0.0001), rear = GemsRig.Walker(new Vector3(0, 0, 1), new Vector3(20, 0, 1), speed: 0.0001);
		EntityManager.GetTransform(rear).GetComponent<MonsterController>();
		Monster front = GemsRig.Walker(new Vector3(0, 0, 1), new Vector3(20, 0, 1), speed: 1);
		GemsRig.Run(1.5);
		double was = GemsRig.Where(front).x;
		front.StatBlock.SetStat(StatType.Speed, 0.0001);
		leader.TargetedLast = front.TargetedLast = true; // So that it aims at the one behind.
		GemsRig.Gem(With("gather", 1, 0), 0.5f, 0);
		GemsRig.Run(0.9);
		T("gather: drags the front back to the rest", GemsRig.Where(front).x < was - 0.8, $"{was:0.00} to {GemsRig.Where(front).x:0.00}");

		GemsRig.Clear();
		Monster runner = GemsRig.Walker(new Vector3(-1, 0, 1), new Vector3(20, 0, 1), speed: 1);
		GemsRig.Gem(With("tidal", 1, 2), 1, 0);
		float furthest = 0; bool pushed = false;
		for (int i = 0; i < 80; i++) { GemsRig.Step(); float x = GemsRig.Where(runner).x; if (x < furthest - 0.5f) pushed = true; furthest = Math.Max(furthest, x); }
		T("tidal: every second attack washes them back", pushed);

		GemsRig.Clear();
		Monster stopped = GemsRig.Walker(new Vector3(0, 0, 1), new Vector3(20, 0, 1), speed: 1);
		GemsRig.Gem(With("timestop", 1, 2, d => d.Auras.Add(new GemAura { Stat = StatType.Attack, Value = 0.1 }), AttackShape.Support), 1, 0);
		GemsRig.Run(1.9);
		double walking = Stat(stopped, StatType.Speed);
		GemsRig.Run(0.3);
		T("timestop: stops everything in range when its time comes", walking == 1 && Stat(stopped, StatType.Speed) == 0);

		GemsRig.Clear();
		Monster big = GemsRig.Dummy(2, 0, 5000, ahead: 9), small = GemsRig.Dummy(2, 0, 1000, ahead: 1);
		GemsRig.Gem(With("judgement", 8, 2, d => d.AttacksPerSecond = 0.4), 0, 0);
		GemsRig.Run(2.2);
		T("judgement: a pillar on the toughest", Near(Lost(big), 8) && Lost(small) == 0, $"{Lost(big)} {Lost(small)}");

		string[] keys = GemSpecials.Keys.ToArray();
		T("every gem in the table can be put on the field and fight", GemLibrary.All.All(def =>
		{
			GemsRig.Clear();
			for (int i = 0; i < 4; i++) GemsRig.Dummy(1.2f, i * 0.2f, i == 0 ? 1 : 1e9);
			GemInstance gem = GemsRig.Gem(def.Id, 0, 0);
			GemsRig.Run(4);
			bool fought = GemsRig.DealtBy(gem) > 0;
			if (fought != def.Shoots) Console.WriteLine($"     FAIL {def.Id}");
			return fought == def.Shoots;
		}));
	}

	static void Clockwork()
	{
		(double dealt, int left, int objects) Fight(int stepsPerFrame, int extraFrames)
		{
			GemsRig.Clear(7);
			GemsRig.StepsPerFrame = stepsPerFrame;
			string[] team = { "ruby", "topaz", "opal", "garnet", "prism", "phoenix_ruby", "singularity", "celestine", "beryl", "serpentine" };
			for (int i = 0; i < team.Length; i++) GemsRig.Gem(team[i], 3 + i, i % 2 * 2 - 1);
			List<Monster> wave = Enumerable.Range(0, 30).Select(i => GemsRig.Walker(new Vector3(-i * 0.6f, 0, 0), new Vector3(16, 0, 0), 400 + 40 * i, 1.2)).ToList();
			for (int i = 0; i < 1500 / (stepsPerFrame * 5); i++)
			{
				GemsRig.Step(stepsPerFrame * 5);
				for (int frame = 0; frame < extraFrames; frame++) foreach (GameObject go in World.All.ToList()) foreach (Component part in go.comps.ToList()) if (part is TowerDefence.Projectile.ProjectileController or GemBody) part.GetType().GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(part, null);
			}
			GemsRig.StepsPerFrame = 1;
			return (GemsRig.Dealt.Values.Sum(), wave.Count(m => !m.HasLeftField), World.All.Count);
		}
		var once = Fight(1, 0); var triple = Fight(3, 0); var smooth = Fight(1, 2);
		T("the same fight at 1x, at 3x and at a high frame rate", Near(once.dealt, triple.dealt, 1e-9) && once.left == triple.left && Near(once.dealt, smooth.dealt, 1e-9), $"{once.dealt:0} {triple.dealt:0} {smooth.dealt:0}");
		T("shots are reused", Math.Abs(triple.objects - smooth.objects) < 10, $"{once.objects} then {smooth.objects} objects");
	}
}
