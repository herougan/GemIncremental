"""Sunken Desert: turquoise, lapis, maroon and bone against ochre."""
from bodies import *


@enemy('sand_scarab', .52, 'scuttle')
def _(m):
    c, dk, gold = '#1fb5a8', '#1b3f6e', '#ffc83a'
    b = None
    for s in (1, -1): # two wing cases with a gold seam
        q = dome((.21, .3, .22), 12, 4, c, 'Shell').at(0, -.06, .15)
        keep = [i for i, f in enumerate(q.f) if q.v[list(f)].mean(0)[0] * s > 0]
        q.f, q.c, q.m, q.s = [[l[i] for i in keep] for l in (q.f, q.c, q.m, q.s)]
        b = q.at(s * .012, 0, 0).rot(z=s * 5) + b
    b += ball((.21, .29, .08), 12, 5, dk, 'Shell').at(0, -.05, .15)
    b += tube([(0, .14, .3), (0, .02, .375), (0, -.14, .36), (0, -.31, .22)], [.012, .02, .018, .008], 5, gold, 'Shell')
    b += dome((.17, .1, .16), 10, 3, mix(c, dk, .5), 'Shell').rot(x=-20).at(0, .17, .16)
    # it carries its own little sun
    sun = lathe([(.085, -.02), (.1, 0), (.085, .02)], 12, gold, 'Shell') + fan(8, lambda i, a: cone(.026, .06, 4, '#ff8a3a', 'Shell').rot(y=90).at(.1, 0, 0).rot(z=a))
    b += sun.rot(x=-62).at(0, -.05, .47) + cyl(.018, .1, 6, 0, gold, 'Shell').at(0, -.05, .33)
    for s in (1, -1):
        for y, z in ((-.02, .27), (-.17, .24)): b += ball((.03, .04, .02), 6, 4, '#8fffe0', 'Shell').rot(y=s * 42).at(s * .145, y, z + .02)
    m.add('Body', b, (0, 0, .15))
    h = ball((.11, .09, .09), 9, 6, dk, 'Shell').at(0, .28, .16)
    h += plate([(-.1, 0), (.1, 0), (.12, .06), (.07, .045), (.05, .1), (0, .06), (-.05, .1), (-.07, .045), (-.12, .06)], .025, .006, gold, 'Shell').rot(x=-62).at(0, .33, .15)
    h += sum((eye((s * .065, .32, .215), .052, lid=.34, tilt=20, skin=dk, size=.55, side=s, seg=8) for s in (1, -1)), None)
    m.add('Head', h, (0, .22, .16))
    buglegs(m, dk, .13, .12, .2, (.14, -.02, -.18), (.24, .0, -.26), .022, .07)


@enemy('dune_viper', .62, 'slither', burrow=True)
def _(m):
    c, b2, cr = '#b0304f', '#7a1c46', '#ffe3b0'
    h = tube([(0, .1, .43), (0, .2, .45), (0, .32, .44), (0, .44, .4), (0, .53, .355)], [(.07, .07), (.125, .1), (.135, .09), (.12, .045), (.09, .012)], 10, c, p=2.2)
    h.paint(lambda x, y, z, o: cr if z < .395 and y < .42 else ('#4a3a5c' if y > .42 else None)) # a shovel for a snout
    h += tube([(-.12, .4, .435), (0, .43, .44), (.12, .4, .435)], .016, 5, '#8d93b8')
    h += eyes(h, .085, .485, .055, c='#ffe45a', slit=.35, lid=.4, tilt=30, skin=b2, size=.6, sink=-.1).at(0, -.12, .02)
    for s in (1, -1): h += tube([(s * .085, .2, .52), (s * .11, .16, .61), (s * .1, .1, .67)], [.035, .025, .002], 6, cr)
    for s in (1, -1): h += cone(.016, .07, 5, '#fff8e2').rot(x=180).at(s * .06, .36, .39)
    h += tube([(0, .4, .385), (0, .5, .33), (.03, .58, .3)], [.012, .01, .004], 4, '#3fd0c0') + tube([(0, .5, .33), (-.03, .58, .31)], [.01, .004], 4, '#3fd0c0')
    m.add('Head', h, (0, .1, .43), '')
    path = [(0, .1, .42), (.02, .06, .28), (.05, .08, .12), (.0, .02, .065), (-.2, -.08, .065), (-.2, -.28, .065), (.05, -.34, .06), (.24, -.42, .06), (.2, -.6, .05), (.02, -.68, .06), (-.08, -.74, .12)]
    def deco(i, p, d, r):
        if i > 5 or i < 1: return None
        return ball((r * .7, r * .9, r * .3), 6, 4, '#3fd0c0').at(p.x, p.y, p.z + r * .95) if p.z < .15 else None
    serpent(m, path, lambda u: .078 * (1 - u) ** .55 + .014, 8, lambda i: c if i % 2 else b2, cr, 7, deco=deco, per=2)
    # the rattle is a tiny hourglass
    t = Vector((-.08, -.74, .12))
    m.p['Tail'] += lathe([(.03, 0), (.032, .012), (.008, .045), (.032, .078), (.03, .09)], 7, '#ffd23a').rot(x=35).at(*t)


