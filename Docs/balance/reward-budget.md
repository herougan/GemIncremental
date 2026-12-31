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
| Daily quests | 0 | 0.0 | 153 | 0.42 | 5,138 | 14.1 |
| Weekly quests | 158 | 0.4 | 52 | 0.14 | 2,328 | 6.4 |
| Errands | 22 | 0.1 | 91 | 0.25 | 6,713 | 18.4 |
| Journey | 11 | 0.0 | 11 | 0.03 | 84 | 0.2 |
| Achievements | 231 | 0.6 | 29 | 0.08 | 0 | 0.0 |
| Mulligan (the board's) | 0 | 0.0 | 587 | 1.61 | 0 | 0.0 |
| **Total** | **698** | **1.9** | **1,288** | **3.53** | **29,416** | **80.6** |

In plain dust that comes to 4.07M. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.

## By month

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Prisms | 115 | 57 | 62 | 50 | 52 | 49 | 53 | 43 | 49 | 37 | 55 | 61 |
| Prisms so far | 115 | 172 | 234 | 284 | 336 | 385 | 438 | 481 | 530 | 567 | 622 | 683 |
| Gems | 123 | 105 | 110 | 107 | 107 | 108 | 106 | 103 | 106 | 100 | 99 | 97 |
| Dust, rounds' worth | 1,897 | 1,948 | 2,116 | 2,254 | 2,180 | 2,302 | 2,528 | 2,570 | 2,522 | 2,733 | 2,937 | 2,953 |
| Achievements done | 58 | 15 | 14 | 7 | 7 | 5 | 5 | 3 | 4 | 4 | 5 | 7 |

The forges' own year model (`Headless/Tests/ForgesYearTest.cs`) prices the Architect for about 14 Prisms on day 1, 40 by day 7, 90 by day 30, 235 by day 120 and 560 by day 365.

First day: 16 Prisms, 9 gems. End of week one: 41 Prisms, 33 gems.

## Three players

| | Average | Light | Dedicated |
|---|---|---|---|
| Minutes a day, days played | 40, 100 % | 10, 85 % | 180, 100 % |
| Assumed pace against the GDD's table | 1.00x | 0.69x | 1.50x |
| Furthest round after 365 days | 4,500 | 3,458 | 6,051 |
| Rounds played | 13,144 | 3,459 | 60,132 |
| Prisms | 698 | 548 | 786 |
| Gems | 1,288 | 754 | 1,411 |
| Dust, rounds' worth | 29,416 | 15,700 | 74,970 |
| Daily quests finished | 1,003 of 1,095 | 580 of 1,095 | 1,095 of 1,095 |
| Weekly quests finished | 82 of 156 | 35 of 156 | 121 of 156 |
| Achievements done | 135 of 154 | 115 of 154 | 143 of 154 |
| Longest wait for the next achievement | 21 days | 27 days | 58 days |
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

Gold rewards are written in minutes of the player's own farming at 1x (daily quest 20, weekly 90, the week's gold days 10 to 20), so they stay in proportion at any point in the year. For the average player they come to 141 minutes a day, beside the 240 that a full 8 hours offline pays at 50%.
