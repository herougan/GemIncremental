"""Body parts shared by many enemies: feet, legs, arms, wings, serpents. Each adds correctly named, correctly
pivoted parts to a Model. +X is the creature's right."""
import math
import json, os
import kit
from kit import *

REG = {}
BUDGET = dict(common=1500, special=2000, elite=3000, boss=4000)
_DATA = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Docs/content/enemies.json')))
ROLE = {e['id']: e['role'] for e in _DATA['enemies']}


def enemy(id_, h, motion, **extra):
    """Registers a builder. h is the finished height, motion the hint for the game's code animation."""
    def deco(fn):
        def make():
            """Builds it, coarser each time until it is inside its triangle budget."""
            for d in (1., .93, .86, .8, .74, .68):
                kit.DETAIL = d
                m = Model(id_, motion)
                m.notes.update(extra)
                fn(m)
                if fn.__module__.split('.')[-1] not in ('forest', 'orchard') and id_ not in ('cactus_walker', 'missile_bush'): m.rename('Leaf', 'Cloth')
                m.fit(h).cull().tidy()
                if sum(g.tris() for g in m.p.values()) <= BUDGET[ROLE[id_]]: break
            kit.DETAIL = 1.
            m.detail = d
            return m
        REG[id_] = make
        return fn
    return deco


# ---------------------------------------------------------------- feet, legs, arms
def shoe(rx, ry, h, c, m='Skin', seg=9, fwd=.25):
    """A rounded foot with a flat sole, heel at the origin."""
    g = lathe([(.92, 0), (1, .28), (.82, .72), (.42, .98), (0, 1.04)], seg, c, m)
    return g.scale(rx, ry, h).at(0, ry * fwd * 2, 0)


def claws(rx, ry, h, c, n=3, m='Bone', y=None, r=None):
    """Toe claws for a foot of this size, pointing forward."""
    r = r or rx * .28
    y = ry * 1.35 if y is None else y
    g = None
    for i in range(n):
        u = 0 if n == 1 else -1 + 2 * i / (n - 1)
        g = cone(r, r * 2.6, 5, c, m).rot(x=-80, z=-u * 14).at(u * rx * .62, y - abs(u) * ry * .12, h * .34) + g
    return g


def legs(m, x, hip, r0, r1, c, foot=(.08, .12, .08), fc=None, y=0, footy=0, footx=None, role='Skin', frole=None, knee=None, seg=7,
         claw=None, nclaw=3, extra=None):
    """Two standing legs. x: half stance, hip: height of the pivot."""
    footx = x if footx is None else footx
    top, bot = (x, y, hip), (footx, footy, foot[2] * .55)
    g = limb(top, bot, r0, r1, seg, c, role, mid=knee, n=4, ends=(.5, .3))
    if foot[0]:
        g += shoe(*foot, fc or c, frole or role).at(footx, footy, 0)
        if claw: g += claws(*foot, claw, nclaw).at(footx, footy, 0)
    if extra: g += extra
    m.both('Leg', g, top)


def fist(p, r, c, m='Skin', side=1, thumb=True, seg=8):
    g = ball((r, r * 1.05, r * .95), seg, 6, c, m)
    if thumb: g += ball(r * .45, 5, 4, c, m).at(-side * r * .55, r * .75, r * .35)
    return g.at(*p)


def arm(m, side, sh, hand, r0, r1, c, elbow=None, hr=.07, hc=None, role='Skin', hrole=None, item=None, thumb=True, seg=7, cuff=None, parent=None):
    """One arm; side 1 is right (+X). Points are given for the right side and mirrored for the left."""
    f = lambda p: (p[0] * side, p[1], p[2])
    g = limb(f(sh), f(hand), r0, r1, seg, c, role, mid=f(elbow) if elbow else None, n=4, ends=(.6, .2))
    if hr: g += fist(f(hand), hr, hc or c, hrole or role, side, thumb)
    if cuff:
        a, b = Vector(f(elbow or sh)), Vector(f(hand))
        d = (b - a).normalized()
        g += cyl(r1 * 1.45, r1 * 1.1, 8, r1 * .2, cuff, hrole or role).aim(d).at(*(b - d * (hr + r1 * .5)))
    if item: g += item
    m.add('ArmR' if side > 0 else 'ArmL', g, f(sh), parent)