@enemy('cactus_walker', .95, 'waddle')
def _(m):
    c, dk, pk, sp = '#2f9d7a', '#1c6a66', '#ff5f9a', '#fff2d0'
    def ribbed(prof, seg, k):
        g = lathe(prof, seg, c, 'Leaf')
        g.map(lambda x, y, z: (x * (1 + k * math.cos(seg / 2 * math.atan2(y, x))), y * (1 + k * math.cos(seg / 2 * math.atan2(y, x))), z))
        return g
    b = ribbed([(0, .14), (.14, .15), (.2, .28), (.215, .45), (.2, .62), (.14, .76), (.06, .82), (0, .83)], 18, .06)
    body = ball((.215, .215, .4), 18, 10).at(0, 0, .45)
    for i in range(9):
        a = math.radians(40 * i + 20)
        for z in (.3, .47, .64):
            if abs(math.sin(a / 2)) < .45 and z > .3: continue
            d = Vector((math.sin(a), math.cos(a), 0)); r = .21 * math.sin(math.acos(min(1, abs(z - .45) / .42)))
            b += cone(.014, .085, 4, sp, 'Leaf').aim(d + Vector((0, 0, (z - .45) * 1.6))).at(d.x * r, d.y * r, z)
    b += eyes(body, .085, .57, .078, lid=.4, tilt=26, skin=dk, size=.48, sink=.1)
    b += band(body, [(-.1, .01), (-.05, .02), (0, .018), (.05, .02), (.1, .01)], [(-.1, -.03), (-.05, -.045), (0, -.045), (.05, -.045), (.1, -.03)], (0, .43), '#2a1a34', 'Leaf', lift=.02)
    b += teeth(body, [(-.07, .445), (-.023, .45), (.023, .45), (.07, .445)], .035, .017, sp, m='Leaf', lift=.02) + teeth(body, [(-.047, .39), (0, .388), (.047, .39)], .035, .017, sp, up=True, m='Leaf', lift=.02)
    for i in range(7): # the flower it is touchy about
        a = 360 * i / 7
        b += blade([(0, 0, 0), (.06, 0, .05), (.12, 0, .06)], [.02, .042, 0], .015, pk if i % 2 else '#ff8fb8', 'Leaf').rot(z=a).at(.03, .03, .82)
    b += ball(.035, 7, 5, '#ffd23a', 'Leaf').at(.03, .03, .85)
    m.add('Body', b, (0, 0, .15))
    for s, el, tp in ((1, (.36, .0, .42), (.37, .02, .72)), (-1, (.34, .02, .34), (.36, .04, .56))):
        g = tube(spline([(s * .16, 0, el[2] + .02), (s * (el[0] - .04), el[1], el[2] - .02), (s * tp[0], tp[1], el[2] + .12), (s * tp[0], tp[1], tp[2])], 7), [.075, .08, .085, .09, .09, .085, .06], 9, c, 'Leaf', (.5, .8))
        for i in range(6):
            a = math.radians(60 * i); d = Vector((math.cos(a), math.sin(a), .15))
            g += cone(.013, .075, 4, sp, 'Leaf').aim(d).at(s * tp[0] + d.x * .08, tp[1] + d.y * .08, el[2] + .17 + (i % 2) * .09)
        g += cone(.013, .08, 4, sp, 'Leaf').aim((s * .3, 0, 1)).at(s * tp[0], tp[1], tp[2] + .06)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .17, 0, el[2] + .02))
    legs(m, .1, .2, .07, .06, dk, foot=(.1, .13, .075), fc='#8a4a2e', role='Leaf', footx=.12)


