"""Tiers 1 to 3: basics, first blends, and the big shelf of semi-precious stones."""
from gemlib import *
from plinths import *
from registry import gem

# ---------------------------------------------------------------- tier 1

RUBY = Pal('#6d0014', '#e0142c', '#ff6a5e', '#ffe1d8')
SAPPHIRE = Pal('#0a1a78', '#1f52e0', '#6da4ff', '#e2efff')
EMERALD = Pal('#04502c', '#10a850', '#6fe88c', '#e4ffe6')
TOPAZ = Pal('#a85c00', '#ffb80a', '#ffe45a', '#fffbe0')
AMETHYST = Pal('#3a0f78', '#8b3be0', '#c78cff', '#f6e8ff')


@gem('ruby')
def ruby():
    return bevel(pillow(ol_ellipse(10, .88, 1.0, .31), 1.15, .5, .3), .03).gem(RUBY, 4)


@gem('sapphire', w=.6)
def sapphire():
    P = stepcut(rect_sides(1, 1, .42), [(.42, .42), (.16, .27), (0, .06), (0, -.06), (.3, -.42), (.98, -.86)])
    return bevel(P, .035).xf(r=(0, 0, 20)).gem(SAPPHIRE, 3)


@gem('emerald')
def emerald():
    P = stepcut(rect_sides(.78, 1, .4), [(.36, .56), (.17, .42), (0, .16), (0, -.16), (.17, -.42), (.36, -.56)])
    return bevel(P, .03).xf(r=(90, 0, 0)).gem(EMERALD, 3, .12)


@gem('topaz')
def topaz():
    return bevel(pillow(ol_marquise(10, .66, 1.0), 1.0, .42, .2), .028).gem(TOPAZ, 5)


@gem('amethyst')
def amethyst():
    o = bevel(crystal(.54, 1.7, .74, 6, None), .035).gem(AMETHYST, 2)
    for az, s in ((200, .58), (330, .48), (80, .42)):
        a = math.radians(az); o.add(bevel(crystal(.46, 1.7, .8, 6), .04).gem(AMETHYST, int(az)), (.48 * math.cos(a), .48 * math.sin(a), .02), look((.42 * math.cos(a), .42 * math.sin(a), 1)), s)
    return o


# ---------------------------------------------------------------- tier 2

@gem('carnelian', w=.62)
def carnelian():
    p = Pal('#8a1c00', '#f0531a', '#ffa24a', '#fff0d0')
    a = bevel(weld(pebble(26, 3), .16), .045).gem(p, 2); b = bevel(weld(pebble(20, 6), .2), .06).gem(Pal('#b03400', '#ff8424', '#ffc672', '#fff3da'), 5)
    neck = torus(.34, .1, 12, 5).gem(Pal('#a02400', '#ffb060', '#fff0d0'), 3) # where the two have melted together
    return a.xf(s=.62, loc=(-.26, 0, -.16)).add(neck, (.13, -.03, .17), look((.68, -.05, .58))).add(b, (.42, -.05, .42), None, .47)


@gem('aquamarine')
def aquamarine():
    p = Pal('#2b86a8', '#7fdcee', '#d4fbff', '#ffffff')
    P = stepcut(rect_sides(.44, .44, .2), [(.17, 1.0), (0, .74), (0, -.74), (.17, -1.0)])
    o = bevel(P, .035).gem(p, 3, .1).xf(r=(0, 16, 45))
    return o.add(bevel(P, .05).gem(p, 8, .1), (-.5, .1, -.42), rot(0, -24, 20), .48)


@gem('peridot', w=.7, h=.48)
def peridot():
    p = Pal('#4a6a00', '#9ccc18', '#dcf56a', '#fbffdc')
    prof = [(0, -1), (.34, -.72), (.56, -.3), (.56, .3), (.34, .72), (0, 1)]
    o = lathe(prof[1:-1], 8, .39)
    return bevel(o, .03).gem(p, 2).xf(r=(0, 62, 0))


@gem('citrine')
def citrine():
    p = Pal('#a35a00', '#f7a614', '#ffd95a', '#fff8d8')
    R = [(.0, -.72), (.42, -.58), (.62, -.24), (.56, .12), (.34, .5), (.14, .84), (0, 1.02)]
    rings = [[(0, 0, z)] if r == 0 else [(r * math.cos((i + .5 * (j % 2)) * TAU / 8), r * math.sin((i + .5 * (j % 2)) * TAU / 8), z) for i in range(8)] for j, (r, z) in enumerate(R)]
    o = zigzag(rings)
    return bevel(o.fix(), .025, 8).gem(p, 7, .2)


