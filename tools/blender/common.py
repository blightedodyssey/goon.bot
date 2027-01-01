"""Shared mesh helpers for the Gutrot models.

Everything is authored in Unity space (Y up, +Z is the front, 1 = one Unity unit).
Kit.bake() converts to Blender space; export() writes an FBX that Unity reads back unchanged.
Colours are linear RGBA in one attribute; alpha is glow strength.
"""
import math
import bpy
import bmesh
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

V = Vector
TAU = math.tau
UP = V((0, 1, 0))


def _hex(v):
    def lin(c):
        c /= 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return V((lin(v >> 16 & 255), lin(v >> 8 & 255), lin(v & 255)))


# Same palette as Look.cs.
MOSS, MOSS_DEEP, MOSS_PALE = _hex(0x3F7A68), _hex(0x275A55), _hex(0x86AE7C)
SKIN, FLESH, HONEY = _hex(0xFF7F66), _hex(0xB32645), _hex(0xFFC45E)
PLUM, BUTTER, BONE = _hex(0x7B3F78), _hex(0xF6DFA0), _hex(0xEFE6D2)
SLATE, SLATE_DARK, WATER = _hex(0x6E8494), _hex(0x45596B), _hex(0x69D2D6)
LEAF, NIGHT, HAZE = _hex(0xB7C94B), _hex(0x1F3440), _hex(0xF3C7A2)
WHITE = V((1, 1, 1))
SHADE = V((0.34, 0.25, 0.40))  # crevices fall towards warm violet, never grey


def clamp(x, a=0.0, b=1.0):
    return max(a, min(b, x))


def mix(a, b, t):
    return a + (b - a) * clamp(t)


def smooth(a, b, x):
    t = clamp((x - a) / (b - a))
    return t * t * (3 - 2 * t)


def tone(c, glow=0.0, mult=1.0):
    return (c * mult, glow)


def nz(p, f=1.0, s=0.0):
    return noise.noise(V((p.x * f + s, p.y * f + s * 1.7, p.z * f - s)))


def curve(pts, t):
    """Catmull-Rom through pts, t in 0..1."""
    n = len(pts) - 1
    x = clamp(t) * n
    i = min(int(x), n - 1)
    f = x - i
    p = [V(pts[max(0, min(n, i + k))]) for k in (-1, 0, 1, 2)]
    return 0.5 * (2 * p[1] + (p[2] - p[0]) * f + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * f * f
                  + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * f ** 3)


def scatter(i, n, seed=0.0):
    y = 1 - (i + 0.5) * 2 / n
    a, r = i * 2.39996 + seed, math.sqrt(1 - y * y)
    return V((math.cos(a) * r, y, math.sin(a) * r))