@enemy('vulture', .78, 'flap', hover=.6)
def _(m):
    c, dk, pk, cr = '#6a2348', '#3f1a3a', '#ff9a8a', '#fff0dc'
    b = ball((.16, .24, .17), 11, 7, c, 'Leaf').rot(x=18).at(0, -.04, .3)
    for i in range(3): b += blade([(( i - 1) * .06, -.22, .27), ((i - 1) * .1, -.36, .26), ((i - 1) * .14, -.47, .3)], [.05, .065, .04], .025, [dk, c, dk][i], 'Leaf')
    for i in range(12): # the ruff
        a = TAU * i / 12; d = Vector((math.cos(a), 0, math.sin(a)))
        o = Vector((0, .15, .42))
        b += blade([o + d * .05, o + d * .13 + Vector((0, .01, 0)), o + d * .2 + Vector((0, -.05, 0))], [.05, .06, .02], .04, cr if i % 2 else '#e8cbb8', 'Leaf', up=(0, 1, 0))
    for s in (1, -1): b += limb((s * .07, -.02, .17), (s * .08, .06, .06), .03, .02, 5, '#ffb52e', 'Leaf') + sum((cone(.014, .07, 4, '#ffb52e', 'Leaf').rot(x=-115, z=a).at(s * .08, .06, .06) for a in (-30, 0, 30)), None)
    m.add('Body', b, (0, 0, .33))
    h = tube([(0, .14, .42), (0, .25, .4), (0, .31, .47), (0, .31, .56)], [.05, .042, .045, .06], 8, pk)
    h += ball((.1, .115, .095), 10, 7, pk).at(0, .34, .62)
    h += tube([(0, .42, .62), (0, .54, .61), (0, .61, .55), (0, .605, .47)], [(.055, .05), (.042, .045), (.03, .032), (.004, .004)], 7, '#ffb52e') + tube([(0, .42, .575), (0, .52, .555)], [(.045, .02), (.02, .012)], 6, '#d9801e')
    # flying goggles, pushed down: business
    h += torus(.102, .018, 12, 4, '#5a3424', 'Leaf').rot(x=12).at(0, .33, .645)
    for s in (1, -1):
        h += eye((s * .055, .405, .65), .056, (0, -6), lid=.4, tilt=30, skin='#d96a5a', size=.4, side=s, seg=8) + torus(.056, .015, 9, 4, '#3fd0c0').rot(x=84, z=-s * 14).at(s * .058, .428, .652)
    for i in range(3): h += tube([(0, .3 - i * .03, .7), (.01 * (i - 1), .24 - i * .04, .76), (.03 * (i - 1), .2 - i * .05, .74)], [.01, .008, .003], 4, dk)
    m.add('Head', h, (0, .16, .42))
    m.both('Wing', featherwing(.36, c, dk, 5, .23, .16, .024, 'Leaf').at(.1, .02, .38), (.1, .02, .38))


