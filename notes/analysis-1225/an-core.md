# Core 규칙·세이브 심층 감사 (an-core)

- 대상: `RatRpg/Assets/Scripts/Core/**`(Loc·PixelArt 제외), `sim/**`. 기준 커밋 `92a55fb`(origin/main), worktree `/home/claude/wt/an-core`.
- 방법: 임시 도구 `sim/Tests/AuditScratch.cs`(`dotnet bin/Release/net8.0/RatRpg.Sim.dll audit <이름>`, 커밋 안 함)로 재현. 기준 단위 테스트 136개 통과 확인.
- 표기: **확인됨** = 직접 돌려 재현, **추정** = 코드만 읽음. Unity(Mono) 실기는 재지 못했다 — 시간 수치는 모두 .NET 8 기준이다.
- 재현용 실패 테스트: `/home/claude/reports/failing_tests/Core_<ID>.cs` 14개 파일·테스트 26개. `sim/Tests/`에 복사해 돌린 결과(15:58): **기존 136개 통과, 새 26개 전부 실패** — 고치면 통과하도록 명세와 맞춰 썼다. CORE-11은 새 API가 있어야 컴파일되므로 파일이 없다(명세의 테스트 이름만).

## 한눈에

| ID | 심각도 | 상태 | 한 줄 |
|---|---|---|---|
| CORE-01 | P1 | 확인됨 | 불러온 직후 2초 안에 자동 이주가 무조건 발동(얻을 도토리 4, 보유 5000이어도) |
| CORE-02 | P1 | 확인됨 | 가시(전설) + 돌 반사를 같이 가지면 적 하나가 두 번 죽은 것으로 계산(골드·처치·보스 보상 2배) |
| CORE-03 | P1 | 확인됨 | 장비 탭에서 점수 낮은 장비를 손으로 끼면 즉시 원래 장비로 되돌아감(등급 낮으면 낀 장비는 분해됨) |
| CORE-04 | P2 | 확인됨 | 전설 능력 도감이 드랍으로 낀 것만 기록 — 상자·손 장착·가보 전설은 빠짐(업적·후광 모자 막힘) |
| CORE-05 | P2 | 확인됨 | 자동 장착이 시너지 단계를 깨뜨림. 봇 4시간 시점 키워드 장비 0~1개/12칸, 평균 단계 0.55 |
| CORE-06 | P2 | 확인됨 | 아기 쥐·황금 손님·수레 타이머가 저장되지 않아 실행할 때마다 짧게 다시 굴림(재실행 반복 = 아기 쥐 2.3배) |
| CORE-07 | P2 | 확인됨 | 세계의 끝 보스를 잡을 때마다 "처음 잡음"으로 계산 — 30분에 1416번, 상자 193개 |
| CORE-08 | P2 | 확인됨 | 숫자 표기 반올림 넘침: `1000K`, `10.00K`, `100.0K`(무작위 200만 개 중 411개) |
| CORE-09 | P2 | 확인됨 | 세이브 문자열에 `[`가 10만 겹이면 스택 오버플로로 프로세스가 죽음(try/catch로 못 막음) |
| CORE-10 | P2 | 확인됨 | Sanitize가 안 보는 칸 6곳 — 불러오기·고용·이주 때 예외, 무한대 수치, 오프라인 1억 틱 |
| CORE-11 | P2 | 확인됨(수치) | 오프라인 따라잡기가 한 프레임 안에서 끝까지 돈다(15시간 = 0.4초, 72시간 = 1.8초, .NET 8) |
| CORE-12 | P3 | 확인됨 | 영웅 공격이 틱당 1번으로 잘려 틱이 클수록 느림(0.25초 틱 -14.5%). 밸런스 리포트(0.2초)와 실기(0.05초)가 다른 게임 |
| CORE-13 | P3 | 확인됨 | 황금 손님이 전멸·보스 실패로 사라질 때 이벤트가 안 나옴(24번 중 14번) |
| CORE-14 | P3 | 확인됨 | 알림 반복: 매 런 "영웅 합류 가능" 3번, 불러올 때마다 이주 가능·전통·마을 알림 |
| CORE-15 | P3 | 확인됨 | 가보·맞춤·다시 굴리기는 화면·문구가 없는데 봇은 쓴다(쓰는 쪽이 오히려 조금 느림) |
| CORE-16 | P3 | 확인됨 | 문서·주석과 다른 수치(세제곱근 → 실제 제곱근, 도토리 골드 보너스 0 등) |
| CORE-17 | P3 | 확인됨 | `SimulateOffline(음수/NaN)`, `Tick(NaN)`을 막지 않음(PlayTime이 NaN으로 굳음) |
| CORE-18 | P3 | 추정 | 문화권 의존 문자열 비교·숫자 변환(`StartsWith("elite:")`, `ToString()`) |
| CORE-19 | P3 | 추정 | 가보를 새로 지정하면 아직 못 돌려준 옛 가보가 사라짐 / 전멸 판정 한 틱 늦을 수 있음(재현 안 됨) |

심각도별: P0 0 · P1 3 · P2 8 · P3 8 (총 19).

---

## P0 "1분 멈춤"과 Core — 결론: Core 계산은 원인이 아니다 (확인됨, .NET 8)

지역 39·영웅 Lv 882/842/800/766·골드 4.25ae·이주 6회 상태(봇을 2.49시간 돌려 만든 세이브, 스크린샷 상태와 같은 구간)에서 잰 값:

| 경로 | 결과 |
|---|---|
| 온라인 1시간(0.05초 틱 72,000번, 전투 이벤트 켬) | 합계 64ms, 틱당 0.90µs, 가장 느린 틱 4.0ms, 1ms 넘은 틱 3개, 할당 2.4MB/시간 |
| 10초 밀린 프레임 따라잡기(200스텝) | 0.041ms, 이벤트 51개 |
| 따라잡기 상한 400스텝 | 0.099ms, 이벤트 160개 |
| `SimulateOffline` 1분 / 1시간 / 4시간 | 1ms / 27ms / 97ms |
| `SimulateOffline` 24시간 / 72시간(곡물창고를 올려 상한을 늘림) | 676ms / 1809ms (틱당 1.7~2.0µs, 할당 52MB / 157MB, 남는 이벤트 33,144 / 96,158개) |
| 이 세이브의 실제 상한(곡물창고 11) | 15시간 = 약 0.4초 |
| 이주 직후 5초(자동 훈련 몰아 사기) | 가장 느린 틱 0.5ms, 그 한 틱에 이벤트 1,258개 |
| `SpendGold` 2000레벨 한 번에 | 1.2ms, 이벤트 2,080개 |
| 저장 / 불러오기 | 0.8ms / 0.85ms (5,593자) |

