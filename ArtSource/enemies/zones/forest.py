"""Mystic Forest: plum, berry, amber and cream against moss green."""
from bodies import *


@enemy('slimey', .62, 'hop')
def _(m):
    c = '#a04fd0'
    # one pudding pinching itself into two: two tops, one eye each, two different moods
    b = soft([((-.25, 0, .3), (.27, .27, .34), c), ((.27, 0, .2), (.23, .24, .23), c), ((0, 0, .08), (.4, .26, .12), c)], .05, .075, floor=0)
    b.paint(lambda x, y, z, o: lite(c, .25) if (z > .52 and x < 0) or (z > .36 and x > .1) else (dark(c, .22) if z < .09 else None))
    b += eye((-.25, .2, .42), .125, (6, 2), lid=.38, tilt=26, skin=dark(c, .15), size=.5, side=-1)
    b += eye((.28, .16, .28), .105, (-6, 6), lid=.1, skin=lite(c, .15), size=.62, side=1)
    b += mouth(b, .1, .055, .19, -.24, lift=-.7, fangs=2, fang=.045)
    b += mouth(b, .075, .06, .13, .29, lift=.6, tongue='#ff8fb0')
    for x, y, z, r in ((-.45, .12, .52, .045), (-.16, -.12, .62, .055), (.44, .12, .36, .04), (.2, -.14, .42, .045), (-.04, .16, .3, .035)): b += ball(r, 7, 5, lite(c, .5)).at(x, y, z)
    b += blade([(-.26, 0, .6), (-.29, .02, .72), (-.4, .04, .82), (-.52, .04, .83)], [.018, .05, .075, .0], .03, '#f2a13a', 'Leaf', up=(0, 1, 0))
    m.add('Body', b)


@enemy('dire_wolf', .82, 'gallop')
def _(m):
    c, lt, dk = '#6a5590', '#efe0c8', '#43325f'
    b = tube([(0, -.42, .42), (0, -.25, .43), (0, .02, .49), (0, .24, .56)], [(.12, .13), (.15, .16), (.19, .22), (.2, .23)], 9, c, 'Fur')
    b.paint(lambda x, y, z, o: lt if z < .4 and y > -.2 else None)
    # the ruff: three rows of fat fur spikes make the wolf all shoulders
    for k, (y, z, r, L, n, cc) in enumerate(((.30, .60, .17, .24, 9, lt), (.18, .62, .20, .28, 8, c), (.03, .60, .19, .25, 7, dk))):
        for i in range(n):
            a = math.radians(-125 + 250 * i / (n - 1))
            dx, dz = math.sin(a), math.cos(a)
            p = Vector((dx * r, y, z - .04 + dz * r)); d = Vector((dx, -.75, dz * .9 + .1)).normalized()
            b += blade([p, p + d * L * .5, p + d * L], [.075, .06, 0], .05, cc, 'Fur', up=(dx, 0, dz), ends=(0, 0))
    m.add('Body', b, (0, -.1, .45))
    h = ball((.155, .16, .14), 10, 7, c, 'Fur').at(0, .46, .62)
    h += tube([(0, .5, .59), (0, .64, .56), (0, .76, .555)], [(.12, .085), (.085, .062), (.06, .05)], 8, lt, 'Fur')
    h += tube([(0, .5, .52), (0, .64, .475), (0, .78, .5)], [(.1, .04), (.08, .035), (.055, .03)], 7, dk, 'Fur')
    h += ball((.042, .035, .032), 6, 5, '#1f1630').at(0, .81, .585)
    for s in (1, -1):
        h += cone(.02, .08, 5, '#fff8e2', 'Fur').at(s * .055, .765, .5) + cone(.018, .06, 5, '#fff8e2', 'Fur').at(s * .07, .67, .49)
        h += blade([(s * .1, .42, .72), (s * .15, .38, .84), (s * .17, .33, .93)], [.055, .06, 0], .05, dk, 'Fur', up=(0, 1, 0), ends=(0, 0))
    h += eyes(h, .085, .665, .055, c='#ffb52e', pupil='#2a1030', slit=.45, lid=.4, tilt=28, skin=dk, size=.5, sink=.2)
    m.add('Head', h, (0, .36, .58))
    t = tube([(0, -.42, .46), (0, -.6, .5), (0, -.76, .62), (0, -.84, .78)], [.05, .11, .12, .02], 7, c, 'Fur')
    t.paint(lambda x, y, z, o: lt if y < -.72 else None)
    m.add('Tail', t, (0, -.42, .46))
    quadlegs(m, .13, .2, .42, .11, -.34, .42, .085, .045, c, (.062, .085, .06), dk, 'Fur', claw='#fff8e2', bend=.1)


