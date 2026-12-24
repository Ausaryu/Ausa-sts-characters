#!/usr/bin/env python3
"""Images des effets de combat, toutes prises telles quelles dans mod/art/doremy_sheet.png (Pillow).

Chaque effet devient une bande d'images de même taille dans mod/Doremi/images/vfx/. Les effets à teinter ont en plus
une version grise (« _g ») que le jeu colore. Utilisées par mod/src/Core/DreamVfx.cs, qui répète le nombre d'images.
"""
from PIL import Image, ImageChops

from sprites import BORDER, OUT, SHEET, cells, cut_out, difference, read_cells

DEST = OUT / "images/vfx"
STRIPS = {
    "burst": cells(2, 0, 6), "ground": cells(14, 6, 8), "splat": cells(25, 10, 12), "rings": cells(12, 4, 5),
    "bubbles": cells(12, 3, 3), "orb": cells(14, 0, 2), "swirl": cells(16, 13, 13), "blade": cells(12, 0, 0),
    "dot": cells(10, 15, 15), "sphere": cells(0, 2, 3), "flash": cells(0, 4, 4),
    "pillow": cells(16, 12, 12), "balloon": cells(18, 8, 8), "balloons": cells(18, 6, 6), "sheep": cells(24, 4, 4),
    "ram": cells(3, 5, 9), "ram_ride": cells(3, 0, 4), "moon_ride": cells(11, 1, 2), "beast": cells(23, 7, 11),
}
TINTED = ("burst", "ground", "splat", "rings", "orb", "blade", "dot", "swirl")
# Morceaux d'une case composite : (case, zone).
PARTS = {"wool": ((15, 18), (0, 65, 31, 97)), "ball": ((15, 18), (0, 102, 80, 178)), "page": ((21, 1), (133, 74, 160, 116))}


def grey(img):
    """Valeur de chaque pixel, à mi-chemin entre sa composante la plus forte et sa luminance : l'ombrage reste lisible une fois teinté."""
    r, g, b, a = img.split()
    value = ImageChops.lighter(ImageChops.lighter(r, g), b)
    out = Image.merge("RGB", [Image.blend(value, img.convert("L"), .4)] * 3).convert("RGBA")
    out.putalpha(a)
    return out


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    cell = read_cells(Image.open(SHEET).convert("RGB"))
    images = {name: [cut_out(cell[k]) for k in keys] for name, keys in STRIPS.items()}
    for name, (key, box) in PARTS.items():
        part = cell[key].crop(box)
        img = cut_out(part)
        img.putalpha(ImageChops.darker(img.getchannel("A"), difference(part, BORDER).point(lambda v: 0 if v <= 2 else 255)))
        images[name] = [img]
    for name, frames in images.items():
        # Même rognage pour toute la bande : les images restent alignées entre elles.
        w, h = max(f.width for f in frames), max(f.height for f in frames)
        boxes = [f.getbbox() for f in frames]
        box = min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes)
        fw, fh = box[2] - box[0] + 2, box[3] - box[1] + 2
        strip = Image.new("RGBA", (fw * len(frames), fh))
        for i, f in enumerate(frames):
            strip.paste(f.crop(box), (i * fw + 1, 1))
        strip.save(DEST / f"{name}.png")
        if name in TINTED:
            grey(strip).save(DEST / f"{name}_g.png")
    print(f"{len(list(DEST.glob('*.png')))} bandes d'effets")


if __name__ == "__main__":
    main()
