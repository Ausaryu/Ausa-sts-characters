#!/usr/bin/env python3
"""Squelette animé de Doremy : maillages pondérés, poses clés et physique précalculée.

Lit les calques de model_layers.py, écrit mod/Doremi/scenes/doremy_{rig,visuals,merchant,rest_site}.tscn.
Unités : pixels du dessin, degrés (sens horaire), secondes.
    uv run --with numpy --with pillow scripts/model_rig.py

Une animation = des poses clés sur les os principaux (ANIMS). Bonnet, cape, queue, cheveux et jupe (CHAINS) sont simulés
comme des ressorts, puis tout est échantillonné. Le corps n'est jamais redimensionné : seuls les os tournent et se déplacent.
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
META = json.loads((ROOT / "mod/art/doremy_rig.json").read_text())
LAYERS, TEXEL = META["layers"], META["texel"]
IMAGES, SCENES, RES = ROOT / "mod/Doremi/images/character", ROOT / "mod/Doremi/scenes", "res://Doremi"
SCALE, ORIGIN, FPS, SIM = .304, (449, 1105), 30, 240

# Os : parent, articulation. Les parents viennent avant les enfants.
BONES = {
    "root": (None, 449, 1105), "hips": ("root", 478, 445), "spine": ("hips", 478, 422), "chest": ("spine", 478, 385),
    "neck": ("chest", 454, 266), "head": ("neck", 450, 240),
    "hair_l": ("head", 425, 205), "hair_b": ("head", 385, 205), "hair_r": ("head", 535, 205),
    "cap": ("head", 333, 125), "cap2": ("cap", 247, 135), "cap3": ("cap2", 236, 257), "cap4": ("cap3", 220, 377), "cap5": ("cap4", 193, 497),
    "cap6": ("cap5", 158, 610), "pom": ("cap6", 133, 667),
    "arm_l": ("chest", 432, 325), "fore_l": ("arm_l", 462, 400), "hand_l": ("fore_l", 538, 362), "book": ("hand_l", 511, 361),
    "arm_r": ("chest", 537, 335), "fore_r": ("arm_r", 566, 405), "hand_r": ("fore_r", 640, 330),
    "drape": ("chest", 405, 290), "drape_r": ("chest", 520, 300),
    "cape": ("chest", 400, 372), "cape2": ("cape", 313, 430), "cape3": ("cape2", 220, 483), "cape4": ("cape3", 143, 557),
    "tail": ("hips", 400, 457), "tail2": ("tail", 333, 510), "tail3": ("tail2", 287, 590), "tail4": ("tail3", 240, 683), "tail5": ("tail4", 167, 713), "tail6": ("tail5", 100, 720),
    "thigh_l": ("hips", 462, 470), "shin_l": ("thigh_l", 412, 740), "foot_l": ("shin_l", 400, 930),
    "thigh_r": ("hips", 495, 470), "shin_r": ("thigh_r", 478, 740), "foot_r": ("shin_r", 464, 930),
    "sk_l": ("hips", 445, 445), "sk_l2": ("sk_l", 365, 590), "sk_l3": ("sk_l2", 290, 700),
    "sk_m": ("hips", 478, 445), "sk_m2": ("sk_m", 455, 600), "sk_m3": ("sk_m2", 440, 720),
    "sk_r": ("hips", 510, 445), "sk_r2": ("sk_r", 555, 600), "sk_r3": ("sk_r2", 585, 710),
    "seat": ("root", 478, 750),
}
# Extrémité des chaînes (sens de la gravité et du vent) : le centre de l'os suivant, ou ce point.
TIPS = {"head": (470, 60), "hair_l": (463, 268), "hair_b": (365, 252), "hair_r": (518, 275), "pom": (103, 712), "hand_l": (510, 360), "hand_r": (725, 320),
        "drape": (330, 392), "drape_r": (566, 336), "cape4": (119, 677), "tail6": (13, 790), "sk_l3": (215, 790), "sk_m3": (425, 840), "sk_r3": (610, 815),
        "book": (511, 300), "foot_l": (405, 1055), "foot_r": (464, 1055), "seat": (478, 800)}
# Bordure blanche du bonnet : calque à part, découpé de la tête, avec deux chaînes de quatre os partant du milieu de l'arc.
# Au sol, ils la déplient à plat. Points de l'axe de l'arc, d'un bout à l'autre (dessin).
BRIM_AXIS = [(351.0, 238.4), (340.2, 198.6), (359.3, 161.3), (380.0, 132.9), (402.2, 109.1), (429.1, 89.7), (461.9, 74.0), (502.5, 66.3), (538.5, 86.2)]
BRIM_HALF = 24
for _side, _order in (("r", BRIM_AXIS[4:]), ("l", BRIM_AXIS[4::-1])):
    for _k in range(4):
        BONES[f"brim_{_side}{_k + 1}"] = ("head" if _k == 0 else f"brim_{_side}{_k}", *_order[_k])
    TIPS[f"brim_{_side}4"] = _order[4]
BRIM = [b for b in BONES if b.startswith("brim_")]


def brim_flat(head_angle, shift):
    """Angles qui posent la bordure à plat (chaîne droite vers la droite, chaîne gauche vers la gauche) pour une tête tournée de
    head_angle degrés, et décalage (dessin, repère du monde) de son milieu."""
    out = {}
    for side, order, goal in (("r", BRIM_AXIS[4:], 0), ("l", BRIM_AXIS[4::-1], 180)):
        prev = head_angle
        for k in range(4):
            (x0, y0), (x1, y1) = order[k], order[k + 1]
            want = goal - math.degrees(math.atan2(y1 - y0, x1 - x0)) - prev
            want = (want + 180) % 360 - 180
            out[f"brim_{side}{k + 1}"] = want
            prev += want
        c, s_ = math.cos(math.radians(-head_angle)), math.sin(math.radians(-head_angle))
        out[f"brim_{side}1.x"], out[f"brim_{side}1.y"] = shift[0] * c - shift[1] * s_, shift[0] * s_ + shift[1] * c
    return out
# Physique : raideur, amortissement, part de gravité, sensibilité au mouvement, limite en degrés.
CHAINS = {
    "hair_l": (240, 17, .25, .5, 14), "hair_b": (240, 17, .2, .5, 12), "hair_r": (240, 17, .25, .5, 14),
    "cap": (190, 17, .1, .4, 5), "cap2": (110, 13, .45, .6, 12), "cap3": (75, 10, .5, .65, 13), "cap4": (62, 9, .4, .65, 14), "cap5": (54, 8, .35, .65, 15), "cap6": (48, 7, .3, .65, 17), "pom": (60, 7, .2, .6, 20),
    "drape": (170, 14, .4, .6, 10), "drape_r": (190, 15, .3, .5, 10),
    "cape": (85, 11, .25, .7, 14), "cape2": (62, 9, .2, .8, 16), "cape3": (52, 8, .15, .9, 18), "cape4": (44, 7, .1, 1, 24),
    "tail": (90, 12, 0, .5, 10), "tail2": (75, 10, 0, .5, 10), "tail3": (65, 9, 0, .5, 12), "tail4": (58, 8, 0, .5, 13), "tail5": (52, 7.5, 0, .5, 15), "tail6": (48, 7, 0, .6, 18),
    "sk_l": (120, 14, .45, .7, 8), "sk_l2": (90, 11, .35, .8, 10), "sk_l3": (70, 9, .25, .9, 13),
    "sk_m": (130, 14, .45, .7, 7), "sk_m2": (95, 11, .35, .8, 9), "sk_m3": (75, 9, .25, .9, 12),
    "sk_r": (120, 14, .45, .7, 8), "sk_r2": (90, 11, .35, .8, 10), "sk_r3": (70, 9, .25, .9, 13),
}
# Souffle permanent : amplitude en degrés, retard le long de la chaîne. Un cycle dure environ 2 s.
WIND = {"hair_l": (2, .3), "hair_b": (1.8, .8), "hair_r": (2.4, .6), "cap2": (1.4, 0), "cap3": (2, .6), "cap4": (2.8, 1.2), "cap5": (3.6, 1.8), "cap6": (4.4, 2.4), "pom": (4, 2.9), "drape": (1.2, .3), "drape_r": (1.2, .9),
        "cape": (2.4, .2), "cape2": (3.6, .9), "cape3": (5, 1.6), "cape4": (7.5, 2.4), "tail": (2, 0), "tail2": (3, .6), "tail3": (4, 1.2), "tail4": (5, 1.8), "tail5": (6.5, 2.4), "tail6": (8, 3),
        "sk_l": (1, .2), "sk_l2": (2, .8), "sk_l3": (3.6, 1.5), "sk_m": (.8, .6), "sk_m2": (1.6, 1.2), "sk_m3": (3, 1.9), "sk_r": (1, 1), "sk_r2": (2, 1.6), "sk_r3": (3.6, 2.3)}
# Pose de base ajoutée à toutes les autres : bonnet un peu plus tombant, bras tendu plus bas.
BASE = {"cap2": 6, "cap3": 3, "tail": -3}

HEAD_ONLY = {"head": 0}
# Maillages, de l'arrière vers l'avant : calque, pas de la grille, os influents avec leur épaisseur (zone rigide).
MESHES = [
    ("crescent", 80, {"seat": 0}),
    ("cap", 22, {"head": 40, "cap": 34, "cap2": 42, "cap3": 46, "cap4": 44, "cap5": 40, "cap6": 26, "pom": 46}),
    ("cape", 18, {"chest": 20, "cape": 30, "cape2": 30, "cape3": 30, "cape4": 26}),
    ("tail", 14, {"tail": 12, "tail2": 10, "tail3": 10, "tail4": 10, "tail5": 10, "tail6": 26}),
    ("cushion", 80, {"seat": 0}),
    ("back_arm", 11, {"arm_r": 14, "fore_r": 14, "hand_r": 24}),
    ("leg_r", 16, {"thigh_r": 20, "shin_r": 24, "foot_r": 28}),
    ("leg_l", 16, {"thigh_l": 20, "shin_l": 24, "foot_l": 28}),
    ("skirt", 20, {"hips": 24, "sk_l": 26, "sk_l2": 34, "sk_l3": 42, "sk_m": 26, "sk_m2": 34, "sk_m3": 42, "sk_r": 26, "sk_r2": 34, "sk_r3": 42}),
    ("body", 13, {"hips": 12, "spine": 18, "chest": 40, "neck": 10}),
    ("flap", 13, {"chest": 10, "drape_r": 14}),
    ("book", 60, {"book": 0}),
    ("arm", 10, {"arm_l": 14, "fore_l": 14, "hand_l": 16}),
    ("mantle", 13, {"chest": 34, "drape": 22}),
    ("head", 12, {"head": 60, "hair_l": 9, "hair_b": 16, "hair_r": 12}),
    ("brim", 6, {b: 22 for b in ("brim_l4", "brim_l3", "brim_l2", "brim_l1", "brim_r1", "brim_r2", "brim_r3", "brim_r4")}),
    *((n, 60, HEAD_ONLY) for n in ("eye_half", "eye_closed", "eye_happy", "eye_hurt", "mouth_open", "mouth_yawn", "mouth_grit", "mouth_sleep")),
]
SEGMENTS = {"hips": ((440, 440), (518, 440)), "spine": ((445, 415), (520, 415)), "neck": ((452, 262), (452, 240)), "pom": ((103, 712), (103, 712)),
            "foot_l": ((395, 960), (405, 1040)), "foot_r": ((455, 960), (464, 1040)), "hand_l": ((548, 360), (560, 350)), "hand_r": ((660, 325), (725, 325))}
MESH_SEGMENTS = {("cap", "head"): ((480, 75), (345, 175)), ("cape", "chest"): ((425, 330), (425, 390)), ("mantle", "chest"): ((400, 270), (480, 285)),
                 ("flap", "chest"): ((490, 285), (520, 300)), ("body", "chest"): ((470, 290), (490, 380)), ("head", "head"): ((440, 90), (470, 190)), ("tail", "tail6"): ((85, 730), (30, 775))}
FACES = [m[0] for m in MESHES if m[0].startswith(("eye_", "mouth_"))]
PROPS = ("cushion", "crescent")


# ---------------------------------------------------------------- poses clés
def ease(name, u):
    return {"io": lambda: u * u * (3 - 2 * u), "in": lambda: u ** 3, "out": lambda: 1 - (1 - u) ** 3, "lin": lambda: u,
            "back": lambda: 1 + 2.4 * (u - 1) ** 3 + 1.4 * (u - 1) ** 2}[name]()


def table(times, eases, rows, base=None):
    """Une colonne par temps clé ; « eases » donne le mouvement qui mène à chaque clé. « base » : canaux constants."""
    for name, values in rows.items():
        assert len(values) == len(times) == len(eases) + 1, (name, values)
    out = {name: [(times[0], v, "io")] for name, v in (base or {}).items() if name not in rows}
    return out | {name: [(t, v, e) for t, v, e in zip(times, values, ["io"] + eases)] for name, values in rows.items()}


def wave(length, cycles, amp, delay=0., mean=0.):
    """Balancement régulier qui boucle."""
    n = cycles * 8
    return [(length * i / n, mean + amp * math.sin(2 * math.pi * (cycles * i / n - delay)), "lin") for i in range(n + 1)]


# Assise : cuisses vers l'avant, tibias pendants, jupe drapée sur les genoux.
SIT = {"hips.y": 225, "hips": -4, "thigh_l": -36, "shin_l": 34, "thigh_r": -46, "shin_r": 40, "foot_l": 12, "foot_r": 10, "thigh_l.y": -75, "thigh_r.y": -85,
       "sk_r": -50, "sk_r2": 42, "sk_r3": 14, "sk_m": -38, "sk_m2": 32, "sk_m3": 10, "sk_l": -22, "sk_l2": 6, "sk_l3": 14, "tail": 26, "tail2": -10, "seat.y": -40}
# À genoux, jambes repliées sous la jupe étalée.
KNEEL = {"hips.y": 294, "thigh_l": -30, "shin_l": 122, "thigh_r": -36, "shin_r": 128, "foot_l": 20, "foot_r": 20, "thigh_l.y": -60, "thigh_r.y": -60,
         "sk_r": -42, "sk_r2": 32, "sk_r3": -12, "sk_m": -18, "sk_m2": 24, "sk_m3": -10, "sk_l": 8, "sk_l2": 10, "sk_l3": 12, "tail": 36, "tail2": -6, "tail3": -20}
BLINK = lambda *ts: {"eye_half": [x for t in ts for x in ((t, t + .05), (t + .14, t + .2))], "eye_closed": [(t + .05, t + .14) for t in ts]}


def sit(asleep):
    L = 6 if asleep else 8
    pose = {k: [(0, v, "io")] for k, v in SIT.items()}
    pose["hips.y"] = wave(L, 2, 7, 0, SIT["hips.y"])
    pose["seat.y"] = wave(L, 2, 7, 0, SIT["seat.y"])
    pose["chest"] = wave(L, 2, 1.4, .1, 3)
    pose["chest.s"] = wave(L, 2, .012, 0, .012)
    pose["head"] = wave(L, 1, 3, .1, 2)
    pose["arm_r"], pose["fore_r"] = wave(L, 2, 3, .15, 24), wave(L, 2, 4, .25, 22)
    pose["shin_l"], pose["shin_r"] = wave(L, 2, 11, 0, SIT["shin_l"]), wave(L, 2, 11, .5, SIT["shin_r"])
    return pose


def sleep():
    """Pelotonnée sur le coussin posé au sol : la tête dodeline au rythme de la respiration."""
    L = 6
    pose = {k: [(0, v, "io")] for k, v in KNEEL.items()}
    pose["hips.y"], pose["seat.y"] = [(0, 205, "io")], [(0, 180, "io")]
    pose["spine"], pose["chest"] = wave(L, 2, 1.4, 0, 9), wave(L, 2, 2, .05, 10)
    pose["chest.s"] = wave(L, 2, .02, 0, .015)
    pose["neck"], pose["head"] = [(0, 6, "io")], wave(L, 2, 4.5, .1, 18)
    pose["arm_r"], pose["fore_r"], pose["hand_r"] = [(0, 24, "io")], [(0, 46, "io")], [(0, 14, "io")]
    pose["arm_l"], pose["fore_l"], pose["hand_l"] = [(0, 8, "io")], [(0, 6, "io")], [(0, 4, "io")]
    return pose


# Mort, au rythme de l'ancienne : coup, lutte en l'air, chute à genoux (sept premières clés), puis elle bascule en avant
# et se dissout en poussière de rêve juste avant de toucher le sol. Restent le bonnet et le livre.
DEAD_START = {
    "hips.x": [0, -64, -66, -40, -14, -10, -12],
    "hips.y": [0, -20, 26, 30, 302, 286, 292],
    "hips": [0, -14, -4, 4, 6, 2, 0],
    "spine": [0, -13, 5, 8, 17, 9, 5],
    "chest": [0, -15, 8, 10, 18, 9, 6],
    "neck": [0, -4, 3, 4, 9, 4, 1],
    "head": [0, -20, 14, 8, 24, 9, -4],
    "arm_r": [0, -50, -10, -34, 10, 18, 16],
    "fore_r": [0, -36, -26, -20, 30, 38, 34],
    "hand_r": [0, 18, -14, -20, 16, 20, 14],
    "arm_l": [0, -22, 0, -10, 8, 4, 4],
    "fore_l": [0, -12, -4, -8, 8, 4, 4],
    "hand_l": [0, 0, 0, 0, 6, 4, 4],
    "thigh_l": [0, -14, -7.5, -9, -30, -29.1, -30],
    "shin_l": [0, 0, 30.5, 36.6, 122, 118.34, 122],
    "thigh_r": [0, -14, -9, -10.8, -36, -34.92, -36],
    "shin_r": [0, 0, 32, 38.4, 128, 124.16, 128],
    "foot_l": [0, 0, 5, 6, 20, 19.4, 20],
    "foot_r": [0, 0, 5, 6, 20, 19.4, 20],
    "thigh_l.y": [0, -14, -15, -18, -60, -58.2, -60],
    "thigh_r.y": [0, -14, -15, -18, -60, -58.2, -60],
    "sk_r": [0, 0, -10.5, -12.6, -42, -40.74, -42],
    "sk_r2": [0, 0, 8, 9.6, 32, 31.04, 32],
    "sk_r3": [0, 0, -3, -3.6, -12, -11.64, -12],
    "sk_m": [0, 0, -4.5, -5.4, -18, -17.46, -18],
    "sk_m2": [0, 0, 6, 7.2, 24, 23.28, 24],
    "sk_m3": [0, 0, -2.5, -3, -10, -9.7, -10],
    "sk_l": [0, 0, 2, 2.4, 8, 7.76, 8],
    "sk_l2": [0, 0, 2.5, 3, 10, 9.7, 10],
    "sk_l3": [0, 0, 3, 3.6, 12, 11.64, 12],
    "tail": [0, 0, 9, 10.8, 36, 34.92, 36],
    "tail2": [0, 0, -1.5, -1.8, -6, -5.82, -6],
    "tail3": [0, 0, -5, -6, -20, -19.4, -20]}
# Clés suivantes : en pleine bascule (début de la dissolution), corps invisible couché, bonnet posé au sol, fin.
DEAD_TOPPLE = {"hips.x": 60, "hips.y": 400, "hips": 46, "lie": .5, "spine": 12, "chest": 12, "neck": 4, "head": 6,
               "arm_r": -40, "fore_r": 20, "arm_l": -60, "fore_l": 10, "thigh_l": -24, "shin_l": 80, "thigh_r": -30, "shin_r": 86, "tail": 10}
# Juste avant de toucher le sol : le bonnet flotte encore, un peu moins incliné, la bordure presque dépliée.
DEAD_HOVER = {"hips.x": 138, "hips.y": 700, "hips": 80, "lie": 1, "spine": 6, "chest": 6, "neck": -6, "head": -30,
              "cap2": 10, "cap3": 4, "cap4": 2, "cap5": 2, "cap6": 0, "pom": -6}
DEAD_FLOOR = {"hips.x": 150, "hips.y": 762, "hips": 84, "lie": 1, "spine": 4, "chest": 4, "neck": -10, "head": -38,
              "cap2": 16.8, "cap3": 0, "cap4": -2, "cap5": 0, "cap6": -4, "pom": -12}
BRIM_SHIFT = (0, 32)


def dead_pose():
    head = sum(DEAD_FLOOR.get(b, 0) for b in ("hips", "spine", "chest", "neck", "head"))
    floor_extra = brim_flat(head, BRIM_SHIFT)
    final = {**DEAD_FLOOR, **floor_extra}
    names = set(DEAD_START) | set(DEAD_TOPPLE) | set(DEAD_HOVER) | set(final)
    row = lambda d, n, prev: d.get(n, prev)
    out = {}
    for n in names:
        first = DEAD_START.get(n, [0] * 7)
        top = row(DEAD_TOPPLE, n, first[-1])
        floor = row(final, n, top)
        hover = row(DEAD_HOVER, n, top + (floor - top) * .8) if not n.startswith("brim_") else floor * .75
        out[n] = first + [top, hover, floor, floor, floor]
    return out


ANIMS = {
    # Elle flotte, balance les jambes, puis pique du nez un instant et se reprend.
    "Idle": dict(length=8, loop=True, face={"eye_half": [(1.6, 1.65), (1.74, 1.8), (4.7, 5.3), (6.0, 6.1)], "eye_closed": [(1.65, 1.74), (5.3, 6.0)], "mouth_sleep": [(5.0, 6.05)]}, pose={
        "hips.y": wave(8, 2, 17), "hips.x": wave(8, 1, 7, .1), "hips": wave(8, 1, 1.6, .15), "spine": wave(8, 2, 1.1, .1), "chest": wave(8, 2, 1.5, .2), "chest.s": wave(8, 2, .013, .1, .013),
        "neck": [(0, 0, "io"), (4.6, 0, "io"), (5.8, 5, "io"), (6.08, -3, "out"), (6.7, 0, "io"), (8, 0, "io")],
        "head": [(0, 0, "io"), (1.2, -3, "io"), (2.6, 2, "io"), (3.8, -1, "io"), (4.6, 1, "io"), (5.25, 8, "io"), (5.45, 7, "io"), (5.9, 15, "in"), (6.12, -6, "out"), (6.6, 1.5, "io"), (8, 0, "io")],
        "arm_r": [(0, 0, "io"), (2, -5, "io"), (4, 0, "io"), (5.9, 12, "io"), (6.2, -5, "out"), (7, 1, "io"), (8, 0, "io")],
        "fore_r": [(0, 0, "io"), (2.2, -6, "io"), (4.2, 1, "io"), (6, 15, "io"), (6.3, -8, "out"), (7.1, 1, "io"), (8, 0, "io")],
        "hand_r": [(0, 0, "io"), (2.4, -7, "io"), (4.4, 3, "io"), (6.05, 14, "io"), (6.4, -8, "out"), (7.2, 0, "io"), (8, 0, "io")],
        "arm_l": wave(8, 2, 1.6, .3), "fore_l": wave(8, 2, 1.8, .4),
        "thigh_l": wave(8, 2, 5, .2, 2), "shin_l": wave(8, 2, 9, .32, 7), "foot_l": wave(8, 2, 7, .45, 4),
        "thigh_r": wave(8, 2, 5, .7, -2), "shin_r": wave(8, 2, 9, .82, 9), "foot_r": wave(8, 2, 7, .95, 4),
        "tail": wave(8, 2, 7, 0), "tail3": wave(8, 2, 9, .15), "tail5": wave(8, 2, 10, .3)}),

    # Revers de la main : le bras passe derrière la tête puis fauche vers l'avant.
    "Attack": dict(length=1.0, face={"eye_half": [(.8, .86)], "mouth_open": [(.2, .55)]}, slash=(.19, .31), pose=table(
        [0, .13, .19, .25, .32, .52, 1.0], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -42, -48, 70, 96, 88, 0], "hips.y": [0, -14, -18, 8, 14, 6, 0], "hips": [0, -8, -9, 10, 13, 10, 0],
        "spine": [0, -8, -10, 8, 12, 9, 0], "chest": [0, -9, -11, 8, 12, 9, 0], "head": [0, 13, 16, -14, -20, -15, 0],
        "arm_r": [0, -96, -112, -58, 6, 12, 0], "fore_r": [0, 14, 10, 34, 50, 38, 0], "hand_r": [0, -26, -34, 4, 26, 16, 0],
        "arm_l": [0, 10, 12, -6, -10, -7, 0], "fore_l": [0, 6, 8, -4, -8, -5, 0],
        "thigh_l": [0, -16, -18, 24, 34, 26, 0], "shin_l": [0, 24, 28, 34, 24, 18, 0], "thigh_r": [0, -30, -34, 2, 14, 10, 0], "shin_r": [0, 40, 44, 28, 14, 14, 0],
        "foot_l": [0, 10, 12, 20, 22, 14, 0], "foot_r": [0, 6, 8, 18, 20, 12, 0], "tail": [0, 16, 20, -18, -26, -12, 0]})),
    # Coup de livre remontant : ramené contre la hanche, puis lancé vers l'avant de tout l'élan du corps.
    "Attack2": dict(length=1.05, face={"mouth_grit": [(.04, .22)], "mouth_open": [(.22, .62)]}, pose=table(
        [0, .14, .21, .28, .35, .56, 1.05], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -38, -44, 60, 86, 80, 0], "hips.y": [0, 34, 42, -26, -44, -34, 0], "hips": [0, 6, 8, 4, 6, 5, 0],
        "spine": [0, 9, 12, 2, 3, 3, 0], "chest": [0, 11, 14, 0, 0, 1, 0], "head": [0, -12, -15, -5, -8, -6, 0],
        "arm_l": [0, 34, 42, -34, -50, -44, 0], "fore_l": [0, 26, 30, 22, 26, 22, 0], "hand_l": [0, 22, 28, 12, 14, 12, 0],
        "arm_r": [0, -20, -26, 34, 52, 42, 0], "fore_r": [0, -18, -22, 26, 40, 30, 0], "hand_r": [0, -12, -16, 14, 22, 14, 0],
        "thigh_l": [0, -26, -32, 18, 30, 22, 0], "shin_l": [0, 60, 72, 34, 20, 18, 0], "thigh_r": [0, -34, -42, -6, 8, 6, 0], "shin_r": [0, 66, 78, 34, 22, 18, 0],
        "tail": [0, -14, -20, 22, 30, 16, 0]})),
    # Cri : grande inspiration, puis tout le corps pousse vers l'avant.
    "Attack3": dict(length=1.15, face={"eye_closed": [(.1, .24)], "eye_hurt": [(.24, .78)], "mouth_yawn": [(.22, .8)]}, pose=table(
        [0, .16, .22, .29, .38, .48, .58, .75, 1.15], ["out", "io", "in", "io", "io", "io", "io", "io"], {
        "hips.x": [0, -24, -26, 30, 26, 32, 27, 28, 0], "hips.y": [0, -22, -24, 10, 6, 10, 6, 6, 0], "spine": [0, -9, -10, 11, 9, 11, 9, 9, 0], "chest": [0, -10, -12, 11, 9, 12, 9, 9, 0],
        "chest.s": [0, .05, .055, -.01, 0, -.01, 0, 0, 0], "neck": [0, -4, -5, 6, 5, 6, 5, 4, 0], "head": [0, -12, -14, 4, -1, 4, -1, 0, 0],
        "arm_r": [0, 18, 20, -46, -43, -47, -43, -42, 0], "fore_r": [0, 14, 16, -62, -58, -63, -58, -58, 0], "hand_r": [0, 10, 12, -30, -27, -31, -27, -26, 0],
        "arm_l": [0, 8, 10, -6, -5, -7, -5, -5, 0], "thigh_l": [0, -10, -12, 26, 22, 26, 22, 20, 0], "shin_l": [0, 22, 24, 18, 20, 18, 20, 18, 0], "thigh_r": [0, -18, -20, 14, 11, 14, 11, 10, 0], "shin_r": [0, 32, 34, 16, 18, 16, 18, 16, 0],
        "tail": [0, 14, 16, -24, -16, -24, -16, -12, 0]})),

    # Incantation calme, paume levée.
    "Cast": dict(length=1.1, face={"eye_half": [(.06, .14), (.72, .8)], "eye_closed": [(.14, .72)]}, orb=[(0, 0), (.12, 0), (.34, 1), (.6, .9), (.78, 0)], pose=table(
        [0, .14, .34, .62, 1.1], ["io", "out", "io", "io"], {
        "hips.y": [0, 16, -34, -40, 0], "hips.x": [0, -8, 8, 9, 0], "hips": [0, 2, -4, -4, 0], "spine": [0, 5, -5, -5, 0], "chest": [0, 5, -6, -7, 0], "chest.s": [0, -.01, .03, .03, 0], "head": [0, 7, -6, -9, 0],
        "arm_r": [0, 26, -34, -38, 0], "fore_r": [0, 22, 12, 10, 0], "hand_r": [0, 14, 8, 12, 0], "arm_l": [0, 4, -6, -7, 0], "fore_l": [0, 3, -6, -7, 0],
        "thigh_l": [0, -8, 10, 12, 0], "shin_l": [0, 18, 16, 20, 0], "thigh_r": [0, -16, -10, -8, 0], "shin_r": [0, 26, 34, 36, 0], "foot_l": [0, 0, 18, 20, 0], "foot_r": [0, 0, 16, 18, 0], "tail": [0, -10, 20, 22, 0]})),
    # Grand geste : elle se ramasse puis s'ouvre, bras au ciel.
    "Cast2": dict(length=1.2, face={"eye_closed": [(.08, .26)], "mouth_open": [(.26, .8)]}, orb=[(0, 0), (.16, .25), (.32, 1.15), (.6, 1), (.8, 0)], pose=table(
        [0, .17, .3, .42, .7, 1.2], ["out", "in", "out", "io", "io"], {
        "hips.y": [0, 44, -58, -80, -74, 0], "hips.x": [0, -14, 6, 12, 12, 0], "hips": [0, 7, -5, -8, -7, 0], "spine": [0, 11, -6, -10, -9, 0], "chest": [0, 12, -7, -11, -10, 0], "head": [0, 14, -6, -14, -12, 0],
        "arm_r": [0, 40, -62, -82, -78, 0], "fore_r": [0, 44, 40, 50, 46, 0], "hand_r": [0, 24, 6, 14, 10, 0], "arm_l": [0, 10, -20, -28, -26, 0], "fore_l": [0, 8, -12, -18, -16, 0], "hand_l": [0, 4, -8, -12, -10, 0],
        "thigh_l": [0, -40, 8, 20, 16, 0], "shin_l": [0, 64, 26, 16, 20, 0], "thigh_r": [0, -50, -14, -6, -10, 0], "shin_r": [0, 74, 44, 36, 40, 0], "foot_l": [0, 10, 24, 26, 24, 0], "foot_r": [0, 10, 22, 24, 22, 0],
        "sk_l": [0, -6, 8, 12, 9, 0], "sk_r": [0, 6, -8, -11, -8, 0], "tail": [0, -24, 22, 32, 26, 0]})),
    # Sort majeur : elle s'élève, se replie sur l'orbe, puis la libère.
    "LastWord": dict(length=1.6, face={"eye_closed": [(.06, .4)], "eye_half": [(.4, .46), (1.25, 1.34)], "mouth_open": [(.42, 1.1)]}, orb=[(0, 0), (.1, .3), (.36, 1.5), (.46, 1.9), (.8, 1.5), (1.05, 0)], pose=table(
        [0, .2, .36, .46, .58, 1.0, 1.6], ["out", "io", "in", "out", "io", "io"], {
        "hips.y": [0, -30, -46, -118, -134, -124, 0], "hips.x": [0, -10, -12, 16, 22, 20, 0], "hips": [0, 12, 14, -6, -10, -8, 0], "spine": [0, 13, 15, -8, -12, -10, 0], "chest": [0, 13, 15, -8, -12, -10, 0], "head": [0, 14, 17, -8, -14, -12, 0],
        "arm_r": [0, 26, 30, -66, -80, -76, 0], "fore_r": [0, -30, -34, 26, 34, 30, 0], "hand_r": [0, -16, -20, 10, 18, 14, 0], "arm_l": [0, 6, 8, -30, -40, -36, 0], "fore_l": [0, 4, 6, -14, -22, -18, 0], "hand_l": [0, 0, 0, -12, -18, -14, 0],
        "thigh_l": [0, -56, -64, 14, 26, 20, 0], "shin_l": [0, 84, 94, 26, 12, 18, 0], "thigh_r": [0, -66, -74, -12, -2, -8, 0], "shin_r": [0, 92, 102, 46, 34, 40, 0], "foot_l": [0, 10, 12, 28, 30, 26, 0], "foot_r": [0, 10, 12, 26, 28, 24, 0],
        "sk_l": [0, -10, -12, 12, 18, 12, 0], "sk_r": [0, -14, -16, -8, -12, -8, 0], "sk_r2": [0, 12, 14, 0, 0, 0, 0], "tail": [0, -26, -30, 30, 40, 30, 0]})),
    # Elle se blottit derrière son livre.
    "Guard": dict(length=1.0, face={"eye_closed": [(.12, .62)], "mouth_grit": [(.1, .66)]}, pose=table(
        [0, .1, .2, .28, .62, 1.0], ["out", "in", "out", "io", "io"], {
        "hips.x": [0, 12, -30, -22, -24, 0], "hips.y": [0, -14, 34, 26, 28, 0], "hips": [0, -3, 9, 7, 7, 0], "spine": [0, -4, 12, 9, 10, 0], "chest": [0, -4, 13, 10, 11, 0], "head": [0, -5, 15, 11, 13, 0],
        "arm_l": [0, 8, -50, -42, -44, 0], "fore_l": [0, 8, -26, -20, -22, 0], "hand_l": [0, 0, 46, 38, 40, 0], "arm_r": [0, -20, 14, 8, 10, 0], "fore_r": [0, -20, -50, -44, -46, 0], "hand_r": [0, 0, -36, -30, -32, 0],
        "thigh_l": [0, 8, -50, -44, -46, 0], "shin_l": [0, 10, 84, 76, 78, 0], "thigh_r": [0, 4, -62, -56, -58, 0], "shin_r": [0, 14, 94, 86, 88, 0], "sk_r": [0, 0, -14, -10, -11, 0], "sk_m": [0, 0, -10, -8, -8, 0], "tail": [0, 14, -26, -20, -22, 0]})),
    # Lancer par en dessous : l'orbe part de la paume.
    "Fling": dict(length=.95, face={"mouth_open": [(.2, .5)]}, orb=[(0, 0), (.1, .7), (.2, 1), (.25, 0)], pose=table(
        [0, .12, .18, .24, .32, .5, .95], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -30, -34, 44, 62, 56, 0], "hips.y": [0, 18, 22, -14, -24, -18, 0], "hips": [0, -5, -6, 5, 7, 6, 0], "spine": [0, -4, -5, 5, 7, 5, 0], "chest": [0, -7, -9, 7, 9, 7, 0], "head": [0, 9, 11, -9, -13, -10, 0],
        "arm_r": [0, 58, 70, -30, -66, -56, 0], "fore_r": [0, 56, 62, 26, 4, 6, 0], "hand_r": [0, 24, 30, -6, -22, -12, 0], "arm_l": [0, -6, -8, 8, 10, 7, 0],
        "thigh_l": [0, -14, -16, 22, 34, 28, 0], "shin_l": [0, 26, 30, 28, 16, 16, 0], "thigh_r": [0, -24, -28, -6, 4, 2, 0], "shin_r": [0, 38, 42, 30, 20, 20, 0], "foot_l": [0, 6, 8, 22, 26, 18, 0], "tail": [0, 14, 18, -20, -28, -14, 0]})),
    # Lancer par-dessus l'épaule.
    "Throw": dict(length=1.0, face={"eye_half": [(.04, .2)], "mouth_open": [(.21, .52)]}, orb=[(0, 0), (.08, .6), (.2, .85), (.25, 0)], pose=table(
        [0, .13, .19, .25, .33, .52, 1.0], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -36, -42, 50, 72, 64, 0], "hips.y": [0, -20, -24, 6, 12, 6, 0], "hips": [0, -9, -10, 9, 12, 9, 0], "spine": [0, -8, -10, 9, 13, 10, 0], "chest": [0, -10, -12, 10, 14, 10, 0], "head": [0, 14, 17, -15, -22, -16, 0],
        "arm_r": [0, -92, -108, -62, -8, 0, 0], "fore_r": [0, 6, -4, 34, 40, 28, 0], "hand_r": [0, -30, -36, 12, 34, 22, 0], "arm_l": [0, -12, -14, 10, 14, 10, 0],
        "thigh_l": [0, -22, -26, 26, 36, 28, 0], "shin_l": [0, 34, 38, 30, 20, 18, 0], "thigh_r": [0, -34, -38, 0, 12, 8, 0], "shin_r": [0, 46, 50, 26, 14, 14, 0], "tail": [0, 18, 22, -20, -30, -14, 0]})),
    # Elle désigne sa cible.
    "Point": dict(length=.95, face={"eye_half": [(.1, .62)]}, pose=table(
        [0, .11, .18, .25, .55, .95], ["out", "in", "out", "io", "io"], {
        "hips.x": [0, -16, 22, 28, 26, 0], "hips.y": [0, 10, -8, -10, -8, 0], "spine": [0, -4, 4, 5, 5, 0], "chest": [0, -5, 5, 6, 6, 0], "head": [0, 5, -4, -6, -4, 0],
        "arm_r": [0, 24, -50, -60, -56, 0], "fore_r": [0, -46, 26, 40, 36, 0], "hand_r": [0, -20, 14, 20, 17, 0], "arm_l": [0, 4, -4, -5, -4, 0],
        "thigh_l": [0, -8, 14, 18, 15, 0], "shin_l": [0, 16, 18, 16, 16, 0], "thigh_r": [0, -14, -4, 0, -2, 0], "shin_r": [0, 24, 22, 20, 21, 0], "tail": [0, 10, -14, -18, -12, 0]})),
    # Le livre s'ouvre d'un grand geste et libère ses pages.
    "Page": dict(length=1.05, face={"eye_half": [(.05, .2)], "mouth_open": [(.24, .56)]}, pose=table(
        [0, .14, .2, .27, .36, .56, 1.05], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -24, -28, 30, 40, 36, 0], "hips.y": [0, 12, 14, -16, -26, -20, 0], "hips": [0, -5, -6, 5, 6, 5, 0], "spine": [0, -6, -8, 6, 8, 6, 0], "chest": [0, -9, -11, 7, 10, 8, 0], "head": [0, 11, 14, -8, -12, -9, 0],
        "arm_l": [0, 24, 30, -50, -72, -64, 0], "fore_l": [0, 14, 18, 2, 8, 6, 0], "hand_l": [0, 20, 26, 10, 26, 20, 0], "arm_r": [0, 16, 20, -10, -24, -18, 0], "fore_r": [0, 14, 18, -4, -14, -10, 0], "hand_r": [0, 0, 0, 0, -10, -6, 0],
        "thigh_l": [0, -12, -14, 18, 26, 22, 0], "shin_l": [0, 24, 28, 24, 16, 16, 0], "thigh_r": [0, -20, -24, -4, 4, 2, 0], "shin_r": [0, 34, 38, 28, 20, 20, 0], "tail": [0, 14, 18, -18, -26, -14, 0]})),
    # Portée par un ballon : un bras en l'air, les jambes qui suivent.
    "Balloon": dict(length=1.3, face={"eye_happy": [(.2, .95)], "mouth_open": [(.2, .95)]}, pose=table(
        [0, .16, .34, .6, .86, 1.3], ["out", "out", "io", "io", "io"], {
        "hips.y": [0, 34, -88, -112, -92, 0], "hips.x": [0, -4, 4, 14, 2, 0], "hips": [0, 4, -4, 5, -3, 0], "spine": [0, 5, -5, -3, -4, 0], "chest": [0, 6, -5, -4, -4, 0], "head": [0, 8, -10, -6, -9, 0],
        "arm_r": [0, 26, -86, -94, -88, 0], "fore_r": [0, 20, 44, 52, 46, 0], "hand_r": [0, 14, -4, -12, -4, 0], "arm_l": [0, 4, -8, -6, -8, 0],
        "thigh_l": [0, -26, 14, -10, 10, 0], "shin_l": [0, 46, 14, 40, 20, 0], "thigh_r": [0, -34, -12, 10, -8, 0], "shin_r": [0, 54, 42, 16, 36, 0], "foot_l": [0, 6, 26, 20, 22, 0], "foot_r": [0, 6, 22, 26, 20, 0], "tail": [0, -16, 28, 16, 24, 0]})),
    # Un coussin passe sous elle ; elle s'y laisse tomber et s'endort, puis le quitte d'un petit bond.
    "Nap": dict(draped=True, length=2.3, face={"mouth_yawn": [(.08, .34)], "eye_closed": [(.1, 1.72)], "eye_half": [(0.04, .1), (1.72, 1.84)], "mouth_sleep": [(.34, 1.72)]}, prop=("cushion", [(0, 0), (.1, 0), (.28, 1), (1.78, 1), (1.98, 0)]), pose=table(
        [0, .2, .44, .56, 1.1, 1.6, 1.82, 2.3], ["out", "in", "out", "io", "io", "io", "io"], {
        "hips.y": [0, -46, 242, 222, 228, 222, 100, 0], "hips.x": [0, -4, 0, 0, 0, 0, 4, 0], "hips": [0, -5, -4, -4, -4, -4, 0, 0], "spine": [0, -7, 7, 5, 8, 6, -4, 0], "chest": [0, -9, 9, 7, 10, 8, -5, 0], "chest.s": [0, .04, 0, .0, .025, 0, .02, 0],
        "neck": [0, -3, 5, 3, 6, 4, -2, 0], "head": [0, -14, 16, 10, 19, 15, -8, 0], "arm_r": [0, -64, 30, 24, 26, 26, -10, 0], "fore_r": [0, -50, 34, 30, 34, 32, -6, 0], "hand_r": [0, -16, 14, 12, 14, 12, 0, 0], "arm_l": [0, -10, 6, 4, 6, 5, -4, 0],
        "seat.y": [110, 50, -14, -36, -32, -38, 20, 120]}
        | {k: [0, v * .1, v, v * .96, v, v * .98, v * .4, 0] for k, v in SIT.items() if k not in ("hips.y", "hips", "seat.y")})),

    # Elle se ramasse et bondit : la chimère prend sa place juste après.
    "Beast": dict(length=.6, face={"eye_closed": [(0.03, .5)], "mouth_grit": [(.03, .5)]}, orb=[(0, 0), (.2, 1.4), (.45, 0)], pose=table(
        [0, .12, .22, .6], ["out", "in", "io"], {
        "hips.x": [0, -44, 70, 0], "hips.y": [0, 40, -20, 0], "hips": [0, 10, 14, 0], "spine": [0, 14, 12, 0], "chest": [0, 14, 10, 0], "head": [0, 6, -16, 0],
        "arm_r": [0, 40, -30, 0], "fore_r": [0, -30, 16, 0], "arm_l": [0, 8, -14, 0], "thigh_l": [0, -60, 30, 0], "shin_l": [0, 92, 30, 0], "thigh_r": [0, -70, 16, 0], "shin_r": [0, 100, 24, 0], "tail": [0, -24, 26, 0]})),
    # Retour d'une course : elle retombe de haut, amortit et se redresse.
    "BeastEnd": dict(length=1.0, face={"eye_closed": [(0, .3)], "eye_half": [(.3, .42)], "mouth_open": [(.3, .7)]}, pose=table(
        [0, .16, .3, .52, 1.0], ["in", "out", "io", "io"], {
        "hips.y": [-300, 10, 62, -22, 0], "hips.x": [-30, 0, 6, 2, 0], "hips": [-10, 4, 6, -2, 0], "spine": [-6, 6, 11, -4, 0], "chest": [-6, 6, 12, -5, 0], "head": [4, 4, 12, -7, 0],
        "arm_r": [-76, -64, 18, -16, 0], "fore_r": [44, 36, 16, -10, 0], "hand_r": [-10, -20, 12, -8, 0], "arm_l": [-20, -16, 6, -4, 0], "thigh_l": [20, -10, -48, 8, 0], "shin_l": [34, 30, 78, 14, 0], "thigh_r": [-26, -24, -58, -4, 0], "shin_r": [60, 44, 88, 20, 0],
        "sk_l": [10, 12, -4, 2, 0], "sk_r": [-10, -12, 4, -2, 0], "tail": [30, 26, -20, 12, 0]})),
    "RamEnd": dict(length=.9, face={"eye_happy": [(.1, .6)], "mouth_open": [(.1, .6)]}, pose=table(
        [0, .14, .26, .46, .9], ["io", "out", "io", "io"], {
        "hips.y": [-150, -20, 48, -18, 0], "hips.x": [0, 4, 4, 0, 0], "hips": [-4, 2, 5, -2, 0], "spine": [2, 4, 9, -3, 0], "chest": [2, 4, 10, -4, 0], "head": [0, 0, 9, -6, 0], "arm_r": [-40, -50, 14, -12, 0], "fore_r": [-10, -26, 12, -8, 0],
        "thigh_l": [-60, -20, -40, 6, 0], "shin_l": [70, 40, 66, 14, 0], "thigh_r": [-70, -34, -50, -4, 0], "shin_r": [80, 54, 76, 20, 0], "sk_r": [-34, -14, 2, 0, 0], "sk_m": [-28, -8, 0, 0, 0], "tail": [20, 22, -16, 10, 0]})),
    # Tenue dans la bulle au début du combat ; la bulle éclate, elle s'étire et ouvre les yeux.
    "Start": dict(length=2.0, face={"eye_closed": [(0, 1.12)], "eye_half": [(1.12, 1.26)], "mouth_sleep": [(0, .72)], "mouth_yawn": [(.86, 1.18)], "mouth_open": [(1.4, 1.75)]}, bubble=[(0, 0), (.62, .06), (.95, 1)], pose=table(
        [0, .32, .6, .72, .98, 1.3, 2.0], ["io", "io", "out", "out", "io", "io"], {
        "hips.y": [40, 26, 34, 60, -52, -40, 0], "hips.x": [-10, -4, -8, 0, 4, 4, 0], "hips": [12, 9, 12, 8, -5, -4, 0], "spine": [15, 13, 15, 10, -8, -5, 0], "chest": [16, 14, 16, 10, -9, -6, 0], "chest.s": [0, .02, 0, 0, .05, .02, 0], "neck": [6, 6, 6, 4, -4, -2, 0], "head": [18, 14, 18, 12, -14, -8, 0],
        "arm_r": [30, 28, 30, 20, -92, -70, 0], "fore_r": [6, 2, 6, 10, 54, 40, 0], "hand_r": [16, 14, 16, 10, -10, -4, 0], "arm_l": [6, 6, 6, 4, -26, -18, 0], "fore_l": [4, 4, 4, 2, -14, -10, 0],
        "thigh_l": [-70, -66, -70, -54, 20, 10, 0], "shin_l": [104, 98, 104, 84, 10, 16, 0], "thigh_r": [-80, -76, -80, -62, -8, -6, 0], "shin_r": [112, 106, 112, 92, 34, 28, 0], "foot_l": [10, 10, 10, 10, 26, 16, 0],
        "sk_l": [-12, -10, -12, -6, 12, 6, 0], "sk_r": [-24, -22, -24, -14, -10, -4, 0], "sk_r2": [26, 24, 26, 12, 0, 0, 0], "sk_m": [-18, -16, -18, -10, 0, 0, 0], "sk_m2": [18, 16, 18, 8, 0, 0, 0], "tail": [-30, -26, -30, -20, 30, 16, 0], "tail2": [-10, -8, -10, -6, 6, 0, 0]})),

    "Hit": dict(length=.7, face={"eye_hurt": [(.0, .42)], "eye_half": [(.42, .54)], "mouth_yawn": [(.0, .16)], "mouth_grit": [(.16, .5)]}, pose=table(
        [0, .07, .16, .32, .7], ["out", "io", "io", "io"], {
        "hips.x": [0, -60, -74, -52, 0], "hips.y": [0, -14, 8, 18, 0], "hips": [0, -13, -8, 3, 0], "spine": [0, -12, 2, 5, 0], "chest": [0, -14, 6, 7, 0], "head": [0, -20, 13, 8, 0],
        "arm_r": [0, -44, -30, 6, 0], "fore_r": [0, -34, -34, -4, 0], "hand_r": [0, 20, -16, 4, 0], "arm_l": [0, -20, -4, 3, 0], "fore_l": [0, -12, -6, 0, 0],
        "thigh_l": [0, -44, -36, -10, 0], "shin_l": [0, 22, 40, 22, 0], "thigh_r": [0, -56, -46, -14, 0], "shin_r": [0, 26, 46, 26, 0], "sk_r": [0, -14, -10, 0, 0], "sk_m": [0, -12, -8, 0, 0], "tail": [0, 28, -14, -8, 0]})),
    # Touchée, elle lâche son livre, lutte pour rester en l'air et tombe à genoux ; en basculant, elle se dissout en poussière
    # de rêve avant de toucher le sol. Il ne reste que son bonnet et son livre.
    "Dead": dict(draped=True, length=3.8, hold=True, drop=dict(at=.06, angle=-90, over=-20, half=51),
        dissolve=[(0, 0), (1.55, 0), (2.2, 1.02)], dust=[(0, 0), (1.55, 1), (2.2, 0)],
        face={"eye_hurt": [(0, .5)], "eye_half": [(.5, 1.0), (1.18, 1.5)], "eye_closed": [(1.0, 1.18), (1.5, 99)], "mouth_yawn": [(0, .2)], "mouth_grit": [(.2, 1.2)], "mouth_sleep": [(1.2, 99)]},
        pose=table([0, .09, .3, .62, .98, 1.12, 1.5, 2.05, 2.5, 2.85, 3.05, 3.8], ["out", "io", "io", "in", "out", "io", "in", "out", "io", "io", "io"], dead_pose())),
    "Victory": dict(length=1.5, next="VictoryIdle", face={"eye_closed": [(.06, .2)], "eye_happy": [(.26, 99)], "mouth_open": [(.26, 99)]}, pose=table(
        [0, .18, .4, .62, .9, 1.5], ["out", "out", "io", "io", "io"], {
        "hips.y": [0, 46, -128, -110, -30, -40], "hips": [0, 6, -6, 6, -2, 0], "spine": [0, 8, -8, -4, -4, -4], "chest": [0, 9, -8, -4, -5, -4], "head": [0, 10, -12, -2, -9, -6],
        "arm_r": [0, 30, -96, -88, -86, -84], "fore_r": [0, 30, 52, 36, 58, 42], "hand_r": [0, 14, -4, -20, 16, -6], "arm_l": [0, 6, -26, -20, -12, -12], "fore_l": [0, 4, -16, -12, -8, -8],
        "thigh_l": [0, -40, 22, -14, 6, 4], "shin_l": [0, 66, 20, 56, 20, 22], "thigh_r": [0, -50, -30, 14, -16, -14], "shin_r": [0, 76, 78, 24, 42, 40], "foot_l": [0, 6, 26, 20, 16, 16], "foot_r": [0, 6, 24, 26, 16, 16],
        "sk_l": [0, -4, 14, 4, 2, 0], "sk_r": [0, 4, -14, -4, -2, 0], "tail": [0, -20, 34, 10, 20, 12]})),
    "VictoryIdle": dict(length=2, loop=True, face={"eye_happy": [(0, 99)], "mouth_open": [(0, 99)]}, pose={
        "hips.y": wave(2, 1, 14, .25, -26), "spine": [(0, -4, "io")], "chest": wave(2, 1, 1.5, .1, -4), "head": wave(2, 1, 4, 0, -6), "hips": wave(2, 1, 2),
        "arm_r": wave(2, 2, 5, 0, -84), "fore_r": wave(2, 2, 13, 0, 42), "hand_r": wave(2, 2, 16, .1, 3), "arm_l": [(0, -12, "io")], "fore_l": [(0, -8, "io")],
        "thigh_l": wave(2, 1, 9, 0, 4), "shin_l": wave(2, 1, 14, .1, 22), "thigh_r": wave(2, 1, 9, .5, -14), "shin_r": wave(2, 1, 14, .6, 40), "foot_l": [(0, 16, "io")], "foot_r": [(0, 16, "io")], "tail": wave(2, 1, 12, 0, 12)}),
    # Marchand et feu de camp.
    "Sit": dict(draped=True, length=8, loop=True, face=BLINK(1.4, 4.2, 6.9), prop=("cushion", [(0, 1)]), pose=sit(False)),
    "Sleep": dict(draped=True, length=6, loop=True, face={"eye_closed": [(0, 99)], "mouth_sleep": [(0, 99)]}, prop=("cushion", [(0, 1)]), pose=sleep()),
}
# Relevée : la poussière de rêve la reforme à genoux, le bonnet remonte sur sa tête, le livre revient flotter jusqu'à sa main, et elle se remet en l'air.
_dead = ANIMS["Dead"]["pose"]
ANIMS["Revive"] = dict(draped=True, length=1.55, fetch=dict(span=(.1, .7)), dissolve=[(0, 1.05), (.55, 0)], dust=[(0, 1), (.35, 0)], face={"eye_closed": [(0, .4)], "eye_half": [(.4, .66)], "mouth_grit": [(.3, .75)], "mouth_open": [(.85, 1.25)]},
    pose=table([0, .45, .85, 1.15, 1.55], ["out", "out", "io", "io"], {n: [k[-1][1], k[6][1], {"hips.y": -50, "spine": -6, "chest": -6, "head": -10, "arm_r": -40}.get(n, k[6][1] * .08), k[0][1], k[0][1]] for n, k in _dead.items()}))
ANIMS["MoonEnd"] = ANIMS["BeastEnd"] | {}
# Montures : assise sur le bélier (image du jeu) ou sur son croissant de lune.
ANIMS["Ride"] = dict(draped=True, length=.5, loop=True, face={"eye_happy": [(0, 99)], "mouth_open": [(0, 99)]}, pose={k: [(0, v, "io")] for k, v in SIT.items()} | {
    "hips.y": wave(.5, 1, 9, 0, 0), "spine": [(0, 8, "io")], "chest": wave(.5, 1, 2, .2, 8), "head": wave(.5, 1, 3, .4, -10), "arm_r": wave(.5, 1, 4, 0, -66), "fore_r": [(0, 40, "io")]})
ANIMS["MoonRide"] = dict(draped=True, length=2, loop=True, face={"eye_happy": [(0, 99)]}, prop=("crescent", [(0, 1)]), pose={k: [(0, v, "io")] for k, v in SIT.items()} | {
    "hips.y": wave(2, 1, 6, 0, 150), "seat.y": wave(2, 1, 6, 0, -55), "seat": wave(2, 1, 3, .1, -6), "spine": [(0, -8, "io")], "chest": [(0, -6, "io")], "head": wave(2, 1, 3, .3, -2), "arm_r": wave(2, 1, 4, 0, -30), "fore_r": [(0, 6, "io")]})


# ---------------------------------------------------------------- calcul
def sample(keys, times):
    out, j = np.empty(len(times)), 0
    for i, t in enumerate(times):
        while j + 1 < len(keys) and keys[j + 1][0] <= t + 1e-9:
            j += 1
        if j == len(keys) - 1 or t < keys[0][0]:
            out[i] = keys[j][1]
        else:
            (t0, v0, _), (t1, v1, e) = keys[j], keys[j + 1]
            out[i] = v0 + (v1 - v0) * ease(e, (t - t0) / (t1 - t0))
    return out


def local_rest(b):
    parent, x, y = BONES[b]
    return np.array([0., 0.]) if parent is None else np.array([x - BONES[parent][1], y - BONES[parent][2]], float)


def rot(v, a):
    c, s = np.cos(a), np.sin(a)
    return np.stack([v[..., 0] * c - v[..., 1] * s, v[..., 0] * s + v[..., 1] * c], -1)


def tip(b):
    p = TIPS.get(b) or next((v[1:] for v in BONES.values() if v[0] == b), None)
    return np.array([p[0] - BONES[b][1], p[1] - BONES[b][2]], float)


def spring(b, target, parent, acc):
    """Ressort amorti qui suit « target », entraîné par l'accélération de l'articulation. Butée souple."""
    k, c, _, drive, limit = CHAINS[b]
    ux, uy = tip(b)
    size, limit, dt = max(math.hypot(ux, uy), 45) ** 2, math.radians(limit), 1 / SIM
    a, w, out = float(target[0]), 0., []
    for goal, g, (ax, ay) in zip(target.tolist(), parent.tolist(), acc.tolist()):
        s, co = math.sin(a + g), math.cos(a + g)
        torque = -((ux * co - uy * s) * ay - (ux * s + uy * co) * ax) / size
        w += (k * (goal - a) - c * w + drive * min(300., max(-300., torque))) * dt
        a += w * dt
        if abs(a - goal) > limit:
            a, w = goal + math.copysign(limit, a - goal), w * .5
        out.append(a)
    return np.array(out)


def drop(spec, pos, ang):
    """Le livre glisse de la main à « at » : il garde l'élan de la main, tombe, rebondit, glisse un peu et reste à plat au sol."""
    pos, ang = pos.copy(), ang.copy()
    i0 = round(spec["at"] * SIM)
    p, v = pos[i0].copy(), (pos[i0 + 1] - pos[i0 - 1]) * SIM / 2 + spec.get("toss", (0, 0))
    a0, target, floor, dt = ang[i0], math.radians(spec["angle"]), -spec["half"], 1 / SIM
    landed, path = None, []
    for i in range(i0, len(pos)):
        v[1] += 6500 * dt
        if landed:
            v[0] *= math.exp(-2.5 * dt)
        p = p + v * dt
        if p[1] >= floor and v[1] > 0:
            p[1], v = floor, np.array([v[0] * .45, -v[1] * .3 if abs(v[1]) > 260 else 0.])
            landed = landed or i
        path.append(p.copy())
    pos[i0:] = path
    land = landed or len(pos) - 1
    u = np.clip((np.arange(len(pos)) - i0) / max(land - i0, 1), 0, 1)
    spin = a0 + (target + math.radians(spec.get("over", 0)) - a0) * u
    settle = np.clip((np.arange(len(pos)) - land) / (.25 * SIM), 0, 1)
    ang[i0:] = (spin + (target - spin) * settle * settle * (3 - 2 * settle))[i0:]
    return pos, ang


