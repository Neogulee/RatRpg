# R6 popup-frame candidates: a 9-slice frame + tab + card + speech bubble, composed into a mock menu (scratch)
import sys
sys.path.insert(0, '/home/claude/ratrpg/tools')
from world_hd import Canvas, hx, OUT
import heroes48 as H
from PIL import Image, ImageDraw, ImageFont

F11 = ImageFont.truetype('/home/claude/ratrpg/RatRpg/Assets/Resources/Fonts/Galmuri11.ttf', 12)
F9 = ImageFont.truetype('/home/claude/ratrpg/RatRpg/Assets/Resources/Fonts/Galmuri9.ttf', 10)


def img(c):
    im = Image.new('RGBA', (c.w, c.h), (0, 0, 0, 0))
    for y in range(c.h):
        for x in range(c.w):
            if c.g[y][x]: im.putpixel((x, y), c.g[y][x] + (255,))
    return im


def nine(src, w, h, b):
    """stretch a 9-slice source (corner size b) to w x h by tiling the edges and centre (pixel art: tile, don't scale)"""
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    sw, sh = src.size
    def tile(box, dst):
        piece = src.crop(box); pw, ph = piece.size
        x0, y0, x1, y1 = dst
        for yy in range(y0, y1, ph):
            for xx in range(x0, x1, pw):
                out.alpha_composite(piece.crop((0, 0, min(pw, x1 - xx), min(ph, y1 - yy))), (xx, yy))
    tile((b, b, sw - b, sh - b), (b, b, w - b, h - b))
    tile((b, 0, sw - b, b), (b, 0, w - b, b)); tile((b, sh - b, sw - b, sh), (b, h - b, w - b, h))
    tile((0, b, b, sh - b), (0, b, b, h - b)); tile((sw - b, b, sw, sh - b), (w - b, b, w, h - b))
    for (bx, dx) in ((0, 0), (sw - b, w - b)):
        for (by, dy) in ((0, 0), (sh - b, h - b)):
            out.alpha_composite(src.crop((bx, by, bx + b, by + b)), (dx, dy))
    return out


# ---------------- style A: wood frame, parchment inside
def frame_A():
    c = Canvas(24, 24)
    wood, wood_d, wood_l, parch, parch_d = hx('8a5a34'), hx('5a3a22'), hx('b08858'), hx('f2e6cc'), hx('e0d0b0')
    c.rect(0, 0, 23, 23, OUT)
    c.rect(1, 1, 22, 22, wood_d); c.rect(1, 1, 21, 21, wood); c.rect(2, 2, 21, 2, wood_l)
    for x in range(3, 21, 5): c.put(x, 4, wood_d); c.put(x + 2, 19, wood_d)
    c.rect(5, 5, 18, 18, wood_d); c.rect(6, 6, 17, 17, parch); c.rect(6, 17, 17, 17, parch_d)
    for (x, y) in ((3, 3), (20, 3), (3, 20), (20, 20)): c.put(x, y, hx('c8a850'))   # brass nails
    return img(c), 8


def tab_A(active):
    c = Canvas(24, 16)
    c.rect(0, 0, 23, 15, OUT); c.rect(1, 1, 22, 14, hx('b08858') if active else hx('7a5434')); c.rect(1, 1, 22, 1, hx('c8a070') if active else hx('8a6444'))
    return img(c), 4


def card_A():
    c = Canvas(16, 16)
    c.rect(0, 0, 15, 15, hx('a07a52')); c.rect(1, 1, 14, 14, hx('fbf3e0')); c.rect(1, 14, 14, 14, hx('e8dcc0'))
    return img(c), 4


def bubble_A():
    c = Canvas(16, 16)
    c.rect(1, 0, 14, 15, OUT); c.rect(0, 1, 15, 14, OUT); c.rect(1, 1, 14, 14, hx('fbf3e0')); c.rect(1, 13, 14, 14, hx('e8dcc0'))
    return img(c), 4


# ---------------- style B: cream stall, rounded orange-brown edge, striped title bar
def frame_B():
    c = Canvas(24, 24)
    edge, cream, cream_d = hx('c0703a'), hx('fff4dc'), hx('f2e2c0')
    c.ell(12, 12, 12, 12, OUT); c.rect(4, 0, 19, 23, OUT); c.rect(0, 4, 23, 19, OUT)
    c.ell(12, 12, 11, 11, edge); c.rect(4, 1, 19, 22, edge); c.rect(1, 4, 22, 19, edge)
    c.ell(12, 12, 8, 8, cream); c.rect(5, 4, 18, 19, cream); c.rect(4, 5, 19, 18, cream)
    c.rect(4, 18, 19, 18, cream_d)
    c.rect(4, 2, 19, 2, hx('e0905a'))
    return img(c), 8


def tab_B(active):
    c = Canvas(24, 16)
    col = hx('fff4dc') if active else hx('e0a070')
    c.ell(8, 8, 8, 7.4, OUT); c.ell(16, 8, 8, 7.4, OUT); c.rect(8, 0, 16, 15, OUT)
    c.ell(8, 8, 7, 6.4, col); c.ell(16, 8, 7, 6.4, col); c.rect(8, 1, 16, 14, col)
    return img(c), 6


