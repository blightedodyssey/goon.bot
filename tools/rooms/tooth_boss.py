# Tooth 3, the boss: a round floor inside an open jaw. Four bite-stones to hide behind, which Tooth can break.
LOOK, WIDE = (1, 1, 1), 54
box(-34, 34, -34, 34, -5.2, -5, 'water')
cyl(0, 0, 13, -5, 0, 'stone', 56); cyl(0, 0, 4.2, 0, .06, 'seal'); cyl(0, 0, 1.6, .06, .1, 'dark')
for a in range(4):
    t = math.radians(45+a*90); cyl(8*math.cos(t), 8*math.sin(t), 1.25, 0, 2.3 if a < 1 else 1.4, 'stone', 7)
cyl(0, 0, 15.5, -5, -1.1, 'dark', 56)
# the jaw: teeth all round, tall behind, stumps in front so nothing hides the fight
for i in range(30):
    t = math.radians(i*12); back = (math.cos(t)+math.sin(t))/1.414
    cyl(14.2*math.cos(t), 14.2*math.sin(t), .95, -1.5, 1.2+max(0, back)*5.5-max(0, -back)*2.0, 'rib', 9, .15)
box(-17.5, -12.6, -1.4, 1.4, -5, 0)
for a, h, r in [(20, 8, 4), (70, 9.5, 4.6), (45, 6, 2.4)]:
    t = math.radians(a); shroom(20*math.cos(t), 20*math.sin(t), -5, h+2, r)
box(14, 24, 14, 24, -5, -1)
