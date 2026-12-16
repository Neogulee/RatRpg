# 병렬 개발: 작업 흐름(스트림) 5개

채팅(세션) 하나가 스트림 하나를 맡는다. 시작할 때는 루트 `CLAUDE.md` → `NOTES.md` 맨 위 → 자기 스트림 파일 순서로 읽는다.
각 스트림은 질문 없이 자기 백로그를 위에서부터 반복하고, 기록은 **자기 파일에만** 남긴다.

## 재검토 2 (2026-12-17)

1차 목표(테두리 없음·도킹·투명·클릭 통과·미니 모드·곁눈질 신호·전체화면 양보·자동 실행)는 **코드상 전부 완료**(테스트 76, 게이트 26/26, 미리보기 72장 0건, CI 초록). 남은 것:

1. **실기 확인이 모든 스트림의 병목** — Win32 창 기능은 가짜 Unity로 검증 불가. `notes/real-unity-checklist.md` 1회 실행(약 40분)이 지금 가장 값진 일. 사용자 몫.
2. **폼팩터 2단계: 낮은 띠** — 투명 모드 미리보기(30a)를 보면 창 높이 300px 중 땅·캐릭터는 아래 80px뿐이고, 지역 제목·목표·버튼은 200px 위 허공에 떠 있다. 장르 표준은 120~160px짜리 낮은 띠 + 메뉴는 필요할 때 위로 펼침. → B5/E8/C5.
3. 그 밖의 스트림은 큰 덩어리 없음: A는 지표 감시, D는 보스 레이어 토글 정도.

## 지금 최우선 목표 (2026-12-16 재검토): "진짜" 데스크탑 방치형 폼팩터

재검토 결론: 게임 규칙(자동 전투·자동 훈련·오프라인·자동 이주)과 콘텐츠는 방치형으로 충분히 갖춰졌지만, **창이 일반 프로그램 창**이라 장르 정체성이 약하다.
- 지금: OS 제목 표시줄·테두리가 있는 1280×300 창, 하늘이 꽉 찬 불투명 직사각형, 관리 패널(오른쪽 40%)이 항상 펼쳐짐, "큰 창"은 하늘만 넓어짐.
- 목표: 화면 아래(작업표시줄 바로 위)에 **테두리 없이 붙어 있는 띠**. 평소엔 전장만 보이고(땅·쥐·적), 관리 패널은 필요할 때 펼친다. 선택하면 배경 투명 + 빈 곳 클릭은 뒤 창으로 통과. 일하면서 켜 둬도 거슬리지 않고(CPU·소리·전체화면 앱 배려), 고개 돌릴 일이 생기면 은근히 알려준다.

각 스트림 백로그 맨 위가 이 목표의 작업이다. 의존 순서: **E1(테두리 없음) → B1(미니 모드·창 버튼) → E3·B2·C1(투명 모드)**. 나머지는 병렬.
실제 Unity에서만 확인 가능한 항목은 `notes/real-unity-checklist.md`에 모은다(사용자가 몰아서 실행).

| 스트림 | 파일 | 한 줄 요약 |
|---|---|---|
| A 게임플레이·밸런스 | [gameplay.md](gameplay.md) | Core 규칙, Balance.cs, 시뮬레이터·지표 |
| B 화면·UX | [ui.md](ui.md) | 전투 화면·패널·알림, UI 미리보기 도구 |
| C 콘텐츠·아트·텍스트 | [content.md](content.md) | 대사, 업적·모자·적 정의, 픽셀아트 |
| D 오디오 | [audio.md](audio.md) | 효과음·음악 생성 |
| E 플랫폼·빌드·CI | [platform.md](platform.md) | 창·세이브·에디터 스크립트·CI·배포 |

## 파일 소유 (충돌 방지 규칙)

