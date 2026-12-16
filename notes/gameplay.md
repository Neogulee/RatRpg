# 스트림 A — 게임플레이·밸런스

## 소유
`Core/Game*.cs`, `Core/Balance.cs`, `Core/AutoPlayer.cs`, `Core/GameState.cs`, `Core/SaveCodec.cs`, `Core/Items.cs`, `Core/Goals.cs`, `Core/NumberFormat.cs`, `Core/Rng.cs`, `Core/Defs.cs`의 규칙 부분(영웅·바이옴 수치, 특성, 전통, 재능, 건물), `Core/Loc.Gameplay.cs`, `sim/**`, `reports/**`, `DESIGN.md`.

## 검사
단위 테스트 + `balance`(23개 게이트) 필수. 수치를 바꿨으면 `endings`, `tradvalue`, `lapablate`, `story` 중 관련 도구로 근거를 남긴다. Core는 UnityEngine 금지·C# 9.

## 백로그 (위에서부터)
1. 엔딩 후 바퀴 5 이상(지역 241~300)의 특성: 지금은 4에서 고정 — 두 특성 동시 적용 등 마지막 구간 차별화.
2. 오프라인 진행 보고서 데이터 보강(오프라인 동안 이주 여부, 새 지역 수) — 표시 요청은 B로.
3. 지표 하한 근처(영웅 제외 영향 등) 감시: `sensitivity` 주기적 재실행.

## 요청 (다른 스트림 → A)
- [B→A] 개인 기록이 "데이터 초기화"에서 같이 지워짐: `GameRunner.ResetSave()`가 새 `GameState`를 만들어 `FastestMigration`·`BestMigrationGain`·`EndingPlayTime`·`BestStageEver`(BestLap)가 사라진다. 재시작 후 비교가 목적이면 초기화 때 넘겨줄 필드를 정해 주세요(예: `GameState.CarryRecordsFrom(old)` + 테스트; GameRunner는 E 소유라 한 줄 호출만). 화면은 B#3에서 이미 표시 중 (2026-12-16)

## 기록
- (병렬 분할 이전 기록은 NOTES.md #1~#37)

### A1 개인 기록 상태 (2026-12-16)
- `GameState.FastestMigration`(이주 시점의 RunTime 최솟값), `BestMigrationGain`(이주 한 번의 `AcornDamageMult` 후/전 비율 최댓값) 추가, 세이브 키 `fastMig`/`bestMigGain`(옛 세이브는 0=기록 없음). `BestLap`은 `BestStageEver`에서 계산(저장 불필요). 기록은 `Prestige()`에서 갱신.
- "단일 런 최고 지역"도 검토했지만 `BestStageEver`와 같은 값이라 뺌.
- 테스트 `PersonalRecords_TrackMigrations_AndSurviveSave`(56개). 밸런스 리포트는 생성 시각 외 동일(로직 무변경). 표시는 B에 요청.

### A2 장비 세트 효과 검토 → 보류 (2026-12-16)
- 새 도구 `gearcheck N H`: 적극형으로 (a) 평소, (b) 체크마다 슬롯별 장비를 영웅에게 무작위 재분배(`Persona.ShuffleGear` — "누가 입나" 선택 무시), (c) 장비 없음을 비교하고, 영웅별 "한 바이옴에서 온 장비 최대 개수"를 5분마다 샘플.
- 결과(시드 6개 중앙값, 지역):

| 시간 | 평소 | 무작위 착용자 | 장비 없음 | 같은 바이옴 3개 / 2개 이상 |
|---|---|---|---|---|
| 2h | 23.4 | 20.7 | 9.0 | 77% / 94% |
| 6h | 59.5 | 59.4 | 22.3 | 53% / 94% |
| 30h | 120.9 | 114.9 | 61.5 | 27% / 82% |

- 해석: 장비 자체는 크다(gear_impact 71.8%). 하지만 드랍이 현재 지역에서 나오고 수치가 지역에 선형이라 장비가 늘 "지금 바이옴" 것으로 채워진다 → 2개 세트는 82~94% 자동 충족. 바이옴 세트 보너스는 선택이 아니라 사실상 상시 버프가 되어 고려할 거리를 만들지 못함. 착용자 선택 가치도 0~5%로 작음(자동 장착이 처리).
- 결정: 세트 효과 넣지 않음. 장비 비교를 의미 있게 하려면 "바이옴과 무관한 선택 축"(예: 전설 효과 조합)이 필요 — 아이디어만 남김.
