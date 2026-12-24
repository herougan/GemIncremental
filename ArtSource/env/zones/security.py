"""Security Zone: concrete, red alarms, searchlights."""
from bits import *

SHADE = '#141a34'
CONC, CONC2, WALL, WALL2, STEEL, STEEL2 = '#c2c7cc', '#b0b6be', '#5b6678', '#6b778b', '#46536a', '#8593aa'
YEL, BLK, RED, LAMP, OLIVE, SAND = '#ffd02e', '#2b2d38', '#ff4136', '#fff2c2', '#6f7f5a', '#c9ae82'


def stripes(w, d, h, n=6, a=YEL, b=BLK):
    """A bar of slanted hazard stripes, front and top."""
    out, s = Part(), w / n
    for i in range(n):
        c = a if i % 2 == 0 else b
        out += prism([(0, 0), (s, 0), (s, d), (0, d)], 0, h, c, 'Metal', 0, top=c, bottom=False)._map(lambda x, y, z: (x + (z - h / 2) * .0, y, z)).at(-w / 2 + s * i, -d / 2)
    return out


def cone_(r=.11, h=.26): return box(r * 2.2, r * 2.2, .025, '#e0602a', 'Metal', .008) + lathe([(r * .85, .025), (r * .6, h * .38), (r * .42, h * .64), (r * .2, h), (0, h)], 7, '#ff7a35', 'Metal', cols=['#ff7a35', '#fff4e8', '#ff7a35', '#ff9a5c'])


def beacon(r=.05, col=RED): return cyl(r * 1.3, r * .5, 7, BLK, 'Metal', .006) + lathe([(r, r * .4), (r * .95, r * 1.5), (r * .5, r * 2), (0, r * 2.1)], 7, col, 'Glow', cols=[col, light(col, .25), light(col, .5)])


