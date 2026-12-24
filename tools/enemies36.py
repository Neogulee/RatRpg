"""36px enemies, "cute creature" treatment (chosen by the user 2026-12-17): big highlighted eyes, cheeks, thick
dark-brown outline, two-tone body. Eight body shapes recoloured per species (body a, body shade A, detail z keep
their palette letters so PixelArt's "@lap<n>" re-tint still works). Most shapes face left (toward the heroes);
bird and snake face right and are mirrored by the view.

shape_rows(shape, pose) -> rows (40x36, palette letters a/A/z for the species' colours, others fixed)
boss_rows(boss_key) -> the named boss's own attack pose
"""
import math
from world_hd import Canvas, hx, OUT

W, H = 40, 36
MAIN, SHADE, DETAIL = (0, 0, 1), (0, 0, 2), (0, 0, 3)          # role sentinels -> letters a, A, z
WHITE, EYE, EYE_M, CHEEK = hx('ffffff'), hx('3a2430'), hx('6a4a5a'), hx('f49aa8')
CREAM, BEAK, RED = hx('f4ead8'), hx('f0a040'), hx('d9475a')
FIXED = {}                                                      # filled lazily: colour -> letter


def line(c, x0, y0, x1, y1, col, w=1):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) * 2 + 1
    for i in range(n + 1):
        t = i / n
        for dx in range(w):
            for dy in range(w): c.put(int(round(x0 + (x1 - x0) * t)) + dx, int(round(y0 + (y1 - y0) * t)) + dy, col)


def poly(c, pts, col):
    ys = [p[1] for p in pts]
    for y in range(int(min(ys)), int(max(ys)) + 1):
        xs = []
        for i in range(len(pts)):
            (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % len(pts)]
            yy = y + .5
            if (y0 <= yy < y1) or (y1 <= yy < y0): xs.append(x0 + (yy - y0) * (x1 - x0) / (y1 - y0))
        xs.sort()
        for a, b in zip(xs[::2], xs[1::2]):
            for x in range(int(round(a)), int(round(b))): c.put(x, y, col)


def eyes(c, xs, y, mood='open'):
    for x in xs:
        if mood == 'shut':                                     # attack squint: determined
            c.rect(x, y + 2, x + 2, y + 3, EYE); continue
        c.rect(x, y, x + 2, y + 4, EYE); c.rect(x, y + 3, x + 2, y + 4, EYE_M)
        c.put(x, y, WHITE); c.put(x + 1, y, WHITE); c.put(x, y + 1, WHITE); c.put(x + 2, y + 3, WHITE)


def cheeks(c, pts):
    for (x, y) in pts: c.rect(x, y, x + 1, y, CHEEK)


def sparkle(c, x, y):
    for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): c.put(x + dx, y + dy, hx('fff2b0'))