@gem('onyx', w=.62, look=dict(rough=.04))
def onyx():
    prof = [(.9, -.1), (1.0, .04), (.97, .22), (.82, .5), (.5, .74), (0, .84)]
    o = lathe([(0, -.1)] + prof, 20).fix().smooth()
    o.paint(lambda p, n, c, i: ramp(('#050507', '#15161c', '#4a4e5c'), .2 + .55 * max(n[2], 0) ** 3))
    b = lathe([(1.0, -.02), (1.045, .05), (1.045, .13), (.97, .2)], 20).fix().smooth().flat('#f4f1ea')   # onyx's white band
    glint = ball(.16, 8, 4).xf(s=(1.5, .7, .4), r=(24, -18, 0), loc=(-.34, -.36, .66)).flat('#ffffff')
    return join(o, b, glint).xf(s=(1, 1, 1.15))


@gem('tanzanite')
def tanzanite():
    p = Pal('#1c1478', '#4a3ad8', '#9a86ff', '#ece6ff')
    return bevel(pillow(ol_trillion(12, .15, False), 1.0, .46, .3), .03).gem(p, 6, .2, flash=['#c04ae0', '#2f7bff'])


@gem('alexandrite', w=.66)
def alexandrite():
    P = bevel(brilliant(8, 40, 44, .56, .1), .035); o = M()
    for side, pal in ((-1, Pal('#6a0626', '#d81e4a', '#ff7c8c', '#ffe6e6')), (1, Pal('#04523c', '#12a572', '#74eab4', '#e6fff2'))):
        o.add(cut_half(P, (-side, 0, 0)).gem(pal, 3))
    return o.xf(r=(0, 0, 25))


@gem('sunstone')
def sunstone():
    p = Pal('#a83200', '#ff8418', '#ffc45a', '#fff2c8')
    o = bevel(weld(pebble(18, 4, (1, 1, .92)), .22), .05).gem(p, 9, .3, flash=['#fff0a0', '#ff5a14'])
    r = random.Random(3)
    for k in range(9):
        a, z = k * 2.4, r.uniform(-.55, .75); q = math.sqrt(1 - z * z)
        o.add(octa().flat('#fff3b8'), (1.04 * q * math.cos(a), 1.04 * q * math.sin(a), .97 * z), look((q * math.cos(a), q * math.sin(a), z)), (.12, .12, .1))
    return o


@gem('rhodolite', w=.68)
def rhodolite():
    return bevel(brilliant(8, 40, 44, .55, .08), .03).gem(Pal('#5c0438', '#d01f74', '#ff7fb4', '#ffe4f0'), 2)


@gem('turquoise', h=.46, w=.66, look=dict(trans=0, rough=.25))
def turquoise():
    m = inset(pebble(22, 5, (1, .92, .66)), .075, -.0)
    r = random.Random(4); js = [r.random() for _ in m.f]
    m.fix().paint(lambda p, n, c, i: '#5c3a22' if m.t[i] == 'rim' else ramp(('#0a7f8a', '#22bdb8', '#7ff0e0'), .35 + .4 * n[2] + .3 * (js[i] - .5)))
    return m


@gem('zircon')
def zircon():
    p = Pal('#3a78b0', '#a6e0fa', '#ecfbff', '#ffffff')
    o = bevel(brilliant(6, 36, 44, .5, .08, twin=True), .03).xf(r=(90, 0, 0)).gem(p, 5, .28, .3, .3, flash=['#6cc0ff', '#ffffff'])
    return o


@gem('iolite')
def iolite():
    p = Pal('#141048', '#3c36b0', '#7e7cec', '#dcdcff')
    P = stepcut(rect_sides(1, 1, 0), [(.5, .66), (.2, .46), (0, .12), (0, -.12), (.2, -.46), (.5, -.66)])
    return bevel(P, .035).xf(r=(90, 0, 0)).xf(r=(0, 45, 0)).gem(p, 4, .22)


