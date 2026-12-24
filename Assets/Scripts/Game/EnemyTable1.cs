using static TowerDefence.Stats.ElementType;

namespace GemTD
{
	public static partial class EnemyLibrary
	{
		static void Forest()
		{
			zone = "forest";
			Row("slimey", "Slimey", Common, "blob", 0, 0.8, 1.05, Nature,
				"Splits into two little ones when it dies.",
				"Nobody has ever found out which half is the original. Neither has it.",
				weak: "Fire", resists: "Water", does: "split count=2 health=0.3 size=0.65");
			Row("dire_wolf", "Dire Wolf", Common, "quadruped", 1, 0.7, 1.6, None,
				"Fast, and faster still with others of the pack beside it.",
				"One howl is a question. Six are the answer.",
				weak: "Ice", resists: "Dark", does: "pack radius=1.6 each=0.06 most=1.3");
			Row("thornling", "Thornling", Common, "plant", 2, 1.05, 1.0, Nature,
				"Prickly: a gem that hits it attacks a little slower for a moment.",
				"It only wanted a hug.",
				armour: 10, weak: "Fire", resists: "Nature Water", does: "thorns slow=0.1 seconds=1");
			Row("gloom_bat", "Gloom Bat", Common, "flyer", 3, 0.7, 1.35, Dark,
				"Flies straight at the Core, over rocks and walls alike.",
				"Sleeps upside down, so as far as it's concerned you're the one on the ceiling.",
				flying: true, weak: "Light Electric", resists: "Dark");
			Row("jungle_spearman", "Jungle Spearman", Common, "biped", 0, 1.0, 1.15, None,
				"No tricks. They come in a long, patient line.",
				"The spear is ceremonial. The line is not.",
				weak: "Dark");
			Row("mushroom_hopper", "Mushroom Hopper", Special, "biped", 4, 0.75, 1.0, Poison,
				"Moves in long hops. Its spores shorten the range of gems close to where it dies.",
				"Every hop plants a wood. Give it a hundred years.",
				weak: "Fire", resists: "Poison Nature", does: "hop rest=0.55 air=0.4 factor=2.4 | cloud radius=2 range=0.25 seconds=4");
			Row("weird_shaman", "Weird Shaman", Special, "biped", 2, 0.85, 1.0, Nature,
				"Stops now and then to chant, which heals everyone around. One hard hit breaks the chant.",
				"The mask chose him. He's still not sure what for.",
				magic: 30, weak: "Dark", resists: "Nature", does: "chant every=5 seconds=1.6 radius=2.5 heal=0.12 breaks=0.1");
			Row("temple_guardian", "Temple Guardian", Elite, "golem", 1, 0.9, 0.8, Earth,
				"Solid stone. Plain hits barely scratch it, magic does better.",
				"It was told to guard the door. Then someone took the door.",
				armour: 110, weak: "Water Metal", resists: "Fire Earth");
			Row("elder_treant", "Elder Treant", Boss, "plant", 9, 1.0, 0.65, Nature,
				"Loses his bark and speeds up, then calls up thornlings. Where he falls, the ground heals every monster near it for a while.",
				"He remembers this valley as a puddle, and liked it better.",
				armour: 60, weak: "Fire", resists: "Nature Water Earth",
				does: "treant bark=0.6 keep=0.2 factor=1.3 roots=0.3 pause=1.2 who=thornling calls=4 health=0.03 radius=2.5 seconds=7 heal=0.05");
		}

