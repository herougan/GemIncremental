"""The Last Fire: bone, violet and poison-yellow fire against basalt and lava."""
from bodies import *

VI, VD, MA, BO, F1, F2, IN = '#7a45d0', '#4c2a94', '#e0489a', '#fff0d2', '#ffe13a', '#b8ff3a', '#241540'


def flame(p, h, r, c=F1, c2=F2, lean=(0, -.3), m='Glow', seg=5):
    """One lick of fire with a hotter heart."""
    p = Vector(p)
    d = Vector((lean[0], lean[1], 0)) * h
    return tube([p, p + d * .15 + Vector((0, 0, h * .3)), p + d * .55 + Vector((0, 0, h * .68)), p + d + Vector((0, 0, h))], [r * .7, r, r * .6, 0], seg, c, m, (.4, 0), smooth=False)


@enemy('imp', .7, 'flap', hover=.4)
def _(m):
    c, dk = MA, '#9c2a74'
    b = lathe([(0, .16), (.1, .17), (.14, .26), (.115, .38), (.05, .46), (0, .47)], 10, c, sy=.95)
    b.paint(lambda x, y, z, o: '#ffb0d4' if y > .07 and z < .4 else None)
    m.add('Body', b, (0, 0, .32))
    h = ball((.18, .145, .14), 11, 7, c).at(0, .02, .57)
    q = h.copy()
    h += eyes(q, .078, .595, .07, c=F1, slit=.4, lid=.3, tilt=30, skin=dk, size=.5) + mouth(q, .11, .055, .515, lift=.7, fangs=4, fang=.035, c=IN)
    h += cone(.022, .07, 5, dk).rot(x=-75).at(0, .16, .55)
    for s in (1, -1):
        h += blade([(s * .15, .01, .58), (s * .28, -.02, .66), (s * .4, -.05, .67)], [.06, .075, 0], .035, c, up=(0, 1, 0), ends=(0, 0)) + blade([(s * .17, .035, .59), (s * .28, .01, .65), (s * .36, -.02, .665)], [.03, .045, 0], .02, '#ffb0d4', up=(0, 1, 0), ends=(0, 0))
        h += tube([(s * .08, .03, .68), (s * .11, .05, .77), (s * .07, .1, .83)], [.034, .025, .002], 6, BO)
    m.add('Head', h, (0, 0, .45))
    # the family pitchfork is a dinner fork
    fk = tube([(0, 0, -.22), (0, 0, .2)], .014, 5, '#d8d4f0', 'Metal') + box(.09, .016, .05, .004, '#d8d4f0', 'Metal').at(0, 0, .19) + sum((box(.014, .014, .12, 0, '#d8d4f0', 'Metal').at(x, 0, .23) for x in (-.036, -.012, .012, .036)), None)
    arm(m, 1, (.11, 0, .4), (.27, .14, .4), .03, .024, c, (.22, .02, .3), .038, dk, item=fk.rot(x=-12, y=10).at(.27, .15, .43))
    arm(m, -1, (.11, 0, .4), (.21, .14, .3), .03, .024, c, (.22, .0, .32), .038, dk)
    m.add('Tail', tube(spline([(0, -.1, .22), (0, -.24, .14), (.08, -.34, .2), (.04, -.4, .34)], 7), [.03, .024, .02, .018, .016, .014, .012], 5, c) + plate([(0, -.02), (.06, .03), (.0, .13), (-.06, .03)], .025, .006, dk).at(.04, -.4, .34), (0, -.1, .22))
    legs(m, .06, .2, .034, .026, c, foot=(.045, .07, .035), fc=dk, footy=.02)
    m.both('Wing', batwing(.34, .24, dk, IN, 3, rise=.14, br=.013).rot(z=-22).at(.07, -.09, .4), (.07, -.09, .4))