- 상한 없는 `while`은 없다. `OnBossKilledForChest`·`OnRareCaught`의 `while`은 열쇠 수(Sanitize로 88 이하), `TickNursery`는 4, `SpendGold`는 2000, 소환은 2, `Equip`의 연쇄는 점수 합이 매번 늘어 끝난다.
- Mono가 10배 느리다고 쳐도 정상 세이브에서 Core가 1분을 쓰는 경로는 없다. 가장 큰 것은 절전 복귀 때의 오프라인 따라잡기(CORE-11)로, 15시간 상한이면 Mono 추정 수 초다.
- **이벤트 폭주는 있다**: 위 세이브에서 이주하면 직후 한 틱에 `LevelUp` 1,258개(지름길로 떨어진 자리에서 보급 골드로 레벨을 한 번에 삼 — 이 세이브는 362/324/280/246까지). 스크린샷의 Lv 760~875도 같은 식으로 1~2초에 사는 양이다(`SpendGold`는 초당 2000레벨 상한). 화면 쪽 처리기를 읽어 보니 `LevelUpFx`는 영웅당 1초 1번, 날아가는 것 24개·뜨는 글자 40개 상한이 있어 이것만으로 멈출 것 같지는 않다(추정 — 화면은 이 감사 범위 밖, 실기 미확인).
- 관련해서 남는 것: ① 손상·편집 세이브의 곡물창고 10000 → 오프라인 1억 4천만 틱(약 4~5분, CORE-10) ② 절전 복귀 = `GameRunner.Update`의 `dt > 10` → `RunOffline(dt)`가 한 프레임에서 끝까지 돎(CORE-11) ③ 불러온 직후 자동 이주(CORE-01)로 오프라인 1분만 돌려도 이주가 1번 끼어듦.
- 다시 멈추면 `[hitch]` 줄의 `sim … ms in N steps`가 작게 나올 것이다 = Core 밖(그리기·창·OS)이라는 증거.

---

## CORE-01 · P1 · 확인됨 — 불러온 직후 자동 이주가 무조건 발동

- 파일: `Core/Game.cs:156`(`_lastProgressTime`, 생성자 160~176에서 초기화 안 함), `Core/Game.Actions.cs:129`(`SecondsSinceProgress = S.PlayTime - _lastProgressTime`), `Core/Game.Simulation.cs:197`, `Core/AutoPlayer.cs:96-107`.
- 증상: `_lastProgressTime`은 저장되지 않고 0에서 시작한다. 불러온 직후 `SecondsSinceProgress` = 총 플레이 시간(예: 72,000초) → `ShouldPrestige`의 "30분 넘게 막힘" 규칙(`secondsSinceProgress > 1800 → true`)이 얻을 도토리 1개만 있어도 참 → 첫 2초 뒤 `Prestige()`. 자동 이주는 이주 5회부터 기본 켜짐이라 엔딩 전후 플레이어 대부분이 해당. 게임을 켤 때마다, 세이브를 가져올 때마다, 오프라인 따라잡기 첫 2초에 진행 중인 런이 날아간다.
- 재현(`audit automig`): 이주 6회·자동 이주 켬·보유 도토리 5000·얻을 도토리 4·플레이 20시간 상태를 저장→불러오기.
  ```
  before: prestiges 6 pending 4 held 5000 SecondsSinceProgress 72000 ShouldPrestige True
  after 5 s of play: prestiges 7 stage 1 levels 3/0/0/0
  offline 120 s after load: migrations 1 prestiges 7
  control (_lastProgressTime = PlayTime): prestiges 6
  ```
  옛 v1 세이브(자동 이주 켬)도 같다: 5초 뒤 이주 7 → 8.
- 고칠 명세: `Game` 생성자(`Game.cs`, `RefreshHeroStats(true);` 다음 줄)에 `_lastProgressTime = S.PlayTime;` 한 줄. "불러온 순간 = 방금 진행함"으로 본다(막힘 시간은 이번 실행에서 다시 센다). 저장 칸을 늘릴 필요는 없다. `AcornRatePeak`는 지금처럼 0에서 다시 쌓여도 된다(런 120초 뒤부터 쌓이고, 최고치 대비 85% 규칙은 최고치가 현재값이라 바로 걸리지 않음).
- 테스트: `AutoMigrate_DoesNotFireRightAfterLoad` — 위 상태를 `Serialize`→`Deserialize`→`new Game`, `Tick(0.05)` 100번 뒤 `A.Eq(6, g.S.Prestiges)`. 같은 상태로 `SimulateOffline(120)` 뒤 `A.Eq(0, report.Migrations)`.
- 밸런스 영향: 없음(sim은 `Game.NewGame`으로 시작해 불러오기를 거치지 않음 — 그래서 리포트에 안 잡혔다). 화면에 보이는 변화: 켤 때마다 이주되던 것이 사라짐.

## CORE-02 · P1 · 확인됨 — 적 하나가 두 번 죽는다 (가시 전설 + 돌 반사)

- 파일: `Core/Game.Simulation.cs:562`(`KwHeroHurt` 호출), `:573-577`(가시 전설 블록), `Core/Game.Keywords.cs:229-235`(돌 가시·거울 반사), `Core/Game.Simulation.cs:460-503`(`OnEnemyKilled`).
- 증상: 적이 영웅을 때릴 때 ① `KwHeroHurt` 안에서 돌 반사(키워드 `StoneSpikes` 또는 돌 시너지 3단계 `StoneMirrorPct`)가 적을 죽이고 `OnEnemyKilled`를 부른 뒤 ② 같은 타격 처리의 가시 전설 블록이 이미 죽은 적의 체력을 또 깎고 `if (!e.Alive) OnEnemyKilled(e, target)`를 다시 부른다. 한 마리에 `KillsThisStage`·`TotalKills`·도감·골드·광석·드랍 주사위가 두 번. 보스면 `BossKills`·`BossKilled` 이벤트·상자 열쇠·보스 드랍(확률 1.0 → 2개)도 두 번, 일반 스테이지는 8마리 중 4마리만 잡고 넘어간다.
- 재현(`audit doublekill`): 지킴이 Lv 60에 방어구 1개(전설 가시 + 키워드 `StoneSpikes`), 지킴이는 공격하지 않게 두고 스테이지 1.
  ```
  [thorns+spikes] 8마리 스폰, kills 16, 골드 51.5
  [spikes only]   8마리 스폰, kills 8,  골드 25.8
  [thorns only]   8마리 스폰, kills 8,  골드 25.8
  ```
- 얼마나 자주: 봇 10시간 3시드에서 가시 전설 착용 35~44%, 가시+돌 반사 동시 0~1.7%(지금은 키워드 빌드가 거의 안 생겨서 낮다 — CORE-05를 고치면 탱커 돌 빌드에서 흔해진다).
- 고칠 명세: 두 겹으로.
  1. `Unit`에 `public bool KillCounted;` 추가. `OnEnemyKilled` 맨 위: `if (e.IsBoss && EliteStandsUp(e)) return;` **다음**에 `if (e.KillCounted) return; e.KillCounted = true;`(끈질긴 보스는 일어날 때 죽음이 취소되므로 그 뒤에 표시). 어떤 경로로 두 번 불려도 한 번만 계산된다.
  2. `TickEnemies`의 가시 블록 조건을 `if (e.Alive && HasLegendary(target.Class, LegendaryEffect.Thorns))`로.
