# Power budget: where each doubling comes from

Enemies gain **2x health every 10 rounds** (faster until about round 900, see `Balance.EarlyRise`). The player's board has to keep up, or the year stops. This is who pays for it, and what to turn when it's off.

Everything is counted in **doublings** (log2 of board damage), because sources multiply. The numbers come from `YearTest`, which plays the real game with a bot, so they include leaks, walking, weaknesses and bosses.

## The budget
Average player, 2 x 20 minutes a day, seed 1:

| | Day 1 | Day 7 | Day 30 | Day 90 | Day 180 | Day 270 | Day 340 |
|---|---|---|---|---|---|---|---|
| Round | 45 | 148 | 441 | 1358 | 2366 | 3498 | 4401 |
| Gem level | 2.9 | 7.4 | 17.0 | 48.6 | 81.8 | 119.2 | 149.4 |
| Gem tier | 1.5 | 2.3 | 3.4 | 4.6 | 5.3 | 6.6 | 6.6 |
| Machine Hall | 0 | 0.3 | 7.0 | 28.5 | 54.5 | 86.3 | 114.9 |
| Foundry | 1.2 | 2.6 | 8.7 | 30.2 | 54.0 | 79.1 | 97.9 |
| Attunement Altar | 1.1 | 2.2 | 6.5 | 19.9 | 31.9 | 45.4 | 56.2 |
| Research Lab | 0 | 0.2 | 0.6 | 1.6 | 2.6 | 3.3 | 3.7 |
| Runeforge | 0.1 | 0 | 0.5 | 1.1 | 1.3 | 2.3 | 2.4 |
| Gem Cutter | 0 | 0.2 | 1.1 | 1.5 | 1.8 | 2.0 | 2.4 |
| Architect's Table | 0 | 0 | 0 | 0.2 | 0.3 | 0.4 | 0.5 |
| Needed | 6.1 | 18.2 | 50.0 | 142.4 | 243.2 | 356.4 | 446.7 |

The rows don't add up to Needed: more slots, special abilities, auras, weaknesses and critical hits aren't listed. The Treasury makes Gold, which shows up in the other rows.

## Three players
Furthest round, one simulated run each. Target is `Balance.TargetRound`.

| Day | 7 | 30 | 90 | 180 | 270 | 340 | 365 | Reaches the last biome (4,400) |
|---|---|---|---|---|---|---|---|---|
| Target | 130 | 430 | 1270 | 2500 | 3700 | 4289 | 4500 | day 353 |
| Average, 2 x 20 min | 148 | 441 | 1358 | 2366 | 3498 | 4401 | 4750 | day 340 |
| Light, 2 x 5 min on 85% of days | 76 | 274 | 915 | 1906 | 2730 | 3393 | 3640 | not in the first year |
| Dedicated, 2 x 90 min | 192 | 564 | 1611 | 3077 | over 4538 | | | about day 253 |

The dedicated run was picked up at day 50 from a save made before playing turned the Dial faster, so a fresh one should be a little quicker. The average run is within the 10% tolerance from day 14 on; day 7 is 14% ahead.

## Why it's shaped like this
- **Gold alone must not carry the late game.** A doubling of Gold buys well under a doubling of power. Above one, power pays for itself and the year collapses into weeks.
- **The Moon Dial closes the gap.** It counts real minutes, a minute of play as six (`DialPlaying`) for up to four hours a day (`DialPlayDay`), and each loop makes every gem stronger for good (`Balance.DialGift`, more per biome reached by `DialPerBiome`). That sets how many rounds a day the late year moves.
- **The machines are a slow second engine.** Bigger jumps or yields together with Gold run away.
- **One leak costs a tenth of the Core at most** (`LeakCap`). Without it a single flyer could hold a player on one round for good.
- **Boards need something under the flyers' roads.** A board built only along the path once stuck at round 3,640, a drone round, for weeks. Automatic placement now keeps some gems there.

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
| Machines feel pointless, or run away | `WorksJump`, `YieldRounds` |
| Playing more should count for more, or less | `DialPlaying`, then `DialGift` the other way to keep the average player where they are |

`ForgesYearTest` is an older paper model. Its days are wrong for this structure; it only checks that every source grows and none carries more than half.

## Caps
Attack speed counts in full to 2x a gem's own and never passes 4x or 12 shots a second; range counts in full to 1.4x and never passes 2x or 8 tiles; crit chance stops at 100%. They sit in `StatCaps.cs` and apply after every bonus from anywhere, auras included.
