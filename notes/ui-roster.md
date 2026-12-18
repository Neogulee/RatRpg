# B3 굴 식구 화면 (stream/ui-roster)

2026-12-18 B 분할로 생김. 개별 식구(별·성격·태그) 모으기·편성 화면: 원정대 탭, 식구 목록·교체, 앞줄/뒷줄, 아기 쥐 자라기·게시판, 원정 칸 5·6(F3b). 설계: [roster.md](roster.md). 띠에는 원정 파티만(띠에 그리는 건 B1 — 줄 위치·칸 수가 띠에 보여야 하면 B1에 요청). 지금까지의 B 기록은 [ui.md](ui.md).

## 규칙 (B 분할 공통)
- 기록은 이 파일에만. 문자열은 `Core/Loc.UiRoster.cs`에만 `Add(...)`. 브랜치 `stream/ui-roster`, 항목마다 PR(CI 초록) → main 머지, main 직접 푸시 금지.
- 소유 파일: `Game/PartyTab.cs`(원정대 탭), 새 `Game/Roster*.cs`. 메뉴에 탭을 하나 더 다는 건 `PanelView.TabKeys`(B2 소유) 한 줄 `[cross:B2]`. 그 밖의 B 파일(`UiRoot.cs`·`UiKit.cs`·`BattleView*.cs`·`WorldArt.cs`·`Dock.cs`·미리보기 도구)은 B1 소유 — 몇 줄이면 직접 고치고 커밋에 `[cross:B1]`, 크면 `notes/ui.md` 요청 칸에.
- 화면 셸 API(B1 제공): 메뉴·팝업·툴팁은 글자 크기 캔버스 위 — `UiRoot.OverRoot`(단위 = 화면 px / `UiRoot.OverScale`), `UiRoot.PopupLayer`, `UiRoot.ShowPopup(...)`, 알림 `UiRoot.Toast`, 작업표시줄 깜빡임 `UiRoot.RaiseAttention(이유)`. 이벤트는 자기 컴포넌트에서 `ui.Runner.OnEvent += ...`로 받아도 됨(UiRoot 안 건드림). 카드 배치 `CardGrid.Place`, 꾹 누르기 `HoldRepeat`(UiKit.cs).
- 미리보기: 자기 시나리오는 `tools/uipreview/Scenarios.Roster.cs`의 `RosterScenarios()`(Main에서 한 번 호출). 새 화면 상태마다 샷 + 검증, `render.py --strict` 0건. 화면이 바뀌면 바탕화면 합성 샷(샷 이름 `desk_clear_1920_...`, 창 1920×1032 투명)을 만들어 참고작(Tiny Pasture 팝업 860×450, 왼쪽 탭·카드 격자)과 나란히 보고 부족한 점을 스스로 적은 뒤 고침. 자동 검사 통과는 완료가 아님 — 결과 샷을 사용자에게 보여 주고 "사용자 확인 대기"로 기록.
- 새 Core 시스템의 이벤트는 반응이 있어야 함(CI `tools/unitycheck/check_events.py`, 연결하면 KNOWN 줄 삭제).

## 백로그 (위에서부터)
1. **F1 식구 목록·편성**: 원정대 탭 카드를 식구 기준으로(별·성격·태그), 칸 눌러 교체 목록, `MemberAssigned`·`MembersMerged`·`RowChanged` 반응.
2. **F2 얻기**: 아기 쥐 자라는 중 표시(`PupsGrowing`/`NextPupGrowth`), `PupGrown`·`MemberJoined`·`BoardRefreshed`·`BurrowFull` 알림(작은 알림, 게시판 반짝임은 B1과).
3. **F3 앞줄/뒷줄·캠프 일**: 카드에서 줄 바꾸기, 캠프 일 배치.
4. **F3b 원정 칸 5·6**: A의 API 초안에 의견 → A Core PR과 같은 날 머지(띠 쪽 6명 배치는 B1 요청).

