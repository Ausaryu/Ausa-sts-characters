#!/usr/bin/env bash
# Refait la release « latest » : le zip de la dernière release de chaque personnage, repris tel quel.
# À lancer après avoir publié la release d'un personnage (<perso>-vX.Y.Z).
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/.."
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT
NOTES="Latest version of every character:"$'\n'
TAGS="$(gh release list --limit 200 --exclude-drafts --json tagName -q '.[].tagName')"
for manifest in */mod/*.json; do
  p="${manifest%%/*}"
  tag="$(grep -E "^${p,,}-v[0-9]+\.[0-9]+\.[0-9]+$" <<<"$TAGS" | sort -V | tail -1)" || { echo "$p : pas encore de release, ignoré" >&2; continue; }
  gh release download "$tag" --pattern "$p-*.zip" --dir "$TMP"
  NOTES+=$'\n'"- $(gh release view "$tag" --json name,url -q '"[\(.name)](\(.url))"')"
done
NOTES+=$'\n\n'"Doremi and Momiji require BaseLib (Steam Workshop); Seija does not. With the game closed, extract the zips into the \`mods\` folder of the game."
# Tout est téléchargé : on peut remplacer l'ancienne.
if grep -qx latest <<<"$TAGS"; then gh release delete latest --yes --cleanup-tag; fi
gh release create latest "$TMP"/*.zip --target main --latest --title "Latest" --notes "$NOTES"
