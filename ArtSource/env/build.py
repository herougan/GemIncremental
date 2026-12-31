#!/usr/bin/env python3
"""Builds the environment FBX files. `build.py` makes everything; `build.py forest common` only those sets,
`--only=floor_2,rock` only those pieces.

The pipeline: kit.py (shapes, baked shade, export), bits.py (shared dressing), zones/<set>.py (the models), then
  build.py                     write the FBX files
  make_palette_cs.py           write ZonePalette.cs from palettes.json
  check.py                     every piece there, budgets and sizes hold
  quick.py all --gems          fast pictures of the sample maps, or --sheet for the pieces
  render.py map all --final    the pictures in Docs/art, in Cycles

How the pieces fit together in the game:
  - 1 unit is 1 tile. The origin is the tile's centre at path height. Tiles reach down to -0.25.
  - Tops: floor 0, buildable 0.14, wall 0.42 (kit.py and ZonePalette.cs). Gems stand on the buildable top, props on wall tops
    or the ground. rock, source and core stand on a floor tile.
  - Fronts face +Z in Unity. Turn props about 180 degrees to face a camera that looks along +Z, and turn the source so its +Z is
    the way the enemies walk out.
  - Tiles can be turned by any quarter. Mostly floor, with one in five each of floor_2 and floor_3; wall_2 for one wall in five.
  - Keep props over 0.6 tall off walls that stand right in front of the path: they would hide it.
  - Around the board, let the walls step up at the back and sides (up to 0.55), so the field sits in a bowl.
"""
import importlib
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'zones')]
import kit  # noqa: E402

RES = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Art'))
ZONES = ['forest', 'orchard', 'desert', 'hive', 'ocean', 'marble', 'ice', 'haunted', 'security', 'techno', 'false_beings', 'hell', 'garden', 'market', 'hothouse', 'clockworks', 'observatory']


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def build(name, only=()):
    kit.wipe()
    mod = importlib.import_module(name)
    folder = os.path.join(RES, 'Projectiles') if name == 'projectiles' else os.path.join(RES, 'Env', name)
    os.makedirs(folder, exist_ok=True)
    out = []
    for piece, made in mod.build().items():
        if only and piece not in only: continue
        # A plain Part is one mesh. A dict adds moving children: {'': body, 'Gem': (part, pivot)}.
        made = made if isinstance(made, dict) else {'': made}
        tile = piece.startswith(('floor', 'wall', 'buildable'))
        kw = dict(shade=mod.SHADE, floor=not tile and name != 'projectiles', keep_bottom=name == 'projectiles', thin=.05 if piece.startswith('floor') else .02)
        objs = [kit.finish(piece, made[''], **kw)]
        for child, (part, pivot) in ((k, v) for k, v in made.items() if k):
            o = kit.finish(child, part, origin=pivot, **{**kw, 'keep_bottom': True, 'floor': False})
            o.parent = objs[0]
            objs.append(o)
        kit.bpy.context.view_layer.update()
        kit.export(objs, os.path.join(folder, piece + '.fbx'))
        out.append(f'{piece}:{sum(map(tris, objs))}')
        for o in objs: kit.bpy.data.objects.remove(o)
    print(f'{name}: ' + ' '.join(out), flush=True)


if __name__ == '__main__':
    only = next((a[7:].split(',') for a in sys.argv[1:] if a.startswith('--only=')), ())
    for name in [a for a in sys.argv[1:] if a[0] != '-'] or ['common', 'projectiles'] + ZONES:
        t = time.time()
        build(name, only)
        print(f'  {time.time() - t:.1f}s', flush=True)
