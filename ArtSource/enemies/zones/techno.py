"""Mad Laboratory: white and orange enamel with lime and cyan lamps against dark neon floors."""
from bodies import *

EN, OR, LM, CY, DK, ST, YE = '#f4f2ff', '#ff7a2e', '#c4ff3a', '#3af0ff', '#3a3566', '#a9a6d6', '#ffd23a'


def bolts(pts, r=.014, c=DK): return sum((ball(r, 5, 3, c, 'Metal').at(*p) for p in pts), None)


@enemy('robot_walker', .98, 'march')
def _(m):
    # a washing machine that got ideas
    b = box(.44, .38, .46, .045, EN, 'Metal', smooth=False).at(0, 0, .4) + box(.46, .4, .05, .015, OR, 'Metal').at(0, 0, .8) + box(.4, .34, .05, .015, DK, 'Metal').at(0, 0, .37)
    b += torus(.145, .032, 14, 5, ST, 'Metal').rot(x=90).at(0, .19, .58) + ball((.135, .05, .135), 12, 5, '#1f4a8f', 'Eye').at(0, .185, .58)
    # suds up to the eye line
    b += sum((ball((r, .02, r), 6, 4, '#c8f4ff', 'Eye').at(x, .222, z) for x, z, r in ((-.075, .53, .032), (-.02, .515, .038), (.045, .52, .034), (.09, .545, .024))), None)
    b += eye((.0, .2, .605), .066, c=EN, iris=LM, lid=.36, tilt=0, skin=DK, size=.4, side=1)
    b += box(.12, .02, .035, 0, CY, 'Glow').at(-.11, .195, .755) + cyl(.026, .03, 8, .004, OR, 'Metal').rot(x=-90).at(.13, .19, .772) + cyl(.02, .03, 7, .004, YE, 'Metal').rot(x=-90).at(.065, .19, .772)
    b += tube(spline([(.1, -.18, .7), (.12, -.3, .66), (.1, -.32, .5), (.06, -.2, .44)], 6), .032, 7, ST, 'Metal') + tube([(-.12, -.05, .83), (-.12, -.05, .96)], .012, 4, DK, 'Metal') + ball(.03, 6, 4, OR, 'Glow').at(-.12, -.05, .97)
    m.add('Body', b, (0, 0, .4))
    for s in (1, -1): # short clamps
        g = ball(.055, 8, 5, DK, 'Metal').at(s * .25, 0, .66) + tube([(s * .26, 0, .66), (s * .32, .04, .54), (s * .32, .18, .5)], [.036, .034, .034], 7, ST, 'Metal') + cyl(.05, .05, 8, .008, OR, 'Metal').rot(x=-90).at(s * .32, .17, .5)
        for t in (1, -1): g += tube([(s * .32 + t * .03, .21, .5), (s * .32 + t * .065, .27, .5), (s * .32 + t * .02, .33, .5)], [.02, .022, .012], 5, DK, 'Metal')
        m.add('ArmR' if s > 0 else 'ArmL', g, (s * .25, 0, .66))
    # digitigrade legs
    g = ball(.065, 8, 5, DK, 'Metal').at(.13, 0, .38) + tube([(.13, 0, .38), (.14, .1, .26)], [.05, .042], 7, EN, 'Metal') + ball(.048, 7, 5, OR, 'Metal').at(.14, .1, .25) + tube([(.14, .1, .25), (.14, -.06, .13)], [.034, .032], 6, ST, 'Metal') + ball(.04, 7, 5, DK, 'Metal').at(.14, -.06, .13) + tube([(.14, -.06, .13), (.14, .0, .05)], [.032, .036], 6, ST, 'Metal') + box(.13, .22, .055, .018, OR, 'Metal').at(.14, .04, 0)
    m.both('Leg', g, (.13, 0, .38))