- 테스트: `Enemy_KilledByReflect_CountsOnce` — 위 구성으로 스테이지가 바뀔 때까지 틱마다 `A.True(g.S.TotalKills <= 스폰 누계)`, 끝에 `A.Eq(8.0, g.S.TotalKills)`.
- 밸런스 영향: 거의 없음(지금 발생률 0~1.7%). 화면 변화: 없음.

## CORE-03 · P1 · 확인됨 — 손으로 낀 장비가 즉시 되돌아간다

- 파일: `Core/Game.Items.cs:87-103`(`Equip`), `:61-75`(`TryAutoEquip`), 화면 `Game/Tabs.cs:296-302`(보관함 장비마다 영웅별 "▲/▼ 장착" 단추 — ▼(점수 내려감)도 누를 수 있음).
- 증상: `Equip(h, it)`은 밀려난 옛 장비를 `TryAutoEquip(old)`에 넘기는데, 이 함수는 `h` 자신도 후보로 본다. 옛 장비 점수가 더 높으면 곧바로 `h`에게 다시 끼워지고 방금 낀 장비는 밀려난다. 키워드나 전설 능력 때문에 점수 낮은 장비를 고르는 것(= 빌드를 손으로 만드는 유일한 방법)이 불가능하다. 밀려난 장비가 키워드 없고 `KeepMinRarity` 미만이면 **분해**된다.
- 재현(`audit equip`):
  ```
  scores: A 80, B 34(부싯돌 키워드)
  after Equip(Digger, B): wearing A ; inventory has B ; events ItemEquipped:2 ItemEquipped:1
  two heroes, Equip(Digger, B20): digger A100 slinger C90 inventory (비어 있음 — B20은 분해됨)
  ```
- 고칠 명세:
  1. `public void Equip(HeroClass h, Item it)`을 "사람이 고름"으로 정의하고, 자동 경로용 `private void EquipAuto(HeroClass h, Item it)`을 따로 둔다. `TryAutoEquip`·`PlaceHeirloom`은 `EquipAuto`를 부른다(지금 `Equip` 본문 그대로).
  2. 사람용 `Equip`: `S.Inventory.Remove(it)` → `old` 꺼냄 → `SetEquipped` → `ItemEquipped` 이벤트 → `old != null`이면 **`TryAutoEquip`을 부르지 않고** `S.Inventory.Add(old)`(방금 한 칸이 비었으니 항상 들어간다. `it`이 보관함에 없던 경우만 `Count < InventoryCap` 검사 후 넘치면 `Salvage`) → `RefreshHeroStats(false)`.
  3. 손으로 낀 것이 다음 자동 정리(`AutoEquipFromInventory`: 영웅 고용·주력 태그 변경)에서 다시 뒤집히지 않게 `Item`에 `public bool Pinned;`(저장 키 `"pin"`, 참일 때만 기록 — `"hl"`과 같은 방식, 버전 올릴 필요 없음). 사람용 `Equip`이 `it.Pinned = true`, 밀려난 `old.Pinned = false`. `TryAutoEquip`의 영웅 루프에서 `cur != null && cur.Pinned`면 그 영웅을 건너뛴다. 이주 때는 장비가 전부 녹으므로 따로 풀 필요 없음(가보는 `TakeHeirloomAcross`에서 `Pinned = false`).
- 테스트: `ManualEquip_OfALowerScoreItem_Sticks` — 무기 A(100) 착용·보관함 B(20, 키워드) → `Equip(Digger, B)` → `A.True(GetEquipped == B)`, `A.True(Inventory.Contains(A))`; 이어 `SetFocusTag`를 바꿔도 B 유지. `ManualEquip_NeverSalvagesTheDisplacedItem` — 영웅 둘, B20 장착 뒤 A·B·C 셋 다 착용 또는 보관함에 있음.
- 밸런스 영향: 없음(봇은 `TryAutoEquip`만 씀). 화면 변화: ▼ 단추가 실제로 동작.

## CORE-04 · P2 · 확인됨 — 전설 능력 도감이 드랍만 센다

- 파일: `Core/Game.Items.cs:33-40`(`ReceiveItem`만 `S.LegendaryPowers`에 기록), `Core/Game.Chests.cs:45-51`(`Take`), `Core/Game.Items.cs:87`(`Equip`), `Core/Game.Craft.cs:107-117`(`PlaceHeirloom`). 걸린 보상: 업적 `codex_6/12/24`(`Defs.cs`), 후광 모자(`Hats.RequiredAchievements` -3 = 4영웅 × 6능력).
- 증상: 보스 상자에서 나온 전설, 보관함에서 손으로 낀 전설, 가보로 돌아온 전설, 밀려나 다른 영웅에게 옮겨 간 전설은 도감에 안 들어간다. 12-18부터 상자가 키워드 장비의 주 공급원(행운 +1)이라 누락이 크다.
- 재현(`audit codex`):
  ```
  manual Equip of a legendary: codex count 0
  drop (ReceiveItem): codex count 1
  60 chests: 전설 착용 5개(영웅:능력 4가지), legendariesFound 5, codex count 0
  ```
- 고칠 명세: 기록을 `Equip`(CORE-03 뒤에는 `Equip`·`EquipAuto` 공통 부분)로 옮긴다. `SetEquipped` 직후 `if (it.Legendary != LegendaryEffect.None) { int bit = 1 << (int)it.Legendary; _lastEquipNewPower = (S.LegendaryPowers[(int)h] & bit) == 0; S.LegendaryPowers[(int)h] |= bit; }`. `ReceiveItem`은 `TryAutoEquip` 앞에서 `S.LegendaryCodexCount()`를 재 두었다가 뒤에 늘었으면 `newPower = true`(지금의 V=2 알림 유지). 이미 착용 중인 전설은 `Sanitize` 끝에서 한 번 훑어 비트를 채운다(옛 세이브 보정).
- 테스트: `LegendaryCodex_CountsEveryWayOfWearing` — 손 장착·`GainChest`(Balance.ChestLuck 크게)·`PlaceHeirloom` 각각 뒤 착용 중인 (영웅, 능력) 쌍 수 ≤ `S.LegendaryCodexCount()`.
- 밸런스 영향: 없음(업적 골드 +2%가 조금 일찍). 화면 변화: 도감 칸이 채워짐.

## CORE-05 · P2 · 확인됨 — 자동 장착이 시너지를 깨고, 키워드 빌드가 유지되지 않는다

