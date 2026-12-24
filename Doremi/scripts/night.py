#!/usr/bin/env python3
"""Interface « ciel étoilé » de Doremy : compteur et icônes d'énergie, traînée des cartes, transition d'écran, biscuit (Pillow).

Sources : mod/art/night/{sky,frame,cookie}.png. Sorties : mod/Doremi/{images/night,images/relics,scenes,materials}.
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

from icons import BIG, SMALL, fit, outline, remove_green

ROOT = Path(__file__).resolve().parent.parent
ART, MOD = ROOT / "mod/art/night", ROOT / "mod/Doremi"
OUT, RES = MOD / "images/night", "res://Doremi"
ORB, RADIUS = 256, 100                  # image de 256 px affichée à 128 ; rayon du ciel, sous l'anneau


def disc(size, radius, blur=1.0):
    big = Image.new("L", (size * 4, size * 4))
    c, r = size * 2, radius * 4
    ImageDraw.Draw(big).ellipse((c - r, c - r, c + r, c + r), fill=255)
    return big.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(blur))


def star(size, color, sharp=.16):
    """Étoile à quatre branches avec un halo."""
    k = 8
    img = Image.new("L", (size * k, size * k))
    c = size * k / 2
    points = []
    for i in range(8):
        r = c * (.96 if i % 2 == 0 else sharp)
        points.append((c + r * math.sin(i * math.pi / 4), c - r * math.cos(i * math.pi / 4)))
    ImageDraw.Draw(img).polygon(points, fill=255)
    img = img.resize((size, size), Image.LANCZOS)
    halo = img.filter(ImageFilter.GaussianBlur(size / 9)).point(lambda v: min(255, v * 2))
    result = Image.new("RGBA", (size, size), color)
    result.putalpha(ImageChops.lighter(img, halo.point(lambda v: v * 3 // 5)))
    return result


def star_field(seed, count, sizes):
    """Couche d'étoiles transparente ; le centre reste dégagé pour le chiffre."""
    rng, layer, placed = random.Random(seed), Image.new("RGBA", (ORB, ORB)), []
    while len(placed) < count:
        angle, dist = rng.uniform(0, 2 * math.pi), RADIUS * rng.uniform(.5, .93)
        x, y = ORB / 2 + dist * math.cos(angle), ORB / 2 + dist * math.sin(angle)
        if any(math.hypot(x - a, y - b) < 24 for a, b in placed):
            continue
        placed.append((x, y))
        s = rng.choice(sizes)
        sprite = star(s, rng.choice(((255, 246, 214), (214, 226, 255), (255, 214, 240))))
        layer.alpha_composite(sprite, (round(x - s / 2), round(y - s / 2)))
    return layer


