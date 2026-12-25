// TEST-06 (낮음: 손상·손댄 세이브에서만) 파싱은 되는데 Sanitize가 닿지 않는 곳이 있어, 받아들인 세이브가 나중에 예외를 낸다.
//  a. board(게시판 카드): 직업·태그·별이 범위 밖 → 고용하면 직업 17·태그 77인 식구가 굴에 들어온다(EnsureFamily는 Members만 보고 Board는 안 본다).
//     #186 전에는 Bench()/InParty에서 IndexOutOfRange였고, 칸 리팩터(#186) 뒤로는 예외 없이 남아 Kit.Check가 "member class 17"로 잡는다(파티에 넣으면 태그 배열 밖).
//  b. heirloomHero: 범위 밖(예: 99) + heirloomPending 있음 → 다음 영웅 고용/이주의 PlaceHeirloom에서 IndexOutOfRange.
//  c. heirloomPending: 칸·등급이 범위 밖 → 다른 영웅 칸에 끼워지거나 SalvageValue에서 IndexOutOfRange (SanitizeItem은 Equipped·Inventory만).
//  d. chestOffer(옛 세이브 필드): 칸이 범위 밖 → **Game 생성자**(SettleLegacyChests → TryAutoEquip)에서 IndexOutOfRange — 세이브는 "정상"으로 읽혔으므로 백업으로 넘어가지도 않는다.
//  e. members[].look = int.MinValue → MemberLook.Parts 의 `-m.Look` 이 넘쳐 음수 색 번호(뷰의 MemberLook.Apply에서 IndexOutOfRange).
//  f. nextItem 이 가진 장비 번호보다 작음 → 새 장비가 기존 번호와 겹침(가보는 번호로 찾는다).
//  g. nursery·boardAt 이 먼 미래(1e308) → 아기 쥐가 영영 안 자라고(뒤 순번도 막힘) 게시판이 영영 안 바뀜, Duration(∞) 표시.
//   NextItemId = max(NextItemId, 가진 장비 최대 번호+1), Nursery 각 값 ≤ PlayTime, BoardRefreshAt ≤ PlayTime + BoardRefreshSeconds; MemberLook.Parts는 `(int)((uint)look % kinds)` 식으로.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_Sanitize
    {
        private static string RichJson() { return Kit.Save(SaveRobustnessTests.RichGame()); }

        [Test] public static void Sanitize_BoardCard_WithAClassAndTagThatDoNotExist()
        {
            string json = SaveRobustnessTests.With(RichJson(), "board", "[{\"id\":0,\"c\":17,\"n\":3,\"st\":99,\"tr\":50,\"tag\":77,\"lv\":-5,\"look\":-7,\"job\":9}]");
            var g = new Game(SaveCodec.Deserialize(json));
            g.S.Acorns = 1e9;
            var m = g.Recruit(0);
            A.True(m != null, "the card can be hired");
            g.Bench(); g.JobCount(CampJob.Cook);
            g.AssignMember(m);
            for (int i = 0; i < 30; i++) g.Tick(0.1);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Sanitize_HeirloomHero_ThatDoesNotExist()
        {
            string json = SaveRobustnessTests.With(RichJson(), "heirloomHero", "99");
            var st = SaveCodec.Deserialize(json);
            A.True(st.HeirloomPending != null, "the save holds a waiting heirloom");
            var g = new Game(st);
            g.S.Gold = 1e9;
            for (int h = 1; h < HeroDef.Count; h++) g.LevelUp((HeroClass)h);   // hiring puts a waiting heirloom back on
            for (int i = 0; i < 30; i++) g.Tick(0.1);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Sanitize_WaitingHeirloom_WithNumbersThatDoNotExist()
        {
            string json = SaveRobustnessTests.With(RichJson(), "heirloomPending", "{\"id\":5,\"slot\":7,\"r\":9,\"z\":-3,\"m\":-1e308,\"a\":[[9,1e308]],\"leg\":44,\"n\":-5}");
            var st = SaveCodec.Deserialize(json);
            var g = new Game(st);
            g.S.Gold = 1e9;
            for (int h = 1; h < HeroDef.Count; h++) g.LevelUp((HeroClass)h);
            foreach (var it in g.S.Equipped) if (it != null) { Loc.ItemName(it); Loc.ItemDescription(it, 1); ItemGen.SalvageValue(it); g.RerollCost(it); }
            foreach (var it in g.S.Inventory) { Loc.ItemName(it); Loc.ItemDescription(it, 1); ItemGen.SalvageValue(it); }
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Sanitize_OldChestCards_WithASlotThatDoesNotExist()
        {
            string json = SaveRobustnessTests.With(RichJson(), "chestOffer", "[{\"id\":5,\"slot\":999999,\"r\":9,\"z\":3,\"m\":10,\"a\":[],\"leg\":0,\"n\":-1}]");
            var st = SaveCodec.Deserialize(json);
            var g = new Game(st);              // settles the old chest on load
            for (int i = 0; i < 30; i++) g.Tick(0.1);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Sanitize_MemberLook_OfAnyNumber_PicksColoursThatExist()
        {
            foreach (int look in new[] { 0, 1, 99999, -1, -99999, int.MaxValue, int.MinValue })
                for (int c = 0; c < HeroDef.Count; c++)
                {
                    var st = SaveCodec.Deserialize("{\"members\":[{\"id\":9,\"c\":" + c + ",\"n\":4,\"st\":3,\"look\":" + look + "}]}");
                    var m = st.Members.Find(x => x.NameIndex == 4);
                    A.True(m != null, "member loaded");
                    int fur = MemberLook.FurOf(m), hair = MemberLook.HairOf(m), eyes = MemberLook.EyesOf(m);
                    A.True(fur >= 0 && fur < MemberLook.FurKinds && hair >= 0 && hair < MemberLook.HairKinds && eyes >= 0 && eyes < MemberLook.EyeKinds,
                        "look " + look + " class " + c + " -> fur " + fur + " hair " + hair + " eyes " + eyes);
                }
        }

        [Test] public static void Sanitize_NextItemId_BelowTheItemsThereAre()
        {
            string json = SaveRobustnessTests.With(RichJson(), "nextItem", "1");
            var g = new Game(SaveCodec.Deserialize(json));
            for (int i = 0; i < 6; i++) g.GainChest(g.S.Zone);
            A.Eq(null, Kit.Check(g));
        }

        [Test] public static void Sanitize_NurseryAndBoardClocks_FromTheFarFuture()
        {
            var st = SaveCodec.Deserialize("{\"playTime\":100,\"prestiges\":2,\"nursery\":[1e308,50],\"boardAt\":1e308}");
            A.True(st.Nursery.All(t => t <= st.PlayTime), "a pup cannot have been rescued in the future: " + string.Join(",", st.Nursery));
            A.True(st.BoardRefreshAt <= st.PlayTime + Balance.BoardRefreshSeconds, "the board's next refresh is at most one period away: " + st.BoardRefreshAt);
            var g = new Game(st);
            A.True(g.BoardRefreshIn <= Balance.BoardRefreshSeconds && !NumberFormat.Duration(g.BoardRefreshIn).Contains("-"), "what the board shows: " + NumberFormat.Duration(g.BoardRefreshIn));
        }
    }
}
