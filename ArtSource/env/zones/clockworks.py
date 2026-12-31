"""The Clockworks, a small place next door: riveted plates, brass wheels, copper pipes and a boiler that hums."""
from bits import *

SHADE = '#2b2433'
STEEL, STEEL2, SEAM, BRASS, COPPER = '#8b93a3', '#79818f', '#4b4f60', '#e0ac4b', '#cf7a4f'
IRON, EMBER, CREAM = '#474a5c', '#ff9a3c', '#f6e6c3'


def plates(seed):
    out = bed(SEAM, -.02, 'Metal') + paving([rect(1, 1)], STEEL, STEEL2, SEAM, seed, gap=.02, bevel=.014, mat='Metal')
    for x in (-1, 1):
        for y in (-1, 1): out += lathe([(.035, 0), (.026, .012), (0, .016)], 6, BRASS, 'Metal').at(x * .41, y * .41, 0)
    # a tread, so it reads as something to walk on
    return out + many(box(.16, .03, .01, light(STEEL, .22), 'Metal', .003).rz(45 if (i + j) % 2 else -45).at(-.24 + .24 * i, -.24 + .24 * j, 0) for i in range(3) for j in range(3))


def gear(r, h, teeth=10, col=BRASS, hub=IRON):
    poly = []
    for i in range(teeth):
        for a, k in ((-.32, .82), (-.2, 1), (.2, 1), (.32, .82)):
            t = 2 * math.pi * (i + a) / teeth
            poly.append((r * k * math.cos(t), r * k * math.sin(t)))
    out = prism(poly, 0, h, dark(col, .1), 'Metal', .012, top=col, edge=light(col, .3), bottom=True)
    return out + inlay(r * .42, r * .6, h, dark(col, .25), 'Metal') + lathe([(r * .26, h), (r * .22, h + .03), (0, h + .035)], 8, hub, 'Metal')


def upright(part, z): return part.rx(90).at(0, 0, z)


def boiler():
    out = many(box(.06, .06, .12, IRON, 'Metal', .01).at(x * .16, y * .16) for x in (-1, 1) for y in (-1, 1))
    out += lathe([(.2, .1), (.26, .16), (.26, .6), (.18, .72), (.07, .76), (.07, .98), (.1, .98), (.1, 1.02), (0, 1.02)], 12, COPPER, 'Metal', cols=[dark(COPPER, .2), COPPER, light(COPPER, .1), light(COPPER, .2), IRON, IRON, IRON, IRON])
    for z in (.2, .5): out += hoop(.25, .28, z, z + .05, 12, BRASS, 'Metal')
    return out + panel([(.09 * math.cos(math.radians(a)), .35 + .08 * math.sin(math.radians(a))) for a in range(0, 360, 45)], [EMBER, '#ffd37a', '#fff2c4'], y=-.275)


def clock():
    out = box(.4, .28, .12, IRON, 'Wood', .02) + box(.3, .2, .5, '#7a4b34', 'Wood', .015).at(0, 0, .12) + box(.42, .3, .08, BRASS, 'Metal', .02).at(0, 0, .96) + box(.38, .26, .36, '#8c573c', 'Wood', .02).at(0, 0, .6)
    face = lathe([(.15, 0), (.15, .02), (.125, .025), (0, .025)], 14, BRASS, 'Metal', cols=[BRASS, BRASS, CREAM])
    out += upright(face, .78).at(0, -.13)
    return out + beam((0, -.165, .78), (0, -.165, .88), .018, .01, IRON, 'Metal', .002) + beam((0, -.165, .78), (.065, -.165, .75), .018, .01, IRON, 'Metal', .002) + lathe([(.05, 0), (.06, .03), (.03, .12)], 8, BRASS, 'Metal').at(0, -.11, .2)


def pipes():
    out = box(.62, .3, .08, IRON, 'Metal', .02)
    for x, h, c in ((-.2, .6, COPPER), (0, .82, BRASS), (.2, .46, COPPER)):
        out += tube([(x, .02, .06), (x, .02, h - .08), (x + .02, -.04, h), (x + .02, -.14, h)], [.055] * 4, 8, c, 'Metal') + hoop(.05, .075, .2, .26, 8, light(c, .2), 'Metal').at(x, .02)
        out += lathe([(.075, 0), (.075, .03), (.045, .03), (0, .015)], 8, light(c, .15), 'Metal', cols=[light(c, .15), light(c, .3), IRON]).rx(90).at(x + .02, -.14, h)
    return out


def build():
    P = {}
    P['floor'] = plates(1)
    P['wall'] = block('#5c5a6c', '#6d6f82', lip=BRASS, lip_h=.08, alt='#62647a', seed=2, mat='Metal', top_mat='Metal')
    P['buildable'] = plot('#a77446', EMBER, top='#d7a55c', mat='Metal', trim_mat='Metal', poly=ngon(8, .49, 22.5), base='#4c4e60')
    P['rock'] = gear(.38, .16, 11, dark(BRASS, .1)).at(-.04, .04) + gear(.27, .14, 9, COPPER).rz(12).at(.06, -.04, .17) + gear(.17, .12, 8, STEEL).at(-.04, .03, .33) + lathe([(.05, .4), (.04, .56), (.07, .58), (0, .64)], 7, IRON, 'Metal').at(-.04, .03)
    post = lambda x: tube([(x, 0, 0), (x, 0, .9)], [.075, .065], 8, COPPER, 'Metal') + hoop(.06, .1, 0, .09, 8, IRON, 'Metal').at(x, 0) + hoop(.06, .095, .5, .56, 8, BRASS, 'Metal').at(x, 0)
    door = [(-.42, 0), (.42, 0), (.42, .8), (-.42, .8)]
    P['source'] = post(-.46) + post(.46) + box(1.12, .16, .14, IRON, 'Metal', .02).at(0, 0, .86) + upright(gear(.19, .07), .97).at(0, -.05) + panel(door, ['#b0532e', '#7c3428', '#4a2028', '#26141e'], centre=(0, .38), y=.03, depth=.06)
    swirl = panel([(.38 * math.cos(math.radians(a)), .43 + .36 * math.sin(math.radians(a))) for a in range(0, 360, 24)], [EMBER, '#ffc168', '#ffe6b0', '#ffffff'], centre=(0, .43), y=0, depth=.05)
    ring = hoop(.4, .5, -.05, .05, 18, BRASS, 'Metal').rx(90).at(0, 0, .47)
    teeth = many(box(.09, .1, .08, dark(BRASS, .1), 'Metal', .01).at(0, 0, .48).ry(a) for a in range(-120, 121, 30)).at(0, 0, .47)
    P['gate'] = ring + teeth + swirl.at(0, 0, .03) + box(.7, .22, .08, IRON, 'Metal', .02)
    P['prop_1'] = boiler()
    P['prop_2'] = clock()
    P['prop_3'] = pipes()
    P['prop_4'] = upright(gear(.34, .1, 12), .36).at(-.08, .06) + upright(gear(.2, .1, 9, COPPER), .24).at(.3, -.02) + box(.6, .24, .09, IRON, 'Metal', .02)
    return P
