"""The Haunted Attic: candle-lit cream, mint, lilac and pumpkin against near-black. Everything stays light in value."""
from bodies import *

CR, LI, MI, OR, RO = '#fbeed2', '#c9b2f0', '#a9e8cf', '#ff9a3a', '#f0a0b0'


@enemy('attic_rat', .6, 'scurry')
def _(m):
    c, lt, pk = '#b9a2d8', '#efe2fb', '#ff9ab0'
    b = tube([(0, -.3, .19), (0, -.18, .22), (0, .02, .22), (0, .16, .23)], [(.1, .1), (.16, .16), (.14, .15), (.09, .1)], 10, c, 'Fur')
    b.paint(lambda x, y, z, o: lt if z < .15 else None)
    # a darning needle for a sword, slung on a button
    b += tube([(.16, -.36, .5), (-.12, .1, .2)], .012, 5, '#e8ecff', 'Metal') + torus(.02, .008, 6, 4, '#e8ecff', 'Metal').aim((.3, -.4, .3)).at(.17, -.375, .515) + tube([(-.14, -.1, .28), (.0, -.12, .39), (.13, -.12, .3)], .012, 4, OR, 'Fur')
    b += cyl(.05, .015, 9, .004, OR, 'Fur').rot(x=-28).at(0, -.13, .385)
    m.add('Body', b, (0, -.05, .2))
    h = tube([(0, .1, .27), (0, .2, .3), (0, .33, .27), (0, .41, .25)], [(.1, .1), (.12, .11), (.06, .055), (.022, .022)], 10, c, 'Fur')
    h += ball((.026, .024, .022), 6, 4, pk, 'Fur').at(0, .43, .255) + box(.05, .014, .07, 0, '#ffffff', 'Fur').at(0, .395, .165)
    h += sum((eye((s * .068, .27, .345), .05, (0, 0), c='#fff04a', pupil='#2a1430', lid=.25, tilt=26, skin='#8a72b0', size=.4, side=s, seg=8) for s in (1, -1)), None)
    for s in (1, -1):
        h += lathe([(.1, 0), (.105, .02), (.07, .012), (0, .008)], 10, c, 'Fur').rot(x=-72, z=-s * 24).at(s * .13, .14, .43) + lathe([(.075, .015), (0, .022)], 9, pk, 'Fur', caps=False).rot(x=-72, z=-s * 24).at(s * .13, .145, .43)
        for k in (-1, 1): h += tube([(s * .035, .38, .25), (s * .14, .4, .26 + k * .03)], [.005, .002], 3, '#ffffff', 'Fur')
    # thimble helmet
    h += lathe([(.082, 0), (.088, .01), (.078, .02), (.062, .09), (.035, .11), (0, .112)], 10, '#dfe4ff', 'Metal').rot(x=-10).at(0, .17, .4)
    m.add('Head', h, (0, .1, .27))
    m.add('Tail', tube(spline([(0, -.32, .18), (.02, -.44, .12), (-.06, -.56, .16), (-.02, -.66, .3), (.08, -.64, .4)], 9), [.035, .03, .026, .022, .018, .016, .013, .01, .006], 6, pk, 'Fur'), (0, -.32, .18))
    quadlegs(m, .09, .1, .16, .1, -.2, .18, .04, .024, c, (.035, .055, .028), pk, 'Fur', bend=.03, rb=.055, seg=6)