@enemy('lava_slug', .6, 'crawl')
def _(m):
    c, cr = '#ffb02e', '#4a3a78'
    b = tube(spline([(0, -.52, .03), (0, -.34, .12), (0, -.05, .19), (0, .2, .17), (0, .36, .2)], 9), [(.03, .02), (.15, .11), (.21, .18), (.17, .15), (.13, .13)], 11, c, 'Glow')
    b.paint(lambda x, y, z, o: '#ff7a1f' if z < .09 else (F1 if z > .3 else None))
    b.map(lambda x, y, z: (x * (1.15 if z < .05 else 1), y, max(z, 0)))
    # a cooled crust in plates, glow showing at every join
    q = b.copy()
    for y, a, r, h_ in ((-.36, 0, .11, .08), (-.2, -38, .12, .1), (-.2, 36, .115, .09), (-.05, 0, .13, .14), (.08, -44, .1, .09), (.09, 42, .11, .1), (.2, 0, .1, .09), (-.05, -78, .09, .06), (-.07, 78, .09, .06)):
        d = Vector((math.sin(math.radians(a)), 0, math.cos(math.radians(a))))
        k = q.hit(Vector((0, y, .1)) + d * 2, -d)
        if k: b += lathe([(r, -.04), (r * .92, .03), (r * .55, h_)], 6, cr if abs(a) < 60 else '#5f4a92', 'Skin', smooth=False).lumpy(.03, 9, y * 30).aim(d).at(*k[0])
    m.add('Body', b, (0, -.05, .02))
    h = tube([(0, .3, .2), (0, .42, .25), (0, .48, .25)], [(.13, .12), (.14, .12), (.11, .1)], 10, c, 'Glow')
    q = h.copy()
    h += mouth(q, .07, .035, .22, lift=.5, c=IN)
    for s in (1, -1): h += tube([(s * .06, .42, .33), (s * .1, .46, .43), (s * .11, .46, .5)], [.034, .028, .034], 6, cr) + eye((s * .11, .465, .53), .068, lid=.44, tilt=14, skin=cr, size=.48, side=s) + tube([(s * .06, .56, .2), (s * .09, .63, .17)], [.018, .01], 4, '#ff7a1f', 'Glow')
    m.add('Head', h, (0, .32, .2))


@enemy('hellhound', .88, 'gallop')
def _(m):
    c, dk = VI, IN
    b = tube([(0, -.32, .46), (0, -.18, .46), (0, .04, .5), (0, .2, .54)], [(.09, .1), (.1, .1), (.15, .17), (.13, .15)], 10, c)
    for y, r in ((-.12, .125), (-.03, .15), (.06, .165), (.15, .165)): b += torus(r, .02, 8, 3, BO, 'Bone', arc=250).rot(x=90).rot(y=-55 - 180).at(0, y, .5) # ribs worn outside
    b += sum((flame((0, -.3 + .13 * i, .56 + .025 * i), .2 + .05 * (i % 2), .06, F1 if i % 2 else F2, (0, -.6)) for i in range(4)), None)
    m.add('Body', b, (0, -.05, .48))
    # a skull for a face, mane on fire
    h = ball((.12, .13, .11), 10, 7, BO, 'Bone').at(0, .36, .7) + tube([(0, .42, .67), (0, .56, .64), (0, .68, .63)], [(.085, .055), (.06, .045), (.045, .032)], 8, BO, 'Bone')
    h += tube([(0, .34, .6), (0, .5, .55), (0, .64, .55)], [(.08, .035), (.055, .028), (.035, .02)], 7, '#e8d0a8', 'Bone') + tube([(0, .18, .56), (0, .3, .64)], [.12, .1], 9, c)
    for s in (1, -1):
        h += decal(ball((.12, .13, .11), 10, 7).at(0, .36, .7), o_ellipse(.045, .038, 8), (s * .062, .715), dk, 'Bone', lift=.012, rings=1) + ball((.02, .018, .02), 6, 4, F1, 'Glow').at(s * .064, .478, .715)
        h += sum((cone(.013, .05, 4, '#ffffff', 'Bone').rot(x=180).at(s * (.062 - .01 * k), .5 + .07 * k, .615) for k in range(3)), None)
        h += tube(spline([(s * .08, .3, .78), (s * .19, .24, .84), (s * .24, .26, .96)], 4), [.04, .034, .024, .002], 6, dk, 'Bone')
        h += ball((.014, .012, .014), 5, 3, dk, 'Bone').at(s * .02, .715, .645)
    for i, (x, z, hh) in enumerate(((0, .78, .34), (.09, .72, .3), (-.09, .72, .3), (.14, .62, .24), (-.14, .62, .24))): h += flame((x, .22 - .02 * i, z), hh, .075, [F1, F2, '#ffa52e'][i % 3], (x * 1.5, -.7))
    m.add('Head', h, (0, .2, .58))
    m.add('Tail', tube([(0, -.34, .48), (0, -.46, .5), (0, -.56, .58)], [.035, .03, .026], 6, c) + flame((0, -.56, .56), .24, .07, F1, F2, (0, -.4)) + flame((.02, -.54, .55), .16, .05, F2, F2, (.3, -.1)), (0, -.34, .48))
    quadlegs(m, .1, .16, .46, .1, -.28, .44, .065, .035, c, (.055, .08, .05), BO, claw=BO, bend=.12, rb=.075, prole='Bone', seg=5)


