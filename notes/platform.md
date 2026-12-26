# 스트림 E — 플랫폼·빌드·CI

## 소유
`Game/GameRunner.cs`, `Game/WindowTools.cs`, `Game/WindowPlacement.cs`, `Game/SaveFiles.cs`, `Game/HitMask.cs`, `Game/TransparentUi.cs`, `Game/WindowGuards.cs`, `Resources/Platform/**`, `Game/SaveSystem.cs`, `Assets/Editor/**`, `Assets/Scenes/**`(BuildScript가 만드는 빈 씬 — 화면은 전부 코드에서 생성), `RatRpg/ProjectSettings/**`, `RatRpg/Packages/**`, `.github/**`, `tools/unitycheck/**`, `Core/Loc.Platform.cs`, `CLAUDE.md`.

## 검사
`bash tools/win32fake/run.sh`(창 코드를 고쳤을 때, 약 15초: Windows 가지를 가짜 user32로 실행) + 스텁 체크 + CI `unity-api-check`(실제 Unity 6000.5.6f1 DLL + Input System 소스 컴파일). Input System 버전을 바꾸면 manifest와 ci.yml의 `ref`를 같이.

## 백로그 (위에서부터) — 재설계 3 (근거: notes/benchmark.md)
### 2026-12-22 사용자 실기 지적 (체크리스트 1회차, 원인 미조사)
- P0. (12-25 `[hitch]` 로그·줄 시각 추가, 원인은 아직 모름) **게임이 한동안 멈췄다가 저절로 풀림(Windows "응답하지 않습니다")** (2026-12-23 21:50): 실행 중 갑자기 멈췄고 강제 종료 없이 1분 안팎에 풀림(정확한 시간 모름). 스크린샷 기준 지역 34(하수도), 전투 중, 띠 폭 약 1280px, 메뉴·팝업 닫힘. 직전 조작과 `Player.log`는 사용자에게 확인 → 원인 찾기 최우선. 로그(12-23)에 예외·오류·멈춘 흔적 없음, 줄에 시각이 없어 위치를 못 좁힘 → 로그 줄에 시각, 한 프레임이 2초 넘게 걸리면 직전 작업을 남기는 줄부터 추가.
- P1. (12-25 원인 찾아 고침: 기록 E18, 실기 재확인 필요) **창이 안 옮겨짐** (체크리스트 4.3 실패, 직전 빌드): 창 이동이 전혀 안 됨 → 땅·나무 등을 끌거나 Alt+드래그로 띠가 옮겨져야 함.
- P2. (12-25 코드 수정: 기록 E18, 실기 재확인 필요) **최소화 후 복원할 때 화면이 보이기까지 딜레이** (체크리스트 4.6, 동작은 함): 복원하면 바로 보이게 줄이기.
- P3. (12-25 코드 수정, 실기 재확인 필요: 기록 E16) **투명을 껐다 켜면 창이 작아지고 갇힘** (체크리스트 5.5 실패, 2026-12-23): 다시 켜면 작업 영역 전체 크기의 투명 창으로 돌아와야 함. 로그: 끈 뒤 `Window position 640,1092 1296x339 was off-screen` → 이때 크기 프리셋이 "화면 너비 띠"가 아니라 1280 폭 "바"였음. 두 번 켜고 끔.
- P4. (12-25 설정 버튼 연결됨, 띠 끝 손잡이만 남음) **띠 길이 조절·다른 모니터로·화면 공유 숨기기가 화면에 없음** (체크리스트 5.2·5.3·5.4 확인 불가, 2026-12-23): `BeginStripResize`/`EndStripResize`·`ResetStripLength`·`NextMonitor`·`HideFromCapture`와 문구 `settings_strip_*`는 있으나 부르는 UI가 없음 → 띠 끝 손잡이(B1), 설정 버튼(B2) 연결.
- P5. (12-25 오판 후보 하나 막음 + 로그에 창 클래스, 실기 재확인 필요) **항상 위가 들쭉날쭉함** (체크리스트 5.1 실패, 2026-12-23): 다른 창 위에 올라갈 때도 있고 아닐 때도 있음 → 전체화면 앱이 앞에 있을 때만 빼고 늘 위에 있어야 함. 재현 조건(어떤 창에서 가려지는지)은 사용자에게 확인. 로그: 약 30분 동안 `fullscreen app in front: yielding` 8회, 첫 30분 중 495초를 양보(항상 위 해제+2fps), 항상 위 재적용은 0회 → 전체화면 감지로 물러난 것이 유력. 실제 전체화면 앱이었는지 오판인지 확인.
- P6. (12-25 비활성 10 → 20fps, 실기 재확인 필요) **다른 창에 포커스가 가면 fps가 크게 떨어짐** (2026-12-23): 지금은 의도된 값(`WindowPlacement.FrameRate`: 포커스 30, 비활성 10, 커서가 그림 위면 잠시 30)이지만 눈에 띄게 끊겨 보임 → 옆에 켜 두고 보는 게임이라 비활성 fps를 올리고, CPU·GPU 사용률(체크리스트 9.1)로 확인. 로그: 10분 평균 9.9/10.2/5.1fps, 양보 중에는 2fps라 P5와 겹침.
- P7. (12-25 완료: 미리보기 한 바퀴 0줄) **로그가 `Missing sprite` 경고로 뒤덮임** (2026-12-23): 한 실행 340줄·765줄, 대부분 `hd_prop_deco_rock_b`/`puddle_b`/`grate_b` 반복 → 없어도 되는 그림은 경고하지 않거나 키마다 한 번만.
- P8. (12-25 원인 하나 확인해 고침: 기록 E19, 실기 재확인 필요) **관리 힙이 늘어나는 추세** (2026-12-23): 시작 7.7 → 19.0 → 25.3 → 29.4MB(10분 간격). 누수인지 GC 전 값인지 1시간 이상 로그로 확인.

옛 E8(창을 위로 키우기)은 **취소**: 큰 투명 창 + 클릭 통과가 더 단순하고 깜빡임 없음.
1. CI Windows 빌드: 라이선스 시크릿이 들어오면 exe 산출물 확인.

### 파밍·빌드 "보따리" (근거: notes/loot.md)
(L1 완료 — 아래 기록. A L2·B의 신호 연결만 남음)

## 요청 (다른 스트림 → E)
- [A→E] PLAT-23 남은 화면 몫(2026-12-26, review/core-fixes-3): 더 새 버전의 세이브가 있어 따로 저장할 때 알리는 문구가 없음(로그만). `SaveSystem.LastLoad.NewerKept`가 참이면 "더 새 버전에서 만든 세이브가 있어 그대로 두고 따로 저장합니다" 팝업 하나(새 문구라 visual PR). 읽을 것이 하나도 없어 새 게임으로 시작할 때는 `LastLoad`가 null이라 `SaveFiles`에 표시를 하나 더 둬야 함. → 완료(E21)
- [컨셉→E] CI 사용량: `on: push`와 `pull_request`가 둘 다 걸려 PR 브랜치는 같은 커밋이 두 번 돈다(최근 100회 중 35회). 문서만 바뀌어도 전체가 돈다. 실행당 약 16분(UI 미리보기 9~10, Unity API 4, 로직 2), 최근 하루 약 230분. 중복 제거·경로 필터 검토. 공개 레포라 지금은 무료이고, 비공개로 돌리면 Free 한도 2,000분/월. **[사용자 결정 대기: public 유지 여부, 라이선스 파일]** (2026-12-25) → 중복 제거·문서 건너뛰기·옛 실행 취소 완료(기록 E17), public·라이선스는 그대로 대기
- [컨셉→E] **[사용자 결정 대기: 제목]** 확정되면 제품 이름·창 제목·빌드 이름을 새 제목으로(지금 문구만 임시 "다락방 원정대 / Attic Brigade"). (2026-12-25)
- [G→E] 2026-12-20 (notes/game-feel.md 9절, [cross:E]): 전체 캔버스 드래그가 위아래로 커서를 따라감 — `ContentDrag(dx, dy)`, `WindowPlacement.DragEdge`(가장자리 24px 스냅, 그 밖은 `DockEdge.None`으로 떠 있음), `WorldInClient(..., floatY)`, `GameRunner.StripPlace`/`StripY`(prefs `strip_y`, 초기화 키에 추가). 창 모드(전체 캔버스 아님)의 `StripEdge`는 그대로(떠 있음 → 아래).
- [G→E] 2026-12-20 사용자 실기 "뒷 창이 클릭 될 때와 게임 창이 클릭 되는 경우가 불명확" (notes/game-feel.md 8절, [cross:E]): 클릭 판정을 **픽셀 알파**로(`PixelHit`: 프레임 끝 백버퍼 5x5 읽기, 같은 프레임에 `TickClickThrough`), 모달은 창 전체, 실패하면 `HitMask` 실루엣. 포커스 밖이라도 커서가 그려진 것 위면 2초 30fps(`GameRunner.TickHoverFrameRate`). `WindowTools.TryCursorClient`/`IsTransparent` 추가. 실기 체크리스트 4.1·4.1b·4.3 갱신. 남은 판단: 게임 클릭이 포커스를 가져가는 것(`WS_EX_NOACTIVATE`로 안 뺏게 할지 — 단축키는 포커스가 있어야 함).
- [G→E] 상자 고르기 없앰 (사용자 결정 2026-12-18 09:04: "선택 자체를 없애야지", 브랜치 review/no-chest-choice), [cross:E]: 상자가 쌓이지 않으니 `chest_full` 깜빡임 경로 삭제(`GameRunner.OnAttention`, `WindowPlacement.ShouldFlash`), sim의 "chest" 곁눈질 신호도 삭제.
- [G→E] 게임다움 재검토 (2026-12-18, notes/game-feel.md): CI logic 잡에 `tools/unitycheck/check_events.py` 단계 추가함([cross:E], 화면·소리 반응 없는 새 GameEventType이면 실패). 실기 체크리스트에 한 줄 부탁: "적 처치 때 튕겨 날아가며 동전이 돈 간판으로 날아가는가, 보스 처치 때 화면 사각형이 번쩍이지 않는가". → 완료(2026-12-18): 체크리스트 10.6
- [사용자 실기 2026-12-18 05:07 → E, 최우선]
  1. **"창 계속 재조절하는지 깜빡거림"**: 원인 미확정. 사용자에게 `Player.log`(%USERPROFILE%\AppData\LocalLow\Neogulee\Burrow Brigade\Player.log)를 받아 `[window]` 줄이 반복되는지 확인할 것. 코드로 본 의심 순서: ① 띠 창이 이제 **작업 영역 높이 전체**(UiRoot `StripHeight = int.MaxValue`) + 항상 위 → Windows가 우리 창을 "전체화면 앱"으로 보고 `SHQueryUserNotificationState`가 BUSY → 바탕화면(전면 창, 모니터 전체 크기)을 전체화면 앱으로 오인 → `Yielding` 켜짐 → 항상 위 해제 → BUSY 풀림 → 다시 항상 위…(1초 주기 반복). 확인: 로그의 "fullscreen app in front: yielding / gone" 반복. 대책: 전면 창이 바탕화면(Progman/WorkerW 클래스)·작업표시줄(Shell_TrayWnd)이면 무시, 상태 바뀜에 3초 히스테리시스. ② `KeepDocked`의 작업 영역 비교가 매 2초 바뀌어 `ApplyWindow`(SetResolution) 반복 — 로그에 크기 변경 반복 여부. ③ `TickClickThrough`의 확장 스타일 토글이 투명 창 다시 그리기를 일으키는지(커서 움직일 때만 깜빡이면 이것). → **처리(E12)**: ① 확정 대책 — 전경이 바탕화면·작업표시줄(`Progman`/`WorkerW`/`Shell_TrayWnd`/`Shell_SecondaryTrayWnd`)이거나 우리 프로세스 창이면 전체화면 앱으로 안 봄 + 양보 상태는 3초 유지돼야 바뀜(1초 핑퐁 불가). ② 자동 재적용은 모두 이유를 로그(`[window] re-apply: <이유>`)하고 20초에 4번 넘으면 60초 멈춤 + 경고. 테두리 보일 때 자동저장(20초)마다 '띠가 모니터 밖으로 삐져나옴'으로 재적용하던 느린 고리도 막음(드래그 직후에만 검사). ③ 항상 위 재적용도 30초 3번 제한. `[perf]` 줄에 창 동작 횟수(양보 전환·항상 위 재적용·재적용·클릭 통과 전환). 다음 Player.log로 원인 확정
  2. **"창 크기 바꾸면 서브 윈도우도 거기 갇혀버림"**: 메뉴 창은 게임 창 안에 그려지므로 사용자가 창을 줄이면(작은 프리셋·불투명 폴백) 메뉴가 잘림. 원칙: 메뉴는 **언제나 모니터 작업 영역 안 어디든** 떠야 함. 안: 투명이 되는 한 창은 항상 작업 영역 전체(띠의 위치·길이 설정은 그림 쪽 배치로 처리 — 띠 길이·여백을 창 크기 대신 B의 세계 영역 사각형으로), 창 크기 프리셋은 "띠 길이/높이" 의미로 바꿈. 불투명 폴백일 때만 메뉴가 열리는 동안 창을 위로 키움(아래 가장자리·전장 픽셀 고정). B와 나눌 경계: E = 창 크기·위치, B = 그 안 세계 사각형·메뉴 위치 고정(창 밖으로 안 나가게 클램프). → **처리(E13, E 쪽)**: 투명이 되는 동안 창 = 늘 작업 영역 전체, 띠는 그 안의 `GameRunner.WorldRect`(여백·가장자리·높이). 프리셋·띠 길이·드래그는 세계 사각형을 바꾸고 창은 안 움직임. 불투명일 때만 메뉴가 열리면 창이 위로 자람(아래 고정). B는 `WorldRect`에 배치 + `WorldRectChanged` 구독(요청 칸)
