# Contracts: how the parts fit

Read this and `GDD.md` before writing code. Interfaces are in `Assets/Scripts/Game/Contracts.cs`; numbers are in `Assets/Scripts/Game/Balance.cs`.

## Rules for every agent
- **Ids are fixed** by `Docs/content/gems.json` and `Docs/content/enemies.json`. Never rename one.
- The old engine (`Assets/Scripts/TowerDefence`, `Util`, `Player`) stays the base: Entity, StatMod, Skill, Damage, events. Extend it; don't build a second one. New game code goes in `Assets/Scripts/Game/`, namespace `GemTD`.
- Balance numbers live in `Balance.cs` or in the content tables, never inline in logic.
- Everything is built at runtime from C# tables and `Resources`. No hand-made scene wiring, no ScriptableObject assets to author, no Inspector step the owner must do.
- Missing art, sound or icon must never break play: loaders fall back quietly.
- Simulation runs on `TickManager.OnTick` / `Time.fixedDeltaTime`. No game rule may depend on frame rate.
- C# 9, Unity 6000.5. No `UnityEditor` in runtime code without `#if UNITY_EDITOR`: player builds must compile.
- No new packages.
- Every new `.cs` file and every new folder or asset gets a `.meta`: run `python3 Headless/make_meta.py` before committing (it only adds missing ones, with stable guids).
- Comments explain why, briefly, in the style of the code around them.

## Testing without Unity
`Headless/` compiles the real scripts against small stand-ins for the Unity API. `Headless/run.sh <Test.cs>` builds and runs one test program; `Headless/all.sh` runs every test. Add your tests as `Headless/Tests/<Area>Test.cs`: a static `Main` that prints `PASS`/`FAIL` lines and exits non-zero on failure. If you need a Unity API that isn't in the stubs, add a minimal version to `Headless/Stubs/` (a new file per area, to avoid conflicts).
Passing here means the logic is right. It does not prove how Unity renders or imports something: say so in your report where it matters.

## Resource paths
| What | Path under `Assets/Resources/` |
|---|---|
| Gem model | `Art/Gems/<gem id>.fbx` (origin at the base centre, 1 unit = 1 tile, gem floats over a plinth, +Z forward, child named `Gem` spins) |
| Enemy model | `Art/Enemies/<enemy id>.fbx` (origin at the feet, height 0.5 to 1.0; elite up to 1.4; boss up to 2.0) |
| Environment | `Art/Env/<zone id>/{floor,wall,buildable,rock,source,prop_1..n}.fbx`, `Art/Env/common/{core,...}.fbx`, `Art/Env/<place id>/{floor,wall,buildable,rock,source,gate,prop_1..4}.fbx` for the places next door |
| Projectile | `Art/Projectiles/<element>.fbx` |
| Gem and enemy thumbnails | `Icons/Gems/<id>.png`, `Icons/Enemies/<id>.png` (256 px, transparent) |
| UI icons | `Icons/UI/<name>.png` |
| Splash art | `Splash/<name>.jpg` (`title`, `zone_<zone id>`, `victory`, `defeat`, ...) |
| Music | `Audio/Music/<name>.ogg` (`menu`, `zone_<zone id>`, `boss`, ...) |
| Sound effects | `Audio/Sfx/<name>.wav` |
| UI styles | `UI/*.uss`, `UI/*.tss`, `UI/*.uxml` |

Colour comes from vertex colours and one or few plain materials per model, so models need no texture files.

## Shared machine
Two CPU cores and 7 GB of memory for everyone. Wrap any Blender render, big audio render or long simulation in `flock -o /tmp/heavy.lock <command>` (`-o` so a leftover child cannot keep the lock), and keep each such command under about 8 minutes. Work only in your own worktree and commit there.

## Ownership
| Area | Owns (only this agent edits) |
|---|---|
| gems | `Game/GemTable*.cs`, `Game/GemFactory*.cs`, `Game/Gems/` (inventory, levels, fusion), attack shapes, statuses and auras in `TowerDefence/Entity`, `TowerController`, projectiles |
| enemies | `Game/EnemyTable*.cs`, `Game/EnemyFactory*.cs`, `Game/Enemies/` (behaviours, affixes, wave composer), `MonsterController` (movement rules, except re-routing) |
| board | `Game/ZoneTable*.cs`, `Game/Board/` (board, rocks, run loop, freeze, speed, mulligan), `GameBootstrap`, `TowerDefence/Map`, `TickManager`, `GameManager`, scene |
| forges | `Game/Forges/`, `Player/`, the enhancement parts of `EntityManager` |
| meta | `Game/Meta/` (wallet, save, quests, achievements, daily gem, offline, compendium) |
| ui | `Game/UI/`, `Resources/UI`, `Headless/Stubs/UIElements.cs`, `Docs/ui/` |
| visual | `Game/Visual/` (effects, zone mood, tints), `Game/ModelLibrary.cs`, `Resources/Shaders`, `Resources/Art/Materials`, `Editor/ArtImport.cs`, `Editor/ProjectSetup.cs`, `ArtSource/visual/` |
| art, audio | their `Resources/` folders, `ArtSource/<area>/`, `Game/Audio/` for audio |

You may make a small, clearly needed edit outside your area; keep it minimal and list it in your report. `Contracts.cs` and `Defs.cs`: add members if you must, never rename or remove; list additions in your report.
