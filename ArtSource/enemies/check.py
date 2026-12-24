#!/usr/bin/env python3
"""Checks the finished enemy art without Blender's importer: it reads the FBX files as Unity will, walks their
nodes, and measures what is really in them. Exits non-zero if anything is wrong.
  python3 check.py            everything
  python3 check.py --table    also prints one line per enemy"""
import json, os, re, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
MODELS, ICONS = f'{ROOT}/Assets/Resources/Art/Enemies', f'{ROOT}/Assets/Resources/Icons/Enemies'
DATA = json.load(open(f'{ROOT}/Docs/content/enemies.json'))
PARTS = json.load(open(f'{HERE}/parts.json'))

TRIS = dict(common=(300, 1500), special=(300, 2000), elite=(300, 3000), boss=(300, 4000))
HEIGHT = dict(common=(.5, 1.0), special=(.5, 1.15), elite=(.9, 1.4), boss=(1.4, 2.0))
FOOT = dict(common=1.45, special=1.6, elite=1.95, boss=2.4)          # longest side on the ground
ROLES = {'Skin', 'Cloth', 'Leaf', 'Fur', 'Shell', 'Stone', 'Wood', 'Bone', 'Metal', 'Gold', 'Eye', 'Glow', 'Ice'}
NAMES = ('Body', 'Head', 'Arm', 'Leg', 'Wing', 'Tail', 'Seg', 'Wheel', 'Track', 'Rotor')


def parser():
    import bpy
    d = os.path.join(os.path.dirname(bpy.__file__), f'{bpy.app.version[0]}.{bpy.app.version[1]}', 'scripts', 'addons_core')
    sys.path.insert(0, d)
    from io_scene_fbx import parse_fbx
    return parse_fbx


def kids(e, name): return [x for x in e.elems if x.id == name]
def kid(e, name): return next(iter(kids(e, name)), None)
def text(b): return b.split(b'\x00\x01')[0].decode()


def props(e):
    p = kid(e, b'Properties70')
    return {x.props[0].decode(): x.props[4:] for x in (p.elems if p else [])}


def read(P, path):
    """Node tree of one file: {name: (parent, position, vertices, triangles, materials, colours?)}."""
    root, _ = P.parse(path)
    unit = props(kid(root, b'GlobalSettings')).get('UnitScaleFactor', [1])[0]
    obj = kid(root, b'Objects')
    con = [(c.props[1], c.props[2]) for c in kid(root, b'Connections').elems if c.props[0] == b'OO']
    up = {}
    for a, b in con: up.setdefault(a, []).append(b)
    models = {m.props[0]: m for m in kids(obj, b'Model')}
    geo = {g.props[0]: g for g in kids(obj, b'Geometry')}
    mat = {m.props[0]: text(m.props[1]) for m in kids(obj, b'Material')}
    out = {}
    for i, m in models.items():
        pr = props(m)
        g = next((geo[a] for a in geo if i in up.get(a, [])), None)
        out[i] = dict(name=text(m.props[1]), parent=next((p for p in up.get(i, []) if p in models), None), pos=np.array(pr.get('Lcl Translation', [0, 0, 0]), float),
                      rot=np.array(pr.get('Lcl Rotation', [0, 0, 0]), float), scl=np.array(pr.get('Lcl Scaling', [1, 1, 1]), float),
                      mats=[mat[a] for a, b in con if b == i and a in mat], geo=g)
    return unit, out


