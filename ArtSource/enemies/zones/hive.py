"""The Hive: indigo and teal shells, magenta and lime accents, against amber wax."""
from bodies import *


def feelers(p, tip, mid, c, r=.012, knob=None, m='Shell'):
    g = None
    for s in (1, -1):
        q = lambda v: (v[0] * s, v[1], v[2])
        g = tube(spline([q(p), q(mid), q(tip)], 4), [r, r * .9, r * .8, r * .6], 4, c, m) + g
        if knob: g += ball(r * 2.4, 6, 4, knob, m).at(*q(tip))
    return g


@enemy('worker_ant', .56, 'scuttle')
def _(m):
    c, dk, gem = '#4a4fb0', '#2b2a66', '#5affc8'
    b = ball((.09, .11, .08), 9, 6, c, 'Shell').at(0, .02, .19) + ball((.13, .19, .13), 10, 7, c, 'Shell').rot(x=-14).at(0, -.24, .22)
    b += torus(.115, .016, 10, 4, '#ffd98a', 'Shell').rot(x=76).at(0, -.24, .22) + torus(.085, .014, 10, 4, '#ffd98a', 'Shell').rot(x=76).at(0, -.35, .2)
    # a chip of somebody's gem, on its way home
    b += lathe([(0, 0), (.1, .1), (.12, .2), (.07, .27)], 6, gem, 'Glow', smooth=False).rot(x=24, y=18).at(.0, -.12, .37)
    for s in (1, -1): b += tube([(s * .06, .06, .24), (s * .15, .02, .34), (s * .08, -.08, .43)], [.02, .018, .014], 5, dk, 'Shell')
    m.add('Body', b, (0, 0, .18))
    h = ball((.125, .11, .105), 10, 7, c, 'Shell').at(0, .2, .24)
    h += sum((eye((s * .07, .275, .265), .055, lid=.22, tilt=14, skin=dk, size=.6, side=s, seg=8) for s in (1, -1)), None)
    for s in (1, -1): h += tube([(s * .05, .28, .18), (s * .07, .36, .16), (s * .015, .41, .16)], [.024, .02, .004], 5, '#ff7fae', 'Shell')
    h += feelers((.05, .24, .33), (.12, .44, .42), (.09, .3, .44), dk)
    m.add('Head', h, (0, .1, .22))
    buglegs(m, dk, .18, .06, .2, (.08, .0, -.06), (.2, -.02, -.24), .018, .1)


@enemy('buzz_fly', .56, 'flap', hover=.6)
def _(m):
    c, ey, lm = '#2f8f86', '#ff3f8a', '#c8ff4a'
    b = ball((.11, .14, .11), 9, 6, c, 'Shell').at(0, -.02, .28) + ball((.12, .17, .12), 10, 7, '#26406e', 'Shell').rot(x=22).at(0, -.2, .22)
    b += torus(.112, .014, 10, 4, lm, 'Shell').rot(x=112).at(0, -.2, .22)
    for i in range(5): b += blade([((i - 2) * .035, -.02, .37), ((i - 2) * .05, -.05, .43), ((i - 2) * .06, -.08, .46)], [.012, .012, 0], .01, '#1a2a4a', 'Shell')
    for s in (1, -1):
        for y in (.04, -.04, -.12): b += tube([(s * .07, y, .2), (s * .14, y + .02, .13), (s * .11, y - .02, .02)], [.014, .013, .006], 4, '#1a2a4a', 'Shell')
    m.add('Body', b, (0, 0, .28))
    h = ball((.08, .08, .09), 8, 6, c, 'Shell').at(0, .13, .29)
    for s in (1, -1): # all eye
        e = ball((.13, .12, .145), 10, 7, ey, 'Shell', smooth=False).at(s * .1, .16, .33)
        e.paint(lambda x, y, z, o: '#ff8fbf' if (z > .4) else (mix(ey, '#7a1a6a', .5) if z < .27 else None))
        h += e + ball((.035, .02, .04), 7, 4, '#2a0d24', 'Eye').at(s * .085, .275, .335 + s * .015) + ball(.012, 5, 3, '#ffffff', 'Eye').at(s * .085 - .012, .293, .352 + s * .015)
    h += tube([(0, .19, .23), (0, .25, .16), (0, .27, .09)], [.028, .022, .02], 6, '#26406e', 'Shell') + cyl(.04, .02, 8, .006, lm, 'Shell').at(0, .27, .065)
    h += feelers((.03, .2, .42), (.08, .28, .52), (.04, .22, .5), '#1a2a4a', .009)
    m.add('Head', h, (0, .06, .29))
    w = bugwing(.4, .11, '#dff5ff', '#8fb8d8') .rot(y=-28, z=-22)
    m.both('Wing', w.at(.06, -.02, .37), (.06, -.02, .37))


