# 스트림 B — 화면·UX

## 소유
`Game/BattleView*.cs`, `Game/PanelView.cs`, `Game/Tabs.cs`, `Game/UiRoot.cs`, `Game/UiKit.cs`, `Game/SpriteFactory.cs`, `Core/Loc.Ui.cs`, `tools/uipreview/**`, `docs/preview/**`.

## 검사
스텁 체크(`tools/unitycheck`) + UI 미리보기 + `render.py --strict`(겹침·넘침·대비·헤더 충돌). 새 화면/상태를 만들면 미리보기 시나리오에 샷과 `ExpectOnScreen` 검증을 추가한다. 글자는 한국어·영어 둘 다 확인.

## 백로그 (위에서부터) — 재설계 3 "땅굴 디오라마 띠" (근거: notes/benchmark.md)
옛 B5(낮은 띠)·12_large_window 교체는 아래로 흡수됨. 각 항목 PR에 **바탕화면 합성 전/후 샷** 첨부, 끝나면 "사용자 확인 대기"로 기록.
1. **R1 품질 측정부터**: render.py에 바탕화면 합성 샷(`desk_light/dark_*.png`: 가짜 바탕화면+창 몇 개+작업표시줄 위에 투명 샷 합성, 폭 1920·2560·3440)과 자동 게이트 Q1~Q6(benchmark.md §5). 처음엔 지금 화면이 **실패하는 게 정상** — 게이트는 경고로 시작, R3~R5가 들어가면 실패로 승격.
2. **R2 정수 배율 픽셀 화면**: CanvasScaler 1280×300 Expand를 버리고 논리 픽셀 × 정수 줌(1x/2x/3x, 기본 2x). 줌 단축키(↑/↓)·설정. 글꼴은 C의 픽셀 글꼴이 오면 교체(그 전엔 현재 글꼴 정수 크기).
3. **R3 디오라마 세계**: 하늘 채움 완전 제거(불투명 폴백 모드에서도 땅 높이만). 기본 줌에서 캐릭터 화면 키 80~100px, 평소 그림 높이 ~150~180px(benchmark 7.2-4). 원경 2~3겹 패럴랙스(먼 실루엣 → 중간 지형 → 얇은 땅 줄) + 흙 단면, 1920 폭에 볼거리 ~15개(빈 200px 구간 ≤ 2), 세계 배치 왼→오: 캠프(마을 건물 그림) → 표지판 → 원정대 → 적 → 진행 깃발 → 다음 지역 입구. 넓은 화면 = 더 많이 보임(가운데 1280 상자 금지). 처음엔 C 소재 없이 자리만(임시 도형) 잡고 C가 오면 교체.
4. **R4 건물형 독 + 큰 팝업**(benchmark 7.2): 오른쪽 40% 패널·세로 레일 제거. 땅 위 오른쪽 끝 **땅굴 입구·게시판 건물**(Tiny Pasture 노점처럼): 간판에 돈, 문·창·게시판이 버튼. 누르면 띠 위 허공 가운데 큰 팝업 하나(왼쪽 탭 + 오른쪽 카드 격자, 게임 색 테두리, 바깥 클릭/Esc 닫힘). 원정대 카드 재설계: 행마다 버튼 4개 → 초상화·레벨·[레벨업] 하나 + 꾹 누르기/우클릭으로 x10·최대, 자동은 카드 머리 토글 하나. 장비·마을·이주·기록·설정도 같은 팝업 틀.
5. **R5 글자 걷어내기**: 지역 제목·목표 줄·진행 점 상시 표시 제거 → 표지판(호버 시 이름·목표), 땅 위 깃발. 기술 버튼 = 원정대 머리 위 작은 아이콘 + 쿨다운 원. 알림 사각 띠 → 원인 근처 말풍선/알약(곁눈질 신호 유지). Q3 통과.
6. **R6 생동감 연결**: C의 숨쉬기·걷기·공격·피격·처치 프레임, 풀 흔들림, 지나가는 소동물, 낮밤 색조(스프라이트 틴트). 행군: 적 사이 이동은 실제로 걸어감.
7. **R7 정리**: 옛 미리보기 시나리오(패널·레일 기준) 교체, Q1~Q6 실패 승격, 실기 체크리스트 B 줄 갱신(E와).

