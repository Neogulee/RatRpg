# L1 tag icons + L2 boss chest candidates (scratch)
import sys
sys.path.insert(0, '/home/claude/ratrpg/tools')
from world_hd import Canvas, hx, OUT
from PIL import Image

def img(c, s=1):
    im = Image.new('RGBA', (c.w * s, c.h * s), (0, 0, 0, 0))
    for y in range(c.h):
        for x in range(c.w):
            if c.g[y][x]: im.paste(c.g[y][x] + (255,), (x * s, y * s, (x + 1) * s, (y + 1) * s))
    return im

TAGS = ['ember', 'cheese', 'stone', 'swarm', 'hunt', 'treasure']
TAG_COL = {'ember': 'f08a3a', 'cheese': 'f2c040', 'stone': '9a9eb0', 'swarm': 'c4bcc8', 'hunt': 'd9475a', 'treasure': 'f2c040'}
BADGE = {'ember': 'c0602a', 'cheese': 'c8962a', 'stone': '5a5e70', 'swarm': '6a6470', 'hunt': '8a2a3a', 'treasure': '3a6a8a'}


def symbol(c, tag, n, ox=0, oy=0):
    """draw the tag's symbol in an n x n box (n = 10 or 20)"""
    s = n / 10.0
    def E(x, y, rx, ry, col): c.ell(ox + x * s, oy + y * s, rx * s, ry * s, hx(col))
    def R(x0, y0, x1, y1, col): c.rect(int(ox + x0 * s), int(oy + y0 * s), int(ox + x1 * s), int(oy + y1 * s), hx(col))
    if tag == 'ember':
        E(5, 6.5, 3.2, 3.2, 'f08a3a'); E(5, 4.5, 2.2, 3, 'f08a3a'); E(5, 2.4, 1.1, 1.6, 'f08a3a'); E(5, 6.5, 1.6, 1.8, 'ffd860')
    elif tag == 'cheese':
        y0, y1 = int(oy + 2.5 * s), int(oy + 8.5 * s)          # a wedge, filled pixel row by pixel row
        for yy in range(y0, y1 + 1):
            t = (yy - y0) / max(1, y1 - y0)
            c.rect(int(ox + 1 * s), yy, int(ox + (1 + 8 * (1 - t * .15)) * s * (0.25 + .75 * t)), yy, hx('f2c040'))
        c.rect(int(ox + 1 * s), y0, int(ox + 3 * s), y0, hx('e8b030')); E(3.5, 6, .9, .9, 'c8962a'); E(6, 7.5, .8, .8, 'c8962a'); E(4.5, 4, .6, .6, 'c8962a')
    elif tag == 'stone':
        E(5, 6, 4, 3.2, '9a9eb0'); E(4, 5, 2.4, 1.8, 'c8ccd8'); R(5, 7, 7, 7, '6a6e80')
    elif tag == 'swarm':                                  # three little rat heads
        for (x, y) in ((3, 6.5), (7, 6.5), (5, 3.5)):
            E(x - 1.2, y - 1.2, .9, .9, 'c4bcc8'); E(x + 1.2, y - 1.2, .9, .9, 'c4bcc8'); E(x, y, 1.6, 1.4, 'f8dcc6')
    elif tag == 'hunt':                                   # target
        E(5, 5, 4, 4, 'f4f0e8'); E(5, 5, 2.8, 2.8, 'd9475a'); E(5, 5, 1.4, 1.4, 'f4f0e8'); E(5, 5, .6, .6, 'd9475a')
    else:                                                 # treasure: coin + sparkle
        E(5, 5.5, 3.6, 3.6, 'f2c040'); E(5, 5.5, 2.2, 2.2, 'ffe08a'); R(5, 4, 5, 7, 'c8962a'); R(8, 1, 8, 3, 'fff2b0'); R(7, 2, 9, 2, 'fff2b0')


def tag_icon(tag, n, badge):
    c = Canvas(n + 2, n + 2)
    if badge:
        c.ell((n + 2) / 2, (n + 2) / 2, n / 2 + .6, n / 2 + .6, hx(BADGE[tag]))
        c.ell((n + 2) / 2 - n * .08, (n + 2) / 2 - n * .08, n / 2 - n * .12, n / 2 - n * .12, hx(BADGE[tag]))
        symbol(c, tag, int(n * .8), 1 + n * .1, 1 + n * .1)
    else:
        symbol(c, tag, n, 1, 1)
    c.outline()
    return c


