namespace RatRpg.Core
{
    // Strings owned by the content, art & text stream (quips, achievements, hats, enemies). Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddContent()
        {
            // ---- idle mutterings: biome x hero (BattleView.Quips picks "quip_idle_<biome>_<hero>" half the time, else "quip_idle_<biome>")
            Add("quip_idle_meadow_digger", "땅이 폭신폭신해|여기 굴 파고 싶다|흙이 좋아", "Lovely soft soil|Could dig a home here|Good dirt");
            Add("quip_idle_meadow_slinger", "참새 떼 조준 완료|바람이 딱 좋아", "Sparrows in my sights|Perfect wind");
            Add("quip_idle_meadow_herbalist", "민들레 따 갈게|여긴 약초 천국이야", "Picking dandelions|Herbs everywhere!");
            Add("quip_idle_meadow_embermage", "풀밭에선 불 조심…|불꽃 작게, 작게", "Careful, dry grass…|Small flames, small");
            Add("quip_idle_mushroom_digger", "버섯 뿌리 단단하네|발밑 미끄러워", "Tough roots here|Slippery underfoot");
            Add("quip_idle_mushroom_slinger", "갓 위에서 쏘면 딱|포자 때문에 눈 따가워", "Nice perch, that cap|Spores in my eyes");
            Add("quip_idle_mushroom_herbalist", "이건 약, 저건 독|아무거나 먹지 마!", "This heals, that kills|Don't eat anything!");
            Add("quip_idle_mushroom_embermage", "축축해서 불이 안 붙어|구운 버섯 먹을래?", "Too damp to burn|Grilled mushroom?");
            Add("quip_idle_sewer_digger", "벽 너머가 다 굴이야|어릴 때 여기 살았지", "Tunnels behind every wall|I grew up down here");
            Add("quip_idle_sewer_slinger", "메아리 때문에 헷갈려|어둠 속에 눈이…", "Echoes mess up my aim|Eyes in the dark…");
            Add("quip_idle_sewer_herbalist", "손 씻고 다니자|상처 덧나면 안 돼", "Wash your paws|Keep those cuts clean");
            Add("quip_idle_sewer_embermage", "횃불은 내가 할게|가스 냄새… 조심!", "I'll be the torch|Smells like gas… careful");
            Add("quip_idle_catcastle_digger", "카펫 밑으로 파자|성벽 두껍다…", "Let's dig under the rug|Thick walls…");
            Add("quip_idle_catcastle_slinger", "궁수 위치 확인|높은 곳은 저쪽", "Archers spotted|High ground's that way");
            Add("quip_idle_catcastle_herbalist", "고양이 털 알레르기…|에취!", "Allergic to cat hair…|Achoo!");
            Add("quip_idle_catcastle_embermage", "커튼이 잘 타겠다|수염 그을릴 각오해", "Curtains look flammable|Singed whiskers ahead");
            Add("quip_idle_owltower_digger", "계단이 끝이 없어|높은 데 무서워…", "So many stairs|I don't like heights…");
            Add("quip_idle_owltower_slinger", "위로 쏘기 힘들어|깃털 하나 득템!", "Shooting upward is hard|Got a feather!");
            Add("quip_idle_owltower_herbalist", "숨 고르고 올라가자|다들 물 마셔", "Catch your breath|Everyone, drink water");
            Add("quip_idle_owltower_embermage", "깃털은 잘 타지…|꼭대기에 불 밝히자", "Feathers burn nicely…|Let's light the top");

            // ---- named bosses speak when they first show up in a zone ("bossline_<boss key>"), then a rat answers
            Add("bossline_toad_chief", "개굴! 내 연못이다!|꼬마 쥐들이군, 개굴", "Croak! My pond!|Little mice… croak");
            Add("bossline_spider_queen", "내 거미줄에 어서 와|얘들아, 손님이다", "Welcome to my web|Children, guests!");
            Add("bossline_sewer_croc", "쉬이… 여긴 내 물길|미끄러져 들어와", "Hsss… my waters|Slither on in");
            Add("bossline_cat_captain", "쥐 따위가 감히!|기사단, 진형 갖춰라!", "Mice? In my castle?|Knights, form up!");
            Add("bossline_great_owl", "부엉… 여기까지 왔나|꼭대기는 내 것이다", "Hoo… you came this far|The top is mine");
            Add("quip_boss_meet", "물러서지 마!|다 같이 간다!|겁 안 나!", "Stand firm!|All together!|Not scared!");
            Add("quip_boss_meet_toad_chief", "연못 좀 빌리자!|개굴개굴 시끄러워", "We're borrowing the pond!|Quiet, froggy");
            Add("quip_boss_meet_spider_queen", "거미줄은 질색이야|끈적끈적해…", "I hate webs|Sticky…");
            Add("quip_boss_meet_sewer_croc", "미끄덩한 녀석이다|물에 빠지지 마!", "A slippery one!|Don't fall in!");
            Add("quip_boss_meet_cat_captain", "기사단장이다!|쥐의 용기를 보여줘!", "The captain!|Show 'em mouse courage!");
            // ---- hats for reaching each lap after the ending
            Add("hat_laurel", "고대의 월계관", "Ancient Laurel");
            Add("hat_horns", "전설의 뿔투구", "Legend's Horned Helm");
            Add("hat_tiara", "신화의 별관", "Mythic Star Tiara");

            Add("quip_boss_meet_great_owl", "드디어 꼭대기다!|굴의 평화를 위해!", "The top at last!|For the burrow!");
        }
    }
}
