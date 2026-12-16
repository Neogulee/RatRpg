# 스트림 A — 게임플레이·밸런스

## 소유
`Core/Game*.cs`, `Core/Balance.cs`, `Core/AutoPlayer.cs`, `Core/GameState.cs`, `Core/SaveCodec.cs`, `Core/Items.cs`, `Core/Goals.cs`, `Core/NumberFormat.cs`, `Core/Rng.cs`, `Core/Defs.cs`의 규칙 부분(영웅·바이옴 수치, 특성, 전통, 재능, 건물), `Core/Loc.Gameplay.cs`, `sim/**`, `reports/**`, `DESIGN.md`.

## 검사
단위 테스트 + `balance`(23개 게이트) 필수. 수치를 바꿨으면 `endings`, `tradvalue`, `lapablate`, `story` 중 관련 도구로 근거를 남긴다. Core는 UnityEngine 금지·C# 9.

## 백로그 (위에서부터)
1. **A2 손 안 대도 손해 적게**: 미니 모드가 기본이 되면 클릭 빈도가 줄어듦 → 방치/캐주얼 페르소나 기준으로 자동화 해금 시점(자동 기술 이주 6회 등) 재검토, 방치/적극 비율 지표 유지.
2. **A3 "고개 들 이유" 이벤트**: 수레 외에 드물게 지나가는 보상 이벤트 1종(예: 길 잃은 아기 쥐 — 클릭하면 도토리), 무시해도 손해 작게. 시뮬 지표(클릭 가치)와 함께.
3. 지표 하한 근처 감시: `sensitivity` 주기적 재실행(다음 큰 수치 변경 뒤).

## 요청 (다른 스트림 → A)
- [E→all] CI logic 잡에 `tools/unitycheck/check_project.py` 추가: Assets 아래 새 파일엔 `.meta`가 함께 있어야 초록. 만들기: `printf 'fileFormatVersion: 2\nguid: %s\n' $(python3 -c "import uuid;print(uuid.uuid4().hex)") > X.cs.meta` (2026-12-17)
- [B→A] 개인 기록이 "데이터 초기화"에서 같이 지워짐: `GameRunner.ResetSave()`가 새 `GameState`를 만들어 `FastestMigration`·`BestMigrationGain`·`EndingPlayTime`·`BestStageEver`(BestLap)가 사라진다. 재시작 후 비교가 목적이면 초기화 때 넘겨줄 필드를 정해 주세요(예: `GameState.CarryRecordsFrom(old)` + 테스트; GameRunner는 E 소유라 한 줄 호출만). 화면은 B#3에서 이미 표시 중 (2026-12-16) → 완료 (A9)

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

### A7 액티브 스킬 이득 지표 바로잡기 (2026-12-16)
- 리포트의 skill_value가 -1.4%. 새 도구 `skillvalue N [h0 h1]`(스킬 안 씀 / 될 때마다 / 보스에만 나팔, 같은 시드 짝 비교):

| 구간 | 될 때마다 | 보스에만 | 비고 |
|---|---|---|---|
| 0.5~1.5h (12시드) | +7.2% (11/12) | +3.9% | |
| 0.5~2h (30시드) | +8.7% (25/30) | +5.0% | |
| 1~3h | +4.9% | +2.4% | |
| 3~6h | +0.7% | +0.1% | 자동 시전(이주 6회) 해금 뒤 "안 씀" 페르소나도 자동으로 씀 |
| 3~6h, 자동 시전 끔 | +2.2% | +1.7% | |

- 원인: (1) 3~6h는 자동 시전 해금 뒤라 비교 대상이 같아짐, (2) 5시드는 효과(수%)보다 잡음이 큼(같은 0.5~2h 창에서 리포트 5시드는 -3.4%).
- 수치 조정 시도(Balance 임시 변경, 3~6h): 나팔 x3 → +3.2%, x4/x3 → +3.1%, 지속 2배 → +2.5%, 쿨 180초 → +2.6%. 3~6h는 이주 배율이 진행을 좌우해 스킬 수치를 크게 올려도 거의 안 움직임 → 수치 변경 없음.
- 변경: skill_value를 "0.5~2h(자동 시전 전), 짝 시드 24개 × 2시간"으로 측정(`skillOn/skillOff` 잡, 기존 `noskill` 6h 잡 제거). 리포트 값 8.0%(참고, 범위 안). 게이트 23/23 그대로.

### A8 첫 1시간 정체 여유 → 유지 (2026-12-16)
- 새 도구 `deadair N [Name=value]`: 적극형 첫 1시간의 가장 긴 조용한 구간의 시작 시각·길이·그때 스테이지. 24시드: 중앙값 3.3분, 최대 5.9분. 대부분 첫 이주 전(16~48분) 지역 7~10의 끝 스테이지(69/89/99)에서 골드가 모일 때까지.
- 시도(24시드 deadair + balance 게이트):

