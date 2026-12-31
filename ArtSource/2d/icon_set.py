"""The drawings, one function per icon name. White ones carry only shape; see pen.py for the rules."""
import math
from pen import *

SET = {}


def icon(*names, coloured=False):
    def keep(fn):
        for n in names: SET[n] = (fn, coloured)
        return fn
    return keep


# ------------------------------------------------------------ parts used more than once

def diamond(x, y, r, ry=None): ry = ry or r * 1.2; return poly([(x, y - ry), (x + r, y), (x, y + ry), (x - r, y)])


FLAME = 'M13 1.800C13.700 5.900 19.200 8.700 19.200 14.700A7.200 7.300 0 0 1 4.800 14.800C4.800 11.600 6.500 9.600 8 8.200C8.200 9.900 8.800 11 9.900 11.600C9.500 7.800 10.400 4.200 13 1.800Z'
LEAF = 'M20.800 3.200C11.500 2.400 3.600 6.400 3.800 14C3.900 17.800 6.800 20.200 10.300 20C18 19.600 21.400 12 20.800 3.200Z'
BOLT = 'M14.300 2L4.800 13.300H10.600L9 22L19.200 10.200H13.200Z'
DROP = 'M12 2C16.200 7.300 19 10.900 19 14.900A7 7 0 0 1 5 14.900C5 10.900 7.800 7.300 12 2Z'
MOON = 'M19.800 15.400A9 9 0 1 1 10.200 3.500A7.600 7.600 0 0 0 19.800 15.400Z'
HEART = 'M12 20.800C4.800 15.600 2 11.900 2 8.300C2 5.300 4.300 3.200 7 3.200C9.200 3.200 11 4.400 12 6.200C13 4.400 14.800 3.200 17 3.200C19.700 3.200 22 5.300 22 8.300C22 11.900 19.200 15.600 12 20.800Z'
SHIELD = 'M12 2L20.500 4.800V11.200C20.500 16.300 17 20 12 22C7 20 3.500 16.300 3.500 11.200V4.800Z'
ANVIL = 'M2 8.500H7V6.500H21.500V9.500C17.500 9.800 15.500 11.300 15 14L17 17.500H18.500V20.500H6V17.500H7.500L9 14C5 13.600 2.700 11.900 2 8.500Z'
SKULL = 'M12 2.500C6.900 2.500 3.200 6 3.200 10.700C3.200 13.500 4.500 15.700 6.500 17V20.800H17.500V17C19.500 15.700 20.800 13.500 20.800 10.700C20.800 6 17.100 2.500 12 2.500Z'
SWORD = 'M21.500 2.500L20.700 7.300L10.700 17.300L6.700 13.300L16.700 3.300Z'
MONSTER = 'M4.300 2.300C4.600 4.700 5.700 6.100 7.500 6.700C8.800 6 10.300 5.700 12 5.700C13.700 5.700 15.200 6 16.500 6.700C18.300 6.100 19.400 4.700 19.700 2.300C21.300 4.500 21.500 7.200 20.300 9.600C20.900 10.900 21.200 12.300 21.200 13.700C21.200 18.500 17.200 21.700 12 21.700C6.800 21.700 2.800 18.500 2.800 13.700C2.800 12.300 3.100 10.900 3.700 9.600C2.500 7.200 2.700 4.500 4.300 2.300Z'
CROWN = 'M3 18.300L1.900 7.300L7.300 11L12 3.800L16.700 11L22.100 7.300L21 18.300Z'
CUT = [(7, 3.8), (17, 3.8), (22, 9.4), (12, 21.2), (2, 9.4)]          # a gem from the side


def gem_side(p, dx=0, dy=0, s=1., gap=0):
    """A cut gem from the side: crown facets solid and pale by turns, one clear line at the girdle."""
    q = lambda *pts: move(poly(pts), dx, dy, s)
    whole = q(*CUT)
    if gap: p.cut(whole, SOFT + gap)
    p.fill(whole)
    p.half(q((8.2, 9.9), (12, 4.2), (15.8, 9.9)), .0)
    p.half(q((8.1, 11.2), (15.9, 11.2), (12, 20.6)), .0)
    p.cutline(move('M1.500 10.400H22.500', dx, dy, s), .95 * max(s, .8))
    return p


def horned(p, dx=0, dy=0, s=1.): return p.fill(move(MONSTER, dx, dy, s))


def eyes(p, r=2.1, y=12.6, w=4.4, slant=True):
    for k in (-1, 1):
        e = disc(12 + k * w, y, r)
        if slant: e = minus(e, poly([(12 + k * (w - r - .6), y - r * .15), (12 + k * (w + r + .8), y - r * 1.3), (12 + k * (w + r + .8), y - r - 3), (12 + k * (w - r - .6), y - r - 3)]))
        p.cut(e)
    return p


def loop(p, w=2.7, r=7.9, a0=48, sweep=282, size=3.5):
    """The arrow that goes round once."""
    p.line(arc(12, 12.4, r, a0, sweep), w); p.fill(tip(12, 12.4, r, a0 + sweep + 4, size), .5); return p


def chase(p, r=8.2, w=2.7, size=3.3):
    """Two arrows after each other."""
    for a in (0, 180):
        p.line(arc(12, 12, r, a + 20, 112), w); p.fill(tip(12, 12, r, a + 134, size), .5)
    return p


def snow(p, r=9.7, w=2.3, branch=.62, length=3., a=1.):
    for k in range(3): p.line(move(f'M12 {12 - r}V{12 + r}', turn=60 * k), w)
    for k in range(6):
        y = 12 - r * branch - length * .55
        p.line(move(f'M{12 - length} {y - length * .1}L12 {y + length * .75}L{12 + length} {y - length * .1}', turn=60 * k), w * .88)
    return p


def anvil(p, dy=0, s=1.): return p.fill(move(ANVIL, 0, dy, s))


def rune_mark(p, dx=0, dy=0, s=1., w=1.7): p.cutline(move('M10.200 6.600V17.400M10.200 7.300L14.600 10.300L10.200 13', dx, dy, s), w); return p


# ------------------------------------------------------------ money: these keep their own colours

@icon('gold', coloured=True)
def _(p):
    p.fill(disc(12, 12.9, 9.7), 0, col='#8A5200')
    p.shade(disc(12, 11.3, 9.7), ['#FFE27A', '#FFC02B', '#F2A213'], (6, 3), (17, 20))
    p.fill(disc(12, 11.3, 7.5), 0, col='#D98A0C')
    p.shade(disc(12, 11.9, 7.1), ['#FFC637', '#FFB31F'], (12, 4), (12, 19))
    p.fill(poly([(12, 6.4), (16.3, 11.7), (12, 17), (7.7, 11.7)]), .4, col='#FFF1B8')
    p.fill(poly([(12, 11.7), (16.3, 11.7), (12, 17)]), .1, col='#F7D36A')
    p.fill(poly([(12, 11.7), (7.7, 11.7), (12, 17)]), .1, col='#FFE38F')


@icon('dust', coloured=True)
def _(p):
    for x, y, r in ((10.9, 13, 9.3), (19.6, 4.9, 3.2), (19.2, 19.6, 2.5)): p.fill(spark(x, y, r, .42), .75, col='#A82C5F')
    p.shade(spark(10.9, 13, 9.3, .42), ['#FFD6E2', '#FF8FB4', '#F0588F'], (6, 5), (17, 20))
    p.fill(poly([(10.9, 4.6), (12.6, 11.3), (10.9, 13), (9.2, 11.3)]), .1, col='#FFF3F7')
    p.fill(poly([(2.6, 13), (9.2, 11.3), (10.9, 13), (9.2, 14.7)]), .1, col='#FFE3EC')
    p.fill(spark(19.6, 4.9, 3.2, .45), 0, col='#FFC2D6'); p.fill(spark(19.2, 19.6, 2.5, .45), 0, col='#FF9DBF')


@icon('prism', coloured=True)
def _(p):
    # white light in from the left, colours out to the right
    p.line('M1.300 14.900L8.400 12.300', 1.7, col='#FFFFFF')
    for k, c in enumerate(('#FF6B6B', '#FFC93C', '#58D68D', '#6BB8FF')):
        p.fill(poly([(14.6, 11.6 + k * .75), (23, 10.7 + k * 2.5), (23, 13.2 + k * 2.5), (14.6, 12.4 + k * .75)]), 0, col=c)
    tri = [(11, 2.4), (19.4, 19.8), (2.6, 19.8)]
    p.fill(poly(tri), .85, col='#4A6FA8')
    p.shade(poly(tri), ['#F2FCFF', '#A9E6FF', '#86B9FF'], (6, 4), (17, 20))
    p.fill(poly([(11, 2.4), (19.4, 19.8), (13, 19.8)]), 0, col='#8E9BFF'); p.fill(poly([(11, 2.4), (13, 19.8), (8.6, 19.8)]), 0, col='#CDF2FF')
    p.fill(poly([(11, 2.4), (6.3, 14.6), (4.4, 18.6)]), 0, col='#FFFFFF')


