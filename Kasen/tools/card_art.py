"""Range les illustrations fournies dans le mod, en WebP (l'outil de paquet les sert sous leur nom en .png).

    uv run --with pillow,numpy,scipy tools/card_art.py <dossier d'images>

Le dossier contient cartes/, choix/, reliques/, potions/ et pouvoirs/ (une image par modèle, nommée comme lui), interface/,
animaux/, bras/ et base/kasen_base.png. Les images sont seulement recadrées, réduites, assombries, converties et détourées (cutout.py), jamais retouchées.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageOps

from cutout import bleed, cut

IMG = Path(__file__).resolve().parent.parent / "mod/pck/images"
MODEL_HEIGHT = 660   # les scènes l'affichent à 0,5 en combat


def save(image: Image.Image, name: str, **options) -> None:
    path = IMG / f"{name}.webp"
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path, method=6, exact=True, **options)   # exact : garde les couleurs sous la transparence


def small(image: Image.Image, width: int, height: int | None = None) -> Image.Image:
    return bleed(image.resize((width, height or width), Image.LANCZOS))


def outline(image: Image.Image) -> Image.Image:
    """La silhouette élargie de deux pixels, en blanc : le jeu la teinte et la met sous l'icône."""
    flat = Image.new("RGBA", image.size, (255, 255, 255, 0))
    flat.putalpha(image.getchannel("A").filter(ImageFilter.MaxFilter(5)))
    return flat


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


def icons(source: Path) -> int:
    count = 0
    for folder, kind, plural, size in (("reliques", "relic", "relics", 84), ("potions", "potion", "potions", 80), ("pouvoirs", "power", "powers", 64)):
        for path in sorted((source / folder).glob("*.png")):
            image = bleed(Image.open(path).convert("RGBA"))
            save(image, f"{plural}/{path.stem}", lossless=True)
            icon = small(image, size)
            save(icon, f"kasen/atlases/{kind}_atlas/{path.stem}", lossless=True)
            if kind != "power":
                save(outline(icon), f"kasen/atlases/{kind}_outline_atlas/{path.stem}", lossless=True)
            count += 1
    return count


def interface(folder: Path) -> None:
    for name, place, size in (
        ("energy_kasen", "packed/energy_icons", (147, 147)),
        ("kasen_energy_icon", "packed/sprite_fonts", (24, 24)),
        ("map_marker_kasen", "packed/map/icons", (49, 64)),
    ):
        save(small(Image.open(folder / f"{name}.png").convert("RGBA"), *size), f"{place}/{name}", lossless=True)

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
    icon = small(face, 85)
    save(icon, "ui/top_panel/character_icon_kasen", lossless=True)
    save(outline(icon), "ui/top_panel/character_icon_kasen_outline", lossless=True)


def fight(source: Path) -> None:
    """Les animaux, le bras détaché et les pastilles, deux fois plus grands qu'en combat et coupés au ras du dessin."""
    def place(path: Path, scale: float) -> None:
        image = Image.open(path).convert("RGBA")
        image = image.crop(image.getchannel("A").point(lambda a: 255 * (a > 128)).getbbox())
        save(small(image, round(image.width * scale), round(image.height * scale)), f"kasen/fight/{path.stem}", lossless=True)

    for animal, height in (("tiger", 340), ("young_dragon", 306), ("eagle", 272), ("raiju", 170)):
        top, bottom = Image.open(source / f"animaux/kasen_{animal}_idle.png").getchannel("A").getbbox()[1::2]
        for state in ("idle", "up", "act", "tired"):
            place(source / f"animaux/kasen_{animal}_{state}.png", height / (bottom - top))
    for path in sorted((source / "bras").glob("*.png")):
        place(path, .55)
    for path in sorted((source / "interface").glob("badge_*.png")):
        place(path, .7)


def model(path: Path) -> None:
    image = cut(Image.open(path))
    image = image.crop(image.getchannel("A").getbbox())   # les pieds touchent le bas de l'image
    image = image.resize((round(image.width * MODEL_HEIGHT / image.height), MODEL_HEIGHT), Image.LANCZOS)
    save(bleed(image), "kasen/model", lossless=True)


def main() -> None:
    source = Path(sys.argv[1])
    count = cards(source / "cartes", "kasen") + cards(source / "choix", "token")
    marks = icons(source)
    interface(source / "interface")
    fight(source)
    model(source / "base/kasen_base.png")
    print(f"{count} illustrations de cartes et {marks} icônes rangées, avec l'interface et le modèle")


main()
