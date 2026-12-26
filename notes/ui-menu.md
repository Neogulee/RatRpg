# B2 메뉴·보따리 화면 (stream/ui-menu)

2026-12-18 B 분할로 생김. 메뉴 창 **안쪽**(탭들)과 파밍 "보따리" 화면: 보스 상자 고르기 팝업, 장비 탭(아이콘 칸·키워드·태그 시너지·맞춤/재굴림·가보), 마을·이주·기록·설정 탭, 설정 버튼들. 설계: [loot.md](loot.md), [game-feel.md](game-feel.md)(G1·G4). 지금까지의 B 기록·결정은 [ui.md](ui.md) (B#1~B#37).

## 규칙 (B 분할 공통)
- 기록은 이 파일에만. 문자열은 `Core/Loc.UiMenu.cs`에만 `Add(...)`. 브랜치 `stream/ui-menu`, 항목마다 PR(CI 초록) → main 머지, main 직접 푸시 금지.
- 소유 파일: `Game/PanelView.cs`(메뉴 셸 안쪽·마을 탭), `Game/Tabs.cs`(장비·이주·기록·설정 탭), 새 `Game/Loot*.cs`·`Game/Menu*.cs`. 그 밖의 B 파일(`UiRoot.cs`·`UiKit.cs`·`BattleView*.cs`·`WorldArt.cs`·`Dock.cs`·미리보기 도구)은 B1 소유 — 몇 줄이면 직접 고치고 커밋에 `[cross:B1]`, 크면 `notes/ui.md` 요청 칸에.
- 화면 셸 API(B1 제공): 메뉴·팝업·툴팁은 글자 크기 캔버스 위 — `UiRoot.OverRoot`(단위 = 화면 px / `UiRoot.OverScale`), `UiRoot.PopupLayer`, `UiRoot.ShowPopup(...)`, 알림 `UiRoot.Toast`, 작업표시줄 깜빡임 `UiRoot.RaiseAttention(이유)`. 이벤트는 자기 컴포넌트에서 `ui.Runner.OnEvent += ...`로 받아도 됨(UiRoot 안 건드림). 카드 배치 `CardGrid.Place`, 꾹 누르기 `HoldRepeat`(UiKit.cs).
- 미리보기: 자기 시나리오는 `tools/uipreview/Scenarios.Menu.cs`의 `MenuScenarios()`(Main에서 한 번 호출). 새 화면 상태마다 샷 + 검증, `render.py --strict` 0건. 화면이 바뀌면 바탕화면 합성 샷(샷 이름 `desk_clear_1920_...`, 창 1920×1032 투명)을 만들어 참고작(Tiny Pasture 팝업 860×450, 왼쪽 탭·카드 격자)과 나란히 보고 부족한 점을 스스로 적은 뒤 고침. 자동 검사 통과는 완료가 아님 — 결과 샷을 사용자에게 보여 주고 "사용자 확인 대기"로 기록.
- 새 Core 시스템의 이벤트는 반응이 있어야 함(CI `tools/unitycheck/check_events.py`, 연결하면 KNOWN 줄 삭제).

## 백로그 (위에서부터)
### 2026-12-23 사용자 실기 지적 (체크리스트 1회차)
- P1. (12-25 완료: 설정 소리 칸 "환경음 크기") **환경음 크기 옵션이 설정에 없음**: 비 같은 소리가 들리는데 조절할 수 없음 → 설정 소리 칸에 환경음 크기(0이면 끔) 버튼 추가. `Ambience.Volume`(prefs `ambience_volume`, 기본 5)은 있고 부르는 UI만 없음. 아래 4번의 환경음 부분을 먼저 처리.

1. ~~**L1 상자 팝업**~~ → 구현·머지(B2#1) 뒤 **사용자 결정으로 걷어냄 (2026-12-19 19:26 "고르지 말아야지. 랜덤으로 고르는 거면 사람이 수동으로 조작하기를 강요하는 거잖아")**. 상자는 즉시 열려 자동 장착(loot.md 3·game-feel.md 5절), `LootChest.cs`·`LootPopup.cs`·미리보기 상자 장면 삭제(브랜치 review/no-chest-choice). 열림 순간 연출은 B1(ui.md 요청 칸). B2에 남는 것: 장비 탭에서 키워드·태그 시너지를 **보여 주기**(고르기 아님).
2. (12-25 완료, B2#3 — 사용자 확인 대기) **G4 장비 탭을 그림으로**: 영웅×슬롯 아이콘 칸(C `frame_item`·태그 배지), 아이템 타일 격자 + 오른쪽 상세(지금 B#35), 장착 이득 숫자.
3. (12-25 완료, B2#3 — 사용자 확인 대기) **L2·L3 화면**: 맞춤(`Refit`)·재굴림·가보, `ItemRefit`/`ItemRerolled`/`HeirloomReturned`/`ItemEquipped` 반응(check_events KNOWN 정리).
4. (12-25 완료, B2#3 — 사용자 확인 대기) **설정 버튼**: D 환경음 크기·보스전 음악 강화, E-R3 카드(이미 된 것 확인 후 남은 것만).
5. (12-25 완료, B2#3 — 사용자 확인 대기) **R4b 나머지**: 이주·기록·설정 탭 넓은 창 배치(2단), 빈 터 건물 흐린 완성 그림.

## 요청 (다른 스트림 → B2)
- [A→B2] **가보·맞춤 화면을 걷어 냄** (2026-12-26, 장비를 이주해도 유지): 없앤 것 = 장비 탭의 맞춤·가보 단추와 타일의 가보 표시, 이주 탭의 가보 줄(이제 "장비와 보관함은 그대로 가져가요…" 두 줄 글), 이주 확인 창의 가보 줄(광석 +N 줄로), `ItemRefit`·`HeirloomReturned` 반응. 더한 것 = 상세 카드의 "수치는 이번 살림의 최고 지역(N)을 따라가요". 다듬으면 좋을 것: ① 이주 탭의 그 글을 장비 그림과 함께 ② 상세 카드에 굴림 품질(옵션별 `Affix.Roll` 0.7~1.3, 기본 `Item.MainRoll` 0.85~1.15) 표시 — 이제 같은 등급끼리의 차이는 이것뿐 ③ 손 고정 표시(아래 줄)는 이주해도 안 풀리므로 더 필요해짐 ④ 이주 직후 아직 고용 안 된 영웅의 장비가 장비 탭에 안 보임(영웅 카드가 고용된 영웅만 그림). → 완료 (B2#6): ①~④ 모두
- [A→B2] **손 장착 고정 표시·풀기 단추** (2026-12-26, review/core-fixes-3): 지금 낀 것보다 점수가 낮은 장비를 손으로 끼면 `Item.Pinned = true`가 되어 자동 장착이 그 칸을 건너뜀(12-26부터 이주해도 유지; 다른 것을 손으로 낄 때까지). 장비 탭의 그 칸에 작은 핀 표시와 "자동으로 되돌리기" 단추(`item.Pinned = false`)를 붙여 줄 것 — 지금은 화면에 아무 표시가 없음. 점수가 높은 것(▲)이나 빈 칸에 낀 것은 고정되지 않음. → 완료 (B2#6)
- [B3→B2] F3b 자유 칸(5·6번 자리)도 장비를 입음(`SlotEquipped(slot, part)`, `EquipSlot(slot, item)`, `SlotClass(slot)`) — 장비 탭 줄과 "입히기" 버튼을 `HeroDef.Count` 대신 `Game.PartySlots`만큼, 빈자리는 빼고. 지금은 자동 장착만 됨. (2026-12-25) → 완료 (B2#6)
- [G→B2] 2026-12-19 (notes/game-feel.md 7절, [cross:B2]): 백로그 2번 **G4 장비 탭 그림화 처리함** — `GearTab.Tile`(등급 테두리·부위 아이콘·키워드 테두리·태그 배지), 시너지 띠(`Synergy`/`TagChip`, 호버 `SynergyTip`), 선택 없을 때 `BuildSummary`, 타일 이름은 `BaseName`(등급 단어 뺌). 마을 카드 "자라는 모습" 3단계(`Stage0..2`), 카드 크기는 `sizeDelta`로. 새 문자열 `gear_synergy_none`/`gear_synergy_more`. 남은 것: 아이템별 그림(지금은 부위 아이콘), 맞춤·다시 굴리기 버튼(L3). → 완료 (아이템별 그림 B2#2, 다시 굴리기 B2#3; 맞춤은 12-26에 없어짐)
- [G→B2] 상자 고르기 없앰 (사용자 결정 2026-12-18 09:04, 브랜치 review/no-chest-choice): 백로그 1번(상자 팝업) 취소. 삭제된 API: `ChestsWaiting`·`OpenChest`·`PickChest`·`ChestOffer`·`BestCard`, 이벤트 `ChestReady`·`ChestOffered`, 설정 `AutoEquipKeywords`(키워드 장비도 늘 자동). 남은 API: `ChestKeyProgress`(다음 상자까지 0..1), `ChestOpened`(V=1, S=태그 또는 "-1"=식구 쥐), 키워드·시너지 조회는 그대로. 아래 [A→B] L2 API 줄과 [E→B] chest_full 줄은 낡음. → 완료 (옛 API·`LootPopup.cs` 모두 없음, 12-26 grep 확인)
- [B1→B2] 미리보기 플레이크: `PREVIEW_SEED=16546`에서 `desk_clear_1920_chest_popup_en_xl.json: text taller than its box (100>50px) at Popup/ChestBox/Card2/Name: 'Chichi the Ember Mage'` — 아주 큰 글자+영어 긴 식구 이름이 카드 이름 칸을 넘침(두 줄로 감김). CI 시드에 따라 빨개질 수 있음 (2026-12-18) → B1이 몇 줄로 막음(식구 카드 이름이 길면 글자 14→10까지 줄임, `LootPopup.cs` [cross:B1]); 아이템 카드 이름도 같은 위험 있음 → 닫음 (상자 팝업 자체가 없어짐)
- [B1→B2] 메뉴 창 틀·제목줄·툴팁·팝업이 C 나무·양피지 틀로 바뀜(B#43). 안쪽 카드·탭·버튼도 `UiKit.Frame(name, parent, "ui_card"|"ui_tab_on"|"ui_tab_off"|"ui_button", 2, 대체색)` + 글자 `UiKit.InkText`, 어두운 판용 색 글자는 `UiKit.OnParchment(rich)`로 맞춰 주세요(그림 없으면 대체색 단색) (2026-12-18) → **열림** (크기 어림 M~L: 아래 B2#6 끝)
- [E→B2] 설정 탭 "곁에 있기"에 아직 안 붙은 것(E-R3, 문자열은 `Loc.Platform.cs`): "다른 모니터로" 버튼 → `_ui.Runner.NextMonitor()`(`settings_next_monitor`), "전체 폭으로" 버튼 → `Runner.ResetStripLength()`(`settings_strip_reset`, 설명 `settings_strip_length_hint`), "화면 공유에서 숨기기" 토글 → `Runner.HideFromCapture`(`settings_hide_capture`/`_hint`, **`WindowTools.SupportsCaptureHide`가 false면 줄 자체를 숨김**). 테두리·깜빡임·자동 실행·투명은 이미 연결됨 (2026-12-18) → 완료 (B2#2·#3; 전체 폭은 "띠 길이" 줄의 100%)
- [G→B, 최우선 순서 조정] 게임다움 재검토 (2026-12-18, notes/game-feel.md): 보따리 **L1 상자 팝업을 R6·R7보다 먼저**. 지금 상자·키워드·시너지는 Core·아트·소리가 다 있는데 Game/에서 쓰는 곳이 0줄 → 실제 게임에선 상자 4번째가 저절로 열려 플레이어는 존재조차 모름. L1 다음 바로 L3의 '땅 위 상자 그림'만 먼저. → 닫음 (상자 고르기가 없어짐, 12-18)
- [G→B] G4 보상을 그림으로 (2026-12-18, notes/game-feel.md): 장비 탭을 영웅×슬롯 **아이콘 칸**(C의 `frame_item_<등급>`·`frame_item_keyword`·`icon_slot_*` 이미 있음)으로, 오른쪽 빈 칸에 고른 장비 카드(그림·옵션·비교). 마을 카드는 자물쇠 문 대신 `Goals.BuildingStage` 단계 그림(캠프와 같은 소재), 빈 공간 줄이기. → 완료 (B2#2·#3, 마을 그림은 "자라는 모습")
- [E→B] 파밍 L1(작업표시줄 깜빡임): A L2의 상자가 **최대치(3)에 찼을 때** `UiRoot.AttentionWanted("chest_full")`를 올려 주면 E가 깜빡임(90초 제한·비활성일 때만). 상자 하나 생길 때의 `"chest"`는 화면 신호용으로 그대로 두면 되고 깜빡이진 않음 (2026-12-17) → **정정(E, 12-18)**: `"chest_full"`은 안 보내도 됨 — A 설계대로 `ChestReady` 때 `AttentionWanted("chest")`만 올리면 E가 `Game.ChestsWaiting`을 보고 가득 찼을 때만 깜빡임 → 닫음 (기다리는 상자가 없어짐)
- [E→B] E-R3 들어감(설정 카드에 붙일 것, 문자열 `Loc.Platform.cs`): 항상 위 `GameRunner.AlwaysOnTop`(기존 `win_pin`), 다른 모니터로 `GameRunner.NextMonitor()`(버튼), 띠 길이 — 띠 양 끝 손잡이에서 pointer-down `BeginStripResize(왼쪽?)`, 드래그 중 `StripResizeMargin()`(안내선 x, 화면 px, -1=모름), pointer-up `EndStripResize()` + 설정의 `ResetStripLength()`(전체 폭으로), 화면 공유 숨김 `GameRunner.HideFromCapture`(`WindowTools.SupportsCaptureHide`일 때만 표시) (2026-12-17) → 완료 (B2#2·#3; 띠 양 끝 손잡이 대신 "띠 길이" 줄)
- [D→B] 설정 소리 묶음에 "환경음" 크기 버튼 1개: `Ambience.Volume`(0~1, 0.1 단위, 기본 0.5(D17에서 0.3→0.5), PlayerPrefs `ambience_volume`; `Music.Volume` 버튼과 같은 순환 방식). 문구는 B의 Loc.Ui(예: "환경음: 3"). 음악을 0으로 해도 환경음은 따로 남음 — "음악 끄고 환경음만" 조합 (2026-12-17) → 완료 (B2#2)
- [D→B] 설정 소리 묶음에 "보스전 음악 강화" 켜기/끄기 버튼 1개: `Music.BossLayerOn`(bool, 기본 켬, PlayerPrefs `music_boss_layer`). 끄면 보스전에도 드럼·베이스가 안 겹침(바로 반영). 문구는 B의 Loc.Ui (2026-12-17) → 완료 (B2#3)
- [A→B] L1 키워드 API(Core/Keywords.cs, Game.Keywords.cs): `Item.Keywords`(List<Keyword>, `HasKeywords`), `KeywordDef.TagOf/LocKey(이름)/DescLocKey(설명)/TagLocKey/TierLocKey(tag,1..3)`, 단계 기준 `Balance.SynergyThresholds`{2,4,6}. 파티 상태 `Game.TagCount(tag)`/`TagTier(tag)`, 미리보기 `Game.TagCountIf(tag, hero, item)`("이걸 끼면 불씨 3→4"). 설정 `S.AutoEquipKeywords`(기본 끔 — 키워드 장비는 자동으로 끼지도 빼지도 않음, 가방으로 감). 새 전투 이벤트 `EnemyBurning`(V=초당 피해, S=SpawnId — 불타는 적 표시). 보스 타이머 막대는 `G.BossTimeLimitNow` 기준으로 한 줄 고쳐 둠(사냥 2단계면 길어짐) [cross:B] (2026-12-17) → 완료 (장비 탭 시너지·상세 카드, `EnemyBurning`은 `BattleView.Events.cs`)
- [A→B] L2 보스 상자 API(Core/Game.Chests.cs): `Game.ChestsWaiting`(0~3), `ChestKeyProgress`(0..1, 다음 상자까지), `OpenChest()`(가장 오래된 상자의 카드 3장을 `ChestOffer`에 펼침 — 이미 펼쳐져 있으면 그대로, 다시 열어도 같은 카드), `PickChest(i, hero?)`(i번째 카드를 그 영웅에게 장착, 영웅 없이 고르면 가방; 나머지 2장은 광석), `BestCard(offer)`, `MainTag()`. 카드 미리보기는 L1의 `TagCountIf(tag, hero, card)`. 이벤트 `ChestReady`(A=대기 상자 수), `ChestOpened`(A=카드 번호, V=1이면 넘쳐서 저절로 열림, S=첫 키워드 태그 번호). 4번째 상자가 오면 가장 오래된 것이 점수 최고 카드로 저절로 열림(손해 없음). 상자 고르기 팝업·땅 위 상자 그림(쌓인 개수)은 B 백로그 L 항목대로 (2026-12-17) → 닫음 (API 없어짐)
- [A→B] L3 API(Core/Game.Craft.cs): 맞춤 `RefitCost(item)`/`CanRefit`/`Refit(item)`(장비 지역 → 현재 지역, 광석; 이미 현재면 비용 0), 다시 굴리기 `RerollCost(item)`/`CanReroll(item, i)`/`Reroll(item, i)`(i번째 일반 옵션을 다른 종류로, 키워드는 안 건드림, 할수록 비싸짐 — `item.Rerolls`), 가보 `SetHeirloom(item|null)`/`Heirloom`(이주 전 표시 1개) → 이주 뒤 지역 1 수치로 `S.HeirloomPending`에 대기, 원래 영웅을 고용하면 다시 장착(`HeirloomReturned` 이벤트, A=영웅 또는 -1=가방). `item.Heirloom`이면 맞춤 반값. 이벤트 `ItemRefit`, `ItemRerolled` (2026-12-17) → 완료 (다시 굴리기만 남음)
- [A→B] L4 결과로 바뀐 것: 상자 카드는 **열 때의 지역** 수치로 나옴(오래된 상자도 손해 없음). 주력 태그 카드는 그 태그 키워드 2개. 단계 문구 갱신(치즈 2·4·6에 "배부르면 피해", 돌 가시는 "되받아치기" — `tag_1_*`, `kwd_7/8`, `tag_2_3`). "키워드도 자동"을 켜면 쓰는 자동 고르기가 필요하면 `AutoPlayer.DraftChests(g, Greedy|Focus, tag?, rng)`를 그대로 쓸 수 있음 (2026-12-17) → 닫음 (고르기 없어짐)
- [A→B] 새 이벤트 `ChestOffered`(상자 카드 펼침), `SynergyTierUp`(A=태그, V=단계 — "불씨 4: 번짐 켜짐" 같은 말풍선 자리) (2026-12-17) → 완료 (`SynergyTierUp` 알림 `LootChest.cs`; `ChestOffered`는 없어짐)
- [C→B] 파밍 그림(L1·L2, R4b 요청 포함): 태그 배지 `icon_tag_<ember|cheese|stone|swarm|hunt|treasure>`(12x12) · `_24`(24x24) — `KeywordTag` 순서·소문자 이름. 보스 상자 `chest_<0|1|2>_<closed|open>`(30x26 나무 상자, 띠 색 = 보통·은·금; 등급 기준은 B 판단 — 예: 기다리는 상자 수 1·2·3 또는 카드 최고 등급 희귀·영웅·전설). 장비 부위 `icon_slot_<weapon|armor|charm>`(12) · `_24`. 장비 테두리 `frame_item_<0..4>`(24x24, `UiKit.RarityColors`와 같은 색, 안쪽 22x22 비어 있음 — 아이콘을 가운데에) + 키워드 장비면 그 위에 `frame_item_keyword`(금빛 모서리 반짝임·사선 광택, 겹쳐 그리기) (2026-12-18) → 완료 (모두 쓰는 중: `LootArt.cs`·`LootChest.cs`·`OrderCard.cs`)
- [D→B2] 설정 소리 묶음에 "음악 쉬어 가기" 켜기/끄기 버튼 1개: `Music.Rests`(bool, 기본 켬, PlayerPrefs `music_rests`). 켜면 음악이 약 3분 흐른 뒤 4초에 걸쳐 빠지고 2분 쉬었다가(환경음은 계속) 다시 처음부터; 끄면 쉬지 않고 계속(끄는 즉시 쉬던 음악도 돌아옴). 문구는 B2의 Loc (2026-12-18) → 완료 (B2#3)
- [B3→B2] L1 상자 팝업의 **식구 카드**(`card.Recruit != null`): 그리기 도우미가 `RosterKit`에 있음 — 이름 `MemberDef.NameOf(card.Recruit)`, 별 `RosterKit.Stars(n)`/`StarsTip`, 버릇 `RosterKit.TraitName/TraitTip`, 태그+타고난 키워드 `RosterKit.TagWithInnate(tag)`/`TagTip`, 태그 색 `RosterKit.TagColor`(키워드 칩에도 쓰셔도 됨), 얼굴 `hero_<직업 키>`. 고르면 굴에 합류하고 "새 식구" 알림은 B3 `RosterNotices`가 냄(따로 안 띄워도 됨). 굴이 가득이면(`Game.BurrowFull`) 카드에 "굴이 가득 — 도토리로 바뀜" 한 줄 권장 (2026-12-18) → 닫음 (상자 팝업이 없어짐)

## 기록

### B2#1 L1 보스 상자 팝업 (2026-12-18) — 사용자 확인 대기
- **땅 위 상자**(`Game/LootChest.cs`): 상자가 기다리면 독 게시판 다리 사이 땅에 `chest_<0|1|2>_closed`(기다리는 수 1·2·3 → 띠 보통·은·금, 2개부터 숫자 표시), 카드가 펼쳐져 있으면 `_open`. 새 상자에 깡충, 기다리는 동안 6초마다 작게 깡충. 독 rect 안이라 클릭 통과 판정이 그대로 잡음. 누르면 팝업. `UiRoot.Build`에 한 줄 `[cross:B1]`(독에 컴포넌트 붙이기).
- **팝업**(`Game/LootPopup.cs`, 글자 크기 캔버스의 `PopupLayer`): C의 9-slice 나무·양피지(`ui_frame`·`ui_card`·`ui_button`)를 9장 이미지로 조립(`Game/LootArt.cs` — 모서리는 정수 픽셀, 변·가운데는 1픽셀 띠를 늘림: 렌더러·SpriteFactory 수정 불필요). 카드 3장: 등급 테두리+부위 아이콘+키워드 반짝임(4배), 이름(양피지용 등급색), 키워드마다 태그 배지·이름·설명, 전설 효과, **태그 미리보기**("불씨 2→4 · 켜짐 4: 불이 옆 적에게 번져요", 단계가 오르면 초록 띠 + "새 단계!" 깃발), 숫자, 고른 영웅 대비 비교, **누가 낄지 머리 줄**(고용된 영웅 + 가방, 기본은 `GearTab.BestFor`), "이걸로!". 주력 태그 카드에 "모으는 중" 깃발. 아래 줄: 원정대 태그(배지·개수·단계 ●○○, 호버로 단계 설명)와 "고르지 않은 카드는 광석이 돼요". 쥐 카드(F2)는 초상·별·성격·태그·"데려오기".
- 흐름: 고르면 다음 기다리는 상자가 바로 열림(남은 상자 수 표시), "나중에"/바깥 클릭/Esc는 카드를 탁자에 둔 채 닫힘(다시 열면 같은 카드). 판 높이는 가장 긴 카드에 맞춤(최대 800x470), 자리가 모자라면 숫자 줄 → 비교 줄 순으로 빠짐. 짧은 불투명 창(높이 < 300)은 압축 카드(그림·이름·키워드 이름·버튼, 자세한 건 툴팁).
- 갈무리 픽셀 글꼴(B1 B#38, 리베이스 중 들어옴) 대응: 카드 배치는 글자가 **실제로 받는 크기**(보통 크기에서 11→12)로 잼(`LootPopup.S`), 글자 폭 추정은 갈무리 기준(한글 1em·라틴 0.6em). 그림 단위는 글자 크기 캔버스(5⁄3배 등)에서 화면 정수 픽셀이 되게 맞춤(`LootArt.Snap`: 2 → 1.8 = 3px). Q4 게이트의 "off-grid"는 9-slice의 1픽셀 띠를 늘린 것(의도) — 띠는 빼고 세게 하려면 B1 render.py에서 `#` 이름(잘라 낸 조각) 제외.
- 이벤트: `ChestReady` → 깡충 + `RaiseAttention("chest")`(E가 가득일 때만 깜빡임) + 첫 상자/가득 찼을 때 알림, `ChestOffered` → 열린 판 갱신, `ChestOpened`(V=1, 넘쳐서 저절로) → 알림, `SynergyTierUp` → 초록 알림("불씨 시너지 2단계 — 4: …"). 고르면 "장비 → 영웅" 알림.
- 미리보기 `ChestDraft`(Scenarios.Menu.cs): 상자 없음→1개(힌트 알림·attention·독 안)→3개(금 상자·숫자·가득 알림)→열기(카드 3장 이름·키워드·주력 깃발·발밑 상자 뚜껑 열림)→다른 영웅 선택→고르기(그 영웅에게 장착·다음 상자 열림)→쥐 카드→나중에(같은 카드 유지)→쥐 데려오기→영어+아주 큰 글씨(화면 안)→짧은 불투명 창→넘침 알림→시너지 알림. 샷 `desk_clear_1920_chest_ground/_popup/_member/_popup_en_xl`, `41_chest_popup_short`. 시드 77·11·8041·16303·30000 예외 0, `render.py --strict` 0건. 테스트 125/125, 스텁 타입체크·project check·check_events 통과.
- 자기 검토(바탕화면 합성 샷 vs 참고작 기준 — Tiny Pasture 팝업 860×450, 게임 색 테두리 창 + 카드 격자; 이번 채팅엔 참고 스샷 첨부가 없어 benchmark.md 설명 기준):
  - 고친 것: ① 처음엔 카드 가운데가 비고 그림이 작았음(48px 테두리 안 24px 아이콘) → 아이템 그림 4배(96), 판 높이를 내용에 맞춤. ② 짧은 창에서 전부 겹침 → 압축 카드. ③ 깃발 두 개가 겹침 → 오른쪽부터 나란히. ④ 영어·아주 큰 글씨에서 태그 칩·비교 줄 넘침 → 폭 측정·줄 수 계산. ⑤ 상자가 이벤트를 두 번 받아 알림 중복(UI 재생성 뒤 남은 구독) → 파괴된 구독 해제.
  - 남은 아쉬움: (a) 카드 길이가 다르면 짧은 카드 가운데에 빈 띠(버튼 줄 맞춤을 우선), (b) 그림이 부위 아이콘 3종뿐이라 카드끼리 비슷함 — 장비별 그림은 C 요청 후보, (c) 여는 순간 연출 없음(뚜껑·카드 뒤집기·반짝임) — G2 손맛 때, (d) 메뉴 창(B1)은 아직 평면 보라 패널이라 나무·양피지 팝업과 결이 다름, 알림 띠도 어두운 사각(B1 R5·R6), (e) 땅 위 상자가 게시판 그늘에서 작게(약 45px) 보임 — 깡충으로 보완, 반짝이 신호는 B1 EdgeGlow 이유 추가가 필요.

### B2#2 종합 분석·실기 지적 반영 (review/analysis-fixes, 2026-12-25) — 사용자 확인 대기 [cross]
- **장비 그림**: 타일이 부위 아이콘 3종 대신 장비 이름마다 한 장(`LootArt.ItemIcon`, C의 `icon_item_<slot>_<n>` 19장). 빈 칸은 그대로 부위 아이콘.
- **상자 태그 줄**(주력 태그, 사용자 승인): 시너지 줄 아래 "상자 태그 [자동] + 태그 배지 6개". 고른 것은 초록, 자동일 땐 지금 주력 태그 배지만 밝게. 상자를 한 번 열었거나 키워드가 있을 때부터 보임. 툴팁 = 무슨 일이 생기는지 + 그 태그 단계.
- **설정에 빠져 있던 버튼(실기 P4·P1)**: 띠 길이(100/80/60/40%, 가운데 정렬 — 옮기기는 띠를 옆으로 끌기), 다른 모니터로(하나뿐이면 알림), 화면 공유에서 숨기기(지원하는 Windows에서만), 환경음 크기(0~10, 0 = 끔).
- 미리보기: `desk_clear_1920_gear_synergy`에 상자 태그 줄 검증(자동 → 돌 → 자동).

### B2 기록 탭 전리품 줄 (review/trophies, 2026-12-25) — 사용자 확인 대기 [cross]
- 도감 위에 "전리품 n/5   다음: 지역 N의 OO" 머리줄 + 다섯 칸(12px 그림 2배, 아래에 단계 I~V, 없는 것은 검은 그림자와 "???"). 올리면 이름·지금 효과·다음 단계가 있는 지역(없으면 어디서 얻는지).
- 목록 다시 그리기 조건에 전리품 합과 최고 바이옴을 넣음(얻은 직후 바로 보임).
- 미리보기 `06f_trophies`(툴팁 포함), `desk_clear_1920_trophy`(띠 위 알림·그림).
- 살림 맡기기 토글(2026-12-25, PR #194, 사용자 확인 대기): 마을 탭 머리 "자동 건설", 이주 탭 자동 이주 아래 "자동 재능"(잠김·켬·끔). 켜져 있으면 마을·재능 점 표시와 벽 힌트의 "사세요"는 안 뜸. 미리보기 `desk_clear_1920_house_*`. 찾은 것: 알림이 420단위보다 길면 말풍선 밖으로 나가는데 `render.py --strict`가 못 잡음(가짜 배치가 글자 폭을 그대로 줌). `auto_migrate_unlocked_on` 영어가 같은 문제일 것 → B1.

### B2#3 설정·장비·이주·기록 화면 정리 (stream/ui-menu-visual, 2026-12-25) — 사용자 확인 대기 [cross:B1]
- **설정**(`MenuSettings.cs`): 줄마다 왼쪽 이름·오른쪽 상태. 켬/끔 = 초록 스위치, 여러 값 = ◀ 값 ▶(줄을 누르면 다음 값), 소리 크기 = 10칸 막대(화살표는 0·10에서 멈춤), 동작(다른 모니터·도움말·세이브) = 나무 단추. "다른 창 볼 때" 둘은 소리 묶음으로. 새 줄: 보스전 음악 강화, 음악 쉬어 가기. 모든 줄에 호버 도움말.
- **2단 배치**(`MenuColumns.cs`): 폭 560 이상이면 2단, 좁으면 1단. 설정·이주(왼쪽 이주·가보·전통 / 오른쪽 재능)·기록(왼쪽 통계·전리품·도감 / 오른쪽 업적).
- **장비**(`LootGear.cs`, `Tabs.cs`에서 분리): 영웅 카드 2×2(얼굴+타일 3), 보관함 24칸 격자(▲ = 끼면 이득), 오른쪽 상세 카드(옵션·전설·키워드·비교, 영웅별 단추에 이득 숫자 = `EquipScore` 차이). 그림은 모두 화면 정수 배율.
- **맞춤·옵션 바꾸기·가보**: 상세 카드에서 직접. 바뀐 타일·옵션이 반짝이고 소리가 남. 가보는 이주 탭·이주 확인 창에도 보임, 돌아오면 알림. `check_events.py` KNOWN 4개 삭제.
- **마을**: 빈 터 팻말 뒤에 다 지은 건물이 흐리게.
- 미리보기: `PREVIEW_ONLY=menu`(몇 초), `PREVIEW_MENU_SWEEP=1`(5탭 × 한·영 × 글자 4단계). `FakeRuntime.ButtonText`/`ExpectButton` = 단추를 "이름: 값"으로 읽음.
- 남은 아쉬움: 키워드 2개짜리 전설은 상세 카드를 조금 굴려야 가보·분해가 보임. 이주 탭 가보 줄은 장비 탭으로만 보냄(거기서 바로 고르기는 없음).

### B2#4 화면 감사 반영 (stream/ui-menu-visual, 2026-12-25) — 사용자 확인 대기 [cross:A·E·B1]
- 고른 탭(UI-11): 밝은 나무 + 놋쇠 띠, 나머지는 어두운 나무(`ui_tab_on/off`). 미리보기에 대비 1.8:1 검사.
- 설정(UI-18·19): 왼쪽 소리·화면, 오른쪽 창·게임·데이터. 소리는 0·10에서 멈추고 꾹 누르면 이어짐, 우클릭 = 반대 방향. 긴 목록엔 스크롤 막대(`ScrollThumb`, 위치 표시만). 투명 모드에서 뜻 없는 "창 테두리"는 흐리게 + 이유.
- 창 크기·띠 길이(UI-20)를 한 줄로: 투명이면 띠 길이(실제 "60% · 1152px"), 불투명이면 창 크기.
- 알림 점(UI-21): `PanelView.BadgeReasons` — 탭·독 툴팁에 이유. 자동 이주가 켜져 있으면 도토리로는 점이 안 켜짐. 게시판 새 얼굴이면 원정대 점.
- 정수 배율(UI-22): 탭 아이콘·자원·장비 타일·태그·마을 그림. 마을 집은 34:30으로 눌리던 것을 제 비율로. 글자 "작게"에서만 마을의 작은 그림 3장이 1:1보다 작아 비정수.
- 자원 세 줄 툴팁(UI-30). 숫자 표기 고르기(`NumberFormat.Style`, `GameState.NumberStyle`, 세이브 `numStyle`; 기본 0 = 지금 그대로, 한국어 단위는 한국어일 때만).

### 2026-12-26 단골 주문서 카드 (`review/orders`, PR #196)
- 마을 탭 안내 줄 아래 `OrderCard.cs`: 쪽지 3장을 **가로로**(세로 3줄이면 건물 성장 그림 자리가 없어진다) + 도장 10칸. 낮은 창(1000x280)에서는 한 줄짜리 쪽지(바꾸기 버튼 없음). 샷 `desk_clear_1920_orders*`(한·영 x 글자 크기 4), `04b`·`04c`.

### B2#5 메뉴 골드·설정 탭 끝줄 (stream/ui-menu, 2026-12-26, 사용자 스크린샷)
- **메뉴 골드 = 독 골드**: `PanelView`가 매 프레임 `UiRoot.GoldShown`(공용 0.2초 값)을 읽는다(메뉴만 0.2초마다 읽으면 여전히 어긋남). 광석·도토리는 띠에 없고 열린 탭과 같은 프레임에 갱신돼 어긋날 곳이 없다. 미리보기 `GoldAgrees`: 90번 읽어 매번 같은지.
- **설정이 한 화면에**: 내보내기·가져오기를 한 줄로, 버전을 "데이터" 제목 줄로 옮기고, 그래도 넘치면 줄 높이를 최대 28%까지 낮춰 맞춤(`MenuColumns.Squeeze`, 제목 줄은 그대로). 더 짧은 창은 스크롤. 미리보기 `SettingsWhole`: Windows 전용 줄까지 켜고(`SettingsTab.ShowWindowsRows`) 한·영 × 글자 4단계, 짧은 창은 끝까지 내렸을 때.
- 단축키 안내(`keys_hint`)는 "캐릭터 배율" 줄 툴팁에. 옛 `set_worldzoom_hint`("↑/↓ 키로도")는 Ctrl이 필요해져 틀린 말이라 안 씀.

### B2#6 장비를 이주해도 유지 — 화면 몫, 정수 배율 (stream/ui-menu-2, 2026-12-26) — 사용자 확인 대기
- **이주**(`MenuKeeps.cs`): 이주 탭과 확인 창에 "함께 가요" 줄 — 입은 장비 그림 전부(최대 18), 보관함 개수, 받을 광석.
- **굴림**: 상세 카드 머리에 "굴림 잘 뜸" + 긴 막대, 수치 줄마다 얇은 막대. 가장 나쁨 0 ~ 가장 좋음 1을 다섯 단계 말과 색으로(`GearTab.RollOf`·`Quality`·`Grade`), 숫자는 안 씀. "수치는 최고 지역을 따라가요"는 이 줄 툴팁으로.
- **기다리는 장비**: 아직 고용 안 된 영웅(과 빈 자유 칸)의 장비를 흐리게, "기다리는 장비 — …" 줄 아래에.
- **시너지 띠는 빌드 기준**: `BuildTagCount`·`BuildTagTier`(고용 전 칸 포함)로 그리고, 아직 안 켜진 단계와 개수는 흐리게, 툴팁에 "(영웅이 오면 켜짐)".
- **넘침(QA2-12)**: 옵션·끼우기·다시 굴리기 글은 실제 글꼴 폭으로 재서 한 줄에(`GearTab.OneLine`: 12 → 9, 그래도 넘치면 다시 굴리기는 광석 그림 + 값만). 검사 장면은 14번 굴린 값 × 가장 긴 숫자 표기 × 한·영 × 4단계.
- **별 자리(장비 2단계)**: 타일 **오른쪽 아래**를 비움(▲는 왼쪽 아래로 옮김, 핀과 같은 구석이지만 보관함엔 핀이 없음). 상세 카드는 "굴림" 줄 바로 아래(`Quality` 행 뒤, `Main` 행 앞)에 별 줄을 넣으면 됨. `gear_follows_zone`은 굴림 줄 툴팁에 있음.
- 문구(QA2-09): 보관 등급 도움말, "이번 다락방에서 가장 멀리 간 지역", 이주 창에 "장비 수치는 새 다락방에서 다시 올라가요".
- **손 고정**: 타일 왼쪽 아래 핀, 상세 카드에 이유와 "자동으로 되돌리기"(풀면 다음에 더 좋은 것을 얻을 때부터 자동).
- **자유 칸**: 카드·끼우기 단추·비교가 모두 자리 기준(`Game.PartySlots`), 이름과 얼굴은 그 자리 식구 것. 단추의 짧은 이름은 영어에서 직업이 아니라 이름("Doto") — 같은 직업이 둘일 수 있어서.
- **가득 찬 보관함**: 개수가 금색 + "가득: 낮은 것부터 녹아요", 툴팁에 값어치 순서.
- **정수 배율(UI-22)**: 메뉴가 열린 채 글자 크기가 바뀌면 그림이 옛 배율로 남던 것이 대부분의 원인 → `PanelView.FitArt`가 다시 잼. 도감·전리품·도장은 크기를 덮어쓰던 것을 고침. 마을 집은 1:1보다 작게 그리지 않음: 낮은 카드는 여백까지 쓰고, 자라는 모습 3칸이 1:1로 안 들어가면(글자 "작게"+주문판, 짧은 창) 숨김.
- PLAT-09: `BadgeStates`는 배열 하나를 다시 쓰고 문자열을 안 만듦(이유 글은 툴팁을 열 때만).
- 미리보기: `GearStays`(여섯 자리, 가장 긴 이름·키워드, 한·영 × 4단계), `TextSizeLive`·`WholePixels`(정수 배율 아니면 실패).
- **남은 것**: 카드·탭·단추를 양피지·나무 틀로([B1→B2] 줄) — 만드는 곳이 B2 약 80곳 + B3 약 40곳, 어두운 판용 색 글자 약 90곳을 잉크색으로. 공용 도우미부터 하면 PR 2~3개. 원정대 탭의 태그 줄(`RosterKit.PartyTags`)은 아직 고용된 칸만 센다(B3).

### B2#7 장비의 별 — 화면 (stream/ui-menu-stars, 2026-12-27, gear의 `stream/gameplay-2a` 위) — 사용자 확인 대기 [cross:A,E]
- **식구의 별과 구분**: 식구 = 금색 별을 1~5개 늘어놓음(칸이 다섯 개로 고정). 장비 = **연한 하늘색 별 하나 + 숫자**, 타일 오른쪽 아래 어두운 칸(`GearTab.StarColor`·`StarMark`·`StarChip`). 전설 능력 ★(주황)·시너지 ★(초록)과도 색이 다름. 두 자리 수는 숫자만(▲와 겹치지 않게).
- **상세**: 굴림 줄 아래 별 N개 + 지금 지역 상한까지 빈 별 + "수치 ×N", 한 줄에 안 들어가면 "★ 14". 그 아래 흐리게 "지금 지역에서 나오는 별".
- **탭 머리**: "이 지역 별 ★2~★5 · 지역 N부터 ★6"(엔딩 전 마지막 바이옴은 "엔딩 뒤 ★6"). 기준은 떨어지는 곳 `S.Zone`.
- **알림**(`LootChest.cs`): `GearUpgraded` 60초에 한 줄(그 사이 가장 큰 것), "중요한 것만"은 ×1.5부터. 상자에서 나온 것이면 상자 줄 끝에 이득을 붙여 한 줄로. `BagOverflow`는 3분에 한 줄, 여럿이면 개수·광석 합. "중요한 것만"에서는 안 냄. `UiRoot`는 안 건드림.
- **다음에 녹을 칸**: 보관함이 가득이면 그 타일 왼쪽 위에 광석 그림(`Game.NextToMelt()`), 툴팁에 받을 광석.
- 끼우기 단추는 ▲/▼/=만(점수는 평생 최고 지역 기준이라 크기는 안 보여 줌), 가장 잘 맞는 영웅은 밝은 초록 단추. 실제 수치 차이는 "착용 대비" 줄.
- ▲·끼우기 이득은 `Game.SlotGain`, 분해 값은 `Game.SalvageValue`. 자동 장착의 까닭(`gear_auto_rule`: 주력 태그 두 배, 좋은 무기는 주로 때리는 영웅에게)은 상자 태그·끼우기 단추 툴팁에.
- 새 문구는 A 소유 `Loc.Gameplay.cs` 대신 `Loc.UiMenu.cs`에(키 이름은 기획서대로).
