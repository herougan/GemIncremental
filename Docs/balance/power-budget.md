# Power budget: where each doubling comes from

Enemies gain **2x health every 10 rounds** (faster until about round 900, see `Balance.EarlyRise`). The player's board has to keep up, or the year stops. This is who pays for it, and what to turn when it's off.

Everything is counted in **doublings** (log2 of board damage), because sources multiply. The numbers come from `YearTest`, which plays the real game with a bot, so they include leaks, walking, weaknesses and bosses.

## The budget
Average player, 2 x 20 minutes a day, seed 1:

| | Day 1 | Day 7 | Day 30 | Day 90 | Day 180 | Day 270 | Day 340 |
|---|---|---|---|---|---|---|---|
| Round | 46 | 162 | 402 | 1390 | 2360 | 3566 | 4501 |
| Gem level | 2.8 | 7.8 | 15.8 | 49.5 | 81.7 | 121.8 | 153.1 |
| Gem tier | 1.6 | 2.7 | 3.4 | 4.6 | 5.6 | 6.0 | 5.7 |
| Machine Hall | 0 | 0 | 6.1 | 28.2 | 54.1 | 85.8 | 113.3 |
| Foundry | 1.2 | 2.7 | 7.9 | 31.0 | 53.9 | 80.7 | 100.8 |
| Attunement Altar | 0.9 | 2.3 | 5.7 | 20.1 | 31.9 | 46.5 | 57.3 |
| Star Chart | 0 | 0 | 0 | 2.9 | 3.6 | 4.0 | 4.4 |
| Hall of Champions | 0 | 0 | 0 | 1.1 | 1.4 | 1.7 | 1.6 |
| The Crucible | 0 | 0 | 0 | 0 | 0 | 2.7 | 3.7 |
| Research Lab | 0 | 0.2 | 0.8 | 2.5 | 3.1 | 4.0 | 4.8 |
| Runeforge | 0 | 0 | 0.4 | 1.3 | 1.5 | 2.1 | 2.4 |
| Gem Cutter | 0 | 0.4 | 1.0 | 1.5 | 1.9 | 2.2 | 2.5 |
| Architect's Table | 0 | 0 | 0 | 0.2 | 0.3 | 0.5 | 1.0 |
| Needed | 6.0 | 19.1 | 45.7 | 152.2 | 249.2 | 369.8 | 463.3 |

The rows don't add up to Needed: more slots, special abilities, auras, weaknesses and critical hits aren't listed. The Treasury makes Gold, which shows up in the other rows.

## Three players
Furthest round, one simulated run each. Target is `Balance.TargetRound`.

| Day | 7 | 30 | 90 | 180 | 270 | 340 | 365 | Reaches the last biome (4,400) |
|---|---|---|---|---|---|---|---|---|
| Target | 130 | 430 | 1270 | 2500 | 3700 | 4289 | 4500 | day 353 |
| Average, 2 x 20 min | 162 | 402 | 1390 | 2360 | 3566 | 4501 | 4839 | about day 333 |
| Light, 2 x 5 min on 85% of days | 79 | 255 | 829 | 1815 | 2709 | 3461 | 3725 | not in the first year |
| Dedicated, 2 x 90 min | 195 | 629 | 1800 | 3411 |  | | | about day 235, going by its pace |

All three are from 31 Dec 2026, with 256 gems, gem teams and thirteen forges. The dedicated run was stopped at day 220, round 4133. The average player is within 10% of the plan from day 10 to the end. Days 2 to 5 run up to 1.7 times ahead of it: that first rush ends at the wall where the Machine Hall opens.

## The places next door
Their gifts are kept small on purpose. Farming comfortably with one gem there brings down about 200 in five minutes, so the busiest player might reach level 15 in one place: +225% attack in the Hothouse, 1.7 doublings, 17 rounds. At the wall one gem there brings nobody down; that takes several, which the big map then misses. The bot in `YearTest` sends one gem and gets next to nothing out of it, because it farms without fighting, so the year above is next to without them.

## Why it's shaped like this
- **Gold alone must not carry the late game.** A doubling of Gold buys well under a doubling of power. Above one, power pays for itself and the year collapses into weeks.
- **The Moon Dial closes the gap.** It counts real minutes, a minute of play as six (`DialPlaying`) for up to four hours a day (`DialPlayDay`), and each loop makes every gem stronger for good (`Balance.DialGift`, more per biome reached by `DialPerBiome`). That sets how many rounds a day the late year moves.
- **The machines are a slow second engine.** Bigger jumps or yields together with Gold run away.
- **One leak costs a tenth of the Core at most** (`LeakCap`). Without it a single flyer could hold a player on one round for good.
- **Boards need something under the flyers' roads.** A board built only along the path once stuck at round 3,640, a drone round, for weeks. Automatic placement keeps some gems there, also when a new map is laid out, and the defeat card offers to move some (`Board.GuardSky`) when fewer than a quarter reach.

## Tuning it
```
Headless/run.sh YearTest 365                          # a year, about 40 minutes
KEEP=/tmp/a Headless/run.sh YearTest 365              # also saves every 50th day
FROM=/tmp/a_200 Headless/run.sh YearTest 300          # carries on from one
SPLIT=1 Headless/run.sh YearTest 90 DialGift=0.004    # doublings by source, with a changed number
```

| If | Turn |
|---|---|
| The first month | `EarlyRise`, `EarlyRiseRounds`, `GemLevelCostGrowth` |
| The second and third month | `MidRise`, `MidRiseRounds` |
| The middle of the year | `DialGift` |
| The last months | `DialPerBiome` |
| Machines feel pointless, or run away | `WorksYield` first (it scales all four currencies, and pays for what the parts add), then `WorksJump`, `YieldRounds` |
| One machine part is always the best, or never | its `Fit...` number in `Balance.Works.cs` |
| Playing more should count for more, or less | `DialPlaying`, then `DialGift` the other way to keep the average player where they are |

`ForgesYearTest` is an older paper model. Its days are wrong for this structure; it only checks that every source grows and none carries more than half.

## Caps
Attack speed counts in full to 2x a gem's own and never passes 4x or 12 shots a second; range counts in full to 1.4x and never passes 2x or 8 tiles; crit chance stops at 100%. They sit in `StatCaps.cs` and apply after every bonus from anywhere, auras included.
