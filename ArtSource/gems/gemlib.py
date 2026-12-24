"""Mesh toolkit for the gem turrets: a light polygon container, parametric gem cuts, crystals, tubes and ornaments.

Units are tiles, Z is up and -Y is the front while modelling (the exporter turns that into Unity's Y up, +Z forward).
Every face carries a colour per corner (sRGB, 0 to 1), a material role (Gem, Metal, Stone, Glow), a smooth flag and a tag
that the painters use ('bevel' for the bright edge strips, 'table' for the big flat facet, ...).
All parts are closed shells, so nothing disappears when the game culls back faces."""
import math, random
import bpy  # first: it is what makes bmesh importable
import numpy as np

TAU = math.tau


# ---------------------------------------------------------------- colour

def hexc(s):
    if not isinstance(s, str): return np.array(s, float)
    s = s.lstrip('#')
    return np.array([int(s[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def mix(a, b, t): return hexc(a) * (1 - t) + hexc(b) * t


def ramp(stops, t):
    """Colour at t (0 to 1) along evenly spaced stops."""
    t = min(max(t, 0), 1) * (len(stops) - 1)
    i = min(int(t), len(stops) - 2)
    return mix(stops[i], stops[i + 1], t - i)


WHITE = hexc('#ffffff')


class Pal:
    """Dark, main, light and highlight tones of one stone, with an optional accent."""
    def __init__(self, d, m, l, h=None, a=None):
        self.d, self.m, self.l = hexc(d), hexc(m), hexc(l)
        self.h = hexc(h) if h is not None else mix(l, WHITE, .6)
        self.a = hexc(a) if a is not None else self.h


# ---------------------------------------------------------------- mesh container

def rot(x=0, y=0, z=0):
    """Rotation matrix, degrees, applied X then Y then Z."""
    x, y, z = map(math.radians, (x, y, z))
    X = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Y = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Z = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Z @ Y @ X


def look(d, up=(0, 0, 1)):
    """Rotation that takes +Z to direction d."""
    d = np.array(d, float); d /= np.linalg.norm(d)
    u = np.array(up, float)
    if abs(d @ u) > .99: u = np.array([0, 1., 0])
    x = np.cross(u, d); x /= np.linalg.norm(x)
    return np.stack([x, np.cross(d, x), d], 1)


class M:
    def __init__(self):
        self.v, self.f, self.c, self.m, self.s, self.t = [], [], [], [], [], []

    # building
    def face(self, idx, col=(.8, .8, .8), mat='Gem', smooth=False, tag=None):
        self.f.append(list(idx)); self.c.append([np.array(col, float)] * len(idx))
        self.m.append(mat); self.s.append(smooth); self.t.append(tag)

    def vert(self, p):
        self.v.append(np.array(p, float)); return len(self.v) - 1

    def add(self, o, loc=(0, 0, 0), r=None, s=1.0):
        A = np.eye(3) if r is None else (r if isinstance(r, np.ndarray) else rot(*r))
        S = np.diag(np.broadcast_to(np.array(s, float), 3))
        A = A @ S
        flip = np.linalg.det(A) < 0
        b = len(self.v)
        self.v += [A @ p + np.array(loc, float) for p in o.v]
        for f, c, m, sm, t in zip(o.f, o.c, o.m, o.s, o.t):
            f2, c2 = [i + b for i in f], list(c)
            if flip: f2.reverse(); c2.reverse()
            self.f.append(f2); self.c.append(c2); self.m.append(m); self.s.append(sm); self.t.append(t)
        return self

    def copy(self): return M().add(self)

    def xf(self, loc=(0, 0, 0), r=None, s=1.0):
        n = M().add(self, loc, r, s); self.__dict__ = n.__dict__; return self

    def warp(self, fn):
        self.v = [np.array(fn(p), float) for p in self.v]; return self

    # attributes
    def mat(self, name, tag=None):
        self.m = [name if tag is None or t == tag else m for m, t in zip(self.m, self.t)]; return self

    def smooth(self, on=True): self.s = [on] * len(self.f); return self

    def tag(self, t): self.t = [t] * len(self.f); return self

    # queries
    def bbox(self):
        a = np.array(self.v); return a.min(0), a.max(0)

    def normal(self, i):
        p = [self.v[k] for k in self.f[i]]
        n = np.zeros(3)
        for a, b in zip(p, p[1:] + p[:1]): n += np.cross(a, b)
        l = np.linalg.norm(n); return n / l if l > 1e-12 else np.array([0, 0, 1.])

    def centre(self, i): return np.mean([self.v[k] for k in self.f[i]], 0)

    def radius(self, i): return min(np.linalg.norm(self.v[k] - self.centre(i)) for k in self.f[i])

    def tris(self): return sum(len(f) - 2 for f in self.f)

    def fix(self):
        """Turns every closed shell outward."""
        par = list(range(len(self.v)))
        def find(a):
            while par[a] != a: par[a] = par[par[a]]; a = par[a]
            return a
        for f in self.f:
            r = find(f[0])
            for k in f[1:]: par[find(k)] = r
        vol = {}
        for f in self.f:
            a = self.v[f[0]]; r = find(f[0])
            vol[r] = vol.get(r, 0) + sum(np.dot(a, np.cross(self.v[f[i]], self.v[f[i + 1]])) for i in range(1, len(f) - 1))
        for i, f in enumerate(self.f):
            if vol[find(f[0])] < 0: f.reverse(); self.c[i] = list(reversed(self.c[i]))
        return self

    def split_bent(self, eps=1e-4):
        """Cuts faces that are not flat into triangles, so normals and visibility tests are exact."""
        o = M(); o.v = self.v
        for i, f in enumerate(self.f):
            n, c = self.normal(i), self.centre(i); parts = [range(len(f))]
            if len(f) > 3 and max(abs((self.v[k] - c) @ n) for k in f) > eps:
                a, b, c_, d = (self.v[k] for k in f[:4]); s = 1 if len(f) == 4 and np.linalg.norm(b - d) < np.linalg.norm(a - c_) else 0
                q = [(k + s) % len(f) for k in range(len(f))]; parts = [(q[0], q[k], q[k + 1]) for k in range(1, len(f) - 1)]
            for p in parts: o.f.append([f[k] for k in p]); o.c.append([self.c[i][k] for k in p]); o.m.append(self.m[i]); o.s.append(self.s[i]); o.t.append(self.t[i])
        return o

    # painting
    def paint(self, fn, tag=None, mat=None):
        """fn(point, normal, face centre, face index) gives each corner its colour."""
        N = [self.normal(i) for i in range(len(self.f))]; soft = {}
        for i, f in enumerate(self.f): # rounded parts blend from corner to corner, cut ones stay flat
            if self.s[i]:
                for k in f: soft[k] = soft.get(k, 0) + N[i]
        for i, f in enumerate(self.f):
            if tag is not None and self.t[i] != tag: continue
            c = self.centre(i)
            self.c[i] = [np.clip(hexc(fn(self.v[k], soft[k] / (np.linalg.norm(soft[k]) + 1e-9) if self.s[i] else N[i], c, i)), 0, 1) for k in f]
            if mat: self.m[i] = mat
        return self

    def flat(self, col, tag=None, mat=None): return self.paint(lambda *a: col, tag, mat)

    def gem(self, pal, seed=1, jit=.23, grad=.55, up=.45, flash=None):
        """The house style for stones: lit from above, deep below, each facet its own value, bright bevels.
        flash: extra colours that a few facets catch."""
        self.fix()
        lo, hi = self.bbox(); h = max(hi[2] - lo[2], 1e-6); zc = (lo[2] + hi[2]) / 2
        r = random.Random(seed)
        js = [r.uniform(-1, 1) for _ in self.f]
        fl = [r.choice(flash) if flash and r.random() < .22 else None for _ in self.f]
        def fn(p, n, c, i):
            if self.t[i] == 'bevel': return mix(pal.l, pal.h, .45 + .4 * n[2])
            if self.t[i] == 'table': return mix(mix(pal.m, pal.l, .8 + .2 * js[i]), pal.h, .12)
            t = .5 + up * .5 * n[2] + grad * (p[2] - zc) / h * .8 + jit * js[i]
            col = ramp([pal.d, pal.m, pal.l], t)
            if t > 1: col = mix(col, pal.h, min((t - 1) * 1.6, .6))
            return col if fl[i] is None else mix(col, fl[i], .6)
        return self.paint(fn)

    def soft(self, bot, top, mat=None, tag=None):
        """Plain vertical gradient."""
        lo, hi = self.bbox()
        return self.paint(lambda p, n, c, i: mix(bot, top, (p[2] - lo[2]) / max(hi[2] - lo[2], 1e-6)), tag, mat)


def join(*ms):
    out = M()
    for m in ms: out.add(m)
    return out


# ---------------------------------------------------------------- convex cuts (planes, as a lapidary would)

def _clip(faces, n, d, tag, eps=1e-7):
    out, cut = [], []
    if all(p @ n <= d + eps for f, _ in faces for p in f): return faces
    for f, t in faces:
        g = []
        for a, b in zip(f, f[1:] + f[:1]):
            da, db = a @ n - d, b @ n - d
            if da <= eps: g.append(a)
            if (da < -eps and db > eps) or (da > eps and db < -eps):
                q = a + (b - a) * (da / (da - db)); g.append(q); cut.append(q)
            if abs(da) <= eps: cut.append(a)
        if len(g) >= 3: out.append((g, t))
    pts = []
    for q in cut:
        if not any(np.linalg.norm(q - p) < 1e-6 for p in pts): pts.append(q)
    if len(pts) >= 3:
        c = np.mean(pts, 0); u = pts[0] - c; u = u / np.linalg.norm(u); w = np.cross(n, u)
        pts.sort(key=lambda p: math.atan2((p - c) @ w, (p - c) @ u))
        out.append((pts, tag))
    return out


def hull_planes(planes, size=4):
    """Solid left when every (normal, distance, tag) half space has been cut away."""
    s = size
    q = [np.array(p, float) * s for p in ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1), (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1))]
    faces = [([q[i] for i in f], None) for f in ((3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7))]
    for n, d, tag in planes:
        n = np.array(n, float); l = np.linalg.norm(n)
        faces = _clip(faces, n / l, d / l, tag)
    m = M()
    for f, t in faces:
        idx = []
        for p in f:
            for k, w in enumerate(m.v):
                if np.linalg.norm(w - p) < 1e-4: break
            else: k = m.vert(p)
            if k not in idx: idx.append(k)
        if len(idx) >= 3: m.face(idx, tag=t)
    return m.fix()


def cut_half(m, n, d=0.0):
    """Keeps the side of a convex solid where n.p <= d; the cut itself is tagged 'seam'."""
    o = M()
    for f, t in _clip([([m.v[k] for k in f], t) for f, t in zip(m.f, m.t)], np.array(n, float), d, 'seam'): o.face([o.vert(p) for p in f], tag=t)
    weld = {}; ids = [weld.setdefault(tuple(np.round(p, 5)), i) for i, p in enumerate(o.v)]
    o.f = [[ids[k] for k in f] for f in o.f]
    return o


def cone_plane(az, ang, r, z, tag=None):
    """Plane facing azimuth az (degrees), tilted ang degrees off vertical-up, through the point at radius r, height z."""
    a, t = math.radians(az), math.radians(ang)
    n = (math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t))
    return n, n[0] * r * math.cos(a) + n[1] * r * math.sin(a) + n[2] * z, tag


def brilliant(k=8, crown=38, pav=44, table=.58, girdle=.07, star=True, halves=False, twin=False, culet=0.0, phase=None):
    """Round cut, radius 1, table up. k main facets a side; twin puts a crown on both sides (for stones that stand upright)."""
    g = girdle; st = 360 / k; ph = st / 2 if phase is None else phase
    th = g + (1 - table) * math.tan(math.radians(crown))
    P = [((0, 0, 1), th, 'table')]
    for i in range(k):
        a = ph + i * st
        P.append(cone_plane(a, crown, 1, g))
        if star: P.append(cone_plane(a + st / 2, crown * .55, table * 1.0, th - .001, 'star'))
        if halves:
            for s in (-.25, .25): P.append(cone_plane(a + s * st, crown * 1.12, 1.0, g * .9, 'half'))
    m = 2 * k
    for i in range(m): P.append(cone_plane(ph + (i + .5) * 360 / m, 90, math.cos(math.pi / m) * .995, 0, 'girdle'))
    if twin:
        P += [((n[0], n[1], -n[2]), d, t) for n, d, t in P if t != 'girdle']
    else:
        for i in range(k):
            a = ph + i * st
            P.append(cone_plane(a, 180 - pav, 1, -g))
            if halves:
                for s in (-.25, .25): P.append(cone_plane(a + s * st, 180 - pav * 1.07, 1, -g * .9, 'half'))
        if culet: P.append(((0, 0, -1), math.tan(math.radians(pav)) * (1 - culet) + g, 'table'))
    return hull_planes(P)


def stepcut(sides, prof):
    """sides: (azimuth, distance) of each edge. prof: (inset, z) from top to bottom; each step makes a row of facets."""
    P = [((0, 0, 1), prof[0][1], 'table'), ((0, 0, -1), -prof[-1][1], 'under')]
    for az, dist in sides:
        a = math.radians(az)
        for (i0, z0), (i1, z1) in zip(prof, prof[1:]):
            r0, r1 = dist - i0, dist - i1
            # outward normal of the segment (r0,z0)-(r1,z1)
            nr, nz = (z0 - z1), (r1 - r0)
            P.append(((nr * math.cos(a), nr * math.sin(a), nz), nr * r0 + nz * z0, 'side'))
    return hull_planes(P)


def ngon_sides(n, d=1.0, phase=0): return [(phase + i * 360 / n, d) for i in range(n)]


def rect_sides(w, d, corner):
    """w, d half sizes; corner: how much of the corner is cut off (0 none)."""
    c = (w + d - corner) / math.sqrt(2)
    return [(0, w), (180, w), (90, d), (270, d)] + ([(45 + 90 * i, c) for i in range(4)] if corner else [])


def pebble(n=26, seed=1, scale=(1, 1, 1), jitter=.0):
    """Irregular many-faced stone: planes tangent to a ball at scattered points."""
    r = random.Random(seed); P = []
    ga = math.pi * (3 - math.sqrt(5))
    for i in range(n):
        z = 1 - 2 * (i + .5) / n; q = math.sqrt(1 - z * z); a = i * ga
        d = np.array([q * math.cos(a), q * math.sin(a), z]) + np.array([r.gauss(0, .16) for _ in range(3)])
        d /= np.linalg.norm(d)
        P.append((d, 1 - r.random() * jitter, None))
    return hull_planes(P).xf(s=scale)


def weld(m, d):
    """Collapses edges shorter than d, so bevels keep an even width."""
    P = [p.copy() for p in m.v]; to = list(range(len(P)))
    e = sorted({(min(a, b), max(a, b)) for f in m.f for a, b in zip(f, f[1:] + f[:1])}, key=lambda q: np.linalg.norm(m.v[q[0]] - m.v[q[1]]))
    def root(i):
        while to[i] != i: i = to[i]
        return i
    for a, b in e:
        a, b = root(a), root(b)
        if a != b and np.linalg.norm(P[a] - P[b]) < d: P[a] = (P[a] + P[b]) / 2; to[b] = a
    o = M(); idx = {}
    for i, f in enumerate(m.f):
        g = []
        for k in f:
            r = root(k)
            if r not in idx: idx[r] = o.vert(P[r])
            if idx[r] not in g: g.append(idx[r])
        if len(g) >= 3: o.face(g, m.c[i][0], m.m[i], m.s[i], m.t[i])
    return o.fix()


def poly_solid(normals, d=1.0): return hull_planes([(n, d * np.linalg.norm(n), None) for n in normals])


def dodeca(): # rhombic, the natural garnet crystal
    return poly_solid([(a, b, 0) for a in (-1, 1) for b in (-1, 1)] + [(a, 0, b) for a in (-1, 1) for b in (-1, 1)] + [(0, a, b) for a in (-1, 1) for b in (-1, 1)])


def octa(): return poly_solid([(a, b, c) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)], .577)


