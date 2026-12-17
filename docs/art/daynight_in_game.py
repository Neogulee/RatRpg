# Day/night style B as shipped: renders the generated sprites (PixelArt.cs) the way Core/DayNight.cs tells the view to.
# python3 docs/art/daynight_in_game.py RatRpg/Assets/Scripts/Core/PixelArt.cs /tmp/daynight_in_game.png
import re, sys, random
from PIL import Image

src = open(sys.argv[1], encoding='utf-8').read()
SPR = {}
for m in re.finditer(r'Add\("([^"]+)", new Dictionary<char, string> \{(.*?)\}, new\[\]\s*\{(.*?)\}\);', src, re.S):
    pal = {a: (None if b == 'null' else b.strip('"')) for a, b in re.findall(r"\{'(.)', (null|\"[0-9a-f]{6}\")\}", m.group(2))}
    SPR[m.group(1)] = (re.findall(r'"([^"]*)"', m.group(3)), pal)

def hx(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def img(n, tint='ffffff', alpha=1.0):
    rows, pal = SPR[n]; t = hx(tint)
    im = Image.new('RGBA', (len(rows[0]), len(rows))); px = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = pal.get(ch)
            if c: px[x, y] = tuple(v * t[i] // 255 for i, v in enumerate(hx(c))) + (int(255 * alpha),)
    return im

LOOK = {'dawn': ('_dawn', 'fff0e0', 'fff8f0', 0, False), 'day': ('', 'ffffff', 'ffffff', 0, False),
        'dusk': ('_dusk', 'ffd1bd', 'ffe6d6', .5, False), 'night': ('_night', '7585c7', 'b8c2eb', .85, True)}
SW, SH, GY = 320, 120, 92

def scene(biome, ph):
    suf, world, hero, lit, ff = LOOK[ph]
    s = Image.new('RGBA', (SW, SH), (0, 0, 0, 0))
    for layer, dy in (('far', 4), ('mid', 6)):
        b = img('hd_%s_%s%s' % (layer, biome, suf), alpha=.5); s.alpha_composite(b, (0, GY + dy - b.height))
    g = img('ground_' + biome, world)
    for x in range(0, SW, g.width): s.alpha_composite(g.crop((0, 0, g.width, SH - GY)), (x, GY))
    e = img('hd_edge_' + biome, world); s.alpha_composite(e, (0, GY - e.height + 6))
    def put(n, x, tint):
        im = img(n, tint); s.alpha_composite(im, (x, GY + 3 - im.height))
        if lit and ('lit_' + n) in SPR: s.alpha_composite(img('lit_' + n, alpha=lit), (x, GY + 3 - im.height))
    put('hd_tree_%s0' % biome, 92, world); put('hd_house_2_2', 10, world)
    for i, k in enumerate(('digger', 'slinger', 'herbalist', 'embermage')): put('hero_' + k, 150 + i * 30, hero)
    put('enemy_beetle', 280, world)
    if ff:
        r = random.Random(biome)
        for i in range(8):
            f = img('hd_critter_firefly%d' % (i % 2)); s.alpha_composite(f, (r.randint(0, SW - 5), r.randint(GY - 44, GY - 6)))
    return s

rows = []
for biome in ('meadow', 'mushroom', 'catcastle'):
    for ph in ('dawn', 'day', 'dusk', 'night'): rows.append(scene(biome, ph))
cols = 2
out = Image.new('RGBA', (SW * cols * 2 + 8, (SH * 2 + 4) * (len(rows) // cols)), (198, 222, 240, 255))
for i, sc in enumerate(rows):
    bg = Image.new('RGBA', sc.size, (40, 44, 56, 255) if i % 4 >= 2 else (198, 222, 240, 255)); bg.alpha_composite(sc)
    out.alpha_composite(bg.resize((SW * 2, SH * 2), Image.NEAREST), ((i % cols) * (SW * 2 + 8), (i // cols) * (SH * 2 + 4)))
out.save(sys.argv[2])
