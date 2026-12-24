#!/usr/bin/env python3
"""Détoure les icônes mod/art/icons/src/<dossier>__<nom>.png (fond uni) vers mod/Momiji/images/{powers,relics,potions} (Pillow requis).

Descriptions : mod/art/icons/prompts.json. Mêmes formats que le jeu : petite icône, grande (big/) et contour blanc.
"""
from PIL import Image, ImageChops, ImageDraw, ImageFilter

from character_art import ROOT, fit, outline, solid_box

SRC, OUT = ROOT / "mod/art/icons/src", ROOT / "mod/Momiji/images"
SMALL = {"powers": 64, "relics": 88, "potions": 80}
BIG = 256


def remove_background(img):
    """Rend transparent le fond uni, dont la couleur est lue dans les coins : tout ce qui touche le bord, plus les trous de la même teinte.

    Rend None si les coins n'ont pas la même couleur."""
    img = img.convert("RGB")
    w, h = img.size
    corners = [img.getpixel(p) for p in ((4, 4), (w - 5, 4), (4, h - 5), (w - 5, h - 5))]
    if max(max(c) - min(c) for c in zip(*corners)) > 24:
        return None
    key = tuple(sorted(c)[2] for c in zip(*corners))
    r, g, b = ImageChops.difference(img, Image.new("RGB", img.size, key)).split()
    dist = ImageChops.lighter(ImageChops.lighter(r, g), b)
    flood = dist.point(lambda v: 0 if v < 26 else 255)
    for x, y in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        if flood.getpixel((x, y)) == 0:
            ImageDraw.floodfill(flood, (x, y), 128)
    outside = ImageChops.lighter(flood.point(lambda v: 255 if v == 128 else 0),
                                 dist.point(lambda v: 255 if v < 12 else 0).filter(ImageFilter.MinFilter(5)))
    band = outside.filter(ImageFilter.MaxFilter(7))        # le liseré mélangé au fond
    soft = dist.point(lambda v: min(max((v - 14) * 5, 0), 255))
    alpha = Image.composite(soft, Image.new("L", img.size, 255), band)
    alpha = Image.composite(Image.new("L", img.size, 0), alpha, outside)

    def clean(p, a):
        k = max(a / 255, .1)
        return tuple(round(min(max((v - (1 - k) * c) / k, 0), 255)) for v, c in zip(p, key)) + (a,)

    result = Image.new("RGBA", img.size)
    result.putdata([p + (a,) if a in (0, 255) else clean(p, a) for p, a in zip(img.get_flattened_data(), alpha.get_flattened_data())])
    return result


def main():
    count = 0
    for path in sorted(SRC.glob("*__*.png")):
        kind, name = path.stem.split("__")
        icon = remove_background(Image.open(path))
        if icon is None:
            print(f"À refaire : {name} n'a pas de fond uni")
            continue
        box = solid_box(icon)
        if box[0] <= 1 or box[1] <= 1 or box[2] >= icon.width - 1 or box[3] >= icon.height - 1:
            print(f"À vérifier : {name} touche le bord")
        icon = icon.crop(box)
        folder = OUT / kind
        (folder / "big").mkdir(parents=True, exist_ok=True)
        small = fit(icon, SMALL[kind], 1 if kind == "powers" else 4)
        small.save(folder / f"{name}.png")
        fit(icon, BIG, 8).save(folder / "big" / f"{name}.png")
        if kind != "powers":
            outline(small).save(folder / f"{name}_outline.png")
        count += 1
    print(f"{count} icônes")


if __name__ == "__main__":
    main()
