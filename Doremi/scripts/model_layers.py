#!/usr/bin/env python3
"""Découpe mod/art/doremy_ming.png en calques animables (mod/Doremi/images/character/rig_*.png).

Le fond vert devient transparent, cheveux et iris passent au bleu, chaque partie est détourée au plus près du trait et
les zones cachées derrière une autre partie sont peintes. Les accessoires (coussin, croissant de lune) sont dessinés ici.
Les proportions (tête, jupe, jambes, bonnet long) sont réglées dans PLACE. L'animation est dans scripts/model_rig.py.

    uv run --with numpy --with opencv-python-headless --with pillow scripts/model_layers.py
"""
import json
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "mod/Doremi/images/character"
TEXEL, PAD = .625, 4          # résolution des textures par rapport au dessin ; marge transparente
CANVAS, SHIFT = (1200, 1300), (260, 60)   # toile de travail et position du dessin dedans

# Contours relevés sur le dessin (768 × 1152). L'ordre donne la priorité : une partie prend ce que les précédentes laissent.
BRIM = [(494, 59), (470, 61), (440, 70), (420, 80), (400, 95), (380, 113), (360, 138), (345, 160), (333, 185), (328, 205), (330, 215), (341, 224), (343, 234), (362, 242)]
PARTS = {
    "head": [BRIM + [(368, 252), (390, 254), (412, 250), (426, 246), (433, 253), (437, 249), (446, 257), (456, 265), (463, 267), (460, 250), (463, 241), (462, 253), (478, 251), (490, 255), (505, 252),
                     (503, 274), (530, 266), (545, 255), (550, 232), (575, 215), (565, 185), (580, 90), (545, 95), (525, 70), (515, 55)]],
    "mantle": [[(365, 255), (378, 250), (420, 250), (440, 257), (455, 266), (461, 271), (468, 271), (463, 262), (463, 252), (480, 251), (505, 260), (530, 293), (476, 293), (476, 302), (469, 304), (469, 315),
                (463, 332), (455, 338), (442, 345), (440, 355), (432, 366), (420, 370), (403, 374), (398, 384), (390, 386), (386, 393), (380, 402), (366, 405), (352, 399), (340, 400), (335, 410), (320, 416),
                (305, 410), (297, 395), (300, 380), (315, 370), (326, 368), (343, 352), (362, 313), (355, 300), (357, 292), (352, 285), (368, 270)]],
    "flap": [[(557, 316), (578, 316), (583, 352), (568, 350), (563, 337), (556, 337)]],
    "arm": [[(456, 338), (474, 373), (500, 367), (530, 357), (533, 345), (540, 336), (554, 323), (556, 326), (555, 338), (563, 338), (569, 350), (567, 372), (555, 378), (530, 384), (500, 399), (480, 409),
             (463, 414), (445, 395), (422, 368), (438, 352), (442, 345)]],
    "book": [[(476, 292), (541, 290), (549, 295), (560, 298), (557, 340), (549, 427), (484, 431), (465, 422), (467, 411), (473, 373), (474, 330)]],
    "back_arm": [[(553, 378), (566, 372), (568, 373), (592, 358), (700, 265), (745, 300), (740, 355), (600, 425), (568, 422), (551, 410)]],
    "skirt": [[(425, 431), (530, 431), (560, 440), (710, 860), (710, 950), (486, 950), (482, 933), (470, 932), (462, 926), (447, 925), (440, 932), (425, 933), (410, 929), (404, 924), (395, 921), (383, 924), (379, 950),
               (100, 950), (100, 745), (215, 698), (238, 682), (229, 672), (229, 650), (238, 636), (250, 627), (262, 625), (276, 626), (282, 624), (300, 599), (371, 497), (384, 473)]],
    "leg_l": [[(379, 915), (430, 915), (428, 950), (425, 985), (413, 996), (412, 1015), (420, 1040), (427, 1080), (425, 1110), (340, 1110), (345, 950)]],
    "leg_r": [[(430, 915), (500, 915), (500, 1110), (425, 1110), (427, 1080), (420, 1040), (412, 1015), (413, 996), (425, 985), (428, 950)]],
    "cap": [[(50, 10), (505, 10), (505, 100), (360, 250), (330, 222), (300, 290), (200, 380), (185, 455), (50, 455)]],
    "cape": [[(85, 690), (85, 520), (200, 430), (297, 390), (411, 373), (424, 398), (423, 406), (428, 416), (375, 456), (250, 522), (182, 562), (128, 690)]],
    "tail": [[(390, 465), (367, 500), (279, 630), (240, 640), (242, 690), (161, 785), (15, 795), (15, 683), (211, 675), (252, 590), (312, 495)]],
    "body": [[(405, 235), (560, 235), (560, 440), (405, 440)]],
}
# Placement des parties : pivot du dessin, sa position, échelle. La tête et les chaussures sont agrandies, la jupe allégée.
WAIST, NECK, HEM = np.array([478., 430]), np.array([445., 245]), np.array([438., 930])
HEM_AT = WAIST + .84 * (HEM - WAIST)
PLACE = {"head": (NECK, NECK, 1.09), "cap": (NECK, NECK, 1.09), "skirt": (WAIST, WAIST, .84), "leg_l": (HEM, HEM_AT, 1.23), "leg_r": (HEM, HEM_AT, 1.23),
         "tail": (np.array([380., 485]), WAIST + .84 * (np.array([380., 485]) - WAIST), 1.134)}
