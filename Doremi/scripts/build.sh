#!/usr/bin/env bash
# Vérifie les textes, compile la DLL et assemble le mod dans build/Doremi.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
bash "$ROOT/scripts/version.sh" check-build   # docs/versionnage.md : projet et manifeste au même numéro
python3 "$ROOT/scripts/check_loc.py"
"$DOTNET" build "$ROOT/mod/Doremi.csproj" -c Release -v q -clp:NoSummary
rm -rf "$OUT" && mkdir -p "$OUT"
cp "$ROOT/mod/.godot/mono/temp/bin/Release/Doremi.dll" "$ROOT/mod/Doremi.json" "$OUT/"
python3 "$ROOT/scripts/pack.py" "$ROOT/mod/Doremi" "$OUT/Doremi.pck"
echo "Mod assemblé : $OUT"
