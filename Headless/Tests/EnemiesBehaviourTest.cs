using System;
using System.Collections.Generic;
using System.Linq;
using GemTD;
using TowerDefence.Entity;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;
using static EnemiesRig;

/// <summary>Every trick in the enemy table, shown doing what its blurb says.</summary>
static class EnemiesBehaviourTest
{
	static bool Near(double a, double b, double within = 0.01) => Math.Abs(a - b) <= within;
	static double Range(Tower t) => (double)t.GetStat(StatType.Range);
	static double Rate(Tower t) => (double)t.GetStat(StatType.AttackSpeed);
	static EnemyDef Def(string id) => EnemyLibrary.Get(id);

	/// <summary>Share of its health one hit took.</summary>
	static double Took(EnemyUnit unit, double share, ElementType element = ElementType.None, Tower from = null, params Tag[] tags)
	{
		double before = unit.HealthFraction;
		Hit(unit, share, element, from, tags);
		return before - unit.HealthFraction;
	}

	static double Travelled(EnemyUnit unit, double seconds)
	{
		float before = unit.Body.RemainingDistance;
		Seconds(seconds);
		return before - unit.Body.RemainingDistance;
	}

	static List<EnemyUnit> Live(string id = null) => EnemyField.Units.Where(u => !u.HasLeft && (id == null || u.Def.Id == id)).ToList();

	static void Test(string name, Func<bool> body)
	{
		Boot();
		bool ok;
		string detail = "";
		try { ok = body(); }
		catch (Exception e) { ok = false; detail = e.ToString(); }
		T(name, ok, detail);
	}

	static int Main()
	{
		EnemyFx.Enabled = true;
		Movement();
		Defence();
		Support();
		Hexing();
		Bodies();
		Bosses();
		Affixes();
		Looks();
		Clear();
		return Bad;
	}

	static void Movement()
	{
		Test("Carrot Charger: sprints for three seconds, then walks", () =>
		{
			EnemyUnit carrot = Spawn("carrot_charger");
			return Near(Travelled(carrot, 2.5), 2.5 * 1.1 * 2.2, 0.1) && Travelled(carrot, 1) > 0 && Near(Travelled(carrot, 2), 2.2, 0.1);
		});
		Test("Dire Wolf: faster with the pack beside it", () =>
		{
			EnemyUnit alone = Spawn("dire_wolf");
			Seconds(1);
			float solo = alone.Body.CurrentSpeed();
			for (int i = 0; i < 3; i++) Spawn("dire_wolf", seed: i, ahead: (float)(30 - alone.Body.RemainingDistance));
			Seconds(0.6);
			return Near(solo, 1.6) && Near(alone.Body.CurrentSpeed(), 1.6 * 1.18);
		});
		Test("Hellhound: runs in a pack, and burns the Core for double", () =>
		{
			EnemyUnit a = Spawn("hellhound"); Spawn("hellhound", seed: 3);
			Seconds(0.6);
			return a.Body.CurrentSpeed() > 1.65 && Near((double)a.Monster.GetStat(StatType.Attack), 2);
		});
		Test("Mushroom Hopper: sits, then hops", () =>
		{
			EnemyUnit hopper = Spawn("mushroom_hopper");
			int still = 0, moving = 0;
			for (int i = 0; i < 200; i++) { double d = Travelled(hopper, 0.02); if (d < 1e-4) still++; else if (d > 0.04) moving++; }
			return still > 80 && moving > 60 && still + moving == 200;
		});
		Test("Moray Eel: bursts forward now and then", () =>
		{
			EnemyUnit eel = Spawn("moray_eel");
			int fast = 0;
			for (int i = 0; i < 300; i++) { Step(); if (eel.Body.CurrentSpeed() > 2.5) fast++; }
			return fast > 60 && fast < 130;
		});
		Test("Attic Rat: fits and starts, and gnaws for double", () =>
		{
			EnemyUnit rat = Spawn("attic_rat");
			HashSet<double> speeds = new();
			for (int i = 0; i < 200; i++) { Step(); speeds.Add(Math.Round(rat.Body.CurrentSpeed(), 2)); }
			return speeds.Count == 2 && Near((double)rat.Monster.GetStat(StatType.Attack), 2);
		});
		Test("Hammer Shark: stops, then charges, and nothing slows it while it does", () =>
		{
			EnemyUnit shark = Spawn("hammer_shark");
			bool stopped = Until(() => shark.Body.CurrentSpeed() == 0, 6);
			bool charged = Until(() => shark.Body.CurrentSpeed() > 2.5, 1.2);
			shark.Monster.RegisterStatMod(new StatMod(0.1, StatType.Speed, MathOperation.Multiply));
			bool unslowed = shark.Body.CurrentSpeed() > 2.5;
			Seconds(2);
			return stopped && charged && unslowed && shark.Body.CurrentSpeed() < 0.5 && Signals.ContainsKey("windup");
		});
		Test("Bust Roller: gathers speed until something slows it", () =>
		{
			EnemyUnit bust = Spawn("bust_roller", route: Route((0, 0), (90, 0)));
			Seconds(8);
			float rolling = bust.Body.CurrentSpeed();
			StatMod slow = new StatMod(0.7, StatType.Speed, MathOperation.Multiply);
			bust.Monster.RegisterStatMod(slow);
			Step(2);
			bust.Monster.DeregisterStatMod(slow);
			Step();
			return rolling > 1.6 && bust.Body.CurrentSpeed() < 0.85;
		});
		Test("Buzz Fly: leaves its line to both sides, and still arrives", () =>
		{
			EnemyUnit fly = Spawn("buzz_fly");
			float left = 0, right = 0;
			for (int i = 0; i < 200; i++) { Step(); left = Math.Min(left, fly.Position.z); right = Math.Max(right, fly.Position.z); }
			return left < -0.5 && right > 0.5 && Until(() => Leaked == 1, 40);
		});
		Test("Imp: blinks ahead", () =>
		{
			EnemyUnit imp = Spawn("imp");
			double best = 0;
			for (int i = 0; i < 200; i++) best = Math.Max(best, Travelled(imp, 0.02));
			return Near(best, 1.6 + 1.2 * 0.02, 0.05);
		});
		Test("A blink never lands in the Core", () =>
		{
			EnemyUnit imp = Spawn("imp", ahead: 28.5f);
			for (int i = 0; i < 5; i++) imp.Body.Leap(5);
			return !imp.HasLeft && imp.Body.RemainingDistance >= 0.95f;
		});
		Test("Jack-in-the-Box: springs four tiles ahead, once", () =>
		{
			EnemyUnit jack = Spawn("jack_in_box");
			SetHealth(jack, 0.55);
			double sprung = Travelled(jack, 0.02);
			SetHealth(jack, 0.3);
			return Near(sprung, 4, 0.1) && Travelled(jack, 0.02) < 0.1;
		});
		Test("Coin Mimic: bolts when hit, and is worth four", () =>
		{
			EnemyUnit mimic = Spawn("coin_mimic");
			Step();
			float before = mimic.Body.CurrentSpeed();
			Hit(mimic, 0.1);
			Step();
			return Near(mimic.Body.CurrentSpeed(), before * 1.9) && Near((double)mimic.Monster.GetStat(StatType.Reward), 4);
		});
		Test("Saw Roller: speeds up past a rock", () =>
		{
			FakeBoard board = new FakeBoard();
			Game.Board = board;
			EnemyUnit saw = Spawn("saw_roller");
			Seconds(0.5);
			float before = saw.Body.CurrentSpeed();
			board.Rocks.Add(new Vector2Int(3, 1));
			bool sped = Until(() => saw.Body.CurrentSpeed() > before * 1.4, 3);
			return Near(before, 1.5) && sped && Until(() => Near(saw.Body.CurrentSpeed(), 1.5), 4) && board.Rocks.Count == 1;
		});
		Test("Flyers go straight for the Core, whatever the road does", () =>
		{
			EnemyUnit bat = Spawn("gloom_bat", route: Bent), spear = Spawn("jungle_spearman", route: Bent);
			double straight = Math.Sqrt(14 * 14 + 12 * 12);
			return Near(bat.Body.RemainingDistance, straight, 0.05) && spear.Body.RemainingDistance > 40 && Until(() => bat.HasLeft, straight / 1.35 + 0.2) && Leaked == 1;
		});
		Test("Vulture, Snow Hare, Guard Dog: fast", () => Def("vulture").Speed >= 2 && Def("snow_hare").Speed >= 2.2 && Def("guard_dog").Speed >= 1.9);
		Test("Robot Walker can't be slowed, Frostling can't be frozen, Woolly Mammoth neither, nor pushed", () =>
		{
			EnemyUnit robot = Spawn("robot_walker"), frostling = Spawn("frostling"), mammoth = Spawn("woolly_mammoth", ahead: 5), spear = Spawn("jungle_spearman", ahead: 5);
			mammoth.Body.PushBack(2);
			spear.Body.PushBack(2);
			return robot.Monster.StatusResist(StatusType.Slow) == 1 && frostling.Monster.StatusResist(StatusType.Freeze) == 1 && frostling.Monster.StatusResist(StatusType.Slow) == 0
				&& new[] { StatusType.Slow, StatusType.Freeze, StatusType.Stun, StatusType.Knockback }.All(s => mammoth.Monster.StatusResist(s) == 1)
				&& Near(mammoth.Body.RemainingDistance, 25) && Near(spear.Body.RemainingDistance, 27);
		});
		Test("A push follows the road back round a corner", () =>
		{
			EnemyUnit spear = Spawn("jungle_spearman", route: Bent, ahead: 11.5f);
			spear.Body.PushBack(3);
			return Near(spear.Position.x, 8.5) && Near(spear.Position.z, 0) && Travelled(spear, 1) > 1;
		});
	}