INK, SKIN, SKIN_DARK = (38, 14, 26), (253, 228, 211), (236, 178, 152)


def poly(points, shape):
    m = np.zeros(shape, np.uint8)
    cv2.fillPoly(m, [np.round(np.array(points) * 16.).astype(np.int32)], 255, shift=4)
    return m > 0


def grow(mask, r):
    if r == 0:
        return mask
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * abs(r) + 1,) * 2)
    return (cv2.dilate if r > 0 else cv2.erode)(mask.astype(np.uint8), k) > 0


def snap(mask, img, band=2):
    """Cale un contour approximatif sur le trait le plus proche de l'image."""
    marks = np.zeros(mask.shape, np.int32)
    marks[grow(mask, -band)], marks[~grow(mask, band)] = 1, 2
    cv2.watershed(img, marks)
    return grow(marks == 1, 1)


def nearest(rgb, known):
    """Étend les couleurs des pixels « known » à toute l'image."""
    _, idx = cv2.distanceTransformWithLabels((~known).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(known)
    table = np.zeros((idx.max() + 1, 3), np.uint8)
    table[idx[ys, xs]] = rgb[ys, xs]
    return np.where(known[..., None], rgb, table[idx])


class Brush:
    """Dessin anticrénelé (×4) sur un calque RGBA de la taille du dessin."""
    def __init__(self, shape, k=4):
        self.k, self.img = k, np.zeros((shape[0] * k, shape[1] * k, 4), np.uint8)

    def shape(self, points, color, width=0, closed=True):
        p = [np.round(np.array(points, float) * self.k).astype(np.int32)]
        if width:
            cv2.polylines(self.img, p, closed, (*color, 255), round(width * self.k), cv2.LINE_AA)
        else:
            cv2.fillPoly(self.img, p, (*color, 255), cv2.LINE_AA)
        return self

    def disc(self, x, y, r, color):
        cv2.circle(self.img, (round(x * self.k), round(y * self.k)), round(r * self.k), (*color, 255), -1, cv2.LINE_AA)
        return self

    def puff(self, x, y, r, light, dark):
        """Pompon dans le style du dessin : contour festonné, ombre en bas."""
        n = max(9, round(r / 2))
        ring = [(x + (r - 2) * np.cos(t), y + (r - 2) * np.sin(t)) for t in np.linspace(0, 2 * np.pi, n, False)]
        for grow_by, color in ((2, INK), (0, dark)):
            self.disc(x, y, r - 2 + grow_by, color)
            for px, py in ring:
                self.disc(px, py, r * .22 + grow_by, color)
        self.disc(x - r * .05, y - r * .2, r * .74, light)
        for t in np.linspace(.15, np.pi - .15, 6):
            self.disc(x - r * .05 + r * .62 * np.cos(t), y - r * .2 + r * .6 * np.sin(t), r * .18, light)
        return self

    def done(self):
        a = self.img.astype(np.float32)
        a[..., :3] *= a[..., 3:] / 255
        h, w = a.shape[0] // self.k, a.shape[1] // self.k
        a = cv2.resize(a, (w, h), interpolation=cv2.INTER_AREA)
        a[..., :3] /= np.maximum(a[..., 3:] / 255, 1e-4)
        return np.clip(np.round(a), 0, 255).astype(np.uint8)


def curve(points, n=24):
    """Courbe lisse (Catmull-Rom) passant par les points."""
    p = np.array([points[0], *points, points[-1]], float)
    out = []
    for i in range(1, len(p) - 2):
        for t in np.linspace(0, 1, n, False):
            a, b, c, d = p[i - 1:i + 3]
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-2]])