@enemy('damned_soul', .96, 'hover', hover=.2)
def _(m):
    c, lt, dk = '#6fe0c8', '#c8fff0', '#2a8f8a'
    # a sigh with a prison number
    P = spline([(.1, -.3, .06), (-.04, -.16, .1), (.03, -.04, .26), (0, 0, .5), (0, .02, .74), (0, .02, .9)], 12)
    b = tube(P, [(.0, .0), (.04, .03), (.09, .07), (.17, .13), (.185, .15), (.16, .14), (.08, .08)], 11, c, 'Skin')
    b.paint(lambda x, y, z, o: lt if z > .8 else (dk if z < .2 else None))
    q = b.copy()
    for s in (1, -1): b += decal(q, o_ellipse(.042, .055, 9), (s * .068, .745), IN, lift=.012, rings=1) + ball((.014, .01, .014), 5, 3, F1, 'Glow').at(s * .066, .183, .735) + band(q, [(s * .045 - .012, .0), (s * .045 + .012, .0)], [(s * .045 - .006, -.12), (s * .045 + .006, -.14)], (s * .02, .68), lt, lift=.01, rows=2)
    b += decal(q, o_ellipse(.045, .075, 10), (0, .585), IN, lift=.012, rings=2)
    # tatters
    for i in range(7):
        a = TAU * i / 7; d = Vector((math.sin(a), math.cos(a) * .8, 0))
        b += blade([d * .15 + Vector((0, 0, .42)), d * .2 + Vector((0, 0, .3)), d * .19 + Vector((.0, -.05, .16 + .05 * (i % 2)))], [.05, .055, 0], .018, dk if i % 2 else c, 'Skin', up=d)
    b += tube(spline([(-.16, .08, .5), (0, .16, .46), (.16, .08, .5), (.12, -.13, .48), (-.12, -.13, .48), (-.16, .08, .5)], 9), .022, 4, '#8a86b8', 'Metal') + box(.13, .02, .06, .004, BO, 'Skin').rot(x=8).at(0, .165, .35) + sum((box(.018, .012, .032, 0, IN, 'Skin').at(x, .178, .364) for x in (-.035, 0, .035)), None)
    m.add('Body', b, (0, 0, .5))
    for s in (1, -1):
        g = tube(spline([(s * .15, .0, .58), (s * .28, .08, .52), (s * .3, .18, .66 if s > 0 else .5)], 5), [.05, .042, .036, .03, .028], 7, c) + sum((tube([(s * .3, .18, .66 if s > 0 else .5), (s * .3 + k * .04, .22, .74 if s > 0 else .47), (s * .3 + k * .05, .27, .78 if s > 0 else .4)], [.018, .015, .004], 4, lt) for k in (-1, 0, 1)), None)
        if s < 0: # the ball at the end of it all
            g += sum((torus(.024, .009, 6, 3, '#8a86b8', 'Metal').rot(x=90 if k % 2 else 0, y=0 if k % 2 else 90).at(-.3 - .012 * k, .17 - .01 * k, .44 - .046 * k) for k in range(6)), None) + ball(.085, 9, 6, '#5a5490', 'Metal').at(-.375, .11, .105)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .15, 0, .58))


