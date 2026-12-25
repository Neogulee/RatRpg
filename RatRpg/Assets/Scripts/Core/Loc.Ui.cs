namespace RatRpg.Core
{
    // Strings owned by the screens & UX stream. Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddUi()
        {
            Add("set_toasts_all", "알림: 전부", "Notifications: all");
            Add("set_toasts_quiet", "알림: 중요한 것만", "Notifications: important only");
            Add("rec_title", "개인 기록", "Personal records");
            Add("rec_restarts", "(재시작 {0}회 포함)", "(across {0} restarts)");
            Add("rec_none", "—", "—");
            Add("rec_ending", "최단 엔딩", "Fastest ending");
            Add("rec_fastest", "최단 이주 간격", "Fastest migration");
            Add("rec_gain", "최고 이주 배율", "Best migration gain");
            Add("rec_lap", "최고 바퀴", "Best lap");
            Add("rec_lap_0", "첫 바퀴", "First lap");
            Add("rec_lap_1", "고대의 땅", "Ancient lands");
            Add("rec_lap_2", "전설의 땅", "Legendary lands");
            Add("rec_lap_3", "신화의 땅", "Mythic lands");
            Add("rec_lap_4", "세계의 끝", "World's End");
            Add("cmp_vs", "{0} 착용 대비:", "vs {0}'s:");
            Add("cmp_vs_empty", "{0} 빈 칸 대비:", "vs {0}'s empty slot:");
            Add("cmp_same", "차이 없음", "no change");
            Add("cmp_lose_legend", "★ 전설 능력 잃음", "★ loses legendary power");
            Add("cmp_stat_0", "피해", "Dmg");
            Add("cmp_stat_1", "체력", "HP");
            Add("cmp_stat_2", "골드", "Gold");
            Add("cmp_stat_3", "치명타", "Crit");
            Add("cmp_stat_4", "공속", "Speed");
            Add("cmp_stat_5", "흡혈", "Leech");
            Add("tip_cost", "비용 {0} {1} (보유 {2})", "Cost {0} {1} (have {2})");
            Add("tip_short", "{0} 부족", "{0} short");
            Add("cur_acorn", "도토리", "acorns");
            Add("cur_ore", "광석", "ore");
            Add("tip_talent_net", "피해 {0} × 도토리 보너스 {1} = {2}", "Damage {0} × acorn bonus {1} = {2}");
            Add("tip_talent_cost", "대가: 보유 도토리 보너스로 피해 {0}", "Cost: held-acorn bonus, damage {0}");
            Add("tip_gain_gold", "골드 {0}", "Gold {0}");
            Add("tip_gain_hp", "체력 {0}", "HP {0}");
            Add("tip_trad_permanent", "한 번 고르면 바꿀 수 없어요 (이주해도 유지)", "Permanent once chosen (kept through migrations)");
            Add("tip_trad_chosen", "선택한 전통", "Your tradition");
            Add("offline_newzones", "새 지역 +{0}", "New zones +{0}");
            Add("offline_migrated", "이주 {0}번 (x{1} 강해짐, 도토리 +{2}) → 지금 지역 {3}", "Migrated {0}x (x{1} stronger, +{2} acorns), now zone {3}");
            Add("offline_relics", "유물 조각 +{0}", "Relic shards +{0}");
            Add("mini_expand", "◀ 펼치기", "◀ Open");
            Add("mini_fold", "×", "×");
            Add("menu_title", "도토리 찻집", "Acorn Teahouse");
            Add("dock_door", "찻집 들어가기 (메뉴)", "Enter the teahouse (menu)"); // 12-25 [cross:C]: the building is the teapot teahouse (menu_title)
            Add("menu_close_hint", "닫기 (Esc)", "Close (Esc)");
            Add("set_textsize", "글자 크기: {0}", "Text size: {0}");
            Add("set_textsize_hint", "메뉴 창·툴팁·알림 창의 글자 크기 (창도 같이 커져요, 화면 밖으로는 안 나가요)", "Text size in the menu window, tooltips and pop-ups (the window grows with it, never off the screen)");
            Add("textsize_0", "작게", "small");
            Add("textsize_1", "보통", "normal");
            Add("textsize_2", "크게", "large");
            Add("textsize_3", "아주 크게", "extra large");
            Add("levelup_more_hint", "꾹 누르면 계속 · 우클릭은 최대({0})", "Hold to keep going · right-click for max ({0})");
            Add("hat_click_hint", "초상화를 누르면 모자 바꾸기", "Click the portrait to change hats");
            Add("auto_hint", "자동 레벨업: 이 영웅에게도 골드를 쓸지", "Auto level-up: spend gold on this hero too");
            Add("auto_locked_hint", "자동 레벨업은 나중에 열려요", "Auto level-up unlocks later");
            Add("boss_timer_hint", "보스 제한 시간", "Boss time limit");
            Add("push_hint", "켜면 이길 수 있는 만큼 앞 지역으로 나아가요", "When on, the party advances as far as it can win");
            Add("skill_active", "발동 중 {0}초", "Active {0}s");
            Add("skill_cooldown", "다시 쓸 때까지 {0}", "Ready in {0}");
            Add("skill_bubble_0", "돌격 나팔! {1}초간 피해 x{0}", "Rally! Damage x{0} for {1}s");
            Add("skill_bubble_1", "치즈 냄새! {1}초간 골드 x{0}", "Cheese! Gold x{0} for {1}s");
            Add("skill_unlocked_icon", "새 기술: {0}! 원정대 머리 위 아이콘을 눌러요", "New skill: {0}! Click its icon over the party");
            Add("skill_ready", "준비됨 — 눌러서 사용", "Ready: click to use");
            Add("set_sec_window", "창", "Window");
            Add("set_sec_sound", "알림·소리", "Notifications & sound");
            Add("set_sec_display", "화면·언어", "Display & language");
            Add("set_sec_game", "게임", "Game");
            Add("set_sec_data", "데이터", "Data");
            Add("set_bg_music", "다른 창 볼 때 음악: {0}", "Music in the background: {0}");
            Add("set_bg_sfx", "다른 창 볼 때 효과음: {0}", "Sounds in the background: {0}");
            Add("bgmode_0", "그대로", "same");
            Add("bgmode_1", "작게", "quieter");
            Add("bgmode_2", "끄기", "off");
            Add("stat_pups", "아기 쥐 구출 {0}", "Pups rescued {0}");
            Add("size_fullwidth", "화면 너비 띠", "Full-width strip");
            Add("set_transparent", "투명 모드 (바탕화면 보임): {0}", "See-through (desktop shows): {0}");
            Add("set_transparent_hint", "하늘이 사라지고 땅 띠와 캐릭터만 남아요. 빈 곳 클릭은 뒤 창으로 가요", "The sky disappears, leaving the ground strip and the party. Clicks on empty spots go to the window behind");
            Add("win_pin", "항상 위", "Always on top");
            Add("win_minimize", "최소화", "Minimize");
            Add("win_close", "닫기", "Close");
            Add("win_close_title", "게임을 닫을까요?", "Close the game?");
            Add("win_close_body", "진행은 저장돼요. 다음에 켜면 그동안의 시간이 오프라인 진행으로 채워져요.", "Progress is saved. Next time, the time away is filled in as offline progress.");
            Add("win_close_yes", "닫기", "Close");
            Add("set_uizoom", "글자·UI 배율: {0}", "Text & UI zoom: {0}");
            Add("zoom_auto", "자동({0}x)", "auto ({0}x)");
            Add("set_worldzoom", "캐릭터 배율: {0}", "Character zoom: {0}");
            Add("set_worldzoom_hint", "↑/↓ 키(또는 +/−)로도 바꿀 수 있어요. 픽셀이 흐려지지 않게 정수 배율만", "Also ↑/↓ (or +/−). Whole numbers only, so pixels stay crisp");
            Add("set_version", "버전 {0}", "Version {0}");
            Add("cur_gold", "골드", "gold");
            Add("tip_eta", "(지금 수입으로 약 {0})", "(~{0} at current income)");
            Add("tip_hero_gain", "피해 {0}", "Damage {0}");
            Add("tip_hero_awaken", "다음 각성 Lv.{0}까지 {1}레벨, 골드 {2} (각성 피해 {3})", "Awakening at Lv.{0}: {1} levels, {2} gold (damage {3})");
            Add("tip_hero_awakens", "★ 각성! (피해 {0})", "★ Awakens! (damage {0})");
            Add("tip_kills", "처치 {0}", "{0} defeated");
            Add("tip_trad_other", "다른 쪽을 골랐어요", "You chose the other one");
            Add("ending_skip_hint", "누르면 건너뛰기", "Click to skip");
            Add("guide_party", "골드가 모이면 여기서 레벨업!", "Spend gold here to level up!");
            Add("hats_unlocked_many", "새 모자 {0}개: {1}! (원정대 초상화를 클릭)", "{0} new hats: {1}! (click a party portrait)");
            Add("toast_and_more", "외 {0}개", "+{0} more");
        }
    }
}
