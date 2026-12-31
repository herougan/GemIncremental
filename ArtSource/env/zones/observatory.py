"""The Observatory, a small place next door: midnight tiles with gold stars let into them, a brass telescope and small worlds on wires."""
from bits import *

SHADE = '#1d1a3c'
NIGHT, NIGHT2, SEAM, GOLD, SILVER = '#5a62a8', '#4c5296', '#2c2f5e', '#f3c65a', '#cfd6ea'
MARBLE, MARBLE2, STAR, WOOD, ROSE = '#e7e4f2', '#cfcbe4', '#fff2b8', '#6b4552', '#ff9ec2'


def tile(seed):
    out = bed(SEAM, -.02) + paving([rect(1, 1)], NIGHT, NIGHT2, SEAM, seed, gap=.016, bevel=.014)
    rnd = random.Random(seed)
    for _ in range(7): out += prism(star(4, *(lambda r: (r, r * .36))(rnd.uniform(.025, .055))), 0, .004, STAR, 'Stone', 0, top=STAR).at(rnd.uniform(-.38, .38), rnd.uniform(-.38, .38), -.001)
    return out


def telescope():
    out = many(beam((0, 0, .46), (.24 * math.cos(math.radians(a)), .24 * math.sin(math.radians(a)), 0), .04, .04, WOOD) for a in (90, 210, 330)) + ball(.07, GOLD, 'Metal').at(0, 0, .42)
    barrel_ = lathe([(.05, -.34), (.065, -.34), (.065, -.12), (.085, -.1), (.085, .16), (.11, .18), (.11, .46), (.13, .46), (.13, .52), (.1, .52), (0, .48)], 10, GOLD, 'Metal', cols=[GOLD, WOOD, GOLD, light(GOLD, .1), GOLD, SILVER, GOLD, light(GOLD, .3), GOLD, '#8fd0ff'])
    return out + barrel_.rx(48).rz(24).at(0, 0, .58)


def worlds():
    """Small worlds going round a lamp."""
    out = lathe([(.2, 0), (.16, .07), (.05, .1), (.035, .5)], 10, WOOD, 'Wood') + ball(.1, STAR, 'Glow').at(0, 0, .62)
    for r, a, size, col, tilt in ((.24, 30, .055, '#6fc4e8', 8), (.34, 200, .07, ROSE, -10)):
        ring = hoop(r - .012, r + .012, -.012, .012, 20, GOLD, 'Metal') + ball(size, col, 'Stone').at(r * math.cos(math.radians(a)), r * math.sin(math.radians(a)))
        out += ring.rx(tilt).at(0, 0, .62)
    return out


def dome():
    out = lathe([(.36, 0), (.36, .3), (.4, .32), (.4, .38)], 14, MARBLE, 'Stone', cols=[MARBLE, GOLD, GOLD])
    out += lathe([(.37, .38), (.34, .54), (.24, .68), (.1, .755), (0, .765)], 14, '#3d58a8', 'Metal', cols=['#3d58a8', '#4c6abc', '#6484d0', '#7f9be0'])
    slit = Part()
    for i in range(4):
        a0, a1 = math.radians(20 + i * 20), math.radians(40 + i * 20)
        slit += beam((0, -.375 * math.cos(a0), .38 + .395 * math.sin(a0)), (0, -.375 * math.cos(a1), .38 + .395 * math.sin(a1)), .1, .03, STAR, 'Glow', 0)
    return out + slit + panel(arch(.16, .24), ['#6b4552', '#4a2f42'], 'Stone', y=-.362)


def pedestal():
    out = pillar(.13, .5, MARBLE, MARBLE2)
    return out + (prism(star(5, .2, .09), -.035, .035, STAR, 'Glow', .015, top=STAR, bottom=True)).rx(90).at(0, 0, .72) + tube([(0, 0, .48), (0, 0, .56)], [.02, .02], 5, GOLD, 'Metal')


def build():
    P = {}
    P['floor'] = tile(5)
    P['wall'] = block('#474a86', MARBLE, lip=GOLD, lip_h=.07, alt=MARBLE2, seed=3)
    P['buildable'] = plot('#8f8cc8', GOLD, top='#b8b5e2', trim_mat='Metal', poly=ngon(12, .48), base='#5d5a98')
    P['rock'] = chunk(.74, .66, .54, '#77719c', 31, 14, .04, crown='#a49dc6') + crystal(.09, .34, '#8fd0ff', 5).rx(16).at(.2, -.2, .2) + crystal(.07, .26, '#c5a5ff', 5).ry(-22).at(-.18, -.2, .24) + chunk(.26, .24, .18, '#8a84b0', 7, 9, .02).at(.32, -.24)
    side = lambda x: pillar(.07, .78, MARBLE, GOLD, trim_mat='Metal').at(x, 0)
    door = arch(.78, .84)
    top = many(beam((.46 * math.cos(math.radians(a)), 0, .76 + .28 * math.sin(math.radians(a))), (.46 * math.cos(math.radians(a + 30)), 0, .76 + .28 * math.sin(math.radians(a + 30))), .08, .08, MARBLE2, 'Stone') for a in range(0, 180, 30))
    P['source'] = side(-.46) + side(.46) + top + panel(door, ['#7a62c8', '#4b3f9a', '#2a2664', '#14123a'], centre=(0, .4), y=.03, depth=.06)
    swirl = panel([(.38 * math.cos(math.radians(a)), .46 + .38 * math.sin(math.radians(a))) for a in range(0, 360, 24)], ['#7ab8ff', '#b0d8ff', '#e2f3ff', '#ffffff'], centre=(0, .46), y=0, depth=.05)
    P['gate'] = side(-.46) + side(.46) + top + swirl + prism(star(5, .13, .055), -.03, .03, STAR, 'Glow', .01, top=STAR, bottom=True).rx(90).at(0, -.02, 1.1)
    P['prop_1'] = telescope()
    P['prop_2'] = worlds()
    P['prop_3'] = dome()
    P['prop_4'] = pedestal()
    return P
