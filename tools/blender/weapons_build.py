#!/usr/bin/env python3
"""Blender 5.x painted 3D weapon builder for Gutrot Gate 1 weapons.
Outputs:
  out_dir/ArmBell.fbx  (bone bell flail, pivot at handle grip, extends along +X)
  out_dir/ArmJaw.fbx   (toothed jawbone cleaver, pivot at handle grip, extends along +X)
  out_dir/ArmRib.fbx   (curved bone sickle/hook, pivot at handle grip, extends along +X)
  out_dir/weapons_sheet.png (studio 3-weapon render sheet)
Usage: blender -b --python weapons_build.py -- /path/to/out_dir
"""
import bpy
import bmesh
import math
import mathutils
import numpy as np
import os
import sys
from mathutils import Vector, Euler, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["/content/out"]
OUT = argv[0]
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)


# ---- 1. Hand-Painted Cracked Ivory Bone & Enamel Textures ----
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


def paint_bone_texture(size=512):
    """Painted weathered ivory bone with warm sepia mottling and fine dark hairline cracks."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Multi-octave organic bone mottling
    mottle = (
        0.05 * np.sin(x * math.pi * 10.0 + 0.6 * np.sin(y * math.pi * 8.0))
        + 0.035 * np.sin(y * math.pi * 18.0 - 0.8 * np.cos(x * math.pi * 14.0))
        + 0.025 * np.cos((x + y) * math.pi * 28.0)
    )
    # Fine branching dark hairline cracks
    c1 = np.abs(np.sin(x * math.pi * 12.0 + 0.9 * np.sin(y * math.pi * 16.0)))
    c2 = np.abs(np.sin(y * math.pi * 9.0 - 0.7 * np.cos(x * math.pi * 14.0)))
    cracks = ((c1 < 0.028) | (c2 < 0.022)).astype(np.float32) * 0.32
    # Warm parchment ivory base
    r = np.clip(0.84 + mottle - cracks * 0.95, 0.25, 0.96)
    g = np.clip(0.79 + mottle * 0.92 - cracks * 1.05, 0.20, 0.92)
    b = np.clip(0.68 + mottle * 0.80 - cracks * 1.15, 0.14, 0.82)
    a = np.ones_like(r)
    return save_rgba_image("tex_bone", np.stack([r, g, b, a], axis=-1))


def paint_tooth_texture(size=512):
    """Painted ivory fang enamel: darker warm root fading to bright polished bone tip."""
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    striations = 0.03 * np.sin(u * math.pi * 40.0)
    root_dark = 0.22 * np.exp(-((v / 0.32) ** 2))
    r = np.clip(0.90 + striations - root_dark, 0.35, 0.98)
    g = np.clip(0.85 + striations - root_dark * 1.15, 0.28, 0.95)
    b = np.clip(0.74 + striations - root_dark * 1.35, 0.18, 0.86)
    a = np.ones_like(r)
    return save_rgba_image("tex_tooth", np.stack([r, g, b, a], axis=-1))


tex_bone = paint_bone_texture()
tex_tooth = paint_tooth_texture()


def make_bone_mat(name, img, rough=0.58, spec=0.28, bump_strength=0.14, ao_dark=(0.38, 0.31, 0.23, 1.0)):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.09
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = ao_dark
    nt.links.new(ao.outputs["AO"], mix.inputs["Factor"])
    nt.links.new(tex.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_strength
    bump.inputs["Distance"].default_value = 0.006
    nt.links.new(tex.outputs["Color"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


mat_bone = make_bone_mat("Weapon_Bone", tex_bone, rough=0.60, spec=0.26, bump_strength=0.16)
mat_tooth = make_bone_mat("Weapon_Tooth", tex_tooth, rough=0.38, spec=0.42, bump_strength=0.08, ao_dark=(0.42, 0.34, 0.24, 1.0))


def add_lathe_x(bm, profile_xr, segs=20, x_offset=0.0, cap_start=True, cap_end=True, uv_layer=None):
    """Lathe a list of (x, r) pairs around the +X axis."""
    rings = []
    n = len(profile_xr)
    for i, (x, r) in enumerate(profile_xr):
        ring = []
        for k in range(segs):
            ang = k * math.pi * 2.0 / segs
            ring.append(bm.verts.new((x + x_offset, math.cos(ang) * r, math.sin(ang) * r)))
        rings.append(ring)
    for i in range(n - 1):
        v0, v1 = i / max(1, n - 1), (i + 1) / max(1, n - 1)
        for k in range(segs):
            k2 = (k + 1) % segs
            f = bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
            if uv_layer is not None:
                u0, u1 = k / segs, (k + 1) / segs
                for loop, uv in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                    loop[uv_layer].uv = uv
    if cap_start:
        f = bm.faces.new(list(reversed(rings[0])))
        if uv_layer is not None:
            for loop in f.loops:
                loop[uv_layer].uv = (0.5, 0.0)
    if cap_end:
        f = bm.faces.new(rings[-1])
        if uv_layer is not None:
            for loop in f.loops:
                loop[uv_layer].uv = (0.5, 1.0)


def add_chain_link(bm, center_x, rx=0.068, ry=0.036, tube_r=0.013, vertical=False, uv_layer=None):
    """Sculpted oval bone chain link along X."""
    n_u, n_v = 24, 10
    rings = []
    for i in range(n_u):
        t = i * math.pi * 2.0 / n_u
        px = center_x + math.cos(t) * rx
        py_local = math.sin(t) * ry
        tx = -math.sin(t) * rx
        ty = math.cos(t) * ry
        tang = Vector((tx, 0.0, ty) if vertical else (tx, ty, 0.0)).normalized()
        normal_out = Vector((math.cos(t), 0.0, math.sin(t)) if vertical else (math.cos(t), math.sin(t), 0.0)).normalized()
        binorm = tang.cross(normal_out).normalized()
        c_pt = Vector((px, 0.0, py_local) if vertical else (px, py_local, 0.0))
        ring = []
        for k in range(n_v):
            a = k * math.pi * 2.0 / n_v
            # Subtle organic bone thickness variation
            tr = tube_r * (1.0 + 0.12 * math.sin(t * 2.0))
            ring.append(bm.verts.new(c_pt + normal_out * (math.cos(a) * tr) + binorm * (math.sin(a) * tr)))
        rings.append(ring)
    for i in range(n_u):
        i2 = (i + 1) % n_u
        for k in range(n_v):
            k2 = (k + 1) % n_v
            f = bm.faces.new((rings[i][k], rings[i][k2], rings[i2][k2], rings[i2][k]))
            if uv_layer is not None:
                for loop, uv in zip(f.loops, [(i / n_u, k / n_v), (i / n_u, (k + 1) / n_v), ((i + 1) / n_u, (k + 1) / n_v), ((i + 1) / n_u, k / n_v)]):
                    loop[uv_layer].uv = uv


def finalize_weapon(name, bm, mats):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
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


# ---- 2. ArmBell (Bone Bell Flail matching arm_bell.png) ----
def build_arm_bell():
    bm = bmesh.new()
    uv = bm.loops.layers.uv.verify()
    # Thick carved bone handle with flared ends (-0.12..0.14)
    handle_prof = [
        (-0.12, 0.036), (-0.10, 0.048), (-0.06, 0.044), (0.00, 0.038),
        (0.06, 0.042), (0.11, 0.052), (0.14, 0.050), (0.14, 0.028), (0.11, 0.026),
    ]
    add_lathe_x(bm, handle_prof, segs=22, uv_layer=uv)

    # 5 interlocking bone chain links (0.18..0.66)
    for idx in range(5):
        cx = 0.20 + idx * 0.105
        add_chain_link(bm, cx, rx=0.070, ry=0.036, tube_r=0.0135, vertical=(idx % 2 == 1), uv_layer=uv)

    # Heavy flared hollow bone bell (0.68..1.05) with outer wall + lip + inner dark cavity
    bell_prof = [
        (0.68, 0.024), (0.69, 0.068), (0.72, 0.078), (0.74, 0.072),
        (0.76, 0.088), (0.79, 0.082), (0.86, 0.086), (0.94, 0.106),
        (1.01, 0.148), (1.04, 0.162), (1.05, 0.155),
        # Inner hollow cavity
        (1.03, 0.136), (0.96, 0.095), (0.86, 0.068), (0.76, 0.055),
    ]
    add_lathe_x(bm, bell_prof, segs=28, uv_layer=uv)
    return finalize_weapon("ArmBell", bm, [mat_bone])


# ---- 3. ArmJaw (Toothed Jawbone Cleaver matching arm_jaw.png) ----
def build_arm_jaw():
    bm = bmesh.new()
    uv = bm.loops.layers.uv.verify()

    # Segmented ribbed bone handle (-0.10..0.24)
    handle_prof = [(-0.10, 0.036), (-0.08, 0.046), (-0.05, 0.042)]
    for i in range(6):
        x0 = -0.04 + i * 0.044
        handle_prof += [(x0, 0.037), (x0 + 0.012, 0.044), (x0 + 0.032, 0.043), (x0 + 0.042, 0.037)]
    handle_prof += [(0.24, 0.050), (0.26, 0.046)]
    add_lathe_x(bm, handle_prof, segs=20, uv_layer=uv)

    # Thick arched predatory jawbone blade curving from hilt (0.25) to hooked fang tip (1.00)
    spine_pts = [
        # (x, z_center, half_height, half_thick)
        (0.25,  0.00, 0.052, 0.038),
        (0.35,  0.02, 0.072, 0.044),
        (0.48,  0.05, 0.092, 0.048),
        (0.62,  0.06, 0.098, 0.046),
        (0.76,  0.04, 0.088, 0.040),
        (0.88, -0.01, 0.065, 0.032),
        (0.96, -0.07, 0.036, 0.022),
        (1.00, -0.14, 0.014, 0.011),
        (0.98, -0.18, 0.004, 0.004),
    ]
    n_s = len(spine_pts)
    n_r = 16
    rings = []
    for i, (x, zc, hh, ht) in enumerate(spine_pts):
        ring = []
        for k in range(n_r):
            a = k * math.pi * 2.0 / n_r
            # Organic asymmetrical jaw cross-section (broader rounded top ridge, slightly flatter sides)
            py = math.cos(a) * ht
            pz = zc + math.sin(a) * hh
            ring.append(bm.verts.new((x, py, pz)))
        rings.append(ring)
    for i in range(n_s - 1):
        v0, v1 = i / (n_s - 1), (i + 1) / (n_s - 1)
        for k in range(n_r):
            k2 = (k + 1) % n_r
            f = bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
            f.material_index = 0
            u0, u1 = k / n_r, (k + 1) / n_r
            for loop, uvp in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv].uv = uvp
    bm.faces.new(list(reversed(rings[0]))).material_index = 0
    bm.faces.new(rings[-1]).material_index = 0

    # 7 sculpted conical fangs along the lower jaw edge (material index 1 = Weapon_Tooth)
    fangs = [
        # (x, z_root, length, rad, tilt_x)
        (0.36, -0.045, 0.105, 0.028,  0.14),
        (0.45, -0.038, 0.130, 0.033,  0.10),
        (0.55, -0.028, 0.150, 0.036,  0.04),
        (0.65, -0.025, 0.148, 0.035, -0.02),
        (0.75, -0.032, 0.135, 0.032, -0.08),
        (0.84, -0.048, 0.110, 0.027, -0.14),
        (0.91, -0.072, 0.068, 0.018, -0.18),
    ]
    for fx, fz, flen, frad, tilt in fangs:
        # Raised bone socket collar around fang root
        m_sock = Matrix.Translation((fx, 0.0, fz + 0.012)) @ Matrix.Diagonal((frad * 1.25, frad * 1.15, 0.022, 1.0))
        res_s = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=m_sock)
        for v_s in res_s["verts"]:
            for f_s in v_s.link_faces:
                f_s.material_index = 0
                for loop in f_s.loops:
                    loop[uv].uv = (0.5, 0.5)

        # Tapered curved bone fang pointing downward (-Z)
        f_segs, f_rad_segs = 6, 12
        f_rings = []
        for s_i in range(f_segs + 1):
            t = s_i / f_segs
            r_cur = frad * ((1.0 - t) ** 0.85) + 0.0015
            cx = fx + tilt * flen * (t ** 1.4)
            cz = fz - flen * t
            ring = []
            for k in range(f_rad_segs):
                a = k * math.pi * 2.0 / f_rad_segs
                ring.append(bm.verts.new((cx + math.cos(a) * r_cur, math.sin(a) * r_cur * 0.82, cz)))
            f_rings.append(ring)
        for s_i in range(f_segs):
            v0, v1 = s_i / f_segs, (s_i + 1) / f_segs
            for k in range(f_rad_segs):
                k2 = (k + 1) % f_rad_segs
                f = bm.faces.new((f_rings[s_i][k], f_rings[s_i][k2], f_rings[s_i + 1][k2], f_rings[s_i + 1][k]))
                f.material_index = 1
                u0, u1 = k / f_rad_segs, (k + 1) / f_rad_segs
                for loop, uvp in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                    loop[uv].uv = uvp
        f_tip = bm.faces.new(f_rings[-1])
        f_tip.material_index = 1

    return finalize_weapon("ArmJaw", bm, [mat_bone, mat_tooth])


# ---- 4. ArmRib (Curved Bone Sickle/Hook matching arm_rib.png) ----
def build_arm_rib():
    bm = bmesh.new()
    uv = bm.loops.layers.uv.verify()

    # Wrapped bone grip with pommel & collar (-0.12..0.22)
    grip_prof = [
        (-0.12, 0.030), (-0.10, 0.042), (-0.07, 0.039), (-0.05, 0.034),
        (0.02, 0.035), (0.10, 0.036), (0.17, 0.035),
        (0.19, 0.048), (0.21, 0.047), (0.23, 0.034),
    ]
    add_lathe_x(bm, grip_prof, segs=20, uv_layer=uv)

    # Sweeping sinuous rib shaft curving into a dramatic sharp sickle hook underneath
    curve_pts = [
        # (x, z, half_height, half_thick)
        (0.22,  0.000, 0.032, 0.026),
        (0.36, -0.012, 0.030, 0.024),
        (0.52, -0.018, 0.031, 0.023),
        (0.68,  0.005, 0.035, 0.022),
        (0.84,  0.042, 0.042, 0.022),
        (0.96,  0.048, 0.046, 0.021),
        (1.06,  0.015, 0.042, 0.019),
        (1.12, -0.055, 0.036, 0.017),
        (1.12, -0.140, 0.030, 0.015),
        (1.06, -0.215, 0.022, 0.012),
        (0.97, -0.255, 0.012, 0.008),
        (0.89, -0.258, 0.003, 0.003),
    ]
    n_c = len(curve_pts)
    n_r = 14
    rings = []
    for i, (x, z, hh, ht) in enumerate(curve_pts):
        p = Vector((x, 0.0, z))
        p_prev = Vector((curve_pts[max(0, i - 1)][0], 0.0, curve_pts[max(0, i - 1)][1]))
        p_next = Vector((curve_pts[min(n_c - 1, i + 1)][0], 0.0, curve_pts[min(n_c - 1, i + 1)][1]))
        tang = (p_next - p_prev).normalized()
        side_y = Vector((0.0, 1.0, 0.0))
        norm_in = side_y.cross(tang).normalized()
        ring = []
        for k in range(n_r):
            a = k * math.pi * 2.0 / n_r
            # Sharp inner blade edge on the sickle hook (inner side narrows to a cutting edge)
            blade_sharp = 0.45 if (i >= 5 and math.sin(a) < -0.3) else 1.0
            off = side_y * (math.cos(a) * ht * blade_sharp) + norm_in * (math.sin(a) * hh)
            ring.append(bm.verts.new(p + off))
        rings.append(ring)
    for i in range(n_c - 1):
        v0, v1 = i / (n_c - 1), (i + 1) / (n_c - 1)
        for k in range(n_r):
            k2 = (k + 1) % n_r
            f = bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
            u0, u1 = k / n_r, (k + 1) / n_r
            for loop, uvp in zip(f.loops, [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]):
                loop[uv].uv = uvp
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    return finalize_weapon("ArmRib", bm, [mat_bone])


w_bell = build_arm_bell()
w_jaw = build_arm_jaw()
w_rib = build_arm_rib()

bpy.ops.file.pack_all()


# ---- 5. Export each weapon cleanly at origin (0,0,0) as Unity-ready FBX ----
for wobj in (w_bell, w_jaw, w_rib):
    bpy.ops.object.select_all(action="DESELECT")
    wobj.select_set(True)
    bpy.context.view_layer.objects.active = wobj
    fpath = os.path.join(OUT, f"{wobj.name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fpath,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL",
        path_mode="COPY",
        embed_textures=True,
    )
    print("EXPORTED:", fpath, os.path.getsize(fpath), "bytes")

# ---- 6. Studio 3-Weapon Contact Sheet Render (Cycles GPU) ----
w_bell.location = (-0.45, 0.0,  0.46)
w_jaw.location  = (-0.45, 0.0,  0.05)
w_rib.location  = (-0.48, 0.0, -0.34)
for wobj in (w_bell, w_jaw, w_rib):
    wobj.rotation_euler = (0.18, 0.0, 0.0)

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
S.cycles.samples = 64
S.cycles.use_denoising = True
S.render.resolution_x = 1280
S.render.resolution_y = 960
S.view_settings.view_transform = "AgX"
S.world = bpy.data.worlds.new("Studio")
S.world.use_nodes = True
S.world.node_tree.nodes["Background"].inputs[0].default_value = (0.14, 0.13, 0.18, 1.0)
S.world.node_tree.nodes["Background"].inputs[1].default_value = 0.7

for lname, loc, energy, size in [
    ("Key",  (1.5, -3.0, 2.5), 420, 1.8),
    ("Fill", (-2.2, -2.5, 1.2), 180, 2.4),
    ("Rim",  (0.2,  2.5, 2.0), 280, 1.6),
]:
    ld = bpy.data.lights.new(lname, "AREA")
    ld.energy = energy
    ld.size = size
    lo = bpy.data.objects.new(lname, ld)
    S.collection.objects.link(lo)
    lo.location = loc
    lo.rotation_euler = (Vector((0, 0, 0)) - lo.location).to_track_quat("-Z", "Y").to_euler()

cam_d = bpy.data.cameras.new("Cam")
cam_d.type = "ORTHO"
cam_d.ortho_scale = 1.65
cam_o = bpy.data.objects.new("Cam", cam_d)
S.collection.objects.link(cam_o)
S.camera = cam_o
cam_o.location = (0.05, -3.5, 0.0)
cam_o.rotation_euler = (Vector((0.05, 0.0, 0.0)) - cam_o.location).to_track_quat("-Z", "Y").to_euler()
S.render.filepath = os.path.join(OUT, "weapons_sheet.png")
bpy.ops.render.render(write_still=True)
print("RENDERED:", S.render.filepath)
