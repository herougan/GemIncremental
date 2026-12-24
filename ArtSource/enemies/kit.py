"""Low-poly modelling kit for the enemies.

Design frame: +X is the creature's right, +Y is forward, +Z is up, origin at the feet.
Everything is plain geometry in numpy until `blend.py` turns it into Blender objects, so a model is
just a few dozen lines of "ball here, tube there" and rebuilds in a fraction of a second.

G      a chunk of geometry: vertices, faces, and per face a colour, a material role and a smooth flag
Model  named parts (Body, Head, ArmL ...) made of chunks, each with a pivot
"""
import math
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree
from mathutils.geometry import tessellate_polygon

TAU = math.tau
DETAIL = 1.     # below 1 makes round things a little coarser; bodies.enemy lowers it for a model over its budget


def _seg(n): return n if n <= 5 or DETAIL == 1 else max(5, round(n * DETAIL))


# ---------------------------------------------------------------- colour
def rgb(c):
    if isinstance(c, str):
        c = c.lstrip('#')
        if len(c) == 3: c = ''.join(x * 2 for x in c)
        return tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return tuple(c)


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def dark(c, t=.3): return mix(c, '#1a1026', t)
def lite(c, t=.3): return mix(c, '#fff6e0', t)


# ---------------------------------------------------------------- geometry chunk
class G:
    def __init__(s, v=(), f=(), c='#ffffff', m='Skin', smooth=True):
        s.v = np.array(v, float).reshape(-1, 3)
        s.f = [tuple(x) for x in f]
        col = rgb(c)
        s.c = [col] * len(s.f)
        s.m = [m] * len(s.f)
        s.s = [smooth] * len(s.f)

    def copy(s):
        g = G()
        g.v, g.f, g.c, g.m, g.s = s.v.copy(), list(s.f), list(s.c), list(s.m), list(s.s)
        return g

    def __add__(s, o):
        if o is None: return s
        g = s.copy()
        n = len(g.v)
        g.v = np.vstack([g.v, o.v])
        g.f += [tuple(i + n for i in f) for f in o.f]
        g.c += o.c; g.m += o.m; g.s += o.s
        return g

    __radd__ = lambda s, o: s if o in (0, None) else o + s

    # transforms change the chunk in place and return it, so they chain
    def at(s, x=0, y=0, z=0):
        s.v = s.v + np.array([x, y, z], float)
        return s

    def mat(s, m):
        a = np.array(m)
        s.v = s.v @ a[:3, :3].T + (a[:3, 3] if a.shape[0] == 4 else 0)
        if np.linalg.det(a[:3, :3]) < 0: s._flip()
        return s

    def rot(s, x=0, y=0, z=0):
        """Degrees, applied X then Y then Z."""
        r = Matrix.Rotation(math.radians(z), 3, 'Z') @ Matrix.Rotation(math.radians(y), 3, 'Y') @ Matrix.Rotation(math.radians(x), 3, 'X')
        return s.mat(r)

    def rot_about(s, p, x=0, y=0, z=0):
        return s.at(-p[0], -p[1], -p[2]).rot(x, y, z).at(*p)

    def scale(s, x=1, y=None, z=None):
        y = x if y is None else y
        z = x if z is None else z
        s.v = s.v * np.array([x, y, z], float)
        if x * y * z < 0: s._flip()
        return s

    def aim(s, d, up=(0, 0, 1)):
        """Turns the chunk so that its +Z points along d."""
        d = Vector(d).normalized()
        q = d.to_track_quat('Z', 'Y')
        return s.mat(q.to_matrix())

    def _flip(s): s.f = [tuple(reversed(f)) for f in s.f]

    def mirror(s):
        g = s.copy()
        return g.scale(-1, 1, 1)

    def map(s, fn):
        s.v = np.array([tuple(fn(*p)) for p in s.v], float)
        return s

    def paint(s, fn):
        """fn(x, y, z, old colour) of the face centre gives the new colour (None keeps it)."""
        for i, f in enumerate(s.f):
            p = s.v[list(f)].mean(0)
            n = fn(p[0], p[1], p[2], s.c[i])
            if n is not None: s.c[i] = rgb(n)
        return s

    def role(s, m):
        s.m = [m] * len(s.f)
        return s

    def flat(s, on=True):
        s.s = [not on] * len(s.f)
        return s

    def lumpy(s, amp=.05, freq=3., seed=0, axis=(1, 1, 1)):
        """Pushes the surface in and out with smooth noise, away from the chunk's centre."""
        c = s.v.mean(0)
        off = Vector((seed * 7.3, seed * 3.1, seed * 5.7))
        out = []
        for p in s.v:
            d = p - c
            k = noise.noise(Vector(p) * freq + off) * amp
            l = np.linalg.norm(d) or 1
            out.append(p + d / l * k * np.array(axis))
        s.v = np.array(out)
        return s

    def bend(s, deg, axis='x', length=None):
        """Bends the chunk's +Z direction towards +Y (axis x) or +X (axis y), total angle over its height."""
        lo, hi = s.v[:, 2].min(), s.v[:, 2].max()
        L = length or (hi - lo) or 1
        a = math.radians(deg)
        if abs(a) < 1e-5: return s
        R = L / a
        def f(x, y, z):
            t = (z - lo) / L * a
            if axis == 'x': return x, R - (R - y) * math.cos(t), lo + (R - y) * math.sin(t)
            return R - (R - x) * math.cos(t), y, lo + (R - x) * math.sin(t)
        return s.map(f)

    def tris(s): return sum(len(f) - 2 for f in s.f)

    def tree(s): return BVHTree.FromPolygons([Vector(p) for p in s.v], s.f)

    def hit(s, o, d):
        """First surface point from o along d: (point, normal), or None."""
        t = getattr(s, '_t', None)
        if t is None or t[0] != (len(s.v), float(s.v.sum())):
            t = ((len(s.v), float(s.v.sum())), s.tree())
            s._t = t
        p, n, i, _ = t[1].ray_cast(Vector(o), Vector(d).normalized())
        if p is None: return None
        if n.dot(Vector(d)) > 0: n = -n
        return p, n

    def front(s, x, z): return s.hit((x, 9, z), (0, -1, 0))


