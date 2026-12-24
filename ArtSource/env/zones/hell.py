"""The Last Fire: lava, basalt, ash, red sky."""
from bits import *

SHADE = '#1c0818'
ASH, ASH2, BASALT, BASALT2, CRUST, BONE = '#d6c6c0', '#bdaaa6', '#382a3a', '#483548', '#5a4252', '#fff0d6'
LAVA, HOT, YELLOW, IRON, IRON2 = '#ff6a1a', '#ff9a2a', '#ffd75a', '#5d5668', '#7a7288'


def lava(poly, z, seed=0):
    """A flat pool: hot rim, bright middle."""
    p, n = Part(), len(poly)
    cx, cy = sum(q[0] for q in poly) / n, sum(q[1] for q in poly) / n
    for k, t in enumerate((1, .72, .4)): p.v += [(cx + (x - cx) * t, cy + (y - cy) * t, z) for x, y in poly]
    for k, c in enumerate(('#e8461a', LAVA)):
        for i in range(n): p.face((k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i), c, 'Glow')
    p.face(range(2 * n, 3 * n), HOT, 'Glow')
    return p


def horn(path, r, col=BONE, n=6): return tube(path, [r * k for k in np.linspace(1, 0, len(path))], n, col, 'Stone', cols=[mix(dark(col, .35), light(col, .2), i / (len(path) - 2)) for i in range(len(path) - 1)])


