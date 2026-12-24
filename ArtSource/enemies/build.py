#!/usr/bin/env python3
"""Builds the enemies. Examples:
  python3 build.py --zone forest --sheet /tmp/forest.png        draft contact sheet
  python3 build.py --ids slimey,imp --sheet /tmp/x.png --px 480
  python3 build.py --zone forest --export --blend /tmp/en       final FBX files, plus scenes for icons.py
  python3 build.py --zone forest --game /tmp/g.png              small, from the game's camera angle, on the ground colour
"""
import argparse, importlib, json, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import blend as B
from bodies import REG
from PIL import Image, ImageDraw, ImageFont

# what the game's code animation should do, and how it should feel
MOTION = dict(march=('walk', 'steady'), stomp=('walk', 'heavy'), waddle=('walk', 'waddle'), shamble=('walk', 'limp'), sneak=('walk', 'low and quick'), stagger=('walk', 'reeling'), strut=('walk', 'swagger'),
              stride=('walk', 'long'), sidestep=('scuttle', 'sideways'), scurry=('gallop', 'tiny and fast'))
DATA = json.load(open(os.path.join(ROOT, 'Docs/content/enemies.json')))
ZONES = [z['id'] for z in DATA['zones']]
GROUND = dict(forest='#5f7a3a', orchard='#a9b457', desert='#d8a95a', hive='#c98a2a', ocean='#3f8f94', marble='#e6e0d4', ice='#cfe6f2',
              haunted='#2e2836', security='#8c8f92', techno='#3a3357', false_beings='#e6a9a6', hell='#3a2524')
# softened ground colours for the contact sheets
SHEET_BG = dict(forest='#93a877', orchard='#cfd696', desert='#e8c994', hive='#e0b366', ocean='#7fb9bb', marble='#e6e0d4', ice='#cfe6f2',
                haunted='#463d55', security='#b2b5b7', techno='#544a80', false_beings='#efc4c1', hell='#5e4140')
FONT = '/usr/share/fonts/opentype/inter/InterDisplay-MediumItalic.otf'


def sheet(items, path, cell, cols, bg, silhouettes=False, label=True):
    rows = (len(items) + cols - 1) // cols
    pad = 26 if label else 0
    W = Image.new('RGB', (cols * cell, rows * (cell + pad)), bg)
    d = ImageDraw.Draw(W)
    try: f = ImageFont.truetype(FONT, 17)
    except OSError: f = ImageFont.load_default()
    for i, (name, im) in enumerate(items):
        x, y = i % cols * cell, i // cols * (cell + pad)
        im = im.resize((cell, cell), Image.LANCZOS) if im.size[0] != cell else im
        if silhouettes: im = Image.merge('RGBA', [Image.new('L', im.size, 30)] * 3 + [im.split()[3]])
        W.paste(im, (x, y), im)
        if label: d.text((x + 8, y + cell + 2), name, fill='#202020' if sum(W.getpixel((x + 2, y + cell + 12))) > 380 else '#eeeeee', font=f)
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    W.save(path, quality=90)


