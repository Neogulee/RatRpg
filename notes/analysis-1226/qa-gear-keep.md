# 독립 검증: 장비를 이주해도 유지 (PR #224) — 2026-12-26

검증한 것: main `911d10a`(#224 머지 직후, #218·#220~#223 포함). 만든 쪽(gear 에이전트)의 보고를 믿지 않고 코드·테스트·sim으로 직접 확인했다.
이 보고서는 찾는 대로 채운다(끊겨도 여기까지는 남는다). 게임 코드·수치는 고치지 않았다 — 고칠 스트림을 적었다.

실제 Unity·Windows에서는 아무것도 확인하지 못했다(이 환경에 Unity 없음). 화면은 가짜 런타임 미리보기(`tools/uipreview`)로만 봤다.

## 요약 표

| 번호 | 심각도 | 한 줄 | 상태 | 고칠 곳 |
|---|---|---|---|---|
| QA2-01 | 높음 | 자동 장착의 시너지 보호(CORE-05)가 이주할 때마다 풀린다: 태그 수를 "지금 고용된 칸"만 세어, 이주 직후 드랍·재고용 순간에 보관함의 숫자 전설이 키워드 장비를 밀어냄(불씨 4→3·2) | 확인됨(실패 테스트) | A · `Game.Items.cs` `BreaksSynergy`, `Game.Actions.cs` `LevelUpSlot` |
| QA2-02 | 중간 | 다시 굴리기 값이 굴리는 순간의 기준 지역을 따라가서 이주 직후가 3.5~8.1배 싸다(지역 26~72). 굴린 결과는 지역이 오르면 같이 커짐 → "이주 직후 몰아 굴리기"가 정답 | 확인됨(계산) | A · `Game.Craft.cs` `RerollCost` |
| QA2-03 | 중간 | 보관함이 가득일 때 사람이 모아 둔 키워드 장비가 더 값진 드랍에 밀려 소리 없이 녹는다(알림·기록 없음, 잠금 수단 없음) | 확인됨(테스트) | A `Game.Items.cs` `PutAway` + B2 알림 |
| QA2-04 | 중간 | 분해 값도 기준 지역을 따라가 이주 직전에 보관함 24칸을 털면 이주 직후의 3.5~8.1배(전설 24개 2520~5832 대 720). 이주 보상(237~1654)보다 큼 | 확인됨(계산) | A · `Items.cs` `SalvageValue` |
| (아래로 계속 채우는 중) | | | | |

## 항목별 근거

### QA2-01 (높음) 이주할 때마다 시너지 보호가 풀림
- 규칙: `TryAutoEquip` → `BreaksSynergy`는 `_tagCount`(=`RefreshKeywords`가 **고용된 칸만** 센 값)로 "지금 단계"와 "바꾼 뒤 단계"를 비교한다.
- 이주(`Prestige`)는 집 칸 1~3의 레벨을 0으로 만든다. 그 칸의 장비는 남지만 태그 수에서는 빠진다 → 지킴이 혼자인 동안 대부분의 태그가 단계 0 → `then - now`가 0이라 보호가 꺼진다.
- 그 사이 두 길로 키워드 장비가 밀려난다.
  1. 드랍·수레·상자(`ReceiveItem`/`Take`) — 이주 직후 첫 몇 분.
  2. 영웅을 다시 고용하는 순간: `LevelUpSlot`의 `before == 0` 가지가 `AutoEquipFromInventory()`를 부르는데, 이때 `_tagCount`는 고용 전 값이다(`RefreshHeroStats`는 그 뒤). 보관함에 **막혀서 기다리던** 숫자 전설이 전부 다시 시도된다.
- 장비가 이주를 넘어 남게 된 지금은 이 구멍이 판마다 반복된다(전에는 이주 때 장비가 전부 녹아서 드러나지 않았다).
- 재현: `/home/claude/out/qa/failing/QA2_01_SynergyLostAfterMigration.cs`(아래)를 `sim/Tests/`에 넣고 `RATRPG_TEST=QA2_01 dotnet sim/bin/Release/net8.0/RatRpg.Sim.dll test` → 2개 실패(`ember count expected <4> but was <3>` / `<2>`).

```csharp
// 불씨 4(단계 2): 영웅 넷이 영웅 등급 키워드 무기 하나씩. 보관함에는 CORE-05가 막아 둔 숫자 전설 무기 하나.
var g = Kit.Mighty(3, 255, 300, 500); g.S.Prestiges = 3; g.S.AutoLevel = false;
for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Epic, ItemSlot.Weapon, Keyword.EmberKindling));
for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Armor));
for (int s = 0; s < 4; s++) g.EquipSlot(s, Piece(g, Rarity.Legendary, ItemSlot.Charm));
var blocked = Piece(g, Rarity.Legendary, ItemSlot.Weapon); g.ReceiveItem(blocked);   // 보관함에 남음, 불씨 4 유지 (판 안에서는 보호가 됨)
g.S.RunGoldEarned = 1e15; g.Prestige();
g.S.Gold = 1e30; for (int s = 1; s < 4; s++) g.LevelUpSlot(s);                        // 다시 고용만 함
A.Eq(4, g.TagCount(KeywordTag.Ember));                                                // 실패: 3 (보관함의 전설이 저절로 입혀짐)
```
- 고칠 방향(후보): `BreaksSynergy`가 보는 태그 수를 전투용 `_tagCount`와 따로 "집 칸 4개(고용 여부 무관) + 앉아 있는 자유 칸이 입은 것"으로 세거나, 고용 안 된 집 칸이 남아 있는 동안에는 키워드 장비를 숫자 장비로 자동 교체하지 않는다. `LevelUpSlot`에서 `AutoEquipFromInventory` 앞에 `RefreshKeywords`가 없는 것도 같이 고친다.
- 실제 플레이(봇)에서 깎이는 양: 아래 "수치 다시 재기"의 빌드 유지 표(재는 중).

### QA2-02 (중간) 다시 굴리기는 이주 직후가 가장 싸다
- `RerollCost = ceil(SalvageValue(it) × 1.5^Rerolls)`, `SalvageValue = SalvageOre[등급] × (1 + 0.10 × (it.Zone − 1))`, `it.Zone` = 기준 지역(`GearZone`).
- 전설 한 번 값: 지역 26에서 105, 50에서 177, 72에서 243 → 이주 직후(지역 1) 30. **3.5 / 5.9 / 8.1배**. 다섯 번 연달아: 1387 / 2337 / 3207 대 397.
- 굴려서 나온 옵션(종류·굴림)은 지역이 오르면 값이 같이 커지므로 싸게 굴린 것과 비싸게 굴린 것이 같은 물건이 된다. 값 증가(1.5배/회)는 이주해도 유지된다(`Rerolls`는 남음 — 확인).
- 크기: 1.5^4 ≈ 5.06이라 "이주 직후에 굴리면 같은 광석으로 네 번쯤 더" 굴릴 수 있다. 지름길(최고 기록의 40%)로 내리는 뒤에는 차이가 줄어든다(최고 72 → 도착 29: 2.1배).
- 재현: `/home/claude/out/qa/probes/QaProbe.cs`의 `P1_RerollCostTiming`.
- 고칠 방향(후보): 값의 지역 몫을 기준 지역이 아니라 평생 최고 지역(`BestStageEver`)으로, 또는 지역과 무관하게 등급 × 횟수로.

### QA2-03 (중간) 가득 찬 보관함에서 모아 둔 키워드 장비가 소리 없이 녹음
- `PutAway`: 가득이면 `Worth`(등급×2 + 키워드 2 + 키워드 둘 이상 1 + 다시 굴린 것 100)가 가장 낮은 것이 더 높은 것에 자리를 내주고 녹는다.
- 사람이 다른 빌드를 위해 넣어 둔 영웅 등급 키워드 부적(Worth 8)은 전설 키워드 드랍(Worth 10)에 밀린다. 보스 상자가 주력 태그 키워드 2개짜리(Worth 최대 11)를 계속 주므로 **주력이 아닌 태그의 장비부터** 사라진다 — 빌드를 바꾸려고 모으는 쪽이 손해.
- 알림이 없다: `ItemSalvaged`는 전투 기록용(`EmitCombat`)이고 화면 쪽(`Assets/Scripts/Game`)에서 듣는 곳이 0곳. 보관함 장비를 잠그는 수단도 없다(다시 굴린 것만 사실상 잠김).
- 같은 값어치끼리는 목록 앞(오래된 것)부터 밀린다 — 굴림이 좋은지 보지 않는다.
- 재현: `QaProbe.P4_FullBag_Eviction` → `still there: False; ore +42; events: ItemDropped`.
- 고칠 방향(후보): 보관함 잠금(자물쇠) 표시 하나, 또는 "사람이 손으로 벗겨 넣은 것"은 밀려나지 않게(`EquipSlot`의 `PutAway(old, true)`가 이미 그 뜻), 그리고 밀려나 녹을 때 조용한 알림/기록.

### QA2-04 (중간) 분해는 이주 직전이 가장 비싸다
- `SalvageValue`가 기준 지역을 따른다. 보관함 전설 24개: 지역 26/50/72에서 2520/4248/5832, 이주 직후 720. 같은 시점의 이주 보상은 237/818/1654.
- 보관함은 늘 가득이고(유지되므로) 안 입는 장비라 "이주 직전에 24칸을 손으로 다 녹이기"가 이득이다 — 없앤 줄 알았던 "이주 때 녹이기"가 손 노동으로 돌아온다. 적극형 5~10h 광석 수입(시간당 4.8만, 이주 간격 35분 ≈ 판당 2.8만)에 견주면 판당 +15~20%.
- 재현: `QaProbe.P5_SalvageTiming`.
- 고칠 방향(후보): QA2-02와 같은 기준(평생 최고 지역)으로 통일하거나, 이주 보상에 "보관함 값"을 넣지 말고 분해 값의 지역 몫을 없앤다.

(아래로 계속 채우는 중)

## 수치 다시 재기

(채우는 중)

## 화면 확인

(채우는 중)

## 한 사이클 검사

(채우는 중)

## 보탠 테스트

(채우는 중)

## 확인하지 못한 것

- 실제 Unity·Windows 실행(전부).