@enemy('mummy', .92, 'shamble')
def _(m):
    c, sh, dk, tq = '#f7ecd4', '#cdb8a0', '#4a1a3a', '#3fe0d0'
    def wraps(path, R, n, seg=9, skip=()):
        """Overlapping bandage rings round a limb, slightly askew."""
        g = None
        P = [Vector(p) for p in spline(path, n)]
        for i, p in enumerate(P):
            if i in skip: continue
            d = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized()
            d = (d + Vector((.22 * math.sin(i * 2.1), .18 * math.cos(i * 1.7), 0))).normalized()
            r = R(i / (n - 1))
            L = (P[-1] - P[0]).length / n * .82
            g = lathe([(r[0] * .97, -L), (r[0] * 1.05, 0), (r[0] * .96, L)], seg, c if i % 2 else mix(c, sh, .5), 'Leaf', sy=r[1] / r[0], caps=False).aim(d).at(*p) + g
        return g
    b = lathe([(0, .24), (.13, .25), (.17, .4), (.18, .5), (.1, .6), (0, .62)], 9, dk, sy=.75)
    b += wraps([(0, 0, .27), (0, 0, .42), (0, 0, .57)], lambda u: (.15 + .05 * math.sin(u * 2.2), .115 + .04 * math.sin(u * 2.2)), 6, 10)
    b += tube([(-.14, .06, .4), (0, .16, .43), (.16, .05, .5)], [(.012, .03)] * 3, 5, c, 'Leaf') + tube([(.1, -.1, .3), (.2, -.2, .2), (.17, -.3, .06), (.24, -.42, .02)], [(.03, .008), (.032, .008), (.03, .008), (.02, .006)], 4, c, 'Leaf', up=(1, 0, 0))
    m.add('Body', b, (0, 0, .28))
    h = ball((.16, .15, .17), 10, 7, dk).at(0, .02, .74)
    h += wraps([(0, .02, .61), (0, .02, .74), (0, .02, .89)], lambda u: (.09 + .095 * math.sin(math.pi * (.12 + .76 * u)), .085 + .09 * math.sin(math.pi * (.12 + .76 * u))), 6, 10, skip=(3,))
    h += ball((.1, .1, .05), 8, 4, c, 'Leaf').at(0, .02, .9)
    # one eye out, one behind a cross of linen; the grin is a gap
    h += eye((-.07, .125, .76), .068, (0, 0), c=tq, pupil='#12304a', size=.36, m='Glow', lid=0, side=-1)
    for a in (40, -40): h += box(.13, .02, .035, .006, c, 'Leaf').at(0, 0, -.017).rot(y=a).at(.075, .175, .765)
    h += tube([(.05, -.1, .86), (.12, -.22, .9), (.1, -.34, .82)], [(.028, .008), (.03, .008), (.02, .006)], 4, c, 'Leaf', up=(0, 0, 1))
    m.add('Head', h, (0, 0, .62))
    for s, z1 in ((1, .52), (-1, .46)):
        p = [(s * .19, 0, .53), (s * .24, .13, z1 - .02), (s * .2, .33, z1)]
        g = tube(p, [.04, .036, .034], 6, dk) + wraps(p, lambda u: (.056 - .008 * u, .056 - .008 * u), 5, 7, skip=(3,) if s < 0 else ())
        g += fist((s * .2, .37, z1), .055, c, 'Leaf', s) + tube([(s * .2, .33, z1 - .02), (s * .22, .33, z1 - .14), (s * .19, .36, z1 - .24)], [(.024, .007), (.024, .007), (.014, .006)], 4, c, 'Leaf', up=(0, 1, 0))
        m.add('ArmR' if s > 0 else 'ArmL', g, p[0])
    g = tube([(.09, 0, .3), (.1, .0, .08)], [.05, .045], 6, dk) + wraps([(.09, 0, .27), (.1, 0, .1)], lambda u: (.066, .066), 3, 8) + shoe(.075, .11, .075, c, 'Leaf').at(.1, 0, 0) + torus(.066, .014, 8, 4, sh, 'Leaf').scale(1, 1.2, 1).at(.1, .05, .045)
    m.both('Leg', g, (.09, 0, .3))