def quadlegs(m, xf, yf, zf, xb, yb, zb, r0, r1, c, paw=(.06, .08, .06), pc=None, role='Skin', claw=None, bend=.06, seg=6, rb=None, prole=None, hoof=False):
    """Four legs. Knees bend back at the front, hocks bend back behind."""
    for tag, x, y, z, k, r in (('F', xf, yf, zf, bend * .4, r0), ('B', xb, yb, zb, -bend, rb or r0 * 1.15)):
        g = limb((x, y, z), (x, y - (0 if tag == 'F' else bend * .35), paw[2] * .5), r, r1, seg, c, role, mid=(x * 1.04, y + (k if tag == 'F' else bend * .7), z * .55), n=4, ends=(.5, .2))
        yy = y - (0 if tag == 'F' else bend * .35)
        if hoof: g += lathe([(1, 0), (.95, .5), (.7, 1)], 8, pc or c, prole or role).scale(*paw).at(x, yy, 0)
        else: g += shoe(*paw, pc or c, prole or role, seg=8, fwd=.18).at(x, yy, 0)
        if claw: g += claws(*paw, claw, 3, y=paw[1] * 1.1).at(x, yy, 0)
        m.add(f'Leg{tag}R', g, (x, y, z)); m.add(f'Leg{tag}L', g.mirror(), (-x, y, z))


def buglegs(m, c, z=.2, x0=.08, reach=.26, ys=(.14, 0, -.14), yf=(.24, .02, -.24), r=.022, knee=.14, role='Shell', foot=None, seg=5):
    """Six legs in two tripods: LegR holds right-front, left-middle, right-back; LegL the others."""
    for name, sg in (('LegR', 1), ('LegL', -1)):
        g = None
        for i in range(3):
            s = sg * (1 if i != 1 else -1)
            a = (s * x0, ys[i], z); k = (s * (x0 + reach * .55), (ys[i] + yf[i]) / 2, z + knee); f = (s * (x0 + reach), yf[i], 0)
            g = tube([a, k, f], [r, r * 1.25, r * .45], seg, c, role, (0, .4)) + g
            if foot: g += ball(r * 1.3, 5, 4, foot, role).at(f[0], f[1], r * .8)
        m.add(name, g, (0, 0, z))


# ---------------------------------------------------------------- wings and tails
def batwing(span, drop, c, bone, n=3, rise=.18, t=.012, role='Skin', brole='Skin', br=.016):
    """Right wing in the XZ plane, shoulder at the origin, opening towards +X."""
    tip = (span, rise)
    tips = []
    for i in range(n + 1):
        u = i / n
        a = math.radians(18 - 112 * u)
        L = span * (1.02 - .42 * u)
        tips.append((L * math.cos(a), rise * .4 + L * math.sin(a) * drop / span))
    wrist = (span * .42, rise * 1.35)
    o = [(0, .03), wrist, tips[0]]
    for a, b in zip(tips, tips[1:]):
        mx, mz = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        o.append((mx * .8 + wrist[0] * .2, mz * .72 + wrist[1] * .28)); o.append(b)
    o.append((0, -drop * .35))
    g = plate(o, t, t * .3, c, role)
    w3 = (wrist[0], 0, wrist[1])
    g += tube([(0, 0, .0), w3], [br * 1.5, br * 1.2], 5, bone, brole, (.3, .3))
    for q in tips[:-1]: g += tube([w3, (q[0] * 1.01, 0, q[1] * 1.01)], [br, br * .4], 4, bone, brole, (0, .5))
    g += cone(br * 1.2, br * 5, 5, '#f4ead2', 'Bone' if brole == 'Bone' else brole).at(*w3)
    return g


