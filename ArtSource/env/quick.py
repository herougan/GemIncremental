#!/usr/bin/env python3
"""A fast preview of the sample maps, shaded the way the game's lit shader does it: one sun with a shadow map, three-colour
ambient, two lamps, exponential-squared fog. No ray tracing, one core, about ten seconds a picture, no render lock needed.

quick.py <zone>|all ... [--size 960x600] [--gems] [--foes] [--top] [--pitch 52] [--turn -14]
--final fills in every Docs/art/zone_<id>.jpg that is missing or older than its models (JPEG comment "quick").
--sheet shows the pieces side by side instead (also common and projectiles), --only a,b picks some, --spin turns them."""
import argparse
import math
import os
import time

import numpy as np
from PIL import Image

import render as R
from check import kids, props70
from io_scene_fbx import parse_fbx

lin = lambda h: np.array(R.kit.linear(h), np.float32)


class Scene:
    """Collects triangles in map space: x right, y away from the camera, z up."""

    def __init__(self): self.cache, self.bits = {}, []

    def load(self, path):
        if path in self.cache: return self.cache[path]
        root, _ = parse_fbx.parse(path)
        top = {c.id: c for c in root.elems}
        links = [(c.props[1], c.props[2]) for c in top[b'Connections'].elems]
        parent, objs, P, C, G = dict(links), top[b'Objects'], [], [], []
        mats = {m.props[0]: m.props[1].split(b'\x00')[0].decode().split('.')[0] for m in kids(objs, b'Material')}
        models = {m.props[0]: m for m in kids(objs, b'Model')}
        for g in kids(objs, b'Geometry'):
            mid = parent[g.props[0]]
            move, at = np.zeros(3), mid
            while at in models:
                move += [float(x) for x in props70(models[at]).get('Lcl Translation', (0, 0, 0))]
                at = parent.get(at)
            v = np.array(kids(g, b'Vertices')[0].props[0], np.float32).reshape(-1, 3) + move
            i = np.array(kids(g, b'PolygonVertexIndex')[0].props[0])
            i = np.where(i < 0, ~i, i).reshape(-1, 3)
            layer = kids(g, b'LayerElementColor')[0]
            c = np.array(kids(layer, b'Colors')[0].props[0], np.float32).reshape(-1, 4)[:, :3]
            idx = kids(layer, b'ColorIndex')
            c = (c[np.array(idx[0].props[0])] if idx else c).reshape(-1, 3, 3)
            names = [mats[a] for a, b in links if b == mid and a in mats]
            layer = kids(g, b'LayerElementMaterial')
            m = np.array(kids(layer[0], b'Materials')[0].props[0]) if layer else np.zeros(1, int)
            m = np.broadcast_to(m, len(i)) if len(m) == 1 else m
            P.append(np.stack([v[i][..., 0], -v[i][..., 2], v[i][..., 1]], -1))
            C.append(np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4))
            G.append(np.array([n == 'Glow' for n in names])[m])
        self.cache[path] = out = np.concatenate(P).astype(np.float32), np.concatenate(C).astype(np.float32), np.concatenate(G)
        return out

    def height(self, path): return float(self.load(path)[0][..., 2].max())

    def put(self, path, x, y, z=0.0, yaw=0.0, scale=1.0):
        if not os.path.exists(path): return False
        p, c, g = self.load(path)
        s, k = math.sin(math.radians(yaw)) * scale, math.cos(math.radians(yaw)) * scale
        self.bits.append((p @ np.array([[k, s, 0], [-s, k, 0], [0, 0, scale]], np.float32) + np.array([x, y, z], np.float32), c, g))
        return True