def fetch(spec, pos, ang):
    """Le livre resté au sol (fin de « Dead ») remonte en flottant jusqu'à la main entre span[0] et span[1]."""
    if "start" not in spec:
        dead = bake(ANIMS["Dead"])
        spec["start"] = dead["gpos"]["book"][-1], dead["glob"]["book"][-1]
    (p0, a0), (t0, t1) = spec["start"], spec["span"]
    u = np.clip((np.arange(len(pos)) / SIM - t0) / (t1 - t0), 0, 1)
    u = (u * u * (3 - 2 * u))[:, None]
    lift = np.stack([np.zeros(len(pos)), -90 * np.sin(np.pi * u[:, 0])], -1)
    return p0 + (pos - p0) * u + lift, a0 + (ang - a0) * u[:, 0]


def bake(anim):
    """Angles et positions locales de chaque os, à FPS images par seconde."""
    length, loop, pose = anim["length"], anim.get("loop", False), anim["pose"]
    cycles = max(3, math.ceil(5 / length)) if loop else 1
    n = round(length * SIM)
    base = np.arange(n if loop else n + 1) / SIM
    unknown = {k.split(".")[0] for k in pose} - set(BONES) - {"lie"}
    assert not unknown, unknown
    key = lambda name: np.tile(sample(pose[name], base) if name in pose else np.zeros(len(base)), cycles)
    count = len(base) * cycles
    time = np.arange(count) / SIM
    period = length / max(1, round(length / 2)) if loop else 2
    kernel = np.exp(-.5 * (np.arange(-12, 13) / 5) ** 2)
    kernel /= kernel.sum()
    ang, off, glob, gpos = {}, {}, {}, {}
    # Sous la jupe longue, la cuisse a peu de jeu ; au-delà, c'est la jupe qui suit le genou.
    legs = {b: key(b) for b in ("thigh_l", "thigh_r")}
    push = {}
    if not anim.get("draped"):
        legs = {b: np.where(v < 0, -26 * np.tanh(-v / 34), 15 * np.tanh(v / 24)) for b, v in legs.items()}
        ahead, behind = -np.minimum(*legs.values()).clip(max=0), np.maximum(*legs.values()).clip(min=0)
        push = {"sk_r": -.75 * ahead, "sk_r2": .45 * ahead, "sk_m": -.4 * ahead + .2 * behind, "sk_l": .7 * behind - .15 * ahead, "sk_l2": .3 * behind}
    for b, (parent, _, _) in BONES.items():
        off[b] = np.tile(local_rest(b), (count, 1)) + np.stack([key(b + ".x"), key(b + ".y")], -1)
        ang[b] = np.radians(legs.get(b, key(b)) + push.get(b, 0) + BASE.get(b, 0))
        up = glob[parent] if parent else np.zeros(count)
        gpos[b] = off[b] if parent is None else gpos[parent] + rot(off[b], up)
        if b in CHAINS:
            pad = np.concatenate([gpos[b][-13:], gpos[b], gpos[b][:13]]) if loop else np.pad(gpos[b], ((13, 13), (0, 0)), "edge")
            soft = np.stack([np.convolve(pad[:, i], kernel, "same") for i in (0, 1)], -1)
            acc = (np.gradient(np.gradient(soft, axis=0), axis=0) * SIM ** 2)[13:-13]
            amp, phase = WIND.get(b, (0, 0))
            calm = np.clip(1.4 - time / 1.8, .25, 1) if anim.get("hold") else 1
            blow = np.radians(amp) * calm * np.sin(2 * math.pi * time / period - phase)
            # La gravité ramène la chaîne vers sa pose de repos quand le corps penche.
            # Couchée au sol (« lie » à 1), jupe et bonnet quittent la simulation : ils prennent leur pose, posés sur elle, au lieu de
            # pendre ou de rebondir à travers le sol.
            if b.startswith("sk_") or b.rstrip("23456") == "cap" or b == "pom":
                lie = key("lie")
                ang[b] = spring(b, ang[b] + blow - CHAINS[b][2] * up * (1 - lie), up, acc) * (1 - lie) + ang[b] * lie
            else:
                ang[b] = spring(b, ang[b] + blow - CHAINS[b][2] * up, up, acc)
        glob[b] = ang[b] + up
        if b == "book" and ("drop" in anim or "fetch" in anim):
            gpos[b], glob[b] = (drop if "drop" in anim else fetch)(anim.get("drop") or anim["fetch"], gpos[b], glob[b])
            off[b], ang[b] = rot(gpos[b] - gpos[parent], -glob[parent]), glob[b] - glob[parent]
    step = SIM // FPS
    pick = slice(count - len(base), count)
    frames = np.append(np.arange(0, len(base), step), 0 if loop else len(base) - 1)
    times = np.append(np.arange(0, len(base), step) / SIM, length)
    if not loop and frames[-1] == frames[-2]:
        frames, times = frames[:-1], times[:-1]
    cut = lambda x: x[pick][frames]
    return {"times": times, "ang": {b: cut(v) for b, v in ang.items()}, "off": {b: cut(v) for b, v in off.items()}, "breath": cut(key("chest.s")),
            "gpos": {b: v[pick] for b, v in gpos.items()}, "glob": {b: v[pick] for b, v in glob.items()}}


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
def path_of(b):
    parent = BONES[b][0]
    return b if parent is None else path_of(parent) + "/" + b


