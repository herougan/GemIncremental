#!/usr/bin/env python3
"""A tiny software renderer that shows the exported look (flat vertex colours, one sun, a sharp highlight) from the game's
camera, without Cycles. It is what a phone will show, so silhouettes and colours are judged here first.

    python3 gameview.py OUT_DIR [--size 160] [--el 50] [ids...]"""
import argparse, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build
from gemlib import *
from PIL import Image

ROLE = {'Gem': (.25, .9, 40, .12), 'Metal': (.2, .9, 18, .05), 'Stone': (.35, .15, 8, 0), 'Glow': (1, 0, 1, 1)}  # ambient, gloss, sharpness, self-light


def draw(parts, size=160, az=24, el=27, fill=.93, ss=3, extent=None):
    a, e = math.radians(az), math.radians(el); d = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)])
    Q = look(d); W = size * ss; img = np.zeros((W, W, 4)); zb = np.full((W, W), -1e9)
    L = Q @ (np.array([-.55, .75, .6]) / np.linalg.norm([-.55, .75, .6])); H = L + d; H /= np.linalg.norm(H)
    P = np.vstack([np.array(m.v) + off for m, off in parts]) @ Q
    lo, hi = P[:, :2].min(0), P[:, :2].max(0); c = (lo + hi) / 2 if extent is None else np.array([0, (np.array([0, 0, .5]) @ Q)[1]]); ext = max(hi - lo) / fill if extent is None else extent
    for m, off in parts:
        V = (np.array(m.v) + off) @ Q; S = np.stack([(V[:, 0] - c[0]) / ext * W + W / 2, W / 2 - (V[:, 1] - c[1]) / ext * W, V[:, 2]], 1)
        vn = np.zeros((len(m.v), 3)); ns = [m.normal(i) for i in range(len(m.f))]
        for i, f in enumerate(m.f):
            if m.s[i]:
                for k in f: vn[k] += ns[i]
        for i, f in enumerate(m.f):
            if ns[i] @ d <= 0: continue
            amb, gl, sh, se = ROLE[m.m[i]]
            col = []
            for k, cc in zip(f, m.c[i]):
                n = ns[i] if not m.s[i] else vn[k] / (np.linalg.norm(vn[k]) + 1e-9)
                lam = max(n @ L, 0); sky = .5 + .5 * n[2]; lin = np.asarray(cc) ** 2.2
                o = lin * (se + amb * (.45 + .55 * sky) + .95 * lam) + gl * .55 * max(n @ H, 0) ** sh * (lin if m.m[i] == 'Metal' else 1) if m.m[i] != 'Glow' else lin * 1.1
                col.append(o)
            for t in range(1, len(f) - 1):
                ids = (f[0], f[t], f[t + 1]); C = np.array([col[0], col[t], col[t + 1]]); p = S[list(ids)]
                x0, y0 = np.floor(p[:, :2].min(0)).astype(int); x1, y1 = np.ceil(p[:, :2].max(0)).astype(int) + 1
                x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W), min(y1, W)
                if x1 <= x0 or y1 <= y0: continue
                X, Y = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5)
                D = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
                if abs(D) < 1e-9: continue
                u = ((p[1, 1] - p[2, 1]) * (X - p[2, 0]) + (p[2, 0] - p[1, 0]) * (Y - p[2, 1])) / D
                v = ((p[2, 1] - p[0, 1]) * (X - p[2, 0]) + (p[0, 0] - p[2, 0]) * (Y - p[2, 1])) / D; w = 1 - u - v
                z = u * p[0, 2] + v * p[1, 2] + w * p[2, 2]; sub = zb[y0:y1, x0:x1]
                ok = (u >= -1e-6) & (v >= -1e-6) & (w >= -1e-6) & (z > sub)
                sub[ok] = z[ok]; img[y0:y1, x0:x1][ok] = np.concatenate([(u[ok, None] * C[0] + v[ok, None] * C[1] + w[ok, None] * C[2]), np.ones((ok.sum(), 1))], 1)
    img = img.reshape(size, ss, size, ss, 4).mean((1, 3)); al = img[..., 3:]; rgb = np.clip(img[..., :3] / np.maximum(al, 1e-6), 0, 1) ** (1 / 2.2)
    return Image.fromarray((np.concatenate([rgb, al], 2) * 255 + .5).astype(np.uint8), 'RGBA')


if __name__ == '__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('out'); ap.add_argument('ids', nargs='*'); ap.add_argument('--size', type=int, default=160); ap.add_argument('--el', type=float, default=27); ap.add_argument('--az', type=float, default=24); ap.add_argument('--extent', type=float)
    A = ap.parse_args(); os.makedirs(A.out, exist_ok=True); from sheet import expand
    for i in expand(A.ids) if A.ids else build.INFO:
        if i not in build.GEMS: continue
        b, m, z = build.assemble(i); draw([(b, np.zeros(3)), (m, np.array([0, 0, z]))], A.size, A.az, A.el, extent=A.extent).save(f'{A.out}/{i}.png')
