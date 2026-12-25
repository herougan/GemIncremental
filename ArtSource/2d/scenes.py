"""The splash pictures: for each one a set (what stands where, posed and lit) and a painting (sky, air, light, colour).

The camera stands at y = 0 and looks along +y. Pictures are composed as a square; the wide picture is a band of it and the
tall one its middle column. The interface writes a zone's name on a plate over the lower middle (about 73 to 84% of the way
down on a desktop), and shows victory and defeat as a 3:1 strip from the middle, so faces and gems stay clear of the one
and inside the other. `room` makes space for that: it widens the lens without touching the painting's coordinates.
"""
import math
import random

import numpy as np

import paint as P

SETS, PAINT, CROP = {}, {}, {}


def scene(name, land=.55, port=.5, room=1.):
    """land: height of the middle of the wide crop; port: x of the middle of the tall one. room below 1 shrinks the scene
    to that share of the square, and the tall crop then takes just that share, so it stays as large as ever."""
    def keep(fn): SETS[name] = fn; CROP[name] = (land, port, room); return fn
    return keep


def painting(name):
    def keep(fn): PAINT[name] = fn; return fn
    return keep


def look(S, h=.8, up=6.5, fov=50, x=0, y=0, turn=0, roll=0, far=60, **k):
    """From (x, y, h), tilted up by `up` degrees and turned right by `turn`."""
    a, b = math.radians(up), math.radians(turn); fov = math.degrees(2 * math.atan(math.tan(math.radians(fov / 2)) / S.room)); S.camera((x, y, h), (x + math.sin(b) * math.cos(a) * 10, y + math.cos(b) * math.cos(a) * 10, h + math.sin(a) * 10), fov, roll, far=far, **k)


def fire(pic, at, to, col, hot='#ffffff', k=1., bend=.0, width=.0045):
    """The little gem shoots back: a streak that ends in a burst."""
    g = at['gem']; a = (g[0] + (to[0] - g[0]) * .12, g[1] + (to[1] - g[1]) * .12); pic = P.trail(pic, a, to, col, k, width, bend, hot); pic = P.glow(pic, to, .028, col, 1.5 * k); return P.glow(pic, to, .010, hot, 2.2 * k)


def hero(S, zone, id, x, y, col, power, yaw=0, lit=1.3, scale=.95, up=.28):
    """The zone's little gem, on a build tile of its own, up where the name plate can't cover it."""
    S.prop(zone, 'buildable', x, y, up); z = up + .14; S.gem(id, x, y, z, yaw, scale, lit=lit * .62); S.lamp(col, power, (x, y - .35, z + 1.05)); S.mark('gem', (x, y, z + .55))


# poses, in degrees: see Stage.put
class Loose(dict):
    """A stock pose: what the model has no part for is left out."""


def walk(a=26, b=22, **k): return Loose({**dict(LegL=(a, 0, 0), LegR=(-a, 0, 0), ArmL=(-b, 0, 8), ArmR=(b, 0, -8)), **k})
def run(a=48, b=60, **k): return Loose({**dict(LegL=(a, 0, 0), LegR=(-a, 0, 0), ArmL=(-b, 0, 18), ArmR=(b, 0, -18), Body=(12, 0, 0)), **k})
def gallop(a=38, **k): return Loose({**dict(LegFR=(-a, 0, 0), LegFL=(-a * .6, 0, 0), LegBR=(a, 0, 0), LegBL=(a * .7, 0, 0), Body=(-6, 0, 0)), **k})
def cheer(a=130, **k): return Loose({**dict(ArmL=(0, 0, a), ArmR=(0, 0, -a)), **k})
def wings(a=25, **k): return Loose({**dict(WingL=(0, 0, a), WingR=(0, 0, -a)), **k})


def snake(n, a=.12, k=.9, t=0., **more):
    """A side to side wave down a serpent's body."""
    return {**{f'Seg{i}': (0, 0, 0, a * math.sin(t - k * i), 0, 0) for i in range(1, n + 1)}, **more}


def scatter(S, zone, pieces, n, xs, ys, z=0, scale=(1, 1.6), seed=1, gap=0, **k):
    r = random.Random(seed)
    for _ in range(n):
        x, y = r.uniform(*xs), r.uniform(*ys)
        if gap and abs(x) < gap: x = math.copysign(gap + r.random() * 2, x)
        S.prop(zone, r.choice(pieces), x, y, z, yaw=r.uniform(-40, 40), scale=r.uniform(*scale), **k)


# ================================================================ 1 Mystic Forest

@scene('zone_forest', land=.592, room=.85)
def _(S):
    S.ambient(('#86b7b0', '#4f7468', '#33402c'), .5)
    S.tiles('forest', ['#####..#####', '####....####', '####....####', '###.....####', '####....####', '####.....###', '#####....###', '####.....###', '###......###', '###.....####', '####....####', '####...#####'], -5.5, 3)
    S.ground(['#4c7a38', '#5a8a3e', '#3f6b38'], (-40, 40), (15, 60), .3, 2.5, .25)
    S.foe('elder_treant', .1, 12.5, 0, -4, 2.65, pose=dict(ArmR=(-35, 0, -62), ArmL=(-62, 0, 38), Head=(10, 6, 4), LegL=(-16, 0, 0), LegR=(12, 0, 0)))
    S.foe('slimey', -1.55, 7.2, 0, 24, 1.15); S.foe('jungle_spearman', 1.75, 8.3, 0, -18, 1.25, pose=walk(ArmR=(-50, 0, -10), Head=(-6, 8, 0)))
    S.foe('dire_wolf', -2.9, 9.4, 0, 28, 1.4, pose=gallop(24, Head=(8, 0, 0)))
    S.foe('gloom_bat', 3.3, 10.4, 3.9, -14, 1.3, pose=wings(28)); S.foe('gloom_bat', -3.4, 12, 4.7, 18, 1.2, pose=wings(-18)); S.foe('gloom_bat', 4.6, 14, 5.2, -20, 1.1, pose=wings(10))
    # ruins behind, trees closing in, dark leaves in front
    S.prop('forest', 'source', 0, 17.5, .3, 0, 5.2); S.prop('forest', 'prop_5', -4.7, 11.5, .4, 10, 2.6); S.prop('forest', 'prop_4', 5.2, 12.4, .4, -10, 2.6)
    for x, y, s, a in ((-6.3, 14, 4, 20), (6.7, 15, 4.4, 140), (-9.5, 17, 5, 60), (10, 18, 5.2, 200), (-5, 21, 5.6, 100), (5.3, 22, 5.8, 10), (-13, 23, 6, 40), (13.6, 24, 6, 70), (0, 27, 6.4, 90), (-8.6, 27, 6.8, 30), (8.8, 28, 7, 160)): S.prop('forest', 'prop_1', x, y, .3, a, s)
    for x, y, s in ((-3.6, 5.8, 1.5), (3.7, 6.7, 1.5), (-3.4, 8.7, 1.4), (4.1, 9.6, 1.7)): S.prop('forest', 'prop_3', x, y, .42, x * 50, s * .8)
    S.prop('forest', 'prop_2', 3.1, 5.0, .42, 30, 1.5); S.prop('forest', 'prop_6', -3.9, 7.4, .42, -30, 1.4)
    for x, y, z, s, a in ((-1.9, 2.1, -.1, 1.9, 0), (1.95, 2.0, -.15, 2., 70), (-1.1, 1.5, -.5, 1.2, 30), (1.25, 1.4, -.55, 1.2, 120)): S.prop('forest', 'prop_2', x, y, z, a, s, shade=.22)
    hero(S, 'forest', 'ruby', .55, 5.6, '#ff5a50', 20, 20, 1.3); S.mark('eyes', (.1, 11.3, 3.0))
    S.sun('#ffdf9a', 4.2, (.62, -.42, -.72), 2); S.spot('#ffe9b0', 2600, (-6, 5, 11), (0, 12, 3.2), 34, .8, .6); S.area('#5fd0b0', 260, (6, 9, 6), (0, 12, 2.5), 4); S.spot('#ffd9a0', 900, (-1.5, 5, 1.6), (0, 12, 3), 26, .9, .5); S.mark('hit', (-.95, 11, 2.0))
    look(S, .95, 7.6, 54)


@painting('zone_forest')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#123c40'), (.3, '#3f8a72'), (.5, '#a8d08a'), (.62, '#f2eaa6'), (1, '#8fb070')]); sky = P.glow(sky, (.3, .16), .4, '#fff0b0', 1.1)
    sky = P.ridge(sky, .36, '#5a9a7e', 5, .05, 7, .01, .1, foot='#cfe0a0'); sky = P.ridge(sky, .46, '#7fb488', 9, .04, 9, .008, .07, foot='#e0e6a8')
    pic, a, far, who = P.compose(r, n, sky, '#cfe3a2', .2, .3, .95, 1.5, .35)
    back = P.smooth(.12, .26, far)
    pic = P.beam(pic, P.shafts(n, (.16, -.12), 4, (5, 62), 10, .45, 1.35), '#fff0a8', .42, .35 + .65 * back)
    pic = P.rim(pic, who, (-1, -1), '#fff0b4', 1.6, .0035); pic = P.glow(pic, at['gem'], .08, '#ff4030', .32); pic = fire(pic, at, at['hit'], '#ff7030', '#fff0b0', .9, .05)
    pic = P.specks(pic, 3, 150, ['#fff6b0', '#d8ff9a'], (.0008, .0026), (.05, .1, .95, .9), .8)
    c = P.grade(P.bloom(pic, .9, .45), 1.05, 1.16, sat=1.16, shadows='#0e2f4a', lights='#ffe6a0', split=.16); return P.vignette(c, (.5, .52), (.62, .62), .6, '#06141a'), who


# ================================================================ 2 Orchard Uprising

@scene('zone_orchard', land=.578, room=.85)
def _(S):
    S.ambient(('#9cc8f0', '#a9a08a', '#7a6a40'), .75)
    S.ground(['#6fae3a', '#7dbb3f', '#63a036', '#86c24a'], (-50, 50), (-2, 80), 0, 1.6, .12, shape=lambda x, y: .05 * max(0, y - 14) + .35 * math.sin(x * .25) * (y > 12) + (.35 if abs(x) > 3.4 and y < 14 else 0))
    S.tiles('orchard', ['...', '...', '...', '...', '...', '...', '...', '...', '...', '...', '...', '...', '...', '...'], -1, 1.5, .04, floors=('floor', 'floor_2', 'floor_3'))
    for x, y, z, a, t in ((-.95, 12.4, 0, 10, 0), (.95, 12.4, 0, -20, 0), (0, 13.2, .1, 40, 0), (-2.4, 13.4, 0, 30, 0), (2.5, 13.5, 0, 70, 0)): S.prop('orchard', 'prop_5', x, y, z, a, 2.3)
    S.foe('melon_king', 0, 12.4, 1.42, 0, 2.45, pose=dict(ArmL=(-10, 0, 120), ArmR=(-28, 0, -30), LegL=(-30, 0, 6), LegR=(0, 0, -6), Body=(4, 0, -3)))
    S.foe('carrot_charger', -1.35, 5.6, .08, 24, 1.5, pose=dict(LegL=(55, 0, 0), LegR=(-50, 0, 0), Body=(8, 0, 6))); S.foe('tomato_trooper', 1.5, 7.2, .05, -14, 1.45, pose=run(40, 70))
    S.foe('tomato_trooper', 2.75, 9.3, .05, -10, 1.4, pose=walk()); S.foe('grape_cluster', -2.6, 8.8, .3, 16, 1.35, tilt=(0, -10)); S.foe('pumpkin_knight', 3.75, 11.4, .1, -14, 1.75, pose=dict(ArmR=(-80, 0, -20), LegL=(-14, 0, 0)))
    S.foe('corn_cannoneer', -3.7, 11, .1, 18, 1.7, pose=dict(ArmL=(-30, 0, 30))); S.foe('petal_sprite', 3.1, 9.6, 3.2, -20, 1.2, pose=wings(20)); S.foe('petal_sprite', -3.3, 11.8, 4.5, 20, 1.2, pose=wings(-10))
    S.prop('orchard', 'source', 6.6, 19, .4, -16, 5); S.prop('orchard', 'prop_4', -6.4, 14.6, .4, 14, 3.2)
    for x, y, s in ((-9, 20, 4.6), (-5.4, 23, 5), (-13, 25, 5.4), (12.4, 22, 5), (1.8, 27, 5.6), (-1.8, 31, 6), (16, 30, 6), (-18, 32, 6)): S.prop('orchard', 'prop_1', x, y, .5, x * 31, s)
    for i in range(9): S.prop('orchard', 'prop_6', -11 + i * 2.8, 16.4 + (i % 2) * .2, .35, 0, 2.6)
    for x, y, s, a in ((-2.1, 3.3, 1.75, 20), (2.3, 3.5, 1.8, -20), (-2.9, 4.8, 1.8, 40), (3.3, 5.4, 1.9, 0), (3.9, 7.6, 1.8, 30)): S.prop('orchard', 'prop_2', x, y, .2, a, s)
    S.prop('orchard', 'prop_3', -3.1, 6.4, .35, 10, 1.6); S.prop('orchard', 'prop_3', 4.6, 9.2, .35, 60, 1.6)
    hero(S, 'orchard', 'emerald', .42, 5.6, '#60ffa0', 10, 0, .75)
    S.sun('#fff0c0', 4.6, (.55, .55, -.62), 1.5); S.area('#ffd890', 320, (-7, 15, 8), (0, 12, 4), 4)
    look(S, .9, 8.6, 54)