@enemy('thornling', .72, 'waddle')
def _(m):
    c, dk = '#c43a5c', '#3c1834'
    b = ball((.2, .19, .2), 10, 7, dk).at(0, 0, .42)
    P = [(-.34, .1, .5), (.05, -.3, .62), (.3, .16, .35)]
    # hoops of briar around a dark middle, thorns outward
    hoops = [(0, 0, 0, .31), (90, 20, 0, .33), (90, -35, 60, .31), (90, 10, 120, .34), (65, 0, 30, .3)]
    import random
    rnd = random.Random(4)
    for k, (ax, ay, az, R) in enumerate(hoops):
        cc = mix(c, '#7d2352', .35 * (k % 3))
        t = torus(R, .036, 14, 5, cc, 'Leaf').lumpy(.16, 3.1, k + 2)
        for i in range(6):
            a = math.radians(60 * i + 17 * k)
            t += cone(.03, .12, 4, '#ffe0a8', 'Leaf').rot(y=90).at(R + .02, 0, 0).rot(z=math.degrees(a))
        b += t.rot(ax, ay, az).at(0, 0, .43)
    for k in range(9):
        a = 2.4 * k; z = .16 + .065 * k; r = .33 * math.sin(math.acos(max(-1, min(1, (z - .43) / .36))))
        p = Vector((r * math.sin(a), r * math.cos(a), z)); d = Vector((math.sin(a + 1.1), math.cos(a + 1.1), .3))
        if p.y < .2: b += blade([p, p + d * .08, p + d * .15], [.015, .05, 0], .015, '#e8c04a' if k % 3 == 0 else '#8a9a3a', 'Leaf', up=(math.sin(a), math.cos(a), .3))
    for p, r in (((.24, .2, .6), .05), ((-.29, .12, .33), .045), ((-.1, .22, .7), .04), ((.05, -.3, .5), .05)):
        b += ball(r, 7, 5, '#ff9a2e', 'Leaf').at(*p)
    for x, a in ((-.05, -25), (.06, 30)):
        b += blade([(x, 0, .72), (x + a * .002, 0, .84), (x + a * .006, .03, .9)], [.02, .07, 0], .02, '#e8c04a', 'Leaf', up=(0, 1, 0))
    b += eyes(b, .085, .46, .085, sink=-.55, d=(0, 1, .12), c='#ffe86a', iris=None, pupil='#2a0d24', lid=.36, tilt=26, skin=dk, size=.42, m='Glow')
    m.add('Body', b, (0, 0, .2))
    legs(m, .1, .24, .05, .04, '#7d2352', foot=(.075, .1, .06), fc='#7d2352', role='Leaf', footx=.14, claw='#ffe0a8')


@enemy('gloom_bat', .62, 'flap', hover=.55)
def _(m):
    c, w = '#4b3f8f', '#e0628f'
    b = ball((.21, .19, .22), 12, 8, c, 'Fur').at(0, 0, .3)
    b.paint(lambda x, y, z, o: '#b9a7e6' if y > .08 and z < .27 else None)
    # brow tuft and heavy lids: it is having a bad evening
    for a in (-22, 0, 22): b += blade([(0, .02, .49), (a * .002, .05, .58), (a * .005, .1, .62)], [.045, .04, 0], .03, dark(c, .3), 'Fur', up=(0, 1, 0))
    for s in (1, -1):
        e = blade([(s * .1, 0, .46), (s * .19, 0, .62), (s * .27, -.02, .76)], [.07, .1, 0], .035, c, 'Fur', up=(0, 1, 0), ends=(0, 0))
        e += blade([(s * .115, .03, .49), (s * .19, .035, .61), (s * .25, .015, .7)], [.035, .06, 0], .02, w, 'Fur', up=(0, 1, 0), ends=(0, 0))
        b += e
        b += limb((s * .07, 0, .1), (s * .07, .03, .02), .02, .018, 5, dark(c, .3), 'Fur') + claws(.03, .03, .03, '#f4ead2', 2, 'Fur', y=.03, r=.012).at(s * .07, .02, 0)
    b += eyes(b, .095, .335, .088, c='#ffe27a', pupil='#1c1236', lid=.47, tilt=-14, skin=dark(c, .25), size=.45, look=(0, -8))
    b += mouth(b, .075, .045, .185, lift=-.7, fangs=2, fang=.055)
    b += ball((.028, .02, .02), 6, 4, w, 'Fur').at(0, .195, .265)
    m.add('Body', b, (0, 0, .3))
    m.both('Wing', batwing(.5, .3, w, dark(c, .25), 3, rise=.16, role='Fur', brole='Fur').rot(z=-14).at(.17, -.02, .34), (.17, -.02, .34))


