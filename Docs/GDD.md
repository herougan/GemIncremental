# Gem Incremental TD: game design

The owner's brief (25 Dec 2026), then the decisions that make it buildable. Lines marked **(owner)** are his words or a direct reading of them; everything else is a decision an agent may refine, not contradict.

## The game in one paragraph
Gems are turrets. You own a growing collection, set a few of them on a map, and rounds of monsters walk at your Core gem. Rounds run by themselves; you fuse gems, level them, feed thirteen forges, lay rocks to bend the path, and push a little further each day. It never ends: stages run on into each other, and after the twelfth biome the first comes round again, tougher. An average player who shows up daily sees the last new biome after about a year.

## Owner's requirements
- At least 6 forge systems from the start that improve towers. (We ship 13, opening one at a time.)
- At least 256 tower types: 5 basic ones to start with, growing to 8, the rest by fusion, up to tier 7. (We ship 256, 12 of them zone trophies.)
- At least 8 upgrade mechanics that unlock at vastly different times: 2.5 minutes, 15 minutes, 2 hours, 4 days, 2 weeks, 2 months, 6 months, a year. **(owner, 31 Dec 2026)**
- Combinations a player can hold in their head: three poison gems together make a poison cloud. **(owner, 31 Dec 2026)**
- One new gem every real day; more from achievements and quests.
- Rocks can be put down to block paths, but there must always be a path.
- Enemies get stronger and stronger. Late on the exponential dominates: **2x health and 1.1x attack every 10 rounds**.
- The player can freeze the game at any time and move everything around.
- Storage for spare turrets. The number you can place is very low and is opened by progression. One key upgrade system raises it.
- Player-wide upgrades (all ice damage up), tower-generic upgrades (all towers +1% attack speed), and tower-specific upgrades (levelling one tower).
- At least 100 enemy types. (108, plus affixes.)
- 3D art made in Blender, music, 2D splash art, UI built on sound UI principles.
- For phones and PC, later the Nintendo Switch with two Joy-Cons.
- Systems in the manner of CIFI: loops that count something other than time or stages, and systems that run on those loops. Stats climb to the e100s.
- A stage doesn't end the run, it rolls into the next. Dying costs ten stages. Coming back pays for the time away.
- The map grows very slowly, faster only in rounds 0 to 200.
- Small maps beside the big one, whose leaks enter it at a place of their own; roads only flyers take; points that help enemies and can't be blocked; points enemies seek out.
- Balanced economy: an average player playing consistently takes **1 year** to reach the last content.

## Time and structure
- **(owner)** 20 **waves** are a **round**, 20 rounds a **stage**, 20 stages a **biome** ("zone" in the code), 5 biomes a **world**. The last round of a stage has a captain, the last of a biome its boss.
- There are 12 biomes: 4,800 rounds, a **lap**. Then the first comes round again, harder.
- `g` = global round index, 0-based. Nearly every formula takes it.
- One round takes about two minutes at 1x. Speeds: 1x, 2x, 3x (2x and 3x unlock early).
- **Losing (owner)**: the Core breaks and you drop ten stages. You keep everything else. Rounds well behind your best are then swept, a second each, for their Gold alone, so you're back near the wall in a few minutes. **Farm** toggle: repeat a cleared stage instead of pushing.
- **Offline**: earns gold (and a trickle of dust) from the best farm rate, at 50% efficiency, capped at 8 h. Treasury raises both.
- **Freeze**: any time, no limit. Moving, storing, placing, fusing, rocks and shopping all work frozen.

## Enemy scaling (`Balance.cs`)
- Health: `H0 * (0.15 g + 0.01 g^2 + 2^(g/10) * early)`, where `early` climbs from 1 to `EarlyRise` over the first thousand rounds or so, and there's a second climb around round 1,000 (`MidRise`). The polynomial leads early; past about g = 60 the exponential does, and from about round 1,400 growth is exactly 2x per 10 rounds.
- Attack: `1.1^(g/10)` on the same idea with a small linear part. Attack is what a leaking enemy takes from the Core.

## The year
Average player: every day, two sessions of about 20 minutes, collects offline earnings, makes sensible but not perfect choices. Target furthest round by day:

| Day | 1 | 3 | 7 | 14 | 30 | 60 | 90 | 180 | 270 | 365 |
|---|---|---|---|---|---|---|---|---|---|---|
| g | 40 | 75 | 130 | 220 | 430 | 850 | 1270 | 2500 | 3700 | 4500 |