- 파일: `Core/Keywords.cs:98-101`(`ScoreOf` = 10 + 2×(지역-1)), `Core/Balance.cs:122`, `Core/Items.cs:60`, `Core/Game.Items.cs:61-75`(`TryAutoEquip`), `:96-100`(밀려난 장비: 가방이 차면 키워드 장비도 분해).
- 증상: 자동 장착은 점수 합만 본다. 키워드 하나의 점수는 희귀 무기 주 옵션 2.3지역분이라, 2~3지역 뒤 평범한 드랍이 키워드 장비를 밀어낸다. 시너지 단계(2/4/6개)가 깨지는지는 보지 않는다. 손으로 되돌릴 수도 없다(CORE-03).
- 재현(`audit synergy`):
  ```
  slinger: 키워드 무기 128.0 vs 다음 지역 평범한 무기 145.0
  ember count 6->5 tier 3->2 (키워드 효과 x3.5 -> x2.5, 폭발 효과 사라짐)
  봇 4시간: seed 42 상자 16개, 착용 12칸 중 키워드 0개, 최고 태그 1개(단계 0), 가방 24/24(전부 키워드 없는 영웅급+)
           seed 43 상자 16개, 키워드 1개, 최고 태그 3(단계 1) / seed 44 상자 14개, 키워드 1개
  ```
  키워드 점수 배율 실험(`audit kwvalue`, 적극 4시드 12시간, 가보 봇 끔):
  ```
  x1 : 평균 엔딩 5.55h, 12h 최고 스테이지 822, 평균 최고 태그 단계 0.55
  x4 : 5.53h, 822, 0.96      x15: 5.50h, 824, 1.31      x60: 5.59h, 822, 1.36
  ```
  → 단계를 두 배 넘게 올려도 진행 속도는 같다. 지금 "보따리"는 속도에 영향이 없고, 플레이어 눈에는 거의 안 보이는 시스템이다.
- 고칠 명세(밸런스 결정이 필요 — A 스트림):
  1. `TryAutoEquip`에서 후보 영웅마다, 교체로 어떤 태그의 단계가 내려가면(`KeywordDef.Tier(TagCountIf(tag, h, it)) < TagTier(tag)`) 그 영웅은 건너뛴다. 모든 영웅이 건너뛰어지면 장착하지 않는다(가방/분해 규칙으로).
  2. `Equip`·`EquipAuto`에서 밀려난 키워드 장비가 들어갈 자리가 없으면, 가방에서 키워드 없는 것 중 `Score`가 가장 낮은 것을 분해하고 그 자리에 넣는다.
  3. 속도에 영향이 없다는 측정(위)은 키워드 수치 자체가 약하다는 뜻일 수 있다 — `SynergyTagMult`·각 키워드 수치는 `balance`·`tags` 도구로 따로 정할 것.
- 테스트: `AutoEquip_NeverLowersASynergyTier` — 위 구성에서 `ReceiveItem(plain)` 뒤 `A.Eq(3, g.TagTier(KeywordTag.Ember))`.
- 밸런스 영향: 있음(`balance` 28게이트 다시). 화면 변화: 시너지 줄이 유지됨.

## CORE-06 · P2 · 확인됨 — 아기 쥐·황금 손님·수레 타이머가 저장되지 않는다

- 파일: `Core/Game.cs:169-174`(생성자에서 `CartTimer`·`PupTimer`·`RareTimer`를 "첫 등장" 범위로 다시 굴림), `Core/SaveCodec.cs`(해당 칸 없음).
- 증상: 플레이 중 간격은 아기 쥐 1800~3600초·황금 손님 420~780초·수레 170~430초인데, 불러올 때마다 604~899초·~360초·~214초로 시작한다. ① 15분마다 껐다 켜면 아기 쥐가 2.3배(도토리는 한 마리에 보유분의 5%). ② 반대로 한 번에 10분 미만으로만 켜는 사람은 아기 쥐를 영영 못 본다(식구가 안 늘어남). `FrenzyTimer`(광폭화 남은 시간)·`GoldPerSecEma`(수레·황금 손님 보상 기준)도 사라진다.
- 재현(`audit relaunch`):
  ```
  after a load: pup in 604..899 s (in play: 1800..3600), rare within 360 s (420..780), cart within 214 s (170..430)
  4 h, 15분마다 재실행 안 함: pups 7  carts 46 acorns 5000 -> 32872
  4 h, 15분마다 재실행 함   : pups 16 carts 49 acorns 5000 -> 94098
  1시간 시점 타이머: live cart 23 pup 1420 rare 403 ema 6.7e7 | 불러온 뒤 cart 110 pup 837 rare 302 ema 0
  ```
- 고칠 명세: `GameState`에 `public double CartTimer, PupTimer, RareTimer, FrenzyTimer, GoldPerSecEma; public bool TimersSaved;`(저장 키 `"tCart","tPup","tRare","tFrenzy","gps","tOk"`). `SaveSystem.Save`가 이미 부르는 `Game.SyncRngToState()`에서 Game의 값을 `S`로 복사하고 `TimersSaved = true`. 생성자: 지금처럼 주사위를 굴린 **뒤**(주사위 순서 유지) `if (S.TimersSaved) { CartTimer = S.CartTimer; … }`. `Sanitize`: 각각 `Num` 후 상한(수레 `CartIntervalMax`, 아기 쥐 `PupIntervalMax`, 황금 손님 `RareIntervalMax`, 광폭화 `CartFrenzyTime*6`, EMA는 `1e300`). 옛 세이브는 키가 없으니 지금 동작 그대로.
- 테스트: `Timers_SurviveSaveAndLoad` — 1시간 플레이 → `SyncRngToState` → 직렬화 왕복 → `A.Near(old.PupTimer, re.PupTimer, 1e-6)` 등 4개.
- 밸런스 영향: 작음(sim은 불러오기가 없어 리포트 불변). 화면 변화: 없음.

## CORE-07 · P2 · 확인됨 — 세계의 끝 보스는 잡을 때마다 "처음"

- 파일: `Core/Game.Simulation.cs:487-488`(`S.Stage >= S.BestStageEver`), `:675-680`(스테이지 3000에서 멈춤).
- 증상: 지역 300 보스를 잡으면 다음 스테이지가 없어 같은 보스를 계속 잡는데, `Stage(3000) >= BestStageEver(3000)`가 늘 참이라 매번 `BossKilled` V=1(처음 꺾음 연출·대사)과 열쇠 3개.
- 재현(`audit worldend`): 스테이지 2995에서 30분 → `boss kills 1416, flagged 'never beaten before' 1416, chests opened 193`(의도는 시간당 4개 안팎). 같은 실험에서 수치는 모두 유한(골드 상한 1e300·이주 뒤 포함), `WorldEnd` 이벤트 1번, 유물 240에서 멈춤 — 지역 300 근처 NaN·무한대는 없다.
- 고칠 명세: `OnEnemyKilled`에서 `bool firstEver = S.Stage >= S.BestStageEver && !(S.WorldEndReached && S.Stage >= WorldEndStage);`를 한 번 계산해 `BossKilled`의 V와 `OnBossKilledForChest(firstEver)`에 같이 쓴다(`WorldEndReached`는 첫 처치 뒤 `GoToStage`에서 켜지므로 첫 번째만 참).
- 테스트: `WorldEndBoss_IsAFirstKillOnlyOnce` — 스테이지 3000 상태에서 보스 3번 처치, V=1인 `BossKilled`는 1개.
- 밸런스 영향: 세계의 끝 이후에만. 화면 변화: 끝에서 반복되던 "처음 꺾음" 연출이 사라짐.

## CORE-08 · P2 · 확인됨 — NumberFormat 반올림 넘침