def over(front, back):
    f, b = front.astype(np.float32) / 255, back.astype(np.float32) / 255
    a = f[..., 3:] + b[..., 3:] * (1 - f[..., 3:])
    c = (f[..., :3] * f[..., 3:] + b[..., :3] * b[..., 3:] * (1 - f[..., 3:])) / np.maximum(a, 1e-4)
    return np.round(np.concatenate([c, a], -1) * 255).astype(np.uint8)


def recolor(rgb):
    """Palette de Doremy : cheveux et iris bleus, reflets et ombres conservés."""
    out = rgb.astype(np.float32)
    r, g, b = (out[..., i].copy() for i in range(3))
    zone = np.zeros(r.shape, bool)
    zone[94:275, 349:575] = True
    hair = zone & (b > np.maximum(r, g) + 4) & (g < 185)
    base = np.minimum(r, g)
    tone = b - base
    for i, v in enumerate((base + .10 * tone, base + .39 * tone, np.minimum(255, b + .17 * tone))):
        out[..., i] = np.where(hair, v, out[..., i])
    iris = np.zeros(r.shape, bool)
    iris[181:199, 456:477] = iris[183:201, 503:514] = True
    tone = r - g
    iris &= (tone > 12) & (b >= g - 6)
    for i, v in enumerate((g, np.minimum(255, g + .64 * tone), np.minimum(255, g + 1.38 * tone))):
        out[..., i] = np.where(iris, v, out[..., i])
    return np.round(out).astype(np.uint8), hair


