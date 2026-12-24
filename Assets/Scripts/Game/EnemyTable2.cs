using TowerDefence.Stats;
using static TowerDefence.Stats.ElementType;

namespace GemTD
{
	public static partial class EnemyLibrary
	{
		static void Ocean()
		{
			zone = "ocean";
			Row("puffer", "Puffer", Common, "fish", 0, 0.85, 1.15, Water,
				"Hurt it and it puffs up: slower, and much harder to hurt.",
				"Ninety per cent indignation by volume.",
				weak: "Electric", resists: "Water", does: "inflate below=0.65 armour=70 factor=0.75");
			Row("reef_crab", "Reef Crab", Common, "insect", 1, 0.8, 1.0, Water,
				"Armoured, and sidesteps every fifth hit.",
				"Has never been anywhere it was facing.",
				armour: 60, weak: "Electric Metal", resists: "Water", does: "block every=5");
			Row("jelly_drifter", "Jelly Drifter", Common, "floater", 2, 1.0, 0.9, Electric,
				"Electric gems do nothing to it at all.",
				"No bones, no brain, no complaints.",
				weak: "Metal Ice", resists: "Water", immune: "Electric");
			Row("moray_eel", "Moray Eel", Common, "serpent", 0, 0.8, 1.05, Water,
				"Long, and shoots forward in quick bursts.",
				"Lives in a hole. Resents visitors, postmen and tides.",
				weak: "Electric Ice", resists: "Water", does: "bursts every=3 seconds=0.9 factor=2.8");
			Row("siren", "Siren", Common, "biped", 3, 0.85, 1.05, Water,
				"Sings: gems close to her attack slower while they can hear it.",
				"Two octaves above regret.",
				magic: 40, weak: "Dark Electric", resists: "Water", does: "tower_aura radius=2 slow=0.2");
			Row("drowned_sailor", "Drowned Sailor", Special, "biped", 2, 0.85, 0.95, Dark,
				"Gets up again after the first time you kill it.",
				"Went down with the ship. Came back for his hat.",
				weak: "Light Electric", resists: "Dark Water", does: "revive health=0.4 seconds=1.5");
			Row("octo_brawler", "Octo Brawler", Special, "mollusc", 4, 0.8, 1.0, Water,
				"Holds up eight little shields, and every hit has to break one. Rapid fire wins.",
				"Eight arms, one grudge.",
				weak: "Electric", resists: "Water", does: "layers count=8 share=0.07");
			Row("hammer_shark", "Hammer Shark", Elite, "fish", 1, 0.95, 0.95, Water,
				"Stops, takes aim, then charges. Nothing slows it while it does.",
				"Everything looks like a nail.",
				armour: 30, attack: 1.3, weak: "Electric", resists: "Water Ice", does: "charge every=5 windup=0.9 seconds=1.4 factor=3");
			Row("atlantic_leviathan", "Atlantic Leviathan", Boss, "serpent", 9, 1.0, 0.65, Water,
				"Dives three times in the fight. Nothing reaches it down there, and it comes up in a wave that slows the gems around it.",
				"Charts mark its back as an island. Charts are wrong once.",
				armour: 40, magic: 40, weak: "Electric", resists: "Water Ice Fire",
				does: "leviathan dives=3 seconds=2.5 factor=1.6 radius=2.8 slow=0.25 splash=3");
		}