@icon('crystal', coloured=True)
def _(p):
    for pts, a, b in (([(5.2, 9.4), (8.2, 12.8), (9.4, 21.6), (4.4, 19.2), (2.2, 13.2)], '#B6F7E4', '#2FB59B'), ([(18.9, 7.8), (21.8, 11.6), (19.8, 19), (14.8, 21.6), (15.9, 11.4)], '#8CEBD4', '#1F9C88')):
        p.fill(poly(pts), .85, col='#0C5A52'); p.shade(poly(pts), [a, b], (4, 8), (16, 22))
    big = [(12, 1.8), (16.6, 7), (15.2, 21.8), (8.8, 21.8), (7.4, 7)]
    p.fill(poly(big), .85, col='#0C5A52'); p.shade(poly(big), ['#E9FFF8', '#7BEBD0', '#36C2A6'], (8, 3), (15, 21))
    p.fill(poly([(12, 1.8), (12, 21.8), (8.8, 21.8), (7.4, 7)]), 0, col='#D9FFF4'); p.fill(poly([(7.4, 7), (12, 9), (16.6, 7), (12, 1.8)]), 0, col='#F6FFFC')


@icon('mile', coloured=True)
def _(p):
    # a milestone, with the road going by
    p.fill(poly([(1.5, 22.3), (22.5, 22.3), (19.5, 17.6), (4.5, 17.6)]), .3, col='#6B8F3A')
    stone = 'M5.400 20.400V9.500A6.600 7.300 0 0 1 18.600 9.500V20.400Z'
    p.fill(stone, .85, col='#5B4636'); p.shade(stone, ['#F6E6CB', '#D8BD95', '#B4946B'], (7, 3), (17, 21))
    p.line('M9.500 8.300L12 5.900L14.500 8.300M12 6.400V11.600', 1.7, col='#8A5A2B')
    p.line('M8.700 14.800H15.300M9.700 17.600H14.300', 1.3, col='#A97C4B')


@icon('spark', coloured=True)
def _(p):
    p.fill(BOLT, 1.1, col='#A34A00'); p.shade(BOLT, ['#FFF7B5', '#FFD23C', '#FF9D1E'], (10, 2), (12, 22))
    p.fill(poly([(13.4, 4.3), (7.1, 12.2), (9.6, 12.2)]), .1, col='#FFFDE8')
    for x, y, r in ((20.2, 4.6, 2.6), (3.6, 19, 2.3)): p.fill(spark(x, y, r, .45), .4, col='#A34A00'); p.fill(spark(x, y, r, .45), 0, col='#FFE98A')


@icon('starlight', coloured=True)
def _(p):
    s5 = star(5, 12, 12.6, 10.4, 4.9)
    p.fill(s5, 1.1, col='#3A2A78'); p.shade(s5, ['#FBF3FF', '#C9B4FF', '#8E72F0'], (7, 4), (17, 21))
    for i in range(5):
        t = math.radians(72 * i); u = math.radians(72 * i + 36)
        p.fill(poly([(12, 12.6), (12 + 10.4 * math.sin(t), 12.6 - 10.4 * math.cos(t)), (12 + 4.9 * math.sin(u), 12.6 - 4.9 * math.cos(u))]), 0, col=('#7F63E3', '#6C50CF', '#7F63E3', '#A88EFA', '#E6DAFF')[i])


# ------------------------------------------------------------ machines

def gear(x, y, r, teeth=8, hole=.36, depth=.2):
    body = disc(x, y, r * (1 - depth))
    for i in range(teeth): body = join(body, move(box(x - r * .17, y - r, r * .34, r * .5, .3), turn=360 * i / teeth, about=(x, y)))
    return minus(body, disc(x, y, r * hole)) if hole else body


@icon('forge_works')
def _(p):
    p.fill(gear(9.3, 9.6, 8.1)); p.half(gear(18.1, 17.6, 5.2, 7), .5)


@icon('machine_crushinator')
def _(p):
    # two toothed rollers over a vat, with a slime going in
    p.fill('M8.200 6.200C8.200 3.400 9.700 1.700 12 1.700C14.300 1.700 15.800 3.400 15.800 6.200Z')
    p.half(gear(6.9, 11.2, 4.7, 8, .3)); p.half(gear(17.1, 11.2, 4.7, 8, .3))
    p.fill('M3 17H21L19.200 22.300H4.800Z')


@icon('machine_press')
def _(p):
    p.fill(box(10.7, 1.5, 2.6, 7)); p.fill(box(6.6, 1.5, 10.8, 2.2)); p.fill(box(5.5, 8, 13, 3))
    p.half(poly([(12, 12.2), (15.6, 14.8), (12, 18.6), (8.4, 14.8)]))
    p.fill(box(3, 19.6, 18, 2.8)); p.fill(box(2.8, 5, 1.9, 15)); p.fill(box(19.3, 5, 1.9, 15))


@icon('machine_wheel')
def _(p):
    p.line(disc(12, 12, 9.1), 2.7)
    for i in range(4): p.line(move('M12 4.200V19.800', turn=45 * i), 1.5)
    p.fill(disc(12, 12, 2.7))


@icon('machine_bench')
def _(p):
    p.fill(box(1.8, 13, 20.4, 3)); p.fill(box(4, 15.5, 2.6, 6.700)); p.fill(box(17.4, 15.5, 2.6, 6.700))
    p.half(move(box(10.9, 4.6, 2.2, 8.2, .2), turn=38, about=(12, 10)))
    p.fill(move(box(7.9, 2.2, 8.2, 3.9, .4), turn=38, about=(12, 10)))


@icon('machine_dial')
def _(p):
    p.line(disc(12, 12, 9.5), 2)
    p.fill(move(MOON, -.4, .3, .55)); p.half(spark(15.6, 8.4, 2.5, .45))


@icon('machine_orrery')
def _(p):
    p.fill(disc(12, 12, 3.6))
    p.line(move(arc(12, 12, 10, 0, 359.900, 4.2), turn=-28), 1.4); p.line(move(arc(12, 12, 10, 0, 359.900, 4.2), turn=32), 1.4)
    p.fill(disc(20.4, 8.2, 2)); p.half(disc(3.9, 8, 1.7))


@icon('machine_bell')
def _(p):
    p.fill('M12 2.600C16.600 2.600 18.300 6 18.500 10C18.700 14 19.600 15.600 21.300 17.400H2.700C4.400 15.600 5.300 14 5.500 10C5.700 6 7.400 2.600 12 2.600Z')
    p.half(disc(12, 20, 2.5)); p.fill(disc(12, 2.4, 1.5))
    p.cutline(arc(12, 10.5, 3.6, 200, 60), 1.4)


@icon('machine_box')
def _(p):
    # a box with its lid up, a crank, and a note coming out
    p.fill(box(3, 14, 15.600, 8, 1.2)); p.line('M18.600 18H21.600V14.600', 1.7); p.fill(disc(21.6, 13.6, 1.5))
    p.half(box(5.4, 16.4, 10.800, 3.200, .5), .0)
    p.line('M9.400 10.400V3.400L16 1.900V8.900', 1.9); p.fill(disc(7.8, 10.4, 2.4)); p.fill(disc(14.4, 8.9, 2.4))


@icon('machine_loom')
def _(p):
    # threads hanging from the beam, half of them cloth already, and the shuttle going across
    p.fill(box(1.800, 1.800, 20.400, 3.200, .8))
    for i in range(5): p.line(f'M{4.6 + 3.7 * i:.1f} 4V13', 1.300)
    p.fill(box(3.6, 16.200, 16.800, 6, .5))
    for x in (7.4, 12, 16.6): p.cutline(f'M{x} 16V22.400', .9)
    p.cutline('M3 19.200H21', .9)
    shuttle = move('M1.500 12C6 7.600 18 7.600 22.500 12C18 16.400 6 16.400 1.500 12Z', turn=-14, about=(12, 12), dy=-.6)
    p.cut(shuttle); p.fill(move('M3 12C7 8.900 17 8.900 21 12C17 15.100 7 15.100 3 12Z', turn=-14, about=(12, 12), dy=-.6)); p.cut(move(box(9, 11.1, 6, 1.800, .9), turn=-14, about=(12, 12), dy=-.6))


# ------------------------------------------------------------ elements

@icon('element_fire')
def _(p):
    p.fill(FLAME); p.half('M12.300 12.200C12.700 14 15.300 15 15.300 17.500A3.300 3.200 0 0 1 8.700 17.500C8.700 16 9.500 15.200 10.200 14.600C10.500 15.200 10.900 15.500 11.400 15.600C11.200 14.300 11.500 13 12.300 12.200Z', .15)


@icon('element_ice')
def _(p):
    for k in range(3): p.line(move('M12 2.600V21.400', turn=60 * k), 2.2)
    for k in range(6): p.fill(move(poly([(12, 1.7), (14.3, 4.5), (12, 7.3), (9.7, 4.5)]), turn=60 * k), .35)
    p.over(ngon(6, 12, 12, 3.3), .75); p.cut(ngon(6, 12, 12, 1.5))


@icon('element_nature')
def _(p):
    p.fill(LEAF); p.line('M3.200 21.500L6.300 17.800', 2.3); p.cutline('M7 17.200C9.500 13.400 12.500 10.400 16.600 7.600', 1.45)
    p.cutline('M11.300 12.100V8.700M9 14.700L13.900 14.900', 1.2)


@icon('element_electric')
def _(p): p.fill(BOLT)


@icon('element_dark')
def _(p): p.fill(move(MOON, -.8, .6)); p.fill(spark(17.6, 6.4, 4.5, .36), .2)


