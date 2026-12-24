# Chemins partagés par les scripts. Chacun peut être remplacé par une variable d'environnement.
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
STEAM_LIB="${STEAM_LIB:-/run/media/ausa/Nvme/Jeux/Steam/steamapps}"
export Sts2Dir="${STS2_DIR:-$STEAM_LIB/common/Slay the Spire 2}"
export BaseLibDir="${BASELIB_DIR:-$STEAM_LIB/workshop/content/2868840/3737335127/BaseLib}"
# SDK .NET : celui du PATH s'il y en a un, sinon celui du projet Classic, à côté du dépôt.
TOOLS="${TOOLS_DIR:-$ROOT/../../SlayTheSpire2Classic/tools}"
if [ -x "$TOOLS/dotnet/dotnet" ]; then
  DOTNET="$TOOLS/dotnet/dotnet"
  export DOTNET_ROOT="$TOOLS/dotnet" DOTNET_CLI_HOME="$TOOLS/dotnet-home" NUGET_PACKAGES="$TOOLS/nuget-packages"
else
  DOTNET=dotnet
fi
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
OUT="$ROOT/build/Doremi"
