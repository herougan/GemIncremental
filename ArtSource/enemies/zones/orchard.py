"""Orchard Uprising: ripe, saturated produce against straw-green ground."""
from bodies import *


def calyx(n, r, L, c, z, droop=.5, w=.06, lift=.03):
    """Star of leaves on a stalk end."""
    g = None
    for i in range(n):
        d = Vector((math.sin(TAU * i / n), math.cos(TAU * i / n), 0))
        u = Vector((0, 0, 1))
        g = blade([d * r * .2 + u * z, d * (r + L * .4) + u * (z + lift), d * (r + L) + u * (z - L * droop)], [w * .8, w, 0], .018, c if i % 2 else dark(c, .12), 'Leaf', up=(0, 0, 1)) + g
    return g


def boots(m, x, hip, r, c, bc, foot=(.085, .125, .085), y=0, leg=None):
    legs(m, x, hip, r, r * .8, leg or c, foot=foot, fc=bc, frole='Leaf', extra=None, y=y, footy=y)
    for s in (1, -1): m.p['LegR' if s > 0 else 'LegL'] += cyl(r * 1.35, .05, 8, .012, lite(bc, .25), 'Leaf').at(s * x, y, foot[2] * .95)


@enemy('tomato_trooper', .64, 'march')
def _(m):
    c, gr = '#e8362c', '#2f7d3a'
    b = lathe([(0, .14), (.17, .13), (.29, .2), (.34, .33), (.32, .46), (.22, .56), (.08, .555), (0, .53)], 15, c)
    b.map(lambda x, y, z: (x * (1 + .055 * math.cos(5 * math.atan2(y, x))), y * (1 + .055 * math.cos(5 * math.atan2(y, x))), z))
    b.paint(lambda x, y, z, o: lite(c, .16) if z > .5 else (dark(c, .2) if z < .2 else None))
    b += eyes(b, .12, .4, .085, lid=.3, tilt=30, skin=dark(c, .3), size=.5)
    b += mouth(b, .1, .06, .25, lift=-.5, blocks=5, c='#5a0f16')
    for s in (1, -1): # war paint, in mustard
        b += band(b, [(-.05, .02), (0, .024), (.05, .02)], [(-.05, 0), (0, .004), (.05, 0)], (s * .2, .315), '#ffcf3a', lift=.01) + band(b, [(-.04, .02), (0, .024), (.04, .02)], [(-.04, 0), (0, .004), (.04, 0)], (s * .21, .275), '#ffcf3a', lift=.01)
    b += calyx(6, .08, .2, gr, .57, droop=.35, w=.055) + tube([(0, 0, .55), (.02, 0, .63), (.08, -.01, .69)], [.035, .026, .032], 6, '#5c8f3a', 'Leaf')
    # one ripe crack, already leaking
    b += band(b, [(-.02, .1), (0, .12), (.03, .06)], [(-.035, -.04), (-.01, .0), (.02, -.06)], (-.24, .47), '#ffb08a', lift=.008)
    m.add('Body', b, (0, 0, .13))
    boots(m, .12, .19, .05, gr, '#4a3324')
    for s in (1, -1): arm(m, s, (.31, .02, .32), (.4, .13, .24), .035, .03, gr, (.42, .0, .26), .055, '#f7ead0', role='Leaf', hrole='Leaf', thumb=False)


