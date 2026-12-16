# 스트림 A — 게임플레이·밸런스

## 소유
`Core/Game*.cs`, `Core/Balance.cs`, `Core/AutoPlayer.cs`, `Core/GameState.cs`, `Core/SaveCodec.cs`, `Core/Items.cs`, `Core/Goals.cs`, `Core/NumberFormat.cs`, `Core/Rng.cs`, `Core/Defs.cs`의 규칙 부분(영웅·바이옴 수치, 특성, 전통, 재능, 건물), `Core/Loc.Gameplay.cs`, `sim/**`, `reports/**`, `DESIGN.md`.

## 검사
단위 테스트 + `balance`(23개 게이트) 필수. 수치를 바꿨으면 `endings`, `tradvalue`, `lapablate`, `story` 중 관련 도구로 근거를 남긴다. Core는 UnityEngine 금지·C# 9.

## 백로그 (위에서부터)
1. 액티브 스킬 이득이 -1.4%(참고 지표, 목표 2~25%): 스킬을 써도 진행이 안 빨라짐. `ablate`/`story`로 원인(재사용 대기·효과량·자동 시전과 겹침) 찾고 Balance로 조정.
2. 첫 1시간 정체(3.1분, 상한 5분)가 ±10% 노브 4개(ItemDropChance-, FarmRetrySeconds-, SlingerMarkPerMilestone-, BossTimeLimit+)에서 깨짐 — 여유 확보 검토.
3. 지표 하한 근처 감시: `sensitivity` 주기적 재실행(다음: 위 두 항목 뒤).

## 요청 (다른 스트림 → A)
- (비어 있음)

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

### A3 마지막 바퀴 차별화: 바이옴별 "메아리" 특성 (2026-12-16)
- 바퀴 4(지역 241~300, 세계의 끝)는 모든 적이 BackRow에 더해, 바이옴마다 그 바이옴에 없는 앞 바퀴의 특성 하나를 추가로 가짐: 초원=갑옷, 버섯숲=보호막, 하수도=독, 고양이성=보호막, 부엉이탑=갑옷. `BiomeDef.LapEchoTrait`, `Combatant.LapEcho`. 문구 `lap_echo_<trait>`(Loc.Gameplay), 표시는 B에 요청.
- 새 도구 `finalstretch N H`: 캐주얼 N시드로 각 바이옴 시작 일차(중앙값).

| 지역 | 241 | 253 | 265 | 277 | 289 | 300 |
|---|---|---|---|---|---|---|
| 이전 (일) | 9.1 | 10.6 | 12.4 | 15.1 | 18.0 | 20일 내 미도달 |
| 메아리 (일) | 9.1 | 11.0 | 13.0 | 16.0 | 18.4 | 20일 내 미도달 |

- 비용: 마지막 바퀴가 0.4~0.9일 느려짐(전체 18일 중). 바퀴 4는 리포트 게이트 시간대 밖이라 `balance`는 생성 시각 외 동일. `lapablate 6 200`도 동일(영웅 제외 시 바퀴 4 전에 멈춤 → 이 항목의 근거로는 무의미).
- 메모: NOTES의 "캐주얼 16일에 지역 ~210"은 옛 값. 지금은 9일에 241, 18일에 289. 세계의 끝(300)은 캐주얼 20일 안에 닿지 않음 — 다음에 확인할 거리.

### A4 오프라인 보고서 데이터 (2026-12-16)
- `Game.SimulateOffline`이 `OfflineReport`를 돌려주고 `Game.LastOffline`에도 둠: 골드·광석·처치·도토리(이주로 얻은 양)·유물, 자동 이주 횟수와 배율, 산 영웅 레벨(이주로 초기화된 런까지 합산), 전설 수, 현재 지역 전/후, 최고 지역 전/후·`NewZones`, `Capped`.
- 반환형만 void → 리포트로 바뀌어 기존 호출(GameRunner, sim Runner)은 그대로 컴파일. 로직 무변경(밸런스 리포트 생성 시각 외 동일).
- 테스트 `OfflineReport_TellsWhatHappened`(60개): 1시간 오프라인 = 이주 0·새 지역>0·레벨>0, 자동 이주 켠 12시간 = 이주≥1·배율>1, 한도 초과 = Capped.
- 팝업 교체는 B에 요청.

### A5 세계의 끝 도달 시간 → 유지 (2026-12-16)
- `finalstretch 6 720 [지역목록]`(지역 목록 인자 추가)로 캐주얼 도달 일차: 241=9.1, 277=16.0, 289=18.4, 292=20.0, 295=21.0, 297=22.0, 299=23.1, **300=24.0일**(시드 6개 범위 23.1~24.1).
- 기준을 정함: (1) 캐주얼이 4주 안에 세계의 끝, (2) 마지막 구간에 하루 넘게 멈추는 지역이 없을 것. 둘 다 충족(마지막 바이옴은 하루 약 2지역으로 서서히 느려질 뿐 벽 없음) → 수치 변경 없음.
- NOTES.md "알려진 특성"의 옛 수치(16일에 ~210)를 갱신.

### A6 sensitivity 재실행 (2026-12-16)
- 기본 상태 23/23. ±10%에서 깨지는 지표(성장률류 HpGrowth·GoldGrowth·HeroCostGrowth·MilestoneDmgMult·AcornExponent는 원래 민감 — 제외하고 보면):
  - `deadair_early_min`(3.1분/상한 5분): ItemDropChance-10% → 5.02, FarmRetrySeconds-10% → 5.38, SlingerMarkPerMilestone-10% → 5.35, BossTimeLimit+10% → 5.74. 가장 여유 없는 게이트.
  - `first_prestige_min`(39.1분/상한 45분): BossTimeLimit±, FarmRetrySeconds-, HerbHaste+ 에서 48~60분.
  - `class_min_impact`(11.3%/하한 8%): ItemMainPerZonePct-10% → 7.37.
  - `cart_value`(18.1%/상한 30%): 몇몇 노브에서 30~38%.
- 참고 지표인 액티브 스킬 이득이 -1.4%로 목표 범위(2~25%) 밖 → 백로그 1번으로.
