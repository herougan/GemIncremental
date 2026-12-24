"""The Hive: amber wax, honeycomb, buzzing dark."""
from bits import *

SHADE = '#2a0f1c'
HONEY, HONEY2, WAX, WAX2, RESIN, CREAM, GLOW = '#ffd584', '#f7c266', '#5e3230', '#7a4434', '#5a2430', '#ffe9bd', '#ffb52e'


def cells(r, spots): return [[(x + a, y + b) for a, b in ngon(6, r, 30)] for x, y in spots]


def comb(cols, rows, r, seed, wall='#c98236', fills=('#ffb52e', '#5a2a12', '#ffd98c'), weights=(3, 5, 2), h=.07):
    """An upright slab of honeycomb facing the front, some cells full and glowing."""
    rnd, out, dx, dz = random.Random(seed), Part(), r * 1.74, r * 1.5
    for j in range(rows):
        for i in range(cols - (j % 2)):
            x, z = (i - (cols - 1) / 2 + (j % 2) * .5) * dx, r + j * dz
            fill = rnd.choices(fills, weights)[0]
            hexa = ngon(6, r * 1.04, 30)
            ring = lambda q, y: [(x + a * q, y, z + b * q) for a, b in hexa]
            p = Part()
            p.v = ring(1, h) + ring(1, .008) + ring(.86, 0) + ring(.72, .012) + ring(.68, .03)
            for k, c in enumerate((dark(wall, .2), light(wall, .35), light(wall, .1), dark(wall, .35))):
                for a in range(6): p.face((k * 6 + a, k * 6 + (a + 1) % 6, k * 6 + 6 + (a + 1) % 6, k * 6 + 6 + a), c, 'Wax')
            p.face(range(24, 30), fill, 'Glow' if fill == fills[0] else 'Wax')
            out += p
    return out


def drip(h, r, col='#f0a63a'): return lathe([(0, 0), (r * .8, h * .12), (r, h * .3), (r * .45, h * .6), (r * .3, h)], 6, col, 'Glow', cols=[light(col, .4), light(col, .25), col, dark(col, .15)])


