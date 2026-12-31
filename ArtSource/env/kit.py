"""Low-poly building blocks for the environment kit.

A Part is loose geometry (points, faces, a colour and a role per face). Zone files stack Parts into models;
`finish` turns one into a Blender mesh with baked soft shadow and bright bevels in its vertex colours, and
`export` writes the FBX. Everything is modelled Z up with its front towards -Y, which Unity reads as +Z.
Colours are sRGB hex strings or triples.
"""
import math
import random

import bpy  # first: it provides bmesh and mathutils
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

# Heights every zone shares, in tiles. ZonePalette.cs repeats them for the game.
FLOOR_TOP, BUILDABLE_TOP, WALL_TOP, SLAB_BOTTOM = 0.0, 0.14, 0.42, -0.25

# role -> (roughness, metallic, emission strength)
ROLES = {
    'Ground': (0.95, 0.0, 0.0), 'Stone': (0.8, 0.0, 0.0), 'Wood': (0.75, 0.0, 0.0), 'Leaf': (0.7, 0.0, 0.0),
    'Cloth': (0.95, 0.0, 0.0), 'Metal': (0.42, 0.55, 0.0), 'Gold': (0.32, 0.7, 0.0), 'Ice': (0.2, 0.0, 0.0),
    'Flesh': (0.5, 0.0, 0.0), 'Wax': (0.4, 0.0, 0.0), 'Glow': (0.6, 0.0, 1.0),
}


# ---------------------------------------------------------------- colour

def rgb(c):
    if isinstance(c, str):
        c = c.lstrip('#')
        return tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return tuple(c)


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def light(c, t=.2): return mix(c, '#fffaf0', t)


def dark(c, t=.2): return mix(c, '#140c1c', t)


def linear(c): return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in rgb(c))


# ---------------------------------------------------------------- parts

class Part:
    def __init__(self):
        self.v, self.f = [], []  # f: [indices, colour, role, smooth]

    def face(self, idx, col, mat, smooth=False): self.f.append([tuple(idx), rgb(col), mat, smooth])

    def __add__(self, other):
        out = Part()
        n = len(self.v)
        out.v = list(self.v) + list(other.v)
        out.f = [list(f) for f in self.f] + [[tuple(i + n for i in f[0]), f[1], f[2], f[3]] for f in other.f]
        return out

    def __radd__(self, other): return self if other == 0 else other + self

    def copy(self):
        out = Part()
        out.v, out.f = list(self.v), [list(f) for f in self.f]
        return out

    def _map(self, fn, flip=False):
        out = self.copy()
        out.v = [tuple(fn(*p)) for p in self.v]
        if flip:
            for f in out.f: f[0] = f[0][::-1]
        return out

    def at(self, x=0, y=0, z=0): return self._map(lambda a, b, c: (a + x, b + y, c + z))

    def scale(self, x=1, y=None, z=None):
        y, z = (x if y is None else y), (x if z is None else z)
        return self._map(lambda a, b, c: (a * x, b * y, c * z), flip=x * y * z < 0)

    def rx(self, d):
        s, c = math.sin(math.radians(d)), math.cos(math.radians(d))
        return self._map(lambda x, y, z: (x, y * c - z * s, y * s + z * c))

    def ry(self, d):
        s, c = math.sin(math.radians(d)), math.cos(math.radians(d))
        return self._map(lambda x, y, z: (x * c + z * s, y, z * c - x * s))

    def rz(self, d):
        s, c = math.sin(math.radians(d)), math.cos(math.radians(d))
        return self._map(lambda x, y, z: (x * c - y * s, x * s + y * c, z))

    def warp(self, fn): return self._map(fn)

    def tint(self, fn):
        """fn(centre, normal, colour) -> colour."""
        out = self.copy()
        for f in out.f:
            p = [Vector(out.v[i]) for i in f[0]]
            c = sum(p, Vector()) / len(p)
            n = Vector((0, 0, 0))
            for a, b in zip(p, p[1:] + p[:1]): n += (a - c).cross(b - c)
            f[1] = rgb(fn(c, n.normalized() if n.length > 1e-9 else Vector((0, 0, 1)), f[1]))
        return out

    def role(self, mat):
        out = self.copy()
        for f in out.f: f[2] = mat
        return out

    def smooth(self):
        out = self.copy()
        for f in out.f: f[3] = True
        return out

    def upright(self, z0=0.0):
        """Drops the lowest point onto z0."""
        return self.at(0, 0, z0 - min(p[2] for p in self.v))

    def top(self): return max(p[2] for p in self.v)


