"""False Beings: teal, ivory, ink and mustard, all of it slightly wrong, against a flesh-pink void."""
from bodies import *

TE, TD, IV, IN, MU, MI = '#1f9c9a', '#12605f', '#fff4d8', '#2a2550', '#f0b42a', '#a9ead2'


def stitches(on, pts, c=IN, w=.03, r=.007, d=None, m='Skin'):
    """Cross stitches along a line of front points (x, z)."""
    g = None
    P = [on.front(x, z) for x, z in pts]
    P = [p for p in P if p]
    for a, b in zip(P, P[1:]):
        g = tube([a[0] + a[1] * .004, b[0] + b[1] * .004], r * .8, 4, c, m, (0, 0)) + g
        mid = (a[0] + b[0]) / 2 + a[1] * .006; t = (b[0] - a[0]).normalized(); s = t.cross(a[1]).normalized()
        g += tube([mid - s * w, mid + s * w], r, 4, c, m, (.5, .5))
    return g


@enemy('homunculus', .8, 'waddle')
def _(m):
    c, dk = MI, '#5fb89a'
    # decanted too early: huge head, a cork still in, one arm a size out
    b = lathe([(0, .17), (.13, .18), (.17, .28), (.14, .4), (.07, .48), (0, .49)], 11, c, sy=.95)
    b += cyl(.035, .04, 8, .008, '#c98a4a').rot(x=-90).at(0, .15, .29) + torus(.036, .01, 8, 4, dk).rot(x=90).at(0, .158, .29)
    b += band(b, [(-.05, .008), (0, .012), (.05, .008)], [(-.05, -.008), (0, -.004), (.05, -.008)], (.02, .41), dk, rows=1)
    b += lathe([(.15, .16), (.185, .2), (.175, .25)], 11, IV, 'Leaf', caps=False) + ball(.022, 5, 4, MU, 'Leaf').at(.1, .15, .22)
    m.add('Body', b, (0, 0, .2))
    h = soft([((0, 0, .68), (.22, .19, .19), c), ((.1, .02, .76), (.13, .12, .12), c), ((0, .1, .58), (.11, .07, .06), c)], .05, .08)
    q = h.copy()
    h += eye((.095, .16, .69), .098, (-4, 2), lid=.2, tilt=-10, skin=dk, size=.42, iris=TE, side=1) + eye((-.1, .165, .67), .055, (6, 0), lid=.34, tilt=-14, skin=dk, size=.5, side=-1)
    h += mouth(q, .05, .03, .565, x=-.015, lift=-.4) + box(.03, .02, .035, 0, '#ffffff').at(.012, .17, .528)
    h += tube(spline([(0, -.02, .86), (.03, 0, .96), (.1, .02, .98), (.12, .02, .92)], 5), [.012, .011, .009, .008, .004], 4, IN) # one hair
    # bar code of the jar shelf it came from
    for k in range(4): h += band(q, [(0, .04), (.01 + .006 * (k % 2), .04)], [(0, -.04), (.01 + .006 * (k % 2), -.04)], (-.19 + .028 * k, .79 - .0 * k), IN, rows=1, lift=.01)
    m.add('Head', h, (0, 0, .5))
    arm(m, 1, (.13, 0, .42), (.36, .14, .13), .05, .055, c, (.32, .0, .34), .095, c)
    arm(m, -1, (.13, 0, .42), (.2, .12, .33), .03, .024, c, (.21, .02, .34), .035, c)
    legs(m, .08, .2, .05, .045, c, foot=(.075, .1, .055))


