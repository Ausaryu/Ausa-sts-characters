#!/usr/bin/env bash
# Compile puis installe le mod dans <jeu>/mods/Koishi. Ne touche à rien d'autre.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
if pgrep -x SlayTheSpire2 >/dev/null; then
  echo "Slay the Spire 2 est lancé : fermez-le avant d'installer." >&2
  exit 1
fi
[ -d "$STS2_DIR" ] || { echo "Jeu introuvable : $STS2_DIR (définir STS2_DIR)" >&2; exit 1; }
bash "$ROOT/scripts/version.sh" check >/dev/null   # docs/versionnage.md : version cohérente et entrée CHANGELOG
[ "${1:-}" = --no-build ] || bash "$ROOT/scripts/build.sh"
DEST="$STS2_DIR/mods/Koishi"
mkdir -p "$DEST"
cp "$OUT"/Koishi.{dll,json,pck} "$DEST/"
echo "Installé : $DEST (version $(bash "$ROOT/scripts/version.sh"))"
