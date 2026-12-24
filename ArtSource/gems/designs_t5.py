"""Tier 5: exotics. Each one is a small scene of its own."""
from gemlib import *
from plinths import *
from registry import gem
from designs_t4 import RAINBOW, petal, ring6


@gem('frostfire', look=dict(trans=.35))
def frostfire():
    ice = Pal('#2a78c8', '#8fd6ff', '#e6faff', '#ffffff'); o = M()
    o.add(flame(1.55, .36, 1, ('#ff3a08', '#ff8a14', '#fff0a0'), 7).mat('Glow'), (0, 0, .1)) # the flame stands in a ring of ice
    for a, h, l, r in ((-90, .82, 14, .3), (-30, 1.35, 8, .27), (30, 1.0, 12, .27), (90, 1.5, 7, .29), (150, 1.05, 12, .27), (210, 1.4, 8, .28)):
        q = math.radians(a); k = math.radians(l); o.add(bevel(crystal(r, h, .42, 5, a), .025).gem(ice, a, .16, .8), (.42 * math.cos(q), .42 * math.sin(q), 0), look((math.sin(k) * math.cos(q), math.sin(k) * math.sin(q), math.cos(k))))
    for a in (0, 120, 240): q = math.radians(a); o.add(flame(.5, .15, a, ('#ff3a08', '#ff8a14', '#ffe070'), 5).mat('Glow'), (.62 * math.cos(q), .62 * math.sin(q), .3))
    return o


@gem('stormglass', look=dict(trans=.45, rough=.05))
def stormglass():
    prof = [(.3, 0), (.62, .04), (.8, .3), (.84, .68), (.7, 1.02), (.34, 1.26), (.26, 1.4), (.26, 1.62), (.36, 1.66), (.36, 1.76), (.26, 1.78)]
    m = lathe(prof, 12).fix().smooth(); m.paint(lambda p, n, c, i: mix(ramp(('#0a2a5c', '#1f5c9c', '#7fc4ec', '#e0f8ff'), .12 + .5 * p[2] / 1.6 + .2 * n[2]), '#ffffff', .3 if n[0] < -.7 else 0))
    for a, s, l in ((-90, 1, (0, 0, 0)), (30, .92, (0, 0, .02)), (150, .92, (0, 0, .02))): # bolts burning on the glass, three ways round
        q = math.radians(a); m.add(bolt(.98, .16, ('#ffc81a', '#fff8b0'), 1.15, .03).mat('Glow'), (.8 * math.cos(q), .8 * math.sin(q), .1), rot(z=a + 90), s)
    for a, r, z in ((0, .3, 1.02), (60, .26, 1.1), (120, .3, 1.0), (180, .27, 1.1), (240, .3, 1.02), (300, .26, 1.1)): # cloud collar
        q = math.radians(a + 20); m.add(ball(r, 8, 5).paint(lambda p, n, c, i: mix('#7d8cb4', '#ffffff', .5 + .5 * n[2])), (.42 * math.cos(q), .42 * math.sin(q), z))
    return m.add(stone(lathe([(.24, 1.74), (.28, 2.0), (.22, 2.06), (0, 2.06)], 9), '#7a4a22', '#e0a868').mat('Metal'))


@gem('tempest_agate', look=dict(trans=.1, rough=.15))
def tempest_agate():
    o = ball(.6, 11, 8); c = ['#4a3a34', '#d8a870', '#7a4a34', '#f6dcae', '#5a4048', '#e0a868', '#8a5a42', '#fbe8c4']
    o.paint(lambda p, n, cc, i: mix(c[min(int((cc[2] / .6 + 1) * 4), 7)], WHITE, .15 * max(n[2], 0)))
    for R, r, z, tilt, col, s in ((1.0, .2, -.1, (16, 12, 0), ('#2f3a66', '#7f92c8', '#f4f8ff'), 1), (.6, .15, .62, (-8, 10, 0), ('#3a4674', '#93a6d8', '#ffffff'), 2.4), (.5, .13, -.66, (6, -10, 0), ('#263056', '#6f82b8', '#e0e8ff'), 4)):
        N = 14; pts = [] # each ring is a lumpy cloud that thins out as it chases its own tail
        for i in range(N): a = i / (N - 1) * TAU * .86 + s; pts.append((R * math.cos(a), R * math.sin(a), .1 * math.sin(a * 2)))
        rr = [r * (.2 + 1.05 * math.sin(math.pi * min(i / (N - 1) + .04, 1) ** .5)) * (1.16 if i % 2 else .9) for i in range(N)]
        o.add(tube(pts, lambda t, rr=rr: rr[int(round(t * 13))], 6, up=(0, 0, 1)).smooth().paint(lambda p, n, cc, i, col=col: ramp(col, .48 + .5 * n[2])), (0, 0, z), tilt)
    for a, z, r in ((-70, .5, .8), (60, .05, .8), (180, .4, .82)): q = math.radians(a); o.add(bolt(.8, .12, ('#ffb81a', '#fff6a0'), 1.1, .02).mat('Glow'), (r * math.cos(q), r * math.sin(q), z - .55), rot(z=a + 90))
    return o


