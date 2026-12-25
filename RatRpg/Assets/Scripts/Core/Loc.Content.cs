namespace RatRpg.Core
{
    // Strings owned by the content, art & text stream (quips, achievements, hats, enemies). Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        /// <summary>Short flavour title of an achievement ("첫 발걸음"), or null if it has none.</summary>
        public static string AchievementTitle(AchievementDef a)
        {
            string k = "achtitle_" + a.Id;
            return Has(k) ? Get(k) : null;
        }

        /// <summary>Title and condition together: "첫 발걸음 · 지역 2 도달" (just the condition if there is no title).</summary>
        public static string AchievementFull(AchievementDef a)
        {
            string t = AchievementTitle(a);
            return t == null ? AchievementName(a) : t + " · " + AchievementName(a);
        }

        public static string AchievementFull(string id)
        {
            foreach (var a in AchievementDef.All) if (a.Id == id) return AchievementFull(a);
            return id;
        }

        static partial void AddContent()
        {
            // ---- idle mutterings: biome x hero (BattleView.Quips picks "quip_idle_<biome>_<hero>" half the time, else "quip_idle_<biome>")
            Add("quip_idle_meadow_digger", "소풍 가기 좋은 날|꽃차 재료가 많네|쟁반 반짝반짝", "Picnic weather|So many tea flowers|My tray is spotless");
            Add("quip_idle_meadow_slinger", "참새 떼 조준 완료|바람이 딱 좋아|오늘 배달은 들판까지", "Sparrows in my sights|Perfect wind|Today's route: the meadow");
            Add("quip_idle_meadow_herbalist", "민들레 따 갈게|여긴 약초 천국이야|민들레차 어때?", "Picking dandelions|Herbs everywhere!|Dandelion tea, anyone?");
            Add("quip_idle_meadow_embermage", "풀밭에선 불 조심…|불꽃 작게, 작게|찻물 끓일 만큼만", "Careful, dry grass…|Small flames, small|Just enough to boil tea");
            Add("quip_idle_mushroom_digger", "버섯차도 팔아 볼까|발밑 미끄러워", "Mushroom tea, maybe?|Slippery underfoot");
            Add("quip_idle_mushroom_slinger", "갓 위에서 쏘면 딱|포자 때문에 눈 따가워", "Nice perch, that cap|Spores in my eyes");
            Add("quip_idle_mushroom_herbalist", "이건 약, 저건 독|아무거나 먹지 마!", "This heals, that kills|Don't eat anything!");
            Add("quip_idle_mushroom_embermage", "축축해서 불이 안 붙어|구운 버섯 먹을래?", "Too damp to burn|Grilled mushroom?");
            Add("quip_idle_sewer_digger", "찻잔 씻을 물은 아니네|옷에 냄새 배겠어", "Not for washing cups|This smell will stick");
            Add("quip_idle_sewer_slinger", "메아리 때문에 헷갈려|어둠 속에 눈이…|주소가… 하수도 3번지?", "Echoes mess up my aim|Eyes in the dark…|Address… 3 Sewer Lane?");
            Add("quip_idle_sewer_herbalist", "손 씻고 다니자|상처 덧나면 안 돼", "Wash your paws|Keep those cuts clean");
            Add("quip_idle_sewer_embermage", "횃불은 내가 할게|가스 냄새… 조심!", "I'll be the torch|Smells like gas… careful");
            Add("quip_idle_catcastle_digger", "쟁반 뒤로 숨어|성벽 두껍다…", "Hide behind my tray|Thick walls…");
            Add("quip_idle_catcastle_slinger", "궁수 위치 확인|높은 곳은 저쪽|고양이 성엔 배달 안 해", "Archers spotted|High ground's that way|We don't deliver to cats");
            Add("quip_idle_catcastle_herbalist", "고양이 털 알레르기…|에취!", "Allergic to cat hair…|Achoo!");
            Add("quip_idle_catcastle_embermage", "커튼이 잘 타겠다|수염 그을릴 각오해", "Curtains look flammable|Singed whiskers ahead");
            Add("quip_idle_owltower_digger", "계단이 끝이 없어|높은 데 무서워…", "So many stairs|I don't like heights…");
            Add("quip_idle_owltower_slinger", "위로 쏘기 힘들어|깃털 하나 득템!|꼭대기 배달은 추가 요금", "Shooting upward is hard|Got a feather!|Top floor costs extra");
            Add("quip_idle_owltower_herbalist", "숨 고르고 올라가자|다들 물 마셔|보온병에 차 담아 왔어", "Catch your breath|Everyone, drink water|I brought a flask of tea");
            Add("quip_idle_owltower_embermage", "깃털은 잘 타지…|꼭대기에 불 밝히자|화덕보다 뜨겁게 간다", "Feathers burn nicely…|Let's light the top|Hotter than my oven");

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
            Add("enemylore_sparrow", "찻집 과자 부스러기를 노리는 날쌘 도둑. 셋만 모여도 시끄럽다.", "Quick thief of teahouse crumbs. Three of them make a racket.");
            Add("enemylore_toad_chief", "들판 연못의 주인. 울음 한 번에 개구리 마흔 마리가 모인다.", "Lord of the meadow pond. One croak summons forty frogs.");
            Add("enemylore_shroomling", "만지면 독, 밟으면 더 독. 약초사 모모의 오랜 골칫거리.", "Poison to touch, worse to step on. Momo's oldest nuisance.");
            Add("enemylore_spider", "버섯 갓 사이에 줄을 치고 이슬을 모은다. 이빨에 독이 있다.", "Strings webs between caps to catch dew. Venomous fangs.");
            Add("enemylore_mole_bandit", "찻집 은수저를 노리는 땅속 도둑. 훔친 반지는 제 방 벽에 걸어둔다.", "Eyes the teahouse silver. Hangs stolen rings on its den walls.");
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
            Add("enemylore_great_owl", "부엉이 탑 꼭대기의 주인. 오래전부터 다락방 창을 노려보고 있었다.", "Master of the Owl Tower's peak. It has eyed the attic window for ages.");

            // ---- achievement titles (flavour; the condition text stays in Loc.AchievementName)
            Add("achtitle_zone_2", "첫 발걸음", "First Steps");
            Add("achtitle_zone_5", "들판 산책", "Meadow Stroll");
            Add("achtitle_zone_10", "들판 끝자락", "Meadow's Edge");
            Add("achtitle_zone_15", "포자 냄새", "Smell of Spores");
            Add("achtitle_zone_20", "숲 깊숙이", "Deep in the Grove");
            Add("achtitle_zone_25", "지하로", "Going Under");
            Add("achtitle_zone_30", "하수도 탐험가", "Sewer Explorer");
            Add("achtitle_zone_40", "고양이 발자국", "Paw Prints");
            Add("achtitle_zone_50", "탑 아래에서", "Foot of the Tower");
            Add("achtitle_zone_60", "꼭대기", "The Summit");
            Add("achtitle_zone_75", "오래된 길 위에", "On Ancient Roads");
            Add("achtitle_zone_100", "백 번째 찻잔", "Hundredth Cup");
            Add("achtitle_zone_150", "머나먼 길", "The Long Road");
            Add("achtitle_zone_200", "전설 너머", "Beyond Legend");
            Add("achtitle_zone_300", "가장 먼 길", "The Farthest Road");
            Add("achtitle_kills_100", "첫 사냥", "First Hunt");
            Add("achtitle_kills_1000", "노련한 앞니", "Seasoned Incisors");
            Add("achtitle_kills_10000", "꼬리 휘날리며", "Tail in the Wind");
            Add("achtitle_kills_100000", "찻집의 수호자", "Teahouse Warden");
            Add("achtitle_kills_1000000", "백만 대군", "A Million Foes");
            Add("achtitle_prestige_1", "첫 이사", "First Move");
            Add("achtitle_prestige_3", "짐 싸기 달인", "Packing Pro");
            Add("achtitle_prestige_5", "철새 쥐", "Migratory Mice");
            Add("achtitle_prestige_10", "다락방 부동산", "Attic Realtor");
            Add("achtitle_prestige_25", "영원한 유목민", "Eternal Nomads");
            Add("achtitle_legend_1", "번쩍!", "Shiny!");
            Add("achtitle_legend_5", "보물 수집가", "Treasure Hoarder");
            Add("achtitle_legend_20", "전설의 창고", "Legendary Larder");
            Add("achtitle_boss_10", "보스 사냥꾼", "Boss Hunter");
            Add("achtitle_boss_50", "왕관 수집", "Crown Collector");
            Add("achtitle_boss_200", "우두머리 조심", "Bosses Beware");
            Add("achtitle_boss_1000", "천 개의 왕관", "A Thousand Crowns");
            Add("achtitle_herolv_25", "첫 각성", "First Awakening");
            Add("achtitle_herolv_50", "단련", "Well Trained");
            Add("achtitle_herolv_100", "백전노장", "Veteran");
            Add("achtitle_herolv_200", "쥐 영웅", "Rodent Hero");
            Add("achtitle_herolv_400", "전설의 쥐", "Legendary Rat");
            Add("achtitle_lap_1", "오래된 길", "Old Roads");
            Add("achtitle_lap_2", "독을 넘어", "Past the Venom");
            Add("achtitle_lap_3", "별빛 아래", "Under Starlight");
            Add("achtitle_lap_4", "노을의 끝", "Sunset's End");
            Add("achtitle_codex_6", "숨은 힘", "Hidden Power");
            Add("achtitle_codex_12", "절반의 전설", "Half a Legend");
            Add("achtitle_codex_24", "완전한 도감", "Complete Codex");
            Add("achtitle_bestiary_10", "관찰 일지", "Field Notes");
            Add("achtitle_bestiary_20", "동물 박사", "Naturalist");
            Add("achtitle_bestiary_30", "황금 사냥꾼", "Gold Chaser"); // 12-25: every kind, the golden runaways included

            // ---- hats for reaching each lap after the ending
            Add("hat_laurel", "고대의 월계관", "Ancient Laurel");
            Add("hat_horns", "전설의 뿔투구", "Legend's Horned Helm");
            Add("hat_tiara", "신화의 별관", "Mythic Star Tiara");

            Add("quip_boss_meet_great_owl", "드디어 꼭대기다!|찻집의 평화를 위해!", "The top at last!|For the teahouse!");

            // ---- teahouse voices (12-25, concept.md): each job speaks as shop staff. A "quip_<event>_<hero key>" line is picked
            //      half the time over the shared "quip_<event>" (BattleView.Quips), so these need no code. Keeper = waitress at the
            //      door, slinger = delivery girl, herbalist = brews the tea, ember mage = keeps the oven.
            Add("quip_hired_digger", "어서 오세요!|도토리 찻집 문 열어요", "Welcome in!|Acorn Teahouse is open!");
            Add("quip_hired_slinger", "배달 왔습니다!|새총도 챙겨 왔어", "Delivery!|Brought my slingshot too");
            Add("quip_hired_herbalist", "차 달일 사람 왔어요|찻잎 따 왔어", "Your tea brewer is here|Fresh leaves, just picked");
            Add("quip_hired_embermage", "화덕은 내게 맡겨|불 지필 사람 왔어", "Leave the oven to me|Need a fire lit?");
            Add("quip_boss_meet_digger", "진상 손님이다!|찻집엔 한 발도 못 들여놔", "A rowdy customer!|Not one step past my door");
            Add("quip_boss_down_digger", "쟁반에 흠집도 없어|영업 방해는 사절!", "Not a dent in my tray|No trouble in my shop!");
            Add("quip_boss_down_herbalist", "다친 데 없지?|이제 차 한 잔 하자", "Anyone hurt?|Now, time for tea");
            Add("quip_boss_fail_herbalist", "따뜻한 차부터 마시자", "Warm tea first");
            Add("quip_boss_fail_embermage", "화력이 모자랐어…", "Not enough heat…");
            Add("quip_cart_digger", "치즈 케이크 재료다!", "Cheesecake supplies!");
            Add("quip_cart_slinger", "저 수레, 내 배달인데!", "Hey, that's my delivery!");
            Add("quip_cart_embermage", "치즈는 구워야 제맛", "Cheese is best toasted");
            Add("quip_new_zone_slinger", "여기도 배달 되나?|지름길 찾았다", "Do we deliver here?|Found a shortcut");

            // ---- more family names (12-25): the list was 16 for a house of 24, so late joiners showed as "#17"; keys continue Loc.Gameplay's rat_name_0..15
            Add("rat_name_16", "감자", "Spud");
            Add("rat_name_17", "꿀떡", "Honey");
            Add("rat_name_18", "토리", "Tori");
            Add("rat_name_19", "모찌", "Mochi");
            Add("rat_name_20", "단추", "Button");
            Add("rat_name_21", "솔방울", "Cone");
            Add("rat_name_22", "이끼", "Moss");
            Add("rat_name_23", "조약돌", "Pebble");
            Add("rat_name_24", "완두", "Pea");
            Add("rat_name_25", "들깨", "Perry");
            Add("rat_name_26", "메밀", "Buck");
            Add("rat_name_27", "살구", "Apri");
            Add("rat_name_28", "오디", "Berry");
            Add("rat_name_29", "호빵", "Bun");
            Add("rat_name_30", "꽈배기", "Twist");
            Add("rat_name_31", "누리", "Nuri");
            Add("rat_name_32", "달래", "Chive");
            Add("rat_name_33", "냉이", "Cress");
            Add("rat_name_34", "고사리", "Fern");
            Add("rat_name_35", "도라지", "Bloom");
            Add("rat_name_36", "은행", "Ginkgo");
            Add("rat_name_37", "대추", "Jujube");
            Add("rat_name_38", "곶감", "Plum");
            Add("rat_name_39", "약과", "Cookie");
            Add("rat_name_40", "인절미", "Mallow");
            Add("rat_name_41", "찹쌀", "Sticky");
            Add("rat_name_42", "팥알", "Adzuki");
            Add("rat_name_43", "옥수수", "Corny");
            Add("rat_name_44", "귀리", "Oat");
            Add("rat_name_45", "수염", "Whisker");
            Add("rat_name_46", "솜털", "Downy");
            Add("rat_name_47", "콩고물", "Crumb");
            // teahouse names (12-25): things off the menu; same length limit as above (3 Korean / 8 Latin letters) so the cards keep their width
            Add("rat_name_48", "유자", "Yuja");
            Add("rat_name_49", "계피", "Cinnamon");
            Add("rat_name_50", "박하", "Mint");
            Add("rat_name_51", "말차", "Matcha");
            Add("rat_name_52", "우롱", "Oolong");
            Add("rat_name_53", "생강", "Ginger");
            Add("rat_name_54", "스콘", "Scone");
            Add("rat_name_55", "머핀", "Muffin");
            Add("rat_name_56", "와플", "Waffle");
            Add("rat_name_57", "푸딩", "Pudding");
            Add("rat_name_58", "타르트", "Tart");
            Add("rat_name_59", "각설탕", "Sugar");

            // ---- 12-25: a fourth species per biome and each biome's golden runaway
            Add("enemy_hopper", "메뚜기", "Grasshopper");
            Add("enemy_puffball", "포자 뭉치", "Puffball");
            Add("enemy_piranha", "하수구 물고기", "Drain Fish");
            Add("enemy_empty_armor", "빈 갑옷", "Empty Armour");
            Add("enemy_wisp", "도깨비불", "Wisp");
            Add("enemy_gold_beetle", "황금 풍뎅이", "Golden Beetle");
            Add("enemy_gold_shroom", "황금 버섯", "Golden Shroom");
            Add("enemy_gold_fish", "황금 물고기", "Golden Fish");
            Add("enemy_lucky_cat", "복고양이", "Lucky Cat");
            Add("enemy_gold_bat", "황금 박쥐", "Golden Bat");
            Add("enemylore_hopper", "풀숲에서 튀어나와 걷어찬다. 아프지만 한 방에 눕는다.", "Springs from the grass and kicks. Hits hard, falls fast.");
            Add("enemylore_puffball", "숲 위를 떠다니는 포자 덩어리. 건드리면 독 가루를 뿜는다.", "A ball of spores adrift. Touch it and it puffs poison.");
            Add("enemylore_piranha", "물웅덩이에서 뛰어올라 문다. 이빨은 악어 못지않다.", "Leaps from puddles to bite. Its teeth rival the croc's.");
            Add("enemylore_empty_armor", "성 복도를 혼자 걷는 갑옷. 안에는 아무도 없다.", "Armour that walks the castle halls alone. Nobody is inside.");
            Add("enemylore_wisp", "탑 계단을 떠도는 푸른 불. 앞줄을 지나 뒤를 태운다.", "A blue flame on the tower stairs. Slips past the front line.");
            Add("enemylore_gold_beetle", "들판의 보물. 싸우지 않고 달아나기만 한다.", "The meadow's treasure. It never fights, only runs.");
            Add("enemylore_gold_shroom", "백 년에 한 번 핀다는 버섯. 발이 달렸을 줄이야.", "Sprouts once a century. Nobody mentioned the legs.");
            Add("enemylore_gold_fish", "삼킨 동전이 배 속에서 짤랑거리는 물고기.", "A fish that jingles with the coins it swallowed.");
            Add("enemylore_lucky_cat", "앞발을 흔드는 금빛 고양이. 쥐에게도 복을 줄까?", "A golden cat waving a paw. Does its luck reach rats?");
            Add("enemylore_gold_bat", "보물 더미에서 자는 박쥐. 깨면 곧장 날아간다.", "Sleeps on the tower's hoard. Wakes, and is gone.");
            Add("rare_appeared", "{0}! 달아나기 전에 잡아요", "{0}! Catch it before it runs");
            Add("rare_caught", "{0} 잡았다! 골드 +{1}, 상자 열쇠 +{2}", "Caught the {0}! +{1} gold, +{2} chest keys");
            Add("rare_escaped", "{0}이(가) 달아났어요", "The {0} got away");
            Add("stat_rares", "황금 손님 {0}", "Golden runaways {0}");
            Add("rare_gone", "달아났다…", "Got away...");
            // zone-boss temperaments (12-25): a word in front of "boss", one line the first time it is met
            Add("elite_1", "날쌘", "Swift"); Add("elited_1", "훨씬 자주 때려요", "Hits much more often");
            Add("elite_2", "거대한", "Giant"); Add("elited_2", "크고 질기고, 느리지만 묵직해요", "Bigger and tougher: slow, heavy hits");
            Add("elite_3", "부르는", "Calling"); Add("elited_3", "싸우는 내내 부하를 불러요", "Keeps calling helpers");
            Add("elite_4", "가시 돋친", "Thorned"); Add("elited_4", "때린 영웅이 가시에 찔려요", "Pricks every hero who hits it");
            Add("elite_5", "아무는", "Mending"); Add("elited_5", "싸우는 동안 상처가 아물어요", "Its wounds close while it fights");
            Add("elite_6", "방패 두른", "Warded"); Add("elited_6", "방패를 거듭 둘러요", "Raises a shield again and again");
            Add("elite_7", "갈라지는", "Splitting"); Add("elited_7", "체력이 반이 되면 분신이 나와요", "At half health a twin steps out");
            Add("elite_8", "사나운", "Frenzied"); Add("elited_8", "다칠수록 더 빨리 때려요", "The more it bleeds the faster it hits");
            Add("elite_9", "빨아먹는", "Draining"); Add("elited_9", "때릴 때마다 상처가 아물어요", "Every hit it lands closes its wounds");
            Add("elite_10", "끈질긴", "Stubborn"); Add("elited_10", "쓰러져도 한 번은 다시 일어나요", "Falls, and gets up once");
            Add("elite_split", "갈라졌다!", "It split!"); Add("elite_stood", "아직 안 끝났다!", "Not done yet!");
            Add("elite_new", "새 보스 기질 — {0}: {1}", "A new boss temperament — {0}: {1}");
            Add("elite_boss", "{0} 보스", "{0} boss");
            Add("stat_elites", "보스 기질 {0}/{1}", "Boss temperaments {0}/{1}");
            // boss trophies (12-25): a keepsake from each biome's named boss, better each lap ({0} = today's number)
            Add("trophy_0", "두꺼비 북", "Toad Drum"); Add("trophyd_0", "원정대 최대 체력 +{0}%", "Party max HP +{0}%");
            Add("trophy_1", "여왕의 실타래", "Queen's Silk"); Add("trophyd_1", "독 피해 -{0}%", "Poison hurts {0}% less");
            Add("trophy_2", "악어 이빨", "Croc Tooth"); Add("trophyd_2", "갑옷 두른 적에게 피해 +{0}%", "+{0}% damage to armored enemies");
            Add("trophy_3", "대장의 방울", "Captain's Bell"); Add("trophyd_3", "뒷줄을 노리는 적의 피해 -{0}%", "Back-row hunters hit {0}% softer");
            Add("trophy_4", "부엉이 깃털", "Owl Feather"); Add("trophyd_4", "보스 제한 시간 +{0}초", "+{0} s on every boss's clock");
            Add("trophy_gained", "전리품! {0} {1} — {2}", "Trophy! {0} {1} — {2}");
            Add("trophy_title", "전리품 {0}/{1}", "Trophies {0}/{1}");
            Add("trophy_next", "다음: 지역 {0}의 {1}", "Next: {1} in zone {0}");
            Add("trophy_all", "모두 모았어요", "All collected");
            Add("trophy_locked", "아직 없음 — 지역 {0}의 {1}를 꺾으면 얻어요", "Not yet — beat {1} in zone {0}");
            Add("trophy_better", "지역 {0}에서 {1}: {2}", "Zone {0} makes it {1}: {2}");
        }
    }
}