@painting('zone_orchard')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#1450b4'), (.32, '#3088e0'), (.52, '#7cc4f2'), (.63, '#ffe9b0'), (1, '#cfe39a')]); sky = P.glow(sky, (.2, .16), .34, '#fff0b8', .35)
    sky = P.clouds(sky, 12, '#fff4e0', '#8fb8e6', 2.6, -.10, .30, (1, 2.2), .1, .6); sky = P.ridge(sky, .585, '#8fc2c8', 3, .03, 3, .004, foot='#bfe0c0'); sky = P.ridge(sky, .61, '#8fc48a', 6, .02, 5, .003, foot='#b9d98c')
    pic, a, far, who = P.compose(r, n, sky, '#d2ecf2', .24, .5, .75, 1.3, .1)
    pic = P.beam(pic, P.shafts(n, (.18, .05), 8, (0, 80), 8, .5, 1.1), '#fff4c4', .2, .4 + .6 * P.smooth(.1, .3, far))
    pic = P.rim(pic, who, (-1, -1), '#fffbe0', 1.2, .0032)
    pic = P.specks(pic, 5, 90, ['#fff7c0', '#ffd0e0'], (.001, .0035), (.02, .1, .98, .85), .8, avoid=who[..., 0])
    c = P.grade(P.bloom(pic, 1., .3), .84, 1.2, sat=1.1, shadows='#24407a', lights='#fff0b8', split=.12); return P.vignette(c, (.5, .52), (.68, .66), .4, '#0a1a30'), who


# ================================================================ 3 Sunken Desert

@scene('zone_desert', land=.592, room=.85)
def _(S):
    S.ambient(('#9a7a9a', '#a8745a', '#7a4630'), .42)
    dune = lambda x, y: .5 * math.sin(x * .35 + y * .2) * min(1, max(0, (abs(x) - 1.6) / 3)) + .045 * max(0, y - 14) * (1 + .5 * math.sin(x * .3))
    S.ground(['#d98d4a', '#e39a52', '#cf8244', '#dc9350'], (-60, 60), (-2, 80), 0, 1.3, .06, shape=dune)
    S.tiles('desert', ['..', '..', '. ', '..', ' .', '..', '..'], -.5, 3, .03, floors=('floor', 'floor_2', 'floor_3'))
    S.foe('sunken_pharaoh', 0, 12.6, -.5, 0, 2.95, pose=dict(ArmL=(-24, 0, 60), ArmR=(-42, 0, -34), Head=(8, 0, 0)))
    for x, y, s, a in ((-3.6, 13.4, 3.7, 0), (3.6, 13.4, 3.7, 0), (-6.6, 17.5, 4.4, 6), (6.6, 17.5, 4.4, -6), (-10.5, 23, 5, 0), (10.5, 23, 5, 0)): S.prop('desert', 'prop_3', x, y, -.3, a, s)
    S.foe('mummy', -2.6, 9.8, -.25, 18, 1.6, pose=dict(ArmL=(-84, 0, 6), ArmR=(-96, 0, -8), Head=(6, 0, 14), LegL=(22, 0, 0), LegR=(-18, 0, 0))); S.foe('mummy', 2.9, 10, -.45, -20, 1.55, pose=dict(ArmL=(-100, 0, 14), ArmR=(-80, 0, -10), Head=(0, 0, -12)))
    S.foe('dust_djinn', 2.0, 7.4, .35, -20, 1.35, pose=dict(ArmL=(-20, 0, 50), ArmR=(-40, 0, -60), Head=(4, 0, 0))); S.foe('sand_scarab', -2.5, 6.4, .02, 36, 1.25)
    S.foe('vulture', -3.6, 11, 3.2, 24, 1.5, pose=wings(16)); S.foe('vulture', 7.6, 19, 6.6, -30, 1.4, pose=wings(-14)); S.foe('tomb_raider', -4.1, 10.4, .1, 34, 1.5, pose=run(40, 50))
    S.prop('desert', 'prop_5', 4.5, 8.6, -.1, 30, 2.4); S.prop('desert', 'prop_4', 2.6, 5.2, -.05, 0, 1.2); S.prop('desert', 'prop_2', -3.6, 6.8, 0, 20, 1.8)
    S.prop('desert', 'prop_1', -8, 14, 0, 40, 4.2); S.prop('desert', 'prop_1', 8.6, 15, 0, 100, 4.4)
    hero(S, 'desert', 'sapphire', -.5, 5.6, '#5aa0ff', 30, 10, 1.3); S.mark('hit', (.75, 11.4, 2.3)); S.mark('head', (0, 12.6, 4.4))
    S.sun('#ffb464', 4.4, (.12, -1, -.30), 1.5); S.area('#ffcf90', 220, (-6, 4, 5), (0, 12, 3), 4); S.area('#40d8d0', 120, (0, 8.5, .2), (0, 12, 3.4), 2)
    look(S, .85, 7.9, 54)


@painting('zone_desert')
def _(r, n, at):
    s = (.5, .36); sky = P.gradient(n, [(0, '#5a2f5e'), (.22, '#b84f58'), (.42, '#f48a4a'), (.58, '#ffd08a'), (.66, '#ffe2ae'), (1, '#e8a868')]); sky = P.glow(sky, s, .42, '#ffc060', .5)
    sky = P.clouds(sky, 31, '#ffd49a', '#a8506a', 2.2, -.12, .3, (1, 5), .02, .5, .7); sky = P.disc(sky, s, .172, '#ffe9a8', .003); sky = P.glow(sky, s, .24, '#ffc860', .55)
    sky = P.ridge(sky, .575, '#d8845e', 4, .03, 2.5, .003, foot='#ffc890'); sky = P.ridge(sky, .605, '#e39a68', 8, .02, 3, .003, foot='#ffd8a0')
    pic, a, far, who = P.compose(r, n, sky, '#ffc88a', .2, .42, .9, 1.3, .3)
    pic = P.beam(pic, P.shafts(n, s, 6, (-85, 85), 13, .5, .95), '#ffdc90', .16, .3 + .7 * P.smooth(.1, .3, far))
    pic = P.rim(pic, who, (.15, -1), '#ffe6a0', 1.7, .0036); pic = P.rim(pic, who, (-1, -.2), '#ffb070', .7, .003); pic = P.glow(pic, at['gem'], .08, '#3a80ff', .4); pic = fire(pic, at, at['hit'], '#5ab0ff', '#f0faff', .8, -.05)
    pic = P.specks(pic, 9, 220, ['#ffe0a0', '#ffc070'], (.0006, .0018), (0, .35, 1, .95), .6, streak=(.012, -.002))
    c = P.grade(P.bloom(pic, .95, .45), 1.05, 1.16, sat=1.12, shadows='#3a1f5a', lights='#ffe0a0', split=.17); return P.vignette(c, (.5, .5), (.64, .64), .5, '#1c0a24'), who


# ================================================================ 4 The Hive

@scene('zone_hive', land=.578, room=.85)
def _(S):
    S.ambient(('#a05a30', '#5a2f28', '#2a1420'), .45)
    S.tiles('hive', ['..........', '..........', '###....###', '##.....###', '###....###', '###.....##', '##......##', '###....###', '###....###', '####...###'], -5, 3.4)
    # the glowing wall of comb behind her
    r = random.Random(4); hexa = [(math.cos(math.radians(60 * i + 30)), math.sin(math.radians(60 * i + 30))) for i in range(6)]
    for j in range(-1, 12):
        for i in range(-10, 11):
            x, z = i * 1.62 + (j % 2) * .81, j * 1.41 - .4; d = math.hypot(x, z - 4.6); y = 18.5 - .10 * d * d * .5
            if y < 9: continue
            lit = d < 5.6 and r.random() < .85 - d * .07; q = .84
            S.mesh([(x + a * q, y, z + b * q) for a, b in hexa] + [(x + a * q * .74, y - .25, z + b * q * .74) for a, b in hexa] + [(x + a * q * .66, y + .5, z + b * q * .66) for a, b in hexa],
                   [(k, (k + 1) % 6, 6 + (k + 1) % 6, 6 + k) for k in range(6)] + [(6 + k, 6 + (k + 1) % 6, 12 + (k + 1) % 6, 12 + k) for k in range(6)] + [tuple(range(12, 18))], ['#8a4414'] * 6 + ['#5a2a12'] * 6 + [r.choice(['#ffb52e', '#ffc850', '#f59a1c']) if lit else r.choice(['#4a2010', '#5a2a12', '#3a180e'])], 'Glow' if lit else 'Wax', lit=1.0 if lit else 1)
    S.foe('hive_queen', 0, 12.4, .5, 0, 2.7, pose=dict(ArmL=(-8, 0, 40), ArmR=(-8, 0, -40), WingL=(0, -18, 24), WingR=(0, 18, -24), Head=(10, 0, 4)))
    S.foe('hive_guard', -2.7, 10, 0, 16, 1.75, pose=dict(LegL=(8, 0, 0))); S.foe('hive_guard', 2.8, 10.2, 0, -16, 1.75, pose=dict(LegR=(8, 0, 0)))
    S.foe('glow_moth', -3.1, 11.6, 3.9, 20, 1.5, pose=wings(14)); S.foe('glow_moth', 3.6, 12.8, 4.5, -24, 1.4, pose=wings(-12)); S.foe('buzz_fly', 1.95, 7.5, 1.9, -30, 1.2, pose=wings(20))
    S.foe('worker_ant', -1.6, 6.6, 0, 26, 1.35); S.foe('bombardier_bug', 1.75, 7.8, 0, -24, 1.35)
    for x, y, s, a in ((-4.4, 9, 2.6, 0), (4.5, 9.4, 2.6, 0), (-5.6, 12, 3.6, 0), (5.8, 12.5, 3.6, 0)): S.prop('hive', 'prop_1', x, y, .3, a, s)
    for x, y, a, s in ((-3.3, 5.6, 20, 1.5), (3.4, 6.2, -10, 1.6), (-3.9, 7.9, 60, 1.6)): S.prop('hive', 'prop_2', x, y, .42, a, s)
    S.prop('hive', 'prop_6', 3.6, 7.8, .42, 0, 1.6); S.prop('hive', 'prop_4', -2.7, 4.8, .3, 10, 1.4); S.prop('hive', 'prop_5', 4.6, 7.4, .4, -20, 2)
    for x, y, z, s in ((-3.4, 6, 6.2, 2.6), (3.6, 7, 6.8, 3), (-1.6, 9, 8.4, 3), (1.4, 8, 7.9, 2.4), (-5.4, 9, 7.4, 3.6), (5.8, 10, 8, 3.8)): S.prop('hive', 'prop_1', x, y, z, 0, s, tilt=(180, 0), shade=.35)
    hero(S, 'hive', 'amethyst', -.35, 5.6, '#b070ff', 24, 0, 1.2); S.mark('heart', (0, 18, 4.6))
    S.area('#ffb040', 1300, (0, 17, 5.4), (0, 9, 2), 5); S.spot('#fff0d8', 3800, (-2.6, 3.5, 4.2), (0, 12.3, 4.6), 18, .9, .5); S.area('#a050ff', 260, (6, 7, 1.5), (0, 12, 2.5), 3)
    look(S, .9, 9, 54)


@painting('zone_hive')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#2a0f10'), (.4, '#c8681c'), (1, '#4a1e10')]); pic, a, far, who = P.compose(r, n, sky, '#d87a28', .24, .3, .55, 1.3, .25)
    back = P.smooth(.215, .28, far); pic = pic + (P.glow(pic * 0, at['heart'], .30, '#ffb436', .75)) * back[..., None]
    pic = P.beam(pic, P.shafts(n, (at['heart'][0], at['heart'][1] - .05), 9, (-100, 100), 13, .5, .8), '#ffc060', .16, .12 + .88 * back)
    pic = P.rim(pic, who, (.4, -1), '#ffd070', 1.6, .0034); pic = P.rim(pic, who, (-1, -.3), '#ffb050', .8, .003); pic = P.glow(pic, at['gem'], .08, '#9a40ff', .35)
    pic = P.specks(pic, 4, 130, ['#ffd870', '#ffb040'], (.0008, .003), (.03, .05, .97, .9), .9)
    c = P.grade(P.bloom(pic, .95, .45), 1.1, 1.15, sat=1.1, shadows='#2a1248', lights='#ffdc90', split=.17); return P.vignette(c, (.5, .5), (.6, .6), .62, '#12060c'), who


# ================================================================ 5 Atlantic Deep

