"""Cuts and ornaments to put gems together from. A cut makes the stone, about 1 across from the middle; an ornament adds to it.
Both get the two palettes of their gem (p, q) and a seed, so that no two come out the same."""
from gemlib import *
from plinths import EL, GOLD, SILVER, BRONZE, IRON, STEEL, metal, stone
from designs_t4 import petal
import colorsys


def tones(c):
    """A palette from one colour: deep and a little richer below, pale above."""
    c = hexc(c); h, s, v = colorsys.rgb_to_hsv(*c)
    deep = hexc('#000000') + np.array(colorsys.hsv_to_rgb((h + (.03 if .1 < h < .6 else -.02)) % 1, min(1, s * 1.25 + .06 * (s > .04)), max(.07, v * .42)))
    light = np.array(colorsys.hsv_to_rgb((h - (.02 if .1 < h < .6 else -.02)) % 1, s * .5, min(1, v * .55 + .5)))
    return Pal(deep, c, light, mix(light, WHITE, .75))


def rnd(seed): return random.Random(seed)
def on(a, r=1.0, z=0.0): q = math.radians(a); return (r * math.cos(q), r * math.sin(q), z)


# ---------------------------------------------------------------- cuts: (number, p, q, seed) -> mesh

def brill(k, p, q, s): return bevel(brilliant(k or 8, 40, 46, .54, .1), .032).gem(p, s, .26, flash=[q.l, p.h])
def step(k, p, q, s):
    return bevel(stepcut(ngon_sides(k or 4, 1, 90 / (k or 4)), [(.5, .62), (.2, .46), (0, .14), (0, -.14), (.24, -.5), (.62, -.8)]), .035).gem(p, s, .2, flash=[q.m])
def bary(k, p, q, s): return bevel(stepcut(rect_sides(.5, .5, .16), [(.24, 1.1), (0, .8), (0, -.8), (.24, -1.1)]), .035).gem(p, s, .14).xf(r=(0, 10, 30))
def kite(k, p, q, s): return bevel(pillow(ol_marquise(10, .6, 1.08), .84, .44, .22), .028).gem(p, s, .28, flash=[q.l])
def drop(k, p, q, s): return bevel(pillow(ol_pear(12, .74, 1.0, 1.0), .9, .5, .3), .03).gem(p, s, .22)
def heart(k, p, q, s): return bevel(pillow(ol_heart(16, .95, .92), .78, .56, .3, twist=False, steps=(0, .02)), .026, 20).gem(p, s, .16)
def tri(k, p, q, s): return bevel(pillow(ol_trillion(12, .15), .9, .46, .3), .03).gem(p, s, .2, flash=[q.m])
def star(k, p, q, s): return bevel(pillow(ol_star(k or 5, 1.08, .6), .8, .34, .2, twist=False), .028).gem(p, s, .2, flash=[q.l])
def lobe(k, p, q, s): return bevel(pillow(ol_lobes((k or 5) * 4, k or 5, .16, .9), .8, .5, .3, twist=False), .02, 16).gem(p, s, .16, flash=[q.m, q.l])
def squ(k, p, q, s): return bevel(pillow(ol_super(16, .86, .86, 3.4, .1), .9, .56, .34), .03).gem(p, s, .2, flash=[q.m])
def pillow_(k, p, q, s): return bevel(pillow(ol_ellipse(12, 1.0, .82, .26), .86, .52, .32), .03).gem(p, s, .2, flash=[q.m, q.l])
def peb(k, p, q, s): return bevel(weld(pebble(k or 18, s % 40 + 3, (.94, .88, .92)), .15), .05).gem(p, s, .28, flash=[q.m] if k and k > 13 else None)
def pebrim(k, p, q, s): # dark or pale seams between rounded cells
    m = inset(weld(pebble(k or 18, s % 30 + 4, (.95, .9, .86)), .1), .07, -.03).fix(); r = rnd(s); js = [r.random() for _ in m.f]
    return m.paint(lambda x, n, c, i: mix(q.d, q.m, .4 + .4 * n[2]) if m.t[i] == 'rim' else ramp([p.d, p.m, p.l], .42 + .34 * n[2] + .3 * (js[i] - .5)))
