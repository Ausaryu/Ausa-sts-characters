#!/usr/bin/env python3
"""Sons de Momiji (sabre, feuilles, timbale, pièce de shogi), mixés par ../../scripts/sfx.py.

    python sounds.py --preview <dossier>            écoute de toutes les propositions
    python sounds.py [--pick attack=B …]            écrit mod/Momiji/sounds/*.tres
"""
import sys
from functools import partial
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT.parent / "scripts"))
from sfx import Mix, main  # noqa: E402

NORMAL, LARGE = "MeleeSwingsPack_96khz_Stereo_NormalSwings39.wav", "SWSH_Swing 3 Large 03_DDUMAIS_NONE.wav"
LOW_SWING, HIGH_SWING = "MeleeSwingsPack_96khz_Stereo_LowSwings31.wav", "MeleeSwingsPack_96khz_Stereo_HighSwings15.wav"
CUT = "WEAPSwrd_Sword Slide Cuts, Metallic, Impact CM4 2_344 Audio_Medieval Weapons Vol 2.wav"
CUTS = ((4.3, .5), (6.3, .5), (8.45, .55), (10.8, .5))
SCRAPE = "Sword Scrapes Multiple, Battle, Metal, Slash, Draw.wav"
SCRAPES = ((0, .5), (1.55, .65), (3.15, .55), (4.45, .5))
SLASH, SHING = "SWSH_Sword Slash Impact V2 Assorted 18_DDUMAIS_NONE.wav", "Knife_Sword_Shing_Fienup_001.wav"
THUD = "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud Impact Var 01_DDUMAIS_MWP2.wav"
THUDS = ((0, .75), (3, .75), (6, .7), (9.05, .65))
DRAW, SHEATH = "HERO - DESIGNED - SWORD Unsheathe.wav", "METLFric_Designed Metal Sword Sheath 04_DDUMAIS_NONE.wav"
LEAF = "SWSH_Dry Bamboo Leaf Swishes 1_RogueWaves_DruidMagic.wav"
LEAVES = ((0, .7), (.9, .7), (2, .65), (2.8, .6))
RUSTLE = "SON_The_Rustle_018 - Bundle Of Large Dry Bamboo Leaves Shaken.wav"
AIR, GUST = "Magic_Spells_CastShort_Air_Whistling04.wav", "MAGIC AIR Large Whoosh, Swirl, Wind Gust, Foliage 01.wav"
PIECE, WOOD = "WOODEN SWORD HIT-11.M.wav", "WOODImpt_Impact Wood 23_DDUMAIS_NONE.wav"
TIMPANI, GONG, DRUM = "Timpani_Hit_Fienup_001.wav", "80,TheGong.wav", "Impact_Drum Hit_03.wav"
FLUTE, WOLVES = "Transverse flute_Bamboo-07.wav", "155 Wolves_fight_autumn.WAV"
SWORD_DROP, ARMOR = "Knife_Sword_Drop_Wood_Fienup_001.wav", "ARMOR Body Drop Chain Leather Short 02.wav"
DIRT = "RL_bodyfall_Dirt_M4_Close_Stereo_Hard_Impact_10.wav"


def attack_a(k):
    """Coupe nette : élan, lame, choc court."""
    m = Mix(.95, k)
    m.add(NORMAL, .1, -5, (0, .7), (2, 4, 1, 3)[k], low=110, fade=(.01, .2), wet=.12)
    m.add(CUT, .13, -5, CUTS[k], (-2, 0, -3, -1)[k], low=900, high=11000, fade=(.002, .2), wet=.2)
    m.add(SCRAPE, .15, -10, SCRAPES[k], (0, -2, 1, -1)[k], low=1500, high=12000, fade=(.02, .2), wet=.25, pan=(-.2, .2, .1, -.1)[k])
    m.add(THUD, .16, -5, THUDS[k], (1, 2, 0, 3)[k], high=3200, fade=(.03, .2), wet=.1)
    return m.render(-13, .55, .4)