@scene('zone_ocean', land=.592, room=.85)
def _(S):
    S.ambient(('#4fb0c8', '#1f6078', '#123848'), .5)
    S.ground(['#8fae9a', '#7da292', '#a0b8a0', '#6f988e'], (-50, 50), (-2, 70), 0, 1.4, .10, shape=lambda x, y: .28 * math.sin(x * .5 + y * .25) * min(1, max(0, (abs(x) - 1.5) / 3)) + .03 * max(0, y - 14))
    S.foe('atlantic_leviathan', .1, 12.6, 0, 10, 2.75, pose=snake(8, .13, .9, 1.4, Head=(20, 0, -6)))
    S.foe('hammer_shark', -7.8, 20, 5.8, 60, 2.1, pose=dict(Tail=(0, 18, 0)), tilt=(0, -8)); S.foe('hammer_shark', 6.2, 22, 6.6, -70, 2.2, pose=dict(Tail=(0, -18, 0)))
    for x, y, z, s in ((-2.9, 10.6, 2.9, 1.6), (3.6, 13, 4.0, 1.5), (-8.6, 17, 4.9, 1.8), (2.7, 9.2, 3.0, 1.25)): S.foe('jelly_drifter', x, y, z, x * 8, s, tilt=(8, x * 2)); S.lamp('#ff7ad0', 16 * s, (x, y - .8, z + .7))
    S.foe('siren', -3.05, 9.0, .55, 26, 1.6, pose=dict(ArmL=(-20, 0, 20))); S.foe('drowned_sailor', 2.9, 8.8, 0, -24, 1.45, pose=walk(ArmR=(-110, 0, -20))); S.foe('puffer', 1.9, 6.9, 1.35, -34, 1.05); S.foe('reef_crab', -1.6, 6.4, 0, 20, 1.15, pose=dict(ArmL=(-30, 0, 20), ArmR=(-30, 0, -20)))
    S.prop('ocean', 'source', -6.6, 18, .2, 24, 6.4); S.prop('ocean', 'prop_6', 5.4, 15, 0, -20, 5, tilt=(0, 14)); S.prop('ocean', 'prop_4', 4.4, 10.8, 0, -24, 2.4, tilt=(0, 10)); S.prop('ocean', 'rock', -3.1, 9.2, -.1, 0, 1.8)
    scatter(S, 'ocean', ['prop_1', 'prop_2', 'prop_5', 'prop_2'], 16, (-9, 9), (10, 20), 0, (1.6, 3.2), 5, 3.8)
    for x, y, k, s, a in ((-3.3, 4.6, 'prop_1', 2.2, 10), (3.4, 4.9, 'prop_2', 2.4, 0), (-3.9, 6.6, 'prop_5', 1.9, 0), (3.6, 6.9, 'prop_5', 1.8, 60), (4.4, 7.8, 'prop_1', 2.5, 30)): S.prop('ocean', k, x, y, 0, a, s)
    for x, y, s, a in ((-2.2, 2.4, 2.4, 0), (2.3, 2.3, 2.5, 40), (-3.0, 3.2, 3.4, 70)): S.prop('ocean', 'prop_2', x, y, -.4, a, s, shade=.18)
    hero(S, 'ocean', 'topaz', .62, 5.6, '#ffd050', 34, 0, 1.4); S.mark('sting', (2.7, 9.2, 3.45)); S.mark('lure', (1.6, 10.6, 5.2))
    S.spot('#c8fff0', 5200, (-3, 7, 17), (.3, 12, 2.6), 34, .9, .8); S.sun('#8fe0f0', 1.3, (.3, .3, -1), 8); S.area('#30a0d0', 420, (7, 8, 3), (0, 12, 3), 4)
    look(S, .8, 9, 54)


@painting('zone_ocean')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#8fe6e0'), (.12, '#46b8c8'), (.35, '#1a7f9c'), (.6, '#0f5876'), (1, '#0a3a54')]); sky = P.glow(sky, (.42, -.04), .34, '#eafff0', 1.1, .6)
    pic, a, far, who = P.compose(r, n, sky, '#17789a', .17, .24, .97, 1.2, .2)
    cs = P.noise(n, 26, 5, 2, .5, (1, 3)); cs = np.exp(-np.abs(P.warp(cs, P.noise(n, 9, 6, 2) * .02, P.noise(n, 9, 7, 2) * .01)) * 9); pic = pic * (1 + .55 * cs * P.smooth(.62, .8, P.grid(n)[1]) * a)[..., None]
    pic = P.beam(pic, P.shafts(n, (.42, -.25), 5, (-38, 44), 11, .5, 1.35, .7), '#b8fff0', .34, .3 + .7 * P.smooth(.12, .28, far))
    pic = P.rim(pic, who, (-.3, -1), '#c0fff0', 1.4, .0034); pic = P.glow(pic, at['gem'], .09, '#ffb020', .4); pic = P.bolt(pic, at['gem'], at['sting'], 12, '#ffd860', .8, .12, .0016)
    pic = P.specks(pic, 8, 110, ['#c8fff4', '#8fe8ff'], (.0008, .0045), (.02, .1, .98, .9), .7)
    c = P.grade(P.bloom(pic, .9, .45), 1.12, 1.15, sat=1.1, shadows='#0a2a5a', lights='#e0ffe0', split=.15); return P.vignette(c, (.5, .5), (.62, .62), .6, '#031420'), who


# ================================================================ 6 Marble and Gold

@scene('zone_marble', land=.592, room=.85)
def _(S):
    S.ambient(('#d8d4e4', '#c0ac94', '#8a7058'), .5)
    for j in range(26):
        for i in range(-6, 7): S.prop('marble', 'floor_2' if i == 0 else ('floor', 'floor', 'floor_3')[(i * 3 + j) % 3], i, 2 + j, 0, 0, 1)
    for j in range(8):
        y = 5.4 + j * 3.3
        for k in (-1, 1): S.prop('marble', 'prop_1', k * 4.7, y, 0, 0, 5.6, shade=1 if j else .55); S.prop('marble', 'prop_1', k * 8.6, y + 1.2, 0, 0, 5.6)
    for k in (-1, 1): S.mesh([(k * 4.1, 3, 7), (k * 5.3, 3, 7), (k * 5.3, 32, 7), (k * 4.1, 32, 7), (k * 4.1, 3, 8), (k * 5.3, 3, 8), (k * 5.3, 32, 8), (k * 4.1, 32, 8)], [(0, 1, 2, 3), (0, 1, 5, 4), (0, 3, 7, 4), (1, 2, 6, 5), (4, 5, 6, 7)], ['#d8c8b0', '#f0e4d0', '#fff4e0', '#d0b890', '#c8b8a0'])
    S.prop('marble', 'source', 0, 31, 0, 0, 7.5)
    S.foe('colossus_of_aurum', 0, 13.4, 0, 6, 2.75, pose=dict(LegL=(-30, 0, 0), LegR=(24, 0, 0), ArmL=(34, 0, 24), ArmR=(-52, 0, -26), Head=(8, 0, 0), Body=(5, 0, 0)))
    for j in range(5):
        for k in (-1, 1): S.foe('gold_centurion', k * 3.15, 10.2 + j * 3.1, 0, -k * (14 - j), 1.55)
    S.foe('coin_mimic', -2.1, 7.0, .1, 24, 1.45, pose=dict(LegL=(40, 0, 0), LegR=(-40, 0, 0), Head=(-14, 0, 0))); S.foe('marble_hound', 2.0, 8.0, 0, -22, 1.5, pose=gallop(30)); S.foe('cherub', 3.2, 13, 4.4, -22, 1.35, pose=wings(-10))
    S.prop('marble', 'prop_4', -3.4, 5.6, 0, 20, 1.6); S.prop('marble', 'prop_4', 3.5, 6.2, 0, -30, 1.8); S.prop('marble', 'prop_3', 3.6, 4.4, 0, -20, 1.7); S.prop('marble', 'prop_2', -3.5, 4.3, 0, 0, 1.8)
    hero(S, 'marble', 'garnet', -.4, 5.6, '#ff5070', 14, 10, .9); S.mark('door', (0, 31, 6))
    S.sun('#ffe2b0', 4.8, (.72, .28, -.62), 1.5); S.area('#fff0d0', 1500, (0, 27, 8), (0, 10, 1), 7); S.area('#a0b0ff', 200, (6, 5, 3), (0, 13, 3), 4)
    look(S, .8, 8.6, 54)


@painting('zone_marble')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#a89ac8'), (.3, '#f0d8b8'), (.6, '#fff4d8'), (1, '#e8d0a0')]); sky = P.clouds(sky, 6, '#ffffff', '#c8b0c8', 3, .0, .4, bottom=.6)
    pic, a, far, who = P.compose(r, n, sky, '#ffe9c4', .22, .34, .92, 1.25, .1); back = P.smooth(.2, .34, far)
    pic = pic + P.glow(pic * 0, at['door'], .24, '#ffe4a8', .6) * back[..., None]
    pic = P.beam(pic, P.shafts(n, (-.12, -.12), 12, (28, 74), 9, .5, 1.6, .5), '#ffe8b0', .30, .14 + .86 * back)
    pic = P.rim(pic, who, (-1, -.7), '#fff4c8', 1.3, .0034); pic = P.specks(pic, 5, 130, ['#fff0b0', '#ffd860'], (.0007, .0026), (.03, .08, .97, .9), .8)
    c = P.grade(P.bloom(pic, 1., .4), .74, 1.2, sat=1.16, shadows='#3a2a6a', lights='#ffe8a8', split=.15); return P.vignette(c, (.5, .5), (.64, .64), .5, '#1a1024'), who


# ================================================================ 7 Frozen Reach

@scene('zone_ice', land=.578, room=.85)
def _(S):
    S.ambient(('#4a7ac8', '#3a5a9a', '#2a3a70'), .55)
    S.ground(['#cfe2f8', '#bcd6f4', '#e2eefc', '#aac8ee'], (-50, 50), (-2, 80), .16, 1.6, .10, shape=lambda x, y: (-.4 if abs(x + .4 * math.sin(y * .4)) < 2.1 and y < 16 else .30 * min(1, (abs(x) - 1.6) / 3)) + .05 * max(0, y - 15))
    S.tiles('ice', ['....'] * 14, -1.5, 2, 0, floors=('floor', 'floor', 'floor_2', 'floor_3'))
    S.foe('frost_wyrm', -.2, 12.4, .1, 16, 2.9, pose=snake(10, .16, .62, 2.2, WingL=(0, 40, -6), WingR=(0, -40, 6), Head=(16, -14, 4)))
    S.foe('yeti_cub', -2.95, 8.8, .15, 22, 1.65, pose=dict(ArmR=(0, 0, -150), ArmL=(-20, 0, 24), LegL=(-10, 0, 0))); S.foe('icicle_lancer', 2.35, 8.6, .1, -20, 1.55, pose=walk(18)); S.foe('icicle_lancer', 3.4, 10.4, .2, -18, 1.55, pose=walk(-18)); S.foe('frostling', -1.55, 6.3, 0, 22, 1.2, pose=cheer(60))
    S.foe('frost_owl', -3.4, 11.4, 4.0, 22, 1.4, pose=wings(18)); S.foe('woolly_mammoth', -5.8, 15.6, .3, 26, 2.6); S.foe('aurora_wisp', 3.5, 13, 4.1, -20, 1.6)
    for x, y, s in ((-7.6, 13, 4.2), (7.4, 14, 4.6), (-10, 18, 5), (10.6, 19, 5.4), (-5, 22, 5), (5.2, 21, 5.4), (-14, 25, 6), (14, 26, 6), (0, 28, 6)): S.prop('ice', 'prop_1', x, y, .3, x * 20, s)
    for x, y, s, a in ((4.6, 12.6, 3.4, 0), (-4.4, 11.8, 2.8, 30), (3.7, 5.4, 1.5, 20), (-3.6, 4.6, 1.5, 60)): S.prop('ice', 'prop_2', x, y, .1, a, s)
    S.prop('ice', 'prop_5', 3.4, 6.6, .2, 200, 2.3); S.lamp('#ffb050', 60, (3.0, 6.3, 1.9)); S.prop('ice', 'prop_4', 5.0, 9.6, .2, -30, 2.4); S.lamp('#ff9040', 50, (4.4, 8.7, .8)); S.prop('ice', 'prop_3', -3.7, 6.4, .2, 24, 1.6)
    hero(S, 'ice', 'ruby', .4, 5.6, '#ff5a40', 40, 10, 1.5); S.mark('lamp', (3.1, 6.6, 1.72))
    S.sun('#8fc0ff', 2.0, (-.5, .35, -.8), 3); S.area('#50ffc0', 900, (-5, 18, 12), (0, 11, 3), 6); S.spot('#cfe8ff', 1700, (5, 5, 9), (0, 12.4, 3.6), 32, .8, .6); S.area('#c060ff', 420, (7, 15, 7), (0, 12, 4), 4)
    look(S, .85, 8.8, 54)


