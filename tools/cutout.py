#!/usr/bin/env python3
"""Paintings to game textures. python3 tools/cutout.py <folder of painted files> -> Assets/Gutrot/Resources/Paint

Skies and surfaces are copied. Cutouts lose the magenta, its spill on the edges, and the empty border.
Versions of one picture (name_0, _1, _2) share one border, so the peel from one to the next lines up.
"""
import pathlib, re, sys
import numpy as np
from PIL import Image, ImageFilter

src = pathlib.Path(sys.argv[1])
out = pathlib.Path(__file__).resolve().parent.parent / "Assets/Gutrot/Resources/Paint"
out.mkdir(parents=True, exist_ok=True)
files = {p.stem: p for p in sorted(src.iterdir()) if p.suffix in (".png", ".jpg")}
whole = re.compile(r"^(sky|ground|bark|meat|belly|bellyfloor|bellywall)_")


def cut(path, deep):
    rgb = np.asarray(Image.open(path).convert("RGB")).astype(np.float32) / 255
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    edge = np.concatenate([rgb[:8].reshape(-1, 3), rgb[-8:].reshape(-1, 3), rgb[:, :8].reshape(-1, 3), rgb[:, -8:].reshape(-1, 3)])
    back = np.median(edge, axis=0)  # The painted pinks differ, so each picture is keyed on its own.
    pink = np.sqrt(((rgb - back) ** 2).sum(-1))
    alpha = np.clip((pink - 0.16) / 0.22, 0, 1)
    pink = np.clip(np.minimum(r, b) - g, 0, 1)
    if back[1] > 0.6:  # Green behind, for anything purple.
        rgb[..., 1] = np.minimum(rgb[..., 1], np.maximum(r, b) + 0.02)
        g = rgb[..., 1]
        pink = pink * 0
    cap = g + 0.12 + 0.5 * alpha  # Pull the magenta fringe back toward the subject's own color.
    spill = (pink > 0.03) if deep else (alpha < 0.98) & (pink > 0.05)
    if deep:
        cap = g + 0.03
    for c in (0, 2):
        rgb[..., c] = np.where(spill, np.minimum(rgb[..., c], cap), rgb[..., c])
    a = Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3))
    im = Image.fromarray((rgb * 255).astype(np.uint8)).convert("RGBA")
    im.putalpha(a)
    return im


def bleed(im):
    """Fill the see-through part with nearby color, so smaller mips have no dark or pink edge."""
    a = np.asarray(im)[..., 3]
    base = im.copy()
    for size in (2, 4, 8, 16, 32, 64):
        small = im.convert("RGBa").resize((max(1, im.width // size), max(1, im.height // size)), Image.BOX)
        under = small.resize(im.size, Image.BILINEAR).convert("RGBA")
        base = Image.composite(base, under, base.getchannel("A").point(lambda v: 255 if v > 8 else 0))
    done = base.convert("RGB").convert("RGBA")
    done.putalpha(Image.fromarray(a))
    return done


sets = {}
for name, path in files.items():
    if whole.match(name):
        Image.open(path).convert("RGB").save(out / f"{name}.png")
        continue
    key = "_".join(name.split("_")[:2]) if name.startswith(("foe_", "boss_tooth")) else "hero" if name.startswith("hero_") else re.sub(r"_[012]$", "", name)  # The man keeps one frame size, or he jumps about.
    sets.setdefault(key, {})[name] = cut(path, not name.startswith(("bush", "flowers", "petal")))
for key, ims in sets.items():
    size = next(iter(ims.values())).size
    ims = {n: i if i.size == size else i.resize(size, Image.LANCZOS) for n, i in ims.items()}
    boxes = [i.getchannel("A").point(lambda v: 255 if v > 127 else 0).getbbox() for i in ims.values()]
    box = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
    for n, i in ims.items():
        bleed(i.crop(box)).save(out / f"{n}.png")
        print(n, i.crop(box).size)