@enemy('scout_drone', .55, 'hover', hover=.7, rotor='y')
def _(m):
    b = ball((.2, .22, .14), 12, 6, EN, 'Metal', p=2.5).at(0, 0, .26) + torus(.205, .018, 14, 4, OR, 'Metal').scale(1, 1.1, 1).at(0, 0, .26)
    b += cyl(.105, .07, 12, .015, DK, 'Metal').rot(x=-84).at(0, .19, .25) + eye((0, .235, .255), .082, (0, -4), c='#fff', iris=LM, lid=.32, skin=OR, size=.45, side=1)
    b += box(.05, .012, .02, 0, CY, 'Glow').at(.13, .18, .32) + box(.05, .012, .02, 0, CY, 'Glow').at(-.13, .18, .32)
    m.add('Body', b, (0, 0, .26))
    n = 0
    for x, y in ((.3, .24), (-.3, .24), (.3, -.24), (-.3, -.24)):
        n += 1
        b += tube([(x * .5, y * .5, .28), (x, y, .34)], [.032, .022], 6, ST, 'Metal') + cyl(.038, .06, 8, .008, DK, 'Metal').at(x, y, .32) + torus(.15, .012, 12, 4, OR, 'Metal').at(x, y, .39)
        r = cyl(.02, .035, 6, 0, DK, 'Metal').at(0, 0, .375) + sum((blade([(0, 0, .395), (.07 * t, 0, .4), (.135 * t, 0, .395)], [.012, .026, .02], .01, LM, 'Metal', up=(0, .35, 1)) for t in (1, -1)), None)
        m.add('Rotor' + ('' if n == 1 else str(n)), r.rot(z=n * 40).at(x, y, 0), (x, y, .39), 'Body')
    for s in (1, -1): b += tube([(s * .1, .06, .16), (s * .15, .06, .05), (s * .15, -.12, .05), (s * .1, -.1, .16)], .013, 5, DK, 'Metal')
    # a grabber for souvenirs
    b += tube([(0, 0, .14), (0, .02, .06)], .018, 5, ST, 'Metal') + sum((tube([(0, .02, .06), (.045 * math.sin(a), .02 + .045 * math.cos(a), .03), (.02 * math.sin(a), .02 + .02 * math.cos(a), 0)], .01, 4, OR, 'Metal') for a in (0, 2.1, 4.2)), None)
    m.p['Body'] = b


@enemy('nano_swarm', .88, 'hover', hover=.25)
def _(m):
    # thousands of tiny cubes agreeing, for now, on a face
    import random
    r = random.Random(9)
    def cube(p, s, c, role='Metal', k=25): return box(s, s, s, 0, c, role).at(0, 0, -s / 2).rot(x=r.uniform(-k, k), y=r.uniform(-k, k), z=r.uniform(-k, k)).at(*p)
    b = ball((.23, .21, .23), 9, 6, '#2a2450', 'Metal', smooth=False).at(0, 0, .5)
    cols = [EN, ST, EN, OR, ST]
    n = 44
    for i in range(n): # a shell of them, left open where the face goes
        a = 2.399963 * i; z = 1 - 2 * (i + .5) / n
        d = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z))
        if d.y > .58 and -.62 < d.z < .6: continue
        q = 1.25 if z > .75 else 1
        b = cube(d * r.uniform(.24, .3) * q + Vector((0, 0, .5)), r.uniform(.075, .12), cols[i % 5]) + b
    m.add('Body', b, (0, 0, .5))
    e = None
    for s in (1, -1): # brows, eyes and a stepped grin, like something drawn on squared paper
        for k in range(3): e = cube((s * (.06 + .055 * k), .235 - .02 * k, .63 + .03 * k), .056, OR, 'Metal', 6) + e
        e += cube((s * .1, .235, .555), .085, LM, 'Glow', 6) + cube((s * .1, .285, .55), .035, '#1b1424', 'Metal', 4)
    for i in range(7):
        u = -1 + i / 3; e += cube((u * .15, .245 - .03 * abs(u), .395 + .05 * abs(u) ** 2), .052, LM, 'Glow', 8)
    m.add('Head', e, (0, 0, .5))
    t = None
    for i in range(14): # stragglers, spiralling back in from below
        a = i * .95 + 3.7; q = i / 13
        t = cube((.4 * math.sin(a) * (.3 + .8 * q), .4 * math.cos(a) * (.3 + .8 * q), .03 + .7 * q), .03 + .035 * (i % 3) / 2, [OR, EN, ST][i % 3], 'Metal') + t
    m.add('Rotor', t, (0, 0, .4), 'Body')


