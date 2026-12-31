# Reward budget: a year of it

Written by `Headless/run.sh MetaYearTest --write`; run that again after changing a table instead of editing this page.

Three pretend players go through 365 days with the real wallet, quests, achievements, daily gem and offline code. **The fighting is assumed**: rounds are cleared at the pace of `Balance.TargetRound` (the GDD's table), 90 kills a round, and forge and gem levels follow a rough guess at what income buys. So this is what the meta side pays *if* the pace holds. It doesn't show that the pace holds.

Dust is counted in **rounds' worth**: 1 is what clearing one round at the furthest point brings (`Balance.DustPerRound`), because the amounts themselves grow about 45-fold over the year.

## The average player, by source

| Source | Prisms / year | per day | Gems / year | per day | Dust, rounds' worth / year | per day |
|---|---|---|---|---|---|---|
| Kills and first clears | 168 | 0.5 | 0 | 0.00 | 11,995 | 32.9 |
| Offline | 0 | 0.0 | 0 | 0.00 | 2,169 | 5.9 |
| Daily gem | 108 | 0.3 | 365 | 1.00 | 988 | 2.7 |
| Daily quests | 0 | 0.0 | 132 | 0.36 | 5,117 | 14.0 |
| Weekly quests | 158 | 0.4 | 52 | 0.14 | 2,329 | 6.4 |
| Errands | 24 | 0.1 | 93 | 0.25 | 7,153 | 19.6 |
| Journey | 11 | 0.0 | 11 | 0.03 | 86 | 0.2 |
| Achievements | 213 | 0.6 | 29 | 0.08 | 0 | 0.0 |
| Mulligan (the board's) | 0 | 0.0 | 587 | 1.61 | 0 | 0.0 |
| **Total** | **682** | **1.9** | **1,269** | **3.48** | **29,836** | **81.7** |

In plain dust that comes to 4.14M. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.

## By month

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Prisms | 108 | 65 | 55 | 47 | 52 | 47 | 51 | 47 | 49 | 34 | 52 | 57 |
| Prisms so far | 108 | 173 | 228 | 275 | 327 | 374 | 425 | 472 | 521 | 555 | 607 | 664 |
| Gems | 119 | 108 | 107 | 105 | 104 | 105 | 104 | 100 | 103 | 96 | 100 | 100 |
| Dust, rounds' worth | 1,920 | 1,942 | 2,142 | 2,272 | 2,191 | 2,376 | 2,557 | 2,665 | 2,578 | 2,805 | 2,951 | 2,948 |
| Achievements done | 55 | 15 | 11 | 6 | 7 | 4 | 4 | 3 | 4 | 3 | 4 | 5 |

The forges' own year model (`Headless/Tests/ForgesYearTest.cs`) prices the Architect for about 14 Prisms on day 1, 40 by day 7, 90 by day 30, 235 by day 120 and 560 by day 365.

First day: 16 Prisms, 9 gems. End of week one: 41 Prisms, 33 gems.

## Three players

| | Average | Light | Dedicated |
|---|---|---|---|
| Minutes a day, days played | 40, 100 % | 10, 85 % | 180, 100 % |
| Assumed pace against the GDD's table | 1.00x | 0.69x | 1.50x |
| Furthest round after 365 days | 4,500 | 3,458 | 6,051 |
| Rounds played | 13,144 | 3,459 | 60,132 |
| Prisms | 682 | 552 | 771 |
| Gems | 1,269 | 772 | 1,412 |
| Dust, rounds' worth | 29,836 | 16,262 | 75,774 |
| Daily quests finished | 975 of 1,095 | 579 of 1,095 | 1,095 of 1,095 |
| Weekly quests finished | 81 of 156 | 38 of 156 | 115 of 156 |
| Achievements done | 123 of 140 | 106 of 140 | 132 of 140 |
| Longest wait for the next achievement | 21 days | 27 days | 47 days |
| Journey finished on day | not yet | not yet | not yet |

## Where the numbers live

| Reward | Table |
|---|---|
| First clears, offline rules, Compendium steps, gift tiers by round | `Game/Meta/BalanceMeta.cs` |
| Dust per elite, captain and boss, and how it grows | `Game/Forges/Balance.Forges.cs` |
| Daily gem: week, moons, birthstones | `Game/Meta/DailyTable.cs` |
| Daily and weekly quests, and what they pay by kind | `Game/Meta/QuestTable.cs` |
| The Journey | `Game/Meta/JourneyTable.cs` |
| Achievements | `Game/Meta/AchievementTable.cs` |

Gold rewards are written in minutes of the player's own farming at 1x (daily quest 20, weekly 90, the week's gold days 10 to 20), so they stay in proportion at any point in the year. For the average player they come to 149 minutes a day, beside the 240 that a full 8 hours offline pays at 50%.
