namespace RatRpg.Core
{
    // Strings owned by stream B3 (B3 굴 식구 화면). Add new keys here only: Add("key", "한국어", "English");
    // Keys must be unique across all Loc files (a duplicate throws at startup).
    public static partial class Loc
    {
        static partial void AddUiRoster()
        {
            // F1: party tab by member, the swap list
            Add("roster_head", "굴 식구 {0}/{1} · 쉬는 식구 {2}", "Burrow {0}/{1} · resting {2}");
            Add("roster_tags", "파티 태그", "Party tags");
            Add("roster_tags_none", "파티 태그 없음", "No party tags yet");
            Add("roster_swap", "바꾸기", "Swap");
            Add("roster_swap_n", "바꾸기 {0}", "Swap {0}");
            Add("roster_swap_hint", "굴에서 같은 직업 식구를 골라 이 칸에 보내요.\n들어오는 식구는 칸의 레벨 그대로 와요.", "Pick a rat of this class from the burrow.\nThe newcomer arrives at the slot's level.");
            Add("roster_pick_title", "{0} 칸: 누구를 보낼까요?", "{0} slot: who goes?");
            Add("roster_pick_empty", "굴에서 쉬는 {0} 식구가 없어요.\n아기 쥐·게시판·보스 상자로 식구를 모아요.", "No {0} resting in the burrow.\nPups, the notice board and boss chests bring new rats.");
            Add("roster_on_trip", "원정 중", "On the expedition");
            Add("roster_send", "보내기", "Send");
            Add("roster_arrive", "합류하면 Lv.{0}", "Joins at Lv.{0}");
            Add("roster_merge", "합치기", "Merge");
            Add("roster_merge_hint", "같은 직업·같은 별 둘이 하나로 → 별 +1.\n원정 중인 식구가 남고, 버릇·태그가 없으면 받아 와요.", "Two of the same class and stars become one with a star more.\nThe one on the expedition stays and takes the other's quirk or tag if it has none.");
            Add("roster_close", "닫기", "Close");
            Add("roster_stars_tip", "별 {0}개: 기본 능력 x{1}", "{0} stars: base power x{1}");
            Add("roster_no_quirk", "버릇 없음", "No quirk");
            Add("roster_tag_delta", "{0} {1}→{2}", "{0} {1}→{2}");
            Add("roster_merged", "{0}: 별 {1}개가 됐어요!", "{0} is now {1}★!");
            Add("roster_row_back", "뒷줄", "Back row");
            Add("roster_row_front", "앞줄", "Front row");
            Add("roster_rookie", "새내기", "Rookie");
        }
    }
}
