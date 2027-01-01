#!/usr/bin/env python3
"""Animation sheets to frames. strips.py <folder of sheets> <Paint folder>
A sheet has six figures, 3 across and 2 down, on flat green; the first is the ready stance that sets the scale.
Writes man_<front|back>_<move><1..5>.png, one frame size for all, feet on one line, body in the middle."""
import sys, pathlib, numpy as np
from PIL import Image, ImageFilter
SIZE, FOOT, TALL = 384, 330, 230   # pixels: frame, the line the feet stand on, his standing height
src, out = map(pathlib.Path, sys.argv[1:3]); bad = []
def key(im):
    a = np.asarray(im.convert('RGB')).astype(np.float32)/255; back = np.median(np.concatenate([a[:6].reshape(-1, 3), a[-6:].reshape(-1, 3)]), 0)
    al = np.clip((np.sqrt(((a-back)**2).sum(-1))-.16)/.22, 0, 1); a[..., 1] = np.minimum(a[..., 1], np.maximum(a[..., 0], a[..., 2])+.02)
    return np.dstack([a, al])
def cuts(p, n):       # the emptiest line near each expected border
    L = len(p); r = [0]
    for i in range(1, n):
        m = L*i//n; w = L//(n*4); r.append(m-w+int(np.argmin(p[m-w:m+w]+np.abs(np.arange(-w, w))*1e-4)))
    return r+[L]
def own(c):          # a loose bit that touches the cell's edge belongs to the neighbour
    h, w = c.shape[0]//4, c.shape[1]//4; on = c[:h*4, :w*4, 3].reshape(h, 4, w, 4).max((1, 3)) > .15; lab = np.zeros((h, w), int); n = 0
    for y, x in zip(*np.where(on)):
        if lab[y, x]: continue
        n += 1; lab[y, x] = n; todo = [(y, x)]
        while todo:
            a, b = todo.pop()
            for i in range(max(a-1, 0), min(a+2, h)):
                for j in range(max(b-1, 0), min(b+2, w)):
                    if on[i, j] and not lab[i, j]: lab[i, j] = n; todo.append((i, j))
    if n < 2: return c
    big = 1+int(np.argmax(np.bincount(lab.ravel())[1:])); edge = set(np.concatenate([lab[:2].ravel(), lab[-2:].ravel(), lab[:, :2].ravel(), lab[:, -2:].ravel()]))-{0, big}
    c = c.copy(); gone = np.pad(np.isin(lab, list(edge)).repeat(4, 0).repeat(4, 1), ((0, c.shape[0]-h*4), (0, c.shape[1]-w*4)), 'edge'); c[gone, 3] = 0; return c
def body(c):
    ys, xs = np.where(c[..., 3] > .5)
    return (ys.min(), ys.max(), xs.min(), xs.max(), float(np.median(xs))) if len(ys) > 200 else None
for f in sorted(src.glob('*.jpg'))+sorted(src.glob('*.png')):
    im = key(Image.open(f)); cells = []
    ry = cuts((im[..., 3] > .4).sum(1).astype(float), 2)
    for r in range(2):
        row = im[ry[r]:ry[r+1]]; cx = cuts((row[..., 3] > .4).sum(0).astype(float), 3); cells += [row[:, cx[i]:cx[i+1]] for i in range(3)]
    cells = [own(c) for c in cells]; b = [body(c) for c in cells]
    if any(x is None for x in b): bad.append(f.stem); continue
    k = TALL/(b[0][1]-b[0][0]); lines = [max(x[1] for x in b[:3]), max(x[1] for x in b[3:])]
    for i in range(1, 6):
        c = Image.fromarray((cells[i]*255).astype('uint8'), 'RGBA'); c = c.resize((round(c.width*k), round(c.height*k)), Image.LANCZOS)
        fr = Image.new('RGBA', (SIZE, SIZE)); fr.paste(c, (round(SIZE/2-b[i][4]*k), round(FOOT-lines[i//3]*k)))
        al = fr.getchannel('A').filter(ImageFilter.MinFilter(3)); rgb = fr.convert('RGB'); under = fr.convert('RGBa').resize((48, 48), Image.BOX).resize((SIZE, SIZE), Image.BILINEAR).convert('RGBA').convert('RGB')
        fr = Image.composite(rgb, under, al.point(lambda v: 255 if v > 8 else 0)).convert('RGBA'); fr.putalpha(al); fr.save(out/f'man_{f.stem}{i}.png')
print('frames from', len(list(src.iterdir()))-len(bad), 'sheets; not usable:', bad)