def heart3(w=1.0, h=1.0, th=.6, n=20, table=.62, mid=.0, facets=False):
    ol = ol_heart(n, w, h); return pillow(ol, th, table, .3, twist=facets, steps=(0, .02))


@gem('venomheart', look=dict(trans=.15, rough=.12))
def venomheart():
    m = bevel(heart3(.95, .95, .95, 14, .58), .025, 24).gem(Pal('#28083e', '#6f1c96', '#b85ae0', '#eac0ff'), 5, .14, .5)
    for s in (-1, 1): # glowing veins on both faces
        for pts in (((0, -.72), (-.05, -.3), (.08, .05), (0, .42)), ((.04, -.05), (.26, .1), (.36, .34)), ((-.02, -.25), (-.26, -.08), (-.44, .18), (-.4, .42)), ((-.26, -.08), (-.3, -.3))):
            q = [(x, -s * (.5 - .12 * max(0, abs(x) - .3) / .3 - .34 * max(0, -z - .42)), z) for x, z in pts]; m.add(tube(q, lambda t: .07 * (1 - .55 * t), 3).flat('#b8ff2a').mat('Glow'))
    for x, y, z, r, d in ((-.2, 0, .62, .15, (-.25, 0, 1)), (.12, .06, .5, .19, (.12, 0, 1)), (.4, 0, .7, .1, (.5, 0, 1))): # cut vessels on top
        d = np.array(d) / np.linalg.norm(d); e = np.array([x, y, z]) + d * .38; m.add(tube([(x, y, z), tuple(np.array([x, y, z]) + d * .24), tuple(e)], lambda t, r=r: r * (.9 + .18 * t), 6).fix().soft('#6a1c8e', '#d08af0')).add(ball(r * .85, 7, 4).xf(s=(1, 1, .4)).flat('#a8f01e').mat('Glow'), e, look(d))
    for x, z, r in ((0, -1.18, .1), (-.3, -.92, .07), (.34, -.8, .06)): m.add(lathe([(0, -.9), (.8, -.5), (.9, .1), (.45, .9), (0, 1.9)], 7).fix().smooth().paint(lambda p, n, c, i: mix('#6ac00a', '#f0ff8a', .4 + .4 * n[2])).mat('Glow'), (x, 0, z), None, r)
    return m


@gem('eclipse_pearl', w=.86, h=.82, look=dict(trans=0, rough=.06, emit=1.0))
def eclipse_pearl():
    o = ball(.56, 16, 10).paint(lambda p, n, c, i: ramp(('#020104', '#141020', '#4a3e74', '#b8a8f0'), .16 + .3 * max(n[2], 0) + .55 * max(0, n[2] * .7 - n[0] * .5 - .25) ** 2))
    n = 16 # the corona, a ring of long and short flares
    ol = []
    for i in range(n * 2): a = i * TAU / (2 * n); R = .66 if i % 2 else (1.12 if i % 8 == 0 else (.94 if i % 4 == 0 else .82)); ol.append((R * math.cos(a), R * math.sin(a)))
    inn = [(.5 * math.cos(i * TAU / (2 * n)), .5 * math.sin(i * TAU / (2 * n))) for i in range(2 * n)]
    R = [[(x, 0, z) for x, z in ol], [(x * 1.0, .07, z * 1.0) for x, z in [(a * .62 / max(math.hypot(a, b), .62), b * .62 / max(math.hypot(a, b), .62)) for a, b in ol]], [(x, .05, z) for x, z in inn], [(x, -.05, z) for x, z in inn], [(x, -.07, z) for x, z in [(a * .62 / max(math.hypot(a, b), .62), b * .62 / max(math.hypot(a, b), .62)) for a, b in ol]]]
    o.add(loft(R, closed=True).fix().paint(lambda p, nn, c, i: ramp(('#ffffff', '#fff2b0', '#ffb83a', '#ff7a1c'), (math.hypot(p[0], p[2]) - .56) / .5)).mat('Glow'))
    return o.add(torus(.585, .035, 28, 5).xf(r=(90, 0, 0)).flat('#ffffff').mat('Glow')).add(ball(.12, 8, 5).flat('#ffffff').mat('Glow'), (.42, -.0, .44)).add(stargem(.36, 4, ('#ffffff', '#ffe9a0'), .1).mat('Glow'), (.42, -.0, .44)) # the diamond-ring flash


