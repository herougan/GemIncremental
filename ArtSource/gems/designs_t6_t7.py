"""Tiers 6 and 7: mythics and the five legendaries."""
from gemlib import *
from plinths import *
from registry import gem
from designs_t4 import RAINBOW, petal, ring6


def arc(R, a0, a1, z, r=.03, seed=1, n=9, jag=.12, tilt=None, col=('#ffd21e', '#fffbd0')):
    """Jagged electric arc along part of a circle."""
    rnd = random.Random(seed); pts = []
    for i in range(n): t = i / (n - 1); a = math.radians(a0 + (a1 - a0) * t); q = R + (rnd.uniform(.3, 1) * jag * (1 if i % 2 else -1) if 0 < i < n - 1 else 0); pts.append((q * math.cos(a), q * math.sin(a), z + (rnd.uniform(-1, 1) * jag * .8 if 0 < i < n - 1 else 0)))
    o = tube(pts, lambda t: r * (.35 + 1.1 * math.sin(math.pi * t)), 4).fix().paint(lambda p, nn, c, i: mix(col[0], col[1], .5 + .5 * nn[2])).mat('Glow'); return o.xf(r=tilt) if tilt else o


@gem('electrum', look=dict(rough=.05))
def electrum():
    # one liquid ball, gold and silver chasing each other
    n, k = 20, 14; S = ('#6c7890', '#d4deec', '#ffffff'); rings = []
    for i in range(k + 1): b = -math.pi / 2 + math.pi * i / k; tw = 2.6 * math.sin(b); r = .7 * math.cos(b); rings.append([(0, 0, .7 * math.sin(b))] if i in (0, k) else [(r * math.cos(tw + j * TAU / n), r * math.sin(tw + j * TAU / n), .7 * math.sin(b)) for j in range(n)])
    o = loft(rings).smooth(); side = [(i % n) // 5 % 2 for i in range(len(o.f))]; o.fix().paint(lambda p, nn, c, i: ramp(GOLD if side[i] else S, .42 + .45 * nn[2])).mat('Metal')
    for a, z, s, c in ((20, .62, .15, GOLD), (150, -.5, .13, S), (250, .3, .17, S), (310, -.35, .14, GOLD)): # drops that never fall
        q = math.radians(a); o.add(metal(ball(s, 8, 5), c), (1.0 * math.cos(q), 1.0 * math.sin(q), z))
    for i, t in enumerate(((20, 0, 0), (-24, 30, 0), (70, 10, 0))): o.add(arc(.92, 200 + i * 40, 420 + i * 40, 0, .05, i + 2, 9, .12, t, ('#4ab8ff', '#f0fcff')))
    return o.add(metal(lathe([(.16, 0), (.05, .16), (.07, .24), (0, .3)], 8).smooth(), GOLD), (0, 0, .66))


def M_tri(m):
    o = M(); o.v = m.v
    for f, t, s in zip(m.f, m.t, m.s):
        for i in range(1, len(f) - 1): o.face([f[0], f[i], f[i + 1]], tag=t, smooth=s)
    return o


@gem('void_diamond', look=dict(trans=0, rough=.04))
def void_diamond():
    # a brilliant hung upside down: light runs along its edges and pieces of it are drifting away
    P = brilliant(8, 40, 46, .5, .1).xf(s=(.84, .84, -.92)).fix(); m = bevel(P, .022).gem(Pal('#020104', '#0c0814', '#2e2446', '#7a5cc0'), 4, .5, .3); m.paint(lambda p, n, c, i: mix('#a06aff', '#ffffff', .25 + .5 * max(n[2], 0)), 'bevel', 'Glow')
    for i in range(7): # splinters
        a = i * 51 + 10; q = math.radians(a); z = (.66, -.6, .3, -.24)[i % 4]; r = (.7, .72, .98, .96)[i % 4]; s = (.085, .1, .08, .07)[i % 4]; o = weld(hull_planes([((1, .2, .3), 1, None), ((-1, .3, .2), .8, None), ((.1, 1, -.4), .7, None), ((-.2, -1, -.3), .7, None), ((.3, .1, 1), 1.4, None), ((-.2, .1, -1), 1.3, None)]), .1).gem(Pal('#0a0618', '#4a2e88', '#b08af0'), i, .4); m.add(o, (r * math.cos(q), r * math.sin(q), z), rot(i * 40, i * 25, a), s)
    halo = torus(1.05, .034, 28, 4).xf(r=(90, 0, 0)).flat('#fff6e0').mat('Glow'); return m.add(halo, (0, 0, .06), rot(z=0)).add(stargem(.24, 4, ('#ffffff', '#c8a0ff'), .08).mat('Glow'), (0, 0, 1.06))


def feather_wing(n=6, span=1.0, th=.05, cols=None, sweep=70, lift=20, fat=.17):
    """Fan of feathers in the XZ plane, growing out along +X; the first is the longest and highest."""
    o = M()
    for i in range(n):
        t = i / (n - 1); a = math.radians(lift + sweep * (1 - t) - 12); L = span * (1.0 - .46 * t); w = fat * span * (1 - .2 * t)
        ol = [(0, -w * .35), (L * .45, -w * .62), (L * .82, -w * .45), (L, .0), (L * .8, w * .32), (L * .4, w * .42), (0, w * .3)]; m = slab(ol, th * (1.6 - .5 * t), th * .3 if i < n - 2 else 0)
        c = cols[i % len(cols)] if isinstance(cols[0], tuple) else cols; m.paint(lambda p, nn, cc, k, m=m, L=L, c=c: ramp(c, p[0] / L * .9 + (.14 if m.t[k] == 'bevel' else 0))); o.add(m, (0, (.03 if i % 2 else -.03) * span, -.16 * t * span), rot(y=-math.degrees(a)))
    return o


@gem('phoenix_ruby', w=.9, h=.92, look=dict(trans=.3))
def phoenix_ruby():
    o = bevel(pillow(ol_pear(12, .54, .7, .9), .78, .5, .3), .03).gem(Pal('#6a0010', '#e8122a', '#ff6a50', '#ffe0c8'), 4, .22); F = ('#c81408', '#ff7a14', '#ffe860')
    for s in (-1, 1): # wings raised, tail streaming
        w = feather_wing(5, 1.24, .07, F, 70, 2, .27).mat('Gem'); o.add(w, (s * .26, .02, .1), None, (s, 1, 1)); o.add(feather_wing(3, .66, .09, ('#ff5a10', '#ffb01e', '#fff2a8'), 60, 24, .2).mat('Gem'), (s * .28, -.02, .02), None, (s, 1.5, 1))
    for a, l in ((-26, .62), (0, .82), (26, .62)): o.add(slab([(-.05, 0), (-.13, -.5 * l), (0, -l * 1.1), (.13, -.5 * l), (.05, 0)], .09, .015).paint(lambda p, n, c, i: ramp(F, -p[2] / l)).mat('Gem'), (.5 * math.sin(math.radians(a)) * .5, 0, -.5), rot(y=-a))
    for a, h in ((-24, .3), (0, .42), (24, .3)): o.add(flame(h, .075, 2, ('#ff5a10', '#ffb01e', '#fff2a8'), 5).mat('Glow'), (.07 * math.sin(math.radians(a)), 0, .6), rot(y=a))
    return o.add(metal(torus(.17, .04, 14, 5), GOLD), (0, 0, .56))


@gem('leviathan_sapphire', w=.88, look=dict(trans=.3))
def leviathan_sapphire():
    o = bevel(pillow(ol_ellipse(10, .56, .78, .31), .84, .48, .3), .03).gem(Pal('#0a1a78', '#2058e8', '#78b0ff', '#e6f2ff'), 4, .2).xf(loc=(0, 0, .1)); N = 30; pts = []
    for i in range(N): t = i / (N - 1); a = t * TAU * 1.95 + 2.2; R = .8 + .1 * math.sin(t * 5) - .28 * max(0, t - .84) / .16 * .4; pts.append((R * math.cos(a), R * math.sin(a), -.72 + 1.5 * t))
    rad = lambda t: .045 + .125 * math.sin(math.pi * min(t * 1.15 + .02, 1) ** .8) * 1.0 + (.03 if t > .8 else 0)
    b = tube(pts, rad, 6, tip0=True).fix().smooth(); b.paint(lambda p, n, c, i: ramp(('#04505c', '#12b0a0', '#a8ffdc'), .42 + .42 * n[2] + .1 * ((i // 6) % 2))); o.add(b)
    for i in range(3, N - 2, 2): # fins down its back
        p, d = np.array(pts[i]), np.array(pts[i + 1]) - np.array(pts[i - 1]); u = np.array([p[0], p[1], 0]); u /= np.linalg.norm(u); up = u * .75 + np.array([0, 0, .75]); r = rad(i / (N - 1)); m = lathe([(1, 0), (0, 1.5)], 4); m.fix().paint(lambda q, n, c, k: ramp(('#1c4ad0', '#6ae0ff', '#ffffff'), q[2])); o.add(m, p + up * r * .8, look(up, d), (r * .75, r * .35, r * 1.0))
    e = np.array(pts[-1]); d = e - np.array(pts[-3]); d[2] = .0; d /= np.linalg.norm(d); R = np.stack([d, np.cross((0, 0, 1), d), np.array([0, 0, 1.])], 1); c = ('#04505c', '#16b8a4', '#b4ffe0'); H = M()
    T = lambda m: m.fix().paint(lambda p, n, cc, i: ramp(c, .45 + .45 * n[2]))
    H.add(T(bevel(loft([[(-.12, -.17, -.12), (-.12, .17, -.12), (-.12, .15, .16), (-.12, -.15, .16)], [(.2, -.17, -.1), (.2, .17, -.1), (.2, .13, .15), (.2, -.13, .15)], [(.52, -.09, -.06), (.52, .09, -.06), (.52, .07, .05), (.52, -.07, .05)]]), .02))).add(T(loft([[(.0, -.12, -.2), (.0, .12, -.2), (.0, .12, -.12), (.0, -.12, -.12)], [(.44, -.06, -.24), (.44, .06, -.24), (.44, .06, -.18), (.44, -.06, -.18)]])))
    for s in (-1, 1): H.add(ball(.06, 6, 4).flat('#ffe04a').mat('Glow'), (.2, s * .13, .1)).add(tube([(-.05, s * .1, .14), (-.26, s * .17, .32), (-.5, s * .18, .38)], lambda t: .05 * (1 - .9 * t), 4).flat('#e8fff4')).add(slab([(0, -.12), (-.34, -.2), (-.42, .05), (-.3, .2), (0, .1)], .03, 0).paint(lambda p, n, cc, i: mix('#1c4ad0', '#8af0ff', -p[0] / .4)), (-.06, s * .17, .02), rot(z=-s * 34))
    return o.add(H, e, R, 1.05)


@gem('gaia_emerald', look=dict(trans=.25), w=.86)
def gaia_emerald():
    # an island adrift: turf, a tree, a spring that falls off the edge, and the emerald keel that holds it up
    ol = [(1 + .1 * math.sin(3 * a + 1) + .05 * math.sin(5 * a)) for a in (i * TAU / 14 for i in range(14))]; ring = lambda r, z: [(r * w * math.cos(i * TAU / 14), r * w * math.sin(i * TAU / 14), z) for i, w in enumerate(ol)]
    r = random.Random(3); P = brilliant(7, 40, 50, .6, .1); keel = bevel(hull_planes([cone_plane(i * 360 / 7, 180 - 56, .82, -.12) for i in range(7)] + [cone_plane(i * 360 / 7 + 26, 180 - 40, .52, -.5) for i in range(7)] + [((0, 0, 1), -.06, 'table')]), .035).gem(Pal('#02502c', '#10b454', '#74f090', '#e4ffe6'), 4, .24); o = keel
    e = loft([ring(.72, -.16), ring(.94, -.02), ring(.96, .06)]).fix(); o.add(stone(e, '#5a381e', '#b8824a', 4)); t = loft([ring(.94, .04), ring(1.02, .1), ring(.96, .2), ring(.5, .27), [(0, 0, .29)]]).fix(); js = [r.random() for _ in t.f]; o.add(t.paint(lambda p, n, c, i: ramp(('#2c8a24', '#62cc38', '#b8f26a'), .3 + .45 * n[2] + .25 * js[i])).mat('Stone'))
    o.add(tube([(-.22, .1, .2), (-.2, .1, .5), (-.12, .08, .74)], lambda q: .1 * (1 - .45 * q), 6).fix().soft('#5a3418', '#a06c3a').mat('Stone'))
    for x, y, z, s in ((-.14, .08, .98, .36), (-.4, .14, .82, .26), (.12, -.06, .84, .27)): o.add(ico(1).fix().paint(lambda p, n, c, i: ramp(('#1e7a2c', '#46c04a', '#c0f47a'), .45 + .45 * n[2] + .1 * ((i * 7) % 3 - 1))).mat('Stone'), (x, y, z), None, s)
    w = lambda m: m.fix().paint(lambda p, n, c, i: mix('#2aa8e8', '#eafcff', .4 + .5 * n[2])); o.add(w(lathe([(.26, .22), (.24, .3), (0, .3)], 9)), (.42, -.3, 0)); o.add(w(tube([(.5, -.42, .28), (.7, -.66, .24), (.78, -.74, -.02), (.79, -.75, -.55)], lambda t: .1 * (1 - .35 * t), 5, flat=.5)))
    for a, d, s in ((60, .7, .2), (110, .74, .14), (200, .72, .16)): q = math.radians(a); o.add(bevel(crystal(.3, 1.4, .5, 6), .06).gem(Pal('#02502c', '#1cc864', '#9affb0'), a, .2), (d * math.cos(q), d * math.sin(q), .2), None, s)
    for a, z, s in ((20, -.5, .13), (150, -.42, .1), (265, -.62, .12)): q = math.radians(a); o.add(stone(pebble(9, a % 5), '#5a381e', '#b8824a', 3), (.86 * math.cos(q), .86 * math.sin(q), z), None, s)
    return o


@gem('stormlord_topaz', look=dict(trans=.35))
def stormlord_topaz():
    o = bevel(brilliant(7, 42, 46, .52, .12), .035).gem(Pal('#a85c00', '#ffbe14', '#ffee70', '#fffde0'), 6, .22).xf(s=.62, loc=(0, 0, .34)); C = ('#2c4a78', '#6ca0d8', '#e8f8ff')
    o.add(metal(lathe([(.66, -.06), (.74, 0), (.74, .14), (.66, .2), (.58, .2), (.58, -.06)], 12, tags=['bevel', None, 'bevel', None, None]), GOLD))
    for i in range(6): # crown of bolts, tall and short in turn, leaning out so the stone shows
        a = i * 60 - 60; h = .98 if i % 2 == 0 else .62; q = math.radians(a); o.add(bolt(h, .11, ('#ffb40a', '#fff07a'), .74, .024 if i % 2 == 0 else 0).mat('Glow'), (.7 * math.cos(q), .7 * math.sin(q), .1), rot(z=a + 90) @ rot(x=13))
    o.add(ring_of(stud(.085, .07, 5, Pal('#0a4a8c', '#2fb0f0', '#d0f8ff')).xf(r=(0, 90, 0)), 8, .745, .07, 22.5))
    for i in range(6): a = i * TAU / 6; r = .27 + .05 * (i % 2); o.add(ball(r, 7, 4).paint(lambda p, n, c, k: ramp(('#48587c', '#98aace', '#ffffff'), .5 + .5 * n[2])), (.5 * math.cos(a), .5 * math.sin(a), -.24 - .05 * (i % 2))) # the thunderhead under it
    for i in range(3): a = i * 120 + 40; q = math.radians(a); o.add(bolt(.5, .08, ('#ffb40a', '#fff6a0'), 1, 0).mat('Glow'), (.36 * math.cos(q), .36 * math.sin(q), -.86), rot(z=a + 90))
    return o


@gem('reaper_amethyst', h=.9, w=.84, look=dict(trans=.25, rough=.05))
def reaper_amethyst():
    p = Pal('#260858', '#7a28d8', '#c284ff', '#f4e4ff'); o = M()
    n = 11; top, bot = [], [] # the blade: a long hooked crescent, thin at the edge
    for i in range(n):
        t = i / (n - 1); a = math.radians(112 - 128 * t); w = .44 * math.sin(math.pi * (1 - .84 * t)) ** .8 if 0 < t < 1 else 0
        top.append((1.12 * math.cos(a) + .12, 1.02 * math.sin(a) + .02)); bot.append((.12 + (1.12 - w) * math.cos(a), .02 + (1.02 - w) * math.sin(a)))
    L = M(); T = [[L.vert((x, y, z)) for x, z in top[:-1]] for y in (-.075, .075)]; E = [L.vert((x, 0, z)) for x, z in bot[:-1]]; tip = L.vert((top[-1][0], 0, top[-1][1])); m = n - 1
    for i in range(m - 1): L.face([T[0][i], T[0][i + 1], T[1][i + 1], T[1][i]], tag='spine'); L.face([T[0][i], E[i], E[i + 1], T[0][i + 1]], tag='l'); L.face([T[1][i], T[1][i + 1], E[i + 1], E[i]], tag='r')
    L.face([T[0][-1], tip, T[1][-1]], tag='spine'); L.face([T[0][-1], E[-1], tip]); L.face([T[1][-1], tip, E[-1]]); L.face([T[0][0], T[1][0], E[0]]); L.fix()
    e = [np.array([x, 0, z]) for x, z in bot[:-1]] + [np.array([top[-1][0], 0, top[-1][1]])]; o.add(bevel(L, .016, 25).gem(p, 5, .24, .2)); o.add(tube(e, lambda t: .03 * (1 - .6 * t) + .008, 4).flat('#c8ff3a').mat('Glow')) # venom along the edge
    o.add(bevel(crystal(.115, 2.1, .3, 6), .02).gem(Pal('#1a0830', '#4a2088', '#9a6ad8'), 3, .2, .4), (-.3, 0, -1.05), (0, 3, 0)); o.add(bevel(octa(), .08).gem(p, 9, .24, flash=['#ff5aa0']), (-.24, 0, .82), None, (.3, .3, .34))
    for z, w in ((-.6, .15), (-.1, .15), (.42, .17)): o.add(metal(torus(w, .045, 10, 5), ('#3a3450', '#8a80a8', '#e8e0ff')), (-.3 + (z + 1.05) * .05, 0, z))
    for a, h in ((30, .5), (150, .42), (270, .55)): q = math.radians(a); o.add(crystal(.1, h, .24, 5, a).gem(p, a, .2), (-.3 + .12 * math.cos(q), .12 * math.sin(q), -.98), look((math.cos(q) * .8, math.sin(q) * .8, 1)))
    return o


@gem('aurora_opal', look=dict(trans=.15, rough=.1, glow=.25), w=.86)
def aurora_opal():
    P = bevel(weld(pebble(30, 11, (.5, .48, .66)), .1), .025); fire = ['#8af0d0', '#7ad4ff', '#b49aff', '#ff9ad8', '#a8ffb0']; r = random.Random(5); pk = [r.choice(fire) if r.random() < .6 else None for _ in P.f]
    o = P.paint(lambda p, n, c, i: '#ffffff' if P.t[i] == 'bevel' else mix(ramp(('#b8c4e0', '#eef4fa', '#ffffff'), .5 + .45 * n[2]), pk[i] or '#ffffff', .6 if pk[i] else 0)); A = [('#1ce88a', '#5affc0', '#4aa8ff', '#a04aff'), ('#38d0ff', '#6affd0', '#b8ff6a', '#38e08a'), ('#c04aff', '#ff6ac8', '#6a7aff', '#3ad8ff')]
    for k, (R, z0, h, a0, sw, dz) in enumerate(((.98, -.5, .52, 200, 290, .5), (.82, -.1, .46, 40, 250, .62), (.7, -.78, .36, 300, 230, .36))): # curtains of light, rippling
        n = 20; B, T = [], []
        for i in range(n + 1): t = i / n; a = math.radians(a0 + sw * t); q = R * (1 + .1 * math.sin(t * 19)); f = math.sin(math.pi * min(max(t, .03), .97)) ** .6; z = z0 + dz * t; B.append((q * math.cos(a), q * math.sin(a), z)); T.append((q * .96 * math.cos(a), q * .96 * math.sin(a), z + h * f * (1 + .14 * math.sin(t * 31))))
        m = M(); w = .02; V = [[m.vert(np.array(p) * np.array([s, s, 1])) for p in Q] for Q, s in ((B, 1 + w), (T, 1 + w), (T, 1 - w), (B, 1 - w))]
        for i in range(n):
            for j in range(4): m.face([V[j][i], V[j][i + 1], V[(j + 1) % 4][i + 1], V[(j + 1) % 4][i]], tag='b' if j == 3 else None)
        m.face([V[j][0] for j in range(4)]); m.face([V[j][n] for j in range(4)][::-1]); m.fix(); C = A[k]; cs = {}
        for i in range(n + 1):
            for j in range(4): c = ramp(C, i / n); cs[V[j][i]] = mix(c, WHITE, .05) if j in (1, 2) else mix(c, '#f4fff8', .72)
        m.c = [[cs[v] for v in f] for f in m.f]; o.add(m.mat('Glow'))
    return o.add(stargem(.17, 4).mat('Glow'), (.3, -.62, .72)).add(stargem(.13, 4).mat('Glow'), (-.62, .1, .8)).add(stargem(.12, 4).mat('Glow'), (.55, .5, -.6))


@gem('chronolite', look=dict(trans=.35, rough=.06))
def chronolite():
    B = ('#7a4a1c', '#d8964a', '#ffe0a8'); o = bevel(crystal(.36, 1.9, .55, 6, both=True), .03).gem(Pal('#4a90a8', '#b4ecf0', '#ffffff', '#ffffff'), 4, .2, .4).xf(loc=(0, 0, -.95))
    dial = gear(1.02, .88, 9, .13, .72, (GOLD[0], GOLD[1])); o.add(dial) # a clock gear as a halo, hour marks and hands
    for i in range(8): a = i * 45; q = math.radians(a); o.add(box(.055, .18, .12 if i % 2 else .2).flat('#fff6d8').mat('Metal'), (.79 * math.sin(q), 0, .79 * math.cos(q)), rot(y=a))
    for s in (-1, 1):
        for a, l, w in ((-52, .6, .075), (38, .74, .055)): o.add(metal(slab([(-w, -.12), (-w * .8, l * .7), (0, l), (w * .8, l * .7), (w, -.12)], .05, 0), ('#2c3a50', '#5c7898', '#d8ecff')), (0, s * .39, 0), rot(y=a))
        o.add(metal(lathe([(.12, 0), (.12, .06), (.07, .1), (0, .1)], 10), GOLD), (0, s * .37, 0), rot(x=-90 * s))
    for (x, z, s, k, y) in ((.62, -.74, .4, 8, .1), (-.72, .66, .36, 7, -.1), (-.6, -.8, .28, 6, .14)): o.add(gear(1, .74, k, .3, 0, (B[0], B[1])), (x, y, z), None, s).add(metal(octa(), GOLD), (x, y, z), None, (s * .4, s * .4, s * .4))
    return o.add(metal(torus(.62, .035, 20, 4), STEEL), (0, 0, 0), (0, 18, 0))


@gem('singularity', w=.9, h=.84, look=dict(trans=0, rough=.02, emit=1.05))
def singularity():
    o = ball(.44, 13, 8).flat('#000000').paint(lambda p, n, c, i: mix('#000000', '#1c0c38', max(0, n[2] - .5)))
    H = ['#ffffff', '#ffe9a0', '#ffa42a', '#f0501e', '#8a1c8c', '#2c0e5c']; n = 27 # accretion disc: hot inside, violet at the rim, swept into arms
    prof = [(.58, .0), (.68, .05), (.88, .045), (1.12, .018)]; rings = []
    for k, (r, h) in enumerate(prof): rings.append([(r * (1 + (.05 * k / 4) * math.sin(3 * (i * TAU / n) + k * .8)) * math.cos(i * TAU / n), r * (1 + (.05 * k / 4) * math.sin(3 * (i * TAU / n) + k * .8)) * math.sin(i * TAU / n), h) for i in range(n)])
    under = [[(x, y, -z) for x, y, z in r] for r in rings][::-1]
    d = loft(rings + under[:-1], closed=True).fix(); d.paint(lambda p, nn, c, i: ramp(H, (math.hypot(p[0], p[1]) - .6) / .52 + .13 * math.sin(3 * math.atan2(p[1], p[0]) + 9 * math.hypot(p[0], p[1])))).mat('Glow'); o.add(d, (0, 0, 0), (0, 0, 0))
    o.add(torus(.55, .045, 26, 4).xf(r=(90, 0, 0)).paint(lambda p, nn, c, i: mix('#ffb84a', '#fff6d8', .5 + .5 * p[2] / .55)).mat('Glow')).add(torus(.55, .03, 24, 4).xf(r=(90, 0, 90)).flat('#ffd890').mat('Glow')) # light bent up and over
    r = random.Random(4)
    for i in range(7): a = r.uniform(0, 6.28); R = r.uniform(.72, .98); z = r.choice((-1, 1)) * r.uniform(.24, .52); o.add(crystal(.05, .22, .1, 4, both=True).gem(Pal('#2c0e5c', '#8a4ae0', '#e0c0ff'), i, .2), (R * math.cos(a), R * math.sin(a), z), look((-math.cos(a), -math.sin(a), -z * 1.4)))
    for s in (-1, 1): o.add(lathe([(.1, 0), (.06, .2), (0, .52)], 6).fix().paint(lambda p, nn, c, i: mix('#c8a0ff', '#5a2ac0', p[2] / .52)).mat('Glow'), (0, 0, s * .42), None, (1, 1, s))
    return o.xf(r=(16, -12, 0))


# ---------------------------------------------------------------- tier 7

@gem('oricahclum', w=.9, h=.94, base=dict(body=('#3a0a14', '#9c2430')), look=dict(rough=.12))
def oricahclum():
    O = ('#6a3408', '#d88a28', '#ffe08c'); D = ('#1c4a44', '#3f8a78', '#a8e0c0'); o = M(); n = 20
    f = lambda r, y: [(r * math.cos(i * TAU / n), y, r * math.sin(i * TAU / n)) for i in range(n)]
    half = [(.74, .1, 'O'), (.71, .125, 'bevel'), (.58, .125, 'O'), (.56, .07, 'O'), (.43, .07, 'D'), (.42, .13, 'O'), (.32, .13, 'O'), (.29, .0, 'O')] # stepped face: rim, patinated channel, boss
    P = [(.74, -.1, 'O')] + half + [(r, -y, t) for r, y, t in half[::-1][1:-1]]; T = ['O'] + [t for _, _, t in half[1:]] + [half[-1 - i][2] for i in range(len(half) - 2)] + ['bevel']
    d = loft([f(r, y) for r, y, _ in P], tags=T, closed=True); D_ = d.copy(); metal(d, O); metal(D_, D); d.c = [b if t == 'D' else a for a, b, t in zip(d.c, D_.c, d.t)]; o.add(d)
    for i in range(16): # sixteen rays: broad blades and wavy tongues of flame
        a = i * 22.5
        if i % 2 == 0: ray = slab([(-.13, 0), (-.1, .2), (0, .42), (.1, .2), (.13, 0)], .13, .025); c = O
        else: ray = slab([(-.08, 0), (-.1, .1), (-.03, .2), (.0, .3), (.07, .18), (.04, .08), (.08, 0)], .1, 0); c = ('#a83c08', '#ff9a2a', '#ffe08c')
        o.add(metal(ray, c), (.68 * math.sin(math.radians(a)), 0, .68 * math.cos(math.radians(a))), rot(y=a))
    for i in range(8): # glyph studs on the patinated ring
        a = (i + .5) * TAU / 8
        for s in (-1, 1): o.add(metal(box(.08, .06, .05) if i % 2 else octa().xf(s=(.065, .05, .065)), GOLD), (.485 * math.cos(a), s * .1, .485 * math.sin(a)), rot(y=-math.degrees(a)))
    return o.add(bevel(pillow(ol_ellipse(10, .32, .32), .56, .5, .2), .02).gem(Pal('#a81c00', '#ff6a10', '#ffc83a', '#fff6c0'), 4, .2).mat('Glow')).add(metal(torus(.98, .028, 32, 4).xf(r=(90, 0, 0)), O))


@gem('socerorium', base=dict(body=('#150a2c', '#4a2a80')), look=dict(trans=.1, rough=.05, emit=1.0), w=.88)
def socerorium():
    # a cube within a cube, joined corner to corner, standing on its point
    c = [np.array([x, y, z], float) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]; E = [(a, b) for a in range(8) for b in range(a + 1, 8) if np.sum(np.abs(c[a] - c[b])) == 2]; o = M(); K = ('#2c0e5c', '#7a30d8', '#dcb0ff')
    bar = lambda a, b, r, col: tube([a, b], r, 4).fix().paint(lambda p, n, cc, i: ramp(col, .5 + .4 * n[2]))
    for a, b in E: o.add(bar(c[a] * .72, c[b] * .72, .062, K)).add(bar(c[a] * .36, c[b] * .36, .04, ('#ffb81e', '#ffe67a', '#ffffff')).mat('Glow'))
    for p in c: o.add(bar(p * .36, p * .72, .03, ('#a050ff', '#e0b0ff', '#ffffff')).mat('Glow')).add(bevel(box(.2, .2, .2), .03).gem(Pal('#3c1480', '#9a4af0', '#ecd0ff'), 3), p * .72).add(octa().xf(s=.085).flat('#fff6c0').mat('Glow'), p * .36)
    R = look((1, 1, 1)).T; o.xf(r=R); o.add(bevel(octa(), .07).gem(Pal('#5a14b0', '#c060ff', '#fff0ff', '#ffffff'), 4, .2).mat('Glow'), (0, 0, 0), None, (.22, .22, .3))
    for t, r in (((68, 0, 20), 1.24), ((-62, 24, 0), 1.24)): o.add(metal(torus(r, .03, 36, 4), GOLD), (0, 0, 0), t)
    for i in range(6): a = i * TAU / 6; o.add(stargem(.11, 4, ('#ffffff', '#ffe04a')).mat('Glow'), rot(68, 0, 20) @ np.array([1.24 * math.cos(a), 1.24 * math.sin(a), 0]))
    return o


@gem('philosophine', base=dict(body=('#a89a80', '#fffaf0'), motifs=['Nature', 'Gold']), look=dict(trans=.3, rough=.05), w=.88)
def philosophine():
    p = Pal('#6a0410', '#e01c2a', '#ff8a4a', '#ffe8b0'); o = bevel(pillow([(0, -.66), (.42, -.34), (.5, .14), (.28, .54), (-.28, .54), (-.5, .14), (-.42, -.34)], .74, .46, .26, twist=False, steps=(0, .02)), .03).gem(p, 4, .24, flash=['#ffc83a', '#ff5a3a'])
    G = lambda m: metal(m, ('#a86410', '#ffc23a', '#fff4b4')); y = 0 # the old figure: circle, triangle, square, circle
    o.add(G(torus(1.1, .05, 40, 5).xf(r=(90, 0, 0))))
    def poly(k, r, w, ph): pts = [(r * math.cos(math.radians(ph + i * 360 / k)), 0, r * math.sin(math.radians(ph + i * 360 / k))) for i in range(k)]; return join(*[tube([a, b], w, 4) for a, b in zip(pts, pts[1:] + pts[:1])], *[ball(w * 1.5, 6, 4, False).xf(loc=a) for a in pts])
    o.add(G(poly(3, 1.08, .042, 90))).add(G(poly(4, .8, .036, 45)))
    o.add(G(torus(.99, .024, 32, 4)), (0, 0, 0), (0, 0, 0))
    for i, (a, c) in enumerate(((90, ('#ffb01e', '#ffe67a')), (210, ('#2fc04a', '#b4ff8a')), (330, ('#1c8ce0', '#a8e8ff')))): q = math.radians(a); o.add(bevel(octa(), .1).gem(Pal(mix(c[0], '#000000', .4), c[0], c[1]), i), (1.1 * math.cos(q), 0, 1.1 * math.sin(q)), None, .17)
    for a in (30, 150, 270): q = math.radians(a); o.add(leaf(.46, .24, .03, .3, ('#1c7a2c', '#8ae04a')), (.99 * math.cos(q), .99 * math.sin(q), 0), rot(z=a + 60)).add(leaf(.38, .2, .03, .3, ('#1c7a2c', '#8ae04a')), (.99 * math.cos(q), .99 * math.sin(q), 0), rot(z=a + 130))
    return o


@gem('seraphium', w=.9, h=.96, base=dict(body=('#b0a4c4', '#ffffff')), look=dict(trans=.25, rough=.08))
def seraphium():
    o = bevel(crystal(.24, 1.75, .6, 6, both=True), .025).gem(Pal('#b89ad8', '#f4ecff', '#ffffff', '#ffffff'), 3, .16, .3, flash=['#ffe0a0', '#d0e8ff']).xf(loc=(0, 0, -.92)); W = ('#ffca6a', '#fffaf0', '#ffffff')
    for s in (-1, 1): # three pairs of wings: up, out and folded down
        for (sp, sw, li, z, y, n) in ((1.14, 32, 44, .24, .1, 5), (1.0, 26, 2, .04, .02, 4), (.88, 30, -46, -.14, -.05, 4)): o.add(feather_wing(n, sp, .06, W, sw, li, .15).mat('Gem'), (s * .14, y, z), None, (s, 1, 1))
        o.add(metal(ball(.09, 8, 5, False), GOLD), (s * .2, .02, .06))
    o.add(torus(.33, .042, 24, 5).flat('#ffe48a').mat('Glow'), (0, 0, 1.02), (-14, 0, 0)); eye = pillow(ol_marquise(10, .11, .2), .5, .5, .3, twist=False)
    o.add(eye.paint(lambda p, n, c, i: mix('#ff7a1a', '#fff0a0', 1 - min(1, abs(p[2]) * 5))).mat('Glow'))
    return o.add(ring_of(octa().xf(s=(.05, .05, .13)).flat('#ffe48a').mat('Glow'), 6, .33, 1.14, 0))


@gem('dark_crystallum', w=.86, h=.98, base=dict(body=('#06060e', '#24224a'), trim=('#3c4c78', '#8ca8dc', '#e8f6ff')), look=dict(trans=.05, rough=.05))
def dark_crystallum():
    p = Pal('#04040c', '#1c1a34', '#5a5a94', '#a8d8ff'); o = M(); hi = lambda m: m.paint(lambda q, n, c, i: mix('#4ab8ff', '#e8faff', .4 + .5 * max(0, n[2])), 'bevel', 'Glow')
    for x, h, w in ((0, 2.35, .25), (-.3, 1.95, .21), (.3, 1.95, .21), (-.56, 1.5, .19), (.56, 1.5, .19), (-.76, 1.02, .15), (.76, 1.02, .15)): # the back rises like a pipe organ
        o.add(hi(bevel(crystal(w, h, .5, 6, int(h * 100), skew=.2), .016).gem(p, int(h * 9 + x * 5), .3, .6)), (x, .34 - .12 * abs(x), 0), rot(x=-5, y=x * 14))
    o.add(hi(bevel(poly_solid([(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)], .5).xf(s=(1.1, .8, .5), loc=(0, -.1, .3)), .025).gem(p, 3, .3))) # seat
    o.add(bevel(box(.86, .62, .1), .03).gem(Pal('#1a4a98', '#4a9cf0', '#c8f0ff', '#ffffff'), 2, .1), (0, -.16, .6))
    for s in (-1, 1): o.add(hi(bevel(crystal(.16, 1.05, .34, 6, 4), .018).gem(p, 7, .3)), (s * .62, -.36, .06), rot(x=4, y=s * 4)); o.add(hi(bevel(box(.17, .7, .13), .02).gem(p, 9, .2)), (s * .56, -.06, .86))
    for x, y, h, l, a in ((-.62, -.62, .5, 26, 225), (.62, -.62, .5, 26, 315), (0, -.78, .34, 24, 270), (-.3, .62, .8, 16, 110), (.34, .62, .7, 18, 70), (-.85, .1, .5, 24, 180), (.85, .1, .5, 24, 0)): q = math.radians(a); k = math.radians(l); o.add(hi(bevel(crystal(.14, h, .26, 5, int(a)), .015).gem(p, a, .3)), (x, y, 0), look((math.sin(k) * math.cos(q), math.sin(k) * math.sin(q), math.cos(k))))
    o.add(bevel(octa(), .07).gem(Pal('#1a5ac0', '#5ac0ff', '#e8faff', '#ffffff'), 4, .2).mat('Glow'), (0, .06, 1.42), None, (.17, .12, .24)); base_ = stone(lathe([(.9, -.14), (1.0, -.02), (.96, .08), (0, .08)], 11), '#0c0a18', '#3a3860', 3).mat('Gem'); return o.add(base_)
