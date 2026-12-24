"""Tier 4: the named rarities, and the twelve zone trophies with bases of their own."""
from gemlib import *
from plinths import *
from registry import gem

RAINBOW = ['#ff4a5e', '#ff9a2e', '#ffe14a', '#4ee07a', '#38c8ff', '#7a6cff', '#e060ff']


@gem('diamond', w=.78)
def diamond():
    p = Pal('#4f86bc', '#b4dcf8', '#f4fcff', '#ffffff')
    return bevel(brilliant(8, 38, 44, .56, .06, halves=True), .02, 9).gem(p, 7, .42, .4, .3, flash=['#7cc0f8', '#ffffff', '#b8b4ff'])


@gem('mozanite')
def mozanite():
    P = stepcut(ngon_sides(8, 1, 22.5), [(.5, .62), (.22, .42), (0, .12), (0, -.12), (.22, -.42), (.5, -.62)])
    m = bevel(P, .035).xf(r=(90, 0, 0)).gem(Pal('#a89ab8', '#f2ecf8', '#ffffff', '#ffffff'), 4, .2)
    def col(p, n, c, i):
        if m.t[i] == 'bevel': return '#ffffff'
        if m.t[i] == 'table': return mix('#fff6e8', '#ffffff', .5 + .5 * p[2])
        a = math.atan2(c[2], c[0]) / TAU + .5; return mix(RAINBOW[int(a * 7.99) % 7 if math.hypot(c[0], c[2]) > .72 else int(a * 7.99 + 3) % 7], '#ffffff', .22 if n[1] ** 2 < .5 else .5)
    return m.paint(col)


@gem('sea_glass', look=dict(trans=.35, rough=.38))
def sea_glass():
    o = M()
    for s, sq, l, r, c in ((1.0, .42, (0, 0, 0), (4, -6, 10), ('#1f8f8c', '#66d6c6', '#d6fff2')), (.76, .5, (.1, 0, .72), (-8, 9, 60), ('#4f9f6c', '#a8ecb8', '#efffee')), (.52, .56, (-.04, 0, 1.32), (6, -8, 110), ('#3d8fc4', '#a4dcf6', '#f2fcff'))):
        ol = ol_lobes(12, 3, .1, 1, 90); prof = [(.72, -1), (.97, -.5), (1.0, .05), (.94, .5), (.66, 1)]
        m = loft([[(x * k * s, y * k * s * .9, z * sq * s) for x, y in ol] for k, z in prof]).fix().smooth()
        o.add(m.paint(lambda p, n, cc, i, c=c: ramp(c, .5 + .45 * n[2])), l, r)
    return o


@gem('amberina', look=dict(trans=.4, rough=.06))
def amberina():
    # a slender glass vase with a broken lip, ruby running down into amber
    n = 12; prof = [(.4, 0), (.26, .12), (.24, .24), (.52, .52), (.66, .9), (.56, 1.3), (.34, 1.62), (.36, 1.86)]; r = random.Random(5)
    jag = [0, .05, .1, .3, .12, .5, .22, .42, .1, .26, .04, .08]
    def ring(rad, z, top=False): return [(rad * math.cos(i * TAU / n), rad * math.sin(i * TAU / n), z - (jag[i] if top else 0)) for i in range(n)]
    out = [ring(a, b) for a, b in prof[:-1]] + [ring(.46, 2.1, True)]; inn = [ring(.39, 2.09, True), ring(.27, 1.5), ring(.48, 1.26), ring(.56, .9), ring(.3, .5)]
    m = loft(out + inn, tags=[None] * 7 + ['bevel'] + ['in'] * 4).fix()
    m.paint(lambda p, nn, c, i: '#fff0d0' if m.t[i] == 'bevel' else mix(ramp(('#ffd84a', '#ffa41c', '#f2501c', '#d0102c', '#a80a24'), p[2] / 2.0), '#fff0c0' if nn[2] > 0 and m.t[i] != 'in' else '#4a0410', .2 if m.t[i] != 'in' else .35))
    for x in (-1, 1): m.add(tube([(x * .34, 0, 1.6), (x * .74, 0, 1.56), (x * .82, 0, 1.2), (x * .6, 0, .92)], lambda t: .07, 5).fix().soft('#ff9a1c', '#d8142c')) # two handles
    s = bevel(hull_planes([((1, .2, .2), .16, None), ((-1, .1, .1), .15, None), ((0, 1, .1), .06, None), ((0, -1, .1), .06, None), ((.5, .1, 1), .34, None), ((-.4, -.1, -1), .3, None)]), .02).gem(Pal('#8a0a1c', '#e0301c', '#ff9a40', '#ffe0b0'), 2)
    return m.add(s, (.5, -.42, 2.0), (10, 30, 20), .8).add(s, (-.1, -.62, .3), (30, -40, 60), .7)


@gem('urite', look=dict(trans=.2, glow=.5))
def urite():
    p = Pal('#2f7a00', '#8cf01e', '#e2ff5a', '#ffffe0')
    o = bevel(ico(0), .1).xf(s=.62).gem(p, 3, .2).mat('Glow')
    for k, rz in enumerate((0, 60, 120)): # three orbits, a spark on each
        o.add(metal(torus(1.0, .035, 22, 4, .52), STEEL), (0, 0, 0), rot(y=rz) @ rot(x=78)); a = 40 + k * 130
        q = np.array([math.cos(math.radians(a)), .52 * math.sin(math.radians(a)), 0]); o.add(ball(.13, 7, 5).paint(lambda p_, n, c, i: mix('#58c000', '#f4ff8a', .5 + .5 * n[2])).mat('Glow'), rot(y=rz) @ rot(x=78) @ q)
    return o


@gem('glass', look=dict(trans=.8, rough=.03, glow=.22))
def glass():
    # a blown bubble: ribbons of glass twisting from pole to pole with air between them, and a drop of light inside
    o = M(); k = 7; L = 10
    for j in range(k):
        rows = []
        for i in range(L):
            t = i / (L - 1); q = math.radians(-78 + 156 * t); a = j * TAU / k + t * 2.0; w = .29 * (.35 + .65 * math.cos(q)); r = math.cos(q); row = []
            for R, s in ((1.0, -1), (1.05, 0), (1.0, 1), (.9, 0)): b = a + s * w / max(r, .3) * .95; row.append((R * r * math.cos(b), R * r * math.sin(b), R * math.sin(q) * .98))
            rows.append(row)
        m = loft(rows).fix(); o.add(m.paint(lambda p, n, c, i: ramp(('#5a9cd0', '#b4e2fa', '#ffffff'), .42 + .4 * n[2] + (.16 if i % 4 == 0 else 0))))
    cap = lathe([(.1, 0), (.34, .02), (.3, .12), (.12, .18), (0, .18)], 10).fix().paint(lambda p, n, c, i: ramp(('#6fb0dc', '#d8f2ff', '#ffffff'), .5 + .4 * n[2]))
    o.add(cap, (0, 0, .9)).add(cap, (0, 0, -.9), None, (1, 1, -1)).add(lathe([(.1, 0), (.09, .16), (.17, .24), (.13, .28), (0, .28)], 9).fix().paint(lambda p, n, c, i: ramp(('#6fb0dc', '#d8f2ff', '#ffffff'), .5 + .4 * n[2])), (0, 0, 1.05))
    return o.add(bead(.4, ('#ffb43a', '#ffe88a', '#ffffff'), 10, 6).mat('Glow'))