def attack_b(k):
    """Grand sabre : élan lourd, tranche grave, lame qui chante."""
    m = Mix(1.2, k)
    m.add(LARGE, .13, -4, (0, .7), (0, 2, -1, 1)[k], fade=(.01, .2), wet=.1)
    m.add(SLASH, .19, -2, (0, 1), (0, 1, -2, 2)[k], fade=(.01, .3), wet=.15)
    m.add(SHING, .2, -10, ((0, .8), (1.3, .95), (0, .8), (1.3, .95))[k], (-3, -4, -1, -2)[k], low=1200, high=11000, fade=(.01, .4), wet=.4)
    m.add(CUT, .17, -9, CUTS[k], -4, low=700, wet=.2)
    return m.render(-13, .7, .4)


def cast_a(k):
    """Coup de vent dans les érables, pièce de shogi posée."""
    m = Mix(1.7, k)
    m.add(PIECE, .1, -8, (0, .3), (-9, -7, -10, -8)[k], fade=(.001, .06), wet=.35)
    m.add(WOOD, .1, -13, (0, .8), (6, 8, 5, 7)[k], fade=(.001, .3), wet=.2)
    m.add(AIR, .38, -4, (0, 1.8), (4, 6, 3, 5)[k], low=220, fade=(.08, .6), wet=.3)
    m.add(LEAF, .36, -11, LEAVES[k], (-4, -5, -3, -6)[k], high=9000, fade=(.05, .3), wet=.3)
    m.add(RUSTLE, .55, -14, ((2, 1.1), (3.8, 1.4), (5.7, 1.4), (7.7, 1.3))[k], -3, high=8000, fade=(.2, .5), wet=.3)
    return m.render(-18, .9, .5)


def cast_b(k):
    """Garde : la lame glisse, souffle de bambou."""
    m = Mix(1.9, k)
    m.add(SHEATH, .22, -11, (0, .9), (-4, -2, -5, -3)[k], high=9000, fade=(.02, .3), wet=.4)
    m.add(GUST, .4, -5, (.2, 1.7), (4, 6, 3, 5)[k], low=150, fade=(.1, .6), wet=.3)
    m.add(FLUTE, .34, -8, (0, 2), (-1.8, .2, -6.8, -4.8)[k], fade=(.06, 1.1), wet=.7)
    m.add(LEAF, .42, -13, LEAVES[k], -5, high=8000, fade=(.08, .3), wet=.3)
    return m.render(-18, 1.2, .55)


def select_a():
    """Timbale et gong, puis le sabre sort du fourreau dans les feuilles."""
    m = Mix(3.6)
    m.add(TIMPANI, .12, -1, (0, 4), 0, fade=(.002, 1.8), wet=.25)
    m.add(DRUM, .14, -4, (0, 3), 0, fade=(.01, 1.5), wet=.1)
    m.add(GONG, .2, -9, (0, 5), 0, fade=(.02, 1.8), wet=.2)
    m.add(DRAW, .75, -8, (3.75, 1.7), -1, high=10000, fade=(.1, .5), wet=.35)
    m.add(RUSTLE, 1.0, -15, (5.7, 1.5), -3, high=8000, fade=(.4, .6), wet=.3)
    m.add(TIMPANI, .95, -5, (0, 4), 7, fade=(.002, 1.6), wet=.3)
    return m.render(-11, 1.6, .45)


def select_b():
    """Bourrasque de montagne, flûte de bambou, frappe finale."""
    m = Mix(3.6)
    m.add(GUST, .3, -2, (0, 2), -2, fade=(.03, .8), wet=.2)
    m.add(DRUM, .3, -3, (0, 3), 2, fade=(.05, 1.4), wet=.1)
    m.add(FLUTE, .5, -5, (0, 2.2), .2, fade=(.02, 1), wet=.7)
    m.add(SHING, .34, -9, (1.3, .95), -3, high=10000, fade=(.01, .5), wet=.5)
    m.add(TIMPANI, 1.05, -4, (0, 4), 2, fade=(.002, 1.6), wet=.3)
    m.add(RUSTLE, .8, -14, (9.4, 1.7), -3, high=8000, fade=(.3, .7), wet=.3)
    return m.render(-11, 1.7, .5)


