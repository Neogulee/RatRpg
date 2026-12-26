"""Teahouse heroes (concept revision 2026-12-25, notes/concept.md): the four founders as front-facing 2-head chibi
girls with small headwear and one hand prop each.

The base frame of each hero is a generated 52x52 picture (Retro Diffusion, RD Lite) kept in tools/heroes_tea_src.
Here it is snapped to the game's palette (outline 3a2420, skin, the ear / hair / eye colours MemberLook swaps),
given one shared face (eyes, mouth), and cut to the 40x48 hero canvas. Every other frame (breathing, walk, blink,
happy, hurt, wind-up, strike, cheer, bare head) is derived from that base in code, so frames cannot drift apart.

build(key, pose, mood, bare, step) -> Frame with to_rows() / image()   (same call as heroes48.build)
All coordinates below are in the 52x52 source; OFF[key] is where the 40x48 window starts.

Hair styles (2026-12-26, tools/hero_styles.py): build(..., style=n) starts from heroes_tea_src/styles/<key>_s<n>.png
instead, the same cleaned base frame with only the hair redrawn. styles(key) counts them (0 = the founder herself).
"""
import os
from PIL import Image

W, H = 40, 48
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'heroes_tea_src')

OUT = '3a2420'
SKIN, SKIN_S = 'f8dcc6', 'e8b8a0'
EAR, EAR_S, EAR_IN = 'c4bcc8', '9e94a6', 'f2a6b4'      # MemberLook.Fur[0]
CHEEK, TAIL, TAIL_S, MOUTH = 'f49aa8', 'e8a0ac', 'c8848e', 'b8564e'
WHITE, WHITE_S = 'f4f0e8', 'd8d0c4'
EYE_D, EYE_W = '3a2430', 'ffffff'
BLACKS = ('000000', '010000', '030101', '030100', '0c0706', '000002', '2e180e', '080100', '0a0606', '1c0000',
          '3a0604', '0d0903', '33250e', '473a3a', '060303', '120603')

# hair (light, shade) and iris: the "as drawn" entries of MemberLook.Hair / MemberLook.OwnEyes for each class
HAIR = {'digger': ('9a6240', '6e4028'), 'slinger': ('a8443a', '7a2c26'), 'herbalist': ('f6e6ac', 'd0b078'), 'embermage': ('3a3440', '262230')}
IRIS = {'digger': '9a6a3a', 'slinger': 'a83c48', 'herbalist': '4a7a5a', 'embermage': 'c2662a'}


