#!/usr/bin/env python3
"""Sons de Doremy (tissu, souffle, une pointe de boîte à musique), mixés par ../../scripts/sfx.py.

    python sounds.py --preview <dossier>    écoute, sans toucher au mod
    python sounds.py                        écrit mod/Doremi/sounds/*.tres
Règle : un son = un seul geste, sans mélodie, comme dans le jeu. `master` aligne niveau, spectre et chute sur ses mesures.
"""
import sys
from functools import partial
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT.parent / "scripts"))
from sfx import Mix, main  # noqa: E402

BOX = "SBmb_Music Box A 013.wav"     # si bémol 5
AIR, AIR_HIT, PUSH = "Magic_Spells_CastShort_Air_Whistling04.wav", "Magic_Spells_Impact_Air24.wav", "Magic_Spells_CastShort_Push14.wav"
GLOVE, SWING = "Whoosh,Organic,Fabric,Glove,Airy,Breathy,Punchy.wav", "MeleeSwingsPack_96khz_Stereo_LowSwings31.wav"
STRAP = "Whoosh,Organic,Fabric,Strap,Zip,High,Stagger,Pushy.wav"
THUD = "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud Impact Var 01_DDUMAIS_MWP2.wav"
THUDS = ((0, .75), (3, .75), (6, .7), (9.05, .65))
BREATH, GHOST = "Ethereal Breaths - Long Rvb Whooshes.wav", "SFX_Ghost_Whoosh_Female_05.wav"
BREATHS = ((.3, 1.8), (26.3, 1.9), (9.7, 1.9), (34, 1.4))
DARK, BOOM = "Magic_Spells_CastLong_Combo_Dark02.wav", "Bluezone_BC0248_098_whoosh_hit.wav"
FALL = "RL_bodyfall_Wood_Rustic_M2_Distant_Mono_Soft_Impact_07.wav"


def attack(k):
    """Coup d'oreiller : souffle de tissu et choc mat confondus, traîne magique très courte."""
    m = Mix(1.2, k)
    m.add(SWING, .13, -7, (0, 1.4), (4, 6, 3, 5)[k], low=100, fade=(.03, .4), wet=.1)
    m.add(STRAP, .13, -7, (0, .8), (-3, -1, -5, -2)[k], fade=(.01, .15), wet=.15)
    m.add(GLOVE, .14, -5, (0, .5), (-2, 0, -4, 1)[k], wet=.15)
    m.add(THUD, .16, -2, THUDS[k], (0, 1, 2, -1)[k], fade=(.02, .2), wet=.1)
    m.add(AIR_HIT, .19, -8, (0, 1.5), (0, 2, -2, 1)[k], low=300, fade=(.02, .6), wet=.25)
    return m.master("attack_magic")


def cast(k):
    """Un souffle de rêve ; la boîte à musique n'est qu'un reflet dans la traîne."""
    m = Mix(1.8, k)
    m.add(AIR, .32, -3, (0, 1.8), (3, 5, 1, 4)[k], low=120, fade=(.08, .7), wet=.3)
    m.add(BREATH, .34, -4, BREATHS[k], (-3, -2, -5, -1)[k], low=250, high=6000, fade=(.12, .7), wet=.35)
    m.add(GHOST, .36, -10, (.4, 2.1), (-2, 0, -4, 1)[k], fade=(.12, .8), wet=.5)
    m.add(BOX, .4, -21, (0, 1.6), (-.2, 2.8, 6.8, 4.8)[k], high=4500, fade=(.03, .6), wet=1)
    return m.master("cast_soft", .8, .45)


def select():
    """Un impact sombre et feutré qui retombe aussitôt."""
    m = Mix(2.6)
    m.add(BOOM, .2, -1, (0, 3.2), 1, fade=(.02, 1.5), wet=.15)
    m.add(THUD, .2, -3, THUDS[1], -2, wet=.2)
    m.add(AIR_HIT, .21, -4, (0, 1.5), -3, fade=(.02, .7), wet=.35)
    m.add(DARK, .24, -5, (0, 3), 0, fade=(.02, 1.4), wet=.35)
    m.add(BOX, .24, -17, (0, 1.6), -12.2, fade=(.002, .7), wet=.9)
    return m.master("select", 1, .4)


def transition():
    """Un seul grand souffle grave."""
    m = Mix(3)
    m.add(PUSH, .4, -3, (0, 1.3), -4, fade=(.1, .6), wet=.2)
    m.add("WHSH_Whoosh Low 07_JSE_TW1.wav", .45, -3, (6.9, 1.9), 3, fade=(.2, .6), wet=.1)
    m.add(AIR, .4, -3, (0, 1.8), -2, fade=(.08, .8), wet=.35)
    m.add(BREATH, .5, -7, BREATHS[2], -4, high=5000, fade=(.2, .9), wet=.4)
    return m.master("transition", 1.4, .45)


def die():
    """Un choc, la chute, puis l'écho qui s'éloigne."""
    m = Mix(5)
    m.add(THUD, .14, -6, THUDS[0], -1, wet=.2)
    m.add(BREATH, .7, -11, BREATHS[0], -4, low=200, fade=(.2, .8), wet=.4)
    m.add(BOOM, 1.35, -3, (0, 3.2), 0, fade=(.03, 1), wet=.2)
    m.add(FALL, 1.36, -2, (0, 1), 1, wet=.3)
    m.add(AIR_HIT, 1.37, -4, (0, 1.5), -4, fade=(.02, .7), wet=.4)
    m.add(BOX, 1.4, -17, (0, 1.6), -12.2, fade=(.002, .6), wet=.8)
    m.echo(1.2)
    return m.master("die", 1, .35)


def four(make):
    return [partial(make, k) for k in range(4)]


RECIPES = {"attack": four(attack), "cast": four(cast), "select": [select], "transition": [transition], "die": [die]}

if __name__ == "__main__":
    main(RECIPES, ROOT / "mod/Doremi/sounds")