@gem('moldavite', look=dict(trans=.35, rough=.12))
def moldavite():
    # a splash of sky glass, pitted, still trailing its fall
    P = weld(pebble(30, 17, (.74, .68, .8)), .1); m = inset(P, .1, -.09, pick=lambda i: i % 3 != 0); p = Pal('#0c3208', '#3f8a1e', '#a4d850', '#eaffb0')
    m.gem(p, 4, .2); m.paint(lambda q, n, c, i: mix(p.l, p.h, .3 + .3 * n[2]), 'rim'); m.paint(lambda q, n, c, i: mix(p.d, p.m, .5 + .5 * n[2]), 'cell')
    for a, l, w, b in ((20, .95, .24, .28), (140, .75, .2, .3), (260, .85, .22, .26), (75, .55, .15, .5), (320, .6, .15, .5)):
        q = math.radians(a); m.add(tube([(b * math.cos(q), b * math.sin(q), .45), (b * 1.15 * math.cos(q + .3), b * 1.15 * math.sin(q + .3), .45 + l * .5), (b * .7 * math.cos(q + .8), b * .7 * math.sin(q + .8), .45 + l)], lambda t, w=w: w * (1 - t) + .01, 5, tip1=True).gem(p, a, .2, .6))
    for a, z, s in ((-60, -.42, .15), (50, .1, .12), (170, -.2, .16), (230, .52, .1)): q = math.radians(a); m.add(stone(pebble(9, a % 7), '#4a3a30', '#a88a6c', a % 9), (1.02 * math.cos(q), 1.02 * math.sin(q), z), None, s)
    return m


@gem('sunforged_amber', look=dict(trans=.4, rough=.06))
def sunforged_amber():
    m = bevel(weld(pebble(20, 9, (.8, .74, .86)), .14), .04).gem(Pal('#a83c00', '#ff9a14', '#ffd45a', '#fff4c0'), 6, .16)
    n = 16; dl = [.62, .28, .05, .34, .88, .4, .1, .3, .7, .22, .0, .42, .95, .36, .08, .26] # how far each run of gold has dripped
    prof = [(0, 1.02), (.4, .99), (.7, .8), (.86, .6)]; rings = [[(0, 0, 1.02)]]
    for r, z in prof[1:]: rings.append([(r * math.cos(i * TAU / n), r * .94 * math.sin(i * TAU / n), z) for i in range(n)])
    rings.append([((.93 - .1 * d * d) * math.cos(i * TAU / n), (.93 - .1 * d * d) * .94 * math.sin(i * TAU / n), .5 - d) for i, d in enumerate(dl)])
    rings.append([((.8 - .1 * d * d) * math.cos(i * TAU / n), (.8 - .1 * d * d) * .94 * math.sin(i * TAU / n), .46 - d) for i, d in enumerate(dl)]); rings.append([(.5 * math.cos(i * TAU / n), .5 * math.sin(i * TAU / n), .6) for i in range(n)])
    g = loft(rings).fix().smooth(); m.add(g.paint(lambda p, nn, c, i: ramp(('#b86e08', '#ffc02a', '#fff6b4'), .42 + .45 * nn[2] - .1 * nn[0])).mat('Metal'))
    for i in (0, 4, 8, 12): d = dl[i]; a = i * TAU / n; m.add(ball(.13, 8, 6).xf(s=(1, 1, 1.35)).paint(lambda p, nn, c, i: ramp(('#b86e08', '#ffc02a', '#fff6b4'), .5 + .45 * nn[2])).mat('Metal'), ((.9 - .1 * d * d) * math.cos(a), (.9 - .1 * d * d) * .94 * math.sin(a), .44 - d))
    m.add(lathe([(0, -1), (.75, -.55), (.8, .05), (.35, .8), (0, 1.5)], 8).fix().smooth().paint(lambda p, nn, c, i: ramp(('#b86e08', '#ffc02a', '#fff6b4'), .5 + .45 * nn[2])).mat('Metal'), (.02, 0, -1.02), None, .12)
    return m.add(metal(lathe([(.2, 0), (.12, .16), (0, .34)], 8).smooth(), GOLD), (0, 0, .98))