@gem('chrysoberyl', look=dict(trans=.3))
def chrysoberyl():
    o = ico(2).smooth().xf(s=(.86, .8, 1))
    def col(p, n, c, i):
        x = math.hypot(p[0], 0) if abs(p[1]) > .1 else 1
        slit = max(0, 1 - abs(p[0]) / (.13 * (1 - (p[2]) ** 2) + .02))
        base = ramp(('#5a6a00', '#b8c41c', '#e8f26a'), .5 + .45 * n[2])
        return mix(base, '#fffde0', min(1, slit))
    o.paint(col)
    for s in (-1, 1): # the slit, proud of the dome so it reads small
        e = tube([(0, s * (.8 * math.cos(t) - .06), math.sin(t) * .96) for t in (-1.2, -.7, -.25, .25, .7, 1.2)], lambda t: .16 * math.sin(math.pi * min(max(t, .04), .96)), 6, flat=1, up=(1, 0, 0))
        o.add(e.flat('#fffbd8').mat('Glow'))
    return o


@gem('malachite', look=dict(trans=0, rough=.2))
def malachite():
    G = ('#06392a', '#17a860', '#0b6a40', '#4fd68a', '#0a4a32', '#28bd70')
    def lump(r, seed, sq):
        k = 12; prof, col = [], []
        for i in range(k + 1): a = -math.pi / 2 + math.pi * i / k; prof.append((max(r * math.cos(a), 0 if i in (0, k) else .01), r * math.sin(a)))
        o = lathe(prof, 12, tags=[f'b{i}' for i in range(k)])
        o.fix().smooth(); return o.paint(lambda p, n, c, i: mix(G[(int(o.t[i][1:]) + seed) % 6], WHITE, .12 * max(n[2], 0)))
    return join(lump(.72, 0, 1).xf(r=(18, 24, 0)), lump(.5, 2, 1).xf(r=(-10, -20, 0), loc=(.62, -.1, -.24)), lump(.4, 4, 1).xf(r=(10, -10, 0), loc=(-.46, -.25, .5)))


@gem('ametrine')
def ametrine():
    P = bevel(crystal(.6, 2.0, .62, 6, both=True), .035)
    up, dn = Pal('#4a1690', '#9a48ea', '#d2a0ff', '#f8ecff'), Pal('#b06000', '#ffb81c', '#ffe36a', '#fffbe0')
    a, b = P.copy().gem(up, 3, grad=.2), P.copy().gem(dn, 3, grad=.2)
    for i in range(len(P.f)):
        for j, k in enumerate(P.f[i]):
            t = min(max((P.v[k][2] - .7) / .7, 0), 1); a.c[i][j] = mix(b.c[i][j], a.c[i][j], t)
    # a band of short facets in the middle keeps the two halves crisp
    return a.xf(r=(0, 14, 0))


# ---------------------------------------------------------------- tier 3

@gem('opal', look=dict(trans=.15, rough=.12))
def opal():
    m = bevel(weld(pebble(34, 11, (.86, .8, 1)), .12), .04)
    fire = ['#ff8a7a', '#ffd070', '#8af0b0', '#7ad4ff', '#b49aff', '#ff9ad8']
    r = random.Random(5); pick = [r.choice(fire) if r.random() < .5 else None for _ in m.f]; js = [r.random() for _ in m.f]
    def col(p, n, c, i):
        base = ramp(('#c4c8dc', '#eef0f6', '#ffffff'), .5 + .4 * n[2] + .1 * js[i])
        return mix(base, pick[i], .62) if pick[i] and m.t[i] != 'bevel' else base
    return m.fix().paint(col)


@gem('garnet')
def garnet():
    return bevel(dodeca(), .05).xf(r=(0, 0, 12)).gem(Pal('#24000a', '#780a1a', '#bc2434', '#ffb8b0'), 5, .24)


@gem('moonstone', look=dict(trans=.35, rough=.15))
def moonstone():
    d = lathe([(0, -.55), (.4, -.5), (.62, -.25), (.68, 0), (.62, .28), (.4, .52), (0, .64)], 14).smooth().fix()
    d.paint(lambda p, n, c, i: ramp(('#6f9fe8', '#d3e6ff', '#ffffff'), .45 + .5 * n[2] + .25 * max(0, -n[0])))
    # crescent cradle
    k = 14; out = [(1.0 * math.cos(a), 1.0 * math.sin(a)) for a in (math.radians(-200 + i * 220 / k) for i in range(k + 1))]
    inn = [(.8 * math.cos(a), .16 + .84 * math.sin(a)) for a in (math.radians(20 - i * 220 / k) for i in range(k + 1))]
    c = slab(out + inn[1:-1], .3, .035); c.paint(lambda p, n, cc, i: '#ffffff' if c.t[i] == 'bevel' else mix('#7fa8e6', '#e6f2ff', .5 + .5 * p[2])).mat('Metal')
    return d.xf(loc=(0, 0, .1)).add(c)


