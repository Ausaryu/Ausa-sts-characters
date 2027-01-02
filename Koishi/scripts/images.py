#!/usr/bin/env python3
"""Refait toutes les images de mod/pck/images à partir du dossier des images sources (Pillow, numpy et scipy requis).

    python scripts/images.py <dossier source> [catégorie...]

Le dossier source contient cartes, pouvoirs, reliques, potions et personnage, chaque fichier portant l'identifiant du jeu en
minuscules. Une carte et son pouvoir ont le même nom : seul le dossier les distingue. Les sources ne sont jamais modifiées.
Le modèle animé (modele, visages, feu_de_camp) n'est pas traité ici, mais cutout() convient à ses fonds.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops
from scipy import ndimage

OUT = Path(__file__).resolve().parent.parent / "mod/pck/images"
ATLASES = OUT / "koishi/atlases"
CARD, CARD_SMALL = (1000, 760), (250, 190)
ANCIENT, ANCIENT_SMALL = (606, 852), (190, 267)
# Réglages de détourage des fonds salis autour des traits fins : sans risque ici, ces sujets n'ont rien de magenta.
DIRTY = {"koishi_perfect_mind_control": (100, 15), "koishi_borrowed_phone": (100, 6), "koishi_secret_garden": (90, 6)}
ANCIENT_CARDS = {"koishi_rose_of_the_deep", "koishi_unconscious_form"}
BIG, POWER, RELIC, POTION = 256, 64, 84, 80
HAND_SIZE, HAND_TIP = (422, 1200), (179, 18)    # image du jeu, et point visé par l'index dedans
HAND_SCALE = 1.08                               # le bas de la manche sort du cadre
SELECT_ZOOM = 1.35                              # Koishi, au centre de la source, passe à droite du panneau de texte
SELECT_VIEW = (-370, -110, 2260, 1180)          # partie de l'écran 1920x1080 à couvrir, du 4:3 au 21:9 ; la scène place l'image là


# ───────────── Détourage ─────────────

def background(rgb):
    """Couleur du fond en chaque point : celle des coins, puis un dégradé ajusté sur tout ce qui lui ressemble."""
    h, w, _ = rgb.shape
    corners = np.concatenate([rgb[y, x].reshape(-1, 3) for y in (slice(2, 18), slice(h - 18, h - 2)) for x in (slice(2, 18), slice(w - 18, w - 2))])
    y, x = np.mgrid[0:h, 0:w] / max(h, w)
    terms = np.stack([np.ones_like(x), x, y, x * y, x * x, y * y], -1)
    back = np.broadcast_to(np.median(corners, 0), rgb.shape)
    for tolerance in (30, 18):
        near = touching_border(np.linalg.norm(rgb - back, axis=2) < tolerance)
        fit = np.linalg.lstsq(terms[near][::7], rgb[near][::7], rcond=None)[0]
        back = terms @ fit
    return back


def touching_border(mask):
    labels, _ = ndimage.label(mask)
    edge = np.unique(np.concatenate([labels[0], labels[-1], labels[:, 0], labels[:, -1]]))
    return np.isin(labels, edge[edge > 0])


def cutout(img, tolerance=26, hole=40):
    """Rend transparent le fond uni, trous compris, et retire sa teinte des bords.

    tolerance : écart de couleur encore pris pour du fond ; hole : surface minimale d'un trou, en pixels."""
    rgb = np.asarray(img.convert("RGB")).astype(float)[3:-3, 3:-3]     # le pourtour des sources porte un liseré sale
    back = background(rgb)
    distance = np.linalg.norm(rgb - back, axis=2)
    near = distance < tolerance
    outside = touching_border(near)
    labels, count = ndimage.label(near & ~outside)
    if count:       # Un trou a la couleur exacte du fond ; une nuance voisine dans le sujet n'y descend pas.
        index = np.arange(1, count + 1)
        keep = (ndimage.sum(near, labels, index) >= hole) & (ndimage.median(distance, labels, index) < tolerance / 2)
        outside |= np.isin(labels, index[keep])

    labels, count = ndimage.label(~outside)     # poussières isolées
    outside |= np.isin(labels, np.nonzero(np.bincount(labels.ravel()) < 60)[0])

    depth = ndimage.distance_transform_edt(~outside)
    band = ~outside & (depth <= 3)              # le liseré mélangé au fond
    solid = depth > 3
    far, (ny, nx) = ndimage.distance_transform_edt(~solid, return_indices=True)
    color = rgb[ny, nx]                         # couleur pleine la plus proche
    thin = band & (far > 5)                     # trait trop fin pour en avoir une : son point le plus éloigné du fond
    ys, xs = np.nonzero(thin)
    best = np.full(len(ys), -1.)
    for dy in range(-4, 5):
        for dx in range(-4, 5):
            py, px = np.clip(ys + dy, 0, rgb.shape[0] - 1), np.clip(xs + dx, 0, rgb.shape[1] - 1)
            better = distance[py, px] > best
            best[better] = distance[py, px][better]
            color[ys[better], xs[better]] = rgb[py[better], px[better]]

    full = color - back
    share = np.clip(((rgb - back) * full).sum(2) / np.maximum((full ** 2).sum(2), 1), 0, 1)
    alpha = np.where(band, share, np.where(outside, 0., 1.))
    a = alpha[..., None]
    pure = np.clip((rgb - (1 - a) * back) / np.maximum(a, .05), 0, 255)
    result = np.where(band[..., None], a * pure + (1 - a) * color, rgb)
    return Image.fromarray(np.dstack([result, alpha * 255]).round().astype(np.uint8), "RGBA")


