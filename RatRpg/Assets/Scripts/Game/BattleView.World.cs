using System.Collections.Generic;
using RatRpg.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RatRpg.Unity
{
    // The diorama around the fight (redesign R3): far and middle silhouettes that slide while the party marches, a
    // bumpy ground edge, and things standing on the ground over the whole width, left to right:
    // camp burrows → signpost → (the party and the enemies) → zone flags → the next zone's entrance.
    // Units inside the layers: 3 per art pixel, magnified by Zoom like the fighters, so everything is whole pixels.
    public sealed partial class BattleView
    {
        private RectTransform _far, _mid, _edge, _props, _scenery, _endLayer;
        // trees, bushes and grass bits ride with the ground while the party marches (12-20: they stood still while the
        // ground and hills slid — "foreground trees don't move with the scroll"); one pattern of width _sceneryPeriod
        // laid twice and slid round, like the repeating layers. Camp, sign, flags and gate stay put: they are the map.
        private readonly List<Image> _sceneryImgs = new List<Image>();
        private int _sceneryUsed;
        private int _sceneryPeriodPx = 1;
        private readonly List<Image> _farImgs = new List<Image>(), _midImgs = new List<Image>(), _edgeImgs = new List<Image>();
        private readonly List<Image> _propImgs = new List<Image>();
        private int _propsUsed;
        private (string, int, int, int, int, int, int, int) _worldKey;
        private bool _worldDirty = true;
        private readonly int[] _camp = new int[4];
        private float _march; // art pixels marched (time-based: only while Game.Marching)
        private int _marchStep; // whole art pixels the ground moved this frame
        private const float MarchSpeed = 40f; // art px per second for the near ground; far layers slower

        private const float U = 3f; // layer units per art pixel

        /// <summary>Canvas units the dock building takes at the right end (UiRoot hands it in); the world stays left of it.</summary>
        public System.Func<float> DockReserve;
        /// <summary>The feet line in canvas units above the strip's bottom (where things on the ground stand).</summary>
        public float FeetY { get { return (GroundY - U) * Zoom; } }

        /// <summary>Builds the layer containers in drawing order: far, mid, edge (behind the ground tiles), then props.</summary>
        private void InitWorldBack()
        {
            _backClip = ClipLayer("BackClip"); _edgeClip = ClipLayer("EdgeClip");
            _far = WorldLayer("Far", _backClip);
            _mid = WorldLayer("Mid", _backClip);
            _edge = WorldLayer("GroundEdgeLayer", _edgeClip); // under the tiles: their grass tufts stay in front of the bumps
        }

        // ---- the strip's own ends (UI-09): where it stops short of the screen's edge the ground breaks off (C's
        // "ground_<biome>_end") instead of being cut straight down. The layers behind stop a little earlier, so what is
        // still cut straight (hills, clouds) ends over the turf's lip; the bumps stop where the piece has its own.
        private RectTransform _backClip, _edgeClip, _tileClip;
        private readonly Image[] _ends = new Image[2]; // left, right
        private readonly bool[] _endOn = new bool[2];
        private string _endArtOf;
        private bool _endArt;
        private (string, int, int, int, bool, bool) _endKey;
        private const float HdPx = TileW / 32f, EndBack = 6 * HdPx, EndBumps = 16 * HdPx;

        private RectTransform ClipLayer(string name)
        {
            var rt = UiKit.Rect(name, _rt);
            UiKit.Place(rt, 0, 0, 1, 1);
            rt.gameObject.AddComponent<RectMask2D>();
            return rt;
        }

        /// <summary>Does the strip stop before the screen does, on the left and on the right? Only see-through: an opaque window ends with its frame.</summary>
        private void FindEnds(out bool left, out bool right)
        {
            left = right = false;
            if (_endArtOf != _biomeKey) { _endArtOf = _biomeKey; _endArt = PixelArt.Get("ground_" + _biomeKey) != null && PixelArt.Get("ground_" + _biomeKey + "_end") != null; } // asked every frame: no new strings
            if (!_transparent || !_endArt) return;
            var run = _ui.Runner;
            if (run != null && run.FullCanvas) { var w = run.WorldRect; left = w.X > 1; right = w.X + w.W < Screen.width - 1; }
            else left = right = Screen.width < Screen.currentResolution.width - 1; // a window of the strip's own size
        }

        private void LayoutEnds()
        {
            if (_tileClip == null || string.IsNullOrEmpty(_biomeKey)) return;
            bool left, right;
            FindEnds(out left, out right);
            int march = (int)_march % 16, across = (int)(_rt.rect.width / Zoom / HdPx + 0.01f); // whole art pixels, or the piece would sit between the tiles' pixels
            var key = (_biomeKey, march, across, _zoomInUse, left, right);
            if (key == _endKey) return;
            _endKey = key;
            _endOn[0] = left; _endOn[1] = right;
            Clip(_backClip, EndBack); Clip(_edgeClip, EndBumps); Clip(_tileClip, TileW);
            for (int i = 0; i < 2; i++)
            {
                if (_ends[i] == null)
                {
                    if (!_endOn[i]) continue;
                    _ends[i] = UiKit.Image("GroundEnd", _endLayer, _tiles.Count > 0 ? _tiles[0].color : Color.white);
                }
                _ends[i].gameObject.SetActive(_endOn[i]);
                if (!_endOn[i]) continue;
                int at = i == 0 ? 0 : across - 32;
                _ends[i].sprite = WorldArt.GroundEnd(_biomeKey, (((at + march * 2) % 32) + 32) % 32, i == 0); // the tiles' pattern goes on into it, marching too
                UiKit.PlaceAt(_ends[i].rectTransform, 0, 0, at * HdPx, GroundY + TileSurface, TileW, TileH, 0, 1);
            }
        }

        /// <summary>Cuts what lies in this layer that far from the strip's broken ends (not at an end that is the screen's edge).</summary>
        private void Clip(RectTransform clip, float inset)
        {
            UiKit.Place(clip, 0, 0, 1, 1, _endOn[0] ? inset * Zoom : 0f, 0, _endOn[1] ? inset * Zoom : 0f, 0);
        }

        /// <summary>A sliding layer's place inside its clip: the clip's left edge moved in, the picture did not.</summary>
        private float ClipShift(float inset) { return _endOn[0] ? -inset * Zoom : 0f; }

        private void InitWorldFront()
        {
            _endLayer = WorldLayer("GroundEnds"); // over the tiles, under everything that stands on them
            _scenery = WorldLayer("Scenery"); // behind the camp, sign and flags
            _props = WorldLayer("Props");
            _critterLayer = WorldLayer("Critters");
        }

        private RectTransform WorldLayer(string name, RectTransform parent = null)
        {
            var rt = UiKit.Rect(name, parent != null ? parent : _rt);
            UiKit.Place(rt, 0, 0, 1, 1);
            rt.pivot = Vector2.zero;
            return rt;
        }

        private void ZoomWorld(Vector3 v)
        {
            if (_far == null) return;
            _far.localScale = v; _mid.localScale = v; _edge.localScale = v; _props.localScale = v; _scenery.localScale = v; _endLayer.localScale = v; _critterLayer.localScale = v;
            _worldDirty = true;
        }

        /// <summary>Enough copies of a repeating layer to cover the width plus one period for sliding.</summary>
        private void FillLayer(RectTransform layer, List<Image> imgs, Sprite sp, string name, float y, Color tint, float widthUnits)
        {
            int need = (int)System.Math.Ceiling(widthUnits / (WorldArt.Period * U)) + 1;
            while (imgs.Count < need) imgs.Add(UiKit.Image(name, layer, Color.white));
            for (int i = 0; i < imgs.Count; i++)
            {
                var img = imgs[i];
                img.gameObject.SetActive(i < need && sp != null);
                img.sprite = sp;
                img.color = tint;
                if (sp != null) UiKit.PlaceAt(img.rectTransform, 0, 0, i * WorldArt.Period * U, y, sp.rect.width * U * WorldArt.UnitScale(sp), sp.rect.height * U * WorldArt.UnitScale(sp), 0, 0);
            }
        }

        /// <summary>Far and mid tints per biome: mid-tone (they must show on light and dark desktops), alpha under 0.5 so they never read as a filled band.</summary>
        private void BiomeTints(out Color far, out Color mid)
        {
            switch (_biomeKey)
            {
                case "mushroom": far = new Color(0.72f, 0.6f, 0.92f, 0.44f); mid = new Color(0.36f, 0.5f, 0.3f, 0.48f); break;
                case "sewer": far = new Color(0.56f, 0.68f, 0.66f, 0.42f); mid = new Color(0.32f, 0.4f, 0.36f, 0.48f); break;
                case "catcastle": far = new Color(0.76f, 0.66f, 0.88f, 0.44f); mid = new Color(0.5f, 0.56f, 0.4f, 0.48f); break;
                case "owltower": far = new Color(0.5f, 0.54f, 0.8f, 0.44f); mid = new Color(0.26f, 0.34f, 0.4f, 0.48f); break;
                default: far = new Color(0.56f, 0.72f, 0.9f, 0.4f); mid = new Color(0.36f, 0.6f, 0.32f, 0.48f); break;
            }
        }

        private Image _sign;
        public RectTransform SignRect { get { return _sign != null ? _sign.rectTransform : null; } }
        public RectTransform CartRect { get { return _cart != null ? (RectTransform)_cart.transform : null; } }
        /// <summary>Where the dock begins, in strip units (preview checks).</summary>
        public float DockEdge { get { return _rt.rect.width - (DockReserve != null ? DockReserve() : 0f); } }
        public RectTransform PupRect { get { return _pup != null ? (RectTransform)_pup.transform : null; } }

        /// <summary>Is the pointer over the signpost (its hover tells the zone and goal)?</summary>
        private bool SignHit(Vector2 screenPos)
        {
            if (_sign != null && _sign.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(_sign.rectTransform, screenPos, null)) return true;
            return _goalRing != null && _goalRing.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(_goalRing.rectTransform, screenPos, null); // the goal badge (G6)
        }

        /// <summary>A piece of the sliding scenery (trees, bushes, grass bits): same placement as <see cref="Prop"/>.</summary>
        private Image SceneProp(Sprite sp, float x, float y)
        {
            if (_sceneryUsed == _sceneryImgs.Count) _sceneryImgs.Add(UiKit.Image("Prop", _scenery, Color.white));
            var img = _sceneryImgs[_sceneryUsed++];
            img.gameObject.SetActive(sp != null);
            img.sprite = sp;
            img.color = _tintNow;
            img.raycastTarget = false;
            if (sp != null) UiKit.PlaceAt(img.rectTransform, 0, 0, (float)System.Math.Round(x / U) * U, y, sp.rect.width * U * WorldArt.UnitScale(sp), sp.rect.height * U * WorldArt.UnitScale(sp), 0.5f, 0);
            return img;
        }

        private Image Prop(Sprite sp, float x, float y, float scale = 1f)
        {
            if (_propsUsed == _propImgs.Count) _propImgs.Add(UiKit.Image("Prop", _props, Color.white));
            var img = _propImgs[_propsUsed++];
            img.gameObject.SetActive(sp != null);
            img.sprite = sp;
            img.color = _tintNow;
            img.raycastTarget = false;
            if (sp != null) UiKit.PlaceAt(img.rectTransform, 0, 0, (float)System.Math.Round(x / U) * U, y, sp.rect.width * U * WorldArt.UnitScale(sp) * scale, sp.rect.height * U * WorldArt.UnitScale(sp) * scale, 0.5f, 0);
            SyncLit(img); // windows light up at dusk and night
            return img;
        }

        /// <summary>Lays the world out again when the width, zoom, biome, camp or flags changed.</summary>
        private void LayoutWorld()
        {
            if (_far == null || string.IsNullOrEmpty(_biomeKey)) return;
            var g = G;
            float wUnits = _rt.rect.width / Zoom; // the strip's width in layer units
            float dockU = DockReserve != null ? DockReserve() / Zoom : 0f;
            var flags = Goals.Flags(g);
            var camp = _camp;
            for (int i = 0; i < camp.Length; i++) camp[i] = Goals.BuildingStage(g.S, (BuildingType)i);
            // plain values, compared every frame (it was a 17-piece string: ~500 bytes of garbage a frame)
            var key = (_biomeKey, Mathf.RoundToInt(wUnits), _zoomInUse, Mathf.RoundToInt(SceneOffset), ((camp[0] * 16 + camp[1]) * 16 + camp[2]) * 16 + camp[3], flags.Cleared * 1000 + flags.Current, Mathf.RoundToInt(dockU), Mathf.RoundToInt(_partyBack));
            if (!_worldDirty && key == _worldKey) return;
            _worldDirty = false;
            _worldKey = key;

            Color far, mid;
            BiomeTints(out far, out mid);
            var farSp = PhaseBand(WorldArt.Far(_biomeKey), "far"); var midSp = PhaseBand(WorldArt.Mid(_biomeKey), "mid"); // dawn/dusk/night bands (C)
            if (WorldArt.Coloured(farSp)) far = new Color(1f, 1f, 1f, 0.5f); // already painted in the biome's pastels [cross:C]
            if (WorldArt.Coloured(midSp)) mid = new Color(1f, 1f, 1f, 0.5f);
            FillLayer(_far, _farImgs, farSp, "Far", GroundY - 2 * U, far, wUnits);
            FillLayer(_mid, _midImgs, midSp, "Mid", GroundY - 2 * U, mid, wUnits);
            FillLayer(_edge, _edgeImgs, WorldArt.Edge(_biomeKey), "GroundEdge", GroundY - 3 * U, Color.white, wUnits);

            _propsUsed = 0;
            _sway.Clear();
            float feet = GroundY - U; // props stand one art pixel into the grass
            float fieldR = SceneOffset / Zoom + DesignWidth;
            float fieldL = SceneOffset / Zoom - (PartyBack - _partyBack); // five or six rats reach further left: the sign and the camp make room
            var taken = new List<Vector2>(); // occupied [x0, x1] spans for the fillers

            // signpost right behind the party (R5 hangs the zone name and goal on it)
            var signSp = WorldArt.Sign();
            float signX = Mathf.Max(fieldL + 4, signSp.rect.width * U * WorldArt.UnitScale(signSp) / 2f); // six rats on a short strip: it stands half behind the last one, not off the strip
            _sign = Prop(signSp, signX, feet);
            _signIsHd = _sign.sprite != null && _sign.sprite.name.StartsWith("hd_sign"); // (a sprite's name is a new string each time)
            _sign.raycastTarget = true; // hover: zone, goal, status (R5: the header's words moved here)
            if (_sign.GetComponent<TooltipSource>() == null) UiKit.Tooltip(_sign, SignText);
            taken.Add(new Vector2(signX - 30, signX + 30));

            // camp: the village burrows, nearest the party first, as far left as there is room
            float x = fieldL - 24;
            int[] order = { (int)BuildingType.Forge, (int)BuildingType.TrainingHall, (int)BuildingType.Granary, (int)BuildingType.Treasury };
            foreach (int b in order)
            {
                var sp = WorldArt.House((BuildingType)b, camp[b], _biomeKey); // the camp wears the biome
                float half = sp.rect.width * U * WorldArt.UnitScale(sp) / 2;
                if (x - 2 * half < 0) break; // the whole burrow on screen
                Prop(sp, x - half, feet);
                taken.Add(new Vector2(x - 2 * half, x));
                x -= 2 * half + 2 * U;
            }

            // zone flags past the enemies, then the next zone's entrance at the far right
            float right = wUnits - dockU; // the gate and flags stay left of the dock building
            var gate = WorldArt.Gate(_biomeKey);
            float gateW = gate.rect.width * U * WorldArt.UnitScale(gate);
            bool roomRight = right - fieldR > gateW + 40;
            if (roomRight)
            {
                Prop(gate, right - gateW / 2 - 6, feet);
                taken.Add(new Vector2(right - gateW - 12, right));
                float span = right - gateW - 24 - (fieldR + 8);
                // planted and upcoming flags are small, the stage being fought for and the boss flag full size,
                // with a little jitter so they don't read as a fence; if they don't fit, the oldest planted ones go first
                System.Func<int, bool> big = i => i == flags.Current || i == flags.Total - 1;
                int first = 0;
                float need = 0;
                for (int i = 0; i < flags.Total; i++) need += big(i) ? 44 : 22;
                while (need > span && first < flags.Current) { need -= big(first) ? 44 : 22; first++; }
                float fx = fieldR + 8 + Mathf.Max(0, (span - need) / 2);
                for (int i = first; i < flags.Total && need <= span + 0.5f; i++)
                {
                    float w = big(i) ? 44 : 22;
                    int state = i < flags.Cleared ? 2 : i == flags.Current ? 1 : 0;
                    float jitter = ((i * 37) % 7 - 3) * U * (big(i) ? 0 : 1);
                    var flagImg = Prop(WorldArt.Flag(state, i == flags.Total - 1), fx + w / 2 + jitter, feet, big(i) ? 1f : 0.5f);
                    if (_stageCleared && i == flags.Cleared - 1) { _popFlag = flagImg; _popFlagY = feet; _popFlagT = 0.25f; } // just planted (G2)
                    taken.Add(new Vector2(fx, fx + w));
                    fx += w;
                }
            }

            for (int i = _propsUsed; i < _propImgs.Count; i++) _propImgs[i].gameObject.SetActive(false);

            // the sliding scenery: one pattern a whole number of ground tiles wide (>= the strip), laid twice. At rest
            // (march 0) the trees keep clear of the fighters' field and of the camp/sign/flags as before; once the party
            // marches they ride past behind all of it, like the ground under it.
            _sceneryUsed = 0;
            float period = (float)System.Math.Ceiling(Mathf.Max(wUnits, 160f) / (16 * U)) * 16 * U;
            _sceneryPeriodPx = Mathf.Max(1, Mathf.RoundToInt(period / U));
            int seed = 0; // from the name's letters: string.GetHashCode differs per process on .NET, so the same preview seed drew other trees
            foreach (char ch in _biomeKey) seed = (seed * 31 + ch) & 0xffff;
            var rng = new System.Random(seed);
            var trees = new List<KeyValuePair<Sprite, float>>();
            for (float fx = 30; fx < period - 20; fx += 70 + (float)rng.NextDouble() * 50)
            {
                bool inField = fx > fieldL + 40 && fx < fieldR - 20;
                bool tree = rng.NextDouble() < 0.55;
                var sp = inField ? null : tree ? WorldArt.Tree(_biomeKey, rng.Next(2)) : WorldArt.Bush(_biomeKey);
                if (sp == null) continue;
                float half = sp.rect.width * U * WorldArt.UnitScale(sp) / 2;
                bool clash = false;
                foreach (var t in taken) if (fx + half > t.x && fx - half < t.y) { clash = true; break; }
                if (clash) continue;
                trees.Add(new KeyValuePair<Sprite, float>(sp, fx));
                taken.Add(new Vector2(fx - half, fx + half));
            }
            for (int copy = 0; copy < 2; copy++)
                foreach (var t in trees) SceneProp(t.Key, t.Value + copy * period, feet);
            // small things in the grass everywhere (in front of the bumps, behind the feet): flowers, rocks, mushrooms, pipes
            string[] deco = GroundDeco();
            var bits = new List<KeyValuePair<Sprite, float>>();
            for (float fx = 16, k = 0; fx < period - 10; fx += 44 + (float)rng.NextDouble() * 40, k++)
            {
                var sp = SpriteFactory.Get("hd_prop_" + deco[(int)k % deco.Length]) ?? SpriteFactory.Get("prop_" + deco[(int)k % deco.Length]); // hd = content art [cross:C]
                if (sp != null) bits.Add(new KeyValuePair<Sprite, float>(sp, fx));
            }
            for (int copy = 0; copy < 2; copy++)
                foreach (var b in bits)
                {
                    float bx = b.Value + copy * period;
                    var deco1 = SceneProp(b.Key, bx, feet - U);
                    AddSway(deco1, b.Key.name, (b.Value * 0.137f) % 1f); // grass and flowers rock (C "_b" frames)
                }
            for (int i = _sceneryUsed; i < _sceneryImgs.Count; i++) _sceneryImgs[i].gameObject.SetActive(false);
            _stageCleared = false;
        }

        private string[] GroundDeco()
        {
            switch (_biomeKey)
            {
                case "mushroom": return new[] { "deco_mushroom", "deco_grass", "deco_fern", "deco_mushroom" };
                case "sewer": return new[] { "deco_rock", "deco_puddle", "deco_grate" };
                case "catcastle": return new[] { "deco_brick", "deco_rock", "deco_yarn" };
                case "owltower": return new[] { "deco_rock", "deco_books", "deco_feather" };
                default: return new[] { "deco_grass", "deco_flower", "deco_rock", "deco_clover" };
            }
        }

        /// <summary>While the party marches between stages the far layers slide slower than the near ground.</summary>
        private void SlideWorld(float dt)
        {
            if (_far == null) return;
            int before = (int)_march;
            if (G.Marching && !PartyCheering) _march += dt * MarchSpeed;
            _marchStep = (int)_march - before;
            LayoutEnds();
            Slide(_far, 0.2f, EndBack); Slide(_mid, 0.45f, EndBack); Slide(_edge, 1f, EndBumps);
            if (_scenery != null) { _scenery.anchoredPosition = new Vector2(-((int)_march % _sceneryPeriodPx) * U * Zoom, 0); HideOverEnds(); } // with the ground
            int t = (int)_march % 16; // the 16-px ground tile
            _groundTiles.anchoredPosition = new Vector2(-t * U * Zoom + ClipShift(TileW), 0);
        }

        /// <summary>A tree or stone never hangs over a broken end, nor is it cut there: it is gone while it would.</summary>
        private void HideOverEnds()
        {
            float slid = ((int)_march % _sceneryPeriodPx) * U, from = _endOn[0] ? 2 * HdPx : float.MinValue, to = _endOn[1] ? _rt.rect.width / Zoom - 2 * HdPx : float.MaxValue;
            for (int i = 0; i < _sceneryUsed; i++)
            {
                var im = _sceneryImgs[i];
                float x = im.rectTransform.anchoredPosition.x - slid, half = im.rectTransform.sizeDelta.x / 2f;
                bool whole = x - half >= from && x + half <= to || x + half < from || x - half > to;
                if (im.enabled != whole) im.enabled = whole;
            }
        }

        private void Slide(RectTransform layer, float speed, float inset)
        {
            int s = (int)(_march * speed) % WorldArt.Period; // whole art pixels only
            layer.anchoredPosition = new Vector2(-s * U * Zoom + ClipShift(inset), 0);
        }
    }
}