@enemy('saw_roller', .84, 'roll', rotor='x')
def _(m):
    R = .4
    r = plate(o_gear(R, 13, .075, .22), .05, .012, '#c9c6ee', 'Metal').rot(z=90).at(0, 0, R) + cyl(.24, .08, 13, .015, OR, 'Metal').rot(y=90).at(-.04, 0, R)
    r += sum((cyl(.038, .094, 6, .004, DK, 'Metal').rot(y=90).at(-.047, .15 * math.cos(a), R + .15 * math.sin(a)) for a in (0, 1.257, 2.513, 3.77, 5.027)), None)
    m.add('Rotor', r, (0, 0, R), '')
    # a motor and a temper, riding on the axle just behind the teeth
    b = None
    for s in (1, -1): b = tube([(s * .1, .02, R), (s * .15, -.16, R + .08), (s * .13, -.36, R + .16)], [.045, .042, .05], 6, EN, 'Metal') + cyl(.085, .06, 9, .014, YE, 'Metal').rot(y=90 * s).at(s * .07, 0, R) + b
    b += box(.34, .28, .3, .05, EN, 'Metal').at(0, -.5, R + .02) + box(.36, .1, .31, .012, OR, 'Metal').at(0, -.52, R + .016)
    b += tube([(0, -.46, R + .3), (0, -.42, R + .42)], .05, 7, DK, 'Metal') + ball((.13, .11, .12), 10, 6, OR, 'Metal').at(0, -.38, R + .47)
    b += eye((0, -.31, R + .475), .11, (0, -10), c='#ffffff', iris=LM, lid=.42, tilt=0, skin=DK, size=.42, side=1)
    for s in (1, -1): b += blade([(0, -.24, R + .5), (s * .08, -.28, R + .57), (s * .17, -.34, R + .64)], [.02, .032, .0], .03, DK, 'Metal', up=(0, 1, 0))
    for s in (1, -1): b += tube([(s * .1, -.63, R + .16), (s * .12, -.72, R + .24), (s * .12, -.74, R + .4)], [.035, .035, .042], 7, DK, 'Metal', (0, 0)) + cone(.036, .12, 5, CY, 'Glow').at(s * .12, -.742, R + .39)
    for s in (1, -1): b += tube([(s * .12, -.5, R + .05), (s * .14, -.58, .1)], [.026, .02], 5, ST, 'Metal') + cyl(.085, .05, 9, .012, DK, 'Metal').rot(y=90).at(s * .14 - .025, -.6, .085)
    m.add('Body', b, (0, -.1, R))


