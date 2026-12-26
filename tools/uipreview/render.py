"""Render the draw lists exported by the UI preview into PNG screenshots.
Approximate: real Unity text metrics and layout differ slightly. Also reports text that overflows its box.
usage: python3 render.py <dir with *.json> [--strict]        (RENDER_JOBS=<n>: that many shots at once, default 1)
"""
import contextlib, io, json, os, re, sys
from PIL import Image, ImageDraw, ImageFont

FONT = "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc"
_HERE = os.path.dirname(os.path.abspath(__file__))
# the game's pixel faces (C: Galmuri, OFL): sharp at whole multiples of their design size
PIXEL = {n: (os.path.join(_HERE, "..", "..", "RatRpg", "Assets", "Resources", "Fonts", n + ".ttf"), px)
         for n, px in (("Galmuri11", 12), ("Galmuri9", 10), ("Galmuri7", 8), ("Galmuri14", 15))}
_fonts, _cmaps = {}, {}
def font(size, name=""):
    size = max(6, int(round(size)))
    key = (name if name in PIXEL and os.path.exists(PIXEL[name][0]) else "", size)
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(PIXEL[key[0]][0], size) if key[0] else ImageFont.truetype(FONT, size, index=1)  # index 1 = KR
    return _fonts[key]

def sharp(size, name):
    """True when a pixel face is drawn at a whole multiple of its design size (drawn without smoothing, like Unity's point filter)."""
    return name in PIXEL and int(round(size)) % PIXEL[name][1] == 0

def cmap(name):
    """Characters a pixel face has (needs fontTools; without it every character counts as present)."""
    if name not in _cmaps:
        try:
            from fontTools.ttLib import TTFont
            _cmaps[name] = set(TTFont(PIXEL[name][0]).getBestCmap().keys())
        except Exception:
            _cmaps[name] = None
    return _cmaps[name]

def missing(s, name):
    cm = cmap(name) if name in PIXEL else None
    return "" if cm is None else "".join(sorted({c for c in s if not c.isspace() and ord(c) not in cm}))

TAG = re.compile(r"<color=#([0-9A-Fa-f]{6})>|</color>")

def spans(text, base):
    """Split rich text into (string, rgba) spans."""
    out, stack, pos = [], [base], 0
    for m in TAG.finditer(text):
        if m.start() > pos: out.append((text[pos:m.start()], stack[-1]))
        if m.group(1):
            h = m.group(1)
            stack.append((int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), base[3]))
        elif len(stack) > 1:
            stack.pop()
        pos = m.end()
    if pos < len(text): out.append((text[pos:], stack[-1]))
    return out