def weights(layer, points, bones):
    rows = []
    for b, radius in bones.items():
        a, z = (np.array(p, float) for p in MESH_SEGMENTS.get((layer, b)) or SEGMENTS.get(b) or (BONES[b][1:], tip(b) + BONES[b][1:]))
        ab = z - a
        t = np.clip(((points - a) @ ab) / max(ab @ ab, 1e-6), 0, 1)
        d = np.hypot(*(points - a - t[:, None] * ab).T)
        # Étoffe de la jupe : fondu large entre les colonnes, pour que les pompons gardent leur forme.
        w = 1 / (np.maximum(d - radius * .5, 0) + 30) ** 3 if layer == "skirt" else 1 / (np.maximum(d - radius, 0) + 3) ** 3
        if b.startswith("hair") or b in ("drape", "drape_r"):       # la racine reste solidaire, la pointe est libre
            w *= np.clip(((points - a) @ ab) / (ab @ ab), 0, 1) ** 1.5
        rows.append(w)
    w = np.array(rows)
    names = list(bones)
    if layer == "head":                                          # visage et revers rigides
        core = ((points[:, 0] > 452) & (points[:, 0] < 520) & (points[:, 1] < 236)) | (points[:, 1] < 165)
        w[1:, core] = 0
    if layer == "cap":                                           # le pompon ne se déforme pas
        w[:-1, points[:, 1] > 676] = 0
    if len(names) > 4:
        np.put_along_axis(w, np.argsort(w, 0)[:-4], 0, 0)
    return w / w.sum(0)