@enemy('jungle_spearman', .86, 'march')
def _(m):
    c, sp, bl = '#ff8a24', '#25306b', '#ffd9a0'      # a dart-frog trooper: bright means trouble
    b = lathe([(.0, .2), (.15, .22), (.2, .32), (.19, .44), (.12, .54), (0, .56)], 10, c, sy=.85)
    b.paint(lambda x, y, z, o: bl if y > .07 and z < .5 else None)
    for i in range(9): # leaf skirt
        a = math.radians(40 * i)
        d = Vector((math.sin(a), math.cos(a) * .85, 0))
        b += blade([d * .17 + Vector((0, 0, .33)), d * .235 + Vector((0, 0, .22)), d * .25 + Vector((0, 0, .11))], [.06, .075, 0], .02, ['#8d3f86', '#b154a0'][i % 2], 'Leaf', up=d)
    b += tube([(-.14, .1, .5), (.02, .17, .4), (.17, .08, .29)], .022, 5, '#5a2f1c', 'Leaf')
    m.add('Body', b, (0, 0, .26))
    h = ball((.23, .19, .145), 12, 7, c).at(0, .02, .62)
    h.paint(lambda x, y, z, o: bl if z < .585 and y > .02 else None)
    for s in (1, -1): h += ball(.1, 9, 6, c).at(s * .13, .04, .73)
    h += eyes(h, .135, .745, .085, sink=.25, d=(0, 1, .1), pupil='#1b1424', c='#fff3b8', slit=2.2, lid=.2, tilt=22, skin=sp, size=.36)
    h += mouth(h, .15, .03, .605, lift=-.35, c='#5a1c2a', n=9)
    for x, y, z, r in ((.0, -.13, .72, .05), (.17, -.08, .64, .045), (-.17, -.09, .66, .04), (-.03, .05, .77, .035)): h += ball((r, r, r * .8), 7, 5, sp).at(x, y, z)
    # half a nutshell for a helmet
    h += dome((.13, .13, .12), 10, 3, '#7a4524', 'Leaf').at(0, -.02, .74) + cone(.025, .07, 5, '#5a2f1c', 'Leaf').at(0, -.02, .85)
    m.add('Head', h, (0, 0, .56))
    sp1 = tube([(.33, .16, .04), (.33, .14, 1.0)], .02, 6, '#c9a24e', 'Leaf') + blade([(.33, .14, .96), (.33, .14, 1.06), (.33, .14, 1.24)], [.03, .075, 0], .035, '#e8e2f4', 'Leaf', up=(0, 1, 0), ends=(0, 0))
    sp1 += torus(.03, .016, 7, 4, '#e0418a', 'Leaf').at(.33, .14, .95) + blade([(.33, .14, .93), (.4, .12, .88), (.43, .12, .78)], [.01, .03, 0], .012, '#e0418a', 'Leaf', up=(0, 1, 0))
    arm(m, 1, (.16, 0, .47), (.33, .15, .42), .05, .042, c, (.27, .02, .38), .065, sp, item=sp1)
    arm(m, -1, (.16, 0, .47), (.25, .1, .3), .05, .042, c, (.26, -.02, .38), .065, sp)
    legs(m, .1, .25, .075, .05, c, foot=(.085, .14, .055), fc=sp, footx=.13)