def cryst(k, p, q, s):
    o = bevel(crystal(.5, 1.75, .72, 6, None), .035).gem(p, s, .22)
    for i in range(3 + s % 2): a = s * 40 % 360 + i * (360 / (3 + s % 2)); z = .36 + .14 * ((i * 7 + s) % 3); o.add(bevel(crystal(.42, 1.7, .8, 6), .045).gem(p, s + i, .2), on(a, .46), look((*on(a, .45)[:2], 1)), z)
    return o
def cryst2(k, p, q, s): return bevel(crystal(.62, 2.0, .7, 6, both=True), .035).gem(p, s, .28, .3, .3, flash=[q.l, WHITE]).xf(r=(0, 12, 0))
def hexup(k, p, q, s): return bevel(brilliant(6, 38, 46, .5, .3, twin=True), .03).xf(r=(90, 0, 0)).gem(p, s, .28, .3, .3, flash=[q.m, q.l])
def dode(k, p, q, s): return bevel(dodeca(), .045).xf(r=(0, 0, s * 13 % 60)).gem(p, s, .24, flash=[q.m])
def octa_(k, p, q, s): return bevel(octa().xf(s=(.95, .95, 1.2)), .04).gem(p, s, .24, flash=[q.l]).xf(r=(0, 0, 20))
def cross(k, p, q, s):
    o = M()
    for t in ((0, 0, 0), (0, 90, 0), (90, 0, 0)): o.add(bevel(stepcut(ngon_sides(6, .3), [(.1, .95), (0, .8), (0, -.8), (.1, -.95)]), .03).gem(p, s, .22), (0, 0, 0), t)
    return o.xf(r=(18, 28, 0)).add(bevel(dodeca().xf(s=.5), .04).gem(q, s, .2))
def clus(k, p, q, s):
    r = rnd(s); k = k or 5; o = M()
    for i in range(k): a = i * 360 / k + r.uniform(-12, 12); l = r.uniform(18, 34); o.add(bevel(crystal(.24 + .1 * (i % 2), r.uniform(.95, 1.45), .42, 6, s + i), .026).gem(p if i % 3 else q, s + i, .16, .7), on(a, .26), look((math.sin(math.radians(l)) * math.cos(math.radians(a)), math.sin(math.radians(l)) * math.sin(math.radians(a)), math.cos(math.radians(l)))))
    return o.add(bevel(crystal(.36, 1.75, .6, 6, s), .03).gem(p, s, .18, .7))
def ball_(k, p, q, s): # a pearl: soft sheen, a colour that slides across it
    o = ball(.86, 14, 9).paint(lambda x, n, c, i: mix(ramp([p.d, p.m, p.l], .5 + .42 * n[2]), q.l, .5 * max(0, n[0] * .7 - n[1] * .5) ** 2))
    return o.add(ball(.15, 8, 4).xf(s=(1.5, .6, .8), r=(20, -20, 0)).flat(mix(p.h, WHITE, .7)), (-.36, -.6, .46))
def ballband(k, p, q, s):
    k = 11; c = [p.d, p.m, q.m, p.l, q.l, p.m]
    o = lathe([(0, -.86)] + [(.86 * math.cos(-math.pi / 2 + math.pi * i / k), .86 * math.sin(-math.pi / 2 + math.pi * i / k)) for i in range(1, k)] + [(0, .86)], 16, tags=[str(i) for i in range(k)]).fix().smooth()
    return o.paint(lambda x, n, cc, i: mix(c[(int(o.t[i]) * 5 + s) % 6], WHITE, .16 * max(n[2], 0) + .1 * max(0, -n[0]))).xf(r=(24, 26, 0))
def dome(k, p, q, s):
    o = lathe([(0, -.3), (.86, -.24), (.98, -.02), (.9, .34), (.66, .66), (.34, .84), (0, .9)], 16).fix().smooth(); o.paint(lambda x, n, c, i: mix(ramp([p.d, p.m, p.l], .4 + .46 * n[2]), q.m, .35 * max(0, n[0])))
    return o.add(ball(.14, 8, 4).xf(s=(1.7, .7, .5), r=(24, -18, 0)).flat(mix(p.h, WHITE, .6)), (-.36, -.42, .66)).xf(r=(14, 0, 0))