@enemy('stag_beetle', .7, 'scuttle')
def _(m):
    c, dk, lt = '#6a2f8f', '#3a1f5a', '#ffd98a'
    b = ball((.33, .36, .15), 12, 6, dk, 'Shell').at(0, -.12, .24)
    q = dome((.33, .38, .32), 14, 5, c, 'Shell', p=2.5).at(0, -.13, .24)
    q.paint(lambda x, y, z, o: dk if abs(x) < .03 else (lite(c, .2) if z > .5 else None))
    b += q
    # riveted plates: it is mostly door
    b += torus(.33, .035, 16, 4, lt, 'Shell').scale(1, 1.15, 1).at(0, -.13, .25)
    b += dome((.29, .15, .25), 12, 4, mix(c, '#3f6ad0', .5), 'Shell', p=2.5).rot(x=-24).at(0, .2, .23)
    for s in (1, -1):
        for y, z in ((.04, .5), (-.16, .54), (-.34, .46)): b += ball((.03, .03, .025), 6, 4, lt, 'Shell').at(s * .15, y, z + .005)
    m.add('Body', b, (0, 0, .24))
    h = ball((.2, .14, .13), 10, 6, dk, 'Shell', p=2.4).at(0, .39, .24)
    h += sum((eye((s * .085, .5, .285), .075, lid=.3, tilt=24, skin=c, size=.48, side=s, seg=9, c='#e8ff9a') for s in (1, -1)), None)
    h += tube([(-.08, .52, .17), (0, .54, .185), (.08, .52, .17)], .018, 5, lt, 'Shell')
    for s in (1, -1): # antlers
        h += tube(spline([(s * .16, .4, .29), (s * .32, .5, .44), (s * .34, .6, .64), (s * .17, .68, .84)], 7), [.055, .06, .055, .05, .045, .032, .008], 7, c, 'Shell')
        for p, d in (((.335, .56, .54), (-.12, .06, .06)), ((.33, .6, .66), (.1, .04, .1)), ((.26, .65, .76), (-.12, .04, .0))): h += cone(.032, .13, 5, lt, 'Shell').aim((s * d[0], d[1], d[2])).at(s * p[0], p[1], p[2])
    m.add('Head', h, (0, .3, .25))
    buglegs(m, dk, .22, .24, .24, (.2, -.08, -.32), (.34, -.08, -.5), .042, .1)