@enemy('mushroom_hopper', .78, 'hop')
def _(m):
    c, st, gl = '#ff7fae', '#f6e6cf', '#ffd54a'
    b = lathe([(0, .2), (.12, .21), (.15, .3), (.11, .42), (.1, .52)], 9, st)
    # a wind-blown bell of a cap with the face on it, gills showing under the brim
    cap = lathe([(.08, .44), (.29, .39), (.35, .4), (.345, .47), (.3, .58), (.25, .7), (.18, .8), (.1, .87), (0, .9)], 14, c, 'Leaf')
    cap.paint(lambda x, y, z, o: '#7a2c62' if z < .42 and math.hypot(x, y) < .32 else (lite(c, .45) if z > .8 else None))
    cap.map(lambda x, y, z: (x + .75 * max(0, z - .62) ** 1.4, y - .35 * max(0, z - .6), z + .035 * math.sin(4 * math.atan2(y, x) + .6) * min(1, math.hypot(x, y) / .3) - (.25 * max(0, z - .8))))
    for a, z, r in ((25, .52, .05), (165, .6, .05), (200, .5, .035), (265, .62, .055), (330, .68, .042), (90, .77, .035), (225, .74, .035)):
        q = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0))
        k = cap.hit(q * 3 + Vector((.05, 0, z)), -q)
        if k: b += (torus(r, r * .4, 8, 4, gl, 'Leaf') + G([(0, 0, 0)] + [(r * math.cos(TAU * i / 8), r * math.sin(TAU * i / 8), 0) for i in range(8)], [(0, i + 1, (i + 1) % 8 + 1) for i in range(8)], '#8a3a1a', 'Leaf')).aim(k[1]).at(*k[0])
    b += cap
    b += eyes(cap, .115, .6, .085, lid=.34, tilt=18, skin='#d94f88', size=.55)
    b += mouth(cap, .09, .045, .49, lift=.6, tongue='#ffb0c8')
    for i in range(7): b += blade([(-.09 + .03 * i, .1, .4), (-.1 + .033 * i, .16, .33), (-.1 + .033 * i, .16, .26 - .03 * (i % 2))], [.02, .02, 0], .012, '#fff6e6', 'Leaf', up=(0, 1, 0))
    m.add('Body', b, (0, 0, .24))
    g = ball((.095, .14, .11), 9, 6, '#d7a0c4').rot(x=20).at(.14, -.04, .23) + limb((.16, -.12, .2), (.17, -.1, .05), .04, .035, 6, '#d7a0c4')
    g += tube([(.17, -.12, .035), (.18, .06, .035), (.19, .2, .03)], [(.045, .032), (.06, .035), (.05, .025)], 7, '#a9628f')
    m.both('Leg', g, (.13, -.04, .26))


