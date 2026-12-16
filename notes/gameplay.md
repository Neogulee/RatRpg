# 스트림 A — 게임플레이·밸런스

## 소유
`Core/Game*.cs`, `Core/Balance.cs`, `Core/AutoPlayer.cs`, `Core/GameState.cs`, `Core/SaveCodec.cs`, `Core/Items.cs`, `Core/Goals.cs`, `Core/NumberFormat.cs`, `Core/Rng.cs`, `Core/Defs.cs`의 규칙 부분(영웅·바이옴 수치, 특성, 전통, 재능, 건물), `Core/Loc.Gameplay.cs`, `sim/**`, `reports/**`, `DESIGN.md`.

## 검사
단위 테스트 + `balance`(23개 게이트) 필수. 수치를 바꿨으면 `endings`, `tradvalue`, `lapablate`, `story` 중 관련 도구로 근거를 남긴다. Core는 UnityEngine 금지·C# 9.

## 백로그 (위에서부터)
1. 개인 기록용 상태: 엔딩까지 걸린 시간(이미 `EndingPlayTime`), 최단 이주 간격, 최고 이주 배율, 최고 바퀴 — `GameState` 필드 + 세이브 + 테스트. 화면 표시는 B에 요청.
2. 장비 세트 효과 검토: 같은 바이옴 장비 2/3개 착용 보너스. 먼저 시뮬로 "장비 비교가 의미 있는지" 지표(gear_impact) 확인 후 결정.
3. 엔딩 후 바퀴 5 이상(지역 241~300)의 특성: 지금은 4에서 고정 — 두 특성 동시 적용 등 마지막 구간 차별화.
4. 오프라인 진행 보고서 데이터 보강(오프라인 동안 이주 여부, 새 지역 수) — 표시 요청은 B로.
5. 지표 하한 근처(영웅 제외 영향 등) 감시: `sensitivity` 주기적 재실행.

## 요청 (다른 스트림 → A)
- (비어 있음)

## 기록
- (병렬 분할 이전 기록은 NOTES.md #1~#37)
