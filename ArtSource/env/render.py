#!/usr/bin/env python3
"""Renders the exported FBX files, so what you see is what the game will load.

render.py sheet <zone|common|projectiles> ...   every piece of a set, side by side
render.py map <zone> ...                        a 14 x 10 sample map from the game's likely camera
Options: --size 800x500  --samples 24  --out <folder>  --top (map from straight above)  --gems  --foes
         --final (Docs/art/zone_<id>.jpg)  --budget 420 (with --final: only what's out of date, in turns; exit code 3 means more to do)
Wrap in: flock /tmp/heavy.lock
"""
import argparse
import json
import math
import os
import random
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import addon_utils  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from PIL import Image, ImageFilter  # noqa: E402

import kit  # noqa: E402

ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
ART = os.path.join(ROOT, 'Assets', 'Resources', 'Art')
PALETTES = json.load(open(os.path.join(HERE, 'palettes.json')))
GLOW = 1.1  # Glow shows its vertex colour unlit, a little over full strength
FLIP = Matrix.Rotation(math.pi, 4, 'Z')


# ---------------------------------------------------------------- scene

def start(pal, size, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    addon_utils.enable('cycles')
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    c = s.cycles
    c.device, c.samples, c.use_adaptive_sampling, c.adaptive_threshold = 'CPU', samples, True, .05
    c.use_denoising, c.denoiser = True, 'OPENIMAGEDENOISE'
    c.max_bounces, c.diffuse_bounces, c.glossy_bounces = 2, 1, 1  # the game has no bounced light either
    s.render.resolution_x, s.render.resolution_y = size
    s.render.threads_mode, s.render.threads = 'FIXED', 2
    s.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('World')
    s.world, w.use_nodes = w, True
    n, l = w.node_tree.nodes, w.node_tree.links
    n.clear()
    # Unity's three-colour ambient for everything lit, the sky colour for what the camera sees.
    geo, sep, ramp = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeSeparateXYZ'), n.new('ShaderNodeValToRGB')
    mp = n.new('ShaderNodeMapRange')
    mp.inputs['From Min'].default_value = -1
    amb, sky, mix, path, out = n.new('ShaderNodeBackground'), n.new('ShaderNodeBackground'), n.new('ShaderNodeMixShader'), n.new('ShaderNodeLightPath'), n.new('ShaderNodeOutputWorld')
    e = ramp.color_ramp.elements
    e[0].color, e[1].color = (*kit.linear(pal['ambientSky']), 1), (*kit.linear(pal['ambientGround']), 1)
    e.new(.5).color = (*kit.linear(pal['ambientEquator']), 1)
    l.new(geo.outputs['Incoming'], sep.inputs[0]); l.new(sep.outputs['Z'], mp.inputs['Value']); l.new(mp.outputs[0], ramp.inputs[0])
    l.new(ramp.outputs[0], amb.inputs[0])
    sky.inputs[0].default_value = (*kit.linear(pal['sky']), 1)
    l.new(path.outputs['Is Camera Ray'], mix.inputs[0]); l.new(amb.outputs[0], mix.inputs[1]); l.new(sky.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    sun = bpy.data.lights.new('Sun', 'SUN')
    sun.energy, sun.color, sun.angle = pal['lightIntensity'] * math.pi, kit.linear(pal['light']), math.radians(3)
    p, y = math.radians(pal['lightPitch']), math.radians(pal['lightYaw'])
    way = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)))
    so = bpy.data.objects.new('Sun', sun)
    so.rotation_mode, so.rotation_quaternion = 'QUATERNION', Vector((0, 0, -1)).rotation_difference(way)
    s.collection.objects.link(so)
    return s