def featherwing(span, c, tipc, n=5, chord=.3, rise=.16, t=.022, role='Skin', arm=None):
    """Right wing of overlapping chunky feathers, shoulder at the origin."""
    g = tube([(0, 0, 0), (span * .45, 0, rise), (span * .72, 0, rise * .75)], [.05 * span / .4, .045 * span / .4, .02 * span / .4], 6, arm or c, role, (.3, .6))
    for i in range(n):
        u = i / (n - 1)
        a = math.radians(8 - 88 * u)
        x0 = span * (.66 - .56 * u); z0 = rise * (.8 - .45 * abs(u - .4))
        L = chord * (1.25 - .35 * u)
        p1 = (x0 + L * math.cos(a), -.012 * i, z0 + L * math.sin(a))
        g += blade([(x0, -.012 * i, z0), ((x0 + p1[0]) / 2, -.012 * i, (z0 + p1[2]) / 2), p1], [.05 * chord / .3, .062 * chord / .3, .03 * chord / .3], t, mix(c, tipc, .25 + .75 * u) if i % 2 else tipc, role, up=(0, 1, 0))
    return g


def bugwing(L, w, c, vein=None, t=.012, role='Shell', n=5):
    """Oval insect wing along +X from the origin, flat in XY."""
    pts = [(L * i / (n - 1), 0, 0) for i in range(n)]
    g = blade(pts, [w * .25, w * .8, w, w * .8, w * .2], t, c, role, up=(0, 0, 1), ends=(0, .6), smooth=True)
    if vein: g += tube([(0, 0, t * .6), (L * .82, 0, t * 1.1)], [t * .7, t * .4], 4, vein, role)
    return g


def serpent(m, path, rad, n, col, belly=None, seg=8, role='Skin', flat=1., per=3, tail=True, deco=None, overlap=.35):
    """Chain of body segments Seg1..n behind the head (Seg1 is next to it), then Tail. path runs from neck to
    tail tip; rad(u) gives the radius, col(i) the colour. deco(i, point, direction, radius) may add ornament."""
    N = n * per + 1
    P = spline(path, N)
    r = lambda u: rad(u)
    for i in range(n):
        a, b = i * per, (i + 1) * per
        pts = [Vector(P[j]) for j in range(a, b + 1)]
        rr = []
        for k, j in enumerate(range(a, b + 1)):
            u = j / (N - 1)
            t = k / per
            rr.append(r(u) * (1 + .16 * math.sin(math.pi * min(1, t * 1.25))) * (.94 if k else .9))
        last = i == n - 1 and tail
        c = col(i)
        g = tube(pts, [(q, q * flat) for q in rr], seg, c, role, (.45, .5 if not last else 1.6))
        if belly:
            ctr = [Vector(p) for p in pts]
            def f(x, y, z, old):
                q = Vector((x, y, z)); k = min(range(len(ctr)), key=lambda j: (ctr[j] - q).length)
                d = q - ctr[k]
                t = (ctr[min(k + 1, len(ctr) - 1)] - ctr[max(k - 1, 0)]).normalized()
                # a reared-up stretch shows its belly forward, the rest keeps it on the ground
                w = Vector((0, 1, 0)) if abs(t.z) > .62 else Vector((0, 0, -1))
                w = (w - t * w.dot(t)).normalized()
                return belly if d.dot(w) > .5 * d.length else None
            g.paint(f)
        mid = pts[len(pts) // 2]
        d = (pts[0] - pts[-1]).normalized()
        if deco:
            e = deco(i, mid, d, r((a + b) / 2 / (N - 1)))
            if e: g += e
        m.add('Tail' if last else f'Seg{i + 1}', g, tuple(pts[0] if last else mid), '')
