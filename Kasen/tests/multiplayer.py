"""Écrit les scénarios à deux joueurs du jeu (MultiplayerScenarioRunner), joués par scripts/test_game.sh.

python3 tests/multiplayer.py <dossier> : un fichier .txt par suite « multi-* ».
Les deux joueurs agissent en même temps, puis le jeu compare l'état complet des deux machines (« expect in-sync »).
"""
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
PARTS = 4
BOSS = "fight WATERFALL_GIANT_BOSS"
RELICS = ["RICE_BALL", "SPARE_BANDAGE", "STRAW_BELL", "TRAINING_WEIGHTS", "MEASURING_BOX", "SHED_SCALE", "SWEETS_BAG",
          "TIGER", "EAGLE", "RAIJU", "YOUNG_DRAGON", "BANDAGED_ARM"]


def cards():
    """Identifiant et cible de chaque carte, lus dans les sources."""
    found = []
    for source in sorted((HERE.parent / "mod/src/Cards").glob("*Cards.cs")):
        for name, head in re.findall(r"public sealed class (\w+)(?:\(\))?\s*:(.*?)[;{]", source.read_text(encoding="utf-8"), re.S):
            if "AnimalChoice" in head:
                continue
            identifier = re.sub(r"(?<!^)(?=[A-Z])", "_", name).upper()
            found.append((identifier, " 2" if "AnyEnemy" in head or "HoldingStrike" in head else ""))
    return found


def together(host, client):
    return ["together", f"  host: {host}", f"  client: {client}", "end"]


def start(seed):
    return [f"host: {BOSS} {seed}", "all: wait combat-started", "all: block 500"]


def next_turn():
    return ["all: endturn", "all: wait turn-started", "all: block 500"]


def every_card(part):
    """Chaque carte est jouée une fois par l'hôte et une fois par le client, face à une autre carte."""
    deck = cards()
    lines = ["players KASEN KASEN"]
    for step, i in enumerate(range(part, len(deck), PARTS)):
        (mine, at), (yours, there) = deck[i], deck[(i + len(deck) // 2) % len(deck)]
        lines += start(i + 1) if step % 4 == 0 else next_turn()
        lines += together(f"card {mine}", f"card {yours}") + ["all: energy 5"]
        lines += together(f"play {mine}{at}", f"play {yours}{there}") + ["all: expect in-sync"]
    return lines + next_turn()


def late():
    """Le client reçoit d'un coup, en retard, tout ce que l'hôte a joué."""
    lines = ["players KASEN KASEN"]
    powers = ["HUNTING_INSTINCT", "ONI_NATURE", "THOUSAND_DAYS", "MOUNTAIN_QUEEN", "FOURTH_PLACE", "LIGHTNING_STORM", "HUNDRED_HANDS",
              "ETERNAL_VOW"]
    plays = [["ARM_LAUNCH 2", "WHISTLE", "CRUSH 2"], ["VOW_PATIENCE", "TRIP 2"], ["VISE 2", "FORCEFUL_RETURN"],
             ["WHOLE_PACK 2", "BECOME_ONE"], ["VOW_SILENCE", "FEAST"], ["CROSSED_ATTACK", "BROKEN_SEAL 2"]]
    for turn, hand in enumerate(plays):
        lines += start(turn + 1) if turn % 3 == 0 else next_turn()
        lines.append("all: energy 9")
        if turn % 3 == 0:
            for power in powers[:4] if turn == 0 else powers[4:]:
                lines += [f"all: card KASEN_{power}", f"all: play KASEN_{power}"]
        lines += [f"host: card KASEN_{play.split()[0]}" for play in hand]
        lines += ["client: hold"] + [f"host: play KASEN_{play}" for play in hand] + ["client: release", "all: expect in-sync"]
    return lines + next_turn()


def items(partner):
    """Reliques et potions des deux côtés, victoire, puis reprise de la partie depuis la sauvegarde de l'hôte."""
    lines = [f"players {partner} KASEN"]
    lines += [f"all: relic add KASEN_{relic}" for relic in RELICS]
    lines += start(1)
    for potion, target in (("BEAST_TONIC", ""), ("GRIPPING_BALM", " 2"), ("HUNDRED_REMEDIES", "")):
        lines += [f"client: potion KASEN_{potion}", f"client: drink 0{target}", "all: expect in-sync"]
    for card in ("KASEN_ARM_LAUNCH", "KASEN_WHISTLE", "KASEN_VOW_FASTING"):
        lines += ["all: energy 3", f"all: card {card}", f"all: play {card}{' 2' if 'LAUNCH' in card else ''}"]
    lines += ["all: expect in-sync", *next_turn(), *next_turn(), "all: expect in-sync"]
    # Les animaux, leur niveau et l'acte répondu sont sauvegardés avec la partie.
    lines += ["host: win", "all: wait 3", "all: expect in-sync", "all: reload", "all: expect in-sync"]
    return lines + start(2) + ["all: card KASEN_WHISTLE", "all: play KASEN_WHISTLE", "all: expect in-sync"] + next_turn()


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    scripts = {f"multi-cards-{part + 1}": every_card(part) for part in range(PARTS)}
    scripts |= {"multi-late": late(), "multi-items": items("KASEN"), "multi-ironclad": items("IRONCLAD")}
    for name, lines in scripts.items():
        (out / f"{name}.txt").write_text("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
