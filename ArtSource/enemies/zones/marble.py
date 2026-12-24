"""Marble and Gold: green marble, purple and heavy gold against pale halls."""
from bodies import *

GR, GD, GL, PU, RO, PA = '#2c6b5e', '#ffbf2a', '#fff0c0', '#6a2fa0', '#d9688a', '#3fbfa4'


def veins(on, n, seed, c='#ffbf2a', m='Stone', w=.012, box_=None, steps=3):
    """Gold-filled cracks wandering over a surface."""
    import random
    r = random.Random(seed)
    lo, hi = on.v.min(0), on.v.max(0)
    g = None
    for _ in range(n):
        a = r.uniform(0, TAU); z = r.uniform(lo[2] * .8 + hi[2] * .2, hi[2] * .85 + lo[2] * .15)
        c0 = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, 0))
        pts = []
        for _ in range(steps + 1):
            d = Vector((math.cos(a), math.sin(a), 0))
            k = on.hit(c0 + d * 4 + Vector((0, 0, z)), -d)
            if k: pts.append(k[0] + k[1] * w * .2)
            a += r.uniform(.12, .4) * (1 if _ % 2 else -.4); z += r.uniform(-.09, .09) * (hi[2] - lo[2]) * 1.6
        if len(pts) > 2: g = tube(pts, [w * .5] + [w] * (len(pts) - 2) + [w * .3], 4, c, m, (0, 0)) + g
    return g


@enemy('gilded_statue', .98, 'hop')
def _(m):
    c, pt = GD, PA
    # still on its plinth; it shuffles the whole thing along
    b = box(.4, .36, .07, .015, GR, 'Stone').at(0, 0, 0) + box(.33, .3, .1, .02, '#3f8a78', 'Stone').at(0, 0, .07) + box(.38, .34, .045, .012, GR, 'Stone').at(0, 0, .17)
    b += box(.16, .01, .05, 0, c, 'Gold').at(0, .152, .095)
    t = lathe([(.1, .21), (.12, .24), (.11, .38), (.13, .5), (.165, .62), (.13, .7), (.05, .74)], 11, c, 'Gold', sy=.78)
    b += t
    # toga, patinated in the folds
    for i in range(6):
        u = -1 + i * .4
        b += blade([(u * .11 + .02, .07 + .03 * (1 - u * u), .5), (u * .13, .1 + .04 * (1 - u * u), .36), (u * .14, .09 + .04 * (1 - u * u), .22)], [.035, .042, .035], .035, pt if i % 3 == 1 else c, 'Gold', up=(u * .6, 1, 0), ends=(0, .2))
    b += tube([(-.15, .05, .5), (-.02, .15, .5), (.1, .12, .62), (.12, -.02, .7)], [.03, .045, .045, .03], 6, pt, 'Gold') + torus(.13, .028, 11, 5, c, 'Gold').scale(1, .8, 1).at(0, 0, .46)
    m.add('Body', b, (0, 0, .0))
    # arms went missing in antiquity; the stumps are raised anyway
    m.add('ArmR', tube([(.15, 0, .65), (.25, .03, .67), (.28, .06, .76)], [.05, .045, .04], 7, c, 'Gold', (.6, 0)) + ball((.041, .041, .008), 7, 3, pt, 'Gold').at(.281, .061, .763), (.15, 0, .65))
    m.add('ArmL', tube([(-.15, 0, .65), (-.23, .02, .57)], [.05, .042], 7, c, 'Gold', (.6, 0)) + ball((.04, .012, .04), 7, 3, pt, 'Gold').rot(z=60).at(-.232, .021, .567), (-.15, 0, .65))
    h = ball((.12, .12, .145), 11, 8, c, 'Gold').at(0, .02, .87)
    q = h.copy()
    h += box(.045, .06, .1, .012, c, 'Gold', taper=.6).at(0, .135, .835) + tube([(-.1, .1, .925), (0, .14, .93), (.1, .1, .925)], .018, 5, c, 'Gold')
    for s in (1, -1): h += eye((s * .055, .1, .895), .042, c=GL, pupil=pt, size=.35, lid=.35, tilt=22, skin=c, side=s, m='Gold', seg=8) + tube([(s * .02, .15, .925), (s * .1, .12, .95)], [.014, .01], 4, pt, 'Gold')
    h += mouth(q, .045, .02, .785, lift=-.7, c='#8a4a1a', m='Gold')
    for i in range(9): # laurel
        a = math.radians(40 + 280 * i / 8)
        d = Vector((math.sin(a), math.cos(a), 0))
        h += blade([Vector((0, .01, .95)) + d * .11, Vector((0, .01, .975)) + d * .16, Vector((0, .01, 1.02)) + d * .175], [.02, .034, 0], .015, pt if i % 2 else '#2fa08a', 'Gold', up=d)
    h += ball((.115, .115, .07), 9, 4, c, 'Gold', smooth=False).lumpy(.03, 14, 3).at(0, 0, .98)
    m.add('Head', h, (0, 0, .73))


