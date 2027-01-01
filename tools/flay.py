#!/usr/bin/env python3
"""The flayed version of a painting, made from our own pictures:  python tools/flay.py <folder of painted files>

Skin stays on in ragged shreds. Under it goes the painted flesh (meat_2), shaded by the creature's own drawing,
with torn pale edges. The mouth is lifted from the painted tidebell.
"""
import pathlib, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

src = pathlib.Path(sys.argv[1])
# name: where the mouth goes (center x, center y, width, height) as parts of the picture, and how much skin is left
JOBS = {"puffcap": (0.50, 0.70, 0.25, 0.19, 0.42), "dewbead": (0.70, 0.56, 0.27, 0.24, 0.30), "thornbud": (0.50, 0.50, 0.25, 0.27, 0.42),
        "glowgrub": (0.74, 0.59, 0.15, 0.16, 0.40), "sneezel": (0.44, 0.58, 0.19, 0.26, 0.38), "hushmoth": (0.50, 0.36, 0.15, 0.24, 0.45),
        "oldlamp": (0.50, 0.55, 0.24, 0.26, 0.35), "pod": (0.50, 0.62, 0.13, 0.24, 0.45), "mushrooms": (0.50, 0.22, 0.001, 0.001, 0.40), "oldrib": (0.5, 0.5, 0.001, 0.001, 0.45),
        "doorway": (0.5, 0.5, 0.001, 0.001, 0.45)}


def arr(im, size): return np.asarray(im.convert("RGB").resize((size, size), Image.LANCZOS)).astype(np.float32) / 255


def noise(rng, n, cells):
    small = Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8))
    return np.asarray(small.resize((n, n), Image.BICUBIC)).astype(np.float32) / 255


def blur(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255


meat = Image.open(src / "meat_2.jpg")
bell = Image.open(src / "tidebell_2.jpg").convert("RGB")
w, h = bell.size
jaw = bell.crop((int(w * 0.385), int(h * 0.468), int(w * 0.545), int(h * 0.615)))
j = np.asarray(jaw).astype(np.float32)  # Only the mouth itself: no blue skin and no pink background.
wrong = (j[..., 2] > j[..., 0] * 0.98) | ((j[..., 0] > 150) & (j[..., 1] < 70) & (j[..., 2] > 90))
wrong = blur(wrong.astype(np.float32), 2)[..., None]
jaw = Image.fromarray((j * (1 - wrong) + np.array([58, 10, 16], np.float32) * wrong).astype(np.uint8))
for k, (name, (mx, my, mw, mh, skin)) in enumerate(JOBS.items()):
    im = Image.open(src / f"{name}_1.jpg")
    n = im.width
    rgb = arr(im, n)
    back = np.median(rgb[:8].reshape(-1, 3), axis=0)
    body = np.sqrt(((rgb - back) ** 2).sum(-1)) > 0.25
    lum = rgb @ np.array([0.3, 0.55, 0.15], np.float32)
    local = np.clip(lum / np.maximum(blur(np.where(body, lum, lum[body].mean()), n / 28), 0.05), 0.15, 1.5)  # Keeps the ink and the folds.
    flesh = arr(meat, n) * local[..., None] * 1.12
    rng = np.random.default_rng(40 + k)
    field = noise(rng, n, 7) * 0.5 + noise(rng, n, 16) * 0.33 + noise(rng, n, 48) * 0.17
    edge = np.quantile(field[body], skin)
    keep = field < edge
    lip = (field >= edge) & (field < edge + 0.022)
    ink = (field >= edge + 0.022) & (field < edge + 0.031)
    out = np.where(keep[..., None], rgb * np.array([0.86, 0.74, 0.74], np.float32), flesh)
    out = np.where(lip[..., None], np.array([0.86, 0.74, 0.60], np.float32) * np.clip(local, 0.6, 1.1)[..., None], out)
    out = np.where(ink[..., None], np.array([0.12, 0.03, 0.04], np.float32), out)
    done = Image.fromarray((np.clip(np.where(body[..., None], out, rgb), 0, 1) * 255).astype(np.uint8))
    if mw < 0.01:
        done.save(src / f"{name}_2.jpg", quality=95)
        continue
    size = (int(n * mw), int(n * mh))
    hole = Image.new("L", size, 0)
    ImageDraw.Draw(hole).ellipse((2, 2, size[0] - 3, size[1] - 3), fill=255)
    rim = (int(n * mx) - size[0] // 2, int(n * my) - size[1] // 2)
    dark = Image.new("RGB", size, (26, 6, 9))
    done.paste(dark, rim, hole)
    inner = (size[0] - 10, size[1] - 10)
    done.paste(jaw.resize(inner, Image.LANCZOS), (rim[0] + 5, rim[1] + 5), hole.resize(inner))
    done.save(src / f"{name}_2.jpg", quality=95)
    print(name)
