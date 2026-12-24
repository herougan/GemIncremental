"""Turret bases. The tier shows in the plinth: plain rock, stepped sandstone, bronze, silver, gold, and up to a palace dais.
The element shows in the inlay colour and in the ornaments that stand around the rim."""
import math, random
from gemlib import *

# deep, main, light
EL = {
    'Fire': ('#7a1408', '#f0401a', '#ffb03a'), 'Ice': ('#1d5fae', '#58bdf5', '#e4f8ff'), 'Nature': ('#14602a', '#37b244', '#b4ee6a'),
    'Electric': ('#b87400', '#ffc81a', '#fff59a'), 'Dark': ('#24103f', '#6f35b8', '#cfa2ff'), 'Light': ('#c9a86a', '#fff0c8', '#ffffff'),
    'Earth': ('#5a3a22', '#a8713a', '#dcae74'), 'Metal': ('#4b5563', '#9aa7b8', '#e8eef6'), 'Water': ('#08508a', '#12a0c8', '#a4f4ee'),
    'Poison': ('#3a5a08', '#93d81a', '#e6ff70'), 'Gold': ('#8a5606', '#f0a818', '#ffe58a'),
}
# what the dressed stone of tiers 4 to 6 looks like: tinted by the element, except where that would drown in the metal trim
BODY = {'Electric': ('#141a40', '#3f4f9c'), 'Gold': ('#430b1a', '#9c2438'), 'Light': ('#8a86a6', '#f6f2ff'), 'Metal': ('#1d222c', '#5a6678')}
GOLD, SILVER, BRONZE, IRON, STEEL = ('#9c6410', '#f0b236', '#fff0a8'), ('#6d7888', '#c3cedb', '#ffffff'), ('#74401e', '#c67a3c', '#ffc890'), ('#2c2f3a', '#565c6c', '#a6b0c4'), ('#566274', '#97a6ba', '#f0f6ff')

TOP = {1: .11, 2: .145, 3: .175, 4: .20, 5: .235, 6: .27, 7: .32}   # plinth height
RAD = {1: .315, 2: .35, 3: .38, 4: .405, 5: .425, 6: .44, 7: .45}


def metal(m, cols):
    """Painted metal: bright on top and on bevels, darker below."""
    m.fix()
    return m.paint(lambda p, n, c, i: mix(cols[2], cols[1], .25) if m.t[i] == 'bevel' else ramp(cols, .42 + .42 * n[2] + .1 * n[0])).mat('Metal')


def stone(m, dark, light, seed=1, jit=.12):
    m.fix(); r = random.Random(seed); js = [r.uniform(-jit, jit) for _ in m.f]
    lo, hi = m.bbox()
    return m.paint(lambda p, n, c, i: mix(light, WHITE, .3) if m.t[i] == 'bevel' else mix(dark, light, min(max(.45 + .4 * n[2] + js[i], 0), 1))).mat('Stone')


def disc(r0, r1, z0, z1, n, ch=.015, ph=0.0, tag=None):
    """Chamfered slab, r0 wide at the foot and r1 at the top."""
    return lathe([(r0, z0), (r1, z1 - ch), (r1 - ch, z1)], n, ph, tags=[tag, 'bevel'])


def cone_(r0, r1, z0, z1, n, ph=0.0): return lathe([(r0, z0), (r1, z1)], n, ph)


def band(r, z0, z1, n, ph=0.0, out=.012, ch=.006):
    """Metal hoop proud of the stone."""
    return lathe([(r - .02, z0), (r + out, z0 + ch), (r + out, z1 - ch), (r - .02, z1)], n, ph, tags=['bevel', None, 'bevel'])


