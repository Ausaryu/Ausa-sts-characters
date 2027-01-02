#!/usr/bin/env python3
"""Découpe Koishi en calques animables (mod/pck/images/koishi/character/rig_*.png) à partir de ses images sources.

    uv run --with numpy --with scipy --with pillow --with opencv-python-headless scripts/model_layers.py <dossier source>

Le dossier source contient modele.png, visages.png, feu_de_camp.png et energie.png, jamais modifiés. Rien n'est redessiné :
chaque partie est détourée, et seules les zones qu'une autre partie cachait sont comblées avec ses propres couleurs. Les yeux,
les sourcils et les bouches viennent de visages.png, ramenés aux proportions du modèle. L'animation est dans model_rig.py.
"""
import json
import sys
from pathlib import Path

import cv2
import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from images import cutout                                         # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "mod/pck/images/koishi/character"
TEXEL = .5                          # pixels de texture par pixel de modele.png : deux fois la taille affichée en 1080p
PAD = 6

# Contours relevés sur modele.png, de l'avant vers l'arrière : une partie prend ce que les précédentes lui laissent.
EYE = (502, 470, 46)
CORD_WAYS = [
    [(437, 531), (420, 526), (390, 517), (360, 513), (337, 511), (315, 500), (290, 485), (262, 468), (250, 455), (247, 440), (249, 425),
     (258, 417), (270, 420), (284, 433), (283, 420), (284, 400), (290, 391), (300, 387), (312, 395), (316, 410), (316, 430), (314, 455),
     (316, 475), (325, 492), (340, 503), (360, 510)],
    [(336, 535), (360, 534), (390, 533), (420, 536), (450, 535), (490, 528), (530, 520), (560, 505), (600, 483), (625, 463), (650, 437),
     (661, 420), (661, 405), (650, 400), (635, 405), (613, 421), (610, 410), (600, 402), (588, 400)],
    [(530, 521), (545, 527), (562, 527), (575, 522)]]
FACE = [(497, 205), (499, 228), (500, 247), (506, 243), (508, 240), (508, 258), (514, 270), (521, 275), (524, 284), (530, 292), (537, 292),
        (535, 283), (538, 277), (548, 269), (556, 263), (566, 257), (570, 252), (570, 283), (563, 300), (557, 318), (548, 331), (530, 342),
        (512, 352), (500, 357), (490, 353), (478, 342), (465, 328), (468, 318), (468, 310), (462, 297), (457, 280), (457, 264), (461, 259),
        (470, 253), (484, 238), (490, 223)]
HAIR = [(380, 180), (368, 180), (355, 173), (349, 177), (353, 190), (364, 201), (357, 211), (332, 218), (331, 228), (345, 238), (365, 243),
        (378, 255), (385, 264), (400, 267), (412, 266), (403, 280), (401, 300), (394, 307), (366, 306), (370, 318), (385, 322), (397, 325),
        (385, 340), (382, 355), (388, 368), (400, 363), (410, 372), (420, 367), (432, 378), (430, 360), (432, 350), (445, 340), (461, 332),
        (500, 300), (570, 268), (571, 300), (575, 306), (585, 296), (598, 290), (612, 297), (624, 305), (632, 314), (634, 322), (650, 319),
        (655, 305), (645, 293), (660, 289), (645, 284), (625, 265), (621, 252), (640, 257), (654, 243), (657, 228), (650, 236), (640, 241),
        (625, 236), (611, 220), (600, 200), (585, 178), (560, 160), (530, 147), (490, 139), (450, 139), (420, 147), (400, 160)]
BACK_HAIR = [[(340, 236), (385, 262), (412, 266), (405, 300), (366, 306), (397, 325), (395, 372), (384, 372), (368, 376), (345, 362), (330, 362),
              (318, 340), (302, 318), (302, 290), (318, 262)],
             [(485, 352), (512, 351), (548, 331), (569, 283), (575, 306), (600, 289), (634, 312), (636, 330), (656, 348), (645, 362), (622, 374),
              (560, 374), (520, 368)]]
COLLAR = [(318, 430), (335, 408), (362, 400), (395, 375), (410, 366), (432, 375), (460, 392), (482, 404), (486, 356), (510, 365), (545, 374),
          (575, 371), (582, 380), (602, 384), (599, 401), (580, 396), (578, 415), (572, 422), (556, 443), (546, 440), (525, 422), (510, 411),
          (494, 412), (484, 421), (472, 414), (462, 418), (452, 440), (441, 474), (432, 465), (420, 473), (407, 460), (413, 450), (403, 443),
          (393, 451), (378, 436), (369, 438), (353, 428), (346, 420), (342, 433)]
