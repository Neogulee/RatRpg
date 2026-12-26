using System;
using System.Collections.Generic;

namespace RatRpg.Core
{
    // Party slots (F3b, notes/roster.md). The expedition is a row of slots 0..PartySlots-1:
    //  - home slots 0..3, one per class (slot number = class number): always hold a rat of that class. The class-based API
    //    (HeroDmg(HeroClass), Heroes[(int)class], LevelUp(HeroClass) ...) means this slot, the class's first one.
    //  - free slots after them: any class (so a class can go twice or more), and they may stand empty.
    // Level, gear, hat, row and auto-training live on the slot; a rat takes only its level along.
    // A class buff (mark, kindling, tonic, brew) counts once: from the highest-level rat of that class (LeadSlot).
    public sealed partial class Game
    {
        public const int MaxPartySlots = GameState.MaxPartySlots;

        /// <summary>Open slots (home + unlocked free ones). Loop 0..PartySlots-1; a slot may still be empty.</summary>
        public int PartySlots { get { return S.PartySlots; } }
        public static bool IsHomeSlot(int slot) { return slot >= 0 && slot < HeroDef.Count; }
        private bool SlotOpen(int slot) { return slot >= 0 && slot < PartySlots; }

        // ------------------------------------------------------------------ who is where

        /// <summary>The rat in a slot, or null (empty free slot).</summary>
        public Member SlotMember(int slot) { long id = S.Party[slot]; return id == 0 ? null : S.MemberById(id); }
        /// <summary>Class of the rat in a slot (home slots: fixed; an empty slot: meaningless, check <see cref="SlotMember"/>).</summary>
        public HeroClass SlotClass(int slot) { return Heroes[slot].Class; }
        public Unit SlotUnit(int slot) { return Heroes[slot]; }
        public int SlotLevel(int slot) { return S.HeroLevels[slot]; }
        /// <summary>Is someone fighting in this slot? (false: empty, or a home slot not hired yet this run)</summary>
        public bool SlotHired(int slot) { return S.IsHiredAt(slot); }
        public bool SlotEmpty(int slot) { return S.Party[slot] == 0; }
        /// <summary>Can this slot be trained / hired with gold now?</summary>
        public bool SlotUnlocked(int slot) { return SlotOpen(slot) && !SlotEmpty(slot) && IsHeroUnlocked(SlotClass(slot)); }
        public Item SlotEquipped(int slot, ItemSlot part) { return S.GetEquippedAt(slot, part); }

        /// <summary>The slot a rat stands in, or -1 (bench).</summary>
        public int SlotOf(Member m)
        {
            if (m == null) return -1;
            int n = PartySlots;
            for (int i = 0; i < n; i++) if (S.Party[i] == m.Id) return i;
            return -1;
        }

        /// <summary>Slots in strip order, foremost first: front row before back row, slot number within a row; empty and unhired ones left out.</summary>
        public List<int> StripOrder()
        {
            var l = new List<int>();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < PartySlots; i++)
                    if (S.IsHiredAt(i) && S.BackRow[i] == (pass == 1)) l.Add(i);
            return l;
        }

        // ------------------------------------------------------------------ class buffs with several rats of a class

        /// <summary>The slot whose rat gives its class's buff: the highest level of that class (ties: the lower slot), or -1.</summary>
        public int LeadSlot(HeroClass h)
        {
            int best = S.IsHiredAt((int)h) ? (int)h : -1;
            for (int i = HeroDef.Count; i < PartySlots; i++)
                if (S.IsHiredAt(i) && Heroes[i].Class == h && (best < 0 || S.HeroLevels[i] > S.HeroLevels[best])) best = i;
            return best;
        }
        private int LeadLevel(HeroClass h) { int s = LeadSlot(h); return s < 0 ? 0 : S.HeroLevels[s]; }

        /// <summary>Is this slot's class buff the one that counts? (screens dim the other card's line)</summary>
        public bool SlotBuffActive(int slot) { return S.IsHiredAt(slot) && LeadSlot(SlotClass(slot)) == slot; }

        /// <summary>First standing rat of a class, or -1.</summary>
        private int AliveOf(HeroClass h)
        {
            for (int i = 0; i < PartySlots; i++) if (Heroes[i].Class == h && S.IsHiredAt(i) && Heroes[i].Alive) return i;
            return -1;
        }

        // ------------------------------------------------------------------ line-up

        /// <summary>May this rat stand in this slot? Home slots take their own class only; free slots take anyone you have met.</summary>
        public bool CanPlace(Member m, int slot)
        {
            if (m == null || !SlotOpen(slot) || !S.Members.Contains(m)) return false;
            int from = SlotOf(m);
            if (from == slot) return false;
            if (from >= 0) return CanSwapSlots(from, slot);
            return Fits(m, slot);
        }

