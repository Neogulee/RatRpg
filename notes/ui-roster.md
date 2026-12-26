# B3 굴 식구 화면 (stream/ui-roster)

2026-12-18 B 분할로 생김. 개별 식구(별·성격·태그) 모으기·편성 화면: 원정대 탭, 식구 목록·교체, 앞줄/뒷줄, 아기 쥐 자라기·게시판, 원정 칸 5·6(F3b). 설계: [roster.md](roster.md). 띠에는 원정 파티만(띠에 그리는 건 B1 — 줄 위치·칸 수가 띠에 보여야 하면 B1에 요청). 지금까지의 B 기록은 [ui.md](ui.md).

## 규칙 (B 분할 공통)
- 기록은 이 파일에만. 문자열은 `Core/Loc.UiRoster.cs`에만 `Add(...)`. 브랜치 `stream/ui-roster`, 항목마다 PR(CI 초록) → main 머지, main 직접 푸시 금지.
- 소유 파일: `Game/PartyTab.cs`(원정대 탭), 새 `Game/Roster*.cs`. 메뉴에 탭을 하나 더 다는 건 `PanelView.TabKeys`(B2 소유) 한 줄 `[cross:B2]`. 그 밖의 B 파일(`UiRoot.cs`·`UiKit.cs`·`BattleView*.cs`·`WorldArt.cs`·`Dock.cs`·미리보기 도구)은 B1 소유 — 몇 줄이면 직접 고치고 커밋에 `[cross:B1]`, 크면 `notes/ui.md` 요청 칸에.
- 화면 셸 API(B1 제공): 메뉴·팝업·툴팁은 글자 크기 캔버스 위 — `UiRoot.OverRoot`(단위 = 화면 px / `UiRoot.OverScale`), `UiRoot.PopupLayer`, `UiRoot.ShowPopup(...)`, 알림 `UiRoot.Toast`, 작업표시줄 깜빡임 `UiRoot.RaiseAttention(이유)`. 이벤트는 자기 컴포넌트에서 `ui.Runner.OnEvent += ...`로 받아도 됨(UiRoot 안 건드림). 카드 배치 `CardGrid.Place`, 꾹 누르기 `HoldRepeat`(UiKit.cs).
- 미리보기: 자기 시나리오는 `tools/uipreview/Scenarios.Roster.cs`의 `RosterScenarios()`(Main에서 한 번 호출). 새 화면 상태마다 샷 + 검증, `render.py --strict` 0건. 화면이 바뀌면 바탕화면 합성 샷(샷 이름 `desk_clear_1920_...`, 창 1920×1032 투명)을 만들어 참고작(Tiny Pasture 팝업 860×450, 왼쪽 탭·카드 격자)과 나란히 보고 부족한 점을 스스로 적은 뒤 고침. 자동 검사 통과는 완료가 아님 — 결과 샷을 사용자에게 보여 주고 "사용자 확인 대기"로 기록.
- 새 Core 시스템의 이벤트는 반응이 있어야 함(CI `tools/unitycheck/check_events.py`, 연결하면 KNOWN 줄 삭제).