@enemy('glow_moth', .82, 'flap', hover=.55)
def _(m):
    f, w1, w2, gl = '#fff1dc', '#5a49c2', '#ff8fc0', '#d8ff5a'
    b = ball((.115, .12, .13), 10, 6, f, 'Fur').at(0, 0, .5)
    for i in range(10): # a fur collar
        a = TAU * i / 10; d = Vector((math.sin(a), math.cos(a), 0))
        b += blade([d * .06 + Vector((0, 0, .57)), d * .14 + Vector((0, 0, .55)), d * .19 + Vector((0, 0, .47))], [.045, .055, 0], .04, f if i % 2 else '#f2cfe0', 'Fur', up=d)
    # the lamp it heals by
    b += lathe([(0, .06), (.075, .1), (.11, .19), (.105, .29), (.07, .37)], 10, gl, 'Glow')
    for z, r in ((.15, .1), (.245, .115), (.335, .09)): b += torus(r, .016, 10, 4, w1, 'Fur').at(0, 0, z)
    for s in (1, -1): b += tube([(s * .08, .06, .46), (s * .14, .14, .4), (s * .1, .17, .32)], [.016, .014, .01], 4, w1, 'Fur')
    m.add('Body', b, (0, 0, .5))
    h = ball((.12, .11, .105), 10, 6, f, 'Fur').at(0, .04, .67)
    h += sum((eye((s * .062, .115, .68), .056, lid=.25, tilt=-16, skin='#e8a8c8', size=.68, side=s, seg=8, pupil='#1f1a4a') for s in (1, -1)), None)
    for s in (1, -1):
        h += tube([(s * .05, .05, .75), (s * .12, .07, .85), (s * .21, .07, .9)], [.011, .009, .005], 4, w1, 'Fur')
        for k in range(4): h += blade([(s * (.075 + .038 * k), .06, .79 + .03 * k), (s * (.04 + .045 * k), .06, .85 + .035 * k)], [.012, .002], .01, w1, 'Fur', up=(0, 1, 0)) + blade([(s * (.075 + .038 * k), .06, .79 + .03 * k), (s * (.13 + .038 * k), .06, .77 + .035 * k)], [.012, .002], .01, w1, 'Fur', up=(0, 1, 0))
    m.add('Head', h, (0, .02, .6))
    up_ = [(0, 0), (.14, .2), (.36, .3), (.46, .24), (.44, .1), (.36, -.02), (.2, -.06), (0, -.05)]
    lo_ = [(0, -.02), (.2, -.05), (.32, -.1), (.33, -.24), (.24, -.3), (.2, -.42), (.13, -.27), (.05, -.16)]
    w = plate(up_, .026, .008, w1, 'Fur') + plate(lo_, .022, .007, mix(w1, w2, .45), 'Fur').at(0, -.015, 0)
    for o, cc, y in ((o_ellipse(.095, .085, 9), f, .017), (o_ellipse(.062, .055, 8), w2, .021), (o_ellipse(.03, .03, 7), '#1f1a4a', .025)): w += plate(moved(o, .3, .13), .02, 0, cc, 'Fur').at(0, y - .003, 0)
    w += plate(moved(o_ellipse(.05, .05, 8), .23, -.17), .02, 0, w2, 'Fur').at(0, .002, 0)
    for x, z in ((.44, .2), (.43, .09)): w += ball((.024, .02, .024), 5, 4, gl, 'Glow').at(x, 0, z)
    m.both('Wing', w.rot(z=-16).at(.07, -.05, .52), (.07, -.05, .52))


@enemy('spitter_mantis', 1.0, 'march')
def _(m):
    c, lt, dk, goo = '#ff6fa8', '#ffd3e6', '#a8307a', '#b6f03a'      # an orchid mantis: pretty until it spits
    b = tube([(0, -.46, .3), (0, -.3, .3), (0, -.12, .32), (0, .0, .38)], [(.03, .03), (.11, .1), (.1, .09), (.05, .05)], 9, lt, 'Shell')
    for s in (1, -1): b += blade([(s * .03, -.02, .4), (s * .08, -.24, .43), (s * .1, -.46, .4), (s * .08, -.6, .34)], [.03, .08, .085, 0], .02, c, 'Shell', up=(s * .4, 0, 1))
    b += tube([(0, -.03, .34), (0, .06, .5), (0, .07, .68), (0, .05, .8)], [.055, .05, .055, .045], 8, c, 'Shell')
    for s in (1, -1): b += blade([(s * .03, .04, .52), (s * .13, .0, .62), (s * .1, .02, .76)], [.03, .07, 0], .018, lt, 'Shell', up=(0, 1, 0))
    m.add('Body', b, (0, -.05, .34))
    h = tube([(0, .03, .84), (0, .1, .845), (0, .2, .8)], [(.1, .07), (.12, .075), (.03, .03)], 9, c, 'Shell', ends=(.5, .6))
    for s in (1, -1):
        h += eye((s * .125, .09, .89), .07, (-s * 8, 0), c='#fff3b8', lid=.34, tilt=28, skin=dk, size=.4, side=s)
        h += ball((.07, .07, .065), 8, 6, mix(goo, c, .25), 'Shell').at(s * .075, .13, .785) # cheeks full
    h += tube([(0, .21, .8), (.005, .235, .72), (0, .235, .67)], [.03, .018, .026], 6, goo, 'Glow') + ball((.02, .02, .028), 6, 4, goo, 'Glow').at(.0, .235, .6)
    h += feelers((.04, .06, .92), (.2, -.12, 1.0), (.09, .0, 1.04), dk, .009)
    m.add('Head', h, (0, .05, .8))
    # folded scythes
    a = tube([(.05, .08, .7), (.16, .14, .56), (.2, .2, .5)], [.034, .04, .034], 6, c, 'Shell') + blade([(.2, .19, .48), (.21, .27, .64), (.2, .33, .8)], [.035, .055, .03], .035, lt, 'Shell', up=(1, 0, 0), ends=(.3, .3))
    a += blade([(.2, .33, .82), (.2, .44, .72), (.2, .47, .52), (.19, .4, .38)], [.03, .042, .032, 0], .025, dk, 'Shell', up=(1, 0, 0))
    for k in range(4): a += cone(.012, .05, 4, dk, 'Shell').rot(x=-70).at(.205, .235 + .025 * k, .55 + .065 * k)
    m.both('Arm', a, (.05, .08, .7))
    for name, sg in (('LegR', 1), ('LegL', -1)): # four walking legs, crossed pairs
        g = None
        for s, y0, y1 in ((sg, .0, .2), (-sg, -.14, -.34)): g = tube([(s * .05, y0, .33), (s * .2, (y0 + y1) / 2, .42), (s * .27, y1, 0)], [.034, .036, .012], 5, c, 'Shell', (0, .4)) + blade([(s * .1, (y0 * .7 + y1 * .3), .36), (s * .17, (y0 + y1) / 2, .36), (s * .21, (y0 + y1) / 2, .4)], [.0, .055, 0], .014, lt, 'Shell', up=(0, 1, .3)) + g
        m.add(name, g, (0, -.05, .33))