        private bool Fits(Member m, int slot) { return IsHomeSlot(slot) ? (int)m.Class == slot : IsHeroUnlocked(m.Class); }

        /// <summary>
        /// Level a rat arrives at in a slot. Someone is fighting there: their level, or the rat's own if higher (a swap never throws
        /// the run back, F4). A home slot not hired yet: 0 (still hired with gold). An empty free slot:
        /// <see cref="Balance.EmptySlotJoinFrac"/> of the party's average level, or the rat's own if higher.
        /// </summary>
        public int ArrivalLevel(Member m, int slot)
        {
            if (S.IsHiredAt(slot)) return Math.Max(1, Math.Max(m.Level, (int)Math.Floor(S.HeroLevels[slot] * Balance.MemberCatchUpFrac)));
            if (IsHomeSlot(slot)) return 0;
            double sum = 0; int n = 0;
            for (int i = 0; i < PartySlots; i++) if (S.IsHiredAt(i)) { sum += S.HeroLevels[i]; n++; }
            return Math.Max(1, Math.Max(m.Level, n == 0 ? 1 : (int)Math.Floor(sum / n * Balance.EmptySlotJoinFrac)));
        }

        /// <summary>Send a rat to a slot; whoever was there goes back to the burrow with their level. From another slot: the two trade places.</summary>
        public bool PlaceMember(Member m, int slot)
        {
            if (!CanPlace(m, slot)) return false;
            int from = SlotOf(m);
            if (from >= 0) return SwapSlots(from, slot);
            var cur = SlotMember(slot);
            int lv = ArrivalLevel(m, slot);
            if (cur != null) cur.Level = S.HeroLevels[slot];
            bool wasEmpty = !S.IsHiredAt(slot);
            Seat(m, slot, lv);
            RefreshHeroStats(false);
            if (wasEmpty && lv > 0) { StepIn(slot); AutoEquipFromInventory(); }
            EmitHero(GameEventType.MemberAssigned, slot, lv, m.Id.ToString());
            return true;
        }

        private void Seat(Member m, int slot, int level)
        {
            S.Party[slot] = m == null ? 0 : m.Id;
            S.HeroLevels[slot] = m == null ? 0 : level;
            S.BestHeroLevels[slot] = Math.Max(S.BestHeroLevels[slot], S.HeroLevels[slot]); // as a load would make it (the save must read back the same)
            if (m == null) return;
            m.Job = CampJob.None; // off to the expedition
            m.Level = level;
            if (level > 0) S.HeroesEverHired |= 1 << (int)m.Class; // fighting = hired, as a load would have it
            // the gear stays with the seat: a rat of another class now wears its powers (codex per class; a load would count it too)
            for (int k = 0; k < 3; k++)
            {
                var it = S.GetEquippedAt(slot, (ItemSlot)k);
                if (it != null && it.Legendary != LegendaryEffect.None) S.LegendaryPowers[(int)m.Class] |= 1 << (int)it.Legendary;
            }
        }

        /// <summary>A slot that had nobody fighting now has: full health, unless the party is down.</summary>
        private void StepIn(int slot)
        {
            var u = Heroes[slot];
            u.Hp = RespawnTimer > 0 ? 0 : u.MaxHp;
            u.Cooldown = 0.5; u.PoisonTimer = 0; u.PoisonDps = 0;
        }

        /// <summary>Only free slots can be emptied (a home slot always has its class's rat).</summary>
        public bool CanUnassignSlot(int slot) { return SlotOpen(slot) && !IsHomeSlot(slot) && !SlotEmpty(slot); }

        /// <summary>Send a free slot's rat back to the burrow with its level. Their gear goes to whoever it suits, else the bag (QA2-06: on an empty seat nobody could see or reach it).</summary>
        public bool UnassignSlot(int slot)
        {
            if (!CanUnassignSlot(slot)) return false;
            var m = SlotMember(slot);
            if (m != null) m.Level = S.HeroLevels[slot];
            int cls = (int)SlotClass(slot);
            Seat(null, slot, 0);
            ClearEmptySeats();
            RefreshHeroStats(false);
            Events.Add(new GameEvent { Type = GameEventType.MemberAssigned, Time = S.PlayTime, A = cls, Slot = slot, V = 0, S = "" }); // V=0, S="": the slot is empty now
            return true;
        }

        /// <summary>Nothing stays on a seat nobody sits in.</summary>
        private void ClearEmptySeats()
        {
            for (int slot = HeroDef.Count; slot < GameState.MaxPartySlots; slot++)
            {
                if (slot < PartySlots && !SlotEmpty(slot)) continue;
                for (int k = 0; k < 3; k++)
                {
                    var it = S.GetEquippedAt(slot, (ItemSlot)k);
                    if (it == null) continue;
                    S.SetEquippedAt(slot, (ItemSlot)k, null);
                    it.Pinned = false;
                    if (!TryAutoEquip(it)) PutAway(it, true);
                }
            }
        }

