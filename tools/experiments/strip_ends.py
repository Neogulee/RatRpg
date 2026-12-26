"""The battle strip in see-through mode, drawn here from PixelArt.cs: far and mid bands, grass line and ground tiles of
every biome over a light and a dark desktop, the strip ending inside the picture on both sides (as on a real desktop
when the window is narrower than the screen). A look at the band tops and at what the strip's ends look like, without
the view code -- so the same script draws the art of any commit.

  python3 tools/experiments/strip_ends.py <out.png> [--art <PixelArt.cs>] [--far <alpha>] [--ends] [--phase dawn|dusk|night]

  --art    which PixelArt.cs to draw from (default: the one in this tree). For a "before":
               git show origin/main:RatRpg/Assets/Scripts/Core/PixelArt.cs > /tmp/before.cs
  --far    alpha of the far band for every biome. Default: what BattleView.World.cs uses (0.5, the sewer 0.32)
  --ends   also stand hd_end_<biome> at both ends (the right one mirrored) and start the layers END_CUT art pixels in.
           This is a mock-up of where the pieces are meant to go: the game does not place them yet (B1's part)

Geometry, in hd art pixels above the strip's bottom edge (BattleView: U = 3 units an old pixel, hd pixels are half of
that, GroundY = 36 units): feet line 24, far and mid bands rest at 20, the grass line (hd_edge) at 18, the ground tile's
top at 32 (its first 6 rows are clear, so the grass starts at 26). One hd pixel is 2 screen pixels at zoom 4; the sheet
is drawn at that size.
"""
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import pixelart_read
from PIL import Image, ImageDraw

BIOMES = ['meadow', 'mushroom', 'sewer', 'catcastle', 'owltower']
VIEW_FAR = {'sewer': 0.32}                  # BattleView.World.cs (B1, 12-26); every other biome 0.5
S = 2                                       # screen pixels an hd pixel at zoom 4
STRIP_W, STRIP_H, DESK = 360, 104, 40       # hd pixels: the strip, and the desktop showing left and right of it
FEET, BAND_Y, EDGE_Y, TILE_TOP = 24, 20, 18, 32
END_CUT = 20                                # with --ends: the layers start this far in from the strip's end


def desktop(w, h, dark):
    im = Image.new('RGB', (w, h))
    px = im.load()
    for y in range(h):
        for x in range(w):
            t = (x / w + y / h) / 2
            px[x, y] = (int(10 + 30 * t), int(30 + 70 * t), int(110 + 120 * t)) if dark else (int(150 + 60 * t), int(190 + 40 * t), int(235 - 10 * t))
    return im


def draw(im, sprite, left, bottom, alpha=1.0, x0=None, x1=None, tile=False, mirror=False, clip_y=None):
    """Sprite with its bottom-left hd pixel at (left, bottom) in strip coordinates (y up from the strip's bottom edge).
    tile: repeated sideways over x0..x1. Only hd columns x0..x1-1 of the strip and rows inside it are drawn."""
    rows, pal = sprite
    h, w = len(rows), len(rows[0])
    px = im.load()
    ox, oy = DESK * S, im.size[1] - 1
    lo, hi = (x0 if x0 is not None else left), (x1 if x1 is not None else left + w)
    for sx in range(max(lo, 0), min(hi, STRIP_W)):
        col = (sx - left) % w if tile else sx - left
        if not 0 <= col < w: continue
        if mirror: col = w - 1 - col
        for r in range(h):
            y = bottom + (h - 1 - r)                 # hd row above the strip's bottom
            if y < 0 or y >= STRIP_H: continue
            c = pal.get(rows[r][col])
            if c is None: continue
            rgb = (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16))
            for dx in range(S):
                for dy in range(S):
                    X, Y = ox + sx * S + dx, oy - y * S - dy
                    if alpha >= 1: px[X, Y] = rgb
                    else:
                        p = px[X, Y]
                        px[X, Y] = tuple(int(p[i] + (rgb[i] - p[i]) * alpha) for i in range(3))


def strip(art, biome, dark, far_alpha, ends, phase):
    im = desktop((STRIP_W + 2 * DESK) * S, (STRIP_H + 10) * S, dark)
    suffix = '_' + phase if phase else ''
    x0, x1 = (END_CUT, STRIP_W - END_CUT) if ends else (0, STRIP_W)
    draw(im, art['hd_far_%s%s' % (biome, suffix)], -37, BAND_Y, far_alpha, x0, x1, tile=True)
    draw(im, art['hd_mid_%s%s' % (biome, suffix)], -91, BAND_Y, 0.5, x0, x1, tile=True)
    draw(im, art['hd_edge_' + biome], 0, EDGE_Y, 1, x0, x1, tile=True)
    tile = art['ground_' + biome]
    draw(im, tile, 0, TILE_TOP - len(tile[0]), 1, x0, x1, tile=True)
    if ends and 'hd_end_' + biome in art:
        piece = art['hd_end_' + biome]
        draw(im, piece, 0, 0)
        draw(im, piece, STRIP_W - len(piece[0][0]), 0, mirror=True)
    d = ImageDraw.Draw(im)
    d.text((4, 2), '%s%s  far %.2f%s' % (biome, suffix, far_alpha, '  + hd_end (mock-up)' if ends else ''), fill=(255, 255, 255) if dark else (0, 0, 0))
    return im


def main(argv):
    here = os.path.dirname(os.path.abspath(__file__))
    art_path = os.path.join(here, '..', '..', 'RatRpg', 'Assets', 'Scripts', 'Core', 'PixelArt.cs')
    far, ends, phase, out = None, False, None, None
    i = 0
    while i < len(argv):
        a = argv[i]
        if a == '--art': art_path = argv[i + 1]; i += 1
        elif a == '--far': far = float(argv[i + 1]); i += 1
        elif a == '--phase': phase = argv[i + 1]; i += 1
        elif a == '--ends': ends = True
        else: out = a
        i += 1
    if out is None: sys.exit(__doc__)
    art = pixelart_read.load(art_path)
    one = strip(art, BIOMES[0], False, 0.5, ends, phase)
    sheet = Image.new('RGB', (2 * one.size[0] + 8, len(BIOMES) * (one.size[1] + 6) - 6), (255, 255, 255))
    for bi, b in enumerate(BIOMES):
        for di, dark in enumerate((False, True)):
            sheet.paste(strip(art, b, dark, far if far is not None else VIEW_FAR.get(b, 0.5), ends, phase), (di * (one.size[0] + 8), bi * (one.size[1] + 6)))
    sheet.save(out)
    print(out, sheet.size)


if __name__ == '__main__':
    main(sys.argv[1:])