def triangulate(g):
    f, c, m, s = [], [], [], []
    for i, q in enumerate(g.f):
        if len(q) == 3: t = [q]
        elif len(q) == 4:
            a, b, d, e = (g.v[j] for j in q)
            t = [(q[0], q[1], q[2]), (q[0], q[2], q[3])] if np.sum((a - d) ** 2) <= np.sum((b - e) ** 2) else [(q[0], q[1], q[3]), (q[1], q[2], q[3])]
        else:
            P = [Vector(g.v[j]) for j in q]
            n = sum((P[k - 1].cross(P[k]) for k in range(len(P))), Vector())
            t = []
            for x in tessellate_polygon([P]):
                x = tuple(x)
                if (P[x[1]] - P[x[0]]).cross(P[x[2]] - P[x[0]]).dot(n) < 0: x = x[::-1]
                t.append(tuple(q[k] for k in x))
        f += t; c += [g.c[i]] * len(t); m += [g.m[i]] * len(t); s += [g.s[i]] * len(t)
    g.f, g.c, g.m, g.s = f, c, m, s
    return g


def pair(g): return g + g.mirror()


# ---------------------------------------------------------------- primitives
def _ring_faces(rings, closed=True):
    """rings: list of index lists (a one-item list is a pole). Faces wind outwards for rings going up +Z,
    each ring counter-clockwise seen from above."""
    f = []
    for a, b in zip(rings, rings[1:]):
        n = max(len(a), len(b))
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            if len(a) == 1: f.append((a[0], b[j], b[i]))
            elif len(b) == 1: f.append((a[i], a[j], b[0]))
            else: f.append((a[i], a[j], b[j], b[i]))
    return f


def _super(t, p):
    c, s = math.cos(t), math.sin(t)
    if p == 2: return c, s
    e = 2 / p
    return math.copysign(abs(c) ** e, c), math.copysign(abs(s) ** e, s)


def lathe(prof, seg=12, c='#ffffff', m='Skin', sx=1, sy=1, p=2, smooth=True, phase=0, caps=True):
    """prof: (radius, z) from the bottom up. p > 2 makes the outline squarer. Radius 0 closes to a point;
    open ends are capped flat."""
    seg = _seg(seg)
    v, rings = [], []
    for r, z in prof:
        if r <= 1e-6:
            rings.append([len(v)]); v.append((0, 0, z))
        else:
            ids = []
            for i in range(seg):
                x, y = _super(TAU * (i + phase) / seg, p)
                ids.append(len(v)); v.append((x * r * sx, y * r * sy, z))
            rings.append(ids)
    f = _ring_faces(rings)
    if caps:
        if len(rings[0]) > 1: f.append(tuple(reversed(rings[0])))
        if len(rings[-1]) > 1: f.append(tuple(rings[-1]))
    return G(v, f, c, m, smooth)


def ball(r=1, seg=12, rings=8, c='#ffffff', m='Skin', p=2, pz=None, smooth=True):
    """Sphere, or rounded box when p > 2. r is a number or (rx, ry, rz)."""
    rx, ry, rz = (r, r, r) if not hasattr(r, '__len__') else r
    pz = pz or p
    rings = _seg(rings)
    prof = []
    for i in range(rings + 1):
        a = -math.pi / 2 + math.pi * i / rings
        cr, sr = _super(a, pz)
        prof.append((max(cr, 0) if 0 < i < rings else 0, sr))
    return lathe(prof, seg, c, m, p=p, smooth=smooth, phase=.5 if p > 2 else 0).scale(rx, ry, rz)


def dome(r=1, seg=12, rings=4, c='#ffffff', m='Skin', deg=90, p=2):
    """The top of a sphere down to `deg` degrees from the pole, open below."""
    prof = [(math.sin(math.radians(deg) * (1 - i / rings)), math.cos(math.radians(deg) * (1 - i / rings))) for i in range(rings + 1)]
    prof[-1] = (0, 1)
    rx, ry, rz = (r, r, r) if not hasattr(r, '__len__') else r
    return lathe(prof, seg, c, m, p=p, caps=False).scale(rx, ry, rz)


def cyl(r, h, seg=12, b=.0, c='#ffffff', m='Skin', r2=None, smooth=True, p=2, phase=0):
    """Cylinder from z 0 to h with bevelled rims; r2 is the top radius."""
    r2 = r if r2 is None else r2
    prof = [(r - b, 0), (r, b), (r2, h - b), (r2 - b, h)] if b else [(r, 0), (r2, h)]
    return lathe(prof, seg, c, m, smooth=smooth, p=p, phase=phase)


def cone(r, h, seg=8, c='#ffffff', m='Skin', b=0, smooth=True, tip=0):
    prof = ([(r - b, 0), (r, b)] if b else [(r, 0)]) + ([(tip, h)] if tip else [(0, h)])
    return lathe(prof, seg, c, m, smooth=smooth)