@enemy('dust_djinn', .98, 'hover')
def _(m):
    d1, d2, jar, tq = '#9a7ae8', '#c9b4ff', '#c2552e', '#2fc4b8'
    # a whirl of violet dust wearing the jar it was sold in
    b = None
    for i in range(6):
        u = i / 5
        r = .05 + .2 * u ** .8
        z = .04 + .44 * u
        off = (.05 * math.sin(i * 1.5) * (1 - u), .05 * math.cos(i * 1.5) * (1 - u))
        g = lathe([(r * .5, -.035), (r * .95, -.03), (r * 1.08, .01), (r * .85, .045), (r * .4, .04)], 12, mix(d1, d2, (i % 2) * .7), 'Skin')
        b = g.rot(x=8 * math.sin(i * 2), y=8 * math.cos(i * 2)).at(off[0], off[1], z) + b
    b += tube([(.1, .1, .08), (.19, .02, .12), (.14, -.14, .16), (-.04, -.2, .2), (-.2, -.08, .24), (-.23, .12, .28)], [.006, .022, .026, .026, .022, .004], 5, d2)
    b += tube([(-.2, .18, .3), (.02, .3, .34), (.24, .16, .38), (.3, -.06, .42)], [.004, .022, .022, .004], 5, d2)
    for x, y, z, r in ((.3, .1, .2, .03), (-.28, -.12, .36, .035), (-.2, .22, .12, .025), (.26, -.2, .3, .025)): b += ball(r, 5, 4, '#ffd98a', smooth=False).at(x, y, z)
    m.add('Body', b, (0, 0, .3))
    h = ball((.16, .15, .12), 10, 6, '#2b1636').at(0, .02, .62)
    j = lathe([(.17, .58), (.2, .61), (.235, .72), (.21, .84), (.13, .92), (.1, .97), (.135, 1.0), (.135, 1.03), (.09, 1.03)], 14, jar)
    j.paint(lambda x, y, z, o: tq if .74 < z < .82 or z > 1.0 else ('#e88a4a' if .64 < z < .69 else None))
    h += j
    # it was dropped at some point: something looks out through the break
    br = [(.15, .02), (.11, .05), (.09, .1), (.03, .075), (-.03, .11), (-.07, .06), (-.14, .07), (-.13, .0), (-.155, -.05), (-.08, -.06), (-.04, -.1), (.03, -.07), (.09, -.095), (.12, -.04)]
    h += decal(j, scaled(br, 1.12), (0, .71), '#8f3a20', lift=.006, rings=2) + decal(j, br, (0, .71), '#2b1636', lift=.016, rings=2)
    h += eyes(j, .066, .715, .062, c='#ffe45a', pupil='#4a1a5a', slit=.5, lid=0, size=.38, m='Glow', sink=.25)
    for s in (1, -1): h += tube([(s * .1, 0, .95), (s * .2, 0, .96), (s * .22, 0, .86), (s * .19, 0, .8)], [.02, .022, .02, .018], 6, jar)
    for k in range(3): h += band(j, [(0, .035), (.012, .035)], [(-.004, -.035), (.012, -.035)], (.1 + .035 * k, .865 - .02 * k), '#5a1c2a', lift=.006, rows=1)
    m.add('Head', h, (0, 0, .58))
    for s, p in ((1, (.37, .14, .62)), (-1, (.35, .22, .5))): # loose hands
        g = fist((0, 0, 0), .085, d1, side=s) + sum((ball((.03, .06, .03), 6, 4, d1).at((k - 1) * .05, .09, -.01) for k in range(3)), None) + lathe([(.05, 0), (.07, .02), (.06, .05)], 8, '#ffc83a', caps=False).rot(x=90).at(0, -.05, 0) + lathe([(.045, 0), (.03, .06), (0, .16)], 7, d2, caps=False).rot(x=90).at(0, -.07, 0)
        m.add('ArmR' if s > 0 else 'ArmL', g.rot(x=20, z=-s * 12).at(s * p[0], p[1], p[2]), (s * p[0], p[1], p[2]))


