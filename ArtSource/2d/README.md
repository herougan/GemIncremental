# Icons, splash art, logo and app icon

Everything here is generated. Change a drawing or a scene, run its step, look at the result, commit it.

    python3 icons.py                                   # Assets/Resources/Icons/UI/*.png and Docs/art/icons.jpg
    python3 icons.py --try gem,fuse                    # a proof at 84, 40, 24 and 15 px on beech and on felt
    python3 logo.py                                    # Assets/Resources/Logo/logo_{wide,stacked}.png
    python3 splash.py sketch zone_ice --fast           # a scene in seconds, no Cycles and no lock
    flock -o /tmp/heavy.lock python3 splash.py render all --missing   # Cycles; run again while it exits with 3
    python3 splash.py paint all                        # Assets/Resources/Splash/<name>.jpg, <name>_p.jpg, app_icon.png, Assets/AppIcon/
    python3 splash.py sheet                            # Docs/art/splash.jpg
    python3 metas.py; python3 ../../Headless/make_meta.py; python3 check.py

Needs `bpy` 5.x, `skia-python`, `OpenEXR`, `opencv-python`, `numba`, `numpy` and `Pillow`. Renders go to `/tmp/a2d/splash` (`--work` changes it).

| File | What |
|---|---|
| `pen.py`, `icon_set.py` | The drawing kit and one function per icon, on a 24 grid |
| `stage.py` | Puts the game's own models on a set, poses and lights them, renders colour, distance and masks |
| `sketch.py` | The same picture from a small rasteriser, for composing |
| `scenes.py` | One set and one painting per splash picture |
| `paint.py` | Sky, haze, light shafts, rim light, grading and the brushwork |
| `check.py` | Every icon the lists, goal tables and forges name; sizes, transparency, weight |

## Icons
White with the drawing in the alpha channel, because gem.uss tints them. A shape is solid, half (a second tone, 50% alpha) or a
gap; that holds on light wood and on dark felt. Only `gold`, `dust` and `prism` have colours of their own.
A new forge upgrade gets its own picture by adding an icon named after its id; without one, `UiNodes.Icon` picks something close.

## Splash pictures
Composed as a square; the wide picture is a band of it, the tall one (`_p`) its middle column. The interface writes a zone's name
on a plate over the lower middle, and shows victory and defeat as a 3:1 strip: keep faces and gems clear of the one and
inside the other (`room` in `scenes.py`). The brush keeps eyes sharp by the masks that `stage.py` renders.

Lettering in the logo is Caprasimo (SIL Open Font License, `Assets/Resources/UI/Fonts/OFL-Caprasimo.txt`).
