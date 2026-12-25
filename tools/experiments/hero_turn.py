"""Experiment (2026-12-25, notes/concept.md backlog 1): turn a front-facing teahouse hero into a three-quarter view
facing right by editing pixels only (no new generation). Done for the keeper ('digger'); NOT used by the game yet.

What it does to the 52x52 base grid from tools/heroes_tea.py:
  1. the face (eyes, mouth, cheeks, fringe gaps) slides 2 px right inside the head: hair thickens on the near side
     and thins on the far side; the far eye is one pixel narrower
  2. the far ear is squeezed sideways (seen edge-on)
  3. the tail moves behind her (left)
  4. body and feet shift 1 px toward the enemy, the shoes grow a pixel to the right
  5. the tray is held out in front (2 px further right)

Run:  python3 tools/experiments/hero_turn.py docs/art/turn_keeper_frames.png
      -> top row front (as in the game), bottom row turned; idle, blink, happy, hurt, wind-up, strike, walk 0, walk 2

To adopt it: move turned() and SPEC into heroes_tea.py as a per-hero 'turn' entry (each hero needs its own face rows,
far-ear box, tail redraw, prop shift and eye boxes), regenerate with tools/art.py and check the strip in the preview.
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import heroes_tea as t
from PIL import Image

OUT, TAIL = t.OUT, t.TAIL
EARS = (t.EAR, t.EAR_S, t.EAR_IN)
TRAY_ROWS = (33, 34, 35, 36, 37)


def turned(g, face=2, ear=0.72, body=1, tray=2):
    n = len(g)
    old = [r[:] for r in g]
    # 1) the face slides toward the right inside the head
    for y in range(16, 29):
        for x in range(18, 37):
            g[y][x] = old[y][x - face]
        for x in (16, 17):
            g[y][x] = old[y][15] if old[y][15] not in (None, OUT) else old[y][14]
    # 2) the far ear is squeezed
    cut = {}
    for y in range(2, 16):
        for x in range(33, 46):
            c = old[y][x]
            if c is None: continue
            if c in EARS or (c == OUT and x >= 38) or (c == OUT and y <= 4):
                cut[(x, y)] = c; g[y][x] = None
    for (x, y) in sorted(cut):
        g[y][33 + int(round((x - 33) * ear))] = cut[(x, y)]
    # 3) the tail leaves the far side
    for y in range(28, 46):
        for x in range(33, 42):
            if g[y][x] in (TAIL, t.CHEEK): g[y][x] = None
    for y in range(28, 46):
        for x in range(35, 42):
            if g[y][x] == OUT and y not in TRAY_ROWS and all(g[y + dy][x + dx] in (None, OUT) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                g[y][x] = None
    for (x, y) in ((21, 17), (22, 16)):                       # a stray blush pixel in the fringe
        if g[y][x] == t.CHEEK: g[y][x] = t.HAIR['digger'][1]
    # 4) body and feet lean a pixel toward the enemy, shoes point right
    low = [r[:] for r in g]
    for y in range(29, n):
        for x in range(n): g[y][x] = None
    for y in range(29, n):
        for x in range(n - body):
            if low[y][x] is not None: g[y][x + body] = low[y][x]
    for x0 in (21 + body, 28 + body):
        g[48][x0 + 2] = '7a4a2e'; g[48][x0 + 3] = OUT; g[49][x0 + 2] = OUT
    # 5) the tray is held out in front
    t._move_block(g, (12 + body, 33, 37 + body, 37), tray, 0, (16, 36))
    # ...and the tail comes out behind her
    pts = [(16, 43), (15, 43), (14, 42), (13, 41), (12, 40), (12, 39), (13, 38)]
    for (x, y) in pts: g[y][x] = TAIL
    for (x, y) in pts:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if g[y + dy][x + dx] is None: g[y + dy][x + dx] = OUT
    return g


# what changes in heroes_tea._spec('digger') for the turned base
SPEC = dict(eyes=((20, 24, 'L'), (31, 34, 'R')),
            eye_clear=((19, 20, 24, 23), (20, 19, 24, 19), (30, 20, 35, 23), (30, 19, 34, 19)),
            mouth=((26, 26), (27, 27), (28, 26)), mouth_clear=((25, 26, 29, 26),),
            sweat=(37, 15), prop=(15, 33, 40, 37), feet=((21, 26), (28, 32)))

_spec, _load = t._spec, t._load


def spec(key):
    sp = _spec(key)
    if key == 'digger': sp.update(SPEC)
    return sp


def load(key):
    g = _load(key)
    return turned(g) if key == 'digger' else g


def use_turned(on=True):
    t._spec, t._load = (spec, load) if on else (_spec, _load)


FRAMES = [('idle', 'open', None), ('idle', 'blink', None), ('idle', 'happy', None), ('idle', 'hurt', None),
          ('windup', 'open', None), ('atk', 'open', None), ('idle', 'open', 0), ('idle', 'open', 2)]

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else 'turn_keeper_frames.png'
    s = 5
    front = [t.build('digger', p, m, False, st).image(s) for p, m, st in FRAMES]
    use_turned(True)
    side = [t.build('digger', p, m, False, st).image(s) for p, m, st in FRAMES]
    use_turned(False)
    w = sum(i.width + 3 * s for i in front) + 3 * s
    h = front[0].height
    sheet = Image.new('RGBA', (w, h * 2 + 9 * s), (190, 215, 235, 255))
    x = 3 * s
    for a, b in zip(front, side):
        sheet.alpha_composite(a, (x, 2 * s)); sheet.alpha_composite(b, (x, h + 6 * s)); x += a.width + 3 * s
    sheet.save(out)
