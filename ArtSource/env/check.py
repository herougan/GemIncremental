#!/usr/bin/env python3
"""Checks the exported FBX files against the kit's rules, reading the raw FBX data rather than trusting Blender's importer.

Every piece exists for every zone; triangle, material and file-size budgets hold; tiles are exactly 1 x 1 with tops at the
shared heights; axes and units come out as rotation 0, scale 1, Y up in Unity. Exit code is the number of problems."""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402,F401
import numpy as np  # noqa: E402
from io_scene_fbx import parse_fbx  # noqa: E402

import kit  # noqa: E402

ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
ART = os.path.join(ROOT, 'Assets', 'Resources', 'Art')
FLOORS, WALLS = ['floor', 'floor_2', 'floor_3'], ['wall', 'wall_2']
# The small places next door: one floor, one wall, a gate, four props.
PLACES = ['garden', 'market', 'hothouse', 'clockworks', 'observatory']
PIECES = FLOORS + WALLS + ['buildable', 'rock', 'source'] + [f'prop_{i}' for i in range(1, 7)]
COMMON = {'core': ['Gem'], 'core_cracked': ['Gem'], 'chest': ['Lid'], 'portal': ['Swirl'], 'flag': [], 'range_ring': [], 'tile_highlight': []}
ELEMENTS = ['fire', 'ice', 'nature', 'electric', 'dark', 'water', 'light', 'earth', 'metal', 'gold', 'poison', 'none']
problems = []


def bad(path, text):
    problems.append(f'FAIL {path}: {text}')


def kids(e, name): return [c for c in e.elems if c.id == name]


def props70(e):
    out = {}
    for block in kids(e, b'Properties70'):
        for p in block.elems: out[p.props[0].decode()] = p.props[4:]
    return out


def read(path):
    """What Unity will see: per mesh the points in Unity's axes (x mirrored), triangles, materials and vertex colours."""
    root, _ = parse_fbx.parse(path)
    top = {c.id: c for c in root.elems}
    setup = props70(top[b'GlobalSettings'])
    objects, links = top[b'Objects'], [(c.props[1], c.props[2]) for c in top[b'Connections'].elems]
    name = lambda e: e.props[1].split(b'\x00')[0].decode()
    models = {m.props[0]: m for m in kids(objects, b'Model')}
    geoms = {g.props[0]: g for g in kids(objects, b'Geometry')}
    mats = {m.props[0]: name(m) for m in kids(objects, b'Material')}
    parent = {a: b for a, b in links}
    meshes = []
    for gid, g in geoms.items():
        mid = parent[gid]
        tf = props70(models[mid])
        v = np.array(kids(g, b'Vertices')[0].props[0], float).reshape(-1, 3)
        idx = np.array(kids(g, b'PolygonVertexIndex')[0].props[0])
        offset = np.array([float(x) for x in tf.get('Lcl Translation', (0, 0, 0))])
        v = (v + offset) * [-1, 1, 1]
        colour = kids(g, b'LayerElementColor')
        meshes.append({'name': name(models[mid]), 'parent': name(models[parent[mid]]) if parent.get(mid) in models else None, 'v': v, 'tris': int((idx < 0).sum()), 'corners': len(idx),
                       'rot': [float(x) for k in ('Lcl Rotation', 'PreRotation', 'PostRotation', 'GeometricRotation') for x in tf.get(k, (0, 0, 0))], 'own': v - offset * [-1, 1, 1], 'scale': tf.get('Lcl Scaling', (1, 1, 1)), 'mats': [mats[a] for a, b in links if b == mid and a in mats], 'colour': bool(colour)})
    return setup, meshes


