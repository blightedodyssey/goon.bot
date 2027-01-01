"""One function per model. Each returns a Kit in Unity space."""
import math
from mathutils import Quaternion
from common import *
from common import _hex

sin, cos, pi = math.sin, math.cos, math.pi


def polar(a, r, y=0.0):
    return V((cos(a) * r, y, sin(a) * r))


def puffcap(v):
    """A steamed dumpling that grew a leg: pleats, a twisted top, glowing pearls where gills would be."""
    k = Kit()
    pleats, tall, wide = [(7, 1.0, 0.86), (6, 1.35, 0.78), (7, 0.82, 0.95)][v]

    def lean(p):
        return p + V((0.10 * sin((p.y + 1) * 1.6) * (1 - v), 0, 0.05 * sin(p.y * 3)))
    k.rev([(0, -1), (0.3, -0.98), (0.36, -0.86), (0.25, -0.55), (0.21, -0.2), (0.27, 0.08), (0, 0.14)], 8,
          lambda p, t: tone(mix(mix(BUTTER, SKIN, 0.35), BUTTER, t * 2)), lean)
    for i in range(3):
        k.ball(polar(i * TAU / 3 + pi / 2, 0.3, -0.9), (0.16, 0.1, 0.16), tone(mix(BUTTER, SKIN, 0.3)), 6, 2)

    for s in (-1, 1):
        x = lean(V((s * 0.095, -0.45, 0))).x
        k.stroke([(x - 0.045, -0.43), (x, -0.47), (x + 0.045, -0.43)], 0.022, tone(NIGHT, 0, 0.5), 3, 3)

    def pleat(p):
        a, r = math.atan2(p.z, p.x), math.hypot(p.x, p.z)
        h = smooth(0.0, 0.9, p.y)
        a2 = a + h * 0.7
        f = 1 + (0.06 + 0.10 * h) * cos(pleats * a) * smooth(-0.1, 0.2, p.y)
        q = polar(a2, r * f * wide, (p.y * tall) if p.y > 0 else p.y)
        q.y += 0.05 * cos(pleats * a) * smooth(0.5, 1.0, r) * (1 - h)
        if v == 1:  # a drooping nightcap
            b = smooth(0.45, 1.2, p.y)
            q += V((1.0 * b * b + 0.1 * b, -0.5 * b ** 3 + 0.1 * b, 0.35 * b))
        return lean(q)

    def paint(p, t):
        if t < 0.15:
            return tone(mix(BUTTER, SKIN, 0.45), 0.12)
        a = math.atan2(p.z, p.x)
        c = mix(mix(PLUM, SKIN, 0.28), PLUM, smooth(0.2, 0.55, t))
        fold = cos(pleats * (a - 0.7 * smooth(0.0, 0.9, p.y / tall)))
        c = mix(c * (1 + 0.28 * fold), mix(SKIN, BUTTER, 0.4), 0.22 * max(0, fold))
        c = mix(c, mix(SKIN, BUTTER, 0.5), smooth(0.78, 1.0, t))
        c = mix(c, BUTTER, 0.5 * (1 - smooth(0.18, 0.34, t)))
        return tone(c * (1.15 + 0.15 * nz(p, 2.5, v)), 0.3 * smooth(0.95, 1.0, t))
    k.rev([(0, 0.0), (0.5, -0.06), (0.9, -0.04), (1.0, 0.12), (1.03, 0.38), (0.88, 0.68), (0.48, 0.88),
           (0.13, 0.96), (0.27, 1.12), (0, 1.04)], pleats * 4, paint, pleat)
    for i in range(6):
        k.ball(lean(polar(i * TAU / 6, 0.62 * wide, -0.1)), 0.095, tone(HONEY, 0.7), 5, 2)
    if v == 1:
        tip = pleat(V((0, 1.05, 0)))
        k.ball(tip + V((0.05, -0.12, 0)), 0.13, tone(HONEY, 0.9), 7, 3)
    if v == 2:
        at = V((0.62, -0.62, 0.35))
        k.rev([(0, -1), (0.12, -0.99), (0.08, -0.6), (0, -0.58)], 5, tone(BUTTER), lambda p: p + V((at.x, 0, at.z)))
        k.rev([(0, -0.06), (0.24, -0.04), (0.27, 0.08), (0.17, 0.2), (0.05, 0.25), (0.1, 0.32), (0, 0.3)], 8,
              lambda p, t: tone(mix(mix(PLUM, SKIN, 0.25), BUTTER, smooth(0.6, 0.9, t))), lambda p: p + at)
    return k


