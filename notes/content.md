# 스트림 C — 콘텐츠·아트·텍스트

## 소유
`Core/Loc.Content.cs`, `Core/PixelArt.cs`(생성물), `tools/art.py`, `Game/BattleView.Quips.cs`, `Core/Defs.cs`의 목록 부분(업적 목록, 모자, 적 이름·외형 키), README 소개 문단.

## 검사
`python3 tools/art.py RatRpg/Assets/Scripts/Core/PixelArt.cs /tmp/sheet.png` 로 재생성 후 시트 눈으로 확인, 단위 테스트(키 누락·중복), UI 미리보기(말풍선·모자가 겹치지 않는지). 캐릭터 그림은 오리지널(기존 모드 그림 모방 금지).

## 백로그 (위에서부터)
1. ~~적 공격 프레임~~ → 완료(아래 기록 C1). B 표시 대기.
2. ~~말풍선 대사 확장~~ → 완료(C2).
3. 모자 추가(바퀴 1~3 보상), 바이옴 장식 스프라이트 다양화(바이옴당 +2).
4. 적 도감 설명문(종마다 한 줄 이야기) — 기록 탭 표시는 B에 요청.
5. 영웅 초상화 표정 변형(기쁨/아픔) 1장씩.

## 요청 (다른 스트림 → C)
- (비어 있음)

## 기록

### C1 적 공격 프레임 (2026-12-16)
- `tools/art.py`에 `SHAPES_ATK`(몸 모양 8종 × 공격 1프레임) 추가 → 20종 모두 `enemy_<key>_atk` 생성(81 스프라이트). 평소 프레임과 같은 16x16·같은 방향(참새·뱀 계열은 오른쪽을 보고 런타임에 뒤집힘).
  - 벌레: 일어서서 집게 앞으로 / 젤리: 앞으로 찌그러지며 입 벌림 / 새: 날개 들고 부리 찌르기 / 짐승(고양이·두더지): 앞발 할퀴기+입 벌림 / 뱀: 머리 내밀며 송곳니 / 박쥐: 날개 치켜들고 송곳니 / 부엉이: 날개 펼치고 노려보기 / 골렘: 주먹 내지르기+눈 빨강.
  - 첫 시안에서 새 날개(막대처럼 보임)·뱀(머리 모양 사라짐)·고양이(눈 감은 듯)·골렘(주먹 안 보임)을 다시 그림.
- 검사: art.py에 공격 프레임 크기 = 평소 프레임 크기 단언, 테스트 `Enemies_HaveIdleAndAttackFrames_SameSize`.
- [cross:A] `Game.Simulation.cs` 일반 적 공격의 `HeroHurt` 이벤트 S에 공격자 SpawnId(한 줄, 로직 불변 — balance 리포트는 생성 시각 줄만 다름, 23/23). 테스트 `HeroHurt_NamesTheAttacker`.
- B에 표시 요청(notes/ui.md).
- 환경 메모: 이 작업 환경엔 dotnet이 없을 수 있음 → `apt-get update && apt-get install -y dotnet-sdk-8.0`(우분투 저장소, dot.net은 막힘).

### C2 말풍선 대사 확장 (2026-12-16)
- `Loc.Content.cs`: 바이옴×영웅 혼잣말 20키(`quip_idle_<biome>_<hero>`, 각 2~3줄) — 기존 Quip()이 반반 확률로 영웅 전용 줄을 고르므로 코드 변경 없이 적용. 성격: 도토=흙·든든, 체리=조준·자신만만, 모모=걱정·약초, 루루=불 좋아함.
- 보스가 말하기: 이름 있는 보스가 처음 보이면(지역당 1번, 재도전마다 반복 안 함) 보스 위(왕관 위)에 연보라 말풍선 `bossline_<boss>`, 2.9초 뒤 쥐가 대답 `quip_boss_meet_<boss>`(2/3) 또는 공용 `quip_boss_meet`. 구현은 `BattleView.Quips.cs`(소유 파일): BossSays/ShowBubble/HideBubble, 말풍선 색 전환.
- 테스트: 바이옴×영웅·보스 대사 존재, 모든 말풍선 줄 길이(한 16자/영 30자 ≤ 220px).
- [cross:B] `tools/uipreview/Program.cs`에 장면 1개(`18d_boss_greeting`: 보스 대사가 화면에 보이는지 검사). 33샷, 겹침 0.
- 메모: 떠오르는 피해 숫자가 말풍선 위로 잠깐 지나가는 건 영웅 말풍선과 같음(그대로 둠).