ARM_L = [(345, 418), (375, 410), (395, 430), (403, 443), (409, 465), (411, 500), (411, 530), (427, 561), (418, 571), (409, 562), (405, 600),
         (402, 645), (396, 680), (392, 700), (385, 750), (374, 800), (355, 850), (330, 890), (300, 920), (262, 946), (245, 960), (205, 970),
         (190, 952), (176, 915), (183, 872), (180, 840), (186, 812), (150, 856), (105, 836), (105, 745), (160, 745), (155, 708), (178, 708),
         (200, 722), (215, 705), (237, 700), (260, 670), (300, 635), (328, 605), (333, 562), (305, 571), (302, 560), (332, 537), (334, 500), (338, 440)]
NECK = [(465, 326), (500, 357), (486, 356), (484, 405), (470, 402), (445, 387), (430, 372), (434, 345)]
TORSO = [(400, 430), (410, 500), (411, 530), (427, 561), (409, 562), (404, 600), (400, 655), (420, 672), (450, 679), (466, 678), (500, 660), (570, 635),
         (603, 611), (596, 598), (570, 565), (564, 540), (572, 480), (576, 440), (570, 415), (500, 400)]
ARM_R = [(576, 396), (590, 392), (600, 480), (632, 495), (628, 510), (612, 512), (625, 555), (665, 612), (728, 672), (738, 685), (778, 715), (856, 750),
         (856, 900), (780, 895), (726, 852), (692, 873), (680, 874), (640, 835), (602, 778), (568, 670), (566, 648), (603, 611), (596, 598),
         (570, 565), (564, 540), (572, 480), (577, 430)]
SKIRT = [(398, 665), (420, 672), (450, 679), (466, 678), (500, 660), (572, 635), (568, 665), (602, 778), (640, 835), (708, 915), (686, 945), (666, 977),
         (600, 991), (556, 1000), (510, 1030), (440, 1042), (370, 1040), (310, 1012), (248, 968), (262, 946), (300, 920), (355, 850), (385, 750)]

SKIN, SKIN_DARK = (253, 237, 212), (205, 122, 118)
YELLOW, YELLOW_EDGE = (255, 211, 26), (199, 110, 16)
GREEN, GREEN_EDGE = (64, 145, 95), (30, 92, 74)

# Têtes de visages.png : passage de chacune au repère de modele.png, obtenu par recalage de leurs cheveux puis des deux yeux et du menton.
TO_MODEL = {
    "open": [[.77131, -.08328, 330.913], [.05582, .82495, -12.571]], "half": [[.78075, -.1025, -77.629], [.0759, .83582, -62.514]],
    "closed": [[.78143, -.10014, -482.356], [.07336, .83644, -99.479]], "hurt": [[.81396, -.09509, 387.516], [.06659, .87088, -537.696]],
    "angry": [[.77695, -.06006, -58.946], [.03086, .82997, -497.715]], "grit": [[.78744, -.07137, -463.091], [.04245, .84162, -543.497]]}