def role_material(role, pal, cache):
    if role in cache: return cache[role]
    rough, metal, _ = kit.ROLES[role]
    m = bpy.data.materials.new('R_' + role)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b, out = n['Principled BSDF'], n['Material Output']
    a = n.new('ShaderNodeVertexColor')
    a.layer_name = 'Col'
    l.new(a.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = rough, metal
    if role == 'Glow':
        l.new(a.outputs[0], b.inputs['Emission Color'])
        b.inputs['Emission Strength'].default_value = GLOW
        m.cycles.emission_sampling = 'NONE'  # painted light: lamps do the lighting
        l.remove(b.inputs['Base Color'].links[0])
        b.inputs['Base Color'].default_value = (0, 0, 0, 1)
    # Exponential-squared fog by depth, as Unity does it, for camera rays only.
    cam, k1, k2, k3, lp, k4 = n.new('ShaderNodeCameraData'), n.new('ShaderNodeMath'), n.new('ShaderNodeMath'), n.new('ShaderNodeMath'), n.new('ShaderNodeLightPath'), n.new('ShaderNodeMath')
    k1.operation, k1.inputs[1].default_value = 'MULTIPLY', pal['fogDensity']
    k2.operation, k2.inputs[1].default_value = 'POWER', 2
    k3.operation, k3.inputs[0].default_value = 'POWER', math.exp(-1)
    k4.operation = 'SUBTRACT'
    k4.inputs[0].default_value = 1
    fog, mul, mix = n.new('ShaderNodeEmission'), n.new('ShaderNodeMath'), n.new('ShaderNodeMixShader')
    mul.operation = 'MULTIPLY'
    fog.inputs[0].default_value = (*kit.linear(pal['fog']), 1)
    l.new(cam.outputs['View Z Depth'], k1.inputs[0]); l.new(k1.outputs[0], k2.inputs[0]); l.new(k2.outputs[0], k3.inputs[1]); l.new(k3.outputs[0], k4.inputs[1])
    l.new(k4.outputs[0], mul.inputs[0]); l.new(lp.outputs['Is Camera Ray'], mul.inputs[1])
    l.new(mul.outputs[0], mix.inputs[0]); l.new(b.outputs[0], mix.inputs[1]); l.new(fog.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    cache[role] = m
    return m


class Library:
    """Loads each FBX once and stamps linked copies."""

    def __init__(self, pal): self.pal, self.mats, self.pieces = pal, {}, {}

    def load(self, path):
        if path in self.pieces: return self.pieces[path]
        if not os.path.exists(path): return None
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=path)
        new = [o for o in bpy.data.objects if o not in before]
        bpy.context.view_layer.update()
        parts = []
        for o in new:
            if o.type != 'MESH': continue
            me = o.data
            for i, m in enumerate(me.materials):
                role = m.name.split('.')[0]
                me.materials[i] = role_material(role if role in kit.ROLES else 'Stone', self.pal, self.mats)
            if me.color_attributes and 'Col' not in me.color_attributes: me.color_attributes[0].name = 'Col'
            parts.append((me, o.matrix_world.copy()))
        for o in new: bpy.data.objects.remove(o)
        self.pieces[path] = parts
        return parts

    def put(self, path, x, y, z=0.0, yaw=0.0, scale=1.0):
        parts = self.load(path)
        if not parts: return False
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(scale, 4)
        for me, base in parts:
            o = bpy.data.objects.new('i', me)
            o.matrix_world = m @ base
            bpy.context.scene.collection.objects.link(o)
        return True

    def height(self, path):
        parts = self.load(path)
        return max((base @ v.co).z for me, base in parts for v in me.vertices) if parts else 0


def camera(target, pitch, yaw, dist, lens_deg):
    s = bpy.context.scene
    c = bpy.data.cameras.new('Cam')
    c.sensor_fit, c.angle = 'HORIZONTAL', math.radians(lens_deg)
    p, y = math.radians(pitch), math.radians(yaw)
    way = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)))
    o = bpy.data.objects.new('Cam', c)
    o.location = Vector(target) - way * dist
    o.rotation_mode, o.rotation_quaternion = 'QUATERNION', way.to_track_quat('-Z', 'Y')
    s.collection.objects.link(o)
    s.camera = o


def lamp(x, y, z, col, power, r=.3):
    d = bpy.data.lights.new('P', 'POINT')
    d.energy, d.color, d.shadow_soft_size = power, kit.linear(col), r
    o = bpy.data.objects.new('P', d)
    o.location = (x, y, z)
    bpy.context.scene.collection.objects.link(o)


