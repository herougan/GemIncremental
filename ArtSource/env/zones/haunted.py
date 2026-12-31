"""The Haunted Attic: near-black, candlelight, dust. Pieces are painted a little lighter than they look, so the path stays readable."""
from bits import *

SHADE = '#180c2c'
PLANK, PLANK2, PLUM, PLUM2, PAPER, TRIM = '#eab984', '#d29c6a', '#4c3a68', '#5b4678', '#6a4f86', '#a68ac2'
OAK, OAK2, BRASS, RUG, EERIE, DUST = '#a06a48', '#7f503a', '#e0b050', '#b8405a', '#7dffb0', '#d8cfe0'


def boards(seed, tones=None, dip=()):
    rnd, out = random.Random(seed), bed('#3a2434', -.022, 'Wood')
    for i in range(4):
        x, c = -.375 + .25 * i, (tones or {}).get(i, mix(PLANK, PLANK2, rnd.random()))
        joint = rnd.uniform(-.28, .28)
        for y0, y1 in ((-.5, joint), (joint, .5)):
            d = .004 if (i, y0 < 0) in dip else 0
            out += prism(rect(.236, y1 - y0 - .012), -.02, -d, mix(c, PLANK2, rnd.random() * .5), 'Wood', .008, top=mix(c, PLANK2, rnd.random() * .5), edge=light(c, .22), skirt=False).at(x, (y0 + y1) / 2)
    return out


def book(w, d, h, col): return box(w, d, h, col, 'Cloth', .006) + box(w * .98, .01, h * .6, '#f0e2c4', 'Cloth', 0, bottom=True).at(.0, -d / 2, h * .2)


def books(spec, seed=0):
    rnd, out, z = random.Random(seed), Part(), 0
    for w, d, h, c in spec:
        out += book(w, d, h, c).rz(rnd.uniform(-22, 22)).at(rnd.uniform(-.02, .02), rnd.uniform(-.02, .02), z)
        z += h
    return out


