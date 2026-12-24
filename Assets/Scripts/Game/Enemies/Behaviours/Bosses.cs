using System.Collections.Generic;
using TowerDefence.Entity;
using TowerDefence.Entity.Attack.Damage;
using TowerDefence.Entity.Tower;
using TowerDefence.Stats;
using UnityEngine;
using Util.Maths;

namespace GemTD
{
	/// <summary>
	/// The twelve zone bosses. Each is one class because each fight is one idea, and a fight reads best in
	/// one place. What they share: phases hang on health, checked on the tick so any kind of damage counts;
	/// a phase change always stops the boss for a moment first, so it can be seen; and everything it does to
	/// gems goes through TowerHexes and MarkedShot, with their limits and warnings.
	/// </summary>
	public abstract class BossFight : EnemyBehaviour
	{
		/// <summary>Which phase the fight is in, from 0: for the boss bar.</summary>
		public int Phase { get; private set; }

		protected bool Below(string arg) => Unit.HealthFraction <= Spec[arg];

		/// <summary>True once per step of health lost, when the fight is cut into `steps` + 1 equal parts.</summary>
		protected bool NextStep(int steps) => Phase < steps && Unit.HealthFraction <= 1.0 - (Phase + 1.0) / (steps + 1);

		protected void NextPhase(float pause, Color tint)
		{
			Phase++;
			Unit.Body.HaltFor(pause);
			Unit.Look?.Hold(EnemyPose.Casting, pause);
			Unit.Look?.Tint(tint, 0.35f);
			EnemyFx.Ring(Unit.Position, 1.5f, tint, 0.8f);
			Unit.Signal(EnemySignals.Phase, pause);
		}

		protected void Armour(string name, double change)
		{
			Unit.Modify(name, StatType.Defence, MathOperation.Add, change);
			Unit.Modify(name, StatType.MagicResist, MathOperation.Add, change);
		}

		protected void LoseArmour(string name)
		{
			Unit.Unmodify(name, StatType.Defence);
			Unit.Unmodify(name, StatType.MagicResist);
		}

		/// <summary>Keeps this share of both kinds of armour from now on.</summary>
		protected void KeepArmour(double share)
		{
			Unit.Modify("shell", StatType.Defence, MathOperation.Multiply, share);
			Unit.Modify("shell", StatType.MagicResist, MathOperation.Multiply, share);
		}

		protected void CallGroup(string who, int count, double health, float size, float firstDelay = 0f)
		{
			EnemyDef def = EnemyLibrary.Get(who);
			for (int i = 0; i < count; i++) Call(def, health, size, firstDelay + i * 0.3f);
			Unit.Signal(EnemySignals.Summon);
		}

		/// <summary>Marks the closest gem within reach. False if there's none it could knock out.</summary>
		protected bool AimAtNearest(MarkedShot shot, float radius)
		{
			Tower target = EnemyField.NearestTower(Unit.Position, Arg("reach"));
			if (target == null) return false;
			shot.Aim(EntityManager.GetTransform(target).position, Arg("windup"), radius, Arg("seconds"));
			return true;
		}
	}

	/// <summary>Bark, then roots, then a corpse that heals: kill the escort before the tree falls, or fight it twice.</summary>
	public sealed class ElderTreant : BossFight
	{
		public override void Tick(float dt)
		{
			if (Phase == 0 && Below("bark"))
			{
				NextPhase(Arg("pause"), EnemyFx.Orange);
				KeepArmour(Spec["keep"]);
				Unit.Haste.Set("bark", Arg("factor"));
			}
			else if (Phase == 1 && Below("roots"))
			{
				NextPhase(Arg("pause"), EnemyFx.Green);
				CallGroup(Spec.Text("who"), Count("calls"), Spec["health"], 0.7f);
			}
		}

		public override void Died() => EnemyField.AddHealingGround(Unit.Position, Arg("radius"), Arg("seconds"), Spec["heal"]);
	}