@enemy('brute_demon', 1.0, 'stomp')
def _(m):
    c, lt, dk = VI, '#c0a0ff', VD
    # all shoulder, no neck, and warming up
    b = soft([((0, 0, .58), (.31, .21, .24), c), ((0, .02, .36), (.2, .17, .16), c), ((.24, -.02, .7), .14, c), ((-.24, -.02, .7), .14, c)], .05, .095)
    b.paint(lambda x, y, z, o: lt if y > .1 and z < .56 and abs(x) < .17 else None)
    b += torus(.19, .035, 12, 4, '#8a4a2e', 'Leaf').scale(1, .86, 1).at(0, .02, .29) + cyl(.055, .03, 8, .006, F1, 'Metal').rot(x=-90).at(0, .18, .29) + sum((blade([(x, .15, .28), (x, .2, .18), (x, .19, .1)], [.055, .06, .04], .02, '#a85a3a', 'Leaf', up=(0, 1, 0)) for x in (-.09, 0, .09)), None)
    # rage gauge: cracks of light up the back and shoulders
    q = b.copy()
    for s in (1, -1):
        for p in ([(.1, .75), (.17, .68), (.14, .62), (.2, .55)], [(.28, .74), (.3, .66), (.26, .6)]):
            pts = [q.front(s * x, z) for x, z in p]; pts = [k[0] + k[1] * .004 for k in pts if k]
            if len(pts) > 1: b += tube(pts, [.006] + [.015] * (len(pts) - 2) + [.004], 4, F1, 'Glow', (0, 0))
        b += flame((s * .24, -.06, .8), .18, .055, F1, F2, (s * .2, -.3)) + flame((s * .17, -.08, .78), .13, .045, F2, F2, (0, -.4))
    m.add('Body', b, (0, 0, .3))
    h = ball((.15, .13, .13), 10, 7, c).at(0, .16, .76) + box(.27, .15, .11, .04, dk, smooth=True).at(0, .2, .61)
    q = ball((.15, .13, .13), 10, 7).at(0, .16, .76)
    h += eyes(q, .058, .775, .045, c=F1, lid=.42, tilt=34, skin=dk, size=.36) + tube([(-.11, .27, .825), (0, .305, .8), (.11, .27, .825)], [.02, .032, .02], 5, dk)
    h += box(.2, .02, .03, 0, IN).at(0, .27, .695) + sum((cone(.028, .1, 5, BO).at(s * .09, .26, .685) for s in (1, -1)), None) + ball((.045, .035, .032), 7, 5, dk).at(0, .295, .745) + torus(.03, .009, 7, 4, F1, 'Metal').rot(x=80).at(0, .325, .72)
    h += tube(spline([(.12, .13, .83), (.27, .12, .9), (.28, .2, 1.04)], 4), [.05, .045, .03, .003], 6, BO) + tube([(-.12, .13, .83), (-.22, .12, .88)], [.05, .045], 6, BO, ends=(.5, .15)) # the other horn is a story
    m.add('Head', h, (0, .12, .7))
    arm(m, 1, (.29, -.02, .68), (.45, .2, .3), .1, .085, c, (.5, .0, .46), .135, dk, seg=8)
    arm(m, -1, (.29, -.02, .68), (.4, .26, .5), .1, .085, c, (.5, .02, .46), .135, dk, seg=8)
    legs(m, .12, .28, .085, .06, c, foot=(.1, .12, .08), fc=IN, footx=.14)


@enemy('ember_witch', 1.08, 'hover', hover=.05)
def _(m):
    sk, dr, hr = '#e2d0f7', '#7a35b8', '#ffa52e'
    b = lathe([(.25, .03), (.26, .06), (.18, .24), (.115, .42), (.14, .54), (.07, .64)], 12, dr, 'Leaf', sy=.88)
    b.map(lambda x, y, z: (x * (1 + .12 * math.cos(4 * math.atan2(y, x)) * max(0, 1 - z / .3)), y * (1 + .12 * math.cos(4 * math.atan2(y, x)) * max(0, 1 - z / .3)) - .1 * max(0, .3 - z), z + .03 * math.cos(4 * math.atan2(y, x)) * max(0, 1 - z / .2)))
    # hem still smouldering
    for i in range(9):
        a = TAU * i / 9; r = .24 * (1 + .12 * math.cos(4 * a))
        b += flame((r * math.cos(a), r * .88 * math.sin(a) - .03, .02), .11 + .04 * (i % 2), .035, [F1, hr][i % 2], F2, (0, 0), seg=4)
    b += torus(.125, .02, 11, 4, F1, 'Metal').scale(1, .88, 1).at(0, 0, .42) + blade([(0, .11, .6), (0, .15, .5), (0, .12, .44)], [.06, .05, 0], .02, MA, 'Leaf', up=(0, 1, 0))
    m.add('Body', b, (0, 0, .3))
    h = ball((.125, .12, .135), 11, 8, sk, 'Skin').at(0, .02, .74)
    q = h.copy()
    h += eyes(q, .052, .76, .046, c=F1, lid=.4, tilt=20, skin='#7a4aa0', size=.42) + ball((.02, .03, .018), 6, 4, sk, 'Skin').at(0, .14, .725) + mouth(q, .06, .03, .665, lift=.8, c=IN, fangs=2, fang=.03) + sum((decal(q, o_ellipse(.02, .016, 6), (s * .085, .705), F1, 'Glow', lift=.01, rings=1) for s in (1, -1)), None)
    for s in (1, -1): # hair is embers, not hair
        for k in range(3): h += tube([(s * .1, -.02 - .03 * k, .82), (s * (.19 + .02 * k), -.04 - .04 * k, .72), (s * (.17 + .04 * k), -.05 - .05 * k, .58), (s * (.23 + .04 * k), -.06 - .06 * k, .48 + .03 * k)], [.045, .05, .04, 0], 5, [hr, F1, '#ff7a2e'][k], 'Glow', smooth=False)
    # hat, bitten by its own brim
    hat = lathe([(.27, .83), (.275, .845), (.14, .87), (.12, .97), (.085, 1.07), (.04, 1.17), (0, 1.27)], 13, dr, 'Leaf')
    hat.map(lambda x, y, z: (x + .55 * max(0, z - 1.0) ** 1.3 + 0, y - .5 * max(0, z - .95), z - .5 * max(0, z - 1.12) + (.03 * math.sin(2 * math.atan2(y, x)) if z < .86 else 0)))
    h += hat + torus(.137, .024, 11, 4, F1, 'Metal').at(0, 0, .885)
    for i in range(8):
        a = TAU * i / 8 + .2; h += flame((.26 * math.cos(a), .26 * math.sin(a), .835 + .03 * math.sin(2 * a)), .07 + .03 * (i % 2), .026, [hr, F1][i % 2], F2, (0, 0), seg=4)
    m.add('Head', h, (0, 0, .63))
    # one hand feeds, the other stirs
    br = tube([(0, 0, -.42), (0, 0, .34)], .02, 6, '#8a5a3a', 'Leaf') + torus(.05, .018, 8, 4, F1, 'Metal').at(0, 0, .34) + flame((0, 0, .34), .34, .085, hr, F2, (0, -.1), seg=6) + flame((.05, 0, .34), .22, .055, F1, F2, (.4, 0)) + flame((-.05, 0, .34), .24, .055, F1, F2, (-.4, 0))
    arm(m, 1, (.12, 0, .58), (.34, .14, .52), .042, .05, dr, (.28, .0, .44), .042, sk, role='Leaf', hrole='Skin', item=br.at(.35, .16, .52))
    hp = plate([(0, -.06), (.07, .02), (.05, .07), (.02, .07), (0, .045), (-.02, .07), (-.05, .07), (-.07, .02)], .04, .012, '#ff5a8a', 'Glow') # a borrowed heart
    arm(m, -1, (.12, 0, .58), (.3, .2, .56), .042, .05, dr, (.27, .03, .46), .042, sk, role='Leaf', hrole='Skin', item=hp.at(-.3, .24, .67))