def orb_layers():
    sky = Image.open(ART / "sky.png").convert("RGB")
    sky = sky.resize((ORB, ORB), Image.LANCZOS, (0, 0, sky.width * .6, sky.height * .6))      # partie traversée par la voie lactée
    sky = ImageEnhance.Brightness(sky).enhance(1.45)
    shade = Image.new("RGB", sky.size, (10, 12, 44))
    base = Image.composite(sky, shade, disc(ORB, RADIUS * .72, 26).point(lambda v: 90 + v * 165 // 255))   # bords assombris
    base = Image.composite(shade, base, disc(ORB, 34, 16).point(lambda v: v * 2 // 5)).convert("RGBA")     # centre plus calme
    base.putalpha(disc(ORB, RADIUS))
    glass = Image.new("RGBA", (ORB, ORB), (200, 214, 255, 0))
    shine = ImageChops.subtract(disc(ORB, RADIUS - 6, 2), ImageChops.offset(disc(ORB, RADIUS - 2, 7), 8, 12))
    glass.putalpha(shine.point(lambda v: v * 2 // 5))
    frame = remove_green(Image.open(ART / "frame.png"))
    frame = fit(frame.crop(frame.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()), ORB, 4)
    return base, star_field(7, 9, (15, 19, 23)), star_field(21, 13, (9, 11, 13)), glass, frame


def energy_icons(layers):
    """Icône de coût des cartes (74 px) et icône dans les textes (24 px)."""
    orb = Image.new("RGBA", (ORB, ORB))
    for layer in layers:
        orb.alpha_composite(layer)
    orb.crop(orb.getbbox()).resize((74, 74), Image.LANCZOS).save(OUT / "energy_big.png")
    small = Image.new("RGBA", (192, 192))
    draw = ImageDraw.Draw(small)
    draw.ellipse((4, 4, 188, 188), fill=(18, 16, 48))
    draw.ellipse((16, 16, 176, 176), fill=(233, 200, 120))
    draw.ellipse((30, 30, 162, 162), fill=(43, 52, 140))
    small.alpha_composite(star(132, (255, 246, 214), .3), (30, 30))
    small.resize((24, 24), Image.LANCZOS).save(OUT / "energy_text.png")


def transition():
    """Masque de transition : le blanc est couvert en premier. Des étoiles s'ouvrent, puis la nuit se referme en croissant."""
    w, h = 640, 300
    rng = random.Random(4)
    stars = [(rng.uniform(0, w), rng.uniform(0, h), rng.uniform(14, 44)) for _ in range(46)]
    mask, px = Image.new("L", (w, h)), []
    for y in range(h):
        for x in range(w):
            moon = min(math.hypot(x - w * .5, y - h * .5) / 350, 1)
            bite = max(0, 1 - math.hypot(x - w * .57, y - h * .42) / 190)
            value = .78 * moon * (1 - .25 * bite)
            for sx, sy, r in stars:
                dx, dy = abs(x - sx), abs(y - sy)
                if dx < r and dy < r:
                    value = max(value, min(1, value + .55 * max(0, 1 - (math.sqrt(dx / r) + math.sqrt(dy / r)))))
            px.append(round(255 * min(value + .04 * math.sin(x * .05 + 2 * math.sin(y * .04)) + .05, 1)))
    mask.putdata(px)
    low, high = mask.getextrema()
    mask = mask.point(lambda v: (v - low) * 255 // (high - low))
    mask.resize((2560, 1200), Image.BICUBIC).filter(ImageFilter.GaussianBlur(2)).convert("RGB").save(OUT / "transition.png")
    (MOD / "materials").mkdir(exist_ok=True)
    (MOD / "materials/doremy_transition.tres").write_text(f'''[gd_resource type="ShaderMaterial" load_steps=3 format=3]

[ext_resource type="Texture2D" path="{RES}/images/night/transition.png" id="mask"]

[sub_resource type="Shader" id="shader"]
code = "shader_type canvas_item;

uniform sampler2D mask;
uniform float threshold : hint_range(0, 1);

void fragment() {{
    float night = mix(-0.12, 1.12, threshold);
    float order = 1.0 - texture(mask, UV).r;
    COLOR.a = smoothstep(order - 0.01, order + 0.01, night);
}}
"

[resource]
resource_local_to_scene = true
shader = SubResource("shader")
shader_parameter/threshold = 0.0
shader_parameter/mask = ExtResource("mask")
''')


FULL = ("anchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\ngrow_horizontal = 2\ngrow_vertical = 2\n"
        "pivot_offset = Vector2(64, 64)\nmouse_filter = 2\n")
ADD = '[sub_resource type="CanvasItemMaterial" id="add"]\nblend_mode = 1\n'


def write_scene(name, textures, subs, body):
    ext = "".join(f'[ext_resource type="{kind}" path="{path}" id="{key}"]\n' for key, kind, path in textures)
    (MOD / "scenes" / name).write_text(f"[gd_scene format=3]\n\n{ext}\n" + "\n".join(subs) + "\n" + body)


def counter_scene():
    layer = lambda n, parent: (f'[node name="{n}" type="TextureRect" parent="{parent}"]\nlayout_mode = 1\n{FULL}'
                               f'texture = ExtResource("{n}")\nexpand_mode = 1\nstretch_mode = 5\n\n')
    group = lambda n, parent: f'[node name="{n}" type="Control" parent="{parent}"]\nunique_name_in_owner = true\nlayout_mode = 1\n{FULL}\n'
    curve = lambda key, points: (f'[sub_resource type="Curve" id="{key}_c"]\n_data = ['
                                 + ", ".join(f"Vector2({x}, {y}), 0.0, 0.0, 0, 0" for x, y in points)
                                 + f']\npoint_count = {len(points)}\n\n[sub_resource type="CurveTexture" id="{key}"]\ncurve = SubResource("{key}_c")\n')
    subs = [ADD, curve("fade", ((0, 1), (.5, .8), (1, 0))), curve("grow", ((0, .3), (1, 1))),
            '[sub_resource type="ParticleProcessMaterial" id="glow"]\nparticle_flag_disable_z = true\ngravity = Vector3(0, 0, 0)\n'
            'scale_min = 1.0\nscale_max = 1.0\nscale_curve = SubResource("grow")\nalpha_curve = SubResource("fade")\n',
            '[sub_resource type="ParticleProcessMaterial" id="burst"]\nparticle_flag_disable_z = true\nemission_shape = 1\n'
            'emission_sphere_radius = 30.0\nangle_min = -30.0\nangle_max = 30.0\ndirection = Vector3(0, -1, 0)\nspread = 180.0\n'
            'initial_velocity_min = 90.0\ninitial_velocity_max = 260.0\ngravity = Vector3(0, 60, 0)\ndamping_min = 120.0\n'
            'damping_max = 200.0\nscale_min = 0.25\nscale_max = 0.8\nalpha_curve = SubResource("fade")\n']
    particles = lambda n, parent, amount, life, mat, tex: (
        f'[node name="{n}" type="GPUParticles2D" parent="{parent}"]\nmaterial = SubResource("add")\nemitting = false\namount = {amount}\n'
        f'texture = ExtResource("{tex}")\nlifetime = {life}\none_shot = true\nexplosiveness = 1.0\nprocess_material = SubResource("{mat}")\n\n')
    body = ('[node name="DoremyEnergyCounter" type="Control"]\nlayout_mode = 3\nanchors_preset = 0\noffset_right = 128.0\n'
            'offset_bottom = 128.0\npivot_offset = Vector2(64, 64)\n\n'
            '[node name="EnergyVfxBack" type="Node2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2(64, 64)\n\n'
            + particles("Glow", "EnergyVfxBack", 1, .5, "glow", "glow")
            + group("Layers", ".") + layer("sky", "Layers") + group("RotationLayers", "Layers")
            + layer("stars_1", "Layers/RotationLayers") + layer("stars_2", "Layers/RotationLayers")
            + layer("glass", "Layers") + layer("frame", "Layers")
            + '[node name="EnergyVfxFront" type="Node2D" parent="."]\nunique_name_in_owner = true\nposition = Vector2(64, 64)\n\n'
            + particles("Stars", "EnergyVfxFront", 14, .8, "burst", "star")
            + '[node name="Label" type="Label" parent="."]\nlayout_mode = 1\nanchors_preset = 15\nanchor_right = 1.0\nanchor_bottom = 1.0\n'
            'offset_left = 16.0\noffset_top = -29.0\noffset_right = -16.0\noffset_bottom = 29.0\ngrow_horizontal = 2\ngrow_vertical = 2\n'
            'theme_override_colors/font_color = Color(1, 0.964706, 0.886275, 1)\ntheme_override_colors/font_shadow_color = Color(0, 0, 0, 0.19)\n'
            'theme_override_colors/font_outline_color = Color(0.07, 0.08, 0.27, 1)\ntheme_override_constants/shadow_offset_x = 3\n'
            'theme_override_constants/shadow_offset_y = 2\ntheme_override_constants/outline_size = 16\n'
            'theme_override_constants/shadow_outline_size = 16\ntheme_override_fonts/font = ExtResource("font")\n'
            'theme_override_font_sizes/font_size = 36\ntext = "3/3"\nhorizontal_alignment = 1\nvertical_alignment = 1\n')
    images = [(n, "Texture2D", f"{RES}/images/night/{n}.png") for n in ("sky", "stars_1", "stars_2", "glass", "frame", "glow", "star")]
    write_scene("doremy_energy_counter.tscn", images + [("font", "FontVariation", "res://themes/kreon_bold_shared.tres")], subs, body)


def trail_scene():
    """Sillage de comète : ruban bleu nuit, cœur clair et étoiles qui retombent. Scripts et textures de base communs du jeu."""
    game = "res://src/Core/Nodes/Vfx/"
    ext = [("vfx", "Script", game + "NCardTrailVfx.cs"), ("line", "Script", game + "NCardTrail.cs"),
           ("ribbon", "Texture2D", "res://images/packed/vfx/trail.png"), ("ribbon2", "Texture2D", "res://images/packed/vfx/trail2.png"),
           ("card", "Texture2D", "res://images/packed/vfx/small_card_silhouette.png"),
           ("star", "Texture2D", f"{RES}/images/night/star.png"), ("glow", "Texture2D", f"{RES}/images/night/glow.png")]
    gradient = lambda key, offsets, colors: (f'[sub_resource type="Gradient" id="{key}"]\noffsets = PackedFloat32Array({offsets})\n'
                                             f'colors = PackedColorArray({colors})\n')
    subs = [ADD, '[sub_resource type="Curve" id="width"]\n_data = [Vector2(0, 0.05), 0.0, 1.2, 0, 0, Vector2(0.9, 0.95), 0.0, 0.0, 0, 0, '
                 'Vector2(1, 0.7), 0.0, 0.0, 0, 0]\npoint_count = 3\n',
            gradient("tail", "0, 0.3, 0.8", "0, 0, 0, 0, 0.3, 0.3, 0.4, 0.4, 1, 1, 1, 1"),
            gradient("star_fade", "0, 0.6, 1", "1, 0.97, 0.84, 1, 0.62, 0.7, 1, 0.7, 0.4, 0.4, 0.9, 0"),
            gradient("mist_fade", "0, 1", "0.24, 0.3, 0.85, 0.3, 0.3, 0.16, 0.6, 0")]
    line = lambda n, color, width, tex: (f'[node name="{n}" type="Line2D" parent="Trails"]\nmodulate = Color({color})\n'
        f'material = SubResource("add")\nwidth = {width}\nwidth_curve = SubResource("width")\ngradient = SubResource("tail")\n'
        f'texture = ExtResource("{tex}")\ntexture_mode = 2\njoint_mode = 2\nscript = ExtResource("line")\n\n')
    dots = lambda n, amount, life, tex, ramp, gravity, speed, low, high: (
        f'[node name="{n}" type="CPUParticles2D" parent="Sprites"]\nmaterial = SubResource("add")\namount = {amount}\nlifetime = {life}\n'
        f'randomness = 0.6\nlifetime_randomness = 0.7\nlocal_coords = false\ntexture = ExtResource("{tex}")\nemission_shape = 3\n'
        f'emission_rect_extents = Vector2(26, 32)\ndirection = Vector2(0, -1)\nspread = 180.0\ngravity = Vector2(0, {gravity})\n'
        f'initial_velocity_min = {speed / 3:.1f}\ninitial_velocity_max = {speed}.0\nangle_min = -30.0\nangle_max = 30.0\n'
        f'scale_amount_min = {low}\nscale_amount_max = {high}\ncolor_ramp = SubResource("{ramp}")\n\n')
    card = lambda n, color, scale: (f'[node name="{n}" type="Sprite2D" parent="Sprites"]\nmodulate = Color({color})\n'
        f'material = SubResource("add")\nscale = Vector2({scale}, {scale})\ntexture = ExtResource("card")\n\n')
    body = ('[node name="DoremyCardTrail" type="Node2D"]\nshow_behind_parent = true\nscript = ExtResource("vfx")\n\n'
            '[node name="Trails" type="Node2D" parent="."]\n\n'
            + line("OuterTrail", "0.16, 0.24, 0.85, 0.8", "96.0", "ribbon") + line("InnerTrail", "0.75, 0.7, 1, 0.55", "52.0", "ribbon2")
            + '[node name="Sprites" type="Node2D" parent="."]\n\n'
            + dots("Mist", 24, 1.0, "glow", "mist_fade", 0, 30, .15, .4) + dots("Stars", 40, .9, "star", "star_fade", 160, 90, .12, .5)
            + card("CardGlow", "0.2, 0.28, 0.95, 0.75", 1.1) + card("CardCore", "0.7, 0.68, 1, 0.5", .9))
    write_scene("doremy_card_trail.tscn", ext, subs, body)


def cookie():
    """Biscuit de la relique Yummy Cookie, propre à chaque personnage."""
    img = remove_green(Image.open(ART / "cookie.png"))
    img = img.crop(img.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox())
    small = fit(img, SMALL["relics"], 4)
    small.save(MOD / "images/relics/yummy_cookie.png")
    outline(small).save(MOD / "images/relics/yummy_cookie_outline.png")
    fit(img, BIG, 8).save(MOD / "images/relics/big/yummy_cookie.png")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    layers = orb_layers()
    for name, layer in zip(("sky", "stars_1", "stars_2", "glass", "frame"), layers):
        layer.save(OUT / f"{name}.png")
    star(48, (255, 250, 232)).save(OUT / "star.png")
    glow = Image.new("RGBA", (256, 256), (120, 140, 255, 0))
    glow.putalpha(Image.radial_gradient("L").point(lambda v: round(255 * max(0, 1 - v / 180) ** 2)))
    glow.save(OUT / "glow.png")
    energy_icons(layers)
    transition()
    counter_scene()
    trail_scene()
    cookie()
    print("Interface ciel étoilé générée")


if __name__ == "__main__":
    main()