def torus(R, r, seg=14, tube_=6, c='#ffffff', m='Skin', arc=360, sq=2):
    seg = _seg(seg)
    v, rings = [], []
    full = arc >= 360
    n = seg if full else seg + 1
    for i in range(n):
        a = math.radians(arc) * i / seg
        ids = []
        for j in range(tube_):
            x, y = _super(TAU * j / tube_, sq)
            rr = R + x * r
            ids.append(len(v)); v.append((rr * math.cos(a), rr * math.sin(a), y * r))
        rings.append(ids)
    if full: rings.append(rings[0])
    f = [tuple(reversed(q)) for q in _ring_faces(rings)]
    if not full:
        f.append(tuple(rings[0])); f.append(tuple(reversed(rings[-1])))
    g = G(v, f, c, m)
    return g


def box(sx, sy, sz, b=.0, c='#ffffff', m='Skin', smooth=False, taper=1, tapery=None):
    """Box centred on x and y, from z 0 to sz, chamfered by b. taper scales the top."""
    x, y, z = sx / 2, sy / 2, sz
    tapery = taper if tapery is None else tapery
    if b <= 0:
        v = [(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0), (-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z)]
        f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        g = G(v, f, c, m, smooth)
    else:
        b = min(b, x * .98, y * .98, z * .49)
        def ring(px, py, zz):
            return [(px, -(py - b), zz), (px, py - b, zz), (px - b, py, zz), (-(px - b), py, zz),
                    (-px, py - b, zz), (-px, -(py - b), zz), (-(px - b), -py, zz), (px - b, -py, zz)]
        def flat4(px, py, zz):
            return [(px, -py, zz), (px, py, zz), (px, py, zz), (-px, py, zz), (-px, py, zz), (-px, -py, zz), (-px, -py, zz), (px, -py, zz)]
        v = flat4(x - b, y - b, 0) + ring(x, y, b) + ring(x, y, z - b) + flat4(x - b, y - b, z)
        f = []
        for k in range(3):
            for i in range(8):
                j = (i + 1) % 8
                f.append((k * 8 + i, k * 8 + j, k * 8 + 8 + j, k * 8 + 8 + i))
        f.append(tuple(reversed(range(8)))); f.append(tuple(range(24, 32)))
        g = clean(G(v, f, c, m, smooth))
    if taper != 1 or tapery != 1:
        g.map(lambda a, b_, h: (a * (1 + (taper - 1) * h / z), b_ * (1 + (tapery - 1) * h / z), h))
    return g


def clean(g):
    """Welds identical points and drops faces that collapse."""
    key, new, remap = {}, [], []
    for p in g.v:
        k = tuple(np.round(p, 6))
        if k not in key: key[k] = len(new); new.append(p)
        remap.append(key[k])
    f, c, m, s = [], [], [], []
    for i, q in enumerate(g.f):
        r = []
        for a in q:
            a = remap[a]
            if a not in r: r.append(a)
        if len(r) >= 3: f.append(tuple(r)); c.append(g.c[i]); m.append(g.m[i]); s.append(g.s[i])
    g.v, g.f, g.c, g.m, g.s = np.array(new), f, c, m, s
    return g


def spline(pts, n=8):
    """Catmull-Rom through pts, n points out. Points may carry extra numbers (radii)."""
    P = [np.array(p, float) for p in pts]
    if len(P) == 2: return [tuple(P[0] + (P[1] - P[0]) * i / (n - 1)) for i in range(n)]
    P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    out = []
    k = len(P) - 3
    for i in range(n):
        u = i / (n - 1) * k
        j = min(int(u), k - 1); t = u - j
        a, b, c, d = P[j:j + 4]
        out.append(tuple(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out


def tube(pts, r, seg=8, c='#ffffff', m='Skin', ends=(1, 1), up=(0, 0, 1), p=2, smooth=True, phase=0, roll=0):
    """Sweeps an ellipse along pts. r is a radius, or one radius or (side, up) pair per point. ends: how far each
    end bulges, as a fraction of its radius (0 is a flat cap, None is left open)."""
    seg = _seg(seg)
    P = [Vector(q[:3]) for q in pts]
    n = len(P)
    if not hasattr(r, '__len__'): r = [r] * n
    if len(r) != n:
        r = [tuple(np.atleast_1d(q)) for q in spline([np.atleast_1d(q) for q in r], n)]
    R = [(q, q) if not hasattr(q, '__len__') else ((q[0], q[0]) if len(q) == 1 else tuple(q)) for q in r]
    v, rings = [], []
    u = Vector(up)
    T = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)])
        T.append(t.normalized() if t.length > 1e-9 else Vector((0, 0, 1)))
    if abs(T[0].dot(u)) > .95: u = Vector((0, 1, 0)) if abs(T[0].y) < .9 else Vector((0, 0, 1))
    if ends[0]:
        rings.append([0]); v.append(P[0] - T[0] * R[0][0] * ends[0])
    prev = None
    for i in range(n):
        if prev is None:
            w = (u - T[i] * u.dot(T[i])).normalized()
        else:
            w = (prev - T[i] * prev.dot(T[i])).normalized()
        prev = w
        sd = T[i].cross(w) * -1
        ids = []
        a, b = R[i]
        if a <= 1e-6 and b <= 1e-6 and i in (0, n - 1):
            rings.append([len(v)]); v.append(P[i]); continue
        for j in range(seg):
            x, y = _super(TAU * (j + phase) / seg, p)
            if roll:
                cr, sr = math.cos(math.radians(roll)), math.sin(math.radians(roll))
                x, y = x * a, y * b
                q = sd * (x * cr - y * sr) + w * (x * sr + y * cr)
            else: q = sd * x * a + w * y * b
            ids.append(len(v)); v.append(P[i] + q)
        rings.append(ids)
    if ends[1]:
        rings.append([len(v)]); v.append(P[-1] + T[-1] * R[-1][0] * ends[1])
    f = _ring_faces(rings)
    if ends[0] == 0 and len(rings[0]) > 1: f.append(tuple(reversed(rings[0])))
    if ends[1] == 0 and len(rings[-1]) > 1: f.append(tuple(rings[-1]))
    return G([tuple(q) for q in v], f, c, m, smooth)


