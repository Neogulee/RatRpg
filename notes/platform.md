# 스트림 E — 플랫폼·빌드·CI

## 소유
`Game/GameRunner.cs`, `Game/WindowTools.cs`, `Game/WindowPlacement.cs`, `Game/SaveSystem.cs`, `Assets/Editor/**`, `RatRpg/ProjectSettings/**`, `RatRpg/Packages/**`, `.github/**`, `tools/unitycheck/**`, `Core/Loc.Platform.cs`, `CLAUDE.md`.

## 검사
스텁 체크 + CI `unity-api-check`(실제 Unity 6000.5.6f1 DLL + Input System 소스 컴파일). Input System 버전을 바꾸면 manifest와 ci.yml의 `ref`를 같이.

## 백로그 (위에서부터)
1. Windows 빌드 잡 준비: 라이선스 시크릿 설정 가이드를 README에, 빌드 결과물 이름·아이콘·버전(PlayerSettings.bundleVersion) 정리.
2. itch.io 배포 스크립트(butler, 시크릿 있을 때만 실행되는 잡).
3. 세이브 백업 회전(최근 3개) + 손상 시 이전 백업에서 복구 알림.
4. 시작 시간·메모리 점검: 절차 생성(스프라이트·소리·음악) 비용을 로그로 측정, 필요하면 지연 생성.

## 요청 (다른 스트림 → E)
- (비어 있음)

## 기록
### E1 창 위치 기억 + 화면 밖 복구 (2026-12-16)
- 크기: 창은 리사이즈 불가(`resizableWindow: 0`)라 크기 = 프리셋(띠/작게/크게), 프리셋은 이미 `window_preset`으로 기억됨.
- 위치: 프리셋마다 따로 `window_pos_<프리셋>_x/_y/_ok`(PlayerPrefs)에 저장. 시점은 자동저장(20초)·포커스 잃음·종료·프리셋 변경 직전. 최소화(-32000)·최대화 상태는 저장 안 함, 크기 적용 중(2프레임)에도 저장 안 함.
- 복구: 시작/프리셋 변경 시 저장된 위치를 `MonitorFromRect(NEAREST)`의 작업 영역 안으로 끌어옴(모니터 분리·해상도/배율 변경 대비). 저장 위치가 없으면 띠 프리셋은 기존처럼 하단 도킹 — 이제 주 모니터가 아니라 **창이 있는 모니터** 기준.
- 순수 계산은 `Game/WindowPlacement.cs`(UnityEngine 미참조): 클램프·겹침·가장 가까운 영역·하단 도킹. 임시 콘솔로 7케이스 확인(모니터 분리, 걸침, 영역보다 큰 창, 두 번째 모니터 도킹 등).
- 사용자 확인 필요(실기): 듀얼 모니터에서 오른쪽 모니터에 두고 종료 → 모니터 분리 후 실행 시 주 모니터로 돌아오는지.
- 진행: PR #3에서 CI 4잡(unity-api-check 포함) 초록 확인 → main이 다른 스트림 머지로 앞서가 rebase(ui.md 요청 칸 충돌만, 양쪽 유지) → 재푸시 후 **GitHub Actions가 결제 문제로 잡을 시작하지 않음**("recent account payments have failed or your spending limit needs to be increased", 모든 스트림 브랜치 동일). CI 초록 전 머지 금지 규칙대로 PR #3은 열어 둠. 결제가 풀리면 PR #3 Re-run → 초록 → 머지.
- 참고: UI 미리보기 시드 8041에서 수레 클릭 검사가 드물게 실패(main에서도 재현) → notes/ui.md 요청 칸에 [E→B]로 넘김.