def shoot(path, bloom=.35):
    s = bpy.context.scene
    tmp = path + '.tmp.png'
    s.render.filepath = tmp
    t = time.time()
    bpy.ops.render.render(write_still=True)
    bloomed(Image.open(tmp).convert('RGB'), bloom).save(path, quality=90)
    os.remove(tmp)
    print(f'{path}  {time.time() - t:.0f}s', flush=True)


def bloomed(im, bloom=.35):
    """A light bloom at quarter size, like the game's post-processing would add."""
    small = im.resize((im.width // 4, im.height // 4), Image.BOX)
    a = np.asarray(small, np.float32)
    a = np.clip((a - 170) * 3, 0, 255) * (np.ptp(a, axis=2, keepdims=True) / 255) ** .5
    glow = Image.fromarray(a.astype(np.uint8)).filter(ImageFilter.GaussianBlur(im.width / 160)).resize(im.size, Image.BICUBIC)
    out = 255 - (255 - np.asarray(im, np.uint16)) * (255 - (np.asarray(glow, np.uint16) * int(bloom * 256) >> 8)) // 255
    return Image.fromarray(out.astype(np.uint8))


# ---------------------------------------------------------------- pictures

def sheet(name, opt):
    pal = PALETTES.get(name, PALETTES['orchard'])
    start(pal, opt.size, opt.samples)
    lib = Library({**pal, 'fogDensity': 0})
    folder = os.path.join(ART, 'Projectiles') if name == 'projectiles' else os.path.join(ART, 'Env', name)
    order = ['floor', 'floor_2', 'floor_3', 'wall', 'wall_2', 'buildable', 'rock', 'source'] + [f'prop_{i}' for i in range(1, 7)]
    files = [f[:-4] for f in sorted(os.listdir(folder)) if f.endswith('.fbx')]
    files.sort(key=lambda f: order.index(f) if f in order else 99)
    if opt.only: files = [f for f in files if f in opt.only.split(',')]
    big = name == 'projectiles'
    cols = min(opt.cols, len(files))
    rows = math.ceil(len(files) / cols)
    for i, f in enumerate(files): lib.put(os.path.join(folder, f + '.fbx'), (i % cols) * 1.6, -(i // cols) * 1.9, yaw=opt.yaw, scale=4 if big else 1)
    bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, -.26))
    m = bpy.data.materials.new('Back'); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*kit.linear(kit.mix(pal['fog'], '#808080', .4)), 1)
    bpy.context.object.data.materials.append(m)
    w = max(cols * 1.6, rows * 1.9 * 1.5)
    camera(((cols - 1) * .8, -(rows - 1) * .95, .25), 38, 0, w * 2.05, 28)
    shoot(os.path.join(opt.out, f'sheet_{name}.jpg'))


ROUTES = [  # corners of a two-wide path, in tiles from the bottom left; the last is the Core. Entrances are at the top or left edge.
    [(1, 7), (1, 4), (5, 4), (5, 2), (8, 2), (8, 7), (11, 7), (11, 1)],
    [(0, 1), (3, 1), (3, 6), (7, 6), (7, 2), (11, 2), (11, 7)],
    [(2, 7), (2, 1), (6, 1), (6, 6), (10, 6), (10, 2), (12, 2)],
]


def layout(i, seed):
    """A 14 x 10 board: floor along the route, plots beside it, and rocks that never seal it."""
    rnd, W, H, route, g = random.Random(seed), 14, 10, ROUTES[i % len(ROUTES)], {}
    for (ax, ay), (bx, by) in zip(route, route[1:]):
        for x in range(min(ax, bx), max(ax, bx) + 1):
            for y in range(min(ay, by), max(ay, by) + 1):
                for q in ((x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)):
                    if 0 <= q[0] < W and 0 < q[1] < H - 1: g[q] = '.'
    near = lambda q: sum((q[0] + a, q[1] + b) in g and g[q[0] + a, q[1] + b] in '.' for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
    spots = [(x, y) for x in range(1, W - 1) for y in range(1, H - 1) if (x, y) not in g and near((x, y))]
    rnd.shuffle(spots)
    plots = []
    for q in sorted(spots, key=lambda q: -near(q)):
        if len(plots) < 13 and sum(abs(q[0] - p[0]) + abs(q[1] - p[1]) < 2 for p in plots) < 1: plots.append(q)
    for q in plots: g[q] = 'B'
    src, core = route[0], route[-1]
    for x, y in (route[2], route[-3]): g[x + (1 if rnd.random() < .5 else 0), y] = 'R'
    return W, H, g, src, core, plots


def compose(name, lib):
    """Lays out the sample map with `lib.put`; returns the lamps: (x, y, z, colour, power)."""
    pal, i = PALETTES[name], list(PALETTES).index(name) - 1
    rnd = random.Random(i * 7 + 5)
    env = lambda p: os.path.join(ART, 'Env', name, p + '.fbx')
    common = lambda p: os.path.join(ART, 'Env', 'common', p + '.fbx')
    W, H, g, src, core, plots = layout(i, i + 3)
    turn = lambda: rnd.randrange(4) * 90
    tall = {f'prop_{k}': lib.height(env(f'prop_{k}')) for k in range(1, 7)}
    bag, glow = [], []
    for x in range(-5, W + 5):
        for y in range(-4, H + 6):
            c = g.get((x, y))
            inside = 0 <= x < W and 0 <= y < H
            if c in ('.', 'R'): lib.put(env(rnd.choices(['floor', 'floor_2', 'floor_3'], [6, 2, 2])[0]), x, y, yaw=turn())
            elif c == 'B': lib.put(env('buildable'), x, y)
            else:
                # Beyond the board the land steps up at the back and sides, and falls away towards the camera.
                out = max(-x, x - W + 1, y - H + 1, 0)
                hill = min(.55, .16 * max(0, out - 1) + rnd.choice((0, 0, .08, .16)) * (out > 1)) if y >= 0 else .1 * y
                if name == 'false_beings' and out > 1 and rnd.random() < .3: continue  # the world isn't finished there
                lib.put(env(rnd.choices(['wall', 'wall_2'], [4, 1])[0]), x, y, hill, yaw=turn())
                # Tall things hide what is behind them, so only low ones stand just in front of the path.
                blocks = any((x + a, y + b) in g for a in (-1, 0, 1) for b in (1, 2))
                crowd = .5 + .5 * math.sin(x * 1.3 + i) * math.cos(y * 1.1 + i * 2)  # groups and clearings, not an even scatter
                if rnd.random() < (.12 + .4 * crowd if inside else .15 + .6 * crowd):
                    if not bag:
                        bag = [f'prop_{k}' for k in range(1, 7)]
                        rnd.shuffle(bag)
                    pick = next((p for p in bag if not blocks or tall[p] < .6), None)
                    if pick:
                        bag.remove(pick)
                        px, py = x + rnd.uniform(-.1, .1), y + rnd.uniform(-.1, .1)
                        lib.put(env(pick), px, py, kit.WALL_TOP + hill, rnd.uniform(-35, 35), rnd.uniform(.9, 1.1) if inside else rnd.uniform(1.05, 1.45))
                        if pick == pal['lampProp']: glow.append((px, py, kit.WALL_TOP + hill + 1.1))
            if c == 'R': lib.put(env('rock'), x, y, yaw=rnd.uniform(-12, 12))
    side = src[0] == 0  # facing right from the left edge, or facing the camera from the back
    sx, sy = (src[0] + .1, src[1] + .5) if side else (src[0] + .5, src[1] + 1.15)
    lib.put(env('source'), sx, sy, yaw=90 if side else 0, scale=1.15)
    cx, cy = core[0] + .5, core[1] + .5
    lib.put(common('core'), cx, cy, scale=1.15)
    glow.sort(key=lambda q: max(-q[0], q[0] - W, -q[1], q[1] - H, 0))
    return plots, [(cx, cy - .3, 1.3, '#ffd9b0', 15), (sx + .8 * side, sy - .8 * (not side), .8, pal['accent'], 18)] + [(x, y - .25, z, pal['lamp'], 26) for x, y, z in glow[:5]]


def visitors(lib, name, plots, path, with_foes):
    """Some of the other artists' gems and this zone's enemies, wherever they exist, to judge contrast."""
    here = lambda who, kind, i: next((p for r in (ROOT, os.path.join(ROOT, '..', who)) if os.path.exists(p := os.path.join(r, 'Assets', 'Resources', 'Art', kind, i + '.fbx'))), None)
    gems = [p for i in ('ruby', 'sapphire', 'emerald', 'topaz', 'amethyst') if (p := here('art-gems', 'Gems', i))]
    for k, (x, y) in enumerate(sorted(plots)[::2]):
        if gems: lib.put(gems[k % len(gems)], x, y, kit.BUILDABLE_TOP)
    foes = [e['id'] for e in json.load(open(os.path.join(ROOT, 'Docs', 'content', 'enemies.json')))['enemies'] if e['zone'] == name]
    foes = [p for i in foes if (p := here('art-enemies', 'Enemies', i))]
    for k, (ax, ay, bx, by) in enumerate((*p, *q) for p, q in zip(path[1:], path[2:])):
        if foes and with_foes: lib.put(foes[k % len(foes)], (ax + bx) / 2 + .5, (ay + by) / 2 + .5, yaw=math.degrees(math.atan2(bx - ax, -(by - ay))))


def board(name, opt):
    pal = PALETTES[name]
    start(pal, opt.size, opt.samples)
    lib = Library(pal)
    plots, lamps = compose(name, lib)
    for l_ in lamps: lamp(*l_)
    if opt.gems: visitors(lib, name, plots, ROUTES[(list(PALETTES).index(name) - 1) % 3], opt.foes)
    bpy.ops.mesh.primitive_plane_add(size=300, location=(0, 0, kit.SLAB_BOTTOM - .3))
    m = bpy.data.materials.new('Back'); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    e, o = n.new('ShaderNodeEmission'), n.new('ShaderNodeOutputMaterial')
    e.inputs[0].default_value = (*kit.linear(pal['fog']), 1)
    m.cycles.emission_sampling = 'NONE'
    l.new(e.outputs[0], o.inputs[0])
    bpy.context.object.data.materials.append(m)
    if opt.top: camera((6.5, 4.5, 0), 89.9, 0, 26, 36)
    else: camera((6.4, 4.3, 0), opt.pitch, opt.turn, 22.5, 38)
    final = os.path.join(ROOT, 'Docs', 'art')
    if opt.final: os.makedirs(final, exist_ok=True)
    shoot(os.path.join(final, f'zone_{name}.jpg') if opt.final else os.path.join(opt.out, f'map_{name}{"_top" if opt.top else ""}.jpg'))


def traced(name):
    """Is there a Cycles picture of this zone newer than its models? quick.py marks its own, and those get replaced."""
    done, folder = os.path.join(ROOT, 'Docs', 'art', f'zone_{name}.jpg'), os.path.join(ART, 'Env', name)
    if not os.path.exists(done) or Image.open(done).info.get('comment') == b'quick': return False
    return os.path.getmtime(done) > max(os.path.getmtime(os.path.join(folder, f)) for f in os.listdir(folder))


if __name__ == '__main__':
    a = argparse.ArgumentParser()
    a.add_argument('kind', choices=['sheet', 'map'])
    a.add_argument('names', nargs='+')
    a.add_argument('--size', default='1000x625')
    a.add_argument('--samples', type=int, default=20)
    a.add_argument('--out', default='/tmp/env')
    a.add_argument('--cols', type=int, default=7)
    a.add_argument('--only')
    a.add_argument('--yaw', type=float, default=0)
    a.add_argument('--pitch', type=float, default=52)
    a.add_argument('--turn', type=float, default=-14)
    a.add_argument('--gems', action='store_true')
    a.add_argument('--foes', action='store_true')
    a.add_argument('--top', action='store_true')
    a.add_argument('--final', action='store_true')
    a.add_argument('--budget', type=float, help='with --final: skip pictures newer than their models, and start no new one after this many seconds')
    o = a.parse_args()
    o.size = tuple(int(x) for x in o.size.split('x'))
    os.makedirs(o.out, exist_ok=True)
    began, longest = time.time(), 0
    for name in ([z for z in PALETTES if z[0] != '_'] if o.names == ['all'] else o.names):
        if o.budget:
            if traced(name): continue
            if time.time() - began + longest > o.budget: sys.exit(3)
        t = time.time()
        (sheet if o.kind == 'sheet' else board)(name, o)
        longest = max(longest, time.time() - t)