def pebblet(v):
    """A stone that is pretending to be asleep."""
    k = Kit()
    cuts = [(scatter(i, 9, v * 1.3 + 0.4), 0.80 + 0.07 * sin(i * 5 + v)) for i in range(9)]
    size = [V((1.0, 0.8, 0.9)), V((0.86, 0.92, 0.84)), V((1.0, 0.64, 0.88))][v]
    drop = [0, 0, -0.16][v]

    def stone(p):
        for n, d in cuts:
            over = p.dot(n) - d
            if over > 0:
                p = p - n * over * 0.85
        p = p * (1 + 0.07 * nz(p, 1.6, v * 3 + 1))
        p = V((p.x * size.x, p.y * size.y + drop, p.z * size.z)) * 1.08
        return V((p.x, max(p.y, -0.76), p.z))

    def paint(p, _):
        c = mix(SLATE_DARK, SLATE * 1.25, smooth(-0.7, 0.5, p.y))
        c = mix(c, mix(SLATE, SKIN, 0.35), 0.5 * smooth(0.1, 0.4, nz(p, 1.3, 5 + v)))
        moss = smooth(0.38, 0.6, p.y - drop + 0.35 * nz(p, 2.2, v)) * (0.0 if v == 1 else 1.0)
        return tone(mix(c, MOSS_PALE, moss))
    k.ico(3, paint, stone)
    ink = tone(NIGHT, 0, 0.5)
    y = [0.05, 0.16, -0.16][v]
    for s in (-1, 1):
        x = s * 0.33
        if v == 1 and s == 1:  # caught peeking
            k.eye(x, y, 0.13)
            k.stroke([(x - 0.17, y + 0.12), (x, y + 0.2), (x + 0.17, y + 0.1)], 0.06, tone(SLATE), 5)
        else:
            k.stroke([(x - 0.16, y + 0.03), (x, y - 0.07), (x + 0.16, y + 0.03)], 0.038, ink, 6)
        k.ball(k.front(s * 0.52, y - 0.17)[0], (0.1, 0.06, 0.04), tone(mix(SLATE, SKIN, 0.75)), 6, 2)
    k.stroke([(-0.07, y - 0.17), (0, y - 0.2), (0.07, y - 0.17)], 0.026, ink, 3)
    for s in (-1, 1):
        k.ball((s * 0.33, -0.74, [0.3, 0.26, 0.42][v]), (0.21, 0.13, 0.24), tone(SLATE), 7, 3)
    if v == 0:
        for i in range(3):
            a = i * 2.1
            root, tip = V((0.05, 0.76, 0)), V((0.05 + cos(a) * 0.2, 1.05 + 0.05 * i, sin(a) * 0.18))
            k.tube(lambda t: root.lerp(tip, t), lambda t: (0.02 + 0.07 * sin(pi * t ** 0.8), 0.018),
                   lambda p, t: tone(mix(MOSS, LEAF, t)), 4, 4, hint=(cos(a), 0.4, sin(a)))
    if v == 2:
        k.ball((0.1, 0.55, -0.05), (0.42, 0.28, 0.38), lambda p, t: tone(mix(SLATE, BONE, 0.25 + 0.4 * t)), 9, 4)
        k.ball((0.16, 0.88, -0.02), (0.2, 0.14, 0.18), tone(mix(SLATE, SKIN, 0.3)), 7, 3)
    return k


def dewbead(v):
    """A drop that stood up. The tip curls like a tail."""
    k = Kit()
    curl = [0.34, -0.2, 0.0][v]

    def body(p):
        h = smooth(0.15, 1.05, p.y)
        w = 1 + 0.03 * sin(3 * math.atan2(p.z, p.x) + p.y * 4)
        return V((p.x * w + curl * h * h, p.y - abs(curl) * 0.35 * h ** 3, p.z * w))

    def paint(p, t):
        c = mix(mix(WATER, MOSS_DEEP, 0.55), WATER, smooth(0.05, 0.5, t))
        c = mix(c, mix(WATER, WHITE, 0.35), smooth(0.6, 1.0, t))
        return tone(c, 0.05 + 0.2 * t * t)
    prof = [(0, -0.8), (0.4, -0.79), (0.72, -0.62), (0.86, -0.25), (0.78, 0.12), (0.52, 0.45), (0.27, 0.72), (0.1, 0.94), (0, 1.03)]
    if v == 2:
        prof = [(0, -0.8), (0.5, -0.79), (0.84, -0.6), (0.93, -0.3), (0.8, 0.0), (0.5, 0.2), (0.25, 0.36), (0.1, 0.58), (0, 0.64)]
    k.rev(prof, 16, paint, body, rings=11)
    shine = tone(mix(WATER, WHITE, 0.85), 0.55)
    top = 0.2 if v != 2 else -0.08
    p, n = k.hit((-2, top + 0.5, 2.6), (2, -0.5, -2.6))
    k.ball(p, (0.1, 0.17, 0.05), shine, 8, 3, rot=V((0, 0, 1)).rotation_difference(n))
    p, n = k.hit((-2, top, 2.2), (2, -0.32, -2.2))
    k.ball(p, (0.05, 0.06, 0.03), shine, 6, 2, rot=V((0, 0, 1)).rotation_difference(n))
    bead = lambda p, t: tone(mix(WATER, WHITE, 0.3 * t), 0.08 + 0.15 * t)
    spots = [[(0.75, -0.66, 0.5, 0.16), (-0.8, -0.7, 0.3, 0.11), (0.5, -0.72, 0.8, 0.09)],
             [(0.62, -0.45, 0.45, 0.36), (0.86, -0.7, -0.25, 0.12), (0.62, 0.02, 0.48, 0.1)],
             [(cos(i * TAU / 7) * 0.5, 0.42 + 0.05 * sin(i * 3), sin(i * TAU / 7) * 0.5, 0.085) for i in range(7)]][v]
    for x, y, z, r in spots:
        k.ball((x, y, z), (r, r * 0.95, r), bead, 7, 4 if r > 0.1 else 2)
    if v == 2:
        for i in range(7):
            a = i * TAU / 7
            k.tube(lambda t: polar(a, 0.52 - 0.02 * t, 0.1 + 0.28 * t), lambda t: 0.07 - 0.045 * t, bead, 1, 5)
    return k


def bone(p, t):
    return tone(mix(mix(BONE, SKIN, 0.3), BONE, smooth(0.0, 0.35, t) * (1 - 0.5 * smooth(0.8, 1, t))))


