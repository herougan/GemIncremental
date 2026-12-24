# Power budget: where each doubling comes from

Late on, enemies gain **2x health every 10 rounds**. So the player's board has to gain 2x every 10 rounds too, or the year stops. This is who pays for it, and what to turn when it's off.

Everything is counted in **doublings** (log2 of board damage), because sources multiply: 3 doublings from the Foundry and 2 from gem levels make 5, which is 32x. A new game's board (four tier-1 gems at level 1) is 0.

## The budget
What each source has given in total by that day, with the player on the GDD's target round:

| | Day 1 | Day 7 | Day 30 | Day 90 | Day 180 | Day 365 |
|---|---|---|---|---|---|---|
| Round | 40 | 120 | 270 | 490 | 730 | 1100 |
| Gem level | 2.2 | 5.6 | 10.0 | 16.4 | 23.2 | 33.8 |
| Gem tier | 0.3 | 1.5 | 2.9 | 4.3 | 5.2 | 6.3 |
| Board slots | 0.6 | 1.0 | 1.3 | 1.6 | 1.8 | 2.0 |
| Foundry | 1.2 | 2.6 | 5.1 | 10.7 | 18.0 | 30.1 |
| Attunement Altar | 1.0 | 2.0 | 2.9 | 7.8 | 12.1 | 17.5 |
| Architect, slots aside | 0.0 | 0.1 | 0.1 | 0.2 | 0.3 | 0.5 |
| Gem Cutter | 0.1 | 1.1 | 1.4 | 2.1 | 2.3 | 3.9 |
| Runes | 0.0 | 0.2 | 1.3 | 2.7 | 3.5 | 4.9 |
| Research Lab | 0.0 | 0.5 | 1.9 | 3.3 | 6.1 | 10.0 |
| Core Sanctum | 0.0 | 0.0 | 0.0 | 0.1 | 0.4 | 1.6 |
| **Together** | **5.4** | **14.7** | **26.9** | **49.1** | **73.0** | **110.5** |
| Needed | 5.8 | 12.5 | 27.5 | 49.5 | 73.5 | 110.5 |

The Treasury isn't in the sum: it makes Gold, worth 0.8 doublings of income on day 1 and 4.4 by day 365, and the Gold becomes the rows above.

## What each source adds per 10 rounds
In the stretch leading up to each day. This is the number to watch: late on it has to come to 1.

| | To day 1 | To day 30 | To day 90 | To day 180 | To day 365 |
|---|---|---|---|---|---|
| Gem level | 0.55 | 0.28 | 0.29 | 0.29 | 0.29 |
| Gem tier | 0.08 | 0.09 | 0.06 | 0.04 | 0.03 |
| Board slots | 0.15 | 0.02 | 0.01 | 0.00 | 0.00 |
| Foundry | 0.29 | 0.21 | 0.23 | 0.26 | 0.34 |
| Attunement Altar | 0.25 | 0.06 | 0.22 | 0.23 | 0.16 |
| Gem Cutter | 0.02 | 0.01 | 0.00 | 0.01 | 0.02 |
| Runes | 0.00 | 0.06 | 0.09 | 0.05 | 0.07 |
| Research Lab | 0.00 | 0.08 | 0.06 | 0.06 | 0.15 |
| Architect and Sanctum | 0.00 | 0.00 | 0.01 | 0.02 | 0.03 |
| **Together** | **1.35** | **0.79** | **0.98** | **0.95** | **1.07** |
| Enemy health | 1.44 | 1.00 | 1.00 | 1.00 | 1.00 |

