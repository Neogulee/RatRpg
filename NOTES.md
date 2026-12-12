# 작업 메모 (언제든 이어서 하기 위한 기록)

새 세션에서 이어갈 때: 이 파일 → DESIGN.md → `sim/FunTargets.cs` → 최근 `reports/latest.md` 순서로 읽기.

## 로컬 실행
```
cd sim
dotnet run -c Release -- test            # 단위 테스트
dotnet run -c Release -- balance         # 밸런스/재미 리포트 (reports/latest.md, latest.json)
dotnet run -c Release -- balance --quick # 빠른 버전
```
NuGet 없이 빌드되도록 패키지 의존성 0개 유지 (자체 미니 테스트 러너 사용).
Core는 C# 9까지만 사용 (Unity 호환). `LangVersion` 9로 강제.

## 진행 로그
- [x] 리서치 → DESIGN.md
- [ ] 코어 구현
- [ ] 시뮬레이터 / 테스트 / 지표
- [ ] Unity 표현층
- [ ] CI
- [ ] 반복 개선

## 결정 사항
- 엔진: Unity 6 (사용자 요청). 로직은 Unity 비의존 Core로 분리해 CI에서 dotnet으로 검증.
- UI는 코드로 생성 (씬/프리팹 YAML 직접 작성 최소화). 씬은 에디터 스크립트가 자동 생성.
- 캐릭터 도트는 Core/Art/PixelArt.cs 에 문자 격자로 정의, 런타임에 텍스처 생성.

## 반복 개선 기록
(밸런스 변경과 그 이유를 아래에 누적)