def limb(a, b, r0, r1=None, seg=7, c='#ffffff', m='Skin', mid=None, n=3, ends=(.6, .6), rm=None, p=2):
    """Arm, leg or stalk from a to b; mid bends it."""
    r1 = r0 if r1 is None else r1
    if mid is None: pts, rr = [a, b], [r0, r1]
    else:
        pts = spline([a, mid, b], max(n, 3))
        rr = [q[0] for q in spline([(r0,), (rm if rm else (r0 + r1) / 2,), (r1,)], len(pts))]
    return tube(pts, rr, seg, c, m, ends, p=p)


def plate(outline, t=.05, b=.01, c='#ffffff', m='Skin', smooth=False, edge=None):
    """A flat shape in the XZ plane, thickness t along Y (centred), front and back edges bevelled by b.
    edge colours the rim."""
    o = [Vector((x, z)) for x, z in outline]
    area = sum(o[i].x * o[(i + 1) % len(o)].y - o[(i + 1) % len(o)].x * o[i].y for i in range(len(o)))
    if area < 0: o.reverse()
    n = len(o)
    def inset(d):
        out = []
        for i in range(n):
            a, p, q = o[i - 1], o[i], o[(i + 1) % n]
            e1, e2 = (p - a), (q - p)
            e1 = e1.normalized() if e1.length > 1e-9 else Vector((1, 0)); e2 = e2.normalized() if e2.length > 1e-9 else e1
            n1, n2 = Vector((-e1.y, e1.x)), Vector((-e2.y, e2.x))
            k = n1 + n2
            k = k / max(k.length_squared / 2, .35) if k.length > 1e-6 else n1
            out.append(p + k * d)
        return out
    h = t / 2
    v, rings = [], []
    lay = [(inset(b), h), (o, h - b), (o, -h + b), (inset(b), -h)] if b else [(o, h), (o, -h)]
    for pts, y in lay:
        rings.append(list(range(len(v), len(v) + n))); v += [(q.x, y, q.y) for q in pts]
    f = []
    for a, bb in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            f.append((a[i], a[j], bb[j], bb[i]))
    k = len(f)
    f.append(tuple(reversed(rings[0]))); f.append(tuple(rings[-1]))
    g = G(v, f, c, m, smooth)
    if edge: g.c = [rgb(edge)] * k + g.c[k:]
    return g


def blade(pts, w, t=.02, c='#ffffff', m='Skin', up=(0, 0, 1), ends=(0, 1), smooth=False, roll=0):
    """Leaf, feather, fin or spike: a diamond-section ribbon along pts. w: half widths."""
    n = len(pts)
    if not hasattr(w, '__len__'): w = [w] * n
    if len(w) != n: w = [q[0] for q in spline([(x,) for x in w], n)]
    top = max(w) or 1
    return tube(pts, [(max(a, 1e-4), max(t * (.35 + .65 * a / top), 1e-4)) for a in w], 4, c, m, ends, up=up, smooth=smooth, roll=roll)


def fan(n, fn):
    """Sums fn(i, angle in degrees) for n steps round a circle."""
    out = None
    for i in range(n): out = fn(i, 360 * i / n) + out if out else fn(i, 360 * i / n)
    return out


# ---------------------------------------------------------------- outlines (x, z)
def o_ellipse(rx, rz=None, n=12, a0=0, a1=360):
    rz = rz or rx
    k = n if a1 - a0 >= 360 else n - 1
    return [(rx * math.cos(math.radians(a0 + (a1 - a0) * i / k)), rz * math.sin(math.radians(a0 + (a1 - a0) * i / k))) for i in range(n)]


def o_star(r, r2, n=5, rot=90):
    return [((r if i % 2 == 0 else r2) * math.cos(math.radians(rot + 180 * i / n)), (r if i % 2 == 0 else r2) * math.sin(math.radians(rot + 180 * i / n))) for i in range(2 * n)]


def o_grin(w, h, lift=.5, n=9, thick=1.):
    """A smile: w half width, h depth, lift how much the corners rise. Negative lift frowns."""
    top, bot = [], []
    for i in range(n):
        x = -1 + 2 * i / (n - 1)
        base = lift * h * x * x
        top.append((x * w, base))
        bot.append((x * w, base - h * thick * math.sqrt(max(0, 1 - x * x))))
    return top[::-1] + bot[1:-1]


def o_rect(w, h, b=0):
    x, z = w / 2, h / 2
    if not b: return [(-x, -z), (x, -z), (x, z), (-x, z)]
    return [(-x + b, -z), (x - b, -z), (x, -z + b), (x, z - b), (x - b, z), (-x + b, z), (-x, z - b), (-x, -z + b)]


def o_drop(r, h, n=10):
    """Teardrop pointing up, round end at the origin's level."""
    out = []
    for i in range(n):
        a = math.pi * .12 + (TAU - math.pi * .24) * i / (n - 1) + math.pi / 2
        out.append((r * math.cos(a), r * math.sin(a)))
    return out + [(0, h)]


