# 스트림 A — 게임플레이·밸런스

## 소유
`Core/Game*.cs`, `Core/Balance.cs`, `Core/AutoPlayer.cs`, `Core/GameState.cs`, `Core/SaveCodec.cs`, `Core/Items.cs`, `Core/Goals.cs`, `Core/NumberFormat.cs`, `Core/Rng.cs`, `Core/Defs.cs`의 규칙 부분(영웅·바이옴 수치, 특성, 전통, 재능, 건물), `Core/Loc.Gameplay.cs`, `sim/**`, `reports/**`, `DESIGN.md`.

## 검사
단위 테스트 + `balance`(23개 게이트) 필수. 수치를 바꿨으면 `endings`, `tradvalue`, `lapablate`, `story` 중 관련 도구로 근거를 남긴다. Core는 UnityEngine 금지·C# 9.

## 백로그 (위에서부터) — 재설계 3 (근거: notes/benchmark.md)
1. **R3 곁눈질 리듬 재측정**: 상시 글자가 사라지고(B R5) 알림이 말풍선이 되면 "반응할 순간" 간격이 대역 안인지 다시 재기(A10 지표, 패널 없음 기준). — **대기: B R5 머지 뒤**(2026-12-17 기준 B는 R1 단계). A10 지표는 UI와 무관하게 "게임이 만드는 순간"을 세므로, 재측정 때는 B가 말풍선으로 옮기며 빠뜨린 신호(곁눈질 신호 목록과 대조)가 없는지와 묶음 60초가 말풍선 표시 시간과 맞는지를 확인.
2. 지표 하한 감시: 큰 수치 변경 뒤 `sensitivity` 재실행(biome_wall, first_prestige).

### 파밍·빌드 "보따리" (근거: notes/loot.md, 사용자 승인 2026-12-17) — 지금 A 최우선
L1. 키워드 옵션(트리거형, 태그 6종 × 3~4개) + 태그 시너지 2/4/6 단계를 Core에. 키워드 장비는 자동 장착이 빼지 않음(설정 `AutoEquipKeywords` 기본 끔). SaveCodec 버전 +1, 옛 장비 호환 테스트.
L2. 보스 상자 드래프트: 상자 +1(최대 3, 넘치면 오래된 것 자동 선택), 3개 제시 규칙(주력 태그·다른 태그·무작위), 고르기 액션, `GameEventType.ChestReady`/`ChestOpened`. B·E에 API 요청 칸으로 안내.
L3. 맞춤(장비 지역 → 현재)·다시 굴리기(비키워드 옵션 1, 비용 증가)·이주 때 가보 1개.
L4. 봇 드래프트 전략(greedy/focus/random) + FunTargets 4개(빌드 다양성, 시간당 선택 2~6, focus > greedy, 상자 안 연 방치 봇 하한) → `balance` 초록까지 튜닝.

## 요청 (다른 스트림 → A)
- [E→all] (확인함, A는 Assets 새 파일 만들 때 .meta 같이) CI logic 잡에 `tools/unitycheck/check_project.py` 추가: Assets 아래 새 파일엔 `.meta`가 함께 있어야 초록. 만들기: `printf 'fileFormatVersion: 2\nguid: %s\n' $(python3 -c "import uuid;print(uuid.uuid4().hex)") > X.cs.meta` (2026-12-17)
- [B→A] 개인 기록이 "데이터 초기화"에서 같이 지워짐: `GameRunner.ResetSave()`가 새 `GameState`를 만들어 `FastestMigration`·`BestMigrationGain`·`EndingPlayTime`·`BestStageEver`(BestLap)가 사라진다. 재시작 후 비교가 목적이면 초기화 때 넘겨줄 필드를 정해 주세요(예: `GameState.CarryRecordsFrom(old)` + 테스트; GameRunner는 E 소유라 한 줄 호출만). 화면은 B#3에서 이미 표시 중 (2026-12-16) → 완료 (A9)
- [D→A] 보따리(L) 이벤트를 만들 때 이름 제안: `ChestDropped`(상자 생김), `ChestOpened`, `CardPicked`, `SynergyTierUp`(시너지 단계 켜짐). 소리는 이미 준비됨(`Sfx.PlayLoot("chest"/"chest_open"/"card"/"synergy")`) — 이벤트가 main에 들어오면 D가 `Sfx.OnGameEvent`에 연결함. 다른 이름이어도 괜찮으니 여기 한 줄만 남겨 줘 (2026-12-17)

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
- 참고 지표인 액티브 스킬 이득이 -1.4%로 목표 범위(2~25%) 밖 → A15에서 조사.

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