def solid_box(img):
    return img.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()


def trimmed(path):
    icon = cutout(Image.open(path), *DIRTY.get(path.stem, ()))
    box = solid_box(icon)
    if min(box[:2]) <= 1 or box[2] >= icon.width - 1 or box[3] >= icon.height - 1:
        print(f"À vérifier : {path.parent.name}/{path.name} touche le bord")
    return icon.crop(box)


# ───────────── Mise à l'échelle et écriture ─────────────

def fit(img, size, margin):
    """Centre l'image dans un cadre, carré si size est un nombre."""
    w, h = size if isinstance(size, tuple) else (size, size)
    scale = min((w - 2 * margin) / img.width, (h - 2 * margin) / img.height)
    small = img.resize([max(1, round(v * scale)) for v in img.size], Image.LANCZOS)
    canvas = Image.new("RGBA", (w, h))
    canvas.paste(small, ((w - small.width) // 2, (h - small.height) // 2))
    return canvas


def crop(img, size, center=(.5, .5), zoom=1.):
    """Recadre au rapport voulu, sans déformer."""
    ratio = size[0] / size[1]
    w = min(img.width, img.height * ratio) / zoom
    h = w / ratio
    left, top = (min(max(c * full - part / 2, 0), full - part) for c, full, part in ((center[0], img.width, w), (center[1], img.height, h)))
    return img.convert("RGB").resize(size, Image.LANCZOS, (left, top, left + w, top + h))


def outline(small):
    alpha, grown = small.getchannel("A"), Image.new("L", small.size)
    for dx in range(-2, 3):
        for dy in range(-2, 3):
            grown = ImageChops.lighter(grown, ImageChops.offset(alpha, dx, dy))
    white = Image.new("RGBA", small.size, "white")
    white.putalpha(grown)
    return white


def save(img, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.suffix == ".webp":
        img.save(path, quality=85, method=6)
        return
    if img.mode == "RGBA":      # Les pixels vides prennent la couleur du bord : le filtrage du jeu n'y ramène pas de noir.
        data = np.array(img)
        empty = data[..., 3] == 0
        reach, (ny, nx) = ndimage.distance_transform_edt(empty, return_indices=True)
        data[..., :3] = np.where((empty & (reach <= 4))[..., None], data[ny, nx, :3], np.where(empty[..., None], 0, data[..., :3]))
        img = Image.fromarray(data, "RGBA")
    img.save(path, optimize=True)


# ───────────── Catégories ─────────────

def cards(source):
    for path in source:
        big, small = (ANCIENT, ANCIENT_SMALL) if path.stem in ANCIENT_CARDS else (CARD, CARD_SMALL)
        img = Image.open(path)
        save(crop(img, big), OUT / f"packed/card_portraits/koishi/{path.stem}.webp")
        save(crop(img, small), ATLASES / f"card_atlas/koishi/{path.stem}.webp")


def powers(source):
    for path in source:
        icon = trimmed(path)
        save(fit(icon, BIG, 8), OUT / f"powers/{path.stem}.png")
        save(fit(icon, POWER, 1), ATLASES / f"power_atlas/{path.stem}.png")


def objects(source, folder, atlas, size):
    for path in source:
        icon = trimmed(path)
        small = fit(icon, size, 4)
        save(fit(icon, BIG, 8), OUT / folder / f"{path.stem}.png")
        save(small, ATLASES / f"{atlas}_atlas/{path.stem}.png")
        save(outline(small), ATLASES / f"{atlas}_outline_atlas/{path.stem}.png")


def character(source):
    art = {path.stem: path for path in source}
    hat = trimmed(art["icone"])
    small = fit(hat, 85, 3)
    save(small, OUT / "ui/top_panel/character_icon_koishi.png")
    save(outline(small), OUT / "ui/top_panel/character_icon_koishi_outline.png")
    save(fit(hat, (49, 64), 0), OUT / "packed/map/icons/map_marker_koishi.png")
    orb = trimmed(art["energie"])
    save(fit(orb, 147, 2), OUT / "packed/energy_icons/energy_koishi.png")
    save(fit(orb, 24, 0), OUT / "packed/sprite_fonts/koishi_energy_icon.png")
    button = crop(Image.open(art["selection_portrait"]), (132, 195), (.485, .4), 1.25)
    save(button, OUT / "packed/character_select/char_select_koishi.png")
    save(button.convert("L").point(lambda v: v * 2 // 5).convert("RGB"), OUT / "packed/character_select/char_select_koishi_locked.png")
    select_background(Image.open(art["selection_fond"]).convert("RGB"))
    for gesture in ("point", "rock", "paper", "scissors"):
        hand(Image.open(art[f"main_{gesture}"]), gesture)


def select_background(img):
    """L'écran 16:9 ne montre que la source, agrandie ; le reste sert aux écrans plus larges ou plus hauts.

    Les côtés sont en miroir. En haut, le bord se prolonge et s'assombrit : un miroir montrerait le chapeau deux fois."""
    left, top, right, bottom = (round(v / SELECT_ZOOM) for v in SELECT_VIEW)
    pixels = np.asarray(img)[:bottom, :right]
    above = np.repeat(pixels[:1], -top, axis=0) * np.linspace(.15, 1, -top)[:, None, None]
    pixels = np.pad(np.concatenate([above.round().astype(np.uint8), pixels]), ((0, 0), (-left, 0), (0, 0)), mode="symmetric")
    width = 2560
    size = (width, round(width * pixels.shape[0] / pixels.shape[1]))
    save(Image.fromarray(pixels).resize(size, Image.LANCZOS), OUT / "koishi/char_select_bg.webp")


def hand(img, gesture):
    """Même échelle pour les quatre gestes ; le haut de la main et son axe tombent où le jeu les attend, le bas du bras se fond."""
    arm = cutout(img)
    arm = arm.resize([round(v * HAND_SCALE) for v in arm.size], Image.LANCZOS)
    top = solid_box(arm)[1]
    tip = solid_box(arm.crop((0, top, arm.width, top + 12)))
    box = tip if gesture == "point" else solid_box(arm.crop((0, top, arm.width, top + 260)))
    x = (box[0] + box[2]) / 2
    y = HAND_TIP[1] + (125 if gesture == "rock" else 0)
    canvas = Image.new("RGBA", HAND_SIZE)
    canvas.paste(arm, (round(HAND_TIP[0] - x), round(y - top)))
    pixels = np.array(canvas)
    rows = np.linspace(0, 1, HAND_SIZE[1])[:, None]
    pixels[..., 3] = (pixels[..., 3] * np.clip((.95 - rows) / .15, 0, 1)).round()
    canvas = Image.fromarray(pixels, "RGBA")
    save(canvas, OUT / f"ui/hands/multiplayer_hand_koishi_{gesture}.png")


KINDS = {
    "cartes": cards,
    "pouvoirs": powers,
    "reliques": lambda source: objects(source, "relics", "relic", RELIC),
    "potions": lambda source: objects(source, "potions/large", "potion", POTION),
    "personnage": character,
}


def main():
    if len(sys.argv) < 2 or set(sys.argv[2:]) - KINDS.keys():
        sys.exit(__doc__)
    for kind in sys.argv[2:] or KINDS:
        source = sorted((Path(sys.argv[1]) / kind).glob("*.png"))
        if not source:
            sys.exit(f"Aucune image dans {Path(sys.argv[1]) / kind}")
        KINDS[kind](source)
        print(f"{kind} : {len(source)} images sources")


if __name__ == "__main__":
    main()
