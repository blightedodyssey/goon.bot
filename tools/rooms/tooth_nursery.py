# The quiet room: a low ring, and one notch bitten out of it, as wide as a child.
# The way on is the stair behind the cover. You only see the top of it.
# door S -14.8 -16.55 0
# door W -15.6 -0.4 1.6
# door N 9.6 20.85 5
# heights: 0 court, 0.3 ring, 1.6 cloister, 2.4 turn, 3.4 gallery, 3.6 mid, 5 landing
# trap: the hole in the east cloister. The stump row stops on its near lip, and the water shows in the gap before the walk reaches it.
# notch: 0.40 m, a child's shoulders. once across, about 80 m, 13 s at 6 m/s.
LOOK, WIDE = (1, 3, 2.2), 64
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

def stumps(x, y, z, n, skip, axis='x', step=0.52):
    for i in range(n):
        if i in skip: continue
        px, py = (x + i * step, y) if axis == 'x' else (x, y + i * step)
        cyl(px, py, .16, z, z + .32, 'wood', 6)

def portal(x, y, z, face):
    if face in ('N', 'S'):
        box(x - 1.55, x - 1.15, y - .28, y + .28, z, z + 2.65, 'wood')
        box(x + 1.15, x + 1.55, y - .28, y + .28, z, z + 2.65, 'wood')
        box(x - 1.55, x + 1.55, y - .28, y + .28, z + 2.65, z + 3.05, 'wood')
    else:
        box(x - .28, x + .28, y - 1.55, y - 1.15, z, z + 2.65, 'wood')
        box(x - .28, x + .28, y + 1.15, y + 1.55, z, z + 2.65, 'wood')
        box(x - .28, x + .28, y - 1.55, y + 1.55, z + 2.65, z + 3.05, 'wood')

# front court. the west stair is the cloister; the east stair is the way on.
box(-17.2, 14.6, -17.2, -10.5, BED, 0)
flight(-12.4, -8.8, -10.5, -6.4, 0, 1.6, 5, '+y')
flight(10.4, 13.6, -10.5, -6.2, 0, 1.6, 5, '+y')
box(-1.2, 1.2, -10.5, -8.4, BED, 0)
box(-4.2, 4.2, -8.4, -4.0, BED, 0)
stumps(-2.4, -16.85, 0, 8, (3, 4), 'x', .7)
rib(-2.7, -6.7, .4, .72, -18, .09)
rib(2.7, -6.7, .4, .72, 18, .09)
box(-3.5, -1.7, -7.7, -6.9, 0, .08, 'leaf')
cyl(2.6, -6.5, .2, 0, .06, 'seal')
box(-1.2, -0.2, -5.85, -4.9, 0, 1.9, 'wood')
box(0.2, 1.2, -5.85, -4.9, 0, 1.9, 'wood')
box(-0.2, 0.2, -7.9, -4.9, 0, .22, 'seal')

# ring. south notch is 0.40 wide. the east opening is his way in.
box(-4.2, 4.0, -4.0, 4.0, BED, .3, 'wood')
box(-0.2, 0.2, -3.15, -2.35, .3, .46, 'dark')
box(-4.2, -0.2, -4.9, -4.0, 0, 1.25)
box(0.2, 4.2, -4.9, -4.0, 0, 1.25)
box(-4.2, -0.2, -4.0, -3.15, .3, 1.25)
box(0.2, 4.0, -4.0, -3.15, .3, 1.25)
box(-4.2, -3.15, -3.15, 3.15, .3, 1.05)
box(3.15, 4.0, -3.15, -1.1, .3, 1.05)
box(3.15, 4.0, 1.1, 3.15, .3, 1.05)
box(-3.15, -1.15, 3.15, 4.0, .3, 1.05)
box(1.15, 3.15, 3.15, 4.0, .3, 1.05)
for i in range(6):
    if i == 3: continue
    a = -2.7 + i * .95
    box(-4.2, -3.15, a, a + .7, 1.05, 1.4)
