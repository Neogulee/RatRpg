using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    /// <summary>Korean / English strings. Use {0}, {1} placeholders.</summary>
    public static partial class Loc
    {
        public static string Lang = "ko";
        public static readonly string[] Languages = { "ko", "en" };

        private static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]>
        {
            // ---------- title / general
            ["title"] = new[] { "다락방 원정대", "Attic Brigade" },
            ["zone_stage"] = new[] { "지역 {0}-{1}", "Zone {0}-{1}" },
            ["boss"] = new[] { "보스", "BOSS" },
            ["farming"] = new[] { "훈련 중 (재도전 {0})", "Training (retry in {0})" },
            ["push_on"] = new[] { "전진: 켬", "Advance: ON" },
            ["push_off"] = new[] { "전진: 끔", "Advance: OFF" },
            ["gold"] = new[] { "골드", "Gold" },
            ["ore"] = new[] { "광석", "Ore" },
            ["acorns"] = new[] { "유산 도토리", "Heirloom Acorns" },
            ["per_sec"] = new[] { "/초", "/s" },
            ["level"] = new[] { "Lv.{0}", "Lv.{0}" },
            ["hire"] = new[] { "고용\n{0}", "Hire\n{0}" },
            ["levelup"] = new[] { "레벨업\n{1}", "Level up\n{1}" },
            ["locked_zone"] = new[] { "지역 {0}에서 합류", "Joins at zone {0}" },
            ["dps"] = new[] { "피해 {0}", "DMG {0}" },
            ["hp"] = new[] { "체력 {0}", "HP {0}" },
            ["auto"] = new[] { "자동", "Auto" },
            ["auto_locked"] = new[] { "자동 훈련은 지역 {0}에서 해금", "Auto-training unlocks at zone {0}" },
            ["buy_x1"] = new[] { "x1", "x1" },
            ["buy_x10"] = new[] { "x10", "x10" },
            ["buy_max"] = new[] { "최대", "Max" },
            ["close"] = new[] { "닫기", "Close" },
            ["ok"] = new[] { "확인", "OK" },
            ["cancel"] = new[] { "취소", "Cancel" },
            ["next_milestone"] = new[] { "다음 각성 Lv.{0}", "Next awakening Lv.{0}" },

            // ---------- tabs
            ["tab_party"] = new[] { "원정대", "Party" },
            ["tab_gear"] = new[] { "장비", "Gear" },
            ["tab_village"] = new[] { "마을", "Village" },
            ["tab_migrate"] = new[] { "이주", "Migrate" },
            ["tab_records"] = new[] { "기록", "Records" },
            ["tab_settings"] = new[] { "설정", "Settings" },

            // ---------- heroes
            ["hero_digger"] = new[] { "지킴이 도토", "Doto the Keeper" },
            ["hero_slinger"] = new[] { "투석꾼 체리", "Cherry the Slinger" },
            ["hero_herbalist"] = new[] { "약초사 모모", "Momo the Herbalist" },
            ["hero_embermage"] = new[] { "불씨술사 루루", "Lulu the Ember Mage" },
            ["herodesc_digger"] = new[] { "적의 공격을 끌어모으는 든든한 방패. 4번째 공격마다 쟁반 내려치기.", "Draws every attack. Every 4th swing is a Tray Slam." },
            ["herodesc_slinger"] = new[] { "약한 적부터 노린다. 약점 표시로 모든 피해 증가.", "Picks off the weakest. Marks weak spots for everyone." },
            ["herodesc_herbalist"] = new[] { "치유, 쓰러진 동료 소생, 각성마다 파티 체력·공격 속도 증가.", "Heals, revives the fallen, and brews tonics for HP and speed." },
            ["herodesc_embermage"] = new[] { "모든 적을 태우고 그을린 적은 약해진다. 각성마다 파티 피해 증가.", "Burns every enemy and weakens them. Kindles party damage." },
            ["buff_slinger"] = new[] { "약점 표시: 파티 피해 x{0}", "Weak spots: party damage x{0}" },
            ["buff_mage"] = new[] { "불쏘시개: 파티 피해 x{0}, 적 공격력 -35%", "Kindling: party damage x{0}, enemies -35% attack" },
            ["buff_herb"] = new[] { "강장제: 파티 체력 x{0}, 공격 속도 x{1}", "Tonic: party HP x{0}, attack speed x{1}" },
            ["skill_unlocked"] = new[] { "{0}: 새 기술 해금!", "{0}: new skill unlocked!" },
            ["milestone"] = new[] { "{0} 각성! (Lv.{1})", "{0} awakened! (Lv.{1})" },
            ["hero_joined"] = new[] { "{0} 합류!", "{0} joined!" },
            ["hero_available"] = new[] { "{0}을(를) 고용할 수 있어요!", "{0} can now be hired!" },
            ["hero_revived"] = new[] { "{0} 소생!", "{0} revived!" },

            // ---------- biomes & enemies
            ["biome_meadow"] = new[] { "햇살 들판", "Sunny Meadow" },
            ["biome_mushroom"] = new[] { "버섯 숲", "Mushroom Grove" },
            ["biome_sewer"] = new[] { "낡은 하수도", "Old Sewers" },
            ["biome_catcastle"] = new[] { "고양이 성", "Cat Castle" },
            ["biome_owltower"] = new[] { "부엉이 탑", "Owl Tower" },
            ["enemy_beetle"] = new[] { "풍뎅이", "Beetle" },
            ["enemy_slug"] = new[] { "민달팽이", "Slug" },
            ["enemy_sparrow"] = new[] { "참새", "Sparrow" },
            ["enemy_toad_chief"] = new[] { "두꺼비 대장", "Toad Chief" },
            ["enemy_shroomling"] = new[] { "독버섯", "Shroomling" },
            ["enemy_spider"] = new[] { "숲거미", "Grove Spider" },
            ["enemy_mole_bandit"] = new[] { "두더지 도적", "Mole Bandit" },
            ["enemy_spider_queen"] = new[] { "거미 여왕", "Spider Queen" },
            ["enemy_roach"] = new[] { "바퀴벌레", "Roach" },
            ["enemy_sludge"] = new[] { "오물 슬라임", "Sludge" },
            ["enemy_trap_golem"] = new[] { "덫 골렘", "Trap Golem" },
            ["enemy_sewer_croc"] = new[] { "하수도 뱀장어", "Sewer Eel" },
            ["enemy_cat_soldier"] = new[] { "고양이 병사", "Cat Soldier" },
            ["enemy_cat_archer"] = new[] { "고양이 궁수", "Cat Archer" },
            ["enemy_furball"] = new[] { "털뭉치", "Furball" },
            ["enemy_cat_captain"] = new[] { "고양이 기사단장", "Cat Captain" },
            ["enemy_bat"] = new[] { "박쥐", "Bat" },
            ["enemy_snake"] = new[] { "독사", "Viper" },
            ["enemy_owl_sage"] = new[] { "부엉이 현자", "Owl Sage" },
            ["enemy_great_owl"] = new[] { "대왕 부엉이", "The Great Owl" },
            ["biome_tip_mushroom"] = new[] { "버섯 숲: 독 공격 주의! 약초사의 치유가 독을 씻어내요.", "Mushroom Grove: poison! The herbalist's healing cleanses it." },
            ["biome_tip_sewer"] = new[] { "낡은 하수도: 단단한 적은 피해를 절반만 받아요. 불씨는 갑옷을 녹여요!", "Old Sewers: armored foes take half damage. Embers melt armor!" },
            ["biome_tip_catcastle"] = new[] { "고양이 성: 궁수는 지킴이를 무시하고 다친 영웅을 노려요.", "Cat Castle: archers ignore the keeper and shoot the wounded." },
            ["biome_tip_owltower"] = new[] { "부엉이 탑: 현자 부엉이가 동료에게 보호막을 걸어요.", "Owl Tower: owl sages shield their allies." },
            ["goal_hire"] = new[] { "다음 목표: {0} 고용  ({1})", "Next: hire {0}  ({1})" },
            ["goal_awaken"] = new[] { "다음 목표: {0} Lv.{1} 각성  ({2})", "Next: {0} awakens at Lv.{1}  ({2})" },
            ["rushing"] = new[] { "질주 중! 기록보다 한참 아래라 빠르게 지나가요", "Rushing! Far below your record, stages fly by" },
            ["auto_skill_unlocked"] = new[] { "노련한 원정대! 이제 기술을 알아서 써요 (나팔은 보스 앞에서)", "Veteran brigade! Skills now fire on their own (Rally at bosses)" },
            ["skill_0"] = new[] { "돌격 나팔", "Rally" },
            ["skill_1"] = new[] { "치즈 냄새", "Sniff" },
            ["skill_used_0"] = new[] { "돌격 나팔! 30초간 피해 x2", "Rally! Damage x2 for 30s" },
            ["skill_used_1"] = new[] { "치즈 냄새! 45초간 골드 x2", "Cheese sniffed! Gold x2 for 45s" },
            ["skill_unlocked"] = new[] { "새 기술: {0}! 지역 제목 오른쪽 버튼을 눌러요", "New skill: {0}! Click it at the top of the battle" },
            ["lap_1"] = new[] { "고대의 {0}", "Ancient {0}" },
            ["lap_2"] = new[] { "전설의 {0}", "Legendary {0}" },
            ["lap_3"] = new[] { "신화의 {0}", "Mythic {0}" },
            ["lap_4"] = new[] { "세계 끝의 {0}", "World's-End {0}" },
            // speech bubbles ("|" separates alternatives; keep them short)
            ["quip_slam"] = new[] { "온다! 버텨!|방패 들어!|내 뒤로!", "Here it comes!|Brace!|Behind me!" },
            ["quip_boss_down"] = new[] { "해냈다!|찍찍찍!|우리가 이겼어!", "We did it!|Squeak squeak!|Victory!" },
            ["quip_boss_fail"] = new[] { "조금만 더…|훈련하고 오자|다음엔 꼭!", "Almost…|Let's train a bit|Next time!" },
            ["quip_close"] = new[] { "거의 다 왔어!|한 번만 더!|꼬리 끝만큼 모자라!", "So close!|One more try!|By a whisker!" },
            ["quip_cart"] = new[] { "치즈 냄새!|수레다!|저거 잡아!", "Cheese!|A cart!|Grab it!" },
            ["quip_revived"] = new[] { "아직 안 끝났어|다시 일어났다!|고마워 모모!", "Not done yet|Back on my paws!|Thanks, Momo!" },
            ["quip_rally"] = new[] { "돌격—!|가자 가자!|나팔 소리다!", "Charge!|Go go go!|The horn!" },
            ["quip_sniff"] = new[] { "킁킁… 금 냄새|여기 뭔가 있어|코가 근질근질", "Sniff… gold|Something here|My nose itches" },
            ["quip_hired"] = new[] { "합류했어!|잘 부탁해!|나도 끼워줘!", "Reporting in!|Count me in!|Hello, team!" },
            ["quip_new_zone"] = new[] { "처음 보는 곳이야|어디까지 가지?|지도에 표시!", "Never been here|How far now?|Mark the map!" },
            ["quip_idle_hero_digger"] = new[] { "쟁반은 내가 든다|앞은 맡겨|차 식기 전에 끝내자", "I've got the tray|Leave the front to me|Back before the tea cools" },
            ["quip_idle_hero_slinger"] = new[] { "백발백중!|저기 약점 보여|돌멩이 더 없나?|배달은 식기 전에!", "Never miss!|I see a weak spot|Got more pebbles?|Delivered while it's hot!" },
            ["quip_idle_hero_herbalist"] = new[] { "다들 다치지 마|약초 챙겼어|천천히 가자|차 한 잔 하고 가자", "Don't get hurt|Herbs are packed|Easy does it|Tea break, anyone?" },
            ["quip_idle_hero_embermage"] = new[] { "다 태워버려!|꼬리 끝이 뜨거워|불씨 하나면 돼|화덕 불은 안 꺼뜨려", "Burn it all!|My tail's warm|One spark is enough|I never let the oven go out" },
            ["quip_slam_digger"] = new[] { "내 뒤로 숨어!|버텨라 꼬맹이들!|쟁반 뒤로!", "Get behind me!|Hold on, kids!|Behind the tray!" },
            ["quip_boss_down_embermage"] = new[] { "타버렸네!|불꽃놀이다!", "Toasted!|Fireworks!" },
            ["quip_boss_down_slinger"] = new[] { "약점 맞췄지?|내 덕이야!", "Hit the weak spot!|You're welcome!" },
            ["quip_revived_herbalist"] = new[] { "다행이다…|괜찮아, 일어나!", "Phew…|Up you get!" },
            ["quip_lap_1"] = new[] { "갑옷 따윈 녹여주지!|단단해 봤자야", "Armor? I'll melt it!|Hard shells, soft insides" },
            ["quip_lap_2"] = new[] { "해독제 챙겼어|독은 내가 맡을게", "Antidotes ready|Leave the venom to me" },
            ["quip_lap_3"] = new[] { "보호막 깨는 건 내 몫|방패째로 맞혀주마", "Shields are my job|I'll hit right through" },
            ["quip_lap_4"] = new[] { "약한 애들은 내 뒤로!|아무도 못 건드려", "Weak ones, behind me!|Nobody touches them" },
            ["quip_new_lap"] = new[] { "공기가 달라졌어|여기… 더 오래된 곳이야|조심해, 다들 강해졌어", "The air feels different|This place is older…|Careful, they're stronger" },
            ["quip_ending"] = new[] { "부엉이를 쓰러뜨렸다!|우리 찻집은 안전해!|찍찍— 만세!", "The owl is down!|The teahouse is safe!|Squeak— hooray!" },
            ["quip_world_end"] = new[] { "세상 끝까지 왔어…|여기서 보는 노을 예쁘다|집에 가자", "We made it to the end…|What a sunset|Let's go home" },
            ["quip_relic"] = new[] { "반짝이는 게 있어!|옛 유물이다|이건 챙기자", "Something shiny!|An old relic|Keeping this one" },
            ["quip_new_species"] = new[] { "처음 보는 녀석이다|도감에 적어둬!|저건 뭐지?", "Never seen that one|Note it down!|What is that?" },
            ["quip_legendary"] = new[] { "이 힘은…!|손에 착 붙어|전설 장비다!", "This power…!|Fits like a glove|A legendary!" },
            ["quip_idle_meadow"] = new[] { "날씨 좋다|풀 냄새…|낮잠 자고 싶다", "Nice weather|Smells like grass|Nap time?" },
            ["quip_idle_mushroom"] = new[] { "포자 조심!|이 버섯 먹어도 돼?|축축해…", "Mind the spores!|Can we eat these?|So damp…" },
            ["quip_idle_sewer"] = new[] { "차 향기가 그립다|냄새는… 괜찮아|물 튀기지 마!", "I miss the smell of tea|The smell is… fine|No splashing!" },
            ["quip_idle_catcastle"] = new[] { "쉿, 고양이다|수염이 떨려|발소리 죽여", "Shh, cats|Whiskers twitching|Tiptoe…" },
            ["quip_idle_owltower"] = new[] { "위를 봐!|깃털이 날려|조금만 더 높이", "Look up!|Feathers everywhere|Just a bit higher" },
            ["lap_tip_1"] = new[] { "고대의 땅: 모든 적이 갑옷을 둘렀어요 (불씨술사가 녹여요)", "Ancient lands: every foe wears armor (embers melt it)" },
            ["lap_tip_2"] = new[] { "전설의 땅: 모든 적의 공격에 독이 있어요 (약초사가 해독)", "Legendary lands: every foe's bite is venomous (herbs cleanse it)" },
            ["lap_tip_3"] = new[] { "신화의 땅: 적들이 서로에게 보호막을 씌워요", "Mythic lands: foes shield each other" },
            ["lap_tip_4"] = new[] { "세계의 끝: 적들이 약한 영웅부터 노려요", "World's End: foes go for the weakest hero" },
            ["blocked"] = new[] { "막힘", "blocked" },
            ["boss_enraged"] = new[] { "{0}이(가) 분노했다! 공격력 상승!", "{0} is enraged! Attack up!" },
            ["boss_summoned"] = new[] { "{0}이(가) 부하를 불렀다!", "{0} called for help!" },
            ["elite_name"] = new[] { "우두머리 {0}", "Elite {0}" },

            // ---------- items
            ["rarity_0"] = new[] { "일반", "Common" },
            ["rarity_1"] = new[] { "고급", "Uncommon" },
            ["rarity_2"] = new[] { "희귀", "Rare" },
            ["rarity_3"] = new[] { "영웅", "Epic" },
            ["rarity_4"] = new[] { "전설", "Legendary" },
            ["slot_0"] = new[] { "무기", "Weapon" },
            ["slot_1"] = new[] { "방어구", "Armor" },
            ["slot_2"] = new[] { "부적", "Charm" },
            ["wname_0"] = new[] { "바늘 검|이쑤시개 창|포크 삼지창|도토리 망치|가시 단검|못 곡괭이|성냥 횃불", "Needle Sword|Toothpick Spear|Fork Trident|Acorn Mallet|Thorn Dagger|Bent-Nail Pick|Match Torch" }, // 12-25 [cross:C]: no job's own tool (a digger wore a "herb staff"); order = tools/loot_art.py icon_item_weapon_N
            ["wname_1"] = new[] { "가죽 조끼|누비옷|치즈 갑옷|나뭇잎 망토|호두 투구|이끼 외투", "Leather Vest|Quilted Coat|Cheese Plate|Leaf Cloak|Walnut Helm|Moss Mantle" },
            ["wname_2"] = new[] { "도토리 부적|방울|행운의 단추|치즈 목걸이|깃털 장식|반짝이 구슬", "Acorn Charm|Little Bell|Lucky Button|Cheese Pendant|Feather Pin|Shiny Marble" },
            ["item_main_0"] = new[] { "피해 +{0}%", "Damage +{0}%" },
            ["item_main_1"] = new[] { "체력 +{0}%", "HP +{0}%" },
            ["affix_0"] = new[] { "피해 +{0}%", "Damage +{0}%" },
            ["affix_1"] = new[] { "체력 +{0}%", "HP +{0}%" },
            ["affix_2"] = new[] { "골드 +{0}%", "Gold +{0}%" },
            ["affix_3"] = new[] { "치명타 +{0}%", "Crit +{0}%" },
            ["affix_4"] = new[] { "공격 속도 +{0}%", "Attack speed +{0}%" },
            ["affix_5"] = new[] { "흡혈 {0}", "Lifesteal {0}" },
            ["leg_1"] = new[] { "연쇄: 공격이 다른 적 하나에게 튄다", "Chain: attacks bounce to another enemy" },
            ["leg_2"] = new[] { "가시: 받은 피해를 되돌려준다", "Thorns: reflects damage taken" },
            ["leg_3"] = new[] { "미다스: 처치 골드 2배", "Midas: double gold from kills" },
            ["leg_4"] = new[] { "두 번째 숨결: 한 번 쓰러져도 일어난다", "Second Wind: survive one fatal blow" },
            ["leg_5"] = new[] { "광폭: 체력 50% 미만일 때 피해 2배", "Berserk: double damage below 50% HP" },
            ["leg_6"] = new[] { "행운: 파티 장비 획득 확률 +50%", "Fortune: party item drops +50%" },
            ["item_zone"] = new[] { "지역 {0} 장비", "Zone {0} gear" },
            ["equip_on"] = new[] { "{0}에게 장착", "Equip on {0}" },
            ["salvage"] = new[] { "분해 (+{0} 광석)", "Salvage (+{0} ore)" },
            ["inventory"] = new[] { "보관함 {0}/{1}", "Stash {0}/{1}" },
            ["empty_slot"] = new[] { "(비어 있음)", "(empty)" },
            ["keep_rarity"] = new[] { "보관 기준: {0} 이상 (나머지는 자동 분해)", "Keep {0}+ (others auto-salvaged)" },
            ["legend_drop"] = new[] { "전설 능력 발견! {0} — {1}", "New legendary power! {0} — {1}" },
            ["epic_drop"] = new[] { "영웅 장비 발견! 바로 장착했어요", "Epic found and equipped!" },
            ["equipped_toast"] = new[] { "{0} → {1}", "{0} → {1}" },

            // ---------- village
            ["bld_0"] = new[] { "대장간", "Forge" },
            ["bld_1"] = new[] { "훈련장", "Training Hall" },
            ["bld_2"] = new[] { "곡물 창고", "Granary" },
            ["bld_3"] = new[] { "금고", "Treasury" },
            ["blddesc_0"] = new[] { "장비 효과 +{0}%", "Gear effects +{0}%" },
            ["blddesc_1"] = new[] { "모든 피해 +{0}%", "All damage +{0}%" },
            ["blddesc_2"] = new[] { "오프라인 보상 최대 {0}시간", "Offline progress up to {0}h" },
            ["blddesc_3"] = new[] { "골드 +{0}%", "Gold +{0}%" },
            ["upgrade_cost"] = new[] { "강화 ({0} 광석)", "Upgrade ({0} ore)" },
            ["village_hint"] = new[] { "광석은 장비 분해와 전투에서 얻어요. 마을은 이주해도 유지돼요.", "Ore comes from salvaging and from battle. The village survives migrations." },

            // ---------- migrate / talents
            ["migrate_title"] = new[] { "새 다락방으로 이사", "Move to a new attic" },
            ["migrate_desc"] = new[] { "지금까지의 골드·영웅 레벨·장비를 두고 떠나면 유산 도토리를 얻어요. 장비는 광석으로 바뀌고, 마을·재능·업적은 유지돼요.", "Leave gold, hero levels and gear behind for Heirloom Acorns. Gear melts into ore; village, talents and records stay." },
            ["migrate_need"] = new[] { "지역 {0} 도달 시 이주 가능", "Reach zone {0} to migrate" },
            ["migrate_btn"] = new[] { "이주하기 (+{0} 도토리)", "Migrate (+{0} acorns)" },
            ["migrate_confirm"] = new[] { "정말 이주할까요? +{0} 도토리", "Really migrate? +{0} acorns" },
            ["hint_migrate"] = new[] { "팁: 이주할 때예요 — [이주] 탭", "Tip: time to migrate — Migrate tab" },
            ["hint_rally"] = new[] { "팁: 보스 앞에서 돌격 나팔(키 1)!", "Tip: blow the Rally horn (key 1) at the boss!" },
            ["hint_talent"] = new[] { "팁: 도토리로 재능을 올릴 수 있어요 — [이주] 탭", "Tip: spend acorns on talents — Migrate tab" },
            ["hint_village"] = new[] { "팁: 광석으로 마을을 강화하세요 — [마을] 탭", "Tip: upgrade the village with ore — Village tab" },
            ["hint_wait"] = new[] { "팁: 자동 훈련 중이에요. 잠시 뒤 다시 도전해요", "Tip: training on its own; it'll try again soon" },
            ["next_gain"] = new[] { "· 다음 레벨 +{0}%", "· next level +{0}%" },
            ["migrate_gain"] = new[] { "피해 x{0} → x{1}  (x{2} 강해짐)", "Damage x{0} → x{1}  (x{2} stronger)" },
            ["migrated_gain"] = new[] { "(x{0} 강해짐)", "(x{0} stronger)" },
            ["acorn_bonus"] = new[] { "보유 도토리 1개당 피해 +{0}%  (현재 x{1})", "Each held acorn: +{0}% damage (now x{1})" },
            ["migrate_advice_good"] = new[] { "추천: 지금이 이주 적기예요! (이 다락방에선 효율이 꺾였어요)", "Tip: now is the time to migrate (this run is slowing down)" },
            ["migrate_advice_ok"] = new[] { "이주하면 강해지지만, 아직 잘 나아가는 중이에요.", "Migrating would help, but you are still moving well." },
            ["migrate_advice_wait"] = new[] { "조금 더 진행하면 더 많이 얻어요.", "Push a bit further for more." },
            ["talent_0"] = new[] { "날카로운 앞니", "Sharp Incisors" },
            ["talent_1"] = new[] { "황금 수염", "Golden Whiskers" },
            ["talent_2"] = new[] { "두툼한 털", "Thick Fur" },
            ["talent_3"] = new[] { "행운의 꼬리", "Lucky Tail" },
            ["talent_4"] = new[] { "지름길", "Shortcut" },
            ["talent_5"] = new[] { "알뜰 살림", "Thrift" },
            ["talent_6"] = new[] { "치즈 수레 단골", "Cart Regular" },
            ["talentdesc_0"] = new[] { "피해 +25%/레벨", "Damage +25%/level" },
            ["talentdesc_1"] = new[] { "골드 +25%/레벨", "Gold +25%/level" },
            ["talentdesc_2"] = new[] { "체력 +25%/레벨", "HP +25%/level" },
            ["talentdesc_3"] = new[] { "장비 드랍·등급 +15%/레벨", "Drops & rarity +15%/level" },
            ["talentdesc_4"] = new[] { "이주 후 {0}스테이지부터 시작 (훈련 자금 지급)", "Start at stage {0} after migrating (with training funds)" },
            ["talentdesc_5"] = new[] { "영웅 레벨업 비용 -6%/레벨", "Hero level costs -6%/level" },
            ["talentdesc_6"] = new[] { "수레가 더 자주, 더 푸짐하게", "Carts come more often and carry more" },
            ["trad_title"] = new[] { "가게 전통 (영구 선택)", "Shop Traditions (permanent)" },
            ["trad_locked"] = new[] { "이주 {0}회 후 선택 가능", "Choose after {0} migrations" },
            ["trad_available"] = new[] { "새 가게 전통을 고를 수 있어요! [이주] 탭", "A new Shop Tradition can be chosen! (Migrate tab)" },
            ["trad_chosen"] = new[] { "전통 확정: {0}", "Tradition adopted: {0}" },
            ["trad_0_0"] = new[] { "보스 사냥꾼", "Boss Hunters" },
            ["trad_0_1"] = new[] { "알뜰한 가게", "Thrifty Shop" },
            ["trad_1_0"] = new[] { "갑옷 파괴자", "Armor Breakers" },
            ["trad_1_1"] = new[] { "해독 약초", "Antidote Herbs" },
            ["trad_2_0"] = new[] { "매서운 눈", "Sharp Eyes" },
            ["trad_2_1"] = new[] { "튼튼한 꼬리", "Sturdy Tails" },
            ["tradd_0_0"] = new[] { "보스에게 주는 피해 x3", "x3 damage to bosses" },
            ["tradd_0_1"] = new[] { "골드 x2.5", "x2.5 gold" },
            ["tradd_1_0"] = new[] { "갑옷 무시, 피해 x1.5", "Ignore armor, x1.5 damage" },
            ["tradd_1_1"] = new[] { "독 면역, 저격 피해 절반, 강장제 x2", "Poison immune, half archer damage, x2 tonic" },
            ["tradd_2_0"] = new[] { "치명타 +25%, 치명타 피해 +50%", "+25% crit chance, +50% crit damage" },
            ["tradd_2_1"] = new[] { "파티 체력 x3", "x3 party HP" },
            ["hat_unlocked"] = new[] { "새 모자 해금: {0}! (원정대 탭에서 초상화를 클릭)", "New hat: {0}! (click a portrait in the Party tab)" },
            ["hat_flower"] = new[] { "꽃 핀", "Flower Pin" },
            ["hat_leaf"] = new[] { "새싹", "Sprout" },
            ["hat_acorn"] = new[] { "도토리 모자", "Acorn Cap" },
            ["hat_beret"] = new[] { "베레모", "Beret" },
            ["hat_helmet"] = new[] { "투구", "Helmet" },
            ["hat_wizard"] = new[] { "마법사 모자", "Wizard Hat" },
            ["hat_bow"] = new[] { "리본", "Ribbon" },
            ["hat_crown"] = new[] { "왕관", "Crown" },
            ["hat_feather"] = new[] { "부엉이 깃털", "Owl Feather" },
            ["hat_halo"] = new[] { "전설의 후광", "Legend's Halo" },
            ["auto_migrate"] = new[] { "자동 이주: {0}", "Auto-migrate: {0}" },
            ["auto_migrate_locked"] = new[] { "자동 이주: 이주 {0}회 후 해금", "Auto-migrate: unlocks after {0} migrations" },
            ["auto_migrate_unlocked"] = new[] { "자동 이주 해금! [이주] 탭에서 켜면 막혔을 때 알아서 이주해요.", "Auto-migrate unlocked! Turn it on in the Migrate tab to migrate automatically when stuck." },
            ["relic_found"] = new[] { "새 기록 지역에서 유물 조각 발견! (총 {0}개, 피해·골드 x{1})", "Relic shard from a new record zone! ({0} total, damage & gold x{1})" },
            ["relic_line"] = new[] { "유물 조각 {0}개: 피해·골드 x{1}", "Relic shards {0}: damage & gold x{1}" },
            ["world_end"] = new[] { "가장 먼 길 끝에 도착했어요! 이 너머엔 아무것도 없어요. 축하해요!", "You walked the farthest road! Nothing lies beyond. Congratulations!" },
            ["talent_buy"] = new[] { "배우기 ({0})", "Learn ({0})" },
            ["talent_max"] = new[] { "최대", "Maxed" },
            ["talent_hint"] = new[] { "재능에 쓴 도토리는 보유 보너스에서 빠져요. 신중하게!", "Acorns spent on talents no longer count as held bonus. Choose wisely!" },

            // ---------- cart
            ["cart_gold"] = new[] { "치즈 수레! 골드 +{0}", "Cheese cart! +{0} gold" },
            ["cart_frenzy"] = new[] { "치즈 수레! {0}초 동안 피해 3배!", "Cheese cart! Triple damage for {0}s!" },
            ["cart_item"] = new[] { "치즈 수레! 장비를 찾았어요", "Cheese cart! Found some gear" },
            ["cart_hint"] = new[] { "치즈 수레를 클릭!", "Click the cheese cart!" },
            ["frenzy"] = new[] { "광란 {0}", "Frenzy {0}" },

            // ---------- events / toasts
            ["new_zone"] = new[] { "새 지역! {0}", "New zone! {0}" },
            ["boss_down"] = new[] { "{0} 격파!", "{0} defeated!" },
            ["wall_closer"] = new[] { "아깝다! 이번엔 {0}만 남았어요 (최고 기록)", "So close! Only {0} left this time (best try)" },
            ["boss_failed"] = new[] { "보스 실패... 잠시 훈련 후 재도전", "Boss failed... training before retrying" },
            ["wiped"] = new[] { "원정대 전멸! 후퇴해서 정비 중", "Party wiped! Regrouping" },
            ["achievement"] = new[] { "업적 달성: {0}", "Achievement: {0}" },
            ["migrated"] = new[] { "새 다락방으로 이사! 도토리 +{0}", "Moved to a new attic! +{0} acorns" },
            ["ending_title"] = new[] { "대왕 부엉이를 물리쳤다!", "The Great Owl has fallen!" },
            ["ending_body"] = new[] { "작은 쥐들의 원정대가 마침내 부엉이 탑 꼭대기에 올랐어요. 이제 찻집은 안전해요.\n플레이 시간 {0}. 원정은 끝없이 계속할 수 있어요!", "The little brigade reached the top of the Owl Tower. The teahouse is safe at last.\nPlay time {0}. The expedition can go on forever!" },
            ["offline_title"] = new[] { "다녀오셨어요!", "Welcome back!" },
            ["offline_body"] = new[] { "{0} 동안 원정대가 활약했어요.\n골드 +{1}, 광석 +{2}, 처치 {3}, 최고 지역 {4}", "Your brigade worked for {0}.\nGold +{1}, Ore +{2}, Kills {3}, Best zone {4}" },
            ["offline_levels"] = new[] { "영웅 레벨 +{0}", "Hero levels +{0}" },
            ["offline_newbest"] = new[] { "새 최고 기록: 지역 {0}!", "New best: zone {0}!" },
            ["offline_legends"] = new[] { "전설 장비 {0}개 발견!", "{0} legendary item(s) found!" },
            ["offline_capped"] = new[] { "(곡물 창고 한도 {0}시간까지만 진행)", "(capped at {0}h by the Granary)" },

            // ---------- records
            ["stat_playtime"] = new[] { "플레이 시간", "Play time" },
            ["stat_best"] = new[] { "최고 지역", "Best zone" },
            ["stat_kills"] = new[] { "처치 수", "Kills" },
            ["stat_bosses"] = new[] { "보스 처치", "Bosses" },
            ["stat_prestiges"] = new[] { "이주 횟수", "Migrations" },
            ["stat_legends"] = new[] { "전설 장비", "Legendaries" },
            ["new_species"] = new[] { "도감 등록: {0}!", "Bestiary: {0} discovered!" },
            ["bestiary_title"] = new[] { "도감 {0}/{1} (골드 +{2}%)", "Bestiary {0}/{1} (gold +{2}%)" },
            ["bestiary_unknown"] = new[] { "???", "???" },
            ["stat_achievements"] = new[] { "업적 {0}/{1} (골드 +{2}%)", "Achievements {0}/{1} (gold +{2}%)" },
            ["stat_legcodex"] = new[] { "능력 도감 {0}/{1}", "powers {0}/{1}" },
            ["ach_zone"] = new[] { "지역 {0} 도달", "Reach zone {0}" },
            ["ach_kills"] = new[] { "적 {0}마리 처치", "Defeat {0} enemies" },
            ["ach_prestige"] = new[] { "이주 {0}회", "Migrate {0} times" },
            ["ach_legend"] = new[] { "전설 장비 {0}개", "Find {0} legendaries" },
            ["ach_boss"] = new[] { "보스 {0}마리 처치", "Defeat {0} bosses" },
            ["ach_herolv"] = new[] { "영웅 Lv.{0}", "Hero level {0}" },
            ["ach_lap"] = new[] { "{0}에 발을 딛다", "Set foot in {0}" },
            ["ach_codex"] = new[] { "전설 능력 도감 {0}칸", "Legendary powers: {0}" },
            ["ach_bestiary"] = new[] { "도감 {0}종", "Bestiary: {0} species" },
            ["lap_land_1"] = new[] { "고대의 땅", "the Ancient lands" },
            ["lap_land_2"] = new[] { "전설의 땅", "the Legendary lands" },
            ["lap_land_3"] = new[] { "신화의 땅", "the Mythic lands" },
            ["lap_land_4"] = new[] { "세계의 끝", "World's End" },

            // ---------- settings
            ["set_language"] = new[] { "언어: 한국어", "Language: English" },
            ["set_ontop"] = new[] { "항상 위: {0}", "Always on top: {0}" },
            ["set_size"] = new[] { "창 크기: {0}", "Window: {0}" },
            ["size_bar"] = new[] { "바 (하단)", "Bar (bottom)" },
            ["size_compact"] = new[] { "작게", "Compact" },
            ["size_large"] = new[] { "크게", "Large" },
            ["set_uiscale"] = new[] { "글자·UI 크기: {0}%", "Text & UI size: {0}%" },
            ["set_music"] = new[] { "음악: {0}/10", "Music: {0}/10" },
            ["set_volume"] = new[] { "효과음: {0}/10", "Sound: {0}/10" },
            ["set_keep"] = new[] { "보관 등급: {0}+", "Keep rarity: {0}+" },
            ["set_export"] = new[] { "세이브 내보내기 (클립보드로 복사)", "Export save (copy to clipboard)" },
            ["set_import"] = new[] { "세이브 가져오기 (클립보드에서)", "Import save (from clipboard)" },
            ["save_exported"] = new[] { "세이브를 클립보드에 복사했어요", "Save copied to the clipboard" },
            ["save_import_bad"] = new[] { "클립보드에 올바른 세이브가 없어요", "No valid save in the clipboard" },
            ["save_import_confirm"] = new[] { "지금 진행을 이 세이브로 바꿀까요?\n최고 지역 {0}, 플레이 {1}", "Replace current progress with this save?\nBest zone {0}, played {1}" },
            ["set_help"] = new[] { "도움말", "How to play" },
            ["help_next"] = new[] { "다음", "Next" },
            ["help_1_t"] = new[] { "원정대 (1/5)", "The brigade (1/5)" },
            ["help_1"] = new[] { "원정대는 스스로 싸우고, 처치할 때마다 골드를 벌어요.\n골드로 영웅 레벨을 올리면 더 멀리 나아가요. 25레벨마다 '각성'해서 크게 강해져요.\n지역 3부터는 자동 훈련이 골드를 대신 써 줘요.", "The brigade fights on its own and earns gold from every kill.\nSpend gold on hero levels to push farther. Every 25 levels a hero 'awakens' and gets much stronger.\nFrom zone 3, auto-training spends gold for you." },
            ["help_2_t"] = new[] { "영웅 (2/5)", "Heroes (2/5)" },
            ["help_2"] = new[] { "지킴이는 적의 공격을 받아내고, 투석꾼·불씨술사·약초사는 각성할 때마다 파티 전체를 강하게 해요.\n모두 고르게 키우는 게 좋아요. 장비는 자동으로 가장 좋은 것을 입어요.", "The keeper soaks hits; the slinger, ember mage and herbalist buff the whole party as they awaken.\nKeep everyone growing. Gear is equipped automatically." },
            ["help_3_t"] = new[] { "이주 (3/5)", "Migration (3/5)" },
            ["help_3"] = new[] { "막혀서 나아가지 못하면 [이주] 탭에서 새 다락방으로 이사하세요.\n레벨·골드·장비는 사라지지만 유산 도토리를 얻어 다음엔 훨씬 빨라요.\n기록보다 한참 아래 구간은 '질주'로 빠르게 지나가요.\n이주를 거듭하면 영구 선택지 '가게 전통'이 열려요.", "When you stop making progress, move to a new attic in the Migrate tab.\nLevels, gold and gear reset, but Heirloom Acorns make the next run much faster.\nStages far below your record are rushed through.\nRepeated migrations unlock permanent Shop Traditions." },
            ["help_4_t"] = new[] { "마을과 수레 (4/5)", "Village & cart (4/5)" },
            ["help_4"] = new[] { "장비를 분해하면 광석이 생겨요. 광석으로 지은 마을 건물은 이주해도 남아요.\n가끔 지나가는 치즈 수레를 클릭하면 골드·광란·장비를 얻어요.\n위쪽 기술 버튼(키 1·2)은 몇 분마다 충전돼요. 나팔은 보스 앞에서!\n게임을 꺼도 곡물 창고 한도만큼 원정은 계속돼요.", "Salvaged gear turns into ore. Village buildings bought with ore survive migrations.\nClick the cheese cart when it passes for gold, a frenzy or gear.\nSkill buttons up top (keys 1, 2) recharge every few minutes. Save Rally for bosses!\nWhile the game is closed, the expedition continues up to the Granary limit." },
            ["help_5_t"] = new[] { "바이옴 (5/5)", "Biomes (5/5)" },
            ["help_5"] = new[] { "바이옴마다 적의 특기가 달라요: 독(약초사가 해독), 갑옷(불씨는 무시), 후열 저격, 보호막.\n바이옴 우두머리는 몸을 부풀린 뒤 파티 전체를 내려찍어요 — 체력을 고루 키워 두세요.\n지역 60의 대왕 부엉이를 물리치면 엔딩! 그 뒤로도 원정은 끝없이 계속돼요.", "Each biome has its own tricks: poison (herbs cleanse it), armor (embers ignore it), archers, shields.\nBiome bosses rear up, then slam the whole party — keep everyone's HP up.\nDefeat the Great Owl at zone 60 for the ending. The expedition can go on forever after." },
            ["set_reset"] = new[] { "처음부터 다시 (세이브 삭제)", "Reset save" },
            ["set_reset_confirm"] = new[] { "정말 모든 진행을 지울까요?", "Erase ALL progress?" },
            ["on"] = new[] { "켬", "ON" },
            ["off"] = new[] { "끔", "OFF" },
            ["saved"] = new[] { "저장됨", "Saved" },

            // ---------- onboarding tips
            ["tip_start"] = new[] { "원정대는 알아서 싸워요. 골드가 모이면 [원정대] 탭에서 레벨업!", "The brigade fights on its own. Spend gold in the Party tab!" },
            ["tip_auto"] = new[] { "자동 훈련 해금! 이제 골드가 알아서 레벨업에 쓰여요. (영웅별 끄기 가능)", "Auto-training unlocked! Gold now levels heroes for you (toggle per hero)." },
            ["tip_prestige"] = new[] { "[이주] 탭에서 이주할 수 있어요! 막히면 이주해서 더 강해지세요.", "You can migrate in the Migrate tab! When stuck, migrate to grow stronger." },
            ["tip_village"] = new[] { "광석이 모였어요! [마을] 탭에서 건물을 지어보세요.", "Enough ore! Build something in the Village tab." },
        };

        // Strings added after the parallel split live in per-domain files (Loc.Gameplay.cs, Loc.Ui.cs, Loc.Content.cs,
        // Loc.Platform.cs) so separate work streams never edit the same file. Keys must be unique across all files.
        static Loc()
        {
            AddGameplay();
            AddUi();
            AddUiMenu();
            AddUiRoster();
            AddContent();
            AddPlatform();
        }

        static partial void AddGameplay();
        static partial void AddUi();
        static partial void AddUiMenu();   // B2 menu & loot screens (Loc.UiMenu.cs)
        static partial void AddUiRoster(); // B3 roster screens (Loc.UiRoster.cs)
        static partial void AddContent();
        static partial void AddPlatform();

        /// <summary>Register a string pair from a domain file. Duplicate keys are a bug and throw at startup (caught by tests).</summary>
        private static void Add(string key, string ko, string en)
        {
            if (T.ContainsKey(key)) throw new InvalidOperationException("Loc key defined twice: " + key);
            T[key] = new[] { ko, en };
        }

        public static string Get(string key)
        {
            string[] v;
            if (!T.TryGetValue(key, out v)) return key;
            int i = Lang == "en" ? 1 : 0;
            return v[i];
        }

        public static string F(string key, params object[] args)
        {
            string s;
            try { s = string.Format(Get(key), args); }
            catch (FormatException) { return Get(key); }
            return Lang == "ko" ? Josa(s) : s;
        }

        private static readonly string[][] JosaPairs =
        {
            new[] { "이(가)", "이", "가" }, new[] { "을(를)", "을", "를" }, new[] { "은(는)", "은", "는" },
            new[] { "과(와)", "과", "와" }, new[] { "아(야)", "아", "야" },
        };

        /// <summary>Pick the right Korean particle after an inserted name (받침 → 이/을/은, otherwise 가/를/는).</summary>
        public static string Josa(string s)
        {
            if (s.IndexOf('(') < 0) return s;
            foreach (var p in JosaPairs)
            {
                int i;
                while ((i = s.IndexOf(p[0], StringComparison.Ordinal)) > 0)
                {
                    char prev = s[i - 1];
                    string pick;
                    if (prev >= 0xAC00 && prev <= 0xD7A3) pick = (prev - 0xAC00) % 28 != 0 ? p[1] : p[2];
                    else if (char.IsDigit(prev)) pick = "136780".IndexOf(prev) >= 0 ? p[1] : p[2]; // 일 삼 육 칠 팔 영
                    else break; // latin etc.: leave the neutral form
                    s = s.Substring(0, i) + pick + s.Substring(i + p[0].Length);
                }
            }
            return s;
        }

        public static bool Has(string key) { return T.ContainsKey(key); }

        public static IEnumerable<KeyValuePair<string, string[]>> Entries { get { return T; } }

        public static string HeroName(HeroClass h) { return Get("hero_" + HeroDef.Get(h).Key); }
        public static string EnemyName(string key)
        {
            if (key != null && key.StartsWith("elite:")) return F("elite_name", Get("enemy_" + key.Substring(6)));
            return Get("enemy_" + key);
        }
        /// <summary>Compact biome name for the header: later laps get a numeral ("Sunny Meadow III").</summary>
        public static string BiomeName(int zone)
        {
            string name = Get("biome_" + BiomeDef.ForZone(zone).Key);
            int lap = BiomeDef.Lap(zone);
            return lap == 0 ? name : name + " " + Roman(lap + 1);
        }

        /// <summary>Flavoured name for announcements: after the ending each lap gets an age ("Ancient Sunny Meadow").</summary>
        public static string BiomeTitle(int zone)
        {
            string name = Get("biome_" + BiomeDef.ForZone(zone).Key);
            int lap = BiomeDef.Lap(zone);
            return lap == 0 ? name : F("lap_" + Math.Min(lap, 4), name);
        }

        private static string Roman(int n)
        {
            string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return n >= 0 && n < r.Length ? r[n] : n.ToString();
        }

        public static string ItemName(Item it)
        {
            var names = Get("wname_" + (int)it.Slot).Split('|');
            return Get("rarity_" + (int)it.Rarity) + " " + names[it.NameSeed % names.Length];
        }

        public static string ItemDescription(Item it, double forgeMult)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(ItemName(it)).Append("  (").Append(F("item_zone", it.Zone)).Append(")\n");
            // stats on one wrapping line keeps the detail box short
            var parts = new System.Collections.Generic.List<string>();
            if (it.Slot != ItemSlot.Charm) parts.Add(F("item_main_" + (int)it.Slot, Math.Round(it.MainPct * forgeMult)));
            foreach (var a in it.Affixes)
            {
                double v = a.Type == AffixType.DmgPct || a.Type == AffixType.HpPct || a.Type == AffixType.GoldPct ? a.Value * forgeMult : a.Value;
                parts.Add(F("affix_" + (int)a.Type, Math.Round(v, 1)));
            }
            sb.Append(string.Join("   ", parts)).Append('\n');
            if (it.Legendary != LegendaryEffect.None) sb.Append("★ ").Append(Get("leg_" + (int)it.Legendary)).Append('\n');
            return sb.ToString().TrimEnd();
        }

        public static string AchievementName(AchievementDef a)
        {
            switch (a.Kind)
            {
                case AchievementKind.MaxZone: return F("ach_zone", a.Threshold);
                case AchievementKind.TotalKills: return F("ach_kills", NumberFormat.Short(a.Threshold));
                case AchievementKind.Prestiges: return F("ach_prestige", a.Threshold);
                case AchievementKind.LegendariesFound: return F("ach_legend", a.Threshold);
                case AchievementKind.BossKills: return F("ach_boss", a.Threshold);
                case AchievementKind.HeroLevel: return F("ach_herolv", a.Threshold);
                case AchievementKind.Lap: return F("ach_lap", Get("lap_land_" + (int)a.Threshold));
                case AchievementKind.LegendaryCodex: return F("ach_codex", a.Threshold);
                case AchievementKind.Bestiary: return F("ach_bestiary", a.Threshold);
            }
            return a.Id;
        }

        public static string AchievementName(string id)
        {
            foreach (var a in AchievementDef.All) if (a.Id == id) return AchievementName(a);
            return id;
        }
    }
}
