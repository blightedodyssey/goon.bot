#!/usr/bin/env python3
"""Blender 5.x modular painted 3D Boss Tooth builder for Gutrot.
Exports a single Unity-ready BossTooth.fbx containing 6 named breakable sub-meshes:
  - Tooth_Body   (massive arched ribcage + twin bone legs with fanged claw feet)
  - Tooth_Heart  (glowing faceted golden-amber heart inside the ribcage)
  - Tooth_Shell  (cracked dark-slate boulder shell sprouted with purple shrooms & cream blooms)
  - Tooth_Skull  (enormous gaping cracked ivory skull with double rows of fangs)
  - Tooth_Tongue (segmented ribbed snake-neck tongue ending in a fanged mini-skull)
  - Tooth_Tail   (tangled dark-brown thorny bramble tail)
Also renders studio 2-view (quarter + 45/42 game cam) sheet: out_dir/boss_tooth_sheet.png
Usage: blender -b --python boss_tooth_build.py -- /path/to/out_dir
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


# ---- 1. Painted Textures ----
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


def paint_bone(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    m = 0.05 * np.sin(x * math.pi * 10.0 + 0.6 * np.sin(y * math.pi * 8.0)) + 0.03 * np.cos((x + y) * math.pi * 24.0)
    c = (np.abs(np.sin(x * math.pi * 12.0 + 0.8 * np.sin(y * math.pi * 14.0))) < 0.028).astype(np.float32) * 0.34
    r = np.clip(0.84 + m - c, 0.22, 0.96)
    g = np.clip(0.79 + m * 0.9 - c * 1.1, 0.18, 0.92)
    b = np.clip(0.67 + m * 0.8 - c * 1.2, 0.12, 0.80)
    return save_rgba_image("tex_boss_bone", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_slate(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    w1 = np.abs(np.sin(x * math.pi * 8.0 + 0.45 * np.sin(y * math.pi * 8.0)))
    w2 = np.abs(np.sin(y * math.pi * 7.0 - 0.50 * np.cos(x * math.pi * 7.0)))
    crack = ((w1 < 0.075) | (w2 < 0.075)).astype(np.float32)
    r = np.clip(0.30 - 0.20 * crack + 0.03 * np.sin(x * 90), 0.05, 0.48)
    g = np.clip(0.33 - 0.21 * crack + 0.03 * np.cos(y * 90), 0.06, 0.52)
    b = np.clip(0.38 - 0.22 * crack + 0.03 * np.sin((x + y) * 70), 0.08, 0.58)
    return save_rgba_image("tex_boss_slate", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_heart(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    facets = 0.12 * np.abs(np.sin(x * math.pi * 10.0) * np.cos(y * math.pi * 10.0))
    r = np.clip(1.0 - 0.05 * facets, 0.8, 1.0)
    g = np.clip(0.76 - 0.22 * facets, 0.4, 0.95)
    b = np.clip(0.14 - 0.10 * facets, 0.02, 0.35)
    return save_rgba_image("tex_boss_heart", np.stack([r, g, b, np.ones_like(r)], axis=-1))


def paint_bramble(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    bark = 0.08 * np.sin(x * math.pi * 38.0 + 0.5 * np.sin(y * math.pi * 10.0))
    r = np.clip(0.30 + bark, 0.12, 0.48)
    g = np.clip(0.22 + bark * 0.75, 0.08, 0.36)
    b = np.clip(0.11 + bark * 0.45, 0.04, 0.22)
    return save_rgba_image("tex_boss_bramble", np.stack([r, g, b, np.ones_like(r)], axis=-1))


tex_bone = paint_bone()
tex_slate = paint_slate()
tex_heart = paint_heart()
tex_bramble = paint_bramble()


def make_mat(name, img=None, rgba=(0.5, 0.5, 0.5, 1.0), rough=0.60, spec=0.25, bump=0.14,
             ao_dark=(0.18, 0.15, 0.12, 1.0), emit=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    if img is not None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
        ao.samples = 4
        ao.inputs["Distance"].default_value = 0.22
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.inputs["A"].default_value = ao_dark
        nt.links.new(ao.outputs["AO"], mix.inputs["Factor"])
        nt.links.new(tex.outputs["Color"], mix.inputs["B"])
        nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        if emit > 0:
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = emit
        if bump > 0:
            bn = nt.nodes.new("ShaderNodeBump")
            bn.inputs["Strength"].default_value = bump
            bn.inputs["Distance"].default_value = 0.012
            nt.links.new(tex.outputs["Color"], bn.inputs["Height"])
            nt.links.new(bn.outputs["Normal"], bsdf.inputs["Normal"])
    else:
        bsdf.inputs["Base Color"].default_value = rgba
        if emit > 0:
            bsdf.inputs["Emission Color"].default_value = rgba
            bsdf.inputs["Emission Strength"].default_value = emit
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


mat_bone = make_mat("Boss_Bone", tex_bone, rough=0.58, spec=0.28, bump=0.16, ao_dark=(0.30, 0.24, 0.17, 1.0))
mat_slate = make_mat("Boss_Slate", tex_slate, rough=0.80, spec=0.18, bump=0.28, ao_dark=(0.08, 0.10, 0.13, 1.0))
mat_heart = make_mat("Boss_Heart", tex_heart, rough=0.18, spec=0.75, bump=0.10, ao_dark=(0.85, 0.45, 0.05, 1.0), emit=4.5)
mat_bramble = make_mat("Boss_Bramble", tex_bramble, rough=0.82, spec=0.14, bump=0.22, ao_dark=(0.10, 0.07, 0.04, 1.0))
mat_shroom = make_mat("Boss_Shroom", rgba=(0.36, 0.13, 0.48, 1.0), rough=0.62, spec=0.20)
mat_bloom = make_mat("Boss_Bloom", rgba=(0.94, 0.90, 0.78, 1.0), rough=0.55, spec=0.20)
mat_dark = make_mat("Boss_Cavity", rgba=(0.03, 0.025, 0.025, 1.0), rough=0.90, spec=0.05)


def box_uv(bm, scale=0.6):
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


def add_cone(bm, base, tip, r_base, segs=7, mat_idx=0):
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


def finalize(name, bm, mats, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    box_uv(bm, scale=0.55)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for m in mats:
        obj.data.materials.append(m)
    for p in obj.data.polygons:
        p.use_smooth = smooth
    return obj


# ---- Part 1: Tooth_Body (Ribcage + Spine + Pelvis + 2 Bone Legs with Fanged Claw Feet) ----
def build_body():
    bm = bmesh.new()
    # Arched heavy spine from pelvis (x=-0.5, z=1.1) up to neck (x=0.65, z=2.15)
    spine = [
        (Vector((-0.65, 0.0, 1.35)), 0.16),
        (Vector((-0.45, 0.0, 1.75)), 0.18),
        (Vector((-0.10, 0.0, 2.05)), 0.20),
        (Vector((0.30,  0.0, 2.15)), 0.19),
        (Vector((0.62,  0.0, 2.05)), 0.17),
    ]
    add_tube(bm, spine, segs=12, mat_idx=0)

    # 8 massive curved rib pairs forming the open cage around the golden heart
    for i in range(8):
        t = i / 7.0
        rx_c = -0.52 + t * 0.92
        rz_top = 1.65 + 0.42 * math.sin(t * math.pi)
        rib_drop = 0.65 + 0.28 * math.sin(t * math.pi)
        rib_w = 0.46 + 0.22 * math.sin(t * math.pi)
        for sy in (-1.0, 1.0):
            pts = []
            for s in range(9):
                u = s / 8.0
                ang = u * math.pi * 0.92
                px = rx_c + 0.12 * math.sin(ang)
                py = sy * (0.12 + math.sin(ang) * rib_w)
                pz = rz_top - (1.0 - math.cos(ang)) * (rib_drop * 0.55)
                pts.append((Vector((px, py, pz)), 0.052 - 0.015 * u))
            add_tube(bm, pts, segs=8, mat_idx=0)

    # Pelvis block
    add_sphere(bm, Vector((-0.20, 0.0, 0.98)), (0.34, 0.44, 0.22), subdiv=2, mat_idx=0)

    # 2 sturdy bone legs + wide clawed feet rimmed with sharp fangs!
    for sy, lx_off in [(-1.0, -0.32), (1.0, 0.18)]:
        hip = Vector((lx_off, sy * 0.36, 0.92))
        knee = Vector((lx_off + 0.14, sy * 0.42, 0.54))
        ankle = Vector((lx_off + 0.04, sy * 0.40, 0.20))
        add_tube(bm, [(hip, 0.12), (knee, 0.10), (ankle, 0.095)], segs=10, mat_idx=0)
        add_sphere(bm, hip, (0.15, 0.14, 0.14), subdiv=2, mat_idx=0)
        add_sphere(bm, knee, (0.13, 0.13, 0.13), subdiv=2, mat_idx=0)
        # Wide flattened claw foot with toothed rim
        foot_c = Vector((lx_off + 0.12, sy * 0.40, 0.11))
        add_sphere(bm, foot_c, (0.28, 0.22, 0.10), subdiv=2, mat_idx=0)
        for k in range(10):
            ang = -1.2 + (k / 9.0) * 2.4
            fx = foot_c.x + math.cos(ang) * 0.26
            fy = foot_c.y + math.sin(ang) * 0.20
            add_cone(bm, Vector((fx, fy, 0.12)), Vector((fx + math.cos(ang) * 0.04, fy + math.sin(ang) * 0.03, 0.0)), 0.028, segs=6, mat_idx=0)

    return finalize("Tooth_Body", bm, [mat_bone])


# ---- Part 2: Tooth_Heart (Glowing Faceted Golden-Amber Heart inside Ribcage) ----
def build_heart():
    bm = bmesh.new()
    # Sculpted bi-lobed heart at (0.05, 0.0, 1.38)
    hc = Vector((0.05, 0.0, 1.38))
    add_sphere(bm, hc + Vector((0.06,  0.11, 0.10)), (0.18, 0.17, 0.18), subdiv=2, mat_idx=0)
    add_sphere(bm, hc + Vector((0.06, -0.11, 0.10)), (0.18, 0.17, 0.18), subdiv=2, mat_idx=0)
    add_cone(bm, hc + Vector((0.05, 0.0, 0.08)), hc + Vector((0.08, 0.0, -0.26)), 0.24, segs=10, mat_idx=0)
    return finalize("Tooth_Heart", bm, [mat_heart], smooth=False)  # faceted jewel look!


# ---- Part 3: Tooth_Shell (Cracked Slate Boulder Shell + Purple Shrooms & Cream Blooms) ----
def build_shell():
    bm = bmesh.new()
    sc = Vector((-0.24, 0.0, 2.28))
    # Heavy domed rocky carapace over the boss's back
    n_u, n_v = 28, 12
    grid = []
    for iv in range(n_v):
        t = iv / (n_v - 1)
        phi = t * math.pi * 0.56
        row = []
        for iu in range(n_u):
            ang = iu * math.pi * 2.0 / n_u
            wob = 1.0 + 0.05 * math.sin(ang * 7.0 + t * 5.0)
            px = sc.x + math.cos(ang) * math.sin(phi) * 1.18 * wob
            py = sc.y + math.sin(ang) * math.sin(phi) * 0.92 * wob
            pz = sc.z + math.cos(phi) * 0.88 * wob - 0.10 * (t ** 2)
            row.append(bm.verts.new((px, py, pz)))
        grid.append(row)
    for iv in range(n_v - 1):
        for iu in range(n_u):
            iu2 = (iu + 1) % n_u
            f = bm.faces.new((grid[iv][iu], grid[iv][iu2], grid[iv + 1][iu2], grid[iv + 1][iu]))
            f.material_index = 0

    # Scatter 12 purple spotted mushrooms & 12 cream flower clusters across the slate shell!
    rng = random.Random(303)
    for k in range(24):
        phi = rng.uniform(0.15, 1.35)
        ang = (k / 24.0) * math.pi * 2.0 + rng.uniform(-0.18, 0.18)
        px = sc.x + math.cos(ang) * math.sin(phi) * 1.16
        py = sc.y + math.sin(ang) * math.sin(phi) * 0.90
        pz = sc.z + math.cos(phi) * 0.86 - 0.08 * ((phi / 1.7) ** 2)
        p = Vector((px, py, pz))
        n_out = Vector((math.cos(ang) * math.sin(phi), math.sin(ang) * math.sin(phi), math.cos(phi))).normalized()
        if k % 2 == 0:
            # Purple mushroom
            add_tube(bm, [(p, 0.032), (p + n_out * 0.11, 0.024)], segs=6, mat_idx=2)
            q = n_out.to_track_quat("Z", "Y").to_euler()
            add_sphere(bm, p + n_out * 0.13, (0.095, 0.095, 0.055), rot=q, subdiv=2, mat_idx=1)
        else:
            # Cream blossom cluster
            for j in range(4):
                off = Vector((rng.uniform(-0.07, 0.07), rng.uniform(-0.07, 0.07), rng.uniform(-0.03, 0.06)))
                add_sphere(bm, p + n_out * 0.07 + off, (0.058, 0.058, 0.042), subdiv=1, mat_idx=2)

    obj = finalize("Tooth_Shell", bm, [mat_slate, mat_shroom, mat_bloom])
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.08
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)
    return obj


# ---- Part 4: Tooth_Skull (Enormous Gaping Cracked Ivory Skull with Double Fang Rows) ----
def build_skull():
    bm = bmesh.new()
    sk = Vector((0.88, 0.0, 2.02))
    # Massive cranium + brow ridge + upper jaw
    add_sphere(bm, sk, (0.56, 0.44, 0.44), rot=(0, 0.20, 0), subdiv=3, mat_idx=0)
    add_sphere(bm, sk + Vector((0.36, 0.0, -0.10)), (0.36, 0.34, 0.24), rot=(0, 0.28, 0), subdiv=2, mat_idx=0)
    # Dark hollow eye sockets & nasal cavity (mat 1 = Boss_Cavity)
    for sy in (-1.0, 1.0):
        add_sphere(bm, sk + Vector((0.34, sy * 0.22, 0.10)), (0.14, 0.13, 0.13), subdiv=2, mat_idx=1)
    add_sphere(bm, sk + Vector((0.58, 0.0, -0.02)), (0.11, 0.09, 0.11), subdiv=2, mat_idx=1)
    # Wide gaping lower jaw
    jaw = sk + Vector((0.18, 0.0, -0.58))
    add_sphere(bm, jaw, (0.44, 0.34, 0.16), rot=(0, 0.65, 0), subdiv=2, mat_idx=0)
    # Dark throat cavity inside mouth
    add_sphere(bm, sk + Vector((0.20, 0.0, -0.28)), (0.30, 0.25, 0.26), subdiv=2, mat_idx=1)
    # Double row of huge curved bone fangs (upper & lower)
    for k in range(11):
        ang = -1.15 + (k / 10.0) * 2.30
        ux = sk.x + 0.30 + math.cos(ang) * 0.38
        uy = math.sin(ang) * 0.31
        uz = sk.z - 0.24
        flen = 0.22 if k in (2, 5, 8) else 0.15
        add_cone(bm, Vector((ux, uy, uz)), Vector((ux + 0.03, uy, uz - flen)), 0.042, segs=7, mat_idx=0)
        lx = jaw.x + 0.12 + math.cos(ang) * 0.34
        ly = math.sin(ang) * 0.28
        lz = jaw.z - 0.04
        add_cone(bm, Vector((lx, ly, lz)), Vector((lx + 0.05, ly, lz + flen * 0.9)), 0.038, segs=7, mat_idx=0)

    return finalize("Tooth_Skull", bm, [mat_bone, mat_dark])


# ---- Part 5: Tooth_Tongue (Segmented Ribbed Snake-Neck Tongue with Fanged Mini-Skull) ----
def build_tongue():
    bm = bmesh.new()
    # Sinuous segmented bone tube swooping down from throat and curling forward-up!
    pts = [
        (Vector((0.62, 0.0, 1.56)), 0.14),
        (Vector((0.72, 0.0, 1.24)), 0.14),
        (Vector((0.96, 0.0, 0.96)), 0.13),
        (Vector((1.30, 0.0, 0.86)), 0.12),
        (Vector((1.62, 0.0, 0.92)), 0.11),
        (Vector((1.88, 0.0, 1.06)), 0.11),
    ]
    # Add ringed segmentation by interpolating bulges along the curve
    seg_pts = []
    for i in range(len(pts) - 1):
        p0, r0 = pts[i]
        p1, r1 = pts[i + 1]
        for s in range(4):
            t = s / 4.0
            p = p0.lerp(p1, t)
            r = (r0 + (r1 - r0) * t) * (1.08 if s % 2 == 0 else 0.92)
            seg_pts.append((p, r))
    seg_pts.append(pts[-1])
    add_tube(bm, seg_pts, segs=12, mat_idx=0)

    # Snapping fanged mini-skull at the tongue tip!
    tip = Vector((2.04, 0.0, 1.12))
    add_sphere(bm, tip, (0.24, 0.17, 0.16), rot=(0, -0.25, 0), subdiv=2, mat_idx=0)
    add_sphere(bm, tip + Vector((0.06, 0.0, -0.18)), (0.20, 0.14, 0.08), rot=(0, 0.35, 0), subdiv=2, mat_idx=0)
    for sy in (-1.0, 1.0):
        add_sphere(bm, tip + Vector((0.08, sy * 0.12, 0.05)), (0.055, 0.045, 0.045), subdiv=2, mat_idx=1)
    for k in range(5):
        ang = -0.9 + (k / 4.0) * 1.8
        fx = tip.x + 0.12 + math.cos(ang) * 0.12
        fy = math.sin(ang) * 0.12
        add_cone(bm, Vector((fx, fy, tip.z - 0.08)), Vector((fx + 0.02, fy, tip.z - 0.18)), 0.020, segs=6, mat_idx=0)
        add_cone(bm, Vector((fx, fy, tip.z - 0.18)), Vector((fx + 0.02, fy, tip.z - 0.09)), 0.018, segs=6, mat_idx=0)

    return finalize("Tooth_Tongue", bm, [mat_bone, mat_dark])


# ---- Part 6: Tooth_Tail (Tangled Dark-Brown Thorny Bramble Tail) ----
def build_tail():
    bm = bmesh.new()
    rng = random.Random(505)
    # 7 intertwined twisted thorny bramble vines cascading down from the rear shell (-1.15, 0, 2.05 -> -1.25, 0, 0.20)
    for v_i in range(7):
        phase = v_i * math.pi * 2.0 / 7.0
        pts = []
        for s in range(14):
            t = s / 13.0
            rad_twist = (0.24 * (1.0 - 0.65 * t)) + 0.03
            px = -1.16 - 0.08 * math.sin(t * math.pi) + math.cos(t * 7.5 + phase) * rad_twist
            py = math.sin(t * 7.5 + phase) * rad_twist
            pz = 2.08 - t * 1.85
            pts.append((Vector((px, py, pz)), 0.042 * (1.0 - 0.55 * t) + 0.010))
        add_tube(bm, pts, segs=6, mat_idx=0)
        # Sharp thorns jutting out along each vine
        for s in range(2, 13, 2):
            p, r = pts[s]
            out_dir = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-0.5, 0.5))).normalized()
            add_cone(bm, p, p + out_dir * rng.uniform(0.11, 0.18), 0.024, segs=5, mat_idx=0)

    return finalize("Tooth_Tail", bm, [mat_bramble])


parts = [
    build_body(),
    build_heart(),
    build_shell(),
    build_skull(),
    build_tongue(),
    build_tail(),
]

bpy.ops.file.pack_all()

# ---- 2. Export modular BossTooth.fbx (all 6 named sub-meshes!) ----
bpy.ops.object.select_all(action="SELECT")
fpath = os.path.join(OUT, "BossTooth.fbx")
bpy.ops.export_scene.fbx(
    filepath=fpath,
    use_selection=True,
    object_types={"MESH"},
    apply_scale_options="FBX_SCALE_ALL",
    path_mode="COPY",
    embed_textures=True,
)
print("EXPORTED:", fpath, os.path.getsize(fpath), "bytes")

# ---- 3. Studio Render (3/4 hero angle + 45/42 ortho game camera) ----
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
S.cycles.samples = 24
S.cycles.use_denoising = True
S.render.resolution_x = 640
S.render.resolution_y = 640
S.view_settings.view_transform = "AgX"
S.world = bpy.data.worlds.new("Studio")
S.world.use_nodes = True
S.world.node_tree.nodes["Background"].inputs[0].default_value = (0.14, 0.13, 0.18, 1.0)
S.world.node_tree.nodes["Background"].inputs[1].default_value = 0.70

for lname, loc, energy, size in [
    ("Key",  (4.0, -5.5, 5.2), 1400, 2.8),
    ("Fill", (-4.5, -3.5, 3.0), 550, 3.2),
    ("Rim",  (0.5,  5.0, 4.5), 850, 2.2),
]:
    ld = bpy.data.lights.new(lname, "AREA")
    ld.energy = energy
    ld.size = size
    lo = bpy.data.objects.new(lname, ld)
    S.collection.objects.link(lo)
    lo.location = loc
    lo.rotation_euler = (Vector((0.2, 0, 1.45)) - lo.location).to_track_quat("-Z", "Y").to_euler()

cam_d = bpy.data.cameras.new("Cam")
cam_d.type = "ORTHO"
cam_d.ortho_scale = 4.3
cam_o = bpy.data.objects.new("Cam", cam_d)
S.collection.objects.link(cam_o)
S.camera = cam_o

for vname, loc in [("quarter", (1.6, -6.5, 2.2)), ("game", (4.5, -4.5, 5.8))]:
    cam_o.location = loc
    cam_o.rotation_euler = (Vector((0.25, 0.0, 1.45)) - cam_o.location).to_track_quat("-Z", "Y").to_euler()
    S.render.filepath = os.path.join(OUT, f"boss_tooth_{vname}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED:", vname)
