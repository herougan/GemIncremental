"""Security Zone: navy, hi-vis orange and yellow, alarm red against concrete."""
from bodies import *

NV, NL, OR, YE, RD, BK, WH = '#2b3a78', '#4a62b8', '#ff7a1f', '#ffd62e', '#f03a3a', '#2a2540', '#fff8ec'


@enemy('guard_dog', .78, 'gallop')
def _(m):
    c, tan, dk = '#8a4a2e', '#ffc98a', '#4a2624'
    b = tube([(0, -.34, .4), (0, -.2, .42), (0, .02, .44), (0, .18, .46)], [(.11, .11), (.14, .14), (.2, .2), (.2, .19)], 10, c)
    v = tube([(0, -.16, .425), (0, -.02, .445), (0, .13, .46)], [(.165, .165), (.21, .21), (.215, .21)], 12, OR, 'Leaf', (0, 0))
    v.paint(lambda x, y, z, o: YE if -.06 < y < .02 else None)
    b += v + box(.16, .16, .05, .012, NV, 'Leaf').at(0, -.02, .65) + tube([(0, -.09, .7), (0, -.02, .74), (0, .05, .7)], .016, 5, BK, 'Leaf')
    b += tube(spline([(0, -.02, .73), (.12, -.2, .8), (.1, -.44, .66), (.2, -.6, .4), (.16, -.7, .1)], 7), .014, 4, RD, 'Leaf') # snapped lead
    m.add('Body', b, (0, -.05, .43))
    h = ball((.18, .15, .15), 11, 7, c).at(0, .34, .62)
    h += box(.24, .16, .13, .045, tan, smooth=True).at(0, .46, .53) # a jaw first, a dog second
    h += box(.27, .2, .08, .035, dk, smooth=True).at(0, .45, .47)
    for s in (1, -1):
        h += cone(.026, .1, 5, WH).at(s * .095, .53, .52) + ball((.075, .05, .07), 7, 5, tan).at(s * .075, .53, .57)
        h += eye((s * .085, .445, .69), .056, lid=.36, tilt=30, skin=dk, size=.45, side=s)
        h += blade([(s * .14, .32, .72), (s * .22, .3, .8), (s * .26, .32, .7)], [.05, .06, 0], .04, dk, up=(0, 1, 0), ends=(0, 0))
    h += ball((.042, .03, .03), 7, 5, BK).at(0, .57, .63)
    h += cyl(.13, .05, 10, .01, NV, 'Leaf').scale(1.05, .95, 1).at(0, .31, .75) + lathe([(.13, .8), (.185, .83), (.17, .87), (0, .885)], 11, NV, 'Leaf').at(0, .31, 0) + blade([(0, .42, .77), (0, .5, .765), (0, .54, .75)], [.1, .1, .06], .016, BK, 'Leaf', ends=(0, 0)) + plate(o_star(.035, .017), .02, 0, YE, 'Leaf').at(0, .445, .82)
    m.add('Head', h, (0, .22, .56))
    m.p['Body'] += torus(.17, .034, 12, 4, BK, 'Leaf').rot(x=62).at(0, .24, .53) + sum((cone(.022, .06, 4, '#dfe4f7', 'Leaf').aim((math.sin(a), .5, math.cos(a))).at(.18 * math.sin(a), .26, .53 + .15 * math.cos(a)) for a in (-2.2, -1.5, -.8, .8, 1.5, 2.2)), None)
    m.add('Tail', cone(.045, .14, 6, c).rot(x=50).at(0, -.38, .46), (0, -.38, .46))
    quadlegs(m, .16, .12, .4, .12, -.28, .38, .075, .055, c, (.075, .095, .06), tan, bend=.06, seg=7, rb=.08)