def build():
    P = {}
    flower7 = [(0, 0)] + [(.262 * math.cos(math.radians(a)), .262 * math.sin(math.radians(a))) for a in range(0, 360, 60)]
    def tile(seed, wells=()):
        rnd = random.Random(seed)
        out = ground('#e2a04c', '#d99542', seed, bumps=0, joint='#c98a42', sides='#7a4434', n=1, seam=.02).at(0, 0, -.012)
        for i, c in enumerate(cells(.146, flower7)):
            tone = mix(HONEY, HONEY2, rnd.random())
            if i in wells: out += prism(c, -.03, -.004, GLOW, 'Glow', .02, top='#ffc84d', edge='#ffdf8f', skirt=False)
            else: out += prism(c, -.03, 0, tone, 'Wax', .016, top=tone, edge=light(tone, .25), skirt=False)
        return out
    P['floor'] = tile(1)
    P['floor_2'] = tile(2, (4,)) + ball(.035, '#ffd98c', 'Wax', 0).at(-.1, -.12, .01)
    P['floor_3'] = tile(3, (2, 3))
    rnd = random.Random(5)
    lump = block(WAX, WAX2, lip=dark(WAX2, .1), lip_h=.14, edge='#a8623c', alt='#874c36', bumps=.0, n=1, mat='Wax', top_mat='Wax')
    def humps(seed, glow):
        r2, out = random.Random(seed), Part()
        for i, (x, y) in enumerate([(-.27, -.24), (.02, -.27), (.3, -.22), (-.13, .01), (.16, .02), (-.28, .27), (.02, .28), (.31, .27)]):
            h, c = r2.uniform(.02, .16), mix(WAX2, r2.choice(('#96573a', '#b4703a')), r2.random())
            if i in glow: out += prism(ngon(6, .15, 30), 0, h, c, 'Wax', .03, top='#5a2a12').at(x, y) + prism(ngon(6, .1, 30), h - .02, h + .014, GLOW, 'Glow', .012, top='#ffc84d').at(x, y)
            else: out += prism(ngon(6, .15, 30), 0, h, c, 'Wax', .03).at(x, y)
        return out.at(0, 0, WALL_TOP)
    P['wall'] = lump + humps(1, ())
    P['wall_2'] = lump + humps(4, (1, 4, 5)) + many(drip(.13, .035).at(x, -.505, .28) for x in (-.25, .12, .3))
    hexa = ngon(6, .5, 0, .47)
    P['buildable'] = plot(CREAM, GLOW, top='#fff0c8', trim_mat='Glow', mat='Wax', poly=ngon(6, .49, 0, .455), base='#4a2430', base_mat='Wax') + many(prism(ngon(6, .06, 30), .05, .085, '#c98236', 'Wax', .012).at(x, y) for x in (-.42, .42) for y in (-.42, .42))
    P['rock'] = chunk(.8, .74, .62, RESIN, 51, 13, .05, 'Wax', edge='#e0762c', crown='#8a3a1e', boxy=.4) + chunk(.36, .32, .3, '#8a3a1e', 52, 10, .035, 'Wax', edge='#ff9a3a').at(.28, -.26) + drip(.16, .05).at(-.2, -.35, .22) + many(ball(.03, GLOW, 'Glow', 0).at(*q) for q in ((.05, -.36, .34), (.16, -.33, .24)))
    mouth = Part()
    for i in range(9):
        a = -12 + 204 * i / 8
        x, z = .52 * math.cos(math.radians(a)), .5 + .52 * math.sin(math.radians(a))
        mouth += prism(ngon(6, .2, 30), 0, .44 + .05 * (i % 3), mix(WAX, '#c47a35', (i * 7 % 5) / 5), 'Wax', .04).rx(90).at(x, .24, z) + prism(ngon(6, .1, 30), 0, .02, GLOW if i % 3 == 1 else '#4a2010', 'Glow' if i % 3 == 1 else 'Wax', .008).rx(90).at(x, -.2 - .05 * (i % 3), z)
    mouth += panel([(.44 * math.cos(math.radians(a)), max(0, .48 + .44 * math.sin(math.radians(a)))) for a in range(-90, 270, 30)], ['#b5601c', '#6e3212', '#3c1a10', '#1d0b0c'], centre=(0, .45), y=-.02, depth=.16)
    P['source'] = mouth + chunk(.5, .4, .2, WAX, 55, 11, .03, 'Wax').at(-.6, -.05) + chunk(.44, .4, .18, WAX2, 56, 11, .03, 'Wax').at(.62, -.02) + drip(.2, .05).at(-.18, -.2, .78) + drip(.14, .04).at(.14, -.2, .84)
    stal = lathe([(.26, 0), (.2, .12), (.12, .4), (.09, .66), (.03, .95), (0, 1.0)], 7, WAX2, 'Wax', cols=[WAX, WAX2, '#c47a35', '#d99044', '#f0b45a']) + lathe([(.13, 0), (.09, .2), (.03, .48), (0, .52)], 6, WAX2, 'Wax', cols=[WAX, '#c47a35', '#e09f4a']).at(.26, -.1)
    P['prop_1'] = stal + many(drip(.2, .05).rz(a).at(.13 * math.cos(a), .13 * math.sin(a) - .02, z) for a, z in ((-1.6, .3), (-.5, .5), (-2.4, .52))) + ball(.06, '#ffc84d', 'Glow', 0, .5).at(.05, -.3, .02)
    P['prop_2'] = many(ball(r, '#ffeec2', 'Wax', 1 if r > .12 else 0, 1.25, low='#e09f4a').at(x, y, r * 1.1) for x, y, r in ((-.12, .06, .17), (.18, .12, .14), (.04, -.18, .13), (-.28, -.16, .09), (.28, -.12, .1))) + many(ball(r * .5, '#ffd26a', 'Glow', 0).at(x, y - r * .82, r * 1.15) for x, y, r in ((-.12, .06, .17), (.04, -.18, .13))) + chunk(.8, .66, .08, WAX, 57, 11, .02, 'Wax')
    P['prop_3'] = comb(3, 4, .15, 3).rx(-6).at(0, -.02, .04) + chunk(.86, .4, .14, WAX, 58, 11, .03, 'Wax') + drip(.16, .04).at(-.2, -.05, .1)
    pot = lathe([(.16, 0), (.27, .12), (.28, .26), (.2, .38), (.18, .42), (.23, .47), (.2, .5), (.16, .46), (0, .45)], 9, '#c47a35', 'Wax', cols=[WAX, WAX2, '#c47a35', '#d99044', '#a9622c', CREAM, '#ffd98c', GLOW])
    P['prop_4'] = pot.role('Wax') + cyl(.165, .012, 9, GLOW, 'Glow', .004).at(0, 0, .455) + drip(.24, .055).at(.13, -.19, .2) + drip(.16, .04).at(-.06, -.24, .26) + pot.scale(.5).at(-.32, -.16) + cyl(.08, .01, 7, GLOW, 'Glow', .004).at(-.32, -.16, .23)
    pod = lathe([(.05, 0), (.17, .14), (.2, .32), (.14, .52), (.04, .64), (0, .66)], 7, CREAM, 'Wax', cols=['#c98a4a', '#f0cc88', '#d9a862', '#ffe3a6', '#c98a4a'])
    P['prop_5'] = pod.rx(8).at(0, .02, .16) + tube([(-.26, .1, 0), (-.2, .1, .5), (0, .06, .9)], [.07, .05, .04], 5, WAX, 'Wax') + tube([(.28, .12, 0), (.22, .1, .46), (0, .06, .9)], [.07, .05, .04], 5, WAX2, 'Wax') + tube([(0, .06, .92), (0, .04, .78)], .03, 4, CREAM, 'Wax') + ball(.07, GLOW, 'Glow', 0).at(0, -.15, .46) + chunk(.7, .4, .08, WAX, 59, 10, .02, 'Wax')
    P['prop_6'] = many(crystal(r, h, c, 5, 'Glow' if g else 'Wax', s, core='#ff8a1e').rx(rx).ry(ry).at(x, y, -.02) for r, h, c, g, s, rx, ry, x, y in ((.12, .66, '#f09a2e', 1, 0, 4, 4, 0, .04), (.09, .46, '#d9701f', 0, 20, 6, 26, .12, .02), (.09, .4, '#ffb84a', 1, 40, 14, -26, -.12, 0), (.06, .26, '#d9701f', 0, 10, 32, 10, .04, -.14))) + chunk(.6, .5, .1, RESIN, 60, 11, .025, 'Wax', edge='#e0762c')
    return P
