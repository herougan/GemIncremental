#!/usr/bin/env python3
"""Makes the splash pictures.

splash.py sketch <name>.. [--size 720] [--brush]   a quick look, no Cycles and no lock, to <work>/sk_<name>.jpg
splash.py render <name>.. [--size 1440] [--samples 16] [--budget 440] [--missing]
                                                   Cycles, to <work>/<name>.exr; starts no new one after the budget and then exits with 3
splash.py paint <name>..                            paints the renders: Assets/Resources/Splash/<name>.jpg and <name>_p.jpg
splash.py sheet                                     Docs/art/splash.jpg
Names may be `all`. Wrap `render` in: flock -o /tmp/heavy.lock
"""
import argparse
import json
import os
import sys
import time

import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
OUT, APP, FULL, WIDE = os.path.join(ROOT, 'Assets', 'Resources', 'Splash'), os.path.join(ROOT, 'Assets', 'AppIcon'), 1920, 1080


def crops(name, c):
    """The wide and the tall picture out of a square one, 1920 x 1080 and 1080 x 1920 or in proportion."""
    from scenes import CROP
    n = c.shape[0]; cy, cx, room = CROP[name]; k = WIDE / FULL; h = n * k; y = int(round(np.clip(cy * n - h / 2, 0, n - h))); wide = c[y:y + int(round(h))]
    th, tw = n * room, n * room * k; x, y = int(round(np.clip(cx * n - tw / 2, 0, n - tw))), int(round((n - th) / 2)); return wide, c[y:y + int(round(th)), x:x + int(round(tw))]


def fit(c, w, h): return c if c.shape[:2] == (h, w) else np.clip(cv2.resize(c, (w, h), interpolation=cv2.INTER_AREA if c.shape[0] > h else cv2.INTER_LANCZOS4), 0, 1)


def to8(c): return (np.clip(c, 0, 1) * 255 + .5).astype(np.uint8)[..., ::-1]


def save(path, c, lo=230, hi=430):
    """As a JPEG of about 200 to 450 KB."""
    q = 92
    while q > 60:
        ok, b = cv2.imencode('.jpg', to8(c), [cv2.IMWRITE_JPEG_QUALITY, q, cv2.IMWRITE_JPEG_PROGRESSIVE, 1, cv2.IMWRITE_JPEG_OPTIMIZE, 1])
        if len(b) < hi * 1024: break
        q -= 3
    open(path, 'wb').write(b.tobytes()); print(f'{os.path.basename(path)}  {len(b) // 1024} KB  q{q}', flush=True)