# Contours des yeux puis des sourcils, et des bouches, dans le repère de modele.png.
EYES = {
    "open": [[(456, 249), (466, 245), (470, 238), (474, 242), (484, 240), (492, 241), (500, 246), (505, 253), (509, 264), (505, 262), (502, 267), (498, 273),
              (492, 276), (480, 275), (472, 273), (467, 267), (468, 264), (463, 257), (460, 253)],
             [(538, 280), (540, 272), (546, 265), (556, 261), (565, 260), (576, 260), (574, 264), (579, 269), (582, 274), (575, 278), (569, 285), (565, 290),
              (557, 294), (548, 292), (541, 288)],
             [(469, 226), (480, 222), (490, 223), (500, 226), (510, 231), (516, 236), (510, 235), (500, 230), (490, 227), (480, 226)]],
    "half": [[(458, 250), (466, 250), (467, 247), (480, 250), (496, 254), (505, 258), (510, 265), (503, 265), (500, 271), (495, 276), (485, 274), (474, 273),
              (468, 267), (469, 264), (466, 258), (463, 255)],
             [(536, 274), (542, 269), (556, 271), (571, 275), (580, 282), (571, 285), (565, 291), (558, 295), (548, 293), (541, 289), (539, 281)],
             [(476, 225), (490, 224), (502, 228), (513, 234), (512, 236), (500, 232), (490, 228), (478, 227)]],
    "closed": [[(465, 257), (471, 258), (474, 255), (477, 260), (486, 266), (497, 270), (507, 270), (512, 275), (500, 277), (488, 276), (478, 272), (470, 265)],
               [(538, 283), (544, 280), (550, 285), (560, 289), (570, 287), (571, 283), (577, 290), (570, 294), (560, 295), (550, 292), (543, 286)],
               [(475, 233), (490, 233), (505, 236), (515, 241), (522, 247), (512, 244), (500, 239), (488, 236)]],
    "hurt": [[(456, 255), (467, 255), (469, 252), (482, 255), (497, 260), (506, 264), (511, 271), (513, 278), (506, 274), (503, 280), (498, 285), (485, 284),
              (478, 282), (471, 275), (472, 271), (466, 264), (461, 259)],
             [(541, 288), (548, 283), (560, 281), (574, 280), (580, 285), (570, 288), (558, 288), (546, 289)],
             [(473, 235), (480, 236), (492, 244), (505, 252), (518, 258), (523, 264), (512, 265), (503, 261), (492, 251), (480, 242)],
             [(541, 271), (547, 272), (558, 268), (570, 262), (579, 260), (578, 263), (566, 267), (555, 273), (546, 277), (542, 275)]],
    "angry": [[(455, 243), (465, 241), (470, 236), (475, 239), (486, 241), (497, 247), (505, 255), (510, 265), (505, 263), (503, 267), (499, 271), (485, 270),
               (477, 269), (469, 262), (467, 257), (461, 249)],
              [(536, 272), (541, 265), (550, 260), (562, 258), (567, 256), (572, 261), (579, 267), (572, 270), (567, 277), (560, 284), (554, 287), (545, 284),
               (540, 278), (538, 274)],
              [(476, 223), (484, 227), (495, 237), (505, 246), (515, 253), (523, 257), (512, 257), (502, 250), (490, 238)],
              [(545, 260), (553, 255), (565, 248), (580, 242), (580, 245), (565, 251), (555, 257)]],
    "grit": [[(456, 247), (467, 245), (468, 242), (476, 247), (486, 248), (495, 253), (502, 260), (507, 268), (508, 276), (503, 271), (500, 276), (494, 279),
              (482, 276), (474, 274), (467, 267), (465, 260), (461, 253)],
             [(537, 280), (542, 274), (550, 270), (565, 267), (572, 264), (573, 270), (580, 274), (572, 277), (567, 285), (558, 292), (552, 294), (545, 291),
              (540, 286)],
             [(472, 231), (480, 232), (490, 241), (502, 252), (512, 260), (525, 263), (516, 266), (505, 261), (493, 249), (482, 238)],
             [(537, 269), (550, 265), (565, 259), (578, 252), (579, 255), (565, 262), (552, 269), (540, 272)]]}
MOUTHS = {
    "flat": ("open", [(502, 318), (510, 318), (517, 321), (517, 324), (510, 322), (502, 321)]),
    "hurt": ("hurt", [(491, 329), (497, 325), (510, 326), (521, 330), (520, 333), (505, 330), (494, 331)]),
    "open": ("angry", [(479, 319), (481, 314), (486, 307), (494, 299), (501, 296), (513, 299), (526, 304), (523, 311), (518, 323), (513, 332), (509, 335),
                       (495, 331), (484, 327), (479, 322)]),
    "grit": ("grit", [(477, 322), (479, 316), (485, 311), (491, 305), (500, 308), (512, 314), (525, 316), (526, 320), (521, 329), (516, 335), (505, 333), (490, 329),
                      (481, 328)])}
SMILE = [(481, 308), (490, 312), (505, 315), (518, 316), (515, 321), (500, 322), (489, 319)]       # la bouche du modèle, gardée telle quelle


# ───────────── Outils ─────────────

def poly(points, shape):
    m = np.zeros(shape, np.uint8)
    cv2.fillPoly(m, [np.round(np.array(points, float) * 16).astype(np.int32)], 255, shift=4)
    return m > 0


def grow(mask, r):
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * abs(r) + 1,) * 2)
    return (cv2.dilate if r > 0 else cv2.erode)(mask.astype(np.uint8), k) > 0


def soften(mask, sigma=.8):
    return cv2.GaussianBlur(mask.astype(np.float32), (0, 0), sigma)


def snap(mask, img, band=3):
    """Cale un contour approximatif sur le trait le plus proche de l'image."""
    marks = np.zeros(mask.shape, np.int32)
    marks[grow(mask, -band)], marks[~grow(mask, band)] = 1, 2
    cv2.watershed(img, marks)
    return grow(marks == 1, 1)


