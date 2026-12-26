# 플랫폼·창·세이브·성능 심층 감사 (an-platform)

작성: 2026-12-25, 분석 전용(코드 수정 없음). 기준 코드: `/home/claude/wt/an-platform` (origin/main 92a55fb — PR #184 머지 전. CI 항목은 머지된 `ci.yml`로 다시 확인해 맨 아래에 덧붙임).
**실기(Windows·Unity) 없음.** "확인됨"은 코드 읽기 + 여기서 돌린 벤치(Core 단독, 가짜 Unity 런타임)로 확인한 것만. Win32·GPU·Unity 내부 동작은 전부 "추정"이고 근거 세기를 상/중/하로 적음.

벤치 코드(레포 밖, 커밋 안 함): `/tmp/anp/corebench`(Core + SaveFiles 단독), `/tmp/anp/uibench`(가짜 Unity 런타임에 실제 Game/ 코드, 프레임별 할당·객체 수 계측). 결과 원문 `/tmp/anp/uibench/run1.log`.

---

## 0. 한눈에

- **P0 멈춤**: Core 따라잡기·오프라인 시뮬은 원인이 아님(측정: 400스텝 0.2~10ms, 오프라인 상한 15시간치 0.35초). 남는 것은 **주 스레드에서 도는 "남을 기다리는" 호출** — 1순위 `SHAppBarMessage`(탐색기 작업표시줄에 시간제한 없는 SendMessage, 2초마다), 2순위 동기 파일 저장(fsync, 20초마다 + 포커스 잃을 때마다), 3순위 매 프레임 GPU 읽어오기(`ReadPixels`).
- **P8 힙 증가**: 원인 하나 확인됨 — `UiKit._iconAsked`(정적 사전)가 **부서진 Image를 계속 붙들고 있음**. 가짜 런타임 60분에 107 → 44,695개(그중 44,660개가 이미 부서진 것). 실기 로그의 10분당 +4~6MB와 크기가 맞음.
- **P5 항상 위**: 로그상 "전체화면 앱에 양보"가 원인. 양보 판정이 느슨하고, 양보 방식(`HWND_NOTOPMOST`)이 실제로는 뒤로 안 가며, 돌아올 때 3초 늦음.
- **P6 fps**: 숫자(10→20)만 올리면 CPU가 프레임당 약 8ms(실기 로그 역산)라 비례해서 오름. 양보 오판(2fps)이 체감 하락의 큰 몫.
- **세이브**: 백업 회전이 실패하면 **저장 자체가 계속 막히는** 경로가 있음(코드로 확인). 시계가 과거로 가면 백업 회전이 멈춤.

---

## 1. P0 — "1분쯤 멈췄다가 저절로 풀림(응답 없음)"

"응답 없음"이 뜨는 조건: 창을 가진 스레드가 5초 넘게 메시지를 안 꺼냄(= Unity 주 스레드가 한 프레임 안에서 5초 넘게 막힘). 2fps(양보·최소화) 자체는 0.5초 간격이라 해당 없음.
예외·경고가 로그에 없었다 = 예외 없이 **기다리기만 한** 호출. 저절로 풀렸다 = 기다리던 상대(탐색기·디스크·GPU·오디오 장치)가 돌아옴.

### 후보 순위

| 순위 | 후보 | 근거 세기 | 왜 이 순위인가 |
|---|---|---|---|
| 1 | PLAT-01 `SHAppBarMessage` → 탐색기에 시간제한 없는 `SendMessage` (2초마다) | 중상 | 코드에서 유일하게 "다른 프로세스가 답할 때까지 무한정 기다리는" 주기 호출. 탐색기가 수십 초 굳는 일은 흔하고, 풀리면 같이 풀림. 예외 없음. |
| 2 | PLAT-03 주 스레드 동기 저장 (`Flush(true)` + 지우기 + 이름 바꾸기, 20초마다·포커스 잃을 때마다) | 중 | 디스크가 바쁘면(업데이트·백신 검사·HDD 깨어남) fsync가 초~수십 초 걸림. 여기 디스크에서도 평균 4.6ms, 최악 28.8ms. |
| 3 | PLAT-04 `PixelHit`의 매 프레임 `ReadPixels`(GPU 동기 읽어오기) | 중하 | 전체 캔버스라 커서가 거의 늘 창 안 → 초당 20~30번 GPU를 기다림. 노트북 하이브리드 GPU(RTX 3060 Laptop)가 절전에서 깨거나 다른 앱이 GPU를 꽉 쓰면 그만큼 멈춤. 1분은 길지만 드라이버 재설정이면 가능. |
| 4 | PLAT-05 오디오 장치 변경(블루투스 연결·해제, HDMI) 때 Unity 오디오 재초기화 | 하 | Unity 이슈 트래커에 같은 증상 보고가 있으나 Windows·지속 시간 미확인. 사용자에게 그 순간 장치 변화가 있었는지 물어야 함. |
| 5 | 시스템 전체 멈춤(절전 진입, 디스크 100%, 메모리 부족) | 하 | 게임 탓이 아닌 경우. 워치독(PLAT-02)이 "프로세스 전체가 멈췄는지, 주 스레드만인지"를 가려 줌. |
| — | PLAT-06 `Game.Tick` 따라잡기 루프·오프라인 시뮬 | **기각(측정)** | 아래 수치. |
| — | 음악 클립 생성(작업 스레드 Join) | **기각(코드)** | 게임 경로는 `IsCompleted`만 보고 기다리지 않음(`Music.cs:248-263`). `Wait()`는 미리보기용 `FinishPending`뿐. |
| — | GC | 기각 | 관리 힙 30MB. 수십 ms 수준. |

---

### PLAT-01 `SHAppBarMessage`가 탐색기를 무한정 기다림 — P0 1순위
- **심각도**: 높음 · **추정(근거 중상)**
- **파일:줄**: `Game/WindowTools.cs:247-255`(`AutoHideBarOn`), `:259-271`(`TryDockArea`), `:448-468`(`KeepDocked`), 부르는 곳 `Game/GameRunner.cs:562-571`(2초마다).
- **원인**: `SHAppBarMessage`는 shell32 안에서 `Shell_TrayWnd`(탐색기 작업표시줄 창)를 찾아 `WM_COPYDATA`를 **`SendMessage`로** 보냄(시간제한 없음 — ReactOS 소스와 Geoff Chappell 분석 기준, 실제 Windows도 같은 구조). 탐색기의 작업표시줄 스레드가 굳어 있으면 우리 주 스레드도 그 호출 안에서 같이 굳고, 탐색기가 풀리면 같이 풀림.
  - 지금 조건이 거의 모든 PC에서 참: `:267`의 `area.Y == full.Y && AutoHideBarOn(full, ABE_TOP)` — 작업표시줄이 아래에 있으면 작업 영역 위쪽 = 모니터 위쪽이라 **2초마다 한 번씩 반드시 호출됨**. 자동 숨김을 안 써도.
  - 같은 `TryDockArea`를 `DockAreaWidth/Height`·`PlaceStrip`·`RememberPosition`·`TryStripState`·`GrowUp`·창 끌기 중 매 프레임(`Drag`, `:429`)도 부름.
- **고칠 명세**
  1. `TryDockArea`: 탐색기를 부르기 전에 걸러냄 — `work`의 네 변이 `full`과 **모두 같을 때만**(= 이 모니터에 자리 차지한 작업표시줄이 없음 → 자동 숨김이거나 작업표시줄 없는 보조 모니터) 자동 숨김을 물음. 작업표시줄이 보이는 보통 PC에서는 탐색기 호출 0회.
  2. 그 물음도 주 스레드에서 하지 않음: 결과를 `static volatile int _autoHideEdges`(비트: 아래 1, 위 2)에 캐시하고, 갱신은 `ThreadPool`/`Task.Run` 한 건만(진행 중이면 새로 안 띄움), 최소 간격 10초 + 작업 영역이 바뀐 직후 1회. 주 스레드는 캐시만 읽음. 작업 스레드가 굳어도 게임은 계속 돎.
  3. (대안, 탐색기 호출을 아예 없애기) `FindWindowExW(0, 0, "Shell_TrayWnd"/"Shell_SecondaryTrayWnd", null)` + `GetWindowRect`(둘 다 기다리지 않는 호출)로 작업표시줄 사각형을 읽어, `work == full`인 모니터에서 그 사각형이 붙은 변을 자동 숨김 변으로 봄.
  4. 같은 이유로 `SHQueryUserNotificationState`(`:602`, 1초마다)도 2번의 작업 스레드 캐시로 옮김(내부 구현을 확인 못 했음 — 셸 호출은 전부 주 스레드 밖으로).
- **계측**: 셸 호출마다 `Stopwatch`; 200ms 넘으면 `Debug.LogWarning("[hitch] " + Clock() + " shell call <이름> took Nms")`. PLAT-02의 발자국에 `"window:KeepDocked"` 등.
- **테스트**: 순수 함수로 뺌 — `WindowPlacement.NeedsAutoHideQuery(work, full)`(네 변이 같을 때만 true) 4케이스: 아래 작업표시줄(false), 자동 숨김(true), 왼쪽 작업표시줄(false), 작업표시줄 없는 보조 모니터(true).
- **실기 확인 한 줄**: 작업 관리자에서 "Windows 탐색기"를 일시 중단(리소스 모니터 → explorer.exe → 일시 중단)한 채 10초 → 띠가 계속 움직여야 함(지금은 2초 안에 굳을 것으로 예상 = 원인 재현).

### PLAT-02 멈춤 계측이 "풀린 뒤, 내 몫만" 남김 — 워치독 필요
- **심각도**: 높음(원인 확정 수단) · **확인됨(코드)**
- **파일:줄**: `Game/GameRunner.cs:529-546`(`NoteHitch`), `:548-602`(`Update`).
- **지금 `[hitch]`가 못 잡는 것**
  1. 멈춘 **동안**에는 아무것도 안 남음(풀린 다음 프레임에 한 줄). 사용자가 강제 종료하면 기록 0.
  2. `window/sim/save` 세 구간만 잼. 빠진 곳: `PixelHit.Sample`의 `ReadPixels`(프레임 끝 코루틴, `PixelHit.cs:51`), `OnApplicationFocus → SaveAll`(`GameRunner.cs:656-661`, Update 밖), `ApplyWindow` 코루틴(`Screen.SetResolution`), 다른 컴포넌트의 Update(UiRoot·BattleView·MusicDriver), 그리기·Present·오디오 등 Unity 내부.
  3. `window` 구간이 한 덩어리(끌기·`KeepDocked`·`ApplyFramePolicy`의 셸 호출·`TickClickThrough`가 섞임) — 어느 Win32 호출인지 모름.
  4. "주 스레드만 멈춤"과 "PC·프로세스 전체가 멈춤(절전, 디스크 100%)"을 구분 못 함.
- **고칠 명세** (`GameRunner` 또는 새 `Game/Watchdog.cs`, UnityEngine 최소 의존)
  - 주 스레드: `static volatile string Phase`(발자국)와 `static long _beatTicks`(`Interlocked.Exchange`로 `Stopwatch.GetTimestamp()`). `Update` 맨 앞에서 beat, 구간마다 `Phase = "window:altdrag" / "window:policy" / "window:clickthrough" / "window:keepdocked" / "sim" / "save" / "idle"`(Update 끝에서 `"idle"` = 그 뒤는 그리기·다른 스크립트·OS). `PixelHit.Sample` 앞뒤 `"pixelhit"`, `SaveFiles.Write` 안 `"save:flush" / "save:rotate" / "save:rename"`, `ApplyWindow`의 `"window:setresolution"`, `OnApplicationFocus`의 `"focus:save"`.
  - 워치독 스레드(`IsBackground = true`, 1초마다 깸): `now - beat`가 3초·10초·30초·60초를 넘는 순간마다 `persistentDataPath/hitch.log`에 한 줄 덧붙임(`File.AppendAllText`; Player.log와 별도라 주 스레드가 굳어도 써짐): `시각, 멈춘 지 N초, phase=<발자국>, 포커스/양보/최소화, 관리 힙`.
  - 워치독 자신의 깨는 간격도 잼: 1초 잠들었는데 5초 넘게 지나 있었으면 `"watchdog itself stalled Ns: whole process or PC was frozen (sleep, disk, memory)"` — 주 스레드 탓이 아님을 가림.
  - `[perf]` 줄에 "지난 10분 가장 긴 프레임 N초(phase)" 추가.
  - 풀린 뒤 `NoteHitch` 줄에 `hitch.log` 마지막 발자국을 같이 찍음.
- **테스트**: 가짜 런타임에서 `Frame(dt)`는 시간을 건너뛸 뿐 실제로 안 멈추므로, 워치독의 판단부를 순수 함수(`Watchdog.Judge(beatAgeSec, selfGapSec, lastReportedSec)` → 남길 줄 종류)로 빼서 임시 콘솔 6케이스.
- **실기 확인 한 줄**: 띠가 굳는 일이 또 생기면 `%USERPROFILE%\AppData\LocalLow\Neogulee\Burrow Brigade\hitch.log` 전체를 붙여 달라.

### PLAT-03 저장이 주 스레드에서 디스크를 기다림 — P0 2순위
- **심각도**: 중상 · **추정(근거 중)** — 경로는 확인됨, 실제 지연은 실기 디스크에 달림
- **파일:줄**: `Game/SaveFiles.cs:95-119`(`Write`: `:104 fs.Flush(true)`, `:108 Rotate`, `:109 File.Delete`, `:111 File.Move`), `Game/SaveSystem.cs:34-46`, `Game/GameRunner.cs:492-496`(`SaveAll`), `:593-594`(20초마다), `:655-661`(일시정지·**포커스를 잃을 때마다**), `:763`(종료).
- **원인**: `Flush(true)` = `FlushFileBuffers`. 디스크가 바쁠 때(Windows 업데이트·백신 전체 검사·HDD 깨어남·SSD 정리) 초 단위로 막힘. 다른 창을 누를 때마다도 저장하므로 Alt+Tab 직후가 특히 취약. 10분마다 백업 회전(복사 1 + 이동 2)이 더 붙음. 실패는 예외로 잡혀 경고가 남지만 **느린 성공은 아무 흔적이 없음**.
- **여기 측정**(Linux 디스크, 5.2KB 세이브): `Serialize` 0.057ms, `SaveFiles.Write` 평균 4.6ms·최악 28.8ms(30회).
- **고칠 명세**
  1. 직렬화는 주 스레드(0.06ms), **파일 쓰기는 작업 스레드 하나**: `SaveSystem.Save`가 문자열을 `volatile string _pending`에 넣고 신호(`AutoResetEvent`) → 작업 스레드가 최신 것만 `Files.Write`. 쓰는 중에 새 것이 오면 덮어씀(가장 최신 하나만).
  2. 종료(`OnApplicationQuit`)와 `ResetSave`/`LoadState`는 동기: 작업 스레드를 최대 2초 `Join`하고 남았으면 주 스레드에서 직접 씀.
  3. 포커스 잃을 때 저장은 "마지막 저장 후 5초 이상 지났을 때만".
  4. `Write` 안에서 걸린 시간을 재서 250ms 넘으면 `Warn("save: slow write Nms (flush a, rotate b, rename c)")`.
- **테스트**: `/tmp/anp/corebench`처럼 SaveFiles는 Unity 없이 돎 — 작업 스레드 버전에 (a) 연속 100번 요청 → 마지막 내용이 디스크에 있음 (b) 쓰는 중 종료 → Join 뒤 최신 내용 (c) 쓰기 실패 뒤 다음 요청 성공.
- **실기 확인 한 줄**: Player.log에 `save: slow write` 줄이 있는지.

### PLAT-04 매 프레임 `ReadPixels` — P0 3순위이자 CPU·fps 문제
- **심각도**: 중 · **추정(근거 중하; 프레임당 비용이 있다는 것은 상)**
- **파일:줄**: `Game/PixelHit.cs:30-39`(프레임 끝마다), `:41-63`(`Sample`, `:51 ReadPixels`), `Game/GameRunner.cs:408`(`AfterSample`), `:702-711`(`TickHoverFrameRate`).
- **원인**: `Sample`은 "커서가 창 안이면" 읽음(`:45`). 전체 캔버스에서는 창 = 작업 영역 전체라 **커서가 작업표시줄이나 다른 모니터에 있을 때 말고는 매 프레임** 5×5 픽셀을 GPU에서 동기로 읽어 옴. `ReadPixels`는 그 프레임의 GPU 작업이 끝날 때까지 CPU를 세움. 평소 1ms 안팎이어도 GPU가 다른 앱에 묶이거나 절전에서 깨는 동안은 그대로 멈춤.
- **고칠 명세**
  1. 읽을 필요가 없는 곳에서는 안 읽음: 커서가 `runner.WorldRect`(띠) 밖이고 메뉴가 닫혀 있으면(`!UiRoot.PanelOpen`, 팝업 없음) 그려진 것이 없으니 **읽지 않고 "통과"로 답함**. 메뉴가 열려 있으면 메뉴 사각형 안에서만. (띠 위쪽 허공이 화면의 대부분이라 읽기 횟수가 대부분 사라짐.)
  2. 띠 위에서도 커서가 지난 표본에서 1px 이상 움직였거나 마지막 표본이 0.1초 넘었을 때만 다시 읽음.
  3. `ReadPixels` 앞뒤 `Stopwatch`, 50ms 넘으면 `[hitch] pixel read Nms` 경고. 10분 `[perf]` 줄에 "pixel reads N, 평균 ms, 최대 ms".
  4. (다음 단계) `AsyncGPUReadback.Request`로 바꾸면 기다림 자체가 없어짐(1~3프레임 늦음 → 판정은 실루엣 `HitMask`로 먼저, 결과가 오면 고침).
- **테스트**: 1번의 "읽을지" 판단을 순수 함수로(`PixelHit.ShouldSample(cursor, worldRect, menuOpen, menuRect, modal, lastX, lastY, sinceLast)`), 가짜 런타임에서 띠 밖 커서 → 표본 0회.
- **실기 확인 한 줄**: `[perf]`의 pixel reads가 10분에 수백 회 수준으로 줄고(지금은 최대 1.2만~1.8만 회 추정), 띠 위 클릭·허공 클릭 통과(체크리스트 4.1)는 그대로.

### PLAT-05 오디오 장치가 바뀔 때 Unity가 멈춤 — P0 4순위
- **심각도**: 중 · **추정(근거 하)**
- **근거**: Unity 이슈 트래커에 "오디오 장치를 연결·해제하면 플레이어가 버벅임"(issues/5857), "블루투스를 끄면 플레이어가 멈춤"(Android, issues/17139) 보고. Windows에서 얼마나 멈추는지는 확인 못 함. 우리 코드에는 관련 처리 없음.
- **고칠 명세**(D와 나눔): `AudioSettings.OnAudioConfigurationChanged += changed => Debug.Log("[audio] " + GameRunner.Clock() + " configuration changed, device changed: " + changed)` — 최소한 시각을 남겨 `hitch.log`와 맞춰 봄. 스텁(`tools/unitycheck/UnityStubs.cs`)·가짜 런타임에 `AudioSettings` 추가 필요.
- **실기 확인 한 줄**: 게임을 켠 채 블루투스 이어폰을 연결·해제해 띠가 멈추는지.

### PLAT-06 따라잡기 루프·오프라인 시뮬 — 원인 아님(측정)
- **확인됨(벤치)**. 상태: 시드 42, 지역 34·스테이지 331·이주 8회·영웅 Lv 727/687/645/611(사용자 상황과 비슷).
- `Game.Tick(0.05)`: 평균 0.0011ms, 18만 틱 중 최악 8.8ms(식구 게시판 갱신), 5ms 넘는 틱 5개.
- 따라잡기 한 프레임(`GameRunner.cs:581-589`): 198스텝(dt 9.9초) 0.09~8.2ms, **상한 400스텝 0.18~9.7ms**, 이벤트 119개/프레임.
- `SimulateOffline`(dt > 10초 경로, `GameRunner.cs:574-579` → `Game.Simulation.cs:25-64`): 11초 1.8ms, 1시간 37ms, 8시간 363ms, **상한(이 상태 15시간) 350ms**. 한 달을 넣어도 상한에서 잘려 366ms.
- 가짜 런타임에서 UI까지 포함한 한 프레임: dt 9.9초 = `GameRunner.Update` 0.7ms(이벤트 54개 전달, 새 객체 10개), dt 3600초 = 28ms. 다음 프레임이 무거워지지도 않음(띄우는 숫자 40개·투사체 24개 상한: `BattleView.Events.cs:211`, `:224`).
- 이주 직후 1초: 자동 훈련이 한 번에 레벨 약 1,000~1,300개를 삼(`AutoPlayer.cs:14-39` 상한 2000) → 이벤트 1,346개가 한 번에 전달됨. 가짜 런타임에서 46프레임 합계 28ms, 새 객체 63개 → 실기에서도 수십 ms 수준으로 추정(멈춤 원인 아님, 한 프레임 끊김 정도).
- **남는 설계 흠(낮음)**: 한 프레임이 10초를 넘으면 "절전"으로 보고 오프라인 시뮬로 채움(`:574-579`). 60초 넘으면 "자리를 비운 동안" 팝업이 뜸 → **멈춤이 1분 넘었다면 풀린 직후 그 팝업이 떴어야 함**(사용자에게 물을 것: 길이를 가늠하는 단서).

### PLAT-07 멈춘 동안 화면 전체가 "응답 없음" 유령 창에 덮임 — 피해 줄이기
- **심각도**: 중 · **추정(근거 중)**
- **파일:줄**: 해당 코드 없음(추가할 것). 관련: 창이 작업 영역 전체 + 항상 위(`GameRunner.cs:449-450`, `WindowTools.cs:41-50`).
- **원인**: Windows는 5초 넘게 응답 없는 창을 "유령 창"으로 바꿔치움. 우리 창은 화면 전체 크기·항상 위라, 평소엔 투명·클릭 통과이던 영역까지 유령 창이 덮어 **멈춘 동안 바탕화면과 다른 앱 클릭을 가로챌 수 있음**(그래서 띠만이 아니라 PC가 멈춘 것처럼 느껴짐).
- **고칠 명세**: `GameRunner.Awake` 맨 앞(Windows 플레이어만)에서 `[DllImport("user32.dll")] static extern void DisableProcessWindowsGhosting();` 한 번 호출. 멈춰도 창이 그대로(투명·클릭 통과 상태 유지)라 띠만 굳어 보임.
- **실기 확인 한 줄**: PLAT-01의 재현 방법(탐색기 일시 중단)으로 굳힌 뒤 바탕화면 아이콘·다른 창 클릭이 되는지.

---

## 2. P8 — 관리 힙 증가 (7.7 → 19.0 → 25.3 → 29.4MB / 10분)

### PLAT-08 `UiKit._iconAsked`가 부서진 Image를 끝없이 붙듦 — 확인됨
- **심각도**: 높음(시간에 비례해 계속 늚) · **확인됨(가짜 런타임 측정 + 코드)**, 실기 MB와의 일치는 추정(근거 중상)
- **파일:줄**: `Game/UiKit.cs:319-327`(`Icon`: `:324 _iconAsked[img] = scale`), `:329`(사전), `:145-161`(`Remember` — 여기서만 청소), `Game/BattleView.Events.cs:209-216`(`Shoot` = 투사체마다 `UiKit.Icon`), `:200-207`(`Poof`: 처치마다 반짝이 3 + 동전 1 + 연기), `Game/BattleView.cs:265-301`(`MakeEnemy`: 적마다 아이콘 1~5개), `:598`·`:554`·`:562`(전부 `Destroy`).
- **원인**: `UiKit.Icon`은 만든 Image를 정적 사전에 넣는데, 죽은 항목 청소는 **글자(Text)를 400개 만들 때마다 한 번**(`Remember`의 `_sincePrune`)뿐. 메뉴를 닫고 켜 두면 글자는 거의 안 만들어짐(띄우는 숫자는 재사용) → 청소가 몇 시간에 한 번도 안 옴. 그사이 투사체·적 그림·효과가 초당 12~30개씩 만들어졌다 부서지며 사전에 남음. 사전이 붙든 부서진 Image(관리 쪽 껍데기 + 그것이 가리키는 이벤트·색 변환기·배열)는 GC가 못 치움.
- **측정**(가짜 런타임, 20fps, 메뉴 닫힘, 지역 17→47, 이주 2회, 게임 시간 60분):

  | 분 | `_iconAsked` 항목 | 그중 부서진 것 | `_asked`(글자) | 살아 있는 객체 |
  |---|---|---|---|---|
  | 0 | 107 | 60 | 107 | 467 |
  | 10 | 4,086 | 4,053 | 121 | 429 |
  | 30 | 21,259 | 21,224 | 155 | 439 |
  | 60 | 44,695 | 44,660 | 189 | 439 |

  - 60분 동안 새 글자는 82개뿐 → 400개 문턱에 닿으려면 약 5시간. 그때까지 **약 20만 개**가 쌓임.
  - 분당 약 745개. 실기 로그의 10분당 +6.3MB, +4.1MB를 7,450개로 나누면 항목당 0.55~0.85KB — uGUI Image 껍데기 하나(이벤트 객체·`Vector3[4]`·색 변환기 포함)와 맞는 크기. 첫 10분의 +11MB는 시작 직후 그림·소리 캐시가 차는 몫이 섞임.
  - 살아 있는 객체 수는 429~467로 평평 → E16의 "분당 살아 있는 객체 수 평평" 관찰과 모순 없음(새는 것은 객체가 아니라 사전 항목).
- **고칠 명세**
  1. `UiKit.Icon`에 자기 청소: `if (++_sinceIconPrune >= 256) { _sinceIconPrune = 0; PruneIcons(); }` — `PruneIcons`는 `!kv.Key`인 키만 지움(`FitIcon` 재계산은 하지 않음; 그건 `RefitFonts`처럼 배율이 바뀔 때만).
  2. 잠깐 쓰고 버리는 그림은 아예 등록 안 함: `UiKit.Icon(name, parent, key, scale, bool track = true)`; `Shoot`·`Poof`·`PlayFrames`·`MakeEnemy`는 `track: false`(이들은 정수 배율 띠 캔버스에만 그려져 `FitIcon`이 배율을 건드리지 않음 — `UiKit.cs:337`).
  3. `_asked`(글자)도 같은 구조라 문턱을 400 → 128로.
  4. (더 좋음, B1과 나눔) 투사체·적 뷰를 재사용(`Stack<Image>`): 초당 12~30개의 GameObject 생성·파괴가 사라져 GC 쓰레기와 캔버스 재구성도 줄어듦.
- **테스트**: `UiKit`에 `public static int TrackedIcons { get { return _iconAsked.Count; } }`를 두고 미리보기 시나리오(또는 `/tmp/anp/uibench`를 `tools/`로 옮겨)에서 "게임 시간 10분 뒤 `TrackedIcons` < 살아 있는 Image 수 + 300". 지금 코드는 4,086으로 실패.
- **실기 확인 한 줄**: `[perf]` 줄의 managed heap이 1시간 동안 10분마다 +1MB 안쪽으로 평평해지는지(지금은 +4~6MB).

### PLAT-09 그 밖의 반복 할당(쓰레기) — 고칠 가치 순
- **심각도**: 중하(새는 것이 아니라 GC를 자주 부름) · **확인됨(측정) / 실기 양은 추정**
- **측정**(가짜 런타임, 메뉴 닫힘): 프레임당 합계 약 2.0KB(30fps) — `BattleView` 1.7KB, `GameRunner`(틱 + 이벤트 전달) 0.22KB, `UiRoot` 64B. 객체 생성 12~31개/초, 이벤트 6~34개/초. 메뉴가 열려 있으면 `PanelView`가 +0.3~2.1KB/프레임(원정대·이주 탭이 0.2초마다 글자를 다시 조립).
- **어디서**(코드):
  - GameObject 생성·파괴: `BattleView.Events.cs:212`(투사체), `BattleView.cs:257-301`(적 하나에 객체 5~8개, `:290 new[] { EnemyTrait.Armored, EnemyTrait.Poison }` 배열도 매번), → PLAT-08의 4번(재사용).
  - 이벤트마다 문자열: `Sfx.cs:194`(`"kill" + _killStep`), `Sfx.cs:370`(`"hit:" + Music.CurrentBiome`, 공격마다), Core의 `SpawnId.ToString()`(전투 이벤트마다, 예: `Game.Simulation.cs:435`)와 받는 쪽 `long.TryParse`(`BattleView.Events.cs:22`). → `Sfx`는 키 문자열 배열을 미리 만들어 둠(`KillKeys[8]`, 바이옴별 `HitKey` 캐시). `GameEvent`에 `long Id` 칸을 더하는 것은 A와 상의(세이브와 무관한 런타임 구조체).
  - `GameRunner.cs:607` `Game.Events.ToArray()`(이벤트 있는 스텝마다 배열) → 재사용 버퍼 `List<GameEvent> _dispatch`에 `AddRange` 후 `Clear`.
  - `TransparentUi.cs:39` `FindObjectsByType<Graphic>` 1초마다(모든 Graphic 배열 + 네이티브 훑기) → 새로 만든 UI만 바꾸도록: `UiKit.Image/Text`가 만들 때 `TransparentUi.Track(g)`(B와 한 줄 [cross]) 하거나, 간격을 1초 → 5초 + "지난번 이후 `UiKit`이 새 Graphic을 만들었을 때만"(카운터 비교).
  - `UiRoot.cs:294` `new Vector3[4]`(`CueAnchor`), `PanelView.cs:147-161` `BadgeStates`가 0.2초마다 `new[] {…}` → 정적 버퍼.
- **고칠 명세**: 위 화살표대로. 우선순위는 재사용(PLAT-08-4) > `TransparentUi` > 문자열.
- **테스트**: `/tmp/anp/uibench`의 [A] 표(컴포넌트별 B/프레임)를 전후 비교. 목표: `BattleView` 1.7KB → 0.3KB 이하.

### PLAT-10 소리 표본 배열이 힙 최고치를 밀어 올림
- **심각도**: 낮음 · **확인됨(코드), 실기 영향 추정(근거 중)**
- **파일:줄**: `Game/Music.cs:367`·`:407`(곡 하나에 `float[]` 2개, 90BPM 기준 각 47만 표본 = 1.9MB), `:626`·`:688`(환경음 하나에 1.5MB + 1.4MB), `Game/Sfx.cs:387`(`Raw` — 효과음 표본을 계속 들고 있음, 합계 약 2MB로 고정).
- **원인**: 바이옴·시간대(새벽/낮/노을/밤)가 바뀔 때마다 3~7MB짜리 배열을 새로 만들고 버림. Boehm GC는 힙을 OS에 돌려주지 않아 `[perf]`의 힙 수치가 계단처럼 오른 채 남음(누수는 아님, 곡은 4개·환경음은 2개로 잘림 — `Music.cs:273-283`, `:567-569`).
- **고칠 명세**(D 소유 → `notes/audio.md` 요청): 길이가 같은 표본 배열을 재사용(곡 길이별 `float[]` 풀 2개), 또는 `AudioClip.Create(..., stream: true, pcmreadercallback)`로 관리 배열 없이. 급하지 않음.

### PLAT-11 그림 캐시는 끝없이 늘지 않음 — 단, 식구 외형은 확인 필요
- **확인됨(측정)**: 60분 동안 `SpriteFactory.Cache` 255 → 267, `WorldArt.Cache` 74 → 87, 9-슬라이스 4로 고정. `@lap` 색 변형은 바퀴 수(최대 5)로 묶임.
- **남은 의문(추정, 근거 하)**: `SpriteFactory.Get(key, Member)`(`SpriteFactory.cs:31-42`)는 식구 외형(`MemberLook.Suffix`)마다 영웅 프레임을 새 텍스처로 만들고 지우지 않음. 게시판이 새 얼굴로 갈릴 때마다 조합이 늘 수 있음 — 조합 수 상한은 아래 "추가 확인"에.

---

## 3. P5 — 항상 위가 들쭉날쭉

### PLAT-12 "전체화면 앱에 양보"가 느슨하고, 양보해도 뒤로 안 가고, 늦게 돌아옴
- **심각도**: 중상 · **추정(근거 중상 — 로그: 30분에 양보 8회·495초, 항상 위 재적용 0회)**
- **파일:줄**: `Game/WindowTools.cs:597-621`(`OtherAppFullscreen`), `:210-214`(`SetAlwaysOnTop`), `:862-875`(`EnsureTopmost`), `Game/GameRunner.cs:692`(`Debounced(3f)`), `:715-738`(`ApplyFramePolicy`).
- **원인 셋**
  1. **판정이 느슨함**: 셸 상태가 BUSY이고 전경 창이 모니터를 "덮으면"(`:618`, `<=`/`>=`) 양보. 12-25에 제목 표시줄 있는 창은 뺐지만, 제목 표시줄 없이 모니터를 덮는 **앱 아닌 창**(Windows 11 Alt+Tab·작업 보기 `XamlExplorerHostIslandWindow`, Windows 10 `MultitaskingViewFrame`, 시작·검색·알림 `Windows.UI.Core.CoreWindow`, 캡처 도구 오버레이, 테두리 없는 최대화 앱)은 여전히 걸림.
  2. **양보 방식이 실제로 안 물러남**: `SetWindowPos(HWND_NOTOPMOST)`는 "항상 위" 표시만 떼고 창을 **보통 창들의 맨 위**에 둠(문서: "Places the window above all non-topmost windows"). 그래서 양보 직후엔 전체화면 앱 위에 그대로 있고, 사용자가 그 앱을 다시 누르는 순간에야 뒤로 감 → "가릴 때도 있고 아닐 때도 있음".
  3. **돌아올 때도 3초 지연**(`Debounced` 양방향 같은 값) + 판정 1초 주기 → 전체화면을 끄고 최대 4초 동안 띠가 다른 창 밑.
  - 곁가지: `SetAlwaysOnTop`의 `SWP_SHOWWINDOW`(`:212`)는 필요 없음(숨긴 적이 없음).
- **고칠 명세**
  1. `OtherAppFullscreen`: (a) `QUNS_RUNNING_D3D_FULL_SCREEN`이면 그대로 양보. (b) 그 밖에는 전경 창 사각형이 모니터 사각형과 **같을 때만**(네 변 각각 ±1px; 최대화 창은 -8px씩 삐져나와 "같음"이 아님) 그리고 `WS_CAPTION`·`WS_THICKFRAME` 둘 다 없을 때만. (c) 클래스 제외 목록에 `Windows.UI.Core.CoreWindow`, `XamlExplorerHostIslandWindow`, `MultitaskingViewFrame`, `ForegroundStaging`, `TaskSwitcherWnd`, `ApplicationManager_DesktopShellWindow` 추가(`IsShellWindow`, `:627-633`). 순수 판단은 `WindowPlacement.IsFullscreenApp(state, fgRect, monitorRect, style, className)`로 빼서 테스트.
  2. 양보할 때: `SetWindowPos(h, HWND_NOTOPMOST, …)` 다음에 `SetWindowPos(h, fg, 0,0,0,0, SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE)`(전경 창 바로 뒤에 끼움) → 그 즉시 확실히 뒤로. 끝나면 `HWND_TOPMOST`.
  3. `Debounced`에 켜질 때·꺼질 때 유지 시간을 따로: 양보 시작 3초, 양보 끝 0.5초(`new Debounced(holdOn: 3f, holdOff: 0.5f)`; `WindowGuards.cs:8-27`).
  4. 양보가 시작·끝날 때 로그에 전경 창의 클래스 + 사각형 + 스타일(16진수) + 셸 상태 숫자를 남김(지금은 클래스만) → 다음 로그 한 번으로 오판 여부 확정.
  5. `SWP_SHOWWINDOW` 제거.
- **테스트**: `IsFullscreenApp` 8케이스 — F11 브라우저(양보), 자동 숨김 위 최대화 창(아님), Alt+Tab 창(아님), 바탕화면(아님), D3D 전체화면(양보), 다른 모니터의 전체화면(아님), 테두리 없는 게임(양보), 시작 메뉴(아님). `Debounced` 비대칭 3케이스.
- **실기 확인 한 줄**: 체크리스트 11.5 + 유튜브 F11을 켰다 끈 직후 1초 안에 띠가 다시 위로 오는지.

---

## 4. P6 — 비활성 fps

### PLAT-13 fps 숫자보다 프레임당 CPU가 문제
- **심각도**: 중 · **추정(근거 중 — 실기 로그 역산)**
- **근거**: 12-23 로그 `cpu 7.6% / 8.2% / 4.8%(한 코어)`에 `9.9 / 10.2 / 5.1fps` → **프레임당 CPU 약 8ms**. 띠 하나 그리는 값으로는 큼. 비활성 20fps면 한 코어 16%, 30fps면 24%.
- **파일:줄**: `Game/WindowPlacement.cs:139-144`(`FrameRate`), `Game/GameRunner.cs:702-738`.
- **CPU가 갈 만한 곳(추정)**: ① PLAT-04의 매 프레임 `ReadPixels`(GPU 대기가 CPU 시간으로 잡힘) ② 두 캔버스 모두 `pixelPerfect = true`(`UiRoot.cs:173`, `:186`)인데 캐릭터·숫자·투사체가 매 프레임 움직임 → 캔버스 전체를 매 프레임 다시 묶음 ③ PLAT-09의 생성·파괴 ④ 1920×1040 투명 창 전체를 매 프레임 합성.
- **체감 하락의 다른 원인**: 양보 오판 동안 2fps(PLAT-12). 세 번째 10분의 5.1fps가 이것.
- **고칠 명세**
  1. 먼저 PLAT-04·PLAT-12(오판 2fps 제거).
  2. `[perf]`에 스크립트 몫을 남김: `GameRunner.Update`·`UiRoot.Update`·`BattleView.Update`·`PixelHit.Sample`의 10분 평균 ms/프레임(각자 `Stopwatch`) → CPU가 스크립트인지 그리기인지 다음 로그로 가름.
  3. 그리기 쪽이면(B1과 나눔): 움직이는 것(`_actors`, `_fx`)과 안 움직이는 것(땅 타일·배경·독)을 **하위 Canvas로 분리**, 움직이는 캔버스만 `pixelPerfect` 끔(위치는 이미 정수 배율로 맞춤).
  4. 그 뒤에 비활성 30fps 검토(`UnfocusedFps`).
- **실기 확인 한 줄**: 체크리스트 9.1·11.4 — 비활성 상태 작업 관리자 CPU %와 `[perf]`의 fps·cpu.

---

## 5. 세이브 견고성

### PLAT-14 백업 회전이 실패하면 저장 자체가 막힘 — 확인됨(벤치)
- **심각도**: 높음(조용히 진행을 잃음) · **확인됨(코드 + 벤치: 5번 중 5번 저장 실패, §9.1)**
- **파일:줄**: `Game/SaveFiles.cs:95-119` — `:108 if (RotationDue()) Rotate();`가 `File.Delete(MainPath)`·`File.Move` **앞**에 있고 같은 `try` 안.
- **원인**: `Rotate`(`:130-144`)의 `File.Delete(to)`/`File.Move(from, to)`/`File.Copy(MainPath, b1, true)`가 하나라도 던지면(백업 파일이 읽기 전용, 다른 프로그램·백신·동기화 도구가 잡고 있음) `Write`가 `false`로 끝나고 새 세이브가 안 들어감. 다음 저장에서도 회전이 여전히 "할 때"라 **백업이 잡혀 있는 내내 저장이 계속 실패**. 경고는 Player.log에만.
- **고칠 명세**: `Rotate()` 호출을 자체 `try/catch`로 감싸 실패해도 교체는 진행(`Warn("save: backup rotation failed: …")`). `Rotate` 안에서도 단계별로 계속 진행(bak2→bak3 실패해도 main→bak1 시도).
- **테스트**: `save.bak2.json`을 폴더로 만들어 둔 뒤 `Write` → `true`, `save.json` 내용이 새것.
- **실기 확인 한 줄**: `save.bak1.json`을 메모장으로 연 채 30초 → 닫고 `save.json` 수정 시각이 계속 갱신됐는지.

### PLAT-15 저장 실패가 사용자에게 안 보임(디스크 가득·권한)
- **심각도**: 중상 · **확인됨(코드)**
- **파일:줄**: `Game/SaveSystem.cs:34-46`(예외 → `Debug.LogWarning`), `Game/SaveFiles.cs:112-118`.
- **원인**: 디스크가 가득 차면 `fs.Write`/`Flush`가 던지고 20초마다 경고만 남음. 화면에는 아무 표시 없이 몇 시간이든 진행이 디스크에 안 내려감. (기존 `save.json`은 지우기 전에 실패하므로 안전.)
- **고칠 명세**: `SaveSystem.Save`가 성공 여부를 돌려주고, `GameRunner`가 연속 실패를 셈: 3번 연속(1분) 실패하면 알림 한 번(`Loc.Platform.cs`: `save_failing` "저장이 안 되고 있어요 — 디스크 공간을 확인해 주세요" / "Saving is failing — check free disk space"), 설정 탭 버전 줄 옆에 마지막 저장 시각. 성공하면 카운터 0.
- **테스트**: 쓰기 불가 폴더를 준 `SaveFiles`로 `Write` 3번 → 카운터 3, 알림 조건 참.

### PLAT-16 시계가 과거로 가면 백업 회전이 멈춤
- **심각도**: 중하 · **확인됨(코드)**
- **파일:줄**: `Game/SaveFiles.cs:122-127` — `UtcNow() - File.GetLastWriteTimeUtc(b1) >= BackupEvery`.
- **원인**: 시계가 한 달 뒤로 갔다 돌아오면(또는 미래 시각이 찍힌 백업) 차이가 음수 → 시계가 그 시각을 지날 때까지 회전 없음.
- **고칠 명세**: `var age = UtcNow() - mtime; return age >= BackupEvery || age < TimeSpan.Zero;`
- **테스트**: `UtcNow`를 30일 전으로 → `RotationDue()` 참.

### PLAT-17 시계 조작과 오프라인 보상
- **심각도**: 낮음(혼자 하는 게임) · **확인됨(코드)**
- **파일:줄**: `Game/GameRunner.cs:507-513`(`away < 60`이면 건너뜀 → 음수 시간은 안전), `Game/SaveSystem.cs:39`, `Core/Game.Simulation.cs:27-35`(상한).
- **사실**: 음수 시간은 무시됨(진행을 잃지 않음). 앞으로 돌리면 상한(4시간 + 곳간 레벨, 벤치 상태 15시간)만큼 받고, 되돌린 뒤 다시 저장하면 `LastSaveUnix`가 과거로 덮여 **반복 가능**. 실행 중에는 `Time.unscaledDeltaTime`을 쓰므로 시계 변경 영향 없음.
- **고칠 명세(선택 — 사용자 결정)**: 막으려면 `GameState`에 `MaxSeenUnix`를 두고 오프라인 계산을 `now - max(LastSaveUnix, MaxSeenUnix)`로. 부작용: 시계가 잠깐 잘못 미래였던 사람은 그 시각까지 오프라인 보상이 없음. 권장: 그대로 둠.

### PLAT-18 그 밖의 세이브 관찰
- 쓰는 도중 강제 종료: 임시 파일에 다 쓰고 `Flush(true)` 뒤 교체, 교체 중 꺼지면 `save.json.tmp`를 읽음(`SaveFiles.cs:76-86`) → **설계상 안전(확인됨)**. 다만 `File.Delete` + `File.Move` 두 단계 대신 `File.Replace(tmp, main, null)` 한 번이면 "save.json이 없는 순간"이 사라짐(Windows `ReplaceFile`) — 낮음.
- 잘린 JSON을 `SaveCodec.Deserialize`가 어떻게 받는지(널/예외/반쯤 채운 상태)와 버전 올림 처리는 아래 "추가 확인"에.
- 데이터 초기화(`GameRunner.cs:644-653`)는 백업까지 즉시 전부 지움 → 실수로 눌렀을 때 되돌릴 길 없음. `save.before-reset.json` 하나를 남기는 것을 제안(낮음).

---

## 6. 창 코드의 그 밖의 버그·위험

### PLAT-19 클릭 통과 판정이 한 번 예외를 내면 영영 꺼짐 → 바탕화면이 막힐 수 있음
- **심각도**: 중(잠재) · **확인됨(코드), 발생 여부는 미확인(12-23 로그에 해당 경고 없음)**
- **파일:줄**: `Game/WindowTools.cs:565-586` — `:585 catch { … _transparent = false; }`.
- **원인**: `isInteractive`(게임 쪽 판정: `GameRunner.cs:91-98`)가 한 번이라도 예외를 던지면 `_transparent = false`로 굳고 이후 `TickClickThrough`가 첫 줄에서 돌아감. 그 순간의 `WS_EX_TRANSPARENT` 상태가 고정됨: 통과 상태였으면 게임을 다시는 못 누르고, 아니었으면 **작업 영역 전체를 덮은 창이 모든 클릭을 받음**(바탕화면·다른 앱 클릭 불가, Alt+F4뿐).
- **고칠 명세**: 판정 호출만 따로 `try`로 감싸 실패하면 **통과 쪽**으로(바탕화면을 막지 않는 쪽이 안전) 처리하고 경고는 60초에 한 번. `_transparent = false`로 굳히는 것은 Win32 호출 실패 때만, 그때도 `WS_EX_TRANSPARENT`를 켠 뒤에.
- **테스트**: 비-Windows 스텁이라 가짜 런타임으론 못 봄 → 판단부를 순수 함수(`ClickThroughDecision(inside, hitResultOrError)`)로.

### PLAT-20 자동 UI 배율이 Windows 배율(125/150%)을 안 봄
- **심각도**: 중 · **확인됨(코드)**
- **파일:줄**: `Game/UiRoot.cs:22-30` — 모니터 세로가 2000 이상일 때만 2배.
- **원인**: 2560×1440·150%나 2560×1600 노트북은 세로 < 2000이라 1배 → 글자·띠가 다른 앱보다 작게 보임. 창 좌표는 전부 실제 픽셀이라 배치는 맞지만 크기가 Windows 설정과 어긋남.
- **고칠 명세**(B 소유 → `notes/ui.md` 요청): 자동 = `Screen.dpi > 0 ? Mathf.Clamp(Mathf.RoundToInt(Screen.dpi / 96f), 1, 3) : (세로 >= 2000 ? 2 : 1)`. 144dpi(150%) → 2배, 120dpi(125%) → 1배.
- **실기 확인 한 줄**: 디스플레이 배율 150%에서 처음 실행했을 때 띠 높이가 화면의 1/4쯤인지.

### PLAT-21 창 끌기 중 매 프레임 탐색기 호출
- **심각도**: 중하 · **확인됨(코드)** — `Game/WindowTools.cs:417-436`(`Drag` → `:429 TryDockArea`). 불투명 창을 끄는 동안 프레임마다 `SHAppBarMessage`. PLAT-01의 1·2번으로 같이 해결.

### PLAT-22 그 밖의 관찰(낮음)
- `KeepDocked`(`:448-468`)는 최소화 중 `TryGetWindowRect`가 false라 건너뜀 → 복원 뒤 최대 2초 후에야 해상도·작업표시줄 변화가 반영됨. 복원 직후 한 번 바로 부르면 P2(복원 딜레이) 체감에도 도움(E 담당 작업과 겹침).
- 절전 복귀·도킹 스테이션: 몇 초 사이 작업 영역이 여러 번 바뀌면 자동 재적용 4회/20초 제한에 걸려 60초 뒤에야 맞춰짐(`GameRunner.cs:694`, `:718`). 마지막 요청은 기억했다 하므로 결과는 맞음. 60초 → 10초 권장.
- `ApplySize`의 `sh - 80` 대체값(`WindowTools.cs:48`, `:58`, `:70`)은 주 모니터 해상도 기준 — 창 핸들을 아직 못 찾은 첫 프레임에만 쓰임.

---

## 7. E 코드 담당에게 — 지금 바로 고칠 것 상위 8개

1. **PLAT-08** `UiKit.Icon` 자기 청소(256개마다 죽은 키 삭제) + 일회용 그림은 등록 안 함 — 10줄, P8의 확인된 원인. (`UiKit.cs`는 B 소유 → [cross:B])
2. **PLAT-01** `TryDockArea`: `work == full`일 때만 자동 숨김을 묻고, 묻는 일은 작업 스레드 + 10초 캐시. `SHQueryUserNotificationState`도 같은 캐시로.
3. **PLAT-02** 워치독 스레드 + 발자국(`Phase`) + `hitch.log` — 다음 멈춤에서 원인이 한 줄로 드러남.
4. **PLAT-14** `Rotate()` 실패가 저장을 막지 않게 `try/catch` 분리 — 3줄.
5. **PLAT-07** `DisableProcessWindowsGhosting()` 한 번 호출 — 멈춰도 바탕화면이 안 막힘.
6. **PLAT-04** `PixelHit`: 띠·메뉴 밖에서는 읽지 않고 통과, 읽기 시간 계측.
7. **PLAT-12** 양보 판정 조이기(사각형 "같음" + 클래스 제외) + 전경 창 뒤로 끼우기 + 돌아올 때 0.5초 + 로그 상세.
8. **PLAT-03** 저장 파일 쓰기를 작업 스레드로, 포커스 저장 5초 간격, 느린 저장 경고. (곁들여 PLAT-16 한 줄, PLAT-19 판정 예외 처리)

곁들일 한두 줄짜리: **PLAT-24** `forceSingleInstance = true`·`allowFullscreenSwitch = false`(BuildScript), **PLAT-16** 회전 판단의 음수 시간, **PLAT-19** 클릭 판정 예외 때 통과 쪽으로.
CI(E 소유 `.github/**`): **PLAT-25** 라이선스 없으면 Unity 빌드 잡을 '건너뜀'으로, **PLAT-26** 미리보기 시드 2개 고정 + 다시 돌리면 다른 시드, **PLAT-27** 잡마다 `timeout-minutes`.

## 8. 사용자에게 물을 것

1. **멈춘 순간**: 작업표시줄·시작 버튼·다른 창도 같이 굳었나, 게임 띠만 굳었나? (탐색기가 같이 굳었으면 PLAT-01)
2. 풀린 직후 **"자리를 비운 동안" 팝업**이 떴나? (떴으면 60초 이상, 안 떴으면 60초 미만)
3. 그 직전에 한 일: 다른 창 클릭·Alt+Tab(저장이 돎), 블루투스 이어폰·모니터 연결/해제, 노트북 덮개·절전, 큰 파일 복사·업데이트·백신 검사?
4. 멈춘 날의 `Player.log` 전체(12-25 빌드부터는 `[hitch]` 줄). 워치독이 들어가면 `hitch.log`.
5. **항상 위**: 띠가 가려졌을 때 앞에 있던 앱(브라우저 전체화면? 게임? 영상?), 작업표시줄 자동 숨김을 쓰는지, 모니터 수·배율(%).
6. 저장 위치(C:)가 SSD인지 HDD인지, OneDrive·백신이 `AppData\LocalLow`를 건드리는지.
7. (결정) 시계 조작으로 오프라인 보상 반복 받기를 막을지 — 권장: 그대로 둠(PLAT-17).

---

## 9. 추가 확인 (보고서 작성 뒤 이어서 덧붙임, 15:50~16:10)

### 9.1 세이브 벤치 결과 (`dotnet /tmp/anp/corebench/bin/Release/net8.0/CoreBench.dll save`)
- **PLAT-14 확인됨(벤치)**: `save.bak2.json`을 못 쓰게 만들고 11분 간격으로 5번 저장 → **5번 모두 실패**, `save.json`은 옛 내용 그대로. 고친 뒤 같은 케이스가 통과해야 함(기대: 실패 0, 최신 내용).
- **PLAT-16 확인됨(벤치)**: 시계를 30일 뒤로 → `RotationDue()` 거짓, 11분 뒤에도 거짓.
- 잘린 세이브(0/10/50/90/99%): `SaveCodec.Deserialize`가 전부 예외(`FormatException`/`IndexOutOfRangeException`) → `SaveFiles.Load`가 잡고 다음 후보(임시 파일 → 백업)로 넘어감. **반쯤 채운 상태로 불러오는 일은 없음(안전)**. `"main 없음 + 잘린 tmp" → bak1`, `"잘린 tmp + 멀쩡한 main" → main` 둘 다 통과.
- 음수·무한대 값(`{"Stage":-5,"Gold":-1e300}`, `1e999`)은 `Sanitize`가 기본값으로 되돌림.
- 시계를 1년 앞으로: 오프라인 시뮬은 상한에서 잘림(새 게임 상태 4시간, 86ms).

### PLAT-23 `{}`만 든 파일·더 새 버전의 세이브를 조용히 받아들임
- **심각도**: 중하 · **확인됨(벤치)**
- **파일:줄**: `Core/SaveCodec.cs:65-66`(`savedVersion` → `Math.Max`), `Game/SaveSystem.cs:25-32`.
- **사실**: `{}` 또는 `{"Stage":"x"}`는 예외 없이 **새 게임 상태**로 읽힘(지역 1, 골드 0) → 그런 `save.json`이 있으면 백업을 안 보고 새 게임으로 시작, 20초 뒤 그 상태가 저장되고 10분 뒤부터 백업도 밀려남. `{"v":9999}`(더 새 빌드의 세이브)도 그대로 읽고, 모르는 칸은 버린 채 다시 저장함(옛 exe를 잘못 실행하면 새 버전의 내용이 사라짐).
- **고칠 명세**: (a) `Deserialize`에서 필수 키(`v` 또는 `Stage`·`HeroLevels` 등 2개 이상)가 없으면 `null`(= "세이브 아님" → 백업으로). (b) `savedVersion > GameState.CurrentVersion`이면 `SaveSystem.Load`가 원본을 `save.v<N>.json`으로 한 번 복사해 두고 경고 팝업("더 새 버전에서 만든 세이브"). 
- **테스트**: sim 단위 테스트 2개(`{}` → null, 필수 키만 있는 최소 세이브 → 상태).

### PLAT-24 게임을 두 개 띄울 수 있음(같은 세이브를 번갈아 덮음)
- **심각도**: 중 · **확인됨(설정값)**
- **파일:줄**: `RatRpg/ProjectSettings/ProjectSettings.asset:101`(`forceSingleInstance: 0`), `Assets/Editor/BuildScript.cs:104-119`(설정 안 함).
- **원인**: "Windows 시작 시 실행"으로 켜진 뒤 바로가기를 또 누르면 두 개가 뜸. 둘 다 20초마다 같은 `save.json`·`save.json.tmp`를 씀 → 진행이 번갈아 덮이고, 임시 파일 충돌로 `save failed`가 섞임. 화면 전체 크기 투명 창도 두 장.
- **고칠 명세**: `BuildScript.ApplyPlayerSettings`에 `PlayerSettings.forceSingleInstance = true;` + ProjectSettings 값 1(스텁 `tools/unitycheck/UnityStubs.cs`에 속성 한 줄). 같은 자리에서 `PlayerSettings.allowFullscreenSwitch = false`(`:118`은 지금 `true` — 투명 띠에서 Alt+Enter를 누르면 전체화면으로 바뀜).
- **실기 확인 한 줄**: exe를 두 번 실행 → 두 번째는 뜨지 않고 첫 창이 앞으로.

### 9.2 P8 덧붙임
- `UiRoot` 프레임당 64B = `UiRoot.HitMask.cs:31`의 `_battle.ForEachSolid(AddMaskRect)`(메서드 그룹이 매 프레임 대리자 객체를 새로 만듦) → 필드에 한 번 만들어 둠(`_addMaskRect = AddMaskRect`).
- PLAT-11 식구 외형: 조합은 털×머리×눈으로 유한(`Core/MemberLook.cs:14-50`)이라 끝없이 늘지는 않음. 다만 본 외형마다 그 직업의 모든 프레임이 텍스처로 남으므로(48×48 RGBA ≈ 9KB씩) 긴 플레이에서 네이티브 메모리가 수십 MB까지 갈 수 있음 — 관리 힙(`[perf]`)에는 안 보임. 낮음, 필요해지면 최근 사용 N개만 유지.

### 9.3 CI·도구 감사 (머지된 `ci.yml` 99dc536 기준, 실행 기록은 `gh api`로 확인)

#### PLAT-25 "Unity Windows build"가 아무것도 안 만들고 초록 — 확인됨
- **심각도**: 중상(실패를 가림) · **확인됨(API)**: 실행 829(main 푸시)에서 이 잡이 06:48:39 → 06:48:43, **4초, 건너뛴 단계 6개, 결론 success**. 라이선스 시크릿이 없어 `Skip notice` 한 단계만 돌고 끝남(`ci.yml:166`, `:171-175`). exe는 만들어진 적이 없음 — "1분 만에 끝난다"의 이유.
- **고칠 명세**: 시크릿 유무를 앞 잡의 출력으로 빼서 잡 자체를 건너뜀(회색 "skipped")으로 보이게. `changes` 잡에 단계 추가: `echo "license=${{ secrets.UNITY_LICENSE != '' || secrets.UNITY_SERIAL != '' }}" >> "$GITHUB_OUTPUT"`(출력 `license`), `unity` 잡은 `needs: [changes, logic]` + `if: needs.changes.outputs.license == 'true' && (…기존 조건…)`. 잡 안의 `if: env.HAS_UNITY_LICENSE == 'true'` 6개는 삭제. 안내 문구는 `changes` 잡 요약으로 옮김.

#### PLAT-26 main이 미리보기 시드 추첨으로 빨강, 다시 돌려도 같은 시드
- **심각도**: 중상 · **확인됨(API·로그)**: main 푸시 실행 829(99dc536)·825(92a55fb) 둘 다 failure. 829는 시드 24586에서 `Unhandled exception: roster: hire did not add a member`(시드 8748·16667은 통과). 재현: `PREVIEW_SEED=24586 dotnet run --project tools/uipreview -c Release --no-build -- /tmp/pv` → B3(식구) 시나리오 담당에게.
- **구멍**: 시드 = `n × 7919 + GITHUB_RUN_NUMBER`(`ci.yml:106-108`). "Re-run"은 실행 번호가 그대로라 **같은 시드로 또 실패**하고, 새 푸시는 다른 시드라 관계없는 PR이 걸림. "CI 초록이면 머지" 규칙이 시드 운에 달림.
- **고칠 명세**: 시드 3개 중 2개는 고정(예: 8041, 24576 — 과거에 걸렸던 것), 1개만 `run_number + run_attempt × 1000003`으로 바꿈(`GITHUB_RUN_ATTEMPT` 포함 → 다시 돌리면 다른 시드). 바뀌는 시드의 실패는 잡을 실패시키지 않고(`continue-on-error` 단계로 분리) 요약에 재현 줄만 남김 — 또는 main 푸시에서만 실패로 처리.

#### PLAT-27 잡에 시간 제한이 없음
- **심각도**: 중 · **확인됨(파일)**: 어느 잡에도 `timeout-minutes` 없음 → 미리보기·시뮬이 멈추면 기본 6시간. NOTES에 "stdin 대기로 멈춘 적 있음" 기록이 있음.
- **고칠 명세**: `changes` 5, `logic` 15, `ui-preview` 30, `unity-api-check` 20, `unity` 60, `itch` 15.

#### PLAT-28 그 밖의 CI 관찰
- 종료 코드: `logic`의 단계는 전부 파이프 없는 단일 명령이라 실패가 그대로 전달됨. `ui_preview.sh`는 `set -uo pipefail` + `| tee`라 `dotnet`/`render.py` 실패를 잡음(`:28`, `:39`). 미리보기 프로그램은 예외·로그 오류가 하나라도 있으면 1 반환(`tools/uipreview/Program.cs:387`). **실패해도 초록이 되는 파이프는 못 찾음.**
- 충돌 난 PR은 머지 커밋이 없어 `pull_request` 실행 자체가 안 생김(#184로 브랜치 푸시 실행을 없앴으므로 CI 표시가 아예 없음) → "검사 없음"을 초록으로 오해하지 말 것. 조율 채팅의 머지 절차에 "실행이 있었는지 확인" 한 줄.
- `changes`가 문서만 바뀐 것으로 보면 전 잡이 건너뛰어지고 실행 결론은 success. `needs_checks.sh`는 `RatRpg/*`·`docs/preview/*`·`docs/audio/*`·그 밖의 모든 비문서 경로를 "코드"로 봄 — 빠지는 경로 못 찾음.
- `unity-api-check`는 실제 DLL로 `UNITY_STANDALONE_WIN`(에디터 아님) 가지만 컴파일, 미리보기는 그 반대 가지를 컴파일 → 두 가지 모두 어딘가에서 컴파일은 됨. **어디서도 안 보는 것**: P/Invoke 서명·구조체 크기(읽어서 확인: `APPBARDATA` 48바이트, `FLASHWINFO` 32, `OSVERSIONINFOW` 276, x64 기준 맞음), 셰이더 컴파일(`UiPremulAlpha`), Win32 동작 전부, 빌드 결과물.
- 스텁(`tools/unitycheck`)은 실제 DLL 검사가 있는 한 "빠른 오타 검사" 역할뿐 — 스텁이 실제 API보다 느슨해도 `unity-api-check`가 잡음. 반대로 스텁에만 있고 실제엔 없는 API는 스텁 잡이 통과해도 실제 잡에서 실패하므로 구멍 아님.
- `sim` 단위 테스트의 무작위 시드 재현 정보는 확인 못 함(시간 부족) — `FuzzTests.cs`가 고정 시드인지, 실패 때 시드를 찍는지 E가 확인할 것.

---

## 10. 확인하지 못한 것 (숨기지 않음)
- Win32·GPU·오디오 관련 항목은 전부 실기 미확인. 특히 PLAT-01은 "탐색기를 일시 중단하면 2초 안에 굳는다"는 재현으로 맞는지 틀린지 바로 가릴 수 있음(§8과 함께 사용자에게).
- `SHQueryUserNotificationState`가 내부에서 탐색기를 기다리는지는 문서·소스로 확인 못 함(그래서 PLAT-01-4는 "셸 호출은 전부 주 스레드 밖으로"라는 일반 원칙으로 적음).
- PLAT-08의 "항목당 0.55~0.85KB"는 실기 로그와 가짜 런타임 개수를 나눈 역산. 실제 Unity에서 부서진 Image 껍데기 크기를 잰 것은 아님. 가짜 런타임의 힙 MB(25.8 → 97.8)는 가짜 `AudioClip`이 표본을 전부 들고 있어 실기와 무관 — 개수만 근거로 씀.
- P6의 "프레임당 8ms"는 12-23 로그의 CPU %와 fps를 나눈 값 하나뿐. 어디에 쓰이는지는 PLAT-13-2의 계측이 들어가야 알 수 있음.
- P1(창 이동)·P2(복원 딜레이)는 E 담당이 고치는 중이라 보지 않음. `sim` 테스트 시드, `check_project.py`·`check_events.py` 내용, `itch_push.sh`는 읽지 않음.