@painting('zone_ice')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#0a1440'), (.35, '#173a7c'), (.58, '#3a78b8'), (.68, '#9fd0ea'), (1, '#c8e0f4')]); sky = P.stars(sky, 3, 500, .5)
    x, y = P.grid(n)
    for seed, base, col, k in ((3, .36, '#30ffb0', .95), (8, .27, '#50a0ff', .55), (13, .42, '#b060ff', .5)):
        path = base + P.noise(n, 1.6, seed, 3, .5)[n // 3][None] * .07 + .05 * np.sin(x * 5 + seed); d = y - path; rays = .55 + .45 * P.noise(n, 34, seed + 1, 2, .5, (1, .02))[n // 2][None]
        sky = sky + P.lin(col) * (np.where(d < 0, np.exp(d / .13), np.exp(-d / .012)) * rays * k)[..., None]
    sky = P.ridge(sky, .585, '#4a78b0', 7, .06, 5, .002, foot='#a8d0ec'); sky = P.ridge(sky, .62, '#7aa8d4', 12, .04, 4, .002, foot='#c0dcf0')
    pic, a, far, who = P.compose(r, n, sky, '#6aa0d8', .22, .4, .9, 1.3, .3)
    pic = P.rim(pic, who, (-.4, -1), '#80ffd8', 1.3, .0034); pic = P.rim(pic, who, (1, -.4), '#c8a0ff', .8, .003); pic = P.glow(pic, at['gem'], .1, '#ff4020', .42); pic = P.glow(pic, at['lamp'], .07, '#ffa040', .7)
    pic = P.specks(pic, 5, 330, '#f4faff', (.0008, .0034), (0, 0, 1, 1), .75); pic = P.specks(pic, 6, 26, '#f4faff', (.004, .008), (0, 0, 1, 1), .45, soft=.0025)
    c = P.grade(P.bloom(pic, .95, .45), 1.12, 1.14, sat=1.12, shadows='#101a5a', lights='#f0f8ff', split=.12); return P.vignette(c, (.5, .5), (.64, .64), .55, '#060a24'), who


# ================================================================ 8 The Haunted Attic

def timber(S, a, b, w=.35, col='#4a3040', **k):
    """A beam of wood between two points."""
    from mathutils import Vector
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.cross(Vector((0, 1, 0))); u = (u if u.length > .1 else d.cross(Vector((1, 0, 0)))).normalized() * w / 2; v = d.cross(u).normalized() * w / 2
    p = [q + s * u + t * v for q in (a, b) for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; return S.mesh([tuple(q) for q in p], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], col, 'Wood', **k)


@scene('zone_haunted', land=.592, room=.85)
def _(S):
    S.ambient(('#3a3470', '#2a2248', '#1a1228'), .5)
    S.tiles('haunted', ['.............'] * 17, -6, 1.5, 0, floors=('floor', 'floor', 'floor_2', 'floor_3'))
    # the gable: planks, a round window, rafters
    r = random.Random(3); W = 17.5; top = 11.5; wx, wz, wr = 2.9, 6.9, 1.35
    for i in range(-9, 10):
        x0, x1 = i * .9 - .43, i * .9 + .43; h = lambda x: top - abs(x) * 1.05
        if min(h(x0), h(x1)) < .5: continue
        cut = [(x0, 0, h(x0))]; near = abs(i * .9 - wx) < wr + .3
        if near: k = math.sqrt(max(.01, (wr + .2) ** 2 - (i * .9 - wx) ** 2)); S.mesh([(x0, W, 0), (x1, W, 0), (x1, W, wz - k), (x0, W, wz - k)], [(0, 1, 2, 3)], r.choice(['#5a4470', '#4e3c66', '#665080']), 'Wood'); lo = wz + k
        else: lo = 0
        S.mesh([(x0, W, lo), (x1, W, lo), (x1, W, h(x1)), (x0, W, h(x0))], [(0, 1, 2, 3)], r.choice(['#5a4470', '#4e3c66', '#665080']), 'Wood')
    ring = [(wx + math.sin(math.radians(a * 22.5)), wz + math.cos(math.radians(a * 22.5))) for a in range(16)]
    for q in range(16): p0, p1 = ring[q], ring[(q + 1) % 16]; s = lambda p, k: (wx + (p[0] - wx) * k, wz + (p[1] - wz) * k); a0, a1, b0, b1 = s(p0, 2.05), s(p1, 2.05), s(p0, 1.28), s(p1, 1.28); S.mesh([(*a0[:1], W - .3, a0[1]), (a1[0], W - .3, a1[1]), (b1[0], W - .3, b1[1]), (b0[0], W - .3, b0[1])], [(0, 1, 2, 3)], '#8a6a5a', 'Wood')
    for k in (-1, 1): S.mesh([(k * 6.9, W + .3, -1), (k * 26, W + .3, -1), (k * 26, W + .3, 16), (k * 6.9, W + .3, 16)], [(0, 1, 2, 3)], '#3a2c50', 'Wood')
    timber(S, (wx - 1.3, W - .3, wz), (wx + 1.3, W - .3, wz), .16, '#7a5a50'); timber(S, (wx, W - .3, wz - 1.3), (wx, W - .3, wz + 1.3), .16, '#7a5a50')
    for y in (8.5, 12.2, 16.2):
        for k in (-1, 1): timber(S, (k * 9.8, y, 1), (0, y, 11), .5, '#5a3c48')
        timber(S, (-6.5, y, 7.4 if y < 16 else 5.0), (6.5, y, 7.4 if y < 16 else 5.0), .42, '#4e3440') if y > 9 else None
    for k in (-1, 1): S.mesh([(k * 10.2, 2, .8), (0, 2, 11.8), (0, 18, 11.8), (k * 10.2, 18, .8)], [(0, 1, 2, 3)], '#3a2a48', 'Wood')
    S.foe('the_landlord', -.1, 12, 0, 4, 2.6, pose=dict(ArmL=(-62, 0, 34), ArmR=(-20, 0, -40), LegL=(-18, 0, 0), LegR=(14, 0, 0), Head=(10, 0, 0)))
    S.foe('sheet_ghost', -3.1, 10.2, 2.9, 24, 1.6, pose=cheer(40)); S.foe('sheet_ghost', 3.7, 12.6, 2.9, -24, 1.7, pose=cheer(60)); S.foe('sheet_ghost', -4.4, 14.5, 4.6, 20, 1.5, pose=cheer(20))
    for x, y, z in ((-3.1, 9.6, 3.5), (3.7, 12, 3.6)): S.lamp('#50ffd0', 30, (x, y, z))
    S.foe('creepy_doll', 1.9, 7.4, 0, -20, 1.4, pose=dict(ArmL=(-70, 0, 10), ArmR=(-70, 0, -10), Head=(0, 0, 18))); S.foe('attic_rat', 1.25, 5.9, 0, -30, 1.15, pose=gallop(20)); S.foe('candle_wisp', -2.2, 8.3, .1, 16, 1.4); S.lamp('#ffb040', 70, (-2.0, 7.7, 1.7)); S.foe('jack_in_box', 3.4, 9.2, 0, -22, 1.5, pose=dict(Head=(0, 0, -16), Seg1=(0, 0, -8)))
    for p, x, y, a, s in (('prop_1', -4.9, 12.5, 14, 3.4), ('source', 5.4, 15, -18, 3.5), ('prop_3', -4.4, 9.4, 40, 2), ('rock', 4.6, 10.6, -24, 1.9), ('prop_4', 3.3, 5.8, -20, 1.5), ('prop_6', -5.8, 15.5, 40, 2.4), ('prop_5', 4.6, 7.4, -40, 2.4)): S.prop('haunted', p, x, y, 0, a, s)
    S.prop('haunted', 'prop_2', -3.35, 5.4, 0, 0, 1.9); S.lamp('#ffa040', 44, (-3.1, 5.0, 2.2)); S.prop('haunted', 'prop_2', 2.7, 2.7, -.3, 0, 1.8, shade=.4); S.lamp('#50ffb0', 90, (4.9, 14.0, 2.4))
    hero(S, 'haunted', 'heliodor', -.35, 5.6, '#ffc040', 46, 0, 1.4); S.mark('window', (wx, W, wz)); S.mark('candle', (-3.0, 5.4, 1.55)); S.mark('wisp', (-2.2, 8.3, 1.2)); S.mark('door', (5.2, 14.4, 2.6))
    S.spot('#ffb060', 1500, (.3, 6.2, .5), (-.1, 12, 3.2), 62, .6, .12); S.spot('#9ab8ff', 7000, (wx + 4, W + 9, wz + 8), (-1.4, 10, 0), 20, .3, .2); S.area('#5060ff', 260, (6, 8, 7), (0, 12, 3), 4)
    look(S, .8, 9.2, 54, roll=1.5)


@painting('zone_haunted')
def _(r, n, at):
    w = at['window']; sky = P.gradient(n, [(0, '#2a4a9a'), (1, '#6a90d8')]); sky = P.disc(sky, (w[0] + .012, w[1] - .008), .05, '#f4f0d0', .002); sky = P.glow(sky, w, .1, '#dfe8ff', .9)
    pic, a, far, who = P.compose(r, n, sky, '#4a3a8a', .22, .5, .35, 1.3, .2); back = P.smooth(.18, .27, far)
    pic = P.beam(pic, P.shafts(n, (w[0] + .16, w[1] - .24), 5, (-50, -26), 5, .7, 1.05, .8) * P.smooth(w[1] - .01, w[1] + .07, P.grid(n)[1]), '#a8c0ff', .38, .25 + .75 * back)
    pic = P.rim(pic, who, (1, -1), '#a0b8ff', 1.3, .0034); pic = P.rim(pic, who, (-.4, 1), '#ff9a40', .8, .003)
    for k, s, c, g in (('gem', .1, '#ffa020', .45), ('candle', .07, '#ff9030', .55), ('wisp', .09, '#ff9030', .4), ('door', .1, '#30ff9a', .3)): pic = P.glow(pic, at[k], s, c, g)
    pic = P.specks(pic, 5, 170, ['#ffe0a0', '#c0d0ff'], (.0006, .0022), (.02, .05, .98, .95), .75)
    c = P.grade(P.bloom(pic, .85, .5), 1.25, 1.12, sat=1.14, shadows='#1a1458', lights='#ffd890', split=.17); return P.vignette(c, (.5, .5), (.6, .6), .62, '#08041a'), who


# ================================================================ 9 Security Zone

@scene('zone_security', land=.592, room=.85)
def _(S):
    S.ambient(('#33436a', '#2a3048', '#1a1c2a'), .55)
    S.tiles('security', ['...........'] * 16, -5, 1.5, 0, floors=('floor', 'floor', 'floor_2', 'floor_3'))
    S.foe('siege_tank', .3, 12.6, 0, -24, 3.0, pose=dict(Head=(-4, -12, 0), Body=(-3, 0, 0))); S.prop('security', 'source', -.4, 20, 0, 0, 7)
    for i in range(-5, 6):
        if abs(i) > 1: S.prop('security', 'wall_2' if i % 2 else 'wall', i * 2.6, 20.5, 0, 0, 2.6); S.prop('security', 'wall', i * 2.6, 20.5, 1.7, 0, 2.6)
    for x, y, s in ((-6.2, 16, 4.6), (6.4, 16.6, 4.8)): S.prop('security', 'prop_1', x, y, 0, -x * 5, s); S.mark('tower' + ('L' if x < 0 else 'R'), (x, y - .8, s * 1.14))
    for i, (x, y) in enumerate(((-3.0, 9.0), (-4.2, 10.6), (3.1, 9.2), (4.3, 10.8))): S.foe('riot_shield', x, y, 0, -x * 5, 1.7, pose=walk(20 if i % 2 else -20))
    S.foe('guard_dog', -1.6, 6.9, 0, 24, 1.5, pose=gallop(38)); S.area('#ffe0c0', 130, (-1.5, 3.5, 3), (0, 8, .6), 2); S.foe('security_guard', 2.1, 7.4, 0, -18, 1.5, pose=dict(ArmR=(-60, 0, -8), LegL=(-8, 0, 0), Head=(0, 0, 8))); S.foe('smoke_bomber', -4.6, 8.0, 0, 34, 1.6, pose=dict(ArmR=(0, 0, -140))); S.foe('apc', 6.2, 13.2, 0, -30, 2.2)
    S.prop('security', 'prop_2', 3.5, 5.4, 0, -14, 1.7); S.prop('security', 'prop_3', -3.5, 5.2, 0, 10, 1.6); S.prop('security', 'prop_5', -4.2, 6.9, 0, 24, 2); S.prop('security', 'prop_6', 5.0, 8.4, 0, -34, 2.3); S.prop('security', 'prop_4', -5.4, 12.6, 0, 24, 3.2); S.prop('security', 'rock', 4.0, 7.2, 0, 20, 1.5)
    hero(S, 'security', 'emerald', .45, 5.6, '#50ff9a', 26, 0, 1.3); S.mark('hit', (-.5, 10.6, 1.9)); S.mark('gate', (-.4, 19.6, 4)); S.mark('eyeL', (-.5, 10.6, 3.7)); S.mark('eyeR', (.9, 10.6, 3.7)); S.mark('muzzle', (.9, 9.4, 3.8))
    for x, y, z in ((-3.4, 18.6, 5.6), (2.6, 18.6, 5.6), (0, 18.4, 2)): S.lamp('#ff2a20', 320, (x, y, z))
    S.spot('#dfe8ff', 5200, (-6.0, 15, 5.4), (0, 9, 0), 40, .6, .3); S.spot('#e8f0ff', 6500, (6.2, 5.5, 10), (0, 12.4, 2.6), 30, .7, .5); S.area('#ff3a28', 900, (-7, 15, 5), (0, 12, 2.5), 3); S.area('#4a70ff', 380, (7, 8, 2), (0, 12, 2), 4)
    look(S, .8, 7.6, 54)


@painting('zone_security')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#070b1c'), (.35, '#141c3c'), (.6, '#4a2840'), (.68, '#8a3a3a'), (1, '#2a2030')]); sky = P.clouds(sky, 14, '#4a3a5a', '#0c1024', 3, .1, .4, (1, 2.2), .0, .62, .8)
    x, y = P.grid(n)
    for (cx, cy), ang, w, k in ((at['towerL'], 28, 5, .6), (at['towerR'], -32, 5, .6), ((.12, .62), 14, 2.6, .3), ((.9, .62), -20, 2.6, .3)):
        dx, dy = x - cx, cy - y; a = np.degrees(np.arctan2(dx, dy)); d = np.sqrt(dx * dx + dy * dy); m = np.exp(-((a - ang) / w) ** 2 * 1.6) * np.clip(1 - d / 1.1, 0, 1) * (dy > -.02) * P.smooth(0, .06, d); sky = sky + P.lin('#cfe0ff') * (m * k)[..., None]
    pic, a, far, who = P.compose(r, n, sky, '#6a2c3a', .2, .4, .7, 1.3, .35); back = P.smooth(.2, .32, far)
    smoke = P.smooth(-.1, .9, P.warp(P.noise(n, 4, 22, 5, .55, (1, 2.4)), P.noise(n, 4, 23, 3) * .05, P.noise(n, 4, 24, 3) * .03)) * P.smooth(.42, .7, y) * (1 - P.smooth(.76, .92, y)) * (.1 + .9 * P.smooth(.13, .24, far)); pic = pic * (1 - smoke[..., None] * .55) + P.lin('#b84a48') * (smoke * .4)[..., None]
    pic = pic + P.glow(pic * 0, at['gate'], .22, '#ff2018', .5) * back[..., None]
    pic = P.rim(pic, who, (-1, -.6), '#ff5a48', 1.6, .0036); pic = P.rim(pic, who, (1, -1), '#d8e8ff', 1.1, .003)
    for k, s, c, g in (('gem', .09, '#20ff80', .35), ('towerL', .05, '#e8f0ff', .6), ('towerR', .05, '#e8f0ff', .6)): pic = P.glow(pic, at[k], s, c, g)
    pic = fire(pic, at, at['hit'], '#50ff90', '#f0fff0', .8, .04)
    pic = P.specks(pic, 5, 130, ['#c8d8ff'], (.0005, .0011), (0, 0, 1, .95), .5, streak=(-.004, .022))
    c = P.grade(P.bloom(pic, .9, .5), 1.2, 1.14, sat=1.1, shadows='#141c50', lights='#ffe8d8', split=.15); return P.vignette(c, (.5, .5), (.62, .62), .58, '#04060f'), who


# ================================================================ 10 Mad Laboratory

@scene('zone_techno', land=.592, room=.85)
def _(S):
    S.ambient(('#4a4aa8', '#38347a', '#20204a'), .5)
    S.tiles('techno', ['....####', '###....###', '###....###', '###....###', '##.....###', '##......##', '###....###', '###.....##', '##......##', '###....###', '###....###', '####..####'], -5, 3); S.tiles('techno', ['##############'] * 4, -7, 15, 0)
    S.prop('techno', 'source', 0, 19.5, .3, 0, 7.4); S.foe('mad_scientist', 0, 12.2, 0, -6, 2.75, pose=dict(ArmL=(-10, 0, 46), ArmR=(-6, 0, -40), Head=(0, 0, 8), Body=(-4, 0, 0)))
    for x, y, s in ((-4.6, 12.6, 4.3), (4.7, 12.8, 4.3), (-8, 18, 5), (8, 18, 5)): S.prop('techno', 'prop_1', x, y, .4, 0, s); S.mark(f'coil{"L" if x < 0 else "R"}{"" if abs(x) < 6 else 2}', (x, y, .4 + s * 1.0))
    S.foe('big_mech', -3.0, 10.0, 0, 22, 1.65, pose=walk(20, ArmR=(-70, 0, -20))); S.foe('robot_walker', 2.1, 7.7, 0, -20, 1.4, pose=run(40, 50)); S.foe('saw_roller', -1.75, 6.5, 0, 30, 1.25); S.foe('missile_bush', 3.2, 9.6, 0, -18, 1.55); S.foe('scout_drone', 2.9, 10.5, 3.4, -18, 1.8, tilt=(10, 8))
    for p, x, y, a, s in (('prop_2', -3.9, 7.4, 20, 2), ('prop_3', 3.7, 6.2, -10, 1.6), ('prop_5', -3.6, 5.2, 34, 1.6), ('prop_4', 4.4, 8.4, -40, 2.4), ('prop_6', -5.2, 9.6, 10, 2.4), ('prop_2', 5.6, 10.4, -10, 2.4)): S.prop('techno', p, x, y, .42, a, s)
    hero(S, 'techno', 'citrine', .35, 5.6, '#ffc030', 40, 0, 1.4); S.mark('portal', (0, 19, 4.6)); S.mark('hair', (0, 11.8, 5.3))
    S.area('#30e8ff', 2300, (0, 18, 5), (0, 9, 1.5), 5); S.area('#ff40b0', 800, (-7, 9, 4), (0, 12, 3), 3); S.spot('#e8e0ff', 2000, (4.5, 5, 7), (0, 12, 3.2), 32, .8, .5); S.lamp('#80ffff', 260, (0, 10.6, 6.0)); S.lamp('#ff50c0', 60, (4, 6.5, 2))
    look(S, .85, 8.6, 54)


@painting('zone_techno')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#0a0a2e'), (.4, '#28247a'), (.62, '#3a4ac0'), (1, '#14143a')]); x, y = P.grid(n)
    for k in range(13): c = np.exp(-((x - .04 - k * .077) / .012) ** 2) * (.35 + .65 * (np.sin(y * (60 + k * 13) + k) > .2)); sky = sky + P.lin(['#20c0ff', '#ff40b0', '#7050ff'][k % 3]) * (c * .16)[..., None]
    pic, a, far, who = P.compose(r, n, sky, '#4038b0', .22, .4, .6, 1.3, .3); back = P.smooth(.2, .31, far)
    pic = pic + P.glow(pic * 0, at['portal'], .22, '#30e0ff', .8) * back[..., None]; pic = P.beam(pic, P.shafts(n, at['portal'], 9, (-179, 179), 22, .5, .75), '#50e0ff', .2, .1 + .9 * back)
    pic = P.rim(pic, who, (.2, -1), '#80f4ff', 1.6, .0034); pic = P.rim(pic, who, (-1, -.2), '#ff60c0', 1.1, .0032)
    for i, (p, q) in enumerate((('coilL', 'hair'), ('coilR', 'hair'), ('coilL', 'coilL2'), ('coilR', 'coilR2'), ('coilL', 'portal'))): pic = P.bolt(pic, at[p], at[q], 40 + i, '#a0f0ff', 1.0 if i < 2 else .6)
    pic = P.glow(pic, at['gem'], .09, '#ffb020', .4); pic = P.specks(pic, 5, 130, ['#80f0ff', '#ff80d0'], (.0007, .0024), (.02, .05, .98, .95), .8)
    c = P.grade(P.bloom(pic, .9, .5), 1.12, 1.14, sat=1.1, shadows='#1c1060', lights='#e0f8ff', split=.14); return P.vignette(c, (.5, .5), (.62, .62), .55, '#06041a'), who


# ================================================================ 11 False Beings

@scene('zone_false_beings', land=.578, room=.85)
def _(S):
    S.ambient(('#f0c0c8', '#d08a98', '#a05a70'), .6)
    r = random.Random(11); plan = ['  ..#..  ', ' ##....# ', '##....## ', ' ##...###', '##....## ', '###....##', '##....###', ' ##....# ', '##.....##', ' ##...## ', '  #...#  ']; S.tiles('false_beings', plan, -4, 3.2)
    for i in range(26):
        x, y, z = r.uniform(-9, 9), r.uniform(9, 26), r.uniform(-.6, 9.5)
        if abs(x) < 3.4 and z < 7.4 and y < 16: continue
        S.prop('false_beings', r.choice(['floor', 'wall', 'prop_3', 'floor_2', 'prop_3', 'prop_5']), x, y, z, r.uniform(0, 360), r.uniform(.8, 1.6), tilt=(r.uniform(-70, 70), r.uniform(-70, 70)))
    S.foe('the_first_draft', 0, 12.4, 0, 0, 3.05, pose=dict(ArmL=(-20, 0, 96), ArmR=(-50, 0, -36), LegL=(-20, 0, 0), LegR=(14, 0, 0), Body=(4, 0, -4)))
    S.foe('mirror_self', -3.2, 9.2, .4, 22, 1.7, pose=dict(ArmL=(0, 0, 60))); S.foe('amalgamate', 2.5, 8.4, 0, -20, 1.6, pose=walk(24, 50)); S.foe('homunculus', -1.3, 6.8, 0, 20, 1.3, pose=dict(ArmL=(-90, 0, 6), ArmR=(-86, 0, -6), LegL=(18, 0, 0), LegR=(-18, 0, 0))); S.foe('stitched_angel', 3.3, 11.2, 3.3, -18, 1.6, pose=wings(20)); S.foe('faceless', -4.6, 12.6, .4, 20, 1.9, pose=dict(ArmL=(-20, 0, 20))); S.foe('chimera', 4.4, 12.4, .4, -26, 1.9, pose=dict(LegFR=(-24, 0, 0)))
    for p, x, y, a, s in (('prop_2', 3.3, 5.6, -10, 1.8), ('prop_4', -4.4, 7.2, 24, 2), ('prop_6', -4.2, 13.4, 0, 3.6), ('prop_1', 3.9, 8.0, -20, 1.8), ('prop_5', -3.4, 5.2, 20, 1.6), ('source', .6, 18.6, 0, 5.4), ('prop_6', 5.4, 16, 0, 4)): S.prop('false_beings', p, x, y, .4, a, s)
    hero(S, 'false_beings', 'aquamarine', .3, 5.6, '#40e0ff', 26, 0, 1.1); S.mark('head', (0, 12.4, 3.4))
    S.sun('#fff0e4', 3.6, (.5, .5, -.8), 3); S.area('#ff90b0', 700, (-6, 17, 7), (0, 12, 3), 5); S.area('#70d0ff', 300, (6, 7, 2), (0, 12, 2.5), 4)
    look(S, .85, 8.2, 54, roll=-2.5)


@painting('zone_false_beings')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#d8909c'), (.4, '#f4b8bc'), (.62, '#ffe0d8'), (1, '#e8a0a8')]); sky = P.clouds(sky, 17, '#ffe8e4', '#d88a9a', 2.4, -.05, .5, (1, 1.6), .0, .75, .7)
    pic, a, far, who = P.compose(r, n, sky, '#ffc8c8', .22, .34, .85, 1.3, .3); pic = P.rim(pic, who, (-1, -1), '#fff4ee', 1.3, .0034); pic = P.glow(pic, at['gem'], .08, '#20d0ff', .3)
    c = P.grade(P.bloom(pic, 1., .35), .92, 1.2, sat=1.14, shadows='#5a2068', lights='#fff0e4', split=.16); c = P.vignette(c, (.5, .5), (.66, .66), .35, '#4a1038')
    return P.unfinished(c, a, far, who, at['head'], 5), who


# ================================================================ 12 The Last Fire

@scene('zone_hell', land=.578, room=.85)
def _(S):
    S.ambient(('#7a2a20', '#5a2018', '#ff6a20'), .35)
    S.tiles('hell', ['####..####', '####..####', '###....###', '###....###', '##.....###', '##......##', '###....###', '###.....##', '##......##', '###....###', '###....###', '####..####'], -5, 3, walls=('wall', 'wall', 'wall_2'), floors=('floor', 'floor_2', 'floor_3', 'floor_3'))
    S.ground(['#ff7a18', '#ff9a28', '#ff5a10', '#5a1a10', '#40140e', '#ffb038', '#5a1a10'], (-50, 50), (-2, 90), -.35, 1.8, .05, 'Glow')
    # steps up to where it stands
    for i, (w, z) in enumerate(((3.2, -.1), (2.6, .15), (2.0, .4))): S.mesh([(-w, 11 + i * .7, z), (w, 11 + i * .7, z), (w, 19, z), (-w, 19, z), (-w, 11 + i * .7, z + .28), (w, 11 + i * .7, z + .28), (w, 19, z + .28), (-w, 19, z + .28)], [(0, 1, 5, 4), (4, 5, 6, 7), (0, 3, 7, 4), (1, 2, 6, 5)], ['#5a3438', '#7a4a48', '#4a2a30', '#4a2a30'])
    S.foe('archfiend', 0, 12.9, .75, 0, 2.75, pose=dict(WingL=(0, -26, 10), WingR=(0, 26, -10), ArmL=(-30, 0, 74), ArmR=(-36, 0, -58), Head=(12, 0, 0), LegL=(-10, 0, 4), LegR=(8, 0, -4)))
    S.foe('pit_lord', -3.4, 9.6, 0, 20, 1.75, pose=walk(16)); S.foe('brute_demon', 3.2, 10.2, 0, -20, 1.8, pose=dict(ArmL=(-60, 0, 30), ArmR=(-60, 0, -30))); S.foe('hellhound', 1.9, 7.0, 0, -24, 1.45, pose=gallop(36)); S.foe('imp', -1.6, 7.6, 1.0, 24, 1.3, pose=wings(26, ArmR=(-120, 0, 0))); S.foe('imp', -3.4, 13.4, 5.1, 24, 1.3, pose=wings(20)); S.foe('lava_slug', -2.1, 5.9, 0, 26, 1.2)
    for p, x, y, z, a, s in (('prop_4', -4.7, 12.2, .4, 20, 2.6), ('prop_4', 4.9, 12.4, .4, -20, 2.6), ('prop_5', -2.9, 12.0, 0, 0, 2.7), ('prop_5', 2.9, 12.0, 0, 0, 2.7), ('prop_2', -7.6, 14, 0, 0, 5), ('prop_2', 7.8, 14.6, 0, 60, 5.4), ('prop_2', -5.6, 18, 0, 30, 6.4), ('prop_2', 5.8, 18.6, 0, 10, 6), ('prop_3', -11, 40, -1, 0, 17), ('prop_3', 19, 46, -1, 60, 17), ('prop_6', -3.6, 6.8, .4, 0, 1.9), ('prop_6', 3.9, 7.6, .4, 40, 2), ('prop_1', 3.6, 5.4, .4, 0, 1.9), ('prop_1', -3.4, 4.8, .4, 60, 1.8)): S.prop('hell', p, x, y, z, a, s)
    for x, y in ((-2.9, 11.5), (2.9, 11.5)): S.lamp('#ff8020', 160, (x, y, 3.0))
    hero(S, 'hell', 'diamond', .3, 5.6, '#a0d8ff', 46, 0, 1.3); S.mark('hit', (-.3, 12, 3.1))
    S.area('#ff5a18', 2600, (0, 22, 3), (0, 12, 4), 6); S.area('#ff7a20', 460, (0, 8.6, .1), (0, 14, 4.6), 3); S.area('#ff4a10', 700, (-7, 10, 0), (0, 12, 3), 4); S.area('#8a50ff', 460, (6, 7, 7), (0, 13.6, 4), 3); S.spot('#ffe0c0', 1100, (-3, 5, 7), (0, 13.6, 5), 24, .8, .5)
    look(S, .85, 9.4, 54)


@painting('zone_hell')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#1c0610'), (.25, '#5a1018'), (.48, '#c03018'), (.62, '#ff8a30'), (.7, '#ffc060'), (1, '#ff6a20')]); sky = P.clouds(sky, 21, '#ff6a30', '#2a0810', 2.6, .12, .34, (1, 1.7), .0, .6, .9); sky = P.glow(sky, (.5, .5), .3, '#ff9030', .45)
    pic, a, far, who = P.compose(r, n, sky, '#ff7a30', .24, .5, .85, 1.3, .3); back = P.smooth(.22, .34, far)
    pic = P.beam(pic, P.shafts(n, (.5, .55), 3, (100, 260), 11, .45, .75), '#ffa040', .2, .05 + .95 * back)
    pic = P.rim(pic, who, (0, -1), '#ffb050', 1.0, .0034); pic = P.rim(pic, who, (-1, .3), '#ff7020', 1.2, .0034); pic = P.rim(pic, who, (1, -.4), '#c080ff', .8, .003); pic = P.glow(pic, at['gem'], .1, '#70c0ff', .45); pic = fire(pic, at, at['hit'], '#80d0ff', '#ffffff', .9, .0, .006)
    pic = P.specks(pic, 5, 260, ['#ffb040', '#ff7020', '#ffe080'], (.0008, .003), (0, .05, 1, .95), 1.0, streak=(.004, -.008))
    c = P.grade(P.bloom(pic, .9, .5), 1.06, 1.16, sat=1.08, shadows='#280a3a', lights='#ffe090', split=.16); return P.vignette(c, (.5, .5), (.62, .62), .6, '#0c0208'), who


# ================================================================ title: the Core, its gems, and everyone who wants it

FEARLESS = ('ruby', 'sapphire', 'emerald', 'topaz', 'amethyst')


def towards(x, y, tx, ty): return math.degrees(math.atan2(tx - x, -(ty - y)))


def mound(cx, cy, r, h): return lambda x, y: h * max(0, 1 - ((x - cx) ** 2 + (y - cy) ** 2) / r ** 2) ** .8


def shrine(S, x, y, z, cols=('#e8dcc8', '#c8b49c', '#f6ecd8'), k=1.):
    """Three round steps for the Core to stand on."""
    for i, (r, h) in enumerate(((3.0, .22), (2.3, .22), (1.7, .22))):
        r *= k; n, z0 = 16, z + i * .22; o = [(x + r * math.sin(2 * math.pi * k / n), y - r * math.cos(2 * math.pi * k / n)) for k in range(n)]
        S.mesh([(a, b, z0) for a, b in o] + [(a, b, z0 + h - .05) for a, b in o] + [(x + (a - x) * .97, y + (b - y) * .97, z0 + h) for a, b in o], [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)] + [(n + k, n + (k + 1) % n, 2 * n + (k + 1) % n, 2 * n + k) for k in range(n)] + [tuple(range(2 * n, 3 * n))], [cols[1]] * n + [cols[2]] * n + [cols[0]], 'Stone')
    return z + .66


