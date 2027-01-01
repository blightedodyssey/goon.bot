# The first arena. Matches Runtime/Dungeon/Yard.cs to the centimetre where anyone can walk.
LOOK, WIDE = (1.6, 1.6, 1.4), 50
box(-30, 30, -30, 30, -5.2, -5, 'water')
# floor, 22 x 22, with the sunken pool cut out of it
for a in [(-11, 11, -11, -7.2), (-11, -4.2, -7.2, -1.2), (4.8, 11, -7.2, -1.2), (-11, 11, -1.2, 11)]: box(*a, -5, 0)
box(-4.2, 4.8, -7.2, -1.2, -5, -2); box(-4.2, 4.8, -7.2, -1.2, -1.5, -1.4, 'water')
# the rib bridge over it
box(-.9, .9, -8.1, -.5, -.3, .03, 'wood')
# high shelf and its steps
box(1.2, 11, 4, 11, 0, 1.65)
for i in range(6): box(-1+i*2.2/6, 1.2, 4.02, 8.2, 0, (i+1)*1.65/6)
# pillars: broken slate columns
for x, y, z, h in [(-7.2, 6.6, 0, 4.6), (7.6, 7.4, 1.65, 3.4), (-6.6, -6.8, 0, 1.3), (8, -7.4, 0, 1.6)]:
    cyl(x, y, 1.0, z, z+.35); cyl(x, y, .78, z+.35, z+h)
# the seal in the middle
cyl(-.2, 1.9, 1.7, 0, .05, 'seal')
# back walls with arches, outside the floor
box(-11, 12.5, 11, 12.5, -5, 3.4); box(11, 12.5, -11, 11, -5, 2.6)
for x in (-8, -3.5): box(x-1.1, x+1.1, 10.8, 11.1, 0, 2.5, 'dark')
box(-1, 1.4, 10.8, 11.1, .0, 2.5, 'dark'); box(10.8, 11.1, 5.1, 7.3, 1.65, 2.55, 'dark'); box(10.8, 11.1, -8.7, -6.5, 0, 2.2, 'dark')
# landmark behind: one giant mushroom, ribs holding the sky, stepped terraces
box(-4, 6, 13.5, 20, -5, 1.5); box(13.5, 21, -2, 8, -5, 1)
shroom(4, 16.5, 1.5, 6.5, 5); shroom(-3, 15.5, 1.5, 2.6, 1.8); shroom(16, 3, 1, 5, 3.2); shroom(17, -1, 1, 2.2, 1.4); shroom(10, 15, -5, 9, 2.4)
for i in range(5): rib(-15-i*1.1, 9-i*2.6, -2, 5.5, -35)
shroom(-9.6, 9.8, 0, 1.5, 1); shroom(10.1, -3.2, 0, 1.3, .8)
# front edge: low broken blocks below floor level, nothing that hides a fighter
for x, y, r in [(-12.6, -4, 1.3), (-12.4, 3, 1.6), (-5, -12.8, 1.5), (3.5, -12.6, 1.2), (9, -12.9, 1.6)]: cyl(x, y, r, -5, -1.2-r*.4, 'stone', 7)
