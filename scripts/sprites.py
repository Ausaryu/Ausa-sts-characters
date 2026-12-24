#!/usr/bin/env python3
"""Découpe mod/art/doremy_sheet.png et génère les visuels du personnage dans mod/Doremi (Pillow requis).

Les images de la planche ne sont pas retouchées : le fond est rendu transparent et les cases sont alignées entre elles.
Sorties : images/character/*.png, scenes/*.tscn et doremy_frames.tres. À relancer après une modification des tables ci-dessous.
"""
from pathlib import Path
from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parent.parent
SHEET = ROOT / "mod/art/doremy_sheet.png"
OUT = ROOT / "mod/Doremi"
RES = "res://Doremi"
BACKGROUND, BORDER = (147, 187, 236), (27, 89, 153)

# Animation : (cases « rangée.colonne », images/s, boucle, case servant à l'alignement sur la pose de repos).
def cells(row, first, last):
    return [(row, c) for c in range(first, last + 1)]

ANIMATIONS = {
    "Idle":    (cells(4, 0, 9), 9, True, (4, 0)),
    "Start":   (cells(0, 1, 9) + cells(1, 0, 8), 12, False, (1, 8)),
    "Attack":  (cells(10, 0, 7), 16, False, (10, 7)),            # coup de bonnet
    "Attack2": (cells(17, 0, 12), 20, False, (17, 12)),          # maillet
    "Attack3": (cells(12, 6, 13), 15, False, (12, 13)),          # trompette
    "Cast":    (cells(19, 10, 16), 12, False, (19, 16)),         # livre
    "Cast2":   (cells(22, 0, 14), 20, False, (22, 14)),          # bras levés
    "Hit":     (cells(28, 0, 3), 12, False, (28, 3)),
    "Dead":    (cells(29, 0, 9), 10, False, (29, 0)),
    "Revive":  (cells(29, 9, 9) + [(29, c) for c in range(8, -1, -1)] + [(4, 0)], 14, False, (29, 0)),
    "Sit":     (cells(30, 7, 11), 5, True, (30, 7)),             # assise sur un coussin : marchand
    "Sleep":   (cells(18, 11, 13), 3, True, (18, 11)),           # endormie sur un coussin : feu de camp
    # Poses propres à certaines cartes (mod/src/Core/CardEffects.cs).
    "Guard":   (cells(27, 0, 3), 10, False, (27, 3)),            # livre en bouclier
    "Fling":   (cells(25, 0, 8), 18, False, (25, 8)),            # lancer d'orbe
    "Throw":   (cells(14, 9, 19), 20, False, (14, 19)),
    "Point":   (cells(15, 8, 17), 18, False, (15, 17)),
    "Page":    (cells(21, 0, 17), 24, False, (21, 17)),          # page de rêve
    "LastWord": (cells(26, 0, 15), 20, False, (26, 15)),
    "Balloon": (cells(18, 0, 5), 12, False, (18, 5)),
    "Nap":     (cells(18, 10, 16), 9, False, (18, 16)),          # sieste sur un coussin
    "Beast":   (cells(23, 0, 6), 30, False, (23, 0)),            # transformation en chimère
    "BeastEnd": (cells(24, 0, 3), 12, False, (24, 3)),
    "RamEnd":  (cells(3, 10, 12), 12, False, (3, 10)),
    "MoonEnd": (cells(11, 3, 8), 14, False, (11, 8)),
    "Victory": (cells(30, 0, 5), 8, False, (30, 0)),
}
# Animations posées au sol pour elles-mêmes, sans alignement sur la pose de repos.
GROUNDED = {"Sit", "Sleep"}
HAND_SCALE = 1.07
HAND_TIP_SOURCE, HAND_TIP = (166, 108), (179, 25)   # bout de l'index : dans mod/art, puis dans l'image du jeu
BUTTON_CENTER = 0.47                     # centre du visage dans select_button.png (0 = gauche, 1 = droite)
FRAME, FEET = (560, 420), (240, 330)      # taille d'une image et position des pieds dedans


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


HAIR = [(128, 105, 216), (108, 95, 164), (69, 38, 144)]

