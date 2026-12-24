#!/usr/bin/env python3
"""Synthétise les sons de Doremy (boîte à musique, souffle, bulles) dans mod/Doremi/sounds/*.tres. Aucun échantillon externe.

Avec un dossier en argument, écrit aussi des .wav pour les écouter.
"""
import base64
import math
import random
import struct
import sys
import wave
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "mod/Doremi/sounds"
RATE = 32000
TAU = 2 * math.pi


def note(n):
    return 440 * 2 ** ((n - 69) / 12)


class Sound:
    def __init__(self, seconds):
        self.data = [0.0] * int(seconds * RATE)
        self.rng = random.Random(1999)

    def add(self, start, length, wave_at):
        first = int(start * RATE)
        for i in range(min(int(length * RATE), len(self.data) - first)):
            self.data[first + i] += wave_at(i / RATE)

    def bell(self, start, midi, gain=.3, decay=.5):
        """Lame de boîte à musique : partiels inharmoniques, les aigus s'éteignent plus vite."""
        f = note(midi)
        parts = [(m, g, k) for m, g, k in ((1, 1, 1), (2.01, .35, .6), (3.93, .22, .3), (6.8, .1, .12)) if f * m < RATE * .45]
        self.add(start, decay * 5, lambda t: gain * min(t / .002, 1) * sum(
            g * math.sin(TAU * f * m * t) * math.exp(-t / (decay * k)) for m, g, k in parts))

    def bubble(self, start, low, high, length=.14, gain=.25):
        phase = [0.0]

        def at(t):
            x = t / length
            phase[0] += TAU * low * (high / low) ** x / RATE
            return gain * math.sin(math.pi * x) ** 1.5 * math.sin(phase[0])
        self.add(start, length, at)

    def wind(self, start, length, low, high, gain, peak=.4, width=.5):
        """Souffle : bruit blanc dans un filtre passe-bande (Chamberlin) dont la fréquence glisse."""
        state = [0.0, 0.0]

        def at(t):
            x = t / length
            f = 2 * math.sin(math.pi * min(low * (high / low) ** x, RATE / 7) / RATE)
            state[0] += f * state[1]
            state[1] += f * (self.rng.uniform(-1, 1) - state[0] - width * state[1])
            return gain * (x / peak if x < peak else (1 - x) / (1 - peak)) ** 1.6 * state[1]
        self.add(start, length, at)

    def thump(self, start, high, low, length, gain):
        phase = [0.0]

        def at(t):
            phase[0] += TAU * (low + (high - low) * math.exp(-t * 28)) / RATE
            return gain * min(t / .003, 1) * (1 - t / length) * math.exp(-t / (length / 4)) * math.sin(phase[0])
        self.add(start, length, at)

    def pcm(self, level):
        wet = self.data[:]
        for delay, gain in ((.031, .30), (.047, .24), (.071, .2), (.113, .14)):     # petite réverbération
            d = int(delay * RATE)
            for i in range(d, len(wet)):
                wet[i] += gain * .5 * wet[i - d]
        peak = max(map(abs, wet))
        fade = int(.05 * RATE)
        return b"".join(struct.pack("<h", int(32767 * level * v / peak * min(1, (len(wet) - i) / fade)))
                        for i, v in enumerate(wet))


def select():
    s = Sound(2.2)
    s.wind(0, 1.1, 500, 2400, .12)
    for i, n in enumerate((76, 80, 83, 87, 92)):
        s.bell(.05 + i * .11, n, .32, .45)
    s.bell(.68, 64, .22, .6)
    s.bubble(.72, 380, 900)
    return s


def attack():
    s = Sound(.75)
    s.wind(0, .26, 700, 3600, .55, .7)
    s.thump(.13, 260, 62, .4, .9)
    s.wind(.14, .22, 2400, 500, .4, .05)
    s.bell(.15, 88, .16, .16)
    s.bell(.19, 95, .10, .12)
    return s


def cast():
    s = Sound(1.2)
    s.wind(0, .8, 600, 3000, .14)
    for i, (low, high) in enumerate(((300, 620), (420, 840), (560, 1200))):
        s.bubble(i * .075, low, high, .15, .26)
    for i, n in enumerate((80, 85, 87, 92)):
        s.bell(.14 + i * .055, n, .2, .3)
    return s


def die():
    s = Sound(3.2)
    start = 0
    for i, n in enumerate((87, 83, 80, 76, 75, 68)):      # la boîte à musique ralentit, puis s'arrête
        s.bell(start, n, .32, .5 + i * .06)
        start += .16 * 1.32 ** i
    s.wind(.3, 2.4, 1500, 260, .2)
    s.thump(.02, 170, 48, .7, .3)
    return s


def transition():
    s = Sound(1.9)
    s.wind(0, 1.7, 260, 2800, .6, .5)
    s.wind(.1, 1.5, 180, 900, .35, .5)
    for i, n in enumerate((68, 75, 80, 83, 87, 92, 95)):
        s.bell(.2 + i * .09, n, .12, .4)
    return s


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for make, level in ((select, .6), (attack, .7), (cast, .5), (die, .65), (transition, .6)):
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