def box(x=1, y=1, z=1): return poly_solid([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], .5).xf(s=(x, y, z))


def ico(sub=1):
    """Ball of triangles, radius 1 (80 at sub 1, 320 at sub 2)."""
    p = (1 + 5 ** .5) / 2
    v = [np.array(q, float) / math.sqrt(1 + p * p) for q in ((-1, p, 0), (1, p, 0), (-1, -p, 0), (1, -p, 0), (0, -1, p), (0, 1, p), (0, -1, -p), (0, 1, -p), (p, 0, -1), (p, 0, 1), (-p, 0, -1), (-p, 0, 1))]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    for _ in range(sub):
        mid, g = {}, []
        def m_(a, b):
            k = (min(a, b), max(a, b))
            if k not in mid:
                q = v[a] + v[b]; v.append(q / np.linalg.norm(q)); mid[k] = len(v) - 1
            return mid[k]
        for a, b, c in f:
            x, y, z = m_(a, b), m_(b, c), m_(c, a); g += [(a, x, z), (b, y, x), (c, z, y), (x, y, z)]
        f = g
    o = M(); o.v = v
    for t in f: o.face(t)
    return o


# ---------------------------------------------------------------- bevel and inset

def bevel(m, w=.02, ang=12, seg=1, only=None):
    """Chamfers every edge sharper than ang; the new strips are tagged 'bevel' and painted bright."""
    import bmesh
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in m.v]; idl = bm.faces.layers.int.new('src')
    for i, f in enumerate(m.f):
        try: fc = bm.faces.new([vs[k] for k in f])
        except ValueError: continue
        fc[idl] = i
    bm.normal_update()
    ed = [e for e in bm.edges if len(e.link_faces) == 2 and math.degrees(e.calc_face_angle(0)) > ang and (only is None or only(np.array(e.verts[0].co), np.array(e.verts[1].co)))]
    res = bmesh.ops.bevel(bm, geom=ed, offset=w, offset_type='OFFSET', segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    new = set(res['faces'])
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    o = M(); bm.verts.index_update()
    o.v = [np.array(v.co) for v in bm.verts]
    for f in bm.faces:
        i = f[idl]; src_t = 'bevel' if f in new else m.t[i]
        o.f.append([v.index for v in f.verts]); o.c.append([m.c[i][0]] * len(f.verts)); o.m.append(m.m[i]); o.s.append(m.s[i]); o.t.append(src_t)
    bm.free(); return o


def inset(m, w=.05, depth=0.0, tag='cell', rim='rim', pick=None):
    """Shrinks each face inside a frame. The middle is tagged tag, the frame rim; depth lifts (or sinks) the middle."""
    o = M(); o.v = [p.copy() for p in m.v]
    for i, f in enumerate(m.f):
        if pick and not pick(i): o.f.append(list(f)); o.c.append(m.c[i]); o.m.append(m.m[i]); o.s.append(m.s[i]); o.t.append(m.t[i]); continue
        c, n = m.centre(i), m.normal(i)
        rad = np.mean([np.linalg.norm(m.v[k] - c) for k in f]); q = max(1 - w / max(rad, 1e-6), .15)
        ids = [o.vert(c + (m.v[k] - c) * q + n * depth) for k in f]
        o.face(ids, m.c[i][0], m.m[i], m.s[i], tag)
        for a in range(len(f)):
            b = (a + 1) % len(f); o.face([f[a], f[b], ids[b], ids[a]], m.c[i][0], m.m[i], m.s[i], rim)
    return o


# ---------------------------------------------------------------- lofts, lathes, tubes

def loft(rings, cap0='ngon', cap1='ngon', tags=None, closed=False):
    """Skins a list of equal-length rings (counter-clockwise seen from the end). A one-point ring makes a tip."""
    o = M(); R = [[o.vert(p) for p in ring] for ring in rings]
    pairs = list(zip(R, R[1:])) + ([(R[-1], R[0])] if closed else [])
    for j, (a, b) in enumerate(pairs):
        t = tags[j] if tags else None
        n = max(len(a), len(b))
        for i in range(n):
            k = (i + 1) % n
            if len(a) == 1: o.face([a[0], b[k], b[i]], tag=t)
            elif len(b) == 1: o.face([a[i], a[k], b[0]], tag=t)
            else: o.face([a[i], a[k], b[k], b[i]], tag=t)
    if not closed:
        if cap0 and len(R[0]) > 2: o.face(list(reversed(R[0])), tag='cap0')
        if cap1 and len(R[-1]) > 2: o.face(R[-1], tag='cap1')
    return o


def zigzag(rings):
    """Loft of equal rings, each turned half a step from the last, skinned with triangles (briolettes)."""
    o = M(); I = [[o.vert(q) for q in ring] for ring in rings]
    for j, (a, b) in enumerate(zip(I, I[1:])):
        n = max(len(a), len(b)); up = j % 2 == 0  # which way the half step goes
        for i in range(n):
            k = (i + 1) % n
            if len(a) == 1: o.face([a[0], b[k], b[i]])
            elif len(b) == 1: o.face([a[i], a[k], b[0]])
            elif up: o.face([a[i], a[k], b[i]]); o.face([a[k], b[k], b[i]])
            else: o.face([a[i], b[k], b[i]]); o.face([a[i], a[k], b[k]])
    return o.fix()


def lathe(prof, n=12, phase=0.0, tags=None, sq=1.0):
    """prof: (radius, z) from bottom to top. sq squashes it in y."""
    rings = []
    for r, z in prof:
        rings.append([(0, 0, z)] if r < 1e-6 else [(r * math.cos(phase + i * TAU / n), sq * r * math.sin(phase + i * TAU / n), z) for i in range(n)])
    return loft(rings, tags=tags)


def tube(pts, rad, n=6, tip0=False, tip1=False, flat=1.0, up=None, closed=False, twist=0):
    """Sweeps an n-sided section along pts. rad: number or function of t. flat squashes the section across the frame's second axis."""
    pts = [np.array(p, float) for p in pts]; L = len(pts)
    fr = rad if callable(rad) else (lambda t: rad)
    T = []
    for i in range(L):
        a = pts[(i - 1) % L] if closed or i > 0 else pts[0]
        b = pts[(i + 1) % L] if closed or i < L - 1 else pts[-1]
        d = b - a; T.append(d / np.linalg.norm(d))
    u = np.array(up if up is not None else (0, 0, 1.), float)
    if abs(u @ T[0]) > .95: u = np.array([1., 0, 0])
    rings = []
    for i in range(L):
        x = u - T[i] * (u @ T[i]); x /= np.linalg.norm(x); y = np.cross(T[i], x)
        if up is None: u = x
        r = fr(i / max(L - 1, 1)); q = math.radians(twist) * i / max(L - 1, 1)
        if (i == 0 and tip0) or (i == L - 1 and tip1): rings.append([pts[i]]); continue
        rings.append([pts[i] + x * r * math.cos(q + k * TAU / n) + y * r * flat * math.sin(q + k * TAU / n) for k in range(n)])
    o = loft(rings, closed=closed)
    o.ring_t = [i / max(L - 1, 1) for i in range(L)]
    return o.fix()


def torus(R=1, r=.2, n=16, k=6, sq=1.0, wob=None):
    pts = [(R * math.cos(a) * (1 + (wob(a) if wob else 0)), R * sq * math.sin(a) * (1 + (wob(a) if wob else 0)), 0) for a in (i * TAU / n for i in range(n))]
    return tube(pts, r, k, closed=True, up=(0, 0, 1))


def crystal(r=.2, h=1.0, tip=.35, n=6, seed=None, phase=0, base=1.0, skew=.0, both=False, flat=1.0):
    """Quartz point standing on z=0: straight sides, a pyramid end, a little irregular when seeded."""
    rnd = random.Random(seed); P = []
    for i in range(n):
        a = math.radians(phase + (i + .5) * 360 / n); w = 1 if seed is None else rnd.uniform(.86, 1.08)
        c = math.cos(math.pi / n)
        P.append(((math.cos(a), math.sin(a), 0), r * c * w, 'side'))
        zt = h - (0 if seed is None else rnd.uniform(0, skew) * tip)
        nz = r / tip; P.append(((math.cos(a), math.sin(a), nz * c), nz * c * zt, 'tip'))
        if both: P.append(((math.cos(a), math.sin(a), -nz * c), 0, 'tip'))
        elif base < 1: # narrows towards the root
            k = r * (1 - base) / h; P.append(((math.cos(a), math.sin(a), -k), r * c * base, 'side'))
    if not both: P.append(((0, 0, -1), 0, 'under'))
    return hull_planes(P).xf(s=(1, flat, 1))


def cluster(items, seed=3, n=6, tip=.45, flat=1.0):
    """items: (azimuth, lean in degrees, height, radius, distance from the middle)."""
    o = M()
    for i, (az, lean, h, r, dist) in enumerate(items):
        a = math.radians(az)
        d = (math.sin(math.radians(lean)) * math.cos(a), math.sin(math.radians(lean)) * math.sin(a), math.cos(math.radians(lean)))
        o.add(crystal(r, h, min(r * 1.9, h * tip * 1.4), n, seed + i, skew=.25, phase=i * 17, flat=flat), (dist * math.cos(a), dist * math.sin(a), 0), look(d))
    return o


# ---------------------------------------------------------------- outlines (x, z), counter-clockwise seen from the front (-y)

def ol_ellipse(n, w=1, h=1, ph=0): return [(w * math.cos(ph + i * TAU / n), h * math.sin(ph + i * TAU / n)) for i in range(n)]


def ol_marquise(n, w=.55, h=1.0):
    """Pointed at top and bottom: two arcs."""
    k = n // 2; R = (w * w + h * h) / (2 * w); q = math.asin(h / R)
    right = [(R * math.cos(t) - (R - w), R * math.sin(t)) for t in (-q + 2 * q * i / k for i in range(k))]
    return right + [(-x, -z) for x, z in right]


def ol_pear(n, w=.68, h=1.0, sharp=1.0):
    """Round below, one point on top."""
    out = []
    for i in range(n):
        t = -math.pi / 2 + i * TAU / n
        s = math.sin(t); out.append((w * math.cos(t) * (1 - .5 * (s + 1) * .5 * sharp * 1.15 if s > -1 else 1), h * s))
    return out


def ol_heart(n, w=1.0, h=1.0):
    """Starts at the bottom point, goes up the right side."""
    out = []
    for i in range(n):
        t = math.pi - i * TAU / n
        x = 16 * math.sin(t) ** 3; z = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        out.append((x / 16 * w, (z + 2.5) / 14.5 * h))
    return out


def ol_super(n, w=1, h=1, e=3.0, ph=0):
    out = []
    for i in range(n):
        a = ph + i * TAU / n; c, s = math.cos(a), math.sin(a); r = (abs(c) ** e + abs(s) ** e) ** (-1 / e); out.append((w * r * c, h * r * s))
    return out


def ol_trillion(n, bulge=.16, up=True, r=1.0):
    out = []
    for i in range(n):
        a = i * TAU / n; q = 1 + bulge * math.cos(3 * a) + bulge * .28 * math.cos(6 * a); b = a + math.pi / 2 * (1 if up else -1); out.append((r * q * math.cos(b), r * q * math.sin(b)))
    return out


def ol_star(k, R=1, r=.5, ph=90): return [((R if i % 2 == 0 else r) * math.cos(math.radians(ph + i * 180 / k)), (R if i % 2 == 0 else r) * math.sin(math.radians(ph + i * 180 / k))) for i in range(2 * k)]


def ol_lobes(n, k=5, depth=.16, r=1.0, ph=90): return [(r * (1 + depth * math.cos(k * i * TAU / n)) * math.cos(math.radians(ph) + i * TAU / n), r * (1 + depth * math.cos(k * i * TAU / n)) * math.sin(math.radians(ph) + i * TAU / n)) for i in range(n)]


BOLT = [(.10, 1.0), (-.42, .02), (-.06, .06), (-.26, -1.0), (.42, .22), (.04, .20), (.40, 1.0)]


def _area(ol): return sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(ol, ol[1:] + ol[:1])) / 2


