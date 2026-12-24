using static TowerDefence.Stats.ElementType;

namespace GemTD
{
	public static partial class EnemyLibrary
	{
		static void Security()
		{
			zone = "security";
			Row("guard_dog", "Guard Dog", Common, "quadruped", 0, 0.6, 1.95, None,
				"First out of the gate, and quick about it.",
				"Employee of the month, eleven months running. The twelfth was the cat.",
				weak: "Ice Poison");
			Row("security_guard", "Security Guard", Common, "biped", 0, 1.0, 1.3, None,
				"No tricks, just discipline and a good pair of boots.",
				"One day from retirement. Every day.",
				armour: 20, weak: "Electric Poison", resists: "Metal");
			Row("riot_shield", "Riot Shield", Common, "biped", 1, 0.9, 1.0, Metal,
				"The shield stops seven tenths of anything from the front. Place gems so they can shoot it in the back.",
				"Please step back. No, further.",
				weak: "Electric", resists: "Metal", does: "front share=0.7");
			Row("smoke_bomber", "Smoke Bomber", Common, "biped", 2, 0.8, 1.2, None,
				"Throws smoke on the way in and again every few seconds. Nobody inside can be aimed at until it clears.",
				"There is no smoke without him.",
				weak: "Water Light", does: "smoke first=1 every=6 seconds=1.6 radius=1.8");
			Row("flash_grenadier", "Flash Grenadier", Common, "biped", 3, 0.8, 1.2, Light,
				"Blinds the nearest gem for a moment. Every third time he blinds himself.",
				"Has never seen his own best work.",
				weak: "Dark Electric", does: "shot every=5 reach=3 windup=1 seconds=1.4 backfire=3");
			Row("sniper", "Sniper", Special, "biped", 4, 0.75, 1.1, None,
				"Stops and takes aim at the nearest gem, however far. The mark shows where: move the gem and he misses.",
				"Breathes out. Squeezes. Misses lunch.",
				weak: "Dark Poison", does: "shot every=7 reach=99 windup=1.6 seconds=2 halts=1");
			Row("the_vip", "The VIP", Special, "biped", 2, 0.9, 1.1, Gold,
				"While a bodyguard is close, the bodyguard takes every hit meant for him.",
				"Do you know who he is? He's asking.",
				gold: 2.5, attack: 2, weak: "Poison Dark", resists: "Gold", does: "guarded radius=2");
			Row("apc", "APC", Elite, "vehicle", 1, 0.8, 0.95, Metal,
				"Heavily armoured. When it blows, five guards climb out.",
				"Seats twelve. Fuel economy: classified.",
				armour: 100, weak: "Electric Metal", resists: "Fire Poison", does: "hatch who=security_guard count=5 health=0.07 size=0.9");
			Row("siege_tank", "Siege Tank", Boss, "vehicle", 9, 0.95, 0.6, Metal,
				"Shells the ground under the nearest gem: whatever stands there is out for two seconds. Half way it digs in, harder to hurt and firing twice as fast, then rolls on quicker.",
				"Parking is not a problem.",
				armour: 90, magic: 20, weak: "Electric Metal", resists: "Fire Poison Earth",
				does: "siege every=6.5 windup=1.5 reach=6 radius=1.1 seconds=2 siege=0.5 dug=4 armour=60 factor=1.35");
		}

