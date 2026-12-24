"""Frozen Reach: indigo, crimson, russet and magenta against pale snow."""
from bodies import *

SNOW = '#e4eaff'


def scarf(z, R, c, c2=None, y=0, tail=(.06, -.2, -.1), r=.045, sy=.9, side=1):
    g = torus(R, r, 12, 5, c, 'Leaf').scale(1, sy, 1).at(0, y, z)
    a = Vector((side * R * .75, y - R * sy * .7, z))
    t = Vector(tail)
    for k, (L, w) in enumerate(((1, .06), (.75, .05))): g += blade([a, a + t * .5 * L + Vector((0, 0, .02)), a + t * L + Vector((0, 0, -.04 * k))], [w * .7, w, w * .85], .02, c2 if k and c2 else c, 'Leaf', up=(.3, 0, 1), ends=(0, .1))
    return g


@enemy('frostling', .74, 'hop')
def _(m):
    c, lt, dk, rd = '#3f6fe8', '#9cc4ff', '#2746ad', '#ff4a5a'
    # a cube of old ice, crowned with the crystals it grew overnight. You cannot freeze it; it brought a lolly
    b = box(.46, .4, .4, .045, c, 'Ice').at(0, 0, .09)
    b.map(lambda x, y, z: (x * (1.06 - .16 * (z - .1)), y * (1.06 - .16 * (z - .1)), z + .06 * x))
    b.paint(lambda x, y, z, o: lt if abs(x) > .2 and abs(y) > .17 else (dk if z < .13 else None))
    for x, y, h, r, lx, ly in ((-.02, -.03, .34, .085, 0, 4), (-.14, .02, .22, .065, -24, -4), (.12, -.02, .25, .07, 20, 2), (.05, .1, .14, .05, 10, -18), (-.08, -.12, .18, .055, -12, 22)):
        q = lathe([(r, -.03), (r * 1.05, h * .5), (0, h)], 5, lt, 'Ice', smooth=False)
        q.paint(lambda X, Y, Z, o: '#e8f4ff' if X > r * .1 else None)
        b += q.rot(x=ly, y=lx).at(x, y, .47)
    for s in (1, -1): b += blade([(s * .2, .2, .48), (s * .1, .23, .47), (0, .235, .47)], [.02, .04, .03], .03, SNOW, 'Ice', up=(0, 1, 0)) # snow on the brow
    for x, L in ((-.17, .1), (-.06, .06), (.08, .08), (.18, .12)): b += cone(.024, L, 5, SNOW, 'Ice').rot(x=180).at(x, .215, .475)
    q = box(.46, .4, .4, .045).at(0, 0, .09)
    b += eyes(q, .105, .345, .085, lid=.3, tilt=16, skin=dk, size=.46, sink=.15)
    b += mouth(q, .12, .08, .215, lift=.45, c='#141c4a', blocks=6, tc=SNOW)
    m.add('Body', b, (0, 0, 0))
    arm(m, 1, (.24, .04, .26), (.38, .14, .32), .035, .03, c, (.36, .04, .2), .05, dk, role='Ice', thumb=False, item=tube([(.38, .15, .3), (.385, .155, .44)], .012, 4, '#e8c08a', 'Ice') + plate([(-.055, 0), (.055, 0), (.055, .13), (.035, .17), (-.035, .17), (-.055, .13)], .06, .014, rd, 'Ice', edge='#ff8a5a').at(.385, .155, .42))
    arm(m, -1, (.24, .04, .26), (.33, .12, .16), .035, .03, c, (.34, .02, .2), .05, dk, role='Ice', thumb=False)
    legs(m, .11, .12, .05, .05, dk, foot=(.08, .11, .06), fc=lt, role='Ice', y=.02, footy=.02)


