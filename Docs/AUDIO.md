# Audio

`AudioDirector.Boot()` after `Game.Reset()` is all the wiring there is. From then on `GameSounds` turns `GameEvents` into sounds and picks the music from `Game.Run`. Call `Game.Audio?.Sfx(name)` yourself only for what no event covers. A name with no file is silence.

## Who plays what
| Played by itself | From |
|---|---|
| `shot_*`, `hit_*`, `crit`, `death_*`, `boss_death`, `core_hit` | `ShotFired`, `HitLanded`, `EnemyKilled`, `EnemyLeaked` |
| `signal_*`: `warn summon shield heal rage disable vanish` | `EnemySignal` |
| `wave_start`, `round_clear`, `stage_clear`, `core_break`, `boss_arrive` | round and defeat events, `Run` |
| `gem_place`, `gem_store`, `gem_scrap`, `level_up`, `fuse_*`, `discover`, `daily_gem` | gem events, the board |
| `rock_place`, `rock_remove`, `freeze_on`, `freeze_off`, `speed_*` | events, `Board`, `Run` |
| `buy`, `research_done`, `rune_craft` and rarity, `goal_done`, `claim`, `coins`, `prism` | forge, rune, goal events, `Wallet` |
| Music: `menu` until the first fight, `zone_<id>`, `boss` for a zone boss; `victory`, `defeat`, `zone_unlock` on top | `Run` and events |

| For the UI to play | When |
|---|---|
| `tap`, `toggle`, `open`, `close` | any button, a switch, a panel opening or closing |
| `gem_pickup`, `gem_swap` | a gem lifted, or two changing places |
| `refuse`, `error` | a move that isn't allowed (say why too), something that went wrong |

`shot_`/`hit_` end in the element (`fire ice nature electric dark light earth metal water poison gold none`), `death_` in the enemy's `body`, `rune_` in `common uncommon rare epic legendary`, `fuse_` in `small` (tiers 1 to 3), `big` (4, 5) or `grand` (6, 7), `speed_` in `slow mid fast`.

`GemWeapon.Fire` raises `ShotFired` once per attack, however many shots are in it.

## Changing the mix
Loudness, limits and ducking are one table: `SfxRules.cs`. Files are peak-normalised and measured, so the table says how loud a sound comes across, not how much to turn its file down. Sliders go in `Game.Audio.MusicVolume` and `SfxVolume` (0 to 1, saved in PlayerPrefs).

## Changing a sound or a tune
Everything is generated from `ArtSource/audio/`; see the README there. Import settings are in `Scripts/Editor/AudioImport.cs` and overrule the Inspector.