def splat(xy, depth, size, keep):
    """Covers every pixel each triangle touches with sample points; returns, per pixel, the nearest triangle and where on it."""
    w, h = size
    edge = np.max(np.linalg.norm(xy - np.roll(xy, 1, 1), axis=2), axis=1)
    lo, hi = xy.min(1), xy.max(1)
    keep = keep & (hi[:, 0] > 0) & (hi[:, 1] > 0) & (lo[:, 0] < w) & (lo[:, 1] < h)
    ks = np.clip(np.ceil(edge * 1.15).astype(int), 1, 400)
    zbuf, hit = np.full(w * h, np.inf, np.float32), np.full(w * h, -1, np.int32)
    for k in np.unique(ks[keep]):
        t = np.nonzero(keep & (ks == k))[0]
        i, j = np.meshgrid(np.arange(k), np.arange(k))
        up, dn = (i + j) < k, (i + j) < k - 1
        b = np.concatenate([np.stack([i[up] + 1 / 3, j[up] + 1 / 3], 1), np.stack([i[dn] + 2 / 3, j[dn] + 2 / 3], 1)]) / k
        b = np.stack([1 - b.sum(1), b[:, 0], b[:, 1]], 1).astype(np.float32)
        for part in np.array_split(t, max(1, len(t) * len(b) // 400_000)):
            x, y = ((xy[part, :, c] @ b.T).ravel() for c in (0, 1))
            d = (depth[part] @ b.T).ravel()
            ok = np.nonzero((x >= 0) & (y >= 0) & (x < w) & (y < h))[0]
            p = y[ok].astype(np.int32) * w + x[ok].astype(np.int32)
            near = d[ok] < zbuf[p]
            ok, p = ok[near], p[near]
            order = np.argsort(-d[ok])  # nearest written last
            zbuf[p[order]] = d[ok][order]
            hit[p[order]] = part[ok[order] // len(b)]
    return zbuf, hit


def picture(name, opt):
    t0, pal, sc = time.time(), R.PALETTES.get(name, R.PALETTES['orchard']), Scene()
    if opt.sheet:
        lamps, folder = [], os.path.join(R.ART, 'Projectiles') if name == 'projectiles' else os.path.join(R.ART, 'Env', name)
        files = [f for f in sorted(os.listdir(folder)) if f.endswith('.fbx') and (not opt.only or f[:-4] in opt.only.split(','))]
        cols = min(7, max(3, math.ceil(len(files) / 2)))
        for i, f in enumerate(files): sc.put(os.path.join(folder, f), (i % cols) * 1.7, -(i // cols) * 1.9, 0, opt.spin, 4 if name == 'projectiles' else 1)
        rows = math.ceil(len(files) / cols)
        opt.aim, opt.dist = ((cols - 1) * .85, -(rows - 1) * .95, .3), max(cols * 1.7, rows * 1.9 * 1.6) * 1.6
    else:
        plots, lamps = R.compose(name, sc)
        if opt.gems: R.visitors(sc, name, plots, R.ROUTES[(list(R.PALETTES).index(name) - 1) % 3], opt.foes)
    P, C, G = (np.concatenate([b[i] for b in sc.bits]) for i in range(3))
    P = P.astype(np.float32)
    N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
    # sun
    p, y = math.radians(pal['lightPitch']), math.radians(pal['lightYaw'])
    way = np.array([math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)])
    sx = np.cross(way, [0, 0, 1]); sx /= np.linalg.norm(sx)
    sy = np.cross(sx, way)
    res, span = 1800, 30.0
    mid = np.array([6.5, 4.5, 0])
    flat = lambda q: np.stack([((q - mid) @ sx / span + .5) * res, ((q - mid) @ sy / span + .5) * res], -1).astype(np.float32)
    shadow, _ = splat(flat(P), (P @ way).astype(np.float32), (res, res), N @ way < 0)
    # camera
    pitch, turn, dist, fov, aim = (89.9, 0, 26, 36, (6.5, 4.5, 0)) if opt.top else (38, 0, opt.dist, 38, opt.aim) if opt.sheet else (opt.pitch, opt.turn, 22.5, 38, (6.4, 4.3, 0))
    a, b = math.radians(pitch), math.radians(turn)
    f = np.array([math.sin(b) * math.cos(a), math.cos(b) * math.cos(a), -math.sin(a)])
    r = np.array([math.cos(b), -math.sin(b), 0])
    u, eye = np.cross(r, f), np.array(aim) - f * dist
    k = 2
    W, H = opt.size[0] * k, opt.size[1] * k
    V = P - eye
    d = (V @ f).astype(np.float32)
    s = W / 2 / math.tan(math.radians(fov) / 2)
    xy = np.stack([W / 2 + V @ r / d * s, H / 2 - V @ u / d * s], -1).astype(np.float32)
    zb, hit = splat(xy, 1 / -d, (W, H), ((P[:, 0] - eye) * N).sum(1) < 0)
    img = np.broadcast_to(lin(pal['fog']), (W * H, 3)).copy()
    for px in np.array_split(np.nonzero(hit >= 0)[0], 12):
        tri, z = hit[px], -1 / zb[px]
        ray = np.stack([(px % W + .5 - W / 2) / s, (H / 2 - px // W - .5) / s], 1)
        pos = eye + (f + ray[:, :1] * r + ray[:, 1:] * u) * z[:, None]
        # vertex colour across the triangle
        A, e1, e2, n = P[tri, 0], P[tri, 1] - P[tri, 0], P[tri, 2] - P[tri, 0], N[tri]
        q = pos - A
        d11, d12, d22, q1, q2 = (e1 * e1).sum(1), (e1 * e2).sum(1), (e2 * e2).sum(1), (q * e1).sum(1), (q * e2).sum(1)
        den = d11 * d22 - d12 * d12 + 1e-12
        b1, b2 = np.clip((d22 * q1 - d12 * q2) / den, 0, 1)[:, None], np.clip((d11 * q2 - d12 * q1) / den, 0, 1)[:, None]
        base = C[tri, 0] * np.clip(1 - b1 - b2, 0, 1) + C[tri, 1] * b1 + C[tri, 2] * b2
        # light
        up = n[:, 2:3]
        lit = np.where(up > 0, lin(pal['ambientEquator']) * (1 - up) + lin(pal['ambientSky']) * up, lin(pal['ambientEquator']) * (1 + up) - lin(pal['ambientGround']) * up)
        st, own, shade = flat(pos + n * .03), pos @ way, np.zeros(len(px), np.float32)
        for ox, oy in ((-.7, -.7), (.7, -.7), (-.7, .7), (.7, .7), (0, 0)):
            ix, iy = np.clip(st[:, 0] + ox, 0, res - 1).astype(int), np.clip(st[:, 1] + oy, 0, res - 1).astype(int)
            shade += shadow[iy * res + ix] > own - .05
        lit += lin(pal['light']) * pal['lightIntensity'] * (np.clip(-n @ way, 0, 1) * shade / 5)[:, None]
        for x, yy, zz, col, power in lamps:
            to = np.array([x, yy, zz]) - pos
            d2 = (to * to).sum(1)
            lit += lin(col) * (power / (4 * math.pi ** 2) * np.clip((to * n).sum(1) / np.sqrt(d2), 0, 1) / np.maximum(d2, .04) * np.clip(1 - (d2 / 16) ** 2, 0, 1) ** 2)[:, None]
        out = np.where(G[tri][:, None], base * R.GLOW, base * lit)
        k_fog = np.exp(-(pal['fogDensity'] * z) ** 2)[:, None] if not opt.top else 1
        img[px] = out * k_fog + lin(pal['fog']) * (1 - k_fog)
    img = np.clip(img, 0, 1)
    img = np.where(img <= .0031308, img * 12.92, 1.055 * img ** (1 / 2.4) - .055)
    im = Image.fromarray((img.reshape(H, W, 3) * 255 + .5).astype(np.uint8)).resize(opt.size, Image.BOX)
    path = os.path.join(opt.out, f'quick_{name}{"_top" if opt.top else "_sheet" if opt.sheet else ""}.jpg')
    if opt.final: path = os.path.join(R.ROOT, 'Docs', 'art', f'zone_{name}.jpg')
    R.bloomed(im).save(path, quality=90, comment=b'quick')
    print(f'{path}  {len(P)} tris  {time.time() - t0:.0f}s', flush=True)


if __name__ == '__main__':
    a = argparse.ArgumentParser()
    a.add_argument('names', nargs='+')
    a.add_argument('--size', default='960x600')
    a.add_argument('--out', default='/tmp/env')
    a.add_argument('--pitch', type=float, default=52)
    a.add_argument('--turn', type=float, default=-14)
    a.add_argument('--gems', action='store_true')
    a.add_argument('--foes', action='store_true')
    a.add_argument('--top', action='store_true')
    a.add_argument('--sheet', action='store_true')
    a.add_argument('--final', action='store_true')
    a.add_argument('--only')
    a.add_argument('--spin', type=float, default=0)
    o = a.parse_args()
    o.size = tuple(int(x) for x in o.size.split('x'))
    for z in ([z for z in R.PALETTES if z[0] != '_'] if o.names == ['all'] else o.names):
        if not (o.final and R.up_to_date(z)): picture(z, o)