@enemy('tomb_raider', .98, 'sneak')
def _(m):
    fur, cr, bl, sa = '#d9743a', '#fff0dc', '#2b4fa0', '#8a3a5a'
    b = lathe([(0, .22), (.12, .23), (.155, .34), (.13, .48), (.08, .56), (0, .57)], 10, bl, 'Leaf', sy=.85)
    b += torus(.14, .022, 11, 4, '#5a2f2a', 'Leaf').scale(1, .86, 1).at(0, 0, .31) + box(.05, .02, .045, .008, '#ffc83a', 'Leaf').at(0, .125, .29)
    b += tube([(-.11, .06, .52), (0, .13, .42), (.13, .06, .33)], [(.02, .01)] * 3, 4, '#5a2f2a', 'Leaf')
    # more swag than fox
    bag = soft([((0, -.3, .46), (.27, .2, .26), sa), ((.02, -.26, .74), (.1, .09, .1), sa)], .05, .1, 'Leaf')
    b += bag + torus(.085, .028, 9, 4, '#ffc83a', 'Leaf').at(.02, -.25, .72)
    for x, y, z, a in ((.13, -.26, .82, 20), (-.08, -.2, .84, -30), (.03, -.3, .88, 70)): b += cyl(.06, .02, 9, .004, '#ffc83a', 'Leaf').rot(x=70, z=a).at(x, y, z)
    b += box(.09, .09, .16, .02, '#3fd0c0', 'Leaf').rot(y=-18).at(-.14, -.3, .74) + ball((.06, .06, .055), 7, 5, '#3fd0c0', 'Leaf').at(-.2, -.3, .93)
    for s in (1, -1): b += cone(.02, .05, 4, '#ffc83a', 'Leaf').at(-.2 + s * .035, -.3, .97)
    m.add('Body', b, (0, 0, .25))
    h = ball((.155, .14, .13), 11, 7, fur).at(0, .05, .66)
    h += tube([(0, .15, .63), (0, .24, .605), (0, .3, .6)], [(.075, .055), (.045, .035), (.022, .02)], 7, cr) + ball((.024, .02, .02), 6, 4, '#1f1630').at(0, .32, .61)
    for s in (1, -1):
        h += blade([(s * .08, .03, .74), (s * .19, .02, .88), (s * .27, .0, 1.05)], [.055, .1, 0], .035, fur, up=(0, 1, 0), ends=(0, 0)) + blade([(s * .1, .055, .77), (s * .19, .05, .88), (s * .25, .025, 1.0)], [.03, .065, 0], .02, '#ffd0c0', up=(0, 1, 0), ends=(0, 0))
    q = ball((.16, .145, .135), 11, 7).at(0, .05, .66)
    h += band(q, [(x / 100, .05 - .012 * abs(x) / 15) for x in (-15, -10, -5, 0, 5, 10, 15)], [(x / 100, -.035 + .012 * (1 - abs(x) / 15)) for x in (-15, -10, -5, 0, 5, 10, 15)], (0, .69), '#2a1a34', 'Leaf', lift=.012)
    h += eyes(q, .062, .695, .05, lid=.38, tilt=24, skin='#2a1a34', size=.5, sink=.0)
    h += tube([(-.1, -.08, .69), (-.16, -.16, .72), (-.15, -.24, .66)], [(.03, .008), (.028, .008), (.01, .005)], 4, '#2a1a34', 'Leaf')
    m.add('Head', h, (0, .02, .56))
    lan = torus(.03, .008, 8, 4, '#5a2f2a', 'Leaf').rot(x=90).at(0, 0, -.03) + cyl(.045, .02, 7, 0, '#5a2f2a', 'Leaf').at(0, 0, -.08) + cyl(.036, .08, 7, 0, '#ffe45a', 'Glow').at(0, 0, -.155) + cyl(.048, .025, 7, 0, '#5a2f2a', 'Leaf').at(0, 0, -.18)
    arm(m, 1, (.13, .02, .47), (.27, .24, .54), .04, .034, bl, (.26, .06, .42), .05, cr, role='Leaf', item=lan.at(.27, .25, .5))
    arm(m, -1, (.13, .02, .47), (.15, .13, .56), .04, .034, bl, (.24, .06, .42), .05, cr, role='Leaf')
    legs(m, .08, .26, .055, .038, '#e8cda0', foot=(.065, .11, .06), fc=fur, role='Leaf', frole='Skin', footy=.0)
    t = tube([(0, -.1, .3), (.06, -.26, .2), (.16, -.4, .18), (.26, -.48, .28)], [.03, .06, .065, .01], 7, fur)
    t.paint(lambda x, y, z, o: cr if x > .16 else None)
    m.add('Tail', t, (0, -.1, .3))


