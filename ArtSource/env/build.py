#!/usr/bin/env python3
"""Builds the environment FBX files. `build.py` makes everything; `build.py forest common` only those sets."""
import importlib
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, 'zones')]
import kit  # noqa: E402

RES = os.path.normpath(os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Art'))
ZONES = ['forest', 'orchard', 'desert', 'hive', 'ocean', 'marble', 'ice', 'haunted', 'security', 'techno', 'false_beings', 'hell']


def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def build(name):
    kit.wipe()
    mod = importlib.import_module(name)
    folder = os.path.join(RES, 'Projectiles') if name == 'projectiles' else os.path.join(RES, 'Env', name)
    os.makedirs(folder, exist_ok=True)
    out = []
    for piece, made in mod.build().items():
        # A plain Part is one mesh. A dict adds moving children: {'': body, 'Gem': (part, pivot)}.
        made = made if isinstance(made, dict) else {'': made}
        tile = piece.startswith(('floor', 'wall', 'buildable'))
        kw = dict(shade=mod.SHADE, floor=not tile and name != 'projectiles', keep_bottom=name == 'projectiles', **getattr(mod, 'FINISH', {}).get(piece, {}))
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


def make(names):
    for name in names:
        t = time.time()
        # Blender's exporter prints a line per file; keep the log to ours.
        build(name)
        print(f'  {time.time() - t:.1f}s', flush=True)


if __name__ == '__main__': make(sys.argv[1:] or ['common', 'projectiles'] + ZONES)
