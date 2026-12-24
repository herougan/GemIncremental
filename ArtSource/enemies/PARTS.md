# Enemy models: what is in the files

For whoever loads and animates them. `parts.json` beside this file has the same facts per enemy, ready to read by script.

## The file
- `Assets/Resources/Art/Enemies/<id>.fbx`. One empty root named after the enemy, every mesh below it. No rig, no clips, no textures, no UVs.
- Origin at the feet: the lowest point is at y = 0 and the body is centred over x = z = 0. Faces +Z. 1 unit is 1 tile.
- No node has a rotation or scale of its own (all identity), so `localRotation = something` is safe. Remember each part's rest `localPosition` before you move it.
- Flyers and floaters also stand on y = 0. Lift them yourself: `hover` in `parts.json` is a height that suits each one.

## Colour and materials
- The whole colour is in the vertex colours (sRGB, as Blender writes them), with soft shading already baked into corners and undersides. Draw with vertex colour times a **white** base colour.
- The FBX materials carry the average colour of their role, only so that a viewer without vertex colours shows something. Don't multiply the two.
- Materials are named by role. 1 to 4 per model:

| Name | Feel |
|---|---|
| `Skin` `Cloth` `Leaf` `Fur` `Stone` `Wood` `Bone` | matte; one shared material can serve all seven |
| `Shell` `Ice` | matte with a clear highlight |
| `Metal` `Gold` | shiny |
| `Eye` | small sharp highlight |
| `Glow` | unlit or emissive: show the vertex colour as it is |

So the whole roster can share four materials: matte, shiny, eye and glow.

## Parts
Search by name below the root; only the parts a body has are present. `Body` is the parent of everything that rides on it (`Head`, `Arm*`, `Wing*`, `Tail`, most `Rotor*`). Legs, wheels, tracks and serpent segments hang from the root, so bobbing `Body` leaves the feet on the ground. `parts.json` gives every parent.
R is the creature's own right (+X), L its left.

| Name | What it is | How to move it |
|---|---|---|
| `Body` | torso, or the whole creature for blobs | bob, lean, squash. Pivot is at the hips, or on the ground for hoppers, so scaling Y squashes against the floor |
| `Head` | head with its face, hat and horns; a turret on the tank and APC, the flame on `candle_wisp` | nod, look round |
| `HeadL` `HeadR` | `chimera` only: goose and ram | nod out of step with `Head` |
| `ArmL` `ArmR` | arm with whatever it holds; pivot at the shoulder. On `jelly_drifter` two sets of stinging strings | swing about X against the legs |
| `LegL` `LegR` | leg with its foot; pivot at the hip | swing about X, half a turn apart |
| `LegL` `LegR` on insects and crabs | not left and right: two tripods (front and back of one side with the middle of the other), pivot at the middle | yaw +-10 degrees about Y in opposite phase, with a small lift |
| `LegFL` `LegFR` `LegBL` `LegBR` | four-legged creatures | trot: FL with BR, FR with BL. Gallop: front pair, then back pair |
| `LegB` | third foot of `shield_projector` | as the others |
| `WingL` `WingR` | pivot at the shoulder; span runs along X | roll about Z, mirrored |
| `Tail` | pivot at its root | sway about Y |
| `Seg1`..`Segn` | serpent body, `Seg1` next to the head; `Tail` is the last one. Each turns about its own middle | offset X by `A * sin(t - k * i)`; `Head` leads |
| `Seg1` on `jack_in_box` | the spring | stretch Y |
| `WheelL1` `WheelR1`.. | one wheel each, front to back; pivot on the axle | spin about X |
| `TrackL` `TrackR` | tank and miner tracks | don't spin; shake a little |
| `Rotor` `Rotor2`.. | the thing that turns: drone blades, saw, drill, orbiting bits | spin about the axis given as `rotor` in `parts.json` (in Unity's axes; y if it isn't given) |

## `parts.json`
`motion` is one of `walk`, `hop`, `gallop`, `scuttle`, `slither`, `crawl`, `flap`, `hover`, `glide` (skirts and robes: no visible steps), `roll`, `drive`; `style` is a hint at the mood of it. Pivots are measured from the feet in Unity's axes.

## Rebuilding
```
cd ArtSource/enemies
python3 build.py --zone forest --fast --sheet /tmp/a.png --game /tmp/b.png    # quick look, no Cycles
python3 build.py --zone forest --export --blend /tmp/en                       # the FBX files, and a scene each
flock /tmp/heavy.lock python3 icons.py /tmp/en                                # thumbnails (Cycles) and Docs/art sheets
python3 check.py                                                              # reads the FBX files back
```
`kit.py` is the modelling kit, `bodies.py` the shared legs, arms, wings and serpents, `zones/*.py` one function per enemy, `blend.py` shading, FBX and rendering. A model that goes over its triangle budget is rebuilt a little coarser until it fits.