def painted(part, up='#ffffff', down=None, side=-.25, amount=.45):
    """Paints light and shade into unlit (Glow) parts, so they keep their shape."""
    def tone(c, n, col):
        k = n.z * .75 + n.x * side - n.y * .35
        return mix(col, up, amount * k) if k > 0 else mix(col, down or dark(col, .7), amount * -k)
    return part.tint(tone)


def many(parts): return sum(parts, Part())


def around(part, n, r=0.0, phase=0.0, face_out=True):
    """n copies in a circle; the part's -Y ends up pointing outwards."""
    out = Part()
    for i in range(n):
        a = phase + 360 * i / n
        out += part.at(0, -r, 0).rz(a) if face_out else part.at(-r * math.sin(math.radians(-a)), -r * math.cos(math.radians(a)), 0)
    return out


# ---------------------------------------------------------------- outlines

def ngon(n, r, phase=0.0, ry=None):
    ry = r if ry is None else ry
    return [(r * math.cos(math.radians(phase + 360 * i / n)), ry * math.sin(math.radians(phase + 360 * i / n))) for i in range(n)]


def rect(w, d, cut=0.0):
    x, y = w / 2, d / 2
    if cut <= 0: return [(-x, -y), (x, -y), (x, y), (-x, y)]
    return [(-x + cut, -y), (x - cut, -y), (x, -y + cut), (x, y - cut), (x - cut, y), (-x + cut, y), (-x, y - cut), (-x, -y + cut)]


def inset(poly, d):
    """Moves every edge of a counter-clockwise outline inwards by d."""
    n, out = len(poly), []
    for i in range(n):
        (ax, ay), (bx, by), (cx, cy) = poly[i - 1], poly[i], poly[(i + 1) % n]
        e1, e2 = Vector((bx - ax, by - ay)).normalized(), Vector((cx - bx, cy - by)).normalized()
        n1, n2 = Vector((-e1.y, e1.x)), Vector((-e2.y, e2.x))
        m = n1 + n2
        m = m / max(1e-6, m.dot(n1))
        out.append((bx + m.x * d, by + m.y * d))
    return out


def star(points, r0, r1, phase=90.0):
    out = []
    for i in range(points * 2):
        r, a = (r0 if i % 2 == 0 else r1), math.radians(phase + 180 * i / points)
        out.append((r * math.cos(a), r * math.sin(a)))
    return out


# ---------------------------------------------------------------- solids

def prism(poly, z0, z1, col, mat='Stone', bevel=.03, taper=1.0, top=None, edge=None, bottom=False, foot=0.0, skirt=True):
    """An outline pulled up, narrowing by `taper`, with a bright chamfer round the top (and `foot` at the base).
    skirt=False leaves only the cap and chamfer, for things let into a floor."""
    p, n = Part(), len(poly)
    col = rgb(col)
    top = rgb(top) if top is not None else light(col, .1)
    edge = rgb(edge) if edge is not None else light(top, .3)
    cx, cy = sum(q[0] for q in poly) / n, sum(q[1] for q in poly) / n
    upper = [(cx + (x - cx) * taper, cy + (y - cy) * taper) for x, y in poly]
    bevel = min(bevel, (z1 - z0) * .9)
    rings = []
    if foot > 0: rings += [(inset(poly, foot), z0), (poly, z0 + foot)]
    elif skirt: rings += [(poly, z0)]
    if bevel > 0: rings += [(upper, z1 - bevel), (inset(upper, bevel), z1)]
    else: rings += [(upper, z1)]
    for ring, z in rings: p.v += [(x, y, z) for x, y in ring]
    for k in range(len(rings) - 1):
        c = edge if bevel > 0 and k == len(rings) - 2 else dark(col, .25) if foot > 0 and k == 0 else col
        for i in range(n):
            j = (i + 1) % n
            p.face((k * n + i, k * n + j, k * n + n + j, k * n + n + i), c, mat)
    p.face(range((len(rings) - 1) * n, len(rings) * n), top, mat)
    if bottom: p.face(range(n - 1, -1, -1), dark(col, .3), mat)
    return p


