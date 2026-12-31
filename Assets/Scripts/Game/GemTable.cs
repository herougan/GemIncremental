using System.Collections.Generic;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	// The gems, tier by tier. Each row says what a gem is for; its Power is then set so that gems of one
	// tier are worth about the same (GemsBalanceTest measures them through the engine and prints what each
	// Power should be). After changing anything else in a row, run that and take over its number.
	//
	// Which element comes from what, so that recipes can be guessed:
	//   Water  - Ice and Fire (melted)            Light - Fire and Electric (sunlight)
	//   Poison - Nature and Dark                  Earth - Nature and Fire, with something Dark
	//   Metal  - Electric and Dark, or Fire and Dark in the forge
	//   Gold   - Fire and Electric, far enough up; or a gold trophy
	public static partial class GemLibrary
	{
		static partial void AddRows(List<GemDef> rows)
		{
			AddBasics(rows);
			AddLateTier1(rows);
			AddTier2(rows);
			AddLateTier2(rows);
			AddTier3(rows);
			AddLateTier3(rows);
			AddTier4(rows);
			AddLateTier4(rows);
			AddTrophies(rows);
			AddTier5(rows);
			AddLateTier5(rows);
			AddTier6(rows);
			AddLateTier6(rows);
			AddTier7(rows);
			AddLateTier7(rows);
		}

		#region Shorthand

		// Burn and Poison: share of the hit dealt each second. Others: how much of whatever they weaken.
		static OnHit Burn(double perSecond, double seconds, double chance = 1) => new OnHit { Status = StatusType.Burn, Value = perSecond, Seconds = seconds, Chance = chance };
		static OnHit Poison(double perSecond, double seconds, double chance = 1) => new OnHit { Status = StatusType.Poison, Value = perSecond, Seconds = seconds, Chance = chance };
		static OnHit Slow(double by, double seconds, double chance = 1) => new OnHit { Status = StatusType.Slow, Value = by, Seconds = seconds, Chance = chance };
		static OnHit Curse(double by, double seconds) => new OnHit { Status = StatusType.Curse, Value = by, Seconds = seconds };
		static OnHit Break(double by, double seconds) => new OnHit { Status = StatusType.Weak, Value = by, Seconds = seconds };
		static OnHit Blind(double by, double seconds) => new OnHit { Status = StatusType.Blind, Value = by, Seconds = seconds };
		static OnHit Freeze(double seconds, double chance) => new OnHit { Status = StatusType.Freeze, Value = 1, Seconds = seconds, Chance = chance };
		static OnHit Stun(double seconds, double chance) => new OnHit { Status = StatusType.Stun, Value = 1, Seconds = seconds, Chance = chance };
		static OnHit Push(double tiles, double chance) => new OnHit { Status = StatusType.Knockback, Value = tiles, Seconds = 0, Chance = chance };

		static GemAura Aura(StatType stat, double value, double radius) => new GemAura { Stat = stat, Value = value, Radius = radius };

		#endregion Shorthand

		static void AddBasics(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "ruby", Name = "Ruby", Tier = 1, Element = E.Fire, Source = GemSource.Basic,
				Shape = AttackShape.Splash, Power = 0.94, AttacksPerSecond = 0.9, Range = 3, Radius = 1, OnHits = { Burn(0.2, 2) },
				Blurb = "Bursts on impact and leaves enemies burning.",
				Lore = "Warm to the touch. Keep away from curtains.",
			});
			rows.Add(new GemDef
			{
				Id = "sapphire", Name = "Sapphire", Tier = 1, Element = E.Ice, Source = GemSource.Basic,
				Shape = AttackShape.Bolt, Power = 0.82, AttacksPerSecond = 1, Range = 3.25, OnHits = { Slow(0.3, 2) },
				Blurb = "Slows whatever it hits.",
				Lore = "It has never once been in a hurry.",
			});
			rows.Add(new GemDef
			{
				Id = "emerald", Name = "Emerald", Tier = 1, Element = E.Nature, Secondary = E.Poison, Source = GemSource.Basic,
				Shape = AttackShape.Bolt, Power = 0.96, AttacksPerSecond = 1, Range = 3, OnHits = { Poison(0.1, 4) },
				Blurb = "Poisons with every hit. The poison builds up and ignores armour.",
				Lore = "It grows on you. Give it a minute.",
			});
			rows.Add(new GemDef
			{
				Id = "topaz", Name = "Topaz", Tier = 1, Element = E.Electric, Source = GemSource.Basic,
				Shape = AttackShape.Chain, Power = 0.7, AttacksPerSecond = 1.7, Range = 3, Radius = 1.6, Count = 1,
				Blurb = "Shoots fast, and each spark jumps to a second enemy.",
				Lore = "Hums a tune nobody taught it.",
			});
			rows.Add(new GemDef
			{
				Id = "amethyst", Name = "Amethyst", Tier = 1, Element = E.Dark, Source = GemSource.Basic,
				Shape = AttackShape.Bolt, Power = 1.78, AttacksPerSecond = 0.6, Range = 3.5, CritChance = 0.15, Special = "execute", SpecialValue = 2,
				Blurb = "Slow, heavy shots that hit twice as hard once an enemy is badly hurt.",
				Lore = "It waits. It's good at waiting.",
			});
		}

		static void AddTier2(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "carnelian", Name = "Carnelian", Tier = 2, Element = E.Fire, Recipe = new[] { "ruby", "ruby" },
				Shape = AttackShape.Volley, Power = 0.95, AttacksPerSecond = 0.9, Range = 3, Count = 2, OnHits = { Burn(0.25, 2.5) },
				Blurb = "Throws two fireballs at once, and each leaves its target burning.",
				Lore = "Two rubies who finally agreed on something.",
			});
			rows.Add(new GemDef
			{
				Id = "aquamarine", Name = "Aquamarine", Tier = 2, Element = E.Ice, Recipe = new[] { "sapphire", "sapphire" },
				Shape = AttackShape.Splash, Power = 0.59, AttacksPerSecond = 0.8, Range = 3.2, Radius = 1.1, OnHits = { Slow(0.25, 2) },
				Blurb = "Splashes a whole group with cold and slows it.",
				Lore = "Holds one cupful of a very cold morning.",
			});
			rows.Add(new GemDef
			{
				Id = "peridot", Name = "Peridot", Tier = 2, Element = E.Nature, Secondary = E.Poison, Recipe = new[] { "emerald", "emerald" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.76, AttacksPerSecond = 0.8, Range = 3, Count = 3, OnHits = { Poison(0.1, 4) },
				Blurb = "Spits seeds at three enemies at once and poisons them all.",
				Lore = "Do not plant.",
			});
			rows.Add(new GemDef
			{
				Id = "citrine", Name = "Citrine", Tier = 2, Element = E.Electric, Recipe = new[] { "topaz", "topaz" },
				Shape = AttackShape.Bolt, Power = 0.56, AttacksPerSecond = 3, Range = 3, CritChance = 0.1,
				Blurb = "A rapid stream of small sparks.",
				Lore = "Had a lot of coffee, and it shows.",
			});
			rows.Add(new GemDef
			{
				Id = "onyx", Name = "Onyx", Tier = 2, Element = E.Dark, Recipe = new[] { "amethyst", "amethyst" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 1.25, AttacksPerSecond = 0.6, Range = 4.2, OnHits = { Curse(0.15, 4) },
				Blurb = "Curses the toughest enemy in range, so that every gem hurts it more.",
				Lore = "It knows your name. It's being polite about it.",
			});
			rows.Add(new GemDef
			{
				Id = "tanzanite", Name = "Tanzanite", Tier = 2, Element = E.Fire, Secondary = E.Ice, Recipe = new[] { "ruby", "sapphire" },
				Shape = AttackShape.Bolt, Power = 0.71, AttacksPerSecond = 1, Range = 3.2, OnHits = { Burn(0.25, 2.5), Slow(0.25, 2) },
				Blurb = "Burns and slows with the same shot.",
				Lore = "Runs hot and cold.",
			});
			rows.Add(new GemDef
			{
				Id = "alexandrite", Name = "Alexandrite", Tier = 2, Element = E.Fire, Secondary = E.Nature, Recipe = new[] { "ruby", "emerald" }, Targets = Pick.fresh,
				Shape = AttackShape.Bolt, Power = 0.85, AttacksPerSecond = 1, Range = 3, OnHits = { Burn(0.2, 3), Poison(0.1, 4) },
				Blurb = "Burns and poisons at once. Give it time to work.",
				Lore = "Red by candlelight, green by day, trouble by either.",
			});
			rows.Add(new GemDef
			{
				Id = "sunstone", Name = "Sunstone", Tier = 2, Element = E.Fire, Secondary = E.Electric, Recipe = new[] { "ruby", "topaz" },
				Shape = AttackShape.Chain, Power = 0.71, AttacksPerSecond = 1.2, Range = 3, Radius = 1.6, Count = 2, OnHits = { Burn(0.2, 2) },
				Blurb = "Its spark jumps to two more enemies and leaves each one burning.",
				Lore = "Somebody bottled a summer.",
			});
			rows.Add(new GemDef
			{
				Id = "rhodolite", Name = "Rhodolite", Tier = 2, Element = E.Fire, Secondary = E.Dark, Recipe = new[] { "ruby", "amethyst" },
				Shape = AttackShape.Bolt, Power = 1.24, AttacksPerSecond = 1, Range = 3.2, CritChance = 0.3, CritDamage = 2.2,
				Blurb = "Lands critical hits far more often than most gems.",
				Lore = "Raspberry on the outside, spite on the inside.",
			});
			rows.Add(new GemDef
			{
				Id = "turquoise", Name = "Turquoise", Tier = 2, Element = E.Ice, Secondary = E.Nature, Recipe = new[] { "sapphire", "emerald" },
				Shape = AttackShape.Nova, Power = 0.48, AttacksPerSecond = 0.9, Range = 2.2, OnHits = { Slow(0.25, 1.5) },
				Blurb = "Sends out pulses that hit and slow everything close by.",
				Lore = "A pond that learned to throw itself.",
			});
			rows.Add(new GemDef
			{
				Id = "zircon", Name = "Zircon", Tier = 2, Element = E.Ice, Secondary = E.Electric, Recipe = new[] { "sapphire", "topaz" },
				Shape = AttackShape.Chain, Power = 0.48, AttacksPerSecond = 1.1, Range = 3.2, Radius = 1.6, Count = 2, OnHits = { Slow(0.25, 1.5) },
				Blurb = "A frosty spark that jumps to two more enemies and slows each one.",
				Lore = "Not a diamond. Please stop asking.",
			});
			rows.Add(new GemDef
			{
				Id = "iolite", Name = "Iolite", Tier = 2, Element = E.Ice, Secondary = E.Dark, Recipe = new[] { "sapphire", "amethyst" },
				Shape = AttackShape.Beam, Power = 0.75, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Slow(0.2, 1.5) },
				Blurb = "A cold beam that goes through a whole line of enemies and slows it.",
				Lore = "Sailors used it to find the sun. It resents that.",
			});
			rows.Add(new GemDef
			{
				Id = "chrysoberyl", Name = "Chrysoberyl", Tier = 2, Element = E.Nature, Secondary = E.Electric, Recipe = new[] { "emerald", "topaz" },
				Shape = AttackShape.Bolt, Power = 1.06, AttacksPerSecond = 1.4, Range = 3, Auras = { Aura(StatType.CritChance, 0.06, 2) },
				Blurb = "Quick shots, and nearby gems land critical hits more often.",
				Lore = "A cat's eye. It blinks when you aren't looking.",
			});
			rows.Add(new GemDef
			{
				Id = "malachite", Name = "Malachite", Tier = 2, Element = E.Nature, Secondary = E.Dark, Recipe = new[] { "emerald", "amethyst" },
				Shape = AttackShape.Splash, Power = 0.89, AttacksPerSecond = 0.8, Range = 3, Radius = 1.1, OnHits = { Poison(0.1, 4) },
				Blurb = "Bursts into a cloud that poisons a whole group.",
				Lore = "Every ring is a grudge.",
			});
			rows.Add(new GemDef
			{
				Id = "ametrine", Name = "Ametrine", Tier = 2, Element = E.Electric, Secondary = E.Dark, Recipe = new[] { "topaz", "amethyst" },
				Shape = AttackShape.Bolt, Power = 0.93, AttacksPerSecond = 1.2, Range = 3.2, Special = "charged", SpecialValue = 4, SpecialCount = 5,
				Blurb = "Every fifth shot hits four times as hard.",
				Lore = "One, two, three, four, sorry.",
			});
		}
	}
}