def ribcurl(v):
    """Ribs that curl like a sleeping fern."""
    k = Kit()
    if v == 2:  # a fiddlehead made of vertebrae
        def spiral(t):
            a = -0.9 + t * 8.2
            r = 0.86 * (1 - t) ** 0.8 + 0.1
            return V((cos(a) * r, sin(a) * r * 0.95 + 0.02, 0.16 * sin(t * 3)))
        k.tube(spiral, lambda t: 0.13 * (1 - t * 0.55), tone(mix(BONE, SKIN, 0.5)), 22, 5)
        n = 12
        for i in range(n):
            t = (i / n) ** 0.9 * 0.97
            p, s = spiral(t), 0.235 * (1 - t * 0.62)
            d = (spiral(t + 0.02) - p).normalized()
            k.ball(p, (s, s * 0.8, s * 1.15), lambda q, u, t=t: tone(mix(BONE, mix(BUTTER, SKIN, 0.5), t)), 6, 2,
                   rot=UP.rotation_difference(d))
            if i < 6:
                for z in (-1, 1):
                    out = V((p.x, p.y, 0)).normalized()
                    k.tube(lambda u: p + out * (0.1 * sin(u * pi) - 0.14 * u) + V((0, 0, z * (0.08 + 0.55 * (1 - t) * u))),
                           lambda u: 0.075 - 0.045 * u, bone, 2, 4)
        k.ball(spiral(0.99), 0.1, tone(HONEY, 0.7), 6, 3)
        return k
    ribs = [[(-0.5, 0.75), (0, 1.0), (0.5, 0.75)], [(-0.6, 0.95), (-0.2, 0.84), (0.2, 0.68), (0.55, 0.5)]][v]
    sweep = [3.9, 4.5][v]
    for z, big in ribs:
        def arc(t):
            a = t * sweep - 0.3
            r = big * (1 - 0.28 * t * t)
            return V((cos(a) * r, sin(a) * r - 0.1 - (1 - big) * 0.55, z + 0.1 * sin(t * 3) * (1 if z > 0 else -1)))
        k.tube(arc, lambda t: (0.13 - 0.06 * t + 0.05 * (1 - smooth(0, 0.15, t)), 0.17 - 0.1 * t), bone, 10, 6, hint=(0, 0, 1))
        k.ball(arc(1), 0.11, tone(mix(BONE, SKIN, 0.45)), 6, 3)
    m = 5
    for i in range(m):
        z = -0.72 + 1.44 * i / (m - 1)
        s = 0.19 - (0.02 * i if v else 0.02 * abs(i - 2))
        x = 0.9 if v == 0 else 0.86 - 0.1 * i
        k.ball((x, -0.38, z), (s, s, 0.19), tone(mix(BONE, BUTTER, 0.5)), 6, 2, rot=Quaternion((1, 0, 0), 0.5 * i))
    return k


def thornbud(v):
    """A bud wearing its own fingernails."""
    k = Kit()

    def scale(a, y0, length, width, out, curl, tip=PLUM):
        d = polar(a, 1)
        root = d * out + V((0, y0, 0))

        def path(t):
            return root + d * (0.24 * sin(t * pi * 0.9) + curl * t * t) + UP * length * t
        k.tube(path, lambda t: (width * (0.55 + 0.75 * sin(pi * min(1, t * 0.9 + 0.1))) * (1 - t ** 3) + 0.006, 0.07 * (1 - t) + 0.008),
               lambda p, t: tone(mix(mix(MOSS_DEEP, LEAF, smooth(0, 0.6, t)), tip, smooth(0.66, 0.95, t)), 0.12 * smooth(0.8, 1, t)),
               4 if v == 0 else 5, 6, hint=d)
    if v == 0:  # artichoke
        k.ball((0, -0.1, 0), (0.55, 0.7, 0.55), tone(MOSS), 8, 4)
        for ring, (y, ln, w, out, c) in enumerate([(-0.72, 0.72, 0.36, 0.42, 0.26), (-0.42, 0.85, 0.34, 0.38, 0.1), (-0.05, 0.9, 0.27, 0.24, -0.12)]):
            for i in range(4):
                scale((i + ring * 0.5) * TAU / 4 + 0.35, y, ln, w, out, c)
    elif v == 1:  # round, and grumpy about it
        k.ball((0, -0.05, 0), (0.72, 0.72, 0.72), lambda p, t: tone(mix(MOSS, LEAF, t * 1.2)), 12, 7,
               lambda p: p * (1 + 0.06 * cos(5 * math.atan2(p.z, p.x))))
        for i in range(15):
            d = scatter(i, 15, 0.6)
            if d.z > 0.72:
                continue
            bend = d.cross(UP) * 0.16
            k.tube(lambda t: d * (0.64 + 0.42 * t) + bend * t * t + V((0, -0.05, 0)), lambda t: 0.13 * (1 - t) + 0.006,
                   lambda p, t: tone(mix(LEAF, PLUM, t * 2.2), 0.1 * t), 3, 5)
        for s in (-1, 1):
            k.stroke([(s * 0.1, 0.02), (s * 0.24, 0.08), (s * 0.36, 0.17)], 0.035, tone(NIGHT, 0, 0.5), 4)
        k.stroke([(-0.12, -0.2), (0, -0.15), (0.12, -0.2)], 0.03, tone(NIGHT, 0, 0.5), 4)
    else:  # opening, with something bright inside
        k.ball((0, -0.25, 0), (0.5, 0.55, 0.5), tone(MOSS), 8, 4)
        k.ball((0, 0.22, 0), (0.33, 0.42, 0.33), lambda p, t: tone(mix(FLESH, HONEY, t * 1.3), 0.25 + 0.6 * t), 9, 5)
        for i in range(6):
            scale(i * TAU / 6, -0.66, 1.2, 0.3, 0.38, 0.28)
        for i in range(5):
            a = (i + 0.5) * TAU / 5
            k.tube(lambda t: polar(a, 0.4 - 0.1 * t * t, 0.0 + 0.78 * t), lambda t: 0.075 * (1 - t) + 0.008,
                   lambda p, t: tone(mix(SKIN, BUTTER, t), 0.1), 3, 5)
    return k