@gem('lapis', look=dict(trans=0, rough=.22))
def lapis():
    p = Pal('#0a1458', '#1d3cb4', '#4a74e8', '#b8ccff')
    s = hull_planes(
        [((a, 0, 0), .8, None) for a in (-1, 1)] + [((0, a, 0), .8, None) for a in (-1, 1)] + [((0, 0, a), .8, None) for a in (-1, 1)] +
        [((a, b, c), 1.02, None) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)])
    o = bevel(s, .05).gem(p, 3, .16)
    r = random.Random(8)
    for i, f in enumerate(s.f): # gold flecks scattered over the faces
        n, c = s.normal(i), s.centre(i); q = look(n)
        for _ in range(3 if len(f) > 4 else 1):
            off = q @ np.array([r.uniform(-.34, .34), r.uniform(-.34, .34), 0]) if len(f) > 4 else 0
            g = lathe([(1, 0), (.55, .5), (0, .6)], r.choice((3, 4, 5)), r.uniform(0, 6)); g.fix().paint(lambda p_, n_, c_, i_: mix('#e8a01c', '#fff0a0', n_[2] * .8)).mat('Metal')
            o.add(g, c + off, q, r.uniform(.08, .16))
    return o.xf(r=(18, 0, 24))


@gem('jasper', look=dict(trans=0, rough=.4))
def jasper():
    cols = ['#5e2016', '#c04a28', '#e8a060', '#8a2a1a', '#d86a38', '#f0c890', '#74281c', '#b84426']
    r = random.Random(6); o = M(); z = 0
    for k, c in enumerate(cols):
        h = r.uniform(.17, .32); w = (.5, .72, .86, .92, .84, .74, .52, .32)[k]
        s = bevel(lathe([(w * .97, 0), (w, h)], 7, .3 + k * .12), .035); s.fix()
        s.paint(lambda p, n, cc, i, c=c: mix(c, WHITE, .35) if s.t[i] == 'bevel' else mix(mix(c, '#1e0a06', .3), c, .6 + .4 * n[2]))
        o.add(s, (r.uniform(-.08, .08), r.uniform(-.08, .08), z)); z += h * .97
    return o.xf(r=(8, -10, 0))


@gem('bloodstone', look=dict(trans=.0, rough=.18))
def bloodstone():
    P = weld(pebble(22, 27, (.84, .74, 1)), .16).fix(); r = random.Random(2); hit = [r.random() < .42 for _ in P.f] # deep green, splashed with red
    m = inset(P, .13, .02, pick=lambda i: hit[i]); m = bevel(m, .03, 20, only=None); g = Pal('#03251a', '#0f6e44', '#3cb478', '#c0f0d0'); m.gem(g, 3, .16)
    return m.paint(lambda p, n, c, i: ramp(('#8a0612', '#e01e24', '#ff7a6a'), .5 + .45 * n[2]), 'cell')


@gem('jade', look=dict(trans=.25, rough=.2))
def jade():
    # a carved comma bead: fat pierced head, body curling into a tapering tail
    pts = []
    for i in range(12): t = i / 11; a = math.radians(118 + 250 * t); R = .56 + .1 * t; pts.append((-R * math.cos(a), 0, R * math.sin(a)))
    m = tube(pts, lambda t: .5 * (1 - t) ** .7 + .03, 8, tip1=True, flat=.74, up=(0, 1, 0)).smooth(); h = np.array(pts[0])
    m.add(ball(.54, 12, 7).xf(s=(1, .78, 1), loc=h)); m.paint(lambda p, n, c, i: ramp(('#1c7a4c', '#5fc88a', '#d6ffe0'), .42 + .42 * n[2] + .12 * p[2]))
    for s in (-1, 1): m.add(torus(.2, .06, 10, 5).xf(r=(90, 0, 0), loc=h + (0, s * .37, 0)).smooth().paint(lambda p, n, c, i: mix('#c98a20', '#ffe08a', .5 + .5 * n[2])).mat('Metal')).add(ball(.19, 8, 4).xf(s=(1, .3, 1), loc=h + (0, s * .37, 0)).flat('#0c4a30'))
    return m


