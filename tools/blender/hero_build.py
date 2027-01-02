#!/usr/bin/env python3
"""Blender 5.x native hero builder for Gutrot — v4 (3/4 sleeves, lifted bangs, full painted anime textures).
Input:  base.blend (MPFB2 1.75m body + mixamo_unity rig, mask_helpers=True)
Output: out_dir/hero.blend, out_dir/hero.fbx (Unity Humanoid ready, embedded painted textures),
        out_dir/tex_*.png, out_dir/hero_{front,quarter,back,game}.png
Usage:  blender -b base.blend --python hero_build.py -- /path/to/out_dir
"""
import bpy
import bmesh
import math
import mathutils
import numpy as np
import os
import random
import re
import sys
from mathutils import Vector, Euler, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["/content/out"]
OUT = argv[0]
os.makedirs(OUT, exist_ok=True)

# ---- 1. Locate MPFB2 body mesh and armature ----
body = next((o for o in bpy.data.objects if o.type == "MESH" and len(o.data.polygons) > 500), None)
rig = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
assert body and rig, f"Expected MPFB2 body & armature in base.blend (found body={body}, rig={rig})"


def get_eval_body_verts_world():
    deps = bpy.context.evaluated_depsgraph_get()
    be = body.evaluated_get(deps)
    me = be.to_mesh()
    mw = be.matrix_world
    verts = [mw @ v.co for v in me.vertices]
    be.to_mesh_clear()
    return verts


bpy.context.view_layer.update()
eval_verts = get_eval_body_verts_world()
min_z = min(v.z for v in eval_verts)
max_z = max(v.z for v in eval_verts)
cur_h = max_z - min_z
if abs(cur_h - 1.75) > 0.005 or abs(min_z) > 0.005:
    s = 1.75 / cur_h
    rig.scale *= s
    bpy.context.view_layer.update()
    eval_verts = get_eval_body_verts_world()
    min_z = min(v.z for v in eval_verts)
    rig.location.z -= min_z
    bpy.context.view_layer.update()
    eval_verts = get_eval_body_verts_world()
    min_z = min(v.z for v in eval_verts)
    max_z = max(v.z for v in eval_verts)

H = max_z - min_z
print(f"HERO BASE v4: height={H:.3f}m, z=[{min_z:.3f}, {max_z:.3f}], eval_verts={len(eval_verts)}, bones={len(rig.data.bones)}")


def _norm(name):
    return re.sub(r"[^a-z0-9]", "", name.lower())


def find_bone_safe(patterns, exclude=(), fallback_pos=None):
    mw = rig.matrix_world
    for pat in patterns:
        p = _norm(pat)
        for b in rig.data.bones:
            bn = _norm(b.name)
            if p in bn and not any(_norm(ex) in bn for ex in exclude):
                return (mw @ b.head_local, mw @ b.tail_local, b.name)
    if fallback_pos is not None:
        best = min(rig.data.bones, key=lambda b: ((mw @ b.head_local) - fallback_pos).length)
        return (mw @ best.head_local, mw @ best.tail_local, best.name)
    b = rig.data.bones[0]
    return (mw @ b.head_local, mw @ b.tail_local, b.name)


HEAD_H, HEAD_T, HEAD_BONE = find_bone_safe(["head"], exclude=["top", "end"], fallback_pos=Vector((0, 0, H * 0.89)))
SPINE2_H, SPINE2_T, SPINE2_BONE = find_bone_safe(["spine2", "upperchest", "chest", "spine1"], fallback_pos=Vector((0, 0, H * 0.72)))
SPINE_H, SPINE_T, SPINE_BONE = find_bone_safe(["spine1", "spine"], exclude=["spine2"], fallback_pos=Vector((0, 0, H * 0.60)))
L_ULEG_H, L_ULEG_T, _ = find_bone_safe(["leftupleg", "thighl", "uplegl"], fallback_pos=Vector((0.09, 0, H * 0.50)))
R_ULEG_H, R_ULEG_T, _ = find_bone_safe(["rightupleg", "thighr", "uplegr"], fallback_pos=Vector((-0.09, 0, H * 0.50)))


def bind_to_rig(obj, mode="transfer", bone_name=None):
    obj.parent = rig
    obj.matrix_parent_inverse = rig.matrix_world.inverted()
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    if mode == "bone" and bone_name:
        vg = obj.vertex_groups.new(name=bone_name)
        vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    else:
        for vg in body.vertex_groups:
            if vg.name not in obj.vertex_groups:
                obj.vertex_groups.new(name=vg.name)
        dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
        dt.object = body
        dt.use_vert_data = True
        dt.data_types_verts = {"VGROUP_WEIGHTS"}
        dt.vert_mapping = "POLYINTERP_NEAREST"
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=dt.name)


# ---- 2. Painted Stylized Anime Textures (generated via numpy -> packed bpy.data.images + PNGs) ----
def save_rgba_image(name, arr_rgba):
    """arr_rgba: float32 (H, W, 4) in [0, 1] sRGB."""
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name, width=w, height=h, alpha=True)
    img.pixels.foreach_set(np.clip(arr_rgba, 0.0, 1.0).astype(np.float32).ravel())
    fpath = os.path.join(OUT, f"{name}.png")
    img.filepath_raw = fpath
    img.file_format = "PNG"
    img.save()
    img.pack()
    return img


