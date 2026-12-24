#!/usr/bin/env python3
"""The logo, wide and stacked: `Gem` cut from ruby, topaz and sapphire, `Incremental TD` on a beech board.
Lettering is Caprasimo (SIL Open Font License), the interface's own heading font.

logo.py [--out folder]   writes logo_wide.png and logo_stacked.png, both transparent
"""
import argparse
import math
import os

import cv2
import numpy as np
import skia

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
FONTS = os.path.join(ROOT, 'Assets', 'Resources', 'UI', 'Fonts')
INK, FELT, CREAM = '#3B2218', '#12292E', '#FFF3D9'
RUBY, TOPAZ, SAPPHIRE, EMERALD = ('#7E1030', '#E32B40', '#FF9A8A'), ('#A85A08', '#FFC01E', '#FFF0A8'), ('#143C9C', '#2F82F0', '#A8E0FF'), ('#0C5A34', '#1DA75B', '#A0F0B0')


def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def outline(text, size, x=0, y=0, track=0., font='Caprasimo-Regular.ttf'):
    """Each letter as a path, set from x on the baseline y. Returns the paths and where the pen ended."""
    f = skia.Font(skia.Typeface.MakeFromFile(os.path.join(FONTS, font)), size); g = f.textToGlyphs(text); w = f.getWidths(g); out = []
    for c, a in zip(g, w):
        p = f.getPath(c); m = skia.Matrix.Translate(x, y); q = skia.Path()
        if p is not None and not p.isEmpty(): p.transform(m, q); out.append(q)
        else: out.append(None)
        x += a + track
    return out, x - track


def mask(path, w, h, grow=0., dy=0):
    s = skia.Surface.MakeRasterN32Premul(w, h); c = s.getCanvas(); c.clear(0); c.translate(0, dy); p = skia.Paint(AntiAlias=True, Color=skia.ColorWHITE)
    if grow: p.setStyle(skia.Paint.kStrokeAndFill_Style); p.setStrokeWidth(grow * 2); p.setStrokeJoin(skia.Paint.kRound_Join)
    for q in path if isinstance(path, list) else [path]:
        if q is not None: c.drawPath(q, p)
    return s.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType)[..., 3].astype(np.float32) / 255


class Sheet:
    def __init__(self, w, h): self.w, self.h = w, h; self.c = np.zeros((h, w, 3), np.float32); self.a = np.zeros((h, w), np.float32)

    def lay(self, col, m):
        """Paints col (one colour or a picture) through a mask."""
        col = np.broadcast_to(rgb(col) if isinstance(col, str) else col, self.c.shape); a = m + self.a * (1 - m); k = np.where(a > 0, m / np.maximum(a, 1e-6), 0)[..., None]; self.c = self.c * (1 - k) + col * k; self.a = a

    def extrude(self, path, col, dark, depth, grow=0.):
        """A solid lip below a shape."""
        base = mask(path, self.w, self.h, grow); d = int(round(depth)); m = base.copy()
        for i in range(1, d + 1): m[i:] = np.maximum(m[i:], base[:-i])
        y = np.linspace(0, 1, self.h, dtype=np.float32)[:, None, None]; self.lay(rgb(col) * (1 - y * .0) , m); return m

    def image(self): return np.dstack([np.clip(self.c, 0, 1), np.clip(self.a, 0, 1)])


