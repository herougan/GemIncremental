"""The Paper Garden, the small place next door: raked sand, stepping stones, red gates, cherry trees and paper lanterns."""
from bits import *

SHADE = '#3a2c40'
SAND, SAND2, MOSS, MOSS2, STONE = '#e9dcc0', '#d6c49e', '#6f9a4c', '#9cc05c', '#a7a59c'
RED, INK, PAPER, BLOSSOM, BLOSSOM2, BARK = '#d9442f', '#33293a', '#fff1d0', '#ffb3cb', '#ffdbe6', '#5b3f3c'


def raked(seed):
    """Sand with the rake's lines pressed into it."""
    out = ground(SAND, SAND2, seed, joint=dark(SAND, .1), n=1)
    for i in range(5): out += box(.9, .035, .012, light(SAND, .35), 'Ground', .004).at(0, -.36 + .18 * i, 0)
    return out


def torii(w=1.0, h=1.1):
    out = Part()
    for x in (-1, 1): out += (lathe([(.1, 0), (.085, .1)], 8, INK) + tube([(0, 0, .06), (-x * .035, 0, h)], [.062, .052], 8, RED, 'Wood')).at(x * w / 2, 0)
    out += box(w * 1.12, .075, .085, RED, 'Wood', .012).at(0, 0, h * .72) + box(.12, .06, h * .17, light(RED, .1), 'Wood', .01).at(0, 0, h * .8)
    # the top beam lifts at its ends
    for k in range(6):
        a, b = -1 + k / 3, -1 + (k + 1) / 3
        lift = lambda t: h + .02 + .09 * abs(t) ** 2.2
        out += beam((a * w * .74, 0, lift(a)), (b * w * .74, 0, lift(b)), .12, .09, RED, 'Wood', .008) + beam((a * w * .77, 0, lift(a) + .075), (b * w * .77, 0, lift(b) + .075), .17, .055, INK, 'Wood', .008)
    return out


def cherry(seed=1):
    out = tube([(0, 0, 0), (.06, .02, .22), (-.02, 0, .46), (.08, -.02, .72)], [.11, .08, .065, .04], 6, BARK)
    out += tube([(0, 0, .42), (-.24, .03, .66)], [.05, .03], 5, BARK, caps=False)
    out += chunk(.72, .66, .36, BLOSSOM, seed, 13, .035, 'Leaf', crown=BLOSSOM2).at(.08, .02, .64) + chunk(.44, .42, .26, BLOSSOM2, seed + 3, 11, .03, 'Leaf', crown='#fff2f5').at(-.27, -.02, .58)
    out += chunk(.42, .4, .24, light(BLOSSOM, .2), seed + 5, 10, .025, 'Leaf', crown='#fff6f8').at(.12, .04, .92)
    rnd = random.Random(seed)
    for _ in range(6): out += disc_petal(rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), rnd.uniform(0, 90))
    return out


def disc_petal(x, y, turn): return box(.06, .04, .008, BLOSSOM, 'Leaf', .002).rz(turn).at(x, y, .002)


def lantern():
    """A stone garden lantern with a light in it."""
    out = lathe([(.2, 0), (.17, .08), (.08, .12), (.07, .36), (.17, .42), (.17, .46)], 6, STONE) + box(.2, .2, .2, '#ffd98a', 'Glow', .01).at(0, 0, .46)
    for x in (-1, 1): out += many(box(.05, .05, .2, STONE, bevel=.006).at(x * .1, y * .1, .46) for y in (-1, 1))
    return out + lathe([(.29, .64), (.24, .7), (.08, .82), (.05, .84), (.055, .9), (0, .95)], 6, dark(STONE, .12)) + chunk(.16, .12, .04, MOSS, 3, 8, .008, 'Leaf', crown=MOSS2).at(.1, -.08, .72)


def bamboo():
    out, rnd = Part(), random.Random(4)
    for i in range(6):
        x, y, h = rnd.uniform(-.24, .24), rnd.uniform(-.2, .2), rnd.uniform(.7, 1.15)
        out += tube([(x, y, 0), (x + .02, y, h * .5), (x + .06, y, h)], [.032, .03, .02], 6, '#8fb84a', 'Leaf')
        for k in range(1, 5): out += lathe([(.038, 0), (.038, .018)], 6, '#c8dc82', 'Leaf').at(x + .012 * k, y, h * k / 5)
        for k in range(3): out += frond(.26, .06, .5, '#6d9f3d', segs=2, tip='#b9d56a').rz(rnd.uniform(0, 360)).at(x + .05, y, h * (.6 + .15 * k))
    return out + chunk(.6, .5, .08, MOSS, 5, 10, .015, 'Leaf', crown=MOSS2)


def pine():
    """Clipped into clouds."""
    out = tube([(0, 0, 0), (.14, 0, .2), (-.06, .02, .42), (.1, 0, .66)], [.1, .075, .06, .04], 6, BARK)
    for x, y, z, r in ((.2, -.03, .3, .2), (-.2, .02, .46, .22), (.13, 0, .68, .24)): out += chunk(r * 2.1, r * 1.8, r * .75, '#3f7a4e', int(z * 100), 10, .02, 'Leaf', crown='#74ad5c').at(x, y, z)
    return out


def build():
    P = {}
    P['floor'] = raked(1)
    P['wall'] = block('#8b7658', MOSS, lip=dark(MOSS, .12), alt=MOSS2, bumps=.04, seed=5, top_mat='Leaf')
    P['buildable'] = plot('#8d6a4a', RED, top='#e3c79a', trim_mat='Wood', base='#6d5140')
    P['rock'] = chunk(.8, .7, .58, STONE, 22, 14, .04, crown=light(STONE, .2)) + chunk(.34, .3, .22, dark(STONE, .1), 8, 10, .025).at(.3, -.26) + chunk(.36, .26, .07, MOSS, 6, 9, .012, 'Leaf', crown=MOSS2).at(-.04, .02, .54)
    P['source'] = torii(1.0, 1.0) + panel([(-.4, 0), (.4, 0), (.4, .7), (-.4, .7)], ['#8a4f7c', '#5d3566', '#3b2350', '#241636'], centre=(0, .34), y=.02, depth=.08)
    swirl = panel([(.4 * math.cos(math.radians(a)), .4 + .36 * math.sin(math.radians(a))) for a in range(0, 360, 24)], ['#ff9cc0', '#ffc2d8', '#ffe3ee', '#ffffff'], centre=(0, .4), y=.0, depth=.05)
    P['gate'] = torii(1.0, 1.0) + swirl
    P['prop_1'] = cherry()
    P['prop_2'] = lantern().at(-.05, .05) + tuft(5, .12, MOSS2, 3, .05).at(.26, -.2)
    P['prop_3'] = bamboo()
    P['prop_4'] = pine().at(-.04, .02) + chunk(.24, .2, .13, STONE, 9, 9, .015).at(.26, -.24)
    return P