def vectors(points):
    return "PackedVector2Array(" + ", ".join(f"{x:.5g}, {y:.5g}" for x, y in points) + ")"


def skin(bones, w):
    return "[" + ", ".join(f'"{path_of(b)}", PackedFloat32Array({", ".join(f"{v:.3g}" for v in w[i])})' for i, b in enumerate(bones)) + "]"


def mesh(layer, step, bones):
    l, t, width, height = LAYERS[layer]
    if layer in PROPS:                                           # accessoires dessinés autour de l'assise
        l, t = l + BONES["seat"][1], t + BONES["seat"][2]
    alpha = np.asarray(Image.open(IMAGES / f"rig_{layer}.png"))[..., 3]
    nx, ny = math.ceil(width / step), math.ceil(height / step)
    index, points, polygons = {}, [], []

    def vertex(i, j):
        if (i, j) not in index:
            index[i, j] = len(points)
            points.append((min(i * step, width), min(j * step, height)))
        return index[i, j]
    texel = lambda v: int(v * TEXEL)
    for j in range(ny):
        for i in range(nx):
            if alpha[texel(j * step):texel((j + 1) * step) + 2, texel(i * step):texel((i + 1) * step) + 2].any():
                a, b, c, d = vertex(i, j), vertex(i + 1, j), vertex(i + 1, j + 1), vertex(i, j + 1)
                polygons += [(a, b, c), (a, c, d)]
    p = np.array(points, float)
    uv = p * (alpha.shape[1] / width, alpha.shape[0] / height)
    state = "visible = false\n" if layer in FACES else "self_modulate = Color(1, 1, 1, 0)\n" if layer in PROPS else ""
    return (f'[node name="{layer}" type="Polygon2D" parent="."]\n{state}texture = ExtResource("{layer}")\nskeleton = NodePath("../Skeleton")\n'
            f"polygon = {vectors(p + (l - ORIGIN[0], t - ORIGIN[1]))}\nuv = {vectors(uv)}\n"
            f'polygons = [{", ".join("PackedInt32Array(%d, %d, %d)" % q for q in polygons)}]\nbones = {skin(bones, weights(layer, p + (l, t), bones))}\n')


