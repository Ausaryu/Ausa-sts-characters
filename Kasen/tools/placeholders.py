"""Dessine les images provisoires de Kasen dans mod/pck : aplats, symboles abstraits, nom ou initiales, une couleur par style.
Une image fournie dans art/ sous le même nom (kasen_grip.png) remplace la provisoire.

    uv run --with pillow tools/placeholders.py
"""
import json
import math
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parent.parent
SRC, IMG, ART = ROOT / "mod/src", ROOT / "mod/pck/images", ROOT / "art"
TEXTS = ROOT / "mod/pck/Kasen/localization/eng"
STYLES = {"Pack": ((214, 132, 58), (74, 38, 20)), "Arm": ((196, 78, 84), (66, 20, 34)), "Hermit": ((86, 158, 138), (18, 54, 56)),
          "Basic": ((206, 126, 148), (68, 26, 46))}
LIGHT = (250, 240, 226)


def slug(name):
    return re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name).lower()


def classes(path, bases):
    return re.findall(rf"public sealed class (\w+)(?:\(\))?\s*:\s*(?:{bases})\b", path.read_text(encoding="utf-8"))


def titles(name):
    data = json.loads((TEXTS / f"{name}.json").read_text(encoding="utf-8"))
    return {key.rsplit(".", 1)[0].lower(): text for key, text in data.items() if key.endswith(".title")}


def font(size):
    return ImageFont.load_default(size)


def save(image, path):
    out = IMG / path
    out.parent.mkdir(parents=True, exist_ok=True)
    image.save(out, optimize=True)


def provided(name, size):
    path = ART / f"{name}.png"
    return ImageOps.fit(Image.open(path).convert("RGBA"), size, Image.LANCZOS) if path.exists() else None


def symbol(draw, x, y, r, seed, fill):
    """Un polygone, une étoile ou des anneaux, tirés du nom : de quoi distinguer deux images."""
    sides, turn = 3 + seed % 5, seed % 7 / 7
    if seed % 3 == 2:
        for k in range(1, 4):
            draw.ellipse((x - r * k / 3, y - r * k / 3, x + r * k / 3, y + r * k / 3), outline=fill, width=max(2, round(r / 10)))
        return
    points = []
    for i in range(sides * (1 + seed % 3)):
        reach = r * (.5 if seed % 3 == 1 and i % 2 else 1)
        angle = math.tau * (i / (sides * (1 + seed % 3)) + turn)
        points.append((x + reach * math.sin(angle), y - reach * math.cos(angle)))
    draw.polygon(points, fill=fill)


def seed_of(name):
    return sum((i + 1) * ord(c) for i, c in enumerate(name))


def card(name, title, style):
    light, dark = STYLES[style]
    image = Image.new("RGB", (1000, 760), dark)
    draw = ImageDraw.Draw(image)
    draw.ellipse((200, 30, 800, 630), fill=light)
    symbol(draw, 500, 330, 210, seed_of(name), dark)
    draw.text((500, 690), title, fill=LIGHT, font=font(64), anchor="mm")
    return image


def icon(name, size, color):
    image = Image.new("RGBA", (size * 2, size * 2))
    draw = ImageDraw.Draw(image)
    margin = size * .12
    draw.ellipse((margin, margin, 2 * size - margin, 2 * size - margin), fill=(*color[1], 255), outline=(*LIGHT, 255), width=round(size * .07))
    words = [word for word in re.sub(r"kasen_|_kasen|_power$", "", name).split("_") if word != "the"]
    letters = words[0][:2] if len(words) == 1 else "".join(word[0] for word in words[:3])
    draw.text((size, size), letters.upper(), fill=(*color[0], 255), font=font(size * (.9 if len(letters) < 3 else .65)), anchor="mm")
    return image.resize((size, size), Image.LANCZOS)


def outline(image):
    """La même silhouette en blanc : le jeu la teinte."""
    flat = Image.new("RGBA", image.size, (255, 255, 255, 0))
    flat.putalpha(image.getchannel("A"))
    return flat


def cards():
    names = titles("cards")
    for style in STYLES:
        for cls in classes(SRC / f"Cards/{style}Cards.cs", "KasenCard|HoldingStrike|AnimalChoice"):
            name = slug(cls)
            image = (provided(name, (1000, 760)) or card(name, names[name], style)).convert("RGB")
            pool = "token" if name.endswith("_choice") else "kasen"
            save(image, f"packed/card_portraits/{pool}/{name}.png")
            save(image.resize((250, 190), Image.LANCZOS), f"kasen/atlases/card_atlas/{pool}/{name}.png")


def items():
    relics = [name for file in ("Animals", "KasenRelics") for name in classes(SRC / f"Relics/{file}.cs", "KasenRelic|KasenBond|KasenAnimal|KasenFlute")]
    for name in [*map(slug, relics), "yummy_cookie_kasen"]:
        image = provided(name, (256, 256)) or icon(name, 256, STYLES["Pack"])
        save(image, f"relics/{name}.png")
        save(image.resize((84, 84), Image.LANCZOS), f"kasen/atlases/relic_atlas/{name}.png")
        save(outline(image).resize((84, 84), Image.LANCZOS), f"kasen/atlases/relic_outline_atlas/{name}.png")
    for name in map(slug, classes(SRC / "Potions/KasenPotions.cs", "KasenPotion")):
        image = provided(name, (320, 320)) or icon(name, 320, STYLES["Hermit"])
        save(image, f"potions/{name}.png")
        save(image.resize((80, 80), Image.LANCZOS), f"kasen/atlases/potion_atlas/{name}.png")
        save(outline(image).resize((80, 80), Image.LANCZOS), f"kasen/atlases/potion_outline_atlas/{name}.png")
    for name in map(slug, classes(SRC / "Powers/KasenPowers.cs", "KasenPower|KasenVow")):
        image = provided(name, (256, 256)) or icon(name, 256, STYLES["Arm"])
        save(image, f"powers/{name}.png")
        save(image.resize((64, 64), Image.LANCZOS), f"kasen/atlases/power_atlas/{name}.png")


def interface():
    for name, path, size in (
        ("energy_kasen", "packed/energy_icons/energy_kasen.png", (147, 147)),
        ("kasen_energy_icon", "packed/sprite_fonts/kasen_energy_icon.png", (24, 24)),
        ("character_icon_kasen", "ui/top_panel/character_icon_kasen.png", (85, 85)),
        ("map_marker_kasen", "packed/map/icons/map_marker_kasen.png", (49, 64)),
        ("char_select_kasen", "packed/character_select/char_select_kasen.png", (132, 195)),
    ):
        image = provided(name, size)
        if image is None:
            image = Image.new("RGBA", size)
            side = min(size)
            image.alpha_composite(icon("kasen", side, STYLES["Basic"]), ((size[0] - side) // 2, (size[1] - side) // 2))
        save(image, path)
        if name == "character_icon_kasen":
            save(outline(image), "ui/top_panel/character_icon_kasen_outline.png")
        if name == "char_select_kasen":
            dark = Image.new("RGBA", size, (30, 26, 32, 0))
            dark.putalpha(image.getchannel("A"))
            save(dark, "packed/character_select/char_select_kasen_locked.png")


cards()
items()
interface()
print(sum(1 for _ in IMG.rglob("*.png")), "images")