@enemy('carrot_charger', .84, 'gallop')
def _(m):
    c, gr = '#ff7a1f', '#3f9a4a'
    # the whole vegetable is the battering ram: tip first, leaves streaming behind
    b = tube([(0, -.3, .5), (0, -.22, .51), (0, -.05, .5), (0, .18, .47), (0, .42, .43), (0, .62, .4), (0, .74, .39)], [(.1, .1), (.17, .165), (.2, .19), (.165, .155), (.11, .105), (.055, .055), (.012, .012)], 10, c, ends=(.4, .6))
    b.paint(lambda x, y, z, o: lite(c, .3) if y > .58 else None)
    for y, r, a0 in ((-.08, .205, 20), (.1, .185, 100), (.26, .145, 40), (.38, .118, 130), (-.18, .185, 60)):
        b += torus(r * .985, .012, 9, 4, dark(c, .28), arc=130).rot(x=90).rot(y=a0).at(0, y, .5 - (y + .1) * .13)
    b += torus(.19, .028, 14, 4, '#e8f0ff', 'Leaf', sq=3).rot(x=84).at(0, .02, .49)
    b += blade([(.17, -.03, .58), (.25, -.12, .62), (.27, -.24, .6)], [.02, .035, .02], .015, '#e8f0ff', 'Leaf') + blade([(.17, -.03, .56), (.28, -.1, .54), (.33, -.2, .5)], [.02, .035, .02], .015, '#d5def2', 'Leaf')
    for s in (1, -1): b += eye((s * .1, .14, .575), .092, (0, 0), lid=.34, tilt=32, skin=dark(c, .2), size=.45, d=(s * .3, 1, .35), side=s)
    for s in (1, -1): b += tube([(s * .05, .3, .555), (s * .1, .2, .665), (s * .15, .08, .69)], [.012, .02, .008], 5, dark(c, .45))
    for i, (dx, dz, L) in enumerate(((0, .1, .42), (.12, .06, .38), (-.12, .06, .38), (.07, -.05, .3), (-.08, .16, .34), (.05, .2, .3))):
        p = Vector((dx * .4, -.32, .52 + dz * .3)); d = Vector((dx, -1, dz * 1.6)).normalized()
        b += blade([p, p + d * L * .35, p + d * L * .7 + Vector((0, 0, .02)), p + d * L], [.02, .055, .065, 0], .025, [gr, '#6bbf4a', '#2f7d3a'][i % 3], 'Leaf')
    m.add('Body', b, (0, 0, .48))
    for s, y0, dy in ((1, .04, .16), (-1, -.04, -.16)): # caught mid-stride
        g = limb((s * .11, y0, .4), (s * .13, y0 + dy, .1), .07, .042, 7, '#d9601a', mid=(s * .15, y0 + .1, .25), n=4) + shoe(.078, .13, .09, '#d92f4a', 'Leaf').at(s * .12, y0 + dy, 0) + shoe(.081, .135, .03, '#fff6e6', 'Leaf').at(s * .12, y0 + dy, 0)
        m.add('LegR' if s > 0 else 'LegL', g, (s * .11, y0, .38))


@enemy('grape_cluster', .74, 'hop')
def _(m):
    c, l = '#7b3fc4', '#c79bff'
    P = [(-.09, .02, .1, .1), (.1, 0, .1, .1), (0, -.1, .15, .09), (0, .13, .24, .12), (-.17, .03, .28, .11), (.18, .02, .27, .11), (0, -.14, .3, .1), (-.12, .14, .42, .115), (.13, .14, .42, .12),
         (-.24, -.02, .46, .11), (.25, -.01, .47, .11), (0, -.12, .5, .13), (0, .1, .56, .11)]
    b = None
    cs = [c, mix(c, '#4a2aa0', .4), mix(c, '#b04ad0', .45)]
    for i, (x, y, z, r) in enumerate(P):
        q = ball(r, 8, 6, cs[i % 3], 'Skin').at(x, y, z)
        b = q + b
    # a committee: each front grape has its own opinion
    for (x, y, z, r), lid, tilt, sz, lk in ((P[3], .3, 25, .5, (0, 0)), (P[7], .1, 0, .62, (10, 4)), (P[8], .45, -12, .5, (-14, 0))):
        q = ball(r, 8, 6).at(x, y, z)
        b += eyes(q, .001 + r * .4, z + r * .22, r * .36, lid=lid, tilt=tilt, skin=dark(c, .3), size=sz, look=lk, seg=8, d=None).at(0, 0, 0) if x == 0 else sum((eye((x + s * r * .4, y + r * .75, z + r * .22), r * .38, lk, lid=lid, tilt=tilt, skin=dark(c, .3), size=sz, side=s, seg=8) for s in (1, -1)), None)
    b += mouth(ball(.12, 8, 6).at(0, .13, .24), .05, .045, .215, lift=.4, fangs=2, fang=.03)
    b += tube([(0, 0, .58), (.01, -.01, .68), (-.05, -.02, .76)], [.035, .026, .034], 6, '#7a5a34', 'Leaf')
    lf = plate([(0, 0), (.05, .1), (.14, .1), (.13, .2), (.2, .3), (.08, .28), (0, .38), (-.08, .28), (-.2, .3), (-.13, .2), (-.14, .1), (-.05, .1)], .025, .007, '#4aa84a', 'Leaf')
    b += lf.bend(35).rot(x=-58, z=-62).at(.02, .02, .68)
    b += tube([(0, 0, .66), (-.1, .03, .7), (-.17, .06, .66), (-.15, .08, .6), (-.2, .1, .57)], [.012, .012, .01, .009, .006], 4, '#8fcf5a', 'Leaf')
    m.add('Body', b)


