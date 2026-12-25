"""A thumbnail renderer for composing: a z-buffer with plain lambert light and one sun shadow. It needs no Cycles and
no render lock, takes a few seconds, and writes the same buffers as Stage.shoot, so paint.py can work on it too."""
import math

import bpy
import numba as nb
import numpy as np


def soup(stage):
    """Every triangle on stage in world space: corners, linear colours, glow and shine, masks."""
    bpy.context.view_layer.update(); P, C, G, W = [], [], [], []
    cache = {}
    for o in bpy.context.scene.objects:
        if o.type != 'MESH' or o.hide_render: continue
        me = o.data
        if me.name not in cache:
            me.calc_loop_triangles(); n = len(me.loop_triangles)
            vi = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('vertices', vi); li = np.empty(n * 3, np.int32); me.loop_triangles.foreach_get('loops', li)
            mi = np.empty(n, np.int32); me.loop_triangles.foreach_get('material_index', mi); co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
            ca = me.color_attributes['Col']; col = np.empty(len(ca.data) * 4, np.float32); ca.data.foreach_get('color', col)
            role = [m.name[2:].split('.')[0] for m in me.materials]
            cache[me.name] = co.reshape(-1, 3)[vi], col.reshape(-1, 4)[li, :3].reshape(-1, 3, 3), np.array([{'Glow': 1., 'Gem': .35}.get(r, 0.) for r in role], np.float32)[mi], np.array([r == 'Eye' for r in role], np.float32)[mi]
        p, c, g, e = cache[me.name]; m = np.array(o.matrix_world, np.float32); n = len(g)
        P.append((p @ m[:3, :3].T + m[:3, 3]).reshape(-1, 3, 3)); C.append(np.clip(c * o['shade'], 0, 1)); G.append(g * o['lit'])
        w = np.zeros((n, 3), np.float32); w[:, 0], w[:, 1] = o.color[0], o.color[1]; w[:, 2] = np.maximum(e, o.color[2]); W.append(w)
    return [np.concatenate(a).astype(np.float32) for a in (P, C, G, W)]


@nb.njit(cache=True, fastmath=True)
def raster(xy, iz, w, h, zb, hit, b0, b1):
    """Nearest triangle per pixel; iz is 1/depth, larger is nearer."""
    for t in range(xy.shape[0]):
        x0, y0, x1, y1, x2, y2 = xy[t, 0, 0], xy[t, 0, 1], xy[t, 1, 0], xy[t, 1, 1], xy[t, 2, 0], xy[t, 2, 1]
        if iz[t, 0] <= 0 or iz[t, 1] <= 0 or iz[t, 2] <= 0: continue
        ar = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
        if abs(ar) < 1e-9: continue
        lx, hx = max(0, int(min(x0, x1, x2))), min(w - 1, int(max(x0, x1, x2)) + 1); ly, hy = max(0, int(min(y0, y1, y2))), min(h - 1, int(max(y0, y1, y2)) + 1)
        for y in range(ly, hy + 1):
            for x in range(lx, hx + 1):
                px, py = x + .5, y + .5
                a = ((x1 - px) * (y2 - py) - (x2 - px) * (y1 - py)) / ar; b = ((x2 - px) * (y0 - py) - (x0 - px) * (y2 - py)) / ar; c = 1 - a - b
                if a < 0 or b < 0 or c < 0: continue
                z = a * iz[t, 0] + b * iz[t, 1] + c * iz[t, 2]
                if z > zb[y, x]: zb[y, x] = z; hit[y, x] = t; b0[y, x] = a * iz[t, 0] / z; b1[y, x] = b * iz[t, 1] / z


def view(P, w, h): return np.zeros((h, w), np.float32), np.full((h, w), -1, np.int32), np.zeros((h, w), np.float32), np.zeros((h, w), np.float32)


