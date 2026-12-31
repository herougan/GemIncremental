"""Orchard Uprising: a sunny farm where everything edible is angry."""
from bits import *

SHADE = '#3a2a4a'
SOIL, STRAW, STRAW2, GRASS, GRASS2 = '#8a5836', '#e8c88e', '#d9b173', '#74bd45', '#9ad653'
BARN, WHITE, WOOD, LEAF = '#d5483c', '#fff3df', '#b57a48', '#4f9a3a'


def leafy(r, col, n=6, seed=0, h=.6):
    """A cabbage: a ball in a cup of leaves."""
    return around(frond(r * 1.25, r * 1.1, .3, col, lift=.8, segs=2, tip=light(col, .3)), n, r * .1, seed * 13) + ball(r * .62, light(col, .22), 'Leaf', 1, .9, low=col).at(0, 0, r * .55)


def carrot_top(h, seed): return tuft(5, h, '#5fae3c', seed, .02, .025, lean=.8) + cyl(.045, .04, 6, '#f08a3c', 'Leaf', .012)


def pumpkin(r, col='#f0862e', seed=0):
    out = Part()
    for i in range(8):
        out += ball(r * .52, col, 'Leaf', 0, .95, low=dark(col, .3)).scale(.8, 1, 1).at(0, -r * .5, r * .5).rz(45 * i + seed)
    return out + tube([(0, 0, r * .85), (.01, 0, r * 1.15), (r * .25, 0, r * 1.3)], [r * .14, r * .1, r * .08], 5, '#6d8a3a', 'Leaf')


def sunflower(h, r):
    out = tube([(0, 0, 0), (.01, .01, h * .5), (0, -.03, h)], [.028, .024, .02], 5, LEAF, 'Leaf', caps=False)
    head = prism(star(9, r, r * .62), 0, r * .2, '#ffc52e', 'Leaf', r * .08, top='#ffd34a') + lathe([(r * .56, r * .12), (r * .5, r * .34), (0, r * .42)], 8, '#7a4526', 'Leaf', cols=['#5d3219', '#8a5230'])
    return out + head.rx(62).at(0, -.05, h) + many(frond(.2, .12, .5, LEAF, segs=2, lift=.4).rz(a).at(0, 0, z) for a, z in ((70, h * .35), (-80, h * .5)))