@scene('title', land=.565)
def _(S):
    S.ambient(('#8a78c0', '#7a5a78', '#4a3448'), .5)
    hill = lambda x, y: .55 * math.sin(x * .22 + 1) * min(1, max(0, (y - 14) / 8)) + .055 * max(0, y - 13)
    S.ground(['#5a7a48', '#688a4e', '#4e6c44', '#77955a'], (-60, 60), (-2, 90), 0, 1.7, .10, shape=hill)
    top = shrine(S, 0, 9.4, 0, k=.74); S.core(0, 9.4, top, 0, 2.2, lit=.86); S.mark('core', (0, 9.4, top + 2.05)); S.lamp('#ffc890', 230, (0, 7.4, top + 2.2), .5); S.lamp('#ff90b0', 260, (0, 11, top + 2.4), .5)
    ring = [('topaz', -1.62, 8.28, .92), ('ruby', 1.62, 8.28, .92), ('sapphire', -2.45, 7.2, 1.1), ('emerald', 2.45, 7.2, 1.1), ('amethyst', -3.4, 8.9, 1.2), ('phoenix_ruby', 3.4, 8.9, 1.2)]
    glowc = dict(topaz='#ffd040', ruby='#ff5040', sapphire='#4a90ff', emerald='#40f090', amethyst='#a060ff', phoenix_ruby='#ff7030')
    for g, x, y, s in ring:  # the first two stand on the shrine's lowest step, above where the interface puts the logo
        z = .22 if abs(x) < 2 else hill(x, y); S.gem(g, x, y, z, x * 6, s, lit=1.05); S.lamp(glowc[g], 18, (x, y - .5, z + 1.1)); S.mark(g, (x, y, z + .75))
    r = random.Random(12); F = lambda id, x, y, s=1.4, z=None, **k: S.foe(id, x, y, hill(x, y) if z is None else z, towards(x, y, 0, 8.5) + r.uniform(-8, 8), s, **k)
    # the first rank, close enough to read
    F('tomato_trooper', -4.35, 10.4, 1.7, pose=run()); F('carrot_charger', 4.5, 10.6, 1.75, pose=dict(LegL=(50, 0, 0), LegR=(-46, 0, 0), Body=(10, 0, 0))); F('coin_mimic', -3.05, 12.2, 1.75, pose=dict(LegL=(40, 0, 0), LegR=(-40, 0, 0), Head=(-12, 0, 0))); F('yeti_cub', 3.1, 12.4, 1.8, pose=run(40, 90))
    F('mushroom_hopper', -5.6, 12.6, 1.8, pose=run(50)); F('mummy', 5.7, 13, 1.9, pose=dict(ArmL=(-90, 0, 0), ArmR=(-80, 0, 0), LegL=(20, 0, 0), LegR=(-20, 0, 0))); F('dire_wolf', -4.4, 14.6, 2, pose=gallop(44)); F('robot_walker', 4.5, 15, 2, pose=run(46)); F('slimey', -4.7, 9.0, 1.35); F('imp', 4.8, 9.2, 1.4, pose=run(36, 80))
    F('pumpkin_knight', -2.3, 16, 2.1, pose=run(36, 70)); F('closet_monster', 2.3, 16.4, 2.1, pose=run(36, 70)); F('guard_dog', -.9, 19, 2.1, pose=gallop(44)); F('creepy_doll', .9, 18.6, 2.1, pose=cheer(60))
    crowd = ['jungle_spearman', 'grape_cluster', 'cactus_walker', 'worker_ant', 'reef_crab', 'icicle_lancer', 'attic_rat', 'smoke_bomber', 'saw_roller', 'homunculus', 'brute_demon', 'drowned_sailor', 'snow_hare', 'onion_weeper', 'missile_bush', 'frostling', 'clay_double', 'marble_hound', 'octo_brawler', 'sand_golem', 'gold_centurion', 'hive_guard', 'riot_shield']
    for i in range(44): x, y = r.uniform(-11, 11), r.uniform(16.5, 29); F(crowd[i % len(crowd)], x, y, r.uniform(1.9, 2.5))
    for id, x, y, z, s in (('gloom_bat', -3.9, 12, 5.9, 1.6), ('vulture', 4.3, 13, 6.6, 1.7), ('sheet_ghost', -5.4, 14, 3.9, 1.8), ('buzz_fly', 5.8, 14, 5.0, 1.7), ('cherub', 2.6, 17, 8.8, 1.9), ('scout_drone', -2.4, 18, 9.2, 2.2)): F(id, x, y, s, z, pose=wings(20) if id not in ('sheet_ghost', 'scout_drone') else None)
    # the big ones, over the hill
    for id, x, y, z, s, a, p in (('elder_treant', -8.6, 28, .7, 5.2, 14, dict(ArmR=(-30, 0, -70), ArmL=(-50, 0, 40))), ('melon_king', 8.8, 29, .8, 5.2, -14, dict(ArmL=(0, 0, 110))), ('the_landlord', -17, 34, 1, 6, 26, None), ('frost_wyrm', 17.5, 34, 1, 6.6, -26, None)): S.foe(id, x, y, z, a, s, pose=p)
    S.sun('#ffb878', 3.4, (.35, -.9, -.42), 3); S.area('#ffd8a8', 1100, (-8, -1, 9), (0, 9, 1), 5); S.area('#7a70ff', 700, (10, 4, 6), (3, 12, 1), 5)
    look(S, 1.8, 4.6, 54, far=70)


