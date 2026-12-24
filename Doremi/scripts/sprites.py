#!/usr/bin/env python3
"""Images d'interface de Doremy (icônes, mains, écran de sélection) et leurs scènes.

Contient aussi la lecture de la planche mod/art/doremy_sheet.png, d'où viennent les effets de combat (scripts/vfx.py).
Le personnage animé est produit par scripts/model_layers.py puis scripts/model_rig.py.
"""
from pathlib import Path
from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parent.parent
SHEET = ROOT / "mod/art/doremy_sheet.png"
OUT = ROOT / "mod/Doremi"
RES = "res://Doremi"
BACKGROUND, BORDER = (147, 187, 236), (27, 89, 153)

def cells(row, first, last):
    return [(row, c) for c in range(first, last + 1)]

HAND_SCALE = 1.07
HAND_TIP_SOURCE, HAND_TIP = (166, 108), (179, 25)   # bout de l'index : dans mod/art, puis dans l'image du jeu
BUTTON_CENTER = 0.47                     # centre du visage dans select_button.png (0 = gauche, 1 = droite)


def difference(img, color):
    r, g, b = ImageChops.difference(img, Image.new("RGB", img.size, color)).split()
    return ImageChops.lighter(ImageChops.lighter(r, g), b)


def read_cells(sheet):
    """Rangées repérées par le fond clair, colonnes séparées par un trait de la couleur de bordure."""
    w, h = sheet.size
    rows, y = [], 0
    profile = difference(sheet, BACKGROUND).point(lambda v: 255 if v <= 2 else 0).resize((1, h), Image.BOX).load()
    while y < h:
        start = y
        while y < h and profile[0, y] > 3:
            y += 1
        if y - start > 40:
            rows.append((start, y))
        y += 1
    content = difference(sheet, BORDER).point(lambda v: 0 if v <= 2 else 255)
    result = {}
    for r, (top, bottom) in enumerate(rows):
        band = content.crop((0, top, w, bottom))
        columns, x, c = band.resize((w, 1), Image.BOX).load(), 0, 0
        while x < w:
            start = x
            while x < w and columns[x, 0] > 8:
                x += 1
            if x - start > 20:
                box = band.crop((start, 0, x, bottom - top)).getbbox()
                result[r, c] = sheet.crop((start, top + box[1], x, top + box[3]))
                c += 1
            x += 1
    return result


def cut_out(cell):
    alpha = difference(cell, BACKGROUND).point(lambda v: 0 if v <= 2 else 255)
    out = cell.convert("RGBA")
    out.putalpha(alpha)
    return out


def save(img, name):
    path = OUT / "images/character" / name
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path, optimize=True)


def fit(img, size, margin):
    """Réduit l'image sans la déformer et la centre dans un cadre transparent."""
    small = img.copy()
    small.thumbnail((size[0] - 2 * margin, size[1] - 2 * margin), Image.LANCZOS)
    out = Image.new("RGBA", size)
    out.paste(small, ((size[0] - small.width) // 2, (size[1] - small.height) // 2))
    return out


def scene(name, resources, body):
    path = OUT / "scenes" / name
    path.parent.mkdir(parents=True, exist_ok=True)
    head = f"[gd_scene load_steps={len(resources) + 1} format=3]\n\n"
    head += "".join(f'[ext_resource type="{t}" path="{p}" id="{i}"]\n' for i, t, p in resources)
    path.write_text(head + "\n" + body.strip() + "\n")


def main():
    # Icône du bonnet (mod/art/character_icon.png) : barre du haut, joueurs du multijoueur et marqueur de la carte.
    hat = Image.open(ROOT / "mod/art/character_icon.png").convert("RGBA")
    hat = hat.crop(hat.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox())
    icon = fit(hat, (85, 85), 3)            # marge de 3 px pour le contour
    save(icon, "icon.png")
    a = icon.getchannel("A")
    grown = Image.new("L", a.size)
    for dx in range(-2, 3):
        for dy in range(-2, 3):
            grown = ImageChops.lighter(grown, ImageChops.offset(a, dx, dy))
    white = Image.new("RGBA", icon.size, (255, 255, 255, 0))
    white.putalpha(grown)
    save(white, "icon_outline.png")
    save(fit(hat, (64, 64), 0), "map_marker.png")

    # Mains du multijoueur : même transformation pour les quatre, la manche reste fixe d'un geste à l'autre.
    # Le bout de l'index tombe là où le jeu place le point visé ; le bas de la manche sort du cadre.
    for gesture in ("point", "rock", "paper", "scissors"):
        hand = Image.open(ROOT / f"mod/art/hand_{gesture}.png").convert("RGBA")
        hand = hand.resize((round(hand.width * HAND_SCALE), round(hand.height * HAND_SCALE)), Image.LANCZOS)
        canvas = Image.new("RGBA", (422, 1200))
        canvas.paste(hand, tuple(round(t - s * HAND_SCALE) for t, s in zip(HAND_TIP, HAND_TIP_SOURCE)))
        save(canvas, f"hand_{gesture}.png")

    # Écran de sélection : illustrations fournies (mod/art), seulement recadrées et mises à l'échelle.
    save(Image.open(ROOT / "mod/art/select_background.png").convert("RGB"), "select_bg.png")
    art = Image.open(ROOT / "mod/art/select_button.png").convert("RGB")
    w, h = round(art.height * 132 / 195), art.height
    left = min(max(round(art.width * BUTTON_CENTER) - w // 2, 0), art.width - w)
    button = art.crop((left, 0, left + w, h)).resize((132, 195), Image.LANCZOS)
    save(button, "select.png")
    save(Image.eval(button.convert("L"), lambda v: v * 2 // 5).convert("RGB"), "select_locked.png")

    # Scènes. BaseLib convertit leur racine vers le type attendu par le jeu.
    scene("doremy_icon.tscn", [("icon", "Texture2D", f"{RES}/images/character/icon.png")], '''[node name="CharacterIcon" type="TextureRect"]
anchors_preset = 15
anchor_right = 1.0
anchor_bottom = 1.0
grow_horizontal = 2
grow_vertical = 2
mouse_filter = 2
texture = ExtResource("icon")
expand_mode = 1
stretch_mode = 5
''')
    full = "layout_mode = 3\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\ngrow_horizontal = 2\ngrow_vertical = 2\nmouse_filter = 2\n"
    # expand_mode 1 + stretch_mode 6 : l'image couvre tout l'écran sans être déformée, quel que soit son format.
    bg = (f'[node name="DoremySelectBg" type="Control"]\n{full}\n[node name="Art" type="TextureRect" parent="."]\n'
          + full.replace("layout_mode = 3", "layout_mode = 1")
          # Le conteneur du jeu déborde de l'écran (2560×1200, échelle 1,1) : marges ramenant l'image à la partie visible.
          + 'offset_left = 440.0\noffset_top = 105.0\noffset_right = -315.0\noffset_bottom = -70.0\n'
          + 'texture = ExtResource("bg")\nexpand_mode = 1\nstretch_mode = 6\n')
    scene("doremy_select_bg.tscn", [("bg", "Texture2D", f"{RES}/images/character/select_bg.png")], bg)

if __name__ == "__main__":
    main()