		static void Marble()
		{
			zone = "marble";
			Row("gilded_statue", "Gilded Statue", Common, "biped", 0, 0.85, 0.95, Earth,
				"Carved from stone: plain hits do about half. Magic isn't fooled.",
				"Holding this pose since the old republic. Its nose itches.",
				armour: 110, weak: "Metal", resists: "Light Fire");
			Row("coin_mimic", "Coin Mimic", Common, "blob", 1, 0.9, 1.05, Gold,
				"Carries four times the usual gold, and bolts the moment it's hit.",
				"Heads it wins. Tails it runs.",
				gold: 4, armour: 20, weak: "Metal", resists: "Gold", does: "startle factor=1.9 seconds=3");
			Row("marble_hound", "Marble Hound", Common, "quadruped", 0, 0.75, 1.65, Earth,
				"Fast for a statue, and as hard as one.",
				"Sit. Stay. For ever, ideally.",
				armour: 55, weak: "Metal Electric", resists: "Earth");
			Row("cherub", "Cherub", Common, "flyer", 2, 0.65, 1.15, Light,
				"Flies, and blesses two monsters near it with a shield every few seconds.",
				"The harp is for show. The aim is not.",
				flying: true, magic: 20, weak: "Dark", resists: "Light", does: "bless every=3.5 radius=2.4 share=0.2 count=2");
			Row("bust_roller", "Bust Roller", Common, "blob", 3, 0.95, 0.8, Earth,
				"Rolls faster and faster. Slowing it even a little takes it back to a crawl.",
				"All that's left of a great statesman. Still going downhill.",
				armour: 40, weak: "Ice Metal", resists: "Earth", does: "roll gain=0.14 most=2.8");
			Row("column_crawler", "Column Crawler", Special, "insect", 2, 0.85, 1.0, Earth,
				"Now and then it tucks itself in, and every shot bounces off until it comes out.",
				"Load-bearing. Do not remove.",
				armour: 50, weak: "Metal", resists: "Light", does: "deflect every=4 seconds=1.3");
			Row("midas_priest", "Midas Priest", Special, "biped", 4, 0.9, 1.0, Gold,
				"Every hit leaves him a little more gilded: the longer you take, the harder he gets.",
				"Has not enjoyed a sandwich in years.",
				magic: 20, gold: 1.5, weak: "Dark Poison", resists: "Gold", does: "gild each=5 most=120");
			Row("gold_centurion", "Gold Centurion", Elite, "biped", 1, 0.95, 0.9, Gold,
				"Blocks every third hit outright.",
				"Commands a hundred men. The other ninety-nine are in the gift shop.",
				armour: 45, weak: "Metal Electric", resists: "Gold Light", does: "block every=3");
			Row("colossus_of_aurum", "Colossus of Aurum", Boss, "golem", 9, 0.9, 0.55, Gold,
				"Covered in four great plates. Each one he sheds pays you gold and slows the gems it lands near, and there's less armour and more hurry beneath.",
				"Commissioned as a modest likeness.",
				armour: 160, magic: 60, weak: "Metal", resists: "Gold Light Fire",
				does: "colossus plates=4 pause=1 haste=0.18 radius=2.2 slow=0.25 seconds=2.5 gold=0.1");
		}

		static void Ice()
		{
			zone = "ice";
			Row("frostling", "Frostling", Common, "blob", 0, 1.0, 1.1, ElementType.Ice,
				"Can't be frozen. It already is.",
				"Offended by soup.",
				weak: "Fire", resists: "Ice Water", unmoved: "Freeze");
			Row("snow_hare", "Snow Hare", Common, "quadruped", 0, 0.5, 2.3, None,
				"Very fast, very fragile.",
				"White on white on white. You'll see the footprints.",
				weak: "Dark");
			Row("frost_owl", "Frost Owl", Common, "flyer", 2, 0.7, 1.3, ElementType.Ice,
				"Flies without a sound: gems only notice it once it's close to one of them.",
				"Asks who. Already knows.",
				flying: true, weak: "Fire Light", resists: "Ice", does: "unseen within=2.2");
			Row("yeti_cub", "Yeti Cub", Common, "biped", 1, 0.9, 1.05, ElementType.Ice,
				"Every cub that falls near it makes it faster and tougher.",
				"Tell its mother. Go on.",
				weak: "Fire", resists: "Ice", does: "grief radius=3 most=4 haste=0.12 guard=0.08");
			Row("icicle_lancer", "Icicle Lancer", Common, "biped", 3, 0.95, 1.2, ElementType.Ice,
				"Its lance goes right through the Core's defences: one that gets in does three times the damage.",
				"Jousting season is all year here.",
				attack: 3, weak: "Fire Electric", resists: "Ice");
			Row("glacial_snail", "Glacial Snail", Special, "mollusc", 2, 2.6, 0.5, ElementType.Ice,
				"An enormous amount of health, in no hurry whatsoever.",
				"Set off during the last ice age. Making good time.",
				attack: 2, gold: 2, armour: 20, weak: "Fire Poison", resists: "Ice Water");
			Row("aurora_wisp", "Aurora Wisp", Special, "floater", 4, 0.95, 1.1, Light,
				"Weak to one element at a time, and shows it by its colour: fire, then electric, then dark, then round again. The other two hardly touch it.",
				"Every colour, but only one at once. It has manners.",
				does: "shift every=3.5 cycle=Fire,Electric,Dark weak=1.8 strong=0.5");
			Row("woolly_mammoth", "Woolly Mammoth", Elite, "quadruped", 1, 1.05, 0.85, ElementType.Ice,
				"Nothing slows it, freezes it, stuns it or pushes it back.",
				"Remembers everything, forgives nothing, sheds everywhere.",
				attack: 1.4, armour: 25, weak: "Fire", resists: "Ice", unmoved: "Slow Freeze Stun Paralyse Knockback");
			Row("frost_wyrm", "Frost Wyrm", Boss, "serpent", 9, 1.0, 0.65, ElementType.Ice,
				"Marks the ground under a gem, then freezes whatever stands there for two seconds. From half health she marks two, more often.",
				"The glacier isn't melting. It's waking up.",
				armour: 40, magic: 40, weak: "Fire", resists: "Ice Water", unmoved: "Freeze",
				does: "wyrm every=7 windup=1.5 reach=5 seconds=2 storm=0.5 hurry=0.65 factor=1.25 pause=1.2");
		}