def nearest(rgb, known):
    """Couleur du pixel connu le plus proche, partout."""
    _, idx = cv2.distanceTransformWithLabels((~known).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    ys, xs = np.nonzero(known)
    table = np.zeros((idx.max() + 1, 3), np.uint8)
    table[idx[ys, xs]] = rgb[ys, xs]
    return table[idx]


def fill(rgb, known, sigma=5.):
    """Garde les pixels connus et prolonge leurs couleurs ailleurs, adoucies."""
    out = np.where(known[..., None], rgb, nearest(rgb, known)).astype(np.uint8)
    return np.where(known[..., None], rgb, cv2.GaussianBlur(out, (0, 0), sigma)).astype(np.uint8)


def ellipse(center, axes, angle, shape):
    m = np.zeros(shape, np.uint8)
    cv2.ellipse(m, center, axes, angle, 0, 360, 255, -1)
    return m > 0


def line(points, width, shape):
    m = np.zeros(shape, np.uint8)
    cv2.polylines(m, [np.round(np.array(points, float) * 16).astype(np.int32)], False, 255, width, cv2.LINE_AA, 4)
    return m.astype(np.float32) / 255


def paint(img, points, color, width, clip=None):
    """Trait ajouté sur un calque (r, g, b, alpha de 0 à 1)."""
    a = line(points, width, img.shape[:2]) * (1 if clip is None else clip)
    img[..., :3] = img[..., :3] * (1 - a[..., None]) + np.float32(color) * a[..., None]


def load(path):
    img = np.zeros((*np.asarray(Image.open(path)).shape[:2], 4), np.uint8)
    cut = np.asarray(cutout(Image.open(path)))
    img[3:-3, 3:-3] = cut
    return img


def unstain(img, threshold=45):
    """Ôte les restes de magenta : les trous deviennent transparents, les reflets prennent la couleur voisine."""
    rgb, alpha = img[..., :3].astype(int), img[..., 3] / 255.
    pink = (np.minimum(rgb[..., 0], rgb[..., 2]) - rgb[..., 1] > threshold) & (alpha > 0)
    _, lab, stats, _ = cv2.connectedComponentsWithStats(pink.astype(np.uint8))
    holes = np.isin(lab, [i for i in range(1, len(stats)) if stats[i, 4] > 45])
    near = grow(pink, 2)
    colors = np.where(near[..., None], nearest(img[..., :3], ~near & (alpha > .95)), img[..., :3]).astype(np.uint8)
    return colors, np.where(grow(holes, 1), 0, alpha).astype(np.float32)


# ───────────── Modèle ─────────────

def model(source):
    rgb, alpha = unstain(load(source / "modele.png"))
    shape, visible = alpha.shape, alpha > 0
    raw = np.where(visible[..., None], rgb, np.uint8([255, 0, 255])).astype(np.uint8)
    smooth = cv2.bilateralFilter(raw, 5, 30, 3)

    eye = ellipse(EYE[:2], (EYE[2], EYE[2]), 0, shape)
    wide = np.max([line(w, 15, shape) for w in CORD_WAYS], 0) > .5
    thin = np.max([line(w, 6, shape) for w in CORD_WAYS], 0) > .5
    c = rgb.astype(int)
    cords = visible & ~eye & wide & ((c[..., 2] - c[..., 0] > 70) | thin)
    masks = {"eye": eye, "cords": cords}
    taken = eye | cords
    outlines = {"head": [FACE], "hair": [HAIR], "hair_back": BACK_HAIR, "collar": [COLLAR], "arm_l": [ARM_L], "torso": [NECK, TORSO], "arm_r": [ARM_R], "skirt": [SKIRT]}
    for name, polygons in outlines.items():
        m = np.zeros(shape, bool)
        for p in polygons:
            m |= poly(p, shape)
        m = snap(m, smooth) & visible & ~taken
        masks[name] = m
        taken |= m
    rows, cols = np.mgrid[:shape[0], :shape[1]]
    rest = visible & ~taken
    masks["hat"] = rest & (rows < 335) & ~((rows > 245) & (cols < 345))
    masks["leg_l"] = rest & (rows > 985) & (cols < 480)
    masks["leg_r"] = rest & (rows > 975) & (cols >= 480)

    # Les miettes laissées entre deux contours rejoignent la partie voisine qui peut avoir leur couleur.
    warm = (c[..., 0] > 170) & (c[..., 0] - c[..., 2] > 100) & (c[..., 1] > 80)
    leafy = (c[..., 1] - c[..., 0] > 14) & (c[..., 1] - c[..., 2] > 8)
    banned = {name: (warm & (name not in ("torso", "arm_l", "arm_r", "hat"))) | (leafy & (name not in ("skirt", "hair", "hair_back"))) for name in masks}
    flesh = (c[..., 0] > 185) & (c[..., 1] > 100) & (c[..., 2] > 95) & (c[..., 0] - c[..., 2] > 14)
    night = (c[..., 2] >= c[..., 1]) & (rgb.max(-1) < 105)
    for name in ("collar", "hat", "skirt", "cords"):
        banned[name] |= flesh
    for name in ("hair", "hair_back", "head"):
        banned[name] |= night & (rows < 340)
    banned["eye"] = np.zeros(shape, bool)
    banned["head"] = (leafy | night) & (rows > 300)
    cores = {}
    for name, m in masks.items():
        m = m & ~banned[name]
        _, lab, stats, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), connectivity=4)
        cores[name] = np.isin(lab, [i for i in range(1, len(stats)) if stats[i, 4] > (20 if name == "cords" else 250)])
    gap = np.stack([cv2.distanceTransform((~m).astype(np.uint8), cv2.DIST_L2, 5) + 30 * banned[name] for name, m in cores.items()])
    owner = np.argmin(gap, 0)
    part = {name: visible & (owner == i) for i, name in enumerate(cores)}

    layers = {}
    def backed(name, extra=None, seam=3, sigma=5., drop=None, source=None):
        """Partie visible, plus la zone cachée « extra » comblée avec ses couleurs. drop : pixels visibles à recouvrir aussi."""
        m = part[name]
        extra = np.zeros(shape, bool) if extra is None else extra & ~m
        edge = grow(extra, seam) & m & grow(visible & ~m, seam)          # trait commun : il appartient à la partie de devant
        if drop is not None:
            edge |= drop & m
        known = m & ~edge & (alpha > .95)
        base = fill(rgb, known if source is None else known & source, sigma)
        colors = np.where((m & ~edge)[..., None], rgb, base).astype(np.float32)
        inner = soften(m | extra, .7)
        a = np.where(extra | edge, inner, alpha * np.where(grow(visible & ~m, 1), inner, m))
        # Sous le bord adouci de la partie de devant, celle-ci continue un peu : le fond ne perce pas entre les deux.
        below = grow(m, 3) & visible & ~m & ~extra & np.any([part[n] for n in ORDER[ORDER.index(name) + 1:] if n in part] or [~visible], 0)
        colors = np.where(below[..., None], nearest(rgb, m & (alpha > .95)), colors).astype(np.float32)
        hem = grow(below, 2) & m & ~extra
        a = np.where(below | hem, np.maximum(a, soften(m | extra | below, .7) * np.where(alpha > .95, 1, alpha)), a)
        layers[name] = np.dstack([colors, a]).astype(np.float32)
        return layers[name], extra | edge

    def rim(img, zone, points, color, width=5):
        paint(img, points, color, width, soften(zone, .8))

    yellow = (c[..., 0] > 225) & (c[..., 1] > 185) & (c[..., 2] < 110)
    green = (c[..., 1] > 125) & (c[..., 0] < 100)
    skin = (c[..., 0] > 240) & (c[..., 1] > 215) & (c[..., 2] > 180)

    # Le fond de l'aile du chapeau continue derrière la tête.
    backed("hat", poly([(300, 130), (290, 180), (318, 226), (352, 250), (400, 280), (470, 308), (560, 326), (650, 322), (680, 305), (682, 260), (600, 160), (480, 110), (380, 110)], shape), 4, 7., None, ~leafy & (rgb.max(-1) < 90))
    # Nuque : les mèches arrière se rejoignent derrière le visage et le cou.
    img, zone = backed("hair_back", poly([(356, 262), (420, 190), (580, 190), (612, 250), (616, 320), (575, 366), (400, 368), (352, 350)], shape), 3, 9.)
    deep = poly([(395, 200), (610, 200), (600, 380), (400, 380)], shape) & zone
    img[..., :3] += (np.float32((62, 106, 82)) - img[..., :3]) * soften(deep, 9)[..., None] * zone[..., None]

    # Crâne : front sous la frange, joue sous la mèche ; les yeux et la bouche dessinés laissent place aux expressions.
    skull = poly([(430, 215), (455, 180), (520, 165), (566, 200), (574, 262), (570, 283), (530, 300), (470, 330), (440, 306), (430, 262)], shape)
    old = poly([(440, 150), (580, 150), (580, 290), (562, 299), (535, 299), (515, 284), (500, 281), (475, 281), (455, 268)], shape) | poly(SMILE, shape) | grow(poly(SMILE, shape), 2)
    img, zone = backed("head", skull, 2, 4., old, skin)
    smile = np.dstack([rgb.astype(np.float32), soften(poly(SMILE, shape), 1.)])
    layers["mouth_smile"] = smile
    backed("hair", None)

    # Col : il passe sous les mèches ; cou : il monte sous le menton.
    backed("collar", poly([(372, 388), (408, 352), (432, 356), (445, 385), (420, 395)], shape), 2, 4., None, night)
    throat = poly([(436, 350), (448, 300), (500, 300), (499, 344), (486, 357), (486, 408), (470, 404), (440, 384)], shape)
    chest = poly([(385, 405), (480, 385), (585, 400), (586, 440), (580, 500), (572, 545), (603, 611), (570, 635), (500, 660), (455, 679), (400, 660), (386, 640), (384, 540), (380, 450)], shape)
    img, zone = backed("torso", throat | chest, 3, 7., None, yellow | skin | (c[..., 0] > 190) & (rows < 410))
    blouse = soften(zone & (rows > 408) & ~throat, 3)[..., None] * zone[..., None]
    img[..., :3] += (np.float32(YELLOW) - img[..., :3]) * blouse * .6
    shade = soften(throat & (rows < 352), 2)[..., None] * zone[..., None]
    img[..., :3] += (np.float32(SKIN_DARK) - img[..., :3]) * shade
    rim(img, zone, [(383, 430), (385, 540), (387, 640), (402, 660)], YELLOW_EDGE, 6)
    rim(img, zone, [(404, 560), (402, 610), (400, 655)], YELLOW_EDGE, 4)

    img, zone = backed("arm_l", poly([(345, 440), (350, 412), (372, 396), (398, 404), (410, 440), (412, 560), (335, 548), (336, 490)], shape), 2, 4., None, yellow | (rows > 528))
    rim(img, zone, [(337, 490), (341, 440), (352, 413), (372, 397), (398, 405), (408, 440), (411, 480)], YELLOW_EDGE, 5)
    root = poly([(600, 480), (592, 410), (570, 396), (545, 410), (536, 470), (540, 560), (560, 605), (575, 650), (603, 640), (625, 560)], shape)
    img, zone = backed("arm_r", root, 3, 6., None, yellow | (c[..., 2] > 60) & (rows > 480))
    sleeve = soften(zone & (cols < 600), 2)[..., None] * zone[..., None]
    img[..., :3] += (np.float32(YELLOW) - img[..., :3]) * sleeve
    rim(img, zone, [(593, 412), (571, 397), (546, 410), (537, 470), (541, 560), (561, 605), (576, 650)], YELLOW_EDGE, 5)

    # Mains à part, rigides : dans le même maillage que la manche, un poignet plié déchirerait la paume.
    for name, box, inside in (("l", (700, 870, 90, 275), poly([(197, 722), (275, 722), (282, 800), (240, 870), (194, 870)], shape)), ("r", (735, 900, 700, 860), None)):
        sleeve = layers["arm_" + name]
        m = part["arm_" + name] & flesh & (rows > box[0]) & (rows < box[1]) & (cols > box[2]) & (cols < box[3])
        _, lab, stats, _ = cv2.connectedComponentsWithStats(grow(grow(m, 2), -2).astype(np.uint8), connectivity=4)
        m = grow(lab == 1 + np.argmax(stats[1:, 4]), 1) & part["arm_" + name]
        colors, soft = np.where(m[..., None], rgb, nearest(rgb, grow(m, -2))).astype(np.float32), soften(m, .7)
        if inside is None:                          # la main droite sort de dessous le volant : elle se prolonge dans la manche
            pale = nearest(rgb, grow(m, -4)).min(-1) > 165          # le bord sombre de la paume ferait une tache sous le volant
            under = m | grow(m, 24) & part["arm_r"] & (sleeve[..., 3] > .9) & pale
            wrist = grow(under & ~m, 3)
            colors = np.where(wrist[..., None], nearest(rgb, grow(m, -4)), colors).astype(np.float32)
            layers["hand_r"] = np.dstack([colors, np.where(wrist, soften(under, 1.), sleeve[..., 3] * soft)])
            cuff = grow(grow(part["arm_r"] & ~m, -3), 4) & ~m          # sans le fil de contour qui borde les doigts
            sleeve[..., 3] = np.where(grow(m, 5), sleeve[..., 3] * soften(cuff, .7), sleeve[..., 3])
        else:                                       # la gauche est posée devant la doublure sombre
            layers["hand_l"] = np.dstack([colors, sleeve[..., 3] * soft])
            sleeve[..., :3] = np.where(grow(m, 2)[..., None], np.float32((27, 19, 50)), sleeve[..., :3])
            sleeve[..., 3] = np.where(grow(m, 2), soften(inside & grow(m, 2) | part["arm_l"] & ~grow(m, 2), .8), sleeve[..., 3])

    waist = poly([(392, 690), (404, 620), (560, 610), (582, 650), (612, 730), (660, 830), (684, 884), (640, 860), (600, 900), (300, 960), (248, 968), (292, 880), (340, 790), (375, 720)], shape)
    img, zone = backed("skirt", waist, 4, 9., None, green)
    rim(img, zone, [(404, 620), (392, 690), (374, 722), (340, 790), (292, 880), (250, 966)], GREEN_EDGE, 7)
    rim(img, zone, [(560, 610), (582, 650), (612, 730), (660, 830), (684, 884)], GREEN_EDGE, 7)

    for name, thigh, left in (("leg_l", [(336, 1056), (366, 950), (388, 860), (500, 860), (478, 950), (435, 1052)], [(329, 1080), (341, 1042), (368, 950), (390, 860)]),
                                     ("leg_r", [(512, 1032), (498, 950), (484, 860), (590, 860), (598, 940), (603, 996)], [(516, 1040), (511, 1020), (498, 950), (484, 860)])):
        hem = (rows < 1052) if name == "leg_l" else (rows + .33 * cols < 1204)      # l'ombre de l'ourlet resterait sur la cuisse
        img, zone = backed(name, poly(thigh, shape), 3, 4., hem & part[name], skin)
        tone = np.median(rgb[part[name] & skin & (rows < 1200)], 0)
        img[..., :3] += (tone - img[..., :3]) * (soften(zone, 3) * zone)[..., None]
        rim(img, zone, left, SKIN_DARK, 9)

    # Cordons et œil passent devant tout le buste.
    backed("cords")
    backed("eye")
    return layers


