"""Atlantic Deep: coral, orange, pink, yellow against blue-green."""
from bodies import *


def fin(pts, w, c, tip=None, up=(1, 0, 0), t=.022, m='Skin'):
    g = blade(pts, w, t, c, m, up=up, ends=(0, 0))
    if tip: g.paint(lambda x, y, z, o: None)
    return g


@enemy('puffer', .68, 'hover', hover=.35)
def _(m):
    c, bl, sp = '#ffb52e', '#fff1d0', '#ff6a3a'
    b = ball((.29, .28, .27), 14, 9, c).at(0, 0, .33)
    b.paint(lambda x, y, z, o: bl if z < .28 else ('#e8842a' if z > .52 else None))
    body = b.copy()
    for i in range(22): # spines
        a = 2.399 * i; z = 1 - 2 * (i + .5) / 22
        d = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z))
        if d.y > .72: continue
        b += cone(.03, .11, 5, sp).aim(d).at(d.x * .28, d.y * .27, .33 + d.z * .26)
    for s, lk, sz in ((1, (-22, 0), .4), (-1, (24, 6), .5)): b += eye((s * .13, .19, .43), .1, lk, lid=.14, tilt=-8, skin='#e8842a', size=sz, side=s)
    b += torus(.06, .035, 10, 5, '#ff7fae').rot(x=90).scale(1.15, 1, .8).at(0, .275, .27) + ball((.045, .02, .03), 7, 4, '#5a1430').at(0, .28, .27)
    for s in (1, -1): b += ball((.05, .02, .035), 7, 4, '#ff9a6a').at(s * .17, .215, .3)
    m.add('Body', b, (0, 0, .33))
    for s in (1, -1):
        w = blade([(s * .26, -.02, .32), (s * .36, -.06, .35), (s * .45, -.1, .33)], [.04, .1, .06], .02, sp, up=(0, 1, .2))
        m.add('WingR' if s > 0 else 'WingL', w, (s * .26, -.02, .32))
    t = tube([(0, -.24, .33), (0, -.32, .33)], [.07, .045], 7, c) + blade([(0, -.32, .33), (0, -.4, .36), (0, -.49, .46)], [.03, .06, .02], .02, sp, up=(1, 0, 0)) + blade([(0, -.32, .33), (0, -.4, .3), (0, -.48, .22)], [.03, .06, .02], .02, sp, up=(1, 0, 0))
    m.add('Tail', t, (0, -.26, .33))


@enemy('reef_crab', .64, 'sidestep')
def _(m):
    c, lt, dk = '#ff5a3a', '#ffc27a', '#b02a3a'
    b = lathe([(.0, .15), (.25, .16), (.34, .24), (.31, .33), (.19, .4), (0, .42)], 14, c, 'Shell', sy=.72)
    b.paint(lambda x, y, z, o: lt if z < .21 else None)
    for x, y, r in ((-.2, .02, .05), (.12, -.1, .045), (.22, .04, .04)): b += torus(r, r * .4, 8, 4, lt, 'Shell').at(x, y, .375 - abs(x) * .15)
    # a garden on its back: pink coral, a tube sponge, a purple anemone
    for pts, r in (([(0, -.08, .38), (-.02, -.09, .55), (-.1, -.1, .68)], .03), ([(-.015, -.09, .5), (.06, -.08, .6), (.05, -.08, .72)], .024), ([(-.06, -.095, .6), (-.0, -.12, .7), (.0, -.12, .76)], .02)): b += tube(pts, [r, r * .85, r * .8], 5, '#ff8fc4', 'Shell')
    for x, h in ((-.19, .14), (-.13, .2), (-.23, .1)): b += lathe([(.03, .33), (.036, .34 + h), (.022, .335 + h), (.018, .3 + h)], 7, '#ffd23a', 'Shell', caps=False).at(x, -.07, 0)
    b += cyl(.05, .08, 8, .01, '#a86af0', 'Shell').at(.16, -.03, .34) + fan(7, lambda i, a: tube([(.03, 0, .41), (.06, 0, .47), (.05, 0, .52)], [.012, .012, .008], 4, '#d9a8ff', 'Shell').rot(z=a)).at(.16, -.03, 0)
    b += mouth(ball((.34, .245, .13), 14, 8).at(0, 0, .28), .09, .04, .27, lift=-.5, blocks=4)
    for s in (1, -1):
        b += tube([(s * .08, .17, .36), (s * .1, .22, .46), (s * .11, .22, .53)], [.026, .022, .03], 6, c, 'Shell') + eye((s * .11, .235, .565), .066, lid=.36, tilt=20, skin=dk, size=.5, side=s)
    m.add('Body', b, (0, 0, .24))
    def claw(k): # opening upward
        g = ball((.085 * k, .11 * k, .1 * k), 9, 6, c, 'Shell')
        g += tube([(0, .06 * k, .05 * k), (0, .2 * k, .13 * k), (0, .3 * k, .06 * k)], [(.05 * k, .045 * k), (.045 * k, .045 * k), (.005, .005)], 6, c, 'Shell') + tube([(0, .06 * k, -.05 * k), (0, .18 * k, -.07 * k), (0, .27 * k, .0)], [(.045 * k, .035 * k), (.035 * k, .03 * k), (.005, .005)], 6, dk, 'Shell')
        for i in range(2): g += cone(.018 * k, .05 * k, 4, '#fff1dc', 'Shell').rot(x=180).at(0, (.14 + .08 * i) * k, .09 * k)
        return g
    m.add('ArmR', tube([(.28, .1, .26), (.42, .18, .24), (.44, .26, .32)], [.04, .045, .05], 6, dk, 'Shell') + claw(1.45).rot(x=18, z=14).at(.44, .32, .37), (.28, .1, .26))
    m.add('ArmL', tube([(-.28, .1, .26), (-.4, .18, .22), (-.4, .26, .26)], [.035, .035, .035], 6, dk, 'Shell') + claw(.8).rot(x=10, z=-18).at(-.4, .29, .28), (-.28, .1, .26))
    buglegs(m, dk, .24, .26, .2, (.02, -.06, -.13), (.06, -.1, -.26), .03, .08)


