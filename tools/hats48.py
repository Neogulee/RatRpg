"""Cosmetic hats at the 48px hero scale, worn INSTEAD of the job headwear (chosen by the user 2026-12-17).
Each is 23 px wide (centred on the head, between the ears); its bottom row is the brim that rests on the hair
(Hats.SpriteHeadRow). Order follows Core Hats.Keys. build(key) -> Canvas.
"""
from world_hd import Canvas, hx, OUT

W = 23


def _c(h):
    return Canvas(W, h)


def flower():
    c = _c(9)
    c.rect(1, 6, 21, 8, hx('6ab060'))                       # green band
    for i, (x, col) in enumerate(((3, 'f2a0b0'), (8, 'ffd860'), (12, 'f4f0e8'), (16, 'f2a0b0'), (20, '9ab8f0'))):
        c.ell(x, 4.5, 2.6, 2.6, hx(col)); c.put(x, 4, hx('f2c040'))
    return c


def leaf():
    c = _c(12)
    c.ell(11, 9, 11, 5, hx('4e8a3c'), clip=lambda x, y: y <= 10)
    c.ell(10, 8, 9, 4, hx('6ab060'), clip=lambda x, y: y <= 9)
    for x in range(3, 20, 3): c.put(x, 8, hx('8ed07a'))
    c.rect(11, 1, 11, 5, hx('6e4428')); c.ell(14, 2.5, 3, 1.6, hx('8ed07a'))
    c.rect(0, 10, 22, 11, hx('4e8a3c'))
    return c


def acorn():
    c = _c(13)
    c.ell(11, 11, 11, 7, hx('8a5a34'), clip=lambda x, y: y <= 11)
    for x in range(2, 21, 3):
        for y in range(6, 12, 3): c.put(x + (y // 3) % 2, y, hx('6e4428'))
    c.rect(10, 1, 11, 4, hx('6e4428')); c.put(12, 1, hx('6ab060')); c.put(13, 0, hx('6ab060'))
    c.rect(0, 11, 22, 12, hx('6e4428'))
    return c


def beret():
    c = _c(10)
    c.ell(10, 6, 11, 4.5, hx('3a4a7a')); c.ell(9, 5, 8, 3, hx('4e5e94'))
    c.rect(10, 0, 11, 2, hx('3a4a7a'))
    c.rect(2, 8, 20, 9, hx('2c3860'))
    return c


def helmet():
    c = _c(14)
    c.ell(11, 12, 10.5, 10, hx('80849a'), clip=lambda x, y: y <= 12)
    c.ell(10, 11, 8.5, 8, hx('b8bcc8'), clip=lambda x, y: y <= 11)
    c.rect(10, 2, 12, 12, hx('c8a850')); c.put(11, 1, hx('d9475a')); c.put(11, 0, hx('d9475a'))
    c.rect(0, 12, 22, 13, hx('6a6e80'))
    return c


def wizard():
    c = _c(20)
    for j in range(17):                                      # tall cone, tip leaning back
        hw = int(round(9 * j / 17))
        cx = 11 + (16 - j) // 6
        c.rect(cx - hw, j, cx + hw, j, hx('6a4aa0'))
    c.rect(0, 17, 22, 19, hx('4e3480'))
    c.rect(4, 14, 18, 15, hx('f2c040'))
    for (x, y) in ((9, 8), (13, 5), (11, 11)): c.put(x, y, hx('fff2b0'))
    return c


def bow():
    c = _c(9)
    c.ell(6, 4.5, 5, 3.6, hx('d9475a')); c.ell(16, 4.5, 5, 3.6, hx('d9475a'))
    c.ell(5, 4, 2.4, 1.6, hx('f07a84')); c.ell(17, 4, 2.4, 1.6, hx('f07a84'))
    c.ell(11, 4.5, 2.2, 2.4, hx('a8303e'))
    c.rect(4, 7, 18, 8, hx('a8303e'))
    return c


def crown():
    c = _c(12)
    c.rect(2, 6, 20, 11, hx('f2c040')); c.rect(2, 10, 20, 11, hx('c8962a'))
    for x in (2, 7, 12, 17):
        c.rect(x + (1 if x == 12 else 0), 1, x + 2, 6, hx('f2c040')); c.put(x + 1, 0, hx('fff2b0'))
    c.ell(11, 8, 1.8, 1.6, hx('d9475a')); c.put(6, 8, hx('5a9ae8')); c.put(16, 8, hx('5a9ae8'))
    return c


def feather():
    c = _c(14)
    c.ell(11, 11, 10, 4, hx('8a5a34'), clip=lambda x, y: y <= 12); c.ell(10, 10, 8, 3, hx('a87a4a'), clip=lambda x, y: y <= 10)
    c.rect(1, 12, 21, 13, hx('6e4428'))
    for i in range(10):                                      # long feather sweeping back
        c.rect(4 - i // 3, 10 - i, 6 - i // 3, 10 - i, hx('e8e8f0'))
    c.rect(4, 1, 4, 10, hx('b8b8c8'))
    return c


def halo():
    c = _c(8)
    c.ell(11, 2.5, 9, 2.6, hx('ffe08a')); c.ell(11, 2.5, 6.5, 1.2, None)
    for (x, y) in ((2, 0), (20, 4)): c.put(x, y, hx('fff8d0'))
    return c                                                 # floats: the bottom rows stay empty


def laurel():
    c = _c(8)
    for i in range(6):
        for side in (-1, 1):
            x = 11 + side * (3 + i * 3 // 2)
            c.ell(x, 5 - i * .4, 1.8, 1.2, hx('8ec060') if i % 2 else hx('6aa048'))
    c.rect(2, 6, 20, 7, hx('c8a050'))
    return c


def horns():
    c = _c(14)
    c.ell(11, 13, 9.5, 8, hx('6a6e80'), clip=lambda x, y: y <= 13); c.ell(10, 12, 7.5, 6, hx('9a9eb0'), clip=lambda x, y: y <= 12)
    for side in (-1, 1):                                     # curved horns
        for i in range(8):
            x = 11 + side * (8 + i // 3)
            c.rect(x - 1, 10 - i, x, 10 - i, hx('f0e0c0'))
    c.rect(1, 12, 21, 13, hx('c8a850'))
    return c


def tiara():
    c = _c(10)
    c.rect(3, 8, 19, 9, hx('c8c8d8'))
    for (x, h) in ((6, 3), (11, 6), (16, 3)): c.tri(x, 8, 1, h, hx('e8e8f0'))
    for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): c.put(11 + dx, 2 + dy, hx('ffd860'))
    c.put(6, 6, hx('9ab8f0')); c.put(16, 6, hx('9ab8f0'))
    return c


HATS = {'flower': flower, 'leaf': leaf, 'acorn': acorn, 'beret': beret, 'helmet': helmet, 'wizard': wizard, 'bow': bow,
        'crown': crown, 'feather': feather, 'halo': halo, 'laurel': laurel, 'horns': horns, 'tiara': tiara}


def build(key):
    c = HATS[key]()
    c.outline()
    return c