@enemy('coin_mimic', .66, 'gallop')
def _(m):
    c, lt, dk = GD, '#ffd968', '#a85c12'
    def coin(r, h=.05, star=False, sh=0):
        """A struck coin: milled edge, raised rim."""
        g = lathe([(r, 0), (r, h)], 20, [c, lt][sh], 'Gold', smooth=False)
        g.map(lambda x, y, z: (x * (1 if int(round(math.atan2(y, x) / TAU * 20)) % 2 else .93), y * (1 if int(round(math.atan2(y, x) / TAU * 20)) % 2 else .93), z))
        g += lathe([(0, h * .9), (r * .74, h * .9), (r * .78, h * 1.25), (r * .92, h * 1.25), (r * .95, h)], 14, lt, 'Gold', smooth=False, caps=False)
        if star: g += plate(o_star(r * .5, r * .24), .02, 0, dk, 'Gold').rot(x=90).at(0, 0, h * 1.02)
        return g
    # a tidy stack of savings, until it opens
    b = None
    for i, (r, dx, dy, t) in enumerate(((.2, 0, 0, 0), (.23, .02, .01, -3), (.215, -.02, 0, 2), (.235, .01, .0, -2))): b = coin(r, sh=i % 2).rot(x=t, y=-t).at(dx, dy, .13 + i * .053) + b
    z = .345
    b += cyl(.17, .012, 12, 0, '#5a1450', 'Skin').at(.01, 0, z + .004)
    for i in range(7):
        a = math.radians(-78 + 26 * i); b += cone(.03, .07, 4, '#fffbe8', 'Gold').at(.01 + .19 * math.sin(a), .19 * math.cos(a), z + .005)
    b += tube(spline([(0, .02, z + .03), (.02, .2, z + .06), (.05, .33, z), (.08, .37, z - .14)], 6), [(.08, .02), (.075, .022), (.065, .022), (.06, .02), (.05, .018), (.02, .01)], 6, '#e04ad0', 'Skin')
    for x, y, zz, rx, ry in ((.31, -.12, .34, 60, 30), (-.31, -.16, .5, -50, 40), (.15, -.3, .66, 20, 60)): b += lathe([(.055, 0), (.055, .016)], 9, lt, 'Gold').rot(x=rx, y=ry).at(x, y, zz) # small change
    m.add('Body', b, (0, 0, .13))
    h = None
    for i, (r, dx, dy) in enumerate(((.235, 0, 0), (.215, .015, -.01), (.235, -.01, .01), (.2, .015, 0))): h = coin(r, star=i == 3, sh=(i + 1) % 2).at(dx, dy, i * .053) + h
    h += cyl(.17, .012, 12, 0, '#5a1450', 'Skin').at(0, 0, -.012)
    for i in range(7):
        a = math.radians(-65 + 26 * i - 13); h += cone(.03, .08, 4, '#fffbe8', 'Gold').rot(x=180).at(.2 * math.sin(a), .2 * math.cos(a), .004)
    for s in (1, -1): h += eye((s * .095, .2, .125), .072, (0, 0), lid=.32, tilt=30, skin=PU, size=.42, side=s, iris='#e04ad0')
    m.add('Head', h.rot(x=24).at(0, -.02, .46), (0, -.2, .38))
    legs(m, .11, .17, .035, .03, PU, foot=(.06, .1, .06), fc=PU, footx=.13)