box(-3.05, -2.4, -2.3, -0.35, .3, .72, 'wood')
box(-3.05, -2.4, .25, 1.7, .3, .72, 'wood')
cyl(-2.72, -1.35, .1, .72, .98, 'seal', 8)
cyl(-2.72, .95, .1, .72, .98, 'cap', 8)
cyl(2.45, 2.45, .42, .3, .46, 'dark')
cyl(2.45, 2.45, .22, .46, .6, 'seal')
shroom(-2.55, 2.55, .3, 1.7, .8)
shroom(2.45, -2.35, .3, .55, .3)
shroom(-1.9, -2.7, .3, .48, .26)
box(-1.3, 1.4, -2.15, -1.7, .3, .4, 'leaf')

# west cloister, then a gallery spur. the outer front corner is bitten off.
box(-14.2, -4.6, -6.4, -3.6, BED, 1.6)
box(-17.2, -4.6, -3.6, 4.4, BED, 1.6)
box(-17.2, -10.2, 4.4, 8.8, BED, 1.6)
box(-10.2, -4.6, 4.4, 6.6, BED, 1.6)
flight(-14.4, -10.6, 8.8, 12.8, 1.6, 3.4, 6, '+y')
box(-17.2, -4.6, 12.8, 15.2, BED, 3.4)
box(-15.0, -4.6, 15.2, 17.0, BED, 3.4)
box(-16.4, -11.2, 14.85, 15.15, 3.4, 3.78, 'wood')
box(-9.4, -4.9, 14.85, 15.15, 3.4, 3.78, 'wood')
stumps(-6.3, -2.2, 1.6, 5, (2,), 'y', .58)
box(-14.6, -11.4, -1.4, .8, 1.6, 1.92, 'leaf')
shroom(-13.4, 2.6, 1.6, .95, .52)
shroom(-7.2, 16.0, 3.4, 1.35, .82)
stumps(-14.4, 16.15, 3.4, 7, (2, 3), 'x', .62)

# east cloister. hole on the inner side, then down into the ring.
box(10.2, 15.6, -6.2, -4.2, BED, 1.6)
box(10.2, 17.4, -4.2, 2.4, BED, 1.6)
box(13.0, 17.4, 2.4, 5.6, BED, 1.6)
box(10.2, 17.4, 5.6, 8.8, BED, 1.6)
stumps(10.5, 2.15, 1.6, 4, (2,), 'x', .55)
stumps(16.85, -3.5, 1.6, 6, (2, 3), 'y', .62)
box(14.4, 17.15, -3.55, -3.22, 1.6, 1.92, 'wood')
box(15.55, 17.15, -2.15, -1.82, 1.6, 1.92, 'wood')
shroom(15.6, -0.4, 1.6, 1.05, .58)
flight(4.0, 10.2, -1.1, 1.1, 1.6, .3, 4, '-x')

# hidden climb: a passage, a covered run, then the flights you can see.
box(-1.15, .95, 4.0, 9.1, BED, .3, 'wood')
box(.95, 7.0, 5.35, 6.5, BED, 2.9)
box(1.15, 3.15, 5.35, 6.5, 2.9, 3.3)
box(4.55, 6.9, 5.35, 6.5, 2.9, 3.3)
flight(.95, 7.0, 6.5, 9.1, .3, 2.4, 7, '+x')
box(6.4, 7.0, 9.15, 12.6, BED, 3.4)
box(7.0, 9.6, 6.5, 9.1, BED, 2.4)
flight(7.0, 9.6, 9.1, 12.7, 2.4, 3.6, 4, '+y')
box(7.0, 9.6, 12.7, 15.0, BED, 3.6)
flight(7.0, 9.6, 15.0, 18.6, 3.6, 5.0, 5, '+y')
box(6.4, 12.6, 18.6, 20.2, BED, 5)
box(8.0, 12.6, 20.2, 21.6, BED, 5)
rib(7.15, 19.35, 5.22, .48, 32, .08)
rib(11.55, 19.35, 5.22, .48, 32, .08)
shroom(11.35, 21.05, 5, .7, .38)
stumps(6.75, 18.85, 5, 3, (1,), 'y', .55)

portal(-14.8, -16.55, 0, 'S')
portal(-15.6, -0.4, 1.6, 'W')
portal(9.6, 20.85, 5, 'N')