@enemy('mineral_miner', .9, 'drive', rotor='z')
def _(m):
    for s, tag in ((1, 'R'), (-1, 'L')): # stubby tracks
        g = plate([(-.26, .02), (-.2, 0), (.2, 0), (.28, .08), (.2, .2), (-.2, .2), (-.27, .12)], .13, .02, DK, 'Metal').rot(z=90).at(s * .2, 0, 0)
        g += sum((cyl(.055, .02, 8, .004, YE, 'Metal').rot(y=90 * s).at(s * .26, y, .1) for y in (-.14, .0, .14)), None) + sum((box(.14, .03, .02, 0, ST, 'Metal').at(s * .2, -.18 + .09 * i, .195) for i in range(5)), None)
        m.add('Track' + tag, g, (s * .2, 0, .1), '')
    b = box(.32, .32, .28, .05, OR, 'Metal').at(0, 0, .2) + box(.33, .33, .04, .01, DK, 'Metal').at(0, 0, .3)
    # a hopper of stolen minerals, heaped
    b += box(.36, .24, .24, .03, EN, 'Metal', taper=1.2).at(0, -.2, .42) + box(.36, .22, .02, 0, DK, 'Metal').at(0, -.2, .645)
    for x, y, h, c, lx, ly in ((0, -.2, .3, CY, 0, 0), (.1, -.16, .22, LM, 18, -12), (-.1, -.23, .24, '#ff5fd0', -20, 8), (.06, -.27, .2, '#ffd23a', 14, 20), (-.05, -.13, .17, CY, -10, -24)):
        b += lathe([(.05, 0), (.06, h * .55), (0, h)], 5, c, 'Glow', smooth=False).rot(x=ly, y=lx).at(x, y, .62)
    m.add('Body', b, (0, 0, .2))
    h = box(.26, .22, .2, .05, OR, 'Metal').at(0, .1, .46) + cyl(.135, .05, 11, .012, YE, 'Metal').at(0, .08, .65) + dome((.12, .12, .08), 10, 3, YE, 'Metal').at(0, .08, .7)
    h += cyl(.045, .05, 9, .01, DK, 'Metal').rot(x=-90).at(0, .17, .725) + cyl(.036, .01, 8, 0, '#fff8c0', 'Glow').rot(x=-90).at(0, .216, .725)
    h += sum((eye((s * .062, .205, .58), .056, lid=.34, tilt=-10, skin=DK, size=.5, side=s, seg=8) for s in (1, -1)), None)
    m.add('Head', h, (0, .08, .46))
    dr = lathe([(.115, 0), (.125, .03), (.11, .05), (.0, .32)], 10, ST, 'Metal')
    for k in range(9):
        z0, z1 = .06 + k * .025, .06 + (k + 1) * .025; rr = lambda z: .112 * (1 - (z - .05) / .27) + .008
        a0, a1 = k * 1.1, (k + 1) * 1.1
        dr += tube([(rr(z0) * math.cos(a0), rr(z0) * math.sin(a0), z0), (rr(z1) * math.cos(a1), rr(z1) * math.sin(a1), z1)], .016, 4, OR, 'Metal')
    m.add('Rotor', dr.rot(x=-90).at(0, .2, .38), (0, .2, .38), 'Body')
    pk = tube([(0, 0, -.16), (0, 0, .16)], .018, 6, '#8a5a3a', 'Metal') + blade([(0, -.15, .11), (0, 0, .17), (0, .15, .11)], [0, .03, 0], .025, ST, 'Metal', up=(1, 0, 0))
    for s in (1, -1): m.add('ArmR' if s > 0 else 'ArmL', ball(.045, 7, 5, DK, 'Metal').at(s * .18, .04, .42) + tube([(s * .18, .04, .42), (s * .3, .1, .4), (s * .32, .22, .46)], [.03, .028, .028], 6, ST, 'Metal') + ball(.045, 7, 5, DK, 'Metal').at(s * .32, .23, .47) + (pk.at(.32, .23, .5) if s > 0 else sum((tube([(-.32, .24, .47), (-.32 + t * .05, .29, .47), (-.32 + t * .015, .34, .47)], .014, 5, OR, 'Metal') for t in (1, -1)), None)), (s * .18, .04, .42))


@enemy('missile_bush', .92, 'sneak')
def _(m):
    # a pot plant. nothing to see here
    b = lathe([(.17, .08), (.2, .1), (.25, .3), (.27, .3), (.275, .36), (.24, .36), (.23, .33), (0, .33)], 13, '#e8693a', 'Skin') + torus(.215, .014, 13, 4, '#ffb08a', 'Skin').at(0, 0, .19)
    g1, g2 = '#4fae4a', '#8fd84a'
    for x, y, z, r, s in ((0, 0, .56, .24, 1), (.17, .04, .5, .16, 2), (-.18, .02, .5, .17, 3), (.03, -.12, .7, .17, 4), (-.08, .08, .72, .14, 5)): b += clump(r, g1 if s % 2 else mix(g1, g2, .4), s, 5 if r > .2 else 3, g2, seg=8)  .at(x, y, z)
    b += ball((.11, .06, .06), 8, 5, '#1f3a34', 'Leaf').at(0, .2, .55) + sum((eye((s * .05, .235, .555), .045, (s * 12, 0), c='#fff04a', lid=.4, tilt=20, skin='#2f7a3a', size=.42, side=s, seg=8) for s in (1, -1)), None)
    # the periscope and the payload
    b += tube([(.12, -.02, .6), (.12, -.02, .96)], .024, 6, ST, 'Metal') + tube([(.12, -.03, .95), (.12, .07, .95)], .034, 7, DK, 'Metal', (0, 0)) + cyl(.026, .008, 7, 0, CY, 'Glow').rot(x=-90).at(.12, .07, .95)
    for x, y, lx, ly in ((-.2, .02, -20, -26), (-.02, -.06, 0, -10), (.24, -.02, 24, -22)):
        q = cyl(.052, .2, 8, 0, EN, 'Metal') + lathe([(.052, 0), (.045, .06), (0, .13)], 8, '#ff3a4a', 'Metal').at(0, 0, .2) + torus(.053, .01, 8, 3, '#ff3a4a', 'Metal').at(0, 0, .1)
        b += q.rot(x=ly, y=lx).at(x, y, .66)
    m.add('Body', b, (0, 0, .12))
    b2 = None
    for s, tag in ((1, 'R'), (-1, 'L')):
        for i, y in enumerate((.13, -.13)): m.add(f'Wheel{tag}{i + 1}', cyl(.075, .05, 9, .014, DK, 'Metal').rot(y=90).at(s * .17 - .025, y, .075) + ball((.03, .025, .025), 5, 4, YE, 'Metal').at(s * .2, y, .075), (s * .17, y, .075), '')