def glowgrub(v):
    """A custard-filled night light with opinions."""
    k = Kit()
    spine = [[(0, -0.28, 0.72), (0, -0.33, 0.25), (0, -0.4, -0.25), (0, -0.42, -0.65), (0, -0.25, -0.95)],
             [(0, 0.25, 0.45), (0, -0.12, 0.28), (0, -0.44, -0.08), (0, -0.46, -0.55), (0, -0.25, -0.9)],
             [(0, -0.22, 0.5), (0, -0.24, 0.15), (0, -0.28, -0.2), (0, -0.34, -0.5), (0, -0.3, -0.75)]][v]
    fat = [(0.5, 0.44, 0.38, 0.3, 0.16), (0.47, 0.38, 0.38, 0.3, 0.16), (0.56, 0.55, 0.52, 0.42, 0.2)][v]
    lumps = [4, 4, 3][v]

    def rad(t):
        i = min(3, int(t * 4))
        f = t * 4 - i
        r = fat[i] + (fat[i + 1] - fat[i]) * f
        return r * (0.86 + 0.16 * abs(sin(pi * (t * lumps + 0.5 / lumps)))) * (0.72 + 0.28 * smooth(0, 0.1, t))

    def paint(p, t):
        band = abs(sin(pi * (t * lumps + 0.5 / lumps)))
        c = mix(mix(HONEY, SKIN, 0.55), mix(HONEY, BUTTER, 0.35), band)
        return tone(c, (0.12 + 0.38 * t) * (0.5 + 0.5 * band))
    k.tube(lambda t: curve(spine, t), rad, paint, 16, 12, hint=UP if v != 1 else (0, 0.7, -0.7), cap=0.35)
    hx, hy, hz = spine[0]
    for s in (-1, 1):
        k.eye(s * 0.2, hy + 0.08, 0.115)
        k.ball(k.front(s * 0.33, hy - 0.08)[0], (0.075, 0.045, 0.03), tone(mix(SKIN, FLESH, 0.25), 0.1), 6, 2)
        root = k.hit((s * 0.16, 3, hz - 0.12), (0, -1, 0))[0] - V((0, 0.03, 0))
        tip = root + V((s * (0.2 + 0.06 * v), [0.5, 0.34, 0.5][v], [0.16, 0.2, 0.0][v]))
        k.tube(lambda t: root.lerp(tip, t) + V((0, 0.1 * sin(pi * t), 0)), lambda t: 0.045 - 0.015 * t, tone(PLUM), 4, 5)
        k.ball(tip, [0.12, 0.1, 0.13][v], tone(HONEY, 1.0), 7, 4)
        feet = [(0.45, 0.05, -0.4), (-0.05, -0.35, -0.62), (0.3, -0.1, -0.45)][v]
        for z in feet:
            k.ball((s * 0.25, -0.72, z), (0.12, 0.1, 0.14), tone(mix(PLUM, SKIN, 0.35)), 6, 3)
        if v == 1:  # tiny hands held up
            k.ball((s * 0.3, -0.12, 0.55), (0.08, 0.08, 0.13), tone(mix(PLUM, SKIN, 0.35)), 6, 2)
    k.stroke([(-0.07, hy - 0.06), (0, hy - 0.1), (0.07, hy - 0.06)], 0.024, tone(NIGHT, 0, 0.5), 4)
    k.ball(V(spine[4]) + V((0, 0.06, -0.08)), [0.2, 0.22, 0.17][v], tone(HONEY, 0.95), 9, 5)
    if v == 2:
        for i in range(5):
            x, z = 0.3 * sin(i * 2.4), 0.25 - 0.2 * i
            p, n = k.hit((x, 3, z), (0, -1, 0))
            k.ball(p, (0.09, 0.03, 0.09), tone(HONEY, 0.9), 6, 2, rot=UP.rotation_difference(n))
    return k