# ------------------------------------------------------------------ shapes (idle / atk)
def bug(c, atk):
    dx = -2 if atk else 0
    for lx in (14, 21, 28):                                    # legs
        c.rect(lx + dx, 31, lx + dx + 1, 34, OUT); c.put(lx + dx - 1, 34, OUT)
    c.ell(24 + dx, 24, 15, 10, SHADE); c.ell(23 + dx, 22.5, 14, 9, MAIN)
    c.rect(23 + dx, 14, 23 + dx, 32, SHADE)
    for (x, y) in ((17, 20), (29, 19), (19, 27), (30, 26)): c.ell(x + dx, y, 2, 1.6, DETAIL)
    c.ell(11 + dx, 25, 8, 7, CREAM)                            # face
    eyes(c, (6 + dx, 12 + dx), 22, 'shut' if atk else 'open')
    cheeks(c, ((5 + dx, 28), (14 + dx, 28)))
    if atk:
        c.rect(8 + dx, 29, 12 + dx, 30, EYE); c.rect(9 + dx, 30, 11 + dx, 30, RED)   # open mouth
        line(c, 4 + dx, 26, 0, 22, OUT); line(c, 4 + dx, 30, 0, 33, OUT)               # mandibles snap
        sparkle(c, 2, 27)
    else:
        c.put(10, 29, EYE); c.put(11, 30, EYE)
    for (x0, x1) in ((8, 3), (13, 15)):                        # antennae
        for i in range(6): c.put(x0 + dx + (x1 - x0) * i // 5, 18 - i, OUT)


def blob(c, atk):
    sq = 2 if atk else 0                                       # squash forward
    c.ell(21 - sq, 26 + sq / 2, 17 + sq, 10 - sq / 2, SHADE)
    c.ell(20 - sq, 25 + sq / 2, 16.4 + sq, 9.4 - sq / 2, MAIN)
    c.ell(14 - sq, 20 + sq, 4, 2.4, WHITE)                     # glossy shine
    for (x, y) in ((27, 24), (31, 29), (22, 31)): c.ell(x - sq, y, 1.8, 1.4, DETAIL)
    eyes(c, (9 - sq, 17 - sq), 21 + sq, 'shut' if atk else 'open')
    cheeks(c, ((7 - sq, 27 + sq), (20 - sq, 27 + sq)))
    if atk:
        c.ell(13 - sq, 30, 4, 2.4, EYE); c.ell(13 - sq, 30.5, 2.4, 1.2, RED)
    else:
        c.rect(12, 29, 14, 29, EYE)


def bird(c, atk):                                              # faces RIGHT
    lean = 2 if atk else 0
    c.rect(17, 31, 17, 34, BEAK); c.rect(22, 31, 22, 34, BEAK); c.rect(16, 34, 18, 34, BEAK); c.rect(21, 34, 23, 34, BEAK)
    c.ell(19 + lean, 22, 13, 11, SHADE); c.ell(18.6 + lean, 21.4, 12.4, 10.4, MAIN)
    c.ell(22 + lean, 26, 7, 5, DETAIL)                         # belly
    if atk: poly(c, [(8, 18), (2, 8), (14, 14)], SHADE); poly(c, [(9, 17), (4, 10), (13, 15)], MAIN)   # wing up
    else: c.ell(12, 23, 6, 4.4, SHADE)                         # folded wing
    poly(c, [(8, 13), (12, 9), (13, 14)], SHADE)               # tail-tuft on the head
    eyes(c, (23 + lean, 16), 16, 'shut' if atk else 'open')
    cheeks(c, ((22 + lean, 22),))
    bx = 30 + lean
    if atk: poly(c, [(bx, 18), (bx + 8, 20), (bx, 22)], BEAK); sparkle(c, bx + 8, 16)
    else: poly(c, [(bx, 18), (bx + 5, 20), (bx, 22)], BEAK)


def beast(c, atk):
    for ex in (12, 26):                                        # ears
        c.tri(ex, 12, 5, 10, SHADE); c.tri(ex, 11, 2, 6, CHEEK)
    c.ell(19, 15, 12, 9, SHADE); c.ell(18.5, 14.5, 11.4, 8.4, MAIN)
    c.ell(18.5, 19, 6, 4, CREAM)                               # muzzle
    eyes(c, (11, 23), 11, 'shut' if atk else 'open')
    cheeks(c, ((8, 18), (28, 18)))
    c.put(18, 18, CHEEK); c.put(19, 18, CHEEK)
    if atk: c.rect(17, 20, 20, 21, EYE); c.rect(18, 21, 19, 21, RED)
    else: c.put(17, 20, EYE); c.put(20, 20, EYE)
    c.ell(19, 28, 10, 7, SHADE); c.ell(18.5, 27.5, 9.4, 6.4, MAIN)     # body
    poly(c, [(12, 23), (26, 23), (27, 33), (11, 33)], DETAIL)  # tunic / armour / cloak (species detail)
    c.rect(17, 23, 20, 33, SHADE)
    c.rect(12, 33, 16, 35, SHADE); c.rect(21, 33, 25, 35, SHADE)
    line(c, 30, 28, 36, 22, MAIN, 2)                           # tail
    if atk:                                                    # spear thrust forward (left)
        line(c, 14, 27, 0, 27, hx('8a5a34')); c.rect(0, 26, 2, 28, hx('e8e8f0')); c.ell(13, 27, 2.2, 2, MAIN); sparkle(c, 1, 23)
    else:
        line(c, 6, 34, 6, 15, hx('8a5a34')); c.rect(5, 12, 7, 15, hx('e8e8f0')); c.ell(7, 27, 2.2, 2, MAIN)


def snake(c, atk):                                             # faces RIGHT
    c.ell(18, 30, 15, 5, SHADE); c.ell(17.5, 29.5, 14.4, 4.4, MAIN)   # coil
    for x in range(6, 30, 4): c.rect(x, 31, x + 1, 32, DETAIL)
    hx0 = 26 if atk else 22
    line(c, 14, 28, hx0, 16 if not atk else 20, SHADE, 4)      # neck
    line(c, 14, 27, hx0, 15 if not atk else 19, MAIN, 3)
    hy = 13 if not atk else 17
    c.ell(hx0 + 3, hy, 7, 5.4, SHADE); c.ell(hx0 + 2.6, hy - .4, 6.4, 4.8, MAIN)
    eyes(c, (hx0 + 1, hx0 + 6), hy - 3, 'shut' if atk else 'open')
    if atk:
        poly(c, [(hx0 + 8, hy + 1), (hx0 + 13, hy - 2), (hx0 + 13, hy + 5)], EYE)
        c.put(hx0 + 9, hy, WHITE); c.put(hx0 + 9, hy + 3, WHITE); c.rect(hx0 + 11, hy + 1, hx0 + 13, hy + 2, RED)
    else:
        c.rect(hx0 + 8, hy + 2, hx0 + 10, hy + 2, RED); c.put(hx0 + 11, hy + 1, RED); c.put(hx0 + 11, hy + 3, RED)   # tongue
    cheeks(c, ((hx0 + 1, hy + 2),))


def bat(c, atk):
    up = -6 if atk else 0
    for side in (-1, 1):                                       # wings
        tip = 20 + side * 19
        poly(c, [(20 + side * 5, 16), (tip, 8 + up), (tip - side * 3, 22 + up // 2), (20 + side * 13, 20), (20 + side * 9, 25)], SHADE)
        poly(c, [(20 + side * 5, 17), (tip - side * 2, 10 + up), (20 + side * 11, 20), (20 + side * 6, 23)], DETAIL)
    c.ell(20, 20, 9, 8, SHADE); c.ell(19.6, 19.6, 8.4, 7.4, MAIN)
    for ex in (15, 25): c.tri(ex, 13, 3, 6, SHADE)
    eyes(c, (14, 22), 17, 'shut' if atk else 'open')
    cheeks(c, ((13, 23), (25, 23)))
    if atk: c.rect(17, 24, 21, 25, EYE); c.put(18, 26, WHITE); c.put(20, 26, WHITE)
    else: c.put(18, 25, WHITE); c.put(20, 25, WHITE); c.rect(18, 24, 20, 24, EYE)
    c.rect(17, 28, 17, 30, OUT); c.rect(22, 28, 22, 30, OUT)


def owl(c, atk):
    if atk:                                                    # wings flung wide
        poly(c, [(9, 14), (0, 8), (2, 26), (9, 28)], SHADE); poly(c, [(31, 14), (39, 8), (38, 26), (31, 28)], SHADE)
    c.ell(20, 22, 13, 13, SHADE); c.ell(19.6, 21.6, 12.4, 12.4, MAIN)
    for ex in (12, 28): c.tri(ex, 11, 3, 6, SHADE)             # ear tufts
    c.ell(14, 19, 5.4, 5.4, CREAM); c.ell(26, 19, 5.4, 5.4, CREAM)     # face discs
    c.ell(14, 19, 4, 4, DETAIL); c.ell(26, 19, 4, 4, DETAIL)
    for ex in (13, 25):
        if atk: c.rect(ex - 1, 19, ex + 2, 20, EYE)
        else: c.ell(ex + .5, 19.5, 2.2, 2.4, EYE); c.put(ex, 18, WHITE)
    poly(c, [(19, 22), (22, 22), (20.5, 26)], BEAK)
    for y in range(27, 33, 3):                                 # chest feathers
        for x in range(14, 27, 4): c.put(x, y, SHADE); c.put(x + 1, y + 1, SHADE)
    if not atk: c.ell(8, 25, 4, 7, SHADE); c.ell(32, 25, 4, 7, SHADE)
    c.rect(15, 34, 17, 35, BEAK); c.rect(23, 34, 25, 35, BEAK)


def golem(c, atk):
    c.rect(10, 6, 30, 18, SHADE); c.rect(11, 6, 29, 17, MAIN)          # head block
    c.rect(11, 6, 29, 7, DETAIL)                                       # brass band
    for ex in (15, 23): c.rect(ex, 10, ex + 2, 13, RED if atk else hx('ffe08a')); c.put(ex, 10, WHITE)
    c.rect(18, 15, 21, 15, OUT)
    c.rect(8, 19, 32, 31, SHADE); c.rect(9, 19, 31, 30, MAIN)          # body block
    for (x, y) in ((13, 23), (26, 23), (19, 27)): c.ell(x, y, 2, 2, DETAIL); c.put(x, y, SHADE)   # bolts
    c.rect(11, 31, 16, 35, SHADE); c.rect(24, 31, 29, 35, SHADE)
    if atk:                                                            # punch forward
        c.rect(0, 21, 9, 26, SHADE); c.rect(0, 21, 8, 25, MAIN); c.rect(0, 21, 1, 26, DETAIL); sparkle(c, 1, 18)
        c.rect(32, 20, 36, 28, SHADE)
    else:
        c.rect(3, 20, 8, 30, SHADE); c.rect(32, 20, 37, 30, SHADE)


# ------------------------------------------------------------------ 12-25: five more silhouettes (one new species per biome)
def hopper(c, atk):                                            # a grasshopper, side on, facing left
    dx, dy = (-3, -4) if atk else (0, 0)
    c.ell(23 + dx, 25 + dy, 13, 6, SHADE); c.ell(22.4 + dx, 24.4 + dy, 12.4, 5.4, MAIN)      # long body
    c.ell(25 + dx, 21 + dy, 9, 2.6, DETAIL)                                                  # folded wing
    line(c, 27 + dx, 25 + dy, 32 + dx, 12 + dy, SHADE, 3)                                    # big hind thigh
    if atk: line(c, 33 + dx, 13 + dy, 39, 30, OUT, 2)                                        # kicked out straight
    else: line(c, 33, 13, 36, 33, OUT, 2); c.rect(34, 33, 38, 34, OUT)
    for lx in (14, 20):                                                                      # front legs
        line(c, lx + dx, 29 + dy, lx + dx - 2, 34 if not atk else 32 + dy, OUT)
    c.ell(10 + dx, 21 + dy, 7, 7, CREAM)                                                     # face
    eyes(c, (5 + dx, 11 + dx), 18 + dy, 'shut' if atk else 'open')
    cheeks(c, ((4 + dx, 24 + dy), (13 + dx, 24 + dy)))
    if atk: c.rect(7 + dx, 25 + dy, 10 + dx, 26 + dy, EYE); c.put(8 + dx, 26 + dy, RED); sparkle(c, 2, 14)
    else: c.put(8, 25, EYE); c.put(9, 26, EYE)
    for (x0, x1) in ((9, 20), (12, 26)):                                                     # antennae swept back
        for i in range(8): c.put(x0 + dx + (x1 - x0) * i // 7, 14 + dy - (i if i < 4 else 7 - i), OUT)


def puff(c, atk):                                              # a floating spore ball with dangling threads
    sq = 2 if atk else 0
    for tx in (13, 18, 23, 28):                                                              # threads
        line(c, tx, 26, tx + (1 if tx % 2 else -1), 33 - (tx % 3), SHADE)
    c.ell(20, 17, 13 + sq, 12 - sq, SHADE); c.ell(19.4, 16.4, 12.4 + sq, 11.4 - sq, MAIN)
    c.ell(13, 10, 3.4, 2.2, WHITE)                                                           # shine
    for (x, y) in ((26, 11), (29, 18), (24, 23), (9, 22)): c.ell(x, y, 1.8, 1.6, DETAIL)     # spore spots
    eyes(c, (10 - sq, 18 - sq), 14 + sq, 'shut' if atk else 'open')
    cheeks(c, ((8 - sq, 21 + sq), (21 - sq, 21 + sq)))
    if atk:
        c.ell(14 - sq, 23, 3, 2.2, EYE)                                                      # puffing out
        for (x, y) in ((2, 20), (4, 15), (1, 26), (5, 24), (0, 16)): c.ell(x, y, 1.3, 1.3, DETAIL)
    else:
        c.rect(13, 22, 15, 22, EYE)


def fish(c, atk):                                              # a sewer fish leaping from its puddle, facing left
    dx = -3 if atk else 0
    c.ell(20, 33, 12, 2, hx('8ac8f0')); c.put(9, 30, hx('8ac8f0')); c.put(31, 29, hx('8ac8f0')); c.put(27, 31, hx('c8e8ff'))
    poly(c, [(30 + dx, 19), (39 + dx if not atk else 38, 10), (37 + dx if not atk else 36, 19), (39 + dx if not atk else 38, 28)], SHADE)   # tail fin
    c.ell(19 + dx, 19, 14, 9, SHADE); c.ell(18.4 + dx, 18.2, 13.4, 8.2, MAIN)
    c.ell(18 + dx, 23, 10, 3.4, DETAIL)                                                      # pale belly
    poly(c, [(15 + dx, 11), (22 + dx, 4), (26 + dx, 11)], SHADE)                             # back fin
    poly(c, [(20 + dx, 22), (25 + dx, 28), (27 + dx, 22)], SHADE)                            # side fin
    eyes(c, (9 + dx,), 13, 'shut' if atk else 'open')
    cheeks(c, ((13 + dx, 19),))
    if atk:
        poly(c, [(4 + dx, 17), (12 + dx, 20), (4 + dx, 25)], EYE)                            # jaws wide
        for tx in (6, 8, 10): c.put(tx + dx, 18 + (tx - 6) // 2, WHITE); c.put(tx + dx, 23 - (tx - 6) // 2, WHITE)
        sparkle(c, 1, 12)
    else:
        c.rect(5, 21, 9, 21, EYE); c.put(6, 22, WHITE); c.put(8, 22, WHITE)                  # under-bite teeth


def armor(c, atk):                                             # an empty suit of armour that walks
    steel, steel_d = MAIN, SHADE
    c.rect(18, 1, 21, 6, DETAIL); c.rect(17, 2, 17, 5, DETAIL)                               # plume
    c.ell(20, 11, 9, 8, steel_d); c.ell(19.6, 10.6, 8.4, 7.4, steel)                         # helmet
    c.rect(13, 10, 26, 13, EYE)                                                              # visor slit
    for ex in (15, 21): c.rect(ex, 11, ex + 2, 12, RED if atk else hx('ffe08a')); c.put(ex, 11, WHITE)
    c.rect(19, 14, 20, 17, steel_d)
    for sx in (10, 30): c.ell(sx, 21, 4.4, 3.6, steel_d); c.ell(sx - .4, 20.6, 3.6, 2.8, steel)   # shoulders
    c.rect(13, 19, 27, 30, steel_d); c.rect(13, 19, 25, 29, steel)                           # breastplate
    c.ell(19.5, 24, 2.6, 2.6, DETAIL); c.put(19, 23, WHITE)                                  # crest
    c.rect(13, 30, 27, 31, hx('7a5434'))
    c.rect(14, 32, 18, 35, steel_d); c.rect(22, 32, 26, 35, steel_d)
    if atk:                                                                                  # sword thrust left
        c.rect(0, 23, 12, 24, hx('e8e8f0')); c.rect(0, 25, 11, 25, hx('b8bcc8')); c.rect(11, 21, 12, 27, hx('f2c040')); sparkle(c, 1, 20)
    else:                                                                                    # sword held upright, shield
        c.rect(7, 8, 8, 26, hx('e8e8f0')); c.rect(9, 9, 9, 26, hx('b8bcc8')); c.rect(5, 26, 11, 27, hx('f2c040'))
    c.ell(31, 25, 5, 6, steel_d); c.ell(30.6, 24.6, 4, 5, DETAIL); c.rect(30, 21, 31, 28, steel)   # shield with a bar


def wisp(c, atk):                                              # a will-o'-the-wisp: a flame with a face, floating
    dx = -3 if atk else 0
    for (x, y) in ((6, 30), (33, 27), (30, 33), (10, 6) if not atk else (2, 22)): c.ell(x, y, 1.2, 1.4, DETAIL)   # sparks
    poly(c, [(11 + dx, 20), (17 + dx, 9), (21 + dx, 0 if atk else 2), (24 + dx, 10), (29 + dx, 20)], SHADE)        # flame tip
    poly(c, [(13 + dx, 20), (18 + dx, 11), (21 + dx, 4 if atk else 5), (23 + dx, 12), (27 + dx, 20)], MAIN)
    c.ell(20 + dx, 22, 11, 10, SHADE); c.ell(19.6 + dx, 21.6, 10.2, 9.2, MAIN)
    c.ell(20 + dx, 25, 6, 5, DETAIL)                                                         # hot core
    eyes(c, (13 + dx, 22 + dx), 17, 'shut' if atk else 'open')
    cheeks(c, ((11 + dx, 23), (26 + dx, 23)))
    if atk:
        c.ell(19 + dx, 26, 3, 2.4, EYE); c.ell(19 + dx, 26.6, 1.6, 1.2, RED)
        for (x, y) in ((3, 16), (1, 26), (5, 30)): c.ell(x, y, 1.6, 1.8, MAIN)               # embers flung ahead
    else:
        c.rect(18, 25, 20, 25, EYE)


SHAPES = {'bug': bug, 'blob': blob, 'bird': bird, 'beast': beast, 'snake': snake, 'bat': bat, 'owl': owl, 'golem': golem,
          'hopper': hopper, 'puff': puff, 'fish': fish, 'armor': armor, 'wisp': wisp}


# ------------------------------------------------------------------ named bosses' own attack poses (shape attack + a signature move)
def boss_extra(key, c):
    if key == 'toad_chief':                                    # tongue lash
        c.rect(0, 29, 12, 31, RED); c.ell(1.5, 30, 2.4, 2.4, RED)
    elif key == 'spider_queen':                                # venom spit
        for (x, y) in ((1, 20), (3, 16), (0, 14), (2, 23)): c.ell(x, y, 1.4, 1.6, hx('8ed07a'))
    elif key == 'sewer_croc':                                  # splash
        for (x, y) in ((38, 10), (36, 7), (39, 24), (37, 27), (33, 5)): c.ell(x, y, 1.2, 1.6, hx('8ac8f0'))
    elif key == 'cat_captain':                                 # sword swung overhead instead of the spear
        for y in range(4, 20): c.put(3, y, hx('e8e8f0')); c.put(4, y, hx('b8bcc8'))
        c.rect(1, 20, 6, 21, hx('f2c040')); c.rect(3, 22, 4, 26, hx('8a5a34'))
        for i in range(6): c.put(7 + i, 3 + i // 2, WHITE)
    elif key == 'great_owl':                                   # wing gust
        for y in (10, 16, 22): line(c, 0, y, 6, y - 2, WHITE)


def _render(draw):
    c = Canvas(W, H)
    draw(c)
    c.outline()
    return c


def _rows(c):
    letters = {MAIN: 'a', SHADE: 'A', DETAIL: 'z', OUT: 'k'}
    pool = 'bcdefghijlmnopqrstuvwxyBCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
    fixed, out = {}, []
    for y in range(c.h):
        r = []
        for x in range(c.w):
            col = c.g[y][x]
            if col is None: r.append('.'); continue
            if col in letters: r.append(letters[col]); continue
            if col not in fixed: fixed[col] = pool[len(fixed)]
            r.append(fixed[col])
        out.append(''.join(r))
    pal = {ch: '%02x%02x%02x' % col for col, ch in fixed.items()}
    pal['k'] = '%02x%02x%02x' % OUT
    return out, pal


def shape_rows(shape, pose):
    return _rows(_render(lambda c: SHAPES[shape](c, pose == 'atk')))


def boss_rows(key, shape):
    def d(c):
        SHAPES[shape](c, True)
        boss_extra(key, c)
    return _rows(_render(d))