def check(path, lo, hi, children=(), size=None, limit_kb=80):
    rel = os.path.relpath(path, ART)
    if not os.path.exists(path): return bad(rel, 'missing')
    if os.path.getsize(path) > limit_kb * 1024: bad(rel, f'{os.path.getsize(path) // 1024} KB')
    setup, meshes = read(path)
    axes = [setup[k][0] for k in ('UpAxis', 'UpAxisSign', 'FrontAxis', 'FrontAxisSign', 'CoordAxis', 'CoordAxisSign')]
    if axes != [1, 1, 2, 1, 0, 1]: bad(rel, f'axes {axes}: Unity would turn the root to correct them')
    if abs(setup['UnitScaleFactor'][0] - 100) > 1e-3: bad(rel, f'unit scale {setup["UnitScaleFactor"][0]}')
    roots = [m for m in meshes if m['parent'] is None]
    if len(roots) != 1: bad(rel, f'{len(roots)} roots')
    if sorted(m['name'] for m in meshes if m['parent']) != sorted(children): bad(rel, f'children {[m["name"] for m in meshes if m["parent"]]}, wanted {children}')
    # A moving child must turn about its own pivot with Y up in its own points, not through a leftover rotation.
    pivots = {'Gem': lambda lo, hi: lo[1] < -.35 and hi[1] < .35, 'Lid': lambda lo, hi: hi[1] < .3 and lo[2] > -.01 and hi[2] > .5, 'Swirl': lambda lo, hi: abs(lo[1] + hi[1]) < .01 and hi[2] - lo[2] < .2}
    for m in meshes:
        if m['parent'] and not pivots[m['name'].split('.')[0]](m['own'].min(0), m['own'].max(0)): bad(rel, f'{m["name"]} lies on its side or is off its pivot')
    names = {n for m in meshes for n in m['mats']}
    if not 1 <= len(names) <= (4 if children else 3): bad(rel, f'{len(names)} materials: {sorted(names)}')
    if names - set(kit.ROLES): bad(rel, f'odd material names {names - set(kit.ROLES)}')
    for m in meshes:
        if np.abs(np.array(m['rot'], float)).max() > 1e-4 or np.abs(np.array(m['scale'], float) - 1).max() > 1e-4: bad(rel, f'{m["name"]} rotation {m["rot"]} scale {m["scale"]}')
        if not m['colour']: bad(rel, f'{m["name"]} has no vertex colours')
        if m['corners'] != m['tris'] * 3: bad(rel, f'{m["name"]} is not all triangles')
    n = sum(m['tris'] for m in meshes)
    if not lo <= n <= hi: bad(rel, f'{n} triangles, wanted {lo} to {hi}')
    v = np.concatenate([m['v'] for m in meshes])
    a, b = v.min(0), v.max(0)
    if size and ((b - a) > np.array(size) + 1e-3).any(): bad(rel, f'size {np.round(b - a, 2)} over {size}')
    return a, b, n, sorted(names), v


def tile(path, top, tol, lo, hi):
    """Seamless: the outline is exactly the unit square, and nothing on the rim rises above the shared top."""
    got = check(path, lo, hi)
    if got is None: return None
    a, b, n, names, v = got
    rel = os.path.relpath(path, ART)
    solid = v[v[:, 1] < top - .05]
    if np.abs(np.array([solid[:, 0].min(), solid[:, 0].max(), solid[:, 2].min(), solid[:, 2].max()]) - [-.5, .5, -.5, .5]).max() > .06: bad(rel, 'outline is not 1 x 1')
    corners = v[(np.abs(np.abs(v[:, 0]) - .5) < 1e-3) & (np.abs(np.abs(v[:, 2]) - .5) < 1e-3)]
    if len(np.unique(np.sign(corners[:, [0, 2]]), axis=0)) != 4: bad(rel, 'corners missing')
    if corners[:, 1].max() > top + .001 or corners[:, 1].max() < top - tol: bad(rel, f'rim at {corners[:, 1].max():.3f}, wanted {top}')
    if abs(a[1] - kit.SLAB_BOTTOM) > .015: bad(rel, f'bottom at {a[1]:.3f}')
    return got