def domeband(k, p, q, s): # an eye: silk bands and one bright line
    o = dome(k, p, q, s)
    for x, w, c in ((-.5, .07, q.m), (-.24, .05, p.d), (0, .12, q.h), (.24, .05, p.d), (.5, .07, q.m)):
        z = lambda t: (x * .9, .92 * math.sin(t) * math.sqrt(max(0, 1 - x * x)), .12 + .8 * math.cos(t) * math.sqrt(max(0, 1 - x * x)))
        o.add(tube([z(t) for t in (-1.25, -.8, -.4, 0, .4, .8, 1.25)], lambda t, w=w: w * math.sin(math.pi * min(max(t, .08), .92)), 5).flat(c).mat('Glow' if x == 0 else 'Gem'), (0, 0, 0), (14, 0, 0))
    return o
def blade(k, p, q, s):
    o = M()
    for x, h, t, y in ((0, 2.1, 6, 0), (-.34, 1.5, 16, .1), (.36, 1.25, -14, -.08)): o.add(bevel(slab([(-.24, 0), (.24, 0), (.27, h * .82), (.02, h), (-.25, h * .7)], .22, .05), .015).gem(p if x <= 0 else q, s, .1, .6), (x, y, 0), (0, t * .6, 0))
    return o
def branch(k, p, q, s):
    o = M(); r = rnd(s)
    def grow(at, d, l, w, n):
        e = at + d * l; o.add(tube([tuple(at), tuple((at + e) / 2 + np.array([r.uniform(-.06, .06), r.uniform(-.06, .06), 0])), tuple(e)], lambda t: w * (1 - .3 * t), 6).fix().smooth().paint(lambda x, nn, c, i: ramp([p.d, p.m, p.l], .3 + .3 * x[2] + .3 * nn[2]))); o.add(ball(w * .95, 7, 4).flat(q.l if n == 0 else p.m), tuple(e))
        if n: 
            for _ in range(2 + (n > 1)): v = d + np.array([r.uniform(-.9, .9), r.uniform(-.9, .9), .35]); grow(e, v / np.linalg.norm(v), l * .74, w * .74, n - 1)
    grow(np.array([0, 0, 0.]), np.array([0, 0, 1.]), .52, .17, 2); return o
def cubes(k, p, q, s): # bismuth's staircases
    o = M(); C = [p, q, tones('#ffd05a'), tones('#ff7ab0')]; r = rnd(s)
    def stair(at, w, n, c, t):
        for i in range(n): o.add(bevel(box(w * (1 - i / n * .8), w * (1 - i / n * .8), w * .2), .02 * w).gem(C[(c + i) % 4], s + i, .1, .2), (at[0], at[1], at[2] + i * w * .19), (0, 0, t))
    stair((0, 0, -.7), 1.15, 6, 0, 8); stair((.5, .1, -.56), .7, 5, 1, 30); stair((-.46, -.3, -.5), .62, 4, 2, 60); stair((-.1, .5, -.6), .66, 5, 3, 20)
    return o
def plates(k, p, q, s):
    o = M()
    for i in range(6): a = i * 34 + s * 9; o.add(slab(ol_super(8, .95 - .07 * abs(i - 2), .74 - .05 * i, 2.6, .39), .11, .03).gem(p if i % 2 == 0 else q, s + i, .1, .4), (0, 0, .08 * math.sin(i * 2)), rot(z=a) @ rot(x=6 * (i - 3)))
    return o
def rose(k, p, q, s):
    o = M(); c = (p.d, p.m, p.l)
    for n, l, w, cup, z, a0 in ((6, 1.05, .8, .5, 0, 0), (6, .85, .66, .85, .1, 30), (4, .62, .5, 1.2, .2, 10)):
        for i in range(n): o.add(petal(l, w, .06, cup, tuple(mix(x, x, 0) for x in c)), (0, 0, z), (0, 0, a0 + i * 360 / n))
    return o.add(bevel(brilliant(6, 44, 46, .5, .1), .05).gem(q, s, .2).mat('Glow'), (0, 0, .5), None, .24)
