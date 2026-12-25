"""The stage for the splash pictures: puts the game's own models on a set, poses them, lights them and renders with
Cycles to one EXR holding colour, distance and masks. paint.py turns that into an illustration.

Axes are Blender's: x to the right, y away from the viewer, z up. A model at yaw 0 looks at the viewer (towards -y);
positive yaw turns it to the picture's right. Scene units are tiles.
"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
# The models come from this checkout once the art branches are merged, and from their worktrees until then.
ART = ['Assets/Resources/Art']
TREES = [ROOT] + [os.path.join(os.path.dirname(ROOT), t) for t in ('art-enemies', 'art-gems', 'art-env')]

ROLES = {  # role: roughness, metallic, specular
    'Skin': (.5, 0, .3), 'Cloth': (.9, 0, .1), 'Leaf': (.6, 0, .2), 'Fur': (.9, 0, .1), 'Shell': (.25, 0, .5), 'Stone': (.8, 0, .2), 'Wood': (.75, 0, .2),
    'Bone': (.55, 0, .3), 'Metal': (.3, .55, .5), 'Gold': (.25, .75, .5), 'Eye': (.08, 0, .6), 'Glow': (.6, 0, 0), 'Ice': (.12, 0, .6), 'Ground': (.95, 0, .1),
    'Flesh': (.45, 0, .4), 'Wax': (.35, 0, .4), 'Gem': (.08, 0, .8),
}


def lin(c):
    if isinstance(c, str): c = c.lstrip('#'); c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def find(rel):
    for t in TREES:
        p = os.path.join(t, 'Assets', 'Resources', 'Art', rel)
        if os.path.exists(p): return p
    raise FileNotFoundError(rel)


class Stage:
    def __init__(self, size=1920, samples=32, ambient=('#8fa7c0', '#6d6a70', '#4a3d38'), power=.6, glow=1.05, bounces=3):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        import addon_utils
        addon_utils.enable('cycles')
        s = self.s = bpy.context.scene
        s.render.engine = 'CYCLES'; c = s.cycles
        c.device = 'CPU'; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .07; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'
        c.max_bounces = bounces; c.diffuse_bounces = 2; c.glossy_bounces = 2; c.transmission_bounces = 2; c.sample_clamp_indirect = 4; c.caustics_reflective = c.caustics_refractive = False
        s.render.resolution_x = s.render.resolution_y = size; s.render.film_transparent = True
        s.render.threads_mode = 'FIXED'; s.render.threads = 2
        s.view_settings.view_transform = 'Standard'
        self.glow, self.lib, self.mat, self.marks, self.room = glow, {}, {}, {}, 1.
        w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; n, l = w.node_tree.nodes, w.node_tree.links; n.clear()
        geo, sep, mp, ramp, bg, out = (n.new('ShaderNode' + k) for k in ('NewGeometry', 'SeparateXYZ', 'MapRange', 'ValToRGB', 'Background', 'OutputWorld'))
        mp.inputs['From Min'].default_value = -1; e = ramp.color_ramp.elements
        e[0].color, e[1].color = (*lin(ambient[0]), 1), (*lin(ambient[2]), 1); e.new(.5).color = (*lin(ambient[1]), 1); bg.inputs[1].default_value = power
        l.new(geo.outputs['Incoming'], sep.inputs[0]); l.new(sep.outputs['Z'], mp.inputs['Value']); l.new(mp.outputs[0], ramp.inputs[0]); l.new(ramp.outputs[0], bg.inputs[0]); l.new(bg.outputs[0], out.inputs[0])

    def ambient(self, cols, power=None):
        """The soft light from everywhere: sky, horizon, ground."""
        n = self.s.world.node_tree.nodes; e = next(x for x in n if x.type == 'VALTORGB').color_ramp.elements
        for i, c in zip((0, 1, 2), cols): e[i].color = (*lin(c), 1)
        if power is not None: next(x for x in n if x.type == 'BACKGROUND').inputs[1].default_value = power

    def mark(self, name, p): self.marks[name] = p
    def spots(self): return {k: self.where(p) for k, p in self.marks.items()}

    # -------------------------------------------------------- materials

    def material(self, role):
        if role in self.mat: return self.mat[role]
        rough, metal, spec = ROLES.get(role, ROLES['Stone'])
        m = self.mat[role] = bpy.data.materials.new('S_' + role); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
        b = n['Principled BSDF']; col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'; info = n.new('ShaderNodeObjectInfo')
        b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value, b.inputs['Specular IOR Level'].default_value = rough, metal, spec
        tone = n.new('ShaderNodeHueSaturation'); at = n.new('ShaderNodeAttribute'); at.attribute_type = 'OBJECT'; at.attribute_name = 'shade'
        l.new(col.outputs[0], tone.inputs['Color']); l.new(at.outputs['Fac'], tone.inputs['Value']); l.new(tone.outputs[0], b.inputs['Base Color'])
        if role in ('Glow', 'Gem'):
            lit = n.new('ShaderNodeAttribute'); lit.attribute_type = 'OBJECT'; lit.attribute_name = 'lit'
            l.new(tone.outputs[0], b.inputs['Emission Color']); k = n.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = self.glow if role == 'Glow' else .55
            l.new(lit.outputs['Fac'], k.inputs[0]); l.new(k.outputs[0], b.inputs['Emission Strength']); m.cycles.emission_sampling = 'NONE'
        # masks for the painter: red people, green heroes, blue whatever must stay sharp
        aov = n.new('ShaderNodeOutputAOV'); aov.aov_name = 'Mask'
        if role == 'Eye':
            mx = n.new('ShaderNodeCombineColor'); sp = n.new('ShaderNodeSeparateColor'); l.new(info.outputs['Color'], sp.inputs[0]); l.new(sp.outputs[0], mx.inputs[0]); l.new(sp.outputs[1], mx.inputs[1]); mx.inputs[2].default_value = 1
            l.new(mx.outputs[0], aov.inputs[0])
        else: l.new(info.outputs['Color'], aov.inputs[0])
        return m

    # -------------------------------------------------------- models

    def load(self, rel):
        """Imports a file once; every use is a copy that shares the meshes."""
        if rel in self.lib: return self.lib[rel]
        before = set(bpy.data.objects); out = os.dup(1); null = os.open(os.devnull, os.O_WRONLY); os.dup2(null, 1)
        try: bpy.ops.import_scene.fbx(filepath=find(rel))
        finally: os.dup2(out, 1); os.close(out); os.close(null)
        new = [o for o in bpy.data.objects if o not in before]; parts = []
        for o in new:
            if o.type == 'MESH':
                me = o.data
                for i, m in enumerate(me.materials): me.materials[i] = self.material(m.name.split('.')[0])
                if me.color_attributes and 'Col' not in me.color_attributes: me.color_attributes[0].name = 'Col'
            parts.append((o.name.split('.')[0], o.data if o.type == 'MESH' else None, o.parent.name.split('.')[0] if o.parent else None, o.matrix_local.copy()))
        for o in new: bpy.data.objects.remove(o)
        self.lib[rel] = parts
        return parts

    def put(self, rel, x=0, y=0, z=0, yaw=0, scale=1, pose=None, tilt=(0, 0), mask=(0, 0, 0), shade=1., lit=1., squash=1., hide=()):
        """pose: part name -> (x, y, z) degrees, or six numbers with an offset. In a part's own axes x is the picture's right (for a
        model that faces us), y is up, z towards us: a positive x turn nods forward, ArmL swings out on +z, ArmR on -z."""
        loose = type(pose).__name__ == 'Loose'; parts, made, pose = self.load(rel), {}, dict(pose or {})
        root = bpy.data.objects.new('at', None); self.s.collection.objects.link(root)
        root.matrix_world = Matrix.Translation((x, y, z)) @ Euler((math.radians(tilt[0]), math.radians(tilt[1]), 0)).to_matrix().to_4x4() @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Diagonal((scale, scale, scale * squash, 1))
        names = {p[0] for p in parts}; bad = set(pose) - names if not loose else set()
        if bad: raise KeyError(f'{rel}: no part {sorted(bad)}; it has {sorted(names)}')
        gone = set(hide)
        for name, me, par, local in parts:
            o = bpy.data.objects.new(name, me); self.s.collection.objects.link(o); made[name] = (o, par, local)
        for name, (o, par, local) in made.items():
            o.parent = made[par][0] if par in made else root
            if name in pose:
                q = pose[name]; local = local @ (Matrix.Translation(q[3:]) if len(q) > 3 else Matrix()) @ Euler([math.radians(a) for a in q[:3]], 'YXZ').to_matrix().to_4x4()
            o.matrix_local = local; o.color = (*mask, 1); o['shade'] = float(shade); o['lit'] = float(lit)
            if name in gone: o.hide_render = True
        return root

    def foe(self, id, x=0, y=0, z=0, yaw=0, scale=1, pose=None, **k): return self.put(f'Enemies/{id}.fbx', x, y, z, yaw, scale, pose, mask=(1, 0, 0), **k)
    def gem(self, id, x=0, y=0, z=0, yaw=0, scale=1, pose=None, lit=1.6, **k): return self.put(f'Gems/{id}.fbx', x, y, z, yaw, scale, pose, mask=(0, 1, 0), lit=lit, **k)
    def prop(self, zone, piece, x=0, y=0, z=0, yaw=0, scale=1, **k): return self.put(f'Env/{zone}/{piece}.fbx', x, y, z, yaw, scale, **k)
    def core(self, x=0, y=0, z=0, yaw=0, scale=1, cracked=False, lit=1.4, **k): return self.put(f'Env/common/core{"_cracked" if cracked else ""}.fbx', x, y, z, yaw, scale, mask=(0, 1, 0), lit=lit, **k)
    def shot(self, element, x, y, z, yaw=0, scale=3, tilt=(0, 0), lit=2.): return self.put(f'Projectiles/{element}.fbx', x, y, z, yaw, scale, tilt=tilt, mask=(0, 1, 0), lit=lit)

    def tiles(self, zone, plan, x0, y0, z=0, seed=1, walls=('wall', 'wall', 'wall_2'), floors=('floor', 'floor', 'floor_2', 'floor_3'), **k):
        """plan: rows of text, the farthest first. '.' floor, '#' wall, 'o' buildable, ' ' nothing. x0, y0 is the nearest left tile."""
        r = random.Random(seed)
        for j, row in enumerate(reversed(plan)):
            for i, c in enumerate(row):
                if c == ' ': continue
                piece = r.choice(floors) if c == '.' else 'buildable' if c == 'o' else r.choice(walls)
                self.prop(zone, piece, x0 + i, y0 + j, z, yaw=r.choice((0, 90, 180, 270)) if c in '.#' else 0, **k)

    def mesh(self, verts, faces, col, role='Stone', smooth=False, mask=(0, 0, 0), lit=1.):
        """A shape of our own. col is one colour or one per face."""
        me = bpy.data.meshes.new('own'); me.from_pydata(verts, [], faces); me.materials.append(self.material(role)); a = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        cols = [col] * len(faces) if isinstance(col, str) or not isinstance(col[0], (str, tuple, list)) else col; buf = []
        for f, c in zip(faces, cols): buf += [*lin(c), 1] * len(f)
        a.data.foreach_set('color', buf)
        if smooth: me.polygons.foreach_set('use_smooth', [True] * len(faces))
        o = bpy.data.objects.new('own', me); self.s.collection.objects.link(o); o.color = (*mask, 1); o['shade'] = 1.; o['lit'] = float(lit)
        return o

    def ground(self, cols, x=(-30, 30), y=(-6, 60), z=0, step=1.2, bumps=.1, role='Ground', seed=3, shape=None):
        """A faceted ground that rises and falls a little. cols: colours to pick from. shape(x, y) adds height."""
        r = random.Random(seed); nx, ny = int((x[1] - x[0]) / step), int((y[1] - y[0]) / step); v, f, c = [], [], []
        for j in range(ny + 1):
            for i in range(nx + 1):
                px, py = x[0] + (i + (r.random() - .5) * .6) * step, y[0] + (j + (r.random() - .5) * .6) * step
                v.append((px, py, z + (r.random() - .5) * 2 * bumps + (shape(px, py) if shape else 0)))
        for j in range(ny):
            for i in range(nx):
                a = j * (nx + 1) + i; t = [(a, a + 1, a + nx + 2), (a, a + nx + 2, a + nx + 1)] if r.random() < .5 else [(a, a + 1, a + nx + 1), (a + 1, a + nx + 2, a + nx + 1)]
                f += t; c += [r.choice(cols), r.choice(cols)]
        return self.mesh(v, f, c, role)

    def bits(self, col, n, box, size=(.02, .08), role='Glow', seed=5, lit=1.5):
        """Loose flakes in the air: embers, petals, snow, dust. box: ((x0, x1), (y0, y1), (z0, z1))."""
        r = random.Random(seed); v, f, c = [], [], []
        for _ in range(n):
            p = Vector([r.uniform(*b) for b in box]); s = r.uniform(*size); m = Euler([r.uniform(0, 6.28) for _ in range(3)]).to_matrix(); k = len(v)
            for q in ((-1, -.4, 0), (.2, -1, 0), (1, .3, 0), (-.1, 1, 0)): v.append(tuple(p + m @ Vector(q) * s))
            f.append((k, k + 1, k + 2, k + 3)); c.append(col if isinstance(col, str) else r.choice(col))
        return self.mesh(v, f, c, role, lit=lit)

    # -------------------------------------------------------- light and lens

    def _lamp(self, kind, col, power, loc, to=None, **k):
        d = bpy.data.lights.new(kind, kind); d.energy, d.color = power, lin(col)
        for a, b in k.items(): setattr(d, a, b)
        o = bpy.data.objects.new(kind, d); o.location = loc; self.s.collection.objects.link(o)
        if to is not None: o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (Vector(to) - Vector(loc)).to_track_quat('-Z', 'Y')
        return o

    def sun(self, col, power, way, soft=3): return self._lamp('SUN', col, power, (0, 0, 0), way, angle=math.radians(soft))
    def area(self, col, power, loc, to, size=2): return self._lamp('AREA', col, power, loc, to, size=size)
    def spot(self, col, power, loc, to, cone=40, blend=.6, soft=.3): return self._lamp('SPOT', col, power, loc, to, spot_size=math.radians(cone), spot_blend=blend, shadow_soft_size=soft)
    def lamp(self, col, power, loc, soft=.25): return self._lamp('POINT', col, power, loc, shadow_soft_size=soft)

    def camera(self, eye, to, fov=45, roll=0, focus=None, fstop=0, far=60):
        c = bpy.data.cameras.new('c'); c.angle = math.radians(fov); c.clip_start, c.clip_end = .02, 500
        o = bpy.data.objects.new('c', c); self.s.collection.objects.link(o); self.s.camera = o; way = Vector(to) - Vector(eye)
        o.matrix_world = Matrix.Translation(eye) @ way.to_track_quat('-Z', 'Y').to_matrix().to_4x4() @ Matrix.Rotation(math.radians(roll), 4, 'Z')
        if fstop: c.dof.use_dof = True; c.dof.aperture_fstop = fstop; c.dof.focus_distance = focus if isinstance(focus, (int, float)) else (Vector(focus or to) - Vector(eye)).dot(way.normalized())
        self.far = far; self.eye, self.way, self.fov, self.roll = Vector(eye), way.normalized(), math.radians(fov), roll
        return o

    def where(self, p):
        """Where a point falls in the picture as composed (0 to 1 from the top left), for painted light and glows."""
        bpy.context.view_layer.update(); q = self.s.camera.matrix_world.inverted() @ Vector(p); k = -q.z * math.tan(self.fov / 2)
        return (.5 + q.x / k / 2 / self.room, .5 - q.y / k / 2 / self.room)

    def shoot(self, path):
        s, v = self.s, self.s.view_layers[0]
        v.use_pass_mist = True; s.world.mist_settings.start = 0; s.world.mist_settings.depth = self.far; s.world.mist_settings.falloff = 'LINEAR'
        a = v.aovs.add(); a.name = 'Mask'; a.type = 'COLOR'
        im = s.render.image_settings
        if hasattr(im, 'media_type'): im.media_type = 'MULTI_LAYER_IMAGE'
        im.file_format = 'OPEN_EXR_MULTILAYER'; im.color_depth = '16'; im.exr_codec = 'ZIP'
        s.render.filepath = path; out = os.dup(1); null = os.open(os.devnull, os.O_WRONLY); os.dup2(null, 1)
        try: bpy.ops.render.render(write_still=True)
        finally: os.dup2(out, 1); os.close(out); os.close(null)


def read(path):
    """The EXR as a dict: rgb (linear, premultiplied), a, far (0 near .. 1 far), who (people, heroes, keep)."""
    import OpenEXR
    with OpenEXR.File(path, separate_channels=True) as f: ch = {k: v.pixels for part in f.parts for k, v in part.channels.items()}
    def layer(name, comps):
        for k in ch:
            if k.endswith(f'{name}.{comps[0]}'): p = k[:-len(comps[0])]; return np.dstack([ch[p + c] for c in comps]).astype(np.float32)
        raise KeyError(f'{name} in {sorted(ch)}')
    c = layer('Combined', 'RGBA')
    try: far = layer('Mist', 'Z')[..., 0]
    except KeyError: far = layer('Mist', 'V')[..., 0] if any('Mist.V' in k for k in ch) else layer('Mist', 'X')[..., 0]
    try: who = layer('Mask', 'RGB')
    except KeyError: who = layer('Mask', 'XYZ')
    return dict(rgb=c[..., :3], a=np.clip(c[..., 3], 0, 1), far=np.clip(far, 0, 1), who=np.clip(who, 0, 1))