		static void Techno()
		{
			zone = "techno";
			Row("robot_walker", "Robot Walker", Common, "robot", 0, 0.85, 1.05, Metal,
				"Armoured, and so steady on its feet that nothing slows it.",
				"Takes 9,999 steps a day. It bothers it.",
				armour: 60, weak: "Electric Water", resists: "Poison", unmoved: "Slow");
			Row("scout_drone", "Scout Drone", Common, "flyer", 1, 0.6, 1.5, Metal,
				"Flies, and jinks out of the way of one hit in five.",
				"Streaming live to nobody.",
				flying: true, dodge: 0.2, weak: "Electric", resists: "Poison Earth");
			Row("nano_swarm", "Nano Swarm", Common, "floater", 2, 0.9, 1.2, Metal,
				"Leave it alone for two seconds and it rebuilds itself. Keep it under fire.",
				"Four billion strong. One vote short of a decision.",
				weak: "Fire Electric", resists: "Metal", does: "rebuild after=2 share=0.15");
			Row("saw_roller", "Saw Roller", Common, "robot", 0, 0.75, 1.5, Metal,
				"Fast. Every rock it scrapes past sharpens it up for another burst of speed.",
				"Recalled twice. Came back both times.",
				armour: 20, weak: "Water Electric", resists: "Metal", does: "grind factor=1.45 seconds=1.2");
			Row("mineral_miner", "Mineral Miner", Common, "robot", 3, 0.95, 0.9, Earth,
				"While even one is on the field, everyone else is faster and takes less damage.",
				"Digs for whatever makes the others hum.",
				armour: 40, gold: 1.3, weak: "Water Metal", resists: "Earth Poison", does: "rally factor=1.15 guard=0.12");
			Row("missile_bush", "Missile Bush", Special, "plant", 4, 0.85, 1.0, Nature,
				"Sits down, hides, and fires at the nearest gem. It can't be aimed at until it has fired.",
				"Prune with caution.",
				weak: "Fire", resists: "Nature", does: "shot every=7 reach=3.5 windup=1.8 seconds=2 halts=1 hides=1");
			Row("shield_projector", "Shield Projector", Special, "robot", 2, 0.95, 0.95, Light,
				"Everyone else under its bubble takes a third less damage.",
				"Never once been thanked.",
				armour: 20, weak: "Electric Dark", resists: "Light", does: "bubble radius=2.2 guard=0.33");
			Row("big_mech", "Big Mech", Elite, "robot", 1, 0.9, 0.8, Metal,
				"When the machine goes down, a small pilot sprints out of it.",
				"The seat adjusts. The attitude doesn't.",
				armour: 80, weak: "Electric Water", resists: "Poison Metal", does: "hatch who=big_mech count=1 health=0.12 size=0.3 factor=3");
			Row("mad_scientist", "Mad Scientist", Boss, "vehicle", 9, 0.95, 0.65, Electric,
				"Drives three machines, one after another: a plated one, one under a bubble that patches itself up, one that knocks out gems with rockets. Then he runs for it on foot.",
				"They called him mad. He had it put on the door.",
				magic: 20, weak: "Water Metal", resists: "Electric Poison",
				does: "scientist armour=90 second=0.72 guard=0.35 regen=0.006 third=0.44 every=4 reach=6 windup=1.4 seconds=1.8 himself=0.12 factor=2.4 pause=1.2");
		}

		static void FalseBeings()
		{
			zone = "false_beings";
			Row("homunculus", "Homunculus", Common, "biped", 0, 0.65, 1.15, None,
				"Comes with a copy of itself. The copy isn't quite as good.",
				"Which one signed the form?",
				weak: "Light Fire", does: "twin health=0.6 size=0.85");
			Row("amorph", "Amorph", Common, "blob", 0, 0.85, 1.05, Water,
				"Gets used to whatever hurts it most, and takes half from that element until something else does more.",
				"Undecided, at a cellular level.",
				weak: "Electric", does: "adapt every=2.5 resist=0.5");
			Row("amalgamate", "Amalgamate", Common, "blob", 1, 0.8, 0.95, Dark,
				"Takes in part of whoever falls near it, and grows.",
				"There's always room for one more.",
				weak: "Fire Light", resists: "Dark", does: "devour radius=2.2 share=0.35 most=2.5");
			Row("mirror_self", "Mirror Self", Common, "biped", 2, 0.85, 1.15, Light,
				"Takes on the element that hit it, and shrugs off more of the same. Two elements in turn get through.",
				"Copies everything but the smile.",
				weak: "Earth", does: "mirror take=0.45");
			Row("clay_double", "Clay Double", Common, "golem", 3, 1.05, 1.0, Earth,
				"Two bodies on one life: what hurts one hurts the other, and they fall together. Hitting both at once counts twice.",
				"Fired from the same kiln. Still not over it.",
				armour: 20, weak: "Water", resists: "Earth", does: "linked");
			Row("faceless", "Faceless", Special, "ghost", 2, 0.85, 1.2, Dark,
				"Easy to overlook: gems only shoot it when there's nothing else to shoot.",
				"You've met. You wouldn't recall.",
				magic: 30, weak: "Light", resists: "Dark", does: "overlooked");
			Row("stitched_angel", "Stitched Angel", Special, "flyer", 4, 0.8, 1.05, Light,
				"Flies, and sets the first monster that falls near it back on its feet.",
				"The wings are second-hand. So is the rest.",
				flying: true, weak: "Dark Fire", resists: "Light", does: "raise radius=3 health=0.5");
			Row("chimera", "Chimera", Elite, "quadruped", 1, 1.0, 0.9, Fire,
				"Three heads take turns: the first shrugs off fire, the second ice, the third nature. Its colour shows which.",
				"They can't agree on dinner either.",
				armour: 25, attack: 1.2, weak: "Light", does: "heads cycle=Fire,Ice,Nature resist=0.75");
			Row("the_first_draft", "The First Draft", Boss, "blob", 9, 1.0, 0.65, None,
				"Rewrites itself every few seconds, always in the same order: armoured, then quick, then half there so every second hit misses, then healing.",
				"Nobody was meant to see this version.",
				weak: "Light Metal",
				does: "draft every=6 armour=120 factor=1.5 regen=0.012 pause=0.8");
		}

