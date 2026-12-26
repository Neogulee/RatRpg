# 남은 분석 항목 확인·분류 (leftovers, 2026-12-26)

- 대상: `notes/handoff-1226.md` 4번 "분석에서 남은 것" 전부, 2·3번 중 코드로 확인되는 사실, `origin/stream/ui-next`의 main에 없는 커밋 4개.
- 기준: main `c6ffce5`(**#213 머지 뒤**). 확인은 `e08ab0a`에서 했고, 작업 중(12-26 19:32)에 #213이 머지돼 main을 받은 뒤 그 PR이 고친 파일(`UiRoot.cs`, `Scenarios.Strip.cs`, `Scenarios.Ui.cs`)의 줄 번호와 해당 항목을 다시 봤다. 브랜치 `review/analysis-1226`. **코드는 고치지 않았다**(이 문서만 커밋).
- 방법: 보고서 원문(`notes/analysis-1225/`)의 항목을 읽고 지금 main 코드에서 파일·줄로 다시 확인. 돌려 본 것은 넷뿐이다: 문화권 15개 작은 재현(CORE-18), 전멸 판정 탐침(CORE-19)과 문구 한 줄 찍기(N-1) — 둘 다 sim을 레포 밖 `/tmp`에 복사해 임시 테스트로(빌드 20초 두 번, 실행 2초 미만), 번호 대조(`git log --all` + 스트림 기록). 그 밖은 코드 읽기와 레포에 올라가 있는 `docs/preview/*.png` 보기다.
- **실제 Unity·Windows에서는 아무것도 확인하지 못했다**(이 환경에 Unity 없음). 전체 `balance`·전체 미리보기 렌더도 돌리지 않았다(CPU는 밸런스 작업 우선).
- 표기: **고쳐짐**(근거 커밋·파일:줄) / **아직 있음**(코드 근거 파일:줄) / **일부** / **사용자 결정**. 심각도 P0 못 씀 · P1 누구나 바로 봄 · P2 자주 거슬림 · P3 다듬기.
- #213 = 다른 채팅이 연 PR(`stream/ui-menu-free`, "메뉴를 화면 기준으로 세움"). **12-26 19:32에 머지됐다 — 이제 막힌 것은 없다.** 그 PR이 고친 파일: `UiRoot.cs`, `Scenarios.Strip.cs`, `Scenarios.Ui.cs`, `notes/ui.md`, `notes/real-unity-checklist.md`. 아래 "#213" 칸은 "이 파일을 고쳐야 하므로 `c6ffce5` 이후의 main에서 시작해야 하는 일"이라는 뜻으로 읽으면 된다(그 전에 딴 브랜치는 rebase부터).

## 0. 한눈에

인수인계 4번 표의 25줄(번호 35개)과 3번의 CORE-05·15를 하나씩 봤다.

| 결과 | 항목 |
|---|---|
| **고쳐짐**(이번에 확인) | UI-19(순환 단추 — P1이던 것), PLAT-21(끌기 중 탐색기 호출), UI-08의 창 단추, UI-38의 제목·얼굴 배율, PLAT-18의 한 번에 교체, PLAT-22의 복원 직후 확인 |
| 고쳐짐(표에 이미 적힌 것 재확인) | UI-14, UI-15, UI-32, PLAT-26·27, TEST-01·02·05·08·09·10·11 |
| **아직 있음 — P2** | **UI-37 적이 독 건물 밑으로**(1000px 띠는 기본 줌에서 늘, 1280px 띠는 이름 있는 보스의 둘째 졸개와 줌 5·6에서, 1920px도 줌 6이면 보스의 둘째 졸개) |
| 아직 있음 — P3 | CORE-16, CORE-18(영향 없음 확인), CORE-19 전멸 판정(원문은 재현 안 됨 → 이번에 재현), UI-10, UI-17 뒤쪽 절반, UI-31, UI-35(=PLAT-11), UI-38의 "상자 카드 운 +0.00"·빈 카드, UI-39, PLAT-09 일부, PLAT-10, PLAT-18 초기화 백업, PLAT-22 재적용 제한 |
| 사용자 결정 | CORE-05, CORE-15(둘 다 장비 유지 작업에 묶임), UI-36(숫자 표기 기본값), PLAT-17(시계 조작) |
| 조치할 것 없음 | PLAT-28(관찰), QA-05(사용자: 상관없음), PLAT-06(기각) |
| **표에 없던 것(새로 보탬)** | **N-1 `skill_unlocked` 문구 키가 두 번 — 영웅이 Lv 10·50이 될 때마다 틀린 알림(P2)**, DES-04~11(an-design의 문제 번호 — 기록에 DES-01만 나옴), 그 밖 7건(2절) |

P0·P1로 남은 것은 없다. P2는 둘(UI-37, N-1)이고 기록에 "남김"으로 적혀 있는 PLAT-15(저장 실패가 화면에 안 보임)가 같은 급이다.

### 스트림별 "지금 고칠 것" (위에서부터, 에이전트 지시에 그대로 붙일 수 있게)

**B1 (띠·세계·셸)**
1. **UI-37** 짧은 띠(와 1920px·줌 6)에서 적·피해 숫자가 독 건물 뒤로 들어감 — `BattleView.cs:447-452`(`FittingZoom`), `:508`(`SceneOffset`), `:290-297`(`SlotX`). 크기 M. 1312px 장면(`Scenarios.Strip.cs`)의 원정대 자리도 72px 옮겨지므로 그 파일의 검사·샷을 같이 봐야 한다(#213이 머지됐으니 지금 시작해도 된다). 같은 PR에 검사 T1(3절).
2. **UI-05** 투명 모드에서 Lv·광폭화 글자 외곽선 두 겹 — `BattleView.cs:160`, `:270`. S. 검사 T2.
3. **UI-10** 빈 체력 막대가 땅에 묻힘 — `BattleView.cs:263`, `:340`; 표지판 숫자 `WorldArt.cs:365`. S. 검사 T6.
4. **UI-31** 후광 4장을 매 프레임 다시 맞춤 — `SpriteHalo.cs:33-52`. S.
5. UI-08 남은 것: 독 탭 칸 28×28 고정 — `Dock.cs:142`. S.
6. UI-39 툴팁이 자기 카드를 덮음 — `UiRoot.cs:544-552`. S~M. (#213 파일)
7. 기록(`notes/ui.md` 맨 위 "다음 후보")에 남아 있는 것 중 `UiRoot.cs` 몫(#213 파일): UI-23 팝업 Esc·Enter(`:573`), UI-34 메뉴 열림 저장(`:403-404`), UI-27 긴 알림 문구(`:667`), PLAT-20 Windows 배율(`:28`).
8. 미리보기 검사 보태기(3절 T3·T4·T5·T9·T10) — `render.py`, 새 시나리오 파일.
9. #213의 기록이 남긴 것(`notes/ui.md` B#52 끝줄): `PREVIEW_ONLY=strip`이 시드 1·8041에서 "the sitting frame is never shown"(`Scenarios.Ui.cs:1139`)으로 멈춤 — "main도 같음, 원인 미조사". 8041은 CI 고정 시드인데 #213의 PR CI(UI 미리보기 잡)는 초록이었다 = 전체 실행에서는 안 걸리고 `PREVIEW_ONLY=strip`으로 그 묶음만 돌릴 때의 일로 보인다. 이번에 돌려 보지 않았다.

**B2 (메뉴·보따리)** — 표 항목 중 B2 몫은 다 고쳐졌다. 장비 유지 작업의 화면 몫(가보 고르기·맞춤 단추 걷어내기)이 먼저다.
1. PLAT-09: `PanelView.BadgeStates`가 0.2~0.25초마다 배열 2개 — `PanelView.cs:193-230`. P3, S.
2. 설정 탭 두 단의 맨 아랫줄이 반쯤 잘려 보임(QA 화면 지적 4, `docs/preview/07_tab_settings.png`) — P3, S.

**B3 (찻집 식구)**
1. **UI-38** "정찰 — 상자 카드 운 +0.00" — `RosterCamp.cs:80`, `Loc.UiRoster.cs:78`. 단위가 없고 "카드"는 12-18에 없어진 말. P3, S.
2. UI-38 게시판 카드 가운데 3분의 1이 빔 — `RosterBoard.cs`(`docs/preview/desk_dark_clear_1920_roster_board.png`). P3, S~M.

**C (콘텐츠·문구)**
1. **N-1** `Loc.cs:61`과 `:103`에 `skill_unlocked`가 두 번 — 뒤엣것(옛 화면을 가리키는 문장)이 이김. `:103` 한 줄 삭제. P2, S. `Loc.cs`는 공용이라 `[cross]`. #213 파일 아님(부르는 쪽 `UiRoot.cs:771`은 그대로).
2. 제목·"이사/이주"·광석 이름 — 사용자 결정(4절 표에 파일·줄).

**A (게임플레이·밸런스)** — 전부 장비 유지 작업이 `Balance.cs`·`Game.Items.cs`·`Game.Craft.cs`를 놓은 뒤에.
1. **CORE-19** 전멸 판정이 한두 틱 늦음(이번에 재현: 실기 틱 3.9%, 리포트·오프라인 틱 14~15%의 전멸) — `Game.Simulation.cs:631`의 `return` → `break`. P3, S. 결과가 틱 하나만큼 달라지므로 `RealTick_PlaysExactlyAsBefore` 지문과 리포트를 다시 뽑아야 한다 → **다음 밸런스 재측정에 끼워 넣을 것**.
2. **CORE-16** 주석·문서 — `DESIGN.md:45`, `Balance.cs:40·134·137·139·147·214·261`, `Keywords.cs:35`. P3, S(동작 변화 없음).
3. N-1의 재발 방지 테스트 `Loc_BaseTable_HasNoDuplicateKeys`(`sim/Tests/FormatAndLocTests.cs`). S.
4. **DES-11** `reports/sensitivity.md`가 12-18 것(없어진 지표 `build_diversity`·`focus_vs_greedy`가 남음) — 장비 밸런스가 끝난 뒤 `sensitivity` 한 번. S(실행 시간만).
5. CORE-18 문화권 — `StartsWith("elite:")` 4곳에 `StringComparison.Ordinal`, 이벤트 `S` 칸의 `ToString()`에 불변 문화권. P3, S. 영향이 없다는 것을 확인했으므로 맨 뒤.
6. CORE-15: 장비 유지 작업이 가보·맞춤을 없애면 `AutoPlayer.KeepFavorites`(`sim/Runner.cs:426`)도 다시 굴리기만 남기기 — 그 에이전트가 같이 한다.
7. 설계 거리(L, 장비 몫 키우기와 같이 볼 것): DES-04 지원 영웅의 타격 몫 0~1%, DES-05 첫 전통 기울기, DES-06 가게 일이 진행에 없음.

**D (오디오)**
1. PLAT-09: 처치·타격마다 키 문자열을 새로 만듦 — `Sfx.cs:220`(`"kill" + _killStep`), `:403`(`"hit:" + biome`). P3, S.
2. PLAT-10: 곡·환경음이 바뀔 때마다 1.4~1.9MB 배열을 새로 — `Music.cs:367·407·635·670`. P3, M. 급하지 않음.

**E (플랫폼·CI)**
1. **UI-17 뒤쪽 절반 / PLAT-09**: 투명 모드에서 1초마다 `FindObjectsByType<Graphic>` — `TransparentUi.cs:39` ← `GameRunner.cs:858`. P3, S.
2. PLAT-09: 이벤트가 있는 틱마다 `Game.Events.ToArray()` — `GameRunner.cs:723`. P3, S.
3. PLAT-18: 데이터 초기화가 백업까지 바로 다 지움 — `SaveFiles.cs:234-243`, `GameRunner.cs:762-771`. `save.before-reset.json` 하나 남기기. P3, S.
4. PLAT-22: 자동 재적용 제한의 쉬는 시간 60초 → 10초 — `GameRunner.cs:816`. P3, S.
5. 기록(`notes/platform.md:282`·`:28`)에 "남긴 것"으로 적혀 있고 아직 그대로인 것: **PLAT-15 저장이 계속 실패해도 화면에 안 보임**(P2, `SaveFiles.cs:260 FailuresInARow`는 준비돼 있고 쓰는 곳이 없음), PLAT-23의 "더 새 버전 세이브" 팝업, PLAT-05 오디오 장치 변경 로그, PLAT-13 스크립트 몫 계측.

### #213이 고친 파일에 닿는 것 (#213은 머지됨 — 전부 지금 시작할 수 있다, `c6ffce5` 이후의 main에서)
| 항목 | 고칠 파일 | 왜 |
|---|---|---|
| UI-39 툴팁 자리 | `UiRoot.cs:533-556` | 직접 |
| UI-23·UI-34·UI-27, PLAT-20 | `UiRoot.cs` | 직접(기록에 남은 것) |
| PLAT-09의 `new Vector3[4]` | `UiRoot.cs:300`, `:545` | 직접 |
| UI-37 적 자리 | `BattleView.cs` | 직접은 아님. 1312px 장면의 원정대도 72px 왼쪽으로 가서 `Scenarios.Strip.cs`의 검사·샷이 바뀔 수 있음 |
| 미리보기 검사 T7·T12, "알림 적게" 검사 되돌리기 | `Scenarios.Ui.cs`, `Scenarios.Strip.cs` | 직접. 나머지 검사는 `render.py`·새 파일로 |
| 실기 확인 줄 보태기 | `notes/real-unity-checklist.md` | UI-37·N-1을 고치면 확인 줄이 필요 |

참고: #213은 **UI-12(메뉴가 띠를 가림)를 일부러 되돌렸다** — 사용자 12-26 "전투 화면을 옮기면 UI가 따라 움직인다" → 메뉴는 화면 기준으로 서고 띠와 겹쳐도 된다(겹치면 메뉴가 위). 한 번도 안 옮긴 메뉴만 열 때 띠 옆에서 열린다(`UiRoot.MenuHome`). 그러니 "메뉴가 띠를 덮는다"는 다시 지적으로 올리지 말 것.

### 사용자가 정해야 할 것 (이번에 확인된 선택지)
| 무엇 | 선택지 | 기본값(묻지 않으면) |
|---|---|---|
| PLAT-17 시계를 앞으로 돌려 오프라인 보상 되풀이 받기 | (a) 그대로 둠 (b) `MaxSeenUnix`를 저장해 본 적 있는 가장 늦은 시각부터만 셈 — 시계가 잠깐 미래였던 사람은 그 시각까지 보상이 없음, 세이브 칸 +1 (c) b에 "하루 넘게 어긋나면 지금 시각으로 다시 맞춤" | (a). 혼자 하는 게임이고 음수 시간은 이미 안전하다 |
| UI-36 숫자 표기 기본값 | 글자(지금) / 지수 / 한국어 단위(한국어일 때만) — 고르기는 #192로 들어감 | 글자 그대로 |
| CORE-05 자동 장착이 시너지 단계를 내리지 않게 | 규칙 1(단계를 내리는 교체 거부) 넣기 / 그대로 | 장비 유지 작업의 결정에 따름. 지금 코드에는 없다(`Game.Items.cs:58-73`) |
| 제목 | 지금 네 가지가 섞여 있다(4절) | 임시 "다락방 원정대" 유지 |
| "이사"와 "이주" | 문구 4곳만 "이사", 38곳은 "이주"(4절) | 그대로 |

---

## 1. 인수인계 표 항목별

### an-core

**CORE-16 · 문서·주석과 다른 수치 · 아직 있음 · P3**(플레이어에게는 안 보임, 다음에 수치를 만지는 사람이 틀린 값을 믿게 됨)
- `DESIGN.md:45` "유산 도토리 계산(세제곱근)" ↔ `Balance.cs:239` `AcornExponent = 0.5`(제곱근). 같은 줄 "보유 도토리당 피해·골드 +%" ↔ `Balance.cs:241` `AcornGoldBonus = 0.0`.
- `Balance.cs:139` `StoneScalePct = 0.06 // -4%`, `:147` `SwarmPackPct = 0.06 // +8%`, `:134` `CheeseTierHealMult = 0.5 // +30%`, `:137` `CheeseWellFedAt`의 주석은 치즈 3단계 설명, `:40` `ZoneBossExtraPerTenZones`(이름 보스는 12지역마다: `Defs.cs:104`), `Keywords.cs:35` "below a third"(`Balance.cs:155` `HuntExecuteAt = 0.4`).
- 이번에 더 찾은 것: `Balance.cs:214` `CampOrePerHour // x1.15/zone` ↔ 실제 식은 선형 `1 + 0.15 × (지역 − 1)`(`Game.Camp.cs:89`, an-design DES-06이 짚은 것). `Balance.cs:261` 살림 해금 주석 "at 2: 7 %" ↔ 지금 리포트 9.9%(`reports/latest.md:44`).
- 어디서도 안 부르는 공개 멤버: `CanLevel`(sim만), `KeywordCount`(아무도), `PartyEhp`(sim만), `TagCountIf`(sim만), `ChestKeyProgress`(sim만) — 그대로.
- 스트림 A(`Balance.cs`·`DESIGN.md`·`Keywords.cs`). #213 아님. 주석·문서만 고침. S. 테스트 없음(값이 아니라 글).

**CORE-18 · 문화권 의존 문자열 비교·숫자 변환 · 아직 있음(코드), 영향은 없음(재현으로 확인) · P3**
- 코드: `StartsWith("elite:")` — `Game.Elites.cs:147`, `Game.Keywords.cs:104`, `Game.Simulation.cs:534`, `Loc.cs:434`. 이벤트 `S` 칸의 `ToString()` 25곳 안팎(`Game.Simulation.cs:503·602·623·638·670`, `Game.Items.cs:37·114` 등). `NumberFormat.cs:82·91·92`의 `ToString("00")`.
- **재현**(원문은 "이 환경은 불변 문화권만"이라 못 돌렸다): sim과 달리 `InvariantGlobalization=false`로 만든 작은 콘솔(.NET 8 + ICU 74, 원본 `/home/claude/out/leftovers/core18_culture_probe.cs`)에서 문화권 15개(불변·en·ko·tr·sv·nb·fa·ar·th·de·fr·he·lt·sl·fi):
  - `"elite:beetle".StartsWith("elite:")` 15개 모두 참, 반대 경우 15개 모두 거짓. `(5).ToString("00")`·`ToString("x4")` 15개 모두 같음.
  - `(-1).ToString()`만 8개 문화권(sv·nb·lt·sl·fi는 U+2212, fa·he·ar는 방향 표시 문자가 앞에)에서 달라진다.
- Core가 음수를 글자로 내보내는 곳은 하나: `Game.Items.cs:37`(`ItemDropped`의 `S`, 영웅이 없으면 -1). 받는 쪽 `UiRoot.cs:872-874`는 같은 프로세스·같은 문화권의 `int.TryParse`라 15개 모두 되읽히고, 읽은 값이 음수면 어차피 알림을 안 띄운다. 세이브는 전부 `CultureInfo.InvariantCulture`다(`SaveCodec.cs:63·316-320·480`, `Game.Orders.cs:45·55`).
- 그래서 **플레이어가 겪는 일은 없다**(.NET 8 기준. Unity Mono의 문화권 데이터는 확인 못 함).
- 스트림 A. #213 아님. 고치는 법: 4곳에 `StringComparison.Ordinal`, `S` 칸은 `ToString(CultureInfo.InvariantCulture)`. S. 테스트 제안: `Core_NoCultureSensitiveStartsWith`(Core 소스를 훑어 `StartsWith("`·`EndsWith("`에 `StringComparison`이 없으면 실패 — `Loc_KeysWrittenInCode_Exist`와 같은 방식. sim은 불변 문화권 전용이라 실행으로는 못 잡는다).

**CORE-19 · 전멸 판정이 한두 틱 늦음 · 아직 있음(재현됨) · P3**(느낄 수 없음: 실기 틱으로 최대 0.1초)
- `Game.Simulation.cs:631` `if (target == null) return;`가 `:662-664`의 하나뿐인 전멸 검사를 건너뛴다. 조건: 같은 틱에 ① 적 A(또는 독 `:173`, 보스 내려찍기 `:615`)가 마지막 영웅을 쓰러뜨리고 ② 뒤 순번의 적 B도 공격 차례가 됨 → B가 표적을 못 찾고 `return`. B의 쿨다운은 `:629`에서 이미 다시 채워졌으므로 보통 바로 다음 틱에 전멸이 처리된다.
- **재현**(원문은 "40번 전멸 중 0번"으로 재현 안 됨이었다): 벽 앞 상태(스테이지 395, 영웅 Lv 700 넷, 이주 6회 — `Core_13`과 같은 세이브) 24시드 × 20분에서 "틱이 끝났는데 고용된 영웅이 전부 쓰러져 있고 `PartyWiped`는 안 나온 틱"을 셈. 탐침 원본 `/home/claude/out/leftovers/core19_latewipe_probe.cs`(레포에 넣지 않음).

  | 틱 | 전멸 | 늦게 처리된 것 | 가장 오래 |
  |---|---|---|---|
  | 0.05f(실기) | 1680 | 65 (3.9%) | 2틱 = 0.1초 |
  | 0.2(리포트) | 1691 | 239 (14.1%) | 2틱 = 0.4초 |
  | 0.25(오프라인) | 1682 | 254 (15.1%) | 2틱 = 0.5초 |

  그 사이에 스테이지가 대신 통과된 경우는 0번. 늦는 만큼 재도전 대기(`RespawnTimer`)가 늦게 시작할 뿐이다.
- 플레이어가 겪는 일: 없음(전멸 연출이 0.05~0.1초 늦음). 다만 **틱이 길수록 더 자주 늦으므로 리포트(0.2초)와 오프라인(0.25초)이 실기보다 전멸마다 평균 수십 ms씩 손해**를 본다 — CORE-12(틱 길이 의존)의 남은 조각이다. 크기는 작다(벽에서 20분에 전멸 70번 × 15% × 0.2~0.5초 ≈ 2~5초).
- 스트림 A(`Game.Simulation.cs`). #213 아님. `return` → `break`. S. **결과가 틱 하나만큼 달라지므로 `RealTick_PlaysExactlyAsBefore` 지문·리포트를 다시 뽑아야 한다.** 테스트: `PartyWipe_IsSettledInTheTickTheLastHeroFalls`(위 탐침 그대로: 세 가지 틱 모두 늦게 처리된 전멸 0).
- CORE-19의 나머지 줄: 가보 덮어쓰기는 장비 유지 작업이 가보 자체를 없애므로 보지 않음. `everHired`는 T2-04(`74c9a16`)로 고쳐짐. 남은 것 둘(둘 다 P3, A): 새 게임 지역 1의 목표가 "투석꾼 고용"인데 고용은 지역 2부터(`Goals.cs:20-28`, 의도한 예고일 수 있음), 이주가 `WallStage`·`WallBestHpFrac`을 안 지워서 다음 판에 같은 스테이지 번호의 벽에서 "아깝다" 기준이 옛 기록으로 시작(`Game.Simulation.cs:813`). `SettleLegacyChests`(`Game.Chests.cs:54-72`)는 12-18 이전 세이브에만 해당 — 세이브 호환을 안 보기로 했으니 버림.

**CORE-05 · 자동 장착이 시너지 단계를 깸 · 아직 있음 · 사용자 결정(장비 유지 작업)**
- `Game.Items.cs:58-73` `TryAutoEquip`은 지금도 점수 합만 본다(단계 검사 없음). 그사이 덜어진 것: 손으로 낀 장비는 고정돼 안 밀려남(CORE-03, `:66`·`:97`), 주력 태그 키워드에 점수 가산(`:76-83` `FocusTagScoreBonus`).
- 명세는 `an-design-2.md` 2-2(규칙 1, 6줄)와 테스트 이름 3개가 이미 있다.

**CORE-15 · 가보·맞춤·다시 굴리기는 봇만 씀 · 뜻이 바뀜**
- 화면은 #192로 생겼다: 다시 굴리기 `LootGear.cs:390`, 맞춤 `:427`, 가보 `:432`. 그래서 "사람은 못 쓰는 기능으로 잰다"는 지적은 풀렸다.
- 봇은 그대로 `Crafts = true`(`sim/Runner.cs:32-33`, `:426 KeepFavorites`). 장비 유지 작업이 가보·맞춤을 없애면 이 봇 동작도 같이 바꿔야 리포트가 맞는다.

### an-ui

**UI-08 · 창 단추 18×16 고정 · 고쳐짐(창 단추) / 일부 남음 · P3**
- 고쳐짐: `Dock.cs:145-147` — 폭 `max(22, 6k)`(게시판 폭의 1/3까지), 높이 `max(20, 5k)`. 줌 4에서 24×20. 커밋 `f983a0a`(#197 → #209).
- 남은 것: 독 탭 칸은 28×28 고정(`Dock.cs:142`), 탭 아이콘 24×24(`:73`), 창 단추 안 아이콘 12×12(`:95`). 줌 6이면 칸이 56×63인데 단추는 28×28. 계산으로는 줌 2(띠 폭 600 미만에서만)에서 탭끼리 9px 겹친다 — 설정에서 고를 수 있는 가장 짧은 띠가 1000px이라 닿기 어렵다.
- 스트림 B1(`Dock.cs`). #213 아님. 탭 칸 = `min(cw, ch) − 2`. S. 검사 T5.

**UI-10 · 빈 체력 막대가 땅에 묻힘, 표지판 숫자 대비 · 아직 있음 · P3**
- 막대 바탕은 지금도 검정 60%에 발밑 −10(`BattleView.cs:263-264` 영웅, `:340-341` 적). `docs/preview/desk_dark_clear_1920_roster_board.png`의 슬라임: 빨간 부분 뒤의 빈 부분이 어두운 돌바닥과 구분되지 않는다.
- 표지판 숫자: 잉크 `6e4428` / 판자 `c89a6a`(`WorldArt.cs:365`) = 대비 3.3:1(계산). 원문 때보다는 낫다(읽힘).
- 스트림 B1. #213 아님. 바탕 `(0.08, 0.06, 0.08, 0.85)` + 1px 밝은 뒤판. S. 검사 T6.

**UI-14 · 고쳐짐**(재확인: 끌기 손잡이가 하늘이 아니라 따로 둔 투명 층 `DragArea`에 — `BattleView.cs:130-134`, `f16ab40` #190). **UI-15 · 고쳐짐**(`UiKit.cs:325` 256개마다 `PruneIcons`, 미리보기 검사 `Scenarios.Platform.cs:36`, `5e6dd82` #195).

**UI-17 · 뒤쪽 절반(1초마다 전체 그래픽 찾기) · 아직 있음 · P3**(Windows 투명 모드에서 1초에 한 번 수백 칸 배열 + 그래픽마다 `material` 읽기 — 끊김으로 느껴질 양은 아님, 실기 미측정)
- `TransparentUi.cs:39` `Object.FindObjectsByType<Graphic>(…)` ← `GameRunner.cs:858`(`ApplyFramePolicy`, 1초마다, 양보 중엔 0.4초마다 `:625`).
- 앞쪽 절반(매 프레임 화면 되읽기)은 PLAT-04(#201)로 고쳐짐.
- 스트림 E(`TransparentUi.cs`, `GameRunner.cs`) + `UiKit.cs` 한 줄 `[cross:B1]`. #213 아님. 고치는 법: `UiKit.Image/Text/Icon`이 만들 때마다 정적 카운터 +1, `TransparentUi.Apply`는 카운터가 지난번과 같으면 건너뜀. S. 테스트: 가짜 런타임은 이 가지(`UNITY_STANDALONE_WIN && !UNITY_EDITOR`)를 컴파일하지 않아 못 잡음 → 실기 `[perf]`로만.

**UI-19 · 순환 단추(소리를 한 칸 줄이려면 10번) · 고쳐짐 · (P1이던 것)**
- `MenuSettings.cs:169-188` `Volume`: `[◀] 막대 10칸·숫자 [▶]`, 0과 10에서 멈춤, ◀ 한 번 = 정확히 −1, 꾹 누르면 반복(`:177-178`), 줄 우클릭 = 줄이기(`:174`). 효과음·음악·환경음 셋 다(`:48-50`).
- 나머지 여러 값 설정(글자 크기·숫자 표기·UI 배율·캐릭터 배율·띠 길이·보관 등급·배경 소리)도 `Choice`로 ◀ ▶ 양쪽 + 우클릭 = 뒤로(`:157-166`).
- 커밋 `667ed7c`(#192 → #209). 미리보기 검사도 있다: `Scenarios.Menu.cs:420-428`(음악 ◀ 한 번에 1 → 0, ▶ 한 번에 0 → 1). 모습: `docs/preview/07_tab_settings.png`.
- 남은 버릇 하나(결함 아님): 줄의 이름 쪽을 누르면 ▶와 같다(`:173`) — 소리 줄 이름을 누르면 한 칸 커진다.

**UI-31 · 투명 모드 후광·겹 외곽선 · 아직 있음 · P3**
- 후광: `SpriteHalo.cs:33-52` — 영웅·적마다 그림 4장, 매 프레임 속성 9개를 값이 같아도 다시 넣음. 영웅 4 + 적 3이면 28장.
- 겹 외곽선(UI-05와 같은 것): 투명 모드에서 `UiKit.Text`가 이미 외곽선을 붙였는데(`UiKit.cs:235`) `BattleView.cs:160`(광폭화)·`:270`(Lv)이 하나 더 붙인다. 말풍선 쪽(UI-04)은 고쳐짐(`BattleView.Quips.cs:29-37`).
- 스트림 B1(`SpriteHalo.cs`, `BattleView.cs`). #213 아님. 후광: 원본의 `sprite`·자리·크기·각도·알파가 지난 프레임과 같으면 건너뜀. 외곽선: `GetComponent<Outline>() ?? AddComponent<Outline>()`. S. 검사 T2.

**UI-32 · 고쳐짐**(`7b453ea`, #202).

**UI-33 · 미리보기가 못 잡는 것 · 일부 반영** — 무엇이 들어갔고 무엇이 남았는지는 3절.

**UI-35 (= PLAT-11) · 식구 외형별 텍스처 캐시 상한 없음 · 아직 있음 · P3**(실제로 느는 양은 작음)
- `SpriteFactory.cs:31-42` — (그림 키 × 외형)마다 텍스처를 만들어 `Cache`에 두고 지우지 않는다. 외형은 털 6 × 머리 7 × 눈 4 = 168가지(`MemberLook.cs:36`), 영웅 프레임은 직업당 28장(`PixelArt.cs`의 `hero_*` 112개).
- 끝없이 늘지는 않는다(유한). 이론 상한은 168 × 112장 × 약 9KB ≈ 170MB지만, 본 외형·본 프레임만 만들어진다: 게시판 얼굴 3개가 새로 올 때 초상화 한두 장씩.
- 스트림 B1(`SpriteFactory.cs`). #213 아님. **지금은 안 고치는 것을 권함** — 실기 `[perf]`에 네이티브 메모리가 안 찍혀서 재 볼 수단부터 필요. 고친다면 외형 붙은 키만 최근 64개 유지. S.

**UI-36 · 후반 숫자 "11.9af" · 사용자 결정** — 표기 고르기(글자/지수/한국어 단위)는 #192로 들어감(`MenuSettings.cs:58-62`). 기본값은 글자 그대로.

**UI-37 · 짧은 띠에서 적이 독 건물 밑으로 · 아직 있음 · P2**
- 아기 쥐·수레는 QA-08로 막혔다(`BattleView.cs:458-462 ClearOfDock`, 쓰는 곳은 `:678` 수레와 `:690` 아기 쥐 둘뿐). **적은 그대로다.**
- 코드: 맞는 줌은 지금도 띠 전체 폭으로만 고르고(`:447-452` `floor(3w/600)`), 전투원 자리는 띠 전체의 가운데(`:508`), 넷째 이후 적 칸은 오른쪽으로만 늘어난다(`:296`). 독 폭(`Dock.cs:37` = 78×줌 + 8)은 계산에 안 들어간다.
- 코드 상수로 계산한 값(적 그림 반폭 27.75단위, 보스 55.5단위; 화면 px, **양수 = 독 왼쪽 끝을 넘어 들어간 만큼**):

| 띠 폭 · 줌 | 독 왼쪽 끝 | 적 1번 칸 | 2번 칸 | 3번 칸 | 보스 | 보스 옆 둘째 졸개(540) | 넷째 적(546, 드묾) |
|---|---|---|---|---|---|---|---|
| 1000 · 4(기본) | 680 | −76 | **+17** | **+110** | **+67** | **+177** | **+185** |
| 1000 · 5 | 602 | **+28** | **+144** | **+261** | **+207** | **+344** | **+354** |
| 1280 · 4(기본) | 960 | −216 | −123 | −30 | −73 | **+37** | **+45** |
| 1280 · 5 | 882 | −112 | +4 | **+121** | **+67** | **+204** | **+214** |
| 1280 · 6 | 804 | −8 | **+132** | **+272** | **+207** | **+372** | **+384** |
| 1312 · 4 | 992 | −232 | −139 | −46 | −89 | **+21** | **+29** |
| 1920 · 4(기본) | 1600 | −536 | −443 | −350 | −393 | −283 | −275 |
| 1920 · 6 | 1444 | −328 | −188 | −48 | −113 | **+52** | **+64** |

  원문의 측정값(1000·4에서 109px, 1280·6에서 271px, 1280·4에서 보스 옆 37~45px)과 맞는다 = 그 뒤로 이 부분 코드가 안 바뀌었다. 짧은 띠만의 일도 아니다: 전체 폭 1920px에서도 캐릭터 배율을 6으로 올리면 보스 옆 둘째 졸개가 독 뒤로 들어간다.
  "보스 옆 둘째 졸개"는 흔한 경우다: 이름 있는 보스(12지역마다)는 체력이 절반이 되면 졸개를 **둘** 부르고(`Game.Simulation.cs:510-515`, `Balance.cs:54`) 그 자리가 326과 540이다(`BattleView.cs:287`). "넷째 적"은 평소 동시에 3마리까지라(`Balance.cs:17`) 드물다.
- 눈으로: 레포에 올라가 있는 `docs/preview/00b_mini_compact.png`(1000×280)에 지금도 찍혀 있다 — 새가 게시판 다리에 걸치고, 달팽이는 게시판 밑에, 피해 숫자 "5.18M"은 게시판 뒤에(사본 `/home/claude/out/leftovers/ui37_00b_mini_compact_main.png`).
- 누가 겪나: 설정 "띠 길이"가 1000px·1280px를 내놓는다(`MenuSettings.cs:272-276`). 사용자의 12-25 실기 샷 두 장이 1280px였다. 1000px는 기본 줌에서 항상(3번 칸의 적이 통째로 독 뒤), 1280px·기본 줌은 이름 있는 보스전마다 둘째 졸개가 37px, 1280px·줌 5 이상은 3번 칸부터, 1920px는 줌 6의 보스전에서.
- 스트림 B1(`BattleView.cs`). #213 파일: 직접은 아님(1312px에서도 원정대가 72px 왼쪽으로 가서 `Scenarios.Strip.cs`의 장면에 닿는다).
- 고치는 법(원문 명세 그대로, 지금 줄 번호): ① `FittingZoom`에서 줌 z의 필요 폭을 `278z + 24`로(1000 → 3, 1280 → 4, 1920 → 6) ② `SceneOffset = max(0, min((w − 200z)/2, w − DockReserve() − 200z − 8))` — 넉넉한 띠는 그대로 가운데, 모자란 띠만 독 왼쪽으로(계산: 1000은 줌 3이 되고, 1280·줌 4는 원정대가 88px, 1312는 72px, 1920·줌 6은 124px 왼쪽으로. 그러면 3번 칸은 독에서 90~170px, 넷째 적은 34~60px 떨어진다) ③ `SlotX`의 넷째 이후 칸은 560을 넘지 않게 앞 칸 사이로. 원정대가 왼쪽으로 가면 알림 열(`UiRoot.PlaceToasts`, `_battle.PartyLeft`를 읽음)은 저절로 따라온다.
- 크기 M(줌·자리가 바뀌어 `docs/preview` 여러 장이 달라짐 — 전후 샷 필요). 검사 T1.

**UI-38 · 가게 일·게시판 · 일부 고쳐짐 · P3**
- 고쳐짐: 게시판 제목이 찻집 문구로(`Loc.UiRoster.cs:44` "가게 게시판: 일자리를 찾는 쥐들"), 목록 얼굴 정수 배율(UI-22, `af12237`).
- 남음: ① "정찰 — 상자 카드 운 +0.00"(`RosterCamp.cs:80`의 `ToString("0.00")`, `Loc.UiRoster.cs:78`). 단위·기준이 없고, 상자가 카드를 내밀지 않게 된 12-18 뒤로는 "카드"도 옛말. ② 게시판 카드 가운데 3분의 1이 빔(`docs/preview/desk_dark_clear_1920_roster_board.png`).
- 스트림 B3(`RosterCamp.cs`, `RosterBoard.cs`, `Loc.UiRoster.cs`). #213 아님. ①은 값이 0이면 "아직 효과 없음", 아니면 "상자 운 +n"처럼 뜻이 서는 말로(표시용 값이 필요하면 A에 요청). ②는 빈 곳에 "데려오면: 이 직업 쉬는 식구 n → n+1" 한 줄. S.

**UI-39 · 단추 툴팁이 자기 카드를 덮음 · 아직 있음 · P3**
- `UiRoot.cs:544-552` — 늘 대상 위, 자리가 없을 때만 아래. 폭 상한 360단위 고정(`:501`). #213 뒤에도 그대로다.
- 스트림 B1. **#213 파일: 예(`UiRoot.cs`).** 대상이 메뉴 안이면 메뉴 창 바깥 옆자리 먼저, 없으면 지금 규칙. S~M. 검사 T7.

### an-platform

**PLAT-09 · 반복 할당 · 일부 고쳐짐 · P3**(새는 것이 아니라 쓰레기 수집을 자주 부르는 쪽)
- 고쳐짐: `BattleView.Update` 프레임당 1.7KB → 32B(UI-16, 검사 900B 미만 `Scenarios.Strip.cs:182-194`), 클릭 실루엣의 대리자(`UiRoot.HitMask.cs:38`).
- 남음: ① 투사체·적 그림을 만들고 부숨(재사용 없음, `BattleView.Events.cs:229`; 적마다 `new[] { EnemyTrait.Armored, EnemyTrait.Poison }` `BattleView.cs:347`) — B1 ② `Sfx.cs:220`·`:403`의 키 문자열 — D ③ 전투 이벤트마다 `SpawnId.ToString()`과 받는 쪽 `long.TryParse`(`Game.Simulation.cs:503`, `BattleView.Events.cs:23`) — A·B1(이벤트에 `long` 칸을 더하는 일이라 급하지 않음) ④ `GameRunner.cs:723` `Events.ToArray()` — E ⑤ `TransparentUi.cs:39`(UI-17) — E ⑥ `new Vector3[4]`: `UiRoot.cs:300`·`:545`(#213 파일), `UiRoot.Bubbles.cs:105` — B1 ⑦ `PanelView.cs:193-230` `BadgeStates`가 부를 때마다 배열 둘(독 0.25초, 메뉴 0.2초마다) — B2.
- 전부 S. 측정은 가짜 런타임 값뿐이다.

**PLAT-10 · 소리 표본 배열 · 아직 있음 · P3** — `Music.cs:367·407·635·670`, `Sfx.cs:411`. 곡 4개·환경음 2개로 잘려 있어 새지는 않는다. D, M, 급하지 않음.

**PLAT-11** = UI-35.

**PLAT-17 · 시계 조작과 오프라인 보상 · 사용자 결정** — 코드는 그대로다(`GameRunner.cs:525-527`, `SaveFiles.cs:203`; `MaxSeenUnix` 같은 칸 없음). 음수 시간은 무시되고 경고가 남는다(`:526`). 선택지는 0절 표.

**PLAT-18 · 그 밖의 세이브 관찰 · 일부 고쳐짐 · P3**
- 고쳐짐: 한 번에 교체(`SaveFiles.cs:186-196` `File.Replace`, `f16ab40` #190), 잘린 세이브 거르기(`SaveCodec.Inspect`, #207).
- 남음: 데이터 초기화가 백업 3개와 깨진 파일 사본까지 즉시 지운다(`SaveFiles.cs:234-243`, `GameRunner.cs:762-771`). 확인 팝업은 있다(`MenuSettings.cs:113`).
- 스트림 E. #213 아님. 지우기 전에 `save.json`을 `save.before-reset.json`으로 한 장 남김. S. 테스트: `Reset_KeepsOneCopyOfTheOldSave`(`sim/Tests/PlatformTests.cs` — `SaveFiles`는 Unity 없이 돈다).

**PLAT-21 · 창 끌기 중 매 프레임 탐색기 호출 · 고쳐짐**(PLAT-01과 함께, `5e6dd82` #195)
- `Drag()`는 지금도 프레임마다 `TryDockArea`를 부른다(`WindowTools.cs:481`). 하지만 `TryDockArea`(`:259-267`)가 더는 주 스레드에서 탐색기를 부르지 않는다: 작업표시줄이 보이는 모니터면 묻지 않고 돌아가고(`:263 NeedsAutoHideQuery`), 물어야 할 때도 지난 답만 읽으며 실제 물음은 작업 스레드에서 10초에 한 번·동시에 하나만(`:292-302`, `SHAppBarMessage`는 `:254` 한 곳이고 `AskShell` 안에서만 불림).
- 기본인 투명(전체 캔버스) 모드에서는 그 전에 돌아간다(`:473-478`, 창은 그대로 두고 안의 세계만 옮김).
- 끌기 중 주 스레드에 남는 호출: `GetCursorPos`, 모니터 정보(`TryMonitor`), `SetWindowPos`(불투명 창일 때) — 남을 기다리는 호출이 아니다.
- 테스트는 판단부에 있다: `PlatformTests.cs:131-133`. 실기에서는 미확인(탐색기를 일시 중단하고 끌어 보는 확인은 체크리스트 몫).

**PLAT-22 · 그 밖의 창 관찰 · 일부 고쳐짐 · P3**
- 고쳐짐: 복원 직후 바로 한 번 확인(`GameRunner.cs:706-708`, `f16ab40`).
- 남음: 자동 재적용 20초에 4번 → 60초 쉼(`GameRunner.cs:816`). 마지막 요청은 기억했다가 하므로(`:840`) 결과는 맞고 늦을 뿐이다. 60 → 10초 권장 그대로. E, S.
- `sh − 80` 대체값(`WindowTools.cs:48·58·70`)은 첫 프레임에만 쓰임 — 둠.

**PLAT-26·27 · 고쳐짐**(재확인: `ci.yml:123` 시드 8041·24576 + 움직이는 하나, 잡 6개 모두 `timeout-minutes`).

**PLAT-28 · 그 밖의 CI 관찰 · 조치할 것 없음**
- "충돌 난 PR은 CI가 아예 안 돈다"는 `notes/README.md`("브랜치·머지 절차" 2번)와 조율 도구 안내에 적혀 있다.
- 원문이 못 본 것 하나를 확인: sim 단위 테스트는 시각으로 시드를 정하지 않는다(`sim/Tests`·`TestRunner.cs`에 `DateTime`·`TickCount` 시드 없음; `Guid`는 임시 폴더 이름, `SaveGuardTests.cs:78`의 `UtcNow`는 파일 시각용) → 다시 돌리면 같은 결과.
- 어디서도 못 보는 것은 그대로다: P/Invoke 동작, 셰이더 컴파일, 빌드 결과물 = 실기 체크리스트 몫.

### an-test · qa-integration
- **TEST-01·02·05·10·11**(= CORE-02·03·13·14·09), **TEST-08·09**: 고쳐짐. 재현 테스트가 상시로 들어가 있다(`sim/Tests/Core_02.cs`·`Core_03.cs`·`Core_13.cs`·`Core_14.cs`·`Core_09.cs`·`Core_08.cs`, `Test_NumberFormat_DurationOddInput.cs`). 테스트 메서드 313개(세어 봄, 돌리지는 않음).
- **QA-05**: 코드로 막을 수 없는 것(옛 빌드로 못 돌아감). 사용자: 상관없음 → 닫음.

---

## 2. 표에 없던 것 (커밋·기록 어디에도 안 나오는 것)

**N-1 · `skill_unlocked` 문구 키가 두 번 — 틀린 알림이 매 판 나옴 · 아직 있음 · P2**
- `Loc.cs:61` `"{0}: 새 기술 해금!"`과 `Loc.cs:103` `"새 기술: {0}! 지역 제목 오른쪽 버튼을 눌러요"`가 같은 키다. 사전 초기화에서 뒤엣것이 조용히 이긴다. `Loc.cs` 기본 표에서 겹치는 키는 이것 하나다(훑어 봄).
- 쓰는 곳: `UiRoot.cs:771` — 영웅이 Lv 10·50에 닿을 때(`Game.Actions.cs:42`, `Balance.cs:92-93`) **영웅 이름**을 넣어 부른다. 기술 이름 자리에 영웅 이름이 들어가고, 가리키는 단추는 없어진 지 오래다(지금은 원정대 머리 위 아이콘, `Loc.Ui.cs:66`).
- **돌려서 확인**(임시 테스트, 원본 `/home/claude/out/leftovers/n1_skill_unlocked_probe.cs`): `Loc.F("skill_unlocked", Loc.HeroName(지킴이))` = 한국어 **"새 기술: 지킴이 도토! 지역 제목 오른쪽 버튼을 눌러요"**, 영어 **"New skill: Doto the Keeper! Click it at the top of the battle"**. 이주 6회 뒤 새 판의 첫 10분에 `SkillUnlocked` 이벤트 8개(영웅 넷 × Lv 10·50).
- 얼마나 자주: 영웅마다 판마다 두 번, 판 초반에 몰려서. 조용한 알림 모드에서도 뜨는 "중요" 알림이다(`UiRoot.cs:52`). 같은 순간 것은 한 줄로 묶인다. 화면에 실제로 어떻게 뜨는지(묶임·줄 수)는 미리보기·실기로 보지 않았다.
- 출처: `qa-integration.md` 맨 끝 "통합과 무관하게 눈에 띈 것" 첫 줄, `an-ui.md` UI-27의 "옛 화면을 가리키는 문구". 번호가 없어서 빠졌다.
- 스트림 C(문구) `[cross]` — `Loc.cs`는 공용. **#213 아님**(`UiRoot.cs`는 안 건드려도 됨). `Loc.cs:103` 한 줄 삭제 → `:61`이 살아나 "지킴이: 새 기술 해금!". S.
- 테스트(A): `Loc_BaseTable_HasNoDuplicateKeys` — `Loc.cs` 소스에서 `["키"] =`를 모아 중복이면 실패(`Add(...)`는 중복이면 예외를 내지만 기본 표의 `["키"] =`는 안 낸다).

**N-2 · an-design의 문제 번호 DES-01~11 — 기록에 DES-01만 나옴**

| 번호 | 내용 | 지금 |
|---|---|---|
| DES-01 | 마을·재능이 끝까지 수동 | 고쳐짐(살림 맡기기 #194) |
| DES-02 | 감속 구간(지역 52~66)이 기다림뿐 | 일부(단골 주문서 #196). 후보 4·5·7은 안 만듦 |
| DES-03 | 숫자 표기가 크기 비교를 못 전함 | 고르기 들어감(#192), 기본값은 사용자 결정(UI-36) |
| DES-04 | 지원 영웅의 타격 몫 0~1%, 한 방에 쓰러짐 | **아직 있음** — 고용가 5 / 120 / 1500 / 25000 그대로(`Defs.cs:20-23`). A 설계 거리(L). 장비 몫을 키우는 작업과 같은 자리(누가 피해를 내는가) |
| DES-05 | 첫 전통이 한쪽으로 기움 | 아직 있음. 수치로는 못 고친다는 측정이 있음(an-design 6-2) |
| DES-06 | 가게 일이 진행에 없음(끄면 −0.1~0.5%) | 아직 있음. 공식 문제. 주석 한 곳도 틀림(CORE-16에 넣음) |
| DES-07 | 첫 판 벽 27분 | 아직 있음. 첫 이주 42.1분(상한 45) — 인수인계 2번의 얇은 지표와 같은 것 |
| DES-08 | 주력 태그 선택이 취향 | 유지(원문 판단) |
| DES-09 | 곁눈질 보상이 수레 하나 | 일부(주문서의 수레 주문) |
| DES-10 | 엔딩 뒤 20시간째부터 얇음 | 아직 있음. 후보 6·9는 안 만듦 |
| DES-11 | `reports/sensitivity.md`가 낡음 | **아직 있음** — 마지막 갱신 `ba54c12`(12-18), 없어진 지표 `build_diversity`·`focus_vs_greedy`가 표에 남음. A가 다시 돌리면 끝 |

확장 후보 가운데 안 만든 것: 4 오늘의 차, 5 벽 각오, 6 보스 메달, 7 판 기록, 8 찻집 꾸미기, 9 이주 서약, 2차의 "집들이 손님"(Core에 `Housewarm` 없음 — 인수인계 3번에 사용자 결정으로 올라 있음). 인수인계 3번의 "`MinAttackInterval` 하한"은 코드에 그런 값이 아직 없다(제안만).

**N-3 · 그 밖 (전부 P3)**
| 무엇 | 근거 | 스트림 | #213 |
|---|---|---|---|
| 기질 이름 글자("거대한!")가 밝은 바탕에서 거의 안 읽힘 | `docs/preview/desk_light_clear_1920_elite_giant.png` — 보스 머리 위 글자가 흐린 회색. 떠올랐다 흐려지는 글자(`BattleView.Events.cs:141`)라 사라지는 중의 프레임일 수 있음(QA 화면 지적 5, 추정) | B1 | 아님 |
| 설정 탭 맨 아랫줄이 반쯤 잘려 보임 | `docs/preview/07_tab_settings.png` 아래 끝(QA 화면 지적 4). 스크롤 영역이라 내용은 다 있음 | B2 | 아님 |
| 미리보기 검사가 약해진 곳 하나 | "알림 적게"가 화면 안에 그려졌는지 → 그 글자의 단추가 있는지로 바뀜(QA "약해진 점", `Scenarios.Ui.cs`) | B1 | **예** |
| 안 쓰이는 것으로 보이는 문구 키 17개 | `auto_locked`, `auto_migrate_unlocked`, `buy_max`, `buy_x1`, `buy_x10`, `empty_slot`, `epic_drop`, `equip_on`, `equipped_toast`, `mini_expand`, `offline_newbest`, `set_uiscale`, `settings_strip_length`, `settings_strip_reset`, `size_large`, `tip_start`, `title` — 정의는 있고 `Assets/Scripts`에 글자 그대로 쓰는 곳 0(이번에 다시 검색). `title`은 4절 | C | 아님 |
| 도움말 3번 문구 "레벨·골드·장비는 사라지지만" | `Loc.cs:341`. 지금은 맞는 말이지만 **장비 유지 작업이 들어가면 틀린 말이 된다** — 그 PR에서 같이 고칠 것 | C(장비 작업) | 아님 |
| 손댄 세이브: `members`를 500명까지 읽음(찻집 상한 24) | an-test 1차 3절. 치트 영역 | A | 아님 |
| `SaveCodec.Inspect`는 `stage`·`gold`·`heroes` 셋만 봄 | an-test 2-4. 나머지가 틀린 타입이면 `Deserialize`가 던지고 `SaveFiles`가 잡아 백업으로 넘김 — 동작은 맞음 | — | — |

이미 반영된 것(번호 없이 지나간 지적): 퍼즈에 새 행동 6가지 추가(`sim/Tests/TestKit.cs:482-488`), 6명 띠의 막대·레벨 간격과 "바꾸기" 단추(`991777f`), 오프라인 요약의 살림 줄(`4b1eccb`).

**기록에 "남김/다음 후보"로 적혀 있어 표에는 없지만 아직 그대로인 것**(이번에 코드로 한 줄씩 확인)
| 번호 | 지금 | 파일 | #213 |
|---|---|---|---|
| UI-05 외곽선 두 겹 | 있음 | `BattleView.cs:160`, `:270` | 아님 |
| UI-09 짧은 띠 양 끝이 수직으로 잘림 | 있음(끝 마감 그림·softness 없음) | `BattleView.cs:128` | 아님(C 소재 필요) |
| UI-23 팝업에 Esc·Enter 없음 | 있음 | `UiRoot.cs:573` | **예** |
| UI-24 한 글자 단축키(↑↓ = − 1 2)가 표시 없이 동작·저장 | 있음 | `BattleView.cs:493-500`, `:517-522` | 아님 |
| UI-26 첫 30초 안내가 말풍선 하나 | 있음 | `UiRoot.Bubbles.cs:56-92` | 아님 |
| UI-27 긴 알림 문구·넘침 예외 | 있음(한 줄·넘침 허용, 검사 예외 `render.py:389`) | `UiRoot.cs:667` | **예** |
| UI-34 메뉴 열림이 저장돼 다음 실행에 열린 채 | 있음 | `UiRoot.cs:403-404` | **예** |
| PLAT-05 오디오 장치 변경 로그 | 없음 | — | 아님 |
| PLAT-13 스크립트 몫 계측·캔버스 분리 | 없음 | — | 아님 |
| PLAT-15 저장이 계속 실패해도 화면에 안 보임 | 준비만(`SaveFiles.cs:260`), 알림 없음 | `GameRunner.cs`, `Loc.Platform.cs` | 아님 |
| PLAT-20 자동 UI 배율이 Windows 배율을 안 봄 | 있음(모니터 세로 2000 이상만 2배) | `UiRoot.cs:28` | **예** |
| PLAT-23 "더 새 버전 세이브" 팝업 | 없음(로그만) | `GameRunner.cs:518` | 아님 |

---

## 3. UI-33: 미리보기 검사 — 들어간 것과 남은 일감

**이미 들어가 있는 것**(원문 표의 줄 → 지금 자리)
| 원문이 바란 것 | 지금 |
|---|---|
| 가짜 배치의 유연 크기 + 알림 크기 | `FakeRuntime.cs:238-277`, `CheckPills`(`Scenarios.Strip.cs:248-260`) |
| 피해 숫자 겹침 | `DamageNumbers`(`Scenarios.Strip.cs:263-298`) — 75프레임 동안 겹친 쌍 0 |
| 고른 탭 대비 | `Scenarios.Menu.cs`(1.8:1) |
| 메뉴가 띠를 가림(UI-12) | **#213이 뜻을 바꿈**: 메뉴와 띠는 겹쳐도 된다. 검사는 `MenuStandsOnItsOwn`(`Scenarios.Strip.cs:103-`)으로 — 처음 여는 자리만 띠 옆, 그 뒤로는 띠를 끌어도 메뉴가 제자리 |
| 화면 전체 팝업 막·클릭 | `Scenarios.Ui.cs:1336-1340` |
| 땅 끌기 손잡이 | `Scenarios.Platform.cs` |
| 사전 누수·프레임 할당 | `Scenarios.Platform.cs:36`(`TrackedIcons`), `FrameGarbage`(900B 미만) |
| 소리 줄이기 한 번 = 1(UI-19) | `Scenarios.Menu.cs:420-428` |
| 스크롤 표시, 띠 길이 표시, 알림 점의 이유 | `Scenarios.Menu.cs:462`, `:455`, `desk_clear_1920_tab_reason` |

**남은 일감**(전부 B1 — `tools/uipreview`는 B1 소유. 실패하는 검사는 그 수정과 같은 PR로)
| # | 검사 | 어디에 | 지금 main에서 | 크기 | #213 |
|---|---|---|---|---|---|
| T1 | **적 그림의 오른쪽 끝 ≤ `DockArt` 왼쪽 끝**(모든 샷) + 띠 1000·1280·1920 × 줌 3~6 × (적 3, 보스+졸개 2, 적 4) 장면 | `render.py`(샷 검사) + 새 파일 `Scenarios.Field.cs`(장면; `Program.cs`에 호출 한 줄) | **실패**(`00b_mini_compact`) → UI-37 수정과 함께 | S | 아님 |
| T2 | 외곽선 개수: `FakeRuntime`이 `ol`을 참/거짓 대신 개수로 내보내고 2 이상이면 실패, 불투명한 밝은 판 위 어두운 외곽선은 경고 | `FakeRuntime.cs`, `render.py:281·342·376` | 실패(Lv·광폭화) → UI-05와 함께 | S | 아님 |
| T3 | Q4(그림 정수 배율)를 메뉴 샷에서도 실패로 | `render.py:253`의 `quiet` 판정 | 먼저 몇 장이 걸리는지 세어 볼 것(B2 기록: 글자 "작게"에서 마을 그림 3장이 비정수) | S~M | 아님 |
| T4 | 띠 1000·1280에서 알림 3줄을 띄우고 `Toast`가 영웅·목표 링·단추 줄·말풍선과 안 겹침 | 새 파일 `Scenarios.Field.cs` | 지금은 1312px에서 단추·말풍선과만 봄. 통과할 것으로 보이나 미확인 | M | 아님 |
| T5 | 띠 위 단추의 화면 크기 ≥ 22×20(줌 3~6) | 새 파일 또는 `render.py` | 창 단추는 통과, 독 탭은 28×28이라 통과 | S | 아님 |
| T6 | 체력 막대 바탕과 그 뒤 평균색의 대비 ≥ 1.5:1 | `render.py` | 실패할 것(UI-10) → 그 수정과 함께 | S | 아님 |
| T7 | 툴팁이 가리키는 대상의 부모 카드를 50% 넘게 덮으면 경고 | `Scenarios.Ui.cs`의 툴팁 장면들 | 경고가 날 것(UI-39) | S | **예** |
| T8 | 알림 문구 전부를 가장 긴 인자로 띄워 420px 안인지 + `render.py:389`의 예외 없애기 | 새 시나리오 + `render.py` | 원문 측정으로는 12개가 넘침(문구가 바뀌어 다시 재야 함) | M | 아님 |
| T9 | 후반 장면 하나: 지역 38·Lv 800·숫자 "af"·적 3·기술 직후, 띠 1280 | 새 파일 | — | S | 아님 |
| T10 | 첫 화면을 바탕화면 합성 샷으로(`desk_clear_1920_first`) — 지금 `01_first_seconds`는 검은 바탕 | `Program.cs:48` | — | S | 아님 |
| T11 | 짧은 띠 끝 마감 그림 유무 | UI-09를 만들 때 같이 | — | S | 아님 |
| T12 | 팝업 Esc, Ctrl+화살표 | UI-23·24를 만들 때 같이 | — | S | **예**(`Scenarios.Ui.cs`) |

---

## 4. 인수인계 2·3번 중 코드로 확인되는 사실

**제목 — 세 가지가 아니라 네 가지가 섞여 있다**
| 이름 | 어디 | 보이는 곳 |
|---|---|---|
| 쥐굴 원정대 (Burrow Brigade) | `README.md:1`, `DESIGN.md:1` | 레포 첫 화면·기획서 머리(README 5줄에 "제목은 정하는 중"이라는 안내가 있음) |
| 다락방 원정대 / Attic Brigade | `Loc.cs:15` 키 `title` | **게임 화면 어디에도 안 쓰임**(`Assets/Scripts/Game`에서 `title`을 읽는 곳 0). 문서 `notes/concept.md:33·75`, `notes/README.md:24`의 임시 제목 |
| 도토리 찻집 / Acorn Teahouse | `Loc.Ui.cs:47` 키 `menu_title` → `UiRoot.cs:248` | 메뉴 창 제목줄(게임 안에서 보이는 단 하나의 제목). 지킴이 대사에도(`Loc.Content.cs:142`) |
| Burrow Brigade | `ProjectSettings.asset:16` `productName`, `Editor/BuildScript.cs:22`(`ExeName = "BurrowBrigade"`)·`:111`, `WindowTools.cs:742`(자동 실행 레지스트리 값 이름), `ci.yml:209·220·227·249`, `.github/scripts/itch_push.sh:19` | exe 이름, OS 창 제목·작업 표시줄, 세이브·로그 폴더(`AppData\LocalLow\Neogulee\Burrow Brigade`), 빌드 산출물 이름 |

정해지면 바꿀 곳은 `notes/platform.md:48`(C→E 요청)에 이미 모여 있다. 제품 이름을 바꾸면 세이브 폴더·레지스트리 키·자동 실행 값이 새 이름으로 갈린다.

**"이사"와 "이주"**: "이사"는 4곳 — `Loc.cs:200`(`migrate_title` "새 다락방으로 이사"), `:282`(`migrated`), `:341`(`help_3`), `Loc.Content.cs:104`(업적 "첫 이사"). "이주"는 문구 파일 6개에 38줄(탭 이름 `Loc.cs:45` 포함). **광석**: `Loc.cs:22` "광석 / Ore" 그대로.

**여유가 얇은 지표(2번)** — `reports/latest.md`(12-26 03:57 UTC, 36/36)와 대조: 엔딩 캐주얼 8.4h(`:11`), 적극형 5.7h(`:10`), 첫 이주 42.1분(`:9`), 주문 완료 7.49/시간(`:24`), 살림 맡기기 손실 9.9%(`:44`) — 표의 값과 같다. 48시드 값(8.1h, 48개 중 18개)은 다시 돌리지 않았다.

**3번 가운데 값으로 확인된 것**
| 인수인계의 말 | 코드 |
|---|---|
| 통합 때 바꾼 값 | `Balance.cs:28` `EnemyHpGrowth = 1.223`, `:38` `BossHpAtZone = { 9, 40, 40, 420 }`, `:183` `TableCost = { 1500, 20000 }`, `:187` `FreeSlotBaseCost = { 600, 1500 }`, `:304` `OrderGoldSeconds = 20`, `:306` `OrderKeys = 1`, `:310` `RegularGoldBonus = 0.02` |
| 살림 맡기기: 옛 세이브는 꺼진 채 + 한 번 안내, 해금은 이주 2회 | `SaveCodec.cs:157`(칸이 없으면 끔), `:159`(안내 깃발), `Balance.cs:261` `AutoSpendUnlockPrestiges = 2` |
| 세이브 형식 v5 | `GameState.cs:9` |
| 가보 반값 | `Balance.cs:175` `HeirloomRefitDiscount = 0.5`(장비 유지 작업이 없앨 값) |
| `MinAttackInterval` 하한 | 그런 값이 아직 없음(`notes/gameplay.md:485`에 "남김"으로만) |
| "집들이 손님" | 구현 없음 |

---

## 5. `origin/stream/ui-next` — 살릴 것 없음(전부 main에 이미 있음)

`git log origin/main..origin/stream/ui-next` = 4개, 갈라진 곳은 12-16의 `23a85a7`(B#3).

| ui-next 커밋 | 내용 | main의 같은 것 | 판정 |
|---|---|---|---|
| `77c7e8a` | 장비 비교(B#4) | **`641a3a2`**(PR #13, 12-16) — `git cherry`가 같은 패치로 봄(patch-id `13ea0770…` 동일) | 이미 있음 |
| `95ac78b` | 재능·건물·전통 툴팁(B#5) | **`c539c03`**(PR #17) — patch-id `b38fbbcc…` 동일 | 이미 있음 |
| `974a363` | 적 공격 동작(B#6) | **`af63e94`**(PR #20) — patch-id는 다르지만 `docs`·`notes`를 뺀 코드 줄 차이 0 | 이미 있음 |
| `ee81996` | `notes/ui.md`에 상태 4줄("Actions 결제 문제로 CI 대기, B#4~6은 ui-next에 쌓아 둠") | — | 낡음, 버림 |

- 왜 "main에 없는 커밋"으로 보였나: 12-16에 Actions가 결제 문제로 멈췄을 때 `stream/ui-next`에 쌓아 두었다가, 하나씩 `stream/ui`로 옮겨(해시가 바뀜) PR #13·#17·#20으로 머지했다. 옮기기 전 사본이 브랜치에 남은 것이다.
- 세 기능은 지금 main에서 모습만 바뀌어 살아 있다: 장비 비교 → `LootGear.CompareLine`(`LootGear.cs:486-489`, 샷 `08b_gear_compare`), 툴팁 → 샷 `22_tooltip_talent`·`22b`·`22c`·`22d`, 적 공격 동작 → `BattleView.Events.cs:47`(`ev.Lunge`, 샷 `18d_enemy_attack_frame`).
- 체리픽·다시 만들기 모두 필요 없다. 브랜치는 지워도 된다(원격 브랜치 40개 정리는 조율 채팅·사용자 몫 — 이번에 지우지 않았다). `stream/ui`의 남은 1개(`53c6f10`)는 인수인계에 적힌 대로 #202와 같은 수정이다.

---

## 6. 확인하지 못한 것
- **실제 Unity·Windows 전부.** "고쳐짐"은 코드와 (있으면) 가짜 런타임 검사를 본 것이다. 특히 PLAT-21(끌기 중 탐색기 호출)은 코드 경로로만 확인했고, UI-19는 미리보기 검사와 레포의 샷으로만 봤다.
- UI-37의 표는 코드 상수로 계산한 값이다(이번에 미리보기를 돌려 재지 않았다). 원문의 측정값 4개와 맞고 `docs/preview/00b_mini_compact.png`에 찍혀 있다.
- CORE-19(전멸 판정)의 재현은 벽 앞 세이브 한 가지(스테이지 395)에서 센 것이다. 다른 구간의 비율은 모른다.
- CORE-18의 재현은 .NET 8 + ICU 74다. Unity(Mono)의 문화권 동작은 모른다.
- UI-10·UI-38·N-3의 화면 지적은 레포에 올라가 있는 `docs/preview/*.png`(12-26 통합 때 것)를 본 것이다. 새로 렌더하지 않았다.
- UI-35(텍스처 캐시)가 긴 플레이에서 실제로 얼마나 느는지, PLAT-09·10의 실기 영향은 재지 않았다.
- 인수인계 2번의 48시드 엔딩 분포, `balance` 전체, 단위 테스트 실행은 하지 않았다(CPU는 밸런스 작업 우선 — 지시).
- `notes/analysis-1225/an-design*.md`의 수치는 다시 재지 않고 "기능이 들어갔나/값이 그대로인가"만 봤다.
- 증거 사본: `/home/claude/out/leftovers/`(`ui37_00b_mini_compact_main.png`, `ui19_07_tab_settings_main.png`, `ui38_ui10_roster_board_main.png`, `qa5_elite_giant_nameplate_main.png`, `core18_culture_probe.cs`, `core19_latewipe_probe.cs`, `n1_skill_unlocked_probe.cs`). 전부 레포의 `docs/preview`에서 복사한 것과 재현용 소스다.
