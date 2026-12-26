using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    /// <summary>
    /// The boss chest's moment (loot L1 after 2026-12-19: no picking — "고르지 말아야지", notes/game-feel.md 5).
    /// A chest opens by itself the moment it is earned; this shows it: the open chest pops up under the dock's notice
    /// board for a few seconds with a hop, and a toast says what came out and who wears it. Also the synergy-tier words.
    /// Nothing to click: it never waits for the player.
    /// </summary>
    public sealed class LootChest : MonoBehaviour
    {
        private const float Show = 3f; // seconds the open chest stays on the ground

        private UiRoot _ui;
        private BattleView _battle;
        private Image _art;
        private RectTransform _rt;
        private float _shown, _laidK = -1;

        public Game G { get { return _ui.Game; } }

        /// <summary>Called by UiRoot right after the dock is built (the dock's rect is the parent).</summary>
        public void Init(UiRoot ui, BattleView battle)
        {
            _ui = ui;
            _battle = battle;
            _rt = UiKit.Rect("LootChest", transform);
            _art = UiKit.Image("Art", _rt, Color.white);
            _art.raycastTarget = false;
            UiKit.Place(_art.rectTransform, 0, 0, 1, 1);
            _art.sprite = SpriteFactory.Get("chest_0_open");
            _ui.Runner.OnEvent += OnEvent;
            Layout();
            _rt.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_ui != null && _ui.Runner != null) _ui.Runner.OnEvent -= OnEvent;
        }

        private float K { get { return _battle.Zoom * 3f; } } // canvas units per dock art pixel (Dock.K)

        /// <summary>Under the notice board, between its legs, at the fighters' art density (half the dock's).</summary>
        private void Layout()
        {
            float k = K;
            _laidK = k;
            float s = k / 2f;
            var board = WorldArt.DockBoard;
            float w = 30 * s, h = 26 * s;
            float x = (board.x + board.width / 2f) * k - w / 2f;
            UiKit.PlaceAt(_rt, 0, 0, Mathf.Round(x), 0, w, h, 0, 0);
        }

        private void Update()
        {
            if (_ui != null && _ui.Game != null) News();
            if (_ui == null || _battle == null || _shown <= 0) return;
            if (Mathf.Abs(K - _laidK) > 0.001f) Layout();
            _shown -= Time.unscaledDeltaTime;
            if (_shown <= 0) { _rt.gameObject.SetActive(false); return; }
            // one hop as it lands (first 0.35 s), then it just sits there open
            float t = Show - _shown;
            float lift = t < 0.35f ? Mathf.Round(Mathf.Sin(t / 0.35f * Mathf.PI) * 3) * (K / 2f) : 0f; // whole art pixels
            _art.rectTransform.anchoredPosition = new Vector2(0, lift);
        }

        private void OnEvent(GameEvent e)
        {
            if (!this) { if (_ui != null && _ui.Runner != null) _ui.Runner.OnEvent -= OnEvent; return; } // left behind by a UI rebuild
            switch (e.Type)
            {
                case GameEventType.ChestOpened:
                    _shown = Show;
                    _rt.gameObject.SetActive(true);
                    _ui.Toast(Opened(e), 6f);
                    break;
                case GameEventType.GearUpgraded: Upgraded(e); break;
                case GameEventType.BagOverflow: Overflowed(e); break;
                case GameEventType.SynergyTierUp:
                    {
                        var tag = (KeywordTag)Mathf.Clamp(e.A, 0, KeywordDef.TagCount - 1);
                        int tier = Mathf.Clamp((int)e.V, 1, 3);
                        _ui.Toast(UiKit.Rich(Loc.F("synergy_toast", Loc.Get(KeywordDef.TagLocKey(tag)), tier, KeywordDef.TierText(tag, tier)), UiKit.Good), 6f);
                        break;
                    }
            }
        }

        /// <summary>"Boss chest: Item → Hero" (or → bag), or the rat that came out of it.</summary>
        private string Opened(GameEvent e)
        {
            if (e.S == "-1")
            {
                Member newest = null;
                foreach (var m in G.S.Members) if (m != null && (newest == null || m.Id > newest.Id)) newest = m;
                if (newest != null) return UiKit.Rich(Loc.Get("chest_title"), UiKit.Accent) + "  " + Loc.F("chest_toast_member", MemberDef.NameOf(newest));
            }
            Item it = null; HeroClass? on = null;
            long id = G.S.NextItemId - 1;
            for (int h = 0; h < G.PartySlots && it == null; h++) // party slots: a free seat wears gear too (F3b)
                for (int sl = 0; sl < 3; sl++)
                {
                    var x = G.SlotEquipped(h, (ItemSlot)sl);
                    if (x != null && x.Id == id) { it = x; on = G.SlotClass(h); break; }
                }
            if (it == null) foreach (var x in G.S.Inventory) if (x.Id == id) it = x;
            if (it == null) return UiKit.Rich(Loc.Get("chest_title"), UiKit.Accent); // salvaged on a full bag: just say it happened
            string who = on.HasValue ? ShortName(on.Value) : Loc.Get("chest_bag");
            string gain = "";
            if (_up != null && _up.Id == id) { gain = "  ·  " + UiKit.Rich(_up.Gain, UiKit.Good); _up = null; _upAt = Time.unscaledTime; } // one line says both
            return UiKit.Rich(Loc.Get("chest_title"), UiKit.Accent) + "  " +
                   Loc.F("chest_toast_picked", UiKit.Rich(Loc.ItemName(it), UiKit.RarityColors[(int)it.Rarity]) + Star(it), who) + gain;
        }

        // ------------------------------------------------------------------ gear news (gear-share-plan 4-6): an upgrade the party
        // feels, and keyword gear a full bag melted. Both can come in bursts: one line a minute (three for the bag), the rest held

        private sealed class Upgrade { public long Id; public double V; public string Text, Gain; }
        public const float UpgradeEvery = 60f, OverflowEvery = 180f;
        public const double QuietFrom = 1.5; // "important only": the big ones
        private Upgrade _up;                 // the best one not told yet
        private float _upAt = -999f, _bagAt = -999f;
        private int _melted; private double _meltedOre; private string _meltedName;

        private static string Star(Item it) { return it.Stars > 0 ? " " + GearTab.StarMark(it.Stars) : ""; }

        private void Upgraded(GameEvent e)
        {
            if (UiRoot.QuietToasts && e.V < QuietFrom || _up != null && _up.V >= e.V) return;
            var p = (e.S ?? "").Split(':');
            long id;
            if (p.Length < 3 || !long.TryParse(p[0], out id)) return;
            Item it = null;
            foreach (var x in G.S.Equipped) if (x != null && x.Id == id) it = x;
            if (it == null) foreach (var x in G.S.Inventory) if (x.Id == id) it = x;
            if (it == null || e.Slot < 0 || e.Slot >= G.PartySlots) return;
            string what = Loc.Get(p[2] == "h" ? "gear_upgrade_hp" : "gear_upgrade_dmg"), pct = NumberFormat.Short(System.Math.Round((e.V - 1) * 100));
            _up = new Upgrade
            {
                Id = id, V = e.V, Gain = Loc.F("gear_upgrade_gain", what, pct),
                Text = Loc.F("gear_upgrade_toast", UiKit.Rich(GearTab.BaseName(it), UiKit.RarityColors[(int)it.Rarity]) + Star(it), GearTab.ShortName(G, e.Slot), what, pct),
            };
        }

        private void Overflowed(GameEvent e)
        {
            var p = (e.S ?? "").Split(':');
            int part, seed;
            if (UiRoot.QuietToasts || p.Length < 3 || !int.TryParse(p[1], out part) || !int.TryParse(p[2], out seed)) return;
            _melted++; _meltedOre += e.V;
            _meltedName = UiKit.Rich(GearTab.BaseName(new Item { Slot = (ItemSlot)part, NameSeed = seed }), UiKit.RarityColors[Mathf.Clamp(e.A, 0, 4)]);
        }

        /// <summary>Says what is held once its time has come (a frame after the event: a chest's own line may have said it).</summary>
        private void News()
        {
            if (_up != null && Time.unscaledTime - _upAt >= UpgradeEvery) { _ui.Toast(_up.Text, 6f); _up = null; _upAt = Time.unscaledTime; }
            if (_melted > 0 && Time.unscaledTime - _bagAt >= OverflowEvery)
            {
                _ui.Toast(_melted == 1 ? Loc.F("bag_overflow", _meltedName, NumberFormat.Short(_meltedOre)) : Loc.F("bag_overflow_n", _melted, NumberFormat.Short(_meltedOre)), 6f);
                _melted = 0; _meltedOre = 0; _bagAt = Time.unscaledTime;
            }
        }

        private static string ShortName(HeroClass h)
        {
            var parts = Loc.HeroName(h).Split(' ');
            return parts[parts.Length - 1];
        }
    }
}
