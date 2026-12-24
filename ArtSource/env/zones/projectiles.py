"""One shot per element: tiny, bright, unlit, nose towards -Y here (+Z in Unity), centred on the origin."""
from bits import *

SHADE = '#20102c'


def dart(part): return part.rx(90)  # built pointing up, laid down nose first


def build():
    P, G = {}, 'Glow'
    P['fire'] = painted(dart(lathe([(0, -.2), (.045, -.1), (.075, .02), (.06, .09), (0, .13)], 6, '#ff5a1f', G, cols=['#ff3d1a', '#ff6a1f', '#ffb52e', '#ffe58a']) + many(lathe([(0, -.17), (.03, -.05), (0, .04)], 4, '#ff8a2a', G, cols=['#ff4a1a', '#ffa52e']).rx(14).at(.055 * math.cos(a), .055 * math.sin(a), -.02) for a in (0, 2.1, 4.2))), amount=.25, down='#d92a10')
    P['ice'] = painted(dart(lathe([(0, -.13), (.055, -.02), (.045, .05), (0, .2)], 6, '#8fe0ff', G, cols=['#4aa8f0', '#9fe6ff', '#e6fbff']) + around(lathe([(0, -.07), (.022, .02), (0, .1)], 4, '#c4f2ff', G, cols=['#5fc0ff', '#d6f6ff']).rx(-24), 3, .06)), amount=.35, down='#2f7fe0')
    P['nature'] = painted(around(frond(.2, .1, 0, '#4fd05a', G, 2, .0, tip='#c4ff7a').at(0, .1, .0).ry(0).at(0, 0, .012), 1) + frond(.2, .1, 0, '#4fd05a', G, 2, 0, tip='#c4ff7a').at(0, .1, .012).ry(120) + frond(.2, .1, 0, '#4fd05a', G, 2, 0, tip='#c4ff7a').at(0, .1, .012).ry(240) + dart(lathe([(0, -.02), (.045, .06), (0, .19)], 5, '#eaff9a', G, cols=['#7fe05a', '#f4ffb0'])), amount=.25, down='#1f8a4a')
    zig = [(-.012, .2), (-.05, .03), (-.008, .035), (-.045, -.18), (.055, .005), (.012, 0), (.05, .13)]
    z = prism(zig, -.012, .012, '#ffe23a', G, .004, top='#fff6a0', edge='#ffffff', bottom=True)
    P['electric'] = z.scale(1, -1, 1) + z.scale(1, -1, 1).ry(90)
    hook = tube([(.05, 0, -.02), (.1, 0, -.05), (.085, 0, -.13), (.03, 0, -.18)], [.026, .024, .016, 0], 4, '#7a3fe0', G)
    P['dark'] = painted(dart(ball(.07, '#5a2ab0', G, 1, 1.15) + many(hook.rz(120 * i) for i in range(3)) + lathe([(.04, .05), (0, .15)], 5, '#ff6af0', G)), up='#d9a0ff', amount=.4, down='#2a0f5a')
    P['water'] = painted(dart(lathe([(0, -.2), (.03, -.09), (.075, .02), (.06, .09), (0, .12)], 7, '#3aa8ff', G, cols=['#8fe0ff', '#5fc4ff', '#2f8ff0', '#7fd4ff'])), amount=.45, down='#1450c0') + many(ball(r, '#c4f2ff', G, 0).at(x, y, zz) for x, y, zz, r in ((.05, .1, .02, .018), (-.04, .14, -.02, .014), (.02, -.05, .062, .016)))
    P['light'] = painted(dart(lathe([(0, -.16), (.03, 0), (0, .22)], 4, '#fff2b0', G, 45, cols=['#ffd98a', '#fffbe0'])) + many(lathe([(.022, 0), (0, .1)], 4, '#ffe9a0', G).rx(0).ry(90 * i) for i in range(4)), amount=.2, down='#ffc04a')
    P['earth'] = painted(chunk(.15, .17, .15, '#e09a55', 5, 11, .018, G, edge='#ffd9a0').at(0, -.03, -.07) + many(chunk(s, s, s, '#c97a3f', 6 + i, 7, .006, G, edge='#ffc98a').at(x, y, zz) for i, (x, y, zz, s) in enumerate(((.05, .1, .01, .055), (-.045, .13, -.02, .045), (.0, .18, .01, .035)))), amount=.3, down='#7a3f2a')
    tip = lathe([(.012, -.0), (.05, .06), (0, .2)], 4, '#e6eefc', G, cols=['#8fa0c8', '#f4f8ff'])
    P['metal'] = painted(dart(tip.scale(1, .6, 1) + lathe([(.016, -.17), (.016, .03)], 4, '#a8b4d4', G) + many(prism([(0, -.18), (.06, -.2), (.045, -.12), (0, -.07)], -.005, .005, '#7f8fc0', G, 0, bottom=True).rx(90).rz(90 * i) for i in range(4))), amount=.4, down='#4a5a90')
    P['gold'] = painted(prism(ngon(10, .11), -.022, .022, '#ffb92e', G, .012, top='#ffd34a', edge='#fff2b0', bottom=True).rx(90).rz(90) + many(prism(star(4, .065, .028), .02, .032, '#fff6d0', G, .003).rx(90).rz(s * 90) for s in (-1, 1)), amount=.3, down='#c97a1a') + many(ball(.014, '#fff2b0', G, 0).at(x, y, zz) for x, y, zz in ((.02, .15, .04), (-.02, .18, -.03)))
    P['poison'] = painted(ball(.08, '#8fe03a', G, 1, 1, low='#4a9a2a', jitter=.08, seed=2).at(0, -.03, 0) + many(ball(r, c, G, 0).at(x, y, zz) for x, y, zz, r, c in ((.05, .06, .04, .035, '#b8ff5a'), (-.05, .09, -.01, .03, '#a24fd0'), (.01, .14, .02, .022, '#b8ff5a'), (.0, -.09, .05, .025, '#e6ffb0'))), amount=.35, down='#3a6a1f')
    P['none'] = painted(dart(lathe([(0, -.12), (.055, .0), (0, .14)], 6, '#f4f0ff', G, cols=['#c9c4e6', '#ffffff'])), amount=.3, down='#9a94c4')
    return P