@painting('title')
def _(r, n, at):
    c0 = at['core']; sky = P.gradient(n, [(0, '#241a5a'), (.2, '#5a3a94'), (.38, '#d8688a'), (.5, '#ffb070'), (.6, '#ffe6b0'), (1, '#c89a80')]); sky = P.stars(sky, 5, 260, .28, k=.7); sky = P.glow(sky, (.5, .46), .34, '#ffd090', .34)
    sky = P.clouds(sky, 26, '#ffc8a0', '#7a4a98', 2.6, .06, .34, (1, 2.4), .0, .5, .9); sky = P.ridge(sky, .50, '#a86a98', 5, .05, 5, .003, foot='#ffc8a0'); sky = P.ridge(sky, .53, '#8a5a8a', 9, .035, 6, .003, foot='#f0b098')
    pic, a, far, who = P.compose(r, n, sky, '#e08a90', .215, .36, .84, 1.35, .18); back = P.smooth(.15, .28, far)
    pic = P.beam(pic, P.shafts(n, c0, 8, (-179, 179), 26, .42, .62, .9), '#ffe0a8', .26, .02 + .98 * back)
    pic = pic + P.glow(pic * 0, c0, .20, '#ffb880', .34) * (.1 + .9 * back)[..., None]
    pic = P.rim(pic, who, (0, -1), '#ffe0b0', 1.4, .0032); pic = P.rim(pic, who, (-1, -.2), '#ffb080', .6, .003)
    for g, c in (('topaz', '#ffc030'), ('ruby', '#ff4030'), ('sapphire', '#4080ff'), ('emerald', '#30f080'), ('amethyst', '#9050ff'), ('phoenix_ruby', '#ff6020')): pic = P.glow(pic, at[g], .045, c, .26)
    for g, q, c, b in (('sapphire', (.33, .50), '#60b0ff', .06), ('emerald', (.67, .50), '#60ffa0', -.06), ('amethyst', (.15, .46), '#b080ff', .06), ('phoenix_ruby', (.86, .44), '#ff9040', -.06)): pic = P.trail(pic, at[g], q, c, .8, .0035, b); pic = P.glow(pic, q, .02, c, 1.4); pic = P.glow(pic, q, .007, '#ffffff', 2.)
    pic = P.specks(pic, 5, 240, ['#ffe8a0', '#ffb0c8', '#b0e8ff'], (.0007, .003), (.05, .05, .95, .9), .95)
    c = P.grade(P.bloom(pic, 1., .45), 1.0, 1.14, sat=1.14, shadows='#2a1a6a', lights='#ffeab8', split=.15); return P.vignette(c, (.5, .52), (.64, .64), .52, '#0c0624'), who