        public bool CanSwapSlots(int a, int b)
        {
            if (a == b || !SlotOpen(a) || !SlotOpen(b)) return false;
            Member ma = SlotMember(a), mb = SlotMember(b);
            if (ma == null && mb == null) return false;
            // a home slot can neither stand empty nor hand its "not hired yet" to a free slot
            if ((IsHomeSlot(a) && !S.IsHiredAt(a)) || (IsHomeSlot(b) && !S.IsHiredAt(b))) return false;
            return (ma == null ? !IsHomeSlot(b) : Fits(ma, b)) && (mb == null ? !IsHomeSlot(a) : Fits(mb, a));
        }

        /// <summary>Two slots trade rats (levels go along; gear, hat and row stay with the slot).</summary>
        public bool SwapSlots(int a, int b)
        {
            if (!CanSwapSlots(a, b)) return false;
            Member ma = SlotMember(a), mb = SlotMember(b);
            int la = S.HeroLevels[a], lb = S.HeroLevels[b];
            Seat(mb, a, lb); Seat(ma, b, la);
            // moving to a seat nobody sat in: the gear comes along instead of staying on the empty one
            if (ma == null || mb == null)
                for (int k = 0; k < 3; k++) { var it = S.Equipped[a * 3 + k]; S.Equipped[a * 3 + k] = S.Equipped[b * 3 + k]; S.Equipped[b * 3 + k] = it; }
            RefreshHeroStats(false);
            if (la == 0) StepIn(a);
            if (lb == 0) StepIn(b);
            foreach (int s in new[] { a, b })
            {
                var m = SlotMember(s);
                Events.Add(new GameEvent { Type = GameEventType.MemberAssigned, Time = S.PlayTime, A = (int)SlotClass(s), Slot = s, V = S.HeroLevels[s], S = m == null ? "" : m.Id.ToString() });
            }
            return true;
        }

        /// <summary>Free slots take the class of whoever stands in them.</summary>
        private void SyncSlots()
        {
            for (int i = HeroDef.Count; i < Heroes.Length; i++)
            {
                var m = SlotMember(i);
                if (m == null || m.Class == Heroes[i].Class) continue;
                Heroes[i].Class = m.Class;
                Heroes[i].Key = HeroDef.Get(m.Class).Key;
            }
        }

        // ------------------------------------------------------------------ the expedition table (village building; ore)

        public bool TableUnlocked { get { return S.Prestiges >= Balance.TableUnlockPrestiges; } }
        public int TableLevel { get { return S.ExpeditionTable; } }
        public int TableMaxLevel { get { return Math.Min(GameState.MaxExpeditionTable, Balance.TableCost.Length); } }
        /// <summary>Ore for the next level (0 at the top level).</summary>
        public double TableUpgradeCost { get { return TableLevel >= TableMaxLevel ? 0 : Balance.TableCost[TableLevel]; } }
        public bool CanUpgradeTable() { return TableUnlocked && TableLevel < TableMaxLevel && S.Ore >= TableUpgradeCost; }

        /// <summary>One more seat at the table: the next free party slot opens (for good, like every village building). It starts empty.</summary>
        public bool UpgradeTable()
        {
            if (!CanUpgradeTable()) return false;
            double cost = TableUpgradeCost;
            S.Ore -= cost;
            if (_autoSpending) _autoOreSpent += cost;
            int slot = PartySlots;
            S.ExpeditionTable++;
            S.Party[slot] = 0; S.HeroLevels[slot] = 0;
            RefreshHeroStats(false);
            Events.Add(new GameEvent { Type = GameEventType.SlotUnlocked, Time = S.PlayTime, A = slot, Slot = slot, V = S.ExpeditionTable });
            return true;
        }

        // ------------------------------------------------------------------ slot settings

        /// <summary>Cosmetic hat of a slot (-1 = none).</summary>
        public int SlotHat(int slot) { return S.HeroHats[slot]; }
        public void SetSlotHat(int slot, int hat) { S.HeroHats[slot] = Hats.IsUnlocked(S, hat) ? hat : -1; }

        /// <summary>Does auto-training spend gold on this slot?</summary>
        public bool SlotAutoOn(int slot) { return AutoPlayer.SlotWeight(S.HeroAutoWeights, slot, SlotClass(slot)) > 0; }
        public void SetSlotAuto(int slot, bool on)
        {
            if (S.HeroAutoWeights.Length != MaxPartySlots) return;
            S.HeroAutoWeights[slot] = on ? AutoPlayer.DefaultSlotWeights()[slot] : 0;
        }
    }
}