	static void Defence()
	{
		Test("Dune Viper: out of reach while it's under", () =>
		{
			EnemyUnit viper = Spawn("dune_viper");
			bool under = Until(() => !viper.Monster.Targetable, 5);
			double hit = Took(viper, 0.2);
			double poison = Took(viper, 0.1, ElementType.None, null, Tag.OverTime);
			bool up = Until(() => viper.Monster.Targetable, 1.5);
			return under && hit == 0 && poison > 0.09 && up && Took(viper, 0.2) > 0.15;
		});
		Test("Sheet Ghost: slips out of reach and back", () =>
		{
			EnemyUnit ghost = Spawn("sheet_ghost");
			int gone = 0;
			for (int i = 0; i < 500; i++) { Step(); if (!ghost.Monster.Targetable) gone++; }
			return gone > 100 && gone < 220;
		});
		Test("Frost Owl: seen only from close by, then by everyone", () =>
		{
			EnemyUnit owl = Spawn("frost_owl");
			Tower far = Tower(12, 0, range: 30);
			Seconds(1);
			bool hidden = !owl.Monster.Targetable;
			bool seen = Until(() => owl.Monster.Targetable, 9);
			return hidden && seen && EnemyField.DistanceTo(far, owl.Position) < 2.4;
		});
		Test("Onion Weeper: a hit takes one layer at most", () =>
		{
			EnemyUnit onion = Spawn("onion_weeper");
			double a = Took(onion, 5), b = Took(onion, 5), c = Took(onion, 0.1);
			bool shielded = a == 0 && b == 0 && c == 0 && onion.ShieldFraction > 0.1;
			Took(onion, 5);
			return shielded && onion.ShieldFraction == 0 && Took(onion, 0.2) > 0.15;
		});
		Test("Octo Brawler: eight shields, eight hits", () =>
		{
			EnemyUnit octo = Spawn("octo_brawler");
			for (int i = 0; i < 8; i++) if (Took(octo, 1) != 0) return false;
			Took(octo, 1.2);
			return octo.HasLeft;
		});
		Test("Royal Centipede: no hit takes more than a fifth", () =>
		{
			EnemyUnit centipede = Spawn("royal_centipede");
			for (int i = 0; i < 4; i++) if (!Near(Took(centipede, 50), 0.2, 1e-6)) return false;
			Took(centipede, 50);
			return centipede.HasLeft;
		});
		Test("An element it's weak to doesn't get round a cap, and a dodged hit costs no layer", () =>
		{
			EnemyUnit centipede = Spawn("royal_centipede"), octo = Spawn("octo_brawler", affixes: "elusive");
			for (int i = 0; i < 4; i++) if (!Near(Took(centipede, 50, ElementType.Fire), 0.2, 1e-6)) return false;
			int landed = 0;
			for (int i = 0; i < 10; i++) if (!Hit(octo, 1).Evaded) landed++;
			return landed == 8 && octo.HealthFraction == 1 && octo.ShieldFraction == 0;
		});
		Test("Riot Shield: stops seven tenths from the front, nothing from behind", () =>
		{
			EnemyUnit riot = Spawn("riot_shield", ahead: 5);
			Step(5);
			Tower ahead = Tower(8, 1), behind = Tower(2, 1);
			return Near(Took(riot, 0.2, ElementType.None, ahead), 0.06) && Near(Took(riot, 0.2, ElementType.None, behind), 0.2);
		});
		Test("Column Crawler: everything bounces off while it's tucked in", () =>
		{
			EnemyUnit crawler = Spawn("column_crawler");
			int bounced = 0, landed = 0;
			for (int i = 0; i < 40; i++) { Seconds(0.2); if (Hit(crawler, 0.001).Evaded) bounced++; else landed++; }
			return bounced >= 8 && landed >= 20;
		});
		Test("Gold Centurion blocks every third hit, Reef Crab every fifth", () =>
		{
			EnemyUnit centurion = Spawn("gold_centurion"), crab = Spawn("reef_crab");
			string a = "", b = "";
			for (int i = 0; i < 15; i++) { a += Hit(centurion, 0.01).Evaded ? "x" : "."; b += Hit(crab, 0.01).Evaded ? "x" : "."; }
			return a == "..x..x..x..x..x" && b == "....x....x....x";
		});
		Test("Midas Priest: harder with every hit", () =>
		{
			EnemyUnit priest = Spawn("midas_priest");
			double first = Took(priest, 0.02);
			for (int i = 0; i < 25; i++) Hit(priest, 0.01);
			return first > 0.0199 && Took(priest, 0.02) < 0.0095;
		});
		Test("Brute Demon: faster with every hit, up to a point", () =>
		{
			EnemyUnit brute = Spawn("brute_demon");
			for (int i = 0; i < 4; i++) Hit(brute, 0.01);
			Step();
			float some = brute.Body.CurrentSpeed();
			for (int i = 0; i < 40; i++) Hit(brute, 0.001);
			Step();
			return Near(some, 0.9 * 1.2) && Near(brute.Body.CurrentSpeed(), 0.9 * 1.8);
		});
		Test("Puffer: hurt, it slows and hardens", () =>
		{
			EnemyUnit puffer = Spawn("puffer");
			double before = Took(puffer, 0.1);
			SetHealth(puffer, 0.6);
			Step(2);
			return Near(before, 0.1) && Near(Took(puffer, 0.1), 0.1 / 1.7, 0.002) && Near(puffer.Body.CurrentSpeed(), 1.15 * 0.75);
		});
		Test("Pumpkin Knight: the rind comes off at half health", () =>
		{
			EnemyUnit knight = Spawn("pumpkin_knight");
			double before = Took(knight, 0.1);
			SetHealth(knight, 0.49);
			Step(2);
			return Near(before, 0.1 / 1.9, 0.002) && Took(knight, 0.1) > 0.085 && knight.Body.CurrentSpeed() > 1.05;
		});
		Test("Creepy Doll: stands still while it's shot, but not for ever", () =>
		{
			EnemyUnit doll = Spawn("creepy_doll");
			double free = Travelled(doll, 1);
			double held = 0;
			double hard = 0;
			for (int i = 0; i < 10; i++) { hard = Took(doll, 0.01); held += Travelled(doll, 0.2); }
			for (int i = 0; i < 40; i++) { Hit(doll, 0.001); Seconds(0.1); }
			double later = 0;
			for (int i = 0; i < 10; i++) { Hit(doll, 0.001); later += Travelled(doll, 0.1); }
			return free > 1.4 && held < 0.05 && Near(hard, 0.007, 0.0005) && later > 1.3;
		});
		Test("Nano Swarm: rebuilds when left alone, not under fire", () =>
		{
			EnemyUnit swarm = Spawn("nano_swarm");
			SetHealth(swarm, 0.3);
			for (int i = 0; i < 10; i++) { Hit(swarm, 0.0001); Seconds(0.5); }
			double fire = swarm.HealthFraction;
			Seconds(4);
			return Near(fire, 0.3) && swarm.HealthFraction > 0.55;
		});
		Test("Mummy: heals all the time", () =>
		{
			EnemyUnit mummy = Spawn("mummy");
			SetHealth(mummy, 0.5);
			Seconds(4);
			return Near(mummy.HealthFraction, 0.5 + 4 * 0.035, 0.012);
		});
		Test("Drowned Sailor and Sand Golem: get up once", () =>
		{
			foreach (string id in new[] { "drowned_sailor", "sand_golem" })
			{
				EnemyUnit unit = Spawn(id);
				Hit(unit, 100);
				if (unit.HasLeft || unit.Monster.Targetable || Travelled(unit, 0.5) != 0 || Took(unit, 1) != 0) return false;
				Seconds(2);
				if (!unit.Monster.Targetable || unit.HealthFraction < 0.39 || unit.HealthFraction > 0.51) return false;
				Hit(unit, 100);
				if (!unit.HasLeft) return false;
			}
			return Killed == 2;
		});
		Test("Damned Soul: the first hit of each gem goes through it", () =>
		{
			EnemyUnit soul = Spawn("damned_soul");
			Tower a = Tower(1, 1), b = Tower(1, 2);
			return Took(soul, 0.1, ElementType.None, a) == 0 && Took(soul, 0.1, ElementType.None, a) > 0.09 && Took(soul, 0.1, ElementType.None, b) == 0 && Took(soul, 0.1, ElementType.None, b) > 0.09;
		});
		Test("Dust Djinn and Scout Drone: dodge their share, but not while blinded", () =>
		{
			EnemyUnit djinn = Spawn("dust_djinn"), drone = Spawn("scout_drone");
			int a = 0, b = 0;
			for (int i = 0; i < 100; i++) { if (Hit(djinn, 0.001).Evaded) a++; if (Hit(drone, 0.001).Evaded) b++; }
			return a is >= 29 and <= 31 && b is >= 19 and <= 21 && !Enumerable.Range(0, 20).Any(_ => Hit(djinn, 0.0001, ElementType.None, null, Tag.OverTime).Evaded);
		});
		Test("Aurora Wisp: one weakness at a time, and it moves on", () =>
		{
			EnemyUnit wisp = Spawn("aurora_wisp");
			ElementType[] cycle = { ElementType.Fire, ElementType.Electric, ElementType.Dark };
			HashSet<ElementType> weak = new();
			Seconds(0.5);
			for (int i = 0; i < 3; i++)
			{
				ElementType now = cycle.Single(e => wisp.WeaknessTo(e) > 1);
				if (cycle.Count(e => wisp.WeaknessTo(e) == 0.5) != 2) return false;
				weak.Add(now);
				Seconds(3.5);
			}
			return weak.Count == 3;
		});
		Test("Amorph: gets used to what hurts it most", () =>
		{
			EnemyUnit amorph = Spawn("amorph");
			double first = Took(amorph, 0.05, ElementType.Fire);
			Seconds(2.6);
			double used = Took(amorph, 0.05, ElementType.Fire), other = Took(amorph, 0.05, ElementType.Ice);
			return Near(first, 0.05) && Near(used, 0.025) && Near(other, 0.05);
		});
		Test("Mirror Self: shrugs off the element that hit it last", () =>
		{
			EnemyUnit self = Spawn("mirror_self");
			return Near(Took(self, 0.05, ElementType.Fire), 0.05) && Near(Took(self, 0.05, ElementType.Fire), 0.0225) && Near(Took(self, 0.05, ElementType.Ice), 0.05) && Near(Took(self, 0.05, ElementType.Fire), 0.05);
		});
		Test("Lava Slug: fire heals it", () =>
		{
			EnemyUnit slug = Spawn("lava_slug");
			SetHealth(slug, 0.5);
			Hit(slug, 0.05, ElementType.Fire);
			double healed = slug.HealthFraction;
			Hit(slug, 100, ElementType.Fire);
			return Near(healed, 0.525, 0.001) && slug.HealthFraction < 0.6 && Took(slug, 0.1, ElementType.Ice) > 0.1;
		});
		Test("Jelly Drifter: electric does nothing at all", () => Took(Spawn("jelly_drifter"), 5, ElementType.Electric) == 0);
		Test("Chimera: fire head, then ice, then nature", () =>
		{
			EnemyUnit chimera = Spawn("chimera");
			Heads heads = chimera.Find<Heads>();
			List<ElementType> fronts = new();
			foreach (double health in new[] { 1, 0.6, 0.3 })
			{
				SetHealth(chimera, health);
				Step();
				ElementType front = heads.Front;
				fronts.Add(front);
				double resisted = Took(chimera, 0.02, front), plain = Took(chimera, 0.02, ElementType.Electric);
				if (!Near(resisted / plain, 0.25, 0.01)) return false;
			}
			return fronts.SequenceEqual(new[] { ElementType.Fire, ElementType.Ice, ElementType.Nature });
		});
		Test("Stone and steel stop plain hits, not magic", () =>
			new[] { "stag_beetle", "gilded_statue", "temple_guardian" }.All(id => Took(Spawn(id), 0.1) < 0.05 && Near(Took(Spawn(id), 0.1, ElementType.None, null, Tag.Magic), 0.1)));
		Test("Faceless: only shot when there's nobody else", () =>
		{
			EnemyUnit faceless = Spawn("faceless", ahead: 3), spear = Spawn("jungle_spearman", ahead: 1);
			Gun gun = AddGun(2, 1, 0.01, range: 5);
			return gun.Target() == spear && Kill(spear) && gun.Target() == faceless;
		});
		Test("Glacial Snail: an enormous amount of health, slowly", () => Def("glacial_snail").Health > 3.5 && Def("glacial_snail").Speed <= 0.5);
		Test("Icicle Lancer: three times the damage to the Core", () => Near((double)Spawn("icicle_lancer").Monster.GetStat(StatType.Attack), 3));
	}