@enemy('dust_bunny', .62, 'hop')
def _(m):
    c, lt, dk = '#e2d6f0', '#fffaff', '#b3a0d0'
    def fluff(r, x, y, z, n, sd):
        g = ball(r, 8, 6, c, 'Fur', smooth=False).lumpy(r * .25, 1.3 / r, sd)
        for i in range(n):
            a = 2.399 * i + sd; q = 1 - 2 * (i + .5) / n
            d = Vector((math.cos(a) * math.sqrt(1 - q * q), math.sin(a) * math.sqrt(1 - q * q), q))
            if d.y > .6 and abs(d.z) < .5: continue
            t = Vector((-d.y, d.x, .3)) * r * .3
            g += blade([d * r * .8, d * r * 1.12 + t * .4, d * r * 1.32 + t], [r * .26, r * .24, 0], r * .12, [c, lt, dk][i % 3], 'Fur', up=d.cross(t), ends=(0, 0))
        return g.at(x, y, z)
    b = fluff(.24, 0, 0, .27, 26, 1)
    # a smaller one is already moving in
    b += fluff(.12, .29, -.02, .13, 10, 3) + sum((eye((.29 + s * .04, .09, .16), .036, lid=.1, size=.6, side=s, skin=dk, seg=8) for s in (1, -1)), None)
    for s in (1, -1): # ears of lint, one with a peg on
        p = [(s * .08, -.02, .45), (s * .13, -.04, .62), (s * .2, -.06, .76) if s > 0 else (s * .26, .02, .68), (s * .25, -.07, .84) if s > 0 else (s * .36, .06, .58)]
        b += tube(spline(p, 5), [.05, .07, .072, .055, .015], 7, c, 'Fur', smooth=False) + tube(spline([(q[0], q[1] + .035, q[2]) for q in p[:3]], 4), [.02, .038, .038, .01], 5, RO, 'Fur')
    b += box(.035, .03, .13, .008, OR, 'Fur').rot(y=62).at(-.27, .06, .64)
    b += eye((-.085, .2, .33), .08, (4, 0), lid=.3, tilt=16, skin=dk, size=.5, side=-1, c='#fffdf0')
    b += cyl(.072, .024, 11, .007, MI, 'Fur').rot(x=-90).at(.09, .215, .33) + sum((ball(.012, 5, 3, '#4a3a6a', 'Fur').at(.09 + x, .243, .33 + z) for x in (-.022, .022) for z in (-.022, .022)), None) # button eye
    b += mouth(ball(.24, 10, 8).at(0, .0, .26), .055, .03, .2, lift=.4, blocks=2)
    b += tube(spline([(-.2, .14, .16), (-.1, .24, .12), (.02, .25, .16), (.12, .22, .1), (.2, .2, .04), (.32, .22, .01)], 8), .009, 4, '#ff5a6a', 'Fur')
    m.add('Body', b)


@enemy('creepy_doll', .92, 'shamble')
def _(m):
    sk, dr, lace, hr = '#fff0e4', '#d96a8f', '#fff8ee', '#f2b04a'
    b = lathe([(.23, .2), (.25, .22), (.19, .32), (.1, .42), (.105, .5), (.06, .56)], 14, dr, 'Leaf')
    b.map(lambda x, y, z: (x * (1 + .1 * math.cos(7 * math.atan2(y, x)) * max(0, (.34 - z) / .14)), y * (1 + .1 * math.cos(7 * math.atan2(y, x)) * max(0, (.34 - z) / .14)), z))
    b += torus(.235, .028, 14, 3, lace, 'Leaf').at(0, 0, .21) + torus(.108, .022, 9, 3, lace, 'Leaf').at(0, 0, .42) + torus(.075, .025, 9, 3, lace, 'Leaf').at(0, 0, .55)
    for s in (1, -1): b += blade([(0, -.1, .43), (s * .1, -.15, .47), (s * .17, -.15, .41)], [.02, .06, .04], .025, lace, 'Leaf', up=(0, 1, 0))
    # wound up, and nobody admits to winding it
    b += cyl(.016, .1, 6, 0, '#ffd45a', 'Metal').rot(x=90).at(0, -.1, .5) + torus(.045, .016, 7, 3, '#ffd45a', 'Metal').rot(y=90).at(0, -.23, .545) + torus(.045, .016, 7, 3, '#ffd45a', 'Metal').rot(y=90).at(0, -.23, .455)
    m.add('Body', b, (0, 0, .24))
    h = ball((.165, .15, .165), 12, 8, sk).at(0, .02, .71)
    q = h.copy()
    h += eye((-.065, .125, .725), .06, (0, 0), iris=MI, lid=.16, skin='#d9a0a8', size=.5, side=-1)
    h += decal(q, o_ellipse(.05, .055, 9), (.068, .725), '#2a1838', lift=.012, rings=1) # the other one is under the sofa
    h += band(q, [(0, .03), (.01, .02), (.03, .025), (.045, .0)], [(-.006, .02), (.0, -.004), (.026, .004), (.04, -.012)], (.09, .8), '#7a5a7a', lift=.012, rows=1) + band(q, [(0, .01), (.03, -.02), (.035, -.06)], [(-.006, -.004), (.018, -.028), (.024, -.066)], (.085, .66), '#7a5a7a', lift=.012, rows=1)
    for s in (1, -1): h += decal(q, o_ellipse(.026, .022, 8), (s * .1, .655), '#ff8fa0', lift=.01, rings=1)
    h += mouth(q, .055, .022, .645, lift=.9, c='#c2304a') + sum((box(.006, .012, .035, 0, '#5a2a4a').at(x, .163, .615) for x in (-.03, 0, .03)), None)
    h += dome((.188, .175, .175), 12, 4, hr, 'Leaf').rot(x=16).at(0, 0, .73)
    for s in (1, -1):
        for k in range(3): h += ball((.055 - .008 * k, .055 - .008 * k, .052), 6, 4, hr if k % 2 else '#ffc87a', 'Leaf').at(s * (.185 + .012 * k), -.01, .7 - .075 * k)
        h += blade([(s * .0, .06, .89), (s * .07, .05, .95), (s * .13, .05, .9)], [.015, .05, .035], .02, dr, 'Leaf', up=(0, 1, 0))
    m.add('Head', h.rot_about((0, 0, .57), y=-13), (0, 0, .56))
    for s, e, p in ((1, (.24, .06, .43), (.23, .2, .5)), (-1, (.21, .02, .4), (.24, .05, .29))): # ball joints
        g = ball(.045, 6, 4, dr, 'Leaf').at(s * .12, 0, .5) + tube([(s * .13, 0, .5), (s * e[0], e[1], e[2])], [.036, .026], 5, sk) + ball(.032, 6, 4, '#e8c8c0').at(s * e[0], e[1], e[2]) + tube([(s * e[0], e[1], e[2]), (s * p[0], p[1], p[2])], [.027, .022], 5, sk) + fist((s * p[0], p[1], p[2]), .038, sk, side=s, seg=6, thumb=False)
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .12, 0, .5))
    legs(m, .075, .24, .036, .03, lace, foot=(.05, .08, .055), fc='#8f4a8f', frole='Leaf', role='Leaf')


