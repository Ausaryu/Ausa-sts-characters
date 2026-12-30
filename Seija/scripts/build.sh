#!/usr/bin/env bash
# Teste, compile la DLL contre le jeu et assemble le mod dans build/Seija. BaseLib n'est pas nécessaire.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
bash "$ROOT/scripts/version.sh" check-build
DATA="$(game_data)"
bash "$ROOT/scripts/test_rules.sh"
"$DOTNET" build "$ROOT/mod/Seija.csproj" -c Release "-p:Sts2Data=$DATA" -v q -clp:NoSummary
rm -rf "$OUT" && mkdir -p "$OUT"
cp "$ROOT/mod/bin/Release/Seija.dll" "$ROOT/mod/Seija.json" "$OUT/"
bash "$ROOT/scripts/pack.sh" "$OUT/Seija.pck"
echo "Mod assemblé : $OUT"