## Why it's shaped like this
- **Only Gold can carry the late game.** Gold grows 1.9x per 10 rounds; Dust and Prisms climb steadily. So the uncapped Gold rows have milestones that multiply (that part keeps pace for ever) on top of plain steps (that part carries the first weeks and then fades). Dust and Prism rows give a one-off lift that wears off, which is fine: each new one is the next event.
- **The Gold rows together must stay under one doubling of power per doubling of Gold.** Above that, power pays for itself and the year collapses into weeks. With the first constants (gem level cost x1.16) the model reached round 1,500 in a month. A row's share is `ln(jump) / (every * ln(cost growth))`; a gem level's is `ln(1.10) / ln(GemLevelCostGrowth)`, now 0.31.
- **Later nodes bend the curve up.** Masterwork (round 240), Harmony (290) and Perfection (580) open just as enemy health turns purely exponential. Moving one of them by 50 rounds shows for months.
- **Something new keeps opening.** On this model the longest wait for a node, zone, slot or tier is 18 days, and from month three on about ten waits are longer than the 10 days the GDD asks for. New gem types, trophies and achievements from other areas have to fill those.

## What the model says about players
From `ForgesYearTest`, buying from the real tables:

| | Day 1 | 7 | 30 | 90 | 180 | 270 | 365 | Round 1,100 |
|---|---|---|---|---|---|---|---|---|
| Target | 40 | 120 | 270 | 490 | 730 | 920 | 1100 | day 365 |
| Average, 40 min a day | 18 | 163 | 283 | 477 | 685 | 881 | 1063 | day 390 |
| Dedicated, 3 h a day | | | | | | | | day 300 |
| Light, 10 min a day | | | | | | | | day 480 |

Off target, and known: day 1 is slow (18, not 40) and days 3 to 14 run up to a third ahead. Both hang on how fast the first fusions come, which the model only assumes.

## What it assumes
It is a paper model. A fight is one comparison of board power with enemy health: no walking, range, armour, weaknesses, leaks or bosses. It also assumes:
- 45 common kills' worth of Gold a round (`KillsPerRound`), 70 seconds a round, 2x from round 10 and 3x from round 30.
- Dust from `Balance.Forges.cs`: an elite is worth `1 + g/25`, a captain 5 elites, a boss 15.
- About 550 Prisms over the year: 1 a stage, 5 a zone, the rest from quests, streaks and achievements.
- Average tier on the board: 1.5 on day 1, 3.6 on day 30, 4.8 on day 90, 6.5 on day 365.
- A quarter of all money spent badly or on the Core. Half the board in one element, the rest in two.
- The board needs half a doubling more than `HealthScale` says. Real fights will move this; if they do, everything shifts by the same amount.

## Tuning it
Run the model after any change (about 10 seconds):
```
Headless/run.sh ForgesYearTest path     # holds the player on target, prints power less need by day: the quickest guide
Headless/run.sh ForgesYearTest days     # lets them run free
Headless/run.sh ForgesYearTest news     # what opens on which day
Headless/run.sh ForgesYearTest days 90  # 90 minutes a session, two sessions a day
```
Small changes grow: half a doubling too much on the `path` view ends up two to three times that when running free.

| If | Turn |
|---|---|
| The whole year is fast or slow | `Balance.GemLevelCostGrowth` (0.01 moves day 365 by 80 to 90 rounds) |
| Only the first two weeks | The first step of Foundry `attack` and the element rows (`0.05`), and `GemLevelBaseCost` |
| Months 2 to 5 | Masterwork and Harmony: the round they open, then the jump (`1.4`) |
| The last months | Perfection's jump, then Grand Theory in the Research Lab |
| One forge feels pointless | Its `Curve` steps. Making a row half as strong again adds less than 0.6 of a doubling, whatever its level |
| Playing more should count for more | `lucky_kills`, `mint`, `stage_purse`, `flawless`: they pay only while playing |

Prices of later nodes are written as so many rounds of income, or elites' worth of Dust, at the round they open (`Price.Rounds`, `Price.Elites`), so moving an unlock moves its price with it.

## Caps
Attack speed counts in full to 2x a gem's own and never passes 4x or 12 shots a second; range counts in full to 1.4x and never passes 2x or 8 tiles; crit chance stops at 100%. They sit in `StatCaps.cs` and apply after every bonus from anywhere, auras included.