def o_gear(r, teeth=8, d=.2, frac=.5):
    out = []
    for i in range(teeth):
        for k, rr in ((0, r - d), (frac * .3, r), (frac, r), (frac * 1.3, r - d)):
            a = TAU * (i + k) / teeth
            out.append((rr * math.cos(a), rr * math.sin(a)))
    return out


def o_shield(w, h):
    return [(-w, h * .9), (0, h), (w, h * .9), (w, h * .1), (w * .72, -h * .5), (0, -h), (-w * .72, -h * .5), (-w, h * .1)]


def scaled(o, k, kz=None): return [(x * k, z * (kz or k)) for x, z in o]
def moved(o, x, z): return [(a + x, b + z) for a, b in o]
def turned(o, deg):
    a = math.radians(deg); ca, sa = math.cos(a), math.sin(a)
    return [(x * ca - z * sa, x * sa + z * ca) for x, z in o]


# ---------------------------------------------------------------- things placed on a surface
def decal(on, outline, at=(0, 0), c='#000000', m='Skin', lift=.008, rings=2, d=(0, -1, 0), frm=None, sink=.02):
    """Lays a 2D shape on a surface, seen from the front (or from any side: d is the looking direction).
    at is the centre in the viewing plane: (x, z) from the front, (side, along) otherwise."""
    d = Vector(d).normalized()
    if abs(d.z) > .9: ax, az = Vector((1, 0, 0)), Vector((0, 1, 0)) * (-d.z)
    else:
        az = (Vector((0, 0, 1)) - d * d.z).normalized()
        ax = Vector((1, 0, 0)) if abs(d.y) > .999 else az.cross(d).normalized() * (-1 if d.y > 0 else 1)
        # sideways views count forward as positive on both flanks
        if (abs(d.y) > .5 and ax.x < 0) or (abs(d.x) > .8 and ax.y < 0): ax = -ax
    base = Vector(frm) if frm else -d * 9
    cx = sum(p[0] for p in outline) / len(outline); cz = sum(p[1] for p in outline) / len(outline)
    v, ids = [], []
    last = None
    def put(x, z, l):
        nonlocal last
        o = base + ax * (at[0] + x) + az * (at[1] + z)
        h = on.hit(o, d)
        if h is None:
            p = last if last is not None else o
        else:
            p = h[0] + h[1] * l * .4 - d * l * .6
            last = p
        v.append(tuple(p)); return len(v) - 1
    centre = [put(cx, cz, lift)]
    allr = [centre]
    for k in range(1, rings + 1):
        t = k / rings
        allr.append([put(cx + (x - cx) * t, cz + (z - cz) * t, lift) for x, z in outline])
    # the skirt goes below the surface so the edge never floats
    allr.append([put(cx + (x - cx) * 1.02, cz + (z - cz) * 1.02, -sink) for x, z in outline])
    g = G(v, _ring_faces(allr), c, m)
    # faces should look back at the viewer
    f0 = g.f[0]
    a, b, e = (Vector(g.v[i]) for i in f0)
    if (b - a).cross(e - a).dot(d) > 0: g._flip()
    return g


def eye(p, r=.1, look=(0, 0), c='#fffdf4', iris=None, pupil='#1b1424', lid=.32, tilt=0, skin=None, low=0,
        size=.5, slit=1., d=(0, 1, 0), seg=10, shine=True, m='Eye', side=None):
    """An eyeball at p looking along d. look turns the gaze (right, up) in degrees. size: pupil radius over eye
    radius. slit < 1 narrows the pupil. lid 0..1 closes the upper lid (skin colour), tilt lowers its inner corner
    (anger; negative is sad). side is the sign of x that tilt mirrors on."""
    side = side if side is not None else (1 if p[0] >= 0 else -1)
    th = math.asin(min(size, .95))
    rows = [(th, slit)]
    cols = [pupil]
    if iris: rows.append((min(th * 1.55, 1.2), 1)); cols.append(iris)
    rows += [(max(.95, th * 1.7), 1), (1.9, 1)]; cols += [c, c]
    v = [(0, 0, r)]
    rings = [[0]]
    for a, sl in rows:
        ids = []
        for i in range(seg):
            q = TAU * i / seg
            aa = a if sl == 1 else a / math.sqrt((math.cos(q) / sl) ** 2 + math.sin(q) ** 2)
            ids.append(len(v)); v.append((r * math.sin(aa) * math.cos(q), r * math.sin(aa) * math.sin(q), r * math.cos(aa)))
        rings.append(ids)
    f = [tuple(reversed(q)) for q in _ring_faces(rings)]
    g = G(v, f, c, m)
    k = seg
    g.c = sum([[rgb(x)] * k for x in cols], [])
    g.rot(x=-90)
    g.rot(x=look[1], z=-look[0])
    if shine:
        s = G([(0, 0, 0)] + [(math.cos(TAU * i / 6), 0, math.sin(TAU * i / 6)) for i in range(6)], [(0, i + 1, (i + 1) % 6 + 1) for i in range(6)], '#ffffff', m)
        s.scale(r * .17 * (size / .5) ** .5, 1, r * .17 * (size / .5) ** .5)
        q = Vector((.36, 0, .42 - max(0, (lid if skin is not None else 0) - .12) * 1.15)) * (size / .5) ** .8
        q.y = math.sqrt(max(0, 1 - q.x ** 2 - q.z ** 2))
        s.aim_y(q).at(*(q * r * 1.02))
        g = g + s
    if skin is not None and lid > 0:
        g = g + _lid(r, lid, tilt * side, skin, seg)
    if skin is not None and low > 0:
        g = g + _lid(r, low, 0, skin, seg).scale(1, 1, -1)
    dv = Vector(d).normalized()
    yaw = math.degrees(math.atan2(-dv.x, dv.y)); pit = math.degrees(math.asin(max(-1, min(1, dv.z))))
    return g.rot(x=pit).rot(z=yaw).at(*p)