- [B→E] (2026-12-17, 사용자 지시로 B가 직접 고침 [cross:E] B#32) 띠 창 높이 상한 60% → **작업 영역 전체**(`WindowPlacement.StripHeight`), B는 `StripHeight = int.MaxValue`. 사용자: "창을 전체로 키워, 서브 윈도우가 화면 절반에 갇힌다". 이제 창 = 작업표시줄 위 화면 전체, 그림 없는 곳은 투명·클릭 통과가 전제. E 확인 부탁: ① 실기에서 전체 높이 투명 창의 클릭 통과(빈 하늘·바탕화면 아이콘 클릭·드래그) ② 성능(합성 비용) ③ 항상 위 + 전체 화면 창이 다른 앱 포커스·Alt+Tab에 주는 영향. 문제가 있으면 메뉴가 열릴 때만 키우는 방식(UiRoot.PanelOpen 보고)도 B는 대응 가능. → E 확인(E#11, 2026-12-17): 코드상 문제 없음 — 띠 배치(`StripRect`)가 높이를 작업 영역으로 자르고, 클릭 통과는 실루엣/사각형 판정 그대로. 실기 항목 4.7(전체 높이 빈 곳·바탕화면 아이콘 클릭·드래그), 9.1(GPU, 활성/비활성), 4.8(Alt+Tab·포커스) 추가. 문제가 보이면 메뉴 열 때만 키우는 방식으로 전환
- [사용자 → E] "다른 창 열었다고 아래로 내려가는 게 정상이냐" → 조정 채팅이 `AlwaysOnTop` 기본값을 켬으로 바꿈(PR fix/ontop-default; 저장값이 없는 사람만 영향, 전체화면 앱 양보는 그대로). E 확인할 것: 탐색기·작업표시줄 클릭 뒤에도 맨 위가 유지되는지(필요하면 포커스 잃을 때 TOPMOST 재적용), 최대화된 창 아래쪽을 띠가 가리는 문제(빈 곳은 클릭 통과라 괜찮은지) 실기 체크리스트에 추가. → 완료(E#11): 1초마다 `WindowTools.EnsureTopmost` — TOPMOST가 빠졌으면 다시 켜되, 전경이 자체로 TOPMOST(시작 메뉴·트레이 플라이아웃·다른 고정 앱)일 땐 건드리지 않음. 전체화면 양보 중엔 안 함. 실기 5.1·5.1b 추가
- [사용자 실기 스샷 2026-12-17 → E] (1) 창 전체에 옅은 하늘색 막: 투명 모드에서 카메라 배경을 (하늘 RGB, 알파 0)으로 지워서 DWM 미리곱 합성에 RGB가 더해짐 → 조정 채팅이 `GameRunner.ApplyTransparentWindow`에서 (0,0,0,0)으로 바꿈(PR fix/transparent-clear-black). (2) 같은 이유로 **반투명 픽셀**(원경 옅은 실루엣, 글자 가장자리, 그림자)이 실제보다 밝게/뿌옇게 보일 것: uGUI 기본 셰이더는 알파 채널도 SrcAlpha로 섞어 저장 알파가 a²가 됨. 투명 모드용 UI 머티리얼(셰이더 사본, `Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha`)을 Resources에 두고 UiKit이 만드는 Graphic에 적용하는 방안 검토(UiKit은 B 소유 → B와 나눠서). 실기 체크리스트에 "원경이 뿌옇지 않은지" 추가. → (2) 완료(E#11): `Resources/Platform/UiPremulAlpha.shader`(uGUI 기본 UI 셰이더와 같은 입력, 알파만 `One OneMinusSrcAlpha`) + `TransparentUi.Apply` — 투명 동안 기본 머티리얼을 쓰는 모든 Graphic을 바꾸고 1초마다 새로 생긴 UI도 잡음, 끄면 되돌림. B 소유 UiKit은 건드리지 않음. 실기 3.1b 추가
- [사용자 요구 → E, B R4와 짝] 메뉴를 열 때 전투 화면을 밀지 말고 **창 하나 더 뜨는 것처럼**. Unity 독립 실행형은 OS 창을 하나 더 만들기 어려우므로: 메뉴 팝업이 들어갈 만큼 투명 창 높이를 확보(평소 띠 높이 + 팝업 최대 높이, 위쪽은 전부 투명·클릭 통과라 보이지 않음). 높이 증가가 부담이면 팝업이 열린 동안만 위로 키우되 **아래 가장자리와 전장 픽셀 위치는 절대 안 움직이게**(옛 E8을 이 조건으로 부활). 판단은 E. → B 쪽 연결함 (B#30, 2026-12-17): `WindowTools.StripHeight = (300 + 330) × UiZoom` — 아래 300이 전장(메뉴와 무관하게 고정), 위 330은 메뉴 창이 뜨는 투명 허공(평소엔 빈 곳 = 클릭 통과). 창이 이보다 낮으면(불투명 폴백·60% 상한) 메뉴는 전장 위에 겹쳐 뜸. E 판단: 평소엔 낮게 두고 메뉴가 열릴 때만 키우는 쪽을 원하면 `UiRoot.PanelOpen`을 보고 높이를 정하면 됨(B는 창 크기 변화에 맞춰 다시 배치함). → E 판단(E#11): B 방식(늘 전체 높이, 위는 투명 허공) 유지 — 창 크기를 바꾸지 않아 깜빡임·재배치가 없음. 실기에서 성능·포커스 문제가 나오면 그때 "메뉴 열 때만 키우기"
- [B→E] 정수 UI 배율(B R2): 캔버스가 이제 `ConstantPixelSize` + `scaleFactor = UiRoot.Current.UiZoom`(1/2/3, 자동 = 모니터 높이 ≥ 2000이면 2). 창 높이(띠 300)가 배율에 비례해야 함 — 2배면 600, 3배면 900. → E-R1 훅(`StripHeight`/`OpaqueStripHeight`)으로 B가 직접 연결함, 요청 불필요. 1000×280 "작게"는 이제 실제로 1배(예전엔 0.78배로 줄어 보였음) (2026-12-17) → 확인(E#11)
- [B→E] E5 작업표시줄 깜빡임용 이벤트(B3): `UiRoot.AttentionWanted += what => ...` (static event, string). 켜지는 순간 한 번씩: `"migrate"`(이주 적기 — 자동 이주 꺼짐 + 도토리 +1 이상 + 이주 탭 조언과 같은 `AutoPlayer.ShouldPrestige`), `"cart"`(치즈 수레 등장, "알림: 중요한 것만"이면 안 옴), `"wall"`(벽에 막혀 힌트가 나감), `"ending"`. 제안: 창이 비활성일 때 migrate·wall·ending만 깜빡(cart는 15초면 사라져 늦음) — 판단은 E (2026-12-17) → 완료 (E5): 제안대로 + 90초 간격 제한(엔딩은 예외), 전체화면 앱 양보 중엔 안 깜빡임. 설정 토글 `GameRunner.FlashTaskbar`, 문자열 `settings_flash`/`_hint`
- [B→E] 투명 모드 그리기 쪽 준비됨(B2): `UiRoot.Current.SetTransparent(bool)` — 하늘·언덕·하늘 소품·헤더 그늘을 끄고 전장 글자에 외곽선, 배경 이미지 알파 0(다시 만듦). 클릭 통과용 `UiRoot.Current.IsInteractiveAt(Vector2 화면픽셀, 왼쪽 아래 원점)` — 팝업이 떠 있으면 창 전체, 그 외엔 패널/레일·전장 헤더(나중 드래그 손잡이)·캐릭터·수레 위만 true. 설정 버튼은 E3(창 알파·클릭 통과)가 들어올 때 붙일 테니 준비되면 알려 주세요(그 전엔 하늘 자리가 카메라 배경색으로 보임) (2026-12-17) → 완료 (E3): 설정 토글은 `GameRunner.Transparent`(get/set, 켜면 테두리 없음 강제, 지원 안 되면 스스로 불투명으로 되돌림). 클릭 통과는 GameRunner가 매 프레임 `IsInteractiveAt`으로 처리하므로 B는 토글만 붙이면 됨
- [B→E] 창 크기 프리셋 재정의(B1): 관리 패널이 이제 캔버스 안에서 접히고(기본 접힘, `UiRoot.PanelOpen`), 넓어진 전장에선 캐릭터가 가운데로 옮겨감(`BattleView.SceneOffset`, 어떤 폭이든 대응). 그래서 제안: `SizePreset` = 띠 1280×300(기본) / **화면 너비 띠**(작업 영역 폭 × 300, 작업표시줄 위 가장자리에 붙임 — 목표 폼팩터) / 소형 1000×280. 하늘만 넓어지는 "큰 창" 1280×640은 제거. 설정 버튼 문구(`size_*`, Loc.cs)는 B가 맞춤. 테두리 없는 창(E1) 뒤엔 B가 최소화·닫기·항상 위 버튼과 헤더 드래그를 붙일 테니 `WindowTools`에 `Minimize()`, `Close()`, `BeginDrag()/DragBy(dx,dy)` 공개 함수 부탁 (2026-12-17) → 완료 (E#8): `SizePreset.FullWidth`(값 2, 옛 Large 자리) = 작업 영역 폭×300, 기본 아래 도킹, 폭은 저장 안 하고 늘 모니터를 따라감(작업표시줄·모니터 바뀌면 다시 맞춤). 띠 = 1280×300. `Minimize()`·`Close()` 추가. 드래그는 `DragBy(dx,dy)` 대신 `BeginDrag()/Drag()/EndDrag()` — UI 델타는 창이 커서를 따라 움직이는 동안 0 근처로 흔들려서 화면 커서 절대좌표로 따라감
- [C→E] 앱 아이콘 크기별: `Assets/Art/icon_<16|24|32|48|128|256|512|1024>.png`(정확한 크기, 점 필터, 밉맵 없음; `tools/appicon.py`가 생성). `BuildScript.ApplyPlayerSettings`에서 `PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application)` 순서대로 같은 크기 파일을 골라 `SetIcons(NamedBuildTarget.Standalone, …, IconKind.Application)` 해주면 작은 크기가 뭉개지지 않음(없는 크기는 가장 가까운 큰 것). `icon.png`(256)는 새 그림으로 바뀌었고 지금 코드도 그대로 동작. 실제 Unity 확인 목록에 "작업표시줄·Alt+Tab 아이콘이 16/32에서 쥐 얼굴로 보이는지" 추가 부탁 (2026-12-17) → 완료 (E#9): `BuildScript.ApplySizedIcons` — `GetIconSizes(Standalone, Application)` 슬롯마다 `PickIconSize`(같은 크기 → 가장 가까운 큰 것 → 최대)로 `icon_N.png`, 하나라도 없으면 경고 후 기본 아이콘 유지. 체크리스트 추가함
- [A→E] `GameEventType.ChestReady`(A=대기 상자 수 1~3)가 `AttentionWanted("chest")` 신호입니다. 설계상 "알림: 중요한 것만"에선 A==3(가득)일 때만 깜빡임 (2026-12-17) → 완료(L1 보강, 2026-12-18): E가 `"chest"`를 받으면 `Game.ChestsWaiting >= Balance.ChestMax`일 때만 `chest_full`로 보고 깜빡(90초 제한). B는 `"chest"`만 올리면 됨 — 앞서 B에 낸 `chest_full` 요청은 정정
- [C→E] 제목이 정해지면 같이 바꿀 곳(지금은 전부 Burrow Brigade): `ProjectSettings.asset` productName, `Editor/BuildScript.cs` productName·`ExeName`, `.github/workflows/ci.yml` buildName·아티팩트 이름, `.github/scripts/itch_push.sh`, `WindowTools.cs` 자동 실행 값 이름 `RunValue`(바꾸면 옛 값 지우기 필요), README 빌드·itch 절, `Player.log`·레지스트리 경로를 적은 노트. 게임 안은 `title`(다락방 원정대 / Attic Brigade, 지금 화면에 안 쓰임)과 메뉴 제목줄 `menu_title`(도토리 찻집 / Acorn Teahouse) 둘로 갈려 있다. (2026-12-25)

## 기록
### E1 창 위치 기억 + 화면 밖 복구 (2026-12-16)
- 크기: 창은 리사이즈 불가(`resizableWindow: 0`)라 크기 = 프리셋(띠/작게/크게), 프리셋은 이미 `window_preset`으로 기억됨.
- 위치: 프리셋마다 따로 `window_pos_<프리셋>_x/_y/_ok`(PlayerPrefs)에 저장. 시점은 자동저장(20초)·포커스 잃음·종료·프리셋 변경 직전. 최소화(-32000)·최대화 상태는 저장 안 함, 크기 적용 중(2프레임)에도 저장 안 함.
- 복구: 시작/프리셋 변경 시 저장된 위치를 `MonitorFromRect(NEAREST)`의 작업 영역 안으로 끌어옴(모니터 분리·해상도/배율 변경 대비). 저장 위치가 없으면 띠 프리셋은 기존처럼 하단 도킹 — 이제 주 모니터가 아니라 **창이 있는 모니터** 기준.
- 순수 계산은 `Game/WindowPlacement.cs`(UnityEngine 미참조): 클램프·겹침·가장 가까운 영역·하단 도킹. 임시 콘솔로 7케이스 확인(모니터 분리, 걸침, 영역보다 큰 창, 두 번째 모니터 도킹 등).
- 사용자 확인 필요(실기): 듀얼 모니터에서 오른쪽 모니터에 두고 종료 → 모니터 분리 후 실행 시 주 모니터로 돌아오는지.
- 진행: PR #3에서 CI 4잡(unity-api-check 포함) 초록 확인 → main이 다른 스트림 머지로 앞서가 rebase(ui.md 요청 칸 충돌만, 양쪽 유지) → 재푸시 후 **GitHub Actions가 결제 문제로 잡을 시작하지 않음**("recent account payments have failed or your spending limit needs to be increased", 모든 스트림 브랜치 동일). CI 초록 전 머지 금지 규칙대로 PR #3은 열어 둠. 결제가 풀리면 PR #3 Re-run → 초록 → 머지.
- 참고: UI 미리보기 시드 8041에서 수레 클릭 검사가 드물게 실패(main에서도 재현) → notes/ui.md 요청 칸에 [E→B]로 넘김.
- 정정: 위 "리사이즈 불가"는 ProjectSettings 값이고, 빌드 때 `BuildScript.ApplyPlayerSettings`가 `resizableWindow = true`로 덮는다 → 크기 기억은 백로그로.
- PR #3 머지(결제 문제는 레포 public 전환으로 해소). CI 초록을 막던 UI 미리보기 수레 플레이크(시드 8041·8072)는 원인이 테스트 쪽 자연 등장 타이머라 `[cross:B]` 한 줄로 고침.

### E2 Windows 빌드 준비 (2026-12-16)
- 버전: `BuildScript.BaseVersion = "0.1"` 한 곳. CI는 `-buildNumber ${{ github.run_number }}` → `0.1.N`, `v*` 태그 푸시는 태그가 버전(`-buildVersion`), 로컬은 `0.1.0-dev`. game-ci가 자기 인자(`-buildVersion none`)를 먼저 넘기므로 `GetArg`는 **마지막** 값을 쓰게 바꿈. ProjectSettings `bundleVersion`도 `0.1.0-dev`로 맞춰 에디터 열 때 diff가 안 생기게.
- 빌드 성공 시 exe 옆에 `version.txt` → CI가 아티팩트 이름 `BurrowBrigade-Windows-<버전>`에 사용(3번 itch.io 업로드도 재사용 예정). `*_DoNotShip` 폴더 제거, exe 없으면 실패.
- `unity` 잡: main 푸시·태그·수동 실행에서만(라이선스 활성화·15분 절약), 6000.5 이미지용 디스크 비우기 추가, `unityVersion` 명시, 캐시 키에 플랫폼.
- README에 라이선스 시크릿 가이드(Personal: `.ulf` 경로 3 OS, Pro: serial, 좌석 반환) + 버전·태그 사용법. game.ci 활성화 문서(2026-12 기준) 확인.
- actionlint 통과. 실제 빌드는 시크릿이 있어야 확인 가능.
- **사용자 할 일**: README "Windows 빌드"대로 시크릿 3개 등록 → Actions → CI → Run workflow(main) → 아티팩트 zip 받아 실행 확인.
- [E→B] 요청: 설정 탭 하단에 `Application.version` 표시(버그 제보용).
- PR #29 머지. 교훈: rebase 때 notes 충돌을 "양쪽 유지"로 자동 해결하면 B가 정리한 요청 줄이 되살아남 → notes 충돌은 main 쪽을 받고 내 줄만 다시 얹는다(요청 칸 **맨 위**에 넣으면 B의 끝줄 편집과 덜 부딪힘).

### E3 itch.io 배포 (2026-12-16)
- `.github/scripts/itch_push.sh <빌드폴더> [--dry-run]`: exe·version.txt·`ITCH_GAME`(소문자 user/game)·키 검사, `*_DoNotShip` 제거, version.txt를 BOM·개행 없는 한 줄로 정리, butler 없으면 broth에서 받기(`BUTLER_VERSION`으로 고정 가능), `push <dir> <game>:windows --userversion-file`.
- CI `itch` 잡: `unity` 잡 출력(`built`, `version`)을 받아 같은 이름 아티팩트를 내려받아 업로드. 조건은 `v*` 태그 또는 수동 실행 `publish_itch` 체크 + 시크릿 `BUTLER_API_KEY` + 변수 `ITCH_GAME`. 없으면 요약 안내 후 건너뜀.
- 검증: shellcheck·actionlint 통과(ui-preview 루프 변수 따옴표 경고도 정리). 가짜 butler로 실패 4경로·성공 경로·CRLF 버전 파일 정리 확인. 실제 업로드는 키가 있어야 확인 가능.
- **사용자 할 일**: README "itch.io 배포" 1~4 (게임 페이지 생성, API 키 → `BUTLER_API_KEY`, 변수 `ITCH_GAME`, 태그 푸시). Windows 빌드 시크릿(E2)이 먼저 있어야 함.

### E4 세이브 백업 회전 + 손상 복구 알림 (2026-12-16)
- `Game/SaveFiles.cs`(UnityEngine 미참조): `save.json`은 임시 파일에 쓰고 `Flush(true)` 뒤 교체. 교체 직전 `save.json → bak1 → bak2 → bak3` 회전, 단 **10분에 한 번**만(20초 자동저장마다 돌리면 백업 3개가 1분 안에 다 덮임).
- 불러오기 순서: `save.json` → `save.json.tmp`(교체 중 꺼짐 = 가장 최신이라 조용히 사용) → bak1~3 → 옛 빌드의 `save.bak.json`. 빈 파일·파싱 실패는 건너뜀. `save.json`이 깨졌으면 `save.corrupt.json`으로 보관(원인 조사용). 첫 회전 때 옛 `save.bak.json` 정리. 데이터 초기화는 전부 삭제.
- 백업에서 불러오면 시작 시 "세이브 복구" 팝업(오프라인 팝업 위): 몇 전 백업인지 + 그 사이는 오프라인 진행으로 채움. 문자열은 `Loc.Platform.cs`.
- 검증: 임시 콘솔 15케이스(첫 실행, 회전 간격, 3개 유지, 손상·빈 파일·깨진 bak1, 교체 중 꺼짐, 옛 백업, 전부 손상, 초기화) 통과. 미리보기에 임시 샷을 넣어 팝업 한/영 둘 다 넘침 없음 확인 후 되돌림. 미리보기 실행에서 `save.bak1.json` 생성 확인.
- [E→B] 요청: 복구 팝업 미리보기 샷.

### E5 시작 시간·메모리 점검 (2026-12-16)
- `GameRunner`가 시작 단계별 시간을 `[startup]` 한 줄로 로그: 미리보기(.NET, 첫 실행 JIT 포함) 기준 `load 26ms, sfx 57ms, ui 36ms, offline 0ms, first-frame 2ms, music 124ms, total ~245ms`. 스프라이트는 이미 키별 캐시+지연 생성(SpriteFactory)이라 ui 단계에 포함.
- 가장 큰 비용인 첫 음악 루프 생성(2클립)을 **첫 프레임 뒤**로 미룸(`StartMusicAfterFirstFrame`) → 창이 ~0.12초 먼저 그려지고 음악은 바로 뒤 시작. 첫 프레임 중 바이옴 이벤트가 먼저 오면 PlayBiome의 같은 키 무시로 중복 없음.
- `[perf]` 10분마다 관리 힙 + 지역 로그(긴 방치 세션 누수 확인용). 미리보기 수치(~130MB)는 가짜 런타임이 소리·텍스처를 관리 배열로 들고 있어 실제와 다름 → 실제 값은 Unity Player.log에서 확인.
- 음악 캐시 무한 증가(키당 ~4MB, 최대 ~100MB)와 샘플 계산 스레드화는 D 소유(`Music.cs`) → `notes/audio.md` 요청 칸에 수치와 함께 넘김.
- **사용자 확인(실기)**: 빌드 실행 후 `%USERPROFILE%\AppData\LocalLow\Neogulee\Burrow Brigade\Player.log`에서 `[startup]`·`[perf]` 줄 확인 → 숫자를 알려주면 다음 조치 판단.

### E6 창 크기 기억 (2026-12-16)
- 빌드는 리사이즈 가능 → 프리셋마다 클라이언트 크기(`Screen.width/height`)를 `window_size_<프리셋>_w/_h/_ok`에 저장(위치와 같은 시점). 시작·프리셋 변경 때 저장값 우선, 없으면 프리셋 기본.
- 복구 시 `WindowPlacement.ClampSize`로 [640×200, 모니터 너비 × (높이−80)] 안으로(작은 모니터로 옮겨도 화면 안). Alt+Enter 전체화면 크기는 저장 안 함, 최소화 중도 저장 안 함.
- 주의: 한 번 저장되면 프리셋 기본값을 나중에 바꿔도 그 사용자에겐 저장값이 우선. 기본값을 바꿀 땐 키 이름을 바꾸면 초기화됨.
- 검증: 임시 콘솔 클램프 3케이스 추가(총 10) 통과, 스텁·미리보기 통과. 실기 확인 필요: 창을 끌어 키운 뒤 재시작 → 같은 크기·위치.

### E0 빌드 씬·메타 커밋 + 프로젝트 구조 검사 (2026-12-17)
- main에 `Assets/Scenes/Main.unity`가 없었음(`Scenes.meta`만, `EditorBuildSettings` 비어 있음) → 새 클론은 빈 Untitled 씬으로 열리고, 배치 빌드는 `EnsureScene`이 매번 새로 만들어 GUID가 흔들림. 카메라만 있는 최소 씬(+meta, GUID 고정)을 커밋하고 빌드 목록 0번에 등록. 게임은 `GameRunner`의 `RuntimeInitializeOnLoadMethod`로 코드 생성이라 씬은 비어 있어도 됨.
- 에디터 첫 로드 때 씬이 Untitled(경로 없음·수정 없음)면 Main을 자동으로 연다(`OpenMainSceneIfUntitled`) → 클론 후 바로 Play.
- 빠져 있던 `Core/Loc.{Content,Gameplay,Platform,Ui}.cs.meta` 커밋(없으면 사람마다 다른 GUID가 생김).
- `tools/unitycheck/check_project.py`(라이선스 불필요)를 CI logic 잡에 추가: 빌드 씬 존재·등록·GUID 일치·0번, 씬 YAML 참조 무결성·MainCamera, 모든 에셋↔meta 짝, GUID 중복. main 상태로 돌리면 6건을 잡는 것 확인.
- 경위: 이 변경은 2026-12-16 23:01에 이 작업 폴더에 미커밋으로 남아 있던 것(다른 세션 추정)을 main 위로 옮겨 검토·검증 후 이어받음.

### E1(데스크탑) 테두리 없는 창 (2026-12-17)
- `WindowTools.SetBorderless(on)`: `GWL_STYLE`에서 캡션·리사이즈 테두리·최대화 빼고 `WS_POPUP`. `WS_SYSMENU|WS_MINIMIZEBOX`는 남김(작업표시줄 버튼 클릭 최소화·Alt+F4 유지). 바꾸기 전 클라이언트 영역의 화면 위치·크기를 재고 `AdjustWindowRectEx`로 새 스타일의 바깥 사각형을 계산해 `SWP_FRAMECHANGED` → 게임 화면이 튀거나 크기가 바뀌지 않음. 끄면 반대로 일반 창.
- `GameRunner.Borderless`(PlayerPrefs `window_borderless`, 기본 켜짐). Unity가 해상도 변경 때 프레임을 다시 만들 수 있어 `ApplyWindow`에서 크기 적용 2프레임 뒤 매번 다시 적용 → 그다음 위치 복구/도킹.
- 이동: UI용 `BeginDrag/Drag/EndDrag`(화면 커서 절대좌표 기준이라 창이 움직여도 오차 없음) + UI 없이도 되는 **Alt+드래그**(`TickAltDrag`, 창이 전경이고 커서가 창 안일 때만; `GetAsyncKeyState`라 Input System·가짜 런타임과 무관). 드래그가 끝나면 GameRunner가 위치 저장.
- 설정 문자열 `settings_window_frame`/`_hint`를 `Loc.Platform.cs`에 추가, UI 연결은 B(요청 칸). 닫기 버튼이 생길 때까지는 Alt+F4·작업표시줄 우클릭.
- 검증: 스텁·실제 Unity DLL 타입체크 둘 다 `UNITY_STANDALONE_WIN` 정의로 Win32 블록까지 컴파일. 동작은 실기 전용 → `real-unity-checklist.md` "창"에 4줄 추가(+E 이전 항목 위치·크기·로그·씬 4줄).
- 알려진 한계: 보이는/안 보이는 전환 때 저장된 바깥 좌표가 테두리 두께만큼 어긋날 수 있음(다음 저장에서 바로잡힘). DPI 배율이 다른 모니터 사이 이동은 Windows가 처리(Unity 기본 DPI 인식).

### E2(데스크탑) 작업표시줄 위 도킹 (2026-12-17)
- 도킹 영역 = 창이 있는 모니터의 작업 영역(`rcWork`라 작업표시줄이 아래·위·옆 어디든 제외됨). 작업표시줄 자동 숨김이면 `SHAppBarMessage(ABM_GETAUTOHIDEBAREX)`로 그 가장자리를 찾아 2px 비워 둠(마우스로 작업표시줄을 다시 띄울 수 있게, 항상 위일 때도).
- 끌기 자석: 드래그 중 영역 위/아래 가장자리 16px 안이면 붙고, 좌우도 16px 안이면 맞춤. 영역 밖(다른 모니터 쪽)은 건드리지 않아 모니터 사이 이동 가능.
- 붙은 가장자리(`DockEdge` 없음/아래/위)를 프리셋별 `window_pos_<p>_edge`에 저장 → 다음 실행엔 그 날의 작업 영역 같은 가장자리에 붙임(작업표시줄을 옮겼거나 해상도가 바뀌어도).
- 2초마다 `KeepDocked`: 붙어 있는 창이고 **도킹 영역이 바뀌었을 때만**(작업표시줄 이동·자동 숨김 전환·해상도/배율·Win+Shift+화살표로 다른 모니터) 다시 붙임 → 사용자가 떼어 놓은 창과 싸우지 않음.
- 순수 계산 `WindowPlacement.DockTo/EdgeOf/Snap/ReserveAutoHide`, 임시 콘솔 8케이스 추가(총 18) 통과: 10px 위 → 아래 붙음, 가운데 안 붙음, 모서리, 다른 모니터 X 유지, 왼쪽 작업표시줄, 자동 숨김 2px, 영역보다 큰 창.

### E8 창 크기 프리셋 재정의 + 최소화·닫기 (B 요청, 2026-12-17)
- `SizePreset { Bar=0 1280×300, Compact=1 1000×280, FullWidth=2 작업영역폭×300 }`. 저장값 2(옛 Large 1280×640)는 자연스럽게 FullWidth로 바뀜. FullWidth·Bar는 저장 위치가 없으면 아래 도킹, FullWidth는 크기 기억에서 높이만 사용.
- `KeepDocked`가 도킹 영역 변화를 알려주면 FullWidth는 `ApplyWindow`를 다시 돌려 폭까지 맞춤.
- `WindowTools.Minimize()`(ShowWindow SW_MINIMIZE), `WindowTools.Close()`(Application.Quit → 기존 OnApplicationQuit 저장). 스텁·가짜 런타임에 `Application.Quit` 한 줄씩([cross:B], 가짜는 호출 횟수 기록).
- 설정 문구(`size_large` → 화면 너비 띠)는 B가 맞추기로 함.

### E9 크기별 앱 아이콘 (C 요청, 2026-12-17)
- 기본 아이콘(`icon.png`, Unknown/Any)은 그대로 두고, Standalone Application 슬롯마다 손으로 그린 같은 크기 파일 사용. 크기 고르기는 순수 함수 `PickIconSize`(임시 콘솔 8케이스 통과: 20→24, 64→128, 2048→1024, 1→16 등). 스텁에 `GetIconSizes` 추가. 실제 슬롯 목록은 Unity 버전이 정하므로 실기 확인.
- 곁가지: PR #61 CI에서 UI 미리보기 `GlanceSignals`가 시드 8274로 실패(main에서도 재현) → 테스트 보강을 만들었으나 B가 같은 검사를 동시에 고치고 있어(B#24·#66) 내 변경은 버림. 최신 main에서 8274·8249·8041 통과 확인.

### E3(데스크탑) 투명 배경 + 클릭 통과 (2026-12-17)
- 창: `DwmExtendFrameIntoClientArea(-1)`로 DWM이 창을 픽셀 알파로 합성. 카메라는 단색 클리어 알파 0(색은 유지, 끄면 알파 1). 빌드는 `useFlipModelSwapchain=false` + Windows 그래픽 API를 **D3D11만**(플립 모델·D3D12에선 알파가 안 나옴). 실행 중 D3D11이 아니거나 DWM 호출이 실패하면 경고 후 불투명으로 되돌림(B의 그리기도 끔).
- 클릭 통과: 투명 모드 동안 `WS_EX_LAYERED`(알파 255라 보이는 건 그대로)를 켜 두고, 매 프레임 커서를 클라이언트 좌표(왼쪽 아래 원점)로 바꿔 `UiRoot.IsInteractiveAt` → 아니면 `WS_EX_TRANSPARENT`를 켜 클릭이 뒤 창으로. 버튼을 누르고 있는 동안·드래그 중엔 바꾸지 않음(클릭이 반쯤 넘어가는 일 방지). 커서가 창 밖이면 그대로. 비활성 창 10fps에서도 0.1초 안에 반응.
- `GameRunner.Transparent`(값은 B의 `transparent_bg` PlayerPrefs): 켜면 테두리 없음 강제, "테두리 보이기"를 켜면 투명이 꺼짐. 시작 시 테두리 처리 직후 적용. 클릭 판정 대리자는 캐시(프레임당 할당 0).
- 스텁: `SystemInfo.graphicsDeviceType`, `Rendering.GraphicsDeviceType`, `PlayerSettings.useFlipModelSwapchain/SetGraphicsAPIs/SetUseDefaultGraphicsAPIs`. 실제 이름은 unity-api-check(실제 DLL)가 확인.
- 참고: kirurobo UniWindowController(MIT)의 DWM 알파 방식과 같은 원리, 코드는 직접 작성.

### E4(데스크탑) 다른 일 배려 (2026-12-17)
- 1초마다 `ApplyFramePolicy`: `WindowPlacement.FrameRate(포커스, 최소화, 남의 전체화면)` → 최소화·전체화면 앱 밑 2fps / 비활성 10 / 활성 30(기존 정책을 한 곳으로). 시뮬레이션은 고정 스텝 따라잡기라 그대로 진행.
- 전체화면 판정: 셸의 방해 금지 상태 `SHQueryUserNotificationState`(BUSY·D3D 전체화면·프레젠테이션) **그리고** 전경 창이 우리 창이 있는 모니터를 다 덮을 때(다른 모니터의 전체화면 영상엔 반응 안 함). 그동안 `GameRunner.Yielding = true`, 항상 위였다면 잠시 내려가고(게임을 가리지 않게) 끝나면 복귀. 로그 `[window] ... yielding`.
- `[perf]` 줄에 CPU(한 코어 대비 %, `Process.TotalProcessorTime` 차이), 평균 fps, 양보·최소화한 초 추가. GPU 사용률은 API가 없어 작업 관리자로(체크리스트).
- [E→D] 요청: 양보 중(`GameRunner.Yielding`) 소리 정책은 D 판단.

### E5(데스크탑) 작업표시줄 깜빡임 (2026-12-17)
- `UiRoot.AttentionWanted`(B3) 구독 → `WindowPlacement.ShouldFlash`: 켜져 있고·창이 비활성이고·전체화면 앱 양보 중이 아닐 때, `migrate`·`wall`은 90초에 한 번까지, `ending`은 항상, `cart`는 안 함(15초면 사라짐). `FlashWindowEx(FLASHW_TRAY, 3번)` → Windows가 그 뒤 창을 열 때까지 주황 강조 유지.
- 설정 `GameRunner.FlashTaskbar`(PlayerPrefs `flash_taskbar`, 기본 켜짐), 문자열 `settings_flash`/`_hint`(B가 "창" 묶음에 연결). 정적 이벤트라 `OnDestroy`에서 구독 해제.
- 판단 함수 7케이스 임시 콘솔 통과.

### E6(데스크탑) Windows 시작 시 자동 실행 (2026-12-17)
- `WindowTools.AutoStart`(get/set, 기본 꺼짐): `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`의 값 `Burrow Brigade` = 따옴표 친 exe 경로(`GetModuleFileNameW`). 관리자 권한 불필요. Unity의 .NET Standard 2.1엔 `Microsoft.Win32.Registry`가 없어 advapi32 `RegSetKeyValueW/RegDeleteKeyValueW/RegGetValueW` 직접 호출.
- 시작할 때 `RepairAutoStart`: 켜져 있는데 경로가 다르면(새 빌드를 다른 폴더에 풀었을 때) 지금 exe로 고침.
- `SupportsAutoStart`(Windows 빌드만 true) — B는 이게 true일 때만 토글 표시. 문자열 `settings_autostart`/`_hint`.

### E7(데스크탑) 실제 Unity 확인 목록 정리 (2026-12-17)
- `notes/real-unity-checklist.md`를 주제별에서 **실행 순서**로 재구성: 0 준비 → 1 에디터 Play → 2 빌드(메뉴 RatRpg > Build Windows) → 3 exe 첫 실행 → 4 이동·도킹 → 5 설정 "창" 묶음 → 6 재시작 → 7 다른 일 하면서 → 8 20분 켜 두기. 항목 번호(예: 5.5)로 실패를 알려주면 담당 스트림이 바로 찾게.
- 기존 30개 항목 전부 유지(B·C·D 항목 포함) + 빌드 산출물·D3D11 확인·크기 끌기·투명+테두리 상호작용 등 추가, 로그 위치와 창 설정 초기화(레지스트리 키) 방법 명시. 에디터에선 Win32 기능이 꺼져 있다는 점을 맨 위에.
- 다른 스트림은 앞으로 "알맞은 단계"에 줄 추가.

### E10 창 핸들 찾기 견고화 (자체 점검, 2026-12-17)
- 버그: 모든 창 기능이 `GetActiveWindow()`로 창을 찾았는데, 이건 **게임이 포커스를 가졌을 때만** 핸들을 줌. "Windows 시작 시 실행"(E6)으로 로그인 때 포커스 없이 켜지거나 스플래시 중 다른 창을 누르면 테두리 제거·도킹·위치 복구가 조용히 전부 무시됨.
- 수정: 활성 창이 우리 프로세스 것이면 그것, 아니면 `FindWindowExW`로 최상위 `UnityWndClass` 창을 훑어 `GetWindowThreadProcessId == 현재 PID`인 것(콜백 없는 방식이라 Mono/IL2CPP 무관, 게임을 여러 개 띄워도 자기 창). 못 찾으면 0을 캐시하지 않고 다음 호출에 다시 찾고, 캐시한 핸들은 `IsWindow`로 확인.
- 실기 확인은 체크리스트 6.3(자동 실행 후 작업표시줄 위에 붙는지)이 그대로 덮음.

### R1 기본 창 = 화면 너비 투명 띠 (재설계 3, 2026-12-17)
- 설정 버전 `window_settings_version` = 3: 한 번만(새 설치·기존 둘 다) 크기 FullWidth + `transparent_bg=1`(B의 키) + 테두리 없음으로 옮기고, FullWidth의 옛 저장 크기·위치는 지움(높이는 그림이, 자리는 작업표시줄 가장자리가 정함). UI가 만들어지기 전(Awake 맨 앞)에 실행. 이후 사용자가 바꾼 건 유지. 로그 `[window] settings migrated to v3`.
- 띠 높이 훅: `WindowTools.StripHeight`(투명, 기본 320) / `OpaqueStripHeight`(폴백, 기본 180) = `Func<int>`. **B가 줌 넣을 때 "논리 높이 × 줌(+팝업 허공)"으로 바꿔 끼우고 `GameRunner.ReapplyWindow()` 호출.** 실제 높이 = `WindowPlacement.StripHeight`: 최소 200, 작업 영역 높이의 60% 이하(임시 콘솔 5케이스). FullWidth는 사용자 드래그 크기를 저장·복구하지 않음(폭=모니터, 높이=그림).
- 폴백: 투명 창이 실패하면(D3D11 아님·DWM 실패) B 그리기를 불투명으로, FullWidth면 낮은 높이로 다시 적용(한 번만). B의 `SetTransparent(false)`가 키를 저장하므로 다음 실행부터는 바로 불투명 띠.
- Windows 플레이어가 아닐 때(에디터·가짜 미리보기) 투명은 "된다"로 처리(창 쪽엔 할 일이 없고 그리기가 결정) → 에디터·미리보기도 새 기본(투명 띠)으로 보임. 폴백 시험용 `WindowTools.SimulatedTransparencySupport`. B의 설정 시나리오가 "미리보기 = 투명 불가"를 가정하고 있어 그 스위치로 바꿈 [cross:B], `PlayerPrefs.DeleteKey`를 가짜 런타임·스텁에 추가 [cross:B].
- 미리보기 기본 샷이 이제 1920×320 투명 띠(옛 상자 배치 그대로) — B R1 게이트가 잴 출발점.

### R2 클릭 판정 = 실루엣 (재설계 3, 2026-12-17)
- `Game/HitMask.cs`(UnityEngine 미참조): 땅 윗선(열 묶음마다 높이 1개, `SetGround(tops, band)`) + 서 있는/떠 있는 것들의 상자(`ClearRects`/`AddRect`, 배열 재사용으로 프레임당 할당 0) + 모달(`SetModal`). `Hits(x,y)`: 모달 → 전부, 땅 윗선 아래(이웃 열 포함 ±3px 여유), 상자 ±3px. 나머지(허공·산 실루엣 뒤)는 통과. 좌표는 Unity 화면(왼쪽 아래 원점).
- GameRunner 클릭 통과는 `HitMask.Current`가 있으면 그것, 없으면 지금처럼 `UiRoot.IsInteractiveAt`(사각형) → B가 마스크를 채우기 전까지 동작 그대로.
- 임시 콘솔 15케이스 통과(빈 마스크, 땅 안·위 여유·허공, 돌출부와 옆, 마스크 밖, 스프라이트·가장자리·위, 32개 넘게 늘어남, 지우기, 모달).
- [E→B] 요청: 땅·원경 그릴 때 `HitMask.Current`를 만들어 땅 윗선(원경 실루엣은 넣지 않음 = 통과), 매 프레임(또는 바뀔 때) 캐릭터·적·수레·독 건물·팝업 상자를 채워 달라.

### R3 곁에 있기 설정 (재설계 3, 2026-12-17)
- **띠 길이·위치**: 화면 너비 띠를 "좌우 여백 + 가장자리"로 기억(`strip_margin_l/r`, `strip_edge`). 적용할 때 그날의 모니터 작업 영역에서 `WindowPlacement.StripRect`로 계산(여백이 너무 크면 최소 폭 640을 남기게 같은 비율로 줄임) → 해상도·모니터가 바뀌어도 모양 유지. 띠를 옆으로·다른 모니터로 끌어 놓으면 놓은 자리에서 여백·가장자리를 읽어 저장, 모니터 밖으로 삐져나오면 그 모니터 폭으로 다시 맞춤.
- 끝 잡고 길이 바꾸기(B 손잡이용): `GameRunner.BeginStripResize(왼쪽?)` → 드래그 중 `StripResizeMargin()`(안내선 그릴 자리, 화면 px) → `EndStripResize()`에서 한 번만 크기 변경(드래그 중 깜빡임 없음). `SetStripMargins`, `ResetStripLength`.
- **다른 모니터로**: `GameRunner.NextMonitor()` — 오른쪽 → 아래 → 맨 왼쪽/위로 돌아감. `EnumDisplayMonitors` 콜백 대신 현재 모니터 옆 점을 `MonitorFromPoint`로 찔러 찾음. 띠면 그 모니터 폭으로 다시 맞춤.
- **화면 공유 숨김**: `GameRunner.HideFromCapture`(기본 꺼짐) → `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`. `RtlGetVersion` 빌드 19041(Win10 2004) 미만이면 그 플래그가 숨김 대신 검은 상자가 되므로 `WindowTools.SupportsCaptureHide`=false → B는 토글 자체를 숨김.
- 항상 위는 기존 `AlwaysOnTop` 그대로. 문자열 6개(`settings_next_monitor`, `settings_strip_length`(+`_hint`), `settings_strip_reset`, `settings_hide_capture`(+`_hint`)).
- 순수 계산 7케이스 추가(총 33) 통과. 설정 v3 이전 때 띠 키도 초기화.

### R4 실기 체크리스트 재작성 (재설계 3, 2026-12-17)
- `real-unity-checklist.md`를 새 기본 화면(작업표시줄 위 전체 폭 투명 띠) 기준으로: 3 첫 실행 = 투명 띠(검은 바탕이면 실패) → 4 클릭 통과·이동 → 5 곁에 있기 설정(항상 위·다른 모니터·띠 길이·화면 공유 숨김·투명 끄면 낮은 불투명 띠·테두리) → 6 재시작 → 7 다른 일 → 8 투명 안 되는 환경(폴백 로그) → 9 켜 두기 → **10 새 화면 디자인**(B R2~R5 뒤: 줌·하늘 없음·독·큰 팝업·실루엣 클릭·"작은 세계"로 보이는지).
- 기존 42줄은 모두 새 단계로 옮김(D의 7.1b 포함), 45줄. 에디터 확인에 `[window] settings migrated to v3` 로그 추가.

### E11 투명 창 다듬기 + 항상 위 유지 (요청 4건, 2026-12-17)
- 반투명 픽셀이 뿌옇게 보이는 원인: uGUI 기본 셰이더는 알파 채널도 `SrcAlpha`로 섞어 (0,0,0,0) 위에 알파 a를 그리면 a²가 저장되고, DWM은 창을 미리곱 알파로 합성함. → 직접 쓴 `RatRpg/UiPremulAlpha`(텍스처·틴트·스텐실 마스크·RectMask2D 클립·알파 클립·글꼴용 `_TextureSampleAdd`까지 기본 UI 셰이더와 같은 입력, 색은 그대로 `SrcAlpha OneMinusSrcAlpha`, 알파만 `One OneMinusSrcAlpha`). `Resources/Platform/`에 두어 빌드에 포함. `TransparentUi.Apply`가 Windows 플레이어에서만, 투명 켤 때 + 1초마다 기본 머티리얼 Graphic을 교체(자기 머티리얼이 있는 건 그대로), 끌 때 되돌림. 셰이더가 없거나 지원 안 되면 경고만.
- 항상 위 유지: `EnsureTopmost`(1초마다) — TOPMOST가 빠졌을 때만, 전경 창이 TOPMOST가 아닐 때만 다시 켬(시작 메뉴·알림 플라이아웃과 다투지 않게). 로그 `[window] always-on-top re-applied`.
- 전체 높이 투명 창(B#32)·UI 배율(B R2)·메뉴 허공(B#30)은 코드 확인 후 그대로 둠(창 크기 고정이 깜빡임 없음). 실기 확인 줄 추가.
- 셰이더 컴파일은 여기서 못 돌림(C# 실제 DLL 검사만) → 실기 3.1b가 확인.

### L1 상자 깜빡임 규칙 (파밍 보따리, 2026-12-17)
- `WindowPlacement.ShouldFlash`에 `"chest_full"`: 보스 상자 칸이 **가득 찼을 때만**(다음 상자는 오래된 것을 자동 선택하므로 지금 봐야 함) 깜빡, 이주·막힘과 같은 90초 제한·비활성 창·전체화면 양보 조건. 상자 하나 생긴 `"chest"`는 안 깜빡(기다려 주는 것이라 급하지 않음). "중요한 것만" 모드는 깜빡임 대상이 원래 중요한 것뿐이라 추가 조건 없음. 판단 함수 3케이스 추가 통과.
- A의 L2(`GameEventType.ChestReady`, 최대 3)는 아직 main에 없음 → B에 "가득 찼을 때 `AttentionWanted(\"chest_full\")`" 요청. 실기 7.2b 추가.
- 참고: B#32가 `StripHeight` 상한을 작업 영역 전체로 바꿈(R1 기록의 60%는 옛 값) — 내 임시 시험 기대값도 맞춤.

### E12 창 깜빡임 대책 (사용자 실기 12-18, 최우선)
- 가장 유력한 고리: 바탕화면을 누르면 전경 = 모니터 크기의 `WorkerW/Progman` → 셸이 BUSY를 주는 순간 "전체화면 앱"으로 오인 → 양보(항상 위 해제) → 다음 초에 풀림 → 다시 항상 위… 1초 주기. → 셸 창·자기 프로세스 창 제외 + `Debounced(3초)`.
- 일반 안전장치 `Game/WindowGuards.cs`(UnityEngine 미참조): `Debounced`(값이 N초 유지돼야 바뀜), `RateLimit`(N회/창 시간 넘으면 쿨다운, 횟수 집계). 임시 콘솔 8케이스 통과(1초 핑퐁 20초 동안 0번 전환, 3초 유지 후 전환, 짧은 흔들림 무시, 3/30초 후 차단·해제, 간격 둔 동작은 항상 허용).
- 자동 재적용 경로 3곳(도킹 영역 변화·다른 모니터·띠 모니터 밖) + API를 `RequestReapply(이유)` 하나로: 로그·4회/20초 제한. 자동저장마다 돌던 '모니터 밖' 검사는 드래그·모니터 이동 직후에만, 테두리 없을 때만.
- `[perf]`(10분마다)에 `window: yield flips N, topmost re-applied N, re-applies N (+held back), click-through flips N` → 실기 로그로 남은 원인(클릭 통과 스타일 토글 등)을 숫자로 가림.
- 곁가지: PR #133 CI에서 D의 미리보기 소리 검사가 시드 16451로 실패(main에서도 재현) — 검사용 소리가 같은 소리 쿨다운에 막혀 재생된 적이 없었음. 다른 바이옴 타격 소리 + 실제 재생 확인으로 고침 [cross:D], `notes/audio.md`에 알림.

### E13 메뉴가 창에 갇히지 않게 — "전체 캔버스" (사용자 실기 12-18)
- `GameRunner.FullCanvas` = 투명이 켜져 있고 동작 중. 그동안 창은 **프리셋과 무관하게 늘 모니터 작업 영역 전체**(`ApplySize(..., fullCanvas)` → 작업 영역 크기, `PlaceStrip(0,0)`), 메뉴는 화면 어디든.
- 띠 = `GameRunner.WorldRect`(클라이언트 px, 왼쪽 아래 원점) = `WindowPlacement.WorldInClient(창, 여백 L/R, WindowTools.WorldHeight(), 가장자리)`. 바뀌는 프레임에 `WorldRectChanged`(매 프레임 비교라 드래그·길이·프리셋·줌·모니터·모드 전환 모두 자동).
- 전체 캔버스에서: 프리셋 = 세계 크기(화면 너비 띠 = 여백 0, 띠/작게 = `PresetWorldWidth` 가운데), 띠 끝 드래그·"전체 폭으로" = 여백만 바꿈(창 재적용 없음), 헤더·Alt 드래그 = 창 대신 **세계를 옆으로 밀고 커서가 화면 위/아래 절반 어디냐로 가장자리 선택**(`WindowTools.DragsContent/ContentDrag`), 놓을 때 저장. Alt+드래그는 그려진 곳 위에서만 시작(창이 화면 전체라 다른 앱의 Alt+드래그를 뺏지 않게).
- 불투명(폴백·투명 끔): 창 = 띠(예전대로), `UiRoot.PanelOpen`이 켜지면 `WindowTools.GrowUp(MenuHeight())` — 아래 가장자리·전장 픽셀 고정, 작업 영역 위에서 멈춤, 닫으면 `UnGrow`. 자란 크기는 저장 안 함, 재적용 때 먼저 되돌림.
- 새 훅(B가 줌으로 설정): `WindowTools.WorldHeight`(기본 300), `PresetWorldWidth`(1280/1000), `MenuHeight`(330).
- 순수 계산 10케이스 추가(총 46) 통과: 세계 사각형·위쪽 가장자리·높이 클램프·가운데 여백·밀기 끝에서 멈춤·커서 절반·위로 자라기(아래 고정, 위에서 멈춤).
- 과도기: B가 `WorldRect`를 쓰기 전까지 전장은 창 전체 폭 아래에 그려짐 → 전체 캔버스의 띠/작게 프리셋·여백은 그림에 안 보임(창 자체는 이미 전체라 메뉴는 안 갇힘).

### 실기 로그 1 (사용자, 2026-12-18 08:29, 짧은 실행)
- 확인됨: Direct3D 11.0(RTX 3060 Laptop) = 체크리스트 3.5 통과. 오류·경고 0. `UiPremulAlpha shader missing` 없음 → 셰이더 로드·지원(3.1b의 로그 부분). 투명 폴백 경고 없음 → 투명 동작. 양보·재적용·루프 경고 없음(E12 고리 재현 안 됨 — 단, 10분 미만이라 `[perf]` 줄 없음 → 9.3은 아직).
- `[startup] load 40, sfx 80, ui 233, offline 2, first-frame 584, music 8, total 947ms, heap 5.8MB` — 미리보기 추정(~245ms)보다 큼. first-frame은 Awake 끝~첫 프레임(첫 렌더·Canvas 배치·창을 작업 영역 크기로 바꾸는 스왑체인 재생성 포함). 1초 미만이라 당장 조치 없음, 계속 관찰.
- `always-on-top re-applied` 2번: 첫 번째는 시작 시 포커스 이벤트가 `ApplyWindow`보다 먼저 정책을 돌려 생긴 가짜 → `_windowPlaced` 뒤에만 검사하도록 고침. 두 번째는 실제로 한 번 잃었다가 되찾은 것(루프 아님, 제한 3/30초에도 안 걸림).
- `settings migrated to v3` 줄 없음 = 이전 실행에서 이미 이전됨(정상).

### E14 점검: 투명 전환 버그 2건 + 연결 현황 (2026-12-18)
- 버그 ①: 설정에서 투명을 **끄면** 창이 작업 영역 전체 크기 그대로 불투명 → 화면을 덮는 큰 상자(E13 이후). 켤 때도 다음 실행까지 띠 크기. → `Transparent` 설정자가 전체 캔버스 여부가 바뀌면 `RequestReapply`. 다시 켜면 이전 실패 표시를 지우고 재시도. 폴백도 프리셋과 무관하게 낮은 띠로 다시 적용.
- 버그 ②: 전체 캔버스·불투명 화면 너비 띠는 모양이 작업 영역에서 나오는데, `KeepDocked`가 "기억된 가장자리"(다른 키)가 없으면 영역 변화를 안 알려 작업표시줄을 옮겨도 창이 안 따라감. → `follow` 인자: 그 둘은 영역이 바뀌면 늘 재적용.
- 연결 현황(UI가 실제로 쓰는지 grep): 테두리·깜빡임·자동 실행·투명·드래그·최소화·닫기 = 연결됨. **WorldRect·줌 훅·HitMask·띠 끝 손잡이 = 미연결(B1)**, **다른 모니터·전체 폭으로·화면 공유 숨김 = 미연결(B2)** → B 분할에 맞춰 ui.md(B1)·ui-menu.md(B2) 요청 칸에 현황 한 줄씩. 체크리스트 담당 표기 안내 + G 요청 10.6.

### E15 시작 화면 깜빡임 줄이기 (실기 로그 1 후속, 2026-12-18)
- Unity 스플래시 끔(`ProjectSettings m_ShowUnitySplashScreen: 0` + `BuildScript`에서 `PlayerSettings.SplashScreen.show = false`, Unity 6은 Personal도 끌 수 있음): 스플래시는 투명 띠가 생기기 전에 화면 크기 불투명 창을 그려 매 실행 "검은 상자"로 보였음.
- 테두리 제거를 `Awake` 맨 앞에서 한 번 더(기존엔 크기 적용 2프레임 뒤에만 → 시작마다 제목 표시줄이 잠깐 보임). 해상도 변경이 테두리를 되살릴 수 있어 `ApplyWindow`의 재적용은 유지.
- 실기 3.1c 추가.


### 실기 체크리스트 1회차 기록 (사용자, 2026-12-22~23, 문서만)
- 65개 중 16개 체크, 실패 4건(4.3 창 이동·4.3b 나무 스크롤·5.1 항상 위·5.5 투명 껐다 켜기), UI 미연결로 확인 불가 3건(5.2·5.3·5.4). 지적은 ui.md·ui-menu.md·audio.md·이 파일 백로그 맨 위.
- 실기 로그 2개 요약은 백로그 P0·P3·P5~P8에. 코드는 바꾸지 않음.

### E16 실기 1회차 지적 중 코드로 고친 것 (review/analysis-fixes, 2026-12-25) — 전부 실기 재확인 필요 [cross]
여기서는 Win32 창을 띄울 수 없어 **원인 추정 + 코드 수정까지만** 했고, 고쳐졌는지는 빌드에서 봐야 함.
- **P3 투명 껐다 켜면 작아지고 갇힘**: 유력 원인 = 자동 재적용 제한(20초에 4번, 넘으면 60초 쉼). 껐다 켜기 두 번이면 4번을 다 쓰고, 다섯 번째(다시 켜기)가 버려져 투명 UI가 작은 띠 창에 남음. → 사용자가 누른 것(투명·띠 길이·다른 모니터·`ReapplyWindow`)은 제한을 안 받고, 자동 재적용이 막히면 기억했다가 쉼이 끝나면 한 번 함.
- **P5 항상 위 들쭉날쭉**: 제목 표시줄이 있는 보통 창(자동 숨김 작업표시줄 위에 최대화)은 모니터를 덮어도 전체화면 앱으로 안 봄(D3D 전체화면 상태는 예외). 양보 줄에 그 창의 클래스 이름을 남김 → 다음 로그에서 무엇에 물러났는지 보임. 오판이 이것 때문이었는지는 미확인.
- **P6 비활성 fps**: 10 → 20(`WindowPlacement.UnfocusedFps`). 실기 CPU 0.4%라 여유 있음. 9.1에서 다시 재기.
- **P7 Missing sprite**: B1 기록(ui.md B#46).
- **P4**: 설정 버튼 연결(ui-menu.md B2#2). 띠 끝 손잡이는 아직.
- **P0 멈춤**: 원인 못 찾음. 로그 보강만 — 한 프레임이 2초 넘으면 `[hitch] 시각, 몇 초, 직전 프레임의 창/시뮬/저장 ms와 스텝 수, 포커스·양보·최소화·힙`. `[perf]`·`[window]` 줄에 시각. 다시 멈추면 `[hitch]` 줄부터 볼 것(자기 몫이 작으면 그리기·UI·OS 쪽).
- 안 건드린 것: P1 창 이동, P2 복원 딜레이, P8 힙 추세(미리보기의 분당 살아 있는 객체 수는 400~420으로 평평).

### E17 CI 한 번만, 문서는 건너뛰기, 실패 재현 줄 (2026-12-25)
- 최근 100회(12-18~25): main 푸시 22, PR 35, 브랜치 푸시 43(그중 35회가 같은 커밋의 PR 실행과 중복). 한 실행 = 로직 1.3 + API 3.7 + 미리보기 8분(합 13~16분, 벽시계 약 8분).
- `push`는 `main`과 `v*` 태그만, 브랜치는 `pull_request`로만 → 같은 100회가 57회로. **PR이 없는 브랜치, main과 충돌 중인 PR은 CI가 안 돈다**(충돌을 풀거나 수동 실행).
- `concurrency`: 같은 PR에 새로 푸시하면 옛 실행 취소. main·태그·수동은 취소하지 않음(실행마다 자기 그룹).
- 첫 잡 `What changed`(`.github/scripts/needs_checks.sh`)가 바뀐 경로를 보고, `notes/**`·`*.md`·`docs/**`(`docs/preview`·`docs/audio` 제외)뿐이면 뒤 잡을 잡 단위 `if`로 건너뜀(PR에는 "skipped"로 남고 필수 체크를 막지 않음; `paths-ignore`는 "대기 중"으로 남아 막음). 비교를 못 하면 전부 검사. 지난 57회에 대 보면 8회가 문서뿐. main에는 지금 브랜치 보호·필수 체크가 없음(API로 확인).
- 미리보기는 `.github/scripts/ui_preview.sh <폴더> <시드…>`: 한 시드가 실패해도 나머지를 돌리고, 실패한 시드·이유·재현 명령을 로그 **맨 끝 단계**와 요약에 한 줄씩, 실패한 샷 PNG·로그를 `ui-preview-failed` 아티팩트로. 세션이 도중에 죽으면 그 순간의 화면을 `zz_failure`로 남김(`Program.cs` [cross:B1]). 전에는 세션이 죽으면 렌더가 안 돌아 PNG가 하나도 없었음.

### E17b CI 시드 고정·시간 제한·빌드 잡 "건너뜀" (PLAT-25~27, 2026-12-25)
- 미리보기 시드: 고정 2개(8041, 24576) + 움직이는 1개(`실행 번호×100 + 시도 번호`). Re-run하면 셋째 시드가 바뀐다. **셋째 시드만 빨강이면 그 PR 탓이 아닐 수 있음** → 로그 맨 끝의 재현 명령을 main에서 돌려 비교.
- 모든 잡에 `timeout-minutes`(5/15/30/20/60/15). 전에는 멈추면 기본 6시간.
- 라이선스 시크릿이 없으면 `Unity Windows build` 잡 자체가 "skipped"(전에는 4초 만에 초록이라 exe가 나온 것처럼 보임). 안내는 `What changed` 요약에.

### E18 창 이동·복원 딜레이·저장 점검 (P1·P2, 2026-12-25) — 전부 실기 재확인 필요
- **P1 원인(확정, 코드 + 가짜 런타임)**: 12-20에 땅 끌기 손잡이를 `Sky`에 붙였는데, 투명 모드(기본값)는 `Sky`를 꺼 버림 → 손잡이도 같이 사라져 땅을 눌러도 아무도 안 받음(수정 전 코드에서 땅 47곳 중 0곳). → 손잡이를 안 보이는 `DragArea`로 분리해 두 모드에서 늘 켜 둠 [cross:B1]. Alt+드래그 실패는 이걸로 설명되지 않음(12-20 전 빌드였다면 그때의 "옆으로만 밀림"이 원인, 추정).
- 같이 찾은 것: 끄는 중 20초 자동저장이 끼면 움직인 거리가 두 번 더해져 띠가 튐 / 한 프레임 안에 끝난 끌기는 저장 안 됨 / Windows "왼쪽·오른쪽 단추 바꾸기"를 쓰면 끌기가 바로 끊김 / 불투명 화면 너비 띠를 옆으로 끌면 폭이 줄고 원래 가장자리로 돌아감 → 놓은 높이에 남고 폭 유지(`WindowPlacement.DropStrip`).
- `[drag]` 로그(`DragLog.cs`, 실행당 40줄): 게임 위에서 30px 넘게 끌 때마다 누른 곳의 UI 이름, 움직였는지, 전후 위치. 안 움직이면 `taken but NOTHING MOVED`(손잡이는 받음) 또는 `not a window drag`(다른 것이 받음).
- **P2(추정)**: 최소화 중 2fps라 복원 메시지가 최대 0.5초 뒤에 처리되고, fps는 1초 주기 점검 때까지 2로 남음. → 최소화 10fps(`MinimizedFps`), 복원된 첫 프레임에 바로 30fps + 도킹 영역 다시 봄, 포커스가 있으면 "양보 중 2fps"를 안 따름. 로그 `[window] restored after Ns minimized, Nms since the last frame`.
- **저장**: 백업 회전 실패(백신·동기화가 잡음)가 저장까지 막던 것 분리(PLAT-14), `File.Replace`로 한 번에 교체, 깨진 `save.json`이 백업으로 밀려 들어가지 않게 옮겨 둠, 읽을 수 있는 세이브가 하나도 없을 때도 원본을 `save.corrupt.json`으로 보관, 시계가 과거로 가도 백업 회전 계속(PLAT-16)·오프라인 시간 0, 규칙 코드가 예외를 내도 자동저장은 돎.
- 검사: 단위 테스트 7개 추가(`sim/Tests/PlatformTests.cs`, `SaveFiles`·`WindowPlacement`·`WindowGuards`를 sim에서 컴파일 [cross:A]), 미리보기 `Scenarios.Platform.cs`(누름→끌기→자동저장→놓기→가장자리 붙기, 두 모드의 땅이 손잡이인지, 복원 첫 프레임 fps).
- P4 띠 끝 손잡이: 필요한 API(`BeginStripResize`/`StripResizeMargin`/`EndStripResize`)는 ui.md 요청 칸에 이미 있음(④). 그대로 유효.

### E19 플랫폼 감사 1: 힙 증가·멈춤 후보·멈춤 기록 (PLAT-08·01·02·07, 2026-12-25)
감사 보고서(조율 채팅의 an-platform)의 상위 항목. Win32 동작은 전부 실기 재확인 필요.
- **P8 힙(PLAT-08, 원인 확인)**: `UiKit._iconAsked`가 부서진 Image를 계속 붙듦(청소가 글자 400개마다라 몇 시간에 한 번). → 아이콘 256개마다 청소, 투사체·적 그림은 등록 안 함 [cross:B1]. 미리보기 20분 뒤 검사 추가(지금 90개, 살아 있는 그림 216개).
- **P0 멈춤 1순위 후보(PLAT-01, 추정)**: `SHAppBarMessage`가 탐색기의 답을 시간제한 없이 기다림(2초마다 주 스레드에서). → 작업표시줄이 보이면 아예 안 묻고, 물을 때는 작업 스레드에서(10초마다, 주 스레드는 지난 답만 읽음). `SHQueryUserNotificationState`도 같이. 200ms 넘으면 `[hitch] shell call …`.
- **워치독(PLAT-02)**: `Watchdog.cs` 스레드가 1초마다 주 스레드의 마지막 프레임을 보고, 3·10·30·60초를 넘으면 **멈춘 동안** `hitch.log`(Player.log와 같은 폴더)에 어느 단계에서 멈췄는지 남김. 자기도 못 깨어났으면 "PC 전체가 멈춤"이라고 구분. `[perf]`에 가장 긴 프레임.
- **PLAT-07**: `DisableProcessWindowsGhosting` — 멈춰도 화면 전체 크기의 "응답 없음" 덮개 창이 안 생겨 뒤 창 클릭이 됨.
- 실기 재현 방법: 리소스 모니터에서 explorer.exe를 10초 일시 중단 → 띠가 계속 움직여야 함.

### E20 플랫폼 감사 2: 픽셀 읽기·전체화면 양보·저장 스레드·오프라인 나누기 (PLAT-04·12·03·19·24, CORE-11, 2026-12-25)
Win32·GPU 동작은 전부 실기 재확인 필요.
- **PLAT-04**: `PixelHit`이 띠·메뉴 밖(화면 대부분)에서는 GPU를 읽지 않고 "통과"로 답함. 안에서도 커서가 움직였거나 0.1초 지났을 때만. `[perf]`에 `pixel reads N (avg, max)`, 50ms 넘으면 `[hitch] pixel read`.
- **P5 항상 위(PLAT-12)**: 양보 판정을 순수 함수 `WindowPlacement.IsFullscreenApp`로(모니터와 크기가 똑같고 제목 표시줄·크기 테두리가 없을 때만, Alt+Tab·시작 메뉴·검색 창 제외, D3D 전체화면은 덮기만 하면). 양보하면 그 앱 **바로 뒤**로 감(전에는 "항상 위"만 풀려 앱을 다시 누를 때까지 위에 남음). 양보 시작은 3초 유지, 복귀는 0.4초. 로그에 창 클래스·사각형·스타일·셸 상태.
- **PLAT-03**: 저장 파일 쓰기는 작업 스레드(`SaveWriter`, 최신 것 하나만), 종료·불러오기 때는 최대 3초 기다림. 포커스 잃을 때는 5초에 한 번. 250ms 넘으면 `save: slow write …`.
- **CORE-11**: 오프라인 따라잡기를 `BeginOffline/StepOffline/EndOffline`으로 나눠 10분 넘는 시간은 프레임마다 30ms씩 [cross:A]. 그동안 저장 안 함(지금 시각이 찍히면 남은 시간을 잃음), 단추를 누르거나 종료하면 그 자리에서 마저 계산. `SimulateOffline` 결과는 그대로.
- PLAT-19: 클릭 판정이 예외를 내면 영영 멈추지 않고 "통과"로 답한 뒤 계속. PLAT-24: 게임은 하나만 실행(`forceSingleInstance`), Alt+Enter 전체화면 끔.
- 남긴 것: PLAT-15(저장이 계속 실패할 때 알림 — 새 문구라 visual PR, `SaveWriter.FailuresInARow` 준비됨), PLAT-05(오디오 장치 변경 로그), PLAT-13(스크립트 몫 계측·캔버스 분리), PLAT-20(배율, B1), PLAT-23(`{}` 세이브, A).

### E21 플랫폼 감사 3: 저장 알림·창 재적용·양보 중 항상 위·가짜 user32 (PLAT-15·23·18·22·09·05·13, 2026-12-26)
가짜 user32로 요청 순서까지는 확인했고, 실제 Windows의 반응은 전부 실기 확인 필요(체크리스트 13).
- **`tools/win32fake`(새 도구)**: `#if UNITY_STANDALONE_WIN` 가지는 지금까지 컴파일만 되고 어디서도 실행된 적이 없었다. 미리보기의 가짜 Unity + C로 쓴 가짜 user32/shell32(`win32.c`)로 돌린다. 22항목: 전체화면 양보, 항상 위, 클릭 통과, 최소화, 도킹, 투명 전환, 탐색기가 멈춘 동안 끌기. **머지 전 main 코드로 돌리면 3개가 실패**(아래 ★) — 고친 뒤 전부 통과. Windows가 실제로 그렇게 움직인다는 증명은 아니다.
- ★ **P5 후보 하나 확인·수정**: 양보(전체화면 앱 뒤로 물러남) 중에 작업 영역이 바뀌면(전체화면 게임이 해상도를 바꿀 때) 창을 다시 맞추면서 `SetAlwaysOnTop(true)`를 불러 그 게임 위로 올라갔다. → 양보 중에는 안 올림. 사용자가 본 "들쭉날쭉"이 이것인지는 모름. 항상 위를 잃으면 앞에 있던 창 클래스를 로그에(`always-on-top re-applied (in front: …)`, `not on top: … always on top itself`).
- ★ **PLAT-22**: 최소화 중에 요청된 창 재적용은 크기를 못 얻어 헛돌고 잊혔다 → 복원된 첫 프레임에 함. ★ 자동 재적용 제한의 첫 쉼 60 → 10초(도킹 뒤 맞춰지기까지 57초 → 15초 안). 쉰 뒤 60초 안에 또 걸리면 전처럼 60초라 진짜 되풀이는 막힌다.
- **PLAT-15**: 저장이 3번 이어서 실패하면(약 1분) 팝업 한 번, 다시 되면 알림 한 줄. **PLAT-23**: 더 새 버전의 세이브를 피해 따로 저장할 때 팝업, 빌드마다 한 번(`save_newer_told`).
- **PLAT-18**: 데이터 초기화 때 `save.before-reset.json` 한 벌(10분 넘게 한 게임만, 게임은 안 읽음). 되살리려면 끄고 `save.json`으로 이름 바꾸기. 화면에는 안내하지 않음.
- **PLAT-09(E 몫)**: 이벤트 전달 목록 재사용, `TransparentUi`가 Graphic 수백 개 배열을 1초마다 새로 만들지 않음(가짜 런타임에서 한 번에 21KB → 1.9KB).
- **P0·P8·PLAT-13·05 로그**: 워치독 자국을 "다른 스크립트 / UI 배치·그리기 / 프레임 사이"로 나눔(전에는 GameRunner 뒤가 한 덩어리). `[hitch]`에 그 ms·GC 횟수·프로세스 메모리. `[perf]`에 **힙 최저값**(GC 직후 값에 가까움 — 이것이 줄마다 오르면 누수, 평평하면 아님), GC 횟수, 그림·아이콘 수, 프레임당 ms(이 스크립트 / 나머지 / 배치+그리기). 소리 장치가 바뀌면 `[audio] … sound output restarted`.
- 확인만 한 것: **PLAT-21** 고쳐져 있음(탐색기가 1.5초씩 멈춘 동안 60프레임을 끌어도 주 스레드 호출 0번, 기다린 프레임 없음). PLAT-18 한 번에 교체·PLAT-22 복원 직후 확인도 됨. `sh - 80` 대체값은 창 핸들이 없을 때만(그대로 둠). PLAT-11은 조합이 유한해 그대로 두고 그림 수를 `[perf]`에 남김. PLAT-28 조치 없음(`PropertyFuzzTests`·`FuzzTests`는 고정 시드). PLAT-17은 그대로 둠이 기본(선택지: `analysis-1226/leftovers.md` 0절).
- 남은 것: PLAT-10과 PLAT-09 소리 쪽(D), `BadgeStates`(B2), `UiRoot`의 배열(B1). 멈춘 디스크가 답을 아예 안 하면(실패가 아니라 매달림) 저장 알림이 안 뜬다.

### E22 CI 미리보기 시간 (2026-12-26, PR #217 `stream/platform-ci`)
- 미리보기 단계 851·1239초(최근 두 실행) → **143초**(#217, 시드 셋 모두 통과). CI 한 번 전체는 14~21분 → **3분 35초**, 이제 가장 긴 잡은 Unity API(3분 21초).
- `render.py`가 그리기 하나마다 창 전체 크기의 층을 만들던 것을 그 그림 크기만큼만 만든다 [cross:B1]. 같은 JSON으로 PNG 500장이 바이트까지 같음. 이 환경에서 한 벌 약 1분. `RENDER_JOBS=n`이면 여러 장 동시에.
- `ui_preview.sh`는 시드 셋을 동시에 돌리고 줄 앞에 `[시드]`를 붙인다. 하나가 죽어도 나머지는 끝까지 돌고 결과가 남는다.
- 시드 91901의 `no enemy to set on fire`는 main(8a24c93)에서도 같음: `Liveliness`가 `g.Enemies.Clear()`로 적을 지우는데, 그 스테이지의 적이 이미 다 나온 뒤면 새 적이 영영 안 온다(게임이 아니라 검사 쪽 문제) → B1.

### E23 투명 모드에서 새로 생긴 그림이 최대 1초 다른 재질로 그려지던 것, win32fake 흔들림 (2026-12-26)
- **게임 쪽 빈틈(고침)**: `TransparentUi`가 투명용 재질을 1초마다 "그때 있는 그림"에만 나눠 줬다. 그래서 동전·투사체·피해 숫자처럼 1초를 못 사는 것은 내내, 팝업·말풍선·알림은 처음 최대 1초 동안 uGUI 기본 재질로 그려졌다(반투명 가장자리가 뿌옇게 보일 조건). 고치기 전 코드로 재면 투명 화면의 여러 프레임에 이런 그림이 있었다(약 60초 중 394프레임, 첫 번째는 `Toast`). → uGUI가 나눠 쓰는 기본 재질 자체(`Graphic.s_DefaultUI`)를 바꾼다. 만들어지는 순간부터 맞고, 1초마다 도는 일도 없어졌다. 전환할 때만 한 번 훑어 다시 그리게 한다. 자기 재질을 따로 가진 그림은 전처럼 건드리지 않는다.
- **스스로 확인하고 되돌아감**: 새 방식은 실기에서 본 적이 없어서, 그린 뒤 `CanvasRenderer`가 실제로 받은 재질의 셰이더를 본다(투명을 켠 뒤 5초는 0.5초마다, 그 뒤 10초마다). 두 번 이어서 어긋나면 `Player.log`에 `[window] … see-through material did not take: N of M graphics …, first <경로> (<셰이더>)` 한 줄을 남기고 그 세션 동안 옛 방식(1초마다 하나씩 붙이기)으로 돈다. 다음 `after that` 줄은 옛 방식 뒤에 남은 수.
- **검사가 흔들린 까닭**: 이 빈틈 + 난수 시드가 시각이라, 검사하는 순간 새 그림이 있느냐에 달려 있었다(부하를 건 12번 중 2번 실패). → 시드 고정, 모든 프레임에서 "그릴 때 쓴 재질"을 본다. 고치기 전 코드에서는 이제 매번 같은 숫자로 실패한다.
- **시간에 기대던 다른 검사**: 프레임마다 1ms 자며 셸 답을 기다리던 것 → 답이 올 때까지 기다림. "탐색기 1.5초 멈춤, 가장 긴 프레임 700ms 미만" → 답을 아예 붙잡아 둔 채 60프레임이 도는지, 질문이 하나만 열려 있는지. 셸 호출을 주 스레드로 되돌리면 실패하는 것 확인.
