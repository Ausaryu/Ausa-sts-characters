#!/usr/bin/env python3
"""Prépare les images fournies dans mod/art/pack : icône, portrait, écran de sélection, mains et une relique (Pillow requis).

Rien n'est redessiné : recadrage et mise à l'échelle vers mod/Momiji/images/character, plus les deux scènes associées.
Le modèle animé est à part (model_layers.py, model_rig.py).
"""
from pathlib import Path

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parent.parent
PACK, OUT, SCENES = ROOT / "mod/art/pack", ROOT / "mod/Momiji/images/character", ROOT / "mod/Momiji/scenes"
RES = "res://Momiji/images/character"
HAND_SIZE, HAND_TIP = (422, 1200), (179, 25)   # image du jeu, et point visé par l'index dedans
HAND_SCALE = 1.12                              # le bas fondu de la manche sort du cadre
FACE_X = .47                                   # centre du visage dans le portrait


def fit(img, size, margin):
    scale = (size - 2 * margin) / max(img.size)
    small = img.resize([max(1, round(v * scale)) for v in img.size], Image.LANCZOS)
    canvas = Image.new("RGBA", (size, size))
    canvas.paste(small, ((size - small.width) // 2, (size - small.height) // 2))
    return canvas


def solid_box(img):
    return img.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()


def outline(small):
    alpha, grown = small.getchannel("A"), Image.new("L", small.size)
    for dx in range(-2, 3):
        for dy in range(-2, 3):
            grown = ImageChops.lighter(grown, ImageChops.offset(alpha, dx, dy))
    white = Image.new("RGBA", small.size, "white")
    white.putalpha(grown)
    return white


def cut(name):
    img = Image.open(PACK / name).convert("RGBA")
    return img.crop(solid_box(img))


def icon():
    wolf = cut("character_icon_wolf.png")
    small = fit(wolf, 85, 3)
    small.save(OUT / "icon.png")
    outline(small).save(OUT / "icon_outline.png")
    fit(wolf, 64, 0).save(OUT / "map_marker.png")


def relic():
    """Le bouclier, première icône du personnage, sert à la Rondache laquée."""
    shield = cut("character_icon_momiji.png")
    folder = ROOT / "mod/Momiji/images/relics"
    (folder / "big").mkdir(parents=True, exist_ok=True)
    small = fit(shield, 88, 4)
    small.save(folder / "lacquered_buckler.png")
    outline(small).save(folder / "lacquered_buckler_outline.png")
    fit(shield, 256, 8).save(folder / "big/lacquered_buckler.png")


def hands():
    point = Image.open(PACK / "multiplayer_hand_momiji_point.png").convert("RGBA")
    left, top, right, _ = solid_box(point)
    row = solid_box(point.crop((0, top, point.width, top + 12)))
    tip = ((row[0] + row[2]) / 2, top)
    for gesture in ("point", "rock", "paper", "scissors"):
        hand = Image.open(PACK / f"multiplayer_hand_momiji_{gesture}.png").convert("RGBA")
        hand = hand.resize([round(v * HAND_SCALE) for v in hand.size], Image.LANCZOS)
        canvas = Image.new("RGBA", HAND_SIZE)
        canvas.paste(hand, tuple(round(t - s * HAND_SCALE) for t, s in zip(HAND_TIP, tip)))
        canvas.save(OUT / f"hand_{gesture}.png")


def select():
    Image.open(PACK / "character_select_momiji.png").convert("RGB").save(OUT / "select_bg.png")
    art = Image.open(PACK / "character_portrait_momiji.png").convert("RGB")
    width = round(art.height * 132 / 195)
    left = min(max(round(art.width * FACE_X) - width // 2, 0), art.width - width)
    button = art.crop((left, 0, left + width, art.height)).resize((132, 195), Image.LANCZOS)
    button.save(OUT / "select.png")
    Image.eval(button.convert("L"), lambda v: v * 2 // 5).convert("RGB").save(OUT / "select_locked.png")


FULL = "anchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\ngrow_horizontal = 2\ngrow_vertical = 2\nmouse_filter = 2\n"


def scene(name, texture, body):
    (SCENES / name).write_text(f'[gd_scene load_steps=2 format=3]\n\n[ext_resource type="Texture2D" path="{RES}/{texture}" id="art"]\n\n{body}')


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    icon()
    relic()
    hands()
    select()
    scene("momiji_icon.tscn", "icon.png", '[node name="CharacterIcon" type="TextureRect"]\n' + FULL
          + 'texture = ExtResource("art")\nexpand_mode = 1\nstretch_mode = 5\n')
    # Le conteneur du jeu déborde de l'écran (2560×1200, échelle 1,1) : marges ramenant l'image à la partie visible.
    scene("momiji_select_bg.tscn", "select_bg.png", '[node name="MomijiSelectBg" type="Control"]\nlayout_mode = 3\n' + FULL
          + '\n[node name="Art" type="TextureRect" parent="."]\nlayout_mode = 1\n' + FULL
          + 'offset_left = 440.0\noffset_top = 105.0\noffset_right = -315.0\noffset_bottom = -70.0\n'
          + 'texture = ExtResource("art")\nexpand_mode = 1\nstretch_mode = 6\n')


if __name__ == "__main__":
    main()