def _spec_raw(key):
    h1, h2 = HAIR[key]
    if key == 'digger':     # the keeper: chestnut bob, frilled headband, navy dress + apron, a silver tray held like a shield
        return dict(
            off=(5, 2), keep=46, feet=((20, 24), (27, 30)), body=(16, 35),
            base={'955e39': h1, '6c3d25': h2, '522c1a': h2, 'c8bccb': EAR, 'ffd6c0': SKIN, 'f1a7a9': CHEEK, 'fcfcfc': WHITE,
                  'cdcbd1': 'd6d8e0', '8f8e95': '9a9eac', '2f395a': '34406a', 'face5e': 'f2c040', 'de9c2e': 'c8962a', 'fef7d9': WHITE},
            regions=[((0, 0, 51, 15), {'f1a7a9': EAR_IN, '8f8e95': EAR_S}),
                     ((34, 28, 40, 39), {'f1a7a9': TAIL}),
                     ((18, 28, 32, 29), {'f1a7a9': SKIN_S}),
                     ((18, 46, 32, 46), {'f1a7a9': SKIN_S}),
                     ((18, 47, 32, 49), {'6c3d25': '7a4a2e'}),                       # shoes: not the hair colour (MemberLook swaps that)
                     ((17, 38, 34, 42), {'cdcbd1': WHITE_S, '8f8e95': WHITE_S}),
                     ((12, 33, 37, 37), {'c8bccb': 'd6d8e0'})],
            eyes=((18, 22, 'L'), (28, 32, 'R')), eye_y=19,
            eye_clear=((17, 20, 22, 23), (18, 19, 22, 19), (28, 20, 33, 23), (28, 19, 32, 19)),
            mouth=((24, 26), (25, 27), (26, 26)), mouth_clear=((23, 26, 27, 26),),
            sweat=(35, 15),
            prop=(12, 33, 36, 37), atk=(3, -1), windup=(-3, -2), cheer=(0, -4), lean=2,
            bare=[((19, 6, 33, 9), {WHITE: h1, 'f2c040': h1, 'c8962a': h1})],
        )
    if key == 'slinger':    # the delivery girl: auburn twin tails with red ribbons, moss capelet, satchel, a small slingshot
        return dict(
            off=(6, 2), keep=44, feet=((20, 24), (26, 30)), body=(16, 35),
            base={'9d3c31': h1, 'bb5842': h1, '6e2c20': h2, '591a12': h2, '4a0e0a': h2, 'bbaabb': EAR, 'fba5b5': CHEEK,
                  'fddbc3': SKIN, 'e59987': SKIN_S, '95583f': '8a5a3c', '7c9749': '7a9450', '586f3b': '566e3c',
                  'd52937': 'd9475a', '980719': 'a8283a', '680005': 'a8283a', 'fdfefd': WHITE},
            regions=[((0, 0, 51, 17), {'fba5b5': EAR_IN}),
                     ((34, 31, 40, 42), {'fba5b5': TAIL}),
                     ((14, 35, 36, 49), {'6e2c20': '6a4028', '591a12': '6a4028', '4a0e0a': '6a4028'})],
            eyes=((17, 22, 'L'), (28, 33, 'R')), eye_y=20,
            eye_clear=((17, 20, 22, 24), (28, 20, 33, 24)),
            mouth=((24, 26), (25, 27), (26, 27), (27, 26)), mouth_clear=((23, 26, 28, 27),),
            sweat=(36, 15),
            prop=(8, 31, 17, 43), atk=(-1, -2), windup=(1, 0), cheer=(0, -6), lean=0,      # the sling itself: SLING below (drawn after the flip)
            bare=[],
        )
    if key == 'herbalist':  # the tea brewer: long cream hair, a sprout tucked by one ear, sage dress + apron, a small teapot
        return dict(
            off=(6, 2), keep=45, feet=((20, 24), (27, 31)), body=(16, 35),
            base={'fdf2c4': h1, 'ddba8d': h2, 'bf9872': h2, '9e7c58': h2, '815e41': h2, 'd2c6d3': EAR, 'f9b0ad': CHEEK,
                  'c2918c': SKIN_S, 'fddcc4': SKIN, '8cae7f': '86ac78', '6e9161': '6a9060', '517346': '547848', '3d562f': '3e5a32',
                  'fcfdfd': WHITE, 'a35f5a': TAIL_S},
            regions=[((33, 10, 36, 13), {'8cae7f': '88ae7a', '6e9161': '6c9262', '517346': '567a4a', '3d562f': '405c34'}),   # the sprout: its own greens, so a recoloured dress (MemberLook.Outfit) leaves it green
                     ((0, 0, 51, 13), {'f9b0ad': EAR_IN, 'c2918c': EAR_S}),
                     ((10, 37, 18, 41), {'f9b0ad': TAIL}),
                     ((19, 45, 32, 49), {'f9b0ad': SKIN_S, '815e41': '8a5a3c'}),
                     ((20, 29, 31, 36), {'f9b0ad': SKIN_S, 'd2c6d3': WHITE_S}),
                     ((14, 37, 36, 43), {'d2c6d3': WHITE_S})],
            eyes=((18, 22, 'L'), (29, 33, 'R')), eye_y=19,
            eye_clear=((18, 20, 22, 23), (19, 19, 22, 19), (29, 20, 33, 23), (29, 19, 32, 19)),
            mouth=((24, 25), (25, 26), (26, 26), (27, 25)), mouth_clear=((24, 25, 27, 26),),
            sweat=(35, 16),
            prop=(20, 29, 31, 36), atk=(0, -3), windup=(0, 1), cheer=(0, -2), lean=0,
            bare=[((35, 10, 36, 11), {'*': EAR_IN}), ((34, 11, 34, 11), {'*': EAR}), ((34, 12, 34, 12), {'*': h1}),
                  ((35, 12, 36, 12), {'*': EAR}), ((35, 13, 35, 13), {'*': EAR_S})],
        )
    if key == 'embermage':  # the hearth keeper: black hime cut, a tiny witch hat, charcoal capelet with an orange bow, a lantern
        return dict(
            off=(6, 2), keep=45, feet=((20, 24), (27, 31)), body=(16, 36),
            base={'27282a': h2, '444547': h1, '1b1b1b': h2, 'b7b1c0': EAR, 'f8a6ab': CHEEK, 'c898a0': SKIN_S, 'fddec9': SKIN,
                  '626468': '5c5866', 'fbfbfa': WHITE, 'd27030': 'e07c30', 'f59152': 'f6a45a', 'ab4e14': 'b0561e',
                  '835135': '7a4a2a', 'b97144': 'a8683a', 'ffcb97': 'ffd860'},
            regions=[((20, 2, 32, 8), {'444547': '4a4458', '27282a': '343044', '1b1b1b': '343044'}),      # hat
                     ((0, 0, 51, 16), {'f8a6ab': EAR_IN, 'c898a0': EAR_S}),
                     ((36, 35, 42, 45), {'f8a6ab': TAIL, 'c898a0': TAIL_S}),
                     ((19, 45, 32, 45), {'f8a6ab': SKIN_S}),
                     ((6, 36, 13, 43), {'fbfbfa': 'ffd860', 'fddec9': 'fff2c0', '444547': '48444e', '27282a': '36323c'}),   # lantern: its own two greys, so a recoloured dress (MemberLook.Outfit) leaves the iron dark
                     ((14, 36, 16, 43), {'fbfbfa': 'ffd860', 'fddec9': 'fff2c0'}),
                     ((14, 31, 38, 49), {'444547': '46424c', '27282a': '34303a', '1b1b1b': '34303a'})],   # dress, boots
            eyes=((18, 22, 'L'), (29, 33, 'R')), eye_y=20,
            eye_clear=((17, 21, 22, 24), (18, 20, 22, 20), (29, 21, 34, 24), (29, 20, 33, 20)),
            mouth=((24, 26), (25, 27), (26, 27), (27, 26)), mouth_clear=((24, 26, 27, 27),),
            sweat=(35, 16),
            prop=(6, 36, 16, 44), atk=(0, -6), windup=(2, 1), cheer=(0, -5), lean=0,      # x moves are in the picture's own (unflipped) direction; the lantern already touches the frame's edge
            erase=((11, 18, 14, 30),),                       # the generated picture hung the lantern from a hairline pole
            bare=[((22, 2, 32, 6), {'*': None}), ((20, 7, 32, 8), {'*': None})],
        )
    raise KeyError(key)