def sketch(stage, size=480, over=2):
    P, C, G, W = soup(stage); s = size * over; M = np.array(stage.s.camera.matrix_world, np.float32); R, eye = M[:3, :3], M[:3, 3]
    Q = (P - eye) @ R; d = -Q[..., 2]; near = d.min(1) > .03; P, C, G, W, Q, d = (a[near] for a in (P, C, G, W, Q, d)); f = s / 2 / math.tan(stage.fov / 2)
    xy = np.stack([s / 2 + Q[..., 0] / d * f, s / 2 - Q[..., 1] / d * f], -1).astype(np.float32); zb, hit, b0, b1 = view(P, s, s); raster(xy, 1 / d, s, s, zb, hit, b0, b1)
    m = hit >= 0; t = hit[m]; A = np.stack([b0[m], b1[m], 1 - b0[m] - b1[m]], 1)[..., None]
    pos, col = (P[t] * A).sum(1), (C[t] * A).sum(1); n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9; n = n[t]
    to = eye - pos; n = np.where((n * to).sum(1, keepdims=True) < 0, -n, n)
    ramp = stage.s.world.node_tree.nodes; e = next(x for x in ramp if x.type == 'VALTORGB').color_ramp; pw = next(x for x in ramp if x.type == 'BACKGROUND').inputs[1].default_value
    up = np.clip(.5 - n[:, 2] * .5, 0, 1); lut = np.array([e.evaluate(i / 63)[:3] for i in range(64)], np.float32); lit = lut[(up * 63).astype(int)] * pw
    for o in bpy.context.scene.objects:
        if o.type != 'LIGHT': continue
        L, K = o.data, np.array(o.data.color[:], np.float32) * o.data.energy; mw = np.array(o.matrix_world, np.float32); way = -mw[:3, 2]
        if L.type == 'SUN':
            res = 1400; mid = pos.mean(0); mid = np.median(pos, 0); sx, sy = mw[:3, 0], mw[:3, 1]; k = res / 40
            q = np.stack([(P - mid) @ sx * k + res / 2, (P - mid) @ sy * k + res / 2], -1).astype(np.float32); dep = (P - mid) @ way; big = 1 / (dep + 200.); zs, _, _, _ = z4 = view(P, res, res); raster(q, big.astype(np.float32), res, res, *z4)
            pp = pos + n * .04; u, v = ((pp - mid) @ sx * k + res / 2), ((pp - mid) @ sy * k + res / 2); mine = 1 / ((pp - mid) @ way + 200.); shade = np.zeros(len(pp), np.float32)
            for ox, oy in ((0, 0), (-1, -.5), (1, .5), (.5, -1), (-.5, 1)):
                iu, iv = np.clip(u + ox, 0, res - 1).astype(int), np.clip(v + oy, 0, res - 1).astype(int); shade += zs[iv, iu] <= mine * 1.0004
            lit += K / math.pi * (np.clip(-(n @ way), 0, 1) * shade / 5)[:, None]
        else:
            r = mw[:3, 3] - pos; d2 = (r * r).sum(1); c = np.clip((r * n).sum(1) / np.sqrt(d2), 0, 1); k = 1 / (4 * math.pi ** 2)
            if L.type == 'AREA': c = c * np.clip(-(r @ way) / np.sqrt(d2), 0, 1); k = 1 / (math.pi ** 2)
            if L.type == 'SPOT': ca = -(r @ way) / np.sqrt(d2); a1 = math.cos(L.spot_size / 2); c = c * np.clip((ca - a1) / max(1e-3, (1 - a1) * L.spot_blend), 0, 1)
            lit += K * (k * c / np.maximum(d2, .02))[:, None]
    g = G[t][:, None]; out = np.zeros((s, s, 3), np.float32); out[m] = col * lit * np.where(g >= .9, .05, 1) + col * g
    far = np.ones((s, s), np.float32); far[m] = np.clip(-(((pos - eye) @ R)[:, 2]) / stage.far, 0, 1); who = np.zeros((s, s, 3), np.float32); who[m] = W[t]
    box = lambda a: a.reshape(size, over, size, over, -1).mean((1, 3)); return dict(rgb=box(out), a=box(m[..., None].astype(np.float32))[..., 0], far=box(far)[..., 0], who=box(who))
