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
RELICS = ["UPSIDE_DOWN_SANDALS", "MALLET_REPLICA", "WANTED_POSTER", "PAPER_CROWN", "STOLEN_DRUM", "TWO_SIDED_SEAL",
          "FALSE_BOTTOM", "FLAWLESS_MIRROR"]


def cards():
    """Identifiant et cible de chaque carte, lus dans les sources."""
    found = []
    for source in sorted((HERE.parent / "mod/src/Cards").glob("*Cards.cs")):
        for name, head in re.findall(r"public sealed class (\w+)\(\)\s*:(.*?)[;{]", source.read_text(), re.S):
            identifier = re.sub(r"(?<!^)(?=[A-Z])", "_", name).upper()
            found.append((identifier, " 2" if "AnyEnemy" in head else ""))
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
    lines = ["players SEIJA SEIJA"]
    for step, i in enumerate(range(part, len(deck), PARTS)):
        (mine, at), (yours, there) = deck[i], deck[(i + len(deck) // 2) % len(deck)]
        lines += start(i + 1) if step % 4 == 0 else next_turn()
        lines += together(f"card {mine}", f"card {yours}") + ["all: energy 5"]
        lines += together(f"play {mine}{at}", f"play {yours}{there}") + ["all: expect in-sync"]
    return lines + next_turn()


def late():
    """Le client reçoit d'un coup, en retard, tout ce que l'hôte a joué."""
    lines = ["players SEIJA SEIJA"]
    powers = ["AMANOJAKU", "CONTRADICTION", "MOMENTUM", "PENDULUM", "REBELLION", "PECKING_ORDER", "LAW_OF_THE_SMALL", "HOURGLASS"]
    plays = [["STUCK_OUT_TONGUE 2", "SPIN_OUT", "NEEDLE_RAIN 2"], ["INVERTED_WORLD", "SPINNING_TOP 2"],
             ["RIFT_UMBRELLA", "GRAND_REVERSAL"], ["READ_BACKWARDS", "TOPSY_TURVY"],
             ["INSIDE_OUT", "UNDERTOW 2"], ["INVERSE_ECONOMY", "OVERTURN_EVERYTHING"]]
    for turn, hand in enumerate(plays):
        lines += start(turn + 1) if turn % 3 == 0 else next_turn()
        lines.append("all: energy 9")
        if turn % 3 == 0:
            for power in powers[:4] if turn == 0 else powers[4:]:
                lines += [f"all: card SEIJA_{power}", f"all: play SEIJA_{power}"]
        lines += [f"host: card SEIJA_{play.split()[0]}" for play in hand]
        lines += ["client: hold"] + [f"host: play SEIJA_{play}" for play in hand] + ["client: release", "all: expect in-sync"]
    return lines + next_turn()


def items(partner):
    """Reliques et potions des deux côtés, victoire, puis reprise de la partie depuis la sauvegarde de l'hôte."""
    lines = [f"players {partner} SEIJA"]
    lines += [f"all: relic add SEIJA_{relic}" for relic in RELICS]
    lines += start(1)
    for potion, target in (("UPSIDE_DOWN_BOTTLE", " 0"), ("DUPLICITY_SERUM", ""), ("INVERSION_ELIXIR", " 0")):
        lines += [f"client: potion SEIJA_{potion}", f"client: drink 0{target}", "all: expect in-sync"]
    for card in ("SEIJA_REVERSE_NEEDLE", "SEIJA_ELUSIVE_CLOTH", "SEIJA_CHANGE_OF_HEART"):
        lines += ["all: energy 3", f"all: card {card}", f"all: play {card}{' 2' if 'NEEDLE' in card else ''}"]
    lines += ["all: expect in-sync", *next_turn(), *next_turn(), "all: expect in-sync"]
    # Les reliques qui comptent sont sauvegardées avec la partie.
    lines += ["host: win", "all: wait 3", "all: expect in-sync", "all: reload", "all: expect in-sync"]
    return lines + start(2) + ["all: card SEIJA_CHANGE_OF_HEART", "all: play SEIJA_CHANGE_OF_HEART", "all: expect in-sync"] + next_turn()


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    scripts = {f"multi-cards-{part + 1}": every_card(part) for part in range(PARTS)}
    scripts |= {"multi-late": late(), "multi-items": items("SEIJA"), "multi-ironclad": items("IRONCLAD")}
    for name, lines in scripts.items():
        (out / f"{name}.txt").write_text("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