def transition_a():
    """Deux coups de timbale, grand balayage de feuilles, coupe."""
    m = Mix(2.6)
    m.add(TIMPANI, .12, -3, (0, 3), 0, fade=(.002, 1.2), wet=.2)
    m.add(TIMPANI, .5, -1, (0, 3), -2, fade=(.002, 1.4), wet=.2)
    m.add(GUST, .8, -2, (0, 2.2), 0, fade=(.3, .8), wet=.2)
    m.add(RUSTLE, .85, -9, (5.7, 1.5), -4, high=9000, fade=(.4, .5), wet=.3)
    m.add(CUT, .95, -8, CUTS[0], -3, low=800, high=11000, wet=.4)
    return m.render(-12, 1.3, .45)


def transition_b():
    """La meute : grondement, souffle grave, sabre."""
    m = Mix(2.6)
    m.add(WOLVES, .55, -7, (1.4, 1.9), -3, low=90, fade=(.2, .6), wet=.35)
    m.add("WHSH_Whoosh Low 07_JSE_TW1.wav", .8, -3, (6.9, 1.9), 3, fade=(.3, .6), wet=.1)
    m.add(LOW_SWING, .85, -3, (0, 1.4), 0, fade=(.1, .5), wet=.2)
    m.add(SHING, .95, -8, (1.3, .95), -2, high=10000, fade=(.01, .5), wet=.5)
    m.add(DRUM, .95, -3, (0, 3), 3, fade=(.05, 1.4), wet=.1)
    return m.render(-12, 1.4, .45)


def die_a():
    """Le sabre tombe, le corps suit, les feuilles retombent."""
    m = Mix(5.0)
    m.add(SLASH, .16, -5, (0, 1), -4, high=5000, wet=.2)
    m.add(SWORD_DROP, .75, -7, (0, 1), -2, high=9000, wet=.4)
    m.add(SWORD_DROP, 1.12, -13, (1, .7), 1, high=9000, wet=.4, pan=.3)
    m.add(ARMOR, 1.45, -4, (.5, 1), -2, wet=.25)
    m.add(DIRT, 1.47, -2, (0, 1), -3, wet=.25)
    m.add(DRUM, 1.5, -2, (0, 4), 0, fade=(.02, 2.4), wet=.15)
    m.add(TIMPANI, 1.52, -9, (0, 5), -2, fade=(.01, 2.5), wet=.4)
    m.add(RUSTLE, 2.3, -16, (9.4, 1.7), -4, high=7000, fade=(.4, .9), wet=.4)
    m.add(GUST, 2.4, -13, (0, 2.3), -5, low=80, high=2500, fade=(.6, 1.2), wet=.4)
    return m.render(-13.5, 2, .5)


def die_b():
    """Gong funèbre et flûte qui s'éteint."""
    m = Mix(5.0)
    m.add(THUD, .16, -4, THUDS[1], -2, high=2500, wet=.2)
    m.add(DIRT, 1.0, -3, (0, 1), -2, wet=.25)
    m.add(GONG, 1.1, -2, (0, 6), -5, fade=(.02, 2.6), wet=.3)
    m.add(FLUTE, 1.7, -8, (0, 2.3), -7, fade=(.15, 1.3), wet=.8)
    m.add(SWORD_DROP, .6, -10, (0, 1), -3, high=8000, wet=.4)
    return m.render(-13.5, 2.3, .5)


def four(make):
    return [partial(make, k) for k in range(4)]


RECIPES = {
    "attack": {"A": four(attack_a), "B": four(attack_b)},
    "cast": {"A": four(cast_a), "B": four(cast_b)},
    "select": {"A": [select_a], "B": [select_b]},
    "transition": {"A": [transition_a], "B": [transition_b]},
    "die": {"A": [die_a], "B": [die_b]},
}

CHOSEN = {"attack": "A", "cast": "A", "select": "A", "transition": "B", "die": "A"}     # choix du 2026-12-24

if __name__ == "__main__":
    main(RECIPES, ROOT / "mod/Momiji/sounds", CHOSEN)