- 파일: `Core/NumberFormat.cs:42-48`(`Short`), `:56-70`(`Clock`, `Duration`), `:72-75`(`Pct`).
- 증상: 올림 검사가 `scaled >= 999.995` 하나뿐인데 그 자리는 소수 둘째 자리 기준이다. 실제 서식은 100 이상 `"0"`, 10 이상 `"0.0"`이라 반올림으로 자릿수가 늘어난다.
  ```
  9995 -> "10.00K"   99950 -> "100.0K"   999500 -> "1000K"   9.995e17 -> "1000aa"   -999500 -> "-1000K"
  무작위 200만 개(1e3..1e300) 중 411개, 경계값 1584개 중 902개가 이렇게 나옴
  -0.04 -> "-0"      Clock(1e12) -> "-35791394:-08"      Duration(1e300), Duration(NaN) -> "-8s"      Pct(NaN) -> "NaN%"
  ```
  문제없던 것: 999.5 → `999`(1000 미만은 내림), 접미사 aa(1e15)…dr(1e300)…`double.MaxValue` → `180dt`, 음수 부호, NaN/∞, 1e-9 → `0`. 한국어/영어: `Short`는 언어 분기가 없다(양쪽 같은 K/M/B/T/aa — 한글 단위 없음, 서식은 InvariantCulture 고정).
- 고칠 명세: `Short`의 큰 수 분기를 다음으로 바꾼다.
  ```csharp
  double scaled = a / Math.Pow(1000, tier);
  string fmt;
  if (scaled < 9.995) fmt = "0.00";
  else if (scaled < 99.95) fmt = "0.0";
  else if (scaled < 999.5) fmt = "0";
  else { tier++; scaled /= 1000; fmt = "0.00"; }
  ```
  (그 뒤 `tier >= Suffixes.Length` 검사는 그대로.) 작은 수: 결과가 `"0"`이면 부호를 붙이지 않는다. `Clock`: `seconds`가 NaN이면 0, `Math.Min(seconds, 359999)`. `Duration`: NaN이면 0, `Math.Min(seconds, 3.6e9)`. `Pct`: NaN/∞면 `"0%"`.
- 테스트: `NumberFormat_NeverShowsFourDigitsBeforeASuffix` — tier 1..99 × {9.995, 99.95, 999.5, 999.994, 999.995}에서 숫자 부분이 `"1000"`·`"100.0"`·`"10.00"`이 아니고 숫자 3개 이하. `A.Eq("1.00M", Short(999500))`, `A.Eq("10.0K", Short(9995))`, `A.Eq("100K", Short(99950))`, `A.Eq("0", Short(-0.04))`.
- 밸런스 영향: 없음. 화면 변화: 있음(경계에서 한두 글자 — 좁은 칸에서 넘치던 경우가 사라짐).

## CORE-09 · P2 · 확인됨 — 깊게 겹친 세이브 문자열이 프로세스를 죽인다

- 파일: `Core/SaveCodec.cs:343-355`(`ParseValue`), `:363-398`(`ParseObject`·`ParseArray` 재귀, 깊이 제한 없음), `:63`(루트 캐스트), `:144-153`(`FromShareString`의 `catch`).
- 증상: 가져오기 칸에 `RATRPG1:` + `{"x":[[[[…` (10만 겹, 133KB)을 붙이면 스택 오버플로. `catch (Exception)`으로 잡히지 않아 게임이 그대로 꺼진다(.NET에서 종료 코드 134 확인, Unity는 미확인). 2만 겹은 거절됨.
  그 밖의 손상 입력(잘린 파일 1,486가지 전부 + 무작위 손상 3,000개 + 손으로 만든 28개): `FormatException` 2385 / `IndexOutOfRangeException` 1231 / `InvalidCastException` 12 / `NullReferenceException` 2 / 정상 884 — 모두 잡을 수 있는 예외이고 무한 루프는 없다. `1e999`·`-1e999`·`1e30` 같은 수는 불러와진다(Sanitize가 정리).
- 고칠 명세: `Parser`에 `private int _depth;`. `ParseObject`·`ParseArray` 들머리에서 `if (++_depth > 64) throw new FormatException("Too deep");`, 나갈 때(모든 `return` 앞) `_depth--`. `Deserialize` 첫 줄을 `var o = new Parser(json ?? "").ParseValue() as Dictionary<string, object>; if (o == null) throw new FormatException("Not a save");`로(루트가 `null`·배열·숫자일 때 한 종류의 예외). `_s[_p]` 접근은 `Peek()`(끝이면 `FormatException`)로 모으면 예외 종류가 하나로 준다.
- 테스트: `DeeplyNestedSave_IsRejectedNotACrash` — `FromShareString(prefix + base64("{\"x\":" + new string('[', 5000)))`이 `null`. (10만 겹은 고치기 전에는 테스트 프로세스가 죽으니 5000으로: 지금은 5000 겹을 **정상 파싱**하므로 `null`이 아니어서 실패한다.)
- 밸런스 영향: 없음. 화면 변화: 없음.

## CORE-10 · P2 · 확인됨 — Sanitize가 보지 않는 칸

- 파일: `Core/GameState.cs:126-174`(`Sanitize`), `Core/SaveCodec.cs:77-78`(chestOffer), `:81-82`(heirloom), `:89-91`(board), `:104`(ach), `sim/Tests/FuzzTests.cs`(숫자만 바꾸고 기준 세이브의 해당 목록이 비어 있어 못 잡음).
- 재현(`audit sanit`):

| 칸 | 넣은 값 | 결과 |
|---|---|---|
| `chestOffer[].slot/r` | 7 / 9 | **`new Game(state)`에서 `IndexOutOfRangeException`**(`GetEquipped`). `GameRunner.cs:400`·`:636`의 `new Game(state)`는 try가 없고, 백업으로 넘어가는 검사는 `Deserialize` 성공 여부뿐이라 그 세이브로는 게임이 안 열릴 것(코드로 본 것, 실기 미확인) |
| `heirloomHero` | 99 (+ `heirloomPending` 있음) | 다음 이주·고용 때 `IndexOutOfRangeException`(`IsHired`) |
| `board[].c` | 99 | 불러오기는 됨 → 게시판에서 고용 뒤 `IndexOutOfRangeException`(`InParty`) |
| `heirloomPending.slot` | 7 | 예외는 없지만 `Equipped[h*3+7]` = 다른 영웅 칸에 써짐 |
| `relics` | 100000(상한이 100000) | `RelicPower`·`GoldMult` = ∞ → 이주 뒤 `RunGoldEarned` = -∞ → NaN, 얻을 도토리 ∞ |
| `buildings[2]`(곡물창고) | 10000(상한이 10000) | 오프라인 상한 10,004시간 = **144,057,600틱**(1.8µs면 약 4분 20초 멈춤) |
| `ach` | 같은 id 1000개 | 그대로 세어 골드 x21 |
| `boardAt`, `nursery[]`, `playTime` | 1e300 | 게시판 안 바뀜 / 아기 쥐 안 자람 / 시간이 안 흐름(1e300 + 0.05 = 1e300) |
| `nextItem` | 가방 장비 id와 같은 50 | 새 장비 id 50 — id 중복(가보 지정이 엉뚱한 것을 가리킴) |