@enemy('marble_hound', .86, 'gallop')
def _(m):
    c, lt = '#23564c', '#3f8a78'
    b = tube([(0, -.34, .5), (0, -.2, .5), (0, .02, .52), (0, .2, .56), (0, .28, .6)], [(.09, .1), (.095, .09), (.12, .15), (.14, .18), (.09, .11)], 10, c, 'Stone')
    b += veins(b, 6, 7, w=.02)
    b += torus(.105, .028, 11, 5, GD, 'Gold').rot(x=48).at(0, .3, .66) + plate(o_star(.05, .025), .02, 0, '#c23ad0', 'Gold').at(0, .42, .57)
    m.add('Body', b, (0, -.05, .5))
    h = tube([(0, .22, .6), (0, .32, .74), (0, .38, .82)], [(.09, .1), (.075, .085), (.08, .085)], 9, c, 'Stone')
    h += tube([(0, .3, .84), (0, .42, .85), (0, .56, .8), (0, .68, .765)], [(.085, .08), (.09, .08), (.055, .05), (.042, .035)], 9, c, 'Stone') + ball((.03, .025, .025), 6, 4, GD, 'Gold').at(0, .72, .78)
    for s in (1, -1):
        h += eye((s * .06, .46, .885), .046, (0, 0), c=GL, pupil='#1b3a34', size=.38, lid=.4, tilt=24, skin=lt, side=s, seg=8)
        if s > 0: h += blade([(s * .06, .34, .9), (s * .1, .24, 1.0), (s * .1, .1, 1.04)], [.035, .045, 0], .025, lt, 'Stone', up=(s, 0, .5), ends=(0, 0))
        else: h += box(.05, .06, .06, .01, lt, 'Stone').rot(x=30, y=-12).at(-.065, .32, .9) + box(.052, .062, .014, 0, GD, 'Gold').rot(x=30, y=-12).at(-.077, .298, .945) # an ear chipped off, and gilded over
        h += tube([(s * .045, .58, .775), (s * .062, .48, .79)], [.006, .01], 4, GD, 'Gold')
    for i in range(5):
        a = math.radians(-100 + 50 * i); d = Vector((math.sin(a), 0, math.cos(a)))
        h += blade([Vector((0, .36, .84)) + d * .085, Vector((0, .33, .84)) + d * .135, Vector((0, .28, .84)) + d * .16], [.018, .034, 0], .014, GD, 'Gold', up=(0, 1, 0))
    m.add('Head', h, (0, .22, .62))
    m.add('Tail', tube(spline([(0, -.36, .52), (0, -.48, .46), (0, -.58, .52), (0, -.62, .66)], 6), [.035, .03, .026, .022, .018, .006], 6, c, 'Stone'), (0, -.36, .52))
    quadlegs(m, .09, .2, .48, .09, -.28, .48, .06, .032, c, (.05, .075, .05), GD, 'Stone', bend=.13, rb=.075, prole='Gold')


@enemy('cherub', .78, 'flap', hover=.55)
def _(m):
    c, dk = '#e8899a', '#b8506e'
    b = soft([((0, 0, .34), (.17, .15, .17), c), ((0, -.02, .2), (.15, .14, .12), c)], .05, .088, 'Stone')
    b += tube(spline([(-.17, .03, .2), (-.08, .16, .17), (.06, .17, .19), (.17, .03, .26), (.05, -.15, .24), (-.17, .03, .2)], 8), .042, 5, PU, 'Leaf') + blade([(.14, .1, .2), (.22, .1, .1), (.26, .06, -.02)], [.03, .05, 0], .02, PU, 'Leaf', up=(0, 1, 0))
    b.paint(lambda x, y, z, o: PU if z < .27 and o != rgb(GD) else None)
    m.add('Body', b, (0, 0, .3))
    h = ball((.155, .145, .145), 11, 8, c, 'Stone').at(0, .03, .6)
    q = h.copy()
    for s in (1, -1): h += ball((.055, .04, .05), 7, 5, '#ff9aa8', 'Stone').at(s * .085, .13, .56)
    h += eyes(q, .06, .635, .045, lid=.46, tilt=-16, skin=dk, size=.5, c=GL) + mouth(q, .035, .02, .54, lift=.9, m='Stone')
    for i in range(7): # curls
        a = math.radians(-115 + 230 * i / 6); d = Vector((math.sin(a), -.1, math.cos(a)))
        h += torus(.036, .026, 5, 3, GD, 'Gold').rot(x=90, z=i * 25).at(*(Vector((0, .0, .61)) + d * .145))
    h += torus(.11, .018, 12, 3, GD, 'Glow').rot(x=-12).at(0, -.02, .83)
    m.add('Head', h, (0, .02, .48))
    # one blessing, freshly gilded
    sh = plate(scaled(o_shield(.11, .14), 1), .045, .0, PU, 'Leaf', edge=GD) + plate(o_star(.055, .026), .03, 0, GD, 'Gold').at(0, .02, .02)
    arm(m, 1, (.14, .02, .42), (.23, .22, .4), .05, .04, c, (.26, .08, .34), .045, c, role='Stone', item=sh.rot(z=-12).at(.23, .3, .4))
    arm(m, -1, (.14, .02, .42), (.27, .1, .53), .05, .04, c, (.26, .06, .4), .045, c, role='Stone', item=tube([(-.27, .04, .56), (-.24, .32, .62)], .013, 5, GD, 'Gold') + lathe([(.016, 0), (.03, .05), (.065, .1), (.05, .1)], 7, GD, 'Gold').rot(x=-80, z=-6).at(-.24, .3, .615))
    for s in (1, -1): b += tube([(s * .08, .04, .18), (s * .12, .14, .1), (s * .12, .08, .0)], [.07, .06, .035], 7, c, 'Stone') + ball((.04, .06, .03), 6, 4, c, 'Stone').at(s * .12, .1, -.01)
    m.p['Body'] = b
    m.both('Wing', featherwing(.24, GL, GD, 4, .19, .15, .024, 'Leaf').at(.09, -.12, .4), (.09, -.12, .4))


