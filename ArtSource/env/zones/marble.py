"""Marble and Gold: white marble halls, gold leaf, echoes."""
from bits import *

SHADE = '#3a3058'
MARBLE, MARBLE2, VERDE, VERDE2, GOLD, GOLD2, PORPH = '#fbf6ec', '#e6e0dc', '#2f7a63', '#48957a', '#ffcc4a', '#d99a2e', '#7c3a58'


def veins(seed, z=.004, n=2, col='#c9c4cf'):
    """Thin grey lines wandering across a slab."""
    rnd, out = random.Random(seed), Part()
    for _ in range(n):
        a, r = rnd.uniform(0, 180), rnd.uniform(-.2, .2)
        pts = [(-.42, r + rnd.uniform(-.08, .08)), (-.12, r + rnd.uniform(-.1, .1)), (.16, r + rnd.uniform(-.1, .1)), (.42, r + rnd.uniform(-.08, .08))]
        p = Part()
        for i, (x, y) in enumerate(pts):
            w = .012 if 0 < i < 3 else .002
            p.v += [(x, y - w, z), (x, y + w, z)]
        for i in range(3): p.face((i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1), col, 'Stone')
        out += p.rz(rnd.choice((0, 0, 90)) + rnd.uniform(-8, 8)).scale(.95, .95, 1)
    return out


def laurel(r, z, n=7, col=GOLD):
    out = Part()
    for s in (-1, 1):
        for i in range(n): out += frond(.1, .06, 0, col, 'Gold', 1, .1).rz(150 * s).at(0, -r, 0).rz(s * (10 + 145 * i / (n - 1)))
    return out.at(0, 0, z)


def bust():
    out = lathe([(.05, .28), (.17, .3), (.2, .4), (.1, .47), (.065, .5), (.06, .56)], 8, MARBLE, cols=[MARBLE2, MARBLE, MARBLE, MARBLE2, MARBLE2])
    out = out.scale(1.15, .8, 1) + ball(.115, MARBLE, 'Stone', 1, 1.2, low=MARBLE2).at(0, -.005, .66) + box(.03, .05, .07, MARBLE, 'Stone', .01, taper=.6).at(0, -.115, .62)
    out += many(ball(.05, light(MARBLE2, .1), 'Stone', 0).at(.08 * math.cos(a), .03 + .06 * math.sin(a), .74) for a in np.linspace(0, math.pi, 5))
    return box(.42, .42, .06, GOLD, 'Gold', .015, cut=.04) + box(.34, .34, .2, VERDE, 'Stone', .02, cut=.03).at(0, 0, .06) + box(.4, .4, .05, MARBLE, 'Stone', .015, cut=.04).at(0, 0, .26) + out.at(0, 0, .02) + laurel(.125, .7, 4).rx(-10)


