# Upper channel full of water on arches, garden and rill underneath.
# Open the sluice and that water drops: the drowned door empties, the bar falls across the walk.
# door W -18 4.6 4.6
# door N -4 16 6.8
# door E 18.9 -10.4 -0.15
# heights: 0 garden, 0.36 rill bridge, 2.4 gallery, 4.6 channel, 6.8 bank
# trap: the sluice. Bone gate, full channel, shaft and the drowned door are all in sight before the wheel. The bar over the walk is up.
# once across, west door along the channel, up to the bank, down the far stair into the garden: about 90 m, 15 s at 6 m/s.
LOOK, WIDE = (1, -1, 2.6), 64
BED = -5
box(-40, 40, -40, 40, -5.35, BED, 'water')

def flight(x0, x1, y0, y1, z0, z1, n, up):
    rise = (z1 - z0) / float(n)
    if up in ('+y', '-y'):
        tread = (y1 - y0) / float(n)
        for i in range(n):
            a, b = (y0 + i * tread, y0 + (i + 1) * tread) if up == '+y' else (y1 - (i + 1) * tread, y1 - i * tread)
            box(x0, x1, a, b, BED, z0 + (i + 1) * rise)
    else:
        tread = (x1 - x0) / float(n)
        for i in range(n):
            a, b = (x0 + i * tread, x0 + (i + 1) * tread) if up == '+x' else (x1 - (i + 1) * tread, x1 - i * tread)
            box(a, b, y0, y1, BED, z0 + (i + 1) * rise)

def stumps(x, y, z, n, skip, axis='x', step=0.58):
    for i in range(n):
        if i in skip: continue
        px, py = (x + i * step, y) if axis == 'x' else (x, y + i * step)
        cyl(px, py, 0.18, z, z + 0.36, 'stone', 6)

def portal(x, y, z, face):
    if face in ('N', 'S'):
        box(x - 1.55, x - 1.15, y - .28, y + .28, z, z + 2.65)
        box(x + 1.15, x + 1.55, y - .28, y + .28, z, z + 2.65)
        box(x - 1.55, x + 1.55, y - .28, y + .28, z + 2.65, z + 3.1)
    else:
        box(x - .28, x + .28, y - 1.55, y - 1.15, z, z + 2.65)
        box(x - .28, x + .28, y + 1.15, y + 1.55, z, z + 2.65)
        box(x - .28, x + .28, y - 1.55, y + 1.55, z + 2.65, z + 3.1)

# garden, a bite out of the front lip, rill cut through, stair bay to the gallery
box(-16, -4.2, -16, -7, BED, 0)
box(-0.6, 12, -16, -7, BED, 0)
box(-4.2, -0.6, -14.3, -7, BED, 0)
box(-16, -11.5, -7, -4.7, BED, 0)
box(9.5, 12, -7, -4.7, BED, 0)
box(-11.5, 9.5, -7, -4.7, BED, -0.42)
box(-11.5, 9.5, -7, -4.7, -0.42, -0.02, 'water')
box(-1.7, 1.7, -7.25, -4.45, 0, .36, 'wood')
box(12, 17.4, -16, -12.6, BED, 0)
box(12, 15.5, -8, -7.2, BED, 0)
box(-16, -2, -4.7, -1.5, BED, 0)
box(-2, 12, -4.7, -2.8, BED, 0)
flight(12, 15, -7.2, -1.5, 0, 2.4, 8, '+y')
# drowned passage: same water as the race, door still under it
box(12, 19.15, -12.6, -8, BED, -.15, 'dark')
box(12, 19.15, -12.6, -8, -.15, 1.15, 'water')
box(17.4, 19.5, -16, -12.6, BED, 0)
box(-13, -6.5, -14.2, -10.2, 0, .42, 'leaf')
box(3.2, 8.5, -14.6, -11.2, 0, .42, 'leaf')
box(-12.2, -6.8, -4.4, -2.9, 0, .42, 'leaf')
box(2.6, 7.2, -4.4, -3.05, 0, .42, 'leaf')
stumps(-14.6, -15.55, 0, 8, (3, 4), 'x', .72)
stumps(-10.6, -7.35, 0, 7, (2, 5), 'x', .62)
for i in range(6):
    if i == 2: continue
    cyl(-10.1 + i * .62, -5.85, .15, -.42, .26, 'stone', 6)
shroom(-11.2, -12.4, 0, 1.25, .78)
shroom(6.2, -13.1, 0, 1.05, .62)
shroom(-9.6, -3.6, 0, .95, .55)

