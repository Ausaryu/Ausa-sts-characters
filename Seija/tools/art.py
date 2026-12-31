"""Dessine toutes les images provisoires de Seija dans mod/pck, d'après les classes du code. À remplacer par de vraies illustrations.

    uv run --with pillow tools/art.py
"""
import colorsys
import math
import random
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
SRC, PCK = ROOT / "mod/src", ROOT / "mod/pck"
IMG = PCK / "images"
RED, DARK, WHITE, GOLD, BLUE = (200, 48, 62), (44, 14, 30), (246, 236, 226), (232, 186, 84), (86, 120, 214)


def slug(name: str) -> str:
    return re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name).lower()


def classes(folder: str, bases: str) -> list[str]:
    text = "\n".join(p.read_text() for p in sorted((SRC / folder).glob("*.cs")))
    return re.findall(rf"public sealed class (\w+)(?:\(\))?\s*:\s*(?:{bases})(?!\w)", text)


def save(image: Image.Image, path: str) -> None:
    out = IMG / (path + ".png")
    out.parent.mkdir(parents=True, exist_ok=True)
    image.save(out, optimize=True)


def arrow(draw: ImageDraw.ImageDraw, x: float, y: float, r: float, down: bool, fill) -> None:
    """Une flèche pleine de rayon r centrée en (x, y)."""
    s = -1 if down else 1
    draw.polygon([(x + dx * r, y - s * dy * r) for dx, dy in
                  ((0, 1), (.85, .1), (.35, .1), (.35, -1), (-.35, -1), (-.35, .1), (-.85, .1))], fill=fill)


def gradient(size, top, bottom) -> Image.Image:
    strip = Image.new("RGB", (1, size[1]))
    for y in range(size[1]):
        t = y / max(1, size[1] - 1)
        strip.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return strip.resize(size)


