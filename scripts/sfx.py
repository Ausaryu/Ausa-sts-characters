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

    def render(self, loud, room=.9, wet=.5, ceiling=-1.5):
        """Réverbération, compression légère, puis niveau : `loud` = RMS maximal visé, en dB."""
        t = np.arange(int(room * 1.6 * RATE)) / RATE
        noise = self.rng.standard_normal((len(t), 2)) * np.exp(-6.9 * t / room)[:, None]
        noise[:int(.012 * RATE)] = 0
        ir = band(noise, 180, 5200)
        ir /= np.sqrt((ir ** 2).sum(0))
        x = self.dry + wet * signal.fftconvolve(self.send, ir, axes=0)[:len(self.dry)]
        x = band(x, 28, 0)
        env = level(x, .03)
        x *= (np.maximum(env / env.max(), .25) ** -.22)[:, None]        # remonte un peu les queues
        x *= 10 ** (loud / 20) / level(x).max()
        top = 10 ** (ceiling / 20)
        knee = top * .7
        over = np.abs(x) > knee
        x[over] = np.sign(x[over]) * (knee + (top - knee) * np.tanh((np.abs(x[over]) - knee) / (top - knee)))
        n = int(min(.25, len(x) / RATE / 4) * RATE)
        x[-n:] *= np.linspace(1, 0, n)[:, None] ** 2
        return x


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


def main(recipes, sounds, chosen):
    """recipes : {"attack": {"A": [fonction, …variantes], "B": […]}, …} ; chosen : la proposition installée pour chaque son."""
    p = argparse.ArgumentParser()
    p.add_argument("--preview", type=Path, help="écrit toutes les propositions en .mp3 dans ce dossier, sans toucher au mod")
    p.add_argument("--pick", nargs="*", default=[], metavar="son=A", help="remplace une proposition choisie")
    args = p.parse_args()
    picks = chosen | dict(s.split("=") for s in args.pick)
    for name, choices in recipes.items():
        wanted = choices if args.preview else {picks[name]: choices[picks[name]]}
        for letter, variants in wanted.items():
            files = [mp3(make()) for make in variants]
            if args.preview:
                args.preview.mkdir(parents=True, exist_ok=True)
                for i, data in enumerate(files, 1):
                    (args.preview / f"{name}_{letter}{i}.mp3").write_bytes(data)
            else:
                (sounds / f"{name}.tres").write_text(resource(files))
            print(f"{name} {letter} : {len(files)} variante(s), {sum(map(len, files)) // 1024} Ko")