@enemy('petal_sprite', .68, 'flap', hover=.45)
def _(m):
    p1, p2, y = '#ff8fc4', '#fff0f6', '#ffd23a'
    # a bell-flower body, a bud face in a blossom ruff, and petals it won't stop blowing about
    b = lathe([(.17, .06), (.18, .09), (.13, .18), (.08, .28), (.05, .34)], 10, '#b05ad8', 'Leaf')
    for i in range(5):
        d = Vector((math.sin(TAU * i / 5), math.cos(TAU * i / 5), 0))
        b += blade([d * .1 + Vector((0, 0, .16)), d * .18 + Vector((0, 0, .06)), d * .25 + Vector((0, 0, .03))], [.07, .075, 0], .02, '#c987f0', 'Leaf', up=d)
    b += tube([(0, 0, .1), (0, .01, .0)], [.03, .045], 6, y, 'Leaf')
    m.add('Body', b, (0, 0, .25))
    h = ball((.155, .145, .15), 11, 7, p2).at(0, .03, .45)
    for i in range(8):
        a = math.radians(45 * i + 22)
        d = Vector((math.sin(a), 0, math.cos(a)))
        h += blade([Vector((0, -.03, .45)) + d * .1, Vector((0, -.02, .45)) + d * .22, Vector((0, .01, .45)) + d * .31], [.06, .095, .03], .025, [p1, '#ff6fb0'][i % 2], 'Leaf', up=(0, 1, 0))
    h += eyes(h, .068, .485, .05, lid=.28, tilt=20, skin='#d86aa0', size=.6)
    for s in (1, -1): h += ball((.045, .03, .04), 7, 5, '#ff9fc0').at(s * .085, .135, .41)
    h += torus(.022, .012, 7, 4, '#c23a7a').rot(x=90).at(0, .18, .4)
    for s in (1, -1): h += tube([(s * .04, .02, .58), (s * .08, .06, .68), (s * .13, .1, .72)], [.01, .009, .007], 4, '#8fcf5a', 'Leaf') + ball(.024, 6, 4, y, 'Leaf').at(s * .13, .1, .725)
    # loose petals carried on its breath
    for x, yy, z, r in ((.1, .33, .36, 20), (-.08, .4, .43, -30), (.02, .46, .3, 70)): h += blade([(-.045, 0, 0), (0, 0, .012), (.05, 0, 0)], [.012, .034, 0], .012, p1, 'Leaf').rot(y=r, z=r * 2).at(x, yy, z)
    m.add('Head', h, (0, .02, .36))
    w = blade([(0, 0, 0), (.16, 0, .08), (.3, 0, .13), (.38, 0, .12)], [.03, .1, .12, .03], .02, p1, 'Leaf', up=(0, .4, 1)) + blade([(0, 0, -.02), (.12, 0, -.05), (.22, 0, -.1), (.27, 0, -.14)], [.025, .075, .08, .02], .018, '#ffc3df', 'Leaf', up=(0, .4, 1))
    m.both('Wing', w.at(.08, -.06, .33), (.08, -.06, .33))