@enemy('jelly_drifter', .95, 'hover', hover=.3)
def _(m):
    c, lt, y = '#ff5fa8', '#ffc3e0', '#fff04a'
    b = lathe([(.17, .5), (.3, .47), (.345, .52), (.34, .62), (.28, .76), (.16, .86), (0, .895)], 16, c)
    b.paint(lambda x, y, z, o: lite(c, .35) if z > .8 else ('#c9358a' if z < .5 else None))
    b.map(lambda x, y, z: (x, y, z + (.022 * math.cos(8 * math.atan2(y, x)) if z < .56 else 0)))
    q = b.copy()
    # lightning, worn as war paint
    for a in range(5):
        an = math.radians(72 * a + 36); d = Vector((math.sin(an), math.cos(an), 0))
        for (u0, z0), (u1, z1), w in (((.0, .8), (.14, .69), .035), ((.14, .69), (-.06, .67), .03), ((-.06, .67), (.07, .55), .03)):
            p = []
            for u, z in ((u0, z0), (u1, z1)):
                e = Matrix.Rotation(-u, 3, 'Z') @ d
                k = q.hit(e * 3 + Vector((0, 0, z)), -e)
                p.append(k[0] + k[1] * .008 if k else e * .3 + Vector((0, 0, z)))
            b += blade(p, [w, w * .55], .014, y, 'Glow', up=d, ends=(0, 0))
    b += eyes(q, .105, .6, .075, lid=.46, tilt=-8, skin='#c9358a', size=.55) + mouth(q, .035, .02, .53, lift=.6)
    b += ball((.17, .17, .09), 10, 5, lt).at(0, 0, .5)
    for i in range(5): # frilly arms
        a = TAU * i / 5; x, yy = .09 * math.sin(a), .09 * math.cos(a)
        b += blade([(x, yy, .48), (x * 1.7, yy * 1.7, .36), (x * .9, yy * .9, .24), (x * 1.6, yy * 1.6, .1)], [.05, .06, .045, 0], .025, lt if i % 2 else '#ff9acb', up=(math.cos(a), -math.sin(a), 0))
    m.add('Body', b, (0, 0, .6))
    for tag, off in (('ArmR', 0), ('ArmL', 1)): # stinging strings, in two sets so they can swing apart
        g = None
        for i in range(4):
            a = TAU * (2 * i + off) / 8 + .3; d = Vector((math.sin(a), math.cos(a), 0)); n = Vector((d.y, -d.x, 0))
            p = [d * .27 + Vector((0, 0, .5)), d * .29 + n * .05 + Vector((0, 0, .36)), d * .26 - n * .05 + Vector((0, 0, .2)), d * .3 + n * .03 + Vector((0, 0, .04))]
            g = tube(p, [.016, .015, .013, .012], 4, '#c9358a') + ball(.026, 5, 4, y, 'Glow').at(*p[-1]) + g
        m.add(tag, g, (0, 0, .5))


