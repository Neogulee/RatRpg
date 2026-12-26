# 쥐굴 원정대 (Burrow Brigade)

다락방에 찻집을 차린 생쥐 소녀들의 원정대가 화면 아래 띠에서 알아서 싸우는 **데스크탑 방치형 RPG** (Unity 6).

> 전제가 "쥐굴"에서 **다락방 찻집**으로 바뀌었습니다([notes/concept.md](notes/concept.md)). 제목은 아직 정하는 중이라 이 문서와 빌드 이름은 옛 제목 그대로이고, 게임 안 임시 제목은 "다락방 원정대 / Attic Brigade"입니다.

![작업표시줄 위 투명 띠](docs/preview/desk_light_clear_1920.png)

> 작업표시줄 바로 위, 화면 너비의 **투명 띠**로 떠 있습니다(땅과 그 위의 것만 보이고 빈 곳 클릭은 뒤 창으로 통과). 위 이미지는 가짜 바탕화면 위에 합성한 것으로, 실제 Unity 화면이 아니라 게임 UI 코드를 가짜 Unity 런타임(`tools/uipreview`)에서 실행해 그린 **근사 렌더링**입니다. 글꼴·간격은 실제와 조금 다를 수 있어요. 다른 화면: [docs/preview](docs/preview)

## 게임 소개
사람 집 다락방 한구석에 생쥐 소녀들이 차린 작은 찻집 **「도토리 찻집」**. 가게를 지키고 재료를 구하러 식구들이 집 밖으로 원정을 나가요. 화면 아래에 띄워 두면 쥐 귀와 꼬리를 가진 원정대 4명이 알아서 싸우고, 플레이어는 가끔 들여다보며 성장 방향을 골라요.

- **원정대**: 지킴이(탱커, 쟁반이 방패) · 투석꾼(약점 표시, 배달 담당) · 약초사(치유·소생·강장제, 차 달이는 담당) · 불씨술사(광역·그을림, 화덕 담당). 25레벨마다 각성.
- **5개 바이옴 · 60지역**: 햇살 들판 → 버섯 숲(독) → 낡은 하수도(갑옷) → 고양이 성(궁수) → 부엉이 탑(보호막). 지역마다 정예, 바이옴 끝엔 이름 있는 보스(분노·소환·예고 후 파티 전체 내려찍기).
- **성장**: 장비 5등급 + 전설 효과, 이주(더 좋은 다락방으로 이사 = 프레스티지)와 유산 도토리, 재능, 가게 전통(영구 양자택일), 마을 건물, 자동 훈련·자동 이주.
- **손으로 할 것**: 기술 2종(돌격 나팔·치즈 냄새, 키 1·2), 치즈 수레, "지금이 이주 적기" 안내. 이주 후 기록 아래 구간은 '질주'.
- **찻집 식구**: 별·성격·태그가 있는 쥐들을 모아(아기 쥐 구출·보스 상자·게시판) 원정 칸에 편성, 쉬는 식구는 가게 일. 식구마다 털·머리·눈 색이 달라요(이름 60개).
- **보따리**: 키워드 장비와 태그 시너지(불씨·치즈·돌·떼·사냥·보물). 보스 상자는 저절로 열려 장착되고, 장비 탭에서 **상자 태그**를 직접 고르면 그 태그로 빌드를 몰 수 있어요.
- **수집**: 도감 30종(바이옴마다 적 4 + 보스 + 황금 손님), 보스 전리품 5개 x 5단계, 전설 능력 도감 24칸, 업적(이름 붙은 47개), 모자 13종(꾸미기, 엔딩 후 바퀴마다 하나씩).
- **보스**: 지역 보스마다 기질(날쌘·거대한·부르는·가시 돋친·아무는·방패 두른, 엔딩 뒤 넷 더) — 지역 번호로 정해져 같은 지역은 늘 같은 보스. 바이옴 보스는 처음 꺾을 때 전리품을 남김.
- **황금 손님**: 가끔 나타나 싸우지 않고 달아나는 황금 생물. 잡으면 골드와 상자 열쇠.
- **분위기**: 쥐들의 말풍선(바이옴마다 영웅별 혼잣말, 보스는 등장하며 한마디), 적의 공격 자세, 바이옴 안에서 아침→저녁으로 바뀌는 하늘, 지평선 언덕·구름, 엔딩 후 "고대의/전설의…" 바퀴.
- **방치**: 오프라인 진행, 치즈 수레(클릭 보상), 백그라운드 저전력.
- **엔딩**: 지역 60의 대왕 부엉이. 이후 유물 조각과 바퀴마다 한 단계 높은 전리품으로 지역 300 '가장 먼 길'까지.
- 한국어/영어, 절차적 효과음·배경 음악, UI 크기 조절, 세이브 내보내기/가져오기.