@enemy('onion_weeper', .72, 'hop')
def _(m):
    c, l1, l2 = '#a82e6a', '#e8b0d0', '#fff2f6'
    core = lathe([(0, .02), (.18, .03), (.27, .14), (.285, .25), (.23, .36), (.12, .44), (.06, .52), (.04, .58), (0, .6)], 14, l2)
    core.paint(lambda x, y, z, o: l1 if int((math.atan2(y, x) / TAU + 1) * 14) % 2 else None)
    b = core.copy()
    # two peeled coats, each hanging open in front like a dressing gown
    for R, zt, cc, open_, curl in ((1.1, .4, mix(c, l1, .55), 62, .05), (1.24, .33, c, 82, .1)):
        for i in range(8):
            a = math.radians(open_ + (360 - 2 * open_) * (i + .5) / 8)
            d = Vector((math.sin(a), math.cos(a), 0)); u = Vector((0, 0, 1))
            b += blade([d * .2 * R + u * .015, d * .275 * R + u * .13, d * .285 * R + u * .25, d * (.25 * R + curl * .4) + u * zt, d * (.25 * R + curl * 1.8) + u * (zt + .08 - curl * .5)], [.06, .125, .13, .085, 0], .03, cc if i % 2 else lite(cc, .12), 'Leaf', up=d)
    b += eyes(core, .1, .285, .092, lid=.36, tilt=-24, skin='#d58ab4', low=.3, size=.56, look=(0, 8), iris='#7a4ad0')
    b += mouth(core, .07, .05, .135, lift=-1., tongue='#ff7f9a')
    for s in (1, -1): # the tears
        b += lathe([(0, 0), (.028, .02), (.03, .045), (.014, .085), (0, .11)], 7, '#4ac6ff', 'Eye').at(s * .15, .27, .14 if s > 0 else .06)
        b += tube([(s * .115, .285, .235), (s * .15, .29, .17)], [.012, .02], 5, '#4ac6ff', 'Eye')
    for i, (x, y, L) in enumerate(((.0, 0, .26), (.05, .03, .2), (-.05, -.01, .22))): b += tube([(x * .5, y * .5, .55), (x * 1.6, y, .55 + L * .55), (x * 3.4, y * 2, .55 + L)], [.028, .024, .004], 5, ['#5fae4a', '#7fc75a', '#4a9440'][i], 'Leaf')
    for i in range(6): b += tube([(.1 * math.sin(i), .1 * math.cos(i), .03), (.16 * math.sin(i * 1.05), .16 * math.cos(i * 1.05), .0)], [.016, .005], 4, '#e8d8b0', 'Leaf')
    m.add('Body', b)