		static void Orchard()
		{
			zone = "orchard";
			Row("tomato_trooper", "Tomato Trooper", Common, "blob", 0, 0.75, 1.15, Nature,
				"Splats, and that's that. There are simply a lot of them.",
				"Technically a fruit. Will fight you over it.",
				weak: "Ice", resists: "Water");
			Row("carrot_charger", "Carrot Charger", Common, "biped", 0, 0.85, 1.1, Earth,
				"Sprints for its first few seconds, then settles into a walk.",
				"Excellent eyesight. Terrible judgement.",
				weak: "Fire", resists: "Earth", does: "sprint factor=2.2 seconds=3");
			Row("grape_cluster", "Grape Cluster", Common, "blob", 1, 0.95, 0.95, Nature,
				"Bursts into five loose grapes.",
				"They voted to stick together. It was three against two.",
				weak: "Fire Metal", does: "split count=5 health=0.12 size=0.45");
			Row("petal_sprite", "Petal Sprite", Common, "flyer", 2, 0.65, 1.2, Nature,
				"Flies. Its petals get in the way: gems close to it can't see as far.",
				"Loves me. Loves me not. Loves me. Look out.",
				flying: true, weak: "Fire Ice", resists: "Nature", does: "tower_aura radius=1.8 range=0.2");
			Row("onion_weeper", "Onion Weeper", Common, "blob", 3, 0.7, 1.0, Earth,
				"Three thin shields, one inside the other. Even the hardest hit takes off only one, so many small hits beat a big one.",
				"It isn't crying. You are.",
				weak: "Electric", resists: "Poison", does: "layers count=3 share=0.25");
			Row("pea_podder", "Pea Podder", Special, "plant", 2, 0.85, 1.0, Nature,
				"Drops little peas behind it as it walks, four in all.",
				"A single parent of many, and proud of every one.",
				weak: "Fire", resists: "Nature", does: "drop every=2.2 most=4 health=0.14 size=0.45");
			Row("corn_cannoneer", "Corn Cannoneer", Special, "biped", 4, 0.9, 1.0, Fire,
				"Pops when it dies, and everything near it bolts for a few seconds.",
				"Best served at a distance.",
				weak: "Water Ice", does: "popcorn radius=2.2 factor=1.5 seconds=3");
			Row("pumpkin_knight", "Pumpkin Knight", Elite, "biped", 1, 0.95, 0.85, Earth,
				"Thick rind for armour. At half health it splits off: he's soft then, but quicker.",
				"The candle inside is for courage.",
				armour: 90, magic: 30, weak: "Fire", resists: "Earth Dark", does: "crack below=0.5 keep=0.15 factor=1.3");
			Row("melon_king", "Melon King", Boss, "blob", 9, 1.0, 0.6, Water,
				"Wears three rinds. Each one that bursts leaves him softer and faster, and its juice slows the gems close by.",
				"Heavy is the head. Heavier is the rest of him.",
				armour: 100, magic: 50, weak: "Metal Electric", resists: "Water Nature",
				does: "melon rinds=3 pause=0.9 factor=1.28 radius=2.5 slow=0.2 seconds=3");
		}

		static void Desert()
		{
			zone = "desert";
			Row("sand_scarab", "Sand Scarab", Common, "insect", 0, 0.52, 1.35, Earth,
				"Small, quick, and never alone.",
				"Rolls the sun across the sky. Occasionally rolls you.",
				weak: "Water", resists: "Fire");
			Row("dune_viper", "Dune Viper", Common, "serpent", 1, 0.8, 1.3, Poison,
				"Dives under the sand for a moment. Nothing can hit it down there.",
				"The ripple is behind you by the time you've read this.",
				weak: "Ice", resists: "Poison Earth", does: "burrow every=3.8 seconds=1.4");
			Row("cactus_walker", "Cactus Walker", Common, "plant", 2, 1.1, 0.9, Nature,
				"Covered in spines: a gem that hits it attacks noticeably slower for a moment.",
				"Friendly from one direction only. Nobody knows which.",
				armour: 15, weak: "Ice", resists: "Water Fire", does: "thorns slow=0.2 seconds=1.4");
			Row("vulture", "Vulture", Common, "flyer", 3, 0.55, 2.0, None,
				"A fast flyer that goes straight for the Core.",
				"It isn't early. You're late.",
				flying: true, weak: "Electric", resists: "Poison Dark");
			Row("mummy", "Mummy", Common, "biped", 0, 0.95, 0.9, Dark,
				"Heals all the time. Hit it hard or don't bother.",
				"Same bandages for three thousand years. Don't stand downwind.",
				regen: 0.035, weak: "Fire Light", resists: "Dark Poison");
			Row("dust_djinn", "Dust Djinn", Special, "floater", 4, 0.75, 1.25, Earth,
				"Three hits in ten go straight through it. A blinded djinn can't dodge.",
				"You get three wishes. It gets three in ten.",
				dodge: 0.3, magic: 20, weak: "Water", resists: "Earth");
			Row("tomb_raider", "Tomb Raider", Special, "biped", 2, 0.75, 1.4, None,
				"If it reaches the Core it makes off with some of your gold.",
				"Has never once closed a sarcophagus behind it.",
				gold: 1.4, weak: "Dark", does: "steal times=15");
			Row("sand_golem", "Sand Golem", Elite, "golem", 1, 0.75, 0.8, Earth,
				"Falls into a heap, then stands up again at half health. Once.",
				"You can't knock down a dune. You can only move it.",
				armour: 45, weak: "Water Ice", resists: "Fire Earth", does: "revive health=0.5 seconds=2");
			Row("sunken_pharaoh", "Sunken Pharaoh", Boss, "biped", 9, 0.95, 0.65, Gold,
				"Raises mummies as he goes. At half health he shuts himself in his coffin, almost untouchable, and comes out with a guard.",
				"He took it all with him. He'd like the rest.",
				armour: 40, magic: 60, weak: "Light Water", resists: "Dark Earth",
				does: "pharaoh every=6 most=5 who=mummy health=0.03 coffin=0.5 seconds=3 shut=0.8 guard=4");
		}

