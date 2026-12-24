"""Sunken Desert: ochre dunes, tombs, heat shimmer."""
from bits import *

SHADE = '#4a2440'
PAVE, PAVE2, DUNE, DUNE2, CLAY = '#f9e6bb', '#f0d29c', '#cc7f4c', '#dd9a5e', '#a85a3c'
STONE, STONE2, TEAL, GOLD = '#dcae74', '#c58d57', '#2fd6c8', '#ffcf5a'


def drift(w, d, h, seed): return chunk(w, d, h, DUNE2, seed, 11, .02, 'Ground', flat=.1, boxy=.1, crown='#e8b074')


def build():
    P = {}
    pave = lambda seed, cuts: bed('#d39a5c', -.02) + paving(split_square(seed, cuts), PAVE, PAVE2, None, seed, 0, .014, .014, .03, 'Ground')
    P['floor'] = pave(3, 2)
    P['floor_2'] = pave(8, 3) + prism(ngon(7, .2, 10, .1), -.005, .016, DUNE2, 'Ground', .014, top='#f3bd76').rz(30).at(.22, -.24)
    P['floor_3'] = pave(21, 2) + prism(ngon(6, .15, 0, .09), -.005, .014, DUNE2, 'Ground', .012, top='#f3bd76').rz(-20).at(-.24, .27) + slab(star(4, .09, .03), 0, .012, TEAL, 'Ground', .006).rx(-90).at(.14, -.1, 0)
    P['wall'] = block(CLAY, DUNE, lip=dark(DUNE, .06), lip_h=.1, alt=DUNE2, bumps=.07, seed=2, top_mat='Ground', bevel=.05) + drift(.62, .3, .09, 5).rz(20).at(-.08, .16, WALL_TOP) + drift(.4, .2, .07, 7).rz(28).at(.2, -.24, WALL_TOP)
    tomb = block(CLAY, DUNE, lip=dark(DUNE, .06), lip_h=.1, alt=DUNE2, bumps=.05, seed=6, top_mat='Ground', bevel=.05)
    tomb += cyl(.17, .2, 9, STONE, 'Stone', .025).rx(7).rz(30).at(-.1, .1, WALL_TOP - .03) + chunk(.3, .22, .13, STONE2, 61, 10, .025, boxy=.9, crown=STONE).rz(25).at(.2, .24, WALL_TOP - .02) + chunk(.18, .16, .1, STONE, 62, 9, .02, boxy=.9).at(-.28, -.2, WALL_TOP - .02)
    P['wall_2'] = tomb + drift(.5, .3, .1, 9).at(.24, -.22, WALL_TOP - .01) + drift(.34, .22, .08, 10).rz(50).at(-.3, .24, WALL_TOP - .01)
    P['buildable'] = plot('#3f9f9a', '#ffd766', top='#62bdb2', trim_mat='Glow', base='#8d4f3a', base_mat='Stone') + many(box(.07, .07, .03, GOLD, 'Stone', .012).at(x, y, .07) for x in (-.44, .44) for y in (-.44, .44))
    P['rock'] = many(chunk(w, d, h, c, s, 12, .035, boxy=.85, crown=light(c, .16)).rz(r).at(x, y, z) for w, d, h, c, s, r, x, y, z in [(.84, .74, .26, '#a9573a', 2, 5, 0, 0, 0), (.7, .62, .22, '#c06d45', 3, -12, .02, .03, .22), (.5, .46, .2, '#d58550', 4, 20, -.05, .02, .4)]) + drift(.4, .22, .08, 3).at(.26, -.34)
    gate = Part()
    for s in (-1, 1):
        gate += prism(rect(.42, .5), 0, 1.02, STONE, 'Stone', .03, taper=.76).at(s * .5, .02) + box(.4, .44, .09, light(STONE, .14), 'Stone', .025).at(s * .5, .02, 1.02)
        gate += prism(rect(.43, .51), .16, .23, TEAL, 'Stone', .008, taper=.985).at(s * .5, .02) + prism(rect(.37, .45), .72, .79, GOLD, 'Stone', .008, taper=.985).at(s * .5, .02)
    gate += box(.74, .4, .18, STONE2, 'Stone', .03).at(0, .03, .7) + box(.82, .44, .08, light(STONE, .14), 'Stone', .025).at(0, .03, .86)
    gate += slab(ngon(12, .19), -.24, -.12, GOLD, 'Glow', .03, top='#ffe08a').at(0, 0, 1.04) + hoop(.21, .27, 0, .08, 12, TEAL, 'Stone', .015).rx(90).at(0, -.1, 1.04)
    gate += panel([(-.33, 0), (.33, 0), (.29, .7), (-.29, .7)], ['#a8622a', '#6e3a22', '#40201f', '#24121c'], centre=(0, .32), y=-.04, depth=.08)
    P['source'] = gate + drift(.5, .3, .12, 11).at(-.56, -.3) + drift(.4, .24, .09, 12).at(.6, -.26)
    trunk = [(0, 0, 0), (.05, 0, .28), (.12, 0, .56), (.22, 0, .86), (.34, 0, 1.12)]
    palm = tube(trunk, [.1, .085, .075, .065, .055], 7, '#a8703f', cols=['#9a6438', '#b57c48', '#9a6438', '#b57c48'])
    palm += many(frond(.62, .2, .85, '#4fa04a', segs=4, lift=.55, tip='#a5cc4e').rz(360 / 7 * i + 12).at(.34, 0, 1.12) for i in range(7)) + many(ball(.055, '#7a4526', 'Leaf', 0).at(.34 + .08 * math.cos(a), .08 * math.sin(a), 1.06) for a in (0, 2.1, 4.2))
    P['prop_1'] = palm + drift(.5, .4, .08, 13)
    ribs = lambda r: star(8, r, r * .8)
    cactus = prism(ribs(.13), 0, .66, '#4f9e5a', 'Leaf', .06, top='#8fd07a') + tube([(.08, 0, .28), (.25, 0, .3), (.28, 0, .5)], [.05, .065, .05], 6, '#5aae62', 'Leaf') + tube([(-.08, 0, .2), (-.22, 0, .22), (-.24, 0, .38)], [.05, .06, .045], 6, '#4f9e5a', 'Leaf')
    P['prop_2'] = cactus + flower(.02, .08, '#ff6f91', '#ffe07a').at(0, 0, .65) + flower(.01, .05, '#ff6f91', '#ffe07a').at(.28, 0, .5) + drift(.52, .4, .09, 14) + pebble(random.Random(2), .13, CLAY).at(.24, -.24)
    P['prop_3'] = box(.44, .44, .12, STONE2, 'Stone', .03) + prism(rect(.28, .28), .12, .82, STONE, 'Stone', .02, taper=.72) + lathe([(.143, .82), (0, 1.02)], 4, GOLD, 'Stone', 45) + prism(rect(.262, .262), .3, .36, TEAL, 'Stone', .006, taper=.98) + prism(rect(.232, .232), .56, .61, TEAL, 'Stone', .006, taper=.98) + many(box(.07, .02, .05, dark(STONE, .3), 'Stone', 0).at(0, -.13 + .01 * k, .4 + .06 * k) for k in range(2)) + drift(.5, .3, .1, 15).at(.14, -.2)
    P['prop_4'] = jar(.17, .42, '#c8683c', TEAL).at(-.1, .08) + jar(.13, .3, '#e0a05a', '#8c3d2c', lid='#c98d4c').at(.2, -.04) + jar(.1, .24, '#c8683c', GOLD).rx(82).rz(-35).at(-.14, -.24, .1) + drift(.5, .26, .06, 16).at(.02, -.12)
    ribs = Part()
    for i in range(5):
        y, k = -.32 + .16 * i, 1 - abs(i - 2) * .13
        for s in (-1, 1): ribs += tube([(0, y, .5 * k), (s * .2 * k, y, .48 * k), (s * .3 * k, y - .02, .26 * k), (s * .22 * k, y - .03, -.02)], [.03, .04, .032, .018], 5, '#fbeed2', 'Stone', caps=False)
    ribs += tube([(0, -.42, .36), (0, -.2, .48), (0, .1, .51), (0, .4, .36)], [.04, .05, .05, .02], 5, '#f1dfba', 'Stone')
    P['prop_5'] = ribs.rz(28) + drift(.7, .4, .08, 17)
    tent = many(beam((x, y, 0), (x * .96, y * .9, h), .04, .04, '#8d5a36') for x in (-.36, .36) for y, h in ((-.26, .5), (.26, .68)))
    for i in range(6):
        x, c = -.4 + i * .8 / 6, '#d9473f' if i % 2 else '#fff0d2'
        tent += box(.8 / 6, .66, .03, c, 'Cloth', .006, bottom=True).rx(18).at(x + .066, 0, .6) + prism([(0, 0), (-.066, .09), (.066, .09)][::-1], 0, .02, c, 'Cloth', 0, bottom=True).rx(90).at(x + .066, -.3, .41)
    P['prop_6'] = tent + jar(.1, .24, '#c8683c', TEAL).at(-.2, 0) + box(.34, .22, .08, '#2a8583', 'Cloth', .02).at(.14, 0) + drift(.4, .3, .05, 18).at(.2, -.24)
    return P
