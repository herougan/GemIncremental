# Power budget: where each doubling comes from

Enemies gain **2x health every 10 rounds** (faster until about round 900, see `Balance.EarlyRise`). The player's board has to keep up, or the year stops. This is who pays for it, and what to turn when it's off.

Everything is counted in **doublings** (log2 of board damage), because sources multiply. The numbers come from `YearTest`, which plays the real game with a bot, so they include leaks, walking, weaknesses and bosses.

## The budget
Average player, 2 x 20 minutes a day, seed 1:

| | Day 1 | Day 7 | Day 30 | Day 90 | Day 180 | Day 270 | Day 340 |
|---|---|---|---|---|---|---|---|
| Round | 49 | 148 | 429 | 1382 | 2399 | 3532 | 4471 |
| Gem level | 2.9 | 7.3 | 16.4 | 49.4 | 83.1 | 120.4 | 151.5 |
| Gem tier | 1.3 | 2.5 | 3.4 | 4.4 | 5.5 | 6.7 | 6.7 |
| Machine Hall | 0 | 0.2 | 7.3 | 28.9 | 55.6 | 87.8 | 117.5 |
| Foundry | 1.2 | 2.6 | 8.2 | 30.7 | 54.5 | 79.0 | 99.2 |
| Attunement Altar | 1.1 | 2.2 | 6.4 | 20.0 | 32.6 | 45.9 | 56.7 |
| Research Lab | 0 | 0.2 | 0.5 | 1.7 | 2.4 | 3.2 | 3.9 |
| Runeforge | 0 | 0 | 0.4 | 0.9 | 1.2 | 2.2 | 2.6 |
| Gem Cutter | 0 | 0.4 | 0.9 | 1.5 | 1.9 | 2.0 | 2.3 |
| Architect's Table | 0 | 0 | 0 | 0.2 | 0.3 | 0.4 | 0.6 |
| Needed | 6.6 | 18.2 | 48.7 | 144.8 | 246.5 | 359.8 | 453.7 |

The rows don't add up to Needed: more slots, special abilities, auras, weaknesses and critical hits aren't listed. The Treasury makes Gold, which shows up in the other rows.

## Three players
Furthest round, one simulated run each. Target is `Balance.TargetRound`.

| Day | 7 | 30 | 90 | 180 | 270 | 340 | 365 | Reaches the last biome (4,400) |
|---|---|---|---|---|---|---|---|---|
| Target | 130 | 430 | 1270 | 2500 | 3700 | 4289 | 4500 | day 353 |
| Average, 2 x 20 min | 148 | 429 | 1382 | 2399 | 3532 | 4471 | about 4800 | day 334 |
| Light, 2 x 5 min on 85% of days | 76 | 274 | 915 | 1906 | 2730 | 3393 | 3640 | not in the first year |
| Dedicated, 2 x 90 min | 192 | 564 | 1611 | 3077 | over 4538 | | | about day 253 |

The light and dedicated rows were measured before machines took parts (29 Dec) and haven't been run again; the dedicated one was also picked up at day 50 from an older save. The average row is new, up to day 350; its last figure is read off the trend. The average run is within the 10% tolerance from day 14 on; day 7 is 14% ahead.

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
| The first two months | `EarlyRise`, `EarlyRiseRounds`, `GemLevelCostGrowth` |
| The middle of the year | `DialGift` |
| The last months | `DialPerBiome` |
| Machines feel pointless, or run away | `WorksYield` first (it scales all four currencies, and pays for what the parts add), then `WorksJump`, `YieldRounds` |
| One machine part is always the best, or never | its `Fit...` number in `Balance.Works.cs` |
| Playing more should count for more, or less | `DialPlaying`, then `DialGift` the other way to keep the average player where they are |

`ForgesYearTest` is an older paper model. Its days are wrong for this structure; it only checks that every source grows and none carries more than half.

## Caps
Attack speed counts in full to 2x a gem's own and never passes 4x or 12 shots a second; range counts in full to 1.4x and never passes 2x or 8 tiles; crit chance stops at 100%. They sit in `StatCaps.cs` and apply after every bonus from anywhere, auras included.
