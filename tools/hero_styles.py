"""Hair styles for the teahouse rats (backlog F1, 2026-12-26): two rats of the same job used to differ only in colour
(Core/MemberLook). A style is the same hero with her hair redrawn: the face, ears, headwear,
body, prop and feet are the founder's own pixels, so every frame tools/heroes_tea.py derives (walk, strike, sit,
cheer, bare head ...) works unchanged and the frames of one style cannot drift from another's.

How a style is made (Retro Diffusion "inpainting" edit tool, RD Core, $0.12 a picture; prompts in tools/PROMPTS.md):
  1. python3 tools/hero_styles.py prep <key> <dir> [room]
        -> <dir>/<key>_in.png            the cleaned idle frame on a flat backdrop (52x52)
           <dir>/<key>_<room>_mask.png   RGBA: opaque white = repaint (her hair and the room around it), alpha 0 = keep
  2. inpaint <key>_in.png with that mask (soft_inpaint off) and a prompt that names the new hairstyle
  3. python3 tools/hero_styles.py take <key> <n> <picture.png> <mask.png>
        keeps both as tools/heroes_tea_src/styles/<key>_s<n>_raw.png / _mask.png and writes the snapped
        tools/heroes_tea_src/styles/<key>_s<n>.png: inside the mask every pixel goes to the nearest colour of the
        hero's own head (the two hair tones MemberLook swaps, outline, skin; ear colours only beside her ears), the
        backdrop becomes empty; outside the mask the founder's pixels are kept exactly.
  4. python3 tools/hero_styles.py sheet <out.png> [key ...]   every style, a few frames each, 4x
heroes_tea.build(key, ..., style=n) reads <key>_s<n>.png as its base frame. `python3 tools/hero_styles.py retake`
rebuilds every snapped picture from its raw picture and mask (after a change to snap() or FIX below).
"""
import os
import sys
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import heroes_tea as ht

N = ht.N
DIR = os.path.join(ht.SRC, 'styles')
BACKDROP = {'digger': 'b0d8f0', 'slinger': 'b0d8f0', 'herbalist': 'b0d8f0', 'embermage': 'bfe6b0'}   # sky-blue; light green behind black hair

# Per hero, in the frame's own orientation (after heroes_tea's flip), 52x52 coordinates:
#   rooms  empty cells the new hair may grow into, by name: 'head' = around the head down to the shoulders,
#          'long' = also down both sides of the body. The prop's box always stays out.
#   keep   boxes that stay the founder's (headwear the bare-head rule knows: headband, sprout, hat)
#   open   boxes repainted whatever they hold (the delivery girl's ribbons sit on her twin tails)
# The eyes and the mouth (the shared face heroes_tea draws) are never repainted.
STYLE_SPEC = {
    'digger': dict(rooms={'head': ((6, 12, 44, 31),), 'long': ((6, 12, 44, 31), (6, 32, 10, 40), (42, 32, 44, 40))},
                   keep=((19, 5, 33, 9),), open=()),
    'slinger': dict(rooms={'head': ((6, 13, 45, 31),), 'long': ((6, 13, 45, 31), (6, 32, 11, 40), (42, 32, 45, 36))},
                    keep=(), open=((8, 17, 16, 23), (36, 17, 44, 23))),
    'herbalist': dict(rooms={'head': ((7, 9, 45, 30),), 'long': ((7, 9, 45, 30), (7, 31, 13, 39), (39, 31, 45, 39))},
                      keep=((33, 9, 37, 13),), open=()),
    'embermage': dict(rooms={'head': ((7, 13, 45, 31),), 'long': ((7, 13, 45, 31), (7, 32, 12, 40), (40, 32, 45, 34))},
                      keep=((18, 2, 34, 10),), open=()),
}


def _hexrgb(c): return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))


def _idle(key):
    """The founder's idle frame in source coordinates (52x52), face drawn."""
    sp = ht._spec(key)
    g = ht._load(key)
    ht._face(g, key, sp, 'open', 'smile')
    return g