@gem('permafrost_diamond', w=.86, h=.86)
def permafrost_diamond():
    o = bevel(brilliant(8, 40, 46, .54, .1), .035).gem(Pal('#2f78c0', '#a8dcff', '#ffffff', '#ffffff'), 7, .42, .4, .4, flash=['#5cb4ff', '#ffffff']).xf(s=.56, loc=(0, 0, .1))
    p = Pal('#2f7fd0', '#8cd0ff', '#e8f8ff', '#ffffff'); hx = [(math.cos(math.radians(60 * i + 30)), math.sin(math.radians(60 * i + 30))) for i in range(6)]
    for i in range(6): # a snowflake for a cage: hexagon, six branching arms
        a, b = hx[i], hx[(i + 1) % 6]; o.add(tube([(a[0] * .74, 0, a[1] * .74), (b[0] * .74, 0, b[1] * .74)], .085, 4).gem(p, i, .1)); arm = tube([(0, 0, .7), (0, 0, 1.2)], .09, 4).add(octa().xf(s=(.16, .16, .2)), (0, 0, 1.22))
        for s in (-1, 1): arm.add(tube([(0, 0, .82), (s * .25, 0, 1.08)], lambda t: .075 * (1 - .4 * t), 4))
        o.add(arm.gem(p, i + 9, .1, .2), (0, 0, 0), rot(y=60 * i))
    for a in hx: o.add(octa().xf(s=.16).gem(p, 3, .1), (a[0] * .74, 0, a[1] * .74))
    return o


@gem('thundereye', look=dict(trans=.05, rough=.1))
def thundereye():
    c = ['#3c1c08', '#a85c14', '#f0ac34', '#7a3c0c', '#ffcf5a', '#5a2a0a', '#d88a20', '#8a480e', '#ffc04a', '#4a220a']; V = ('#2a2040', '#7a68a8', '#e4d4ff')
    o = lathe([(0, -.8)] + [(.8 * math.cos(-math.pi / 2 + math.pi * i / 10), .8 * math.sin(-math.pi / 2 + math.pi * i / 10)) for i in range(1, 10)] + [(0, .8)], 14, tags=[f'{i}' for i in range(10)]).fix().smooth()
    o.paint(lambda p, n, cc, i: mix(c[int(o.t[i])], WHITE, .18 * max(n[2], 0))) # tiger's eye silk, in bands
    on = lambda x, z, R: (x, -math.sqrt(max(R * R - x * x - z * z, .0)), z)
    for s in (-1, 1): # an eye on each side: bright iris, bolt for a pupil, heavy lids
        R = rot(z=0 if s < 0 else 180); iris = pillow(ol_ellipse(14, .47, .47), .3, .6, .1, twist=False).paint(lambda p, n, cc, i: ramp(('#fffbd0', '#ffd83a', '#ff8a12', '#a83c08'), math.hypot(p[0], p[2]) / .47)); o.add(iris.mat('Glow'), R @ np.array([0, -.68, 0]), R)
        o.add(slab([(x * .36, z * .5) for x, z in BOLT], .16, .02).flat('#120818'), R @ np.array([0, -.8, 0]), R)
        for t in (1, -1): o.add(metal(tube([on(.84 * math.sin(a), t * .56 * math.cos(a) * (.9 if t < 0 else 1), .92) for a in (math.radians(-86 + 172 * i / 7) for i in range(8))], lambda q: .06 + .07 * math.sin(math.pi * q), 4), V), (0, 0, 0), R)
    for a, s in ((-34, .75), (0, 1.05), (34, .75)): o.add(bolt(.55, .12, ('#ffb81a', '#fff6a0'), 1.1, .02).mat('Glow'), (.7 * math.sin(math.radians(a)), 0, .7 * math.cos(math.radians(a))), rot(y=a), s)
    return o