	/// <summary>Three rinds. Each one that bursts leaves him softer and faster, and sprays juice over the gems close by.</summary>
	public sealed class MelonKing : BossFight
	{
		public override void Tick(float dt)
		{
			int rinds = Count("rinds");
			if (!NextStep(rinds)) return;
			NextPhase(Arg("pause"), EnemyFx.Red);
			KeepArmour(1.0 - (double)Phase / rinds);
			Unit.Haste.Set("rind", Mathf.Pow(Arg("factor"), Phase));
			Unit.Look?.Resize(0.9f);
			TowerHexes.SlowNear(Unit.Position, Arg("radius"), Spec["slow"], Arg("seconds"));
			EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Red, 0.6f);
		}
	}

	/// <summary>Raises mummies all along the way. At half health he shuts himself in his coffin, and comes out of it with a guard.</summary>
	public sealed class SunkenPharaoh : BossFight
	{
		Clock clock;
		int raised;
		float sealedFor;
		public override void Begin() => clock.Start(Arg("every") * 0.5f);

		public override void Tick(float dt)
		{
			if (sealedFor > 0f)
			{
				if ((sealedFor -= dt) <= 0f) CallGroup(Spec.Text("who"), Count("guard"), Spec["health"], 0.9f);
				return;
			}
			if (Phase == 0 && Below("coffin"))
			{
				sealedFor = Arg("seconds");
				NextPhase(sealedFor, EnemyFx.Yellow);
				Unit.DamageTaken.Set("coffin", 1f - Arg("shut"), sealedFor);
			}
			else if (raised < Count("most") && clock.Rings(dt, Arg("every")))
			{
				raised++;
				CallGroup(Spec.Text("who"), 1, Spec["health"], 0.75f, 0.5f);
			}
		}
	}

	/// <summary>Never stops laying, until late in the fight she takes off and flies over everything built to hold her.</summary>
	public sealed class HiveQueen : BossFight
	{
		Clock clock;
		int laid;
		public override void Begin() => clock.Start(Arg("every"));

		public override void Tick(float dt)
		{
			if (Phase == 0 && Below("wings"))
			{
				NextPhase(Arg("pause"), EnemyFx.Yellow);
				KeepArmour(Spec["keep"]);
				Unit.Haste.Set("wings", Arg("factor"));
				Unit.Body.FlyStraight();
				Unit.Look?.TakeOff();
			}
			if (Phase > 0 || laid >= Count("most") || !clock.Rings(dt, Arg("every"))) return;
			laid++;
			CallGroup(Spec.Text("who"), 1, Spec["health"], 0.8f, Arg("hatch"));
		}
	}

	/// <summary>Fights at the surface, dives where nothing can follow, and comes up further on in a wave that slows every gem near it.</summary>
	public sealed class Leviathan : BossFight
	{
		float under;
		public override void Tick(float dt)
		{
			if (under > 0f)
			{
				if ((under -= dt) > 0f) return;
				TowerHexes.SlowNear(Unit.Position, Arg("radius"), Spec["slow"], Arg("splash"));
				EnemyFx.Ring(Unit.Position, Arg("radius"), EnemyFx.Cyan, 0.8f);
				Unit.Signal(EnemySignals.Surface);
				return;
			}
			if (!NextStep(Count("dives"))) return;
			NextPhase(0f, EnemyFx.Cyan);
			under = Arg("seconds");
			Unit.GoAway(under);
			Unit.Haste.Set("dive", Arg("factor"), under);
			Unit.Look?.Hold(EnemyPose.Buried, under);
		}
	}

	/// <summary>Every plate he sheds pays out on the spot, and there is less armour and more hurry underneath.</summary>
	public sealed class Colossus : BossFight
	{
		ddouble plate;
		public override void Begin() => plate = Unit.Monster.StatBlock.GetBase(StatType.Reward) * Spec["gold"];

		public override void Tick(float dt)
		{
			int plates = Count("plates");
			if (!NextStep(plates)) return;
			NextPhase(Arg("pause"), EnemyFx.Yellow);
			KeepArmour(1.0 - (double)Phase / plates);
			Unit.Haste.Set("plates", 1f + Arg("haste") * Phase);
			TowerHexes.SlowNear(Unit.Position, Arg("radius"), Spec["slow"], Arg("seconds"));

			// Paid out of his own reward: shedding every plate and then dying is worth exactly what dying was.
			if (Game.Wallet == null) return;
			EnemyFactory.SetStat(Unit.Monster, StatType.Reward, Unit.Monster.StatBlock.GetBase(StatType.Reward) - plate);
			Game.Wallet.Add(CurrencyKind.Gold, plate);
		}
	}

	/// <summary>Marks a gem, breathes, and it's ice for a moment. In the second half of the fight she marks two, more often.</summary>
	public sealed class FrostWyrm : BossFight
	{
		Clock clock;
		MarkedShot first, second;
		public override void Begin()
		{
			first = new MarkedShot(Unit);
			second = new MarkedShot(Unit);
			clock.Start(Arg("every") * 0.6f);
		}

		public override void Tick(float dt)
		{
			first.Tick(dt);
			second.Tick(dt);
			if (Phase == 0 && Below("storm"))
			{
				NextPhase(Arg("pause"), EnemyFx.Cyan);
				Unit.Haste.Set("storm", Arg("factor"));
			}
			if (!clock.Rings(dt, Phase == 0 ? Arg("every") : Arg("every") * Arg("hurry"))) return;
			if (!AimAtNearest(first, Balance.MarkRadius)) clock.Start(AimedShot.LookAgain);
			else if (Phase > 0) AimAtAnother();
		}

		void AimAtAnother()
		{
			Tower other = Another(EnemyField.NearestTower(Unit.Position, Arg("reach")));
			if (other != null) second.Aim(EntityManager.GetTransform(other).position, Arg("windup"), Balance.MarkRadius, Arg("seconds"));
		}

		Tower Another(Tower than)
		{
			Tower nearest = null;
			float best = Arg("reach");
			foreach (Tower tower in EnemyField.Towers)
			{
				float distance = EnemyField.DistanceTo(tower, Unit.Position);
				if (tower == than || distance > best || TowerHexes.IsResting(tower)) continue;
				best = distance;
				nearest = tower;
			}
			return nearest;
		}
	}

	/// <summary>Doors open in the road ahead of him and his tenants come out. At half health he turns the lights off.</summary>
	public sealed class Landlord : BossFight
	{
		Clock clock;
		float opening;
		int doors;
		public override void Begin() => clock.Start(Arg("every") * 0.5f);

		public override void Tick(float dt)
		{
			if (Phase == 0 && Below("dark"))
			{
				NextPhase(Arg("pause"), EnemyFx.Violet);
				TowerHexes.ShortenNear(Unit.Position, float.MaxValue, Spec["range"], Arg("seconds"));
			}
			if (opening > 0f && (opening -= dt) <= 0f) Open();
			if (opening > 0f || doors >= Count("most") || !clock.Rings(dt, Arg("every"))) return;
			doors++;
			opening = Arg("windup");
			Unit.Signal(EnemySignals.Windup, opening);
			EnemyFx.Ring(Unit.Position, 0.8f, EnemyFx.Violet, opening);
		}

		void Open()
		{
			EnemyDef def = EnemyLibrary.Get(Spec.Text(doors % 2 == 1 ? "who" : "then"));
			for (int i = 0; i < Count("count"); i++) Call(def, Spec["health"], 0.9f, i * 0.4f).Body.Leap(Arg("ahead"));
			Unit.Signal(EnemySignals.Summon);
		}
	}

	/// <summary>Shells whatever gem is closest. Half way he digs in: standing still and hard to hurt, but shelling twice as fast.</summary>
	public sealed class SiegeTank : BossFight
	{
		Clock clock;
		MarkedShot shell;
		float dugIn;
		public override void Begin()
		{
			shell = new MarkedShot(Unit);
			clock.Start(Arg("every") * 0.6f);
		}

		public override void Tick(float dt)
		{
			if (dugIn > 0f && (dugIn -= dt) <= 0f)
			{
				LoseArmour("dug in");
				Unit.Haste.Set("out", Arg("factor"));
			}
			if (Phase == 0 && Below("siege"))
			{
				dugIn = Arg("dug");
				NextPhase(dugIn, EnemyFx.Orange);
				Armour("dug in", Spec["armour"]);
				clock.Start(0f);
			}
			if (shell.Tick(dt) || shell.Active || !clock.Rings(dt, dugIn > 0f ? Arg("every") / 2 : Arg("every"))) return;
			if (!AimAtNearest(shell, Arg("radius"))) clock.Start(AimedShot.LookAgain);
		}
	}

	/// <summary>Three machines, one after the other: a plated one, one under a bubble that patches itself up, one that fires rockets. Then the scientist, on foot, in a hurry.</summary>
	public sealed class MadScientist : BossFight
	{
		Clock rockets;
		MarkedShot rocket;
		public override void Begin()
		{
			rocket = new MarkedShot(Unit);
			Armour("machine", Spec["armour"]);
		}

		public override void Tick(float dt)
		{
			rocket.Tick(dt);
			if (Phase == 0 && Below("second"))
			{
				NextPhase(Arg("pause"), EnemyFx.Cyan);
				LoseArmour("machine");
				Unit.DamageTaken.Set("machine", 1f - Arg("guard"));
				Unit.SetRegen(Spec["regen"]);
			}
			else if (Phase == 1 && Below("third"))
			{
				NextPhase(Arg("pause"), EnemyFx.Orange);
				Unit.DamageTaken.Clear("machine");
				Unit.SetRegen(0);
				rockets.Start(0.5f);
			}
			else if (Phase == 2 && Below("himself"))
			{
				NextPhase(Arg("pause"), EnemyFx.White);
				Unit.Haste.Set("machine", Arg("factor"));
				Unit.Look?.Resize(0.45f);
			}
			if (Phase == 2 && !rocket.Active && rockets.Rings(dt, Arg("every")) && !AimAtNearest(rocket, Balance.MarkRadius)) rockets.Start(AimedShot.LookAgain);
		}
	}

	/// <summary>Crosses itself out and starts again every few seconds: armoured, then quick, then only half there, then growing back. Never two at once, always in that order.</summary>
	public sealed class FirstDraft : BossFight
	{
		public enum Draft { Armoured, Quick, Ghostly, Growing }

		static readonly Color[] colours = { EnemyFx.Grey, EnemyFx.Yellow, EnemyFx.White, EnemyFx.Green };
		Clock clock;
		public Draft Now { get; private set; }
		int hits;

		public override void Begin()
		{
			clock.Start(Arg("every"));
			Write();
		}

		public override void Tick(float dt)
		{
			if (!clock.Rings(dt, Arg("every"))) return;
			LoseArmour("draft");
			Unit.Haste.Clear("draft");
			Unit.SetRegen(0);
			Now = (Draft)(((int)Now + 1) % colours.Length);
			NextPhase(Arg("pause"), colours[(int)Now]);
			Write();
		}

		void Write()
		{
			if (Now == Draft.Armoured) Armour("draft", Spec["armour"]);
			else if (Now == Draft.Quick) Unit.Haste.Set("draft", Arg("factor"));
			else if (Now == Draft.Growing) Unit.SetRegen(Spec["regen"]);
		}

		public override ddouble Alter(Damage damage, ddouble incoming, bool isHit)
		{
			if (Now != Draft.Ghostly || !isHit || ++hits % 2 != 0) return incoming;
			damage.Evade();
			return 0;
		}
	}

	/// <summary>The last fight. As he weakens he calls every boss that came before him, in order, as shades. When none are left, he comes himself.</summary>
	public sealed class Archfiend : BossFight
	{
		readonly List<EnemyDef> bosses = new();
		int called;
		float wait;

		public override void Begin()
		{
			foreach (EnemyDef def in EnemyLibrary.All) if (def.Role == EnemyRole.Boss && def != Unit.Def) bosses.Add(def);
		}

		public override void Tick(float dt)
		{
			wait -= dt;
			int shades = System.Math.Min(Count("shades"), bosses.Count);
			// Evenly spread over the fight, but one at a time however fast his health goes.
			if (called < shades && wait <= 0f && Unit.HealthFraction <= 1.0 - (called + 1.0) / (shades + 1))
			{
				wait = Arg("between");
				EnemyUnit shade = Call(bosses[called++], Spec["health"], 0.6f, 0.4f);
				shade.Look?.Tint(EnemyFx.Violet, 0.8f);
				Unit.Signal(EnemySignals.Summon);
			}
			if (Phase == 0 && Below("wrath"))
			{
				NextPhase(Arg("pause"), EnemyFx.Red);
				Unit.Haste.Set("wrath", Arg("factor"));
				TowerHexes.SlowNear(Unit.Position, float.MaxValue, Spec["slow"], Arg("seconds"));
			}
		}
	}
}
