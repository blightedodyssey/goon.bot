"""The sleeping beast on the horizon, the towering grass, and the seedling. Same rules as models.py."""
import math
import os
import random
import bpy
import numpy as np
from mathutils import Matrix, Quaternion
from common import *
from common import _hex

sin, cos, pi = math.sin, math.cos, math.pi

# Look.cs moved on to the dusk palette; common.py still has the first one.
MOSS, MOSS_DEEP, MOSS_PALE = _hex(0x3B6B52), _hex(0x1F4244), _hex(0x77995F)
CORAL, VIOLET = _hex(0xE07BC0), _hex(0x4C4A8C)
CRACK = _hex(0xFF9A6A)


# ---------------------------------------------------------------- beast

def ellipsoid(P, at, size, turn=0.0, tilt=0.0):
    """Distance to an ellipsoid turned about Y, then tilted in its own XY plane."""
    R = np.array(Matrix.Rotation(turn, 3, 'Y') @ Matrix.Rotation(tilt, 3, 'Z'))
    q = (P - np.array(at)) @ R
    size = np.array(size)
    a = np.linalg.norm(q / size, axis=-1)
    b = np.linalg.norm(q / size ** 2, axis=-1)
    return a * (a - 1) / np.maximum(b, 1e-6)


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def nets(F, lo, step):
    """Surface nets: one vertex per cell the surface crosses, one quad per crossed grid edge."""
    inside = F < 0
    idx = np.array([(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)])
    nx, ny, nz_ = F.shape
    total, count = np.zeros((nx - 1, ny - 1, nz_ - 1, 3)), np.zeros((nx - 1, ny - 1, nz_ - 1))

    def part(A, c):
        return A[c[0]:nx - 1 + c[0], c[1]:ny - 1 + c[1], c[2]:nz_ - 1 + c[2]]
    for a in idx:
        for axis in range(3):
            if a[axis]:
                continue
            b = a.copy()
            b[axis] = 1
            fa, fb = part(F, a), part(F, b)
            cross = part(inside, a) != part(inside, b)
            t = np.where(cross, fa / np.where(cross, fa - fb, 1), 0)
            total += np.where(cross[..., None], a + (b - a) * t[..., None], 0)
            count += cross
    cells = np.argwhere(count > 0)
    ids = np.full(count.shape, -1)
    ids[tuple(cells.T)] = np.arange(len(cells))
    verts = (cells + (total[tuple(cells.T)] / count[tuple(cells.T)][:, None])) * step + lo
    faces = []
    for axis in range(3):
        u, w = (axis + 1) % 3, (axis + 2) % 3
        d = np.eye(3, dtype=int)
        hi = [slice(None)] * 3
        lo_ = [slice(None)] * 3
        hi[axis], lo_[axis] = slice(1, None), slice(None, -1)
        for e in np.argwhere(inside[tuple(hi)] != inside[tuple(lo_)]):
            quad = [e, e - d[u], e - d[u] - d[w], e - d[w]]
            if all((q >= 0).all() for q in quad):
                f = [int(ids[tuple(q)]) for q in quad]
                if min(f) >= 0:
                    faces.append(f if inside[tuple(e)] else f[::-1])
    return verts, faces


EYE = V((-30.5, 11.6, -12.5))
LID = [(-35.6, 12.4), (-33.4, 10.3), (-30.4, 9.5), (-27.4, 10.3), (-25.0, 12.6)]
MOUTH = [(-55.5, 3.6), (-50, 3.1), (-44, 3.5), (-38, 3.4), (-33.5, 4.8), (-31.8, 6.6)]
CRACKS = [[(-15, 16), (-12.5, 12.5), (-13.5, 9), (-10.5, 5)], [(2, 21), (4, 16.5), (1.5, 12), (4.5, 7)],
          [(4, 16.5), (8, 14), (9, 10.5)], [(17, 18), (16, 13.5), (19, 9.5), (17.5, 5)], [(19, 9.5), (23, 7.5)],
          [(31, 15), (33, 11), (31, 7), (33.5, 3.5)], [(46, 7.5), (45, 4.5), (47, 2)], [(-21, 20), (-20, 16.5), (-22, 14)]]


