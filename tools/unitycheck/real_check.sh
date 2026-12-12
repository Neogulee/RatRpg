#!/usr/bin/env bash
# Type-check the game's Unity scripts against the REAL Unity editor assemblies, without a license.
# Runs inside a unityci/editor container (the editor files are there; we never launch Unity itself).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
ED="${UNITY_EDITOR_DIR:-}"
if [ -z "$ED" ]; then
  for c in /opt/unity/Editor /opt/unity/editors/*/Editor /opt/unity; do
    if [ -d "$c/Data/Managed" ]; then ED="$c"; break; fi
  done
fi
[ -n "$ED" ] || { echo "Unity editor not found"; exit 2; }
DATA="$ED/Data"
echo "Editor data: $DATA"

DOTNET="$(ls "$DATA"/NetCoreRuntime/dotnet 2>/dev/null || command -v dotnet)"
CSC="$(ls "$DATA"/DotNetSdkRoslyn/csc.dll 2>/dev/null | head -1)"
NETSTD="$(find "$DATA/NetStandard" -name netstandard.dll -path '*ref/2.1.0*' | head -1)"
[ -n "$CSC" ] && [ -n "$NETSTD" ] || { echo "compiler or netstandard not found"; find "$DATA" -maxdepth 2 | head -50; exit 2; }
echo "csc: $CSC"; echo "netstandard: $NETSTD"
OUT="$(mktemp -d)"

DEFINES="UNITY_6000_3_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_2023_3_OR_NEWER;UNITY_2023_2_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2022_3_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_2020_2_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2019_4_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2019_2_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_2018_4_OR_NEWER;UNITY_2018_3_OR_NEWER;UNITY_2017_1_OR_NEWER;UNITY_5_6_OR_NEWER;UNITY_5_3_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_WIN;ENABLE_MONO;ENABLE_LEGACY_INPUT_MANAGER;NET_STANDARD_2_1;NET_STANDARD;CSHARP_7_3_OR_NEWER;PACKAGE_PHYSICS2D;PACKAGE_ANIMATION"

ENGINE_REFS=()
while IFS= read -r f; do ENGINE_REFS+=("-r:$f"); done < <(find "$DATA/Managed/UnityEngine" -name 'UnityEngine*.dll' | sort)
[ ${#ENGINE_REFS[@]} -gt 0 ] || ENGINE_REFS=("-r:$DATA/Managed/UnityEngine.dll")

UGUI="$(find "$DATA/Resources/PackageManager" -maxdepth 3 -type d -name 'com.unity.ugui' | head -1)"
if [ -z "$UGUI" ]; then
  # some versions ship built-in packages as tarballs
  TGZ="$(find "$DATA/Resources/PackageManager" -name 'com.unity.ugui*.tgz' | head -1)"
  if [ -n "$TGZ" ]; then mkdir -p "$OUT/ugui" && tar -xzf "$TGZ" -C "$OUT/ugui" && UGUI="$OUT/ugui/package"; fi
fi
[ -n "$UGUI" ] || { echo "ugui package not found"; ls -la "$DATA/Resources/PackageManager/BuiltInPackages" | head -40; exit 2; }
UGUI_SRC="$UGUI/Runtime/UGUI"; [ -d "$UGUI_SRC" ] || UGUI_SRC="$UGUI/Runtime"
echo "ugui sources: $UGUI_SRC ($(find "$UGUI_SRC" -name '*.cs' | wc -l) files)"
ls "$UGUI/Runtime" || true

csc() { "$DOTNET" "$CSC" -nologo -noconfig -nostdlib -langversion:9 -nowarn:0618,0414,0162,0649,0169 -define:"$DEFINES" "-r:$NETSTD" "$@"; }

echo "== RatRpg.Core"
csc -target:library -out:"$OUT/RatRpg.Core.dll" $(find "$ROOT/RatRpg/Assets/Scripts/Core" -name '*.cs')

echo "== UnityEngine.UI (from the editor's built-in package)"
UGUI_FILES=$(find "$UGUI_SRC" -name '*.cs' | sed "s|^$UGUI_SRC/||" | grep -v -E '(^|/)(Editor|Tests)/' | sed "s|^|$UGUI_SRC/|")
csc -target:library -out:"$OUT/UnityEngine.UI.dll" "${ENGINE_REFS[@]}" $UGUI_FILES

echo "== RatRpg.Game"
csc -target:library -out:"$OUT/RatRpg.Game.dll" "${ENGINE_REFS[@]}" -r:"$OUT/RatRpg.Core.dll" -r:"$OUT/UnityEngine.UI.dll" $(find "$ROOT/RatRpg/Assets/Scripts/Game" -name '*.cs')

echo "== RatRpg.Editor"
EDITOR_REFS=()
while IFS= read -r f; do EDITOR_REFS+=("-r:$f"); done < <(find "$DATA/Managed/UnityEditor" "$DATA/Managed" -maxdepth 1 -name 'UnityEditor*.dll' 2>/dev/null | sort -u)
csc -target:library -out:"$OUT/RatRpg.Editor.dll" -define:UNITY_EDITOR "${ENGINE_REFS[@]}" "${EDITOR_REFS[@]}" -r:"$OUT/RatRpg.Core.dll" -r:"$OUT/RatRpg.Game.dll" $(find "$ROOT/RatRpg/Assets/Editor" -name '*.cs')

echo "All Unity scripts compile against the real Unity API."
