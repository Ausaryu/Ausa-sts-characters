#!/usr/bin/env python3
"""Découpe la 3e pose de mod/art/momiji_poses.png en calques animables (mod/Momiji/images/character/rig_*.png).

Rien n'est redessiné : le fond vert devient transparent, chaque partie est détourée, et seules les zones cachées
derrière une autre partie sont comblées avec les couleurs voisines. L'animation est dans scripts/model_rig.py.

    uv run --with numpy --with opencv-python-headless --with pillow scripts/model_layers.py
"""
import json
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "mod/Momiji/images/character"
X0, PAD = 1090, 4            # début de la pose dans la planche ; marge transparente
Z = 3                         # les contours ci-dessous sont relevés sur un agrandissement ×3

SWORD = [(222,1200),(235,1186),(285,1203),(322,1212),(335,1190),(365,1150),(380,1117),(446,1122),(441,1165),(456,1215),(462,1238),
         (490,1226),(520,1224),(527,1245),(522,1282),(560,1296),(700,1343),(900,1406),(1100,1438),(1345,1440),(1290,1489),(1180,1515),
         (1050,1509),(850,1473),(650,1414),(492,1358),(472,1390),(452,1397),(410,1378),(418,1343),(370,1338),(318,1298),(312,1268),(255,1268),(220,1258)]
SLEEVE = [(538,700),(620,703),(692,745),(699,768),(673,852),(655,850),(630,930),(614,1060),(594,1200),(584,1247),(520,1244),(470,1240),
          (380,1200),(300,1200),(230,1145),(300,1030),(390,930),(436,900),(431,860),(468,828),(468,790),(480,763),(522,758)]
BACK_ARM = [(1030,730),(1066,710),(1077,765),(1110,760),(1140,790),(1132,820),(1167,858),(1150,877),(1236,882),(1232,740),(1248,660),(1310,631),
            (1390,663),(1480,775),(1542,920),(1565,1080),(1553,1200),(1522,1247),(1490,1250),(1400,1192),(1310,1062),(1280,1066),(1254,1020),
            (1254,1060),(1228,1180),(1186,1303),(1132,1268),(1108,1215),(1086,1145),(1035,1020),(1000,945),(1006,872),(982,835),(985,790)]
HEAD = [(430,-9),(1165,-9),(1165,668),(1060,668),(1035,545),(1000,534),(945,553),(925,517),(880,517),(864,508),(835,482),(815,492),(802,540),
        (775,522),(750,494),(735,502),(716,521),(680,534),(655,504),(645,560),(608,592),(610,652),(548,652),(540,500),(470,482),(430,440)]
HEM = [(270,1640),(315,1692),(360,1703),(420,1716),(465,1737),(500,1738),(540,1752),(595,1748),(602,1773),(665,1783),(740,1787),(820,1783),
       (895,1777),(907,1762),(945,1750),(980,1736),(1035,1733),(1040,1757),(1110,1763),(1200,1753),(1215,1728),(1270,1728),(1305,1690)]
TAIL_BACK = [(30,470),(300,470),(520,600),(530,705),(575,800),(590,950),(620,1070),(690,1110),(680,1190),(560,1225),(420,1222),(225,1232),(30,1232),(30,1100)]
SKIRT_BACK = [(622,1080),(560,1165),(488,1280),(412,1397),(560,1440),(900,1560),(1256,1560),(1249,1515),(1219,1440),(1180,1330),(1000,1200),(700,1080)]


def poly(points, shape):
    m = np.zeros(shape, np.uint8)
    cv2.fillPoly(m, [np.round(np.array(points) * 16 / Z).astype(np.int32)], 255, shift=4)
    return m > 0


def grow(mask, r):
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * abs(r) + 1,) * 2)
    return (cv2.dilate if r > 0 else cv2.erode)(mask.astype(np.uint8), k) > 0


def snap(mask, img, band=2):
    """Cale un contour approximatif sur le trait le plus proche de l'image."""
    marks = np.zeros(mask.shape, np.int32)
    marks[grow(mask, -band)], marks[~grow(mask, band)] = 1, 2
    cv2.watershed(img, marks)
    m = marks == 1
    return grow(m, 1)


