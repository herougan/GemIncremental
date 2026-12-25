"""Pieces every zone shares: the Core and its shrine, the chest, the portal, flags and board markers."""
from bits import *

SHADE = '#3a2650'
IVORY, IVORY2, GOLD, GOLD2, ROSE, PEACH, PEARL, AQUA = '#fbf1e0', '#eaddd0', '#ffcf5a', '#e0a23a', '#ff8fa0', '#ffc59a', '#fff8ec', '#a8f0ea'
CORE_Z = .93


def shrine(broken=False):
    """Three worn steps, gold inlay, and stone petals cupped round the gem like hands."""
    out = prism(ngon(8, .56, 22.5), 0, .1, IVORY2, 'Stone', .03, top='#f4e8d8', foot=.02) + prism(ngon(8, .44, 22.5), .1, .19, IVORY, 'Stone', .025)
    out += prism(ngon(8, .345, 22.5), .188, .204, GOLD, 'Gold', .008, skirt=False) + prism(ngon(8, .3, 22.5), .19, .29, IVORY, 'Stone', .025)
    out += lathe([(.17, .28), (.11, .36), (.13, .42), (.2, .47), (.17, .5), (0, .46)], 8, IVORY, cols=[IVORY2, IVORY, GOLD, GOLD, GOLD2])
    for i in range(6):
        petal = Part()
        path = [(.12, .4), (.27, .43), (.4, .53), (.47, .67), (.49, .8)]
        for (y, z), w in zip(path, (.07, .13, .15, .1, .012)):
            petal.v += [(-w, -y, z), (0, -y - .035, z - .005), (w, -y, z), (0, -y + .03, z + .015)]
        for k in range(4):
            a, b, c = k * 4, k * 4 + 4, mix(PEARL, '#ff7f98', min(1, .05 + k * .3))
            petal.face((a, a + 1, b + 1, b), mix(IVORY, c, .85), 'Stone')
            petal.face((a + 1, a + 2, b + 2, b + 1), mix(IVORY2, c, .85), 'Stone')
            petal.face((a + 2, a + 3, b + 3, b + 2), mix('#ffd9b0', c, .5), 'Stone')
            petal.face((a + 3, a, b, b + 3), mix('#ffe3c0', c, .5), 'Stone')
        if broken and i in (1, 4): petal = petal._map(lambda x, y, z: (x, y - (z - .4) * .55, .4 + (z - .4) * .72))
        if broken and i == 2: continue
        out += petal.rz(60 * i + 30)
    for i, (h, a) in enumerate(((.13, 22), (.09, 70), (.11, 158), (.08, 200), (.12, 250), (.1, 338))):
        x, y = .495 * math.cos(math.radians(a)), .495 * math.sin(math.radians(a))
        out += candle(h, .028).at(x, y, .1) if not broken or i % 3 == 0 else candle(h * .5, .028).role('Stone').rx(60).at(x, y, .12)
    for i, (a, c) in enumerate(((-90, '#ff9db4'), (-62, '#fff6ff'), (-118, '#ffd34a'), (115, '#c9a2ff'))): out += flower(.07, .05, c, '#ffe48a', '#6fae4a').role('Stone').at(.5 * math.cos(math.radians(a)), .5 * math.sin(math.radians(a)), .09)
    if broken: out += chunk(.16, .1, .07, IVORY2, 3, 9, .015).at(-.42, -.52) + chunk(.1, .12, .06, ROSE, 4, 9, .012).at(.5, -.46) + many(beam(a, b, .014, .008, '#6d4a6a', 'Stone', 0) for a, b in (((-.1, -.42, .19), (.04, -.36, .195)), ((.04, -.36, .195), (.02, -.31, .2)), ((.2, -.49, .1), (.13, -.42, .105))))
    return out


