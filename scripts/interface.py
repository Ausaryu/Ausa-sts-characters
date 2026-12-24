#!/usr/bin/env python3
"""Interface et effets « feuille d'érable » de Momiji (Pillow) : compteur et icônes d'énergie, traînée des cartes, transition, images d'effets.

La feuille et le bouclier viennent de mod/art/pack/character_icon_momiji.png ; le reste (anneau, bois, lumières) est calculé.
Sorties : mod/Momiji/{images/maple,images/vfx,scenes,materials}.
"""
import math
import random
from functools import cache

from PIL import Image, ImageChops, ImageDraw, ImageFilter

from character_art import PACK, ROOT, fit, solid_box

MOD, RES = ROOT / "mod/Momiji", "res://Momiji"
OUT, VFX = MOD / "images/maple", MOD / "images/vfx"
ORB, RADIUS = 256, 100                  # image de 256 px affichée à 128 ; rayon du bois, sous l'anneau
SS = 4                                  # suréchantillonnage


def polar(c, r, a):
    return c + r * math.cos(a), c + r * math.sin(a)


def disc(size, radius, blur=1.0):
    big = Image.new("L", (size * 4, size * 4))
    c, r = size * 2, radius * 4
    ImageDraw.Draw(big).ellipse((c - r, c - r, c + r, c + r), fill=255)
    return big.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))


@cache
def leaf_source():
    """La feuille rouge du bouclier, détourée sur sa couleur, remise à la verticale."""
    img = Image.open(PACK / "character_icon_momiji.png").convert("RGBA").crop((270, 280, 915, 912))
    mask = Image.new("L", img.size)
    mask.putdata([255 if p[3] > 200 and p[0] > 95 and p[0] > p[1] * 2.1 and p[0] > p[2] * 1.9 else 0 for p in img.get_flattened_data()])
    mask = mask.filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(1))
    leaf = Image.new("RGBA", img.size, (170, 26, 28, 0))
    leaf.paste(img.convert("RGB"), (0, 0), mask)
    leaf.putalpha(mask)
    leaf = leaf.rotate(14, Image.BICUBIC, expand=True)
    return leaf.crop(solid_box(leaf))


def leaf(size, angle=0, margin=1):
    return fit(leaf_source().rotate(angle, Image.BICUBIC, expand=True), size, margin)


def lit(img, color):
    """Forme blanche → forme de cette couleur."""
    out = Image.new("RGBA", img.size, color)
    out.putalpha(img)
    return out


def glow(size, color, power=2.0):
    alpha = Image.radial_gradient("L").point(lambda v: round(255 * max(0, 1 - v / 180) ** power)).resize((size, size), Image.BICUBIC)
    return lit(alpha, color)


# ───────────── Compteur d'énergie ─────────────