def beast(_):
    lo, hi, step = np.array([-63.0, -2, -18]), np.array([63.0, 30, 18]), 0.55
    axes = [np.arange(lo[i], hi[i], step) for i in range(3)]
    P = np.stack(np.meshgrid(*axes, indexing='ij'), -1)
    parts = [  # centre, radii, turn, tilt, softness
        ((-26, 9, -3), (12, 10, 9.5), 0.15, 0, 4),            # skull
        ((-41, 6.2, -6.5), (13, 6.6, 7), 0.15, 0.10, 6),      # long muzzle
        ((-52.5, 5.9, -8), (6, 5.6, 6.4), 0, 0, 4),           # heavy soft nose
        ((-33, 3.6, -7.5), (11, 4, 7), 0.1, 0, 4),            # jowl
        ((-31, 16.2, -7.5), (7, 2.6, 4), 0.15, 0.16, 3.5),    # brow
        ((-9, 11, 2), (15, 11, 10), 0, -0.1, 7),              # neck
        ((3, 12.5, 2), (13.5, 13, 10.5), 0, 0, 7),            # shoulder
        ((15, 10, 3.5), (15, 11.5, 10), 0, 0, 6),             # back
        ((29, 8.5, 2), (12, 12, 11), 0, 0, 6),                # hip
        ((43, 4.5, 4), (14, 7, 8.5), 0, 0, 7),                # hills
        ((51, 2, 2), (9, 4.4, 7), 0, 0, 6),
        ((-1, 4, -9), (8.5, 6.5, 4.5), 0.2, 0.25, 4),         # folded foreleg
        ((-12, 2.4, -12), (8, 2.9, 3.2), 0.05, 0, 3),
        ((31, 3.2, -9), (8, 4.2, 4.2), 0, 0, 4),              # hind foot
    ]
    parts += [((-19.5 + 0.2 * i, 2.0, -14.2 + 2.1 * i), (2.5, 2.1, 1.25), 0, 0, 0.8) for i in range(3)]  # toes
    D = None
    for at, size, turn, tilt, k in parts:
        d = ellipsoid(P, at, size, turn, tilt)
        D = d if D is None else smin(D, d, k)
    D = -smin(-D, ellipsoid(P, EYE + V((0.2, 0.2, -1.5)), (7.2, 5, 3.4), 0.15), 2)             # socket
    D = smin(D, ellipsoid(P, EYE + V((0.2, -0.3, 2.6)), (5.2, 4.2, 4.0), 0.15), 0.8)           # closed lid
    D = smin(D, ellipsoid(P, (-16.5, 13.2, -9.2), (3.6, 8.2, 1.9), 0.5, 0.42), 1.0)            # folded ear
    D = -smin(-D, ellipsoid(P, (-53.6, 7.2, -14.4), (2.1, 1.25, 2.0), 0, 0.45), 0.8)           # nostril
    D = np.maximum(D, -P[..., 1])
    vs, faces = nets(D, lo, step)

    me = bpy.data.meshes.new("tmp")
    me.from_pydata([tuple(v) for v in vs], [], faces)
    me.update()
    normals = [v.normal.copy() for v in me.vertices]
    weight = []
    for v, n in zip(me.vertices, normals):  # the further back, the more it is just mountains
        p = v.co
        wild = smooth(-14, 6, p.x) * smooth(0.5, 5, p.y)
        ridge = 1 - 2 * abs(nz(V((p.x * 0.19, p.y * 0.05, p.z * 0.13)), 1, 4))
        fine = 1 - 2 * abs(nz(V((p.x * 0.42, p.y * 0.16, p.z * 0.35)), 1, 9))
        crest = smooth(9, 17, p.y)
        push = wild * (2.3 * (ridge - 0.62) * (1 + 0.7 * crest) + 0.9 * (fine - 0.6))
        push += 0.35 * (1 - wild) * nz(p, 0.35, 2) * smooth(4, 7, (p - EYE).length)
        v.co = p + n * push
        v.co.y += wild * crest * 3.2 * max(0, ridge - 0.45)
        if p.y < 0.3:
            v.co.y = 0
        face = 1 - smooth(-20, -8, p.x)
        weight.append(clamp(0.25 + 0.45 * smooth(-0.3, 0.5, -n.z) + 0.5 * face * smooth(0, 0.4, -n.z)
                            + 0.4 * (1 - smooth(5, 9, (p - EYE).length))))
    lo_, hi_ = [[f(v.co[i] for v in me.vertices) for i in range(3)] for f in (min, max)]
    for v in me.vertices:
        v.co = V((-60 + 120 * (v.co.x - lo_[0]) / (hi_[0] - lo_[0]), 25.6 * v.co.y / hi_[1], v.co.z))

    ob = bpy.data.objects.new("tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    g = ob.vertex_groups.new(name="keep")
    for i, w in enumerate(weight):
        g.add([i], w, 'REPLACE')
    m = ob.modifiers.new("d", 'DECIMATE')
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    m.ratio, m.vertex_group, m.invert_vertex_group, m.vertex_group_factor = 4700 / tris, "keep", True, 1.5
    low = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    norm = {tuple(round(c, 3) for c in v.co): v.normal.copy() for v in low.vertices}

    def paint(p, _):
        n = norm[tuple(round(c, 3) for c in p)]
        wild = smooth(-16, 2, p.x)
        hide = mix(mix(SLATE_DARK, PLUM, 0.35), mix(SLATE, CORAL, 0.18), 0.45 + 0.9 * nz(p, 0.16, 3))
        hide = mix(hide, mix(SLATE, BONE, 0.3), 0.6 * (1 - smooth(-54, -40, p.x)))  # paler nose
        green = mix(MOSS, MOSS_PALE, smooth(8, 24, p.y) * 0.6 + 0.9 * nz(p, 0.2, 7))
        c = mix(hide, green, smooth(0.15, 0.65, n.y + 0.55 * nz(p, 0.22, 1) + 0.15 * wild) * (0.55 + 0.45 * wild))
        c = mix(c, MOSS_DEEP, 0.6 * (1 - smooth(0, 5, p.y)))
        e = V(((p.x - EYE.x) / 5.4, (p.y - EYE.y) / 4.4, 0)).length
        if p.z < -4:
            c = mix(c, mix(SLATE, CORAL, 0.35) * 1.15, 1 - smooth(0.75, 1.0, e))
            c = mix(c, NIGHT, 0.65 * smooth(0.8, 1.05, e) * (1 - smooth(1.15, 1.6, e)))
            nose = V(((p.x + 53.6) / 2.3, (p.y - 7.2) / 1.5, 0)).length
            c = mix(c, NIGHT * 0.3, 1 - smooth(0.75, 1.25, nose))
        return tone(c)
    k = World()
    k._add([v.co.copy() for v in low.vertices], [tuple(p.vertices) for p in low.polygons], [0.0] * len(low.vertices), paint)
    bpy.data.objects.remove(ob)
    tree = BVHTree.FromPolygons(k.verts, k.faces)

    def line(pts, r, color, steps, sides=3, lift=0.0):
        on = []
        for i in range(steps + 1):
            c = curve([(*p, 0) for p in pts], i / steps)
            h = tree.ray_cast(V((c.x, c.y, -60)), V((0, 0, 1)))[0]
            if h:
                on.append(h - V((0, 0, r * lift)))
        if len(on) < 3:
            return
        k.tube(lambda t: curve(on, t), lambda t: r * (0.35 + 0.65 * sin(pi * t)), color, steps, sides)
    dark = tone(NIGHT, 0, 0.35)
    line(LID, 0.5, dark, 12, 4, 0.2)
    line([(-37.5, 14.2), (-34, 16.0), (-30, 16.4), (-26, 15.6), (-23.6, 13.4)], 0.42, tone(mix(SLATE_DARK, NIGHT, 0.5)), 10, 4)
    for x, y, dx in ((-34.2, 10.8, -1.3), (-32.2, 9.8, -0.8), (-30.2, 9.5, -0.1), (-28.3, 9.9, 0.7), (-26.5, 11.0, 1.3)):
        line([(x, y), (x + dx * 0.5, y - 1.2), (x + dx, y - 1.9)], 0.26, dark, 2, 3, 0.5)
    line(MOUTH, 0.42, dark, 14, 4)
    for i, c in enumerate(CRACKS):
        line(c, 0.34, tone(mix(CRACK, NIGHT, 0.55), 0.06 + 0.03 * (i % 4)), 7, 3)

    rnd, trees = random.Random(5), 0
    while trees < 42:  # tiny round trees, only there to say how big this is
        x, z = rnd.uniform(-12, 56), rnd.uniform(-13, 4)
        p, n, _, _ = tree.ray_cast(V((x, 60, z)), V((0, -1, 0)))
        if p is None or abs(n.y) < 0.6 or nz(p, 0.13, 8) < -0.05:
            continue
        s = rnd.uniform(0.55, 1.05)
        k.ball(p + V((0, s * 0.8, 0)), (s, s * 1.35, s), lambda q, t: tone(mix(MOSS_DEEP, MOSS, t)), 5, 2)
        trees += 1
    return k


# ---------------------------------------------------------------- grass and seedling

class World(Kit):
    """Kit with optional uv.y and normals per vertex; those models skip the baked shading."""

    def __init__(self, reach=8.0):
        super().__init__()
        self.reach, self.v, self.n = reach, [], []

    def tag(self, v, n):
        """Give every vertex added since the last call a uv height and a normal."""
        for p in self.verts[len(self.v):]:
            self.v.append(v)
            self.n.append(n(p).normalized())

    def bake(self, name):
        if not self.v:
            return super().bake(name, sharp=75, ao=0.6, reach=self.reach)
        me = bpy.data.meshes.new(name)
        flip = lambda p: (-p.x, -p.z, p.y)
        # The axis change mirrors, so the winding turns over too.
        tris = [t for f in self.faces for t in ((f[0], f[i + 1], f[i]) for i in range(1, len(f) - 1))]
        me.from_pydata([flip(p) for p in self.verts], [], tris)
        me.shade_smooth()
        uv = me.uv_layers.new(name="UVMap")
        attr = me.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
        for loop in me.loops:
            i = loop.vertex_index
            rgb, glow = self.cols[i]
            uv.data[loop.index].uv = (0.5, self.v[i])
            attr.data[loop.index].color = (*[clamp(c) for c in rgb], glow)
        me.normals_split_custom_set_from_vertices([flip(n) for n in self.n])
        me.materials.append(material())
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def grass_tall(v):
    k, rnd = World(), random.Random(20 + v)
    n, top = [(7, 4.6), (9, 3.6), (6, 5.0), (8, 4.2)][v]
    drops = 0
    for b in range(n):
        a = b * 2.39996 + v + rnd.uniform(-0.3, 0.3)
        out = polar(a, 1)
        root = out * (0.10 + 0.32 * (b / n) ** 0.5)
        tall = top * (1 - 0.45 * (b / (n - 1))) * rnd.uniform(0.94, 1.0)
        droop = b % 3 == 1 or (v == 2 and b == 0)
        lean = rnd.uniform(0.35, 0.6) * tall * (0.3 if b == 0 and not droop else 0.55)
        if droop:
            path = [root, root + out * lean * 0.25 + UP * tall * 0.5, root + out * lean * 0.85 + UP * tall * 0.9,
                    root + out * (lean * 1.4 + 0.25) + UP * tall * 0.97, root + out * (lean * 1.8 + 0.6) + UP * tall * 0.74]
        else:
            path = [root, root + out * lean * 0.12 + UP * tall * 0.36, root + out * lean * 0.45 + UP * tall * 0.72, root + out * lean + UP * tall]
        segs = 6 if droop else 5
        wide = rnd.uniform(0.15, 0.2) * (0.75 + tall / 12)
        twist = rnd.uniform(-0.5, 0.5)
        rim = mix(CORAL, VIOLET, rnd.random() * 0.7)
        shade = rnd.uniform(0.8, 1.15)
        verts, cols, norms, vs = [], [], [], []
        for i in range(segs + 1):
            t = i / segs
            p = curve(path, t)
            d = (curve(path, min(1, t + 0.02)) - curve(path, max(0, t - 0.02))).normalized()
            side = Quaternion(d, twist * t) @ out.cross(UP).normalized()
            face = side.cross(d).normalized()
            if face.y < 0:
                face = -face
            w = wide * (0.62 + 0.38 * sin(pi * min(1, t * 1.5))) * (1 - t ** 2.6)
            mid = mix(MOSS_DEEP * 0.3, mix(MOSS, _hex(0xB7C94B), 0.22), smooth(0.0, 0.8, t)) * shade
            edge = mix(mid * 0.85, rim, 0.38 * smooth(0.35, 1.0, t))
            row = [(p, mid * 1.15)] if i == segs else [(p - side * w, edge), (p - face * w * 0.45, mid * 0.7), (p + side * w, edge)]
            for j, (q, c) in enumerate(row):
                verts.append(q)
                cols.append(c)
                tilt = side * (0.45 * (j - 1)) if len(row) == 3 else V((0, 0, 0))
                norms.append((face - tilt + UP * 0.5).normalized())
                vs.append(t)
        faces = []
        for i in range(segs):
            r = i * 3
            for j in (0, 1):
                faces.append((r + j, r + j + 1, r + 3) if i == segs - 1 else (r + j, r + j + 1, r + j + 4, r + j + 3))
        base = len(k.verts)
        k.verts += verts
        k.faces += [tuple(base + i for i in f) for f in faces]
        k.cols += [(c, 0.0) for c in cols]
        k.v += vs
        k.n += norms
        if droop and drops < 4:
            drops += 1
            tip, r = V(path[-1]), 0.085 + 0.02 * (b % 2)
            at = tip - UP * r * 1.3
            k.rev([(0, -1), (0.85, -0.45), (0.7, 0.35), (0, 1.5)], 6,
                  lambda p, t: tone(mix(WATER, WHITE, 0.35 + 0.4 * t), 0.25), lambda p: at + p * r)
            k.tag(1.0, lambda p: p - at)
    return k


def seedling(_):
    """Thistle fluff with a face. It holds on with two twigs."""
    k = World()
    warm, pale = mix(BONE, _hex(0xC98F8A), 0.45), mix(BONE, WHITE, 0.45)
    k.ball((0, 0, 0), 0.66, tone(warm * 0.8), 10, 5)
    k.tag(0, lambda p: V(p))
    eyes = [V((s * 0.27, 0.10, 0.80)) for s in (-1, 1)]
    rnd = random.Random(3)
    for i in range(215):
        d = scatter(i, 215)
        near = min((d - e.normalized()).length for e in eyes)
        face = smooth(0.22, 0.6, near)
        size = (0.20 + 0.16 * face + rnd.uniform(-0.05, 0.07)) * (0.55 + 0.45 * face)
        side = d.cross(V((0.3, 1, 0.2))).normalized()
        up = side.cross(d)
        sweep = (V((rnd.uniform(-1, 1), rnd.uniform(-1, 0.6), rnd.uniform(-1, 1))) * 0.11 + V((0, -0.05, -0.03)))
        w = 0.085
        ring = [d * 0.6 + (side * cos(a) + up * sin(a)) * w for a in (q * TAU / 3 + i for q in range(3))]
        tip = d * (0.66 + size) + sweep * (0.4 + 0.6 * face)
        base = len(k.verts)
        under = 0.84 + 0.16 * smooth(-0.8, 0.3, d.y)
        k.verts += ring + [tip]
        k.faces += [(base + q, base + 3, base + (q + 1) % 3) for q in range(3)]
        k.cols += [tone(warm * under * 0.85)] * 3 + [tone(pale * under, 0.06)]
        k.tag(0, lambda p: V(p).normalized() + d)
    for e in eyes:
        k.ball(e, (0.115, 0.135, 0.09), tone(NIGHT, 0, 0.25), 8, 4)
        k.tag(0, lambda p: p - e)
        g = e + V((0.035, 0.05, 0.075))
        k.ball(g, 0.036, tone(WHITE, 0.5), 5, 2)
        k.tag(0, lambda p: p - g)
        c = V((e.x * 1.75, -0.08, 0.76))
        k.ball(c, (0.1, 0.06, 0.05), tone(mix(CORAL, _hex(0xFF7F66), 0.5), 0.05), 6, 2)
        k.tag(0, lambda p: p - c)
    smile = [V((-0.07, -0.045, 0.83)), V((0, -0.085, 0.85)), V((0.07, -0.045, 0.83))]
    k.tube(lambda t: curve(smile, t), lambda t: 0.018, tone(NIGHT, 0, 0.3), 3, 3)
    k.tag(0, lambda p: V((0, 0, 1)))
    bark = lambda p, t: tone(mix(mix(PLUM, NIGHT, 0.55), mix(PLUM, _hex(0xC98F8A), 0.4), t))
    for s in (-1, 1):
        arm = [V((s * 0.5, -0.24, 0.5)), V((s * 0.62, -0.25, 0.95)), V((s * 0.5, -0.16, 1.28)), V((s * 0.3, -0.1, 1.45))]
        twigs = [(arm, 0.045, 5, 4)]
        twigs += [([arm[2], arm[2] + V((-s * x, y, z))], 0.026, 1, 3) for x, y, z in ((0.02, 0.17, 0.14), (0.04, -0.13, 0.16))]
        for pts, r, steps, sides in twigs:
            k.tube(lambda t: curve(pts, t), lambda t: r * (1 - 0.55 * t), bark, steps, sides)
            k.tag(0, lambda p: p - min((curve(pts, j / 8) for j in range(9)), key=lambda c: (c - p).length) + UP * 0.01)
    return k


def polar(a, r, y=0.0):
    return V((cos(a) * r, y, sin(a) * r))


ALL = {"Beast": (beast, 1), "GrassTall": (grass_tall, 4), "Seedling": (seedling, 1)}
BUDGET = {"Beast": 7000, "GrassTall": 260, "Seedling": 1200}


# ---------------------------------------------------------------- preview

def sheet(objs, path):
    """Top: roughly what the player sees. Bottom: each small model side by side."""
    sc = bpy.context.scene
    for m in list(bpy.data.materials):
        bpy.data.materials.remove(m)
    for o in objs:
        o.data.materials.clear()
        o.data.materials.append(material())
    by = {o.name: o for o in objs}
    sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*mix(CORAL, VIOLET, 0.45), 1)
    bg.inputs[1].default_value = 0.8
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.color, sun.data.angle = 3.5, (1, 0.76, 0.58), 0.1
    sun.rotation_euler = V((0.6, 0.6, 0.55)).to_track_quat('Z', 'Y').to_euler()
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.view_settings.view_transform = 'Standard'
    sc.render.engine = next(e for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT')
                            if e in sc.render.bl_rna.properties['engine'].enum_items)
    bpy.ops.mesh.primitive_plane_add(size=600)
    ground = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    next(n for n in gm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs["Base Color"].default_value = (*MOSS_DEEP, 1)
    ground.data.materials.append(gm)

    def shot(size, file):
        sc.render.resolution_x, sc.render.resolution_y = size
        sc.render.filepath = file
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(file)
        a = np.array(im.pixels[:]).reshape(size[1], size[0], 4)
        os.remove(file)
        return a
    # Camera stands 85 units on the beast's face side (Unity -Z is Blender +Y).
    rnd, extra = random.Random(1), []
    for i in range(46):
        o = by[f"GrassTall_{i % 4}"].copy()
        x, y = rnd.uniform(-22, 22), rnd.uniform(45, 74)
        if abs(x) < 7 and y > 60:
            x += 12 if x > 0 else -12
        o.matrix_world = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(rnd.uniform(0, 6), 4, 'Z') @ by[f"GrassTall_{i % 4}"].matrix_world
        sc.collection.objects.link(o)
        extra.append(o)
    small = [by[f"GrassTall_{i}"] for i in range(4)] + [by["Seedling_0"]]
    for o in small:
        o.hide_render = True
    cam.data.lens, cam.data.clip_end = 26, 500
    cam.location, cam.rotation_euler = (0, 85, 5), (pi / 2 + 0.06, 0, pi)
    top = shot((1800, 800), path + ".a.png")
    for o in extra + [by["Beast_0"]]:
        o.hide_render = True
    ground.hide_render = True
    sun.rotation_euler = V((-0.4, -0.7, 0.6)).to_track_quat('Z', 'Y').to_euler()
    for i, o in enumerate(small):
        o.hide_render = False
        s = 1.35 if i == 4 else 1
        o.matrix_world = Matrix.Translation((i * 3.9 if i < 4 else 15.4, 0, 0 if i < 4 else 2)) @ Matrix.Scale(s, 4) @ Matrix.Rotation(-0.45, 4, 'Z') @ o.matrix_world
    cam.data.type, cam.data.ortho_scale = 'ORTHO', 20
    cam.location, cam.rotation_euler = (7.4, -30, 4.6), (pi / 2 - 0.08, 0, 0)
    low = shot((1800, 560), path + ".b.png")
    im = bpy.data.images.new("sheet", 1800, 1360)
    im.pixels[:] = np.concatenate([low, top]).ravel().tolist()
    im.filepath_raw, im.file_format = path, 'PNG'
    im.save()
