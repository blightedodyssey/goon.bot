# Where Tooth cut everything down to one size: round chopping stones step up toward the back.
# A bone cleaver waits in a dark slot, and the shelves hold the same bitten blocks.
# door S 0 -18 0
# door E 15.7 -1.6 1.6
# door N 12 18.8 6.6
# heights: 0, 1.6, 3.2, 4.8, 6.6
# trap: the cleaver in the slot. The dark lane and both rows of short stones run the whole way up to the bone.
# once across, south door to the shelf: about 84 m, 14 s at 6 m/s.
LOOK, WIDE = (1, 0, 2.6), 62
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

def stumps(x, y, z, n, skip, axis='x', step=0.55):
    for i in range(n):
        if i in skip: continue
        px, py = (x + i * step, y) if axis == 'x' else (x, y + i * step)
        cyl(px, py, .18, z, z + .4, 'stone', 6)

def portal(x, y, z, face):
    if face in ('N', 'S'):
        box(x - 1.55, x - 1.15, y - .28, y + .28, z, z + 2.65)
        box(x + 1.15, x + 1.55, y - .28, y + .28, z, z + 2.65)
        box(x - 1.55, x + 1.55, y - .28, y + .28, z + 2.65, z + 3.1)
    else:
        box(x - .28, x + .28, y - 1.55, y - 1.15, z, z + 2.65)
        box(x - .28, x + .28, y + 1.15, y + 1.55, z, z + 2.65)
        box(x - .28, x + .28, y - 1.55, y + 1.55, z + 2.65, z + 3.1)

def stone(x, y, r, z, h):
    cyl(x, y, r, z, z + h)
    cyl(x - r * .12, y - r * .1, r * .78, z + h, z + h + .16, 'wood')

# four terraces. the front lip has a bite out of the west corner
box(-10.5, 16, -18, -12, BED, 0)
box(-14, -10.5, -15.4, -12, BED, 0)
box(-14, -1.6, -12, -8, BED, 0)
box(1.6, 16, -12, -8, BED, 0)
flight(-1.6, 1.6, -12, -8, 0, 1.6, 5, '+y')
stone(8.6, -15.05, 2.4, 0, .9)
stumps(7.3, -16.5, .9, 4, (1,), 'x', .5)

box(-8, 16, -8, -3.6, BED, 1.6)
box(-8, 8.4, -3.6, .4, BED, 1.6)
box(11.6, 16, -3.6, .4, BED, 1.6)
flight(8.4, 11.6, -3.6, .4, 1.6, 3.2, 5, '+y')
stone(-5.1, -5.7, 2.0, 1.6, 1.05)
stumps(-6.4, -6.9, 2.65, 4, (2,), 'x', .48)

box(-14, 16, .4, 4.2, BED, 3.2)
box(-14, -4.2, 4.2, 8.2, BED, 3.2)
box(-1, 16, 4.2, 8.2, BED, 3.2)
flight(-4.2, -1, 4.2, 8.2, 3.2, 4.8, 5, '+y')
stone(-9.6, 6.15, 1.75, 3.2, .85)
for i in range(8):
    if i in (2, 5): continue
    box(-12.4 + i * .95, -12.4 + i * .95 + .62, 3.48, 4.12, 3.2, 3.82, 'rib' if i % 2 == 0 else 'wood')
for i in range(7):
    if i in (1, 4): continue
    box(.4 + i * .95, .4 + i * .95 + .62, 3.48, 4.12, 3.2, 3.82, 'wood' if i % 2 else 'rib')

box(-8, 16, 8.2, 11.4, BED, 4.8)
box(-8, 4, 11.4, 15, BED, 4.8)
box(7.2, 16, 11.4, 15, BED, 4.8)
flight(4, 7.2, 11.4, 15, 4.8, 6.6, 6, '+y')
stone(11.4, 12.55, 1.45, 4.8, 1.1)

box(-12, 16, 15, 18.8, BED, 6.6)

# the slot: a dark lane up the east side, stumps on both lips
box(13.65, 15.15, -17.2, -8.05, 0, .07, 'dark')
box(13.65, 15.15, -7.55, .25, 1.6, 1.67, 'dark')
box(13.65, 15.15, .55, 5.05, 3.2, 3.27, 'dark')
box(13.65, 15.15, 15.25, 17.5, 6.6, 6.67, 'dark')
stumps(13.35, -16.6, 0, 10, (3, 4, 8), 'y', .85)
stumps(15.22, -16.6, 0, 10, (2, 7), 'y', .85)
stumps(13.35, -7.2, 1.6, 8, (3, 6), 'y', .85)
stumps(15.22, -6.8, 1.6, 5, (1, 4), 'y', .8)
stumps(13.35, .8, 3.2, 5, (2,), 'y', .8)
stumps(15.22, 8.6, 4.8, 6, (2, 4), 'y', .75)
# cleaver: bitten handle at the far end, a tall thin blade down the slot
box(13.55, 14.1, 13.7, 14.45, 4.8, 8.7, 'rib')
box(14.9, 15.45, 13.7, 14.45, 4.8, 8.7, 'rib')
box(13.55, 15.45, 13.7, 14.45, 8.2, 8.75, 'rib')
box(14.35, 14.8, 8.2, 13.7, 4.8, 6.55, 'rib')
box(14.35, 14.8, 5.15, 8.2, 3.2, 6.55, 'rib')
cyl(14.55, 13.85, .4, 6.35, 7.1, 'seal', 10)

# shelves: every block the same size, bites missing from the row
for i in range(12):
    if i in (2, 3, 7, 8): continue
    box(-9.4 + i * 1.12, -9.4 + i * 1.12 + .7, 17.15, 17.9, 6.6, 7.32, 'rib' if i % 2 == 0 else 'wood')
for i in range(7):
    if i in (1, 4): continue
    box(-3.2 + i * 1.12, -3.2 + i * 1.12 + .7, 16.15, 16.85, 6.6, 7.15, 'stone')
shroom(-8.6, 16.5, 6.6, 1.7, 1.05)
shroom(6.4, 17.4, 6.6, 1.35, .85)
shroom(18.6, 5.5, -5, 8.4, 2.0)

portal(0, -17.55, 0, 'S')
portal(15.7, -1.6, 1.6, 'E')
portal(12, 18.35, 6.6, 'N')
cyl(-6.2, -14.2, .55, 0, .08, 'seal')
cyl(2.2, 2.4, .5, 3.2, 3.28, 'seal')
