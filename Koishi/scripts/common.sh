# Chemins partagés par les scripts. Chacun peut être remplacé par une variable d'environnement.
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
STEAM_LIB="${STEAM_LIB:-/run/media/ausa/Nvme/Jeux/Steam/steamapps}"
STS2_DIR="${STS2_DIR:-$STEAM_LIB/common/Slay the Spire 2}"
# SDK .NET : celui du projet Classic, celui du serveur, sinon celui du PATH.
TOOLS="${TOOLS_DIR:-$ROOT/../../SlayTheSpire2Classic/tools}"
DOTNET=dotnet
for sdk in "$TOOLS/dotnet" "$HOME/.local/share/sts2-tools/dotnet"; do
  if [ -x "$sdk/dotnet" ]; then DOTNET="$sdk/dotnet"; export DOTNET_ROOT="$sdk"; break; fi
done
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
OUT="$ROOT/build/KoishiKomeiji"

# Dossier des DLL du jeu, sous Linux ou Windows.
game_data() {
  local d
  for d in "$STS2_DIR"/data_sts2_{linuxbsd,windows}_x86_64; do
    if [ -f "$d/sts2.dll" ]; then echo "$d"; return; fi
  done
  echo "sts2.dll introuvable dans « $STS2_DIR » : donner le dossier du jeu avec STS2_DIR=..." >&2
  return 1
}
