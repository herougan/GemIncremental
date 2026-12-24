"""Mad Laboratory: neon, coils, conveyor belts."""
from bits import *

SHADE = '#120f3c'
PLATE, PLATE2, WALL, WALL2, WHITE, STEEL = '#b3bbe6', '#9fa8d8', '#3a3d80', '#474b96', '#eef1ff', '#7f88bd'
CYAN, PINK, LIME, YEL, BLK, COPPER = '#2ff5e0', '#ff4fc0', '#a4ff4a', '#ffd23a', '#23234a', '#e08a4a'


def bolt(x, y, z, r=.02, col=STEEL): return cyl(r, .012, 6, col, 'Metal', .005).at(x, y, z)


def tank(h=.72, r=.2, fluid=LIME):
    out = cyl(r * 1.25, .12, 9, STEEL, 'Metal', .025) + lathe([(r, .12), (r, h * .84)], 9, fluid, 'Glow', cols=[mix(fluid, '#1f6a5a', .35)]) + lathe([(r, h * .84), (r, h)], 9, '#c4f6ff', 'Glow', cols=['#9fd8f0'])
    return out + cyl(r * 1.22, .1, 9, STEEL, 'Metal', .025).at(0, 0, h) + many(ball(s, light(fluid, .6), 'Glow', 0).at(x, -r * .96, z) for x, z, s in ((-.05, .24, .025), (.04, .36, .02), (-.02, .48, .03), (.07, .54, .018)))