def faces(source):
    """Expressions : seuls les yeux, les sourcils et les bouches de visages.png, dans le repère de modele.png."""
    img = load(source / "visages.png")
    rgb = np.where(img[..., 3:] > 0, img[..., :3], 90).astype(np.uint8)
    size = (1024, 1600)
    whole = {name: cv2.warpAffine(rgb, np.float32(m), size, flags=cv2.INTER_AREA) for name, m in TO_MODEL.items()}
    shape = size[::-1]
    layers = {}
    for name, polygons in EYES.items():
        m = np.zeros(shape, bool)
        for p in polygons:
            m |= poly(p, shape)
        layers[f"eyes_{name}"] = np.dstack([whole[name].astype(np.float32), soften(m, .7)])
    for name, (head, p) in MOUTHS.items():
        layers[f"mouth_{name}"] = np.dstack([whole[head].astype(np.float32), soften(poly(p, shape), .7)])
    return layers


# ───────────── Feu de camp, orbe et traînée ─────────────

# Passage de modele.png à feu_de_camp.png, obtenu par les deux yeux : la paupière fermée de visages.png y sert au clignement.
TO_CAMP = [[1.16, -.03, 21.], [0., 1.16, 36.]]
CAMP_EYES = [[(543, 343), (556, 326), (574, 318), (592, 320), (600, 330), (598, 358), (584, 366), (564, 364), (551, 358)],
             [(638, 350), (644, 338), (660, 334), (678, 340), (672, 352), (666, 374), (650, 376), (642, 368)]]