def _aim_y(s, d):
    d = Vector(d).normalized()
    q = Vector((0, 1, 0)).rotation_difference(d)
    s.mat(q.to_matrix())
    n = _normal(s, 0)
    if n.dot(d) < 0: s._flip()
    return s


G.aim_y = _aim_y


def _normal(g, i):
    a, b, c = (Vector(g.v[j]) for j in g.f[i][:3])
    return (b - a).cross(c - a)


def _lid(r, close, roll, skin, seg):
    n = max(6, seg - 2)
    R = r * 1.03 / (.93 * math.cos(math.pi / _seg(n)))      # clears the eyeball even across its flat facets
    d = lathe([(r * .97, R * -.06), (R, 0), (R * .74, R * .67), (0, R)], n, skin, 'Skin', caps=False)
    a = math.pi * close
    ax = Vector((0, -math.cos(a), math.sin(a)))
    d.mat(Vector((0, 0, 1)).rotation_difference(ax).to_matrix())
    return d.rot(y=-roll)


def eyes(on, x, z, r, sink=.35, asym=1., d=None, **k):
    """Two eyes set into the front of `on` at (+-x, z)."""
    g = None
    lk = k.pop('look', (0, 0))
    for sd in (1, -1):
        h = on.front(sd * x, z)
        p, n = h if h else (Vector((sd * x, 0, z)), Vector((0, 1, 0)))
        rr = r * (asym if sd < 0 else 1)
        q = p - Vector((0, 1, 0)) * rr * sink
        dd = d or (n.x * .45, 1, max(-.1, n.z * .35) + .08)
        g = eye(tuple(q), rr, d=dd, side=sd, look=(lk[0] * 1, lk[1]), **k) + g
    return g


def teeth(on, pts, h, w=None, c='#fff8e2', up=False, m='Skin', lift=.01, seg=4):
    """Little cone teeth at front positions (x, z)."""
    g = None
    w = w or h * .45
    for x, z in pts:
        q = on.front(x, z)
        if not q: continue
        t = cone(w, h, seg, c, m).scale(1, .6, 1 if up else -1).at(*q[0]).at(0, lift, 0)
        g = t + g
    return g


def band(on, tops, bots, at=(0, 0), c='#4a1430', m='Skin', lift=.012, sink=.02, rows=2):
    """A strip laid on the front of `on`, between an upper and a lower line of (x, z) points."""
    v, R = [], []
    last = None
    def put(x, z, l):
        nonlocal last
        h = on.front(x + at[0], z + at[1])
        if h: last = h[0] + h[1] * l * .5 + Vector((0, l * .5, 0))
        v.append(tuple(last if last is not None else (x + at[0], 0, z + at[1]))); return len(v) - 1
    n = len(tops)
    R.append([put(x, z + .004, -sink) for x, z in tops])
    for k in range(rows + 1): R.append([put(tx + (bx - tx) * k / rows, tz + (bz - tz) * k / rows, lift) for (tx, tz), (bx, bz) in zip(tops, bots)])
    R.append([put(x, z - .004, -sink) for x, z in bots])
    f = []
    for p, q in zip(R, R[1:]):
        for i in range(n - 1): f.append((p[i], p[i + 1], q[i + 1], q[i]))
    g = G(v, f, c, m)
    k = (n - 1) + (n - 1) // 2
    a, b, e = (Vector(g.v[i]) for i in f[k][:3])
    if (b - a).cross(e - a).y < 0: g._flip()
    return g


def mouth(on, w, h, z, x=0, lift=.5, c='#4a1430', n=9, tongue=None, fangs=0, fang=.05, blocks=0, tc='#fff8e2', m='Skin', thick=1., low=0, line=None):
    """A grin (negative lift frowns) laid on the front of `on`, with optional fangs along the top edge, tusks
    along the bottom (low) or square teeth (blocks). line outlines it in a lip colour."""
    us = [-1 + 2 * i / (n - 1) for i in range(n)]
    top = [(u * w, lift * h * u * u) for u in us]
    bot = [(u * w, lift * h * u * u - h * thick * math.sqrt(max(.0, 1 - u * u)) - .002) for u in us]
    g = None
    if line:
        e = h * .28
        g = band(on, [(a * 1.14, b + e) for a, b in top], [(a * 1.14, b - e) for a, b in bot], (x, z), line, m, lift=.008)
    g = band(on, top, bot, (x, z), c, m, lift=.013) + g
    if tongue:
        t0 = [(u * w * .55, lift * h * .3 * u * u - h * thick * (.95 - .42 * math.sqrt(max(0, 1 - u * u)))) for u in us[::2]]
        g += band(on, t0, [(u * w * .55, lift * h * .3 * u * u - h * thick * .95 * math.sqrt(1 - (u * .55) ** 2)) for u in us[::2]], (x, z), tongue, m, lift=.018, rows=1)
    if fangs:
        pts = []
        for i in range(fangs):
            u = (-1 + 2 * (i + .5) / fangs) * .86
            pts.append((x + u * w, z + lift * h * u * u + fang * .1))
        g += teeth(on, pts, fang, w=min(fang * .5, w * .8 / fangs), c=tc, m=m)
    if low:
        pts = []
        for i in range(low):
            u = (-1 + 2 * (i + .5) / low) * .7
            pts.append((x + u * w, z + lift * h * u * u - h * thick * math.sqrt(1 - u * u) - fang * .1))
        g += teeth(on, pts, fang, w=min(fang * .5, w * .7 / low), c=tc, up=True, m=m)
    if blocks:
        bw = 1.7 * w / blocks
        for i in range(blocks):
            u = (i + .5) / blocks * 1.7 - .85
            q = on.front(x + u * w, z + lift * h * u * u - h * .1)
            if q: g += box(bw * .86, .02, h * .42 * (.6 + .4 * math.sqrt(1 - u * u)), 0, tc, m).at(0, 0, -h * .42).at(*q[0]).at(0, .012, h * .12)
    return g


