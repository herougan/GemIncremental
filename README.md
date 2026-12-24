# GemIncremental

A tower defence idle incremental game about gems, made in Unity 6. Place gem turrets, bend the enemies' path with rocks, fuse gems into better ones, and put what you earn into eight forges. A daily player reaches the last zone after about a year.

- 117 gems in seven tiers, built up from five basics
- 108 enemies in 12 zones, with a boss every ten rounds
- 8 forges: Foundry, Attunement Altar, Architect's Table, Gem Cutter, Treasury, Runeforge, Research Lab, Core Sanctum
- A new gem every day, quests, achievements, offline earnings
- Freeze the game at any time and rearrange everything

## Play it

1. Open the project in **Unity 6000.5.6f1** and let it import.
2. Open `Assets/Scenes/Game.unity`.
3. Press Play.

`Docs/unity-setup.md` says what happens on the first opening, and what to check if something looks wrong.

## Work on it

| | |
|---|---|
| `Docs/GDD.md` | What the game is |
| `Docs/CONTRACTS.md` | How its parts fit together, and where art and sound files go |
| `Docs/balance/` | How the year was paced |
| `CLAUDE.md` | A tour of the code |
| `ArtSource/` | The scripts that make every model, picture, icon, piece of music and sound |

The rules can be tested without Unity: `Headless/all.sh` (needs the .NET 8 SDK).