@enemy('security_guard', .95, 'march')
def _(m):
    sk = '#a8683f'
    b = lathe([(.1, .27), (.18, .29), (.235, .42), (.2, .56), (.11, .64), (0, .65)], 12, '#8fb8ff', 'Leaf', sy=.92)
    b += cyl(.2, .05, 12, .01, BK, 'Leaf').at(0, 0, .29) + box(.06, .02, .045, .006, YE, 'Leaf').at(0, .19, .293)
    b += blade([(0, .1, .62), (0, .21, .5), (0, .235, .36)], [.02, .04, 0], .02, NV, 'Leaf', up=(0, 1, 0), ends=(0, 0)) + plate(o_shield(.035, .042), .02, 0, YE, 'Leaf').rot(x=18).at(.1, .185, .53)
    for s in (1, -1): b += box(.09, .14, .025, .008, NV, 'Leaf').rot(y=s * 22).at(s * .14, 0, .59)
    b += box(.05, .05, .1, .01, BK, 'Leaf').at(-.2, .06, .3) + tube([(-.2, .06, .4), (-.2, .06, .5)], .008, 4, BK, 'Leaf') + torus(.05, .016, 8, 4, '#dfe4f7', 'Leaf').rot(x=80, z=70).at(.215, .04, .25)
    m.add('Body', b, (0, 0, .28))
    h = ball((.15, .14, .15), 11, 8, sk).at(0, .02, .76)
    q = h.copy()
    h += eyes(q, .058, .775, .05, lid=.46, tilt=4, skin='#7a4428', size=.45)
    h += ball((.035, .04, .032), 7, 5, '#c47a4a').at(0, .165, .735) + sum((tube([(0, .165, .7), (s * .05, .165, .7), (s * .1, .13, .665)], [.02, .034, .008], 6, '#5a3424') for s in (1, -1)), None)
    for s in (1, -1): h += ball((.03, .035, .045), 6, 4, sk).at(s * .15, .01, .75)
    h += cyl(.143, .05, 12, .008, BK, 'Leaf').at(0, .01, .835) + lathe([(.14, .88), (.215, .91), (.2, .95), (0, .975)], 13, NV, 'Leaf').rot_about((0, 0, .88), x=5) + blade([(0, .12, .85), (0, .2, .84), (0, .25, .815)], [.11, .11, .07], .016, BK, 'Leaf', ends=(0, 0)) + plate(o_star(.045, .022), .02, 0, YE, 'Leaf').at(0, .165, .905)
    m.add('Head', h, (0, 0, .63))
    t = cyl(.03, .2, 8, .005, BK, 'Metal') + lathe([(.03, .2), (.052, .24), (.052, .28)], 9, NL, 'Metal') + cyl(.045, .008, 9, 0, '#fff6a0', 'Glow').at(0, 0, .278)
    arm(m, 1, (.19, 0, .57), (.3, .2, .47), .05, .04, '#8fb8ff', (.31, .02, .43), .055, sk, role='Leaf', hrole='Skin', item=t.at(0, 0, -.09).rot(x=-82, z=-6).at(.3, .24, .47))
    mug = cyl(.045, .08, 9, .008, WH, 'Leaf') + torus(.028, .01, 7, 4, WH, 'Leaf').rot(x=90).at(-.055, 0, .04) + cyl(.038, .004, 8, 0, '#6a3a24', 'Leaf').at(0, 0, .079)
    arm(m, -1, (.19, 0, .57), (.25, .2, .5), .05, .04, '#8fb8ff', (.3, .03, .42), .055, sk, role='Leaf', hrole='Skin', item=mug.at(-.25, .27, .48))
    legs(m, .1, .3, .075, .06, NV, foot=(.08, .13, .075), fc=BK, role='Leaf', frole='Leaf')


@enemy('riot_shield', 1.0, 'march')
def _(m):
    # mostly shield; there is a person in there somewhere
    b = lathe([(.12, .26), (.18, .3), (.21, .44), (.21, .56), (.12, .64), (0, .65)], 11, NV, 'Leaf', sy=.85)
    b += box(.3, .1, .22, .03, BK, 'Leaf').at(0, .13, .36) + box(.24, .02, .06, 0, YE, 'Leaf').at(0, .185, .48)
    for s in (1, -1): b += dome((.11, .11, .1), 9, 3, BK, 'Leaf').rot(y=s * 30).at(s * .19, 0, .55)
    m.add('Body', b, (0, 0, .28))
    h = ball((.13, .125, .13), 10, 7, '#ffd0a0').at(0, .02, .75)
    h += dome((.175, .17, .17), 12, 5, NL, 'Metal').at(0, 0, .77) + torus(.17, .022, 12, 4, BK, 'Metal').scale(1, .98, 1).at(0, 0, .775) + tube([(0, .17, .8), (0, .08, .93), (0, -.08, .94), (0, -.17, .82)], [(.035, .012)] * 4, 4, YE, 'Metal')
    h += eyes(ball((.13, .125, .13), 10, 7).at(0, .02, .75), .05, .745, .042, lid=.2, tilt=20, skin='#c98a5a', size=.45)
    v = [i for i in range(12)]
    vis = lathe([(.18, .66), (.19, .7), (.185, .77)], 14, '#8fd8ff', 'Metal', caps=False)
    keep = [i for i, f in enumerate(vis.f) if vis.v[list(f)].mean(0)[1] > .1 and vis.v[list(f)].mean(0)[2] < .7]
    vis.f, vis.c, vis.m, vis.s = [[l[i] for i in keep] for l in (vis.f, vis.c, vis.m, vis.s)]
    h += vis.at(0, .01, 0)
    m.add('Head', h, (0, 0, .64))
    # curved slab, viewport, stripes and the dents it is proud of
    sh = plate(o_rect(.62, .84, .08), .045, .014, NL, 'Metal', edge=BK) + plate(o_rect(.4, .15, .03), .02, 0, '#bfeaff', 'Metal').at(0, .024, .27) + plate(o_rect(.36, .02, 0), .022, 0, WH, 'Metal').rot(y=-16).at(0, .025, .27)
    for i in range(5): sh += plate([(-.27 + .11 * i, -.06), (-.215 + .11 * i, -.06), (-.165 + .11 * i, .04), (-.22 + .11 * i, .04)], .022, 0, YE if i % 2 else OR, 'Metal').at(0, .022, -.26)
    sh += plate(o_star(.1, .048), .025, 0, YE, 'Metal').at(0, .024, .03)
    for x, z, r in ((-.2, .1, .035), (.19, -.1, .045), (.16, .13, .025)): sh += torus(r, r * .35, 7, 3, BK, 'Metal').rot(x=90).at(x, .026, z)
    sh.map(lambda x, y, z: (x, y - 1.15 * x * x, z))
    arm(m, -1, (.19, 0, .55), (.1, .27, .46), .055, .045, NV, (.28, .1, .42), .055, BK, role='Leaf', item=sh.rot(x=-4, z=4).at(-.04, .39, .47))
    ba = tube([(0, 0, -.12), (0, 0, .3)], .022, 7, BK, 'Leaf') + tube([(0, 0, 0), (.0, -.09, 0)], .018, 5, BK, 'Leaf')
    arm(m, 1, (.19, 0, .55), (.36, .06, .68), .055, .045, NV, (.34, -.06, .5), .055, BK, role='Leaf', item=ba.rot(x=20, y=14).at(.36, .06, .7))
    legs(m, .1, .3, .08, .065, NV, foot=(.085, .14, .09), fc=BK, role='Leaf', frole='Leaf')