@gem('star_sapphire', w=.74, look=dict(trans=.1, rough=.08))
def star_sapphire():
    p = [(0, -.42), (.7, -.34), (.98, -.12), (1.0, .06), (.9, .34), (.66, .6), (.34, .78), (0, .84)]
    m = lathe(p, 18).fix().smooth(); m.paint(lambda p_, n, c, i: ramp(('#0a1670', '#2c55e6', '#8ab4ff'), .32 + .5 * max(n[2], -.2) - .1 * n[0]))
    def z(r): # dome height at radius r
        for (r1, z1), (r0, z0) in zip(p[3:], p[4:]):
            if r0 <= r <= r1: return z0 + (z1 - z0) * (r - r0) / (r1 - r0)
        return .84
    for k in range(6):
        a = k * math.pi / 3 + .3; m.add(tube([(r * math.cos(a), r * math.sin(a), z(r) + .02) for r in (0, .2, .45, .7, .93)], lambda t: .085 * (1 - t) + .004, 4, flat=.6).flat('#ffffff').mat('Glow'))
    m.add(ball(.17, 8, 4).xf(s=(1, 1, .5), loc=(0, 0, .85)).flat('#ffffff').mat('Glow'))
    return m.add(metal(torus(1.02, .06, 24, 5).xf(loc=(0, 0, -.02)), SILVER))


@gem('pigeon_ruby', w=.8)
def pigeon_ruby():
    p = Pal('#4a0008', '#d0041a', '#ff3444', '#ffc0c0')
    P = hull_planes([((0, 0, 1), .5, 'table')] + [cone_plane(i * 45, a, 1.0 if i % 2 == 0 else 1.13, z, t) for i in range(8) for a, z, t in ((38, .1, None), (90, 0, 'girdle'), (132, -.08, None))] + [cone_plane(22.5 + i * 45, 28, .96, .22, 'star') for i in range(8)] + [cone_plane(22.5 + i * 45, 120, .99, -.14, None) for i in range(8)])
    m = bevel(P, .03).gem(p, 5, .24, flash=['#ff5a6a', '#8a0012'])
    for i in range(4): # gold claws
        a = 45 + i * 90; q = math.radians(a)
        m.add(metal(tube([(.52 * math.cos(q), .52 * math.sin(q), -.66), (.98 * math.cos(q), .98 * math.sin(q), -.2), (1.06 * math.cos(q), 1.06 * math.sin(q), .08), (.72 * math.cos(q), .72 * math.sin(q), .44)], lambda t: .13 * (1 - .3 * t), 5), GOLD)).add(metal(ball(.12, 6, 4, False), GOLD), (.72 * math.cos(q), .72 * math.sin(q), .46))
    return m


@gem('muzo_emerald')
def muzo_emerald():
    o = M(); th = .5
    p = Pal('#025030', '#0ea052', '#5fe48a', '#dcffe4')
    for k in range(6): # six growth sectors around a hexagonal heart
        a = math.radians(k * 60); u, v = (math.cos(a - math.pi / 6), math.sin(a - math.pi / 6)), (math.cos(a + math.pi / 6), math.sin(a + math.pi / 6))
        q = [(u[0] * .46, u[1] * .46), (u[0], u[1]), (v[0], v[1]), (v[0] * .46, v[1] * .46)]
        o.add(bevel(slab(offset(q, .05), th, 0), .04, 30).gem(Pal(p.d, mix(p.m, p.l, .18 * (k % 2)), p.l, p.h), k + 1, .14, .35, .25))
    o.add(bevel(slab([(math.cos(k * math.pi / 3 + math.pi / 6) * .36, math.sin(k * math.pi / 3 + math.pi / 6) * .36) for k in range(6)], th * 1.35, 0), .05, 30).gem(Pal('#0a6a3c', '#3fd47c', '#b4ffc4'), 9))
    core = slab([(math.cos(k * math.pi / 3 + math.pi / 6) * .97, math.sin(k * math.pi / 3 + math.pi / 6) * .97) for k in range(6)], th * .72, .0)
    return o.add(core.flat('#06221a'))


@gem('imperial_topaz')
def imperial_topaz():
    p = Pal('#b8481a', '#ff9a4a', '#ffd48a', '#fff4dc'); o = M()
    for i in range(6): # crown of points round a taller middle stone
        a = i * 60 + 30; q = math.radians(a)
        o.add(bevel(crystal(.24, 1.12 if i % 2 else .92, .42, 4, phase=45), .03).gem(p, i, .16, .8), (.56 * math.cos(q), .56 * math.sin(q), 0), rot(z=a) @ rot(y=13))
    o.add(bevel(crystal(.3, 1.15, .5, 6), .035).gem(Pal('#c8380e', '#ff7a3a', '#ffc07a', '#ffeed8'), 9, .16, .8), (0, 0, .06))
    band_ = lathe([(.74, .08), (.82, .14), (.82, .3), (.74, .36), (.66, .36), (.66, .08)], 12, tags=['bevel', None, 'bevel', None, None]); o.add(metal(band_, GOLD))
    return o.add(ring_of(stud(.09, .07, 4, Pal('#8a1c00', '#ff5a2a', '#ffb080')).xf(r=(0, 90, 0)), 6, .82, .22, 0))


@gem('siberian_amethyst', h=.76)
def siberian_amethyst():
    p = Pal('#2c0868', '#7a22d8', '#b870ff', '#f0dcff') # a sceptre: slim stem, great double-ended head, a collar of points
    o = bevel(crystal(.2, 1.0, .1, 6), .025).gem(Pal('#5a30a0', '#b088e8', '#e4d0ff'), 2, .1)
    o.add(bevel(crystal(.62, 1.5, .66, 6, both=True), .04).gem(p, 6, .22, flash=['#ff2f5e', '#e0206a']), (0, 0, .66))
    for k in range(5): a = k * 72 + 10; q = math.radians(a); o.add(bevel(crystal(.4, 1.3, .6, 6), .05).gem(p, a, .2, flash=['#ff2f5e']), (.16 * math.cos(q), .16 * math.sin(q), .55 + .05 * (k % 2)), look((math.cos(q), math.sin(q), .55)), .42 + .06 * (k % 2))
    return o


@gem('black_opal', look=dict(trans=.05, rough=.05, glow=.35))
def black_opal():
    m = pillow(ol_ellipse(16, .9, 1), .6, .5, .2, twist=False).smooth(); m = m.fix(); m.paint(lambda p, n, c, i: ramp(('#05040c', '#120e24', '#3a3060'), .35 + .5 * n[2])); r = random.Random(7)
    for s in (-1, 1): # a spiral galaxy of coloured fire on each face
        for arm in range(3):
            pts = []
            for k in range(9): t = k / 8; a = arm * TAU / 3 + t * 3.3; R = .08 + .7 * t; pts.append((s * R * math.cos(a) * .9, -s * (.3 - .22 * max(0, R - .46)), R * math.sin(a)))
            c = (('#ffe9b0', '#ff5aa8', '#8a3cff', '#3a1a8c'), ('#ffe9b0', '#ffb04a', '#ff4a6a', '#7a1a5c'), ('#ffe9b0', '#3ff0d8', '#2f8cff', '#1a2a8c'))[arm]
            b = tube(pts, lambda t: .115 * math.sin(math.pi * (.2 + .78 * t)) + .008, 5, flat=.55, up=(0, 1, 0)); b.fix().paint(lambda p, n, cc, i, c=c: ramp(c, math.hypot(p[0], p[2]) / .8)); m.add(b.mat('Glow'))
        m.add(ball(.16, 8, 4).xf(s=(1, .6, 1)).flat('#fff4d8').mat('Glow'), (0, -s * .3, 0))
        for k in range(8): a = k * .8 + .3; R = r.uniform(.4, .76); m.add(octa().flat('#ffffff').mat('Glow'), (R * math.cos(a) * .9, -s * .27, R * math.sin(a)), None, r.uniform(.03, .05))
    return m.add(metal(torus(1, .05, 20, 4, 1).xf(s=(.93, 1.03, 1), r=(90, 0, 0)), SILVER))