def expressions(shape, rgb, hair):
    """Paupières et bouches posées sur le visage ; les mèches qui passent devant l'œil restent visibles."""
    near = [(445, 179), (452, 175), (470, 173.5), (482, 177), (487, 185), (484, 195), (474, 201), (458, 201), (447, 196)]
    far = [(500, 184), (508, 180), (516, 177), (522.5, 179), (521, 190), (515, 201), (507, 203), (500.5, 198)]
    mouth = [(479, 219), (500, 219), (500, 228), (479, 228)]
    keep = cv2.GaussianBlur((~grow(hair, 1)).astype(np.float32), (0, 0), .6)
    lid = lambda: Brush(shape)
    lips = lambda: Brush(shape)
    lash = lambda b, pts, w=3.4: b.shape(curve(pts), INK, w, False)
    shade = (238, 190, 172)
    out = {}
    out["eye_closed"] = lash(lash(lid(), [(448, 188), (456, 193.5), (467, 195.5), (477, 193.5), (484, 188)]), [(501, 192), (506, 196), (513, 195.5), (520, 189)])
    out["eye_happy"] = lash(lash(lid(), [(448, 195), (456, 187.5), (466, 185), (476, 187.5), (483, 194)]), [(501, 196), (506, 189.5), (513, 188), (519, 193)])
    out["eye_hurt"] = lash(lash(lid(), [(450, 182), (466, 187), (480, 191), (466, 193), (452, 198)], 3), [(519, 183), (511, 188), (502, 191), (511, 194), (518, 199)], 2.8)
    half = Brush(shape).shape([(446, 180), (452, 176), (470, 174.5), (482, 178), (487, 186), (480, 188.5), (466, 189), (449, 189)], SKIN).shape([(500, 184), (508, 180), (516, 177), (522.5, 179), (521, 189), (511, 191), (500.5, 192)], SKIN)
    half.shape(curve([(455, 181), (467, 180), (479, 183)]), shade, 1.2, False)
    out["eye_half"] = lash(lash(half, [(448, 189), (457, 188), (468, 187.5), (483, 189)]), [(501, 192), (507, 190), (514, 189), (521, 188)])
    out["mouth_open"] = lips().shape(curve([(482, 219), (490, 220.5), (497, 219.5), (495, 226), (489, 228), (484, 225), (482, 219)]), (122, 28, 44)).shape(curve([(482, 219), (490, 220.5), (497, 219.5), (495, 226), (489, 228), (484, 225), (482, 219)]), INK, 1.2, False)
    oval = [(490 + 6.5 * np.cos(t), 223 + 8 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 30)]
    out["mouth_yawn"] = lips().shape(oval, (122, 28, 44)).shape([(x, y) for x, y in oval if y > 225], (214, 96, 104)).shape(oval, INK, 1.4)
    out["mouth_grit"] = lips().shape(curve([(482, 224), (486, 222), (490, 224), (494, 222), (498, 224)]), INK, 1.8, False)
    out["mouth_sleep"] = lips().shape(curve([(486, 222), (490, 223.5), (494, 222)]), (150, 70, 76), 1.5, False)
    images = {}
    for name, brush in out.items():
        img = brush.done()
        if name != "eye_half":                                 # la peau posée dessous a la teinte locale et un bord fondu
            skin = np.zeros(shape, bool)
            for area in ([near, far] if name.startswith("eye") else [mouth]):
                skin |= poly(area, shape)
            tone = np.median(rgb[204:214, 462:492].reshape(-1, 3) if name.startswith("eye") else rgb[227:234, 480:496].reshape(-1, 3), 0)
            soft = cv2.GaussianBlur(grow(skin, 1).astype(np.float32), (0, 0), 1.1)
            img = over(img, np.dstack([np.broadcast_to(tone, (*shape, 3)), soft * 255]).astype(np.uint8))
        if name.startswith("eye"):
            img[..., 3] = np.round(img[..., 3] * keep)
        images[name] = img
    return images