@enemy('smoke_bomber', 1.0, 'sneak')
def _(m):
    c, dk = YE, '#c99a12'
    b = lathe([(.14, .24), (.19, .27), (.2, .42), (.17, .56), (.09, .63), (0, .64)], 11, c, 'Leaf', sy=.86)
    b += tube([(-.17, .06, .56), (0, .18, .44), (.18, .06, .3)], [(.05, .018)] * 3, 5, NV, 'Leaf')
    for k in range(4):
        t = k / 3; p = Vector((-.12 + .24 * t, .165 - abs(t - .5) * .09, .52 - .18 * t)); b += cyl(.028, .085, 7, .006, [RD, '#dfe4f7'][k % 2], 'Metal').at(p.x, p.y + .02, p.z - .05) + cyl(.014, .02, 5, 0, BK, 'Metal').at(p.x, p.y + .02, p.z + .035)
    # tank on the back, already leaking
    b += cyl(.12, .3, 9, .03, NL, 'Metal').at(0, -.22, .3) + torus(.122, .018, 9, 4, RD, 'Metal').at(0, -.22, .44)
    b += tube([(0, -.24, .58), (0, -.27, .84), (0, -.27, 1.0)], [.05, .05, .062], 8, NV, 'Metal', (0, 0)) + torus(.056, .014, 8, 4, RD, 'Metal').at(0, -.27, .9)
    for x, y, z, r in ((0, -.28, 1.07, .08), (.09, -.34, 1.15, .095), (-.05, -.4, 1.22, .08)): b += ball(r, 7, 5, '#eef0ff' if r > .08 else '#cfd4f0', 'Leaf', smooth=False).lumpy(r * .3, 9, x * 40 + 2).at(x, y, z)
    m.add('Body', b, (0, 0, .28))
    h = lathe([(.17, .6), (.2, .68), (.185, .82), (.1, .92), (0, .945)], 11, c, 'Leaf', sy=.95) # hood
    h += tube([(0, .17, .86), (0, .03, .955), (0, -.14, .9)], [(.03, .012)] * 3, 4, '#ffffff', 'Leaf')
    h += ball((.14, .1, .14), 10, 6, NV, 'Metal').at(0, .11, .75)
    for s in (1, -1):
        h += cyl(.058, .03, 10, .008, '#8a92c8', 'Metal').rot(x=-90, z=-s * 16).at(s * .066, .18, .785) + cyl(.044, .012, 9, 0, '#c8ff6a', 'Glow').rot(x=-90, z=-s * 16).at(s * .072, .208, .785)
        h += cyl(.05, .07, 9, .01, RD, 'Metal').rot(x=-90, z=-s * 40).rot(x=-14).at(s * .07, .17, .665) + torus(.05, .01, 9, 4, BK, 'Metal').rot(x=90, z=-s * 40).at(s * .115, .225, .655)
    h += cyl(.035, .04, 8, .008, '#8a92c8', 'Metal').rot(x=-90).at(0, .19, .68)
    m.add('Head', h, (0, 0, .62))
    can = cyl(.05, .15, 9, .01, '#dfe4f7', 'Metal') + torus(.051, .014, 9, 4, RD, 'Metal').at(0, 0, .08) + cyl(.022, .03, 6, 0, BK, 'Metal').at(0, 0, .15) + ball(.07, 7, 5, '#eef0ff', 'Leaf', smooth=False).lumpy(.02, 10, 3).at(.02, 0, .24)
    arm(m, 1, (.17, 0, .55), (.35, .08, .68), .05, .042, c, (.33, -.04, .52), .055, BK, role='Leaf', item=can.rot(x=-14, y=12).at(.36, .1, .67))
    arm(m, -1, (.17, 0, .55), (.26, .16, .34), .05, .042, c, (.29, .0, .42), .055, BK, role='Leaf')
    legs(m, .09, .27, .07, .055, dk, foot=(.08, .13, .08), fc=BK, role='Leaf', frole='Leaf')