HEROES = ('digger', 'slinger', 'herbalist', 'embermage')
_base = {}

# The party faces the viewer and the enemies stand to its right. The generated slinger and hearth keeper hold their
# prop in the hand on the left, so their pictures are flipped: the sling and the lantern end up on the enemy side.
MIRRORED = ('slinger', 'embermage')
N = 52


def _mbox(b):
    return (N - 1 - b[2], b[1], N - 1 - b[0], b[3])


def _spec(key):
    sp = _spec_raw(key)
    if key not in MIRRORED: return sp
    m = dict(sp)
    m['off'] = (N - W - sp['off'][0], sp['off'][1])
    f = sp['feet']; m['feet'] = ((N - 1 - f[1][1], N - 1 - f[1][0]), (N - 1 - f[0][1], N - 1 - f[0][0]))
    m['body'] = (N - 1 - sp['body'][1], N - 1 - sp['body'][0])
    m['eyes'] = tuple(sorted((N - 1 - x1, N - 1 - x0, 'L' if side == 'R' else 'R') for (x0, x1, side) in sp['eyes']))
    m['eye_clear'] = tuple(_mbox(b) for b in sp['eye_clear'])
    m['mouth'] = tuple((N - 1 - x, y) for (x, y) in sp['mouth'])
    m['mouth_clear'] = tuple(_mbox(b) for b in sp['mouth_clear'])
    m['prop'] = _mbox(sp['prop'])
    for k in ('atk', 'windup', 'cheer'): m[k] = (-sp[k][0], sp[k][1])
    m['bare'] = [(_mbox(b), mm) for b, mm in sp['bare']]
    return m