@gem('worldroot_jade', look=dict(trans=.2, rough=.14))
def worldroot_jade():
    o = ball(.6, 14, 9).paint(lambda p, n, c, i: ramp(('#157a4a', '#4fd08a', '#dcffe6'), .42 + .48 * n[2]))
    br = lambda m: m.fix().paint(lambda p, n, c, i: ramp(('#3a2010', '#8a5a2c', '#d8a868'), .4 + .45 * n[2])).mat('Stone')
    for k in range(6): # roots climb from below, wrap the stone and meet in a crown
        a0 = k * TAU / 6; tw = .9 + .3 * (k % 2); pts = []; L = 6; top = (.8, .35, 1.2, .55, .95, .3, 1.05)[k]
        for i in range(L): t = i / (L - 1); th = -math.pi / 2 + .12 + (top + math.pi / 2 - .1) * t; a = a0 + tw * t; R = .66 + .05 * math.sin(t * 9 + k); pts.append((R * math.cos(th) * math.cos(a), R * math.cos(th) * math.sin(a), R * math.sin(th)))
        o.add(br(tube(pts, lambda t: .15 * (1 - .72 * t), 4)))
        if k % 2 == 0: e = np.array(pts[-1]); o.add(leaf(.42, .26, .02, .3), e, rot(z=math.degrees(a0 + tw)) @ rot(y=-10)).add(leaf(.32, .2, .02, .3), e, rot(z=math.degrees(a0 + tw) + 70))
    for k in range(4): a = k * TAU / 4; o.add(br(tube([(.12 * math.cos(a), .12 * math.sin(a), -.55), (.3 * math.cos(a), .3 * math.sin(a), -.84), (.5 * math.cos(a + .3), .5 * math.sin(a + .3), -.98)], lambda t: .11 * (1 - .75 * t), 4)))
    return o


@gem('abyssal_onyx', look=dict(trans=.05, rough=.05, glow=.3))
def abyssal_onyx():
    # a black dome that drifts like a jellyfish, lit from within
    n = 14; rim = lambda r, z, k: [(r * (1 + k * (-1) ** i) * math.cos(i * TAU / n), r * (1 + k * (-1) ** i) * math.sin(i * TAU / n), z + k * .5 * (-1) ** i) for i in range(n)]
    bell = loft([[(0, 0, .3)], rim(.5, .18, 0), rim(.84, -.04, .06), rim(.88, .06, .06), rim(.86, .28, .02), rim(.68, .58, 0), rim(.38, .8, 0), [(0, 0, .88)]]).fix().smooth()
    o = bell.paint(lambda p, nn, c, i: mix('#3adcf0', '#0a1c38', min(1, max(0, (p[2] - .02) / .12))) if p[2] < .14 else ramp(('#02040c', '#0b1a34', '#2a5c94', '#9ce0ff'), .14 + .5 * max(nn[2], 0) ** 2))
    for ring, r, z, s, h in ((7, .87, .26, .07, 0), (7, .7, .56, .06, .5), (5, .42, .78, .05, 0)):
        for i in range(ring): a = (i + h) * TAU / ring; o.add(dot(s, '#6af4ff' if i % 3 else '#d8a8ff'), (r * math.cos(a), r * math.sin(a), z))
    for i in range(7): # trailing lines with a light at each end
        a = i * TAU / 7; L = (1.0, .74, 1.14, .84, 1.06, .7, .92)[i]; pts = [(.62 * math.cos(a) * (1 - .2 * t) + .1 * math.sin(t * 6 + i), .62 * math.sin(a) * (1 - .2 * t) + .1 * math.cos(t * 5 + i), .06 - L * t) for t in (0, .3, .65, 1)]
        o.add(tube(pts, lambda t: .085 * (1 - .55 * t), 4).paint(lambda p, nn, c, j: ramp(('#123a68', '#2090c8', '#7af4ff'), -p[2]))).add(dot(.09, '#a0fff6'), pts[-1])
    return o.add(bead(.26, ('#2090d0', '#7af0ff', '#ffffff'), 8, 5).mat('Glow'), (0, 0, -.08))