@enemy('snow_hare', .72, 'gallop')
def _(m):
    c, lt, rd = '#8a6fd0', '#f3eaff', '#ff4a5a'
    b = tube([(0, -.3, .3), (0, -.16, .34), (0, .04, .34), (0, .2, .38)], [(.13, .13), (.17, .18), (.13, .13), (.09, .1)], 10, c, 'Fur')
    b.paint(lambda x, y, z, o: lt if z < .27 else None)
    b += ball(.085, 7, 5, lt, 'Fur', smooth=False).lumpy(.04, 9, 2).at(0, -.42, .38)
    b += scarf(.43, .1, rd, '#ffb0a0', y=.21, tail=(.16, -.42, .1), r=.042)
    m.add('Body', b, (0, -.08, .33))
    h = tube([(0, .2, .5), (0, .31, .52), (0, .42, .49), (0, .47, .475)], [(.09, .095), (.115, .11), (.075, .07), (.035, .035)], 10, c, 'Fur')
    h.paint(lambda x, y, z, o: lt if y > .36 or z < .45 else None)
    h += sum((eye((s * .088, .355, .555), .056, (-s * 4, 0), lid=.18, tilt=18, skin='#5a409a', size=.62, side=s, d=(s * .5, 1, .1)) for s in (1, -1)), None)
    h += ball((.024, .02, .018), 6, 4, rd, 'Fur').at(0, .5, .495) + box(.04, .012, .045, 0, '#ffffff', 'Fur').at(0, .475, .41)
    for s in (1, -1): # ears laid back by the speed, black-dipped
        e = tube(spline([(s * .045, .26, .6), (s * .07, .14, .74), (s * .09, -.05, .84), (s * .1, -.22, .83)], 6), [(.03, .03), (.05, .03), (.058, .028), (.05, .024), (.03, .02), (.004, .004)], 6, c, 'Fur')
        e.paint(lambda x, y, z, o: '#2f2360' if y < -.1 else None)
        h += e
    m.add('Head', h, (0, .2, .47))
    # snowshoes, properly laced
    for s, tag in ((1, 'R'), (-1, 'L')):
        g = ball((.07, .13, .12), 8, 6, c, 'Fur').rot(x=-20).at(s * .13, -.18, .27) + limb((s * .15, -.26, .2), (s * .15, -.24, .05), .04, .035, 6, c, 'Fur')
        g += torus(.1, .018, 12, 4, '#a8562e', 'Leaf').scale(.8, 1.75, 1).at(s * .16, -.14, .03) + box(.13, .02, .014, 0, '#a8562e', 'Leaf').at(s * .16, -.08, .026) + box(.13, .02, .014, 0, '#a8562e', 'Leaf').at(s * .16, -.2, .026) + box(.02, .33, .012, 0, '#d98a4a', 'Leaf').at(s * .16, -.14, .03) + ball((.05, .1, .035), 7, 4, lt, 'Fur').at(s * .16, -.13, .055)
        m.add('LegB' + tag, g, (s * .13, -.18, .3))
        g = limb((s * .07, .14, .3), (s * .08, .24, .04), .038, .03, 6, c, 'Fur') + ball((.038, .06, .035), 7, 4, lt, 'Fur').at(s * .08, .27, .035)
        m.add('LegF' + tag, g, (s * .07, .14, .3))