WOOD, WOOD_S, BAND, STONE, STONE_S = '9a6238', '6e4428', 'e8d8b8', 'b8bcc8', '8a8e9c'
# the delivery girl's slingshot (frame coordinates after the flip; her hand is at x 32-34, y 35-39): a proper Y fork
# as tall as her arm, drawn by hand because the generator never drew one. Outlined below.
SLING = [(WOOD, ((36, 42), (36, 41), (36, 40), (36, 39), (36, 38), (36, 37),                                 # handle
                 (35, 36), (36, 36), (37, 36), (38, 36),                                                       # the fork's crotch
                 (35, 35), (35, 34), (35, 33), (38, 35), (39, 34), (40, 33))),                                 # near prong, far prong
         (WOOD_S, ((37, 42), (37, 41), (37, 40), (37, 39), (37, 38), (37, 37))),
         ('d9475a', ((35, 32), (41, 32)))]                                                                     # rubber ties on the tips


def _outlined(g, layers):
    """Draw coloured points, then the dark outline in every empty cell next to them."""
    pts = set()
    for col, ps in layers:
        for (x, y) in ps:
            if 0 <= x < N and 0 <= y < N: g[y][x] = col; pts.add((x, y))
    for (x, y) in pts:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < N and 0 <= ny < N and g[ny][nx] is None: g[ny][nx] = OUT


STYLES = os.path.join(SRC, 'styles')


def styles(key):
    """How many looks the hero has: 1 (as drawn) + the redrawn hair styles found (numbered from 1, no gaps)."""
    n = 1
    while os.path.exists(os.path.join(STYLES, '%s_s%d.png' % (key, n))): n += 1
    return n


def _load(key, style=0):
    """The cleaned base frame as a 52x52 grid of hex strings / None (source coordinates, after the flip)."""
    if style:                                                # already clean and flipped: written by tools/hero_styles.py
        if (key, style) not in _base:
            px = Image.open(os.path.join(STYLES, '%s_s%d.png' % (key, style))).convert('RGBA').load()
            _base[(key, style)] = [[('%02x%02x%02x' % px[x, y][:3]) if px[x, y][3] >= 128 else None for x in range(N)] for y in range(N)]
        return [r[:] for r in _base[(key, style)]]
    if key in _base: return [r[:] for r in _base[key]]
    sp = _spec_raw(key)
    im = Image.open(os.path.join(SRC, key + '.png')).convert('RGBA'); px = im.load()
    n = im.size[0]
    g = [[None] * n for _ in range(n)]
    for y in range(n):
        for x in range(n):
            r, gg, b, a = px[x, y]
            if a < 128: continue
            c = '%02x%02x%02x' % (r, gg, b)
            if c in BLACKS: g[y][x] = OUT; continue
            to = None
            for (x0, y0, x1, y1), m in sp['regions']:
                if x0 <= x <= x1 and y0 <= y <= y1 and c in m: to = m[c]; break
            g[y][x] = to if to is not None else sp['base'].get(c, c)
    for (x0, y0, x1, y1) in sp.get('erase', ()):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = None
    for col, pts in sp.get('draw', ()):
        for (x, y) in pts: g[y][x] = col
    if key in MIRRORED: g = [r[::-1] for r in g]
    if key == 'slinger': _outlined(g, SLING)
    _base[key] = g
    return [r[:] for r in g]


def _rect(g, box, c, only=None):
    x0, y0, x1, y1 = box
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if only is None or g[y][x] in only: g[y][x] = c