@enemy('bust_roller', .8, 'roll', rotor='x')
def _(m):
    c, dk, dr = RO, '#a83f68', PU
    # a fluted column drum for a wheel, turned sideways
    w = lathe([(.21, -.16), (.235, -.145), (.235, .145), (.21, .16)], 20, dr, 'Stone', smooth=False)
    w.map(lambda x, y, z: (x * (1 - (.15 if int(round(math.atan2(y, x) / TAU * 20)) % 2 else 0)), y * (1 - (.15 if int(round(math.atan2(y, x) / TAU * 20)) % 2 else 0)), z))
    for s in (1, -1):
        w += cyl(.14, .02, 12, .005, GD, 'Gold').at(0, 0, .16 if s > 0 else -.18) + box(.24, .035, .012, 0, dr, 'Stone').at(0, 0, .18 if s > 0 else -.192)
    m.add('Rotor', w.rot(y=90).at(0, 0, .235), (0, 0, .235), '')
    b = None
    for s in (1, -1): b = tube([(s * .2, 0, .235), (s * .22, .0, .4), (s * .1, 0, .5)], [.028, .03, .04], 6, GD, 'Gold') + b
    b += lathe([(.09, .47), (.15, .49), (.13, .53), (.09, .56)], 11, GD, 'Gold')
    b += lathe([(.1, .54), (.2, .6), (.17, .68), (.09, .74)], 11, c, 'Stone', sy=.7) # shoulders cut off as busts are
    h = ball((.145, .15, .17), 11, 8, c, 'Stone').at(0, .03, .86)
    q = h.copy()
    h += tube([(0, .16, .93), (0, .225, .85), (0, .18, .82)], [.025, .042, .03], 6, c, 'Stone')
    h += eyes(q, .062, .885, .05, lid=.3, tilt=-20, skin=dk, size=.42, c=GL, look=(0, -4)) + torus(.04, .02, 8, 4, dk, 'Stone').rot(x=90).scale(1, 1, 1.2).at(0, .165, .755) + ball((.03, .012, .04), 7, 4, '#3a1028', 'Stone').at(0, .17, .755)
    for i in range(12): # windswept curls, all blown backwards
        a = TAU * i / 12; r = .1 if i % 2 else .15
        h += torus(.036, .025, 6, 4, dk if i % 3 else mix(dk, c, .4), 'Stone').rot(y=90, z=i * 30).at(r * math.sin(a), r * math.cos(a) * .85 - .02, 1.0 - (.02 if i % 2 else .07) - (.04 if r * math.cos(a) < 0 else 0))
    h += blade([(-.1, -.1, .98), (-.12, -.26, 1.0), (-.1, -.36, .95)], [.03, .04, 0], .03, dk, 'Stone') + blade([(.08, -.1, .96), (.1, -.28, .96), (.13, -.38, 1.0)], [.03, .04, 0], .03, dk, 'Stone')
    b += h + veins(q, 2, 3, w=.01)
    m.add('Body', b, (0, 0, .235))


