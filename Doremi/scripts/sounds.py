#!/usr/bin/env python3
"""Sons de Doremy (boîte à musique, coussin, souffle de rêve), mixés par ../../scripts/sfx.py.

    python sounds.py --preview <dossier>            écoute de toutes les propositions
    python sounds.py [--pick attack=B …]            écrit mod/Doremi/sounds/*.tres
Tout est en si bémol mineur, la tonalité de la harpe et de la boîte à musique.
"""
import sys
from functools import partial
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT.parent / "scripts"))
from sfx import Mix, main  # noqa: E402

BOX, BOX_LOW = "SBmb_Music Box A 013.wav", "SBmb_Music Box C 059.wav"     # si bémol 5, mi bémol 5
WIND_UP = "SBmb_Music Box C Wind Up 006.wav"
HARP, BELLS = "Harp_Glissando_10b.wav", "Granular Abstract Ambient Element (12).wav"
CHIMES = "Bluezone_BC0273_eternity_synth_chimes_texture_001.wav"
AIR, AIR_HIT, PUSH = "Magic_Spells_CastShort_Air_Whistling04.wav", "Magic_Spells_Impact_Air24.wav", "Magic_Spells_CastShort_Push14.wav"
SPARK = "Magic_Spells_Impact_Creation20.wav"
GLOVE, SWING = "Whoosh,Organic,Fabric,Glove,Airy,Breathy,Punchy.wav", "MeleeSwingsPack_96khz_Stereo_LowSwings31.wav"
THUD = "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud Impact Var 01_DDUMAIS_MWP2.wav"
THUDS = ((0, .75), (3, .75), (6, .7), (9.05, .65), (12.05, .6))
BREATH, GHOST = "Ethereal Breaths - Long Rvb Whooshes.wav", "SFX_Ghost_Whoosh_Female_05.wav"
DARK, BOOM = "Magic_Spells_CastLong_Combo_Dark02.wav", "Bluezone_BC0248_098_whoosh_hit.wav"
FALL = "RL_bodyfall_Wood_Rustic_M2_Distant_Mono_Soft_Impact_07.wav"
CREATE = "GAMEMisc_Magic Creation 23_CB Sounddesign_APPlicable Sounds.wav"


def box(m, start, notes, gain, step, wet=.6, **more):
    """Phrase de boîte à musique ; notes en demi-tons depuis si bémol 5."""
    for i, n in enumerate(notes):
        m.add(BOX, start + i * step, gain - (i % 2), (0, 1.6), n - .2, wet=wet, pan=.25 * (-1) ** i, fade=(.001, .5), **more)


def attack_a(k):
    """Coup d'oreiller : souffle de tissu, choc mat, un éclat de boîte à musique."""
    m = Mix(1.15, k)
    m.add(SWING, .11, -9, (0, 1.4), (3, 5, 2, 4)[k], low=120, high=5000, fade=(.02, .4), wet=.15)
    m.add(GLOVE, .13, -7, (0, .5), (-2, 0, -4, 1)[k], low=200, wet=.2)
    m.add(THUD, .17, -2, THUDS[k], (-1, 0, 1, -2)[k], high=2600, fade=(.02, .2), wet=.15)
    m.add(SPARK, .19, -15, (0, 1.1), (0, 2, -2, 3)[k], low=1500, fade=(.005, .5), wet=.4)
    m.add(BOX, .2, -16, (0, 1.2), (7, 3, 12, 5)[k] - .2, fade=(.001, .5), wet=.7)
    return m.render(-13, .7, .45)


def attack_b(k):
    """Cauchemar : impact d'air magique, basse, souffle fantôme."""
    m = Mix(1.35, k)
    m.add(SWING, .12, -8, (0, 1.4), (2, 0, 3, 1)[k], fade=(.02, .4), wet=.1)
    m.add(AIR_HIT, .18, -3, (0, 1.5), (-3, -1, -5, -2)[k], fade=(.01, .5), wet=.25)
    m.add(THUD, .18, -5, THUDS[k + 1], -3, high=1500, wet=.1)
    m.add(GHOST, .26, -15, (.4, 2.1), (4, 2, 5, 3)[k], low=500, fade=(.1, .6), wet=.6)
    return m.render(-13, .9, .4)


def cast_a(k):
    """Bulle de rêve : souffle doux, scintillement, deux ou trois notes de boîte à musique."""
    m = Mix(2.0, k)
    m.add(AIR, .34, -7, (0, 1.8), (2, 4, 0, 3)[k], low=160, fade=(.08, .7), wet=.35)
    m.add(BREATH, .4, -9, ((.3, 1.8), (26.3, 1.9), (9.7, 1.9), (34, 1.4))[k], 1, low=300, high=7000, fade=(.15, .7), wet=.4)
    m.add(CHIMES, .5, -15, ((.5, 1.4), (2.6, 1.4), (4, 1.4), (5.2, 1.4))[k], -.9, fade=(.3, .8), wet=.5)
    box(m, .3, ((0, 7, 12), (3, 7, 10), (5, 12), (0, 3, 7))[k], -7, .11)
    return m.render(-18, 1.3, .6)


def cast_b(k):
    """Sable du marchand : poussée d'air, texture granulaire, harpe étouffée."""
    m = Mix(2.0, k)
    m.add(PUSH, .33, -7, (0, 1.3), (3, 5, 2, 4)[k], low=90, fade=(.05, .5), wet=.25)
    m.add(CREATE, .45, -8, (.1, 1.8), (-3, -1, -5, 0)[k], low=400, high=7500, fade=(.15, .8), wet=.35)
    m.add(BELLS, .42, -8, ((0, 1.6), (1.2, 1.6), (2.6, 1.6), (3.8, 1.6))[k], -.2, fade=(.12, .8), wet=.5)
    m.add(HARP, .36, -7, ((0, 1.2), (.5, 1.2), (1.2, 1.2), (2, 1.2))[k], 12, fade=(.04, .7), wet=.5)
    return m.render(-18, 1.2, .55)


