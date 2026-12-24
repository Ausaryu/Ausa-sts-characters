"""Mixeur de bruitages commun aux personnages (numpy, scipy et ffmpeg requis).

Chaque son superpose des échantillons de la banque Sonniss GDC (libre de droits, usage dans un jeu autorisé ; les
fichiers bruts ne se redistribuent pas et ne vont donc pas dans le dépôt). Les recettes sont dans
<Personnage>/scripts/sounds.py. SONNISS_DIR remplace l'emplacement de la banque.
"""
import argparse
import base64
import functools
import os
import subprocess
from pathlib import Path

import numpy as np
from scipy import signal

LIB = Path(os.environ.get("SONNISS_DIR", "/run/media/ausa/SSD/Vault/Brain/10_GAME_MAKING/Audio/.Sonniss GDC"))
RATE = 48000


@functools.cache
def index():
    rows = (line.rstrip("\n").split("\t") for line in open(LIB / "_index.tsv", encoding="utf-8"))
    return {r[2]: LIB / r[4].replace("\\", "/") for r in rows}


@functools.cache
def load(name, start, length):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-ss", str(start), "-t", str(length), "-i", index()[name],
                          "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, "<f4").reshape(-1, 2).astype(float)


def level(x, window=.02):
    """Enveloppe RMS glissante."""
    n = int(window * RATE)
    return np.sqrt(np.maximum(signal.fftconvolve((x ** 2).mean(1), np.ones(n) / n, "same"), 1e-12))


def band(x, low, high):
    if low:
        x = signal.sosfilt(signal.butter(2, low, "high", fs=RATE, output="sos"), x, axis=0)
    if high:
        x = signal.sosfilt(signal.butter(2, high, "low", fs=RATE, output="sos"), x, axis=0)
    return x


class Mix:
    def __init__(self, seconds, seed=0):
        self.dry = np.zeros((int(seconds * RATE), 2))
        self.send = np.zeros_like(self.dry)
        self.rng = np.random.default_rng(seed)

    def add(self, name, hit, gain, seg=(0, 6), semis=0., low=0, high=0, fade=(.004, .08), wet=.25, pan=0., reverse=False, width=1.):
        """Pose un extrait pour que son moment le plus fort tombe à `hit` secondes, à `gain` dB."""
        x = load(name, *seg)
        if reverse:
            x = x[::-1]
        if semis:
            x = signal.resample(x, int(len(x) / 2 ** (semis / 12)))
        x = band(x, low, high)
        mid = x.mean(1, keepdims=True)
        x = mid + (x - mid) * width
        env = level(x)
        x = x * 10 ** (gain / 20) / env.max()
        a, b = (min(int(f * RATE), len(x)) for f in fade)
        x[:a] *= np.linspace(0, 1, a)[:, None] ** 1.5
        x[len(x) - b:] *= np.linspace(1, 0, b)[:, None] ** 1.5
        x = x * [np.sqrt(1 - pan), np.sqrt(1 + pan)]
        at = int(hit * RATE) - int(env.argmax())
        if at < 0:      # l'élan qui précède le début du son est coupé en fondu
            x = x[-at:].copy()
            n = min(int(.01 * RATE), len(x))
            x[:n] *= np.linspace(0, 1, n)[:, None]
            at = 0
        n = min(len(x), len(self.dry) - at)
        self.dry[at:at + n] += x[:n]
        self.send[at:at + n] += x[:n] * wet
        return self

    def echo(self, start, period=.29, repeat=.74, count=12, high=3200, low=140):
        """Écho rythmé qui s'assourdit, comme à la mort des personnages du jeu."""
        n, a = int(period * RATE), int(start * RATE)
        tap = np.zeros_like(self.dry)
        tap[a:] = self.dry[a:]
        for i in range(1, count):
            tap = np.roll(band(tap, low, high), n, axis=0) * repeat
            tap[:n] = 0
            self.dry += tap
        return self

    def master(self, like, room=.5, wet=.3):
        """Réverbération courte, puis alignement sur la sortie mesurée du jeu : spectre, chute, largeur et niveau."""
        lufs, bands, t20, t40, side = LIKE[like]
        t = np.arange(int(room * 1.6 * RATE)) / RATE
        noise = self.rng.standard_normal((len(t), 2)) * np.exp(-6.9 * t / room)[:, None]
        noise[:int(.008 * RATE)] = 0
        ir = band(noise, 200, 6000)
        ir /= np.sqrt((ir ** 2).sum(0))
        x = band(self.dry + wet * signal.fftconvolve(self.send, ir, axes=0)[:len(self.dry)], 28, 0)
        for _ in range(3):
            x = tilt(x, bands)
            x = fall(x, t20, t40)
        mid, diff = x.mean(1, keepdims=True), (x[:, :1] - x[:, 1:]) / 2
        ratio = 10 * np.log10((diff ** 2).sum() / (mid ** 2).sum() + 1e-9)
        x = mid + diff * 10 ** (min(side - ratio, 6) / 20) * [1, -1]
        for _ in range(3):      # le limiteur baisse un peu le niveau : on le rattrape
            x *= 10 ** ((lufs - loudness(x)) / 20)
            top, over = 10 ** (-2 / 20), np.abs(x) > 10 ** (-5 / 20)
            knee = 10 ** (-5 / 20)
            x[over] = np.sign(x[over]) * (knee + (top - knee) * np.tanh((np.abs(x[over]) - knee) / (top - knee)))
        n = int(.12 * RATE)
        x[-n:] *= np.linspace(1, 0, n)[:, None] ** 2
        return x


