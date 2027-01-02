"""Refait la transparence d'un personnage fourni sur fond uni, depuis les couleurs gardées sous la transparence du fichier.

Le fond est suivi depuis les bords de l'image, puis le liseré blanc qui entoure le personnage : le blanc des vêtements, à peine
plus sombre que le liseré, reste. Les couleurs du personnage ne changent pas.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

AROUND = np.ones((3, 3), bool)
RIM_WIDTH = 18   # au-delà, un trait blanc relié au liseré appartient au dessin


def flood(seeds, allowed, steps=0):
    return ndimage.binary_dilation(seeds & allowed, AROUND, iterations=steps, mask=allowed)


def outside(rgb, alpha):
    edge = np.median(np.concatenate([rgb[:, :4], rgb[:, -4:]], axis=1), axis=1)   # le fond varie de haut en bas
    near = np.abs(rgb - ndimage.median_filter(edge, (9, 1))[:, None]).max(axis=2)
    grey = (np.abs(rgb[..., 1] - rgb[..., 0] - 14) < 5) & (np.abs(rgb[..., 1] - rgb[..., 2] - 2) < 5) & (rgb[..., 0] > 105)
    shadow = grey & (np.arange(len(rgb)) > .87 * len(rgb))[:, None]   # l'ombre au sol, et son passage au fond
    plain = (near < 9) | shadow
    white = rgb.min(axis=2) >= 241

    border = np.zeros(plain.shape, bool)
    border[[0, -1]] = border[:, [0, -1]] = True
    found = flood(border, plain)
    # Un jour fermé (sous le bras) ne touche pas le bord : il a la couleur du fond, et l'ancien détourage l'avait vidé.
    labels, count = ndimage.label(plain & ~found)
    sizes = ndimage.sum_labels(plain, labels, range(1, count + 1))
    kept = ndimage.mean(alpha, labels, range(1, count + 1))
    found |= np.isin(labels, 1 + np.flatnonzero((sizes > 200) & (kept < 40)))
    found = flood(found, found | (rgb.min(axis=2) >= 205), 2)
    return flood(found, found | white, RIM_WIDTH)


def cut(image: Image.Image) -> Image.Image:
    data = np.asarray(image.convert("RGBA"))
    figure = ~outside(data[..., :3].astype(int), data[..., 3])
    labels, count = ndimage.label(figure, AROUND)
    figure = labels == 1 + np.argmax(ndimage.sum_labels(figure, labels, range(1, count + 1)))
    figure = ndimage.binary_erosion(figure, AROUND, border_value=1)   # le dernier pixel est mêlé au liseré
    alpha = np.minimum(figure, ndimage.gaussian_filter(figure.astype(float), .7, mode="nearest") * 1.15)
    return bleed(Image.fromarray(np.dstack([data[..., :3], np.uint8(255 * np.clip(alpha, 0, 1))]), "RGBA"))


def bleed(image: Image.Image) -> Image.Image:
    """Sous la transparence, la couleur du bord : le jeu la mélange au bord quand il redimensionne l'image."""
    data = np.array(image)
    nearest = ndimage.distance_transform_edt(data[..., 3] == 0, return_distances=False, return_indices=True)
    data[..., :3] = data[..., :3][tuple(nearest)]
    return Image.fromarray(data, "RGBA")
