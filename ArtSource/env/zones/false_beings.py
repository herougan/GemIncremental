"""False Beings: a flesh-pink void of unfinished shapes. A sculptor's studio where nothing was completed."""
from bits import *

SHADE = '#4a1c4a'
BLUSH, BLUSH2, MAUVE, MAUVE2, PLASTER, CLAY, CLAY2 = '#ffdccb', '#f6c6b6', '#97476a', '#ad5a7c', '#fdf6f2', '#f0a08e', '#d9808a'
LINE, WIRE, THREAD = '#5fdcff', '#5a4a70', '#5a2440'


def wire_box(w, r=.012, col=LINE, mat='Glow'):
    h, out = w / 2, Part()
    for a in (-h, h):
        for b in (-h, h): out += beam((a, b, 0), (a, b, w), r, r, col, mat, 0) + beam((-h, a, b + h), (h, a, b + h), r, r, col, mat, 0) + beam((a, -h, b + h), (a, h, b + h), r, r, col, mat, 0)
    return out


def hand(s=1.0, col=CLAY, curl=0.0):
    """A mitten-soft hand reaching up, one finger left as bare wire."""
    out = lathe([(.13, 0), (.095, .16), (.1, .26)], 7, col, 'Flesh', cols=[dark(col, .1), col]) + box(.26, .13, .2, col, 'Flesh', .05, cut=.04).at(0, 0, .24)
    for i, (x, l, tilt) in enumerate(((-.095, .16, -10), (-.032, .21, -3), (.032, .2, 3), (.095, .14, 11))):
        if i == 3: out += tube([(x, 0, .42), (x + .03, -.02, .54), (x + .045, -.05, .62)], .012, 4, WIRE, 'Metal')
        else: out += tube([(0, 0, 0), (0, -.02 - curl * .4, l * .6), (0, -.06 - curl, l)], [.038, .036, .026], 6, mix(col, light(col, .25), i / 4), 'Flesh').ry(tilt).at(x, 0, .42)
    return (out + tube([(-.1, -.02, .3), (-.2, -.06, .4), (-.2, -.08, .5)], [.045, .042, .028], 6, col, 'Flesh')).scale(s)


def stitch(pts, w=.05):
    out = Part()
    for a, b in zip(pts, pts[1:]):
        out += beam(a, b, .014, .014, THREAD, 'Cloth', 0)
        m = [(p + q) / 2 for p, q in zip(a, b)]
        out += beam((m[0] - w * .3, m[1] - .008, m[2] - w), (m[0] + w * .3, m[1] - .008, m[2] + w), .013, .013, THREAD, 'Cloth', 0)
    return out