@icon('element_light')
def _(p):
    p.fill(disc(12, 12, 4.6), 0)
    for k in range(8): p.fill(move(poly([(10.6, 5.3), (13.4, 5.3), (12, 1.6 if k % 2 == 0 else 2.7)]), turn=45 * k), .45)


@icon('element_earth')
def _(p):
    p.half('M13.500 20.500L18 10L22.700 20.500Z'); p.over('M1.500 20.500L9.700 3.800L17.700 20.500Z', .9)
    p.half('M9.700 4L13.300 11.600L11.300 13.300L9.500 11.200L7.500 13L6 11.500Z', .1)


@icon('element_water')
def _(p): p.fill(DROP); p.cutline('M8.300 14.700A3.900 3.900 0 0 0 11.700 18.700', 1.7)


@icon('element_metal')
def _(p):
    p.fill(ngon(6, 12, 12, 10.2, 30)); p.half(poly([(12, 12), (17.1, 3.17), (22.2, 12)]), 0); p.half(poly([(12, 12), (1.8, 12), (6.9, 20.8)]), 0)
    p.cut(disc(12, 12, 5.5)); p.line(disc(12, 12, 4.7), 1.8)


def ingot(p, x, y, w=9., h=5.2):
    """x, y is the middle of the foot."""
    t = 1.5
    p.over(poly([(x - w / 2, y), (x - w / 2 + t, y - h), (x + w / 2 - t, y - h), (x + w / 2, y)]), .8, .4)
    p.half(poly([(x - w / 2 + t + .8, y - h + .9), (x + w / 2 - t - .8, y - h + .9), (x + w / 2 - t - .4, y - h + 2), (x - w / 2 + t + .4, y - h + 2)]), .1)


@icon('element_gold')
def _(p): ingot(p, 6.45, 20.2, 9.6, 6.4); ingot(p, 17.55, 20.2, 9.6, 6.4); ingot(p, 12, 11.3, 9.6, 6.4)


def skull_face(p, dx=0, dy=0, s=1.):
    m = lambda d: move(d, dx, dy, s)
    p.cut(m(disc(8.4, 11, 2.5, 2.7))); p.cut(m(disc(15.6, 11, 2.5, 2.7))); p.cut(m('M12 13.300L13.200 15.900H10.800Z'), .2 * s)


@icon('element_poison')
def _(p):
    # a skull that drips
    p.fill('M12 1.800C6.900 1.800 3.200 5.200 3.200 9.800C3.200 12.500 4.500 14.600 6.500 15.900V18.600H17.500V15.900C19.500 14.600 20.800 12.500 20.800 9.800C20.800 5.200 17.100 1.800 12 1.800Z')
    skull_face(p, 0, -.9)
    p.line('M7.400 18V21.300M12 18V19.800M16.600 18V22', 2.5); p.cut(box(9.0, 17.6, 1.35, 5)); p.cut(box(13.65, 17.6, 1.35, 5))


@icon('element_wind')
def _(p):
    p.line('M2.200 9.300H14.200A3.300 3.300 0 1 0 10.900 6', 2.5); p.line('M4.200 14.300H18.300A3.200 3.200 0 1 1 15.100 17.500', 2.5); p.line('M2.200 19H9', 2.4, TONE)


@icon('element')
def _(p):
    # fire, drop, leaf and bolt, one to a corner
    p.fill(move(FLAME, -6.2, -6, .46), .3); p.fill(move(BOLT, 6.2, -6, .47), .35)
    p.fill(move(LEAF, -6.2, 6, .5), .3); p.line('M2.500 21.300L4.600 18.900', 1.3); p.cutline('M4.700 19.300L8.500 15.500', 1.); p.fill(move(DROP, 6.2, 6.1, .47), .3)


# ------------------------------------------------------------ statuses

@icon('status_burn')
def _(p): p.fill(move(FLAME, 0, -2.2, .78)); p.half(move('M12.300 12.200C12.700 14 15.300 15 15.300 17.500A3.300 3.200 0 0 1 8.700 17.500C8.700 16 9.500 15.200 10.200 14.600C10.500 15.200 10.900 15.500 11.400 15.600C11.200 14.300 11.500 13 12.300 12.200Z', 0, -2.4, .8), 0); p.line('M4 21H20', 2.6)


@icon('status_freeze')
def _(p):
    p.half(box(2.6, 2.6, 18.8, 18.8, 3), 0); p.line(box(2.8, 2.8, 18.4, 18.4, 3), 2.1)
    p.over(move(MONSTER, 0, .9, .56), .8, .3); p.cut(disc(9.6, 13.4, 1.2)); p.cut(disc(14.4, 13.4, 1.2))
    p.cutline('M5.800 9.200L9 6', 1.1)


@icon('status_slow')
def _(p):
    p.line('M2.700 19.600H17.500C20.200 19.600 21 17.800 21 15.500V11.500', 3.1); p.line('M19.700 10L18.200 6.300M21.300 10L22.300 6.300', 1.4)
    p.over(disc(9.7, 11.8, 6.7), .9, 0); p.cutline('M9.900 12.200A1.700 1.700 0 1 1 11.400 10.300C12.900 12.600 11.400 15.600 8.800 15.600A4.400 4.400 0 0 1 4.900 11', 1.35)


@icon('status_poison')
def _(p):
    p.fill(move(DROP, -2.2, 1.9, .84)); p.cut(disc(8, 16.7, 1.7)); p.cut(disc(12.1, 13.2, 1.15))
    p.fill(disc(18.7, 9.4, 2.4), 0); p.cut(disc(18.7, 9.4, .9)); p.fill(disc(16.4, 3.9, 1.6), 0)


@icon('status_stun')
def _(p):
    p.line(disc(12, 14, 9, 5.2), 1.9, TONE)
    for x, y, r in ((4.6, 13.6, 4.), (19.4, 13.6, 4.), (12, 7.6, 5.4)): p.over(star(5, x, y, r, r * .46), .7, .45)


@icon('status_paralyse')
def _(p): p.line(disc(12, 12, 8.8), 2.4); p.over(move(BOLT, s=.86), 1.1)


@icon('status_knockback')
def _(p):
    p.fill(box(2.4, 3.2, 2.2, 17.6, .3)); p.line('M8 12H15.500', 3.3); p.fill('M14 6.300L21.300 12L14 17.700Z')
    p.line('M8 6.600H10.500M8 17.400H10.500', 2.1, TONE)


EYE = 'M1.800 12C4.300 7.600 7.800 5.200 12 5.200C16.200 5.200 19.700 7.600 22.200 12C19.700 16.400 16.200 18.800 12 18.800C7.800 18.800 4.300 16.400 1.800 12Z'


def eye(p, dx=0, dy=0, s=1.):
    p.fill(move(EYE, dx, dy, s)); p.cut(move(disc(12, 12, 4.5), dx, dy, s)); p.fill(move(disc(12, 12, 2.4), dx, dy, s), 0)


@icon('status_blind')
def _(p): eye(p); p.overline('M4.500 20L19.500 4', 2.6, 1.2)


@icon('status_confuse')
def _(p):
    pts = []
    for i in range(0, 66):
        a, r = i / 65 * 2.55 * 2 * math.pi, .5 + 9. * i / 65
        pts.append((12.2 + r * math.sin(a + 2.2), 12 - r * math.cos(a + 2.2)))
    p.line(poly(pts, False), 2.5)


def bubble(p): p.fill('M5.500 3.500H18.500A3.500 3.500 0 0 1 22 7V13A3.500 3.500 0 0 1 18.500 16.500H12.500L7 21V16.500H5.500A3.500 3.500 0 0 1 2 13V7A3.500 3.500 0 0 1 5.500 3.500Z')


@icon('status_silence')
def _(p): bubble(p); p.overline('M5.300 2.300L20.300 20.300', 2.6, 1.3)


@icon('status_weak')
def _(p):
    # the blade has snapped: a jagged stump, and the point falling away
    p.fill('M6.700 13.300L11.600 8.400L12.300 10.700L14 10.200L14.200 12.500L15.600 12.400L10.700 17.300Z', .3)
    p.line('M4.200 12.500L11.500 19.800', 2.5); p.line('M7 17L3.700 20.300', 3)
    p.fill(move('M21.500 2.500L20.700 7.300L18.600 9.400L17.900 7.600L16.200 7.900L15.900 5.700L14.500 5.500L16.700 3.300Z', .6, -.2, turn=24, about=(18, 6)), .3)
    p.line('M19.300 14.200L20.700 15.200M16.700 17.300L17.400 19', 1.7, TONE)


@icon('status_charm')
def _(p): p.fill(move(HEART, -2.4, 1.8, .82)); p.over(move(HEART, 6.2, -5.6, .42), 1., .3); p.cutline('M5.300 11.800A3.200 3.200 0 0 1 7.700 8.500', 1.4)


@icon('status_curse')
def _(p):
    p.line(poly([(12, 3.2), (21.6, 20.2), (2.4, 20.2)]), 2.5); p.fill(move(EYE, 0, 2.7, .53), .2); p.cut(disc(12, 14.7, 2.25)); p.fill(disc(12, 14.7, 1.15), 0)


# ------------------------------------------------------------ forges

@icon('forge')
def _(p): anvil(p, .4)


