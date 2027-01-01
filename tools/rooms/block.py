"""Blocks a room in grey for the dungeon camera. blender -b -P block.py -- <room.py> <out folder>
Writes grey.png (what gets painted over) and room.bytes (what the painting is laid back onto).
x is game x, y is game z, z is up. The camera is orthographic: yaw 45, pitch 42, WIDE metres across, looking at LOOK."""
import bpy, math, mathutils, sys, random
room, out = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
COL = dict(stone=(.5, .5, .52), dark=(.25, .25, .3), water=(.05, .55, .6), wood=(.45, .28, .14), cap=(.42, .15, .5), stem=(.8, .74, .6), rib=(.9, .88, .8), seal=(.75, .6, .25), leaf=(.2, .5, .2))
mats = {}
def mat(n):
    if n not in mats:
        m = bpy.data.materials.new(n); m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*COL[n], 1); b.inputs['Roughness'].default_value = 1
        mats[n] = m
    return mats[n]
def done(m):
    o = bpy.context.object; o.data.materials.append(mat(m)); return o
def box(x0, x1, y0, y1, z0, z1, m='stone'):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0+x1)/2, (y0+y1)/2, (z0+z1)/2)); o = done(m); o.scale = (x1-x0, y1-y0, z1-z0); return o
def cyl(x, y, r, z0, z1, m='stone', v=40, r2=None):
    bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r if r2 is None else r2, depth=z1-z0, vertices=v, location=(x, y, (z0+z1)/2)); return done(m)
def ball(x, y, z, r, flat=1, m='stone'):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, z), segments=24, ring_count=12); o = done(m); o.scale.z = flat; return o
def shroom(x, y, z, h, r):
    cyl(x, y, r*.24, z, z+h, 'stem', 16, r*.18); ball(x, y, z+h-.1, r, .5, 'cap')
def rib(x, y, z, r, turn, thick=.28):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=thick, location=(x, y, z), rotation=(math.pi/2, 0, math.radians(turn)), major_segments=40, minor_segments=8); return done('rib')
LOOK, WIDE = (0, 0, 1), 44
exec(compile(open(room).read(), room, 'exec'))
sc = bpy.context.scene
# room.bytes: the blocks as the game reads them (x, up, z), one group per kind: 0 solid, 1 water
import struct
dg = bpy.context.evaluated_depsgraph_get()
groups = ([], [])
for o in list(sc.objects):
    if o.type != 'MESH': continue
    e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles()
    g = groups[1 if o.data.materials and o.data.materials[0].name == 'water' else 0]
    for t in me.loop_triangles:
        g += [o.matrix_world @ me.vertices[v].co for v in reversed(t.vertices)]
    e.to_mesh_clear()
with open(out+'/room.bytes', 'wb') as f:
    f.write(struct.pack('<4f', LOOK[0], LOOK[2], LOOK[1], WIDE))
    for g in groups:
        f.write(struct.pack('<i', len(g)))
        for v in g: f.write(struct.pack('<3f', v.x, v.z, v.y))
bpy.ops.object.light_add(type='SUN', rotation=(math.radians(42), math.radians(-28), 0)); bpy.context.object.data.energy = 3
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.5, .6, .7, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
p = math.radians(42); d = mathutils.Vector((math.cos(p)*math.sqrt(.5), math.cos(p)*math.sqrt(.5), -math.sin(p)))
bpy.ops.object.camera_add(); c = bpy.context.object; sc.camera = c; c.data.type = 'ORTHO'; c.data.ortho_scale = WIDE; c.data.clip_end = 300
c.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); c.location = mathutils.Vector(LOOK) - d*80
sc.render.engine = 'CYCLES'; sc.cycles.samples = 3; sc.cycles.use_denoising = True; sc.render.resolution_x = 1280; sc.render.resolution_y = 720
sc.render.filepath = out+'/grey.png'; bpy.ops.render.render(write_still=True)