@enemy('bombardier_bug', .8, 'scuttle')
def _(m):
    c, dk, rd, lm = '#2f7f9a', '#1f2f5a', '#e8344a', '#d8ff5a'
    # the abdomen is the ordnance, carried cocked over the shoulder
    b = ball((.14, .17, .11), 10, 6, dk, 'Shell').at(0, .06, .2)
    ab = lathe([(0, 0), (.13, .03), (.22, .14), (.245, .27), (.2, .41), (.11, .5), (.085, .54), (.085, .58), (.06, .58)], 14, rd, 'Shell')
    ab.paint(lambda x, y, z, o: '#3a1028' if (.1 < z < .17 or .26 < z < .33 or .42 < z < .47) else ('#ffb52e' if z > .5 else None))
    for i in range(5): # hatchlings pressing at the shell
        a = math.radians(72 * i + 20); z = .215 if i % 2 else .37
        ab += ball((.05, .05, .05), 7, 5, lm, 'Glow').at(.215 * math.sin(a) * (1 if z < .3 else .85), .215 * math.cos(a) * (1 if z < .3 else .85), z)
    ab += tube([(0, 0, .56), (.02, .01, .66), (.07, .02, .7), (.12, 0, .68)], [.016, .015, .013, .01], 5, '#fff1dc', 'Shell') + ball(.035, 6, 4, '#ffe45a', 'Glow', smooth=False).at(.13, 0, .68)
    b += ab.rot(x=-28).at(0, -.2, .17)
    m.add('Body', b, (0, 0, .2))
    h = ball((.14, .12, .11), 10, 6, c, 'Shell').at(0, .3, .2)
    h += torus(.085, .02, 9, 4, dk, 'Shell').rot(x=80).scale(1.5, 1, 1).at(0, .385, .24) # welding goggles
    h += sum((eye((s * .062, .365, .24), .06, lid=.3, tilt=-10, skin=dk, size=.42, side=s, seg=8) for s in (1, -1)), None)
    h += mouth(ball((.14, .12, .11), 10, 6).at(0, .3, .2), .06, .03, .155, lift=.5, blocks=4, m='Skin')
    h += feelers((.06, .3, .3), (.2, .42, .4), (.12, .32, .42), dk, .012, rd)
    m.add('Head', h, (0, .2, .2))
    buglegs(m, dk, .19, .1, .24, (.14, .02, -.08), (.26, .0, -.3), .026, .1)