@enemy('frost_owl', .8, 'flap', hover=.6)
def _(m):
    c, lt, dk, am = '#7a3f8f', '#f6e4f2', '#4a2468', '#ffb52e'
    b = soft([((0, 0, .3), (.21, .19, .25), c), ((0, .01, .53), (.23, .19, .17), c)], .05, .085, 'Fur')
    b.paint(lambda x, y, z, o: lt if y > .1 and z < .38 and abs(x) < .15 else None)
    for r in range(3):
        for i in range(4 - r % 2): b += blade([((i - 1.5 + .5 * (r % 2)) * .07, .175 + .01 * r, .37 - .085 * r), ((i - 1.5 + .5 * (r % 2)) * .07, .2 - .01 * r, .31 - .085 * r)], [.034, 0], .014, '#c98ac8', 'Fur', up=(0, 1, 0), ends=(0, 0))
    # a face like a satellite dish
    q = b.copy()
    for s in (1, -1):
        b += lathe([(.155, 0), (.16, .018), (.11, .03), (.03, .012)], 12, lt, 'Fur').rot(x=-90, z=-s * 22).at(s * .095, .155, .56) + torus(.155, .018, 12, 4, dk, 'Fur').rot(x=-90, z=-s * 22).at(s * .095, .165, .56)
        b += eye((s * .092, .165, .565), .088, (-s * 5, 0), c='#fff2c0', iris=am, lid=.3, tilt=14, skin=dk, size=.42, side=s)
        b += blade([(s * .1, .04, .67), (s * .2, .04, .78), (s * .29, .0, .84)], [.06, .06, 0], .035, dk, 'Fur', up=(0, 1, 0), ends=(0, 0))
    b += tube([(0, .19, .53), (0, .26, .49), (0, .245, .42)], [(.03, .03), (.026, .026), (.003, .003)], 6, am, 'Fur')
    # house slippers: nobody hears it coming
    for s in (1, -1): b += limb((s * .09, .02, .1), (s * .09, .04, .06), .03, .028, 5, am, 'Fur') + shoe(.075, .115, .07, '#e8344a', 'Fur', seg=8).at(s * .09, .03, 0) + ball(.032, 6, 4, lt, 'Fur', smooth=False).at(s * .09, .15, .07)
    m.add('Body', b, (0, 0, .36))
    m.both('Wing', featherwing(.34, c, dk, 5, .26, .1, .026, 'Fur', arm=dk).at(.17, -.02, .46), (.17, -.02, .46))
    m.add('Tail', sum((blade([(k * .05, -.15, .2), (k * .09, -.25, .12), (k * .12, -.31, .06)], [.05, .055, .02], .02, dk if k else c, 'Fur', up=(0, 1, 1)) for k in (-1, 0, 1)), None), (0, -.14, .2))


@enemy('yeti_cub', .84, 'waddle')
def _(m):
    f, sk, rd, dk = '#4f49c4', '#c9b8ff', '#ff4a5a', '#37308f'
    b = ball((.24, .2, .22), 11, 7, f, 'Fur').at(0, 0, .34)
    for r, (z, R, L, n) in enumerate(((.24, .2, .14, 9), (.36, .215, .14, 9))):
        for i in range(n):
            a = TAU * (i + .5 * r) / n; d = Vector((math.sin(a), math.cos(a) * .86, 0))
            b += blade([d * R * .9 + Vector((0, 0, z + .06)), d * (R + .035) + Vector((0, 0, z - .03)), d * (R + .05) + Vector((0, 0, z - L + .02))], [.06, .075, 0], .03, dk if i % 2 else f, 'Fur', up=d)
    m.add('Body', b, (0, 0, .2))
    h = ball((.215, .185, .185), 11, 7, f, 'Fur').at(0, .02, .62)
    q = ball((.15, .06, .13), 11, 6, sk, 'Fur').at(0, .165, .605)
    h += q
    h += eyes(q, .062, .64, .056, lid=.2, tilt=-14, skin='#8a78d8', size=.6)
    h += mouth(q, .07, .05, .555, lift=.4, c='#3a1a5a') + cone(.02, .055, 4, '#ffffff', 'Fur').at(.035, .22, .5) + ball((.026, .02, .02), 6, 4, dk, 'Fur').at(0, .225, .6)
    # bobble hat, holes cut for the horns
    h += dome((.205, .19, .17), 12, 4, rd, 'Leaf').at(0, .0, .68) + torus(.2, .036, 13, 5, SNOW, 'Leaf').scale(1, .94, 1).at(0, .0, .69) + ball(.065, 7, 5, SNOW, 'Leaf', smooth=False).lumpy(.03, 14, 1).at(0, 0, .89)
    for s in (1, -1): h += tube([(s * .15, 0, .76), (s * .25, 0, .82), (s * .26, .01, .93)], [.045, .036, .004], 6, '#ffe0a8', 'Leaf')
    m.add('Head', h, (0, 0, .47))
    # arms far too long, mittens on a string, one snowball ready
    arm(m, 1, (.2, .0, .46), (.34, .16, .42), .07, .06, f, (.36, .0, .34), .08, rd, role='Fur', hrole='Leaf', item=ball(.1, 8, 6, SNOW, 'Leaf', smooth=False).lumpy(.03, 9, 4).at(.36, .22, .53))
    arm(m, -1, (.2, .0, .46), (.35, .06, .17), .07, .06, f, (.35, .0, .32), .08, rd, role='Fur', hrole='Leaf')
    legs(m, .11, .2, .08, .075, f, foot=(.11, .16, .09), fc=sk, role='Fur', claw=None)


