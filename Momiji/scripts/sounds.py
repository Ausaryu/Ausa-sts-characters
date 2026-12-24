#!/usr/bin/env python3
"""Synthétise les sons de Momiji (cloche de guet, cor, lame, bois, vent) dans mod/Momiji/sounds/*.tres. Aucun échantillon externe.

Avec un dossier en argument, écrit aussi des .wav pour les écouter.
"""
import base64
import math
import random
import struct
import sys
import wave
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "mod/Momiji/sounds"
RATE = 32000
TAU = 2 * math.pi


def note(n):
    return 440 * 2 ** ((n - 69) / 12)


class Sound:
    def __init__(self, seconds):
        self.data = [0.0] * int(seconds * RATE)
        self.rng = random.Random(2007)

    def add(self, start, length, wave_at):
        first = int(start * RATE)
        for i in range(min(int(length * RATE), len(self.data) - first)):
            self.data[first + i] += wave_at(i / RATE)

    def partials(self, start, length, f, parts, gain, attack=.002):
        """Somme de sinus amortis : (rapport, force, durée)."""
        parts = [(TAU * f * m, g, d) for m, g, d in parts if f * m < RATE * .45]
        self.add(start, length, lambda t: gain * min(t / attack, 1) * sum(g * math.sin(w * t) * math.exp(-t / d) for w, g, d in parts))

    def bell(self, start, midi, gain=.4, ring=1.2):
        """Cloche de bronze : bourdon, tierce mineure et battement entre deux partiels voisins."""
        self.partials(start, ring * 4, note(midi), ((.5, .5, ring), (1, 1, ring * .8), (1.006, .5, ring * .8), (1.19, .45, ring * .5),
                      (1.5, .3, ring * .4), (2, .4, ring * .35), (2.74, .25, ring * .2), (4.1, .16, ring * .1), (5.4, .1, ring * .06)), gain)

    def steel(self, start, f, gain=.25, ring=.22):
        """Tintement d'une lame."""
        self.partials(start, ring * 5, f, ((1, .7, ring), (1.47, 1, ring * .8), (2.09, .8, ring * .6), (2.83, .6, ring * .5), (3.61, .4, ring * .3)), gain, .001)

    def wood(self, start, f, gain=.6):
        """Pièce de shogi posée sèchement sur le plateau."""
        self.partials(start, .2, f, ((1, 1, .022), (2.3, .7, .012), (4.2, .5, .006), (.31, .8, .05)), gain, .0006)

    def horn(self, start, length, midi, gain=.3, bend=0.):
        """Cor d'alerte : harmoniques qui s'ouvrent avec le souffle, léger vibrato."""
        phase = [0.0]

        def at(t):
            x = t / length
            swell = min(t / .09, 1) * min((1 - x) / .3, 1)
            f = note(midi - 1.2 * math.exp(-t * 22) + bend * x + .09 * math.sin(TAU * 5.2 * t) * min(t / .4, 1))
            phase[0] += TAU * f / RATE
            open_ = .35 + .5 * swell
            return gain * swell * sum(math.sin(k * phase[0]) * open_ ** k * (1.5 if k in (2, 3) else 1) for k in range(1, 9))
        self.add(start, length, at)

    def wind(self, start, length, low, high, gain, peak=.4, width=.5):
        """Souffle : bruit blanc dans un filtre passe-bande dont la fréquence glisse."""
        state = [0.0, 0.0]

        def at(t):
            x = t / length
            f = 2 * math.sin(math.pi * min(low * (high / low) ** x, RATE / 7) / RATE)
            state[0] += f * state[1]
            state[1] += f * (self.rng.uniform(-1, 1) - state[0] - width * state[1])
            return gain * (x / peak if x < peak else (1 - x) / (1 - peak)) ** 1.6 * state[1]
        self.add(start, length, at)

    def drum(self, start, high, low, length, gain):
        phase = [0.0]

        def at(t):
            phase[0] += TAU * (low + (high - low) * math.exp(-t * 28)) / RATE
            return gain * min(t / .003, 1) * (1 - t / length) * math.exp(-t / (length / 4)) * math.sin(phase[0])
        self.add(start, length, at)

    def pcm(self, level):
        wet = self.data[:]
        for delay, gain in ((.029, .28), (.043, .24), (.067, .2), (.109, .15)):     # petite réverbération
            d = int(delay * RATE)
            for i in range(d, len(wet)):
                wet[i] += gain * .5 * wet[i - d]
        peak = max(map(abs, wet))
        fade = int(.06 * RATE)
        return b"".join(struct.pack("<h", int(32767 * level * v / peak * min(1, (len(wet) - i) / fade))) for i, v in enumerate(wet))


def select():
    s = Sound(2.4)
    s.wind(0, .3, 900, 5200, .3, .8)            # dégainer, puis la cloche de guet
    s.steel(.22, 2350, .16, .35)
    s.drum(.3, 150, 58, .5, .5)
    s.bell(.3, 62, .5, 1.1)
    s.wind(.5, 1.6, 1800, 700, .09)
    return s


def attack():
    s = Sound(.7)
    s.wind(0, .2, 900, 5200, .7, .75)
    s.steel(.13, 2750, .2, .13)
    s.wind(.13, .16, 4200, 900, .55, .05)
    s.drum(.13, 230, 66, .32, .8)
    return s


def cast():
    s = Sound(1.0)
    s.wood(.02, 1250, .5)
    s.wood(.13, 980, .8)
    s.wind(.08, .7, 2600, 1100, .22, .25)
    s.bell(.14, 81, .1, .25)
    return s


def die():
    s = Sound(3.2)
    s.drum(0, 170, 46, .7, .7)
    for start, f, gain in ((.42, 2300, .2), (.60, 2520, .13), (.71, 2410, .08), (.78, 2600, .05)):   # l'épée tombe et rebondit
        s.steel(start, f, gain, .16)
        s.wood(start, 420, gain)
    s.bell(.95, 50, .5, 1.3)
    s.wind(.6, 2.4, 1500, 320, .2)
    return s


def transition():
    s = Sound(2.1)
    s.wind(0, 1.9, 320, 3000, .8, .5)
    s.wind(.15, 1.6, 2400, 5200, .3, .45)
    s.horn(.12, .42, 57, .24)
    s.horn(.5, 1.2, 64, .3, -.2)
    s.drum(.12, 140, 52, .6, .8)
    s.drum(.5, 150, 56, .7, 1)
    return s


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for make, level in ((select, .6), (attack, .65), (cast, .5), (die, .65), (transition, .6)):
        pcm = make().pcm(level)
        (OUT / f"{make.__name__}.tres").write_text(
            '[gd_resource type="AudioStreamWAV" format=4]\n\n[resource]\n'
            f'data = PackedByteArray("{base64.b64encode(pcm).decode()}")\nformat = 1\nmix_rate = {RATE}\n')
        if len(sys.argv) > 1:
            Path(sys.argv[1]).mkdir(parents=True, exist_ok=True)
            with wave.open(f"{sys.argv[1]}/{make.__name__}.wav", "wb") as f:
                f.setparams((1, 2, RATE, 0, "NONE", ""))
                f.writeframes(pcm)
        print(f"{make.__name__} : {len(pcm) / 2 / RATE:.1f} s")


if __name__ == "__main__":
    main()
