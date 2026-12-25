"""The lost pup in the teahouse heroes' look (concept 2026-12-25): a toddler mouse girl hugging an acorn, from one
generated picture (tools/world_src/pup.png, Retro Diffusion RD Lite, 36x36, front view) snapped to the heroes'
palette (outline, skin, mouse-grey ears, cheeks). The other frames are derived here: two walk steps and a worried look.

frames() -> {name: (rows, palette)}  for pup, pup_walk0, pup_walk1, pup_look (all 36x36)
"""
import os
from PIL import Image

W = H = 36
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'world_src', 'pup.png')
OUT, SKIN, CHEEK, WHITE = '3a2420', 'f8dcc6', 'f49aa8', 'ffffff'
EAR, EAR_S, EAR_IN = 'c4bcc8', '9e94a6', 'f2a6b4'                 # the heroes' ears (tools/heroes_tea.py)
BASE = {'391709': OUT, '250c03': OUT, '4f2c1c': OUT, 'fecca5': SKIN, 'f39fa7': CHEEK, 'fcf7f6': WHITE}
EAR_MAP = {'c79368': EAR, 'f39fa7': EAR_IN, '6d432d': EAR_S, '915934': EAR_S, 'af7243': EAR_S, 'a5806f': EAR_S,
           '9d898d': EAR_S, '86675f': EAR_S, 'b98ea1': EAR_S, '6d434d': EAR_S}
LEFT_EAR = {1: 10, 2: 11, 3: 11, 4: 11, 5: 10, 6: 10, 7: 9, 8: 8, 9: 8, 10: 7}          # row -> last ear column
RIGHT_EAR = {1: 25, 2: 24, 3: 24, 4: 24, 5: 24, 6: 25, 7: 26, 8: 27, 9: 27, 10: 28}    # row -> first ear column
ACORN = {'af7243': 'e0a860', '915934': 'c08840'}                  # the nut, lighter than the hair so it reads as an acorn
CAP, CAP_L = '8c8448', 'aaa25e'                              # an olive cap: brown read as a beard under the chin


def _base():
    px = Image.open(SRC).convert('RGBA').load()
    g = [[None] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            r, gg, b, a = px[x, y]
            if a < 128: continue
            c = '%02x%02x%02x' % (r, gg, b)
            ear = (y in LEFT_EAR and x <= LEFT_EAR[y]) or (y in RIGHT_EAR and x >= RIGHT_EAR[y])
            if ear and c in EAR_MAP: c = EAR_MAP[c]
            elif 24 <= y <= 27 and 15 <= x <= 19 and c in ACORN: c = ACORN[c]
            elif 21 <= y <= 22 and 15 <= x <= 20 and c in ACORN: c = CAP_L if (x + y) % 2 else CAP
            else: c = BASE.get(c, c)
            g[y][x] = c
    return g


def _step(g, left):
    """One boot lifted a pixel: its sole row goes, the rows above it stay."""
    cols = range(13, 17) if left else range(19, 23)
    for x in cols: g[35][x] = None
    for x in cols:
        if g[34][x] is not None: g[34][x] = OUT
    return g


def _look(g):
    """Glancing back the way it came, worried: the eye sparkles slide to the left edge, a tear under the left eye."""
    g[15][13] = OUT; g[15][12] = WHITE
    g[15][21] = OUT; g[15][20] = WHITE
    for (x, y, c) in ((11, 17, 'bfe6ff'), (11, 18, '8ac8f0'), (11, 19, '8ac8f0')): g[y][x] = c
    return g


def _rows(g):
    pool = 'abcdefghijlmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
    fixed, res = {}, []
    for y in range(H):
        r = ''
        for x in range(W):
            c = g[y][x]
            if c is None: r += '.'
            elif c == OUT: r += 'k'
            else:
                if c not in fixed: fixed[c] = pool[len(fixed)]
                r += fixed[c]
        res.append(r)
    pal = {ch: c for c, ch in fixed.items()}
    pal['k'] = OUT; pal['.'] = None
    return res, pal


def frames():
    return {'pup': _rows(_base()), 'pup_walk0': _rows(_step(_base(), True)), 'pup_walk1': _rows(_step(_base(), False)),
            'pup_look': _rows(_look(_base()))}