@gem('labradorite', look=dict(trans=.1, rough=.15))
def labradorite():
    P = hull_planes([((1, .1, .25), .6, 'side'), ((-1, .2, .1), .62, 'side'), ((.1, -1, .15), .46, 'big'), ((.05, 1, .1), .46, 'big'), ((.6, -.7, -.3), .52, None), ((-.6, .7, .2), .5, None), ((.5, .1, 1), .92, None), ((-.7, -.1, 1), 1.0, None), ((.2, .3, -1), .8, None), ((-.5, -.5, -.6), .72, None), ((.6, .5, -.4), .62, None), ((-.5, -.8, .5), .62, None)])
    m = bevel(P, .04); r = random.Random(3); js = [r.random() for _ in m.f]
    def col(p, n, c, i): # dull grey stone until a face catches the light: then it flashes blue, edge to edge
        base = ramp(('#2a3038', '#66727c', '#b4c2cc'), .5 + .4 * n[2])
        if m.t[i] == 'bevel': return mix(base, '#e8f4ff', .55)
        t = .5 + .55 * p[2] + .35 * p[0]; f = min(1, max(0, 2.1 - 4.2 * abs(t - .62))) # the flash is a slanting band, grey stone either side of it
        return mix(base, ramp(('#4a2ad0', '#1560ff', '#16c8ff', '#8affd8'), (t - .3) * 1.5), (.95 if m.t[i] == 'big' or js[i] > .8 else .3) * f)
    return m.paint(col)


@gem('fluorite')
def fluorite():
    ps = [Pal('#2f1c86', '#7b52e0', '#c0a4ff'), Pal('#0c5a80', '#2fb4d8', '#a4f0ff'), Pal('#0c7048', '#46d89a', '#c4ffe0')]
    o = M(); z = 0
    for k, (s, p) in enumerate(zip((.8, .62, .44), (ps[0], ps[1], ps[2]))):
        o.add(bevel(octa(), .05).xf(s=s, r=(0, 0, 45 + k * 22)).gem(p, k + 2, .2), (0, 0, z)); z += s * .5 + (.55, .38, 0)[k] * .62
    for az, p, s in ((30, ps[1], .28), (200, ps[2], .24)): a = math.radians(az); o.add(bevel(octa(), .06).gem(p, az, .2), (.56 * math.cos(a), .56 * math.sin(a), -.28), rot(z=az), s)
    return o


@gem('tourmaline')
def tourmaline():
    o = M(); th = .5
    for k, (r, y, c) in enumerate(((1.0, .0, Pal('#04502c', '#1c9a50', '#7ae48c')), (.76, .03, Pal('#c8d8a8', '#f4fbe0', '#ffffff')), (.64, .06, Pal('#a80f4c', '#ff4a80', '#ffa0bc', '#ffe8f0')))):
        o.add(bevel(slab(ol_trillion(12, .1, True, r), th + 2 * y, 0), .035, 35).gem(c, k + 1, .1, .5, .2))
    return o


@gem('beryl', h=.7, w=.6)
def beryl():
    p = Pal('#2f7fb0', '#8fd8f4', '#dcf8ff', '#ffffff')
    P = stepcut(ngon_sides(6, .36, 30), [(.1, 2.0), (0, 1.88), (0, 0)])
    o = bevel(P, .03).gem(p, 2, .12, .7)
    o.add(bevel(stepcut(ngon_sides(6, .24, 10), [(.07, 1.1), (0, 1.02), (0, 0)]), .03).gem(p, 5, .12, .7), (.42, -.1, 0))
    return o.add(bevel(stepcut(ngon_sides(6, .2, 0), [(.06, .72), (0, .66), (0, 0)]), .03).gem(p, 7, .12, .7), (-.36, -.26, 0))


@gem('morganite')
def morganite():
    p = Pal('#c0506e', '#ff9cae', '#ffd4d6', '#ffffff')
    return bevel(pillow(ol_pear(12, .86), 1.1, .5, .3), .03).gem(p, 6, .16)