@enemy('icicle_lancer', .98, 'march')
def _(m):
    c, wh, rd, ice, st = '#26306e', '#f6f2ff', '#e8344a', '#9ad8ff', '#8a86c0'
    # an emperor in every sense but the paperwork
    b = lathe([(0, .07), (.15, .08), (.2, .2), (.19, .4), (.14, .56), (.08, .62)], 12, c, 'Skin', sy=.88)
    b.paint(lambda x, y, z, o: wh if y > .09 else None)
    b += blade([(0, .12, .55), (0, .2, .38), (0, .2, .16)], [.1, .115, .1], .02, rd, 'Leaf', up=(0, 1, 0), ends=(0, .1)) + plate(o_star(.055, .024, 6), .02, 0, '#ffd23a', 'Leaf').at(0, .225, .36)
    b += blade([(0, -.13, .54), (0, -.24, .34), (0, -.27, .12)], [.12, .16, .14], .02, rd, 'Leaf', up=(0, 1, 0), ends=(0, .1)) + torus(.12, .03, 11, 4, '#ffd23a', 'Leaf').at(0, 0, .57)
    b += blade([(0, -.15, .12), (0, -.24, .03)], [.05, .02], .03, c, 'Skin')
    m.add('Body', b, (0, 0, .08))
    h = ball((.135, .13, .135), 11, 7, c).at(0, .02, .7)
    q = h.copy()
    for s in (1, -1): h += ball((.045, .03, .05), 7, 4, '#ffb52e').at(s * .1, .095, .67)
    h += eyes(q, .055, .725, .048, lid=.4, tilt=26, skin=c, size=.48)
    h += tube([(0, .13, .685), (0, .22, .67), (0, .28, .64)], [(.035, .03), (.024, .02), (.004, .004)], 7, '#ff8a24')
    # bucket for a helm, icicle for a plume
    h += cyl(.135, .15, 11, .012, st, 'Metal', r2=.115).at(0, 0, .77) + torus(.14, .016, 12, 4, '#ffd23a', 'Metal').at(0, 0, .78) + tube(spline([(-.13, .0, .82), (-.1, -.12, .74), (0, -.17, .72), (.1, -.12, .74), (.13, 0, .82)], 5), .01, 4, st, 'Metal')
    for i, (x, L) in enumerate(((0, .2), (-.05, .13), (.05, .14))): h += cone(.035, L, 5, ice, 'Ice', smooth=False).at(x, -.01, .915)
    m.add('Head', h, (0, 0, .61))
    ln = lathe([(0, -.42), (.028, -.4), (.03, -.05), (.075, .0), (.075, .04), (.055, .1), (.062, .3), (.04, .5), (.03, .72), (0, .92)], 6, ice, 'Ice', smooth=False)
    ln.paint(lambda x, y, z, o: '#7a4a2e' if z < -.03 else (rd if z < .05 else (SNOW if int(z * 9) % 3 == 0 else None)))
    for s in (1, -1): # flippers
        f = tube([(s * .15, 0, .52), (s * .26, .06, .42), (s * .28, .16, .36)], [(.03, .05), (.03, .06), (.02, .035)], 7, c)
        if s > 0: f += ln.rot(x=-38, y=8).at(.3, .16, .38)
        else: f += plate(o_ellipse(.13, .13, 10), .05, .016, ice, 'Ice').rot(x=0, z=14).at(-.28, .22, .36) + plate(o_star(.09, .035, 6), .03, .0, wh, 'Ice').rot(z=14).at(-.284, .245, .36)
        m.add('ArmR' if s > 0 else 'ArmL', f, (s * .15, 0, .52))
    legs(m, .085, .1, .04, .04, '#ff8a24', foot=(.08, .13, .05), fc='#ff8a24')