@enemy('shield_projector', 1.08, 'glide', rotor='y')
def _(m):
    b = lathe([(0, .26), (.1, .26), (.16, .34), (.17, .46), (.12, .56), (.07, .6), (.05, .72)], 12, EN, 'Metal') + torus(.165, .022, 12, 4, OR, 'Metal').at(0, 0, .4)
    b += ball((.1, .06, .1), 10, 5, DK, 'Metal').at(0, .13, .45) + eye((0, .145, .455), .078, c='#fff', iris=CY, lid=.4, tilt=0, skin=OR, size=.42, side=1)
    b += tube([(0, 0, .7), (0, 0, .82)], .03, 7, ST, 'Metal') + sum((torus(.05 + .02 * k, .012, 10, 4, CY, 'Glow').at(0, 0, .72 + .05 * k) for k in range(3)), None) + ball(.05, 8, 5, CY, 'Glow').at(0, 0, .87)
    m.add('Body', b, (0, 0, .4))
    # three hoverpad feet
    for name, a in (('LegR', 60), ('LegL', -60), ('LegB', 180)):
        d = Vector((math.sin(math.radians(a)), math.cos(math.radians(a)), 0))
        g = tube([d * .1 + Vector((0, 0, .34)), d * .26 + Vector((0, 0, .32)), d * .31 + Vector((0, 0, .08))], [.03, .03, .024], 6, ST, 'Metal') + ball(.036, 6, 4, OR, 'Metal').at(*(d * .26 + Vector((0, 0, .325)))) + lathe([(.0, 0), (.08, .0), (.095, .03), (.04, .07), (0, .08)], 10, DK, 'Metal').at(d.x * .31, d.y * .31, 0)
        m.add(name, g, tuple(d * .1 + Vector((0, 0, .34))))
    # the bubble, drawn as the panels it is made of
    hexo = lambda r: [(r * math.cos(math.radians(60 * i + 30)), r * math.sin(math.radians(60 * i + 30))) for i in range(6)]
    g = None
    C, R = Vector((0, 0, .5)), .5
    for el, n, off, r in ((88, 1, 0, .13), (52, 5, 0, .15), (16, 8, 22, .15)):
        for i in range(n):
            a = math.radians(360 * i / n + off); e = math.radians(el)
            if el == 16 and abs(math.sin(a / 2)) < .3: continue
            d = Vector((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)))
            o = hexo(r); inner = hexo(r * .78)
            ring = []
            v = [(x, 0, z) for x, z in o] + [(x, 0, z) for x, z in inner]
            f = [(k, (k + 1) % 6, 6 + (k + 1) % 6, 6 + k) for k in range(6)]
            q = G(v + [(x, -.012, z) for x, _, z in v], f + [tuple(12 + j for j in reversed(t)) for t in f], CY, 'Glow', False)
            q._flip()
            yaw = math.degrees(math.atan2(-d.x, d.y)); q.rot(x=el).rot(z=yaw)
            g = q.at(*(C + d * R)) + g
            if (i + (el == 52)) % 3 == 0:
                w = plate(hexo(r * .5), .012, 0, '#b8fbff', 'Glow').rot(x=el).rot(z=yaw).at(*(C + d * R)); g += w
    m.add('Rotor', g, (0, 0, .5), 'Body')