# ================================================================ defeat: broken, but the light is still on

@scene('defeat', land=.565, room=.80)
def _(S):
    S.ambient(('#4a5a98', '#3a4070', '#20243e'), .5)
    hill = lambda x, y: .4 * math.sin(x * .3) * min(1, max(0, (y - 11) / 6)) + (1.5 * P.smooth(13, 19, np.float32(y)) if y > 13 else 0)
    S.ground(['#3e4a62', '#485670', '#364058', '#525f78'], (-50, 50), (-2, 70), 0, 1.5, .11, shape=hill)
    S.core(0, 7.6, .02, 0, 2.3, cracked=True, lit=.85, tilt=(0, 5)); S.mark('core', (.1, 7.5, 2.1)); S.lamp('#ff9a90', 150, (0, 6.6, 2.1), .3); S.lamp('#ffb880', 90, (0, 8.6, .9), .3)
    for g, x, y, a, t, c in (('ruby', -1.55, 6.0, 30, 6, '#ff5040'), ('sapphire', 1.6, 6.1, -30, -7, '#4a90ff'), ('emerald', -2.45, 7.3, 50, 4, '#40f090'), ('topaz', 2.5, 7.5, -50, -5, '#ffd040')): S.gem(g, x, y, 0, a, .92, lit=.9, tilt=(0, t)); S.lamp(c, 14, (x * .85, y - .4, .9)); S.mark(g, (x, y, .5))
    r = random.Random(4)
    for i in range(16): a = r.uniform(0, 6.28); d = r.uniform(1.7, 3.6); S.bits(['#ff9aa8', '#ffc0b0', '#f07a90'], 1, ((d * math.cos(a), d * math.cos(a) + .01), (7.4 + d * math.sin(a) * .8, 7.41 + d * math.sin(a) * .8), (.06, .14)), (.07, .17), 'Gem', i, 1.1)
    for x, y, p, s, a in ((-4.4, 8.8, 'prop_5', 2.4, 20), (4.7, 9.4, 'prop_4', 2.4, -20), (-5.8, 6.2, 'prop_5', 2, 70), (5.2, 5.8, 'rock', 1.8, 0)): S.prop('forest', p, x, y, 0, a, s, tilt=(6, 10 if x < 0 else -12), shade=.8)
    S.prop('common', 'flag', 3.1, 9.2, 0, 160, 1.8, tilt=(0, 24))
    # they troop off home, pleased with themselves
    for i, (id, x, y, s, k) in enumerate((('pumpkin_knight', -2.2, 19.5, 2.0, 24), ('tomato_trooper', -.7, 19.8, 1.9, -30), ('robot_walker', .8, 19.6, 2.0, 30), ('yeti_cub', 2.3, 19.9, 1.9, -30), ('mushroom_hopper', 3.7, 19.6, 1.9, 34), ('jungle_spearman', 5.1, 20, 2., -26), ('carrot_charger', -3.9, 19.8, 1.9, 40), ('mummy', -5.4, 19.8, 1.9, 24))): S.foe(id, x, y, float(hill(x, y)) - .05, 145 + (i % 3) * 14, s, pose=run(k, k * 1.4) if id not in ('mushroom_hopper', 'carrot_charger') else dict(LegL=(k, 0, 0), LegR=(-k, 0, 0)))
    S.foe('slimey', -2.7, 13.0, float(hill(-2.7, 13)), 20, 1.6)
    S.sun('#ffb070', 3.0, (.25, -1, -.16), 2); S.area('#6a8aff', 520, (-7, 2, 8), (0, 8, 1), 5); S.spot('#ffe2c0', 2600, (3.2, 17, 13), (0, 7.6, 1), 18, .9, .6)
    look(S, 1.15, 5.6, 50)


@painting('defeat')
def _(r, n, at):
    sky = P.gradient(n, [(0, '#141c44'), (.25, '#2c3a70'), (.4, '#6a5a90'), (.5, '#f09a78'), (.56, '#ffd898'), (1, '#6a5a80')]); sky = P.glow(sky, (.56, .535), .26, '#ffe0a0', .95, .7)
    sky = P.clouds(sky, 41, '#e8a890', '#1c2450', 2.4, .22, .34, (1, 2.6), .0, .48, .92); sky = P.ridge(sky, .535, '#6a5a88', 5, .04, 4, .003, foot='#c89098')
    pic, a, far, who = P.compose(r, n, sky, '#b07a88', .2, .5, .7, 1.3, .3); back = P.smooth(.15, .3, far)
    pic = P.beam(pic, P.shafts(n, (.74, -.16), 3, (-36, -8), 4, .6, 1.2, .6), '#ffe0b0', .36, .4 + .6 * back)
    pic = P.rim(pic, who, (.3, -1), '#ffd0a0', 1.6, .0036); pic = P.glow(pic, at['core'], .11, '#ff9080', .32)
    for g, c in (('ruby', '#ff4030'), ('sapphire', '#4080ff'), ('emerald', '#30f080'), ('topaz', '#ffc030')): pic = P.glow(pic, at[g], .045, c, .3)
    pic = P.specks(pic, 5, 90, ['#ffb0a8', '#ffe0a0'], (.0008, .003), (.28, .25, .72, .75), 1.); pic = P.specks(pic, 15, 130, ['#a0b4e8'], (.0005, .001), (0, 0, 1, .95), .35, streak=(-.003, .018))
    c = P.grade(P.bloom(pic, .9, .5), 1.14, 1.12, sat=1.08, shadows='#141c58', lights='#ffe8c0', split=.15); return P.vignette(c, (.5, .55), (.6, .6), .58, '#060a20'), who


# ================================================================ victory

@scene('victory', land=.575, room=.88)
def _(S):
    S.ambient(('#a0c8f0', '#b0a088', '#7a6a48'), .7)
    S.ground(['#74b04a', '#82bd50', '#68a244', '#8fc85a'], (-50, 50), (-2, 80), 0, 1.6, .10, shape=lambda x, y: .06 * max(0, y - 13) + .3 * math.sin(x * .3) * (y > 12))
    top = shrine(S, 0, 9, 0, ('#ecd8b8', '#c8a878', '#f8e8cc'), .74); S.core(0, 9, top, 0, 2.15, lit=.78); S.mark('core', (0, 9, top + 2.0)); S.lamp('#ffd8a0', 150, (0, 7.4, 2.8), .5)
    for g, x, y in (('ruby', -1.15, 6.8), ('sapphire', 1.15, 6.8), ('emerald', -2.35, 7.5), ('topaz', 2.35, 7.5), ('amethyst', -3.0, 8.3), ('opal', 3.0, 8.3)): S.gem(g, x, y, 0, 0, 1.0, lit=.85); S.mark(g, (x, y, .6))
    # knocked flat, and seeing stars
    S.foe('melon_king', -4.6, 13.8, 1.3, 14, 2.7, tilt=(-58, 16), pose=dict(ArmL=(0, 0, 110), ArmR=(0, 0, -70), LegL=(-50, 0, 0), LegR=(-20, 0, 10))); S.foe('elder_treant', 4.9, 14.6, 1.0, -20, 2.7, tilt=(-62, -14), pose=dict(ArmL=(0, 0, 80), ArmR=(0, 0, -90), LegL=(-30, 0, 0)))
    S.foe('tomato_trooper', -3.7, 7.6, .42, 20, 1.3, tilt=(-96, 14), pose=dict(LegL=(-30, 0, 0), LegR=(20, 0, 0), ArmL=(0, 0, 60), ArmR=(0, 0, -60))); S.foe('mummy', 3.95, 9.8, .3, -40, 1.6, tilt=(-84, 0), pose=cheer(80)); S.foe('slimey', -2.75, 10.2, .05, 20, 1.5); S.foe('robot_walker', -4.7, 10.4, .4, 30, 1.6, tilt=(-80, 20), pose=dict(LegL=(50, 0, 0), LegR=(-30, 0, 0))); S.foe('carrot_charger', 3.6, 7.4, .85, 0, 1.35, tilt=(172, 8), pose=dict(LegL=(30, 0, 0), LegR=(-30, 0, 0)))
    S.put('Env/common/chest.fbx', 4.4, 7.9, 0, -30, 1.7, pose=dict(Lid=(-62, 0, 0))); S.prop('marble', 'prop_4', 4.0, 8.6, 0, -20, 1.4)
    for x, y, a in ((-2.6, 12.2, 20), (2.6, 12.2, -160), (-9.6, 17.5, 10), (9.8, 18, -170)): S.prop('common', 'flag', x, y, 0, a, 2.7)
    for x, y, s in ((-10, 20, 5), (-6, 23, 5.4), (10.6, 21, 5.2), (5.6, 24, 5.6), (-15, 27, 6), (15.6, 28, 6), (0, 30, 6)): S.prop('orchard', 'prop_1', x, y, .5, x * 31, s)
    S.bits(['#ff4a5a', '#ffd040', '#40c8ff', '#60e080', '#ff80d0', '#a070ff', '#ffffff'], 260, ((-7, 7), (4.5, 12), (.8, 11)), (.045, .10), 'Cloth', 8)
    S.sun('#fff0c8', 4.2, (.4, .55, -.75), 2); S.area('#ffd0a0', 700, (0, 14, 8), (0, 9, 1), 5)
    look(S, 1.7, 5.4, 54)


@painting('victory')
def _(r, n, at):
    c0 = at['core']; sky = P.gradient(n, [(0, '#143a9c'), (.3, '#2a72d8'), (.48, '#5cb0f0'), (.60, '#ffe2a0'), (1, '#d0e8a0')])
    x, y = P.grid(n); ang = np.arctan2(y - c0[1], x - c0[0]); sky = sky + P.lin('#fff0b0') * (P.smooth(.2, .8, .5 + .5 * np.cos(ang * 18)) * np.clip(1 - np.hypot(x - c0[0], y - c0[1]) / .8, 0, 1) * .20)[..., None]
    sky = P.clouds(sky, 8, '#fff0d8', '#8ab4ec', 2.8, -.16, .3, (1, 2.2), .12, .6, .75); sky = P.ridge(sky, .57, '#90c8c8', 4, .03, 4, .003, foot='#d0ecc8')
    pic, a, far, who = P.compose(r, n, sky, '#d8f0f4', .22, .5, .8, 1.3, .1); back = P.smooth(.15, .28, far)
    pic = pic + P.glow(pic * 0, c0, .22, '#ffd080', .30) * (.02 + .98 * back)[..., None]; pic = P.rim(pic, who, (-.4, -1), '#fffbe0', 1.2, .0032)
    for (u, v), c, q in (((.27, .16), '#ff70a0', 1), ((.74, .13), '#ffd850', 2), ((.5, .07), '#80e8ff', 3), ((.14, .30), '#b090ff', 4), ((.87, .29), '#80ffb0', 5)):
        g = np.random.default_rng(q)
        for i in range(26): t = 2 * math.pi * i / 26 + g.uniform(-.06, .06); d = g.uniform(.055, .08); pic = P.trail(pic, (u + math.cos(t) * d * .3, v + math.sin(t) * d * .3), (u + math.cos(t) * d, v + math.sin(t) * d + .006), c, .7 * float(1), .0022)
    pic = P.specks(pic, 5, 120, ['#fff8c0', '#ffffff'], (.0008, .0034), (.1, .1, .9, .85), .9)
    c = P.grade(P.bloom(pic, 1., .3), .74, 1.2, sat=1.12, shadows='#2a3a8a', lights='#fff4c8', split=.12); return P.vignette(c, (.5, .52), (.68, .68), .36, '#0a1c3a'), who


# ================================================================ daily: one new gem every morning, on the jeweller's bench