def offset(ol, d):
    """Moves an outline inward by d, corner by corner."""
    n = len(ol); out = []; sg = 1 if _area(ol) > 0 else -1
    for i in range(n):
        p, a, b = np.array(ol[i]), np.array(ol[i - 1]), np.array(ol[(i + 1) % n])
        u = p - a; v = b - p; u = u / (np.linalg.norm(u) + 1e-9); v = v / (np.linalg.norm(v) + 1e-9)
        n1, n2 = np.array([-u[1], u[0]]) * sg, np.array([-v[1], v[0]]) * sg
        k = n1 + n2; l = k @ k
        out.append(tuple(p + (k * 2 / l * d if l > .25 else (n1 + n2) * d)))
    return out


def slab(ol, th=.2, bev=.03, face='face'):
    """Flat plate with the outline facing front and back, chamfered on both rims."""
    if _area(ol) < 0: ol = ol[::-1]
    y = th / 2
    def ring(o, yy): return [(p[0], yy, p[1]) for p in o]
    if bev: rings = [ring(offset(ol, bev), y), ring(ol, y - bev), ring(ol, -y + bev), ring(offset(ol, bev), -y)]; tags = ['bevel', 'side', 'bevel']
    else: rings = [ring(ol, y), ring(ol, -y)]; tags = ['side']
    o = loft(rings, tags=tags); o.t = [face if t in ('cap0', 'cap1') else t for t in o.t]
    return o.fix()


