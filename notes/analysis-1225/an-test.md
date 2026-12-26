# an-test — 테스트 담당 보고 (2026-12-25)

브랜치 `review/tests-1225`, **PR #188** (테스트만). 기준 main `15a952f`(#186 칸 리팩터 포함)에 rebase함.
테스트 140 → **191개**(새 51개) 전부 통과. main에서 실패하는 테스트 20개(버그 11건)는 PR에 넣지 않고 `reports/failing_tests/Test_*.cs` 12개 파일로 둠.
Core는 고치지 않았다. Unity 실기는 없다 — 아래는 모두 `sim`(.NET 8)에서 돌린 결과다.

## 1. 찾은 버그 (모두 main `15a952f`에서 실패하는 테스트로 확인)

감사 담당의 `an-core.md`(CORE-xx)와 겹치는 것은 옆에 적었다. 겹치는 것은 "읽어서 찾은 것을 실행으로도 확인"한 셈이고, 겹치지 않는 것(TEST-04·07·09)은 실행에서만 나왔다.

| ID | 심각도 | 한 줄 | 겹침 |
|---|---|---|---|
| TEST-01 | 중 | 가시(전설) + 돌 반사를 같은 영웅이 가지면 적이 두 번 죽는다(골드·킬·드랍 2배, 스테이지 조기 종료) | CORE-02 |
| TEST-02 | 중 | 장비 탭에서 점수 낮은 장비를 손으로 끼면 곧바로 되돌아간다 | CORE-03 |
| TEST-03 | 낮음~중 | 가보 표시한 장비가 자동 장착에 밀려 분해된다 | CORE-03과 인접 |
| TEST-04 | 낮음 | 요리사를 방출해도 싸우는 최대 체력이 그대로 | 새로 |
| TEST-05 | 낮음 | 황금 손님이 전멸·이주로 사라지면 잡힘/달아남 이벤트가 없다 | CORE-13 |
| TEST-06 | 낮음 | 손상 세이브의 하위 객체 7곳이 Sanitize를 안 거침(1곳은 게임 생성자에서 예외) | CORE-10 |
| TEST-07 | 아주 낮음 | 실행 중 세이브와 불러온 뒤 세이브의 글자가 다름(bestLv, failStreak) | 새로 |
| TEST-08 | 낮음(보임) | 숫자 표기가 천 단위 바로 아래에서 네 자리("1000K", "100.0K", "10.00K"), "-0" | CORE-08 |
| TEST-09 | 낮음 | `Duration`/`Clock`에 NaN·∞가 오면 "-8s" | 새로 |
| TEST-10 | 낮음 | 이주 뒤 이미 열린 영웅에 "합류 가능" 알림이 또 나옴 | CORE-14 |
| TEST-11 | 낮음 | 깊이 20,000 중첩 글을 가져오기에 붙이면 스택 오버플로로 프로세스 종료 | CORE-09 |

### TEST-01 (중) 적이 두 번 죽는다 — `failing_tests/Test_Thorns_StoneReflect_DoubleKill.cs`
- 재현(직접): 지킴이에게 갑옷 하나(전설 Thorns + 키워드 StoneSpikes), 체력 1짜리 적이 한 대 침 → `EnemyKilled` 2번, `TotalKills` +2, `KillsThisStage` 2 > 스폰 1.
- 재현(무작위 퍼즈, 손 안 댐): `FuzzRun.Start(seed 2, start 2(베테랑), grants)` 걸음 285, 스테이지 96에서 "스폰 2에 킬 3". 상자 장비만으로 이 조합이 실제로 생긴다는 뜻.
- 원인: `Core/Game.Simulation.cs` TickEnemies — `KwHeroHurt` 안의 돌 반사가 적을 죽여 `OnEnemyKilled`를 부른 뒤, 같은 반복의 Thorns 분기(572줄 `if (SlotHasLegendary(target.Slot, LegendaryEffect.Thorns))`)가 `e.Hp -= …; if (!e.Alive) OnEnemyKilled(e, target);`로 이미 죽은 e를 다시 죽인다. 보스면 `BossKilled`·상자 열쇠·`S.BossKills`도 두 번.
- 고칠 명세: Thorns 분기를 `e.Alive`일 때만. 같은 자리의 독 부여·`EliteDrain`도 e가 살아 있을 때만. (CORE-02가 고치면 이 테스트와 `Test_Fuzz_StrictPromises.cs`의 kill-twice가 통과해야 함.)

### TEST-02 (중) 손 장착이 되돌아감 — `failing_tests/Test_ManualEquip_Reverted.cs`
- 재현: 지킴이가 무기 A(+200%)를 낀 상태에서 가방의 무기 B(+20%)를 `Equip(Digger, B)` → 끝나고 보면 A가 다시 끼워져 있고 B는 가방, `ItemEquipped` 2번. 영웅이 여럿일 때도 같다(두 번째 단언).
- 화면에서: 장비 탭은 점수가 낮은 장비에도 ▼ 표시로 착용 단추를 준다(`Game/Tabs.cs` Equip 단추). 누르면 아무 일도 안 일어난 것처럼 보인다.
- 원인: `Core/Game.Items.cs` EquipSlot 100줄 `if (!TryAutoEquip(old))` — 후보에 방금 입힌 칸이 포함됨(`TryAutoEquip` 62줄).
- 고칠 명세: 손 장착으로 밀려난 장비는 그 칸을 뺀 다른 칸에만 자동 장착 시도, 안 되면 가방(가득이면 분해). 조율 채팅 말로는 `review/core-fixes-1225`에서 CORE-03으로 수정 중.

