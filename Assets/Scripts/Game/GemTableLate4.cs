using System.Collections.Generic;
using TowerDefence.Entity.Skills.Buffs;
using TowerDefence.Stats;
using E = TowerDefence.Stats.ElementType;
using Pick = TowerDefence.Entity.Tower.Tower.Targetting;

namespace GemTD
{
	// The second half of tier 4.
	public static partial class GemLibrary
	{
		static void AddLateTier4(List<GemDef> rows)
		{
			rows.Add(new GemDef
			{
				Id = "hackmanite", Name = "Hackmanite", Tier = 4, Element = E.Dark, Secondary = E.Light, Recipe = new[] { "lepidolite", "kunzite" },
				Shape = AttackShape.Bolt, Power = 0.77, AttacksPerSecond = 0.8, Range = 3.7, OnHits = { Curse(0.22, 5) }, Special = "sniper", SpecialValue = 0.7,
				Blurb = "A deep curse on what it hits. The further away its target, the harder it hits.",
				Lore = "Glows in the dark, and reads your diary there.",
			});
			rows.Add(new GemDef
			{
				Id = "blue_garnet", Name = "Blue Garnet", Tier = 4, Element = E.Fire, Secondary = E.Ice, Recipe = new[] { "garnet", "blue_john" },
				Shape = AttackShape.Bolt, Power = 0.71, AttacksPerSecond = 0.8, Range = 3.6, OnHits = { Burn(0.3, 3), Slow(0.25, 2) }, Special = "duel", SpecialValue = 0.8,
				Blurb = "Leaves its target burning, and slows it. Hits far harder with only one enemy in range.",
				Lore = "Blue by day, purple by candle, insufferable by either.",
			});
			rows.Add(new GemDef
			{
				Id = "uvarovite", Name = "Uvarovite", Tier = 4, Element = E.Nature, Secondary = E.Ice, Recipe = new[] { "dioptase", "jade" }, Targets = Pick.fresh,
				Shape = AttackShape.Volley, Power = 0.48, AttacksPerSecond = 1, Range = 3.3, Count = 4, OnHits = { Poison(0.13, 4) }, Special = "kin", SpecialValue = 0.15, SpecialCount = 4,
				Blurb = "Four needles that poison. Hits harder for each touching gem that shares an element.",
				Lore = "A thousand tiny crystals who all know each other.",
			});
			rows.Add(new GemDef
			{
				Id = "mandarin_garnet", Name = "Mandarin Garnet", Tier = 4, Element = E.Fire, Secondary = E.Electric, Recipe = new[] { "spinel", "sphene" },
				Shape = AttackShape.Volley, Power = 0.51, AttacksPerSecond = 1.1, Range = 3.3, Count = 3, OnHits = { Burn(0.25, 3) }, Special = "gamble", SpecialValue = 2.8,
				Blurb = "Three shots that leave enemies burning. Every volley rolls the dice, from feeble to nearly three times as hard.",
				Lore = "Bet everything on orange.",
			});
			rows.Add(new GemDef
			{
				Id = "black_spinel", Name = "Black Spinel", Tier = 4, Element = E.Dark, Secondary = E.Fire, Recipe = new[] { "jet", "spinel" },
				Shape = AttackShape.Splash, Power = 0.64, AttacksPerSecond = 0.7, Range = 3.5, Radius = 1.2, OnHits = { Burn(0.3, 3) }, Special = "bomb", SpecialValue = 1, SpecialCount = 2,
				Blurb = "Leaves groups burning, with a charge on each that goes off two seconds later.",
				Lore = "It counted down from ten once. Skipped a few.",
			});
			rows.Add(new GemDef
			{
				Id = "cobaltite", Name = "Cobaltite", Tier = 4, Element = E.Metal, Secondary = E.Electric, Recipe = new[] { "bismuth", "hematite" },
				Shape = AttackShape.Bolt, Power = 0.75, AttacksPerSecond = 1.3, Range = 3.5, OnHits = { Break(0.3, 4) }, Special = "windup", SpecialValue = 0.1, SpecialCount = 10,
				Blurb = "Breaks armour, and attacks faster with every shot in a row until it has to pause.",
				Lore = "Named after goblins. The goblins want royalties.",
			});
			rows.Add(new GemDef
			{
				Id = "zultanite", Name = "Zultanite", Tier = 4, Element = E.Nature, Secondary = E.Fire, Recipe = new[] { "vesuvianite", "epidote" },
				Shape = AttackShape.Bolt, Power = 0.65, AttacksPerSecond = 1.1, Range = 3.5, OnHits = { Poison(0.14, 4) }, Special = "mosaic", SpecialValue = 0.18, SpecialCount = 6,
				Blurb = "Poisons, and hits harder for every different element among the gems beside it.",
				Lore = "Changes colour to match whoever's talking.",
			});
			rows.Add(new GemDef
			{
				Id = "hyalite", Name = "Hyalite", Tier = 4, Element = E.Poison, Secondary = E.Electric, Recipe = new[] { "prehnite", "serpentine" },
				Shape = AttackShape.Nova, Power = 0.49, AttacksPerSecond = 1.7, Range = 2.6, OnHits = { Poison(0.07, 4) },
				Blurb = "Rapid little pulses that poison everything close by.",
				Lore = "Perfectly clear until the lights go out. Then, very green.",
			});
			rows.Add(new GemDef
			{
				Id = "cryolite", Name = "Cryolite", Tier = 4, Element = E.Ice, Recipe = new[] { "hailstone", "euclase" },
				Shape = AttackShape.Splash, Power = 0.64, AttacksPerSecond = 0.7, Range = 3.5, Radius = 1.4, OnHits = { Slow(0.25, 2), Freeze(0.8, 0.12) },
				Blurb = "Lobs snow that slows a wide group and sometimes freezes it.",
				Lore = "Vanishes in water. It's a party trick. Its only one.",
			});
			rows.Add(new GemDef
			{
				Id = "covellite", Name = "Covellite", Tier = 4, Element = E.Metal, Secondary = E.Fire, Recipe = new[] { "peacock_ore", "pyrite" },
				Shape = AttackShape.Chain, Power = 0.44, AttacksPerSecond = 1.2, Range = 3.4, Radius = 1.8, Count = 3, OnHits = { Break(0.25, 3), Curse(0.12, 3) },
				Blurb = "Jumps to three more enemies, curses them and breaks their armour.",
				Lore = "Looks like petrol. Do not refuel.",
			});
			rows.Add(new GemDef
			{
				Id = "tektite", Name = "Tektite", Tier = 4, Element = E.Earth, Secondary = E.Fire, Recipe = new[] { "wulfenite", "septarian" },
				Shape = AttackShape.Splash, Power = 0.83, AttacksPerSecond = 0.8, Range = 3.5, Radius = 1.2, OnHits = { Burn(0.25, 3) }, Special = "meteor", SpecialValue = 2, SpecialCount = 5,
				Blurb = "Leaves groups burning. Every fifth attack also drops a rock on its target.",
				Lore = "Came from space. Won't stop bringing it up.",
			});
			rows.Add(new GemDef
			{
				Id = "kimberlite", Name = "Kimberlite", Tier = 4, Element = E.Earth, Secondary = E.Metal, Recipe = new[] { "staurolite", "magnetite", "hematite" },
				Shape = AttackShape.Bolt, Power = 2.22, AttacksPerSecond = 0.6, Range = 3.6, OnHits = { Break(0.3, 4) }, Special = "overkill", SpecialValue = 1.5,
				Blurb = "Breaks armour. When a blow kills with strength to spare, what's left over jumps to the next enemy, harder.",
				Lore = "There's a diamond in here somewhere. It won't say where.",
			});
			rows.Add(new GemDef
			{
				Id = "seraphinite", Name = "Seraphinite", Tier = 4, Element = E.Nature, Secondary = E.Earth, Recipe = new[] { "chrysoprase", "andalusite" },
				Shape = AttackShape.Nova, Power = 0.51, AttacksPerSecond = 0.8, Range = 2.8, OnHits = { Poison(0.12, 4) }, Auras = { Aura(StatType.AttackSpeed, 0.12, 2.2) },
				Blurb = "Poisons everything close by, and nearby gems attack faster.",
				Lore = "Feathers, if feathers were in charge of a forest.",
			});
			rows.Add(new GemDef
			{
				Id = "eudialyte", Name = "Eudialyte", Tier = 4, Element = E.Earth, Secondary = E.Electric, Recipe = new[] { "pietersite", "tourmaline" },
				Shape = AttackShape.Chain, Power = 0.55, AttacksPerSecond = 1.7, Range = 3.3, Radius = 1.8, Count = 4, OnHits = { Stun(0.4, 0.06) },
				Blurb = "Fast sparks that jump to four more enemies and now and then stun one.",
				Lore = "Its name means it dissolves easily. It's working on that.",
			});
			rows.Add(new GemDef
			{
				Id = "morion", Name = "Morion", Tier = 4, Element = E.Dark, Secondary = E.Earth, Recipe = new[] { "cairngorm", "obsidian" },
				Shape = AttackShape.Bolt, Power = 2.28, AttacksPerSecond = 0.5, Range = 4.2, Special = "execute", SpecialValue = 2.6,
				Blurb = "One enormous shot at a time, far harder on an enemy that's badly hurt.",
				Lore = "So dark that it owes the room some light.",
			});
			rows.Add(new GemDef
			{
				Id = "larvikite", Name = "Larvikite", Tier = 4, Element = E.Earth, Secondary = E.Ice, Recipe = new[] { "staurolite", "labradorite" },
				Shape = AttackShape.Beam, Power = 0.49, AttacksPerSecond = 0.7, Range = 4, OnHits = { Slow(0.25, 2), Break(0.25, 3) }, Special = "duel", SpecialValue = 0.7,
				Blurb = "Slows a line and breaks its armour. Hits far harder with only one enemy in range.",
				Lore = "Half the banks in the city are made of it. It has seen your balance.",
			});
			rows.Add(new GemDef
			{
				Id = "tahitian_pearl", Name = "Tahitian Pearl", Tier = 4, Element = E.Dark, Secondary = E.Water, Recipe = new[] { "melo_pearl", "sodalite" },
				Shape = AttackShape.Volley, Power = 0.73, AttacksPerSecond = 0.9, Range = 3.7, Count = 2, OnHits = { Curse(0.15, 3) }, Special = "reap", SpecialValue = 0.1,
				Blurb = "Two dark shots that curse, and finish off any enemy left nearly dead. Elites and bosses take double damage there instead.",
				Lore = "Peacock green, in a certain light. In the other, no comment.",
			});
			rows.Add(new GemDef
			{
				Id = "queen_conch", Name = "Queen Conch", Tier = 4, Element = E.Water, Secondary = E.Fire, Recipe = new[] { "conch_pearl", "rhodochrosite" },
				Shape = AttackShape.Splash, Power = 0.9, AttacksPerSecond = 0.9, Range = 3.5, Radius = 1.4, OnHits = { Burn(0.25, 3) }, Special = "tidal", SpecialValue = 0.6, SpecialCount = 7,
				Blurb = "Leaves groups burning. Every seventh attack pushes back everything in range.",
				Lore = "All bow. The tide does it twice a day.",
			});
			rows.Add(new GemDef
			{
				Id = "shattuckite", Name = "Shattuckite", Tier = 4, Element = E.Water, Secondary = E.Nature, Recipe = new[] { "variscite", "hemimorphite" },
				Shape = AttackShape.Nova, Power = 0.6, AttacksPerSecond = 0.8, Range = 2.9, OnHits = { Poison(0.12, 4), Blind(0.4, 3) },
				Blurb = "Rolling swells that poison and blind everything close by.",
				Lore = "Deep blue, with something moving in it.",
			});
			rows.Add(new GemDef
			{
				Id = "triton_stone", Name = "Triton Stone", Tier = 4, Element = E.Water, Secondary = E.Electric, Recipe = new[] { "aragonite", "neon_apatite" },
				Shape = AttackShape.Chain, Power = 0.59, AttacksPerSecond = 1.5, Range = 3.4, Radius = 1.8, Count = 3, Special = "storm", SpecialValue = 1.2, SpecialCount = 7,
				Blurb = "Jumps to three more enemies. Every seventh attack also strikes everything in range.",
				Lore = "Three prongs. One's just for show.",
			});
			rows.Add(new GemDef
			{
				Id = "akoya_pearl", Name = "Akoya Pearl", Tier = 4, Element = E.Water, Secondary = E.Light, Recipe = new[] { "hemimorphite", "celestine" },
				Shape = AttackShape.Support, Range = 2.3, Auras = { Aura(StatType.Attack, 0.23, 2.3), Aura(StatType.AttackSpeed, 0.18, 2.3) },
				Blurb = "Doesn't attack. Nearby gems hit harder, and nearby gems attack faster.",
				Lore = "Does everything quietly, including being better than you.",
			});
			rows.Add(new GemDef
			{
				Id = "orthoceras", Name = "Orthoceras", Tier = 4, Element = E.Earth, Secondary = E.Water, Recipe = new[] { "aragonite", "agate" },
				Shape = AttackShape.Volley, Power = 1.1, AttacksPerSecond = 0.7, Range = 3.4, Count = 4, OnHits = { Break(0.2, 3) }, Special = "kin", SpecialValue = 0.18, SpecialCount = 5,
				Blurb = "Four old spines that break armour. Hits harder for each touching gem that shares an element.",
				Lore = "They swam in straight lines. It didn't end well.",
			});
			rows.Add(new GemDef
			{
				Id = "aqua_aura", Name = "Aqua Aura", Tier = 4, Element = E.Light, Secondary = E.Water, Recipe = new[] { "angel_aura", "iris_quartz", "azurite" },
				Shape = AttackShape.Nova, Power = 0.35, AttacksPerSecond = 0.8, Range = 2.9, OnHits = { Slow(0.25, 2) }, Auras = { Aura(StatType.CritChance, 0.07, 2.2) },
				Blurb = "Slows everything close by. Nearby gems land critical hits more often.",
				Lore = "Half gemstone, half swimming pool.",
			});
			rows.Add(new GemDef
			{
				Id = "poudretteite", Name = "Poudretteite", Tier = 4, Element = E.Light, Secondary = E.Fire, Recipe = new[] { "pezzottaite", "morganite" },
				Shape = AttackShape.Volley, Power = 0.49, AttacksPerSecond = 1.1, Range = 3.5, Count = 3, OnHits = { Burn(0.3, 3) }, Special = "first_strike", SpecialValue = 2.2,
				Blurb = "Three rose sparks that leave enemies burning. The first hit on each enemy is always critical, and much harder.",
				Lore = "So rare that it signs its own autographs.",
			});
			rows.Add(new GemDef
			{
				Id = "rainbow_lattice", Name = "Rainbow Lattice", Tier = 4, Element = E.Light, Secondary = E.Dark, Recipe = new[] { "scapolite", "phenakite" },
				Shape = AttackShape.Beam, Power = 1.09, AttacksPerSecond = 0.8, Range = 3.8, OnHits = { Blind(0.4, 3) }, Special = "afflicted", SpecialValue = 1.5,
				Blurb = "A beam that blinds everyone in line, and hits harder where something already ails them.",
				Lore = "Somebody drew graph paper on a sunset.",
			});
		}
	}
}