@gem('prism', w=.88, h=.7, look=dict(trans=.55, rough=.03))
def prism():
    tri = [(0, .86), (-.86, -.62), (.86, -.62)]; p = Pal('#7ab0d8', '#d4eeff', '#ffffff', '#ffffff')
    o = bevel(slab([(x * .8, z * .8) for x, z in tri], .62, 0), .045, 30).gem(p, 4, .16, .5, .3); o.t = ['x'] * len(o.f)
    for k, c in enumerate(RAINBOW[:6]): # the spectrum fans out to one side
        a0, a1 = math.radians(16 - 11 * k), math.radians(16 - 11 * (k + 1)); s = (.2, -.02 - .02 * k); R = 1.05 + .06 * (k % 2)
        o.add(slab([(s[0], s[1] + .04), (s[0], s[1] - .04), (R * math.cos(a1) + .12, R * math.sin(a1)), (R * math.cos(a0) + .12, R * math.sin(a0))], .16, 0).flat(c).mat('Glow'))
    return o.add(tube([(-1.12, 0, -.32), (-.24, 0, .02)], .055, 5).flat('#ffffff').mat('Glow')).add(stargem(.2, 4).mat('Glow'), (-.42, -.0, -.05))


@gem('magma_core', look=dict(trans=0, rough=.3))
def magma_core():
    P = weld(pebble(24, 8), .16); o = ico(1).xf(s=.86).paint(lambda p, n, c, i: ramp(('#f03a04', '#ff8a14', '#ffe04a'), .5 + .5 * math.sin(p[0] * 5 + p[2] * 4) * math.cos(p[1] * 5))).mat('Glow'); r = random.Random(2)
    for i, f in enumerate(P.f): # crust plates, pushed apart by what is inside
        c, n = P.centre(i), P.normal(i); q = 1 - .14 / np.mean([np.linalg.norm(P.v[k] - c) for k in f]); lift = r.uniform(.0, .12) + (.16 if i in (3, 11, 17) else 0); top = [c + (P.v[k] - c) * q for k in f]
        m = loft([[p * .78 + n * lift * .5 for p in top], [p * .97 + n * lift for p in top], [c * 1.03 + (p - c) * .8 + n * lift for p in top]], tags=[None, 'bevel']).fix()
        o.add(m.paint(lambda p, nn, cc, j, m=m: '#b88468' if m.t[j] == 'bevel' else mix('#ff7a14', ramp(('#2a1814', '#54362c', '#94695a'), .5 + .45 * nn[2]), min(1, max(0, (np.linalg.norm(p) - .84) / .14)))).mat('Stone'))
    return o


@gem('glacier_heart', look=dict(trans=.35, rough=.1))
def glacier_heart():
    # an iceberg shaped like a heart: snow on its shoulders, the point deep under the water
    m = pillow(ol_heart(14, .95, 1.0), .95, .5, .28, twist=True, steps=(0, .05)); r = random.Random(4); m.v = [p * np.array([1, r.uniform(.86, 1.14), 1]) for p in m.v]
    m = bevel(m, .02, 14); m.gem(Pal('#0a4a98', '#38a8e8', '#b4f0ff', '#f4ffff'), 5, .26, .8); js = [r.random() for _ in m.f]; keep = [c[0] for c in m.c]
    m.paint(lambda p, n, c, i: mix('#c8ecff', '#ffffff', .5 + .5 * n[2]) if (c[2] > .5 + .16 * js[i] and n[2] > .02) else keep[i])
    n = 15; w = [1.1 + .08 * math.sin(5 * i * TAU / n) + .05 * math.sin(3 * i * TAU / n) for i in range(n)]; ring = lambda k, z: [(k * q * math.cos(i * TAU / n), .82 * k * q * math.sin(i * TAU / n), z) for i, q in enumerate(w)]
    sea = loft([ring(.9, -.42), ring(1.0, -.34), ring(.93, -.29), ring(.86, -.31), [(0, 0, -.31)]], tags=[None, 'foam', 'foam', 'top']).fix(); m.add(sea.paint(lambda p, nn, c, i: '#f4ffff' if sea.t[i] == 'foam' else (ramp(('#5ad8f0', '#1a98d8'), math.hypot(p[0], p[1])) if sea.t[i] == 'top' else '#0f62b0')))
    for a, s in ((-52, .2), (200, .17), (70, .16), (130, .12)): q = math.radians(a); m.add(weld(pebble(9, a % 5, (1, .8, .8)), .2).gem(Pal('#4aa8e8', '#c4f0ff', '#ffffff'), 2), (.86 * math.cos(q), .7 * math.sin(q), -.26), None, s)
    return m


