"""Atlantic Deep: blue-green caustics, wrecks, coral."""
from bits import *

SHADE = '#0c2248'
SAND, SAND2, REEF, REEF2, ROCK = '#ffe6bf', '#f4d2a2', '#2f8f95', '#46b3a6', '#3a5f86'
PINK, ORANGE, VIOLET, DECK, BRASS = '#ff7f94', '#ff9a52', '#a86fd0', '#c48a57', '#ffd36b'


def ripples(seed, n=3):
    rnd, out = random.Random(seed), Part()
    for i in range(n):
        y = -.3 + .6 * i / max(1, n - 1) + rnd.uniform(-.05, .05)
        out += tube([(-.36, y, 0), (-.1, y + .05, .004), (.14, y - .03, .004), (.36, y + .03, 0)], [.0, .03, .03, .0], 4, '#fff3da', 'Ground', caps=False, phase=0, flatten=.45)
    return out


def coral(h, col, seed, r=.045, forks=2):
    rnd, out = random.Random(seed), Part()

    def grow(base, way, length, rad, depth):
        nonlocal out
        end = tuple(b + w * length for b, w in zip(base, way))
        out += tube([base, tuple((a + b) / 2 + rnd.uniform(-.015, .015) for a, b in zip(base, end)), end], [rad, rad * .85, rad * (.8 if depth else .95)], 5, mix(col, light(col, .4), 1 - depth / 3), 'Leaf')
        if depth:
            for s in (-1, 1) if rnd.random() < .85 else (-1, 0, 1):
                w = Vector((way[0] + s * rnd.uniform(.4, .75), way[1] + rnd.uniform(-.35, .35), way[2])).normalized()
                grow(end, tuple(w), length * rnd.uniform(.62, .8), rad * .78, depth - 1)
    grow((0, 0, 0), (0, 0, 1), h * .42, r, forks)
    return out


def kelp(h, col, seed, n=5):
    rnd, out, z = random.Random(seed), Part(), lambda t: (math.sin(t * 5 + seed) * .07, math.cos(t * 4 + seed) * .03, h * t)
    out += tube([z(i / n) for i in range(n + 1)], [.025, .024, .022, .02, .016, 0][:n + 1], 4, dark(col, .2), 'Leaf', caps=False)
    for i in range(1, n + 1): out += frond(.26 - .02 * i, .11, .1, mix(col, light(col, .3), i / n), segs=2, lift=.55).rz(140 * i).at(*z(i / n - .08))
    return out


def tubes(col, spots): return many(lathe([(r * .7, 0), (r, h * .85), (r * 1.08, h), (r * .7, h), (r * .55, h * .82), (0, h * .8)], 7, col, 'Leaf', cols=[col, light(col, .15), light(col, .5), dark(col, .2), dark(col, .55)]).rx(rx).at(x, y) for x, y, r, h, rx in spots)


def urchin(r, col): return ball(r, col, 'Leaf', 0).at(0, 0, r) + around(cone(r * .2, r * .9, 3, light(col, .2), 'Leaf', base=False).rx(65), 6, r * .8).at(0, 0, r)