def slab(S, x, y, z, w, d, h, col, role='Wood', edge=None, bev=.05):
    a, b = w / 2, d / 2; e = min(bev, h * .5); v = [(x + i * a, y + j * b, z) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(x + i * a, y + j * b, z + h - e) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(x + i * (a - e), y + j * (b - e), z + h) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + [(4 + k, 4 + (k + 1) % 4, 8 + (k + 1) % 4, 8 + k) for k in range(4)] + [(8, 9, 10, 11)]; return S.mesh(v, f, [col] * 4 + [edge or col] * 4 + [col], role)


@scene('daily', land=.60, room=.9)
def _(S):
    S.ambient(('#b0a8c8', '#a08878', '#6a4a38'), .42); r = random.Random(6)
    for j in range(14): slab(S, 0, 3.0 + j * .82, -.4, 18, .80, .4, r.choice(['#d8a468', '#e0b078', '#cc985c', '#dca86e']), edge='#f0cc98')
    slab(S, 0, 7.7, 0, 4.4, 3.3, .1, '#1d4046', 'Cloth', '#2c5a61')
    S.put('Env/common/chest.fbx', 0, 8.4, .1, 0, 2.7, pose=dict(Lid=(-66, 0, 0))); S.gem('sapphire', 0, 7.7, 1.6, 0, 2.7, lit=.85, hide=('Base',)); S.mark('gem', (0, 7.7, 2.7)); S.lamp('#ffd890', 70, (0, 8.6, 1.3), .3); S.lamp('#e0e8ff', 130, (-.8, 6.0, 3.6), .4)
    # six felt wells, some filled
    for i, (x, y, g) in enumerate(((-2.5, 7.7, 'ruby'), (-3.3, 9.4, 'emerald'), (-1.0, 6.2, 'topaz'), (2.5, 7.7, 'amethyst'), (3.5, 9.4, 'opal'), (1.0, 6.2, None))):
        slab(S, x, y, 0, 1.5, 1.4, .16, '#9a6431', edge='#c99a5e'); slab(S, x, y, .1, 1.24, 1.14, .08, '#12292e', 'Cloth', '#1d4046')
        if g: S.gem(g, x, y, .17, -x * 8, 1.15, lit=.8)
    S.foe('slimey', 1.7, 10.4, .75, -22, 1.8); S.prop('haunted', 'prop_4', -4.7, 10.6, 0, 30, 2.8); S.prop('haunted', 'prop_2', 4.9, 10.6, 0, 0, 3); S.lamp('#ffb050', 120, (4.7, 10, 3.4)); S.prop('haunted', 'prop_1', -6.3, 14.2, -.4, 10, 5)
    # the window behind: a frame of timber
    for x in (-3.4, 0, 3.4): timber(S, (x, 15.6, 0), (x, 15.6, 9.4), .34 if x else .24, '#8a5a34')
    for z in (.9, 4.9, 9.0): timber(S, (-3.6, 15.6, z), (3.6, 15.6, z), .34 if z != 4.9 else .24, '#8a5a34')
    for a, b in ((-12, -3.5), (3.5, 12)): S.mesh([(a, 15.8, -1), (b, 15.8, -1), (b, 15.8, 14), (a, 15.8, 14)], [(0, 1, 2, 3)], '#8a5c48', 'Wood')
    S.mesh([(-3.6, 15.8, -1), (3.6, 15.8, -1), (3.6, 15.8, .95), (-3.6, 15.8, .95)], [(0, 1, 2, 3)], '#7a4e3c', 'Wood')
    S.mesh([(-3.6, 15.8, 9.1), (3.6, 15.8, 9.1), (3.6, 15.8, 14), (-3.6, 15.8, 14)], [(0, 1, 2, 3)], '#8a5c48', 'Wood')
    for a in (-1, 1): S.mesh([(a * 3.2, 15.3, .5), (a * 4.9, 15.0, .3), (a * 5.2, 15.0, 9.6), (a * 3.3, 15.3, 9.6)], [(0, 1, 2, 3)], '#c8485a', 'Cloth')
    S.sun('#ffd090', 5.0, (-.12, -1, -.42), 1.5); S.area('#ffe0b8', 420, (-6, 2, 8), (0, 8, 1), 4); S.area('#8a90ff', 200, (7, 4, 5), (0, 8, 1), 4); S.mark('window', (0, 15.6, 5))
    look(S, 3.1, -1.5, 50)


@painting('daily')
def _(r, n, at):
    w = at['window']; sky = P.gradient(n, [(0, '#3a5ab0'), (.2, '#7a80d0'), (.32, '#f0a8a8'), (.42, '#ffc078'), (1, '#d08a68')]); sky = P.disc(sky, (.60, w[1] + .10), .040, '#fff4d0', .003); sky = P.glow(sky, (.60, w[1] + .10), .16, '#ffd890', .6); sky = P.clouds(sky, 9, '#fff0d8', '#e0a0a0', 4, -.05, .35, (1, 3), .1, .5, .8); sky = P.ridge(sky, w[1] + .12, '#9a7aa8', 4, .03, 6, .003, foot='#e0a898')
    pic, a, far, who = P.compose(r, n, sky, '#ffd8a0', .2, .3, .28, 1.3); back = P.smooth(.14, .22, far)
    pic = P.beam(pic, P.shafts(n, (w[0] + .02, w[1] - .05), 12, (-56, 56), 7, .6, .85, .8), '#ffd8a0', .13, .35 + .65 * back)
    pic = P.beam(pic, P.shafts(n, (.5, at['gem'][1] + .11), 5, (122, 238), 9, .5, .42, .8), '#ffe8b0', .26, 1 - .75 * P.np.clip(who[..., 1], 0, 1)); pic = P.glow(pic, at['gem'], .15, '#6a90ff', .16)
    pic = P.rim(pic, who, (.1, -1), '#fff0c0', 1.4, .0034); pic = P.specks(pic, 5, 210, ['#fff4c0', '#ffe0a0', '#ffffff'], (.0007, .003), (.08, .1, .92, .85), .95)
    for i in range(9): t = 2 * math.pi * i / 9; d = .10 + .035 * (i % 3); pic = P.glow(pic, (at['gem'][0] + math.cos(t) * d, at['gem'][1] + math.sin(t) * d), .006, ['#ff90b0', '#90d0ff', '#fff0a0', '#a0ffc0'][i % 4], 2.4)
    c = P.grade(P.bloom(pic, 1., .45), 1.0, 1.12, sat=1.12, shadows='#3a2058', lights='#fff0c8', split=.14); return P.vignette(c, (.5, .5), (.62, .62), .5, '#180a18'), who


# ================================================================ offline: they keep watch while you sleep

@scene('offline', land=.575, room=.88)
def _(S):
    S.ambient(('#33509a', '#2a3a70', '#1a2040'), .6)
    hill = lambda x, y: .95 * float(P.smooth(1.0, 0.0, np.float32(math.hypot(x, (y - 9) * .9) / 6.5))) - .03 * max(0, y - 14) ** 1.2 + .15 * math.sin(x * .5)
    S.ground(['#3a5a68', '#446a72', '#324e60', '#4e7478'], (-50, 50), (-2, 80), 0, 1.4, .08, shape=hill)
    S.core(0, 9.2, 1.0, 0, 1.75, lit=.85); S.mark('core', (0, 9.2, 2.65)); S.lamp('#ffb070', 90, (0, 7.8, 2.0), .4); S.lamp('#ff9a70', 150, (0, 10.6, 2.6), .4)
    for g, x, y, a, c in (('ruby', -1.55, 7.6, 20, '#ff5040'), ('topaz', 1.6, 7.6, -20, '#ffd040'), ('sapphire', -2.75, 10.2, 40, '#4a90ff'), ('emerald', 2.75, 9.2, -40, '#40f090'), ('amethyst', -2.4, 11.4, 0, '#a060ff'), ('moonstone', 2.5, 11.5, 0, '#a0c8ff')): S.gem(g, x, y, hill(x, y), a, 1.0, lit=1.15); S.lamp(c, 16, (x, y - .45, hill(x, y) + .9)); S.mark(g, (x, y, hill(x, y) + .6))
    # the enemy has nodded off
    for id, x, y, a, k, lift, t, p in (('yeti_cub', -3.55, 8.2, 30, 1.5, -.12, (-26, 10), dict(LegL=(-70, 0, 12), LegR=(-70, 0, -12), ArmL=(10, 0, 14), ArmR=(10, 0, -14), Head=(26, 0, 16))),
                                       ('tomato_trooper', 3.45, 7.9, -28, 1.5, -.1, (-24, -8), dict(LegL=(-70, 0, 10), LegR=(-70, 0, -10), ArmL=(0, 0, 20), ArmR=(0, 0, -20)))):
        S.foe(id, x, y, hill(x, y) + lift, a, k, tilt=t, pose=p)
    S.foe('slimey', -2.35, 7.0, hill(-2.35, 7.0) - .04, 24, 1.15, squash=.74); S.foe('frost_owl', 5.0, 12.6, 2.05, -20, 1.5, pose=dict(WingL=(0, 0, -50), WingR=(0, 0, 50))); S.prop('ice', 'prop_6', 5.0, 12.8, 0, 0, 2.2)
    for x, y, a, s in ((-.6, 6.5, 10, 1.15), (.65, 6.6, 60, 1.25), (.0, 6.1, 120, .95)): S.prop('marble', 'prop_4', x, y, hill(x, y) - .03, a, s, shade=1.5); S.lamp('#ffd890', 9, (x, y - .7, hill(x, y) + .9))
    for x, y, s in ((-9, 17, 4.6), (-12.5, 21, 5.2), (9.6, 18, 4.8), (13, 22, 5.4), (-6, 22, 4.8), (6.6, 23, 5)): S.prop('forest', 'prop_1', x, y, -.4, x * 23, s, shade=.8)
    S.sun('#a0c0ff', 2.2, (-.35, -.8, -.6), 3); S.area('#6a8aff', 460, (-6, 1, 9), (0, 9, 1), 5); S.mark('moon', (0, 0, 0))
    look(S, 1.5, 6.4, 52)


@painting('offline')
def _(r, n, at):
    m = (.655, .385); sky = P.gradient(n, [(0, '#0a1238'), (.3, '#1c3474'), (.5, '#3a64a8'), (.6, '#78a8d0'), (1, '#24406a')]); sky = P.stars(sky, 9, 900, .55, k=1.1); sky = P.glow(sky, m, .26, '#b8d0ff', .4); sky = P.disc(sky, m, .085, '#ffeec4', .002)
    x, y = P.grid(n); inside = (np.hypot(x - m[0], y - m[1]) < .0845)[..., None]; spots = P.smooth(.1, .8, P.noise(n, 9, 4, 3))[..., None] * .16; sky = np.where(inside, sky * (1 - spots) + P.lin('#d8b878') * spots, sky)
    sky = P.clouds(sky, 33, '#a8c0f0', '#2a3f80', 2.6, -.12, .3, (1, 3.6), .16, .58, .8); sky = P.ridge(sky, .565, '#3a5a94', 5, .05, 5, .003, .02, foot='#6a94c0')
    pic, a, far, who = P.compose(r, n, sky, '#5a86c0', .2, .45, .8, 1.3, .35); back = P.smooth(.16, .3, far)
    pic = P.glow(pic, at['core'], .16, '#ff9850', .2); pic = P.rim(pic, who, (.1, -1), '#c8dcff', 1.4, .0034)
    for g, c in (('ruby', '#ff4030'), ('sapphire', '#4080ff'), ('emerald', '#30f080'), ('topaz', '#ffc030'), ('amethyst', '#9050ff'), ('moonstone', '#b0d0ff')): pic = P.glow(pic, at[g], .045, c, .3)
    pic = P.specks(pic, 5, 90, ['#ffe080', '#c0ff90'], (.0010, .0034), (.05, .4, .95, .85), 1.0)
    c = P.grade(P.bloom(pic, .9, .5), 1.2, 1.12, sat=1.1, shadows='#121a5a', lights='#fff0c8', split=.14); return P.vignette(c, (.5, .53), (.62, .62), .55, '#040820'), who


# ================================================================ the app icon: the Core, and somebody who fancies it

@scene('app_icon')
def _(S):
    S.ambient(('#b0b8f0', '#a08098', '#604858'), .55)
    S.put('Env/common/core.fbx', 0, 0, 0, 0, 1, mask=(0, 1, 0), lit=.62, hide=('core',), pose=dict(Gem=(0, 14, 5, 0, .05, 0)))
    S.foe('slimey', .02, .55, .205, 2, 1.36)
    S.area('#fff4e0', 75, (-2.2, -2.6, 3.4), (0, 0, .95), 1.2); S.area('#ff70b0', 60, (2.4, -.6, .2), (0, 0, .9), 1); S.area('#70d8ff', 110, (-1.6, 2.4, 2.4), (0, .3, .9), 1.2); S.area('#ffd080', 70, (2.2, 2.0, 2.4), (.2, .3, 1), 1)
    S.camera((0, -5.2, 1.06), (.0, 0, .815), 12.7, far=14)


@painting('app_icon')
def _(r, n, at):
    sky = icon_ground(n); pic, a, far, who = P.compose(r, n, sky, thick=0); sh = P.blur(a, n * .02); bg = sky * (1 - .55 * P.warp(sh, 0 * sh, sh * 0 - .02))[..., None]; pic = pic + (bg - sky) * (1 - a)[..., None]
    pic = P.rim(pic, who, (-.7, -1), '#ffffff', 1.0, .006); pic = P.rim(pic, who, (1, .2), '#ff9ad0', .5, .005)
    c = P.grade(P.bloom(pic, .95, .35), 1.0, 1.1, sat=1.18, shadows='#2a1458', lights='#fff4d0', split=.10); return c, np.dstack([who[..., 0], who[..., 1], np.maximum(who[..., 2], 0)])


def icon_ground(n):
    """Dark felt with rays, so that it sits well behind the gem in any mask an Android launcher uses."""
    x, y = P.grid(n); d = np.hypot(x - .5, y - .48); ang = np.arctan2(y - .48, x - .5); rays = P.smooth(-.15, .15, np.cos(ang * 12 + .26)); k = np.clip(1 - d / .75, 0, 1)[..., None]
    c = P.lin('#0c3a48') * (1 - k) + P.lin('#1f9aa0') * k; c = c * (1 + (.34 * rays * np.clip(1.1 - d * 1.1, 0, 1))[..., None]); return (c + P.lin('#ffe9a0') * (np.exp(-(d / .24) ** 2) * .55)[..., None]).astype(np.float32)