def pillow(ol, th=.3, table=.5, rim=.35, twist=True, steps=None, one=False):
    """Two-sided faceted lens over any star-shaped outline: girdle, crown facets, flat table, on both faces.
    Alternating rings are turned half a step so the crown breaks into triangles. one: flat back."""
    if _area(ol) < 0: ol = ol[::-1]
    n = len(ol); A = np.array(ol); cz = A.mean(0) if steps is None else np.array(steps)
    half = (A + np.roll(A, -1, 0)) / 2
    o = M(); y = th / 2
    def ring(P, yy): return [o.vert((p[0], yy, p[1])) for p in P]
    gf, gb = ring(A, -y * rim), ring(A, y * rim)
    for i in range(n): k = (i + 1) % n; o.face([gb[k], gb[i], gf[i], gf[k]][::-1], tag='girdle')
    for g, yy, s in ((gf, -y, 1), (gb, y, -1)):
        if one and s == -1: o.face(g if s == 1 else g[::-1], tag='under'); continue
        P = cz + ((half if twist else A) - cz) * table; t = ring(P, yy)
        for i in range(n):
            k = (i + 1) % n
            q = [[g[i], g[k], t[i]], [g[k], t[k], t[i]]] if twist else [[g[i], g[k], t[k], t[i]]]
            for w in q: o.face(w if s == 1 else w[::-1], tag='crown')
        o.face(t if s == 1 else t[::-1], tag='table')
    return o.fix()