@gem('kunzite', h=.7, w=.6)
def kunzite():
    p = Pal('#7a3fa8', '#c992f0', '#f0d2ff', '#ffffff')
    ol = [(-.28, -1), (.28, -1), (.42, -.5), (.46, .3), (.1, 1.05), (-.22, .7), (-.42, .1), (-.38, -.5)]
    a = bevel(pillow(ol, .5, .55, .15, twist=False), .028).gem(p, 3, .2)
    b = bevel(pillow([(x * .7, z * .62) for x, z in ol], .36, .55, .15, twist=False), .025).gem(p, 9, .2)
    return a.xf(r=(0, 10, 0)).add(b, (-.42, .1, -.38), rot(0, -24, 24)).add(b, (.46, -.14, -.46), rot(0, 28, -22), .86)


@gem('agate', look=dict(trans=.05, rough=.18))
def agate():
    cols = ['#6b4028', '#e8c496', '#a8562c', '#f6ead2', '#3f8f86', '#c4e8d8', '#7a3a1e', '#ffd890']
    o = M(); r = random.Random(3)
    wob = [1 + .1 * math.sin(3 * a + 1) + .06 * math.sin(5 * a) for a in (i * TAU / 18 for i in range(18))]
    for k, c in enumerate(cols):
        s = 1 - k * .125; w = [1 + (q - 1) * (1 - k * .06) for q in wob]
        ol = [(s * w[i] * math.cos(i * TAU / 18), s * w[i] * .92 * math.sin(i * TAU / 18)) for i in range(18)]
        m = slab(ol, .42 + (.045 * k if k < 5 else .045 * (9 - k) + .06), .02 if k == 0 else 0)
        o.add(m.paint(lambda p, n, cc, i, c=c: mix(c, WHITE, .22 * max(n[2], 0) + (.3 if m.t[i] == 'bevel' else 0) + .1 * p[2])))
    return o


@gem('obsidian', look=dict(trans=.0, rough=.06))
def obsidian():
    o = M(); r = random.Random(12)
    for az, lean, h, w in ((20, 6, 1.35, .36), (150, 24, 1.0, .3), (265, 28, .86, .3), (60, 34, .8, .26), (330, 38, .6, .22)):
        a = math.radians(az); d = (math.sin(math.radians(lean)) * math.cos(a), math.sin(math.radians(lean)) * math.sin(a), math.cos(math.radians(lean)))
        s = hull_planes([((math.cos(b), math.sin(b), r.uniform(.12, .5)), w * r.uniform(.8, 1.1), None) for b in (r.uniform(-.2, .2) + i * TAU / 4 for i in range(4))] + [((r.uniform(-.8, .8), r.uniform(-.8, .8), 1), h, None), ((0, 0, -1), 0, None)])
        s = bevel(s, .028); js = [r.random() for _ in s.f]
        s.paint(lambda p, n, c, i: ramp(('#ff6a1a', '#ffb050'), .4 + .6 * n[2]) if s.t[i] == 'bevel' and p[2] < h * .55 else ('#9aa0c0' if s.t[i] == 'bevel' else ramp(('#050408', '#1a1722', '#4c4860'), .3 + .4 * n[2] + .35 * js[i])))
        o.add(s, (.18 * math.cos(a), .18 * math.sin(a), 0), look(d))
    return o


@gem('amber', look=dict(trans=.55, rough=.08))
def amber():
    p = Pal('#a04800', '#f59a14', '#ffcf5a', '#fff2c0')
    m = bevel(weld(pebble(20, 9, (.86, .56, 1)), .2), .045).gem(p, 3, .12)
    def bug():
        d = '#2a1206'; b = M()
        b.add(ball(.16, 8, 5).xf(s=(1, .7, 1.5), loc=(0, 0, -.18))).add(ball(.12, 7, 4).xf(s=(1, .7, 1), loc=(0, 0, .1))).add(ball(.09, 7, 4).xf(loc=(0, 0, .27)))
        for s in (-1, 1):
            for z0, z1, x in ((.16, .36, .34), (.08, .04, .4), (.0, -.3, .36)): b.add(tube([(s * .06, 0, z0), (s * x * .6, -.02, (z0 + z1) / 2 + .08), (s * x, .02, z1)], .028, 4))
            b.add(tube([(s * .04, 0, .33), (s * .16, 0, .5)], .02, 4))
        return b.flat(d)
    for s in (-1, 1): m.add(pillow(ol_ellipse(12, .6, .72), .1, .86, .2, twist=False).flat('#ffd070'), (0, s * .53, .03)).add(bug(), (0, s * .61, .02), rot(0, 12, 0 if s < 0 else 180), 1.15)
    return m