def build():
    P = {}
    def slabs(seed, cuts, glow=False):
        base = bed(LAVA if glow else '#7d5f5c', -.02, 'Glow' if glow else 'Ground', sides=BASALT)
        if glow:
            for f in base.f[1:]: f[2] = 'Ground'
        return base + paving(split_square(seed, cuts, skew=.12), ASH, ASH2, None, seed, 0, .012 if not glow else .02, .014, .03, 'Ground', edge='#d9c6bc' if not glow else '#e89a6a')
    P['floor'] = slabs(3, 3)
    P['floor_2'] = slabs(8, 4)
    P['floor_3'] = slabs(14, 3, True)
    cols7 = [(-.26, -.25), (.06, -.3), (.34, -.2), (-.32, .06), (0, 0), (.3, .12), (-.2, .33), (.12, .32)]
    def columns(seed, hot=()):
        rnd, out = random.Random(seed), Part()
        for i, (x, y) in enumerate(cols7):
            h, c = rnd.uniform(.03, .2), mix(BASALT, CRUST, rnd.random())
            out += prism(ngon(6, .165, rnd.uniform(0, 60)), 0, h, c, 'Stone', .025, top=mix(CRUST, '#7d6270', rnd.random() * .6), edge='#98788a').at(x, y)
        return out.at(0, 0, WALL_TOP - .01)
    base = block(BASALT, BASALT2, lip=dark(BASALT2, .05), lip_h=.1, alt=CRUST, bumps=0, n=1, seed=1, edge='#7d6272')
    P['wall'] = base + columns(4)
    pool = ngon(9, .4, 5)
    P['wall_2'] = block(BASALT, BASALT2, z=WALL_TOP - .05, lip=None, alt=CRUST, bumps=0, n=1, seed=1, edge='#7d6272', bevel=.02) + lava(pool, WALL_TOP - .035) + around(chunk(.38, .2, .14, BASALT2, 7, 9, .025, crown=CRUST, edge='#7d6272'), 6, .43, 10).at(0, 0, WALL_TOP - .08) + chunk(.18, .14, .05, BASALT, 8, 8, .012, crown=CRUST).at(.08, -.06, WALL_TOP - .05) + chunk(.12, .1, .05, BASALT, 9, 8, .012, crown=CRUST).at(-.14, .1, WALL_TOP - .05) + many(box(.05, .02, h, LAVA, 'Glow', .008).at(x, -.5, .3 - h) for x, h in ((-.2, .2), (.24, .13)))
    P['buildable'] = plot('#d9bf9e', LAVA, top=BONE, trim_mat='Glow', base=IRON, base_mat='Metal') + many(horn([(0, 0, 0), (-.02, -.02, .07), (-.01, -.01, .13)], .04, IRON2, 5).rz(90 * k).at(x, y, .06) for k, (x, y) in enumerate(((.45, .45), (-.45, .45), (-.45, -.45), (.45, -.45))))
    P['rock'] = chunk(.82, .76, .62, '#5a4662', 131, 15, .045, edge=HOT, edge_mat='Glow', share=.3, crown='#75607a', boxy=.55) + chunk(.34, .32, .26, '#4f3c58', 132, 10, .03, edge=LAVA, edge_mat='Glow', share=.35, crown='#6a5470').at(.28, -.28)
    gate = Part()
    for s in (-1, 1):
        gate += box(.4, .48, .22, BASALT, 'Stone', .03, cut=.05).at(s * .54, 0) + box(.32, .4, .66, BASALT2, 'Stone', .035, cut=.05, taper=.9).at(s * .54, 0, .2) + box(.4, .46, .12, CRUST, 'Stone', .03, cut=.05).at(s * .54, 0, .84)
        gate += horn([(s * .54, 0, .92), (s * .78, -.02, 1.12), (s * .8, -.08, 1.38), (s * .62, -.14, 1.56)], .13) + box(.05, .02, .3, LAVA, 'Glow', .01).at(s * .54, -.205, .4) + box(.13, .02, .05, LAVA, 'Glow', .01).at(s * .54, -.205, .56)
    gate += slab([(-.5, 0), (.5, 0), (.36, .26), (.12, .34), (-.12, .34), (-.36, .26)], -.2, .2, BASALT2, 'Stone', .04).at(0, 0, .82) + many(slab([(-.045, .0), (.045, .0), (.0, -.15)][::-1], -.2, -.12, BONE, 'Stone', .008).at(x, 0, .83) for x in (-.26, -.09, .09, .26)) + many(slab([(-.09, .02), (.05, -.03), (.09, .05), (-.05, .09)], -.225, -.19, YELLOW, 'Glow', .006).scale(-s, 1, 1).at(s * .15, 0, .96) for s in (-1, 1))
    gate += panel([(-.38, 0), (.38, 0), (.38, .84), (-.38, .84)], ['#a82a12', '#e8501a', '#ff8a2a', '#ffc94a'], y=.02, depth=.1, centre=(0, .3))
    P['source'] = gate + chunk(.3, .24, .12, BASALT, 133, 10, .02, edge=LAVA, edge_mat='Glow').at(-.5, -.36)
    char = '#3c2c36'
    tree = tube([(0, 0, 0), (.03, 0, .3), (-.04, .02, .6), (.05, .02, .92)], [.12, .08, .055, .0], 6, char) + tube([(.01, 0, .34), (.2, -.04, .52), (.24, -.04, .78)], [.05, .035, 0], 5, char) + tube([(-.02, .01, .5), (-.2, -.02, .66), (-.32, 0, .84)], [.045, .03, 0], 5, char) + tube([(.19, -.04, .52), (.36, -.06, .6)], [.028, 0], 4, char) + tube([(-.17, -.02, .64), (-.32, -.06, .62)], [.025, 0], 4, char)
    P['prop_1'] = tree + around(tube([(0, .02, .08), (0, -.2, 0)], [.05, .012], 4, char, caps=False), 4, .02) + many(ball(r, c, 'Glow', 0).at(x, y, z) for x, y, z, r, c in ((.24, -.04, .76, .035, HOT), (-.31, 0, .82, .035, LAVA), (.35, -.06, .6, .028, YELLOW), (.04, .02, .9, .035, HOT), (-.31, -.06, .62, .025, LAVA))) + many(box(.022, .012, h, LAVA, 'Glow', 0).at(x, y, z) for x, y, z, h in ((.01, -.1, .08, .14), (-.03, -.085, .24, .12)))
    P['prop_2'] = many(prism(ngon(6, r, k * 13), 0, h, mix(BASALT, CRUST, (k * 3 % 5) / 5), 'Stone', .025, top='#8a6a68', edge='#b08c88').at(x, y) for k, (x, y, r, h) in enumerate(((0, .1, .16, .92), (-.24, .06, .14, .62), (.24, .12, .14, .7), (.1, -.13, .13, .42), (-.13, -.17, .12, .3), (.3, -.12, .1, .2)))) + many(box(.02, .012, h, LAVA, 'Glow', 0).at(x, y, 0) for x, y, h in ((-.03, -.05, .5), (.2, -.03, .3)))
    vent = lathe([(.38, 0), (.27, .16), (.2, .34), (.15, .42), (.1, .42), (.09, .36)], 8, BASALT2, cols=[BASALT, BASALT2, CRUST, '#94706e', BASALT]) + lathe([(.1, .37), (0, .39)], 8, YELLOW, 'Glow')
    P['prop_3'] = vent + many(tube([(0, -.13, .43), (0, -.21, .33), (.02, -.3, .14), (.0, -.42, .02)], [.03, .04, .045, .05], 4, LAVA, 'Glow', cols=[YELLOW, HOT, LAVA], flatten=.5).rz(a) for a in (-25, 40, 150)) + many(ball(r, c, 'Glow', 0).at(x, y, z) for x, y, z, r, c in ((.03, 0, .58, .045, YELLOW), (-.06, .02, .7, .032, HOT), (.07, -.02, .8, .022, LAVA)))
    skull = chunk(.52, .5, .4, BONE, 134, 15, .045, boxy=.35).at(0, .06, .16) + box(.3, .2, .2, light(BONE, .1), 'Stone', .04, cut=.04, taper=.85).at(0, -.2, .1) + many(slab(ngon(6, .085, 20, .075), -.215, -.16, '#3a1a22', 'Stone', .01).ry(s * 12).at(s * .115, 0, .36) + ball(.032, LAVA, 'Glow', 0).at(s * .115, -.215, .36) + horn([(s * .22, .06, .42), (s * .42, .04, .46), (s * .5, 0, .66), (s * .42, -.06, .82)], .085, '#d9bf9e') for s in (-1, 1))
    P['prop_4'] = skull + many(box(.05, .05, .1, BONE, 'Stone', .012, taper=.8).at(x, -.26, .02) for x in (-.1, -.035, .035, .1)) + chunk(.8, .66, .1, BASALT, 135, 11, .025)
    bowl = lathe([(.05, .4), (.2, .5), (.25, .62), (.2, .62), (0, .56)], 8, IRON, 'Metal', cols=[IRON, IRON2, '#a89ab0', LAVA]) + around(horn([(0, 0, .58), (0, -.06, .66), (0, -.05, .78)], .035, IRON2, 4), 8, .22)
    P['prop_5'] = bowl + around(beam((0, -.26, 0), (0, -.06, .46), .045, .045, IRON2, 'Metal'), 3) + hoop(.12, .16, .2, .24, 8, IRON2, 'Metal', .01) + flame(.17, .5).at(0, 0, .56)
    P['prop_6'] = many(crystal(r, h, '#4a3458', 5, 'Ice', s, tip=.5, core='#ff5a1a').rx(a).ry(b).at(x, y, -.04) for r, h, s, a, b, x, y in ((.14, .92, 0, 4, 5, 0, .06), (.11, .62, 20, 8, 28, .14, .02), (.1, .54, 40, 10, -26, -.14, .04), (.08, .36, 10, 34, 6, .03, -.1))) + chunk(.7, .56, .12, BASALT, 136, 11, .022, edge=LAVA, edge_mat='Glow')
    return P