	static bool Kill(EnemyUnit unit)
	{
		unit.Monster.Die();
		return unit.HasLeft;
	}

	static void Support()
	{
		Test("Weird Shaman: chants and heals the others; a hard hit breaks it", () =>
		{
			EnemyUnit shaman = Spawn("weird_shaman"), hurt = Spawn("jungle_spearman");
			SetHealth(hurt, 0.5);
			Chant chant = shaman.Find<Chant>();
			bool started = Until(() => chant.Chanting, 6) && Travelled(shaman, 0.1) == 0;
			bool healed = Until(() => hurt.HealthFraction > 0.6, 2);
			SetHealth(hurt, 0.5);
			bool again = Until(() => chant.Chanting, 7);
			Hit(shaman, 0.2);
			Seconds(1.7);
			return started && healed && again && !chant.Chanting && Near(hurt.HealthFraction, 0.5);
		});
		Test("Glow Moth: heals everyone near, and two aren't twice as good", () =>
		{
			Spawn("glow_moth", seed: 1); Spawn("glow_moth", seed: 2);
			EnemyUnit hurt = Spawn("jungle_spearman");
			SetHealth(hurt, 0.5);
			Seconds(3);
			return hurt.HealthFraction > 0.55 && hurt.HealthFraction < 0.60;
		});
		Test("Cherub, Hive Guard, Headless Butler: hand out shields", () =>
		{
			foreach (var (id, most) in new[] { ("cherub", 2), ("hive_guard", 12), ("headless_butler", 4) })
			{
				Boot();
				Spawn(id);
				List<EnemyUnit> spears = Enumerable.Range(0, 6).Select(i => Spawn("jungle_spearman", seed: i)).ToList();
				Seconds(1.6);
				if (spears.Count(s => s.ShieldFraction > 0.15) != Math.Min(6, most)) return false;
				EnemyUnit one = spears.First(s => s.ShieldFraction > 0);
				if (Took(one, 0.1) != 0) return false;
			}
			return true;
		});
		Test("Shield Projector: a third less for everyone under the bubble, while it lasts", () =>
		{
			EnemyUnit projector = Spawn("shield_projector"), spear = Spawn("jungle_spearman");
			Seconds(0.5);
			double under = Took(spear, 0.1);
			Kill(projector);
			Seconds(0.5);
			return Near(under, 0.067) && Near(Took(spear, 0.1), 0.1);
		});
		Test("Mineral Miner: everyone else faster and tougher, anywhere on the field", () =>
		{
			EnemyUnit miner = Spawn("mineral_miner"), spear = Spawn("jungle_spearman", ahead: 20);
			Seconds(0.8);
			bool helped = Near(spear.Body.CurrentSpeed(), 1.15 * 1.15) && Near(Took(spear, 0.1), 0.088);
			Kill(miner);
			Seconds(1);
			return helped && Near(spear.Body.CurrentSpeed(), 1.15);
		});
		Test("Ember Witch: hurting one heals the worst off of the others", () =>
		{
			Spawn("ember_witch");
			EnemyUnit a = Spawn("jungle_spearman"), b = Spawn("jungle_spearman"), c = Spawn("jungle_spearman");
			SetHealth(b, 0.3); SetHealth(c, 0.8);
			Seconds(0.4);
			Hit(a, 0.5);
			return Near(b.HealthFraction, 0.45, 0.01) && Near(c.HealthFraction, 0.8);
		});
		Test("Stitched Angel: sets one fallen monster back on its feet", () =>
		{
			Spawn("stitched_angel");
			EnemyUnit a = Spawn("jungle_spearman"), b = Spawn("jungle_spearman");
			Hit(a, 50);
			bool raised = !a.HasLeft && Near(a.HealthFraction, 0.5);
			Hit(b, 50);
			return raised && b.HasLeft && Killed == 1;
		});
		Test("Yeti Cub: angrier for each cub that falls", () =>
		{
			EnemyUnit cub = Spawn("yeti_cub");
			for (int i = 0; i < 2; i++) Kill(Spawn("yeti_cub"));
			Kill(Spawn("jungle_spearman"));
			Step();
			return Near(cub.Body.CurrentSpeed(), 1.05 * 1.24) && Near(Took(cub, 0.1), 0.1 * 0.92 * 0.92, 0.001);
		});
		Test("Amalgamate: grows on the fallen, up to a point", () =>
		{
			EnemyUnit blob = Spawn("amalgamate");
			ddouble before = blob.MaxHealth;
			Kill(Spawn("jungle_spearman"));
			bool grew = Near(ddouble.Ratio(blob.MaxHealth, before), 1 + 0.35 / 0.8, 0.01) && Near(blob.HealthFraction, 1);
			for (int i = 0; i < 30; i++) Kill(Spawn("jungle_spearman"));
			return grew && Near(ddouble.Ratio(blob.MaxHealth, before), 3.5, 0.01);
		});
		Test("Dust Bunny: two become one with everything both had, four at most", () =>
		{
			List<EnemyUnit> bunnies = Enumerable.Range(0, 6).Select(i => Spawn("dust_bunny", seed: i)).ToList();
			ddouble health = 0, gold = 0;
			foreach (EnemyUnit b in bunnies) { health += b.MaxHealth; gold += b.Monster.GetStat(StatType.Reward); }
			SetHealth(bunnies[0], 0.5);
			ddouble current = health - bunnies[0].MaxHealth * 0.5;
			Seconds(6);
			ddouble after = 0, left = 0, paid = 0;
			foreach (EnemyUnit b in Live()) { after += b.MaxHealth; left += b.Health; paid += b.Monster.GetStat(StatType.Reward); }
			return Live().Count == 2 && Live().Max(b => b.Find<Merge>().Bodies) == 4 && after == health && left == current && paid == gold && Killed == 0;
		});
		Test("The VIP: his guards take the hits until they're gone", () =>
		{
			EnemyUnit vip = Spawn("the_vip"), guard = Spawn("security_guard");
			double his = Took(vip, 0.2);
			bool guarded = his == 0 && guard.HealthFraction < 1;
			Kill(guard);
			return guarded && Took(vip, 0.2) > 0.19;
		});
		Test("Corn Cannoneer: everyone near bolts when it pops", () =>
		{
			EnemyUnit corn = Spawn("corn_cannoneer"), near = Spawn("jungle_spearman"), far = Spawn("jungle_spearman", ahead: 6);
			Kill(corn);
			Step();
			bool bolted = Near(near.Body.CurrentSpeed(), 1.15 * 1.5) && Near(far.Body.CurrentSpeed(), 1.15);
			Seconds(3.1);
			return bolted && Near(near.Body.CurrentSpeed(), 1.15);
		});
		Test("Smoke Bomber: nobody in the smoke can be aimed at, and smokers can't keep it up for ever", () =>
		{
			for (int i = 0; i < 12; i++) Spawn("smoke_bomber", seed: i, ahead: i * 0.05f);
			EnemyUnit spear = Spawn("jungle_spearman");
			bool hid = Until(() => !spear.Monster.Targetable, 2);
			double splash = Took(spear, 0.1);
			int hidden = 0;
			for (int i = 0; i < 600; i++) { Step(); if (!spear.Monster.Targetable) hidden++; }
			return hid && splash > 0.09 && hidden < 300;
		});
		Test("Closet Monster: hides whoever is behind it, never itself or what's in front", () =>
		{
			EnemyUnit closet = Spawn("closet_monster", ahead: 5), other = Spawn("closet_monster", ahead: 4), behind = Spawn("jungle_spearman", ahead: 4), front = Spawn("jungle_spearman", ahead: 7);
			Seconds(0.4);
			bool ok = !behind.Monster.Targetable && front.Monster.Targetable && closet.Monster.Targetable && other.Monster.Targetable;
			Kill(closet); Kill(other);
			Seconds(0.5);
			return ok && behind.Monster.Targetable;
		});
		Test("Tomb Raider: a leak costs gold, but never more than there is", () =>
		{
			FakeWallet wallet = new FakeWallet { Gold = 1000 };
			Game.Wallet = wallet;
			EnemyUnit raider = Spawn("tomb_raider", ahead: 28);
			double worth = (double)raider.Monster.GetStat(StatType.Reward);
			Until(() => Leaked == 1, 5);
			bool took = Near((double)wallet.Gold, 1000 - 15 * worth, 0.01);
			wallet.Gold = 3;
			Spawn("tomb_raider", ahead: 28);
			Until(() => Leaked == 2, 5);
			return took && wallet.Gold == 0;
		});
	}