class Kit:
    """Collects closed parts. A colour is (rgb, glow), or a function of (point, t along the part)."""

    def __init__(self):
        self.verts, self.faces, self.cols = [], [], []

    def _add(self, verts, faces, ts, color):
        base = len(self.verts)
        self.verts += verts
        self.faces += [tuple(i + base for i in f) for f in faces]
        self.cols += [color(p, t) if callable(color) else color for p, t in zip(verts, ts)]

    def loft(self, rings, start, end, color):
        """Skin over rings of points, closed by one point at each end."""
        n, m = len(rings[0]), len(rings)
        verts, ts = [V(start)], [0.0]
        for i, ring in enumerate(rings):
            verts += ring
            ts += [i / (m - 1)] * n
        verts.append(V(end))
        ts.append(1.0)
        last = len(verts) - 1
        faces = []
        for s in range(n):
            q = (s + 1) % n
            faces.append((0, 1 + q, 1 + s))
            faces.append((last, 1 + (m - 1) * n + s, 1 + (m - 1) * n + q))
            for r in range(m - 1):
                a, b = 1 + r * n, 1 + (r + 1) * n
                faces.append((a + s, a + q, b + q, b + s))
        self._add(verts, faces, ts, color)

    def rev(self, profile, segs, color, warp=None, rings=None, spin=0.0):
        """Spin a (radius, height) profile; the first and last points should have radius 0."""
        warp = warp or (lambda p: p)
        pts = [V(p) for p in profile]
        if rings:
            pts = [curve(profile, i / (rings + 1)) for i in range(rings + 2)]
        loops = [[warp(V((math.cos(a) * r.x, r.y, math.sin(a) * r.x)))
                  for a in (s * TAU / segs + spin for s in range(segs))] for r in pts[1:-1]]
        self.loft(loops, warp(V((0, pts[0].y, 0))), warp(V((0, pts[-1].y, 0))), color)

    def ball(self, at, size, color, segs=8, rings=4, warp=None, rot=None):
        at = V(at)
        size = V((size,) * 3) if isinstance(size, (int, float)) else V(size)

        def place(p):
            p = V((p.x * size.x, p.y * size.y, p.z * size.z))
            if rot:
                p = rot @ p
            p = at + p
            return warp(p) if warp else p
        self.rev([(math.sin(i * math.pi / (rings + 1)), -math.cos(i * math.pi / (rings + 1)))
                  for i in range(rings + 2)], segs, color, place)

    def tube(self, path, radius, color, steps=6, sides=5, hint=None, cap=0.6):
        """radius(t) is a number, or (width, height) where height points along hint."""
        rings, hint = [], V(hint) if hint else None
        ends = []
        side = None
        for i in range(steps + 1):
            t = i / steps
            p = V(path(t))
            d = (V(path(min(1, t + 0.01))) - V(path(max(0, t - 0.01)))).normalized()
            if hint:
                side = d.cross(hint).normalized()
            elif side is None:
                side = d.cross(UP if abs(d.y) < 0.9 else V((1, 0, 0))).normalized()
            else:
                side = (side - d * side.dot(d)).normalized()
            up = side.cross(d).normalized()
            r = radius(t)
            w, h = r if isinstance(r, tuple) else (r, r)
            rings.append([p + side * math.cos(a) * w + up * math.sin(a) * h
                          for a in (s * TAU / sides for s in range(sides))])
            if i in (0, steps):
                ends.append(p + d * (min(w, h) * cap * (1 if i else -1)))
        self.loft(rings, ends[0], ends[1], color)

    def ico(self, subdiv, color, warp):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1)
        bm.verts.index_update()
        vs = [warp(v.co.copy()) for v in bm.verts]
        self._add(vs, [tuple(v.index for v in f.verts) for f in bm.faces], [0.0] * len(vs), color)
        bm.free()

    def hit(self, origin, direction):
        """Where a ray from outside meets what has been built so far."""
        tree = BVHTree.FromPolygons(self.verts, self.faces)
        d = V(direction).normalized()
        p, n, _, _ = tree.ray_cast(V(origin), d)
        if p is None:
            raise ValueError(f"nothing at {origin} {direction}")
        return p, (n if n.dot(d) < 0 else -n)

    def front(self, x, y):
        return self.hit((x, y, 5), (0, 0, -1))

    def stroke(self, pts, r, color, steps=6, sides=4, lift=0.3):
        """A line drawn on the front of the model through (x, y) points."""
        tree = BVHTree.FromPolygons(self.verts, self.faces)

        def on(t):
            c = curve(pts, t)
            p = tree.ray_cast(V((c.x, c.y, 5)), V((0, 0, -1)))[0]
            return p + V((0, 0, r * lift))
        line = [on(i / steps) for i in range(steps + 1)]
        self.tube(lambda t: curve(line, t), lambda t: r * (0.45 + 0.55 * math.sin(math.pi * t)), color, steps, sides)

    def eye(self, x, y, r, glint=True):
        p, n = self.front(x, y)
        self.ball(p, (r, r * 1.15, r * 0.7), tone(NIGHT, 0, 0.45), 8, 4)
        if glint:
            self.ball(p + V((r * 0.3, r * 0.45, r * 0.55)), r * 0.3, tone(WHITE, 0.5), 5, 2)

    def bake(self, name, sharp=50, ao=0.5, reach=0.7):
        """Paint soft shading into the colours and make the object."""
        bm = bmesh.new()
        vs = [bm.verts.new((-p.x, -p.z, p.y)) for p in self.verts]
        for f in self.faces:
            bm.faces.new([vs[i] for i in f])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bm.normal_update()
        tree = BVHTree.FromBMesh(bm)
        rays = [scatter(i, 40) for i in range(40)]
        lo = min(v.co.z for v in bm.verts)
        hi = max(v.co.z for v in bm.verts)
        cols = []
        for v, (rgb, glow) in zip(bm.verts, self.cols):
            n = v.normal
            o = v.co + n * 0.015
            open_, total = 0.0, 0.0
            for r in rays:
                w = r.dot(n)
                if w <= 0.05:
                    continue
                total += w
                d = tree.ray_cast(o, r, reach)[3]
                open_ += w * (1 if d is None else (d / reach) * 0.8)
            light = 1 - ao + ao * (open_ / max(total, 1e-6))
            light *= 0.88 + 0.12 * n.z
            light *= 0.84 + 0.16 * (v.co.z - lo) / (hi - lo)
            light = mix(light, 1.0, glow)
            c = V([rgb[k] * (SHADE[k] + (1 - SHADE[k]) * light) * (0.55 + 0.45 * light) for k in range(3)])
            if n.z > 0:
                c *= 1 + 0.10 * n.z
            cols.append((clamp(c.x), clamp(c.y), clamp(c.z), clamp(glow)))
        me = bpy.data.meshes.new(name)
        bm.to_mesh(me)
        bm.free()
        me.shade_smooth()
        me.set_sharp_from_angle(angle=math.radians(sharp))
        attr = me.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
        for loop in me.loops:
            attr.data[loop.index].color = cols[loop.vertex_index]
        me.materials.append(material())
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def material():
    """Preview material: painted colour, with alpha as emission."""
    m = bpy.data.materials.get("Gut")
    if m:
        return m
    m = bpy.data.materials.new("Gut")
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    a = nt.nodes.new("ShaderNodeVertexColor")
    a.layer_name = "Col"
    nt.links.new(a.outputs["Color"], b.inputs["Base Color"])
    nt.links.new(a.outputs["Color"], b.inputs["Emission Color"])
    nt.links.new(a.outputs["Alpha"], b.inputs["Emission Strength"])
    b.inputs["Roughness"].default_value = 0.75
    return m


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
        bake_space_transform=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', global_scale=1.0,
        mesh_smooth_type='OFF', colors_type='LINEAR', use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False)