# ---------------------------------------------------------------- small ornaments, standing on z=0 and facing +X (outward)

def flame(h=.3, w=.1, seed=0, cols=('#d92a0c', '#ff7a12', '#ffd84a'), n=5, lean=.0):
    r = random.Random(seed); ph = r.uniform(0, 6)
    prof = [(0, .55), (.18, .95), (.4, .8), (.68, .42), (1, 0)]
    pts = [(math.sin(t * 3.4 + ph) * w * .35 * t + lean * t * h, math.cos(t * 3.0 + ph) * w * .2 * t, t * h) for t, _ in prof]
    o = tube(pts, lambda t: w * prof[int(round(t * 4))][1], n, tip1=True)
    return o.soft(cols[0], cols[1]).paint(lambda p, nn, c, i: ramp(cols, p[2] / h * 1.05))


def leaf(l=.3, w=.12, th=.02, curl=.35, col=('#2c7a2c', '#6fd24a')):
    """Folded leaf growing along +X and rising."""
    prof = [(0, .14), (.3, .9), (.66, .88), (1, 0)]
    o = M(); rows = []
    for t, k in prof:
        x = l * math.cos(curl * t * 1.4) * t; z = l * math.sin(.9 - curl * t * 1.6) * t; ww = w / 2 * k
        up = np.array([-.35, 0, .94]) * th
        c = np.array([x, 0, z])
        if k == 0: rows.append([o.vert(c)]); continue
        rows.append([o.vert(c + (0, -ww, w * .22 * k)), o.vert(c + up * 0), o.vert(c + (0, ww, w * .22 * k)), o.vert(c - up)])
    for a, b in zip(rows, rows[1:]):
        for i in range(4):
            k = (i + 1) % 4
            if len(b) == 1: o.face([a[i], a[k], b[0]])
            else: o.face([a[i], a[k], b[k], b[i]])
    o.face(rows[0][::-1]); o.fix()
    return o.paint(lambda p, n, cc, i: mix(col[0], col[1], .25 + .5 * p[0] / l + (.25 if p[1] > 0 else 0)))