def motif(el, h, seed=0):
    """Rim ornament for an element, standing on z=0 and facing outward (+X). h is its height."""
    d, m, l = EL[el]; k = h
    if el == 'Fire': return flame(k * 1.25, k * .36, seed).mat('Gem')
    if el == 'Ice': return join(shard(k * 1.15, k * .2, 5, seed=seed).xf(r=(0, 14, 0)), shard(k * .7, k * .15, 4, seed=seed + 1).xf(loc=(k * .1, k * .24, 0), r=(-20, 22, 0)), shard(k * .6, k * .14, 4, seed=seed + 2).xf(loc=(k * .1, -k * .22, 0), r=(20, 22, 0))).mat('Gem')
    if el == 'Nature': return join(leaf(k * 1.15, k * .72, k * .06).xf(r=(0, -34, 0)), leaf(k * .8, k * .5, k * .05).xf(r=(0, -20, 62), loc=(0, k * .1, 0)), leaf(k * .8, k * .5, k * .05).xf(r=(0, -20, -62), loc=(0, -k * .1, 0))).mat('Gem')
    if el == 'Electric': return bolt(k * 1.35, k * .24, ('#f09a00', '#ffe23a'), 1.05, k * .07).xf(r=(0, 0, 90)).mat('Gem')
    if el == 'Dark': return horn(k * 1.35, k * .26, .75).mat('Gem')
    if el == 'Light':
        o = octa().xf(s=(k * .16, k * .26, k * .72), loc=(0, 0, k * .72)); return o.paint(lambda p, n, c, i: mix('#ffd76a', '#ffffff', .35 + .4 * p[2] / k + .25 * (i % 2))).mat('Gem')
    if el == 'Earth': return stone(join(bevel(weld(pebble(8, 3 + seed), .3), .1).xf(s=k * .42, loc=(0, 0, k * .3)), pebble(8, 5 + seed).xf(s=k * .26, loc=(k * .06, k * .42, k * .18))), '#6b4527', '#d09a5c', seed)
    if el == 'Metal': return metal(join(lathe([(k * .3, 0), (k * .3, k * .3), (k * .25, k * .36)], 6, tags=[None, 'bevel']), lathe([(k * .16, k * .34), (k * .16, k * .62), (k * .1, k * .7)], 8, tags=[None, 'bevel'])), STEEL)
    if el == 'Water': return wave(k * .95, k * .75).mat('Gem')
    if el == 'Poison': return join(bead(k * .3, ('#3f7a08', '#9be21a', '#f2ffa0'), 7, 4).xf(loc=(0, 0, k * .26)), bead(k * .2, ('#3f7a08', '#b4f02a', '#f8ffc0'), 6, 4).xf(loc=(k * .08, k * .34, k * .3)), bead(k * .15, ('#5a2a8a', '#a050e0', '#e8c0ff'), 6, 4).xf(loc=(0, -k * .26, k * .56))).mat('Gem')
    if el == 'Gold':
        o = M()
        for i in range(3): o.add(lathe([(k * .32, 0), (k * .32, k * .13), (k * .26, k * .2)], 7, i * .5, tags=[None, 'bevel']), (math.sin(i * 9 + seed) * k * .06, math.cos(i * 7) * k * .06, i * k * .2))
        return metal(o, GOLD)


def prongs(k, r, z, h, cols, ph=45, w=.03, lean=.1):
    """Curved claws that reach up around the stone."""
    def one(i):
        pts = [(0, 0, 0), (.055, 0, h * .3), (.06, 0, h * .65), (.0, 0, h)]
        return metal(tube(pts, lambda t: w * (1 - .55 * t), 4, flat=.8), cols).add(metal(ball(w * .75, 6, 4, smooth=False), cols), (0, 0, h))
    return ring_of(one, k, r, z, ph)


def studs(k, r, z, size, el, ph=0):
    d, m, l = EL[el]
    return ring_of(stud(size, size * .8, 5, Pal(d, m, l)), k, r, z, ph).mat('Gem')


def well(el):
    """The inlay right under the stone: deep, so a bright stone stands out against it from above; bright under the dark ones."""
    d, m, l = EL[el]; return mix(m, l, .55) if el == 'Dark' else hexc('#b98322') if el == 'Light' else mix(d, m, .28)


