# Power budget: where each doubling comes from

Enemies gain **2x health every 10 rounds** (faster until about round 900, see `Balance.EarlyRise`). The player's board has to keep up, or the year stops. This is who pays for it, and what to turn when it's off.

Everything is counted in **doublings** (log2 of board damage), because sources multiply. The numbers come from `YearTest`, which plays the real game with a bot, so they include leaks, walking, weaknesses and bosses.

## The budget
Average player, 2 x 20 minutes a day, seed 1:

| | Day 1 | Day 7 | Day 30 | Day 90 | Day 180 | Day 270 | Day 340 |
|---|---|---|---|---|---|---|---|
| Round | 45 | 147 | 435 | 1313 | 2416 | 3634 | 4693 |
| Gem level | 2.8 | 7.3 | 16.9 | 46.9 | 83.4 | 123.6 | 158.5 |
| Gem tier | 1.5 | 2.3 | 3.3 | 4.4 | 5.5 | 6.8 | 6.8 |
| Machine Hall | 0 | 0.4 | 7.1 | 27.1 | 54.5 | 89.3 | 122.3 |
| Foundry | 1.2 | 2.5 | 8.3 | 28.7 | 55.1 | 81.0 | 103.8 |
| Attunement Altar | 1.1 | 2.2 | 6.4 | 18.8 | 32.6 | 47.1 | 59.0 |
| Research Lab | 0 | 0.2 | 0.7 | 1.7 | 2.7 | 3.3 | 4.1 |
| Runeforge | 0.1 | 0 | 0.7 | 1.4 | 2.0 | 3.0 | 3.4 |
| Gem Cutter | 0.1 | 0.3 | 1.0 | 1.5 | 1.8 | 2.1 | 2.3 |
| Architect's Table | 0 | 0 | 0 | 0.2 | 0.3 | 0.4 | 0.6 |
| Needed | 6.1 | 18.1 | 49.4 | 137.9 | 248.2 | 370.0 | 475.9 |

The rows don't add up to Needed: more slots, special abilities, auras, weaknesses and critical hits aren't listed. The Treasury makes Gold, which shows up in the other rows.

## Three players
Furthest round, one simulated run each. Target is `Balance.TargetRound`.

| Day | 7 | 30 | 90 | 180 | 270 | 340 | 365 | Reaches the last biome (4,400) |
|---|---|---|---|---|---|---|---|---|
| Target | 130 | 430 | 1270 | 2500 | 3700 | 4289 | 4500 | day 353 |
| Average, 2 x 20 min | 147 | 435 | 1313 | 2416 | 3634 | 4693 | 5168 | about day 324 |
| Light, 2 x 5 min on 85% of days | 78 | 279 | 903 | 1885 | 2807 | 3537 | 3857 | not in the first year |
| Dedicated, 2 x 90 min | 192 | 564 | 1452 | 2517 | | | | |

The dedicated run was stopped at day 230, on round 3193. The average run ends the year above the 10% tolerance; it is inside it until about day 345.

**Known gap:** playing more pays off only early. The dedicated player is a fifth to a third ahead in the first month or two, but level with the average player from about day 170, because the Moon Dial counts real minutes and carries the late year. The GDD wants them there in 7 to 9 months.

## Why it's shaped like this
- **Gold alone must not carry the late game.** A doubling of Gold buys well under a doubling of power. Above one, power pays for itself and the year collapses into weeks.
- **The Moon Dial closes the gap.** It counts real minutes, and each loop makes every gem stronger for good (`Balance.DialGift`, more per biome reached by `DialPerBiome`). That sets how many rounds a day the late year moves.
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
| Playing more should count for more | Things that pay only while playing: `lucky_kills`, `mint`, `flawless`, or a machine that counts kills |

`ForgesYearTest` is an older paper model. Its days are wrong for this structure; it only checks that every source grows and none carries more than half.

## Caps
Attack speed counts in full to 2x a gem's own and never passes 4x or 12 shots a second; range counts in full to 1.4x and never passes 2x or 8 tiles; crit chance stops at 100%. They sit in `StatCaps.cs` and apply after every bonus from anywhere, auras included.