@enemy('column_crawler', .66, 'scuttle')
def _(m):
    c, dk = '#4fae9a', GR
    # a fallen column that grew legs; the capital looks out
    b = tube([(0, -.56, .34), (0, -.52, .34), (0, .14, .34), (0, .18, .34)], [.16, .185, .16, .15], 20, c, 'Stone', (0, 0), smooth=False)
    b.map(lambda x, y, z: (x * (1 - (.17 if int(round(math.atan2(z - .34, x) / TAU * 20)) % 2 else 0)), y, .34 + (z - .34) * (1 - (.17 if int(round(math.atan2(z - .34, x) / TAU * 20)) % 2 else 0))))
    b += tube([(0, -.64, .34), (0, -.6, .34), (0, -.54, .34), (0, -.52, .34)], [.18, .215, .215, .19], 14, dk, 'Stone', (0, 0))
    b += torus(.17, .022, 14, 4, GD, 'Gold').rot(x=90).at(0, .16, .34)
    b += ball((.1, .012, .1), 8, 3, '#2a1a34', 'Stone').at(0, -.64, .34)
    # broken chunk out of the shaft, and a pigeon's idea of a home
    b += blade([(-.06, -.3, .52), (0, -.24, .56), (.07, -.2, .52)], [.02, .04, 0], .03, GD, 'Gold')
    m.add('Body', b, (0, -.1, .34))
    h = tube([(0, .16, .34), (0, .26, .34), (0, .36, .34)], [.15, .17, .235], 12, c, 'Stone', (0, 0))
    h += box(.56, .08, .5, .02, dk, 'Stone').at(0, .4, .09) + box(.46, .03, .4, .012, GD, 'Gold').at(0, .44, .14)
    for s in (1, -1): # volutes make the brows
        for z0 in (.54,):
            h += torus(.085, .034, 11, 5, c, 'Stone').rot(x=90).at(s * .2, .45, z0 - .02) + ball((.03, .03, .03), 6, 4, GD, 'Gold').at(s * .2, .47, z0 - .02)
        h += eye((s * .105, .44, .36), .085, (0, 2), lid=.34, tilt=18, skin=dk, size=.44, side=s)
        h += blade([(s * .15, .3, .2), (s * .24, .42, .16), (s * .3, .5, .2)], [.04, .05, 0], .02, PU, 'Leaf', up=(0, 0, 1))
    q = box(.46, .05, .4, .012).at(0, .44, .14)
    h += band(q, [(-.12, .0), (-.06, .015), (0, .02), (.06, .015), (.12, 0)], [(-.12, -.02), (-.06, -.035), (0, -.04), (.06, -.035), (.12, -.02)], (0, .22), '#2a1a34', 'Stone')
    h += teeth(q, [(-.075, .235), (.0, .24), (.075, .235)], .03, .016, m='Stone')
    m.add('Head', h, (0, .17, .34))
    buglegs(m, GD, .26, .12, .26, (.06, -.16, -.4), (.18, -.18, -.56), .032, .16, 'Gold', seg=5)


