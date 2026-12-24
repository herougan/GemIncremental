"""Frozen Reach: pale blue, aurora, snowfall."""
from bits import *

SHADE = '#1c2a6a'
ICE, ICE2, SNOW, SNOW2, DEEP, GLACIER = '#9fd4f0', '#86c0e8', '#ffffff', '#e3ecfa', '#4f7fc0', '#6fb2e6'
WOOD, FUR, WARM, AURORA = '#8a5a44', '#c98a5e', '#ff9d4d', '#6dffd0'


def snowcap(w, d, h, seed): return chunk(w, d, h, SNOW2, seed, 12, .02, 'Ground', crown=SNOW, flat=.15, boxy=.2)


def icicle(h, r, col='#c4ecff'): return lathe([(0, -h), (r * .55, -h * .5), (r, 0)], 5, col, 'Ice', cols=[light(col, .3), col])


def pine(h, r, seed=0):
    out = cyl(r * .22, h * .22, 5, WOOD, 'Wood', 0)
    for i, (z, k) in enumerate(((.14, 1), (.4, .76), (.64, .5))):
        out += lathe([(r * k * .55, h * z), (r * k, h * (z - .04)), (r * k * .8, h * (z + .07)), (r * .12 * k, h * (z + .36))], 8, '#3f7f86', 'Leaf', seed * 20 + i * 22, cols=['#27545f', SNOW, '#3f8088' if i < 2 else '#5a9aa0'])
    return out + lathe([(r * .2, h * .86), (0, h * 1.02)], 8, SNOW, 'Leaf')


