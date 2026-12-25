# Gem Incremental TD: game design

The owner's brief (25 Dec 2026), then the decisions that make it buildable. Lines marked **(owner)** are his words or a direct reading of them; everything else is a decision an agent may refine, not contradict.

## The game in one paragraph
Gems are turrets. You own a growing collection, set a few of them on a map, and rounds of monsters walk at your Core gem. Rounds run by themselves; you fuse gems, level them, feed eight forges, lay rocks to bend the path, and push a little further each day. It never ends, but there are twelve zones, and an average player who shows up daily reaches the twelfth after about a year.

## Owner's requirements
- At least 6 forge systems from the start that improve towers. (We ship 8.)
- At least 100 tower types, 5 basic, the rest by fusion. (We ship 117: 105 on the fusion ladder, 12 zone trophies.)
- One new gem every real day; more from achievements and quests.
- Rocks can be put down to block paths, but there must always be a path.
- Enemies get stronger and stronger. Late on the exponential dominates: **2x health and 1.1x attack every 10 rounds**.
- The player can freeze the game at any time and move everything around.
- Storage for spare turrets. The number you can place is very low and is opened by progression. One key upgrade system raises it.
- Player-wide upgrades (all ice damage up), tower-generic upgrades (all towers +1% attack speed), and tower-specific upgrades (levelling one tower).
- At least 100 enemy types. (108, plus affixes.)
- 3D art made in Blender, music, 2D splash art, UI built on sound UI principles.
- Balanced economy: an average player playing consistently takes **1 year** to reach the last content.

## Time and structure
- **Wave**: one group. **Round** = 5 waves (his note "rounds don't stop until the 5th"); wave 5 is the elite wave. **Stage** = 10 rounds; round 10 ends in the zone boss (stage 10) or an elite captain. **Zone** = 10 stages = 100 rounds. 12 zones = 1,200 rounds, then World 2 repeats them, harder.
- `g` = global round index, 0-based: `World*1200 + zone*100 + stage*10 + round`.
- One round takes about 60 to 80 s at 1x. Speeds: 1x, 2x, 3x (2x and 3x unlock early).
- **Losing**: the Core breaks, you keep everything (gems, placement, gold) and drop back to the start of the current stage. **Farm** toggle: repeat the best cleared stage instead of pushing. This is what makes it idle.
- **Offline**: earns gold (and a trickle of dust) from the best farm rate, at 50% efficiency, capped at 8 h. Treasury raises both.
- **Freeze**: any time, no limit. Moving, storing, placing, fusing, rocks and shopping all work frozen.

## Enemy scaling (`Balance.cs`)
- Health: `H0 * (1 + 0.15 g + 0.01 g^2 + (2^(g/10) - 1))`. The polynomial leads early; past about g = 60 the exponential does, and growth tends to exactly 2x per 10 rounds.
- Attack: `1.1^(g/10)` on the same idea with a small linear part. Attack is what a leaking enemy takes from the Core.

## The year
Average player: every day, two sessions of about 20 minutes, collects offline earnings, makes sensible but not perfect choices. Target furthest round by day:

| Day | 1 | 3 | 7 | 14 | 30 | 60 | 90 | 180 | 270 | 365 |
|---|---|---|---|---|---|---|---|---|---|---|
| g | 40 | 75 | 120 | 175 | 270 | 390 | 490 | 730 | 920 | 1100 |

g = 1100 is the first round of zone 12, The Last Fire: the latest content. Tolerance: plus or minus 10% from day 7 on. A dedicated player (3 h a day) should arrive in 7 to 9 months, never in weeks; a light player (10 min a day) in 15 to 20 months. No stretch longer than 10 days without a new gem tier, forge node, zone, slot or feature.

## Currencies (three, no more)
- **Gold**: kills, offline. Spent on gem levels and Foundry-type nodes. Grows astronomically (`ddouble`).
- **Dust**: bosses, elites, scrapping spare gems, some quests. Spent on deeper forges, runes and research.
- **Prisms**: scarce, countable by hand. First clears, achievements, weekly quests, streaks. Spent on the Architect (slots, storage, rocks). Never sold for real money in this design.