def _inbox(x, y, b): return b[0] <= x <= b[2] and b[1] <= y <= b[3]


def _face_boxes(sp):
    eyes = [(x0, sp['eye_y'], x1, sp['eye_y'] + 4) for (x0, x1, side) in sp['eyes']]
    return eyes + list(sp['eye_clear']) + list(sp['mouth_clear'])


def mask(key, room='long'):
    """-> set of (x, y) the inpainting may repaint."""
    sp, st = ht._spec(key), STYLE_SPEC[key]
    boxes = st['rooms'][room]
    g = _idle(key)
    hair = set(ht.HAIR[key])
    ox, oy = sp['off']
    px0, py0, px1, py1 = sp['prop']
    locked = _face_boxes(sp) + list(st['keep']) + [(px0 - 1, py0 - 1, px1 + 1, py1 + 1)]
    out = set()
    for y in range(N):
        for x in range(N):
            if not (ox <= x < ox + ht.W and oy <= y < oy + ht.H): continue
            if any(_inbox(x, y, b) for b in locked): continue
            c = g[y][x]
            if any(_inbox(x, y, b) for b in st['open']) and c not in (ht.SKIN, ht.SKIN_S, ht.CHEEK): out.add((x, y)); continue
            if c in hair: out.add((x, y)); continue
            near_hair = any(0 <= x + dx < N and 0 <= y + dy < N and g[y + dy][x + dx] in hair for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if c == ht.OUT and near_hair: out.add((x, y)); continue
            if c is None and any(_inbox(x, y, b) for b in boxes): out.add((x, y))
    return out


def prep(key, d, room='long'):
    os.makedirs(d, exist_ok=True)
    g = _idle(key)
    bg = _hexrgb(BACKDROP[key])
    im = Image.new('RGB', (N, N), bg)
    for y in range(N):
        for x in range(N):
            if g[y][x]: im.putpixel((x, y), _hexrgb(g[y][x]))
    im.save(os.path.join(d, key + '_in.png'))
    m = mask(key, room)
    mk = Image.new('RGBA', (N, N), (0, 0, 0, 0))                # the edit tool reads the mask's alpha: 0 = keep, 255 = repaint
    for (x, y) in m: mk.putpixel((x, y), (255, 255, 255, 255))
    mk.save(os.path.join(d, '%s_%s_mask.png' % (key, room)))
    S = 8                                                    # a look at what is open: the mask in magenta over the frame
    big = im.resize((N * S, N * S), Image.NEAREST).convert('RGBA')
    ov = Image.new('RGBA', big.size, (0, 0, 0, 0)); dr = ImageDraw.Draw(ov)
    for (x, y) in m: dr.rectangle([x * S, y * S, x * S + S - 1, y * S + S - 1], fill=(255, 0, 255, 110))
    Image.alpha_composite(big, ov).save(os.path.join(d, '%s_%s_mask_view.png' % (key, room)))
    print(key, room, 'mask', len(m), 'cells')


# colours a redrawn head may use besides the hair pair, outline, skin and ears: the founder's own trimmings
EXTRA = {'digger': ('f2c040', 'c8962a'), 'slinger': ('d9475a', 'a8283a'), 'herbalist': ('86ac78', '547848'), 'embermage': ('e07c30', 'b0561e')}   # a ribbon in her own trim colour


def _palette(key):
    return list(ht.HAIR[key]) + [ht.OUT, ht.SKIN, ht.SKIN_S, ht.EAR, ht.EAR_S, ht.EAR_IN] + list(EXTRA[key])


def _read_mask(path):
    px = Image.open(path).convert('RGBA').load()
    return {(x, y) for y in range(N) for x in range(N) if px[x, y][3] >= 128}


# by-hand touch-ups after the snap, per (key, style): (x, y, colour or None) in the 52x52 frame
FIX = {}


def snap(key, picture, maskfile, style=None):
    """The inpainted picture -> the style's base grid (52x52 of hex / None)."""
    g = ht._load(key)
    m = _read_mask(maskfile)
    im = Image.open(picture).convert('RGBA')
    if im.size != (N, N): raise ValueError('%s is %s, not %dx%d' % (picture, im.size, N, N))
    px = im.load()
    bg = _hexrgb(BACKDROP[key])
    ears = (ht.EAR, ht.EAR_S, ht.EAR_IN)
    near_ear = {(x + dx, y + dy) for y in range(N) for x in range(N) if g[y][x] in ears for dx in (-2, -1, 0, 1, 2) for dy in (-2, -1, 0, 1, 2)}
    pal = [(c, _hexrgb(c)) for c in _palette(key)]
    def d2(a, b): return sum((a[i] - b[i]) ** 2 for i in range(3))
    for (x, y) in m:
        r, gg, b, a = px[x, y]
        if a < 128: g[y][x] = None; continue
        best = min((t for t in pal if t[0] not in ears or (x, y) in near_ear), key=lambda t: d2(t[1], (r, gg, b)))
        g[y][x] = None if d2(bg, (r, gg, b)) < d2(best[1], (r, gg, b)) else best[0]
    hair = set(ht.HAIR[key])
    edge = [(x, y) for (x, y) in m if g[y][x] in hair and any(
        not (0 <= x + dx < N and 0 <= y + dy < N) or g[y + dy][x + dx] is None for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for (x, y) in edge: g[y][x] = ht.OUT                     # hair cut off by the mask's edge (or left bare) gets its outline
    for (x, y, c) in FIX.get((key, style), ()): g[y][x] = c
    return g


def save_grid(g, path):
    im = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    for y in range(N):
        for x in range(N):
            if g[y][x]: im.putpixel((x, y), _hexrgb(g[y][x]) + (255,))
    im.save(path)


def take(key, n, picture, maskfile):
    os.makedirs(DIR, exist_ok=True)
    raw = os.path.join(DIR, '%s_s%d_raw.png' % (key, n)); mk = os.path.join(DIR, '%s_s%d_mask.png' % (key, n))
    if os.path.abspath(picture) != os.path.abspath(raw): Image.open(picture).save(raw)
    if os.path.abspath(maskfile) != os.path.abspath(mk): Image.open(maskfile).save(mk)
    save_grid(snap(key, raw, mk, n), os.path.join(DIR, '%s_s%d.png' % (key, n)))
    print('style', key, n, 'written')


def retake():
    for f in sorted(os.listdir(DIR)):
        if f.endswith('_raw.png'):
            key, n = f[:-8].rsplit('_s', 1)
            take(key, int(n), os.path.join(DIR, f), os.path.join(DIR, '%s_s%s_mask.png' % (key, n)))


def sheet(out, keys):
    frames = [('idle', 'open', False, None), ('idle', 'happy', False, None), ('idle', 'hurt', False, None), ('windup', 'open', False, None),
              ('atk', 'open', False, None), ('cheer', 'happy', False, None), ('idle', 'open', False, 0), ('sit', 'open', False, None), ('idle', 'open', True, None)]
    s = 4
    rows = [(k, n) for k in keys for n in range(ht.styles(k))]
    sh = Image.new('RGBA', ((ht.W + 4) * s * len(frames), (ht.H + 4) * s * len(rows)), (236, 238, 242, 255))
    for j, (k, n) in enumerate(rows):
        for i, (pose, mood, bare, step) in enumerate(frames):
            im = ht.build(k, pose, mood, bare, step, style=n).image(s)
            sh.alpha_composite(im, (i * (ht.W + 4) * s + 2 * s, j * (ht.H + 4) * s + 2 * s))
    sh.save(out); print(out, sh.size)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['prep']: prep(a[1], a[2], *a[3:4])
    elif a[:1] == ['take']: take(a[1], int(a[2]), a[3], a[4])
    elif a[:1] == ['retake']: retake()
    elif a[:1] == ['sheet']: sheet(a[1], a[2:] or list(ht.HEROES))
    else: print(__doc__)