def plinth(tier, el, sec=None, body=None, trim=None, motifs=None, ph=None, count=None, mh=None):
    """Standard base. body/trim: colour overrides. motifs: element list for the rim, cycled."""
    d, m, l = EL[el]; H, R = TOP[tier], RAD[tier]
    d2, m2, l2 = EL[sec] if sec else (d, m, l)
    mo = motifs or ([el, sec] if sec else [el])
    o = M(); pick = lambda i: mo[i % len(mo)]
    if tier == 1:
        r = random.Random(sum(map(ord, el)))
        s = lathe([(R, 0), (R * 1.0, H * .45), (R * .9, H * .86), (R * .78, H)], 8, .2, tags=[None, None, 'bevel'])
        s.v = [p * (1 + r.uniform(-.07, .05)) if p[2] < H * .9 else p for p in s.v]
        for p in s.v: p[2] = max(p[2], 0)
        o.add(stone(s, *(body or ('#6a6864', '#aaa69e')), jit=.16))
        for i in range(3): # loose chips at the foot
            a = i * 2.1 + r.uniform(0, 1.2); q = r.uniform(.032, .05)
            o.add(stone(pebble(7, i + 2), '#6a6864', '#aaa69e').xf(s=q), (math.cos(a) * R * 1.04, math.sin(a) * R * 1.04, q * .8))
        o.add(lathe([(R * .5, H - .01), (R * .46, H + .012), (0, H + .012)], 8, .2).flat(mix(well(el), '#5a564e', .25)).mat('Stone'))
    elif tier == 2:
        lo, hi = body or ('#8d6f4e', '#dcc096')
        o.add(stone(disc(R, R * .97, 0, H * .5, 8, .02, .39), lo, hi, 3))
        o.add(stone(disc(R * .8, R * .76, H * .5, H, 8, .02, .39), lo, hi, 4))
        o.add(lathe([(R * .55, H - .01), (R * .5, H + .014), (0, H + .014)], 8, .39).flat(well(el)).mat('Stone'))
        o.add(ring_of(lambda i: stud(.045, .035, 4, Pal(*EL[pick(i)])), 4, R * .885, H * .5, 0 if sec else 0))
    elif tier == 3:
        lo, hi = body or (mix('#4e4a55', d, .25), mix('#a09aa6', m, .22)); cols = trim or BRONZE
        o.add(stone(disc(R, R, 0, H * .42, 8, .02, .39), lo, hi, 3))
        o.add(metal(band(R * .9, H * .42, H * .6, 8, .39, .02), cols))
        o.add(stone(disc(R * .84, R * .74, H * .55, H, 8, .02, .39), lo, hi, 4))
        o.add(lathe([(R * .52, H - .01), (R * .48, H + .016), (0, H + .016)], 8, .39).flat(well(el)).mat('Stone'))
        n = count or 4
        o.add(ring_of(lambda i: motif(pick(i), mh or .15, i), n, R * .88, H * .42, 45 if ph is None else ph))
    elif tier == 4:
        lo, hi = body or BODY.get(el) or (mix('#20222e', d, .4), mix('#5c6076', m, .4)); cols = trim or SILVER
        o.add(metal(disc(R, R * .98, 0, H * .24, 12, .015), cols))
        o.add(stone(disc(R * .93, R * .84, H * .2, H * .68, 12, .015), lo, hi, 3))
        o.add(metal(band(R * .74, H * .64, H * .86, 12, 0, .02), cols))
        o.add(stone(disc(R * .72, R * .64, H * .8, H, 12, .012), lo, hi, 5))
        o.add(lathe([(R * .46, H - .01), (R * .42, H + .016), (0, H + .016)], 12).flat(well(el)).mat('Stone'))
        n = count or 4
        o.add(ring_of(lambda i: motif(pick(i), mh or .19, i), n, R * .84, H * .66, 45 if ph is None else ph))
        o.add(studs(n, R * .885, H * .42, .034, sec or el, (45 if ph is None else ph) + 180 / n))
    elif tier == 5:
        lo, hi = body or BODY.get(el) or (mix(d, '#101018', .3), mix(m, d, .3)); cols = trim or GOLD; n = count or 6
        o.add(metal(disc(R, R * .98, 0, H * .2, 12, .015), cols))
        o.add(stone(cone_(R * .93, R * .87, H * .18, H * .56, 12), lo, hi, 3))
        o.add(metal(disc(R * .84, R * .82, H * .52, H * .68, 12, .012), cols))
        o.add(stone(cone_(R * .74, R * .62, H * .66, H * .94, 12), lo, hi, 5))
        o.add(metal(lathe([(R * .6, H * .9), (R * .6, H), (R * .54, H + .01), (R * .46, H * .98)], 12, tags=[None, 'bevel', None]), cols))
        o.add(lathe([(R * .47, H - .02), (R * .4, H + .01), (0, H + .01)], 12).flat(well(el)).mat('Gem'))
        o.add(ring_of(lambda i: motif(pick(i), mh or .21, i), n, R * .8, H * .66, 0 if ph is None else ph))
        o.add(studs(n, R * .9, H * .5, .036, sec or el, (0 if ph is None else ph) + 180 / n))
    elif tier == 6:
        lo, hi = body or (mix((BODY.get(el) or [d])[0], '#07070e', .6), mix((BODY.get(el) or [m, m])[1], '#0a0a14', .55)); cols = trim or GOLD; n = count or 4
        # eight-sided dais with four gold buttresses, each carrying an ornament
        o.add(metal(disc(R, R, 0, H * .16, 16, .012), cols))
        o.add(stone(disc(R * .95, R * .9, H * .14, H * .44, 16, .012), lo, hi, 3))
        o.add(metal(disc(R * .88, R * .86, H * .42, H * .54, 16, .012), cols))
        o.add(stone(disc(R * .72, R * .62, H * .52, H * .9, 8, .012, .39), lo, hi, 5))
        o.add(metal(lathe([(R * .6, H * .86), (R * .62, H * .98), (R * .55, H + .012), (R * .46, H * .96)], 16, tags=[None, 'bevel', None]), cols))
        o.add(lathe([(R * .47, H - .02), (R * .4, H + .012), (0, H + .012)], 12).flat(well(el)).mat('Gem'))
        p0 = 45 if ph is None else ph
        def pier(i):
            b = metal(bevel(box(.12, .1, H * .5), .015).xf(loc=(0, 0, H * .25)), cols)
            return b.add(motif(pick(i), mh or .25, i), (0, 0, H * .5))
        o.add(ring_of(pier, n, R * .8, H * .46, p0))
        o.add(studs(n, R * .92, H * .4, .05, sec or el, p0 + 180 / n))
    else:
        lo, hi = body or (mix(d, '#0a0a14', .45), mix(m, d, .4)); cols = trim or GOLD; n = count or 8
        star = [(R * (1 if i % 2 == 0 else .86) * math.cos(i * TAU / 16), R * (1 if i % 2 == 0 else .86) * math.sin(i * TAU / 16)) for i in range(16)]
        def lay(k, z0, z1, ch=.012): return loft([[(x * k, y * k, z0) for x, y in star], [(x * k, y * k, z1 - ch) for x, y in star], [(x * k * .965, y * k * .965, z1) for x, y in star]], tags=[None, 'bevel'])
        o.add(metal(lay(1, 0, H * .15), cols))
        o.add(stone(lay(.94, H * .13, H * .36), lo, hi, 3))
        o.add(metal(lay(.88, H * .34, H * .45), cols))
        o.add(stone(disc(R * .74, R * .68, H * .44, H * .66, 16, .012), lo, hi, 5))
        o.add(metal(disc(R * .7, R * .69, H * .64, H * .73, 16, .01), cols))
        o.add(stone(disc(R * .6, R * .54, H * .72, H * .92, 16, .01), lo, hi, 6))
        o.add(metal(lathe([(R * .54, H * .9), (R * .55, H * .99), (R * .49, H + .012), (R * .42, H * .96)], 16, tags=[None, 'bevel', None]), cols))
        o.add(lathe([(R * .43, H - .02), (R * .36, H + .012), (0, H + .012)], 12).flat(well(el)).mat('Gem'))
        p0 = 0 if ph is None else ph
        o.add(ring_of(lambda i: motif(pick(i), (mh or .24) * (1.15 if i % 2 == 0 else .8), i), n, R * .82, H * .44, p0))
        o.add(studs(8, R * .66, H * .72, .034, sec or el, 22.5))
    return o