def manifest(m, tri):
    """What the game needs to know, pivots in Unity's axes (X right, Y up, Z forward), relative to the feet."""
    mo, style = MOTION.get(m.motion, (m.motion, ''))
    d = dict(motion=mo, style=style, height=round(float(m.all().v[:, 2].max()), 3), triangles=tri, **m.notes)
    d['parts'] = {n: dict(parent=(m.parent[n] if m.parent[n] in m.p else ''), pivot=[round(float(q), 3) for q in (m.pivot[n][0], m.pivot[n][2], m.pivot[n][1])]) for n in m.p}
    p = f'{HERE}/parts.json'
    a = json.load(open(p)) if os.path.exists(p) else {}
    a[m.id] = d
    order = [e['id'] for e in DATA['enemies']]
    with open(p, 'w') as f: f.write('{\n' + ',\n'.join(f'{json.dumps(k)}: {json.dumps(a[k])}' for k in order if k in a) + '\n}\n')


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--zone'); a.add_argument('--ids'); a.add_argument('--sheet'); a.add_argument('--game')
    a.add_argument('--export', action='store_true')
    a.add_argument('--px', type=int, default=400); a.add_argument('--samples', type=int, default=16); a.add_argument('--cols', type=int, default=3)
    a.add_argument('--yaw', type=float, default=-28); a.add_argument('--pitch', type=float, default=17)
    a.add_argument('--blend', help='folder to leave each scene in, for icons.py')
    a.add_argument('--stats', action='store_true'); a.add_argument('--fast', action='store_true', help='software preview in place of Cycles')
    o = a.parse_args()
    zones = o.zone.split(',') if o.zone else ZONES
    for z in ZONES:
        if (not o.zone or z in zones) and os.path.exists(f'{HERE}/zones/{z}.py'): importlib.import_module(f'zones.{z}')
    ids = [e for e in DATA['enemies'] if e['id'] in REG and (e['id'] in o.ids.split(',') if o.ids else e['zone'] in zones)]
    shots, games = [], []
    t0 = time.time()
    for e in ids:
        m = REG[e['id']]()
        tri = sum(g.tris() for g in m.p.values())
        v = m.all().v
        ext = v.max(0) - v.min(0)
        roles = sorted({r for g in m.p.values() for r in g.m})
        print(f"{e['id']:20s} {e['role']:8s} tris {tri:5d} @{m.detail:.2f}  w {ext[0]:.2f} l {ext[1]:.2f} h {ext[2]:.2f}  {','.join(m.p)}  [{','.join(roles)}]", flush=True)
        if o.stats: continue
        B.clear()
        root, objs = B.build(m)
        if o.export:
            B.export(root, objs, f"{ROOT}/Assets/Resources/Art/Enemies/{e['id']}.fbx")
            manifest(m, tri)
        if o.blend:
            os.makedirs(o.blend, exist_ok=True)
            B.bpy.ops.wm.save_as_mainfile(filepath=f"{o.blend}/{e['id']}.blend", copy=True, compress=False)
        if o.fast:
            import preview
            data = preview.soup(objs)
            big = Image.fromarray(preview.render(objs, o.px, o.yaw, o.pitch, data=data))
            shots.append((e['id'], big))
            if o.game:
                g = Image.new('RGBA', (150, 150), GROUND[e['zone']])
                im = Image.fromarray(preview.render(objs, 150, -30, 50, box=(1.02, .55), data=data)); g.paste(im, (0, 0), im); games.append((e['id'], g))
            continue
        if o.sheet:
            B.studio(o.px, o.samples); B.lights()
            B.camera(B.verts(objs), o.yaw, o.pitch)
            p = f"/tmp/en_{e['id']}.png"; B.shot(p)
            im = Image.open(p).convert('RGBA'); shots.append((e['id'], im))
        if o.game:
            for ob in [x for x in B.bpy.data.objects if x.type in ('LIGHT', 'CAMERA')]: B.bpy.data.objects.remove(ob)
            B.studio(150, o.samples); B.bpy.context.scene.render.film_transparent = False
            B.lights(); B.ground(GROUND[e['zone']])
            r = .72
            B.camera([(x, y, z) for x in (-r, r) for y in (-r, r) for z in (0, 1.)], -30, 50, .98)
            p = f"/tmp/en_{e['id']}_g.png"; B.shot(p); games.append((e['id'], Image.open(p).convert('RGBA')))
    z = ids[0]['zone'] if ids else 'forest'
    if o.sheet: sheet(shots, o.sheet, o.px, o.cols, '#b9b4bd' if z not in ('haunted', 'hell', 'techno', 'hive') else '#4a4552')
    if o.game:
        G = [(n, im.resize((150, 150))) for n, im in games]
        sheet(G, o.game, 150, 9, GROUND[z])
        if shots: sheet(shots, o.game.replace('.', '_sil.'), 150, 9, '#d8d8d8', silhouettes=True)
    print(f'{len(ids)} enemies, {time.time() - t0:.0f} s')


if __name__ == '__main__': main()
