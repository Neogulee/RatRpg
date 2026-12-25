#!/usr/bin/env python3
"""App icon: the teahouse keeper's face. 16 and 24 px are hand-tuned grids, 32 px is a generated picture on a gold badge
(see TEA16 / TEA24 / tea32 below); the older grids and the old-sprite crops above them are kept for reference.

Bigger sizes are whole-number enlargements of a tuned grid, so they stay crisp:
48 = 24 x2, 128 = 32 x4, 256 = 32 x8 (also written as icon.png), 512 = 32 x16, 1024 = 32 x32.
The 32 px and larger icons sit on a gold badge; 16 and 24 are the face alone so it still reads on a taskbar.

usage: python3 tools/appicon.py [art_dir]   (default RatRpg/Assets/Art)   -- also writes /tmp/appicon_sheet.png
"""
import hashlib
import os
import sys
from PIL import Image

PAL = {'.': None, 'k': (43, 29, 36), 'e': (184, 174, 184), 'p': (242, 160, 176), 'f': (246, 220, 200), 'g': (154, 106, 60),
       'b': (26, 18, 32), 'w': (255, 255, 255), 'Y': (240, 190, 70), 'y': (255, 215, 94)}

ICON16 = [
 "................",
 ".kkk........kkk.",
 "keeek......keeek",
 "kepek.kkkk.kepek",
 "keppkkggggkkppek",
 ".kkkggggggggkkk.",
 "..kgggffffgggk..",
 ".kggffffffffggk.",
 ".kgfbwffffbwfgk.",
 ".kffbbffffbbffk.",
 ".kfpffffffffpfk.",
 ".kffffffffffffk.",
 "..kffffppffffk..",
 "...kffffffffk...",
 "....kkkkkkkk....",
 "................",
]

ICON24 = [
 "........................",
 "........................",
 ".....kk..........kk.....",
 "...kkeekk......kkeekk...",
 "..keeeeeek....keeeeeek..",
 ".keeeeeeeek..keeeeeeeek.",
 ".keeppppeek..keeppppeek.",
 ".keeppppeekkkkeeppppeek.",
 ".keeppppkkkggkkkppppeek.",
 "..keppkkggggggggkkppek..",
 "..keekkggggggggggkkeek..",
 "...kkkggggggggggggkkk...",
 "....kfggggggggggggfk....",
 "....kffffggggggffffk....",
 "....kfffbwffffbwfffk....",
 "....kfffbbffffbbfffk....",
 "....kffffffffffffffk....",
 "....kfppfffppfffppfk....",
 ".....kffffkffkffffk.....",
 "......kffffkkffffk......",
 ".......kffffffffk.......",
 "........kkkkkkkk........",
 "........................",
 "........................",
]

ICON32 = [
 "................................",
 "...........kkkkkkkkkk...........",
 "........kkkYYYYYYYYYYkkk........",
 ".......kkYYYYYYYYYYYYYYkk.......",
 "......kYYyyyyyyyyYYYYYYYYk......",
 ".....kYyyyyyyyyyyyyYYYYYYYk.....",
 "....kYyyyyyyyyyyyyyyYYYYYYYk....",
 "...kYyyykkkkkyyyyyykkkkkYYYYk...",
 "..kkyykkeeeeekyyyykeeeeekkYYkk..",
 "..kYyykeeeeeekyyyykeeeeeekYYYk..",
 "..kYykeeeppeeekyykeeeppeeekYYk..",
 ".kYYykeeppppeekyykeeppppeekYYYk.",
 ".kYYykeeppppekkkkkkeppppeekYYYk.",
 ".kYYyykepppkkggggggkkpppekYYYYk.",
 ".kYYyykeepkggggggggggkpeekYYYYk.",
 ".kYYyyykkkggggggggggggkkkYYYYYk.",
 ".kYYYyyyykggggggggggggkYYYYYYYk.",
 ".kYYYYyykffffggggggffffkYYYYYYk.",
 ".kYYYYYykffbwffffffbwffkYYYYYYk.",
 ".kYYYYYYkffbbffffffbbffkYYYYYYk.",
 ".kYYYYYYkffffffffffffffkYYYYYYk.",
 "..kYYYYYkfppfffppfffppfkYYYYYk..",
 "..kYYYYYYkffffkffkffffkYYYYYYk..",
 "..kkYYYYYYkffffkkffffkYYYYYYkk..",
 "...kYYYYYYYkffffffffkYYYYYYYk...",
 "....kYYYYYYYkkkkkkkkYYYYYYYk....",
 ".....kYYYYYYYYYYYYYYYYYYYYk.....",
 "......kYYYYYYYYYYYYYYYYYYk......",
 ".......kkYYYYYYYYYYYYYYkk.......",
 "........kkkYYYYYYYYYYkkk........",
 "...........kkkkkkkkkk...........",
 "................................",
]

