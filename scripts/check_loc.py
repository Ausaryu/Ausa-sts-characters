#!/usr/bin/env python3
"""Vérifie la localisation du mod par rapport au code C# (mod/src). Sans argument ; code de sortie 1 s'il y a une erreur."""
import json
import re
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "mod/src"
LOC = ROOT / "mod/Momiji/localization"
LANGS = ("eng", "fra")
PREFIX = "MOMIJI-"
TABLES = ("cards", "powers", "relics", "potions", "characters", "card_selection", "static_hover_tips", "card_keywords", "ancients")

# Classe de base (BaseLib) -> table de textes.
ROOT_BASES = {
    "CustomCardModel": "cards", "CustomPowerModel": "powers", "CustomRelicModel": "relics",
    "CustomPotionModel": "potions", "PlaceholderCharacterModel": "characters", "CustomCharacterModel": "characters",
}
SUFFIXES = {
    "cards": ("title", "description"),
    "powers": ("title", "description", "smartDescription"),
    "relics": ("title", "description", "flavor"),
    "potions": ("title", "description"),
    "characters": (
        "title", "titleObject", "shortTitle", "description", "possessiveAdjective", "pronounObject", "pronounPossessive",
        "pronounSubject", "cardsModifierTitle", "cardsModifierDescription", "unlockText", "eventDeathPrevention",
        "bestiaryQuote", "goldMonologue", "aromaPrinciple", "banter.alive.endTurnPing", "banter.dead.endTurnPing"),
}

# Variables ajoutées par le jeu. « dyn » : DynamicVar (accepte diff), « energy » : EnergyVar, « raw » : nombre, texte ou booléen.
RAW = {"energyPrefix": "raw", "singleStarIcon": "raw"}
CARD_VARS = {**RAW, "IfUpgraded": "upgraded", **dict.fromkeys(
    ("OnTable", "InCombat", "IsTargeting", "TargetType", "GainsBlock", "IsOstyAlive"), "raw")}
SMART_VARS = {**RAW, **dict.fromkeys(("Amount", "OnPlayer", "IsMultiplayer", "PlayerCount", "OwnerName"), "raw")}
PROMPT_VARS = dict.fromkeys(("Amount", "MinCount", "MaxCount"), "raw")
FORMATTERS = {"diff", "inverseDiff", "energyIcons", "starIcons", "plural", "show", "cond", "choose"}

# Noms par défaut des types de variables du jeu.
DEFAULT_NAMES = {t + "Var": t for t in (
    "Block", "Damage", "ExtraDamage", "Cards", "Energy", "Repeat", "HitCount", "HpLoss", "Heal", "Gold", "MaxHp", "Stars",
    "Forge", "Summon", "CalculationBase", "CalculationExtra", "CalculatedDamage", "CalculatedBlock")}
NAMED_ONLY = {"DynamicVar", "IntVar", "StringVar"}

TAGS = {"gold", "blue", "red", "green", "purple", "pink", "orange", "yellow", "sine", "jitter", "i", "b"}

errors: list[str] = []


def error(where: str, message: str) -> None:
    errors.append(f"{where}: {message}")


def slugify(name: str) -> str:
    """StringHelper.Slugify. Le \\G du jeu équivaut ici à couper aussi entre deux majuscules consécutives."""
    return re.sub(r"[^A-Z0-9_]", "", re.sub(r"(?<=[A-Za-z0-9])(?=[A-Z])", "_", name.strip()).upper())


# ---------------------------------------------------------------- lecture du code

def closing(text: str, start: int) -> int:
    """Indice du délimiteur qui ferme celui de text[start], chaînes ignorées."""
    pairs = {"(": ")", "{": "}", "[": "]"}
    stack, i = [], start
    while i < len(text):
        c = text[i]
        if c == '"':
            i += 1
            while text[i] != '"':
                i += 2 if text[i] == "\\" else 1
        elif c in pairs:
            stack.append(pairs[c])
        elif stack and c == stack[-1]:
            stack.pop()
            if not stack:
                return i
        i += 1
    raise ValueError("délimiteur non fermé")


class Cls:
    def __init__(self, name, abstract, base, args, body, path):
        self.name, self.abstract, self.base, self.args, self.body, self.path = name, abstract, base, args, body, path