@icon('forge_foundry')
def _(p):
    p.fill(move(ANVIL, -.2, 3.7, .84))
    p.over(poly([(12.2, 5.2), (20.6, 1.9), (21.3, 3.6), (12.9, 6.9)]), .9, .1); p.over(move(box(6.4, 2.4, 5.2, 7.2, .5), turn=-21, about=(9, 6)), .8, .35)
    p.line('M3.200 5L2.500 3.300M4.300 8.200L2.600 8.200', 1.6, TONE)


def small_gem(p, x, y, s): p.fill(poly([(x, y - 3.6 * s), (x + 2.7 * s, y), (x, y + 3.6 * s), (x - 2.7 * s, y)]), .35)


@icon('forge_attunement')
def _(p):
    small_gem(p, 12, 5.3, 1.05); small_gem(p, 4.6, 9, .82); small_gem(p, 19.4, 9, .82)
    p.fill(poly([(5.5, 14.2), (18.5, 14.2), (16.4, 17), (7.6, 17)])); p.half(box(9.4, 17.2, 5.2, 2.6), 0); p.fill(box(5, 19.4, 14, 2.1), .4)


@icon('forge_architect')
def _(p):
    p.fill('M2.600 5.200V20.800H18.200Z'); p.cut('M6.500 13V17H10.500Z', .3); p.cutline('M7.500 21.300V20M10.700 21.300V20M13.900 21.300V20', .9, 'butt')
    q = lambda d: move(d, 3.6, .1, .92, turn=42)
    p.over(q(join(box(10.2, 6.4, 3.8, 10.6), 'M10.200 17H14L12.100 20.800Z', box(10.2, 2.2, 3.8, 5))), .9, .35); p.cutline(q('M9.500 5.300H14.700'), 1.05); p.cutline(q('M9.500 17H14.700'), 1.)


@icon('forge_gemcutter')
def _(p):
    # a round stone from above: table, star facets, girdle
    p.fill(ngon(8, 12, 12, 10.2, 22.5)); inner = [(12 + 4.9 * math.sin(math.radians(45 * i + 22.5)), 12 - 4.9 * math.cos(math.radians(45 * i + 22.5))) for i in range(8)]
    outer = [(12 + 10.6 * math.sin(math.radians(45 * i + 22.5)), 12 - 10.6 * math.cos(math.radians(45 * i + 22.5))) for i in range(8)]
    for i in range(0, 8, 2): p.half(poly([inner[i], outer[i], outer[(i + 1) % 8], inner[(i + 1) % 8]]), .1)
    p.cutline(poly(inner), 1.25)
    for a, b in zip(inner, outer): p.cutline(poly([a, b], False), .95)


@icon('forge_treasury')
def _(p):
    p.fill('M2.800 10.200V8.300C2.800 5.500 4.900 3.600 7.500 3.600H16.500C19.100 3.600 21.200 5.500 21.200 8.300V10.200Z'); p.fill(box(2.8, 12.4, 18.4, 8))
    p.cut(box(6.2, 3, 1.15, 18)); p.cut(box(16.65, 3, 1.15, 18)); p.over(box(9.9, 9.1, 4.2, 5.4, .8), 1., .3); p.cut(disc(12, 11.9, .95))


@icon('forge_runeforge')
def _(p):
    p.fill('M9 2.300L16.500 3.200L18.700 8L17.900 18.500L15.500 21.700H7.500L5.200 18L4.600 8.500Z'); p.cutline('M9.500 6.800V17.300M9.500 7.300L13.900 10.200L9.500 13.200L14 17.300', 1.7)
    p.over(spark(19.4, 5, 3.8, .36), .8, .15); p.fill(spark(20.6, 13.3, 2.3, .4), .1)


@icon('rune')
def _(p): p.fill(ngon(8, 12, 12, 10.2, 22.5, 10.4)); p.half(ngon(8, 12, 12, 7.6, 22.5, 7.8), 0); p.fill(ngon(8, 12, 12, 6.3, 22.5, 6.5), 0); p.cutline('M11 7.400V16.600M11 8L14.300 10.500L11 13', 1.7)


FLASK = 'M9.300 3V9.200L3.700 18.200C2.700 19.900 3.800 21.500 5.600 21.500H18.400C20.200 21.500 21.300 19.900 20.300 18.200L14.700 9.200V3Z'


@icon('forge_research')
def _(p):
    p.half(FLASK, .1); p.line(FLASK, 2.); p.line('M8 2.700H16', 2.5); p.clip(FLASK); p.fill('M4 14.800C7 13.300 9.500 16.300 12.500 15C15 13.900 17 14 21 15.300V22H3Z', 0); p.unclip()
    p.cut(disc(9.3, 18.3, 1.05)); p.cut(disc(13.6, 17.6, .8)); p.fill(disc(12.3, 11.7, .9), 0)


@icon('forge_sanctum')
def _(p):
    p.fill('M12 2L21.800 7.800V9.600H2.200V7.800Z'); p.cut(poly([(12, 4.3), (13.7, 6.6), (12, 8.4), (10.3, 6.6)]))
    for x in (3.6, 17.6): p.fill(box(x, 11.6, 2.8, 6.4), .2)
    p.half(poly([(12, 11.1), (14.6, 13.8), (13.6, 18), (10.4, 18), (9.4, 13.8)]), .3); p.fill(box(2.4, 19.8, 19.2, 1.9), .4)


@icon('forge_champion')
def _(p):
    p.fill(move(CROWN, 0, -6.4, .62), .3); gem_side(p, 0, 4.6, .72)


@icon('forge_starchart')
def _(p):
    pts = [(4.2, 17.6), (8.2, 10.4), (13.6, 13.2), (19.6, 5.4)]
    p.line('M4.200 17.600L8.200 10.400L13.600 13.200L19.600 5.400', 1.3, TONE)
    for (x, y), r in zip(pts, (3.1, 3.7, 3.3, 4.4)): p.over(spark(x, y, r, .4), .7, .1)
    p.fill(disc(17.8, 18.4, 1.2), 0); p.fill(disc(4.6, 5, 1.), 0)


@icon('forge_crucible')
def _(p):
    p.fill('M3.400 9.600H20.600L18 19.200C17.700 20.500 16.700 21.300 15.400 21.300H8.600C7.300 21.300 6.300 20.500 6 19.200Z', .4); p.half(box(2.2, 6.9, 19.6, 2.4), 0)
    p.over(move(DROP, 0, -6.6, .46), .9, .2); p.cutline('M7.600 12.400L8.700 17.800', 1.3)


@icon('forge_dawn')
def _(p):
    p.fill('M5.200 16.200A6.800 6.800 0 0 1 18.800 16.200Z', .2); p.fill(box(1.8, 18, 20.4, 2.2), .4)
    p.line('M12 6.400V2.600M5.100 9.200L2.500 6.600M18.900 9.200L21.500 6.600', 2.3)


@icon('valor')
def _(p):
    p.half('M7.600 1.800H11.200L13.600 9.200H10Z', 0); p.half('M16.400 1.800H12.800L10.400 9.200H14Z', 0); p.fill(disc(12, 15.2, 6.8)); p.cut(star(5, 12, 15.4, 4.2, 1.9))


@icon('essence')
def _(p): p.fill(DROP); p.cut(spark(12, 14.8, 4.3, .34))


@icon('dawnlight')
def _(p):
    p.fill(disc(12, 12, 4.7))
    for i in range(8): p.fill(poly([(12 + r * math.sin(math.radians(45 * i + a)), 12 - r * math.cos(math.radians(45 * i + a))) for r, a in ((6.4, -13), (10.6 if i % 2 == 0 else 9., 0), (6.4, 13))]), .3)


# ------------------------------------------------------------ numbers on a gem

def sword(p, dx=0, dy=0, s=1.):
    p.fill(move(SWORD, dx, dy, s)); p.half(move('M20.900 3.100L20.700 7.300L10.700 17.300L8.700 15.300Z', dx, dy, s), 0)
    p.line(move('M4.200 12.500L11.500 19.800', dx, dy, s), 2.5 * s); p.line(move('M7 17L3.700 20.300', dx, dy, s), 3 * s); p.cutline(move('M8.100 13.500L10.500 15.900', dx, dy, s), .01)


@icon('attack')
def _(p): sword(p)


@icon('attack_speed')
def _(p):
    for x in (2.6, 11.8): p.fill(poly([(x, 4.6), (x + 8.9, 12), (x, 19.4), (x + 2.9, 12)]), .5)


@icon('speed')
def _(p): p.fill('M3 5L11.500 12L3 19Z', .7); p.fill('M12.700 5L21.200 12L12.700 19Z', .7)


@icon('range')
def _(p): p.half(disc(12, 12, 8.6), 0); p.line(disc(12, 12, 8.9), 2.3); p.over(disc(12, 12, 2.8), 1.2, 0)


@icon('crit')
def _(p):
    p.line(disc(12, 12, 6.7), 2.3); p.fill(disc(12, 12, 1.9), 0)
    for k in range(4): p.overline(move('M12 2V6.600', turn=90 * k), 2.4, 0)


@icon('crit_damage')
def _(p):
    pts = [(12, .9), (14.5, 6.8), (20.6, 4), (18.3, 9.9), (23, 13), (17.3, 14.6), (18.6, 21), (13.2, 17.7), (9.7, 23), (8.4, 17.3), (2.4, 18.6), (5.5, 13.5), (1, 9.6), (6.9, 8.9), (5.6, 3.3), (10, 6.6)]
    p.fill(poly(pts), .4); p.half(move(poly(pts), 0, 0, .42), .1); p.cutline(move(poly(pts), 0, 0, .52), 1.)