@enemy('glacial_snail', .95, 'crawl')
def _(m):
    c, bl, i1, i2, i3 = '#d9583a', '#ffc08a', '#4f7fe8', '#8fc0ff', '#2f4fb8'
    b = tube(spline([(0, -.52, .04), (0, -.3, .1), (0, .1, .12), (0, .34, .14), (0, .44, .26)], 8), [(.03, .03), (.15, .09), (.2, .12), (.17, .13), (.12, .11)], 11, c)
    b.map(lambda x, y, z: (x, y, max(z, .0)))
    b.paint(lambda x, y, z, o: bl if z < .05 else None)
    # it does not carry a house, it carries a glacier
    import random
    rnd = random.Random(6)
    def crag(r, h, x, y, z, lean, cc):
        g = lathe([(r, 0), (r * .96, h * .35), (r * .55, h * .78), (0, h)], 6, cc, 'Ice', smooth=False)
        g.map(lambda X, Y, Z: (X + rnd.uniform(-.12, .12) * r, Y + rnd.uniform(-.12, .12) * r, Z * (1 + rnd.uniform(-.06, .06))))
        g.paint(lambda X, Y, Z, o: SNOW if Z > h * .8 else (mix(cc, i2, .4) if X > r * .2 else None))
        return g.rot(x=lean[0], y=lean[1], z=rnd.uniform(0, 60)).at(x, y, z)
    b += crag(.29, .66, 0, -.12, .16, (4, 0), i1) + crag(.2, .5, -.2, -.02, .14, (6, -16), i3) + crag(.2, .46, .2, -.14, .14, (0, 18), i1) + crag(.18, .4, .02, .12, .16, (-24, 4), i2) + crag(.18, .42, -.05, -.34, .12, (24, -6), i3) + crag(.13, .3, .18, .08, .15, (-14, 24), i2)
    b += ball((.32, .34, .09), 11, 4, SNOW, 'Ice').lumpy(.05, 5, 2).at(0, -.1, .19)
    b += cyl(.01, .2, 5, 0, '#7a4a2e', 'Leaf').at(0, -.13, .8) + plate([(0, 0), (.14, .04), (0, .09)], .012, 0, '#ff4a5a', 'Leaf').at(0, -.13, .9) # someone claimed the summit
    m.add('Body', b, (0, -.05, .05))
    h = tube([(0, .36, .16), (0, .46, .3), (0, .5, .4)], [(.12, .1), (.115, .1), (.12, .11)], 10, c)
    q = h.copy()
    h += mouth(q, .06, .02, .33, lift=.8)
    for s in (1, -1):
        h += tube([(s * .06, .48, .44), (s * .1, .5, .56), (s * .11, .5, .62)], [.03, .024, .03], 6, c) + eye((s * .11, .5, .65), .062, lid=.5, tilt=-10, skin='#a83a2a', size=.5, side=s)
        h += tube([(s * .04, .58, .3), (s * .06, .66, .27)], [.018, .012], 5, bl)
    h += scarf(.27, .115, '#6a3fc0', '#ffd23a', y=.42, tail=(.12, -.06, -.16), r=.034)
    m.add('Head', h, (0, .4, .24))


