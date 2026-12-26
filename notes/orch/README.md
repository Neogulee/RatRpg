# 조율 도구와 서브 에이전트 공통 안내 틀

2026-12-25~26 통합 진행에서 조율 채팅이 쓰던 것이다. 새 조율 채팅은 아래 "설치"를 한 번 돌리고, "공통 안내"를 `/home/claude/AGENT_COMMON.md`로 복사해 날짜와 사용자 지시만 고친 뒤 모든 서브 에이전트 프롬프트의 첫 줄에서 읽게 한다.

## 설치 (세션마다 한 번)
```
apt-get update && apt-get install -y dotnet-sdk-8.0          # 약 2분
mkdir -p /home/claude/bin /home/claude/wt /home/claude/out /home/claude/reports
cp notes/orch/bin/* /home/claude/bin/ && chmod +x /home/claude/bin/*
```
- `dbuild <dotnet build 인자>`: 빌드를 한 번에 하나씩. 잠금을 자식에게 넘기지 않고 상주 컴파일 서버를 끈다(서버가 잠금을 물고 남아 다른 빌드가 몇 분씩 밀리던 문제를 고친 판).
- `heavy <명령>`: CPU를 30초 넘게 쓰는 실행을 동시에 2개까지만.
- `gitnet <git 인자>`: 네트워크 git을 한 번에 하나씩, 실패하면 6초 뒤 한 번 더(프록시가 동시 2개를 넘기면 429).
- `seed_sweep.sh <worktree> [결과 파일]`: 미리보기를 시드 16개로 돌려 흔들리는 장면 찾기.

## 공통 안내 (서브 에이전트에게 읽히는 글)

사용자 지시: [날짜·시각과 그 세션의 지시를 그대로 적는다]
질문 없이 끝까지 진행하고, 막히면 가장 합리적인 해석으로 가되 보고에 적는다.

### 환경
- 레포 원본 클론: `/home/claude/ratrpg`(main, **여기서는 아무것도 고치지 말 것**). 작업은 **자기에게 주어진 worktree 폴더**(`/home/claude/wt/<이름>`)에서만. 다른 에이전트의 worktree는 건드리지 않는다.
- dotnet 8 SDK가 있다. Unity는 없다(실기 확인 불가 — 보고에서 숨기지 말 것).
- **2코어·7GB를 에이전트 여럿이 같이 쓴다.**
  - 빌드는 `/home/claude/bin/dbuild -c Release`.
  - `balance` 전체, `endings`·`story`·`sensitivity`, uipreview 실행, `render.py`는 `/home/claude/bin/heavy <명령>`으로 감싼다.
  - 미리보기 전체 렌더(약 5분)는 PR 올리기 직전 1회만. 평소에는 필요한 `*.json`만 다른 폴더에 복사해 그 폴더만 렌더.
  - 백그라운드 명령엔 `< /dev/null`. `set -o pipefail` 먼저.
  - 참고 시간(12-25 아침, 에이전트 하나일 때 잰 값): sim 빌드 4초, 단위 테스트 9초(당시 136개, 지금은 313개), `balance` 전체 43초.
- 네트워크 git은 `/home/claude/bin/gitnet`으로만. worktree들은 `.git` 하나를 같이 쓴다: `git gc`·`git worktree prune`·`git stash` 금지, 브랜치는 자기 것만.
- 다시 푸시할 때는 `--force-with-lease=<브랜치>:<원격의 지금 커밋>`(그냥 `--force-with-lease`는 다른 에이전트의 fetch 때문에 거절되곤 한다).
- PR 만들기(`gh pr create`는 안 된다):
  `gh api repos/Neogulee/RatRpg/pulls -f title='…' -f head='<브랜치>' -f base=main -F body=@/tmp/<본문>.md --jq '.number,.html_url'`
  **머지는 조율 채팅이 한다.** CI는 16~25분 걸리니 기다리지 말고 PR 번호만 보고한다. `notes/**`와 `*.md`만 바꾼 PR은 검사를 건너뛰어 1분 안에 끝난다.
- **사용량 한도로 갑자기 끊길 수 있다**(12-25에 두 번, 12-26에 한 번). 그래서:
  - 검사를 통과한 덩어리마다 바로 커밋·푸시한다. 끝에 몰아서 하지 않는다.
  - 분석 일은 보고서 파일부터 만들고 찾는 대로 채운다.
  - 끊겼다 재개되면 `git status`·`git log`부터 보고 이어 간다.