@enemy('flash_grenadier', 1.0, 'stagger')
def _(m):
    sk, c, li = '#ffc49a', '#e8edff', '#fff27a'
    # tall, thin, and very recently blinded by his own work
    b = lathe([(.11, .36), (.13, .38), (.14, .54), (.15, .64), (.08, .72), (0, .73)], 10, c, 'Leaf', sy=.8)
    for z in (.42, .56): b += lathe([(.145, z), (.152, z + .02), (.147, z + .045)], 10, RD, 'Leaf', sy=.8, caps=False)
    b += cyl(.135, .045, 10, .01, BK, 'Leaf').scale(1, .82, 1).at(0, 0, .36)
    for s in (1, -1): b += cyl(.035, .09, 7, .006, NL, 'Leaf').at(s * .12, .06, .29)
    m.add('Body', b, (0, 0, .37))
    h = ball((.13, .125, .15), 11, 8, sk).at(0, .02, .87)
    q = h.copy()
    h += decal(q, o_ellipse(.085, .05, 10), (.0, .8), '#6a5a70', lift=.01, rings=2) # soot
    # dark glasses knocked skew; one eye out and spinning
    def swirl(r):
        g = cyl(r, .02, 10, .004, WH, 'Eye').rot(x=-90)
        p = [(r * .8 * (1 - i / 11) * math.sin(i * 1.05), .024, r * .8 * (1 - i / 11) * math.cos(i * 1.05)) for i in range(11)]
        return g + tube(p, r * .1, 4, BK, 'Eye')
    h += swirl(.06).at(-.062, .125, .895)
    h += (box(.13, .02, .075, .012, BK, 'Metal').at(.07, .02, -.04) + box(.11, .02, .062, .012, BK, 'Metal').at(-.08, .02, -.04) + box(.1, .02, .015, 0, BK, 'Metal')).rot(y=24).at(.0, .15, .925)
    h += mouth(q, .045, .035, .8, lift=-.3, blocks=3) + ball((.028, .04, .028), 7, 5, '#ff9a7a').at(0, .15, .855)
    h += dome((.155, .15, .13), 11, 4, NV, 'Metal').rot(y=-9).at(0, 0, .925) + torus(.155, .018, 11, 4, YE, 'Metal').rot(y=-9).at(0, 0, .93)
    for k in range(3): h += plate(o_star(.034, .014, 5), .014, 0, li, 'Glow').at(.24 * math.sin(k * 2.1 + .4), .24 * math.cos(k * 2.1 + .4) * .9, 1.0 + .03 * (k % 2)) # seeing stars
    m.add('Head', h, (0, 0, .73))
    burst = fan(8, lambda i, a: cone(.045, .16 if i % 2 else .24, 4, li if i % 2 else '#ffffff', 'Glow').at(0, 0, .04).rot(y=a)) + ball(.08, 8, 5, '#ffffff', 'Glow')
    nade = cyl(.05, .13, 8, .01, NL, 'Metal') + cyl(.056, .03, 8, .004, BK, 'Metal').at(0, 0, .02) + cyl(.03, .04, 6, 0, BK, 'Metal').at(0, 0, .13)
    arm(m, 1, (.13, 0, .65), (.33, .1, .84), .042, .034, c, (.3, -.02, .68), .048, BK, role='Leaf', item=nade.at(.33, .12, .8) + burst.scale(.8).at(.34, .13, 1.0))
    arm(m, -1, (.13, 0, .65), (.17, .23, .88), .042, .034, c, (.3, .06, .72), .048, BK, role='Leaf')
    legs(m, .075, .39, .055, .045, NV, foot=(.075, .13, .08), fc=BK, role='Leaf', frole='Leaf')