@enemy('weird_shaman', .98, 'waddle')
def _(m):
    robe, l2, dk = '#d9562e', '#f2a13a', '#2b1636'
    b = lathe([(.24, .02), (.25, .1), (.2, .34), (.14, .5), (0, .56)], 11, dark(robe, .35), 'Leaf')
    for k, (z, r, L, n, cc) in enumerate(((.24, .2, .24, 10, robe), (.38, .17, .22, 9, l2), (.52, .13, .2, 8, robe))):
        for i in range(n):
            a = TAU * (i + .5 * k) / n
            d = Vector((math.sin(a), math.cos(a), 0)); u = Vector((0, 0, 1))
            b += blade([d * r + u * z, d * (r + .07) + u * (z - L * .55), d * (r + .09) + u * (z - L)], [.05, .075, 0], .022, mix(cc, l2 if i % 2 else robe, .3), 'Leaf', up=d)
    m.add('Body', b, (0, 0, .05))
    h = ball((.15, .14, .16), 10, 7, dk).at(0, .03, .62)
    h += tube([(0, .13, .62), (0, .24, .57), (0, .33, .47)], [(.055, .06), (.045, .045), (.01, .01)], 7, '#f4d9a0', 'Leaf')
    h += eye((-.08, .125, .66), .08, (0, 0), c='#7dffb0', pupil='#123a2a', size=.3, m='Glow', lid=0)
    h += eye((.085, .14, .665), .05, (0, 0), c='#7dffb0', pupil='#123a2a', size=.35, m='Glow', lid=0)
    # hair of twigs under an upturned nest, and the bird who is really in charge
    for i in range(9):
        a = math.radians(40 * i + 10)
        d = Vector((math.sin(a), math.cos(a) * .9, 0))
        h += torus(.15, .032, 5, 4, ['#8a5a32', '#6d4226', '#a87443'][i % 3], 'Leaf', arc=80).rot(x=(i % 3 - 1) * 12, z=40 * i).at(0, 0, .76 + .02 * (i % 2))
    h += lathe([(.1, .7), (.19, .76), (.17, .8), (.1, .78)], 10, '#6d4226', 'Leaf').at(0, 0, 0)
    bird = ball((.085, .1, .085), 9, 6, '#4aa7d8', 'Leaf').at(0, 0, .87) + ball(.065, 8, 6, '#4aa7d8', 'Leaf').at(0, .06, .96)
    bird += cone(.025, .07, 5, '#ffc531', 'Leaf').rot(x=-95).at(0, .11, .95)
    bird += eyes(bird, .035, .975, .024, lid=.42, tilt=30, skin='#2f6f9a', size=.6, sink=.2)
    bird += blade([(0, -.08, .88), (0, -.17, .94), (0, -.2, 1.02)], [.03, .045, .01], .02, '#2f6f9a', 'Leaf', up=(0, 1, .5))
    h += bird
    m.add('Head', h, (0, 0, .54))
    st = tube([(.36, .14, .02), (.33, .12, .3), (.38, .13, .6), (.34, .12, .82)], [.028, .024, .026, .03], 6, '#7a4d2e', 'Leaf')
    st += tube([(.34, .12, .82), (.45, .12, .92), (.4, .12, 1.06), (.28, .12, 1.05), (.27, .12, .96)], [.03, .027, .022, .018, .008], 6, '#7a4d2e', 'Leaf')
    st += ball(.06, 6, 4, '#7dffb0', 'Glow', smooth=False).at(.36, .12, .96)
    arm(m, 1, (.12, .02, .47), (.34, .13, .42), .05, .045, dk, (.26, .02, .4), .058, '#8c6bb0', item=st)
    arm(m, -1, (.12, .02, .47), (.29, .2, .47), .05, .045, dk, (.26, .03, .36), .058, '#8c6bb0')


@enemy('temple_guardian', 1.25, 'stomp')
def _(m):
    c, dk, gl, mo = '#ecc3a0', '#a06a72', '#ffd23f', '#6f9a3a'
    b = box(.5, .36, .16, .03, dk, 'Stone').at(0, 0, .3)
    b += box(.66, .44, .36, .05, c, 'Stone', taper=1.12).at(0, 0, .43)
    # shoulders stepped like the temple it fell off
    for z, w, d in ((.78, .82, .46), (.87, .62, .38), (.95, .44, .32)): b += box(w, d, .1, .025, mix(c, '#f4d6b4', (z - .78) * 3), 'Stone').at(0, -.02, z)
    # a doorway for a chest, lit from inside
    b += box(.3, .04, .32, .015, dk, 'Stone').at(0, .235, .44)
    b += plate([(-.09, 0), (.09, 0), (.09, .17), (.05, .24), (-.05, .24), (-.09, .17)], .03, 0, gl, 'Glow').at(0, .252, .47)
    for x in (-.045, .045): b += box(.022, .05, .22, 0, dk, 'Stone').at(x, .25, .46)
    for x, y, z, L in ((-.3, .2, .86, .28), (-.22, .22, .8, .2), (.34, .18, .85, .24)): b += blade([(x, y, z), (x * 1.05, y + .06, z - .1), (x * 1.05, y + .04, z - L)], [.03, .045, 0], .02, mo, 'Leaf', up=(0, 1, 0))
    b += ball((.22, .16, .05), 9, 4, mo, 'Leaf').at(-.24, -.04, .9)
    for x, y, z in ((-.32, .12, .95), (-.16, .1, .97)): # orchids
        for i in range(5): b += ball((.022, .014, .04), 5, 4, '#ff5fa2', 'Leaf').at(0, 0, .04).rot(y=72 * i).at(x, y, z)
        b += ball(.02, 5, 4, gl, 'Leaf').at(x, y + .015, z)
    m.add('Body', b, (0, 0, .35))
    h = box(.36, .32, .2, .04, c, 'Stone').at(0, .06, 1.03) + box(.42, .36, .08, .025, dk, 'Stone').at(0, .06, 1.2) + box(.24, .24, .1, .03, c, 'Stone').at(0, .06, 1.27)
    h += box(.1, .1, .15, .025, mix(c, '#f4d6b4', .5), 'Stone', taper=.7).at(0, .24, 1.03)
    for s in (1, -1):
        h += plate([(0, -.03), (.095, -.012), (.095, .05), (0, .02)], .03, 0, gl, 'Glow').scale(s, 1, 1).at(s * .05, .225, 1.12)
        h += box(.08, .16, .2, .025, dk, 'Stone').at(s * .22, .06, 1.03) + torus(.05, .017, 8, 4, gl, 'Stone').rot(y=90).at(s * .27, .08, 1.02)
    for x in (-.09, -.03, .03, .09): h += box(.045, .03, .05, .006, '#fff1d6', 'Stone').at(x, .225, 1.035 - .025)
    m.add('Head', h, (0, 0, 1.02))
    a = box(.22, .26, .26, .04, dk, 'Stone').at(.52, 0, .68) + box(.17, .2, .2, .03, c, 'Stone').at(.55, .02, .5)
    a += box(.29, .32, .3, .05, c, 'Stone').at(.57, .06, .2) + box(.31, .34, .07, .02, dk, 'Stone').at(.57, .06, .42)
    for i in range(3): a += box(.075, .06, .11, .015, dk, 'Stone').at(.475 + .095 * i, .225, .21)
    m.both('Arm', a, (.5, 0, .82))
    m.both('Leg', box(.2, .24, .22, .03, dk, 'Stone').at(.15, 0, .12) + box(.26, .36, .15, .04, c, 'Stone').at(.16, .05, 0), (.15, 0, .34))