SIZES = {16: (ICON16, 1), 24: (ICON24, 1), 32: (ICON32, 1), 48: (ICON24, 2), 128: (ICON32, 4), 256: (ICON32, 8),
         512: (ICON32, 16), 1024: (ICON32, 32)}

META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 0
  textureShape: 1
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    textureCompression: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def image(rows, scale):
    n = len(rows)
    im = Image.new('RGBA', (n * scale, n * scale), (0, 0, 0, 0))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = PAL[ch]
            if c:
                im.paste(c + (255,), (x * scale, y * scale, (x + 1) * scale, (y + 1) * scale))
    return im


def write_png(path, im):
    im.save(path)
    meta = path + '.meta'
    if not os.path.exists(meta):  # keep an existing GUID; new ones are stable per file name
        guid = hashlib.md5(('ratrpg-art-' + os.path.basename(path)).encode()).hexdigest()
        with open(meta, 'w', newline='\n') as f:
            f.write(META.format(guid=guid))


# ---- 2026-12-17: the icon is the in-game Doto (happy face) again, like the first icon — the abstract face read as
# a "bald mole". 24/48 = Doto's head, 32+ = full Doto on the gold badge. 16 stays the hand-tuned face (too small for the sprite).
def doto_grids():
    import runpy
    here = os.path.dirname(os.path.abspath(__file__))
    argv = sys.argv
    sys.argv = ['art.py', os.devnull, '/tmp/_art_sheet_unused.png']
    try:
        g = runpy.run_path(os.path.join(here, 'art.py'))
    finally:
        sys.argv = argv
    rows, pal = [(r, p) for n, r, p in g['sprites'] if n == 'hero_digger_happy'][0]
    rgb = {ch: (None if v is None else tuple(int(v[i:i + 2], 16) for i in (0, 2, 4))) for ch, v in pal.items()}
    # head: rows 2..15, columns 2..16 (the pickaxe head is cut away)
    head = [r[2:17].replace('m', '.').replace('G', '.') for r in rows[2:16]]
    body = [r[2:22] for r in rows[2:23]]
    return head, body, rgb


def paint(size, layers):
    """layers: list of (rows, palette, x, y) drawn in order on a size x size grid (1 cell = 1 px)."""
    im = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    for rows, pal, ox, oy in layers:
        for y, r in enumerate(rows):
            for x, ch in enumerate(r):
                c = pal.get(ch)
                if c and 0 <= ox + x < size and 0 <= oy + y < size:
                    im.putpixel((ox + x, oy + y), c + (255,))
    return im


def badge(size):
    """Gold disk with a dark rim and a lighter upper-left half (one grid cell = 1 px)."""
    rows = []
    c = (size - 1) / 2.0
    for y in range(size):
        r = ''
        for x in range(size):
            d = ((x - c) ** 2 + (y - c) ** 2) ** 0.5
            if d > c + 0.3: r += '.'
            elif d > c - 0.9: r += 'k'
            elif x + y < size - 2 and d < c - 2.5: r += 'y'
            else: r += 'Y'
        rows.append(r)
    return rows


