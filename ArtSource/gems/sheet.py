#!/usr/bin/env python3
"""Contact sheets. sheet.py OUT.jpg [--src DIR] [--cols N] [--cell PX] [--small] ids... ('tier:3' and 'el:Fire' expand)"""
import argparse, json, os
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
INFO = {g['id']: g for g in json.load(open(os.path.join(ROOT, 'Docs', 'content', 'gems.json')))}
EL = ['Fire', 'Ice', 'Nature', 'Electric', 'Dark', 'Light', 'Earth', 'Metal', 'Water', 'Poison', 'Gold']


def sheet(ids, src, out, cols=8, cell=190, small=True, title=None):
    ids = [i for i in ids if os.path.exists(f'{src}/{i}.png')]; rows = -(-len(ids) // cols); top = 34 if title else 0
    im = Image.new('RGB', (cols * cell, rows * (cell + 20) + top), '#3d4250'); d = ImageDraw.Draw(im)
    try: f = ImageFont.truetype('/usr/share/fonts/opentype/inter/InterDisplay-MediumItalic.otf', 13); F = ImageFont.truetype('/usr/share/fonts/opentype/inter/InterDisplay-MediumItalic.otf', 20)
    except OSError: f = F = ImageFont.load_default()
    if title: d.text((10, 6), title, fill='#ffffff', font=F)
    for n, i in enumerate(ids):
        x, y = n % cols * cell, n // cols * (cell + 20) + top
        d.rectangle((x + 2, y + 2, x + cell - 3, y + cell + 16), fill='#59607a' if (n + n // cols) % 2 else '#525970')
        p = Image.open(f'{src}/{i}.png').convert('RGBA'); q = p.resize((cell - 8, cell - 8), Image.LANCZOS); im.paste(q, (x + 4, y + 4), q)
        if small: q = p.resize((48, 48), Image.LANCZOS); im.paste(q, (x + 4, y + 4), q)
        g = INFO[i]; d.text((x + 6, y + cell - 1), f"{i}  T{g['tier']} {g['element'][:4]}" + (f"/{g['secondary'][:4]}" if g['secondary'] else ''), fill='#ffffff', font=f)
    im.save(out, quality=88); print(out, im.size)


def expand(names):
    out = []
    for n in names:
        if n.startswith('tier:'): out += [i for i, g in INFO.items() if g['tier'] == int(n[5:]) and g['source'] != 'trophy']
        elif n == 'trophy': out += [i for i, g in INFO.items() if g['source'] == 'trophy']
        elif n.startswith('el:'): out += [i for i, g in INFO.items() if g['element'] == n[3:]]
        else: out.append(n)
    return out


if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('out'); ap.add_argument('ids', nargs='+'); ap.add_argument('--src', default=f'{ROOT}/Assets/Resources/Icons/Gems'); ap.add_argument('--cols', type=int, default=8); ap.add_argument('--cell', type=int, default=190); ap.add_argument('--title'); ap.add_argument('--nosmall', action='store_true')
    A = ap.parse_args(); sheet(expand(A.ids), A.src, A.out, A.cols, A.cell, not A.nosmall, A.title)
