#!/usr/bin/env python3
"""Prépare les illustrations de cartes dans mod/Doremi/images/cards (Pillow requis).

Deux sources : images/ (fournies, recadrées selon PROVIDED) et mod/art/cards/generated/<Carte>.png (générées, voir prompts.json).
"""
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "mod/Doremi/images/cards"
NORMAL, ANCIENT = (750, 570), (606, 852)
ANCIENT_CARDS = {"BakuFeast", "DreamWorld"}

# Carte : (numéro de l'image dans images/ trié par nom, centre x, centre y, largeur du cadre), en fractions de l'image.
PROVIDED = {
    "LightSleeper": (0, .50, .50, 1), "DreamSelf": (1, .48, .36, .95), "RudeAwakening": (2, .52, .45, 1),
    "DeepSleep": (3, .45, .50, 1), "SharedFlock": (4, .50, .72, 1), "SweetDreams": (5, .50, .47, 1),
    "LucidDream": (6, .50, .22, 1), "DeepDreamer": (7, .50, .32, 1), "DreamWorld": (8, .50, .50, 1),
    "CountSheep": (9, .47, .55, .92), "PowerNap": (10, .50, .41, .86), "DreamForm": (11, .50, .42, 1),
    "PillowThrow": (12, .50, .27, 1), "BridgeOfDreams": (13, .50, .45, .92), "SlumberParty": (14, .37, .37, .66),
    "HauntedNights": (15, .55, .50, 1), "DreamJournal": (16, .47, .45, .92), "CollectiveUnconscious": (17, .52, .55, 1),
    "PavorNocturnus": (18, .50, .36, 1), "DreamWithinADream": (19, .55, .45, .95), "RecurringDream": (20, .42, .50, .95),
    "Lucidity": (22, .50, .24, 1), "FluffyWool": (23, .48, .52, .74),
    "DefendDoremi": (24, .45, .45, .90), "WishfulThinking": (25, .50, .33, 1), "MorningLight": (26, .50, .50, 1),
    "SharedNightmare": (27, .50, .50, 1), "HalfAsleep": (28, .50, .335, .56), "BedtimeStory": (29, .52, .34, .96),
    "Reverie": (30, .62, .42, .80), "Daydream": (31, .55, .50, 1), "SleepDebt": (32, .52, .27, .95),
    "BakuAppetite": (33, .50, .32, 1), "WakingNightmare": (34, .43, .48, .70), "Yawn": (35, .50, .36, .98),
    "Dreamweaver": (36, .50, .44, .97), "Tiptoe": (37, .50, .50, .84),
}


def slug(name):
    """PillowThrow → pillow_throw, comme les identifiants du jeu (voir Core/Art.cs)."""
    return re.sub(r"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", "_", name).lower()


def crop(img, size, cx=.5, cy=.5, width=1.):
    ratio = size[0] / size[1]
    w = min(img.width * width, img.height * ratio)
    h = w / ratio
    left = max(min(img.width * cx - w / 2, img.width - w), 0)
    top = max(min(img.height * cy - h / 2, img.height - h), 0)
    return img.resize(size, Image.LANCZOS, (left, top, min(left + w, img.width), min(top + h, img.height)))


def flatten_checkerboard(img, color=(92, 74, 160)):
    """Remplace un faux damier de transparence (deux gris) par un fond uni."""
    data = [color if max(p) - min(p) <= 6 and 100 <= p[0] <= 170 else p for p in img.get_flattened_data()]
    img.putdata(data)
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    sources = sorted(p for p in (ROOT / "images").iterdir() if p.is_file())
    done = set()
    for name, (index, cx, cy, width) in PROVIDED.items():
        img = Image.open(sources[index]).convert("RGB")
        if index == 1:
            img = flatten_checkerboard(img)
        crop(img, ANCIENT if name in ANCIENT_CARDS else NORMAL, cx, cy, width).save(OUT / f"{slug(name)}.png")
        done.add(name)
    for path in sorted((ROOT / "mod/art/cards/generated").glob("*.png")):
        name = path.stem
        crop(Image.open(path).convert("RGB"), ANCIENT if name in ANCIENT_CARDS else NORMAL).save(OUT / f"{slug(name)}.png")
        done.add(name)
    cards = set()
    for source in (ROOT / "mod/src/Cards").glob("*Cards.cs"):
        cards |= set(re.findall(r"public sealed class (\w+)\(", source.read_text()))
    print(f"{len(done)} illustrations pour {len(cards)} cartes")
    if cards - done:
        print("Sans illustration :", ", ".join(sorted(cards - done)))
    if done - cards:
        print("Carte inconnue :", ", ".join(sorted(done - cards)))


if __name__ == "__main__":
    main()