	static void Hexing()
	{
		Test("Thornling and Cactus Walker: a gem that hits them slows down, then recovers", () =>
		{
			foreach (var (id, slow, seconds) in new[] { ("thornling", 0.1, 1.0), ("cactus_walker", 0.2, 1.4) })
			{
				Tower gem = Tower(1, 1);
				Hit(Spawn(id), 0.01, ElementType.None, gem);
				if (!Near(Rate(gem), 1 - slow)) return false;
				Seconds(seconds + 0.1);
				if (Rate(gem) != 1) return false;
			}
			return TowerHexes.Count == 0;
		});
		Test("Spitter Mantis: slows the gem that hit it last", () =>
		{
			EnemyUnit mantis = Spawn("spitter_mantis");
			Tower a = Tower(1, 1), b = Tower(1, 2);
			Hit(mantis, 0.01, ElementType.None, a);
			Hit(mantis, 0.01, ElementType.None, b);
			return Until(() => Near(Rate(b), 0.75), 3.5) && Rate(a) == 1 && Until(() => Rate(b) == 1, 2.2);
		});
		Test("Petal Sprite shortens range, Siren slows, only up close and only while there", () =>
		{
			Tower near = Tower(1, 1), far = Tower(20, 1);
			EnemyUnit sprite = Spawn("petal_sprite"), siren = Spawn("siren");
			Seconds(0.5);
			bool on = Near(Range(near), 2.4) && Near(Rate(near), 0.8) && Range(far) == 3 && Rate(far) == 1;
			Kill(sprite); Kill(siren);
			Seconds(0.6);
			return on && Range(near) == 3 && Rate(near) == 1;
		});
		Test("Mushroom Hopper and Candle Wisp: a cloud where they die", () =>
		{
			foreach (var (id, range) in new[] { ("mushroom_hopper", 0.25), ("candle_wisp", 0.3) })
			{
				Tower gem = Tower(1, 1);
				Kill(Spawn(id));
				if (!Near(Range(gem), 3 * (1 - range))) return false;
				Seconds(4.1);
				if (Range(gem) != 3) return false;
			}
			return true;
		});
		Test("Hexes don't stack, and the strongest counts", () =>
		{
			Tower gem = Tower(1, 1);
			TowerHexes.Slow(gem, 0.1, 5);
			TowerHexes.Slow(gem, 0.3, 1);
			TowerHexes.Slow(gem, 0.2, 9);
			bool strongest = Near(Rate(gem), 0.7);
			TowerHexes.Slow(gem, 0.95, 1);
			return strongest && Near(Rate(gem), 1 - Balance.MaxSpeedLoss);
		});
		Test("Sniper: marks, stops, fires; and a gem that has moved is missed", () =>
		{
			Tower gem = Tower(15, 2);
			EnemyUnit sniper = Spawn("sniper");
			bool aimed = Until(() => Signals.ContainsKey("windup"), 8) && !gem.Disabled && Travelled(sniper, 0.5) == 0;
			bool hit = Until(() => gem.Disabled, 1.3);
			bool back = Until(() => !gem.Disabled, 2.1);
			Signals.Clear();
			Until(() => Signals.ContainsKey("windup"), 9);
			EntityManager.GetTransform(gem).position = new Vector3(15, 0, 3);
			bool missed = !Until(() => gem.Disabled, 3);
			return aimed && hit && back && missed;
		});
		Test("Flash Grenadier: blinds the nearest gem, and himself every third time", () =>
		{
			Tower gem = Tower(2, 1);
			EnemyUnit flash = Spawn("flash_grenadier");
			flash.Monster.RegisterStatMod(new StatMod(0, StatType.Speed, MathOperation.Multiply)); // held next to the gem
			int blinded = 0, oops = 0;
			bool was = false, stood = false;
			for (int i = 0; i < 52 * 50; i++)
			{
				Step();
				if (gem.Disabled && !was) blinded++;
				was = gem.Disabled;
				if (flash.Body.Halted && !stood) oops++;
				stood = flash.Body.Halted;
			}
			return blinded is 4 or 5 && oops == 2;
		});
		Test("Missile Bush: hidden until it has fired", () =>
		{
			Tower gem = Tower(6, 1);
			EnemyUnit bush = Spawn("missile_bush");
			bool hid = Until(() => !bush.Monster.Targetable, 8) && !gem.Disabled;
			return hid && Until(() => gem.Disabled, 2) && Until(() => bush.Monster.Targetable, 0.1);
		});
		Test("A gem that was just out gets a rest", () =>
		{
			Tower gem = Tower(1, 1);
			bool first = TowerHexes.Disable(gem, 99);
			Seconds(Balance.MaxDisable + 0.05);
			bool over = !gem.Disabled, refused = !TowerHexes.Disable(gem, 1);
			Seconds(Balance.DisableRest);
			return first && over && refused && TowerHexes.Disable(gem, 1);
		});
		Test("Pit Lord: lava, with warning; gems slow, monsters run", () =>
		{
			Tower gem = Tower(3, 1);
			Spawn("pit_lord");
			EnemyUnit spear = Spawn("mummy");
			bool warned = Until(() => Signals.ContainsKey("windup"), 4) && Rate(gem) == 1;
			return warned && Until(() => Near(Rate(gem), 0.7), 1.4) && spear.Haste.Total > 1.2 && Until(() => Rate(gem) == 1, 3.2);
		});
	}