def old_tooth(_):
    """The monument: an enormous molar, half asleep, that has watched everything get eaten."""
    k = Kit()
    face_y = 0.18

    def body(p):
        a, r = math.atan2(p.z, p.x), math.hypot(p.x, p.z)
        a += 0.42 * cos(a)  # crowd the columns round to the face
        sq = (abs(cos(a)) ** 3.2 + abs(sin(a)) ** 3.2) ** (-1 / 3.2)
        r *= mix(1.0, sq, 0.75 * smooth(-0.9, 0.0, p.y))
        corner = abs(sin(2 * a))
        top = smooth(0.45, 0.95, p.y)
        y = p.y + top * (0.24 * corner ** 1.5 * smooth(0.1, 0.45, r) - 0.17 * (1 - smooth(0, 0.35, r)))
        r *= 1 - 0.07 * (1 - corner) * top
        r *= 1 - 0.10 * smooth(0.65, 1.0, 1 - corner) * (1 - smooth(-1.0, -0.35, p.y))  # clefts between the roots
        q = polar(a, r, y)
        q *= 1 + 0.035 * nz(q, 1.7, 2) + 0.02 * nz(q, 4.5, 7)
        q.x += 0.05 * sin(q.y * 1.5 + 0.5)
        chip = V((0.62, 0.68, -0.4)).normalized()  # one cusp broke off long ago
        over = q.dot(chip) - 0.98
        if over > 0:
            q -= chip * over * 0.95
        if q.z > 0.2:  # eye sockets, and a hollow for the mouth
            for s in (-1, 1):
                q.z -= 0.10 * math.exp(-(((q.x - s * 0.3) / 0.17) ** 2 + ((q.y - face_y) / 0.13) ** 2))
            q.z -= 0.09 * math.exp(-((q.x / 0.26) ** 2 + ((q.y + 0.25) / 0.17) ** 2))
        return q

    def stain(q):
        c = mix(mix(SLATE, PLUM, 0.25), mix(BONE, BUTTER, 0.3), smooth(-1.15, 0.1, q.y + 0.25 * nz(q, 2, 3)))
        c = mix(c, mix(BUTTER, SKIN, 0.3), 0.45 * smooth(0.0, 0.5, nz(q, 1.4, 9)))
        return c * (0.94 + 0.16 * nz(q, 5, 4) + 0.05 * sin(q.y * 26 + 3 * nz(q, 2, 1)))

    def paint(q, t):
        c = stain(q)
        c = mix(c, MOSS_PALE * 0.85, 0.95 * smooth(0.72, 0.95, q.y + 0.4 * nz(q, 3, 12) - 0.25 * (q.x - q.z)))
        return tone(c)
    k.rev([(0, -1.1), (0.45, -1.08), (0.60, -0.95), (0.63, -0.65), (0.66, -0.3), (0.72, 0.1), (0.74, 0.45), (0.68, 0.74),
           (0.52, 0.9), (0.28, 0.93), (0, 0.92)], 44, paint, body, rings=25)
    mouth = k.front(0.02, -0.25)[0]  # a cavity: old hunger, still warm
    k.ball(mouth + V((0, 0, -0.01)), (0.21, 0.13, 0.05), tone(mix(PLUM, FLESH, 0.35), 0, 0.45), 14, 3)
    k.ball(mouth + V((0, -0.035, 0.012)), (0.155, 0.075, 0.045), tone(mix(HONEY, SKIN, 0.3), 0.7), 12, 3)
    for x in (-0.07, 0.06):
        k.ball(mouth + V((x, 0.085, 0.035)), (0.05, 0.06, 0.03), tone(BONE), 6, 2)
    for s in (-1, 1):  # heavy lids, and a sliver of eye still awake under each
        x = s * 0.3 + 0.02
        p, _n = k.front(x, face_y)
        k.ball(p + V((0, -0.02, -0.02)), (0.13, 0.10, 0.09), tone(HONEY, 0.6), 10, 5)
        k.ball(p + V((0.01, -0.055, 0.055)), (0.05, 0.055, 0.03), tone(NIGHT, 0, 0.3), 7, 3)
        k.ball(p + V((0, 0.035, 0.0)), (0.165, 0.105, 0.125), lambda q, t: tone(stain(q) * (0.78 + 0.2 * t)), 10, 4,
               rot=Quaternion((0, 0, 1), -s * 0.14))
    dark = tone(mix(SLATE_DARK, PLUM, 0.4), 0, 0.5)
    k.stroke([(0.40, 0.74), (0.33, 0.62), (0.45, 0.5), (0.39, 0.4)], 0.03, dark, 8, 3)
    k.stroke([(0.44, 0.51), (0.53, 0.45), (0.54, 0.36)], 0.018, dark, 4, 3)
    k.stroke([(-0.42, -0.32), (-0.36, -0.45), (-0.45, -0.58)], 0.022, dark, 5, 3)
    for i, (a, ln) in enumerate([(0.75, 0.5), (2.4, 0.42), (3.95, 0.5), (5.5, 0.45)]):  # roots gripping the ground
        d, side = polar(a, 1), polar(a + pi / 2, 1)
        k.tube(lambda t: d * (0.4 + ln * t) + side * 0.1 * sin(t * 4 + i) + V((0, -0.72 - 0.60 * t + 0.14 * sin(t * pi), 0)),
               lambda t: 0.29 * (1 - t) ** 0.8 + 0.045, lambda q, t: tone(mix(stain(q), MOSS, 0.35 * smooth(0.3, 0.9, t))), 7, 9)
    for i in range(6):  # milk teeth that came to listen
        a = 0.35 + i * 1.12
        h, w = 0.15 + 0.06 * sin(i * 4.1), 0.085
        at = polar(a, 0.86 + 0.05 * sin(i * 3), -1.2)
        k.rev([(0, 0), (w * 0.8, 0), (w, h * 0.6), (w * 0.95, h), (w * 0.5, h * 1.15), (0, h * 0.98)], 6,
              lambda q, t: tone(mix(mix(BONE, SKIN, 0.35), BONE, t * 1.5)), lambda q: q + at + V((0.15 * q.y, 0, 0)))
    for i in range(7):  # sprouts on the crown
        a = i * 2.4
        x, z = cos(a) * (0.12 + 0.05 * i), sin(a) * (0.12 + 0.05 * i) - 0.05
        p, _n = k.hit((x, 4, z), (0, -1, 0))
        tip = p + V((cos(a) * 0.1, 0.13 + 0.05 * sin(i * 2), sin(a) * 0.1))
        k.tube(lambda t: p.lerp(tip, t) - V((0, 0.02, 0)), lambda t: (0.045 * sin(pi * (0.15 + 0.8 * t)), 0.012),
               lambda q, t: tone(mix(MOSS, LEAF, t)), 2, 4, hint=(cos(a), 0.5, sin(a)))
    return k


