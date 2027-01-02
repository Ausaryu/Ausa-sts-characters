#!/usr/bin/env python3
"""Squelettes animés de Koishi : maillages pondérés, cinématique inverse des jambes et physique précalculée.

Lit les calques de model_layers.py, écrit les scènes du personnage sous mod/pck/scenes : combat, marchand, feu de camp, orbe
d'énergie et traînée de carte. Unités : pixels de l'image source, degrés (sens horaire), secondes.
    uv run --with numpy --with pillow scripts/model_rig.py

Une animation = des poses clés sur les os principaux. Les jambes suivent les pieds par cinématique inverse ; chapeau, cheveux,
cordons, manches et jupe (chains) sont simulés comme des ressorts, puis tout est échantillonné. Méthode reprise de Momiji.
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
META = json.loads((ROOT / "mod/art/koishi_rig.json").read_text())
LAYERS, TEXEL = META["layers"], META["texel"]
IMAGES, SCENES, RES = ROOT / "mod/pck/images/koishi/character", ROOT / "mod/pck/scenes", "res://images/koishi/character"
FPS, SIM = 30, 240
SCALE, CAMP_SCALE = .215, .33          # le décor du feu de camp est affiché à moitié de sa taille


def table(times, eases, rows):
    """Une colonne par temps clé ; « eases » donne le mouvement qui mène à chaque clé."""
    return {name: [(t, v, e) for t, v, e in zip(times, values, ["io"] + eases, strict=True)] for name, values in rows.items()}


def wave(length, cycles, amp, delay=0., mean=0.):
    """Balancement régulier qui se raccorde ; « delay » en fraction de cycle."""
    return [(length * i / 48, mean + amp * math.sin(2 * math.pi * (cycles * i / 48 - delay)), "lin") for i in range(49)]


# ---------------------------------------------------------------- Koishi debout
# Os : parent, articulation dans l'image. Les parents viennent avant les enfants.
BODY = dict(
    bones={
        "root": (None, 470, 1545), "hips": ("root", 490, 700), "spine": ("hips", 490, 660), "chest": ("spine", 490, 590),
        "neck": ("chest", 468, 385), "head": ("neck", 474, 352),
        "hat": ("head", 490, 190), "bow": ("hat", 590, 112),
        "lock_l": ("head", 425, 285), "lock_r": ("head", 610, 245), "curl_l": ("head", 365, 255), "curl_r": ("head", 615, 285),
        "eye": ("chest", 502, 470),
        "cord_l": ("chest", 430, 528), "cord_l2": ("cord_l", 335, 506), "cord_r": ("chest", 540, 518), "cord_r2": ("cord_r", 603, 482),
        "arm_l": ("chest", 372, 440), "fore_l": ("arm_l", 345, 600), "cloth_l": ("fore_l", 300, 740), "hand_l": ("fore_l", 245, 765),
        "arm_r": ("chest", 572, 430), "fore_r": ("arm_r", 612, 600), "cloth_r": ("fore_r", 690, 730), "hand_r": ("fore_r", 735, 775),
        "thigh_l": ("hips", 438, 880), "shin_l": ("thigh_l", 400, 1095), "foot_l": ("shin_l", 215, 1420),
        "thigh_r": ("hips", 535, 880), "shin_r": ("thigh_r", 610, 1085), "foot_r": ("shin_r", 675, 1405),
        "skirt_l": ("hips", 420, 690), "skirt_l2": ("skirt_l", 360, 850), "skirt_m": ("hips", 480, 690), "skirt_m2": ("skirt_m", 470, 860),
        "skirt_r": ("hips", 545, 680), "skirt_r2": ("skirt_r", 600, 840)},
    # Extrémité d'un os sans enfant, ou qui en a plusieurs.
    tips={"head": (480, 200), "bow": (690, 155), "lock_l": (415, 365), "lock_r": (648, 285), "curl_l": (335, 360), "curl_r": (640, 365), "eye": (502, 500),
          "cord_l2": (284, 410), "cord_r2": (640, 408), "cloth_l": (225, 950), "cloth_r": (665, 865), "hand_l": (130, 790), "hand_r": (830, 840),
          "skirt_l2": (290, 1000), "skirt_m2": (460, 1035), "skirt_r2": (665, 965), "foot_l": (320, 1515), "foot_r": (810, 1450)},
    # Physique : raideur, amortissement, part de gravité, sensibilité au mouvement, limite en degrés.
    chains={
        "hat": (150, 13, .12, .22, 6), "bow": (110, 9, .2, .4, 12),
        "lock_l": (150, 13, .3, .30, 7), "lock_r": (170, 14, .1, .25, 7), "curl_l": (85, 8, .5, .45, 15), "curl_r": (85, 8, .5, .45, 15),
        "cord_l": (75, 8, .1, .35, 8), "cord_l2": (55, 5.5, .1, .45, 15), "cord_r": (85, 9, 0, .25, 4), "cord_r2": (60, 6, 0, .3, 7),
        "cloth_l": (70, 8, .6, .5, 26), "cloth_r": (70, 8, .5, .45, 15),
        "skirt_l": (95, 11, .5, .42, 12), "skirt_l2": (60, 7, .35, .55, 18), "skirt_m": (100, 11, .5, .38, 10), "skirt_m2": (64, 7, .35, .5, 15),
        "skirt_r": (95, 11, .5, .42, 12), "skirt_r2": (60, 7, .35, .55, 18)},
    # Souffle permanent : amplitude en degrés, retard le long de la chaîne.
    wind={"hat": (.7, .3), "bow": (1.6, .9), "lock_l": (1.4, .6), "lock_r": (1.4, 1.1), "curl_l": (3.2, .8), "curl_r": (3, 1.3),
          "cord_l": (1.6, .2), "cord_l2": (4, 1), "cord_r": (.8, .6), "cord_r2": (2, 1.4), "cloth_l": (2.6, .8), "cloth_r": (2.6, 1.2),
          "skirt_l": (1.3, .2), "skirt_l2": (3.2, 1), "skirt_m": (1, .6), "skirt_m2": (2.6, 1.4), "skirt_r": (1.3, .9), "skirt_r2": (3.2, 1.8)},
    # Maillages, de l'arrière vers l'avant : calque, pas de la grille, os influents avec leur épaisseur (zone rigide).
    meshes=[
        ("hat", 40, {"hat": 200, "bow": 20}), ("hair_back", 20, {"head": 30, "curl_l": 22, "curl_r": 22}),
        ("leg_l", 24, {"thigh_l": 30, "shin_l": 30, "foot_l": 45}), ("leg_r", 24, {"thigh_r": 30, "shin_r": 30, "foot_r": 45}),
        ("skirt", 24, {"hips": 40, "skirt_l": 40, "skirt_l2": 50, "skirt_m": 40, "skirt_m2": 50, "skirt_r": 40, "skirt_r2": 50}),
        ("hand_r", 200, {"hand_r": 0}), ("arm_r", 20, {"arm_r": 45, "fore_r": 55, "cloth_r": 45}),
        ("torso", 24, {"hips": 20, "spine": 30, "chest": 70}),
        ("arm_l", 20, {"arm_l": 45, "fore_l": 55, "cloth_l": 55}), ("hand_l", 200, {"hand_l": 0}),
        ("collar", 300, {"chest": 0}),
        ("cords", 14, {"chest": 30, "cord_l": 8, "cord_l2": 30, "cord_r": 8, "cord_r2": 25}),
        ("eye", 120, {"eye": 0}), ("head", 210, {"head": 0}), ("hair", 20, {"head": 70, "lock_l": 20, "lock_r": 14}),
        *((n, 200, {"head": 0}) for n in LAYERS if n.startswith(("eyes_", "mouth_")))],
    segments={"head": ((430, 200), (590, 250)), "hips": ((430, 660), (560, 640)), "spine": ((430, 610), (560, 600)), "chest": ((430, 440), (560, 440)),
              ("cords", "chest"): ((455, 530), (515, 524)), ("hair_back", "head"): ((430, 230), (590, 270)),
              "arm_l": ((372, 440), (348, 570)), "fore_l": ((340, 630), (290, 730)), "arm_r": ((575, 440), (605, 570)), "fore_r": ((620, 630), (690, 720)),
              "thigh_l": ((438, 880), (392, 1065)), "shin_l": ((370, 1125), (222, 1400)), "foot_l": ((200, 1480), (310, 1520)),
              "thigh_r": ((535, 880), (565, 1055)), "shin_r": ((572, 1115), (668, 1385)), "foot_r": ((670, 1450), (800, 1455))},
    shadow=(10, -22, 7.2, 1.25), default="idle_loop", eyes="open", mouth="smile")

BLINK = lambda *at: [(0, "open")] + [k for t in at for k in ((t, "half"), (t + .05, "closed"), (t + .15, "half"), (t + .2, "open"))]
BODY["anims"] = {
    # Elle flotte à quelques pixels du sol, le regard ailleurs.
    "idle_loop": dict(length=6, loop=True, eyes=BLINK(1.7, 4.5, 4.78), pose={
        "root.y": wave(6, 1, 15, .1, -24), "fl.r": wave(6, 1, -5, .2, 6), "fr.r": wave(6, 1, -6, .3, 9), "fr.y": wave(6, 1, 5, .3, 6),
        "hips.y": wave(6, 2, 7, .25, 11), "hips.x": wave(6, 1, 14), "hips": wave(6, 1, 1.4, .1), "spine": wave(6, 1, -2, .05), "chest": wave(6, 2, 1, .3),
        "chest.s": wave(6, 2, .006, .1, .006), "neck": wave(6, 1, 1, .2), "head": wave(6, 1, 2.6, .28, -.6),
        "arm_l": wave(6, 1, 4.5, .3, 3), "fore_l": wave(6, 1, 5, .4, 2), "hand_l": wave(6, 2, 4, .55), "arm_r": wave(6, 1, -4.5, .36, -3),
        "fore_r": wave(6, 1, -5, .46, -2), "hand_r": wave(6, 2, -4, .6)}),
    # Repliée sur son côté, le souffle court, toujours un peu absente.
    "low_health_loop": dict(length=4, loop=True, eyes=[(0, "half"), (1.5, "closed"), (1.95, "half")], mouth=[(0, "flat")], pose={
        "hips.y": wave(4, 2, 7, .3, 44), "hips.x": wave(4, 1, 5, 0, -10), "hips": wave(4, 1, .6, .1, 2), "spine": wave(4, 2, 1.2, .25, 6), "chest": wave(4, 2, 1.8, .32, 6),
        "chest.s": wave(4, 2, .009, .1, .006), "neck": wave(4, 2, .8, .4, 4), "head": wave(4, 1, 2, .2, 7),
        "arm_l": wave(4, 2, 1.5, .3, -4), "fore_l": wave(4, 2, 2, .35, -62), "hand_l": wave(4, 2, 2, .4, -18),
        "arm_r": wave(4, 2, 1.5, .35, 4), "fore_r": wave(4, 2, 2, .45, 16), "hand_r": wave(4, 2, 3, .55, 14)}),
    # Chez le marchand : elle se balance et rêvasse.
    "relaxed_loop": dict(length=8, loop=True, eyes=BLINK(1.2) + [(3.1, "half"), (3.25, "closed"), (5.7, "half"), (5.95, "open")], pose={
        "hips.y": wave(8, 2, 6, .25, 11), "hips.x": wave(8, 1, 16), "hips": wave(8, 1, 1.4, .05), "spine": wave(8, 1, -1.8, .03), "chest": wave(8, 1, -1, .1),
        "chest.s": wave(8, 2, .006, .1, .006), "neck": wave(8, 1, 1.4, .12), "head": wave(8, 1, 4, .2, 1),
        "arm_l": wave(8, 1, 3, .2, -3), "fore_l": wave(8, 1, 3.5, .28, -5), "hand_l": wave(8, 2, 4, .4), "arm_r": wave(8, 1, 3, .22, 3),
        "fore_r": wave(8, 1, 3.5, .3, 5), "hand_r": wave(8, 2, -4, .45)}),
    # Sa main part toute seule, les yeux clos et le sourire aux lèvres. Coup à .25 s.
    "attack": dict(length=.95, eyes=[(0, "half"), (.07, "closed"), (.55, "half"), (.66, "open")], pose=table(
        [0, .11, .25, .36, .52, .95], ["out", "in", "out", "io", "io"], {
        "root.x": [0, -24, 150, 190, 170, 0], "root.y": [-20, -26, -8, 0, -4, -20],
        "hips.x": [0, -26, 74, 92, 84, 0], "hips.y": [6, 20, 22, 26, 22, 6], "hips": [0, -2, 4, 5, 4, 0], "spine": [0, -4, 6, 7, 6, 0], "chest": [0, -5, 5, 7, 5, 0],
        "neck": [0, 2, -5, -6, -5, 0], "head": [0, 4, -9, -12, -9, 0],
        "arm_r": [0, 14, -48, -58, -50, 0], "fore_r": [0, 20, -30, -40, -32, 0], "hand_r": [0, 16, -6, -20, -10, 0],
        "arm_l": [0, -6, 20, 26, 22, 0], "fore_l": [0, -8, 12, 20, 16, 0], "hand_l": [0, -6, 8, 18, 12, 0],
        "fr.x": [0, 6, 84, 88, 88, 0], "fr.y": [0, -22, -6, 0, 0, 0], "fr.r": [0, -10, -4, 0, 0, 0],
        "fl.x": [0, 0, 8, 12, 12, 0], "fl.y": [0, 0, -14, -20, -18, 0], "fl.r": [0, 0, 16, 22, 20, 0]})),
    # Elle se soulève du sol, bras ouverts, comme portée par un rêve. Effet à .30 s.
    "cast": dict(length=1.25, eyes=[(0, "half"), (.08, "closed"), (.85, "half"), (1, "open")], pose=table(
        [0, .14, .32, .5, .72, 1.0, 1.25], ["out", "io", "io", "io", "io", "io"], {
        "root.y": [-20, 0, -110, -140, -126, -40, -20], "hips.y": [6, 34, 4, 4, 4, 22, 6], "hips": [0, 1, -1, -1, -1, 0, 0], "spine": [0, 4, -4, -5, -4, 2, 0], "chest": [0, 4, -4, -5, -4, 1, 0],
        "chest.s": [0, 0, .016, .018, .012, 0, 0], "neck": [0, 3, -3, -4, -3, 1, 0], "head": [0, 6, -6, -8, -6, 2, 0],
        "arm_l": [0, -10, 34, 42, 38, 6, 0], "fore_l": [0, -14, 20, 28, 24, 2, 0], "hand_l": [0, -10, 10, 18, 8, -4, 0],
        "arm_r": [0, 10, -34, -42, -38, -6, 0], "fore_r": [0, 14, -20, -28, -24, -2, 0], "hand_r": [0, 10, -10, -18, -8, 4, 0],
        "fl.r": [0, 0, 20, 26, 22, 4, 0], "fr.r": [0, 0, 18, 26, 22, 4, 0], "fl.x": [0, 0, 22, 30, 28, 4, 0], "fl.y": [0, 0, -12, -16, -14, 0, 0],
        "fr.x": [0, 0, -26, -34, -30, -4, 0], "fr.y": [0, 0, 6, 8, 6, 0, 0], "eye.s": [0, 0, .1, .12, .08, 0, 0]})),
    "hurt": dict(length=.65, eyes=[(0, "hurt"), (.38, "half"), (.5, "open")], mouth=[(0, "hurt"), (.45, "smile")], pose=table(
        [0, .07, .17, .32, .65], ["out", "io", "io", "io"], {
        "hips.x": [0, -62, -74, -48, 0], "hips.y": [6, 24, 36, 28, 6], "hips": [0, -4, -3, 0, 0], "spine": [0, -8, 2, 5, 0], "chest": [0, -9, 4, 6, 0],
        "neck": [0, -6, 4, 4, 0], "head": [0, -11, 8, 7, 0],
        "arm_l": [0, -16, -14, -6, 0], "fore_l": [0, -22, -30, -14, 0], "hand_l": [0, -14, 8, 6, 0], "arm_r": [0, -26, -10, 4, 0], "fore_r": [0, -24, -12, 4, 0], "hand_r": [0, -16, 10, 6, 0],
        "fl.x": [0, -40, -44, -40, 0], "fl.y": [0, -14, 0, 0, 0], "fr.y": [0, 0, -4, 0, 0], "fr.r": [0, -8, -6, 0, 0]})),
    # Elle chancelle, descend sur les genoux comme une feuille, puis s'endort presque, le chapeau sur les yeux.
    "die": dict(length=2.9, hold=True, eyes=[(0, "hurt"), (.5, "half"), (1.75, "closed")], mouth=[(0, "hurt"), (.5, "flat")], pose=table(
        [0, .09, .28, .55, .85, 1.15, 1.32, 1.65, 2.15, 2.9], ["out", "io", "io", "io", "in", "out", "io", "io", "io"], {
        "hips.x": [0, -58, -66, -34, -20, -6, -4, -4, 4, 4], "hips.y": [6, 24, 36, 60, 190, 436, 428, 432, 440, 440], "hips": [0, -4, -3, 1, 2, 3, 1, 1, 3, 3],
        "spine": [0, -9, 2, 5, 3, 9, 5, 4, 10, 11], "chest": [0, -9, 4, 6, 2, 9, 5, 4, 11, 12], "neck": [0, -6, 4, 4, 0, 6, 3, 3, 9, 10], "head": [0, -12, 8, 8, -2, 11, 5, 4, 15, 17],
        "skirt_r.s": [0, 0, 0, 0, 0, .14, .22, .22, .22, .22], "skirt_m.s": [0, 0, 0, 0, 0, .05, .1, .1, .1, .1],
        "skirt_r": [0, 0, 0, 0, -3, -5, -5, -3, -3, -3], "skirt_r2": [0, 0, 0, 0, 0, 2, 6, 8, 8, 8], "skirt_l": [0, 0, 0, 0, 0, 4, 6, 6, 4, 4],
        "hat": [0, 0, 0, 0, 0, 0, 0, 0, 6, 7], "shadow.s": [0, -20, -30, -30, -60, -90, -90, -90, -90, -90],
        "arm_l": [0, -16, -12, -6, 20, 10, -2, -4, -12, -13], "fore_l": [0, -22, -26, -12, 14, 4, -14, -16, -22, -23], "hand_l": [0, -14, 8, 6, 14, -4, -8, -6, -10, -10],
        "arm_r": [0, -26, -8, 2, -26, -14, 0, 0, 6, 7], "fore_r": [0, -24, -10, 2, -22, -8, 10, 12, 20, 21], "hand_r": [0, -16, 10, 6, -14, 2, 5, 4, 6, 6],
        "fl.x": [0, -40, -44, -44, -60, -75, -75, -75, -75, -75], "fl.y": [0, -14, 0, 0, 20, 78, 78, 78, 78, 78], "fl.r": [0, 0, 0, 10, 60, 134, 134, 134, 134, 134],
        "fr.x": [0, 0, 0, -40, -190, -345, -345, -345, -345, -345], "fr.y": [0, 0, -4, -6, 10, 92, 92, 92, 92, 92], "fr.r": [0, -8, -6, 14, 70, 150, 150, 150, 150, 150]})),
}

# ---------------------------------------------------------------- Koishi assise au feu de camp
CAMP = dict(
    bones={"root": (None, 560, 1265), "belly": ("root", 580, 860), "chest": ("belly", 580, 720), "head": ("chest", 575, 470), "hat": ("head", 560, 230),
           "curl_l": ("head", 385, 350), "curl_r": ("head", 725, 370), "cord_l": ("chest", 395, 610), "cord_r": ("chest", 715, 610)},
    tips={"hat": (555, 130), "curl_l": (390, 450), "curl_r": (725, 455), "cord_l": (325, 480), "cord_r": (760, 510)},
    chains={"hat": (150, 13, .1, .2, 2), "curl_l": (85, 8, .4, .4, 8), "curl_r": (85, 8, .4, .4, 8), "cord_l": (55, 5.5, 0, .4, 8), "cord_r": (55, 5.5, 0, .4, 6)},
    wind={"hat": (.3, .3), "curl_l": (2.2, .8), "curl_r": (2, 1.3), "cord_l": (2.2, .4), "cord_r": (1.5, 1)},
    meshes=[("camp", 28, {"root": 120, "belly": 30, "chest": 70, "head": 120, "hat": 45, "curl_l": 30, "curl_r": 22, "cord_l": 40, "cord_r": 35}), ("camp_blink", 200, {"head": 0})],
    segments={"root": ((240, 1120), (860, 1060)), "belly": ((540, 800), (640, 790)), "chest": ((480, 600), (650, 600)), "head": ((470, 330), (650, 340)), "hat": ((350, 190), (760, 250))},
    shadow=(-10, -60, 8.2, 2.2), default="rest_loop", eyes="open", mouth=None,
    anims={"rest_loop": dict(length=8, loop=True, eyes=[(0, "closed"), (.9, "open"), (3, "closed"), (3.12, "open"), (5.2, "closed")], pose={
        "belly": wave(8, 2, .5, .1, .4), "chest": wave(8, 2, .9, .2, .4), "chest.y": wave(8, 2, 3.5, .05), "chest.s": wave(8, 2, .006, .25),
        "head": wave(8, 1, 2.4, .05, 1.4), "head.y": wave(8, 2, 1.5, .15)})})
FACES = {"camp_blink": ("eyes", "closed"), **{n: tuple(n.split("_")) for n in LAYERS if n.startswith(("eyes_", "mouth_"))}}


# ---------------------------------------------------------------- calcul
def ease(name, u):
    return {"io": u * u * (3 - 2 * u), "in": u ** 3, "out": 1 - (1 - u) ** 3, "lin": u}[name]


def sample(keys, times):
    out = np.empty(len(times))
    for i, t in enumerate(times):
        j = max([n for n, k in enumerate(keys) if k[0] <= t + 1e-9], default=0)
        if j == len(keys) - 1:
            out[i] = keys[-1][1]
        else:
            (t0, v0, _), (t1, v1, e) = keys[j], keys[j + 1]
            out[i] = v0 + (v1 - v0) * ease(e, (t - t0) / (t1 - t0))
    return out


def local_rest(rig, b):
    parent, x, y = rig["bones"][b]
    return np.array([0., 0.]) if parent is None else np.array([x - rig["bones"][parent][1], y - rig["bones"][parent][2]], float)


def rot(v, a):
    c, s = np.cos(a), np.sin(a)
    return np.stack([v[..., 0] * c - v[..., 1] * s, v[..., 0] * s + v[..., 1] * c], -1)


def tip(rig, b):
    p = rig["tips"].get(b) or next(v[1:] for v in rig["bones"].values() if v[0] == b)
    return np.array([p[0] - rig["bones"][b][1], p[1] - rig["bones"][b][2]], float)


def bake(rig, anim):
    """Angles, positions locales et étirement de chaque os, à FPS images par seconde."""
    bones, length, loop, pose = rig["bones"], anim["length"], anim.get("loop", False), anim["pose"]
    cycles = 3 if loop else 1                       # les ressorts trouvent leur régime, seul le dernier tour est gardé
    n = round(length * SIM)
    base = np.arange(n if loop else n + 1) / SIM
    key = lambda name: np.tile(sample(pose[name], base), cycles) if name in pose else np.zeros(len(base) * cycles)
    count, dt = len(base) * cycles, 1 / SIM
    time = np.arange(count) * dt
    breeze = length / max(1, round(length / 2.8)) if loop else 2.8
    ang, off, glob, gpos = {}, {}, {}, {}
    kernel = np.exp(-.5 * (np.arange(-12, 13) / 5) ** 2)
    kernel /= kernel.sum()

    def place(b):
        parent = bones[b][0]
        glob[b] = ang[b] + (glob[parent] if parent else 0)
        gpos[b] = off[b] if parent is None else gpos[parent] + rot(off[b], glob[parent])

    for b, (parent, _, _) in bones.items():
        if b.startswith(("shin", "foot")):
            continue
        off[b] = np.tile(local_rest(rig, b), (count, 1)) + np.stack([key(b + ".x"), key(b + ".y")], -1)
        ang[b] = np.radians(key(b))
        if b.startswith("thigh"):                   # cinématique inverse : pied → genou → hanche
            s = b[-1]
            shin, foot = f"shin_{s}", f"foot_{s}"
            hip = gpos[parent] + rot(off[b], glob[parent])
            home = np.array(bones[foot][1:]) - np.array(bones["root"][1:])
            goal = gpos["root"] + home + np.stack([key(f"f{s}.x"), key(f"f{s}.y")], -1)
            v1, v2 = local_rest(rig, shin), local_rest(rig, foot)
            l1, l2 = np.hypot(*v1), np.hypot(*v2)
            d = goal - hip
            dist = np.hypot(d[:, 0], d[:, 1])
            stretch = np.maximum(1, dist / (l1 + l2) * 1.0002)
            a, c = l1 * stretch, l2 * stretch
            bend = np.arccos(np.clip((a * a + dist ** 2 - c * c) / (2 * a * dist), -1, 1))
            g1 = np.arctan2(d[:, 1], d[:, 0]) - bend - math.atan2(v1[1], v1[0])       # genou vers l'avant, à droite
            e = goal - hip - rot(v1 * stretch[:, None], g1)
            g2 = np.unwrap(np.arctan2(e[:, 1], e[:, 0]) - math.atan2(v2[1], v2[0]))
            ang[b] = g1 - glob[parent]
            place(b)
            off[shin], off[foot] = v1 * stretch[:, None], v2 * stretch[:, None]
            ang[shin] = g2 - g1
            place(shin)
            ang[foot] = np.radians(key(f"f{s}.r")) - g2
            place(foot)
            continue
        if b in rig["chains"]:
            k, c, gravity, drive, limit = rig["chains"][b]
            place(b)
            p = gpos[b]
            pad = np.concatenate([p[-13:], p, p[:13]] if loop else [np.repeat(p[:1], 13, 0), p, np.repeat(p[-1:], 13, 0)])
            smooth = np.stack([np.convolve(pad[:, i], kernel, "same") for i in (0, 1)], -1)
            acc = np.gradient(np.gradient(smooth, dt, axis=0), dt, axis=0)[13:-13]
            amp, phase = rig["wind"].get(b, (0, 0))
            calm = np.clip(1.5 - time / 1.8, .25, 1) if anim.get("hold") else 1
            target = ang[b] + np.radians(amp) * calm * np.sin(2 * math.pi * time / breeze - phase) - gravity * glob[parent]
            if b.startswith("skirt"):               # le genou pousse le tissu
                push = (ang["thigh_l"] + ang["thigh_r"]) * .4 if b[6] == "m" else ang["thigh_" + b[6]]
                target = target + np.clip(push, -.9, .5) * (.34 if b.endswith("2") else .28)
            u, limit = tip(rig, b), math.radians(limit)
            size = max(np.hypot(*u), 60)
            a, w, out = target[0], 0., np.empty(count)
            for i in range(count):
                d = rot(u, a + glob[parent][i])
                torque = -(d[0] * acc[i, 1] - d[1] * acc[i, 0]) / size ** 2
                w += (k * (target[i] - a) - c * w + drive * np.clip(torque, -300, 300)) * dt
                a += w * dt
                if abs(a - target[i]) > limit:      # butée souple
                    a = target[i] + math.copysign(limit, a - target[i])
                    w *= .5
                out[i] = a
            ang[b] = out
        place(b)
    step, last = SIM // FPS, count - len(base)
    frames = np.append(np.arange(0, len(base) - 1, step), 0 if loop else len(base) - 1)
    times = np.append(np.arange(0, len(base) - 1, step) / SIM, length)
    cut = lambda x: x[last:][frames]
    return times, {b: cut(v) for b, v in ang.items()}, {b: cut(v) for b, v in off.items()}, {b: cut(key(b + ".s")) for b in [*bones, "shadow"] if b + ".s" in pose}


def thin(times, values, tolerance):
    """Retire les clés que l'interpolation linéaire redonne à l'identique."""
    keep, i, n = [0], 0, len(times)
    while i < n - 1:
        j = i + 1
        while j + 1 < n:
            f = ((times[i + 1:j + 1] - times[i]) / (times[j + 1] - times[i]))[:, None]
            if np.abs(values[i] + (values[j + 1] - values[i]) * f - values[i + 1:j + 1]).max() > tolerance:
                break
            j += 1
        keep.append(j)
        i = j
    if len(keep) == 2 and np.abs(values[0] - values[-1]).max() <= tolerance:
        keep = [0]
    return times[keep], values[keep]


# ---------------------------------------------------------------- écriture Godot
def path_of(rig, b):
    parent = rig["bones"][b][0]
    return b if parent is None else path_of(rig, parent) + "/" + b


def weights(rig, layer, points, bones):
    rows = []
    for b, radius in bones.items():
        a, z = rig["segments"].get((layer, b)) or rig["segments"].get(b) or (rig["bones"][b][1:], np.array(rig["bones"][b][1:]) + tip(rig, b))
        a, z = np.array(a, float), np.array(z, float)
        ab = z - a
        t = np.clip(((points - a) @ ab) / max(ab @ ab, 1e-6), 0, 1)
        d = np.hypot(*(points - a - t[:, None] * ab).T)
        rows.append(1 / (np.maximum(d - radius * .5, 0) + 40) ** 3 if layer == "skirt" else 1 / (np.maximum(d - radius, 0) + 6) ** 3)
        if b.startswith(("lock", "curl")):          # une mèche ne bouge qu'en s'éloignant de sa racine
            rows[-1] *= t ** 1.5
    w = np.array(rows)
    np.put_along_axis(w, np.argsort(w, 0)[:-4], 0, 0)
    return w / w.sum(0)


def mesh(rig, layer, step, bones):
    l, t, width, height = LAYERS[layer]
    alpha = np.asarray(Image.open(IMAGES / f"{file_of(layer)}.png"))[..., 3]
    nx, ny = math.ceil(width / step), math.ceil(height / step)
    index, points, polygons = {}, [], []

    def vertex(i, j):
        if (i, j) not in index:
            index[i, j] = len(points)
            points.append((min(i * step, width), min(j * step, height)))
        return index[i, j]

    cell = step * TEXEL
    for j in range(ny):
        for i in range(nx):
            if alpha[int(j * cell):math.ceil((j + 1) * cell) + 1, int(i * cell):math.ceil((i + 1) * cell) + 1].any():
                a, b, c, d = vertex(i, j), vertex(i + 1, j), vertex(i + 1, j + 1), vertex(i, j + 1)
                polygons += [(a, b, c), (a, c, d)]
    uv = np.array(points, float)
    w = weights(rig, layer, uv + (l, t), bones)
    vec = lambda p: "PackedVector2Array(" + ", ".join(f"{x:g}, {y:g}" for x, y in p) + ")"
    rows = ", ".join(f'"{path_of(rig, b)}", PackedFloat32Array({", ".join(f"{v:.3g}" for v in w[i])})' for i, b in enumerate(bones))
    hidden = "visible = false\n" if layer in FACES and FACES[layer][1] != rig[FACES[layer][0]] else ""
    _, x, y = rig["bones"]["root"]
    return (f'[node name="{layer}" type="Polygon2D" parent="."]\n{hidden}texture = ExtResource("{layer}")\nskeleton = NodePath("../Skeleton")\n'
            f"polygon = {vec(uv + (l - x, t - y))}\nuv = {vec(uv * TEXEL)}\n"
            f'polygons = [{", ".join("PackedInt32Array(%d, %d, %d)" % p for p in polygons)}]\nbones = [{rows}]\n')


def file_of(layer):
    return layer if layer.startswith("camp") else f"rig_{layer}"


def track(i, path, times, values, discrete=False):
    return (f'tracks/{i}/type = "value"\ntracks/{i}/imported = false\ntracks/{i}/enabled = true\ntracks/{i}/path = NodePath("{path}")\n'
            f"tracks/{i}/interp = 1\ntracks/{i}/loop_wrap = true\ntracks/{i}/keys = {{\n"
            f'"times": PackedFloat32Array({", ".join(f"{t:.4g}" for t in times)}),\n"transitions": PackedFloat32Array({", ".join("1" for _ in times)}),\n'
            f'"update": {int(discrete)},\n"values": [{", ".join(values)}]\n}}\n')


def animation(rig, name, spec, moving, scaled):
    times, ang, off, size = spec["baked"]
    out = [f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = {spec["length"]}\n' + ("loop_mode = 1\n" if spec.get("loop") else "")]
    add = lambda path, t, v, d=False: out.append(track(len(out) - 1, path, t, v, d))
    for b in rig["bones"]:                          # tous les os à chaque fois, pour qu'un geste n'en laisse aucun de travers
        node = "Skeleton/" + path_of(rig, b)
        t, v = thin(times, np.unwrap(ang[b])[:, None], .002)
        add(node + ":rotation", t, [f"{x[0]:.4f}" for x in v])
        if b in moving:
            t, v = thin(times, off[b], .3)
            add(node + ":position", t, [f"Vector2({x:.2f}, {y:.2f})" for x, y in v])
        if b in scaled:
            s = size.get(b, np.zeros(len(times)))
            t, v = thin(times, np.stack([1 + s * (.6 if b == "chest" else 1), 1 + s], -1), .0008)
            add(node + ":scale", t, [f"Vector2({x:.4f}, {y:.4f})" for x, y in v])
    x, y, w, h = rig["shadow"]
    drift = off["root"] - local_rest(rig, "root")
    shade = np.interp(-drift[:, 1], [0, 90], [1, .78])
    t, v = thin(times, np.stack([x + drift[:, 0] + size.get("shadow", 0), np.full(len(times), y)], -1), .5)
    add("shadow:position", t, [f"Vector2({a:.1f}, {b:g})" for a, b in v])
    t, v = thin(times, shade[:, None], .004)
    add("shadow:scale", t, [f"Vector2({a[0] * w:.3f}, {a[0] * h:.3f})" for a in v])
    for layer, *_ in rig["meshes"]:                 # toutes les expressions, pour ne jamais en garder une
        if layer in FACES:
            part, look = FACES[layer]
            keys = [(t, str(v == look).lower()) for t, v in spec.get(part, [(0, rig[part])])]
            keys = [k for i, k in enumerate(keys) if i == 0 or k[1] != keys[i - 1][1]]
            # Godot saute la clé de départ quand le fondu commence à zéro : l'expression est redonnée pendant et après lui.
            keys = sorted(keys + [(t, [v for at, v in keys if at <= t][-1]) for t in (.05, .1, .4) if t not in {at for at, _ in keys}])
            add(f"{layer}:visible", [t for t, _ in keys], [v for _, v in keys], True)
    return "".join(out)


SHADOW = '[node name="shadow" type="Sprite2D" parent="."]\nposition = Vector2({}, {})\nscale = Vector2({}, {})\ntexture = SubResource("shadow")\n'
SHADOW_TEXTURE = ('[sub_resource type="Gradient" id="shade"]\noffsets = PackedFloat32Array(0, 0.45, 1)\ncolors = PackedColorArray(0, 0, 0, 0.42, 0, 0, 0, 0.3, 0, 0, 0, 0)\n\n'
                  '[sub_resource type="GradientTexture2D" id="shadow"]\ngradient = SubResource("shade")\nwidth = 128\nheight = 128\nfill = 1\n'
                  'fill_from = Vector2(0.5, 0.5)\nfill_to = Vector2(1, 0.5)\n')


def rig_scene(rig, root):
    anims = rig["anims"]
    for spec in anims.values():
        spec["baked"] = bake(rig, spec)
    still = {b: local_rest(rig, b) for b in rig["bones"]}
    moving = {b for s in anims.values() for b, v in s["baked"][2].items() if np.abs(v - still[b]).max() > .01}
    scaled = {b for s in anims.values() for b in s["baked"][3]} - {"shadow"}
    out = [f'[ext_resource type="Texture2D" path="{RES}/{file_of(n)}.png" id="{n}"]' for n, *_ in rig["meshes"]]
    out += ["", SHADOW_TEXTURE] + [animation(rig, n, s, moving, scaled) for n, s in anims.items()]
    # Un geste répété avant sa fin passe par son double : il se fond au lieu de sauter à sa première image.
    names = {n: n for n in anims} | {f"{n}_again": n for n, s in anims.items() if not s.get("loop") and not s.get("hold")}
    out.append('[sub_resource type="AnimationLibrary" id="library"]\n_data = {\n' + ",\n".join(f'&"{a}": SubResource("{n}")' for a, n in names.items()) + "\n}\n")
    out.append(f'[node name="{root}" type="Node2D"]\n\n{SHADOW.format(*rig["shadow"])}\n[node name="Skeleton" type="Skeleton2D" parent="."]\n')
    for b, (parent, _, _) in rig["bones"].items():
        x, y = still[b]
        where = "Skeleton" + ("/" + path_of(rig, parent) if parent else "")
        out.append(f'[node name="{b}" type="Bone2D" parent="{where}"]\nposition = Vector2({x:g}, {y:g})\nrest = Transform2D(1, 0, 0, 1, {x:g}, {y:g})\n'
                   "auto_calculate_length_and_angle = false\nlength = 16.0\n")
    out += [mesh(rig, *m) for m in rig["meshes"]]
    loops = [n for n, s in anims.items() if s.get("loop")]
    gestures = [n for n in names if n not in loops]
    blends = [(a, b, .35) for a in loops for b in loops if a != b] + [(a, b, .06) for a in loops for b in gestures]
    blends += [(a, b, .2) for a in gestures for b in loops if a != "die"] + [(a, b, .08) for a in gestures for b in gestures if a != b and a != "die"]
    out.append('[node name="AnimationPlayer" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("library")\n}\n' + f'autoplay = "{rig["default"]}"\n'
               + (f'blend_times = [{", ".join(f"""&"{a}", &"{b}", {t}""" for a, b, t in blends)}]\n' if blends else ""))
    return "[gd_scene format=3]\n\n" + "\n".join(out)


def head(scripts=(), resources=()):
    rows = [f'[ext_resource type="Script" path="res://src/Core/Nodes/{path}.cs" id="{n}"]' for n, path in scripts]
    rows += [f'[ext_resource type="{kind}" path="{path}" id="{n}"]' for n, kind, path in resources]
    return "[gd_scene format=3]\n\n" + "\n".join(rows) + "\n\n"


def control(name, parent, l, t, r, b, extra="mouse_filter = 2\n", unique=True):
    return (f'[node name="{name}" type="Control" parent="{parent}"]\n' + ("unique_name_in_owner = true\n" if unique else "") + "layout_mode = 3\nanchors_preset = 0\n"
            f"offset_left = {l}.0\noffset_top = {t}.0\noffset_right = {r}.0\noffset_bottom = {b}.0\n{extra}\n")


def marker(name, x, y):
    return f'[node name="{name}" type="Marker2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2({x}, {y})\n\n'


def instance(parent, x, y, scale):
    return (f'[node name="Visuals" parent="{parent}" instance=ExtResource("rig")]\nunique_name_in_owner = true\n'
            f"position = Vector2({x}, {y})\nscale = Vector2({scale}, {scale})\n\n")


RIG, CAMP_RIG = (("rig", "PackedScene", f"res://scenes/koishi/koishi_{n}.tscn") for n in ("rig", "camp_rig"))


def combat():
    return (head([("script", "Combat/NCreatureVisuals")], [RIG]) + '[node name="Koishi" type="Node2D"]\nscript = ExtResource("script")\n\n'
            + control("FormVfx", ".", 0, 0, 0, 0) + instance(".", 0, 0, SCALE) + control("Bounds", ".", -115, -322, 115, 0)
            + marker("CenterPos", 0, -165) + marker("IntentPos", 0, -375) + marker("OrbPos", 0, -165) + marker("TalkPos", 45, -255))


def merchant():
    return head([("script", "Screens/Shops/NMerchantCharacter")], [RIG]) + '[node name="KoishiMerchant" type="Node2D"]\nscript = ExtResource("script")\n\n' + instance(".", 0, 0, SCALE)


def rest_site():
    reticle = ("reticle", "PackedScene", "res://scenes/ui/selection_reticle.tscn")
    spot = lambda name, x, y: control(name, "ControlRoot", x, y, x, y)
    return (head([("script", "RestSite/NRestSiteCharacter")], [CAMP_RIG, reticle])
            + '[node name="KoishiRestSite" type="Node2D"]\nscript = ExtResource("script")\n\n' + control("ControlRoot", ".", 0, 0, 0, 0, unique=False)
            + instance("ControlRoot", 60, 250, CAMP_SCALE)
            + '[node name="SelectionReticle" parent="ControlRoot" instance=ExtResource("reticle")]\nunique_name_in_owner = true\n'
              "offset_left = -95.0\noffset_top = -155.0\noffset_right = 215.0\noffset_bottom = 270.0\n\n"
            + control("Hitbox", "ControlRoot", -85, -145, 205, 260, "") + spot("ThoughtBubbleRight", 165, -90) + spot("ThoughtBubbleLeft", -45, -90))


FULL = "layout_mode = 1\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\ngrow_horizontal = 2\ngrow_vertical = 2\npivot_offset = Vector2(64, 64)\nmouse_filter = 2\n"
FADE = ('[sub_resource type="Curve" id="fade_c"]\n_data = [Vector2(0, 1), 0.0, 0.0, 0, 0, Vector2(0.6, 0.9), 0.0, 0.0, 0, 0, Vector2(1, 0), 0.0, 0.0, 0, 0]\npoint_count = 3\n\n'
        '[sub_resource type="CurveTexture" id="fade"]\ncurve = SubResource("fade_c")\n\n')


def energy_counter():
    """L'anneau de ronces tourne autour de la rose ; quelques coeurs bleus s'échappent quand l'énergie change."""
    cx, cy, side = 509, 511, 950                    # centre et côté de l'orbe dans energie.png

    def layer(name, parent):
        l, t, w, h = LAYERS[name]
        k = 128 / side
        x, y = 64 + (l - cx) * k, 64 + (t - cy) * k
        return (f'[node name="{name}" type="TextureRect" parent="{parent}"]\nlayout_mode = 0\noffset_left = {x:.2f}\noffset_top = {y:.2f}\noffset_right = {x + w * k:.2f}\n'
                f'offset_bottom = {y + h * k:.2f}\npivot_offset = Vector2({64 - x:.2f}, {64 - y:.2f})\nmouse_filter = 2\ntexture = ExtResource("{name}")\nexpand_mode = 1\n\n')

    def burst(side_name, amount, low, high):
        return (f'[node name="EnergyVfx{side_name}" type="Node2D" parent="." node_paths=PackedStringArray("_particles")]\nunique_name_in_owner = true\nposition = Vector2(64, 64)\n'
                f'script = ExtResource("particles")\n_particles = [NodePath("Hearts")]\n\n[node name="Hearts" type="GPUParticles2D" parent="EnergyVfx{side_name}"]\n'
                f'modulate = Color(0.35, 0.62, 1, 1)\nemitting = false\namount = {amount}\ntexture = ExtResource("heart")\nlifetime = 0.9\none_shot = true\nexplosiveness = 1.0\n'
                f'process_material = SubResource("burst_{low}")\n\n')

    speeds = {"Back": (70, 170), "Front": (60, 140)}
    body = head([("script", "Combat/NEnergyCounter"), ("particles", "Vfx/Utilities/NParticlesContainer")],
                [("orb_glass", "Texture2D", f"{RES}/orb_glass.png"), ("orb_ring", "Texture2D", f"{RES}/orb_ring.png"), ("heart", "Texture2D", f"{RES}/trail_heart.png"),
                 ("font", "FontVariation", "res://themes/kreon_bold_shared.tres"), ("label", "Script", "res://addons/mega_text/MegaLabel.cs")]) + FADE
    for low, high in speeds.values():
        body += (f'[sub_resource type="ParticleProcessMaterial" id="burst_{low}"]\nparticle_flag_disable_z = true\nemission_shape = 1\nemission_sphere_radius = 30.0\n'
                 f"angle_min = -25.0\nangle_max = 25.0\ndirection = Vector3(0, -1, 0)\nspread = 110.0\ninitial_velocity_min = {low}.0\ninitial_velocity_max = {high}.0\n"
                 'gravity = Vector3(0, -40, 0)\ndamping_min = 60.0\ndamping_max = 120.0\nscale_min = 0.25\nscale_max = 0.6\nalpha_curve = SubResource("fade")\n\n')
    body += ('[node name="KoishiEnergyCounter" type="Control"]\nlayout_mode = 3\nanchors_preset = 0\noffset_right = 128.0\noffset_bottom = 128.0\npivot_offset = Vector2(64, 64)\n'
             'script = ExtResource("script")\n\n' + burst("Back", 8, *speeds["Back"])
             + f'[node name="Layers" type="Control" parent="."]\nunique_name_in_owner = true\n{FULL}\n' + layer("orb_glass", "Layers")
             + f'[node name="RotationLayers" type="Control" parent="Layers"]\nunique_name_in_owner = true\n{FULL}\n' + layer("orb_ring", "Layers/RotationLayers")
             + burst("Front", 5, *speeds["Front"]))
    return body + (
        '[node name="Label" type="Label" parent="."]\nlayout_mode = 1\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\n'
        "offset_left = 16.0\noffset_top = -29.0\noffset_right = -16.0\noffset_bottom = 29.0\ngrow_horizontal = 2\ngrow_vertical = 2\n"
        "theme_override_colors/font_color = Color(1, 0.9647, 0.8863, 1)\ntheme_override_colors/font_shadow_color = Color(0, 0, 0, 0.1882)\n"
        "theme_override_colors/font_outline_color = Color(0.122, 0.29, 0.173, 1)\ntheme_override_constants/shadow_offset_x = 3\ntheme_override_constants/shadow_offset_y = 2\n"
        "theme_override_constants/outline_size = 16\ntheme_override_constants/shadow_outline_size = 16\n"
        'theme_override_fonts/font = ExtResource("font")\ntheme_override_font_sizes/font_size = 36\ntext = "3/3"\nhorizontal_alignment = 1\nvertical_alignment = 1\n'
        'script = ExtResource("label")\nMinFontSize = 32\nMaxFontSize = 36\n')