@enemy('sniper', .78, 'sneak')
def _(m):
    cs = ['#c9a23a', '#9a7a2e', '#e0c05a', '#7a5a34']
    # a haystack with opinions
    b = lathe([(.27, .1), (.28, .18), (.24, .36), (.15, .54), (.05, .64), (0, .65)], 11, '#6a4a34', 'Leaf')
    for r, (z, R, L, n) in enumerate(((.2, .26, .2, 13), (.32, .24, .2, 12), (.44, .19, .19, 10), (.54, .13, .17, 8), (.64, .06, .16, 6))):
        for i in range(n):
            a = TAU * (i + .5 * r) / n; d = Vector((math.sin(a), math.cos(a), 0))
            if r in (2, 3) and d.y > .82: continue
            b += blade([d * R * .85 + Vector((0, 0, z + .04)), d * (R + .05) + Vector((0, 0, z - L * .4)), d * (R + .07) + Vector((0, 0, z - L))], [.05, .06, .0], .02, cs[(i * 3 + r) % 4], 'Leaf', up=d)
    for x, y, z in ((.12, -.05, .66), (-.1, -.08, .64), (.02, -.12, .7)): b += blade([(x, y, z), (x * 1.5, y * 1.4, z + .1), (x * 2.2, y * 1.6, z + .17)], [.012, .03, 0], .012, '#6fae3a', 'Leaf', up=(0, 1, 0))
    b += ball((.12, .09, .09), 9, 6, BK, 'Leaf').at(0, .13, .47)
    b += eye((-.05, .2, .485), .042, c=WH, lid=.45, tilt=20, skin='#6a4a34', size=.42, side=-1, seg=8)
    m.add('Body', b, (0, 0, .12))
    # the rifle is longer than the sniper
    g = tube([(.09, -.12, .42), (.09, .1, .43)], [(.03, .05), (.032, .045)], 6, '#7a3f2a', 'Metal') + box(.06, .34, .07, .014, NV, 'Metal').at(.09, .26, .4) + tube([(.09, .42, .435), (.09, 1.02, .455)], [.02, .017], 7, BK, 'Metal') + cyl(.032, .1, 8, .006, NL, 'Metal').rot(x=-88).at(.09, .98, .453)
    g += tube([(.09, .1, .52), (.09, .36, .53)], .036, 8, BK, 'Metal', (0, 0)) + cyl(.046, .04, 9, .006, NL, 'Metal').rot(x=-88).at(.09, .34, .53) + cyl(.036, .006, 8, 0, '#ff3a3a', 'Glow').rot(x=-88).at(.09, .384, .531) + box(.02, .05, .05, 0, BK, 'Metal').at(.09, .24, .46)
    for s in (1, -1): g += tube([(.09, .72, .43), (.09 + s * .1, .76, .0)], .013, 4, BK, 'Metal')
    g += limb((.18, .02, .36), (.1, .18, .39), .05, .042, 6, cs[1], 'Leaf') + fist((.1, .18, .385), .046, BK, 'Leaf') + ball((.02, .02, .06), 5, 4, '#6fae3a', 'Leaf').at(.09, .56, .5)
    m.add('ArmR', g, (.18, .02, .38))
    m.add('ArmL', limb((-.18, .02, .36), (.04, .42, .38), .05, .04, 6, cs[0], 'Leaf', mid=(-.16, .26, .3), n=4) + fist((.05, .42, .385), .046, BK, 'Leaf', -1), (-.18, .02, .36))
    legs(m, .12, .14, .06, .05, '#6a4a34', foot=(.085, .14, .08), fc=BK, role='Leaf', frole='Leaf', footx=.15, footy=.04)


