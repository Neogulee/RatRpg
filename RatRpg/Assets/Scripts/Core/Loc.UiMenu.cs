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
            Add("chest_sub", "한 장을 고르세요", "Pick one card");
            Add("chest_left", "남은 상자 {0}", "{0} more waiting");
            Add("chest_later", "나중에", "Later");
            Add("chest_pick", "이걸로!", "Take it!");
            Add("chest_recruit", "데려오기", "Bring along");
            Add("chest_rest_ore", "고르지 않은 카드는 광석이 돼요 (+{0} 이상)", "Skipped cards melt into ore (+{0} or more)");
            Add("chest_who", "누가 낄까요?", "Who wears it?");
            Add("chest_bag", "가방", "Bag");
            Add("chest_bag_tip", "끼우지 않고 가방에 넣어요", "Keep it in the bag, unworn");
            Add("chest_keep_tag", "모으는 중", "Your build");
            Add("chest_new_tier", "새 단계!", "New tier!");
            Add("chest_tag_change", "{0} {1}→{2}", "{0} {1}→{2}");
            Add("chest_tier_on", "켜짐 {0}", "On: {0}");
            Add("chest_party_tags", "원정대 태그", "Party tags");
            Add("chest_no_tags", "아직 없음 — 첫 키워드가 빌드 방향을 정해요", "none yet — your first keyword sets the direction");
            Add("chest_to_bag", "가방으로 가요 (나중에 장비 탭에서 끼울 수 있어요)", "Goes to the bag (wear it later from the Gear tab)");
            Add("chest_member_kind", "새 식구", "New member");
            Add("chest_member_joins", "굴 식구로 들어와요 (원정대 편성은 원정대 탭에서)", "Joins the burrow (pick the expedition in the Party tab)");
            Add("chest_member_tag", "{0} 태그 +1 (원정대에 들면)", "{0} tag +1 (while on the expedition)");
            Add("chest_ground_tip", "보스 상자 {0}개 — 눌러서 열기\n{1}개가 넘으면 가장 오래된 상자가 저절로 열려요", "{0} boss chest(s) — click to open\nPast {1}, the oldest opens itself");
            Add("chest_ground_open_tip", "열어 둔 상자 — 눌러서 카드 고르기", "An opened chest — click to pick a card");
            Add("chest_toast_first", "보스 상자! 게시판 아래 상자를 눌러 열어요", "A boss chest! Click it under the notice board");
            Add("chest_toast_full", "상자 {0}개 가득 — 다음 상자가 오면 가장 오래된 게 저절로 열려요", "{0} chests waiting — the next one opens the oldest by itself");
            Add("chest_toast_auto", "상자가 넘쳐 저절로 열렸어요 — 가장 좋은 카드를 챙겼어요", "A chest overflowed and opened itself — the best card was taken");
            Add("chest_toast_picked", "{0} → {1}", "{0} → {1}");
            Add("chest_toast_member", "{0}이(가) 굴 식구가 됐어요!", "{0} joined the burrow!");
            Add("synergy_toast", "{0} 시너지 {1}단계 — {2}", "{0} synergy tier {1} — {2}");
        }
    }
}