def card_trail():
    """Ruban vert, filet bleu comme ses cordons, et des coeurs qui traînent derrière la carte."""
    def ribbon(name, color, width, texture):
        return (f'[node name="{name}" type="Line2D" parent="Trails"]\nmodulate = Color({color})\nmaterial = SubResource("add")\nwidth = {width}.0\nwidth_curve = SubResource("width")\n'
                f'gradient = SubResource("tail")\ntexture = ExtResource("{texture}")\ntexture_mode = 2\njoint_mode = 2\nscript = ExtResource("line")\n\n')

    def card(name, color, scale):
        return f'[node name="{name}" type="Sprite2D" parent="Sprites"]\nmodulate = Color({color})\nmaterial = SubResource("add")\nscale = Vector2({scale}, {scale})\ntexture = ExtResource("card")\n\n'

    def particles(name, color, amount, lifetime, texture, scales, extra):
        return (f'[node name="{name}" type="CPUParticles2D" parent="Sprites"]\nmodulate = Color({color})\nmaterial = SubResource("add")\namount = {amount}\nlifetime = {lifetime}\nrandomness = 0.6\n'
                f'lifetime_randomness = 0.6\nlocal_coords = false\ntexture = ExtResource("{texture}")\nemission_shape = 3\nemission_rect_extents = Vector2(26, 32)\ndirection = Vector2(0, -1)\n'
                f"spread = 180.0\n{extra}scale_amount_min = {scales[0]}\nscale_amount_max = {scales[1]}\ncolor_ramp = SubResource(\"fade\")\n\n")

    vfx = "res://images/packed/vfx/"
    return (head([("vfx", "Vfx/NCardTrailVfx"), ("line", "Vfx/NCardTrail")],
                 [("ribbon", "Texture2D", vfx + "trail.png"), ("ribbon2", "Texture2D", vfx + "trail2.png"), ("card", "Texture2D", vfx + "small_card_silhouette.png"),
                  ("heart", "Texture2D", f"{RES}/trail_heart.png"), ("brush", "Texture2D", "res://images/vfx/brush_particle_2.png")])
            + '[sub_resource type="CanvasItemMaterial" id="add"]\nblend_mode = 1\n\n'
              '[sub_resource type="Curve" id="width"]\n_data = [Vector2(0, 0.05), 0.0, 1.2, 0, 0, Vector2(0.9, 0.95), 0.0, 0.0, 0, 0, Vector2(1, 0.7), 0.0, 0.0, 0, 0]\npoint_count = 3\n\n'
              '[sub_resource type="Gradient" id="tail"]\noffsets = PackedFloat32Array(0, 0.3, 0.8)\ncolors = PackedColorArray(0, 0, 0, 0, 0.3, 0.4, 0.35, 0.4, 1, 1, 1, 1)\n\n'
              '[sub_resource type="Gradient" id="fade"]\noffsets = PackedFloat32Array(0, 0.6, 1)\ncolors = PackedColorArray(1, 1, 1, 1, 1, 1, 1, 0.8, 1, 1, 1, 0)\n\n'
              '[node name="KoishiCardTrail" type="Node2D"]\nshow_behind_parent = true\nscript = ExtResource("vfx")\n\n[node name="Trails" type="Node2D" parent="."]\n\n'
            + ribbon("OuterTrail", "0.16, 0.8, 0.42, 0.75", 92, "ribbon") + ribbon("InnerTrail", "0.35, 0.6, 1, 0.6", 48, "ribbon2")
            + '[node name="Sprites" type="Node2D" parent="."]\n\n'
            + particles("Mist", "0.3, 0.9, 0.5, 0.5", 30, 1.4, "brush", (.2, .7), "gravity = Vector2(0, 0)\ninitial_velocity_min = 12.0\ninitial_velocity_max = 30.0\nangle_min = -180.0\nangle_max = 180.0\n")
            + particles("Hearts", "0.4, 0.66, 1, 1", 18, 1.1, "heart", (.14, .38),
                        "gravity = Vector2(0, -50)\ninitial_velocity_min = 24.0\ninitial_velocity_max = 80.0\nangular_velocity_min = -40.0\nangular_velocity_max = 40.0\nangle_min = -25.0\nangle_max = 25.0\n")
            + card("CardGlow", "0.16, 0.85, 0.42, 0.75", 1.1) + card("CardCore", "0.45, 0.7, 1, 0.5", .9))


def main():
    files = {
        "koishi/koishi_rig": rig_scene(BODY, "KoishiRig"),
        "koishi/koishi_camp_rig": rig_scene(CAMP, "KoishiCampRig"),
        "creature_visuals/koishi": combat(), "merchant/characters/koishi_merchant": merchant(), "rest_site/characters/koishi_rest_site": rest_site(),
        "combat/energy_counters/koishi_energy_counter": energy_counter(), "vfx/card_trail_koishi": card_trail()}
    for name, text in files.items():
        path = SCENES / f"{name}.tscn"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text.rstrip() + "\n", encoding="utf-8", newline="\n")
    print(", ".join(f"{n} {len(t) // 1024} Ko" for n, t in files.items()))


if __name__ == "__main__":
    main()