def card_B():
    c = Canvas(16, 16)
    c.rect(1, 0, 14, 15, hx('d89060')); c.rect(0, 1, 15, 14, hx('d89060')); c.rect(1, 1, 14, 14, hx('fffaf0')); c.rect(1, 14, 14, 14, hx('f2e2c0'))
    return img(c), 4


def bubble_B():
    c = Canvas(16, 16)
    c.ell(8, 8, 8, 8, OUT); c.rect(3, 0, 12, 15, OUT); c.rect(0, 3, 15, 12, OUT)
    c.ell(8, 8, 7, 7, hx('fff4dc')); c.rect(3, 1, 12, 14, hx('fff4dc')); c.rect(1, 3, 14, 12, hx('fff4dc'))
    return img(c), 5


def awning(w):
    a = Image.new('RGBA', (w, 12), (0, 0, 0, 0)); d = ImageDraw.Draw(a)
    for x in range(0, w, 12): d.rectangle((x, 0, x + 5, 9), fill=(217, 71, 90, 255)); d.rectangle((x + 6, 0, x + 11, 9), fill=(244, 234, 216, 255))
    for x in range(0, w, 6): d.ellipse((x, 6, x + 5, 11), fill=(217, 71, 90, 255) if (x // 6) % 2 == 0 else (244, 234, 216, 255))
    d.line((0, 0, w, 0), fill=OUT + (255,))
    return a


def mock(style):
    W, Hh = 430, 225
    fr, fb = (frame_A if style == 'A' else frame_B)()
    out = nine(fr, W, Hh, fb)
    d = ImageDraw.Draw(out); d.fontmode = '1'
    ink, ink2 = (58, 36, 32), (120, 90, 70)
    if style == 'B': out.alpha_composite(awning(W - 16), (8, 4))
    else:                                                    # a wooden title board across the top
        d0 = ImageDraw.Draw(out); d0.rectangle((6, 5, W - 7, 22), fill=(138, 90, 52, 255)); d0.line((6, 22, W - 7, 22), fill=(90, 58, 34, 255))
        for x in range(14, W - 14, 40): d0.point((x, 9), fill=(200, 168, 80, 255))
    d.text((16 if style == 'A' else 18, 8 if style == 'A' else 18), "땅굴 본부", font=F11, fill=ink if style == 'B' else (250, 240, 220))
    top = 28 if style == 'A' else 36
    for i, name in enumerate(["원정대", "장비", "마을", "이주", "기록", "설정"]):
        t, tb = (tab_A if style == 'A' else tab_B)(i == 0)
        tw = nine(t, 70, 22, tb); out.alpha_composite(tw, (12 if style == 'A' else 14, top + i * 26))
        d.text((24 if style == 'A' else 28, top + 5 + i * 26), name, font=F9, fill=ink if (i == 0 or style == 'B') else (250, 240, 220))
    cs, cb = (card_A if style == 'A' else card_B)()
    for j, k in enumerate(['digger', 'slinger', 'herbalist', 'embermage']):
        cx, cy = 92 + (j % 2) * 162, top + (j // 2) * 86
        out.alpha_composite(nine(cs, 156, 80, cb), (cx, cy))
        out.alpha_composite(H.build(k).image(1), (cx + 4, cy + 22))
        d.text((cx + 46, cy + 8), ["굴착병 도토", "투석꾼 체리", "약초사 모모", "불씨술사 루루"][j], font=F11, fill=ink)
        d.text((cx + 46, cy + 26), "Lv.138  피해 2.1K", font=F9, fill=ink2)
        bx = cx + 96
        d.rectangle((bx, cy + 52, bx + 52, cy + 70), fill=(106, 168, 79) if style == 'A' else (192, 112, 58), outline=OUT)
        d.text((bx + 7, cy + 55), "레벨업", font=F9, fill=(255, 255, 255))
    bs, bbw = (bubble_A if style == 'A' else bubble_B)()
    bub = nine(bs, 120, 22, bbw)
    return out, bub


if __name__ == '__main__':
    sheet = Image.new('RGBA', (2 * 450, 2 * 300), (0, 0, 0, 255))
    for b, bg in enumerate([(198, 222, 240), (40, 44, 54)]):
        sheet.paste(bg + (255,), (0, b * 300, sheet.width, (b + 1) * 300))
        for v, st in enumerate('AB'):
            m, bub = mock(st)
            sheet.alpha_composite(m, (10 + v * 450, b * 300 + 10))
            sheet.alpha_composite(bub, (20 + v * 450, b * 300 + 250))
            ImageDraw.Draw(sheet).text((30 + v * 450, b * 300 + 254), "보스가 나타났어!", font=F9, fill=(58, 36, 32))
    sheet.save('/tmp/popup_cand.png')
    print('ok')
