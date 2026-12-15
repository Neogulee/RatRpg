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

# layouts differ between editor versions, so search instead of assuming paths
DOTNET="$(find "$DATA" -maxdepth 3 -type f -name dotnet 2>/dev/null | head -1 || true)"
[ -n "$DOTNET" ] || DOTNET="$(command -v dotnet || true)"
CSC="$(find "$DATA" -type f -name csc.dll 2>/dev/null | grep -i roslyn | head -1 || true)"
[ -n "$CSC" ] || CSC="$(find "$DATA" -type f -name csc.dll 2>/dev/null | head -1 || true)"
NETSTD="$(find "$DATA" -name netstandard.dll -path '*ref/2.1.0*' 2>/dev/null | head -1 || true)"
[ -n "$NETSTD" ] || NETSTD="$(find "$DATA" -name netstandard.dll -path '*2.1*' 2>/dev/null | head -1 || true)"
echo "dotnet: $DOTNET"
[ -n "$DOTNET" ] && [ -n "$CSC" ] && [ -n "$NETSTD" ] || { echo "compiler, dotnet or netstandard not found"; ls "$DATA"; find "$DATA" -maxdepth 3 -iname '*roslyn*' -o -maxdepth 3 -iname '*netcore*' | head -20; exit 2; }
echo "csc: $CSC"; echo "netstandard: $NETSTD"
OUT="$(mktemp -d)"

DEFINES="UNITY_6000_5_OR_NEWER;UNITY_6000_4_OR_NEWER;UNITY_6000_3_OR_NEWER;UNITY_6000_2_OR_NEWER;UNITY_6000_1_OR_NEWER;UNITY_6000_0_OR_NEWER;UNITY_2023_3_OR_NEWER;UNITY_2023_2_OR_NEWER;UNITY_2023_1_OR_NEWER;UNITY_2022_3_OR_NEWER;UNITY_2022_2_OR_NEWER;UNITY_2022_1_OR_NEWER;UNITY_2021_3_OR_NEWER;UNITY_2021_2_OR_NEWER;UNITY_2021_1_OR_NEWER;UNITY_2020_3_OR_NEWER;UNITY_2020_2_OR_NEWER;UNITY_2020_1_OR_NEWER;UNITY_2019_4_OR_NEWER;UNITY_2019_3_OR_NEWER;UNITY_2019_2_OR_NEWER;UNITY_2019_1_OR_NEWER;UNITY_2018_4_OR_NEWER;UNITY_2018_3_OR_NEWER;UNITY_2017_1_OR_NEWER;UNITY_5_6_OR_NEWER;UNITY_5_3_OR_NEWER;UNITY_STANDALONE;UNITY_STANDALONE_WIN;ENABLE_MONO;ENABLE_INPUT_SYSTEM;NET_STANDARD_2_1;NET_STANDARD;CSHARP_7_3_OR_NEWER;PACKAGE_PHYSICS2D;PACKAGE_ANIMATION"

ENGINE_REFS=()
# all engine assemblies: since 6000.5 some attributes (e.g. PreserveAttribute) live in Unity.*.dll next to UnityEngine*.dll
while IFS= read -r f; do ENGINE_REFS+=("-r:$f"); done < <(find "$DATA/Managed/UnityEngine" -maxdepth 1 \( -name 'UnityEngine*.dll' -o -name 'Unity.*.dll' \) | sort)
echo "engine assemblies: ${#ENGINE_REFS[@]}"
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

echo "== Unity.InputSystem (package source, version from Packages/manifest.json)"
IS_WANT="$(grep -o '"com.unity.inputsystem": *"[^"]*"' "$ROOT/RatRpg/Packages/manifest.json" | sed 's/.*: *"//; s/"//')"
IS_DIR="${INPUTSYSTEM_DIR:-}"
if [ -z "$IS_DIR" ]; then
  IS_DIR="$OUT/InputSystem"
  git clone -q --depth 1 --branch "$IS_WANT" --filter=blob:none --sparse https://github.com/Unity-Technologies/InputSystem.git "$IS_DIR"
  git -C "$IS_DIR" sparse-checkout set Packages/com.unity.inputsystem
fi
IS_PKG="$IS_DIR/Packages/com.unity.inputsystem"
IS_HAVE="$(grep -o '"version": *"[^"]*"' "$IS_PKG/package.json" | head -1 | sed 's/.*: *"//; s/"//')"
[ "$IS_HAVE" = "$IS_WANT" ] || { echo "Input System source is $IS_HAVE but the project uses $IS_WANT"; exit 2; }
# the main assembly minus editor-only folders and the separate InputForUI assemblies
IS_FILES=$(find "$IS_PKG/InputSystem" -name '*.cs' | grep -v -E '/Editor/|/InputForUI/')
echo "input system files: $(echo "$IS_FILES" | wc -l)"
# versionDefines from Unity.InputSystem.asmdef that apply to this editor and our manifest (ugui, physics2d)
IS_DEFINES="UNITY_INPUT_SYSTEM_ENABLE_UI;UNITY_INPUT_SYSTEM_ENABLE_PHYSICS2D;UNITY_INPUT_SYSTEM_PLATFORM_SCROLL_DELTA;UNITY_INPUT_SYSTEM_INPUT_MODULE_SCROLL_DELTA;UNITY_INPUT_SYSTEM_INPUT_MODULE_NAVIGATION_DEVICE_TYPE;UNITY_INPUT_SYSTEM_SENDPOINTERHOVERTOPARENT;UNITY_INPUT_SYSTEM_PLATFORM_POLLING_FREQUENCY;UNITY_INPUTSYSTEM_SUPPORTS_MOUSE_SCRIPT_EVENTS;UNITY_INPUTSYSTEM_SUPPORTS_FOCUS_EVENTS"
csc -target:library -unsafe -out:"$OUT/Unity.InputSystem.dll" -define:"$IS_DEFINES" "${ENGINE_REFS[@]}" -r:"$OUT/UnityEngine.UI.dll" $IS_FILES

echo "== RatRpg.Game"
csc -target:library -out:"$OUT/RatRpg.Game.dll" "${ENGINE_REFS[@]}" -r:"$OUT/RatRpg.Core.dll" -r:"$OUT/UnityEngine.UI.dll" -r:"$OUT/Unity.InputSystem.dll" $(find "$ROOT/RatRpg/Assets/Scripts/Game" -name '*.cs')

echo "== RatRpg.Editor"
EDITOR_REFS=()
while IFS= read -r f; do EDITOR_REFS+=("-r:$f"); done < <(find "$DATA/Managed/UnityEditor" "$DATA/Managed" -maxdepth 1 -name 'UnityEditor*.dll' 2>/dev/null | sort -u)
csc -target:library -out:"$OUT/RatRpg.Editor.dll" -define:UNITY_EDITOR "${ENGINE_REFS[@]}" "${EDITOR_REFS[@]}" -r:"$OUT/RatRpg.Core.dll" -r:"$OUT/RatRpg.Game.dll" $(find "$ROOT/RatRpg/Assets/Editor" -name '*.cs')

echo "All Unity scripts compile against the real Unity API."
