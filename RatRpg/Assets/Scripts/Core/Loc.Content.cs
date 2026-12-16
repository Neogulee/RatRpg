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
            // ---- bestiary: one line of story per species ("enemylore_<key>")
            Add("enemylore_beetle", "등껍질에 햇살을 모아 두는 들판의 문지기. 사실 겁이 많다.", "Meadow gatekeeper that stores sunlight in its shell. Secretly timid.");
            Add("enemylore_slug", "지나간 자리마다 반짝이는 길이 남는다. 따라가고 싶진 않다.", "Leaves a shiny trail wherever it goes. Nobody wants to follow it.");
            Add("enemylore_sparrow", "쥐의 빵부스러기를 노리는 날쌘 도둑. 셋만 모여도 시끄럽다.", "Quick thief of rat crumbs. Three of them make a racket.");
            Add("enemylore_toad_chief", "들판 연못의 주인. 울음 한 번에 개구리 마흔 마리가 모인다.", "Lord of the meadow pond. One croak summons forty frogs.");
            Add("enemylore_shroomling", "만지면 독, 밟으면 더 독. 약초사 모모의 오랜 골칫거리.", "Poison to touch, worse to step on. Momo's oldest nuisance.");
            Add("enemylore_spider", "버섯 갓 사이에 줄을 치고 이슬을 모은다. 이빨에 독이 있다.", "Strings webs between caps to catch dew. Venomous fangs.");
            Add("enemylore_mole_bandit", "굴 파는 솜씨는 도토 못지않다. 훔친 반지를 굴 벽에 걸어둔다.", "Digs as well as Doto. Hangs stolen rings on its burrow walls.");
            Add("enemylore_spider_queen", "숲의 모든 거미줄은 그녀에게 이어진다. 손님을 좋아한다—저녁으로.", "Every web in the grove leads to her. She loves guests—for dinner.");
            Add("enemylore_roach", "하수도에서 가장 오래 살아남은 종족. 불씨만은 무서워한다.", "The sewer's great survivor. Afraid of embers and nothing else.");
            Add("enemylore_sludge", "오래된 기름과 잃어버린 양말이 뭉쳐 생겼다. 질겨서 잘 안 베인다.", "Old grease and lost socks rolled together. Too tough to cut.");
            Add("enemylore_trap_golem", "누군가 낡은 쥐덫을 모아 만든 경비병. 철컥 소리가 나면 피해라.", "A guard built from old mousetraps. Duck when it clicks.");
            Add("enemylore_sewer_croc", "하수도 물길을 다스리는 뱀장어. 단단한 비늘 아래 차가운 눈.", "Eel ruler of the sewer channels. Cold eyes under hard scales.");
            Add("enemylore_cat_soldier", "성문을 지키는 고양이 병사. 낮잠 시간엔 경계가 느슨하다.", "Guards the castle gate. Rather less alert around nap time.");
            Add("enemylore_cat_archer", "높은 창틀에 앉아 다친 쥐부터 노린다. 화살 끝에 깃털 장식.", "Perches on high sills and aims for the wounded. Feathered arrows.");
            Add("enemylore_furball", "털뭉치가 어느 날 스스로 굴러다니기 시작했다. 이유는 모른다.", "Hairballs that one day started rolling on their own. No one knows why.");
            Add("enemylore_cat_captain", "고양이 기사단을 이끄는 흰 기사. 쥐에게 진 적이 없다—아직은.", "White knight of the cat order. Never lost to a mouse—yet.");
            Add("enemylore_bat", "탑 그늘에 거꾸로 매달린 정찰병. 약한 자를 먼저 문다.", "Tower scout that hangs upside down. Bites the weakest first.");
            Add("enemylore_snake", "탑 계단 틈에 숨어 산다. 독니에 물리면 오래 욱신거린다.", "Hides in cracks of the tower stairs. Its bite aches for a long time.");
            Add("enemylore_owl_sage", "깃털 보호막으로 동료를 감싼다. 밤마다 별을 센다.", "Wraps its allies in feather shields. Counts the stars every night.");
            Add("enemylore_great_owl", "부엉이 탑 꼭대기의 주인. 오래전부터 굴을 내려다보고 있었다.", "Master of the Owl Tower's peak. It has watched the burrow for ages.");

            // ---- hats for reaching each lap after the ending
            Add("hat_laurel", "고대의 월계관", "Ancient Laurel");
            Add("hat_horns", "전설의 뿔투구", "Legend's Horned Helm");
            Add("hat_tiara", "신화의 별관", "Mythic Star Tiara");

            Add("quip_boss_meet_great_owl", "드디어 꼭대기다!|굴의 평화를 위해!", "The top at last!|For the burrow!");
        }
    }
}