def _eye(g, x0, x1, y0, side, iris, mood):
    xs = list(range(x0, x1 + 1)); n = len(xs)
    scl = x0 if side == 'L' else x1
    if mood == 'open':                                      # a big dark eye: lash, one highlight, the iris colour along the bottom
        for x in xs[1:-1]: g[y0][x] = OUT
        g[y0 + 1][xs[0]] = OUT; g[y0 + 1][xs[-1]] = OUT
        for x in xs[1:-1]: g[y0 + 1][x] = EYE_D
        g[y0 + 1][xs[1]] = EYE_W
        for y in (y0 + 2, y0 + 3):
            for x in xs: g[y][x] = EYE_W if x == scl else EYE_D
        for x in xs[1:-1]: g[y0 + 4][x] = iris
    elif mood == 'blink':                                   # shut for a moment: a soft downward curve
        for x in xs[1:-1]: g[y0 + 3][x] = OUT
        g[y0 + 2][xs[0]] = OUT; g[y0 + 2][xs[-1]] = OUT
    elif mood == 'happy':                                   # ^ ^, two pixels thick so it reads at 1x
        for x in xs[1:-1]: g[y0 + 1][x] = OUT; g[y0 + 2][x] = OUT
        for x in (xs[0], xs[-1]): g[y0 + 2][x] = OUT; g[y0 + 3][x] = OUT
        for x in xs[2:-2]: g[y0 + 2][x] = SKIN
    elif mood == 'hurt':                                    # > <
        pts = ((0, 0), (1, 1), (2, 1), (3, 2), (4, 2), (1, 3), (2, 3), (0, 4)) if side == 'L' else ((4, 0), (3, 1), (2, 1), (1, 2), (0, 2), (3, 3), (2, 3), (4, 4))
        ox = x0 + (n - 5 if side == 'R' else 0)
        for dx, dy in pts: g[y0 + dy][ox + dx] = OUT


def _face(g, key, sp, mood, mouth):
    for box in sp['eye_clear']: _rect(g, box, SKIN)
    for (x0, x1, side) in sp['eyes']: _eye(g, x0, x1, sp['eye_y'], side, IRIS[key], mood)
    for box in sp['mouth_clear']: _rect(g, box, SKIN)
    pts = sp['mouth']
    if mouth == 'open':                                     # a small "o": calling out while striking, or startled
        mx = sum(p[0] for p in pts) // len(pts); my = min(p[1] for p in pts)
        for x in (mx, mx + 1):
            for y in (my, my + 1): g[y][x] = MOUTH
    elif mouth == 'frown':
        top = min(p[1] for p in pts); bot = max(p[1] for p in pts)
        for (x, y) in pts: g[top + bot - y][x] = MOUTH
    else:
        for (x, y) in pts: g[y][x] = MOUTH
        if mouth == 'grin':                                 # happy: the smile opens
            lo = max(p[1] for p in pts)
            for (x, y) in pts:
                if y == lo: g[y - 1][x] = 'e88080'


def _move_block(g, box, dx, dy, body):
    """Move everything inside box by (dx, dy). Cells it leaves are refilled from the row below when they are over the
    body (columns body[0]..body[1]), else they become empty."""
    x0, y0, x1, y1 = box
    n = len(g)
    cut = {(x, y): g[y][x] for y in range(y0, y1 + 1) for x in range(x0, x1 + 1) if g[y][x] is not None and g[y][x] not in (TAIL, TAIL_S)}
    for (x, y) in cut: g[y][x] = None
    for y in range(y1, y0 - 1, -1):
        for x in range(x0, x1 + 1):
            if (x, y) in cut and body[0] <= x <= body[1] and y + 1 < n and g[y + 1][x] is not None and (x, y + 1) not in cut:
                g[y][x] = g[y + 1][x]
    for (x, y), c in cut.items():
        nx, ny = x + dx, y + dy
        if 0 <= nx < n and 0 <= ny < n: g[ny][nx] = c


def _shift_upper(g, keep, dx, dy):
    """Move everything above row keep by (dx, dy); the legs and feet stay planted."""
    n = len(g)
    old = [r[:] for r in g]
    for y in range(keep):
        for x in range(n): g[y][x] = None
    for y in range(keep):
        for x in range(n):
            c = old[y][x]
            if c is None: continue
            nx, ny = x + dx, y + dy
            if 0 <= nx < n and 0 <= ny < n and (ny < keep or dy > 0): g[ny][nx] = c


def _lift_foot(g, keep, cols):
    n = len(g)
    for x in range(cols[0], cols[1] + 1):
        for y in range(keep, n - 1): g[y][x] = g[y + 1][x]
        g[n - 1][x] = None


_ref = [None]                                                # the founder's frame at the same step, while a style is being built


