#!/usr/bin/env python3
"""Checks what was shipped, by reading the files back: every id has a model with `Base` and a `Gem` centred on itself, sizes,
triangle budgets, materials, vertex colours and file sizes hold, and every thumbnail is a filled 256 px picture on a clear ground.

    python3 check.py [--table]      exits 1 if anything fails"""
import json, math, os, struct, sys, zlib
import bpy
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
ART, ICON = f'{ROOT}/Assets/Resources/Art/Gems', f'{ROOT}/Assets/Resources/Icons/Gems'
TRIS = {1: (300, 1000), 2: (290, 1200), 3: (300, 1300), 4: (300, 1500), 5: (300, 1600), 6: (300, 2000), 7: (300, 3000)}
HEIGHT = {1: (.45, .75), 2: (.5, .85), 3: (.6, .98), 4: (.52, 1.08), 5: (.7, 1.2), 6: (.9, 1.28), 7: (1.15, 1.36)}


def raw_nodes(path):
    """Minimal binary FBX reader, for what Unity sees before any importer has a say: unit scale, axes, model transforms."""
    b = open(path, 'rb').read(); ver = struct.unpack_from('<I', b, 23)[0]; big = ver >= 7500; out = []
    def props(p, n):
        r = []
        for _ in range(n):
            t = chr(b[p]); p += 1
            if t in 'YCBIFDL': f = {'Y': 'h', 'C': '?', 'B': '?', 'I': 'i', 'F': 'f', 'D': 'd', 'L': 'q'}[t]; r.append(struct.unpack_from('<' + f, b, p)[0]); p += struct.calcsize(f)
            elif t in 'SR': l = struct.unpack_from('<I', b, p)[0]; r.append(b[p + 4:p + 4 + l].decode('utf8', 'replace') if t == 'S' else None); p += 4 + l
            else: _, _, l = struct.unpack_from('<III', b, p); r.append(None); p += 12 + l
        return r
    def walk(p, end, path_):
        while p < end:
            e, n, _ = struct.unpack_from('<QQQ' if big else '<III', b, p); p += 24 if big else 12; nl = b[p]; name = b[p + 1:p + 1 + nl].decode(); p += 1 + nl
            if e == 0: return
            pl = struct.unpack_from('<Q' if big else '<I', b, p - 1 - nl - (8 if big else 4))[0]; pr = props(p, n); out.append((path_ + '/' + name, pr)); walk(p + pl, e, path_ + '/' + name); p = e
    walk(27, len(b), ''); return out