def sketch(name, o):
    import paint, scenes, sketch as K, stage
    t = time.time(); S = stage.Stage(o.size, 1); S.room = paint.ROOM = scenes.CROP[name][2]; scenes.SETS[name](S); r = K.sketch(S, o.size // 2 if o.fast else o.size, 2 if o.fast else 1); c, who = scenes.PAINT[name](r, o.size, S.spots())
    if o.brush: c = paint.brush(c, who)
    wide, tall = crops(name, c); h = wide.shape[0]; t2 = cv2.resize(tall, (int(tall.shape[1] * h / tall.shape[0]), h), interpolation=cv2.INTER_AREA)
    cv2.imwrite(os.path.join(o.work, f'sk_{name}.jpg'), to8(np.hstack([wide, t2])), [cv2.IMWRITE_JPEG_QUALITY, 90]); print(name, f'{time.time() - t:.0f}s', flush=True)


def render(name, o):
    import scenes, stage
    t = time.time(); S = stage.Stage(o.size, o.samples); S.room = scenes.CROP[name][2]; scenes.SETS[name](S); p = os.path.join(o.work, name); S.shoot(p + '.exr'); json.dump(S.spots(), open(p + '.json', 'w')); print(f'{name} rendered {time.time() - t:.0f}s', flush=True)


def app_icon(o):
    """The square icon, and the layers Android masks and moves by itself: their middle two thirds are what's sure to be seen."""
    import paint, scenes, stage
    from icons import draw
    n = 1024; p = os.path.join(o.work, 'app_icon'); r = stage.read(p + '.exr'); c, who = scenes.PAINT['app_icon'](r, n, {}); c = paint.brush(c, who, size=1.5, bold=.8); ground = paint.brush(paint.grade(scenes.icon_ground(n), 1., 1.1, sat=1.18, shadows='#2a1458', lights='#fff4d0', split=.10), who * 0, size=1.5, bold=.8)
    a = cv2.resize(r['a'], (n, n), interpolation=cv2.INTER_CUBIC); a = np.clip((a - .08) / .84, 0, 1); k = .70; m = int(n * k); small = lambda x: cv2.resize(x, (m, m), interpolation=cv2.INTER_AREA); al, col = small(a), small(c * a[..., None]); o0 = (n - m) // 2; fore = np.zeros((n, n, 4), np.uint8)
    fore[o0:o0 + m, o0:o0 + m] = np.dstack([to8(col / np.maximum(al, 1e-3)[..., None]), np.uint8(np.clip(al, 0, 1) * 255 + .5)]); mono = np.zeros((n, n, 4), np.uint8); mono[..., :3] = 255; q = 440; g = draw('core', q)[..., 3]; g0 = (n - q) // 2; mono[g0:g0 + q, g0:g0 + q, 3] = g
    os.makedirs(OUT, exist_ok=True); os.makedirs(APP, exist_ok=True); w = lambda f, x: cv2.imwrite(f, x, [cv2.IMWRITE_PNG_COMPRESSION, 9]); w(os.path.join(OUT, 'app_icon.png'), to8(c)); w(os.path.join(APP, 'icon_foreground.png'), fore); w(os.path.join(APP, 'icon_background.png'), to8(ground)); w(os.path.join(APP, 'icon_monochrome.png'), mono); print('app icon painted', flush=True)


def paintings(name, o):
    if name == 'app_icon': return app_icon(o)
    import paint, scenes, stage
    t = time.time(); p = os.path.join(o.work, name); r = stage.read(p + '.exr'); paint.ROOM = scenes.CROP[name][2]; n = int(round(FULL / paint.ROOM / 8)) * 8; c, who = scenes.PAINT[name](r, n, json.load(open(p + '.json'))); c = paint.brush(c, who, size=paint.ROOM); os.makedirs(OUT, exist_ok=True)
    wide, tall = crops(name, c); save(os.path.join(OUT, name + '.jpg'), fit(wide, FULL, WIDE)); save(os.path.join(OUT, name + '_p.jpg'), fit(tall, WIDE, FULL)); print(f'{name} painted {time.time() - t:.0f}s', flush=True)


def sheet(names):
    W, H, T = 480, 270, 152; cols = 3; rows = -(-len(names) // cols); im = np.full((rows * (H + 12) + 12, cols * (W + T + 24) + 12, 3), 24, np.uint8)
    for i, n in enumerate(names):
        x, y = 12 + (i % cols) * (W + T + 24), 12 + (i // cols) * (H + 12); a, b = (cv2.imread(os.path.join(OUT, n + s + '.jpg')) for s in ('', '_p'))
        im[y:y + H, x:x + W] = cv2.resize(a, (W, H), interpolation=cv2.INTER_AREA); im[y:y + H, x + W + 4:x + W + 4 + T] = cv2.resize(b, (T, H), interpolation=cv2.INTER_AREA)
    cv2.imwrite(os.path.join(ROOT, 'Docs', 'art', 'splash.jpg'), im, [cv2.IMWRITE_JPEG_QUALITY, 88])


if __name__ == '__main__':
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter); a.add_argument('do', choices=('sketch', 'render', 'paint', 'sheet')); a.add_argument('names', nargs='*'); a.add_argument('--work', default='/tmp/a2d/splash')
    a.add_argument('--size', type=int, default=0); a.add_argument('--samples', type=int, default=16); a.add_argument('--budget', type=float, default=440); a.add_argument('--brush', action='store_true'); a.add_argument('--fast', action='store_true'); a.add_argument('--missing', action='store_true'); o = a.parse_args()
    os.makedirs(o.work, exist_ok=True); from scenes import SETS
    names = list(SETS) if not o.names or o.names == ['all'] else o.names; o.size = o.size or (720 if o.do == 'sketch' else 1440); t = time.time()
    if o.do == 'sheet': sheet([n for n in names if n != 'app_icon']); sys.exit()
    if o.do == 'render' and o.missing: names = [n for n in names if not os.path.exists(os.path.join(o.work, n + '.json'))]
    for n in names:
        if o.do == 'render' and time.time() - t > o.budget: print('out of time before', n); sys.exit(3)
        dict(sketch=sketch, render=render, paint=paintings)[o.do](n, o)
