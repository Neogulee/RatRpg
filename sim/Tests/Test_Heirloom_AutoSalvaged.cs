// TEST-03 (낮음~중) 가보로 표시한 장비가 자동 장착에 밀려 분해된다(가보 표시는 남는데 가리키는 장비가 없음 → 이주 때 아무것도 안 넘어감).
// 원인: Core/Game.Items.cs Equip의 `else Salvage(old)` 와 ReceiveItem/Take의 분해 분기에 가보 예외가 없다(보관 등급 미만·키워드 없음이거나 가방이 가득일 때).
// 지금은 화면에 가보 단추가 없어(SetHeirloom 호출은 봇뿐) 사람에게는 안 보이지만, 봇 KeepFavorites가 표시한 가보가 같은 길로 사라진다.
using System;
using System.Collections.Generic;
using System.Linq;
using RatRpg.Core;

namespace RatRpg.Sim
{
    public static class Fixed_HeirloomSalvaged
    {
        [Test] public static void Heirloom_IsNotSalvagedByAutoEquip()
        {
            var g = Game.NewGame(3);
            var old = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Common, Zone = 1, MainPct = 10 };
            g.Equip(HeroClass.Digger, old);
            A.True(g.SetHeirloom(old) && g.Heirloom == old);
            var better = new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = Rarity.Rare, Zone = 1, MainPct = 50 };
            g.ReceiveItem(better);             // auto-equip takes the upgrade; a common piece is below the "keep" rarity
            A.True(g.S.GetEquipped(HeroClass.Digger, ItemSlot.Weapon) == better, "the upgrade is worn");
            A.True(g.Heirloom == old, "the piece marked to survive the migration is still the party's (worn or in the bag)");
            A.Eq(null, Kit.CheckStrict(g));
        }

        [Test] public static void Heirloom_DisplacedIntoAFullBag_TakesTheLeastPiecesPlace()
        {
            var g = Game.NewGame(3);
            Item New(Rarity r, double main) { return new Item { Id = g.S.NextItemId++, Slot = ItemSlot.Weapon, Rarity = r, Zone = 1, MainPct = main }; }
            var old = New(Rarity.Common, 100);
            g.ReceiveItem(old);
            g.SetHeirloom(old);
            var kw = New(Rarity.Rare, 1); kw.Keywords.Add(Keyword.EmberKindling); g.S.Inventory.Add(kw);
            var plain = New(Rarity.Epic, 1); g.S.Inventory.Add(plain);
            while (g.S.Inventory.Count < Balance.InventoryCap) g.S.Inventory.Add(New(Rarity.Legendary, 1));
            g.ReceiveItem(New(Rarity.Rare, 500));
            A.True(g.Heirloom == old && g.S.Inventory.Contains(old), "the heirloom waits in the bag");
            A.True(!g.S.Inventory.Contains(plain) && g.S.Inventory.Contains(kw), "the plain epic made room, not the keyword piece");
            A.Eq(Balance.InventoryCap, g.S.Inventory.Count);
            g.SalvageFromInventory(old);
            A.Eq(0L, g.S.HeirloomId, "melted by the player: no mark left behind");
        }
    }
}