@gem('lightning_quartz', h=.8, w=.86, look=dict(trans=.1, rough=.25, glow=.3))
def lightning_quartz():
    # a fulgurite: sand fused into the shape of the strike, still sparking at the tips
    o = M(); r = random.Random(21); C = ('#a8641c', '#ffd260', '#fffbe0')
    def br(p, d, w, n, dep, step):
        pts = [np.array(p, float)]; d = np.array(d, float); d /= np.linalg.norm(d); side = np.cross(d, (r.uniform(-1, 1), r.uniform(-1, 1), .3)); side /= np.linalg.norm(side)
        for i in range(n): pts.append(pts[-1] + (d + side * (.62 if i % 2 else -.62)) * step) # a zigzag, like the bolt that made it
        o.add(tube(pts, lambda t: w * (1 - .7 * t), 5, tip1=True).fix().paint(lambda a, nn, c, i: ramp(C, .36 + .34 * nn[2] + .16 * a[2])))
        if dep:
            for k in range(1, n): a = k * 2.3 + dep * 1.7 + p[2] * 3; br(pts[k], (math.cos(a), math.sin(a), .75), w * (1 - .7 * k / n) * .8, 3 if dep == 2 else 2, dep - 1, step * .78)
        else: o.add(octa().xf(s=(.09, .09, .15)).flat('#ffffff').mat('Glow'), pts[-1])
    br((0, 0, -.05), (0, 0, 1), .27, 4, 2, .4)
    return o.add(cluster([(a, 58, .62, .15, .08) for a in range(20, 380, 60)], 4, 5).gem(Pal('#8a5a1a', '#e8bc5c', '#fff2c0'), 3))


@gem('nightshade_opal', w=.8, look=dict(trans=.2, rough=.15))
def nightshade_opal():
    o = M(); C = ('#2c0a5c', '#8a2ad0', '#dca0ff')
    o.add(ring_of(petal(1.0, .62, .08, .42, C).xf(r=(0, -8, 0)), 5, .12, 0, 18)); o.add(ring_of(leaf(.95, .4, .03, .3, ('#1c4a14', '#7ac02a')).xf(r=(0, 26, 0)), 5, .06, -.12, 54))
    fire = ['#ff7a9a', '#ffd070', '#8af0b0', '#7ad4ff', '#d49aff']; P = bevel(weld(pebble(16, 5), .3), .05); r = random.Random(2); pk = [r.choice(fire) if r.random() < .6 else '#f4ecff' for _ in P.f]
    o.add(P.paint(lambda p, n, c, i: '#ffffff' if P.t[i] == 'bevel' else mix(pk[i], WHITE, .25 + .25 * n[2])), (0, 0, .46), None, .32)
    for i in range(5): a = math.radians(i * 72 + 54); o.add(tube([(.2 * math.cos(a), .2 * math.sin(a), .1), (.36 * math.cos(a), .36 * math.sin(a), .5), (.3 * math.cos(a), .3 * math.sin(a), .84)], .036, 3).flat('#b8e02a')).add(ico(0).xf(s=.095).smooth().paint(lambda p, n, c, k: mix('#ffb01a', '#fff6a0', .5 + .5 * n[2])), (.3 * math.cos(a), .3 * math.sin(a), .88))
    for a, z in ((0, -.2), (144, -.28), (250, -.24)): q = math.radians(a); o.add(bead(.13, ('#14061e', '#3a1a5c', '#b080e8'), 6, 4), (.52 * math.cos(q), .52 * math.sin(q), z)) # the berries
    return o


@gem('coral_crown', look=dict(trans=.2, rough=.2))
def coral_crown():
    p = Pal('#0a6a8c', '#1cc0c8', '#a0fff0', '#ffffff'); o = cluster([(0, 0, .72, .34, 0), (30, 30, .66, .24, .2), (110, 34, .6, .24, .2), (190, 30, .66, .24, .2), (275, 34, .6, .25, .2)], 5, 6).gem(p, 3, .2, .7); r = random.Random(4)
    def grow(b, d, w, n, dep, col):
        d = np.array(d, float); d /= np.linalg.norm(d); pts = [np.array(b, float)]
        for i in range(n): d = d * .8 + np.array([0, 0, .32]) + np.array([r.uniform(-.2, .2), r.uniform(-.2, .2), 0]); d /= np.linalg.norm(d); pts.append(pts[-1] + d * .22)
        o.add(tube(pts, lambda t: w * (1 - .35 * t), 4).fix().smooth().paint(lambda q, nn, c, i: ramp(col, .25 + .5 * q[2] / 1.4 + .2 * nn[2]))).add(dot(w * .95, col[2], 'Gem'), pts[-1])
        if dep: 
            for s in (-1, 1): a = math.atan2(d[1], d[0]) + s * 1.1; grow(pts[1 if s < 0 else 2], (math.cos(a) * .8, math.sin(a) * .8, .5), w * .72, 2, dep - 1, col)
    R, Y = ('#c02a4e', '#ff6a7a', '#ffd8c8'), ('#d8681c', '#ffa04a', '#ffe8b0')
    for i in range(5): a = i * TAU / 5 + .3; grow((.36 * math.cos(a), .36 * math.sin(a), .34), (math.cos(a) * .7, math.sin(a) * .7, .8), .1, 3, 1, R if i % 2 == 0 else Y)
    return o


