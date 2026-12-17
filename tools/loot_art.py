"""Loot art (notes/loot.md). Choices by the user 2026-12-17: tag icons = round badge, boss chest = wooden chest.

icon_tag_<tag> (12x12) / icon_tag_<tag>_24 (24x24): badge in the tag's colour + its symbol (Core KeywordTag order).
chest_<0|1|2>_<closed|open> (30x26): wooden chest, metal bands by grade (plain / silver / gold).
icon_slot_<weapon|armor|charm> (12x12) / _24: equipment part icons (B request R4b).
frame_item_<0..4> (24x24): item border in the UI's rarity colours; frame_item_keyword (24x24): gold sheen + corner
sparkles laid over a keyword item.
build_all() -> list of (name, rows, palette)
"""
from world_hd import Canvas, hx, OUT

TAGS = ['ember', 'cheese', 'stone', 'swarm', 'hunt', 'treasure']          # = Core KeywordTag order
BADGE = {'ember': 'c0602a', 'cheese': 'c8962a', 'stone': '5a5e70', 'swarm': '6a6470', 'hunt': '8a2a3a', 'treasure': '3a6a8a'}
RARITY = ['c8c2cc', '7fd06a', '6fb6ff', 'd9a8ff', 'ffb340']                 # = UiKit.RarityColors


def symbol(c, tag, n, ox, oy):
    s = n / 10.0
    def E(x, y, rx, ry, col): c.ell(ox + x * s, oy + y * s, max(.6, rx * s), max(.6, ry * s), hx(col))
    def R(x0, y0, x1, y1, col): c.rect(int(ox + x0 * s), int(oy + y0 * s), int(ox + x1 * s), int(oy + y1 * s), hx(col))
    if tag == 'ember':
        E(5, 6.5, 3.2, 3.2, 'f08a3a'); E(5, 4.5, 2.2, 3, 'f08a3a'); E(5, 2.4, 1.1, 1.6, 'f08a3a'); E(5, 6.5, 1.6, 1.8, 'ffd860')
    elif tag == 'cheese':
        y0, y1 = int(oy + 2.5 * s), int(oy + 8.5 * s)
        for yy in range(y0, y1 + 1):
            t = (yy - y0) / max(1, y1 - y0)
            c.rect(int(ox + 1 * s), yy, int(ox + (1 + 8 * (1 - t * .15)) * s * (0.25 + .75 * t)), yy, hx('f2c040'))
        c.rect(int(ox + 1 * s), y0, int(ox + 3 * s), y0, hx('e8b030'))
        E(3.5, 6.5, .9, .9, 'c8962a'); E(6, 7.5, .8, .8, 'c8962a')
    elif tag == 'stone':
        E(5, 6, 4, 3.2, '9a9eb0'); E(4, 5, 2.4, 1.8, 'c8ccd8'); R(5, 7, 7, 7, '6a6e80')
    elif tag == 'swarm':
        for (x, y) in ((3, 6.5), (7, 6.5), (5, 3.5)):
            E(x - 1.2, y - 1.2, .9, .9, 'c4bcc8'); E(x + 1.2, y - 1.2, .9, .9, 'c4bcc8'); E(x, y, 1.6, 1.4, 'f8dcc6')
    elif tag == 'hunt':
        E(5, 5, 4, 4, 'f4f0e8'); E(5, 5, 2.8, 2.8, 'd9475a'); E(5, 5, 1.4, 1.4, 'f4f0e8'); E(5, 5, .6, .6, 'd9475a')
    else:
        E(5, 5.5, 3.6, 3.6, 'f2c040'); E(5, 5.5, 2.2, 2.2, 'ffe08a'); R(5, 4, 5, 7, 'c8962a'); R(8, 1, 8, 3, 'fff2b0'); R(7, 2, 9, 2, 'fff2b0')


def tag_icon(tag, size):
    n = size - 2
    c = Canvas(size, size)
    c.ell(size / 2, size / 2, n / 2 + .4, n / 2 + .4, hx(BADGE[tag]))
    symbol(c, tag, int(n * .82), 1 + n * .09, 1 + n * .09)
    c.outline()
    return c


def chest(grade, opened):
    wood, wood_d = hx('a07a52'), hx('7a5434')
    metal = hx(['b8bcc8', 'e8e8f0', 'f2c040'][grade])
    glow = hx(['e8e0d4', '9ab8f0', 'ffe08a'][grade])
    c = Canvas(30, 26)
    c.rect(3, 12, 26, 24, wood); c.rect(3, 22, 26, 24, wood_d)
    for x in (3, 13, 16, 26): c.rect(x, 12, x, 24, metal)
    if opened:
        c.rect(3, 4, 26, 8, wood_d); c.rect(4, 5, 25, 7, wood)
        c.rect(5, 10, 24, 12, hx('3a2a30'))
        for (x, y) in ((10, 9), (15, 7), (20, 9), (15, 2), (8, 4), (22, 3)): c.ell(x, y, 1.6, 1.6, glow)
    else:
        c.ell(15, 12, 12, 6, wood, clip=lambda x, y: y <= 12); c.rect(3, 11, 26, 12, wood_d)
        c.rect(13, 8, 16, 15, metal); c.put(14, 13, hx('3a2a30'))
        if grade == 2: c.put(7, 9, hx('fff2b0')); c.put(22, 8, hx('fff2b0'))
    c.outline()
    return c


