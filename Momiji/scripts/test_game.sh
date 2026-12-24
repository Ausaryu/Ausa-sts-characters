#!/usr/bin/env bash
# Lance les tests en jeu (test/MomijiTest) dans un bac à sable, sans Steam et sans fenêtre.
#   bash scripts/test_game.sh                    toutes les suites
#   bash scripts/test_game.sh boot mechanics     seulement celles dont le nom commence ainsi
# Le jeu tourne sous bubblewrap : tout le disque est en lecture seule, le vrai dossier personnel est masqué, le réseau
# est coupé ; seul le dossier de l'exécution est inscriptible. La vraie installation et les sauvegardes ne peuvent pas changer.
# Tout prend environ 10 min : une partie AutoSlay entière en dure 7, les autres suites moins de deux minutes chacune.
# SHOTS=1 : les suites « visuals » et « effects » tournent avec un vrai rendu hors écran (gamescope) et enregistrent des captures .png.
# EXTRA_MODS : dossiers d'autres mods à charger en même temps, un par ligne, pour chercher les conflits.
# Résultats : $SANDBOX/runs/<suite>/{results.txt,stdout.log}. Dossier modifiable avec MOMIJI_SANDBOX.
set -uo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/common.sh"
SANDBOX="${MOMIJI_SANDBOX:-/tmp/momiji-test-$UID}"
APP="$SANDBOX/app" RUNS="$SANDBOX/runs" JOBS="${JOBS:-5}"
(( JOBS > 5 )) && JOBS=5
SAVES="$HOME/.local/share/SlayTheSpire2"
export NUGET_HTTP_CACHE_PATH="$SANDBOX/nuget-http"   # Rien à écrire dans le SDK partagé.
command -v bwrap >/dev/null || { echo "bubblewrap (bwrap) est nécessaire." >&2; exit 2; }
[ -x "$Sts2Dir/SlayTheSpire2" ] || { echo "Jeu introuvable : $Sts2Dir" >&2; exit 2; }

# Les plus longues d'abord : les courtes passent à côté pendant ce temps.
# suite            MOMIJI_TEST              délai max (s)
SUITES=(
  "autoslay-1      autoslay:MOMIJI1         ${AUTOSLAY_TIMEOUT:-600}"
  "autoslay-2      autoslay:MOMIJI2         ${AUTOSLAY_TIMEOUT:-600}"
  "autoslay-3      autoslay:MOMIJI3         ${AUTOSLAY_TIMEOUT:-600}"
  "effects-1       effects:0/5              120"
  "effects-2       effects:1/5              120"
  "effects-3       effects:2/5              120"
  "effects-4       effects:3/5              120"
  "effects-5       effects:4/5              120"
  "boot            boot                     60"
  "mechanics       mechanics                90"
  "items           items                    90"
  "ui              ui                       90"
  "ending          ending                   60"
  "visuals         visuals                  120"
  "cards-rich-1    cards:0/3:rich           90"
  "cards-rich-2    cards:1/3:rich           90"
  "cards-rich-3    cards:2/3:rich           90"
  "cards-bare-1    cards:0/2:bare           90"
  "cards-bare-2    cards:1/2:bare           90"
  "cards-lethal-1  cards:0/2:lethal         90"
  "cards-lethal-2  cards:1/2:lethal         90"
)

fingerprint() { find "$SAVES" "$Sts2Dir" "$(dirname "$BaseLibDir")" -type f -printf '%T@ %s %p\n' 2>/dev/null | sort -k3; }