def doto_icons():
    head, body, rgb = doto_grids()
    gold = {'k': PAL['k'], 'Y': PAL['Y'], 'y': PAL['y']}
    i24 = paint(24, [(head, rgb, (24 - len(head[0])) // 2, (24 - len(head)) // 2 + 1)])
    i32 = paint(32, [(badge(32), gold, 0, 0), (body, rgb, (32 - len(body[0])) // 2, 32 - len(body) - 3)])
    return i24, i32


# ---- 2026-12-25 teahouse concept (notes/concept.md): Doto is the keeper now (chestnut bob, white frilled headband), and
# the hero sprite grew to 40x48, so the crops in doto_grids() above no longer fit an icon (kept for reference only).
# 32 px and up: a generated picture of her face on the gold badge (tools/appicon_src/icon_face_a.png, Retro Diffusion
# RD Lite 32x32, candidate A1 of docs/art/appicon_tea_candidates.png), its black line swapped for the game's outline.
# 16 and 24 px: hand-tuned grids of the same face without the badge, so it still reads on a taskbar.
TEA = {'.': None, 'k': (58, 36, 32), 'e': (196, 188, 200), 'p': (242, 166, 180), 'g': (154, 98, 64), 'f': (248, 220, 198),
       'b': (58, 36, 48), 'w': (255, 255, 255), 'y': (242, 192, 64), 'a': (154, 106, 58), 'm': (184, 86, 78), 'c': (244, 154, 168)}

TEA16 = [
 "................",
 ".kkk........kkk.",
 "keeek......keeek",
 "kepek.kkkk.kepek",
 "keppkkwwwwkkppek",
 ".kkkgwwywwwgkkk.",
 "..kggggggggggk..",
 ".kggfggffggfggk.",
 ".kgfbwffffbwfgk.",
 ".kgfbbffffbbfgk.",
 ".kgcffffffffcgk.",
 ".kggfffmmfffggk.",
 "..kgffffffffgk..",
 "...kkffffffkk...",
 ".....kkkkkk.....",
 "................",
]

TEA24 = [
 "........................",
 "........................",
 ".....kk..........kk.....",
 "...kkeekk......kkeekk...",
 "..keeeeeek....keeeeeek..",
 ".keeeeeeeek..keeeeeeeek.",
 ".keeppppeek..keeppppeek.",
 ".keeppppeekkkkeeppppeek.",
 ".keeppppkkkwwkkkppppeek.",
 "..keppkkwwwywwwwkkppek..",
 "..keekkggggggggggkkeek..",
 "...kkkggggggggggggkkk...",
 "...kggggggggggggggggk...",
 "...kggggfffggfffggggk...",
 "...kggfbwffffffbwfggk...",
 "...kggfbbffffffbbfggk...",
 "...kggfaaffffffaafggk...",
 "...kggccffffffffccggk...",
 "...kgggffffmmffffgggk...",
 "....kggffffffffffggk....",
 "....kkkkffffffffkkkk....",
 "........kkkkkkkk........",
 "........................",
 "........................",
]


def tea32():
    im = Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'appicon_src', 'icon_face_a.png')).convert('RGBA')
    assert im.size == (32, 32), im.size
    px = im.load()
    for y in range(32):
        for x in range(32):
            r, g, b, a = px[x, y]
            if a < 128: px[x, y] = (0, 0, 0, 0)
            elif max(r, g, b) < 70: px[x, y] = TEA['k'] + (255,)       # the generator's near-black line -> the game's outline
            else: px[x, y] = (r, g, b, 255)
    return im


def grid(rows, pal):
    n = len(rows)
    assert all(len(r) == n for r in rows), [len(r) for r in rows]
    return paint(n, [(rows, pal, 0, 0)])


def main():
    art = sys.argv[1] if len(sys.argv) > 1 else 'RatRpg/Assets/Art'
    i16, i24, i32 = grid(TEA16, TEA), grid(TEA24, TEA), tea32()
    up = lambda im, k: im.resize((im.size[0] * k, im.size[1] * k), Image.NEAREST)
    out = {16: i16, 24: i24, 32: i32, 48: up(i24, 2), 128: up(i32, 4), 256: up(i32, 8), 512: up(i32, 16), 1024: up(i32, 32)}
    for size, im in out.items():
        assert im.size == (size, size), size
        write_png(os.path.join(art, 'icon_%d.png' % size), im)
    write_png(os.path.join(art, 'icon.png'), out[256])
    sheet = Image.new('RGBA', (620, 200), (0, 0, 0, 255))
    for b, bg in enumerate([(32, 36, 44), (228, 232, 238)]):
        sheet.paste(bg + (255,), (0, b * 100, 620, (b + 1) * 100))
        x = 10
        for im in (out[16], out[24], out[32], out[48], up(out[16], 4), up(out[24], 3), up(out[32], 3)):
            sheet.alpha_composite(im, (x, b * 100 + (100 - im.size[1]) // 2))
            x += im.size[0] + 12
    sheet.save('/tmp/appicon_sheet.png')
    print('icons:', ', '.join(str(s) for s in out))


def main_old():
    art = sys.argv[1] if len(sys.argv) > 1 else 'RatRpg/Assets/Art'
    for rows in (ICON16, ICON24, ICON32):
        n = len(rows)
        assert all(len(r) == n for r in rows), n
        assert all(ch in PAL for r in rows for ch in r)
    for size, (rows, scale) in SIZES.items():
        im = image(rows, scale)
        assert im.size == (size, size), size
        write_png(os.path.join(art, 'icon_%d.png' % size), im)
    write_png(os.path.join(art, 'icon.png'), image(ICON32, 8))
    # check sheet: real sizes on a dark and a light taskbar, then 4x
    sheet = Image.new('RGBA', (560, 200), (0, 0, 0, 255))
    for b, bg in enumerate([(32, 36, 44), (228, 232, 238)]):
        sheet.paste(bg + (255,), (0, b * 100, 560, (b + 1) * 100))
        x = 10
        for rows, sc in ((ICON16, 1), (ICON24, 1), (ICON32, 1), (ICON24, 2), (ICON16, 4), (ICON24, 3), (ICON32, 3)):
            im = image(rows, sc)
            sheet.alpha_composite(im, (x, b * 100 + (100 - im.size[1]) // 2))
            x += im.size[0] + 12
    sheet.save('/tmp/appicon_sheet.png')
    print('icons:', ', '.join(str(s) for s in SIZES))


if __name__ == '__main__':
    main()
