"""Rebuild every Gutrot model:  blender -b -P tools/blender/make_models.py [-- --sheet]

Writes Assets/Gutrot/Resources/Models/*.fbx, reads each one back to check it, and with --sheet
renders Shots/blender/contact.png from the re-imported files. Add --world to rebuild only the models
in world_models.py (the sheet is then Shots/blender/world.png), or --only=Name,Name for a few.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True

import bpy
from mathutils import Vector
import common
import models
import world_models

ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "Assets/Gutrot/Resources/Models")
SHOTS = os.path.join(ROOT, "Shots/blender")
BUDGET = {"Tidebell": 1300, "Sneezel": 1300, "Hushmoth": 1900, "Glowgrub": 1500, "Pod": 1500, "OldTooth": 4000, "Rib": 800, **world_models.BUDGET}
WORLD = "--world" in sys.argv
LIST = world_models.ALL if WORLD else {**models.ALL, **world_models.ALL}

# --only=Sneezel,Hushmoth rebuilds just those.
ONLY = next((a[7:].split(",") for a in sys.argv if a.startswith("--only=")), None)
if ONLY:
    LIST = {n: LIST[n] for n in ONLY}


def bounds(ob):
    """World bounds, converted back to Unity axes."""
    pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
    pts = [(-p.x, p.z, -p.y) for p in pts]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


def build():
    os.makedirs(OUT, exist_ok=True)
    made = {}
    for name, (fn, count) in LIST.items():
        common.reset()
        objs = [fn(v).bake(f"{name}_{v}") for v in range(count)]
        made[name] = {o.name: bounds(o) for o in objs}
        common.export(objs, os.path.join(OUT, name + ".fbx"))
    return made


def check(made):
    common.reset()
    bad, objs = 0, []
    for name, parts in made.items():
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), colors_type='LINEAR')
        bpy.context.view_layer.update()
        new = sorted(set(bpy.data.objects) - before, key=lambda o: o.name)
        named = [o.name for o in new] == sorted(parts)
        for o in new:
            problems = [] if named else ["names"]
            lo, hi = bounds(o)
            was = parts[o.name]
            if max(abs(a - b) for x, y in zip((lo, hi), was) for a, b in zip(x, y)) > 1e-3:
                problems.append("size")
            if len(o.data.color_attributes) != 1 or len(o.material_slots) != 1:
                problems.append("slots")
            glow = [c.color[3] for c in o.data.color_attributes[0].data]
            tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
            if tris > BUDGET.get(name, 900):
                problems.append("budget")
            print(f"MODEL {o.name:11} tris {tris:5}  min {[round(x, 2) for x in lo]}  max {[round(x, 2) for x in hi]}"
                  f"  glow {min(glow):.2f}..{max(glow):.2f}  {' '.join(problems) or 'ok'}")
            bad += bool(problems)
            objs.append(o)
    return bad, objs


def sheet(objs):
    sc = bpy.context.scene
    for m in list(bpy.data.materials):  # the importer's plain copies
        bpy.data.materials.remove(m)
    for o in objs:
        o.data.materials.clear()
        o.data.materials.append(common.material())
        name, v = o.name.split("_")
        row = list(models.ALL).index(name)
        col = row * 3 + int(v) if row < 6 else 18 + (row - 6) * 2
        x, y = (col % 6) * 2.5, -(col // 6) * 2.75
        big = 1.25 if row in (6, 7) else 1.5 if row == 8 else 1
        o.scale *= big
        if 6 <= row <= 8:
            x, y = [2.0, 6.6, 10.2][row - 6], -8.5
        if ONLY:
            big, x, y = 1, 1.6 + int(v) * 4, -1.5 - ONLY.index(name) * 3.2
        # Turn a little so depth reads; the rib is shown from the side.
        o.rotation_mode = 'QUATERNION'
        o.rotation_quaternion = Vector((0, 0, 1)).to_track_quat('Z', 'Y').__class__((0, 0, 1), 1.35 if row == 8 else 0.4) @ o.rotation_quaternion
        o.location = (x, 0, y - (0.7 if row == 8 else 0))
    sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*common.HAZE, 1)
    bg.inputs[1].default_value = 1.0
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.angle = 2.2, 0.4
    sun.rotation_euler = (0.85, 0.0, -0.6)
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', 16.2
    cam.location, cam.rotation_euler = (6.25, -20, -4.55 + 4.0), (1.5708 - 0.2, 0, 0)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.view_settings.view_transform = 'Standard'
    sc.render.engine = next(e for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT')
                            if e in sc.render.bl_rna.properties['engine'].enum_items)
    sc.render.resolution_x, sc.render.resolution_y = 1900, 1480
    sc.render.filepath = os.path.join(SHOTS, "contact.png")
    os.makedirs(SHOTS, exist_ok=True)
    bpy.ops.render.render(write_still=True)


bad, objects = check(build())
if "--sheet" in sys.argv:
    if WORLD:
        os.makedirs(SHOTS, exist_ok=True)
        world_models.sheet(objects, os.path.join(SHOTS, "world.png"))
    else:
        small = [o for o in objects if o.name.split("_")[0] in models.ALL]
        for o in set(objects) - set(small):
            bpy.data.objects.remove(o)
        sheet(small)
print("MODELS", "FAILED" if bad else "OK")
if bad:
    sys.exit(1)