g = 4400 is the first round of biome 12, The Last Fire: the latest content. Tolerance: plus or minus 10% from day 7 on. A dedicated player (3 h a day) should arrive in 7 to 9 months, never in weeks; a light player (10 min a day) in 15 to 20 months. No stretch longer than 10 days without a new gem tier, forge node, zone, slot or feature.

## Currencies (three, and what the machines make)
- **Gold**: kills, offline. Spent on gem levels and Foundry-type nodes. Grows astronomically (`ddouble`).
- **Dust**: bosses, elites, scrapping spare gems, some quests. Spent on deeper forges, runes and research.
- **Prisms**: scarce, countable by hand. First clears, achievements, weekly quests, streaks. Spent on the Architect (slots, storage, rocks). Never sold for real money in this design.
- **Crystals, Miles, Sparks, Stars**: made by the Machine Hall and spent only there, so the bar at the top keeps to three.
- **Valor, Essence, Light**: from the champion, the Crucible and the New Dawn, each spent where it comes from.

## Gems
- Five basics: Ruby (Fire), Sapphire (Ice), Emerald (Nature and Poison), Topaz (Electric), Amethyst (Dark). Three more join later: Flint (Earth) from round 100, Pearl (Water) from 300 and Quartz (Light) from 900. The gems that need them open with them. Tiers 1 to 7. Each tier is about 2.2x the last at equal level, plus something new to do.
- A gem is an owned object: it has a level, a rune loadout and a place (board or storage). It survives losing.
- Fusing consumes its ingredients (board or storage, any mix), lands where the player chooses and keeps the highest ingredient's level less a small loss, or better.
- Sources: the daily gem, a pick-1-of-3 after each stage clear and at rounds 5, 10, 15 and 30 (the Mulligan), quests, achievements, zone trophies.
- The daily gem prefers a type the player has never owned, at a tier near what they can fuse. A trophy gem comes from first-clearing its zone.
- Identity over numbers: elements differ in job. Fire burns and splashes, Ice slows and freezes, Nature poisons and controls, Electric chains and shoots fast, Dark executes and curses, Light buffs neighbours, Earth stuns, Metal breaks armour, Water knocks back, Gold earns.

## Gem teams
Three gems of one element that touch, corners too, are a **team** with a name and an effect of its own; six of them double it. A gem of two elements counts for both. What a gem would join is shown while it's being dragged, before it's put down. The table is `TeamTable.cs`: Bonfire, Miasma (three poison gems make a cloud), Cold Snap, Undertow, Bedrock, Eclipse, Treasury, Overgrowth, Live Wire, Halo and Phalanx.

## The thirteen forges
They open one at a time, by the furthest round (`Balance.ForgeOpens`). Whatever opens next is always named, with when.

| Forge | From round | An average player gets there after about |
|---|---|---|
| Foundry | 2 | 2.5 minutes |
| Treasury | 6 | 8 minutes |
| Core Sanctum | 10 | 12 minutes |
| Attunement Altar | 14 | 15 minutes |
| Architect's Table | 22 | 21 minutes |
| Research Lab | 45 | 35 minutes |
| Gem Cutter | 104 | 2 hours |
| Machine Hall | 140 | 4 days |
| Runeforge | 230 | 2 weeks |
| Hall of Champions | 420 | 1 month |
| Star Chart | 920 | 2 months |
| Crucible | 2,440 | 6 months |
| New Dawn | 4,600 | 1 year |

1. **Foundry** (tower-generic, Gold): all towers: attack, attack speed (+1% a level), crit, range.
2. **Attunement Altar** (player-wide by element, Gold then Dust): all Fire damage, all Ice damage, and so on.
3. **Architect's Table** (the key system, Prisms): board slots, storage, rocks, Core health, extra mulligan choice. Steep and memorable: each slot is an event. Start: 4 slots, 12 storage, 3 rocks. End of year: about 20 slots.
4. **Gem Cutter** (tower-specific by type, Dust): mastery of one gem type, which every copy enjoys; milestones unlock that type's extra skill.
5. **Treasury** (Gold and Dust): gold gain, offline rate and cap, boss dust.
6. **Runeforge** (crafting, Dust): forge, reroll and socket runes with random affixes into a gem.
7. **Research Lab** (real time, Dust): a queue of projects that take minutes at first and days later. The strongest pacing lever.
8. **Core Sanctum** (Gold and Dust): Core health, regeneration, a thorn pulse, a second chance.
9. **Machine Hall** (its own currencies, Gold and Dust): machines that each count something and go round when the count is full. Each is sped up in its own way.
10. **Hall of Champions** (Valor): one named gem learns from every enemy that falls in its reach; an elite counts for ten, a boss for a hundred. Each level makes it stronger and gives a Valor for talents: a fighter, or one who lifts the others. The levels go with the title, so naming another or fusing it loses nothing, and all Valor can be taken back.
11. **Star Chart** (Dust and Prisms): every kind of gem ever found is a star, and an element's stars make all its gems stronger. One constellation, later up to three, can be followed and counts double.
12. **Crucible** (Essence): melts stored gems of tier 4 and up, three times the Essence for each tier. It makes one element stronger for good, or every team.
13. **New Dawn** (Light): start over by choice. Gold, gem levels and what Gold bought are left behind, everything else comes along, and it pays Light, which nothing else does.