def main():
    table, total = {}, 0
    zones = [z for z in json.load(open(os.path.join(HERE, 'palettes.json'))) if z[0] != '_']
    wanted = [z['id'] for z in json.load(open(os.path.join(ROOT, 'Docs', 'content', 'enemies.json')))['zones']]
    if zones != wanted: bad('palettes.json', f'zones {zones} but the game has {wanted}')
    cs = open(os.path.join(ROOT, 'Assets', 'Scripts', 'Game', 'ZonePalette.cs')).read()
    for z in wanted:
        if f'new ZonePalette("{z}"' not in cs: bad('ZonePalette.cs', f'no {z}')
        p = lambda n: os.path.join(ART, 'Env', z, n + '.fbx')
        row = {}
        for n in FLOORS:
            row[n] = tile(p(n), kit.FLOOR_TOP, .03, 20, 150)
            if row[n] and row[n][1][1] > .06 and n == 'floor': bad(f'{z}/{n}', f'sticks up to {row[n][1][1]:.2f}')
            if row[n] and row[n][1][1] > .1: bad(f'{z}/{n}', f'sticks up to {row[n][1][1]:.2f}')
        for n in WALLS: row[n] = tile(p(n), kit.WALL_TOP, .1, 60, 800)
        row['buildable'] = tile(p('buildable'), kit.BUILDABLE_TOP, .11, 60, 350)  # its rim is the lower step; the pad is checked next
        if row['buildable']:
            v = row['buildable'][4]
            pad = v[np.hypot(v[:, 0], v[:, 2]) < .36][:, 1].max()
            if abs(pad - kit.BUILDABLE_TOP) > .02: bad(f'{z}/buildable', f'pad at {pad:.3f}')
        row['rock'] = check(p('rock'), 100, 800, size=(1.0, .9, 1.0))
        row['source'] = check(p('source'), 100, 1000, size=(1.8, 1.7, 1.0))
        for n in PIECES[-6:]: row[n] = check(p(n), 100, 800, size=(1.35, 1.4, 1.25))
        for n in PIECES[6:]:
            if row[n] and not -.08 < row[n][0][1] < .02: bad(f'{z}/{n}', f'stands at {row[n][0][1]:.2f}')
        extra = [f for f in os.listdir(os.path.join(ART, 'Env', z)) if f.endswith('.fbx') and f[:-4] not in PIECES]
        if extra: bad(z, f'unexpected files {extra}')
        table[z] = row
    for place in PLACES:
        p = lambda n: os.path.join(ART, 'Env', place, n + '.fbx')
        row = {'floor': tile(p('floor'), kit.FLOOR_TOP, .03, 20, 400), 'wall': tile(p('wall'), kit.WALL_TOP, .1, 30, 800), 'buildable': tile(p('buildable'), kit.BUILDABLE_TOP, .11, 60, 350)}
        row['rock'] = check(p('rock'), 60, 1000, size=(1.0, .9, 1.0))
        for n in ('source', 'gate'): row[n] = check(p(n), 60, 1000, size=(1.8, 1.7, 1.0))
        for i in range(1, 5): row[f'prop_{i}'] = check(p(f'prop_{i}'), 60, 1000, size=(1.35, 1.4, 1.25))
        table[place] = row
    for n, children in COMMON.items():
        lo, hi, size = {'core': (900, 1600, (1.3, 1.4, 1.3)), 'core_cracked': (900, 1600, (1.55, 1.4, 1.3)), 'range_ring': (64, 200, (2, .1, 2)), 'tile_highlight': (8, 60, (1, .1, 1))}.get(n, (100, 900, (1.3, 1.4, 1)))
        table.setdefault('common', {})[n] = check(os.path.join(ART, 'Env', 'common', n + '.fbx'), lo, hi, children, size)
    for n in ELEMENTS:
        got = table.setdefault('projectiles', {})[n] = check(os.path.join(ART, 'Projectiles', n + '.fbx'), 12, 260, size=(.26, .26, .45))
        if got and got[3] != ['Glow']: bad(f'Projectiles/{n}', f'materials {got[3]}')
    for folder, _, files in os.walk(ART): total += sum(os.path.getsize(os.path.join(folder, f)) for f in files if f.endswith('.fbx') and ('Env' in folder or 'Projectiles' in folder))
    if '-v' in sys.argv:
        for z, row in table.items(): print(f'{z:13}' + ' '.join(f'{n}:{g[2]}' for n, g in row.items() if g))
    print('\n'.join(problems) or f'PASS {sum(len(r) for r in table.values())} models, {total / 1e6:.1f} MB')
    return len(problems)


if __name__ == '__main__': sys.exit(min(main(), 99))
