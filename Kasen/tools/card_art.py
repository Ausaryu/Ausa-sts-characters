"""Range les illustrations fournies dans le mod, en WebP (l'outil de paquet les sert sous leur nom en .png).

    uv run --with pillow,numpy,scipy tools/card_art.py <dossier d'images>

Le dossier contient cartes/ et choix/ (une image par carte, nommée comme elle), interface/ et base/kasen_base.png.
Les images sont seulement recadrées, réduites, assombries, converties et détourées (cutout.py), jamais retouchées.
tools/placeholders.py ne redessine pas ce qui a son illustration.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageOps

from cutout import bleed, cut

IMG = Path(__file__).resolve().parent.parent / "mod/pck/images"
MODEL_HEIGHT = 660   # les scènes l'affichent à 0,5 en combat


def save(image: Image.Image, name: str, **options) -> None:
    path = IMG / f"{name}.webp"
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, method=6, exact=True, **options)   # exact : garde les couleurs sous la transparence
    path.with_suffix(".png").unlink(missing_ok=True)   # l'image provisoire porterait le même nom


def cards(folder: Path, pool: str) -> int:
    known = {p.stem for p in (IMG / f"packed/card_portraits/{pool}").iterdir()}
    files = sorted(folder.glob("*.png"))
    unknown = [p.stem for p in files if p.stem not in known]
    if unknown or not files:
        sys.exit(f"Cartes inconnues ou images absentes : {unknown or folder}")
    for path in files:
        image = Image.open(path).convert("RGB")
        save(ImageOps.fit(image, (1000, 760), Image.LANCZOS), f"packed/card_portraits/{pool}/{path.stem}", quality=92)
        save(ImageOps.fit(image, (250, 190), Image.LANCZOS), f"kasen/atlases/card_atlas/{pool}/{path.stem}", quality=95)
    return len(files)


def interface(folder: Path) -> None:
    save(Image.open(folder / "char_select_bg.png").convert("RGB"), "kasen/char_select_bg", quality=92)
    save(cut(Image.open(folder / "char_select_hero.png")), "kasen/char_select_hero", lossless=True)

    portrait = Image.open(folder / "char_select_kasen.png").convert("RGB")
    button = portrait.resize((132, 195), Image.LANCZOS)
    save(button, "packed/character_select/char_select_kasen", lossless=True)
    save(ImageEnhance.Brightness(button).enhance(.25), "packed/character_select/char_select_kasen_locked", lossless=True)

    face = portrait.crop((62, 52, 472, 462)).convert("RGBA")
    disc = Image.new("L", face.size)
    ImageDraw.Draw(disc).ellipse((0, 0, face.width - 1, face.height - 1), fill=255)
    face.putalpha(disc)
    icon = face.resize((85, 85), Image.LANCZOS)
    save(icon, "ui/top_panel/character_icon_kasen", lossless=True)
    outline = Image.new("RGBA", icon.size, (255, 255, 255, 0))   # le jeu la teinte
    outline.putalpha(icon.getchannel("A"))
    save(outline, "ui/top_panel/character_icon_kasen_outline", lossless=True)


def model(path: Path) -> None:
    image = cut(Image.open(path))
    image = image.crop(image.getchannel("A").getbbox())   # les pieds touchent le bas de l'image
    image = image.resize((round(image.width * MODEL_HEIGHT / image.height), MODEL_HEIGHT), Image.LANCZOS)
    save(bleed(image), "kasen/model", lossless=True)


def main() -> None:
    source = Path(sys.argv[1])
    count = cards(source / "cartes", "kasen") + cards(source / "choix", "token")
    interface(source / "interface")
    model(source / "base/kasen_base.png")
    print(f"{count} illustrations de cartes rangées, avec l'interface et le modèle")


main()
