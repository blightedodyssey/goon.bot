#!/usr/bin/env python3
"""Blender 5.x painted 3D Tooth enemy builder for Gutrot.
Outputs:
  out_dir/FoeHinge.fbx   (spiral rib-serpent with nested jaws)
  out_dir/FoeNurse.fbx   (purple spotted mushroom caretaker cradling baby shrooms)
  out_dir/FoeRoller.fbx  (cracked slate-stone tardigrade with crevice eyes)
  out_dir/foes_sheet.png (studio 3-foe render sheet)
Usage: blender -b --python foes_build.py -- /path/to/out_dir
"""
import bpy
import bmesh
import math
import mathutils
import numpy as np
import os
import random
import sys
from mathutils import Vector, Euler, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["/content/out"]
OUT = argv[0]
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


# ---- 1. Hand-Painted Stylized Textures ----
def save_rgba_image(name, arr_rgba):
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name, width=w, height=h, alpha=True)
    img.pixels.foreach_set(np.clip(arr_rgba, 0.0, 1.0).astype(np.float32).ravel())
    fpath = os.path.join(OUT, f"{name}.png")
    img.filepath_raw = fpath
    img.file_format = "PNG"
    img.save()
    img.pack()
    return img


def paint_bone_tex(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    mottle = 0.05 * np.sin(x * math.pi * 10.0 + 0.6 * np.sin(y * math.pi * 8.0)) + 0.03 * np.cos((x + y) * math.pi * 24.0)
    c1 = np.abs(np.sin(x * math.pi * 12.0 + 0.8 * np.sin(y * math.pi * 14.0)))
    cracks = (c1 < 0.025).astype(np.float32) * 0.30
    r = np.clip(0.84 + mottle - cracks, 0.25, 0.96)
    g = np.clip(0.80 + mottle * 0.9 - cracks * 1.1, 0.20, 0.93)
    b = np.clip(0.68 + mottle * 0.8 - cracks * 1.2, 0.14, 0.82)
    return save_rgba_image("tex_foe_bone", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_shroom_cap_tex(size=512):
    """Deep royal-purple mushroom cap with painterly mottling."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    mottle = 0.06 * np.sin(x * math.pi * 14.0 + 0.7 * np.cos(y * math.pi * 12.0)) + 0.04 * np.sin(y * math.pi * 22.0)
    rim = 0.10 * np.clip((y - 0.7) / 0.3, 0.0, 1.0)
    r = np.clip(0.32 + mottle - rim, 0.10, 0.55)
    g = np.clip(0.11 + mottle * 0.4 - rim * 0.5, 0.03, 0.25)
    b = np.clip(0.46 + mottle * 1.1 - rim * 0.8, 0.16, 0.68)
    return save_rgba_image("tex_shroom_cap", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_wood_stalk_tex(size=512):
    """Warm fibrous tan-wood mushroom stalk with vertical bark/root grain."""
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    grain = 0.07 * np.sin(u * math.pi * 56.0 + 0.5 * np.sin(v * math.pi * 8.0)) + 0.03 * np.sin(u * math.pi * 120.0)
    r = np.clip(0.72 + grain, 0.35, 0.88)
    g = np.clip(0.57 + grain * 0.85, 0.26, 0.74)
    b = np.clip(0.41 + grain * 0.65, 0.18, 0.58)
    return save_rgba_image("tex_wood_stalk", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_slate_tex(size=512):
    """Cracked blue-grey slate boulder plates with dark fracture crevices."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Voronoi-like cracked rock grid using intersecting distorted sine waves
    w1 = np.abs(np.sin(x * math.pi * 7.0 + 0.45 * np.sin(y * math.pi * 8.0)))
    w2 = np.abs(np.sin(y * math.pi * 6.0 - 0.50 * np.cos(x * math.pi * 7.0)))
    w3 = np.abs(np.sin((x + y) * math.pi * 5.0 + 0.35 * np.sin((x - y) * math.pi * 9.0)))
    crack = ((w1 < 0.07) | (w2 < 0.07) | (w3 < 0.055)).astype(np.float32)
    speck = 0.04 * np.sin(x * math.pi * 45.0) * np.cos(y * math.pi * 45.0)
    r = np.clip(0.36 + speck - 0.24 * crack, 0.07, 0.56)
    g = np.clip(0.39 + speck - 0.25 * crack, 0.08, 0.60)
    b = np.clip(0.44 + speck - 0.26 * crack, 0.10, 0.66)
    return save_rgba_image("tex_slate", np.stack([r, g, b, np.ones_like(r)], axis=-1))


tex_bone = paint_bone_tex()
tex_cap = paint_shroom_cap_tex()
tex_stalk = paint_wood_stalk_tex()
tex_slate = paint_slate_tex()


def make_ao_tex_mat(name, img, rough=0.60, spec=0.26, bump=0.14, ao_dark=(0.18, 0.15, 0.14, 1.0)):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.14
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = ao_dark
    nt.links.new(ao.outputs["AO"], mix.inputs["Factor"])
    nt.links.new(tex.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    if bump > 0:
        bn = nt.nodes.new("ShaderNodeBump")
        bn.inputs["Strength"].default_value = bump
        bn.inputs["Distance"].default_value = 0.008
        nt.links.new(tex.outputs["Color"], bn.inputs["Height"])
        nt.links.new(bn.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def make_simple_mat(name, rgba, rough=0.25, spec=0.65):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = rgba
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


mat_bone = make_ao_tex_mat("Foe_Bone", tex_bone, rough=0.58, spec=0.28, bump=0.14, ao_dark=(0.32, 0.27, 0.20, 1.0))
mat_cap = make_ao_tex_mat("Foe_ShroomCap", tex_cap, rough=0.68, spec=0.18, bump=0.12, ao_dark=(0.12, 0.04, 0.18, 1.0))
mat_spot = make_simple_mat("Foe_ShroomSpot", (0.91, 0.85, 0.72, 1.0), rough=0.65, spec=0.15)
mat_stalk = make_ao_tex_mat("Foe_Stalk", tex_stalk, rough=0.75, spec=0.15, bump=0.16, ao_dark=(0.30, 0.22, 0.15, 1.0))
mat_slate = make_ao_tex_mat("Foe_Slate", tex_slate, rough=0.78, spec=0.20, bump=0.26, ao_dark=(0.12, 0.14, 0.17, 1.0))
mat_eye = make_simple_mat("Foe_ObsidianEye", (0.02, 0.025, 0.05, 1.0), rough=0.08, spec=0.95)


def box_uv(bm, scale=1.0):
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = loop.vert.co * scale
            if az >= ax and az >= ay:
                loop[uv].uv = (co.x, co.y)
            elif ax >= ay:
                loop[uv].uv = (co.y, co.z)
            else:
                loop[uv].uv = (co.x, co.z)


def add_tube(bm, pts_r, segs=12, mat_idx=0, cap=True):
    rings = []
    n = len(pts_r)
    for i, (p, r) in enumerate(pts_r):
        p_prev = pts_r[max(0, i - 1)][0]
        p_next = pts_r[min(n - 1, i + 1)][0]
        tang = (p_next - p_prev).normalized()
        up = Vector((0, 0, 1)) if abs(tang.z) < 0.92 else Vector((1, 0, 0))
        side = tang.cross(up).normalized()
        ortho = side.cross(tang).normalized()
        ring = []
        for k in range(segs):
            a = k * math.pi * 2.0 / segs
            ring.append(bm.verts.new(p + side * (math.cos(a) * r) + ortho * (math.sin(a) * r)))
        rings.append(ring)
    for i in range(n - 1):
        for k in range(segs):
            k2 = (k + 1) % segs
            f = bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
            f.material_index = mat_idx
    if cap:
        bm.faces.new(list(reversed(rings[0]))).material_index = mat_idx
        bm.faces.new(rings[-1]).material_index = mat_idx


def add_sphere(bm, loc, scale_xyz, rot=(0, 0, 0), subdiv=2, mat_idx=0):
    m = Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*scale_xyz, 1.0))
    res = bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0, matrix=m)
    for v in res["verts"]:
        for f in v.link_faces:
            f.material_index = mat_idx


def add_cone(bm, base, tip, r_base, segs=8, mat_idx=0):
    d = tip - base
    L = d.length
    if L < 1e-5:
        return
    dn = d / L
    up = Vector((0, 0, 1)) if abs(dn.z) < 0.9 else Vector((1, 0, 0))
    s1 = dn.cross(up).normalized()
    s2 = s1.cross(dn).normalized()
    ring = [bm.verts.new(base + (s1 * math.cos(k * 2 * math.pi / segs) + s2 * math.sin(k * 2 * math.pi / segs)) * r_base) for k in range(segs)]
    vt = bm.verts.new(tip)
    for k in range(segs):
        k2 = (k + 1) % segs
        f = bm.faces.new((ring[k], ring[k2], vt))
        f.material_index = mat_idx
    bm.faces.new(list(reversed(ring))).material_index = mat_idx


def finalize(name, bm, mats):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    box_uv(bm, scale=0.8)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for m in mats:
        obj.data.materials.append(m)
    for p in obj.data.polygons:
        p.use_smooth = True
    return obj


# ---- 2. FoeHinge (Spiral Rib-Serpent with Nested Jaws matching foe_hinge_idle0.png) ----
def build_foe_hinge():
    bm = bmesh.new()
    # Logarithmic spiral spine in XZ plane (center at (-0.12, 0, 0.72), ~2.25 turns)
    spine_pts = []
    n_steps = 58
    for i in range(n_steps):
        t = i / (n_steps - 1)  # 0 = inner tail tip, 1 = neck behind skull
        theta = t * (math.pi * 4.25) - 0.65
        rad = 0.04 + 0.56 * (t ** 1.12)
        px = -0.14 + math.cos(theta) * rad
        pz = 0.68 + math.sin(theta) * rad
        py = 0.03 * math.sin(theta * 2.0) * (1.0 - t)
        r_spine = 0.012 + 0.052 * (t ** 0.9)
        spine_pts.append((Vector((px, py, pz)), r_spine))

    # Central coiled vertebra spine
    add_tube(bm, spine_pts, segs=10, mat_idx=0)

    # 44 sculpted rib hoops wrapping around the spiral spine!
    for i in range(4, n_steps - 1):
        p, r_sp = spine_pts[i]
        p_prev, _ = spine_pts[i - 1]
        p_next, _ = spine_pts[min(n_steps - 1, i + 1)]
        tang = (p_next - p_prev).normalized()
        side_y = Vector((0, 1, 0))
        rad_out = side_y.cross(tang).normalized()
        rib_rad = r_sp * 2.45
        rib_thick = max(0.007, r_sp * 0.28)
        # Sculpt C-shaped rib hoop around spine
        hoop = []
        for s in range(11):
            ang = -math.pi * 0.88 + (s / 10.0) * (math.pi * 1.76)
            pt = p + rad_out * (math.cos(ang) * rib_rad * 0.88) + side_y * (math.sin(ang) * rib_rad)
            hoop.append((pt, rib_thick * (0.7 + 0.3 * math.cos(ang * 0.5))))
        add_tube(bm, hoop, segs=6, mat_idx=0, cap=True)

    # Ferocious reptilian skull at the outer end of the spiral (mat 0 = bone, mat 1 = obsidian eyes)
    neck_p = spine_pts[-1][0]
    skull_c = neck_p + Vector((0.18, 0.0, -0.04))
    # Upper cranium + snout
    add_sphere(bm, skull_c, (0.24, 0.14, 0.13), rot=(0, 0.42, 0), subdiv=2, mat_idx=0)
    add_sphere(bm, skull_c + Vector((0.17, 0.0, -0.08)), (0.16, 0.09, 0.075), rot=(0, 0.52, 0), subdiv=2, mat_idx=0)
    # Dark glossy eye sockets on both sides
    for sy in (-1.0, 1.0):
        add_sphere(bm, skull_c + Vector((0.06, sy * 0.115, 0.02)), (0.048, 0.032, 0.036), subdiv=2, mat_idx=1)
    # Lower gaping jaw
    jaw_c = skull_c + Vector((0.04, 0.0, -0.22))
    add_sphere(bm, jaw_c, (0.20, 0.11, 0.055), rot=(0, 0.95, 0), subdiv=2, mat_idx=0)
    # Nested inner jaws (signature detail from foe_hinge_idle0.png!)
    add_sphere(bm, skull_c + Vector((0.12, 0.0, -0.15)), (0.11, 0.065, 0.045), rot=(0, 0.65, 0), subdiv=2, mat_idx=0)
    add_sphere(bm, skull_c + Vector((0.09, 0.0, -0.21)), (0.085, 0.050, 0.032), rot=(0, 0.85, 0), subdiv=2, mat_idx=0)
    # Upper & lower rows of sharp fangs
    for k in range(6):
        fx = skull_c.x + 0.06 + k * 0.042
        for sy in (-1.0, 1.0):
            base_u = Vector((fx, sy * (0.078 - k * 0.008), skull_c.z - 0.06 - k * 0.018))
            add_cone(bm, base_u, base_u + Vector((0.01, 0, -0.055)), 0.014, segs=6, mat_idx=0)
            base_l = Vector((fx - 0.04, sy * (0.068 - k * 0.007), jaw_c.z - 0.02 - k * 0.018))
            add_cone(bm, base_l, base_l + Vector((0.02, 0, 0.048)), 0.012, segs=6, mat_idx=0)

    return finalize("FoeHinge", bm, [mat_bone, mat_eye])


# ---- 3. FoeNurse (Violet Spotted Mushroom Caretaker matching foe_nurse_idle0.png) ----
def build_foe_nurse():
    bm = bmesh.new()
    # Curved woody stalk rising from root base (z=0.35) to tilted cap underside (z=0.92)
    stalk_pts = [
        (Vector((-0.05, 0.0, 0.34)), 0.105),
        (Vector((-0.07, 0.0, 0.50)), 0.078),
        (Vector((-0.08, 0.0, 0.68)), 0.068),
        (Vector((-0.02, 0.0, 0.84)), 0.075),
        (Vector((0.06,  0.0, 0.90)), 0.085),
    ]
    add_tube(bm, stalk_pts, segs=16, mat_idx=2)

    # Shy hooded head tucked right under cap (mat 2 = stalk, mat 3 = dark eyes)
    head_c = Vector((0.12, 0.0, 0.82))
    add_sphere(bm, head_c, (0.14, 0.12, 0.095), rot=(0, 0.25, 0), subdiv=2, mat_idx=2)
    for sy in (-1.0, 1.0):
        add_sphere(bm, head_c + Vector((0.10, sy * 0.058, -0.015)), (0.032, 0.035, 0.026), subdiv=2, mat_idx=3)

    # Giant tilted royal-purple spotted mushroom cap (mat 0 = cap, mat 1 = cream spots)
    cap_c = Vector((0.04, 0.0, 1.04))
    cap_rot = Euler((0.0, 0.34, 0.0)).to_matrix()
    n_u, n_v = 28, 12
    grid = []
    for iv in range(n_v):
        t = iv / (n_v - 1)  # 0 = top dome apex, 0.72 = wide rim, 1.0 = tucked underside gills
        if t < 0.75:
            u_t = t / 0.75
            r = 0.56 * math.sin(u_t * math.pi * 0.52)
            z_l = 0.36 * math.cos(u_t * math.pi * 0.52)
        else:
            u_t = (t - 0.75) / 0.25
            r = 0.56 * (1.0 - 0.78 * u_t)
            z_l = -0.05 * math.sin(u_t * math.pi)
        row = []
        for iu in range(n_u):
            ang = iu * math.pi * 2.0 / n_u
            wob = 1.0 + 0.04 * math.sin(ang * 5.0)
            p_local = Vector((math.cos(ang) * r * wob, math.sin(ang) * r * wob, z_l))
            row.append(bm.verts.new(cap_c + cap_rot @ p_local))
        grid.append(row)
    for iv in range(n_v - 1):
        for iu in range(n_u):
            iu2 = (iu + 1) % n_u
            f = bm.faces.new((grid[iv][iu], grid[iv][iu2], grid[iv + 1][iu2], grid[iv + 1][iu]))
            f.material_index = 0

    # 22 cream-ivory raised mushroom spots scattered across cap dome
    rng = random.Random(77)
    for k in range(22):
        phi = rng.uniform(0.15, 1.25)
        theta = (k / 22.0) * math.pi * 2.0 + rng.uniform(-0.2, 0.2)
        r_s = 0.54 * math.sin(phi)
        z_s = 0.35 * math.cos(phi)
        p_local = Vector((math.cos(theta) * r_s, math.sin(theta) * r_s, z_s))
        n_local = Vector((math.cos(theta) * math.sin(phi), math.sin(theta) * math.sin(phi), math.cos(phi))).normalized()
        spot_r = rng.uniform(0.032, 0.082)
        q = (cap_rot @ n_local).to_track_quat("Z", "Y").to_euler()
        add_sphere(bm, cap_c + cap_rot @ p_local, (spot_r, spot_r, spot_r * 0.35), rot=q, subdiv=2, mat_idx=1)

    # 4 gnarled root legs + 2 baby purple mushrooms cradled at front root tips!
    legs = [
        [(-0.06, -0.05, 0.36), (-0.26, -0.14, 0.26), (-0.34, -0.18, 0.08), (-0.36, -0.20, 0.01)],
        [(-0.06,  0.05, 0.36), (-0.18,  0.16, 0.24), (-0.22,  0.22, 0.08), (-0.22,  0.24, 0.01)],
        [(-0.02, -0.05, 0.36), (0.14,  -0.14, 0.24), (0.20,  -0.18, 0.09), (0.24,  -0.20, 0.03)],
        [(-0.02,  0.05, 0.36), (0.18,   0.14, 0.26), (0.28,   0.18, 0.14), (0.26,   0.20, 0.10)],
    ]
    for pts in legs:
        pr = [(Vector(p), 0.038 - i * 0.007) for i, p in enumerate(pts)]
        add_tube(bm, pr, segs=8, mat_idx=2)

    # 2 baby purple mushrooms cradled by roots
    for bx, by, bz in [(-0.22, 0.24, 0.10), (0.26, 0.20, 0.14)]:
        add_sphere(bm, Vector((bx, by, bz)), (0.075, 0.075, 0.052), subdiv=2, mat_idx=0)
        for sa in (0.0, 1.8, 3.6, 5.1):
            add_sphere(bm, Vector((bx + math.cos(sa) * 0.05, by + math.sin(sa) * 0.05, bz + 0.025)), (0.016, 0.016, 0.010), subdiv=1, mat_idx=1)

    return finalize("FoeNurse", bm, [mat_cap, mat_spot, mat_stalk, mat_eye])


# ---- 4. FoeRoller (Cracked Slate-Stone Tardigrade with Crevice Eyes matching foe_roller_idle0.png) ----
def build_foe_roller():
    bm = bmesh.new()
    # 3 heavy overlapping cracked basalt-slate armor segments (rear, tall mid-dome, tapered snout)
    segs = [
        (Vector((-0.34, 0.0, 0.44)), (0.34, 0.36, 0.34), (0.0, -0.15, 0.0)),
        (Vector((-0.02, 0.0, 0.58)), (0.42, 0.46, 0.44), (0.0,  0.05, 0.0)),
        (Vector((0.36,  0.0, 0.44)), (0.38, 0.38, 0.34), (0.0,  0.22, 0.0)),
        (Vector((0.62,  0.0, 0.32)), (0.22, 0.22, 0.18), (0.0,  0.32, 0.0)),
    ]
    for loc, sc, rot in segs:
        m = Matrix.Translation(loc) @ Euler(rot).to_matrix().to_4x4() @ Matrix.Diagonal((*sc, 1.0))
        res = bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0, matrix=m)
        # Faceted rocky stone displacement
        for v in res["verts"]:
            p = v.co
            rock = 0.025 * math.sin(p.x * 13.0) * math.cos(p.y * 11.0) + 0.018 * math.sin(p.z * 15.0)
            v.co += (p - loc).normalized() * rock
            for f in v.link_faces:
                f.material_index = 0

    # 6 stubby segmented rock legs (3 pairs) planted firmly on z = 0
    for lx in (-0.42, -0.06, 0.28):
        for sy in (-1.0, 1.0):
            add_sphere(bm, Vector((lx, sy * 0.34, 0.24)), (0.12, 0.11, 0.14), subdiv=2, mat_idx=0)
            add_sphere(bm, Vector((lx + 0.02, sy * 0.37, 0.10)), (0.13, 0.12, 0.10), subdiv=2, mat_idx=0)

    # Gleaming dark obsidian eyes peeking from armor plate crevices!
    eyes = [
        (0.22,  0.34, 0.56), (0.28,  0.37, 0.48), (0.48,  0.27, 0.42), (0.54,  0.22, 0.36),
        (0.22, -0.34, 0.56), (0.28, -0.37, 0.48), (0.48, -0.27, 0.42), (0.54, -0.22, 0.36),
    ]
    for ex, ey, ez in eyes:
        add_sphere(bm, Vector((ex, ey, ez)), (0.042, 0.036, 0.028), subdiv=2, mat_idx=1)

    return finalize("FoeRoller", bm, [mat_slate, mat_eye])