SHADERS = {
    # Traînée du revers : la tête avance le long de l'arc, puis tout s'efface.
    "slash": """shader_type canvas_item;
uniform float head = 0.0;
varying vec2 band;
void vertex() { band = COLOR.rg; }
void fragment() {
	float along = smoothstep(head - 0.8, head, band.x) * step(band.x, head);
	float edge = pow(1.0 - band.y, 1.4) * smoothstep(0.0, 0.06, band.y);
	float a = along * edge * (1.0 - smoothstep(1.1, 1.75, head));
	COLOR = vec4(mix(vec3(0.42, 0.30, 0.95), vec3(0.95, 0.93, 1.0), smoothstep(0.25, 0.8, along * edge)), a);
}
""",
    # Orbe de rêve au creux de la main : noyau clair, anneau tournant, halo.
    "orb": """shader_type canvas_item;
uniform float power = 0.0;
varying vec2 at;
void vertex() { at = COLOR.rg * 2.0 - 1.0; }
void fragment() {
	float size = 0.36 * power + 0.0001;
	float r = length(at) / size;
	float angle = atan(at.y, at.x);
	float swirl = 0.5 + 0.5 * sin(angle * 3.0 + r * 5.0 - TIME * 9.0);
	float ball = 1.0 - smoothstep(0.92, 1.0, r);
	float rim = smoothstep(0.55, 0.95, r) * ball;
	float halo = pow(clamp(1.0 - (r - 0.9) / 1.1, 0.0, 1.0), 2.2) * (1.0 - ball) * 0.55;
	vec3 inside = mix(vec3(0.98, 0.80, 0.98), vec3(0.78, 0.45, 0.92), swirl * smoothstep(0.1, 0.9, r));
	inside = mix(inside, vec3(1.0), 1.0 - smoothstep(0.0, 0.28, length(at / size + vec2(0.32, 0.38))));
	vec3 color = mix(vec3(0.66, 0.46, 1.0), mix(inside, vec3(0.42, 0.20, 0.72), rim * 0.65), ball);
	COLOR = vec4(color, max(ball * 0.95, halo) * smoothstep(0.02, 0.2, power) * (1.0 - smoothstep(0.97, 1.0, length(at))));
}
""",
    # Bulle de rêve : pellicule irisée, qui se rompt en anneau et gouttes quand « open » passe à 1.
    "bubble": """shader_type canvas_item;
uniform float open = 1.0;
varying vec2 at;
void vertex() { at = COLOR.rg * 2.0 - 1.0; }
void fragment() {
	float wobble = 0.012 * sin(atan(at.y, at.x) * 3.0 + TIME * 3.0);
	float r = length(at) + wobble;
	float burst = smoothstep(0.06, 1.0, open);
	float radius = 0.74 + 0.24 * burst;
	float film = 1.0 - smoothstep(radius - 0.012, radius, r);
	float rim = pow(clamp(r / radius, 0.0, 1.0), 6.0) * film;
	vec3 iris = 0.5 + 0.5 * cos(vec3(0.0, 1.6, 3.4) + r * 5.0 + at.x * 2.5 - at.y * 2.0 + TIME * 0.7);
	vec3 color = mix(vec3(0.93, 0.62, 0.95), iris * 0.45 + vec3(0.55, 0.45, 0.6), 0.45);
	float shine = 1.0 - smoothstep(0.05, 0.13, length((at - vec2(-0.32, -0.42)) * mat2(vec2(0.8, 0.6), vec2(-1.1, 1.5))));
	float a = (0.24 + rim * 0.7) * film + shine * 0.8 * film;
	float cells = sin(atan(at.y, at.x) * 14.0) * 0.5 + 0.5;
	float ring = smoothstep(radius - 0.16 * (1.0 - burst), radius - 0.01, r) * film * step(burst * 0.95, cells);
	a = mix(a, ring, step(0.001, burst));
	COLOR = vec4(mix(color, vec3(1.0), shine * 0.8 + burst * 0.4), a * (1.0 - smoothstep(0.35, 1.0, burst)) * (1.0 - step(0.999, open)));
}
""",
}