def _free(g, x, y, c):
    """Draw in an empty cell. For a hair style "empty" is read from the founder's frame, so what a strike throws lands
    on the same cells whatever the hair (the lit_ overlays are the founder's)."""
    if 0 <= x < N and 0 <= y < N and (_ref[0] or g)[y][x] is None: g[y][x] = c


def _strike(g, key, sp, lean):
    """What the strike throws at the enemies (to the right), drawn only in empty cells so it never covers her."""
    x0, y0, x1, y1 = sp['prop']
    dx, dy = sp['atk']
    rx, ry = x1 + dx + lean, (y0 + y1) // 2 + dy                      # the prop's leading edge after the move
    lx = x0 + dx + lean
    spark, pale, flame, ember = 'fff2b0', 'ffffff', 'ffd860', 'ff9a40'
    if key == 'digger':                                               # tray bash: speed lines behind the rim, a star where it lands
        for (ax, ay) in ((-2, -1), (-3, -1), (-4, -1), (-2, 1), (-3, 1)): _free(g, lx + ax, ry + ay, pale)
        for (ax, ay) in ((2, 0), (3, 0), (1, 0), (2, -1), (2, 1), (2, -2), (2, 2), (1, -1), (3, 1), (1, 1), (3, -1)): _free(g, rx + ax, ry + ay, spark)
    elif key == 'slinger':                                            # the stone is away: out past the fork, a streak behind it
        for (x, y, c) in ((44, 31, STONE), (45, 31, STONE), (44, 32, STONE_S), (45, 32, STONE), (44, 30, OUT), (45, 30, OUT), (43, 31, OUT), (43, 32, OUT),
                          (44, 33, OUT), (45, 33, OUT), (41, 28, pale), (42, 29, pale), (39, 30, BAND), (38, 31, BAND), (40, 29, BAND)):
            _free(g, x, y, c)
    elif key == 'herbalist':                                          # the pot is lifted: green sparkles of healing either side of her
        for (cx, cy) in ((10, 37), (41, 35), (39, 41)):
            for (ax, ay) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)): _free(g, cx + ax, cy + ay, 'a8e890' if (ax, ay) != (0, 0) else pale)
    elif key == 'embermage':                                          # the lantern is thrust up: a gout of fire leaps from it toward the enemies
        for (x, y, c) in ((41, 29, flame), (42, 29, flame), (43, 29, ember), (42, 28, pale), (43, 28, flame), (44, 28, ember), (43, 27, flame), (44, 27, flame),
                          (45, 27, ember), (44, 26, flame), (45, 26, ember), (45, 25, ember), (41, 28, ember), (43, 25, ember), (40, 27, ember)):
            _free(g, x, y, c)


def _pull(g, sp):
    """The sling drawn back: the band stretched from the fork tips to a stone pinched just under her chin."""
    for (x, y) in ((35, 33), (34, 32), (40, 33), (39, 33), (38, 33), (37, 32), (36, 32)): _free(g, x - 1, y, BAND)
    for (x, y, c) in ((33, 31, STONE), (34, 31, STONE_S)): _free(g, x, y, c)


class Frame:
    def __init__(self, g, off):
        self.g = [row[off[0]:off[0] + W] for row in g[off[1]:off[1] + H]]

    def to_rows(self):
        """-> (rows, palette char->hex). Transparent is '.', the outline is always 'k'."""
        chars = 'abcdefghijlmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'
        pal, rev = {'.': None, 'k': OUT}, {OUT: 'k'}
        rows = []
        for y in range(H):
            r = ''
            for x in range(W):
                c = self.g[y][x]
                if c is None: r += '.'; continue
                if c not in rev:
                    ch = next(ch for ch in chars if ch not in pal)
                    rev[c] = ch; pal[ch] = c
                r += rev[c]
            rows.append(r)
        return rows, pal

    def image(self, scale=1):
        im = Image.new('RGBA', (W * scale, H * scale), (0, 0, 0, 0))
        for y in range(H):
            for x in range(W):
                c = self.g[y][x]
                if c: im.paste(tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,), (x * scale, y * scale, (x + 1) * scale, (y + 1) * scale))
        return im