def pod(_):
    """Skin stretched over a meal. Somebody in there is looking back."""
    k = Kit()
    win = V((0.0, 0.02))
    bumps = [(scatter(i, 9, 2.2), 0.13 + 0.05 * sin(i * 3)) for i in range(9)]

    def window(p):
        return math.hypot((p.x - win.x) / 0.56, (p.y - win.y) / 0.5) if p.z > 0 else 9

    def body(p):
        d = p.normalized()
        f = 1 + 0.04 * cos(6 * math.atan2(p.z, p.x)) * smooth(0.4, 0.9, abs(p.y))
        if d.z < 0.45:
            for n, h in bumps:
                f += h * math.exp(-((d - n).length / 0.3) ** 2)
        q = V((p.x * f, p.y, p.z * f))
        q.z -= 0.13 * (1 - smooth(0.75, 1.1, window(q)))
        h = smooth(0.85, 1.25, p.y)
        q.x += 0.16 * h * h
        return q

    def paint(p, t):
        w = window(p)
        c = mix(PLUM, SKIN, smooth(0.0, 0.75, t))
        c = mix(c, FLESH, 0.45 * smooth(0.0, 0.4, nz(p, 2.3, 4)))
        c = mix(c, mix(SKIN, BUTTER, 0.4), 0.5 * smooth(0.8, 1.0, t))
        inside = 1 - smooth(0.72, 0.98, w)
        return tone(mix(c, mix(HONEY, SKIN, 0.35 * smooth(0.2, 0.9, w)), inside), 0.5 * inside)
    k.rev([(0, -1), (0.45, -0.97), (0.5, -0.85), (0.82, -0.55), (1.0, 0.0), (0.9, 0.45), (0.56, 0.84), (0.17, 1.0),
           (0.12, 1.08), (0.3, 1.24), (0, 1.16)], 22, paint, body, rings=14)
    # The prisoner: dark shape against the lit membrane, curled, both eyes and hands on the glass.
    shade = tone(mix(FLESH, PLUM, 0.55), 0, 0.75)
    z = k.front(0, 0.05)[0].z
    k.ball((-0.04, 0.10, z - 0.10), (0.25, 0.22, 0.17), shade, 10, 4)
    k.tube(lambda t: curve([(0.02, -0.02, z - 0.1), (0.24, -0.16, z - 0.1), (0.08, -0.32, z - 0.12), (-0.2, -0.25, z - 0.1)], t),
           lambda t: 0.16 - 0.09 * t, shade, 6, 6)
    for s in (-1, 1):
        k.ball((-0.04 + s * 0.095, 0.12, z + 0.045), (0.062, 0.075, 0.035), tone(BUTTER, 0.9), 8, 3)
        k.ball((-0.04 + s * 0.085, 0.105, z + 0.075), (0.03, 0.04, 0.02), tone(NIGHT, 0, 0.3), 5, 2)
    # Lips of skin round the membrane, and cords holding it shut.
    rim = [k.front(win.x + 0.57 * cos(a), win.y + 0.52 * sin(a))[0] for a in (i * TAU / 16 for i in range(16))]
    for h in range(2):
        half = [rim[(i + h * 8) % 16] for i in range(9)]
        k.tube(lambda t: curve(half, t), lambda t: 0.06 + 0.015 * sin(t * 20), tone(mix(PLUM, SKIN, 0.45)), 8, 5)
    for a, b in ((3, 13), (5, 11)):  # held like prison bars
        p, q = rim[a], rim[b]
        k.tube(lambda t: p.lerp(q, t) + V((0.03 * sin(t * 9), 0, 0.17 * sin(pi * t))), lambda t: 0.022 + 0.03 * abs(2 * t - 1) ** 2,
               tone(mix(PLUM, FLESH, 0.4)), 6, 4)
        k.ball(p.lerp(q, 0.52) + V((0, 0, 0.17)), (0.075, 0.06, 0.055), shade, 5, 3)
    for i in range(4):
        a = 0.05 + pi + i * 0.8
        pts = []
        for j in range(7):
            y = -0.78 + j * 0.27
            d = polar(a + 0.12 * sin(j * 1.7 + i), 1)
            pts.append(k.hit(d * 3 + V((0, y, 0)), -d)[0])
        k.tube(lambda t: curve(pts, t), lambda t: 0.045 - 0.02 * t, tone(PLUM, 0, 0.8), 6, 4)
    return k


def rib(_):
    """A rib on the horizon. Same curve as Shapes.Rib: base at the origin, tip over +Z."""
    k = Kit()

    def path(t):
        return V((0.012 * sin(t * 7), sin(t * 2.2), 1 - cos(t * 2.2)))

    def rad(t):
        r = 0.09 + (0.016 - 0.09) * t
        r *= 1 + 0.10 * nz(V((t * 9, 0, 0)), 1, 3) + 0.35 * (1 - smooth(0, 0.09, t))
        for c, d in ((0.36, 0.25), (0.71, 0.3)):  # old bites
            r *= 1 - d * math.exp(-((t - c) / 0.025) ** 2)
        return (r * 0.72, r * 1.15)

    def paint(p, t):
        c = mix(mix(BONE, SLATE, 0.45), BONE, smooth(0.0, 0.45, t))
        c = mix(c, MOSS_PALE, 0.8 * smooth(0.1, 0.5, nz(p, 6, 2)) * (1 - smooth(0.25, 0.6, t)))
        return tone(c * (0.95 + 0.12 * nz(p, 14, 5)))
    k.tube(path, rad, paint, 34, 9, hint=(1, 0, 0))
    for x in (-0.06, 0.06):
        k.ball((x, 0.0, -0.02), (0.075, 0.07, 0.11), tone(mix(BONE, SLATE, 0.4)), 8, 4)
    return k