def facets(m, tones, seed, cell):
    """Fills a letter with cut-stone facets, each lit by its own tilt, with a bright bevel along the edge."""
    h, w = m.shape; ys, xs = np.nonzero(m > .5); x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max(); r = np.random.default_rng(seed); pts = []
    for j in range(int((y1 - y0) / cell) + 3):
        for i in range(int((x1 - x0) / cell) + 3): pts.append((x0 + (i - .5 + (j % 2) * .5 + r.uniform(-.28, .28)) * cell, y0 + (j - .5 + r.uniform(-.28, .28)) * cell))
    p = np.array(pts, np.float32); lo = p.min(0) - 5; sub = cv2.Subdiv2D((0, 0, int(np.ptp(p[:, 0])) + 12, int(np.ptp(p[:, 1])) + 12)); [sub.insert((float(a), float(b))) for a, b in p - lo]
    deep, mid, pale = (rgb(t) for t in tones); out = np.zeros((h, w, 3), np.float32); light = np.array([-.55, -.75, .55]); light = light / np.linalg.norm(light)
    for t in sub.getTriangleList():
        q = t.reshape(3, 2) + lo; c = q.mean(0); u, v = (c[0] - x0) / (x1 - x0), (c[1] - y0) / (y1 - y0); n = np.array([(u - .5) * 1.1 + r.uniform(-.55, .55), (v - .5) * 1.3 + r.uniform(-.55, .55), 1.]); k = float(np.dot(n / np.linalg.norm(n), light)); k = np.clip(.5 + (k - .52) * 1.35, 0, 1)
        col = deep + (mid - deep) * min(1, k * 2) if k < .5 else mid + (pale - mid) * (k - .5) * 1.5; cv2.fillConvexPoly(out, np.int32(q * 16), [float(a) for a in col], cv2.LINE_AA, 4)
    d = cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, 5); b = cell * .20; gx, gy = cv2.Sobel(cv2.GaussianBlur(d, (0, 0), 2), cv2.CV_32F, 1, 0), cv2.Sobel(cv2.GaussianBlur(d, (0, 0), 2), cv2.CV_32F, 0, 1); g = np.sqrt(gx * gx + gy * gy) + 1e-6
    lit = np.clip(.5 + (gx * .55 + gy * .83) / g * .5, 0, 1)[..., None]; e = np.clip((b - d) / 2 + .5, 0, 1)[..., None]; rimc = pale * .25 + .75 * np.ones(3, np.float32); bevel = np.where(lit > .5, mid + (rimc - mid) * (lit - .5) * 2, deep + (mid - deep) * lit * 2)
    line = np.clip(1 - np.abs(d - b) / (b * .16), 0, 1)[..., None] * .75; out = out * (1 - e) + bevel * e; return np.clip(out * (1 - line) + (pale * .5 + .5) * line, 0, 1)