def box(w, d, h, col, mat='Stone', bevel=.03, cut=0.0, **kw):
    """Stands on z = 0."""
    return prism(rect(w, d, cut), 0, h, col, mat, bevel, **kw)


def lathe(profile, n, col, mat='Stone', phase=0.0, cols=None, smooth=False):
    """Spins (radius, height) pairs, listed bottom to top; radius 0 closes an end. cols: one colour per band."""
    p, rows = Part(), []
    for r, z in profile:
        if r <= 1e-6:
            rows.append([len(p.v)])
            p.v.append((0, 0, z))
        else:
            rows.append(list(range(len(p.v), len(p.v) + n)))
            p.v += [(x, y, z) for x, y in ngon(n, r, phase)]
    for k in range(len(rows) - 1):
        a, b, c = rows[k], rows[k + 1], cols[k] if cols else col
        for i in range(n):
            j = (i + 1) % n
            if len(a) == 1 and len(b) == 1: break
            if len(a) == 1: p.face((a[0], b[j], b[i]), c, mat, smooth)
            elif len(b) == 1: p.face((a[i], a[j], b[0]), c, mat, smooth)
            else: p.face((a[i], a[j], b[j], b[i]), c, mat, smooth)
    return p


def cyl(r, h, n, col, mat='Stone', bevel=.02, r1=None, phase=None, **kw):
    return prism(ngon(n, r, 180 / n if phase is None else phase), 0, h, col, mat, bevel, taper=(r1 / r if r1 else 1.0), **kw)


def cone(r, h, n, col, mat='Stone', phase=0.0, base=True):
    return lathe([(0, 0), (r, 0), (0, h)] if base else [(r, 0), (0, h)], n, col, mat, phase)


def hoop(r0, r1, z0, z1, n, col, mat='Stone', bevel=.015, edge=None, phase=0.0, arc=360.0):
    """A flat ring with an outer and inner wall."""
    p = Part()
    col = rgb(col)
    edge = edge or light(col, .3)
    prof = [(r1, z0, col), (r1, z1 - bevel, edge), (r1 - bevel, z1, light(col, .1)), (r0 + bevel, z1, edge), (r0, z1 - bevel, dark(col, .1)), (r0, z0, col)]
    steps = n if arc >= 360 else n + 1
    for r, z, _ in prof:
        p.v += [(r * math.cos(math.radians(phase + arc * i / n)), r * math.sin(math.radians(phase + arc * i / n)), z) for i in range(steps)]
    for k in range(5):
        for i in range(n):
            j = (i + 1) % steps
            p.face((k * steps + i, k * steps + j, (k + 1) * steps + j, (k + 1) * steps + i), prof[k][2], mat)
    if arc < 360:
        p.face([k * steps for k in range(6)], col, mat)
        p.face([k * steps + n for k in range(5, -1, -1)], col, mat)
    return p


def from_bmesh(bm, colour, mat):
    p = Part()
    bm.verts.ensure_lookup_table()
    bm.verts.index_update()
    p.v = [tuple(v.co) for v in bm.verts]
    for f in bm.faces: p.face([v.index for v in f.verts], colour(f), mat)
    return p