def bolt(h=.4, th=.07, col=('#ffb400', '#fff27a'), wide=1.0, bev=.018):
    o = slab([(x * h / 2 * wide, (z + 1) * h / 2) for x, z in BOLT], th, bev)
    return o.paint(lambda p, n, c, i: mix(col[1], WHITE, .5) if o.t[i] == 'bevel' else mix(col[0], col[1], p[2] / h))


def horn(h=.3, r=.06, bend=.6, n=5, cols=('#1a1024', '#5b2f8f', '#c79bff'), out=1):
    """Curved claw: goes out first, then points back in over the stone."""
    pts = [(math.sin(t * math.pi * .8) * bend * h * .5, 0, t * h) for t in (0, .25, .5, .75, 1)]
    o = tube(pts, lambda t: r * (1 - t * .85), n, tip1=True)
    return o.paint(lambda p, nn, c, i: ramp(cols, max(p[2] / h, 0) ** 1.4))


def shard(h=.3, r=.06, n=5, cols=('#2f7fd6', '#9fe2ff', '#ffffff'), seed=1):
    return crystal(r, h, h * .55, n, seed, skew=.3).fix().soft(cols[0], cols[1]).paint(lambda p, nn, c, i: ramp(cols, p[2] / h + .22 * nn[2] + .1 * ((i * 7) % 3 - 1)))