def hidden(shape):
    """Ce que les parties de devant cachent, peint derrière chaque calque."""
    pink, pink_dark, wine, wine_dark = (246, 186, 204), (218, 136, 164), (72, 17, 48), (44, 8, 28)
    out = {}
    b = Brush(shape)                                             # buste sous le livre et le bras, cou sous le menton
    b.shape([(424, 262), (432, 222), (470, 222), (472, 275)], SKIN_DARK)
    bodice = [(409, 362), (424, 398), (424, 408), (429, 415), (427, 432), (532, 432), (531, 414), (538, 396), (546, 362), (544, 330), (524, 296), (440, 285)]
    b.shape(bodice, pink).shape([(532, 432), (531, 414), (538, 396), (546, 362), (544, 330), (530, 312), (532, 350), (520, 392), (514, 432)], pink_dark)
    b.shape([(476, 300), (492, 340), (488, 400), (496, 340)], pink_dark).shape([(428, 414), (532, 413), (532, 432), (427, 432)], (228, 150, 176))
    b.shape([(428, 413), (480, 414.5), (532, 413)], (120, 50, 74), 1.3, False).shape([(427, 431), (480, 433), (532, 431)], (120, 50, 74), 1.3, False)
    b.shape([(532, 432), (531, 414), (538, 396), (546, 362), (544, 330), (524, 296)], INK, 2.2, False)
    out["body"] = b.done()
    b = Brush(shape)                                             # épaule droite, sous le livre
    arm = [(522, 318), (540, 312), (556, 326), (566, 352), (571, 376), (560, 414), (550, 407), (535, 372), (522, 344)]
    out["back_arm"] = b.shape(arm, SKIN).shape([(522, 318), (522, 344), (535, 372), (550, 407), (560, 414), (556, 390), (540, 350)], SKIN_DARK).shape(arm, INK, 2.2).done()
    b = Brush(shape)                                             # épaule gauche, sous la pèlerine
    arm = [(414, 318), (440, 308), (456, 324), (464, 352), (452, 392), (440, 390), (424, 370), (412, 345)]
    out["arm"] = b.shape(arm, SKIN).shape([(414, 318), (412, 345), (424, 370), (440, 390), (436, 362), (428, 334)], SKIN_DARK).shape(arm, INK, 2.2).done()
    b = Brush(shape)                                             # pan droit de la pèlerine, derrière le livre
    flap = [(488, 275), (522, 290), (548, 306), (566, 326), (560, 344), (544, 340), (520, 322), (478, 308)]
    b.shape([(478, 306), (520, 320), (546, 338), (556, 348), (540, 350), (516, 334), (476, 318)], (226, 220, 234)).shape(flap, wine).shape(flap, INK, 2.2)
    out["flap"] = b.done()
    b = Brush(shape)                                             # livre plein sous l'avant-bras
    b.shape([(474, 330), (557, 330), (550, 424), (484, 428), (468, 420)], (25, 38, 88)).shape([(476, 330), (492, 330), (486, 424), (470, 416)], (214, 202, 200))
    out["book"] = b.done()
    b = Brush(shape)                                             # cape sous la pèlerine
    b.shape([(290, 405), (320, 372), (400, 330), (440, 345), (438, 392), (428, 416), (330, 450)], wine_dark)
    out["cape"] = b.done()
    b = Brush(shape)                                             # rouge du bonnet sous le revers
    b.shape([(488, 60), (506, 74), (500, 105), (420, 170), (372, 196), (345, 200), (330, 190), (345, 150), (400, 90)], (110, 8, 34))
    out["cap"] = b.done()
    b = Brush(shape)                                             # queue sous la jupe et derrière le pompon violet
    b.shape(curve([(430, 455), (400, 468), (372, 486)]), INK, 25, False).shape(curve([(430, 455), (400, 468), (372, 486)]), (32, 26, 34), 20, False)
    way = curve([(271, 610), (264, 640), (248, 664), (222, 686), (200, 693)])
    out["tail"] = b.shape(way, INK, 14, False).shape(way, (40, 34, 42), 9, False).done()
    b = Brush(shape)                                             # taille de la jupe sous la ceinture
    b.shape([(424, 405), (532, 405), (536, 440), (418, 440)], pink_dark)
    out["skirt"] = b.done()
    for name, x0, x1, top in (("leg_l", 384, 426, 790), ("leg_r", 446, 485, 790)):
        b = Brush(shape)                                         # mollets sous la jupe
        leg = [(x0 - 1, top), (x1 + 6, top), (x1, 929), (x0, 929)]
        out[name] = b.shape(leg, SKIN_DARK).shape([leg[0], leg[3]], INK, 2.2, False).shape([leg[1], leg[2]], INK, 2.2, False).done()
    return out