@enemy('moray_eel', .61, 'slither')
def _(m):
    c, sp, cr, fr = '#ffd23a', '#6a2a8a', '#fff1c8', '#ff5a6a'
    h = tube([(0, .1, .46), (0, .22, .485), (0, .36, .48), (0, .5, .455), (0, .56, .45)], [(.08, .09), (.1, .1), (.09, .065), (.06, .04), (.025, .02)], 9, c)
    j = tube([(0, .16, .4), (0, .3, .34), (0, .42, .28), (0, .49, .26)], [(.07, .04), (.08, .035), (.055, .028), (.02, .015)], 8, c)
    h += j + tube([(0, .2, .425), (0, .34, .395), (0, .45, .375)], [(.07, .045), (.06, .06), (.03, .05)], 7, '#8f1a4a')
    for i in range(4):
        for s in (1, -1): h += cone(.014, .06, 4, '#ffffff').rot(x=175).at(s * (.075 - .014 * i), .32 + .06 * i, .435 - .003 * i) + cone(.013, .05, 4, '#ffffff').at(s * (.068 - .014 * i), .28 + .055 * i, .345 - .02 * i)
    h += eyes(tube([(0, .1, .46), (0, .22, .485), (0, .36, .48), (0, .5, .455)], [(.08, .09), (.1, .1), (.09, .065), (.06, .04)], 9), .05, .53, .052, c='#d8fff4', lid=.2, tilt=24, skin=sp, size=.32).at(0, -.03, .01)
    for x, y, z, r in ((.075, .2, .54, .022), (-.08, .24, .5, .025), (.09, .15, .45, .025), (-.05, .14, .56, .02)): h += ball((r, r, r * .7), 6, 4, sp).at(x, y, z)
    m.add('Head', h, (0, .12, .46), '')
    path = [(0, .12, .45), (.0, .02, .34), (.05, .0, .18), (.1, -.1, .1), (-.02, -.26, .1), (-.2, -.36, .1), (-.16, -.5, .1), (.04, -.6, .09), (.12, -.74, .08)]
    def deco(i, p, d, r):
        u = Vector((0, 0, 1)) - d * d.z
        u = u.normalized() if u.length > .3 else Vector((0, -1, 0))
        g = blade([p + d * .1 + u * r * .7, p + u * (r + .07), p - d * .1 + u * r * .7], [.03, .05, .03], .014, fr, up=d.cross(u))
        s = d.cross(u)
        for k, e in ((1, .5), (-1, .7), (1, -.2)): g += ball((.03, .03, .02), 6, 4, sp).aim(s * k + u * e).at(*(p + (s * k + u * e).normalized() * r * 1.06 + d * .03 * k))
        return g
    serpent(m, path, lambda u: .1 - .03 * u - .045 * max(0, u - .7) / .3, 7, lambda i: c, cr, 8, deco=deco, per=2)