		static void Hell()
		{
			zone = "hell";
			Row("imp", "Imp", Common, "flyer", 1, 0.6, 1.2, Fire,
				"Flies, and blinks a short way ahead every few seconds.",
				"Was never here. Did it anyway.",
				flying: true, weak: "Water Light", resists: "Fire", does: "blink every=2.8 tiles=1.6");
			Row("lava_slug", "Lava Slug", Common, "mollusc", 2, 1.1, 0.85, Fire,
				"Fire heals it. Everything else works.",
				"Leaves a trail. Do not follow it barefoot.",
				armour: 20, weak: "Water Ice", does: "drink element=Fire share=0.5 sip=0.05");
			Row("hellhound", "Hellhound", Common, "quadruped", 0, 0.75, 1.6, Fire,
				"Runs faster in a pack. One that gets in burns the Core for twice the damage.",
				"Fetches. You won't like what.",
				attack: 2, weak: "Water Ice", resists: "Fire Dark", does: "pack radius=1.6 each=0.07 most=1.35");
			Row("damned_soul", "Damned Soul", Common, "ghost", 3, 0.8, 1.15, Dark,
				"The first hit from each gem goes straight through it.",
				"Still waiting for its number to be called.",
				magic: 20, weak: "Light", resists: "Dark Fire", does: "first_hit");
			Row("brute_demon", "Brute Demon", Common, "biped", 0, 1.2, 0.9, Fire,
				"Every hit makes it angrier and faster. A few big ones are safer than many small.",
				"Counts to ten. Gets to two.",
				armour: 20, weak: "Ice Light", resists: "Fire", does: "rage each=0.05 most=0.8");
			Row("ember_witch", "Ember Witch", Special, "biped", 2, 0.85, 1.05, Fire,
				"Binds the monsters near her by blood: hurt one, and part of it heals the worst off of the others.",
				"The cauldron is mostly for the look of it.",
				magic: 40, weak: "Water Light", resists: "Fire Dark", does: "blood radius=2.6 share=0.3");
			Row("bone_serpent", "Bone Serpent", Special, "serpent", 4, 0.95, 1.05, Dark,
				"Loses three pieces of itself as it's hurt, and each piece gets up and walks.",
				"Some assembly required. Some assembly inevitable.",
				armour: 25, weak: "Light Metal", resists: "Dark Poison", does: "shed count=3 health=0.15 size=0.55");
			Row("pit_lord", "Pit Lord", Elite, "biped", 1, 1.0, 0.85, Fire,
				"The ground around him glows, then lava wells up: gems there attack slower for a while, and monsters there run.",
				"Insists on 'Lord'.",
				attack: 1.3, armour: 45, weak: "Water Ice", resists: "Fire Dark",
				does: "lava every=6 windup=1.3 radius=2.2 slow=0.3 seconds=3 factor=1.25");
			Row("archfiend", "Archfiend", Boss, "biped", 9, 0.95, 0.6, Fire,
				"As he weakens he calls a shade of every boss that came before him, one after another. Near the end he comes himself, fast, and every gem slows for a moment.",
				"Has kept a list. You're on it, near the top.",
				armour: 50, magic: 50, weak: "Water Light", resists: "Fire Dark",
				does: "archfiend shades=11 health=0.035 between=0.8 wrath=0.1 factor=1.8 slow=0.25 seconds=4 pause=1.5");
		}
	}
}