@enemy('royal_centipede', .92, 'slither')
def _(m):
    c, c2, gold, cr = '#8a2fa8', '#5a2490', '#ffd04a', '#fff1dc'
    h = ball((.16, .15, .13), 11, 7, c, 'Shell').at(0, .26, .56)
    h += eyes(h, .075, .605, .064, lid=.42, tilt=18, skin=c2, size=.46, iris='#ff5f8a')
    for s in (1, -1):
        h += tube([(s * .08, .36, .5), (s * .13, .44, .46), (s * .04, .5, .42)], [.034, .028, .004], 5, gold, 'Shell')
        h += tube(spline([(s * .06, .28, .67), (s * .16, .34, .84), (s * .3, .3, .86), (s * .34, .22, .78)], 5), [.014, .013, .012, .01, .008], 4, c2, 'Shell') + ball(.022, 6, 4, gold, 'Shell').at(s * .34, .22, .775)
    for i in range(7): # crown grown, not worn
        a = math.radians(-105 + 210 * i / 6)
        d = Vector((math.sin(a), -.25, math.cos(a)))
        h += blade([Vector((0, .2, .58)) + d * .1, Vector((0, .17, .58)) + d * .22, Vector((0, .13, .58)) + d * (.33 + .05 * (i % 2 == 0))], [.05, .05, 0], .025, gold if i % 2 == 0 else '#ff5f8a', 'Shell', up=(0, 1, 0))
    m.add('Head', h, (0, .2, .56), '')
    path = [(0, .2, .53), (0, .16, .36), (.02, .06, .17), (.1, -.1, .13), (.12, -.26, .13), (-.04, -.42, .13), (-.16, -.58, .13), (-.05, -.74, .12), (.1, -.86, .11)]
    def deco(i, p, d, r):
        up_ = Vector((0, 0, 1)) - d * d.z; up_.normalize()
        sd = d.cross(up_).normalized()
        g = None
        for s in (1, -1):
            a = p + sd * s * r * .8 - up_ * r * .3
            if p.z < .2: g = tube([a, a + sd * s * .09 + Vector((0, 0, .06)), Vector((p.x, p.y, 0)) + sd * s * (r + .15)], [.018, .02, .006], 4, gold, 'Shell', (0, .4)) + g
            else: g = tube([a, a + sd * s * .08 + d * .02, a + sd * s * .1 + Vector((0, .07, -.02))], [.017, .016, .005], 4, gold, 'Shell', (0, .4)) + g
        return g + ball((r * .45, r * .45, r * .3), 6, 4, gold, 'Shell').aim(up_).at(*(p + up_ * r * 1.02))
    serpent(m, path, lambda u: .125 - .05 * u, 9, lambda i: c if i % 2 else c2, cr, 9, role='Shell', deco=deco, per=2)


