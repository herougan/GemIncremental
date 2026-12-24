"""Mystic Forest: mossy green, shafts of light, jungle temple ruins."""
from bits import *

SHADE = '#1d2b3a'
EARTH, EARTH2, MOSS, MOSS2, FERN = '#cfa76c', '#bd9058', '#5b9a3f', '#83b944', '#3f8a4a'
RUIN, RUIN2, BARK, JADE = '#b9b79a', '#9aa287', '#7b4f35', '#8dffb4'


def gate_vine(x, y, z, n, seed):
    rnd, out = random.Random(seed), Part()
    for i in range(n): out += frond(.12, .09, .9, mix(MOSS, MOSS2, rnd.random()), segs=2, lift=-.3).rz(rnd.uniform(-60, 60)).at(x + rnd.uniform(-.02, .02), y, z - i * .09)
    return out


def tree(seed=1):
    out = tube([(0, 0, 0), (.03, .02, .3), (-.03, 0, .62), (.02, .02, .95)], [.15, .09, .08, .07], 6, BARK)
    out += around(tube([(0, .05, .1), (0, -.1, .06), (0, -.2, 0)], [.06, .05, .02], 4, dark(BARK, .1), caps=False), 4, .03, 20)
    out += tube([(-.02, 0, .6), (.22, -.03, .85)], [.05, .035], 5, BARK, caps=False)
    out += chunk(.95, .9, .5, FERN, seed, 13, .035, 'Leaf', crown=MOSS2).at(-.05, .03, .78)
    out += chunk(.62, .6, .4, MOSS, seed + 3, 11, .03, 'Leaf', crown='#a5cf55').at(.05, .02, 1.12)
    return out + chunk(.44, .42, .28, FERN, seed + 5, 10, .025, 'Leaf', crown=MOSS2).at(.32, -.1, .8)


def mushroom(r, h, cap, seed=0):
    out = lathe([(r * .42, 0), (r * .28, h * .45), (r * .34, h * .72)], 6, '#f3e6c8', 'Leaf')
    out += lathe([(r * .3, h * .66), (r, h * .62), (r * .92, h * .8), (r * .5, h * .98), (0, h * 1.03)], 8, cap, 'Leaf', cols=['#f0d8b0', light(cap, .3), cap, light(cap, .12)])
    rnd = random.Random(seed)
    for i in range(4):
        a = 90 * i + rnd.uniform(-20, 20)
        out += cyl(r * .13, r * .09, 5, '#fff3d6', 'Leaf', r * .04).ry(30).at(r * .62, 0, h * .86).rz(a)
    return out


def idol():
    """A squat guardian head: heavy brow, square jaw, jade eyes."""
    out = box(.62, .56, .1, RUIN2, bevel=.03, cut=.08)
    out += box(.5, .46, .5, RUIN, bevel=.05, cut=.07, taper=.92).at(0, 0, .1)
    out += box(.56, .12, .1, light(RUIN, .1), bevel=.025, cut=.03).at(0, -.2, .4)
    out += box(.12, .1, .2, light(RUIN, .1), bevel=.02, cut=.02, taper=.7).at(0, -.24, .22)
    out += box(.3, .06, .07, dark(RUIN2, .45), bevel=.0).at(0, -.225, .14)
    for x in (-1, 1):
        out += box(.1, .03, .055, JADE, 'Glow', .01).at(x * .13, -.235, .335) + box(.11, .2, .22, RUIN2, bevel=.025, cut=.03).at(x * .29, 0, .24)
    out += box(.36, .34, .14, RUIN2, bevel=.04, cut=.06).at(0, .02, .6)
    out += chunk(.4, .36, .1, MOSS, 4, 10, .015, 'Leaf', crown=MOSS2).at(.03, .03, .71)
    return out + gate_vine(.2, -.21, .62, 3, 3)


