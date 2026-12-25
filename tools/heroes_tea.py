"""Teahouse heroes (concept revision 2026-12-25, notes/concept.md): the four founders as front-facing 2-head chibi
girls with small headwear and one hand prop each.

The base frame of each hero is a generated 52x52 picture (Retro Diffusion, RD Lite) kept in tools/heroes_tea_src.
Here it is snapped to the game's palette (outline 3a2420, skin, the ear / hair / eye colours MemberLook swaps),
given one shared face (eyes, mouth), and cut to the 40x48 hero canvas. Every other frame (breathing, walk, blink,
happy, hurt, wind-up, strike, cheer, bare head) is derived from that base in code, so frames cannot drift apart.

build(key, pose, mood, bare, step) -> Frame with to_rows() / image()   (same call as heroes48.build)
All coordinates below are in the 52x52 source; OFF[key] is where the 40x48 window starts.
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


def _spec(key):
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
            prop=(12, 33, 37, 37), atk=(3, -1), windup=(-2, 0), cheer=(0, -4),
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
            draw=[('8a5a34', ((13, 29), (13, 30), (17, 30), (14, 31), (16, 31), (15, 32), (15, 33), (15, 34), (15, 35))),
                  ('6e4428', ((14, 32), (16, 32)))],
            prop=(13, 29, 17, 35), atk=(1, -3), windup=(-1, 1), cheer=(0, -4),
            bare=[],
        )
    if key == 'herbalist':  # the tea brewer: long cream hair, a sprout tucked by one ear, sage dress + apron, a small teapot
        return dict(
            off=(6, 2), keep=45, feet=((20, 24), (27, 31)), body=(16, 35),
            base={'fdf2c4': h1, 'ddba8d': h2, 'bf9872': h2, '9e7c58': h2, '815e41': h2, 'd2c6d3': EAR, 'f9b0ad': CHEEK,
                  'c2918c': SKIN_S, 'fddcc4': SKIN, '8cae7f': '86ac78', '6e9161': '6a9060', '517346': '547848', '3d562f': '3e5a32',
                  'fcfdfd': WHITE, 'a35f5a': TAIL_S},
            regions=[((0, 0, 51, 13), {'f9b0ad': EAR_IN, 'c2918c': EAR_S}),
                     ((10, 37, 18, 41), {'f9b0ad': TAIL}),
                     ((19, 45, 32, 49), {'f9b0ad': SKIN_S, '815e41': '8a5a3c'}),
                     ((20, 29, 31, 36), {'f9b0ad': SKIN_S, 'd2c6d3': WHITE_S}),
                     ((14, 37, 36, 43), {'d2c6d3': WHITE_S})],
            eyes=((18, 22, 'L'), (29, 33, 'R')), eye_y=19,
            eye_clear=((18, 20, 22, 23), (19, 19, 22, 19), (29, 20, 33, 23), (29, 19, 32, 19)),
            mouth=((24, 25), (25, 26), (26, 26), (27, 25)), mouth_clear=((24, 25, 27, 26),),
            sweat=(35, 16),
            prop=(20, 29, 31, 36), atk=(0, -2), windup=(0, 1), cheer=(0, -2),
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
                     ((6, 36, 16, 43), {'fbfbfa': 'ffd860', 'fddec9': 'fff2c0', '444547': '46424c', '27282a': '34303a'}),   # lantern
                     ((14, 31, 38, 49), {'444547': '46424c', '27282a': '34303a', '1b1b1b': '34303a'})],   # dress, boots
            eyes=((18, 22, 'L'), (29, 33, 'R')), eye_y=20,
            eye_clear=((17, 21, 22, 24), (18, 20, 22, 20), (29, 21, 34, 24), (29, 20, 33, 20)),
            mouth=((24, 26), (25, 27), (26, 27), (27, 26)), mouth_clear=((24, 26, 27, 27),),
            sweat=(35, 16),
            prop=(6, 36, 16, 44), atk=(2, -4), windup=(-1, 1), cheer=(0, -5),
            erase=((11, 18, 14, 30),),                       # the generated picture hung the lantern from a hairline pole
            bare=[((22, 2, 32, 6), {'*': None}), ((20, 7, 32, 8), {'*': None})],
        )
    raise KeyError(key)


HEROES = ('digger', 'slinger', 'herbalist', 'embermage')
_base = {}


def _load(key):
    """The cleaned base frame as a 52x52 grid of hex strings / None (source coordinates)."""
    if key in _base: return [r[:] for r in _base[key]]
    sp = _spec(key)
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
    cut = {(x, y): g[y][x] for y in range(y0, y1 + 1) for x in range(x0, x1 + 1) if g[y][x] is not None}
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


def build(key, pose='idle', mood='open', bare=False, step=None):
    """pose: idle | breathe | windup | atk | cheer. mood: open | blink | happy | hurt. bare: no job headwear (a cosmetic
    hat is worn instead). step: walk frame 0-3 (left foot up / both down / right foot up / both down)."""
    sp = _spec(key)
    g = _load(key)
    if bare:
        for box, m in sp['bare']:
            x0, y0, x1, y1 = box
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1):
                    c = g[y][x]
                    if c is None: continue
                    if '*' in m: g[y][x] = m['*']
                    elif c in m: g[y][x] = m[c]
    eyes = 'happy' if pose == 'cheer' else mood
    mouth = 'open' if pose == 'atk' else ('frown' if mood == 'hurt' else ('grin' if eyes == 'happy' else 'smile'))
    _face(g, key, sp, eyes, mouth)
    if mood == 'hurt':
        x, y = sp['sweat']
        for (dx, dy, c) in ((0, 0, EYE_W), (0, 1, '8ac8f0'), (1, 1, '8ac8f0'), (0, 2, '8ac8f0'), (1, 2, '8ac8f0')): g[y + dy][x + dx] = c
    if pose in ('atk', 'windup', 'cheer') and sp.get('prop'):
        dx, dy = sp[pose]
        _move_block(g, sp['prop'], dx, dy, sp['body'])
    if pose == 'atk': _shift_upper(g, sp['keep'], 1, 0)               # leans into the strike
    if pose in ('breathe', 'windup'): _shift_upper(g, sp['keep'], 0, 1)   # breathing out / gathering: the body settles a pixel
    if step == 0: _lift_foot(g, sp['keep'], sp['feet'][0])
    if step == 2: _lift_foot(g, sp['keep'], sp['feet'][1])
    return Frame(g, sp['off'])


if __name__ == '__main__':
    import sys
    out = sys.argv[1] if len(sys.argv) > 1 else 'heroes_tea_sheet.png'
    frames = [('idle', 'open', False, None), ('breathe', 'open', False, None), ('idle', 'blink', False, None), ('idle', 'happy', False, None),
              ('idle', 'hurt', False, None), ('windup', 'open', False, None), ('atk', 'open', False, None), ('cheer', 'happy', False, None),
              ('idle', 'open', False, 0), ('idle', 'open', False, 2), ('idle', 'open', True, None)]
    s = 4
    sheet = Image.new('RGBA', ((W + 4) * s * len(frames), (H + 4) * s * len(HEROES)), (236, 238, 242, 255))
    for j, k in enumerate(HEROES):
        for i, (pose, mood, bare, step) in enumerate(frames):
            im = build(k, pose, mood, bare, step).image(s)
            sheet.alpha_composite(im, (i * (W + 4) * s + 2 * s, j * (H + 4) * s + 2 * s))
    sheet.save(out)