### A11 손 안 대도 손해 적게: 자동 이주 해금 10→5회 + 해금 시 자동으로 켜짐 (2026-12-17, 백로그 A2)
- 새 페르소나 `mini`(2시간마다 패널 열기, 수레 1%, 기술 안 씀)와 도구 `handsoff N [Name=value]`: 적극형 대비 최고 스테이지 비율(2~40h)과 자동 기술·자동 이주 해금 시각.
- 변경 전(해금 10회): mini 0.30@4h · 0.55@10h · 0.60@20h · 0.50@40h, 자동 이주 해금 30h. 이주가 체크인 때만 일어나서 2시간에 한 번이 상한이었음.
- 시도:

| 자동 이주 해금 | mini @10h/20h/40h | idle @10h | 게이트 | 비고 |
|---|---|---|---|---|
| 10 (이전) | 0.55 / 0.60 / 0.50 | 0.75 | 25/25 | |
| 5 + 기본 켜짐 | 0.55 / 0.69 / 0.64 | 0.81 | 25/25 | **채택** |
| 3 + 기본 켜짐 | 0.65 / 0.71 / 0.65 | 0.83 | 24/25 | 방치형 엔딩 10.6h ❌(하한 12h) |
| 1 + 기본 켜짐 | 0.79 / 0.76 / 0.71 | 0.84 | 23/25 | 방치형 엔딩 10.5h ❌, 최적/무작위 1.02 ❌ — 이주 타이밍이 핵심 판단이라 너무 일찍 자동화하면 잘 하든 못 하든 같아짐 |

- 해금되는 순간 `S.AutoMigrate = true`(이주 탭에서 끌 수 있음). 미니 모드 사용자는 토글을 찾지 않아도 됨. 새 문구 `auto_migrate_unlocked_on`(B에 교체 요청).
- 결과 게이트 25/25: 엔딩 적극 6.4h·캐주얼 8.9h·방치 12.1h, 최적/무작위 1.60, 방치/적극 0.76. 참고 지표 `mini_vs_active` @20h 0.66 추가(5시드 잡음이 커서 게이트 제외).
- 초반(4~6h) mini 0.3~0.4는 그대로 — 처음 5번 이주가 손으로 하는 것이라서. 더 당기려면 "첫 이주 몇 번" 자체를 줄여야 하는데 판단 가치(최적/무작위)와 맞바꿈.

### A12 "고개 들 이유": 길 잃은 아기 쥐 (2026-12-17, 백로그 A3)
- 지역 8부터 창이 켜진 동안 30~60분마다 아기 쥐가 30초 동안 지나감(수레의 2배 — 일하던 사람이 알아챌 시간). 클릭하면 도토리 max(1, ⌈5% × max(보유, 지금 이주하면 받을 양)⌉) — 바로 피해 보너스(+3%/개)로 들어감. 오프라인 중엔 안 나옴. `Game.ClickPup/PupReward/PupVisible`, 이벤트 `PupAppeared/PupRescued/PupMissed`(enum 끝에 추가), `S.PupsRescued`(세이브 `pups`). 문구 Loc.Gameplay. 수치는 Balance `Pup*`.
- 아기 쥐는 **별도 난수열**(`_pupRng`)을 써서 전투 주사위를 밀지 않음 → 구하지 않은 판은 이전과 같은 결과(다른 지표 흔들림 최소).
- 새 도구 `pupvalue N [h0 h1]`(같은 시드 구함/무시 짝 비교). 지분별(16~24시드, 3~6h): 3% +0.8%, 5% +0.5%(13/24), 6% +1.6%, 10% +0.5% — 모두 잡음 수준. 0.5~3h 3%: +2.1%. 진행은 이주가 좌우해 작은 도토리 보상은 거의 안 보임 → "무시해도 손해 작게"는 충족, 체감 보상은 "+N 도토리" 알림이 담당. 5% 채택.
- 참고 지표 `pup_value`(0~6%, 리포트 1.0%), 곁눈질 리듬 25회/h(아기 쥐 1.3회/h 추가) 범위 안. 게이트 25/25. 테스트 73개.
- 표시·클릭은 B, 스프라이트는 C에 요청.