def slot_icon(slot, size):
    c = Canvas(size, size)
    s = (size - 2) / 10.0
    def E(x, y, rx, ry, col): c.ell(1 + x * s, 1 + y * s, max(.6, rx * s), max(.6, ry * s), hx(col))
    def L(x0, y0, x1, y1, col, w=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * s) * 2 + 1
        for i in range(n + 1):
            t = i / n
            for d in range(max(1, int(w * s))): c.put(int(round(1 + (x0 + (x1 - x0) * t) * s)) + d, int(round(1 + (y0 + (y1 - y0) * t) * s)), hx(col))
    if slot == 'weapon':                                   # a little sword
        L(2, 8, 8, 2, 'e8e8f0', 1.4); L(3, 8, 8, 3, 'b8bcc8'); L(1.5, 6.5, 3.5, 8.5, 'c8962a', 1.2); L(1, 9, 2, 8, '8a5a34', 1.2)
    elif slot == 'armor':                                  # a breastplate: shoulders, a neck notch, a belt
        def P(x, y): return int(round(1 + x * s)), int(round(1 + y * s))
        for yy in range(P(0, 1.5)[1], P(0, 9)[1] + 1):
            t = (yy - P(0, 1.5)[1]) / max(1, P(0, 9)[1] - P(0, 1.5)[1])
            half = (4.4 if t < .3 else 3.4 - (t - .3) * 1.2) * s
            c.rect(int(1 + 5 * s - half), yy, int(1 + 5 * s + half) - 1, yy, hx('9a9eb0'))
        c.ell(1 + 5 * s, 1 + 1.5 * s, 1.6 * s, 1.4 * s, None)
        c.rect(P(1.6, 6.4)[0], P(0, 6.4)[1], P(8.4, 0)[0] - 1, P(0, 6.4)[1] + max(0, int(s) - 1), hx('7a5434'))
        c.rect(P(4.5, 3)[0], P(0, 3)[1], P(5.5, 0)[0], P(0, 5.8)[1], hx('c8ccd8'))
    else:                                                  # a charm on a cord
        L(2, 1, 5, 4, 'c8a070'); L(8, 1, 5, 4, 'c8a070'); E(5, 6.5, 2.8, 2.8, '6fb6ff'); E(4.4, 5.8, 1, 1, 'e8f4ff')
    c.outline()
    return c


def item_frame(rarity):
    c = Canvas(24, 24)
    col, dark = hx(RARITY[rarity]), hx('3a2a30')
    for (x0, y0, x1, y1, cc) in ((0, 0, 23, 0, dark), (0, 23, 23, 23, dark), (0, 0, 0, 23, dark), (23, 0, 23, 23, dark)): c.rect(x0, y0, x1, y1, cc)
    for (x0, y0, x1, y1) in ((1, 1, 22, 1), (1, 22, 22, 22), (1, 1, 1, 22), (22, 1, 22, 22)): c.rect(x0, y0, x1, y1, col)
    if rarity >= 3:                                        # epic / legendary: corner studs
        for (x, y) in ((2, 2), (21, 2), (2, 21), (21, 21)): c.put(x, y, col)
    return c


def keyword_overlay():
    c = Canvas(24, 24)
    gold, light = hx('f2c040'), hx('fff2b0')
    for (x, y) in ((2, 2), (21, 2), (2, 21), (21, 21)):    # four corner sparkles
        for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): c.put(x + dx, y + dy, light if (dx, dy) == (0, 0) else gold)
    for i in range(5):                                     # a diagonal sheen across the top-left
        c.put(4 + i, 9 - i, light); c.put(5 + i, 9 - i, light)
    return c


def build_all():
    out = []
    def add(name, cv):
        rows, pal = cv.rows(); out.append((name, rows, pal))
    for t in TAGS:
        add('icon_tag_' + t, tag_icon(t, 12)); add('icon_tag_' + t + '_24', tag_icon(t, 24))
    for g in range(3):
        add('chest_%d_closed' % g, chest(g, False)); add('chest_%d_open' % g, chest(g, True))
    for sl in ('weapon', 'armor', 'charm'):
        add('icon_slot_' + sl, slot_icon(sl, 12)); add('icon_slot_' + sl + '_24', slot_icon(sl, 24))
    for r in range(5): add('frame_item_%d' % r, item_frame(r))
    add('frame_item_keyword', keyword_overlay())
    return out