def shell(k, p, q, s): # a spiral that opens towards the front
    N = 30; pts = []; w = []
    for i in range(N): t = i / (N - 1); a = t * TAU * 2.1; R = .1 + .62 * t ** 1.3; pts.append((R * math.cos(a), -.35 * t + .2, R * math.sin(a))); w.append(.09 + .34 * t ** 1.4)
    o = tube(pts, lambda t: w[int(round(t * (N - 1)))], 7, tip0=True, up=(0, 1, 0)).fix(); r = max(1, len(o.f) // 7)
    o.paint(lambda x, n, c, i: mix(ramp([p.d, p.m, p.l], .5 + .4 * n[2]), q.m, .75 if (i // 7) % 3 == 0 else 0)); e = pts[-1]
    return o.add(ball(.3, 10, 6).paint(lambda x, n, c, i: ramp([q.m, q.l, WHITE], .5 + .5 * n[2])).mat('Glow'), (e[0], e[1] - .02, e[2] + .06))
def geode(k, p, q, s):
    h = lathe([(0, -.95), (.5, -.84), (.88, -.42), (.98, 0), (.86, .04), (.72, -.2), (.3, -.48), (0, -.5)], 11).fix(); o = stone(h, '#5b5663', '#b0a8b4', s)
    for i in range(7): a = i * 137; d = .52 * math.sqrt(i / 7); L = .95 - .5 * d; o.add(bevel(crystal(.2, L, .3, 6, s + i), .03).gem(p if i % 3 else q, s + i, .14, .7), on(a, d, -.5 + .2 * d), look((*on(a, d * .9)[:2], 1)))
    return o
def scales(k, p, q, s): # an egg in overlapping plates
    o = lathe([(0, -.95), (.5, -.72), (.7, -.2), (.6, .4), (.3, .84), (0, 1)], 10).fix().smooth().flat(q.m).mat('Glow')
    for j, (z, r, n) in enumerate(((-.62, .6, 8), (-.26, .74, 9), (.1, .72, 9), (.44, .57, 7), (.74, .36, 5))):
        for i in range(n): a = (i + .5 * (j % 2)) * 360 / n; t = -38 + 22 * j; o.add(slab([(-.24, .16), (-.2, -.12), (0, -.3), (.2, -.12), (.24, .16), (0, .26)], .1, .03 if j > 0 else 0).gem(p, s + i + j * 9, .16, .5), on(a, r, z), rot(z=a + 90) @ rot(x=-t * .5), .92)
    return o
def hourglass(k, p, q, s):
    g = bevel(lathe([(.62, -.92), (.66, -.8), (.52, -.4), (.12, 0), (.52, .4), (.66, .8), (.62, .92)], 8), .03).gem(p, s, .16, .2); o = g
    o.add(lathe([(.56, -.84), (.42, -.5), (0, -.3)], 8).fix().flat(q.m).mat('Glow'), (0, 0, 0), None, 1.1)
    for z in (-1, 1): o.add(metal(lathe([(.78, -.07), (.84, 0), (.78, .07)], 8, tags=['bevel', 'bevel']), GOLD), (0, 0, z))
    for i in range(4): o.add(metal(tube([on(i * 90 + 45, .74, -1), on(i * 90 + 45, .74, 1)], .05, 5), GOLD))
    return o
def split(k, p, q, s): # two halves with light between them
    P = bevel(weld(pebble(16, s % 20 + 5, (.92, .86, .98)), .12), .03); o = M()
    for d in (-1, 1): o.add(cut_half(P, (-d, 0, .25 * d)).gem(p if d < 0 or np.allclose(q.m, p.m) else mixpal(p, q, .5), s, .24), (d * .13, 0, 0), (0, d * 4, 0))
    return o.add(slab(ol_super(10, .8, .84, 2.2), .1, 0).flat(q.l).mat('Glow'), (0, 0, 0), rot(y=14) @ rot(z=90))
def mixpal(a, b, t): return Pal(mix(a.d, b.d, t), mix(a.m, b.m, t), mix(a.l, b.l, t), a.h)
def henge(k, p, q, s):
    o = M(); r = rnd(s)
    for i in range(5): a = i * 72 + 18; o.add(stone(bevel(box(.3, .24, 1.2 + .16 * (i % 2)), .04), p.d, p.l, s + i), on(a, .68, .6), rot(z=a) @ rot(y=r.uniform(-4, 4)))
    for i in (0, 2): a = i * 72 + 54; o.add(stone(bevel(box(.26, .98, .2), .04), p.d, p.l, s + 9 + i), on(a, .56, 1.34), rot(z=a))
    return o.add(bevel(brilliant(6, 42, 46, .5, .1), .04).gem(q if not np.allclose(q.m, p.m) else tones('#ffe9a0'), s, .2).mat('Glow'), (0, 0, .62), None, .36)
def frame_(k, p, q, s): return frame(weld(brilliant(6, 44, 50, .5, .14, star=False), .06), .045, 4, 6, .1).gem(p, s, .1).add(bevel(crystal(.4, 1.2, .42, 6, both=True), .04).gem(q, s, .2).mat('Glow'), (0, 0, -.5 + .0), None, .8)
def torus_(k, p, q, s): return torus(.74, .27, 22, 9).fix().smooth().xf(r=(90, 0, 0)).paint(lambda x, n, c, i: ramp([p.d, p.m, p.l], .35 + .4 * n[2])).add(torus(.47, .05, 22, 5).xf(r=(90, 0, 0)).flat(q.l).mat('Glow')).add(ball(.3, 10, 6).flat('#050308')).add(torus(1.02, .035, 26, 4).xf(r=(70, 20, 0)).flat(q.m).mat('Glow'))
def ring3(k, p, q, s):
    o = bevel(brilliant(8, 42, 46, .5, .1), .05).gem(p, s, .24, flash=[q.m]).xf(s=.5)
    for R, t in ((.72, (80, 0, 0)), (.88, (60, 50, 0)), (1.02, (100, -46, 0))): o.add(metal(torus(R, .06, 18, 5), GOLD if R != .88 else SILVER), (0, 0, 0), t)
    return o
def gyro(k, p, q, s):
    o = bevel(ico(1), .04).gem(p, s, .3, flash=[q.m, WHITE]).xf(s=.52)
    for R, t, c in ((.78, (90, 0, 0), GOLD), (.94, (18, 24, 0), GOLD)): o.add(metal(torus(R, .065, 26, 5), c), (0, 0, 0), t); o.add(ring_of(octa().xf(s=.13).gem(q, s, .2).mat('Glow'), 4, R, 0, 45), (0, 0, 0), t)
    return o
def lantern(k, p, q, s):
    o = ball(.52, 12, 8).paint(lambda x, n, c, i: ramp([p.m, p.l, WHITE], .5 + .4 * n[2])).mat('Glow')
    for i in range(6): a = i * 60; o.add(metal(tube([on(a, .3, -.82), on(a, .66, -.5), on(a, .7, 0), on(a, .62, .5), on(a, .26, .84)], .05, 4), IRON))
    for z, r in ((-.84, .36), (.84, .34)): o.add(metal(lathe([(r, -.08), (r + .06, 0), (r * .7, .12), (0, .16)], 9), IRON), (0, 0, z))
    return o.add(metal(torus(.17, .045, 12, 5).xf(r=(90, 0, 0)), IRON), (0, 0, 1.12))
def coinstack(k, p, q, s):
    o = M(); r = rnd(s)
    for x, y, n in ((0, 0, 9), (.62, .1, 6), (-.5, .42, 7), (-.36, -.54, 4)):
        for i in range(n): o.add(metal(lathe([(.34, 0), (.36, .05), (.34, .12)], 8, tags=['bevel', 'bevel']), GOLD), (x + r.uniform(-.03, .03), y + r.uniform(-.03, .03), i * .125))
    return o.add(bevel(brilliant(8, 42, 46, .5, .1), .05).gem(tones('#ff5a5a'), s, .24), (0, 0, 1.52), None, .42)
def spine(k, p, q, s):
    o = M()
    for i in range(5): z = -.8 + i * .42; w = .52 - .055 * i; o.add(bevel(stepcut(ngon_sides(6, w, i * 16), [(.14, .17), (0, .07), (0, -.09), (.16, -.17)]), .03).gem(p, s + i, .2), (.16 * math.sin(i * 1.4), 0, z)); o.add(ring_of(bevel(crystal(.13, .5, .3, 5), .02).gem(p, s + i, .2).xf(r=(0, 70, 0)), 3, w * .8, 0, i * 40), (.16 * math.sin(i * 1.4), 0, z)); 
    return o.add(tube([(0, 0, -1), (.2, 0, -.4), (.05, 0, 0), (-.12, 0, .5), (0, 0, 1.2)], .17, 6).flat(q.m).mat('Glow')).add(octa().xf(s=(.2, .2, .34)).gem(q, s).mat('Glow'), (0, 0, 1.22))


CUTS = dict(brill=brill, step=step, bary=bary, kite=kite, drop=drop, heart=heart, tri=tri, star=star, lobe=lobe, squ=squ, pillow=pillow_, peb=peb, pebrim=pebrim, cryst=cryst, cryst2=cryst2, hexup=hexup, dode=dode, octa=octa_, cross=cross, clus=clus,
            ball=ball_, ballband=ballband, dome=dome, domeband=domeband, blade=blade, branch=branch, cubes=cubes, plates=plates, rose=rose, shell=shell, geode=geode, scales=scales, hourglass=hourglass, split=split, henge=henge, frame=frame_, torus=torus_,
            ring3=ring3, gyro=gyro, lantern=lantern, coinstack=coinstack, spine=spine)
LOOKS = {k: dict(trans=.1, rough=.12) for k in ('ball', 'ballband', 'dome', 'domeband', 'pebrim', 'shell', 'branch', 'scales', 'cubes', 'torus')} | {k: dict(trans=.3) for k in ('plates', 'rose', 'gyro')} | dict(blade=dict(trans=.4))


# ---------------------------------------------------------------- ornaments: (stone, p, q, seed, its lowest and highest z, its radius) -> adds to it

def halo(o, p, q, s, lo, hi, R): o.add(torus(.55, .055, 24, 5).flat('#fff2b8').mat('Glow'), (0, 0, hi + .2), (12, 0, 0))
def ring(o, p, q, s, lo, hi, R):
    m = (lo + hi) / 2; o.add(metal(torus(R + .08, .07, 24, 5), SILVER if s % 2 else GOLD), (0, 0, m), (16, 10, 0)).add(bevel(octa(), .1).gem(q, s, .2), (0, -R - .1, m - .2), None, .15)
def orbit(o, p, q, s, lo, hi, R):
    for i in range(5): c = [p, q][i % 2]; o.add(bevel(octa(), .08).gem(c, s + i, .2).mat('Glow' if i % 2 else 'Gem'), on(i * 72 + s, R + .16, (lo + hi) / 2 + .42 * math.sin(i * 2.4)), (20, i * 30, 0), .15 + .04 * (i % 2))
def moons(o, p, q, s, lo, hi, R):
    for i in range(3): o.add(bead(.16 - .025 * i, (p.d, mix(p.m, WHITE, .3), WHITE), 9, 6), on(i * 120 + s, R + .2, (lo + hi) / 2 + (.4, -.3, .1)[i]))
def leaf_(o, p, q, s, lo, hi, R):
    for a, l in ((s, .62), (s + 150, .5)): o.add(leaf(l, l * .62, .03, .5), on(a, .1, hi - .08), rot(z=a) @ rot(y=-22))
    o.add(tube([(0, 0, hi - .1), (.02, 0, hi + .1)], .05, 5).flat('#6a4424'))
def leaves(o, p, q, s, lo, hi, R):
    for i in range(6): a = i * 60 + s; o.add(leaf(.95, .5, .035, .32), on(a, .3, lo - .06), rot(z=a) @ rot(y=-24))
def flame_(o, p, q, s, lo, hi, R):
    for a, h in ((-26, .4), (0, .62), (26, .4)): o.add(flame(h, .15, s, n=5).mat('Glow'), (.24 * math.sin(math.radians(a)), 0, hi - .08), rot(y=a * .7))
def flames(o, p, q, s, lo, hi, R):
    for i in range(6): o.add(flame(.8 if i % 2 else .55, .15, s + i, n=5).mat('Glow'), on(i * 60, R * .9, lo + .12), rot(z=i * 60) @ rot(y=12))
def bolt_(o, p, q, s, lo, hi, R):
    for i in range(3): a = i * 120 + 30 + s; o.add(bolt(.9, .1, wide=.9).mat('Glow'), on(a, R + .06, (lo + hi) / 2 - .45), rot(z=a + 90))
def spikes(o, p, q, s, lo, hi, R):
    m = (lo + hi) / 2
    for i in range(8): a = i * 45 + s; e = (28, -14)[i % 2]; d = np.array([math.cos(math.radians(a)) * math.cos(math.radians(e)), math.sin(math.radians(a)) * math.cos(math.radians(e)), math.sin(math.radians(e))]); o.add(lathe([(.13, 0), (0, .5)], 5).gem(q, i, .2), tuple(d * R * .82 + (0, 0, m)), look(d))
def thorns(o, p, q, s, lo, hi, R):
    for k in range(3): 
        pts = [on(k * 120 + t * 200, R * (.98 + .05 * math.sin(t * 7)), lo + (hi - lo) * t) for t in (0, .2, .4, .6, .8, 1)]; o.add(tube(pts, lambda t: .085 * (1 - .6 * t), 5).flat('#4a3222').mat('Stone'))
        for j in (1, 2, 3, 4): x = np.array(pts[j]); o.add(lathe([(.06, 0), (0, .26)], 4).flat('#c8b08a').mat('Stone'), pts[j], look((x[0], x[1], .5)))
def crown(o, p, q, s, lo, hi, R):
    r = .42; z = hi - .06; o.add(metal(lathe([(r, 0), (r + .05, .05), (r + .05, .14), (r, .18)], 12, tags=['bevel', None, 'bevel']), GOLD), (0, 0, z))
    for i in range(6): o.add(metal(lathe([(.11, 0), (0, .34)], 4), GOLD), on(i * 60, r, z + .14)).add(dot(.055, q.l), on(i * 60, r, z + .5))
def cap(o, p, q, s, lo, hi, R):
    o.add(metal(lathe([(.36, -.1), (.4, 0), (.24, .18), (.08, .26), (0, .27)], 8, tags=['bevel', None, None, None]), BRONZE), (0, 0, hi - .16)).add(metal(torus(.12, .04, 10, 4).xf(r=(90, 0, 0)), BRONZE), (0, 0, hi + .2))
def chips(o, p, q, s, lo, hi, R):
    for i in range(4): o.add(bevel(weld(pebble(8, s % 9 + i), .2), .08).gem(q if i % 2 else p, i, .24), on(i * 90 + s, R + .1, lo + .3 + .32 * (i % 3)), (i * 40, 20, 0), .15 + .04 * (i % 2))
def splinter(o, p, q, s, lo, hi, R):
    for i in range(6): a = i * 60 + s; o.add(bevel(octa(), .06).gem(q, i, .3), on(a, R + .14, lo + (hi - lo) * (.2 + .12 * i)), rot(z=a) @ rot(y=40), (.08, .08, .24))
def needles(o, p, q, s, lo, hi, R):
    r = rnd(s)
    for i in range(9): a, t = r.uniform(0, 360), r.uniform(8, 40); d = np.array([math.sin(math.radians(t)) * math.cos(math.radians(a)), math.sin(math.radians(t)) * math.sin(math.radians(a)), math.cos(math.radians(t))]); L = R * 1.15; m = np.array([0, 0, (lo + hi) / 2]); o.add(tube([tuple(m - d * L), tuple(m + d * L)], .032, 4).flat(q.m if i % 2 else q.l).mat('Glow'))
def stars(o, p, q, s, lo, hi, R):
    for i in range(5): a = i * 72 + s; o.add(stargem(.2 + .06 * (i % 2)).mat('Glow'), on(a, R + .12, lo + (hi - lo) * (.25 + .16 * i)), rot(z=a + 90))
def swirl(o, p, q, s, lo, hi, R):
    for k in range(2): pts = [on(k * 180 + t * 330, R + .1 - .1 * t, lo + .1 + (hi - lo) * .95 * t) for t in [i / 12 for i in range(13)]]; o.add(tube(pts, lambda t: .015 + .1 * math.sin(math.pi * t), 5).fix().smooth().paint(lambda x, n, c, i: mix(q.m, q.h, .5 + .4 * n[2])).mat('Glow' if k else 'Gem'))
def wave_(o, p, q, s, lo, hi, R):
    for i in range(6): a = i * 60; o.add(wave(.62 if i % 2 else .48, .34).xf(r=(0, 0, 180)), on(a, R * .98, lo - .05), rot(z=a))
def drip(o, p, q, s, lo, hi, R):
    c = lathe([(0, .3), (R * .5, .24), (R * .86, 0), (R * .9, -.16)], 14).fix().smooth(); w = lambda x, n, cc, i: ramp([q.d, q.m, q.l], .4 + .5 * n[2]); o.add(c.paint(w), (0, 0, hi - .22))
    for i in range(6): a = i * 60 + s; l = (.5, .85, .3)[i % 3]; o.add(tube([on(a, R * .86, hi - .3), on(a, R * .95, hi - .3 - l)], lambda t: .1 * (1 - .3 * t), 6).fix().smooth().paint(w)).add(ball(.13, 8, 5).paint(w), on(a, R * .95, hi - .3 - l))
def coins(o, p, q, s, lo, hi, R):
    for i in range(6): a = i * 60 + s; o.add(metal(lathe([(.17, -.03), (.19, 0), (.17, .03)], 10, tags=['bevel', 'bevel']), GOLD), on(a, R + .14, lo + .3 + .26 * (i * 5 % 4)), (70, i * 40, 0))
def gears(o, p, q, s, lo, hi, R):
    m = (lo + hi) / 2
    for a, z, r in ((-70, -.35, .42), (50, .2, .5), (170, -.1, .38)): o.add(gear(r, r * .76, 8, .12, r * .34, bev=0), on(a, R * .96, m + z), rot(z=a + 90))
def tentacles(o, p, q, s, lo, hi, R):
    for i in range(7): a = i * 360 / 7 + s; pts = [on(a, .5, lo + .2), on(a + 8, 1.0, lo - .12), on(a + 22, 1.18, lo + .3), on(a + 30, 1.0, lo + .7), on(a + 22, .9, lo + .56)]; o.add(tube(pts, lambda t: .15 * (1 - .8 * t), 6, tip1=True).fix().smooth().paint(lambda x, n, c, k: ramp([p.d, p.m, q.l], .4 + .45 * n[2])))
def wings(o, p, q, s, lo, hi, R):
    from designs_t6_t7 import feather_wing
    m = (lo + hi) / 2; c = (q.d, q.m, q.h)
    for d in (-1, 1): o.add(feather_wing(6, 1.5, .08, c, 66, 6, .24).mat('Gem'), (d * R * .5, .1, m - .05), None, (d, 1, 1))
def shell_(o, p, q, s, lo, hi, R): # the open oyster it lies in
    for t, z in ((0, lo + .06), (-62, lo + .1)):
        ol = [(0, 0)] + [((1.12 + .06 * (i % 2)) * math.sin(math.radians(a)), (1.12 + .06 * (i % 2)) * math.cos(math.radians(a))) for i, a in enumerate(range(-66, 67, 12))]
        v = slab(ol, .1, .02); v.warp(lambda x: np.array([x[0], x[1] - .32 * (x[0] ** 2 + (x[2] - .5) ** 2) + .12, x[2]])); js = [abs(math.sin(math.atan2(v.centre(i)[0], v.centre(i)[2] + .01) * 7)) for i in range(len(v.f))]
        o.add(v.fix().paint(lambda x, n, c, i: mix('#b89a86', '#fff0e6', .35 + .5 * js[i] + .1 * n[2])).mat('Stone'), (0, .62, z - .1), rot(x=90 + t))


ORNAMENTS = dict(halo=halo, ring=ring, orbit=orbit, moons=moons, leaf=leaf_, leaves=leaves, flame=flame_, flames=flames, bolt=bolt_, spikes=spikes, thorns=thorns, crown=crown, cap=cap, chips=chips, splinter=splinter, needles=needles, stars=stars,
                 swirl=swirl, wave=wave_, drip=drip, coins=coins, gears=gears, tentacles=tentacles, wings=wings, shell=shell_)


def build(line, id):
    cut, orn, cols = line.split(';'); cut, _, n = cut.partition(':'); c = cols.split(','); p = tones(c[0]); q = tones(c[1]) if len(c) > 1 else p
    seed = sum(map(ord, id)) % 97; o = CUTS[cut](int(n or 0), p, q, seed); lo, hi = o.bbox(); R = max(math.hypot(v[0], v[1]) for v in o.v)
    if orn != 'none': ORNAMENTS[orn](o, p, q, seed, lo[2], hi[2], R)
    return o
