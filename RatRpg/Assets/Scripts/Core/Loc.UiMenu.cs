namespace RatRpg.Core
{
    // Strings owned by stream B2 (B2 메뉴·보따리 화면). Add new keys here only: Add("key", "한국어", "English");
    // Keys must be unique across all Loc files (a duplicate throws at startup).
    public static partial class Loc
    {
        static partial void AddUiMenu()
        {
            // L1 boss chest: the chest under the notice board and the pick-one-of-three pop-up
            // 12-25 playtest P4 / P1: window and sound switches that had code but no button
            Add("set_ambience", "환경음 크기: {0}", "Ambience volume: {0}");
            Add("set_ambience_hint", "바람·물소리 같은 바탕 소리. 0이면 꺼져요.", "The wind-and-water bed under the music. 0 turns it off.");
            Add("set_strip_length", "띠 길이: {0}", "Strip length: {0}");
            Add("settings_one_monitor", "모니터가 하나뿐이에요", "Only one monitor found");
            // 12-25 focus tag: the player's own build choice on the gear tab
            Add("gear_focus", "상자 태그", "Chest tag");
            Add("gear_focus_auto", "자동", "Auto");
            Add("gear_focus_tip", "{0}: 보스 상자가 이 태그의 장비를 주고, 자동 장착도 이 태그 키워드를 더 쳐줘요.", "{0}: boss chests bring gear of this tag, and auto-equip values its keywords more.");
            Add("gear_focus_auto_tip", "자동: 지금 원정대에 가장 많은 태그를 따라가요.", "Auto: follows the tag your party has most of.");
            Add("chest_title", "보스 상자", "Boss Chest");
            Add("chest_bag", "가방", "Bag");
            Add("chest_toast_picked", "{0} → {1}", "{0} → {1}");
            Add("chest_toast_member", "{0}이(가) 찻집 식구가 됐어요!", "{0} joined the teahouse!");
            Add("gear_synergy_none", "키워드 없음 — 보스 상자가 키워드 장비를 채워 줘요", "No keywords yet — boss chests bring keyword gear");
            Add("gear_synergy_more", "({0}개 더)", "({0} more)");
            // settings page: one hover line per row (12-25)
            Add("set_size_hint", "창을 어디까지 쓸지: 화면 아래 바, 작은 창, 화면 너비 띠", "How much of the screen the window takes: bottom bar, small window or full-width strip");
            Add("set_ontop_hint", "다른 창에 가려지지 않게 늘 위에 떠 있어요", "Stays above your other windows");
            Add("settings_next_monitor_hint", "누를 때마다 다음 모니터로 옮겨 가요", "Moves to the next monitor each time");
            Add("set_language_hint", "한국어 ↔ English", "한국어 ↔ English");
            Add("set_uizoom_hint", "띠와 메뉴를 통째로 키우거나 줄여요. 자동은 화면 크기에 맞춰요", "Scales the strip and the menu together. Auto follows your screen size");
            Add("set_toasts_hint", "\"중요한 것만\"은 첫 발견·이주·엔딩·막힘 도움말만 보여 줘요", "\"Important only\" keeps first finds, migrations, the ending and hints when stuck");
            Add("set_volume_hint", "공격·동전·알림 소리. 0이면 꺼져요", "Hits, coins and notices. 0 turns them off");
            Add("set_music_hint", "지역마다 다른 배경 음악. 0이면 꺼져요", "The tune of each land. 0 turns it off");
            Add("set_boss_music", "보스전 음악 강화: {0}", "Boss fight drums: {0}");
            Add("set_boss_music_hint", "보스와 싸울 때 드럼과 베이스가 겹쳐요", "Drums and bass join the tune in boss fights");
            Add("set_music_rests", "음악 쉬어 가기: {0}", "Music breaks: {0}");
            Add("set_music_rests_hint", "3분쯤 흐른 뒤 2분 쉬어요. 쉬는 동안 환경음은 계속돼요", "Plays about 3 minutes, then rests for 2. The ambience carries on");
            Add("set_bg_hint", "다른 창에서 일하는 동안의 소리: 그대로, 작게, 끄기", "Sound while you work in another window: same, quieter or off");
            Add("set_keep_hint", "이 등급부터 보관함에 남기고 나머지는 광석으로 바꿔요. 키워드 장비는 늘 남겨요", "Gear of this rarity and up goes to the stash, the rest becomes ore. Keyword gear is always kept");
            Add("set_help_hint", "다섯 쪽짜리 짧은 설명서", "A short guide in five pages");
            Add("set_export_hint", "세이브를 글자로 복사해요. 메모장에 붙여 넣어 보관하세요", "Copies your save as text. Paste it somewhere safe");
            Add("set_import_hint", "복사해 둔 세이브를 불러와요. 바꾸기 전에 한 번 물어봐요", "Loads a copied save. Asks before replacing this one");
            Add("set_reset_hint", "모든 진행을 지워요. 지우기 전에 한 번 물어봐요", "Erases all progress. Asks first");
            Add("set_frame_clear", "투명 모드에서는 창 테두리가 없어요. 투명 모드를 끄면 쓸 수 있어요", "There is no window frame while see-through is on. Turn that off to use this");
            Add("set_numstyle", "숫자 표기: {0}", "Numbers: {0}");
            Add("numstyle_0", "글자 (15.9ae)", "Letters (15.9ae)");
            Add("numstyle_1", "지수 (1.59e28)", "Scientific (1.59e28)");
            Add("numstyle_2", "한국어 단위 (1.59양)", "Korean units");
            Add("set_numstyle_hint", "큰 숫자를 어떻게 줄여 쓸지 골라요", "How big numbers are shortened");
            // why a tab has its dot (UI-21) and what the three amounts are (UI-30)
            Add("badge_hire", "부를 수 있는 영웅: {0}", "Hero to hire: {0}");
            Add("badge_table", "원정 식탁에 자리를 늘릴 광석이 모였어요 ({0})", "Enough ore for another seat at the table ({0})");
            Add("badge_seat", "식탁에 빈자리가 있어요: 쉬는 식구를 보내 주세요", "A seat at the table is empty: send a resting rat");
            Add("badge_board", "게시판에 새 얼굴이 왔어요", "New faces on the board");
            Add("badge_building", "올릴 수 있는 건물 (광석): {0}", "Buildings to upgrade (ore): {0}");
            Add("badge_acorns", "지금 이주하면 도토리 +{0}", "Migrate now for +{0} acorns");
            Add("badge_tradition", "전통을 고를 수 있어요", "A tradition can be chosen");
            Add("badge_talent", "배울 수 있는 재능: {0}", "Talents to learn: {0}");
            Add("res_gold_tip", "골드\n적을 잡으면 나와요\n영웅을 부르고 키우는 데 써요", "Gold\nDropped by enemies\nHires and levels heroes");
            Add("res_ore_tip", "광석\n장비를 분해하거나 땅을 파면 나와요\n마을 건물과 장비 손질에 써요", "Ore\nFrom salvaged gear and digging\nPays for village buildings and gear work");
            Add("res_acorn_tip", "유산 도토리\n이주할 때 얻어요\n갖고 있으면 피해가 늘고, 재능을 배울 수 있어요", "Heirloom acorns\nEarned by migrating\nHeld ones add damage; spend them on talents");
            // gear page as pictures (G4) and upkeep (L3)
            Add("gear_slot_empty", "{0} 칸이 비었어요. 장비를 얻으면 알아서 끼워요", "Empty {0} slot. The next find goes on by itself");
            Add("gear_pick_hint", "장비를 누르면 자세히 보고 손질할 수 있어요", "Click a piece of gear to see it up close and work on it");
            Add("gear_worn_by", "{0} 착용", "worn by {0}");
            Add("gear_reroll", "바꾸기 {0}", "Reroll {0}");
            Add("gear_reroll_tip", "이 옵션을 다른 종류로 바꿔요. 할수록 비싸져요. 광석 {0} (보유 {1})", "Swaps this option for a different kind. Costs more each time. {0} ore (you have {1})");
            Add("gear_equip_tip", "{0}에게 끼우기. 화살표는 전투력 변화예요", "Put it on {0}. The arrow is the change in power");
            Add("gear_refit", "지역 {0}에 맞춤  {1}", "Refit to zone {0}  {1}");
            Add("gear_refit_tip", "장비 수치를 지역 {0}에서 지역 {1} 수준으로 올려요. 키워드와 전설 능력은 그대로예요", "Raises its numbers from zone {0} to zone {1}. Keywords and legendary powers stay");
            Add("gear_refit_heirloom", "가보라서 절반 값이에요", "Half price: it is an heirloom");
            Add("gear_heirloom_set", "가보로 정하기", "Make it the heirloom");
            Add("gear_heirloom_on", "가보예요 · 누르면 취소", "The heirloom · click to undo");
            Add("gear_heirloom_tip", "가보는 이주할 때 녹지 않고 따라와요. 하나만 정할 수 있고, 수치는 지역 1에서 다시 시작해요", "The heirloom comes along when you migrate instead of melting. One piece only; its numbers restart at zone 1");
            Add("gear_heirloom_now", "지금 가보: {0}", "Heirloom now: {0}");
            Add("heirloom_back", "가보가 따라왔어요: {0} → {1}", "The heirloom came along: {0} → {1}");
            Add("heirloom_back_bag", "가보가 따라왔어요: {0} (보관함)", "The heirloom came along: {0} (stash)");
            Add("migrate_heirloom", "가보 {0}은(는) 함께 가요", "The heirloom {0} comes along");
            Add("migrate_heirloom_none", "가보 없음 · 장비 하나를 데려갈 수 있어요", "No heirloom · one piece of gear can come along");
            Add("synergy_toast", "{0} 시너지 {1}단계 — {2}", "{0} synergy tier {1} — {2}");
        }
    }
}