def build():
    P = {}
    slab1 = lambda c: bed(GOLD2, -.012) + prism(rect(.955, .955), -.012, 0, c, 'Stone', .01, top=c, edge=light(c, .3), skirt=False)
    P['floor'] = slab1(MARBLE) + veins(4)
    P['floor_2'] = slab1('#f3ece4') + prism(ngon(4, .38, 0), -.006, .008, GOLD, 'Gold', .008, skirt=False) + prism(ngon(4, .33, 0), 0, .012, '#a9b3c9', 'Stone', .006, top='#b9c2d6', skirt=False) + prism(star(4, .2, .07), .006, .017, MARBLE, 'Stone', .006, skirt=False)
    P['floor_3'] = bed(GOLD2, -.012) + many(prism(inset(c, .02), -.012, 0, t, 'Stone', .01, top=t, skirt=False) for c, t in zip(([(-.5, -.5), (.5, -.5), (.5, 0), (-.5, 0)], [(-.5, 0), (0, 0), (0, .5), (-.5, .5)], [(0, 0), (.5, 0), (.5, .5), (0, .5)]), (MARBLE, '#d9d9e4', '#efe6da'))) + veins(9, n=2)
    side = lambda: many((box(.8, .02, .24, MARBLE2, 'Stone', .008).at(0, -.5, .06) + box(.03, .035, .28, GOLD, 'Gold', .008).at(-.46, -.495, .02) + box(.03, .035, .28, GOLD, 'Gold', .008).at(.46, -.495, .02)).rz(90 * k) for k in range(4))
    top = block('#efe8e2', VERDE, lip=GOLD, lip_h=.075, alt=VERDE2, bumps=0, seed=2, bevel=.03, edge='#ffe08a', n=2)
    P['wall'] = top + side() + veins(3, WALL_TOP + .003, 1, '#8fc4ae')
    hedge = box(.62, .62, .1, MARBLE, 'Stone', .02, cut=.05) + chunk(.5, .5, .24, '#3f8f4a', 6, 13, .03, 'Leaf', crown='#7fbf55', boxy=.8).at(0, 0, .07)
    P['wall_2'] = top + side() + hedge.at(0, 0, WALL_TOP) + many(ball(.03, GOLD, 'Gold', 0).at(x, y, WALL_TOP + .29) for x, y in ((-.1, -.08), (.12, .04), (.0, .12)))
    P['buildable'] = plot(PORPH, GOLD, top='#96506e', trim_mat='Glow', base=MARBLE) + many(prism(star(4, .075, .03, 45), .07, .082, GOLD, 'Gold', .006, skirt=False).at(x, y) for x in (-.455, .455) for y in (-.455, .455))
    drum = lambda h, c: prism(star(10, .3, .262), 0, h, c, 'Stone', .03, top=MARBLE, foot=.02)
    P['rock'] = box(.78, .78, .1, MARBLE2, 'Stone', .025, cut=.12) + drum(.26, MARBLE).at(0, 0, .1) + hoop(.27, .315, .0, .05, 10, GOLD, 'Gold', .012).at(0, 0, .35) + drum(.2, '#efe8e2').rx(5).rz(20).at(.03, .02, .38) + chunk(.26, .22, .18, MARBLE2, 81, 10, .025).at(-.28, -.3) + chunk(.16, .14, .1, MARBLE, 82, 9, .02).at(.32, -.32)
    arc = Part()
    for s in (-1, 1): arc += pillar(.13, .82, MARBLE, GOLD, 8, trim_mat='Gold').at(s * .5, -.08) + box(.3, .4, .84, MARBLE2, 'Stone', .02).at(s * .56, .1)
    arc += box(1.5, .56, .13, MARBLE, 'Stone', .03).at(0, .03, .82) + box(1.56, .6, .05, GOLD, 'Gold', .015).at(0, .03, .95)
    arc += slab([(-.74, 0), (.74, 0), (0, .34)], -.24, .28, MARBLE, 'Stone', .03).at(0, 0, 1.0) + slab([(-.44, 0), (.44, 0), (0, .2)], -.265, -.22, VERDE, 'Stone', .01).at(0, 0, 1.05) + slab(star(8, .09, .055), -.29, -.25, GOLD, 'Glow', .015).at(0, 0, 1.13)
    arc += panel(arch(.72, .82, 6, .62), ['#e8a73a', '#9c5a2c', '#4f2a35', '#251629'], y=.02, depth=.12, centre=(0, .36))
    for a in (-90, 90, 0): arc += ball(.05, GOLD, 'Gold', 0).at(.74 * (a / 90), -.1 if a else -.0, 1.03 if a else 1.37)
    P['source'] = arc
    P['prop_1'] = pillar(.15, 1.0, MARBLE, GOLD, 9, trim_mat='Gold', flutes=True) + ball(.13, GOLD, 'Gold', 1, low=GOLD2).at(0, 0, 1.12)
    urn = lathe([(.12, 0), (.1, .04), (.06, .08), (.17, .2), (.2, .3), (.16, .32), (0, .3)], 8, MARBLE, cols=[GOLD, GOLD2, MARBLE2, MARBLE, GOLD, '#5a3a2a'])
    P['prop_2'] = urn + tube([(0, 0, .28), (.015, 0, .5)], .03, 5, '#8d5a3a') + chunk(.46, .46, .42, '#3f8f4a', 83, 14, .035, 'Leaf', crown='#7fbf55', boxy=.05).at(0, 0, .46) + chunk(.26, .26, .24, '#4f9e4f', 84, 12, .03, 'Leaf', crown='#8fca5c', boxy=.05).at(0, 0, .82) + many(ball(.035, GOLD, 'Gold', 0).at(.185 * math.cos(a), .185 * math.sin(a), z) for a, z in ((-1.6, .66), (-.7, .72), (-2.5, .7), (.6, .7), (-1.2, .57)))
    P['prop_3'] = bust()
    coin = lambda x, y, z, rx, rz, r=.06: prism(ngon(8, r), 0, .022, GOLD2, 'Gold', .008, top=GOLD, bottom=True).rx(rx).rz(rz).at(x, y, z)
    rnd = random.Random(4)
    heap = chunk(.7, .6, .28, GOLD2, 85, 14, .03, 'Gold', crown=GOLD, boxy=.1) + many(coin(.3 * math.cos(k * 2.4) * (k / 11) ** .5 * 1.1, .26 * math.sin(k * 2.4) * (k / 11) ** .5 * 1.1, .27 - .22 * k / 11, rnd.uniform(-35, 35), rnd.uniform(0, 180)) for k in range(12))
    P['prop_4'] = heap + lathe([(.08, 0), (.03, .05), (.03, .12), (.1, .18), (.11, .27), (.08, .27), (0, .2)], 7, MARBLE, cols=[GOLD, GOLD2, GOLD, GOLD, '#ffe9a8', PORPH]).rx(-14).at(.12, .06, .22) + crystal(.05, .1, '#ff5f7a', 6, 'Gold').at(-.12, -.12, .22)
    legs = around(beam((0, -.2, 0), (0, -.08, .5), .035, .035, GOLD2, 'Gold'), 3)
    P['prop_5'] = legs + hoop(.1, .14, .22, .26, 9, GOLD, 'Gold', .01) + lathe([(.08, .44), (.2, .52), (.24, .62), (.19, .62), (0, .56)], 9, GOLD, 'Gold', cols=[GOLD2, GOLD, '#ffe08a', '#7a4a2a']) + flame(.13, .36).at(0, 0, .57) + box(.5, .5, .05, MARBLE, 'Stone', .015, cut=.12)
    P['prop_6'] = lathe([(.42, 0), (.42, .1), (.45, .14), (.45, .18), (.37, .18), (.36, .13), (0, .13)], 10, MARBLE, cols=[MARBLE2, GOLD, MARBLE, '#fffdf6', '#cfd6e2', '#5fd0e8']) + lathe([(.08, .13), (.06, .36), (.19, .44), (.2, .47), (.16, .47), (0, .45)], 8, MARBLE, cols=[MARBLE2, MARBLE, GOLD, '#fffdf6', '#7fe0f2']) + lathe([(.05, .45), (.06, .56), (0, .68)], 6, '#c8f6ff', 'Glow', cols=['#8fe6f8', '#e2fbff']) + many(tube([(0, -.16, .47), (0, -.24, .42), (0, -.27, .14)], [.016, .022, .02], 4, '#a8eefa', 'Glow', caps=False).rz(a) for a in (0, 90, 180, 270))
    return P