	static void Bodies()
	{
		Test("Slimey: two small ones on the same road, and no more after that", () =>
		{
			EnemyUnit slimey = Spawn("slimey", ahead: 5);
			ddouble health = slimey.MaxHealth;
			Hit(slimey, 2);
			List<EnemyUnit> small = Live();
			bool two = small.Count == 2 && small.All(s => s.MaxHealth == health * 0.3 && Near(s.Position.x, 5) && s.Monster.GetStat(StatType.Reward) == 0);
			foreach (EnemyUnit s in small) Hit(s, 2);
			return two && Live().Count == 0 && Killed == 3;
		});
		Test("Grape Cluster: five grapes", () => Kill(Spawn("grape_cluster")) && Live().Count == 5);
		Test("Bombardier Bug: four ants", () => Kill(Spawn("bombardier_bug")) && Live("worker_ant").Count == 4);
		Test("APC: five guards climb out", () => Kill(Spawn("apc")) && Live("security_guard").Count == 5);
		Test("Big Mech: a small fast pilot", () =>
		{
			EnemyUnit mech = Spawn("big_mech");
			ddouble health = mech.MaxHealth;
			Kill(mech);
			EnemyUnit pilot = Live().Single();
			Step(2);
			return pilot.MaxHealth == health * 0.12 && Near(pilot.Body.CurrentSpeed(), 2.4);
		});
		Test("Pea Podder: four peas and that's it", () =>
		{
			Spawn("pea_podder", route: Route((0, 0), (90, 0)));
			Seconds(5);
			int some = Live().Count;
			Seconds(15);
			return some is 2 or 3 or 4 && Live().Count == 5;
		});
		Test("Bone Serpent: a piece at each quarter", () =>
		{
			EnemyUnit serpent = Spawn("bone_serpent");
			List<int> counts = new();
			foreach (double health in new[] { 0.8, 0.7, 0.45, 0.2 }) { SetHealth(serpent, health); Step(); counts.Add(Live().Count - 1); }
			return counts.SequenceEqual(new[] { 0, 1, 2, 3 });
		});
		Test("Homunculus: with a poorer copy", () =>
		{
			EnemyUnit one = Spawn("homunculus");
			EnemyUnit copy = Live().Single(u => u != one);
			return copy.MaxHealth == one.MaxHealth * 0.6 && Until(() => Leaked == 2, 40);
		});
		Test("Clay Double: one life between two", () =>
		{
			EnemyUnit one = Spawn("clay_double");
			EnemyUnit two = Live().Single(u => u != one);
			Hit(one, 0.24); Hit(two, 0.24); // through armour: 0.2 each
			Step();
			bool shared = Near(one.HealthFraction, 0.6) && Near(two.HealthFraction, 0.6);
			Hit(two, 1);
			return shared && one.HasLeft && two.HasLeft && Killed == 2;
		});
		Test("Clay Double: one of them getting in leaves the other to fight", () =>
		{
			EnemyUnit one = Spawn("clay_double", ahead: 28.5f);
			Until(() => one.HasLeft, 5);
			return Leaked == 1 && Until(() => Leaked == 2, 40) && EnemyField.Count == 0;
		});
	}

