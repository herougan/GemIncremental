# Gem turrets

Everything here is generated. Change a design, run the pipeline, commit the results.

    python3 build.py --export                       # Assets/Resources/Art/Gems/<id>.fbx
    flock -o /tmp/heavy.lock python3 build.py --render --part 1/4   # Assets/Resources/Icons/Gems/<id>.png, in four parts
    python3 sheets.py                               # contact sheets in Docs/art/
    python3 check.py --table                        # reads the shipped files back and checks them
    python3 ../../Headless/make_meta.py

Needs Blender as a Python module (`import bpy`, 5.x), numpy and Pillow. `--ids a,b` or `--tier n` narrows any step.
`gameview.py` is a small software renderer for quick looks: `python3 gameview.py /tmp/look --el 56 tier:3`, then `sheet.py`.

| File | What |
|---|---|
| `gemlib.py` | Mesh toolkit: cuts made from facet planes, two-sided lenses over any outline, crystals, tubes, bevels, ornaments, painting |
| `plinths.py` | Element palettes, rim ornaments, the seven tier bases |
| `designs_t*.py` | One function per gem, registered with `@gem(id, ...)` (options in `registry.py`) |
| `parts.py`, `designs_parts.py` | Gems put together from a cut and an ornament: one line of `cut:n;ornament;#colour` each |
| `build.py` | Fits each stone to its tier, removes unseen faces, exports, renders |

## What the models promise
- Two objects, `Base` and `Gem`, no parents, no rotation, scale 1. `Gem` has its origin at its own centre, on the axis it spins around.
- 1 unit is 1 tile. Y up, front towards +Z. Nothing reaches further than 0.45 from the axis, spinning or not.
- Materials by role: `Gem`, `Metal`, `Stone`, `Glow`; one to three per model. With glow and metal both present, dressed stone counts as `Metal`.
- The real colour is in the vertex colours (sRGB values, like the enemy and environment models). Each material's own colour is the average for that role, so a stock shader looks sensible too.
- Faces that no camera above the board can see are removed. Seen from underneath, a model is open.

## House style
Facets are painted light above and deep below, each a little different, and every edge has a bright bevel, so a stone reads
as cut even without reflections. The inlay under the stone is deep, or bright under the dark ones, to keep the outline clear from above.
Tier shows in the base: rock, sandstone, bronze on tinted stone, silver on dark stone, gold on the element's colour, gold on black
with four piers, and an eight-pointed dais. Trophies stand on a piece of their zone.
