namespace RatRpg.Core
{
    // Strings owned by the gameplay / balance stream. Add new keys here only: Add("key", "한국어", "English");
    public static partial class Loc
    {
        static partial void AddGameplay()
        {
            // final lap: each biome echoes one earlier trick (key suffix = (int)BiomeDef.LapEchoTrait(zone))
            Add("pup_appeared", "길 잃은 아기 쥐가 헤매고 있어요! 눌러서 데려다주기", "A lost pup is wandering by! Click to walk it home");
            Add("pup_rescued", "아기 쥐를 데려다줬어요! 고마움의 도토리 +{0}", "Pup walked home! Thank-you acorns +{0}");
            Add("pup_missed", "아기 쥐는 혼자 굴로 돌아갔어요", "The pup found its own way home");
            Add("auto_migrate_unlocked_on", "자동 이주가 켜졌어요! 막히면 알아서 이주해요. ([이주] 탭에서 끌 수 있어요)", "Auto-migrate is on! The brigade migrates by itself when stuck. (Turn it off in the Migrate tab)");
            Add("lap_echo_1", "세계의 끝 {0}: 독까지 묻혀 와요 (약초사가 해독)", "World's End {0}: venom too (herbs cleanse it)");
            Add("lap_echo_2", "세계의 끝 {0}: 갑옷까지 둘렀어요 (불씨술사가 녹여요)", "World's End {0}: armored too (embers melt it)");
            Add("lap_echo_4", "세계의 끝 {0}: 보호막까지 씌워요 (한 마리씩 집중)", "World's End {0}: shields too (focus them one by one)");
        }
    }
}
