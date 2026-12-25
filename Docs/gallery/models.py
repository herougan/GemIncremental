#!/usr/bin/env python3
"""Gathers the models each filmed fight needs into one .glb beside it, for the gallery page. Needs bpy.
    Headless/run.sh ReplayTest record <folder> <Assets/Resources> forest:14:5:1:40 garden:640:9:30:50 marble:2100:10:1000:45
    Docs/gallery/models.py <folder> forest garden marble
Then serve index.html and fight.js beside the films, the models, and the pictures index.html names
(screens from Docs/ui/tools/shoot_unity.py, places from Assets/Resources/Splash)."""
import bpy,json,sys,os
A=os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources/Art/")
folder_, names = sys.argv[1], sys.argv[2:]
for n in names:
    f=json.load(open(f"{folder_}/film_{n}.json")); need={}
    for p in f["pieces"]:
        for folder in (["garden"] if p[6] else [])+[f["zone"],"common","garden"]:
            if os.path.exists(f"{A}Env/{folder}/{p[0]}.fbx"): need[f"{folder}/{p[0]}"]=f"Env/{folder}/{p[0]}"; break
        else: print("missing",p)
    for g in f["gems"]: need["gem/"+g["id"]]="Gems/"+g["id"]
    for e in f["defs"]: need["enemy/"+e["id"]]="Enemies/"+e["id"]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for key,path in need.items():
        old=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=A+path+".fbx"); new=[o for o in bpy.data.objects if o not in old]
        r=bpy.data.objects.new(key.replace("/","__"),None); bpy.context.scene.collection.objects.link(r)
        for o in new:
            if o.parent is None: o.parent=r
            if o.type=="MESH": o.data.color_attributes.active_color_index=0; o.data.color_attributes.render_color_index=0
    # one material per name
    for o in bpy.data.objects:
        if o.type=="MESH":
            for i,m in enumerate(o.data.materials):
                b=m.name.split(".")[0]
                if m.name!=b and b in bpy.data.materials: o.data.materials[i]=bpy.data.materials[b]
    bpy.ops.export_scene.gltf(filepath=f"{folder_}/{n}.glb",export_format="GLB",export_vertex_color="ACTIVE",export_all_vertex_colors=False,export_animations=False,export_yup=True)
    print(n,len(need),os.path.getsize(f"{folder_}/{n}.glb")//1024,"KB",sorted({m.name for m in bpy.data.materials}))