@enemy('sheet_ghost', .92, 'hover', hover=.12)
def _(m):
    c, st, sl = '#dff7ea', '#7fc9b8', RO
    # a fitted sheet that never got folded: stripes, a peg, a laundry label, slippers
    prof = [(.3, .1), (.27, .18), (.235, .34), (.225, .5), (.215, .64), (.19, .76), (.12, .86), (0, .895)]
    b = lathe(prof, 18, c, 'Leaf', sy=.88, caps=False)
    def drape(x, y, z):
        a = math.atan2(y, x); k = max(0, (.5 - z) / .4)
        r = 1 + .14 * k * math.cos(6 * a + .5)
        return x * r + .06 * max(0, z - .6), y * r - .12 * k * k, z + .05 * k * math.cos(6 * a + 2)
    b.map(drape)
    n = 18
    b.c = [rgb(st) if i % n % 3 == 0 else rgb(c) for i in range(len(b.f))]
    q = b.copy()
    inner = lathe([(.0, .2), (.23, .19), (.27, .13)], 14, '#5a4a8f', 'Leaf', sy=.88, caps=False).at(0, -.05, 0); inner._flip()
    b += inner
    for s, r in ((1, .052), (-1, .066)): # hand-cut holes, not a matching pair
        h = q.front(s * .08, .66)
        b += decal(q, o_ellipse(r * 1.05, r * 1.25, 9), (s * .08, .655), '#3a2a6a', 'Leaf', lift=.014, rings=1) + eye((h[0].x, h[0].y - .012, .655), r * .62, c='#fff04a', pupil='#2a1838', size=.45, lid=0, m='Glow', seg=8)
    b += decal(q, o_ellipse(.045, .03, 9), (0, .52), '#3a2a6a', 'Leaf', lift=.014, rings=1)
    b += box(.035, .035, .15, .008, OR, 'Leaf').rot(y=14).at(.05, -.01, .86) + box(.04, .008, .05, 0, '#ffffff', 'Leaf').rot(y=8).at(-.2, .13, .2)
    m.add('Body', b, (0, 0, .5))
    for s in (1, -1): # lifted corners
        g = tube([(s * .2, .02, .54), (s * .32, .13, .6), (s * .38, .2, .7)], [(.08, .1), (.07, .085), (.035, .05)], 8, c, 'Leaf') + blade([(s * .33, .13, .58), (s * .38, .13, .46), (s * .35, .1, .36)], [.05, .05, 0], .02, st, 'Leaf', up=(0, 1, 0))
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .2, .02, .54))
    m.both('Leg', limb((.09, .0, .2), (.095, .02, .06), .032, .03, 6, LI, 'Leaf') + shoe(.075, .12, .07, sl, 'Leaf', seg=8).at(.095, .01, 0) + torus(.045, .02, 8, 4, '#ffffff', 'Leaf').scale(1, 1.1, 1).at(.095, .015, .075), (.09, 0, .22))


