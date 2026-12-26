"""World art for the diorama strip, style A "pastel strip" (chosen by the user 2026-12-17).

Drawn at the heroes' pixel density (twice the detail of the battle view's world units): the view uses a sprite
named "hd_<key>" in place of its own placeholder "<key>" and draws it at half the units per pixel.
Keys follow Game/WorldArt.cs: far_/mid_/edge_<biome> (sideways tiles, 320 px period), tree_<biome><0|1>,
bush_<biome>, gate_<biome>, house_<building>_<stage -1..2>, sign, flag_<0|1|2>[b].

build_all() -> list of (name, rows, palette)
"""
import math
import os
import random

SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'world_src')   # generated pictures pasted into canvases

OUT = (58, 36, 32)            # dark-brown outline shared with the heroes
PERIOD, FAR_H, MID_H, EDGE_H = 320, 80, 48, 24


def hx(h):
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.g = [[None] * w for _ in range(h)]

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h: self.g[y][x] = c

    def get(self, x, y):
        return self.g[y][x] if 0 <= x < self.w and 0 <= y < self.h else None

    def ell(self, cx, cy, rx, ry, c, clip=None, wrap=False):
        for y in range(max(0, int(cy - ry - 1)), min(self.h, int(cy + ry + 2))):
            for x in range(int(cx - rx - 1), int(cx + rx + 2)):
                if ((x + .5 - cx) / rx) ** 2 + ((y + .5 - cy) / ry) ** 2 <= 1 and (clip is None or clip(x, y)):
                    self.put(x % self.w if wrap else x, y, c)

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): self.put(x, y, c)

    def tri(self, cx, base, half, height, c, wrap=False):   # a peak pointing up, base row at y=base
        for j in range(height):
            hw = int(round(half * (1 - j / height)))
            for x in range(cx - hw, cx + hw + 1): self.put(x % self.w if wrap else x, base - j, c)

    def outline(self, wrap=False):
        g2 = [r[:] for r in self.g]
        for y in range(self.h):
            for x in range(self.w):
                if self.g[y][x] is not None: continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if wrap: nx %= self.w
                    n = self.get(nx, ny)
                    if n is not None and n != OUT:
                        g2[y][x] = OUT
                        break
        self.g = g2

    def paste(self, name, ox, oy, remap=None):
        """A generated picture from tools/world_src: its near-black line becomes the shared outline colour."""
        from PIL import Image
        im = Image.open(os.path.join(SRC, name)).convert('RGBA'); px = im.load()
        for y in range(im.size[1]):
            for x in range(im.size[0]):
                r, g, b, a = px[x, y]
                if a < 128: continue
                col = (r, g, b)
                if remap and col in remap: col = remap[col]      # None erases (a leftover of the removed backdrop)
                elif max(col) < 40: col = OUT
                if col is not None: self.put(ox + x, oy + y, col)

    def rows(self):
        chars = 'kabcdefghijlmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
        pal, rev = {'.': None, 'k': '%02x%02x%02x' % OUT}, {OUT: 'k'}
        out = []
        for y in range(self.h):
            r = []
            for x in range(self.w):
                c = self.g[y][x]
                if c is None: r.append('.'); continue
                if c not in rev:
                    ch = next(ch for ch in chars if ch not in pal)
                    rev[c] = ch; pal[ch] = '%02x%02x%02x' % c
                r.append(rev[c])
            out.append(''.join(r))
        return out, pal


