#!/usr/bin/env bash
# Versionnage du mod (règles : docs/versionnage.md).
#   version.sh              affiche la version (csproj)
#   version.sh set X.Y.Z    fixe la version dans le csproj et le manifeste KoishiKomeiji.json
#   version.sh check        vérifie csproj = manifeste et la présence d'une entrée CHANGELOG
#   version.sh tag          pose le tag annoté koishi-vX.Y.Z sur HEAD (dossier Koishi propre exigé), et le pousse s'il y a un dépôt distant
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CSPROJ="$ROOT/mod/Koishi.csproj"
MANIFEST="$ROOT/mod/KoishiKomeiji.json"
CHANGELOG="$ROOT/CHANGELOG.md"

current() { sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$CSPROJ" | head -1; }
manifest_version() { python3 -c 'import json,sys; print(json.load(open(sys.argv[1]))["version"])' "$MANIFEST"; }

check_consistency() {
  local v m; v="$(current)"; m="$(manifest_version)"
  [[ "$v" == "$m" ]] || { echo "Version incohérente : csproj $v, manifeste $m (bash scripts/version.sh set $v)" >&2; exit 1; }
}
check_changelog() {
  local v; v="$(current)"
  grep -q "^## \[$v\]" "$CHANGELOG" || { echo "CHANGELOG.md : aucune entrée « ## [$v] »" >&2; exit 1; }
}

case "${1:-}" in
  "") current ;;
  set)
    v="${2:?usage: version.sh set X.Y.Z}"
    [[ "$v" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Format attendu : X.Y.Z" >&2; exit 1; }
    if git -C "$ROOT" rev-parse -q --verify "refs/tags/koishi-v$v" >/dev/null; then
      echo "v$v est déjà publiée : un numéro publié ne change plus" >&2; exit 1
    fi
    sed -i "s:<Version>[^<]*</Version>:<Version>$v</Version>:" "$CSPROJ"
    python3 - "$MANIFEST" "$v" <<'PY'
import json, sys
p, v = sys.argv[1], sys.argv[2]
d = json.load(open(p)); d["version"] = v
open(p, "w").write(json.dumps(d, ensure_ascii=False, indent=2) + "\n")
PY
    echo "Version : $v (csproj + manifeste). Pense à CHANGELOG.md."
    ;;
  check-build) check_consistency ;;   # appelé par build.sh
  check) check_consistency; check_changelog; echo "OK : $(current)" ;;
  tag)
    check_consistency; check_changelog
    v="$(current)"
    [[ -z "$(git -C "$ROOT" status --porcelain -- .)" ]] || { echo "Dossier Koishi non propre : commiter d'abord" >&2; exit 1; }
    git -C "$ROOT" tag -a "koishi-v$v" -m "Koishi v$v"
    if git -C "$ROOT" remote get-url origin >/dev/null 2>&1; then
      git -C "$ROOT" push -q origin "koishi-v$v"; echo "Tag koishi-v$v posé et poussé"
    else
      echo "Tag koishi-v$v posé (aucun dépôt distant)"
    fi
    ;;
  *) echo "usage: version.sh [set X.Y.Z | check | tag]" >&2; exit 2 ;;
esac