@enemy('aurora_wisp', .95, 'hover', hover=.3)
def _(m):
    # a drowsy star of frost with the northern lights streaming off it
    core = ball((.15, .13, .16), 12, 8, '#fff4ff', 'Skin').at(0, .04, .5)
    core.paint(lambda x, y, z, o: '#d9b8ff' if z < .42 else None)
    b = core.copy()
    for s in (1, -1):
        b += tube(spline([(s * .035, .172, .53), (s * .065, .172, .505), (s * .1, .15, .53)], 4), [.008, .013, .013, .008], 4, '#4a2a8f') # eyes shut
        b += ball((.03, .014, .02), 6, 4, '#ff8fc8').at(s * .095, .148, .475)
    b += tube(spline([(-.03, .172, .465), (0, .176, .45), (.03, .172, .465)], 4), .008, 4, '#4a2a8f')
    b += plate(o_star(.055, .02, 4), .025, .006, '#ffe07a', 'Glow').at(0, .15, .615)
    m.add('Body', b, (0, 0, .5))
    pal = ['#ff3f9a', '#c24aff', '#5a5aff', '#1fc7a8', '#7fe03a']
    def ribbon(a0, turn, z0, z1, r0, r1, w, cols, n=11):
        """A flat streamer winding outwards and up, colour running along it."""
        v, f, c = [], [], []
        for i in range(n):
            u = i / (n - 1); a = math.radians(a0 + turn * u)
            r = r0 + (r1 - r0) * math.sin(u * math.pi * .62) / math.sin(math.pi * .62); z = z0 + (z1 - z0) * u
            ww = w * math.sin(math.pi * (.08 + .92 * (1 - u))) ** .7 * (1 if i else .3)
            p = Vector((r * math.sin(a), r * math.cos(a), z + .035 * math.sin(u * 9)))
            t = Vector((-.25 * math.sin(a), -.25 * math.cos(a), 1)).normalized() * ww
            o = Vector((math.sin(a), math.cos(a), 0)) * .012
            v += [tuple(p - t + o), tuple(p + o * 1.8), tuple(p + t + o), tuple(p - t - o), tuple(p - o * .2), tuple(p + t - o)]
        for i in range(n - 1):
            q = rgb(cols[min(len(cols) - 1, int(i / (n - 1) * len(cols)))])
            k, l = i * 6, i * 6 + 6
            for a_, b_, cc in ((0, 1, q), (1, 2, lite(q, .28))): f.append((k + a_, l + a_, l + b_, k + b_)); c.append(cc)
            for a_, b_ in ((3, 4), (4, 5)): f.append((k + b_, l + b_, l + a_, k + a_)); c.append(dark(q, .25))
        g = G(v, f, '#ffffff', 'Glow'); g.c = c
        return g
    r = None
    for k in range(3): r = ribbon(120 * k + 95, 165, .05 + .03 * k, .72 + .1 * k, .08, .38, .08, pal[k:] + pal[:k]) + r
    m.add('Rotor', r, (0, 0, .4), 'Body')
    t = None
    for k in range(3): t = ribbon(120 * k + 80, 90, .5, .98 - .06 * k, .06, .2, .05, pal[::-1][k:], 7) + t
    t += sum((ball(.024, 4, 2, '#fff4c0', 'Glow', smooth=False).scale(1, 1, 1.5).at(.4 * math.sin(a), .4 * math.cos(a), z) for a, z in ((.5, .3), (2.4, .62), (4.1, .44), (5.4, .75))), None)
    m.add('Tail', t, (0, 0, .5), 'Body')