def chunk(w, d, h, col, seed=0, pts=16, bevel=.03, mat='Stone', edge=None, crown=None, flat=.45, boxy=.55, edge_mat=None, share=1.0):
    """A faceted boulder on z = 0 with worn, bright edges. boxy 0 is an egg, 1 is nearly a block. crown tints what faces up.
    edge_mat gives a `share` of the worn edges their own role, so a boulder can glow at the cracks."""
    rnd = random.Random(seed)
    col, bm = rgb(col), bmesh.new()
    for i in range(pts):
        # Points spread evenly over a sphere, pushed towards a cube, so no seed leaves a hole.
        t = math.acos(1 - 2 * (i + .5) / pts)
        a = math.pi * (1 + 5 ** .5) * i + rnd.uniform(-.35, .35)
        q = np.array([math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t)])
        q = q * (1 - boxy) + q / np.abs(q).max() * boxy
        q *= rnd.uniform(.82, 1.0)
        bm.verts.new((q[0] * w / 2, q[1] * d / 2, max(-.5 * flat * h, q[2] * h / 2)))
    hull = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in hull['geom_interior'] + hull['geom_unused'] if isinstance(g, bmesh.types.BMVert) and g.is_valid}), context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(14), verts=bm.verts, edges=bm.edges)
    worn = set()
    if bevel > 0:
        res = bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, profile=.5, affect='EDGES', clamp_overlap=True)
        worn = {f for f in res['faces']}
    bm.normal_update()
    lo = min(v.co.z for v in bm.verts)
    edge = rgb(edge) if edge else light(col, .22)

    def colour(f):
        c = edge if f in worn else mix(dark(col, .12), light(col, .12), .5 + .5 * f.normal.z)
        if crown is not None and f.normal.z > .55: c = light(crown, .14) if f in worn else rgb(crown)
        return mix(c, rnd.choice((dark(c, .1), light(c, .08))), rnd.random() * .6)

    seam = [f in worn and f.normal.z < .8 for f in bm.faces]
    p = from_bmesh(bm, colour, mat)
    if edge_mat:
        for f, s in zip(p.f, seam):
            if s and rnd.random() < share: f[1], f[2] = edge, edge_mat
            elif s: f[1] = light(col, .3)
    bm.free()
    return p.at(0, 0, -lo)


def ball(r, col, mat='Leaf', sub=1, squash=1.0, low=None, jitter=0.0, seed=0, smooth=False):
    """A round clump centred on the origin, darker underneath."""
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
    for v in bm.verts:
        v.co *= 1 + rnd.uniform(-jitter, jitter)
        v.co.z *= squash
    bm.normal_update()
    low = rgb(low) if low is not None else dark(col, .35)
    p = from_bmesh(bm, lambda f: mix(low, light(col, .1), min(1, max(0, .55 + .5 * f.normal.z + rnd.uniform(-.08, .08)))), mat)
    bm.free()
    return p.smooth() if smooth else p


def tube(path, radii, n, col, mat='Wood', cols=None, caps=True, phase=0.0, flatten=1.0, smooth=False):
    """A limb along `path`. radii: one number or one per point; 0 at an end makes a point."""
    p = Part()
    pts = [Vector(q) for q in path]
    radii = [radii] * len(pts) if isinstance(radii, (int, float)) else list(radii)
    rows, side = [], None
    for i, q in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if side is None: side = t.cross(Vector((0, 1, 0)) if abs(t.y) < .9 else Vector((1, 0, 0))).normalized()
        side = (side - t * side.dot(t)).normalized()
        up = t.cross(side)
        if radii[i] <= 1e-6:
            rows.append([len(p.v)])
            p.v.append(tuple(q))
            continue
        rows.append(list(range(len(p.v), len(p.v) + n)))
        for x, y in ngon(n, radii[i], phase): p.v.append(tuple(q + side * x + up * y * flatten))
    for k in range(len(rows) - 1):
        a, b, c = rows[k], rows[k + 1], cols[k] if cols else col
        for i in range(n):
            j = (i + 1) % n
            if len(a) == 1: p.face((a[0], b[j], b[i]), c, mat, smooth)
            elif len(b) == 1: p.face((a[i], a[j], b[0]), c, mat, smooth)
            else: p.face((a[i], a[j], b[j], b[i]), c, mat, smooth)
    if caps:
        if len(rows[0]) > 1: p.face(rows[0][::-1], cols[0] if cols else col, mat)
        if len(rows[-1]) > 1: p.face(rows[-1], cols[-1] if cols else col, mat)
    return p


