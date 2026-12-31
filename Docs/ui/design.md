# UI design

The computer first (1600 x 900 units, a 1920 x 1080 window). It's what the game is designed for, judged by and shown on. The same tree folds up for a small window, a tablet, a handheld and an upright phone.

## The idea
A **jeweller's wooden toy box**. Panels are golden beech with a thick painted lip you can press. Gems always sit in dark felt wells, because a dark, cool, slightly green ground is the one that ruby, topaz, emerald and amethyst all stand out from. Actions are painted enamel, and each paint has one meaning.

The memorable part is the **bead rail**: a stage is twenty rounds, so it's an abacus of twenty beads. Cleared beads sit left, coming ones right, and the bead for the current round slides across the gap one step per wave. Progress is read from position, not colour. The last bead is bigger: that's the boss. The same rail shows the seven-day streak and small counts in quests. Everything else stays quiet.

## Where things are
Three columns, and nothing you use every minute is behind a click.

| Place | What |
|---|---|
| Left, `Side` (228 to 290 wide) | The purse. Then how it's all going: who comes next, today's goals (a finished one is taken right there), the machines, which gem does the damage. At the foot the fight's buttons: **the big button**, 1x 2x 3x, Push or Farm |
| Middle | The plaque (zone, stage, bead rail, Core health), the battlefield, the tray (rocks, stored gems, "6 of 7 placed") |
| Right, 404 to 540 wide | The tabs: Gems, Fuse, Forges, Goals, menu. Below them the panel, which is **never empty**: with nothing asked for, it holds the last forge used. All nine forges are a strip at its top, one click apart |

- Collection and Bestiary are things to read, so they cover the middle as well (`Sheet.Broad`).
- A mouse gets more: resting on a thing explains it (`Tips`), resting on a gem draws its range, a right click puts down what's held or closes. Nothing may be said in a tip only, since a finger can't rest.
- Keys are printed on what they press: Space, 1 2 3, G F E Q, and T C B N for travel, collection, bestiary, next door.
- **The big button** is the screen's one primary action and never moves: *Start*, then *Freeze*, then *Resume*, or *Try again* after a defeat.

### Folding up
`GameUi` measures the screen in units (a monitor is 800 to 900 high whatever its pixels) and sets classes on `.app`:

| Class | When | What changes |
|---|---|---|
| `desk` | 1180 or wider and not low | The three columns above |
| `wide` | Lying, computers too | Without `desk`: no left column. The tabs become a rail at the right edge, sheets dock beside it, purse and plaque go to the top |
| `short` | A phone or handheld on its side | The tray becomes a column at the left |
| `tall` | Upright | Bar at the bottom. Small sheets rise to half the height, big ones stop under the purse |
| `snug` | Not quite wide enough for its layout | Key caps on the tabs and the stage number on the plaque go |

What the left column says is, on the small ones, in the sheets its headings open. `GameUi.FieldViewport` gives the part of the screen the camera should fit the board into.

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
- Touch targets at least 44 x 44 on anything a finger uses. The computer's tabs may be 40.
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
`Assets/Resources/UI/gem.uss` is the only stylesheet. `tools/build_prototype.py` translates it for the browser, so the prototype and the game share it. `tools/shoot.py` takes the screenshots; `tools/check_uss.py` refuses anything Unity 6 doesn't support. The real C# interface is dumped to HTML by its test at every size and photographed the same way (`tools/shoot_unity.py`): look at the `desktop_` pictures first, then `laptop_`, `ultrawide_`, `tablet_`, `deck_` and `phone_`. `tools/check_api.py` compares the headless stand-in with Unity's own source.

`GameUi.Create()` builds it all; `Resources/UI/theme.tss` is Unity's default theme plus `gem.uss`. An editor script makes `Resources/UI/panel.asset` on first open, so that builds include UI Toolkit's shaders. Icons are listed in `icons.txt`; a missing one is a short word or nothing, and a missing gem picture is a cut stone drawn in its colours.