@enemy('woolly_mammoth', 1.24, 'stomp')
def _(m):
    f, dk, lt, tu, rd = '#a34a2e', '#6e2a28', '#d9804a', '#fff0d0', '#3f3fa8'
    b = soft([((0, -.3, .74), (.34, .36, .34), f), ((0, .12, .9), (.33, .34, .36), f)], .08, .13, 'Fur')
    for r, (z, L, n, k) in enumerate(((.5, .3, 15, 1.0), (.68, .26, 13, 1.03))): # the fringe of wool
        for i in range(n):
            a = TAU * (i + .5 * r) / n
            x, y = .34 * math.sin(a) * k, -.09 + .54 * math.cos(a) * k
            d = Vector((math.sin(a), math.cos(a), 0))
            b += blade([(x * .94, y * .97, z + .1), (x * 1.05, y * 1.03, z - L * .4), (x * 1.02, y * 1.01, z - L)], [.085, .1, 0], .05, [f, dk, lt][(i + r) % 3], 'Fur', up=d)
    # grandmother's blanket
    bl = soft([((0, -.3, .74), (.36, .2, .36), rd), ((0, -.1, .8), (.36, .14, .36), rd)], .06, .13, 'Leaf')
    bl.paint(lambda x, y, z, o: '#ffd23a' if abs(abs(y + .2) - .22) < .06 else ('#ff5a6a' if int((z + 1) * 9) % 2 else None))
    keep = [i for i, q in enumerate(bl.f) if bl.v[list(q)].mean(0)[2] > .72]
    bl.f, bl.c, bl.m, bl.s = [[l[i] for i in keep] for l in (bl.f, bl.c, bl.m, bl.s)]
    b += bl
    m.add('Body', b, (0, -.1, .7))
    h = soft([((0, .5, 1.0), (.25, .22, .25), f), ((0, .45, 1.16), (.17, .17, .14), f)], .06, .1, 'Fur')
    for i in range(7):
        u = i - 3; h += blade([(u * .035, .5, 1.27), (u * .06, .6, 1.24), (u * .075, .68, 1.12 + .02 * abs(u))], [.035, .045, 0], .035, dk if i % 2 else lt, 'Fur', up=(0, 1, .6))
    h += tube(spline([(0, .68, .96), (0, .82, .8), (0, .86, .56), (0, .82, .32), (0, .92, .2), (0, 1.0, .28)], 9), [.12, .105, .09, .078, .068, .062, .055, .05, .045], 9, f, 'Fur')
    for k, (y, z) in enumerate(((.845, .7), (.86, .56), (.845, .43))): h += torus(.092 - .01 * k, .014, 10, 4, dk, 'Fur').at(0, y, z)
    for s in (1, -1):
        h += tube(spline([(s * .13, .64, .82), (s * .24, .78, .56), (s * .34, 1.0, .46), (s * .3, 1.2, .6), (s * .16, 1.26, .8)], 9), [.075, .075, .07, .066, .06, .052, .042, .03, .004], 8, tu, 'Bone')
        h += torus(.078, .02, 9, 4, '#ffd23a', 'Leaf').aim((s * .3, .35, -.8)).at(s * .19, .7, .67)
        h += eye((s * .13, .675, 1.06), .062, lid=.42, tilt=18, skin=dk, size=.5, side=s)
        e = blade([(s * .2, .42, 1.08), (s * .38, .36, 1.04), (s * .46, .32, .9)], [.1, .16, .06], .04, f, 'Fur', up=(0, 1, 0)) + blade([(s * .24, .45, 1.06), (s * .37, .4, 1.02), (s * .43, .36, .92)], [.06, .1, .03], .03, '#ff9a8a', 'Fur', up=(0, 1, 0))
        h += e
    # plough strapped over the brow
    h += plate([(-.2, -.1), (.2, -.1), (.24, .08), (0, .16), (-.24, .08)], .05, .016, '#6a78c8', 'Leaf').rot(x=-20).at(0, .7, 1.16) + ball(.03, 6, 4, '#ffd23a', 'Leaf').at(-.14, .72, 1.17) + ball(.03, 6, 4, '#ffd23a', 'Leaf').at(.14, .72, 1.17)
    m.add('Head', h, (0, .38, 1.0))
    m.add('Tail', tube([(0, -.64, .86), (0, -.74, .74), (0, -.76, .56)], [.04, .03, .05], 6, dk, 'Fur'), (0, -.62, .86))
    quadlegs(m, .19, .24, .58, .19, -.4, .56, .13, .125, f, (.14, .16, .1), dk, 'Fur', claw=tu, bend=.02, seg=8, rb=.13)


