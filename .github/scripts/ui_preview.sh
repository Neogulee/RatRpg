#!/usr/bin/env bash
# UI preview for one or more seeds: scripted session, then --strict render. Every seed runs even if an earlier one fails.
# usage: ui_preview.sh <out-dir> <seed> [seed...]        (needs a built tools/uipreview, Release)
# On failure, <out-dir>/failed/ gets the PNGs of the failing shots plus the logs, and <out-dir>/failed/reproduce.txt one
# line per failed seed: what failed and the command that replays it.
set -uo pipefail
out="${1:?usage: ui_preview.sh <out-dir> <seed...>}"; shift
root="$(cd "$(dirname "$0")/../.." && pwd)"
failed="$out/failed"
rm -rf "$failed"
bad=0

fail() { # <seed> <stage> <reason>
  mkdir -p "$failed"
  echo "FAILED seed $1 ($2): $3 | reproduce: dotnet build tools/uipreview -c Release && PREVIEW_SEED=$1 dotnet run --project tools/uipreview -c Release --no-build -- /tmp/pv && python3 tools/uipreview/render.py /tmp/pv --strict" >> "$failed/reproduce.txt"
  bad=1
}

for seed in "$@"; do
  dir="$out/seed$seed"
  rm -rf "$dir"; mkdir -p "$dir"
  run_ok=1; shots=""
  PREVIEW_SEED="$seed" dotnet run --project "$root/tools/uipreview" -c Release --no-build -- "$dir" 2>&1 | tee "$dir/session.log" || run_ok=0
  if [ "$run_ok" = 0 ]; then
    why="$(grep -m1 -iE 'unhandled exception|BLOCKED BUTTON|\[exception\]|\[error\]' "$dir/session.log" | cut -c1-300)"
    fail "$seed" session "${why:-see session.log}"
    # the picture closest to the failure: the last one drawn (zz_failure if the session could still draw)
    if ! grep -q 'Unhandled exception' "$dir/session.log"; then
      shots="$(grep -oE 'BLOCKED BUTTON in [A-Za-z0-9_]+' "$dir/session.log" | awk '{print $NF}' | sort -u)"
    fi
    [ -n "$shots" ] || shots="$(find "$dir" -maxdepth 1 -name '*.json' -printf '%T@ %f\n' | sort -n | tail -2 | cut -d' ' -f2 | sed 's/\.json$//')"
  fi
  # after a failed session the shots taken so far are still worth seeing, so render them too
  if ! python3 "$root/tools/uipreview/render.py" "$dir" --strict 2>&1 | tee "$dir/render.log"; then
    issue="$(grep -A1 'layout issue(s)' "$dir/render.log" | tail -1 | sed 's/^ *//' | cut -c1-300)"
    [ "$run_ok" = 1 ] && fail "$seed" render "${issue:-see render.log}"
    shots="$shots $(sed -n '/layout issue(s)/,$p' "$dir/render.log" | grep -oE '^  [A-Za-z0-9_]+\.json' | sed 's/^ *//; s/\.json$//' | sort -u)"
  fi
  if [ -n "${shots// /}" ]; then
    mkdir -p "$failed"
    cp "$dir/session.log" "$failed/seed$seed-session.log"; cp "$dir/render.log" "$failed/seed$seed-render.log"
    for s in $shots; do
      for png in "$dir/$s".png "$dir/$s"_*.png; do [ -f "$png" ] && cp "$png" "$failed/seed$seed-$(basename "$png")"; done
    done
  fi
done
exit $bad