def frond(length, width, droop, col, mat='Leaf', segs=3, lift=.5, tip=None):
    """A chunky folded leaf growing from the origin towards -Y: a ridge on top, closed below."""
    p, col = Part(), rgb(col)
    tip = rgb(tip) if tip is not None else light(col, .18)
    rows = []
    for i in range(segs + 1):
        t = i / segs
        y, z = -length * t, length * (lift * t - droop * t * t)
        w = width * math.sin(math.pi * min(.97, .18 + .82 * t)) / 2
        rows.append(len(p.v))
        p.v += [(-w, y, z), (0, y, z + width * .16), (w, y, z), (0, y, z - width * .08)]
    for i in range(segs):
        a, b, t = rows[i], rows[i + 1], (i + .5) / segs
        c = mix(col, tip, t)
        p.face((a, b, b + 1, a + 1), light(c, .06), mat)
        p.face((a + 1, b + 1, b + 2, a + 2), c, mat)
        p.face((a + 2, b + 2, b + 3, a + 3), dark(c, .3), mat)
        p.face((a + 3, b + 3, b, a), dark(c, .3), mat)
    e = rows[-1]
    p.face((e, e + 3, e + 2, e + 1), tip, mat)
    return p


def tuft(n, h, col, seed=0, r=.05, w=.035, mat='Leaf', lean=.4):
    """Grass: three-sided spikes leaning out."""
    rnd, out = random.Random(seed), Part()
    for i in range(n):
        a, k = 360 * i / n + rnd.uniform(-25, 25), rnd.uniform(.65, 1.0)
        blade = lathe([(w, 0), (0, h * k)], 3, mix(col, light(col, .25), rnd.random()), mat)
        out += blade.warp(lambda x, y, z: (x, y - lean * z * z / max(h, .01), z)).at(0, -r, 0).rz(a)
    return out


def ground(col, alt, seed=0, bumps=.012, joint=None, sides=None, mat='Ground', n=4, spread=1.0, seam=.022):
    """A 1 x 1 walking tile with its top at 0: uneven facets, a shallow groove at the seam, sides down to SLAB_BOTTOM."""
    rnd, p = random.Random(seed), Part()
    joint = rgb(joint) if joint is not None else dark(col, .16)
    sides = rgb(sides) if sides is not None else dark(col, .45)
    m = .5 - seam
    grid = {}
    for i in range(n + 1):
        for j in range(n + 1):
            x, y = -m + 2 * m * i / n, -m + 2 * m * j / n
            if 0 < i < n: x += rnd.uniform(-.3, .3) * m * 2 / n
            if 0 < j < n: y += rnd.uniform(-.3, .3) * m * 2 / n
            inner = 0 < i < n and 0 < j < n
            grid[i, j] = len(p.v)
            p.v.append((x, y, rnd.uniform(-bumps, bumps * .3) if inner else 0))
    for i in range(n):
        for j in range(n):
            a, b, c, d = grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]
            for tri in (((a, b, c), (a, c, d)) if rnd.random() < .5 else ((a, b, d), (b, c, d))):
                p.face(tri, mix(col, alt, min(1, rnd.random() ** 1.6 * spread)), mat)
    k = len(p.v)
    p.v += [(-m, -m, 0), (m, -m, 0), (m, m, 0), (-m, m, 0)]
    p.v += [(-.5, -.5, -seam * .8), (.5, -.5, -seam * .8), (.5, .5, -seam * .8), (-.5, .5, -seam * .8)]
    p.v += [(-.5, -.5, SLAB_BOTTOM), (.5, -.5, SLAB_BOTTOM), (.5, .5, SLAB_BOTTOM), (-.5, .5, SLAB_BOTTOM)]
    for i in range(4):
        j = (i + 1) % 4
        p.face((k + 4 + i, k + 4 + j, k + j, k + i), joint, mat)
        p.face((k + 8 + i, k + 8 + j, k + 4 + j, k + 4 + i), sides, mat)
    return p