| | |
|---|---|
| ![원정대·식구](docs/preview/desk_dark_clear_1920_roster_party.png) | ![장비와 태그 시너지](docs/preview/desk_dark_clear_1920_gear_synergy.png) |
| ![게시판](docs/preview/desk_dark_clear_1920_roster_board.png) | ![버섯 숲](docs/preview/desk_light_clear_1920_mushroom.png) |
| ![부엉이 탑](docs/preview/desk_dark_clear_1920_owltower.png) | ![노을](docs/preview/desk_light_clear_1920_dusk.png) |

- 기획: [DESIGN.md](DESIGN.md) · 플레이 일지: [처음 3시간](reports/story.md) · [4~12시간](reports/story_mid.md) · 작업 메모: [NOTES.md](NOTES.md) · 최신 밸런스 리포트: [reports/latest.md](reports/latest.md)

## 구조
| 경로 | 내용 |
|---|---|
| `RatRpg/` | Unity 6 프로젝트 (`6000.5.6f1`, Input System 패키지). `Assets/Scripts/Core` = 순수 C# 게임 로직, `Assets/Scripts/Game` = 화면(코드로 생성하는 uGUI), `Assets/Editor` = 빌드 스크립트 |
| `sim/` | .NET 8 콘솔. Core 소스를 그대로 컴파일해서 단위 테스트와 봇 시뮬레이션(밸런스/재미 지표)을 돌림 |
| `tools/art.py` | 임시 도트 캐릭터 원본 → `Core/PixelArt.cs` 생성 |
| `tools/uipreview/` | 가짜 Unity 런타임(트랜스폼·앵커·레이아웃·컴포넌트 생명주기) + 스크린샷 렌더러 |
| `tools/unitycheck/` | Unity API 스텁으로 Unity 스크립트 타입 체크 (Unity 설치 없이 CI에서 실행) |

## 실행
**Unity에서**: Unity Hub에서 `RatRpg` 폴더를 열고(6000.5.6f1) 아무 씬에서나 Play. 씬이 없으면 에디터가 `Assets/Scenes/Main.unity`를 자동 생성합니다. 메뉴 `RatRpg > Build Windows`로 실행 파일 빌드.

**로직/밸런스만**:
```
cd sim
dotnet run -c Release -- test                 # 단위 테스트
dotnet run -c Release -- balance              # 재미/밸런스 리포트 → reports/latest.md
dotnet run -c Release -- summary 40           # 성향별 40시간 진행 요약
dotnet run -c Release -- summary 40 EnemyHpGrowth=1.22   # Balance 값 바꿔서 실험
dotnet run -c Release -- timeline 45          # 초반 45분 이벤트 타임라인
```

## CI
- `logic` 잡: Unity 스크립트 스텁 타입 체크 → 단위 테스트 → 밸런스 게이트(재미/밸런스 지표 중 하나라도 목표 범위 밖이면 실패). 리포트는 잡 요약과 아티팩트로 올라감.
- `ui-preview` 잡: 실제 게임 UI 코드를 가짜 Unity 런타임에서 스크립트대로 조작(25분 플레이, 모든 탭, 이주, 언어 전환, 창 크기 3종)하고 스크린샷을 아티팩트로 올림. 예외가 나거나 글자가 칸을 넘치면 실패.
- `unity-api-check` 잡: GameCI 에디터 도커 이미지의 **실제 Unity 6000.5.6f1 DLL**과 Input System 패키지 소스로 모든 스크립트를 컴파일 (라이선스 불필요).
- `unity` 잡: 라이선스 시크릿이 있을 때만 Windows 빌드 (main 푸시, `v*` 태그, 수동 실행에서만 — 브랜치·PR에서는 건너뜀).

