"""Small effect sprites asked for by the game-feel review (notes/game-feel.md G2/G3, [G->C]): drawn here as
shapes with the shared dark-brown outline, like tools/world_hd.py.

fx_poof_0..2   16x16  kill puff: a tight cloud, a wide ring of puffs, a few wisps (the frames grow and thin out)
fx_burn_0/1     8x10  burn flame over an enemy's head, two flicker frames
fx_levelup      8x8   a small up arrow with a sparkle
fx_coin_0..3   10x10  a coin turning: face, three-quarter, edge, three-quarter back

build_all() -> list of (name, rows, palette)
"""
from world_hd import Canvas, hx


def poof(f):
    c = Canvas(16, 16)
    puffs = [((8, 9, 4.2), (5, 11, 2.8), (11, 11, 2.8)),
             ((8, 7, 3.4), (3.5, 9.5, 2.8), (12.5, 9, 3), (8, 12, 2.8)),
             ((4, 5, 2), (12, 4.5, 2.2), (8, 9, 1.6), (2.5, 11, 1.4), (13.5, 11, 1.5))][f]
    for (x, y, r) in puffs: c.ell(x, y, r, r * .9, hx('e8e4ec'))
    for (x, y, r) in puffs: c.ell(x - r * .3, y - r * .3, r * .45, r * .4, hx('ffffff'))
    c.outline()
    return c


def burn(f):
    c = Canvas(8, 10)
    red, orange, yellow = hx('e8502a'), hx('ff9a40'), hx('ffd860')
    tip = 2 if f == 0 else 4                                # the tongue of the flame leans left, then right
    for y in range(1, 9):
        half = (0.6, 1.0, 1.6, 2.2, 2.6, 2.8, 2.6, 2.0)[y - 1]
        cx = 3.5 + (tip - 3) * max(0, 5 - y) / 5
        for x in range(8):
            if abs(x + .5 - cx - .5) <= half: c.put(x, y, red)
    for y in range(4, 9):
        half = (0.6, 1.2, 1.6, 1.6, 1.0)[y - 4]
        for x in range(8):
            if abs(x - 3.5) <= half: c.put(x, y, orange)
    for (x, y) in ((3, 7), (4, 7), (3, 8), (4, 6) if f else (3, 6)): c.put(x, y, yellow)
    c.outline()
    return c


def levelup():
    c = Canvas(8, 8)
    green, light = hx('6ad06a'), hx('c8f0a8')
    for (x0, x1, y) in ((3, 3, 1), (2, 4, 2), (1, 5, 3)): c.rect(x0, y, x1, y, green)
    c.rect(2, 4, 4, 6, green)
    c.put(3, 2, light); c.put(2, 3, light); c.put(3, 4, light)
    c.outline()
    c.put(7, 0, hx('fff2b0')); c.put(6, 1, hx('fff2b0')); c.put(7, 2, hx('fff2b0'))      # a sparkle off the tip
    return c


def coin(f):
    c = Canvas(10, 10)
    gold, dark, shine = hx('f2c040'), hx('c8962a'), hx('fff2b0')
    rx = (3.6, 2.6, 1.0, 2.6)[f]
    c.ell(5, 5, rx, 3.6, dark)
    if f != 2:
        c.ell(5 - (0.4 if f == 1 else -0.4 if f == 3 else 0), 4.8, max(.8, rx - .9), 2.8, gold)
        if f == 0: c.rect(4, 3, 5, 6, dark); c.rect(4, 3, 4, 6, gold); c.put(3, 3, shine); c.put(3, 4, shine)   # a stamped mark
        else: c.put(4 if f == 1 else 5, 3, shine)
    else:
        c.rect(5, 2, 5, 7, gold)
    c.outline()
    return c


def build_all():
    out = []
    def add(name, cv):
        rows, pal = cv.rows()
        out.append((name, rows, pal))
    for f in range(3): add('fx_poof_%d' % f, poof(f))
    for f in range(2): add('fx_burn_%d' % f, burn(f))
    add('fx_levelup', levelup())
    for f in range(4): add('fx_coin_%d' % f, coin(f))
    return out