@enemy('sand_golem', 1.28, 'stomp')
def _(m):
    c, lt, dk, red, tq = '#a35a3c', '#d9935f', '#6a3634', '#e8344a', '#35c9bd'
    def bucket(r, h, crown=6, win=False):
        """What comes out of a toy bucket."""
        g = lathe([(r * 1.12, 0), (r * 1.12, h * .1), (r, h * .14), (r * .84, h)], 12, c, 'Stone')
        for i in range(crown):
            a = TAU * i / crown
            g += box(r * .36, r * .2, r * .3, .0, lt, 'Stone').at(0, r * .72, h - .005).rot(z=math.degrees(a))
        return g
    b = bucket(.33, .5).at(0, 0, .3)
    b += plate([(-.08, 0), (.08, 0), (.08, .13), (.04, .19), (-.04, .19), (-.08, .13)], .04, .0, dk, 'Stone').at(0, .325, .34) # a door
    for x, z, r in ((-.2, .5, .045), (.21, .46, .05), (.17, .64, .035)): # shells pressed in
        k = b.front(x, z)
        if k: b += fan(5, lambda i, a: ball((r * .35, r * .25, r), 5, 4, [tq, '#8ff0e0'][i % 2], 'Stone').at(0, 0, r * .8).rot(y=(i - 2) * 32)).rot(z=-x * 120).at(k[0].x, k[0].y + .005, k[0].z - r * .6)
    for s in (1, -1): b += bucket(.15, .24, 5).at(s * .33, -.02, .68)
    for s, cc in ((1, red),): b += cyl(.012, .28, 5, 0, '#fff0dc', 'Leaf').at(s * .33, -.02, .9) + plate([(0, 0), (.17, .045), (0, .1)], .015, 0, cc, 'Leaf').at(s * .34, -.02, 1.07)
    m.add('Body', b, (0, 0, .3))
    h = bucket(.2, .28, 6).at(0, .02, .8)
    for s in (1, -1):
        h += eye((s * .08, .165, .96), .062, (0, 0), c='#35f0e0', pupil='#12304a', size=.4, m='Glow', lid=0, side=s) + box(.13, .06, .04, .01, dk, 'Stone').rot(y=s * 18).at(s * .085, .19, 1.0)
    h += box(.2, .05, .05, .01, dk, 'Stone').at(0, .195, .85)
    for i in range(4): h += box(.035, .03, .035, 0, lt, 'Stone').at(-.066 + .044 * i, .215, .857 + .012 * (i % 2))
    # the spade nobody is brave enough to ask for back
    h += (cyl(.022, .22, 7, 0, red, 'Leaf') + torus(.05, .018, 8, 4, red, 'Leaf').rot(x=90).at(0, 0, .26) + box(.13, .03, .12, .01, red, 'Leaf', taper=1.1).at(0, 0, -.1)).rot(x=24, y=24).at(-.09, -.06, 1.12)
    m.add('Head', h, (0, 0, .8))
    a = ball((.12, .12, .13), 9, 6, dk, 'Stone', smooth=False).lumpy(.05, 8, 2).at(.46, .02, .66) + bucket(.12, .2, 0).rot(x=180).at(.5, .06, .62)
    a += bucket(.17, .26, 0).at(.52, .1, .16) + box(.2, .22, .09, .03, lt, 'Stone').at(.52, .1, .08)
    for i in range(3): a += box(.07, .09, .1, .02, lt, 'Stone').at(.45 + .075 * i, .24, .08)
    m.both('Arm', a, (.44, .02, .7))
    legs(m, .18, .36, .14, .13, dk, foot=(.18, .22, .15), fc=c, role='Stone', seg=9)


