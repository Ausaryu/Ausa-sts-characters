#!/usr/bin/env python3
"""Prépare les illustrations de cartes dans mod/Momiji/images/cards (Pillow requis).

Sources, nommées d'après la carte (Pawn.png, StrikeMomiji.png…) :
  mod/art/cards/generated/  objets, animaux et paysages (ComfyUI, voir prompts.json)
  mod/art/cards/codex/      cartes où l'on voit Momiji, à déposer ici ; elles passent devant les autres
"""
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "mod/Momiji/images/cards"
NORMAL, ANCIENT = (750, 570), (606, 852)
ANCIENT_CARDS = {"RavineHunt", "MountainPass"}


def slug(name):
    """FirstBlood → first_blood, comme les identifiants du jeu (voir Core/Art.cs)."""
    return re.sub(r"(?<=[a-z0-9])(?=[A-Z])", "_", name).lower()


def crop(img, size):
    ratio = size[0] / size[1]
    w = min(img.width, img.height * ratio)
    h = w / ratio
    left, top = (img.width - w) / 2, (img.height - h) / 2
    return img.resize(size, Image.LANCZOS, (left, top, left + w, top + h))


def main():
    cards = set()
    for source in (ROOT / "mod/src/Cards").glob("*Cards.cs"):
        cards |= set(re.findall(r"public sealed class (\w+)\(", source.read_text()))
    found = {}
    for folder in ("generated", "codex"):
        found |= {p.stem: p for p in (ROOT / "mod/art/cards" / folder).iterdir() if p.suffix.lower() in (".png", ".jpg", ".jpeg", ".webp")}
    OUT.mkdir(parents=True, exist_ok=True)
    for name in sorted(found.keys() & cards):
        crop(Image.open(found[name]).convert("RGB"), ANCIENT if name in ANCIENT_CARDS else NORMAL).save(OUT / f"{slug(name)}.png")
    print(f"{len(found.keys() & cards)} illustrations pour {len(cards)} cartes")
    if cards - found.keys():
        print("Sans illustration :", ", ".join(sorted(cards - found.keys())))
    if found.keys() - cards:
        print("Carte inconnue :", ", ".join(sorted(found.keys() - cards)))


if __name__ == "__main__":
    main()