def parse_classes(sources: dict[str, str]) -> dict[str, Cls]:
    found = {}
    head = re.compile(r"\b((?:public|internal|private|sealed|abstract|static|partial)\s+)+class\s+(\w+)")
    for path, text in sources.items():
        for m in head.finditer(text):
            i = m.end()
            if text[i:i + 1] == "<":
                i = text.index(">", i) + 1
            if text[i:i + 1] == "(":
                i = closing(text, i) + 1
            end = min(k for k in (text.find("{", i), text.find(";", i)) if k >= 0)
            b = re.match(r"\s*:\s*(\w+)(?:<[^>]*>)?\s*", text[i:end])
            args = ""
            if b and text[i + b.end():i + b.end() + 1] == "(":
                start = i + b.end()
                stop = closing(text, start)
                args = text[start + 1:stop]
                end = min(k for k in (text.find("{", stop), text.find(";", stop)) if k >= 0)
            body = text[end:closing(text, end) + 1] if text[end] == "{" else ""
            found[m[2]] = Cls(m[2], "abstract" in m[0] or "static" in m[0], b[1] if b else None, args, body, path)
    return found


def table_of(cls: Cls | None, classes: dict[str, Cls]) -> str | None:
    while cls:
        if cls.base in ROOT_BASES:
            return ROOT_BASES[cls.base]
        cls = classes.get(cls.base)
    return None


def variable(type_name: str, generic: str | None, args: str) -> tuple[str, str] | None:
    """Nom et nature de la variable créée par « new Type<generic>(args) »."""
    literal = re.match(r'\s*"(\w+)"', args)
    kind = "energy" if type_name == "EnergyVar" else "dyn"
    if literal:
        return literal[1], kind
    if type_name == "PowerVar" and generic:
        return generic, kind
    if type_name in DEFAULT_NAMES:
        return DEFAULT_NAMES[type_name], kind
    return None


def parse_helpers(cls: Cls) -> dict[str, tuple[str, str]]:
    """Raccourcis de MomijiCard : protected static XVar Nom(decimal n) => new(...);"""
    out = {}
    for m in re.finditer(r"static\s+(\w*Var)(?:<(\w+)>)?\s+(\w+)\([^)]*\)\s*=>\s*new\((.*)\);", cls.body):
        var = variable(m[1], m[2], m[4])
        if var:
            out[m[3]] = var
        else:
            error(cls.path, f"raccourci {m[3]} : nom de variable inconnu")
    return out


def calculated(kind: str, args: str) -> dict[str, str]:
    name = re.match(r'\s*"(\w+)"', args)
    if name:
        return {name[1] + "Base": "dyn", name[1] + "Extra": "dyn", name[1]: "dyn"}
    extra = "ExtraDamage" if kind == "Damage" else "CalculationExtra"
    return {"CalculationBase": "dyn", extra: "dyn", "Calculated" + kind: "dyn"}


def canonical_vars(cls: Cls | None, classes, helpers) -> dict[str, str]:
    """Variables de la classe, ou de la première classe parente qui en déclare."""
    while cls:
        m = re.search(r"\bCanonicalVars\s*=>", cls.body)
        if m:
            break
        cls = classes.get(cls.base)
    else:
        return {}
    text, out, i = cls.body, {}, m.end()
    call = re.compile(r"\s*(?:new\s+(\w+)(?:<(\w+)>)?|(\w+))\s*\(")
    while text[i] != ";":
        c = call.match(text, i)
        if not c:
            i += 1
            continue
        stop = closing(text, c.end() - 1)
        args = text[c.end():stop]
        if c[3] and c[3].startswith("MakeCalculated") and c[3][14:] in ("Damage", "Block", "Var"):
            new = calculated(c[3][14:], args)
        else:
            var = variable(c[1], c[2], args) if c[1] else helpers.get(c[3])
            new = dict([var]) if var else {}
        if not new:
            error(cls.name, f"variable non reconnue dans CanonicalVars : {c[0].strip()}…")
        for name in new.keys() & out.keys():
            error(cls.name, f"variable {name} déclarée deux fois")
        out.update(new)
        i = stop + 1
    return out


# ---------------------------------------------------------------- lecture des textes

def split_top(text: str, sep: str, limit: int = -1) -> list[str]:
    """Découpe hors accolades et parenthèses de formateur."""
    parts, depth, last = [], 0, 0
    for i, c in enumerate(text):
        if c == "{":
            depth += 1
        elif c == "}":
            depth -= 1
        elif c == sep and depth == 0 and len(parts) != limit:
            parts.append(text[last:i])
            last = i + 1
    return parts + [text[last:]]


def check_format(where: str, text: str, allowed: dict[str, str], used: set[str], current: str | None = None) -> None:
    i = 0
    while i < len(text):
        if text[i] == "}":
            return error(where, "accolade fermante en trop")
        if text[i] != "{":
            i += 1
            continue
        depth, j = 1, i + 1
        while j < len(text) and depth:
            depth += {"{": 1, "}": -1}.get(text[j], 0)
            j += 1
        if depth:
            return error(where, "accolade non fermée")
        check_placeholder(where, text[i + 1:j - 1], allowed, used, current)
        i = j