@enemy('frost_wyrm', 1.9, 'slither')
def _(m):
    c, c2, bl, ice, mg = '#4a3fc0', '#33288f', '#c8b0ff', '#a8e0ff', '#ff4f9a'
    h = tube([(0, .1, 1.46), (0, .24, 1.5), (0, .44, 1.47), (0, .64, 1.41), (0, .72, 1.39)], [(.13, .13), (.18, .16), (.14, .1), (.1, .065), (.05, .03)], 9, c, p=2.2)
    h += tube([(0, .16, 1.38), (0, .38, 1.29), (0, .58, 1.26), (0, .66, 1.27)], [(.12, .06), (.12, .045), (.075, .035), (.03, .02)], 8, c2) + tube([(0, .2, 1.4), (0, .42, 1.36), (0, .6, 1.33)], [(.12, .07), (.11, .06), (.05, .04)], 7, '#ff8fc4')
    for i in range(4):
        for s in (1, -1): h += cone(.018, .1 if i == 3 else .06, 5, ice, 'Ice').rot(x=180).at(s * (.118 - .018 * i), .38 + .085 * i, 1.4 - .008 * i)
    for s in (1, -1):
        h += eye((s * .115, .36, 1.575), .066, c='#fff04a', slit=.4, lid=.38, tilt=30, skin=c2, size=.42, side=s)
        # antlers of ice
        h += tube(spline([(s * .09, .18, 1.62), (s * .2, .04, 1.78), (s * .36, .0, 1.86), (s * .42, .02, 2.08)], 6), [.045, .04, .036, .03, .022, .003], 5, ice, 'Ice', smooth=False)
        h += cone(.028, .2, 5, ice, 'Ice', smooth=False).aim((s * .1, .3, 1)).at(s * .24, .02, 1.79) + cone(.026, .18, 5, ice, 'Ice', smooth=False).aim((s * .8, .2, .5)).at(s * .37, .0, 1.88) + cone(.024, .16, 5, ice, 'Ice', smooth=False).aim((s * -.3, .5, .8)).at(s * .4, .0, 1.94)
        for k, (a, L) in enumerate(((-28, .3), (8, .36), (42, .3))): # jaw frill
            d = Vector((s * math.cos(math.radians(a)), -.45, math.sin(math.radians(a)))); o = Vector((s * .15, .16, 1.46))
            h += blade([o, o + d * L * .5, o + d * L], [.04, .08, 0], .025, mg if k % 2 else '#ff8fc4', up=(0, 1, .2))
    # breath you can see
    h += blade([(0, .72, 1.33), (0, .84, 1.28), (0, 1.0, 1.26)], [.03, .07, 0], .04, '#eafcff', 'Ice') + blade([(.02, .72, 1.33), (.1, .83, 1.36), (.18, .95, 1.42)], [.02, .045, 0], .03, ice, 'Ice') + blade([(-.02, .72, 1.33), (-.1, .82, 1.24), (-.17, .9, 1.16)], [.02, .045, 0], .03, ice, 'Ice')
    m.add('Head', h, (0, .12, 1.46), '')
    # reared up out of one wide coil
    path = [(0, .14, 1.42), (0, -.02, 1.26), (0, -.08, 1.02), (0, .04, .78), (0, .14, .56), (.02, .1, .3), (.18, -.02, .15), (.42, -.2, .14), (.38, -.52, .14), (.04, -.66, .14), (-.3, -.52, .13), (-.44, -.2, .12), (-.4, .08, .1), (-.26, .26, .08)]
    def deco(i, p, d, r):
        if i < 6: back = Vector((0, -1, 0)) - d * d.dot(Vector((0, -1, 0)))
        else: back = Vector((0, 0, 1)) - d * d.z
        back.normalize()
        g = None
        for k, L in ((.35, 1.5), (-.6, 1.15)): g = lathe([(r * .32, 0), (r * .3, r * L * .5), (0, r * L)], 4, ice, 'Ice', smooth=False).aim(back - d * .45).at(*(p + d * r * k + back * r * .8)) + g
        return g
    serpent(m, path, lambda u: .17 + .05 * math.sin(math.pi * min(1, u * 1.6)) - .13 * max(0, u - .55) / .45, 11, lambda i: c if i % 2 else c2, bl, 9, deco=deco, per=2)
    # wings frozen half open; little use now but he will not be told
    w = batwing(.8, .56, '#7d8cff', ice, 3, rise=.36, t=.02, role='Ice', brole='Ice', br=.028).rot(z=-14, y=-14)
    m.both('Wing', w.at(.16, -.06, .98), (.16, -.06, .98), 'Seg3')