def wood(w, h, seed=2, base='#EDC68C'):
    """Beech: long wavering grain."""
    r = np.random.default_rng(seed); n = cv2.resize(r.standard_normal((h // 14 + 4, w // 260 + 4)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC); y = np.mgrid[0:h, 0:w][0].astype(np.float32); s = np.sin(y / h * 70 + n * 1.6 + cv2.resize(r.standard_normal((4, 6)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC) * 6)
    k = (np.clip(s, .1, 1) * .5 + n * .10)[..., None]; return np.clip(rgb(base) * (1 - k * .16) + rgb('#FBE6BF') * .10 * (1 - k), 0, 1)


def board(s, x, y, w, h, k):
    """A beech board with a thick painted lip."""
    p = skia.Path(); r = h * .26; p.addRoundRect(skia.Rect(x, y, x + w, y + h), r, r); s.lay(INK, dil(s, p, 13 * k, 17 * k)); s.extrude(p, '#9A6431', None, 15 * k); m = mask(p, s.w, s.h); grain = np.zeros_like(s.c); X, Y, W, H = int(x) - 2, int(y) - 2, int(w) + 4, int(h) + 4; grain[Y:Y + H, X:X + W] = wood(W, H); s.lay(grain, m)
    q = skia.Path(); i = 5 * k; q.addRoundRect(skia.Rect(x + i, y + i, x + w - i, y + h - i), r - i, r - i); edge = np.clip(m - mask(q, s.w, s.h), 0, 1); s.lay('#FFF0CC', edge * np.linspace(1, .15, s.h, dtype=np.float32)[:, None] ** .5 * .8)


def dil(s, path, grow, drop):
    m = mask(path, s.w, s.h, grow); out = m.copy()
    for i in range(1, int(drop) + 1, 1): out[i:] = np.maximum(out[i:], m[:-i])
    return out


def fill_slits(m, size):
    """Closes gaps too narrow to read, such as those between the legs of the m."""
    k = max(3, int(size) | 1); return np.maximum(m, cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (k, k)), borderType=cv2.BORDER_CONSTANT, borderValue=0))


def gem_word(s, size, x, y, k):
    ps, end = outline('Gem', size, x, y, -size * .012); s.lay(CREAM, fill_slits(dil(s, ps, 27 * k, 25 * k), 60 * k)); s.lay(INK, fill_slits(dil(s, ps, 19 * k, 25 * k), 76 * k))
    for p, t in zip(ps, (RUBY, TOPAZ, SAPPHIRE)): s.extrude(p, t[0], None, 17 * k, 1 * k)
    for i, (p, t) in enumerate(zip(ps, (RUBY, TOPAZ, SAPPHIRE))): m = mask(p, s.w, s.h); s.lay(facets(m, t, 11 + i, size * .145), m)
    return end


def small_words(s, text, size, x, y, k, col=INK):
    ps, end = outline(text, size, x, y, size * .012); s.lay('#FBE6BF', mask(ps, s.w, s.h, 0, 2.5 * k) * .9); s.lay(col, mask(ps, s.w, s.h)); return end


def width(text, size, track=0.): return outline(text, size, 0, 0, track)[1]


def twinkle(s, x, y, r, col='#FFFFFF'):
    from pen import spark
    s.lay(col, mask(spark(x, y, r, .28), s.w, s.h))


def badge(s, x, y, r, k):
    """TD on an emerald enamel stone."""
    p = skia.Path(); pts = [(x + r * 1.12 * math.sin(math.radians(45 * i + 22.5)), y - r * math.cos(math.radians(45 * i + 22.5))) for i in range(8)]; p.moveTo(*pts[0]); [p.lineTo(*q) for q in pts[1:]]; p.close()
    s.lay(CREAM, dil(s, p, 21 * k, 23 * k)); s.lay(INK, dil(s, p, 14 * k, 23 * k)); s.extrude(p, EMERALD[0], None, 14 * k); m = mask(p, s.w, s.h); s.lay(facets(m, EMERALD, 5, r * .62), m)
    size = r * 1.12; w = width('TD', size, size * .02); ps, _ = outline('TD', size, x - w / 2, y + size * .36, size * .02); s.lay('#0A4426', dil(s, ps, 7 * k, 7 * k)); s.lay(CREAM, mask(ps, s.w, s.h))


def stacked(k=2):
    t, size = 176 * k, 560 * k; tw = width('Incremental', t, t * .012); w = width('Gem', size, -size * .012); r = 116 * k; bw, bh = 62 * k + tw + 34 * k + r * 1.7, 226 * k
    s = Sheet(int(bw + 130 * k), int(900 * k)); bx, by = 40 * k, 560 * k; x = bx + (bw - w) / 2 - 6 * k
    board(s, bx, by, bw, bh, k); gem_word(s, size, x, 496 * k, k); small_words(s, 'Incremental', t, bx + 62 * k, by + 170 * k, k); badge(s, bx + bw - r * .72, by + bh / 2 - 6 * k, r, k)
    for u, v, q in ((x + w * .13, 118 * k, 42 * k), (x + w * .955, 222 * k, 32 * k)): twinkle(s, u, v, q)
    return s


def wide(k=2):
    t, size = 168 * k, 500 * k; tw = width('Incremental', t, t * .012); w = width('Gem', size, -size * .012); r = 112 * k; x = 50 * k; bx, by, bh = x + w - 60 * k, 236 * k, 216 * k; bw = 104 * k + tw + 34 * k + r * 1.7
    s = Sheet(int(bx + bw + 110 * k), int(600 * k)); board(s, bx, by, bw, bh, k); gem_word(s, size, x, 446 * k, k); small_words(s, 'Incremental', t, bx + 104 * k, by + 162 * k, k); badge(s, bx + bw - r * .72, by + bh / 2 - 6 * k, r, k)
    for u, v, q in ((x + w * .13, 106 * k, 38 * k), (x + w * .955, 196 * k, 28 * k)): twinkle(s, u, v, q)
    return s


def write(s, path, k=2, most=2040):
    """Scaled down, no wider than Unity's usual 2048, cut to the drawing."""
    a = s.image(); h, w = a.shape[:2]; pre = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]]); q = min(1 / k, most / w); small = cv2.resize(pre, (int(w * q), int(h * q)), interpolation=cv2.INTER_AREA); al = small[..., 3:]; ys, xs = np.nonzero(al[..., 0] > .004); m = 12; y0, y1, x0, x1 = max(0, ys.min() - m), ys.max() + m, max(0, xs.min() - m), xs.max() + m
    c = np.where(al > 0, small[..., :3] / np.maximum(al, 1e-4), rgb(INK)); out = np.dstack([c, al])[y0:y1, x0:x1]; cv2.imwrite(path, (np.clip(out[..., [2, 1, 0, 3]], 0, 1) * 255 + .5).astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9]); print(path, out.shape[1], 'x', out.shape[0], os.path.getsize(path) // 1024, 'KB')


if __name__ == '__main__':
    a = argparse.ArgumentParser(); a.add_argument('--out', default=os.path.join(ROOT, 'Assets', 'Resources', 'Logo')); o = a.parse_args(); os.makedirs(o.out, exist_ok=True); write(stacked(), os.path.join(o.out, 'logo_stacked.png')); write(wide(), os.path.join(o.out, 'logo_wide.png'))
