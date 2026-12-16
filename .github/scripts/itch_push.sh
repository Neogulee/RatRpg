#!/usr/bin/env bash
# Upload a Windows build folder to itch.io with butler.
#   usage: itch_push.sh <build-dir> [--dry-run]
#   env:   ITCH_GAME        itch.io "user/game" (lower-case), e.g. neogulee/burrow-brigade   (repo variable)
#          BUTLER_API_KEY   from https://itch.io/user/settings/api-keys                     (repo secret)
#          ITCH_CHANNEL     default "windows" (a name containing "windows" is tagged as a Windows download)
#          BUTLER_VERSION   default "LATEST" (or e.g. 15.24.0 to pin)
# The version shown on itch.io comes from <build-dir>/version.txt (written by BuildScript after a build).
set -euo pipefail

DIR="${1:?usage: itch_push.sh <build-dir> [--dry-run]}"
DRY="${2:-}"
CHANNEL="${ITCH_CHANNEL:-windows}"
GAME="${ITCH_GAME:-}"

fail() { echo "itch_push: $*" >&2; exit 1; }

[ -d "$DIR" ] || fail "build folder '$DIR' not found"
[ -f "$DIR/BurrowBrigade.exe" ] || fail "'$DIR' has no BurrowBrigade.exe"
[ -f "$DIR/version.txt" ] || fail "'$DIR' has no version.txt (build with BuildScript)"
[ -n "$GAME" ] || fail "ITCH_GAME is not set (repo variable, e.g. neogulee/burrow-brigade)"
[[ "$GAME" =~ ^[a-z0-9_-]+/[a-z0-9_-]+$ ]] || fail "ITCH_GAME must be lower-case user/game, got '$GAME'"
[ "$DRY" = "--dry-run" ] || [ -n "${BUTLER_API_KEY:-}" ] || fail "BUTLER_API_KEY is not set"

# never ship debug-symbol side folders
find "$DIR" -maxdepth 1 -type d \( -name '*_DoNotShip' -o -name '*_ButDontShipItWithYourGame' \) -exec rm -rf {} +

# version.txt must be a single UTF-8 line for --userversion-file
VERSION="$(tr -d '\r\n' < "$DIR/version.txt")"
[ -n "$VERSION" ] || fail "version.txt is empty"
printf '%s' "$VERSION" > "$DIR/version.txt"

if ! command -v butler > /dev/null; then
  BIN="${RUNNER_TEMP:-/tmp}/butler"
  mkdir -p "$BIN"
  curl -fsSL -o "$BIN/butler.zip" "https://broth.itch.zone/butler/linux-amd64/${BUTLER_VERSION:-LATEST}/archive/default"
  unzip -oq "$BIN/butler.zip" -d "$BIN"
  chmod +x "$BIN/butler"
  export PATH="$BIN:$PATH"
fi
butler -V

ARGS=(push "$DIR" "$GAME:$CHANNEL" --userversion-file "$DIR/version.txt")
[ "$DRY" = "--dry-run" ] && ARGS+=(--dry-run)
echo "butler ${ARGS[*]}"
butler "${ARGS[@]}"
echo "pushed $VERSION to https://${GAME%%/*}.itch.io/${GAME#*/} ($CHANNEL)"
