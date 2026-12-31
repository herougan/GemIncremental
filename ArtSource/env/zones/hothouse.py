"""The Hothouse, a small place next door: warm clay tiles, white iron and glass, long beds of soil and big, eager plants."""
from bits import *

SHADE = '#24403a'
CLAY, CLAY2, GROUT, IRON, GLASS = '#d98f66', '#c67a55', '#8f5a45', '#f1f0e4', '#a6e0d6'
SOIL, LEAF, LEAF2, LIME, PINK, GOLD = '#5b3b2e', '#3f8f4d', '#66b257', '#b5dd62', '#ff7fa5', '#ffc94d'


def tiles(seed):
    cells = [rect(.5, .5)] * 4
    cells = [[(x + a * .25, y + b * .25) for x, y in rect(.5, .5)] for a in (-1, 1) for b in (-1, 1)]
    return bed(GROUT, -.02) + paving(cells, CLAY, CLAY2, GROUT, seed, gap=.012, bevel=.014)


def big_leaf(l, w, droop, turn, z, col=LEAF, tip=LEAF2): return frond(l, w, droop, col, segs=3, tip=tip).rz(turn).at(0, 0, z)


def pot(r=.2, h=.24, col='#c4683f'):
    return lathe([(r * .7, 0), (r * .92, h * .78), (r * 1.08, h * .8), (r * 1.08, h), (r * .9, h), (r * .88, h - .03), (0, h - .02)], 10, col, 'Stone', cols=[dark(col, .1), col, light(col, .12), light(col, .2), dark(col, .1), SOIL])


def glasshouse():
    """A little glazed frame over seedlings."""
    out = box(.7, .5, .16, IRON, 'Wood', .015) + spill(8, .26, lambda r, i: tuft(3, .12, LEAF2, i, .03), 3).scale(1, .7, 1).at(0, 0, .15)
    ridge, low = .56, .36
    for y in (-1, 1):
        s = Part()
        s.v = [(-.33, y * .24, low), (.33, y * .24, low), (.33, 0, ridge), (-.33, 0, ridge)]
        if y > 0: s.face((3, 2, 1, 0), GLASS, 'Ice')
        else: s.face((0, 1, 2, 3), GLASS, 'Ice')
        out += s
        for x in (-1, 0, 1): out += beam((x * .33, y * .24, low), (x * .33, 0, ridge), .028, .028, IRON) + beam((x * .33, y * .24, .14), (x * .33, y * .24, low), .028, .028, IRON)
        out += beam((-.35, y * .24, low), (.35, y * .24, low), .03, .03, IRON)
    return out + beam((-.36, 0, ridge), (.36, 0, ridge), .035, .035, IRON)


def pitcher():
    """Hungry-looking, but only for flies."""
    out = pot()
    for i, (a, h) in enumerate(((20, .62), (140, .5), (255, .7))):
        x, y = .12 * math.cos(math.radians(a)), .12 * math.sin(math.radians(a))
        out += tube([(0, 0, .22), (x, y, h * .6), (x * 1.5, y * 1.5, h)], [.02, .045, .075], 7, LEAF2, 'Leaf') + lathe([(.075, 0), (.1, .03), (.06, .035), (0, .0)], 8, PINK, 'Leaf', cols=[PINK, light(PINK, .3), dark(PINK, .4)]).at(x * 1.5, y * 1.5, h)
    return out + many(big_leaf(.34, .1, .5, a, .22) for a in (70, 190, 310))


def palm():
    out = pot(.19, .22, '#4f86a6') + tube([(0, 0, .2), (.03, 0, .5), (0, 0, .78)], [.06, .05, .045], 7, '#8b6a45', 'Wood')
    return out + many(big_leaf(.44, .13, .75, a * 51 + 10, .76, LEAF, LIME) for a in range(7)) + many(big_leaf(.26, .09, .3, a * 90 + 30, .78, LEAF2, LIME) for a in range(4))


def sunflowers():
    out = box(.72, .34, .2, IRON, 'Wood', .015) + box(.66, .28, .02, SOIL, 'Ground', 0).at(0, 0, .19)
    for x, h, s in ((-.22, .56, .11), (.02, .72, .14), (.24, .5, .1)):
        out += tube([(x, 0, .2), (x + .02, -.02, h)], [.018, .014], 5, LEAF, 'Leaf') + big_leaf(.2, .07, .4, 40 + x * 200, h * .6).at(x, 0)
        out += (prism(star(10, s, s * .62), 0, .03, GOLD, 'Leaf', .008) + ball(s * .45, '#7a4526', 'Leaf', 1, .5).at(0, 0, .03)).rx(62).at(x + .02, -.04, h)
    return out


def build():
    P = {}
    P['floor'] = tiles(2)
    P['wall'] = block(IRON, LEAF, lip=GLASS, alt=LEAF2, seed=7, bumps=.05, top_mat='Leaf')
    P['buildable'] = plot('#efe9d6', LIME, top='#77503c', trim_mat='Leaf', base='#d9cfb8')
    P['rock'] = pot(.24, .3).at(-.14, .06) + pot(.17, .2, '#d98a5a').at(.24, -.16) + chunk(.46, .42, .3, LEAF, 9, 12, .03, 'Leaf', crown=LIME).at(-.14, .06, .27) + chunk(.3, .28, .2, LEAF2, 5, 10, .02, 'Leaf', crown=LIME).at(.24, -.16, .18) + flower(.14, .07, PINK, GOLD).at(-.1, .0, .5)
    frame = many(beam((x * .48, 0, 0), (x * .48, 0, .72), .06, .06, IRON) for x in (-1, 1)) + many(beam((.48 * math.cos(math.radians(a)), 0, .72 + .3 * math.sin(math.radians(a))), (.48 * math.cos(math.radians(a + 30)), 0, .72 + .3 * math.sin(math.radians(a + 30))), .055, .06, IRON) for a in range(0, 180, 30))
    door = [(-.43, 0), (.43, 0), (.43, .7), (0, .95), (-.43, .7)]
    P['source'] = frame + panel(door, ['#4f8f5a', '#2f6a4c', '#1c4a3c', '#0f2f2a'], centre=(0, .42), y=.02, depth=.07) + many(big_leaf(.24, .09, .6, a, .04) for a in (200, 340)).at(0, -.05)
    swirl = panel([(.4 * math.cos(math.radians(a)), .45 + .38 * math.sin(math.radians(a))) for a in range(0, 360, 24)], ['#8fdc5a', '#bdf08a', '#e6ffc4', '#ffffff'], centre=(0, .45), y=0, depth=.05)
    vines = many(chunk(.16, .14, .12, LEAF2, i, 8, .012, 'Leaf', crown=LIME).at(.5 * math.cos(math.radians(a)), -.03, .68 + .32 * math.sin(math.radians(a))) for i, a in enumerate((10, 50, 95, 130, 170))) + flower(.05, .06, PINK, GOLD).at(.2, -.09, .98)
    P['gate'] = frame + swirl + vines
    P['prop_1'] = glasshouse()
    P['prop_2'] = pitcher()
    P['prop_3'] = palm()
    P['prop_4'] = sunflowers()
    return P