@gem('desert_rose', look=dict(trans=.05, rough=.3), w=.8)
def desert_rose():
    o = M(); ga = 2.39996; C = [('#7a3018', '#e08a50', '#fff0d0'), ('#8a3a1c', '#eea060', '#fff6e0'), ('#6a2a18', '#d07848', '#ffe4c0')]
    for i in range(12): # crossed blades of sand crystal: small and upright inside, broad and flat outside; pale rims, burnt hearts
        t = (i + .5) / 12; a = i * ga; tilt = 8 + 62 * t; s = .4 + .36 * math.sin(math.pi * min(t * .8 + .12, 1)); d = .08 + .5 * t
        m = pillow([(x * s, z * s * .92) for x, z in ol_lobes(8, 4, .04, 1, 22)], .15, .8, .45, twist=False); m.paint(lambda p, n, c, k, m=m, i=i, s=s: ramp(C[i % 3], (.0 if m.t[k] == 'table' else .12) + .78 * (math.hypot(p[0], p[2]) / s) ** 1.6 + .12 * n[2]))
        o.add(m, (d * math.cos(a), d * math.sin(a), .4 * (1 - t) + .3 * s), rot(z=math.degrees(a) + 90) @ rot(x=-tilt))
    return o


@gem('phantom_quartz', h=.8, look=dict(trans=.4, rough=.05, glow=.25))
def phantom_quartz():
    out = crystal(.62, 2.2, .82, 6); o = frame(out, .045, 4).gem(Pal('#a8a0c8', '#e8e4ff', '#ffffff', '#ffffff'), 3, .06, .2)
    for v in out.v: o.add(octa().xf(s=.075).flat('#ffffff'), v)
    a = bevel(crystal(.34, 1.5, .56, 6), .03).gem(Pal('#3c2c78', '#8a78d8', '#d8ccff', '#ffffff'), 5, .16, .9); o.add(a, (0, 0, .06)) # a smaller, older crystal inside the outline
    g = Pal('#8a80b8', '#d4ccf4', '#ffffff'); mid = crystal(.48, 1.86, .68, 6); lo = [i for i in range(len(mid.f)) if mid.centre(i)[2] > 1.2]
    o.add(frame(mid, .02, 3).flat('#b8a8f0')); return o


@gem('star_garnet', look=dict(trans=.2, rough=.06))
def star_garnet():
    o = bevel(dodeca(), .055).xf(s=.68).gem(Pal('#2e0008', '#b01428', '#ff5a58', '#ffd8d0'), 5, .22)
    def star(k, R, rr, r0, y): # a steel star with a hole for the stone, thick in the middle, sharp at the tips
        ol = [((R if i % 2 == 0 else rr) * math.cos(i * math.pi / k + math.pi / 2), (R if i % 2 == 0 else rr) * math.sin(i * math.pi / k + math.pi / 2)) for i in range(2 * k)]; inn = [(r0 * math.cos(i * math.pi / k + math.pi / 2), r0 * math.sin(i * math.pi / k + math.pi / 2)) for i in range(2 * k)]
        f = lambda sg: [(x, sg * (.015 if i % 2 == 0 else y * .7), z) for i, (x, z) in enumerate(ol)]
        return metal(loft([f(-1), f(1), [(x, y, z) for x, z in inn], [(x, -y, z) for x, z in inn]], closed=True), STEEL)
    o.add(star(6, 1.3, .84, .62, .17)).add(star(4, 1.12, .74, .62, .11), (0, 0, 0), rot(z=45) @ rot(x=90))
    for k in range(6): a = k * math.pi / 3; o.add(metal(ball(.085, 6, 4, False), GOLD), (.76 * math.cos(a), -.15, .76 * math.sin(a))).add(metal(ball(.085, 6, 4, False), GOLD), (.76 * math.cos(a), .15, .76 * math.sin(a)))
    return o