def cushion():
    """Coussin rose et violet à pompons : elle s'assied et dort dessus. Point (260, 40) : milieu de l'assise."""
    b = Brush((240, 520))
    top = curve([(38, 92), (60, 44), (150, 40), (260, 58), (370, 40), (460, 44), (482, 92), (470, 150), (440, 190), (350, 206), (260, 200), (170, 206), (80, 190), (50, 150), (38, 92)])
    b.shape(top, (250, 192, 212))
    side = curve([(38, 100), (90, 132), (180, 146), (260, 146), (340, 146), (430, 132), (482, 100), (470, 150), (440, 190), (350, 206), (260, 200), (170, 206), (80, 190), (50, 150), (38, 100)])
    b.shape(side, (222, 142, 172))
    for x in (-1, 1):                                            # bandes violettes sur les côtés
        band = [(260 + x * dx, y) for dx, y in ((130, 43), (178, 42), (196, 100), (182, 194), (128, 203), (146, 120))]
        b.shape(curve(band + band[:1]), (88, 30, 104)).shape(curve([(260 + x * 146, 124), (260 + x * 192, 116), (260 + x * 182, 194), (260 + x * 128, 203), (260 + x * 146, 124)]), (58, 16, 72))
    b.shape(curve([(120, 66), (180, 58), (250, 72)]), (255, 226, 236), 7, False)
    for pts in ([(240, 60), (236, 84), (244, 104)], [(284, 60), (290, 80), (282, 98)], [(222, 200), (228, 178), (222, 164)], [(300, 200), (296, 182), (302, 168)]):
        b.shape(curve(pts), (190, 104, 140), 3, False)
    b.shape(top, INK, 4)
    for x, y, r in ((44, 60, 27), (476, 60, 27), (62, 184, 27), (458, 184, 27)):
        b.puff(x, y, r, (255, 255, 255), (208, 198, 216))
    return b.done(), (260, 52)


def crescent():
    """Croissant de lune rose, monture de Lune outremer. Point (350, 318) : creux où elle s'assied."""
    b = Brush((500, 700))
    t = np.linspace(-.04 * np.pi, 1.04 * np.pi, 80)
    thick = 118 * np.sin(np.linspace(0, np.pi, 80)) ** .9
    ray = np.stack([np.cos(t) * 1.06, np.sin(t)], -1)
    outer = (350, 70) + ray * (300 + thick * .5)[:, None]
    inner = (350, 70) + ray * (300 - thick * .5)[:, None]
    shape = np.concatenate([outer, inner[::-1]])
    b.shape(shape, (246, 158, 226))
    low = outer + (inner - outer) * .42
    b.shape(np.concatenate([outer, low[::-1]]), (204, 88, 190))
    high = outer + (inner - outer) * .86
    b.shape(np.concatenate([(outer + (inner - outer) * .72)[8:-8], high[8:-8][::-1]]), (255, 206, 242))
    for part in (slice(0, 13), slice(-13, None)):
        b.shape(np.concatenate([outer[part], inner[part][::-1]]), (52, 20, 60))
    b.shape(shape, INK, 4)
    return b.done(), (350, 318)


def place(img, name):
    """Calque du dessin → toile de travail, avec les proportions de PLACE."""
    source, target, k = PLACE.get(name, (WAIST, WAIST, 1.))
    move = target - source * k + np.array(SHIFT)
    a = img.astype(np.float32)
    a[..., :3] *= a[..., 3:] / 255
    a = cv2.warpAffine(a, np.float32([[k, 0, move[0]], [0, k, move[1]]]), CANVAS, flags=cv2.INTER_CUBIC, borderValue=0)
    return np.clip(a, 0, 255)


def stretch_cap(img):
    """Allonge le pan du bonnet : l'étirement monte puis redescend en douceur, le revers et le pompon restent intacts."""
    rows = np.arange(CANVAS[1], dtype=np.float32)
    source = np.arange(0, CANVAS[1])
    top, bottom, gain = 226 + SHIFT[1], 340 + SHIFT[1], 2.35
    bump = np.clip(np.minimum((source - top + 55) / 75, (bottom + 14 - source) / 30), 0, 1)
    rate = 1 + gain * bump * bump * (3 - 2 * bump)
    forward = np.concatenate([[0], np.cumsum(rate)[:-1]])          # ligne d'arrivée de chaque ligne du dessin
    ys = np.interp(rows, forward, source).astype(np.float32)
    xs = np.broadcast_to(np.arange(CANVAS[0], dtype=np.float32), (CANVAS[1], CANVAS[0]))
    return cv2.remap(img, xs.copy(), np.broadcast_to(ys[:, None], xs.shape).copy(), cv2.INTER_CUBIC), forward