def check_placeholder(where, inner, allowed, used, current) -> None:
    selector, *rest = split_top(inner, ":", 1)
    name = selector.split(".")[0]
    if name:
        if name not in allowed:
            return error(where, f"variable inconnue {{{name}}} (possibles : {', '.join(sorted(allowed)) or 'aucune'})")
        used.add(name)
        kind = allowed[name]
    elif current is None:
        return error(where, "{} sans variable englobante")
    else:
        kind = current
    if not rest:
        return
    m = re.match(r"(\w+)(\([^)]*\))?(?::|$)", rest[0])
    if not m or m[1] not in FORMATTERS:
        if re.match(r"\w+\(", rest[0]) or re.fullmatch(r"\w+", rest[0]) or re.match(r"\w+:[^ \n]", rest[0]):
            return error(where, f"formateur inconnu dans {{{inner}}}")
        if len(split_top(rest[0], "|")) != 2:
            return error(where, f"condition sans deux options dans {{{inner}}}")
        return check_format(where, rest[0], allowed, used, kind)
    formatter, body = m[1], rest[0][m.end():]
    options = split_top(body, "|")
    if formatter in ("diff", "inverseDiff") and kind not in ("dyn", "energy"):
        error(where, f"{formatter}() sur {name or '{}'}, qui n'est pas une variable de carte")
    if formatter in ("diff", "inverseDiff", "energyIcons") and (not m[2] or body):
        error(where, f"{formatter} s'écrit {formatter}() dans {{{inner}}}")
    if formatter == "energyIcons" and kind != "energy" and name != "energyPrefix":
        error(where, f"energyIcons() sur {name}, qui n'est pas une énergie")
    if formatter == "plural" and len(options) != 2:
        error(where, f"plural attend deux formes dans {{{inner}}}")
    if (formatter == "show") != (kind == "upgraded"):
        error(where, f"show va avec IfUpgraded, et lui seul : {{{inner}}}")
    if formatter == "show" and len(options) > 2:
        error(where, f"show accepte deux options au plus dans {{{inner}}}")
    check_format(where, body, allowed, used, kind)


def check_tags(where: str, text: str) -> None:
    stack = []
    for m in re.finditer(r"\[([^\]\[]*)\]", text):
        tag = m[1]
        if tag.lstrip("/") not in TAGS:
            error(where, f"balise inconnue [{tag}]")
        elif not tag.startswith("/"):
            stack.append(tag)
        elif not stack or stack.pop() != tag[1:]:
            return error(where, f"balise [{tag}] mal placée")
    if stack:
        error(where, f"balise [{stack[-1]}] non fermée")
    if re.search(r"[\[\]]", re.sub(r"\[[^\]\[]*\]", "", text)):
        error(where, "crochet isolé")


def load(lang: str, table: str) -> dict[str, str]:
    path = LOC / lang / f"{table}.json"

    def unique(pairs):
        for key, n in Counter(k for k, _ in pairs).items():
            if n > 1:
                error(f"{lang}/{table}", f"clé en double {key}")
        return dict(pairs)
    try:
        data = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique)
    except (OSError, ValueError) as e:
        error(f"{lang}/{table}", f"fichier illisible : {e}")
        return {}
    for key, value in list(data.items()):
        if not isinstance(value, str) or not value.strip():
            error(f"{lang}/{table} {key}", "texte vide ou non textuel")
            del data[key]
    return data


# ---------------------------------------------------------------- programme

