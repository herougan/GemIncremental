#!/usr/bin/env python3
"""Renders the thumbnails from the scenes that `build.py --blend DIR` left behind: same camera angle, same three
lights, same soft sky for everyone. Skips what is already newer than its scene, so an interrupted run can go on.
  flock /tmp/heavy.lock python3 icons.py DIR
  python3 icons.py DIR --sheets                            only puts the contact sheets together"""
import os, sys, time
import build as M
import blend as B
from PIL import Image

PX = 320
LIMIT = 440     # seconds: stop cleanly inside the shared machine's 8-minute rule, run again for the rest


def main():
    d = sys.argv[1]
    t0 = time.time()
    done = left = 0
    os.makedirs(f'{d}/png', exist_ok=True)
    for e in M.DATA['enemies']:
        src, big = f"{d}/{e['id']}.blend", f"{d}/png/{e['id']}.png"
        if not os.path.exists(src) or (os.path.exists(big) and os.path.getmtime(big) > os.path.getmtime(src)): continue
        if '--sheets' in sys.argv or time.time() - t0 > LIMIT: left += 1; continue
        B.bpy.ops.wm.open_mainfile(filepath=src)
        B.studio(PX, 16); B.lights()
        B.bpy.context.scene.render.threads = 8     # the lock's holder may use the machine
        B.bpy.context.scene.cycles.adaptive_threshold = .05
        B.bpy.context.scene.cycles.max_bounces = 2
        for r in B.ROLES:
            if r in B.bpy.data.materials: next(n for n in B.bpy.data.materials[r].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Specular IOR Level'].default_value = .5 if B.ROLES[r][1] else B.SPEC.get(r, .12)
        B.camera(B.verts({o.name: o for o in B.bpy.data.objects if o.type == 'MESH'}))
        B.shot(big); done += 1
        out = f"{M.ROOT}/Assets/Resources/Icons/Enemies/{e['id']}.png"
        os.makedirs(os.path.dirname(out), exist_ok=True)
        Image.open(big).convert('RGBA').resize((256, 256), Image.LANCZOS).save(out)
        print(e['id'], f'{time.time() - t0:.0f} s', flush=True)
    print(done, 'rendered,', left, 'left')
    for z in M.ZONES:
        its = [(e['id'], f"{d}/png/{e['id']}.png") for e in M.DATA['enemies'] if e['zone'] == z]
        if all(os.path.exists(p) for _, p in its): M.sheet([(n, Image.open(p).convert('RGBA')) for n, p in its], f'{M.ROOT}/Docs/art/enemies_{z}.jpg', PX, 3, M.SHEET_BG[z])


if __name__ == '__main__': main()