def select_a():
    """Impact doux et profond, puis la berceuse s'ouvre sur la harpe."""
    m = Mix(3.9)
    m.add(BOOM, .3, -1, (0, 3.2), 0, high=3500, fade=(.02, 1.5), wet=.15)
    m.add(THUD, .3, -7, THUDS[1], -4, high=900, wet=.2)
    m.add(HARP, .62, -6, (0, 3), 0, fade=(.02, 1.6), wet=.4)
    m.add(BREATH, .5, -11, (9.7, 1.9), 0, low=400, fade=(.2, .8), wet=.5)
    box(m, .42, (0, 7, 3, 12, 10, 7), -7, .19)
    return m.render(-11, 1.9, .5)


def select_b():
    """Réveil du Baku : magie sombre, grave, boîte à musique ralentie une octave plus bas."""
    m = Mix(3.9)
    m.add(DARK, .34, -2, (0, 4), -1, fade=(.03, 1.8), wet=.25)
    m.add(BOOM, .34, -3, (0, 3.2), -3, high=1500, fade=(.02, 1.4), wet=.1)
    m.add(GHOST, .8, -11, (.3, 2.3), -1, fade=(.2, 1), wet=.6)
    box(m, .5, (-12, -5, -9, 0), -7, .27)
    return m.render(-11, 2.1, .5)


def transition_a():
    """Le rideau de rêve se ferme : aspiration, grand souffle, scintillement."""
    m = Mix(2.6)
    m.add(BREATH, .75, -5, (9.7, 1.9), -2, reverse=True, fade=(.3, .3), wet=.4)
    m.add("W_a_P_Cinematic_Whoosh_Hit_8.wav", .95, -1, (0, 5), 2, high=6000, fade=(.3, 1), wet=.2)
    m.add(AIR, .9, -5, (0, 2), -2, fade=(.1, .8), wet=.3)
    m.add(CHIMES, 1.1, -11, (2, 2), -.9, fade=(.4, 1), wet=.5)
    box(m, .95, (0, 7, 12, 15), -10, .1)
    return m.render(-12, 1.6, .5)


def transition_b():
    """Glissando de harpe porté par un souffle grave."""
    m = Mix(2.6)
    m.add(PUSH, .8, -3, (0, 1.3), -5, fade=(.2, .6), wet=.2)
    m.add("WHSH_Whoosh Low 07_JSE_TW1.wav", .85, -3, (6.9, 1.9), 2, fade=(.3, .6), wet=.1)
    m.add(HARP, .75, -4, (0, 2.6), 0, fade=(.02, 1.2), wet=.5)
    m.add(BREATH, .95, -8, (26.3, 1.9), 0, low=300, fade=(.3, .8), wet=.5)
    return m.render(-12, 1.6, .5)


def die_a():
    """Chute feutrée, puis la boîte à musique ralentit et son ressort lâche."""
    m = Mix(5.0)
    m.add(THUD, .16, -2, THUDS[0], -3, high=1800, wet=.25)
    m.add(BREATH, .7, -8, (.3, 1.8), -4, low=200, fade=(.2, .9), wet=.5)
    start = .45
    for i, n in enumerate((12, 10, 7, 3, 2, 0)):
        m.add(BOX, start, -5 - i * .6, (0, 1.6), n - .2 - i * .06, fade=(.001, .5), wet=.6, pan=.2 * (-1) ** i)
        start += .19 * 1.27 ** i
    m.add(FALL, 1.35, -3, (0, 1), -2, wet=.3)
    m.add(SWING, 1.3, -10, (0, 1.4), -4, fade=(.1, .6), wet=.2)
    m.add(WIND_UP, 3.0, -17, (0, 1.2), -5, high=6000, wet=.4)
    m.add(BELLS, 1.7, -11, (0, 4), -12.2, fade=(.5, 2), wet=.6)
    return m.render(-13.5, 2.2, .5)


def die_b():
    """Engloutie par le cauchemar : souffle fantôme, impact, grave qui descend."""
    m = Mix(5.0)
    m.add(AIR_HIT, .2, -5, (0, 1.6), -4, fade=(.01, .7), wet=.4)
    m.add(GHOST, .75, -5, (.3, 2.6), -4, fade=(.2, 1), wet=.6)
    m.add(BOOM, 1.35, -2, (0, 3.3), -4, high=2200, fade=(.3, 1.8), wet=.2)
    m.add(FALL, 1.38, -4, (0, 1), 0, wet=.3)
    m.add(DARK, 1.6, -9, (.2, 4), -5, fade=(.4, 2), wet=.5)
    m.add(BOX_LOW, 2.5, -9, (0, 1.6), -5, fade=(.001, .6), wet=.8)
    m.add(BOX_LOW, 3.1, -11, (0, 1.6), -17, fade=(.001, .6), wet=.8)
    return m.render(-13.5, 2.4, .5)


def four(make):
    return [partial(make, k) for k in range(4)]


RECIPES = {
    "attack": {"A": four(attack_a), "B": four(attack_b)},
    "cast": {"A": four(cast_a), "B": four(cast_b)},
    "select": {"A": [select_a], "B": [select_b]},
    "transition": {"A": [transition_a], "B": [transition_b]},
    "die": {"A": [die_a], "B": [die_b]},
}

CHOSEN = {"attack": "A", "cast": "A", "select": "B", "transition": "A", "die": "B"}     # choix du 2026-12-24

if __name__ == "__main__":
    main(RECIPES, ROOT / "mod/Doremi/sounds", CHOSEN)