@enemy('big_mech', 1.4, 'stomp')
def _(m):
    b = box(.62, .5, .3, .08, OR, 'Metal', smooth=False).at(0, 0, .56) + box(.44, .4, .16, .05, DK, 'Metal').at(0, 0, .44) + box(.74, .44, .16, .05, EN, 'Metal').at(0, -.04, .8)
    b += sum((plate([(-.04, 0), (.02, 0), (.06, .09), (0, .09)], .02, 0, DK, 'Metal').at(-.21 + .1 * i, .252, .6) for i in range(5)), None) + box(.5, .02, .012, 0, YE, 'Metal').at(0, .252, .71)
    # boilerworks behind
    for s in (1, -1): b += cyl(.1, .4, 9, .03, ST, 'Metal').at(s * .16, -.3, .6) + tube([(s * .16, -.3, 1.0), (s * .18, -.34, 1.18)], [.05, .06], 8, DK, 'Metal', (0, 0)) + cone(.045, .1, 6, LM, 'Glow').at(s * .18, -.345, 1.17)
    m.add('Body', b, (0, 0, .5))
    # one small pilot in a very large egg cup
    h = lathe([(.2, .9), (.26, .93), (.27, .99), (.24, 1.0)], 14, DK, 'Metal') + torus(.255, .025, 14, 4, YE, 'Metal').at(0, 0, 1.0)
    h += ball((.075, .07, .06), 8, 5, EN, 'Skin').at(0, .02, .98) + ball((.11, .1, .105), 11, 7, '#ffb3cf', 'Skin').at(0, .03, 1.1)
    h += sum((eye((s * .042, .105, 1.12), .042, lid=.3, tilt=26, skin='#d9709a', size=.5, side=s, seg=8) for s in (1, -1)), None) + mouth(ball((.11, .1, .105), 11, 7).at(0, .03, 1.1), .045, .022, 1.05, lift=.7, blocks=3)
    h += dome((.115, .105, .08), 10, 3, OR, 'Metal').at(0, .02, 1.13) + sum((tube([(s * .1, .02, 1.12), (s * .17, .0, 1.19)], [.025, .003], 5, '#ffb3cf', 'Skin') for s in (1, -1)), None)
    # canopy ribs stand in for glass
    for a in (0, 60, 120): h += torus(.245, .014, 10, 4, CY, 'Glow', arc=180).rot(x=90, z=a).scale(1, 1, 1.12).at(0, 0, 1.01)
    m.add('Head', h, (0, 0, .92))
    def big(s):
        g = ball((.17, .17, .17), 10, 7, EN, 'Metal').at(s * .48, -.02, .9) + torus(.16, .025, 12, 4, OR, 'Metal').rot(y=90).at(s * .5, -.02, .9) + tube([(s * .52, -.02, .82), (s * .58, .04, .62)], [.075, .075], 8, DK, 'Metal')
        g += box(.24, .3, .26, .05, EN, 'Metal').at(s * .6, .1, .36) + box(.25, .06, .27, .015, OR, 'Metal').at(s * .6, .02, .355)
        return g
    fist_ = sum((box(.07, .15, .2, .02, DK, 'Metal').at(.525 + .078 * i, .28, .39) for i in range(3)), None) + box(.07, .1, .09, .02, DK, 'Metal').at(.45, .2, .44)
    m.add('ArmR', big(1) + fist_, (.46, -.02, .9))
    # the other hand is a drill press
    dr = lathe([(.115, 0), (.13, .03), (.12, .07), (0, .34)], 10, ST, 'Metal', smooth=False).rot(x=-90).at(-.6, .25, .49)
    m.add('ArmL', big(-1) + dr + torus(.125, .025, 10, 4, YE, 'Metal').rot(x=90).at(-.6, .27, .49), (-.46, -.02, .9))
    g = ball(.1, 8, 6, DK, 'Metal').at(.2, 0, .46) + box(.17, .2, .2, .04, OR, 'Metal').at(.22, .03, .26) + tube([(.22, .02, .28), (.23, -.02, .12)], [.07, .075], 8, ST, 'Metal') + box(.27, .4, .12, .04, EN, 'Metal').at(.23, .06, 0) + box(.28, .1, .08, .02, OR, 'Metal').at(.23, .24, 0)
    m.both('Leg', g, (.2, 0, .46))


