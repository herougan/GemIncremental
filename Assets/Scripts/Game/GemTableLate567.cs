using System.Collections.Generic;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	// The second half of tiers 5 to 7.
	public static partial class GemLibrary
	{
		static void AddLateTier5(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "widows_garnet", Name = "Widow's Garnet", Tier = 5, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "black_spinel", "blue_garnet" },
				Shape = AttackShape.Bolt, Power = 0.5, AttacksPerSecond = 0.6, Range = 3.9, OnHits = { Burn(0.35, 4) }, Special = "opener", SpecialValue = 2.8,
				Blurb = "Leaves its target burning. Its shots hit nearly three times as hard while an enemy is still nearly unhurt.",
				Lore = "She's had nine husbands. The tenth one's early.",
			});
			rows.Add(new GemDef
			{
				Id = "jackpot_garnet", Name = "Jackpot Garnet", Tier = 5, Element = E.Fire, Secondary = E.Gold, Recipe = new[] { "mandarin_garnet", "amberina" },
				Shape = AttackShape.Volley, Power = 0.41, AttacksPerSecond = 1.2, Range = 3.5, Count = 4, OnHits = { Burn(0.25, 3) }, Special = "gamble", SpecialValue = 3,
				Blurb = "Four shots that leave enemies burning. Every volley rolls the dice, from feeble to three times as hard.",
				Lore = "Three cherries. It's always three cherries.",
			});
			rows.Add(new GemDef
			{
				Id = "clockwork_cobalt", Name = "Clockwork Cobalt", Tier = 5, Element = E.Metal, Secondary = E.Electric, Recipe = new[] { "cobaltite", "musgravite" },
				Shape = AttackShape.Bolt, Power = 0.55, AttacksPerSecond = 1.5, Range = 3.6, OnHits = { Break(0.35, 4) }, Special = "windup", SpecialValue = 0.12, SpecialCount = 12,
				Blurb = "Breaks armour. Winds itself up: each shot in a row comes faster, until it has to pause.",
				Lore = "Tick. Tick. Tick. Sorry, did you want it to stop?",
			});
			rows.Add(new GemDef
			{
				Id = "chameleon_stone", Name = "Chameleon Stone", Tier = 5, Element = E.Nature, Secondary = E.Electric, Recipe = new[] { "zultanite", "paraiba" },
				Shape = AttackShape.Bolt, Power = 0.59, AttacksPerSecond = 1.2, Range = 3.7, OnHits = { Poison(0.15, 4) }, Special = "mosaic", SpecialValue = 0.22, SpecialCount = 7,
				Blurb = "Poisons, and hits harder for every different element among the gems beside it.",
				Lore = "You've walked past it four times.",
			});
			rows.Add(new GemDef
			{
				Id = "will_o_wisp", Name = "Will-o'-Wisp", Tier = 5, Element = E.Poison, Secondary = E.Light, Recipe = new[] { "hyalite", "taaffeite" },
				Shape = AttackShape.Nova, Power = 0.52, AttacksPerSecond = 1, Range = 3, OnHits = { Poison(0.12, 4), Blind(0.4, 3) },
				Blurb = "A drifting light that poisons and blinds everything close by.",
				Lore = "Follow it. Everyone else did.",
			});
			rows.Add(new GemDef
			{
				Id = "whiteout", Name = "Whiteout", Tier = 5, Element = E.Ice, Secondary = E.Light, Recipe = new[] { "cryolite", "star_sapphire" },
				Shape = AttackShape.Splash, Power = 0.53, AttacksPerSecond = 0.7, Range = 3.7, Radius = 1.7, OnHits = { Slow(0.3, 2), Blind(0.5, 3) },
				Blurb = "A blizzard that slows and blinds a very wide group.",
				Lore = "There's a cabin in there, with someone waving. Probably.",
			});
			rows.Add(new GemDef
			{
				Id = "oilslick_opal", Name = "Oilslick Opal", Tier = 5, Element = E.Metal, Secondary = E.Dark, Recipe = new[] { "covellite", "black_opal" },
				Shape = AttackShape.Splash, Power = 0.67, AttacksPerSecond = 0.8, Range = 3.5, Radius = 1.2, OnHits = { Break(0.3, 3) }, Special = "pool", SpecialValue = 0.6, SpecialCount = 4,
				Blurb = "Breaks a group's armour, and the ground it hits keeps hurting whoever stands there.",
				Lore = "Iridescent. Flammable. Mostly flammable.",
			});
			rows.Add(new GemDef
			{
				Id = "nightbloom", Name = "Nightbloom", Tier = 5, Element = E.Dark, Secondary = E.Nature, Recipe = new[] { "hackmanite", "muzo_emerald" },
				Shape = AttackShape.Nova, Power = 0.26, AttacksPerSecond = 0.5, Range = 3.1, OnHits = { Poison(0.18, 5), Curse(0.15, 4) }, Special = "patience", SpecialValue = 0.35, SpecialCount = 6,
				Blurb = "Opens rarely, then poisons and curses everything close by. The longer it goes without attacking, the harder it hits.",
				Lore = "Blooms once a century. This is its eleventh this week.",
			});
			rows.Add(new GemDef
			{
				Id = "dragonscale_emerald", Name = "Dragonscale Emerald", Tier = 5, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "uvarovite", "pigeon_ruby" },
				Shape = AttackShape.Volley, Power = 0.58, AttacksPerSecond = 0.9, Range = 3.6, Count = 3, OnHits = { Burn(0.3, 3), Poison(0.12, 4) },
				Blurb = "Three scales at a time, each of which leaves its enemy burning and poisoned.",
				Lore = "Shed, not taken. That's what it says on the box.",
			});
			rows.Add(new GemDef
			{
				Id = "hourglass_diamond", Name = "Hourglass Diamond", Tier = 5, Element = E.Light, Secondary = E.Earth, Recipe = new[] { "diamond", "painite" },
				Shape = AttackShape.Beam, Power = 0.99, AttacksPerSecond = 0.7, Range = 4, OnHits = { Break(0.3, 3) }, Special = "duel", SpecialValue = 1,
				Blurb = "A beam that breaks the armour of everyone in line. Hits twice as hard with only one enemy in range.",
				Lore = "Every grain is a second. It dropped a few.",
			});
			rows.Add(new GemDef
			{
				Id = "wishing_glass", Name = "Wishing Glass", Tier = 5, Element = E.Light, Secondary = E.Water, Recipe = new[] { "glass", "sea_glass" },
				Shape = AttackShape.Support, Range = 2.4, Auras = { Aura(StatType.CritChance, 0.38, 2.4), Aura(StatType.CritDamage, 0.5, 2.4) },
				Blurb = "Doesn't attack. Nearby gems land critical hits more often, and heavier critical hits too.",
				Lore = "Three wishes, minus handling.",
			});
			rows.Add(new GemDef
			{
				Id = "winters_tear", Name = "Winter's Tear", Tier = 5, Element = E.Ice, Secondary = E.Water, Recipe = new[] { "jeremejevite", "benitoite" },
				Shape = AttackShape.Bolt, Power = 1.04, AttacksPerSecond = 0.7, Range = 4, OnHits = { Slow(0.3, 3), Freeze(0.8, 0.12) }, Special = "shatter", SpecialValue = 1.8,
				Blurb = "Slows, and sometimes freezes. Hits much harder on anything slowed, frozen or stunned.",
				Lore = "It cried once. The lake's still there.",
			});
			rows.Add(new GemDef
			{
				Id = "briar_beryl", Name = "Briar Beryl", Tier = 5, Element = E.Dark, Secondary = E.Nature, Recipe = new[] { "red_beryl", "tsavorite" },
				Shape = AttackShape.Nova, Power = 0.5, AttacksPerSecond = 0.8, Range = 2.9, OnHits = { Poison(0.14, 4) }, Special = "afflicted", SpecialValue = 1.5,
				Blurb = "Thorns that poison everything close by, and hurt more wherever something already ails an enemy.",
				Lore = "Beautiful, and it bites. Mostly it bites.",
			});
			rows.Add(new GemDef
			{
				Id = "comet_heart", Name = "Comet Heart", Tier = 5, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "tektite", "mozanite" },
				Shape = AttackShape.Splash, Power = 0.61, AttacksPerSecond = 0.9, Range = 3.7, Radius = 1.4, OnHits = { Burn(0.3, 3) }, Special = "meteor", SpecialValue = 2.5, SpecialCount = 4,
				Blurb = "Leaves groups burning. Every fourth attack also drops a rock on its target.",
				Lore = "Back in seventy-six years. Leave a light on.",
			});
			rows.Add(new GemDef
			{
				Id = "deep_kimberlite", Name = "Deep Kimberlite", Tier = 5, Element = E.Earth, Secondary = E.Metal, Recipe = new[] { "kimberlite", "diamond" },
				Shape = AttackShape.Bolt, Power = 2.17, AttacksPerSecond = 0.6, Range = 3.8, OnHits = { Break(0.35, 4) }, Special = "overkill", SpecialValue = 1.8,
				Blurb = "Breaks armour. When a blow kills with strength to spare, what's left over jumps to the next enemy, nearly twice as hard.",
				Lore = "From two hundred kilometres down. The lift was out.",
			});
			rows.Add(new GemDef
			{
				Id = "grovestone", Name = "Grovestone", Tier = 5, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "seraphinite", "demantoid" },
				Shape = AttackShape.Support, Range = 2.4, Auras = { Aura(StatType.Attack, 0.28, 2.4), Aura(StatType.AttackSpeed, 0.17, 2.4) },
				Blurb = "Doesn't attack. Nearby gems hit harder, and nearby gems attack faster.",
				Lore = "Plant it facing north. It'll turn round anyway.",
			});
			rows.Add(new GemDef
			{
				Id = "faultline", Name = "Faultline", Tier = 5, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "eudialyte", "ammolite" },
				Shape = AttackShape.Beam, Power = 1.47, AttacksPerSecond = 0.7, Range = 3.9, OnHits = { Stun(0.7, 0.12), Break(0.25, 3) },
				Blurb = "The ground splits under a whole line: it breaks their armour, and stuns some of them.",
				Lore = "It's nobody's fault. It's a fault.",
			});
			rows.Add(new GemDef
			{
				Id = "midnight_morion", Name = "Midnight Morion", Tier = 5, Element = E.Dark, Recipe = new[] { "morion", "siberian_amethyst" },
				Shape = AttackShape.Bolt, Power = 1.36, AttacksPerSecond = 0.5, Range = 4.4, OnHits = { Curse(0.2, 5) }, Special = "execute", SpecialValue = 2.8,
				Blurb = "Curses its target. One enormous shot at a time, far harder on an enemy that's badly hurt.",
				Lore = "The twelfth stroke. The other eleven were a courtesy.",
			});
			rows.Add(new GemDef
			{
				Id = "northern_larvikite", Name = "Northern Larvikite", Tier = 5, Element = E.Ice, Secondary = E.Metal, Recipe = new[] { "larvikite", "musgravite" },
				Shape = AttackShape.Beam, Power = 0.45, AttacksPerSecond = 0.8, Range = 4, OnHits = { Slow(0.3, 2), Break(0.3, 3) }, Special = "giant", SpecialValue = 0.6,
				Blurb = "Slows a line and breaks its armour, and hits elites and bosses much harder.",
				Lore = "On clear nights it shows you the way. On others, it guesses.",
			});
			rows.Add(new GemDef
			{
				Id = "standing_stones", Name = "Standing Stones", Tier = 5, Element = E.Earth, Secondary = E.Light, Recipe = new[] { "orthoceras", "glass" },
				Shape = AttackShape.Volley, Power = 0.93, AttacksPerSecond = 0.8, Range = 3.5, Count = 4, OnHits = { Break(0.25, 3) }, Special = "kin", SpecialValue = 0.22, SpecialCount = 6,
				Blurb = "Four blows that break armour. Hits harder for each touching gem that shares an element.",
				Lore = "Nobody knows who put them there. They do.",
			});
			rows.Add(new GemDef
			{
				Id = "trench_pearl", Name = "Trench Pearl", Tier = 5, Element = E.Dark, Secondary = E.Water, Recipe = new[] { "tahitian_pearl", "taaffeite" },
				Shape = AttackShape.Volley, Power = 0.64, AttacksPerSecond = 0.8, Range = 3.9, Count = 3, OnHits = { Curse(0.18, 3) }, Special = "reap", SpecialValue = 0.13,
				Blurb = "Three shots that curse, and finish off any enemy left nearly dead. Elites and bosses take double damage there instead.",
				Lore = "It has its own light. It uses it as bait.",
			});
			rows.Add(new GemDef
			{
				Id = "siren_conch", Name = "Siren Conch", Tier = 5, Element = E.Water, Secondary = E.Light, Recipe = new[] { "queen_conch", "akoya_pearl" },
				Shape = AttackShape.Nova, Power = 1.18, AttacksPerSecond = 0.8, Range = 3, Auras = { Aura(StatType.CritDamage, 0.3, 2.3) }, Special = "tidal", SpecialValue = 0.7, SpecialCount = 6,
				Blurb = "Sings at everything close by, and every sixth note pushes it back. Nearby gems land heavier critical hits.",
				Lore = "You know this one. Everybody drowns to it.",
			});
			rows.Add(new GemDef
			{
				Id = "riptide_stone", Name = "Riptide Stone", Tier = 5, Element = E.Water, Secondary = E.Electric, Recipe = new[] { "triton_stone", "paraiba" },
				Shape = AttackShape.Chain, Power = 0.52, AttacksPerSecond = 1.6, Range = 3.6, Radius = 1.9, Count = 4, Special = "storm", SpecialValue = 1.5, SpecialCount = 6,
				Blurb = "Jumps to four more enemies. Every sixth attack also strikes everything in range.",
				Lore = "Swim sideways.",
			});
			rows.Add(new GemDef
			{
				Id = "lagoon_opal", Name = "Lagoon Opal", Tier = 5, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "shattuckite", "grandidierite" },
				Shape = AttackShape.Splash, Power = 0.36, AttacksPerSecond = 0.8, Range = 3.5, Radius = 1.5, OnHits = { Poison(0.13, 4), Slow(0.25, 2) },
				Blurb = "Warm green water that poisons and slows a whole group.",
				Lore = "No swimming. No, really. Look at the sign. Look at what's holding it.",
			});
			rows.Add(new GemDef
			{
				Id = "halo_quartz", Name = "Halo Quartz", Tier = 5, Element = E.Light, Secondary = E.Water, Recipe = new[] { "aqua_aura", "akoya_pearl" },
				Shape = AttackShape.Support, Range = 2.4, Auras = { Aura(StatType.Attack, 0.32, 2.4), Aura(StatType.CritDamage, 0.5, 2.4) },
				Blurb = "Doesn't attack. Nearby gems hit harder and land heavier critical hits.",
				Lore = "Good. Not even smug about it. It's unsettling.",
			});
			rows.Add(new GemDef
			{
				Id = "blushing_star", Name = "Blushing Star", Tier = 5, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "poudretteite", "padparadscha" },
				Shape = AttackShape.Volley, Power = 0.45, AttacksPerSecond = 1.2, Range = 3.7, Count = 4, OnHits = { Burn(0.3, 3) }, Special = "first_strike", SpecialValue = 2.5,
				Blurb = "Four sparks that leave enemies burning. The first hit on each enemy is always critical, and much harder.",
				Lore = "You looked at it. It noticed.",
			});
			rows.Add(new GemDef
			{
				Id = "kaleidoscope", Name = "Kaleidoscope", Tier = 5, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "rainbow_lattice", "paraiba" },
				Shape = AttackShape.Chain, Power = 0.56, AttacksPerSecond = 1.3, Range = 3.6, Radius = 1.9, Count = 4, OnHits = { Blind(0.4, 3) }, Special = "mosaic", SpecialValue = 0.2, SpecialCount = 7,
				Blurb = "Jumps to four more enemies and blinds them. Hits harder for every different element among the gems beside it.",
				Lore = "Turn it. No, the other way. Oh, that's lovely.",
			});
			rows.Add(new GemDef
			{
				Id = "ghost_lattice", Name = "Ghost Lattice", Tier = 5, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "rainbow_lattice", "hackmanite" },
				Shape = AttackShape.Beam, Power = 0.73, AttacksPerSecond = 0.9, Range = 3.9, OnHits = { Curse(0.18, 3) }, Special = "pierce",
				Blurb = "A beam that curses everyone in line, and goes straight through armour and magic resistance.",
				Lore = "You can see through it. It can see through you.",
			});
		}

		static void AddLateTier6(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "widows_crown", Name = "Widow's Crown", Tier = 6, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "widows_garnet", "thundereye" },
				Shape = AttackShape.Bolt, Power = 0.26, AttacksPerSecond = 0.6, Range = 4.2, OnHits = { Burn(0.4, 4), Curse(0.2, 4) }, Special = "opener", SpecialValue = 3,
				Blurb = "Curses its target and leaves it burning. Hits three times as hard while an enemy is still nearly unhurt.",
				Lore = "She kept the crowns. She kept all the crowns.",
			});
			rows.Add(new GemDef
			{
				Id = "midas_garnet", Name = "Midas Garnet", Tier = 6, Element = E.Gold, Secondary = E.Fire, Recipe = new[] { "jackpot_garnet", "sunforged_amber" },
				Shape = AttackShape.Volley, Power = 0.34, AttacksPerSecond = 1.2, Range = 3.7, Count = 5, OnHits = { Burn(0.3, 3) }, Special = "gamble", SpecialValue = 3.2,
				Blurb = "Five golden shots that leave enemies burning. Every volley rolls the dice, from feeble to over three times as hard.",
				Lore = "Everything it touches. Everything. Don't shake hands.",
			});
			rows.Add(new GemDef
			{
				Id = "perpetual_engine", Name = "Perpetual Engine", Tier = 6, Element = E.Metal, Secondary = E.Electric, Recipe = new[] { "clockwork_cobalt", "tempest_agate" },
				Shape = AttackShape.Bolt, Power = 0.45, AttacksPerSecond = 1.6, Range = 3.8, OnHits = { Break(0.4, 4), Stun(0.4, 0.04) }, Special = "windup", SpecialValue = 0.14, SpecialCount = 14,
				Blurb = "Breaks armour and sometimes stuns. Each shot in a row comes faster, until it has to pause.",
				Lore = "Impossible. It's been told. It keeps going.",
			});
			rows.Add(new GemDef
			{
				Id = "wyrm_emerald", Name = "Wyrm Emerald", Tier = 6, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "dragonscale_emerald", "moldavite" },
				Shape = AttackShape.Splash, Power = 0.36, AttacksPerSecond = 0.9, Range = 3.7, Radius = 1.5, OnHits = { Burn(0.3, 3), Poison(0.13, 4) }, Special = "pool", SpecialValue = 0.7, SpecialCount = 4,
				Blurb = "Leaves groups burning and poisoned, and the ground it hits keeps hurting whoever stands there.",
				Lore = "Something is asleep in it. Its breathing fogs the glass.",
			});
			rows.Add(new GemDef
			{
				Id = "fimbulwinter", Name = "Fimbulwinter", Tier = 6, Element = E.Ice, Secondary = E.Water, Recipe = new[] { "whiteout", "winters_tear", "frostfire" },
				Shape = AttackShape.Nova, Power = 0.29, AttacksPerSecond = 0.7, Range = 3.2, OnHits = { Slow(0.25, 2), Freeze(0.9, 0.1) }, Special = "shatter", SpecialValue = 1.8,
				Blurb = "A winter with no summer after it: slows everything close by, sometimes freezes it, and hits hard on whatever is held.",
				Lore = "Bring a coat. Bring everyone's coat.",
			});
			rows.Add(new GemDef
			{
				Id = "black_lotus", Name = "Black Lotus", Tier = 6, Element = E.Dark, Secondary = E.Poison, Recipe = new[] { "nightbloom", "venomheart", "briar_beryl" },
				Shape = AttackShape.Nova, Power = 0.25, AttacksPerSecond = 0.5, Range = 3.3, OnHits = { Poison(0.2, 6), Curse(0.15, 4) }, Special = "patience", SpecialValue = 0.4, SpecialCount = 7,
				Blurb = "Opens rarely, then poisons and curses everything close by. The longer it goes without attacking, the harder it hits.",
				Lore = "Adds three. Nobody will say three what.",
			});
			rows.Add(new GemDef
			{
				Id = "chimera_stone", Name = "Chimera Stone", Tier = 6, Element = E.Nature, Secondary = E.Electric, Recipe = new[] { "chameleon_stone", "prism" },
				Shape = AttackShape.Bolt, Power = 0.51, AttacksPerSecond = 1.4, Range = 3.9, OnHits = { Poison(0.16, 4) }, Special = "mosaic", SpecialValue = 0.28, SpecialCount = 8,
				Blurb = "Poisons, and hits harder for every different element among the gems beside it.",
				Lore = "Part lion, part goat, part paperwork.",
			});
			rows.Add(new GemDef
			{
				Id = "lantern_king", Name = "Lantern King", Tier = 6, Element = E.Poison, Secondary = E.Light, Recipe = new[] { "will_o_wisp", "eclipse_pearl" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.47, AttacksPerSecond = 1, Range = 3.9, Count = 5, OnHits = { Poison(0.14, 4), Blind(0.5, 3) },
				Blurb = "Five lights that each poison and blind an enemy it hasn't touched yet.",
				Lore = "The marsh has a king. The marsh has regrets.",
			});
			rows.Add(new GemDef
			{
				Id = "final_hour", Name = "Final Hour", Tier = 6, Element = E.Light, Secondary = E.Earth, Recipe = new[] { "hourglass_diamond", "desert_rose" },
				Shape = AttackShape.Beam, Power = 0.4, AttacksPerSecond = 0.7, Range = 4.1, OnHits = { Break(0.35, 3), Slow(0.3, 2) }, Special = "duel", SpecialValue = 1.2,
				Blurb = "Slows a line and breaks its armour. Hits more than twice as hard with only one enemy in range.",
				Lore = "It's later than you think. It's always later than you think.",
			});
			rows.Add(new GemDef
			{
				Id = "wishing_star", Name = "Wishing Star", Tier = 6, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "wishing_glass", "lightning_quartz" },
				Shape = AttackShape.Support, Range = 2.5, Auras = { Aura(StatType.AttackSpeed, 0.35, 2.5), Aura(StatType.CritChance, 0.28, 2.5) },
				Blurb = "Doesn't attack. Nearby gems attack faster and land critical hits more often.",
				Lore = "It heard you. It's thinking about it.",
			});
			rows.Add(new GemDef
			{
				Id = "tarpit_opal", Name = "Tarpit Opal", Tier = 6, Element = E.Metal, Secondary = E.Dark, Recipe = new[] { "oilslick_opal", "abyssal_onyx" },
				Shape = AttackShape.Splash, Power = 0.42, AttacksPerSecond = 0.8, Range = 3.8, Radius = 1.6, OnHits = { Slow(0.3, 3), Break(0.3, 3) }, Special = "gather", SpecialValue = 1.8,
				Blurb = "Slows a group, breaks its armour, and drags the ones in front back to the rest.",
				Lore = "There's a mammoth in there. It's fine. It says it's fine.",
			});
			rows.Add(new GemDef
			{
				Id = "extinction_stone", Name = "Extinction Stone", Tier = 6, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "comet_heart", "magma_core" },
				Shape = AttackShape.Splash, Power = 0.57, AttacksPerSecond = 0.8, Range = 3.9, Radius = 1.6, OnHits = { Burn(0.35, 3), Stun(0.6, 0.08) }, Special = "meteor", SpecialValue = 3, SpecialCount = 4,
				Blurb = "Leaves groups burning and sometimes stuns them. Every fourth attack also drops a rock on its target.",
				Lore = "It was nothing personal. It was just very large.",
			});
			rows.Add(new GemDef
			{
				Id = "mantle_diamond", Name = "Mantle Diamond", Tier = 6, Element = E.Earth, Secondary = E.Metal, Recipe = new[] { "deep_kimberlite", "star_garnet" },
				Shape = AttackShape.Bolt, Power = 2.22, AttacksPerSecond = 0.6, Range = 4, OnHits = { Break(0.45, 5) }, Special = "overkill", SpecialValue = 2.2,
				Blurb = "Breaks nearly half of an enemy's armour. When a blow kills with strength to spare, twice what's left over jumps to the next enemy.",
				Lore = "A diamond that never came up for air.",
			});
			rows.Add(new GemDef
			{
				Id = "henge_heart", Name = "Henge Heart", Tier = 6, Element = E.Earth, Secondary = E.Nature, Recipe = new[] { "standing_stones", "grovestone" },
				Shape = AttackShape.Volley, Power = 0.63, AttacksPerSecond = 0.8, Range = 3.7, Count = 4, OnHits = { Break(0.25, 3) }, Auras = { Aura(StatType.Attack, 0.12, 2.4) }, Special = "kin", SpecialValue = 0.25, SpecialCount = 8,
				Blurb = "Four blows that break armour, harder for each touching gem that shares an element. Nearby gems hit harder too.",
				Lore = "On midsummer morning the sun comes straight through. It has an appointment.",
			});
			rows.Add(new GemDef
			{
				Id = "tectonite", Name = "Tectonite", Tier = 6, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "faultline", "stormglass" },
				Shape = AttackShape.Beam, Power = 0.81, AttacksPerSecond = 0.7, Range = 4.1, OnHits = { Stun(0.8, 0.15), Break(0.3, 3) }, Special = "storm", SpecialValue = 1.8, SpecialCount = 6,
				Blurb = "Breaks the armour of everyone in line and often stuns them. Every sixth attack also strikes everything in range.",
				Lore = "Moves two centimetres a year. Look out.",
			});
			rows.Add(new GemDef
			{
				Id = "grave_morion", Name = "Grave Morion", Tier = 6, Element = E.Dark, Secondary = E.Metal, Recipe = new[] { "midnight_morion", "northern_larvikite" },
				Shape = AttackShape.Bolt, Power = 0.65, AttacksPerSecond = 0.5, Range = 4.6, OnHits = { Curse(0.25, 5), Break(0.35, 4) }, Special = "giant", SpecialValue = 1,
				Blurb = "Curses its target and breaks its armour. Hits elites and bosses twice as hard.",
				Lore = "It knows where you'll be. It's saving you a spot.",
			});
			rows.Add(new GemDef
			{
				Id = "kraken_pearl", Name = "Kraken Pearl", Tier = 6, Element = E.Water, Secondary = E.Dark, Recipe = new[] { "trench_pearl", "riptide_stone" },
				Shape = AttackShape.Volley, Power = 0.52, AttacksPerSecond = 0.9, Range = 4, Count = 5, OnHits = { Curse(0.18, 3) }, Special = "tidal", SpecialValue = 0.7, SpecialCount = 7,
				Blurb = "Five arms that curse. Every seventh attack pushes back everything in range.",
				Lore = "Eight arms. Three are reading.",
			});
			rows.Add(new GemDef
			{
				Id = "sunken_crown", Name = "Sunken Crown", Tier = 6, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "siren_conch", "lagoon_opal", "coral_crown" },
				Shape = AttackShape.Nova, Power = 0.25, AttacksPerSecond = 0.9, Range = 3.2, OnHits = { Poison(0.14, 5), Slow(0.15, 2) }, Auras = { Aura(StatType.Attack, 0.12, 2.4) },
				Blurb = "Poisons and slows everything close by. Nearby gems hit harder.",
				Lore = "The king went down with it. He's doing well.",
			});
			rows.Add(new GemDef
			{
				Id = "saints_halo", Name = "Saint's Halo", Tier = 6, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "halo_quartz", "blushing_star" },
				Shape = AttackShape.Volley, Power = 0.64, AttacksPerSecond = 1.1, Range = 3.9, Count = 5, OnHits = { Burn(0.3, 3) }, Auras = { Aura(StatType.CritDamage, 0.4, 2.4) },
				Blurb = "Five lights that leave enemies burning. Nearby gems land heavier critical hits.",
				Lore = "Slightly tilted. It's had a day.",
			});
			rows.Add(new GemDef
			{
				Id = "infinity_prism", Name = "Infinity Prism", Tier = 6, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "kaleidoscope", "ghost_lattice", "prism" },
				Shape = AttackShape.Beam, Power = 0.6, AttacksPerSecond = 1, Range = 4, OnHits = { Curse(0.18, 3), Blind(0.5, 3) }, Special = "pierce",
				Blurb = "A beam that curses and blinds everyone in line, straight through armour and magic resistance.",
				Lore = "Two mirrors, facing. Something waved from the ninth one in.",
			});
		}

		static void AddLateTier7(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "fortunium", Name = "Fortunium", Tier = 7, Element = E.Gold, Secondary = E.Electric, Recipe = new[] { "midas_garnet", "wishing_star" },
				Shape = AttackShape.Volley, Power = 0.31, AttacksPerSecond = 1.3, Range = 4, Count = 6, Special = "gamble", SpecialValue = 4,
				Blurb = "Six golden shots. Every volley rolls the dice, from feeble to four times as hard.",
				Lore = "Fortune favours the bold. It has a list of the bold. It's short.",
			});
			rows.Add(new GemDef
			{
				Id = "ragnarite", Name = "Ragnarite", Tier = 7, Element = E.Ice, Secondary = E.Fire, Recipe = new[] { "fimbulwinter", "extinction_stone" },
				Shape = AttackShape.Nova, Power = 0.28, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Burn(0.35, 3), Slow(0.2, 2) }, Special = "meteor", SpecialValue = 3.5, SpecialCount = 4,
				Blurb = "Fire and ice at once: leaves everything close by burning, and slows it. Every fourth attack also drops a rock on its target.",
				Lore = "The end of the world, in a convenient size.",
			});
			rows.Add(new GemDef
			{
				Id = "wyrmheart", Name = "Wyrmheart", Tier = 7, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "wyrm_emerald", "black_lotus", "gaia_emerald" },
				Shape = AttackShape.Splash, Power = 0.3, AttacksPerSecond = 0.9, Range = 4, Radius = 1.7, OnHits = { Burn(0.35, 3), Poison(0.16, 5) }, Special = "pool", SpecialValue = 0.9, SpecialCount = 5,
				Blurb = "Leaves wide groups burning and poisoned, and the ground it hits keeps hurting whoever stands there.",
				Lore = "It's awake now.",
			});
			rows.Add(new GemDef
			{
				Id = "perpetuum", Name = "Perpetuum", Tier = 7, Element = E.Metal, Secondary = E.Light, Recipe = new[] { "perpetual_engine", "chronolite" },
				Shape = AttackShape.Bolt, Power = 0.38, AttacksPerSecond = 1.7, Range = 4, OnHits = { Break(0.45, 4) }, Special = "windup", SpecialValue = 0.18, SpecialCount = 15,
				Blurb = "Breaks armour. Each shot in a row comes faster than the last, until there's nothing left to shoot.",
				Lore = "It has always been running. It's in the name. It checked.",
			});
			rows.Add(new GemDef
			{
				Id = "nevermore", Name = "Nevermore", Tier = 7, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "widows_crown", "grave_morion" },
				Shape = AttackShape.Bolt, Power = 0.65, AttacksPerSecond = 0.6, Range = 4.6, OnHits = { Curse(0.25, 5), Burn(0.45, 4) }, Special = "execute", SpecialValue = 3.2,
				Blurb = "Curses its target and leaves it burning. Over three times as hard on an enemy that's badly hurt.",
				Lore = "Quoth the gem.",
			});
			rows.Add(new GemDef
			{
				Id = "menagerite", Name = "Menagerite", Tier = 7, Element = E.Nature, Secondary = E.Light, Recipe = new[] { "chimera_stone", "lantern_king", "aurora_opal" },
				Shape = AttackShape.Chain, Power = 0.26, AttacksPerSecond = 1.4, Range = 4, Radius = 2, Count = 7, OnHits = { Poison(0.16, 4) }, Special = "mosaic", SpecialValue = 0.3, SpecialCount = 9,
				Blurb = "Jumps to seven more enemies and poisons them. Hits harder for every different element among the gems beside it.",
				Lore = "It's all in there. Feeding time is at six.",
			});
			rows.Add(new GemDef
			{
				Id = "worldspine", Name = "Worldspine", Tier = 7, Element = E.Earth, Secondary = E.Metal, Recipe = new[] { "mantle_diamond", "henge_heart", "tectonite" },
				Shape = AttackShape.Beam, Power = 1.14, AttacksPerSecond = 0.7, Range = 4.3, OnHits = { Break(0.45, 4), Stun(0.8, 0.12) }, Special = "overkill", SpecialValue = 2.5,
				Blurb = "Breaks the armour of everyone in line and sometimes stuns them. What's left over from a kill jumps on, more than twice as hard.",
				Lore = "The mountains are what it leans on.",
			});
			rows.Add(new GemDef
			{
				Id = "thalassium", Name = "Thalassium", Tier = 7, Element = E.Water, Secondary = E.Dark, Recipe = new[] { "kraken_pearl", "sunken_crown", "leviathan_sapphire" },
				Shape = AttackShape.Splash, Power = 0.32, AttacksPerSecond = 1, Range = 4, Radius = 1.8, OnHits = { Slow(0.2, 2), Curse(0.1, 3) }, Special = "tidal", SpecialValue = 0.6, SpecialCount = 6,
				Blurb = "Slows and curses wide groups. Every sixth attack, the sea itself pushes back everything in range.",
				Lore = "All of it. The whole sea. Mind the lid.",
			});
			rows.Add(new GemDef
			{
				Id = "empyreum", Name = "Empyreum", Tier = 7, Element = E.Light, Secondary = E.Earth, Recipe = new[] { "saints_halo", "final_hour", "electrum" },
				Shape = AttackShape.Support, Range = 2.6, Auras = { Aura(StatType.Attack, 0.28, 2.6), Aura(StatType.AttackSpeed, 0.2, 2.6), Aura(StatType.CritDamage, 0.5, 2.6) },
				Blurb = "Doesn't attack. Nearby gems hit harder and land heavier critical hits, and nearby gems attack faster.",
				Lore = "The highest heaven. Lovely view. Very strict about shoes.",
			});
			rows.Add(new GemDef
			{
				Id = "omegite", Name = "Omegite", Tier = 7, Element = E.Dark, Secondary = E.Light, Recipe = new[] { "infinity_prism", "singularity", "tarpit_opal" },
				Shape = AttackShape.Beam, Power = 0.43, AttacksPerSecond = 0.8, Range = 4.2, OnHits = { Curse(0.25, 4) }, Special = "devour", SpecialValue = 0.025, SpecialCount = 1,
				Blurb = "The last letter. Curses everyone in line, and eats part of the health each enemy has left.",
				Lore = "After this, nothing. It has checked. It was nothing.",
			});
			rows.Add(new GemDef
			{
				Id = "first_light", Name = "First Light", Tier = 7, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "saints_halo", "infinity_prism", "phoenix_ruby" },
				Shape = AttackShape.Nova, Power = 0.39, AttacksPerSecond = 0.8, Range = 3.5, OnHits = { Burn(0.35, 3), Blind(0.5, 3) }, Special = "judgement", SpecialValue = 9, SpecialCount = 5,
				Blurb = "Leaves everything close by burning and blind. Every five seconds a pillar comes down on the toughest.",
				Lore = "Before it, nobody could see what they were doing. It explains a lot.",
			});
		}
	}
}