- 고칠 명세(`Sanitize`에 추가, 순서대로):
  1. `Relics = Math.Min(Num(Relics), Balance.WorldEndZone - Balance.FinalZone);`
  2. `Buildings[i]` 상한을 100으로(곡물창고 100 = 104시간 = 약 150만 틱). 추가로 `OfflineCapSeconds`에서 `Math.Min(…, 72 * 3600)`.
  3. `if (HeirloomPending != null) SanitizeItem(HeirloomPending); if (HeirloomHero < -1 || HeirloomHero >= HeroDef.Count) HeirloomHero = -1;`
  4. `foreach (var it in ChestOffer) SanitizeItem(it);`
  5. `Board`의 각 식구: `Class` 0..3 밖이면 그 항목 제거, `Stars` 1..5, `Trait`·`Tag`·`Job` 범위 검사 — `EnsureFamily` 안의 식구 검사 블록을 `static void SanitizeMember(Member m)`으로 빼서 `Members`·`Board`·`Item.Recruit`에 같이 쓴다.
  6. `Achievements`: `AchievementDef.All`에 있는 id만, 중복 제거(순서 유지).
  7. `PlayTime = Math.Min(Num(PlayTime), 3.2e9);`(100년) `RunTime = Math.Min(Num(RunTime), PlayTime);` `BoardRefreshAt = Math.Min(Num(BoardRefreshAt), PlayTime + Balance.BoardRefreshSeconds);` `Nursery[i] = Math.Min(Num(Nursery[i]), PlayTime);`
  8. `NextItemId = Math.Max(NextItemId, 1 + (착용·가방·`HeirloomPending`·`ChestOffer`의 최대 Id));`
  9. `Game.Prestige`의 보급 줄 뒤에 `S.RunGoldEarned = Math.Max(0, S.RunGoldEarned);`, `PendingAcorns`에 `double.IsNaN/IsInfinity → 0`.
  10. `FuzzTests`의 기준 세이브에 게시판 식구 1·가보 대기 1·옛 상자 카드 1을 넣고, 숫자 치환 대상에 `-5`·`99`를 더한다.
  11. (E 스트림에 요청) `SaveSystem.Load`의 검증 콜백을 `text => { state = SaveCodec.Deserialize(text); new Game(state); return true; }`처럼 생성까지 해 보게 — 생성에서 예외가 나면 다음 백업으로 넘어간다. `GameRunner.LoadState`(가져오기)도 `new Game(state)`를 try로 감싸 실패하면 지금 게임을 유지.
- 테스트: `EditedSave_OutOfRangeIndexes_NeverCrash` — 위 표 4행(상자 카드·가보 영웅·게시판 직업·가보 칸)을 각각 직렬화 왕복 → `new Game` → `Recruit(0)`·`Prestige()`·`Tick` 100번에 예외 없음. `EditedSave_CannotMakeNumbersInfinite` — relics 1e5 뒤 `RelicPower` 유한, 곡물창고 1e4 뒤 `OfflineCapSeconds <= 72*3600`.
- 밸런스 영향: 없음(정상 세이브 왕복은 지금도 글자 하나 안 바뀜 — 7개 상태 확인). 화면 변화: 없음.

## CORE-11 · P2 · 확인됨(수치) — 오프라인 따라잡기가 한 프레임에서 끝까지 돈다

- 파일: `Core/Game.Simulation.cs:25-64`(`SimulateOffline`), 부르는 쪽 `Game/GameRunner.cs:507-527`(시작), `:574-579`(실행 중 프레임 간격 10초 초과 = 절전으로 봄).
- 증상: 0.25초 틱으로 `min(자리 비운 시간, 4시간 + 곡물창고 레벨)`을 한 번에 돈다. 수치는 맨 위 표(15시간 0.4초, 24시간 0.68초, 72시간 1.8초, 24시간에 52MB 할당·이벤트 33,144개가 목록에 남음). Mono에서는 몇 배 느릴 것(미측정)이라 절전 복귀·시작 때 수 초 멈춘다. 그 사이 창은 "응답 없음"이 된다.
- 고칠 명세: Core에 나눠 돌리는 판을 추가(지금 함수는 sim·테스트용으로 남김).
  - `public void BeginOffline(double seconds)` — 지금 `SimulateOffline` 앞부분(보고서 준비, `Offline = true`, `RecordCombatEvents = false`)까지. `seconds`는 `Math.Max(0, …)`·NaN이면 0(CORE-17).
  - `public bool StepOffline(int maxTicks)` — 최대 `maxTicks`틱 돌리고 끝났으면 `true`. 틱마다 이주 이벤트만 세고, 목록이 4096개를 넘으면 `Ending`·`Achievement`만 남기고 비운다(`RunOffline`이 쓰는 것이 그 둘뿐).
  - `public OfflineReport EndOffline()` — 뒷부분(플래그 복구, 보고서 채움, `LastOffline`).
  - `SimulateOffline(s, dt)` = `BeginOffline(s); while (!StepOffline(int.MaxValue)) { } return EndOffline();`로 다시 써서 결과가 글자 하나 안 바뀌게.
  - 화면 쪽(E 스트림)에 요청: `RunOffline`이 프레임마다 `StepOffline(20000)`(약 40ms)씩, 끝나면 요약 팝업.
- 테스트: `Offline_InSlices_EqualsOneGo` — 같은 세이브에서 한 번에 돌린 것과 1000틱씩 나눠 돌린 것의 `Serialize` 결과가 같음.
- 밸런스 영향: 없음. 화면 변화: 돌아왔을 때 멈춤 대신 잠깐의 "따라잡는 중".

## CORE-12 · P3 · 확인됨 — 영웅 공격이 틱당 1번으로 잘린다

- 파일: `Core/Game.Simulation.cs:343-346`(`u.Cooldown += u.Interval; if (u.Cooldown < 0) u.Cooldown = 0;`), 적은 `:554-556`(빚을 유지 — 비대칭), 독 `:639-641`(남은 시간보다 큰 틱만큼 깎음), `sim/Runner.cs:210`(`dt = 0.2`), `Game/GameRunner.cs:24`(`Step = 0.05f`).
- 증상: 공격 간격이 틱보다 짧으면 남는 공격이 버려진다. 약초사 강장제(각성마다 +5.5%, 전통 B면 2배)로 간격은 계속 줄어든다: 지역 39에서 0.201/0.153/0.254/0.383초, Lv 2500(전통 B)에서 0.100/0.075/0.125/0.167초.
  ```
  30분, 훈련 끔, 같은 세이브: dt 0.05 공격 30348·처치 334 | dt 0.2 28220·354 | dt 0.25 25949·264 | dt 0.5 13992·171
  독 100/초 × 0.9초: dt 0.05 → 90, dt 0.25 → 100
  밸런스 봇 14시간(3시드): 적극 dt 0.2 엔딩 6.13/5.24/5.95h·최고 850/850/840 | dt 0.05 엔딩 5.68/5.59/5.89h·최고 960/1000/917
                        방치 dt 0.2 엔딩 11.34/11.12/11.75h·최고 637/639/635 | dt 0.05 10.54/11.18/11.60h·645/644/635
  ```
  엔딩 시각은 시드 편차 안이지만, 엔딩 뒤 진행은 실기 틱(0.05)이 리포트 틱(0.2)보다 적극형 기준 약 13% 멀리 간다(960 vs 847). 오프라인(0.25)은 같은 30분에 온라인보다 공격이 14.5% 적다. 4시간 자동 훈련 포함 비교는 뒤집힌 결과(0.25가 428, 0.05가 420)가 나와 진행 차이는 주사위 편차 안이다.
