#!/usr/bin/env python3
"""Builds the gem turrets with Blender's Python module.

    python3 build.py [--ids a,b | --tier 3] [--export] [--render] [--preview DIR] [--part 1/4]

--export   Assets/Resources/Art/Gems/<id>.fbx
--render   Assets/Resources/Icons/Gems/<id>.png, 256 px
--preview  quick thumbnails and small game-angle shots into DIR instead"""
import argparse, hashlib, inspect, json, os, pickle, sys, tempfile, time
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import numpy as np
from gemlib import *
from plinths import plinth, TOP
from registry import GEMS
import designs_t1_t3
for extra in ('designs_t4', 'designs_t5', 'designs_t6_t7', 'designs_parts'):
    if os.path.exists(os.path.join(HERE, extra + '.py')): __import__(extra)

INFO = {g['id']: g for g in json.load(open(os.path.join(ROOT, 'Docs', 'content', 'gems.json')))}
WIDE = {1: .62, 2: .65, 3: .69, 4: .74, 5: .80, 6: .86, 7: .90}
HIGH = {1: .53, 2: .58, 3: .65, 4: .73, 5: .81, 6: .88, 7: .94}
GAP = {1: .045, 2: .045, 3: .05, 4: .055, 5: .055, 6: .06, 7: .06}
SAFE = .45  # nothing may reach further than this from the axis, even while the gem spins