def build():
    P = {}
    P['floor'] = ground(EARTH, EARTH2, 1, joint=dark(EARTH, .14))
    P['floor_2'] = ground(EARTH, EARTH2, 2, joint=dark(EARTH, .14), n=3) + spill(3, .3, lambda r, i: flat_stone(r, .13 - .02 * i, RUIN, n=6), 4, .1) + tuft(3, .07, MOSS2, 3, .03, .018).at(-.33, .3)
    P['floor_3'] = ground(EARTH, EARTH2, 3, joint=dark(EARTH, .14), n=3) + spill(2, .3, lambda r, i: flat_stone(r, .06, RUIN2, n=5), 9, .2) + frond(.13, .07, .3, MOSS, segs=2).rz(40).at(.2, .25) + frond(.1, .06, .3, '#d98a3d', segs=2).rz(200).at(-.25, -.2)
    P['wall'] = block('#8a5c3a', MOSS, lip=dark(MOSS, .1), alt=MOSS2, bumps=.05, seed=3, top_mat='Leaf') + tuft(5, .13, MOSS2, 4, .05).at(-.22, .18, WALL_TOP) + tuft(4, .1, '#a9d45c', 5, .04).at(.27, -.2, WALL_TOP)
    ruin = bed(dark(RUIN2, .35), WALL_TOP - .06, 'Stone', sides=dark(RUIN2, .3)) + paving([rect(.98, .98)], RUIN, RUIN2, None, 1, WALL_TOP, .005, .03, .1)
    ruin += slab([(-.36, 0), (.36, 0), (.36, .24), (-.36, .24)], -.512, -.48, RUIN2, bevel=.02).at(0, 0, .06) + slab(star(4, .1, .05), -.525, -.5, light(RUIN, .1), bevel=.01).at(0, 0, .18)
    P['wall_2'] = ruin + chunk(.6, .5, .09, MOSS, 7, 11, .015, 'Leaf', crown=MOSS2).at(.18, .2, WALL_TOP - .02) + tuft(4, .12, MOSS2, 8, .04).at(-.3, .3, WALL_TOP) + gate_vine(-.32, -.5, .42, 3, 2)
    P['buildable'] = plot(RUIN, JADE, top='#dcd8b8', trim_mat='Glow', base='#8f9a7a') + many(chunk(.2, .13, .05, MOSS, 11 + i, 8, .01, 'Leaf', crown=MOSS2).rz(45).at(x, y, .06) for i, (x, y) in enumerate([(-.42, -.42), (.43, .41)]))
    P['rock'] = chunk(.82, .76, .6, '#a3a693', 12, 15, .045, crown='#79a94a') + chunk(.36, .34, .26, '#8f9484', 5, 11, .03).at(.27, -.28) + tuft(4, .1, MOSS2, 2, .03).at(-.32, -.3)
    gate = Part()
    for x in (-1, 1):
        gate += box(.36, .42, .2, RUIN2, bevel=.03, cut=.04).at(x * .5, 0) + box(.3, .36, .3, RUIN, bevel=.03, cut=.03).rz(x * 3).at(x * .5, 0, .2) + box(.28, .34, .34, light(RUIN2, .08), bevel=.03, cut=.03).rz(-x * 2).at(x * .5, 0, .5)
        gate += box(.04, .02, .16, JADE, 'Glow', 0).at(x * .5, -.18, .56)
    gate += box(1.42, .44, .2, RUIN, bevel=.04, cut=.05).at(0, 0, .84) + box(.8, .38, .16, RUIN2, bevel=.04, cut=.05).at(.02, 0, 1.04) + slab(ngon(6, .1), -.27, -.2, JADE, 'Glow', .02).at(0, 0, .945)
    gate += panel([(-.36, 0), (.36, 0), (.36, .85), (-.36, .85)], ['#2e7d63', '#1f5a4c', '#12362f', '#0b211f'], centre=(0, .38), y=.02, depth=.1)
    gate += chunk(.6, .4, .12, MOSS, 21, 11, .02, 'Leaf', crown=MOSS2).at(-.42, 0, 1.03) + gate_vine(-.6, -.22, .98, 5, 6) + gate_vine(.34, -.22, .92, 3, 8) + tuft(5, .16, MOSS2, 9, .05).at(.55, .02, 1.04)
    P['source'] = gate
    P['prop_1'] = tree()
    P['prop_2'] = around(frond(.42, .17, .75, FERN, lift=.95, tip=MOSS2), 7, .02) + around(frond(.28, .13, .5, MOSS, lift=1.2, tip='#b5dd62'), 5, .01, 25)
    P['prop_3'] = mushroom(.2, .36, '#e0643f', 1) + mushroom(.13, .22, '#ef9a4a', 2).rx(8).at(-.24, -.1) + mushroom(.1, .16, '#e0643f', 3).at(.2, -.2) + tuft(5, .12, MOSS2, 4, .06).at(.05, .18)
    col = lathe([(.17, 0), (.15, .62)], 8, RUIN) + box(.46, .46, .12, RUIN2, bevel=.03, cut=.06) + lathe([(.15, .62), (.19, .6), (.17, .7), (.1, .76), (0, .7)], 8, RUIN2, cols=[RUIN2, light(RUIN, .2), RUIN, dark(RUIN, .2)])
    P['prop_4'] = col.at(-.1, .06) + box(.3, .3, .24, RUIN2, bevel=.04, cut=.05).rx(78).rz(35).at(.28, -.2, .12) + around(tube([(.17, 0, .1), (.12, .12, .3), (-.12, .1, .5), (-.12, -.1, .66)], .022, 4, MOSS, 'Leaf'), 1).at(-.1, .06) + gate_vine(-.2, -.12, .66, 5, 5) + tuft(5, .15, MOSS2, 8, .05).at(.12, .3)
    P['prop_5'] = idol()
    log = lathe([(.14, 0), (.15, .1), (.13, .74), (.1, .74), (.08, .66), (0, .66)], 8, BARK, 'Wood', cols=[dark(BARK, .1), BARK, '#e0b883', '#c79a63', '#b98a55']).at(0, 0, -.37).ry(90).rz(18).at(0, 0, .14)
    P['prop_6'] = log + chunk(.42, .2, .07, MOSS, 5, 10, .012, 'Leaf', crown=MOSS2).rz(18).at(-.04, .01, .25) + mushroom(.07, .12, '#f0b04f', 1).at(.22, .04, .26) + flower(.2, .07, '#fff0f4', '#ffcf4a').at(-.2, -.24) + flower(.15, .06, '#f7b5d0', '#ffe48a').at(.02, -.27) + tuft(4, .1, MOSS2, 4, .04).at(.3, -.18)
    return P