def block(col, top, z=None, bevel=.035, mat='Stone', lip=None, lip_h=.12, edge=None, seed=0, bumps=0.0, n=3, alt=None, top_mat=None):
    """A 1 x 1 border tile: side walls from SLAB_BOTTOM to WALL_TOP, a cap of another colour, an optional hanging lip."""
    z = WALL_TOP if z is None else z
    rnd, p = random.Random(seed), Part()
    col, top = rgb(col), rgb(top)
    edge = rgb(edge) if edge is not None else light(top, .09)
    alt = rgb(alt) if alt is not None else dark(top, .12)
    split = z - lip_h if lip is not None else z - bevel
    ring = lambda r, h: [(-r, -r, h), (r, -r, h), (r, r, h), (-r, r, h)]
    p.v += ring(.5, SLAB_BOTTOM) + ring(.5, split)
    for i in range(4):
        j = (i + 1) % 4
        p.face((i, j, 4 + j, 4 + i), col, mat)
    if lip is not None:
        p.v += ring(.5, split) + ring(.5, z - bevel)
        for i in range(4):
            j = (i + 1) % 4
            p.face((8 + i, 8 + j, 12 + j, 12 + i), lip, top_mat or mat)
    k = len(p.v)
    p.v += ring(.5, z - bevel) + ring(.5 - bevel, z)
    for i in range(4):
        j = (i + 1) % 4
        p.face((k + i, k + j, k + 4 + j, k + 4 + i), edge, top_mat or mat)
    m, grid = .5 - bevel, {}
    for i in range(n + 1):
        for j in range(n + 1):
            x, y, inner = -m + 2 * m * i / n, -m + 2 * m * j / n, 0 < i < n and 0 < j < n
            if inner: x, y = x + rnd.uniform(-.25, .25) / n, y + rnd.uniform(-.25, .25) / n
            grid[i, j] = len(p.v)
            p.v.append((x, y, z + (rnd.uniform(0, bumps) if inner else 0)))
    for i in range(n):
        for j in range(n):
            a, b, c, d = grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]
            for tri in (((a, b, c), (a, c, d)) if rnd.random() < .5 else ((a, b, d), (b, c, d))):
                p.face(tri, mix(top, alt, rnd.random() ** 1.5), top_mat or mat)
    return p


def paving(cells, col, alt, base, seed=0, z=0.0, gap=.018, bevel=.012, depth=.03, mat='Stone', edge=None, cap=None):
    """Flat stones (outlines in tile space) set in a bed. Tops sit at z."""
    rnd = random.Random(seed)
    out = Part()
    for cell in cells:
        c = mix(col, alt, rnd.random())
        out += prism(inset(cell, gap), z - depth, z, dark(c, .2), mat, bevel, top=c, edge=edge or light(c, .16))
    return out


def bed(col, z, mat='Ground', sides=None):
    """A plain slab under paving."""
    p = Part()
    p.v = [(-.5, -.5, z), (.5, -.5, z), (.5, .5, z), (-.5, .5, z), (-.5, -.5, SLAB_BOTTOM), (.5, -.5, SLAB_BOTTOM), (.5, .5, SLAB_BOTTOM), (-.5, .5, SLAB_BOTTOM)]
    p.face((0, 1, 2, 3), col, mat)
    for i in range(4):
        j = (i + 1) % 4
        p.face((4 + i, 4 + j, j, i), sides or dark(col, .3), mat)
    return p


def split_square(seed, cuts=3, lo=.34, hi=.66, skew=.05):
    """Breaks the tile into irregular convex stones by straight cuts. The outer edge stays square."""
    rnd = random.Random(seed)
    cells = [rect(1, 1)]
    for _ in range(cuts):
        cells.sort(key=lambda c: -area(c))
        cell = cells.pop(0)
        xs, ys = [q[0] for q in cell], [q[1] for q in cell]
        t, w, h = rnd.uniform(lo, hi), max(xs) - min(xs), max(ys) - min(ys)
        s = rnd.uniform(-skew, skew)
        if w > h: a, b = (min(xs) + w * t - s, -1), (min(xs) + w * t + s, 1)
        else: a, b = (1, min(ys) + h * t - s), (-1, min(ys) + h * t + s)
        cells += [c for c in cut(cell, a, b) if len(c) >= 3]
    return cells


