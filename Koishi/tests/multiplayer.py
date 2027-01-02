"""Écrit les scénarios à deux joueurs du jeu (MultiplayerScenarioRunner), joués par scripts/test_game.sh.

python3 tests/multiplayer.py <dossier> : un fichier .txt par suite « multi-* ».
Les deux joueurs agissent en même temps, puis le jeu compare l'état complet des deux machines (« expect in-sync »).
MultiplayerTests.cs vérifie en plus que les cartes Inconscientes de chacun visent sa propre cible.
"""
import sys
from pathlib import Path

# Deux ennemis, numérotés 2 et 3 après les deux joueurs.
FIGHT = "fight NIBBITS_NORMAL"


def together(host, client):
    return ["together", f"  host: {host}", f"  client: {client}", "end"]


def start(seed):
    return [f"host: {FIGHT} {seed}", "all: wait combat-started", "all: block 500"]


def next_turn():
    return ["all: endturn", "all: wait turn-started", "all: block 500", "all: expect in-sync"]


def both(partner):
    """Chacun sa cible, son énergie et ses cartes ; l'hôte joue KOISHI ou un autre personnage."""
    strike = "STRIKE_" + partner
    lines = [f"players {partner} KOISHI", *start(1)]
    lines += ["all: card KOISHI_IMPULSE", "client: card KOISHI_IMPULSE", *next_turn()]
    lines += [f"host: card {strike}", "client: card STRIKE_KOISHI", "all: card KOISHI_IMPULSE"]
    lines += together(f"play {strike} 2", "play STRIKE_KOISHI 3") + ["all: expect in-sync", *next_turn()]
    lines += ["all: card KOISHI_IMPULSE", *next_turn()]

    # Le client reçoit d'un coup, en retard, tout ce que l'hôte a joué.
    lines += start(2) + ["all: energy 3", f"host: card {strike}", "all: card KOISHI_WANDERING", "all: card KOISHI_IMPULSE"]
    lines += ["client: hold", "host: play KOISHI_WANDERING", f"host: play {strike} 3", "client: release", "all: expect in-sync"]
    lines += ["client: play KOISHI_WANDERING", "all: expect in-sync", *next_turn()]

    # Reprise depuis la sauvegarde de l'hôte.
    lines += ["host: win", "all: wait 3", "all: expect in-sync", "all: reload", "all: expect in-sync"]
    return lines + start(3) + ["all: card KOISHI_IMPULSE", *next_turn()]


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for name, lines in {"multi-instinct": both("KOISHI"), "multi-ironclad": both("IRONCLAD")}.items():
        (out / f"{name}.txt").write_text("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