def build():
    P = {}
    P['floor'] = boards(1)
    P['floor_2'] = boards(2) + prism(ngon(6, .1, 10, .07), -.005, .012, '#e8dcc6', 'Cloth', .004, top='#f4ead6', skirt=False).at(.2, -.22) + many(cyl(.012, .006, 4, '#e8dcf0', 'Wood', 0).at(x, y) for x, y in ((-.37, .4), (-.13, -.4), (.37, .42)))
    P['floor_3'] = boards(5) + prism(rect(.44, .34, .03), -.006, .01, RUG, 'Cloth', .006, top='#a8506a', edge=BRASS, skirt=False).rz(24).at(-.12, .1) + prism(ngon(4, .1, 45), 0, .015, BRASS, 'Cloth', .004, top='#d9a05a', skirt=False).rz(24).at(-.12, .1)
    side = lambda: many((box(1, .02, .1, OAK, 'Wood', .01).at(0, -.5, 0) + many(box(.05, .012, .2, '#7d62a0', 'Cloth', 0).at(x, -.5, .1) for x in (-.36, -.12, .12, .36))).rz(90 * k) for k in range(4))
    def top(s):
        rnd, out = random.Random(s), block(PAPER, '#33264a', lip=OAK, lip_h=.08, bumps=0, n=1, seed=s, bevel=.03, edge='#6d5a8a', mat='Cloth', top_mat='Wood')
        for i in range(4):
            c = mix('#544070', '#6a5488', rnd.random())
            out += prism(rect(.222, .93), 0, .014, c, 'Wood', .01, top=c, edge=light(c, .14), skirt=False).at(-.348 + .232 * i, 0, WALL_TOP - .004)
        return out
    P['wall'] = top(1) + side()
    P['wall_2'] = top(4) + side() + (books([(.34, .25, .07, '#a8405a'), (.3, .22, .06, '#3f7a86'), (.32, .23, .05, '#c98d3c')], 3).at(-.16, .1) + candle(.12, .035).at(-.16, .1, .18) + books([(.26, .2, .06, '#4f6fae'), (.22, .18, .05, '#8a5aa6')], 8).at(.24, -.16)).at(0, 0, WALL_TOP)
    pad = prism(rect(1, 1), SLAB_BOTTOM, .07, OAK2, 'Wood', .03, top=OAK, edge='#b07a58') + prism(ngon(12, .45, 15), .07, BUILDABLE_TOP, dark(RUG, .1), 'Cloth', .02, top='#c65a72', edge='#ffd08a')
    P['buildable'] = pad + plot_ring(BUILDABLE_TOP, '#ffb347', '#c65a72', 'Glow') + many(candle(h, .032).at(x, y, .07) for x, y, h in ((-.43, -.43, .07), (.43, -.43, .1), (.43, .43, .08), (-.43, .43, .11)))
    trunk = box(.8, .56, .34, '#4f7f8c', 'Cloth', .02) + prism([(-.28, 0), (.28, 0), (.28, .08), (.2, .17), (0, .2), (-.2, .17), (-.28, .08)], 0, .8, '#5f929e', 'Cloth', .02, bottom=True).rx(90).rz(90).at(-.4, 0, .35)
    for x in (-.26, .26): trunk += box(.08, .59, .36, OAK, 'Wood', .012).at(x, 0, 0) + prism([(-.295, 0), (.295, 0), (.295, .09), (.21, .185), (0, .218), (-.21, .185), (-.295, .09)], 0, .08, OAK, 'Wood', .012, bottom=True).rx(90).rz(90).at(x - .04, 0, .35)
    P['rock'] = trunk + many(box(.1, .1, .09, BRASS, 'Metal', .02).at(x, y, z) for x in (-.37, .37) for y in (-.25, .25) for z in (0,)) + box(.14, .05, .13, BRASS, 'Metal', .015).at(0, -.29, .27) + box(.035, .02, .05, '#2a1a2a', 'Metal', 0).at(0, -.318, .3) + box(.82, .58, .03, BRASS, 'Metal', .008).at(0, 0, .335)
    robe = box(1.2, .5, .1, OAK2, 'Wood', .025) + box(1.1, .1, 1.1, OAK2, 'Wood', .02).at(0, .18, .1) + box(1.26, .54, .1, OAK, 'Wood', .03).at(0, 0, 1.18) + slab([(-.5, 0), (.5, 0), (.3, .16), (0, .24), (-.3, .16)], -.24, -.12, OAK, 'Wood', .025).at(0, 0, 1.27)
    for s in (-1, 1):
        robe += box(.12, .46, 1.08, OAK2, 'Wood', .02).at(s * .52, 0, .1)
        door = box(.42, .05, 1.04, OAK, 'Wood', .018, bottom=True) + slab(rect(.28, .36), -.045, -.02, '#a8714f', 'Wood', .012).at(0, 0, .74) + slab(rect(.28, .36), -.045, -.02, '#a8714f', 'Wood', .012).at(0, 0, .28) + ball(.03, BRASS, 'Metal', 0).at(-s * .16, -.06, .52)
        robe += door.at(-s * .21, 0, 0).rz(s * 68).at(s * .46, -.22, .12)
    robe += panel([(-.46, .1), (.46, .1), (.46, 1.16), (-.46, 1.16)], ['#5affa0', '#2f8f78', '#1d4a5a', '#120f2a'], y=.0, depth=.1, centre=(0, .55)) + many(lathe([(.03, 0), (.045, .05), (0, .12)], 4, EERIE, 'Glow').at(x, -.26, z) for x, z in ((-.2, .2), (.12, .34), (.26, .14)))
    P['source'] = robe + box(.1, .02, .07, EERIE, 'Glow', .01).at(0, -.255, 1.36)
    clock = box(.36, .28, .14, OAK2, 'Wood', .025) + box(.26, .2, .56, OAK, 'Wood', .015).at(0, 0, .14) + box(.36, .28, .34, OAK2, 'Wood', .025).at(0, 0, .7) + slab([(-.2, 0), (.2, 0), (0, .16)], -.15, .13, OAK, 'Wood', .02).at(0, 0, 1.03)
    clock += slab(ngon(10, .125), -.16, -.13, '#ffe6b0', 'Glow', .015).at(0, 0, .87) + box(.014, .012, .09, '#3a2030', 'Wood', 0).at(0, -.165, .87) + box(.07, .012, .014, '#3a2030', 'Wood', 0).at(.03, -.165, .865) + box(.15, .02, .42, '#2c1c34', 'Wood', .008).at(0, -.1, .2) + tube([(.0, -.115, .56), (.03, -.115, .32)], .01, 4, BRASS, 'Metal') + ball(.045, BRASS, 'Metal', 0).at(.03, -.12, .3)
    P['prop_1'] = clock
    stand = lathe([(.17, 0), (.15, .04), (.04, .08), (.035, .3), (.06, .34), (.03, .38), (.03, .66)], 7, BRASS, 'Metal')
    P['prop_2'] = stand + tube([(-.24, 0, .66), (-.2, 0, .54), (0, 0, .5), (.2, 0, .54), (.24, 0, .66)], .025, 5, BRASS, 'Metal') + many(lathe([(.03, 0), (.06, .04)], 6, BRASS, 'Metal').at(x, 0, z) + candle(h, .035).at(x, 0, z + .03) for x, z, h in ((-.24, .64, .16), (0, .66, .2), (.24, .64, .12)))
    chair = box(.6, .54, .3, DUST, 'Cloth', .06, cut=.06, taper=.96) + box(.58, .2, .72, DUST, 'Cloth', .08, cut=.07, taper=.9).at(0, .2) + many(box(.14, .52, .46, DUST, 'Cloth', .05, cut=.04).at(s * .27, -.01) for s in (-1, 1)) + box(.34, .34, .06, '#e8e0f0', 'Cloth', .03).at(0, -.06, .3)
    P['prop_3'] = chair + around(prism([(-.12, 0), (.12, 0), (.05, .09), (-.05, .09)], 0, .02, '#c4b8d4', 'Cloth', .008, bottom=True).rx(75), 7, .34, 20) + chunk(.18, .16, .06, '#c65a72', 5, 9, .015, 'Cloth').at(.08, -.08, .35)
    P['prop_4'] = books([(.44, .32, .09, '#a8405a'), (.38, .3, .07, '#3f7a86'), (.4, .28, .08, '#c98d3c'), (.32, .26, .06, '#5a6fae'), (.34, .24, .07, '#8a5aa6')], 5) + candle(.12, .04).at(0, 0, .37) + books([(.3, .24, .06, '#6d8a5a'), (.26, .2, .05, '#a8405a')], 9).at(.34, -.18) + book(.28, .2, .05, '#c98d3c').rx(66).upright().rz(-30).at(-.3, -.12)
    frame = slab(ngon(12, .27, 15, .38), -.03, .03, BRASS, 'Metal', .03).at(0, 0, .62) + slab(ngon(12, .2, 15, .3), -.045, -.025, '#8fa6d8', 'Metal', .006, top='#a9c2ee').at(0, 0, .62)
    crackle = many(beam(a, b, .012, .006, '#2a2048', 'Wood', 0) for a, b in (((-.02, -.05, .64), (.12, -.05, .8)), ((-.02, -.05, .64), (-.14, -.05, .7)), ((-.02, -.05, .64), (.03, -.05, .44)), ((.03, -.05, .72), (-.02, -.05, .86))))
    P['prop_5'] = frame.rx(-8) + crackle.rx(-8) + many(beam((s * .24, .1, 0), (s * .29, .06, .74), .05, .05, OAK) + beam((s * .24, -.14, .02), (s * .24, .2, .02), .06, .05, OAK2) for s in (-1, 1)) + box(.5, .05, .05, OAK2, 'Wood', .01).at(0, .08, .16)
    horse = tube([(-.4, 0, .16), (-.2, 0, .04), (.0, 0, .02), (.2, 0, .04), (.4, 0, .16)], .03, 4, RUG, 'Wood')
    horse = horse.at(0, -.12) + horse.at(0, .12) + many(beam((x * 1.25, y, .06), (x, y * .7, .36), .05, .05, '#d8b088') for x in (-.18, .18) for y in (-.12, .12))
    horse += tube([(-.25, 0, .42), (-.1, 0, .4), (.12, 0, .4), (.26, 0, .46)], [.1, .12, .12, .09], 6, '#eccba0', 'Wood') + tube([(.2, 0, .44), (.32, 0, .68)], [.09, .065], 6, '#eccba0', 'Wood') + tube([(.28, 0, .7), (.46, 0, .6)], [.075, .05], 6, '#f4dab4', 'Wood')
    horse += many(cone(.025, .07, 4, '#eccba0', 'Wood').at(.29, y, .74) for y in (-.04, .04)) + many(chunk(.1, .05, .08, '#6d3a4a', k, 8, .01, 'Cloth').at(.24 - .05 * k, 0, .7 - .08 * k) for k in range(3)) + box(.2, .26, .05, RUG, 'Cloth', .02).at(0, 0, .5) + tube([(-.26, 0, .44), (-.38, 0, .4), (-.42, 0, .24)], [.03, .045, 0], 5, '#6d3a4a', 'Cloth') + many(box(.02, .012, .02, '#2a1a2a', 'Cloth', 0).at(.34, y, .67) for y in (-.072, .072))
    P['prop_6'] = horse.rz(-28)
    return P
