# RatRpg 작업 지침

- 작업 재개 시 NOTES.md 를 먼저 읽고, 끝날 때 진행 로그/반복 개선 기록을 갱신한 뒤 커밋할 것.
- `RatRpg/Assets/Scripts/Core` 는 UnityEngine 참조 금지, C# 9 문법까지만.
- 밸런스 수치는 `Core/Balance.cs` 한 곳에서만 수정. 바꾼 뒤 `cd sim && dotnet run -c Release -- balance` 로 지표 확인.
- sim 프로젝트는 NuGet 패키지 없이 빌드되어야 함.
- **병렬 개발 중**: 채팅 하나가 스트림 하나(`notes/README.md`의 A~E)를 맡는다. 자기 스트림 소유 파일만 자유롭게 수정, 기록은 `notes/<스트림>.md`에만. 새 문자열은 `Core/Loc.<스트림>.cs`에 `Add(...)`. `Balance.cs`는 게임플레이 스트림만. 자기 브랜치 `stream/<이름>`에서 작업하고 백로그 항목마다 PR(CI 초록) → main 머지. main 직접 푸시 금지(`notes/README.md` 절차).
- **통합 진행(2026-12-25)**: 채팅 하나가 서브 에이전트로 전 스트림을 조율할 때는 `notes/README.md` 맨 위 "통합 진행"을 따른다. 서브 에이전트 하나가 스트림 하나를 맡고, 위 소유·브랜치 규칙은 그대로다.
