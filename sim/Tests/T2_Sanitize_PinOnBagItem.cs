// T2-05 (아주 낮음: 손상·손댄 세이브에서만) 가방 장비에 "pin":true 가 있으면 그대로 읽힌다. 그 장비가 자동 장착되면(Wear는 Pinned를 안 건드림) 아무도 고른 적 없는 고정이 되어 그 칸의 자동 장착이 멈춘다.
// 정상 플레이에서는 가방에 고정 장비가 생기지 않는다(퍼즈 8런 × 1300걸음으로 확인, Kit.Check 에 불변식으로 넣음).
// 원인: Core/GameState.cs Sanitize — Inventory·ChestOffer·HeirloomPending 의 Pinned 를 지우지 않음. 또는 Game.Items.cs EquipSlotAuto 가 `it.Pinned = false` 를 하지 않음.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed2_PinInBag
    {
        [Test] public static void Sanitize_APinOnSomethingNobodyWears_IsDropped()
        {
            string item = "{\"id\":41,\"slot\":0,\"r\":3,\"z\":5,\"m\":9000,\"a\":[],\"leg\":0,\"n\":1,\"pin\":true}";
            var st = SaveCodec.Deserialize("{\"stage\":45,\"maxStage\":45,\"best\":45,\"gold\":10,\"heroes\":[30,20,0,0],\"inventory\":[" + item + "]}");
            A.True(!st.Inventory.Exists(x => x.Pinned), "a bag item is nobody's pick");
            var g = new Game(st);
            AutoPlayer.TidyInventory(g);       // the big weapon goes on by itself...
            var worn = g.S.Equipped.FirstOrDefault(x => x != null && x.Id == 41);
            A.True(worn != null && !worn.Pinned, "...and what the game put on is not pinned");
            g.ReceiveItem(new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = 5, MainPct = 90000 });
            g.ReceiveItem(new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Epic, Zone = 5, MainPct = 80000 });
            A.True(!g.S.Equipped.Any(x => x != null && x.Id == 41), "so better drops replace it");
            A.Eq(null, Kit.Check(g));
        }
    }
}