def picture(name, w, h, remap=None):
    """A generated picture (tools/world_src) on a w x h canvas, centred and resting on the bottom row, outlined."""
    from PIL import Image
    im = Image.open(os.path.join(SRC, name)).convert('RGBA'); px = im.load()
    drop = set(k for k, v in (remap or {}).items() if v is None)
    xs = [x for y in range(im.size[1]) for x in range(im.size[0]) if px[x, y][3] >= 128 and px[x, y][:3] not in drop]
    ys = [y for y in range(im.size[1]) for x in range(im.size[0]) if px[x, y][3] >= 128 and px[x, y][:3] not in drop]
    c = Canvas(w, h)
    c.paste(name, (w - 1 - max(xs) - min(xs)) // 2 if im.size[0] != w else 0, h - 1 - max(ys), remap)
    return c


def lit_windows(c, boxes, glow=(255, 224, 138)):
    """Window panes of a generated building -> the game's lit-window colour (art.py LIT_RULES makes them shine at
    night): the bright yellow pixels inside the given boxes (x0, y0, x1, y1)."""
    import colorsys
    n = 0
    for (x0, y0, x1, y1) in boxes:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                col = c.get(x, y)
                if col is None or col == OUT: continue
                h, l, s_ = colorsys.rgb_to_hls(*(v / 255 for v in col))
                if 0.08 <= h <= 0.19 and l >= 0.55 and s_ >= 0.5: c.put(x, y, glow); n += 1
    return n


def wave(x, cycles, phase):
    return math.sin(2 * math.pi * cycles * x / PERIOD + phase)


# ---------------------------------------------------------------- palettes (pastel; far/mid are drawn in colour and shown at ~50% by the view)
BIOMES = {
    'meadow':    {'cloud': 'f6d6c8', 'far': 'bfe0b8', 'far2': 'a8d4a4', 'mid': '9fd08a', 'mid2': '86c072',
                  'grass': '8fd06a', 'grass2': '6aa84f', 'soil': 'a07a52', 'leaf': '6ab060', 'leaf2': '8ed07a', 'wood': '8a5a34', 'accent': 'f2a0b0'},
    'mushroom':  {'cloud': 'f0d0e0', 'far': 'd4c4ec', 'far2': 'bca8e0', 'mid': '8ab070', 'mid2': '76a060',
                  'grass': '8ab878', 'grass2': '668c50', 'soil': '6a5060', 'leaf': '5a8a48', 'leaf2': '7cab60', 'wood': 'e8d8b8', 'accent': 'd9475a'},
    'sewer':     {'cloud': 'c8d8d4', 'far': 'b4ccc8', 'far2': '9cb8b4', 'mid': '7a9a90', 'mid2': '688a80',
                  'grass': '8a9a94', 'grass2': '6a7a74', 'soil': '4a5a54', 'leaf': '5a7a60', 'leaf2': '7a9a7a', 'wood': '6aa0a0', 'accent': '5a8a8a'},
    'catcastle': {'cloud': 'f0dce8', 'far': 'd8c8ec', 'far2': 'c4b0e0', 'mid': 'a0b880', 'mid2': '8aa86c',
                  'grass': 'b0a090', 'grass2': '8a7a6a', 'soil': '6e6054', 'leaf': '6a9a50', 'leaf2': '86b468', 'wood': '6e4e32', 'accent': 'd9475a'},
    'owltower':  {'cloud': 'd0d4f0', 'far': 'b8bce8', 'far2': 'a0a4d8', 'mid': '6a8a90', 'mid2': '587a80',
                  'grass': '5a5a80', 'grass2': '3a3a58', 'soil': '2c2c44', 'leaf': '3e6a68', 'leaf2': '548a84', 'wood': '4a3428', 'accent': 'f2c040'},
}


def P(biome, k): return hx(BIOMES[biome][k])


# ---------------------------------------------------------------- far: a puffy cloud band + the biome's far shapes (tile wraps sideways)
def far(biome):
    c = Canvas(PERIOD, FAR_H)
    cloud, f1, f2 = P(biome, 'cloud'), P(biome, 'far'), P(biome, 'far2')
    rnd = random.Random('far' + biome)
    # clouds in the lower half. 12-26: they were ten equal clouds touching into one belt with an even scalloped top,
    # which over a desktop read as a band laid across the strip; now separate clouds of different sizes and heights
    # with sky between them. The sewer is underground: no sky (its old wall hid the belt; the ruin would not).
    x = rnd.randint(0, 14)
    while biome != 'sewer' and x < PERIOD - 8:
        n, r = rnd.choice((2, 3, 3, 4)), rnd.choice((8, 10, 11, 13))
        base = 52 + rnd.randint(-7, 5)
        for j in range(n): c.ell(x + j * (r - 2), base - (j % 2) * (r // 2), r, r * .72, cloud, wrap=True)
        x += n * (r - 2) + r + rnd.randint(10, 38)
    if biome == 'meadow':
        for x in range(PERIOD):
            top = int(58 - 8 * wave(x, 2, .3) - 5 * wave(x, 5, 1.7))
            back = int(52 - 9 * wave(x, 3, 2.1) - 3 * wave(x, 7, .4))     # a paler ridge behind
            for y in range(back, FAR_H): c.put(x, y, f2)
            for y in range(top, FAR_H): c.put(x, y, f1)
    elif biome == 'mushroom':
        for (x0, h, r) in ((30, 46, 18), (110, 34, 14), (190, 52, 22), (270, 40, 16)):
            c.rect(x0 - 3, FAR_H - h, x0 + 3, FAR_H - 1, f2)
            c.ell(x0, FAR_H - h, r, r * .55, f1, clip=lambda x, y, base=FAR_H - h: y <= base + 1, wrap=True)
        for x in range(PERIOD):
            for y in range(int(70 - 4 * wave(x, 3, 0)), FAR_H): c.put(x, y, f1)
    elif biome == 'sewer':
        # 12-26: the far wall was one slab with a ruler-straight top; over a desktop (transparent mode, user's
        # screenshot) it stood there like a pane of glass. Now the ruin of an aqueduct: runs of arches of different
        # heights whose tops have crumbled, fallen spans where the desktop shows through, stand pipes and a chimney.
        rnd = random.Random('far-sewer-ruin')
        def run(x0, x1, top, arches, fall_l=0, fall_r=0, upper=()):
            """A stretch of wall from x0 to x1 (top row `top`) on arches [(centre x, half width, height)]. fall_l / fall_r:
            how many cells of its end have fallen away in steps. upper: [(xa, xb, rise)] stretches where a course or two
            of the storey above still stands, so no run keeps one height for long."""
            tops = {}
            for x in range(x0, x1 + 1):
                t = top
                for (xa, xb, rise) in upper:
                    if xa <= x <= xb: t = top - min(rise, 3 * (1 + min(x - xa, xb - x) // 2))           # stepped shoulders
                if fall_l and x - x0 < fall_l: t = top + int((fall_l - (x - x0)) * 1.35 // 3 * 3)       # brick-high steps
                if fall_r and x1 - x < fall_r: t = max(t, top + int((fall_r - (x1 - x)) * 1.35 // 3 * 3))
                tops[x] = t
            x = x0 + rnd.randint(3, 9)
            while x < x1 - 4:                                                              # bricks missing along the top
                w, d = rnd.choice((3, 4, 4, 6)), rnd.choice((2, 2, 3, 5))
                for xx in range(x, min(x1, x + w)): tops[xx] += d
                x += w + rnd.randint(5, 14)
            for x, t in tops.items():
                for y in range(min(t, FAR_H - 1), FAR_H): c.put(x % PERIOD, y, f1)
            for (cx, rx, ry) in arches:                                                    # the openings, a darker rim inside each
                for y in range(FAR_H - ry - 3, FAR_H):
                    for x in range(cx - rx - 3, cx + rx + 4):
                        d = ((x + .5 - cx) / rx) ** 2 + ((y + .5 - (FAR_H - 1)) / ry) ** 2
                        if d <= 1: c.put(x % PERIOD, y, None)
                        elif d <= 1.16 and c.get(x % PERIOD, y) is not None: c.put(x % PERIOD, y, f2)
        def pipe(x, top, cap=3, w=5):
            c.rect(x, top, x + w - 1, FAR_H - 1, f2); c.rect(x - cap, top - 3, x + w - 1 + cap, top, f2)
        run(10, 96, 37, [(34, 17, 30), (74, 15, 26)], fall_l=5, fall_r=16, upper=[(44, 62, 6)])               # two arches, the right end fallen
        pipe(118, 15)                                                                      # a tall stand pipe ...
        c.rect(123, 44, 138, 46, f2); c.rect(136, 44, 138, 58, f2)                         # ... with an elbow down to the next run
        run(132, 214, 29, [(156, 16, 36), (193, 14, 30)], fall_l=9, fall_r=4, upper=[(168, 184, 9), (200, 209, 3)])            # the tall run
        c.rect(218, 62, 229, FAR_H - 1, f1); c.rect(222, 55, 226, 61, f1)                  # a pier left standing where a span fell
        pipe(240, 26, cap=2, w=4)
        run(250, 306, 44, [(276, 17, 27)], fall_l=3, fall_r=13, upper=[(254, 266, 6)])                          # a low run, its shoulder gone
        for (x, y) in ((101, 71), (104, 74), (99, 76), (232, 73), (236, 76), (311, 72), (314, 75), (4, 74)):   # rubble where spans fell
            c.rect(x, y, x + rnd.choice((2, 3)), FAR_H - 1, f1)
        for (cx, cy, r) in ((112, 9, 4), (117, 5, 3), (236, 20, 3)): c.ell(cx, cy, r, r * .8, cloud)       # steam off the pipes
    elif biome == 'catcastle':
        for x in range(PERIOD):                           # the curtain wall: three heights between the towers, real merlons
            top = 58 if 40 <= x < 150 else 52 if 150 <= x < 250 else 61      # (12-26: it was one line with 2px teeth, a ruled edge)
            for y in range(top, FAR_H): c.put(x, y, f1)
            if x % 8 < 4: c.rect(x, top - 3, x, top - 1, f1)
        for (x0, h) in ((40, 40), (150, 58), (250, 46)):
            c.rect(x0 - 8, FAR_H - h, x0 + 8, FAR_H - 1, f2)
            c.tri(x0, FAR_H - h - 1, 10, 14, f1)
            c.rect(x0, FAR_H - h - 22, x0, FAR_H - h - 14, f2); c.rect(x0 + 1, FAR_H - h - 22, x0 + 6, FAR_H - h - 19, P(biome, 'accent'))
            c.rect(x0 - 2, FAR_H - h + 10, x0 + 1, FAR_H - h + 15, cloud)
    else:  # owltower: one tall tower, a moon, pine ridge
        c.rect(150, 6, 170, FAR_H - 1, f2); c.tri(160, 6, 13, 12, f1); c.rect(157, 20, 162, 26, P(biome, 'accent'))
        c.ell(60, 14, 7, 7, hx('f0ecd0')); c.ell(63, 12, 6, 6, None)
        for x0 in range(0, PERIOD, 14):
            c.tri(x0 + 7, FAR_H - 1, 7, 22 + (x0 * 7) % 13, f1, wrap=True)
    return c


# ---------------------------------------------------------------- mid: soft rolling bumps / hedges just behind the ground
def mid(biome):
    c = Canvas(PERIOD, MID_H)
    m1, m2 = P(biome, 'mid'), P(biome, 'mid2')
    for x in range(PERIOD):
        top = int(MID_H - (16 + 6 * wave(x, 2, 0) + 4 * wave(x, 5, 1.3)))
        if biome == 'sewer':                              # heaps of fallen brick, in brick-high steps (12-26: it was a
            top = MID_H - (7 + int(4 * wave(x, 3, .9) + 3.5 * wave(x, 7, 2.3) + 4) // 2 * 2) - (x * 37 % 7) // 4   # railing, one height all along)
        for y in range(top, MID_H): c.put(x, y, m1 if y > top + 1 else m2)
    for (bx, r) in ((40, 12), (68, 8), (152, 14), (236, 10), (292, 8)):
        base = int(MID_H - (16 + 6 * wave(bx, 2, 0) + 4 * wave(bx, 5, 1.3)))
        if biome == 'owltower': c.tri(bx, base + 2, r, r * 2 + 6, m2, wrap=True)
        elif biome != 'sewer': c.ell(bx, base + 2, r, r * .8, m2, wrap=True); c.ell(bx - 2, base, r * .6, r * .45, m1, wrap=True)
    return c


# ---------------------------------------------------------------- edge: the bumpy grass line on top of the ground tiles (tufts, petals, outline)
def edge(biome):
    c = Canvas(PERIOD, EDGE_H)
    grass, grass2, soil = P(biome, 'grass'), P(biome, 'grass2'), P(biome, 'soil')
    rnd = random.Random('edge' + biome)
    for x in range(PERIOD):
        b = int(round(5 + 4 * wave(x, 3, .4) + 2.5 * wave(x, 7, 2.1)))
        b = max(1, min(EDGE_H - 8, b))
        tuft = 2 if (biome in ('meadow', 'mushroom') and rnd.random() < .18) else 0
        top = EDGE_H - 6 - b - tuft
        for y in range(top, EDGE_H):
            c.put(x, y, grass if y < top + 3 else grass2 if y < top + 6 else soil)
    for x in range(3, PERIOD, 23):                        # petals / pebbles on the grass
        col = P(biome, 'accent') if biome in ('meadow', 'mushroom', 'catcastle') else hx('c0c4c8')
        for y in range(EDGE_H):
            if c.get(x, y) is not None:
                c.put(x, y - 1, col); c.put(x + 1, y - 2, hx('ffd860') if biome == 'meadow' else col)
                break
    c.outline(wrap=True)
    return c


# ---------------------------------------------------------------- trees, bushes, gates
def tree(biome, v):
    if os.path.exists(os.path.join(SRC, 'tree_%s%d.png' % (biome, v))):
        # teahouse concept 2 (2026-12-26): generated trees in place of the shape-drawn ones — apple and cherry trees,
        # giant toadstools, a standpipe and a lamp post, potted topiaries (one clipped into a cat), starry firs
        return _outlined(picture('tree_%s%d.png' % (biome, v), 52, 68))
    c = Canvas(52, 68)
    L1, L2, wood = P(biome, 'leaf'), P(biome, 'leaf2'), P(biome, 'wood')
    if biome == 'meadow':
        c.rect(24, 40, 28, 67, wood); c.rect(27, 40, 28, 67, hx('6e4428'))
        blossom = v == 1
        a, b = (hx('f2b0c0'), hx('f8d0dc')) if blossom else (L1, L2)
        for (dx, dy, r) in ((0, -16, 14), (-11, -8, 11), (11, -8, 11), (-5, -24, 10), (7, -24, 10)): c.ell(26 + dx, 46 + dy, r, r * .85, a)
        for (dx, dy, r) in ((-4, -22, 7), (6, -18, 6), (-10, -10, 6)): c.ell(26 + dx, 46 + dy, r, r * .8, b)
    elif biome == 'mushroom':
        cap = P(biome, 'accent') if v == 0 else hx('9a6ad0')
        h = 30 + v * 8
        c.rect(22, 67 - h, 29, 67, hx('e8d8b8')); c.rect(27, 67 - h, 29, 67, hx('d0c0a0'))
        c.ell(26, 67 - h, 23, 13, cap, clip=lambda x, y, top=67 - h: y <= top + 2)
        for (sx, sy) in ((14, -4), (30, -8), (22, -1), (36, -2)): c.ell(26 + sx - 20, 67 - h + sy, 2.4, 1.8, hx('fff4e0'))
    elif biome == 'sewer':
        h = 36 + v * 12
        c.rect(18, 67 - h, 33, 67, hx('6aa0a0')); c.rect(30, 67 - h, 33, 67, hx('5a8a8a'))
        c.rect(14, 67 - h - 4, 37, 67 - h + 1, hx('7ab0b0'))
        c.ell(26, 67 - h // 2, 4, 4, hx('c8a050')); c.rect(25, 67 - h // 2 - 6, 26, 67 - h // 2 + 6, hx('c8a050'))
        if v: c.rect(18, 60, 33, 67, L1)
    elif biome == 'catcastle':
        c.rect(24, 50, 27, 67, wood); c.rect(14, 60, 37, 67, hx('b05a3a'))   # pot
        c.ell(26, 40, 13, 12, L1); c.ell(23, 37, 7, 6, L2)
        if v: c.ell(26, 20, 9, 9, L1); c.ell(24, 18, 5, 4, L2); c.rect(25, 28, 26, 30, wood)
    else:
        c.rect(24, 58, 27, 67, wood)
        h = 44 + v * 12
        for i in range(h):
            w = (i * 17) // h + (2 if i % 9 > 6 else 0)
            c.rect(26 - w, 60 - h + i, 26 + w, 60 - h + i, L1 if i % 9 < 6 else L2)
    c.outline()
    return c


def bush(biome):
    if os.path.exists(os.path.join(SRC, 'bush_%s.png' % biome)):
        return _outlined(picture('bush_%s.png' % biome, 36, 22))    # generated: flowering shrub, mossy clumps, rose hedge, starry shrub
    c = Canvas(36, 22)
    L1, L2 = P(biome, 'leaf'), P(biome, 'leaf2')
    c.ell(12, 14, 10, 8, L1); c.ell(23, 12, 12, 10, L1); c.ell(20, 9, 6, 4, L2); c.ell(10, 11, 4, 3, L2)
    if biome == 'meadow': c.ell(26, 9, 1.6, 1.6, P(biome, 'accent')); c.ell(14, 12, 1.4, 1.4, hx('ffd860'))
    if biome == 'mushroom': c.ell(28, 17, 3, 2, P(biome, 'accent')); c.rect(27, 18, 28, 21, hx('e8d8b8'))
    c.rect(0, 21, 35, 21, None)
    c.outline()
    return c


END_W, END_H, END_FEET = 40, 64, 24     # the feet line (BattleView.GroundY) is 24 rows above the picture's bottom row
END_SINK = {'mushroom': 5}


def end(biome):
    """What stands where the strip ends (12-26, transparent mode: the ground and the far band stopped at a ruled vertical
    line over the desktop). Generated pictures, 40x64, resting on the strip's bottom edge: a cairn with a flowering bush,
    a toadstool stump, a broken sewer pillar with a drain pipe, an ivy-grown turret stub, a heap of tower blocks with a
    starry fir. Their lower 26 rows stand in front of the cut of the ground slab, the rest in front of the far band's.
    One picture a biome: the view mirrors it for the other end. Where to put it: notes/content.md, record 5."""
    c = picture('end_%s.png' % biome, END_W, END_H)
    sink = END_SINK.get(biome, 0)                           # root tips go below the strip's bottom edge, like the ground does
    if sink:
        c.g = [[None] * END_W for _ in range(sink)] + c.g[:END_H - sink]
        for y in (END_H - 2, END_H - 1):                    # close the gaps between the roots where they are cut, so the
            xs = [x for x in range(END_W) if c.g[y][x] is not None]          # ground's own cut never shows through one
            for x in range(xs[0], xs[-1]):
                if c.g[y][x] is None: c.g[y][x] = c.g[y - 1][x] if c.g[y - 1][x] not in (None, OUT) else c.g[y][x - 1]
    return _outlined(c)


GATE_FIX = {'sewer': {(252, 209, 180): None}}                  # a pink rim the backdrop removal left around the lamp


GATE_LIGHTS = {   # lantern boxes of the generated gates (the castle gate has none)
    'meadow': ((28, 20, 35, 28),), 'mushroom': ((23, 34, 40, 42),), 'sewer': ((28, 13, 35, 19),),
    'owltower': ((40, 33, 47, 39), (45, 28, 49, 32), (20, 30, 24, 34)),
}


def gate(biome):
    """The way on to the next area: an arch you can see through (generated pictures, teahouse concept 2026-12-25):
    rose trellis, leaning mushrooms with lanterns, mossy brick drain, cat-castle gatehouse, owl-tower doorway."""
    c = picture('gate_%s.png' % biome, 64, 60, GATE_FIX.get(biome))
    lit_windows(c, GATE_LIGHTS.get(biome, ()))              # lanterns shine at dusk and night (art.py LIT_RULES)
    c.outline()
    return c


def _outlined(c):
    c.outline()
    return c


# ---------------------------------------------------------------- camp: grass-dome burrows that grow with the building's stage
BUILDINGS = ['Forge', 'TrainingHall', 'Granary', 'Treasury']   # order of Core BuildingType


HOUSE_WINDOWS = {   # (building, stage) -> window boxes of the generated teacup houses (stage 0 has none)
    (0, 1): ((17, 40, 25, 49), (35, 40, 44, 49)), (0, 2): ((18, 44, 26, 52), (44, 44, 52, 52)),
    (1, 2): ((20, 43, 27, 53), (41, 43, 49, 54)),
    (2, 1): ((19, 40, 27, 49), (34, 40, 42, 49)), (2, 2): ((22, 40, 29, 47), (39, 40, 46, 47)),
    (3, 1): ((18, 41, 24, 49), (37, 41, 43, 49)), (3, 2): ((20, 44, 29, 51), (38, 44, 47, 51)),
}


def house(b, stage):
    if stage < 0:                                          # empty lot: two stakes, a rope, a little "?" board
        c = Canvas(40, 22)
        for x in (8, 30): c.rect(x, 6, x + 2, 21, hx('8a6440'))
        for x in range(10, 30): c.put(x, 9 + (1 if 14 < x < 26 else 0), hx('e8dcc0'))
        c.rect(16, 12, 24, 18, hx('c89a6a')); c.rect(19, 13, 21, 14, OUT); c.rect(21, 15, 21, 15, OUT); c.rect(20, 17, 20, 17, OUT)
        c.outline()
        return c
    widths = (48, 60, 68)
    w, hgt = widths[stage], 40 + stage * 8
    if os.path.exists(os.path.join(SRC, 'house_%d_%d.png' % (b, stage))):
        # teahouse concept: each building is a teacup house (generated pictures, one per building and stage: forge
        # with a chimney, training hall with a pennant and target, granary full of wheat, treasury heaped with coins)
        c = picture('house_%d_%d.png' % (b, stage), w, hgt + 16)
        lit_windows(c, HOUSE_WINDOWS.get((b, stage), ()))
        c.outline()
        return c
    c = Canvas(w, hgt + 16)
    H = hgt + 15                                          # ground row
    # concept revision 2026-12-25 (notes/concept.md): the camp is the teahouse's yard, so each building is an upturned
    # teacup (porcelain, a painted band in the building's colour, a handle) where a grass-dome burrow used to be
    cup, cup_s, cup_l = hx('f9f1d6'), hx('eec6b7'), hx('fffaf0')
    band = hx(('e07c30', '4a78b8', 'c8a050', 'd9475a')[b])
    rx, ry = w / 2 - 4, hgt * .62
    top = int(H - ry)
    hy = H - ry * .5                                       # the handle, on the left
    c.ell(w / 2 - rx, hy, 5.5, 6.5, cup_s); c.ell(w / 2 - rx, hy, 3, 4, None)
    c.ell(w / 2, H + 1, rx, ry, cup_s, clip=lambda x, y: top + 2 <= y <= H)
    c.ell(w / 2 - 2, H + 1, rx - 2, ry - 1, cup, clip=lambda x, y: top + 2 <= y <= H)
    c.ell(w / 2 - 5, H - 4, rx - 9, ry - 8, cup_l, clip=lambda x, y: top + 5 <= y <= H - 14)
    c.rect(int(w / 2 - rx * .42), top, int(w / 2 + rx * .42), top + 2, cup_s)    # the foot ring, now the roof
    for x in range(w):                                     # painted band near the rim, with little dots
        for y in (H - 9, H - 8, H - 7):
            if c.get(x, y) in (cup, cup_s, cup_l): c.put(x, y, band if (y != H - 8 or x % 4) else cup)
    dw = 6 + stage * 2                                     # round wooden door
    c.ell(w / 2, H + 1, dw, dw + 3, hx('8a5a34'), clip=lambda x, y: y <= H)
    c.ell(w / 2, H + 1, dw - 2, dw + 1, hx('6e4428'), clip=lambda x, y: y <= H)
    c.put(int(w / 2) + dw - 4, H - dw + 2, hx('ffd860'))
    if stage >= 1:                                         # lit round windows
        for wx in (w / 2 - rx * .55, w / 2 + rx * .55):
            c.ell(wx, H - ry * .45, 3.2, 3.2, hx('6e4428')); c.ell(wx, H - ry * .45, 2.2, 2.2, hx('ffe08a'))
    kind = BUILDINGS[b]
    if kind == 'Forge':                                    # stone chimney, ember, smoke puffs
        cx = int(w / 2 + rx * .45)
        c.rect(cx - 3, top - 4 - stage * 2, cx + 3, top + 6, hx('8a8a96')); c.rect(cx - 3, top - 4 - stage * 2, cx + 3, top - 3 - stage * 2, hx('6a6a74'))
        c.put(cx, top - 5 - stage * 2, hx('ff9a40'))
        for i in range(1 + stage): c.ell(cx - 2 - i * 3, top - 9 - stage * 2 - i * 4, 2.6, 2.2, hx('e8e8f0'))
    elif kind == 'TrainingHall':                           # pennant + a round target leaning on the side
        cx = int(w / 2)
        c.rect(cx, top - 12 - stage * 2, cx, top + 2, hx('6e4428'))
        for y in range(5): c.rect(cx + 1, top - 12 - stage * 2 + y, cx + 8 - y, top - 12 - stage * 2 + y, hx('4a78b8'))
        tx = int(w / 2 - rx * .7)
        c.ell(tx, H - 6, 5, 5, hx('f4f0e8')); c.ell(tx, H - 6, 3.4, 3.4, hx('d9475a')); c.ell(tx, H - 6, 1.6, 1.6, hx('f4f0e8'))
    elif kind == 'Granary':                                # wheat on the roof, acorn sacks by the door
        for i in range(3 + stage):
            x = int(w / 2 - 6 + i * 4)
            c.rect(x, top - 6, x, top + 1, hx('c8a050')); c.ell(x, top - 7, 1.4, 2.4, hx('e8c860'))
        for i in range(1 + stage):
            sx = int(w / 2 + rx * .55) + i * 5
            c.ell(sx, H - 3, 3, 3.6, hx('d8c090')); c.rect(sx - 1, H - 7, sx + 1, H - 6, hx('8a6a44'))
    else:                                                  # Treasury: coin sign on a post, a little chest
        cx = int(w / 2)
        c.rect(cx, top - 10, cx, top + 2, hx('6e4428'))
        c.ell(cx, top - 13, 4.4, 4.4, hx('f2c040')); c.ell(cx, top - 13, 2.4, 2.4, hx('ffe08a')); c.put(cx, top - 13, hx('c8962a'))
        if stage >= 1:
            ch = int(w / 2 + rx * .6)
            c.rect(ch - 4, H - 6, ch + 4, H, hx('8a5a34')); c.rect(ch - 4, H - 6, ch + 4, H - 5, hx('6e4428')); c.put(ch, H - 3, hx('f2c040'))
    if stage >= 2:                                         # lamp post at the front
        lx = 2
        c.rect(lx, H - 14, lx, H, hx('3a2a20')); c.ell(lx + 1, H - 16, 2, 2.4, hx('ffe08a'))
    c.rect(0, H + 1, w - 1, hgt + 15, None)
    c.outline()
    return c


def sign():
    c = Canvas(34, 32)
    wood, plank, light = hx('7a5434'), hx('c89a6a'), hx('dab88a')
    c.rect(15, 14, 18, 31, wood)
    c.rect(2, 4, 30, 16, plank); c.rect(3, 5, 29, 5, light)
    c.tri(31, 10, 0, 0, plank)
    for y in range(4, 17): c.put(31 + min(y - 4, 16 - y) // 2, y, plank) if min(y - 4, 16 - y) >= 0 else None
    for x in range(6, 26, 4): c.rect(x, 10, x + 2, 10, hx('6e4428'))
    c.outline()
    return c


def flag(state, boss):
    c = Canvas(26, 44)
    c.rect(3, 4, 4, 43, hx('8a5a34')); c.ell(4, 3, 2.2, 2.2, hx('f2c040') if state else hx('c8c0b8'))
    cloth = {0: hx('e8e0d4'), 1: hx('f2c040'), 2: hx('e07a5a')}[state]
    shade = {0: hx('c8c0b4'), 1: hx('c8962a'), 2: hx('b05a3a')}[state]
    h = 14 if boss else 11
    for y in range(h):                                     # swallow-tailed pennant
        x1 = 5 + 18 - (abs(y - h // 2) * 6) // max(1, h // 2) if not boss else 5 + 18 - (4 if abs(y - h // 2) < 2 else 0)
        c.rect(5, 5 + y, x1, 5 + y, cloth if y < h - 2 else shade)
    if boss: c.ell(13, 5 + h // 2, 3, 3, hx('3a2430')); c.put(12, 4 + h // 2, hx('ffffff')); c.put(14, 4 + h // 2, hx('ffffff'))
    if state == 1:
        for (x, y) in ((22, 2), (24, 6), (20, 0)): c.put(x, y, hx('fff2b0'))
    c.outline()
    return c


# ---------------------------------------------------------------- ground tile under the grass line: soil cross-section, 32x48, wraps sideways
# (replaces the 16x24 "ground_<biome>"; the view stretches it to the same 48x72 units, surface on row 8)
SOIL = {
    'meadow':    ('a07a52', 'b08a60', '8a6440', 'c8b8a0', 'c8a070'),
    'mushroom':  ('6a5060', '7a6070', '584250', 'b0a0c0', 'd0b0d0'),
    'sewer':     ('4a5a54', '5a6a64', '3a4844', '8a9a94', '5a8a8a'),
    'catcastle': ('6e6054', '7e7064', '5a4e44', 'b0a090', 'c8a850'),
    'owltower':  ('2c2c44', '3a3a58', '22223a', '6a6a90', '8a8ab0'),
}
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def ground(biome):
    c = Canvas(32, 48)
    base, light, dark, pebble, root = (hx(v) for v in SOIL[biome])
    grass, grass2 = P(biome, 'grass'), P(biome, 'grass2')
    rnd = random.Random('ground' + biome)
    for x in range(32):
        for y in range(6, 48):
            c.put(x, y, grass if y < 9 else grass2 if y < 12 else base)
    for y in (18, 27, 36):                               # soft strata, wavy
        for x in range(32):
            yy = y + int(round(1.2 * math.sin(2 * math.pi * x / 32 + y)))
            c.put(x, yy, light); c.put(x, yy + 1, dark if (x + y) % 5 == 0 else light)
    if biome in ('sewer', 'catcastle', 'owltower'):      # masonry joints
        for row, y in enumerate(range(14, 40, 7)):
            for x in range(32): c.put(x, y, dark)
            for x in range((row % 2) * 8, 32, 16): c.rect(x, y, x, y + 6, dark)
    for _ in range(7):                                   # pebbles
        x, y = rnd.randrange(32), rnd.randrange(14, 38)
        c.rect(x, y, x + 1, y, pebble); c.put(x, y + 1, dark); c.put((x + 2) % 32, y, dark)
    if biome in ('meadow', 'mushroom'):                  # a root curling down
        x = rnd.randrange(4, 28)
        for y in range(12, 24):
            c.put(x, y, root); x += rnd.choice((0, 0, 1, -1))
    for i, y in enumerate(range(36, 48)):                # ordered dither fade to nothing
        keep = 1 - (i + 1) / 13
        for x in range(32):
            if BAYER[y % 4][x % 4] / 16 >= keep: c.put(x, y, None)
    return c


# ---------------------------------------------------------------- where the ground stops: the tile's own box, the slab broken off
def ground_end(biome):
    """ground_<biome>_end (12-26, B1's UI-09): the RIGHT end of the ground, drawn in the ground tile's box (32x48, the same
    48x72 units in the view; the left end is this mirrored). It takes the place of the last tile AND of the grass line
    above it: the slab comes in from the left with the tile's own rows (grass 6..11, strata, masonry courses), rises into a
    small mound about as high as the grass line's bumps, and breaks off - earth crumbles under an overhanging lip of
    turf, masonry ends course by course like a wall left toothed - with fallen bits on the strip's bottom edge (row 31)."""
    c = ground(biome)
    base, light, dark, pebble, root = (hx(v) for v in SOIL[biome])
    grass = P(biome, 'grass')
    rnd = random.Random('ground-end' + biome)
    masonry = biome in ('sewer', 'catcastle', 'owltower')
    edge = {12: 27, 13: 27}                                # the last column kept, row by row
    if masonry:                                            # courses 7 rows high (joints at 14, 21, 28, 35): long and short ends
        ends = (27, 20, 24, 17, 21)
        for y in range(14, 48): edge[y] = ends[(y - 14) // 7]
        lip = {6: 28, 7: 29, 8: 29, 9: 29, 10: 29, 11: 28}                    # a coping stone
    else:                                                  # earth: a ragged slope running back under the turf
        x = 26
        for y in range(12, 48):
            if y % 2 == 0: x += rnd.choice((-2, -1, -1, 0, 0, 1))
            x = max(17, min(27, x))
            edge[y] = x - (y - 12) // 5
        lip = {6: 26, 7: 29, 8: 30, 9: 30, 10: 29, 11: 27}                    # the turf hangs over
    for y in range(48):
        last = lip.get(y, edge.get(y, 31))
        for x in range(last + 1, 32): c.put(x, y, None)
    for x in range(0, 24):                                 # the mound: starts at the bumps' usual height, 4 rows over the tile's grass
        top = 2 if x == 0 else 1 if x < 9 else 1 + int(round((x - 8) * 5 / 14.0))
        if x in (11, 17): top += 1
        for y in range(top, 6): c.put(x, y, grass)
    if not masonry:
        for (x, n) in ((4, 2), (13, 1), (21, 1)):          # blades of grass on it
            top = next(y for y in range(48) if c.get(x, y) is not None)
            for k in range(1, n + 1): c.put(x, top - k, grass)
        for (x, y, n) in ((25, 12, 6), (20, 19, 4)):       # roots left hanging
            for k in range(n):
                if c.get(x, y + k) is None: c.put(x, y + k, root)
                x += (k % 2)
    else:
        for (y0, x0) in ((14, 27), (28, 24)):              # the stone at the end of a long course, lit on its broken face
            for y in range(y0 + 1, y0 + 7): c.put(x0, y, light)
    fallen = ((26, 28, 29), (30, 31, 30)) if masonry else ((26, 29, 30), (27, 28, 29), (31, 31, 31))
    for (x0, x1, y0) in fallen:                            # what fell: on the strip's bottom edge
        for y in range(y0, 32):
            for x in range(x0, x1 + 1): c.put(x, y, (pebble if masonry else light) if y == y0 else (dark if masonry else base))
    keep = [r[:] for r in c.g]
    c.outline()                                            # ink along the turf and the broken face ...
    for y in range(33, 48): c.g[y] = keep[y]               # ... but not into the fade under the strip's bottom edge
    return c


# ---------------------------------------------------------------- little things in the grass (hd versions of prop_deco_*)
def deco(name):
    k = hx('3a2a30')
    if name == 'flower':
        c = Canvas(12, 14); c.rect(5, 6, 6, 13, hx('5aa048')); c.ell(3.5, 10, 2.4, 1.4, hx('6ab060'))
        for (dx, dy) in ((0, -3), (-3, 0), (3, 0), (0, 3)): c.ell(6 + dx, 5 + dy, 2, 2, hx('f2a0b0'))
        c.ell(6, 5, 1.4, 1.4, hx('ffd860'))
    elif name == 'grass':
        c = Canvas(14, 12)
        for (x, h) in ((2, 6), (5, 10), (8, 8), (11, 6)): c.rect(x, 12 - h, x, 11, hx('6ab060')); c.put(x + 1, 13 - h, hx('8ed07a'))
    elif name == 'rock':
        c = Canvas(14, 10); c.ell(7, 7, 6, 4, hx('a8a0a0')); c.ell(6, 6, 3.6, 2.4, hx('c8c0c0')); c.put(10, 8, hx('8a8282'))
    elif name == 'clover':
        c = Canvas(12, 12); c.rect(6, 7, 6, 11, hx('4e8a3c'))
        for (dx, dy) in ((-2, -1), (2, -1), (0, -4)): c.ell(6 + dx, 6 + dy, 2.4, 2.2, hx('6ab060'))
        c.put(5, 4, hx('a8dc80'))
    elif name == 'mushroom':
        c = Canvas(12, 14); c.rect(5, 7, 7, 13, hx('f0e4cc')); c.ell(6, 7, 5.5, 3.6, hx('d9475a'), clip=lambda x, y: y <= 8)
        c.put(4, 5, hx('fff4e0')); c.put(8, 6, hx('fff4e0'))
    elif name == 'fern':
        c = Canvas(16, 14)
        for i in range(6):
            c.put(8, 13 - i * 2, hx('4e8a3c')); c.put(8, 12 - i * 2, hx('4e8a3c'))
            w = 5 - i * 4 // 6
            c.rect(8 - w, 12 - i * 2, 7, 12 - i * 2, hx('6ab060')); c.rect(9, 12 - i * 2, 8 + w, 12 - i * 2, hx('6ab060'))
    elif name == 'puddle':
        c = Canvas(18, 6); c.ell(9, 3, 8, 2.4, hx('6a9aa0')); c.rect(5, 2, 8, 2, hx('b8dce0')); c.put(12, 3, hx('b8dce0'))
    elif name == 'grate':
        c = Canvas(14, 10); c.rect(1, 1, 12, 8, hx('5a5a64'))
        for x in range(3, 12, 3): c.rect(x, 2, x, 7, k)
    elif name == 'brick':
        c = Canvas(14, 8); c.rect(1, 1, 12, 6, hx('b05a3a')); c.rect(1, 3, 12, 3, hx('8a4430')); c.rect(6, 1, 6, 2, hx('8a4430')); c.rect(3, 4, 3, 6, hx('8a4430'))
    elif name == 'yarn':
        c = Canvas(14, 12); c.ell(6, 6, 5, 5, hx('d9475a')); c.ell(5, 5, 2.6, 2.6, hx('f07a84'))
        for i in range(4): c.put(2 + i * 2, 3 + i, hx('a8303e'))
        c.rect(10, 10, 13, 10, hx('d9475a'))
    elif name == 'books':
        c = Canvas(16, 12); c.rect(1, 8, 14, 11, hx('4a78b8')); c.rect(3, 4, 13, 7, hx('d9475a')); c.rect(2, 1, 11, 3, hx('6ab060'))
        c.rect(2, 9, 13, 9, hx('f4f0e8')); c.rect(4, 5, 12, 5, hx('f4f0e8'))
    else:  # feather
        c = Canvas(12, 14)
        for i in range(10): c.put(2 + i // 1 - i // 2, 12 - i, hx('e8e8f0'))
        c.ell(6, 6, 2.6, 5, hx('e8e8f0')); c.rect(6, 2, 6, 12, hx('b8b8c8'))
    c.outline()
    return c


DECOS = ['flower', 'grass', 'rock', 'clover', 'mushroom', 'fern', 'puddle', 'grate', 'brick', 'yarn', 'books', 'feather']


# ---------------------------------------------------------------- the dock: notice board + teapot teahouse + hanging money sign (B's fixed layout x2)
# B1's request (12-25): 156x88, the money sign 8px higher, so the teapot's lid knob shows under it. Done 12-26: the
# picture is 88 rows (B1's Game/WorldArt.LiftSign, which lifted the 80-row one while drawing, is gone with it; the two
# differ by one pixel, the top-right corner of the knob's outline at (112, 27)). DOCK_LIFT=0 draws the old 80 rows:
#   DOCK_LIFT=0 python3 tools/world_hd.py dock /tmp/dock80.png     a look at it without touching PixelArt.cs
DOCK_LIFT = int(os.environ.get('DOCK_LIFT', '8'))
DOCK_W, DOCK_H = 156, 80 + DOCK_LIFT


def _area(x, y, w, h):
    """B's areas are in 78x40 placeholder pixels from the bottom-left -> hd rect (x0, top, x1, bottom) from the top-left."""
    return x * 2, DOCK_H - (y + h) * 2, x * 2 + w * 2 - 1, DOCK_H - y * 2 - 1


BOARD, DOOR, MONEY = _area(1, 13, 28, 21), _area(49, 0, 12, 14), _area(38, 27 + DOCK_LIFT // 2, 34, 9)
TEAPOT_AT = (62, 13 + DOCK_LIFT)                                     # top-left of the 96x72 teapot picture in the dock


def dock(open_door=False):
    c = Canvas(DOCK_W, DOCK_H)
    wood, wood_d, wood_l = hx('b08858'), hx('7a5434'), hx('c8a070')
    bx0, by0, bx1, by1 = BOARD
    for px in (bx0 + 6, bx1 - 7):                                    # posts
        c.rect(px, by1 - 4, px + 3, DOCK_H - 1, wood_d)
    for i in range(8):                                               # striped awning over the board
        y = by0 - 10 + i
        c.rect(bx0 - 2 + (7 - i) // 2, y, bx1 + 2 - (7 - i) // 2, y, wood_d if i == 7 else None)
        for x in range(bx0 - 2 + (7 - i) // 2, bx1 + 3 - (7 - i) // 2):
            if i < 7: c.put(x, y, hx('d9475a') if (x // 6) % 2 else hx('f4ead8'))
    c.rect(bx0 - 1, by0 - 1, bx1 + 1, by1 + 1, wood_d)               # frame
    c.rect(bx0, by0, bx1, by1, wood)                                 # plank area (tab icons sit here)
    for y in range(by0 + 6, by1, 14): c.rect(bx0, y, bx1, y, wood_l)
    c.ell(bx0 + 7, by1 + 2, 2, 2, hx('d9475a')); c.ell(bx1 - 7, by1 + 2, 2, 2, hx('4a78b8'))   # pins
    # the teahouse: one giant teapot (generated picture, tools/world_src/teapot.png). Its own door sits inside B's DOOR
    # cell, so "open" repaints only that cell; its windows use the lit colour so they glow at night.
    tx, ty = TEAPOT_AT
    c.paste('teapot.png', tx, ty, {hx('ffe13c'): hx('ffe08a')})
    if open_door:                                                    # pressed / menu open: door swung in, warm room
        c.rect(tx + 45, ty + 50, tx + 51, ty + 61, hx('4a2e22')); c.rect(tx + 46, ty + 49, tx + 50, ty + 49, hx('4a2e22'))
        c.rect(tx + 46, ty + 53, tx + 51, ty + 61, hx('c07a3a')); c.rect(tx + 47, ty + 56, tx + 50, ty + 61, hx('ffcf70'))
        c.put(tx + 48, ty + 51, hx('fff2b0'))                                # a little lamp inside
        c.rect(tx + 45, ty + 50, tx + 45, ty + 61, hx('8a5a34'))             # the door, edge-on at the hinge
    mx0, my0, mx1, my1 = MONEY                                       # hanging money sign (light: dark text sits on it)
    for rx in (mx0 + 8, mx1 - 8): c.rect(rx, 0, rx, my0 - 1, hx('8a6a44'))
    c.rect(mx0, my0, mx1, my1, wood_d)
    c.rect(mx0 + 2, my0 + 2, mx1 - 2, my1 - 2, hx('e8d8b8'))
    c.outline()
    return c


# ---------------------------------------------------------------- R5 little motions: kill smoke 3f, grass sway 2f, critters 2f
def smoke(f):
    c = Canvas(24, 20)
    puffs = [((12, 13, 5), (8, 15, 3.4), (16, 15, 3.4)),
             ((12, 10, 7), (6, 13, 4.4), (18, 12, 4.6), (12, 15, 5)),
             ((7, 8, 3.4), (17, 7, 3.6), (12, 13, 3), (4, 15, 2), (20, 14, 2.2))][f]
    for (x, y, r) in puffs: c.ell(x, y, r, r * .9, hx('e8e4ec'))
    for (x, y, r) in puffs: c.ell(x - r * .3, y - r * .3, r * .45, r * .4, hx('ffffff'))
    c.outline()
    return c


def deco_sway(name):
    """The second frame of a swaying grass tuft / flower: tips leaning one pixel."""
    c = deco(name)
    g = [r[:] for r in c.g]
    for y in range(c.h // 2):
        for x in range(c.w): c.g[y][x] = g[y][x - 1] if x > 0 else None
    return c


def critter(kind, f):
    if kind == 'butterfly':
        c = Canvas(12, 10)
        wing = hx('f2a0b0'); spot = hx('ffd860')
        if f == 0:                                                  # wings open: big upper pair, small lower pair
            for side in (-1, 1):
                c.ell(6 + side * 3, 3, 2.8, 2.4, wing); c.ell(6 + side * 2.4, 7, 1.8, 1.6, hx('f07a96'))
                c.put(6 + side * 3, 3, spot)
        else:                                                       # wings folded up
            c.ell(4.6, 3, 1.4, 2.8, wing); c.ell(7.4, 3, 1.4, 2.8, wing)
        c.rect(6, 2, 6, 8, hx('3a2a30')); c.put(5, 0, hx('3a2a30')); c.put(7, 0, hx('3a2a30'))
    elif kind == 'bird':                                            # a little sparrow flying past (faces left)
        c = Canvas(14, 10)
        c.ell(7, 6, 4.4, 3, hx('a07850')); c.ell(4, 5, 2.4, 2.4, hx('a07850')); c.put(3, 4, hx('3a2430')); c.put(1, 5, hx('f0a040'))
        c.ell(8, 7, 3, 1.6, hx('f0e0c0'))
        if f == 0: c.rect(7, 1, 9, 4, hx('6a4a2a'))
        else: c.rect(8, 7, 11, 8, hx('6a4a2a'))
    else:                                                           # snail creeping (stretches)
        c = Canvas(16, 10)
        st = 1 if f else 0
        c.rect(1, 7, 12 + st, 8, hx('d8c8a8')); c.put(0 if not st else 0, 5, hx('d8c8a8')); c.rect(1 - 0, 5, 2, 7, hx('d8c8a8'))
        c.put(1, 3, hx('3a2a30')); c.put(3, 3, hx('3a2a30'))
        c.ell(9 + st, 5, 4.4, 4, hx('c08a50')); c.ell(9 + st, 5, 2.4, 2.2, hx('e0b070')); c.put(9 + st, 5, hx('8a5a34'))
    c.outline()
    return c


# ---------------------------------------------------------------- day/night (style B, chosen by the user 2026-12-18):
# far/mid bands re-painted per phase by a gradient map over the same rows (only the palette changes), a quarter of
# the biome's own colour kept so meadow and mushroom nights still differ. Ground/props/heroes are tinted by the view
# (Core/DayNight.cs); light pixels come back through the lit_ overlays art.py makes.
PHASE_RAMP = {'dawn': ('caa6c4', 'fde4cc'), 'dusk': ('8a5a8c', 'f6b48e'), 'night': ('1e2650', '56609c')}


def phase_pal(pal, phase):
    lo, hi = hx(PHASE_RAMP[phase][0]), hx(PHASE_RAMP[phase][1])
    out = {}
    for ch, h in pal.items():
        if h is None or ch == 'k': out[ch] = h; continue
        r, g, b = hx(h)
        l = min(1, max(0, ((.3 * r + .59 * g + .11 * b) / 255 - .45) / .5))
        m = [lo[i] + (hi[i] - lo[i]) * l for i in range(3)]
        out[ch] = '%02x%02x%02x' % tuple(int(round(m[i] * .75 + (r, g, b)[i] * .25)) for i in range(3))
    return out


def firefly(f):
    c = Canvas(5, 5)
    glow, core = hx('c8e890'), hx('f4ffb0')
    if f == 0:
        for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)): c.put(2 + dx, 2 + dy, glow)
    c.put(2, 2, core)
    return c                                               # no outline: it is a light


def build_all():
    out = []
    def add(key, cv):
        rows, pal = cv.rows()
        out.append(('hd_' + key, rows, pal))
    for b in BIOMES:
        add('far_' + b, far(b)); add('mid_' + b, mid(b)); add('edge_' + b, edge(b))
        add('tree_' + b + '0', tree(b, 0)); add('tree_' + b + '1', tree(b, 1))
        add('bush_' + b, bush(b)); add('gate_' + b, gate(b)); add('end_' + b, end(b))
    for bi in range(len(BUILDINGS)):
        for st in (-1, 0, 1, 2): add('house_%d_%d' % (bi, st), house(bi, st))
    for d in DECOS: add('prop_deco_' + d, deco(d))
    add('sign', sign())
    add('dock', dock()); add('dock_open', dock(True))
    for f in range(3): add('fx_smoke%d' % f, smoke(f))
    for d in ('grass', 'flower', 'fern', 'clover'): add('prop_deco_' + d + '_b', deco_sway(d))
    for k in ('butterfly', 'bird', 'snail'):
        for f in range(2): add('critter_%s%d' % (k, f), critter(k, f))
    for st in (0, 1, 2):
        add('flag_%d' % st, flag(st, False)); add('flag_%db' % st, flag(st, True))
    for b in BIOMES:                                       # day/night bands (same rows, re-painted palette)
        for layer, cv in (('far', far(b)), ('mid', mid(b))):
            rows, pal = cv.rows()
            for ph in PHASE_RAMP: out.append(('hd_%s_%s_%s' % (layer, b, ph), rows, phase_pal(pal, ph)))
    for f in range(2): add('critter_firefly%d' % f, firefly(f))
    for b in BIOMES:
        rows, pal = ground(b).rows()
        out.append(('ground_' + b, rows, pal))   # replaces art.py's 16x24 tile (same 48x72 units in the view)
        rows, pal = ground_end(b).rows()
        out.append(('ground_' + b + '_end', rows, pal))   # the right end, in the tile's box (B1 mirrors it for the left)
    return out


if __name__ == '__main__':                                  # python3 tools/world_hd.py dock <out.png>   the dock (closed | open) at 4x
    import sys
    from PIL import Image
    if sys.argv[1:2] == ['dock']:
        both = [dock().rows(), dock(True).rows()]
        s = 4
        im = Image.new('RGBA', (2 * (DOCK_W + 4) * s, (DOCK_H + 4) * s), (52, 60, 84, 255))
        for i, (rows, pal) in enumerate(both):
            for y, r in enumerate(rows):
                for x, ch in enumerate(r):
                    c = pal.get(ch)
                    if c: im.paste(tuple(int(c[j:j + 2], 16) for j in (0, 2, 4)) + (255,), (i * (DOCK_W + 4) * s + (x + 2) * s, (y + 2) * s, i * (DOCK_W + 4) * s + (x + 3) * s, (y + 3) * s))
        im.save(sys.argv[2]); print(sys.argv[2], im.size, '%dx%d' % (DOCK_W, DOCK_H))
