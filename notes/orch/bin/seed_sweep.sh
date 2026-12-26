#!/bin/bash
# seed_sweep.sh <worktree> [결과 파일]: 미리보기 실행을 여러 시드로 돌려 흔들리는 장면을 찾는다(렌더 없음, 시드당 1~2분).
# 먼저 그 worktree에서 `dbuild tools/uipreview -c Release`를 해 둘 것. 2026-12-26 main(0b65c1b)에서는 16개 전부 통과했다.
wt="${1:?worktree 경로}"; out="${2:-/tmp/seed_sweep.log}"; : > "$out"
cd "$wt" || exit 1
for s in 1 77 8041 8249 8754 8765 16262 16451 24568 24576 24586 24590 639337619327160944 31337 424242 90001; do
  rm -rf /tmp/sweep-$s
  PREVIEW_SEED=$s "$(dirname "$0")/heavy" dotnet run --project tools/uipreview -c Release --no-build -- /tmp/sweep-$s > /tmp/sweep-$s.log 2>&1
  rc=$?
  n=$(ls /tmp/sweep-$s/*.json 2>/dev/null | wc -l)
  echo "seed $s rc=$rc shots=$n $(grep -m1 -E 'Unhandled|Exception|expected to see|did not|wrong' /tmp/sweep-$s.log | cut -c1-200)" >> "$out"
  rm -rf /tmp/sweep-$s
done
echo DONE >> "$out"
