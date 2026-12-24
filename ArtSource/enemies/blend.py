"""Turns a kit Model into Blender objects, exports it, and renders it."""
import math, os
import bpy
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from kit import Model, rgb

# role: roughness, metallic, emission. The game builds its own materials; these are for the thumbnails.
ROLES = {
    'Skin': (.55, 0, 0), 'Cloth': (.9, 0, 0), 'Leaf': (.6, 0, 0), 'Fur': (.95, 0, 0), 'Shell': (.28, 0, 0),
    'Stone': (.8, 0, 0), 'Wood': (.8, 0, 0), 'Bone': (.6, 0, 0), 'Metal': (.32, .35, 0), 'Gold': (.28, .45, 0),
    'Eye': (.12, 0, 0), 'Glow': (.5, 0, 1.), 'Ice': (.15, 0, .08),
}
SPEC = {'Eye': .2, 'Shell': .4, 'Ice': .45}
SHADE = np.array([.46, .38, .56])    # what full occlusion multiplies a colour by


def _sphere_dirs(n=28):
    g = math.pi * (3 - math.sqrt(5))
    out = []
    for i in range(n):
        z = 1 - (2 * i + 1) / n
        r = math.sqrt(1 - z * z)
        out.append((r * math.cos(g * i), r * math.sin(g * i), z))
    return np.array(out)


DIRS = _sphere_dirs()


def occlusion(model, reach):
    """Per part, an ambient occlusion factor per vertex, 1 is open."""
    allg = model.all()
    tree = BVHTree.FromPolygons([Vector(p) for p in allg.v], allg.f)
    out = {}
    for name, g in model.p.items():
        nrm = np.zeros_like(g.v)
        for f in g.f:
            p = g.v[list(f)]
            n = np.zeros(3)
            for i in range(1, len(f) - 1): n += np.cross(p[i] - p[0], p[i + 1] - p[0])
            for i in f: nrm[i] += n
        nrm /= np.maximum(np.linalg.norm(nrm, axis=1, keepdims=True), 1e-9)
        def open_at(p, n):
            o = Vector(p + n * .006)
            occ = tot = 0
            for q in DIRS + n * 1.02:
                l = math.sqrt(q @ q)
                if l < .05: continue
                q = q / l
                tot += 1
                hit = tree.ray_cast(o, Vector(q), reach)
                if hit[0] is not None: occ += 1 - (hit[3] / reach) * .7
                elif q[2] < 0 and -p[2] / q[2] < reach: occ += .55
            return 1 - occ / max(tot, 1)
        ao = np.array([open_at(p, n) for p, n in zip(g.v, nrm)])
        # a corner buried in a neighbouring shape would darken its whole face, so those look from further in
        near = {}
        for f in g.f:
            for i in f:
                if ao[i] < .5: near.setdefault(i, []).append(f)
        old = ao.copy()
        for i, fs in near.items():
            tot = acc = 0
            for f in fs[:6]:
                p = g.v[list(f)]; n = np.cross(p[1] - p[0], p[2] - p[0]); w = np.linalg.norm(n)
                if w < 1e-10: continue
                acc += w * open_at(g.v[i] * .55 + p.mean(0) * .45, n / w); tot += w
            if tot: ao[i] = max(old[i], .3 * old[i] + .7 * acc / tot)
        out[name] = ao
    return out


def mats():
    for role, (rough, metal, glow) in ROLES.items():
        if role in bpy.data.materials: continue
        m = bpy.data.materials.new(role)
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'
        if not glow: nt.links.new(a.outputs['Color'], b.inputs['Base Color'])      # glow shows its own colour and nothing else
        b.inputs['Roughness'].default_value = rough
        b.inputs['Metallic'].default_value = metal
        b.inputs['Specular IOR Level'].default_value = .5 if metal else SPEC.get(role, .12)   # little sheen, so colours stay deep
        if glow:
            nt.links.new(a.outputs['Color'], b.inputs['Emission Color'])
            b.inputs['Emission Strength'].default_value = glow
            b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Specular IOR Level'].default_value = 0


def lin(c): return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)