## 백로그 (위에서부터)
1. ~~**F1 식구 목록·편성**~~ → 완료(F1 기록, 사용자 확인 대기): 원정대 탭 카드를 식구 기준으로(별·성격·태그), 칸 눌러 교체 목록, `MemberAssigned`·`MembersMerged`·`RowChanged` 반응.
2. ~~**F2 얻기**~~ → 완료(F2 기록, 사용자 확인 대기): 아기 쥐 자라는 중 표시(`PupsGrowing`/`NextPupGrowth`), `PupGrown`·`MemberJoined`·`BoardRefreshed`·`BurrowFull` 알림(작은 알림, 게시판 반짝임은 B1과).
3. ~~**F3 앞줄/뒷줄·캠프 일**~~ → 완료(F3 기록, 사용자 확인 대기): 카드에서 줄 바꾸기, 캠프 일 배치.
4. **F3b 원정 칸 5·6**: A의 API 초안에 의견 → A Core PR과 같은 날 머지(띠 쪽 6명 배치는 B1 요청). — 의견 보냄(gameplay.md 요청 칸 [B3→A], 2026-12-18), B1에 띠 쪽 미리 알림(ui.md [B3→B1] F3b). **A Core PR 대기**(A는 B2 L1·B3 F1 머지 뒤 시작 — F1은 머지됨, B2 L1 PR #161 열림).

## 요청 (다른 스트림 → B3)
- [컨셉→B3] 원정대 탭 초상화 뒤에 직업 포인트 색 판을 `[cross:B3]`으로 넣었다(#180, `PartyTab.cs`의 `Plate`·`PlateColors`). 어두운 카드 위에서 검은 머리·남색 옷이 묻혀서. 유지·다듬기는 B3 판단. (2026-12-25)
- [컨셉→B3] `Loc.UiRoster.cs`에 "굴"이 14줄 남음(예: "캠프 게시판: 굴을 찾는 쥐들"). `notes/concept.md` 3절 표대로 찻집 말로. 바꾼 뒤 글자 넘침 검사. (2026-12-25)
- [컨셉→B3] 새 영웅 그림이 장점이니 원정대 카드·게시판에서 캐릭터를 더 크게 보여 주는 구성 — 후보를 먼저 사용자에게. (2026-12-25)
- [B1→B3] 메뉴 창 틀·제목줄·툴팁·팝업이 C 나무·양피지 틀로 바뀜(B#43). 안쪽 카드·탭·버튼도 `UiKit.Frame(name, parent, "ui_card"|"ui_tab_on"|"ui_tab_off"|"ui_button", 2, 대체색)` + 글자 `UiKit.InkText`, 어두운 판용 색 글자는 `UiKit.OnParchment(rich)`로 맞춰 주세요(그림 없으면 대체색 단색) (2026-12-18)
- [A→B] F1 식구 API(Core/Members.cs, Game.Members.cs): `Game.Members`, `PartyMember(class)`(지금은 직업 칸마다 1명), `Bench()`, `InParty(m)`, `LevelOf(m)`, `ArrivalLevel(m)`(넣으면 몇 레벨로 오나 — 따라잡기 미리보기), `AssignMember(m)`(같은 직업 칸에 넣고 원래 식구는 레벨 들고 굴로), `MemberDef.NameOf/StarMult/TraitLocKey/TraitDescLocKey`, `m.Stars/Trait/Tag/Look`. 이벤트 `MemberJoined`(A=직업, V=별), `MemberAssigned`(A=칸, V=도착 레벨). 창단 4명은 이름·능력 그대로라 지금 화면은 안 바뀜. 칸 늘리기·앞뒤 줄은 F3에서 칸 번호 체계로 바뀔 예정 (2026-12-18)
- [A→B] F2 얻기 API(Core/Game.Recruit.cs): 아기 쥐 `PupsGrowing`(자라는 중 수)/`NextPupGrowth`(0..1) → `PupGrown` 이벤트(+`MemberJoined`). 상자 카드 중 `card.Recruit != null`이면 **식구 카드**(장비 아님: 별·성격·태그·이름은 `card.Recruit`, 고르면 굴에 합류, 저절로 열기는 절대 안 고름). 게시판 `BoardUnlocked`(첫 이주 뒤)/`Board`(서로 다른 직업 3명, 이름 이미 붙음)/`RecruitCost(card)`(도토리)/`CanRecruit(i)`/`Recruit(i)`/`BoardRefreshIn`(초) + `BoardRefreshed` 이벤트. 굴 정원 `BurrowFull`(24), 넘치면 `BurrowFull` 이벤트(V=대신 받은 도토리), `ReleaseMember(m)`(벤치만) (2026-12-18)
- [A→B] F3 API(Core/Game.Camp.cs): 줄 `InBackRow(class)`/`SetBackRow(class, bool)`(기본 전부 앞줄=지금 그대로; 앞줄이 먼저 맞고, 뒷줄 피해 -20%, 뒷줄 굴착병은 도발 꺼지고 피해 -20%) + `RowChanged` 이벤트. 캠프 일 `AssignJob(member, CampJob.Ore|Cook|Scout|None)`(벤치만, 일마다 2명), `JobCount(job)`, 숫자로만 보이는 결과 `CampOrePerHour`, `CampCookHp`(파티 최대 체력 +%), `CampScoutLuck`(상자 카드 운), `S.CampOreDug`(누적). 합치기 `CanMerge(a,b)`/`Merge(a,b)`(같은 직업·같은 별 → 별 +1, 원정 식구가 남음) + `MembersMerged`. 원정 칸 5·6은 **F3b**: 칸 번호 API로 바꾸는 작업이 B 화면과 같이 바뀌어야 해서, A가 Core 쪽 칸 API 초안을 먼저 올리고 여기 적겠습니다 (2026-12-18)
- [A→B] F4 결과: 교체하면 들어오는 식구가 **그 칸 레벨 그대로** 옴(`ArrivalLevel`) — 교체 손해 없음, 별·성격·태그로만 달라짐. "전문가": 식구 태그와 같은 태그의 키워드 장비를 그 식구가 끼면 효과 x2 (문구 `member_tag_hint`) — 편성 화면 카드에 태그 옆 표시 권장. 별 배율 1성 0.6 ~ 5성 1.4 (2026-12-18)
- [A→B] F3b 원정 칸 API 초안(의견 주세요 — A가 Core를 옮기는 PR과 B 화면 PR을 같은 날 맞춰 머지하려 함): 칸 번호 `int slot`(0..`Game.PartySlots`-1, 기본 4, 마을 건물 '원정 막사' 1·2레벨에 5·6). 칸별: `SlotMember(slot)`, `SlotClass(slot)`, `SlotUnit(slot)`(= 지금 `Heroes[i]`, 길이 6), `SlotLevel(slot)`, `SlotHired(slot)`, `SlotEquipped(slot, ItemSlot)`, `SlotDmg/SlotMaxHp/SlotInterval(slot)`, `InBackRowSlot(slot)`, 레벨업 `LevelUpSlot(slot)`, 장착 `EquipSlot(slot, item)`, 편성 `PlaceMember(member, slot)`(같은 직업 여럿 가능). 이벤트 A값은 직업 대신 칸 번호(HeroAttack/HeroHurt/HeroHealed/MemberAssigned 등) — 필드 하나 `GameEvent.Slot` 추가 후 A는 한동안 직업 그대로 둬서 옛 화면도 안 깨지게. 기존 직업 기반 API(`HeroDmg(HeroClass)` 등)는 "그 직업의 첫 칸"으로 남겨 두고, B가 칸 API로 다 옮기면 지움. 띠: 원정 칸 수만큼(최대 6) 그리기, 캠프 일꾼·벤치는 안 그림. (2026-12-18)
- [A→B3] 식구 태그가 이제 **대표 키워드를 타고남**(`KeywordDef.Innate(tag)`: 불씨=세 번째 불씨, 치즈=치즈 부스러기, 돌=돌 비늘, 떼=우리 떼, 사냥=보스 사냥꾼, 보물=황금 수염) — 장비 없이도 그 키워드처럼 싸우고, 같은 태그 키워드 장비는 x2, 태그 수 +1. 식구 카드에 대표 키워드 이름(`KeywordDef.LocKey(Innate(tag))`)을 같이 보여 주세요. 문구 `member_tag_hint` 갱신 (2026-12-18) → 완료 (F1 PR: 태그 칩·목록 줄·툴팁)
- [A→B3] **F3b 칸 API 확정**(F3b-1 PR, `Core/Game.Slots.cs`; 칸 수는 다음 PR에서 6까지): 칸 0~3 = 직업 자리(그 직업만, 늘 있음), 4·5 = 자유 칸(아무 직업, 빌 수 있음). 읽기 `PartySlots`, `Game.IsHomeSlot(slot)`, `SlotMember(slot)`(null = 빈 칸), `SlotClass/SlotUnit/SlotLevel/SlotHired/SlotEmpty/SlotUnlocked(slot)`, `SlotEquipped(slot, ItemSlot)`, `SlotDmg/SlotMaxHp/SlotInterval/SlotCrit(slot)`, `SlotOf(member)`(-1 = 쉬는 중). 훈련 `SlotCost(slot, L)`, `SlotLevelCostN(slot, n)`, `CanLevelSlot`, `LevelUpSlot(slot)`, `LevelUpManySlot(slot, n)`. 편성 `CanPlace/PlaceMember(member, slot)`, `ArrivalLevel(member, slot)`, `CanUnassignSlot/UnassignSlot(slot)`(자유 칸만), `CanSwapSlots/SwapSlots(a, b)`(식구·레벨만 이동, 장비·모자·줄은 칸에 남음), `EquipSlot(slot, item)`. 설정 `InBackRowSlot/SetBackRowSlot`, `SlotHat/SetSlotHat`, `SlotAutoOn/SetSlotAuto`. `SlotBuffActive(slot)`: 직업 버프는 그 직업 최고 레벨 한 명만. 이벤트는 `e.Slot`(-1 = 없음), `e.A`는 직업. 자유 칸을 비우면 `MemberAssigned`(V=0, S=""). 할 일: `PartyTab`을 칸 기준으로(6칸, 빈 칸 카드 "식구 보내기", 겹친 버프 흐리게). (2026-12-25)
- [C→B3] `Loc.UiRoster.cs`의 굴·캠프 줄을 찻집 말로 바꾸면 `sim/Tests/ContentTests.cs` `Text_KeepsTheTeahousePremise`의 예외 `roster_`를 지워 주세요(되돌아옴 방지 테스트). C가 쓴 말: 굴(쉬는 곳) → 찻집 / the teahouse, 캠프 게시판 → 찻집 게시판, 가게 = shop, 다락방 = attic(이사 가는 곳만). README는 그냥 "게시판"이라고 적어 둠. (2026-12-25)
- [A→B3] **F3b 원정 식탁**(F3b-2 PR, 이 화면과 같은 날 머지): 마을 건물이지만 `BuildingType`이 아님 → 따로 카드 하나. `TableUnlocked`(첫 이주 뒤), `TableLevel`/`TableMaxLevel`(2), `TableUpgradeCost`(광석, 끝까지 지으면 0), `CanUpgradeTable()`/`UpgradeTable()`. 문구 `table_name`·`table_desc`·`table_max`·`slot_opened`. 자리가 열리면 `SlotUnlocked`(A = Slot = 새 칸 4 또는 5, V = 단계) → 빈 칸 카드 반짝 + 알림(연결하면 check_events KNOWN 줄 삭제). 새 자리는 **비어 있고 게임이 대신 채우지 않으므로** "식구 보내기"가 꼭 필요. 합류 레벨은 `ArrivalLevel(member, slot)`. 카드를 원정대 탭과 마을 탭 중 어디에 둘지는 B3·B2가 정하면 됨(제안: 원정대 탭 다섯째 자리에 잠긴 칸으로). (2026-12-25)

## 기록

### F1 식구 목록·편성 (2026-12-18) — 사용자 확인 대기
- 원정대 탭 카드를 식구 기준으로: 이름은 `MemberDef.NameOf`, 레벨 줄 옆에 별(★ 금색 + ☆ 흐림), 버튼 바로 위 빈 줄에 버릇·태그·뒷줄 칩(태그 칩은 "◆ 돌 · 돌 비늘" — A13b 타고난 대표 키워드 `KeywordDef.Innate`, 툴팁에 키워드 설명 + `member_tag_hint`). 능력치가 그 줄까지 내려와야 할 만큼 카드가 낮으면 칩은 별 옆으로. 칩 폭은 글자 길이로, 카드 밖으로 넘칠 칩은 숨기고 이름 툴팁에 전부 있음. 위에 머리줄 "굴 식구 n/24 · 쉬는 식구 n"과 "파티 태그 ◆불씨 1 ◆치즈 1".
- 카드 왼쪽 아래(초상화 밑) **바꾸기 n** 버튼(같은 직업 쉬는 식구 수) → 탭 자리를 덮는 바꾸기 목록(`RosterPicker`): 맨 위 지금 칸 식구(원정 중), 아래 쉬는 같은 직업 식구 별·레벨 순. 줄마다 별·레벨(훈련 전이면 "새내기")·버릇·태그, **태그 변화 미리보기**("(◆불씨 0→1 · ◆돌 1→0)"), **보내기 + "합류하면 Lv.N"**(`ArrivalLevel`), 같은 별이면 **합치기 ★+1**(툴팁에 규칙). 목록이 열리면 카드는 숨김(밑에 깔려 못 누르는 버튼 방지).
- 반응: `MemberAssigned` → 그 칸 카드가 1.2초 따뜻하게 빛났다 돌아옴 + 웃는 얼굴 + 목록 닫힘. `MembersMerged` → 빛남 + "○○: 별 4개가 됐어요!" 알림, 목록은 열린 채 다시 그림. `RowChanged` → 뒷줄 칩(줄 바꾸기 버튼은 F3). 소리는 D가 `Sfx`에서 이벤트로 직접 냄(중복 안 내게 탭에서는 소리 안 냄). check_events KNOWN의 세 줄은 main에서 이미 빠짐.
- 짧은 메뉴(옛 300px 창, 카드 <170): 머리줄·칩 없이 이름 줄에 "★4", 바꾸기는 "↔ n"(초상화 밑), 정보는 이름 툴팁.
- 미리보기 `Scenarios.Roster.cs`: 굴을 비우고 식구 4명 넣어 시작(끝나면 원래대로), 샷 `desk_clear_1920_roster_{party,picker,merge_tip,sent,empty,party_en,picker_en,party_xl,picker_xl}`. 검증: 머리줄·칩·별·바꾸기 수, 태그 칩 툴팁, 목록 후보 수·합치기 버튼 수·합류 레벨·새내기·태그 변화, 합치기(별 +1, 레벨 그대로, 알림, 목록 유지·다시 그림, 4성끼리만 남음), 보내기(칸 교체, 레벨 손해 없음, 목록 닫힘, 빛남 후 원래 색), 뒷줄 칩, 빈 목록 문구, 닫기, 최대 글자 크기에서 칩이 카드 안. 시드 3개 + 77에서 render --strict 0건.
- **바탕화면 합성 샷 비교(참고작 이미지는 이 채팅에 첨부되지 않아 benchmark.md 7절 설명 기준)**, 고치기 전에 적은 부족한 점과 처리:
  1. 칩이 처음엔 이름 밑 한 줄을 따로 차지 → 큰 글자에서 능력치 줄이 넘침. → 별은 레벨 줄 옆, 피해·체력은 한 줄. 그다음 타고난 키워드까지 붙자 칩이 레벨 줄에서 넘쳐 → 카드 가운데 빈 자리(버튼 위)를 칩 줄로 씀.
  2. 바꾸기 버튼이 이름 오른쪽 → 영어 긴 이름("Lulu the Ember Mage")이 줄바꿈. → 초상화 밑으로.
  3. 빛남 색이 너무 밝아 흐린 글자 대비 2.6:1 → 어두운 갈색으로.
  4. 새 식구 "Lv.0" 이 고장처럼 보임 → "새내기".
  5. 최대 글자 크기에서 태그 칩이 카드 밖으로 잘림 → 넘칠 칩은 숨김(툴팁에 있음) + 검사 추가.
  6. B1의 Galmuri 픽셀 글꼴(B#38)이 들어온 뒤 다시 봄: 별(★)이 따로 놓인 글자라 레벨 글자와 기준선이 어긋남 → 별을 이름 글자(레벨 줄) 안으로. 칩 폭 어림을 픽셀 글꼴 기준(라틴 0.62em)으로, 칩 글자는 한 줄 고정. 목록은 좁으면(큰 글자) 버튼이 아랫줄로 내려가고 글이 폭 전체를 씀.
  7. 남은 부족한 점(이번에 못 고침): ① 식구 얼굴이 직업마다 다 같음 — Tiny Pasture처럼 "모으는 맛"은 개체가 달라 보여야 나옴. C F1(외형 조합 `Member.Look`)이 들어오면 카드·목록 초상화에 바로 붙일 것(지금은 `hero_<직업>`). ② 카드 가운데(능력치 아래~버튼 위)가 비어 있음 — 쉬는 식구 얼굴 줄을 넣어 봤지만 보통 글자 크기에서 자리가 모자라(캔버스 단위 카드 높이 ~190) 뺌. 장비 칸(B2 G4)이나 F3 캠프 일이 들어올 자리로 둠. ③ 목록 초상화가 1배(42×49)라 카드(2배)보다 작음 — 줄 높이 66에 2배는 안 들어감. ④ 별은 글자(★)라 픽셀 아트가 아님 — C F2 별 아이콘이 오면 교체. ⑤ 최대 글자 크기에선 카드가 낮아 태그·버릇 칩이 자주 숨음(이름 툴팁엔 있음) — 칩 두 줄 흐름 또는 C `icon_tag_*` 아이콘만 쓰는 짧은 칩 검토.

### F2 얻기 — 아기 쥐·게시판·알림·내보내기 (2026-12-18) — 사용자 확인 대기
- 원정대 탭 머리줄: "굴 식구 n/24 · 쉬는 식구 n · **아기 쥐 2 자라는 중 40%**"(초록, 툴팁에 설명), 오른쪽 끝 **게시판 n** 버튼(첫 이주 전엔 잠김 + 툴팁, `BoardRefreshed` 뒤 열어 볼 때까지 따뜻한 금색).
- **캠프 게시판**(`RosterBoard`, 탭 자리를 덮음): 새 얼굴까지 남은 시간, 쥐마다 카드(얼굴 2배·이름·별·버릇+설명·태그+타고난 키워드), **데려오기 / 도토리 N**(모자라면 "도토리 부족", 굴이 가득이면 "굴이 가득"·꺼짐), 아래 줄 가진 도토리와 "데려온 쥐는 새내기로 굴에서 쉼", 가득일 땐 빨간 줄 "바꾸기 목록에서 내보내면 자리가 나요". 넓으면 3장 나란히, 좁으면 세로.
- **내보내기**: 바꾸기 목록의 쉬는 식구 줄마다(확인 팝업 "굴을 떠나면 다시 돌아오지 않아요" → `ReleaseMember`).
- **알림**(`RosterNotices`, UiRoot 오브젝트에 붙음 — 메뉴가 닫혀 있어도, `UiRoot.Init` 한 줄 [cross:B1]): 새 식구 "새 식구: 이름 ★n"(게시판·상자 카드), 아기 쥐가 자라면 "아기 쥐가 자라 굴 식구가 됐어요: 이름 ★n"(`MemberJoined` 뒤 같은 프레임의 `PupGrown`을 보고 한 줄로), 게시판 "캠프 게시판에 새 얼굴 3"(평범 알림 — '알림 적게'면 숨김), 굴이 가득 "새 식구 대신 도토리 +N …"(중요). check_events KNOWN에서 `PupGrown`·`BoardRefreshed`·`BurrowFull` 삭제 [cross:E].
- 목록 줄 배치 고침: 넓을 땐 글 왼쪽·버튼 오른쪽(줄 72), 좁을 땐(큰 글자) 버튼이 아랫줄. 문턱이 높아 보통 글자에서도 좁은 배치가 되던 것을 낮춤(B1 메뉴 폭이 줄어든 뒤 발견).
- 미리보기 `RosterRecruit()`: 샷 `desk_clear_1920_roster_{pups_board_news,board,board_en,board_full,release_popup,pup_grown}`. 검증: 머리줄 아기 쥐 %, 첫 이주 전 게시판 잠김, 새로 고침 → 3명·알림·버튼 수·소식 표시, 열면 소식 꺼짐·카드 수, 도토리 0이면 데려오기 꺼짐·"도토리 부족", 데려오기 → 식구 +1·도토리 줄어듦·"새 식구" 알림·카드 다시 그림, 가득 → 게시판 줄·"굴이 가득", 아기 쥐가 자랄 때 가득 → "도토리" 알림, 내보내기 확인 팝업 → 식구 -1, 빈자리에 아기 쥐가 자라면 "아기 쥐가 자라" 알림(그냥 "새 식구" 아님). render --strict 0건.
- 다른 스트림에: B1에 게시판 소품 반짝임(ui.md 요청), B2에 상자 식구 카드 그리기 도우미 안내(ui-menu.md 요청).
- **합성 샷 비교(참고작 이미지 없음 — benchmark.md 7절 기준)로 적은 부족한 점**: ① 게시판 카드 가운데가 비어 있음(버릇 한 줄뿐인 쥐) — 태그 없는 쥐가 대부분이라 생김. 쥐별 한마디(C 대사)나 "데려오면 이 칸 태그 0→1" 미리보기를 넣을 자리. ② 아기 쥐는 글자(%)뿐 — Tiny Pasture식이면 작은 요람/진행 막대 그림이 맞음(C 소재 필요). ③ 도토리 비용이 글자 — `prop_acorn` 아이콘을 붙이면 좋음(다음에). ④ 짧은 메뉴(카드 <170)에선 머리줄이 없어 게시판 버튼도 없음 — 그 크기에서 게시판을 쓸 길이 없음(옛 300px 창 한정).

### F3 앞줄/뒷줄·캠프 일 (2026-12-18) — 사용자 확인 대기
- **줄 바꾸기**: 큰 카드 초상화 밑, 바꾸기 버튼 위에 "앞줄 ▸ / ◂ 뒷줄" 버튼(앞줄 갈색, 뒷줄 푸른색) → `SetBackRow`, 툴팁에 규칙(앞줄 먼저 맞음, 뒷줄 받는 피해 -20%, 굴착병 뒷줄이면 도발 꺼짐·주는 피해 -20%, 겁쟁이 뒷줄 -25%). 버튼이 안 들어가는 작은 카드에서는 F1의 "뒷줄" 칩이 그대로. `RowChanged`로 카드 반짝. 띠에서 줄이 어떻게 보일지는 F3b 때 B1에 같이 요청(칸 순서 규칙과 묶어서).
- **캠프 일**(`RosterCamp`, 머리줄 "캠프 일 / 캠프 n" 버튼 → 탭 자리를 덮음): 위에 일 상자 3개(광석 캐기·요리·정찰 — 아이콘, n/2명, 결과 숫자 `CampOrePerHour`/누적 `CampOreDug`·`CampCookHp`·`CampScoutLuck`, 툴팁 설명), 아래 쉬는 식구마다 [쉬기·광석·요리·정찰] 버튼(맡은 일 초록, 쉬기 보라, 다 찬 일은 어둡고 꺼짐). 부지런한 쥐는 "부지런 +50%" 금색. 일꾼이 있으면 머리줄 버튼 초록 "캠프 n". 원정에 보내면 일이 끝나는 것(Core)도 확인.
- 머리줄이 버튼 둘로 좁아져 파티 태그 글이 넘침 → "파티 태그" 낱말을 빼고(툴팁으로), 그래도 좁으면 "◆2 ◆1"(태그 색)로 줄임. 태그가 없으면 아무것도 안 씀.
- 미리보기 `RosterCampAndRows()`: 샷 `desk_clear_1920_roster_{rows,camp,camp_en}`. 검증: 줄 버튼 앞→뒤→앞(상태·글자), 줄 툴팁, 캠프 열기·줄 수, 광석 2명 차면 세 번째 쥐 광석 꺼짐, 요리 배정, 결과 숫자 표시, 2/2 표시, 부지런 강조, 쉬기로 자리 남, 머리줄 일꾼 수, 원정에 보내면 일 끝·수 줄어듦. render --strict 0건.
- 합성 샷 비교로 적은 부족한 점: ① 일 버튼이 처음엔 글자처럼 보여(배경과 같은 색) 버튼인지 모름, 쉬기가 꺼진 것처럼 보임 → 고침(기본 버튼색, 고른 것만 밝게). ② 캠프 일꾼이 띠에 안 보이는 건 사용자 조건대로지만, 그래서 "일하고 있다"는 느낌이 숫자뿐 — 광석이 쌓일 때 독 간판 광석 숫자가 살짝 반짝이는 정도는 괜찮을 듯(B1·C와 상의 거리). ③ 정찰 효과 "+0.25"가 무슨 단위인지 안 와닿음 — A에 표시용 문구(예: "희귀 카드 확률 +n%") 요청 거리. ④ 줄 버튼 화살표(▸ 앞으로)는 띠에서 원정대가 오른쪽으로 가니 맞지만, 띠에 줄 차이가 안 보이면 의미가 약함 → F3b와 함께 B1 요청.

### F5 식구마다 다른 얼굴 (review/analysis-fixes, 2026-12-25) — 사용자 확인 대기 [cross]
- 같은 직업 식구가 전부 같은 얼굴이던 것(분석 지적): `Core/MemberLook`이 `Member.Look`에서 털 6 · 머리 7 · 눈 4색을 골라 직업 그림의 팔레트만 바꿈(새 그림 저장 없음). 창립 넷(NameIndex < 0)은 그린 그대로, 조합이 우연히 창립 영웅과 같아지면 털색을 바꿈.
- 쓰는 곳: 원정대 카드 초상화·띠 위 영웅(`PartyTab.HeroFrame(..., member)`), 식구 고르기·캠프 일·게시판(`PartyTab.MemberFace`). 칸의 식구가 바뀌면 프레임을 다시 읽음(`MemberShown`).
- 게시판에서 본 얼굴 그대로 들어옴(Core가 `Look`을 넘김). 이름 16 → 48개(C).

### 미리보기 흔들림 두 건: 합치기 알림(시드 8754)·데려오기(시드 24586) (2026-12-25)
- 증상: main CI 실행 835 `merge toast: expected to see …`, 실행 829 `roster: hire did not add a member`.
- **F3b-1(#186)의 회귀가 아님**: 시드 8754는 #186 전 커밋 fe6c025(#185까지)에서도 같은 자리에서 실패. 99dc536은 그 전에 다른 검사(엔딩 만세, #185가 고친 것)에서 멈춰 비교 불가. 실행 829도 #186 전 커밋(99dc536)의 실패다.
- 원인(시나리오): 원정대 검사를 하는 동안 메뉴 뒤에서 전투가 계속 돌았다. ① 알림은 셋까지 뜨고 가장 오래된 것이 1.6초(`UiRoot.ToastMinRead`)를 채워야 다음이 나오는데 합치기 알림을 0.4초 뒤에 봄 ② 식구 수를 데려오기 0.8초 뒤에 "정확히 +1"로 비교 — 그 사이 보스 상자에서 다른 식구가 합류해 +2(99dc536에서 진단 출력으로 확인: 4→6, 데려온 쥐는 정상 합류).
- 고침(`Scenarios.Roster.cs`만): 검사 동안 전투를 멈춤(`RosterHoldFight`), 상자 열쇠를 비움, 시작할 때 남은 알림·대기열을 치움(`RosterCalm`), 알림 검사는 차례를 최대 3초 기다림(`ExpectNotice`), 데려오기는 누른 순간의 수를 따로 비교. 게임 코드는 그대로.

### UI-22 얼굴·초상화 정수 배율 (stream/ui-roster-visual, 2026-12-25) — 사용자 확인 대기
- 글자 크기 캔버스는 x1·x5/3·x2·x2.5라 "2배 초상화"가 화면에서 3.33배·5배로 그려져 픽셀 굵기가 들쭉날쭉했다. `RosterKit.ArtScale(위치, 원하는 단위)`가 그림 한 픽셀이 화면 정수 픽셀이 되는 배율을 돌려준다(보통 글자: 초상화 3배, 목록 얼굴 2배, 아주 크게: 5배·3배). 카드·게시판·가게 일(일 아이콘 포함)·바꾸기 목록이 이 크기를 기준으로 배치.
- 같이 고친 것: **큰 글자(2배)에서 머리줄이 사라져 게시판·가게 일을 열 길이 없던 것** — 카드가 120보다 낮을 때만 머리줄을 뺀다(예전 170). 그 크기의 카드는 별·버릇 칩이 한 줄을 갖고, 파티 버프가 있는 직업은 "다음 각성" 줄 대신 버프를 보인다(각성은 레벨업 툴팁에 있음). 영어 "Front row/Back row"는 단추를 넘쳐 "Front/Back".
- 미리보기: `RosterTextSizes` — 한·영 × 글자 4단계 × 화면 4개(카드·게시판·가게 일·바꾸기)에서 얼굴·모자·아이콘 배율이 정수인지 검사, 영어 가장 작은·큰 글자는 샷 8장. `ROSTER_ALL_SIZES=1`이면 32장 전부(전부 렌더해 넘침 0 확인).

### UI-28 게시판 알림·바꾸기·레벨업 줄 (stream/ui-roster-visual, 2026-12-26) — 사용자 확인 대기
- 게시판에 새 얼굴이 오면 메뉴 원정대 탭 점과 띠 독의 원정대 아이콘 "!"가 켜지고, 게시판을 열면 꺼진다(`PanelView.BadgeStates` 한 줄 [cross:B2]). 세이브를 불러오거나 새로 시작하면 지난 소식을 지운다(`RosterNotices.OnReset`).
- "↔ 0" 없앰: 쉬는 같은 직업 식구가 없으면 바꾸기 단추를 숨기고 앞줄/뒷줄 단추가 그 자리로. 좁은 카드도 "바꾸기 n".
- 레벨업 줄: [레벨업 | ×최대 +n | 자동]. 자동 훈련 중인 영웅은 "자동 훈련 중" 단추 하나로 접힘(누르면 꺼지고 레벨업 줄이 나옴). **자동 훈련은 지역 3부터 기본으로 켜지므로 대부분의 시간에 접힌 모습이 보인다** — 사용자 확인 거리.
- 단추에는 밝은 윗선·어두운 아랫선(`RosterKit.Raised`), 읽기만 하는 칩은 더 어둡고 납작하게.
- 찾은 버그: `UiKit`이 글자 400개를 만들 때마다 기억한 아이콘을 **처음 만든 배율**로 되돌려, 초상화가 판 안에서 작아지고 모자가 머리 위로 떴다(전에도 있던 문제). 원정대 화면 얼굴은 `UiKit.Icon(..., track: false)`로 뺐고, `PlaceAt`으로 크기를 다시 준 다른 화면 아이콘은 B1 요청 칸에.
- 미리보기: 탭·독 점 켜짐/꺼짐, 리셋, ×최대가 정확히 +7, 접힘/펼침, "↔ 0" 없음, 글자 450개 뒤에도 초상화가 판을 채움. 샷 `roster_{dock_news,level_max}`.
- 머리줄이 좁으면(영어 큰 글자) 아기 쥐 글을 짧게("pups 2 · 40%"), 그래도 좁으면 툴팁에만.

### 찻집 문구 (stream/ui-roster-visual, 2026-12-26) — 사용자 확인 대기
- `Loc.UiRoster.cs`의 굴·캠프 문구를 찻집·가게로(한·영, 키 그대로): 캠프 게시판 → 가게 게시판(Shop board), 굴이 가득 → 찻집이 가득, 캠프 n → 가게 일 n(Jobs n). 대조표는 PR #204 본문. "광석 캐기"는 광석 이름을 그대로 두기로 해서 유지.
- 남은 일: #187의 테스트 `Text_KeepsTheTeahousePremise` 예외 목록에서 `roster_*` 빼기 — #187과 이 PR이 둘 다 머지된 뒤.

### UI-29 새로 고침 비용 (stream/ui-roster, 2026-12-26) — 화면 변화 없음
- 쉬는 식구 수는 새로 고침마다 한 번만 센다(`CountBench`, 전에는 `Bench()` 새 리스트 5번). 바꾸기·가게 일·게시판은 "바뀐 게 있나"를 문자열 대신 숫자 하나(`RosterKit.Sig`)로 비교하고, 바뀌었을 때만 정렬한다.
- 식구 24명일 때 새로 고침 한 번의 할당(가짜 런타임, .NET 값): 카드 20.3KB → 17.3KB, 바꾸기 목록 추가분 4256 → 128B, 가게 일 추가분 9408 → 4248B. 남은 카드 17KB는 카드 글자를 매번 만드는 몫.
- 검사 `RosterRefreshCost`: 바뀐 게 없을 때 바꾸기 목록이 1000B를 넘으면 실패. 뒷줄 칩 검사는 0.2초(탭 새로 고침 주기와 같아 아슬아슬함) → 0.4초.

### F3b 원정 식탁·자유 칸 화면 (stream/gameplay-f3b, 2026-12-25) — 사용자 확인 대기 [cross:A,B1,B2,D]
- **식탁**(`RosterTable`, 머리줄 "식탁 n/2" 버튼 → 탭 자리를 덮음, 게시판·가게 일과 같은 방식): 여섯 자리가 상 뒤에 앉은 그대로(식구 얼굴·Lv, 빈자리 "+" 누르면 식구 고르기, 잠긴 자리는 "n단계") + 단계·다음에 열리는 자리·광석 값·부족분·[짓기/올리기]. 첫 이주 전엔 "첫 이주 뒤에 지을 수 있어요". 광석이 모이면 버튼이 노랗게. 마을 탭 대신 원정대 탭에 둔 이유: 식탁이 바꾸는 것이 원정대 자리이고, 지은 뒤 바로 옆에서 식구를 앉힘.
- **6칸**: 식탁 0단계면 카드 2x2 그대로(초상화 2배 유지), 1단계부터 3x2(초상화 1배, 이름·Lv·별, 수치, 직업 효과). 빈자리 카드 "식구 보내기" + 쉬는 식구 수·합류 레벨, 잠긴 자리 카드 "원정 식탁 n단계에서 열림" → 식탁 보기. 카드가 좁아 안 들어가는 줄(다음 각성, 태그 칩)은 이름 툴팁에. 같은 직업이 둘이면 효과가 안 들어가는 쪽은 회색 한 줄(`SlotBuffActive`).
- **고르기 목록**(`RosterPicker`)은 직업이 아니라 칸 기준: 자유 칸은 모든 직업, 원정 중인 식구와는 "자리 바꾸기", 자유 칸의 지금 식구에게 "쉬게 하기".
- 반응: `SlotUnlocked` → 알림 `slot_opened` + 새 카드 반짝 + 합류 소리(D 재사용), 원정대 탭·독의 점은 광석이 모였거나 빈자리가 있고 쉬는 식구가 있으면 켜짐(`PanelView.BadgeStates`). check_events KNOWN 줄 삭제.
- 미리보기 `RosterSeats()`: 샷 `desk_clear_1920_{table_*,seats_*}`, 띠 `desk_clear_{1920,1280,1000}_strip_six`.
- **남은 것**: 장비 탭(B2)은 아직 직업 네 줄뿐 — 자유 칸 장비는 자동 장착만(요청은 ui-menu.md). 머리줄이 없는 옛 300px 창에서는 식탁을 처음 지을 길이 없음(게시판과 같은 한계).