def petal(l=1.0, w=.5, th=.09, cup=.55, col=('#c02050', '#ff8a6a', '#ffe0b0'), tip=1.0):
    """Pointed lotus petal rising along +X, cupped upward, folded along its middle."""
    prof = [(0, .3), (.3, .85), (.6, 1.0), (.85, .55), (1.0, 0)]; o = M(); rows = []
    for t, k in prof:
        a = cup * t * 1.5; x, z = l * math.sin(a) / max(cup * 1.5, 1e-3) * 1.0, l * (1 - math.cos(a)) / max(cup * 1.5, 1e-3); q = np.array([x, 0, z]); up = np.array([-math.sin(a), 0, math.cos(a)])
        if k == 0: rows.append([o.vert(q)]); continue
        ww = w / 2 * k; rows.append([o.vert(q + (0, -ww, 0) + up * th * 1.4 * k), o.vert(q + up * th * .3), o.vert(q + (0, ww, 0) + up * th * 1.4 * k), o.vert(q - up * th)])
    for a, b in zip(rows, rows[1:]):
        for i in range(4):
            k = (i + 1) % 4; o.face([a[i], a[k], b[0]] if len(b) == 1 else [a[i], a[k], b[k], b[i]])
    o.face(rows[0][::-1]); o.fix(); mx = max(p[0] for p in o.v)
    return o.paint(lambda p, n, c, i: mix(ramp(col, p[0] / mx), '#ffffff', .16 * (c[1] > 0) + .1 * max(n[2], 0)))


@gem('padparadscha', w=.78, look=dict(trans=.3))
def padparadscha():
    o = M(); C = ('#ff5a1e', '#ff7f6c', '#ffb8b4')
    for k, (n, l, w, cup, z, ph, tilt) in enumerate(((8, 1.0, .62, .55, 0, 0, 2), (7, .86, .56, .8, .06, 26, -14), (5, .66, .46, .95, .1, 10, -34))):
        o.add(ring_of(petal(l, w, .07, cup, C).xf(r=(0, tilt, 0)), n, .1, z, ph))
    return o.add(bevel(brilliant(6, 42, 44, .5, .08), .04).gem(Pal('#d83a10', '#ff9440', '#ffd890', '#fff6dc'), 3), (0, 0, .5), None, .3)


@gem('paraiba', look=dict(trans=.35, glow=.45))
def paraiba():
    p = Pal('#007a8c', '#0be0d8', '#8afff2', '#ffffff')
    ol = [(0, -1.05), (.52, -.5), (.84, .2), (.68, .72), (.3, .95), (-.3, .95), (-.68, .72), (-.84, .2), (-.52, -.5)]
    m = bevel(pillow(ol, .95, .5, .24, twist=False, steps=(0, .06)), .045).gem(p, 3, .22)
    return m.mat('Glow', 'bevel')


@gem('demantoid', w=.76)
def demantoid():
    p = Pal('#1c6a10', '#5cd02c', '#c0ff6a', '#f6ffd8'); k = 9
    m = bevel(brilliant(k, 40, 44, .6, .07), .03).gem(p, 8, .24); top = max(q[2] for q in m.v)
    for i in range(k): # the golden horsetail: fibres bursting from one point and bending down over the crown
        pts = [(r * math.cos(a), r * math.sin(a), z) for r, z, a in ((.0, top + .02, 0), (.3, top + .05, i * TAU / k + .1), (.57, top + .02, i * TAU / k + .2), (.8, .24, i * TAU / k + .33), (1.0, .06, i * TAU / k + .5))]
        m.add(tube(pts, lambda t: .062 * (1 - .7 * t), 4, tip1=True).fix().paint(lambda p_, n, c, j: ramp(('#c8820e', '#ffcf3a', '#fffbd0'), .45 + .45 * n[2])).mat('Metal'))
    return m.add(metal(ball(.13, 8, 5), GOLD), (0, 0, top + .03))


@gem('tsavorite')
def tsavorite():
    p = Pal('#00431c', '#0cb03c', '#5cf47c', '#e8ffe8'); ol = [(0, -.8), (.42, -.3), (.32, .35), (0, 1.05), (-.32, .35), (-.42, -.3)]; o = M()
    for a, s, x in ((0, 1.12, 0), (-34, .86, .2), (34, .86, -.2)): o.add(bevel(pillow(ol, .62, .32, .04, twist=False), .03).gem(p, int(a) + 40, .24), (-x * -1.0, .06 * abs(a) / 34, -.05 if a else .06), rot(y=-a), s)
    for a, s in ((60, .7), (120, .7)): o.add(bevel(pillow(ol, .5, .32, .04, twist=False), .03).gem(p, a, .24), (0, .16 if a == 60 else -.18, -.38), rot(x=-40 if a == 60 else 40), s)
    return o


@gem('benitoite', look=dict(trans=.3, glow=.4))
def benitoite():
    p = Pal('#0c2aa0', '#2f6cff', '#8ab8ff', '#e8f4ff')
    tri = [(math.cos(math.radians(90 + i * 120)), math.sin(math.radians(90 + i * 120))) for i in range(3)]; ol = []
    for i in range(3): a, b = np.array(tri[i]), np.array(tri[(i + 1) % 3]); ol += [tuple(a * .92 + b * .08), tuple(a * .08 + b * .92)]
    ol = [tuple(np.array(q)) for q in ol]
    m = bevel(pillow(ol, .7, .4, .12, twist=False), .045).gem(p, 2, .2)
    g = [(x * .33, z * .33) for x, z in tri]
    for s in (-1, 1): m.add(slab(g, .1, .02).flat('#dff4ff').mat('Glow'), (0, s * .33, 0))
    return m.mat('Glow', 'bevel')


@gem('red_beryl', w=.74)
def red_beryl():
    p = Pal('#5a0426', '#d0144e', '#ff6a90', '#ffdce6')
    P = stepcut(ngon_sides(6, 1, 0), [(.52, .78), (.34, .72), (.16, .5), (0, .2), (0, -.55), (.14, -.72)])
    o = bevel(P, .035).gem(p, 4, .2, .7)
    for i, s in ((40, .34), (160, .28), (280, .38)): a = math.radians(i); o.add(bevel(stepcut(ngon_sides(6, 1, 0), [(.3, 1.2), (0, .95), (0, -.9)]), .06).gem(p, i, .2), (.98 * math.cos(a), .98 * math.sin(a), -.42), None, s)
    return o


@gem('grandidierite')
def grandidierite():
    p = Pal('#04605c', '#17b0a4', '#7cf0dc', '#eafffa'); o = M()
    ol = [(-.7, -.6), (.1, -.82), (.74, -.4), (.8, .3), (.2, .82), (-.5, .74), (-.84, .1)]
    for i, (y, a, s) in enumerate(((-.46, -20, .78), (-.2, -8, 1.0), (.06, 4, 1.08), (.3, 14, .92), (.52, 26, .7))):
        o.add(bevel(slab([(x * s, z * s) for x, z in ol], .13, 0), .03, 30).gem(Pal(p.d, mix(p.m, '#1a8ad0', .12 * i), p.l, p.h), i + 1, .1, .7, .2), (.0, y, .03 * i), rot(y=a) @ rot(x=-10 + 5 * i))
    return o


@gem('painite')
def painite():
    p = Pal('#3c1008', '#9c2f18', '#e07a48', '#ffd8b0'); o = M()
    for r, s in (((0, 32, 0), 1), ((0, -32, 0), .92), ((62, 0, 0), .62)): # a cross-shaped twin
        o.add(bevel(crystal(.36, 2.0, .4, 6, both=True), .035).xf(loc=(0, 0, -1)).gem(p, int(s * 10), .2, .3), (0, 0, 0), r, s)
    return o


@gem('taaffeite')
def taaffeite():
    a, b = Pal('#7a4a90', '#d0a0dc', '#f6dcff', '#ffffff'), Pal('#2e1a48', '#7a4e9c', '#b48ad0', '#ecd8ff')
    top = bevel(hull_planes([cone_plane(i * 60, 116, .24, 0) for i in range(6)] + [cone_plane(i * 60, 42, .62, .74) for i in range(6)]), .03)
    bot = top.copy().xf(s=(1, 1, -1), r=(0, 0, 30)).fix(); o = join(top.copy().gem(a, 3, .2, .5), bot.gem(b, 5, .2, .5))
    return o.add(metal(torus(.27, .08, 12, 5), SILVER))