def build(model):
    """Makes the objects: an empty named after the enemy, parts below it. Mesh data and offsets are already in the
    FBX's axes (Y up, Z forward, X mirrored for Unity's left hand), and only the root is turned upright for Blender.
    The exporter undoes that one turn, so every node in the file ends up with no rotation at all. (Its own
    bake_space_transform does the same for flat scenes but leaves children of meshes turned by 90 degrees.)"""
    mats()
    h = model.all().v[:, 2].max()
    ao = occlusion(model, .42 * h)
    root = bpy.data.objects.new(model.id, None)
    root.empty_display_size = .1
    root.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.scene.collection.objects.link(root)
    objs, sums = {}, {}
    for name, g in model.p.items():
        piv = np.array(model.pivot[name])
        v = ((g.v - piv) * [-1, 1, 1])[:, [0, 2, 1]]
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in v], [], g.f)
        roles = [r for r in ROLES if r in g.m]
        for r in set(g.m) - set(ROLES): raise KeyError(f'{model.id}: unknown role {r}')
        for r in roles: me.materials.append(bpy.data.materials[r])
        me.polygons.foreach_set('material_index', [roles.index(r) for r in g.m])
        me.polygons.foreach_set('use_smooth', [bool(s) for s in g.s])
        col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        buf = []
        z = g.v[:, 2] / h
        k = ao[name]
        for f, c, r in zip(g.f, g.c, g.m):
            c = np.array(c)
            if r == 'Glow':  # unlit in the game, so its facets are painted in
                q = np.cross(g.v[f[1]] - g.v[f[0]], g.v[f[2]] - g.v[f[0]]); q = q / max(np.linalg.norm(q), 1e-12)
                glow = .86 + .2 * max(0, q @ (.5, .45, .74)) - .1 * max(0, -q[2])
            for i in f:
                a = 1 - k[i]
                if r == 'Glow': s = glow
                elif r == 'Eye': s = 1 - (1 - SHADE) * a * .35
                else: s = (1 - (1 - SHADE) * min(1, a * 1.15)) * (.93 + .1 * z[i])
                buf += [*np.clip(c * s, 0, 1), 1]
        col.data.foreach_set('color_srgb', buf)
        me.color_attributes.active_color = col
        me.update()
        me.set_sharp_from_angle(angle=math.radians(52))
        import bmesh
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='SHORT_EDGE', ngon_method='BEAUTY')
        bm.to_mesh(me); bm.free()
        for f, c, r in zip(g.f, g.c, g.m):
            p = g.v[list(f)]
            ar = sum(np.linalg.norm(np.cross(p[i] - p[0], p[i + 1] - p[0])) for i in range(1, len(f) - 1))
            s = sums.setdefault(r, [np.zeros(3), 0]); s[0] = s[0] + np.array(lin(c)) * ar; s[1] += ar
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        objs[name] = ob
    for name, ob in objs.items():
        par = model.parent[name]
        piv = np.array(model.pivot[name])
        if par in objs: ob.parent = objs[par]; piv = piv - np.array(model.pivot[par])
        else: ob.parent = root
        ob.location = (-piv[0], piv[2], piv[1])
    root['mean'] = {r: tuple(s[0] / max(s[1], 1e-9)) for r, s in sums.items()}
    return root, objs


def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for me in list(bpy.data.meshes): bpy.data.meshes.remove(me)


def export(root, objs, path):
    # the mean colour is a fallback for a viewer that ignores vertex colours
    for r, c in root['mean'].items():
        b = next(n for n in bpy.data.materials[r].node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        b.inputs['Base Color'].default_value = (*c, 1)
    mean = root['mean'].to_dict()
    del root['mean']
    bpy.ops.object.select_all(action='DESELECT')
    for o in [root, *objs.values()]: o.select_set(True)
    bpy.context.view_layer.objects.active = root
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'}, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=False, apply_scale_options='FBX_SCALE_ALL', use_mesh_modifiers=False,
                             mesh_smooth_type='OFF', colors_type='SRGB', bake_anim=False, add_leaf_bones=False, path_mode='STRIP')
    root['mean'] = mean
    if 'Glow' in bpy.data.materials: next(n for n in bpy.data.materials['Glow'].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0, 0, 0, 1)