def wood():
    """Disque de planches sombres, comme le bouclier, avec une braise au centre."""
    rng, img = random.Random(3), Image.new("RGB", (ORB, ORB))
    draw, x = ImageDraw.Draw(img), 20
    while x < ORB - 20:
        w, tone = rng.randint(30, 42), rng.randint(-7, 9)
        draw.rectangle((x, 0, x + w, ORB), fill=(58 + tone, 42 + tone, 44 + tone))
        for _ in range(9):
            gx, d = x + rng.uniform(3, w - 3), rng.randint(-12, 10)
            draw.line([(gx + 2 * math.sin(y / 30 + gx), y) for y in range(0, ORB, 8)], fill=(56 + tone + d, 40 + tone + d, 42 + tone + d))
        draw.line((x, 0, x, ORB), fill=(24, 15, 18), width=3)
        draw.line((x + 3, 0, x + 3, ORB), fill=(86, 64, 62), width=1)
        x += w
    img = img.rotate(-14, Image.BICUBIC, fillcolor=(40, 28, 32))
    img = Image.composite(img, Image.new("RGB", img.size, (22, 10, 14)), disc(ORB, RADIUS * .74, 22).point(lambda v: 90 + v * 165 // 255))
    ember = Image.new("RGB", img.size, (176, 40, 26))
    img = Image.composite(ember, img, disc(ORB, 44, 24).point(lambda v: v * 3 // 5)).convert("RGBA")
    img.putalpha(disc(ORB, RADIUS))
    return img


def leaf_ring(seed, count, sizes, spread):
    """Couronne de feuilles ; le centre reste dégagé pour le chiffre."""
    rng, layer = random.Random(seed), Image.new("RGBA", (ORB, ORB))
    for i in range(count):
        x, y = polar(ORB / 2, RADIUS * rng.uniform(*spread), (i + rng.uniform(-.22, .22)) * math.tau / count)
        s = rng.choice(sizes)
        sprite = leaf(s, rng.uniform(0, 360))
        layer.alpha_composite(lit(sprite.getchannel("A").filter(ImageFilter.GaussianBlur(1.6)), (18, 6, 8, 255)), (round(x - s / 2) + 2, round(y - s / 2) + 3))
        layer.alpha_composite(sprite, (round(x - s / 2), round(y - s / 2)))
    return layer


def bronze_ring():
    """Anneau de bronze à facettes et quatre rivets, éclairé d'en haut à gauche."""
    n = ORB * SS
    img, c, rng = Image.new("RGBA", (n, n)), n / 2, random.Random(11)
    draw = ImageDraw.Draw(img)

    def shade(a, tilt, jitter=0.):
        light = .5 + .5 * math.cos(a - math.radians(232)) * tilt + jitter
        dark, mid, bright = (82, 40, 26), (176, 104, 58), (246, 190, 122)
        lo, hi, t = (dark, mid, light * 2) if light < .5 else (mid, bright, light * 2 - 1)
        return tuple(round(p + (q - p) * min(max(t, 0), 1)) for p, q in zip(lo, hi))

    draw.ellipse([c - 126 * SS] * 2 + [c + 126 * SS] * 2, fill=(46, 20, 18))
    facets = 44
    for i in range(facets):
        a, b = i * math.tau / facets, (i + 1) * math.tau / facets + .004
        j = rng.uniform(-.1, .1)
        for r0, r1, tilt in ((112, 122, 1), (102, 113, -.75)):
            draw.polygon([polar(c, r * SS, t) for r, t in ((r0, a), (r1, a), (r1, b), (r0, b))], fill=shade((a + b) / 2, tilt, j))
    draw.ellipse([c - 103 * SS] * 2 + [c + 103 * SS] * 2, fill=(46, 20, 18))
    for k in range(4):
        x, y = polar(c, 112 * SS, math.radians(45 + 90 * k))
        r = 14 * SS
        draw.polygon([(x, y - r - 4 * SS), (x + r + 4 * SS, y), (x, y + r + 4 * SS), (x - r - 4 * SS, y)], fill=(46, 20, 18))
        for (ax, ay), (bx, by), color in (((0, -r), (-r, 0), (255, 214, 150)), ((0, -r), (r, 0), (214, 142, 84)),
                                          ((-r, 0), (0, r), (178, 104, 58)), ((r, 0), (0, r), (112, 58, 36))):
            draw.polygon([(x, y), (x + ax, y + ay), (x + bx, y + by)], fill=color)
    hole = Image.new("L", (n, n), 255)
    ImageDraw.Draw(hole).ellipse([c - 98 * SS] * 2 + [c + 98 * SS] * 2, fill=0)
    img.putalpha(ImageChops.multiply(img.getchannel("A"), hole))
    return img.resize((ORB, ORB), Image.LANCZOS)


def glass():
    shine = ImageChops.subtract(disc(ORB, RADIUS - 6, 2), ImageChops.offset(disc(ORB, RADIUS - 2, 7), 8, 12))
    return lit(shine.point(lambda v: v * 2 // 5), (255, 222, 190, 255))


def energy_icons(ring):
    """Icône de coût des cartes (74 px) et icône dans les textes (24 px)."""
    orb = wood()
    big = leaf(168, 0)
    orb.alpha_composite(lit(big.getchannel("A").filter(ImageFilter.GaussianBlur(4)), (14, 4, 6, 255)), (46, 49))
    orb.alpha_composite(Image.blend(big, lit(big.getchannel("A"), (60, 10, 14, 255)), .35), (44, 44))   # assombrie : le chiffre reste lisible
    orb.alpha_composite(ring)
    orb.crop(orb.getbbox()).resize((74, 74), Image.LANCZOS).save(OUT / "energy_big.png")
    small = Image.new("RGBA", (192, 192))
    draw = ImageDraw.Draw(small)
    for r, color in ((92, (46, 20, 18)), (80, (222, 150, 88)), (64, (52, 26, 28))):
        draw.ellipse((96 - r, 96 - r, 96 + r, 96 + r), fill=color)
    small.alpha_composite(leaf(128), (32, 32))
    small.resize((24, 24), Image.LANCZOS).save(OUT / "energy_text.png")


# ───────────── Transition ─────────────

def transition():
    """Masque de transition : le blanc est couvert en premier. Un vent de feuilles balaie l'écran de gauche à droite."""
    w, h, rng = 1280, 600, random.Random(9)
    mask = Image.new("L", (w, h))
    mask.putdata([round(178 * min(max(1 - (x + 70 * math.sin(y * .011 + x * .004)) / w, 0), 1)) + 12 for y in range(h) for x in range(w)])
    for _ in range(120):
        s = rng.randint(60, 190)
        shape = leaf(s, rng.uniform(0, 360)).getchannel("A")
        x, y = rng.randint(-s // 2, w - s // 2), rng.randint(-s // 2, h - s // 2)
        level = mask.getpixel((min(max(x + s // 2, 0), w - 1), min(max(y + s // 2, 0), h - 1)))
        soft = shape.filter(ImageFilter.GaussianBlur(s / 14))
        ramp = soft.point(lambda v, top=min(level + 62, 255): v * top // 255)       # chaque feuille s'ouvre depuis son centre
        box = (x, y, x + s, y + s)
        mask.paste(ImageChops.lighter(mask.crop(box), ramp), box, shape)
    low, high = mask.getextrema()
    mask = mask.point(lambda v: (v - low) * 255 // (high - low))
    mask.resize((2560, 1200), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1)).convert("RGB").save(OUT / "transition.png")
    (MOD / "materials").mkdir(exist_ok=True)
    (MOD / "materials/momiji_transition.tres").write_text(f'''[gd_resource type="ShaderMaterial" load_steps=3 format=3]

[ext_resource type="Texture2D" path="{RES}/images/maple/transition.png" id="mask"]

[sub_resource type="Shader" id="shader"]
code = "shader_type canvas_item;

uniform sampler2D mask;
uniform float threshold : hint_range(0, 1);

void fragment() {{
    float wind = mix(-0.08, 1.08, threshold);
    float order = 1.0 - texture(mask, UV).r;
    COLOR.a = smoothstep(order - 0.02, order + 0.02, wind);
}}
"

[resource]
resource_local_to_scene = true
shader = SubResource("shader")
shader_parameter/threshold = 0.0
shader_parameter/mask = ExtResource("mask")
''')


# ───────────── Scènes ─────────────

FULL = ("anchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\ngrow_horizontal = 2\ngrow_vertical = 2\n"
        "pivot_offset = Vector2(64, 64)\nmouse_filter = 2\n")
ADD = '[sub_resource type="CanvasItemMaterial" id="add"]\nblend_mode = 1\n'


def write_scene(name, resources, subs, body):
    ext = "".join(f'[ext_resource type="{kind}" path="{path}" id="{key}"]\n' for key, kind, path in resources)
    (MOD / "scenes" / name).write_text(f"[gd_scene format=3]\n\n{ext}\n" + "\n".join(subs) + "\n" + body)


def counter_scene():
    def layer(n, parent):
        return (f'[node name="{n}" type="TextureRect" parent="{parent}"]\nlayout_mode = 1\n{FULL}'
                f'texture = ExtResource("{n}")\nexpand_mode = 1\nstretch_mode = 5\n\n')

    def group(n, parent):
        return f'[node name="{n}" type="Control" parent="{parent}"]\nunique_name_in_owner = true\nlayout_mode = 1\n{FULL}\n'

    def curve(key, points):
        data = ", ".join(f"Vector2({x}, {y}), 0.0, 0.0, 0, 0" for x, y in points)
        return (f'[sub_resource type="Curve" id="{key}_c"]\n_data = [{data}]\npoint_count = {len(points)}\n\n'
                f'[sub_resource type="CurveTexture" id="{key}"]\ncurve = SubResource("{key}_c")\n')

    def particles(n, parent, amount, life, process, texture, extra=""):
        return (f'[node name="{n}" type="GPUParticles2D" parent="{parent}"]\n{extra}emitting = false\namount = {amount}\n'
                f'texture = ExtResource("{texture}")\nlifetime = {life}\none_shot = true\nexplosiveness = 1.0\nprocess_material = SubResource("{process}")\n\n')

    subs = [ADD, curve("fade", ((0, 1), (.6, .9), (1, 0))), curve("grow", ((0, .3), (1, 1))),
            '[sub_resource type="ParticleProcessMaterial" id="ember"]\nparticle_flag_disable_z = true\ngravity = Vector3(0, 0, 0)\n'
            'scale_min = 1.0\nscale_max = 1.0\nscale_curve = SubResource("grow")\nalpha_curve = SubResource("fade")\n',
            '[sub_resource type="ParticleProcessMaterial" id="gust"]\nparticle_flag_disable_z = true\nemission_shape = 1\n'
            'emission_sphere_radius = 34.0\nangle_min = -180.0\nangle_max = 180.0\nangular_velocity_min = -260.0\nangular_velocity_max = 260.0\n'
            'direction = Vector3(0.4, -1, 0)\nspread = 120.0\ninitial_velocity_min = 90.0\ninitial_velocity_max = 250.0\n'
            'gravity = Vector3(60, 170, 0)\ndamping_min = 90.0\ndamping_max = 160.0\nscale_min = 0.3\nscale_max = 0.75\nalpha_curve = SubResource("fade")\n']
    anchor = lambda n: f'[node name="{n}" type="Node2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2(64, 64)\n\n'
    body = ('[node name="MomijiEnergyCounter" type="Control"]\nlayout_mode = 3\nanchors_preset = 0\noffset_right = 128.0\n'
            'offset_bottom = 128.0\npivot_offset = Vector2(64, 64)\n\n'
            + anchor("EnergyVfxBack") + particles("Ember", "EnergyVfxBack", 1, .5, "ember", "glow", 'material = SubResource("add")\n')
            + group("Layers", ".") + layer("wood", "Layers") + group("RotationLayers", "Layers")
            + layer("leaves_1", "Layers/RotationLayers") + layer("leaves_2", "Layers/RotationLayers")
            + layer("glass", "Layers") + layer("ring", "Layers")
            + anchor("EnergyVfxFront") + particles("Leaves", "EnergyVfxFront", 12, .9, "gust", "leaf")
            + '[node name="Label" type="Label" parent="."]\nlayout_mode = 1\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\n'
            'offset_left = 16.0\noffset_top = -29.0\noffset_right = -16.0\noffset_bottom = 29.0\ngrow_horizontal = 2\ngrow_vertical = 2\n'
            'theme_override_colors/font_color = Color(1, 0.964706, 0.886275, 1)\ntheme_override_colors/font_shadow_color = Color(0, 0, 0, 0.19)\n'
            'theme_override_colors/font_outline_color = Color(0.29, 0.06, 0.05, 1)\ntheme_override_constants/shadow_offset_x = 3\n'
            'theme_override_constants/shadow_offset_y = 2\ntheme_override_constants/outline_size = 16\n'
            'theme_override_constants/shadow_outline_size = 16\ntheme_override_fonts/font = ExtResource("font")\n'
            'theme_override_font_sizes/font_size = 36\ntext = "3/3"\nhorizontal_alignment = 1\nvertical_alignment = 1\n')
    images = [(n, "Texture2D", f"{RES}/images/maple/{n}.png") for n in ("wood", "leaves_1", "leaves_2", "glass", "ring", "glow", "leaf")]
    write_scene("momiji_energy_counter.tscn", images + [("font", "FontVariation", "res://themes/kreon_bold_shared.tres")], subs, body)


def trail_scene():
    """Coup de vent d'automne : ruban rouge, cœur doré et feuilles qui tourbillonnent. Scripts et textures de base communs du jeu."""
    game = "res://src/Core/Nodes/Vfx/"
    ext = [("vfx", "Script", game + "NCardTrailVfx.cs"), ("line", "Script", game + "NCardTrail.cs"),
           ("ribbon", "Texture2D", "res://images/packed/vfx/trail.png"), ("ribbon2", "Texture2D", "res://images/packed/vfx/trail2.png"),
           ("card", "Texture2D", "res://images/packed/vfx/small_card_silhouette.png"),
           ("leaf", "Texture2D", f"{RES}/images/maple/leaf.png"), ("glow", "Texture2D", f"{RES}/images/maple/glow.png")]
    gradient = lambda key, offsets, colors: (f'[sub_resource type="Gradient" id="{key}"]\noffsets = PackedFloat32Array({offsets})\n'
                                             f'colors = PackedColorArray({colors})\n')
    subs = [ADD, '[sub_resource type="Curve" id="width"]\n_data = [Vector2(0, 0.05), 0.0, 1.2, 0, 0, Vector2(0.9, 0.95), 0.0, 0.0, 0, 0, '
                 'Vector2(1, 0.7), 0.0, 0.0, 0, 0]\npoint_count = 3\n',
            gradient("tail", "0, 0.3, 0.8", "0, 0, 0, 0, 0.4, 0.3, 0.3, 0.4, 1, 1, 1, 1"),
            gradient("leaf_fade", "0, 0.65, 1", "1, 1, 1, 1, 1, 0.9, 0.8, 0.9, 0.8, 0.5, 0.4, 0"),
            gradient("ember_fade", "0, 1", "0.9, 0.3, 0.12, 0.3, 0.6, 0.1, 0.1, 0")]
    line = lambda n, color, width, tex: (f'[node name="{n}" type="Line2D" parent="Trails"]\nmodulate = Color({color})\n'
        f'material = SubResource("add")\nwidth = {width}\nwidth_curve = SubResource("width")\ngradient = SubResource("tail")\n'
        f'texture = ExtResource("{tex}")\ntexture_mode = 2\njoint_mode = 2\nscript = ExtResource("line")\n\n')
    dots = lambda n, amount, life, tex, ramp, gravity, speed, low, high, turn, extra: (
        f'[node name="{n}" type="CPUParticles2D" parent="Sprites"]\n{extra}amount = {amount}\nlifetime = {life}\n'
        f'randomness = 0.6\nlifetime_randomness = 0.6\nlocal_coords = false\ntexture = ExtResource("{tex}")\nemission_shape = 3\n'
        f'emission_rect_extents = Vector2(26, 32)\ndirection = Vector2(0, -1)\nspread = 180.0\ngravity = Vector2(0, {gravity})\n'
        f'initial_velocity_min = {speed / 3:.1f}\ninitial_velocity_max = {speed}.0\nangular_velocity_min = -{turn}.0\nangular_velocity_max = {turn}.0\n'
        f'angle_min = -180.0\nangle_max = 180.0\nscale_amount_min = {low}\nscale_amount_max = {high}\ncolor_ramp = SubResource("{ramp}")\n\n')
    card = lambda n, color, scale: (f'[node name="{n}" type="Sprite2D" parent="Sprites"]\nmodulate = Color({color})\n'
        f'material = SubResource("add")\nscale = Vector2({scale}, {scale})\ntexture = ExtResource("card")\n\n')
    body = ('[node name="MomijiCardTrail" type="Node2D"]\nshow_behind_parent = true\nscript = ExtResource("vfx")\n\n'
            '[node name="Trails" type="Node2D" parent="."]\n\n'
            + line("OuterTrail", "0.85, 0.16, 0.1, 0.8", "92.0", "ribbon") + line("InnerTrail", "1, 0.72, 0.4, 0.55", "48.0", "ribbon2")
            + '[node name="Sprites" type="Node2D" parent="."]\n\n'
            + dots("Embers", 20, .9, "glow", "ember_fade", 0, 30, .15, .4, 0, 'material = SubResource("add")\n')
            + dots("Leaves", 26, 1.1, "leaf", "leaf_fade", 150, 110, .2, .55, 240, "")
            + card("CardGlow", "0.95, 0.22, 0.12, 0.75", 1.1) + card("CardCore", "1, 0.7, 0.45, 0.5", .9))
    write_scene("momiji_card_trail.tscn", ext, subs, body)


# ───────────── Images des effets de combat ─────────────

def stroke(size, points, width, k=4):
    """Trait effilé aux deux bouts le long d'une courbe (points relatifs à l'image)."""
    img = Image.new("L", (size[0] * k, size[1] * k))
    draw, n = ImageDraw.Draw(img), 160
    (x0, y0), (x1, y1), (x2, y2) = [(x * size[0] * k, y * size[1] * k) for x, y in points]
    spine = []
    for i in range(n + 1):
        t = i / n
        x, y = ((1 - t) ** 2 * a + 2 * t * (1 - t) * b + t * t * c for a, b, c in ((x0, x1, x2), (y0, y1, y2)))
        dx, dy = (2 * (1 - t) * (b - a) + 2 * t * (c - b) for a, b, c in ((x0, x1, x2), (y0, y1, y2)))
        d, r = math.hypot(dx, dy) or 1, width * k / 2 * math.sin(math.pi * t ** .8) ** .8
        spine.append((x, y, -dy / d * r, dx / d * r))
    draw.polygon([(x + a, y + b) for x, y, a, b in spine] + [(x - a, y - b) for x, y, a, b in reversed(spine)], fill=255)
    return img.resize(size, Image.LANCZOS)


def shine(shape, halo, strength=1.6):
    """Forme blanche avec un halo, à teinter dans le jeu."""
    soft = shape.filter(ImageFilter.GaussianBlur(halo)).point(lambda v: min(255, round(v * strength)))
    return lit(ImageChops.lighter(shape, soft.point(lambda v: v * 3 // 5)), (255, 255, 255, 255))


def piece(gold=False):
    """Pièce de shogi en bois, sans inscription."""
    k, w, h = 4, 132, 148
    img = Image.new("RGBA", (w * k, h * k))
    d = ImageDraw.Draw(img)
    outer = [(66, 4), (112, 30), (126, 142), (6, 142), (20, 30)]
    inner = [(66, 20), (102, 40), (112, 128), (20, 128), (30, 40)]
    at = lambda pts: [(x * k, y * k) for x, y in pts]
    d.polygon(at(outer), fill=(58, 28, 20))
    tones = [(255, 226, 164), (196, 138, 78), (120, 72, 40), (222, 168, 100), (250, 210, 142)]
    grow = [(x + (66 - x) * .05, y + (80 - y) * .05) for x, y in outer]
    for i, tone in enumerate(tones):
        j = (i + 1) % 5
        d.polygon(at([grow[i], grow[j], inner[j], inner[i]]), fill=tone)
    d.polygon(at(inner), fill=(232, 184, 116))
    rng = random.Random(5)
    face = Image.new("L", img.size)
    ImageDraw.Draw(face).polygon(at(inner), fill=255)
    grain = Image.new("RGBA", img.size)
    g = ImageDraw.Draw(grain)
    for i in range(13):
        x = 22 + i * 7.4 + rng.uniform(-2, 2)
        g.line([((x + 2.4 * math.sin(y / 19 + i)) * k, y * k) for y in range(16, 134, 4)], fill=(184, 128, 70, 150), width=rng.randint(3, 7))
    img.paste(grain, (0, 0), ImageChops.multiply(grain.getchannel("A"), face))
    img = img.resize((w, h), Image.LANCZOS)
    if gold:
        mark = leaf(78)
        img.alpha_composite(mark, (27, 46))
    return img


def paw():
    k, s = 4, 96
    img = Image.new("L", (s * k, s * k))
    d = ImageDraw.Draw(img)
    for x, y, rx, ry in ((22, 44, 9, 13), (38, 24, 9, 14), (58, 24, 9, 14), (74, 44, 9, 13)):
        d.ellipse([v * k for v in (x - rx, y - ry, x + rx, y + ry)], fill=255)
    d.polygon([(x * k, y * k) for x, y in ((48, 46), (62, 54), (72, 70), (68, 82), (56, 84), (48, 80), (40, 84), (28, 82), (24, 70), (34, 54))], fill=255)
    return shine(img.filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 120 else 0).resize((s, s), Image.LANCZOS), 5)


def eye():
    """Œil de loup luisant : amande et pupille fendue."""
    k, w, h = 4, 220, 110
    img = Image.new("L", (w * k, h * k))
    d = ImageDraw.Draw(img)
    top = [(20 + 180 * t, 62 - 44 * math.sin(math.pi * t) ** .9 + 14 * (t - .5)) for t in (i / 60 for i in range(61))]
    low = [(20 + 180 * t, 62 + 26 * math.sin(math.pi * t) + 14 * (t - .5)) for t in (i / 60 for i in range(61))]
    d.polygon([(x * k, y * k) for x, y in top + low[::-1]], fill=255)
    d.ellipse([v * k for v in (102, 22, 118, 88)], fill=0)
    return shine(img.resize((w, h), Image.LANCZOS), 7)


def ring_wave():
    k, s = 4, 256
    img = Image.new("L", (s * k, s * k))
    d = ImageDraw.Draw(img)
    d.ellipse((6 * k, 6 * k, 250 * k, 250 * k), fill=255)
    d.ellipse((22 * k, 20 * k, 234 * k, 236 * k), fill=0)
    return shine(img.resize((s, s), Image.LANCZOS), 5)


def effects():
    VFX.mkdir(parents=True, exist_ok=True)
    shine(stroke((440, 220), ((.04, .88), (.5, -.35), (.96, .62)), 40), 7).save(VFX / "slash.png")
    claws = Image.new("L", (260, 260))
    for i, (shift, width) in enumerate(((-.2, 17), (0, 23), (.2, 17))):
        claws = ImageChops.lighter(claws, stroke((260, 260), ((.78 + shift, .08), (.62 + shift, .5), (.24 + shift, .92)), width))
    shine(claws, 5).save(VFX / "claws.png")
    shine(stroke((320, 40), ((.02, .5), (.5, .5), (.98, .5)), 12), 5).save(VFX / "streak.png")
    ring_wave().save(VFX / "ring.png")
    paw().save(VFX / "paw.png")
    eye().save(VFX / "eye.png")
    piece().save(VFX / "piece.png")
    piece(gold=True).save(VFX / "promoted.png")
    glow(256, (255, 255, 255, 255)).save(VFX / "glow.png")
    leaf(96).save(VFX / "leaf.png")
    shield = Image.open(PACK / "character_icon_momiji.png").convert("RGBA")
    fit(shield.crop(solid_box(shield)), 300, 2).save(VFX / "shield.png")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    ring = bronze_ring()
    for name, img in (("wood", wood()), ("leaves_1", leaf_ring(4, 7, (44, 50, 56), (.7, .8))), ("leaves_2", leaf_ring(8, 9, (26, 30, 34), (.56, .92))),
                      ("glass", glass()), ("ring", ring), ("leaf", leaf(64)), ("glow", glow(256, (255, 110, 50, 255)))):
        img.save(OUT / f"{name}.png")
    energy_icons(ring)
    transition()
    counter_scene()
    trail_scene()
    effects()
    print("Interface et images d'effets générées")


if __name__ == "__main__":
    main()
