# RatRpg 작업 지침

- 작업 재개 시 NOTES.md 를 먼저 읽고, 끝날 때 진행 로그/반복 개선 기록을 갱신한 뒤 커밋할 것.
- `RatRpg/Assets/Scripts/Core` 는 UnityEngine 참조 금지, C# 9 문법까지만.
- 밸런스 수치는 `Core/Balance.cs` 한 곳에서만 수정. 바꾼 뒤 `cd sim && dotnet run -c Release -- balance` 로 지표 확인.
- sim 프로젝트는 NuGet 패키지 없이 빌드되어야 함.
