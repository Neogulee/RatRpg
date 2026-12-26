"""Loot art (notes/loot.md). Choices by the user 2026-12-17: tag icons = round badge, boss chest = wooden chest.

icon_tag_<tag> (12x12) / icon_tag_<tag>_24 (24x24): badge in the tag's colour + its symbol (Core KeywordTag order).
chest_<0|1|2>_<closed|open> (30x26): wooden chest, metal bands by grade (plain / silver / gold).
icon_slot_<weapon|armor|charm> (12x12) / _24: equipment part icons (B request R4b).
icon_item_<slot>_<n> (24x24): one picture per item name, in the order of Loc "wname_<slot>" (12-25).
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


# ---- one picture per item name (12-25: every drop wore one of three slot icons). Order = Loc "wname_<slot>" lists.
ITEM_COUNTS = {'weapon': 7, 'armor': 6, 'charm': 6}


def item_icon(slot, i, size=24):
    c = Canvas(size, size)
    s = (size - 2) / 10.0
    def X(v): return int(round(1 + v * s))
    def E(x, y, rx, ry, col): c.ell(1 + x * s, 1 + y * s, max(.6, rx * s), max(.6, ry * s), hx(col) if col else None)
    def R(x0, y0, x1, y1, col): c.rect(X(x0), X(y0), X(x1) - 1, X(y1) - 1, hx(col))
    def D(x, y, col): c.put(X(x), X(y), hx(col))
    def L(x0, y0, x1, y1, col, w=1.0):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * s) * 2 + 1
        ww = max(1, int(round(w * s / 2.2)))
        for k in range(n + 1):
            t = k / n
            for dx in range(ww):
                for dy in range(ww): c.put(X(x0 + (x1 - x0) * t) + dx, X(y0 + (y1 - y0) * t) + dy, hx(col))
    def body(col, shade, neck=True):                       # a torso piece: shoulders, waist
        y0, y1 = X(1.6), X(9)
        for yy in range(y0, y1 + 1):
            t = (yy - y0) / max(1, y1 - y0)
            half = (4.4 if t < .28 else 3.5 - (t - .28) * .9) * s
            c.rect(int(1 + 5 * s - half), yy, int(1 + 5 * s + half) - 1, yy, hx(col))
            c.rect(int(1 + 5 * s + half * .45), yy, int(1 + 5 * s + half) - 1, yy, hx(shade))
        if neck: E(5, 1.5, 1.7, 1.5, None)
    def cord(): L(2, 0.6, 5, 3.6, 'c8a070'); L(8, 0.6, 5, 3.6, 'c8a070')
    if slot == 'weapon':
        if i == 0:      # needle sword: a sewing needle with a thread-wrapped grip
            L(2.6, 7.4, 8.8, 1.2, 'e8e8f0', 1.2); L(3.4, 7.6, 8.8, 2.2, 'a8acbc')
            L(1.2, 8.8, 3.0, 7.0, 'd9475a', 1.6); D(1.6, 8.6, 'f07a84'); L(2.2, 5.8, 4.2, 7.8, 'c8962a', 1.2)
        elif i == 1:    # toothpick spear with a red ribbon
            L(1.2, 8.8, 8.6, 1.4, 'e6c88a', 1.2); L(2.0, 8.8, 8.6, 2.2, 'b8965a'); D(8.8, 1.0, 'fff2d0')
            L(6.2, 4.6, 5.0, 6.4, 'd9475a', 1.2); L(6.4, 4.8, 7.6, 6.2, 'd9475a')
        elif i == 2:    # fork trident
            L(1.2, 8.8, 5.2, 4.8, 'b8bcc8', 1.3); L(3.8, 3.6, 6.6, 6.4, 'e8e8f0', 1.2)
            L(3.8, 3.6, 5.8, 0.8, 'e8e8f0', 1.1); L(5.2, 5.0, 7.6, 2.2, 'e8e8f0', 1.1); L(6.6, 6.4, 9.2, 4.2, 'e8e8f0', 1.1)
        elif i == 3:    # acorn mallet
            L(1.2, 8.8, 5.6, 4.4, '8a5a34', 1.4); E(6.8, 3.4, 2.6, 2.6, 'c8904c'); E(6.0, 4.0, 1.0, 1.0, 'e6b878')
            E(7.6, 2.4, 2.5, 1.7, '6b4423'); D(8.6, 1.0, '6b4423')
        elif i == 4:    # thorn dagger
            L(3.8, 6.2, 8.4, 1.6, '6ab060', 1.8); L(4.6, 6.2, 8.4, 2.4, 'a8e090'); D(8.8, 1.0, 'd8f8c0')
            L(2.6, 4.8, 5.2, 7.4, 'c8962a', 1.3); L(1.2, 8.8, 3.2, 6.8, '8a5a34', 1.4)
        elif i == 5:    # nail pick: a bent nail on a stick
            L(1.2, 8.8, 6.4, 3.6, '8a5a34', 1.3); L(4.2, 1.8, 8.4, 6.0, 'c8ccd8', 1.3); L(4.0, 2.6, 7.6, 6.2, '80849a')
            L(3.2, 1.0, 5.0, 2.8, 'e8e8f0', 1.5); D(8.8, 6.6, 'e8e8f0')
        else:           # match torch
            L(1.2, 8.8, 6.2, 3.8, 'e6c88a', 1.3); E(7.0, 3.2, 1.7, 1.7, 'd9475a')
            E(7.6, 1.8, 1.5, 1.9, 'f08a3a'); E(7.6, 2.2, .7, 1.0, 'ffd860')
    elif slot == 'armor':
        if i == 0:      # leather vest
            body('a8744a', '86583a'); R(4.7, 3.0, 5.3, 9.0, '6b4423'); D(4.0, 4.6, 'e6c88a'); D(4.0, 6.6, 'e6c88a')
        elif i == 1:    # quilted coat
            body('c8cce0', 'a0a4c0')
            for k in range(4): L(2.4, 3.4 + k * 1.6, 7.6, 4.6 + k * 1.6 - 1.2, '8088a8')
            R(4.7, 3.0, 5.3, 9.0, '8088a8')
        elif i == 2:    # cheese plate
            body('f2c84a', 'd09a2a'); E(3.8, 4.6, .9, .9, 'c8902a'); E(6.2, 6.4, 1.1, 1.1, 'c8902a'); E(4.4, 7.6, .7, .7, 'c8902a')
        elif i == 3:    # leaf cloak
            E(5, 5.6, 3.8, 4.3, '6ab060'); E(6.4, 6.0, 2.2, 3.6, '468a44'); L(5, 2.0, 5, 9.4, 'a8e090')
            L(5, 4.4, 3.0, 3.4, 'a8e090'); L(5, 6.4, 3.0, 5.4, 'a8e090'); L(5, 5.4, 7.0, 4.4, '8ad078'); D(5, 1.0, '8a5a34')
        elif i == 4:    # walnut helm
            E(5, 5.4, 4.2, 3.8, 'b0804a'); E(6.6, 5.8, 2.4, 3.2, '8a5e34')
            for yy in range(X(6.8), size):               # a dome: cut the lower half away
                for xx in range(size): c.g[yy][xx] = None
            R(1.0, 6.2, 9.0, 7.2, '6b4423'); L(5, 1.8, 5, 6.0, '6b4423'); L(3.0, 2.6, 3.4, 6.0, '9a6a3c'); L(7.0, 2.6, 6.8, 6.0, '6b4423')
        else:           # moss mantle
            body('5e9a5e', '3e7448', neck=False)
            for (x, y) in ((2.4, 3.0), (4.0, 4.4), (6.2, 3.4), (3.0, 6.2), (5.4, 6.8), (7.0, 5.6), (4.2, 8.2), (6.4, 8.4)): D(x, y, 'a8e090')
            L(3.6, 1.8, 6.4, 1.8, 'c8a070', 1.2); D(5, 2.6, 'f2c040')
    else:
        if i == 0:      # acorn charm
            cord(); E(5, 6.6, 2.4, 2.6, 'c8904c'); E(4.3, 6.4, .8, 1.0, 'e6b878'); E(5, 4.6, 2.7, 1.5, '6b4423')
        elif i == 1:    # little bell
            cord(); E(5, 6.4, 2.9, 2.9, 'f2c040'); E(6.2, 6.8, 1.5, 2.2, 'c8962a'); E(4.0, 5.4, .9, .9, 'fff2b0')
            L(3.6, 7.6, 6.4, 7.6, '6b4423'); D(5, 8.2, '6b4423')
        elif i == 2:    # lucky button
            E(5, 5, 4.0, 4.0, 'd9475a'); E(5, 5, 3.0, 3.0, 'f07a84'); E(5.6, 5.6, 2.6, 2.6, 'd9475a')
            for (x, y) in ((4.0, 4.0), (5.8, 4.0), (4.0, 5.8), (5.8, 5.8)): D(x, y, '6a1a2a')
        elif i == 3:    # cheese pendant
            cord()
            for k in range(X(4.0), X(9.0)):
                t = (k - X(4.0)) / max(1, X(9.0) - X(4.0))
                c.rect(int(1 + (5 - 3.4 * t) * s), k, int(1 + (5 + 3.4 * t) * s), k, hx('f2c84a'))
            E(4.2, 7.4, .8, .8, 'c8902a'); E(6.2, 8.0, .7, .7, 'c8902a'); D(5.2, 5.8, 'fff2b0')
        elif i == 4:    # feather pin
            for k in range(0, 30):
                t = k / 29.0
                wv = 1.7 * (1 - abs(t - .45) * 1.6)
                if wv > 0: E(2.2 + 6.0 * t, 8.0 - 6.4 * t, max(.5, wv), max(.5, wv), '6fc8d8' if t > .62 else 'f0f0f8')
            L(1.2, 9.0, 8.4, 1.4, '9aa0b8')
        else:           # shiny marble
            E(5, 5.2, 3.8, 3.8, '6fb6ff'); E(5.8, 6.0, 2.6, 2.6, '4a8ad8'); E(4.6, 5.0, 1.6, 2.4, 'a8d8ff'); E(3.6, 3.6, .9, .9, 'ffffff')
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


# ---------------------------------------------------------------- quirk (trait) icons, backlog F2 (12-26)
# icon_trait_<n> (12x12) / icon_trait_<n>_24 (24x24), n = Core MemberTrait number 1..8 (0 = no quirk, no icon).
# Same sizes and outline as the tag badges, but a bare object instead of a round badge, so a quirk is never taken for a
# tag: each has its own silhouette and its own colour. Drawn by hand on a 10x10 grid (the outline goes around it);
# the 24px one is that grid doubled with its stairs smoothed (_double), then touched up where TRAIT_24 says.
TRAIT_ART = [
    # 1 glutton (heals count double): a biscuit with a bite out of it
    ({'a': 'e6b46a', 'A': 'c48a44', 'c': '6e4428', 'h': 'f6d69a'},
     ['...aaa....',
      '.ahaaa....',
      'ahaaca....',
      'aaaaaaa...',
      'acaaaaaaaa',
      'aaaaacaaaA',
      'aaaaaaaaAA',
      '.aacaaaAA.',
      '.aaaaaAAA.',
      '...AAAA...']),
    # 2 curious (training costs less): a magnifying glass
    ({'f': 'd9a441', 'l': 'bfeaf4', 'L': '8fd0e6', 'w': 'ffffff', 'h': '9a6238', 'H': '6e4428'},
     ['..ffff....',
      '.fllllf...',
      'flwlllLf..',
      'flwllLLf..',
      'fllllLLf..',
      'fllLLLLf..',
      '.fLLLLf...',
      '..ffffhh..',
      '.......hH.',
      '........HH']),
    # 3 diligent (shop jobs +50%): a broom
    ({'h': 'a8703c', 'H': '7a4e28', 'r': 'd9475a', 'y': 'f2c84a', 'o': 'c89a2c'},
     ['........hh',
      '.......hH.',
      '......hH..',
      '.....hH...',
      '...rrH....',
      '..yyrr....',
      '.yyoyyr...',
      'yyoyyoy...',
      'yoyyoyy...',
      'oyyoyy....']),
    # 4 timid (takes less damage, more so at the back): a bead of cold sweat
    ({'b': '6fb6ff', 'B': '3f86d6', 'w': 'ffffff'},
     ['....bb....',
      '....bb....',
      '...bbbb...',
      '...bbbb...',
      '..bwbbbb..',
      '.bwwbbbbb.',
      '.bwbbbbBb.',
      '.bbbbbBBb.',
      '..bbBBBb..',
      '...BBBB...']),
    # 5 brave (more damage while healthy): a bold heart
    ({'r': 'e8485c', 'R': 'a82a3e', 'w': 'ffb4bc'},
     ['..........',
      '.rrr..rrr.',
      'rwwrrrrrrr',
      'rwrrrrrrrR',
      'rrrrrrrrrR',
      'rrrrrrrrRR',
      '.rrrrrrRR.',
      '..rrrrRR..',
      '...rrRR...',
      '....RR....']),
    # 6 lucky (better gear luck): a four-leaf clover
    ({'g': '6cc45a', 'G': '3e8f4a', 'l': 'b6ec9a'},
     ['.gg....gg.',
      'glgg..gggg',
      'ggggggggGg',
      '.gggGGggG.',
      '...gGGg...',
      '.gggGGggG.',
      'ggggggggGg',
      'gggg..gGGG',
      '.gg..G.GG.',
      '....GG....']),
    # 7 stubborn (more max HP): a brick wall (nothing moves it)
    ({'r': 'c8683e', 'R': '9a4a2c', 'm': 'f0dcc0'},
     ['..........',
      'rrrrmrrrrr',
      'rrrRmrrrrR',
      'mmmmmmmmmm',
      'rrmrrrrmrr',
      'rRmrrrRmrR',
      'mmmmmmmmmm',
      'rrrrmrrrrr',
      'rrrRmrrrrR',
      '..........']),
    # 8 nimble (attacks faster): a wing
    ({'w': 'f6f4fa', 's': 'b4bcd6', 'S': '8a94b4'},
     ['..........',
      '.....wwww.',
      '...wwwwwww',
      '..wwwwwwww',
      '.wwwwwwwws',
      'wwwwwwwwss',
      'www.wwwss.',
      'ss..ww.s..',
      '....ss....',
      '..........']),
]
TRAIT_24 = {0: [(11, 1, '.'), (11, 2, '.'), (11, 3, '.')]}       # per quirk index: [(x, y, colour letter or '.')] touch-ups in the 20x20 doubled grid (the biscuit's bite, rounder)


def _double(rows):
    """Scale2x: every cell becomes four, a stair step between two colours becomes a slope."""
    h, w = len(rows), len(rows[0])
    def at(x, y): return rows[y][x] if 0 <= x < w and 0 <= y < h else '.'
    out = [[None] * (w * 2) for _ in range(h * 2)]
    for y in range(h):
        for x in range(w):
            p, a, b, c, d = at(x, y), at(x, y - 1), at(x + 1, y), at(x - 1, y), at(x, y + 1)
            out[y * 2][x * 2] = a if (c == a and c != d and a != b) else p
            out[y * 2][x * 2 + 1] = b if (a == b and a != c and b != d) else p
            out[y * 2 + 1][x * 2] = c if (d == c and d != b and c != a) else p
            out[y * 2 + 1][x * 2 + 1] = d if (b == d and b != a and d != c) else p
    return [''.join(r) for r in out]


def trait_icon(i, size):
    """i = 0..7 for MemberTrait 1..8."""
    pal, rows = TRAIT_ART[i]
    c = Canvas(size, size)
    if size == 12: grid, off = rows, 1
    else:
        grid, off = [list(r) for r in _double(rows)], 2
        for (x, y, ch) in TRAIT_24.get(i, ()): grid[y][x] = ch
    for y, r in enumerate(grid):
        for x, ch in enumerate(r):
            if ch != '.': c.put(off + x, off + y, hx(pal[ch]))
    c.outline()
    return c


def build_all():
    out = []
    def add(name, cv):
        rows, pal = cv.rows(); out.append((name, rows, pal))
    for t in TAGS:
        add('icon_tag_' + t, tag_icon(t, 12)); add('icon_tag_' + t + '_24', tag_icon(t, 24))
    for i in range(len(TRAIT_ART)):
        add('icon_trait_%d' % (i + 1), trait_icon(i, 12)); add('icon_trait_%d_24' % (i + 1), trait_icon(i, 24))
    for g in range(3):
        add('chest_%d_closed' % g, chest(g, False)); add('chest_%d_open' % g, chest(g, True))
    for sl in ('weapon', 'armor', 'charm'):
        add('icon_slot_' + sl, slot_icon(sl, 12)); add('icon_slot_' + sl + '_24', slot_icon(sl, 24))
    for sl in ('weapon', 'armor', 'charm'):
        for i in range(ITEM_COUNTS[sl]): add('icon_item_%s_%d' % (sl, i), item_icon(sl, i))
    for r in range(5): add('frame_item_%d' % r, item_frame(r))
    add('frame_item_keyword', keyword_overlay())
    return out