## Gems
- Five basics: Ruby (Fire), Sapphire (Ice), Emerald (Nature), Topaz (Electric), Amethyst (Dark). Tiers 1 to 7. Each tier is about 2.2x the last at equal level, plus something new to do.
- A gem is an owned object: it has a level, a rune loadout and a place (board or storage). It survives losing.
- Fusing consumes its ingredients (board or storage, any mix), lands where the player chooses and keeps the highest ingredient's level less a small loss, or better.
- Sources: the daily gem, a pick-1-of-3 after each stage clear (the Mulligan), quests, achievements, zone trophies.
- The daily gem prefers a type the player has never owned, at a tier near what they can fuse. A trophy gem comes from first-clearing its zone.
- Identity over numbers: elements differ in job. Fire burns and splashes, Ice slows and freezes, Nature poisons and controls, Electric chains and shoots fast, Dark executes and curses, Light buffs neighbours, Earth stuns, Metal breaks armour, Water knocks back, Gold earns.

## The eight forges
All open from the first day, each with its cheapest node affordable in the first session.
1. **Foundry** (tower-generic, Gold): all towers: attack, attack speed (+1% a level), crit, range.
2. **Attunement Altar** (player-wide by element, Gold then Dust): all Fire damage, all Ice damage, and so on.
3. **Architect's Table** (the key system, Prisms): board slots, storage, rocks, Core health, extra mulligan choice. Steep and memorable: each slot is an event. Start: 4 slots, 12 storage, 3 rocks. End of year: about 20 slots.
4. **Gem Cutter** (tower-specific by type, Dust): mastery of one gem type, which every copy enjoys; milestones unlock that type's extra skill.
5. **Treasury** (Gold and Dust): gold gain, offline rate and cap, boss dust.
6. **Runeforge** (crafting, Dust): forge, reroll and socket runes with random affixes into a gem.
7. **Research Lab** (real time, Dust): a queue of projects that take minutes at first and days later. The strongest pacing lever.
8. **Core Sanctum** (Gold and Dust): Core health, regeneration, a thorn pulse, a second chance.

A passive system beside them: **Compendium** (kill counts give damage against that enemy and its zone). Each zone boss also leaves a **trophy gem**, twelve in all, which twelve fusions can use in place of their usual ingredients.

## Map
- One hand-made map per zone (about 16 x 12), fields wide enough that rocks matter, one or two sources. Towers go on Buildable tiles. Rocks go on Floor tiles.
- A rock is refused if any source would lose its last route, or if a living walker would be sealed in, or on an occupied tile. Placing one re-routes living walkers from where they stand. Flyers ignore rocks and walls and fly straight.

## Tone and look
Warm, tactile, toy-like 3D: chunky low-poly gems with bright bevels on small plinths, readable at phone size; each zone has its own palette and light. Everything is original: no existing characters, logos or tunes.

## Non-goals for now
Real-money shop, ads, accounts, multiplayer, prestige resets.

## Expedition, the rogue-lite

A second mode, opened from the menu once round 10 of the main game is cleared. It uses the same gems, enemies, maps and fusions, and shares nothing that is owned.

**A run** is three acts, each in a zone drawn at random from four, with one map to an act. An act is nine rooms: a branching route of fights, elites, shops and curious places, a chest half way, a camp before the boss. The Core has 20 health and doesn't mend by itself. When it breaks the run is over. About half an hour with the picking, some ten minutes of it fighting at 1x.

**What makes runs differ:** the satchel (three gems and a relic), the zones, the gem picked after each fight (one of three), and 40 relics, most of which reward a way of building: gems side by side or alone, one element or many, twins, tier 1 only, rocks, the last tiles before the Core.

**What lasts:** echoes, earned by every room whether the run is won or not. The Hall sells eight upgrades for them. Winning opens the next of ten heats, each tougher and better paid.

**Kept apart on purpose:** nothing flows to the main game. If it did, a year's pacing would hang on how often someone plays this. The main game counts the time as time away and pays its idle earnings.

**Difficulty**, held by `ExpeditionBalanceTest`: a sensible bot wins about a third of its first runs and four in five with everything in the Hall; one that picks at random wins about one in ten.