@enemy('the_vip', .96, 'strut')
def _(m):
    su, sk, hr, go, pk = '#fff4e4', '#8a5238', '#b9a6f5', YE, '#d93a8a'
    b = lathe([(.1, .2), (.2, .23), (.25, .36), (.22, .5), (.13, .6), (0, .62)], 12, su, 'Leaf', sy=.95)
    b += tube([(0, .1, .6), (0, .22, .46), (0, .245, .34)], [(.07, .03), (.06, .03), (.02, .02)], 6, '#5a3a9f', 'Leaf', up=(0, 1, 0)) + sum((blade([(0, .2, .585), (s * .06, .21, .62), (s * .11, .19, .59)], [.012, .045, .04], .03, pk, 'Leaf', up=(0, 1, 0)) for s in (1, -1)), None)
    for s in (1, -1): b += blade([(s * .09, .08, .59), (s * .13, .19, .5), (s * .04, .25, .34)], [.04, .06, 0], .025, '#ffffff', 'Leaf', up=(0, 1, 0))
    b += torus(.12, .022, 12, 4, go, 'Metal').rot(x=26).at(0, .05, .55) + plate(o_star(.055, .026), .03, .006, go, 'Metal').rot(x=12).at(0, .235, .45) + ball(.016, 5, 4, go, 'Metal').at(0, .245, .3)
    b += torus(.15, .055, 12, 5, '#8a4fd0', 'Leaf', arc=230).rot(x=20, z=155).at(0, -.02, .57) + sum((blade([(s * .14, .06, .56), (s * .19, .1, .42), (s * .2, .1, .26)], [.045, .055, .05], .035, '#8a4fd0', 'Leaf', up=(0, 1, 0)) for s in (1, -1)), None)
    m.add('Body', b, (0, 0, .22))
    h = ball((.155, .145, .145), 11, 8, sk).at(0, .02, .72)
    q = h.copy()
    h += box(.32, .035, .1, .025, BK, 'Metal', taper=1.05).at(0, .155, .7) + blade([(-.12, .176, .78), (-.05, .176, .73)], [.012, .006], .006, '#8a92c8', 'Metal', up=(0, 1, 0)) + sum((tube([(s * .15, .15, .765), (s * .158, .0, .755)], .01, 4, go, 'Metal') for s in (1, -1)), None)
    h += ball((.03, .035, .028), 7, 5, '#a8684a').at(0, .17, .69) + mouth(q, .06, .03, .645, lift=.9, blocks=5, tc=WH) + box(.02, .025, .02, 0, go, 'Metal').at(.02, .15, .628)
    for s in (1, -1): h += ball((.03, .03, .04), 6, 4, sk).at(s * .155, .01, .71) + ball(.014, 5, 4, go, 'Metal').at(s * .162, .02, .67)
    # hair with its own security detail
    h += tube(spline([(0, -.13, .74), (0, -.14, .9), (0, -.03, 1.02), (0, .13, 1.06), (0, .25, .99), (0, .25, .89), (0, .18, .88)], 10), [(.12, .06), (.155, .085), (.17, .1), (.165, .1), (.15, .085), (.13, .06), (.1, .035)], 9, hr, 'Leaf')
    for x in (-.09, -.03, .03, .09): h += tube(spline([(x, -.215, .9), (x, -.06, 1.115), (x, .15, 1.16), (x * .9, .33, 1.02), (x * .85, .32, .9)], 6), [.006, .018, .02, .018, .012, .004], 4, '#e4daff', 'Leaf')
    m.add('Head', h, (0, 0, .6))
    case = box(.3, .09, .2, .02, go, 'Metal') + box(.31, .1, .02, .004, '#b87a12', 'Metal').at(0, 0, .13) + torus(.04, .013, 7, 4, '#b87a12', 'Metal', arc=180).rot(x=90).at(0, 0, .2) + tube([(-.02, 0, .24), (-.03, .0, .3)], .009, 4, '#dfe4f7', 'Metal')
    arm(m, -1, (.2, 0, .53), (.34, .06, .33), .05, .042, su, (.33, .0, .45), .055, sk, role='Leaf', hrole='Skin', item=case.rot(z=80).at(-.35, .07, .08), cuff='#ffffff')
    ph = box(.05, .02, .13, .008, BK, 'Metal') + box(.04, .008, .1, 0, '#7ae8ff', 'Glow').at(0, .012, .015)
    arm(m, 1, (.2, 0, .53), (.27, .16, .66), .05, .042, su, (.34, .05, .48), .055, sk, role='Leaf', hrole='Skin', item=ph.rot(x=-10, z=190).at(.27, .2, .68), cuff='#ffffff')
    legs(m, .1, .24, .075, .055, su, foot=(.075, .14, .07), fc=pk, role='Leaf', frole='Leaf')


def wheels(m, x, ys, r, w, hub, tyre=BK, n=12):
    g = None
    for y in ys:
        q = lathe([(r * .84, -w / 2), (r, -w * .3), (r, w * .3), (r * .84, w / 2)], n, tyre, 'Metal') + lathe([(r * .55, 0), (r * .5, w * .58), (r * .2, w * .62)], 8, hub, 'Metal') + sum((ball(r * .08, 4, 3, BK, 'Metal').at(r * .36 * math.cos(a * 1.57), r * .36 * math.sin(a * 1.57), w * .6) for a in range(4)), None)
        g = q.rot(y=90).at(x, y, r) + g
    m.add('WheelR', g, (x, sum(ys) / len(ys), r), ''); m.add('WheelL', g.mirror(), (-x, sum(ys) / len(ys), r), '')