def main() -> int:
    sources = {}
    for path in sorted(SRC.rglob("*.cs")):
        text = path.read_text(encoding="utf-8-sig")
        sources[str(path.relative_to(ROOT))] = re.sub(r"/\*.*?\*/|(?<!:)//[^\n]*", "", text, flags=re.S)
    classes = parse_classes(sources)
    helpers = parse_helpers(classes["MomijiCard"]) if "MomijiCard" in classes else {}

    # table -> clé -> variables autorisées
    expected: dict[str, dict[str, dict[str, str]]] = {t: {} for t in TABLES}
    kinds, stats = Counter(), Counter()
    for cls in classes.values():
        table = table_of(cls, classes)
        if table is None or cls.abstract:
            continue
        kinds[table] += 1
        entry, own = PREFIX + slugify(cls.name), canonical_vars(cls, classes, helpers)
        for suffix in SUFFIXES[table]:
            allowed: dict[str, str] = {}
            if suffix == "description" and table != "characters":
                # Un pouvoir n'ajoute pas ses propres variables à .description, seulement à .smartDescription.
                allowed = {"cards": {**CARD_VARS, **own}, "powers": {**RAW, "Amount": "raw"}}.get(table, {**RAW, **own})
            elif suffix == "smartDescription":
                allowed = {**SMART_VARS, **own}
            elif suffix == "unlockText":
                allowed = {"Prerequisite": "raw"}
            expected[table][f"{entry}.{suffix}"] = allowed
        if table == "cards":
            if re.search(r"\bSelectionScreenPrompt\b", cls.body):
                expected[table][f"{entry}.selectionScreenPrompt"] = {**own, **PROMPT_VARS}
            rarity = re.search(r"CardRarity\.(\w+)", "CardRarity.Token" if cls.base == "PromotedCard" else cls.args)
            kind = "Power" if cls.base == "MomijiPowerCard" else (re.search(r"CardType\.(\w+)", cls.args) or [None, None])[1]
            if rarity and kind:
                stats[rarity[1], kind] += 1
            else:
                error(cls.name, "rareté ou type introuvable")
        if table == "characters":
            # Titre de la relique Verre marin (Orobas) quand elle propose les cartes de ce personnage.
            expected["relics"][f"SEA_GLASS.{entry}.title"] = {}

    code = "\n".join(sources.values())
    for key in re.findall(r'\bPrompt\("(\w+)"\)', code):
        expected["card_selection"][PREFIX + key] = PROMPT_VARS
    for key in re.findall(r'\bText\("(\w+)"\)', code):
        for suffix in ("title", "description"):
            expected["static_hover_tips"][f"{PREFIX}{key}.{suffix}"] = {}
    for key in re.findall(r"static CardKeyword (\w+);", code):
        for suffix in ("title", "description"):
            expected["card_keywords"][f"{PREFIX}{slugify(key)}.{suffix}"] = {}
    # Dialogue final : sans lui, l'événement de l'Architecte plante et la partie ne peut pas être gagnée.
    for i in range(3):
        for suffix in ("0r.ancient", "0r.next", "1r.char"):
            expected["ancients"][f"THE_ARCHITECT.talk.{PREFIX}MOMIJI_INUBASHIRI.{i}-{suffix}"] = {}
        expected["ancients"][f"THE_ARCHITECT.talk.{PREFIX}MOMIJI_INUBASHIRI.{i}-attack"] = {}
    for table, keys in expected.items():
        if not keys:
            error(table, "aucun modèle trouvé dans le code")

    texts = {(lang, table): load(lang, table) for lang in LANGS for table in TABLES}
    for lang in LANGS:
        for path in sorted((LOC / lang).glob("*.json")):
            if path.stem not in TABLES:
                error(f"{lang}/{path.name}", "fichier non prévu")
    for table, keys in expected.items():
        used: dict[str, dict[str, set[str]]] = {}
        for lang in LANGS:
            data = texts[lang, table]
            for key in keys.keys() - data.keys():
                error(f"{lang}/{table}", f"clé manquante {key}")
            for key in data.keys() - keys.keys():
                error(f"{lang}/{table}", f"clé orpheline {key}")
            for key in keys.keys() & data.keys():
                where = f"{lang}/{table} {key}"
                names = used.setdefault(key, {}).setdefault(lang, set())
                check_format(where, data[key], keys[key], names)
                check_tags(where, data[key])
        a, b = LANGS
        for key in sorted(texts[a, table].keys() ^ texts[b, table].keys()):
            error(table, f"clé présente dans une seule langue : {key}")
        for key, by_lang in used.items():
            if len(by_lang) == 2 and by_lang[a] != by_lang[b]:
                error(f"{table} {key}", f"variables différentes entre {a} et {b} : {', '.join(sorted(by_lang[a] ^ by_lang[b]))}")

    print("Modèles : " + ", ".join(f"{t} {n}" for t, n in kinds.items()))
    print("Textes par langue : " + ", ".join(f"{t} {len(texts[LANGS[0], t])}" for t in TABLES))
    types = ("Attack", "Skill", "Power")
    print(f"\n{'Cartes':<10}" + "".join(f"{t:>8}" for t in (*types, "Total")))
    order = ("Basic", "Common", "Uncommon", "Rare", "Ancient", "Token")
    rarities = [r for r in order if any(k[0] == r for k in stats)] + sorted({k[0] for k in stats} - set(order))
    for r in rarities:
        row = [stats[r, t] for t in types]
        print(f"{r:<10}" + "".join(f"{n:>8}" for n in (*row, sum(row))))
    row = [sum(stats[r, t] for r in rarities) for t in types]
    print(f"{'Total':<10}" + "".join(f"{n:>8}" for n in (*row, sum(stats.values()))))

    if errors:
        print(f"\n{len(errors)} erreur(s) :", file=sys.stderr)
        for line in sorted(set(errors)):
            print("  " + line, file=sys.stderr)
        return 1
    print("\nLocalisation correcte.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