| 변경 | deadair 중앙/최대 | 게이트 | 부작용 |
|---|---|---|---|
| 없음 | 3.3 / 5.9분 | 23/23 | |
| BossHpMult 9→8.1 | 3.2 / 5.3 | 22/23 | 첫 이주 45.1분 ❌ |
| BossHpMult 9→7.5 | 2.9 / 5.6 | 23/23 | 첫 이주 43.1분, 바이옴 벽 2.99(상한 3.0), 1~10h 정체 4.6분 |
| ItemDropChance 0.035→0.045 | 3.2 / 5.0 | — | |
| BossTimeLimit 30→27 | 3.0 / 5.8 | — | |

- 결론: 정체를 줄이면 첫 이주·바이옴 벽이 상한 쪽으로 밀려 다른 여유를 잃음(지표끼리 맞물림). 수치 변경 없음, 감시만.

### A9 개인 기록이 데이터 초기화를 넘어가게 (B 요청, 2026-12-16)
- `GameState.CarryRecordsFrom(old)`: 최단 이주·최고 이주 배율·최단 엔딩 시간·초기화 전 최고 스테이지·재시작 횟수를 새 게임으로 넘김. 게임 진행(BestStageEver, 머리말 출발 등)은 그대로 처음부터.
- 새 필드 `FastestEnding`(엔딩 때 PlayTime 최솟값, 옛 세이브는 EndingPlayTime으로 채움), `RecordStage`, `Restarts`. `BestLap`은 max(BestStageEver, RecordStage)로 계산 → 화면 코드 변경 없이 초기화 뒤에도 유지. 세이브 키 `fastEnd`/`recStage`/`restarts`.
- `GameRunner.ResetSave()`에 한 줄 호출 추가 [cross:E]. 테스트 `PersonalRecords_SurviveDataReset`(65개). 로직 무변경(리포트 생성 시각 외 동일).

### 버그: 에디터 "type is not a supported int value" (2026-12-16, 사용자 제보) [cross:E]
- 원인: `Editor/BuildScript.cs`의 `DisableDynamicBatching()`이 ProjectSettings의 `m_StaticBatching`/`m_DynamicBatching`(Unity 6에선 bool 프로퍼티)를 `SerializedProperty.intValue`로 읽고 써서 예외. 에디터가 설정을 적용할 때마다 콘솔에 오류.
- 수정: `GetInt/SetInt` 도우미가 `propertyType == Boolean`이면 `boolValue`, 아니면 `intValue`를 씀(`activeInputHandler`도 같은 경로). unitycheck 스텁에 `boolValue`/`propertyType`/`SerializedPropertyType` 추가. E 소유 파일이라 몇 줄만 고침.

### A10 곁눈질 리듬 지표 + 수레 빈도 상한 (2026-12-17, 백로그 A1)
- "볼 가치 있는 순간" 정의(`Runner.GlanceKind`): 수레 등장, 손으로 쓸 기술 준비(자동 시전 전), 이주 가능(자동 이주 꺼짐), 전통 선택 가능, 첫 발견(새 종·영웅 해금·유물). 창이 켜진 동안만, 60초 안의 순간은 한 번 보면 되니 한 번으로 묶음. 새 도구 `glance <persona> N [h0 h1]`.
- 측정(시드 8개): 상한 없을 때 적극형 0.5~6h **37.8회/h**, 6~24h 38.7회/h, 간격 83%가 2분 미만. 원인은 "단골 수레" 재능의 빈도 +20%/레벨에 상한이 없어 후반엔 수레가 약 70초마다 옴(수레만 43~48회/h).
- 변경(Balance): `CartRegularFreqMax = 1.4`(빈도는 2레벨까지만), 상한을 넘는 빈도는 수레 보상(골드·광란 시간)으로 바꿈 → 시간당 수레 산출은 같음(`Game.CartFrequency/CartValueMult`, 테스트). 하드코딩 0.2/0.5도 Balance로(`CartRegularFreqPerLevel`, `CartRegularValuePerLevel`).
- 결과: 적극형 0.5~6h 25.7회/h(간격 중앙 2.2분), 캐주얼 23.0, 방치 21.1, 적극형 6~24h 23.6회/h. 가장 긴 무소식 4~5분.
- 보상 전환 없이 상한만 두면 엔딩 +0.8h, 바이옴 벽 3.28 ❌ → 전환 후 엔딩 6.7h, 바이옴 벽 2.46, 수레 가치 18.5%.
- 새 게이트 2개(FunTargets): `glance_rate_h` 10~30회/h(적극형 0.5~6h; 넘으면 일하는 사람에게 방해), `glance_quiet_min` ≤15분(캐주얼 창 켜둔 동안 최장 무소식; 넘으면 잊힘). 리포트 25/25.