def main():
    src = np.asarray(Image.open(ROOT / "mod/art/doremy_ming.png").convert("RGB")).astype(np.int16)
    if src.shape[:2] != (1152, 768):
        raise ValueError("Le découpage requiert le dessin de 768 × 1152 pixels.")
    other = np.maximum(src[..., 0], src[..., 2])
    alpha = np.clip((286 - 1.95 * np.maximum(src[..., 1] - other, 0)) / 255, 0, 1)
    alpha[alpha < .06] = 0
    clean = src.copy()
    clean[..., 1] = np.minimum(clean[..., 1], other)
    rgb, hair = recolor(clean.astype(np.uint8))
    solid = alpha > .93
    rgb = np.where(solid[..., None], rgb, nearest(rgb, solid))      # aucun reflet vert sur les bords
    shape, visible, raw = alpha.shape, alpha > 0, src.astype(np.uint8).copy()

    taken, masks = np.zeros(shape, bool), {}
    for name, polygons in PARTS.items():
        m = np.zeros(shape, bool)
        for p in polygons:
            m |= poly(p, shape)
        m = snap(m, raw, 1 if name in ("arm", "book", "leg_l", "leg_r") else 2) & visible & ~taken
        masks[name] = m
        taken |= m
    # Les miettes laissées entre deux contours rejoignent la partie voisine.
    cores = {}
    for name, m in masks.items():
        _, lab, stats, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), connectivity=4)
        cores[name] = np.isin(lab, [i for i in range(1, len(stats)) if stats[i, 4] > 160])
    gap = np.stack([cv2.distanceTransform((~m).astype(np.uint8), cv2.DIST_L2, 5) for m in cores.values()])
    owner = np.argmin(gap, 0)

    behind, layers = hidden(shape), {}
    for i, name in enumerate(masks):
        m = visible & (owner == i)
        if name == "cap":                                       # bout de trait du revers, hors du bonnet
            m = m & ~poly([(333, 222), (380, 222), (380, 300), (325, 300)], shape)
        soft = np.where(grow(~m & visible, 1) & m, cv2.GaussianBlur(m.astype(np.float32), (0, 0), .7), m)   # bord interne adouci
        img = np.dstack([rgb, np.round(alpha * soft * 255).astype(np.uint8)])
        if name in behind:
            img = over(img, behind[name])
        layers[name] = place(img, name)
    layers["cap"], forward = stretch_cap(layers["cap"])
    for name, img in expressions(shape, rgb, hair).items():
        layers[name] = place(img, "head")

    OUT.mkdir(parents=True, exist_ok=True)
    meta = {"layers": {}, "texel": TEXEL}
    def save(name, a, origin):
        """« a » a les couleurs prémultipliées ; origin : coin de l'image dans le repère du squelette."""
        ys, xs = np.nonzero(a[..., 3] > 4)
        l, t, r, b = max(xs.min() - PAD, 0), max(ys.min() - PAD, 0), xs.max() + PAD, ys.max() + PAD
        crop = a[t:b, l:r]
        size = round((r - l) * TEXEL), round((b - t) * TEXEL)
        crop = cv2.resize(crop, size, interpolation=cv2.INTER_AREA)
        flat = np.clip(crop[..., :3] / np.maximum(crop[..., 3:] / 255, 1e-3), 0, 255).astype(np.uint8)
        a8 = np.clip(np.round(crop[..., 3]), 0, 255).astype(np.uint8)
        flat = np.where(a8[..., None] > 40, flat, nearest(flat, a8 > 40))   # pas de frange sombre au filtrage
        Image.fromarray(np.dstack([flat, a8]), "RGBA").save(OUT / f"rig_{name}.png", optimize=True)
        meta["layers"][name] = [int(l) + origin[0], int(t) + origin[1], int(r - l), int(b - t)]
    for name, a in layers.items():
        save(name, a, (-SHIFT[0], -SHIFT[1]))
    split_brim(meta)
    for name, (img, seat) in {"cushion": cushion(), "crescent": crescent()}.items():
        a = np.pad(img, ((PAD, PAD), (PAD, PAD), (0, 0))).astype(np.float32)
        a[..., :3] *= a[..., 3:] / 255
        save(name, a, (-seat[0] - PAD, -seat[1] - PAD))        # repère local : l'assise est en (0, 0)
    (ROOT / "mod/art/doremy_rig.json").write_text(json.dumps(meta, indent=1) + "\n")

    # Assemblage au repos, pour contrôle.
    order = ["cap", "cape", "tail", "back_arm", "leg_r", "leg_l", "skirt", "body", "flap", "book", "arm", "mantle", "head"]
    whole = np.zeros((CANVAS[1], CANVAS[0], 4), np.float32)
    for name in order:
        whole = layers[name] + whole * (1 - layers[name][..., 3:] / 255)
    (ROOT / "build").mkdir(exist_ok=True)
    back = np.float32([90, 140, 110])
    Image.fromarray(np.clip(whole[..., :3] + back * (1 - whole[..., 3:] / 255), 0, 255).astype(np.uint8)).save(ROOT / "build/rig_rest.png")
    tiles = []
    for name in order + ["eye_closed", "eye_happy", "eye_hurt", "eye_half", "mouth_open", "mouth_yawn", "mouth_grit", "mouth_sleep"]:
        a = layers[name] if name in order else layers[name] + layers["head"] * (1 - layers[name][..., 3:] / 255)
        t = np.clip(a[..., :3] + back * (1 - a[..., 3:] / 255), 0, 255).astype(np.uint8)
        tiles.append(cv2.resize(t, (400, 433), interpolation=cv2.INTER_AREA) if name in order else cv2.resize(t[200:360, 660:860], (400, 320), interpolation=cv2.INTER_CUBIC)[:433])
    tiles = [np.pad(t, ((0, 433 - t.shape[0]), (0, 0), (0, 0))) for t in tiles]
    Image.fromarray(np.concatenate([np.concatenate(tiles[i:i + 7], 1) for i in range(0, 21, 7)])).save(ROOT / "build/rig_layers.png")


