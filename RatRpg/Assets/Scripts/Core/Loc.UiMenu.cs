namespace RatRpg.Core
{
    // Strings owned by stream B2 (B2 메뉴·보따리 화면). Add new keys here only: Add("key", "한국어", "English");
    // Keys must be unique across all Loc files (a duplicate throws at startup).
    public static partial class Loc
    {
        static partial void AddUiMenu()
        {
            // L1 boss chest: the chest under the notice board and the pick-one-of-three pop-up
            Add("chest_title", "보스 상자", "Boss Chest");
            Add("chest_bag", "가방", "Bag");
            Add("chest_toast_picked", "{0} → {1}", "{0} → {1}");
            Add("chest_toast_member", "{0}이(가) 굴 식구가 됐어요!", "{0} joined the burrow!");
            Add("gear_synergy_none", "키워드 없음 — 보스 상자가 키워드 장비를 채워 줘요", "No keywords yet — boss chests bring keyword gear");
            Add("gear_synergy_more", "({0}개 더)", "({0} more)");
            Add("synergy_toast", "{0} 시너지 {1}단계 — {2}", "{0} synergy tier {1} — {2}");
        }
    }
}
