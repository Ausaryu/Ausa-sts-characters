#!/usr/bin/env bash
# Compile puis installe le mod dans <jeu>/mods/Momiji. Ne touche à rien d'autre.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
if pgrep -x SlayTheSpire2 >/dev/null; then
  echo "Slay the Spire 2 est lancé : fermez-le avant d'installer." >&2
  exit 1
fi
[ -d "$Sts2Dir" ] || { echo "Jeu introuvable : $Sts2Dir (définissez STS2_DIR)" >&2; exit 1; }
[ -f "$BaseLibDir/BaseLib.dll" ] || { echo "BaseLib introuvable : $BaseLibDir (abonnez-vous à BaseLib sur le Workshop ou définissez BASELIB_DIR)" >&2; exit 1; }
bash "$ROOT/scripts/version.sh" check >/dev/null   # docs/versionnage.md : version cohérente et entrée CHANGELOG
[ "${1:-}" = --no-build ] || bash "$ROOT/scripts/build.sh"
DEST="$Sts2Dir/mods/Momiji"
mkdir -p "$DEST"
cp "$OUT"/Momiji.{dll,json,pck} "$DEST/"
echo "Installé : $DEST (version $(bash "$ROOT/scripts/version.sh"))"
