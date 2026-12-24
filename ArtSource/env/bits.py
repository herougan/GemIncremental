"""Shared set dressing: things several zones need in their own colours."""
from kit import *


def arch(w, h, n=6, spring=.55):
    """Outline (x, z) of a round-headed opening standing on z = 0, counter-clockwise seen from the front (-Y)."""
    s = h * spring
    return [(-w / 2, 0), (w / 2, 0)] + [(w / 2 * math.cos(math.radians(a)), s + (h - s) * math.sin(math.radians(a))) for a in np.linspace(0, 180, n + 1)]


def panel(outline, cols, mat='Glow', shrink=.0, centre=None, y=0.0, depth=0.0):
    """An upright sheet facing the front, in concentric bands from the rim (first colour) to the middle (last)."""
    p, n = Part(), len(outline)
    cx, cz = centre or (sum(q[0] for q in outline) / n, sum(q[1] for q in outline) / n)
    k = len(cols)
    for i in range(k):
        t = 1 - (1 - shrink) * i / k
        p.v += [(cx + (x - cx) * t, y + depth * i / k, cz + (z - cz) * t) for x, z in outline]
    for i in range(k):
        if i == k - 1: p.face(range(i * n, i * n + n), cols[i], mat)
        else:
            for a in range(n):
                b = (a + 1) % n
                p.face((i * n + a, i * n + b, i * n + n + b, i * n + n + a), cols[i], mat)
    return p


def slab(outline, y0, y1, col, mat='Stone', bevel=.02, **kw):
    """An upright solid cut from an (x, z) outline, front face at y0 (the nearer one)."""
    return prism(outline, 0, y1 - y0, col, mat, bevel, **kw)._map(lambda x, y, z: (x, y1 - z, y))


def beam(a, b, w, d, col, mat='Wood', bevel=.012, roll=0.0):
    """A straight bar from a to b."""
    a, b = Vector(a), Vector(b)
    p = box(w, d, (b - a).length, col, mat, bevel, bottom=True).rz(roll)
    q = Vector((0, 0, 1)).rotation_difference((b - a).normalized())
    return p._map(lambda x, y, z: tuple(q @ Vector((x, y, z)) + a))


def crystal(r, h, col, n=6, mat='Ice', phase=0.0, tip=.62, core=None):
    c = rgb(col)
    return lathe([(r * .72, 0), (r, h * tip), (0, h)], n, c, mat, phase, cols=[mix(dark(c, .25), core or c, .5), light(c, .35)])


def candle(h, r=.035, wax='#f1e3c4', flame='#ffc861', n=6):
    out = lathe([(r * 1.25, 0), (r, h * .3), (r * .9, h), (0, h - r * .3)], n, wax, 'Wax')
    return out + lathe([(0, h), (r * .75, h + r * 1.1), (0, h + r * 3.4)], 5, flame, 'Glow', cols=[mix(flame, '#ff7a2a', .5), light(flame, .4)])


def crate(w, h, plank, frame, mat='Wood', d=None):
    d = d or w
    t = w * .13
    out = box(w - t, d - t, h - t * .4, plank, mat, .01)
    for x in (-1, 1):
        for y in (-1, 1): out += box(t, t, h, frame, mat, t * .25).at(x * (w - t) / 2, y * (d - t) / 2)
    for y in (-1, 1):
        out += box(w - 2 * t, t, t, frame, mat, t * .25).at(0, y * (d - t) / 2, h - t) + box(w - 2 * t, t * .9, t, frame, mat, 0).at(0, y * (d - t) / 2, 0)
    for x in (-1, 1):
        out += box(t, d - 2 * t, t, frame, mat, t * .25).at(x * (w - t) / 2, 0, h - t) + box(t * .9, d - 2 * t, t, frame, mat, 0).at(x * (w - t) / 2, 0, 0)
    return out


def barrel(r, h, col, band, n=10, mat='Wood', band_mat='Metal'):
    c, b = rgb(col), rgb(band)
    out = lathe([(r * .82, 0), (r * .97, h * .22)], n, dark(c, .1), mat) + lathe([(r * 1.0, h * .2), (r * 1.03, h * .3)], n, b, band_mat)
    out += lathe([(r * .99, h * .3), (r * 1.0, h * .7)], n, c, mat) + lathe([(r * 1.03, h * .7), (r * 1.0, h * .8)], n, b, band_mat)
    return out + lathe([(r * .97, h * .78), (r * .82, h), (r * .72, h), (r * .7, h - .02), (0, h - .02)], n, c, mat, cols=[dark(c, .05), light(c, .25), dark(c, .2), light(c, .1)])


