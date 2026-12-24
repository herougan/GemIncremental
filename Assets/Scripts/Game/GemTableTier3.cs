using System.Collections.Generic;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	public static partial class GemLibrary
	{
		static void AddTier3(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "opal", Name = "Opal", Tier = 3, Element = E.Fire, Secondary = E.Ice, Recipe = new[] { "ruby", "sapphire", "emerald" },
				Shape = AttackShape.Bolt, Power = 0.45, AttacksPerSecond = 1.4, Range = 3.2, OnHits = { Burn(0.35, 2.5, 0.5), Slow(0.35, 2, 0.5), Poison(0.2, 4, 0.5) },
				Blurb = "Every shot may burn, slow or poison, or all three.",
				Lore = "It couldn't choose, so it didn't.",
			});
			rows.Add(new GemDef
			{
				Id = "garnet", Name = "Garnet", Tier = 3, Element = E.Fire, Secondary = E.Dark, Recipe = new[] { "topaz", "amethyst", "ruby" },
				Shape = AttackShape.Bolt, Power = 1.55, AttacksPerSecond = 0.9, Range = 3.3, CritChance = 0.1, Special = "burst", SpecialValue = 1.5,
				Blurb = "Enemies it kills burst, and hurt everything around them.",
				Lore = "A pomegranate seed with a temper.",
			});
			rows.Add(new GemDef
			{
				Id = "moonstone", Name = "Moonstone", Tier = 3, Element = E.Ice, Secondary = E.Electric, Recipe = new[] { "zircon", "aquamarine" },
				Shape = AttackShape.Bolt, Power = 0.69, AttacksPerSecond = 1.1, Range = 3.2, OnHits = { Slow(0.25, 2) }, Auras = { Aura(StatType.AttackSpeed, 0.1, 2) },
				Blurb = "Slows what it hits, and nearby gems attack faster.",
				Lore = "Glows a little brighter on the nights you can't sleep.",
			});
			rows.Add(new GemDef
			{
				Id = "lapis", Name = "Lapis", Tier = 3, Element = E.Ice, Secondary = E.Dark, Recipe = new[] { "iolite", "aquamarine" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 0.69, AttacksPerSecond = 1.3, Range = 3.4, OnHits = { Slow(0.2, 1.5) }, Special = "focus", SpecialValue = 0.15, SpecialCount = 8,
				Blurb = "Slows the toughest enemy, and hits it harder with every shot in a row.",
				Lore = "Kings wore it to look wise. It worked on some of them.",
			});
			rows.Add(new GemDef
			{
				Id = "jasper", Name = "Jasper", Tier = 3, Element = E.Fire, Secondary = E.Nature, Recipe = new[] { "alexandrite", "carnelian" },
				Shape = AttackShape.Nova, Power = 0.85, AttacksPerSecond = 1, Range = 2.2, OnHits = { Burn(0.3, 2.5) },
				Blurb = "Pulses of heat that leave everything close by burning.",
				Lore = "A campfire, pressed flat.",
			});
			rows.Add(new GemDef
			{
				Id = "bloodstone", Name = "Bloodstone", Tier = 3, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "alexandrite", "peridot" },
				Shape = AttackShape.Bolt, Power = 0.78, AttacksPerSecond = 1, Range = 3.2, OnHits = { Poison(0.12, 4) }, Special = "afflicted", SpecialValue = 1.4,
				Blurb = "Poisons, and hits harder on anything already suffering.",
				Lore = "The red spots are new.",
			});
			rows.Add(new GemDef
			{
				Id = "jade", Name = "Jade", Tier = 3, Element = E.Nature, Secondary = E.Electric, Recipe = new[] { "chrysoberyl", "peridot" }, Targets = Pick.fresh,
				Shape = AttackShape.Chain, Power = 0.58, AttacksPerSecond = 1.1, Range = 3.2, Radius = 1.7, Count = 2, OnHits = { Poison(0.1, 4) },
				Blurb = "Its poison jumps from the target to two more enemies.",
				Lore = "Carved smooth by somebody very patient.",
			});
			rows.Add(new GemDef
			{
				Id = "labradorite", Name = "Labradorite", Tier = 3, Element = E.Ice, Secondary = E.Nature, Recipe = new[] { "turquoise", "aquamarine" },
				Shape = AttackShape.Beam, Power = 0.74, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Slow(0.2, 1.5), Blind(0.5, 3) },
				Blurb = "A flash that slows and blinds a whole line. Blind enemies can't dodge, and hurt the Core less.",
				Lore = "Dull grey, until it isn't.",
			});
			rows.Add(new GemDef
			{
				Id = "fluorite", Name = "Fluorite", Tier = 3, Element = E.Electric, Secondary = E.Ice, Recipe = new[] { "zircon", "citrine" },
				Shape = AttackShape.Chain, Power = 0.68, AttacksPerSecond = 1.4, Range = 3.2, Radius = 1.7, Count = 4,
				Blurb = "Its spark jumps on to four more enemies.",
				Lore = "Eight sides, no waiting.",
			});
			rows.Add(new GemDef
			{
				Id = "tourmaline", Name = "Tourmaline", Tier = 3, Element = E.Nature, Secondary = E.Dark, Recipe = new[] { "malachite", "peridot" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.58, AttacksPerSecond = 0.8, Range = 3.2, Count = 3, OnHits = { Poison(0.1, 4), Curse(0.1, 3) },
				Blurb = "Three shots at once, each one poisoning and cursing its target.",
				Lore = "A slice of watermelon you shouldn't eat.",
			});
			rows.Add(new GemDef
			{
				Id = "beryl", Name = "Beryl", Tier = 3, Element = E.Ice, Recipe = new[] { "aquamarine", "aquamarine" },
				Shape = AttackShape.Bolt, Power = 1.09, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Slow(0.3, 2), Freeze(1, 0.25) },
				Blurb = "Slows its target, and now and then freezes it solid.",
				Lore = "Stands very straight and disapproves of slouching.",
			});
			rows.Add(new GemDef
			{
				Id = "morganite", Name = "Morganite", Tier = 3, Element = E.Fire, Secondary = E.Light, Recipe = new[] { "sunstone", "carnelian" },
				Shape = AttackShape.Splash, Power = 0.77, AttacksPerSecond = 0.9, Range = 3, Radius = 1, OnHits = { Burn(0.25, 2.5) }, Auras = { Aura(StatType.Attack, 0.1, 2) },
				Blurb = "Splashes fire that leaves a burn, and nearby gems hit harder.",
				Lore = "Soft pink. Do not be fooled.",
			});
			rows.Add(new GemDef
			{
				Id = "kunzite", Name = "Kunzite", Tier = 3, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "ametrine", "sunstone" },
				Shape = AttackShape.Beam, Power = 1.06, AttacksPerSecond = 0.7, Range = 3.7, OnHits = { Curse(0.12, 3) }, Auras = { Aura(StatType.CritDamage, 0.2, 2) },
				Blurb = "A beam that curses everything in line. Nearby gems land heavier critical hits.",
				Lore = "It fades in the sun and blames everyone else.",
			});
			rows.Add(new GemDef
			{
				Id = "agate", Name = "Agate", Tier = 3, Element = E.Earth, Secondary = E.Nature, Recipe = new[] { "malachite", "alexandrite" },
				Shape = AttackShape.Splash, Power = 1.48, AttacksPerSecond = 0.7, Range = 3, Radius = 1.2, OnHits = { Stun(0.6, 0.2) },
				Blurb = "Heavy splashes that sometimes stun.",
				Lore = "Each ring took a thousand years. It has time.",
			});
			rows.Add(new GemDef
			{
				Id = "obsidian", Name = "Obsidian", Tier = 3, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "rhodolite", "onyx" },
				Shape = AttackShape.Volley, Power = 0.96, AttacksPerSecond = 0.9, Range = 3.2, Count = 3, CritChance = 0.2, CritDamage = 2,
				Blurb = "Throws three razor shards that often land critical hits.",
				Lore = "What a volcano makes when it's in a hurry.",
			});
			rows.Add(new GemDef
			{
				Id = "amber", Name = "Amber", Tier = 3, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "alexandrite", "chrysoberyl" },
				Shape = AttackShape.Splash, Power = 0.42, AttacksPerSecond = 0.7, Range = 3, Radius = 1.2, OnHits = { Slow(0.38, 2.5) },
				Blurb = "Splashes sticky resin that slows a whole group to a crawl.",
				Lore = "The fly inside is called Gerald.",
			});
			rows.Add(new GemDef
			{
				Id = "pyrite", Name = "Pyrite", Tier = 3, Element = E.Metal, Secondary = E.Electric, Recipe = new[] { "citrine", "rhodolite" },
				Shape = AttackShape.Bolt, Power = 0.89, AttacksPerSecond = 1.8, Range = 3, OnHits = { Break(0.25, 3) },
				Blurb = "Quick shots that break armour and magic resistance.",
				Lore = "Fools love it. So do people with hammers.",
			});
			rows.Add(new GemDef
			{
				Id = "hematite", Name = "Hematite", Tier = 3, Element = E.Metal, Secondary = E.Dark, Recipe = new[] { "onyx", "ametrine" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 1.97, AttacksPerSecond = 0.6, Range = 3.4, OnHits = { Break(0.45, 4) },
				Blurb = "Slow, heavy blows that break the toughest enemy's armour and magic resistance.",
				Lore = "Heavier than it looks, and it looks heavy.",
			});
			rows.Add(new GemDef
			{
				Id = "azurite", Name = "Azurite", Tier = 3, Element = E.Water, Secondary = E.Ice, Recipe = new[] { "tanzanite", "aquamarine" },
				Shape = AttackShape.Splash, Power = 1.06, AttacksPerSecond = 0.8, Range = 3.1, Radius = 1.1, OnHits = { Push(0.5, 0.5) },
				Blurb = "Waves that splash a group and often push it back.",
				Lore = "Put it to your ear and you'll get wet.",
			});
			rows.Add(new GemDef
			{
				Id = "celestine", Name = "Celestine", Tier = 3, Element = E.Water, Secondary = E.Light, Recipe = new[] { "tanzanite", "sunstone" },
				Shape = AttackShape.Support, Range = 2.3, Auras = { Aura(StatType.AttackSpeed, 0.3, 2.3) },
				Blurb = "Doesn't attack. Nearby gems attack much faster.",
				Lore = "Cracked open, it's all sky.",
			});
			rows.Add(new GemDef
			{
				Id = "heliodor", Name = "Heliodor", Tier = 3, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "sunstone", "citrine" },
				Shape = AttackShape.Beam, Power = 0.86, AttacksPerSecond = 1.6, Range = 3.2, Auras = { Aura(StatType.CritChance, 0.06, 2) },
				Blurb = "A quick beam through a whole line. Nearby gems land critical hits more often.",
				Lore = "It means gift of the sun. The sun wants it back.",
			});
			rows.Add(new GemDef
			{
				Id = "serpentine", Name = "Serpentine", Tier = 3, Element = E.Poison, Secondary = E.Nature, Recipe = new[] { "malachite", "malachite" },
				Shape = AttackShape.Bolt, Power = 0.76, AttacksPerSecond = 1.1, Range = 3.2, OnHits = { Poison(0.15, 5) }, Special = "burst", SpecialValue = 0.8,
				Blurb = "Strong poison. What it kills bursts, and poisons everything around it.",
				Lore = "It uncoils when it thinks you've gone.",
			});
			rows.Add(new GemDef
			{
				Id = "sodalite", Name = "Sodalite", Tier = 3, Element = E.Water, Secondary = E.Dark, Recipe = new[] { "tanzanite", "iolite" },
				Shape = AttackShape.Beam, Power = 1.16, AttacksPerSecond = 0.7, Range = 3.5, OnHits = { Curse(0.1, 3), Push(0.35, 0.4) },
				Blurb = "A dark current that curses a whole line and often pushes it back.",
				Lore = "The deep end.",
			});
			rows.Add(new GemDef
			{
				Id = "rhodochrosite", Name = "Rhodochrosite", Tier = 3, Element = E.Fire, Secondary = E.Earth, Recipe = new[] { "rhodolite", "alexandrite" },
				Shape = AttackShape.Splash, Power = 1.22, AttacksPerSecond = 0.45, Range = 4, Radius = 1.6, OnHits = { Burn(0.25, 3) },
				Blurb = "Lobs a slow, huge fireball that leaves a wide area burning.",
				Lore = "Nobody can spell it. Everybody ducks.",
			});
			rows.Add(new GemDef
			{
				Id = "howlite", Name = "Howlite", Tier = 3, Element = E.Earth, Secondary = E.Light, Recipe = new[] { "malachite", "sunstone" },
				Shape = AttackShape.Support, Range = 2.3, Auras = { Aura(StatType.Attack, 0.3, 2.3) },
				Blurb = "Doesn't attack. Nearby gems hit much harder.",
				Lore = "A very good listener.",
			});
		}
	}
}
