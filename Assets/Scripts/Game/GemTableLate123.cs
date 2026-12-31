using System.Collections.Generic;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	// The second half of tiers 1 to 3: the three basics that turn up later (Flint, Pearl, Quartz), what they make, and more to do with the first five.
	public static partial class GemLibrary
	{
		static void AddLateTier1(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "flint", Name = "Flint", Tier = 1, Element = E.Earth, Source = GemSource.Basic, UnlockRound = 100,
				Shape = AttackShape.Bolt, Power = 1.67, AttacksPerSecond = 0.8, Range = 3, OnHits = { Break(0.2, 4) },
				Blurb = "The first stone that breaks things: each hit lowers armour and magic resistance for a while.",
				Lore = "The oldest tool in the box. It remembers the box being invented.",
			});
			rows.Add(new GemDef
			{
				Id = "pearl", Name = "Pearl", Tier = 1, Element = E.Water, Source = GemSource.Basic, UnlockRound = 300,
				Shape = AttackShape.Bolt, Power = 1.58, AttacksPerSecond = 0.9, Range = 3.1, OnHits = { Push(0.35, 0.3) },
				Blurb = "Its hits often push an enemy back down the road.",
				Lore = "Took years to make, out of pure annoyance.",
			});
			rows.Add(new GemDef
			{
				Id = "quartz", Name = "Quartz", Tier = 1, Element = E.Light, Source = GemSource.Basic, UnlockRound = 900,
				Shape = AttackShape.Beam, Power = 1.43, AttacksPerSecond = 0.8, Range = 3.3,
				Blurb = "A beam of light that goes through every enemy in line.",
				Lore = "Perfectly clear. About everything, all the time.",
			});
		}

		static void AddLateTier2(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "sardonyx", Name = "Sardonyx", Tier = 2, Element = E.Earth, Recipe = new[] { "flint", "flint" },
				Shape = AttackShape.Splash, Power = 1.65, AttacksPerSecond = 0.6, Range = 3, Radius = 1.1, OnHits = { Break(0.25, 4) },
				Blurb = "Slow, heavy blows that break the armour and magic resistance of a whole group.",
				Lore = "Layer upon layer of opinion.",
			});
			rows.Add(new GemDef
			{
				Id = "cinnabar", Name = "Cinnabar", Tier = 2, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "flint", "ruby" },
				Shape = AttackShape.Splash, Power = 0.86, AttacksPerSecond = 0.9, Range = 3, Radius = 1.1, OnHits = { Break(0.2, 3), Burn(0.2, 3) },
				Blurb = "Bursts that break armour and leave a group burning.",
				Lore = "Do not lick. We've had to put up a sign.",
			});
			rows.Add(new GemDef
			{
				Id = "kyanite", Name = "Kyanite", Tier = 2, Element = E.Earth, Secondary = E.Ice, Recipe = new[] { "flint", "sapphire" },
				Shape = AttackShape.Beam, Power = 0.65, AttacksPerSecond = 0.8, Range = 3.4, OnHits = { Break(0.2, 3), Slow(0.2, 2) },
				Blurb = "A blade of a beam that slows everyone in line and breaks their armour.",
				Lore = "Hard one way, soft the other. Ask politely which.",
			});
			rows.Add(new GemDef
			{
				Id = "unakite", Name = "Unakite", Tier = 2, Element = E.Earth, Secondary = E.Nature, Recipe = new[] { "flint", "emerald" },
				Shape = AttackShape.Splash, Power = 0.89, AttacksPerSecond = 0.7, Range = 3, Radius = 1.2, OnHits = { Poison(0.1, 4), Break(0.15, 3) },
				Blurb = "Mossy boulders that poison a group and break its armour.",
				Lore = "A garden that gave up halfway.",
			});
			rows.Add(new GemDef
			{
				Id = "tigers_eye", Name = "Tiger's Eye", Tier = 2, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "flint", "topaz" },
				Shape = AttackShape.Bolt, Power = 0.53, AttacksPerSecond = 1.6, Range = 3.2, Special = "opener", SpecialValue = 1.8,
				Blurb = "Quick shots that hit much harder while an enemy is still nearly unhurt.",
				Lore = "It saw you first. It always does.",
			});
			rows.Add(new GemDef
			{
				Id = "smoky_quartz", Name = "Smoky Quartz", Tier = 2, Element = E.Earth, Secondary = E.Dark, Recipe = new[] { "flint", "amethyst" },
				Shape = AttackShape.Bolt, Power = 1.01, AttacksPerSecond = 0.6, Range = 3.6, OnHits = { Curse(0.12, 3) }, Special = "patience", SpecialValue = 0.35, SpecialCount = 6,
				Blurb = "Curses what it hits. The longer it goes without shooting, the harder the next shot.",
				Lore = "It isn't brooding. This is just its face.",
			});
			rows.Add(new GemDef
			{
				Id = "coral", Name = "Coral", Tier = 2, Element = E.Water, Secondary = E.Fire, Recipe = new[] { "pearl", "ruby" },
				Shape = AttackShape.Splash, Power = 0.99, AttacksPerSecond = 0.9, Range = 3, Radius = 1, OnHits = { Burn(0.2, 3), Push(0.3, 0.2) },
				Blurb = "Scalding splashes that leave a group burning and sometimes push it back.",
				Lore = "Several thousand very small architects.",
			});
			rows.Add(new GemDef
			{
				Id = "larimar", Name = "Larimar", Tier = 2, Element = E.Water, Secondary = E.Ice, Recipe = new[] { "pearl", "sapphire" },
				Shape = AttackShape.Volley, Power = 0.68, AttacksPerSecond = 0.9, Range = 3.1, Count = 2, OnHits = { Slow(0.25, 2), Push(0.3, 0.15) },
				Blurb = "Two cold waves at once that slow enemies, and now and then push back.",
				Lore = "A holiday, compressed.",
			});
			rows.Add(new GemDef
			{
				Id = "amazonite", Name = "Amazonite", Tier = 2, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "pearl", "emerald" },
				Shape = AttackShape.Nova, Power = 0.88, AttacksPerSecond = 0.8, Range = 2.4, OnHits = { Poison(0.08, 4) },
				Blurb = "A ripple that poisons everything close by.",
				Lore = "Has never been near the Amazon. Has been told.",
			});
			rows.Add(new GemDef
			{
				Id = "apatite", Name = "Apatite", Tier = 2, Element = E.Water, Secondary = E.Electric, Recipe = new[] { "pearl", "topaz" },
				Shape = AttackShape.Chain, Power = 0.6, AttacksPerSecond = 1.7, Range = 3.1, Radius = 1.6, Count = 2,
				Blurb = "Fast sparks over wet ground: each jumps to two more enemies.",
				Lore = "Your teeth are made of it. It would like them back.",
			});
			rows.Add(new GemDef
			{
				Id = "black_pearl", Name = "Black Pearl", Tier = 2, Element = E.Water, Secondary = E.Dark, Recipe = new[] { "pearl", "amethyst" },
				Shape = AttackShape.Bolt, Power = 1.18, AttacksPerSecond = 0.8, Range = 3.4, OnHits = { Curse(0.15, 4), Push(0.3, 0.2) },
				Blurb = "Curses what it hits, and sometimes pushes it back.",
				Lore = "Every pirate has a story about it. It has one about them.",
			});
			rows.Add(new GemDef
			{
				Id = "petoskey_stone", Name = "Petoskey Stone", Tier = 2, Element = E.Water, Secondary = E.Earth, Recipe = new[] { "pearl", "flint" },
				Shape = AttackShape.Volley, Power = 1.16, AttacksPerSecond = 0.8, Range = 3, Count = 3, OnHits = { Break(0.15, 3) },
				Blurb = "Throws three old corals at once, and each breaks its target's armour.",
				Lore = "Three hundred and fifty million years old, and still damp.",
			});
			rows.Add(new GemDef
			{
				Id = "nacre", Name = "Mother of Pearl", Tier = 2, Element = E.Water, Recipe = new[] { "pearl", "pearl" },
				Shape = AttackShape.Splash, Power = 1.27, AttacksPerSecond = 0.8, Range = 3.1, Radius = 1.3, OnHits = { Push(0.4, 0.2) },
				Blurb = "Wide, soft splashes that sometimes push a whole group back.",
				Lore = "She's very proud. She'll show you pictures.",
			});
			rows.Add(new GemDef
			{
				Id = "rose_quartz", Name = "Rose Quartz", Tier = 2, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "quartz", "ruby" },
				Shape = AttackShape.Beam, Power = 1.14, AttacksPerSecond = 0.9, Range = 3.3, OnHits = { Burn(0.2, 3) },
				Blurb = "A warm beam that leaves everyone in line burning.",
				Lore = "Said to attract love. Mostly attracts moths.",
			});
			rows.Add(new GemDef
			{
				Id = "danburite", Name = "Danburite", Tier = 2, Element = E.Light, Secondary = E.Ice, Recipe = new[] { "quartz", "sapphire" },
				Shape = AttackShape.Beam, Power = 0.39, AttacksPerSecond = 1.7, Range = 3.4, OnHits = { Slow(0.25, 2) },
				Blurb = "Quick, cool beams that slow everyone in line.",
				Lore = "Winter sunlight. Looks warm. Isn't.",
			});
			rows.Add(new GemDef
			{
				Id = "prasiolite", Name = "Prasiolite", Tier = 2, Element = E.Light, Secondary = E.Nature, Recipe = new[] { "quartz", "emerald" },
				Shape = AttackShape.Beam, Power = 0.95, AttacksPerSecond = 0.8, Range = 3.3, OnHits = { Poison(0.1, 4) },
				Blurb = "Green light that poisons everyone it passes through.",
				Lore = "An amethyst that spent a summer outdoors.",
			});
			rows.Add(new GemDef
			{
				Id = "rutile_quartz", Name = "Rutile Quartz", Tier = 2, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "quartz", "topaz" },
				Shape = AttackShape.Beam, Power = 0.82, AttacksPerSecond = 1.8, Range = 3.1,
				Blurb = "Quick, thin beams that each go through a whole line.",
				Lore = "Full of golden needles. The haystack is still missing.",
			});
			rows.Add(new GemDef
			{
				Id = "charoite", Name = "Charoite", Tier = 2, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "quartz", "amethyst" },
				Shape = AttackShape.Beam, Power = 1.08, AttacksPerSecond = 0.7, Range = 3.5, OnHits = { Curse(0.15, 3) },
				Blurb = "A swirling beam that curses everyone in line.",
				Lore = "Stare at it long enough and it finishes your sentences.",
			});
			rows.Add(new GemDef
			{
				Id = "selenite", Name = "Selenite", Tier = 2, Element = E.Light, Secondary = E.Earth, Recipe = new[] { "quartz", "flint" },
				Shape = AttackShape.Beam, Power = 1.21, AttacksPerSecond = 0.8, Range = 3.4, OnHits = { Break(0.25, 3) },
				Blurb = "A pale blade of light that breaks the armour of everyone in line.",
				Lore = "Named after the moon, who hasn't replied.",
			});
			rows.Add(new GemDef
			{
				Id = "iris_quartz", Name = "Iris Quartz", Tier = 2, Element = E.Light, Secondary = E.Water, Recipe = new[] { "quartz", "pearl" },
				Shape = AttackShape.Beam, Power = 1.45, AttacksPerSecond = 0.8, Range = 3.4, OnHits = { Push(0.3, 0.12) },
				Blurb = "A rainbow that goes through a whole line, and sometimes pushes it back.",
				Lore = "The end of the rainbow, sold separately.",
			});
			rows.Add(new GemDef
			{
				Id = "herkimer", Name = "Herkimer Diamond", Tier = 2, Element = E.Light, Recipe = new[] { "quartz", "quartz" },
				Shape = AttackShape.Bolt, Power = 0.67, AttacksPerSecond = 1.7, Range = 3.6, CritChance = 0.35, CritDamage = 2,
				Blurb = "Quick, sharp shots with very frequent critical hits.",
				Lore = "Not a diamond either. It isn't hiding it, though.",
			});
		}

		static void AddLateTier3(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "bismuth", Name = "Bismuth", Tier = 3, Element = E.Metal, Secondary = E.Electric, Recipe = new[] { "citrine", "onyx" },
				Shape = AttackShape.Bolt, Power = 1.08, AttacksPerSecond = 1.2, Range = 3.2, Special = "windup", SpecialValue = 0.08, SpecialCount = 10,
				Blurb = "Attacks faster with every shot in a row, and starts over after a pause.",
				Lore = "Grows its own staircases. They don't go anywhere.",
			});
			rows.Add(new GemDef
			{
				Id = "dioptase", Name = "Dioptase", Tier = 3, Element = E.Nature, Secondary = E.Ice, Recipe = new[] { "peridot", "turquoise" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.37, AttacksPerSecond = 0.9, Range = 3.2, Count = 3, OnHits = { Slow(0.25, 2), Poison(0.1, 4) },
				Blurb = "Three splinters at once, at enemies it hasn't touched yet. Each slows and poisons.",
				Lore = "The colour other greens have nightmares about.",
			});
			rows.Add(new GemDef
			{
				Id = "spinel", Name = "Spinel", Tier = 3, Element = E.Fire, Recipe = new[] { "carnelian", "carnelian" },
				Shape = AttackShape.Bolt, Power = 0.54, AttacksPerSecond = 0.9, Range = 3.4, OnHits = { Burn(0.3, 3) }, Special = "opener", SpecialValue = 2,
				Blurb = "Leaves its target burning, and hits twice as hard while that enemy is nearly unhurt.",
				Lore = "Spent centuries in crowns under a ruby's name. Not bitter.",
			});
			rows.Add(new GemDef
			{
				Id = "sphene", Name = "Sphene", Tier = 3, Element = E.Electric, Recipe = new[] { "citrine", "citrine" },
				Shape = AttackShape.Bolt, Power = 0.98, AttacksPerSecond = 1.4, Range = 3.2, Special = "gamble", SpecialValue = 2.6,
				Blurb = "Every shot rolls the dice: some barely sting, some hit two and a half times as hard.",
				Lore = "Heads, it wins.",
			});
			rows.Add(new GemDef
			{
				Id = "peacock_ore", Name = "Peacock Ore", Tier = 3, Element = E.Metal, Secondary = E.Fire, Recipe = new[] { "rhodolite", "ametrine" },
				Shape = AttackShape.Volley, Power = 1.14, AttacksPerSecond = 1, Range = 3.2, Count = 2, OnHits = { Break(0.25, 3) },
				Blurb = "Two flashy shots at once, each breaking armour.",
				Lore = "All of the colours, none of the modesty.",
			});
			rows.Add(new GemDef
			{
				Id = "blue_john", Name = "Blue John", Tier = 3, Element = E.Ice, Secondary = E.Dark, Recipe = new[] { "iolite", "iolite" },
				Shape = AttackShape.Beam, Power = 0.56, AttacksPerSecond = 0.7, Range = 3.8, OnHits = { Slow(0.25, 2) }, Special = "duel", SpecialValue = 0.7,
				Blurb = "A cold beam that slows. Hits far harder with only one enemy in range.",
				Lore = "Nobody remembers John.",
			});
			rows.Add(new GemDef
			{
				Id = "lepidolite", Name = "Lepidolite", Tier = 3, Element = E.Dark, Secondary = E.Nature, Recipe = new[] { "onyx", "turquoise" },
				Shape = AttackShape.Nova, Power = 0.75, AttacksPerSecond = 0.8, Range = 2.7, OnHits = { Curse(0.12, 3) },
				Blurb = "Dark pulses that curse everything close by.",
				Lore = "Said to calm the nerves. Not theirs.",
			});
			rows.Add(new GemDef
			{
				Id = "epidote", Name = "Epidote", Tier = 3, Element = E.Nature, Secondary = E.Poison, Recipe = new[] { "peridot", "peridot" },
				Shape = AttackShape.Bolt, Power = 0.69, AttacksPerSecond = 0.6, Range = 3.4, OnHits = { Poison(0.16, 5) }, Special = "patience", SpecialValue = 0.4, SpecialCount = 6,
				Blurb = "Slow, strong poison. The longer it goes without shooting, the harder the next shot.",
				Lore = "Rushes nothing. Least of all this.",
			});
			rows.Add(new GemDef
			{
				Id = "jet", Name = "Jet", Tier = 3, Element = E.Dark, Recipe = new[] { "onyx", "onyx" },
				Shape = AttackShape.Bolt, Power = 0.84, AttacksPerSecond = 0.8, Range = 3.4, Special = "bomb", SpecialValue = 1.2, SpecialCount = 2,
				Blurb = "Leaves a charge on what it hits. Two seconds later it goes off, and hurts everything near.",
				Lore = "Old driftwood with a temper.",
			});
			rows.Add(new GemDef
			{
				Id = "vesuvianite", Name = "Vesuvianite", Tier = 3, Element = E.Fire, Secondary = E.Nature, Recipe = new[] { "carnelian", "chrysoberyl" },
				Shape = AttackShape.Splash, Power = 0.77, AttacksPerSecond = 0.9, Range = 3.1, Radius = 1.2, OnHits = { Burn(0.25, 3) }, Special = "mosaic", SpecialValue = 0.12, SpecialCount = 5,
				Blurb = "Leaves groups burning. Hits harder for every different element among the gems beside it.",
				Lore = "Gets on with everyone. It's exhausting.",
			});
			rows.Add(new GemDef
			{
				Id = "hailstone", Name = "Hailstone", Tier = 3, Element = E.Ice, Secondary = E.Electric, Recipe = new[] { "zircon", "turquoise" },
				Shape = AttackShape.Volley, Power = 0.51, AttacksPerSecond = 1.7, Range = 3.1, Count = 2, OnHits = { Slow(0.2, 1.5) },
				Blurb = "A quick patter of ice, two stones at a time, that slows.",
				Lore = "Reported to be the size of golf balls. By golfers.",
			});
			rows.Add(new GemDef
			{
				Id = "euclase", Name = "Euclase", Tier = 3, Element = E.Ice, Secondary = E.Fire, Recipe = new[] { "zircon", "tanzanite" },
				Shape = AttackShape.Beam, Power = 0.49, AttacksPerSecond = 0.7, Range = 3.7, OnHits = { Slow(0.25, 2), Burn(0.25, 3) },
				Blurb = "One long beam, cold on one side and hot on the other: it slows a whole line and leaves it burning.",
				Lore = "Breaks easily. Takes everyone with it.",
			});
			rows.Add(new GemDef
			{
				Id = "prehnite", Name = "Prehnite", Tier = 3, Element = E.Nature, Secondary = E.Electric, Recipe = new[] { "chrysoberyl", "chrysoberyl" },
				Shape = AttackShape.Support, Range = 2.3, Auras = { Aura(StatType.CritChance, 0.25, 2.3), Aura(StatType.CritDamage, 0.5, 2.3) },
				Blurb = "Doesn't attack. Nearby gems land critical hits more often, and heavier critical hits too.",
				Lore = "Knows what's going to happen. Smiles.",
			});
			rows.Add(new GemDef
			{
				Id = "septarian", Name = "Septarian", Tier = 3, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "sardonyx", "cinnabar" },
				Shape = AttackShape.Splash, Power = 1.34, AttacksPerSecond = 0.7, Range = 3.2, Radius = 1.4, OnHits = { Break(0.3, 4), Stun(0.6, 0.12) },
				Blurb = "Heavy blows that break a group's armour and sometimes stun it.",
				Lore = "A dragon's egg, says the man selling it.",
			});
			rows.Add(new GemDef
			{
				Id = "staurolite", Name = "Staurolite", Tier = 3, Element = E.Earth, Secondary = E.Ice, Recipe = new[] { "sardonyx", "kyanite" },
				Shape = AttackShape.Bolt, Power = 1.65, AttacksPerSecond = 0.6, Range = 3.5, OnHits = { Break(0.35, 4) }, Special = "giant", SpecialValue = 0.6,
				Blurb = "Breaks armour, and hits elites and bosses much harder.",
				Lore = "Two stones that crossed and never made up.",
			});
			rows.Add(new GemDef
			{
				Id = "andalusite", Name = "Andalusite", Tier = 3, Element = E.Earth, Secondary = E.Nature, Recipe = new[] { "unakite", "kyanite" },
				Shape = AttackShape.Beam, Power = 0.77, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Poison(0.12, 4), Break(0.2, 3) },
				Blurb = "A beam that poisons everyone in line and breaks their armour.",
				Lore = "Looks different from every side. So does everyone.",
			});
			rows.Add(new GemDef
			{
				Id = "pietersite", Name = "Pietersite", Tier = 3, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "tigers_eye", "citrine" },
				Shape = AttackShape.Chain, Power = 0.67, AttacksPerSecond = 1.4, Range = 3.2, Radius = 1.7, Count = 3, OnHits = { Break(0.15, 3) },
				Blurb = "A storm in a stone: jumps to three more enemies and breaks their armour.",
				Lore = "The forecast is stone, with stone later.",
			});
			rows.Add(new GemDef
			{
				Id = "cairngorm", Name = "Cairngorm", Tier = 3, Element = E.Earth, Secondary = E.Dark, Recipe = new[] { "smoky_quartz", "onyx" },
				Shape = AttackShape.Bolt, Power = 0.95, AttacksPerSecond = 0.5, Range = 4, Special = "opener", SpecialValue = 2.4,
				Blurb = "One very heavy shot, made to be the first thing an enemy feels.",
				Lore = "Worn by people who own a very large hat.",
			});
			rows.Add(new GemDef
			{
				Id = "magnetite", Name = "Magnetite", Tier = 3, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "tigers_eye", "sardonyx" },
				Shape = AttackShape.Splash, Power = 1.38, AttacksPerSecond = 0.7, Range = 3.3, Radius = 1.3, OnHits = { Break(0.2, 3) }, Special = "gather", SpecialValue = 1,
				Blurb = "Breaks armour, and pulls the enemies in front back to the rest of the group.",
				Lore = "Attractive. Everyone says so. Mostly nails.",
			});
			rows.Add(new GemDef
			{
				Id = "chrysoprase", Name = "Chrysoprase", Tier = 3, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "unakite", "peridot" },
				Shape = AttackShape.Nova, Power = 0.26, AttacksPerSecond = 0.9, Range = 2.6, OnHits = { Poison(0.1, 4), Slow(0.2, 2) },
				Blurb = "A slow green breath that poisons and slows everything close by.",
				Lore = "An apple that never went off.",
			});
			rows.Add(new GemDef
			{
				Id = "wulfenite", Name = "Wulfenite", Tier = 3, Element = E.Fire, Secondary = E.Earth, Recipe = new[] { "cinnabar", "carnelian" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.83, AttacksPerSecond = 0.9, Range = 3.2, Count = 3, OnHits = { Burn(0.25, 3) },
				Blurb = "Hurls three burning panes at enemies that aren't burning yet.",
				Lore = "Stained glass, minus the church.",
			});
			rows.Add(new GemDef
			{
				Id = "conch_pearl", Name = "Conch Pearl", Tier = 3, Element = E.Water, Secondary = E.Fire, Recipe = new[] { "coral", "nacre" },
				Shape = AttackShape.Splash, Power = 0.91, AttacksPerSecond = 0.8, Range = 3.3, Radius = 1.2, OnHits = { Burn(0.25, 3), Push(0.4, 0.2) },
				Blurb = "Hot surf that leaves a group burning and often pushes it back.",
				Lore = "Hold it to your ear. It's complaining.",
			});
			rows.Add(new GemDef
			{
				Id = "hemimorphite", Name = "Hemimorphite", Tier = 3, Element = E.Water, Secondary = E.Ice, Recipe = new[] { "larimar", "aquamarine" },
				Shape = AttackShape.Nova, Power = 0.44, AttacksPerSecond = 0.8, Range = 2.7, OnHits = { Slow(0.2, 2), Freeze(0.6, 0.08) },
				Blurb = "Cold swells that slow everything close by and sometimes freeze it.",
				Lore = "Different at each end. Both ends are cold.",
			});
			rows.Add(new GemDef
			{
				Id = "variscite", Name = "Variscite", Tier = 3, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "amazonite", "turquoise" },
				Shape = AttackShape.Support, Range = 2.2, Auras = { Aura(StatType.Attack, 0.2, 2.2), Aura(StatType.CritChance, 0.16, 2.2) },
				Blurb = "Doesn't attack. Nearby gems hit harder and land critical hits more often.",
				Lore = "A very good listener, for a rock.",
			});
			rows.Add(new GemDef
			{
				Id = "neon_apatite", Name = "Neon Apatite", Tier = 3, Element = E.Water, Secondary = E.Electric, Recipe = new[] { "apatite", "zircon" },
				Shape = AttackShape.Chain, Power = 0.55, AttacksPerSecond = 1.8, Range = 3.3, Radius = 1.7, Count = 3,
				Blurb = "Very fast sparks that each jump to three more enemies.",
				Lore = "Open all night.",
			});
			rows.Add(new GemDef
			{
				Id = "melo_pearl", Name = "Melo Pearl", Tier = 3, Element = E.Water, Secondary = E.Dark, Recipe = new[] { "black_pearl", "iolite" },
				Shape = AttackShape.Bolt, Power = 1.28, AttacksPerSecond = 0.7, Range = 4.2, Special = "sniper", SpecialValue = 0.8,
				Blurb = "The further away its target, the harder it hits.",
				Lore = "Perfectly round, perfectly orange, perfectly aware of it.",
			});
			rows.Add(new GemDef
			{
				Id = "aragonite", Name = "Aragonite", Tier = 3, Element = E.Water, Secondary = E.Earth, Recipe = new[] { "petoskey_stone", "kyanite" },
				Shape = AttackShape.Volley, Power = 1.08, AttacksPerSecond = 0.8, Range = 3.1, Count = 3, OnHits = { Break(0.2, 3) }, Special = "kin", SpecialValue = 0.15, SpecialCount = 4,
				Blurb = "Three spikes that break armour. Hits harder for each touching gem that shares an element.",
				Lore = "A family portrait. Everyone's pointing.",
			});
			rows.Add(new GemDef
			{
				Id = "angel_aura", Name = "Angel Aura", Tier = 3, Element = E.Light, Secondary = E.Ice, Recipe = new[] { "herkimer", "danburite" },
				Shape = AttackShape.Nova, Power = 0.46, AttacksPerSecond = 0.8, Range = 2.7, OnHits = { Slow(0.2, 2) }, Auras = { Aura(StatType.CritDamage, 0.25, 2.2) },
				Blurb = "Soft light that slows everything close by. Nearby gems land heavier critical hits.",
				Lore = "It hums. In tune, annoyingly.",
			});
			rows.Add(new GemDef
			{
				Id = "scapolite", Name = "Scapolite", Tier = 3, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "charoite", "rhodolite" },
				Shape = AttackShape.Beam, Power = 0.76, AttacksPerSecond = 0.8, Range = 3.6, OnHits = { Curse(0.15, 3) }, Special = "afflicted", SpecialValue = 1.4,
				Blurb = "A beam that curses everyone in line, and hits harder where something already ails them.",
				Lore = "Kicks you when you're down. Apologises. Kicks.",
			});
			rows.Add(new GemDef
			{
				Id = "phenakite", Name = "Phenakite", Tier = 3, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "rutile_quartz", "selenite" },
				Shape = AttackShape.Chain, Power = 0.7, AttacksPerSecond = 1.2, Range = 3.4, Radius = 1.8, Count = 3, OnHits = { Blind(0.4, 3) },
				Blurb = "Dazzling sparks that jump to three more enemies and blind them.",
				Lore = "Its name means liar. It denies this.",
			});
			rows.Add(new GemDef
			{
				Id = "pezzottaite", Name = "Pezzottaite", Tier = 3, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "rose_quartz", "prasiolite" },
				Shape = AttackShape.Volley, Power = 0.51, AttacksPerSecond = 1, Range = 3.3, Count = 3, OnHits = { Burn(0.25, 3), Poison(0.1, 4) },
				Blurb = "Three pretty sparks, each of which leaves its enemy burning and poisoned.",
				Lore = "Sweet as raspberries. Same colour, too. Don't.",
			});
		}
	}
}