def build():
    P = {}
    g = lambda s, n=3: ground(BLUSH, BLUSH2, s, joint='#e8a8a2', sides=MAUVE, n=n, bumps=.01, mat='Flesh')
    P['floor'] = g(1, 4)
    whorl = many(hoop(r, r + .022, -.004, .008, 9, '#f2b4a6', 'Flesh', 0, edge='#f2b4a6', arc=250 - 30 * k, phase=40 * k) for k, r in enumerate((.05, .11)))
    P['floor_2'] = g(2, 2) + whorl.at(-.12, .1)
    P['floor_3'] = g(3) + many(prism(rect(w, d), 0, .006, LINE, 'Glow', 0, top='#8fe2f6', skirt=False).at(x, y) for w, d, x, y in ((.62, .014, .02, -.2), (.014, .5, -.2, .02), (.14, .014, .24, .24), (.014, .14, .24, .24))) + prism(rect(.24, .18), -.01, .012, PLASTER, 'Flesh', .008, skirt=False).at(.06, -.02)
    lump = block(MAUVE, MAUVE2, lip=dark(MAUVE2, .08), lip_h=.13, alt='#bb6a88', bumps=.09, seed=2, bevel=.065, edge='#dd8fa4', mat='Flesh')
    P['wall'] = lump + chunk(.46, .4, .13, '#bb6a88', 3, 12, .035, 'Flesh', boxy=.1).at(-.14, .15, WALL_TOP - .01) + chunk(.24, .22, .09, CLAY2, 5, 10, .025, 'Flesh', boxy=.1).at(.27, -.22, WALL_TOP)
    P['wall_2'] = lump + box(.34, .34, .24, PLASTER, 'Flesh', .025).rz(18).at(-.14, .1, WALL_TOP) + wire_box(.36, .014).rz(18).at(-.14, .1, WALL_TOP) + (lathe([(.11, 0), (.11, .13), (0, .24)], 6, CLAY, 'Flesh', cols=[CLAY, light(CLAY, .3)])).at(.26, -.22, WALL_TOP)
    pad = plot(PLASTER, LINE, top='#ffffff', trim_mat='Glow', mat='Flesh', base='#c4708c', base_mat='Flesh', poly=ngon(12, .46, 15))
    P['buildable'] = pad + many(box(.012, .1, .008, '#8a7ea6', 'Flesh', 0).at(0, -.39, BUILDABLE_TOP).rz(90 * k) for k in range(4))
    P['rock'] = chunk(.8, .74, .6, '#d9727c', 111, 14, .06, 'Flesh', edge='#ffb8ac', boxy=.35) + stitch([(-.28, -.31, .38), (-.14, -.375, .32), (0, -.39, .36), (.14, -.37, .3), (.26, -.3, .34)]) + chunk(.34, .32, .28, '#ee9a92', 112, 11, .04, 'Flesh', boxy=.2).at(.28, -.24) + tube([(-.1, 0, .54), (-.12, -.02, .7), (-.04, -.04, .8)], .013, 4, WIRE, 'Metal')
    arch_ = Part()
    for i in range(7):
        a = 180 - 180 * i / 6
        x, z = .54 * math.cos(math.radians(a)), .12 + .86 * math.sin(math.radians(a))
        if i < 4: arch_ += chunk(.4, .5, .38, mix(CLAY2, CLAY, i / 3), 120 + i, 12, .05, 'Flesh', edge='#ffc4b6', boxy=.3).at(x, .02, z - .16)
        else: arch_ += box(.3, .4, .3, PLASTER, 'Flesh', .025, bottom=True).at(0, 0, -.15).ry(90 - a).at(x, .02, z) if i % 2 else wire_box(.32, .018).at(0, 0, -.16).ry(90 - a).at(x, .02, z)
    arch_ += panel(arch(.9, .94, 7, .5), ['#ffd0dc', '#e0789a', '#8a3a72', '#3a1a48'], y=.04, depth=.12, centre=(0, .42))
    P['source'] = arch_ + hand(.62, '#f4b0a0', .06).rz(20).at(-.62, -.3) + beam((.54, 0, 0), (.54, 0, .2), .07, .07, WIRE, 'Metal')
    head = lathe([(.05, .4), (.07, .5), (.14, .56), (.18, .7), (.17, .84), (.1, .95), (0, .98)], 8, PLASTER, 'Flesh', cols=[CLAY2, CLAY, light(CLAY, .3), PLASTER, PLASTER, PLASTER]).scale(1, 1.08, 1)
    P['prop_1'] = box(.36, .36, .08, WIRE, 'Metal', .02, cut=.04) + tube([(0, 0, .06), (0, 0, .44)], .025, 5, WIRE, 'Metal') + head + lathe([(.03, .3), (.2, .34), (.21, .4), (.07, .47)], 8, CLAY2, 'Flesh', cols=[dark(CLAY2, .2), CLAY2, CLAY]).scale(1.2, .75, 1) + box(.05, .06, .1, PLASTER, 'Flesh', .015, taper=.6).at(0, -.2, .68) + many(prism(rect(w, d), 0, .004, LINE, 'Glow', 0).rx(90).at(0, -.208, .76) for w, d in ((.22, .012),)) + box(.012, .012, .1, LINE, 'Glow', 0).at(0, -.185, .8)
    P['prop_2'] = hand(1.12, CLAY).rz(-12).at(-.04, .06) + hand(.62, '#f6bcae', .05).rz(28).at(.28, -.16) + chunk(.74, .56, .1, MAUVE2, 121, 11, .03, 'Flesh')
    P['prop_3'] = ball(.24, PLASTER, 'Flesh', 1, low=CLAY2).at(-.14, .06, .24) + wire_box(.3, .016).rz(20).at(.22, .06, 0) + box(.29, .29, .16, CLAY, 'Flesh', .02).rz(20).at(.22, .06, 0) + lathe([(.17, 0), (.1, .22), (.085, .2), (0, .2)], 7, CLAY2, 'Flesh', cols=[CLAY2, '#ffc4b6', CLAY]).at(-.02, -.24) + wire_box(.16, .012).rx(20).ry(24).at(-.06, .02, .56)
    j = {'hip': (0, 0, .44), 'neck': (.02, -.02, .82), 'kl': (-.12, -.06, .24), 'fl': (-.16, 0, .04), 'kr': (.1, .02, .22), 'fr': (.14, 0, .04), 'el': (-.24, -.06, .66), 'hl': (-.32, -.16, .84), 'er': (.24, .04, .66), 'hr': (.3, -.1, .52)}
    wires = many(tube([j[a], j[b]], .018, 5, WIRE, 'Metal') for a, b in (('hip', 'neck'), ('hip', 'kl'), ('kl', 'fl'), ('hip', 'kr'), ('kr', 'fr'), ('neck', 'el'), ('el', 'hl'), ('neck', 'er'), ('er', 'hr')))
    P['prop_4'] = wires + lathe([(.08, .46), (.12, .58), (.15, .74), (.07, .84)], 7, CLAY, 'Flesh', cols=[CLAY2, CLAY, light(CLAY, .2)]).scale(1, .75, 1) + ball(.12, PLASTER, 'Flesh', 1, 1.15, low=CLAY).at(.02, -.02, .98) + many(ball(.035, CLAY2, 'Flesh', 0).at(*j[k]) for k in ('kl', 'kr', 'el', 'er', 'hl', 'hr')) + tube([j['hip'], j['kl']], [.06, .04], 6, CLAY, 'Flesh') + box(.5, .36, .05, PLASTER, 'Flesh', .015, cut=.05)
    def blank(c, k):
        p = lathe([(.2, 0), (.17, .05), (.09, .085), (0, .095)], 8, c, 'Flesh', 22.5, cols=[dark(c, .08), c, light(c, .2)]).scale(1, 1.3, 1)
        p += box(.05, .13, .06, light(c, .1), 'Flesh', .015, taper=.6).at(0, .0, .06) + (box(.09, .035, .02, THREAD, 'Cloth', 0).at(-.08, .07, .07) + box(.09, .035, .02, THREAD, 'Cloth', 0).at(.08, .07, .07) if k else Part())
        return p.rx(72)
    P['prop_5'] = beam((-.3, .1, 0), (-.3, .1, .86), .045, .045, WIRE, 'Metal') + beam((.3, .1, 0), (.3, .1, .86), .045, .045, WIRE, 'Metal') + beam((-.36, .1, .82), (.36, .1, .82), .05, .05, WIRE, 'Metal') + beam((-.32, .1, .3), (.32, .1, .3), .04, .04, WIRE, 'Metal') + blank(PLASTER, 1).at(-.13, .06, .58) + blank(CLAY, 0).scale(.8).at(.17, .06, .6) + blank('#ffc4b6', 1).scale(.9).rx(-20).rz(20).at(.12, -.18, .2) + chunk(.8, .4, .07, MAUVE2, 122, 11, .02, 'Flesh')
    twist = many(box(.36 - .035 * k, .36 - .035 * k, .17, mix(CLAY2, PLASTER, k / 6), 'Flesh', .035, cut=.05, bottom=k > 0).rz(17 * k).at(.012 * k, 0, .15 * k) for k in range(6))
    P['prop_6'] = twist + wire_box(.17, .013).rz(40).at(.07, 0, .94) + ball(.05, '#ffffff', 'Flesh', 0).at(.07, 0, 1.2) + many(chunk(s, s, s * .8, CLAY, 123 + i, 8, .01, 'Flesh').at(x, y) for i, (x, y, s) in enumerate(((.3, -.16, .13), (-.28, -.2, .1), (.22, -.3, .08))))
    return P