@enemy('hive_guard', 1.28, 'march')
def _(m):
    c, dk, lm, wax = '#2f4fa8', '#1f2458', '#c8ff4a', '#ff8a3a'
    b = tube([(0, .02, .42), (0, -.14, .45), (0, -.36, .4), (0, -.56, .3), (0, -.68, .2)], [(.08, .08), (.12, .12), (.19, .18), (.13, .12), (.03, .03)], 11, c, 'Shell', ends=(.5, .6))
    b.paint(lambda x, y, z, o: lm if int((y + 2) * 9) % 2 and y < -.2 else None)
    b += cone(.035, .22, 6, '#fff1dc', 'Shell').rot(x=128).at(0, -.67, .21)
    b += tube([(0, .02, .4), (0, .06, .56), (0, .04, .76), (0, .02, .88)], [(.1, .09), (.12, .1), (.21, .15), (.09, .08)], 10, c, 'Shell')
    b += lathe([(.12, .6), (.215, .7), (.235, .8), (.16, .88)], 12, dk, 'Shell', sy=.78, caps=False)
    for s in (1, -1):
        b += dome((.13, .13, .11), 9, 3, lm, 'Shell').rot(y=s * 32).at(s * .24, .02, .8)
        b += bugwing(.42, .1, '#cfe8ff', '#8fa8d8').rot(y=-52, z=130 if s > 0 else 50).scale(1, 1, 1).at(s * .07, -.1, .82) if s > 0 else bugwing(.42, .1, '#cfe8ff', '#8fa8d8').rot(y=-52, z=130).at(.07, -.1, .82).mirror()
    m.add('Body', b, (0, 0, .42))
    h = tube([(0, .0, 1.0), (0, .08, 1.0), (0, .16, .96)], [(.14, .13), (.15, .13), (.08, .07)], 10, c, 'Shell')
    h += sum((eye((s * .085, .16, 1.03), .072, lid=.42, tilt=30, skin=dk, size=.42, side=s, c='#fff3b8') for s in (1, -1)), None)
    h += dome((.17, .16, .15), 11, 4, dk, 'Shell').rot(x=-14).at(0, .02, 1.04) + blade([(0, .14, 1.14), (0, .02, 1.26), (0, -.16, 1.24)], [.05, .06, 0], .05, lm, 'Shell', up=(1, 0, 0))
    for s in (1, -1): h += tube([(s * .05, .19, .92), (s * .09, .26, .88), (s * .02, .29, .85)], [.03, .024, .004], 5, '#fff1dc', 'Shell')
    h += feelers((.08, .1, 1.14), (.22, .16, 1.34), (.12, .14, 1.28), dk, .014, lm)
    m.add('Head', h, (0, .02, .9))
    # a tower shield of comb, cells and all
    hexo = lambda r: [(r * math.cos(math.radians(60 * i + 30)), r * math.sin(math.radians(60 * i + 30))) for i in range(6)]
    sh = plate(scaled(hexo(.32), .95, 1.22), .06, .018, dk, 'Shell') + plate(scaled(hexo(.27), .95, 1.22), .05, .012, wax, 'Shell').at(0, .02, 0)
    for x, z in ((0, 0), (.13, .11), (-.13, .11), (.13, -.11), (-.13, -.11), (0, .215), (0, -.215)): sh += plate(moved(hexo(.062), x, z), .03, .008, lm if (x, z) == (0, 0) else '#ffc27a', 'Shell' if (x, z) != (0, 0) else 'Glow').at(0, .045, 0)
    arm(m, -1, (.2, .02, .76), (.3, .3, .62), .045, .04, c, (.34, .06, .6), .06, dk, role='Shell', item=sh.rot(z=12).at(-.3, .39, .62))
    sp = tube([(.42, .06, .12), (.42, .2, .7), (.42, .28, 1.06)], [.02, .022, .02], 6, '#fff1dc', 'Shell') + cone(.06, .3, 6, lm, 'Shell').rot(x=-13).at(.42, .28, 1.05) + torus(.05, .02, 8, 4, dk, 'Shell').at(.42, .275, 1.04)
    arm(m, 1, (.2, .02, .76), (.42, .2, .68), .045, .04, c, (.4, .02, .62), .06, dk, role='Shell', item=sp)
    for name, sg in (('LegR', 1), ('LegL', -1)):
        g = None
        for s, y0, y1 in ((sg, .04, .24), (-sg, -.12, -.34)): g = tube([(s * .07, y0, .42), (s * .24, (y0 + y1) / 2, .54), (s * .3, y1, .16), (s * .32, y1 * 1.1, 0)], [.04, .045, .035, .012], 6, dk, 'Shell', (0, .4)) + ball(.055, 6, 5, lm, 'Shell').at(s * .245, (y0 + y1) / 2, .53) + g
        m.add(name, g, (0, -.05, .42))


