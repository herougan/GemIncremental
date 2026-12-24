# Reward budget: a year of it

Written by `Headless/run.sh MetaYearTest --write`; run that again after changing a table instead of editing this page.

Three pretend players go through 365 days with the real wallet, quests, achievements, daily gem and offline code. **The fighting is assumed**: rounds are cleared at the pace of `Balance.TargetRound` (the GDD's table), 45 kills a round, and forge and gem levels follow a rough guess at what income buys. So this is what the meta side pays *if* the pace holds. It doesn't show that the pace holds.

Dust is counted in **rounds' worth**: 1 is what clearing one round at the furthest point brings (`Balance.DustPerRound`), because the amounts themselves grow about 45-fold over the year.

## The average player, by source

| Source | Prisms / year | per day | Gems / year | per day | Dust, rounds' worth / year | per day |
|---|---|---|---|---|---|---|
| Kills and first clears | 154 | 0.4 | 0 | 0.00 | 20,851 | 57.1 |
| Offline | 0 | 0.0 | 0 | 0.00 | 3,744 | 10.3 |
| Daily gem | 289 | 0.8 | 365 | 1.00 | 988 | 2.7 |
| Daily quests | 164 | 0.4 | 164 | 0.45 | 3,061 | 8.4 |
| Weekly quests | 422 | 1.2 | 52 | 0.14 | 2,337 | 6.4 |
| Journey | 24 | 0.1 | 11 | 0.03 | 83 | 0.2 |
| Achievements | 607 | 1.7 | 32 | 0.09 | 0 | 0.0 |
| Mulligan (the board's) | 0 | 0.0 | 474 | 1.30 | 0 | 0.0 |
| **Total** | **1,660** | **4.5** | **1,098** | **3.01** | **31,064** | **85.1** |

In plain dust that comes to 1.43M. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.

## By month

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Prisms | 234 | 131 | 99 | 178 | 120 | 120 | 113 | 112 | 109 | 138 | 121 | 126 |
| Prisms so far | 234 | 365 | 464 | 642 | 762 | 882 | 995 | 1,107 | 1,216 | 1,354 | 1,475 | 1,601 |
| Gems | 127 | 94 | 89 | 89 | 89 | 88 | 83 | 84 | 84 | 85 | 85 | 87 |
| Dust, rounds' worth | 2,494 | 2,463 | 2,559 | 2,639 | 2,544 | 2,626 | 2,461 | 2,627 | 2,645 | 2,432 | 2,684 | 2,451 |
| Achievements done | 53 | 10 | 5 | 13 | 7 | 6 | 4 | 5 | 3 | 8 | 4 | 4 |

First session: 26 Prisms, 13 gems. End of week one: 105 Prisms, 46 gems.

## Three players

| | Average | Light | Dedicated |
|---|---|---|---|
| Minutes a day, days played | 40, 100 % | 10, 85 % | 180, 100 % |
| Assumed pace against the GDD's table | 1.00x | 0.69x | 1.50x |
| Furthest round after 365 days | 1,100 | 881 | 1,446 |
| Rounds played | 22,972 | 4,769 | 103,135 |
| Prisms | 1,660 | 1,270 | 1,783 |
| Gems | 1,098 | 920 | 1,154 |
| Dust, rounds' worth | 31,064 | 12,918 | 105,715 |
| Daily quests finished | 991 of 1,095 | 773 of 1,095 | 1,095 of 1,095 |
| Weekly quests finished | 156 of 156 | 125 of 156 | 156 of 156 |
| Achievements done | 124 of 135 | 102 of 135 | 128 of 135 |
| Longest wait for the next achievement | 14 days | 27 days | 73 days |
| Journey finished on day | 7 | 17 | 7 |

## Where the numbers live

| Reward | Table |
|---|---|
| First clears, offline rules, Compendium steps, gift tiers by round | `Game/Meta/BalanceMeta.cs` |
| Dust per elite, captain and boss, and how it grows | `Game/Forges/Balance.Forges.cs` |
| Daily gem: week, moons, birthstones | `Game/Meta/DailyTable.cs` |
| Daily and weekly quests, and what they pay by kind | `Game/Meta/QuestTable.cs` |
| The Journey | `Game/Meta/JourneyTable.cs` |
| Achievements | `Game/Meta/AchievementTable.cs` |

Gold rewards are written in minutes of the player's own farming at 1x (daily quest 20, weekly 90, the week's gold days 10 to 20), so they stay in proportion at any point in the year. For the average player they come to 38 minutes a day, beside the 240 that a full 8 hours offline pays at 50%.