def area(poly): return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(poly, poly[1:] + poly[:1]))) / 2


def clip(poly, a, b):
    """The part of a convex outline left of the line a -> b."""
    side = lambda q: (b[0] - a[0]) * (q[1] - a[1]) - (b[1] - a[1]) * (q[0] - a[0])
    out = []
    for p, q in zip(poly, poly[1:] + poly[:1]):
        sp, sq = side(p), side(q)
        if sp >= 0: out.append(p)
        if sp * sq < 0:
            t = sp / (sp - sq)
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def cut(poly, a, b): return clip(poly, a, b), clip(poly, b, a)


def in_tile(poly):
    for a, b in (((-.5, -.5), (.5, -.5)), ((.5, -.5), (.5, .5)), ((.5, .5), (-.5, .5)), ((-.5, .5), (-.5, -.5))):
        poly = clip(poly, a, b)
        if len(poly) < 3: return []
    return poly


def plot(col, trim, top=None, mat='Stone', trim_mat=None, poly=None, z=None, step=.05, lift=.07, base=None, base_mat=None):
    """The shared shape of a gem plot: a wide foot, a raised pad, and an inlaid ring where the gem goes."""
    z = BUILDABLE_TOP if z is None else z
    base = rgb(base) if base is not None else dark(col, .18)
    out = prism(rect(1, 1), SLAB_BOTTOM, z - lift, base, base_mat or mat, .03, top=base, edge=light(base, .18))
    out += prism(poly or rect(.9, .9, .1), z - lift, z, dark(col, .12), mat, .025, top=top or col, edge=light(col, .3))
    if trim is not None: out += plot_ring(z, trim, top or col, trim_mat or mat)
    return out


def plot_ring(z, col, under, mat='Stone'):
    """The mark of a gem's place. Halfway to the pad's own colour: a board has dozens of empty plots, and in full colour they outshine the gems."""
    return inlay(.28, .325, z, mix(col, under, .5), mat)


def inlay(r0, r1, z, col, mat='Stone', n=12, rise=.014):
    """A thin bright ring let into a flat top."""
    p, c = Part(), rgb(col)
    for r, h in ((r1, z), (r1 - .012, z + rise), (r0 + .012, z + rise), (r0, z)): p.v += [(x, y, h) for x, y in ngon(n, r, 180 / n)]
    for k, tone in enumerate((dark(c, .12), c, dark(c, .12))):
        for i in range(n):
            j = (i + 1) % n
            p.face((k * n + i, k * n + j, k * n + n + j, k * n + n + i), tone, mat)
    return p


# ---------------------------------------------------------------- finishing

_DIRS = None


def _dirs():
    """32 directions over a hemisphere, denser towards the normal."""
    global _DIRS
    if _DIRS is None:
        _DIRS = []
        for i in range(32):
            r, a = math.sqrt((i + .5) / 32), math.pi * (1 + 5 ** .5) * i
            _DIRS.append(Vector((r * math.cos(a), r * math.sin(a), math.sqrt(1 - r * r))))
    return _DIRS


_MATS = {}


def material(role):
    if role in _MATS and _MATS[role].name in bpy.data.materials: return _MATS[role]
    rough, metal, glow = ROLES[role]
    m = bpy.data.materials.new(role)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = rough, metal
    _MATS[role] = m
    return m