def heart(dull=0.0):
    """The Core: a brilliant-cut drop, coral at the root and warm gold at the crown, painted so it glows in any light."""
    n, rnd = 8, random.Random(7)
    prof = [(0, -.4), (.18, -.14), (.3, .06), (.235, .2), (.13, .275), (0, .28)]
    p = Part()
    p.v.append((0, 0, prof[0][1]))
    for k, (r, z) in enumerate(prof[1:-1]): p.v += [(x, y, z) for x, y in ngon(n, r, 22.5 * (k % 2))]
    ring = lambda k, i: 1 + (k - 1) * n + i % n
    tones = ['#e8386a', '#ff5872', '#ff8a6a', '#ffb765', '#ffe29a']
    flash = ['#ff9ad0', '#ffc27a', '#b06af0', '#ff7a5a', '#7fd8f0']
    hue = lambda k: mix(tones[k], rnd.choice(flash), rnd.choice((0, .15, .3, .55)))
    for i in range(n): p.face((0, ring(1, i + 1), ring(1, i)), hue(0), 'Glow')
    for k in (1, 2, 3):
        for i in range(n):
            p.face((ring(k, i), ring(k, i + 1), ring(k + 1, i if k % 2 else i + 1)), hue(k), 'Glow')
            p.face((ring(k, i + 1), ring(k + 1, i + 1), ring(k + 1, i)) if k % 2 else (ring(k, i), ring(k + 1, i + 1), ring(k + 1, i)), hue(k + (k == 3)), 'Glow')
    p.face([ring(4, i) for i in range(n)], tones[4], 'Glow')
    p = painted(p, amount=.3, up='#fff0d0', down='#8f1f6a')
    return p.tint(lambda c, m, col: mix(col, '#6a4a86', dull)) if dull else p


def core():
    gem = heart() + hoop(.385, .41, -.012, .012, 20, GOLD, 'Gold', .004, edge='#ffe9a8').rx(12).ry(8) + many(crystal(.03, .11, c, 5, 'Glow').at(0, 0, -.055).rx(20).at(.4 * math.cos(math.radians(a)), .4 * math.sin(math.radians(a)), z) for a, z, c in ((20, .16, '#6fe0f0'), (140, .24, '#ffd04a'), (260, .12, '#ff8fc0')))
    return {'': shrine(), 'Gem': (gem.at(0, 0, CORE_Z), (0, 0, CORE_Z))}


def cracked():
    p = heart(.38)
    cracks = [[(-.05, -.29, .06), (.02, -.24, -.04), (-.03, -.19, -.14), (.02, -.1, -.26)], [(.02, -.24, -.04), (.1, -.24, .02), (.15, -.245, .1)], [(-.05, -.29, .06), (-.02, -.23, .2), (.05, -.1, .285)]]
    dark_ = many(beam(a, b, .026, .02, '#3a1238', 'Glow', 0) for c in cracks for a, b in zip(c, c[1:]))
    turned = many(dark_.rz(a) for a in (0, 130, 240))
    shards = many(crystal(r, r * 3, mix(ROSE, '#6a4a86', .3), 4, 'Glow').rx(rx).rz(rz).at(x, y, z) for r, rx, rz, x, y, z in ((.05, 50, 10, .32, -.1, .12), (.04, -70, 50, -.33, .06, .0), (.045, 95, 0, -.16, -.32, -.16), (.035, 20, 70, .12, .32, .2), (.03, 60, 120, .24, -.24, -.2)))
    return {'': shrine(True), 'Gem': ((p + turned).rx(7).ry(-6).at(0, 0, CORE_Z - .04) + shards.at(0, 0, CORE_Z - .04), (0, 0, CORE_Z - .04))}


def chest():
    wood, wood2 = '#b5653c', '#8f4a34'
    w, d, h = .72, .48, .32
    body = box(w, d, .05, GOLD2, 'Gold', .012) + box(w * .94, d * .92, h - .06, wood, 'Wood', .01, top='#5a2c2a').at(0, 0, .05)
    for x in (-1, 1): body += many(box(.08, .08, h, GOLD, 'Gold', .018).at(x * (w / 2 - .035), y * (d / 2 - .035)) for y in (-1, 1))
    for y in (-1, 1): body += box(w, .05, .06, GOLD, 'Gold', .014, bottom=True).at(0, y * (d / 2 - .02), h - .05)
    for x in (-1, 1): body += box(.05, d, .06, GOLD, 'Gold', .014, bottom=True).at(x * (w / 2 - .02), 0, h - .05)
    body += many(box(.02, .01, h - .1, wood2, 'Wood', 0).at(x, -d * .46 - .003, .05) for x in (-.16, 0, .16))
    rnd = random.Random(2)
    for i in range(11): body += prism(ngon(7, .055), 0, .02, GOLD2, 'Gold', .006, top='#ffe08a', bottom=True).rx(rnd.uniform(-30, 30)).rz(rnd.uniform(0, 180)).at(rnd.uniform(-.26, .26), rnd.uniform(-.14, .14), h - .035 + .012 * (i % 3))
    body += crystal(.045, .1, '#6fd8ff', 6, 'Glow').at(.14, -.04, h - .01) + crystal(.04, .09, '#ff7f9c', 6, 'Glow').at(-.12, .04, h - .01)
    dome = lambda r, z: [(-r, 0), (r, 0), (r * .98, z * .45), (r * .62, z * .88), (0, z), (-r * .62, z * .88), (-r * .98, z * .45)]
    lid = lambda x0, x1, r, z, c, m: prism(dome(r, z), 0, x1 - x0, c, m, .012, bottom=True, top=c).rx(90).rz(90).at(x0, 0, 0)
    top = lid(-w * .46, w * .46, d * .46, .2, wood, 'Wood') + many(lid(x - .045, x + .045, d * .5, .225, GOLD, 'Gold') for x in (-.32, .32)) + box(.13, .05, .15, GOLD, 'Gold', .02, bottom=True).at(0, -d / 2 - .005, -.06) + crystal(.03, .05, '#ff7f9c', 6, 'Glow').rx(90).at(0, -d / 2 - .02, .02)
    hinge = (0, d / 2, h)
    return {'': body, 'Lid': (top.at(0, 0, h), hinge)}