@enemy('midas_priest', 1.08, 'glide')
def _(m):
    c, c2 = PU, '#8f4fc8'
    b = lathe([(.26, 0), (.27, .04), (.2, .2), (.16, .4), (.15, .54), (.09, .64), (0, .66)], 13, c, 'Leaf', sy=.86)
    b.map(lambda x, y, z: (x * (1 + .06 * math.cos(6 * math.atan2(y, x)) * max(0, 1 - z / .4)), y * (1 + .06 * math.cos(6 * math.atan2(y, x)) * max(0, 1 - z / .4)), z))
    b.paint(lambda x, y, z, o: GD if z < .05 else None)
    b += blade([(0, .1, .6), (0, .17, .36), (0, .24, .06)], [.055, .06, .075], .02, GL, 'Leaf', up=(0, 1, .2), ends=(0, 0))
    for z in (.18, .32, .46): b += plate(o_star(.035, .018), .02, 0, GD, 'Gold').at(0, .245 - (z - .1) * .22, z)
    b += lathe([(.16, .55), (.21, .54), (.2, .58), (.1, .66)], 13, GD, 'Gold', sy=.86, caps=False)
    # gold is creeping up the hem where people have knelt
    for i in range(6):
        a = math.radians(60 * i + 30); d = Vector((math.sin(a), math.cos(a) * .86, 0))
        b += blade([d * .265 + Vector((0, 0, .02)), d * .225 + Vector((0, 0, .13)), d * .2 + Vector((0, 0, .24))], [.05, .03, 0], .02, GD, 'Gold', up=d, ends=(0, 0))
    m.add('Body', b, (0, 0, .0))
    h = ball((.125, .12, .14), 11, 8, '#e8b088').at(0, .02, .78)
    h.paint(lambda x, y, z, o: GD if x < -.012 else None)     # one half already turned
    h.m = ['Gold' if x == rgb(GD) else 'Skin' for x in h.c]
    q = h.copy()
    h += eyes(q, .055, .8, .046, lid=.44, tilt=12, skin='#8a4a5a', size=.42) + tube([(0, .125, .8), (0, .18, .75)], [.018, .03], 6, GD, 'Gold') + mouth(q, .05, .02, .7, lift=.9, blocks=3, tc=GD)
    h += tube([(0, .12, .69), (0, .16, .6), (0, .15, .5)], [.05, .04, .005], 6, GL, 'Leaf')
    # a mitre shaped like an open purse
    h += lathe([(.13, .86), (.15, .88), (.16, .98), (.12, 1.09), (.06, 1.13), (.1, 1.2), (.06, 1.18)], 12, c2, 'Leaf', sy=.8) + lathe([(.135, .85), (.155, .87), (.15, .91)], 12, GD, 'Gold', sy=.82, caps=False) + torus(.07, .022, 9, 4, GD, 'Gold').scale(1, .85, 1).at(0, 0, 1.125)
    h += cyl(.05, .02, 9, .005, GD, 'Gold').rot(x=-90).at(0, .11, .99)
    m.add('Head', h, (0, 0, .64))
    def hand(s): # enormous gilded hands
        g = ball((.085, .05, .1), 8, 6, GD, 'Gold')
        for i in range(4): g += tube([((i - 1.5) * .042, 0, .07), ((i - 1.5) * .058, .015, .15), ((i - 1.5) * .06, .04, .2 - .012 * abs(i - 1.5) * 2)], [.026, .024, .02], 5, GD, 'Gold')
        return g + tube([(-s * .07, .01, 0), (-s * .13, .03, .06)], [.03, .024], 5, GD, 'Gold')
    for s, p, r in ((1, (.36, .16, .62), -14), (-1, (.33, .24, .5), 24)):
        g = tube([(s * .13, 0, .56), (s * .25, .04, .46), (s * (p[0] - .02), p[1] - .03, p[2] - .1)], [.05, .065, .1], 8, c, 'Leaf', (.5, 0)) + hand(s).rot(x=r, y=s * 12).at(s * p[0], p[1], p[2])
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .13, 0, .56))
    m.p['ArmL'] += ball((.055, .055, .052), 8, 6, GD, 'Gold').at(-.33, .34, .52) + tube([(-.33, .34, .56), (-.32, .34, .61)], .01, 4, GR, 'Leaf') + blade([(-.33, .34, .58), (-.38, .34, .62)], [.025, 0], .01, GR, 'Leaf')


