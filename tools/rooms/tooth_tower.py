# Tooth 2, the landmark: one giant stem bitten nearly through. You cross this room three times, each time higher.
LOOK, WIDE = (0, 0, 3), 52
box(-32, 32, -32, 32, -5.2, -5, 'water')
cyl(0, 0, 12, -5, 0, 'stone', 48)
cyl(1.5, 1.5, 2.6, 0, 11, 'stem', 28, 2.1); ball(1.5, 1.5, 11.5, 7, .42, 'cap')
# first ring road, second ring road: wedges that climb round the stem
for i in range(16):
    a = math.radians(200+i*13); x, y = 1.5+6.2*math.cos(a), 1.5+6.2*math.sin(a)
    o = box(-1.3, 1.3, -1.0, 1.0, -.5, 0); o.location = (x, y, .25+i*.24); o.rotation_euler.z = a
box(6.5, 11, 5, 10, 0, 4); box(-4, 1, 8.5, 12, 0, 2.6)
box(-11, -7.5, -3, 3, 0, 1.2); box(-10.9, -7.5, -4.2, -3, 0, .6)
box(0, 6.6, 8.8, 10.4, 2.5, 2.8, 'wood'); box(-9.5, -8, 3, 9, 1.0, 1.3, 'wood'); box(-11, -4, 9, 12, 0, 1.3)
box(11.5, 19, -1, 1, -.35, .03, 'wood'); box(-1, 1, -19, -11.5, -.35, .03, 'wood'); box(-19, -11.5, -1.6, .2, -.35, .03, 'wood')
cyl(-4, -7, 1.8, 0, .1, 'seal'); cyl(5, -6, 1.1, 0, 1.2, 'stone', 7); cyl(-7, -6.2, .9, 0, 2.6)
for i in range(5): rib(-15+i*1.3, 17-i*.4, -2, 6.5, 30)
shroom(15, 12, -5, 10, 3.6); shroom(-15, -9, -5, 6.5, 2); shroom(9, 8, 4, 1.8, 1.1)