def paint_cloth_texture(size=512):
    """Hand-painted anime charcoal kimono fabric with linen weave + vertical fold shading."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Fine crosshatch linen weave
    weave = 0.012 * (np.sin(x * math.pi * 160.0) * np.sin(y * math.pi * 160.0))
    # Broad painterly anime cloth folds
    folds = (
        0.020 * np.sin(x * math.pi * 14.0 + 0.5 * np.sin(y * math.pi * 4.0))
        + 0.012 * np.sin(x * math.pi * 26.0 - y * math.pi * 6.0)
    )
    # Subtle warm-indigo charcoal palette
    r = np.clip(0.055 + folds + weave, 0.015, 0.14)
    g = np.clip(0.052 + folds * 0.95 + weave, 0.015, 0.13)
    b = np.clip(0.072 + folds * 1.15 + weave, 0.022, 0.18)
    a = np.ones_like(r)
    return save_rgba_image("tex_cloth", np.stack([r, g, b, a], axis=-1))


def paint_cloak_texture(size=1024):
    """Hand-painted dark-violet petal cloak: deep collar -> rich violet mid -> veined tattered dark tips."""
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Vertical botanical petal veins radiating down the cloak
    veins = np.abs(np.sin(u * math.pi * 36.0 + 0.35 * np.sin(v * math.pi * 6.0))) ** 6
    fine_veins = np.abs(np.sin(u * math.pi * 92.0 - v * math.pi * 5.0)) ** 8
    # Layered tattered frond shading bands
    tatter_shade = 0.5 + 0.5 * np.sin(u * math.pi * 22.0 + 0.35)
    # Rich gradient: dark indigo-violet at top & tips, vibrant deep purple in mid body
    mid_glow = np.sin(v * math.pi) ** 0.7
    tip_darken = 1.0 - 0.55 * (v ** 2.2)

    base_r = (0.14 + 0.16 * mid_glow + 0.12 * veins + 0.05 * fine_veins) * tip_darken
    base_g = (0.04 + 0.05 * mid_glow + 0.04 * veins) * tip_darken
    base_b = (0.26 + 0.24 * mid_glow + 0.16 * veins + 0.07 * fine_veins) * tip_darken

    # Subtle highlight along petal ridges
    ridge = 0.06 * tatter_shade * (v ** 0.8)
    r = np.clip(base_r + ridge * 0.9, 0.04, 0.65)
    g = np.clip(base_g + ridge * 0.3, 0.015, 0.30)
    b = np.clip(base_b + ridge * 1.2, 0.08, 0.82)
    a = np.ones_like(r)
    return save_rgba_image("tex_cloak", np.stack([r, g, b, a], axis=-1))


def paint_orchid_texture(size=512):
    """Hand-painted Phalaenopsis purple orchid petal texture with veined lavender petals & deep plum throat."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    dx = (x - 0.5) * 2.0
    dy = (y - 0.5) * 2.0
    rad = np.sqrt(dx * dx + dy * dy)
    ang = np.arctan2(dy, dx)

    # Radial botanical orchid veins
    veins = (0.5 + 0.5 * np.sin(ang * 24.0 + rad * 4.0)) ** 3
    # Deep spotted plum center fading to luminous orchid lavender edges
    center_mask = np.exp(-((rad / 0.32) ** 2))
    edge_glow = np.clip((rad - 0.25) / 0.75, 0.0, 1.0)
    spots = (np.sin(dx * 38.0) * np.sin(dy * 38.0) > 0.65).astype(np.float32) * np.exp(-((rad / 0.45) ** 2))

    r = 0.52 + 0.24 * edge_glow - 0.30 * center_mask - 0.10 * veins * (1.0 - center_mask) - 0.12 * spots
    g = 0.20 + 0.22 * edge_glow - 0.16 * center_mask - 0.07 * veins * (1.0 - center_mask) - 0.08 * spots
    b = 0.78 + 0.16 * edge_glow - 0.35 * center_mask - 0.06 * veins * (1.0 - center_mask) - 0.10 * spots
    a = np.ones_like(r)
    return save_rgba_image("tex_orchid", np.stack([np.clip(r, 0.05, 0.96), np.clip(g, 0.02, 0.80), np.clip(b, 0.10, 0.98), a], axis=-1))


def paint_hair_texture(size=512):
    """Hand-painted silver-white anime hair with cool lavender-grey root & strand streaks + halo sheen."""
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Fine hair strands along u, root-to-tip along v
    strands = 0.06 * np.sin(u * math.pi * 48.0) + 0.03 * np.sin(u * math.pi * 110.0)
    root_shade = 0.14 * np.exp(-((v / 0.28) ** 2))
    halo = 0.10 * np.exp(-(((v - 0.42) / 0.12) ** 2))
    r = np.clip(0.89 + strands - root_shade + halo, 0.65, 1.0)
    g = np.clip(0.90 + strands - root_shade + halo, 0.66, 1.0)
    b = np.clip(0.96 + strands - root_shade * 0.7 + halo, 0.74, 1.0)
    a = np.ones_like(r)
    return save_rgba_image("tex_hair", np.stack([r, g, b, a], axis=-1))