# ---------------------------------------------------------------- soft shapes
def soft(items, k=.08, res=.07, m='Skin', floor=None, smooth=True):
    """Blends balls and capsules into one skin (surface nets over a smooth union). items: (centre, radius or
    (rx, ry, rz), colour) or (a, b, ra, rb, colour). Each face takes the colour of the nearest source."""
    def field(p):
        ds = []
        for it in items:
            if len(it) == 3:
                c, r, _ = it
                r = np.array(r if hasattr(r, '__len__') else (r, r, r), float)
                q = p - np.array(c, float)
                l = np.linalg.norm(q / r, axis=-1)
                g = np.linalg.norm(q / (r * r), axis=-1)
                ds.append(np.where(l < 1e-6, -r.min(), l * (l - 1) / np.maximum(g, 1e-9)))
            else:
                a, b, ra, rb, _ = it
                a, b = np.array(a, float), np.array(b, float)
                t = np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
                ds.append(np.linalg.norm(p - a - t[..., None] * (b - a), axis=-1) - (ra + (rb - ra) * t))
        ds = np.stack(ds)
        s = -k * np.log(np.maximum(np.exp(-np.clip(ds, -8 * k, 60 * k) / k).sum(0), 1e-30))
        if floor is not None: s = np.maximum(s, floor - p[..., 2])
        return s, ds
    pts = []
    for it in items:
        if len(it) == 3: r = np.max(it[1]); pts += [np.array(it[0]) - r, np.array(it[0]) + r]
        else: r = max(it[2], it[3]); pts += [np.array(it[0]) - r, np.array(it[0]) + r, np.array(it[1]) - r, np.array(it[1]) + r]
    lo, hi = np.min(pts, 0) - res * 1.6 - k, np.max(pts, 0) + res * 1.6 + k
    n = np.ceil((hi - lo) / res).astype(int) + 1
    ax = [lo[i] + res * np.arange(n[i]) for i in range(3)]
    F = field(np.stack(np.meshgrid(*ax, indexing='ij'), -1))[0]
    S = F < 0
    idx, V = {}, []
    act = np.zeros(n - 1, int)
    for d in np.ndindex(2, 2, 2): act += S[d[0]:n[0] - 1 + d[0], d[1]:n[1] - 1 + d[1], d[2]:n[2] - 1 + d[2]]
    E = [((0, 0, 0), (1, 0, 0)), ((0, 1, 0), (1, 1, 0)), ((0, 0, 1), (1, 0, 1)), ((0, 1, 1), (1, 1, 1)), ((0, 0, 0), (0, 1, 0)), ((1, 0, 0), (1, 1, 0)),
         ((0, 0, 1), (0, 1, 1)), ((1, 0, 1), (1, 1, 1)), ((0, 0, 0), (0, 0, 1)), ((1, 0, 0), (1, 0, 1)), ((0, 1, 0), (0, 1, 1)), ((1, 1, 0), (1, 1, 1))]
    for c in np.argwhere((act > 0) & (act < 8)):
        acc = []
        for a, b in E:
            fa, fb = F[tuple(c + a)], F[tuple(c + b)]
            if (fa < 0) != (fb < 0): acc.append(np.array(a) + (np.array(b) - np.array(a)) * fa / (fa - fb))
        idx[tuple(c)] = len(V); V.append(lo + res * (c + np.mean(acc, 0)))
    V = np.array(V)
    for _ in range(3): # settle the points onto the true surface
        f0 = field(V)[0]
        e = 1e-3
        gr = np.stack([(field(V + np.eye(3)[i] * e)[0] - f0) / e for i in range(3)], -1)
        V = V - (f0 / np.maximum((gr ** 2).sum(-1), .2))[:, None] * gr * .8
    f = []
    for a in range(3):
        b, c = (a + 1) % 3, (a + 2) % 3
        s0 = [slice(None)] * 3; s1 = [slice(None)] * 3
        s0[a] = slice(0, -1); s1[a] = slice(1, None)
        ch = S[tuple(s0)] != S[tuple(s1)]
        for q in np.argwhere(ch):
            if q[b] < 1 or q[c] < 1: continue
            u = np.zeros(3, int); w = np.zeros(3, int); u[b] = 1; w[c] = 1
            ring = [tuple(q - u - w), tuple(q - w), tuple(q), tuple(q - u)]
            if any(r not in idx for r in ring): continue
            r = tuple(idx[x] for x in ring)
            f.append(r if S[tuple(q)] else r[::-1])
    g = G(V, f, '#ffffff', m, smooth)
    mid = np.array([V[list(q)].mean(0) for q in f])
    near = field(mid)[1].argmin(0)
    g.c = [rgb(items[i][-1]) for i in near]
    return g


