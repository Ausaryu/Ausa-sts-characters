#!/usr/bin/env python3
"""Découpe les planches d'icônes mod/art/icons/*.png (fond vert) vers mod/Doremi/images/{powers,relics,potions} (Pillow requis).

Contenu et ordre des planches : mod/art/icons/prompts.json. Mêmes formats que le jeu : petite icône, grande (big/) et contour blanc.
"""
import json
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ART, OUT = ROOT / "mod/art/icons", ROOT / "mod/Doremi/images"
SMALL = {"powers": 64, "relics": 88, "potions": 80}
BIG = 256


def remove_green(img):
    """Transparence proportionnelle au vert en excès, qui est aussi retiré des bords."""
    img = img.convert("RGB")
    key = img.getpixel((3, 3))
    span = key[1] - max(key[0], key[2])
    cache = {}

    def pixel(p):
        if p not in cache:
            alpha = min(max((1 - max(p[1] - max(p[0], p[2]), 0) / span - .08) / .84, 0), 1)
            r, g, b = (min(max((v - (1 - alpha) * k) / max(alpha, .05), 0), 255) for v, k in zip(p, key))
            cache[p] = (round(r), round(min(g, max(r, b))), round(b), round(alpha * 255))
        return cache[p]

    result = Image.new("RGBA", img.size)
    result.putdata([pixel(p) for p in img.get_flattened_data()])
    return result


def cuts(mask, n, axis):
    """Limites des n cases : le creux le plus vide autour de chaque limite théorique."""
    size = mask.size[axis]
    line = mask.resize((size, 1) if axis == 0 else (1, size), Image.BOX, reducing_gap=None)
    profile, step = list(line.get_flattened_data()), size / n
    result = [0]
    for i in range(1, n):
        near = range(int((i - .22) * step), int((i + .22) * step))
        result.append(min(near, key=lambda v: (profile[v], abs(v - i * step))))
    return result + [size]


def fit(icon, size, margin):
    """Centre l'icône dans un carré, avec une marge."""
    scale = (size - 2 * margin) / max(icon.size)
    small = icon.convert("RGBa").resize([max(1, round(v * scale)) for v in icon.size], Image.LANCZOS).convert("RGBA")
    canvas = Image.new("RGBA", (size, size))
    canvas.paste(small, ((size - small.width) // 2, (size - small.height) // 2))
    return canvas


def outline(icon):
    alpha = icon.getchannel("A").filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(.7))
    white = Image.new("RGBA", icon.size, "white")
    white.putalpha(alpha)
    return white


def main():
    count = 0
    for sheet, spec in json.loads((ART / "prompts.json").read_text()).items():
        if sheet == "_style":
            continue
        img = remove_green(Image.open(ART / f"{sheet}.png"))
        solid = img.getchannel("A").point(lambda v: 255 if v > 40 else 0)
        ys, names = cuts(solid, spec["rows"], 1), list(spec["items"])
        for row in range(spec["rows"]):
            xs = cuts(solid.crop((0, ys[row], img.width, ys[row + 1])), spec["cols"], 0)
            for col in range(spec["cols"]):
                name = names[row * spec["cols"] + col]
                if name == "spare":
                    continue
                kind, name = name.split("/") if "/" in name else ("powers", name)
                box = (xs[col], ys[row], xs[col + 1], ys[row + 1])
                cell, mask = img.crop(box), solid.crop(box)
                w, h = mask.size
                if any(mask.crop(edge).getbbox() for edge in ((0, 0, w, 1), (0, h - 1, w, h), (0, 0, 1, h), (w - 1, 0, w, h))):
                    print(f"À vérifier : {name} touche le bord de sa case")
                cell = cell.crop(mask.getbbox())
                folder = OUT / kind
                (folder / "big").mkdir(parents=True, exist_ok=True)
                small = fit(cell, SMALL[kind], 1 if kind == "powers" else 4)
                small.save(folder / f"{name}.png")
                fit(cell, BIG, 8).save(folder / "big" / f"{name}.png")
                if kind != "powers":
                    outline(small).save(folder / f"{name}_outline.png")
                count += 1
    print(f"{count} icônes")


if __name__ == "__main__":
    main()
