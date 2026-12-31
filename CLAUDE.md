# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

Gem Incremental TD — a Unity 6 (6000.5.6f1) tower-defence idle incremental game. The player places gem turrets on a grid, bends the enemies' path with rocks, fuses gems into better ones and invests in nine forges; it's paced so that a daily player sees the last zone after about a year.

Two layers:
- **The engine**, `Assets/Scripts/TowerDefence/`, `Util/`, `Player/`, `Incremental/`: Entity, stats, skills, damage, statuses, auras, pathfinding, the tick loop. Most of this file is about it.
- **The game**, `Assets/Scripts/Game/`, namespace `GemTD`: everything a player sees, built on the engine. Its map is the next section.

Read `Docs/GDD.md` for what the game is and `Docs/CONTRACTS.md` for how its parts fit, who owns which folder, and where art and sound files go. `Docs/unity-setup.md` covers the first opening in Unity and what to check when something looks wrong.

## The game in one page

A **wave** is a group of enemies; 20 waves are a **round**, 20 rounds a **stage** (the last has a captain), 20 stages a **zone** (a "biome" to the owner; the last round has a boss), 5 zones a **world**. There are 12 zones (4,800 rounds, a **lap**), then the first comes round again, tougher. Stages run on into each other. Nearly every formula takes the 0-based global round `g`. All of that is in `Game/Balance.cs`; each area's own numbers are in its `Balance<Area>.cs`.

