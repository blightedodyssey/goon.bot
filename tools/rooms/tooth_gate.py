# You arrive high at the back and the whole dungeon drops away under you:
# a broken aqueduct, three terraces, and the jaw lying low at the front.
# door N -7 18 8.4
# door E 18 8 4.8
# door S 5 -16 0
# heights: 0 jaw, 1.6 lower terrace, 3.2 middle terrace, 4.8 aqueduct, 6.4 upper terrace, 8.4 arrival
# trap: the aqueduct's missing span. Short stones end the broken stubs; the water shows through the gap before the lip.
# once across, arrival to the jaw: about 83 m, 14 s at 6 m/s.
LOOK, WIDE = (1, 1, 3.2), 58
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
        cyl(px, py, 0.2, z, z + 0.4, 'stone', 6)

def pier(x, y, z1=4.35, s=0.42):
    box(x - s, x + s, y - s, y + s, BED, z1)

def portal(x, y, z, face):
    if face in ('N', 'S'):
        box(x - 1.55, x - 1.15, y - .28, y + .28, z, z + 2.65)
        box(x + 1.15, x + 1.55, y - .28, y + .28, z, z + 2.65)
        box(x - 1.55, x + 1.55, y - .28, y + .28, z + 2.65, z + 3.1)
    else:
        box(x - .28, x + .28, y - 1.55, y - 1.15, z, z + 2.65)
        box(x - .28, x + .28, y + 1.15, y + 1.55, z, z + 2.65)
        box(x - .28, x + .28, y - 1.55, y + 1.55, z + 2.65, z + 3.1)

# jaw court, the low front, with a stair bay up to the first terrace
box(-4, 12, -16, -11, BED, 0)
box(-4, 0, -11, -7, BED, 0)
box(3, 12, -11, -7, BED, 0)
flight(0, 3, -11, -7, 0, 1.6, 5, '+y')
cyl(4.2, -12.2, 1.45, 0, .1, 'dark')
for i in range(18):
    if i in (1, 2, 3): continue
    a = math.radians(-70 + i * 16)
    x, y = 4.2 + 3.5 * math.cos(a), -12.2 + 3.5 * math.sin(a)
    if -1 < x < 4 and -11.2 < y < -6.6: continue
    if y < -15.6 or x < -3.4 or x > 11.4: continue
    cyl(x, y, .3, 0, .32 + max(0, y + 14) * .12, 'rib', 6)
stumps(-1.2, -15.55, 0, 8, (3, 4), 'x', .7)

# terrace 1, bite missing from the west corner, stair bay up to terrace 2
box(-15, 6, -7, -4.2, BED, 1.6)
box(-12, -4, -4.2, -1, BED, 1.6)
box(-1, 6, -4.2, -1, BED, 1.6)
flight(-4, -1, -4.2, -1, 1.6, 3.2, 5, '+y')
stumps(-14.6, -6.7, 1.6, 7, (2, 3), 'x', .62)
box(-13.2, -10.4, -5.6, -3.6, 1.6, 1.95, 'leaf')
shroom(-12.2, -4.6, 1.6, 1.1, .7)

# terrace 2, the middle walk in front of the broken channel
box(-16, 16, -1, 3.2, BED, 3.2)
flight(8, 11, 3.2, 6.2, 3.2, 4.8, 5, '+y')
flight(-15.2, -12.2, 3.2, 6.2, 3.2, 4.8, 5, '+y')
stumps(-6, 2.85, 3.2, 9, (4, 5), 'x', .7)
shroom(13.2, 1.2, 3.2, 1.3, .85)

# aqueduct decks on piers, gap between them, water in the back of each deck
box(2.5, 18, 6.2, 9.2, 4.35, 4.8)
box(2.5, 13, 9.2, 11, 4.35, 4.8)
box(16, 18, 9.2, 11, 4.35, 4.8)
box(-16, -2.5, 6.2, 11, 4.35, 4.8)
flight(13, 16, 9.2, 12, 4.8, 6.4, 5, '+y')
for x in (4.2, 10.2, 16.4, -14.2, -8.4, -4.2):
    pier(x, 5.85)
for x, y in ((6.5, 10.3), (10.2, 10.3), (17.1, 10.2), (-13.5, 10.3), (-7.2, 10.3), (-4.0, 10.3)):
    pier(x, y)
for x, r in ((-8.6, 2.05), (-4.4, 1.55), (5.4, 1.15), (14.6, 1.45)):
    rib(x, 5.65, 2.35, r, 0, .24)
box(3.2, 11.4, 9.45, 10.75, 4.8, 5.2, 'water')
box(3.2, 11.4, 9.25, 9.5, 4.8, 5.25)
box(-14.2, -4.6, 9.45, 10.75, 4.8, 5.2, 'water')
box(-14.2, -4.6, 9.25, 9.5, 4.8, 5.25)
stumps(3.4, 9.35, 4.8, 10, (3, 7), 'x', .72)
# broken stubs: the bite. they stop, and the water is the span
box(1.25, 2.5, 7.0, 9.4, 4.52, 4.8, 'wood')
box(-2.5, -1.25, 7.0, 9.4, 4.52, 4.8, 'wood')
pier(1.55, 8.2, 4.52, .38)
pier(-1.55, 8.2, 4.52, .38)
stumps(1.55, 7.15, 4.8, 4, (1,), 'y', .55)
stumps(-1.55, 7.15, 4.8, 4, (2,), 'y', .55)
rib(-.2, 10.15, 2.35, 2.15, 0, .24)

# upper terrace and the arrival, back left of the view
box(4.2, 17, 12, 17, BED, 6.4)
box(0, 4.2, 12, 13, BED, 6.4)
box(0, 4.2, 16, 17, BED, 6.4)
flight(0, 4.2, 13, 16, 6.4, 8.4, 6, '-x')
box(-12, 0, 12, 18, BED, 8.4)
box(6, 16.4, 16.35, 17, 6.4, 7.05)
stumps(6.2, 16.5, 6.4, 8, (2, 3), 'x', .7)
stumps(-11.2, 14.2, 8.4, 6, (1, 4), 'y', .62)
shroom(-9.4, 15.6, 8.4, 2.2, 1.35)
shroom(11.5, 15.2, 6.4, 2.4, 1.5)
shroom(2, 17.4, 6.4, 1.5, .9)
for i in range(4):
    rib(-18.5, 8 - i * 1.35, -1.15, 3.8, -32, .2)
box(-1.1, 1.1, 8.4, 9.8, -2.2, .35, 'rib')
box(-.45, .45, 8.7, 9.5, BED, -2.2)
box(-22, -16, -8, -2, BED, -1.6)
stumps(-21.2, -7.4, -1.6, 6, (2, 3), 'x', .62)
shroom(20.2, 10.5, -5, 6.4, 1.55)
shroom(-16.2, 14.5, -5, 6.6, 1.45)

portal(-7, 17.55, 8.4, 'N')
portal(17.45, 8, 4.8, 'E')
portal(5, -15.55, 0, 'S')
cyl(-2.2, -9.4, .55, 1.6, 1.68, 'seal')
cyl(9.5, 7.4, .5, 4.8, 4.88, 'seal')