@enemy('apc', 1.15, 'drive', wheels='each wheel spins about its own centre; Wheel* here are one side each')
def _(m):
    # a sulking box on six wheels
    hull = [(-.62, .22), (.5, .22), (.68, .4), (.62, .56), (.42, .78), (-.6, .78), (-.68, .56)]
    b = plate(hull, .56, .04, NV, 'Metal').rot(z=90) # outline runs nose to tail
    b += plate([(-.64, .44), (.665, .44), (.655, .52), (-.66, .52)], .6, .0, YE, 'Metal').rot(z=90)
    for i in range(7):
        for s in (1, -1): b += box(.02, .07, .08, 0, BK, 'Metal').at(s * .295, -.52 + .17 * i, .44)
    for s in (1, -1):
        b += box(.05, .28, .16, .015, NL, 'Metal').at(s * .28, -.3, .56) + box(.02, .16, .06, 0, '#bfeaff', 'Metal').at(s * .306, -.3, .62) + box(.12, .2, .035, .01, BK, 'Metal').at(s * .32, .42, .36) + box(.12, .2, .035, .01, BK, 'Metal').at(s * .32, -.08, .36) + box(.12, .2, .035, .01, BK, 'Metal').at(s * .32, -.5, .36)
    # headlamps under heavy steel lids
    for s in (1, -1): b += eye((s * .165, .52, .66), .095, (-s * 5, -4), c='#fff6b0', lid=.44, tilt=24, skin=NL, size=.4, side=s, d=(s * .15, 1, .3))
    b += box(.44, .05, .15, .02, BK, 'Metal').rot(x=-30).at(0, .63, .33) + sum((box(.05, .03, .1, .006, '#dfe4f7', 'Metal').rot(x=-30).at(-.165 + .066 * i, .665, .355) for i in range(6)), None)
    b += box(.6, .1, .08, .02, YE, 'Metal').at(0, .66, .2) + sum((plate([(-.03, 0), (.03, 0), (.0, .08), (-.06, .08)], .012, 0, BK, 'Metal').at(-.2 + .13 * i, .714, .2) for i in range(4)), None)
    b += tube([(-.22, -.6, .76), (-.24, -.62, 1.12)], .01, 4, BK, 'Metal') + ball(.022, 5, 4, RD, 'Metal').at(-.24, -.62, 1.13)
    b += box(.2, .16, .12, .02, '#7a8a5a', 'Metal').at(.14, -.5, .78) + cyl(.06, .14, 8, .01, OR, 'Metal').rot(y=90).at(-.18, -.46, .84)
    m.add('Body', b, (0, 0, .3))
    h = cyl(.19, .08, 12, .02, NL, 'Metal').at(0, -.04, .78) + torus(.13, .022, 10, 4, BK, 'Metal').at(0, -.04, .87)
    h += ball((.095, .09, .1), 9, 6, '#ffc49a', 'Skin').at(0, -.04, .94) + dome((.115, .11, .1), 10, 4, NV, 'Metal').at(0, -.05, .965) + sum((eye((s * .038, .04, .95), .032, lid=.15, tilt=-14, skin='#d98a6a', size=.5, side=s, seg=7) for s in (1, -1)), None)
    h += sum((fist((s * .1, .06, .88), .034, BK, 'Metal', s, False, 6) for s in (1, -1)), None) + tube([(.12, .06, .87), (.12, .42, .88)], [.032, .022], 7, BK, 'Metal') + torus(.028, .012, 7, 4, YE, 'Metal').rot(x=90).at(.12, .4, .88)
    # blues and twos
    h += box(.34, .08, .03, .008, BK, 'Metal').at(0, -.22, .86) + box(.13, .07, .06, .014, RD, 'Glow').at(.1, -.22, .885) + box(.13, .07, .06, .014, '#4aa8ff', 'Glow').at(-.1, -.22, .885)
    m.add('Head', h, (0, -.04, .8))
    wheels(m, .32, (.42, -.08, -.5), .18, .13, YE)


