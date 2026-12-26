namespace RatRpg.Sim
{
    /// <summary>
    /// Target bands for balance / fun metrics. The CI balance gate fails when a metric leaves its band.
    /// Rationale for each band is in DESIGN.md §4 and NOTES.md.
    /// </summary>
    public sealed class Target
    {
        public string Id;
        public string Label;
        public double Min;
        public double Max;
        public string Unit;   // "min", "h", "x", "%", "count", "s"
        public bool Info;     // shown in the report but not part of the gate (too noisy to gate on)

        public Target(string id, string label, double min, double max, string unit)
        {
            Id = id; Label = label; Min = min; Max = max; Unit = unit;
        }
    }

    public static class FunTargets
    {
        public static readonly Target[] All =
        {
            new Target("first_upgrade_s",     "첫 업그레이드까지 (적극형)",               0, 30, "s"),
            new Target("first_prestige_min",  "첫 이주까지 (적극형)",                    12, 45, "min"),
            new Target("ending_active_h",     "엔딩 도달 (적극형)",                      5, 16, "h"),
            new Target("ending_casual_h",     "엔딩 도달 (캐주얼)",                      8, 26, "h"),
            new Target("ending_idle_h",       "엔딩 도달 (방치형)",                      10, 48, "h"), // was 12: A11 made hands-off play cost less on purpose; the relative guard below keeps attention worth something
            new Target("ending_idle_vs_active", "엔딩 도달 방치형/적극형 배수",            1.5, 4, "x"),
            new Target("deadair_early_min",   "최장 정체, 첫 1시간 (적극형)",             0, 5, "min"),
            new Target("deadair_mid_min",     "최장 정체, 1~10시간 (적극형)",             0, 8, "min"),
            new Target("glance_rate_h",       "곁눈질 리듬: 볼 가치 있는 순간/시간 (적극형 0.5~6h, 1분 내 묶음)", 10, 25, "count"), // more = nagging a person at work, fewer = forgotten (12-25: 30 -> 25 with the rarer, richer cart: 26 -> 21)
            new Target("glance_quiet_min",    "곁눈질 리듬: 가장 긴 무소식 (캐주얼 0.5~6h, 창 켜둔 동안)", 0, 15, "min"),
            new Target("walls_active",        "15분 이상 막힘 횟수, 10시간 (적극형)",      0, 2, "count"),
            new Target("strategy_gap",        "최적/무작위 진행 비율 (3~6h 평균)",                1.05, 2.5, "x"),
            new Target("idle_vs_active",      "방치형/적극형 진행 비율 @20h",              0.6, 1.0, "x"),
            new Target("pup_value",           "길 잃은 아기 쥐 구하기의 진행 이득 (3~6h)", 0, 6, "%") { Info = true }, // rare look-up reward: ignoring it must cost little (felt value is the +acorns toast)
            new Target("novelty_gap_min",     "질적 새것 최장 간격, 첫 3시간 (적극형; 각성·새 지역 제외; 목표 15분, 게이트는 퇴행 방지)", 0, 27, "min"), // 12-25: gated so it cannot get worse (21~23 now). The goal stays 15: // G candidate; walls (no new frontier) set the floor ~20-25 min — needs content at walls
            // 12-25: 637 min before trophies and the lap temperaments (nothing new for ten hours after the ending), ~220 now; gated so it cannot slide back
            new Target("novelty_gap_20h_min", "질적 새것 최장 간격, 첫 20시간 (적극형; 엔딩 뒤 포함)", 0, 300, "min"),
            new Target("order_rate_h",        "단골 주문 완료/시간 (적극형 0.5~6h)", 2, 8, "x"),   // 12-25: always something filling at a wall, but not a toast machine
            new Target("order_value",         "단골 주문의 진행 이득 (3~6h)", 0, 8, "%") { Info = true }, // 6 seeds: near seed chaos
            new Target("roster_tag_vs_stars", "식구 편성: 태그 맞추기 / 최고 별 이득 배수 (판당 막힌 스테이지, 16h)", 0.8, 9, "x"), // matching rats to the build mustn't lose (0.8: seed noise)
            new Target("swap_dps_p10",        "식구 교체 직후 파티 DPS 비율 (하위 10%)", 0.8, 9, "x"),            // swapping never throws the run back
            // F3b expedition table (5th/6th seat): worth its ore, no runaway, never starves the other buildings
            new Target("table_value_pct",     "원정 식탁(칸 5·6)의 진행 이득 (6~16h, 짝 시드 24개)", 0.5, 12, "%"),
            new Target("table_village_keep",  "원정 식탁을 지어도 남는 다른 건물 레벨 비율 @12h", 0.9, 1.1, "x"),
            new Target("table_slot6_h",       "여섯째 자리가 열리는 시각 (적극형)", 3, 10, "h"),
            new Target("mini_vs_active",      "미니 모드(2시간마다 패널)/적극형 진행 비율 @20h", 0.5, 1.0, "x") { Info = true }, // hands-off cost; 5 seeds of chaos
            new Target("class_min_impact",    "영웅 1명 제외 시 최소 진행 감소 (3~6h)",        8, 80, "%"),
            new Target("gear_impact",         "장비 없이 플레이 시 진행 감소 (3~6h)",          15, 85, "%"),
            // 12-27 gear as moments (gear-share-plan): before stars 0.17 / 0.4 / 0.07 an hour and 4.2 h without one. The caps: not a toast machine
            new Target("gear_upgrades_h",     "의미 있는 장비 업그레이드/시간, 3h~엔딩 (적극형)", 0.6, 6, "x") { Info = true },
            new Target("gear_upgrades_idle_h", "의미 있는 장비 업그레이드/시간, 3h~엔딩 (방치형)", 0.5, 6, "x") { Info = true },
            new Target("gear_upgrades_post_h", "의미 있는 장비 업그레이드/시간, 엔딩 뒤 10h (적극형)", 0.4, 6, "x") { Info = true },
            new Target("gear_drought_h",      "장비 업그레이드 가장 긴 가뭄, 1h~엔딩 (캐주얼)", 0, 3.0, "h") { Info = true },
            new Target("gear_room_slots",     "더 나은 것이 나올 여지가 남은 칸 @엔딩+5h (적극형)", 6, 18, "count") { Info = true },
            new Target("cart_value",          "치즈 수레 클릭의 진행 이득 (3~6h)",          3, 30, "%"),
            new Target("skill_value",         "액티브 스킬 사용의 진행 이득 (0.5~2h, 자동 시전 전)", 2, 25, "%") { Info = true }, // after auto-cast (6th migration) both personas cast; ~5-7% early, still near seed chaos
            new Target("run_length_min",      "이주 간격 중앙값, 첫 10시간 (적극형)",        10, 70, "min"),
            new Target("prestige_payoff",     "이전 기록을 넘은 이주 비율, 첫 10시간",        0.5, 1.0, "x"),
            new Target("early_events",        "첫 5분 동안 의미 있는 이벤트 수",            12, 400, "count"),
            new Target("reclimb_fraction",    "최고 기록 절반 아래에서 보낸 시간 비율 (10h)",  0, 0.35, "x"),
            new Target("zone_gap_active_h",   "엔딩 전 최고 지역 갱신 최대 간격 (적극형)",    0, 1.5, "h"),
            new Target("zone_gap_casual_h",   "엔딩 전 최고 지역 갱신 최대 간격 (캐주얼)",    0, 3.0, "h"),
            new Target("fails_per_hour",      "실패(전멸+보스 실패) 시간당 횟수, 첫 10시간 (적극형)",     0, 20, "count"),
            // 12-25: 9 % before (a boss was one stage in ten and no harder than the rest); deeper bosses carry more hp now
            new Target("boss_wall_share",     "실패 중 보스에서 막힌 비율 (시간 초과+보스전 전멸, 적극형)",   0.2, 0.7, "ratio"),
            // 12-25 (DES-01): was 50+ % before the teahouse could spend for you — a hands-off game that traps you for keeping your hands off
            new Target("untended_cost",       "마을·재능 탭을 한 번도 안 열 때의 진행 손실 (적극형, 4·8h 평균)", 0, 10, "%"),
            new Target("ending_spread",       "시드별 엔딩 시간 편차 (최대/최소, 적극형)",     1.0, 1.6, "x"),
            new Target("biome_wall",          "가장 오래 걸린 바이옴 / 중앙값 (적극형)",       1.0, 3.0, "x"),
            new Target("tradition_balance",   "전통 선택 경로 간 진행 비율 (전부 A / 전부 B, 10h)", 0.8, 1.25, "x") { Info = true },
            new Target("tradition_value",     "전통을 고른 쪽 / 안 고른 쪽 진행 비율 (3~6h)",   1.02, 1.6, "x") { Info = true },
            new Target("post_ending_zones",   "엔딩 후 10시간 추가 진행 지역 수 (적극형)",   3, 60, "count"),
        };
    }
}
