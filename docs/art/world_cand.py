# World-style candidates (R2-R4): one meadow scene per direction, with the 48px heroes. Scratch, not in the repo.
import sys, random, math
sys.path.insert(0, '/home/claude/ratrpg/tools')
import heroes48 as H
from PIL import Image

OUT = (58, 36, 32)
def hx(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


class Layer:
    """RGBA pixel layer with simple shape helpers (1 px = 1 art pixel)."""
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        self.px = self.im.load()

    def put(self, x, y, c, a=255):
        if 0 <= x < self.w and 0 <= y < self.h: self.px[x, y] = c + (a,)

    def get(self, x, y):
        return self.px[x, y] if 0 <= x < self.w and 0 <= y < self.h else (0, 0, 0, 0)

    def ell(self, cx, cy, rx, ry, c, a=255, clip=None):
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - rx - 1), int(cx + rx + 2)):
                if ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2 <= 1 and (clip is None or clip(x, y)): self.put(x, y, c, a)

    def rect(self, x0, y0, x1, y1, c, a=255):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): self.put(x, y, c, a)

    def outline(self, col=OUT):
        pts = []
        for y in range(self.h):
            for x in range(self.w):
                if self.px[x, y][3] == 0 and any(self.get(x + dx, y + dy)[3] > 0 and self.get(x + dx, y + dy)[:3] != col for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    pts.append((x, y))
        for x, y in pts: self.put(x, y, col)

    def paste(self, other, x, y):
        self.im.alpha_composite(other.im if isinstance(other, Layer) else other, (x, y)); self.px = self.im.load()


W, Hh = 480, 110          # one 480-px slice of the strip, 1x
GROUND = 92                # feet line (y of the ground top) for direction A


def heroes_on(L, x0, feet):
    for i, k in enumerate(['herbalist', 'embermage', 'slinger', 'digger']):
        L.paste(H.build(k).image(1), x0 + i * 44, feet - 47)


def beetle(L, x, feet):
    b = Layer(20, 14)
    b.ell(10, 8, 8, 5.5, hx('3e6a3c')); b.ell(9, 7, 7, 4.5, hx('5a8a4c'))
    b.rect(9, 3, 9, 12, hx('2e4a2c'))
    for lx in (4, 9, 14): b.put(lx, 13, OUT); b.put(lx + 1, 13, OUT)
    b.put(2, 6, hx('fff2b0')); b.put(3, 5, OUT)
    b.outline(); L.paste(b, x, feet - 14)


# ------------------------------------------------------------------ direction A: pastel strip
def scene_A():
    L = Layer(W, Hh)
    rnd = random.Random(3)
    # far: peach cloud bank + pastel hills (soft, semi-transparent; no sky fill)
    for i in range(9):
        cx = i * 60 + rnd.randint(-10, 10)
        for j in range(3): L.ell(cx + j * 14 - 14, 58 - j % 2 * 6, 16, 12, hx('f6d6c8'), 150)
    far = Layer(W, Hh)
    for i in range(6):
        cx = i * 95 + 30
        far.ell(cx, 82, 70, 26, hx('bfe0b8'))
    L.paste(far.im.copy().point(lambda v: v), 0, 0) if False else None
    tmp = far.im.copy(); tmp.putalpha(tmp.getchannel('A').point(lambda a: 170 if a else 0)); L.im.alpha_composite(tmp); L.px = L.im.load()
    mid = Layer(W, Hh)
    for i in range(10):
        cx = i * 52 + rnd.randint(0, 20)
        mid.ell(cx, 90, 26, 12, hx('9fd08a'))
    tmp = mid.im.copy(); tmp.putalpha(tmp.getchannel('A').point(lambda a: 220 if a else 0)); L.im.alpha_composite(tmp); L.px = L.im.load()
    # ground: thin grass line with tufts and flowers, a little soil, fading
    g = Layer(W, Hh)
    for x in range(W):
        top = GROUND - (rnd.random() < .3) * rnd.randint(1, 3)
        for y in range(top, GROUND + 3): g.put(x, y, hx('7cc05a') if y < GROUND + 1 else hx('5aa048'))
        for y in range(GROUND + 3, Hh):
            if y < GROUND + 10 or rnd.random() > (y - GROUND - 10) / 8: g.put(x, y, hx('a07a52') if (x * 7 + y * 3) % 23 else hx('8a6440'))
    for x in range(5, W, 17): g.put(x, GROUND - 1, hx('f2a0b0')); g.put(x + 1, GROUND - 2, hx('ffd860'))
    # camp: round grass-dome burrows (3 stages)
    for (cx, r, stage) in ((28, 14, 0), (66, 18, 1), (112, 22, 2)):
        g.ell(cx, GROUND, r, r * .8, hx('8fd06a'), clip=lambda x, y: y < GROUND + 1)
        g.ell(cx - 2, GROUND - 2, r - 3, r * .8 - 3, hx('a8dc80'), clip=lambda x, y: y < GROUND - 2)
        dw = 4 + stage * 2
        g.ell(cx, GROUND, dw, dw + 2, hx('8a5a34'), clip=lambda x, y: y < GROUND + 1)
        g.ell(cx, GROUND, dw - 1.5, dw + .5, hx('6e4428'), clip=lambda x, y: y < GROUND + 1)
        g.put(cx + dw - 3, GROUND - dw + 1, hx('ffd860'))
        if stage >= 1: g.rect(cx + r - 8, GROUND - int(r * .8) - 6, cx + r - 6, GROUND - int(r * .8) + 2, hx('8a8a96')); g.ell(cx + r - 7, GROUND - int(r * .8) - 9, 2.5, 2, hx('e8e8f0'), 200)
        if stage >= 2:
            g.rect(cx - 2, GROUND - int(r * .8) - 12, cx - 2, GROUND - int(r * .8), hx('6e4428'))
            g.rect(cx - 1, GROUND - int(r * .8) - 12, cx + 5, GROUND - int(r * .8) - 8, hx('d9475a'))
        g.ell(cx - r + 4, GROUND - 3, 1.2, 1.2, hx('f2a0b0'))
    # signpost
    g.rect(146, GROUND - 22, 147, GROUND, hx('8a5a34')); g.rect(138, GROUND - 24, 160, GROUND - 16, hx('c89a6a')); g.rect(139, GROUND - 23, 159, GROUND - 23, hx('dab88a'))
    for x in range(141, 157, 3): g.put(x, GROUND - 20, hx('6e4428'))
    # puffy tree
    g.rect(392, GROUND - 26, 395, GROUND, hx('8a5a34'))
    for (dx, dy, r) in ((0, -34, 12), (-9, -28, 9), (9, -28, 9), (-4, -40, 8), (6, -40, 8)): g.ell(394 + dx, GROUND + dy, r, r * .85, hx('6ab060'))
    for (dx, dy, r) in ((-3, -38, 6), (5, -36, 5), (-8, -30, 5)): g.ell(394 + dx, GROUND + dy, r, r * .8, hx('8ed07a'))
    # zone flags
    for i, fx in enumerate(range(420, 476, 14)):
        g.rect(fx, GROUND - 20, fx, GROUND, hx('8a5a34'))
        for y in range(4): g.rect(fx + 1, GROUND - 20 + y, fx + 7 - y, GROUND - 20 + y, hx('f2c040') if i < 2 else hx('d8d0c4'))
    g.outline()
    L.im.alpha_composite(g.im); L.px = L.im.load()
    heroes_on(L, 190, GROUND); beetle(L, 362, GROUND)
    return L


# ------------------------------------------------------------------ direction B: earth cross-section diorama
GB = 74  # feet line for B (thicker soil below)


def scene_B():
    L = Layer(W, Hh)
    rnd = random.Random(5)
    far = Layer(W, Hh)                                         # blue-grey mountains
    pts = []
    for x in range(W):
        y = 40 + 10 * math.sin(x / 37) + 6 * math.sin(x / 13 + 1) + 4 * math.sin(x / 7)
        for yy in range(int(y), GB): far.put(x, yy, hx('9aa8c0'))
    tmp = far.im.copy(); tmp.putalpha(tmp.getchannel('A').point(lambda a: 120 if a else 0)); L.im.alpha_composite(tmp)
    mid = Layer(W, Hh)                                         # dark tree line
    for x in range(0, W, 7):
        h = rnd.randint(10, 20)
        for i in range(h):
            w = max(0, (i * 4) // h)
            mid.rect(x + 3 - w, GB - 4 - h + i, x + 3 + w, GB - 4 - h + i, hx('4e6e48'))
    mid.rect(0, GB - 6, W - 1, GB, hx('4e6e48'))
    tmp = mid.im.copy(); tmp.putalpha(tmp.getchannel('A').point(lambda a: 190 if a else 0)); L.im.alpha_composite(tmp); L.px = L.im.load()
    g = Layer(W, Hh)
    for x in range(W):                                         # grass cap + soil cross-section with strata
        top = GB - (rnd.random() < .35) * rnd.randint(1, 4)
        for y in range(top, GB + 3): g.put(x, y, hx('6aa84f') if y < GB + 1 else hx('4e8a3c'))
        for y in range(GB + 3, Hh):
            band = (y - GB) // 8
            col = [hx('8a6440'), hx('7a5636'), hx('6a4a2e'), hx('5a3e26')][min(band, 3)]
            g.put(x, y, col)
            if (y - GB) % 8 == 0 and (x // 3 + band) % 4: g.put(x, y, hx('5e4028'))
    for _ in range(40):                                        # pebbles
        x, y = rnd.randrange(W), rnd.randrange(GB + 5, Hh - 2)
        g.rect(x, y, x + 1, y, hx('b0a090')); g.put(x, y + 1, hx('8a7a6a'))
    for (x0, y0) in ((60, GB + 3), (300, GB + 3), (430, GB + 3)):  # roots
        x, y = x0, y0
        for i in range(14):
            g.put(x, y, hx('c8a070')); y += 1; x += rnd.choice((-1, 0, 1))
    # burrow room cut into the soil: arched room, lantern, a bed of straw, the lost pup sleeping
    rx, ry = 70, GB + 20
    g.ell(rx, ry, 26, 13, hx('3a2a20'), clip=lambda x, y: y <= ry + 8)
    g.ell(rx, ry, 24, 11, hx('5a4230'), clip=lambda x, y: y <= ry + 7)
    g.rect(rx - 22, ry + 5, rx + 22, ry + 7, hx('d8b860'))           # straw floor
    g.rect(rx + 14, ry - 8, rx + 14, ry - 4, hx('3a2a20')); g.ell(rx + 14, ry - 2, 2.2, 2.6, hx('ffd860')); g.put(rx + 14, ry - 3, hx('fff8d0'))
    g.ell(rx - 8, ry + 3, 5, 3, hx('f8dcc6')); g.ell(rx - 12, ry + 1, 2.4, 2.4, hx('c4bcc8')); g.put(rx - 6, ry + 2, OUT)
    g.rect(rx - 30, GB + 3, rx - 27, ry - 4, hx('5a4230'))           # tunnel up to the entrance
    # entrance arches with stone rims (3 stages)
    for (cx, stage) in ((40, 0), (100, 1), (150, 2)):
        r = 7 + stage * 2
        g.ell(cx, GB, r + 3, r + 2, hx('a8a0a0'), clip=lambda x, y: y <= GB)
        for a in range(0, 180, 30):
            ax, ay = cx + (r + 2) * math.cos(math.radians(a)), GB - (r + 1) * math.sin(math.radians(a))
            g.put(int(ax), int(ay), hx('7a7272'))
        g.ell(cx, GB, r, r, hx('2a1e18'), clip=lambda x, y: y <= GB)
        if stage >= 1: g.rect(cx - r + 1, GB - r + 2, cx + r - 1, GB, hx('8a5a34')); g.rect(cx - 1, GB - r + 2, cx - 1, GB, hx('6e4428')); g.put(cx + r - 3, GB - 4, hx('ffd860'))
        if stage >= 2:
            g.rect(cx + r + 4, GB - 16, cx + r + 4, GB, hx('3a2a20')); g.ell(cx + r + 4, GB - 17, 2, 2.4, hx('ffd860'))
    # signpost, pine, flags
    g.rect(176, GB - 22, 177, GB, hx('6e4428')); g.rect(166, GB - 24, 188, GB - 16, hx('a07a52')); g.rect(167, GB - 23, 187, GB - 23, hx('c09a6a'))
    for x in range(169, 185, 3): g.put(x, GB - 20, hx('4a3020'))
    for (tx, th) in ((392, 44), (410, 30)):
        g.rect(tx - 1, GB - 8, tx + 1, GB, hx('6e4428'))
        for i in range(th):
            w = (i * 9) // th + (1 if i % 6 > 3 else 0)
            g.rect(tx - w, GB - 6 - th + i, tx + w, GB - 6 - th + i, hx('3e6a3c') if i % 6 < 4 else hx('2e5230'))
    for i, fx in enumerate(range(430, 476, 14)):
        g.rect(fx, GB - 20, fx, GB, hx('6e4428'))
        for y in range(4): g.rect(fx + 1, GB - 20 + y, fx + 7 - y, GB - 20 + y, hx('d9475a') if i < 2 else hx('a8a0a0'))
    g.outline()
    L.im.alpha_composite(g.im); L.px = L.im.load()
    heroes_on(L, 200, GB); beetle(L, 362, GB)
    return L


def desk(scene, bg_kind, scale=2):
    w, h = scene.im.size
    if bg_kind == 'light':
        bg = Image.new('RGBA', (w * scale, h * scale + 40), (198, 222, 240, 255))
    else:
        bg = Image.new('RGBA', (w * scale, h * scale + 40), (30, 34, 46, 255))
    s = scene.im.resize((w * scale, h * scale), Image.NEAREST)
    bg.alpha_composite(s, (0, 0))
    bar = (230, 232, 238, 255) if bg_kind == 'light' else (24, 26, 32, 255)
    bg.paste(bar, (0, h * scale, w * scale, h * scale + 40))
    return bg


if __name__ == '__main__':
    for name, sc in (('A', scene_A()), ('B', scene_B())):
        top = desk(sc, 'light'); bot = desk(sc, 'dark')
        out = Image.new('RGBA', (top.width, top.height * 2))
        out.alpha_composite(top, (0, 0)); out.alpha_composite(bot, (0, top.height))
        out.save('/tmp/world_%s.png' % name)
    print('ok')