def build():
    P = {}
    slab_ = lambda s, t=CONC: bed('#5f6672', -.018, 'Stone', sides='#4a505e') + prism(rect(.965, .965, .03), -.018, 0, t, 'Stone', .012, top=t, edge='#dde1e4', skirt=False)
    stain = lambda x, y, r, c='#a0a7b2': prism(ngon(7, r, 20, r * .7), -.002, .003, c, 'Stone', 0, top=c, skirt=False).at(x, y)
    P['floor'] = slab_(1) + stain(.18, .2, .13, CONC2)
    P['floor_2'] = slab_(2) + many(prism(rect(.07, .24), 0, .004, YEL, 'Stone', 0, top='#f2c840', skirt=False).at(0, y) for y in (-.32, 0, .32)) + stain(-.26, .1, .12, CONC2)
    P['floor_3'] = slab_(3) + prism(rect(.4, .4, .03), -.01, .006, STEEL, 'Metal', .008, top='#7c8799', skirt=False) + many(box(.3, .025, .004, '#4a5468', 'Metal', 0).at(0, y, .005) for y in (-.12, -.04, .04, .12)) + stain(.32, -.32, .1, CONC2)
    side = many((box(.94, .02, .05, '#7c8799', 'Stone', .01).at(0, -.5, .0) + many(box(.03, .02, .03, '#3f4858', 'Stone', 0).at(x, -.498, .2) for x in (-.3, .3))).rz(90 * k) for k in range(4))
    top = lambda s: block('#4a5468', WALL, lip='#7c8799', lip_h=.07, alt=WALL2, bumps=0, n=2, seed=s, bevel=.035, edge='#a3afc2')
    P['wall'] = top(1) + side + many(cyl(.035, .02, 6, STEEL2, 'Metal', .006).at(x, y, WALL_TOP) for x in (-.4, .4) for y in (-.4, .4))
    P['wall_2'] = top(2) + side + many((stripes(.9, .05, .07, 8).at(0, -.47, WALL_TOP - .005)).rz(90 * k) for k in (0, 1, 2, 3)) + box(.44, .34, .16, STEEL2, 'Metal', .03).at(-.05, .06, WALL_TOP) + many(box(.05, .24, .012, BLK, 'Metal', 0).at(-.17 + .08 * k, .06, WALL_TOP + .16) for k in range(4)) + beacon(.035).at(.28, -.2, WALL_TOP)
    pad = plot(STEEL, YEL, top='#56657f', trim_mat='Glow', mat='Metal', base='#363e50', base_mat='Metal', poly=rect(.92, .92, .06))
    for k in range(4): pad += (box(.2, .04, .01, YEL, 'Metal', 0).at(-.33, -.41, BUILDABLE_TOP) + box(.04, .16, .01, YEL, 'Metal', 0).at(-.41, -.31, BUILDABLE_TOP)).rz(90 * k)
    P['buildable'] = pad
    jersey = prism([(-.36, 0), (.36, 0), (.36, .12), (.22, .24), (.19, .56), (-.19, .56), (-.22, .24), (-.36, .12)], 0, .84, '#d4d6d8', 'Stone', .03, bottom=True, top='#c4c8cc', edge='#eceef0').rx(90).rz(90).at(-.42, 0)
    P['rock'] = jersey + stripes(.7, .41, .1, 7).at(0, 0, .4) + beacon(.045).at(-.26, 0, .56) + beacon(.045, YEL).at(.26, 0, .56) + many(box(.12, .74, .05, BLK, 'Stone', 0).at(x, 0, 0) for x in (-.25, .25))
    gate = many(box(.26, .5, 1.02, WALL2, 'Stone', .03, cut=.03).at(s * .56, .03) + stripes(.2, .02, .5, 2).rx(0).at(s * .56, -.23, .1) + beacon(.06).at(s * .56, -.05, 1.24) for s in (-1, 1))
    gate += box(1.44, .56, .22, WALL, 'Stone', .035).at(0, .02, 1.0) + stripes(.96, .03, .09, 10).at(0, -.27, 1.06)
    for i in range(3): gate += box(.86, .05, .085, STEEL2, 'Metal', .02, bottom=True).at(0, -.1, .72 + .1 * i)
    gate += panel([(-.44, 0), (.44, 0), (.44, .76), (-.44, .76)], ['#d8453a', '#7a2a34', '#3a1c30', '#170f20'], y=.04, depth=.1, centre=(0, .3)) + many(box(.05, .03, .05, LAMP, 'Glow', .01).at(x, -.13, .67) for x in (-.3, 0, .3))
    P['source'] = gate + cone_(.08, .2).at(-.62, -.4) + cone_(.08, .2).at(.64, -.38)
    legs = many(beam((x * 1.0, y, 0), (x * .7, y * .7, .84), .045, .045, STEEL2, 'Metal') for x in (-.22, .22) for y in (-.22, .22)) + many(beam((-.2 * k, s * .2 * k, z), (.2 * k, s * .2 * k, z + .2), .025, .025, STEEL2, 'Metal') for s in (-1, 1) for z, k in ((.12, .95), (.46, .8)))
    lampy = (cyl(.17, .2, 9, STEEL, 'Metal', .03, r1=.2, bottom=True) + cyl(.165, .014, 9, LAMP, 'Glow', .008, top='#fffbe6').at(0, 0, .2) + hoop(.165, .2, .19, .225, 9, STEEL2, 'Metal', .01)).rx(66)
    P['prop_1'] = legs + box(.46, .46, .06, STEEL, 'Metal', .015).at(0, 0, .84) + box(.12, .1, .14, BLK, 'Metal', .02).at(0, .02, .9) + lampy.at(0, 0, 1.1)
    P['prop_2'] = cone_(.13, .32).at(-.2, .08) + cone_(.12, .3).rx(78).rz(40).at(.24, -.02, .1) + cone_(.11, .27).at(-.02, -.22) + stripes(.8, .05, .11, 8, '#fff4e8', '#ff5a3a').at(0, .3, .3) + many(box(.06, .16, .34, STEEL, 'Metal', .01).at(x, .3) for x in (-.32, .32))
    P['prop_3'] = barrel(.17, .46, '#d8453a', '#fff0e0', 9, 'Metal').at(-.18, .1) + barrel(.17, .46, '#3f6fb0', '#c4d4ea', 9, 'Metal').at(.2, .14) + barrel(.17, .46, '#ffc02e', BLK, 9, 'Metal').at(.02, -.22)
    cam = box(.13, .3, .12, '#e6eaf0', 'Metal', .025, bottom=True) + box(.15, .32, .03, '#ffffff', 'Metal', .01).at(0, -.01, .12) + slab(ngon(8, .045), -.175, -.14, BLK, 'Metal', .01).at(0, 0, .06) + slab(ngon(6, .02), -.185, -.17, RED, 'Glow', .004).at(0, 0, .06)
    P['prop_4'] = cyl(.13, .06, 8, STEEL, 'Metal', .02) + cyl(.045, .9, 6, STEEL2, 'Metal', 0) + beam((0, 0, .86), (.12, -.05, .94), .04, .04, STEEL2, 'Metal') + cam.rx(18).rz(28).at(.16, -.12, .86) + cam.rx(18).rz(-120).at(-.06, .12, .8) + box(.16, .08, .22, STEEL, 'Metal', .015).at(0, -.07, .3) + box(.05, .02, .05, '#6dff8a', 'Glow', .005).at(-.03, -.115, .42)
    bag = lambda s: chunk(.42, .28, .17, SAND, s, 12, .035, 'Cloth', boxy=.8, flat=.6, crown='#dcc49a')
    P['prop_5'] = many(bag(k).rz(r).at(x, y, z) for k, (x, y, z, r) in enumerate(((-.3, .02, 0, 8), (.02, .08, 0, -4), (.33, .0, 0, -16), (-.15, .06, .12, 3), (.18, .05, .12, -8), (0, .07, .24, 5))))
    P['prop_6'] = box(.5, .44, .16, STEEL, 'Metal', .03, cut=.05) + cyl(.07, .3, 7, STEEL2, 'Metal', .01).at(0, .02, .16) + (lathe([(.06, 0), (.2, .05), (.34, .17), (.32, .18), (.17, .075), (0, .04)], 10, '#e6eaf0', 'Metal', cols=[STEEL2, '#d4dae4', '#ffffff', '#c4ccd8', '#dfe4ec']) + tube([(0, 0, .04), (0, 0, .24)], .012, 4, STEEL2, 'Metal') + ball(.035, RED, 'Glow', 0).at(0, 0, .25)).rx(48).at(0, 0, .48) + box(.12, .03, .08, '#6dff8a', 'Glow', .01).at(.12, -.225, .04)
    return P
