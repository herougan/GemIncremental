"""A small software renderer for drafts, so looking at a model doesn't need a Cycles run. Lit much like the
game's toy shader: wrapped key light, soft sky, rim, a little shine, vertex colours."""
import math
import numpy as np
import numba as nb
import bpy

SHINE = {'Eye': (.9, 60), 'Metal': (.7, 30), 'Gold': (.7, 26), 'Shell': (.45, 28), 'Ice': (.7, 40), 'Skin': (.14, 14), 'Leaf': (.1, 12)}


def soup(objs):
    """Triangles in world space: positions, corner normals, corner colours (linear), role shine and glow."""
    bpy.context.view_layer.update()
    P, N, C, S = [], [], [], []
    for ob in objs.values():
        me = ob.data
        me.calc_loop_triangles()
        nt = len(me.loop_triangles)
        vi = np.empty(nt * 3, int); me.loop_triangles.foreach_get('vertices', vi)
        li = np.empty(nt * 3, int); me.loop_triangles.foreach_get('loops', li)
        mi = np.empty(nt, int); me.loop_triangles.foreach_get('material_index', mi)
        co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', co)
        no = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get('vector', no)
        col = np.empty(len(me.loops) * 4); me.color_attributes['Col'].data.foreach_get('color', col)
        w = np.array(ob.matrix_world); R = w[:3, :3].T
        P.append((co.reshape(-1, 3)[vi] @ R + w[:3, 3]).reshape(-1, 3, 3))
        N.append((no.reshape(-1, 3)[li] @ R).reshape(-1, 3, 3)); C.append(col.reshape(-1, 4)[li, :3].reshape(-1, 3, 3))
        r = [m.name for m in me.materials]
        S.append(np.array([(*SHINE.get(r[i], (.0, 10)), 1. if r[i] == 'Glow' else 0.) for i in mi]).reshape(-1, 3))
    return [np.concatenate(x) for x in (P, N, C, S)]


@nb.njit(cache=True, fastmath=True)
def raster(sx, sy, sz, N, C, S, W, L1, L2, L3, V, img, zb):
    for t in range(sx.shape[0]):
        x0, x1, x2 = sx[t]; y0, y1, y2 = sy[t]
        ar = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
        if ar >= 0: continue                                  # back faces are culled, as on the phone
        for y in range(max(0, int(min(y0, y1, y2))), min(W - 1, int(max(y0, y1, y2)) + 1) + 1):
            for x in range(max(0, int(min(x0, x1, x2))), min(W - 1, int(max(x0, x1, x2)) + 1) + 1):
                px, py = x + .5, y + .5
                a = ((x1 - px) * (y2 - py) - (x2 - px) * (y1 - py)) / ar
                b = ((x2 - px) * (y0 - py) - (x0 - px) * (y2 - py)) / ar
                c = 1 - a - b
                if a < 0 or b < 0 or c < 0: continue
                z = a * sz[t, 0] + b * sz[t, 1] + c * sz[t, 2]
                if z >= zb[y, x]: continue
                zb[y, x] = z
                n = a * N[t, 0] + b * N[t, 1] + c * N[t, 2]
                n = n / max(1e-9, math.sqrt(n[0] ** 2 + n[1] ** 2 + n[2] ** 2))
                k = a * C[t, 0] + b * C[t, 1] + c * C[t, 2]
                d1 = max(0., (n[0] * L1[0] + n[1] * L1[1] + n[2] * L1[2] + .25) / 1.25)
                d2 = max(0., n[0] * L2[0] + n[1] * L2[1] + n[2] * L2[2])
                nv = max(0., n[0] * V[0] + n[1] * V[1] + n[2] * V[2])
                rim = (1 - nv) ** 3 * max(0., .4 + n[2])
                h = L1 + V; h = h / math.sqrt(h[0] ** 2 + h[1] ** 2 + h[2] ** 2)
                sp = S[t, 0] * max(0., n[0] * h[0] + n[1] * h[1] + n[2] * h[2]) ** S[t, 1]
                up = .5 + .5 * n[2]
                r = (.34 + .16 * up + .72 * d1 + .10 * d2, .32 + .20 * up + .66 * d1 + .11 * d2, .34 + .25 * up + .56 * d1 + .14 * d2)
                for i in range(3):
                    v = k[i] * r[i] + rim * .22 * (.4 + k[i]) + sp
                    if S[t, 2] > 0: v = k[i] * 1.08
                    img[y, x, i] = v
                img[y, x, 3] = 1


def render(objs, px, yaw=-28, pitch=17, fill=.92, box=None, data=None):
    """Orthographic picture as an RGBA uint8 array; box fixes the frame instead of fitting the model."""
    P, N, C, S = data or soup(objs)
    W = px * 2
    y, p = math.radians(yaw), math.radians(pitch)
    fwd = np.array([-math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)])
    right = np.array([math.cos(y), math.sin(y), 0]); up = np.cross(right, fwd)
    X, Y, Z = P @ right, P @ up, P @ fwd
    if box: cx, cy, half = np.array([0, 0, box[1]]) @ right, np.array([0, 0, box[1]]) @ up, box[0]
    else:
        cx, cy = (X.min() + X.max()) / 2, (Y.min() + Y.max()) / 2
        half = max(X.max() - X.min(), Y.max() - Y.min()) / 2 / fill
    k = W / 2 / half
    img = np.zeros((W, W, 4)); zb = np.full((W, W), 1e9)
    u = lambda v: np.array(v, float) / np.linalg.norm(v)
    raster((X - cx) * k + W / 2, W / 2 - (Y - cy) * k, Z, N, C, S, W, u((-.55, -.75, .85)), u((.9, -.35, .15)), u((.25, 1, .55)), -fwd, img, zb)
    img = img.reshape(px, 2, px, 2, 4).sum((1, 3)) / 4
    a = img[..., 3:]
    c = np.clip(np.where(a > 0, img[..., :3] / np.maximum(a, 1e-6), 0), 0, 1)
    c = np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055)
    return (np.concatenate([c, a], 2) * 255 + .5).astype(np.uint8)