@enemy('amorph', .72, 'hop')
def _(m):
    # caught between three shapes
    a, b_, d = TE, MU, IV
    b = soft([((0, 0, .16), (.34, .28, .17), a), ((-.16, .02, .36), (.17, .16, .22), a), ((.14, 0, .3), (.16, .17, .18), b_), ((-.3, .1, .52), .07, a), ((-.12, -.02, .62), .075, a), ((.2, .02, .54), (.07, .07, .1), b_), ((.34, .1, .36), .07, b_), ((.02, .17, .2), (.12, .12, .1), d), ((-.34, -.08, .16), .09, d)], .045, .072, floor=0)
    q = b.copy()
    b += eye((-.16, .14, .44), .088, (6, 0), lid=.3, tilt=20, skin=TD, size=.45, side=-1) + eye((.15, .13, .36), .066, (-10, 6), lid=.12, skin='#c98a1a', size=.55, side=1, slit=.4) + eye((.205, .06, .555), .045, (0, 0), lid=.42, tilt=-20, skin='#c98a1a', size=.55, side=1)
    b += mouth(q, .12, .06, .22, x=-.02, lift=.35, c=IN, fangs=3, fang=.04)
    # bits that have not picked a side
    for x, y, z, r, c in ((-.42, .16, .62, .035, a), (.36, .16, .5, .035, b_), (.44, .1, .16, .045, d), (-.06, .04, .76, .03, a)): b += ball(r, 7, 5, c).at(x, y, z)
    b += box(.1, .1, .1, .012, d, smooth=False).rot(x=20, y=30).at(-.12, -.18, .5) + cone(.06, .14, 5, b_, smooth=False).rot(x=30, y=20).at(.18, -.16, .4) # corners pushing out
    m.add('Body', b)


@enemy('amalgamate', .92, 'waddle')
def _(m):
    P, G_ = '#8f5fc4', '#7fae5a'
    # several late colleagues, sharing
    b = soft([((0, 0, .34), (.3, .25, .22), TE), ((-.17, .06, .6), (.17, .16, .16), IV), ((.17, .04, .54), (.16, .15, .15), MU), ((.02, -.04, .74), (.15, .14, .14), P), ((.2, .02, .24), (.16, .16, .13), G_), ((-.22, .04, .24), (.15, .15, .13), P)], .035, .085)
    q = b.copy()
    b += sum((eye((-.17 + s * .06, .195, .64), .052, lid=.42, tilt=-18, skin='#c9b48a', size=.5, side=s, seg=8) for s in (1, -1)), None) + mouth(q, .06, .035, .54, x=-.17, lift=-.6)
    b += eye((.17, .17, .58), .078, (0, 0), lid=.3, tilt=24, skin='#b8801a', size=.45, side=1) + mouth(q, .07, .04, .46, x=.17, lift=.5, fangs=3, fang=.035)
    b += sum((eye((.02 + s * .05, .085, .79), .042, (0, 0), lid=.1, tilt=0, skin='#5f3a94', size=.62, side=s, seg=8) for s in (1, -1)), None) + mouth(q, .035, .03, .71, x=.02, lift=.1)
    b += mouth(q, .13, .07, .32, lift=.3, blocks=6, c=IN)
    # leftovers: a horn, an antenna, a hat
    b += tube([(-.25, .02, .72), (-.34, .02, .82), (-.32, .04, .92)], [.045, .035, .004], 6, IN) + tube([(.27, 0, .66), (.34, .02, .78)], .011, 4, IN) + ball(.028, 6, 4, '#ff6a5a').at(.345, .02, .8)
    b += cyl(.09, .02, 9, 0, IN).rot(y=-10).at(.04, -.04, .87) + cyl(.06, .1, 9, .008, IN).rot(y=-10).at(.04, -.04, .88)
    m.add('Body', b, (0, 0, .2))
    arm(m, 1, (.27, .02, .4), (.44, .12, .56), .055, .04, MU, (.42, .0, .4), .06, MU)
    arm(m, -1, (.27, .02, .36), (.4, .14, .16), .06, .05, IV, (.42, .02, .3), .075, IV)
    m.p['ArmL'] += tube([(-.26, -.06, .5), (-.42, -.06, .56), (-.44, .02, .7)], [.035, .028, .024], 6, P) + fist((-.44, .03, .73), .04, P, side=-1)
    legs(m, .13, .2, .065, .055, G_, foot=(.09, .13, .07), fc=G_)
    m.p['LegL'].paint(lambda x, y, z, o: P)
    m.add('LegB', limb((0, -.14, .2), (0, -.17, .04), .06, .05, 6, TE) + shoe(.08, .11, .06, TE).at(0, -.17, 0), (0, -.14, .2))