@icon('dps')
def _(p):
    for x, y, a in ((3.8, 14.6, TONE), (9.3, 10.8, 1), (14.8, 7.2, 1), (20.3, 3.6, 1)): p.line(f'M{x} 20.200V{y}', 3.6, a)


CORE = [(12, 1.7), (18.8, 7.6), (16.6, 17), (12, 22.3), (7.4, 17), (5.2, 7.6)]


@icon('core')
def _(p):
    p.fill(poly(CORE)); p.half(poly([(12, 7.6), (18.8, 7.6), (16.6, 17), (12, 22)]), 0); p.half(poly([(5.4, 7.4), (12, 1.9), (9, 7.4)]), 0)
    p.cutline('M4.800 8.200L9.200 8.200L12 9.800L14.800 8.200L19.200 8.200', 1.); p.cutline('M12 9.800V22.500', 1.)


@icon('hit')
def _(p):
    p.fill(move('M21.500 2.500L20.700 7.300L13.700 14.300L9.700 10.300L16.700 3.300Z', -.0, .0)); p.half('M20.900 3.100L20.700 7.300L13.700 14.300L11.700 12.300Z', 0)
    p.fill(star(8, 7.2, 16.8, 5.8, 2.7, 10), .3); p.cut(disc(7.2, 16.8, 1.2)); p.line('M15.800 17.200L18.200 18.200M14.300 20.300L15.300 21.600M3 9.300L4.300 10.600', 1.7)


@icon('shield')
def _(p): p.fill(SHIELD); p.half('M12 5.100L17.700 7V11.300C17.700 14.800 15.500 17.400 12 19V5.100Z', 0); p.cutline('M12 4.500V19.500', .01)


@icon('level')
def _(p): p.line('M4.500 12.300L12 5L19.500 12.300', 3.5); p.line('M4.500 20L12 12.700L19.500 20', 3.5)


# ------------------------------------------------------------ running the game

@icon('freeze')
def _(p): snow(p)


@icon('play')
def _(p): p.fill('M6.700 4L20 12L6.700 20Z', 1.7)


@icon('retry')
def _(p): p.line(arc(12, 12.6, 7.8, 40, 268), 2.9); p.fill(poly([(13.2, .9), (13.2, 8.7), (6.6, 4.8)]), .5)


@icon('push')
def _(p): p.fill('M12 2.600L20.800 12H15.800V21H8.200V12H3.200Z', .6)


@icon('farm')
def _(p): chase(p)


@icon('reroll')
def _(p):
    chase(p, 9., 2.2, 2.9); p.fill(box(7.4, 7.4, 9.2, 9.2, 2), 0)
    for x, y in ((9.9, 9.9), (14.1, 14.1), (12, 12)): p.cut(disc(x, y, .95))


@icon('rock')
def _(p):
    p.fill('M7.200 5.200L14.200 3.400L20.600 9.700L22 17.200L18.600 20.400H4.400L1.900 16.300L3.500 9.500Z'); p.half('M14.200 3.600L20.500 9.800L16 12.300L11.700 8.800Z', 0); p.half('M2.200 16.200L7.200 13.500L10.500 20.300H4.500Z', 0)
    p.cutline('M7.500 5.500L11.700 8.900L16 12.300L20.800 9.600M16 12.300L15.200 20.300', .95)


@icon('place')
def _(p): p.fill('M12 1.900A7.500 7.500 0 0 1 19.500 9.400C19.500 14.500 12 22 12 22S4.500 14.500 4.500 9.400A7.500 7.500 0 0 1 12 1.900Z'); p.cut(disc(12, 9.4, 3.2))


@icon('slot')
def _(p):
    # an empty plinth: where the gem would float is only outlined
    for k in range(4): p.line(move(poly([(12, 2.6), (16.8, 7.4)], False), turn=0) if k == 0 else (poly([(16.8, 7.4), (12, 12.2)], False) if k == 1 else (poly([(12, 12.2), (7.2, 7.4)], False) if k == 2 else poly([(7.2, 7.4), (12, 2.6)], False))), 1.7, TONE)
    p.cutline('M12 2.600L16.800 7.400', .01)
    p.fill(poly([(5.8, 14.6), (18.2, 14.6), (16.6, 17.2), (7.4, 17.2)])); p.fill(box(4, 19.3, 16, 2.2), .45)


@icon('storage')
def _(p): p.fill(box(2.4, 4, 19.2, 4.2), .5); p.fill(box(3.8, 10.3, 16.4, 10), .5); p.cut(box(8.7, 12.4, 6.6, 2.3, .9))


@icon('gem')
def _(p): gem_side(p, 0, -.4)


@icon('fuse')
def _(p):
    p.line('M5.400 9.500C5.800 12.600 7 13.900 9 14.700M18.600 9.500C18.200 12.600 17 13.900 15 14.700', 1.9, TONE)
    for x in (5.4, 18.6): p.over(diamond(x, 5.8, 3.4, 4.1), .7, .4)
    p.over(diamond(12, 15.7, 5.4, 6.2), 1., .4); p.half(poly([(12, 9.2), (17.7, 15.7), (12, 22.3)]), 0); p.fill(spark(12, 5.7, 2.3, .4), .1)


@icon('goals')
def _(p): p.line('M5 3V21.500', 2.6); p.fill('M7.300 3.600C10.500 2.200 13 5.200 20.700 3.600L17.900 8.500L20.700 13.500C13 15 10.500 12 7.300 13.500Z')


# ------------------------------------------------------------ marks

@icon('menu')
def _(p): p.line('M4.200 6H19.800M4.200 12H19.800M4.200 18H19.800', 3.1)


@icon('close')
def _(p): p.line('M5.500 5.500L18.500 18.500M18.500 5.500L5.500 18.500', 3.7)


@icon('back')
def _(p): p.line('M15.200 4.500L7.700 12L15.200 19.500', 3.7)


@icon('arrow_right')
def _(p): p.line('M8.800 4.500L16.300 12L8.800 19.500', 3.7)


@icon('check')
def _(p): p.line('M3.900 12.800L9.500 18.300L20.100 6.600', 3.8)


@icon('alert')
def _(p): p.fill('M12 3.200L22 20.500H2Z', 1.); p.cutline('M12 9.300V14', 2.3); p.cut(disc(12, 17.6, 1.35))


@icon('help')
def _(p): p.line('M7.600 7.900A4.500 4.500 0 1 1 13.900 12C12.600 12.700 12 13.400 12 15', 3.2); p.fill(disc(12, 20.1, 2), 0)


def padlock(p, open_=False):
    p.line('M7.600 10V7.200A4.400 4.400 0 0 1 16 5.300' if open_ else 'M7.600 11V7.400A4.400 4.400 0 0 1 16.400 7.400V11', 2.5)
    p.fill(box(4.8, 10.6, 14.4, 10.6, 1.2)); p.cut(disc(12, 14.7, 1.75)); p.cutline('M12 15.500V18', 1.6)


@icon('lock')
def _(p): padlock(p)


@icon('unlock')
def _(p): padlock(p, True)


@icon('scrap')
def _(p):
    p.fill('M5.300 9H18.700L17.500 21.300H6.500Z'); p.fill(box(3.4, 4.7, 17.2, 2), .5); p.line('M9.300 3.700V2.700H14.700V3.700', 2.)
    p.cutline('M9.700 11.800L10.100 18.400M14.300 11.800L13.900 18.400', 1.4)


@icon('clock')
def _(p): p.half(disc(12, 12, 8.4), 0); p.line(disc(12, 12, 8.7), 2.5); p.line('M12 6.900V12.300L15.600 14.500', 2.3)


# ------------------------------------------------------------ places and books

def folded_map(p):
    p.fill('M2.600 5.600L8 3.200V18.400L2.600 20.800Z', .4); p.half('M9.300 3.200L14.700 5.600V20.800L9.300 18.400Z', .4); p.fill('M16 5.600L21.400 3.200V18.400L16 20.800Z', .4)


@icon('travel')
def _(p):
    folded_map(p); p.cut(disc(5.5, 16, 1.5)); p.cutline('M7.200 13.500C8.500 11.500 10 12.500 12 13.500C14 14.500 15 13.500 16.500 12', 1.45)
    p.cutline('M17 6.700L20.200 9.900M20.200 6.700L17 9.900', 1.45)


@icon('map')
def _(p): folded_map(p); p.over(move('M12 1.900A7.500 7.500 0 0 1 19.500 9.400C19.500 14.500 12 22 12 22S4.500 14.500 4.500 9.400A7.500 7.500 0 0 1 12 1.900Z', 0, -2.7, .58), 1.05, .3); p.cut(disc(12, 7.9, 1.75))


@icon('zone')
def _(p): p.line('M12 3V21.500', 2.7); p.over('M4.500 4H17.300L20.800 6.700L17.300 9.400H4.500Z', .8, .4); p.over('M19.500 11.500H6.700L3.200 14.100L6.700 16.700H19.500Z', .8, .4)