### A13 방치형 엔딩 하한 재검토 (2026-12-17)
- A11 뒤 방치형 엔딩 12.1h(하한 12h). `endings idle 12`: 11.5~13.9h, 중앙 12.7h — 시드 12개 중 3개가 하한 아래.
- 원인 분리(시드 12개 중앙값): 자동 이주 해금 10 → 15.0h, 9 → 14.5h, 8 → 13.9h, 7 → 13.0h, 6 → 12.9h, 5 → 12.7h. 수레 상한(A10)·아기 쥐(A12)는 영향 없음(14.8h / 12.4h).
- 맞바꿈: 미니 모드 이득은 해금 ≤6에서만 생김(@20h mini/적극: 5 → 0.69, 6 → 0.63, 7 → 0.57, 8~9 → 0.59, 10 → 0.60; @40h 5 → 0.64, 8 → 0.50). 즉 "방치형 엔딩 ≥12h"와 "손 안 대도 손해 적게"(A2)가 정면으로 부딪힘.
- 결정: 해금 5 유지. 절대 하한 12h는 근거 기록이 없었고(DESIGN §4에도 없음), 지키려던 것은 "신경 써서 하면 확실히 빠르다"라고 보고 **상대 게이트**로 바꿈: `ending_idle_vs_active` 1.5~4배(현재 1.92). `ending_idle_h` 하한은 10h로(시드 최저 11.5h). 게이트 26/26.
- 영향: 방치형 플레이어는 첫 접속일(14h) 안에 엔딩 도달 — 데스크탑 방치형으로 하루 켜 두면 1막이 끝나는 속도. 더 길게 원하면 엔딩 전 전체 속도(EnemyHpGrowth 등)로 조정할 일이지 자동화를 늦출 일은 아님.

### A14 sensitivity 재실행 (A10~A13 뒤, 2026-12-17)
- 기본 26/26. 성장률류(EnemyHpGrowth·GoldGrowth·HeroCostGrowth·MilestoneDmgMult·AcornExponent)는 여전히 ±10%에 크게 반응(원래 그럼).
- A6 대비 바뀐 점: **biome_wall이 가장 약함** — EnemyAtkGrowth-10% 3.02, MilestoneHpMult+10% 3.67, BossHpMult-10% 3.22, BossAtkMult-10% 4.11, BossTimeLimit+10% 3.26, TalentDmgPerLevel+10% 3.59, EmberAura+10% 4.41, HerbAura+10% 3.35. 대부분 "더 쉽게" 방향 → 비율 지표의 분모(중앙 바이옴 시간)가 줄어서. 백로그 1번으로.
- 그대로인 약한 곳: `deadair_early_min`(ItemDropChance-, FarmRetrySeconds-, SlingerMark-, BossTimeLimit+에서 5.0~5.4), `first_prestige_min`(BossTimeLimit±, FarmRetry-, HerbHaste+, MilestoneDmg+에서 45~60).
- 새 게이트 `ending_idle_vs_active`는 성장률 노브 외엔 안 깨짐. `class_min_impact`는 Slinger+10% 6.02, 성장률 몇 개에서 7 안팎.

