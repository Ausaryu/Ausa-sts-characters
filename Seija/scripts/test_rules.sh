#!/usr/bin/env bash
# Tests sans le jeu : règles, effet de chaque carte, textes et images, contre la maquette de tests/Stub.
# SHOW_TEXTS=fra bash scripts/test_rules.sh affiche aussi tous les textes mis en forme.
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
"$DOTNET" build "$ROOT/tests/RuleTests" -c Release -p:Sts2Stub=1 -v q -clp:NoSummary
"$DOTNET" "$ROOT/tests/RuleTests/bin/Release/net9.0/Seija.RuleTests.dll"