@icon('stage')
def _(p):
    p.line('M2 7.500H22', 1.5, TONE); p.line('M2 16.500H22', 1.5, TONE)
    for x in (4.2, 9.1, 14): p.over(disc(x, 7.5, 2.15), .45, 0)
    p.over(disc(20, 7.5, 2.15), .45, 0)
    p.over(disc(4.2, 16.5, 2.15), .45, 0); p.over(disc(10.4, 16.5, 2.15), .45, 0); p.over(disc(18.6, 16.5, 3.5), .55, 0); p.cut(disc(18.6, 16.5, 1.2))


@icon('round')
def _(p): loop(p, 2.7, 8., 30, 288, 3.6); p.fill(disc(12, 12.4, 3.3), 0)


@icon('collection')
def _(p):
    p.line(box(2.6, 2.6, 18.8, 18.8, 2.6), 2.); p.half(box(11.3, 3.6, 1.4, 16.8), 0); p.half(box(3.6, 11.3, 16.8, 1.4), 0)
    p.fill(ngon(6, 7.4, 7.4, 2.7), .2); p.fill(poly([(16.6, 4.5), (19.2, 7.4), (16.6, 10.3), (14, 7.4)]), .2); p.fill(box(5.1, 14.6, 4.6, 4, .3), .3); p.fill('M16.600 13.700L19.300 18.700H13.900Z', .25)


def monster(p, slant=True, fangs=True):
    p.fill(MONSTER); eyes(p, 2.3, 12.5, 4.1, slant)
    if fangs: p.cut('M7.500 16.700H16.500L15.300 19.200L13.600 17.800L12 19.300L10.400 17.800L8.700 19.200Z', .1)


@icon('bestiary')
def _(p): monster(p)


@icon('kill')
def _(p):
    p.fill(MONSTER)
    for x in (7.9, 16.1): p.cutline(f'M{x - 1.7} 10.700L{x + 1.7} 14.100M{x + 1.7} 10.700L{x - 1.7} 14.100', 1.55)
    p.cutline('M8.700 18.200C10.500 16.700 13.500 16.700 15.300 18.200', 1.55)


@icon('special')
def _(p): p.fill(MONSTER); p.cutline('M9.300 11.400A2.800 2.800 0 1 1 13.200 14C12.400 14.400 12 14.800 12 15.700', 1.85); p.cut(disc(12, 18.5, 1.15))


@icon('book')
def _(p):
    p.fill('M11.200 6C8.700 4.300 5.500 3.900 2.200 4.300V18.600C5.500 18.200 8.700 18.700 11.200 20.300Z', .4); p.fill('M12.800 6C15.300 4.300 18.500 3.900 21.800 4.300V18.600C18.500 18.200 15.300 18.700 12.800 20.300Z', .4)
    p.cutline('M15.700 7.800L15 15.700M18 7.400L17.300 15.300M20.200 7.500L19.600 14.200', 1.15); p.half('M4.500 8.300C6.300 8.300 7.700 8.600 9.200 9.300V10.600C7.700 9.900 6.300 9.700 4.500 9.700Z', 0); p.half('M4.500 12.300C6.300 12.300 7.700 12.600 9.200 13.300V14.600C7.700 13.900 6.300 13.700 4.500 13.700Z', 0)


@icon('settings')
def _(p):
    p.fill(disc(12, 12, 7.2), 0)
    for k in range(8): p.fill(move(poly([(10.1, 5.5), (10.7, 1.9), (13.3, 1.9), (13.9, 5.5)]), turn=45 * k), .3)
    p.cut(disc(12, 12, 3.3))


@icon('music')
def _(p): p.line('M8.600 17.500V5.600L19.600 3.200V15.200', 2.3); p.fill('M8.600 4.700L19.600 2.300V6.200L8.600 8.600Z', .4); p.fill(move(disc(6.3, 18, 3.3, 2.6), turn=-14, about=(6.3, 18)), 0); p.fill(move(disc(17.3, 15.8, 3.3, 2.6), turn=-14, about=(17.3, 15.8)), 0)


@icon('sound')
def _(p): p.fill('M2.700 9H6.500L12 4.300V19.700L6.500 15H2.700Z', .6); p.line('M15.500 8.800A4.600 4.600 0 0 1 15.500 15.200', 2.2); p.line('M18.500 5.600A9 9 0 0 1 18.500 18.400', 2.2)


# ------------------------------------------------------------ who and what

def crown(p, dx=0, dy=0, s=1.):
    p.fill(move(CROWN, dx, dy, s)); p.fill(move(box(3.3, 20.1, 17.4, 1.5), dx, dy, s), .45)
    for x, y in ((1.9, 6.6), (12, 3.2), (22.1, 6.6)): p.fill(move(disc(x, y, 1.5), dx, dy, s), .1)


@icon('boss')
def _(p): crown(p, 0, .2, .96); p.half(poly([(12, 11.2), (14, 14), (12, 16.8), (10, 14)]), .1)


@icon('skull')
def _(p): p.fill(SKULL); skull_face(p); p.cutline('M10.200 18.700V21.500M13.800 18.700V21.500', 1.25)


@icon('elite')
def _(p):
    p.fill(move(SKULL, -1.7, 1.9, .85)); skull_face(p, -1.7, 1.9, .85); p.cutline('M8.800 19.500V22M11.800 19.500V22', 1.1)
    p.over(star(5, 18, 6, 5., 2.3), .9, .35)


@icon('wing')
def _(p):
    w = 'M10.900 19.200C10.700 14.500 10.300 9.500 7.300 6.800C5.500 5.200 3.300 4.500 1.400 4.400C1.600 7 2.300 8.600 3.300 9.700C3 11.500 3.700 13 5 13.900C4.900 15.700 6 17 7.300 17.400C8 18.600 9.300 19.200 10.900 19.200Z'
    for q in (w, move(w, sx=-1)): p.fill(q, .35)
    for q in ('M3.900 9.700C5.500 10 7 10.500 8.200 11.500M5.500 13.900C6.700 13.900 7.900 14.200 9 15', ): p.cutline(q, 1.05); p.cutline(move(q, sx=-1), 1.05)


@icon('daily')
def _(p): sheet(p); p.over(move(poly(CUT), 0, 2.5, .47), .01, .3); p.cutline('M6.800 13.900H17.200', .75)


def sheet(p):
    p.half(box(3, 9.4, 18, 11.8, 1), .3); p.line(box(3.4, 5.2, 17.2, 15.6, 1.6), 2.1); p.fill(box(3.4, 5.2, 17.2, 3.7, .6), .3); p.overline('M7.800 2.600V5.800M16.200 2.600V5.800', 2.1, .8)


@icon('calendar')
def _(p):
    sheet(p)
    for x in (7.5, 12, 16.5):
        for y in (12.8, 17): p.fill(box(x - 1.15, y - 1.15, 2.3, 2.3, .4), 0)


@icon('streak')
def _(p): p.fill(FLAME); p.cut(disc(12, 15.6, 4)); p.fill(disc(12, 15.6, 2.5), 0)


@icon('quest')
def _(p):
    p.fill('M6.500 3H18.500V18H6.500Z', .3); p.line('M6.300 4.900A1.900 1.900 0 1 0 4.400 6.800H6.500', 2.); p.fill(box(4.6, 17.6, 16.2, 3.2, 1.6), .2)
    p.cutline('M9.300 7.400H15.700M9.300 10.700H15.700M9.300 14H13', 1.35); p.cutline('M7.500 17.200H21', .01); p.half(box(4.6, 17.6, 16.2, 3.2, 1.6), .2)


@icon('offline')
def _(p):
    p.fill(move('M20.600 14.700A9.600 9.600 0 1 1 9.300 3.400A8 8 0 0 0 20.600 14.700Z', -.7, .9, .96)); p.over(disc(17.2, 7.2, 4.5), 1.1, 0); p.cut(poly([(17.2, 4.7), (19.2, 7.2), (17.2, 9.7), (15.2, 7.2)]))


@icon('achievement')
def _(p):
    p.half('M7.500 13L5.200 21.500L9.300 20L11.700 22.500L12.500 14Z', .3); p.half('M16.500 13L18.800 21.500L14.700 20L12.300 22.500L11.500 14Z', .3)
    p.over(minus(star(12, 12, 9, 7.6, 6.3), disc(0, 0, .1)), .8, .45); p.cut(disc(12, 9, 4.6)); p.fill(star(5, 12, 9.2, 3.5, 1.6), .15)


@icon('trophy')
def _(p):
    p.line('M7 5.300H3.200C3.200 9.100 4.900 11.400 8 11.800M17 5.300H20.800C20.800 9.100 19.100 11.400 16 11.800', 1.9); p.fill('M7 3H17V8.500C17 12 15 14.500 12 14.500C9 14.500 7 12 7 8.500Z')
    p.fill(box(10.9, 14.5, 2.2, 3.6), .1); p.fill(box(7.4, 18.8, 9.2, 2.3), .45); p.half('M12.800 4.600H15.400V8.500C15.400 10.700 14.500 12.200 12.800 12.700Z', 0)


@icon('star')
def _(p): p.fill(star(5, 12, 12.9, 10.6, 4.9), .7)


@icon('heart')
def _(p): p.fill(HEART); p.cutline('M5.500 8.900A3 3 0 0 1 7.800 6.100', 1.55)


# ------------------------------------------------------------ one for every upgrade in the forges that has no picture among the above

def heart_at(dx=0, dy=0, s=1.): return move(HEART, dx, dy, s)