# Mort : le corps se dissout en poussière de rêve, des pieds vers le bonnet ; bonnet, bordure et livre restent au sol.
SOLID = ("cap", "brim", "book")
FADING = [m[0] for m in MESHES if m[0] not in SOLID and m[0] not in PROPS]
SHADERS["dissolve"] = """shader_type canvas_item;
uniform float fade = 0.0;
uniform float top = 0.0;
uniform float span = 1.0;
void fragment() {
	if (fade > 0.0) {
		float height = clamp(-(top + UV.y * span) / 1065.0, 0.0, 1.0);
		float noise = fract(sin(dot(floor(FRAGCOORD.xy / 2.0), vec2(127.1, 311.7))) * 43758.5453);
		float k = 0.7 * height + 0.3 * noise;
		if (k < fade) {
			discard;
		}
		COLOR.rgb = mix(COLOR.rgb, vec3(1.0, 0.78, 0.95), 1.0 - smoothstep(fade, fade + 0.07, k));
	}
}
"""
# Poussière : émise au front de la dissolution, qui monte le long de ces os (du plus bas au plus haut au repos).
DUST_BONES = sorted(["foot_l", "foot_r", "sk_l3", "sk_m3", "sk_r3", "sk_l2", "sk_m2", "sk_r2", "sk_l", "sk_m", "sk_r", "tail", "hips", "spine",
                     "cape", "arm_l", "arm_r", "fore_l", "fore_r", "chest", "neck", "head"], key=lambda b: -BONES[b][2])