@enemy('sunken_pharaoh', 1.95, 'glide')
def _(m):
    lap, gold, tq, sk, li, mar = '#23409a', '#ffc22e', '#2fc4b8', '#4f7f86', '#f2e6cc', '#7a1f48'
    # he still wears the coffin: the lid hangs open on either side like a coat
    co = [(-.2, .02), (.2, .02), (.27, .5), (.37, 1.12), (.32, 1.3), (.19, 1.38), (.17, 1.68), (0, 1.78), (-.17, 1.68), (-.19, 1.38), (-.32, 1.3), (-.37, 1.12), (-.27, .5)]
    b = plate(scaled(co, 1.06, 1.0), .16, .04, lap, 'Metal', edge=gold).at(0, -.22, 0)
    b += plate(scaled(co, .92, .94), .04, .0, mar, 'Metal').at(0, -.135, .03)
    for s in (1, -1):
        half = [(0, .02), (.2, .02), (.27, .5), (.37, 1.12), (.32, 1.3), (.19, 1.38), (.17, 1.68), (0, 1.78)]
        d = plate([(x * 1.05, z) for x, z in half], .09, .025, lap, 'Metal', edge=gold)
        for z, w in ((.24, .2), (.5, .24), (.76, .28), (1.02, .32)): d += box(w * .82, .02, .07, .0, [gold, tq, '#e8344a', gold][int(z * 4) % 4], 'Metal').at(w * .55, -.05, z)
        d += ball((.05, .025, .05), 8, 4, tq, 'Metal').at(.09, -.045, 1.5)
        if s < 0: d = d.mirror()
        # hinge on the outer edge, swung open
        b += d.at(-s * .37, 0, 0).rot(z=s * 138).at(s * .4, -.16, 0)
    b += lathe([(.32, 0), (.38, .05), (.3, .1)], 14, gold, 'Metal', sy=.85).at(0, -.02, 0)
    # wrapped, sash and broad collar
    prof = [(.0, .06), (.2, .07), (.21, .3), (.2, .52), (.185, .72), (.24, .95), (.22, 1.08), (.1, 1.16), (0, 1.17)]
    t = lathe(prof, 13, li, sy=.72)
    t.paint(lambda x, y, z, o: mix(li, '#b59a86', .6) if int(z * 14) % 2 else None)
    b += t + lathe([(.215, .58), (.235, .62), (.215, .68)], 13, gold, 'Metal', sy=.76, caps=False) + blade([(0, .15, .63), (0, .2, .42), (0, .19, .2)], [.075, .09, .07], .025, lap, 'Metal', up=(0, 1, 0), ends=(0, 0)) + blade([(0, .165, .63), (0, .215, .42), (0, .205, .24)], [.03, .035, .03], .025, gold, 'Metal', up=(0, 1, 0), ends=(0, 0))
    for r0, r1, z0, z1, cc in ((.31, .27, .94, 1.0, gold), (.275, .22, 1.0, 1.06, tq), (.225, .15, 1.06, 1.12, '#e8344a')): b += lathe([(r0, z0), (r0 * 1.02, z0 + .02), (r1, z1)], 14, cc, 'Metal', sy=.78, caps=False)
    m.add('Body', b, (0, 0, .1))
    h = ball((.155, .15, .18), 11, 8, sk).at(0, .05, 1.3)
    q = h.copy()
    h += eyes(q, .062, 1.335, .05, c='#5affea', pupil='#0f3a4a', slit=.5, size=.36, m='Glow', lid=0, sink=.2)
    for s in (1, -1): h += tube([(s * .02, .2, 1.37), (s * .07, .205, 1.4), (s * .13, .16, 1.385)], [.012, .018, .006], 5, '#1f1a4a')
    h += mouth(q, .06, .03, 1.225, lift=-.3, blocks=5, c='#1f1a3a') + tube([(0, .17, 1.14), (0, .2, 1.05), (0, .21, .95)], [.03, .028, .038], 7, gold, 'Metal')
    # striped headcloth
    hood = lathe([(.0, 1.52), (.12, 1.5), (.19, 1.42), (.21, 1.3), (.2, 1.24)][::-1], 16, lap, 'Metal', caps=False)
    hood.c = [rgb(gold if i % 2 else lap) for i in range(len(hood.f))]
    keep = [i for i, f in enumerate(hood.f) if not (hood.v[list(f)].mean(0)[1] > .1 and hood.v[list(f)].mean(0)[2] < 1.41 and abs(hood.v[list(f)].mean(0)[0]) < .15)]
    hood.f, hood.c, hood.m, hood.s = [[l[i] for i in keep] for l in (hood.f, hood.c, hood.m, hood.s)]
    h += hood.at(0, .02, 0)
    for s in (1, -1):
        for i in range(5):
            u = i / 5
            h += box(.13 + .03 * u, .07, .058, .01, gold if i % 2 else lap, 'Metal').rot(y=-s * 8).at(s * (.19 + .035 * u), .08 + .05 * u, 1.31 - .062 * i - .03)
    h += tube([(-.17, .12, 1.4), (0, .2, 1.43), (.17, .12, 1.4)], .022, 6, gold, 'Metal') + tube([(0, .2, 1.42), (0, .25, 1.5), (0, .22, 1.57), (0, .28, 1.6)], [.022, .026, .02, .012], 6, tq, 'Metal')
    m.add('Head', h.at(0, 0, -1.16).scale(1.22).at(0, .0, 1.15), (0, .02, 1.16))
    crook = tube([(.42, .34, .5), (.4, .32, 1.1), (.4, .32, 1.34), (.44, .32, 1.48), (.54, .33, 1.52), (.61, .34, 1.44), (.58, .34, 1.36)], [.024, .024, .026, .028, .028, .024, .016], 7, gold, 'Metal')
    for z in (.62, .78, 1.12, 1.26): crook += cyl(.034, .06, 7, .008, lap, 'Metal').at(.41, .325, z)
    arm(m, 1, (.24, .02, 1.02), (.41, .32, .96), .06, .05, li, (.4, .1, .82), .075, sk, item=crook, cuff=gold)
    fl = tube([(-.42, .32, .66), (-.4, .32, 1.12)], .022, 6, lap, 'Metal') + ball(.035, 6, 5, gold, 'Metal').at(-.4, .32, 1.14)
    for k in range(3):
        for j in range(3): fl += ball((.02, .02, .038), 5, 4, [gold, '#e8344a', tq][j], 'Metal').at(-.43 - .055 * (j + 1) + .01 * k, .32 + (k - 1) * .05, 1.13 - .075 * (j + 1) + .045)
    arm(m, -1, (.24, .02, 1.02), (.41, .32, .88), .06, .05, li, (.4, .1, .78), .075, sk, item=fl, cuff=gold)