@enemy('mad_scientist', 1.85, 'drive')
def _(m):
    sk, tub, hair = '#ffd9b8', EN, '#ff5fd0'
    # everything bolted to a bathtub
    b = lathe([(.34, .34), (.46, .42), (.54, .66), (.6, .7), (.6, .76), (.53, .77), (.48, .7), (0, .62)], 16, tub, 'Metal', sy=1.28)
    b += lathe([(.47, .5), (.535, .56), (.52, .6)], 16, OR, 'Metal', sy=1.29, caps=False) + lathe([(0, .7), (.5, .7)], 14, LM, 'Glow', sy=1.28, caps=False)
    for x, y, r in ((.3, .4, .06), (-.26, .46, .045), (.36, -.1, .05), (-.36, .14, .04), (.1, .55, .035)): b += ball((r, r, r * .8), 7, 4, '#e4ff9a', 'Glow').at(x, y, .71)
    # a scowl painted on the bow
    q = lathe([(.34, .34), (.46, .42), (.54, .66), (.6, .7)], 16, sy=1.28)
    b += mouth(q, .3, .12, .53, lift=.35, c=DK, blocks=8, n=11, tc='#ffffff')
    b += sum((eye((s * .24, .68, .84), .11, (-s * 8, 0), c='#fff6b0', iris=OR, lid=.42, tilt=26, skin=DK, size=.38, side=s) + cyl(.09, .1, 9, .02, DK, 'Metal').at(s * .24, .64, .7) for s in (1, -1)), None)
    b += box(.5, .9, .14, .04, DK, 'Metal').at(0, 0, .22) + tube(spline([(.4, -.55, .62), (.5, -.74, .7), (.46, -.82, .9), (.5, -.86, 1.04)], 6), [.07, .07, .065, .06, .06, .07], 8, ST, 'Metal', (0, 0)) + ball(.09, 6, 4, '#ff8fe0', 'Metal', smooth=False).at(.52, -.88, 1.14)
    m.add('Body', b, (0, 0, .4))
    # machine two: the coil
    c = cyl(.13, .1, 10, .02, DK, 'Metal').at(-.46, -.5, .72) + lathe([(.06, .8), (.05, 1.56)], 7, OR, 'Metal') .at(-.46, -.5, 0) + sum((torus(.095 - .008 * k, .02, 10, 4, YE, 'Metal').at(-.46, -.5, .9 + .13 * k) for k in range(5)), None) + ball((.13, .13, .09), 10, 6, ST, 'Metal').at(-.46, -.5, 1.62)
    for a, L in ((30, .3), (150, .26), (265, .3)):
        d = Vector((math.sin(math.radians(a)), math.cos(math.radians(a)), .25)); o = Vector((-.46, -.5, 1.63)) + d * .11; w = d.cross(Vector((0, 0, 1))).normalized()
        c += tube([o, o + d * L * .35 + w * .06, o + d * L * .6 - w * .05, o + d * L], [.02, .016, .014, .002], 4, CY, 'Glow')
    m.p['Body'] += c
    # the man himself
    h = lathe([(.2, .74), (.19, .9), (.16, 1.08), (.08, 1.16)], 11, '#ffffff', 'Cloth', sy=.85) + blade([(0, .14, 1.12), (0, .19, .98), (0, .18, .84)], [.03, .045, .03], .02, OR, 'Cloth', up=(0, 1, 0)) + sum((blade([(s * .07, .1, 1.14), (s * .12, .18, 1.02), (s * .05, .2, .84)], [.03, .055, 0], .022, '#d8dcff', 'Cloth', up=(0, 1, 0)) for s in (1, -1)), None)
    hd = ball((.17, .16, .19), 12, 8, sk, 'Skin').at(0, .03, 1.34)
    qh = hd.copy()
    for s in (1, -1): # goggles, two sizes too keen
        r = .085 if s > 0 else .068
        hd += cyl(r, .07, 11, .012, DK, 'Metal').rot(x=-90, z=-s * 10).at(s * .08, .14, 1.38) + eye((s * .083, .19, 1.38), r * .84, (-s * 10, 0), c='#e8fff0', iris=LM, size=.26 if s > 0 else .4, lid=0, side=s)
    hd += torus(.17, .02, 12, 4, OR, 'Metal').at(0, .02, 1.38) + tube([(0, .17, 1.33), (0, .24, 1.29), (0, .22, 1.265)], [.022, .034, .02], 6, '#ffb08a', 'Skin') + mouth(qh, .1, .05, 1.235, lift=.7, blocks=6)
    # his hair asks the questions: one tall curl in the shape of a question mark, a bolt for its dot, and two tufts over the ears
    curl = spline([(.0, -.02, 1.44), (.03, -.03, 1.56), (.12, -.03, 1.66), (.17, -.03, 1.79), (.09, -.03, 1.92), (-.05, -.03, 1.93), (-.12, -.03, 1.83), (-.07, -.03, 1.75)], 12)
    hd += tube(curl, [.12, .115, .105, .1, .094, .088, .08, .07, .06, .05, .038, .02][:len(curl)] + [.02] * max(0, len(curl) - 12), 8, hair, 'Cloth', ends=(.5, .5))
    hd += tube([(p[0] * .8, p[1] + .075, p[2]) for p in curl[1:-3]], [.022] * len(curl[1:-3]), 5, '#ffc2ef', 'Cloth')
    for s in (1, -1): hd += ball((.075, .08, .095), 8, 5, '#ff9ae6', 'Cloth').at(s * .175, -.03, 1.33) + ball((.05, .055, .06), 7, 4, hair, 'Cloth').at(s * .215, -.05, 1.41)
    hd += cyl(.028, .1, 6, .006, YE, 'Metal').rot(y=78).at(-.06, .1, 1.5) # a spare fuse, tucked in
    m.add('Head', h + hd, (0, 0, .76))
    # machine one: a claw. machine three: the grower
    a = ball(.085, 8, 5, DK, 'Metal').at(.52, .1, .8) + tube([(.52, .1, .8), (.78, .16, 1.0), (.8, .4, .82)], [.05, .048, .045], 7, OR, 'Metal') + ball(.06, 7, 5, DK, 'Metal').at(.78, .16, 1.0) + cyl(.08, .07, 9, .015, DK, 'Metal').rot(x=-110).at(.8, .4, .82)
    for k in (0, 120, 240):
        d = Vector((math.sin(math.radians(k)), 0, math.cos(math.radians(k)))); o = Vector((.8, .46, .8))
        a += tube([o, o + d * .12 + Vector((0, .09, 0)), o + d * .03 + Vector((0, .22, 0))], [.035, .034, .008], 5, ST, 'Metal')
    m.add('ArmR', a, (.52, .1, .8))
    a = ball(.085, 8, 5, DK, 'Metal').at(-.52, .1, .8) + tube([(-.52, .1, .8), (-.76, .12, .92), (-.8, .34, .86)], [.05, .048, .045], 7, OR, 'Metal') + lathe([(0, 0), (.09, .0), (.11, .06), (.05, .17), (.045, .24), (.06, .25), (.045, .25), (.0, .2)], 10, '#d8f8ff', 'Metal').at(-.8, .38, .84) + lathe([(0, .012), (.093, .012), (.105, .06), (.07, .125)], 10, '#ff5fd0', 'Glow').scale(1.04, 1.04, 1).at(-.8, .38, .84) + ball(.03, 5, 4, '#ff9ae6', 'Glow').at(-.78, .38, 1.14) + ball(.02, 5, 4, '#ff9ae6', 'Glow').at(-.83, .37, 1.2)
    m.add('ArmL', a, (-.52, .1, .8))
    for s, tag in ((1, 'R'), (-1, 'L')):
        for i, (y, r) in enumerate(((.42, .19), (-.4, .25))): m.add(f'Wheel{tag}{i + 1}', (lathe([(r * .84, -.07), (r, -.04), (r, .04), (r * .84, .07)], 12, DK, 'Metal') + lathe([(r * .55, 0), (r * .5, .085), (r * .2, .095)], 9, YE, 'Metal')).rot(y=90 * s).at(s * .42, y, r), (s * .42, y, r), '')