@enemy('pea_podder', .92, 'waddle')
def _(m):
    c, pea, gr = '#6b3aa8', '#a8e04a', '#3f8f4a'
    # a purple pod, unzipped down the front, with the crew looking out
    b = None
    for s in (1, -1): b = tube([(s * .02, 0, .12), (s * .12, -.0, .24), (s * .16, -.01, .46), (s * .135, 0, .68), (s * .05, .02, .86), (s * .0, .05, .95)], [(.05, .06), (.075, .12), (.08, .15), (.075, .13), (.05, .07), (.01, .01)], 7, c, 'Leaf', up=(0, 1, 0)) + b
    b += tube([(0, -.1, .13), (0, -.13, .46), (0, -.08, .84)], [(.1, .05), (.17, .07), (.07, .05)], 7, dark(c, .2), 'Leaf', up=(0, 1, 0))
    b.paint(lambda x, y, z, o: '#c79bff' if y > .085 and abs(x) > .07 else None)
    zs = ((.24, .082), (.4, .1), (.575, .098), (.735, .075))
    for i, (z, r) in enumerate(zs):
        p = ball(r, 9, 7, [pea, '#c2ef6a'][i % 2]).at(0, .07, z)
        b += p
        if i == 2: b += sum((eye((s * .042, .145, z + .025), .038, lid=.4, tilt=30, skin='#6fae2a', size=.55, side=s, seg=8) for s in (1, -1)), None) + mouth(p, .035, .02, z - .03, lift=-.5)
        elif i == 1: b += sum((eye((s * .045, .15, z + .02), .044, (0, 0), lid=.1, skin='#8fcf3a', size=.6, side=s, seg=8) for s in (1, -1)), None) + mouth(p, .03, .035, z - .03, lift=.1)
        elif i == 3: b += sum((eye((s * .034, .125, z + .015), .03, lid=.48, tilt=-15, skin='#6fae2a', size=.6, side=s, seg=8) for s in (1, -1)), None)
        else: b += eye((0, .135, z + .015), .046, lid=.2, skin='#6fae2a', size=.6, side=1, seg=8)
    b += tube([(0, .05, .93), (.02, .0, 1.02), (.1, -.02, 1.06), (.15, 0, 1.0), (.1, .02, .96)], [.022, .018, .014, .011, .006], 5, gr, 'Leaf')
    b += calyx(5, .03, .13, gr, .93, droop=.7, w=.045)
    m.add('Body', b, (0, 0, .15))
    m.both('Arm', tube([(.18, .02, .5), (.3, .08, .54), (.36, .14, .46), (.31, .19, .42)], [.02, .017, .014, .008], 5, gr, 'Leaf') + blade([(.27, .06, .53), (.35, .04, .62), (.42, .05, .66)], [.012, .045, 0], .015, '#5fbf5a', 'Leaf'), (.18, .02, .5))
    g = None
    for a in (20, 80, 150): g = tube([(.05, 0, .16), (.05 + .09 * math.sin(math.radians(a)), .11 * math.cos(math.radians(a)), .11), (.05 + .15 * math.sin(math.radians(a)), .19 * math.cos(math.radians(a)), .01)], [.032, .026, .012], 5, gr, 'Leaf') + g
    m.both('Leg', g, (.05, 0, .16))