@enemy('mirror_self', 1.0, 'march')
def _(m):
    fr, gl, gd = MU, '#bfeff2', '#d9901a'
    # a standing mirror that learned to walk from whoever looked in it
    o = o_ellipse(.27, .37, 16)
    b = plate(scaled(o, 1.12), .06, .02, fr, 'Metal', edge=gd).at(0, 0, .57) + plate(o, .03, .008, gl, 'Ice').at(0, .025, .57)
    b += plate(scaled(o, .98), .02, 0, TD, 'Metal').at(0, -.03, .57)
    for a in range(0, 360, 45): b += ball((.035, .03, .035), 6, 4, gd, 'Metal').at(.3 * math.sin(math.radians(a)), .01, .57 + .412 * math.cos(math.radians(a)))
    b += blade([(0, 0, .97), (-.08, .01, 1.03), (-.16, .0, 1.0)], [.03, .045, 0], .03, fr, 'Metal', up=(0, 1, 0)) + blade([(0, 0, .97), (.08, .01, 1.03), (.16, .0, 1.0)], [.03, .045, 0], .03, fr, 'Metal', up=(0, 1, 0)) + ball((.05, .035, .06), 7, 5, '#ff6a5a', 'Metal').at(0, .01, 1.02)
    # a face in the glass, plus the crack it pretends not to have
    q = plate(o, .03, .0).at(0, .027, .57)
    b += plate([(-.17, .16), (-.09, .26), (-.05, .24), (-.16, .06)], .008, 0, '#ffffff', 'Ice').at(0, .042, .57) + plate([(-.03, .27), (.0, .27), (-.17, -.03), (-.175, .02)], .008, 0, '#ffffff', 'Ice').at(0, .042, .57)
    b += sum((eye((s * .09, .02, .63), .068, (s * -4, 0), lid=.34, tilt=20, skin=TE, size=.46, side=s, d=(0, 1, 0)) for s in (1, -1)), None) + band(q, [(-.11, .02), (-.05, -.005), (0, -.012), (.05, -.005), (.11, .02)], [(-.11, .0), (-.05, -.05), (0, -.06), (.05, -.05), (.11, .0)], (0, .48), IN, 'Metal', lift=.012, sink=0)
    p = [(.21, .8), (.13, .74), (.17, .68), (.1, .72), (.15, .56)]
    b += sum((blade([(x0, .046, z0), (x1, .046, z1)], [.009, .005], .006, TD, 'Metal', up=(0, 1, 0)) for (x0, z0), (x1, z1) in ((p[0], p[1]), (p[1], p[2]), (p[1], p[3]), (p[2], p[4]))), None)
    m.add('Body', b, (0, 0, .2))
    for s in (1, -1): # flat, silvered limbs: a reflection has no back
        g = limb((s * .28, 0, .6), (s * .4, .12, .5 if s > 0 else .74), .034, .03, 6, TE, 'Skin', mid=(s * .4, .0, .52 if s > 0 else .58), n=4) + fist((s * .4, .14, .5 if s > 0 else .78), .052, IV, 'Skin', s)
        if s > 0: g += plate(scaled(o_ellipse(.09, .12, 10), 1.15), .025, .008, fr, 'Metal').rot(z=-10).at(.42, .19, .56) + plate(o_ellipse(.085, .115, 10), .012, 0, gl, 'Ice').rot(z=-10).at(.42, .207, .56) + cyl(.018, .1, 6, 0, fr, 'Metal').at(.42, .19, .35)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .28, 0, .6))
    legs(m, .1, .22, .045, .038, TE, foot=(.075, .12, .07), fc=IN)


