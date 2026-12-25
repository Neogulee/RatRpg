"""Enemy species redrawn from generated pictures (teahouse concept, notes/concept.md): a species listed in SPECIES
replaces its shared tools/enemies36.py body shape. The picture (tools/enemies_src/<key>.png, Retro Diffusion RD Lite,
40x36, facing left) is snapped to the game's outline and its body colours become the letters a (body) / A (body shade)
/ z (detail), so art.py paints them with the species colours and the "@lap" re-tint keeps working. Everything else in
the picture (face, belly, clothes, props) keeps its own colour. The attack frame is derived here.

Two ways to say which colours are the body:
  * by hand, as the first two species do: main=(..), dark=(..), detail=(..) list the picture's exact colours;
  * by family (the default): the body is every colour near the hue of `body` (or of the picture's most common colour),
    lighter ones a, darker ones A. `main` / `dark` / `keep` name exceptions, `tol` widens or narrows the family.
The species colours art.py uses (ENEMIES) come from colours(key): the most common a and A colour of the picture.

rows(key, pose) -> (rows, fixed palette)   (same shape as enemies36.shape_rows)
colours(key)    -> (body, body shade, detail) hex, or None to keep art.py's own
python3 tools/enemies_gen.py <out.png> [key ...]   debug sheet: picture | idle | attack | laps, and the role of each colour
"""
import colorsys
import os
from PIL import Image

W, H = 40, 36
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'enemies_src')
OUT = '3a2420'
CHEEK, WHITE, RED = 'f49aa8', 'ffffff', 'd9475a'
FACES_RIGHT = ('sparrow', 'sewer_croc', 'snake')     # Game/SpriteFactory.FacesRight mirrors these, so their art must face right

SPECIES = {
    # ---- sunny meadow
    'slug': dict(main=('d4a321',), dark=('7e6922', 'a1791d', 'ba9021'), detail=('f1cc76', 'fff2b8'),
                 fixed={'ed8a7d': 'f49aa8', 'fcfdfa': 'ffffff', '663c19': OUT},
                 down=5, lunge=3,
                 atk=[((7, 22, 9, 22), OUT), ((7, 23, 9, 23), 'd9475a')]),                      # the pout opens
    'sparrow': dict(main=('c36c30', 'df9054'), dark=('8e4725', '743923', 'a9582f'), detail=('ffe5b1',),
                    fixed={'ebba85': 'e8c8a0', 'f17517': 'f08a3a', 'c6541b': 'c0602a', 'ef8380': 'f49aa8', 'fcfcf9': 'ffffff', '581a07': OUT},
                    down=3, lunge=3,
                    atk=[((11, 14, 14, 15), 'b0322e'), ((11, 16, 13, 16), 'c0602a')]),          # the beak opens to peck
    'beetle': dict(fx='snap'),
    'hopper': dict(fx='punch', keep=('fef69d',)),
    'toad_chief': dict(fx='tongue'),
    'gold_beetle': dict(fx='startle', keep=('feeeb9', 'eec291', 'd79d63')),
    # ---- mushroom forest
    'shroomling': dict(fx='spores', keep=('eabda9', 'e69393', 'ae6e67')),
    'spider': dict(fx='bite'),
    'mole_bandit': dict(fx='swipe', only=True, main=('9f8373', 'cfb094'), dark=('765d52',), ink={'131931': '2f3a66', '100b1e': '1e2748'}),
    'puffball': dict(fx='spores', float=1),
    'spider_queen': dict(fx='venom', keep=('f48195', 'fabbd1')),
    'gold_shroom': dict(fx='startle', keep=('fef6cf', 'efcb92', 'cc9d5d')),
    # ---- sewer
    'roach': dict(fx='snap', keep=('c19769', '956e49')),
    'sludge': dict(fx='blob'),
    'trap_golem': dict(fx='punch', ink={'3c3d42': 'A'}),
    'piranha': dict(fx='bite'),
    'sewer_croc': dict(fx='splash', ink={'144339': 'A', '162a18': 'A'}),
    'gold_fish': dict(fx='startle'),
    # ---- cat castle
    'cat_soldier': dict(fx='swipe', only=True, main=('fab269', 'ffcd89'), dark=('e69152', 'c77846'), ink={'293343': '2c4058'}),
    'cat_archer': dict(fx='arrow', ink={'35363a': 'A'}),
    'furball': dict(fx='blob'),
    'empty_armor': dict(fx='punch', only=True, main=('818c9b', 'b1b3b5', '627186'), dark=('454655', '585c6a', '333950')),
    'cat_captain': dict(fx='slash', only=True, main=('fbfdfd',), dark=('c0c4c8', '9d9fa5')),
    'lucky_cat': dict(fx='startle'),
    # ---- owl tower
    'bat': dict(fx='bite', float=3, ink={'402842': 'A', '1c1b3b': 'A'}),
    'snake': dict(fx='bite', keep=('e3c273', 'd0a658')),
    'owl_sage': dict(fx='orb', keep=('f3c399', 'f18930', '973d08')),
    'wisp': dict(fx='embers', float=2, only=True, main=('cef6ef', 'b6eaf6'), dark=('93cef1', '75b6de')),
    'great_owl': dict(fx='gust', only=True, main=('d6b899',), dark=('bb9b80', '9a7a64', '725648', '4d2d1d')),
    'gold_bat': dict(fx='startle', float=3),
}