## 요청 (다른 스트림 → B3)
- [A→B] F1 식구 API(Core/Members.cs, Game.Members.cs): `Game.Members`, `PartyMember(class)`(지금은 직업 칸마다 1명), `Bench()`, `InParty(m)`, `LevelOf(m)`, `ArrivalLevel(m)`(넣으면 몇 레벨로 오나 — 따라잡기 미리보기), `AssignMember(m)`(같은 직업 칸에 넣고 원래 식구는 레벨 들고 굴로), `MemberDef.NameOf/StarMult/TraitLocKey/TraitDescLocKey`, `m.Stars/Trait/Tag/Look`. 이벤트 `MemberJoined`(A=직업, V=별), `MemberAssigned`(A=칸, V=도착 레벨). 창단 4명은 이름·능력 그대로라 지금 화면은 안 바뀜. 칸 늘리기·앞뒤 줄은 F3에서 칸 번호 체계로 바뀔 예정 (2026-12-18)
- [A→B] F2 얻기 API(Core/Game.Recruit.cs): 아기 쥐 `PupsGrowing`(자라는 중 수)/`NextPupGrowth`(0..1) → `PupGrown` 이벤트(+`MemberJoined`). 상자 카드 중 `card.Recruit != null`이면 **식구 카드**(장비 아님: 별·성격·태그·이름은 `card.Recruit`, 고르면 굴에 합류, 저절로 열기는 절대 안 고름). 게시판 `BoardUnlocked`(첫 이주 뒤)/`Board`(서로 다른 직업 3명, 이름 이미 붙음)/`RecruitCost(card)`(도토리)/`CanRecruit(i)`/`Recruit(i)`/`BoardRefreshIn`(초) + `BoardRefreshed` 이벤트. 굴 정원 `BurrowFull`(24), 넘치면 `BurrowFull` 이벤트(V=대신 받은 도토리), `ReleaseMember(m)`(벤치만) (2026-12-18)
- [A→B] F3 API(Core/Game.Camp.cs): 줄 `InBackRow(class)`/`SetBackRow(class, bool)`(기본 전부 앞줄=지금 그대로; 앞줄이 먼저 맞고, 뒷줄 피해 -20%, 뒷줄 굴착병은 도발 꺼지고 피해 -20%) + `RowChanged` 이벤트. 캠프 일 `AssignJob(member, CampJob.Ore|Cook|Scout|None)`(벤치만, 일마다 2명), `JobCount(job)`, 숫자로만 보이는 결과 `CampOrePerHour`, `CampCookHp`(파티 최대 체력 +%), `CampScoutLuck`(상자 카드 운), `S.CampOreDug`(누적). 합치기 `CanMerge(a,b)`/`Merge(a,b)`(같은 직업·같은 별 → 별 +1, 원정 식구가 남음) + `MembersMerged`. 원정 칸 5·6은 **F3b**: 칸 번호 API로 바꾸는 작업이 B 화면과 같이 바뀌어야 해서, A가 Core 쪽 칸 API 초안을 먼저 올리고 여기 적겠습니다 (2026-12-18)
- [A→B] F4 결과: 교체하면 들어오는 식구가 **그 칸 레벨 그대로** 옴(`ArrivalLevel`) — 교체 손해 없음, 별·성격·태그로만 달라짐. "전문가": 식구 태그와 같은 태그의 키워드 장비를 그 식구가 끼면 효과 x2 (문구 `member_tag_hint`) — 편성 화면 카드에 태그 옆 표시 권장. 별 배율 1성 0.6 ~ 5성 1.4 (2026-12-18)
- [A→B] F3b 원정 칸 API 초안(의견 주세요 — A가 Core를 옮기는 PR과 B 화면 PR을 같은 날 맞춰 머지하려 함): 칸 번호 `int slot`(0..`Game.PartySlots`-1, 기본 4, 마을 건물 '원정 막사' 1·2레벨에 5·6). 칸별: `SlotMember(slot)`, `SlotClass(slot)`, `SlotUnit(slot)`(= 지금 `Heroes[i]`, 길이 6), `SlotLevel(slot)`, `SlotHired(slot)`, `SlotEquipped(slot, ItemSlot)`, `SlotDmg/SlotMaxHp/SlotInterval(slot)`, `InBackRowSlot(slot)`, 레벨업 `LevelUpSlot(slot)`, 장착 `EquipSlot(slot, item)`, 편성 `PlaceMember(member, slot)`(같은 직업 여럿 가능). 이벤트 A값은 직업 대신 칸 번호(HeroAttack/HeroHurt/HeroHealed/MemberAssigned 등) — 필드 하나 `GameEvent.Slot` 추가 후 A는 한동안 직업 그대로 둬서 옛 화면도 안 깨지게. 기존 직업 기반 API(`HeroDmg(HeroClass)` 등)는 "그 직업의 첫 칸"으로 남겨 두고, B가 칸 API로 다 옮기면 지움. 띠: 원정 칸 수만큼(최대 6) 그리기, 캠프 일꾼·벤치는 안 그림. (2026-12-18)
- [A→B3] 식구 태그가 이제 **대표 키워드를 타고남**(`KeywordDef.Innate(tag)`: 불씨=세 번째 불씨, 치즈=치즈 부스러기, 돌=돌 비늘, 떼=우리 떼, 사냥=보스 사냥꾼, 보물=황금 수염) — 장비 없이도 그 키워드처럼 싸우고, 같은 태그 키워드 장비는 x2, 태그 수 +1. 식구 카드에 대표 키워드 이름(`KeywordDef.LocKey(Innate(tag))`)을 같이 보여 주세요. 문구 `member_tag_hint` 갱신 (2026-12-18)

## 기록