def finish(name, part, shade='#2b1d3a', ao=.62, reach=.45, floor=True, keep_bottom=False, max_mats=3, origin=(0, 0, 0), thin=.02):
    """Part -> Blender object: triangles, up to three role materials, and vertex colours with soft shadow baked in."""
    counts = {}
    for f in part.f: counts[f[2]] = counts.get(f[2], 0) + 1
    roles = sorted(counts, key=lambda r: (r != 'Glow', -counts[r]))[:max_mats]
    roles.sort(key=lambda r: (r == 'Glow', -counts[r]))
    plain = next(r for r in roles if r != 'Glow') if any(r != 'Glow' for r in roles) else roles[0]

    bm = bmesh.new()
    col_l, smooth = bm.faces.layers.float_vector.new('c'), {}
    verts = [bm.verts.new(p) for p in part.v]
    for idx, col, role, sm in part.f:
        try: f = bm.faces.new([verts[i] for i in idx])
        except ValueError: continue
        f.material_index = roles.index(role) if role in roles else roles.index(plain)
        f[col_l] = col
        f.smooth = sm
    bm.normal_update()
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.normal_update()
    if not keep_bottom:
        lo = min(v.co.z for v in bm.verts)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -.85 and f.calc_center_median().z < lo + .03], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')

    tree = BVHTree.FromBMesh(bm)
    glow = roles.index('Glow') if 'Glow' in roles else -1
    shade = rgb(shade)
    mesh = bpy.data.meshes.new(name)
    colours = []
    for f in bm.faces:
        base, n, mid = tuple(f[col_l]), f.normal, f.calc_center_median()
        if f.material_index == glow:
            colours += [base] * len(f.loops)
            continue
        tan = n.orthogonal().normalized()
        bit = n.cross(tan)
        for loop in f.loops:
            p = loop.vert.co.lerp(mid, .12) + n * .004
            hidden = 0.0
            for d in _dirs():
                w = tan * d.x + bit * d.y + n * d.z
                hit = tree.ray_cast(p, w, reach)
                far = hit[3] if hit[0] is not None and hit[3] > thin else None  # overlays thinner than this cast no shade
                if floor and w.z < -1e-3:
                    g = -p.z / w.z
                    if 0 <= g < reach and (far is None or g < far): far = g
                if far is not None: hidden += 1 - far / reach
            k = ao * min(1, hidden / len(_dirs()) * 1.5)
            c = mix(base, tuple(a * b * 1.15 for a, b in zip(base, mix(shade, base, .25))), k)
            c = mix(c, (1, 1, 1), .05 * max(0, n.z)) if n.z > 0 else mix(c, shade, .12 * -n.z)
            colours.append(c)
    bmesh.ops.translate(bm, verts=bm.verts, vec=[-o for o in origin])
    order = [f.index for f in bm.faces]
    bm.to_mesh(mesh)
    bm.free()
    for r in roles: mesh.materials.append(material(r))
    layer = mesh.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    for i, c in enumerate(colours): layer.data[i].color_srgb = (*[min(1, max(0, x)) for x in c], 1)
    if 'c' in mesh.attributes: mesh.attributes.remove(mesh.attributes['c'])
    mesh.color_attributes.active_color = mesh.color_attributes['Col']
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = origin
    return obj


def average_colours(objs):
    """Role materials carry the model's mean colour, so a shader that ignores vertex colours still looks right."""
    total = {}
    for o in objs:
        me = o.data
        for poly in me.polygons:
            role = me.materials[poly.material_index].name.split('.')[0]
            t = total.setdefault(role, [np.zeros(3), 0.0])
            for li in poly.loop_indices:
                t[0] += np.array(me.color_attributes['Col'].data[li].color[:3]) * poly.area / 3
            t[1] += poly.area
    return {r: tuple(t[0] / max(t[1], 1e-9)) for r, t in total.items()}


def export(objs, path):
    """Writes one FBX. Vertex colours are stored sRGB-encoded; the axes are baked so Unity shows rotation 0 and scale 1."""
    for role, c in average_colours(objs).items():
        b = material(role).node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*c, 1)
        b.inputs['Emission Color'].default_value = (*c, 1)
        b.inputs['Emission Strength'].default_value = ROLES[role][2]
    for o in bpy.context.scene.objects: o.select_set(o in objs)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='FACE', colors_type='SRGB', prioritize_active_color=True,
        use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False, path_mode='STRIP', use_custom_props=False)


def wipe():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _MATS.clear()