@icon('giant_slayer')
def _(p):
    p.fill(move(MONSTER, 1.6, 1.4, .86)); eyes_at(p, 1.6, 1.4, .86)
    p.overline('M3.200 20.800L15.500 8.500', 3., 1.1); p.fill('M14.200 6.900L19 5L17.100 9.800Z', .3); p.overline('M4.300 15.500L8.500 19.700', 2.3, .7); p.line('M3.200 20.800L8 16', 3.)


def eyes_at(p, dx, dy, s, r=2.2, w=4.2, y=12.6):
    for k in (-1, 1): p.cut(move(disc(12 + k * w, y, r), dx, dy, s))


@icon('tempering')
def _(p): gem_side(p, -3.3, 3.7, .7); p.line('M15.300 9.200L18.800 5.700L22.300 9.200M15.300 14.500L18.800 11L22.300 14.500', 2.3)


@icon('medley')
def _(p): p.fill(ngon(6, 6.7, 16.8, 4.7)); p.fill(diamond(12, 6.4, 4.2, 4.6)); p.fill('M17.400 12.300L21.800 20.600H13Z', .5); p.half(ngon(6, 6.7, 16.8, 2.4), 0); p.half(diamond(12, 6.4, 2.1, 2.4), 0); p.half('M17.400 15.700L19.400 19.300H15.400Z', 0)


@icon('opening_blow')
def _(p):
    p.fill(heart_at(-2, 2.2, .86)); p.over(star(8, 17, 6.6, 6.2, 3., 10), .9, .3); p.cutline('M16.200 5.200L17.500 4.300V9.200', 1.4)


@icon('masterwork')
def _(p): gem_side(p, 0, 3.1, .76); p.fill(star(5, 12, 5.0, 3.9, 1.8), .4); p.fill(star(5, 4.6, 6.8, 2.5, 1.15), .3); p.fill(star(5, 19.4, 6.8, 2.5, 1.15), .3)


@icon('perfection')
def _(p):
    gem_side(p, 0, 2.8, .72)
    for a in (-62, -31, 0, 31, 62): p.line(move('M12 1.900V4.800', 0, 2.6, turn=a, about=(12, 12)), 2.)


@icon('momentum')
def _(p):
    p.fill(star(8, 15.6, 12, 7.2, 3.6, 0), .4); p.cut(disc(15.6, 12, 1.7)); p.line('M2.200 7.500H7M2.200 12H6M2.200 16.500H7', 2.2)


@icon('grand_design')
def _(p):
    for i in range(3):
        for j in range(3): (p.fill if (i + j) % 2 == 0 else p.half)(box(2.7 + i * 6.6, 2.7 + j * 6.6, 5.4, 5.4, .8), .1)
    p.cut(diamond(12, 12, 1.5, 1.8))


@icon('harmony')
def _(p):
    p.line(disc(12, 12.4, 7.4), 1.7, TONE)
    for k in range(5): a = math.radians(72 * k); p.over(diamond(12 + 7.4 * math.sin(a), 12.4 - 7.4 * math.cos(a), 2.6, 3.1), .7, .35)


@icon('duality')
def _(p):
    p.fill('M10.700 2.300V21.700L2.700 12Z', .5); p.half('M13.500 2.300V21.700L21.500 12Z', .5); p.line('M13.500 2.300V21.700L21.500 12Z', 1.6)


@icon('weakness')
def _(p): p.fill(SHIELD); p.cutline('M13.200 .900L9.800 7.300L14.300 10.800L9.800 15.300L12.700 23', 1.6); p.line('M20.900 17L22.300 18.400M3.100 17L1.700 18.400', 1.7, TONE)


@icon('executioner')
def _(p):
    p.line('M12 3V21.500', 2.7); p.over('M10.300 5.500C7.500 5.500 5.500 4.700 3.300 2.900C1.300 7 1.300 11.300 3.300 15.300C5.500 13.400 7.500 12.700 10.300 12.700Z', .5, .35); p.over('M13.700 5.500C16.500 5.500 18.500 4.700 20.700 2.900C22.700 7 22.700 11.300 20.700 15.300C18.500 13.400 16.500 12.700 13.700 12.700Z', .5, .35)


@icon('curator')
def _(p):
    p.line('M4.700 18V10.200A7.300 7.300 0 0 1 19.300 10.200V18', 2.); p.half('M4.700 18V10.200A7.300 7.300 0 0 1 19.300 10.200V18Z', 0); p.line('M4.700 18V10.200A7.300 7.300 0 0 1 19.300 10.200V18', 2.)
    p.over(diamond(12, 12.3, 3.3, 4), .8, .3); p.fill(box(2.8, 19.3, 18.4, 2.1), .5); p.fill(disc(12, 1.9, 1.2), 0)


@icon('swift_study')
def _(p):
    p.fill(box(4.3, 1.9, 15.4, 2.3), .5); p.fill(box(4.3, 19.8, 15.4, 2.3), .5)
    g = 'M6.200 5.800H17.800C17.800 9 15 10.500 13.500 12C15 13.500 17.800 15 17.800 18.200H6.200C6.200 15 9 13.500 10.500 12C9 10.500 6.200 9 6.200 5.800Z'
    p.half(g, .1); p.line(g, 1.5); p.fill('M8.700 8.200H15.300C14.600 9.700 13 10.500 12 11.700C11 10.500 9.400 9.700 8.700 8.200Z', 0); p.fill('M7.800 17.800C8.300 16.300 10.500 15.800 12 14.800C13.500 15.800 15.700 16.300 16.200 17.800Z', 0)


@icon('shelf')
def _(p):
    p.fill(box(2.3, 19, 19.4, 2.3), .4); p.fill(box(3.7, 5.2, 3.6, 12), .3); p.fill(box(8.8, 2.9, 3.2, 14.3), .3); p.half(box(13.3, 6.6, 1.9, 10.6), .3); p.fill(move(box(16.4, 5, 3.3, 12), turn=-13, about=(18, 17)), .3)
    p.cutline('M3.300 8.200H7.700M8.400 6.300H12.400', 1.1)


@icon('desk')
def _(p):
    p.fill(box(2, 13.6, 20, 2.3), .5); p.line('M4.700 17V21.400M19.300 17V21.400', 2.5); p.half(box(8.6, 17.3, 6.8, 2.6), .3)
    for x in (6.9, 16.5): p.fill(move(FLASK, x - 12, -5, .46), .3)


@icon('open_wounds')
def _(p):
    for x, a, b in ((6.3, 3, 14.7), (12.2, 2, 17), (18.1, 3, 13)): p.fill(f'M{x + 2.6} {a}C{x + 1.8} {a + 5} {x + .6} {b - 4} {x - 2.6} {b}C{x - 1.8} {b - 6} {x - .3} {a + 4} {x + 2.6} {a}Z', .35)
    p.fill(move(DROP, 5.2, 5.6, .34), .3); p.half(move(DROP, -4.6, 7, .26), .3)


@icon('kinship')
def _(p):
    p.line(ngon(6, 8.1, 12, 6.2, 0, 7), 2.2); p.overline(ngon(6, 15.9, 12, 6.2, 0, 7), 2.2, .8)


@icon('cartography')
def _(p):
    p.line(disc(12, 12, 9), 2.2); p.fill(move(poly([(12, 4.8), (14.4, 12), (9.6, 12)]), turn=38), .15); p.half(move(poly([(12, 19.2), (14.4, 12), (9.6, 12)]), turn=38), .15); p.cut(disc(12, 12, 1.2))


@icon('expedition')
def _(p): p.half('M13.500 20.500L18 12L22.700 20.500Z'); p.over('M1.500 20.500L9.700 8.800L17.700 20.500Z', .9); p.line('M9.700 9V2.700', 1.7); p.fill('M10.600 2.500L16.600 4.500L10.600 6.700Z', .3)


@icon('skyward')
def _(p):
    p.line(disc(10.2, 10.2, 7.6), 2.4); p.line('M16 16L21 21', 3.3)
    p.half(disc(10.2, 10.2, 6.4), 0)
    p.fill('M10.200 13.500C8.700 13.200 7.900 11.300 5.200 10.700C6.500 8.500 8.800 8.700 10.200 10.600C11.600 8.700 13.900 8.500 15.200 10.700C12.500 11.300 11.700 13.200 10.200 13.500Z', .2)


@icon('theory')
def _(p):
    for a in (0, 60, 120): p.line(move(disc(12, 12, 9.8, 3.7), turn=a), 1.7)
    p.over(disc(12, 12, 2.5), .9, 0)


@icon('royalties')
def _(p):
    p.fill(move(FLASK, -3.4, 0, .92)); p.cutline('M5.600 15.300H11', 1.5); p.over(disc(17, 15.8, 5.3), 1., 0); p.cut(diamond(17, 15.8, 2, 2.7))


@icon('solitude')
def _(p):
    p.fill(diamond(12, 12, 4.4, 5.4), .4); p.half(poly([(12, 6.5), (16.5, 12), (12, 17.5)]), 0)
    for k in range(8): p.line(arc(12, 12, 9.7, 45 * k + 9, 26), 1.9, TONE)


@icon('last_fire')
def _(p): p.fill(move(FLAME, 0, -.3, 1.08)); p.cut(move(SKULL, 0, 2.9, .46)); p.fill(move(disc(8.4, 11, 2.6), 0, 2.9, .46), 0); p.fill(move(disc(15.6, 11, 2.6), 0, 2.9, .46), 0)