- 고칠 명세: `TickHeroes`에서 `u.Cooldown -= dt;` 뒤 `int guard = 0; while (u.Cooldown <= 0 && guard++ < 8) { u.Cooldown += u.Interval; u.AttackCount++; HeroAct(u); if (FrontEnemy() == null) { if (u.Cooldown < 0) u.Cooldown = 0; break; } }`, 8번을 다 쓰면 `u.Cooldown = Math.Max(u.Cooldown, 0)`. 독은 `double step = Math.Min(dt, u.PoisonTimer);`를 `PoisonTimer -= dt` 앞에서 구해 `u.Hp -= u.PoisonDps * step`.
- 테스트: `HeroAttacks_DoNotDependOnTickSize` — 죽지 않는 표적(체력 1e300 보스) 앞에서 60초, dt 0.05와 0.25의 `AttackCount` 차이가 2% 이내. `Poison_DealsTheSameAtAnyTick` — 90 ± 1.
- 밸런스 영향: 있음(오프라인·후반이 빨라짐 → `balance` 다시, 리포트 틱을 0.05로 맞출지 A가 결정). 화면 변화: 없음.

## CORE-13 · P3 · 확인됨 — 황금 손님이 말없이 사라진다

- 파일: `Core/Game.Rares.cs:28-54`, 전장을 비우는 곳 `Core/Game.Simulation.cs:13`(`ResetCombat`), `:714`(`GoToStage`), `:766`(`PartyWipe`).
- 증상: 손님이 서 있는 동안 전멸·보스 실패·이주로 `Enemies.Clear()`가 되면 `RareEscaped`도 `RareCaught`도 안 나온다. 벽 앞(지역 40, 12시드 × 20분): 나옴 24 = 잡음 0 + 달아남 10 + **이벤트 없이 사라짐 14**. 화면은 `RareAppeared`에 알림·소리를 내고 끝은 두 이벤트로만 안다(`BattleView.Events.cs:165-173`, `UiRoot.cs:713-715`).
- 고칠 명세: `private void ClearField() { var r = RareUnit(); if (r != null) Emit(GameEventType.RareEscaped, S.Zone, 0, r.Key); Enemies.Clear(); }`를 만들고 위 세 곳의 `Enemies.Clear()`를 바꾼다.
- 테스트: `Rare_AlwaysEndsWithAnEvent` — 손님이 서 있을 때 `PartyWipe` 유도 → `RareAppeared` 수 = `RareCaught` + `RareEscaped`.
- 밸런스 영향: 없음. 화면 변화: "달아났어요" 줄이 빠지던 경우에 나옴.

## CORE-14 · P3 · 확인됨 — 알림이 되풀이된다

- 파일: `Core/Game.Simulation.cs:697-699`(`HeroUnlocked`), `:192-195`, `Core/Game.cs:137,157-158`(`_prestigeNotified`·`_villageNotified`·`_traditionNotified` — 저장 안 됨).
- 증상: ① 7번째 런(영웅을 오래전에 다 만남, `IsHeroUnlocked` = true)인데 지역 2·3·5에 들어설 때 `HeroUnlocked`가 또 3번(`UiRoot.IsImportant` = 조용한 모드에서도 뜨는 알림). ② 불러온 지 2초 뒤 `PrestigeAvailable`·`VillageAffordable`·`TraditionAvailable`이 매번 다시.
- 고칠 명세: ① 조건에 `&& (S.HeroesEverHired & (1 << i)) == 0` 추가. ② 생성자 끝에서 `_prestigeNotified = CanPrestige(); _villageNotified = TotalBuildingLevels() > 0 || S.Ore >= BuildingCost(0); for (t) _traditionNotified[t] = CanChooseTradition(t);` — 불러온 시점에 이미 참인 것은 새 소식이 아니다.
- 테스트: `Notices_DoNotRepeatAfterLoad`, `HeroUnlocked_OnlyTheFirstTimeEver`.
- 밸런스 영향: 없음(`GlanceKind`가 `PrestigeAvailable`·`HeroUnlocked`를 세므로 `glance` 지표가 조금 줄 수 있음). 화면 변화: 알림이 줄어듦.

## CORE-15 · P3 · 확인됨 — 가보·맞춤·다시 굴리기는 봇만 쓴다

- 파일: `Core/Game.Craft.cs`(전체), `Core/AutoPlayer.cs:232-243`(`KeepFavorites`), `sim/Runner.cs:28-29`(적극·캐주얼 `Crafts = true`), `:406`.
- 증상: `SetHeirloom`·`Refit`·`Reroll`·`RefitCost`·`RerollCost`를 부르는 곳이 `Assets/Scripts/Game`·`tools`에 없고 Loc 문구도 없다(`grep` 0건). 밸런스 리포트의 두 페르소나는 사람이 쓸 수 없는 기능을 쓰는 채로 잰다. `ChestKeyProgress`(다음 상자까지)도 화면에서 안 쓴다.
  ```
  적극 crafts=True : 평균 엔딩 5.73h, 14h 최고 848 | crafts=False: 5.55h, 894
  캐주얼 crafts=True: 8.91h, 693               | crafts=False: 8.72h, 680
  ```
  봇의 맞춤(광석의 30%까지 씀)은 이득이 없거나 조금 손해(적극형 최고 스테이지 -5%).
- 고칠 명세: (a) 화면을 만들 때까지 `Persona.Active/Casual`의 `Crafts = false`로 두고 `balance` 재측정, 또는 (b) 장비 탭에 가보 지정·맞춤 단추(B 스트림). (a)가 싸다. 밸런스 영향: 있음(리포트 수치). 화면 변화: 없음.

## CORE-16 · P3 · 확인됨 — 문서·주석과 다른 수치

- `DESIGN.md` 3절 "유산 도토리 계산(세제곱근)" ↔ `Balance.AcornExponent = 0.5`(제곱근).
- `DESIGN.md` "보유 도토리당 피해·골드 +%" ↔ `Balance.AcornGoldBonus = 0.0`(`GoldMult`의 첫 인수가 늘 1 — 죽은 곱).
- `Balance.cs` 주석: `StoneScalePct = 0.06 // -4%`, `SwarmPackPct = 0.06 // +8%`, `CheeseTierHealMult = 0.5 // +30%`, `CheeseWellFedAt` 줄의 주석은 다른 값(치즈 3단계) 설명, `ZoneBossExtraPerTenZones`(이름 보스는 12지역마다), `Keywords.cs:35` "below a third"(실제 `HuntExecuteAt = 0.4`).
- 화면 문구는 `KeywordDef.TierText`가 Balance에서 숫자를 넣으므로 맞다.
- 쓰이지 않는 `Balance` 값: 없음(254개 모두 Core에서 참조). Core 공개 멤버 중 게임·Core 어디서도 안 부르는 것: `CanLevel`, `KeywordCount`, `PartyEhp`, `TagCountIf`(sim만), `ChestKeyProgress`(sim만).
- 고칠 명세: 문서·주석만 고친다. 밸런스 영향·화면 변화: 없음.