	static void Bosses()
	{
		Test("Elder Treant: bark off, thornlings up, and a corpse that heals", () =>
		{
			EnemyUnit treant = Spawn("elder_treant", ahead: 5);
			double before = Took(treant, 0.01);
			SetHealth(treant, 0.59);
			Step(2);
			bool stopped = Travelled(treant, 0.5) == 0;
			Seconds(1);
			bool bare = Took(treant, 0.01) > before * 1.3 && treant.Body.CurrentSpeed() > 0.8;
			SetHealth(treant, 0.29);
			Step(2);
			bool called = Live("thornling").Count == 4;
			EnemyUnit near = Spawn("glacial_snail", ahead: 5.5f), far = Spawn("glacial_snail");
			SetHealth(near, 0.5); SetHealth(far, 0.5);
			Kill(treant);
			Seconds(4);
			bool healed = near.HealthFraction > 0.62 && Near(far.HealthFraction, 0.5) && EnemyField.GroundEffects == 1;
			Seconds(4);
			return stopped && bare && called && healed && EnemyField.GroundEffects == 0;
		});
		Test("Melon King: three rinds, softer and faster each time, juice on the gems", () =>
		{
			EnemyUnit melon = Spawn("melon_king");
			Tower gem = Tower(1, 1);
			List<double> soft = new(), fast = new();
			foreach (double health in new[] { 1, 0.74, 0.49, 0.24 })
			{
				SetHealth(melon, health);
				Step(2);
				if (health < 1 && !Near(Rate(gem), 0.8)) return false;
				Seconds(1);
				fast.Add(melon.Body.CurrentSpeed());
				soft.Add(Took(melon, 0.001));
			}
			return soft.Zip(soft.Skip(1)).All(p => p.Second > p.First * 1.1) && fast.Zip(fast.Skip(1)).All(p => p.Second > p.First * 1.2) && Near(soft[3], 0.001, 1e-5);
		});
		Test("Sunken Pharaoh: raises mummies, then the coffin, then the guard", () =>
		{
			EnemyUnit pharaoh = Spawn("sunken_pharaoh");
			bool raising = Until(() => Live("mummy").Count == 2, 10);
			double open = Took(pharaoh, 0.01);
			SetHealth(pharaoh, 0.49);
			Step(2);
			int before = Live("mummy").Count;
			bool shut = Travelled(pharaoh, 0.5) == 0 && Near(Took(pharaoh, 0.01), open * 0.2, 0.0005);
			Seconds(2.7);
			return raising && shut && Live("mummy").Count == before + 4;
		});
		Test("Hive Queen: lays all the way, then flies over everything", () =>
		{
			EnemyUnit queen = Spawn("hive_queen", route: Bent);
			Seconds(9);
			bool laying = Live("worker_ant").Count == 4;
			SetHealth(queen, 0.34);
			Step(2);
			Vector3 at = queen.Position;
			double straight = Math.Sqrt(Math.Pow(14 - at.x, 2) + Math.Pow(12 - at.z, 2));
			return laying && queen.Body.Airborne && Near(queen.Body.RemainingDistance, straight, 0.05);
		});
		Test("Atlantic Leviathan: three dives, each ending in a wave", () =>
		{
			EnemyUnit leviathan = Spawn("atlantic_leviathan");
			for (int i = 1; i <= 3; i++)
			{
				SetHealth(leviathan, 1 - 0.25 * i - 0.01);
				Step(2);
				if (leviathan.Monster.Targetable || Took(leviathan, 0.05) != 0) return false;
				Tower gem = Tower(leviathan.Position.x + 2.6f, 1);
				Seconds(2.55);
				if (!leviathan.Monster.Targetable || !Near(Rate(gem), 0.75)) return false;
			}
			return true;
		});
		Test("Colossus of Aurum: every plate pays, and the total stays the same", () =>
		{
			FakeWallet wallet = new FakeWallet();
			Game.Wallet = wallet;
			EnemyUnit colossus = Spawn("colossus_of_aurum");
			double worth = (double)colossus.Monster.GetStat(StatType.Reward), hard = Took(colossus, 0.001);
			for (int i = 1; i <= 4; i++) { SetHealth(colossus, 1 - 0.2 * i - 0.01); Step(2); if (!Near((double)wallet.Gold, worth * 0.1 * i, 0.001)) return false; }
			return Took(colossus, 0.001) > hard * 2 && Near((double)(wallet.Gold + colossus.Monster.GetStat(StatType.Reward)), worth, 0.001);
		});
		Test("Frost Wyrm: freezes a marked gem; two in the second half", () =>
		{
			EnemyUnit wyrm = Spawn("frost_wyrm");
			wyrm.Monster.RegisterStatMod(new StatMod(0, StatType.Speed, MathOperation.Multiply));
			Tower a = Tower(1, 1), b = Tower(2, 1);
			bool one = Until(() => a.Disabled || b.Disabled, 7) && !(a.Disabled && b.Disabled);
			SetHealth(wyrm, 0.49);
			Seconds(8.5);
			Tower(1, 2); Tower(2, 2); Tower(1, 3); Tower(2, 3);
			return one && Until(() => EnemyField.Towers.Count(t => t.Disabled) == 2, 6);
		});
		Test("The Landlord: doors ahead of him, then lights out", () =>
		{
			EnemyUnit landlord = Spawn("the_landlord", ahead: 5);
			Tower gem = Tower(20, 1);
			bool opened = Until(() => Live("attic_rat").Count == 3, 6);
			bool ahead = Live("attic_rat").All(r => r.Body.RemainingDistance < landlord.Body.RemainingDistance - 2);
			bool others = Until(() => Live("sheet_ghost").Count == 3, 9);
			SetHealth(landlord, 0.49);
			Step(2);
			return opened && ahead && others && Near(Range(gem), 2.1) && Until(() => Range(gem) == 3, 5.2);
		});
		Test("Siege Tank: shells the spot; digs in, then rolls on", () =>
		{
			EnemyUnit tank = Spawn("siege_tank");
			Tower gem = Tower(3, 1), beside = Tower(4, 1);
			bool shelled = Until(() => gem.Disabled && beside.Disabled, 8);
			SetHealth(tank, 0.49);
			double before = Took(tank, 0.001);
			Step(2);
			bool dug = Travelled(tank, 3) == 0 && Took(tank, 0.001) < before * 0.85;
			Seconds(1.5);
			return shelled && dug && tank.Body.CurrentSpeed() > 0.75 && Near(Took(tank, 0.001), before, 1e-6);
		});
		Test("Mad Scientist: plates, bubble, rockets, then on foot", () =>
		{
			EnemyUnit scientist = Spawn("mad_scientist");
			Tower gem = Tower(2, 1);
			Step();
			double plated = Took(scientist, 0.001);
			SetHealth(scientist, 0.71); Step(2);
			double bubble = Took(scientist, 0.001);
			double health = scientist.HealthFraction;
			Seconds(3);
			bool patched = scientist.HealthFraction > health + 0.01 && !gem.Disabled;
			SetHealth(scientist, 0.43); Step(2);
			double third = Took(scientist, 0.001);
			bool rockets = Until(() => gem.Disabled, 6);
			SetHealth(scientist, 0.11);
			Seconds(1.5);
			return Near(plated, 0.001 / 1.9 / 1, 0.0001) && Near(bubble, 0.00065, 0.0001) && Near(third, 0.001, 0.0001) && patched && rockets && scientist.Body.CurrentSpeed() > 1.5;
		});
		Test("The First Draft: armoured, quick, ghostly, growing, and round again", () =>
		{
			EnemyUnit draft = Spawn("the_first_draft", route: Route((0, 0), (90, 0)));
			FirstDraft fight = draft.Find<FirstDraft>();
			List<string> order = new();
			for (int i = 0; i < 5; i++)
			{
				Seconds(2);
				SetHealth(draft, 0.5);
				double one = Took(draft, 0.01), two = Took(draft, 0.01);
				double health = draft.HealthFraction;
				bool quick = draft.Body.CurrentSpeed() > 0.9;
				Seconds(1);
				bool grows = draft.HealthFraction > health + 0.005;
				order.Add(one + two < 0.0098 && one > 0 && two > 0 ? "Armoured" : quick ? "Quick" : one == 0 || two == 0 ? "Ghostly" : grows ? "Growing" : "?");
				if (order[^1] != fight.Now.ToString()) return false;
				Seconds(3);
			}
			return string.Join(" ", order) == "Armoured Quick Ghostly Growing Armoured";
		});
		Test("Archfiend: a shade of every earlier boss, in order, then himself", () =>
		{
			EnemyUnit fiend = Spawn("archfiend", ahead: 3);
			Tower gem = Tower(20, 1);
			List<string> shades = new();
			SetHealth(fiend, 0.12);
			for (int i = 0; i < 600; i++) { Step(); foreach (EnemyUnit u in Live()) if (u != fiend && !shades.Contains(u.Def.Id)) shades.Add(u.Def.Id); }
			bool all = shades.Count >= 10;
			SetHealth(fiend, 0.08);
			Step(2);
			bool slowed = Near(Rate(gem), 0.75);
			Seconds(2);
			foreach (EnemyUnit u in Live()) if (u != fiend && !shades.Contains(u.Def.Id)) shades.Add(u.Def.Id);
			List<string> expected = EnemyLibrary.All.Where(d => d.Role == EnemyRole.Boss && d.Id != "archfiend").Select(d => d.Id).ToList();
			return all && slowed && shades.SequenceEqual(expected) && fiend.Body.CurrentSpeed() > 1 && Live().Where(u => u != fiend).All(u => u.MaxHealth < fiend.MaxHealth * 0.05);
		});
		Test("Bosses and elites shrug off part of every slow and push", () => Near(Spawn("melon_king").Monster.StatusResist(StatusType.Slow), Balance.BossResist) && Near(Spawn("pit_lord").Monster.StatusResist(StatusType.Knockback), Balance.EliteResist)
			&& Spawn("jungle_spearman").Monster.StatusResist(StatusType.Slow) == 0);
	}