def split_brim(meta):
    """Sépare la bordure blanche du bonnet du calque de la tête (rig_brim.png, même cadre) : à la mort, elle reste au sol avec
    le bonnet pendant que la tête se dissout, et ses os la déplient à plat. La plus grande tache claire et peu saturée, bouchée,
    plus son trait sombre autour."""
    head = np.asarray(Image.open(OUT / "rig_head.png").convert("RGBA")).astype(np.float32) / 255
    rgb, a = head[..., :3], head[..., 3]
    top, low = rgb.max(2), rgb.min(2)
    sat = (top - low) / (top + 1e-6)
    light = ((a > .5) & (top > .55) & (sat < .22)).astype(np.uint8)
    _, lab, stats, _ = cv2.connectedComponentsWithStats(light, connectivity=4)
    m = (lab == 1 + np.argmax(stats[1:, 4])).astype(np.uint8)
    cross = cv2.getStructuringElement(cv2.MORPH_CROSS, (3, 3))

    def fill(mask):
        out = np.pad(mask, 1).copy()
        cv2.floodFill(out, None, (0, 0), 2)
        return (out[1:-1, 1:-1] != 2).astype(np.uint8)
    m = fill(cv2.morphologyEx(fill(m), cv2.MORPH_CLOSE, cross, iterations=3))
    ring = (cv2.dilate(m, cross, iterations=3) > 0) & (m == 0) & (a > .05) & ((sat < .45) | (top < .25))
    share = np.clip(cv2.GaussianBlur((m.astype(bool) | ring).astype(np.float32), (0, 0), .6) * 1.6 - .3, 0, 1)
    out = np.round(head * 255).astype(np.uint8)
    for name, part in (("brim", share), ("head", 1 - share)):
        img = out.copy()
        img[..., 3] = np.round(out[..., 3] * part).astype(np.uint8)
        Image.fromarray(img, "RGBA").save(OUT / f"rig_{name}.png", optimize=True)
    meta["layers"]["brim"] = meta["layers"]["head"]


if __name__ == "__main__":
    main()