def main():
    info = json.load(open(f'{ROOT}/Docs/content/gems.json')); bad, rows = [], []
    for g in info:
        i, t = g['id'], g['tier']; p = f'{ART}/{i}.fbx'; say = lambda m: bad.append(f'{i}: {m}')
        if not os.path.exists(p): say('no model'); continue
        # the raw file
        N = raw_nodes(p); P = [v for k, v in N if k == '/GlobalSettings/Properties70/P']; G = {v[0]: v[4] for v in P if len(v) > 4}
        if abs(G['UnitScaleFactor'] - 100) > 1e-6: say(f"unit scale {G['UnitScaleFactor']}")
        if (G['UpAxis'], G['UpAxisSign'], G['FrontAxis'], G['FrontAxisSign']) != (1, 1, 2, 1): say('axes are not Y up, Z front')
        for v in (v for k, v in N if k == '/Objects/Model/Properties70/P'):
            if v[0] == 'Lcl Rotation' and max(map(abs, v[4:7])) > 1e-3: say(f'object is rotated {v[4:7]}')
            if v[0] == 'Lcl Scaling' and max(abs(s - 1) for s in v[4:7]) > 1e-4: say(f'object is scaled {v[4:7]}')
        # the model, read back
        for o in list(bpy.data.objects): bpy.data.objects.remove(o)
        for coll in (bpy.data.meshes, bpy.data.materials):
            for x in list(coll): coll.remove(x)
        bpy.ops.import_scene.fbx(filepath=p); ob = {o.name: o for o in bpy.data.objects}
        if set(ob) != {'Base', 'Gem'}: say(f'objects are {sorted(ob)}'); continue
        bpy.context.view_layer.update(); W, tris, mats, flat = {}, 0, set(), [0, 0]
        for n, o in ob.items():
            me = o.data; A = np.array(o.matrix_world); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); W[n] = v @ A[:3, :3].T + A[:3, 3]
            tris += sum(len(q.vertices) - 2 for q in me.polygons); mats |= {m.name.split('.')[0] for m in me.materials}
            if n == 'Base': flat[0] += sum(abs(np.dot(me.corner_normals[k].vector, q.normal)) > .9998 for q in me.polygons for k in q.loop_indices); flat[1] = len(me.loops)
            if not me.color_attributes: say(f'{n} has no vertex colours')
            if o.parent: say(f'{n} has a parent')
        gem, base = W['Gem'], W['Base']; c = np.array(ob['Gem'].matrix_world)[:3, 3]; mid = (gem.min(0) + gem.max(0)) / 2; spin = np.hypot(gem[:, 0] - c[0], gem[:, 1] - c[1]).max()
        if abs(mid[2] - c[2]) > .03 or np.hypot(c[0], c[1]) > 1e-4: say(f'gem origin is off centre: {c} vs {mid}')
        if abs(base[:, 2].min()) > .012: say(f'base starts at {base[:, 2].min():.3f}')
        if np.abs(base[:, :2]).max() > .452 or spin > .452: say(f'footprint: base {np.abs(base[:, :2]).max():.3f}, spinning gem {spin:.3f}')
        if flat[0] < .5 * flat[1]: say(f'only {100 * flat[0] / flat[1]:.0f}% of the base is flat shaded: the facets are lost')
        h = max(gem[:, 2].max(), base[:, 2].max())
        if not HEIGHT[t][0] <= h <= HEIGHT[t][1]: say(f'height {h:.2f}')
        if not TRIS[t][0] <= tris <= TRIS[t][1]: say(f'{tris} triangles')
        if not 1 <= len(mats) <= 3 or not mats <= {'Gem', 'Metal', 'Stone', 'Glow'}: say(f'materials {sorted(mats)}')
        kb = os.path.getsize(p) / 1024
        if kb > 220: say(f'{kb:.0f} KB')
        q = f'{ICON}/{i}.png'; ik = 0
        if not os.path.exists(q): say('no thumbnail')
        else:
            im = np.array(Image.open(q)); ik = os.path.getsize(q) / 1024
            if im.shape != (256, 256, 4): say(f'thumbnail is {im.shape}')
            else:
                a = im[..., 3]; ys, xs = np.nonzero(a > 40)
                if a[[0, -1]].max() > 10 or a[:, [0, -1]].max() > 10: say('thumbnail touches its edge')
                if max(np.ptp(ys), np.ptp(xs)) < 215: say('thumbnail does not fill its frame')
        rows.append((t, i, tris, h, kb, ik, '+'.join(sorted(mats))))
    if '--table' in sys.argv:
        for r in sorted(rows, key=lambda r: r[0]): print('T%d %-20s %5d tris  h %.2f  %4.0f KB  icon %3.0f KB  %s' % r)
    for t in range(1, 8):
        r = [x for x in rows if x[0] == t]
        if r: print(f'T{t}: {len(r)} models, triangles {min(x[2] for x in r)}-{max(x[2] for x in r)} (mean {np.mean([x[2] for x in r]):.0f}), height {min(x[3] for x in r):.2f}-{max(x[3] for x in r):.2f}')
    print(f'models {sum(x[4] for x in rows) / 1024:.1f} MB, thumbnails {sum(x[5] for x in rows) / 1024:.1f} MB')
    print('\n'.join('FAIL ' + b for b in bad) if bad else f'PASS all {len(info)} gems'); sys.exit(bool(bad))


if __name__ == '__main__': main()