@gem('musgravite')
def musgravite():
    p = Pal('#2c2638', '#6e6284', '#b4a6cc', '#f0e8ff')
    P = hull_planes([((a, b, c), 1.0, None) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)] + [((a, 0, 0), .7, None) for a in (-1, 1)] + [((0, a, 0), .7, None) for a in (-1, 1)] + [((0, 0, a), .7, None) for a in (-1, 1)])
    o = P.copy().gem(p, 3, .26, flash=['#a884e0', '#4a3a78'])
    o.add(metal(frame(P, .055, 4), STEEL))
    for v in P.v: o.add(metal(octa(), STEEL), v, None, .11)
    return o


@gem('jeremejevite', h=.78)
def jeremejevite():
    p = Pal('#2a4cb0', '#6c98f0', '#c4dcff', '#ffffff')
    o = bevel(crystal(.24, 2.2, .8, 6), .025).gem(p, 3, .16, .8)
    for a, h, lean, d in ((20, 1.35, 9, .2), (110, 1.0, 14, .2), (200, 1.5, 7, .2), (290, 1.1, 13, .2), (335, .7, 26, .22), (155, .75, 24, .22)):
        q = math.radians(a); l = math.radians(lean); o.add(crystal(.14, h, .46, 5).gem(p, a, .16, .8), (d * math.cos(q), d * math.sin(q), 0), look((math.sin(l) * math.cos(q), math.sin(l) * math.sin(q), math.cos(l))))
    return o


