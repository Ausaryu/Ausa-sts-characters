#!/usr/bin/env bash
# Retire du jeu les trois fichiers installés par install.sh.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
DEST="$Sts2Dir/mods/Doremi"
rm -f "$DEST"/Doremi.{dll,json,pck}
if [ -d "$DEST" ]; then rmdir --ignore-fail-on-non-empty "$DEST"; fi
echo "Désinstallé : $DEST"
