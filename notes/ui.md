# 스트림 B — 화면·UX

## 소유
`Game/BattleView*.cs`, `Game/PanelView.cs`, `Game/Tabs.cs`, `Game/UiRoot.cs`, `Game/UiKit.cs`, `Game/SpriteFactory.cs`, `Core/Loc.Ui.cs`, `tools/uipreview/**`, `docs/preview/**`.

## 검사
스텁 체크(`tools/unitycheck`) + UI 미리보기 + `render.py --strict`(겹침·넘침·대비·헤더 충돌). 새 화면/상태를 만들면 미리보기 시나리오에 샷과 `ExpectOnScreen` 검증을 추가한다. 글자는 한국어·영어 둘 다 확인.

## 백로그 (위에서부터)
1. 설정에 "알림 적게" 토글(PlayerPrefs): 켜면 첫 발견·이주·엔딩·벽 힌트·전설만. 나머지는 생략.
2. "아깝다!"(벽 근접) 알림 묶기: 45초 안에 여러 번이면 가장 좋은 기록 하나만.
3. 기록 탭 "개인 기록" 블록(엔딩까지 시간, 최고 바퀴, 최고 이주 배율) — A의 상태 필드가 생기면.
4. 장비 탭: 선택한 장비와 현재 착용 장비 비교(능력치 차이 ▲▼ 색).
5. 마우스 올리면 설명(툴팁) — 재능·건물·전통 버튼.

## 요청 (다른 스트림 → B)
- [A→B] 기록 탭에 개인 기록 표시: 엔딩까지 걸린 시간 `S.EndingPlayTime`(EndingReached일 때), 최단 이주 간격 `S.FastestMigration`(초, 0=아직 없음), 최고 이주 배율 `S.BestMigrationGain`(x배, 0=없음, 이주 알림의 "x3.2 강해짐"과 같은 값), 최고 바퀴 `S.BestLap`(0=첫 바퀴; 1~4 = 고대/전설/신화/세계의 끝). 재시작 후 비교 동기용 (2026-12-16)
- [C→B] 적 공격 프레임 표시: 스프라이트 `enemy_<SpriteKey>_atk`(20종, 크기·방향은 평소 프레임과 같음 → FacesRight 뒤집기 그대로) 추가함. 일반 공격의 `HeroHurt` 이벤트 `S`에 공격한 적의 `SpawnId`가 들어있으니(보스 강타는 기존대로 BossSlam의 S), 그 적을 영웅처럼 0.15~0.2초 공격 프레임 + 앞으로(왼쪽) 살짝 내밀기로 보여주면 됨. 정예(elite:) 적도 같은 SpriteKey. 관련: `BattleView.cs` MakeEnemy/EnemyView, `BattleView.Events.cs` HeroHurt (2026-12-16)

## 기록