def _hls(c):
    return colorsys.rgb_to_hls(*(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)))


def _counts(key):
    px = Image.open(os.path.join(SRC, SPECIES[key].get('src', key) + '.png')).convert('RGBA').load()
    n = {}
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a >= 128 and (max(r, g, b) >= 70 or '%02x%02x%02x' % (r, g, b) in SPECIES[key].get('ink', {})):
                c = '%02x%02x%02x' % (r, g, b); n[c] = n.get(c, 0) + 1
    return n


def _darks(key):
    px = Image.open(os.path.join(SRC, SPECIES[key].get('src', key) + '.png')).convert('RGBA').load()
    n = {}
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a >= 128 and max(r, g, b) < 70:
                c = '%02x%02x%02x' % (r, g, b); n[c] = n.get(c, 0) + 1
    return n


_ROLES = {}


def only_of(sp): return sp.get('only', False)


def roles(key):
    """colour of the picture -> 'a' / 'A' / 'z' / OUT / a fixed colour"""
    if key in _ROLES: return _ROLES[key]
    sp, n = SPECIES[key], _counts(key)
    out = {}
    if 'fx' not in sp:                                           # by hand (the first two species)
        for c in n:
            out[c] = 'a' if c in sp['main'] else 'A' if c in sp['dark'] else 'z' if c in sp['detail'] else sp['fixed'].get(c, c)
        _ROLES[key] = out
        return out
    seed = sp.get('body') or (sp['main'][0] if only_of(sp) else max(n, key=lambda c: n[c]))
    h0, l0, s0 = _hls(seed)
    tol, split, only = sp.get('tol', 0.07), sp.get('split', 0.07), sp.get('only', False)
    for c in n:
        h, l, s = _hls(c)
        if s0 >= 0.15:
            fam = abs(((h - h0 + 0.5) % 1.0) - 0.5) <= tol and s >= 0.12 and 0.16 <= l <= 0.93 and l <= l0 + sp.get('pale', 0.24)
        else:                                                    # a white / grey body: the greys, not the eye sparkle
            fam = s < 0.22 and 0.2 <= l <= max(0.93, l0)
        if c in sp.get('keep', ()) or only: fam = False
        if c in sp.get('ink', {}): out[c] = sp['ink'][c]         # a dark colour of the picture that is not its outline
        elif c in sp.get('main', ()): out[c] = 'a'
        elif c in sp.get('dark', ()): out[c] = 'A'
        elif c in sp.get('detail', ()): out[c] = 'z'
        elif c in sp.get('fixed', {}): out[c] = sp['fixed'][c]
        elif fam: out[c] = 'a' if l >= l0 - split else 'A'
        elif l < 0.2 and s > 0.2: out[c] = OUT                   # the generator's brown line next to its black one
        elif h > 0.9 or h < 0.04:                                # blush pink -> the game's cheek pink
            out[c] = CHEEK if (0.55 < l < 0.85 and s > 0.4 and n[c] <= 14) else c
        elif l > 0.96: out[c] = WHITE
        else: out[c] = c
    _ROLES[key] = out
    return out


