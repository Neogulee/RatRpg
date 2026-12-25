#!/usr/bin/env bash
# Reads changed paths (one per line) on stdin; prints "true" if any of them can change what CI checks, "false" if the
# change is documentation only: notes/**, *.md outside Assets, and docs/** except the generated previews and audio.
# No paths at all (an empty or unreadable diff) = "true": when in doubt, check.
set -euo pipefail
any=false
while IFS= read -r p; do
  [ -n "$p" ] || continue
  any=true
  case "$p" in
    RatRpg/*|docs/preview/*|docs/audio/*) echo true; exit 0 ;;
    notes/*|docs/*|*.md) ;;
    *) echo true; exit 0 ;;
  esac
done
if [ "$any" = true ]; then echo false; else echo true; fi