	static void Affixes()
	{
		Test("Affixes do what they say", () =>
		{
			EnemyUnit Plain() => Spawn("jungle_spearman");
			EnemyUnit With(string affix) => Spawn("jungle_spearman", affixes: affix);
			ddouble health = Plain().MaxHealth;
			Tower gem = Tower(1, 1);
			List<string> wrong = new();
			void Check(string id, bool ok) { if (!ok) wrong.Add(id); }
			Check("armoured", Near(Took(With("armoured"), 0.1), 0.1 / 1.8, 0.001) && Near(Took(With("armoured"), 0.1, ElementType.None, null, Tag.Magic), 0.1));
			Check("warded", Near(Took(With("warded"), 0.1, ElementType.None, null, Tag.Magic), 0.1 / 1.8, 0.001));
			EnemyUnit swift = With("swift"); Step();
			Check("swift", Near(swift.Body.CurrentSpeed(), 1.15 * 1.35) && swift.MaxHealth == health * 0.85);
			EnemyUnit regenerating = With("regenerating"); SetHealth(regenerating, 0.5); Seconds(5);
			Check("regenerating", Near(regenerating.HealthFraction, 0.6, 0.01));
			Check("shielded", Near(With("shielded").ShieldFraction, 0.33));
			int before = Live().Count; Kill(With("splitting"));
			Check("splitting", Live().Count == before + 2);
			EnemyUnit phasing = With("phasing");
			Check("phasing", Until(() => !phasing.Monster.Targetable, 5));
			EnemyUnit giant = With("giant"); Step();
			Check("giant", giant.MaxHealth == health * 1.8 && Near(giant.Body.CurrentSpeed(), 1.15 * 0.8));
			Hit(With("prickly"), 0.01, ElementType.None, gem);
			Check("prickly", Near(Rate(gem), 0.88));
			EnemyUnit next = Spawn("jungle_spearman"); Kill(With("vengeful")); Step();
			Check("vengeful", next.Haste.Total > 1.29);
			EnemyUnit elusive = With("elusive");
			Check("elusive", Enumerable.Range(0, 50).Count(_ => Hit(elusive, 0.001).Evaded) is >= 9 and <= 11);
			Check("plated", Near(Took(With("plated"), 9), 1 / 3.0));
			if (wrong.Count > 0) Console.WriteLine("  wrong: " + string.Join(" ", wrong));
			return wrong.Count == 0;
		});
	}