def main():
    P = parser()
    bad, rows, size = [], [], 0
    for e in DATA['enemies']:
        id_, role = e['id'], e['role']
        def fail(msg): bad.append(f'{id_}: {msg}')
        f = f'{MODELS}/{id_}.fbx'
        if not os.path.exists(f): fail('no model'); continue
        size += os.path.getsize(f)
        unit, nodes = read(P, f)
        if abs(unit - 100) > 1e-3: fail(f'unit scale {unit}, Unity would import it at {unit / 100}x')
        tops = [n for n in nodes.values() if n['parent'] is None]
        if len(tops) != 1 or tops[0]['name'] != id_ or tops[0]['geo'] is not None: fail('the root should be one empty named after the enemy')
        by, tri, mats, pts, eyes, sizes = {}, 0, set(), [], [], {}
        def world(n): return n['pos'] + (world(nodes[n['parent']]) if n['parent'] else 0)
        for n in nodes.values():
            if abs(n['rot']).max() > 1e-4 or abs(n['scl'] - 1).max() > 1e-4: fail(f"{n['name']} has a rotation or scale of its own")
            if n['geo'] is None: continue
            by[n['name']] = n
            v = np.array(kid(n['geo'], b'Vertices').props[0], float).reshape(-1, 3) + world(n)
            ix = np.array(kid(n['geo'], b'PolygonVertexIndex').props[0])
            if len(ix) % 3 or (ix[2::3] >= 0).any(): fail(f"{n['name']} is not all triangles")
            t = np.where(ix < 0, -ix - 1, ix).reshape(-1, 3)
            tri += len(t); mats |= set(n['mats']); pts.append(v[np.unique(t)])
            sizes[n['name']] = len(t)
            if not kid(n['geo'], b'LayerElementColor'): fail(f"{n['name']} has no vertex colours")
            if not kid(n['geo'], b'LayerElementNormal'): fail(f"{n['name']} has no normals")
            lm = kid(n['geo'], b'LayerElementMaterial')
            idx = np.array(kid(lm, b'Materials').props[0]) if lm else np.zeros(1, int)
            idx = np.resize(idx, len(t)) if len(idx) == 1 else idx
            for k, mm in enumerate(n['mats']):
                if mm == 'Eye' and (idx == k).any(): q = v[t[idx == k]]; eyes.append(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]).sum(0))
        v = np.vstack(pts)                                             # FBX axes: Y up; Unity mirrors X and keeps Y and Z
        lo, hi = v.min(0), v.max(0); ext = hi - lo
        a, b = TRIS[role]
        if not a <= tri <= b: fail(f'{tri} triangles, wanted {a} to {b}')
        a, b = HEIGHT[role]
        if not a - .001 <= ext[1] <= b + .001: fail(f'height {ext[1]:.2f}, wanted {a} to {b}')
        if abs(lo[1]) > .002: fail(f'feet at {lo[1]:.3f}, not on the ground')
        if max(ext[0], ext[2]) > FOOT[role]: fail(f'footprint {ext[0]:.2f} x {ext[2]:.2f}')
        if eyes and sum(eyes)[2] <= 0: fail('its eyes look backwards, away from +Z')
        if not 1 <= len(mats) <= 4: fail(f'{len(mats)} materials')
        if mats - ROLES: fail(f'unknown materials {mats - ROLES}')
        if 'Body' not in by and 'Head' not in by: fail('neither Body nor Head')
        for n in by:
            if not n.startswith(NAMES): fail(f'part name {n}')
            k = re.fullmatch(r'(.*)([LR])(\d*)', n)
            if k and k[1] + 'RL'['LR'.index(k[2])] + k[3] not in by: fail(f'{n} has no other side')
        if sorted(by) != sorted(PARTS.get(id_, {}).get('parts', {})): fail('parts.json does not match the file')
        ic = f'{ICONS}/{id_}.png'
        if not os.path.exists(ic): fail('no thumbnail')
        else:
            size += os.path.getsize(ic)
            im = Image.open(ic)
            al = np.array(im.convert('RGBA'))[..., 3]
            if im.size != (256, 256) or im.mode != 'RGBA': fail(f'thumbnail is {im.size} {im.mode}')
            if al[0].max() or al[-1].max() or al[:, 0].max() or al[:, -1].max(): fail('thumbnail touches its edge')
            if not .08 < (al > 128).mean() < .9: fail(f'thumbnail covers {(al > 128).mean():.0%}')
        rows.append((id_, role, tri, ext[0], ext[2], ext[1], len(by), sorted(mats), os.path.getsize(f)))
    for extra in sorted(set(x[:-4] for x in os.listdir(MODELS) if x.endswith('.fbx')) - {e['id'] for e in DATA['enemies']}): bad.append(f'{extra}: a model nobody asked for')
    if '--table' in sys.argv:
        for r in rows: print(f'{r[0]:20s} {r[1]:8s} {r[2]:5d} tris  {r[3]:.2f} x {r[4]:.2f} x {r[5]:.2f} high  {r[6]:2d} parts  {",".join(r[7])}')
    for r in ('common', 'special', 'elite', 'boss'):
        t = [x[2] for x in rows if x[1] == r]
        if t: print(f'{r:8s} {len(t):3d} models, {min(t)} to {max(t)} triangles, mean {sum(t) / len(t):.0f}')
    print(f'{len(rows)} models, {size / 1e6:.1f} MB with thumbnails')
    for b in bad: print('FAIL', b)
    print('PASS' if not bad else f'{len(bad)} problems')
    sys.exit(bool(bad))


if __name__ == '__main__': main()