DUST = f"""[sub_resource type="Gradient" id="dust_fade"]
offsets = PackedFloat32Array(0, 0.12, 0.6, 1)
colors = PackedColorArray(1, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1, 0.8, 1, 1, 1, 0)

[sub_resource type="Gradient" id="dust_tint"]
interpolation_mode = 1
offsets = PackedFloat32Array(0, 0.2, 0.4, 0.6, 0.8)
colors = PackedColorArray(1, 0.78, 0.94, 1, 1, 1, 1, 1, 0.88, 0.76, 1, 1, 1, 0.62, 0.88, 1, 1, 0.95, 0.72, 1)

[sub_resource type="CanvasItemMaterial" id="dust_glow"]
blend_mode = 1

[sub_resource type="Curve" id="dust_size"]
_data = [Vector2(0, 1), 0.0, 0.0, 0, 0, Vector2(1, 0.35), 0.0, 0.0, 0, 0]
point_count = 2
"""


def dissolve_at(spec, t):
    keys = spec.get("dissolve", [(0, 0)])
    return np.interp(t, [k for k, _ in keys], [v for _, v in keys])


def dust(spec):
    """Allumage de l'émetteur et position du front de dissolution, pour une animation qui en a une."""
    if "dissolve" not in spec:
        return [(0, False)], []
    baked, times = spec["baked"], spec["baked"]["times"]
    level = dissolve_at(spec, times)
    on = (level > .02) & (level < .98)
    if not on.any():
        return [(0, False)], []
    first, last = times[on][0], times[on][-1]
    rest = [-(BONES[b][2] - ORIGIN[1]) / 1065 for b in DUST_BONES]
    keys = []
    for t, f in zip(times, level):
        if first - .05 <= t <= last + .05:
            i = min(round(t * SIM), len(baked["gpos"]["root"]) - 1)
            at = np.clip((f - .15) / .7, rest[0], rest[-1])
            keys.append((t, [np.interp(at, rest, [baked["gpos"][b][i][c] for b in DUST_BONES]) for c in (0, 1)]))
    return [(0, False), (first, True), (last, False)], keys


def glow(name, bone, center, radius):
    """Carré portant un shader, fixé à un os ; COLOR.rg donne la position dans le carré."""
    x, y = center[0] - ORIGIN[0], center[1] - ORIGIN[1]
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    return (f'[node name="{name}" type="Polygon2D" parent="."]\nmaterial = SubResource("{name}")\nskeleton = NodePath("../Skeleton")\n'
            f"polygon = {vectors([(x + a * radius, y + b * radius) for a, b in corners])}\npolygons = [PackedInt32Array(0, 1, 2, 3)]\n"
            f"vertex_colors = PackedColorArray(0, 0, 0, 1, 1, 0, 0, 1, 1, 1, 0, 1, 0, 1, 0, 1)\nbones = {skin([bone], np.ones((1, 4)))}\n")


def slash(name, baked, span):
    """Traînée le long du trajet réel des doigts : arc lisse, dévoilé par le shader."""
    idx = np.arange(round(span[0] * SIM), round(span[1] * SIM) + 1)
    at = lambda p: baked["gpos"]["hand_r"][idx] + rot(np.array(p, float) - BONES["hand_r"][1:], baked["glob"]["hand_r"][idx])
    outer, inner = at((760, 318)), at((600, 372))
    length = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(outer, axis=0).T))])
    n = 64
    k = np.linspace(0, 1, n)

    def smooth(line):
        x = np.linspace(0, length[-1], n)
        line = np.stack([np.interp(x, length, line[:, i]) for i in (0, 1)], -1)
        g = np.exp(-.5 * (np.arange(-9, 10) / 3.5) ** 2)
        ends = np.concatenate([2 * line[:1] - line[9:0:-1], line, 2 * line[-1:] - line[-2:-11:-1]])
        return np.stack([np.convolve(ends[:, i], g / g.sum(), "valid") for i in (0, 1)], -1)
    outer, inner = smooth(outer), smooth(inner)
    inner = outer + (inner - outer) * (np.sin(np.pi * np.clip(k * .62 + .06, 0, 1)) * .95)[:, None]
    colors = ", ".join([f"{x:.3f}, 0, 0, 1" for x in k] + [f"{x:.3f}, 1, 0, 1" for x in k])
    quads = ", ".join(f"PackedInt32Array({i}, {i + 1}, {n + i + 1}), PackedInt32Array({i}, {n + i + 1}, {n + i})" for i in range(n - 1))
    ticks = np.linspace(span[0], span[1], 9)
    head = np.interp(ticks, idx / SIM, length / length[-1])
    return (f'[node name="slash_{name}" type="Polygon2D" parent="."]\nmaterial = SubResource("slash_{name}")\n'
            f"polygon = {vectors(np.concatenate([outer, inner]))}\npolygons = [{quads}]\nvertex_colors = PackedColorArray({colors})\n"), list(zip(ticks, head))