@gem('pyrite')
def pyrite():
    o = M()
    for s, l, r in ((.9, (0, 0, 0), (12, 8, 20)), (.62, (.42, -.2, .42), (30, 24, 50)), (.5, (-.46, -.14, -.26), (-20, 14, 65)), (.36, (-.26, .3, .5), (40, 10, 10))):
        m = bevel(box(s, s, s), .05).fix(); j = random.Random(int(s * 100)); js = [j.uniform(-.12, .12) for _ in m.f]
        m.paint(lambda p, n, c, i: '#fff2b4' if m.t[i] == 'bevel' else ramp(('#5e4410', '#c89a30', '#f8dc80'), .48 + .3 * n[2] - .14 * n[0] + js[i]))
        o.add(m, l, r)
    return o.mat('Metal')


@gem('hematite')
def hematite():
    m = bevel(pillow(ol_ellipse(12, .88, 1, .26), .8, .66, .3, twist=False), .04).fix()
    m.paint(lambda p, n, c, i: '#f0f4fa' if m.t[i] == 'bevel' else (ramp(('#2c323c', '#76828f', '#e6eef8', '#8c98a6', '#3a424e'), .5 + .42 * (p[2] + .5 * p[0])) if m.t[i] == 'table' else ramp(('#23262e', '#5a6470', '#aab6c4'), .5 + .45 * n[2])))
    return m.mat('Metal')


@gem('azurite', w=.72)
def azurite():
    p = Pal('#06186a', '#1444cc', '#4e92ff', '#cfe6ff'); o = M(); ga = 2.39996
    for i in range(15):
        z = 1 - (i + .5) / 15 * 1.5; q = math.sqrt(max(1 - z * z, 0)); d = (q * math.cos(i * ga), q * math.sin(i * ga), z)
        o.add(crystal(.17, .72 + .3 * ((i * 7) % 5) / 5, .22, 4, i, flat=.75).gem(p, i, .16, .9), np.array(d) * .08, look(d))
    return o


@gem('celestine', w=.7, look=dict(rough=.1))
def celestine():
    # half a geode, open to the front and above
    sh = lathe([(0, -1.0), (.5, -.86), (.88, -.48), (1.0, 0), (.82, .02), (.7, -.32), (.4, -.62), (0, -.72)], 11)
    r = random.Random(4); sh.v = [p * r.uniform(.93, 1.06) for p in sh.v]; sh.fix()
    sh.paint(lambda p, n, c, i: ramp(('#5d564e', '#9d9488', '#cfc8bc'), .5 + .4 * n[2]) if np.linalg.norm(c) > .86 and n @ c > 0 else ('#f2f6ff' if abs(c[2]) < .06 else '#8ab8e8')).mat('Stone')
    p = Pal('#4a8ed8', '#a4d4fa', '#e6f6ff', '#ffffff')
    for i in range(14):
        a = i * 2.4; q = .16 + .56 * math.sqrt(i / 14); d = (-.5 * q * math.cos(a), -.5 * q * math.sin(a), 1)
        sh.add(crystal(.15, .62 + .34 * (1 - q) + .1 * (i % 3), .24, 5, i).gem(p, i, .14, .8), (q * math.cos(a), q * math.sin(a), -.66 + .4 * q * q), look(d))
    return sh.xf(r=(34, 0, 0))


@gem('heliodor')
def heliodor():
    p = Pal('#b87a00', '#ffd21e', '#fff288', '#ffffff')
    o = bevel(crystal(.42, 2.0, .5, 6, both=True), .035).gem(p, 4, .12)
    for i in range(8):
        a = i * 45 + 22.5; o.add(octa().xf(s=(.26, .07, .1)).gem(Pal('#ffb61a', '#ffe560', '#fff8c0'), i), (.68 * math.cos(math.radians(a)), .68 * math.sin(math.radians(a)), 1.0), rot(z=a))
    return o