## CORE-17 · P3 · 확인됨 — 이상한 시간 값을 막지 않는다

- 파일: `Core/Game.Simulation.cs:30`(`Seconds = Math.Min(seconds, cap)`), `:76-80`(`Tick`).
- 재현(`audit misc`): `SimulateOffline(-500)` → `Seconds -500`(요약 팝업에 음수 시간), `(NaN)` → `Seconds NaN`, `Tick(double.NaN)` → `PlayTime`·`RunTime`·`BoardRefreshAt` = NaN으로 굳음(저장하면 0). `Tick(3600)`·`Tick(0)`·`Tick(-5)`는 예외 없이 0ms.
- 고칠 명세: `SimulateOffline` 첫 줄 `if (double.IsNaN(seconds) || seconds < 0) seconds = 0;`, `Tick` 첫 줄 `if (!(dt > 0)) return; if (dt > 1) dt = 1;`(큰 값은 부르는 쪽이 나눠 부르게).
- 테스트: `Tick_IgnoresNaNAndNegative`. 밸런스 영향·화면 변화: 없음.

## CORE-18 · P3 · 추정 — 문화권 의존 문자열 처리

- 파일: `Core/Game.Simulation.cs:465`, `Core/Game.Keywords.cs:102`, `Core/Game.Elites.cs:147`(`StartsWith("elite:")` — 문화권 비교), 이벤트 `S` 칸의 `ToString()`(`Game.Simulation.cs:435,529,565`, `Game.Items.cs:41`의 `heroGot + ":" + …`에서 -1), `NumberFormat.Clock/Duration`의 `ToString("00")`.
- 이 환경은 불변 문화권만 지원해 돌려 보지 못했다(`CultureNotFoundException`). 음수 부호가 U+2212인 문화권에서 `"-1:0"`이 `"−1:0"`이 될 수 있다(.NET 5+ ICU; Unity Mono는 미확인).
- 고칠 명세: `StartsWith("elite:", StringComparison.Ordinal)`, `ToString(CultureInfo.InvariantCulture)`로 통일. 테스트: 터키어·스웨덴어 문화권을 쓸 수 있는 CI에서 같은 시드 결과 비교.

## CORE-19 · P3 · 추정 — 자잘한 것

- `Core/Game.Craft.cs:92-104`: 옛 가보가 아직 영웅을 기다리는 중(`HeirloomPending != null`)에 새 가보를 지정하고 이주하면 `S.HeirloomPending = it`으로 덮여 옛 것이 광석도 못 되고 사라진다. → 덮기 전에 `S.Ore += ItemGen.SalvageValue(old)`.
- `Core/Game.Simulation.cs:558`: `TickEnemies`에서 `if (target == null) return;`이 아래의 전멸 검사를 건너뛴다. 40번 전멸을 봤지만 늦게 잡힌 경우는 0번(재현 안 됨). → `return` 대신 `break`.
- `Core/Goals.cs:22-28`: 새 게임 지역 1에서 목표가 "투석꾼 체리 고용 (0 / 120)"인데 투석꾼은 지역 2부터 고용 가능(확인됨 — 의도한 예고일 수 있음).
- `Prestige`가 `WallStage`·`WallBestHpFrac`·영웅의 `StoneScales`·`GuardUsed`를 초기화하지 않음(영향 미미).
- `Core/Game.Chests.cs:54-72`(`SettleLegacyChests`): 옛 세이브의 펼쳐 둔 카드가 전부 식구 카드면 `best == null`이라 아무것도 못 받고 카드만 지워진다. → 장비 카드가 없으면 첫 식구 카드를 `Join`.
- `Core/SaveCodec.cs:108`: 옛 세이브에 `everHired`가 없고 이주 0회면 0으로 읽혀, 이미 고용한 영웅도 첫 이주 뒤 다시 고용할 때 "처음 합류"(`HeroHired` V=1)로 나온다. → `Sanitize`에서 `HeroLevels[i] > 0`인 칸의 비트를 켠다.

---

## 문제없다고 확인한 것

- **저장→불러오기**: 지역 39 세이브와 시드 6개의 플레이 상태 모두 `Serialize(Deserialize(x)) == x`(글자 단위), `new Game(state)`만으로는 저장 내용이 안 바뀜. `GameState`의 모든 필드가 직렬화 대상에 있음(대조함).
- **옛 버전**: v1 세이브(식구·키워드·전리품·everHired 없음) → 버전 3, 식구 4명, 전리품 2/1/1/1/1(최고 지역 76 기준), 옛 상자 2개 정산. 단, 자동 이주가 켜져 있으면 CORE-01에 걸린다.
- **결정성**: 같은 시드 3시간 봇 결과가 두 번 같고, 화면 언어(ko/en)와 무관(쥐 이름 48/48). `Dictionary` 순회는 저장 쓰기(삽입 순서, 도감은 정렬)뿐이고 `GetHashCode`·시계 의존은 Core에 없음.
- **지역 300 근처**: 스테이지 2995→3000 30분, 골드 1e300 상한, 그 상태 이주, 영웅 Lv 9000/12000/1,000,000 모두 NaN·무한대 없음(`Goals.Describe`는 비용이 무한대면 빈 문자열).
- **0 나누기**: `HpFrac`·`MarchProgress`·`AcornRate`·`BossHpMultAt`·`Rescale` 등 모두 가드 있음.

---

## 지금 바로 고칠 것 — 상위 10개

1. **CORE-01** (P1) 불러온 직후 자동 이주 — `Game` 생성자에 `_lastProgressTime = S.PlayTime;` 한 줄.
2. **CORE-02** (P1) 적 이중 처치 — `Unit.KillCounted` + `TickEnemies` 가시 블록에 `e.Alive`.
3. **CORE-03** (P1) 손 장착 되돌아감 — `Equip`(사람용)과 `EquipAuto` 분리, `Item.Pinned`.
4. **CORE-10** (P2) Sanitize 구멍 — 상자 카드·가보·게시판·유물·곡물창고·업적 검사 추가, 퍼즈 테스트 기준 세이브 보강.
5. **CORE-09** (P2) 깊은 겹침 스택 오버플로 — `Parser` 깊이 64 제한.
6. **CORE-04** (P2) 전설 도감 — 기록을 `Equip`으로 옮김.
7. **CORE-08** (P2) 숫자 표기 넘침 — `NumberFormat.Short` 자릿수 분기 4줄.
8. **CORE-07** (P2) 세계의 끝 보스 "처음" 반복 — `firstEver` 조건 한 줄.
9. **CORE-06** (P2) 타이머 저장 — `GameState`에 5칸, `SyncRngToState`에서 복사.
10. **CORE-11** (P2) 오프라인 따라잡기 나눠 돌리기 — `BeginOffline/StepOffline/EndOffline` (화면 쪽 한 곳 같이).

그다음: CORE-05(밸런스 결정 필요), CORE-12(밸런스 재측정 필요), CORE-13·14(알림), CORE-15(리포트 페르소나), CORE-16~19.