## 요청 (다른 스트림 → B)
- [E→B] E-R3 들어감(설정 카드에 붙일 것, 문자열 `Loc.Platform.cs`): 항상 위 `GameRunner.AlwaysOnTop`(기존 `win_pin`), 다른 모니터로 `GameRunner.NextMonitor()`(버튼), 띠 길이 — 띠 양 끝 손잡이에서 pointer-down `BeginStripResize(왼쪽?)`, 드래그 중 `StripResizeMargin()`(안내선 x, 화면 px, -1=모름), pointer-up `EndStripResize()` + 설정의 `ResetStripLength()`(전체 폭으로), 화면 공유 숨김 `GameRunner.HideFromCapture`(`WindowTools.SupportsCaptureHide`일 때만 표시) (2026-12-17)
- [E→B] E-R2 들어감: `Game/HitMask.cs` — 투명 띠 클릭 판정을 실루엣으로. B-R3(디오라마)에서 `HitMask.Current = new HitMask()` 만들고 `SetGround(땅 윗선 높이 배열(화면px, 아래 원점), 열 묶음 폭)` (원경 산은 넣지 말 것 = 통과), 매 프레임 `ClearRects()` 후 캐릭터·적·수레·독 건물·버튼·팝업 카드마다 `AddRect(x,y,w,h)`, 모달 팝업이면 `SetModal(true)`. 채우는 순간부터 GameRunner가 `IsInteractiveAt` 대신 이걸 씀 (2026-12-17)
- [E→B] E-R1 들어감: 첫 실행 기본(기존 사용자도 한 번) = 화면 너비 × 320 투명 테두리 없음 띠 → **미리보기 기본 샷도 1920×320 투명**(가짜 런타임에선 투명이 '지원됨'). 줌(B-R2) 넣을 때: `WindowTools.StripHeight = () => 논리높이×줌(팝업 허공 포함)`, `WindowTools.OpaqueStripHeight = () => 땅높이×줌`, 줌 바뀌면 `GameRunner.ReapplyWindow()`. 최종 높이는 작업 영역의 60%로 잘림. 설정 시나리오의 투명 폴백 검사는 `WindowTools.SimulatedTransparencySupport=false`로 바꿔 둠 [cross:B] (2026-12-17)
- [사용자 정리→B] UI 미리보기 플레이크: `PREVIEW_SEED=16262`에서 `00f_close_confirm.json: low contrast 3.0:1 at Canvas/Root/Battle/Sub`(닫기 확인 팝업의 어두운 막 뒤에 있는 목표 줄). 모달 막 뒤 글자는 대비 검사에서 빼거나 막 색을 고려하도록 render.py 수정 필요. PR #80 CI에서 발생 (2026-12-17)
- [E→B] "창" 설정 묶음에 붙일 토글(모두 준비됨, 문자열은 `Loc.Platform.cs`): 테두리 `!GameRunner.Borderless`(`settings_window_frame`), 투명 `GameRunner.Transparent`(B2 토글 자리 — 지원 안 되면 스스로 false로 돌아오니 Refresh 때 다시 읽기), 깜빡임 `GameRunner.FlashTaskbar`(`settings_flash`), 자동 실행 `WindowTools.AutoStart`(`settings_autostart`, `WindowTools.SupportsAutoStart`일 때만 표시). 각 `_hint`는 툴팁/설명 줄용 (2026-12-17) → 완료 (B#26)
- [E→B] 참고: CI logic 잡에 `tools/unitycheck/check_project.py`가 생겨 **새 .cs·에셋엔 .meta가 같이 있어야** 초록(없으면 Unity가 사람마다 다른 GUID를 만듦). `MiniRail.cs.meta`가 빠져 main이 빨개졌던 것(B가 #45에서 추가함). 새 파일 만들 때 `printf 'fileFormatVersion: 2\nguid: %s\n' $(python3 -c "import uuid;print(uuid.uuid4().hex)") > X.cs.meta` (2026-12-17) → B 반영(로컬 검사에 project check 추가, 새 파일마다 .meta)
- [E→B] E1 테두리 없는 창 완료 — B1·B4에서 연결할 API: 헤더/빈 곳 드래그는 pointer-down `WindowTools.BeginDrag()`, 드래그 중 매 이벤트 `WindowTools.Drag()`(델타 무시, 화면 커서 기준), pointer-up `WindowTools.EndDrag()`(위치 저장은 GameRunner가 알아서). 설정 토글 `GameRunner.Borderless`(기본 true) — 라벨 `Loc.Get("settings_window_frame")`는 **테두리 보이기**라 `!Borderless`로 묶을 것, 도움말 `settings_window_frame_hint`. 테두리가 없으면 닫기 버튼이 없음(지금은 Alt+F4·작업표시줄 우클릭) → B1의 최소화·닫기 버튼 필요: 최소화는 Win32가 필요하니 E에 요청하면 `WindowTools.Minimize()` 추가 (2026-12-17)
- [E→B] 세이브 복구 팝업 미리보기 샷: `GameRunner.ShowSaveRecovered` 문구 = `Loc.Get("save_recovered_title")`, `Loc.F("save_recovered_body", NumberFormat.Duration(초))`. 로컬에서 한/영 넘침 없음은 확인함(2026-12-16) → 완료 (B#14)
- [E→B] 설정 탭 하단(또는 정보 줄)에 버전 표시: `Application.version` (빌드 시 `0.1.N`, 에디터 `0.1.0-dev`). 버그 제보 때 어떤 빌드인지 알기 위해. FakeUnity `Application`에 `version` 필드 추가 필요 (2026-12-16) → 완료 (B#14)
- [A→B] 기록 탭에 개인 기록 표시: 엔딩까지 걸린 시간 `S.EndingPlayTime`(EndingReached일 때), 최단 이주 간격 `S.FastestMigration`(초, 0=아직 없음), 최고 이주 배율 `S.BestMigrationGain`(x배, 0=없음, 이주 알림의 "x3.2 강해짐"과 같은 값), 최고 바퀴 `S.BestLap`(0=첫 바퀴; 1~4 = 고대/전설/신화/세계의 끝). 재시작 후 비교 동기용 (2026-12-16) → 완료 (B#3)
- [C→B] 적 공격 프레임 표시: 스프라이트 `enemy_<SpriteKey>_atk`(20종, 크기·방향은 평소 프레임과 같음 → FacesRight 뒤집기 그대로) 추가함. 일반 공격의 `HeroHurt` 이벤트 `S`에 공격한 적의 `SpawnId`가 들어있으니(보스 강타는 기존대로 BossSlam의 S), 그 적을 영웅처럼 0.15~0.2초 공격 프레임 + 앞으로(왼쪽) 살짝 내밀기로 보여주면 됨. 정예(elite:) 적도 같은 SpriteKey. 관련: `BattleView.cs` MakeEnemy/EnemyView, `BattleView.Events.cs` HeroHurt (2026-12-16) → 완료 (B#6)
- [C→B] 기록 탭 도감에 종마다 한 줄 이야기 표시: `Loc.Get("enemylore_" + def.Key)`(20종, 한 ~36자/영 ~70자). 아는 종만(모르는 종은 숨김). 초상화 클릭/마우스 올림 시 설명 줄 또는 툴팁 등 배치는 B 판단 (2026-12-16) → 완료 (B#7)
- [C→B] 영웅 표정 초상화: `hero_<key>_happy`, `hero_<key>_hurt`(평소 `hero_<key>`와 같은 20x22, 모자 위치 그대로). 제안: 원정대 탭 초상화를 레벨업·각성·보스 처치 때 1~2초 happy, 체력 30% 미만이거나 쓰러졌을 때 hurt. 전장 스프라이트에 쓸지는 B 판단 (2026-12-16) → 완료 (B#8)
- [E→B] UI 미리보기가 드물게 `cart still visible after click`으로 실패(PREVIEW_SEED=8041, main에서도 재현, 20시드 중 0회라 드묾). `tools/uipreview/Program.cs` 147~155행 수레 클릭 검사 — 클릭 후 1초 안에 수레가 다시 나타나는 경우인지 확인 필요. CI가 무작위로 빨개짐 (2026-12-16) → E가 처리: 원인은 강제 표시 전에 자연 등장 타이머(`CartTimer`)가 남아 클릭 직후 새 수레가 뜨는 것. `Program.cs`에서 `g.CartTimer = Balance.CartIntervalMax` 한 줄 추가 [cross:B], 시드 8041·8072 통과

- [A→B] 마지막 바퀴(지역 241~300) 바이옴 진입(`GameEventType.BiomeEntered`, `BiomeDef.Lap(zone) >= 4`) 때 알림/토스트: `Loc.Format("lap_echo_" + (int)BiomeDef.LapEchoTrait(zone), 바이옴 이름)` — 바퀴 진입 팁(lap_tip_4) 뒤 바이옴마다 두 번째 특성이 바뀐다. 적 정보에 `Combatant.LapEcho`도 표시 가능 (2026-12-16) → 완료 (B#10)
- [A→B] 다녀오셨어요 팝업을 `Game.SimulateOffline`이 돌려주는 `OfflineReport`(=`Game.LastOffline`)로 바꿔 주세요: 지금 GameRunner가 직접 계산하는 값 + 새 정보 `Migrations`(자리 비운 동안 자동 이주 횟수), `MigrationGain`(x배 강해짐), `Acorns`, `NewZones`(처음 가 본 지역 수), `ZoneBefore/ZoneAfter`, `Relics`, `Capped`. 예: "이주 2번 (x4.1 강해짐), 새 지역 +7" (2026-12-16) → 완료 (B#11)
- [A→B] 기록 탭 "엔딩까지 걸린 시간"을 `S.FastestEnding > 0` / `Duration(S.FastestEnding)`로 바꿔 주세요 — 데이터 초기화 뒤에도 남는 최단 기록(`EndingPlayTime`은 이번 게임 것이라 초기화하면 사라짐). 원하면 `S.Restarts`(재시작 횟수)도 표시 가능. 최단 이주·최고 배율·최고 바퀴는 이미 초기화를 넘어감 (2026-12-16) → 완료 (B#9)
- [C→B] 바퀴별 적 색: 엔딩 후 바퀴에서는 적 스프라이트 이름 뒤에 `@lap<n>`을 붙이면 됨(`n = BiomeDef.Lap(zone)`, 1~4; 0이면 붙이지 않음). 예: `"enemy_" + u.SpriteKey + "@lap2"`, 공격 프레임도 `"enemy_" + key + "_atk@lap2"`. `PixelArt.Get`이 몸 색만 바꿔 만들고 캐시함 → SpriteFactory 수정 불필요. 관련: `BattleView.cs` MakeEnemy, 기록 탭 도감 초상화는 그대로(평소 색) (2026-12-16) → 완료 (B#12)
- [C→B] 업적 이름에 짧은 제목: `Loc.AchievementFull(a)` / `Loc.AchievementFull(id)` = "첫 발걸음 · 지역 2 도달"(제목 한 ≤8자/영 ≤20자). 기록 탭 업적 줄(`Tabs.cs` 409)과 업적 토스트(`UiRoot.cs` 324)에서 `AchievementName` 대신 쓰면 됨. 길이 넘침은 render.py로 확인 부탁 (2026-12-16) → 완료 (B#13)
- [C→B] 투명 모드 땅 띠(B2용): 바이옴마다 `ground_<biome>`(16x24, 가로로 이어 붙여 타일링, 3배 = 48x72px). 윗면 외곽선·풀/이끼/돌판 → 흙 → 아래 6줄은 디더로 투명해짐. 캐릭터가 서는 윗면은 위에서 5번째 줄(`row 4`) → 타일 윗변을 `GroundY + 4*3`에 두면 발이 맞음. 불투명 모드는 지금처럼 단색 땅을 써도 됨(색은 같은 계열) (2026-12-17) → 완료 (B#22)
- [C→B] 어두운 바탕화면 대비(B2용): 캐릭터·적·모자는 이제 모든 가장자리에 1px 어두운 외곽선(흰 바탕·체크무늬에서 확인). 반대로 거의 검은 바탕에선 어두운 적(박쥐·바퀴벌레·검은 고양이)이 묻힘 → 투명 모드에서 스프라이트 뒤에 같은 스프라이트를 흰색 25~35% 알파로 상하좌우 1px(×배율) 어긋나게 깔아 은은한 테두리 권장. 스프라이트마다 왼쪽·오른쪽·위 1px 여백을 넣어 둬서 테두리가 잘리지 않음 (2026-12-17) → 완료 (B#22)
- [C→B] 참고: 위 여백 때문에 영웅 22x23, 적 18x17, 모자 +2/+1로 커짐(아래 중앙 피벗이라 화면 위치는 그대로, 미리보기 겹침 0). 모자 위치 상수 `Hats.SpriteHeadCol` 9→10으로 맞춤. 크기를 상수로 가정한 코드가 있으면 알려줘 (2026-12-17) → B 확인: B 코드는 스프라이트 크기를 상수로 가정하지 않음(전장·초상화 모두 `sprite.rect` × 배율), 미리보기 겹침·넘침 0
- [D→B] 설정 "창" 묶음에 비활성 소리 버튼 2개(B4와 함께): `Music.BackgroundMode`·`Sfx.BackgroundMode` (int 0=그대로, 1=작게(기본, 0.35배), 2=끄기, setter가 3으로 순환·PlayerPrefs 저장). 누를 때 `x.BackgroundMode = x.BackgroundMode + 1`. 문구는 B의 Loc.Ui에(예: "창 밖에 있을 때 음악: 작게"). 동작·검사는 D가 끝냄(미리보기 `AudioBackgroundPolicy`) (2026-12-17) → 완료 (B#21)
- [C→B] 미니 모드·창 버튼 아이콘(B1용): `icon_<이름>` 12x12, 모두 1px 외곽선(밝은/어두운 패널 어디서나 보임). 돈 `gold`·`ore`·`acorn`, 탭 `tab_party`(쥐 얼굴)·`tab_gear`(칼)·`tab_village`(집)·`tab_migrate`(화살표)·`tab_records`(책)·`tab_settings`(톱니), 창 `expand`(^)·`collapse`(v)·`minimize`(_)·`close`(X)·`pin`(항상 위 압정)·`drag`(손잡이 점 6개). 1·2배 정수 배율 권장(`UiKit.Icon(name, parent, "icon_gold", 2)`) (2026-12-17) → 레일 아이콘 완료 (B#24), 창 버튼 아이콘(minimize·close·pin·drag)은 E1 뒤
- [C→B] 곁눈질 신호 소재(B3용): `cue_sparkle_0/1/2`(같은 크기 반짝임 3프레임 — 0→1→2→1→0 순서로 0.08초씩 깜빡이면 자연스러움), `cue_arrow_down`(수레 위에서 통통 튀는 노란 화살표), `cue_arrow_up`(이주 적기, 초록 화살표), `cue_badge`(접힌 패널 탭 위 빨간 "!" 점). 모두 외곽선 있어 투명 모드 어떤 바탕에서도 보임. 2·3배 권장 (2026-12-17) → 완료 (B#25)

- [A→B] 자동 이주가 이제 해금 순간 자동으로 켜짐(해금도 10→5회). `GameEventType.AutoMigrateUnlocked` 알림 문구를 `auto_migrate_unlocked`("켜면…") 대신 `auto_migrate_unlocked_on`(Loc.Gameplay)으로 바꿔 주세요. 잠금 문구는 Balance 값을 쓰니 그대로 (2026-12-17) → 완료 (B#23)
- [A→B] 새 이벤트 "길 잃은 아기 쥐": `Game.PupVisible`/`PupVisibleTimer`(30초, `Balance.PupVisibleTime`) 동안 전장을 가로질러 걷는 아기 쥐 표시, 클릭 → `Game.ClickPup()`. 이벤트 `PupAppeared`(토스트 `pup_appeared`, 은은한 주의 끌기 — 수레보다 드묾, 지역 8부터 약 30~60분에 한 번), `PupRescued`(A=누적 수, V=도토리 → `Loc.F("pup_rescued", V)`), `PupMissed`(`pup_missed`, 조용히). 투명 모드 클릭 통과(`IsInteractiveAt`)에도 포함해 주세요. 기록 탭에 `S.PupsRescued`도 가능 (2026-12-17) → 완료 (B#23)
- [D→B] UI 미리보기 `GlanceSignals`가 `PREVIEW_SEED=8249`에서 `cart did not raise AttentionWanted`로 실패(main `d1e140a` 이후에서도 재현, CI 실행 번호에 따라 가끔 빨개짐). 같은 시드에서 `GlowReason`은 Cart로 통과하니, 검사 전에 이미 수레가 떠 있어 "새로 나타남" 알림이 리스너 붙이기 전에 나간 경우로 보임 — 검사 시작 때 `g.CartVisibleTimer = 0` 후 한 프레임 돌리고 다시 띄우면 될 듯 (2026-12-17) → 완료 (B#24에서 수정: 수레·아기 쥐를 먼저 끄고 한 주기 뒤 띄움; main a63ccd8에서 시드 8249 통과 확인)
- [C→B] 아기 쥐 스프라이트 들어감: `pup`(16x14, 오른쪽 봄, 도토리 안음) + `pup_walk0/1`(걷기, 깡충 뛸 때 번갈아) + `pup_look`(두리번: 가끔 멈춰 0.6초쯤 뒤돌아보기 — A 요청의 "두리번"). 네 장 같은 크기. 지금 코드는 `pup`을 1.5배로 써서 바로 반영되지만, 대역(영웅 그림) 기준 배율이라 미리보기 `32a_lost_pup`에서 영웅 키의 1/3쯤으로 너무 작고 누르기 어려움 → 영웅과 같은 배율(약 3배, 영웅 키의 60%쯤)이면 아기답고 누르기 좋음 (2026-12-17)
- [A→B] R1: 행군(스테이지 사이 걷기)은 Core에서 **시간**으로만 정해짐 — `Game.Marching`, `Game.MarchProgress`(0→1, `Balance.StageTransitionTime` 1.2초). 화면 폭·줌에 맞춰 걷는 거리를 늘려 그리되 속도/시간은 이 값을 따라 주세요(폭이 넓어도 밸런스 동일, 테스트로 고정) (2026-12-17)
- [A→B] R2 보이는 진행 데이터(Core/Goals.cs): `Goals.BuildingStage(S, BuildingType)` → -1 안 지음 / 0·1·2 그림 단계(레벨 1/5/15, `Balance.CampStageLevels`), `Goals.CampStages`=3. 진행 깃발 `Goals.Flags(game)` → `Total`(지역당 10, 마지막=보스), `Cleared`(이번 런에 꽂은 깃발 — 밀려나도 유지), `Current`(지금 위치 0-based), `AtBoss`, `Fraction`. 캐주얼 기준 단계 1은 약 2시간, 단계 2는 약 8시간에 생김 (2026-12-17)
- [D→B] 설정 소리 묶음에 "환경음" 크기 버튼 1개: `Ambience.Volume`(0~1, 0.1 단위, 기본 0.3, PlayerPrefs `ambience_volume`; `Music.Volume` 버튼과 같은 순환 방식). 문구는 B의 Loc.Ui(예: "환경음: 3"). 음악을 0으로 해도 환경음은 따로 남음 — "음악 끄고 환경음만" 조합 (2026-12-17)
- [D→B] 설정 소리 묶음에 "보스전 음악 강화" 켜기/끄기 버튼 1개: `Music.BossLayerOn`(bool, 기본 켬, PlayerPrefs `music_boss_layer`). 끄면 보스전에도 드럼·베이스가 안 겹침(바로 반영). 문구는 B의 Loc.Ui (2026-12-17)

## 기록

### B#1 "알림: 중요한 것만" 토글 (2026-12-16)
- 설정 4번째 줄(항상 위 아래)에 `알림: 전부 / 중요한 것만`. PlayerPrefs `quiet_toasts`. 작은 창으로 띄워두는 방치형 사용자용이라 위쪽에 둠.
- 판정은 `UiRoot.IsImportant(e)` 한 곳: 첫 발견·기능 해금 팁(영웅·스킬·도감·바이옴·모자·자동화·이주/마을/전통 가능·수레 첫 안내·새 바퀴 팁), 이주, 엔딩·세계의 끝, 유물·전설 장비. 벽 힌트는 실패 토스트 경로에서 따로 나오므로 그대로 유지(실패 문구만 숨김).
- 판단: 수레 보상·전통 선택 결과는 플레이어가 직접 누른 것의 응답이라 "소음"이 아니므로 유지. 업적·각성·지역 진입·보스 처치·실패·아깝다·보스 분노/소환·영웅 합류·스킬 사용은 숨김.
- `ToastFor`는 조용 모드에서도 항상 실행(실패 45초 묶음 타이머와 벽 힌트 대기열이 거기 있음).
- 미리보기: `13c_settings_quiet_toasts`, `20c_quiet_toasts` + 검증(힌트·도감 보임 / 실패·각성 안 보임). `ExpectNotOnScreen` 추가.
  - 함정: 토스트는 3개까지만 보여서 한 번에 4개를 쏘면 가장 오래된 게 밀려나 "안 보임" 검사가 공짜로 통과함 → 두 번에 나눠 쏨. 필터를 끈 돌연변이로 두 부정 검사 모두 실패하는 것 확인.

### B#2 "아깝다!" 알림 45초 묶기 (2026-12-16)
- 문제: 9시간 일지에서 2분에 3번 나오는 경우. Core는 새 최고 기록일 때만 `WallCloser`를 쏘므로 창 안의 마지막 것이 곧 최고 기록.
- 방식: 첫 번째는 바로 보여주고(반응성), 45초(`UiRoot.CloserWindow`) 안의 다음 것들은 보류 → 창이 끝나면 보류한 최고 기록 하나만. 최악에도 45초에 한 번.
- 보류분은 `NewMaxStage`(벽을 넘음)·이주·UI 재구성 때 버림(늦게 뜨는 "아깝다"는 틀린 말). 조용 모드면 보류분도 안 띄움.
- 보류 중에도 `_lastFailToast`는 갱신 → 같은 순간의 일반 실패 문구가 대신 뜨지 않음(기존 동작 유지).
- 미리보기 `20d_wall_closer_bundled`: 42%→31%→17% 연속 → 42%만 보임 → 창 뒤 17%만, 31%는 끝까지 안 보임 / 9% 보류 뒤 벽 돌파 → 안 보임. 검사 중엔 `runner.enabled=false`로 전투를 멈춤(실제 새 최고 기록·벽 돌파가 끼면 결과가 시드마다 달라짐). 문구 앞부분이 모두 같아서 10자 프로브 대신 숫자부터의 꼬리로 비교(`CloserTail`). 묶기를 끈 돌연변이로 실패 확인.

### B#3 기록 탭 "개인 기록" (2026-12-16)
- A의 `EndingPlayTime`·`FastestMigration`·`BestMigrationGain`·`BestLap`을 통계 아래 고정 줄(높이 46)에 2열로: 왼쪽 엔딩까지·최단 이주 간격, 오른쪽 최고 이주 배율·최고 바퀴. 2열이라 1000px 소형 창 영어에서도 들어감(`06d`).
- 값이 없으면 회색 "—"(0이 아니라 "아직 목표"로 읽히게). 바퀴 이름은 `rec_lap_0..4` 새 키(기존 `lap_land_*`는 영어가 "the Ancient lands"라 라벨에 어색).
- 목록 재생성 시 지우는 시작 인덱스를 `FixedRows=2`로(통계+개인 기록 유지).
- 발견: "데이터 초기화"가 GameState를 통째로 새로 만들어 개인 기록도 사라짐 → 재시작 비교라는 목적과 어긋남. 화면 제목에 약속하지 않고 A에 요청(gameplay.md).
- 미리보기 `06b`(한)·`06c`(영)·`06d`(영, 소형 창) + 빈 기록/채운 기록 문구 검증. 가짜 기록 값을 넣는 동안 `runner.enabled=false` — 안 그러면 높인 최고 지역으로 진짜 업적이 풀려 이후 샷이 오염됨(업적 48/46로 보였던 원인; 46 초과분은 미리보기가 모자 해금용으로 넣는 가짜 `x0..x25`).

### B#4 장비 비교 줄 (2026-12-16)
- 보관함 장비를 고르면 설명 아래 한 줄: `체리 착용 대비: 피해 ▲12%  골드 ▲10%  치명타 ▼2%` (이득 초록·손해 빨강, 같으면 "차이 없음", 착용 중 전설 능력이 사라지면 "★ 전설 능력 잃음").
- 비교 대상: 그 장비로 점수가 가장 많이 오르는 영웅(`GearTab.BestFor`, 장착 버튼 ▲▼와 같은 `Item.Score`). 영웅 4명 전부를 늘어놓으면 94px 상세 칸에 안 들어감 — 영웅별 총평은 이미 장착 버튼 화살표가 보여줌.
- `GearTab.Stats`: 설명과 같은 숫자(제련 배수 적용, 무기/방어구 주 능력치는 피해/체력에 합침, 치명·공속·흡혈은 제련 미적용). 흡혈은 설명처럼 % 없이.
- 미리보기 `08b`(1600)·`08c`(1000 소형) + 검증: `Stats` 차이 계산(제련 2배에서 주 능력치 +24, 치명 -2, 골드 20), 줄에 ▲·▼ 둘 다, 화면에 "치명타 ▼"/"골드 ▲". 고용된 모든 영웅 무기 칸에 기준 무기를 `SetEquipped`로 직접 넣고 끝나면 복원(`Equip`은 밀려난 장비를 자동 장착·분해해서 이후 샷을 오염시킴), 그동안 runner 정지.

### B#5 툴팁 — 재능·건물·전통 (2026-12-16)
- 원칙: 줄에 이미 쓰인 설명을 반복하지 않고 "줄이 말 안 하는 것"만. 
  - 재능: 순효과. 재능에 쓴 도토리는 보유 보너스(1개당 피해 +3%)에서 빠지므로 `피해 x1.25 × 도토리 보너스 x0.98 = x1.22`(1 미만이면 빨강). 골드/체력 재능은 이득 + "대가: 피해 x0.9x". 비용·보유·부족분.
  - 건물: 현재 → 다음 레벨 총합(`장비 효과 +10% → +20%`) + 광석 부족분.
  - 전통: 이름·설명 + "한 번 고르면 바꿀 수 없어요(이주해도 유지)" — `Traditions`는 초기화되는 곳이 없음(코드 확인). 고른 뒤엔 "선택한 전통"/"다른 쪽을 골랐어요".
- 위치: 마우스 좌표 계산 없이 전투 화면 오른쪽 위 하늘(패널 바로 왼쪽, 헤더 아래)에 고정 상자 하나. 패널 버튼과 가깝고 토스트(왼쪽 위)와 안 겹침. 표시 중 0.25초마다 다시 계산(비용·보유량이 움직임). 팝업은 항상 그 위.
- 구조: `TooltipSource`(IPointerEnter/Exit, `OnDisable`에서도 숨김 — 탭이 바뀌어 버튼이 파괴되는 경우), `UiKit.Tooltip(comp, Func<string>)`, `Tips.Talent/Building/Tradition`.
- 도구: 가짜 런타임에 포인터 인터페이스·`FakeRuntime.Hover/Unhover`, 파괴 시 `OnDisable` 호출(Unity와 같게; 기존 스크립트엔 OnDisable 없음 확인). 스텁 체크(`tools/unitycheck`, E 소유)에 포인터 인터페이스 5줄 + `activeInHierarchy` 1줄 추가 [cross:E].
- 미리보기 `22`(재능)·`22b`(전통, 이주 횟수를 잠시 올리고 전투 정지)·`22c`/`22d`(건물, 1600/1000) + 검증: 내용, 포인터 떠나면 사라짐, 탭 전환 시 사라짐. 프로브 함정: `tip_talent_net` 앞부분 "피해 "는 영웅 줄에도 있어 가운데 " × 도토리 보너스 "로 검사.

### B#6 적 공격 프레임 (C 요청) (2026-12-16)
- `HeroHurt`의 `S`(공격한 적 SpawnId)로 그 적이 0.18초 `enemy_<key>_atk` 프레임 + 파티 쪽으로 8px(보스 12px) 기울기. 영웅 공격 프레임과 같은 방식(`Lunge`/`ShowingAttack`), 사라지는 중인 적은 제외. 공격 프레임이 없으면 평소 프레임.
- 미리보기 `18d_enemy_attack_frame` + 검증: 스프라이트가 공격 프레임으로 바뀜, 쉬는 자리(X)보다 왼쪽, 0.3초 뒤 원래 프레임·자리로. 함정: 기준 위치를 화면에서 재면 그 적이 이미 자연 공격 중일 수 있음 → `EnemyView.X`와 비교.

### B#7 도감 이야기 툴팁 (C 요청) (2026-12-16)
- 기록 탭 도감에서 아는 종 아이콘에 마우스를 올리면 `이름  처치 N` + `enemylore_<key>` 한 줄. 모르는 종은 툴팁 없음(정체를 숨김). B#5 툴팁 상자 재사용.
- 툴팁 높이를 줄바꿈까지 추정(`UiRoot.TipLines`: 한글 등 넓은 글자 11px, 좁은 글자 6px) — 이야기 줄이 길어서 `\n` 개수만으로는 넘칠 수 있음.
- 미리보기 `06e_bestiary_lore` + 이야기 문구 검증. 가짜 런타임 `HoverNamed(이름)` 추가(버튼이 아닌 이미지에 마우스 올리기).

### B#8 영웅 표정 초상화 (C 요청) (2026-12-16)
- 원정대 탭 초상화: 체력 30% 미만이거나 쓰러지면 `_hurt`, 각성·합류·보스 처치 뒤 1.5초 `_happy`, 나머지 평소. hurt가 happy보다 우선.
- 레벨업마다 웃지는 않음: 자동 훈련이 초당 여러 번 레벨업해서 늘 웃는 얼굴이 됨 → 드문 순간에만.
- 전장 스프라이트엔 안 씀: 전장은 이미 공격 프레임·피격 빨강·쓰러짐 회전이 있고 16px 영웅 얼굴 차이는 거기서 안 보임.
- 미리보기 `02c_party_happy`, `02d_party_hurt` + 스프라이트 검증(행복 → 체력 20%에서 아픔 우선 → 2초 뒤 평소). 처음엔 두 번째 영웅의 행복을 검사했는데 이른 시점엔 굴착병만 고용돼 검사가 조용히 건너뛰어짐 → 굴착병 하나로 세 상태를 차례로.

### B#9 개인 기록이 초기화를 넘어감 (A 요청) (2026-12-16)
- A가 `CarryRecordsFrom`으로 기록을 넘겨줌(내 B#3 요청 처리). 화면: "엔딩까지" → "최단 엔딩"(`FastestEnding`), 제목 옆에 재시작했으면 회색 "(재시작 N회 포함)".
- 미리보기 `06b/06c/06d` 갱신 + 최단 엔딩·재시작 문구 검증.

### B#10 마지막 바퀴 메아리 특성 알림 (A 요청) (2026-12-16)
- 바퀴 4에서 바이옴 첫 진입(`BiomeEntered` V=1) 때 `lap_echo_<특성>`(바이옴 이름은 바퀴 접두사 없는 `biome_<key>` — `BiomeTitle`을 쓰면 "세계의 끝 세계 끝의 …"로 겹침). 첫 바퀴용 바이옴 팁 대신 나감(이미 아는 이야기). 재등반 때는 안 나옴(기존 바이옴 팁과 같은 규칙). "중요한 것만" 모드에서도 나옴(BiomeEntered).
- 적 체력바 특성 아이콘에 `LapEcho`도 포함(갑옷·독; 보호막은 원래 아이콘 없음).
- 미리보기 `20e_lap_echo_toast` + 문구 검증·첫 바퀴 팁 안 나옴 검증.

### B#11 다녀오셨어요 팝업 = OfflineReport (A 요청) (2026-12-16)
- 본문은 `UiRoot.OfflineSummary(game, report)`(B 소유)에서 만들고 `GameRunner.RunOffline`(E 소유)은 그걸 부르기만 [cross:E]: 직접 계산하던 전후 비교 코드 삭제.
- 최대 6줄: 기본 2줄 + `영웅 레벨 +N · 새 지역 +N` + `이주 N번 (xG 강해짐, 도토리 +A) → 지금 지역 Z` + `전설 N개 · 유물 조각 +N` + 창고 한도. 팝업 본문 칸(약 7줄)에 맞추려고 짧은 것끼리 한 줄로 묶음.
- 미리보기 `21b_offline_full`(한)·`21c_offline_full_en`(영): 모든 줄이 다 나오는 가짜 보고서로 넘침 검사 + 6줄 이하·이주/새 지역 문구 검증.

### B#12 바퀴별 적 색 (C 요청) (2026-12-16)
- 적을 만들 때 바퀴 1~4면 `enemy_<key>@lap<n>`(공격 프레임도 `_atk@lap<n>`). 그런 적에겐 예전 통째 색조(`LapTint`)를 더 입히지 않음(두 번 칠해지면 탁해짐). 스프라이트가 없으면 평소 스프라이트 + 색조로 대체. 도감 초상화는 평소 색 그대로.
- 미리보기 `18e_lap_colors_en` + 검증(바퀴 색 스프라이트 사용, 색조 없음). 함정: 바로 앞 장면이 전멸로 끝나면 적이 없어 검사가 공짜로 통과 → 시뮬을 손으로 돌려 웨이브를 세운 뒤 멈추고 검사, 없으면 실패.

### B#13 업적 제목 (C 요청) (2026-12-16)
- 기록 탭 업적 줄과 업적 토스트를 `Loc.AchievementFull`("제목 · 조건")로.
- 넘침 확인: 가장 긴 업적(언어별)을 토스트로 띄워 `20f_achievement_title_ko/en`, 가장 좁은 1000px 영어 `20g` — render --strict 통과(영어 최장 "Past the Venom · Set foot in the Legendary lands"가 소형 창 토스트 칸에 들어감).

### 정리 (2026-12-16 저녁)
- Actions 결제 문제로 잠시 멈췄다가 레포 공개 뒤 재개. 이후 항목마다 "main 머지 → rebase → 로컬 검사(스텁·미리보기 --strict) → 다음 커밋만 `stream/ui`로 push → PR → CI 초록 → 머지"를 반복해 B#3~B#13을 하나씩 머지. 임시 대기 브랜치 `stream/ui-next`는 이제 쓸모없음(여기선 브랜치 삭제 권한이 없어 남아 있음 — 지워도 됨).
- 요령: 노트 충돌은 거의 늘 `## 요청` 칸(다른 스트림이 새 요청을 붙이고 나는 "→ 완료"를 붙임) → 내 줄 + 새 줄을 합치면 됨.

### B#14 버전 표시·세이브 복구 팝업 샷 (E 요청) (2026-12-16)
- 설정 목록 맨 아래 회색 한 줄 `버전 {Application.version}`. FakeUnity·스텁 체크 `Application.version` 추가 [cross:E 스텁].
- 미리보기: `07d_settings_version`(목록을 맨 아래로 스크롤 — 가짜 ScrollRect엔 스크롤 위치가 없어 콘텐츠를 직접 위로 밈) + 문구 검증, `21d_save_recovered_ko/en`(E의 문구 그대로 팝업) + 제목 검증.

### B#15 원정대 버튼·장비 칸 툴팁 (2026-12-16)
- 레벨업(1)·x10·최대: `영웅 Lv.L → Lv.L+n`, 그만큼의 피해 배율(`BaseHeroDmg` 비), 각성 전이면 "다음 각성 Lv.N까지 K레벨, 골드 C (각성 피해 x3)" + 지금 수입(`GoldPerSecEma`)으로 걸리는 시간(하루 넘으면 생략), 비용·부족분. "최대"는 지금 골드로 살 수 있는 레벨 수(`Tips.Affordable`: 등비 합 역산 + 부동소수 보정).
- 고용: 영웅 설명 + 비용·부족분·걸리는 시간.
- 장비 칸(착용 중): 장비 설명 전체.
- 미리보기 `02e_tooltip_levelup`, `02f_tooltip_hire`(고용 가능한 영웅이 있을 때), `08d_tooltip_slot` + 검증(머리줄, 최대 레벨 목표, 비용 줄, 설명 첫 줄 `  (지역 ` — "지역 "만으론 화면 머리줄에도 있어 약함).

### B#16 미리보기 시나리오 파일 분리 + 결정성 복구 (2026-12-16)
- `tools/uipreview/Program.cs`(784줄) → `Program.cs`(진행 순서·공용 도우미, 약 420줄) + `Scenarios.Ui.cs`(화면 검사 14개 메서드) + `Scenarios.Audio.cs`(오디오 검사 3개). `PreviewProgram`은 partial, 공용 `G`/`Runner` 필드, `Fire(GameEvent)`(HandleEvent 리플렉션 13곳 대체). 실행 순서는 그대로 — 다른 스트림은 자기 시나리오를 해당 파일에 메서드로 붙이고 Main에 호출 한 줄.
- 발견: 같은 `PREVIEW_SEED`인데 JSON이 32개 달랐음 → 대사 RNG가 시드 없는 `System.Random()`(B 소유) → 세이브 RNG 상태로 시드(게임에선 플레이어마다 다르고 미리보기에선 고정). 남은 차이는 음악 WAV뿐(`Music.cs`가 `string.GetHashCode()`로 시드 — .NET에선 실행마다 바뀜) → D 요청 칸.
- 검증: 분리 전·후 `PREVIEW_SEED=77` 결과에서 JSON·PNG 차이 0개(WAV 제외), 효과음 재생 횟수 동일.

### B#17 미니 모드 1단계: 패널 접기 (B1) (2026-12-17)
- 기본은 접힘(`PlayerPrefs panel_open`=0): 전장이 폭 전체(오른쪽 120px 레일 제외). 레일(`MiniRail.cs`): 골드·초당 수입, 광석·도토리, 탭 6개(2×3, 배지 같이) — 누르면 패널이 그 탭으로 펼쳐짐, 아래 "◀ 펼치기". 펼친 상태는 기존 레이아웃 + 패널 오른쪽 위 "▶"(접기).
- 전장 고정 좌표(영웅 60~305, 적 420~600, 폭 742 기준)는 그대로 두고 `BattleView.SceneOffset = max(0, (폭-742)/2)`만큼 Actors·Fx를 옮김(말풍선도 더함). 1280 창의 펼친 상태는 0이라 기존 화면 그대로; 1280보다 넓은 창은 펼친 상태도 가운데로.
- 배지 판정을 `PanelView.BadgeStates(g)`로 빼서 패널이 꺼져 있어도 레일이 씀. 툴팁 상자는 전장 오른쪽 위에 붙임(레일/패널 어느 쪽이든 옆).
- 창 크기 프리셋 재정의와 창 버튼(E1 뒤)은 E 요청 칸에 사양 등록 — 미니 모드 2단계.
- 미리보기: `01_first_seconds`가 곧 새 사용자의 첫 화면(접힘, 검증), 그 뒤 펼쳐서 기존 순서. `MiniMode()`: 접기 → 패널 숨음·장면 가운데(오프셋 계산 검증)·레일 골드/펼치기 → `00a_mini`(1600)·`00b_mini_compact`(1000)·`00c_mini_en`, 레일의 "마을" → 패널이 마을 탭으로 열림 검증.

### B#18 투명 모드 그리기 + 클릭 판정 (B2) (2026-12-17)
- `UiRoot.SetTransparent(bool)`(PlayerPrefs `transparent_bg`, 다시 만듦): 하늘·언덕·하늘 소품(장식 뒤쪽 절반)은 GameObject째 끔(풍경 갱신이 `img.enabled`를 다시 켜므로), 헤더 그늘 알파 0, 루트 배경 알파 0. 땅 띠·캐릭터·버튼·토스트·말풍선은 그대로.
- 글자 외곽선: `UiKit.OutlineText`를 전장을 만드는 동안만 켬 — 패널·레일은 자기 배경이 있고, 작은 글씨에 외곽선을 두르면 오히려 뭉개짐(첫 시도에서 확인).
- `UiRoot.IsInteractiveAt(화면 좌표)`: 팝업 → 창 전체, 그 외 패널/레일, 전장 헤더 띠(버튼·나중 드래그), 캐릭터, 보이는 수레. Unity `RectangleContainsScreenPoint`는 꺼진 rect도 검사하므로 수레는 활성 여부를 따로 확인. 스텁 두 곳에 `RectTransformUtility` 추가 [cross:E 스텁].
- 설정 버튼은 아직 없음: 창 투명화(E3) 전엔 하늘 자리가 카메라 배경색으로 보이므로. E 요청 칸에 API 안내.
- render.py: JSON `bg:"clear"`면 체크무늬·밝은·어두운 바탕 세 장을 세로로 합성, 전장 글자(토스트·말풍선·버튼 제외)에 외곽선이 없으면 문제로 보고. 돌연변이(전장 외곽선 끔)로 외곽선 누락·대비 문제 4건 잡히는 것 확인.
- 미리보기 `TransparentMode()`: 하늘 꺼짐, 판정(영웅·레일·헤더 true / 빈 하늘·빈 땅 false, 펼친 패널 true), `30a_transparent_mini`·`30b_transparent_open`, 끝나면 되돌리고 하늘 복귀 확인. 판정 중엔 전투 정지.
- 남은 생각: 투명 모드에서 레일이 300px 높이의 불투명 기둥이라 무거워 보임 → B3/B4 때 레일 높이·투명도 재검토.

### 함정: 새 .cs 파일엔 .meta 필요 (2026-12-17)
- E가 CI에 `tools/unitycheck/check_project.py`(Unity 프로젝트 구조 검사)를 넣음 → `MiniRail.cs`를 .meta 없이 머지해 main이 빨개짐(내 PR #45에서 발견). `fileFormatVersion: 2` + `guid: <uuid4 hex>` 두 줄로 추가. 로컬 검사 스크립트에도 이 검사를 넣음 — 새 스크립트 파일을 만들면 반드시 .meta도.

### B#19 곁눈질 신호 (B3) (2026-12-17)
- `EdgeGlow`(전장 위 3px 테두리 4변): 천천히 숨 쉬는 반짝임(알파 0→0.55→0, 2.4초; 수레는 1.6초). 우선순위·색: 수레(금) > 벽 힌트(주황, 힌트 토스트 뒤 6초) > 이주 적기(초록, 자동 이주 꺼짐 + 도토리 +1 이상 + `AutoPlayer.ShouldPrestige` — 이주 탭 조언 "지금 이주하면 좋아요"와 같은 규칙).
- "알림: 중요한 것만"이면 수레는 안 반짝임(몇 분마다라 소음), 이주·벽은 반짝임. 접힌 패널 배지는 B#17 레일이 이미 함.
- E5용 `UiRoot.AttentionWanted`(static event): 켜지는 순간 "migrate"/"cart"/"wall"/"ending" — E 요청 칸에 목록·제안.
- 미리보기 `GlanceSignals()`: 수레 → Cart·알파>0·이벤트, 조용 모드 → 수레 꺼짐, 벽 힌트 → Wall·이벤트·6초 뒤 꺼짐. `31a_glow_cart`, `31b_glow_wall`.

### B#20 설정 묶음과 소제목 (B4) (2026-12-17)
- 설정 탭을 소제목(강조색 작은 글씨) 다섯 묶음으로: 창(크기·항상 위) / 알림·소리(알림·효과음·음악) / 화면·언어(언어·UI 크기) / 게임(보관 등급·도움말) / 데이터(내보내기·가져오기·초기화·버전).
- E1(테두리)·E3(투명·클릭 통과)·E5(깜빡임)·E6(자동 실행)과 D(비활성 때 소리) 옵션은 들어오는 대로 해당 묶음에 줄 추가 — 다른 스트림은 B 요청 칸에 PlayerPrefs 키·켜고 끄는 함수만 적어 주면 됨.
- 미리보기: `13c`에서 창·알림 소제목, `07d`(맨 아래)에서 데이터 소제목 검증.

### B#21 비활성 소리 버튼 (D 요청) (2026-12-17)
- 설정 "창" 묶음에 `다른 창 볼 때 음악: 그대로/작게/끄기`, `… 효과음: …` (`Music/Sfx.BackgroundMode` +1 순환). 미리보기: 한 번 누르면 단계가 넘어가고 문구가 바뀜 검증 후 원래대로.

### B#22 투명 모드 땅 타일·어두운 바탕 테두리 (C 요청) (2026-12-17)
- 땅: 투명 모드에선 단색 땅·땅 소품 대신 `ground_<biome>` 48×72 타일을 폭만큼 이어 붙임(윗변 `GroundY+12` — 5번째 줄에 발). 폭이 바뀌거나(미니 모드·프리셋) 바이옴이 바뀌면 다시 배치. 땅 소품은 타일 아래 디더 구간에 떠 보여서 끔.
- 테두리: `SpriteHalo` — 스프라이트 뒤(Root 첫 형제)에 흰 30% 복사본 4장을 스프라이트 1픽셀(×배율)씩 상하좌우로. 매 프레임 프레임 교체·뒤집기·쓰러짐 기울기·투명도를 따라감. 투명 모드에서 영웅(켤 때)·적(생성 때)에 붙음. 스텁에 `Transform.parent`·`Vector2*float`가 없어 부모를 넘기고 성분별 계산.
- 미리보기: 투명 모드 검사에 "땅 타일 있음", "살아있는 모든 캐릭터에 테두리 4장" 추가. `30a/30b` 갱신(어두운 띠에서 초록 딱정벌레가 테두리로 구분됨).

### B#23 길 잃은 아기 쥐·자동 이주 문구 (A 요청) (2026-12-17)
- 자동 이주 해금 토스트: `auto_migrate_unlocked_on`(이제 해금 순간 켜짐).
- 아기 쥐: `Game.PupVisible` 동안 땅 위를 왼쪽→오른쪽으로 통통 걸어가는 버튼(맨 앞), 누르면 `ClickPup`. 토스트: 등장(강조, "중요한 것만"에서도 — 드물고 보상 큼), 구출 `pup_rescued`(+도토리), 놓침(회색). 곁눈질 신호에 `Pup`(분홍, 수레보다 우선, 조용 모드에서도) + `AttentionWanted("pup")`. 클릭 통과 판정에 포함. 기록 탭 통계 끝에 `아기 쥐 구출 N`(1 이상일 때).
- 수레와 아기 쥐 위치에 `SceneOffset`을 더함 — 미니 모드에서 수레가 장면 왼쪽 구석만 지나가던 것 수정.
- 전용 스프라이트가 없어 굴착병 스프라이트를 1.5배로 대신 → C 요청 칸에 `pup` 요청.
- 미리보기 `LostPup()`: 등장 → 버튼·토스트·분홍 반짝임·이벤트·클릭 판정, 클릭 → 구출 수 +1·구출 토스트·사라짐, 기록 탭 숫자. `32a_lost_pup`, `32b_pup_rescued`.

### B#24 레일 아이콘 (C 요청) + 툴팁 폭 + 신호 검사 수정 (2026-12-17)
- 레일: 자원 줄 `icon_gold/ore/acorn`, 탭 버튼은 글자 대신 `icon_tab_*` 2배(24px) + 마우스 오버로 탭 이름(아이콘이 없으면 글자로 대체). C의 `expand(^)/collapse(v)`는 위아래 방향이라 좌우로 펼쳐지는 우리 패널엔 안 맞아 글자 버튼 유지. 창 버튼 아이콘은 E1 뒤.
- 툴팁 상자 폭을 글자 길이에 맞춤(`TipTextWidth`, 최대 360) — 한 단어 툴팁이 360px 상자에 들어가던 것.
- 검사 수정: `GlanceSignals`가 드물게 "cart did not raise AttentionWanted" — 신호는 꺼짐→켜짐 순간에만 이벤트를 쏘는데 검사 직전 자연 수레가 이미 떠 있던 경우. 수레·아기 쥐를 먼저 끄고 한 주기 기다린 뒤 띄움. 실패 시드(639330343691735224) 통과 확인. 로컬 검사가 시드를 출력하도록 바꿈.
- D의 `AudioGlance`도 한 번 드물게 실패(시드 미기록) → D 요청 칸에 관찰·추정 원인.
- 미리보기 `00d_mini_tab_hover` + 아이콘 존재·이름 툴팁 검증.

### B#25 곁눈질 신호 소재 (C 요청) (2026-12-17)
- 수레 위에 `cue_arrow_down`(2배) 통통, 이주 적기(`Reason.Migrate`)면 레일 이주 탭 위에 `cue_arrow_up`이 오르내림, 레일 배지를 점 대신 `cue_badge`(빨간 "!").
- 반짝임: 테두리 신호가 가장 밝을 때 전장 두 모서리(오른쪽 위·왼쪽 아래)에서 `cue_sparkle` 0-1-2-1-0을 0.08초씩 한 번(`EdgeGlow.SparkleAt`, 맥박 꼭대기 중심).
- 미리보기: 수레 화살표 있음, 신호 없을 때 이주 화살표 없음, 1.7초를 0.04초씩 돌려 반짝임이 "가끔만"(0 < 켜진 프레임 ≤ 절반) — 첫 반짝임 순간에 `31a_glow_cart` 샷. 이주 화살표 켜짐은 조건을 억지로 만들기 어려워 미검증(실제 Unity 확인 목록 후보).

### B#26 미니 모드 2단계: 테두리 없는 창의 버튼·드래그, 창 설정 (B1·B2·E 요청) (2026-12-17)
- E가 E1~E7을 끝냄(테두리 없는 창 기본, `SizePreset.FullWidth`, `Minimize/Close/BeginDrag/Drag/EndDrag`, 투명 창, 깜빡임, 자동 실행).
- 창 오른쪽 위 구석 20px 줄(테두리 없을 때만): 고정(항상 위, 켜지면 강조색)·최소화·닫기(C의 `icon_pin/minimize/close`, 이름은 마우스 오버). 닫기는 확인 팝업("진행은 저장돼요"). 그 줄만큼 패널·레일을 내림. 헤더 띠는 빈 곳을 끌면 창이 움직이는 손잡이(`WindowDragHandle` → WindowTools; 테두리 있으면 꺼짐) — 헤더 위 버튼은 그대로 클릭. 구석 줄은 클릭 통과 판정에 포함. 헤더 오른쪽은 돌격 나팔·스킬이 진행 막대 가까이 차 있어 창 버튼을 거기 두지 않음.
- 설정 "창" 묶음: 크기(큰 창 → "화면 너비 띠") / 항상 위 / 창 테두리 / 투명 모드(B2 버튼 — 지원 안 되면 E가 끄므로 매 Refresh 다시 읽음) / 작업표시줄 깜빡임 / Windows 시작 시 실행(지원될 때만) / 비활성 소리 2개. E의 `_hint`는 툴팁.
- 스텁 두 곳에 `IPointerDown/Up/DragHandler` [cross:E 스텁].
- 미리보기 `WindowChrome()`: 구석 버튼·드래그 손잡이·클릭 판정, 레일이 구석 줄 아래, 고정 토글·색, 닫기 확인→취소, 테두리 켜면 구석 줄 사라지고 끄면 돌아옴, 투명 모드가 이 환경에선 꺼짐으로 돌아오고 문구도 다시 읽힘, 화면 너비 띠 문구. `00e`, `00f`, `07e`.