		static void Hive()
		{
			zone = "hive";
			Row("worker_ant", "Worker Ant", Common, "insect", 0, 0.5, 1.3, None,
				"Weak alone. Never alone.",
				"Union rules: no breaks, no quarter.",
				weak: "Fire", resists: "Earth");
			Row("buzz_fly", "Buzz Fly", Common, "flyer", 2, 0.55, 1.4, None,
				"Zigzags through the air, so some hits miss.",
				"The most irritating thing in the known world, by its own reckoning.",
				flying: true, dodge: 0.15, weak: "Electric Poison", does: "zigzag width=0.7 seconds=1.4");
			Row("stag_beetle", "Stag Beetle", Common, "insect", 1, 0.8, 0.75, Metal,
				"Slow, under a shell that turns most plain hits aside. Magic goes through.",
				"Polishes its antlers every morning. There's a queue for the leaf.",
				armour: 180, weak: "Electric Metal", resists: "Earth");
			Row("glow_moth", "Glow Moth", Common, "flyer", 3, 0.7, 1.1, Light,
				"Flies, and its light keeps healing everyone near it.",
				"Drawn to flame. Has opinions about which.",
				flying: true, weak: "Dark Fire", resists: "Light", does: "mend radius=2 share=0.03");
			Row("spitter_mantis", "Spitter Mantis", Common, "insect", 0, 0.9, 1.1, Poison,
				"Every few seconds it spits at the gem that hit it last, which slows that gem down.",
				"Says grace before every meal. The meal rarely joins in.",
				weak: "Fire", resists: "Poison Nature", does: "spit every=3 slow=0.25 seconds=2");
			Row("bombardier_bug", "Bombardier Bug", Special, "insect", 4, 0.8, 1.05, Fire,
				"Explodes into a handful of ants.",
				"Contents under pressure. Contents are ants.",
				weak: "Water Ice", resists: "Fire", does: "hatch who=worker_ant count=4 health=0.14 size=0.8");
			Row("royal_centipede", "Royal Centipede", Special, "serpent", 2, 1.7, 0.95, Poison,
				"Long and tough, in five segments. No single hit takes more than one, so big hits are wasted on it.",
				"Shoe day is the social event of the year.",
				attack: 1.3, gold: 1.4, weak: "Fire Metal", resists: "Poison", does: "segments count=5");
			Row("hive_guard", "Hive Guard", Elite, "insect", 1, 0.95, 0.85, Metal,
				"Every few seconds it gives everyone around it a shield.",
				"Checks everybody's papers. Eats the papers.",
				armour: 50, weak: "Electric", resists: "Nature", does: "bless every=6 radius=2.6 share=0.2 count=12");
			Row("hive_queen", "Hive Queen", Boss, "insect", 9, 1.0, 0.6, Poison,
				"Lays eggs all the way, and each hatches an ant. Badly hurt she takes wing, straight over rocks and walls.",
				"Mother of thousands, and remembers none of their birthdays.",
				armour: 50, magic: 20, weak: "Fire Electric", resists: "Poison Nature",
				does: "queen every=2.2 most=14 who=worker_ant health=0.02 hatch=1.2 wings=0.35 keep=0 factor=1.7 pause=1.2");
		}
	}
}