@enemy('candle_wisp', .88, 'hover', hover=.35)
def _(m):
    wx, br, f1, f2 = '#fff3d2', '#f0b43a', '#ffb02e', '#fff08a'
    b = lathe([(.0, .0), (.11, .01), (.23, .05), (.25, .09), (.225, .09), (.1, .06), (.09, .12), (.11, .16)], 13, br, 'Metal')
    b += torus(.065, .02, 9, 4, br, 'Metal').rot(x=90).at(.29, 0, .1)
    body = lathe([(.12, .1), (.13, .16), (.115, .28), (.125, .42), (.115, .5), (.09, .52)], 11, wx, 'Skin')
    b += body
    for a, z0, z1, r in ((20, .5, .24, .03), (75, .5, .36, .026), (130, .5, .18, .034), (200, .5, .3, .03), (255, .5, .22, .028), (310, .5, .38, .028)): # drips
        d = Vector((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)) * .115
        b += tube([d * .9 + Vector((0, 0, z0)), d + Vector((0, 0, (z0 + z1) / 2)), d + Vector((0, 0, z1))], [r, r * .8, r * 1.1], 6, '#fffaf0', 'Skin')
    b += eyes(ball((.13, .13, .22), 11, 8).at(0, 0, .32), .055, .36, .046, lid=.44, tilt=-22, skin='#e0c08a', size=.5) + mouth(ball((.125, .125, .2), 11, 8).at(0, 0, .3), .04, .03, .265, lift=-.8, c='#6a3a2a')
    m.add('Body', b, (0, 0, .2))
    fl = tube(spline([(0, 0, .5), (0, 0, .6), (.02, 0, .72), (-.03, 0, .84), (.03, -.02, .96)], 7), [.07, .125, .125, .095, .06, .03, .002], 8, f1, 'Glow')
    fl += tube(spline([(0, .06, .54), (.0, .085, .62), (.02, .07, .72), (-.01, .05, .8)], 5), [(.05, .04), (.075, .06), (.065, .05), (.035, .03), (.003, .003)], 7, f2, 'Glow')
    fl += tube([(-.08, 0, .58), (-.16, 0, .7), (-.15, 0, .8)], [.04, .035, .002], 5, f1, 'Glow') + tube([(.08, 0, .6), (.17, 0, .68), (.19, 0, .76)], [.035, .03, .002], 5, f1, 'Glow')
    m.add('Head', fl, (0, 0, .52))
    for s in (1, -1): # wax arms, still running
        m.add('ArmR' if s > 0 else 'ArmL', tube([(s * .11, .02, .34), (s * .2, .08, .28), (s * .27, .15, .36)], [.03, .026, .03], 6, wx, 'Skin') + ball((.042, .042, .04), 7, 5, wx, 'Skin').at(s * .275, .16, .38) + tube([(s * .2, .08, .27), (s * .2, .085, .19)], [.014, .02], 5, '#fffaf0', 'Skin'), (s * .11, .02, .34))