def track(i, path, times, values, discrete=False):
    return (f'tracks/{i}/type = "value"\ntracks/{i}/imported = false\ntracks/{i}/enabled = true\ntracks/{i}/path = NodePath("{path}")\n'
            f"tracks/{i}/interp = 1\ntracks/{i}/loop_wrap = true\ntracks/{i}/keys = {{\n"
            f'"times": PackedFloat32Array({", ".join(f"{t:.4g}" for t in times)}),\n"transitions": PackedFloat32Array({", ".join("1" for _ in times)}),\n'
            f'"update": {int(discrete)},\n"values": [{", ".join(values)}]\n}}\n')


def animation(name, spec, moving, slashes):
    baked = spec["baked"]
    times = baked["times"]
    out = [f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = {spec["length"]}\n' + ("loop_mode = 1\n" if spec.get("loop") else "")]
    add = lambda path, t, v, d=False: out.append(track(len(out) - 1, path, t, v, d))
    for b in BONES:
        node = "Skeleton/" + path_of(b)
        t, v = thin(times, np.unwrap(baked["ang"][b])[:, None], .002)
        add(node + ":rotation", t, [f"{x[0]:.4f}" for x in v])
        if b in moving:
            t, v = thin(times, baked["off"][b], .2)
            add(node + ":position", t, [f"Vector2({x:.2f}, {y:.2f})" for x, y in v])
    t, v = thin(times, 1 + baked["breath"][:, None], .0008)      # respiration : la poitrine se gonfle, la taille du corps ne change pas
    add(f"Skeleton/{path_of('chest')}:scale", t, [f"Vector2({1 + (y[0] - 1) * .6:.4f}, {y[0]:.4f})" for y in v])
    for face in FACES:                                           # toutes les variantes, pour ne jamais garder une expression
        events = {0.: False}
        for a, b in spec["face"].get(face, []):
            events[a] = True
            if b < spec["length"]:
                events[b] = False
        events = sorted(events.items())
        add(f"{face}:visible", [t for t, _ in events], [str(v).lower() for _, v in events], True)
    for prop in PROPS:
        keys = spec["prop"][1] if "prop" in spec and spec["prop"][0] == prop else [(0, 0)]
        add(f"{prop}:self_modulate", [t for t, _ in keys], [f"Color(1, 1, 1, {a})" for _, a in keys])
    for layer in FADING:
        keys = spec.get("dissolve", [(0, 0)])
        add(f"{layer}:material:shader_parameter/fade", [t for t, _ in keys], [f"{float(v)}" for _, v in keys])
    emit, front = dust(spec)
    add("dust:emitting", [t for t, _ in emit], [str(v).lower() for _, v in emit], True)
    if front:
        add("dust:position", [t for t, _ in front], [f"Vector2({x:.1f}, {y:.1f})" for _, (x, y) in front])
    for node, param, keys in (("orb", "power", spec.get("orb", [(0, 0)])), ("bubble", "open", spec.get("bubble", [(0, 1)]))):
        add(f"{node}:material:shader_parameter/{param}", [t for t, _ in keys], [f"{float(v)}" for _, v in keys])
    for s, reveal in slashes.items():
        keys = [(0, 0.)] + (reveal + [(reveal[-1][0] + .22, 1.75)] if s == name else [])
        add(f"slash_{s}:material:shader_parameter/head", [t for t, _ in keys], [f"{v:.3f}" for _, v in keys])
    return "".join(out)


def rig():
    for spec in ANIMS.values():
        spec["baked"] = bake(spec)
    arcs = {n: slash(n, s["baked"], s["slash"]) for n, s in ANIMS.items() if "slash" in s}
    slashes = {n: reveal for n, (_, reveal) in arcs.items()}
    out = [f'[ext_resource type="Texture2D" path="{RES}/images/character/rig_{n}.png" id="{n}"]' for n, *_ in MESHES]
    out += [f'[ext_resource type="Texture2D" path="{RES}/images/vfx/dot_g.png" id="dust"]']
    out += [""] + [animation(n, s, {"hips", "seat", "thigh_l", "thigh_r", "book", "brim_l1", "brim_r1"}, slashes) for n, s in ANIMS.items()]
    out += [f'[sub_resource type="Shader" id="shader_{n}"]\ncode = "{code}"\n' for n, code in SHADERS.items()]
    for node, shader, param, value in [*((f"slash_{n}", "slash", "head", "0.0") for n in arcs), ("orb", "orb", "power", "0.0"), ("bubble", "bubble", "open", "1.0")]:
        out.append(f'[sub_resource type="ShaderMaterial" id="{node}"]\nresource_local_to_scene = true\nshader = SubResource("shader_{shader}")\nshader_parameter/{param} = {value}\n')
    for n in FADING:
        l, t, width, height = LAYERS[n]
        out.append(f'[sub_resource type="ShaderMaterial" id="fade_{n}"]\nresource_local_to_scene = true\nshader = SubResource("shader_dissolve")\n'
                   f"shader_parameter/fade = 0.0\nshader_parameter/top = {t - ORIGIN[1]}.0\nshader_parameter/span = {height}.0\n")
    out.append(DUST)
    out.append('[sub_resource type="AnimationLibrary" id="library"]\n_data = {\n' + ",\n".join(f'&"{n}": SubResource("{n}")' for n in ANIMS) + "\n}\n")
    out.append('[node name="DoremyRig" type="Node2D"]\n\n[node name="Skeleton" type="Skeleton2D" parent="."]\n')
    for b, (parent, _, _) in BONES.items():
        x, y = local_rest(b)
        where = "Skeleton" + ("/" + path_of(parent) if parent else "")
        out.append(f'[node name="{b}" type="Bone2D" parent="{where}"]\nposition = Vector2({x:g}, {y:g})\nrest = Transform2D(1, 0, 0, 1, {x:g}, {y:g})\n'
                   "auto_calculate_length_and_angle = false\nlength = 16.0\n")
    for m in MESHES:
        text = mesh(*m)
        if m[0] in FADING:
            head, rest = text.split("\n", 1)
            text = f'{head}\nmaterial = SubResource("fade_{m[0]}")\n{rest}'
        out.append(text)
        if m[0] == "back_arm":                                   # l'orbe reste du côté de la main, derrière le corps
            out.append(glow("orb", "hand_r", (718, 262), 190))
    out += [glow("bubble", "root", (450, 530), 790)]
    out.append('[node name="dust" type="CPUParticles2D" parent="."]\nmaterial = SubResource("dust_glow")\nemitting = false\namount = 160\nlifetime = 1.1\nrandomness = 0.4\n'
               'local_coords = false\ntexture = ExtResource("dust")\nemission_shape = 3\nemission_rect_extents = Vector2(130, 60)\n'
               'direction = Vector2(0, -1)\nspread = 40.0\ngravity = Vector2(0, -120)\ninitial_velocity_min = 80.0\ninitial_velocity_max = 260.0\n'
               'angular_velocity_min = -90.0\nangular_velocity_max = 90.0\nscale_amount_min = 0.15\nscale_amount_max = 0.5\n'
               'scale_amount_curve = SubResource("dust_size")\ncolor_ramp = SubResource("dust_fade")\ncolor_initial_ramp = SubResource("dust_tint")\n')
    out += [text for text, _ in arcs.values()]
    back = [n for n, s in ANIMS.items() if not s.get("loop") and not s.get("hold")]
    blends = [f'&"{n}", &"Idle", 0.2' for n in back if "next" not in ANIMS[n]] + ['&"Victory", &"VictoryIdle", 0.15']
    blends += [f'&"Idle", &"{n}", 0.05' for n in back + ["Dead"] if n != "Start" and not n.endswith("End")]
    out.append('[node name="AnimationPlayer" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("library")\n}\nautoplay = "Idle"\n'
               + "".join(f'next/{n} = &"{ANIMS[n].get("next", "Idle")}"\n' for n in back) + f'blend_times = [{", ".join(blends)}]\n')
    return "[gd_scene format=3]\n\n" + "\n".join(out)


def scene(root, body):
    return f'[gd_scene format=3]\n\n[ext_resource type="PackedScene" path="{RES}/scenes/doremy_rig.tscn" id="rig"]\n\n[node name="{root}" type="Node2D"]\n\n{body}'


def instance(parent, scale, x=0, y=0, autoplay=None):
    text = (f'[node name="Visuals" parent="{parent}" instance=ExtResource("rig")]\nunique_name_in_owner = true\n'
            f"position = Vector2({x}, {y})\nscale = Vector2({scale:.4g}, {scale:.4g})\n\n")
    return text + (f'[node name="AnimationPlayer" parent="{"" if parent == "." else parent + "/"}Visuals"]\nautoplay = "{autoplay}"\n\n' if autoplay else "")


def control(name, parent, l, t, r, b, extra="mouse_filter = 2\n"):
    return (f'[node name="{name}" type="Control" parent="{parent}"]\nunique_name_in_owner = true\nlayout_mode = 3\nanchors_preset = 0\n'
            f"offset_left = {l}.0\noffset_top = {t}.0\noffset_right = {r}.0\noffset_bottom = {b}.0\n{extra}\n")


def marker(name, x, y):
    return f'[node name="{name}" type="Marker2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2({x}, {y})\n\n'


def main():
    files = {
        "doremy_rig": rig(),
        "doremy_visuals": scene("Doremy", instance(".", SCALE) + control("Bounds", ".", -115, -335, 115, 0)
                                + marker("CenterPos", 0, -165) + marker("IntentPos", 0, -385) + marker("TalkPos", 45, -265)),
        "doremy_merchant": scene("DoremyMerchant", instance(".", SCALE, autoplay="Sit")),
        "doremy_rest_site": scene("DoremyRestSite", '[node name="ControlRoot" type="Control" parent="."]\nlayout_mode = 3\nanchors_preset = 0\nmouse_filter = 2\n\n'
                                  + instance("ControlRoot", SCALE * 1.15, 0, 90, "Sleep") + control("Hitbox", "ControlRoot", -110, -190, 130, 95, "")),
    }
    for name, text in files.items():
        (SCENES / f"{name}.tscn").write_text(text.rstrip() + "\n")
    print(f"{len(BONES)} os, {len(MESHES)} maillages, {len(ANIMS)} animations, {len(files['doremy_rig']) // 1024} Ko")


if __name__ == "__main__":
    main()