@enemy('bone_serpent', .92, 'slither')
def _(m):
    c, dk, fl = BO, '#d8bf98', F2
    h = ball((.16, .17, .14), 11, 7, c, 'Bone').at(0, .24, .78) + tube([(0, .34, .74), (0, .48, .71), (0, .6, .7)], [(.12, .07), (.09, .055), (.06, .035)], 9, c, 'Bone')
    h += tube([(0, .24, .65), (0, .42, .57), (0, .58, .56)], [(.11, .035), (.085, .03), (.045, .022)], 8, dk, 'Bone')
    q = ball((.16, .17, .14), 11, 7).at(0, .24, .78)
    for s in (1, -1):
        h += decal(q, o_ellipse(.055, .05, 9), (s * .078, .8), IN, 'Bone', lift=.012, rings=1) + ball((.028, .02, .028), 6, 4, fl, 'Glow').at(s * .08, .39, .8)
        h += sum((cone(.017, .07 if k else .13, 5, '#ffffff', 'Bone').rot(x=180).at(s * (.088 - .012 * k), .42 + .05 * k, .7) for k in range(4)), None)
        h += tube(spline([(s * .11, .2, .88), (s * .2, .06, .98), (s * .16, -.06, 1.08)], 4), [.045, .038, .028, .002], 6, VI, 'Bone') + ball((.014, .01, .016), 5, 3, IN, 'Bone').at(s * .028, .635, .72)
    h += tube(spline([(0, .5, .6), (0, .66, .57), (.02, .76, .62)], 4), [.03, .026, .02, 0], 5, fl, 'Glow') # tongue of green fire
    m.add('Head', h, (0, .16, .74), '')
    path = [(0, .14, .7), (0, .02, .54), (.02, -.02, .34), (.1, -.1, .18), (.18, -.26, .14), (.04, -.42, .14), (-.16, -.54, .13), (-.18, -.7, .12), (.0, -.82, .1), (.14, -.9, .1)]
    N = 9
    P = spline(path, N * 2 + 1)
    for i in range(N): # separate vertebrae: they do come apart
        a, mid, e = (Vector(P[i * 2 + k]) for k in range(3))
        d = (a - e).normalized(); u = Vector((0, 0, 1)) - d * d.z
        u = u.normalized() if u.length > .3 else Vector((0, -1, 0))
        s_ = d.cross(u).normalized(); r = .1 * (1 - .055 * i)
        g = tube([mid + d * r * .62, mid, mid - d * r * .62], [r * .82, r * .6, r * .82], 7, c, 'Bone', (.3, .3)) + ball(r * .42, 5, 4, fl, 'Glow').at(*(mid - d * r * 1.02))
        g += blade([mid + u * r * .5, mid + u * r * 1.5 - d * r * .4, mid + u * r * 2.1 - d * r * 1.1], [r * .45, r * .34, 0], r * .3, VI if i % 2 else dk, 'Bone', up=s_, ends=(0, 0))
        if i < 7:
            for s in (1, -1): g += tube([mid + s_ * s * r * .5, mid + s_ * s * r * 1.75 - u * r * .1, mid + s_ * s * r * 1.5 - u * r * 1.25 + d * r * .3], [r * .24, r * .2, r * .06], 4, dk, 'Bone')
        if i == N - 1: g += cone(r * .7, r * 3.4, 6, c, 'Bone').aim(-d).at(*(mid - d * r * .6))
        m.add('Tail' if i == N - 1 else f'Seg{i + 1}', g, tuple(mid), '')


