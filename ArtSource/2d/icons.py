#!/usr/bin/env python3
"""Draws every UI icon to Assets/Resources/Icons/UI/<name>.png and an overview to Docs/art/icons.jpg.

icons.py                 all of them
icons.py --try a,b,c     only a proof sheet of these, in <--out>, at 128, 60, 40, 24 and 15 px on both grounds
"""
import argparse
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
from icon_set import SET  # noqa: E402
from pen import Pen  # noqa: E402

OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Icons', 'UI')
FONT = os.path.join(ROOT, 'Assets', 'Resources', 'UI', 'Fonts', 'MPlusRounded1c-Medium.ttf')
BEECH, BIRCH, FELT, INK, CREAM = (237, 198, 140), (251, 230, 191), (29, 64, 70), (59, 34, 24), (255, 243, 217)


def draw(name, size=128):
    """RGBA. White icons are white all over, clear parts too, so no filter can pull in a dark edge."""
    fn, coloured = SET[name]
    p = Pen(); fn(p); a = p.rgba().astype(np.float32)
    al = a[..., 3:] / 255
    small = cv2.resize(np.concatenate([a[..., :3] * al, a[..., 3:]], 2), (size, size), interpolation=cv2.INTER_AREA)
    k = small[..., 3:]
    if not coloured: return np.dstack([np.full((size, size, 3), 255, np.uint8), np.clip(k + .5, 0, 255).astype(np.uint8)])
    rgb = np.where(k > 0, small[..., :3] * 255 / np.maximum(k, 1e-3), 0)
    # clear pixels take the colour of the nearest drawn one, for the same reason
    solid = (k[..., 0] > 0).astype(np.uint8)
    _, lab = cv2.distanceTransformWithLabels(1 - solid, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(solid); table = np.zeros((lab.max() + 1, 3), np.float32); table[lab[ys, xs]] = rgb[ys, xs]
    rgb = np.where(solid[..., None] > 0, rgb, table[lab])
    return np.dstack([np.clip(rgb + .5, 0, 255), np.clip(k + .5, 0, 255)]).astype(np.uint8)


def tinted(a, col): return Image.fromarray(np.dstack([(a[..., :3].astype(np.float32) * np.array(col) / 255).astype(np.uint8), a[..., 3]]), 'RGBA')


def proof(names, path, cols=6):
    """How the interface will show them: ink on beech and cream on felt, large, then at real sizes."""
    W, H = 300, 150
    rows = -(-len(names) // cols)
    im = Image.new('RGB', (W * cols, H * rows), BEECH); d = ImageDraw.Draw(im); f = ImageFont.truetype(FONT, 13)
    for i, n in enumerate(names):
        x, y, a = (i % cols) * W, (i // cols) * H, draw(n)
        d.rectangle([x + W // 2, y, x + W - 1, y + H - 1], fill=FELT)
        for k, col in ((0, INK), (W // 2, CREAM)):
            t = tinted(a, (255, 255, 255) if SET[n][1] else col); im.paste(t.resize((84, 84), Image.LANCZOS), (x + k + 6, y + 8), t.resize((84, 84), Image.LANCZOS)); yy = y + 6
            for s in (40, 24, 15):
                u = t.resize((s, s), Image.BOX if s < 30 else Image.LANCZOS); im.paste(u, (x + k + 98, yy), u); yy += s + 7
        d.text((x + 6, y + H - 40 + 12), n, fill=INK, font=f)
    im.save(path, quality=93)


def overview(path):
    names = list(SET); cell, cols = 118, 12; rows = -(-len(names) // cols); f = ImageFont.truetype(FONT, 12)
    im = Image.new('RGB', (cell * cols, cell * rows), BEECH); d = ImageDraw.Draw(im)
    for i, n in enumerate(names):
        x, y, a = (i % cols) * cell, (i // cols) * cell, draw(n)
        d.rounded_rectangle([x + 28, y + 8, x + 90, y + 70], 12, fill=FELT); t = tinted(a, (255, 255, 255) if SET[n][1] else CREAM).resize((46, 46), Image.LANCZOS); im.paste(t, (x + 36, y + 16), t)
        t = tinted(a, (255, 255, 255) if SET[n][1] else INK).resize((24, 24), Image.LANCZOS); im.paste(t, (x + 93, y + 44), t)
        w = d.textlength(n, font=f); d.text((x + cell / 2 - w / 2, y + 78), n, fill=INK, font=f)
    im.save(path, quality=90)


if __name__ == '__main__':
    a = argparse.ArgumentParser(); a.add_argument('--try', dest='some'); a.add_argument('--out', default='/tmp/a2d'); a.add_argument('--page', type=int, default=0); o = a.parse_args()
    if o.some:
        names = list(SET) if o.some == 'all' else o.some.split(','); os.makedirs(o.out, exist_ok=True)
        for k in range(0, len(names), 36): proof(names[k:k + 36], os.path.join(o.out, f'proof{k // 36}.jpg'))
    else:
        os.makedirs(OUT, exist_ok=True)
        for n in SET: Image.fromarray(draw(n), 'RGBA').save(os.path.join(OUT, n + '.png'), optimize=True)
        os.makedirs(os.path.join(ROOT, 'Docs', 'art'), exist_ok=True); overview(os.path.join(ROOT, 'Docs', 'art', 'icons.jpg')); print(len(SET), 'icons')