### A15 biome_wall 취약성 조사 → 유지 (2026-12-17)
- 바이옴별 첫 돌파(적극형): 초원 1.50h, 버섯숲 0.75h, 하수도 0.67h, 고양이성 1.00h, **부엉이탑 2.44h**(→ 2.44배).
- `finalstretch 8 10 <지역들> active`(PR #65: 페르소나 인자 추가, 72h 이하는 시간 단위로 출력): 지역 49 3.9h → 55 4.8h → 58 5.7h → 60 6.4h. 지역당 0.2~0.5h로 **서서히** 느려질 뿐 튀는 지역 없음 = 엔딩 직전 등반 곡선.
- 부엉이탑 특성 하나씩 끄기(Defs 임시 변경): 보호막(owl_sage) 끔 2.33, 독(snake) 끔 2.44, 뒷줄(bat) 끔 2.23 → 특성이 원인 아님.
- "한 지역짜리 벽" 지표도 시도(지역 시간 / 주변 6지역 중앙값): 25배가 나왔는데 원인은 첫 이주 전 지역 9~10(0.4h vs 앞 지역 3~6분)과 이주 뒤 재등반 지역(1분 미만) — 이주 구조 때문에 의미 없는 지표라 버림.
- 결론: biome_wall의 민감도는 구조적(쉬운 쪽 노브는 앞 바이옴을 더 줄여 분모가 작아짐). 수치·지표 변경 없음. 쉬운 쪽으로 크게 바꿀 때는 이 게이트가 먼저 걸린다는 것만 기억.

### A16 첫 1시간 게이트를 짝 시드 24개로 (2026-12-17)
- `first_prestige_min`·`deadair_early_min`이 적극형 5시드 중앙값이라 민감도에서 노이즈로 깨지는지 확인. 전용 잡 `early`(적극형 1.5h × 시드 24개, 리포트 +2초 정도, 전체 14초)로 바꿈.
- 값: 첫 이주 39.1 → **37.1분**, 첫 1시간 정체 3.1 → 3.1분. 게이트 26/26.
- sensitivity(성장률류 제외) 비교:

| 노브 ±10% | 이전(5시드) | 지금(24시드) |
|---|---|---|
| ItemDropChance -10% | 정체 5.02 ❌ | 통과 |
| FarmRetrySeconds -10% | 첫 이주 54.1 · 정체 5.38 ❌ | 통과 |
| SlingerMarkPerMilestone -10% | 정체 5.35 ❌ | 통과 |
| SlingerMarkPerMilestone +10% | 첫 이주 48.1 ❌ | 통과 |
| BossTimeLimit -10% | 첫 이주 48.1 ❌ | 통과 |
| BossTimeLimit +10% | 첫 이주 60.2 · 정체 5.16 ❌ | 첫 이주 45.1 ❌(상한 45.0) |

- 결론: 앞서 "가장 여유 없는 게이트"로 본 것 대부분이 시드 5개 잡음이었음. 남은 건 BossTimeLimit+10%의 첫 이주(0.1분 초과) 하나. 수치 변경 없음.

### R1 화면 폭과 밸런스 분리 (2026-12-17)
- 확인: Core 규칙 파일엔 화면 기하가 없음. 시간은 GameRunner의 고정 0.05초 스텝(실시간 누적, 프레임당 최대 400스텝)으로만 흐르고, 행군은 `TransitionTimer`(초)뿐.
- 고정한 테스트 3개(79개): `Rules_IndependentOfFrameRate_ForTheSameSeed`(같은 시드 30분을 프레임 0.05/0.5/2/7.5초로 돌려 최고 스테이지·처치·골드 동일 — 넓은 화면·전체화면 양보 2fps·백그라운드 스로틀 대비), `Rules_HaveNoScreenGeometry`(규칙 파일에 Screen/Width/Height/Pixel/Zoom/Camera 식별자 금지, 주석 제외), `March_IsTimedNotDrawn`.
- B용 `Game.Marching`·`Game.MarchProgress`(0→1) 추가. 폭 1280/3440은 Core가 폭을 아예 모르므로 "폭 인자 두 개로 같은 결과" 대신 위 두 테스트로 같은 보장을 함. 로직 무변경(리포트 생성 시각 외 동일).

### R2 보이는 진행 데이터 (2026-12-17)
- 새 도구 `village <persona> N`: 마을 건물 레벨 중앙값(시드 6개).

| 레벨(대장간) | 0.5h | 1h | 2h | 4h | 8h | 16h | 40h | 100h |
|---|---|---|---|---|---|---|---|---|
| 캐주얼 | 2 | 4 | 5 | 12 | 16 | 19 | 22 | 26 |
| 방치 | 1 | 1 | 4 | 7 | 14 | 18 | 22 | 26 |
| 적극 | 2 | 4 | 9 | 14 | 17 | 20 | 23 | 27 |

  (건물 4종 비슷, 곡물창고만 1~2 낮음. 이주해도 유지.)
- 그림 단계 기준 `Balance.CampStageLevels = {1, 5, 15}`: 짓자마자 단계 0, 첫날 두 번 커짐(캐주얼 ~2h·~8h, 방치 2~4h·~8h, 적극 2h·6h). 이후는 레벨만 오르니 더 단계를 늘리려면 40h(22)·100h(26) 근처가 후보.
- `Goals.BuildingStage`, `Goals.CampStages`, `Goals.Flags`(깃발: 지역당 10개, 이번 런에 도달한 곳까지 꽂힘, 실패로 밀려나도 유지, 이 지역 보스를 넘었으면 전부). 테스트 `VisibleProgress_CampStages_AndZoneFlags`(80개). 로직 무변경. B·C에 요청.