# ---------------------------------------------------------------- rendering
def studio(px, samples=24):
    s = bpy.context.scene
    s.render.engine = 'CYCLES'
    s.cycles.device = 'CPU'
    s.cycles.samples = samples
    s.cycles.use_denoising = True
    s.cycles.denoiser = 'OPENIMAGEDENOISE'
    s.cycles.max_bounces = 4
    s.cycles.use_adaptive_sampling = True
    s.render.threads_mode = 'FIXED'; s.render.threads = 2
    s.render.resolution_x = s.render.resolution_y = px
    s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'
    s.render.image_settings.color_mode = 'RGBA'
    s.view_settings.view_transform = 'Standard'
    s.view_settings.look = 'None'
    w = s.world or bpy.data.worlds.new('w')
    s.world = w
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    # a soft sky: cool above, warm bounce below
    out = nt.nodes.new('ShaderNodeOutputWorld'); bg = nt.nodes.new('ShaderNodeBackground')
    ramp = nt.nodes.new('ShaderNodeValToRGB'); sep = nt.nodes.new('ShaderNodeSeparateXYZ'); tc = nt.nodes.new('ShaderNodeTexCoord')
    mp = nt.nodes.new('ShaderNodeMapRange'); mp.inputs[1].default_value = -1
    nt.links.new(tc.outputs['Generated'], sep.inputs[0]); nt.links.new(sep.outputs['Z'], mp.inputs[0])
    nt.links.new(mp.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0])
    e = ramp.color_ramp.elements
    e[0].color = (.50, .38, .34, 1); e[1].color = (.62, .74, 1., 1)
    m = e.new(.5); m.color = (.66, .62, .64, 1)
    bg.inputs[1].default_value = .56


def lights():
    def sun(d, power, col, ang):
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.color = col; l.angle = math.radians(ang)
        o = bpy.data.objects.new('sun', l); bpy.context.scene.collection.objects.link(o)
        o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
    sun((.55, .75, -.85), 3.1, (1, .94, .84), 12)       # key: from the upper left of the picture, in front
    sun((-.9, .35, -.15), .7, (.75, .82, 1), 40)        # fill: from the right
    sun((-.25, -1, -.55), 2.6, (1, .9, .8), 10)         # rim: from behind


def camera(pts, yaw=-28, pitch=17, fill=.92, fov=20):
    """Aims a long lens so that pts (n x 3, Blender space) fill the frame."""
    s = bpy.context.scene
    c = bpy.data.cameras.new('cam'); c.lens_unit = 'FOV'; c.angle = math.radians(fov)
    o = bpy.data.objects.new('cam', c); s.collection.objects.link(o); s.camera = o
    y, p = math.radians(yaw), math.radians(pitch)
    fwd = np.array([-math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)])
    right = np.array([math.cos(y), math.sin(y), 0])
    up = np.cross(right, fwd)
    pts = np.asarray(pts, float)
    tgt = (pts.min(0) + pts.max(0)) / 2
    dist = 5.
    half = math.tan(math.radians(fov) / 2) * fill
    for _ in range(12):
        rel = pts - (tgt - fwd * dist)
        z = rel @ fwd
        a, b = (rel @ right) / z, (rel @ up) / z
        cx, cy = (a.min() + a.max()) / 2, (b.min() + b.max()) / 2
        tgt = tgt + (right * cx + up * cy) * dist
        k = max(a.max() - a.min(), b.max() - b.min()) / 2 / half
        dist = max(.3, dist * k)
    o.location = tgt - fwd * dist
    m = Matrix((right, up, -fwd)).transposed()
    o.rotation_euler = m.to_euler()
    c.clip_start = .01
    return o


def shot(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def verts(objs):
    bpy.context.view_layer.update()
    out = []
    for o in objs.values():
        n = len(o.data.vertices)
        a = np.empty(n * 3); o.data.vertices.foreach_get('co', a)
        w = np.array(o.matrix_world); out.append(a.reshape(-1, 3) @ w[:3, :3].T + w[:3, 3])
    return np.vstack(out)


def ground(col, size=30):
    me = bpy.data.meshes.new('ground')
    me.from_pydata([(-size, -size, 0), (size, -size, 0), (size, size, 0), (-size, size, 0)], [], [(0, 1, 2, 3)])
    m = bpy.data.materials.get('_ground') or bpy.data.materials.new('_ground')
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*lin(rgb(col)), 1); b.inputs['Roughness'].default_value = 1
    me.materials.append(m)
    o = bpy.data.objects.new('ground', me); bpy.context.scene.collection.objects.link(o)
    return o