@enemy('gold_centurion', 1.3, 'march')
def _(m):
    c, dk = GD, '#c77a12'
    b = lathe([(.14, .4), (.17, .46), (.16, .54), (.21, .68), (.22, .78), (.13, .86), (.07, .88)], 12, c, 'Gold', sy=.76)
    for s in (1, -1): b += ball((.1, .05, .07), 8, 5, '#ffd45a', 'Gold').at(s * .09, .135, .74) + ball((.045, .03, .035), 6, 4, '#ffd45a', 'Gold').at(s * .05, .125, .6) + ball((.045, .03, .035), 6, 4, '#ffd45a', 'Gold').at(s * .05, .13, .53)
    for i in range(9): # pteruges
        a = TAU * i / 9; d = Vector((math.sin(a), math.cos(a) * .78, 0))
        b += blade([d * .16 + Vector((0, 0, .44)), d * .2 + Vector((0, 0, .34)), d * .22 + Vector((0, 0, .25))], [.045, .05, .045], .022, PU if i % 2 else '#8f4fc8', 'Leaf', up=d, ends=(0, .2))
    b += cyl(.18, .05, 12, .01, dk, 'Gold').scale(1, .8, 1).at(0, 0, .42)
    for i in range(5): # cloak
        u = -1 + i / 2; b += blade([(u * .16, -.14, .84), (u * .24, -.24, .5), (u * .27, -.28, .2)], [.07, .09, .08], .025, PU if i % 2 else '#7d3fb8', 'Leaf', up=(0, 1, 0), ends=(0, .1))
    m.add('Body', b, (0, 0, .4))
    h = ball((.13, .13, .15), 11, 7, GR, 'Stone').at(0, .02, 1.0)
    h += sum((eye((s * .055, .115, 1.01), .042, c=GL, pupil=GR, size=.4, lid=.42, tilt=28, skin=c, side=s, seg=8) for s in (1, -1)), None)
    h += dome((.165, .165, .17), 12, 4, c, 'Gold', deg=95).at(0, .0, 1.02) + box(.3, .06, .03, .008, dk, 'Gold').at(0, .13, 1.045)
    for s in (1, -1): h += plate([(0, 0), (.06, .01), (.05, -.17), (-.02, -.13)], .1, .012, c, 'Gold').rot(z=80 * s).at(s * .135, .06, 1.04)
    # a crest worn side to side, like the officers
    cr = [(-.27, -.02)] + [(.27 * math.sin(math.radians(a)), .27 * math.cos(math.radians(a))) for a in range(-80, 81, 20)] + [(.27, -.02), (.16, 0), (.12, .11), (0, .16), (-.12, .11), (-.16, 0)]
    h += plate(cr, .07, .016, PU, 'Leaf').at(0, 0, 1.07)
    m.add('Head', h, (0, 0, .87))
    # the shield is the point
    sc = plate(o_rect(.5, .74, .05), .05, .016, PU, 'Leaf', edge=c)
    sc += ball((.1, .06, .1), 10, 5, c, 'Gold').at(0, .02, 0)
    for s in (1, -1): sc += blade([(s * .08, .03, 0), (s * .16, .03, .1), (s * .2, .03, .28)], [.03, .045, 0], .02, c, 'Gold', up=(0, 1, 0)) + blade([(s * .08, .03, 0), (s * .16, .03, -.1), (s * .2, .03, -.28)], [.03, .045, 0], .02, c, 'Gold', up=(0, 1, 0))
    sc += blade([(0, .03, .08), (0, .04, .2), (0, .03, .32)], [.02, .04, 0], .02, c, 'Gold', up=(0, 1, 0)) + blade([(0, .03, -.08), (0, .04, -.2), (0, .03, -.32)], [.02, .04, 0], .02, c, 'Gold', up=(0, 1, 0))
    sc.map(lambda x, y, z: (x, y - x * x * 1.1, z))
    arm(m, -1, (.21, 0, .78), (.24, .27, .58), .06, .05, c, (.34, .06, .56), .065, GR, role='Gold', hrole='Stone', item=sc.rot(z=14).at(-.25, .37, .55) + dome((.11, .11, .1), 9, 3, c, 'Gold').rot(y=-25).at(-.22, 0, .79))
    sw = plate([(-.035, 0), (.035, 0), (.045, .3), (0, .44), (-.045, .3)], .03, .012, GL, 'Gold').at(0, 0, .06) + box(.14, .05, .035, .01, dk, 'Gold').at(0, 0, .035) + cyl(.022, .1, 6, 0, PU, 'Leaf').at(0, 0, -.06) + ball(.035, 6, 4, dk, 'Gold').at(0, 0, -.075)
    arm(m, 1, (.21, 0, .78), (.4, .14, .66), .06, .05, c, (.36, -.03, .58), .065, GR, role='Gold', hrole='Stone', item=sw.rot(x=-35, y=14).at(.4, .16, .68) + dome((.11, .11, .1), 9, 3, c, 'Gold').rot(y=25).at(.22, 0, .79))
    legs(m, .1, .4, .07, .055, GR, foot=(.075, .13, .07), fc=dk, role='Stone', frole='Gold', footx=.12, extra=lathe([(.06, .08), (.07, .2), (.075, .26), (.05, .28)], 8, c, 'Gold').at(.115, .01, 0))