def build():
    P = {}
    g = lambda s, n=4: ground(SAND, SAND2, s, joint=dark(SAND, .13), n=n, bumps=.016)
    P['floor'] = g(1) + ripples(1, 2)
    shell = many(tube([(0, 0, .0), (.06 * math.cos(a), .06 * math.sin(a), .012)], [.008, .016], 3, '#ffc9c0', 'Ground') for a in np.linspace(.4, 2.7, 5))
    P['floor_2'] = g(2, 3) + ripples(2, 1).at(0, .3) + shell.at(.2, -.24) + prism(star(5, .085, .035), -.004, .018, ORANGE, 'Ground', .01).rz(20).at(-.2, -.12)
    P['floor_3'] = g(3, 3) + ripples(3, 2) + spill(3, .32, lambda r, i: flat_stone(r, .05, '#9fc0b0', .016, 5), 6, .2)
    P['wall'] = block(ROCK, REEF, lip=dark(REEF, .1), lip_h=.13, alt=REEF2, bumps=.07, seed=2, top_mat='Leaf') + tuft(5, .15, '#5fd0a0', 4, .05, .03).at(-.22, .2, WALL_TOP) + tubes(VIOLET, [(.22, -.2, .05, .1, 0), (.31, -.13, .035, .07, 0)]).at(0, 0, WALL_TOP)
    P['wall_2'] = block(ROCK, '#3d7f9a', lip=dark('#3d7f9a', .1), lip_h=.13, alt=REEF, bumps=.06, seed=8, top_mat='Leaf') + coral(.3, PINK, 5, .03, 1).at(-.2, .16, WALL_TOP) + tubes(ORANGE, [(.18, .2, .07, .15, -6), (.3, .1, .05, .1, 4), (.14, .06, .045, .08, 0)]).at(0, 0, WALL_TOP) + ball(.1, '#ffd98a', 'Leaf', 1, .6).at(.05, -.26, WALL_TOP + .02)
    pad = prism(rect(1, 1), SLAB_BOTTOM, .07, '#5d4058', 'Wood', .03, top='#6d4a5c')
    for i in range(5):
        w = [.62, .86, .9, .86, .62][i]
        pad += box(w, .17, .06, DECK if i % 2 else '#d9a06a', 'Wood', .014).at(0, -.352 + .176 * i, BUILDABLE_TOP - .06)
    P['buildable'] = pad + inlay(.265, .34, BUILDABLE_TOP, BRASS, 'Glow') + many(lathe([(.05, .06), (.03, .12), (.018, .1), (0, .1)], 5, '#fff0dc', 'Wood', cols=['#f0d9c4', '#fff6e6', '#6d4a5c']).at(x, y) for x, y in ((-.44, -.4), (.42, .43), (.45, .33)))
    barn = lambda x, y, z, r, rx, rz: lathe([(r, 0), (r * .55, r * .9), (r * .35, r * .7), (0, r * .7)], 5, '#fff0dc', 'Stone', cols=['#e6d6c8', '#fffaf0', '#5a4a60']).rx(rx).rz(rz).at(x, y, z)
    P['rock'] = chunk(.82, .76, .6, '#5a6f9c', 71, 14, .045, crown='#7f94bd') + barn(-.2, -.3, .3, .07, 60, -20) + barn(-.08, -.35, .22, .05, 70, 0) + barn(-.26, -.26, .16, .05, 70, -30) + prism(star(5, .15, .065), 0, .035, ORANGE, 'Stone', .016).rx(62).rz(14).at(.18, -.32, .33) + tuft(4, .13, '#5fd0a0', 3, .03, .028).at(.33, -.24)
    hull = Part()
    for i, (r, y) in enumerate(((.62, -.2), (.6, .06), (.55, .3))):
        hull += tube([(r * math.cos(math.radians(a)) * (1 + .1 * math.sin(math.radians(a))), y, max(0, 1.06 * math.sin(math.radians(a)))) for a in range(0, 181, 30)], .055 - .006 * i, 5, '#8a5a45')
    for a in range(12, 180, 26):
        if a == 142: continue
        x, z, w = .6 * math.cos(math.radians(a)), 1.04 * math.sin(math.radians(a)), mix('#a06a4c', '#7a4f48', (a * 7 % 10) / 10)
        hull += box(.05, .62 - .1 * (a % 4), .26, w, 'Wood', .012, bottom=True).at(0, 0, -.13).ry(-math.degrees(math.atan2(.6 * math.sin(math.radians(a)), 1.04 * math.cos(math.radians(a))) * -1) * 0 + 90 - a).at(x * .98, .06, z)
    hull += panel(arch(.98, .92, 6, .4), ['#2f9a9a', '#1c5f70', '#123a50', '#0a2036'], y=.1, depth=.12, centre=(0, .36))
    hull += tube([(-.74, -.24, 0), (-.5, -.28, .5), (-.3, -.3, 1.24)], [.05, .045, .03], 5, '#6d4a4a') + coral(.34, PINK, 9, .035, 1).at(.62, -.24) + tuft(5, .3, '#5fd0a0', 7, .06, .035).at(-.52, -.32) + ball(.055, BRASS, 'Glow', 0).at(-.42, -.32, .72) + chunk(.4, .3, .16, ROCK, 73, 10, .025).at(.52, .02)
    P['source'] = hull
    P['prop_1'] = coral(.95, PINK, 21, .075, 3) + chunk(.42, .38, .14, ROCK, 74, 10, .025)
    P['prop_2'] = kelp(1.15, '#3fae7a', 1) + kelp(.85, '#58c08a', 3).at(.2, -.1) + kelp(.62, '#3fae7a', 5, 4).at(-.2, -.06) + chunk(.5, .4, .1, ROCK, 75, 10, .02)
    def valve(sign):
        out, n = Part(), 7
        for i in range(n):
            a = -60 + 120 * i / (n - 1)
            out += frond(.44 - abs(i - 3) * .03, .15, -.1, mix('#c79ae0', '#f2c6e6', i % 2), lift=.12, segs=2, tip='#fff0fa').rz(a)
        return out if sign > 0 else out._map(lambda x, y, z: (x, y, -z), flip=True)
    P['prop_3'] = (valve(-1).rx(-6).at(0, .22, .1) + valve(1).rx(-58).at(0, .22, .14) + ball(.11, '#fffaf0', 'Glow', 1, low='#ffd9ec', smooth=True).at(0, -.0, .2) + ball(.2, '#ff9fb4', 'Leaf', 1, .35).at(0, .04, .1) + chunk(.7, .5, .08, SAND2, 76, 11, .02, 'Leaf')).at(0, -.04)
    anchor = beam((0, 0, .08), (0, 0, .7), .07, .07, '#7c86a6', 'Metal') + beam((-.2, 0, .56), (.2, 0, .56), .06, .06, '#9a6a4a', 'Metal') + hoop(.05, .09, 0, .05, 8, '#8f9abc', 'Metal', .01).rx(90).at(0, .025, .78)
    anchor += tube([(-.3, 0, .3), (-.24, 0, .12), (0, 0, .04), (.24, 0, .12), (.3, 0, .3)], [.0, .05, .055, .05, .0], 5, '#7c86a6', 'Metal') + many(prism([(-.09, 0), (.09, 0), (0, .16)], 0, .04, '#8f9abc', 'Metal', .01, bottom=True).rx(90).ry(-s * 14).at(s * .28, .02, .2) for s in (-1, 1))
    P['prop_4'] = anchor.rx(14).rz(-22).ry(8) + chunk(.6, .4, .12, SAND2, 77, 11, .025) + coral(.2, ORANGE, 3, .025, 1).at(.26, -.14) + chain((-.02, .06, .72), (-.36, -.12, .06), 6, .03, '#9aa6c8', sag=.12)
    brain = ball(.24, '#ffd98a', 'Leaf', 2, .75, low='#d98f52', jitter=.03, seed=3).at(-.14, .06, .1)
    P['prop_5'] = brain + tubes(VIOLET, [(.18, .1, .08, .4, -6), (.28, -.02, .065, .28, 4), (.12, -.06, .055, .22, 6)]) + tubes(ORANGE, [(-.3, -.2, .045, .16, 4), (-.2, -.26, .04, .11, 6)]) + urchin(.08, '#5a4a9a').at(.06, -.28) + chunk(.8, .6, .08, ROCK, 78, 11, .02)
    mast = tube([(-.06, 0, 0), (.0, 0, .5), (.1, .02, 1.05)], [.07, .06, .045], 6, '#a06a4c') + beam((-.3, 0, .74), (.4, .02, .92), .05, .05, '#8a5a45') + prism([(-.3, 0), (.24, 0), (.1, -.22), (.02, -.14), (-.1, -.34), (-.2, -.2), (-.32, -.3)][::-1], 0, .016, '#e8dcc0', 'Cloth', 0, bottom=True).rx(90).ry(-14).at(.04, -.02, .78)
    P['prop_6'] = mast + crate(.28, .2, '#a06a4c', '#6d4a4a').rz(20).at(.22, -.16) + many(cyl(.03, .014, 6, BRASS, 'Glow', .004).at(.22 + x, -.16 + y, .2 + .01 * k) for k, (x, y) in enumerate(((-.05, 0), (.04, .03), (0, -.05)))) + chunk(.6, .4, .1, SAND2, 79, 11, .02).at(-.06, 0)
    return P