### TEST-03 (낮음~중) 가보가 분해됨 — `failing_tests/Test_Heirloom_AutoSalvaged.cs`
- 재현: 지킴이의 일반 등급 무기를 `SetHeirloom` → 더 좋은 무기를 `ReceiveItem` → 자동 장착이 옛 무기를 밀어내고 분해. `S.HeirloomId`는 남는데 `g.Heirloom == null`. 퍼즈: 시드 1 시작 0 걸음 218(가보 표시 #39 → `+item` 뒤).
- 원인: `Core/Game.Items.cs` 103줄 `else Salvage(old)`와 `ReceiveItem`/`Take`의 분해 분기에 가보 예외 없음.
- 사람에게 보이나: 지금 화면에는 가보 단추가 없다(`SetHeirloom` 호출은 봇 `AutoPlayer.KeepFavorites`뿐 — `grep`으로 확인). 그래서 봇 지표(가보 가치)가 실제보다 낮게 나올 수 있고, 가보 UI가 붙으면 바로 사용자 버그가 된다.
- 고칠 명세: `it.Id == S.HeirloomId`인 장비는 분해 대신 가방으로(가득이면 가방의 최저 장비를 대신 분해), 정 안 되면 표시를 지우고 분해.

### TEST-04 (낮음) 요리사 방출 뒤 최대 체력 캐시 — `failing_tests/Test_ReleaseCook_StaleMaxHp.cs`
- 재현: 벤치 식구에게 `AssignJob(Cook)` → 지킴이 `Unit.MaxHp` 70 → 72.8. `ReleaseMember(cook)` → 규칙(`HeroMaxHp`)은 70인데 싸우는 값은 72.8 그대로(다음 `RefreshHeroStats`까지).
- 퍼즈 근거: 시드 6 × 시작 3 × 1500걸음에서 "캐시가 규칙과 달라지는 순간"은 `release+` 직후뿐이었다(다른 34개 액션은 깨끗).
- 원인: `Core/Game.Recruit.cs` 51줄 `ReleaseMember`에 `RefreshHeroStats(false)` 없음. 고칠 명세: 일하던 식구를 내보낼 때 한 줄 추가.

### TEST-05 (낮음) 황금 손님 짝 이벤트 — `failing_tests/Test_GoldenRunaway_NoOutcomeEvent.cs` (2개)
- 재현: 지역 7에 약한 파티 + `RareTimer = 0` → `RareAppeared` → 몇 초 뒤 전멸 → 손님은 사라졌는데 `RareCaught`/`RareEscaped` 0번. 이주(`Prestige`)도 같다.
- 원인: `Core/Game.Simulation.cs` 765줄(PartyWipe)·13줄(ResetCombat)의 `Enemies.Clear()`. `RareEscaped`는 `Game.Rares.cs` 52줄(시간 만료)에서만 나옴.
- 고칠 명세: Enemies를 비우기 전에 살아 있는 Rare가 있으면 `RareEscaped` 방출. 화면이 `RareOnField`를 매 프레임 읽는다면 눈에는 안 보일 수 있다(B 확인 필요 — 확인 못 함).

### TEST-06 (낮음: 손상·손댄 세이브에서만) Sanitize가 닿지 않는 곳 — `failing_tests/Test_Sanitize_UnsanitizedParts.cs` (7개)
파싱은 되므로 `SaveFiles.Load`가 "정상"으로 받아들이고 백업으로 넘어가지 않는다. 그 뒤:
- a. `board` 카드의 직업 17·태그 77 → 고용하면 그런 식구가 굴에 들어옴(#186 전에는 `Bench()`에서 IndexOutOfRange, 지금은 예외 없이 남음).
- b. `heirloomHero: 99` + 기다리는 가보 → 다음 고용/이주의 `PlaceHeirloom`(Game.Craft.cs 111줄)에서 IndexOutOfRange.
- c. `heirloomPending`의 칸 7·등급 9 → 다른 영웅 칸에 끼워지거나 `ItemGen.SalvageValue`에서 IndexOutOfRange.
- d. `chestOffer`(옛 필드)의 칸 999999 → **`new Game(state)` 생성자**(Game.Chests.cs 67줄 `Take(best)` → `TryAutoEquip`)에서 IndexOutOfRange — 이 넷 중 가장 나쁨: 게임이 아예 안 뜬다.
- e. 식구 `look: -2147483648` → `MemberLook.Parts`(48줄 `-m.Look`)가 넘쳐 음수 색 번호 → 뷰의 `MemberLook.Apply`에서 배열 밖(뷰는 실행 못 해 봄, FurOf 등이 음수인 것까지 확인).
- f. `nextItem: 1` → 새 장비가 기존 번호와 겹침(가보는 번호로 찾는다).
- g. `nursery: [1e308, …]`, `boardAt: 1e308` → 아기 쥐가 영영 안 자라고 뒤 순번도 막힘, 게시판이 안 바뀜.
- 고칠 명세(`Core/GameState.cs` Sanitize 128줄~): Board 카드에 EnsureFamily와 같은 범위 검사, `HeirloomHero`를 −1..칸 수−1로, `HeirloomPending`·`ChestOffer`에 `SanitizeItem`, `NextItemId = max(NextItemId, 최대 장비 번호+1)`, `Nursery[i] ≤ PlayTime`, `BoardRefreshAt ≤ PlayTime + BoardRefreshSeconds`; `MemberLook.Parts`는 부호 없는 나머지로.
- 참고: 최상위 필드 70여 개를 틀린 타입 11종으로 바꾼 것과, 중첩 숫자 전부를 극단값 11종으로 바꾼 것은 **통과**했다(PR의 테스트). 위 7곳은 그 그물에 안 걸리는 특정 값들이다.

### TEST-07 (아주 낮음) 세이브 글자 동일성 — `failing_tests/Test_Save_ByteIdentical.cs`
- 재현: 무작위 퍼즈 시드 3 × 시작 3 × 900걸음에서 "저장한 글자 ≠ 불러와 다시 저장한 글자"인 필드는 둘뿐: `bestLv`(새 게임 `[0,0,0,0]` → `[1,0,0,0]`, 시드 1 시작 0 걸음 1), `failStreak`(47 → 30, 시드 3 시작 2 걸음 465).
- 기능 영향 없음. 한 번 불러온 뒤로는 안정(PR의 테스트는 그 약속을 잰다). 세이브 `cmp`로 회귀를 볼 때만 걸린다.
- 고칠 곳: `Core/Game.cs` 생성자(지킴이 1레벨이면 `BestHeroLevels[0]`도 1), `Game.Simulation.cs` 728줄 `StartFarming`(FailStreak 상한 30).

### TEST-08 (낮음, 눈에 보임) 숫자 표기 — `failing_tests/Test_NumberFormat_RoundingEdges.cs` (2개)
- 재현: `Short(999500)` = "1000K"(기대 "1.00M"), `Short(99950)` = "100.0K", `Short(9996)` = "10.00K"; 모든 단위에서 같다("1000aa", "1000dq"). `Short(-0.04)` = "-0".
- 훑기 테스트(1~1e300, 0.37 자릿수 간격 811개)에서도 우연히 걸렸다: 9.999999999999837e36 → "10.00ah". PR의 훑기는 그 좁은 구간을 건너뛴다(주석에 TEST-08).
- 원인: `Core/NumberFormat.cs` 43줄 — 올림 판정이 `scaled >= 999.995` 하나인데 형식은 "0.00"/"0.0"/"0" 셋. 고칠 명세: 유효숫자 3자리로 반올림한 뒤 1000 이상이면 단위를 올리고 형식 선택; 0으로 반올림되는 음수는 부호 제거.

### TEST-09 (낮음) `Duration`/`Clock`의 이상 입력 — `failing_tests/Test_NumberFormat_DurationOddInput.cs`
- 재현: `Duration(NaN)` = "-8s"(x64에서 `(long)NaN` = long.MinValue). ∞·1e300도 같다.
- 지금 화면 호출은 대부분 유한값. 닿는 길: TEST-06 g(`boardAt` 1e308 → 게시판 "다음 손님" 표시), `playTime` 1e300(유한이라 Sanitize 통과 → 기록 탭). 고칠 곳: `Core/NumberFormat.cs` 56·62줄 — NaN은 0, 상한으로 자른 뒤 변환.

### TEST-10 (낮음) 영웅 해금 알림 반복 — `failing_tests/Test_HeroUnlocked_ReAnnounced.cs`
- 재현: 이주 7회 상태(모든 영웅이 1스테이지부터 고용 가능), 자동 훈련 끔, 지킴이만으로 지역 3까지 → `HeroUnlocked` 2번(투석꾼·약초사).
- 원인: `Core/Game.Simulation.cs` 698줄 — 해금 지역 도착 + 미고용만 본다. 고칠 명세: "이번 도착 전에는 잠겨 있었다" 조건 추가. 자동 훈련을 켠 사람에게는 보통 안 보인다.

### TEST-11 (낮음) 깊은 중첩 → 스택 오버플로 — `failing_tests/Test_Save_DeepNesting_StackOverflow.cs`
- 측정: 1 MB 스택 스레드에서 `FromShareString`에 `{"x":[[[…]]]}` — 깊이 10,000 통과, **20,000에서 "Stack overflow."로 프로세스 종료**(.NET 8). Unity/Mono는 프레임 크기가 달라 한계가 다를 것(미확인).
- 이 테스트는 실패 = 프로세스 종료라 `RATRPG_TEST_CRASHY=1`일 때만 돈다. 원인: `Core/SaveCodec.cs` 343·384줄의 재귀. 고칠 명세: 깊이 카운터(64 넘으면 FormatException).

### 세 버그를 밖에서 본 퍼즈 — `failing_tests/Test_Fuzz_StrictPromises.cs`
`Kit.StrictErrors`(가보가 가리키는 장비가 있음 / 킬 ≤ 스폰 / 싸우는 최대 체력·공격 간격 = 규칙)를 걸음마다 본다. main에서 3종(TEST-01·03·04). 셋을 고치면 통과하고, 그때 이 검사들을 `Kit.Check`로 옮기면 PR의 퍼즈가 계속 지킨다.

## 2. 깨끗했던 것 (실행으로 확인, 버그 없음)
- **무작위 행동 퍼즈**: 시드 6 × 시작 3(새 게임 / 300레벨 파티 / 이주 7회 베테랑) × (플레이어 액션만 900걸음 + 지급 포함 1500걸음) — 돈·체력·레벨 NaN/∞/음수 0건, 파티 칸·식구·캠프 일·장비 칸·가방·시너지 태그 캐시 어긋남 0건, 예외 0건. 지급 포함 퍼즈는 중간 저장→불러오기 100회 이상, 이주 5회 이상을 실제로 지났다(테스트가 단언).
- **세이브 손상**: 어디서 잘라도 거부(공유 문자열도), 비트 뒤집기 1200회(받아들인 것은 모두 플레이 가능), 빈/NUL/2 MB/숫자 100만 자리 입력, 줄바꿈 낀 붙여넣기, 미래 버전(99 유지·모르는 필드 버림·모르는 키워드/모자/등급 잘라냄), 최상위 필드 × 틀린 타입, 중첩 숫자 × 극단값.
- **경계**: 지역 1·299·300 공식 단조·유한, 마지막 보스 체력 1e265 수준(상한 1e300 아래), 세계의 끝에서 `WorldEnd` 1번·보스 반복 처치·유물 안 늘어남, 한 번에 30일짜리 틱 뒤에도 불변식·저장 정상, 골드 1e300에서 사고·이주(도토리 1e147)·저장, 레벨 1,000,000에서 능력치 유한, 가득 찬 굴(게시판 거부·상자 쥐 없음·자란 아기 쥐는 도토리·첫 손님은 그냥 감), 가득 찬 가방, 전멸 1번·부활, 이주 문턱 정확, 재능·건물 상한.
- **오프라인 비용**(임시 측정): 30일 요청 → 곡창 0(상한 4 h, 57,600틱) CPU 0.2~0.3 s, 곡창 20(24 h, 345,600틱) CPU 0.3~0.4 s. 0.25 s 걸음과 0.05 s 걸음의 한 시간 결과 차이는 20스테이지 이내(단언 통과).
- **이벤트 계약**: 25분 세션에서 새 스테이지·지역·종·업적·모자·고용·각성·스킬 해금 모두 한 번씩 순서대로, `EnemyKilled` 수 = 총 킬, 수레 90분/아기 쥐 5.5시간 동안 "나타남 → (눌림|놓침)" 짝이 한 번도 안 어긋남, 엔딩·왕관 1번(불러온 뒤 재방송 없음), 이주 1~10회의 해금 알림 제때 1번, 71개 이벤트 종류 모두 방출 자리 있음.
- **문구**: 816개 키 한·영 자리표시자 일치, 전부 두 언어로 포맷됨, 코드의 `Loc.Get/F("…")` 380곳 키 전부 존재, 열거형에서 만드는 키(키워드·태그·기질·전리품·적·바이옴·등급…) 전부 존재.

## 3. 버그는 아니지만 적어 둘 것
- **불러온 게임 ≠ 저장한 게임의 이어짐**: 적·수레/아기 쥐/황금 손님 타이머·열광은 저장되지 않아(설계) 불러오면 전투가 새로 시작된다(CORE-06과 같은 얘기). 테스트는 "같은 세이브를 두 번 불러 돌리면 같다"만 잰다.
- **`{}`도 정상 세이브로 읽힌다**(새 게임 상태). `SaveFiles.Load`가 내용이 날아간 `{}` 파일을 받아들이면 새 게임으로 시작해 다음 자동 저장이 덮어쓴다(백업 3개는 남음). 최소 필드("v") 검사를 두면 백업으로 넘어간다.
- 손댄 세이브: `ach`에 같은 id를 2만 번 넣으면 업적 수만큼 골드 배율이 오른다(중복·모르는 id 안 거름). `members`는 500까지 읽는다(굴 상한 24). 치트 영역이라 우선순위 낮음.
- 한 번에 큰 `Tick(dt)`: 영웅은 틱당 한 번만 치고 적의 쿨다운은 음수로 남아 그 뒤 매 틱 친다(비대칭). 게임은 고정 걸음과 `SimulateOffline`만 쓰므로 지금은 닿지 않는다(CORE-12와 같은 얘기).
- `SimulateOffline`을 시작할 때 화면에 있던 수레는 `CartMissed` 없이 사라진다(테스트로 고정: 돈 안 줌).
- `VillageAffordable`·`TraditionAvailable`·`PrestigeAvailable`은 플래그가 저장되지 않아 불러올 때마다 다시 나온다(CORE-14에 포함).
- 쓰이지 않는 것으로 보이는 문구 키 18개(스크립트 어디에도 글자 그대로나 `"접두_" +`로 안 나옴, 하나하나 확인은 안 함): auto_locked, auto_migrate_unlocked, buy_max, buy_x1, buy_x10, empty_slot, epic_drop, equip_on, equipped_toast, key, mini_expand, offline_newbest, set_uiscale, settings_strip_length, settings_strip_reset, size_large, tip_start, title.

## 4. 빈틈 지도 (이 작업 전 → 뒤)
| 영역 | 전(136개) | 뒤 |
|---|---|---|
| 전투·스테이지 | 개별 규칙 테스트 많음, 무작위 조합 없음 | 퍼즈 불변식 + 전멸/1스테이지/세계의 끝 경계 |
| 영웅 레벨·비용 | 기본 | 골드 1e300, 레벨 1e6, 비용 넘침 |
| 장비·가방 | 자동 장착·등급 분포 | 가방 상한, 손 장착(→ TEST-02), 아이템 중복·칸 불변식 |
| 키워드·시너지 | 풍부 | 태그 캐시 = 실제 착용(퍼즈), 혼자일 때 동료 키워드 |
| 상자 | 열쇠·내용 | 이벤트 1개씩, 가득 찬 굴·가방에서 |
| 맞춤·다시 굴리기·가보 | 기본 동작 | 정확한 비용 경계, 옵션 6종 다 찬 장비, 가보 분해(→ TEST-03) |
| 식구·게시판·아기 쥐 | 기본 동작 | 거부 조건 전부, 가득 찬 굴의 모든 입구, 이벤트 짝 |
| 캠프 일·합치기·줄 | 기본 | 일꾼 합치기, 방출(→ TEST-04), 변화 없을 때 이벤트 없음 |
| 이주·재능·전통·마을 | 기본 | 문턱 정확값, 지름길 3000×11 전수, 상한까지 구매, 알림 1번씩 |
| 수레·황금 손님 | 기본 | 90분 짝 검사, 전멸·이주 때 짝(→ TEST-05) |
| 오프라인 | 상한·보고서 | 30일·음수·NaN, 걸음 크기 비교, CPU 시간, 전투 이벤트 없음 |
| 세이브 | 왕복 1개 + 숫자 변이 퍼즈 1개 | 임의 시점 왕복, 잘림·비트·타입·극단값·미래 버전·붙여넣기, 하위 객체(→ TEST-06) |
| 목표·업적·모자 | 기본 | 한 번씩·불러온 뒤 재방송 없음 |
| NumberFormat | 9개 값 | 사다리 전체, 부호·NaN, 1~1e300 훑기, Duration/Clock/Pct |
| Loc | 두 언어 존재·콘텐츠 포함 | 자리표시자 일치, 코드가 쓰는 키, 열거형 키 |
| 이벤트 계약 | 개별 이벤트 몇 개 | 세션 전체·짝·순서·방출 자리 |
| **아직 빈 곳** | | 뷰(Unity) 쪽 이벤트 소비, `SaveFiles`(디스크 회전)와 Core를 잇는 흐름, 여러 번 이주에 걸친 긴 퍼즈(지금은 런당 수십 분), 칸 6개(#186 뒤 자유 칸)가 열린 뒤의 파티 조합 |

## 5. 추가한 테스트 (PR #188, 51개)
- `PropertyFuzzTests`(6): Fuzz_PlayerActionsOnly_KeepTheStateSound, Fuzz_WithHandOuts_ReachesDeepStates_AndStaysSound, Fuzz_IsDeterministic_ForASeed, Fuzz_EventsOfARun_AreWellFormed, Fuzz_LoadedSaves_PlayOnTheSameWayTwice, Fuzz_BotsOnly_LongRun_NoHandOuts
- `SaveRobustnessTests`(11): Save_RichState_RoundTrips_FieldByField, Save_CutAnywhere_IsRejected_NeverHalfLoaded, Save_FlippedBits_AreRejectedOrPlayable, Save_EmptyAlienOrHugeText_IsRejectedWithoutFuss, Save_ShareLine_SurvivesHowPeoplePasteIt, Save_FromANewerBuild_LoadsWhatItKnows, Save_AnyFieldOfTheWrongType_IsRejectedOrPlayable, Save_NestedFieldsWithAbsurdNumbers_ArePlayable, Save_ModestNesting_ParsesOnASmallStack, Sanitize_IsIdempotent_AndSerializeDoesNotDrift, Save_ExtremeButLegalNumbers_SurviveExactly (+ 도우미 RichGame/Exercise/With)
- `BoundaryTests`(17): Zones_FirstAndLast_FormulasAndContentHold, WorldEnd_LastStage_FarmsOnWithoutDrift, OneHugeTick_IsSafe_WhateverItsLength, Offline_CoarseAndFineSteps_AgreeOnProgress, Offline_AMonthAway_IsCapped_Quick_AndTidy, Gold_AtTheNumberCeiling_SpendsAndStaysReal, HeroLevels_AtTheSaveCeiling_StatsStayReal, FullBurrow_NobodyGetsIn_UntilThereIsRoom, FullBag_OverflowIsSalvaged_NeverLost, PartyOfOne_AndAFallenParty_KeepGoing, Stage1_Wipe_StaysOnStage1_AndRecovers, HeadStart_NeverLandsOnABoss_OrPastTheRecord, Migration_Thresholds_AreExact, Talents_BoughtToTheirCaps_StopThere, Village_Buildings_CostsAndPurse_Edges, Craft_RefitRerollHeirloom_Edges, Roster_RefusesWhatMakesNoSense
- `EventContractTests`(9): Events_AnOrdinarySession_AnnouncesEachThingOnce_InOrder, Events_Cart_EveryVisitEndsExactlyOnce, Events_Pup_EveryVisitEndsExactlyOnce_AndRescuesGrowUp, Events_Ending_AndRelics_OncePerThing, Events_Migrations_UnlocksAndHints_ComeOnce, Events_Skills_UsedThenReady_OnceEach, Events_Family_OnePerChange, Events_Offline_ReportsWithoutCombatChatter, Events_EveryType_HasAnEmitSite_InTheRules
- `FormatAndLocTests`(8): NumberFormat_Short_SuffixLadder_UpToTheLargestDouble, NumberFormat_Short_SmallNumbers_Signs_AndNotNumbers, NumberFormat_Short_StaysShort_AndTrue_AcrossTheWholeRange, NumberFormat_Duration_Clock_Pct_Edges, Loc_Placeholders_AgreeBetweenLanguages, Loc_EveryText_FormatsInBothLanguages, Loc_KeysWrittenInCode_Exist, Loc_GeneratedKeys_ForEveryEnumValue_Exist
- `TestKit.cs`: `Kit`(준비된 상태 Played/Mighty/Veteran, `Check` 불변식, `StrictErrors`), `FuzzRun`(무작위 플레이어). `sim/TestRunner.cs`: `RATRPG_TEST=<이름 일부>`로 하나만 돌리기.

파일별 개수: 6 + 11 + 17 + 9 + 8 = 51.

## 6. 실행 시간
- 전체 `test`: 한가할 때 약 30 s(기존 `Numbers_StayFinite_LongRun` 13 s 포함), 부하 90일 때 37~45 s. 새 51개 합계는 한가할 때 약 6 s.
- 가장 무거운 새 테스트: Save_AnyFieldOfTheWrongType(약 0.5 s / 부하 때 3.4 s), Fuzz_WithHandOuts(약 0.6 s / 1.8 s).

## 7. 미리보기 흔들림 시드
- 아래 "확인하지 못한 것" 참조.

## 8. 확인하지 못한 것
- **미리보기 시드 돌리기(할 일 6)**: `tools/uipreview` 빌드는 됐으나, 시드 1 실행이 `heavy` 대기 + 부하(load 100 안팎)로 10분 안에 끝나지 않았다. 이 보고서를 쓰는 시점에 결과 없음 → 새 흔들림 시드는 **보고할 것이 없다(못 돌림)**.
- PR #188의 CI 결과(약 16분)는 기다리지 않았다. 마지막 푸시 `f6457f1`.
- Unity 실기·뷰 코드(TEST-05의 화면 영향, TEST-06 e의 `MemberLook.Apply` 예외)는 실행해 보지 못했다.
- TEST-11의 한계 깊이는 .NET 8 기준이다.
- "쓰이지 않는 문구 키 18개"는 글자 검색 결과일 뿐, 하나씩 쓰임을 확인하지 않았다.

---

# 2차 (2026-12-26) — 12-25에 고친 곳의 주변, 새 계약

브랜치 `review/tests-2`, **PR #210** (테스트만, 커밋 `664f2bf`·`dbabf73`). 기준 main `0b65c1b`(단위 테스트 255개). 255 → **274개**(+19) 전부 통과, 전체 31~41초(부하 15 안팎).
main에서 실패하는 테스트 6개(새로 찾은 것 5건)는 PR에 넣지 않고 `reports/failing_tests/T2_*.cs` 5개 파일로 둠. 모두 실행으로 확인했다(읽기만 한 추정 없음).

## 2-1. 새로 찾은 것 (main `0b65c1b`에서 실패)

| ID | 심각도 | 한 줄 | 파일 |
|---|---|---|---|
| T2-01 | 낮음(잠복) | 오프라인 조각 사이에 이벤트 목록을 비우면, 조각 첫 틱의 이주가 "돌아왔어요" 보고서에서 빠진다 | `T2_Offline_SlicesClearedEvents_MissMigrations.cs` (2개) |
| T2-02 | 낮음(러너가 막고 있음) | `BeginOffline`을 끝내기 전에 또 부르면 게임이 영영 오프라인 모드 | `T2_Offline_BegunTwice_StaysOffline.cs` |
| T2-03 | 낮음(도구·테스트만) | `SimulateOffline(초, dt)`의 dt가 0·음수·NaN이면 끝나지 않는다 | `T2_Offline_ZeroStep_NeverFinishes.cs` |
| T2-04 | 아주 낮음(옛 세이브) | `everHired` 필드 이전의 첫 판 세이브는 일하는 영웅도 "처음 보는 영웅"으로 읽힌다 | `T2_OldSave_EverHired_Missing.cs` |
| T2-05 | 아주 낮음(손댄 세이브) | 가방 장비의 `pin` 표시가 걸러지지 않아, 자동 장착된 뒤 그 칸의 자동 장착이 멈춘다 | `T2_Sanitize_PinOnBagItem.cs` |

### T2-01 조각 사이에 이벤트를 비우면 이주가 보고서에서 빠진다
- 재현 1(원리): 이주 7회 베테랑(`Kit.Veteran(5)` + 10분) 세이브, 2.5시간 자리 비움. 한 번에 돌리면 이주 3회(틱 8352·19176·33440). 각 이주 틱 바로 앞에서 조각을 끊고 `Events.Clear()` → 보고서 `Migrations` 0, `Acorns` 0. 상태(세이브 글자)는 같다 — 보고서만 틀린다.
- 재현 2(러너가 하는 그대로: 1000틱 조각 + 매번 비움): `Kit.Veteran(1)` + 10분 세이브 → 불러와 0.05초 틱 35번(세션 도중) → 3시간 자리 비움 ⇒ 한 번에 3회 / 조각으로 2회.
- 얼마나 자주(임시 측정, 72런·이주 183회): **실행 직후 따라잡기 0/72** — 불러온 직후에는 장부 계산이 틱 8·16·24…에만 돌아 이주가 8의 배수 틱에만 있고, 조각 첫 틱은 1000k+1이라 겹칠 수 없다. **세션 도중 잠들었다 깬 경우 1/72** — 장부 주기(2초)의 1.75초 지점 이후에 잠들면 겹칠 수 있다. 즉 지금 숫자(조각 1000틱·걸음 0.25초·장부 2초)에서는 드물게만 터지고, 그 셋 중 하나만 바뀌어도(예: 조각 크기를 8의 배수+1이 되게, 시간 기준 조각) 흔해진다.
- 원인: `Core/Game.Simulation.cs` `StepOffline` — `_offFirstEvent`를 `Events` 색인으로 쓴다. 호출자가 목록을 비우면 색인이 새 길이보다 커서 훑기가 안 돌고, 바로 아래 `if (_offFirstEvent > Events.Count) _offFirstEvent = Events.Count;`가 그 틱의 이벤트를 본 것으로 넘긴다. `GameRunner.KeepNotable()`이 조각마다 `Game.Events.Clear()`를 한다.
- 고칠 명세: 이벤트 목록을 훑지 말고 `Prestige()` 안에서 직접 센다(`if (_off != null) { _off.Migrations++; _off.Acorns += gain; }` + 그 틱의 레벨 합계 건너뛰기 깃발). 기존 `PlatformTests.Offline_InSlices_EqualsOneGo`는 목록을 비우긴 하지만 새 게임 40분이라 자동 이주가 없어서 못 잡았다.

### T2-02 `BeginOffline` 두 번
- 재현: `BeginOffline(600)` → `StepOffline(100)` → `BeginOffline(300)` → 끝까지 → `EndOffline()` ⇒ `Offline == true`, `RecordCombatEvents == false`. 나눠 돌리는 중의 `SimulateOffline(60)`도 같다. 그 뒤로 수레·아기 쥐·황금 손님이 안 오고 전투 이벤트가 안 나온다(화면에 타격·피해 숫자 없음), 첫 번째 보고서는 사라진다.
- 지금 `GameRunner.RunOffline`은 첫 줄 `FinishOffline()`으로 막는다(코드로 확인, 실기 미확인). Core만 쓰는 곳(sim 도구, 앞으로의 호출부)은 무방비.
- 원인·고칠 명세: `BeginOffline`이 이미 오프라인인 깃발을 "이전 값"으로 저장한다 → 첫머리에서 진행 중인 것을 마저 계산하고 끝낸 뒤 시작(`if (_off != null) { StepOffline(int.MaxValue); EndOffline(); }`).

### T2-03 dt 0·음수·NaN
- 재현: `BeginOffline(60, 0)` 뒤 `StepOffline(1000)`을 몇 번 불러도 `false`, 시간은 그대로. `SimulateOffline(60, 0)`은 무한 루프(그래서 재현 테스트는 `StepOffline`만 쓴다).
- 원인: CORE-17이 `Tick(dt ≤ 0 / NaN)`을 "무시"로 바꾼 것의 옆자리 — `StepOffline`의 `_offT += step`이 0(또는 NaN)만 더한다. 고칠 명세: `BeginOffline`에서 그런 dt는 0.25로.

### T2-04 옛 세이브의 `everHired`
- 재현: `{"stage":45,…,"heroes":[30,20,10,0],"prestiges":0}`(필드 없음) → `HeroesEverHired == 0`. 첫 이주 뒤 투석꾼을 다시 고용하면 `HeroHired` V=1("처음 합류")가 또 나오고, CORE-14 수정 이후로는 해금 지역의 `HeroUnlocked`도 또 나온다.
- 고칠 곳: `Core/GameState.cs` `Sanitize` — 지금 레벨 1 이상인 칸의 직업 비트를 `HeroesEverHired`에 더하기.

### T2-05 가방 장비의 `pin`
- 재현: `"inventory":[{…,"pin":true}]` → 가방 장비가 `Pinned`. 봇 정리(`TryAutoEquip`)로 끼워지면 고정인 채라 더 좋은 드랍이 와도 그 칸은 안 바뀐다.
- 정상 플레이에서는 가방에 고정 장비가 생기지 않는다(퍼즈로 확인, `Kit.Check` 불변식으로 넣음). 고칠 곳: `Sanitize`에서 입지 않은 장비의 `Pinned = false`, 또는 `EquipSlotAuto`가 끼울 때 `it.Pinned = false`.

## 2-2. 깨끗했던 것 (실행으로 확인)
- **오프라인 나눠 돌리기**: 조각 1·7·1000·전부 — 상태(세이브 글자)와 보고서 12개 항목이 한 번에 돌린 것과 같다(이벤트 목록을 안 비울 때; 비울 때는 T2-01). 자리 비운 동안 수레·아기 쥐·황금 손님 시계는 정확히 그대로(다시 굴리지 않음), 돌아와서 남은 시간 뒤에 수레 1번. 자동 이주는 스위치 끔/미해금이면 0회.
- **손 고정 장비**: 드랍 80·상자 40·집중 태그 3번·봇 정리·전투 1분·오프라인 15분·불러오기·식구 교체·합치기·줄·캠프 일·방출·맞춤·다시 굴리기·가보 표시/해제를 거쳐도 그대로. 손으로 더 좋은 것을 끼면 풀리고 그 뒤 자동 장착이 다시 움직인다. 고정한 가보는 이주를 넘어 고정이 풀린 채 제 칸으로 1번 돌아온다. 퍼즈 8런 × 1300걸음: 고정 장비가 손 장착·이주 말고 바뀐 적 0건.
- **황금 손님**: 떠나는 여섯 길 × 5판 = 30판 모두 결과 이벤트 정확히 1번, 같은 생물 이름.
- **알림**: 불러온 뒤 새로 참이 된 이주 가능·마을·전통 알림은 1번, 다시 불러오면 조용.
- **세이브 거르기**: 비트 뒤집기 500회·모든 길이로 자르기·쓰레기 12종에서 `Inspect` 예외 0, 가져오기가 받은 것은 모두 `Ok`, `Damaged`인 것은 모두 거부; 새 버전은 버전 숫자만으로 `Newer`.
- **문구**: 영어 칸에 한글 0건, 줄바꿈 수 불일치 0건, 조사 자동 선택이 남는 문구 0건, `Loc.F` 호출 173곳 인자 수 전부 일치(모자람 0, 남음 0). 한·영이 글자까지 같은 문구는 9개(기호·"Lv.{0}" 류).
- **숫자 표기**(CORE-08 주변): 21개 단위 × 자리올림 4곳 × 주변 35점 = 2,940점 모두 유효숫자 3자리·오차 0.51% 이내·역전 없음; 1~1e300을 0.0137 자릿수 간격(약 2만 점)으로 훑어도 큰 수가 작게 읽힌 적 없음; "-0" 없음.
- **퍼즈 불변식 추가분**: 정산된 적이 필드에 남은 적 0건, 게임이 쓴 세이브가 `Ok`가 아닌 적 0건, 저장 글자 ≠ 다시 저장 글자 0건(전 퍼즈 공통 — 이제 재불러오기 액션마다 본다).

- **이벤트 장부**(2-2 묶음): 거절된 행동 13가지는 이벤트 0개; 건물·재능·레벨·맞춤·다시 굴리기·손 분해는 한 건에 하나씩 정확한 값으로; 드랍은 언제나 `ItemDropped` 1개(착용이면 그 앞에 `ItemEquipped`, 분해면 그 뒤에 `ItemSalvaged` — 순서가 둘이 반대인 것은 관찰만); 죽지 않는 지킴이로 지역 3 보스를 세 번 실패시키면 매번 격노 1·실패 1, 두 번째(더 강해짐)에만 `WallCloser` 1번, 이기면 `BossKilled` 1번(V=1)·벽 기억 초기화; 지역 5 보스의 기질 첫 만남은 V=1 한 번, 그 뒤 도전·불러오기에서는 V=0, 이주 뒤에도 만난 기록 유지.
- **조건식·표로 고르는 문구 키**: 해당 호출 10곳 이상 + 표 2개(`TabKeys`, `tips`)의 키 모두 존재. 정적으로 못 본 곳 6군데(키가 메서드 인자로 넘어오는 `Tabs.cs:461·564·791·841`, `BattleView.Quips.cs:67·92`, `Dock.cs:72`)는 그대로 남음.
- **퍼즈가 오프라인을 조각으로**: 전 퍼즈에서 조각 크기 1~399 무작위 + 목록 비우기 섞어도 불변식·세이브 글자 동일성 위반 0건.

## 2-3. 미리보기 시드 훑기 (조율 채팅이 돌린 `reports/seed_sweep.log`)
- main `0b65c1b`, 미리보기 실행만(렌더 없음), 시드 16개: 1, 77, 8041, 8249, 8754, 8765, 16262, 16451, 24568, 24576, 24586, 24590, 639337619327160944, 31337, 424242, 90001 — **전부 rc=0, 샷 135장씩, 예외·검사 실패 줄 없음**. 어제 흔들리던 시드들(8754, 24568, 24576, 24586, 24590, 6393…)도 통과. 고칠 것 없음.
- 한계: 렌더(`render.py --strict`의 겹침·넘침·대비 검사)는 돌리지 않았다 — 실행 단계 예외만 본 것.

## 2-4. 적어 둘 것
- 불러올 때마다 싸움 난수가 한 칸 밀린다: 생성자가 수레 시계를 주사위로 굴린 뒤 저장값으로 덮어쓴다("주사위 순서 유지"). 그래서 "불러와서 바로 저장"한 세이브는 `rng` 한 필드가 다르다. 기능 영향 없음, 세이브 `cmp`로 회귀를 볼 때만 알아 둘 것.
- 보이던 수레·아기 쥐는 저장되지 않는다(다음 간격 시계만 저장) — 떠 있는 채로 끄면 다시 켰을 때 없다. 설계로 보임.
- `Inspect`는 `stage`·`gold`·`heroes` 셋만 본다. 셋이 멀쩡하고 다른 곳이 틀린 타입이면 `Ok`라 답하고 `Deserialize`가 던진다(가져오기는 null — 테스트로 확인; 파일 불러오기는 `SaveFiles.Load`가 예외를 잡아 다음 백업으로 넘기는 것을 코드로만 확인).

## 2-5. 추가한 테스트 (PR #210, 19개)
- `OfflineSliceTests`(4): Offline_Slices_OfAnySize_LandWhereOneGoDoes_MigrationsIncluded, Offline_Slices_LifeCycle_FlagsTimeAndReport, Offline_ClocksThatNeedAClick_StandStillWhileAway_AFrenzyDoesNot, AutoMigrate_WhileAway_OnlyWhenItIsOn_AndUnlocked
- `PinnedGearTests`(3): PinnedPiece_StaysThroughDropsChestsLoadsAndFamilyChanges, PinnedHeirloom_CrossesAMigration_AndComesBackFreeToBeOutgrown, Fuzz_PinnedGear_ChangesOnlyByThePlayersHandOrAMigration
- `EventSlotAndRareTests`(4): Events_AboutAHero_NameTheirSlot_AllOthersNameNone, GoldenRunaway_OneOutcome_HoweverItLeavesTheField, Notices_ComeOnce_WhenTheyBecomeTrue_AlsoAfterALoad, SaveGuard_AgreesWithTheLoader_OnEverythingThrownAtIt
- `FormatAndLocTests`(+4): NumberFormat_Short_AtEveryRoundStep_ThreeDigits_AndNeverBackwards, Loc_EnglishIsEnglish_KoreanIsKorean_LineBreaksAgree, Loc_KoreanParticles_AreResolved_ForEveryTextThatHasOne, Loc_F_CallSites_PassWhatTheTextTakes (+ 1차의 훑기 테스트에서 CORE-08 구간 건너뛰기를 뺌)
- `EventLedgerTests`(3): Events_PurchasesAndCraft_OnePerDeed_NoneWhenRefused, Events_BossAttempt_OneRageOneFailure_CloserOnlyWhenItWasCloser, Events_Temperament_IsIntroducedOnce_ThenJustAppears
- `FormatAndLocTests`(+1 더, 합 +5): Loc_KeysChosenByAConditionOrFromATable_Exist
- `TestKit.cs`: `Kit.Check`에 불변식 4개(정산된 적, 가방의 고정 표시, 대기 가보의 고정 표시, 오프라인 모드로 남지 않음), 재불러오기 액션에 `Inspect == Ok`와 글자 동일성, 오프라인 액션의 절반은 조각으로(조각 사이에 이벤트 목록을 비우기도).
- 파일별 개수: 4 + 3 + 4 + 3 + 5 = 19.

## 2-6. 확인하지 못한 것 (2차)
- PR #210의 CI 결과는 기다리지 않았다.
- T2-01·02의 화면 쪽 영향(보고서 창 숫자, 오프라인 모드로 남았을 때의 화면)은 Unity 실기가 없어 Core 값으로만 확인.
- 통합 브랜치(`review/integration-1226`)의 새 기능(#194·#196·#198)은 범위 밖이라 보지 않았다 — 머지되면 `Kit.Check`의 불변식(가방·식구·세이브 글자 동일성)에 걸리는지 퍼즈가 알려 줄 것이다.