def camp(source):
    """Koishi assise, d'un seul tenant (model_rig.py la déforme), et ses paupières closes."""
    img = load(source / "feu_de_camp.png")
    colors, alpha = unstain(img)
    shape = alpha.shape
    eyes = np.zeros(shape, bool)
    for p in CAMP_EYES:
        eyes |= poly(p, shape)
    skin = (colors[..., 0] > 225) & (colors[..., 1] > 165) & (colors[..., 2] > 130) & (colors[..., 2] < 215)
    bare = fill(colors, skin & ~grow(eyes, 3), 4.).astype(np.float32)
    lids = faces(source)["eyes_closed"]
    size = shape[::-1]
    ink = cv2.warpAffine(lids, np.float32(TO_CAMP), size, flags=cv2.INTER_LINEAR)
    brow = poly([(530, 290), (700, 300), (700, 330), (530, 316)], shape)            # ses sourcils sont déjà dans l'image
    a = ink[..., 3:] * ~brow[..., None]
    return {"camp": np.dstack([colors.astype(np.float32), alpha]),
            "camp_blink": np.dstack([bare * (1 - a) + ink[..., :3] * a, np.maximum(soften(eyes, 1.2), a[..., 0])])}


def orb(source):
    """L'anneau de ronces, qui tourne, et le verre avec sa rose, qui reste droit. Le verre passe sous l'anneau."""
    img = load(source / "energie.png")
    colors, alpha = unstain(img)
    shape = alpha.shape
    bright = (colors[..., 1] > 150) & (colors[..., 1].astype(int) - colors[..., 2] > 25) & ellipse((508, 515), (325, 325), 0, shape)
    _, lab, stats, _ = cv2.connectedComponentsWithStats(cv2.morphologyEx(bright.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)))
    glass = cv2.morphologyEx((lab == 1 + np.argmax(stats[1:, 4])).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((25, 25), np.uint8)) > 0
    inner = ellipse((508, 515), (345, 345), 0, shape)
    ring = np.dstack([fill(colors, ~grow(glass, 2), 1.).astype(np.float32), alpha * (1 - soften(glass, 1.2))])
    return {"orb_glass": np.dstack([fill(colors, grow(bright & glass, -4), 6.).astype(np.float32), soften(inner, 1.)]), "orb_ring": ring}