@enemy('siren', 1.0, 'glide')
def _(m):
    sk, hair, tl, pearl, kelp = '#ffcfa8', '#ff5f8a', '#ff9a2e', '#fff6ff', '#8a3fb0'
    # walks on a curled tail; the hair is a borrowed jellyfish and the megaphone a whelk
    t = tube(spline([(0, 0, .52), (0, .03, .36), (0, .06, .2), (.02, .0, .08), (.1, -.14, .055), (.22, -.24, .06), (.36, -.2, .12)], 9), [(.1, .085), (.15, .13), (.145, .13), (.115, .095), (.08, .06), (.05, .045), (.035, .03)], 9, tl)
    t.paint(lambda x, y, z, o: mix(tl, '#ffe07a', .6) if int(z * 22) % 2 and z > .1 else None)
    t += blade([(.35, -.2, .12), (.44, -.14, .22), (.46, -.06, .36)], [.03, .075, 0], .02, hair, up=(0, 1, 0)) + blade([(.35, -.2, .12), (.47, -.22, .17), (.58, -.26, .24)], [.03, .075, 0], .02, hair, up=(0, 1, .4))
    m.add('Tail', t, (0, 0, .5), 'Body')
    b = lathe([(.09, .46), (.1, .5), (.085, .58), (.12, .68), (.05, .75), (.045, .8)], 10, sk, sy=.8)
    b += lathe([(.112, .47), (.11, .52), (.1, .58), (.13, .67), (.1, .71)], 10, kelp, 'Leaf', sy=.84, caps=False)
    for i in range(6):
        a = TAU * i / 6; b += blade([(.1 * math.sin(a), .085 * math.cos(a), .5), (.17 * math.sin(a), .15 * math.cos(a), .42), (.18 * math.sin(a), .16 * math.cos(a), .34)], [.03, .045, 0], .012, kelp if i % 2 else '#b06ad8', 'Leaf', up=(math.sin(a), math.cos(a), 0))
    b += torus(.082, .02, 9, 4, pearl).scale(1, .85, 1).at(0, .005, .735) + ball(.03, 6, 4, '#2fc4b8').at(0, .085, .72)
    m.add('Body', b, (0, 0, .5))
    h = ball((.125, .115, .13), 11, 7, sk).at(0, .02, .88)
    q = h.copy()
    h += eyes(q, .055, .895, .05, lid=.44, tilt=10, skin='#a83a8a', size=.55, iris='#2fc4b8')
    h += torus(.026, .012, 7, 3, '#d92f5a').rot(x=90).at(0, .135, .82) + ball((.02, .008, .02), 6, 3, '#5a1430').at(0, .135, .82)
    for s in (1, -1): h += blade([(s * .11, .0, .87), (s * .19, -.02, .9), (s * .25, -.03, .97)], [.03, .055, .0], .014, tl, up=(0, 1, 0))
    h += dome((.17, .165, .13), 12, 4, hair).at(0, -.01, .94) + torus(.165, .022, 11, 3, '#ffb0c8').scale(1, .97, 1).at(0, -.01, .945)
    for i in range(7):
        a = math.radians(70 + 220 * i / 6); x, yy = .15 * math.sin(a), .15 * math.cos(a) - .01
        h += tube([(x, yy, .94), (x * 1.35, yy * 1.35, .8), (x * 1.15, yy * 1.2, .66), (x * 1.55, yy * 1.5, .53 + .05 * (i % 2))], [.036, .036, .03, 0], 4, hair if i % 2 else '#ff86a8')
    h += plate(o_star(.07, .032), .03, .008, '#ffd23a').rot(x=30, z=30).at(-.1, .1, 1.02)
    m.add('Head', h, (0, 0, .76))
    d = Vector((-.25, 1, .1)).normalized()
    sh = lathe([(0, -.16), (.035, -.06), (.055, .03), (.12, .17), (.05, .08)], 9, '#ffe0a8', caps=False)
    for i in range(2): sh += torus(.036 + .03 * i, .014, 7, 3, '#ff9a6a').at(0, 0, -.06 + .11 * i)
    arm(m, 1, (.11, 0, .68), (.13, .2, .74), .03, .024, sk, (.2, .06, .58), .04, sk, thumb=False, seg=6, item=sh.aim(d).at(.09, .27, .8))
    arm(m, -1, (.11, 0, .68), (.29, .05, .75), .03, .024, sk, (.22, .03, .6), .04, sk, thumb=False, seg=6)


