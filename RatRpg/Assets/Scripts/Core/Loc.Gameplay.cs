namespace RatRpg.Core
{
    // Strings owned by the gameplay / balance stream. Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddGameplay()
        {
            // final lap: each biome echoes one earlier trick (key suffix = (int)BiomeDef.LapEchoTrait(zone))
            // ---- burrow family (F1) — C may grow the name list (rat_name_N) and polish
            Add("member_tag_hint", "이 태그의 대표 키워드를 타고남, 같은 태그 키워드 장비는 효과 x2, 파티 태그 수 +1", "Born with its tag's signature keyword; its keywords of that tag work x2; counts +1 toward the tag");
            Add("member_name_fmt", "{0} {1}", "{1} the {0}");
            Add("class_0", "지킴이", "Keeper");
            Add("class_1", "투석꾼", "Slinger");
            Add("class_2", "약초사", "Herbalist");
            Add("class_3", "불씨술사", "Ember Mage");
            Add("rat_name_0", "찍찍이", "Squeaks");
            Add("rat_name_1", "콩알", "Bean");
            Add("rat_name_2", "호두", "Walnut");
            Add("rat_name_3", "보리", "Barley");
            Add("rat_name_4", "깨순", "Sesame");
            Add("rat_name_5", "밤톨", "Chestnut");
            Add("rat_name_6", "수수", "Millet");
            Add("rat_name_7", "버섯", "Shroom");
            Add("rat_name_8", "털뭉치", "Fluff");
            Add("rat_name_9", "꼬리", "Tails");
            Add("rat_name_10", "송송", "Pip");
            Add("rat_name_11", "도랑", "Ditch");
            Add("rat_name_12", "치치", "Chichi");
            Add("rat_name_13", "누룽지", "Crust");
            Add("rat_name_14", "방울", "Bell");
            Add("rat_name_15", "잣", "Pine");
            Add("trait_0", "평범", "Plain"); Add("traitd_0", "특별한 버릇 없음", "No quirk");
            Add("trait_1", "먹보", "Glutton"); Add("traitd_1", "받는 회복 2배", "Healing received x2");
            Add("trait_2", "호기심", "Curious"); Add("traitd_2", "훈련 비용 -15%", "Training costs 15% less");
            Add("trait_3", "부지런", "Diligent"); Add("traitd_3", "가게 일 +50%", "Shop jobs +50%");
            Add("trait_4", "겁쟁이", "Timid"); Add("traitd_4", "받는 피해 -10% (뒷줄이면 -25%)", "Takes 10% less damage (25% in the back row)");
            Add("trait_5", "용감", "Brave"); Add("traitd_5", "체력이 넉넉하면 피해 +15%", "+15% damage while healthy");
            Add("trait_6", "행운", "Lucky"); Add("traitd_6", "파티에 있으면 장비 운 +", "Better gear luck while in the party");
            Add("trait_7", "고집쟁이", "Stubborn"); Add("traitd_7", "최대 체력 +20%", "+20% max HP");
            Add("trait_8", "날쌘", "Nimble"); Add("traitd_8", "공격 속도 +10%", "+10% attack speed");
            // ---- the expedition table (F3b): each level seats one more rat
            Add("table_name", "원정 식탁", "Expedition Table");
            Add("table_desc", "원정 전에 둘러앉는 식탁. 한 단계마다 원정대 자리가 하나 늘어요", "Where the brigade sits before setting out. Each level seats one more");
            Add("table_max", "자리가 모두 찼어요", "Every seat is set");
            Add("slot_opened", "원정 식탁에 자리가 하나 늘었어요! 쉬는 식구를 앉혀 주세요", "One more seat at the table! Send a resting rat along");
            // ---- keywords & tags (L1) — C may polish the wording
            Add("kw_1", "세 번째 불씨", "Third Spark"); Add("kwd_1", "세 번째 공격마다 불을 붙여요", "Every 3rd attack sets the target burning");
            Add("kw_2", "급소 불꽃", "Crit Flame"); Add("kwd_2", "치명타가 불을 붙여요", "Critical hits set the target burning");
            Add("kw_3", "부싯돌", "Flint"); Add("kwd_3", "처음 때린 적에게 불을 붙여요", "The first hit on each enemy sets it burning");
            Add("kw_4", "치즈 부스러기", "Cheese Crumbs"); Add("kwd_4", "처치하면 가장 다친 동료를 치즈로 치료해요", "Kills toss a crumb that heals the most wounded ally");
            Add("kw_5", "승전 치즈", "Victory Cheese"); Add("kwd_5", "스테이지를 깨면 모두 회복해요", "Clearing a stage heals the whole party");
            Add("kw_6", "비상 치즈", "Emergency Wedge"); Add("kwd_6", "스테이지마다 한 번, 위험하면 크게 회복해요", "Once per stage, falling low eats a big wedge");
            Add("kw_7", "돌 비늘", "Stone Scales"); Add("kwd_7", "맞을 때마다 돌 비늘: 덜 아프고 더 세게(스테이지마다 새로)", "Each hit grows a scale: less hurt, harder hits (resets each stage)");
            Add("kw_8", "밤송이 돌", "Burr Stone"); Add("kwd_8", "맞으면 가시로 되받아쳐요", "Strikes back with spikes when hit");
            Add("kw_9", "돌 방패", "Stone Guard"); Add("kwd_9", "스테이지마다 첫 공격을 막아요", "Blocks the first hit each stage");
            Add("kw_10", "우르르", "Pile On"); Add("kwd_10", "동료가 공격할 때 가끔 같이 때려요", "Sometimes strikes along when an ally attacks");
            Add("kw_11", "찻집 식구", "Teahouse Kin"); Add("kwd_11", "서 있는 동료마다 피해가 늘어요", "More damage for every ally standing");
            Add("kw_12", "찍찍 함성", "Squeak Rally"); Add("kwd_12", "동료가 처치하면 다음 공격이 빨라져요", "An ally's kill speeds up this hero's next attack");
            Add("kw_13", "보스 사냥꾼", "Boss Hunter"); Add("kwd_13", "원정대가 보스에게 주는 피해가 늘어요", "The whole party deals more damage to bosses");
            Add("kw_14", "정예 사냥꾼", "Elite Hunter"); Add("kwd_14", "원정대가 정예와 부하에게 주는 피해가 늘어요", "The whole party deals more damage to elites and minions");
            Add("kw_15", "마지막 한 입", "Last Bite"); Add("kwd_15", "다 잡아가는 적에게 원정대 피해가 늘어요", "The whole party deals more damage to enemies low on health");
            Add("kw_16", "반짝 동전", "Shiny Coin"); Add("kwd_16", "처치해서 골드를 주우면 다음 공격이 세져요", "Gold from a kill powers up the next attack");
            Add("kw_17", "황금 수염", "Golden Whisker"); Add("kwd_17", "이 영웅이 처치하면 골드가 늘어요", "Kills by this hero give more gold");
            Add("kw_18", "광석 코", "Ore Nose"); Add("kwd_18", "이 영웅이 처치하면 가끔 광석이 나와요", "Kills by this hero sometimes give ore");
            // tier lines take their numbers from Balance (KeywordDef.TierText): {0} = effect multiple, {1}.. = percents
            Add("tag_0", "불씨", "Ember");
            Add("tag_0_1", "2: 불씨 효과 x{0}", "2: Ember effects x{0}");
            Add("tag_0_2", "4: 효과 x{0} · 불이 옆 적에게 번져요", "4: Effects x{0} · burns spread to a neighbor");
            Add("tag_0_3", "6: 효과 x{0} · 불타던 적이 쓰러지면 터져요", "6: Effects x{0} · burning foes explode on death");
            Add("tag_1", "치즈", "Cheese");
            Add("tag_1_1", "2: 회복 +{1}% · 배부르면({3}%↑) 피해 +{2}%", "2: Healing +{1}% · well fed ({3}%+) +{2}% dmg");
            Add("tag_1_2", "4: 회복 +{1}%, 독도 씻음 · 배부르면 +{2}%", "4: Healing +{1}%, cleanses poison · well fed +{2}% dmg");
            Add("tag_1_3", "6: 회복 +{1}%, 처치마다 회복 · 배부르면 +{2}%", "6: Healing +{1}%, every kill heals all · well fed +{2}% dmg");
            Add("tag_2", "돌", "Stone");
            Add("tag_2_1", "2: 돌 효과 x{0}", "2: Stone effects x{0}");
            Add("tag_2_2", "4: 효과 x{0} · 원정대 받는 피해 -{1}%", "4: Effects x{0} · party takes {1}% less damage");
            Add("tag_2_3", "6: 효과 x{0} · 누구든 맞으면 가시로 반격", "6: Effects x{0} · everyone strikes back with spikes");
            Add("tag_3", "떼", "Swarm");
            Add("tag_3_1", "2: 떼 효과 x{0}", "2: Swarm effects x{0}");
            Add("tag_3_2", "4: 효과 x{0} · 우르르가 더 자주", "4: Effects x{0} · pile-ons happen more often");
            Add("tag_3_3", "6: 효과 x{0} · 원정대 공격 속도 +{1}%", "6: Effects x{0} · party attack speed +{1}%");
            Add("tag_4", "사냥", "Hunt");
            Add("tag_4_1", "2: 사냥 효과 x{0}", "2: Hunt effects x{0}");
            Add("tag_4_2", "4: 효과 x{0} · 보스 제한 시간 +{1}%", "4: Effects x{0} · boss time limit +{1}%");
            Add("tag_4_3", "6: 효과 x{0} · 보스에게 원정대 피해 +{1}%", "6: Effects x{0} · party deals +{1}% to bosses");
            Add("tag_5", "보물", "Treasure");
            Add("tag_5_1", "2: 보물 효과 x{0}", "2: Treasure effects x{0}");
            Add("tag_5_2", "4: 효과 x{0} · 원정대 골드 +{1}%", "4: Effects x{0} · party gold +{1}%");
            Add("tag_5_3", "6: 효과 x{0} · 장비가 더 자주 떨어져요", "6: Effects x{0} · gear drops more often");
            // ---- regulars' orders (12-25)
            Add("orders_title", "단골 주문서", "Regulars' Orders");
            Add("orders_locked", "지역 {0}에 닿으면 단골손님들이 주문을 걸어 둬요", "Regulars start leaving orders once you reach zone {0}");
            Add("order_0", "{0} {1}마리", "{0} x{1}");
            Add("order_1", "우두머리 {0}번 격파", "Beat {0} bosses");
            Add("order_2", "황금 손님 {0}번 잡기", "Catch {0} runaways");
            Add("order_3", "치즈 수레 {0}번 받기", "Take {0} cheese carts");
            Add("order_4", "각성 {0}번", "{0} awakenings");
            Add("order_pay_ore", "광석 +{0}", "ore +{0}");
            Add("order_pay_keys", "상자 열쇠 +{0}", "chest keys +{0}");
            Add("order_pay_gold", "골드 +{0}", "gold +{0}");
            Add("order_done", "주문 완료! {0} — {1}, 도장 +1", "Order done! {0} — {1}, stamp +1");
            Add("order_swap", "바꾸기", "Swap");
            Add("order_swap_tip", "이 주문을 다른 주문으로 바꿔요 (30분에 한 번). 그냥 둬도 저절로 채워져요", "Trade this order for another (once every 30 minutes). Orders fill by themselves either way");
            Add("order_swap_wait", "{0} 뒤에 바꿀 수 있어요", "Swap again in {0}");
            Add("order_tip", "다 차면 저절로 받아요: {0}, 도장 +1", "Pays by itself when full: {0}, stamp +1");
            Add("stamps", "도장 {0}/{1}", "Stamps {0}/{1}");
            Add("regular_line", "단골 등급 {0} · 골드 +{1}%", "Regulars tier {0} · gold +{1}%");
            Add("regular_tier", "단골 등급 {0}: 골드 +{1}%", "Regulars tier {0}: gold +{1}%");
            Add("regular_guest", "단골 손님이 식구가 됐어요!", "A regular moved in!");
            Add("regular_tip", "도장 {0}개마다 단골 등급이 올라요: 등급마다 골드 +{1}%, 가끔 별 3 이상인 단골이 식구로 들어와요", "Every {0} stamps raise the regulars' tier: gold +{1}% each, and now and then a regular of 3+ stars moves in");
            Add("boss_failed_left", "보스 실패 — 체력 {0} 남김. 잠시 훈련 후 재도전", "Boss failed with {0} health left. Training before retrying");
            Add("pup_appeared", "길 잃은 아기 쥐가 헤매고 있어요! 눌러서 데려다주기", "A lost pup is wandering by! Click to walk it home");
            Add("pup_rescued", "아기 쥐를 데려다줬어요! 고마움의 도토리 +{0}", "Pup walked home! Thank-you acorns +{0}");
            Add("pup_missed", "아기 쥐는 혼자 집으로 돌아갔어요", "The pup found its own way home");
            Add("auto_migrate_unlocked_on", "자동 이주가 켜졌어요! 막히면 알아서 이주해요. ([이주] 탭에서 끌 수 있어요)", "Auto-migrate is on! The brigade migrates by itself when stuck. (Turn it off in the Migrate tab)");
            Add("auto_spend_unlocked", "살림 맡기기 해금! 광석·도토리를 알아서 써요 (마을·이주 탭에서 끔)", "The teahouse now spends ore & acorns (off in Village/Migrate)");
            Add("auto_spend_offer", "살림 맡기기를 켤 수 있어요 (마을·이주 탭)", "The teahouse can spend ore & acorns (Village/Migrate)");
            Add("auto_build_tip", "광석이 모이는 대로 건물을 강화해요.\n원정 식탁은 직접 지어요: 광석을 모으려면 잠시 꺼 두세요.", "Upgrades buildings as ore comes in.\nThe expedition table is yours to build: switch this off to save up.");
            Add("auto_build", "자동 건설: {0}", "Auto-build: {0}");
            Add("auto_talents", "자동 재능: {0}", "Auto-talents: {0}");
            Add("auto_build_locked", "자동 건설: 이주 {0}회 후 해금", "Auto-build: after {0} migrations");
            Add("auto_talents_locked", "자동 재능: 이주 {0}회 후 해금", "Auto-talents: after {0} migrations");
            Add("auto_spent", "살림: 건물 +{0} · 재능 +{1}", "Housekeeping: buildings +{0} · talents +{1}");
            Add("lap_echo_1", "세계의 끝 {0}: 독까지 묻혀 와요 (약초사가 해독)", "World's End {0}: venom too (herbs cleanse it)");
            Add("lap_echo_2", "세계의 끝 {0}: 갑옷까지 둘렀어요 (불씨술사가 녹여요)", "World's End {0}: armored too (embers melt it)");
            Add("lap_echo_4", "세계의 끝 {0}: 보호막까지 씌워요 (한 마리씩 집중)", "World's End {0}: shields too (focus them one by one)");
        }
    }
}