def heart(size=96):
    """Le coeur de ses cordons, pour la traînée de carte."""
    t = np.linspace(0, 2 * np.pi, 80)
    x, y = 16 * np.sin(t) ** 3, -(13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t))
    points = [(size / 2 + a * size / 40, size / 2 + b * size / 40) for a, b in zip(x, y)]
    return np.dstack([np.full((size, size, 3), 255, np.float32), line(points, 9, (size, size))])


# ───────────── Écriture ─────────────

def save(name, img, meta, texel=TEXEL):
    """img : couleurs et alpha de 0 à 1. Rognée avec une marge, réduite, et sa place notée dans le repère de la source."""
    ys, xs = np.nonzero(img[..., 3] > .02)
    step = round(1 / texel)
    l, t = (xs.min() - PAD) // step * step, (ys.min() - PAD) // step * step
    w, h = -(-(xs.max() + PAD - l) // step) * step, -(-(ys.max() + PAD - t) // step) * step
    a = np.zeros((h, w, 4), np.float32)
    part = img[max(t, 0):t + h, max(l, 0):l + w]
    a[max(-t, 0):max(-t, 0) + part.shape[0], max(-l, 0):max(-l, 0) + part.shape[1]] = part
    a[..., :3] *= a[..., 3:]
    a = cv2.resize(a, (w // step, h // step), interpolation=cv2.INTER_AREA)
    flat = np.clip(a[..., :3] / np.maximum(a[..., 3:], 1e-3), 0, 255).astype(np.uint8)
    a8 = np.clip(np.round(a[..., 3] * 255), 0, 255).astype(np.uint8)
    flat = np.where(a8[..., None] > 60, flat, nearest(flat, a8 > 60))      # pas de frange sombre au filtrage
    Image.fromarray(np.dstack([flat, a8]).astype(np.uint8), "RGBA").save(OUT / f"{name}.png", optimize=True)
    meta["layers"][name.removeprefix("rig_")] = [int(l), int(t), int(w), int(h)]


ORDER = ["hat", "hair_back", "leg_l", "leg_r", "skirt", "hand_r", "arm_r", "torso", "arm_l", "hand_l", "collar", "cords", "eye", "head", "hair"]


def sheet(layers):
    """Contrôle : assemblage au repos avec chaque expression, et calques séparés (build/)."""
    build = ROOT / "build"
    build.mkdir(exist_ok=True)
    back = np.float32([150, 150, 150])
    def stack(names, base=None):
        out = np.broadcast_to(back, (1600, 1024, 3)).copy() if base is None else base.copy()
        for n in names:
            a = np.clip(layers[n][..., 3:], 0, 1)
            out = out * (1 - a) + layers[n][..., :3] * a
        return out
    rest = stack(ORDER)
    Image.fromarray(np.clip(stack(["eyes_open", "mouth_smile"], rest), 0, 255).astype(np.uint8)).save(build / "rig_rest.png")
    looks = [stack([f"eyes_{e}", f"mouth_{m}"], rest)[130:380, 380:640] for e, m in (("open", "smile"), ("half", "smile"), ("closed", "flat"), ("hurt", "hurt"), ("angry", "open"), ("grit", "grit"))]
    grid = np.concatenate([np.concatenate(looks[:3], 1), np.concatenate(looks[3:], 1)])
    Image.fromarray(np.clip(cv2.resize(grid, None, fx=2, fy=2, interpolation=cv2.INTER_CUBIC), 0, 255).astype(np.uint8)).save(build / "rig_faces.png")
    tiles = [cv2.resize(stack([n]), (307, 480), interpolation=cv2.INTER_AREA) for n in ORDER]
    tiles += [np.broadcast_to(back, (480, 307, 3))] * (16 - len(tiles))
    Image.fromarray(np.clip(np.concatenate([np.concatenate(tiles[:8], 1), np.concatenate(tiles[8:], 1)]), 0, 255).astype(np.uint8)).save(build / "rig_layers.png")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    source = Path(sys.argv[1])
    layers = {**model(source), **faces(source)}
    OUT.mkdir(parents=True, exist_ok=True)
    meta = {"layers": {}, "texel": TEXEL}
    for name, img in layers.items():
        save(f"rig_{name}", img, meta)
    for name, img in camp(source).items():
        save(name, img, meta)
    for name, img in orb(source).items():
        save(name, img, meta, .25)
    save("trail_heart", heart(), meta)
    sheet(layers)
    (ROOT / "mod/art").mkdir(exist_ok=True)
    (ROOT / "mod/art/koishi_rig.json").write_text(json.dumps(meta, indent=1) + "\n")


if __name__ == "__main__":
    main()