	static void Looks()
	{
		Test("Bodies hop, hover, face their way and hold still when time does", () =>
		{
			Transform Pivot(EnemyUnit unit) => unit.Body.transform.GetChild(0);
			EnemyUnit slimey = Spawn("slimey", route: Bent), bat = Spawn("gloom_bat", route: Bent), viper = Spawn("dune_viper", route: Bent), giant = Spawn("slimey", route: Bent, affixes: "giant");
			double low = 9, high = -9, hover = 9, buried = 9;
			for (int i = 0; i < 250; i++)
			{
				World.Frame();
				low = Math.Min(low, Pivot(slimey).position.y); high = Math.Max(high, Pivot(slimey).position.y);
				hover = Math.Min(hover, Pivot(bat).position.y); buried = Math.Min(buried, Pivot(viper).position.y);
			}
			if (EnemyUnit.FlatDistance(Pivot(slimey).position, slimey.Position) > 1e-4) return false;
			bool east = Near(Pivot(slimey).rotation.yaw, 90, 3);
			double x = Pivot(slimey).position.x, y = Pivot(slimey).position.y;
			for (int i = 0; i < 20; i++) foreach (EnemyBody body in new[] { slimey.Look, bat.Look }) typeof(EnemyBody).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(body, null);
			bool still = Pivot(slimey).position.x == x && Near(Pivot(slimey).position.y, y, 1e-5);
			return low < 0.03 && high > 0.18 && hover > 0.8 && buried < -0.3 && east && still && Pivot(giant).localScale.y > 1.15;
		});
		Test("Legs, wings, wheels and serpents move by their parts' names, and return to where they were made", () =>
		{
			GameObject model = new GameObject("model");
			Transform Add(string name, Transform under, float height = 0.3f) { Transform part = new GameObject(name).transform; part.SetParent(under, false); part.localPosition = new Vector3(0, height, 0); return part; }
			Transform body = Add("Body", model.transform), left = Add("LegL", model.transform), right = Add("LegR", model.transform), wing = Add("WingL", body), wheel = Add("WheelL1", model.transform, 0.2f), first = Add("Seg1", model.transform), second = Add("Seg2", model.transform), tail = Add("Tail", model.transform);
			EnemyLimbs limbs = new EnemyLimbs(model.transform, EnemyLibrary.Get("gloom_bat"));
			limbs.Swing(0.5f, 0.2f, 0.1f, 9);
			bool steps = left.localRotation.pitch == -right.localRotation.pitch && left.localRotation.pitch != 0, flaps = wing.localRotation.roll != 0, rolls = Near(wheel.localRotation.pitch, 180 / Math.PI, 0.1), stays = body.localRotation.pitch == 0;
			bool wriggles = first.localPosition.x != second.localPosition.x && tail.localPosition.x != 0 && tail.localPosition.y == 0.3f;
			limbs.Swing(0, 0, 0, 9);
			return limbs.Count == 7 && steps && flaps && rolls && stays && wriggles && left.localRotation.pitch == 0 && wheel.localRotation.pitch == 0;
		});
	}

	sealed class FakeWallet : IWallet
	{
		public ddouble Gold = 0;
		public ddouble Get(CurrencyKind kind) => Gold;
		public bool CanAfford(CurrencyKind kind, ddouble amount) => Gold >= amount;
		public void Add(CurrencyKind kind, ddouble amount) => Gold += amount;
		public bool TrySpend(CurrencyKind kind, ddouble amount) { if (Gold < amount) return false; Gold -= amount; return true; }
		public event Action<CurrencyKind> Changed { add { } remove { } }
	}

	sealed class FakeBoard : IBoard
	{
		public readonly HashSet<Vector2Int> Rocks = new();
		public TowerDefence.Map.Map Map => null;
		public Vector3 TileToWorld(Vector2Int tile) => new Vector3(tile.x, 0, tile.y);
		public Vector2Int WorldToTile(Vector3 world) => new Vector2Int((int)Math.Round(world.x), (int)Math.Round(world.z));
		public GemInstance GemAt(Vector2Int tile) => null;
		public string WhyNotPlace(GemInstance gem, Vector2Int tile) => null;
		public bool Place(GemInstance gem, Vector2Int tile) => false;
		public string WhyNotStore(GemInstance gem) => null;
		public bool Store(GemInstance gem) => false;
		public int RocksPlaced => Rocks.Count;
		public int RockLimit => 9;
		public bool HasRock(Vector2Int tile) => Rocks.Contains(tile);
		public string WhyNotRock(Vector2Int tile) => null;
		public bool PlaceRock(Vector2Int tile) => Rocks.Add(tile);
		public bool RemoveRock(Vector2Int tile) => Rocks.Remove(tile);
		public IReadOnlyList<IReadOnlyList<Vector2Int>> Routes => null;
		public IReadOnlyList<IReadOnlyList<Vector2Int>> RoutesWithRock(Vector2Int tile) => null;
		public event Action Changed { add { } remove { } }
	}
}