def fill(rgb, known, wanted):
    """Comble « wanted » à partir des pixels « known » (le reste de l'image est ignoré)."""
    hole = ~known
    _, idx = cv2.distanceTransformWithLabels(hole.astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(known)
    table = np.zeros((idx.max() + 1, 3), np.uint8)
    table[idx[ys, xs]] = rgb[ys, xs]
    out = np.where(known[..., None], rgb, table[idx])
    soft = cv2.GaussianBlur(out, (0, 0), 1.6)
    return np.where((wanted & hole)[..., None], soft, out).astype(np.uint8)


def expressions(rgb):
    """Retouches du visage : la paupière de l'image est descendue sur l'œil, la bouche est remplacée. Repère ×8 autour du visage."""
    ox, oy, k = 250, 60, 8
    big = cv2.resize(rgb[oy:oy + 130, ox:ox + 130], None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC)
    skin = np.median(big[610:680, 300:480].reshape(-1, 3), 0)
    xs = np.arange(232, 493)
    top = np.interp(xs, [232, 300, 370, 430, 492], [398, 384, 392, 408, 462])
    bottom = np.interp(xs, [232, 270, 300, 350, 400, 440, 470, 492], [440, 480, 535, 580, 592, 566, 510, 500])
    thick = 36
    def lid(amount, target=None):
        img = big.copy()
        for i, x in enumerate(xs):
            t, b = int(top[i]), int(bottom[i])
            goal = (b - thick) if target is None else np.interp(x, [232, 492], target)
            s = int(max(0, amount * (goal - t)))
            lash = big[t:t + thick, x].copy()
            if amount >= 1:
                img[t:b + 6, x] = skin
            img[t:t + s, x] = skin
            img[t + s:t + s + thick, x] = lash
        return img
    def mouth(rx, ry, inside):
        img = big.copy()
        img[738:790, 440:528] = skin
        cv2.ellipse(img, (482, 768), (rx + 5, ry + 5), -8, 0, 360, (72, 24, 30), -1, cv2.LINE_AA)
        cv2.ellipse(img, (482, 768), (rx, ry), -8, 0, 360, inside, -1, cv2.LINE_AA)
        return img
    eyes, lips = (276, 104, 314, 136), (303, 149, 318, 163)
    variants = {"eye_glare": (lid(.22), eyes), "eye_half": (lid(.55), eyes), "eye_closed": (lid(1), eyes), "eye_hurt": (lid(1, (440, 520)), eyes),
                "mouth_open": (mouth(24, 20, (150, 38, 48)), lips), "mouth_grit": (mouth(30, 9, (246, 236, 236)), lips)}
    out = {}
    for name, (img, (x0, y0, x1, y1)) in variants.items():
        small = cv2.resize(img, (130, 130), interpolation=cv2.INTER_AREA)
        a = np.zeros(rgb.shape[:2], np.float32)
        a[y0:y1, x0:x1] = 1
        colors = rgb.copy()
        colors[oy:oy + 130, ox:ox + 130] = small
        out[name] = np.dstack([colors, (cv2.GaussianBlur(a, (0, 0), .8) * 255).astype(np.uint8)])
    return out


def main():
    src = np.asarray(Image.open(ROOT / "mod/art/momiji_poses.png").convert("RGB"))[:, X0:].astype(np.int16)
    green = src[..., 1] - np.maximum(src[..., 0], src[..., 2])
    alpha = np.clip(1.08 - green / 78, 0, 1)
    alpha[alpha < 0.08] = 0
    n, lab, stats, _ = cv2.connectedComponentsWithStats((alpha > 0.3).astype(np.uint8))
    main_blob = grow(np.isin(lab, [i for i in range(1, n) if stats[i, 4] > 400]), 2)
    alpha *= main_blob
    rgb = src.copy()
    rgb[..., 1] = np.minimum(rgb[..., 1], np.maximum(rgb[..., 0], rgb[..., 2]))   # retire le reflet vert
    rgb = rgb.astype(np.uint8)
    solid = alpha > 0.95
    rgb = fill(rgb, solid, alpha > 0)*(~solid & (alpha < 0.5))[..., None] + rgb * (solid | (alpha >= 0.5))[..., None]
    rgb = rgb.astype(np.uint8)
    shape, visible = alpha.shape, alpha > 0
    raw = src.astype(np.uint8).copy()

    sword = snap(poly(SWORD, shape), raw)
    sleeve = snap(poly(SLEEVE, shape), raw) & ~sword
    back = snap(poly(BACK_ARM, shape), raw) & ~sword & ~sleeve
    head = snap(poly(HEAD, shape), raw)
    front = sword | sleeve | head
    below = np.zeros(shape, bool)
    hem = np.interp(np.arange(shape[1]), [p[0] / Z for p in HEM], [p[1] / Z for p in HEM])
    below = np.arange(shape[0])[:, None] > hem[None]
    legs = snap(below & visible, raw, 1) & below & ~front
    xs, high = np.arange(shape[1])[None] * Z, np.arange(shape[0])[:, None] * Z < 1800
    legs &= ~high | ((xs > 440) & (xs < 598)) | ((xs > 942) & (xs < 1086))
    tail_zone = poly(TAIL_BACK, shape)
    tail = tail_zone & visible & ~front & ~back & (np.arange(shape[1])[None] < 530 / Z)
    body = visible & ~front & ~back & ~legs & ~tail

    # Les miettes de contour rejoignent la partie voisine.
    parts = {"sword": sword, "sleeve": sleeve, "back": back, "head": head, "legs": legs, "tail": tail, "body": body}
    cores = {}
    for name, m in parts.items():
        _, lab, stats, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), connectivity=4)
        cores[name] = np.isin(lab, [i for i in range(1, len(stats)) if stats[i, 4] > 600])
    # Un trait fin rattaché au corps par un pixel n'est pas le corps.
    cores["body"] &= grow(grow(cores["body"], -2), 3)
    gap = {n: cv2.distanceTransform((~m).astype(np.uint8), cv2.DIST_L2, 5) for n, m in cores.items()}
    nearest = np.argmin(np.stack(list(gap.values())), 0)
    sword, sleeve, back, head, legs, tail, body = (visible & (nearest == i) for i in range(len(parts)))
    front = sword | sleeve | head

    layers = {}
    def layer(name, mask, colors=rgb, a=None):
        layers[name] = np.dstack([colors, np.round((alpha if a is None else a) * mask * 255).astype(np.uint8)])

    def backed(name, mask, extra, clean=2, source=None, outline=False):
        """Partie visible + « extra », zone cachée comblée par les couleurs de cette partie."""
        inner = grow(mask, -2) & (alpha > .95)
        a = np.where(mask, alpha, 0)
        extra = extra & ~mask
        seam = grow(extra, clean + 1) & mask & grow(visible & ~mask, clean)   # le trait commun appartient à la partie de devant
        known = mask & ~seam
        if source is not None:
            known = known & (source | ~grow(extra, 14))
        colors = fill(rgb, known & (inner | (alpha > .95)), extra | seam)
        a = np.where(extra, cv2.GaussianBlur((extra | mask).astype(np.float32), (0, 0), .7), a)
        colors = np.where((known & ~seam)[..., None], rgb, colors)
        if outline:                                   # prolonge le trait noir sur le bord ajouté
            rim = extra & ~grow(extra | mask, -1) & ~grow(mask, 1)
            colors = np.where(rim[..., None], np.uint8([62, 24, 28]), colors)
        layers[name] = np.dstack([colors, np.round(np.clip(a, 0, 1) * 255).astype(np.uint8)])

    layer("sword", sword)
    backed("arm", sleeve, sword & poly([(232,1140),(300,1080),(560,1100),(590,1200),(584,1247),(500,1244),(380,1235),(300,1200)], shape))
    layer("head", head)
    backed("back_arm", back, grow(back, 9) & (body | sword), 4, rgb.min(-1) > 170, True)
    backed("tail", tail, tail_zone & (sleeve | sword | body), 6, rgb.min(-1) > 140, True)
    leg_top = np.zeros(shape, bool)
    for x0, x1 in ((452, 590), (948, 1078)):
        leg_top |= poly([(x0, 1690), (x1, 1690), (x1, 1790), (x0, 1790)], shape)
    backed("legs", legs, leg_top & (body | sword), 3, (rgb[..., 0] > 200) & (rgb[..., 0].astype(int) - rgb[..., 2] > 50), True)
    neck = poly([(790, 470), (862, 470), (866, 545), (790, 545)], shape)
    skirt = poly(SKIRT_BACK, shape)
    arm_root = poly([(605, 690), (700, 740), (690, 790), (625, 790)], shape)
    backed("body", body, (neck & head) | (skirt & (sword | sleeve)) | (arm_root & sleeve), 4, None, True)

    layers.update(expressions(rgb))

    # Les calques sont rognés avec une marge ; leur position reste relative à la pose entière.
    OUT.mkdir(parents=True, exist_ok=True)
    meta = {"layers": {}}
    for name, img in layers.items():
        img = cv2.copyMakeBorder(img, PAD, PAD, PAD, PAD, cv2.BORDER_CONSTANT, value=(0, 0, 0, 0))
        ys, xs = np.nonzero(img[..., 3])
        l, t = max(xs.min() - PAD, 0), max(ys.min() - PAD, 0)
        crop = img[t:ys.max() + PAD, l:xs.max() + PAD]
        Image.fromarray(crop, "RGBA").save(OUT / f"rig_{name}.png", optimize=True)
        meta["layers"][name] = [int(l) - PAD, int(t) - PAD, crop.shape[1], crop.shape[0]]
    (ROOT / "mod/art/momiji_rig.json").write_text(json.dumps(meta, indent=1) + "\n")


if __name__ == "__main__":
    main()