@enemy('colossus_of_aurum', 2.0, 'stomp')
def _(m):
    c, lt, g, dk = '#1f5a4e', '#3f8a78', GD, '#123a38'
    b = lathe([(.0, .56), (.26, .58), (.3, .72), (.27, .86), (.4, 1.1), (.48, 1.3), (.4, 1.45), (.16, 1.52)], 12, c, 'Stone', sy=.72, p=2.5)
    b += veins(b, 6, 11, w=.017)
    # gold plates held on by habit: they stand off the stone, one already slipping
    def slab(o, t=.06): return plate(o, t, .018, g, 'Gold', edge='#e89a1a')
    b += slab([(-.36, .2), (-.05, .24), (-.04, -.1), (-.18, -.2), (-.34, -.08)]).rot(x=-6, z=12).at(.0, .33, 1.22) + slab([(.36, .16), (.05, .2), (.04, -.14), (.18, -.24), (.34, -.12)]).rot(x=-6, z=-12, y=7).at(.02, .35, 1.18)
    for i, z in enumerate((.9, .76)): b += slab([(-.17, .055), (.17, .055), (.14, -.055), (-.14, -.055)]).rot(y=(-4, 9)[i]).at((0, .02)[i], .25, z)
    b += cyl(.32, .09, 12, .02, g, 'Gold', p=2.5).scale(1, .74, 1).at(0, 0, .56) + plate(o_ellipse(.09, .09, 10), .05, .015, PU, 'Stone').at(0, .26, .61)
    for i in range(5):
        u = -1 + i / 2; b += blade([(u * .22, .2 - .06 * abs(u), .56), (u * .27, .24 - .06 * abs(u), .44), (u * .28, .22 - .06 * abs(u), .32)], [.07, .075, .05], .03, PU if i % 2 else '#8f4fc8', 'Leaf', up=(0, 1, 0), ends=(0, .2))
    m.add('Body', b, (0, 0, .6))
    h = ball((.17, .17, .21), 11, 8, c, 'Stone', p=2.4).at(0, .08, 1.66)
    h += box(.06, .08, .15, .015, lt, 'Stone', taper=.6).at(0, .24, 1.6)
    for s in (1, -1): h += eye((s * .085, .2, 1.71), .055, c='#ffe45a', pupil='#8a3a00', size=.32, lid=0, side=s, m='Glow') + box(.14, .08, .05, .012, lt, 'Stone').rot(y=s * -16).at(s * .085, .225, 1.755)
    for i in range(5): h += box(.05, .06, .14 - .03 * abs(i - 2), .012, lt, 'Stone', taper=1.0).at((i - 2) * .058, .2, 1.44 + .025 * abs(i - 2)) # braided beard
    # the crown is a temple roof
    h += box(.5, .4, .05, .012, g, 'Gold').at(0, .06, 1.85) + plate([(-.27, 0), (.27, 0), (0, .17)], .4, .02, lt, 'Stone', edge=g).at(0, .06, 1.9) + plate([(-.17, .025), (.17, .025), (0, .13)], .02, 0, PU, 'Stone').at(0, .27, 1.905)
    for s in (1, -1): h += ball((.04, .04, .05), 6, 4, g, 'Gold').at(s * .25, .2, 1.93)
    m.add('Head', h, (0, .02, 1.48))
    def big(s):
        a = ball((.17, .17, .17), 10, 7, c, 'Stone').at(s * .56, 0, 1.34) + tube([(s * .58, 0, 1.24), (s * .68, .04, 1.0)], [.1, .1], 9, lt, 'Stone') + ball(.105, 8, 6, dk, 'Stone').at(s * .69, .05, .97)
        a += tube([(s * .69, .05, .97), (s * .7, .2, .72)], [.1, .13], 9, c, 'Stone') + box(.22, .24, .2, .05, lt, 'Stone').at(s * .7, .24, .5)
        for i in range(3): a += box(.065, .08, .12, .02, lt, 'Stone').at(s * .7 + (i - 1) * .072, .37, .52)
        a += dome((.23, .22, .19), 11, 4, g, 'Gold').rot(y=s * 22).at(s * .56, 0, 1.36) + lathe([(.15, -.1), (.165, 0), (.14, .1)], 10, g, 'Gold', caps=False).rot(x=30).at(s * .7, .13, .84)
        return a
    m.add('ArmL', big(-1), (-.5, 0, 1.36))
    col = lathe([(.13, 0), (.14, .03), (.11, .07), (.1, .72), (.13, .76), (.16, .82), (.16, .86)], 14, '#f2e6d8', 'Stone', smooth=False)
    col += torus(.115, .03, 12, 4, g, 'Gold').at(0, 0, .74) + torus(.125, .025, 12, 4, g, 'Gold').at(0, 0, .08)
    m.add('ArmR', big(1) + col.at(0, 0, -.3).rot(x=-24, y=16).at(.7, .3, .54), (.5, 0, 1.36))
    g_ = tube([(.18, 0, .6), (.21, .03, .34)], [.14, .12], 9, c, 'Stone') + ball(.12, 9, 6, dk, 'Stone').at(.21, .03, .33) + tube([(.21, .03, .32), (.22, .0, .12)], [.12, .14], 9, c, 'Stone') + shoe(.17, .25, .16, lt, 'Stone').at(.22, 0, 0)
    g_ += plate(o_shield(.11, .13), .05, .018, g, 'Gold', edge='#e89a1a').rot(x=8).at(.215, .165, .24)
    m.both('Leg', g_, (.18, 0, .6))