@enemy('jack_in_box', 1.0, 'hop')
def _(m):
    bx, st, or_, pu, cr = '#4fc4b8', '#ffd45a', OR, '#a05ad8', CR
    b = box(.42, .42, .36, .03, bx, 'Wood').at(0, 0, .06)
    for s in (1, -1):
        b += (plate(o_star(.12, .055), .02, 0, st, 'Wood').at(0, s * .213, .24) if s > 0 else G()) + plate(o_star(.12, .055), .02, 0, st, 'Wood').rot(z=90).at(s * .213, 0, .24)
        for t in (1, -1): b += box(.06, .06, .4, 0, pu, 'Wood').at(s * .19, t * .19, .04)
    b += box(.44, .03, .4, .01, bx, 'Wood').rot(x=28).at(0, -.23, .42) + box(.36, .012, .32, 0, or_, 'Wood').rot(x=28).at(0, -.232, .46)
    b += cyl(.018, .1, 6, 0, st, 'Metal').rot(y=90).at(.2, 0, .2) + tube([(.29, 0, .2), (.29, 0, .32)], .014, 5, st, 'Metal') + ball(.032, 6, 5, or_, 'Wood').at(.31, 0, .33)
    for s in (1, -1):
        for t in (1, -1): b += ball((.05, .06, .045), 6, 3, pu, 'Wood').at(s * .16, t * .16, .04)
    m.add('Body', b)
    n = 20
    sp = tube([(.095 * math.sin(i * 1.26), .095 * math.cos(i * 1.26), .4 + .24 * i / n) for i in range(n)], .017, 3, '#e8ecff', 'Metal')
    m.add('Seg1', sp, (0, 0, .4), 'Body')
    h = lathe([(.19, .62), (.21, .63), (.1, .69), (.06, .7)], 12, or_, 'Leaf')
    for i in range(8): # ruff points
        a = TAU * i / 8; d = Vector((math.sin(a), math.cos(a), 0)); h += blade([d * .1 + Vector((0, 0, .67)), d * .2 + Vector((0, 0, .64)), d * .27 + Vector((0, 0, .59))], [.06, .055, 0], .02, or_ if i % 2 else cr, 'Leaf')
    h += ball((.15, .14, .155), 11, 8, cr, 'Leaf').at(0, .01, .82)
    q = ball((.15, .14, .155), 11, 8).at(0, .01, .82)
    h += eyes(q, .062, .86, .058, lid=.24, tilt=22, skin=pu, size=.36, iris='#4fc4b8') + ball(.036, 7, 5, '#ff4a5a', 'Leaf').at(0, .16, .815)
    h += mouth(q, .105, .06, .765, lift=.75, blocks=6, c='#5a1a3a', line='#ff4a5a', n=9)
    for s in (1, -1): h += decal(q, o_ellipse(.022, .022, 6), (s * .108, .795), '#ff8fa0', 'Leaf', lift=.012, rings=1)
    # three-pointed cap, one point bitten off
    for i, (x, zt, cc) in enumerate(((-.3, .92, pu), (0, 1.2, or_), (.29, .98, pu))):
        p = spline([(x * .2, -.02, .92), (x * .55, -.03, 1.04 if x else 1.06), (x, -.03, zt)], 5)
        h += tube(p, [.115, .105, .08, .045, .012], 7, cc, 'Leaf') + ball(.034, 6, 5, st, 'Metal').at(x, -.03, zt - (.03 if x else -.02))
    h += torus(.142, .024, 11, 4, st, 'Leaf').rot(x=-10).at(0, .0, .915)
    m.add('Head', h, (0, 0, .64))
    for s, p in ((1, (.36, .12, .86)), (-1, (.38, .16, .62))): # gloves on lesser springs
        a = Vector((s * .15, .0, .6)); e = Vector((s * p[0], p[1], p[2])); d = (e - a); u = d.cross(Vector((0, 1, 0))).normalized(); w = d.cross(u).normalized()
        g = tube([a + d * (i / 14) + u * .032 * math.sin(i * 1.6) + w * .032 * math.cos(i * 1.6) for i in range(15)], .011, 3, '#e8ecff', 'Metal') + fist(tuple(e), .07, '#ffffff', 'Leaf', s) + sum((cone(.024, .075, 4, '#ffffff', 'Leaf', tip=.016).at(e.x + (k - 1) * .045, e.y, e.z + .045) for k in range(3)), None)
        m.add('ArmR' if s > 0 else 'ArmL', g, tuple(a), 'Head')


