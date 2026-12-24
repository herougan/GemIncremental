using System.Collections.Generic;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	public static partial class GemLibrary
	{
		static void AddTier5(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "frostfire", Name = "Frostfire", Tier = 5, Element = E.Fire, Secondary = E.Ice, Recipe = new[] { "red_beryl", "jeremejevite" },
				Shape = AttackShape.Splash, Power = 0.41, AttacksPerSecond = 0.9, Range = 3.3, Radius = 1.2, OnHits = { Burn(0.25, 2.5), Slow(0.2, 2) }, Special = "shatter", SpecialValue = 1.5,
				Blurb = "Burns and slows a group. Hits much harder on anything slowed, frozen or stunned.",
				Lore = "The flame doesn't know it's frozen. Don't tell it.",
			});
			rows.Add(new GemDef
			{
				Id = "stormglass", Name = "Stormglass", Tier = 5, Element = E.Electric, Secondary = E.Water, Recipe = new[] { "paraiba", "glass" },
				Shape = AttackShape.Nova, Power = 0.68, AttacksPerSecond = 1.2, Range = 2.7, OnHits = { Push(0.25, 0.2) }, Special = "charged", SpecialValue = 3, SpecialCount = 4,
				Blurb = "Strikes everything close by and sometimes pushes it back. Every fourth strike is three times as strong.",
				Lore = "Shake gently. Then run.",
			});
			rows.Add(new GemDef
			{
				Id = "tempest_agate", Name = "Tempest Agate", Tier = 5, Element = E.Electric, Secondary = E.Earth, Recipe = new[] { "ammolite", "benitoite" },
				Shape = AttackShape.Chain, Power = 0.66, AttacksPerSecond = 1.2, Range = 3.4, Radius = 1.8, Count = 5, OnHits = { Stun(0.5, 0.12) },
				Blurb = "Thunder that jumps to five more enemies, and every jump may stun.",
				Lore = "Weather, by the slice.",
			});
			rows.Add(new GemDef
			{
				Id = "venomheart", Name = "Venomheart", Tier = 5, Element = E.Poison, Secondary = E.Dark, Recipe = new[] { "urite", "black_opal" }, AltRecipe = new[] { "reactor_crystal", "black_opal" },
				Shape = AttackShape.Nova, Power = 0.46, AttacksPerSecond = 1, Range = 2.6, OnHits = { Poison(0.12, 5), Curse(0.1, 3) }, Special = "burst", SpecialValue = 0.6,
				Blurb = "Poisons and curses everything close by. What it kills bursts and spreads the poison.",
				Lore = "Still beating. Nobody knows whose it was.",
			});
			rows.Add(new GemDef
			{
				Id = "eclipse_pearl", Name = "Eclipse Pearl", Tier = 5, Element = E.Dark, Secondary = E.Light, Recipe = new[] { "taaffeite", "mozanite" },
				Shape = AttackShape.Beam, Power = 0.62, AttacksPerSecond = 0.7, Range = 3.8, OnHits = { Curse(0.2, 3) }, Auras = { Aura(StatType.Attack, 0.1, 2.2) },
				Blurb = "Curses a whole line, and nearby gems hit harder.",
				Lore = "Don't look straight at it. It minds.",
			});
			rows.Add(new GemDef
			{
				Id = "moldavite", Name = "Moldavite", Tier = 5, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "tsavorite", "glass" },
				Shape = AttackShape.Bolt, Power = 0.44, AttacksPerSecond = 0.9, Range = 3.6, OnHits = { Poison(0.12, 4), Stun(0.7, 0.15) }, Special = "meteor", SpecialValue = 2.5, SpecialCount = 4,
				Blurb = "Poisons and sometimes stuns. Every fourth shot brings a meteor down on the whole group.",
				Lore = "Came a long way to be a paperweight. Refused.",
			});
			rows.Add(new GemDef
			{
				Id = "sunforged_amber", Name = "Sunforged Amber", Tier = 5, Element = E.Fire, Secondary = E.Gold, Recipe = new[] { "amberina", "imperial_topaz" }, AltRecipe = new[] { "royal_honeycomb", "amberina" },
				Shape = AttackShape.Splash, Power = 0.95, AttacksPerSecond = 0.9, Range = 3.4, Radius = 1.2, OnHits = { Burn(0.25, 3) }, Special = "bounty", SpecialValue = 0.3,
				Blurb = "Molten gold that leaves a group burning. Everything it hits is worth nearly a third more gold.",
				Lore = "Worth its weight. Twice, if it's still dripping.",
			});
			rows.Add(new GemDef
			{
				Id = "permafrost_diamond", Name = "Permafrost Diamond", Tier = 5, Element = E.Ice, Secondary = E.Light, Recipe = new[] { "diamond", "star_sapphire" }, AltRecipe = new[] { "everfrost", "diamond" },
				Shape = AttackShape.Beam, Power = 0.58, AttacksPerSecond = 0.8, Range = 3.8, OnHits = { Slow(0.3, 2), Freeze(0.9, 0.12) },
				Blurb = "A beam of deep cold that slows a whole line and sometimes freezes it.",
				Lore = "No two are alike. There is only one.",
			});
			rows.Add(new GemDef
			{
				Id = "thundereye", Name = "Thundereye", Tier = 5, Element = E.Electric, Secondary = E.Dark, Recipe = new[] { "imperial_topaz", "siberian_amethyst" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 0.52, AttacksPerSecond = 2, Range = 5, CritChance = 0.15, Special = "giant", SpecialValue = 0.8,
				Blurb = "Long range, always on the toughest enemy. Elites and bosses take far more damage.",
				Lore = "It saw you first.",
			});
			rows.Add(new GemDef
			{
				Id = "worldroot_jade", Name = "Worldroot Jade", Tier = 5, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "jade", "demantoid", "tsavorite" }, AltRecipe = new[] { "acorn_amber", "jade" },
				Shape = AttackShape.Nova, Power = 0.54, AttacksPerSecond = 0.8, Range = 2.7, OnHits = { Poison(0.1, 4), Stun(0.8, 0.1) },
				Blurb = "Roots poison everything close by, and sometimes stun it where it stands.",
				Lore = "Pull it up and see what comes with it.",
			});
			rows.Add(new GemDef
			{
				Id = "abyssal_onyx", Name = "Abyssal Onyx", Tier = 5, Element = E.Dark, Secondary = E.Water, Recipe = new[] { "onyx", "sea_glass", "black_opal" },
				Shape = AttackShape.Splash, Power = 1.21, AttacksPerSecond = 0.7, Range = 3.5, Radius = 1.3, OnHits = { Curse(0.15, 3) }, Special = "gather", SpecialValue = 1.2,
				Blurb = "An undertow that curses a group and drags the ones in front back to the rest.",
				Lore = "Those little lights are looking for you.",
			});
			rows.Add(new GemDef
			{
				Id = "prism", Name = "Prism", Tier = 5, Element = E.Light, Secondary = E.Electric, Recipe = new[] { "mozanite", "benitoite" },
				Shape = AttackShape.Beam, Power = 0.98, AttacksPerSecond = 1, Range = 3.4, Count = 3, Auras = { Aura(StatType.CritChance, 0.08, 2.2) },
				Blurb = "Splits into three beams, each through a whole line. Nearby gems land critical hits more often.",
				Lore = "White goes in. Arguments come out.",
			});
			rows.Add(new GemDef
			{
				Id = "magma_core", Name = "Magma Core", Tier = 5, Element = E.Fire, Secondary = E.Earth, Recipe = new[] { "painite", "pigeon_ruby" }, AltRecipe = new[] { "brimstone", "painite" },
				Shape = AttackShape.Splash, Power = 0.92, AttacksPerSecond = 0.5, Range = 3.6, Radius = 1.5, OnHits = { Burn(0.25, 3) }, Special = "pool", SpecialValue = 0.4, SpecialCount = 4,
				Blurb = "Leaves a wide area burning, and lava behind that hurts whatever walks through it.",
				Lore = "The middle of the world is missing a bit.",
			});
			rows.Add(new GemDef
			{
				Id = "glacier_heart", Name = "Glacier Heart", Tier = 5, Element = E.Ice, Secondary = E.Water, Recipe = new[] { "jeremejevite", "sea_glass" },
				Shape = AttackShape.Nova, Power = 0.25, AttacksPerSecond = 0.9, Range = 2.8, OnHits = { Slow(0.3, 2), Push(0.3, 0.1) },
				Blurb = "Slows everything close by, and sometimes pushes it back.",
				Lore = "Nine tenths of its feelings are under the surface.",
			});
			rows.Add(new GemDef
			{
				Id = "lightning_quartz", Name = "Lightning Quartz", Tier = 5, Element = E.Electric, Secondary = E.Light, Recipe = new[] { "glass", "imperial_topaz" },
				Shape = AttackShape.Chain, Power = 0.53, AttacksPerSecond = 1.5, Range = 3.4, Radius = 1.8, Count = 4, Auras = { Aura(StatType.AttackSpeed, 0.15, 2.2) },
				Blurb = "Jumps to four more enemies, and nearby gems attack faster.",
				Lore = "What's left when lightning signs its name in sand.",
			});
			rows.Add(new GemDef
			{
				Id = "nightshade_opal", Name = "Nightshade Opal", Tier = 5, Element = E.Poison, Secondary = E.Fire, Recipe = new[] { "urite", "padparadscha" }, AltRecipe = new[] { "candied_quartz", "urite" },
				Shape = AttackShape.Splash, Power = 0.64, AttacksPerSecond = 0.8, Range = 3.4, Radius = 1.3, OnHits = { Poison(0.12, 5), Burn(0.25, 3) }, Special = "afflicted", SpecialValue = 1.3,
				Blurb = "Poisons and burns a whole group, and hits harder on anything already suffering.",
				Lore = "Pretty flower. Put it down.",
			});
			rows.Add(new GemDef
			{
				Id = "coral_crown", Name = "Coral Crown", Tier = 5, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "grandidierite", "chrysocolla" }, AltRecipe = new[] { "atlantis_pearl", "grandidierite" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.61, AttacksPerSecond = 0.8, Range = 3.4, Count = 5, OnHits = { Poison(0.1, 4), Push(0.4, 0.35) },
				Blurb = "Five spines at five enemies. Each one poisons, and may push its target back.",
				Lore = "Heavy is the head. Also damp.",
			});
			rows.Add(new GemDef
			{
				Id = "desert_rose", Name = "Desert Rose", Tier = 5, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "painite", "ammolite" }, AltRecipe = new[] { "mirage_topaz", "painite" },
				Shape = AttackShape.Splash, Power = 0.99, AttacksPerSecond = 0.6, Range = 3.6, Radius = 1.8, OnHits = { Blind(0.6, 4), Burn(0.2, 3), Stun(0.5, 0.1) },
				Blurb = "A sandstorm that burns, blinds and sometimes stuns a very wide area. Blind enemies can't dodge, and hurt the Core less.",
				Lore = "Water it and it sulks.",
			});
			rows.Add(new GemDef
			{
				Id = "phantom_quartz", Name = "Phantom Quartz", Tier = 5, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "taaffeite", "diamond" }, AltRecipe = new[] { "haunted_jet", "taaffeite" },
				Shape = AttackShape.Beam, Power = 0.91, AttacksPerSecond = 0.8, Range = 4, CritChance = 0.3, CritDamage = 2.2, Special = "pierce",
				Blurb = "Passes through armour, magic resistance and everyone in line, with frequent critical hits.",
				Lore = "There's a smaller one inside. It's waving.",
			});
			rows.Add(new GemDef
			{
				Id = "star_garnet", Name = "Star Garnet", Tier = 5, Element = E.Fire, Secondary = E.Metal, Recipe = new[] { "garnet", "musgravite", "red_beryl" }, AltRecipe = new[] { "ballistic_glass", "red_beryl" },
				Shape = AttackShape.Splash, Power = 0.81, AttacksPerSecond = 0.8, Range = 3.4, Radius = 1.2, OnHits = { Break(0.5, 4), Burn(0.3, 3) },
				Blurb = "Breaks a whole group's armour and magic resistance, and leaves it burning.",
				Lore = "Four points, all of them made.",
			});
		}

		static void AddTier6(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "electrum", Name = "Electrum", Tier = 6, Element = E.Gold, Secondary = E.Electric, Recipe = new[] { "sunforged_amber", "lightning_quartz" }, AltRecipe = new[] { "gilded_marble", "lightning_quartz" },
				Shape = AttackShape.Chain, Power = 0.48, AttacksPerSecond = 1.6, Range = 3.6, Radius = 1.9, Count = 6, Special = "bounty", SpecialValue = 0.4,
				Blurb = "Jumps to six more enemies, and everything it touches is worth far more gold.",
				Lore = "The first coins were made of this. The first robberies followed.",
			});
			rows.Add(new GemDef
			{
				Id = "void_diamond", Name = "Void Diamond", Tier = 6, Element = E.Dark, Secondary = E.Light, Recipe = new[] { "diamond", "eclipse_pearl", "phantom_quartz" },
				Shape = AttackShape.Beam, Power = 0.54, AttacksPerSecond = 0.7, Range = 4, OnHits = { Curse(0.2, 3) }, Special = "devour", SpecialValue = 0.02, SpecialCount = 1,
				Blurb = "A beam of nothing that curses a whole line, and eats part of the health each enemy has left.",
				Lore = "You can see the back of the room through it. Not this room.",
			});
			rows.Add(new GemDef
			{
				Id = "phoenix_ruby", Name = "Phoenix Ruby", Tier = 6, Element = E.Fire, Secondary = E.Light, Recipe = new[] { "pigeon_ruby", "magma_core", "prism" },
				Shape = AttackShape.Splash, Power = 0.78, AttacksPerSecond = 1, Range = 3.6, Radius = 1.4, OnHits = { Burn(0.3, 3) }, Special = "frenzy", SpecialValue = 0.12, SpecialCount = 5,
				Blurb = "Splashes fire that leaves enemies burning. Every kill makes it attack faster for a while.",
				Lore = "It has died eleven times. It's getting better at it.",
			});
			rows.Add(new GemDef
			{
				Id = "leviathan_sapphire", Name = "Leviathan Sapphire", Tier = 6, Element = E.Water, Secondary = E.Ice, Recipe = new[] { "star_sapphire", "glacier_heart", "coral_crown" },
				Shape = AttackShape.Splash, Power = 0.38, AttacksPerSecond = 1, Range = 3.6, Radius = 1.4, OnHits = { Slow(0.25, 2) }, Special = "tidal", SpecialValue = 0.8, SpecialCount = 6,
				Blurb = "Slows groups. Every sixth attack, a great wave pushes back everything in range.",
				Lore = "The coil is asleep. The tide is it breathing.",
			});
			rows.Add(new GemDef
			{
				Id = "gaia_emerald", Name = "Gaia Emerald", Tier = 6, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "muzo_emerald", "worldroot_jade", "moldavite" },
				Shape = AttackShape.Nova, Power = 0.43, AttacksPerSecond = 0.9, Range = 3, OnHits = { Poison(0.12, 5), Stun(0.8, 0.08) }, Auras = { Aura(StatType.Attack, 0.12, 2.4) },
				Blurb = "Poisons everything close by and sometimes stuns it. Nearby gems hit harder.",
				Lore = "Something tiny lives there. It has a tiny flag.",
			});
			rows.Add(new GemDef
			{
				Id = "stormlord_topaz", Name = "Stormlord Topaz", Tier = 6, Element = E.Electric, Secondary = E.Water, Recipe = new[] { "imperial_topaz", "stormglass", "tempest_agate" },
				Shape = AttackShape.Chain, Power = 0.47, AttacksPerSecond = 1.8, Range = 3.7, Radius = 1.8, Count = 4, Special = "storm", SpecialValue = 1.5, SpecialCount = 6,
				Blurb = "Fast lightning that jumps to four more enemies. Every sixth attack also strikes everything in range.",
				Lore = "The crown was not given. It was conducted.",
			});
			rows.Add(new GemDef
			{
				Id = "reaper_amethyst", Name = "Reaper Amethyst", Tier = 6, Element = E.Dark, Secondary = E.Poison, Recipe = new[] { "siberian_amethyst", "venomheart", "nightshade_opal" }, AltRecipe = new[] { "homunculus_stone", "venomheart" },
				Shape = AttackShape.Volley, Power = 0.57, AttacksPerSecond = 0.9, Range = 4, Count = 3, OnHits = { Poison(0.15, 5) }, Special = "reap", SpecialValue = 0.15,
				Blurb = "Three scythes that poison, and finish off any enemy left nearly dead. Elites and bosses take double damage there instead.",
				Lore = "Nothing personal. It's a whole schedule.",
			});
			rows.Add(new GemDef
			{
				Id = "aurora_opal", Name = "Aurora Opal", Tier = 6, Element = E.Ice, Secondary = E.Light, Recipe = new[] { "opal", "permafrost_diamond", "frostfire" },
				Shape = AttackShape.Nova, Power = 0.25, AttacksPerSecond = 0.8, Range = 3, OnHits = { Slow(0.25, 2) }, Auras = { Aura(StatType.AttackSpeed, 0.12, 2.4), Aura(StatType.CritChance, 0.05, 2.4) },
				Blurb = "Slows everything close by. Nearby gems attack faster and land critical hits more often.",
				Lore = "The sky left it here for safekeeping.",
			});
			rows.Add(new GemDef
			{
				Id = "chronolite", Name = "Chronolite", Tier = 6, Element = E.Metal, Secondary = E.Light, Recipe = new[] { "star_garnet", "phantom_quartz", "desert_rose" },
				Shape = AttackShape.Nova, Power = 0.45, AttacksPerSecond = 0.7, Range = 3, OnHits = { Break(0.2, 3) }, Auras = { Aura(StatType.AttackSpeed, 0.2, 2.4) }, Special = "timestop", SpecialValue = 1, SpecialCount = 10,
				Blurb = "Breaks armour and magic resistance close by, and nearby gems attack faster. Every ten seconds time stops, and everything in range is stunned.",
				Lore = "It was right twice yesterday. It was right twice tomorrow.",
			});
			rows.Add(new GemDef
			{
				Id = "singularity", Name = "Singularity", Tier = 6, Element = E.Dark, Secondary = E.Electric, Recipe = new[] { "abyssal_onyx", "thundereye", "eclipse_pearl" },
				Shape = AttackShape.Splash, Power = 0.8, AttacksPerSecond = 0.8, Range = 3.8, Radius = 1.6, OnHits = { Curse(0.15, 3) }, Special = "gather", SpecialValue = 1.6,
				Blurb = "A black hole that curses and crushes a group, and drags the ones in front back to the rest.",
				Lore = "Your keys are in there somewhere.",
			});
		}

		static void AddTier7(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "oricahclum", Name = "Oricahclum", Tier = 7, Element = E.Gold, Secondary = E.Fire, Recipe = new[] { "electrum", "phoenix_ruby" },
				Shape = AttackShape.Nova, Power = 0.51, AttacksPerSecond = 1.1, Range = 3.2, OnHits = { Burn(0.35, 3) }, Special = "bounty", SpecialValue = 0.6,
				Blurb = "A small sun. Leaves everything close by burning, and worth far more gold.",
				Lore = "Nobody agrees how it's spelled. It answers to all of them.",
			});
			rows.Add(new GemDef
			{
				Id = "socerorium", Name = "Socerorium", Tier = 7, Element = E.Dark, Secondary = E.Electric, Recipe = new[] { "singularity", "stormlord_topaz" },
				Shape = AttackShape.Chain, Power = 0.29, AttacksPerSecond = 1.5, Range = 4, Radius = 2, Count = 8, OnHits = { Curse(0.15, 3) }, Special = "twin", SpecialValue = 0.4,
				Blurb = "Magic that jumps to eight more enemies and curses them all. Often it strikes twice at once.",
				Lore = "It has a corner you can't see. It can see you from it.",
			});
			rows.Add(new GemDef
			{
				Id = "philosophine", Name = "Philosophine", Tier = 7, Element = E.Nature, Secondary = E.Gold, Recipe = new[] { "gaia_emerald", "chronolite", "sunforged_amber" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.28, AttacksPerSecond = 0.9, Range = 3.8, Count = 5, OnHits = { Poison(0.15, 5) }, Auras = { Aura(StatType.Attack, 0.15, 2.5) }, Special = "bounty", SpecialValue = 0.5,
				Blurb = "Poisons five enemies at once and makes them worth far more gold. Nearby gems hit harder.",
				Lore = "Turns lead into gold, and gold into a headache.",
			});
			rows.Add(new GemDef
			{
				Id = "seraphium", Name = "Seraphium", Tier = 7, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "phoenix_ruby", "aurora_opal" },
				Shape = AttackShape.Volley, Power = 0.42, AttacksPerSecond = 1, Range = 4, Count = 6, OnHits = { Burn(0.25, 3) }, Auras = { Aura(StatType.CritDamage, 0.4, 2.5) }, Special = "judgement", SpecialValue = 8, SpecialCount = 5,
				Blurb = "Six wings of light leave six enemies burning. Every five seconds a pillar comes down on the toughest. Nearby gems land heavier critical hits.",
				Lore = "Be not afraid. A little, maybe.",
			});
			rows.Add(new GemDef
			{
				Id = "dark_crystallum", Name = "Dark Crystallum", Tier = 7, Element = E.Dark, Secondary = E.Ice, Recipe = new[] { "void_diamond", "reaper_amethyst", "leviathan_sapphire" },
				Shape = AttackShape.Beam, Power = 0.25, AttacksPerSecond = 0.8, Range = 4.2, Count = 2, OnHits = { Curse(0.2, 3), Slow(0.2, 2), Freeze(0.8, 0.05) }, Special = "execute", SpecialValue = 2,
				Blurb = "Two black beams that curse and slow everything in line and sometimes freeze it. Hits twice as hard once an enemy is badly hurt.",
				Lore = "The throne is empty. The throne is the point.",
			});
		}
	}
}