@enemy('siege_tank', 1.7, 'drive')
def _(m):
    c, lt, dk, tr = OR, '#ffb04a', '#b8461a', BK
    b = plate([(-.78, .3), (.62, .3), (.86, .52), (.7, .7), (-.8, .7), (-.88, .52)], .78, .04, c, 'Metal').rot(z=90)
    b += box(.84, .5, .1, .03, lt, 'Metal').at(0, -.35, .69)
    for i in range(6): b += box(.09, .02, .1, 0, YE if i % 2 else tr, 'Metal').rot(x=-0).at(-.225 + .09 * i, .79, .47)
    b += box(.62, .1, .12, .03, tr, 'Metal').at(0, .8, .33) + sum((cone(.05, .16, 5, '#dfe4f7', 'Metal').rot(x=-90).at(-.24 + .12 * i, .85, .39) for i in range(5)), None)
    # exhausts, a rack of shells, and a white flag it keeps for other people
    for s in (1, -1): b += tube([(s * .24, -.78, .7), (s * .24, -.86, .86), (s * .24, -.88, 1.04)], [.05, .05, .062], 8, tr, 'Metal', (0, 0)) + ball(.07, 6, 4, '#cfd4f0', 'Metal', smooth=False).at(s * .24, -.9, 1.12)
    for i in range(4): b += cyl(.05, .14, 8, .0, YE, 'Metal').at(-.21 + .14 * i, -.55, .78) + lathe([(.05, 0), (.045, .06), (0, .14)], 8, '#dfe4f7', 'Metal').at(-.21 + .14 * i, -.55, .92)
    m.add('Body', b, (0, 0, .4))
    # tracks: one lumpy belt a side
    def track(s):
        o = [(-.86, .34), (-.74, .56), (.7, .56), (.9, .38), (.74, .06), (.6, .0), (-.6, .0), (-.78, .08)]
        g = plate(o, .24, .03, tr, 'Metal').rot(z=90).at(s * .5, 0, 0)
        n = len(o)
        for i in range(n):
            a, e = Vector((o[i][0], o[i][1])), Vector((o[(i + 1) % n][0], o[(i + 1) % n][1])); L = (e - a).length; k = max(1, round(L / .17))
            for j in range(k):
                p = a + (e - a) * (j + .5) / k; an = math.degrees(math.atan2(e.y - a.y, e.x - a.x))
                g += box(.27, .07, .045, 0, '#5a5480', 'Metal').at(0, 0, -.022).rot(x=an).at(s * .5, p.x, p.y)
        for y in (-.58, -.2, .18, .56): g += lathe([(.17, 0), (.17, .03), (.12, .05), (.05, .055)], 10, lt, 'Metal').rot(y=90 * s).at(s * .61, y, .24) + ball(.045, 6, 4, tr, 'Metal').at(s * .665, y, .24)
        g += box(.3, 1.5, .05, .015, c, 'Metal').at(s * .5, -.02, .58) + sum((box(.31, .1, .055, 0, YE, 'Metal').at(s * .5, -.6 + .3 * i, .579) for i in range(5)), None)
        return g
    m.add('WheelR', track(1), (.5, 0, .3), ''); m.add('WheelL', track(-1), (-.5, 0, .3), '')
    # turret with a face like a landlady
    t = ball((.44, .46, .26), 12, 7, c, 'Metal', p=2.7).at(0, -.08, 1.0) + torus(.36, .04, 14, 4, tr, 'Metal').at(0, -.08, .8)
    q = ball((.44, .46, .26), 12, 7, p=2.7).at(0, -.08, 1.0)
    t += sum((eye((s * .22, .26, 1.12), .13, (-s * 6, 0), c='#fff6b0', iris='#ff3a3a', lid=.42, tilt=30, skin=dk, size=.34, side=s, d=(s * .15, 1, .2)) for s in (1, -1)), None)
    # the barrel is the nose
    d = Vector((0, 1, .22)).normalized()
    g = lathe([(.17, 0), (.17, .12), (.12, .16), (.105, .5), (.13, .52), (.13, .6), (.1, .62), (.095, .78), (.15, .8), (.16, .9), (.12, .95), (.1, .95), (.1, .86), (0, .86)], 12, lt, 'Metal')
    g.paint(lambda x, y, z, o: tr if z > .79 or .5 < z < .61 else (YE if .64 < z < .76 else None))
    t += g.aim(d).at(0, .28, .98)
    t += sum((ball(.028, 5, 4, tr, 'Metal').at(.4 * math.sin(a), -.08 + .42 * math.cos(a), 1.02) for a in (1.4, 2.0, 2.7, 3.6, 4.3, 4.9)), None)
    t += cyl(.17, .07, 11, .02, dk, 'Metal').at(-.14, -.2, 1.22) + torus(.05, .015, 8, 4, tr, 'Metal', arc=180).rot(x=90).at(-.14, -.2, 1.29)
    # searchlight and siren
    t += tube([(.2, -.2, 1.22), (.2, -.2, 1.38)], .03, 6, tr, 'Metal') + lathe([(.06, 0), (.12, .08), (.13, .18), (.11, .18), (0, .13)], 11, NV, 'Metal').rot(x=-84, z=-10).at(.2, -.24, 1.46) + cyl(.105, .012, 10, 0, '#fff6a0', 'Glow').rot(x=-84, z=-10).at(.225, -.08, 1.475)
    t += cyl(.055, .1, 9, .012, RD, 'Glow').at(-.3, -.3, 1.2) + tube([(-.02, -.42, 1.2), (-.03, -.46, 1.7)], .012, 4, tr, 'Metal') + plate([(0, 0), (.24, .02), (.18, .08), (.24, .14), (0, .15)], .014, 0, NV, 'Metal').rot(z=60).at(-.03, -.46, 1.53)
    m.add('Head', t, (0, -.08, .8))