@enemy('closet_monster', 1.12, 'waddle')
def _(m):
    wd, wl, dk, fu, br = '#9fd4c4', '#d6f5e8', '#3a2a62', '#b27ae8', '#ffcf5a'
    b = box(.62, .36, .82, .02, wd, 'Wood').at(0, -.02, .12)
    b += box(.7, .43, .06, .02, wl, 'Wood').at(0, -.02, .94) + plate([(-.3, 0), (.3, 0), (.2, .07), (.08, .09), (0, .15), (-.08, .09), (-.2, .07)], .08, .02, wl, 'Wood').at(0, .1, .99) + box(.68, .42, .06, .02, wl, 'Wood').at(0, -.02, .1)
    b += box(.52, .02, .7, 0, dk, 'Wood').at(0, .165, .18)
    # what has been in there the whole time
    q = ball((.25, .1, .32), 12, 8, '#4f3a80', 'Wood').at(0, .16, .52)
    b += q
    for x, z, r, lk, sz in ((-.1, .7, .085, (8, 0), .45), (.09, .73, .065, (-6, 4), .4), (.0, .585, .05, (0, 0), .55), (.15, .6, .045, (-14, 0), .5), (-.16, .56, .04, (12, 6), .5)): b += eye((x, .225, z), r, lk, c='#fffbd8', iris=OR if r > .06 else None, size=sz, lid=.18, tilt=12, skin=fu, seg=9 if r > .06 else 7)
    b += mouth(ball((.25, .1, .32), 12, 8).at(0, .16, .5), .16, .1, .42, lift=.3, c='#8f1a4a', fangs=6, fang=.06, low=4)
    b += tube(spline([(0, .24, .36), (.02, .36, .32), (.05, .42, .2), (.06, .5, .1)], 6), [(.07, .02), (.07, .022), (.065, .022), (.06, .02), (.05, .018), (.02, .01)], 6, '#ff7fa8', 'Skin')
    for s in (1, -1): # doors swung wide
        d = box(.3, .035, .72, .01, wd, 'Wood').at(.15, 0, 0) + box(.2, .02, .26, .006, wl, 'Wood').at(.15, .022, .39) + box(.2, .02, .24, .006, wl, 'Wood').at(.15, .022, .07) + ball(.026, 6, 4, br, 'Metal').at(.26, .035, .36) + box(.2, .02, .26, .006, wl, 'Wood').at(.15, -.022, .39) + box(.2, .02, .24, .006, wl, 'Wood').at(.15, -.022, .07)
        b += (d if s < 0 else d.mirror()).rot(z=s * 108 if s < 0 else 252).at(s * .3, .17, .17) if s < 0 else d.mirror().rot(z=-108).at(s * .3, .17, .17)
    for x in (-.2, .2): b += tube([(x, .1, .9), (x, .1, .86)], .01, 4, br, 'Metal')
    for s in (1, -1): b += box(.13, .12, .13, .02, wl, 'Wood').at(s * .25, -.1, 0)
    b += box(.24, .2, .14, .02, '#e8a05a', 'Wood').at(-.12, -.04, 1.0) + box(.2, .16, .1, .02, RO, 'Wood').rot(z=20).at(.16, -.06, 1.0)
    m.add('Body', b)
    m.both('Arm', tube(spline([(.24, .2, .46), (.4, .3, .5), (.46, .42, .36), (.4, .52, .2)], 6), [.06, .055, .05, .045, .045, .03], 7, fu, 'Fur') + sum((cone(.02, .08, 5, '#fff8e2', 'Fur').rot(x=-150 + 0, z=k * 26).at(.4 + k * .035, .54, .19) for k in (-1, 0, 1)), None), (.24, .2, .46))
    m.both('Leg', limb((.17, .1, .16), (.19, .16, .05), .06, .055, 7, fu, 'Fur') + shoe(.1, .14, .08, fu, 'Fur').at(.19, .12, 0) + claws(.1, .14, .08, '#fff8e2', 3, 'Fur').at(.19, .12, 0), (.17, .1, .18))


@enemy('headless_butler', 1.3, 'glide')
def _(m):
    su, lt, wh, si, sk = '#9280cc', '#b9a6ec', '#fffaf0', '#e4e8ff', '#c4e8c8'
    b = lathe([(.12, .5), (.16, .54), (.15, .66), (.19, .84), (.2, .96), (.14, 1.05), (.08, 1.07)], 12, su, 'Leaf', sy=.74)
    b += tube([(0, .1, .62), (0, .14, .8), (0, .11, 1.02)], [(.045, .03), (.075, .03), (.05, .03)], 7, wh, 'Leaf', up=(0, 1, 0))
    for s in (1, -1):
        b += blade([(s * .09, .1, 1.02), (s * .11, .155, .88), (s * .04, .15, .7)], [.03, .055, 0], .025, lt, 'Leaf', up=(0, 1, 0))
        b += blade([(s * .08, -.1, .6), (s * .1, -.17, .36), (s * .11, -.2, .12)], [.08, .08, 0], .03, su, 'Leaf', up=(0, 1, 0), ends=(0, 0)) # tails
        b += blade([(0, .135, 1.045), (s * .06, .14, 1.075), (s * .09, .135, 1.05)], [.012, .035, .03], .025, '#ff5a6a', 'Leaf', up=(0, 1, 0))
    for z in (.7, .78, .86): b += ball(.014, 5, 3, '#ffd45a', 'Metal').at(0, .165 - abs(z - .8) * .1, z)
    # a clean, polite absence
    b += lathe([(.085, 1.05), (.1, 1.1), (.105, 1.17), (.09, 1.17), (.075, 1.09)], 11, wh, 'Leaf', caps=False) + lathe([(.0, 1.1), (.085, 1.11)], 9, '#ff9ab0', 'Leaf', caps=False) + lathe([(0, 1.115), (.03, 1.115)], 6, wh, 'Leaf', caps=False)
    b.paint(lambda x, y, z, o: None)
    m.add('Body', b, (0, 0, .54))
    # he carries it properly, under silver
    tray = lathe([(0, 0), (.24, 0), (.27, .03), (.25, .035), (.2, .015), (0, .015)], 14, si, 'Metal')
    hd = ball((.125, .125, .145), 11, 8, sk, 'Skin').at(0, 0, .15)
    q = hd.copy()
    hd += eyes(q, .05, .175, .044, lid=.46, tilt=6, skin='#8fc09a', size=.45) + tube([(-.1, .1, .105), (-.05, .135, .125), (0, .135, .115), (.05, .135, .125), (.1, .1, .105)], [.006, .02, .014, .02, .006], 5, '#6a5a8a', 'Skin') + ball((.024, .03, .03), 6, 4, sk, 'Skin').at(0, .13, .145)
    hd += dome((.13, .125, .1), 10, 3, '#6a5a8a', 'Skin').rot(x=26).at(0, -.02, .185)
    cl = (dome((.215, .215, .2), 14, 4, si, 'Metal') + torus(.21, .016, 14, 4, '#ffd45a', 'Metal') + ball(.032, 7, 5, '#ffd45a', 'Metal').at(0, 0, .22)).rot(x=52).at(0, -.13, .2)
    item = (tray + hd + cl).at(-.3, .3, .92)
    m.add('Head', item, (-.3, .3, .92), 'ArmL')
    arm(m, -1, (.19, 0, .97), (.3, .28, .86), .055, .045, su, (.34, .02, .74), .06, wh, role='Leaf', cuff=wh)
    tw = blade([(.3, .12, .72), (.31, .16, .6), (.3, .15, .46)], [.07, .08, .075], .02, wh, 'Leaf', up=(0, 1, 0), ends=(0, .1))
    arm(m, 1, (.19, 0, .97), (.16, .22, .72), .055, .045, su, (.36, .06, .74), .06, wh, role='Leaf', cuff=wh, item=tw)
    legs(m, .08, .56, .07, .055, lt, foot=(.075, .15, .07), fc='#6f5fae', role='Leaf', frole='Leaf')


