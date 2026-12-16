# 스트림 E — 플랫폼·빌드·CI

## 소유
`Game/GameRunner.cs`, `Game/WindowTools.cs`, `Game/SaveSystem.cs`, `Assets/Editor/**`, `RatRpg/ProjectSettings/**`, `RatRpg/Packages/**`, `.github/**`, `tools/unitycheck/**`, `Core/Loc.Platform.cs`, `CLAUDE.md`.

## 검사
스텁 체크 + CI `unity-api-check`(실제 Unity 6000.5.6f1 DLL + Input System 소스 컴파일). Input System 버전을 바꾸면 manifest와 ci.yml의 `ref`를 같이.

## 백로그 (위에서부터)
1. 창 위치·크기 기억(PlayerPrefs) 및 화면 밖으로 나가 있으면 복구(모니터 구성 변경 대비).
2. Windows 빌드 잡 준비: 라이선스 시크릿 설정 가이드를 README에, 빌드 결과물 이름·아이콘·버전(PlayerSettings.bundleVersion) 정리.
3. itch.io 배포 스크립트(butler, 시크릿 있을 때만 실행되는 잡).
4. 세이브 백업 회전(최근 3개) + 손상 시 이전 백업에서 복구 알림.
5. 시작 시간·메모리 점검: 절차 생성(스프라이트·소리·음악) 비용을 로그로 측정, 필요하면 지연 생성.

## 요청 (다른 스트림 → E)
- (비어 있음)

## 기록