@enemy('corn_cannoneer', .98, 'march')
def _(m):
    y1, y2, gr, tin = '#ffd23a', '#f5a623', '#3f8f4a', '#8d93b8'
    b = lathe([(0, .16), (.12, .17), (.165, .23), (.18, .3), (.187, .37), (.188, .44), (.185, .51), (.18, .58), (.17, .65), (.152, .72), (.125, .79), (.08, .85), (0, .87)], 16, y1, 'Leaf', smooth=False)
    b.c = [rgb(['#ffd23a', '#ffbe2a', y2][(i % 16 * 2 + i // 16) % 3]) for i in range(len(b.f))]
    for i in range(6): # the husk, worn as a greatcoat
        a = math.radians(48 + 264 * i / 5); d = Vector((math.sin(a), math.cos(a), 0)); u = Vector((0, 0, 1))
        b += blade([d * .12 + u * .15, d * .2 + u * .28, d * .215 + u * .48, d * .27 + u * .64], [.07, .115, .105, 0], .025, gr if i % 2 else '#6bb553', 'Leaf', up=d)
    for x, yy, z, r in ((0, .01, .9, .075), (.07, .03, .87, .055), (-.07, .02, .87, .06), (.02, -.06, .89, .06), (-.02, .06, .93, .045)): b += ball(r, 6, 5, '#fff6dc', 'Leaf', smooth=False).lumpy(.035, 12, x * 50).at(x, yy, z)
    b += eyes(b, .08, .64, .07, lid=.36, tilt=22, skin='#c97a12', size=.5, sink=.15)
    b += tube([(-.12, .165, .53), (-.05, .2, .55), (0, .2, .535), (.05, .2, .55), (.12, .165, .53)], [.012, .032, .02, .032, .012], 6, '#f4e4b0', 'Leaf')
    m.add('Body', b, (0, 0, .2))
    # a mortar cooked up from a tin, a pan lid and somebody's kettle
    d = Vector((.18, 1, .55)).normalized()
    q = cyl(.095, .4, 10, .015, tin, 'Metal', r2=.105) + torus(.105, .02, 12, 4, '#6a6f96', 'Metal').at(0, 0, .39) + cyl(.085, .01, 10, 0, '#2a2030', 'Metal').at(0, 0, .393) + torus(.102, .016, 12, 4, '#d9493a', 'Metal').at(0, 0, .14)
    for i in range(5): q += ball(.045, 6, 5, '#fff6dc', 'Leaf', smooth=False).lumpy(.03, 14, i).at(.05 * math.sin(i * 1.3), .05 * math.cos(i * 1.3), .4 + .02 * (i % 2))
    can = q.at(0, 0, -.16).aim(d).at(.33, .02, .52)
    can += tube([(.33, -.08, .42), (.33, -.19, .4), (.35, -.21, .48)], [.016, .014, .012], 5, '#e8d8b0', 'Leaf') + ball(.032, 6, 4, '#ff8a24', 'Leaf').at(.35, -.21, .5)
    arm(m, 1, (.17, 0, .5), (.29, .17, .43), .035, .032, gr, (.27, .05, .4), .055, '#f7ead0', role='Leaf', hrole='Leaf', item=can)
    arm(m, -1, (.17, 0, .5), (.26, .16, .52), .035, .032, gr, (.28, .02, .42), .055, '#f7ead0', role='Leaf', hrole='Leaf')
    boots(m, .08, .2, .045, gr, '#5a3a2a', foot=(.075, .115, .08))


@enemy('pumpkin_knight', 1.3, 'stomp')
def _(m):
    o, dk, gr, me, gl = '#f07a1a', '#b84a12', '#2f7040', '#575c84', '#ffe45a'
    def gourd(r, h, c, n=8, seg=24):
        g = lathe([(0, .06), (.55, 0), (.92, .22), (1, .5), (.9, .78), (.5, .98), (0, .9)], seg, c)
        g.map(lambda x, y, z: (x * (1 - .11 * abs(math.sin(n / 2 * math.atan2(y, x))) ** 6), y * (1 - .11 * abs(math.sin(n / 2 * math.atan2(y, x))) ** 6), z))
        return g.scale(r, r, h)
    b = lathe([(.1, .34), (.2, .36), (.24, .5), (.27, .68), (.2, .8), (.1, .84)], 12, me, 'Metal', sy=.78)
    # rind plates, still curved from the fruit they were cut from
    for z, r, cc in ((.45, .235, dk), (.57, .265, o), (.69, .28, o)): b += lathe([(r, z - .075), (r * 1.06, z), (r * .97, z + .07)], 12, cc, 'Leaf', sy=.8, caps=False)
    b += cyl(.215, .055, 12, .012, '#5a3424', 'Leaf').scale(1, .82, 1).at(0, 0, .37) + box(.09, .03, .08, .01, gl, 'Metal').at(0, .185, .36)
    for i in range(7): # leaf tabard and cape
        u = -1 + i / 3
        b += blade([(u * .2, -.16, .82), (u * .3, -.27, .5), (u * .34, -.31, .22)], [.06, .085, 0], .025, gr if i % 2 else '#4f9a4a', 'Leaf', up=(0, 1, 0))
    b += blade([(0, .2, .4), (0, .24, .26), (0, .22, .12)], [.075, .08, 0], .02, gr, 'Leaf', up=(0, 1, 0))
    m.add('Body', b, (0, 0, .38))
    h = gourd(.27, .4, o).at(0, .03, .82)
    face = h.copy()
    for s in (1, -1):
        h += band(face, [(s * .05, -.015), (s * .11, .03), (s * .175, .06)], [(s * .05, -.03), (s * .11, -.03), (s * .175, -.015)], (0, 1.05), gl, 'Glow', lift=.012)
    for i in range(5): h += band(face, [(-.018, .045), (0, .045), (.018, .045)], [(-.018, -.045), (0, -.045), (.018, -.045)], ((i - 2) * .058, .935 + .012 * abs(i - 2)), gl, 'Glow', lift=.012, rows=1)
    h += tube([(-.16, .31, .995), (-.05, .33, 1.0), (.05, .33, 1.0), (.16, .31, .995)], .017, 5, dk, 'Leaf')
    h += tube([(0, .03, 1.18), (.0, 0, 1.28), (.07, -.05, 1.35)], [.06, .04, .05], 7, '#6b8f3a', 'Leaf') + calyx(5, .05, .13, gr, 1.2, droop=.5, w=.05).at(0, .03, 0)
    h += tube([(.03, .02, 1.21), (.14, .06, 1.27), (.2, .1, 1.2), (.17, .13, 1.14), (.22, .16, 1.1)], [.014, .013, .012, .01, .006], 4, '#8fcf5a', 'Leaf')
    m.add('Head', h, (0, .02, .86))
    pad = gourd(.155, .2, dk, 6, 18)
    # a lance grown from a vine with a paring-knife point; a slice of himself for a shield
    lance = lathe([(.0, .3), (.035, .32), (.035, .5), (.15, .52), (.155, .55), (.085, .6), (.07, .85), (.045, 1.15), (.0, 1.5)], 9, '#6b8f3a', 'Leaf', smooth=True)
    lance.paint(lambda x, y, z, o: '#dfe4f7' if z > 1.15 else (dk if .5 < z < .57 else None))
    for k in range(9):
        a0, a1 = k * 80, (k + 1) * 80; z0, z1 = .6 + k * .06, .6 + (k + 1) * .06
        rr = lambda z: .088 - (z - .6) * .078
        lance += tube([(rr(z) * math.cos(math.radians(a)), rr(z) * math.sin(math.radians(a)), z) for a, z in ((a0, z0), ((a0 + a1) / 2, (z0 + z1) / 2), (a1, z1))], .014, 4, '#a6cc52', 'Leaf', (.3, .3))
    lance = lance.at(0, 0, -.44).rot(x=-14, y=10).at(.47, .15, .55)
    arm(m, 1, (.27, 0, .74), (.47, .14, .55), .065, .055, me, (.42, -.02, .56), .08, dk, role='Metal', hrole='Leaf', item=lance + pad.copy().rot(y=20).at(.3, 0, .7))
    sh = plate(o_ellipse(.23, .27, 14), .06, .02, dk, 'Leaf', edge='#3a7a3f') + plate(o_ellipse(.17, .21, 12), .03, .01, '#ffb347', 'Leaf').at(0, .04, 0) + plate(o_ellipse(.07, .1, 10), .03, .01, '#ffe0a0', 'Leaf').at(0, .06, 0)
    for i in range(5): sh += ball((.014, .01, .024), 5, 4, '#fff6dc', 'Leaf').rot(y=72 * i).at(.045 * math.sin(i * 1.257), .078, .06 * math.cos(i * 1.257))
    arm(m, -1, (.27, 0, .74), (.38, .24, .56), .065, .055, me, (.42, .02, .56), .075, dk, role='Metal', hrole='Leaf', item=sh.rot(z=18).at(-.4, .32, .56) + pad.copy().rot(y=-20).at(-.3, 0, .7))
    legs(m, .13, .38, .08, .065, me, foot=(.105, .165, .11), fc=dk, role='Metal', frole='Leaf', footx=.15, extra=ball((.085, .07, .08), 8, 5, o, 'Leaf').at(.145, .05, .24))


@enemy('melon_king', 1.72, 'stomp')
def _(m):
    g1, g2, red, wh, gold = '#2f8f4a', '#125a3a', '#f23a52', '#eafbd0', '#ffc62e'
    R = .62
    b = ball((R, R * .94, R * .96), 24, 12, g1).at(0, 0, .84)
    b.c = [rgb(g2 if i % 24 % 4 == (0 if i // 24 % 4 < 2 else 1) or (i % 24 % 4 == 1 and i // 24 % 2) else ('#7cc25a' if i % 24 % 4 == 3 else g1)) for i in range(len(b.f))]
    # the cap of rind is gone already: flesh, seeds and a jagged edge
    top = b.v[:, 2].max()
    keep = [i for i, f in enumerate(b.f) if b.v[list(f)].mean(0)[2] < 1.2]
    b.f, b.c, b.m, b.s = [[q[i] for i in keep] for q in (b.f, b.c, b.m, b.s)]
    b += ball((R * .9, R * .85, R * .8), 18, 9, red).at(0, 0, .87)
    for i in range(12):
        a = TAU * i / 12; d = Vector((math.sin(a), math.cos(a) * .95, 0)); u = Vector((0, 0, 1))
        zt = 1.3 + (.1 if i % 3 == 0 else -.02 if i % 3 == 1 else .04)
        b += blade([d * .53 + u * 1.12, d * .5 + u * 1.2, d * .43 + u * zt], [.16, .14, 0], .06, wh if i % 2 else '#cdebA0', up=d)
    for i in range(9):
        a = TAU * i / 9 + .3; r = .33 if i % 2 else .2
        b += ball((.022, .022, .04), 5, 4, '#3a1a1f').at(r * math.sin(a), r * math.cos(a), 1.5 - r * r * 1.35 + .05)
    big = ball((R, R * .94, R * .96), 24, 12).at(0, 0, .84)
    b += eyes(big, .2, 1.02, .135, lid=.4, tilt=20, skin=g2, size=.42, iris='#ffb52e', sink=.25)
    b += mouth(big, .33, .19, .8, lift=.42, c='#8f1230', line='#d8ef8a', tongue='#ff8fa0', n=13)
    q = big
    for i in range(6): # teeth like melon seeds
        u = -.82 + 1.64 * i / 5
        h = q.front(u * .33, .8 + .42 * .19 * u * u)
        if h: b += ball((.032, .02, .055), 6, 5, '#fff8e2').at(h[0].x, h[0].y + .015, h[0].z - .045)
    # crown and a cape with a seeded trim
    for i in range(7):
        a = TAU * i / 7; d = Vector((math.sin(a), math.cos(a), 0)); u = Vector((0, 0, 1))
        b += blade([d * .2 + u * 1.5, d * .235 + u * 1.62, d * .25 + u * 1.76], [.09, .075, 0], .03, gold, 'Metal', up=d, ends=(0, 0)) + ball(.028, 6, 4, red if i % 2 else '#5ad0ff', 'Metal').at(*(d * .252 + u * 1.77))
    b += lathe([(.2, 1.44), (.225, 1.47), (.225, 1.56), (.2, 1.58)], 14, gold, 'Metal')
    for i in range(7):
        u = -1 + i / 3
        b += blade([(u * .4, -.45, 1.16), (u * .55, -.68, .7), (u * .62, -.8, .2)], [.12, .16, .15], .04, '#b3203f' if i % 2 else '#d92f4a', up=(0, 1, 0), ends=(0, .1))
    b += tube([(-.52, -.22, 1.14), (-.3, -.5, 1.2), (0, -.58, 1.2), (.3, -.5, 1.2), (.52, -.22, 1.14)], .07, 7, '#fff6e6')
    m.add('Body', b, (0, 0, .3))
    sc = tube([(.86, .3, .12), (.84, .3, 1.2)], .03, 7, gold, 'Metal') + dome((.15, .15, .13), 12, 4, gold, 'Metal').rot(x=180).at(.84, .3, 1.36) + ball(.12, 10, 7, red).at(.84, .3, 1.37)
    for i in range(4): sc += ball((.012, .012, .02), 5, 4, '#3a1a1f').at(.84 + .06 * math.sin(i * 1.6), .3 + .06 * math.cos(i * 1.6), 1.47)
    arm(m, 1, (.56, .05, .98), (.84, .3, .74), .085, .07, g2, (.82, .02, .8), .12, '#fff6e6', item=sc, cuff=gold)
    arm(m, -1, (.56, .05, .98), (.72, .3, .52), .085, .07, g2, (.84, .0, .74), .12, '#fff6e6', cuff=gold)
    legs(m, .24, .36, .13, .1, g2, foot=(.16, .24, .15), fc=red, footx=.26, footy=.02)
