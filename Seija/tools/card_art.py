"""Range les vraies illustrations de cartes dans le mod, en WebP (l'outil de paquet les sert sous leur nom en .png).

    uv run --with pillow tools/card_art.py <dossier d'images> [carte…]

Une image par carte, nommée comme elle (seija_looter.png), recadrée au centre en 1000 × 760 et en 250 × 190.
tools/art.py ne redessine plus une carte qui a son illustration.
"""
import sys
from pathlib import Path

from PIL import Image, ImageOps

IMG = Path(__file__).resolve().parent.parent / "mod/pck/images"
BIG, SMALL = IMG / "packed/card_portraits/seija", IMG / "seija/atlases/card_atlas/seija"


def main() -> None:
    source, wanted = Path(sys.argv[1]), set(sys.argv[2:])
    known = {p.stem for p in BIG.iterdir()}
    files = [p for p in sorted(source.glob("*.png")) if not wanted or p.stem in wanted]
    unknown = [p.stem for p in files if p.stem not in known] + sorted(wanted - {p.stem for p in files})
    if unknown or not files:
        sys.exit(f"Cartes inconnues ou images absentes : {unknown or source}")
    for path in files:
        image = Image.open(path).convert("RGB")
        for folder, size, quality in ((BIG, (1000, 760), 92), (SMALL, (250, 190), 95)):
            ImageOps.fit(image, size, Image.LANCZOS).save(folder / f"{path.stem}.webp", quality=quality, method=6)
            (folder / f"{path.stem}.png").unlink(missing_ok=True)   # l'image provisoire porterait le même nom
    print(f"{len(files)} illustrations rangées")


main()