# gallery, curb bitten through, flight cut up to the channel
box(-2, 12, -2.8, -1.5, BED, 2.4)
box(-2, 5, -1.5, 3.2, BED, 2.4)
box(8.2, 15.35, -1.5, 3.2, BED, 2.4)
flight(5, 8.2, -1.5, 3.25, 2.4, 4.6, 7, '+y')
box(-1.4, 1.5, 2.85, 3.15, 2.4, 3.1)
box(2.35, 4.5, 2.85, 3.15, 2.4, 3.1)
stumps(9.1, 2.7, 2.4, 6, (2, 4), 'x', .62)
box(0.4, 3.6, 0.3, 2.1, 2.4, 2.72, 'leaf')

# channel on arches. one arch missing. walk in front, water behind
box(-18, 17.15, 3.25, 5.95, 4.25, 4.6)
box(-18, -14, 5.95, 9.75, 4.25, 4.6)
box(-11, 15.6, 5.95, 9.75, 4.25, 4.6)
flight(-14, -11, 5.95, 9.8, 4.6, 6.8, 7, '+y')
for x in (-16, -12, -8, -4, 0, 3.6, 9.4, 13, 16.85):
    box(x - .4, x + .4, 3.05, 4.3, BED, 4.25)
for x, r in ((-14, 1.7), (-10, 1.62), (-6, 1.58), (1.8, 1.5), (11.2, 1.62)):
    rib(x, 3.55, 2.5, r, 0, .2)
# the missing arch: two stubs that do not meet
stumps(-3.15, 3.48, 4.6, 5, (2,), 'x', .52)
box(-3.6, -2.5, 3.3, 3.95, 3.65, 4.25, 'wood')
box(-1.2, -.1, 3.3, 3.95, 3.65, 4.25, 'wood')
box(-9.2, 15.6, 6.5, 8.65, 4.6, 5.28, 'water')
box(-9.2, 13.2, 6.15, 6.5, 4.6, 5.45)
box(-9.2, 15.4, 8.65, 9.05, 4.6, 5.5)
# sluice gate. the bite lets you see through. a spout runs toward the camera and falls into the door
box(13.3, 13.9, 6.5, 7.2, 4.6, 7.35, 'rib')
box(13.3, 13.9, 7.95, 8.65, 4.6, 7.35, 'rib')
box(13.3, 13.9, 6.5, 8.65, 7.05, 7.5, 'rib')
box(15.6, 17.25, 7.05, 8.15, 4.35, 4.65)
box(15.6, 17.25, 7.05, 8.15, 4.65, 5.28, 'water')
box(17.25, 18.85, -6.4, 8.15, 4.35, 4.65)
box(17.25, 18.85, -6.4, 8.15, 4.65, 5.22, 'water')
box(17.45, 17.9, -4.6, -4.1, BED, 4.35)
box(17.45, 17.9, 1.4, 1.9, BED, 4.35)
rib(17.95, -1.6, 2.72, 1.45, 0, .18)
box(17.25, 18.85, -8, -6.4, 1.15, 5.22, 'water')
# raised bar: the upper walk is open until the wheel drops it
box(14.85, 15.55, 2.75, 3.25, 4.25, 4.6)
box(14.95, 15.4, 2.85, 3.2, 4.6, 7.2, 'rib')
box(14.95, 15.4, 5.95, 6.35, 4.6, 7.2, 'rib')
box(14.85, 15.5, 2.85, 6.35, 6.95, 7.3, 'rib')
w = cyl(0, 0, 1.02, -.11, .11, 'seal', 16)
w.location = (16.05, 2.72, 5.95)
w.rotation_euler.y = math.pi / 2
box(15.6, 16.5, 2.55, 3.25, 4.25, 4.6)
box(15.85, 16.25, 2.7, 3.15, 4.6, 5.95)
stumps(-16.2, 5.7, 4.6, 8, (3, 4), 'x', .7)

# bank, the high way on, parapet bitten open at the door
box(-14, 8, 9.8, 16.6, BED, 6.8)
box(-8.2, -6.2, 15.85, 16.6, 6.8, 7.5)
box(-1.6, 6.2, 15.85, 16.6, 6.8, 7.5)
stumps(-5.8, 15.95, 6.8, 7, (1, 2, 5), 'x', .62)
shroom(-10.2, 14.4, 6.8, 1.7, 1.1)
shroom(4.6, 13.6, 6.8, 1.35, .85)
shroom(2.4, 18.8, -5, 7.4, 1.65)
shroom(-17.5, 8.5, -5, 6.2, 1.4)

portal(-17.55, 4.6, 4.6, 'W')
portal(-4, 16.05, 6.8, 'N')
portal(18.9, -10.4, -.15, 'E')
cyl(-8.4, 4.5, .42, 4.6, 4.68, 'seal')
cyl(2.4, -10.2, .48, 0, .08, 'seal')
