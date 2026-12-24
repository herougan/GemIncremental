# Reward budget: a year of it

Written by `Headless/run.sh MetaYearTest --write`; run that again after changing a table instead of editing this page.

Three pretend players go through 365 days with the real wallet, quests, achievements, daily gem and offline code. **The fighting is assumed**: rounds are cleared at the pace of `Balance.TargetRound` (the GDD's table), 45 kills a round, and forge and gem levels follow a rough guess at what income buys. So this is what the meta side pays *if* the pace holds. It doesn't show that the pace holds.

Dust is counted in **rounds' worth**: 1 is what clearing one round at the furthest point brings (`Balance.DustPerRound`), because the amounts themselves grow about 45-fold over the year.

## The average player, by source

| Source | Prisms / year | per day | Gems / year | per day | Dust, rounds' worth / year | per day |
|---|---|---|---|---|---|---|
| Kills and first clears | 154 | 0.4 | 0 | 0.00 | 20,851 | 57.1 |
| Offline | 0 | 0.0 | 0 | 0.00 | 3,744 | 10.3 |
| Daily gem | 108 | 0.3 | 365 | 1.00 | 988 | 2.7 |
| Daily quests | 0 | 0.0 | 163 | 0.45 | 5,175 | 14.2 |
| Weekly quests | 155 | 0.4 | 50 | 0.14 | 2,290 | 6.3 |
| Journey | 11 | 0.0 | 11 | 0.03 | 89 | 0.2 |
| Achievements | 214 | 0.6 | 31 | 0.08 | 0 | 0.0 |
| Mulligan (the board's) | 0 | 0.0 | 474 | 1.30 | 0 | 0.0 |
| **Total** | **642** | **1.8** | **1,094** | **3.00** | **33,137** | **90.8** |

In plain dust that comes to 1.52M. Not counted: gems from zone trophies (11 in the year), research expeditions and the starter gems; dust from scrapping gems.

## By month

| Month | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Prisms | 125 | 48 | 39 | 63 | 44 | 45 | 38 | 42 | 45 | 43 | 48 | 40 |
| Prisms so far | 125 | 173 | 212 | 275 | 319 | 364 | 402 | 444 | 489 | 532 | 580 | 620 |
| Gems | 127 | 91 | 88 | 91 | 89 | 86 | 85 | 83 | 85 | 84 | 86 | 85 |
| Dust, rounds' worth | 2,701 | 2,630 | 2,702 | 2,858 | 2,751 | 2,781 | 2,609 | 2,813 | 2,830 | 2,608 | 2,874 | 2,581 |
| Achievements done | 53 | 9 | 5 | 12 | 6 | 6 | 5 | 5 | 5 | 7 | 4 | 3 |

The forges' own year model (`Headless/Tests/ForgesYearTest.cs`) prices the Architect for about 14 Prisms on day 1, 40 by day 7, 90 by day 30, 235 by day 120 and 560 by day 365.

First day: 20 Prisms, 13 gems. End of week one: 65 Prisms, 46 gems.

## Three players

| | Average | Light | Dedicated |
|---|---|---|---|
| Minutes a day, days played | 40, 100 % | 10, 85 % | 180, 100 % |
| Assumed pace against the GDD's table | 1.00x | 0.69x | 1.50x |
| Furthest round after 365 days | 1,100 | 881 | 1,446 |
| Rounds played | 22,972 | 4,617 | 103,135 |
| Prisms | 642 | 504 | 715 |
| Gems | 1,094 | 891 | 1,154 |
| Dust, rounds' worth | 33,137 | 13,923 | 107,906 |
| Daily quests finished | 1,006 of 1,095 | 738 of 1,095 | 1,095 of 1,095 |
| Weekly quests finished | 154 of 156 | 123 of 156 | 156 of 156 |
| Achievements done | 122 of 135 | 101 of 135 | 128 of 135 |
| Longest wait for the next achievement | 16 days | 33 days | 59 days |
| Journey finished on day | 7 | 15 | 7 |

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