def portrait(name: str) -> Image.Image:
    """Deux mondes de part et d'autre d'une ligne : celui du bas est le reflet retourné de l'autre."""
    rng = random.Random(name)
    w, h = 1000, 760
    hue = rng.choice((.97, .0, .03, .62, .72, .85))
    light = tuple(round(255 * c) for c in colorsys.hsv_to_rgb(hue, .62, .85))
    deep = tuple(round(255 * c) for c in colorsys.hsv_to_rgb((hue + .08) % 1, .75, .22))
    half = gradient((w, h // 2 + 60), deep, light)
    d = ImageDraw.Draw(half, "RGBA")
    for _ in range(rng.randint(14, 26)):
        x, y, r = rng.uniform(0, w), rng.uniform(0, h / 2), rng.uniform(8, 40)
        shape = rng.randrange(3)
        color = (*rng.choice((WHITE, RED, GOLD, BLUE)), rng.randint(110, 230))
        if shape == 0:
            d.ellipse((x - r, y - r, x + r, y + r), fill=color, outline=(*WHITE, 230), width=4)
        elif shape == 1:
            a = rng.uniform(0, math.tau)
            d.line((x, y, x + 5 * r * math.cos(a), y + 5 * r * math.sin(a)), fill=color, width=round(r / 5) + 2)
        else:
            arrow(d, x, y, r, rng.random() < .5, color)
    base = h / 2 + 60
    for i in range(6):
        x, hh = i * 200 + rng.uniform(-40, 40), rng.uniform(60, 190)
        d.polygon([(x - 120, base), (x, base - hh), (x + 120, base)], fill=(*DARK, 235))
    top = half.crop((0, 0, w, h // 2))
    image = Image.new("RGB", (w, h))
    image.paste(half.crop((0, 60, w, h // 2 + 60)), (0, 0))
    image.paste(top.transpose(Image.ROTATE_180).filter(ImageFilter.GaussianBlur(2)).point(lambda v: round(v * .72)), (0, h // 2))
    d = ImageDraw.Draw(image, "RGBA")
    d.line((0, h / 2, w, h / 2), fill=(*WHITE, 220), width=5)
    return image


def emblem(name: str, size: int, down: bool | None = None, bold: bool = False) -> Image.Image:
    """Une icône sur fond transparent, tirée du nom."""
    rng = random.Random(name)
    n = 4 * size
    image = Image.new("RGBA", (n, n))
    d = ImageDraw.Draw(image)
    m, color = n * .08, rng.choice((RED, BLUE, GOLD, (150, 70, 170)))
    d.ellipse((m, m, n - m, n - m), fill=(*DARK, 255), outline=(*WHITE, 255), width=round(n * .05))
    if down is None:
        arrow(d, n * .36, n * .5, n * .22, False, (*color, 255))
        arrow(d, n * .64, n * .5, n * .22, True, (*WHITE, 255))
        for k in range(rng.randint(1, 5)):
            a = k * math.tau / 5 + rng.random()
            x, y, r = n / 2 + n * .36 * math.cos(a), n / 2 + n * .36 * math.sin(a), n * .035
            d.ellipse((x - r, y - r, x + r, y + r), fill=(*GOLD, 255))
    else:
        arrow(d, n * .5, n * .5, n * .3, down, (*(RED if down else WHITE), 255))
        if bold:
            d.arc((m * 2, m * 2, n - m * 2, n - m * 2), 0, 360, fill=(*GOLD, 255), width=round(n * .05))
    return image.resize((size, size), Image.LANCZOS)


def outline(image: Image.Image) -> Image.Image:
    alpha = image.getchannel("A").filter(ImageFilter.MaxFilter(5))
    out = Image.new("RGBA", image.size, (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def seija(size, grey: bool = False) -> Image.Image:
    """Une silhouette simple : cheveux noirs à mèches blanche et rouge, deux petites cornes, robe blanche à flèches."""
    s = 4
    w, h = size[0] * s, size[1] * s
    image = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(image)
    u, cx, cy = min(w, h) / 100, w / 2, h * .46
    p = lambda x, y: (cx + x * u, cy + y * u)
    box = lambda x0, y0, x1, y1: (*p(x0, y0), *p(x1, y1))
    d.polygon([p(-15, 18), p(15, 18), p(42, 75), p(-42, 75)], fill=(*WHITE, 255))
    for i, x in enumerate((-22, -7, 8, 23)):
        arrow(d, *p(x, 60 if i % 2 else 48), 5 * u, i % 2 == 0, (*(RED if i % 2 else DARK), 255))
    d.ellipse(box(-29, -34, 29, 28), fill=(30, 22, 34, 255))
    d.polygon([p(-29, 0), p(-36, 26), p(-14, 20)], fill=(30, 22, 34, 255))
    d.polygon([p(29, 0), p(36, 26), p(14, 20)], fill=(30, 22, 34, 255))
    for x in (-13, 13):
        d.polygon([p(x - 5, -29), p(x * 1.25, -46), p(x + 5, -29)], fill=(*GOLD, 255))
    d.ellipse(box(-20, -16, 20, 24), fill=(250, 222, 200, 255))
    d.polygon([p(-24, -12), p(0, -28), p(24, -12), p(14, 0), p(7, -9), p(-2, 1), p(-9, -8), p(-17, 2)], fill=(30, 22, 34, 255))
    d.polygon([p(-4, -27), p(6, -25), p(-2, 2), p(-8, -7)], fill=(*RED, 255))
    d.polygon([p(7, -26), p(13, -22), p(11, -2), p(6, -9)], fill=(*WHITE, 255))
    for x in (-9, 9):
        d.ellipse(box(x - 4, 1, x + 4, 11), fill=(*RED, 255))
        d.ellipse(box(x - 1.5, 3, x + 1.5, 10), fill=(*DARK, 255))
    d.chord(box(-7, 10, 9, 20), 0, 180, fill=(*DARK, 255))
    d.ellipse(box(-1, 14, 6, 22), fill=(230, 90, 100, 255))
    image = image.resize(size, Image.LANCZOS)
    if grey:
        a = image.getchannel("A")
        image = Image.merge("RGBA", (*[image.convert("L").point(lambda v: round(v * .35))] * 3, a))
    return image


def over(back: Image.Image, front: Image.Image) -> Image.Image:
    return Image.alpha_composite(back.convert("RGBA"), front)


def main() -> None:
    cards = classes("Cards", r"SeijaCard|TwoFacedCard|TwoFacedStrike|SeijaPowerCard<\w+>")
    for name in cards:
        if (IMG / f"packed/card_portraits/seija/{slug(name)}.webp").exists():   # vraie illustration : tools/card_art.py
            continue
        image = portrait(name)
        save(image, f"packed/card_portraits/seija/{slug(name)}")
        save(image.resize((250, 190), Image.LANCZOS), f"seija/atlases/card_atlas/seija/{slug(name)}")
    powers = classes("Powers", "SeijaPower|TemporaryStrengthPower")
    for name in powers:
        down = True if name == "SeijaReversedPower" else None
        save(emblem(name, 256, down), f"powers/{slug(name)}")
        save(emblem(name, 64, down), f"seija/atlases/power_atlas/{slug(name)}")
    relics = [slug(n) for n in classes("Relics", "SeijaRelic")]
    for name in [*relics, "yummy_cookie_seija"]:
        save(emblem(name, 256), f"relics/{name}")
        small = emblem(name, 84)
        save(small, f"seija/atlases/relic_atlas/{name}")
        save(outline(small), f"seija/atlases/relic_outline_atlas/{name}")
    potions = [slug(n) for n in classes("Potions", "PotionModel")]
    for name in potions:
        n = 320
        flask = Image.new("RGBA", (n, n))
        d = ImageDraw.Draw(flask)
        d.rectangle((130, 215, 190, 290), fill=(*GOLD, 255), outline=(*DARK, 255), width=8)
        d.ellipse((60, 20, 260, 230), fill=(*RED, 235), outline=(*WHITE, 255), width=12)
        arrow(d, 160, 125, 60, True, (*WHITE, 255))
        small = flask.resize((80, 80), Image.LANCZOS)
        save(flask, f"potions/{name}")
        save(small, f"seija/atlases/potion_atlas/{name}")
        save(outline(small), f"seija/atlases/potion_outline_atlas/{name}")
    for down in (False, True):
        for contrary in (False, True):
            save(emblem("face", 144, down, contrary), f"seija/face_{'reversed' if down else 'upright'}{'_contrary' if contrary else ''}")
    save(over(gradient((132, 195), DARK, RED), seija((132, 195))), "packed/character_select/char_select_seija")
    save(over(gradient((132, 195), (18, 14, 20), (70, 60, 70)), seija((132, 195), True)), "packed/character_select/char_select_seija_locked")
    icon = seija((85, 85))
    save(icon, "ui/top_panel/character_icon_seija")
    save(outline(icon), "ui/top_panel/character_icon_seija_outline")
    save(seija((49, 64)), "packed/map/icons/map_marker_seija")
    save(emblem("energy", 147, True), "packed/energy_icons/energy_seija")
    save(emblem("energy", 24, True), "packed/sprite_fonts/seija_energy_icon")
    save(portrait("char_select").resize((2560, 1200), Image.LANCZOS), "seija/char_select_bg")
    save(seija((1000, 1000)), "seija/char_select_hero")
    print(f"{len(cards)} cartes, {len(powers)} pouvoirs, {len(relics)} reliques, {len(potions)} potion(s)")


main()