@enemy('hive_queen', 1.9, 'glide')
def _(m):
    c, dk, pk, egg, gold, cr = '#7a2a9a', '#3a1a5c', '#ff5f9a', '#d8ff8a', '#ffd04a', '#fff1dc'
    # an abdomen like a stretched throne, full of eggs
    P = [(0, .1, .5), (0, -.1, .5), (0, -.4, .47), (0, -.72, .4), (0, -.95, .3), (0, -1.05, .2)]
    R = [(.16, .16), (.3, .3), (.42, .42), (.38, .37), (.2, .2), (.06, .06)]
    ab = tube(spline(P, 11), R, 14, cr, 'Shell', ends=(.3, .6))
    k = len(ab.f) // 12
    ab.c = [rgb(['#ffb8d8', c, '#ffd6ea', c][i // k % 4]) for i in range(len(ab.f))]
    b = ab.copy()
    for y in (-.22, -.44, -.66, -.84):
        for a in (-58, 0, 58):
            d = Vector((math.sin(math.radians(a + (20 if y in (-.44, -.84) else 0))), 0, math.cos(math.radians(a + (20 if y in (-.44, -.84) else 0)))))
            k = ab.hit(Vector((0, y, .45)) + d * 3, -d)
            if k: b += ball((.085, .085, .11), 7, 5, egg, 'Glow').aim(d).at(*k[0]) + torus(.085, .022, 8, 4, dk, 'Shell').aim(d).at(*k[0])
    # one on its way out
    b += ball((.075, .1, .075), 7, 5, egg, 'Glow').at(0, -1.13, .13)
    # upright torso
    b += tube([(0, .1, .5), (0, .2, .68), (0, .17, .92), (0, .13, 1.12), (0, .12, 1.24)], [(.17, .16), (.12, .11), (.17, .14), (.22, .15), (.08, .07)], 11, c, 'Shell')
    b += tube([(0, .28, .66), (0, .31, .9), (0, .28, 1.08)], [(.07, .03), (.09, .03), (.1, .03)], 7, pk, 'Shell', up=(0, 1, 0))
    for i in range(9): # ruff
        a = math.radians(-120 + 30 * i); d = Vector((math.sin(a), -.35, math.cos(a)))
        o = Vector((0, .08, 1.2))
        b += blade([o + d * .08, o + d * .26, o + d * .4], [.07, .1, 0], .03, gold if i % 2 else pk, 'Shell', up=(0, 1, 0))
    m.add('Body', b, (0, 0, .5))
    h = tube([(0, .1, 1.42), (0, .18, 1.42), (0, .3, 1.36)], [(.18, .17), (.19, .16), (.06, .06)], 11, c, 'Shell')
    h += sum((eye((s * .115, .235, 1.45), .1, lid=.42, tilt=22, skin=dk, size=.42, iris=pk, side=s, c='#fff3b8') for s in (1, -1)), None)
    h += mouth(tube([(0, .1, 1.42), (0, .18, 1.42), (0, .3, 1.36)], [(.18, .17), (.19, .16), (.06, .06)], 11), .05, .03, 1.31, lift=.3, c='#2a0d24')
    for s in (1, -1):
        h += tube([(s * .07, .28, 1.33), (s * .12, .37, 1.28), (s * .03, .43, 1.24)], [.036, .03, .004], 5, gold, 'Shell')
        h += tube(spline([(s * .07, .2, 1.57), (s * .16, .28, 1.8), (s * .34, .24, 1.88), (s * .42, .14, 1.78)], 6), [.02, .019, .017, .015, .013, .01], 5, dk, 'Shell') + ball(.035, 7, 5, egg, 'Glow').at(s * .42, .14, 1.77)
    for i in range(7):
        u = i - 3
        h += blade([(u * .05, .1, 1.55), (u * .075, .06, 1.68), (u * .095, .02, 1.88 - .035 * abs(u) - .05 * (i % 2))], [.045, .042, 0], .03, gold, 'Shell', up=(0, 1, 0))
    h += ball((.04, .03, .05), 7, 5, pk, 'Shell').at(0, .14, 1.63)
    m.add('Head', h, (0, .12, 1.26))
    a = tube([(.19, .14, 1.12), (.38, .24, .98), (.42, .46, 1.12)], [.05, .042, .03], 7, c, 'Shell') + fist((.42, .5, 1.13), .055, dk, 'Shell') + torus(.045, .018, 8, 4, gold, 'Shell').rot(x=60).at(.42, .43, 1.1)
    a += tube([(.14, .18, .92), (.3, .3, .76), (.24, .48, .74)], [.042, .036, .026], 6, c, 'Shell') + fist((.23, .51, .74), .045, dk, 'Shell')
    m.both('Arm', a, (.19, .14, 1.1))
    m.p['ArmR'] += tube([(.42, .5, .92), (.42, .52, 1.42)], .018, 6, gold, 'Shell') + ball(.075, 6, 4, egg, 'Glow', smooth=False).at(.42, .525, 1.5) + fan(5, lambda i, a: cone(.02, .09, 4, gold, 'Shell').rot(y=70).at(.05, 0, 0).rot(z=a)).at(.42, .52, 1.42)
    m.both('Wing', (bugwing(.85, .19, '#e8d8ff', '#b89ae0', n=6).rot(x=40, y=-42, z=-38) + bugwing(.62, .15, '#ffd8ec', '#e0a0c8', n=6).rot(x=40, y=-12, z=-42).at(0, 0, -.06)).at(.1, 0, 1.1), (.1, 0, 1.1))
    for name, sg in (('LegR', 1), ('LegL', -1)):
        g = None
        for s, y0, y1, w in ((sg, .1, .34, .36), (-sg, -.16, -.12, .5), (sg, -.4, -.56, .5)):
            g = tube([(s * .16, y0, .42), (s * w, (y0 + y1) / 2, .5), (s * (w + .08), y1, 0)], [.05, .052, .014], 6, dk, 'Shell', (0, .4)) + ball(.06, 6, 5, gold, 'Shell').at(s * w, (y0 + y1) / 2, .5) + g
        m.add(name, g, (0, -.1, .45))