f_hinge = build_foe_hinge()
f_nurse = build_foe_nurse()
f_roller = build_foe_roller()

bpy.ops.file.pack_all()

# ---- 5. Export each foe at origin (0,0,0) as Unity-ready FBX ----
for obj in (f_hinge, f_nurse, f_roller):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    fpath = os.path.join(OUT, f"{obj.name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fpath,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        path_mode="COPY",
        embed_textures=True,
    )
    print("EXPORTED:", fpath, os.path.getsize(fpath), "bytes")

# ---- 6. Studio 3-Foe Contact Sheet Render ----
f_hinge.location  = (-1.55, 0.0, 0.0)
f_nurse.location  = ( 0.00, 0.0, 0.0)
f_roller.location = ( 1.50, 0.0, 0.0)
f_hinge.rotation_euler  = (0.0, 0.0, -0.35)
f_nurse.rotation_euler  = (0.0, 0.0, -0.30)
f_roller.rotation_euler = (0.0, 0.0, -0.45)

S = bpy.context.scene
S.render.engine = "CYCLES"
prefs = bpy.context.preferences.addons["cycles"].preferences
for dev_type in ("OPTIX", "CUDA", "NONE"):
    try:
        prefs.compute_device_type = dev_type
        prefs.get_devices()
        gpu_devs = [d for d in prefs.devices if d.type == dev_type]
        if gpu_devs:
            for d in prefs.devices:
                d.use = d.type == dev_type
            S.cycles.device = "GPU"
            break
    except Exception:
        pass