def build():
    P = {}
    straws = lambda n, seed: spill(n, .36, lambda r, i: box(.13, .014, .012, '#f6e0a0', 'Ground', 0).rz(r.uniform(0, 180)), seed)
    P['floor'] = ground(STRAW, STRAW2, 11, joint=dark(STRAW, .12))
    P['floor_2'] = ground(STRAW, STRAW2, 12, joint=dark(STRAW, .12), n=3) + straws(6, 2) + tuft(3, .07, GRASS, 1, .025, .018).at(.33, -.3)
    P['floor_3'] = ground(STRAW, STRAW2, 13, joint=dark(STRAW, .12), n=3) + spill(3, .32, lambda r, i: flat_stone(r, .06 - .01 * i, '#c9b49a', .018, 5), 5, .15) + spill(4, .36, lambda r, i: prism(ngon(4, .03, r.uniform(0, 90), .018), 0, .01, '#ffd9e2', 'Ground', 0), 8, .1)
    P['wall'] = block(SOIL, GRASS, lip=dark(GRASS, .12), alt=GRASS2, bumps=.04, seed=5, top_mat='Leaf') + tuft(4, .1, GRASS2, 4, .04).at(-.25, .2, WALL_TOP) + flower(.1, .055, '#fff6ff', '#ffc52e').at(.2, .1, WALL_TOP) + flower(.08, .05, '#ffd0de', '#ffe48a').at(.31, -.18, WALL_TOP)
    beds = block(SOIL, '#7a4a2c', lip=dark(GRASS, .12), alt='#6a3d24', bumps=.03, seed=6, top_mat='Leaf')
    P['wall_2'] = beds + leafy(.13, '#7cc46a', 5, 1).at(-.22, .2, WALL_TOP) + leafy(.12, '#a7cf5a', 5, 2).at(.22, .22, WALL_TOP) + carrot_top(.16, 1).at(-.26, -.24, WALL_TOP) + carrot_top(.14, 2).at(0, -.22, WALL_TOP) + carrot_top(.17, 3).at(.27, -.25, WALL_TOP)
    pad = prism(rect(1, 1), SLAB_BOTTOM, .07, '#a4643c', 'Wood', .03, top='#a4643c')
    for i in range(5): pad += box(.166, .88, .06, WHITE if i % 2 else '#f4ddba', 'Wood', .014).at(-.352 + .176 * i, 0, BUILDABLE_TOP - .06)
    P['buildable'] = pad + plot_ring(BUILDABLE_TOP, '#ff5d4a', '#f4ddba', 'Wood') + many(cyl(.035, .03, 5, '#ffd34a', 'Wood', .01).at(x, y, .06) for x in (-.455, .455) for y in (-.455, .455))
    P['rock'] = chunk(.8, .72, .42, '#8f96ad', 31, 14, .04, crown='#a9b2c4') + chunk(.5, .5, .3, '#a59fb0', 33, 12, .035).at(-.06, .04, .33) + chunk(.3, .26, .2, '#7f879f', 34, 10, .025).at(.3, -.28) + tuft(4, .1, GRASS2, 6, .03).at(-.32, -.3) + flower(.12, .05, '#fff6ff', '#ffc52e').at(.36, -.1)
    front = [(-.62, 0), (.62, 0), (.62, .72), (.4, 1.06), (0, 1.22), (-.4, 1.06), (-.62, .72)]
    barn = slab(front, -.12, .3, BARN, 'Wood', .025, top='#e2584a')
    for a, b in (((-.62, .72), (-.4, 1.06)), ((-.4, 1.06), (0, 1.22)), ((0, 1.22), (.4, 1.06)), ((.4, 1.06), (.62, .72))):
        barn += beam((a[0] * 1.07, .09, a[1] + .03), (b[0] * 1.07, .09, b[1] + .03), .09, .56, '#6b4550', 'Wood', .02)
    barn += panel([(-.36, 0), (.36, 0), (.36, .66), (-.36, .66)], ['#7c4a24', '#53301c', '#311b18', '#1f1218'], y=-.135, centre=(0, .3))
    for a, b in (((-.4, 0), (-.4, .72)), ((.4, 0), (.4, .72)), ((-.44, .7), (.44, .7))): barn += beam((a[0], -.15, a[1]), (b[0], -.15, b[1]), .08, .06, WHITE, 'Wood', .015)
    for s in (-1, 1):
        door = box(.34, .05, .62, '#c23c33', 'Wood', .015) + beam((-.14, -.03, .06), (.14, -.03, .56), .05, .03, WHITE, 'Wood', .008)
        barn += door.at(s * .17, 0, .02).rz(s * 62).at(s * .4, -.18, 0)
    barn += box(.24, .05, .2, WHITE, 'Wood', .02).at(0, -.13, .82) + box(.16, .06, .13, '#ffcf6b', 'Glow', .01).at(0, -.14, .85)
    P['source'] = barn + chunk(.3, .24, .14, '#f0cf6a', 3, 10, .02, 'Leaf').at(.5, -.32) + leafy(.09, '#7cc46a', 5, 1).at(-.52, -.3)
    tree = tube([(0, 0, 0), (.02, 0, .3), (-.01, 0, .6)], [.12, .08, .08], 6, '#8d5a3a') + around(tube([(0, .02, .08), (0, -.18, 0)], [.05, .015], 4, '#7d4e32', caps=False), 4, .02, 30)
    tree += chunk(.98, .94, .74, '#5fae3c', 41, 15, .045, 'Leaf', crown='#8fd04a').at(0, 0, .46)
    for a, z in ((-90, .7), (-30, .9), (-150, .92), (-60, .62), (-125, .64), (30, .8), (150, .75), (-88, 1.02)):
        tree += ball(.065, '#e8392f', 'Leaf', 0, low='#a51f2a').rz(20).at(.44 * math.cos(math.radians(a)) * (1.18 - z * .25), .44 * math.sin(math.radians(a)) * (1.18 - z * .25), z)
    P['prop_1'] = tree
    P['prop_2'] = sunflower(.78, .2) + sunflower(.58, .16).rz(25).at(-.22, -.1) + sunflower(.46, .14).rz(-30).at(.22, -.12) + tuft(5, .1, GRASS2, 3, .1).at(0, -.05)
    P['prop_3'] = pumpkin(.22) + pumpkin(.14, '#f5a03a', 20).at(.3, -.14) + pumpkin(.1, '#e8702a', 10).at(-.24, -.22) + tube([(0, .05, .28), (-.2, .1, .06), (-.34, -.05, .03), (-.22, -.22, .1)], .018, 4, LEAF, 'Leaf', caps=False) + frond(.18, .17, .4, LEAF, segs=2, lift=.3).rz(110).at(-.3, .05, .03)
    crow = beam((0, 0, 0), (0, 0, .72), .06, .06, WOOD) + beam((-.36, 0, .56), (.36, 0, .56), .05, .05, WOOD)
    crow += prism(rect(.3, .2, .05), .3, .64, '#3f7fc4', 'Cloth', .04, taper=.8) + prism(rect(.36, .24, .05), .22, .34, '#3a5fa0', 'Cloth', .02, taper=.8)
    for s in (-1, 1): crow += beam((s * .1, 0, .57), (s * .33, 0, .55), .12, .11, '#3f7fc4', 'Cloth', .02) + tuft(4, .1, '#f0cf6a', 5, .01, .025, 'Cloth').ry(s * 90).at(s * .33, 0, .55)
    crow += ball(.15, '#f3dcaa', 'Cloth', 1, .95).at(0, 0, .78) + lathe([(.24, 0), (.22, .03), (.125, .05), (.1, .16), (0, .2)], 8, '#d9a441', 'Cloth', cols=['#b8842f', '#e2b352', '#a83a34', '#e2b352']).rx(-16).at(0, .05, .86)
    crow += many(box(.032, .02, .045, '#3a2430', 'Cloth', 0).at(x, -.145, .77) for x in (-.05, .05)) + box(.1, .02, .016, '#3a2430', 'Cloth', 0).at(0, -.14, .71)
    P['prop_4'] = crow
    roll = lathe([(0, 0), (.24, 0), (.28, .04), (.28, .38), (.24, .42), (.13, .42), (.12, .4), (0, .4)], 12, '#e9c258', 'Leaf', cols=['#b98d35', '#f4d980', '#e4ba4e', '#f4d980', '#d6a942', '#a87d2e', '#e2b54a'])
    P['prop_5'] = roll.at(0, 0, -.21).rx(90).rz(24).at(0, .04, .275) + beam((.2, -.34, 0), (.34, -.12, .66), .035, .035, WOOD) + many(beam((.2 + x, -.34, 0), (.2 + x * .9, -.31, .14), .016, .016, '#8892a6', 'Metal') for x in (-.05, 0, .05)) + tuft(6, .07, '#f0cf6a', 9, .07, .02).at(-.24, -.26)
    fence = many(prism([(-.06, 0), (.06, 0), (.06, .32), (0, .4), (-.06, .32)], 0, .04, WHITE, 'Wood', .01, bottom=True).rx(90).at(x, .16, 0) for x in (-.36, -.18, 0, .18, .36)) + many(box(.92, .04, .05, '#f0dfc4', 'Wood', .01, bottom=True).at(0, .18, z) for z in (.1, .24))
    P['prop_6'] = fence + crate(.38, .22, '#c08a55', '#a06a3e', d=.28).rz(12).at(-.1, -.16) + many(ball(.06, c, 'Leaf', 0).rz(k * 25).at(-.1 + x, -.16 + y, .23) for k, (x, y, c) in enumerate([(-.1, -.05, '#e8392f'), (0, .03, '#f2b134'), (.1, -.04, '#e8392f'), (-.04, .07, '#8fc93e'), (.03, -.08, '#e8392f')])) + leafy(.09, '#8fd06a', 5, 4).at(.3, -.14)
    return P