def portal():
    ring = Part()
    for i in range(12):
        a, c = 30 * i, IVORY if i % 2 else '#c9bfd6'
        ring += slab([(-.125, .43), (.125, .43), (.165, .61), (-.165, .61)], -.11, .11, c, 'Stone', .025).ry(a).at(0, 0, .66)
        if i % 3 == 0: ring += slab(ngon(4, .06), -.15, -.1, '#c9a2ff', 'Glow', .015).at(0, 0, .52).ry(a).at(0, 0, .66)
    base = box(.9, .5, .1, '#c9bfd6', 'Stone', .03, cut=.08) + box(.6, .38, .1, IVORY, 'Stone', .025, cut=.06).at(0, 0, .08)
    n, arms, sw = 24, 4, Part()
    for k in range(6):
        r = .44 * (1 - k / 6)
        sw.v += [(r * math.cos(math.radians(360 * i / n + k * 26)), .025 * k, r * math.sin(math.radians(360 * i / n + k * 26))) for i in range(n)]
    for k in range(5):
        for i in range(n):
            j, lit = (i + 1) % n, i % (n // arms) < 3
            sw.face((k * n + i, k * n + j, k * n + n + j, k * n + n + i), mix('#b88aff' if lit else '#4a2f9a', '#fff0ff' if lit else '#6a4ad0', k / 5), 'Glow')
    sw.face(range(5 * n, 6 * n), '#fff6ff', 'Glow')
    return {'': base + ring, 'Swirl': (sw.at(0, 0, .66), (0, 0, .66))}


def flag():
    out = lathe([(.13, 0), (.12, .05), (.05, .08)], 7, IVORY) + tube([(0, 0, .06), (0, 0, 1.12)], .022, 6, '#a86a44', 'Wood') + ball(.045, GOLD, 'Gold', 1).at(0, 0, 1.15)
    p, n = Part(), 6
    for i in range(n + 1):
        t = i / n
        x, y = .02 + .5 * t, .05 * math.sin(t * 5.2)
        h0, h1 = 1.08 - .03 * t, .7 + .03 * t
        if i == n: h1 += .0
        p.v += [(x, y - .008, h1), (x, y - .008, h0), (x, y + .008, h1), (x, y + .008, h0)]
    for i in range(n):
        a, b, c = i * 4, i * 4 + 4, '#ff6a6a' if i % 2 else '#ff7f78'
        p.face((a, b, b + 1, a + 1), c, 'Cloth')
        p.face((b + 2, a + 2, a + 3, b + 3), dark(c, .1), 'Cloth')
        p.face((a + 1, b + 1, b + 3, a + 3), c, 'Cloth')
        p.face((b, a, a + 2, b + 2), c, 'Cloth')
    tail = Part()
    x, y = .52, .05 * math.sin(5.2)
    tail.v = [(x, y - .008, .73), (x + .13, y - .01, .72), (x, y - .008, .89), (x + .13, y - .01, 1.06), (x, y - .008, 1.05)]
    for f in ((0, 1, 2), (2, 3, 4)):
        tail.face(f, '#ff6a6a', 'Cloth')
        tail.face(f[::-1], '#e05560', 'Cloth')
    gem = many(slab([(0, -.1), (.075, .02), (.045, .07), (-.045, .07), (-.075, .02)], s * .055 - .008, s * .055 + .008, '#fff2d8', 'Cloth', .004) if s < 0 else slab([(0, -.1), (.075, .02), (.045, .07), (-.045, .07), (-.075, .02)], -.008, .008, '#fff2d8', 'Cloth', .004).rz(180).at(0, .072, 0) for s in (-1, 1))
    return out + p + tail + gem.at(.24, .02, .9)


def flat(rings, n, phase=0.0):
    """Concentric flat bands facing up: [(inner, outer, height, colour)]."""
    p = Part()
    for r0, r1, z, c in rings:
        k = len(p.v)
        p.v += [(x, y, z) for x, y in ngon(n, r1, phase)] + [(x, y, z) for x, y in ngon(n, r0, phase)]
        for i in range(n): p.face((k + i, k + (i + 1) % n, k + n + (i + 1) % n, k + n + i), c, 'Glow')
    return p


def runestone(col, sign):
    """A round slab sunk in the path with a sign that glows. Low enough to walk over."""
    out = prism(ngon(10, .43), 0, .035, '#8d8798', 'Stone', .02, top='#a8a2b2') + prism(ngon(10, .34), .033, .045, '#6a6478', 'Stone', .006, top='#5a546a', skirt=False)
    out += hoop(.355, .39, .03, .05, 20, col, 'Glow', .004)
    return out + many(prism(shape, .044, .06, light(col, .25), 'Glow', .004, skirt=False) for shape in sign)


def honeypot():
    out = jar(.27, .46, '#d9822b', '#f5c04a', 10, lid=None) + lathe([(.17, .43), (.12, .47), (0, .475)], 10, '#ffc93c', 'Glow')
    for a, z in ((250, .3), (285, .22), (320, .33), (70, .28)): out += tube([(.17, 0, .45), (.25, 0, .4), (.275, 0, z)], [.03, .034, .026], 5, '#ffc93c', 'Glow').rz(a)
    out += tube([(.02, 0, .4), (.2, .05, .78)], [.016, .014], 5, '#a86a44', 'Wood') + many(cyl(.05, .05, 8, '#c98a55', 'Wood', .02).at(0, 0, .035 * i).at(.2, .05, .76) for i in range(4))
    return out + many(flower(.12, .06, c, '#fff0b0').at(x, y) for x, y, c in ((.33, -.2, '#ff9db4'), (-.3, -.26, '#fff6ff'), (-.36, .1, '#c9a2ff')))


def signs():
    # In halves, since a face has to be convex.
    chevron = lambda y: [[(-.17, y - .1), (0, y + .02), (0, y + .13), (-.17, y)], [(0, y + .02), (.17, y - .1), (.17, y), (0, y + .13)]]
    shield = [(-.15, -.02), (0, -.2), (.15, -.02), (.15, .15), (0, .2), (-.15, .15)]
    return {'stone_quick': runestone('#ff9a3c', chevron(-.08) + chevron(.08)), 'stone_ward': runestone('#5aa0ff', [shield]),
            'stone_mend': runestone('#63d873', [[(-.055, -.19), (.055, -.19), (.055, .19), (-.055, .19)], [(-.19, -.055), (-.05, -.055), (-.05, .055), (-.19, .055)], [(.05, -.055), (.19, -.055), (.19, .055), (.05, .055)]])}


def build():
    ticks = Part()
    for i in range(24):
        a, k = 15 * i, len(ticks.v)
        ticks.v += [(r * math.cos(math.radians(a + s)), r * math.sin(math.radians(a + s)), .022) for r, s in ((.925, -1.6), (.955, -1.6), (.955, 1.6), (.925, 1.6))]
        ticks.face((k, k + 1, k + 2, k + 3), '#ffffff', 'Glow')
    mark = Part()
    for i in range(4):
        L = Part()
        L.v = [(x, y, .025) for x, y in ((-.48, -.48), (-.2, -.48), (-.2, -.425), (-.425, -.425), (-.425, -.2), (-.48, -.2))]
        L.face((0, 1, 2, 3), '#ffffff', 'Glow')
        L.face((0, 3, 4, 5), '#ffffff', 'Glow')
        thin = Part()
        thin.v = [(x, y, .02) for x, y in ((-.2, -.47), (.2, -.47), (.2, -.452), (-.2, -.452))]
        thin.face((0, 1, 2, 3), '#d9d9d9', 'Glow')
        mark += (L + thin).rz(90 * i)
    return {**signs(), 'honeypot': honeypot(), 'core': core(), 'core_cracked': cracked(), 'chest': chest(), 'portal': portal(), 'flag': flag(),
            'range_ring': flat([(.972, 1.0, .022, '#ffffff')], 64) + ticks, 'tile_highlight': mark}