@enemy('the_landlord', 1.92, 'stomp')
def _(m):
    br, tr, wd, li, co, sk = '#c9789a', CR, '#5fb8a8', '#ffe45a', '#8f6fd8', '#ffd8b8'
    # he is the building: waistcoat of brick, front door and all
    b = box(.98, .66, .84, .1, br, 'Stone', taper=.9).at(0, 0, .34)
    for i, (x, z) in enumerate(((-.3, .46), (.34, .52), (-.36, .74), (.3, 1.02), (-.18, 1.06), (.38, .8), (-.4, 1.0), (.18, .44))): b += box(.13, .03, .05, .008, mix(br, '#8f4a78', .5), 'Stone').at(x * .92, .318 - (z - .4) * .02, z)
    b += box(1.02, .7, .06, .02, tr, 'Stone').at(0, 0, .33) + box(.94, .64, .06, .02, tr, 'Stone').at(0, 0, 1.15)
    # the door is open and there is already a hand on it
    b += box(.34, .04, .5, .012, tr, 'Stone').at(0, .325, .36) + box(.26, .02, .43, 0, '#2f2058', 'Stone').at(0, .345, .37)
    d = box(.25, .03, .43, .008, wd, 'Wood') + box(.16, .012, .14, .004, '#8fe0d0', 'Wood').at(0, .018, .24) + box(.16, .012, .12, .004, '#8fe0d0', 'Wood').at(0, .018, .06) + ball(.022, 6, 4, '#ffd45a', 'Gold').at(-.09, .025, .2)
    b += d.at(-.125, 0, 0).rot(z=-74).at(.13, .35, .37)
    for x, z, r in ((-.05, .66, .034), (.045, .56, .026), (-.02, .46, .022)): b += sum((eye((x + s * r * 1.25, .35, z), r, c=li, pupil='#2a1430', size=.42, lid=0, side=s, m='Glow', seg=7) for s in (1, -1)), None)
    b += sum((ball((.014, .02, .035), 5, 4, '#a9e8cf', 'Stone').at(-.13 + .004 * k, .355, .6 - .035 * k) for k in range(4)), None)
    for s in (1, -1):
        b += box(.2, .03, .24, .01, tr, 'Stone').at(s * .32, .315, .68) + box(.15, .02, .19, 0, li, 'Glow').at(s * .32, .328, .705) + box(.16, .03, .022, 0, tr, 'Stone').at(s * .32, .335, .79) + box(.022, .03, .19, 0, tr, 'Stone').at(s * .32, .335, .705) + box(.24, .08, .03, .008, tr, 'Stone').at(s * .32, .34, .66)
        b += blade([(s * .12, .3, 1.16), (s * .22, .37, 1.06), (s * .06, .36, .94)], [.06, .1, 0], .04, co, 'Leaf', up=(0, 1, .2))
        b += box(.16, .5, .1, .03, co, 'Leaf').at(s * .46, 0, 1.1)
    m.add('Body', b, (0, 0, .36))
    h = ball((.25, .22, .22), 12, 8, sk, 'Skin').at(0, .08, 1.36) + ball((.2, .14, .11), 10, 6, sk, 'Skin').at(0, .15, 1.24)
    q = ball((.25, .22, .22), 12, 8).at(0, .08, 1.36)
    h += eye((-.09, .26, 1.4), .066, (0, -6), lid=.42, tilt=26, skin='#d98a8a', size=.45, side=-1) + eye((.09, .26, 1.4), .074, (0, -6), lid=.2, tilt=20, skin='#d98a8a', size=.4, side=1) + torus(.085, .017, 11, 4, '#ffd45a', 'Gold').rot(x=84).at(.09, .3, 1.4) + tube(spline([(.17, .28, 1.38), (.23, .26, 1.26), (.2, .3, 1.14)], 4), .008, 4, '#ffd45a', 'Gold')
    h += ball((.06, .07, .055), 8, 5, '#ff9a8a', 'Skin').at(0, .32, 1.335)
    for s in (1, -1): h += tube(spline([(0, .31, 1.265), (s * .1, .34, 1.25), (s * .2, .29, 1.27), (s * .26, .26, 1.37)], 6), [.035, .05, .045, .035, .022, .005], 6, '#f4e8ff', 'Skin') + ball((.05, .06, .09), 7, 5, '#f4e8ff', 'Skin').at(s * .235, .06, 1.34)
    h += mouth(ball((.2, .14, .11), 10, 6).at(0, .16, 1.23), .08, .045, 1.215, lift=-.4, blocks=4)
    # a roof for a hat, smoke in the chimney
    h += box(.62, .56, .04, .012, tr, 'Stone').at(0, .04, 1.52) + plate([(-.3, 0), (.3, 0), (.13, .27), (-.13, .27)], .46, .03, co, 'Leaf').at(0, .04, 1.56)
    h += box(.13, .03, .13, .006, tr, 'Stone').at(0, .27, 1.62) + box(.08, .02, .08, 0, li, 'Glow').at(0, .288, 1.645) + box(.12, .12, .24, .015, br, 'Stone').at(.16, -.06, 1.72) + box(.15, .15, .04, .01, tr, 'Stone').at(.16, -.06, 1.94)
    m.add('Head', h, (0, .05, 1.2))
    # a ring with a key to everything
    ring = torus(.13, .018, 14, 4, '#ffd45a', 'Gold').rot(x=90)
    for i, a in enumerate((130, 160, 185, 210, 240)):
        k = torus(.032, .012, 7, 4, ['#ffd45a', '#e4e8ff', '#ff9a3a'][i % 3], 'Gold').rot(x=90) + box(.018, .014, .15, 0, ['#ffd45a', '#e4e8ff', '#ff9a3a'][i % 3], 'Gold').at(0, 0, -.18) + box(.045, .012, .02, 0, ['#ffd45a', '#e4e8ff', '#ff9a3a'][i % 3], 'Gold').at(.02, 0, -.18) + box(.035, .012, .02, 0, ['#ffd45a', '#e4e8ff', '#ff9a3a'][i % 3], 'Gold').at(.018, 0, -.14)
        r = math.radians(a - 185); ring += k.rot(y=-math.degrees(r) * .6).at(.13 * math.sin(r), .012 * (i % 2), -.13 * math.cos(r) - .03)
    arm(m, 1, (.46, .02, 1.06), (.68, .28, .94), .11, .085, co, (.7, .04, .8), .105, '#fffaf0', role='Leaf', cuff=tr, item=ring.at(.69, .34, .78))
    # and your notice
    no = box(.26, .012, .34, 0, '#fffaf0', 'Leaf') + sum((box(.19 - .05 * (k % 2), .02, .018, 0, '#8a7ab0', 'Leaf').at(-.01, 0, .26 - .045 * k) for k in range(4)), None) + ball((.035, .014, .035), 7, 4, '#ff4a5a', 'Leaf').at(.07, .008, .06)
    arm(m, -1, (.46, .02, 1.06), (.62, .34, .72), .11, .085, co, (.72, .04, .8), .105, '#fffaf0', role='Leaf', cuff=tr, item=no.rot(x=10, z=16).at(-.62, .47, .66))
    legs(m, .24, .4, .13, .11, co, foot=(.16, .26, .15), fc='#8a5ac0', role='Leaf', frole='Leaf', footy=.02)