def clump(r, c, seed=0, tips=9, c2=None, m='Leaf', seg=9, sq=.82, L=.55):
    """A tuft of leaves: a faceted ball with pointed leaves hanging out of its lower half."""
    g = ball((r, r, r * sq), seg, 6, c, m, smooth=False).lumpy(r * .28, 1.1 / r, seed)
    c2 = c2 or lite(c, .18)
    g.paint(lambda x, y, z, o: c2 if z > r * .42 else (dark(c, .16) if z < -r * .3 else None))
    for i in range(tips):
        a = TAU * (i + .3 * (seed % 3)) / tips
        el = [-.18, .28, -.5][i % 3]
        d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)))
        p = Vector((d.x * r, d.y * r, d.z * r * sq)) * .82
        g += blade([p, p + d * r * L * .6, p + d * r * L * 1.15 + Vector((0, 0, -r * .16))], [r * .22, r * .3, 0], r * .1, [c, c2, dark(c, .12)][i % 3], m, up=(-d.x * d.z, -d.y * d.z, 1), ends=(0, 0))
    return g


# ---------------------------------------------------------------- the model
class Model:
    """Parts are added in design space (feet at z 0); a part's pivot is where the game turns it."""

    def __init__(s, id_, motion):
        s.id, s.motion = id_, motion
        s.p = {}
        s.pivot = {}
        s.parent = {}
        s.notes = {}

    def add(s, name, g, pivot=None, parent=None):
        if name in s.p: s.p[name] = s.p[name] + g
        else:
            s.p[name] = g
            if pivot is None: pivot = (0, 0, 0)
            s.parent[name] = parent if parent is not None else ('' if name in ROOTED or name.startswith(('Leg', 'Seg', 'Wheel', 'Track')) else 'Body')
        if pivot is not None: s.pivot[name] = tuple(pivot)
        return s.p[name]

    def both(s, base, g, pivot, parent=None):
        """Adds g as <base>R (it should sit at x > 0) and its mirror as <base>L."""
        s.add(base + 'R', g, pivot, parent)
        s.add(base + 'L', g.mirror(), (-pivot[0], pivot[1], pivot[2]), parent)

    def all(s):
        g = None
        for q in s.p.values(): g = q + g
        return g

    def fit(s, h):
        """Feet to z 0 and overall height to h."""
        a = s.all().v
        lo, hi = a[:, 2].min(), a[:, 2].max()
        k = h / (hi - lo)
        for n, g in s.p.items():
            g.v = (g.v - np.array([0, 0, lo])) * k
            x, y, z = s.pivot[n]
            s.pivot[n] = (x * k, y * k, (z - lo) * k)
        s.unit = k
        return s


    def rename(s, a, b):
        for g in s.p.values(): g.m = [b if x == a else x for x in g.m]
        return s

    def tidy(s):
        """Few materials means few draw calls: a role that covers next to nothing joins the main matte one."""
        n = {}
        for g in s.p.values():
            for f, r in zip(g.f, g.m): n[r] = n.get(r, 0) + len(f) - 2
        matte = ('Skin', 'Cloth', 'Leaf', 'Fur', 'Shell', 'Stone', 'Wood', 'Bone')
        total = sum(n.values())
        hard = max((r for r in ('Metal', 'Gold') if r in n), key=lambda r: n[r], default=None)
        if hard and 'Skin' in n and n['Skin'] < total * .1 and not any(r in n for r in matte if r != 'Skin'): s.rename('Skin', hard); n.pop('Skin')
        main = max((r for r in n if r in matte), key=lambda r: n[r], default=None)
        if main:
            for r in list(n):
                if r in matte and r != main and n[r] < total * (.16 if r == 'Skin' else .07): s.rename(r, main); n.pop(r)
            while len(n) > 4: # never more than four
                r = min((r for r in n if r in matte and r != main), key=lambda r: n[r]); s.rename(r, main); n.pop(r)
        return s

    def cull(s):
        """Drops faces that nothing outside the same part can see (eyeball backs, limb ends inside a body)."""
        dirs = [Vector((math.cos(2.4 * i) * math.sqrt(1 - z * z), math.sin(2.4 * i) * math.sqrt(1 - z * z), z)) for i in range(40) for z in (1 - (2 * i + 1) / 40,)]
        for g in s.p.values():
            triangulate(g)
            tree = g.tree()
            keep = []
            for i, f in enumerate(g.f):
                P = [Vector(g.v[j]) for j in f]
                mid = sum(P, Vector()) / len(P)
                n = (P[1] - P[0]).cross(P[2] - P[0])
                if n.length < 1e-11: continue
                n.normalize()
                pts = [mid] + [p.lerp(mid, .04) for p in P] + [p.lerp(mid, .35) for p in P] + [((P[k] + P[k - 1]) / 2).lerp(mid, .05) for k in range(len(P))]
                seen = False
                for q in pts:
                    q = q + n * 4e-4
                    for d in dirs:
                        if d.dot(n) <= .02: continue
                        if tree.ray_cast(q, d)[0] is None: seen = True; break
                    if seen: break
                if seen: keep.append(i)
            g.f, g.c, g.m, g.s = [[q[i] for i in keep] for q in (g.f, g.c, g.m, g.s)]
            used = sorted({i for f in g.f for i in f}); re = {o: k for k, o in enumerate(used)}
            g.v = g.v[used]; g.f = [tuple(re[i] for i in f) for f in g.f]
        return s


ROOTED = {'Body'}
