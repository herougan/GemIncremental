# UI design

Phone portrait first (390 x 844), then phone landscape and desktop (1920 x 1080). One tree, two arrangements.

## The idea
A **jeweller's wooden toy box**. Panels are golden beech with a thick painted lip you can press. Gems always sit in dark felt wells, because a dark, cool, slightly green ground is the one that ruby, topaz, emerald and amethyst all stand out from. Actions are painted enamel, and each paint has one meaning.

The memorable part is the **bead rail**: a stage is ten rounds, so it's an abacus of ten beads. Cleared beads sit left, coming ones right, and the bead for the current round slides across the gap one step per wave. Progress is read from position, not colour. The tenth bead is bigger: that's the boss. The same rail shows the seven-day streak and small counts in quests. Everything else stays quiet.

## Where things are
| Place | What | Always there? |
|---|---|---|
| Top | Purse (gold, dust, prisms), menu. Below it the plaque: zone, stage, bead rail, Core health | Purse stays visible over every sheet, because sheets have prices |
| Middle | The battlefield. Nothing opaque sits on it but small chips at its lower edge: speed, Push or Farm, and "Pick a gem" when one waits | Yes |
| Tray | Rocks, then stored gems in felt wells, then "4 of 4 placed" | Yes; hidden behind a sheet on phones |
| Bar | Gems, Fuse, **the big button**, Forges, Goals | Yes |

**The big button** is the screen's one primary action and never moves: *Start*, then *Freeze*, then *Resume*, or *Try again* after a defeat.

- **Tall** (portrait): the bar is at the bottom, and sheets rise above it. Small sheets (one gem) take half the height so the gem on the field stays in view; big ones stop under the purse.
- **Wide** (landscape, desktop): the bar becomes a rail at the right edge, under the right thumb. Sheets dock beside it, 360 to 440 wide, and the field keeps the rest.
- `GameUi.FieldViewport` gives the part of the screen the camera should fit the board into.

## Screens
| Opens from | Screens |
|---|---|
| Bar | Gems (storage and placed), Fuse (Ready, One away, All recipes), Forges (hub, forge; special parts in Gem Cutter, Runeforge, Research), Goals (Today with the daily gem, Week, Achievements) |
| A gem anywhere | Gem sheet: stats, level up, sockets, target rule, recipes it's used in, lock, scrap |
| Menu | Travel (zones and stages), Collection, Bestiary, Settings |
| The game itself, as cards | While you were away, Today's gem, Pick a gem, Zone cleared, The Core broke |

Cards queue: one at a time, never during a drag. "Pick a gem" waits as a chip, since rounds carry on without it.

## Flows
**First two minutes.** Start with one gem in the tray and the big button. The guide points at the gem, then at lit tiles, then at *Start*. Fuse appears in the bar with the second gem, Forges after the first cleared round, Goals after the second. Speed and Farm appear when they first do something, dust and prisms with the first one earned. The guide is one line beside a ring, driven by `IQuests.Journey`; it never blocks a tap.

**Daily check-in, two minutes.** Open: *While you were away* (Collect), *Today's gem* (Take it). Badges then show what's worth a tap: Forges when something is affordable or research is done, Fuse when something is ready, Goals when a reward waits (*Take all*). Switch to Farm, leave. Every primary button on this path is at the same spot.

**Rearranging while frozen.** *Freeze* puts an icy frame round the field. Drag from the tray, or drag a gem on the field; valid tiles light up, with a dot in each so it isn't colour alone. The gem floats above the finger and snaps to the nearest tile. Over a refused tile the reason is written beside the gem. Drop on a gem to swap, on the tray to store. Tapping a gem and then a tile does the same without dragging. *Rocks* turns taps into rocks: the present route is drawn solid, the route with the rock dashed, and a refusal says why. *Resume* when done. All of it also works unfrozen.

**Fusing.** *Ready* shows each result with its ingredients. *Fuse* on a simple one is one tap; if a placed gem would be used, a line says where the result lands and lets you change it. *One away* names the missing gem and how to get it, so there's always a next step. Locked gems are never offered. Twelve gems have a second recipe that spends a zone trophy; the tree shows either, and *Ready* and *One away* count both.

## Rules
- Touch targets at least 44 x 44. Frequent actions in the lower half.
- Feedback in the same frame as the tap: buttons drop onto their lip, numbers change at once.
- Close is top right of a sheet, cost is on the button that spends it, confirm is bottom right with cancel to its left.
- A button that can't be used stays readable and says why ("Needs 340 more dust").
- Scrap, melt and import confirm in place; wipe asks for the word to be typed.
- State has a shape, word or position as well as a colour. Badges have numbers.
- Text and icons meet WCAG AA on their ground (body at least 4.5:1).
- **Calm motion** (setting): no movement beyond fades of 100 ms, no confetti, no shaking numbers.
- Numbers: 1,234, then 12.3K, 4.56M, 7.8B, 9T, aa, ab; or scientific. Digits all have one width.
- Safe areas pad the whole HUD. UI size can be set from 90% to 130%.

## Visual system
**Type.** *Caprasimo* for names and headings, 17 to 30: soft and heavy like lettering on old toy boxes. *M PLUS Rounded 1c*, 500 and 800, for everything else, 12 to 17. Both are OFL and have digits of equal width.

| Token | Value | Use |
|---|---|---|
| beech / birch | `#EDC68C` / `#FBE6BF` | panel / raised row or card |
| bark | `#9A6431` | lips, edges, dividers |
| ink / ink-soft | `#3B2218` / `#6A4327` | text (9.1:1) / secondary (5.3:1) on beech |
| felt / felt-deep | `#1D4046` / `#12292E` | wells, tray, bar / inner shade |
| cream | `#FFF3D9` | text on felt (10.2:1) and on enamel |
| go | `#1F7A45` | spend, start, take, "you can" |
| frost | `#2368C4` | freeze and everything frozen, selection |
| flag | `#FFC531` | something waits for you |
| stop | `#BF332B` | destroy, danger, Core damage |

Elements each have a colour on felt and a symbol: fire, ice, nature, electric, dark, light, earth, water, metal, gold, poison, wind. Runes show rarity by name and pips.

**Space.** Steps of 4: 4, 8, 12, 16, 24. **Radius** by role: wells 14, rows 12, buttons 12, sheets 22, the big button round. **Lip** 4 on buttons, 6 on sheets. No blurred shadows.

**Motion.** Sheets 160 ms, buttons 60 ms, one overshoot allowed on a gem landing. Confetti of up to 18 chips for a fusion, a new gem type and a zone.

## Files
`Assets/Resources/UI/gem.uss` is the only stylesheet. `tools/build_prototype.py` translates it for the browser, so the prototype and the game share it. `tools/shoot.py` takes the screenshots; `tools/check_uss.py` refuses anything Unity 6 doesn't support. The real C# interface can be dumped to HTML by its test and photographed the same way (`tools/shoot_unity.py`, `screens/unity_*.jpg`). `tools/check_api.py` compares the headless stand-in with Unity's own source.

`GameUi.Create()` builds it all; `Resources/UI/theme.tss` is Unity's default theme plus `gem.uss`. An editor script makes `Resources/UI/panel.asset` on first open, so that builds include UI Toolkit's shaders. Icons are listed in `icons.txt`; a missing one is a short word or nothing, and a missing gem picture is a cut stone drawn in its colours.
