#!/usr/bin/env python3
"""Sons de Momiji (sabre, étoffe, timbale), mixés par ../../scripts/sfx.py.

    python sounds.py --preview <dossier>    écoute, sans toucher au mod
    python sounds.py                        écrit mod/Momiji/sounds/*.tres
Règle : un son = un seul geste, sans mélodie, comme dans le jeu. `master` aligne niveau, spectre et chute sur ses mesures.
"""
import sys
from functools import partial
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT.parent / "scripts"))
from sfx import Mix, main  # noqa: E402

NORMAL, LARGE = "MeleeSwingsPack_96khz_Stereo_NormalSwings39.wav", "SWSH_Swing 3 Large 03_DDUMAIS_NONE.wav"
SCRAPE_SWING = "METLFric_SWING SCRAPE Swift Melee Weapon Swing With A Long Blade 14_DDUMAIS_MWP2.wav"
SCRAPE = "Sword Scrapes Multiple, Battle, Metal, Slash, Draw.wav"
SCRAPES = ((0, .5), (1.55, .65), (3.15, .55), (4.45, .5))
SLASH, HOLLYWOOD = "SWSH_Sword Slash Impact V2 Assorted 18_DDUMAIS_NONE.wav", "SH101_Sword Attack_Hollywood_Fienup_004.wav"
SHING = "Knife_Sword_Shing_Fienup_001.wav"
THUD = "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud Impact Var 01_DDUMAIS_MWP2.wav"
THUDS = ((0, .75), (3, .75), (6, .7), (9.05, .65))
LEAF = "SWSH_Dry Bamboo Leaf Swishes 1_RogueWaves_DruidMagic.wav"
LEAVES = ((0, .7), (.9, .7), (2, .65), (2.8, .6))
AIR, GUST = "Magic_Spells_CastShort_Air_Whistling04.wav", "MAGIC AIR Large Whoosh, Swirl, Wind Gust, Foliage 01.wav"
TIMPANI, DRUM = "Timpani_Hit_Fienup_001.wav", "Impact_Drum Hit_03.wav"
ARMOR, DIRT = "ARMOR Body Drop Chain Leather Short 02.wav", "RL_bodyfall_Dirt_M4_Close_Stereo_Hard_Impact_10.wav"


def attack(k):
    """Un coup de sabre : élan et tranche dans le même geste."""
    m = Mix(.9, k)
    m.add(NORMAL, .13, -5, (0, .7), (2, 4, 1, 3)[k], fade=(.02, .2), wet=.1)
    m.add(HOLLYWOOD, .14, -3, (0, .6), (0, 2, -2, 1)[k], fade=(.02, .2), wet=.1)
    m.add(SCRAPE_SWING, .14, -6, (0, .8), (1, -1, 2, 0)[k], low=500, fade=(.01, .2), wet=.15)
    m.add(SCRAPE, .15, -11, SCRAPES[k], (-2, -4, -1, -3)[k], fade=(.03, .2), wet=.15)
    m.add(THUD, .16, -5, THUDS[k], (2, 3, 1, 4)[k], fade=(.03, .2), wet=.1)
    return m.master("attack_blade", .35, .25)


def cast(k):
    """Une bourrasque brève, étoffe et feuilles fondues dedans."""
    m = Mix(1.6, k)
    m.add(GUST, .28, -3, (.2, 1.7), (3, 5, 2, 4)[k], low=60, fade=(.08, .6), wet=.2)
    m.add(AIR, .3, -4, (0, 1.8), (1, 3, 0, 2)[k], fade=(.08, .6), wet=.25)
    m.add(LARGE, .27, -8, (0, .7), (-3, -1, -4, -2)[k], fade=(.04, .3), wet=.15)
    m.add(LEAF, .3, -15, LEAVES[k], (-7, -8, -6, -9)[k], high=9000, fade=(.08, .3), wet=.25)
    return m.master("cast_body", .6, .35)


def select():
    """Timbale et coupe frappées ensemble, puis plus rien."""
    m = Mix(2.6)
    m.add(TIMPANI, .18, -3, (0, 4), 0, fade=(.002, 1.4), wet=.2)
    m.add(DRUM, .19, -3, (0, 3), 3, fade=(.02, 1.2), wet=.1)
    m.add(SLASH, .18, -3, (0, 1), -1, fade=(.01, .3), wet=.25)
    m.add(THUD, .18, -5, THUDS[1], 0, wet=.2)
    m.add(SHING, .2, -14, (1.3, .95), -5, high=9000, fade=(.01, .5), wet=.4)
    return m.master("select", .9, .4)


def transition():
    """Une seule rafale de montagne."""
    m = Mix(3)
    m.add(GUST, .4, -2, (0, 2.2), 0, fade=(.1, .9), wet=.25)
    m.add("WHSH_Whoosh Low 07_JSE_TW1.wav", .45, -4, (6.9, 1.9), 4, fade=(.2, .6), wet=.1)
    m.add(AIR, .4, -4, (0, 1.8), -3, fade=(.08, .8), wet=.35)
    m.add(LEAF, .4, -16, LEAVES[0], -8, high=7000, fade=(.1, .3), wet=.4)
    return m.master("transition", 1.4, .45)


def die():
    """Le coup reçu, le corps qui tombe, puis l'écho qui s'éloigne."""
    m = Mix(5)
    m.add(SLASH, .16, -6, (0, 1), -2, wet=.2)
    m.add(ARMOR, 1.35, -4, (.5, 1), 0, wet=.25)
    m.add(DIRT, 1.36, -2, (0, 1), -1, wet=.25)
    m.add(DRUM, 1.38, -5, (0, 3), 3, fade=(.02, 1), wet=.1)
    m.add(TIMPANI, 1.38, -10, (0, 3), 0, fade=(.01, 1), wet=.3)
    m.echo(1.2)
    return m.master("die", 1, .35)


def four(make):
    return [partial(make, k) for k in range(4)]


RECIPES = {"attack": four(attack), "cast": four(cast), "select": [select], "transition": [transition], "die": [die]}

if __name__ == "__main__":
    main(RECIPES, ROOT / "mod/Momiji/sounds")