setup() {
  mkdir -p "$APP" "$RUNS"
  # L'exécutable est copié : le jeu cherche mods/ à côté de son vrai chemin. Le reste est lié, en lecture seule.
  cmp -s "$Sts2Dir/SlayTheSpire2" "$APP/SlayTheSpire2" || cp "$Sts2Dir/SlayTheSpire2" "$APP/SlayTheSpire2"
  local f name
  for f in "$Sts2Dir"/*; do
    name="$(basename "$f")"
    [ "$name" = SlayTheSpire2 ] || [ "$name" = mods ] || ln -sfn "$f" "$APP/$name"
  done
  rm -rf "$APP/mods" && mkdir -p "$APP/mods/MomijiTest" "$APP/mods/Momiji"
  cp -r "$BaseLibDir" "$APP/mods/BaseLib"
  # Copie privée des sources, assemblée par build.sh : ni mod/ ni build/ ne sont touchés, même modifiés pendant le test.
  local src="$SANDBOX/src"
  mkdir -p "$src" && rsync -a --delete "$ROOT/mod" "$ROOT/scripts" "$src/"
  TOOLS_DIR="$TOOLS" bash "$src/scripts/build.sh" > "$SANDBOX/build.log" 2>&1 || { tail -20 "$SANDBOX/build.log" >&2; exit 2; }
  cp "$src/build/Momiji"/* "$APP/mods/Momiji/"
  local extra_mod; while IFS= read -r extra_mod; do [ -z "$extra_mod" ] || cp -r "$extra_mod" "$APP/mods/"; done <<< "${EXTRA_MODS:-}"
  "$DOTNET" build "$ROOT/test/MomijiTest/MomijiTest.csproj" -c Release -v q -clp:NoSummary -p:MomijiDll="$APP/mods/Momiji/Momiji.dll" || exit 2
  cp "$ROOT/test/MomijiTest/.godot/mono/temp/bin/Release/MomijiTest.dll" "$ROOT/test/MomijiTest/MomijiTest.json" "$APP/mods/MomijiTest/"
}

run_suite() { # nom, MOMIJI_TEST, délai
  local run="$RUNS/$1" profile
  rm -rf "$run"
  profile="$run/data/SlayTheSpire2/default/1"
  mkdir -p "$run"/{home,config,cache} "$profile"
  # mods_enabled : le profil du bac à sable a déjà accepté l'avertissement sur les mods.
  echo '{"schema_version":8,"language":"eng","fullscreen":false,"skip_intro_logo":true,"seen_ea_disclaimer":true,"volume_master":0,"mod_settings":{"mods_enabled":true,"mod_list":[]}}' > "$profile/settings.save"
  local extra=() launch=(./SlayTheSpire2 --headless --force-steam off)
  if [[ $1 == visuals || $1 == effects* ]] && [ -n "${SHOTS:-}" ]; then
    local gs="${GAMESCOPE_DIR:-$HOME/.local/opt/genshin-gamescope/usr}"
    extra=(--dev-bind /dev/dri /dev/dri --ro-bind /sys /sys --ro-bind "$gs" "$gs" --dir /run/user/x --chmod 0700 /run/user/x
      --setenv XDG_RUNTIME_DIR /run/user/x --setenv PATH "$gs/games:/usr/bin:/bin")
    launch=(/lib64/ld-linux-x86-64.so.2 --library-path "$gs/lib/x86_64-linux-gnu" "$gs/games/gamescope"
      --backend headless -W 1920 -H 1080 -w 1920 -h 1080 -- ./SlayTheSpire2 --force-steam off --rendering-driver "${DRIVER:-opengl3}" --audio-driver Dummy --resolution 1920x1080)
  fi
  bwrap --ro-bind / / --dev /dev --proc /proc --tmpfs /run --tmpfs /home --tmpfs /root --tmpfs /tmp \
    --ro-bind "$STEAM_LIB" "$STEAM_LIB" --ro-bind "$APP" "$APP" --bind "$run" "$run" \
    --unshare-pid --unshare-net --unshare-ipc --die-with-parent --clearenv \
    --setenv PATH /usr/bin:/bin --setenv LANG C.UTF-8 --setenv HOME "$run/home" \
    --setenv XDG_DATA_HOME "$run/data" --setenv XDG_CONFIG_HOME "$run/config" --setenv XDG_CACHE_HOME "$run/cache" \
    --setenv MOMIJI_TEST "$2" --setenv MOMIJI_TEST_OUT "$run/results.txt" --chdir "$APP" \
    "${extra[@]}" timeout -k 5 "$3" "${launch[@]}" > "$run/stdout.log" 2>&1
  echo $? > "$run/exit"
}

judge() { # nom ; écrit une ligne de résultat, faux si la suite a échoué
  local run="$RUNS/$1" pass fail end
  pass=$(grep -c '^PASS' "$run/results.txt" 2>/dev/null); fail=$(grep -c '^FAIL' "$run/results.txt" 2>/dev/null)
  if [[ $1 == autoslay* ]]; then
    local log="$run/results.txt.autoslay"
    end="$(grep -E 'Run completed successfully|Run failed' "$log" 2>/dev/null | tail -1 | cut -c1-160)"
    [[ $end == *"completed successfully"* ]] || fail=$((${fail:-0} + 1))
    end="${end:-interrompu (code $(cat "$run/exit"))} ; $(grep -o 'Entering .*' "$log" 2>/dev/null | tail -1)"
  else
    end="$(grep '^DONE' "$run/results.txt" 2>/dev/null)"
    [ -n "$end" ] || { fail=$((${fail:-0} + 1)); end="interrompu (code $(cat "$run/exit"))"; }
  fi
  # Les exceptions levées dans un rappel de Godot (_Ready…) ne passent pas par le journal du jeu : on les cherche ici.
  local engine; engine=$(grep -cE '^(ERROR: |SCRIPT ERROR: |\[ERROR\] )[A-Za-z.]+Exception' "$run/stdout.log")
  if (( engine )); then
    fail=$((${fail:-0} + engine))
    grep -E '^(ERROR: |SCRIPT ERROR: |\[ERROR\] )[A-Za-z.]+Exception' -A1 "$run/stdout.log" | grep -v '^--' | paste -d' ' - - | sort | uniq -c | sed 's/^ */FAIL exception dans stdout.log, nombre : /' > "$run/exceptions.txt"
  fi
  printf '%-15s %4s réussis %3s échecs  %s\n' "$1" "${pass:-0}" "${fail:-0}" "$end"
  [ "${fail:-0}" -eq 0 ]
}

before="$(fingerprint)"
setup
selected=()
for suite in "${SUITES[@]}"; do
  read -r name _ <<< "$suite"
  if (( $# )); then
    for want in "$@"; do [[ $name == "$want"* ]] && selected+=("$suite") && break; done
  else
    selected+=("$suite")
  fi
done
(( ${#selected[@]} )) || { echo "Aucune suite de ce nom." >&2; exit 2; }
for suite in "${selected[@]}"; do
  while (( $(jobs -rp | wc -l) >= JOBS )); do wait -n; done
  read -r name spec limit <<< "$suite"
  run_suite "$name" "$spec" "$limit" &
done
wait
failed=0
for suite in "${selected[@]}"; do read -r name _ <<< "$suite"; judge "$name" || failed=1; done
if [ "$before" = "$(fingerprint)" ]; then echo "Vraie installation, BaseLib et sauvegardes : inchangées."; else echo "ATTENTION : des fichiers réels ont changé pendant les tests." >&2; failed=1; fi
echo "Journaux : $RUNS"
(( failed )) && for suite in "${selected[@]}"; do read -r name _ <<< "$suite"; grep -Hs '^FAIL' "$RUNS/$name"/{results,exceptions}.txt; done | cut -c1-300 | head -"${SHOW:-40}"
exit $failed