def build():
    P = {}
    def plate(t, half=False):
        out = bed('#4c5296', -.02, 'Metal', sides='#33366e')
        cells_ = [rect(1, 1)] if not half else [[(-.5, -.5), (.5, -.5), (.5, 0), (-.5, 0)], [(-.5, 0), (.5, 0), (.5, .5), (-.5, .5)]]
        return out + many(prism(inset(c, .02), -.02, 0, k, 'Metal', .012, top=k, edge='#d6dcff', skirt=False) for c, k in zip(cells_, (t, PLATE2)))
    P['floor'] = plate(PLATE) + many(bolt(x, y, 0, .022, '#8f98cc') for x in (-.4, .4) for y in (-.4, .4))
    chev = lambda y, c: prism([(-.2, y - .09), (0, y + .05), (.2, y - .09), (.2, y + .01), (0, y + .15), (-.2, y + .01)], -.004, .005, c, 'Metal', 0, top=c, skirt=False)
    belt = bed('#4c5296', -.02, 'Metal', sides='#33366e') + prism(rect(.7, .96), -.02, 0, '#6a72ae', 'Metal', .01, top='#7a82bc', skirt=False) + many(prism(rect(.12, .96), -.02, .012, STEEL, 'Metal', .01, top='#c4cbee', skirt=False).at(x, 0) for x in (-.42, .42))
    P['floor_2'] = belt + chev(-.3, YEL) + chev(-.03, YEL) + chev(.24, YEL)
    P['floor_3'] = plate(PLATE, True) + many(prism(rect(w, d), -.002, .006, CYAN, 'Glow', 0, top='#7ff0ea', skirt=False).at(x, y) for w, d, x, y in ((.3, .024, -.2, .25), (.024, .17, -.05, .177), (.22, .024, .05, .1))) + cyl(.045, .012, 8, CYAN, 'Glow', .005, top='#c4fffa').at(.17, .1)
    side = lambda c: many((box(.86, .02, .04, c, 'Glow', .006).at(0, -.5, .2) + many(box(.12, .02, .1, '#565ba6', 'Metal', .008).at(x, -.498, .05) for x in (-.3, 0, .3))).rz(90 * k) for k in range(4))
    top = lambda s: block('#2c2e66', WALL, lip='#565ba6', lip_h=.07, alt=WALL2, bumps=0, n=2, seed=s, bevel=.035, edge='#8a90dc', mat='Metal')
    P['wall'] = top(1) + side('#25b8c0') + many(box(w, d, .035, '#565ba6', 'Metal', .012).at(x, y, WALL_TOP) for w, d, x, y in ((.36, .3, -.22, .2), (.24, .4, .28, -.14))) + tube([(-.22, .05, WALL_TOP + .02), (-.22, -.3, WALL_TOP + .02), (.16, -.3, WALL_TOP + .02)], .028, 5, COPPER, 'Metal')
    P['wall_2'] = top(2) + side(PINK) + box(.62, .42, .22, '#565ba6', 'Metal', .03).at(0, .1, WALL_TOP) + many(box(.5, .03, .018, BLK, 'Metal', 0).at(0, .02 + .08 * k, WALL_TOP + .22) for k in range(3)) + many(box(.045, .02, .045, c, 'Glow', 0).at(-.2 + .1 * k, -.115, WALL_TOP + .1) for k, c in enumerate((LIME, YEL, CYAN, PINK, LIME))) + tube([(-.38, -.3, WALL_TOP), (-.38, -.3, WALL_TOP + .14), (.38, -.3, WALL_TOP + .14), (.38, -.3, WALL_TOP)], .035, 6, PINK, 'Glow', cols=['#c23a9a', '#ff7ad0', '#c23a9a'])
    P['buildable'] = plot(WHITE, CYAN, top='#ffffff', trim_mat='Glow', mat='Metal', base='#5a5fa8', base_mat='Metal') + many(prism(ngon(3, .06, 90 * k + 45), .07, .085, YEL, 'Metal', .006, skirt=False).rz(0).at(x, y) for k, (x, y) in enumerate(((.45, .45), (-.45, .45), (-.45, -.45), (.45, -.45))))
    cell = box(.78, .78, .1, BLK, 'Metal', .025, cut=.08) + box(.68, .68, .42, '#6d76b4', 'Metal', .04, cut=.08).at(0, 0, .1) + box(.78, .78, .1, YEL, 'Metal', .03, cut=.08).at(0, 0, .5)
    P['rock'] = cell + many((box(.3, .03, .24, BLK, 'Metal', .01).at(0, -.345, .19) + box(.22, .03, .16, CYAN, 'Glow', .015).at(0, -.36, .23) + many(box(.07, .05, .44, STEEL, 'Metal', .012).at(x, -.345, .08) for x in (-.24, .24))).rz(90 * k) for k in range(4)) + hoop(.12, .19, .59, .63, 8, BLK, 'Metal', .01)
    ring = Part()
    for i in range(10): ring += slab([(-.18, .45), (.18, .45), (.21, .62), (-.21, .62)], -.17, .17, WHITE if i % 2 else STEEL, 'Metal', .025).ry(36 * i + 18).at(0, 0, .6)
    ring += many(slab([(-.05, .5), (.05, .5), (.06, .57), (-.06, .57)], -.19, -.16, c, 'Glow', .008).ry(36 * i + 18).at(0, 0, .6) for i, c in ((k, (CYAN, PINK)[k % 2]) for k in range(10)))
    ring += panel([(.46 * math.cos(math.radians(a)), .6 + .46 * math.sin(math.radians(a))) for a in range(0, 360, 36)], ['#3ff0ea', '#2a86d0', '#4a3ab0', '#1c1450'], y=-.02, depth=.12)
    P['source'] = ring + box(.96, .56, .14, '#565ba6', 'Metal', .03, cut=.08) + many(box(.18, .4, .34, STEEL, 'Metal', .03).at(s * .56, .02) + tube([(s * .62, .1, .3), (s * .74, .1, .7), (s * .52, .1, 1.06)], .035, 5, COPPER, 'Metal') for s in (-1, 1))
    coil = cyl(.26, .14, 8, '#565ba6', 'Metal', .03) + lathe([(.13, .14), (.1, .8)], 8, COPPER, 'Metal') + many(hoop(.09, .15 - .008 * k, 0, .045, 8, '#ffb070' if k % 2 else COPPER, 'Metal', .012).at(0, 0, .22 + .1 * k) for k in range(5))
    P['prop_1'] = coil + lathe([(.1, .8), (.25, .86), (.27, .92), (.22, .98), (0, 1.0)], 9, WHITE, 'Metal', cols=[STEEL, STEEL, WHITE, WHITE]) + ball(.08, CYAN, 'Glow', 0, low=PINK).at(0, 0, 1.06) + many(tube([(x * .22, y * .22, .93), (x * .3 + .03, y * .3, 1.02), (x * .34 - .03, y * .34, 1.0), (x * .44, y * .44, 1.12)], [.014, .012, .01, 0], 3, '#c4fffa', 'Glow', caps=False) for x, y in ((1, -.3), (-.8, -.6), (.1, .9)))
    P['prop_2'] = tank() + many(tube([(s * .24, .05, .06), (s * .34, .05, .3), (s * .22, .05, .76)], .028, 5, COPPER, 'Metal') for s in (-1, 1)) + ball(.09, '#d6ffb0', 'Glow', 1, 1.1, low='#6fc84a').at(.0, -.13, .4)
    flask = lathe([(.1, 0), (.22, .08), (.27, .22), (.27, .24)], 9, PINK, 'Glow', cols=['#c02a8a', '#e83aa8', '#ff9ade']) + lathe([(.265, .24), (.2, .38), (.08, .48), (.07, .72), (.1, .76), (.07, .76), (0, .7)], 9, '#cfe6ff', 'Ice', cols=['#a8c6f0', '#bcd6fa', '#cfe6ff', WHITE, WHITE, '#8fa6d8'])
    P['prop_3'] = flask.at(-.06, 0, .06) + hoop(.14, .2, 0, .08, 8, STEEL, 'Metal', .02).at(-.06, 0) + (lathe([(.09, 0), (.09, .2)], 7, LIME, 'Glow', cols=['#7ad83a']) + lathe([(.09, .2), (.09, .34), (.11, .36), (.07, .36), (0, .3)], 7, '#cfe6ff', 'Ice', cols=['#bcd6fa', WHITE, WHITE, '#8fa6d8'])).at(.28, -.12) + many(ball(r, '#ffb0e6', 'Glow', 0).at(x, y, z) for x, y, z, r in ((-.02, 0, .92, .04), (.05, -.02, 1.02, .028)))
    arm = cyl(.2, .1, 8, BLK, 'Metal', .02) + cyl(.15, .14, 8, YEL, 'Metal', .03).at(0, 0, .1) + beam((0, 0, .2), (-.14, .04, .62), .11, .11, YEL, 'Metal', .025) + ball(.09, STEEL, 'Metal', 1).at(-.14, .04, .64) + beam((-.14, .04, .64), (.26, -.1, .86), .08, .08, YEL, 'Metal', .02) + ball(.065, STEEL, 'Metal', 0).at(.26, -.1, .86)
    P['prop_4'] = arm + beam((.26, -.1, .86), (.31, -.13, .68), .055, .055, STEEL, 'Metal') + many(tube([(.31, -.13, .68), (.31 + s * .08, -.13, .6), (.31 + s * .035, -.13, .48)], [.025, .025, .012], 4, STEEL, 'Metal') for s in (-1, 1)) + crystal(.035, .1, CYAN, 5, 'Glow').at(.31, -.13, .44) + tube([(-.06, .07, .22), (-.26, .1, .44), (-.18, .08, .66)], .02, 4, PINK, 'Glow')
    desk = box(.74, .36, .34, '#565ba6', 'Metal', .03, cut=.03) + box(.76, .24, .05, WHITE, 'Metal', .015, bottom=True).rx(-24).at(0, -.1, .36) + slab(rect(.62, .34), -.03, .03, BLK, 'Metal', .02).at(0, .1, .62) + slab(rect(.54, .26), -.045, -.028, '#1f7f9a', 'Glow', .006, top='#2494a8').at(0, .1, .62)
    P['prop_5'] = desk + many(box(.05, .012, h, CYAN, 'Glow', 0).at(-.2 + .08 * k, .05, .51) for k, h in enumerate((.06, .12, .17, .1, .14, .08))) + many(ball(.026, c, 'Glow', 0).at(-.26 + .1 * k, -.13, .42) for k, c in enumerate((PINK, YEL, LIME, YEL, PINK, CYAN))) + many(box(.12, .02, .16, BLK, 'Metal', 0).at(x, -.18, .08) for x in (-.2, 0, .2))
    gear = lambda r, d, c: hoop(r * .38, r * .8, 0, d, 8, c, 'Metal', .015) + around(box(r * .24, r * .3, d, c, 'Metal', .012), 7, r * .88)
    P['prop_6'] = gear(.3, .1, COPPER).rx(74).rz(12).at(-.05, .1, .3) + gear(.2, .09, STEEL).at(.22, -.18, 0) + gear(.15, .08, YEL).rx(62).rz(-40).at(-.28, -.16, .13) + tube([(.36, .22, 0), (.36, .22, .4), (.12, .24, .52)], .055, 6, STEEL, 'Metal') + hoop(.05, .085, 0, .05, 7, PINK, 'Glow', .01).at(.36, .22, .22)
    return P
