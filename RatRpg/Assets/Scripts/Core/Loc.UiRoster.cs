namespace RatRpg.Core
{
    // Strings owned by stream B3 (B3 굴 식구 화면). Add new keys here only: Add("key", "한국어", "English");
    // Keys must be unique across all Loc files (a duplicate throws at startup).
    public static partial class Loc
    {
        static partial void AddUiRoster()
        {
            // F1: party tab by member, the swap list
            Add("roster_head", "찻집 식구 {0}/{1} · 쉬는 식구 {2}", "Teahouse {0}/{1} · resting {2}");
            Add("roster_tags", "파티 태그", "Party tags");
            Add("roster_tags_none", "파티 태그 없음", "No party tags yet");
            Add("roster_swap", "바꾸기", "Swap");
            Add("roster_swap_n", "바꾸기 {0}", "Swap {0}");
            Add("roster_swap_hint", "찻집에서 쉬는 같은 직업 식구를 골라 이 칸에 보내요.\n들어오는 식구는 칸의 레벨 그대로 와요.", "Pick a resting rat of this class from the teahouse.\nThe newcomer arrives at the slot's level.");
            Add("roster_pick_title", "{0} 칸: 누구를 보낼까요?", "{0} slot: who goes?");
            Add("roster_pick_empty", "찻집에서 쉬는 {0} 식구가 없어요.\n아기 쥐·게시판·보스 상자로 식구를 모아요.", "No {0} resting in the teahouse.\nPups, the shop board and boss chests bring new rats.");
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
            Add("roster_row_back", "뒷줄", "Back");
            Add("roster_row_front", "앞줄", "Front");
            Add("roster_max", "×최대", "×Max");
            Add("roster_max_tip", "가진 골드로 살 수 있는 만큼 한 번에 올려요 (+{0})", "Buys as many levels as your gold allows (+{0})");
            Add("roster_training", "자동 훈련 중", "Auto-training");
            Add("roster_training_tip", "골드가 모이면 알아서 레벨을 올려요. 누르면 꺼지고 직접 올릴 수 있어요.", "Levels up by itself as gold comes in. Click to turn it off and level by hand.");
            Add("roster_rookie", "새내기", "Rookie");

            // F2: pups, the notice board, notices, releasing
            Add("roster_pups", "아기 쥐 {0} 자라는 중 {1}", "{0} pup(s) growing {1}");
            Add("roster_pups_short", "아기 {0} · {1}", "pups {0} · {1}");
            Add("roster_pups_tip", "구출한 아기 쥐는 시간이 지나면 찻집 식구로 자라요. 가장 먼저 온 아기가 {0} 자랐어요.", "Rescued pups grow into teahouse hands over time. The oldest one is {0} grown.");
            Add("roster_board", "게시판", "Shop board");
            Add("roster_board_n", "게시판 {0}", "Board {0}");
            Add("roster_board_locked_tip", "첫 이주 뒤에 가게 게시판이 열려요: 도토리로 새 식구를 데려와요.", "The shop board opens after your first migration: hire new rats with acorns.");
            Add("roster_board_tip", "가게 게시판: 직업이 다른 새 얼굴을 도토리로 데려와요.", "Shop board: hire new faces of different classes with acorns.");
            Add("roster_board_title", "가게 게시판: 일자리를 찾는 쥐들", "Shop board: rats looking for work");
            Add("roster_board_next", "새 얼굴까지 {0}", "New faces in {0}");
            Add("roster_board_hire", "데려오기", "Hire");
            Add("roster_board_short", "도토리 부족", "Not enough acorns");
            Add("roster_board_no_room", "찻집이 가득", "Teahouse full");
            Add("roster_board_cost", "도토리 {0}", "{0} acorns");
            Add("roster_board_acorns", "가진 도토리 {0} · 데려온 쥐는 레벨 없이 찻집에서 쉬어요(바꾸기로 원정에 보내요)", "Acorns: {0} · hired rats rest in the teahouse untrained (send them with Swap)");
            Add("roster_board_full", "찻집이 가득 찼어요 ({0}/{1}) — 바꾸기 목록에서 쉬는 식구를 내보내면 자리가 나요", "The teahouse is full ({0}/{1}) — release a resting rat from a Swap list to make room");
            Add("roster_board_empty", "모두 데려왔어요. 새 얼굴을 기다려요.", "Everyone's hired. New faces will come.");
            Add("roster_toast_pup", "아기 쥐가 자라 찻집 식구가 됐어요: {0}", "A pup grew up and joined the teahouse: {0}");
            Add("roster_toast_join", "새 식구: {0}", "New rat in the teahouse: {0}");
            Add("roster_toast_board", "가게 게시판에 새 얼굴 {0}", "{0} new faces on the shop board");
            Add("roster_toast_full", "찻집이 가득 차서 새 식구 대신 도토리 +{0} (쉬는 식구를 내보내면 자리가 나요)", "The teahouse is full: +{0} acorns instead of a new rat (release a resting rat to make room)");
            Add("roster_release", "내보내기", "Release");
            Add("roster_release_title", "식구 내보내기", "Release a rat");
            Add("roster_release_body", "{0}\n찻집을 떠나면 다시 돌아오지 않아요.", "{0}\nOnce gone, it won't come back.");

            // F3: front/back row, camp jobs
            Add("roster_row_tip", "누르면 줄을 바꿔요.\n앞줄이 먼저 맞고, 뒷줄은 받는 피해 -20%.\n지킴이가 뒷줄이면 도발이 꺼지고 주는 피해 -20%.\n겁쟁이는 뒷줄에서 받는 피해 -25%.", "Click to change rows.\nThe front row gets hit first; the back row takes 20% less.\nA keeper in the back row stops taunting and deals 20% less.\nTimid rats take 25% less in the back row.");
            Add("roster_camp", "가게 일", "Shop jobs");
            Add("roster_camp_n", "가게 일 {0}", "Jobs {0}");
            Add("roster_camp_tip", "쉬는 식구에게 일을 맡겨요: 광석 캐기·요리·정찰 (일마다 {0}명). 결과는 숫자로만 보여요.", "Give resting rats a job: mining, cooking, scouting ({0} per job). Results show as numbers only.");
            Add("roster_camp_title", "가게 일: 쉬는 식구에게 맡기기", "Shop jobs for resting hands");
            Add("roster_camp_hint", "일마다 {0}명 · 원정에 보내면 일은 끝나요 · 부지런한 쥐는 +50%", "{0} per job · going on the expedition ends the job · diligent rats +50%");
            Add("roster_camp_empty", "찻집에서 쉬는 식구가 없어요. 게시판·아기 쥐로 식구를 모아요.", "Nobody is resting in the teahouse. The shop board and pups bring rats.");
            Add("roster_job_0", "쉬기", "Rest");
            Add("roster_job_1", "광석 캐기", "Mining");
            Add("roster_job_2", "요리", "Cooking");
            Add("roster_job_3", "정찰", "Scouting");
            Add("roster_jobs_1", "광석", "Ore");
            Add("roster_jobs_2", "요리", "Cook");
            Add("roster_jobs_3", "정찰", "Scout");
            Add("roster_job_res_1", "광석 +{0}/시간 · 지금까지 {1}", "Ore +{0}/h · {1} dug so far");
            Add("roster_job_res_2", "원정대 최대 체력 +{0}", "Party max HP +{0}");
            Add("roster_job_res_3", "상자 카드 운 +{0}", "Chest card luck +{0}");
            Add("roster_job_desc_1", "광석이 시간마다 쌓여요(지역이 높을수록 많이). 마을 건물에 써요.", "Ore piles up over time (more in higher zones). Spend it in the village.");
            Add("roster_job_desc_2", "요리 재료로 원정대 최대 체력이 올라요(최대 +{0}).", "Cooking raises the party's max HP (up to +{0}).");
            Add("roster_job_desc_3", "정찰하면 보스 상자 카드가 좋아져요.", "Scouting makes boss chest cards better.");
            Add("roster_job_full", "자리 없음 ({0}/{1})", "Full ({0}/{1})");
            Add("roster_job_count", "{0}/{1}명", "{0}/{1}");
            Add("roster_job_now", "지금: {0}", "Now: {0}");
        }
    }
}
