# 스트림 B — 화면·UX

## 소유
`Game/BattleView*.cs`, `Game/PanelView.cs`, `Game/Tabs.cs`, `Game/UiRoot.cs`, `Game/UiKit.cs`, `Game/SpriteFactory.cs`, `Core/Loc.Ui.cs`, `tools/uipreview/**`, `docs/preview/**`.

## 검사
스텁 체크(`tools/unitycheck`) + UI 미리보기 + `render.py --strict`(겹침·넘침·대비·헤더 충돌). 새 화면/상태를 만들면 미리보기 시나리오에 샷과 `ExpectOnScreen` 검증을 추가한다. 글자는 한국어·영어 둘 다 확인.

## 백로그 (위에서부터)
1. ~~설정에 "알림 적게" 토글~~ → 완료 (B#1)
2. ~~"아깝다!"(벽 근접) 알림 묶기~~ → 완료 (B#2)
3. ~~기록 탭 "개인 기록" 블록~~ → 완료 (B#3)
4. 장비 탭: 선택한 장비와 현재 착용 장비 비교(능력치 차이 ▲▼ 색).
5. 마우스 올리면 설명(툴팁) — 재능·건물·전통 버튼.

## 요청 (다른 스트림 → B)
- [A→B] 기록 탭에 개인 기록 표시: 엔딩까지 걸린 시간 `S.EndingPlayTime`(EndingReached일 때), 최단 이주 간격 `S.FastestMigration`(초, 0=아직 없음), 최고 이주 배율 `S.BestMigrationGain`(x배, 0=없음, 이주 알림의 "x3.2 강해짐"과 같은 값), 최고 바퀴 `S.BestLap`(0=첫 바퀴; 1~4 = 고대/전설/신화/세계의 끝). 재시작 후 비교 동기용 (2026-12-16) → 완료 (B#3)
- [C→B] 적 공격 프레임 표시: 스프라이트 `enemy_<SpriteKey>_atk`(20종, 크기·방향은 평소 프레임과 같음 → FacesRight 뒤집기 그대로) 추가함. 일반 공격의 `HeroHurt` 이벤트 `S`에 공격한 적의 `SpawnId`가 들어있으니(보스 강타는 기존대로 BossSlam의 S), 그 적을 영웅처럼 0.15~0.2초 공격 프레임 + 앞으로(왼쪽) 살짝 내밀기로 보여주면 됨. 정예(elite:) 적도 같은 SpriteKey. 관련: `BattleView.cs` MakeEnemy/EnemyView, `BattleView.Events.cs` HeroHurt (2026-12-16)
- [C→B] 기록 탭 도감에 종마다 한 줄 이야기 표시: `Loc.Get("enemylore_" + def.Key)`(20종, 한 ~36자/영 ~70자). 아는 종만(모르는 종은 숨김). 초상화 클릭/마우스 올림 시 설명 줄 또는 툴팁 등 배치는 B 판단 (2026-12-16)
- [C→B] 영웅 표정 초상화: `hero_<key>_happy`, `hero_<key>_hurt`(평소 `hero_<key>`와 같은 20x22, 모자 위치 그대로). 제안: 원정대 탭 초상화를 레벨업·각성·보스 처치 때 1~2초 happy, 체력 30% 미만이거나 쓰러졌을 때 hurt. 전장 스프라이트에 쓸지는 B 판단 (2026-12-16)
- [E→B] UI 미리보기가 드물게 `cart still visible after click`으로 실패(PREVIEW_SEED=8041, main에서도 재현, 20시드 중 0회라 드묾). `tools/uipreview/Program.cs` 147~155행 수레 클릭 검사 — 클릭 후 1초 안에 수레가 다시 나타나는 경우인지 확인 필요. CI가 무작위로 빨개짐 (2026-12-16)
- [E→B] UI 미리보기가 드물게 `cart still visible after click`으로 실패(PREVIEW_SEED=8041, main에서도 재현, 20시드 중 0회라 드묾). `tools/uipreview/Program.cs` 147~155행 수레 클릭 검사 — 클릭 후 1초 안에 수레가 다시 나타나는 경우인지 확인 필요. CI가 무작위로 빨개짐 (2026-12-16) → E가 처리: 원인은 강제 표시 전에 자연 등장 타이머(`CartTimer`)가 남아 클릭 직후 새 수레가 뜨는 것. `Program.cs`에서 `g.CartTimer = Balance.CartIntervalMax` 한 줄 추가 [cross:B], 시드 8041·8072 통과

- [A→B] 마지막 바퀴(지역 241~300) 바이옴 진입(`GameEventType.BiomeEntered`, `BiomeDef.Lap(zone) >= 4`) 때 알림/토스트: `Loc.Format("lap_echo_" + (int)BiomeDef.LapEchoTrait(zone), 바이옴 이름)` — 바퀴 진입 팁(lap_tip_4) 뒤 바이옴마다 두 번째 특성이 바뀐다. 적 정보에 `Combatant.LapEcho`도 표시 가능 (2026-12-16)
- [A→B] 다녀오셨어요 팝업을 `Game.SimulateOffline`이 돌려주는 `OfflineReport`(=`Game.LastOffline`)로 바꿔 주세요: 지금 GameRunner가 직접 계산하는 값 + 새 정보 `Migrations`(자리 비운 동안 자동 이주 횟수), `MigrationGain`(x배 강해짐), `Acorns`, `NewZones`(처음 가 본 지역 수), `ZoneBefore/ZoneAfter`, `Relics`, `Capped`. 예: "이주 2번 (x4.1 강해짐), 새 지역 +7" (2026-12-16)
## 기록

### B#1 "알림: 중요한 것만" 토글 (2026-12-16)
- 설정 4번째 줄(항상 위 아래)에 `알림: 전부 / 중요한 것만`. PlayerPrefs `quiet_toasts`. 작은 창으로 띄워두는 방치형 사용자용이라 위쪽에 둠.
- 판정은 `UiRoot.IsImportant(e)` 한 곳: 첫 발견·기능 해금 팁(영웅·스킬·도감·바이옴·모자·자동화·이주/마을/전통 가능·수레 첫 안내·새 바퀴 팁), 이주, 엔딩·세계의 끝, 유물·전설 장비. 벽 힌트는 실패 토스트 경로에서 따로 나오므로 그대로 유지(실패 문구만 숨김).
- 판단: 수레 보상·전통 선택 결과는 플레이어가 직접 누른 것의 응답이라 "소음"이 아니므로 유지. 업적·각성·지역 진입·보스 처치·실패·아깝다·보스 분노/소환·영웅 합류·스킬 사용은 숨김.
- `ToastFor`는 조용 모드에서도 항상 실행(실패 45초 묶음 타이머와 벽 힌트 대기열이 거기 있음).
- 미리보기: `13c_settings_quiet_toasts`, `20c_quiet_toasts` + 검증(힌트·도감 보임 / 실패·각성 안 보임). `ExpectNotOnScreen` 추가.
  - 함정: 토스트는 3개까지만 보여서 한 번에 4개를 쏘면 가장 오래된 게 밀려나 "안 보임" 검사가 공짜로 통과함 → 두 번에 나눠 쏨. 필터를 끈 돌연변이로 두 부정 검사 모두 실패하는 것 확인.

### B#2 "아깝다!" 알림 45초 묶기 (2026-12-16)
- 문제: 9시간 일지에서 2분에 3번 나오는 경우. Core는 새 최고 기록일 때만 `WallCloser`를 쏘므로 창 안의 마지막 것이 곧 최고 기록.
- 방식: 첫 번째는 바로 보여주고(반응성), 45초(`UiRoot.CloserWindow`) 안의 다음 것들은 보류 → 창이 끝나면 보류한 최고 기록 하나만. 최악에도 45초에 한 번.
- 보류분은 `NewMaxStage`(벽을 넘음)·이주·UI 재구성 때 버림(늦게 뜨는 "아깝다"는 틀린 말). 조용 모드면 보류분도 안 띄움.
- 보류 중에도 `_lastFailToast`는 갱신 → 같은 순간의 일반 실패 문구가 대신 뜨지 않음(기존 동작 유지).
- 미리보기 `20d_wall_closer_bundled`: 42%→31%→17% 연속 → 42%만 보임 → 창 뒤 17%만, 31%는 끝까지 안 보임 / 9% 보류 뒤 벽 돌파 → 안 보임. 검사 중엔 `runner.enabled=false`로 전투를 멈춤(실제 새 최고 기록·벽 돌파가 끼면 결과가 시드마다 달라짐). 문구 앞부분이 모두 같아서 10자 프로브 대신 숫자부터의 꼬리로 비교(`CloserTail`). 묶기를 끈 돌연변이로 실패 확인.

### B#3 기록 탭 "개인 기록" (2026-12-16)
- A의 `EndingPlayTime`·`FastestMigration`·`BestMigrationGain`·`BestLap`을 통계 아래 고정 줄(높이 46)에 2열로: 왼쪽 엔딩까지·최단 이주 간격, 오른쪽 최고 이주 배율·최고 바퀴. 2열이라 1000px 소형 창 영어에서도 들어감(`06d`).
- 값이 없으면 회색 "—"(0이 아니라 "아직 목표"로 읽히게). 바퀴 이름은 `rec_lap_0..4` 새 키(기존 `lap_land_*`는 영어가 "the Ancient lands"라 라벨에 어색).
- 목록 재생성 시 지우는 시작 인덱스를 `FixedRows=2`로(통계+개인 기록 유지).
- 발견: "데이터 초기화"가 GameState를 통째로 새로 만들어 개인 기록도 사라짐 → 재시작 비교라는 목적과 어긋남. 화면 제목에 약속하지 않고 A에 요청(gameplay.md).
- 미리보기 `06b`(한)·`06c`(영)·`06d`(영, 소형 창) + 빈 기록/채운 기록 문구 검증. 가짜 기록 값을 넣는 동안 `runner.enabled=false` — 안 그러면 높인 최고 지역으로 진짜 업적이 풀려 이후 샷이 오염됨(업적 48/46로 보였던 원인; 46 초과분은 미리보기가 모자 해금용으로 넣는 가짜 `x0..x25`).

