#!/usr/bin/env bash
# Compile la DLL contre le jeu et assemble le mod dans build/KoishiKomeiji. BaseLib n'est pas nécessaire.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
bash "$ROOT/scripts/version.sh" check-build
DATA="$(game_data)"
"$DOTNET" build "$ROOT/mod/Koishi.csproj" -c Release "-p:Sts2Data=$DATA" -v q -clp:NoSummary
rm -rf "$OUT" && mkdir -p "$OUT"
cp "$ROOT/mod/bin/Release/KoishiKomeiji.dll" "$ROOT/mod/KoishiKomeiji.json" "$OUT/"
bash "$ROOT/scripts/pack.sh" "$OUT/KoishiKomeiji.pck"
echo "Mod assemblé : $OUT"