@enemy('drowned_sailor', 1.0, 'shamble')
def _(m):
    sk, wh, rd, nv, sw = '#c9a8e8', '#fff6ea', '#f03a3a', '#6a2a5a', '#ffb52e'
    b = lathe([(0, .2), (.17, .21), (.225, .33), (.21, .47), (.13, .59), (0, .61)], 12, wh, 'Leaf', sy=.88)
    b.paint(lambda x, y, z, o: rd if (.27 < z < .3 or .4 < z < .47) else None)
    # the lifebuoy worked, eventually
    r = torus(.265, .075, 16, 7, wh, 'Leaf').scale(1, .92, 1)
    r.paint(lambda x, y, z, o: rd if (math.degrees(math.atan2(y, x)) + 22) % 90 < 45 else None)
    b += r.rot(x=8).at(0, 0, .35)
    for s in (1, -1): b += blade([(s * .02, .12, .57), (s * .06, .19, .5), (s * .07, .2, .43)], [.02, .045, 0], .02, nv, 'Leaf', up=(0, 1, 0))
    b += tube([(-.16, .12, .55), (-.05, .2, .5), (.05, .22, .42), (.12, .27, .45), (.17, .28, .36)], [.012, .03, .025, .03, .005], 4, '#c23a7a', 'Leaf')
    m.add('Body', b, (0, 0, .22))
    h = ball((.165, .15, .15), 11, 7, sk).at(0, .02, .73)
    h += ball((.12, .09, .07), 9, 5, sk).at(0, .07, .66)
    h += eye((-.07, .14, .755), .062, (4, 6), lid=.4, tilt=-14, skin='#a07acb', size=.36, side=-1) + eye((.075, .14, .75), .055, (-10, -8), lid=.2, tilt=-8, skin='#a07acb', size=.3, side=1)
    h += ball((.045, .04, .04), 7, 5, '#ff8fa0').at(0, .185, .7) + mouth(ball((.14, .13, .09), 9, 6).at(0, .05, .66), .06, .04, .645, lift=-.6, c='#4a1a4a')
    # cap with a lodger
    h += lathe([(.13, .82), (.18, .845), (.19, .9), (.17, .92), (.12, .9)], 12, wh, 'Leaf').rot_about((0, 0, .85), x=-4, y=10) + torus(.135, .02, 12, 4, nv, 'Leaf').rot(y=10).at(0, 0, .835)
    h += blade([(0, .13, .87), (.0, .19, .97), (0, .15, 1.03)], [.03, .03, .0], .012, nv, 'Leaf', up=(1, 0, 0))
    h += fan(5, lambda i, a: blade([(0, 0, 0), (0, 0, .05), (0, 0, .1)], [.03, .03, .0], .025, sw, up=(0, 1, 0)).rot(y=a)).rot(x=-60).at(-.08, .06, .94)
    m.add('Head', h, (0, 0, .6))
    an = tube([(0, 0, .1), (0, 0, -.2)], .022, 6, '#8d5a7a', 'Metal') + torus(.035, .013, 8, 4, '#8d5a7a', 'Metal').rot(x=90).at(0, 0, .13) + tube([(-.07, 0, .05), (.07, 0, .05)], .016, 5, '#8d5a7a', 'Metal')
    an += tube([(-.15, 0, -.08), (-.1, 0, -.18), (0, 0, -.22), (.1, 0, -.18), (.15, 0, -.08)], [.012, .026, .032, .026, .012], 6, '#8d5a7a', 'Metal') + cone(.035, .07, 4, '#8d5a7a', 'Metal').at(.15, 0, -.1) + cone(.035, .07, 4, '#8d5a7a', 'Metal').at(-.15, 0, -.1) + ball(.03, 6, 4, sw, 'Metal').at(.05, .02, -.2)
    arm(m, 1, (.19, 0, .52), (.36, .14, .4), .055, .045, wh, (.33, .0, .46), .06, sk, role='Leaf', hrole='Skin', item=an.rot(x=10, z=20).at(.37, .17, .26))
    arm(m, -1, (.19, 0, .52), (.33, .2, .56), .055, .045, wh, (.32, .02, .44), .06, sk, role='Leaf', hrole='Skin')
    legs(m, .1, .23, .075, .065, nv, foot=(.085, .13, .07), fc=sk, role='Leaf', frole='Skin')