def cull(m, low):
    """Drops faces that no camera can see: hidden inside other parts, or facing down. low: lowest camera elevation in degrees.
    Parts are modelled as whole solids pushed into each other, so this saves about a third of the triangles."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    V = [Vector(p) for p in m.v]; tree = BVHTree.FromPolygons(V, m.f, all_triangles=False)
    N, ga, z0 = 90, math.pi * (3 - math.sqrt(5)), math.sin(math.radians(low))
    dirs = [Vector((math.sqrt(1 - z * z) * math.cos(i * ga), math.sqrt(1 - z * z) * math.sin(i * ga), z)) for i, z in ((i, z0 + (1 - z0) * (i + .5) / N) for i in range(N))]
    out = M()
    for i, f in enumerate(m.f):
        n, c = Vector(m.normal(i)), Vector(m.centre(i)); P = [c] + [c.lerp(V[k], .9) for k in f] + [c.lerp((V[a] + V[b]) / 2, .85) for a, b in zip(f, f[1:] + f[:1])]
        ds = sorted((d for d in dirs if d.dot(n) > .02), key=lambda d: -d.dot(n))
        if any(tree.ray_cast(p + n * 1e-4 + d * 1e-4, d)[0] is None for p in P for d in ds):
            out.f.append(f); out.c.append(m.c[i]); out.m.append(m.m[i]); out.s.append(m.s[i]); out.t.append(m.t[i])
    used = sorted({k for f in out.f for k in f}); to = {k: j for j, k in enumerate(used)}
    out.v = [m.v[k] for k in used]; out.f = [[to[k] for k in f] for f in out.f]; return out


CACHE = os.path.join(tempfile.gettempdir(), 'gemtd_cache')


def assemble(id):
    """Returns (base mesh, gem mesh around its own centre, height of that centre). Kept on disk until the code behind this gem changes."""
    fn = GEMS[id][0]; parts = open(sys.modules[fn.__module__].__file__).read().split('\n\n\n'); own = [p for p in parts if '@gem(' not in p or f"@gem('{id}'" in p]
    lib = [open(os.path.join(HERE, f)).read() for f in ('gemlib.py', 'plinths.py')] + [inspect.getsource(cull), inspect.getsource(model), repr((WIDE, HIGH, GAP, SAFE, INFO[id]))]
    if fn.__module__ == 'designs_parts': lib.append(open(os.path.join(HERE, 'parts.py')).read())
    if 'petal' in own[0]: lib.append(inspect.getsource(sys.modules['designs_t4'].petal))
    path = os.path.join(CACHE, id + '_' + hashlib.md5('\n'.join(own + lib).encode()).hexdigest() + '.pkl')
    if os.path.exists(path): return pickle.load(open(path, 'rb'))
    out = model(id); os.makedirs(CACHE, exist_ok=True)
    with open(path + str(os.getpid()), 'wb') as f: pickle.dump(out, f)
    os.replace(path + str(os.getpid()), path); return out


def model(id):
    g = INFO[id]; fn, opt = GEMS[id]; t = g['tier']
    m = fn().fix()
    lo, hi = m.bbox(); r = max(math.hypot(p[0], p[1]) for p in m.v)
    s = min(opt.get('w', WIDE[t]) / 2 / r, opt.get('h', HIGH[t]) / (hi[2] - lo[2]), SAFE / r)
    m.xf(loc=(0, 0, -(lo[2] + hi[2]) / 2 * s), s=s)
    b = opt.get('base') or {}
    if callable(b): base = b()
    else: base = plinth(t, **{'el': g['element'], 'sec': g['secondary'], **b})
    ext = max(max(abs(p[0]), abs(p[1])) for p in base.v); rm = max(math.hypot(p[0], p[1]) for p in base.v)
    if ext > SAFE - .002: # draw in whatever leans over the edge of the tile, leaving the middle alone
        k = lambda r: 1 if r < .34 else (.34 + (r - .34) * (SAFE - .342) / (max(ext, rm) - .34)) / r
        base.warp(lambda p: p * np.array([k(math.hypot(p[0], p[1]))] * 2 + [1]))
    base.warp(lambda p: np.array([p[0], p[1], max(p[2], 0)])) # loose rocks sit in the ground, not under it
    top = opt.get('top', TOP[t])
    z = top + opt.get('gap', GAP[t]) + (hi[2] - lo[2]) / 2 * s
    # at most three materials: with a glow and metal in play, dressed stone counts as metal
    if len(set(base.m) | set(m.m)) > 3:
        for o in (base, m): o.m = ['Metal' if x == 'Stone' else x for x in o.m]
    return cull(base.split_bent(), 4), cull(m.split_bent(), -12), z


def to_object(m, name, mats):
    import bpy, bmesh
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in m.v], [], m.f)
    used = [k for k in ('Gem', 'Metal', 'Stone', 'Glow') if k in m.m]
    for k in used: me.materials.append(mats[k])
    me.polygons.foreach_set('material_index', [used.index(k) for k in m.m])
    me.polygons.foreach_set('use_smooth', m.s)
    ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    ca.data.foreach_set('color_srgb', np.array([[*c, 1] for cs in m.c for c in cs], dtype=np.float32).ravel())
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free()
    soft = np.empty(len(me.polygons), dtype=bool); me.polygons.foreach_get('use_smooth', soft)
    me.set_sharp_from_angle(angle=math.radians(50)); me.polygons.foreach_set('use_smooth', soft) # the angle call marks every face smooth; cut facets must stay flat
    me.color_attributes.active_color = me.color_attributes['Col']; me.color_attributes.render_color_index = 0
    me.validate(); me.update()
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob


def dominant(ms, role):
    """Average colour of a role, so the plain material looks right even without a vertex-colour shader."""
    s, w = np.zeros(3), 1e-9
    for m in ms:
        for i, f in enumerate(m.f):
            if m.m[i] != role: continue
            p = [m.v[k] for k in f]; a = sum(np.linalg.norm(np.cross(p[k] - p[0], p[k + 1] - p[0])) for k in range(1, len(p) - 1))
            s += a * np.mean([hexc(c) ** 2.2 for c in m.c[i]], 0); w += a
    return s / w


def wipe():
    import bpy
    for coll in (bpy.data.objects, bpy.data.meshes, bpy.data.materials):
        for x in list(coll):
            if not x.get('keep'): coll.remove(x)


def export(id, path):
    import bpy
    wipe(); base, m, z = assemble(id); mats = {}
    for role, metal, rough in (('Gem', 0, .12), ('Metal', 1, .3), ('Stone', 0, .75), ('Glow', 0, .5)):
        x = mats[role] = bpy.data.materials.new(role); x.use_nodes = True; b = x.node_tree.nodes['Principled BSDF']
        c = dominant([base, m], role); b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
        if role == 'Glow': b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = 1
    ob, og = to_object(base, 'Base', mats), to_object(m, 'Gem', mats); og.location.z = z
    bpy.context.view_layer.update()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             mesh_smooth_type='OFF', colors_type='SRGB', use_mesh_modifiers=False, bake_anim=False, add_leaf_bones=False, path_mode='STRIP', use_custom_props=False)
    n = len(ob.data.polygons) + len(og.data.polygons); wipe(); return n


# ---------------------------------------------------------------- pictures

def studio(size, samples):
    import bpy
    s = bpy.context.scene
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    s.render.engine = 'CYCLES'; c = s.cycles; c.device = 'CPU'; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .02
    c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.denoising_prefilter = 'ACCURATE'; c.denoising_quality = 'HIGH'; c.max_bounces = 7; c.transmission_bounces = 6; c.glossy_bounces = 3; c.diffuse_bounces = 2
    c.caustics_reflective = c.caustics_refractive = False; c.sample_clamp_indirect = 4; c.sample_clamp_direct = 4; c.film_transparent_glass = False
    s.render.film_transparent = True; s.render.resolution_x = s.render.resolution_y = size; s.render.resolution_percentage = 100
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.compression = 90
    s.view_settings.view_transform = 'Standard'; s.view_settings.look = 'None'; s.render.use_persistent_data = False
    w = bpy.data.worlds.new('studio'); s.world = w; w.use_nodes = True; nt = w.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputWorld'); bg = nt.nodes.new('ShaderNodeBackground'); tc = nt.nodes.new('ShaderNodeTexCoord'); sep = nt.nodes.new('ShaderNodeSeparateXYZ')
    mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = -1
    cr = nt.nodes.new('ShaderNodeValToRGB'); e = cr.color_ramp.elements
    e[0].position = 0; e[0].color = (.10, .08, .13, 1); e[1].position = 1; e[1].color = (1, .97, .92, 1)
    x = e.new(.48); x.color = (.16, .15, .22, 1); x = e.new(.62); x.color = (.42, .46, .58, 1)
    nt.links.new(tc.outputs['Generated'], sep.inputs[0]); nt.links.new(sep.outputs['Z'], mr.inputs['Value']); nt.links.new(mr.outputs[0], cr.inputs[0]); nt.links.new(cr.outputs[0], bg.inputs[0]); nt.links.new(bg.outputs[0], out.inputs[0])
    bg.inputs[1].default_value = .7
    def area(name, loc, size, power, col):
        l = bpy.data.lights.new(name, 'AREA'); l.energy = power; l.size = size; l.color = col; o = bpy.data.objects.new(name, l); o['keep'] = 1; s.collection.objects.link(o)
        o.location = loc; o.rotation_euler = Vector((0, 0, .5)).__sub__(Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    from mathutils import Vector
    area('key', (-2.4, -2.6, 3.6), 1.6, 165, (1, .95, .86)); area('rim', (2.2, 2.4, 2.2), 1.2, 150, (.78, .88, 1)); area('fill', (3.0, -2.6, 1.0), 2.2, 34, (1, .86, .8))
    area('kick', (-2.6, 1.6, .9), 1.0, 40, (.9, .8, 1))
    cd = bpy.data.cameras.new('cam'); cam = bpy.data.objects.new('cam', cd); cam['keep'] = 1; s.collection.objects.link(cam); s.camera = cam
    return s, cam


def render_mats(look):
    import bpy
    out = {}
    trans, rough, glow = look.get('trans', .55), max(look.get('rough', .09), .07), look.get('glow', .1)
    for role in ('Gem', 'Metal', 'Stone', 'Glow'):
        x = bpy.data.materials.new('r' + role); x.use_nodes = True; nt = x.node_tree; b = nt.nodes['Principled BSDF']
        a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; nt.links.new(a.outputs[0], b.inputs['Base Color'])
        I = b.inputs
        if role == 'Gem':
            I['Roughness'].default_value = rough; I['IOR'].default_value = 1.55; I['Transmission Weight'].default_value = trans; I['Coat Weight'].default_value = .6; I['Coat Roughness'].default_value = .03
            nt.links.new(a.outputs[0], I['Emission Color']); I['Emission Strength'].default_value = glow
        elif role == 'Metal': I['Metallic'].default_value = 1; I['Roughness'].default_value = .27; nt.links.new(a.outputs[0], I['Emission Color']); I['Emission Strength'].default_value = .10
        elif role == 'Stone': I['Roughness'].default_value = .6; I['Coat Weight'].default_value = .12; I['Coat Roughness'].default_value = .3
        else: # pure light: its own colour and nothing else, so it never washes out
            nt.links.remove(I['Base Color'].links[0]); I['Base Color'].default_value = (0, 0, 0, 1); I['Specular IOR Level'].default_value = 0; nt.links.new(a.outputs[0], I['Emission Color']); I['Emission Strength'].default_value = look.get('emit', 1.0)
        out[role] = x
    return out


def polish(path, sat=1.22, contrast=1.1, gain=1.07):
    """Jewel colours: a touch more light, contrast and saturation than the plain render."""
    from PIL import Image
    a = np.asarray(Image.open(path).convert('RGBA')).astype(np.float32) / 255; rgb = a[..., :3] * gain; grey = (rgb @ np.array([.3, .59, .11], np.float32))[..., None]
    rgb = np.clip((grey + (rgb - grey) * sat - .5) * contrast + .5, 0, 1); Image.fromarray((np.dstack([rgb, a[..., 3]]) * 255 + .5).astype(np.uint8), 'RGBA').save(path)


def shoot(s, cam, id, path, az=24, el=27, fill=.93, size=None, fixed=None):
    import bpy
    from mathutils import Vector
    base, m, z = assemble(id); mats = render_mats(GEMS[id][1].get('look', {}))
    to_object(base, 'Base', mats); og = to_object(m, 'Gem', mats); og.location.z = z
    a, e = math.radians(az), math.radians(el); d = np.array([math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)])
    P = np.array(base.v + [p + (0, 0, z) for p in m.v])
    q = look(d); u = P @ q[:, 0], P @ q[:, 1]
    c = (min(u[0]) + max(u[0])) / 2, (min(u[1]) + max(u[1])) / 2; ext = max(max(u[0]) - min(u[0]), max(u[1]) - min(u[1])) / fill
    if fixed: ext = fixed
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = ext
    cam.location = Vector(q[:, 0] * c[0] + q[:, 1] * c[1] + d * 6); cam.rotation_euler = Vector(-d).to_track_quat('-Z', 'Y').to_euler()
    if size: s.render.resolution_x = s.render.resolution_y = size
    s.render.filepath = path; bpy.ops.render.render(write_still=True); polish(path); wipe()


def main():
    ap = argparse.ArgumentParser(); ap.add_argument('--ids'); ap.add_argument('--tier', type=int); ap.add_argument('--part'); ap.add_argument('--skip', action='store_true', help='leave thumbnails that already exist')
    ap.add_argument('--export', action='store_true'); ap.add_argument('--render', action='store_true'); ap.add_argument('--preview'); ap.add_argument('--samples', type=int, default=32); ap.add_argument('--size', type=int, default=160)
    A = ap.parse_args()
    ids = [i for i in INFO if i in GEMS and (not A.ids or i in A.ids.split(',')) and (not A.tier or INFO[i]['tier'] == A.tier)]
    if A.part: k, n = map(int, A.part.split('/')); ids = ids[k - 1::n]
    if A.export:
        for i in ids: print(i, export(i, f'{ROOT}/Assets/Resources/Art/Gems/{i}.fbx'), 'tris', flush=True)
    if A.render or A.preview:
        s, cam = studio(256 if A.render else A.size, A.samples if A.render else 14); t = time.time()
        for i in ids:
            if A.skip and os.path.exists(f'{ROOT}/Assets/Resources/Icons/Gems/{i}.png'): continue
            if A.render:
                out = f'{ROOT}/Assets/Resources/Icons/Gems/{i}.png'; os.makedirs(os.path.dirname(out), exist_ok=True); shoot(s, cam, i, out)
            else:
                os.makedirs(A.preview, exist_ok=True); shoot(s, cam, i, f'{A.preview}/{i}.png', size=A.size)
        print(len(ids), 'pictures in', round(time.time() - t), 's')


if __name__ == '__main__': main()
