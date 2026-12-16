"""Render the draw lists exported by the UI preview into PNG screenshots.
Approximate: real Unity text metrics and layout differ slightly. Also reports text that overflows its box.
usage: python3 render.py <dir with *.json>
"""
import json, os, re, sys
from PIL import Image, ImageDraw, ImageFont

FONT = "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc"
_fonts = {}
def font(size):
    size = max(6, int(round(size)))
    if size not in _fonts:
        _fonts[size] = ImageFont.truetype(FONT, size, index=1)  # index 1 = KR
    return _fonts[size]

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

def render(path, issues):
    d = json.load(open(path, encoding="utf-8"))
    if d.get("bg") == "clear":
        # transparent mode: every label must carry an outline (it may land on any colour), then stack three desktops
        for op in d["ops"]:
            if op["t"] == "txt" and op["s"].strip() and op["c"][3] > 0.05 and not op.get("ol") and op["clip"][2] > 0:
                if "/Battle/" in op["name"] and "/Toasts/" not in op["name"] and "Bubble" not in op["name"] and "/Cart" not in op["name"] and "/Push" not in op["name"] and "/Skill" not in op["name"]:
                    issues.append(f"{os.path.basename(path)}: label without outline in transparent mode at {op['name']}: {op['s'][:30]!r}")
        bands = [render_one(d, path, issues, backdrop(k, d["w"], d["h"]), check=(k == "checker")) for k in ("checker", "light", "dark")]
        out = Image.new("RGB", (d["w"], d["h"] * 3))
        for i, b in enumerate(bands): out.paste(b, (0, d["h"] * i))
        dst = path[:-5] + ".png"
        out.save(dst)
        return dst
    img = render_one(d, path, issues, Image.new("RGBA", (d["w"], d["h"]), (0, 0, 0, 255)), check=True)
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
    for op in d["ops"]:
        x, y, w, h = op["r"]
        cx, cy, cw, ch = op["clip"]
        if w < 1 or h < 1: continue
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        col = rgba(op["c"])
        if op["t"] == "img":
            if "s" in op and op["s"] in sprites:
                sp = sprites[op["s"]].resize((max(1, int(round(w))), max(1, int(round(h)))), Image.NEAREST)
                if op.get("flip"): sp = sp.transpose(Image.FLIP_LEFT_RIGHT)
                if col != (255, 255, 255, 255):
                    r, g, b, a = sp.split()
                    r = r.point(lambda v: v * col[0] // 255); g = g.point(lambda v: v * col[1] // 255)
                    b = b.point(lambda v: v * col[2] // 255); a = a.point(lambda v: v * col[3] // 255)
                    sp = Image.merge("RGBA", (r, g, b, a))
                if op.get("rot"): sp = sp.rotate(op["rot"], expand=True)
                layer.paste(sp, (int(x), int(y)), sp)
            else:
                ImageDraw.Draw(layer).rectangle([x, y, x + w - 1, y + h - 1], fill=col)
        else:
            # contrast: text color vs the average of what is already drawn behind it
            if op["c"][3] > 0.9 and not op.get("ol") and w > 4 and h > 4 and "Float" not in op["name"]:
                bx0, by0 = max(0, int(x)), max(0, int(y))
                bx1, by1 = min(W, int(x + w)), min(H, int(y + h))
                if bx1 > bx0 and by1 > by0:
                    region = img.crop((bx0, by0, bx1, by1)).convert("RGB").resize((1, 1), Image.BILINEAR).getpixel((0, 0))
                    for seg, segcol in spans(op["s"], col):
                        if not seg.strip(): continue
                        ratio = contrast(segcol[:3], region)
                        if ratio < 3.0:
                            issues.append(f"{os.path.basename(path)}: low contrast {ratio:.1f}:1 at {op['name']}: {seg.strip()[:30]!r}")
                        break
            f = font(op["size"])
            lines = wrap_lines(spans(op["s"], col), f, w, op["wrap"])
            lh = op["size"] * 1.25
            total_h = lh * len(lines)
            al = op["al"]
            if al.startswith("Upper"): ty = y
            elif al.startswith("Middle"): ty = y + (h - total_h) / 2
            else: ty = y + h - total_h
            dr = ImageDraw.Draw(layer)
            maxw = 0
            for i, line in enumerate(lines):
                lw = sum(f.getlength(s) for s, _ in line)
                maxw = max(maxw, lw)
                if al.endswith("Left"): tx = x
                elif al.endswith("Center"): tx = x + (w - lw) / 2
                else: tx = x + w - lw
                for s, c in line:
                    if op.get("ol"):
                        dr.text((tx, ty + i * lh), s, font=f, fill=c, stroke_width=1, stroke_fill=(0, 0, 0, int(c[3] * 0.8)))
                    else:
                        dr.text((tx, ty + i * lh), s, font=f, fill=c)
                    tx += f.getlength(s)
            visible = cw > 0 and ch > 0
            # remember where header text really ends, to catch it running into pips/buttons
            if visible and op["name"].endswith(("/Battle/Header", "/Battle/Sub")) and maxw > 0:
                hx = x if al.endswith("Left") else (x + (w - maxw) / 2 if al.endswith("Center") else x + w - maxw)
                header_text.append((op["name"], hx, ty, maxw, total_h, op["s"][:30]))
            if visible and op["wrap"] and total_h > h + 2:
                issues.append(f"{os.path.basename(path)}: text taller than its box ({total_h:.0f}>{h:.0f}px) at {op['name']}: {op['s'][:40]!r}")
            if visible and not op["wrap"] and maxw > w + 2 and "Float" not in op["name"] and "Toast" not in op["name"]:
                issues.append(f"{os.path.basename(path)}: text wider than its box ({maxw:.0f}>{w:.0f}px) at {op['name']}: {op['s'][:40]!r}")
        # clip
        mask = Image.new("L", (W, H), 0)
        if cw >= 1 and ch >= 1:
            ImageDraw.Draw(mask).rectangle([cx, cy, cx + cw - 1, cy + ch - 1], fill=255)
        layer.putalpha(Image.composite(layer.getchannel("A"), Image.new("L", (W, H), 0), mask))
        img = Image.alpha_composite(img, layer)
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
    # actors drawn on top of each other are a layout bug (e.g. two enemies in one slot)
    actors = [op["r"] for op in d["ops"] if op["t"] == "img" and str(op.get("s", "")).startswith("enemy_") and op["c"][3] > 0.95]  # fading corpses may share a slot briefly
    for i in range(len(actors)):
        for j in range(i + 1, len(actors)):
            a, b = actors[i], actors[j]
            ix = max(0, min(a[0] + a[2], b[0] + b[2]) - max(a[0], b[0]))
            iy = max(0, min(a[1] + a[3], b[1] + b[3]) - max(a[1], b[1]))
            if ix * iy > 0.6 * min(a[2] * a[3], b[2] * b[3]):
                issues.append(f"{os.path.basename(path)}: two enemies overlap at {[round(v) for v in a[:2]]}")
    return img.convert("RGB")

if __name__ == "__main__":
    d = sys.argv[1]
    issues = []
    for f in sorted(os.listdir(d)):
        if f.endswith(".json"):
            print(render(os.path.join(d, f), issues))
    print(f"{len(issues)} layout issue(s)")
    for i in issues[:80]: print("  " + i)
    sys.exit(1 if issues and "--strict" in sys.argv else 0)
