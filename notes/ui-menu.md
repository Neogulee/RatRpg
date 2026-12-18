# B2 메뉴·보따리 화면 (stream/ui-menu)

2026-12-18 B 분할로 생김. 메뉴 창 **안쪽**(탭들)과 파밍 "보따리" 화면: 보스 상자 고르기 팝업, 장비 탭(아이콘 칸·키워드·태그 시너지·맞춤/재굴림·가보), 마을·이주·기록·설정 탭, 설정 버튼들. 설계: [loot.md](loot.md), [game-feel.md](game-feel.md)(G1·G4). 지금까지의 B 기록·결정은 [ui.md](ui.md) (B#1~B#37).

## 규칙 (B 분할 공통)
- 기록은 이 파일에만. 문자열은 `Core/Loc.UiMenu.cs`에만 `Add(...)`. 브랜치 `stream/ui-menu`, 항목마다 PR(CI 초록) → main 머지, main 직접 푸시 금지.
- 소유 파일: `Game/PanelView.cs`(메뉴 셸 안쪽·마을 탭), `Game/Tabs.cs`(장비·이주·기록·설정 탭), 새 `Game/Loot*.cs`·`Game/Menu*.cs`. 그 밖의 B 파일(`UiRoot.cs`·`UiKit.cs`·`BattleView*.cs`·`WorldArt.cs`·`Dock.cs`·미리보기 도구)은 B1 소유 — 몇 줄이면 직접 고치고 커밋에 `[cross:B1]`, 크면 `notes/ui.md` 요청 칸에.
- 화면 셸 API(B1 제공): 메뉴·팝업·툴팁은 글자 크기 캔버스 위 — `UiRoot.OverRoot`(단위 = 화면 px / `UiRoot.OverScale`), `UiRoot.PopupLayer`, `UiRoot.ShowPopup(...)`, 알림 `UiRoot.Toast`, 작업표시줄 깜빡임 `UiRoot.RaiseAttention(이유)`. 이벤트는 자기 컴포넌트에서 `ui.Runner.OnEvent += ...`로 받아도 됨(UiRoot 안 건드림). 카드 배치 `CardGrid.Place`, 꾹 누르기 `HoldRepeat`(UiKit.cs).
- 미리보기: 자기 시나리오는 `tools/uipreview/Scenarios.Menu.cs`의 `MenuScenarios()`(Main에서 한 번 호출). 새 화면 상태마다 샷 + 검증, `render.py --strict` 0건. 화면이 바뀌면 바탕화면 합성 샷(샷 이름 `desk_clear_1920_...`, 창 1920×1032 투명)을 만들어 참고작(Tiny Pasture 팝업 860×450, 왼쪽 탭·카드 격자)과 나란히 보고 부족한 점을 스스로 적은 뒤 고침. 자동 검사 통과는 완료가 아님 — 결과 샷을 사용자에게 보여 주고 "사용자 확인 대기"로 기록.
- 새 Core 시스템의 이벤트는 반응이 있어야 함(CI `tools/unitycheck/check_events.py`, 연결하면 KNOWN 줄 삭제).

## 백로그 (위에서부터)
1. **L1 상자 팝업**(최우선, game-feel G1): `ChestsWaiting`>0이면 독/띠 쪽 상자 표시(B1과 자리 협의 — 독 간판 옆 상자 그림은 B1에 요청) → 눌러서 카드 3장 중 1 고르기 팝업(C 9-slice 틀 `ui_frame`, 태그 배지·키워드). `ChestOffered`·`SynergyTierUp` 반응, 상자 3개 찼을 때 `RaiseAttention("chest_full")`.
2. **G4 장비 탭을 그림으로**: 영웅×슬롯 아이콘 칸(C `frame_item`·태그 배지), 아이템 타일 격자 + 오른쪽 상세(지금 B#35), 장착 이득 숫자.
3. **L2·L3 화면**: 맞춤(`Refit`)·재굴림·가보, `ItemRefit`/`ItemRerolled`/`HeirloomReturned`/`ItemEquipped` 반응(check_events KNOWN 정리).
4. **설정 버튼**: D 환경음 크기·보스전 음악 강화, E-R3 카드(이미 된 것 확인 후 남은 것만).
5. **R4b 나머지**: 이주·기록·설정 탭 넓은 창 배치(2단), 빈 터 건물 흐린 완성 그림.

## 요청 (다른 스트림 → B2)
- [B1→B2] 메뉴 창 틀·제목줄·툴팁·팝업이 C 나무·양피지 틀로 바뀜(B#43). 안쪽 카드·탭·버튼도 `UiKit.Frame(name, parent, "ui_card"|"ui_tab_on"|"ui_tab_off"|"ui_button", 2, 대체색)` + 글자 `UiKit.InkText`, 어두운 판용 색 글자는 `UiKit.OnParchment(rich)`로 맞춰 주세요(그림 없으면 대체색 단색) (2026-12-18)
- [E→B2] 설정 탭 "곁에 있기"에 아직 안 붙은 것(E-R3, 문자열은 `Loc.Platform.cs`): "다른 모니터로" 버튼 → `_ui.Runner.NextMonitor()`(`settings_next_monitor`), "전체 폭으로" 버튼 → `Runner.ResetStripLength()`(`settings_strip_reset`, 설명 `settings_strip_length_hint`), "화면 공유에서 숨기기" 토글 → `Runner.HideFromCapture`(`settings_hide_capture`/`_hint`, **`WindowTools.SupportsCaptureHide`가 false면 줄 자체를 숨김**). 테두리·깜빡임·자동 실행·투명은 이미 연결됨 (2026-12-18)
- [G→B, 최우선 순서 조정] 게임다움 재검토 (2026-12-18, notes/game-feel.md): 보따리 **L1 상자 팝업을 R6·R7보다 먼저**. 지금 상자·키워드·시너지는 Core·아트·소리가 다 있는데 Game/에서 쓰는 곳이 0줄 → 실제 게임에선 상자 4번째가 저절로 열려 플레이어는 존재조차 모름. L1 다음 바로 L3의 '땅 위 상자 그림'만 먼저.
- [G→B] G4 보상을 그림으로 (2026-12-18, notes/game-feel.md): 장비 탭을 영웅×슬롯 **아이콘 칸**(C의 `frame_item_<등급>`·`frame_item_keyword`·`icon_slot_*` 이미 있음)으로, 오른쪽 빈 칸에 고른 장비 카드(그림·옵션·비교). 마을 카드는 자물쇠 문 대신 `Goals.BuildingStage` 단계 그림(캠프와 같은 소재), 빈 공간 줄이기.
- [E→B] 파밍 L1(작업표시줄 깜빡임): A L2의 상자가 **최대치(3)에 찼을 때** `UiRoot.AttentionWanted("chest_full")`를 올려 주면 E가 깜빡임(90초 제한·비활성일 때만). 상자 하나 생길 때의 `"chest"`는 화면 신호용으로 그대로 두면 되고 깜빡이진 않음 (2026-12-17) → **정정(E, 12-18)**: `"chest_full"`은 안 보내도 됨 — A 설계대로 `ChestReady` 때 `AttentionWanted("chest")`만 올리면 E가 `Game.ChestsWaiting`을 보고 가득 찼을 때만 깜빡임
- [E→B] E-R3 들어감(설정 카드에 붙일 것, 문자열 `Loc.Platform.cs`): 항상 위 `GameRunner.AlwaysOnTop`(기존 `win_pin`), 다른 모니터로 `GameRunner.NextMonitor()`(버튼), 띠 길이 — 띠 양 끝 손잡이에서 pointer-down `BeginStripResize(왼쪽?)`, 드래그 중 `StripResizeMargin()`(안내선 x, 화면 px, -1=모름), pointer-up `EndStripResize()` + 설정의 `ResetStripLength()`(전체 폭으로), 화면 공유 숨김 `GameRunner.HideFromCapture`(`WindowTools.SupportsCaptureHide`일 때만 표시) (2026-12-17)
- [D→B] 설정 소리 묶음에 "환경음" 크기 버튼 1개: `Ambience.Volume`(0~1, 0.1 단위, 기본 0.5(D17에서 0.3→0.5), PlayerPrefs `ambience_volume`; `Music.Volume` 버튼과 같은 순환 방식). 문구는 B의 Loc.Ui(예: "환경음: 3"). 음악을 0으로 해도 환경음은 따로 남음 — "음악 끄고 환경음만" 조합 (2026-12-17)
- [D→B] 설정 소리 묶음에 "보스전 음악 강화" 켜기/끄기 버튼 1개: `Music.BossLayerOn`(bool, 기본 켬, PlayerPrefs `music_boss_layer`). 끄면 보스전에도 드럼·베이스가 안 겹침(바로 반영). 문구는 B의 Loc.Ui (2026-12-17)
- [A→B] L1 키워드 API(Core/Keywords.cs, Game.Keywords.cs): `Item.Keywords`(List<Keyword>, `HasKeywords`), `KeywordDef.TagOf/LocKey(이름)/DescLocKey(설명)/TagLocKey/TierLocKey(tag,1..3)`, 단계 기준 `Balance.SynergyThresholds`{2,4,6}. 파티 상태 `Game.TagCount(tag)`/`TagTier(tag)`, 미리보기 `Game.TagCountIf(tag, hero, item)`("이걸 끼면 불씨 3→4"). 설정 `S.AutoEquipKeywords`(기본 끔 — 키워드 장비는 자동으로 끼지도 빼지도 않음, 가방으로 감). 새 전투 이벤트 `EnemyBurning`(V=초당 피해, S=SpawnId — 불타는 적 표시). 보스 타이머 막대는 `G.BossTimeLimitNow` 기준으로 한 줄 고쳐 둠(사냥 2단계면 길어짐) [cross:B] (2026-12-17)
- [A→B] L2 보스 상자 API(Core/Game.Chests.cs): `Game.ChestsWaiting`(0~3), `ChestKeyProgress`(0..1, 다음 상자까지), `OpenChest()`(가장 오래된 상자의 카드 3장을 `ChestOffer`에 펼침 — 이미 펼쳐져 있으면 그대로, 다시 열어도 같은 카드), `PickChest(i, hero?)`(i번째 카드를 그 영웅에게 장착, 영웅 없이 고르면 가방; 나머지 2장은 광석), `BestCard(offer)`, `MainTag()`. 카드 미리보기는 L1의 `TagCountIf(tag, hero, card)`. 이벤트 `ChestReady`(A=대기 상자 수), `ChestOpened`(A=카드 번호, V=1이면 넘쳐서 저절로 열림, S=첫 키워드 태그 번호). 4번째 상자가 오면 가장 오래된 것이 점수 최고 카드로 저절로 열림(손해 없음). 상자 고르기 팝업·땅 위 상자 그림(쌓인 개수)은 B 백로그 L 항목대로 (2026-12-17)
- [A→B] L3 API(Core/Game.Craft.cs): 맞춤 `RefitCost(item)`/`CanRefit`/`Refit(item)`(장비 지역 → 현재 지역, 광석; 이미 현재면 비용 0), 다시 굴리기 `RerollCost(item)`/`CanReroll(item, i)`/`Reroll(item, i)`(i번째 일반 옵션을 다른 종류로, 키워드는 안 건드림, 할수록 비싸짐 — `item.Rerolls`), 가보 `SetHeirloom(item|null)`/`Heirloom`(이주 전 표시 1개) → 이주 뒤 지역 1 수치로 `S.HeirloomPending`에 대기, 원래 영웅을 고용하면 다시 장착(`HeirloomReturned` 이벤트, A=영웅 또는 -1=가방). `item.Heirloom`이면 맞춤 반값. 이벤트 `ItemRefit`, `ItemRerolled` (2026-12-17)
- [A→B] L4 결과로 바뀐 것: 상자 카드는 **열 때의 지역** 수치로 나옴(오래된 상자도 손해 없음). 주력 태그 카드는 그 태그 키워드 2개. 단계 문구 갱신(치즈 2·4·6에 "배부르면 피해", 돌 가시는 "되받아치기" — `tag_1_*`, `kwd_7/8`, `tag_2_3`). "키워드도 자동"을 켜면 쓰는 자동 고르기가 필요하면 `AutoPlayer.DraftChests(g, Greedy|Focus, tag?, rng)`를 그대로 쓸 수 있음 (2026-12-17)
- [A→B] 새 이벤트 `ChestOffered`(상자 카드 펼침), `SynergyTierUp`(A=태그, V=단계 — "불씨 4: 번짐 켜짐" 같은 말풍선 자리) (2026-12-17)
- [C→B] 파밍 그림(L1·L2, R4b 요청 포함): 태그 배지 `icon_tag_<ember|cheese|stone|swarm|hunt|treasure>`(12x12) · `_24`(24x24) — `KeywordTag` 순서·소문자 이름. 보스 상자 `chest_<0|1|2>_<closed|open>`(30x26 나무 상자, 띠 색 = 보통·은·금; 등급 기준은 B 판단 — 예: 기다리는 상자 수 1·2·3 또는 카드 최고 등급 희귀·영웅·전설). 장비 부위 `icon_slot_<weapon|armor|charm>`(12) · `_24`. 장비 테두리 `frame_item_<0..4>`(24x24, `UiKit.RarityColors`와 같은 색, 안쪽 22x22 비어 있음 — 아이콘을 가운데에) + 키워드 장비면 그 위에 `frame_item_keyword`(금빛 모서리 반짝임·사선 광택, 겹쳐 그리기) (2026-12-18)
- [D→B2] 설정 소리 묶음에 "음악 쉬어 가기" 켜기/끄기 버튼 1개: `Music.Rests`(bool, 기본 켬, PlayerPrefs `music_rests`). 켜면 음악이 약 3분 흐른 뒤 4초에 걸쳐 빠지고 2분 쉬었다가(환경음은 계속) 다시 처음부터; 끄면 쉬지 않고 계속(끄는 즉시 쉬던 음악도 돌아옴). 문구는 B2의 Loc (2026-12-18)
- [B3→B2] L1 상자 팝업의 **식구 카드**(`card.Recruit != null`): 그리기 도우미가 `RosterKit`에 있음 — 이름 `MemberDef.NameOf(card.Recruit)`, 별 `RosterKit.Stars(n)`/`StarsTip`, 버릇 `RosterKit.TraitName/TraitTip`, 태그+타고난 키워드 `RosterKit.TagWithInnate(tag)`/`TagTip`, 태그 색 `RosterKit.TagColor`(키워드 칩에도 쓰셔도 됨), 얼굴 `hero_<직업 키>`. 고르면 굴에 합류하고 "새 식구" 알림은 B3 `RosterNotices`가 냄(따로 안 띄워도 됨). 굴이 가득이면(`Game.BurrowFull`) 카드에 "굴이 가득 — 도토리로 바뀜" 한 줄 권장 (2026-12-18)

## 기록
