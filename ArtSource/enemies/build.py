#!/usr/bin/env python3
"""Builds the enemies. Examples:
  python3 build.py --zone forest --sheet /tmp/forest.png        draft contact sheet
  python3 build.py --ids slimey,imp --sheet /tmp/x.png --px 480
  python3 build.py --zone forest --export --icons               final files
  python3 build.py --zone forest --game /tmp/g.png              small, from the game's camera angle, on the ground colour
"""
import argparse, importlib, json, os, sys, time
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import blend as B
from bodies import REG
from PIL import Image, ImageDraw, ImageFont

DATA = json.load(open(os.path.join(ROOT, 'Docs/content/enemies.json')))
ZONES = [z['id'] for z in DATA['zones']]
GROUND = dict(forest='#5f7a3a', orchard='#a9b457', desert='#d8a95a', hive='#c98a2a', ocean='#3f8f94', marble='#e6e0d4', ice='#cfe6f2',
              haunted='#2e2836', security='#8c8f92', techno='#3a3357', false_beings='#e6a9a6', hell='#3a2524')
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


def main():
    a = argparse.ArgumentParser()
    a.add_argument('--zone'); a.add_argument('--ids'); a.add_argument('--sheet'); a.add_argument('--game')
    a.add_argument('--export', action='store_true'); a.add_argument('--icons', action='store_true')
    a.add_argument('--px', type=int, default=400); a.add_argument('--samples', type=int, default=16); a.add_argument('--cols', type=int, default=3)
    a.add_argument('--yaw', type=float, default=-28); a.add_argument('--pitch', type=float, default=17)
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
        print(f"{e['id']:20s} {e['role']:8s} tris {tri:5d}  w {ext[0]:.2f} l {ext[1]:.2f} h {ext[2]:.2f}  {','.join(m.p)}  [{','.join(roles)}]", flush=True)
        if o.stats: continue
        B.clear()
        root, objs = B.build(m)
        if o.export: B.export(root, objs, f"{ROOT}/Assets/Resources/Art/Enemies/{e['id']}.fbx")
        if o.fast:
            import preview
            data = preview.soup(objs)
            big = Image.fromarray(preview.render(objs, o.px, o.yaw, o.pitch, data=data))
            shots.append((e['id'], big))
            if o.game:
                g = Image.new('RGBA', (150, 150), GROUND[e['zone']])
                im = Image.fromarray(preview.render(objs, 150, -30, 50, box=(1.02, .55), data=data)); g.paste(im, (0, 0), im); games.append((e['id'], g))
            continue
        if o.sheet or o.icons:
            px = 512 if o.icons else o.px
            B.studio(px, 40 if o.icons else o.samples); B.lights()
            B.camera(B.verts(objs), o.yaw, o.pitch)
            p = f"/tmp/en_{e['id']}.png"; B.shot(p)
            im = Image.open(p).convert('RGBA'); shots.append((e['id'], im))
            if o.icons:
                out = f"{ROOT}/Assets/Resources/Icons/Enemies/{e['id']}.png"
                os.makedirs(os.path.dirname(out), exist_ok=True)
                im.resize((256, 256), Image.LANCZOS).save(out)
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
