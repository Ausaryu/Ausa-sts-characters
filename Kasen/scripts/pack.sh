#!/usr/bin/env bash
# Assemble les ressources de mod/pck dans le .pck donné, sans l'éditeur Godot ni le jeu.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
"$DOTNET" build "$ROOT/tools/PckBuilder" -c Release -v q -clp:NoSummary
"$DOTNET" "$ROOT/tools/PckBuilder/bin/Release/PckBuilder.dll" "$ROOT/mod/pck" "${1:?usage: pack.sh <sortie.pck>}"
