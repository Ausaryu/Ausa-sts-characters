"""Écrit les scénarios à deux joueurs du jeu (MultiplayerScenarioRunner), joués par scripts/test_game.sh.

python3 tests/multiplayer.py <dossier> : un fichier .txt par suite « multi-* ».
Les deux joueurs agissent en même temps, puis le jeu compare l'état complet des deux machines (« expect in-sync »).
MultiplayerTests.cs vérifie en plus que les cartes Inconscientes de chacun visent sa propre cible, et que chaque carte déplacée est à sa place.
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


def hand():
    """Les deux joueurs déplacent, piochent et défaussent en même temps, puis jouent toutes les communes Inconscientes."""
    def give(*cards):
        return [f"all: card KOISHI_{card}" for card in cards]

    lines = ["players KOISHI KOISHI", *start(1), "all: energy 5", *give("HAT_TOSS", "ON_A_WHIM", "HAT_PULLED_LOW", "STRAY_THORN")]
    lines += together("play KOISHI_HAT_TOSS 2", "play KOISHI_ON_A_WHIM") + ["all: expect in-sync"]
    lines += together("play KOISHI_ON_A_WHIM", "play KOISHI_HAT_TOSS 3") + ["all: expect in-sync"]
    lines += together("play KOISHI_HAT_PULLED_LOW", "play KOISHI_HAT_PULLED_LOW") + ["all: expect in-sync", *next_turn()]

    # Le client reçoit d'un coup, en retard, le choix et le déplacement de l'hôte.
    lines += start(2) + ["all: energy 5", *give("HAT_TOSS", "HAT_PULLED_LOW", "RIGHT_BEHIND_YOU")]
    lines += ["client: hold", "host: play KOISHI_HAT_PULLED_LOW", "host: play KOISHI_HAT_TOSS 3", "client: release", "all: expect in-sync", *next_turn()]

    # Une à la fois : le choix automatique défausse les cartes de droite, donc les dernières données.
    lines += start(3) + ["all: energy 9"]
    for card in ("CLEAR_OUT", "DRIFTING_PETAL 2", "THREE_TWIRLS", "STROLL"):
        lines += give(card.split()[0]) + together(f"play KOISHI_{card}", f"play KOISHI_{card}") + ["all: expect in-sync"]
    lines += next_turn()

    lines += start(4) + ["all: energy 9", *give("IDLE_GESTURE", "BRAMBLE_LASH")]
    lines += together("play KOISHI_IDLE_GESTURE 2", "play KOISHI_BRAMBLE_LASH 3") + ["all: expect in-sync", *next_turn()]

    lines += start(5) + ["all: energy 9", *give("SMOOTH_PEBBLE", "MIND_ELSEWHERE", "CAREFREE", "SOFT_STEPS"), *next_turn()]
    lines += start(6) + ["all: energy 1", *give("PEBBLES", "UNKNOWN_CALLER", "DRIFTING_BLOW"), *next_turn()]
    return lines + start(7) + ["all: energy 1", *give("SKIPPING_STONE", "ABSENT_SWING"), *next_turn()]


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for name, lines in {"multi-instinct": both("KOISHI"), "multi-ironclad": both("IRONCLAD"), "multi-hand": hand()}.items():
        (out / f"{name}.txt").write_text("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
