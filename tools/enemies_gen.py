"""Enemy species redrawn from generated pictures (concept slice 2026-12-25, notes/concept.md): a species listed in
SPECIES replaces its shared tools/enemies36.py body shape. The picture (tools/enemies_src/<key>.png, Retro Diffusion
RD Lite, 40x36, facing left) is snapped to the game's outline and its body colours become the letters a / A / z, so
art.py paints them with the species colours and the @lap re-tint keeps working. The attack frame is derived here.

rows(key, pose) -> (rows, fixed palette)   (same shape as enemies36.shape_rows)
"""
import os
from PIL import Image

W, H = 40, 36
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'enemies_src')
OUT = '3a2420'

SPECIES = {
    'slug': dict(main=('d4a321',), dark=('7e6922', 'a1791d', 'ba9021'), detail=('f1cc76', 'fff2b8'),
                 fixed={'ed8a7d': 'f49aa8', 'fcfdfa': 'ffffff', '663c19': OUT},
                 down=5, lunge=3,
                 atk=[((7, 22, 9, 22), OUT), ((7, 23, 9, 23), 'd9475a')]),                      # the pout opens
    'sparrow': dict(main=('c36c30', 'df9054'), dark=('8e4725', '743923', 'a9582f'), detail=('ffe5b1',),
                    fixed={'ebba85': 'e8c8a0', 'f17517': 'f08a3a', 'c6541b': 'c0602a', 'ef8380': 'f49aa8', 'fcfcf9': 'ffffff', '581a07': OUT},
                    down=3, lunge=3,
                    atk=[((11, 14, 14, 15), 'b0322e'), ((11, 16, 13, 16), 'c0602a')]),          # the beak opens to peck
}


def _grid(key):
    sp = SPECIES[key]
    px = Image.open(os.path.join(SRC, key + '.png')).convert('RGBA').load()
    g = [[None] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            r, gg, b, a = px[x, y]
            if a < 128: continue
            c = '%02x%02x%02x' % (r, gg, b)
            if max(r, gg, b) < 70: c = OUT                       # the generator's near-black line
            elif c in sp['main']: c = 'a'
            elif c in sp['dark']: c = 'A'
            elif c in sp['detail']: c = 'z'
            else: c = sp['fixed'].get(c, c)
            g[y][x] = c
    return g


def rows(key, pose):
    sp = SPECIES[key]
    g = _grid(key)
    if pose == 'atk':
        for (x0, y0, x1, y1), c in sp['atk']:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = c
    dx = -sp['lunge'] if pose == 'atk' else 0
    out = [[None] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            c = g[y][x]
            if c is None: continue
            nx, ny = x + dx, y + sp['down']
            if 0 <= nx < W and 0 <= ny < H: out[ny][nx] = c
    pool = 'bcdefghijlmnopqrstuvwxyBCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
    fixed, res = {}, []
    for y in range(H):
        r = ''
        for x in range(W):
            c = out[y][x]
            if c is None: r += '.'
            elif c in ('a', 'A', 'z'): r += c
            elif c == OUT: r += 'k'
            else:
                if c not in fixed: fixed[c] = pool[len(fixed)]
                r += fixed[c]
        res.append(r)
    pal = {ch: c for c, ch in fixed.items()}
    pal['k'] = OUT
    return res, pal