def jar(r, h, col, band=None, n=9, mat='Stone', lid=None):
    c, b = rgb(col), rgb(band or light(col, .2))
    prof = [(r * .55, 0), (r * .98, h * .35), (r, h * .5), (r * .85, h * .68), (r * .45, h * .82), (r * .42, h * .9), (r * .6, h)]
    out = lathe(prof + [(r * .45, h), (0, h * .9)], n, c, mat, cols=[dark(c, .12), c, b, c, dark(c, .1), light(c, .1), light(c, .25), dark(c, .6)])
    if lid: out += lathe([(r * .62, h), (r * .5, h * 1.08), (0, h * 1.16)], n, lid, mat)
    return out


def pillar(r, h, col, trim, n=10, mat='Stone', trim_mat=None, flutes=False):
    t = trim_mat or mat
    out = box(r * 2.7, r * 2.7, r * .5, trim, t, r * .12, cut=r * .3)
    out += lathe([(r * 1.2, r * .5), (r * 1.2, r * .7), (r, r * .9)], n, light(col, .1), mat)
    if flutes: out += prism(star(n, r, r * .86), r * .9, h - r * .8, col, mat, 0, taper=.9)
    else: out += lathe([(r, r * .9), (r * .9, h - r * .8)], n, col, mat)
    out += lathe([(r * .9, h - r * .8), (r * 1.25, h - r * .45)], n, light(trim, .1), t)
    return out + box(r * 2.7, r * 2.7, r * .45, trim, t, r * .12, cut=r * .2).at(0, 0, h - r * .45)


def spill(n, r, make, seed=0, lo=0.0):
    """Scatters n small parts over a disc; make(rnd, i) returns one standing on z = 0."""
    rnd, out = random.Random(seed), Part()
    for i in range(n):
        a, k = math.pi * (1 + 5 ** .5) * i + rnd.uniform(-.4, .4), lo + (r - lo) * math.sqrt((i + .6) / n)
        out += make(rnd, i).at(k * math.cos(a), k * math.sin(a), 0)
    return out


def pebble(rnd, w, col, mat='Stone', h=.6):
    return chunk(w, w * rnd.uniform(.75, 1.1), w * h, col, rnd.randrange(999), pts=9, bevel=w * .1, mat=mat).rz(rnd.uniform(0, 360))


def flat_stone(rnd, r, col, h=.02, n=6, mat='Stone'):
    """A stepping stone barely proud of the path."""
    poly = [(x * rnd.uniform(.8, 1.05), y * rnd.uniform(.8, 1.05)) for x, y in ngon(n, r, rnd.uniform(0, 60))]
    return prism(poly, -.01, h, dark(col, .15), mat, min(.012, h * .6), top=col, edge=light(col, .2))


def flower(h, r, petal, eye, stem='#5d8f3a', n=5, mat='Leaf'):
    out = tube([(0, 0, 0), (0, 0, h)], .012, 3, stem, 'Leaf', caps=False)
    return out + prism(star(n, r, r * .5), h, h + r * .3, petal, mat, r * .12, top=petal) + ball(r * .3, eye, mat, 0).at(0, 0, h + r * .3)


def flame(r, h, cols=('#ff5a1f', '#ffa52e', '#ffe58a'), n=6, twist=20):
    out = lathe([(r * .5, 0), (r, h * .28), (r * .55, h * .62), (0, h)], n, cols[0], 'Glow', cols=[cols[1], cols[0], cols[0]])
    return out.rz(twist) + lathe([(r * .7, h * .3), (0, h * .78)], n, cols[2], 'Glow').at(0, -r * .35, 0) + lathe([(r * .8, h * .18), (0, h * .62)], 5, cols[1], 'Glow').at(-r * .4, r * .1, 0)


def chain(a, b, n, r, col, mat='Metal', sag=.1):
    """Links as alternating flat lozenges."""
    a, b, out = Vector(a), Vector(b), Part()
    for i in range(n):
        q = a.lerp(b, (i + .5) / n)
        q.z -= sag * math.sin(math.pi * (i + .5) / n)
        out += box(r * 1.9, r * .7, r * 2.4, col, mat, r * .25, bottom=True).at(0, 0, -r * 1.2).rz(90 * (i % 2)).at(*q)
    return out


def strokes(seed, n, col, z=.004, w=.012, mat='Stone', sway=.08, length=.42):
    """Thin wandering bands painted on a flat top: marble veins, light on a sea bed."""
    rnd, out = random.Random(seed), Part()
    for _ in range(n):
        r, l = rnd.uniform(-.24, .24), length * rnd.uniform(.7, 1)
        pts = [(x * l, r + rnd.uniform(-sway, sway)) for x in (-1, -.3, .35, 1)]
        p = Part()
        for i, (x, y) in enumerate(pts): p.v += [(x, y - (w if 0 < i < 3 else w * .15), z), (x, y + (w if 0 < i < 3 else w * .15), z)]
        for i in range(3): p.face((i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1), col, mat)
        out += p.rz(rnd.choice((0, 0, 90)) + rnd.uniform(-10, 10)).scale(.95, .95, 1)
    return out