@enemy('elder_treant', 1.95, 'stomp')
def _(m):
    bk, lt, dk = '#8a5a4a', '#c08a63', '#4a2a35'
    r1, r2, r3 = '#e0453a', '#f27a2e', '#ffb52e'
    b = lathe([(.3, .3), (.34, .42), (.3, .66), (.29, .9), (.33, 1.12), (.3, 1.26), (0, 1.3)], 13, bk, 'Wood', sy=.88)
    b.map(lambda x, y, z: (x * (1 + .09 * math.cos(5 * math.atan2(y, x + 1e-9))) + .03 * math.sin(z * 5), y * (1 + .09 * math.cos(5 * math.atan2(y, x + 1e-9))), z))
    b.paint(lambda x, y, z, o: lt if math.cos(5 * math.atan2(y, x)) > .75 else None)
    # a face the bark grew round: deep sockets, a root moustache, moss beard
    for s in (1, -1):
        b += torus(.105, .035, 10, 5, dk, 'Wood').rot(x=90).scale(1.05, 1, .85).at(s * .14, .285, .95)
        b += eye((s * .14, .235, .95), .1, (0, -4), c='#ffd23f', pupil='#4a1a10', size=.34, m='Glow', lid=0, side=s)
        b += tube([(s * .02, .31, 1.03), (s * .14, .37, 1.09), (s * .29, .3, 1.16)], [.035, .05, .02], 6, lt, 'Wood')
        b += tube([(s * .03, .36, .76), (s * .16, .38, .71), (s * .27, .33, .76), (s * .33, .3, .85)], [.05, .05, .035, .01], 6, lt, 'Wood')
    b += tube([(0, .27, 1.0), (0, .39, .87), (0, .37, .8)], [.04, .062, .05], 7, lt, 'Wood')
    b += decal(b, o_grin(.13, .1, .15, 9), (0, .685), dk, 'Wood', lift=.01)
    for row, (z0, yy, n, Lm) in enumerate(((.66, .25, 9, .42), (.62, .3, 6, .3))): # moss beard, thickest in the middle
        for i in range(n):
            u = -1 + 2 * i / (n - 1)
            x, L = u * (.25 - row * .07), Lm * (1 - .55 * abs(u)) * (.8 + .35 * ((i * 5 + row * 3) % 4) / 3)
            b += blade([(x, yy - .04 * u * u, z0 + .04 * abs(u)), (x * 1.18, yy + .06, z0 - L * .45), (x * (1.25 + .1 * (i % 2)) + .02 * (i % 3 - 1), yy + .02, z0 - L)], [.035, .042, 0], .03, ['#7fae3c', '#a6cc52', '#5f8f34'][(i + row) % 3], 'Leaf', up=(u * .7, 1, .2))
    b += ball((.055, .03, .055), 8, 5, dk, 'Wood').at(-.27, .17, .55)
    m.add('Body', b, (0, 0, .36))
    # the crown: big clumps in autumn colours, off-centre, with a hollow nest box
    h = None
    for x, y, z, r, cc, sd in ((-.3, -.02, 1.45, .32, r1, 1), (.26, -.06, 1.42, .29, r2, 2), (.0, .06, 1.68, .33, r1, 3), (.02, -.24, 1.45, .27, dark(r1, .25), 4), (-.12, .2, 1.4, .2, r3, 5), (.3, .12, 1.62, .18, r3, 6)):
        h = clump(r, cc, sd, 9 if r > .25 else 6).at(x, y, z) + h
    h += tube([(.2, -.02, 1.2), (.34, 0, 1.42), (.5, .02, 1.66), (.47, .02, 1.86)], [.07, .05, .035, .01], 6, bk, 'Wood') + tube([(.42, .02, 1.54), (.58, .05, 1.62), (.66, .05, 1.74)], [.03, .024, .006], 5, bk, 'Wood')
    m.add('Head', h, (0, 0, 1.24))
    # right arm: a knotted club. left arm: long twig fingers with leaves
    a = tube([(.28, 0, 1.08), (.52, .04, .98), (.6, .14, .74), (.62, .2, .5)], [.085, .075, .085, .13], 8, bk, 'Wood') + ball((.17, .17, .2), 9, 6, bk, 'Wood').lumpy(.06, 5, 3).at(.62, .22, .42)
    for i in range(5):
        an = math.radians(72 * i)
        a += cone(.045, .11, 5, lt, 'Wood').aim((math.cos(an), math.sin(an), -.2)).at(.62 + .13 * math.cos(an), .22 + .13 * math.sin(an), .42)
    m.add('ArmR', a, (.28, 0, 1.08))
    a = tube([(-.28, 0, 1.08), (-.52, .02, 1.02), (-.64, .12, .82), (-.62, .24, .68)], [.08, .06, .05, .05], 7, bk, 'Wood')
    for dx, dz, L in ((-.14, -.2, 1), (-.03, -.27, 1), (.08, -.22, 1), (-.2, -.02, .9)):
        a += tube([(-.62, .24, .68), (-.62 + dx * .7, .33, .68 + dz * .45), (-.62 + dx, .34, .68 + dz)], [.032, .026, .006], 5, bk, 'Wood')
    a += blade([(-.6, .06, .92), (-.72, .08, .98), (-.82, .1, .94)], [.02, .055, 0], .02, r3, 'Leaf') + blade([(-.45, .02, 1.05), (-.5, .04, 1.17), (-.6, .05, 1.22)], [.02, .055, 0], .02, r2, 'Leaf', up=(0, 1, 0))
    m.add('ArmL', a, (-.28, 0, 1.08))
    g = limb((.17, 0, .42), (.21, .02, .12), .15, .12, 8, bk, 'Wood')
    for an, L in ((-20, .27), (35, .3), (95, .24), (170, .2), (-80, .16)):
        d = Vector((math.sin(math.radians(an)), math.cos(math.radians(an)), 0))
        o = Vector((.21, .02, .13))
        g += tube([o, o + d * L * .55 + Vector((0, 0, -.045)), o + d * L + Vector((0, 0, -.1))], [.075, .05, .015], 6, dark(bk, .15), 'Wood')
    m.both('Leg', g, (.17, 0, .42))
    m.p['LegL'] += tube([(-.25, .24, .06), (-.26, .26, .16), (-.23, .27, .22)], .014, 4, '#9cc24a', 'Leaf') + blade([(-.24, .27, .2), (-.18, .3, .27), (-.12, .3, .26)], [.01, .035, 0], .015, '#b9e05a', 'Leaf') + blade([(-.24, .27, .2), (-.3, .28, .29), (-.37, .28, .29)], [.01, .035, 0], .015, '#b9e05a', 'Leaf')