@enemy('octo_brawler', .92, 'waddle')
def _(m):
    c, lt, sh = '#f0433a', '#ffc08a', '#ffe07a'
    b = soft([((0, -.06, .66), (.24, .25, .24), c), ((0, .03, .42), (.17, .16, .17), c)], .06, .085)
    b.paint(lambda x, y, z, o: dark(c, .15) if z > .82 else None)
    for x, y, z, r in ((.12, -.1, .88, .04), (-.14, -.05, .85, .05), (.2, -.12, .74, .035), (-.02, -.2, .86, .035)): b += ball((r, r, r * .6), 6, 4, '#ff8a5a').at(x, y, z)
    q = b.copy()
    b += eyes(ball((.22, .2, .2), 10, 7).at(0, -.02, .5), .1, .53, .09, lid=.4, tilt=30, skin=dark(c, .3), size=.46, slit=1.4, sink=.1)
    b += torus(.236, .032, 14, 4, '#3a4fc0', 'Leaf', sq=3).rot(x=-14).at(0, -.05, .68) + blade([(0, -.29, .74), (.08, -.4, .7), (.1, -.5, .62)], [.02, .04, .03], .012, '#3a4fc0', 'Leaf') + blade([(0, -.29, .74), (-.05, -.42, .76), (-.03, -.53, .72)], [.02, .04, .03], .012, '#5a70e0', 'Leaf')
    b += mouth(ball((.17, .17, .17), 10, 7).at(0, .03, .42), .06, .035, .4, lift=-.6, blocks=3)
    m.add('Body', b, (0, 0, .36))
    def shell(p, d, k=1.):
        n = 5
        v = [(0, .03, -.03), (0, -.012, -.03)]
        f, cc = [], []
        for i in range(2 * n + 1): # scalloped fan: ribs in front, a plain back
            q = math.radians(-78 + 156 * i / (2 * n)); r = .1 if i % 2 else .082
            v.append((r * math.sin(q), .0, r * math.cos(q) - .01))
            v.append((r * .55 * math.sin(q), .036 if i % 2 else .022, r * .55 * math.cos(q) - .01))
        for i in range(2 * n):
            i0, i1, i2, i3 = 2 + 2 * i, 3 + 2 * i, 4 + 2 * i, 5 + 2 * i
            for t in ((0, i3, i1), (i1, i3, i2), (i1, i2, i0), (1, i0, i2)): f.append(t); cc.append(rgb((sh if i // 1 % 2 else '#fff1c0') if t[0] != 1 else '#e8a04a'))
        g = G(v, [t[::-1] for t in f], sh, 'Shell', False); g.c = cc
        g += ball((.04, .028, .026), 6, 4, '#ff9a5a', 'Shell').at(0, .01, -.03)
        g.scale(k * 1.25); g.rot(x=-10)
        dd = Vector(d).normalized()
        return g.rot(z=math.degrees(math.atan2(-dd.x, dd.y))).at(*p)
    # eight arms, eight borrowed scallops: two pairs guard, two pairs walk
    for s, tag in ((1, 'R'), (-1, 'L')):
        a = tube(spline([(s * .13, .06, .38), (s * .3, .1, .3), (s * .42, .2, .36), (s * .34, .32, .5)], 7), [.06, .058, .05, .042, .036, .032, .02], 7, c) + shell((s * .33, .36, .5), (s * .3, 1, 0), 1.2)
        a += tube(spline([(s * .14, -.02, .38), (s * .36, -.04, .36), (s * .47, .0, .54), (s * .42, .1, .72)], 7), [.055, .052, .046, .04, .034, .028, .018], 7, dark(c, .08)) + shell((s * .43, .14, .72), (s * .5, 1, 0), 1.2)
        m.add('Arm' + tag, a, (s * .13, .03, .38))
        g = None
        for y0, x1, y1, xs, ys in ((.1, .22, .26, .3, .34), (-.1, .26, -.24, .38, -.32)):
            g = tube(spline([(s * .1, y0, .36), (s * (.1 + x1) * .6, (y0 + y1) / 2, .2), (s * x1, y1, .05), (s * xs, ys, .05), (s * (xs + .03), ys + .02, .13)], 8), [.07, .07, .062, .055, .046, .036, .026, .014], 7, c if y0 > 0 else dark(c, .08)) + shell((s * (x1 + .02), y1 + (.07 if y0 > 0 else -.02), .12), (s * .6, 1 if y0 > 0 else .2, 0), .95) + g
        m.add('Leg' + tag, g, (s * .08, 0, .34))


@enemy('hammer_shark', 1.0, 'hover', hover=.2)
def _(m):
    c, bl, st, dk = '#7a4fb8', '#ffd9d0', '#ff9a3a', '#4a2a7a'
    b = tube(spline([(0, -.62, .56), (0, -.42, .56), (0, -.1, .56), (0, .22, .56), (0, .46, .56)], 9), [(.05, .07), (.12, .15), (.24, .27), (.25, .27), (.17, .18)], 12, c, ends=(.3, .3))
    b.paint(lambda x, y, z, o: bl if z < .47 else None)
    # dorsal fin with a bite out of it, gill bars, old scars
    b += plate([(-.2, 0), (.2, 0), (.05, .17), (.0, .2), (.015, .27), (-.05, .3), (-.13, .42), (-.17, .22)], .06, .02, dk).rot(z=90).at(0, -.04, .8)
    for s in (1, -1):
        for k in range(3): b += blade([(s * .245, .2 - .07 * k, .66), (s * .262, .19 - .07 * k, .56), (s * .24, .2 - .07 * k, .47)], [.0, .018, 0], .012, dk, up=(s, 0, 0))
        b += blade([(s * .1, -.36, .47), (s * .2, -.44, .38), (s * .22, -.52, .34)], [.06, .05, 0], .025, dk, up=(0, 0, 1))
    b += tube([(-.19, -.2, .73), (-.16, -.08, .77)], .014, 4, bl)
    m.add('Body', b, (0, 0, .56))
    # the head really is a hammer: iron cheeks, bolted on
    h = box(.86, .26, .2, .07, c).at(0, .56, .46)
    h += box(.5, .28, .1, .04, bl).at(0, .55, .42)
    for s in (1, -1):
        h += cyl(.155, .14, 12, .025, st, 'Metal').rot(y=90 * s).at(s * .37, .56, .56) + torus(.155, .022, 12, 4, '#c25a1a', 'Metal').rot(y=90).at(s * .39, .56, .56)
        h += eye((s * .27, .66, .6), .085, (-s * 6, 0), lid=.4, tilt=30, skin=dk, size=.4, side=s, c='#fff3b8')
        for a in range(4): h += ball(.02, 5, 3, '#fff1dc', 'Metal').at(s * .515, .56 + .09 * math.cos(a * 1.57 + .8), .56 + .09 * math.sin(a * 1.57 + .8))
    q = box(.5, .28, .16, .05).at(0, .56, .4)
    h += band(q, [(-.2, .02), (-.1, .045), (0, .05), (.1, .045), (.2, .02)], [(-.2, .0), (-.1, -.035), (0, -.045), (.1, -.035), (.2, .0)], (0, .47), '#4a1030', lift=.012)
    for i in range(7): h += cone(.022, .055, 4, '#ffffff').rot(x=180).at(-.15 + .05 * i, .71, .515)
    m.add('Head', h, (0, .44, .56))
    f = blade([(.2, .08, .48), (.42, -.02, .34), (.6, -.14, .22)], [.12, .11, 0], .045, dk, up=(0, .3, 1))
    m.both('Wing', f, (.2, .08, .48))
    t = tube([(0, -.58, .56), (0, -.76, .57)], [(.05, .07), (.03, .045)], 8, c) + plate([(-.02, -.06), (.05, .06), (-.02, .2), (-.14, .4), (-.09, .1), (-.07, 0), (-.08, -.1), (-.16, -.28), (-.03, -.16)], .045, .014, dk).rot(z=90).scale(1, 1.2, 1).at(0, -.72, .57)
    m.add('Tail', t, (0, -.58, .56))


@enemy('atlantic_leviathan', 1.85, 'slither')
def _(m):
    c, c2, bl, fn, gl = '#d9304a', '#a81f4a', '#ffd9a0', '#ff9a2e', '#c8ff6a'
    h = tube([(0, .3, 1.32), (0, .46, 1.36), (0, .72, 1.32), (0, .96, 1.24), (0, 1.08, 1.2)], [(.2, .2), (.27, .24), (.24, .16), (.19, .1), (.1, .05)], 12, c, p=2.3)
    j = tube([(0, .36, 1.18), (0, .6, 1.05), (0, .86, .98), (0, .99, .99)], [(.18, .08), (.22, .08), (.16, .065), (.07, .035)], 10, c2)
    h += j + tube([(0, .42, 1.22), (0, .66, 1.16), (0, .9, 1.11)], [(.18, .1), (.19, .1), (.13, .07)], 9, '#5a0f3a')
    for i in range(6):
        for s in (1, -1): h += cone(.028, .13 if i in (1, 5) else .085, 5, '#fff6e0').rot(x=182).at(s * (.215 - .024 * i), .6 + .085 * i, 1.235 - .012 * i) + (cone(.024, .08, 5, '#fff6e0').at(s * (.185 - .02 * i), .58 + .075 * i, 1.09 - .012 * i) if i < 5 else None)
    q = tube([(0, .3, 1.32), (0, .46, 1.36), (0, .72, 1.32), (0, .96, 1.24)], [(.2, .2), (.27, .24), (.24, .16), (.19, .1)], 12, p=2.3)
    for s in (1, -1):
        h += eye((s * .17, .6, 1.47), .1, (-s * 5, 0), c='#fff04a', iris='#ff8a24', lid=.38, tilt=30, skin=c2, size=.34, slit=.5, side=s) + ball((.03, .03, .02), 6, 4, c2).at(s * .07, 1.05, 1.25)
        h += tube(spline([(s * .14, .98, 1.16), (s * .34, 1.02, 1.05), (s * .4, .92, .88), (s * .5, .9, .84)], 6), [.025, .022, .018, .015, .01, .005], 5, fn) # whiskers
        for k, (a, L) in enumerate(((-10, .42), (28, .46), (62, .34))): # cheek fans
            d = Vector((s * math.cos(math.radians(a)), -.55, math.sin(math.radians(a))))
            h += blade([(s * .22, .4, 1.34), Vector((s * .22, .4, 1.34)) + d * L * .55, Vector((s * .22, .4, 1.34)) + d * L], [.05, .1, 0], .025, fn if k % 2 else '#ffc04a', up=(0, 1, .2))
        h += tube([(s * .12, .4, 1.54), (s * .2, .22, 1.7), (s * .19, .02, 1.78)], [.05, .035, .004], 6, bl)
    # the lamp and the wreck: it has been wearing somebody's bowsprit for a century
    h += tube(spline([(0, .66, 1.46), (0, .78, 1.72), (0, 1.0, 1.8), (0, 1.12, 1.68)], 6), [.026, .022, .02, .017, .014, .012], 5, c2) + ball(.075, 8, 6, gl, 'Glow').at(0, 1.13, 1.62)
    m.add('Head', h, (0, .34, 1.3), '')
    path = [(0, .36, 1.26), (0, .24, 1.0), (.02, .2, .68), (.04, .06, .34), (.06, -.1, .2), (.05, -.28, .44), (.0, -.46, .72), (-.06, -.64, .5), (-.06, -.76, .18), (.04, -.84, .13), (.2, -.9, .34), (.26, -.92, .56)]
    def deco(i, p, d, r):
        u = Vector((0, 1 if i < 2 else 0, 1)) - d * d.dot(Vector((0, 1 if i < 2 else 0, 1)))
        back = (Vector((0, 0, 1)) - d * d.z)
        back = back.normalized() if back.length > .35 else Vector((0, -1, 0)) if i < 3 else Vector((0, 1, 0)) * (1 if d.z > 0 else -1)
        if i < 3: back = Vector((0, -1, 0)) - d * d.dot(Vector((0, -1, 0))); back.normalize()
        g = None
        for k in (.6, -.5): g = blade([p + d * r * k + back * r * .7, p + d * r * (k - .5) + back * r * 1.5, p + d * r * (k - 1.1) + back * r * 2.05], [r * .3, r * .36, 0], .025, fn, up=d.cross(back), ends=(0, 0)) + g
        return g
    serpent(m, path, lambda u: .235 - .04 * u - .12 * max(0, u - .6) / .4, 9, lambda i: c if i % 2 else c2, bl, 11, deco=deco, per=2)
    e = Vector((.26, -.92, .56))
    for s in (1, -1): m.p['Tail'] += blade([e, e + Vector((s * .12, -.04, .16)), e + Vector((s * .26, -.02, .3))], [.04, .09, 0], .025, fn, up=(0, 1, 0))
    # ship's timbers wedged on the first hump
    wreck = plate([(-.3, 0), (.3, 0), (.42, .3), (.3, .26), (.1, .22), (-.12, .25), (-.24, .2), (-.36, .28)], .08, .015, '#8a5a3a', 'Wood', edge='#6a3f2a').rot(z=90, x=0).rot(x=-12).at(0, -.48, .82)
    wreck += tube([(0, -.5, .9), (.05, -.54, 1.44)], [.03, .022], 6, '#8a5a3a', 'Wood') + tube([(-.2, -.51, 1.26), (.24, -.53, 1.3)], .016, 5, '#8a5a3a', 'Wood') + plate([(-.18, 0), (.2, .02), (.16, -.14), (.1, -.1), (.04, -.24), (-.04, -.14), (-.12, -.28)], .015, 0, '#fff1dc', 'Wood').at(.03, -.535, 1.27)
    mids = [n for n in m.p if n.startswith('Seg')]
    near = min(mids, key=lambda n: (Vector(m.pivot[n]) - Vector((0, -.46, .72))).length)
    m.p[near] += wreck