def wave(h=.2, w=.16, cols=('#0d6fb8', '#26b9e6', '#f2ffff')):
    """Curling breaker, seen side-on from the rim."""
    pts = [(-.1, 0), (.1, .32), (.16, .7), (.05, 1.0), (-.22, 1.05), (-.36, .82), (-.24, .72)]
    out = [(x * h, z * h) for x, z in pts]
    o = tube([(a, 0, b) for a, b in out], lambda t: w * (.5 - .36 * t), 4, tip1=True, flat=1.0, up=(0, 1, 0))
    return o.paint(lambda p, n, c, i: ramp(cols, p[2] / h * .95))


def ball(r=.1, n=8, k=5, col=None, smooth=True):
    """Cheap round bead."""
    o = lathe([(0, -r)] + [(r * math.cos(a), r * math.sin(a)) for a in (-math.pi / 2 + math.pi * i / k for i in range(1, k))] + [(0, r)], n).fix()
    if smooth: o.smooth()
    return o.flat(col) if col is not None else o


def dot(r, col, mat='Glow'):
    """Twenty-triangle ball for small lights and beads."""
    return ico(0).xf(s=r).smooth().flat(col).mat(mat)


def bead(r, cols, n=8, k=5):
    return ball(r, n, k).paint(lambda p, nn, c, i: ramp(cols, .5 + .5 * p[2] / r))