@gem('serpentine', look=dict(trans=.15, rough=.18))
def serpentine():
    pts = []; n = 30
    for i in range(n):
        t = i / (n - 1); a = t * TAU * 2.35; R = .74 - .44 * t; pts.append((R * math.cos(a), R * math.sin(a), 1.25 * t ** 1.1))
    pts += [(pts[-1][0] - .02, pts[-1][1] - .2, 1.42), (pts[-1][0] - .02, pts[-1][1] - .44, 1.44)]
    N = len(pts)
    m = tube(pts, lambda t: .06 + .17 * math.sin(min(t * 2.4, 1) * math.pi / 2) - (.03 if t > .9 else 0), 7, tip0=True).smooth()
    m.paint(lambda p, nn, c, i: mix(ramp(('#2c6a10', '#7cc81e', '#dcff70'), .45 + .45 * nn[2]), '#f0ff9a', .55 if (i // 7) % 3 == 0 else 0))
    e = np.array(pts[-1]); h = ball(.25, 8, 6).xf(s=(.95, 1.35, .72)); h.paint(lambda p, nn, c, i: ramp(('#2c6a10', '#7cc81e', '#dcff70'), .5 + .45 * nn[2]))
    m.add(h, e + (0, -.12, 0))
    for s in (-1, 1): m.add(ball(.07, 6, 4).flat('#ffd21e'), e + (s * .14, -.26, .1)).add(ball(.04, 5, 3).flat('#14100a'), e + (s * .16, -.315, .115))
    return m


@gem('sodalite', look=dict(trans=0, rough=.2))
def sodalite():
    P = hull_planes([((a, 0, 0), .8, None) for a in (-1, 1)] + [((0, a, 0), .8, None) for a in (-1, 1)] + [((0, 0, a), .8, None) for a in (-1, 1)] + [((a, b, 0), .95, None) for a in (-1, 1) for b in (-1, 1)] + [((a, 0, b), .95, None) for a in (-1, 1) for b in (-1, 1)] + [((0, a, b), .95, None) for a in (-1, 1) for b in (-1, 1)])
    p = Pal('#0a1238', '#22327e', '#5468c0', '#8c9ce0'); o = bevel(P, .045).gem(p, 3, .16); r = random.Random(9)
    for i, f in enumerate(P.f): # white veins wander over the broad faces and fork
        if P.radius(i) < .38 or i % 3: continue
        n, c = P.normal(i), P.centre(i); q = look(n); a = r.uniform(0, 3.1)
        for A, l, w in ((a, .5, .085), (a + 1.1, .4, .06)):
            u = np.array([math.cos(A), math.sin(A), 0]); v = np.array([-u[1], u[0], 0])
            o.add(tube([c + q @ (u * s * l + v * k * .8) for s, k in ((-1, .05), (-.4, -.1), (.1, .08), (.6, -.05), (1, .1))], lambda t, w=w: w * (1 - .8 * abs(t - .5)), 4).flat('#f4f6ff'))
    return o.xf(r=(14, 0, 30))


@gem('rhodochrosite', look=dict(trans=.15, rough=.15))
def rhodochrosite():
    cols = ['#d8305e', '#ffd8da', '#f0567c', '#fff4ef', '#e63c68', '#ffc4cc', '#d02c58']
    a = np.array([1, .28, .0]); b = np.array([-.28, 1, .0]); c = np.array([.42, -.16, 1.25]); o = M(); k = len(cols)
    for i, col in enumerate(cols): # bands of a leaning rhomb, the red ones standing proud
        z0, z1 = i / k - .5, (i + 1) / k - .5; s = 1.0 if i % 2 == 0 else .95
        ring = lambda z, q: [(u * a + v * b) * .6 * q + c * z * 1.15 for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        m = bevel(loft([ring(z0, s), ring(z1, s)]).fix(), .022)
        o.add(m.paint(lambda p, n, cc, j, col=col: mix(col, WHITE, .35) if m.t[j] == 'bevel' else mix(mix(col, '#5a0a24', .25), col, .62 + .38 * n[2] - .3 * n[0])))
    return o.xf(r=(0, 0, 20))


@gem('howlite', look=dict(trans=0, rough=.45))
def howlite():
    o = M()
    for s, l, sd in ((.66, (0, 0, 0), 3), (.46, (.52, -.1, .1), 6), (.44, (-.46, -.16, .22), 8), (.36, (.08, -.16, .62), 13)):
        m = inset(weld(pebble(15, sd), .25), .1, 0); m.fix(); r = random.Random(sd); js = [r.random() for _ in m.f]
        o.add(m.paint(lambda p, n, c, i: '#23232a' if m.t[i] == 'rim' else ramp(('#b4b2b8', '#efedea', '#ffffff'), .4 + .4 * n[2] + .2 * js[i])), l, (sd * 20, 0, 0), s)
    return o
