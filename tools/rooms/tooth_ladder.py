# A shaft of ring balconies round a falling stream, five levels.
# Short bridges cross at different angles. You come back from above.
# door S -8 -15.55 0
# door E 13.5 -1.6 3.2
# door N -3.6 17.05 6.4
# heights: 0 court, 1.6 first ring, 3.2 second ring, 4.8 third ring, 6.4 return
# trap: the second ring's near span is missing. Stumps stop on the lip, and the pool shows in the gap before the far bridge.
# once across, about 90 m, 15 s at 6 m/s.
LOOK, WIDE = (0, 1, 2.6), 64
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
        cyl(px, py, .18, z, z + .36, 'stone', 6)

def portal(x, y, z, face):
    if face in ('N', 'S'):
        box(x - 1.55, x - 1.15, y - .28, y + .28, z, z + 2.65)
        box(x + 1.15, x + 1.55, y - .28, y + .28, z, z + 2.65)
        box(x - 1.55, x + 1.55, y - .28, y + .28, z + 2.65, z + 3.1)
    else:
        box(x - .28, x + .28, y - 1.55, y - 1.15, z, z + 2.65)
        box(x - .28, x + .28, y + 1.15, y + 1.55, z, z + 2.65)
        box(x - .28, x + .28, y - 1.55, y + 1.55, z + 2.65, z + 3.1)

# court. the east stair is the way up. a corner is bitten off.
box(-14, 9.4, -16.4, -14.4, BED, 0)
box(-14, 12.2, -14.4, -10.6, BED, 0)
flight(7.2, 10.6, -10.6, -7.0, 0, 1.6, 5, '+y')
stumps(-4.2, -16.05, 0, 8, (3, 4), 'x', .62)
shroom(-11.2, -13.2, 0, 1.1, .65)

# first ring, bridge straight across, east-west
box(-13.4, -1.7, -10.6, -4.8, BED, 1.6)
box(-1.7, 1.7, -8.8, -6.4, BED, 1.6)
box(1.7, 7.2, -10.6, -4.8, BED, 1.6)
box(10.6, 13.4, -10.6, -4.8, BED, 1.6)
box(7.2, 10.6, -7.0, -4.8, BED, 1.6)
box(-2.15, -1.75, -10.3, -8.3, 1.6, 2.05)
box(-2.15, -1.75, -7.5, -5.1, 1.6, 2.05)
box(1.75, 2.15, -10.3, -7.7, 1.6, 2.05)
box(1.75, 2.15, -6.9, -5.1, 1.6, 2.05)
rib(-6.2, -7.4, 1.9, .8, 62, .1)
rib(-3.6, -6.2, 1.9, .62, 40, .08)
rib(4.2, -7.0, 1.9, .75, -48, .09)
rib(6.4, -5.6, 1.9, .55, -20, .08)
stumps(-12.6, -10.25, 1.6, 6, (2,), 'x', .6)
shroom(-10.4, -6.2, 1.6, 1.15, .6)

# second ring. the near span is the trap. the far bridge is the way.
flight(-11.6, -8.2, -4.8, -1.2, 1.6, 3.2, 5, '+y')
box(-13.6, -11.6, -4.8, 1.2, BED, 3.2)
box(-8.2, -1.8, -4.8, 1.2, BED, 3.2)
box(-11.6, -8.2, -1.2, 1.2, BED, 3.2)
box(1.8, 14.4, -4.8, .35, BED, 3.2)
box(1.8, 12.2, .35, 1.2, BED, 3.2)
box(-1.8, 1.8, -0.9, 1.2, BED, 3.2)
box(-1.15, 1.15, -4.35, -1.2, BED, .1, 'water')
stumps(-2.15, -4.15, 3.2, 5, (2,), 'y', .52)
shroom(11.2, -3.4, 3.2, 1.25, .7)
stumps(2.3, -4.45, 3.2, 6, (3,), 'x', .58)

# third ring. the bridge steps across on a diagonal, north of the fall.
flight(8.4, 11.8, 1.2, 4.8, 3.2, 4.8, 5, '+y')
box(-13.2, .9, 4.8, 6.5, BED, 4.8)
box(4.2, 13.6, 4.8, 10.0, BED, 4.8)
box(-1.6, .9, 6.5, 9.2, BED, 4.8)
box(.9, 4.2, 7.2, 10.0, BED, 4.8)
box(-13.2, 1.15, 10.0, 11.4, BED, 4.8)
box(3.55, 13.4, 10.0, 11.4, BED, 4.8)
box(.55, .9, 4.95, 6.35, 4.8, 5.25)
box(4.25, 4.65, 5.3, 7.4, 4.8, 5.25)
box(4.25, 4.65, 8.2, 9.85, 4.8, 5.25)
rib(-5.4, 5.6, 5.1, .7, 28, .09)
rib(6.2, 8.4, 5.15, .85, -35, .1)
rib(5.4, 5.5, 5.1, .5, 15, .07)
shroom(12.2, 7.2, 4.8, 1.3, .72)

# the fall: a thin sheet, broken only where the diagonal bridge crosses
box(1.95, 2.6, 1.35, 7.15, BED, 6.7, 'water')
box(1.95, 2.6, 10.05, 16.25, BED, 6.95, 'water')

# the return, from above
flight(-10.2, -6.8, 11.4, 15.0, 4.8, 6.4, 5, '+y')
box(-13.2, 1.15, 15.0, 17.8, BED, 6.4)
box(3.55, 10.6, 15.0, 17.8, BED, 6.4)
box(1.15, 3.55, 16.5, 17.8, BED, 6.4)
box(4.4, 7.6, 16.55, 17.15, 6.4, 6.72, 'water')
rib(-8.4, 16.2, 6.7, .7, 18, .08)
rib(-5.6, 16.35, 6.7, .55, 18, .07)
stumps(4.0, 15.35, 6.4, 5, (2,), 'x', .55)
shroom(8.2, 16.6, 6.4, 1.45, .8)

portal(-8, -15.55, 0, 'S')
portal(13.5, -1.6, 3.2, 'E')
portal(-3.6, 17.05, 6.4, 'N')