def build(key, pose='idle', mood='open', bare=False, step=None, style=0):
    """pose: idle | breathe | windup | atk | cheer | sit. mood: open | blink | happy | hurt. bare: no job headwear (a cosmetic
    hat is worn instead). step: walk frame 0-3 (left foot up / both down / right foot up / both down).
    style: 0 the founder, 1.. a redrawn hair style (see styles())."""
    g, (ox, oy) = _grid(key, pose, mood, bare, step, style), _spec(key)['off']
    fr = Frame(g, (ox, oy))
    if style:                                                # wider hair leaning into a strike can leave the 40px frame: close the cut with outline
        for y in range(H):
            for x, out in ((0, ox - 1), (W - 1, ox + W)):
                if 0 <= out < N and g[oy + y][out] is not None and fr.g[y][x] not in (None, OUT): fr.g[y][x] = OUT
    return fr


def _grid(key, pose, mood, bare, step, style, fx=True):
    sp = _spec(key)
    g = _load(key, style)
    _ref[0] = _grid(key, pose, mood, bare, step, 0, fx=False) if (style and fx) else None
    if bare:
        for box, m in sp['bare']:
            x0, y0, x1, y1 = box
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    c = g[y][x]
                    if c is None: continue
                    if '*' in m: g[y][x] = m['*']
                    elif c in m: g[y][x] = m[c]
    eyes = 'happy' if pose == 'cheer' else ('blink' if pose == 'sit' and mood == 'open' else mood)
    mouth = 'open' if pose == 'atk' else ('frown' if mood == 'hurt' else ('grin' if eyes == 'happy' else 'smile'))
    _face(g, key, sp, eyes, mouth)
    if mood == 'hurt':
        x, y = sp['sweat']
        for (dx, dy, c) in ((0, 0, EYE_W), (0, 1, '8ac8f0'), (1, 1, '8ac8f0'), (0, 2, '8ac8f0'), (1, 2, '8ac8f0')): g[y + dy][x + dx] = c
    if pose in ('atk', 'windup', 'cheer') and sp.get('prop'):
        dx, dy = sp[pose]
        _move_block(g, sp['prop'], dx, dy, sp['body'])
        if key == 'digger':                                           # the tail runs behind the tray's rim: close the gap it leaves
            for y in range(33, 38):
                if g[y][37] is None or g[y][37] == OUT: g[y][37] = TAIL
                for x in (36, 38):
                    if g[y][x] is None: g[y][x] = OUT
    lean = sp.get('lean', 1)
    if pose == 'atk':
        if lean: _shift_upper(g, sp['keep'], lean, 0)                 # leans into the strike, toward the enemies
        if fx: _strike(g, key, sp, lean)
    if pose == 'windup':                                              # gathering: the body settles a pixel and leans back
        _shift_upper(g, sp['keep'], -1 if lean else 0, 1)
        if key == 'slinger' and fx: _pull(g, sp)
    _ref[0] = None
    if pose == 'breathe': _shift_upper(g, sp['keep'], 0, 1)           # breathing out
    if pose == 'sit':                                                 # resting: sunk down onto her heels, the shoes peeking out
        _shift_upper(g, sp['keep'], 0, 3)
    if step == 0: _lift_foot(g, sp['keep'], sp['feet'][0])
    if step == 2: _lift_foot(g, sp['keep'], sp['feet'][1])
    return g


if __name__ == '__main__':
    import sys
    out = sys.argv[1] if len(sys.argv) > 1 else 'heroes_tea_sheet.png'
    frames = [('idle', 'open', False, None), ('breathe', 'open', False, None), ('idle', 'blink', False, None), ('idle', 'happy', False, None),
              ('idle', 'hurt', False, None), ('windup', 'open', False, None), ('atk', 'open', False, None), ('cheer', 'happy', False, None),
              ('idle', 'open', False, 0), ('idle', 'open', False, 2), ('sit', 'open', False, None), ('idle', 'open', True, None)]
    s = 4
    sheet = Image.new('RGBA', ((W + 4) * s * len(frames), (H + 4) * s * len(HEROES)), (236, 238, 242, 255))
    for j, k in enumerate(HEROES):
        for i, (pose, mood, bare, step) in enumerate(frames):
            im = build(k, pose, mood, bare, step).image(s)
            sheet.alpha_composite(im, (i * (W + 4) * s + 2 * s, j * (H + 4) * s + 2 * s))
    sheet.save(out)