### 규칙 (레포 `CLAUDE.md`, `notes/README.md` 그대로)
- 읽는 순서: `CLAUDE.md` → `NOTES.md` 맨 위 → `notes/README.md`("통합 진행"·"파일 소유"·"브랜치·머지 절차") → 자기 스트림 파일.
- 자기 스트림 소유 파일만 자유롭게. 남의 파일은 몇 줄만 `[cross:X]`, 큰 건 상대 스트림 `## 요청` 칸에.
- `Core/`는 UnityEngine 금지·C# 9. 수치는 `Core/Balance.cs`(A만). 새 문자열은 `Core/Loc.<스트림>.cs`에 `Add(...)`(한국어·영어 둘 다).
- Assets 아래 새 파일엔 `.meta` 필수: `printf 'fileFormatVersion: 2\nguid: %s\n' $(python3 -c "import uuid;print(uuid.uuid4().hex)") > X.cs.meta`
- 새 `GameEventType`은 enum 맨 끝에 추가만, 같은 PR에서 화면·소리 반응 또는 `tools/unitycheck/check_events.py` KNOWN에 등록.
- 세이브에 칸을 더하면 `GameState.CurrentVersion`을 올린다(12-26 QA-01: 안 올리면 옛 빌드가 새 세이브를 멀쩡한 것으로 읽고 새 칸을 지운다).
- 생성물: `reports/*`는 A만, `docs/preview/*`는 B1만, `docs/audio/*`는 D만 커밋. 나머지는 검사 후 `git checkout reports docs`로 되돌린다.
- `Core/PixelArt.cs`는 생성물 — C만 다시 만든다(`python3 tools/art.py RatRpg/Assets/Scripts/Core/PixelArt.cs /tmp/sheet.png`).
- 선택 원칙(사용자 확정): 전투 중 게임이 내미는 고르기 없음(자동). 사람이 찾아가서 하는 관리만 직접.
- 컨셉: **다락방 찻집**(`notes/concept.md`). 옛 굴 그림·문구로 되돌리지 말 것.
- 한 사이클 검사(`NOTES.md` 맨 위)를 통과해야 커밋. 커밋 메시지는 한국어, 기존 로그 형식.

### 머지 방식
[그 세션에서 사용자가 정한 대로 적는다. `notes/README.md` "먼저 정할 것"의 머지 줄 참고.]
- 전후 샷은 `/home/claude/out/<스트림>/`에 PNG로 두고 경로를 보고한다(조율 채팅이 사용자에게 보낸다).

### 보고 형식 (마지막 메시지, 70줄 이내, 한국어)
1. 한 줄 요약 2. PR 번호·브랜치(또는 산출물 경로) 3. 바꾼 것(파일·핵심) 4. 검사 결과(명령·숫자) 5. 전후 PNG 경로(있으면) 6. 사용자가 정해야 할 것 7. 확인하지 못한 것 8. 다음에 이어 할 일 후보.

## 조율 채팅이 배운 것 (2026-12-25~26)
- **모델 배정(사용자 지정)**: 코드 작성 = Opus, 기획·아트·테스트·분석 = Fable. 조율 채팅이 가장 중요하니 높은 노력 수준으로.
- 에이전트 12개를 한꺼번에 돌리면 2코어가 병목이다. 빌드·검사가 `dbuild`·`heavy`에서 줄을 서므로, 검사가 무거운 일(밸런스·전체 렌더)은 같은 시간대에 몰리지 않게 나눠 준다.
- 끊긴 에이전트는 새로 만들지 말고 같은 id로 이어 가게 한다(맥락이 남아 있다). 조율 상태는 `/home/claude/ORCH_STATE.md`에 시각과 함께 계속 적어 둔다(에이전트 id·worktree·브랜치·열린 PR·사용자에게 아직 안 전한 것).
- 한 PR에 여러 기능이 들어오는 날은 **통합 브랜치**가 필요했다: 열린 PR 10개를 하나씩 합치고(`review/integration-1226`), 밸런스를 한 번에 다시 맞추고, 합친 것을 **만들지 않은 에이전트**가 따로 검증했다. 그 검증에서 높음 2건(세이브 버전, 옛 세이브에서 살림이 켜짐)이 나왔다.
- 머지할 때마다 열려 있는 다른 브랜치는 rebase가 필요하다. 충돌은 그 브랜치를 만든 에이전트에게 맡긴다.
- 원격 실행 격리(`isolation: remote`)는 이 환경에서 허용되지 않았다. 전부 로컬 worktree로 했다.