| Machine | From round | Counts | A loop gives |
|---|---|---|---|
| Slime Crushinator | 140 | 10,000 kills | A turn of the Press |
| Crystal Press | 148 | 3 Crushinator loops | Crystals |
| Wayfarer's Wheel | 160 | 25,000 tiles walked by enemies | Miles |
| Apprentice's Bench | 180 | 100 upgrades bought | Sparks |
| Moon Dial | 200 | 60 real minutes, played or not; a minute of play counts as 6, for up to 4 hours a day | A little attack on every gem for good, more for each biome behind you, and a turn of each machine above |
| Orrery | 600 | 500 loops of any machine | Stars |
| Echo Bell | 1,500 | 4,000 critical hits | Sends one other machine round, as often as half a minute of play does |
| Music Box | 2,200 | 120 notes; a round nobody gets through plays as many as the clean rounds in a row, up to 20 | All machines yield 15% more each time its loops double |
| Loom | 3,200 | 250 threads; every kind of gem that lands a hit in a round spins one | A gem fit for your rounds |

Each machine takes **one part out of three**, and each part rewards another way to play. The sheet shows what each would be worth right now. Swapping is free but empties the machine.

| Machine | Parts |
|---|---|
| Crushinator | Kills near the way in count double; kills near the Core three times; elites and bosses 2.5 times |
| Press | More crystals per different element on the board; per gem of the commonest element; per gem in storage |
| Wheel | Faster per rock laid; faster per rock left unlaid; tiles flown count four times |
| Bench | Gem levels teach double and forges half; the other way round; each fusion is a fifth of a loop |
| Dial | Played minutes count 10% more; minutes away 5% more; drives the other machines twice |
| Orrery | Crushinator and Press loops count double; Wheel, Bench and Dial loops three times; more stars per kind of gem discovered |
| Echo Bell | Its rope: to the Crushinator, the Wheel or the Bench |
| Music Box | A run counts for more up to 40 rounds; a leak halves the run and doesn't end it; a stage's last round counts three times |
| Loom | A thread per element as well; two threads for tier 6 and up; weaves Dust and no gems |

The Dial is what makes the year a year: its bonus compounds by the hour, so it carries steady progress for someone who comes daily. Playing turns it faster, so three hours a day move the whole year along, but only for so many minutes a day (they come back by the clock), so never leaving is worth little more.

A passive system beside them: **Compendium** (kill counts give damage against that enemy and its zone). Each zone boss also leaves a **trophy gem**, twelve in all, which twelve fusions can use in place of their usual ingredients.

## Errands
From round 300, gems in storage can be sent off for **hours of real time**: the one system whose clock the player picks. Three errands ask each day; up to three gems go on each. One can be out at a time, then two (round 900), three (2,300) and four (3,700).

| Errand | Takes | Brings | From round |
|---|---|---|---|
| Berry Picking | 1 h | A little Dust | 300 |
| The Old Quarry | 4 h | Dust | 300 |
| Lost Luggage | 8 h | Gold | 300 |
| Loose Screws | 8 h | What the machine furthest behind makes | 600 |
| A Gem Alone | 20 h, every four days | A gem that fits | 300 |
| To the Summit | 3 days, every two weeks | Prisms | 1,800 |
| The Far Shore | 5 days, every two weeks | A gem a tier above | 3,600 |

- Each gem adds 10% per tier to the pay, and counts double if it has the element that's asked for.
- Finishing errands makes all of them pay a little more, for good (after 10, 30, 60, 100 and so on).
- A gem that's out isn't offered for fusing. Placing it brings it home early; nothing is ever lost.
- What it adds up to over a year is in `Docs/balance/reward-budget.md`: about a quarter of the Dust.

