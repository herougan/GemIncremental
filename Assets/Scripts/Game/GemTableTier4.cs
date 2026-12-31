using System.Collections.Generic;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	public static partial class GemLibrary
	{
		static void AddTier4(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "diamond", Name = "Diamond", Tier = 4, Element = E.Light, Secondary = E.Ice, Recipe = new[] { "moonstone", "howlite" },
				Shape = AttackShape.Beam, Power = 1.23, AttacksPerSecond = 0.8, Range = 3.8, CritChance = 0.2, Special = "pierce",
				Blurb = "A beam through a whole line. Armour and magic resistance do nothing against it.",
				Lore = "Coal, after a very long week.",
			});
			rows.Add(new GemDef
			{
				Id = "mozanite", Name = "Mozanite", Tier = 4, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "morganite", "heliodor" },
				Shape = AttackShape.Volley, Power = 0.91, AttacksPerSecond = 0.9, Range = 3.3, Count = 4, OnHits = { Burn(0.2, 2.5) },
				Blurb = "Four rainbow sparks at once, each leaving its target burning.",
				Lore = "Fell out of the sky and has been showing off ever since.",
			});
			rows.Add(new GemDef
			{
				Id = "sea_glass", Name = "Sea Glass", Tier = 4, Element = E.Water, Secondary = E.Ice, Recipe = new[] { "sodalite", "labradorite" },
				Shape = AttackShape.Splash, Power = 0.48, AttacksPerSecond = 0.8, Range = 3.3, Radius = 1.2, OnHits = { Slow(0.28, 2), Push(0.4, 0.35) },
				Blurb = "Cold waves that slow a group and sometimes push it back.",
				Lore = "Used to be a bottle. Used to hold a message.",
			});
			rows.Add(new GemDef
			{
				Id = "amberina", Name = "Amberina", Tier = 4, Element = E.Fire, Secondary = E.Electric, Recipe = new[] { "sunstone", "garnet", "amber" },
				Shape = AttackShape.Chain, Power = 0.73, AttacksPerSecond = 1.2, Range = 3.2, Radius = 1.7, Count = 3, OnHits = { Burn(0.25, 2.5) },
				Blurb = "Fire that jumps to three more enemies and leaves each one burning.",
				Lore = "The nice vase. The one you weren't to touch.",
			});
			rows.Add(new GemDef
			{
				Id = "urite", Name = "Urite", Tier = 4, Element = E.Poison, Secondary = E.Electric, Recipe = new[] { "serpentine", "fluorite" },
				Shape = AttackShape.Nova, Power = 0.75, AttacksPerSecond = 1, Range = 2.4, OnHits = { Poison(0.1, 4) },
				Blurb = "Radiates, and poisons everything close by again and again.",
				Lore = "The glow is normal. The humming is not.",
			});
			rows.Add(new GemDef
			{
				Id = "glass", Name = "Glass", Tier = 4, Element = E.Light, Recipe = new[] { "howlite", "morganite" },
				Shape = AttackShape.Support, Range = 1.5, Auras = { Aura(StatType.Attack, 0.42, 1.5) },
				Blurb = "Doesn't attack. The gems touching it hit far harder.",
				Lore = "Sand with ambitions.",
			});
			rows.Add(new GemDef
			{
				Id = "star_sapphire", Name = "Star Sapphire", Tier = 4, Element = E.Ice, Secondary = E.Light, Recipe = new[] { "sapphire", "beryl", "celestine" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.39, AttacksPerSecond = 0.7, Range = 3.5, Count = 6, OnHits = { Slow(0.3, 2) },
				Blurb = "Six rays at six enemies, slowing every one.",
				Lore = "Make a wish. Be specific.",
			});
			rows.Add(new GemDef
			{
				Id = "pigeon_ruby", Name = "Pigeon Ruby", Tier = 4, Element = E.Fire, Recipe = new[] { "ruby", "garnet", "jasper" },
				Shape = AttackShape.Splash, Power = 0.87, AttacksPerSecond = 0.9, Range = 3.2, Radius = 1.2, OnHits = { Burn(0.3, 3) }, Special = "burst", SpecialValue = 1.2,
				Blurb = "Splashes fire that leaves enemies burning. What it kills bursts into flame.",
				Lore = "No pigeons were asked.",
			});
			rows.Add(new GemDef
			{
				Id = "muzo_emerald", Name = "Muzo Emerald", Tier = 4, Element = E.Nature, Secondary = E.Poison, Recipe = new[] { "emerald", "jade", "bloodstone" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 0.59, AttacksPerSecond = 1.1, Range = 3.5, OnHits = { Poison(0.3, 5) },
				Blurb = "One thorn with very heavy poison, aimed at the toughest enemy.",
				Lore = "Six spokes, one wheel, no brakes.",
			});
			rows.Add(new GemDef
			{
				Id = "imperial_topaz", Name = "Imperial Topaz", Tier = 4, Element = E.Electric, Secondary = E.Fire, Recipe = new[] { "topaz", "fluorite", "morganite" },
				Shape = AttackShape.Bolt, Power = 0.5, AttacksPerSecond = 2.6, Range = 3.3, CritChance = 0.12, Special = "charged", SpecialValue = 5, SpecialCount = 8,
				Blurb = "A hail of shots, and every eighth is five times as strong.",
				Lore = "Expects you to stand when it enters.",
			});
			rows.Add(new GemDef
			{
				Id = "siberian_amethyst", Name = "Siberian Amethyst", Tier = 4, Element = E.Dark, Recipe = new[] { "amethyst", "obsidian", "kunzite" },
				Shape = AttackShape.Bolt, Power = 2, AttacksPerSecond = 0.6, Range = 4, CritChance = 0.2, Special = "reap", SpecialValue = 0.12,
				Blurb = "Finishes off any enemy it leaves nearly dead. Elites and bosses take double damage there instead.",
				Lore = "Winter, with an edge on it.",
			});
			rows.Add(new GemDef
			{
				Id = "black_opal", Name = "Black Opal", Tier = 4, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "opal", "obsidian" },
				Shape = AttackShape.Splash, Power = 0.62, AttacksPerSecond = 0.8, Range = 3.3, Radius = 1.2, OnHits = { Curse(0.2, 3), Burn(0.2, 2.5) },
				Blurb = "Splashes dark fire that burns and curses a whole group.",
				Lore = "A galaxy, slightly foxed at the corners.",
			});
			rows.Add(new GemDef
			{
				Id = "padparadscha", Name = "Padparadscha", Tier = 4, Element = E.Fire, Secondary = E.Water, Recipe = new[] { "morganite", "azurite" },
				Shape = AttackShape.Splash, Power = 0.67, AttacksPerSecond = 0.8, Range = 3.3, Radius = 1.1, OnHits = { Burn(0.2, 2) }, Special = "first_strike", SpecialValue = 2.5,
				Blurb = "Burns a group. Its first hit on each enemy is always critical, and far harder.",
				Lore = "First impressions are everything.",
			});
			rows.Add(new GemDef
			{
				Id = "paraiba", Name = "Paraiba", Tier = 4, Element = E.Water, Secondary = E.Electric, Recipe = new[] { "citrine", "tourmaline", "azurite" },
				Shape = AttackShape.Chain, Power = 0.64, AttacksPerSecond = 1.6, Range = 3.2, Radius = 1.7, Count = 3, OnHits = { Push(0.25, 0.25) },
				Blurb = "A fast current that jumps to three more enemies and sometimes pushes them back.",
				Lore = "Neon, before there was neon.",
			});
			rows.Add(new GemDef
			{
				Id = "demantoid", Name = "Demantoid", Tier = 4, Element = E.Nature, Secondary = E.Light, Recipe = new[] { "jade", "heliodor" },
				Shape = AttackShape.Bolt, Power = 0.86, AttacksPerSecond = 1.1, Range = 3.3, OnHits = { Poison(0.14, 4) }, Auras = { Aura(StatType.CritDamage, 0.3, 2.2) },
				Blurb = "Poisons its target, and nearby gems land much heavier critical hits.",
				Lore = "Has a horsetail inside. The horse is fine.",
			});
			rows.Add(new GemDef
			{
				Id = "tsavorite", Name = "Tsavorite", Tier = 4, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "tourmaline", "agate" },
				Shape = AttackShape.Beam, Power = 1.03, AttacksPerSecond = 0.7, Range = 3.3, OnHits = { Poison(0.1, 4), Stun(0.6, 0.12) },
				Blurb = "Thorns through a whole line: poison every time, and sometimes a stun.",
				Lore = "Found by a man running from a buffalo.",
			});
			rows.Add(new GemDef
			{
				Id = "benitoite", Name = "Benitoite", Tier = 4, Element = E.Ice, Secondary = E.Electric, Recipe = new[] { "moonstone", "fluorite" },
				Shape = AttackShape.Chain, Power = 0.33, AttacksPerSecond = 1.3, Range = 3.3, Radius = 1.7, Count = 3, OnHits = { Slow(0.2, 1.5) }, Special = "shatter", SpecialValue = 1.5,
				Blurb = "Jumps to three more enemies and slows them. Anything slowed takes half as much again from it.",
				Lore = "Glows blue when it's right about something.",
			});
			rows.Add(new GemDef
			{
				Id = "red_beryl", Name = "Red Beryl", Tier = 4, Element = E.Fire, Secondary = E.Dark, Recipe = new[] { "beryl", "garnet" },
				Shape = AttackShape.Bolt, Power = 1.22, AttacksPerSecond = 1, Range = 3.3, CritChance = 0.35, CritDamage = 2.6,
				Blurb = "More than a third of its hits are critical, and those hit very hard.",
				Lore = "Rarer than your excuses.",
			});
			rows.Add(new GemDef
			{
				Id = "grandidierite", Name = "Grandidierite", Tier = 4, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "labradorite", "azurite" },
				Shape = AttackShape.Nova, Power = 0.72, AttacksPerSecond = 0.9, Range = 2.5, OnHits = { Poison(0.08, 4), Push(0.3, 0.25) },
				Blurb = "A tide around it that poisons everything close by and sometimes washes it back.",
				Lore = "Say it three times and it lets you in.",
			});
			rows.Add(new GemDef
			{
				Id = "painite", Name = "Painite", Tier = 4, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "rhodochrosite", "agate" },
				Shape = AttackShape.Splash, Power = 0.87, AttacksPerSecond = 0.8, Range = 3.3, Radius = 1.2, OnHits = { Stun(0.6, 0.12) }, Special = "loner", SpecialValue = 0.6,
				Blurb = "Sometimes stuns a group. Hits much harder with no other gem next to it.",
				Lore = "For years there were only two. They didn't get on.",
			});
			rows.Add(new GemDef
			{
				Id = "taaffeite", Name = "Taaffeite", Tier = 4, Element = E.Dark, Secondary = E.Light, Recipe = new[] { "kunzite", "lapis" },
				Shape = AttackShape.Nova, Power = 0.53, AttacksPerSecond = 0.8, Range = 2.6, OnHits = { Curse(0.25, 2.5) },
				Blurb = "Faint pulses that curse everything close by, so that all your gems hurt it more.",
				Lore = "Sold as something else for decades. It noticed.",
			});
			rows.Add(new GemDef
			{
				Id = "musgravite", Name = "Musgravite", Tier = 4, Element = E.Metal, Secondary = E.Dark, Recipe = new[] { "hematite", "obsidian" }, Targets = Pick.strongest,
				Shape = AttackShape.Bolt, Power = 1.26, AttacksPerSecond = 0.8, Range = 3.6, OnHits = { Break(0.5, 4) }, Special = "giant", SpecialValue = 0.6,
				Blurb = "Breaks armour and magic resistance, and hits elites and bosses much harder.",
				Lore = "The bigger they are, the more there is to aim at.",
			});
			rows.Add(new GemDef
			{
				Id = "jeremejevite", Name = "Jeremejevite", Tier = 4, Element = E.Ice, Secondary = E.Water, Recipe = new[] { "beryl", "azurite" },
				Shape = AttackShape.Beam, Power = 0.61, AttacksPerSecond = 0.8, Range = 3.6, OnHits = { Slow(0.25, 2), Freeze(0.9, 0.15) },
				Blurb = "A needle of ice that slows a whole line and sometimes freezes it.",
				Lore = "Thin, cold and to the point.",
			});
			rows.Add(new GemDef
			{
				Id = "ammolite", Name = "Ammolite", Tier = 4, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "agate", "pyrite" },
				Shape = AttackShape.Chain, Power = 0.8, AttacksPerSecond = 1.1, Range = 3.2, Radius = 1.7, Count = 3, OnHits = { Stun(0.5, 0.15) },
				Blurb = "Jumps to three more enemies, and every jump may stun.",
				Lore = "A very old snail with very new ideas.",
			});
			rows.Add(new GemDef
			{
				Id = "chrysocolla", Name = "Chrysocolla", Tier = 4, Element = E.Water, Secondary = E.Earth, Recipe = new[] { "sodalite", "howlite" },
				Shape = AttackShape.Splash, Power = 1.38, AttacksPerSecond = 0.65, Range = 3.2, Radius = 1.4, OnHits = { Push(0.5, 0.5), Stun(0.5, 0.1) },
				Blurb = "Mudslides over a wide area that often push enemies back and sometimes stun them.",
				Lore = "A map of somewhere nice.",
			});
		}

		/// <summary>One for the first clear of each zone, in zone order.</summary>
		static void AddTrophies(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "acorn_amber", Name = "Acorn Amber", Tier = 4, Element = E.Nature, Secondary = E.Earth, Source = GemSource.Trophy, TrophyZone = "forest",
				Shape = AttackShape.Bolt, Power = 0.74, AttacksPerSecond = 1, Range = 3.3, OnHits = { Poison(0.12, 4) }, Special = "grow", SpecialValue = 0.01, SpecialCount = 100,
				Blurb = "Poisons. Every kill makes it a little stronger, up to double, until it leaves the board.",
				Lore = "Give it a century or an afternoon.",
			});
			rows.Add(new GemDef
			{
				Id = "candied_quartz", Name = "Candied Quartz", Tier = 4, Element = E.Fire, Secondary = E.Nature, Source = GemSource.Trophy, TrophyZone = "orchard",
				Shape = AttackShape.Volley, Power = 0.66, AttacksPerSecond = 0.9, Range = 3.2, Count = 3, OnHits = { Burn(0.2, 2.5), Slow(0.25, 2) },
				Blurb = "Three hot, sticky sweets that burn and slow.",
				Lore = "The orchard's revenge, in assorted flavours.",
			});
			rows.Add(new GemDef
			{
				Id = "mirage_topaz", Name = "Mirage Topaz", Tier = 4, Element = E.Electric, Secondary = E.Earth, Source = GemSource.Trophy, TrophyZone = "desert",
				Shape = AttackShape.Chain, Power = 0.73, AttacksPerSecond = 1.4, Range = 3.2, Radius = 1.7, Count = 2, Special = "twin", SpecialValue = 0.35,
				Blurb = "Jumps to two more enemies. One attack in three is really two.",
				Lore = "There may only ever have been one.",
			});
			rows.Add(new GemDef
			{
				Id = "royal_honeycomb", Name = "Royal Honeycomb", Tier = 4, Element = E.Gold, Secondary = E.Nature, Source = GemSource.Trophy, TrophyZone = "hive",
				Shape = AttackShape.Splash, Power = 0.67, AttacksPerSecond = 0.8, Range = 3.2, Radius = 1.1, OnHits = { Slow(0.28, 2) }, Special = "bounty", SpecialValue = 0.2,
				Blurb = "Honey that slows a group. Everything it hits is worth a fifth more gold.",
				Lore = "Taken from the Queen, who counts.",
			});
			rows.Add(new GemDef
			{
				Id = "atlantis_pearl", Name = "Atlantis Pearl", Tier = 4, Element = E.Water, Secondary = E.Light, Source = GemSource.Trophy, TrophyZone = "ocean",
				Shape = AttackShape.Support, Range = 2.3, Auras = { Aura(StatType.AttackSpeed, 0.35, 2.3), Aura(StatType.CritDamage, 0.5, 2.3) },
				Blurb = "Doesn't attack. Nearby gems attack faster and land heavier critical hits.",
				Lore = "The city sank. The pearl stayed up to watch.",
			});
			rows.Add(new GemDef
			{
				Id = "gilded_marble", Name = "Gilded Marble", Tier = 4, Element = E.Gold, Secondary = E.Light, Source = GemSource.Trophy, TrophyZone = "marble",
				Shape = AttackShape.Bolt, Power = 1.17, AttacksPerSecond = 1, Range = 3.3, Auras = { Aura(StatType.Attack, 0.12, 2) }, Special = "bounty", SpecialValue = 0.25,
				Blurb = "Everything it hits is worth a quarter more gold, and nearby gems hit harder.",
				Lore = "Chipped off a very large, very vain foot.",
			});
			rows.Add(new GemDef
			{
				Id = "everfrost", Name = "Everfrost", Tier = 4, Element = E.Ice, Source = GemSource.Trophy, TrophyZone = "ice",
				Shape = AttackShape.Nova, Power = 0.39, AttacksPerSecond = 0.8, Range = 2.6, OnHits = { Slow(0.3, 2), Freeze(0.7, 0.05) },
				Blurb = "Slows everything close by, and sometimes freezes it.",
				Lore = "Kept in the oven for a week. Nothing.",
			});
			rows.Add(new GemDef
			{
				Id = "haunted_jet", Name = "Haunted Jet", Tier = 4, Element = E.Dark, Secondary = E.Fire, Source = GemSource.Trophy, TrophyZone = "haunted",
				Shape = AttackShape.Bolt, Power = 1.42, AttacksPerSecond = 1, Range = 3.6, CritChance = 0.1, Special = "sentinel", SpecialValue = 0.8,
				Blurb = "Hits almost twice as hard once an enemy is close to the Core.",
				Lore = "Somebody's brooch. Somebody's still wearing it.",
			});
			rows.Add(new GemDef
			{
				Id = "ballistic_glass", Name = "Ballistic Glass", Tier = 4, Element = E.Metal, Secondary = E.Light, Source = GemSource.Trophy, TrophyZone = "security",
				Shape = AttackShape.Bolt, Power = 1.11, AttacksPerSecond = 0.6, Range = 5.5, OnHits = { Break(0.3, 3) }, Special = "sniper", SpecialValue = 1,
				Blurb = "Very long range. Breaks armour and magic resistance, and hits harder the further away its target is.",
				Lore = "Rated for everything except you.",
			});
			rows.Add(new GemDef
			{
				Id = "reactor_crystal", Name = "Reactor Crystal", Tier = 4, Element = E.Poison, Secondary = E.Electric, Source = GemSource.Trophy, TrophyZone = "techno",
				Shape = AttackShape.Nova, Power = 0.9, AttacksPerSecond = 0.7, Range = 2.5, OnHits = { Poison(0.1, 4) }, Special = "crowd", SpecialValue = 0.1, SpecialCount = 10,
				Blurb = "Poisons everything close by, and pulses faster the more enemies there are.",
				Lore = "Do not remove the rod. Do not ask why there's a spare.",
			});
			rows.Add(new GemDef
			{
				Id = "homunculus_stone", Name = "Homunculus Stone", Tier = 4, Element = E.Earth, Secondary = E.Dark, Source = GemSource.Trophy, TrophyZone = "false_beings",
				Shape = AttackShape.Bolt, Power = 1.81, AttacksPerSecond = 1, Range = 3.4, OnHits = { Stun(0.6, 0.15) }, Special = "mimic", SpecialValue = 0.5,
				Blurb = "Copies the strongest gem next to it: hits at least half as hard as that one. Sometimes stuns.",
				Lore = "It had your face for a moment there.",
			});
			rows.Add(new GemDef
			{
				Id = "brimstone", Name = "Brimstone", Tier = 4, Element = E.Fire, Secondary = E.Dark, Source = GemSource.Trophy, TrophyZone = "hell",
				Shape = AttackShape.Splash, Power = 1.1, AttacksPerSecond = 0.6, Range = 3.4, Radius = 1.2, OnHits = { Burn(0.2, 2) }, Special = "pool", SpecialValue = 0.35, SpecialCount = 3,
				Blurb = "Leaves enemies burning, and the ground on fire where it lands.",
				Lore = "Smells of eggs and regret.",
			});
		}
	}
}