def paint_core_texture(size=512):
    """Hand-painted glowing golden-amber core jewel texture (white-gold center -> solar gold -> fiery amber rim)."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    dx = (x - 0.5) * 2.0
    dy = (y - 0.5) * 2.0
    rad = np.clip(np.sqrt(dx * dx + dy * dy), 0.0, 1.0)
    ang = np.arctan2(dy, dx)
    rays = 0.08 * (0.5 + 0.5 * np.sin(ang * 16.0)) * (1.0 - rad)

    r = np.clip(1.0 - 0.10 * (rad ** 2) + rays, 0.0, 1.0)
    g = np.clip(0.96 - 0.52 * (rad ** 1.4) + rays, 0.0, 1.0)
    b = np.clip(0.75 - 0.72 * (rad ** 0.9), 0.0, 1.0)
    a = np.ones_like(r)
    return save_rgba_image("tex_core", np.stack([r, g, b, a], axis=-1))


tex_cloth = paint_cloth_texture()
tex_cloak = paint_cloak_texture()
tex_orchid = paint_orchid_texture()
tex_hair = paint_hair_texture()
tex_core = paint_core_texture()


def make_textured_mat(name, img, rough=0.65, spec=0.22, sheen=0.15, emit_strength=0.0, bump_strength=0.08):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    if sheen > 0 and "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
    if emit_strength > 0:
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    if bump_strength > 0:
        bump = nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = bump_strength
        bump.inputs["Distance"].default_value = 0.006
        nt.links.new(tex.outputs["Color"], bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def make_anime_skin_mat():
    """Warm stylized anime skin with AO-painted warm peach-rose crevice shading."""
    m = bpy.data.materials.new("Hero_Skin")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.inputs["Distance"].default_value = 0.08
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.inputs["A"].default_value = (0.64, 0.39, 0.30, 1.0)  # warm anime shadow tone
    mix.inputs["B"].default_value = (0.87, 0.65, 0.50, 1.0)  # warm peach-tan base
    nt.links.new(ao.outputs["AO"], mix.inputs["Factor"])
    nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.54
    if "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = 0.16
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.16
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m


def make_simple_mat(name, rgba, rough=0.30, spec=0.45):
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


mat_skin = make_anime_skin_mat()
mat_hair = make_textured_mat("Hero_Hair", tex_hair, rough=0.38, spec=0.32, sheen=0.20, bump_strength=0.05)
mat_cloth = make_textured_mat("Hero_Cloth", tex_cloth, rough=0.80, spec=0.14, sheen=0.16, bump_strength=0.12)
mat_sash = make_textured_mat("Hero_Sash", tex_cloth, rough=0.68, spec=0.20, sheen=0.22, bump_strength=0.10)
mat_cloak = make_textured_mat("Hero_Cloak", tex_cloak, rough=0.68, spec=0.22, sheen=0.40, bump_strength=0.15)
mat_orchid = make_textured_mat("Hero_Orchid", tex_orchid, rough=0.44, spec=0.30, sheen=0.25, bump_strength=0.08)
mat_orchid_dark = make_simple_mat("Hero_OrchidCenter", (0.14, 0.025, 0.25, 1.0), rough=0.36, spec=0.35)
mat_core = make_textured_mat("Hero_Core", tex_core, rough=0.10, spec=0.50, sheen=0.0, emit_strength=9.5, bump_strength=0.0)
mat_eye_dark = make_simple_mat("Hero_EyeDark", (0.04, 0.035, 0.05, 1.0), rough=0.16, spec=0.65)
mat_eye_iris = make_simple_mat("Hero_EyeIris", (0.16, 0.14, 0.22, 1.0), rough=0.12, spec=0.75)
mat_eye_white = make_simple_mat("Hero_EyeWhite", (0.95, 0.94, 0.93, 1.0), rough=0.22, spec=0.35)

body.data.materials.clear()
body.data.materials.append(mat_skin)


def assign_cylindrical_uvs(bm, z_min, z_max, u_scale=1.0):
    uv_layer = bm.loops.layers.uv.verify()
    dz = max(1e-4, z_max - z_min)
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            u = (math.atan2(co.y, co.x) / (2.0 * math.pi) + 0.5) * u_scale
            v = (co.z - z_min) / dz
            loop[uv_layer].uv = (u, v)


def get_eval_bmesh_world():
    deps = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    bm.from_object(body, deps)
    bm.transform(body.matrix_world)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    return bm


def front_surface_y(z_target, x_target=0.0, tol_z=0.02, tol_x=0.03):
    cand = [v.y for v in eval_verts if abs(v.z - z_target) < tol_z and abs(v.x - x_target) < tol_x and v.y < 0]
    return min(cand) if cand else -0.11


# ---- 3. Black Wrapped Martial-Arts V-Neck Tunic + 3/4 Sleeves ----
def build_tunic():
    bm = get_eval_bmesh_world()
    collar_z = H * 0.842
    hem_z = H * 0.455

    keep = set()
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z < hem_z or c.z > collar_z:
            continue

        # Sign-independent 3/4 sleeve cut: covers upper arms + elbows + upper 1/3 forearm (stops cleanly at |x| = 0.43, z >= H*0.64)
        if abs(c.x) > 0.19:
            if abs(c.x) > 0.43 or c.z < H * 0.64:
                continue

        # Deep crisp V-neck opening on front chest (y < 0 is front)
        if c.y < -0.02 and c.z > H * 0.695:
            v_half_w = (c.z - H * 0.695) * 0.44
            if abs(c.x) < v_half_w:
                continue

        keep.add(f)

    del_faces = [f for f in bm.faces if f not in keep]
    bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    waist_z = H * 0.58
    for v in bm.verts:
        off = 0.014
        if v.co.z < waist_z:
            t_flare = (waist_z - v.co.z) / (waist_z - hem_z)
            off += 0.022 * (t_flare ** 1.15)
            ang = math.atan2(v.co.y, v.co.x)
            off += 0.0045 * math.sin(ang * 10.0) * t_flare
        elif abs(v.co.x) > 0.20:
            # Loose 3/4 martial-arts sleeve with tailored folded cuff at end
            off = 0.018
            if abs(v.co.x) > 0.395:
                off = 0.022
        v.co += v.normal * off

    # Crossed kimono V-neck lapels hugging measured front chest surface
    def add_lapel(side_sign):
        z_pts = [H * 0.835, H * 0.795, H * 0.750, H * 0.695, H * 0.610]
        x_pts = [side_sign * 0.068, side_sign * 0.062, side_sign * 0.040, side_sign * 0.006, -side_sign * 0.048]
        if side_sign < 0:
            z_pts, x_pts = z_pts[:4], x_pts[:4]
        pts = []
        for x_p, z_p in zip(x_pts, z_pts):
            y_surf = front_surface_y(z_p, x_p, tol_z=0.025, tol_x=0.035)
            y_off = -0.018 if side_sign > 0 else -0.014
            pts.append(Vector((x_p, y_surf + y_off, z_p)))

        width = 0.026
        rings = []
        for i, p in enumerate(pts):
            t_dir = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            fwd = Vector((0, -1, 0))
            side = t_dir.cross(fwd).normalized()
            if side.x * side_sign < 0:
                side = -side
            thick = fwd * 0.008
            r = [
                bm.verts.new(p - side * (width * 0.5) + thick),
                bm.verts.new(p + side * (width * 0.5) + thick),
                bm.verts.new(p + side * (width * 0.5) - thick * 0.4),
                bm.verts.new(p - side * (width * 0.5) - thick * 0.4),
            ]
            rings.append(r)
        for i in range(len(rings) - 1):
            for k in range(4):
                k2 = (k + 1) % 4
                bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))

    add_lapel(1.0)
    add_lapel(-1.0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    assign_cylindrical_uvs(bm, hem_z, collar_z, u_scale=2.0)

    mesh = bpy.data.meshes.new("Hero_Tunic")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Hero_Tunic", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_cloth)

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.006
    sol.offset = 1.0
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)

    sm = obj.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.35
    sm.iterations = 2
    bpy.ops.object.modifier_apply(modifier=sm.name)

    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="transfer")
    return obj


# ---- 4. Loose Cropped Martial-Arts Trousers ----
def build_trousers():
    bm = get_eval_bmesh_world()
    z_ankle = H * 0.092
    z_waist = H * 0.555
    keep = set()
    for f in bm.faces:
        c = f.calc_center_median()
        if not (z_ankle <= c.z <= z_waist):
            continue
        if abs(c.x) > 0.24:
            continue
        keep.add(f)

    del_faces = [f for f in bm.faces if f not in keep]
    bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    for v in bm.verts:
        t_leg = (v.co.z - z_ankle) / (z_waist - z_ankle)
        if t_leg < 0.08:
            off = 0.009
        else:
            bag = math.sin(min(1.0, (t_leg - 0.08) / 0.85) * math.pi)
            off = 0.015 + 0.023 * bag
            leg_cx = L_ULEG_H.x if v.co.x >= 0 else R_ULEG_H.x
            ang = math.atan2(v.co.y, v.co.x - leg_cx)
            off += 0.0045 * math.sin(ang * 6.0 + t_leg * 3.0) * bag
        new_co = v.co + v.normal * off
        if v.co.x > 0.008 and new_co.x < 0.006:
            new_co.x = 0.006
        elif v.co.x < -0.008 and new_co.x > -0.006:
            new_co.x = -0.006
        v.co = new_co

    assign_cylindrical_uvs(bm, z_ankle, z_waist, u_scale=2.0)

    mesh = bpy.data.meshes.new("Hero_Trousers")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Hero_Trousers", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_cloth)

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.006
    sol.offset = 1.0
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)

    sm = obj.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.4
    sm.iterations = 3
    bpy.ops.object.modifier_apply(modifier=sm.name)

    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="transfer")
    return obj


# ---- 5. Waist Sash ----
def build_sash():
    bm = get_eval_bmesh_world()
    z_lo, z_hi = H * 0.545, H * 0.618
    keep = set()
    for f in bm.faces:
        c = f.calc_center_median()
        if not (z_lo <= c.z <= z_hi):
            continue
        if abs(c.x) > 0.23:
            continue
        keep.add(f)

    del_faces = [f for f in bm.faces if f not in keep]
    bmesh.ops.delete(bm, geom=del_faces, context="FACES")
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    front_min_y = 0.0
    for v in bm.verts:
        t = (v.co.z - z_lo) / (z_hi - z_lo)
        crease = 0.003 * math.sin(t * math.pi * 4.0)
        v.co += v.normal * (0.025 + crease)
        if abs(v.co.x) < 0.03 and v.co.y < front_min_y:
            front_min_y = v.co.y

    assign_cylindrical_uvs(bm, z_lo, z_hi, u_scale=1.5)

    mesh = bpy.data.meshes.new("Hero_Sash")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Hero_Sash", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_sash)

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.007
    sol.offset = 1.0
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)

    sm = obj.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.35
    sm.iterations = 2
    bpy.ops.object.modifier_apply(modifier=sm.name)

    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="transfer")
    return obj, Vector((0.0, front_min_y - 0.012, (z_lo + z_hi) * 0.5))


# ---- 6. Fitted Spiky White Anime Hair (lifted bangs + UV-mapped strands) + Crisp Anime Eyes/Brows ----
head_verts = [v for v in eval_verts if v.z > H * 0.865 and abs(v.x) < 0.14]
hx_max = max(abs(v.x) for v in head_verts)
hy_min = min(v.y for v in head_verts)
hy_max = max(v.y for v in head_verts)
hz_min = min(v.z for v in head_verts)
hz_max = max(v.z for v in head_verts)
head_center = Vector((0.0, (hy_min + hy_max) * 0.5 + 0.006, (hz_min + hz_max) * 0.5 + 0.010))
head_rx = hx_max * 0.96
head_ry = (hy_max - hy_min) * 0.48
head_rz = (hz_max - hz_min) * 0.48


def build_hair():
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()

    # Step A: Fitted scalp cap
    bm_cap = get_eval_bmesh_world()
    keep = set()
    for f in bm_cap.faces:
        c = f.calc_center_median()
        if c.z < hz_min + 0.015 or abs(c.x) > 0.14:
            continue
        if c.y < head_center.y - 0.015:
            if c.z < head_center.z + head_rz * 0.34:
                continue
        else:
            if c.z < head_center.z - head_rz * 0.55:
                continue
        keep.add(f)
    bmesh.ops.delete(bm_cap, geom=[f for f in bm_cap.faces if f not in keep], context="FACES")
    bmesh.ops.recalc_face_normals(bm_cap, faces=bm_cap.faces)
    for v in bm_cap.verts:
        v.co += v.normal * 0.015
    assign_cylindrical_uvs(bm_cap, hz_min, hz_max, u_scale=1.0)
    tmp_mesh = bpy.data.meshes.new("_tmp_cap")
    bm_cap.to_mesh(tmp_mesh)
    bm_cap.free()
    bm.from_mesh(tmp_mesh)
    bpy.data.meshes.remove(tmp_mesh)
    uv_layer = bm.loops.layers.uv.verify()

    # Step B: Layered sculpted anime hair locks with root-to-tip UVs
    def add_lock(base_pt, dir_vec, length, w_base, t_base, droop=0.040):
        segs = 6
        rings = []
        d = dir_vec.normalized()
        up = Vector((0, 0, 1)) if abs(d.z) < 0.92 else Vector((1, 0, 0))
        side = d.cross(up).normalized()
        ortho = side.cross(d).normalized()
        for i in range(segs + 1):
            t = i / segs
            pos = base_pt + d * (length * t) + Vector((0, 0, -droop * (t ** 1.75)))
            profile = math.sin(min(1.0, t * 1.15) * math.pi * 0.65) * ((1.0 - t) ** 0.72) + 0.06 * (1.0 - t)
            w = w_base * profile + 0.0015
            th = t_base * profile + 0.0015
            ring = []
            for k in range(6):
                ang = k * math.pi * 2.0 / 6.0
                ring.append(bm.verts.new(pos + side * (math.cos(ang) * w) + ortho * (math.sin(ang) * th)))
            rings.append(ring)
        for i in range(segs):
            v0, v1 = i / segs, (i + 1) / segs
            for k in range(6):
                k2 = (k + 1) % 6
                f = bm.faces.new((rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]))
                u0, u1 = k / 6.0, (k + 1) / 6.0
                uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                for loop, uv in zip(f.loops, uvs):
                    loop[uv_layer].uv = uv
        f_tip = bm.faces.new(rings[-1])
        for loop in f_tip.loops:
            loop[uv_layer].uv = (0.5, 1.0)

    rng = random.Random(108)

    # 1. Front bangs — LIFTED ~1.5 cm in center with gentle side-part so eyes & brows read cleanly!
    for i in range(14):
        u = (i / 13.0) * 2.0 - 1.0
        az = u * 0.94
        is_center = abs(u) < 0.52
        start = head_center + Vector((
            math.sin(az) * head_rx * 0.92,
            -math.cos(az) * head_ry * 0.92,
            head_rz * (0.72 - 0.14 * abs(u)) + rng.uniform(-0.005, 0.005),
        ))
        sweep = (0.28 if is_center else 0.18) * (1.0 if u >= 0 else -1.0) + rng.uniform(-0.10, 0.10)
        d = Vector((math.sin(az) * 0.45 + sweep, -math.cos(az) * 0.50, -0.72 if is_center else -0.82))
        length = rng.uniform(0.056, 0.074) if is_center else rng.uniform(0.082, 0.106)
        add_lock(start, d, length, rng.uniform(0.016, 0.023), 0.0085, droop=0.018)

    # 2. Side locks framing temples & ears
    for side_s in (-1.0, 1.0):
        for j in range(6):
            frac = j / 5.0
            ang_y = -0.35 + frac * 0.95
            start = head_center + Vector((
                side_s * head_rx * (0.96 - 0.08 * frac),
                ang_y * head_ry * 0.85,
                head_rz * (0.40 - 0.22 * frac),
            ))
            d = Vector((side_s * rng.uniform(0.30, 0.50), ang_y * 0.25, -0.84))
            add_lock(start, d, rng.uniform(0.080, 0.112), rng.uniform(0.018, 0.025), 0.010, droop=0.028)

    # 3. Crown tousled anime spikes
    for i in range(24):
        az = (i / 24.0) * math.pi * 2.0 + rng.uniform(-0.10, 0.10)
        el = rng.uniform(0.38, 0.92)
        start = head_center + Vector((
            math.sin(az) * math.cos(el) * head_rx * 0.90,
            -math.cos(az) * math.cos(el) * head_ry * 0.90,
            math.sin(el) * head_rz * 0.96,
        ))
        d = Vector((
            math.sin(az) * math.cos(el * 0.55),
            -math.cos(az) * math.cos(el * 0.55),
            math.sin(el * 0.45) - 0.25,
        ))
        add_lock(start, d, rng.uniform(0.072, 0.108), rng.uniform(0.020, 0.027), 0.011, droop=0.042)

    # 4. Back & nape overlapping layers
    for row in range(3):
        n_locks = 8
        z_frac = 0.44 - row * 0.34
        for j in range(n_locks):
            u = (j / (n_locks - 1)) * 2.0 - 1.0
            az = math.pi + u * 1.15
            start = head_center + Vector((
                math.sin(az) * head_rx * 0.94,
                -math.cos(az) * head_ry * 0.96,
                head_rz * z_frac,
            ))
            d = Vector((math.sin(az) * 0.38, -math.cos(az) * 0.44, -0.84))
            add_lock(start, d, rng.uniform(0.072, 0.106), rng.uniform(0.020, 0.027), 0.010, droop=0.028)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Hero_Hair")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Hero_Hair", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_hair)
    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="bone", bone_name=HEAD_BONE)
    return obj


def build_face_details():
    """Crisp anime eyes (white sclera, dark slate iris, upper lash line) + angled eyebrows."""
    eye_z = head_center.z - head_rz * 0.04
    eye_candidates = [v for v in head_verts if abs(v.z - eye_z) < 0.012 and 0.020 < abs(v.x) < 0.042 and v.y < 0]
    eye_y = min((v.y for v in eye_candidates), default=hy_min + 0.018)

    def make_part(name, mat, matrices):
        bm = bmesh.new()
        for m in matrices:
            bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=m)
        mesh = bpy.data.meshes.new(name)
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(mat)
        for p in obj.data.polygons:
            p.use_smooth = True
        bind_to_rig(obj, mode="bone", bone_name=HEAD_BONE)
        return obj

    brows_lashes, scleras, irises = [], [], []
    for sx in (-1.0, 1.0):
        # Sharp angled anime eyebrow
        brows_lashes.append(
            Matrix.Translation((sx * 0.029, eye_y - 0.005, eye_z + 0.019))
            @ Euler((0.0, sx * -0.15, sx * 0.22)).to_matrix().to_4x4()
            @ Matrix.Diagonal((0.0165, 0.003, 0.0024, 1.0))
        )
        # Upper lash line
        brows_lashes.append(
            Matrix.Translation((sx * 0.029, eye_y - 0.005, eye_z + 0.0065))
            @ Euler((0.0, sx * -0.08, sx * 0.16)).to_matrix().to_4x4()
            @ Matrix.Diagonal((0.0125, 0.003, 0.0022, 1.0))
        )
        # White sclera
        scleras.append(
            Matrix.Translation((sx * 0.029, eye_y - 0.002, eye_z + 0.002))
            @ Matrix.Diagonal((0.0115, 0.0035, 0.0052, 1.0))
        )
        # Dark slate-violet iris
        irises.append(
            Matrix.Translation((sx * 0.0285, eye_y - 0.005, eye_z + 0.0018))
            @ Matrix.Diagonal((0.0058, 0.003, 0.0048, 1.0))
        )

    make_part("Hero_BrowsLashes", mat_eye_dark, brows_lashes)
    make_part("Hero_EyeSclera", mat_eye_white, scleras)
    make_part("Hero_EyeIris", mat_eye_iris, irises)


# ---- 7. Tattered Asymmetric Dark-Violet Petal Cloak (with pixel-perfect parametric UVs!) ----
def build_cloak():
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.verify()
    shoulder_z = H * 0.835
    back_core_pt = Vector((0.0, 0.20, H * 0.675))

    layers = [
        ("main",     56, 22, -0.76, 0.76, 0.64, 0.34, 0.195, 0.35, 0.130, 0.23, 0.042,  0.000, 0.16, 11.0),
        ("mid",      48, 16, -0.80, 0.80, 0.42, 0.22, 0.205, 0.32, 0.140, 0.20, 0.056,  0.008, 0.13, 13.0),
        ("shoulder", 40, 12, -0.84, 0.84, 0.23, 0.09, 0.215, 0.29, 0.150, 0.18, 0.066,  0.015, 0.09, 15.0),
    ]

    for lname, cols, rows, ang_lo_f, ang_hi_f, len_base, asym_r, rx0, rx1, ry0, ry1, y_off, z_off, tamp, freq in layers:
        grid = []
        uv_grid = []
        for r in range(rows):
            v = r / (rows - 1)
            row_verts, row_uvs = [], []
            for c in range(cols):
                u = c / (cols - 1)
                ang = (ang_lo_f + u * (ang_hi_f - ang_lo_f)) * math.pi
                asym = asym_r * ((1.0 - u) ** 1.35)
                w1 = abs(math.sin(u * math.pi * freq + 0.35))
                w2 = 0.45 * abs(math.sin(u * math.pi * (freq * 1.65) + 1.2))
                tatter = tamp * ((w1 + w2) ** 1.7) * (v ** 1.45)
                drop = v * (len_base + asym) + tatter

                ripple = 0.020 * math.sin(u * math.pi * 11.0 + v * 3.5) * (v ** 0.8)
                rx = rx0 + (rx1 - rx0) * (v ** 0.85) + asym * 0.20 * v + ripple
                ry = ry0 + (ry1 - ry0) * (v ** 0.90) + ripple * 0.65

                x = math.sin(ang) * rx
                y = math.cos(ang) * ry + y_off + v * 0.055
                shoulder_lift = 0.024 * math.sin(u * math.pi) * (1.0 - v)
                z = shoulder_z + z_off + shoulder_lift - drop

                row_verts.append(bm.verts.new((x, y, z)))
                row_uvs.append((u, v))

                if lname == "main" and abs(u - 0.5) < 0.03 and abs(z - H * 0.675) < 0.03:
                    back_core_pt = Vector((0.0, y + 0.026, z))
            grid.append(row_verts)
            uv_grid.append(row_uvs)

        for r in range(rows - 1):
            for c in range(cols - 1):
                f = bm.faces.new((grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]))
                uvs = [uv_grid[r][c], uv_grid[r][c + 1], uv_grid[r + 1][c + 1], uv_grid[r + 1][c]]
                for loop, uv in zip(f.loops, uvs):
                    loop[uv_layer].uv = uv

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("Hero_Cloak")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("Hero_Cloak", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_cloak)

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.007
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="transfer")
    return obj, back_core_pt


# ---- 8. Sculpted & Painted Phalaenopsis Purple Orchids + Glowing Golden Cores ----
def assign_planar_radial_uvs(bm, radius):
    uv_layer = bm.loops.layers.uv.verify()
    inv_r = 0.5 / max(1e-4, radius)
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (0.5 + co.x * inv_r, 0.5 + co.y * inv_r)


def add_orchid(name, loc, rot_euler, scale, bone):
    bm = bmesh.new()
    for ang in (math.pi * 0.5, math.pi * 1.18, math.pi * 1.82):
        px = math.cos(ang) * 0.056 * scale
        py = math.sin(ang) * 0.056 * scale
        m = (
            Matrix.Translation((px, py, 0.006 * scale))
            @ Euler((0.18, 0.0, ang)).to_matrix().to_4x4()
            @ Matrix.Diagonal((0.058 * scale, 0.028 * scale, 0.008 * scale, 1.0))
        )
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=m)
    for ang in (0.15, math.pi - 0.15):
        px = math.cos(ang) * 0.052 * scale
        py = math.sin(ang) * 0.052 * scale
        m = (
            Matrix.Translation((px, py, 0.014 * scale))
            @ Euler((0.28, 0.0, ang)).to_matrix().to_4x4()
            @ Matrix.Diagonal((0.062 * scale, 0.048 * scale, 0.010 * scale, 1.0))
        )
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=m)

    assign_planar_radial_uvs(bm, 0.115 * scale)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.rotation_euler = rot_euler
    obj.data.materials.append(mat_orchid)
    for p in obj.data.polygons:
        p.use_smooth = True
    bind_to_rig(obj, mode="bone", bone_name=bone)

    bm_c = bmesh.new()
    m_lip = (
        Matrix.Translation((0.0, -0.012 * scale, 0.022 * scale))
        @ Matrix.Diagonal((0.022 * scale, 0.028 * scale, 0.014 * scale, 1.0))
    )
    bmesh.ops.create_icosphere(bm_c, subdivisions=2, radius=1.0, matrix=m_lip)
    mc = bpy.data.meshes.new(name + "_Center")
    bm_c.to_mesh(mc)
    bm_c.free()
    oc = bpy.data.objects.new(name + "_Center", mc)
    bpy.context.collection.objects.link(oc)
    oc.location = loc
    oc.rotation_euler = rot_euler
    oc.data.materials.append(mat_orchid_dark)
    for p in oc.data.polygons:
        p.use_smooth = True
    bind_to_rig(oc, mode="bone", bone_name=bone)
    return obj


def add_glowing_core(name, loc, rot_euler, scale, bone):
    bm_ring = bmesh.new()
    n_petals = 10
    for k in range(n_petals):
        ang = k * math.pi * 2.0 / n_petals
        px = math.cos(ang) * 0.056 * scale
        py = math.sin(ang) * 0.056 * scale
        m = (
            Matrix.Translation((px, py, 0.008 * scale))
            @ Euler((0.22, 0.0, ang)).to_matrix().to_4x4()
            @ Matrix.Diagonal((0.040 * scale, 0.023 * scale, 0.009 * scale, 1.0))
        )
        bmesh.ops.create_icosphere(bm_ring, subdivisions=2, radius=1.0, matrix=m)
    assign_planar_radial_uvs(bm_ring, 0.10 * scale)
    m_r = bpy.data.meshes.new(name + "_Petals")
    bm_ring.to_mesh(m_r)
    bm_ring.free()
    o_r = bpy.data.objects.new(name + "_Petals", m_r)
    bpy.context.collection.objects.link(o_r)
    o_r.location = loc
    o_r.rotation_euler = rot_euler
    o_r.data.materials.append(mat_orchid)
    for p in o_r.data.polygons:
        p.use_smooth = True
    bind_to_rig(o_r, mode="bone", bone_name=bone)

    bm_in = bmesh.new()
    bmesh.ops.create_icosphere(
        bm_in,
        subdivisions=2,
        radius=1.0,
        matrix=Matrix.Diagonal((0.050 * scale, 0.050 * scale, 0.015 * scale, 1.0)),
    )
    m_in = bpy.data.meshes.new(name + "_Inner")
    bm_in.to_mesh(m_in)
    bm_in.free()
    o_in = bpy.data.objects.new(name + "_Inner", m_in)
    bpy.context.collection.objects.link(o_in)
    o_in.location = loc
    o_in.rotation_euler = rot_euler
    o_in.data.materials.append(mat_orchid_dark)
    for p in o_in.data.polygons:
        p.use_smooth = True
    bind_to_rig(o_in, mode="bone", bone_name=bone)

    bm_orb = bmesh.new()
    bmesh.ops.create_uvsphere(bm_orb, u_segments=20, v_segments=14, radius=0.036 * scale)
    assign_planar_radial_uvs(bm_orb, 0.038 * scale)
    m_orb = bpy.data.meshes.new(name)
    bm_orb.to_mesh(m_orb)
    bm_orb.free()
    o_orb = bpy.data.objects.new(name, m_orb)
    bpy.context.collection.objects.link(o_orb)
    local_fwd = Euler(rot_euler).to_matrix() @ Vector((0, 0, 0.014 * scale))
    o_orb.location = loc + local_fwd
    o_orb.rotation_euler = rot_euler
    o_orb.data.materials.append(mat_core)
    for p in o_orb.data.polygons:
        p.use_smooth = True
    bind_to_rig(o_orb, mode="bone", bone_name=bone)


# ---- Execute all builders ----
tunic = build_tunic()
trousers = build_trousers()
sash, front_core_pt = build_sash()
hair = build_hair()
build_face_details()
cloak, back_core_pt = build_cloak()

sh_z = H * 0.825
add_orchid("Orchid_RShoulder", Vector((-0.21, -0.02, sh_z)),       (1.15, -0.25, -0.55), 1.32, SPINE2_BONE)
add_orchid("Orchid_LShoulder", Vector((0.21, -0.01, sh_z + 0.01)), (1.15, 0.25, 0.55),   1.25, SPINE2_BONE)
add_orchid("Orchid_RCloakMid", Vector((-0.30, 0.14, H * 0.56)),    (1.25, -0.35, -1.10), 1.25, SPINE2_BONE)
add_orchid("Orchid_BackUpper", Vector((-0.17, 0.24, H * 0.74)),    (-1.45, 0.15, 0.40),  1.18, SPINE2_BONE)
add_orchid("Orchid_BackMid",   Vector((-0.20, 0.27, H * 0.56)),    (-1.45, 0.10, 0.25),  1.22, SPINE2_BONE)
add_orchid("Orchid_BackLow",   Vector((-0.09, 0.28, H * 0.43)),    (-1.45, 0.0, -0.15),  1.22, SPINE2_BONE)

add_glowing_core("Hero_FrontCore", front_core_pt, (math.pi / 2, 0.0, 0.0), 0.95, SPINE_BONE)
add_glowing_core("Hero_BackCore",  back_core_pt,  (-math.pi / 2, 0.0, 0.0), 1.45, SPINE2_BONE)

# ---- 9. Save packed native .blend & Unity-ready .fbx (with embedded painted textures!) ----
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "hero.blend"))
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT, "hero.fbx"),
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_ALL",
    add_leaf_bones=False,
    bake_anim=False,
    path_mode="COPY",
    embed_textures=True,
)
print("EXPORTED:", os.path.join(OUT, "hero.fbx"), os.path.getsize(os.path.join(OUT, "hero.fbx")), "bytes")

# ---- 10. GPU Cycles Render: 4-view + locked 45/42 ortho game camera ----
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
            print("CYCLES GPU:", dev_type, [d.name for d in gpu_devs])
            break
    except Exception:
        pass
S.cycles.samples = 64
S.cycles.use_denoising = True
S.render.resolution_x = 512
S.render.resolution_y = 640
S.render.film_transparent = False
S.view_settings.view_transform = "AgX"
S.world.use_nodes = True
S.world.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.15, 0.20, 1.0)
S.world.node_tree.nodes["Background"].inputs[1].default_value = 0.65

for lname, loc, energy, size, color in [
    ("Key",  (2.4, -3.6, 3.3), 520, 1.6, (1.0, 0.97, 0.93)),
    ("Fill", (-3.2, -2.2, 2.1), 220, 2.4, (0.88, 0.90, 1.0)),
    ("Rim",  (0.4, 3.4, 2.9),  420, 1.4, (0.92, 0.84, 1.0)),
]:
    ld = bpy.data.lights.new(lname, "AREA")
    ld.energy = energy
    ld.size = size
    ld.color = color
    lo = bpy.data.objects.new(lname, ld)
    S.collection.objects.link(lo)
    lo.location = loc
    lo.rotation_euler = (Vector((0, 0, H * 0.55)) - lo.location).to_track_quat("-Z", "Y").to_euler()

cam_d = bpy.data.cameras.new("HeroCam")
cam_d.type = "ORTHO"
cam_d.ortho_scale = 2.10
cam_o = bpy.data.objects.new("HeroCam", cam_d)
S.collection.objects.link(cam_o)
S.camera = cam_o
rig.hide_render = True

views = {
    "front":   (0.0, -4.5, H * 0.52),
    "back":    (0.0,  4.5, H * 0.52),
    "quarter": (3.2, -3.2, H * 0.52),
    "game":    (3.5, -3.5, 4.55),
}
for vname, loc in views.items():
    cam_o.location = loc
    cam_o.rotation_euler = (Vector((0, 0, H * 0.50)) - cam_o.location).to_track_quat("-Z", "Y").to_euler()
    S.render.filepath = os.path.join(OUT, f"hero_{vname}.png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED:", vname)