		static void Haunted()
		{
			zone = "haunted";
			Row("attic_rat", "Attic Rat", Common, "quadruped", 0, 0.55, 1.45, None,
				"Scurries in fits and starts, and gnaws the Core for twice what its size suggests.",
				"Pays no rent. Has read the lease.",
				attack: 2, weak: "Poison Fire", does: "bursts every=1.6 seconds=0.5 factor=1.8");
			Row("dust_bunny", "Dust Bunny", Common, "blob", 0, 0.6, 1.15, None,
				"Two that touch become one, with the health of both. Up to four can roll together.",
				"Under every bed, a plan.",
				weak: "Fire Water", does: "merge radius=0.6 after=2 most=4");
			Row("creepy_doll", "Creepy Doll", Common, "biped", 1, 0.95, 1.45, Dark,
				"Stands still while it's being shot, and is hard as china while it does. Hold your fire and it runs.",
				"It was on the other shelf yesterday.",
				weak: "Light", resists: "Dark", does: "porcelain seconds=0.45 guard=0.3 nerve=4");
			Row("sheet_ghost", "Sheet Ghost", Common, "ghost", 2, 0.75, 1.2, Dark,
				"Slips out of this world for a moment every few seconds. Nothing touches it meanwhile.",
				"Two holes for eyes. Nobody checks for a third.",
				weak: "Light", resists: "Dark Earth", does: "phase every=3.2 seconds=1.1");
			Row("candle_wisp", "Candle Wisp", Common, "floater", 3, 0.75, 1.2, Fire,
				"When it goes out, so do the lights: gems close by can't see as far for a while.",
				"Burns at both ends and complains at neither.",
				weak: "Water", resists: "Fire Dark", does: "cloud radius=2.4 range=0.3 seconds=4");
			Row("jack_in_box", "Jack-in-the-Box", Special, "biped", 2, 0.85, 1.0, None,
				"Hurt it enough and it springs four tiles ahead. Once.",
				"You know it's coming. That's the trick.",
				armour: 25, weak: "Fire Metal", does: "leap below=0.6 tiles=4");
			Row("closet_monster", "Closet Monster", Special, "blob", 4, 1.6, 0.8, Dark,
				"So big that nothing behind it can be aimed at. It has to go first.",
				"Moved in with the coats. Now there are no coats.",
				gold: 1.4, weak: "Light", resists: "Dark", does: "hide radius=2.2");
			Row("headless_butler", "Headless Butler", Elite, "biped", 1, 0.95, 0.9, Dark,
				"Serves shields: four at a time, every few seconds.",
				"Dinner is served. Dinner is always served.",
				magic: 40, weak: "Light", resists: "Dark", does: "bless every=4 radius=3 share=0.25 count=4");
			Row("the_landlord", "The Landlord", Boss, "biped", 9, 0.95, 0.65, Dark,
				"Doors open in the road ahead of him and his tenants come out. At half health he turns off the lights: every gem on the board sees less far for a few seconds.",
				"The deposit is non-refundable.",
				armour: 30, magic: 60, weak: "Light Fire", resists: "Dark Poison",
				does: "landlord every=6 most=6 windup=1.5 who=attic_rat then=sheet_ghost count=3 health=0.02 ahead=3 dark=0.5 range=0.3 seconds=5 pause=1.2");
		}
	}
}