# Sortie réelle des événements FMOD du jeu, mesurée le 2026-12-24 (réglages de volume à 100 %) :
# sonie momentanée maximale (LUFS), part de chaque bande EDGES (dB), secondes entre le début et -20 puis -40 dB, côtés / centre (dB).
EDGES = (20, 80, 150, 300, 600, 1200, 2500, 5000, 10000, 20000)
LIKE = {
    "attack_blade": (-17.8, (-8, -10, -10, -10, -9, -9, -9, -9, -14), .32, .50, -11),       # ironclad, silent
    "attack_magic": (-17.0, (-9, -8, -11, -10, -9, -7, -9, -11, -15), .48, .95, -9),        # necrobinder, defect
    "cast_soft": (-26.5, (-28, -19, -15, -9, -4, -5, -13, -19, -28), .95, 1.5, -6),         # necrobinder, silent
    "cast_body": (-25.0, (-17, -10, -9, -9, -6, -7, -11, -14, -20), .90, 1.3, -9),          # ironclad, regent
    "select": (-13.8, (-8, -10, -11, -8, -7, -10, -13, -15, -20), 1.05, 1.75, -7.5),
    "transition": (-20.5, (-10, -8, -8, -7, -7, -13, -17, -18, -21), 1.35, 2.4, -10),
    "die": (-18.5, (-9, -9, -9, -8, -7, -9, -13, -17, -23), 2.7, 3.9, -11),
}


def loudness(x):
    """Sonie momentanée maximale (fenêtre de 400 ms, pondération K de la norme BS.1770)."""
    x = signal.lfilter([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, .73248077421585], x, axis=0)
    x = signal.lfilter([1, -2, 1], [1, -1.99004745483398, .99007225036621], x, axis=0)
    n = int(.4 * RATE)
    total = np.cumsum(np.pad((x ** 2).sum(1), (n, n)))
    return -.691 + 10 * np.log10((total[n:] - total[:-n]).max() / n + 1e-14)


def tilt(x, target):
    """Égalisation douce vers la répartition par bande `target`."""
    size = 2 ** int(np.ceil(np.log2(len(x) + RATE // 2)))
    spec, f = np.fft.rfft(x, size, axis=0), np.fft.rfftfreq(size, 1 / RATE)
    power = (np.abs(spec) ** 2).sum(1)
    now = np.array([power[(f >= a) & (f < b)].sum() for a, b in zip(EDGES, EDGES[1:])])
    gain = np.clip(np.array(target) - 10 * np.log10(now / now.sum() + 1e-9), -12, 9)
    centers = np.sqrt(np.array(EDGES[:-1], float) * EDGES[1:])
    curve = np.interp(np.log(np.maximum(f, 1)), np.log(centers), gain)
    return np.fft.irfft(spec * 10 ** (curve / 20)[:, None], size, axis=0)[:len(x)]


def fall(x, t20, t40):
    """Un seul geste : après le sommet, l'enveloppe ne dépasse pas la chute mesurée dans le jeu."""
    e = 20 * np.log10(level(x))
    peak = int(e.argmax())
    first = int(np.argmax(e > e.max() - 40))
    t = (np.arange(len(x)) - first) / RATE
    p = (peak - first) / RATE
    slope = 20 / max(t40 - t20, .05)
    limit = np.interp(t, (p, max(t20, p + .05), max(t40, p + .1)), (0, -20, -40)) - np.maximum(t - max(t40, p + .1), 0) * slope
    cut = np.where(t > p, np.minimum(limit - (e - e.max()), 0), 0)
    n = int(.03 * RATE)
    return x * 10 ** (signal.fftconvolve(np.pad(cut, n, "edge"), np.ones(n) / n, "same")[n:-n] / 20)[:, None]


def mp3(x):
    return subprocess.run(["ffmpeg", "-v", "error", "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-", "-c:a", "libmp3lame",
                           "-b:a", "160k", "-map_metadata", "-1", "-f", "mp3", "-"], input=x.astype("<f4").tobytes(), capture_output=True, check=True).stdout


def resource(files):
    """Ressource Godot : les variantes sont tirées au hasard, jamais deux fois de suite la même."""
    out = [f'[gd_resource type="AudioStreamRandomizer" load_steps={len(files) + 1} format=3]\n']
    for i, data in enumerate(files):
        out.append(f'[sub_resource type="AudioStreamMP3" id="{i}"]\ndata = PackedByteArray("{base64.b64encode(data).decode()}")\n')
    out.append(f"[resource]\nrandom_pitch = {1.03 if len(files) > 1 else 1.0}\nstreams_count = {len(files)}")
    out += [f'stream_{i}/stream = SubResource("{i}")' for i in range(len(files))]
    return "\n".join(out) + "\n"


def main(recipes, sounds):
    """recipes : {"attack": [fonction, …variantes], …}"""
    p = argparse.ArgumentParser()
    p.add_argument("--preview", type=Path, help="écrit les sons en .mp3 dans ce dossier, sans toucher au mod")
    args = p.parse_args()
    for name, variants in recipes.items():
        files = [mp3(make()) for make in variants]
        if args.preview:
            args.preview.mkdir(parents=True, exist_ok=True)
            for i, data in enumerate(files, 1):
                (args.preview / f"{name}{i}.mp3").write_bytes(data)
        else:
            (sounds / f"{name}.tres").write_text(resource(files))
        print(f"{name} : {len(files)} variante(s), {sum(map(len, files)) // 1024} Ko")