def colours(key):
    sp = SPECIES[key]
    if 'col' in sp: return sp['col']
    if 'fx' not in sp: return None                               # the hand-mapped pair keeps art.py's colours
    r, n = roles(key), _counts(key)
    def top(role):
        cs = [c for c in n if r[c] == role]
        return max(cs, key=lambda c: n[c]) if cs else None
    a, A, z = top('a'), top('A'), top('z')
    if A is None:                                               # a one-tone body still needs its shade for the laps
        h, l, s = _hls(a); A = '%02x%02x%02x' % tuple(int(round(v * 255)) for v in colorsys.hls_to_rgb(h, l * .72, s))
    return a, A, z


def _grid(key):
    sp, r = SPECIES[key], roles(key)
    px = Image.open(os.path.join(SRC, sp.get('src', key) + '.png')).convert('RGBA').load()
    g = [[None] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            rr, gg, b, a = px[x, y]
            if a < 128: continue
            c = '%02x%02x%02x' % (rr, gg, b)
            g[y][x] = r[c] if c in r else OUT
    for (x, y) in sp.get('erase', ()): g[y][x] = None
    for (x0, y0, x1, y1), c in sp.get('paint', ()):               # hand fixes on the idle picture
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = c
    return g


def _bbox(g):
    xs = [x for y in range(H) for x in range(W) if g[y][x] is not None]
    ys = [y for y in range(H) for x in range(W) if g[y][x] is not None]
    return min(xs), min(ys), max(xs), max(ys)


def _put(g, x, y, c, over=False):
    if 0 <= x < W and 0 <= y < H and (over or g[y][x] is None): g[y][x] = c


def _line(g, x0, y0, x1, y1, c, over=False):
    n = int(max(abs(x1 - x0), abs(y1 - y0))) or 1
    for i in range(n + 1): _put(g, int(round(x0 + (x1 - x0) * i / n)), int(round(y0 + (y1 - y0) * i / n)), c, over)


def _front(g, y0, y1):
    """Leftmost drawn pixel between two rows: where the creature's face meets the party."""
    best = (W, (y0 + y1) // 2)
    for y in range(max(0, y0), min(H, y1 + 1)):
        for x in range(W):
            if g[y][x] is not None:
                if x < best[0]: best = (x, y)
                break
    return best


def _lean(g, k):
    """Shear toward the party: the top of the body k pixels forward, the feet where they were."""
    x0, y0, x1, y1 = _bbox(g)
    hgt = max(1, y1 - y0)
    while k > 0:                                                  # never push a pixel off the canvas
        if all(x - int(round(k * (y1 - y) / hgt)) >= 0 for y in range(H) for x in range(W) if g[y][x] is not None): break
        k -= 1
    out = [[None] * W for _ in range(H)]
    for y in range(H):
        d = int(round(k * (y1 - y) / hgt)) if y <= y1 else 0
        for x in range(W):
            if g[y][x] is not None: out[y][x - d] = g[y][x]
    return out


def _stretch(g, n):
    """Reach toward the party: n columns of the rear half are doubled, the face slides forward intact."""
    x0, y0, x1, y1 = _bbox(g)
    n = min(n, x0)
    if n <= 0: return g
    wid = x1 - x0
    dup = set(x0 + int(round(wid * (0.55 + 0.3 * i / max(1, n - 1)))) for i in range(n)) if n > 1 else {x0 + int(wid * 0.7)}
    cols = []
    for x in range(x0, x1 + 1):
        cols.append(x)
        if x in dup: cols.append(x)
    out = [[None] * W for _ in range(H)]
    start = x1 - len(cols) + 1
    for i, sx in enumerate(cols):
        if 0 <= start + i < W:
            for y in range(H): out[y][start + i] = g[y][sx]
    return out


RANGED = ('tongue', 'venom', 'spores', 'splash', 'gust', 'arrow', 'orb', 'embers', 'blob')   # these throw something: the body rocks back


def _squash(g, n):
    """Crouch into the pounce: n rows of the lower body are dropped and everything above them comes down."""
    x0, y0, x1, y1 = _bbox(g)
    hgt = y1 - y0
    drop = sorted(set(y0 + int(round(hgt * f)) for f in (0.72, 0.86)[:n]))
    keep = [y for y in range(y0, y1 + 1) if y not in drop]
    out = [[None] * W for _ in range(H)]
    for i, y in enumerate(reversed(keep)):
        out[y1 - i] = g[y][:]
    for y in range(y1 + 1, H): out[y] = g[y][:]
    return out


def _recoil(g, n):
    """Rock back to throw: the whole body n pixels away from the party (as far as the canvas allows)."""
    x0, y0, x1, y1 = _bbox(g)
    n = min(n, W - 1 - x1)
    if n <= 0: return g
    return [[None] * n + r[:W - n] for r in g]


def _fx(g, kind, sp):
    """The strike itself, drawn in the free space in front of the creature (and never over it unless it says so)."""
    x0, y0, x1, y1 = _bbox(g)
    mid = (y0 + y1) // 2
    fx, fy = sp.get('at') or _front(g, mid - 2, y1 - 4)
    spark, pale = 'fff2b0', 'ffffff'
    if kind == 'snap':                                            # mandibles click shut: two arcs and a spark between them
        for i in range(4):
            _put(g, fx - 1 - i, fy - 4 + i // 2, OUT); _put(g, fx - 1 - i, fy + 4 - i // 2, OUT)
        for (dx, dy) in ((-3, 0), (-4, 0), (-5, 0), (-4, -1), (-4, 1), (-6, 0), (-4, -2), (-4, 2)): _put(g, fx + dx, fy + dy, spark)
    elif kind == 'bite':                                          # fangs flash
        for i in range(4): _put(g, fx - 1 - i, fy - 3 + i // 2, pale); _put(g, fx - 1 - i, fy + 3 - i // 2, pale)
        for (dx, dy) in ((-3, 0), (-4, 0), (-5, 0), (-4, -1), (-4, 1)): _put(g, fx + dx, fy + dy, spark)
    elif kind == 'swipe' or kind == 'slash':                      # a weapon arc; the captain's is a wide double one
        n = 11 if kind == 'slash' else 8
        for i in range(n):
            t = i / (n - 1)
            _put(g, fx - 1 - int(round(3 * (1 - (2 * t - 1) ** 2))), fy - n // 2 + i, pale)
            if 0.2 < t < 0.8: _put(g, fx - 2 - int(round(3 * (1 - (2 * t - 1) ** 2))), fy - n // 2 + i, pale)      # thicker in the middle
            if kind == 'slash': _put(g, fx - 4 - int(round(4 * (1 - (2 * t - 1) ** 2))), fy - n // 2 + i, 'e8e8f0' if i % 2 else pale)
    elif kind == 'punch':                                         # impact star
        for (dx, dy) in ((-3, 0), (-4, 0), (-5, 0), (-2, 0), (-6, 0), (-4, -1), (-4, 1), (-4, -2), (-4, 2), (-4, -3), (-4, 3), (-2, -2), (-6, -2), (-2, 2), (-6, 2)): _put(g, fx + dx, fy + dy, spark)
        if 0 <= fx - 4 and g[fy][fx - 4] == spark: g[fy][fx - 4] = pale
    elif kind == 'blob':                                          # flung droplets of itself
        for (dx, dy) in ((-2, -3), (-4, -1), (-3, 3), (-6, -4), (-7, 1)):
            for (ax, ay, c) in ((0, 0, 'a'), (1, 0, 'a'), (0, 1, 'A'), (1, 1, 'A')): _put(g, fx + dx + ax, fy + dy + ay, c)
    elif kind == 'spores':                                        # a puff of spores drifts at the party
        for (dx, dy) in ((-2, -4), (-4, -2), (-3, 1), (-6, -5), (-6, 0), (-5, 3), (-8, -2), (-8, 2)):
            _put(g, fx + dx, fy + dy, 'fff2b0' if (dx + dy) % 2 else 'e8d080'); _put(g, fx + dx - 1, fy + dy, 'e8d080')
    elif kind == 'venom':                                         # the queen spits venom drops
        for (dx, dy) in ((-2, 0), (-4, -3), (-5, 1), (-8, -1), (-3, 3), (-7, 3)):
            _put(g, fx + dx, fy + dy, '8ed07a'); _put(g, fx + dx, fy + dy + 1, '5aa04a'); _put(g, fx + dx - 1, fy + dy, '8ed07a'); _put(g, fx + dx - 1, fy + dy + 1, '8ed07a')
    elif kind == 'tongue':                                        # the chief's tongue lashes out to the edge, a round tip on it
        for x in range(1, fx): _put(g, x, fy, RED); _put(g, x, fy + 1, 'b0322e')
        for (dx, dy) in ((0, -1), (1, -1), (0, 0), (0, 1), (0, 2), (1, 2), (2, -1)): _put(g, dx, fy + dy, RED)
    elif kind == 'splash':                                        # the eel throws sewer water
        for (dx, dy) in ((-2, -5), (-4, -2), (-3, 2), (-6, -6), (-7, 0), (-5, 4), (-1, 5), (-8, -3)):
            _put(g, fx + dx, fy + dy, '8ac8f0'); _put(g, fx + dx, fy + dy + 1, '5a9ad0'); _put(g, fx + dx - 1, fy + dy, 'bfe6ff')
    elif kind == 'gust':                                          # the great owl beats up a wind
        for i, dy in enumerate((-8, -3, 2, 7)):
            _line(g, fx - 1, fy + dy, fx - 7 + i % 2, fy + dy - 2, pale); _line(g, fx - 1, fy + dy + 1, fx - 5, fy + dy, 'd8e8f8')
    elif kind == 'arrow':                                         # the arrow is loosed
        _line(g, fx - 1, fy, fx - 7, fy, '8a5a34'); _put(g, fx - 8, fy, 'e8e8f0'); _put(g, fx - 9, fy, 'e8e8f0'); _put(g, fx - 8, fy - 1, 'e8e8f0'); _put(g, fx - 8, fy + 1, 'e8e8f0')
        _put(g, fx - 1, fy - 1, 'd9475a'); _put(g, fx - 1, fy + 1, 'd9475a'); _put(g, fx - 2, fy - 1, 'd9475a'); _put(g, fx - 2, fy + 1, 'd9475a')
    elif kind == 'orb':                                           # a bead of blue light leaves the wing
        for (dx, dy) in ((-3, 0), (-4, 0), (-3, 1), (-4, 1), (-5, 0), (-5, 1), (-4, -1), (-4, 2)): _put(g, fx + dx, fy + dy, '8ad8f0')
        if 0 <= fx - 4 and g[fy][fx - 4] == '8ad8f0': g[fy][fx - 4] = pale
        for (dx, dy) in ((-7, -2), (-8, 2), (-2, -3), (-1, 3)): _put(g, fx + dx, fy + dy, 'bfeaff')
    elif kind == 'embers':                                        # the wisp flares
        for (dx, dy) in ((-2, -4), (-4, -1), (-3, 3), (-6, -3), (-6, 1), (-8, -1)): _put(g, fx + dx, fy + dy, 'ffd860'); _put(g, fx + dx, fy + dy - 1, 'ff9a40'); _put(g, fx + dx - 1, fy + dy, 'ff9a40')
    elif kind == 'startle':                                       # the golden runaways never strike: a startled glint
        for (dx, dy) in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (0, 2), (0, -2), (2, 0), (-2, 0)): _put(g, x1 - 2 + dx if x1 < W - 4 else x1 - 3 + dx, max(2, y0 - 1) + dy, pale if (dx, dy) == (0, 0) else spark)
    return g


def rows(key, pose):
    sp = SPECIES[key]
    g = _grid(key)
    x0, y0, x1, y1 = _bbox(g)
    down = sp['down'] if 'down' in sp else (H - 1 - y1) - sp.get('float', 0)      # rest on the ground row unless it flies
    if pose == 'atk':
        for (ax0, ay0, ax1, ay1), c in sp.get('atk', ()):                          # a mouth that opens, drawn on the picture
            for y in range(ay0, ay1 + 1):
                for x in range(ax0, ax1 + 1): g[y][x] = c
    out = [[None] * W for _ in range(H)]
    dx = -sp['lunge'] if (pose == 'atk' and 'lunge' in sp) else 0
    for y in range(H):
        for x in range(W):
            c = g[y][x]
            if c is None: continue
            nx, ny = x + dx, y + down
            if 0 <= nx < W and 0 <= ny < H: out[ny][nx] = c
    if pose == 'atk' and 'fx' in sp:
        if sp['fx'] == 'startle':                                                  # a little jump instead of a lean
            up = min(2, _bbox(out)[1])
            out = out[up:] + [[None] * W for _ in range(up)]
        elif sp['fx'] in RANGED:
            out = _recoil(out, sp.get('recoil', 3))
        else:
            out = _stretch(_lean(_squash(out, sp.get('squash', 2)) if not sp.get('float') else out, sp.get('lean', 3)), sp.get('reach', 2))
        out = _fx(out, sp['fx'], sp)
    if key in FACES_RIGHT: out = [r[::-1] for r in out]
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


if __name__ == '__main__':                                       # debug sheet + the role of every colour
    import sys
    from PIL import ImageDraw
    keys = sys.argv[2:] or list(SPECIES)
    S = 5
    sheet = Image.new('RGBA', (8 * (W * S + 8) + 8, len(keys) * (H * S + 20) + 8), (236, 232, 220, 255))
    d = ImageDraw.Draw(sheet)
    LAPS = ['a8987a', '9a4ac0', '5a9ae8', 'e8703a']
    for i, k in enumerate(keys):
        oy = 8 + i * (H * S + 20)
        src = Image.open(os.path.join(SRC, SPECIES[k].get('src', k) + '.png')).convert('RGBA')
        big = src.resize((W * S, H * S), Image.NEAREST); sheet.paste(big, (8, oy + 12), big)
        col = colours(k) or ('c8b25a', '8a7a30', 'f0e090')
        r, n = roles(k), _counts(k)
        print(k, 'dark', ' '.join('%s(%d)' % (c, m) for c, m in sorted(_darks(k).items(), key=lambda t: -t[1]) if c not in SPECIES[k].get('ink', {})))
        print(k, 'a/A/z', col, ' '.join('%s:%s(%d)' % (c, r[c] if r[c] in ('a', 'A', 'z') else ('k' if r[c] == OUT else '-'), n[c]) for c in sorted(n, key=lambda c: -n[c])))
        d.text((8, oy), '%s  a=%s A=%s' % (k, col[0], col[1]), fill=(0, 0, 0, 255))
        def draw(rws, pal, ox, body):
            for y, row in enumerate(rws):
                for x, ch in enumerate(row):
                    if ch == '.': continue
                    c = body[0] if ch == 'a' else body[1] if ch == 'A' else (body[2] or 'ff00ff') if ch == 'z' else pal[ch]
                    d.rectangle([ox + x * S, oy + 12 + y * S, ox + x * S + S - 1, oy + 12 + y * S + S - 1], fill=tuple(int(c[j:j + 2], 16) for j in (0, 2, 4)) + (255,))
        rw, pal = rows(k, 'idle'); draw(rw, pal, 8 + (W * S + 8), col)
        rw2, pal2 = rows(k, 'atk'); draw(rw2, pal2, 8 + 2 * (W * S + 8), col)
        draw(rw, pal, 8 + 3 * (W * S + 8), ('ff40ff', '8000a0', '00e0e0'))        # roles: body magenta, shade purple, detail cyan
        for j, th in enumerate(LAPS):
            th_h, th_l, th_s = _hls(th)
            def tint(c):
                h, l, s = _hls(c)
                return '%02x%02x%02x' % tuple(int(round(v * 255)) for v in colorsys.hls_to_rgb(th_h, l + (th_l - l) * .7 * .3, s + (th_s - s) * .7))
            draw(rw, pal, 8 + (4 + j) * (W * S + 8), (tint(col[0]), tint(col[1]), col[2]))
    sheet.save(sys.argv[1])
