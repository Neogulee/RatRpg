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
            Add("set_strip_length", "띠 길이: {0}%", "Strip length: {0}%");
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
            Add("synergy_toast", "{0} 시너지 {1}단계 — {2}", "{0} synergy tier {1} — {2}");
        }
    }
}