def stargem(r=.05, k=4, cols=('#ffffff', '#fff3b0'), th=None):
    """Small four-pointed sparkle, upright."""
    o = pillow(ol_star(k, r, r * .34), th or r * .5, .02, .1, twist=False)
    return o.paint(lambda p, n, c, i: mix(cols[1], cols[0], min(1, 1.4 * (1 - np.linalg.norm(p) / r))))


def stud(r=.04, h=None, n=6, pal=None):
    """Little faceted stone set in a rim, pointing up."""
    h = h or r * .8
    o = lathe([(r, 0), (r * .95, h * .35), (r * .5, h), (0, h * 1.02)], n)
    return o.gem(pal) if pal else o


def gear(R=.3, r=.22, teeth=10, th=.06, hole=.0, col=('#b98a3a', '#f0c860'), bev=.0):
    """Gear wheel facing front; with a hole when asked."""
    ol = []
    for i in range(teeth):
        a = i * TAU / teeth; s = TAU / teeth
        for q, rr in ((-.30, r), (-.18, R), (.18, R), (.30, r)): ol.append((rr * math.cos(a + q * s), rr * math.sin(a + q * s)))
    if not hole: o = slab(ol, th, bev)
    else:
        n = len(ol); y = th / 2; inn = [(hole * math.cos(math.atan2(z, x)), hole * math.sin(math.atan2(z, x))) for x, z in ol]
        R_ = [[(x, -y, z) for x, z in ol], [(x, y, z) for x, z in ol], [(x, y, z) for x, z in inn], [(x, -y, z) for x, z in inn]]
        o = loft(R_, closed=True).fix()
    return o.paint(lambda p, nn, c, i: mix(col[0], col[1], .5 + .4 * abs(nn[1]) * (1 if nn[1] < 0 else .6) - .3 * (abs(nn[1]) < .5))).mat('Metal')


def strut(a, b, r=.02, n=4): return tube([a, b], r, n)


def frame(m, r=.02, n=4, ang=5, knob=0):
    """Bars along the edges of a solid: cages, ghosts, wireframes."""
    e = {}
    for i, f in enumerate(m.f):
        for a, b in zip(f, f[1:] + f[:1]): e.setdefault((min(a, b), max(a, b)), []).append(i)
    o = M()
    for (a, b), fs in e.items():
        if len(fs) == 2 and m.normal(fs[0]) @ m.normal(fs[1]) > math.cos(math.radians(ang)): continue
        o.add(strut(m.v[a], m.v[b], r, n))
    if knob:
        for p in m.v: o.add(octa().xf(s=knob), p)
    return o


def ring_of(o, k, r, z=0, phase=0):
    """k copies of a +X facing ornament around the Z axis."""
    out = M()
    for i in range(k):
        a = phase + i * 360 / k; q = math.radians(a)
        out.add(o(i) if callable(o) else o, (r * math.cos(q), r * math.sin(q), z), rot(z=a))
    return out