def hair_center(cell):
    """Centre des cheveux violets : repère stable d'une pose à l'autre."""
    px, xs, ys = cell.load(), [], []
    for y in range(cell.height):
        for x in range(cell.width):
            if any(all(abs(a - b) <= 6 for a, b in zip(px[x, y], h)) for h in HAIR):
                xs.append(x)
                ys.append(y)
    return sorted(xs)[len(xs) // 2], sorted(ys)[len(ys) // 2]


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


def animated(parent, anim, scale, name="Visuals", extra=""):
    x, y = FRAME[0] / 2 - FEET[0], FRAME[1] / 2 - FEET[1]
    return f'''[node name="{name}" type="AnimatedSprite2D" parent="{parent}"]
unique_name_in_owner = true
texture_filter = 1
scale = Vector2({scale}, {scale})
offset = Vector2({x:g}, {y:g})
sprite_frames = ExtResource("frames")
animation = &"{anim}"
autoplay = "{anim}"
{extra}'''


def main():
    sheet = Image.open(SHEET).convert("RGB")
    cell = read_cells(sheet)
    idle_hair = hair_center(cell[4, 0])
    # Pieds de la pose de repos : bas des chaussures, au centre de la case.
    idle_feet = (100, 168)

    atlas_cells, index, frames_text = [], {}, []
    for name, (keys, fps, loop, ref) in ANIMATIONS.items():
        if name in GROUNDED:
            box = cut_out(cell[ref]).getbbox()
            anchor = ((box[0] + box[2]) // 2, box[3])
        else:
            hx, hy = hair_center(cell[ref])
            anchor = (hx + idle_feet[0] - idle_hair[0], hy + idle_feet[1] - idle_hair[1])
        ids = []
        for key in keys:
            a = anchor
            if key == (4, 0):
                a = idle_feet
            if (key, a) not in index:
                frame = Image.new("RGBA", FRAME)
                frame.paste(cut_out(cell[key]), (FEET[0] - a[0], FEET[1] - a[1]))
                index[key, a] = len(atlas_cells)
                atlas_cells.append(frame)
            ids.append(index[key, a])
        frames_text.append((name, ids, fps, loop))

    # Atlas : chaque image est rognée, la marge transparente est rendue par AtlasTexture.margin.
    width, x, y, row_h, placed = 2048, 0, 0, 0, []
    for f in atlas_cells:
        box = f.getbbox()
        w, h = box[2] - box[0], box[3] - box[1]
        if x + w + 2 > width:
            x, y, row_h = 0, y + row_h + 2, 0
        placed.append((x, y, w, h, box))
        x, row_h = x + w + 2, max(row_h, h)
    atlas = Image.new("RGBA", (width, y + row_h))
    for f, (px, py, w, h, box) in zip(atlas_cells, placed):
        atlas.paste(f.crop(box), (px, py))
    save(atlas, "doremy_atlas.png")

    lines = [f'[gd_resource type="SpriteFrames" load_steps={len(placed) + 2} format=3]\n',
             f'[ext_resource type="Texture2D" path="{RES}/images/character/doremy_atlas.png" id="atlas"]\n']
    for i, (px, py, w, h, box) in enumerate(placed):
        lines.append(f'[sub_resource type="AtlasTexture" id="f{i}"]\natlas = ExtResource("atlas")\n'
                     f'region = Rect2({px}, {py}, {w}, {h})\n'
                     f'margin = Rect2({box[0]}, {box[1]}, {FRAME[0] - w}, {FRAME[1] - h})\n')
    anims = []
    for name, ids, fps, loop in frames_text:
        fr = ", ".join(f'{{\n"duration": 1.0,\n"texture": SubResource("f{i}")\n}}' for i in ids)
        anims.append(f'{{\n"frames": [{fr}],\n"loop": {str(loop).lower()},\n"name": &"{name}",\n"speed": {fps:.1f}\n}}')
    lines.append("[resource]\nanimations = [" + ", ".join(anims) + "]\n")
    (OUT / "doremy_frames.tres").write_text("\n".join(lines))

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
    frames = ("frames", "SpriteFrames", f"{RES}/doremy_frames.tres")
    marker2d = lambda n, x, y, p=".": f'[node name="{n}" type="Marker2D" parent="{p}"]\nunique_name_in_owner = true\nposition = Vector2({x}, {y})\n'
    control = lambda n, l, t, r, b, p=".": (f'[node name="{n}" type="Control" parent="{p}"]\nunique_name_in_owner = true\nlayout_mode = 3\n'
        f'anchors_preset = 0\noffset_left = {l}.0\noffset_top = {t}.0\noffset_right = {r}.0\noffset_bottom = {b}.0\nmouse_filter = 2\n')
    scene("doremy_visuals.tscn", [frames], '[node name="Doremy" type="Node2D"]\n\n'
          + animated(".", "Idle", 1.6) + "\n" + control("Bounds", -110, -265, 110, 0) + "\n"
          + marker2d("CenterPos", 0, -135) + "\n" + marker2d("IntentPos", 0, -320) + "\n" + marker2d("TalkPos", 45, -215))
    scene("doremy_merchant.tscn", [frames], '[node name="DoremyMerchant" type="Node2D"]\n\n' + animated(".", "Sit", 1.8))
    scene("doremy_rest_site.tscn", [frames], '[node name="DoremyRestSite" type="Node2D"]\n\n'
          '[node name="ControlRoot" type="Control" parent="."]\nlayout_mode = 3\nanchors_preset = 0\nmouse_filter = 2\n\n'
          + animated("ControlRoot", "Sleep", 1.8, extra="position = Vector2(0, 60)\n") + "\n"
          + control("Hitbox", -130, -130, 130, 70, "ControlRoot").replace("mouse_filter = 2\n", ""))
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
    print(f"{len(placed)} images, atlas {atlas.width}×{atlas.height}, {len(ANIMATIONS)} animations")

    # Planche de contrôle, hors du mod.
    preview = Image.new("RGBA", (15 * 200, len(ANIMATIONS) * 185), (60, 60, 70, 255))
    for j, (name, ids, _, _) in enumerate(frames_text):
        for i, k in enumerate(ids[:15]):
            f = atlas_cells[k].resize((200, 150))
            preview.alpha_composite(f, (i * 200, j * 185))
            assert atlas_cells[k].getbbox()[2] < FRAME[0], (name, i)
            for d in range(-8, 9):
                preview.putpixel((i * 200 + 86 + d, j * 185 + 118), (255, 255, 0, 255))
    build = ROOT / "build"
    build.mkdir(exist_ok=True)
    preview.save(build / "sprites_preview.png")


if __name__ == "__main__":
    main()
