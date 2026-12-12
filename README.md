# 쥐굴 원정대 (Burrow Brigade)

작은 쥐 수인족 원정대가 화면 아래 띠에서 알아서 싸우는 **데스크탑 방치형 RPG** (Unity 6).

![바 모드](docs/preview/02_party_after_25min.png)

> 위 이미지는 실제 Unity 화면이 아니라, 게임 UI 코드를 가짜 Unity 런타임(`tools/uipreview`)에서 실행해 그린 **근사 렌더링**입니다. 글꼴·간격은 실제와 조금 다를 수 있어요. 다른 화면: [docs/preview](docs/preview)

- 기획: [DESIGN.md](DESIGN.md) · 작업 메모: [NOTES.md](NOTES.md) · 최신 밸런스 리포트: [reports/latest.md](reports/latest.md)

## 구조
| 경로 | 내용 |
|---|---|
| `RatRpg/` | Unity 6 프로젝트 (`6000.3.x`). `Assets/Scripts/Core` = 순수 C# 게임 로직, `Assets/Scripts/Game` = 화면(코드로 생성하는 uGUI), `Assets/Editor` = 빌드 스크립트 |
| `sim/` | .NET 8 콘솔. Core 소스를 그대로 컴파일해서 단위 테스트와 봇 시뮬레이션(밸런스/재미 지표)을 돌림 |
| `tools/art.py` | 임시 도트 캐릭터 원본 → `Core/PixelArt.cs` 생성 |
| `tools/uipreview/` | 가짜 Unity 런타임(트랜스폼·앵커·레이아웃·컴포넌트 생명주기) + 스크린샷 렌더러 |
| `tools/unitycheck/` | Unity API 스텁으로 Unity 스크립트 타입 체크 (Unity 설치 없이 CI에서 실행) |

## 실행
**Unity에서**: Unity Hub에서 `RatRpg` 폴더를 열고(6000.3 계열 권장) 아무 씬에서나 Play. 씬이 없으면 에디터가 `Assets/Scenes/Main.unity`를 자동 생성합니다. 메뉴 `RatRpg > Build Windows`로 실행 파일 빌드.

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
- `logic` 잡: Unity 스크립트 스텁 타입 체크 → 단위 테스트 → 밸런스 게이트(22개 재미/밸런스 지표 중 하나라도 목표 범위 밖이면 실패). 리포트는 잡 요약과 아티팩트로 올라감.
- `ui-preview` 잡: 실제 게임 UI 코드를 가짜 Unity 런타임에서 스크립트대로 조작(25분 플레이, 모든 탭, 이주, 언어 전환, 창 크기 3종)하고 스크린샷을 아티팩트로 올림. 예외가 나거나 글자가 칸을 넘치면 실패.
- `unity-api-check` 잡: GameCI 에디터 도커 이미지의 **실제 Unity 6.3 DLL**로 모든 스크립트를 컴파일 (라이선스 불필요).
- `unity` 잡: 레포 Secrets에 Unity 라이선스가 있으면 GameCI로 Windows 빌드 후 아티팩트 업로드.
  - Personal 라이선스: `UNITY_LICENSE`(Unity Hub로 활성화한 `.ulf` 파일 내용), `UNITY_EMAIL`, `UNITY_PASSWORD`
  - Pro 라이선스: `UNITY_SERIAL`, `UNITY_EMAIL`, `UNITY_PASSWORD`