## Map
- Hand-made maps for each biome, fields wide enough that rocks matter, one or two sources. Each starts small and opens row by row as the furthest round rises, fastest up to round 200.
- **Honeypot** (from round 100): every walker goes there first and lingers, so the player can build around it.
- **Stones** (from rounds 240, 800 and 2,000) hurry, shield or mend whoever steps on them. Nothing can be built on them.
- **The places next door**: beside each biome's second map lies a small one, about a fifth of its size. A quarter of a wave comes through it, and what gets through enters the big map by a gate. There are five, met one after another over the year. Each has its own rule while it's there, levels earned by who falls in it (each level gives something everywhere, for good), and three goals: one of its own, ten rounds with nobody through the gate, and level 5.

| Place | First met at round | Rule | Each level gives | Its own goal |
|---|---|---|---|---|
| The Paper Garden | 201 | Whoever falls there pays half as much Gold again | 10% Gold from kills | Four rocks lying there |
| The Night Market | 1,001 | Whoever falls there drops a little Dust | 10% Dust from elites and bosses | Ten elites or bosses |
| The Hothouse | 1,401 | Gems there hit half as hard again | 15% attack | Five gems there at once |
| The Clockworks | 1,801 | Whoever falls there counts three times for the Machine Hall | 5% from every machine | 300 fallen in one stage |
| The Observatory | 2,601 | Gems there reach 30% further | 10% critical damage | Thirty flyers |

  Automatic placement leaves them alone, since a gem there is one less on the big map. While none stands there, the left column offers to send the second strongest.
- Towers go on Buildable tiles. Rocks go on Floor tiles.
- A rock is refused if any source would lose its last route, or if a living walker would be sealed in, or on an occupied tile. Placing one re-routes living walkers from where they stand. Flyers ignore rocks and walls and keep to their own roads through the air.

## Controls
Touch, mouse and keyboard, or a controller: a cursor moves over the tiles, and on sheets from button to button. A confirms, B goes back, X picks a gem up, Y lays rocks, L and R turn pages, ZL freezes, ZR changes speed. On Nintendo controllers the letters are where Nintendo puts them.

## Tone and look
Warm, tactile, toy-like 3D: chunky low-poly gems with bright bevels on small plinths, readable at phone size; each zone has its own palette and light. Everything is original: no existing characters, logos or tunes.

## Non-goals for now
Real-money shop, ads, accounts, multiplayer, prestige resets.

## Expedition, the rogue-lite

A second mode, opened from the menu once round 10 of the main game is cleared. It uses the same gems, enemies, maps and fusions, and shares nothing that is owned.

**A run** is three acts, each in a zone drawn from four, with one map to an act. An act is nine rooms: a branching route of fights, elites, shops and curious places, a chest half way, a camp before the boss. The Core has 20 health and hardly mends. When it breaks the run is over. About half an hour with the picking, some eleven minutes of it fighting at 1x. After a win the road goes on, act after act and steeper each time, for the score; the win is safe by then.

**A word is a run.** Type one and the route, fights, shops and what the rooms hold are the same for everyone who types it. Winning earns the word. An earned word can be worn (one at first, five at the most), and what it gives can be read off it: the first letter says which element, the length says crits, attack, speed or reach, and the heat it was won at says bronze, silver or gold. There's a word of the day, with echoes for playing it. A result can be copied to send to someone.

**What makes runs differ:** the traveller (eight, each with three gems, a relic and a trait), the zones, the gem picked after each fight, gem teams, and
- 83 relics, most of which reward a way of building: gems side by side or alone, one element or many, twins, tier 1 only, rocks, an empty slot, a hurt Core. A rare one is certain within three offers, and the card says so.
- Cuts: a big lasting change to one gem, which a fusion passes on. After every boss, or at a camp.
- Flasks: one use each, whenever the player likes. The only thing done in a fight rather than built before it.
- Omens: something odd about a fight, shown on the route. Most make it harder and pay for it.
- Dares: something to manage in a fight for a little more dust. Failing one costs nothing.
- 19 curious places, each a small bargain with a way past that costs nothing.

**What lasts:** echoes, earned by every room whether the run is won or not. The Hall sells twelve upgrades for them. Winning opens the next of fifteen heats, each tougher and better paid. 28 feats pay echoes once, and bring in three of the travellers and some of the relics. A log keeps the last thirty runs.

**Kept apart on purpose:** nothing flows to the main game, words included. If it did, a year's pacing would hang on how often someone plays this. The main game counts the time as time away and pays its idle earnings.

**Difficulty**, held by `ExpeditionBalanceTest`: a sensible bot wins about one in five of its first runs, over four in five with everything in the Hall, and half of those at heat 5; one that picks at random hardly ever wins.
