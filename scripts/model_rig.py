#!/usr/bin/env python3
"""Squelette animé de Momiji : maillages pondérés, cinématique inverse des jambes et physique précalculée.

Lit les calques de model_layers.py, écrit mod/Momiji/scenes/momiji_*.tscn. Unités : pixels de l'image, degrés, secondes.
    uv run --with numpy --with pillow scripts/model_rig.py

Une animation = des poses clés sur les os principaux (POSES). Les jambes suivent les pieds par cinématique inverse ;
queue, oreilles, pompons, jupe, ruban et manches (CHAINS) sont simulés comme des ressorts, puis tout est échantillonné.
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
LAYERS = json.loads((ROOT / "mod/art/momiji_rig.json").read_text())["layers"]
IMAGES, SCENES, RES = ROOT / "mod/Momiji/images/character", ROOT / "mod/Momiji/scenes", "res://Momiji"
SCALE, ORIGIN, FPS, SIM = 0.42, (267, 797), 30, 240

# Os : parent, articulation dans l'image. Les parents viennent avant les enfants.
BONES = {
    "root": (None, 267, 797), "hips": ("root", 277, 325), "spine": ("hips", 280, 300), "chest": ("spine", 283, 245),
    "neck": ("chest", 280, 185), "head": ("neck", 280, 165),
    "ear_l": ("head", 232, 62), "ear_r": ("head", 338, 52),
    "hair_l": ("head", 215, 95), "hair_l2": ("hair_l", 180, 135), "hair_f": ("head", 290, 120), "hair_r": ("head", 330, 120),
    "pom_l": ("head", 222, 98), "pom_l2": ("pom_l", 206, 138), "pom_l3": ("pom_l2", 197, 185),
    "pom_r": ("head", 353, 106), "pom_r2": ("pom_r", 361, 146), "pom_r3": ("pom_r2", 364, 192),
    "arm_l": ("chest", 226, 205), "fore_l": ("arm_l", 210, 250), "cloth_l": ("fore_l", 180, 320), "hand_l": ("fore_l", 138, 384), "tassel_l": ("fore_l", 178, 262),
    "arm_r": ("chest", 325, 205), "fore_r": ("arm_r", 343, 250), "cloth_r": ("fore_r", 372, 320), "hand_r": ("fore_r", 408, 322), "tassel_r": ("fore_r", 366, 262),
    "bow": ("hips", 312, 318), "bow2": ("bow", 312, 360),
    "thigh_l": ("hips", 205, 440), "shin_l": ("thigh_l", 172, 606), "foot_l": ("shin_l", 148, 738),
    "thigh_r": ("hips", 330, 440), "shin_r": ("thigh_r", 340, 606), "foot_r": ("shin_r", 362, 738),
    "skirt_l": ("hips", 235, 350), "skirt_l2": ("skirt_l", 175, 470), "skirt_m": ("hips", 275, 350), "skirt_m2": ("skirt_m", 270, 470),
    "skirt_r": ("hips", 320, 350), "skirt_r2": ("skirt_r", 375, 470),
    "tail": ("hips", 205, 385), "tail2": ("tail", 140, 372), "tail3": ("tail2", 92, 325), "tail4": ("tail3", 88, 262), "tail5": ("tail4", 108, 208),
}
# Extrémité de chaque chaîne pendante (sens de la gravité et du vent) : le centre de l'os suivant, ou ce point.
TIPS = {"ear_l": (222, 5), "ear_r": (344, 14), "hair_l2": (160, 165), "hair_f": (300, 165), "hair_r": (335, 175), "pom_l3": (194, 214), "pom_r3": (367, 217),
        "cloth_l": (150, 400), "cloth_r": (390, 425), "tassel_l": (160, 298), "tassel_r": (378, 285), "bow2": (312, 408),
        "skirt_l2": (120, 575), "skirt_m2": (268, 590), "skirt_r2": (420, 565), "tail5": (86, 166), "hand_l": (445, 480), "head": (285, 40)}
# Physique : raideur, amortissement, part de gravité, sensibilité au mouvement, limite en degrés.
CHAINS = {
    "ear_l": (420, 20, 0, .10, 16), "ear_r": (420, 20, 0, .10, 16),
    "hair_l": (260, 18, .15, .20, 12), "hair_l2": (170, 13, .3, .30, 18), "hair_f": (420, 24, .1, .10, 5), "hair_r": (260, 18, .2, .20, 9),
    "pom_l": (150, 11, .7, .4, 16), "pom_l2": (90, 7, .5, .45, 24), "pom_l3": (65, 5, .4, .5, 38),
    "pom_r": (95, 7, .9, .6, 38), "pom_r2": (75, 6, .5, .5, 36), "pom_r3": (65, 5, .4, .5, 40),
    "cloth_l": (110, 11, .55, .5, 28), "cloth_r": (110, 11, .55, .5, 24), "tassel_l": (90, 7, .8, .5, 40), "tassel_r": (90, 7, .8, .5, 35),
    "bow": (130, 10, .6, .5, 18), "bow2": (90, 7, .4, .6, 28),
    "skirt_l": (150, 13, .5, .45, 13), "skirt_l2": (100, 9, .35, .6, 18), "skirt_m": (160, 13, .5, .4, 10), "skirt_m2": (105, 9, .35, .55, 15),
    "skirt_r": (150, 13, .5, .45, 13), "skirt_r2": (100, 9, .35, .6, 18),
    "tail": (90, 11, 0, .25, 22), "tail2": (75, 9, 0, .3, 20), "tail3": (65, 8, 0, .35, 22), "tail4": (55, 7, 0, .4, 24), "tail5": (48, 6, 0, .4, 26),
}
# Souffle permanent : amplitude en degrés, retard le long de la chaîne. Un cycle vaut 2 s.
WIND = {"hair_l": (2.03, .3), "hair_l2": (4.05, .9), "hair_f": (1.08, .4), "hair_r": (2.16, .7), "pom_l": (2.7, .2), "pom_l2": (4.05, .7), "pom_l3": (6.75, 1.3), "pom_r": (3.24, .5), "pom_r2": (4.59, 1),
        "pom_r3": (6.75, 1.6), "cloth_l": (4.18, .8), "cloth_r": (3.8, 1.1), "tassel_l": (4.05, 1), "tassel_r": (4.05, 1.4), "bow": (2.85, .4), "bow2": (7.6, 1.2), "skirt_l": (1.9, .2),
        "skirt_l2": (4.94, .9), "skirt_m": (1.52, .6), "skirt_m2": (3.8, 1.3), "skirt_r": (1.9, .9), "skirt_r2": (4.94, 1.7), "tail": (3, 0), "tail2": (4, .6), "tail3": (5, 1.2), "tail4": (6, 1.8), "tail5": (8, 2.4)}

# Maillages, de l'arrière vers l'avant : calque, pas de la grille, os influents avec leur épaisseur (zone rigide).
MESHES = [
    ("tail", 16, {"tail": 10, "tail2": 12, "tail3": 14, "tail4": 12, "tail5": 6}),
    ("back_arm", 12, {"arm_r": 6, "fore_r": 10, "cloth_r": 10, "tassel_r": 6, "hand_r": 0}),
    ("legs", 14, {"thigh_l": 8, "shin_l": 14, "foot_l": 20, "thigh_r": 8, "shin_r": 14, "foot_r": 20}),
    ("body", 14, {"hips": 26, "spine": 30, "chest": 34, "neck": 8, "arm_l": 14, "arm_r": 9, "bow": 8, "bow2": 8,
                  "skirt_l": 14, "skirt_l2": 20, "skirt_m": 14, "skirt_m2": 20, "skirt_r": 14, "skirt_r2": 20}),
    ("head", 10, {"head": 46, "ear_l": 9, "ear_r": 8, "hair_l": 12, "hair_l2": 12, "hair_f": 0, "hair_r": 8, "pom_l": 3, "pom_l2": 13, "pom_l3": 10, "pom_r": 3, "pom_r2": 13, "pom_r3": 10}),
    *((n, 60, {"head": 0}) for n in ("eye_glare", "eye_half", "eye_closed", "eye_hurt", "mouth_open", "mouth_grit")),
    ("arm", 12, {"fore_l": 14, "cloth_l": 16, "tassel_l": 7}),
    ("sword", 60, {"hand_l": 0}),
]
SEGMENTS = {"head": ((285, 60), (300, 140)), "hips": ((245, 318), (315, 318)), "spine": ((255, 295), (310, 295)), "chest": ((262, 215), (300, 245)),
            "neck": ((280, 160), (280, 180)), "hair_f": ((290, 110), (300, 150)), "tassel_l": ((178, 262), (160, 292)),
            "foot_l": ((140, 760), (170, 785)), "foot_r": ((360, 760), (400, 780)), "shin_l": ((170, 625), (150, 725)), "shin_r": ((344, 625), (358, 725)),
            "thigh_l": ((176, 540), (174, 590)), "thigh_r": ((338, 540), (339, 590))}
FACES = [m[0] for m in MESHES if m[0].startswith(("eye_", "mouth_"))]

# ---------------------------------------------------------------- poses clés
K = lambda *k: list(k)
def ease(name):
    return {"io": lambda u: u * u * (3 - 2 * u), "in": lambda u: u ** 3, "out": lambda u: 1 - (1 - u) ** 3,
            "back": lambda u: 1 + 2.4 * (u - 1) ** 3 + 1.4 * (u - 1) ** 2, "lin": lambda u: u,
            "bounce": lambda u: 1 - abs(math.cos(u * math.pi * 1.5)) * (1 - u) ** 1.5}[name]


def table(times, eases, rows):
    """Une colonne par temps clé ; « eases » donne le mouvement qui mène à chaque clé."""
    return {name: [(t, v, e) for t, v, e in zip(times, values, ["io"] + eases)] for name, values in rows.items()}


# Assise sur le rondin : cuisses vers l'avant, tibias à la verticale, jupe drapée sur les genoux, sabre en travers.
SIT = {"hips.x": 0, "fl.x": 196, "fr.x": 118, "fl.y": 0, "fr.y": 0, "skirt_l": -14, "skirt_l2": 8, "skirt_m": -34, "skirt_m2": 6, "skirt_r": -46, "skirt_r2": 22}


def rest_pose():
    rows = {k: [v] * 3 for k, v in SIT.items()}
    rows.update({"hips.y": [152, 154, 152], "spine": [2, 4, 2], "chest": [4, 6, 4], "chest.s": [0, .02, 0], "head": [9, 13, 9], "arm_l": [-14, -16, -14], "fore_l": [-28, -28, -28], "hand_l": [30, 31, 30],
                 "arm_r": [14, 16, 14], "fore_r": [10, 10, 10], "hand_r": [4, 4, 4], "ear_l": [-8, -12, -8], "ear_r": [8, 12, 8], "tail": [6, 12, 6]})
    return table([0, 2.5, 5], ["io", "io"], rows)


ANIMS = {
    "Idle": dict(length=6, loop=True, face={"eye_half": [(1.7, 1.75), (1.85, 1.9), (4.4, 4.44), (4.52, 4.56), (4.66, 4.7), (4.78, 4.83)], "eye_closed": [(1.75, 1.85), (4.44, 4.52), (4.7, 4.78)]}, pose={
        "hips.y": K((0, 0, "io"), (1.5, 5, "io"), (3, 0, "io"), (4.5, 5, "io"), (6, 0, "io")),
        "hips.x": K((0, 0, "io"), (3, 5, "io"), (6, 0, "io")),
        "spine": K((0, 0, "io"), (1.5, 1.6, "io"), (3, 0, "io"), (4.5, 1.6, "io"), (6, 0, "io")),
        "chest": K((0, 0, "io"), (1.6, -1.8, "io"), (3.1, 0, "io"), (4.6, -1.8, "io"), (6, 0, "io")),
        "chest.s": K((0, 0, "io"), (1.4, .022, "io"), (3, 0, "io"), (4.4, .022, "io"), (6, 0, "io")),
        "head": K((0, 0, "io"), (1.2, 1.5, "io"), (2.4, -1, "io"), (2.9, -4, "io"), (4.2, -4, "io"), (4.8, 2, "io"), (6, 0, "io")),
        "ear_l": K((0, 0, "io"), (2.5, 0, "io"), (2.58, -17, "out"), (2.7, 4, "io"), (2.8, -11, "out"), (3, 0, "io"), (5.2, 0, "io"), (5.28, -13, "out"), (5.5, 0, "io"), (6, 0, "io")),
        "ear_r": K((0, 0, "io"), (2.9, 0, "io"), (2.98, 14, "out"), (3.2, 0, "io"), (6, 0, "io")),
        "arm_l": K((0, 0, "io"), (1.7, 2.5, "io"), (3.2, 0, "io"), (4.7, 2.5, "io"), (6, 0, "io")),
        "fore_l": K((0, 0, "io"), (1.8, -4, "io"), (3.3, 0, "io"), (4.8, -4, "io"), (6, 0, "io")),
        "hand_l": K((0, 0, "io"), (2, 3, "io"), (3.4, -3, "io"), (4.9, 2, "io"), (6, 0, "io")),
        "arm_r": K((0, 0, "io"), (1.6, -2.5, "io"), (3.1, 0, "io"), (4.6, -2.5, "io"), (6, 0, "io")),
        "fore_r": K((0, 0, "io"), (1.7, -3, "io"), (3.2, 1, "io"), (4.7, -3, "io"), (6, 0, "io")),
        "tail": K((0, -4, "io"), (1.5, 9, "io"), (3, -4, "io"), (4.5, 9, "io"), (6, -4, "io"))}),
    # Sabre passé derrière la tête, grand pas, coup de haut en bas.
    "Attack": dict(length=1.05, face={"eye_glare": [(.05, .8)], "mouth_grit": [(.08, .33)], "mouth_open": [(.33, .72)]}, slash=(.31, .43), pose=table(
        [0, .20, .30, .37, .44, .66, 1.05], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -36, -42, 80, 98, 92, 0], "hips.y": [0, 26, 32, 34, 42, 38, 0], "hips": [0, -5, -6, 7, 9, 8, 0],
        "spine": [0, -7, -9, 9, 13, 11, 0], "chest": [0, -6, -8, 7, 10, 8, 0], "head": [0, 13, 16, -13, -19, -15, 0],
        "arm_l": [0, -84, -104, -78, -34, -26, 0], "fore_l": [0, -56, -62, -26, 4, 2, 0], "hand_l": [0, -26, -44, 10, 24, 18, 0],
        "arm_r": [0, -14, -18, 34, 44, 38, 0], "fore_r": [0, -16, -20, 22, 28, 24, 0], "hand_r": [0, -8, -10, 10, 14, 10, 0],
        "fr.x": [0, -6, 10, 118, 118, 118, 0], "fr.y": [0, 0, -34, 0, 0, 0, 0], "fr.r": [0, 0, -16, 0, 0, 0, 0],
        "fl.r": [0, 0, 0, 14, 18, 16, 0], "fl.y": [0, 0, 0, -8, -10, -9, 0], "ear_l": [0, -14, -18, -22, -14, -6, 0], "ear_r": [0, -8, -12, -20, -12, -6, 0], "tail": [-4, 24, 28, -18, -26, -12, -4]})),
    # Sabre bas en arrière, puis coup remontant.
    "Attack2": dict(length=.95, face={"eye_glare": [(.04, .75)], "mouth_open": [(.26, .6)]}, slash=(.25, .38), pose=table(
        [0, .16, .24, .32, .40, .58, .95], ["out", "io", "in", "out", "io", "io"], {
        "hips.x": [0, -18, -20, 66, 82, 78, 0], "hips.y": [0, 38, 46, 22, 16, 18, 0], "hips": [0, 7, 9, -3, -5, -4, 0],
        "spine": [0, 9, 11, -4, -8, -6, 0], "chest": [0, 8, 10, -5, -9, -7, 0], "head": [0, -16, -20, 6, 12, 9, 0],
        "arm_l": [0, 26, 34, -58, -88, -82, 0], "fore_l": [0, 16, 22, -26, -44, -40, 0], "hand_l": [0, 24, 30, 4, -16, -12, 0],
        "arm_r": [0, -22, -26, 26, 36, 30, 0], "fore_r": [0, -14, -18, 18, 26, 20, 0],
        "fr.x": [0, 0, 14, 92, 92, 92, 0], "fr.y": [0, 0, -28, 0, 0, 0, 0], "fl.r": [0, 0, 0, 12, 16, 12, 0], "fl.y": [0, 0, 0, -6, -9, -6, 0],
        "ear_l": [0, -12, -16, -20, -10, -4, 0], "ear_r": [0, -8, -12, -16, -8, -4, 0], "tail": [-4, -16, -22, 22, 28, 14, -4]})),
    # Bouclier projeté en avant, appuis bas, choc encaissé.
    "Cast": dict(length=1.0, face={"eye_glare": [(.06, .8)], "mouth_grit": [(.2, .7)]}, pose=table(
        [0, .16, .28, .36, .44, .68, 1.0], ["out", "in", "out", "io", "io", "io"], {
        "hips.x": [0, -20, 44, 34, 40, 38, 0], "hips.y": [0, 22, 46, 52, 48, 48, 0], "hips": [0, -4, 4, 2, 3, 3, 0],
        "spine": [0, -5, 9, 5, 7, 7, 0], "chest": [0, -5, 7, 3, 5, 5, 0], "head": [0, 6, -12, -6, -9, -9, 0],
        "arm_r": [0, 26, -34, -28, -31, -30, 0], "fore_r": [0, 34, -36, -28, -32, -31, 0], "hand_r": [0, 12, 34, 28, 31, 30, 0],
        "arm_l": [0, 12, 34, 30, 32, 31, 0], "fore_l": [0, 6, 20, 16, 18, 17, 0], "hand_l": [0, -6, -22, -18, -20, -20, 0],
        "fr.x": [0, 0, 56, 56, 56, 56, 0], "fr.y": [0, -20, 0, 0, 0, 0, 0], "fl.x": [0, 0, -14, -14, -14, -14, 0],
        "ear_l": [0, -10, -20, -14, -16, -12, 0], "ear_r": [0, -6, -16, -10, -12, -8, 0], "tail": [-4, -14, 20, 12, 16, 14, -4]})),
    # Hurlement : elle se ramasse, puis lève la tête, oreilles couchées et queue dressée.
    "Howl": dict(length=1.5, face={"eye_half": [(.12, .2), (1.18, 1.26)], "eye_closed": [(.2, 1.18)], "mouth_open": [(.42, 1.1)]}, pose=table(
        [0, .28, .48, .6, .8, 1.05, 1.5], ["io", "out", "io", "io", "io", "io"], {
        "hips.x": [0, 8, -10, -12, -11, -10, 0], "hips.y": [0, 48, 8, 12, 9, 10, 0], "spine": [0, 13, -9, -7, -9, -8, 0], "chest": [0, 11, -10, -8, -10, -8, 0],
        "chest.s": [0, .03, -.01, .0, -.01, 0, 0], "neck": [0, 6, -8, -7, -8, -7, 0], "head": [0, 14, -20, -17, -20, -17, 0],
        "arm_l": [0, -10, 34, 30, 33, 30, 0], "fore_l": [0, -22, 14, 12, 14, 12, 0], "hand_l": [0, 8, 22, 20, 22, 20, 0],
        "arm_r": [0, 18, -24, -20, -23, -20, 0], "fore_r": [0, 26, -14, -12, -14, -12, 0],
        "ear_l": [0, 6, -30, -26, -30, -26, 0], "ear_r": [0, -4, -28, -24, -28, -24, 0], "tail": [-4, -16, 26, 20, 27, 20, -4]})),
    "Hit": dict(length=.62, face={"eye_hurt": [(.02, .4)], "eye_half": [(.4, .5)], "mouth_grit": [(.02, .45)]}, pose=table(
        [0, .07, .16, .30, .62], ["out", "io", "io", "io"], {
        "hips.x": [0, -44, -50, -40, 0], "hips.y": [0, 20, 30, 24, 0], "hips": [0, -5, -2, 0, 0], "spine": [0, -12, 5, 6, 0], "chest": [0, -12, 8, 8, 0], "head": [0, -18, 16, 10, 0],
        "arm_l": [0, -26, -8, -4, 0], "fore_l": [0, -30, -24, -10, 0], "hand_l": [0, -10, 12, 6, 0], "arm_r": [0, -34, -6, 6, 0], "fore_r": [0, -26, -10, 6, 0],
        "fl.x": [0, -30, -34, -34, 0], "fl.y": [0, -10, 0, 0, 0], "ear_l": [0, -30, -34, -20, 0], "ear_r": [0, 18, 24, 12, 0], "tail": [-4, 20, -14, -10, -4]})),
    # Encaisse, titube, tombe à genoux, lutte un instant, puis s'affaisse, yeux clos.
    "Dead": dict(length=2.5, hold=True, face={"eye_hurt": [(.02, .62)], "eye_half": [(.62, 1.62)], "eye_closed": [(1.62, 99)], "mouth_open": [(.02, .3), (.84, 1.1)], "mouth_grit": [(.3, .84), (1.1, 1.62)]}, pose=table(
        [0, .10, .34, .62, .84, .96, 1.35, 1.8, 1.98, 2.5], ["out", "io", "io", "in", "out", "io", "in", "out", "io"], {
        "hips.x": [0, -48, -44, -26, 0, 4, 2, 10, 10, 10], "hips.y": [0, 22, 30, 70, 206, 193, 198, 205, 203, 203], "hips": [0, -6, -3, 0, 5, 2, 0, 5, 4, 4],
        "spine": [0, -13, 4, 10, 16, 9, 4, 19, 17, 18], "chest": [0, -13, 8, 12, 17, 9, 4, 20, 17, 18], "neck": [0, 0, 0, 4, 8, 4, 0, 12, 10, 11], "head": [0, -19, 12, 14, 24, 10, -4, 26, 21, 23],
        "arm_l": [0, -28, -6, -12, -30, -26, -34, -22, -26, -26], "fore_l": [0, -34, -22, -10, -18, -22, -24, -16, -14, -14], "hand_l": [0, -10, 12, 20, 22, 26, 34, 8, 2, 2],
        "arm_r": [0, -36, 0, -14, 10, 16, 8, 6, 2, 2], "fore_r": [0, -28, -6, 0, 14, 20, 16, 22, 26, 26], "hand_r": [0, -10, 0, 0, 10, 12, 8, 28, 34, 33],
        "fl.x": [0, -34, -36, -40, -62, -62, -62, -62, -62, -62], "fl.y": [0, -10, 0, 0, 6, 6, 6, 6, 6, 6], "fl.r": [0, 0, 0, 14, 72, 72, 72, 72, 72, 72],
        "fr.x": [0, 0, -20, -30, -120, -120, -120, -120, -120, -120], "fr.y": [0, 0, -10, 0, 4, 4, 4, 4, 4, 4], "fr.r": [0, 0, 0, 14, 74, 74, 74, 74, 74, 74],
        "skirt_l2": [0, 0, 0, 0, 10, 18, 15, 15, 15, 15], "skirt_r2": [0, 0, 0, 0, -8, -17, -14, -14, -14, -14],
        "ear_l": [0, -30, -26, -24, -34, -28, -22, -40, -44, -44], "ear_r": [0, 18, 16, 16, 28, 22, 16, 36, 40, 40], "tail": [-4, 22, -8, -6, 18, 6, -4, -24, -32, -32]})),
    "Rest": dict(length=5, loop=True, face={"eye_closed": [(0, 99)]}, pose=rest_pose()),
}
_d = ANIMS["Dead"]
ANIMS["Revive"] = dict(length=1.3, face={"eye_closed": [(0, .3)], "eye_half": [(.3, .55)], "eye_glare": [(.55, 1.1)], "mouth_grit": [(.4, .9)]},
    pose=table([0, .35, .75, 1.0, 1.3], ["io", "out", "io", "io"], {n: [k[-1][1], k[6][1] if n not in ("hips.y",) else 200, k[3][1] * .3 + (-2 if n in ("spine", "chest") else 0), k[0][1], k[0][1]] for n, k in _d["pose"].items()}))

# ---------------------------------------------------------------- calcul
def sample(keys, times):
    out = np.empty(len(times))
    for i, t in enumerate(times):
        j = max([n for n, k in enumerate(keys) if k[0] <= t + 1e-9], default=0)
        if j == len(keys) - 1:
            out[i] = keys[-1][1]
        else:
            (t0, v0, _), (t1, v1, e) = keys[j], keys[j + 1]
            out[i] = v0 + (v1 - v0) * ease(e)((t - t0) / (t1 - t0))
    return out


def local_rest(b):
    parent, x, y = BONES[b]
    if parent is None:
        return np.array([0., 0.])
    return np.array([x - BONES[parent][1], y - BONES[parent][2]], float)


def rot(v, a):
    c, s = np.cos(a), np.sin(a)
    return np.stack([v[..., 0] * c - v[..., 1] * s, v[..., 0] * s + v[..., 1] * c], -1)


def KNEELING(anim):
    """À genoux, la jupe repose au sol : elle ne suit plus les cuisses."""
    return ("fl.r",) if anim["pose"].get("hips.y", [(0, 0)])[-1][1] > 150 or anim["pose"].get("hips.y", [(0, 0)])[0][1] > 150 else ()


def tip(b):
    if b in TIPS:
        p = TIPS[b]
    else:
        child = next(c for c, v in BONES.items() if v[0] == b)
        p = BONES[child][1:]
    return np.array([p[0] - BONES[b][1], p[1] - BONES[b][2]], float)


def bake(anim):
    """Angles locaux et positions locales de chaque os, à FPS images par seconde."""
    length, loop, pose = anim["length"], anim.get("loop", False), anim["pose"]
    cycles = 3 if loop else 1
    n = round(length * SIM)
    base = np.arange(n if loop else n + 1) / SIM
    key = lambda name: np.tile(sample(pose[name], base), cycles) if name in pose else np.zeros(len(base) * cycles)
    count, dt = len(base) * cycles, 1 / SIM
    time = np.arange(count) * dt
    ang, off, glob, gpos = {}, {}, {}, {}
    kernel = np.exp(-.5 * (np.arange(-12, 13) / 5) ** 2)
    kernel /= kernel.sum()

    def place(b):
        parent = BONES[b][0]
        glob[b] = ang[b] + (glob[parent] if parent else 0)
        gpos[b] = off[b] if parent is None else gpos[parent] + rot(off[b], glob[parent])

    for b, (parent, _, _) in BONES.items():
        off[b] = np.tile(local_rest(b), (count, 1))
        if b.startswith(("shin", "foot")):
            continue
        ang[b] = np.radians(key(b))
        if b == "hips":
            off[b] = off[b] + np.stack([key("hips.x"), key("hips.y")], -1)
        if b.startswith("thigh"):                  # cinématique inverse : pied → genou → hanche
            s = b[-1]
            shin, foot = f"shin_{s}", f"foot_{s}"
            hip = gpos[parent] + rot(off[b], glob[parent])
            home = np.array(BONES[foot][1:]) - np.array(BONES["root"][1:])
            goal = home + np.stack([key(f"f{s}.x"), key(f"f{s}.y")], -1)
            v1, v2 = local_rest(shin), local_rest(foot)
            l1, l2 = np.hypot(*v1), np.hypot(*v2)
            d = goal - hip
            dist = np.hypot(d[:, 0], d[:, 1])
            stretch = np.maximum(1, dist / (l1 + l2) * 1.0002)
            a, c = l1 * stretch, l2 * stretch
            bend = np.arccos(np.clip((a * a + dist ** 2 - c * c) / (2 * a * dist), -1, 1))
            aim = np.arctan2(d[:, 1], d[:, 0])
            g1 = aim - bend - math.atan2(v1[1], v1[0])        # genou vers l'avant (à droite)
            knee = hip + rot(v1 * stretch[:, None], g1)
            e = goal - knee
            g2 = np.arctan2(e[:, 1], e[:, 0]) - math.atan2(v2[1], v2[0])
            ang[b] = g1 - glob[parent]
            place(b)
            off[shin], off[foot] = v1 * stretch[:, None], v2 * stretch[:, None]
            ang[shin] = g2 - g1
            place(shin)
            ang[foot] = np.radians(key(f"f{s}.r")) - g2
            place(foot)
            continue
        if b in CHAINS:
            k, c, gravity, drive, limit = CHAINS[b]
            place(b)
            p = gpos[b]
            if loop:
                pad = np.concatenate([p[-13:], p, p[:13]])
            else:
                pad = np.concatenate([np.repeat(p[:1], 13, 0), p, np.repeat(p[-1:], 13, 0)])
            smooth = np.stack([np.convolve(pad[:, i], kernel, "same") for i in (0, 1)], -1)
            acc = np.gradient(np.gradient(smooth, dt, axis=0), dt, axis=0)[13:-13]
            amp, phase = WIND.get(b, (0, 0))
            calm = 1 if not anim.get("hold") else np.clip(1.4 - time / 1.8, .25, 1)
            wave = np.radians(amp) * calm * np.sin(2 * math.pi * time / (2 if not (loop and length == 5) else 2.5) - phase)
            target = ang[b] + wave - gravity * glob[parent]
            if b.startswith("skirt"):                      # le genou pousse le tissu
                near, far = {"l": ("l", None), "r": ("r", None), "m": ("r", "l")}[b[6]]
                push = ang["thigh_" + near] if far is None else (ang["thigh_r"] + ang["thigh_l"]) * .4
                target = target + np.clip(push, -1.1, .6) * (.42 if b.endswith("2") else .34) * (1 if anim.get("hold") is None and "fl.r" not in KNEELING(anim) else .25)
            u, limit = tip(b), math.radians(limit)
            size = max(np.hypot(*u), 30)
            a, w, out = target[0], 0., np.empty(count)
            for i in range(count):
                d = rot(u, a + glob[parent][i])
                torque = -(d[0] * acc[i, 1] - d[1] * acc[i, 0]) / size ** 2
                w += (k * (target[i] - a) - c * w + drive * np.clip(torque, -400, 400)) * dt
                a += w * dt
                if abs(a - target[i]) > limit:             # butée souple
                    a = target[i] + math.copysign(limit, a - target[i])
                    w *= .5
                out[i] = a
            ang[b] = out
        place(b)
    step = SIM // FPS
    pick = slice(count - len(base), count)
    frames = np.append(np.arange(0, len(base), step), len(base) - 1 if not loop else 0)
    times = np.append(np.arange(0, len(base), step) / SIM, length)
    if not loop and frames[-1] == frames[-2]:
        frames, times = frames[:-1], times[:-1]
    cut = lambda x: x[pick][frames]
    return times, {b: cut(v) for b, v in ang.items()}, {b: cut(v) for b, v in off.items()}, cut(key("chest.s")), {b: v[pick] for b, v in gpos.items()}, {b: v[pick] for b, v in glob.items()}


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


def weights(points, bones):
    rows = []
    for b, radius in bones.items():
        if b in SEGMENTS:
            a, z = (np.array(p, float) for p in SEGMENTS[b])
        else:
            a = np.array(BONES[b][1:], float)
            z = a + tip(b) if b not in ("arm_l", "arm_r", "fore_l", "fore_r", "hand_l", "hand_r") else {
                "arm_l": np.array([212., 245]), "arm_r": np.array([340., 240]), "fore_l": np.array([190., 300]), "fore_r": np.array([360., 300])}.get(b, a)
        ab = z - a
        t = np.clip(((points - a) @ ab) / max(ab @ ab, 1e-6), 0, 1)
        d = np.hypot(*(points - a - t[:, None] * ab).T)
        rows.append(1 / (np.maximum(d - radius, 0) + 3) ** 3)
    w = np.array(rows)
    names = list(bones)
    if "hand_r" in bones:                                   # poing et bouclier rigides
        w[:, points[:, 0] > 402] = 0
        w[names.index("hand_r"), points[:, 0] > 402] = 1
        w[names.index("hand_r"), points[:, 0] <= 390] = 0
    if "shin_l" in bones:
        for i, b in enumerate(names):
            w[i, (points[:, 0] < 255) != b.endswith("_l")] = 0
    if "arm_l" in bones:                                    # les bras n'entraînent ni le buste ni la jupe
        w[names.index("arm_l"), (points[:, 0] > 243) | (points[:, 1] > 275)] *= .02
        w[names.index("arm_r"), (points[:, 0] < 322) | (points[:, 1] > 275)] *= .02
    if "head" in bones and len(bones) > 1:                  # visage rigide, mèches souples seulement hors du visage
        core = (points[:, 0] > 268) & (points[:, 0] < 322) & (points[:, 1] > 95)
        for i, b in enumerate(names):
            if b != "head":
                w[i, core] = 0
        w[names.index("hair_f")] *= .15
    order = np.argsort(w, 0)[:-4]
    np.put_along_axis(w, order, 0, 0)
    return w / w.sum(0)


def mesh(layer, step, bones):
    l, t, width, height = LAYERS[layer]
    alpha = np.asarray(Image.open(IMAGES / f"rig_{layer}.png"))[..., 3]
    nx, ny = math.ceil(width / step), math.ceil(height / step)
    index, points, polygons = {}, [], []
    def vertex(i, j):
        if (i, j) not in index:
            index[i, j] = len(points)
            points.append((min(i * step, width), min(j * step, height)))
        return index[i, j]
    for j in range(ny):
        for i in range(nx):
            if alpha[j * step:(j + 1) * step + 1, i * step:(i + 1) * step + 1].any():
                a, b, c, d = vertex(i, j), vertex(i + 1, j), vertex(i + 1, j + 1), vertex(i, j + 1)
                polygons += [(a, b, c), (a, c, d)]
    uv = np.array(points, float)
    w = weights(uv + (l, t), bones)
    vec = lambda p: "PackedVector2Array(" + ", ".join(f"{x:g}, {y:g}" for x, y in p) + ")"
    rows = ", ".join(f'"{path_of(b)}", PackedFloat32Array({", ".join(f"{v:.3g}" for v in w[i])})' for i, b in enumerate(bones))
    hidden = "visible = false\n" if layer in FACES else ""
    return (f'[node name="{layer}" type="Polygon2D" parent="."]\n{hidden}texture = ExtResource("{layer}")\nskeleton = NodePath("../Skeleton")\n'
            f"polygon = {vec(uv + (l - ORIGIN[0], t - ORIGIN[1]))}\nuv = {vec(uv)}\n"
            f'polygons = [{", ".join("PackedInt32Array(%d, %d, %d)" % p for p in polygons)}]\nbones = [{rows}]\n')


SLASH_SHADER = """shader_type canvas_item;
uniform float head = 0.0;
varying vec2 band;
void vertex() {
	band = COLOR.rg;
}
void fragment() {
	float along = smoothstep(head - 0.75, head, band.x) * step(band.x, head);
	float edge = pow(1.0 - band.y, 1.5) * smoothstep(0.0, 0.05, band.y);
	float a = along * edge * (1.0 - smoothstep(1.1, 1.75, head));
	COLOR = vec4(mix(vec3(0.93, 0.18, 0.12), vec3(1.0, 0.98, 0.95), smoothstep(0.25, 0.8, along * edge)), a);
}
"""


def slash(name, gpos, glob, span):
    """Traînée de la lame le long du trajet réel de la pointe : arc lisse, dévoilé par le shader."""
    i0, i1 = (round(s * SIM) for s in span)
    idx = np.arange(i0, i1 + 1)
    at = lambda p: gpos["hand_l"][idx] + rot(np.array(p, float) - BONES["hand_l"][1:], glob["hand_l"][idx])
    outer, inner = at((446, 481)), at((250, 437))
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
    points = np.concatenate([outer, inner])
    colors = ", ".join([f"{x:.3f}, 0, 0, 1" for x in k] + [f"{x:.3f}, 1, 0, 1" for x in k])
    quads = ", ".join(f"PackedInt32Array({i}, {i + 1}, {n + i + 1}), PackedInt32Array({i}, {n + i + 1}, {n + i})" for i in range(n - 1))
    return (f'[node name="slash_{name}" type="Polygon2D" parent="."]\nmaterial = SubResource("slash_{name}")\n'
            f'polygon = PackedVector2Array({", ".join(f"{x:.1f}, {y:.1f}" for x, y in points)})\n'
            f"polygons = [{quads}]\nvertex_colors = PackedColorArray({colors})\n")


def track(i, path, times, values, discrete=False):
    return (f'tracks/{i}/type = "value"\ntracks/{i}/imported = false\ntracks/{i}/enabled = true\ntracks/{i}/path = NodePath("{path}")\n'
            f"tracks/{i}/interp = 1\ntracks/{i}/loop_wrap = true\ntracks/{i}/keys = {{\n"
            f'"times": PackedFloat32Array({", ".join(f"{t:.4g}" for t in times)}),\n"transitions": PackedFloat32Array({", ".join("1" for _ in times)}),\n'
            f'"update": {int(discrete)},\n"values": [{", ".join(values)}]\n}}\n')


def animation(name, spec, moving, slashes):
    times, ang, off, breath = spec["baked"][:4]
    out = [f'[sub_resource type="Animation" id="{name}"]\nresource_name = "{name}"\nlength = {spec["length"]}\n' + ("loop_mode = 1\n" if spec.get("loop") else "")]
    add = lambda path, t, v, d=False: out.append(track(len(out) - 1, path, t, v, d))
    for b in BONES:
        node = "Skeleton/" + path_of(b)
        t, v = thin(times, np.unwrap(ang[b])[:, None], .0025)
        add(node + ":rotation", t, [f"{x[0]:.4f}" for x in v])
        if b in moving:
            t, v = thin(times, off[b], .15)
            add(node + ":position", t, [f"Vector2({x:.2f}, {y:.2f})" for x, y in v])
    t, v = thin(times, np.stack([1 + breath * .6, 1 + breath], -1), .0008)
    add(f"Skeleton/{path_of('chest')}:scale", t, [f"Vector2({x:.4f}, {y:.4f})" for x, y in v])
    for face in FACES:                                      # toutes les variantes, pour ne jamais garder une expression
        events = {0.: False}
        for a, b in spec["face"].get(face, []):
            events[a] = True
            if b < spec["length"]:
                events[b] = False
        events = sorted(events.items())
        add(f"{face}:visible", [t for t, _ in events], [str(v).lower() for _, v in events], True)
    for s in slashes:
        if s == name:
            a, b = spec["slash"]
            t0, d = spec["baked"][6]                          # la tête de l'arc suit la pointe
            keys = list(np.linspace(a, b, 9))
            add(f"slash_{s}:material:shader_parameter/head", [0] + keys + [b + .22], ["0.0"] + [f"{np.interp(t, t0, d):.3f}" for t in keys] + ["1.75"])
        else:
            add(f"slash_{s}:material:shader_parameter/head", [0], ["0.0"])
    return "".join(out)


def rig():
    for spec in ANIMS.values():
        spec["baked"] = [*bake(spec)]
        if "slash" in spec:
            gpos, glob = spec["baked"][4:6]
            i = np.arange(*(round(s * SIM) for s in spec["slash"])) + 1
            point = gpos["hand_l"][i] + rot(np.array((446., 481.)) - BONES["hand_l"][1:], glob["hand_l"][i])
            way = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(point, axis=0).T))])
            spec["baked"].append((i / SIM, way / way[-1]))
    moving = {"hips", "shin_l", "foot_l", "shin_r", "foot_r"}
    slashes = [n for n, s in ANIMS.items() if "slash" in s]
    out = [f'[ext_resource type="Texture2D" path="{RES}/images/character/rig_{n}.png" id="{n}"]' for n, *_ in MESHES]
    out += [""] + [animation(n, s, moving, slashes) for n, s in ANIMS.items()]
    out.append(f'[sub_resource type="Shader" id="slash"]\ncode = "{SLASH_SHADER}"\n')
    out += [f'[sub_resource type="ShaderMaterial" id="slash_{n}"]\nresource_local_to_scene = true\nshader = SubResource("slash")\nshader_parameter/head = 0.0\n' for n in slashes]
    out.append('[sub_resource type="AnimationLibrary" id="library"]\n_data = {\n' + ",\n".join(f'&"{n}": SubResource("{n}")' for n in ANIMS) + "\n}\n")
    out.append('[node name="MomijiRig" type="Node2D"]\n\n[node name="Skeleton" type="Skeleton2D" parent="."]\n')
    for b, (parent, _, _) in BONES.items():
        x, y = local_rest(b)
        where = "Skeleton" + ("/" + path_of(parent) if parent else "")
        out.append(f'[node name="{b}" type="Bone2D" parent="{where}"]\nposition = Vector2({x:g}, {y:g})\nrest = Transform2D(1, 0, 0, 1, {x:g}, {y:g})\n'
                   "auto_calculate_length_and_angle = false\nlength = 16.0\n")
    out += [mesh(*m) for m in MESHES]
    out += [slash(n, ANIMS[n]["baked"][4], ANIMS[n]["baked"][5], ANIMS[n]["slash"]) for n in slashes]
    back = [n for n, s in ANIMS.items() if not s.get("loop") and not s.get("hold")]
    blends = [f'&"{n}", &"Idle", 0.2' for n in back] + [f'&"Idle", &"{n}", 0.05' for n in back + ["Dead"]]
    out.append('[node name="AnimationPlayer" type="AnimationPlayer" parent="."]\nlibraries = {\n&"": SubResource("library")\n}\nautoplay = "Idle"\n'
               + "".join(f'next/{n} = &"Idle"\n' for n in back) + f'blend_times = [{", ".join(blends)}]\n')
    return "[gd_scene format=3]\n\n" + "\n".join(out)


def scene(root, body):
    return f'[gd_scene format=3]\n\n[ext_resource type="PackedScene" path="{RES}/scenes/momiji_rig.tscn" id="rig"]\n\n[node name="{root}" type="Node2D"]\n\n{body}'


def instance(parent, scale, x=0, y=0):
    return (f'[node name="Visuals" parent="{parent}" instance=ExtResource("rig")]\nunique_name_in_owner = true\n'
            f"position = Vector2({x}, {y})\nscale = Vector2({scale}, {scale})\n\n")


def control(name, parent, l, t, r, b, extra="mouse_filter = 2\n"):
    return (f'[node name="{name}" type="Control" parent="{parent}"]\nunique_name_in_owner = true\nlayout_mode = 3\nanchors_preset = 0\n'
            f"offset_left = {l}.0\noffset_top = {t}.0\noffset_right = {r}.0\noffset_bottom = {b}.0\n{extra}\n")


def marker(name, x, y):
    return f'[node name="{name}" type="Marker2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2({x}, {y})\n\n'


def main():
    SCENES.mkdir(parents=True, exist_ok=True)
    files = {
        "momiji_rig": rig(),
        "momiji_visuals": scene("Momiji", instance(".", SCALE) + control("Bounds", ".", -115, -325, 115, 0)
                                + marker("CenterPos", 0, -165) + marker("IntentPos", 0, -385) + marker("TalkPos", 45, -265)),
        "momiji_merchant": scene("MomijiMerchant", instance(".", SCALE)),
        # Au feu de camp, elle est assise et se repose : l'instance démarre sur « Rest ».
        "momiji_rest_site": scene("MomijiRestSite", '[node name="ControlRoot" type="Control" parent="."]\nlayout_mode = 3\nanchors_preset = 0\nmouse_filter = 2\n\n'
                                  + instance("ControlRoot", SCALE * 1.15, 44, 110) + control("Hitbox", "ControlRoot", -80, -155, 165, 115, "")
                                  + '[node name="AnimationPlayer" parent="ControlRoot/Visuals"]\nautoplay = "Rest"\n'),
    }
    for name, text in files.items():
        (SCENES / f"{name}.tscn").write_text(text.rstrip() + "\n")
    print(f"{len(BONES)} os, {len(MESHES)} maillages, {len(ANIMS)} animations, {len(files['momiji_rig']) // 1024} Ko")


if __name__ == "__main__":
    main()
