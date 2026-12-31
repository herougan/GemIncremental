"""The Night Market, a small place next door: worn cobbles, striped awnings, strings of lamps and stalls full of odds and ends."""
from bits import *

SHADE = '#2a2444'
COB, COB2, EARTH, WOOD, WOOD2 = '#a08fa6', '#85779a', '#5a4d6b', '#8a5a3c', '#5f3b30'
TEAL, CREAM, ROSE, SUN, NIGHT = '#2f9c95', '#fff0d2', '#e2566a', '#ffc45c', '#2f2b52'


def cobbles(seed):
    cells = [c for c in (in_tile([(x + (j % 2) * .125 + a, y + b) for a, b in ((-.125, -.125), (.125, -.125), (.125, .125), (-.125, .125))]) for j, y in enumerate((-.375, -.125, .125, .375)) for x in (-.5, -.25, 0, .25, .5)) if len(c) >= 3 and area(c) > .01]
    return bed(EARTH, -.02) + paving(cells, COB, COB2, EARTH, seed, gap=.014, bevel=.02)


def awning(w, d, z, a, b, n=6, drop=.16):
    """Striped cloth sloping to the front, with a scalloped edge."""
    out = Part()
    for i in range(n):
        x, col = -w / 2 + w * (i + .5) / n, a if i % 2 else b
        s = Part()
        t = w / n / 2
        s.v = [(x - t, d / 2, z), (x + t, d / 2, z), (x + t, -d / 2, z - drop), (x - t, -d / 2, z - drop), (x + t * .9, -d / 2, z - drop - .07), (x, -d / 2, z - drop - .1), (x - t * .9, -d / 2, z - drop - .07)]
        for f in ((3, 2, 1, 0), (6, 5, 4, 2, 3)): s.face(f, col, 'Leaf')
        for f in ((0, 1, 2, 3), (3, 2, 4, 5, 6)): s.face(f, dark(col, .25), 'Leaf')
        out += s
    return out


def lamp(col=SUN, r=.07):
    return lathe([(r * .4, 0), (r, r * .8), (r * .9, r * 1.6), (r * .35, r * 2.2)], 7, col, 'Glow', cols=[light(col, .3), light(col, .15), col]) + lathe([(r * .5, r * 2.1), (r * .3, r * 2.5), (0, r * 2.6)], 6, NIGHT, 'Wood')


def stall(a, b, goods):
    out = many(tube([(x * .33, y * .24, 0), (x * .33, y * .24, .8 if y > 0 else .66)], [.025, .025], 5, WOOD2, 'Wood') for x in (-1, 1) for y in (-1, 1))
    out += box(.76, .42, .05, WOOD, 'Wood', .01).at(0, 0, .28) + box(.72, .38, .26, dark(WOOD, .15), 'Wood', .01).at(0, .01, 0)
    return out + awning(.86, .66, .84, a, b).at(0, -.02) + goods.at(0, -.02, .33) + lamp().scale(.8).at(.3, -.3, .44)


def fruit():
    return spill(9, .26, lambda r, i: ball(.055, (ROSE, SUN, '#8cc152')[i % 3], 'Leaf').at(0, 0, .04), 4).scale(1.05, .55, 1)


def pots():
    return jar(.07, .16, TEAL, CREAM).at(-.2, 0) + jar(.09, .2, ROSE, SUN).at(0, .02) + jar(.06, .13, SUN, NIGHT).at(.19, -.02)


def build():
    P = {}
    P['floor'] = cobbles(3)
    P['wall'] = block('#6a4a48', '#8c6bb0', lip=TEAL, alt='#7a5aa0', seed=4, mat='Wood', top_mat='Leaf')
    P['buildable'] = plot('#8d6250', SUN, top='#c9936a', mat='Wood', trim_mat='Wood', base='#5f4038')
    P['rock'] = crate(.52, .4, '#a8703f', WOOD2).rz(8).at(-.06, .05) + crate(.34, .27, '#bd8450', WOOD2).rz(-20).at(-.05, .04, .4) + barrel(.15, .36, '#9a6238', '#4c4a5c').at(.28, -.22) + many(ball(.05, ROSE, 'Leaf').at(-.12 + .09 * i, .04, .7) for i in range(3))
    post = lambda x: tube([(x, 0, 0), (x, 0, .98)], [.05, .04], 7, WOOD2, 'Wood') + lathe([(.09, 0), (.07, .08)], 8, NIGHT, 'Wood').at(x, 0)
    door = [(-.42, 0), (.42, 0), (.42, .74), (-.42, .74)]
    P['source'] = post(-.46) + post(.46) + awning(1.06, .4, 1.06, ROSE, CREAM, 8, .14) + panel(door, ['#8a4f9c', '#5b3a86', '#352560', '#1c1638'], centre=(0, .36), y=.04, depth=.06)
    swirl = panel([(.4 * math.cos(math.radians(a)), .42 + .37 * math.sin(math.radians(a))) for a in range(0, 360, 24)], ['#ffab4a', '#ffd07a', '#ffe9b8', '#ffffff'], centre=(0, .42), y=0, depth=.05)
    P['gate'] = post(-.48) + post(.48) + beam((-.56, 0, .96), (.56, 0, .96), .09, .08, TEAL) + many(lamp((SUN, ROSE, '#7fe0d0')[i % 3], .055).at(-.36 + .24 * i, -.06, .8 - .04 * (i in (1, 2))) for i in range(4)) + swirl
    P['prop_1'] = stall(ROSE, CREAM, fruit())
    P['prop_2'] = stall(TEAL, CREAM, pots())
    pole = tube([(0, 0, 0), (.02, 0, .95)], [.045, .03], 6, WOOD2, 'Wood')
    P['prop_3'] = pole + beam((-.3, 0, .9), (.34, 0, .9), .03, .03, WOOD2, 'Wood') + lamp(SUN, .1).at(-.26, 0, .62) + lamp(ROSE, .085).at(.28, 0, .66) + lamp('#7fe0d0', .07).at(.05, -.05, .7) + crate(.24, .18, WOOD, WOOD2).at(.2, .16)
    P['prop_4'] = barrel(.18, .42, '#9a6238', '#4c4a5c').at(-.18, .08) + crate(.34, .26, '#a8703f', WOOD2).rz(14).at(.18, .02) + jar(.1, .24, TEAL, CREAM, lid=SUN).at(.17, 0, .26) + spill(5, .1, lambda r, i: ball(.05, SUN, 'Leaf').at(0, 0, .03), 2).at(-.18, .08, .4)
    return P