BELL, MINT, ASH = _hex(0x8C9CFF), _hex(0x86E3B4), _hex(0xB9A6C9)


def tidebell(v):
    """A jellyfish that thinks it is a church bell: a scalloped skirt, a clapper, and a sleepy face."""
    k = Kit()
    folds, flare, tall = [(8, 1.0, 1.0), (6, 0.88, 1.2), (9, 1.08, 0.84)][v]

    def skirt(p):
        a, r = math.atan2(p.z, p.x), math.hypot(p.x, p.z)
        low = 1 - smooth(-0.75, 0.1, p.y)
        r2 = r * flare * (1 + 0.09 * low * cos(folds * a))
        return polar(a, r2, p.y * tall - 0.09 * low * cos(folds * a) + 0.05)

    def paint(p, t):
        a = math.atan2(p.z, p.x)
        rim = 1 - smooth(-0.72, -0.5, p.y / tall)
        c = mix(mix(BELL, PLUM, 0.35), mix(BELL, WHITE, 0.25), smooth(-0.6, 0.9, p.y))
        c = mix(c, WHITE, 0.25 * max(0, cos(folds * a)) * smooth(-0.6, 0.3, p.y))
        return tone(mix(c, BUTTER, 0.75 * rim), 0.1 + 0.45 * rim + 0.15 * smooth(0.5, 1, p.y))
    k.rev([(0, -0.3), (0.5, -0.42), (0.84, -0.68), (0.98, -0.72), (0.9, -0.5), (0.72, -0.1), (0.66, 0.3), (0.5, 0.66),
           (0.24, 0.86), (0, 0.9)], folds * 4, paint, skirt)
    for s_ in (-1, 1):
        y = 0.16 * tall
        k.stroke([(s_ * 0.25 - 0.1, y + 0.03), (s_ * 0.25, y - 0.05), (s_ * 0.25 + 0.1, y + 0.03)], 0.032, tone(NIGHT, 0, 0.5), 4)
        k.ball(k.front(s_ * 0.4, y - 0.14)[0], (0.08, 0.05, 0.03), tone(mix(SKIN, FLESH, 0.2), 0.15), 6, 2)
    k.ball(k.front(0, 0.0)[0], (0.05, 0.065, 0.04), tone(NIGHT, 0, 0.5), 6, 3)
    k.ball((0, -0.68 * tall, 0), (0.2, 0.24, 0.2), tone(HONEY, 0.9), 9, 5)
    for i in range(folds // 2):
        a = i * TAU / (folds // 2) + 0.4
        k.tube(lambda t: polar(a + 0.5 * sin(t * 4 + i), 0.5 - 0.08 * t, -0.45 - 0.55 * t), lambda t: 0.055 - 0.035 * t,
               lambda p, t: tone(mix(BELL, BUTTER, t), 0.2 + 0.5 * t), 7, 5)
    top = 0.9 * tall + 0.05
    k.tube(lambda t: V((0.16 * cos(pi * t), top - 0.04 + 0.2 * sin(pi * t), 0)), lambda t: 0.055, tone(mix(BELL, PLUM, 0.5), 0.1), 8, 6)
    return k


def sneezel(v):
    """Round, mint green, and holding it in. The cheeks say it will not hold for long."""
    k = Kit()
    wide, tall = [(1.0, 0.9), (0.9, 1.02), (1.06, 0.82)][v]

    def body(p):
        q = V((p.x * wide, p.y * tall, p.z * 0.95))
        cheek = math.exp(-((abs(q.x) - 0.5) ** 2 + (q.y + 0.12) ** 2) * 9) * smooth(0.1, 0.7, q.z)
        return q + V((math.copysign(0.14 * cheek, q.x), 0, 0.16 * cheek)) - V((0, 0.08, 0))

    def paint(p, t):
        belly = math.exp(-(p.x ** 2 + (p.y + 0.55) ** 2) * 3) * smooth(0, 0.6, p.z)
        spots = smooth(0.25, 0.5, nz(p, 4.5, v * 3)) * smooth(0.5, -0.2, p.z)
        c = mix(mix(MINT, LEAF, 0.3), mix(MINT, WHITE, 0.3), smooth(-0.6, 0.8, p.y))
        return tone(mix(mix(c, BUTTER, 0.65 * belly), PLUM, 0.4 * spots), 0.06)
    k.rev([(sin(i * pi / 13) * 0.86, -cos(i * pi / 13) * 0.86) for i in range(14)], 22, paint, body)
    nose = k.front(0, 0.02)[0]
    for s_ in (-1, 1):
        # Eyes squeezed shut, the way you do.
        x = s_ * 0.3
        k.stroke([(x - s_ * 0.11, 0.3), (x + s_ * 0.05, 0.2)], 0.034, tone(NIGHT, 0, 0.5), 4)
        k.stroke([(x - s_ * 0.11, 0.12), (x + s_ * 0.05, 0.2)], 0.034, tone(NIGHT, 0, 0.5), 4)
        k.ball(k.front(s_ * 0.55, -0.16)[0], (0.15, 0.1, 0.05), tone(mix(SKIN, FLESH, 0.3), 0.25), 8, 3)
        k.ball((s_ * 0.34, -0.84 * tall, 0.1), (0.2, 0.12, 0.28), tone(mix(MINT, PLUM, 0.5)), 8, 3)
    k.ball(nose + V((0, 0, 0.05)), (0.17, 0.14, 0.17), tone(mix(SKIN, HONEY, 0.3), 0.3), 9, 5)
    for s_ in (-1, 1):
        k.ball(k.front(s_ * 0.06, -0.02)[0], (0.028, 0.035, 0.02), tone(NIGHT, 0, 0.6), 5, 2)
    k.stroke([(-0.12, -0.25), (-0.04, -0.21), (0.04, -0.26), (0.12, -0.22)], 0.026, tone(NIGHT, 0, 0.5), 6)
    # A fuse of a tuft.
    lean = [0.18, -0.24, 0.05][v]
    for i in range(3):
        a = (i - 1) * 0.5 + lean
        base = k.hit((0.1 * (i - 1), 3, 0), (0, -1, 0))[0] - V((0, 0.05, 0))
        tip = base + V((sin(a) * 0.42, cos(a) * (0.5 if i == 1 else 0.34), -0.05))
        k.tube(lambda t: base.lerp(tip, t) + V((0.06 * sin(t * 5), 0, 0)), lambda t: 0.075 * (1 - t) + 0.02,
               lambda p, t: tone(mix(LEAF, HONEY, t), 0.9 * t), 5, 5)
    return k


def hushmoth(v):
    """A plush moth that hopes you have not seen it. Big eyes, and bigger ones on its wings."""
    k = Kit()
    spread, droop = [(1.0, 0.1), (0.86, -0.12), (1.08, 0.28)][v]

    def fur(p, t):
        stripe = 0.5 + 0.5 * sin(t * 26)
        return tone(mix(mix(ASH, PLUM, 0.25), mix(ASH, WHITE, 0.4), stripe), 0.05)
    k.tube(lambda t: V((0, 0.18 - 0.5 * t, 0.32 - 0.8 * t)), lambda t: 0.3 * (0.55 + 0.6 * sin(pi * (0.25 + 0.6 * t))) * (1 + 0.06 * sin(t * 26)),
           fur, 11, 9, cap=0.5)
    k.ball((0, 0.34, 0.45), (0.34, 0.31, 0.3), tone(mix(ASH, WHITE, 0.3), 0.05), 10, 5)
    for i in range(10):
        a = i * TAU / 10
        k.ball((0.24 * cos(a), 0.1 + 0.06 * sin(a), 0.3 + 0.2 * sin(a)), 0.12, tone(mix(WHITE, BUTTER, 0.4), 0.08), 6, 3)
    for s_ in (-1, 1):
        k.eye(s_ * 0.15, 0.36, 0.105)
        k.ball(k.front(s_ * 0.24, 0.24)[0], (0.05, 0.03, 0.02), tone(mix(SKIN, FLESH, 0.2), 0.15), 6, 2)
        root = V((s_ * 0.13, 0.58, 0.45))
        k.tube(lambda t: root + V((s_ * (0.5 * t), 0.5 * t - 0.25 * t * t, 0.1 * t)), lambda t: (0.02 + 0.07 * sin(pi * t), 0.02),
               lambda p, t: tone(mix(PLUM, ASH, t), 0.1), 8, 5, hint=(0, 0, 1))
        # Two wings a side, each a flat leaf with an eye on it.
        for big, (reach, up, back, w) in enumerate([(0.72, -0.42 - droop, -0.42, 0.28), (1.12 * spread, 0.34 - droop, -0.1, 0.44)]):
            base, tip = V((s_ * 0.16, 0.05 + 0.1 * big, 0.05)), V((s_ * reach, up, back))

            def wing(t, base=base, tip=tip):
                return base.lerp(tip, t) + V((0, 0.14 * sin(pi * t), 0))

            def paint(p, t, mid=wing(0.62), w=w, big=big):
                d = (p - mid).length / w
                c = mix(mix(ASH, PLUM, 0.55), ASH, smooth(0, 0.5, t))
                c = mix(c, BUTTER, 0.8 * smooth(0.86, 1.0, t))
                if d < 0.62:
                    c, g = (NIGHT * 0.6, 0) if d < 0.3 else (HONEY, 0.8)
                    return tone(c, g)
                return tone(c, 0.05 + 0.25 * smooth(0.86, 1, t))
            k.tube(wing, lambda t, w=w: (w * (sin(pi * min(1, t * 0.72 + 0.1)) ** 0.8) + 0.02, 0.035), paint, 11, 8, hint=(0, 0.35, 1))
    k.ball((0, -0.36, -0.55), 0.13, tone(HONEY, 0.7), 7, 4)
    return k


ALL = {"Puffcap": (puffcap, 3), "Pebblet": (pebblet, 3), "Dewbead": (dewbead, 3), "Ribcurl": (ribcurl, 3),
       "Thornbud": (thornbud, 3), "Glowgrub": (glowgrub, 3), "OldTooth": (old_tooth, 1), "Pod": (pod, 1), "Rib": (rib, 1),
       "Tidebell": (tidebell, 3), "Sneezel": (sneezel, 3), "Hushmoth": (hushmoth, 3)}