@enemy('pit_lord', 1.38, 'stomp')
def _(m):
    c, lt, dk, ir = MA, '#ff8fc4', '#9a2a78', '#4a4488'
    # his belly is a furnace door
    b = soft([((0, .02, .56), (.42, .36, .33), c), ((0, -.04, .86), (.36, .24, .2), c), ((.33, -.04, .92), .16, c), ((-.33, -.04, .92), .16, c)], .06, .125)
    q = b.copy()
    b += torus(.235, .045, 16, 5, ir, 'Metal').rot(x=90).rot(x=-4).at(0, .355, .56) + ball((.22, .06, .22), 13, 6, '#ff8a1f', 'Glow').at(0, .335, .56) + ball((.13, .055, .12), 10, 5, F1, 'Glow').at(0, .36, .52)
    b += sum((box(.03, .03, .42, .008, ir, 'Metal').at(x, .405, .35) for x in (-.11, 0, .11)), None) + sum((ball(.024, 5, 4, F1, 'Metal').at(.235 * math.sin(a), .4, .56 + .235 * math.cos(a)) for a in (0, 1.05, 2.1, 3.14, 4.2, 5.24)), None)
    b += tube([(-.08, .39, .36), (-.07, .44, .3), (-.08, .43, .18)], [.035, .028, .036], 6, '#ff8a1f', 'Glow') + tube([(.09, .39, .37), (.1, .43, .31), (.1, .42, .25)], [.028, .022, .028], 6, F1, 'Glow') # it overflows
    for s in (1, -1): # iron shoulders, chimneys on
        b += dome((.19, .19, .15), 10, 3, ir, 'Metal').rot(y=s * 26).at(s * .38, -.04, .95) + tube([(s * .38, -.12, 1.04), (s * .42, -.18, 1.2)], [.055, .065], 7, ir, 'Metal', (0, 0)) + flame((s * .42, -.18, 1.18), .2, .06, F1, F2, (s * .1, -.2))
    m.add('Body', b, (0, 0, .4))
    h = ball((.18, .16, .16), 11, 7, c).at(0, .16, 1.08) + ball((.17, .13, .09), 10, 6, lt).at(0, .22, 1.0)
    q = ball((.18, .16, .16), 11, 7).at(0, .16, 1.08)
    h += eyes(q, .072, 1.115, .056, c=F1, lid=.42, tilt=28, skin=dk, size=.36) + ball((.055, .04, .04), 7, 5, dk).at(0, .33, 1.06)
    h += mouth(ball((.17, .13, .09), 10, 6).at(0, .22, 1.0), .11, .05, .99, lift=.3, c=IN, blocks=6) + sum((cone(.028, .1, 5, BO).at(s * .1, .32, .975) for s in (1, -1)), None)
    for s in (1, -1): # horns like a bull's, tips alight
        h += tube(spline([(s * .13, .12, 1.16), (s * .34, .08, 1.2), (s * .48, .12, 1.34), (s * .42, .18, 1.5)], 7), [.075, .072, .065, .056, .045, .032, .01], 8, BO) + torus(.075, .018, 9, 4, F1, 'Metal').aim((s, -.1, .3)).at(s * .26, .095, 1.18)
        h += flame((s * .425, .18, 1.46), .15, .045, F1, F2, (0, 0))
    h += sum((blade([(x, .3, .95), (x * .8, .33, .86), (x * .4, .32, .76 + abs(x) * .6)], [.03, .04, 0], .03, IN, up=(0, 1, 0)) for x in (-.09, -.045, 0, .045, .09)), None)
    m.add('Head', h, (0, .1, .98))
    # a ladle, for raising lava one spoonful at a time
    la = tube([(0, 0, -.55), (0, 0, .5)], .028, 7, ir, 'Metal') + torus(.04, .014, 7, 4, F1, 'Metal').at(0, 0, .1) + (dome((.17, .17, .14), 12, 4, ir, 'Metal').rot(x=180) + lathe([(0, -.01), (.15, -.015)], 11, '#ff8a1f', 'Glow', caps=False) + torus(.165, .02, 12, 4, ir, 'Metal')).at(0, .15, .58) + flame((0, .15, .56), .2, .07, F1, F2, (.1, 0)) + tube([(0, 0, .48), (0, .0, .58), (0, .05, .6)], .026, 6, ir, 'Metal')
    arm(m, 1, (.38, -.02, .9), (.58, .2, .66), .1, .085, c, (.62, .0, .72), .11, dk, item=la.rot(y=6).at(.59, .22, .62), cuff=ir)
    arm(m, -1, (.38, -.02, .9), (.56, .26, .56), .1, .085, c, (.62, .02, .66), .11, dk, cuff=ir)
    legs(m, .19, .36, .13, .1, c, foot=(.15, .19, .12), fc=IN, footx=.21)


