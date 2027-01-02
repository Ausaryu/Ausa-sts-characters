#!/usr/bin/env bash
# Retire du jeu les trois fichiers installés par install.sh.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
DEST="$STS2_DIR/mods/Koishi"
rm -f "$DEST"/Koishi.{dll,json,pck}
if [ -d "$DEST" ]; then rmdir --ignore-fail-on-non-empty "$DEST"; fi
echo "Désinstallé : $DEST"