S.cycles.samples = 48
S.cycles.use_denoising = True
S.render.resolution_x = 1440
S.render.resolution_y = 640
S.view_settings.view_transform = "AgX"
S.world = bpy.data.worlds.new("Studio")
S.world.use_nodes = True
S.world.node_tree.nodes["Background"].inputs[0].default_value = (0.14, 0.13, 0.18, 1.0)
S.world.node_tree.nodes["Background"].inputs[1].default_value = 0.72

for lname, loc, energy, size in [
    ("Key",  (2.5, -4.5, 3.8), 650, 2.2),
    ("Fill", (-3.5, -3.0, 2.0), 260, 2.8),
    ("Rim",  (0.0,  3.5, 3.0), 420, 1.8),
]:
    ld = bpy.data.lights.new(lname, "AREA")
    ld.energy = energy
    ld.size = size
    lo = bpy.data.objects.new(lname, ld)
    S.collection.objects.link(lo)
    lo.location = loc
    lo.rotation_euler = (Vector((0, 0, 0.65)) - lo.location).to_track_quat("-Z", "Y").to_euler()

cam_d = bpy.data.cameras.new("Cam")
cam_d.type = "ORTHO"
cam_d.ortho_scale = 4.6
cam_o = bpy.data.objects.new("Cam", cam_d)
S.collection.objects.link(cam_o)
S.camera = cam_o
cam_o.location = (0.0, -5.5, 2.2)
cam_o.rotation_euler = (Vector((0.0, 0.0, 0.62)) - cam_o.location).to_track_quat("-Z", "Y").to_euler()
S.render.filepath = os.path.join(OUT, "foes_sheet.png")
bpy.ops.render.render(write_still=True)
print("RENDERED:", S.render.filepath)
