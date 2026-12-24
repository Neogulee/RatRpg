"""48px rat-folk heroes (chosen direction B: job headwear, big round ears, big highlighted eyes, cheeks,
calm clothes with one accent colour, thick dark-brown outline, two-tone cel shading). Original designs.

build(hero_key, pose='idle'|'atk', mood='open'|'happy'|'hurt') -> Canvas (40x48, faces right)
"""
from PIL import Image

W, H = 40, 48


def hexc(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


OUT = hexc('3a2420')
SKIN, SKIN_S = hexc('f8dcc6'), hexc('e8b8a0')
EAR, EAR_S, EAR_IN = hexc('c4bcc8'), hexc('9e94a6'), hexc('f2a6b4')
CHEEK = hexc('f49aa8')
EYE_D, EYE_M, WHITE = hexc('3a2430'), hexc('6a4a5a'), hexc('ffffff')
TAIL = hexc('e8a0ac')
RED = hexc('d9475a')


class Canvas:
    def __init__(self):
        self.g = [[None] * W for _ in range(H)]

    def put(self, x, y, c):
        if 0 <= x < W and 0 <= y < H: self.g[y][x] = c

    def get(self, x, y):
        return self.g[y][x] if 0 <= x < W and 0 <= y < H else None

    def ell(self, cx, cy, rx, ry, c, only=None, clip=None):
        for y in range(H):
            for x in range(W):
                if ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2 <= 1:
                    if only is not None and self.g[y][x] not in only: continue
                    if clip and not clip(x, y): continue
                    self.g[y][x] = c

    def rect(self, x0, y0, x1, y1, c, only=None):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if only is None or self.get(x, y) in only: self.put(x, y, c)

    def poly(self, pts, c, only=None):
        ys = [p[1] for p in pts]
        for y in range(int(min(ys)), int(max(ys)) + 1):
            xs = []
            for i in range(len(pts)):
                (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % len(pts)]
                yy = y + .5
                if (y0 <= yy < y1) or (y1 <= yy < y0):
                    xs.append(x0 + (yy - y0) * (x1 - x0) / (y1 - y0))
            xs.sort()
            for a, b in zip(xs[::2], xs[1::2]):
                for x in range(int(round(a)), int(round(b))):
                    if only is None or self.get(x, y) in only: self.put(x, y, c)

    def line(self, x0, y0, x1, y1, c, w=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0))) * 2 + 1
        for i in range(n + 1):
            t = i / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            for dx in range(w):
                for dy in range(w): self.put(int(round(x)) + dx, int(round(y)) + dy, c)

    def outline(self):
        g2 = [r[:] for r in self.g]
        for y in range(H):
            for x in range(W):
                if self.g[y][x] is not None: continue
                if any(self.get(x + dx, y + dy) not in (None, OUT) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    g2[y][x] = OUT
        self.g = g2

    def image(self, scale=1):
        im = Image.new('RGBA', (W * scale, H * scale), (0, 0, 0, 0))
        for y in range(H):
            for x in range(W):
                c = self.g[y][x]
                if c: im.paste(c + (255,), (x * scale, y * scale, (x + 1) * scale, (y + 1) * scale))
        return im

    def to_rows(self):
        """-> (rows, palette char->hex). Transparent is '.'."""
        chars = 'kabcdefghijlmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
        pal, rev = {'.': None}, {}
        rev[OUT] = 'k'; pal['k'] = '%02x%02x%02x' % OUT
        rows = []
        for y in range(H):
            r = ''
            for x in range(W):
                c = self.g[y][x]
                if c is None: r += '.'; continue
                if c not in rev:
                    ch = next(ch for ch in chars if ch not in pal)
                    rev[c] = ch; pal[ch] = '%02x%02x%02x' % c
                r += rev[c]
            rows.append(r)
        return rows, pal


SKIN_ONLY = (SKIN, SKIN_S)


# ---------------------------------------------------------------- shared face & body
def eyes(c, mood):
    if mood == 'happy':                                  # ^ ^
        for ex in (13, 25):                              # thick arcs so they read next to the outline
            for (x, y) in ((ex - 1, 23), (ex, 22), (ex + 1, 21), (ex + 2, 22), (ex + 3, 23)):
                c.put(x, y, EYE_D); c.put(x, y + 1, EYE_D)
            c.put(ex + 1, 22, EYE_M)
        return
    if mood == 'blink':                                  # shut for a moment: a soft downward curve
        for ex in (13, 25):
            c.rect(ex, 23, ex + 2, 23, EYE_D); c.put(ex + 1, 24, EYE_D)
            c.put(ex - 1 if ex < 20 else ex + 3, 22, EYE_D)
        return
    if mood == 'hurt':                                   # >  <
        for (a, d) in ((12, 1), (28, -1)):              # > <, two pixels thick
            for (x, y) in ((a, 19), (a + d, 20), (a + 2 * d, 21), (a + 3 * d, 22), (a + 2 * d, 23), (a + d, 24), (a, 25)):
                c.put(x, y, EYE_D); c.put(x + d, y, EYE_D)
        return
    for ex in (13, 25):                                  # big dark eyes, two highlights, lash
        c.rect(ex, 19, ex + 2, 25, EYE_D)
        c.rect(ex, 23, ex + 2, 25, EYE_M)
        c.put(ex + 1, 25, EYE_D)
        c.put(ex, 20, WHITE); c.put(ex + 1, 20, WHITE); c.put(ex, 21, WHITE)
        c.put(ex + 2, 24, WHITE)
        c.rect(ex, 18, ex + 2, 18, EYE_D); c.put(ex - 1 if ex < 20 else ex + 3, 19, EYE_D)


def mouth(c, mood):
    if mood == 'happy':
        c.rect(18, 27, 21, 27, EYE_D); c.rect(19, 28, 20, 28, RED)
    elif mood == 'hurt':
        c.put(18, 28, EYE_D); c.put(19, 27, EYE_D); c.put(20, 28, EYE_D); c.put(21, 27, EYE_D)
    else:
        c.put(19, 27, EYE_D); c.put(20, 27, EYE_D); c.put(20, 28, CHEEK)


def sweat(c):
    c.ell(34, 17, 1.5, 2.2, hexc('8ac8f0')); c.put(34, 16, WHITE)


def build(key, pose='idle', mood='open', bare=False, step=None):
    """bare: no job headwear (a cosmetic hat from tools/hats48.py is worn instead).
    step: walk frame 0-3 (feet apart / passing / apart the other way / passing, body up 1px when passing)."""
    hero = HEROES[key]
    c = Canvas()
    c.line(9, 41, 4, 38, TAIL, 2); c.line(4, 38, 3, 33, TAIL, 2)              # tail
    if 'back' in hero: hero['back'](c)                                         # long hair / braids behind
    for cx in (8.5, 31.5):                                                     # ears wider than the head
        c.ell(cx, 10, 8, 8, EAR_S)
        c.ell(cx - .8, 9.2, 7.2, 7.2, EAR)
        c.ell(cx + (1.2 if cx < 20 else -1.2), 10.6, 4.4, 4.4, EAR_IN)
    coat, coat_s = hero['coat']
    c.poly([(13, 30), (27, 30), (30, 44), (10, 44)], coat_s)
    c.poly([(13, 30), (25, 30), (27, 44), (10, 44)], coat)
    fl, fr = {None: (0, 0), 0: (-2, 2), 1: (0, 0), 2: (2, -2), 3: (0, 0)}[step]
    c.rect(12 + fl, 44, 18 + fl, 46, hero['boots']); c.rect(22 + fr, 44, 28 + fr, 46, hero['boots'])
    hero['clothes'](c)
    c.ell(20, 20.5, 12.6, 11.2, SKIN_S)                                        # head
    c.ell(19.4, 19.8, 12.0, 10.6, SKIN)
    hero['hair'](c)
    eyes(c, mood)
    c.rect(9, 26, 11, 26, CHEEK); c.rect(28, 26, 30, 26, CHEEK)
    mouth(c, mood)
    if not bare: hero['hat'](c)
    if 'front' in hero: hero['front'](c)
    hero['weapon'](c, pose)
    if mood == 'hurt': sweat(c)
    if step in (1, 3): shift_upper(c, -1, 43)                  # passing frame: body rises a pixel
    if pose == 'breathe': shift_upper(c, 1, 43)                # breathing out: body settles a pixel
    c.outline()
    return c


def shift_upper(c, dy, keep_from):
    """Move everything above row keep_from up (dy<0) or down (dy>0) by |dy|, leaving the feet where they are."""
    old = [r[:] for r in c.g]
    for y in range(keep_from):
        for x in range(W): c.g[y][x] = None
    for y in range(keep_from):
        ny = y + dy
        if 0 <= ny < keep_from + (1 if dy > 0 else 0):
            for x in range(W):
                if old[y][x] is not None: c.g[ny][x] = old[y][x]


# ---------------------------------------------------------------- digger (Doto): yellow hard hat + lamp, grey braids, brown overalls
D_HAIR, D_HAIR_S = hexc('9a96a0'), hexc('6e6a76')
D_YEL, D_YEL_S = hexc('f2c040'), hexc('c8962a')


def d_back(c):
    for bx in (6, 32):                                   # braids past the shoulders
        for i, y in enumerate(range(24, 36, 3)):
            c.ell(bx + 1.5, y + 1.5, 2.0, 1.8, D_HAIR_S if i % 2 else D_HAIR)
        c.rect(bx + 1, 36, bx + 2, 37, D_YEL)


def d_hair(c):
    c.ell(20, 14.5, 12.8, 7.0, D_HAIR_S, only=SKIN_ONLY)
    c.ell(19.5, 14, 12.2, 6.4, D_HAIR, only=SKIN_ONLY)
    c.poly([(11, 15), (19, 15), (14, 18)], D_HAIR, only=SKIN_ONLY)
    c.poly([(21, 15), (29, 15), (26, 17.5)], D_HAIR, only=SKIN_ONLY)


def d_hat(c):
    c.ell(20, 11.5, 12, 6.8, D_YEL_S, clip=lambda x, y: y <= 12)
    c.ell(19.5, 11, 11.4, 6.2, D_YEL, clip=lambda x, y: y <= 12)
    c.rect(6, 12, 33, 13, D_YEL_S)
    c.ell(20, 8, 2.6, 2.4, OUT); c.ell(20, 8, 1.8, 1.6, hexc('fff2b0')); c.put(19, 7, WHITE)


def d_clothes(c):
    shirt, brown, brown_s = hexc('ece6dc'), hexc('7a5a44'), hexc('5a4030')
    c.rect(13, 30, 26, 34, shirt)
    c.poly([(14, 33), (26, 33), (28, 44), (11, 44)], brown_s)
    c.poly([(14, 33), (24, 33), (26, 44), (11, 44)], brown)
    c.rect(15, 30, 16, 33, brown); c.rect(23, 30, 24, 33, brown)
    c.rect(17, 36, 22, 39, brown_s); c.put(18, 37, D_YEL)


def d_weapon(c, pose):
    metal, metal_s, wood = hexc('b8bcc8'), hexc('80849a'), hexc('8a5a34')
    if pose in ('windup', 'cheer'):                      # pick raised overhead, about to come down
        c.line(30, 38, 34, 14, wood, 2)
        c.poly([(27, 13), (33, 10), (39, 14), (38, 16), (33, 13), (28, 16)], metal_s)
        c.poly([(27, 12), (33, 9), (38, 13), (37, 14), (33, 12), (28, 15)], metal)
        c.ell(30.5, 33.5, 2.4, 2.2, SKIN)
        return
    if pose == 'atk':                                    # swung down in front, sparks
        c.line(28, 35, 36, 39, wood, 2)
        c.poly([(33, 32), (38, 36), (37, 46), (35, 45), (36, 38), (32, 35)], metal_s)
        c.poly([(33, 31), (38, 35), (38, 44), (36, 43), (36, 37), (32, 34)], metal)
        c.ell(28.5, 35.5, 2.4, 2.2, SKIN)
        for (x, y) in ((39, 46), (38, 40), (39, 43)): c.put(x, y, hexc('fff2b0'))
        return
    c.line(29, 44, 35, 24, wood, 2)
    c.poly([(28, 23), (34, 20), (40, 24), (39, 26), (34, 23), (29, 26)], metal_s)
    c.poly([(28, 22), (34, 19), (39, 23), (38, 24), (34, 22), (29, 25)], metal)
    c.ell(31.5, 36.5, 2.4, 2.2, SKIN)


# ---------------------------------------------------------------- slinger (Cherry): ranger cap + red feather, short auburn bob, moss cloak
S_HAIR, S_HAIR_S = hexc('8a4a38'), hexc('643226')
S_CAP, S_CAP_S = hexc('6a7a5a'), hexc('4c5a40')


def s_hair(c):
    c.ell(20, 15, 12.8, 7.2, S_HAIR_S, only=SKIN_ONLY)
    c.ell(19.5, 14.5, 12.2, 6.6, S_HAIR, only=SKIN_ONLY)
    for (x0, x1, tip) in ((9, 13, 18.5), (13, 18, 17.5), (18, 22, 18.5), (22, 27, 17.5), (27, 31, 18.5)):
        c.poly([(x0, 15), (x1, 15), ((x0 + x1) / 2 + .5, tip)], S_HAIR, only=SKIN_ONLY)
    c.rect(8, 18, 9, 28, S_HAIR_S, only=SKIN_ONLY); c.rect(30, 18, 31, 28, S_HAIR_S, only=SKIN_ONLY)   # bob sides


def s_hat(c):
    c.ell(20, 11.6, 11.6, 5.8, S_CAP_S, clip=lambda x, y: y <= 13)
    c.ell(19.4, 11, 11, 5.2, S_CAP, clip=lambda x, y: y <= 12)
    c.poly([(26, 12), (37, 13), (36, 15), (26, 14)], S_CAP_S)            # peak pointing forward
    c.line(12, 9, 7, 2, RED, 2); c.line(10, 8, 6, 4, hexc('f07a84'))       # red feather
    c.rect(9, 12, 30, 13, hexc('8a5a34'))                                 # band


def s_clothes(c):
    cloak, cloak_s = hexc('5a6450'), hexc('424a3a')
    c.poly([(11, 30), (29, 30), (31, 40), (9, 40)], cloak_s)
    c.poly([(11, 30), (27, 30), (29, 39), (9, 39)], cloak)
    c.rect(18, 30, 21, 31, RED)                                           # red clasp (the accent)
    c.rect(12, 41, 28, 42, hexc('6e5040'))
    c.rect(23, 39, 27, 43, hexc('8a5a34')); c.put(25, 40, hexc('c8a850'))  # stone pouch


def s_weapon(c, pose):
    wood, band = hexc('8a5a34'), hexc('c8a070')
    if pose == 'windup':                                 # band pulled back to the cheek, stone in the pouch
        c.line(32, 40, 34, 31, wood, 2); c.line(34, 31, 32, 26, wood, 2); c.line(34, 31, 38, 27, wood, 2)
        c.line(32, 26, 27, 31, band); c.line(38, 27, 27, 31, band)
        c.ell(27.5, 31.5, 1.6, 1.6, hexc('9a96a0'))
        c.ell(32.5, 37.5, 2.4, 2.2, SKIN)
        return
    if pose == 'cheer':                                  # slingshot held high
        c.line(31, 34, 33, 24, wood, 2); c.line(33, 24, 31, 19, wood, 2); c.line(33, 24, 37, 20, wood, 2)
        c.line(31, 19, 34, 22, band); c.line(37, 20, 34, 22, band)
        c.ell(31.5, 31.5, 2.4, 2.2, SKIN)
        return
    if pose == 'atk':                                    # slingshot raised, stone flying
        c.line(30, 33, 34, 26, wood, 2); c.line(34, 26, 33, 21, wood, 2); c.line(34, 26, 38, 23, wood, 2)
        c.line(33, 21, 29, 27, band); c.line(38, 23, 29, 27, band)
        c.ell(29.5, 33.5, 2.4, 2.2, SKIN)
        c.ell(38, 17, 1.6, 1.6, hexc('9a96a0')); c.put(36, 18, WHITE); c.put(35, 19, WHITE)
        return
    c.line(31, 43, 33, 34, wood, 2); c.line(33, 34, 31, 29, wood, 2); c.line(33, 34, 37, 30, wood, 2)
    c.line(31, 29, 34, 32, band); c.line(37, 30, 34, 32, band)
    c.ell(31.5, 38.5, 2.4, 2.2, SKIN)


# ---------------------------------------------------------------- herbalist (Momo): cream head-scarf, long silver hair, grey dress + white apron, leaf-green accent
H_HAIR, H_HAIR_S = hexc('d8d4e0'), hexc('aaa4b8')
H_SCARF, H_SCARF_S = hexc('ece2cc'), hexc('c8b89a')
H_GREEN, H_GREEN_S = hexc('6ab060'), hexc('468a44')


def h_back(c):
    c.poly([(8, 18), (12, 18), (12, 40), (7, 38)], H_HAIR_S)                  # long hair down the back
    c.poly([(28, 18), (32, 18), (33, 38), (28, 40)], H_HAIR_S)
    c.poly([(9, 18), (12, 18), (12, 38), (8, 36)], H_HAIR)


def h_hair(c):
    c.ell(20, 15, 12.8, 7.2, H_HAIR_S, only=SKIN_ONLY)
    c.ell(19.5, 14.5, 12.2, 6.6, H_HAIR, only=SKIN_ONLY)
    c.poly([(9, 15), (20, 15), (12, 19)], H_HAIR, only=SKIN_ONLY)           # side-swept fringe
    c.poly([(20, 15), (31, 15), (29, 18)], H_HAIR_S, only=SKIN_ONLY)
    c.rect(8, 17, 9, 29, H_HAIR, only=SKIN_ONLY); c.rect(30, 17, 31, 29, H_HAIR_S, only=SKIN_ONLY)


def h_hat(c):
    c.ell(20, 11.8, 12.2, 6.4, H_SCARF_S, clip=lambda x, y: y <= 13)
    c.ell(19.4, 11.2, 11.6, 5.8, H_SCARF, clip=lambda x, y: y <= 12)
    c.rect(8, 12, 31, 13, H_SCARF_S)
    c.ell(29, 9, 2.0, 1.6, H_GREEN); c.ell(31.5, 10.5, 1.8, 1.4, H_GREEN_S); c.put(30, 9, hexc('ffd860'))   # sprig + bud


def h_clothes(c):
    apron, apron_s = hexc('f4f0e8'), hexc('d8d0c4')
    c.poly([(14, 32), (26, 32), (27, 44), (13, 44)], apron_s)
    c.poly([(14, 32), (25, 32), (26, 44), (13, 44)], apron)
    c.rect(14, 30, 25, 31, apron)
    c.rect(17, 37, 22, 40, apron_s); c.put(19, 38, H_GREEN); c.put(20, 38, H_GREEN_S)   # pocket with a leaf


def h_weapon(c, pose):
    wood = hexc('8a6a44')
    if pose == 'windup':                                 # staff dipped forward, gathering
        c.line(29, 40, 37, 26, wood, 2)
        c.ell(37.5, 24.5, 2.6, 2.0, H_GREEN); c.ell(39, 23.5, 1.4, 1.1, H_GREEN_S)
        c.put(35, 21, hexc('c8f0b0')); c.put(39, 20, hexc('c8f0b0'))
        c.ell(30, 37, 2.4, 2.2, SKIN)
        return
    if pose == 'cheer':                                  # staff lifted, no spell
        c.line(29, 38, 33, 15, wood, 2)
        c.ell(33.5, 13, 2.6, 2.0, H_GREEN); c.ell(35, 12, 1.4, 1.1, H_GREEN_S)
        c.ell(29.5, 34.5, 2.4, 2.2, SKIN)
        return
    if pose == 'atk':                                    # staff raised, healing glow
        c.line(29, 38, 33, 15, wood, 2)
        c.ell(33.5, 13, 3, 2.4, H_GREEN); c.ell(35, 12, 1.6, 1.2, H_GREEN_S)
        for (x, y) in ((37, 9), (30, 9), (38, 15), (34, 8)): c.put(x, y, hexc('c8f0b0'))
        c.ell(29.5, 34.5, 2.4, 2.2, SKIN)
        return
    c.line(32, 46, 33, 19, wood, 2)
    c.ell(33.5, 17.5, 2.6, 2.0, H_GREEN); c.ell(35, 16.5, 1.4, 1.1, H_GREEN_S)
    c.ell(32, 37, 2.4, 2.2, SKIN)


# ---------------------------------------------------------------- embermage (Lulu): dark witch hat with ember band, black hime-cut, charcoal robe, orange accent
M_HAIR, M_HAIR_S = hexc('3a3440'), hexc('262230')
M_HAT, M_HAT_S = hexc('4a4458'), hexc('343044')
M_ORANGE, M_ORANGE_S = hexc('f08a3a'), hexc('c0602a')


def m_hair(c):
    c.ell(20, 15, 12.8, 7.2, M_HAIR_S, only=SKIN_ONLY)
    c.ell(19.5, 14.5, 12.2, 6.6, M_HAIR, only=SKIN_ONLY)
    c.rect(10, 15, 29, 16, M_HAIR, only=SKIN_ONLY)                         # straight-cut fringe
    c.rect(8, 16, 10, 29, M_HAIR, only=SKIN_ONLY); c.rect(29, 16, 31, 29, M_HAIR_S, only=SKIN_ONLY)   # side locks


def m_hat(c):
    c.poly([(11, 11), (29, 11), (24, 1), (20, -2), (16, 2)], M_HAT_S)      # tall cone, tip bent back
    c.poly([(12, 11), (27, 11), (22, 2), (19, -1), (16, 3)], M_HAT)
    c.rect(5, 12, 34, 13, M_HAT_S); c.rect(7, 11, 32, 11, M_HAT)           # wide brim
    c.rect(12, 9, 27, 10, M_ORANGE); c.put(23, 9, hexc('ffd860'))          # ember band


def m_clothes(c):
    robe, robe_s = hexc('46424c'), hexc('34303a')
    c.poly([(12, 30), (28, 30), (31, 45), (9, 45)], robe_s)
    c.poly([(12, 30), (26, 30), (28, 45), (9, 45)], robe)
    c.rect(18, 30, 21, 32, M_ORANGE); c.put(19, 33, M_ORANGE_S)            # orange collar knot


def m_weapon(c, pose):
    wood = hexc('5a4038')
    if pose == 'windup':                                 # staff drawn in, the ember flaring up
        c.line(31, 46, 32, 23, wood, 2)
        c.ell(32.5, 19.5, 3.0, 3.4, M_ORANGE); c.ell(32.5, 20.2, 1.6, 1.9, hexc('ffd860'))
        c.put(30, 14, M_ORANGE); c.put(35, 15, M_ORANGE_S); c.put(33, 13, hexc('ffd860'))
        c.ell(31, 36, 2.4, 2.2, SKIN)
        return
    if pose == 'cheer':                                  # staff lifted high
        c.line(30, 38, 34, 14, wood, 2)
        c.ell(34.5, 12, 2.2, 2.6, M_ORANGE); c.ell(34.5, 12.6, 1.1, 1.3, hexc('ffd860'))
        c.ell(30, 34.5, 2.4, 2.2, SKIN)
        return
    if pose == 'atk':                                    # staff thrust forward, fireball
        c.line(27, 36, 35, 28, wood, 2)
        c.ell(37, 24, 2.8, 2.8, M_ORANGE); c.ell(37.5, 23.5, 1.4, 1.4, hexc('ffd860'))
        c.put(34, 21, M_ORANGE_S); c.put(39, 20, M_ORANGE)
        c.ell(27.5, 35.5, 2.4, 2.2, SKIN)
        return
    c.line(32, 46, 33, 20, wood, 2)
    c.ell(33.5, 18, 2.2, 2.6, M_ORANGE); c.ell(33.5, 18.6, 1.1, 1.3, hexc('ffd860'))   # ember on the tip
    c.ell(32, 37, 2.4, 2.2, SKIN)


HEROES = {
    'digger':    {'coat': (hexc('7a5a44'), hexc('5a4030')), 'boots': hexc('4a3a34'), 'back': d_back, 'hair': d_hair, 'hat': d_hat, 'clothes': d_clothes, 'weapon': d_weapon},
    'slinger':   {'coat': (hexc('6a6470'), hexc('4c4854')), 'boots': hexc('4a3a34'), 'hair': s_hair, 'hat': s_hat, 'clothes': s_clothes, 'weapon': s_weapon},
    'herbalist': {'coat': (hexc('6a6470'), hexc('4c4854')), 'boots': hexc('5a4a40'), 'back': h_back, 'hair': h_hair, 'hat': h_hat, 'clothes': h_clothes, 'weapon': h_weapon},
    'embermage': {'coat': (hexc('46424c'), hexc('34303a')), 'boots': hexc('2e2a30'), 'hair': m_hair, 'hat': m_hat, 'clothes': m_clothes, 'weapon': m_weapon},
}

if __name__ == '__main__':
    keys = list(HEROES)
    variants = [('idle', 'open'), ('idle', 'blink'), ('windup', 'open'), ('atk', 'open'), ('cheer', 'happy'), ('idle', 'hurt')]
    sheet = Image.new('RGBA', (len(variants) * 4 * 44 + 10, 2 * 110), (0, 0, 0, 255))
    big_w = len(variants) * 205 + 20
    for b, bg in enumerate([(236, 238, 242), (40, 44, 54)]):
        sheet.paste(bg + (255,), (0, b * 110, sheet.size[0], (b + 1) * 110))
    big = Image.new('RGBA', (big_w, 4 * 250), (236, 238, 242, 255))
    for i, k in enumerate(keys):
        for j, (pose, mood) in enumerate(variants):
            cv = build(k, pose, mood)
            for b in range(2):
                sheet.alpha_composite(cv.image(1), (10 + (j * 4 + i) * 44, b * 110 + 8))
            big.alpha_composite(cv.image(4), (10 + j * 205, 10 + i * 245))
    sheet.save('/tmp/heroes48_1x.png'); big.save('/tmp/heroes48_4x.png')
    line = Image.new('RGBA', (4 * 100 + 20, 130), (236, 238, 242, 255))
    for i, k in enumerate(keys): line.alpha_composite(build(k).image(2), (10 + i * 100, 18))
    line.save('/tmp/heroes48_party_2x.png')