@enemy('archfiend', 2.0, 'stride')
def _(m):
    c, dk, bo, gold = VI, VD, BO, '#ffc62e'
    # bone armour over violet hide
    b = lathe([(.1, .78), (.2, .8), (.19, .92), (.29, 1.16), (.33, 1.32), (.24, 1.42), (.1, 1.46)], 13, c, sy=.72)
    b += sum((torus(.0 + r, .032, 11, 4, bo, 'Bone', arc=150).rot(x=0).rot(z=15).scale(1, .82, 1).rot(x=-10).at(0, .02, z) for r, z in ((.2, .98), (.24, 1.08), (.275, 1.18))), None)
    b += blade([(0, .2, 1.4), (0, .27, 1.16), (0, .2, .9)], [.07, .06, .02], .05, bo, 'Bone', up=(0, 1, 0)) + ball((.075, .05, .085), 8, 5, F1, 'Glow').at(0, .27, 1.28) # a heart that never went out
    for s in (1, -1): # pauldrons: skulls of earlier generals
        b += ball((.17, .17, .15), 10, 6, bo, 'Bone').at(s * .4, 0, 1.4) + box(.14, .13, .1, .03, bo, 'Bone').at(s * .43, .1, 1.24) + sum((ball((.034, .02, .04), 6, 4, IN, 'Bone').at(s * .42 + t * .06, .155, 1.4) for t in (1, -1)), None) + sum((cone(.045, .22, 5, dk, 'Bone').rot(y=s * a, x=-8).at(s * (.36 + .06 * k), -.02, 1.5) for k, a in enumerate((8, 34, 62))), None)
    # a belt of faces: one shade for each boss already beaten
    cols = ['#e0453a', '#2f8f4a', '#23409a', '#ff5f9a', '#d9304a', '#ffbf2a', '#4a3fc0', '#c9789a', '#ff7a1f', '#c4ff3a', '#fff8e6']
    for i, cc in enumerate(cols):
        a = math.radians(-150 + 300 * i / 10); d = Vector((math.sin(a), math.cos(a) * .82, 0)) * .27
        k = ball((.05, .032, .06), 7, 5, cc, 'Bone') + sum((ball((.013, .01, .018), 4, 3, IN, 'Bone').at(t * .018, .03, .008) for t in (1, -1)), None)
        b += k.scale(1.25).rot(z=-math.degrees(a)).at(d.x * 1.03, d.y * 1.03, .75 - .015 * (i % 2))
    b += torus(.235, .035, 14, 4, gold, 'Metal').scale(1, .82, 1).at(0, 0, .82)
    for i in range(7): # loin cloth of flame
        u = -1 + i / 3; b += blade([(u * .16, .17 - .06 * u * u, .76), (u * .2, .22 - .06 * u * u, .56), (u * .17, .2, .36 + .1 * abs(u))], [.055, .06, 0], .025, MA if i % 2 else '#a82a78', up=(0, 1, 0)) + blade([(u * .2, -.14, .8), (u * .3, -.26, .46), (u * .34, -.34, .1)], [.07, .09, 0], .03, MA if i % 2 else '#a82a78', up=(0, 1, 0), ends=(0, 0))
    m.add('Body', b, (0, 0, .8))
    h = ball((.155, .16, .18), 11, 8, c).at(0, .1, 1.6) + tube([(0, .16, 1.5), (0, .22, 1.42), (0, .23, 1.34)], [(.09, .06), (.055, .045), (.01, .01)], 8, c)
    q = ball((.155, .16, .18), 11, 8).at(0, .1, 1.6)
    h += plate([(-.15, .06), (-.09, .14), (0, .08), (.09, .14), (.15, .06), (.1, -.03), (.04, -.02), (0, -.12), (-.04, -.02), (-.1, -.03)], .06, .015, bo, 'Bone').map(lambda x, y, z: (x, y - 2.2 * x * x, z)).at(0, .265, 1.62) # half mask
    h += sum((eye((s * .07, .255, 1.63), .045, c=F1, pupil=IN, slit=.4, size=.4, lid=.36, tilt=30, skin=dk, side=s, m='Glow', seg=8) for s in (1, -1)), None)
    h += mouth(q, .085, .035, 1.5, lift=.5, c=IN, fangs=4, fang=.045)
    for s in (1, -1):
        h += tube(spline([(s * .1, .06, 1.72), (s * .28, .0, 1.8), (s * .4, .02, 1.95), (s * .32, .08, 2.12), (s * .22, .1, 2.14)], 9), [.07, .068, .062, .056, .048, .04, .03, .02, .004], 7, IN, 'Bone') + sum((torus(.066 - .008 * k, .016, 8, 4, gold, 'Metal').aim((s * (1 - .4 * k), -.1, .35 + .5 * k)).at(s * (.22 + .13 * k), .02, 1.775 + .09 * k) for k in range(2)), None)
        h += blade([(s * .14, .08, 1.6), (s * .26, .04, 1.66), (s * .36, .0, 1.72)], [.04, .05, 0], .03, c, up=(0, 1, 0), ends=(0, 0))
    h += sum((flame((x, -.0, 1.74), hh, .07, [F1, '#ffa52e', F2][i % 3], F2, (x * 1.5, -.35)) for i, (x, hh) in enumerate(((0, .36), (.07, .28), (-.07, .3), (.03, .22), (-.04, .2)))), None)
    m.add('Head', h, (0, .05, 1.46))
    w = batwing(1.0, .84, '#b8347f', bo, 4, rise=.5, t=.022, br=.032).rot(z=-22)
    m.both('Wing', w.at(.16, -.18, 1.26), (.16, -.18, 1.26))
    # a sword he broke off the sunset
    sw = plate([(-.06, 0), (.06, 0), (.085, .3), (.05, .38), (.1, .62), (.0, .98), (-.07, .66), (-.03, .5), (-.085, .34)], .05, .016, '#ff9a2e', 'Glow', edge=F1).at(0, 0, .08) + tube([(-.17, 0, .1), (0, 0, .05), (.17, 0, .1)], [.02, .04, .02], 6, bo, 'Bone') + cyl(.026, .2, 7, 0, IN, 'Bone').at(0, 0, -.15) + ball(.045, 6, 4, gold, 'Metal').at(0, 0, -.17)
    arm(m, 1, (.36, 0, 1.3), (.62, .24, .94), .085, .07, c, (.62, -.02, 1.06), .09, dk, item=sw.scale(1.25).rot(z=-28).rot(x=-18, y=26).at(.63, .28, .97), cuff=bo)
    # the other palm holds the door open
    fl = flame((-.56, .36, 1.14), .28, .085, F1, F2, (0, -.1), seg=6) + flame((-.51, .36, 1.14), .18, .05, F2, F2, (.3, 0)) + flame((-.61, .36, 1.14), .2, .05, '#ffa52e', F2, (-.3, 0))
    arm(m, -1, (.36, 0, 1.3), (.56, .32, 1.06), .085, .07, c, (.62, .02, 1.04), .09, dk, item=fl, cuff=bo)
    g = tube([(.13, 0, .8), (.19, .1, .52)], [.13, .095], 8, c) + ball((.09, .08, .1), 8, 5, bo, 'Bone').at(.195, .13, .52) + tube([(.19, .09, .5), (.2, -.06, .24)], [.085, .06], 8, c) + tube([(.2, -.06, .24), (.2, .02, .06)], [.055, .06], 7, dk) + lathe([(1, 0), (.95, .5), (.62, 1)], 9, IN, 'Bone').scale(.11, .15, .14).at(.2, .04, 0)
    m.both('Leg', g, (.13, 0, .8))