- **자기 소유 파일만 자유롭게 수정.** 남의 파일이 꼭 필요하면 아주 작게(몇 줄) 고치고 커밋 메시지에 `[cross:B]`처럼 표시. 큰 변경은 상대 스트림 파일의 `## 요청` 칸에 적어 넘긴다.
- **문자열**: 기존 키는 `Core/Loc.cs`(공용, 되도록 수정 금지). 새 키는 자기 스트림의 `Core/Loc.<Gameplay|Ui|Content|Platform>.cs`에 `Add(...)`로만. 오디오는 문자열이 거의 없으니 필요하면 Platform 파일.
- **`Balance.cs`는 A만 수정.** 다른 스트림이 수치가 필요하면 A에 요청.
- **`GameEventType` enum(`Core/Game.cs`)은 누구나 맨 끝에 추가만** 가능(rebase 충돌은 줄 단위로 쉽게 풀림).
- **생성물**: `reports/*`는 A만 커밋, `docs/preview/*.png`는 B만 커밋, `docs/audio/*`는 D만 커밋. 다른 스트림은 검사 후 `git checkout reports docs` 로 되돌리고 커밋.
- **NOTES.md**: 맨 위 "다음 세션 바로 시작"만 공용(드물게 수정). 반복 개선 기록은 각 스트림 파일 `## 기록`에.

## 브랜치·머지 절차 (모든 스트림 공통)

스트림마다 자기 브랜치에서 일하고, **백로그 항목 하나가 끝날 때마다** main에 머지한다(마지막에 한꺼번에 머지하지 않는다 — 몇 시간치가 쌓이면 Loc·이벤트 enum·공용 파일에서 충돌이 커지고, 다른 스트림이 필요한 변경을 늦게 받는다).

| 스트림 | 브랜치 |
|---|---|
| A | `stream/gameplay` |
| B | `stream/ui` |
| C | `stream/content` |
| D | `stream/audio` |
| E | `stream/platform` |

1. 시작: `git fetch origin && git checkout -B stream/<이름> origin/stream/<이름> 2>/dev/null || git checkout -b stream/<이름> origin/main` 후 `git rebase origin/main`.
2. 작게 커밋하며 작업. 브랜치에 푸시하면 CI가 브랜치에서도 돈다(`on: push`).
3. 항목 하나가 끝나면: `git fetch origin && git rebase origin/main` → 검사 한 바퀴(`NOTES.md` 맨 위 명령, `set -o pipefail`) → `git push --force-with-lease`.
4. PR 만들고 CI 초록이면 머지: `gh pr create --base main --head stream/<이름> --fill` → `gh pr checks --watch` → `gh pr merge --merge`. (PR이 이미 열려 있으면 푸시만 하면 PR이 갱신된다.)
5. 머지 뒤 다음 항목은 1번부터(main의 다른 스트림 변경을 받아 시작).
- 다른 스트림이 머지한 변경이 지금 필요하면 언제든 `git rebase origin/main`.
- main에 직접 푸시하지 않는다. 충돌 해결 때 남의 코드를 지우지 말고, 내 변경을 그 위에 다시 얹는다.

## 채팅 프롬프트 쓰는 법

### 1) 새 채팅 시작 — 스트림별 그대로 복사

**A 게임플레이·밸런스**
```
GitHub Neogulee/RatRpg 레포에서(작업 폴더에 없으면 클론) "A 게임플레이·밸런스" 스트림을 맡아줘.
CLAUDE.md → NOTES.md 맨 위 → notes/README.md → notes/gameplay.md 순서로 읽고, gameplay.md 백로그를 위에서부터
질문 없이 "개발 → 테스트·balance 게이트 → stream/gameplay 브랜치 커밋 → 항목마다 PR·CI 초록 후 main 머지"로 반복해. 수치는 Balance.cs에서만, 근거는 sim 도구로 남겨.
다른 스트림 파일은 규칙대로만 건드리고, 화면 표시가 필요하면 notes/ui.md 요청 칸에 적어. 기록은 notes/gameplay.md에.
```

**B 화면·UX**
```
GitHub Neogulee/RatRpg 레포에서(작업 폴더에 없으면 클론) "B 화면·UX" 스트림을 맡아줘.
CLAUDE.md → NOTES.md 맨 위 → notes/README.md → notes/ui.md 순서로 읽고, ui.md 백로그(요청 칸 먼저)를 위에서부터
질문 없이 "개발 → 스텁 체크·UI 미리보기(render.py --strict) → stream/ui 브랜치 커밋 → 항목마다 PR·CI 초록 후 main 머지"로 반복해. 새 화면 상태는 미리보기에 샷과 검증을 추가해.
수치·규칙이 필요하면 notes/gameplay.md 요청 칸에 적어. 기록은 notes/ui.md에.
```