def build():
    P = {}
    g = lambda s, n=4: ground(ICE, ICE2, s, joint='#c9ecfa', sides=DEEP, n=n, bumps=.006, mat='Ice')
    crack = lambda s, pts, w=.014: many(prism([(a[0], a[1] - w), (b[0], b[1] - w * .4), (b[0], b[1] + w * .4), (a[0], a[1] + w)], -.004, .005, '#e2f8ff', 'Ice', 0, top='#e2f8ff', skirt=False).rz(s) for a, b in zip(pts, pts[1:]))
    P['floor'] = g(1)
    P['floor_2'] = g(2, 3) + crack(20, [(-.36, -.1), (-.1, .04), (.14, -.02), (.34, .14)]) + crack(20, [(-.1, .04), (.02, .28)]) + prism([(q[0] * 1.2, q[1] * .8) for q in ngon(7, .13, 10)], -.005, .018, SNOW2, 'Ground', .014, top=SNOW, skirt=False).at(.24, -.27)
    P['floor_3'] = g(3, 3) + prism([(q[0] * 1.3, q[1] * .8) for q in ngon(7, .16, 10)], -.005, .02, SNOW2, 'Ground', .016, top=SNOW, skirt=False).at(-.2, .26) + prism(ngon(6, .1, 10), -.005, .018, SNOW2, 'Ground', .014, top=SNOW, skirt=False).at(.3, .02) + crack(-50, [(-.3, .1), (0, .02), (.24, .1)])
    P['wall'] = block(DEEP, SNOW, lip=SNOW2, lip_h=.12, alt='#e2ebfa', bumps=.09, seed=2, mat='Ice', top_mat='Ground', bevel=.03, edge=SNOW) + snowcap(.5, .4, .1, 3).at(-.14, .14, WALL_TOP - .01)
    P['wall_2'] = block(GLACIER, SNOW, lip=SNOW2, lip_h=.1, alt='#e2ebfa', bumps=.06, seed=6, mat='Ice', top_mat='Ground', bevel=.03, edge=SNOW) + many(crystal(r, h, '#8fd2f7', 6, 'Ice', s).rx(a).ry(b).at(x, y, WALL_TOP - .03) for r, h, s, a, b, x, y in ((.09, .3, 0, 6, 8, .12, .12), (.065, .2, 20, -8, 24, .26, .06), (.06, .17, 10, 14, -18, .02, .02))) + many(icicle(.14 + .05 * (i % 2), .03).at(-.3 + .16 * i, -.5, WALL_TOP - .1) for i in range(5))
    P['buildable'] = plot(WOOD, WARM, top='#a8704f', trim_mat='Glow', mat='Wood', base='#5c4a66') + many(box(.88, .02, .012, dark(WOOD, .3), 'Wood', 0).at(0, y, BUILDABLE_TOP - .006) for y in (-.18, 0, .18)) + many(snowcap(.24, .16, .06, 9 + i).at(x, y, .06) for i, (x, y) in enumerate(((-.38, .43), (.4, -.42))))
    P['rock'] = chunk(.82, .76, .62, '#4a86cc', 91, 15, .035, 'Ice', edge='#8cc4f0', crown='#a9d8f7', boxy=.75) + snowcap(.44, .4, .1, 6).at(-.05, .06, .58) + chunk(.32, .3, .24, '#5a9ada', 92, 10, .025, 'Ice', edge='#9fd2f5', crown='#b4def8').at(.28, -.28) + snowcap(.5, .24, .07, 7).at(-.2, -.3)
    cave = Part()
    for i, (x, z, w, h, r) in enumerate(((-.52, 0, .46, .74, 5), (.52, 0, .46, .78, -5), (-.36, .58, .5, .4, 24), (.36, .6, .5, .4, -24), (0, .76, .56, .36, 0))): cave += chunk(w, .56, h, GLACIER if i % 2 else '#5a9ada', 93 + i, 12, .04, 'Ice', edge='#d4f2ff', boxy=.75).ry(r).at(x, .04, z)
    cave += panel(arch(.8, .84, 6, .5), ['#7fe8f2', '#3f86c4', '#28478a', '#141f4e'], y=-.02, depth=.14, centre=(0, .36)) + many(icicle(.12 + .07 * (i % 2), .035).at(-.26 + .13 * i, -.26, .84 - abs(i - 2) * .045) for i in range(5))
    P['source'] = cave + snowcap(.62, .5, .16, 8).at(0, .04, 1.05) + snowcap(.42, .44, .12, 9).at(-.48, .04, .84) + snowcap(.42, .44, .12, 10).at(.48, .04, .86) + snowcap(.5, .26, .1, 11).at(-.6, -.26) + snowcap(.44, .24, .09, 12).at(.6, -.24)
    P['prop_1'] = pine(1.2, .4) + snowcap(.62, .56, .1, 13)
    P['prop_2'] = many(crystal(r, h, c, 6, 'Ice', s, core='#5fc0ff').rx(a).ry(b).at(x, y, -.03) for r, h, c, s, a, b, x, y in ((.15, .84, '#8fd2f7', 0, 3, -4, 0, .06), (.1, .58, '#a8e2ff', 15, 6, 22, .15, .02), (.1, .5, '#7cc0ee', 40, 10, -24, -.16, .02), (.07, .32, '#c4ecff', 5, 30, 8, .04, -.12))) + snowcap(.7, .5, .1, 14)
    snowball = lambda r, z: lathe([(r * .55, z - r * .75), (r * .93, z - r * .3), (r, z), (r * .85, z + r * .5), (r * .45, z + r * .88), (0, z + r)], 9, SNOW, 'Ground', cols=['#c4d4f2', SNOW2, SNOW, SNOW, SNOW], smooth=True).at(0, .02)
    man = snowball(.25, .19) + snowball(.175, .5) + snowball(.12, .73)
    man += cone(.028, .15, 5, '#ff8a3c', 'Ground').rx(90).at(0, -.08, .72) + many(box(.028, .02, .028, '#2a2444', 'Ground', 0).at(x, -.09, .755) for x in (-.04, .04)) + many(ball(.02, '#2a2444', 'Ground', 0).at(0, -.145 - .0 * k, .46 + .08 * k) for k in range(2))
    man += hoop(.09, .135, .6, .65, 8, '#e0463f', 'Cloth', .015) + box(.06, .03, .17, '#e0463f', 'Cloth', .01, bottom=True).rx(12).at(.07, -.14, .45) + lathe([(.125, .77), (.115, .84), (.06, .9), (0, .92)], 7, '#3f6fc0', 'Cloth', cols=['#ffe0b0', '#3f6fc0', '#5a8ad8']) + ball(.035, '#ffe0b0', 'Cloth', 0).at(0, .02, .93)
    P['prop_3'] = man + beam((.13, 0, .52), (.36, -.06, .68), .02, .02, WOOD) + beam((-.13, 0, .52), (-.36, -.06, .62), .02, .02, WOOD) + snowcap(.6, .5, .06, 15)
    ig = Part()
    for z0, z1, r0, r1, n, ph in ((0, .15, .4, .37, 9, 0), (.15, .29, .37, .28, 9, 20), (.29, .39, .28, .13, 7, 0)): ig += lathe([(r0, z0), (r0 * .99 - .004, z0 + .012), (r1 + .006, z1 - .012), (r1, z1)], n, SNOW2, 'Ground', ph, cols=['#a9c8ee', mix(SNOW, SNOW2, .4), '#ffffff'])
    ig += lathe([(.13, .39), (0, .42)], 7, SNOW, 'Ground') + slab(arch(.4, .32, 6, .4), -.46, -.2, SNOW2, 'Ground', .025) + panel(arch(.26, .24, 6, .4), ['#ffb45e', '#c86a3a', '#6a3444'], y=-.468, centre=(0, .1))
    P['prop_4'] = ig.at(0, .08) + snowcap(.3, .2, .07, 16).at(.3, -.3)
    lamp = beam((0, 0, 0), (0, 0, .82), .07, .07, WOOD) + beam((-.02, 0, .76), (.26, 0, .76), .05, .05, WOOD) + beam((0, 0, .56), (.16, 0, .74), .035, .035, WOOD) + beam((.22, 0, .74), (.22, 0, .66), .015, .015, '#5a5470', 'Metal')
    lamp += lathe([(.02, .66), (.085, .62), (.075, .6)], 6, '#5a5470', 'Metal') + cyl(.06, .13, 6, WARM, 'Glow', .02, top='#ffe0a0').at(.22, 0, .47) + cyl(.08, .03, 6, '#5a5470', 'Metal', .01).at(.22, 0, .44)
    P['prop_5'] = lamp.rz(-20) + snowcap(.14, .14, .06, 17).at(0, 0, .8) + snowcap(.46, .42, .12, 18) + crate(.26, .2, WOOD, '#6a4450').rz(15).at(-.24, -.14) + snowcap(.24, .2, .05, 19).at(-.24, -.14, .19)
    stump = tube([(0, 0, 0), (.02, 0, .34), (-.05, .02, .66), (.04, .02, 1.0)], [.1, .065, .05, .0], 6, '#6d5a78') + tube([(.01, 0, .36), (.2, -.03, .6), (.24, -.03, .8)], [.045, .03, 0], 5, '#6d5a78') + tube([(-.02, .01, .54), (-.2, 0, .72), (-.32, -.02, .74)], [.04, .025, 0], 5, '#6d5a78') + tube([(.17, -.03, .57), (.32, -.05, .64)], [.025, 0], 4, '#6d5a78')
    P['prop_6'] = stump + snowcap(.54, .48, .13, 20) + snowcap(.16, .1, .05, 21).at(.15, -.03, .55) + snowcap(.16, .1, .05, 22).at(-.16, 0, .68) + many(icicle(.1, .018).at(x, y, z) for x, y, z in ((.25, -.04, .6), (-.24, -.01, .72), (.1, -.02, .46)))
    return P