## Windows 빌드 (라이선스 시크릿 설정)
CI의 `unity` 잡은 레포 **Settings → Secrets and variables → Actions → New repository secret** 에 아래 값이 있어야 돈다. 없으면 `Unity Windows build` 잡이 "skipped"로 표시되고(exe 없음) `What changed` 잡 요약에 안내가 남는다.

**Unity Personal(무료)** — 시크릿 3개
1. Unity Hub에 CI에서 쓸 Unity 계정으로 로그인.
2. Hub 설정(Preferences) → Licenses → Add → *Get a free personal license*. 이미 라이선스가 보여도 한 번 더 해서 `.ulf` 파일이 생기게 한다.
3. `.ulf` 파일을 메모장 등으로 열어 **내용 전체**를 복사:
   - Windows `C:\ProgramData\Unity\Unity_lic.ulf` · macOS `/Library/Application Support/Unity/Unity_lic.ulf` · Linux `~/.local/share/unity3d/Unity/Unity_lic.ulf` (숨김 폴더일 수 있음)
4. 시크릿: `UNITY_LICENSE` = 파일 내용, `UNITY_EMAIL` = 계정 이메일, `UNITY_PASSWORD` = 계정 비밀번호.
5. 복사 후 Hub에서 로그아웃(좌석 반환).

**Unity Pro/Plus** — `UNITY_SERIAL`(XX-XXXX-…), `UNITY_EMAIL`, `UNITY_PASSWORD`. 첫 CI 실행 전에 Hub에서 로컬 활성화를 *Return license* 해서 좌석을 비워 둘 것.

**확인**: Actions → CI → *Run workflow*(main) → `Unity Windows build` 잡 요약에 `Windows build 0.1.N` 이 찍히고 아티팩트 `BurrowBrigade-Windows-0.1.N` (zip, 안에 `BurrowBrigade.exe`·`BurrowBrigade_Data`·`version.txt`)이 생기면 성공.

**버전·이름·아이콘** (`RatRpg/Assets/Editor/BuildScript.cs`)
- 버전 = `BaseVersion`(지금 `0.1`) + `.` + CI 실행 번호 → `PlayerSettings.bundleVersion`(게임 안 `Application.version`). 로컬 빌드는 `0.1.0-dev`. 큰 변경 때 `BaseVersion`만 올린다.
- `v0.2.0` 같은 태그를 푸시하면 그 태그가 버전이 된다(`git tag v0.2.0 && git push origin v0.2.0`).
- 실행 파일 `BurrowBrigade.exe`, 제품명 *Burrow Brigade*, 회사 *Neogulee*, 아이콘 `Assets/Art/icon.png`(256×256).

## itch.io 배포 (butler)
Windows 빌드가 된 실행에서만, **`v*` 태그 푸시** 또는 **수동 실행에서 `publish_itch` 체크** 때 CI `itch` 잡이 `butler push`로 올린다(main 머지마다 올리지는 않음). 값이 없으면 잡 요약에 안내만 남기고 건너뜀.
1. itch.io에서 게임 페이지를 만든다(Kind of project: *Downloadable*). 주소가 `https://<user>.itch.io/<game>` 이면 대상은 `<user>/<game>`(소문자).
2. https://itch.io/user/settings/api-keys 에서 API 키 생성 → 레포 **Secret** `BUTLER_API_KEY`.
3. 레포 Settings → Secrets and variables → Actions → **Variables** 탭 → `ITCH_GAME` = `<user>/<game>` (예: `neogulee/burrow-brigade`).
4. 올리기: `git tag v0.1.0 && git push origin v0.1.0` 또는 Actions → CI → Run workflow → `publish_itch` 체크.
- 채널은 `windows`(itch가 Windows 다운로드로 자동 태그), 표시 버전은 빌드의 `version.txt`. 첫 업로드 뒤 itch 페이지 편집에서 업로드를 "Windows"로 확인하고 페이지를 공개로 바꾸면 끝.
- 손으로 올릴 때: `BUTLER_API_KEY=... ITCH_GAME=user/game bash .github/scripts/itch_push.sh build/StandaloneWindows64` (`--dry-run`으로 목록만 확인 가능).