def chest(kind, grade, opened):
    wood, wood_d, metal = {0: ('a07a52', '7a5434', 'b8bcc8'), 1: ('7a7e90', '5a5e70', 'e8e8f0'), 2: ('b08858', '7a5434', 'f2c040')}[grade]
    glow = {0: 'e8e0d4', 1: '9ab8f0', 2: 'ffe08a'}[grade]
    if kind == 'chest':
        c = Canvas(30, 26)
        c.rect(3, 12, 26, 24, hx(wood)); c.rect(3, 22, 26, 24, hx(wood_d))
        for x in (3, 13, 16, 26): c.rect(x, 12, x, 24, hx(metal))
        if opened:
            c.rect(3, 4, 26, 8, hx(wood_d)); c.rect(4, 5, 25, 7, hx(wood))
            c.rect(5, 10, 24, 12, hx('3a2a30'))
            for (x, y) in ((10, 9), (15, 7), (20, 9), (15, 2), (8, 4), (22, 3)): c.ell(x, y, 1.6, 1.6, hx(glow))
        else:
            c.ell(15, 12, 12, 6, hx(wood), clip=lambda x, y: y <= 12); c.rect(3, 11, 26, 12, hx(wood_d))
            c.rect(13, 8, 16, 15, hx(metal)); c.put(14, 13, hx('3a2a30'))
            if grade == 2: c.put(7, 9, hx('fff2b0')); c.put(22, 8, hx('fff2b0'))
    else:                                                 # bundle: a cloth sack tied with a knot
        cloth, cloth_d = {0: ('d8c8a8', 'b0a080'), 1: ('9ab8f0', '6a88c8'), 2: ('d9475a', 'a8303e')}[grade]
        c = Canvas(30, 26)
        c.ell(15, 17, 12, 8.5, hx(cloth_d)); c.ell(14, 16, 11, 7.6, hx(cloth))
        for (x, y) in ((8, 15), (14, 19), (20, 14), (11, 21), (19, 20)): c.put(x, y, hx(cloth_d))
        if opened:
            c.ell(15, 9, 9, 3, hx('3a2a30'))
            c.ell(15, 9, 7, 2, hx(glow))
            for (x, y) in ((9, 4), (15, 2), (21, 4), (12, 6), (18, 6)): c.ell(x, y, 1.4, 1.4, hx(glow))
            c.rect(4, 8, 7, 10, hx(cloth)); c.rect(23, 8, 26, 10, hx(cloth))   # loosened ears of the knot
        else:
            c.ell(15, 8, 4, 3, hx(cloth)); c.rect(13, 8, 17, 9, hx(metal))      # knot + a coloured cord
            c.ell(10, 5, 3, 2, hx(cloth)); c.ell(20, 5, 3, 2, hx(cloth))
            if grade == 2: c.put(6, 12, hx('fff2b0')); c.put(24, 11, hx('fff2b0'))
    c.outline()
    return c


if __name__ == '__main__':
    out = Image.new('RGBA', (2 * 380, 2 * 120), (0, 0, 0, 255))
    for b, bg in enumerate([(236, 238, 242), (40, 44, 54)]):
        out.paste(bg + (255,), (0, b * 120, out.width, (b + 1) * 120))
        for v, badge in enumerate((True, False)):
            x0 = 10 + v * 380
            for i, t in enumerate(TAGS):
                out.alpha_composite(img(tag_icon(t, 12, badge), 2), (x0 + i * 34, b * 120 + 10))     # 12px at 2x
                out.alpha_composite(img(tag_icon(t, 24, badge), 2), (x0 + i * 58, b * 120 + 50))     # 24px at 2x
    out.save('/tmp/tags_cand.png')
    ch = Image.new('RGBA', (2 * 400, 2 * 80), (0, 0, 0, 255))
    for b, bg in enumerate([(236, 238, 242), (40, 44, 54)]):
        ch.paste(bg + (255,), (0, b * 80, ch.width, (b + 1) * 80))
        for v, kind in enumerate(('chest', 'bundle')):
            for g in range(3):
                for o in (False, True):
                    ch.alpha_composite(img(chest(kind, g, o), 2), (10 + v * 400 + (g * 2 + o) * 64, b * 80 + 10))
    ch.save('/tmp/chest_cand.png')
    print('ok')
