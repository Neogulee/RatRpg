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

            // F2: pups, the notice board, notices, releasing
            Add("roster_pups", "아기 쥐 {0} 자라는 중 {1}", "{0} pup(s) growing {1}");
            Add("roster_pups_tip", "구출한 아기 쥐는 시간이 지나면 굴 식구로 자라요. 가장 먼저 온 아기가 {0} 자랐어요.", "Rescued pups grow into burrow rats over time. The oldest one is {0} grown.");
            Add("roster_board", "게시판", "Notice board");
            Add("roster_board_n", "게시판 {0}", "Board {0}");
            Add("roster_board_locked_tip", "첫 이주 뒤에 캠프 게시판이 열려요: 도토리로 새 식구를 데려와요.", "The camp notice board opens after your first migration: hire new rats with acorns.");
            Add("roster_board_tip", "캠프 게시판: 직업이 다른 새 얼굴을 도토리로 데려와요.", "Camp notice board: hire new faces of different classes with acorns.");
            Add("roster_board_title", "캠프 게시판: 굴을 찾는 쥐들", "Camp notice board: rats looking for a burrow");
            Add("roster_board_next", "새 얼굴까지 {0}", "New faces in {0}");
            Add("roster_board_hire", "데려오기", "Hire");
            Add("roster_board_short", "도토리 부족", "Not enough acorns");
            Add("roster_board_no_room", "굴이 가득", "Burrow full");
            Add("roster_board_cost", "도토리 {0}", "{0} acorns");
            Add("roster_board_acorns", "가진 도토리 {0} · 데려온 쥐는 레벨 없이 굴에서 쉬어요(바꾸기로 원정에 보내요)", "Acorns: {0} · hired rats rest in the burrow untrained (send them with Swap)");
            Add("roster_board_full", "굴이 가득 찼어요 ({0}/{1}) — 바꾸기 목록에서 쉬는 식구를 내보내면 자리가 나요", "The burrow is full ({0}/{1}) — release a resting rat from a Swap list to make room");
            Add("roster_board_empty", "모두 데려왔어요. 새 얼굴을 기다려요.", "Everyone's hired. New faces will come.");
            Add("roster_toast_pup", "아기 쥐가 자라 굴 식구가 됐어요: {0}", "A pup grew up and joined the burrow: {0}");
            Add("roster_toast_join", "새 식구: {0}", "New rat in the burrow: {0}");
            Add("roster_toast_board", "캠프 게시판에 새 얼굴 {0}", "{0} new faces on the camp notice board");
            Add("roster_toast_full", "굴이 가득 차서 새 식구 대신 도토리 +{0} (쉬는 식구를 내보내면 자리가 나요)", "The burrow is full: +{0} acorns instead of a new rat (release a resting rat to make room)");
            Add("roster_release", "내보내기", "Release");
            Add("roster_release_title", "식구 내보내기", "Release a rat");
            Add("roster_release_body", "{0}\n굴을 떠나면 다시 돌아오지 않아요.", "{0}\nOnce gone, it won't come back.");
        }
    }
}