**C 콘텐츠·아트·텍스트**
```
GitHub Neogulee/RatRpg 레포에서(작업 폴더에 없으면 클론) "C 콘텐츠·아트·텍스트" 스트림을 맡아줘.
CLAUDE.md → NOTES.md 맨 위 → notes/README.md → notes/content.md 순서로 읽고, content.md 백로그를 위에서부터
질문 없이 "만들기 → art.py 재생성·시트 확인·테스트·UI 미리보기 → stream/content 브랜치 커밋 → 항목마다 PR·CI 초록 후 main 머지"로 반복해. 그림은 직접 그린 오리지널로.
새 문자열은 Core/Loc.Content.cs에만. 화면 배치가 필요하면 notes/ui.md 요청 칸에. 기록은 notes/content.md에.
```

**D 오디오**
```
GitHub Neogulee/RatRpg 레포에서(작업 폴더에 없으면 클론) "D 오디오" 스트림을 맡아줘.
CLAUDE.md → NOTES.md 맨 위 → notes/README.md → notes/audio.md 순서로 읽고, audio.md 백로그를 위에서부터
질문 없이 "만들기 → 스텁 체크·UI 미리보기([audio] 피크/RMS 로그) → docs/audio에 WAV 내보내기 → stream/audio 브랜치 커밋 → 항목마다 PR·CI 초록 후 main 머지"로 반복해.
Sfx.cs·Music.cs 밖은 규칙대로만. 기록은 notes/audio.md에.
```

**E 플랫폼·빌드·CI**
```
GitHub Neogulee/RatRpg 레포에서(작업 폴더에 없으면 클론) "E 플랫폼·빌드·CI" 스트림을 맡아줘.
CLAUDE.md → NOTES.md 맨 위 → notes/README.md → notes/platform.md 순서로 읽고, platform.md 백로그를 위에서부터
질문 없이 "개발 → 스텁 체크 → stream/platform 브랜치 커밋 → 항목마다 PR·CI(unity-api-check 포함) 초록 후 main 머지"로 반복해. Unity 버전은 6000.5.6f1, 입력은 Input System.
라이선스·배포 비밀값이 필요한 일은 준비만 하고 사용자에게 할 일을 정리해. 기록은 notes/platform.md에.
```

### 2) 같은 채팅에서 이어가기
- `계속` — 백로그 다음 항목 진행.
- `계속, 이번엔 [백로그 번호/내용]부터` — 순서를 바꿀 때.
- `[다른 스트림] 요청 칸 확인하고 처리해` — 넘겨받은 일을 먼저.

### 3) 채팅이 길어져 새 채팅으로 넘길 때
기존 채팅에 먼저:
```
여기까지 notes/[파일].md 기록과 백로그를 최신으로 정리해서 브랜치에 푸시하고, 끝난 항목은 PR로 main에 머지해. 다음 채팅이 바로 이어받을 수 있게.
```
그다음 새 채팅에서 1)의 시작 프롬프트를 그대로 쓰면 된다.

### 4) 스트림끼리 일 넘기기 (사용자가 중계할 필요 없음)
받는 쪽 파일의 `## 요청` 칸에 한 줄씩 적고 커밋한다. 형식:
`- [A→B] 무엇을, 왜, 관련 파일/필드 (YYYY-MM-DD)` — 처리한 쪽이 줄 끝에 `→ 완료 (커밋 해시)`를 붙인다.

### 5) 좋은 프롬프트 요령
- 스트림 하나만 지정한다(두 스트림을 한 채팅에 섞으면 파일 소유 규칙이 무너짐).
- 바라는 결과를 구체적으로: "보스전이 더 긴장감 있게" 보다 "보스 스테이지에서만 드럼 레이어 추가".
- 멈출 조건이 있으면 적는다: "백로그 3번까지만", "CI 초록 확인하고 끝내".
- 사람 확인이 필요한 결과(그림·소리·화면)는 "확인용 PNG/WAV를 보내줘"라고 덧붙인다.

## (요약) 공통 시작 프롬프트

```
RatRpg 레포에서 [스트림 이름] 스트림을 맡아줘. CLAUDE.md, NOTES.md 맨 위, notes/README.md, notes/[파일].md 를 읽고
백로그 위에서부터 질문 없이 개발→검사→커밋을 반복해. 다른 스트림 소유 파일은 규칙대로만 건드리고, 기록은 notes/[파일].md 에 남겨.
```