- **Boot**: `Assets/Scenes/Game.unity` holds one `GameBootstrap`, which makes the managers and fills `Game` (`Contracts.cs`), the one place systems find each other (`Game.Board`, `Game.Run`, `Game.Inventory`, ...). Everything talks through those interfaces and `GameEvents`; any slot may be null. Parts are found by name (`Assets/link.xml` keeps them in builds), so a missing one never stops the game. No scene wiring, no ScriptableObjects to author: content is C# tables plus `Resources`.
- **Content**: `GemTable*.cs` (117 gems), `EnemyTable*.cs` (108 enemies), `ZoneTable.cs`, quest and achievement tables in `Meta/`. Ids are fixed: saves use them.
- **Board/**: placing gems and rocks (a rock is refused if any source would lose its route or a walker would be sealed in), `RunLoop` (waves, rounds, stages, defeat, farming, travel), the pick after a stage, the camera.
- **Gems/**: inventory and storage, levels, fusion, attack shapes and specials. **Enemies/**: behaviours, affixes, the wave composer. **Forges/**: the nine upgrade systems. **Meta/**: money, saving, offline earnings, the daily gem, quests, achievements, compendium. **UI/**: the UI Toolkit interface, built by `GameUi.Create()`. The PC layout is the design (`GameUi.Desk`: `Side` at the left, a panel at the right that's never empty); smaller screens are the same tree folded up, see `Docs/ui/design.md`. Show the owner PC pictures. **Visual/**: effects and zone mood; never part of the rules. **Audio/**: music and sounds.
- **Defeat** costs ten stages and nothing owned. Rounds far behind the best are then *swept*: passed in a second each for their Gold, with no events raised (`RunLoop.Sweeping`), until the player is back near the wall. `Reach` is the furthest stage since the last defeat, and as far as they can jump.
- **The map grows** (`Board/MapSize.cs`): each hand-made map has a ladder of sizes, by rows and columns left out or repeated, chosen from the furthest round. Layouts are saved by tile *names* that hold at every size, never by coordinates.
- **Landmarks** (`Board/Landmarks.cs`) are worked out from the map, never drawn into it: the honeypot every walker visits first (from round 100), up to three stones that help whoever steps on them, the roads flyers take, and on each biome's second map a small place next door, whose enemies enter the big map by a gate (`DistanceField`'s `link`). `Ways` is the routing with all of that in it; `Underfoot` is how enemies ask about the ground.
- **The places next door** (`Board/PlaceTable.cs` for the five of them, `Board/Places.cs` for what the player made of them, `Game.Places`): each has a rule that holds while it's beside the map, levels whose gift holds everywhere, and three goals. A place's id is also its art folder (`Art/Env/<id>`, built by `ArtSource/env/zones/<id>.py`). Rules ask `Places.Gift`, `Places.CountsFor` or `Underfoot.PlaceAt`; numbers are in `BoardBalance.cs`.
- **Errands** (`Meta/Errands.cs`, `Game.Errands`, the fourth page of the Goals sheet): stored gems sent away for hours of real time. `IsAway` keeps them out of fusing; placing one brings it home.
- **Controllers** (`UI/Pad.cs`, presses read in `PadState.cs`): a tile cursor on the field, and on sheets and cards a frame that moves to the nearest `.tap` element that way. A new screen needs nothing extra as long as its buttons come from `Ui.Tap`/`Ui.Btn`.
- **The Machine Hall** (`Forges/Works.cs`) is the ninth forge: machines that count something (kills, tiles walked, upgrades bought, minutes, each other's loops) and go round when the count is full. `Feed` is the one way in; four currencies (`CurrencyKind.Crystal` on) come out. Each takes one part out of three (`Forges/Fittings.cs`), worth more the more the player plays to it; `Works.Worth` says how much just now, and `Count` is how a machine counts things its parts see differently. The late three count critical hits (`Bell`), rounds in a row that nobody got through (`Box`) and kinds of gem that hit (`Loom`). The Moon Dial counts real minutes (played ones six times, up to `Balance.DialPlayDay` a day) and each of its loops makes every gem stronger for good (`Balance.DialGift`): that is what sets the pace of the late year.
- **Expedition/**: the rogue-lite, a second mode with its own save, gems and money (see "The rogue-lite" below).
- **Money** is `Game.Wallet`: Gold (kills), Dust (scrapping, bosses, quests), Prisms (achievements, streaks), all `ddouble`.

### The rogue-lite

`GameMode.Now` says which game the scene boots into; `GameMode.Go` saves one and reloads the scene as the other. `Game.Expedition` is null in the main game, and is how shared code tells the modes apart. In an expedition there are no forges, quests, achievements, offline earnings or prisms, and nothing it owns goes back to the main game, for which it's simply time away.

- `Expedition` is that mode's `IRunLoop`: three acts of nine rooms (`ExpeditionRoute`, from the seed alone), fights from `ExpeditionWaves`, shops, camps, `CurioTable`, relics (`RelicTable`), and after a win as many acts as the player can stand (`GoOn`). All its randomness is `Dice()`: seed, room and a saved count, so a restart can't change what comes and a room holds the same things whichever way led there. A fight that's quit halfway starts again from a snapshot.
- A run grows from a **word** (`WordBook`): `SeedOf` the cleaned letters. Winning earns the word, and earned words can be worn; the first letter says which gems it helps, the length what they get, the heat how much. Words work inside expeditions only. Nothing that would change what a word holds (tables' order, rolls) should change lightly once the game is out.
- Tables, each a row per thing with fixed ids: `FlaskTable` (used in a fight, by the player), `CutTable` (a lasting change to one gem; `Inherit` carries it through a fusion), `OmenTable` (what's odd about a fight, on the route; and the dares), `FeatTable` (goals over many runs; `ExpeditionHall.Count`/`Reached` feed their tallies, and `Feat` on a relic or traveller locks it behind one).
- `ExpeditionPerks` turns relics, cuts, omens, words, travellers and Hall upgrades into StatMods, and stands in for the Architect so that slots, storage and rocks are read the usual way. An effect is a `StatType` with an optional `Per`, or a `Knob`. Whatever a `Per` reads must call `MarkEnhancementsDirty` when it changes. Gem teams work here as in the main game.
- `ExpeditionHall` is what lasts: echoes, upgrades, heat, relics seen, feats, the log.
- Numbers are in `BalanceExpedition.cs` and use none of the main game's round, stage or zone counts. After changing them, or gem levels, run `Headless/run.sh ExpeditionBalanceTest 40 tell`; `Name=value` tries another value without editing.
- UI: `HallSheet.cs`, `ExpeditionSheets.cs`, the cards at the end of `Cards.cs`, the left column's `Side.Out`, and `ExpeditionFlow`, which opens whatever the run waits for.

Whatever a rule depends on must run from `TickManager.OnTick` or `Entity.Tick`, never `Update`: freezing runs no steps, and 2x and 3x run more steps of the same size.

## Commands

The rules can be tested without Unity. `Headless/` compiles the real scripts against small stand-ins for Unity's API:

```
Headless/run.sh GemsCombatTest      # one test program (Headless/Tests/*.cs)
Headless/all.sh                     # all of them, then checks that a player build compiles
python3 Headless/make_meta.py       # adds missing .meta files; run it before committing new files
```

Run `all.sh` before pushing. Passing means the logic is right; it doesn't prove how Unity renders or imports something. If a test needs a Unity call that isn't there, add a minimal version to `Headless/Stubs/`.

The stand-ins are forgiving about which calls exist, so `Headless/AgainstUnity/run.sh` compiles the game, as the Editor and as a player, against Unity's own published C# source (fetched to `~/.cache/gemtd-unity`; it's reference-only, never copy it into the repo). Run it after using a Unity call that's new to the project. It still isn't a run in Unity.

In the Editor, `Tools > GemTD > Set Up Project` and `Check The Look` are the first stops. With the Editor's project files present, `dotnet build "Assembly-CSharp.csproj"` also checks for compile errors: scope it to that project, and delete `obj`/`bin` first (`--no-incremental` works too), because an incremental build here has repeatedly reported 0 errors when there were some. New `.cs` files and packages need an Editor reload before it sees them.

Three older smoke tests under `Tools/TowerDefence/` run in the Editor: `Run Event Chain Smoke Test`, `Run Map Smoke Test`, `Run Loop Smoke Test`.

## Architecture

### Entity system

`Entity` (`TowerDefence/Entity/Entity.cs`) is the base simulation object for anything alive in combat — owns `StatBlock`/`ElementBlock`, `Tags`, lists of `Buffs`/`Skills`/`Statuses`/`TowerAuras`/`MonsterAuras`, and a large set of events looked up by `TriggerType` (`GetEvent`/`SubscribeEvent`/`RaiseEvent`) rather than one field per event. `EntityController : MonoBehaviour` is the Unity-side wrapper (owns an `Entity`, registers it into `EntityManager`'s Position Registry); `Monster`/`Tower : Entity`, specialized through `MonsterPlan`/`TowerPlan` data rather than code.

**Global event bus**: `Util.Events.EntityEventBus` (static, no bookkeeping) is what `Entity.RaiseEvent` publishes every single event onto. Two ways to subscribe: `Subscribe(TriggerType, handler)` (only invoked for that exact type — what `EntityWaveManager`/`BattleTracker` use, since they each only ever cared about one or two TriggerTypes and used to run-then-bail on every other event in the game) and `OnAnyEvent` (genuinely global observers that want *everything* unfiltered — `GameManager`'s event-count tally, `EntityManager`'s own `recentEvents`/`eventCounts` bookkeeping; a real requirement for those two, not a filtering gap). `Util.Events.PlayerEventBus` is the same shape for Player-meta events — stub, nothing publishes to it yet.

### Skills / Effects / Triggers / StatMods

**game event → `RaiseEvent` → `EntityEventBus.Publish` (global) + `WrappedAction` (per-skill, via the Entity's own `TriggerType` dictionary) → `EffectController.ApplyAction` → `IActionHandler`.**

- **`Trigger`**/**`TriggerContext`** — `Trigger` is *when* (data only); `TriggerContext` is one flat payload class carrying every optional field (`Entity`, `Target`, `Stat`, `Damage`, `Source`, `SourcePosition`/`TargetPosition`, ...) any event might need — a per-TriggerType context hierarchy was tried before and abandoned (see the commented-out interfaces at the bottom of `TriggerContext.cs`).
- **`Effect`** bundles `Triggers` + `Conditions` + `Actions`, each a `[SerializeReference] List<I...>` (Unity can't serialize through a plain interface reference at all). **Every concrete `IAction`/`ICondition`/`ITrigger` implementation needs its own `[Serializable]`** — inheriting it from a `[Serializable]` base (`Action`, `Condition`) is not enough, since `SerializeReference` keys off `obj.GetType()`. Forgetting it on a new subclass doesn't fail loudly: content built and tested in the same Editor session looks fine, then silently loses that subclass's extra fields (falls back to the base class) on the next domain reload — this exact bug shipped once (`ProjectileAction`/`SpawnAction`/every `Condition` subclass), caught only when a rebuilt Tower's `ProjectileAction.Plan` came back null. Conditions are evaluated by `Util.Game.EntityUtil.Check` (the one place `ICondition`s are evaluated — not on `Condition` itself).
- **`Action`/`IActionHandler`** — `Action` is one pigeon-holed data class (`ActionType` discriminator + per-type fields); handlers live under `Effects/Types/Attack/`, `.../Stat/`, `.../Spawn/`, dispatched by `EffectController.ActionHandlers`. Implemented so far: `Stat`, `Damage`, `Reflect`, `Revenge`, `Projectile`, `ApplyBuff`, `Spawn` (`SpawnAction.SpawnSelf` spawns a scaled-down copy of whatever Entity triggered it — e.g. a Slime "splits on death" — rather than a fixed `MonsterPlan`, so one SkillPlan asset works unchanged across species; gated by `CounterType.SplitDepth`, see Conditions below).
- **Conditions** gained a generic **Counter**: `ConditionType.Counter`/`CounterCondition` + `Entity.GetCounter`/`SetCounter`/`IncrementCounter(CounterType)` — an author/handler-settable per-Entity int (unlike `Mileage`, which only ever accumulates). `CounterType.SplitDepth` is the only value so far.
- **`WrappedAction`** subscribes a handler onto an Entity event or a periodic `CountdownTimer`, remembering which `Skill` owns it (`Ref`) for later detach; its `Invoke` also stamps `TriggerContext.Source` with that skill if nothing more specific already set it — this is how `Damage.Source` (and battle-tracking/attribution) ever gets populated.
- **`Skill.RegisterCallbacks()`/`Deregister()`** are the *only* place a Skill/Buff goes live/dies — each also calls `ApplyPassive()`/`UnapplyPassive()` (see StatMods below), so registering/deregistering a Skill is the single action that wires triggers **and** stat contributions together. Everything is wired onto the Skill's **`Bearer`** (who it lives on), which is its `Caster` unless another Entity granted it — a received Aura or a debuff acts on whoever has it, while `Caster` stays who gets the credit. `Entity.RegisterSkill`/`DeregisterSkill` are the canonical entry points (`RegisterSkills()` runs once, at Spawn, over InitSkills/Buffs/Statuses/Auras).
- **`Buff : Skill`** adds `Duration`/`Time` (ticked from `Entity.Tick`) and fires `OnExpired` once `Time >= Duration`; `Entity.ApplyBuff` subscribes to that and cleanses itself. The same Buff (Plan identity) re-applied refreshes `Time`, it never double-applies. `Buff.Create(plan, caster)` is the one place a runtime object gets built from a `BuffPlan` (both `Entity`'s `InitBuffs` and `ApplyBuffActionHandler` route through it) — returns a real `Aura` if `plan.IsAura`, a plain `Buff` otherwise.
- **Aura propagation** (`Aura.cs`/`AuraPropagationService.cs`) — `AuraPropagationService` tracks only entities that own a live (non-instance) Aura, and every `0.25s` makes one spatial query per source covering every Aura it owns; `PropagateNow()` does a round at once, for changes made while frozen. Each `Aura` decides who it's for (`Accepts`: `BuffPlan.AuraTargets`, then `Effect.TargetConditions`) and does its own enter/exit bookkeeping. A recipient gets an `IsInstance=true` copy via `Entity.ApplyAuraInstance`, held in `TowerAuras`/`MonsterAuras` by who cast it. Of several copies of one Aura only the strongest (`Value`) is live; the rest wait and take over when it goes. Leaving Range cleanses it, or starts `BuffPlan.AuraLingerDuration`; a source that leaves play takes its Aura with it (`RevokeAll`). `AuraSpreading` is still an unbuilt stub.
- **Statuses** (`StatusBlock.cs`, `Entity.ApplyStatus`/`ContainStatus`/`StatusStrength`) — Burn, Poison, Slow, Freeze, Stun, Blind, Curse, Weak (armour broken) and Knockback, with the rules in one place: one copy per inflictor; damage adds up, weakening takes the strongest up to a cap, control (freeze/stun) can't be extended, is followed by immunity and tires the target so nothing is held for good. `Monster.StatusResist` scales or blocks each. They're not Buffs on the `Buffs` list and don't go through `BuffStackType`. Numbers are in `Game/Gems/BalanceGems.cs`. Status damage carries `Tag.OverTime` and raises `OnDOT`, not `OnHit`.
- **StatMods** (`Entity/Stats/StatMod.cs`) — `IStatMod` (`StatType`, `ddouble Value`, `Operation`, `Source`) is how *any* source (a Skill's Passives, Foundry, a direct `ActionType.Stat`) permanently modifies a stat. Registered into `Entity`'s own `Dictionary<StatType, List<IStatMod>>` (not on `StatBlock`/`Stat`) alongside a dirty-flag set; `Entity.GetStat(type)` only recomputes (`Util.Game.EntityUtil.ApplyStatMods` — Add mods, then the sum of all Percent, then Multiply, then Exponent, bucketed by `Operation` so result order is independent of registration order) when that `StatType` is dirty, otherwise it's a cached O(1) read. `ActionType.Stat` mods are permanent (no owner ever deregisters them); a Buff's Passive-driven mods are removed automatically when the Buff expires/is cleansed.
- **`IEnhancementSystem`** (`Player/EnhancementSystem.cs`) — shared contract for Player-owned systems that lastingly modify Entities: `GetMods(IEntity)` answers "what do you give this one right now?", which may depend on its element, type, level or place. `EntityManager` applies the answers at spawn (`ApplyEnhancements`) and again to everything in play on `MarkEnhancementsDirty`, taking the old mods off first, so an upgrade reaches live gems at once and never counts twice. The forges are the systems so far (see Forges below); `IGemEnhancement` is the variant that can also answer for a stored gem (`GemBonuses`).

### Stats system

`Stat` (`Base`, `Value`, both set equal at construction) → `DepletableStat` (`Current`/`Deplete`) → `RegenerableStat` (`Regeneration`/`Tick`/`Rest`). `StatBlock` is the per-entity raw storage (`GetStat`/`GetBase`/`SetStat`/`SetBase`/`GetCurrent`) — it no longer decides what a stat's *effective* value is on its own; `Entity.GetStat` (StatMods layered on `GetBase`) is the authoritative read.

`ddouble` (`Util/Maths/MathsLib.cs`) is the incremental-scale `(Mantissa, Exponent, Precision)` struct used everywhere a game-balance number needs range beyond `double`. `+`/`-`/`*`/`/`/`^`(power) all operate on mantissa/exponent directly and are safe at extreme scale (`^` was fixed to use the exponent operand's *full* value, not just its mantissa — safe well past `1e100`). `MathsLib.Exp`/`Log10`/`Ln`/`Log` are similarly mantissa/exponent-safe (never overflow through a `double` intermediate); `Sin`/`Cos`/`Tan` are plain `double`-conversion wrappers, deliberately *not* safe for astronomical inputs (trig of a googol-scale angle isn't a meaningful game value). `PrettyPrint()` is the human-facing formatter (plain+commas below a million, `K`/`M`/`B`/`T`/... above) — distinct from `ToString()`, which is mantissa-e-exponent and meant for huge currency displays. Mantissas aren't normalised after arithmetic (20 can be stored as (2, 1) or (1, 1.301)), so compare with `==`/`<`, never field by field. 0 is `(0, 0)` and negatives carry their sign on the mantissa - both used to convert to NaN, which got baked into two example assets. `ddouble.ZERO` is a `static` field, not a compile-time constant — use `default(ddouble)` for a zero-valued default parameter.

### Manager layer

`GameManager` (singleton `MonoBehaviour`) owns `Player` and `WorldProgress`, subscribes to `EntityEventBus` in `Start()` and re-broadcasts as its own named events (`OnMonsterDeath`, `OnMonsterHit`, ...) — the triggerer never knows GameManager exists; also where Monster-death Gold gets awarded and one of `DamageCalculator`'s roots (`IDamageModifier`). `EntityManager` is the entity registry/wiring hub + Position Registry (`IEntity ↔ Transform`, since plain-C# `Entity` carries no position itself) + the Enhancement cache above + `GetAllEntities()` (a snapshot list `TickManager` ticks every fixed step). `EntityWaveManager` is *the spawner* — it plays out the waves it's given (the game's come from `WaveComposer` through `RunLoop`; the old demo's from `WaveUtil.ENEMIETRIX`) and calls `EntityManager.SpawnMonster`; exposes `MonstersRemainingToSpawn`/`MonstersAlive` (decremented on either `OnDeath` or `OnReached` — see Map below). In the game `RunLoop` sits above it; `RoundManager` does the same job for the old demo only.

`TowerDefence.Manager.TickManager` (singleton) is the global fixed-timestep tick loop — drives every registered Entity's `Tick(dt)` plus a public `static event Action<float> OnTick` for anything else needing the same synced dt (Monster movement subscribes here), all from `FixedUpdate` rather than `Update`/`Time.deltaTime` specifically so a step is the same size regardless of render framerate. `Frozen` and `Speed` (steps per `FixedUpdate`) live here, `Elapsed` is the clock cooldowns compare against, and `Step(dt)` can be called directly to fast-forward. `GameBootstrap` creates it.

`Util.Game.EntityUtil` is pure calculation from parameters only (no manager/singleton reaches) — condition checking, `ApplyStatMods`, DPS estimate, `Mitigate` (diminishing-returns defence formula — `Entity.ApplyDamage` picks `Defence` vs `MagicResist` by whether the hit carries `Tag.Magic`, same reading the Nullifier absorb step already used). `Util.Game.BattleTracker` aggregates damage-by-(attacker, skill) off `EntityEventBus` for a battle-report readout, plus `GetDPS()` (total tracked damage / seconds since the last `Reset()`).

### Gems and firing

`Game/GemTable*.cs` holds the 117 gems as `GemDef` rows; `GemFactory` turns an owned `GemInstance` into a live `Tower` (`Tower.Gem`) and keeps it in step (`ApplyLevel`, `Move`, `Remove`) without rebuilding it. `CombatLoop` is the one `TickManager.OnTick` subscriber for everything that shoots: it refreshes `Battlefield` (every Monster's position, read once per step — look for targets there, not in `EntityManager.GetEntitiesInRange`), gives each `TowerController` its turn, then moves every shot. `TowerController` charges attacks at `AttackSpeed` and picks a target; `Tower.Weapon` (`IWeapon`, `GemWeapon` for gems) delivers it. Projectiles are pooled (`ProjectileController.Rent`) and drawn between steps by `Update`, which decides nothing. A gem's extra behaviour is a `GemSpecial` (`Game/Gems/GemSpecials.cs`), named by `GemDef.Special`.

After changing a row of the gem table, run `Headless/run.sh GemsBalanceTest tune <gem ids>`: it measures what the gem is worth to a team and prints the `Power` that puts it level with its tier.

### Runs and death

`RunLoop` (`Game/Board/RunLoop.cs`, `Game.Run`) is the game's run: the Core's health, waves, rounds and stages, freezing, speed, farming, travel, defeat. An enemy that reaches the Core costs it health; at 0 the field is cleared, `GameEvents.Defeated` fires and the stage waits to be started again. (`RunState`, `GameManager.Run`, is the old demo's version with Lives.)

`Entity.ApplyDamage` calls `Die()` when Health hits 0. `HasLeftField`/`LeaveField()` is the one "out of play" flag (killed, leaked, fused, cleared), so nothing can pay out or leak twice in the frame before its GameObject is destroyed. `EntityManager.Despawn` removes an Entity without killing it (no OnDeath, no Gold). `EntityWaveManager` instantiates wave Monsters from `MonsterPlan.Prefab` and walks them along the routes given to `SetRoutes`; split-on-death copies join their parent's wave and carry on along its path.

### Map / Pathfinding

`TowerDefence/Map/`: `MapPlan` (asset, raw placeholder-format string + `LaneAssignments`) → `MapGenerator.LoadMap` → `Map` (pure grid data, `TileType`: `Floor`/`Wall`/`Buildable`/`Source`/`Destination`) → `MapGenerator.BuildGamespace` (visual tiles — one shared `TilePrefab` instantiated per cell, tinted per `TileColors`, not a prefab per `TileType`) — same data/visual split as Entity/EntityController. `MapGenerator.GenerateRandomMap` procedurally carves an alternative to a hand-authored `MapPlan`.

`PathUtil.FindAllPaths` resolves every Source to a route via Dijkstra; a Source/Destination's `TileData.Lane` (`int?`) makes this general beyond one Source/Destination pair — untagged (`null`) Sources/Destinations share one any-to-any pool, a numbered Lane pairs *only* with the same number (no fallback). `MapGenerator.BuildPaths` converts the result to world-space `Dictionary<Vector2Int, List<Node>>` (keyed by Source position) — a spawner hands the whole `List<Node>` to `MonsterController.SetPath`, which walks it via `TickManager.OnTick` (fixed-step, so movement is framerate-independent the same way Entity.Tick is) and raises `TriggerType.OnReached` on arrival (distinct from `OnDeath` — reaching the Destination isn't being killed). `MonsterController.RemainingNodes` (Nodes left before the Destination) is what `TowerController`'s `Targetting.distance` sorts candidates by — reached via `EntityManager.GetTransform(entity).GetComponent<MonsterController>()`, since the Tower only ever holds the plain-C# `IEntity`, not the Component.

### Fusion

The game's fusion is `Gems/Fusion.cs`: recipes come from `GemDef.Recipe` and `AltRecipe` (which spends a zone trophy), stored and placed gems both count, locked ones never do, and the result keeps the best level that went in, less a little, but never ends up weaker than an ingredient was. (`FusionUtil` and `TowerPlan.ingredients` are the old demo's; it matches by `TowerPlan` reference.)

### Forges

`Player.Forge` (`Player/Forge.cs`) is the base of all nine upgrade systems: a table of `NodeRow`s plus buying, saving and turning levels into bonuses. `Player.Foundry` is the first; the others are in `Game/Forges/`, and `ForgeSet` (`Player.Forges`) holds one of each. `ForgeSet.Install()` puts them into play and may be called again safely.

- A row declares its price (`Price`), its value per level (`Curve`) and what it touches: `Stat` with an optional `Per` (how many times over this gem gets it) becomes a StatMod; `When` (how much applies to this hit) goes through the damage-modifier tree. One or the other, never both. The conditions are in `Share.cs`.
- Only what a table can't say is code: `Attunement` (best of a gem's two elements), `GemCutter` (one line per gem type, made on demand; `Nodes` lists only the types on the board or pinned), `Runeforge` (a gem's `Runes` list is the only record of who wears what), `ResearchLab` (each project gets its start and finish time when queued, so the queue needs no running game).
- `StatCaps` limits attack speed, range and crit chance inside `Entity.GetStat`, after every bonus from anywhere.
- Tuning: `Docs/balance/power-budget.md`, checked by `Headless/run.sh ForgesYearTest`.

### The old demo

`MvpDemoSpawner`, `HudDisplay`, `UpgradeMenu`, `MainMenu`, `RoundManager`, `RunState`, `TowerUpgradeUtil`, `Player.Mulligan` and `Assets/Examples/` are the prototype from before `Game/`: an IMGUI test bench that spawns example assets. The game doesn't use them. They still work for trying one Entity or Skill by itself: open an empty scene and run `Tools/TowerDefence/Set Up Demo In Open Scene`. `BasicMonster`/`BasicTower` also run by themselves when dropped into any scene (`DefaultPlan`). Don't build game features on them.

`Util.Debug.LogManager.Instance` creates itself when first used and mirrors everything to Unity's Console.

### In-Editor tooling

`Tools/TowerDefence/Entity Data` (`Assets/Scripts/Editor/EntityDataWindow.cs`) is a UI Toolkit `EditorWindow`: lists every `IPlan`-implementing type via `TypeCache` reflection (so any new `IXPlan` — Monster/Tower/Skill/Buff/Map/future Quest/Recipe/Artefact — shows up automatically, searchable by asset name, with no editor-code change needed), and edits the selected asset through a live `SerializedObject`/`InspectorElement` binding — edits are real edits to the `.asset` file, not a separate copy. `Tools/TowerDefence/Run Event Chain Smoke Test` (`EntityEventChainSmokeTest.cs`) exercises the Entity/Skill/Trigger/Damage pipeline end to end with no scene/Play Mode required. `Tools/TowerDefence/Run Map Smoke Test` (`MapSmokeTest.cs`) does the same for `TowerDefence.Map` — string parsing, Dijkstra connectivity, Lane pairing, `MapPlan.LaneAssignments`, the random generator, and world-space `Node` positions — logging PASS/FAIL per section rather than needing tiles eyeballed in the Scene view.

`Tools/TowerDefence/Generate Example Content` (`ExampleContentGenerator.cs`) builds every example asset under `Assets/Examples/` in one pass: monsters (Slimey — has `SplitOnDeath`, DireWolf), 5 basic Towers + 2 fusion-result Towers (Opal = Ruby+Sapphire+Emerald, Garnet = Topaz+Amethyst+Ruby — see Fusion above), their projectiles/skills, a 16×16 `TestMap` (generated via `GenerateSerpentineMapRaw`, not hand-typed — width-1 corridor, Source fixed at (1,1)), the shared `MapContainer` prefab (generic, not test-specific) + one `TilePrefab`, and a full 20×20 first-Stage `WaveUtil.ENEMIETRIX[Forest]` (formulaic pacing, not tuned). Only the old demo uses any of it. Re-run after a domain reload: `WaveUtil.ENEMIETRIX` is a plain static `Dictionary`.

### Naming convention

Design-time data classes are `I<X>Plan : IPlan` (`IEntityPlan`, `IPlan` itself giving `Guid`/`Name`) — not `<X>Data`. New Plan types should follow this so they're picked up uniformly (including by the Entity Data window above).

### Known gaps (worth checking before assuming something works)

- `AuraSpreading` (an aura-satellite relaying its Aura further outward) is still an unbuilt stub — only a source's own non-instance Aura ever propagates.
- `RaceCondition`'s constructors are empty (never stored which Race/Type to check) and `ConditionType.Race` isn't handled in `EntityUtil.Check` either. (Auras have `BuffPlan.AuraTargets` for "Towers only".)
- `StatActionHandler`'s permanent mods and Foundry/Passive mods share one registry now, but anything still calling `StatBlock` mutation methods directly bypasses the dirty-flag cache.
- `TowerPlan.rank`/`NextRank`/`PreviousRank`, `ArtefactCollection` and `PlayerSkills` are leftovers from an earlier prototype: nothing reads them. A gem's tier comes from `GemDef.Tier`.
