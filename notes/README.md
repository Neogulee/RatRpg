# 병렬 개발: 작업 흐름(스트림) 5개

채팅(세션) 하나가 스트림 하나를 맡는다. 시작할 때는 루트 `CLAUDE.md` → `NOTES.md` 맨 위 → 자기 스트림 파일 순서로 읽는다.
각 스트림은 질문 없이 자기 백로그를 위에서부터 반복하고, 기록은 **자기 파일에만** 남긴다.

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

## 커밋·푸시 절차 (모든 스트림 공통)

1. 작게 커밋(기능 하나).
2. 푸시 전 `git pull --rebase` → 충돌 나면 자기 쪽 변경을 남의 변경 위에 다시 얹는다(남의 코드를 지우지 말 것).
3. 검사 한 바퀴(`NOTES.md` 맨 위 명령, `set -o pipefail` 필수) 통과 후 `git push`.
4. 푸시 몇 분 뒤 `gh run list --limit 3` 으로 CI 확인. 깨졌으면 원인이 자기 커밋인지 먼저 확인하고 고친다.

## 새 채팅 시작 프롬프트 (복사해서 쓰기)

```
RatRpg 레포에서 [스트림 이름] 스트림을 맡아줘. CLAUDE.md, NOTES.md 맨 위, notes/README.md, notes/[파일].md 를 읽고
백로그 위에서부터 질문 없이 개발→검사→커밋을 반복해. 다른 스트림 소유 파일은 규칙대로만 건드리고, 기록은 notes/[파일].md 에 남겨.
```