@gem('ammolite', look=dict(trans=0, rough=.14, glow=.25))
def ammolite():
    # an ammonite: ribbed coil, every rib flashing another colour
    N = 40; turns = 2.35; o = M(); rings = []
    cols = ['#ff4a3a', '#ff9a2a', '#ffe04a', '#58e06a', '#2fd0c0', '#3f8cff', '#8a5cff', '#e050c0']
    for i in range(N + 1):
        t = i / N; a = t * turns * TAU + 1.0; R = .1 * math.exp(2.05 * t); rad = R * .44 * (1.07 if i % 2 else .94); k = 7
        c = np.array([math.cos(a), 0, math.sin(a)])
        rings.append([c * (R + rad * math.cos(b)) + np.array([0, rad * .86 * math.sin(b), 0]) for b in (j * TAU / k for j in range(k))])
    m = loft(rings, tags=[f'{i}' for i in range(N)]).fix()
    m.paint(lambda p, n, c, i: '#4a2c1c' if m.t[i] in ('cap0', 'cap1') else ramp((mix(cols[(int(m.t[i]) // 2) % 8], '#1a0a10', .45), cols[(int(m.t[i]) // 2) % 8], '#ffffff'), .42 + .3 * n[2] + (.1 if int(m.t[i]) % 2 else -.06)))
    return m.xf(s=(1, 1.0, 1))


@gem('chrysocolla', look=dict(trans=.05, rough=.12))
def chrysocolla():
    # a ball wound from three ribbons of colour, twisting to a peak
    C = [('#0a6a8c', '#16b4d0', '#9cf4ff'), ('#0c6a48', '#22c080', '#b0ffd0'), ('#0a6a8c', '#16b4d0', '#9cf4ff'), ('#6a3a1c', '#c07a3a', '#ffd09a')]
    k = 8; L = 13; rings = []
    for j in range(L):
        t = j / (L - 1); z = -.9 + 2.15 * t; r = math.sin(math.pi * min(t * 1.02, 1) ** .72) * .95 + .02; tw = t * 3.6
        rings.append([(r * (1.12 if i % 2 == 0 else .86) * math.cos(tw + i * TAU / (2 * k)), r * (1.12 if i % 2 == 0 else .86) * math.sin(tw + i * TAU / (2 * k)), z) for i in range(2 * k)])
    m = loft(rings); idx = [(i % (2 * k)) // 2 for i in range((L - 1) * 2 * k)] + [0, 0]
    m.fix(); return m.paint(lambda p, n, c, i: ramp(C[idx[i] % 4], .42 + .4 * n[2] + (.12 if i % 2 else -.08)))


# ---------------------------------------------------------------- zone trophies

def slabs(spec, lo, hi, mat='Stone', n=10):
    """Stack of chamfered discs: (r0, r1, z0, z1)."""
    o = M()
    for i, (r0, r1, z0, z1) in enumerate(spec): o.add(stone(disc(r0, r1, z0, z1, n, .014), lo, hi, i + 1))
    return o


def base_forest():
    o = M() # a mossy stump with roots and a mushroom
    s = lathe([(.36, 0), (.31, .06), (.29, .17), (.27, .2)], 11, tags=[None, None, 'bevel']); r = random.Random(1)
    s.fix(); js = [r.random() for _ in s.f]; o.add(s.paint(lambda p, n, c, i: '#e6bf86' if n[2] > .9 else ('#c89a62' if s.t[i] == 'bevel' else mix('#5a3318', '#9a6234', js[i]))).mat('Stone'))
    for q, c in ((.2, '#c4925a'), (.13, '#f0cf9a'), (.07, '#c4925a')): o.add(lathe([(q, .19), (q, .203 + (.2 - q) * .02), (0, .203 + (.2 - q) * .02)], 11).flat(c).mat('Stone'))
    for i in range(6):
        a = i * 60 + 12; q = math.radians(a); o.add(tube([(.24, 0, .1), (.33, 0, .06), (.42, .02 * (-1) ** i, .02)], lambda t: .06 * (1 - .6 * t), 5).fix().soft('#4a2a14', '#96602f').mat('Stone'), r=(0, 0, a))
    o.add(ring_of(lambda i: leaf(.2, .13, .012), 6, .27, .1, 42))
    for a, s in ((100, 1), (118, .7), (250, .8), (10, .75)):
        q = math.radians(a); o.add(join(lathe([(.022, 0), (.018, .07)], 6).flat('#fff0d8'), lathe([(.055, .055), (.05, .085), (.025, .108), (0, .112)], 8).fix().smooth().flat('#e8402a')).mat('Stone'), (.36 * math.cos(q), .36 * math.sin(q), .03), None, s)
    return o


@gem('acorn_amber', base=base_forest, top=.2, look=dict(trans=.5, rough=.07))
def acorn_amber():
    p = Pal('#a83c00', '#ff9a0e', '#ffd658', '#fff8d0')
    n = 10; m = bevel(lathe([(0, -1.3), (.24, -1.08), (.56, -.8), (.78, -.3), (.8, .24), (.3, .3)], n).fix(), .035, 10).gem(p, 3, .2, .8, flash=['#ffe27a', '#ff7a0a'])
    cap = lathe([(.76, .16), (.9, .18), (.91, .3), (.76, .5), (.46, .66), (.14, .74), (.1, .76), (.09, .9), (.14, 1.0), (0, 1.02)], n).fix(); r = random.Random(3); js = [r.random() for _ in cap.f]
    m.add(cap.paint(lambda q, nn, c, i: mix(ramp(('#4a2810', '#8a5426', '#d09a58'), .4 + .4 * nn[2]), '#f0c080', .25 * js[i])).mat('Stone'))
    for j, (rr, z) in enumerate(((.9, .27), (.72, .49))): m.add(ring_of(lathe([(1, 0), (0, .8)], 4).fix().paint(lambda q, nn, c, i: mix('#7a461c', '#d8a466', .5 + .5 * nn[2])).mat('Stone').xf(s=(.1, .1, .08), r=(0, 70 - j * 25, 0)), 10 - 2 * j, rr, z, j * 18))
    return m.add(leaf(.5, .3, .03), (.06, 0, .88), (0, -20, -40))


def base_orchard():
    o = M() # wooden crate-round with candy trim and little apples
    o.add(stone(disc(.38, .38, 0, .07, 14, .015), '#7a4a22', '#cf9450', 2)); o.add(metal(band(.355, .06, .1, 14, 0, .02), ('#8a1a1a', '#e84a3a', '#ffd0c0')).mat('Stone'))
    s = disc(.33, .3, .08, .2, 14, .014); s.fix(); o.add(s.paint(lambda p, n, c, i: '#fff2e4' if n[2] > .9 or s.t[i] == 'bevel' else ('#ff6a7c' if i % 2 else '#fff2e4')).mat('Stone'))
    o.add(lathe([(.19, .19), (.17, .212), (0, .212)], 14).flat('#ff8a9a').mat('Stone'))
    for a in (45, 135, 225, 315):
        q = math.radians(a); ap = join(lathe([(0, 0), (.05, .01), (.068, .055), (.05, .095), (.015, .088), (0, .08)], 8).fix().smooth().paint(lambda p, n, c, i: mix('#c01c1c', '#ff6a4a', .5 + .5 * n[2])), leaf(.08, .05, .008).xf(loc=(0, 0, .085))); o.add(ap.mat('Gem'), (.36 * math.cos(q), .36 * math.sin(q), .07))
    return o


@gem('candied_quartz', base=base_orchard, top=.21, look=dict(trans=.3, rough=.05))
def candied_quartz():
    # candy-cane stripes wound up a crystal point
    def cane(r, h, tip, C, tw):
        n, L = 12, 12; rings = []
        for j in range(L):
            t = j / (L - 1) * 1.0; z = h * t; k = r if z <= h - tip else r * (h - z) / tip
            rings.append([(0, 0, z)] if j == L - 1 else [(k * math.cos(i * TAU / n + tw * t), k * math.sin(i * TAU / n + tw * t), z) for i in range(n)])
        m = loft(rings); col = [i // 2 % len(C) for _ in range(L - 1) for i in range(n)] + [0]; m.fix()
        return m.paint(lambda p, nn, c, i: ramp((mix(C[col[i]], '#5a0a20', .4), C[col[i]], '#ffffff'), .5 + .28 * nn[2] - .16 * nn[0] + (.1 if i % 2 else 0)))
    R, W, G = '#f0243f', '#fff6ee', '#4cc844'; o = cane(.56, 2.0, .8, (R, W, R, W, G, W), 3.2)
    for a, s, C in ((30, .55, (G, W)), (160, .62, (R, W)), (275, .46, ('#ff8ab0', W))): q = math.radians(a); o.add(cane(.5, 1.6, .7, C, 2.6), (.46 * math.cos(q), .46 * math.sin(q), .05), look((.5 * math.cos(q), .5 * math.sin(q), 1)), s)
    return o


def M_split(m):
    """Cuts quads into triangles so a pattern can run diagonally."""
    o = M(); o.v = m.v
    for f, t in zip(m.f, m.t):
        for i in range(1, len(f) - 1): o.face([f[0], f[i], f[i + 1]], tag=t)
    return o.fix()


def base_desert():
    o = M() # stepped sandstone tomb with glyph blocks
    def sq(w0, w1, z0, z1): return bevel(loft([[(x * w0, y * w0, z0) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(x * w1, y * w1, z1) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]]), .012)
    o.add(stone(sq(.31, .31, 0, .07), '#9a6a34', '#ecc684', 1)).add(stone(sq(.27, .26, .07, .14), '#a8743a', '#f2d090', 2)).add(stone(sq(.215, .2, .14, .21), '#9a6a34', '#ecc684', 3))
    for k in range(4): o.add(metal(bevel(box(.12, .02, .035), .006), GOLD), rot(z=k * 90) @ np.array([0, -.268, .105]), rot(z=k * 90))
    for sx in (-1, 1):
        for sy in (-1, 1): o.add(stone(bevel(loft([[(x * .036, y * .036, 0) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(x * .024, y * .024, .17) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 0, .215)]]), .006), '#a8743a', '#f2d090', 5), (sx * .268, sy * .268, .07))
    return o.add(lathe([(.14, .2), (.13, .222), (0, .222)], 4, math.pi / 4).flat('#ffc83a').mat('Metal'))


@gem('mirage_topaz', base=base_desert, top=.22, look=dict(trans=.5))
def mirage_topaz():
    p = Pal('#c06a08', '#ffc02e', '#ffe890', '#fffae0'); ol = [(0, -1.05), (.58, -.36), (.58, .36), (0, 1.05), (-.58, .36), (-.58, -.36)]
    o = bevel(pillow(ol, .55, .42, .16, twist=False), .035).gem(p, 4, .22)
    ghost = Pal('#e8a868', '#ffe0b0', '#fff6e0', '#ffffff')
    for dx, s, c in ((.3, 1.0, ghost), (-.3, 1.0, Pal('#7ac0c8', '#c4f0ee', '#f0fffc', '#ffffff')), (.56, .86, ghost), (-.56, .86, Pal('#7ac0c8', '#c4f0ee', '#f0fffc', '#ffffff'))): # the doubled outline: thin frames sliding off to each side
        q = [(x * s, z * s) for x, z in ol]; inn = [(x * .84, z * .84) for x, z in q]; y = .05
        R = [[(x, -y, z) for x, z in q], [(x, y, z) for x, z in q], [(x, y, z) for x, z in inn], [(x, -y, z) for x, z in inn]]
        o.add(loft(R, closed=True).fix().gem(c, 3, .1), (dx, .0, .0))
    return o


def base_hive():
    o = M() # wax comb: hexagonal cells of different heights
    for i, (x, y) in enumerate([(0, 0)] + [(math.cos(math.radians(k * 60 + 30)), math.sin(math.radians(k * 60 + 30))) for k in range(6)]):
        h = .2 if i == 0 else (.15, .11, .17, .12, .16, .1)[i - 1]; r = .145
        c = lathe([(r, 0), (r, h - .015), (r - .018, h), (r - .035, h), (r - .045, h - .03), (0, h - .03)], 6, 0, tags=[None, 'bevel', 'bevel', None, None]); c.fix()
        o.add(c.paint(lambda p, n, cc, k, c=c, i=i: '#ffe08a' if c.t[k] == 'bevel' else ((('#ffb020', '#7a4408')[i % 2] if i else '#ffc23a') if n[2] > .5 else mix('#a05a08', '#f0a428', p[2] / .2))).mat('Stone'), (x * .262, y * .262, 0))
    for a, s in ((0, .05), (120, .06), (240, .045)): q = math.radians(a + 5); o.add(tube([(.41 * math.cos(q), .41 * math.sin(q), .11), (.425 * math.cos(q), .425 * math.sin(q), .06), (.42 * math.cos(q), .42 * math.sin(q), .02)], lambda t: .018 + .018 * t, 5).flat('#ffc02a').mat('Gem'))
    return o


@gem('royal_honeycomb', base=base_hive, top=.19, look=dict(trans=.35, rough=.08))
def royal_honeycomb():
    o = M(); w = .5; pts = [(0, 0)] + [(math.cos(math.radians(k * 60 + 30)) * .88, math.sin(math.radians(k * 60 + 30)) * .88) for k in range(6)]
    for i, (x, z) in enumerate(pts): # seven cells, wax walls and honey, the middle one a cut gem
        hx = [(w * math.cos(math.radians(k * 60)), w * math.sin(math.radians(k * 60))) for k in range(6)]; inn = [(a * .76, b * .76) for a, b in hx]; y = .26 if i else .32
        R = [[(a, -y, b) for a, b in hx], [(a, y, b) for a, b in hx], [(a, y, b) for a, b in inn], [(a, -y, b) for a, b in inn]]
        wall = loft(R, closed=True).fix(); wall.paint(lambda p, n, c, k: mix('#c87a10', '#ffe08a', .35 + .3 * n[2] + (.35 if abs(n[1]) > .5 else 0)))
        o.add(wall.mat('Metal'), (x, 0, z))
        if i: fill = slab(inn, .34 if i % 2 else .22, 0).paint(lambda p, n, c, k, i=i: ramp(('#b85e00', '#ffa812', '#ffd860'), .45 + .35 * p[2] / .4 + .15 * (i % 2)))
        else: fill = bevel(pillow([(a * .99, b * .99) for a, b in inn], .98, .5, .5, twist=False), .02).gem(Pal('#c06000', '#ffb01e', '#ffe88a', '#fffbe0'), 3, .2)
        o.add(fill, (x, 0, z))
    q = [(-.34, 0), (-.4, .34), (-.18, .16), (0, .42), (.18, .16), (.4, .34), (.34, 0)]
    return o.add(metal(slab(q, .16, .02), GOLD), (0, 0, 1.4))


def base_ocean():
    o = M() # wet rock with waves and coral
    o.add(stone(disc(.345, .335, 0, .06, 10, .015), '#0f3f66', '#3f8fb0', 1)).add(stone(disc(.26, .22, .05, .16, 10, .015), '#14507a', '#58b0c4', 2))
    o.add(ring_of(motif('Water', .11), 6, .32, .05, 0)); o.add(lathe([(.16, .15), (.14, .172), (0, .172)], 10).flat('#0c4a78').mat('Stone'))
    for a in (30, 150, 270):
        q = math.radians(a); c = join(tube([(0, 0, 0), (.01, 0, .07), (.0, .02, .13)], lambda t: .02 * (1 - .4 * t), 5), tube([(0, 0, .05), (0, -.05, .1)], .014, 4), tube([(0, 0, .04), (.01, .05, .08)], .014, 4)); o.add(c.fix().soft('#d83a5a', '#ff9a8a').mat('Stone'), (.31 * math.cos(q), .31 * math.sin(q), .05))
    return o


def shell_half(n=9, R=1.0, depth=.42):
    """Scallop valve, hinge at the origin, opening along +Z, hollow side facing +Y."""
    rows = []; k = 5
    for j in range(k + 1):
        t = j / k; row = []
        for i in range(2 * n + 1):
            a = math.radians(-78 + 156 * i / (2 * n)); rr = R * t * (1.05 if i % 2 else .95) * (1 - .1 * (a / 1.36) ** 2); row.append(np.array([rr * math.sin(a), -depth * math.sin(t * math.pi * .62) * (1.0 + (.1 if i % 2 else 0)) * math.cos(a * .9), rr * math.cos(a)]))
        rows.append(row)
    o = M(); n2 = 2 * n + 1; th = .07
    A = [[o.vert(p) for p in r] for r in rows[1:]]; B = [[o.vert(p + np.array([0, th, .0])) for p in r] for r in rows[1:]]; hA, hB = o.vert((0, -.04, -.04)), o.vert((0, th, -.02))
    for i in range(n2 - 1):
        o.face([hA, A[0][i + 1], A[0][i]], tag='out'); o.face([hB, B[0][i], B[0][i + 1]], tag='in')
        for j in range(len(A) - 1): o.face([A[j][i], A[j][i + 1], A[j + 1][i + 1], A[j + 1][i]], tag='out' if i % 2 else 'rib'); o.face([B[j][i], B[j + 1][i], B[j + 1][i + 1], B[j][i + 1]], tag='in')
        o.face([A[-1][i], A[-1][i + 1], B[-1][i + 1], B[-1][i]], tag='rim')
    for s in (0, -1):
        o.face([hA, A[0][s], B[0][s], hB], tag='rim')
        for j in range(len(A) - 1): o.face([A[j][s], A[j + 1][s], B[j + 1][s], B[j][s]], tag='rim')
    return o


@gem('atlantis_pearl', base=base_ocean, top=.17, w=.9, h=.76, look=dict(trans=.12, rough=.1))
def atlantis_pearl():
    o = M()
    for r, z, flip in (((-16, 0, 0), .04, -1), ((80, 0, 0), 0, 1)): # upper valve like a fan behind the pearl, lower valve a dish under it
        s = shell_half(8).xf(s=(1, flip, 1)); s.fix(); s.paint(lambda p, n, c, i, s=s: {'in': ramp(('#c07a14', '#ffc23a', '#ffe9a0', '#fff8dc'), .12 + .85 * math.hypot(p[0], p[2]) + (.06 if i % 2 else 0)), 'rim': '#fff2b8', 'rib': ramp(('#a8680e', '#f4b83a', '#ffe99a'), .4 + .4 * n[2]), 'out': ramp(('#80480a', '#dc9a26', '#ffd870'), .35 + .4 * n[2])}[s.t[i]]).mat('Metal')
        o.add(s, (0, .5, z), r)
    pearl = ball(.38, 14, 9).paint(lambda p, n, c, i: ramp(('#7fb8d8', '#f0f4fa', '#ffffff'), .5 + .45 * n[2] + .1 * n[0]))
    return o.add(pearl, (0, -.1, .14))


def base_marble():
    o = M() # a fluted column drum
    w = lambda m, s: stone(m, '#a8a4b0', '#fbf8f4', s)
    o.add(w(disc(.36, .36, 0, .045, 16, .01), 1)).add(metal(disc(.33, .33, .045, .065, 16, .006), GOLD))
    n = 32; ring = lambda k, z: [((k if i % 2 else k * .9) * math.cos(i * TAU / n), (k if i % 2 else k * .9) * math.sin(i * TAU / n), z) for i in range(n)]
    o.add(w(loft([ring(.29, .06), ring(.27, .165)]), 2)).add(metal(disc(.28, .3, .16, .18, 16, .006), GOLD)).add(w(disc(.32, .33, .18, .22, 16, .01), 3))
    for a in (45, 135, 225, 315): # gold laurel at the foot
        q = math.radians(a)
        for s in (-1, 1): o.add(metal(leaf(.13, .06, .012, .2), GOLD), (.33 * math.cos(q), .33 * math.sin(q), .045), rot(z=a + 78 * s))
    return o


@gem('gilded_marble', base=base_marble, top=.22, look=dict(trans=0, rough=.12))
def gilded_marble():
    P = pebble(18, 21, (.82, .74, 1)); r = random.Random(4)
    m = inset(weld(P, .2), .095, 0); m.fix(); kj = [r.random() for _ in m.f]
    m.paint(lambda p, n, c, i: ramp(('#b87a14', '#ffc83c', '#fff0a8'), .45 + .45 * n[2]) if m.t[i] == 'rim' else mix(ramp(('#b8b2c0', '#f2eee9', '#ffffff'), .5 + .35 * n[2] + .1 * kj[i]), '#8a8698', .22 if kj[i] > .8 else 0))
    m.m = ['Metal' if t == 'rim' else 'Gem' for t in m.t]
    for k in range(5): # laurel wreath in gold, open at the front
        for s in (-1, 1): a = math.radians(90 + s * (18 + k * 30)); m.add(metal(leaf(.42, .2, .03, .2), GOLD), (1.0 * math.cos(a), 1.0 * math.sin(a), -.42 + .13 * k), rot(z=math.degrees(a) - s * 80))
    return m


def base_ice():
    o = M() # broken floe with snow on it
    o.add(stone(disc(.38, .35, 0, .1, 7, .02, .2), '#4a94cc', '#c4ecff', 1)); o.add(stone(disc(.3, .25, .09, .17, 7, .02, .6), '#5aa4d8', '#d8f4ff', 2))
    o.add(lathe([(.27, .15), (.28, .175), (.24, .2), (.12, .215), (0, .218)], 9, tags=None).fix().smooth().flat('#ffffff').mat('Stone'))
    o.add(ring_of(lambda i: motif('Ice', (.2, .14)[i % 2], i), 8, .33, .08, 0)); return o


@gem('everfrost', base=base_ice, top=.22, look=dict(trans=.45, rough=.05))
def everfrost():
    o = M(); p = Pal('#3a8cd8', '#a8dcff', '#f0fbff', '#ffffff') # a thick six-branched snow crystal
    for k in range(6):
        a = k * 60; arm = bevel(crystal(.13, 1.08, .26, 4, phase=45), .02).gem(p, k, .16, .2)
        for z, l, w in ((.5, .3, .085), (.76, .24, .075)):
            for s in (-1, 1): arm.add(crystal(w, l, .12, 4, phase=45).gem(p, k + 7, .14, .2), (0, 0, z), rot(y=s * 60))
        o.add(arm, (0, 0, 0), rot(y=a))
    hx = lambda r: [(math.cos(i * math.pi / 3) * r, math.sin(i * math.pi / 3) * r) for i in range(6)]
    return o.add(bevel(pillow(hx(.38), .46, .5, .3, twist=False), .025).gem(Pal('#1f6cc8', '#5cb4ff', '#c8efff', '#ffffff'), 2)).add(bevel(slab(hx(.16), .6, 0), .02).flat('#ffffff'))


def base_haunted():
    o = M() # grave slab, iron fence spikes, two candles
    o.add(stone(disc(.38, .37, 0, .06, 8, .012, .39), '#262334', '#66607c', 1)); o.add(stone(disc(.32, .27, .06, .2, 8, .014, .39), '#302c40', '#787190', 2))
    o.add(lathe([(.2, .19), (.18, .213), (0, .213)], 8, .39).flat('#8a4ae0').mat('Stone'))
    for i in range(12):
        if i % 6 == 0: continue
        a = i * 30; q = math.radians(a); o.add(metal(join(tube([(0, 0, 0), (0, 0, .13)], .012, 4), lathe([(.0, .12), (.028, .145), (0, .2)], 4)), IRON), (.35 * math.cos(q), .35 * math.sin(q), .05))
    o.add(metal(torus(.35, .009, 24, 3).xf(loc=(0, 0, .12)), IRON))
    for a in (-90, 90): q = math.radians(a); o.add(lathe([(.035, 0), (.032, .1), (0, .1)], 7).flat('#e8dfc4').mat('Metal'), (.355 * math.cos(q), .355 * math.sin(q), .05)).add(flame(.09, .03, 2, ('#ff7a12', '#ffb83a', '#fff0a0')).mat('Glow'), (.355 * math.cos(q), .355 * math.sin(q), .15))
    return o


@gem('haunted_jet', base=base_haunted, top=.22, look=dict(trans=0, rough=.06))
def haunted_jet():
    m = bevel(pillow(ol_ellipse(12, .78, .98, .26), .5, .7, .3, twist=False), .03).gem(Pal('#050409', '#1c1826', '#4c4464', '#a89cc8'), 5, .18, .4)
    for k in range(12): # beaded silver frame
        a = (k + .5) * TAU / 12; m.add(metal(ico(0).xf(s=.115), ('#4a4658', '#a29cb4', '#f0ecff')), (.88 * math.cos(a), 0, 1.08 * math.sin(a)))
    for a, s in ((90, 1), (270, .8), (0, .7), (180, .7)): q = math.radians(a); m.add(metal(slab([(-.16, 0), (-.05, .12), (0, .34), (.05, .12), (.16, 0)], .12, .015), ('#4a4658', '#a29cb4', '#f0ecff')), (.92 * math.cos(q), 0, 1.12 * math.sin(q)), rot(y=90 - a), s)
    for s in (-1, 1): # the eye, front and back
        e = pillow([(.46 * math.cos(t), .24 * math.sin(t) * (1 if abs(math.cos(t)) < .99 else 0)) for t in (i * TAU / 12 for i in range(12))], .12, .6, .1, twist=False)
        m.add(e.paint(lambda p, n, c, i: mix('#ff4a0a', '#ffe06a', min(1, max(0, 1.2 - 2.4 * abs(p[0]))))).mat('Glow'), (0, s * .24, 0)); m.add(pillow([(.055, 0), (0, .19), (-.055, 0), (0, -.19)], .1, .4, .1, twist=False).flat('#0a0408'), (0, s * .29, 0))
    return m.add(flame(.34, .15, 3, ('#ff5a0a', '#ff9a1c', '#ffe88a')).mat('Glow'), (0, 0, 1.2))


def base_security():
    o = M() # steel pad, hazard stripes, bolts
    o.add(metal(disc(.38, .38, 0, .05, 8, .012, .3927), STEEL)); n = 16
    h = lathe([(.345, .05), (.345, .12)], n); h.fix(); o.add(h.paint(lambda p, nn, c, i: '#ffc21a' if i % 2 else '#1c1e26').mat('Stone')); o.add(metal(disc(.36, .35, .115, .15, 8, .01, .3927), STEEL)); o.add(metal(disc(.26, .24, .15, .21, 8, .012, .3927), ('#2c3442', '#5c6a80', '#b8c8dc')))
    for i in range(8): a = i * 45; q = math.radians(a); o.add(metal(lathe([(.026, 0), (.026, .02), (.018, .028)], 6), STEEL), (.31 * math.cos(q), .31 * math.sin(q), .15))
    return o.add(lathe([(.16, .2), (.15, .222), (0, .222)], 8, .3927).flat('#9fe8ff').mat('Stone'))


@gem('ballistic_glass', base=base_security, top=.22, look=dict(trans=.5, rough=.06))
def ballistic_glass():
    y = .16; o = M(); r = random.Random(9); hub = np.array([.12, .1]) # laminated pane, a bullet scar and its web of cracks
    ol = [(-.8, -.62), (-.62, -.8), (.62, -.8), (.8, -.62), (.8, .62), (.62, .8), (-.62, .8), (-.8, .62)]
    ang = sorted((math.atan2(z - hub[1], x - hub[0]), x, z) for x, z in ol + [(0, -.8), (.8, 0), (0, .8), (-.8, 0)])
    P = [np.array(a[1:]) for a in ang]; n = len(P); mid = [hub + (p - hub) * r.uniform(.42, .62) for p in P]; near = [hub + (p - hub) * .16 for p in P]
    for i in range(n):
        k = (i + 1) % n
        for q in ([near[i], mid[i], mid[k], near[k]], [mid[i], P[i], P[k], mid[k]]):
            o.add(slab([tuple(np.mean(q, 0) + (w - np.mean(q, 0)) * .87) for w in q], 2 * y * r.uniform(.9, 1.25), .0).gem(Pal('#4a90b4', '#a8dcf0', '#e8faff', '#ffffff'), i * 3 + len(o.f), .22, .3, .3))
    o.add(slab(ol, y * 1.3, 0).flat('#ffffff'))
    R = [[(x * a, yy, z * a) for x, z in ol] for a, yy in ((1.14, -.2), (1.14, .2), (.98, .2), (.98, -.2))]; fr = loft(R, closed=True).fix(); fr = bevel(fr, .03, 40); o.add(metal(fr, STEEL))
    for x in (-1, 1):
        for z in (-1, 1): o.add(metal(lathe([(.09, 0), (.09, .05), (.06, .08)], 6), ('#2c3442', '#5c6a80', '#e8f0ff')), (x * .74, -.19, z * .74), rot(x=90)).add(metal(lathe([(.09, 0), (.09, .05), (.06, .08)], 6), ('#2c3442', '#5c6a80', '#e8f0ff')), (x * .74, .19, z * .74), rot(x=-90))
    for s in (-1, 1): o.add(metal(lathe([(.13, -.05), (.1, .04), (.05, .08), (0, .1)], 8), GOLD), (hub[0], s * .17, hub[1]), rot(x=-90 * s))
    return o


def base_techno():
    o = M() # hexagonal reactor pad with cables
    D = ('#10141f', '#2c3548', '#6c7c9c'); o.add(metal(disc(.38, .37, 0, .06, 6, .014), D)).add(metal(disc(.3, .27, .06, .16, 6, .014), D)); o.add(lathe([(.315, .058), (.315, .09), (.27, .09)], 6).flat('#aaff2a').mat('Glow'))
    for i in range(6):
        a = i * 60 + 30; q = math.radians(a); o.add(metal(tube([(.36, 0, .05), (.37, 0, .13), (.3, 0, .17), (.24, 0, .15)], .02, 5), ('#6a5a08', '#e8c81a', '#fff6a0') if i % 2 else D), r=(0, 0, a))
    o.add(metal(disc(.23, .2, .15, .2, 12, .01), STEEL)); return o.add(lathe([(.15, .19), (.14, .212), (0, .212)], 12).flat('#d8ff6a').mat('Glow'))


@gem('reactor_crystal', base=base_techno, top=.22, look=dict(trans=.1, glow=.8))
def reactor_crystal():
    o = bevel(crystal(.3, 1.7, .4, 6, both=True), .04).gem(Pal('#4aa800', '#a8ff1e', '#ecff7a', '#ffffff'), 3, .16).mat('Glow'); D = ('#1a2030', '#46526c', '#a8b8d8')
    for z in (.12, 1.58): o.add(metal(ring6(.64, .44, z, .09), D))
    for k in range(6): a = math.radians(k * 60); o.add(metal(tube([(.55 * math.cos(a), .55 * math.sin(a), .1), (.68 * math.cos(a), .68 * math.sin(a), .85), (.55 * math.cos(a), .55 * math.sin(a), 1.6)], .05, 4), D if k % 2 else ('#6a5a08', '#e8c81a', '#fff6a0')))
    o.add(metal(ring6(.72, .6, .85, .05), STEEL)); return o


def ring6(r1, r0, z, h, n=6):
    f = lambda r, zz: [(r * math.cos(i * TAU / n), r * math.sin(i * TAU / n), zz) for i in range(n)]
    return loft([f(r1, z - h), f(r1, z + h), f(r0, z + h), f(r0, z - h)], closed=True).fix()


def base_false():
    o = M() # clay workbench: slab, half-shaped little hands
    o.add(stone(disc(.38, .36, 0, .08, 9, .02), '#5a463c', '#a88c78', 1)).add(stone(disc(.3, .26, .07, .2, 9, .02, .3), '#6a5244', '#c0a48c', 2)); o.add(lathe([(.19, .19), (.17, .212), (0, .212)], 9, .3).flat('#8a5ab0').mat('Stone'))
    def hand(i):
        h = M()
        for k, (a, l) in enumerate(((-34, .11), (-12, .15), (10, .15), (32, .11))): h.add(tube([(0, 0, .06), (0, l * math.sin(math.radians(a)) * .7, .06 + l * .6), (-.035, l * math.sin(math.radians(a)), .06 + l)], lambda t: .02 * (1 - .3 * t), 5))
        h.add(lathe([(.03, -.02), (.045, .03), (.035, .08)], 6).xf(s=(.7, 1.3, 1))); return stone(h, '#6a5244', '#d8bca0', 3)
    return o.add(ring_of(hand, 4, .345, .06, 45))


@gem('homunculus_stone', base=base_false, top=.22, look=dict(trans=0, rough=.4))
def homunculus_stone():
    H = hull_planes([((0, 0, 1), .95, None), ((0, 0, -1), .88, None)] + [cone_plane(i * 45 + 22.5, 90, .8, 0) for i in range(8)] + [cone_plane(i * 45 + 22.5, 48, .8, .46) for i in range(8)] + [cone_plane(i * 45 + 22.5, 138, .74, -.5) for i in range(8)]).xf(s=(1.0, .9, 1))
    m = stone(bevel(H, .05), '#6b574b', '#c4aa94', 4).mat('Gem'); c = ('#54443a', '#a88f7c', '#e0c8b0'); T = lambda q: q.fix().paint(lambda p, n, cc, i: ramp(c, .45 + .45 * n[2]))
    for s in (1, -1): # a face on both sides: heavy brow, nose, one eye awake
        f = M(); f.add(T(bevel(box(1.05, .26, .2), .05)), (0, -.72, .36), (0, 0, 0)).add(T(bevel(loft([[(-.15, 0, -.24), (.15, 0, -.24), (.1, 0, .22), (-.1, 0, .22)], [(-.1, -.26, -.2), (.1, -.26, -.2), (.05, -.08, .22), (-.05, -.08, .22)]]), .03)), (0, -.68, .06))
        f.add(ball(.17, 8, 5).flat('#1c1218'), (-.3, -.68, .16)).add(ball(.17, 8, 5).flat('#1c1218'), (.3, -.68, .16)); f.add(ball(.1, 8, 4).paint(lambda p, n, cc, i: mix('#8a3ae0', '#f0c8ff', .5 + .5 * n[2])).mat('Glow'), (-.3, -.8, .16)).add(ball(.07, 6, 4).paint(lambda p, n, cc, i: mix('#8a3ae0', '#f0c8ff', .5 + .5 * n[2])).mat('Glow'), (.31, -.82, .15))
        f.add(box(.62, .12, .07).flat('#1c1218'), (0, -.74, -.36))
        for x in (-.18, .02, .2): f.add(box(.1, .14, .1).flat('#eadcc4'), (x, -.74, -.33))
        m.add(f, (0, 0, 0), rot(z=0 if s == 1 else 180))
    for s in (-1, 1): m.add(T(bevel(box(.2, .3, .44), .05)), (s * .86, 0, .08))
    return m.add(motif('Dark', .24), (0, 0, .92))


def base_hell():
    o = M() # split basalt over fire, ringed with fangs
    o.add(lathe([(.33, 0), (.34, .08), (.24, .17), (0, .17)], 10).paint(lambda p, n, c, i: mix('#d81c04', '#ff8a1a', p[2] / .17)).mat('Glow')); r = random.Random(6)
    for i in range(7): a = i * 360 / 7; b = bevel(hull_planes([((1, 0, .25), .13, None), ((-1, 0, 0), .11, None), ((0, 1, .1), .128, None), ((0, -1, .1), .128, None), ((0, 0, 1), r.uniform(.09, .15), None), ((0, 0, -1), 0, None)]), .014); o.add(stone(b, '#1c1216', '#5e4644', i), (.275 * math.cos(math.radians(a)), .275 * math.sin(math.radians(a)), 0), rot(z=a))
    o.add(ring_of(lambda i: horn(.2, .035, .7, cols=('#2a1616', '#8a5a48', '#ffe8c8')).mat('Stone'), 7, .34, .08, 360 / 14)); return o.add(stone(disc(.2, .17, .15, .2, 7, .012), '#1c1216', '#5e4644', 9)).add(lathe([(.13, .19), (.12, .212), (0, .212)], 7).flat('#ffb02a').mat('Glow'))


@gem('brimstone', base=base_hell, top=.22, look=dict(trans=.1, rough=.2))
def brimstone():
    p = Pal('#7a0c04', '#e8380c', '#ffb01e', '#fff08a'); m = bevel(weld(pebble(18, 31, (.86, .74, .9)), .14), .05).gem(p, 3, .26, .8, flash=['#ffd21e', '#fff07a'])
    for s in (-1, 1): # ram horns
        pts = [(s * .5, 0, .5), (s * .86, .06, .66), (s * 1.08, .06, .98), (s * 1.0, 0, 1.32), (s * .78, -.06, 1.52)]
        m.add(tube(pts, lambda t: .2 * (1 - .92 * t), 6, tip1=True).fix().paint(lambda q, n, c, i: ramp(('#1e1012', '#6a3a30', '#ffdca8'), .3 + .35 * n[2] + .35 * (q[2] - .5))).mat('Stone'))
    for x, y, z, s in ((.06, .05, .98, .22), (-.09, .0, 1.22, .16), (.07, .03, 1.42, .11)): m.add(ico(0).fix().paint(lambda q, n, c, i: mix('#4a3438', '#c4a49a', .5 + .5 * n[2])).mat('Stone'), (x, y, z), None, s)
    for s in (-1, 1): m.add(flame(.34, .11, 3).mat('Gem'), (.0, s * .62, .12), rot(x=-20 * -s))
    return m
