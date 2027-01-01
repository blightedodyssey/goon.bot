"""Lines a painting up with the grey render, cuts it into tiles to be repainted sharp, and sews the tiles together.
fit.py align <grey.png> <painting> <out.png> | fit.py cut <painting> <folder> [n] | fit.py sew <painting> <folder> <out.jpg> [n]
Tiles are tile_<row><col>.png, overlapping by a quarter; a tile that is missing stays as the enlarged painting."""
import sys, numpy as np
from PIL import Image, ImageFilter
W, H = 1280, 720
def grad(im):
    a = np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(2)), np.float32); gy, gx = np.gradient(a); g = np.hypot(gx, gy); g = np.minimum(g, 12)
    return (g-g.mean())/(g.std()+1e-6)
def warp(im, sx, sy, dx, dy):
    return im.transform((W, H), Image.AFFINE, (1/sx, 0, W/2-(W/2+dx)/sx, 0, 1/sy, H/2-(H/2+dy)/sy), Image.BICUBIC)
def align(grey, paint, out):
    g = grad(Image.open(grey).convert('RGB')); p = Image.open(paint).convert('RGB').resize((W, H), Image.LANCZOS)
    score = lambda q: float((g*grad(warp(p, *q))).mean())
    best = [1, 1, 0, 0]; s = first = score(best)
    for step in ((.012, .012, 8, 8), (.006, .006, 4, 4), (.003, .003, 2, 2), (.0015, .0015, 1, 1)):
        moved = True; n = 0
        while moved and n < 6:
            moved = False; n += 1
            for k in range(4):
                for d in (-1, 1):
                    q = list(best); q[k] += d*step[k]; v = score(q)
                    if v > s: s, best, moved = v, q, True
    a = np.pad(np.asarray(p), ((60, 60), (60, 60), (0, 0)), 'edge'); big = Image.fromarray(a); sx, sy, dx, dy = best   # no black rim where the picture shrank
    big.transform((W, H), Image.AFFINE, (1/sx, 0, 60+W/2-(W/2+dx)/sx, 0, 1/sy, 60+H/2-(H/2+dy)/sy), Image.BICUBIC).save(out); print('match %.3f -> %.3f' % (first, s), 'scale %.4f %.4f shift %d %d' % tuple(best))
def grid(n):
    w = 1/(n-(n-1)*.25); return [(r, c, c*w*.75, r*w*.75, w) for r in range(n) for c in range(n)]
def cut(paint, folder, n=2):
    im = Image.open(paint).convert('RGB')
    for r, c, x, y, w in grid(n): im.crop((round(x*im.width), round(y*im.height), round((x+w)*im.width), round((y+w)*im.height))).resize((W, H), Image.LANCZOS).save(f'{folder}/tile_{r}{c}.png')
def sew(paint, folder, out, n=2):
    import os
    w = 1/(n-(n-1)*.25); OW, OH = round(W/w/8)*8, round(H/w/8)*8
    base = Image.open(paint).convert('RGB').resize((OW, OH), Image.LANCZOS); acc = np.asarray(base, np.float32)*1e-3; sumw = np.full((OH, OW, 1), 1e-3, np.float32)
    for r, c, x, y, _ in grid(n):
        f = next((f'{folder}/sharp_{r}{c}.{e}' for e in ('jpg', 'png') if os.path.exists(f'{folder}/sharp_{r}{c}.{e}')), None)
        if not f: print('missing', r, c); continue
        t = np.asarray(Image.open(f).convert('RGB').resize((W, H), Image.LANCZOS), np.float32); x0, y0 = min(round(x*OW), OW-W), min(round(y*OH), OH-H)
        ref = np.asarray(base.crop((x0, y0, x0+W, y0+H)), np.float32)
        low = lambda a: np.asarray(Image.fromarray(a.clip(0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(40)), np.float32)
        t = t+low(ref)-low(t)                       # keep the big picture's light
        ramp = lambda m, a, b: np.minimum(np.ones(m) if a else np.clip(np.arange(m)/(m*.25), 0, 1), np.ones(m) if b else np.clip(np.arange(m)[::-1]/(m*.25), 0, 1))
        k = (ramp(H, r == 0, r == n-1)[:, None]*ramp(W, c == 0, c == n-1)[None])[..., None].astype(np.float32)**2
        acc[y0:y0+H, x0:x0+W] += t*k; sumw[y0:y0+H, x0:x0+W] += k
    Image.fromarray((acc/sumw).clip(0, 255).astype('uint8')).save(out, quality=94); print(out, OW, OH)
a = sys.argv
if a[1] == 'align': align(*a[2:5])
elif a[1] == 'cut': cut(a[2], a[3], int(a[4]) if len(a) > 4 else 2)
else: sew(a[2], a[3], a[4], int(a[5]) if len(a) > 5 else 2)