def nine_slice(src, border, k, w, h, tile):
    """Unity's sliced/tiled Image: corners kept at k px per art px, edges and centre stretched (or tiled)."""
    w, h = max(1, w), max(1, h)
    l, b, r, t = (int(v) for v in border)  # Unity order: left, bottom, right, top
    sw, sh = src.size
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    L, R, T, B = (min(int(round(v * k)), n) for v, n in ((l, w // 2), (r, w // 2), (t, h // 2), (b, h // 2)))
    xs = [(0, l, 0, L), (l, sw - r, L, w - R), (sw - r, sw, w - R, w)]
    ys = [(0, t, 0, T), (t, sh - b, T, h - B), (sh - b, sh, h - B, h)]  # image rows top-down: top border first
    for yi, (sy0, sy1, dy0, dy1) in enumerate(ys):
        for xi, (sx0, sx1, dx0, dx1) in enumerate(xs):
            if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0: continue
            piece = src.crop((sx0, sy0, sx1, sy1))
            stretch_x, stretch_y = xi == 1, yi == 1
            if tile and (stretch_x or stretch_y):
                cell = piece.resize((max(1, int(round((sx1 - sx0) * k))), max(1, int(round((sy1 - sy0) * k)))), Image.NEAREST)
                band = Image.new("RGBA", (dx1 - dx0, dy1 - dy0))
                cw, chh = cell.size
                for yy in range(0, dy1 - dy0, chh if stretch_y else dy1 - dy0):
                    for xx in range(0, dx1 - dx0, cw if stretch_x else dx1 - dx0):
                        c = cell if (stretch_x and stretch_y) else cell.resize((cw if stretch_x else dx1 - dx0, chh if stretch_y else dy1 - dy0), Image.NEAREST)
                        band.paste(c, (xx, yy))
                out.paste(band, (dx0, dy0))
            else:
                out.paste(piece.resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
    return out

def wrap_lines(text, f, width, wrap):
    """Returns list of lines; each line is list of (str, color)."""
    lines, cur, curw = [], [], 0.0
    for seg, col in text:
        parts = seg.split("\n")
        for pi, part in enumerate(parts):
            if pi > 0:
                lines.append(cur); cur, curw = [], 0.0
            if not wrap:
                cur.append((part, col)); curw += f.getlength(part); continue
            words = re.split(r"(\s+)", part)
            for w in words:
                if not w: continue
                wl = f.getlength(w)
                if curw + wl > width and curw > 0 and not w.isspace():
                    lines.append(cur); cur, curw = [], 0.0
                    if w.isspace(): continue
                cur.append((w, col)); curw += wl
    lines.append(cur)
    return lines

def lum(c):
    def ch(v):
        v = v / 255
        return v / 12.92 if v <= 0.03928 else ((v + 0.055) / 1.055) ** 2.4
    return 0.2126 * ch(c[0]) + 0.7152 * ch(c[1]) + 0.0722 * ch(c[2])

def contrast(a, b):
    la, lb = lum(a), lum(b)
    return (max(la, lb) + 0.05) / (min(la, lb) + 0.05)

def rgba(c):
    return tuple(int(max(0, min(1, v)) * 255) for v in c)

def backdrop(kind, W, H):
    """Desktops a transparent window may sit on: a checkerboard, a bright page and a dark wallpaper."""
    if kind == "light": return Image.new("RGBA", (W, H), (245, 245, 240, 255))
    if kind == "dark": return Image.new("RGBA", (W, H), (22, 24, 32, 255))
    im = Image.new("RGBA", (W, H), (200, 200, 200, 255))
    dr = ImageDraw.Draw(im)
    for yy in range(0, H, 12):
        for xx in range(0, W, 12):
            if (xx // 12 + yy // 12) % 2: dr.rectangle([xx, yy, xx + 11, yy + 11], fill=(120, 120, 120, 255))
    return im

# ---- desktop composite (R1): how the strip looks on someone's screen, and the quality gates Q1~Q6 ----------
TASKBAR = 48

def fake_desktop(kind, W, H):
    """A plain desktop: wallpaper, two app windows, a few icons, the taskbar. Ours sits on the taskbar."""
    im = Image.new("RGBA", (W, H))
    dr = ImageDraw.Draw(im)
    top, bot = ((126, 186, 236), (226, 240, 252)) if kind == "light" else ((22, 26, 40), (48, 44, 70))
    for y in range(H):
        t = y / max(1, H - 1)
        dr.line([(0, y), (W, y)], fill=tuple(int(top[i] + (bot[i] - top[i]) * t) for i in range(3)) + (255,))
    win_bg, win_bar, win_line = ((250, 250, 250), (232, 234, 238), (215, 218, 224)) if kind == "light" else ((36, 38, 44), (28, 30, 36), (58, 62, 70))
    for (x0, y0, w, h) in ((int(W * 0.18), int(H * 0.10), int(W * 0.34), int(H * 0.46)), (int(W * 0.56), int(H * 0.18), int(W * 0.28), int(H * 0.36))):
        sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rectangle([x0 + 6, y0 + 8, x0 + w + 6, y0 + h + 8], fill=(0, 0, 0, 45))
        im.alpha_composite(sh)
        dr = ImageDraw.Draw(im)
        dr.rectangle([x0, y0, x0 + w, y0 + h], fill=win_bg + (255,))
        dr.rectangle([x0, y0, x0 + w, y0 + 30], fill=win_bar + (255,))
        for k in range(6): dr.rectangle([x0 + 20, y0 + 50 + k * 26, x0 + 20 + int(w * (0.4 + 0.08 * (k % 4))), y0 + 60 + k * 26], fill=win_line + (255,))
    for k in range(4): dr.rectangle([18, 20 + k * 84, 66, 68 + k * 84], fill=((240, 200, 90) if k % 2 else (120, 170, 230)) + (255,))
    tb = (238, 241, 246, 255) if kind == "light" else (24, 24, 28, 255)
    dr.rectangle([0, H - TASKBAR, W, H], fill=tb)
    for k in range(7): dr.rectangle([W // 2 - 200 + k * 58, H - 38, W // 2 - 172 + k * 58, H - 10], fill=(80, 140, 220, 255) if k == 0 else (150, 150, 160, 255))
    return im

GROUND_NAMES = ("Ground", "Tile", "GroundEnd", "Edge", "Soil", "GroundEdge", "GroundSoil")  # the ground strip's pieces (last name segment)

def desk_height(W):
    return 1440 if W >= 2560 else 1080

def gates(d, path, game):
    """Q1~Q6 (benchmark.md 5): failures on the quiet strip shots (R7), warnings elsewhere."""
    name = os.path.basename(path)
    W, H = game.size
    k = d.get("scale", 1.0) or 1.0
    a = game.getchannel("A")
    px = a.load()
    out = []
    # the ground's real silhouette: draw only the ground ops (tiles have see-through rows on top)
    gd = dict(d)
    gd["ops"] = [o for o in d["ops"] if o["t"] == "img" and o["name"].split("/")[-1] in GROUND_NAMES]
    gpx = render_one(gd, path, [], Image.new("RGBA", (W, H), (0, 0, 0, 0)), check=False).getchannel("A").load() if gd["ops"] else None
    gtop = [H] * W
    if gpx:
        for xx in range(W):
            for yy in range(H):
                if gpx[xx, yy] > 128: gtop[xx] = yy; break
    ground_line = min(gtop)
    rgb = game.load()
    # Q1: no fill above the ground (and no flat band of one colour across the width)
    above = [(xx, yy) for yy in range(0, ground_line, 2) for xx in range(0, W, 4)]
    opaque = sum(1 for (xx, yy) in above if px[xx, yy] > 128)
    frac = opaque / max(1, len(above))
    band = 0
    for yy in range(0, ground_line, 3):
        cs = [rgb[xx, yy] for xx in range(0, W, 8) if px[xx, yy] > 200]
        if len(cs) >= 0.9 * (W / 8):
            m = [sum(c[i] for c in cs) / len(cs) for i in range(3)]
            if all(abs(c[i] - m[i]) < 12 for c in cs for i in range(3)): band += 1
    # 20%: the 90 px heroes, the camp and the dock alone fill ~16% of a 300 px strip's air; the real failure this guards
    # against is a filled sky or a flat band, which the band test catches on its own
    out.append(("Q1 fill above ground <=20%, no flat band", frac <= 0.20 and band == 0, f"{frac * 100:.0f}% opaque, {band} flat rows"))
    # Q2: jagged top edge (std of the ground's top, logical px)
    cols = [g for g in gtop if g < H]
    if cols:
        m = sum(cols) / len(cols)
        sd = (sum((c - m) ** 2 for c in cols) / len(cols)) ** 0.5 / k
    else:
        sd = 0
    out.append(("Q2 ground edge std >=2", sd >= 2, f"std {sd:.1f} logical px"))
    # Q3: words always on screen (no popup)
    popup = any(o["name"].endswith("/Popup") for o in d["ops"])
    texts = [o for o in d["ops"] if o["t"] == "txt" and o["s"].strip() and o["c"][3] > 0.05 and o["clip"][2] > 0 and o["clip"][3] > 0
             and "/Popups/" not in o["name"] and "Float" not in o["name"] and "/Lv" not in o["name"]
             and "Toast" not in o["name"] and "Frenzy" not in o["name"] and "Quip" not in o["name"] and "Bubble" not in o["name"]]  # always-on words only
    if not popup: out.append(("Q3 words on screen <=3", len(texts) <= 3, f"{len(texts)} text blocks"))
    # Q4: integer pixel scale for sprites
    sprites = d["sprites"]
    bad = []
    for o in d["ops"]:
        if o["t"] == "img" and o.get("s") in sprites and o["c"][3] > 0.05 and "nine" not in o:
            sw, sh = sprites[o["s"]]["w"], sprites[o["s"]]["h"]
            fx, fy = abs(o["r"][2]) / sw, abs(o["r"][3]) / sh
            if fx < 0.99 or abs(fx - round(fx)) > 0.02 or abs(fy - round(fy)) > 0.02: bad.append(f"{o['s']}x{fx:.2f}")
    out.append(("Q4 integer sprite scale", not bad, f"{len(bad)} off-grid" + (f" (e.g. {', '.join(sorted(set(bad))[:3])})" if bad else "")))
    # Q5: the world spreads over the width
    filled = [any(px[xx, yy] > 40 for yy in range(0, min(gtop[xx], H) - 2, 3)) for xx in range(W)]  # something standing on the ground
    spread = sum(filled) / W
    gaps, run = 0, 0
    for f_ in filled + [True]:
        if not f_: run += 1
        else:
            if run * 1.0 >= 200: gaps += 1
            run = 0
    out.append(("Q5 things over >=70% of the width, gaps(200px) <=2", spread >= 0.7 and gaps <= 2, f"{spread * 100:.0f}% columns, {gaps} gaps"))
    # Q6: height budget
    # what is always there (the moment's numbers, toasts, projectiles, passing critters left out), with the designated
    # exceptions that may rise above the budget (benchmark 5 Q6): the dock building, a boss's crown, trees.
    # Budget 180: benchmark 7.2-4 settled the everyday strip at ~150-180 px after the reference measurements.
    transient = ("Float", "Toast", "/Toasts", "Proj", "Critter_", "FrameFx", "Frenzy", "Guide", "EndingStar", "Quip", "Bubble",
                 "Cart", "CueArrow", "Sparkle", "Pup")  # the cart, the pup and glance twinkles come and go
    def lasting(o):
        nm = o["name"]
        if any(t in nm for t in transient): return False
        if "/Dock" in nm or nm.startswith("Dock") or "Crown" in nm: return False
        if (o.get("s") or "").startswith(("hd_tree", "world_tree")): return False
        return True
    # the dock building, and a boss: the enemy sprite under its crown (with its bar)
    dock = [o["r"] for o in d["ops"] if o["name"] == "DockArt"]
    for c in [o["r"] for o in d["ops"] if o["name"] == "Crown"]:
        cx = c[0] + c[2] / 2
        dock += [o["r"] for o in d["ops"] if o["t"] == "img" and o["name"] == "Sprite" and o["r"][0] <= cx <= o["r"][0] + o["r"][2] and o["r"][2] > 2 * c[2]]
        dock.append(c)
    def on_dock(o):
        x0, x1 = o["r"][0], o["r"][0] + o["r"][2]
        return any(x0 < r[0] + r[2] + 2 and x1 > r[0] - 2 for r in dock) and o["r"][1] + o["r"][3] >= min(r[1] for r in dock) - 40
    sd_ = dict(d); sd_["ops"] = [o for o in d["ops"] if lasting(o) and not on_dock(o)]
    spx = render_one(sd_, path, [], Image.new("RGBA", (W, H), (0, 0, 0, 0)), check=False).getchannel("A").load()
    top = next((yy for yy in range(H) if any(spx[xx, yy] > 128 for xx in range(0, W, 3))), H)
    tall = (H - top) / k
    if not popup: out.append(("Q6 lasting drawing height <=180", tall <= 180, f"{tall:.0f} logical px"))
    for (q, ok, why) in out:
        print(f"[gate] {name}: {'pass' if ok else 'FAIL'} {q} — {why}")
    # R7: the quiet strip shots (no menu, no popup, no moment's effects) must pass every gate; the rest stay warnings
    # (a menu or a guide on screen is meant to add words and height). GATES_STRICT=1 makes every shot strict.
    quiet = re.fullmatch(r"desk_clear_\d+(_(camp|meadow|mushroom|sewer|catcastle|owltower|dawn|dusk|night|short_strip))?\.json", name)
    if quiet or os.environ.get("GATES_STRICT") == "1":
        return [f"{name}: gate {q} failed ({why})" for (q, ok, why) in out if not ok]
    return []

def desk(d, path, issues):
    """desk_*: render on a transparent canvas, check the gates, paste on light and dark fake desktops."""
    clear = d.get("bg") == "clear"
    base = Image.new("RGBA", (d["w"], d["h"]), (0, 0, 0, 0) if clear else (0, 0, 0, 255))
    game = render_one(d, path, issues, base, check=True)
    if clear: issues.extend(gates(d, path, game))
    W = d["w"]; H = desk_height(W)
    stem = os.path.basename(path)[5:-5]
    outs = []
    for kind in ("light", "dark"):
        im = fake_desktop(kind, W, H)
        im.alpha_composite(game, (0, H - TASKBAR - d["h"]))
        dst = os.path.join(os.path.dirname(path), f"desk_{kind}_{stem}.png")
        im.convert("RGB").save(dst)
        outs.append(dst)
    game.save(path[:-5] + ".png")
    return outs[0]

def render(path, issues):
    d = json.load(open(path, encoding="utf-8"))
    if d.get("bg") == "clear":
        # transparent mode: every label must carry an outline (it may land on any colour), then stack three desktops
        for op in d["ops"]:
            if op["t"] == "txt" and op["s"].strip() and op["c"][3] > 0.05 and not op.get("ol") and op["clip"][2] > 0:
                if "/Battle/" in op["name"] and "/Toasts/" not in op["name"] and "Bubble" not in op["name"] and "/Cart" not in op["name"] and "/Push" not in op["name"] and "/Skill" not in op["name"] and "/Dock/" not in op["name"]:  # the dock gold sits on its own painted sign
                    issues.append(f"{os.path.basename(path)}: label without outline in transparent mode at {op['name']}: {op['s'][:30]!r}")
        if os.path.basename(path).startswith("desk_"):
            return desk(d, path, issues)
        bands = [render_one(d, path, issues, backdrop(k, d["w"], d["h"]), check=(k == "checker")).convert("RGB") for k in ("checker", "light", "dark")]
        out = Image.new("RGB", (d["w"], d["h"] * 3))
        for i, b in enumerate(bands): out.paste(b, (0, d["h"] * i))
        dst = path[:-5] + ".png"
        out.save(dst)
        return dst
    if os.path.basename(path).startswith("desk_"):
        return desk(d, path, issues)
    img = render_one(d, path, issues, Image.new("RGBA", (d["w"], d["h"]), (0, 0, 0, 255)), check=True).convert("RGB")
    dst = path[:-5] + ".png"
    img.save(dst)
    return dst

def render_one(d, path, issues, img, check):
    """Draw the ops over img; layout checks only when check is set (one pass per shot)."""
    if not check: issues = []
    header_text = []
    W, H = d["w"], d["h"]
    sprites = {}
    for k, s in d["sprites"].items():
        im = Image.new("RGBA", (s["w"], s["h"]))
        px = bytes.fromhex(s["px"])
        im.frombytes(px)
        sprites[k] = im.transpose(Image.FLIP_TOP_BOTTOM)  # texture rows are bottom-up
    # text that a modal veil (popup shade) covers later is not read: skip its contrast check
    veiled = set()
    for j, op in enumerate(d["ops"]):
        if op["t"] == "img" and op["name"].endswith("/Popup") and op["c"][3] >= 0.4:
            vx, vy, vw, vh = op["r"]
            for i in range(j):
                o = d["ops"][i]
                if o["t"] == "txt":
                    x0, y0, w0, h0 = o["r"]
                    if x0 >= vx and y0 >= vy and x0 + w0 <= vx + vw and y0 + h0 <= vy + vh: veiled.add(i)
    for idx, op in enumerate(d["ops"]):
        x, y, w, h = op["r"]
        cx, cy, cw, ch = op["clip"]
        if w < 1 or h < 1: continue
        # each op is drawn on a layer just big enough for it (a full-canvas layer per op was 9/10 of the time). lx, ly: the
        # layer's corner on the canvas; coordinates are shifted by whole pixels only, so the result is the same bytes
        layer, lx, ly = None, 0, 0
        col = rgba(op["c"])
        if op["t"] == "img" and op["name"] == "HpBg" and op["c"][3] > 0.05 and cw > 0 and ch > 0:
            # an hp bar's empty part must stand out from the ground under it, by itself or by its rim (UI-10)
            bx0, by0, bx1, by1 = max(0, int(x)), max(0, int(y)), min(W, int(x + w)), min(H, int(y + h))
            trough = d["ops"][idx + 1] if idx + 1 < len(d["ops"]) and d["ops"][idx + 1]["name"] == "HpBack" else op
            if bx1 > bx0 and by1 > by0:
                under = img.crop((bx0, by0, bx1, by1)).convert("RGB").resize((1, 1), Image.BILINEAR).getpixel((0, 0))
                over = lambda c, b: tuple(int(b[i] + (c[i] - b[i]) * c[3] / 255) for i in range(3))
                rim = over(col, under)
                dark = over(rgba(trough["c"]), rim) if trough is not op else rim
                best = max(contrast(dark, under), contrast(rim, under))
                if best < 1.5: issues.append(f"{os.path.basename(path)}: an empty hp bar sinks into the ground ({best:.2f}:1) at {round(x)},{round(y)}")
        if op["t"] == "txt" and op["name"].endswith("/Float") and op["s"].strip() and op["c"][3] > 0.05 and "oa" in op:
            # a number over the fight has no backing: its light letters and dark edge must hold each other up on any desktop,
            # and on its way out the edge may not outlast the letters (a black smear on a light one)
            edge = 1 - (1 - op["oa"]) ** 2
            if edge > op["c"][3] + 0.05: issues.append(f"{os.path.basename(path)}: a fading number is mostly outline ({edge:.2f} over {op['c'][3]:.2f}): {op['s']!r}")
            if op["c"][3] > 0.95:
                for desk_bg in ((245, 245, 240), (22, 24, 32)):
                    rim = tuple(int(v * (1 - edge)) for v in desk_bg)
                    if contrast(col[:3], rim) < 4.5: issues.append(f"{os.path.basename(path)}: number unreadable on a desktop of {desk_bg} ({contrast(col[:3], rim):.1f}:1): {op['s']!r}")
        if op["t"] == "txt" and op["s"].strip() and op.get("ol", 0) > 1:
            issues.append(f"{os.path.basename(path)}: {op['ol']} outlines on one label at {op['name']}: {op['s'][:30]!r}")
        if op["t"] == "img":
            if "s" in op and op["s"] in sprites:
                if "nine" in op: sp = nine_slice(sprites[op["s"]], op["nine"], op["k"], int(round(w)), int(round(h)), op.get("tile"))
                else: sp = sprites[op["s"]].resize((max(1, int(round(w))), max(1, int(round(h)))), Image.NEAREST)
                if op.get("flip"): sp = sp.transpose(Image.FLIP_LEFT_RIGHT)
                if col != (255, 255, 255, 255):
                    r, g, b, a = sp.split()
                    r = r.point(lambda v: v * col[0] // 255); g = g.point(lambda v: v * col[1] // 255)
                    b = b.point(lambda v: v * col[2] // 255); a = a.point(lambda v: v * col[3] // 255)
                    sp = Image.merge("RGBA", (r, g, b, a))
                if op.get("rot"): sp = sp.rotate(op["rot"], expand=True)
                lx, ly = max(0, int(x)), max(0, int(y))
                ex, ey = min(W, int(x) + sp.width), min(H, int(y) + sp.height)
                if ex > lx and ey > ly:
                    layer = Image.new("RGBA", (ex - lx, ey - ly), (0, 0, 0, 0))
                    layer.paste(sp, (int(x) - lx, int(y) - ly))  # as it is: pasted through its own alpha, half-clear art came out darker and a quarter clear (hills were grey)
            else:
                lx, ly = max(0, int(x)), max(0, int(y))
                ex, ey = min(W, int(x + w - 1) + 1), min(H, int(y + h - 1) + 1)
                if ex > lx and ey > ly: layer = Image.new("RGBA", (ex - lx, ey - ly), col)
        else:
            # contrast: text color vs the average of what is already drawn behind it
            if op["c"][3] > 0.9 and not op.get("ol") and w > 4 and h > 4 and "Float" not in op["name"] and idx not in veiled:
                # only the part inside its clip (a scrolled list's half-hidden last row reads its own background, not the frame below)
                bx0, by0 = max(0, int(x), int(cx)), max(0, int(y), int(cy))
                bx1, by1 = min(W, int(x + w), int(cx + cw)), min(H, int(y + h), int(cy + ch))
                if bx1 > bx0 and by1 > by0:
                    region = img.crop((bx0, by0, bx1, by1)).convert("RGB").resize((1, 1), Image.BILINEAR).getpixel((0, 0))
                    for seg, segcol in spans(op["s"], col):
                        if not seg.strip(): continue
                        ratio = contrast(segcol[:3], region)
                        if ratio < 3.0:
                            issues.append(f"{os.path.basename(path)}: low contrast {ratio:.1f}:1 at {op['name']}: {seg.strip()[:30]!r}")
                        break
            fname = op.get("f", "")
            f = font(op["size"], fname)
            gone = missing(TAG.sub("", op["s"]), fname)
            if gone and (op["c"][3] > 0.3):
                issues.append(f"{os.path.basename(path)}: glyphs missing from {fname} at {op['name']}: {gone!r}")
            lines = wrap_lines(spans(op["s"], col), f, w, op["wrap"])
            lh = op["size"] * 1.25
            total_h = lh * len(lines)
            al = op["al"]
            if al.startswith("Upper"): ty = y
            elif al.startswith("Middle"): ty = y + (h - total_h) / 2
            else: ty = y + h - total_h
            widths = [sum(f.getlength(s) for s, _ in line) for line in lines]
            maxw = max([0] + widths)
            left = x if al.endswith("Left") else (x + (w - maxw) / 2 if al.endswith("Center") else x + w - maxw)
            pad = int(op["size"]) + 4  # glyphs reach a little past their advance and line box
            lx, ly = max(0, int(left) - pad), max(0, int(ty) - pad)
            ex, ey = min(W, int(left + maxw) + pad), min(H, int(ty + total_h) + pad)
            if ex > lx and ey > ly: layer = Image.new("RGBA", (ex - lx, ey - ly), (0, 0, 0, 0))
            dr = ImageDraw.Draw(layer) if layer is not None else None
            if dr is not None and sharp(op["size"], fname): dr.fontmode = "1"
            for i, line in enumerate(lines):
                if dr is None: break
                lw = widths[i]
                if al.endswith("Left"): tx = x
                elif al.endswith("Center"): tx = x + (w - lw) / 2
                else: tx = x + w - lw
                for s, c in line:
                    if op.get("ol"):
                        dr.text((tx - lx, ty + i * lh - ly), s, font=f, fill=c, stroke_width=1, stroke_fill=(0, 0, 0, int(255 * (1 - (1 - op.get("oa", 0.8)) ** 2))))  # uGUI draws the outline as copies over each other
                    else:
                        dr.text((tx - lx, ty + i * lh - ly), s, font=f, fill=c)
                    tx += f.getlength(s)
            visible = cw > 0 and ch > 0
            # remember where header text really ends, to catch it running into pips/buttons
            if visible and op["name"].endswith(("/Battle/Header", "/Battle/Sub")) and maxw > 0:
                hx = x if al.endswith("Left") else (x + (w - maxw) / 2 if al.endswith("Center") else x + w - maxw)
                header_text.append((op["name"], hx, ty, maxw, total_h, op["s"][:30]))
            if visible and op["wrap"] and total_h > h + 2:
                issues.append(f"{os.path.basename(path)}: text taller than its box ({total_h:.0f}>{h:.0f}px) at {op['name']}: {op['s'][:40]!r}")
            if visible and not op["wrap"] and maxw > w + 2 and "Float" not in op["name"] \
                    and not ("/Toast/" in op["name"] and w < 380):  # a pill grows to its text in Unity; only a full-width one can spill (12-19)
                issues.append(f"{os.path.basename(path)}: text wider than its box ({maxw:.0f}>{w:.0f}px) at {op['name']}: {op['s'][:40]!r}")
        # clip
        if layer is None or cw < 1 or ch < 1: continue
        kx0, ky0 = max(lx, int(cx)), max(ly, int(cy))
        kx1, ky1 = min(lx + layer.width, int(cx + cw - 1) + 1), min(ly + layer.height, int(cy + ch - 1) + 1)
        if kx1 > kx0 and ky1 > ky0: img.alpha_composite(layer.crop((kx0 - lx, ky0 - ly, kx1 - lx, ky1 - ly)), (kx0, ky0))
    # header text must not run into the zone pips or the header buttons
    blockers = [(op["name"], op["r"]) for op in d["ops"] if op["t"] == "img" and op["c"][3] > 0.05
                and op["name"].split("/")[-1] in ("Pip", "Push", "Skill0", "Skill1")]
    for (tn, tx0, ty0, tw, th, ts) in header_text:
        for (bn, r) in blockers:
            ix = min(tx0 + tw, r[0] + r[2]) - max(tx0, r[0])
            iy = min(ty0 + th, r[1] + r[3]) - max(ty0, r[1])
            if ix > 1 and iy > 1:
                issues.append(f"{os.path.basename(path)}: header text runs into {bn.split('/')[-1]}: {ts!r}")
                break
    # nobody fights behind the dock building (UI-37): enemies are drawn before it, so the overlap hides them
    dock_at = next((i for i, op in enumerate(d["ops"]) if op["name"] == "DockArt"), None)
    if dock_at is not None:
        dx, dy, _, dh = d["ops"][dock_at]["r"]
        for op in d["ops"][:dock_at]:
            if op["t"] == "img" and op["name"] == "Sprite" and str(op.get("s", "")).startswith(("enemy_", "hd_enemy_")) and op["c"][3] > 0.95:
                ex, ey, ew, eh = op["r"]
                if ex + ew > dx + 1 and ey + eh > dy and ey < dy + dh:
                    issues.append(f"{os.path.basename(path)}: {op['s']} stands {ex + ew - dx:.0f}px behind the dock")
    # actors drawn on top of each other are a layout bug (e.g. two enemies in one slot)
    actors = [op["r"] for op in d["ops"] if op["t"] == "img" and str(op.get("s", "")).startswith("enemy_") and op["c"][3] > 0.95]  # fading corpses may share a slot briefly
    for i in range(len(actors)):
        for j in range(i + 1, len(actors)):
            a, b = actors[i], actors[j]
            ix = max(0, min(a[0] + a[2], b[0] + b[2]) - max(a[0], b[0]))
            iy = max(0, min(a[1] + a[3], b[1] + b[3]) - max(a[1], b[1]))
            if ix * iy > 0.6 * min(a[2] * a[3], b[2] * b[3]):
                issues.append(f"{os.path.basename(path)}: two enemies overlap at {[round(v) for v in a[:2]]}")
    return img

def job(path):
    """One shot, for a worker process: what it printed and the issues it found."""
    out, issues = io.StringIO(), []
    with contextlib.redirect_stdout(out): print(render(path, issues))
    return out.getvalue(), issues

if __name__ == "__main__":
    d = sys.argv[1]
    issues = []
    paths = [os.path.join(d, f) for f in sorted(os.listdir(d)) if f.endswith(".json")]
    jobs = max(1, int(os.environ.get("RENDER_JOBS") or 1))
    if jobs > 1:
        from multiprocessing import Pool
        with Pool(jobs) as pool:
            for text, found in pool.imap(job, paths): print(text, end="", flush=True); issues += found  # in file order
    else:
        for p in paths: print(render(p, issues))
    print(f"{len(issues)} layout issue(s)")
    for i in issues[:80]: print("  " + i)
    sys.exit(1 if issues and "--strict" in sys.argv else 0)
