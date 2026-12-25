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
            return UiKit.Rich(Loc.Get("chest_title"), UiKit.Accent) + "  " +
                   Loc.F("chest_toast_picked", UiKit.Rich(Loc.ItemName(it), UiKit.RarityColors[(int)it.Rarity]), who);
        }

        private static string ShortName(HeroClass h)
        {
            var parts = Loc.HeroName(h).Split(' ');
            return parts[parts.Length - 1];
        }
    }
}