@enemy('clay_double', .9, 'waddle')
def _(m):
    a, b_ = '#e8dcc0', '#3f8f9a'
    # one lump pulled into two people who have not finished parting
    def fig(s, c, cd):
        g = lathe([(0, .2), (.12, .21), (.15, .32), (.125, .46), (.06, .54), (0, .55)], 9, c, sy=.85)
        g += ball((.135, .12, .135), 10, 7, c).at(0, .01, .67)
        q = ball((.135, .12, .135), 10, 7).at(0, .01, .67)
        # thumbs made these faces
        for t in (1, -1): g += decal(q, o_ellipse(.036, .042, 8), (t * .05, .69), IN, lift=.01, rings=1) + ball(.012, 5, 3, '#ffffff').at(t * .05 + .012, .125, .705)
        g += (mouth(q, .05, .03, .62, lift=.6, c=IN, n=7) if s > 0 else mouth(q, .045, .02, .605, lift=-.9, c=IN, n=7))
        g += torus(.05, .02, 6, 4, cd).rot(x=70).at(.02, -.06, .8)
        return g
    b = fig(1, a, '#c9b48a').rot(y=9, z=12).at(.2, 0, 0) + fig(-1, b_, '#2a6a74').rot(y=-9, z=-12).at(-.2, 0, 0)
    # the taffy between
    for z0, z1, r, dy in ((.42, .4, .05, .02), (.33, .31, .07, 0), (.68, .7, .022, .03)):
        g = tube(spline([(-.2, dy, z0), (-.08, dy + .01, z0 - .05), (0, dy, (z0 + z1) / 2 - .07), (.08, dy + .01, z1 - .05), (.2, dy, z1)], 6), [r * 1.5, r, r * .7, r * .6, r, r * 1.5], 7, a)
        g.paint(lambda x, y, z, o: b_ if x < -.02 else None); b += g
    m.add('Body', b, (0, 0, .2))
    for s, c in ((1, a), (-1, b_)):
        g = tube([(s * .32, .01, .47), (s * .44, .08, .42), (s * .44, .16, .52 if s > 0 else .34)], [.042, .04, .042], 7, c) + ball((.055, .055, .05), 7, 5, c).at(s * .44, .18, .54 if s > 0 else .32)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .32, .01, .47))
        g = None
        for x in (.13, .28): g = tube([(s * x, 0, .24), (s * (x + .01), .01, .05)], [.055, .06], 7, c) + ball((.068, .085, .04), 8, 4, c).at(s * (x + .01), .03, .04) + g
        m.add('LegR' if s > 0 else 'LegL', g, (s * .2, 0, .24))


@enemy('faceless', 1.08, 'glide')
def _(m):
    c, ln = '#233a5c', '#3f6a8f'
    b = lathe([(.29, .02), (.3, .08), (.2, .34), (.15, .6), (.17, .74), (.1, .84)], 13, c, 'Leaf', sy=.86, caps=False)
    b.map(lambda x, y, z: (x * (1 + .1 * math.cos(5 * math.atan2(y, x)) * max(0, 1 - z / .5)), y * (1 + .1 * math.cos(5 * math.atan2(y, x)) * max(0, 1 - z / .5)) - .1 * max(0, .4 - z), z + .03 * math.cos(5 * math.atan2(y, x)) * max(0, 1 - z / .3)))
    b += lathe([(0, .1), (.26, .06)], 12, '#101a30', 'Leaf', sy=.86, caps=False).at(0, -.03, 0)
    b += lathe([(.16, .72), (.23, .7), (.2, .78), (.1, .84)], 12, ln, 'Leaf', sy=.88, caps=False)
    # faces it has tried on, kept on a string
    def mask(kind, col):
        g = plate(o_ellipse(.062, .08, 10), .022, .008, col).map(lambda x, y, z: (x, y - x * x * 3, z))
        q = plate(o_ellipse(.062, .08, 10), .022, 0).map(lambda x, y, z: (x, y - x * x * 3, z))
        for s in (1, -1): g += decal(q, o_ellipse(.014, .016 if kind else .008, 6), (s * .025, .018), IN, lift=.006, rings=1)
        return g + mouth(q, .028, .016, -.028, lift=.9 if kind == 1 else -.9, c=IN, n=5)
    b += tube(spline([(-.15, .08, .7), (-.1, .18, .5), (.04, .21, .42), (.16, .14, .52), (.17, .06, .68)], 7), .009, 4, MU, 'Leaf')
    b += mask(1, IV).rot(z=16, x=8).at(-.115, .195, .45) + mask(0, MU).rot(z=-4, x=10).at(.025, .24, .34) + mask(2, '#ff8a7a').rot(z=-24, x=8).at(.155, .175, .46)
    m.add('Body', b, (0, 0, .5))
    # smooth where it ought to have an opinion
    h = tube([(0, -.02, .82), (0, .0, .98), (0, -.03, 1.1), (0, -.12, 1.22), (0, -.22, 1.2)], [(.15, .13), (.17, .15), (.15, .13), (.08, .07), (.01, .01)], 11, c, 'Leaf')
    h += ball((.12, .06, .155), 12, 8, IV).at(0, .11, .97) + torus(.13, .02, 14, 4, ln, 'Leaf').scale(1, 1.25, 1).rot(x=90).at(0, .1, .97)
    h += stitches(ball((.12, .06, .155), 12, 8).at(0, .11, .97), [(0, 1.09), (0, 1.03), (0, .97), (0, .91), (0, .86)], '#d9b48a', .018, .005)
    m.add('Head', h, (0, 0, .84))
    for s in (1, -1): # sleeves, and gloves that float a little off them
        g = tube([(s * .16, 0, .72), (s * .26, .08, .6), (s * .31, .2, .6)], [.055, .065, .085], 8, c, 'Leaf', (.5, 0)) + ball((.05, .055, .045), 8, 5, IV).at(s * .325, .3, .61) + sum((tube([(s * .325 + k * .03, .33, .61), (s * .325 + k * .045, .4, .625), (s * .325 + k * .045, .44, .59)], [.015, .014, .005], 4, IV) for k in (-1, 0, 1)), None)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .16, 0, .72))


