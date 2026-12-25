# Reward budget: a year of it

Written by `Headless/run.sh MetaYearTest --write`; run that again after changing a table instead of editing this page.

Three pretend players go through 365 days with the real wallet, quests, achievements, daily gem and offline code. **The fighting is assumed**: rounds are cleared at the pace of `Balance.TargetRound` (the GDD's table), 90 kills a round, and forge and gem levels follow a rough guess at what income buys. So this is what the meta side pays *if* the pace holds. It doesn't show that the pace holds.

Dust is counted in **rounds' worth**: 1 is what clearing one round at the furthest point brings (`Balance.DustPerRound`), because the amounts themselves grow about 45-fold over the year.

## The average player, by source

| Source | Prisms / year | per day | Gems / year | per day | Dust, rounds' worth / year | per day |
|---|---|---|---|---|---|---|
| Kills and first clears | 168 | 0.5 | 0 | 0.00 | 11,995 | 32.9 |
| Offline | 0 | 0.0 | 0 | 0.00 | 2,184 | 6.0 |
| Daily gem | 108 | 0.3 | 365 | 1.00 | 988 | 2.7 |
| Daily quests | 0 | 0.0 | 164 | 0.45 | 5,412 | 14.8 |
| Weekly quests | 156 | 0.4 | 51 | 0.14 | 2,284 | 6.3 |
| Journey | 11 | 0.0 | 11 | 0.03 | 86 | 0.2 |
| Achievements | 209 | 0.6 | 29 | 0.08 | 0 | 0.0 |
| Mulligan (the board's) | 0 | 0.0 | 587 | 1.61 | 0 | 0.0 |
| **Total** | **652** | **1.8** | **1,207** | **3.31** | **22,948** | **62.9** |

In plain dust that comes to 2.94M. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.

## By month

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Prisms | 107 | 64 | 55 | 45 | 50 | 47 | 46 | 43 | 46 | 31 | 48 | 56 |
| Prisms so far | 107 | 171 | 226 | 271 | 321 | 368 | 414 | 457 | 503 | 534 | 582 | 638 |
| Gems | 115 | 104 | 100 | 99 | 99 | 100 | 99 | 100 | 100 | 90 | 92 | 94 |
| Dust, rounds' worth | 1,911 | 1,895 | 1,896 | 1,920 | 1,909 | 1,870 | 1,874 | 1,939 | 1,897 | 1,826 | 1,898 | 1,828 |
| Achievements done | 55 | 13 | 11 | 4 | 8 | 5 | 4 | 3 | 5 | 2 | 4 | 5 |

The forges' own year model (`Headless/Tests/ForgesYearTest.cs`) prices the Architect for about 14 Prisms on day 1, 40 by day 7, 90 by day 30, 235 by day 120 and 560 by day 365.

First day: 16 Prisms, 9 gems. End of week one: 41 Prisms, 33 gems.

## Three players

| | Average | Light | Dedicated |
|---|---|---|---|
| Minutes a day, days played | 40, 100 % | 10, 85 % | 180, 100 % |
| Assumed pace against the GDD's table | 1.00x | 0.69x | 1.50x |
| Furthest round after 365 days | 4,500 | 3,458 | 6,051 |
| Rounds played | 13,144 | 3,459 | 60,132 |
| Prisms | 652 | 526 | 741 |
| Gems | 1,207 | 695 | 1,310 |
| Dust, rounds' worth | 22,948 | 12,857 | 66,918 |
| Daily quests finished | 1,035 of 1,095 | 780 of 1,095 | 1,095 of 1,095 |
| Weekly quests finished | 155 of 156 | 121 of 156 | 156 of 156 |
| Achievements done | 120 of 137 | 104 of 137 | 129 of 137 |
| Longest wait for the next achievement | 20 days | 30 days | 45 days |
| Journey finished on day | 28 | 62 | 19 |

## Where the numbers live

| Reward | Table |
|---|---|
| First clears, offline rules, Compendium steps, gift tiers by round | `Game/Meta/BalanceMeta.cs` |
| Dust per elite, captain and boss, and how it grows | `Game/Forges/Balance.Forges.cs` |
| Daily gem: week, moons, birthstones | `Game/Meta/DailyTable.cs` |
| Daily and weekly quests, and what they pay by kind | `Game/Meta/QuestTable.cs` |
| The Journey | `Game/Meta/JourneyTable.cs` |
| Achievements | `Game/Meta/AchievementTable.cs` |

Gold rewards are written in minutes of the player's own farming at 1x (daily quest 20, weekly 90, the week's gold days 10 to 20), so they stay in proportion at any point in the year. For the average player they come to 32 minutes a day, beside the 240 that a full 8 hours offline pays at 50%.