@icon('thorn_pulse')
def _(p):
    p.line(disc(12, 12, 6.7), 2.1)
    for k in range(8): p.fill(move(poly([(10.2, 5), (13.8, 5), (12, 1.3)]), turn=45 * k), .2)
    p.fill(diamond(12, 12, 2.6, 3.3), .3)


@icon('second_chance')
def _(p): chase(p, 9.2, 2., 2.7); p.fill(heart_at(0, .3, .5))


@icon('last_stand')
def _(p):
    p.fill(move(poly(CORE), 0, 1.4, .87)); p.cutline('M14.300 2.500L10.200 8.600L14.200 12L10.500 16.300L12.200 22', 1.4)
    p.fill(move(FLAME, -8.6, 5.6, .34), .3); p.fill(move(FLAME, 8.6, 5.6, .34), .3)


@icon('hallowed_ground')
def _(p):
    p.line(disc(12, 17.8, 9.8, 3.6), 1.7, TONE); p.line(disc(12, 17.8, 5.6, 1.9), 1.7); p.over(move(poly(CORE), 0, -2.9, .72), .8, .35); p.half(move(poly([(12, 7.6), (18.8, 7.6), (16.6, 17), (12, 22)]), 0, -2.9, .72), 0)


@icon('flawless')
def _(p): p.fill(SHIELD); p.cutline('M7.800 11.800L10.900 15L16.400 8.500', 2.1)


@icon('vigil')
def _(p):
    p.fill(box(8.3, 11.2, 7.4, 8.2), .4); p.line('M4.300 20.800H19.700', 2.4); p.fill(move(FLAME, 0, -6.3, .42), .3); p.cutline('M10.400 11V13.800', 1.3); p.line('M4.600 5.200L5.900 5.900M19.400 5.200L18.100 5.900', 1.7, TONE)


@icon('beacon')
def _(p):
    p.fill('M9.400 11H14.600L16.300 21.300H7.700Z', .4); p.fill(box(9, 5.8, 6, 3.4), .3); p.fill('M12 1.800L15.500 4.300H8.500Z', .3); p.cutline('M8.300 14.700H15.700M7.700 18.300H16.300', 1.3)
    p.half('M17 6.700L22.700 4V11L17 8.300Z', .1); p.half('M7 6.700L1.300 4V11L7 8.300Z', .1)


@icon('stage_purse')
def _(p):
    p.fill('M8.300 2.700H15.700L14 6.300H10Z', .4); p.fill('M9.700 8.200H14.300C18.300 10.700 20.700 14 20.700 17C20.700 19.900 18.700 21.400 16 21.400H8C5.300 21.400 3.300 19.900 3.300 17C3.300 14 5.700 10.700 9.700 8.200Z', .4); p.cut(diamond(12, 15, 2.6, 3.4))


@icon('lucky_kills')
def _(p):
    for k in range(4): p.fill(move(HEART, 0, -4.9, .43, about=(12, 12)) if k == 0 else move(move(HEART, 0, -4.9, .43), turn=90 * k), .3)
    p.line('M13.200 13.700C14.500 16.500 16 18.800 18.700 21', 1.9)


@icon('prospecting')
def _(p):
    p.line('M4.300 20.500L15 8.300', 2.7); p.over('M7 3.700C12.500 2.700 17.500 4.500 20 9.200C20.900 11 21.300 13 21 15.300C19.300 12.500 17.300 10.200 15.200 8.300C13 6.400 10.300 4.900 7 3.700Z', .7, .45); p.half(diamond(5.2, 9.6, 1.9, 2.3), .2); p.fill(spark(12.7, 19, 2.7, .4), .1)


@icon('mint')
def _(p):
    for y in (18.2, 14.2, 10.2): p.over(join(disc(9.3, y, 7, 2.6), box(2.3, y - 1.4, 14, 1.4), disc(9.3, y - 1.4, 7, 2.6)), .55, 0)
    p.half(disc(9.3, 8.8, 4.6, 1.5), 0); p.fill(spark(18.8, 5.6, 4.3, .36), .15)


@icon('bounty')
def _(p):
    p.fill('M4 2.700H20V21.300L16.700 19.700L14.300 21.300L12 19.700L9.700 21.300L7.300 19.700L4 21.300Z', .4); p.cut(move(MONSTER, 0, -1.1, .5)); p.fill(disc(10, 11.6, 1.05), 0); p.fill(disc(14, 11.6, 1.05), 0); p.cutline('M8 17.300H16', 1.35)


@icon('thrift')
def _(p): p.fill('M12.300 2.700H20.300C20.900 2.700 21.300 3.100 21.300 3.700V11.700L11.700 21.300L2.700 12.300Z', .5); p.cut(disc(17.2, 6.8, 1.6)); p.cutline('M8.700 12.300L12.200 15.800', 1.9)


@icon('careful_hands')
def _(p):
    p.fill('M2.300 14.200H6V21.300H2.300Z', .4); p.fill('M7.700 14.500C9.500 13.300 11.300 13.500 13 14.700H15.700C17.300 14.700 17.300 17 15.700 17H12.700L17 17L20.500 14.300C22 13.500 23.200 15 22.200 16.200L17.800 20.300C17 21 16.300 21.300 15.300 21.300H7.700Z', .2)
    p.fill(diamond(13, 6.6, 3.8, 4.6), .35); p.half(poly([(13, 1.8), (17, 6.6), (13, 11.4)]), 0)


@icon('extra_line')
def _(p): p.fill('M4 2.700H14.300L18.300 6.700V21.300H4Z', .5); p.cutline('M7.500 8.500H14.500M7.500 12H14.500M7.500 15.500H11', 1.45); p.over(disc(18.2, 17.5, 4.6), .9, 0); p.cutline('M18.200 14.900V20.100M15.600 17.500H20.800', 1.6)


@icon('ancient')
def _(p): p.fill('M8.300 4.700L12.500 2.200L15.800 4.500L17 19.300H7Z', .4); p.fill(box(3.7, 20.4, 16.6, 1.4), .5); p.cutline('M12 6.300V10M12 6.500L13.700 8M10.300 12L13.700 14.500M13.700 12L10.300 14.500M10.300 17H13.700', 1.25)


@icon('chorus')
def _(p):
    p.fill(ngon(8, 7.6, 12, 6.2, 22.5, 7.4)); p.cutline('M6.900 8.200V15.800M6.900 8.700L9.600 10.600L6.900 12.600', 1.5); p.line('M16.200 8.500A5 5 0 0 1 16.200 15.500', 2.1); p.line('M19 5.300A9.300 9.300 0 0 1 19 18.700', 2.1)


@icon('fine_tools')
def _(p):
    # a graver and a small mallet, crossed
    p.line('M4.500 20L13.500 10.500', 2.5); p.fill(move(box(9.6, 2.6, 9.4, 5.4, .8), 1.2, 1.8, turn=43, about=(14.3, 5.3)), .4)
    p.overline('M19.500 20L12 12.500', 2.6, 1.); p.over('M11.300 10.200L9.800 11.800L4.300 7.500L3.400 3.700L7.200 4.500Z', .8, .35)


@icon('grand_cut')
def _(p): gem_side(p, 0, 4., .72); p.fill(move(CROWN, 0, -7.1, .42), .3); p.line('M7.900 9H16.100', 1.4)


@icon('lineage')
def _(p):
    p.line('M12 9.500V12.500M5.500 16V12.500H18.500V16', 1.8, TONE)
    p.over(diamond(12, 5.8, 3.5, 4.1), .6, .35); p.over(diamond(5.5, 18.2, 2.7, 3.2), .6, .35); p.over(diamond(18.5, 18.2, 2.7, 3.2), .6, .35); p.half(poly([(12, 1.5), (15.7, 5.8), (12, 10.1)]), 0)


@icon('signature')
def _(p):
    # a quill, and the line it has written
    p.fill('M21 2.700C15.500 3 11 6.500 9.200 12.500L8 16.500L12 15.300C17.500 13.500 20.500 8.700 21 2.700Z', .4); p.cutline('M9 15.500L15.500 8.300', 1.2); p.line('M8.800 15.700L6.700 18', 1.6); p.line('M3 21C5 19.300 6.500 22.300 8.700 20.800C10.500 19.500 12 22 14 20.800C15.500 20 17.500 21.500 20.500 20.600', 1.7)


@icon('twin_cut')
def _(p):
    p.half(move(poly(CUT), -4., -3.6, .62), .3); p.cutline(move('M1.500 10.400H22.500', -4., -3.6, .62), .8); p.cut(move(poly(CUT), 3.4, 3.4, .7), SOFT + 1.); gem_side(p, 3.4, 3.4, .7)


@icon('flask')
def _(p):
    # a round bottle with a cork, two thirds full
    p.fill('M9.300 6H14.700V9.300C18.200 10.300 20.500 13 20.500 15.800C20.500 19.500 16.900 21.800 12 21.800C7.100 21.800 3.500 19.500 3.500 15.800C3.500 13 5.800 10.300 9.300 9.300Z', .6)
    p.fill(box(9.6, 1.9, 4.8, 2.7, .7), .3); p.cutline('M6.200 14.300C8.200 13 10 15.600 12 14.500C14 13.400 15.800 15.600 17.800 14.300', 1.4)