@enemy('stitched_angel', .96, 'flap', hover=.5)
def _(m):
    c, pa, pb, th = IV, TE, MU, '#ff5a5a'
    b = lathe([(.24, .06), (.25, .09), (.17, .28), (.11, .46), (.07, .52)], 12, c, 'Leaf', sy=.86)
    cols = [pa, c, pb, c, '#c98ad8', c]
    b.c = [rgb(cols[(i % 12 // 2 + i // 12) % 6]) if len(f) == 4 else x for i, (f, x) in enumerate(zip(b.f, b.c))]
    q = b.copy()
    b += stitches(q, [(-.13, .13), (-.05, .15), (.04, .14), (.13, .15)], th, .02, .007, m='Leaf') + stitches(q, [(.03, .46), (.05, .36), (.03, .27)], th, .018, .006, m='Leaf')
    b += sum((limb((s * .07, 0, .1), (s * .08, .03, .0), .032, .035, 6, c, 'Leaf') for s in (1, -1)), None)
    m.add('Body', b, (0, 0, .35))
    h = ball((.15, .13, .145), 11, 8, c, 'Leaf').at(0, .02, .66)
    h.paint(lambda x, y, z, o: pa if x > .03 and z > .66 else None)
    q = h.copy()
    h += stitches(q, [(.03, .8), (.03, .73), (.03, .665), (.09, .66), (.14, .65)], th, .016, .006, m='Leaf')
    for x, z, r in ((-.062, .665, .044), (.075, .685, .03)): h += cyl(r, .018, 9, .004, IN, 'Eye').rot(x=-90).at(x, .125, z) + sum((ball(r * .16, 4, 3, IV, 'Eye').at(x + a * r * .3, .147, z + e * r * .3) for a in (1, -1) for e in (1, -1)), None)
    h += stitches(q, [(-.055, .585), (-.02, .572), (.015, .572), (.05, .59)], IN, .014, .006, m='Leaf')
    # wool, and a halo that is just the needle and thread it was finished with
    h += sum((ball((.045, .04, .04), 6, 4, pb, 'Leaf', smooth=False).at(.12 * math.sin(a), -.02 - .02 * math.cos(a * 2), .69 + .115 * math.cos(a)) for a in (-1.5, -1, -.5, 0, .5, 1, 1.5)), None)
    h += torus(.12, .012, 14, 4, th, 'Leaf').rot(x=-10, y=8).at(0, 0, .92) + tube([(-.2, .03, .89), (.17, -.02, .965)], [.012, .004], 5, '#e4e8ff', 'Metal') + torus(.02, .006, 6, 4, '#e4e8ff', 'Metal').rot(x=90).at(-.215, .03, .888) + tube(spline([(.12, -.02, .92), (.2, .02, .84), (.17, .04, .74), (.24, .05, .66)], 5), .008, 4, th, 'Leaf')
    m.add('Head', h, (0, 0, .52))
    for s in (1, -1): m.add('ArmR' if s > 0 else 'ArmL', tube([(s * .1, 0, .47), (s * .19, .1, .4), (s * .13, .21, .44)], [.036, .034, .03], 6, pa if s < 0 else c, 'Leaf') + ball((.04, .045, .04), 6, 5, pb, 'Leaf').at(s * .115, .225, .45), (s * .1, 0, .47))
    # one wing off a swan, one off an umbrella
    m.add('WingR', featherwing(.26, c, '#d8f4ec', 4, .24, .16, .026, 'Leaf').at(.08, -.1, .42), (.08, -.1, .42))
    m.add('WingL', batwing(.46, .32, '#8a5fc4', IN, 3, rise=.16, role='Leaf', brole='Leaf').mirror().at(-.08, -.1, .42), (-.08, -.1, .42))


@enemy('chimera', 1.25, 'stomp')
def _(m):
    a, b_, c = MU, TE, '#f4ecd4'
    # one body, three owners: ram, lion and an extremely confident goose
    b = soft([((0, -.3, .56), (.22, .28, .22), b_), ((0, .1, .6), (.27, .24, .27), a), ((-.12, .14, .66), (.17, .18, .2), c)], .05, .105, 'Fur')
    q = b.copy()
    for (x, z0, z1) in ((0, .3, .8),): b += sum((tube([(-.2 + .02 * k, -.12 + .015 * (k % 2), .44 + .09 * k), (.2 - .02 * k, -.1, .44 + .09 * k)], .001, 3, IN, 'Fur') for k in range(0)), None) or G()
    m.add('Body', b, (0, -.05, .56))
    # lion, middle
    h = None
    for i in range(12):
        an = TAU * i / 12; d = Vector((math.sin(an), -.25, math.cos(an))); o = Vector((0, .36, .84))
        h = blade([o + d * .1, o + d * .24, o + d * .34], [.07, .095, 0], .05, '#d9641f' if i % 2 else '#ff9a3a', 'Fur', up=(0, 1, 0), ends=(0, 0)) + h
    h += ball((.17, .15, .16), 11, 7, a, 'Fur').at(0, .42, .84) + ball((.09, .08, .065), 9, 6, IV, 'Fur').at(0, .55, .79) + ball((.035, .025, .025), 6, 4, IN, 'Fur').at(0, .63, .82)
    h += sum((eye((s * .075, .545, .885), .052, lid=.38, tilt=28, skin='#b8741a', size=.42, side=s, seg=9) for s in (1, -1)), None) + mouth(ball((.09, .08, .065), 9, 6).at(0, .55, .79), .06, .045, .765, lift=.2, fangs=2, fang=.05, m='Fur')
    m.add('Head', h, (0, .22, .74))
    # ram, on its right
    r = tube([(.12, .1, .7), (.27, .24, .82), (.33, .34, .92)], [.13, .11, .1], 9, c, 'Fur') + tube([(.32, .3, .97), (.36, .44, .95), (.4, .57, .87)], [(.11, .11), (.1, .1), (.06, .055)], 9, '#d8c8a8', 'Fur')
    r += sum((ball((.06, .055, .05), 6, 4, c, 'Fur', smooth=False).at(.32 + .06 * math.sin(k * 1.3), .28 + .05 * math.cos(k * 1.3), 1.05) for k in range(5)), None)
    for s in (1, -1):
        o = Vector((.33 + s * .1, .33, 1.02))
        r += tube([o + Vector((s * (.03 + .035 * k), -.1 * math.sin(k * .8) - .02, .08 * math.cos(k * .8) - .06 + .0 * k)) for k in range(8)], [.05, .05, .047, .042, .036, .03, .022, .006], 7, IN, 'Fur')
        r += eye((.35 + s * .075, .44, 1.0), .046, (0, 0), c='#fff04a', slit=2., lid=.42, tilt=18, skin='#a8946a', size=.34, side=s, seg=8)
    m.add('HeadR', r, (.12, .1, .7), 'Body')
    # goose, on its left
    g = tube(spline([(-.12, .1, .7), (-.3, .2, .82), (-.36, .24, 1.0), (-.33, .32, 1.16)], 7), [.11, .085, .066, .058, .055, .056, .06], 8, b_, 'Fur')
    g += ball((.075, .1, .072), 9, 6, b_, 'Fur').at(-.34, .37, 1.18) + tube([(-.345, .44, 1.19), (-.355, .55, 1.17), (-.36, .62, 1.165)], [(.045, .03), (.036, .018), (.03, .012)], 7, '#ff8a24', 'Fur') + tube([(-.345, .44, 1.14), (-.355, .54, 1.1)], [(.036, .015), (.024, .01)], 6, '#ff8a24', 'Fur') + blade([(-.35, .44, 1.155), (-.355, .54, 1.135)], [.02, .012], .008, th if (th := '#ff5a6a') else None, 'Fur')
    g += sum((eye((-.34 + s * .055, .415, 1.21), .036, lid=.36, tilt=34, skin=TD, size=.5, side=s, seg=8) for s in (1, -1)), None) + sum((blade([(-.34, .32 - .03 * k, 1.24), (-.345, .26 - .04 * k, 1.31), (-.35, .19 - .04 * k, 1.33)], [.02, .025, 0], .015, TD, 'Fur', up=(1, 0, 0)) for k in range(2)), None)
    m.add('HeadL', g, (-.12, .1, .7), 'Body')
    t = tube(spline([(0, -.54, .6), (0, -.72, .66), (.08, -.82, .86), (.02, -.78, 1.04)], 7), [.06, .05, .046, .042, .038, .034, .03], 7, '#8f5fc4', 'Fur') + ball((.075, .075, .085), 6, 5, '#d9641f', 'Fur', smooth=False).at(.02, -.78, 1.08) + sum((cone(.02, .08, 4, IV, 'Fur').aim((math.sin(k), math.cos(k), .5)).at(.02 + .06 * math.sin(k), -.78 + .06 * math.cos(k), 1.1) for k in (0, 1.57, 3.14, 4.7)), None)
    m.add('Tail', t, (0, -.54, .6))
    # paws in front, hooves behind
    g1 = limb((.17, .16, .52), (.18, .2, .06), .1, .065, 8, a, 'Fur', mid=(.2, .13, .3), n=4) + shoe(.1, .13, .085, a, 'Fur').at(.18, .17, 0) + claws(.1, .13, .085, IV, 3, 'Fur').at(.18, .17, 0)
    m.add('LegFR', g1, (.17, .16, .52)); m.add('LegFL', g1.mirror(), (-.17, .16, .52))
    g2 = limb((.15, -.38, .52), (.16, -.42, .1), .105, .045, 8, b_, 'Fur', mid=(.17, -.3, .3), n=4) + lathe([(1, 0), (.94, .6), (.6, 1)], 8, IN, 'Fur').scale(.075, .085, .11).at(.16, -.41, 0)
    m.add('LegBR', g2, (.15, -.38, .52)); m.add('LegBL', g2.mirror(), (-.15, -.38, .52))


@enemy('the_first_draft', 1.85, 'waddle')
def _(m):
    pa, p2, ink, red, pen = '#fff8e6', '#e8dcc0', IN, '#ff4a4a', MU
    # a monster drawn on paper, screwed up, and drawn over
    b = ball((.52, .44, .5), 13, 9, pa, 'Skin', smooth=False).lumpy(.24, 3.4, 3).at(0, 0, .82)
    b.paint(lambda x, y, z, o: [pa, p2, '#fffdf4'][int((x * 7.3 + y * 3.1 + z * 11.7) * 3) % 3])
    q = b.copy()
    def scrawl(pts, r=.017, c=ink, lift=.012, k=2, on=None):
        """A pen line drawn on the front of the paper."""
        P = spline([(x, z, 0) for x, z in pts], (len(pts) - 1) * k + 1)
        out = []
        for x, z, _ in P:
            h = (on or q).front(x, z)
            if h: out.append(h[0] + h[1] * lift)
        return tube(out, [r * (.7 + .5 * math.sin(i * 1.9) ** 2) for i in range(len(out))], 4, c, 'Skin', (.5, .5)) if len(out) > 1 else None
    # ruled lines, then first thoughts
    for z in (.56, .68, 1.1, 1.2): b += scrawl([(-.36, z), (-.12, z + .01), (.12, z), (.36, z)], .006, '#8fc4d8', .006)
    b += eye((-.17, .33, .98), .15, (4, 0), c='#ffffff', pupil=ink, lid=.3, tilt=20, skin=p2, size=.36, side=-1, iris=TE)
    # the other eye is still a sketch
    b += scrawl([(.12, .98), (.16, 1.07), (.25, 1.08), (.31, .99), (.26, .9), (.17, .9), (.12, .97), (.17, 1.05)], .016, k=2) + scrawl([(.2, .97), (.23, 1.0), (.25, .96), (.21, .94), (.2, .98)], .02) + scrawl([(.1, 1.16), (.2, 1.17), (.34, 1.1)], .022)
    # mouth, version one: struck out. version two: teeth
    b += scrawl([(-.02, .8), (.08, .76), (.2, .8), (.3, .84)], .012) + scrawl([(-.02, .74), (.3, .87)], .016, red, .02) + scrawl([(0, .87), (.28, .74)], .016, red, .02)
    b += mouth(q, .25, .13, .66, x=-.05, lift=.3, c=ink, fangs=6, fang=.075, n=11, tc='#ffffff')
    # a corner folded over, one coffee ring, tape
    b += plate([(0, 0), (.24, .02), (.1, .2)], .03, .008, '#ffffff').rot(x=-50, y=20).at(.2, .05, 1.26) + torus(.1, .012, 14, 3, '#b8794a').aim((-.75, .55, -.1)).at(-.4, .22, .72)
    b += box(.24, .03, .08, .004, '#c8e8d8').rot(y=24, z=-30).at(.33, .25, .6)
    # hair: loose scribble
    hs = spline([(-.2, 0, 1.26), (-.32, .04, 1.5), (-.08, .0, 1.6), (-.18, -.06, 1.36), (.06, .04, 1.44), (.0, .02, 1.72), (.18, -.02, 1.58), (.06, .06, 1.34), (.24, .0, 1.4), (.3, .02, 1.62), (.36, .0, 1.4)], 27)
    b += tube(hs, .02, 5, ink)
    m.add('Body', b, (0, 0, .4))
    # the hand that holds the pencil is its own
    pc = lathe([(.0, -.1), (.012, -.07), (.05, .03), (.055, .04), (.055, .78), (.055, .84), (.05, .92), (0, .94)], 6, pen, 'Wood', smooth=False, p=2)
    pc.paint(lambda x, y, z, o: ink if z < -.05 else ('#e8c08a' if z < .035 else (red if z > .85 else ('#c9ccdf' if z > .78 else None))))
    a = tube(spline([(.42, .0, .9), (.62, .06, .98), (.74, .18, .9), (.72, .3, .8)], 6), [.09, .08, .075, .07, .07, .07], 7, pa, 'Skin', smooth=False) + fist((.72, .34, .78), .1, pa, 'Skin', 1) + pc.rot(x=26, y=26).at(.62, .28, .52)
    m.add('ArmR', a, (.42, 0, .9))
    a = tube(spline([(-.42, .0, .86), (-.62, .04, .76), (-.68, .16, .58), (-.62, .28, .48)], 6), [.09, .075, .07, .066, .06, .06], 7, p2, 'Skin', smooth=False) + fist((-.62, .3, .45), .085, p2, 'Skin', -1)
    # and an extra arm somebody thought better of
    a2 = tube(spline([(-.4, .0, 1.02), (-.6, .04, 1.2), (-.66, .1, 1.4)], 5), [.02, .02, .02, .02, .02], 4, ink) + sum((tube([(-.66, .1, 1.4), (-.66 + dx, .12, 1.4 + dz)], .016, 4, ink) for dx, dz in ((-.1, .06), (-.02, .13), (.08, .1))), None)
    a2 += tube([(-.76, .08, 1.08), (-.46, .08, 1.36)], .022, 4, red) + tube([(-.74, .08, 1.36), (-.48, .08, 1.08)], .022, 4, red)
    m.add('ArmL', a + a2, (-.42, 0, .88))
    g = tube([(.2, 0, .46), (.23, .03, .12)], [.11, .09], 7, pa, 'Skin', smooth=False) + shoe(.15, .22, .13, ink, 'Skin').at(.23, .02, 0)
    m.add('LegR', g, (.2, 0, .46))
    # left leg only got outlined
    g = tube(spline([(-.13, .08, .42), (-.15, .1, .2), (-.12, .12, .08), (-.16, .28, .03), (-.28, .28, .03), (-.32, .08, .06), (-.3, .06, .22), (-.29, .06, .44)], 12), .022, 5, ink) + tube(spline([(-.2, -.02, .44), (-.24, .0, .2), (-.24, .04, .04)], 4), .03, 5, p2)
    m.add('LegL', g, (-.2, 0, .46))
    # an ink spill that insists on being included
    m.p['Body'] += ball((.09, .03, .08), 9, 5, ink).at(.05, .43, .5) + ball((.03, .02, .05), 6, 4, ink).at(.07, .43, .4) + ball(.022, 5, 4, ink).at(.16, .42, .46)
