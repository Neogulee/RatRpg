# Day/night candidates (R3 leftover): one meadow scene at morning / day / dusk / night, two ways.
#   A  tint: every sprite multiplied by one colour per time of day (B sets SpriteRenderer.color; no new art)
#   B  repaint + lights: far/mid bands gradient-mapped to a per-time ramp, ground/props tinted, heroes only lightly,
#      and light sources (windows, lamps, embers, the digger's lamp) stay bright with a soft glow; fireflies at night
# python3 docs/art/daynight_cand.py  -> /tmp/daynight_A.png, /tmp/daynight_B.png (1x and 2x)
import sys, os, random
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', '..', 'tools'))
import heroes48 as H, world_hd as W, enemies36 as E
from PIL import Image, ImageFilter

def hx(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))

def img(rows, pal):
    h, w = len(rows), len(rows[0])
    im = Image.new('RGBA', (w, h)); px = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = pal.get(ch)
            if c: px[x, y] = hx(c) + (255,)
    return im

WORLD = {n: img(r, p) for n, r, p in W.build_all()}
HEROES = [img(*H.build(k).to_rows()) for k in ('digger', 'slinger', 'herbalist', 'embermage')]
_r, _p = E.shape_rows('bug', 'idle'); _p.update({'a': '8ab868', 'A': '5e8a48', 'z': 'f2d060'})
ENEMY = img(_r, _p)

LIGHTS = {hx(c) for c in ('ffe08a', 'ffd860', 'ff9a40', 'fff2b0')}   # windows, lamps, embers, the digger's head lamp
HERO_LIGHTS = {hx(c) for c in ('fff2b0', 'ffd860')}
SW, SH, GY = 320, 132, 100           # scene size, ground top

TIMES = ['아침', '낮', '노을', '밤']
SKY = {'아침': 'f8dcc4', '낮': '8fcff0', '노을': 'e89a88', '밤': '232a4c'}
TINT_A = {'아침': (1.0, .92, .84), '낮': (1, 1, 1), '노을': (1.0, .78, .70), '밤': (.42, .48, .74)}
# B: (shadow, light) for far/mid gradient map, tint for ground/props, tint for heroes
RAMP_B = {'아침': ('caa6c4', 'fde4cc'), '노을': ('8a5a8c', 'f6b48e'), '밤': ('1e2650', '56609c')}
TINT_B = {'아침': (1.0, .94, .88), '낮': (1, 1, 1), '노을': (1.0, .82, .74), '밤': (.46, .52, .78)}
HERO_B = {'아침': (1.0, .97, .94), '낮': (1, 1, 1), '노을': (1.0, .90, .84), '밤': (.72, .76, .92)}


def mul(im, t, keep_lights=False, lights=None):
    lights = lights or LIGHTS
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a or (keep_lights and (r, g, b) in lights): continue
            px[x, y] = (int(r * t[0]), int(g * t[1]), int(b * t[2]), a)
    return im


def gmap(im, ramp):
    lo, hi = hx(ramp[0]), hx(ramp[1]); im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a: continue
            l = min(1, max(0, ((.3 * r + .59 * g + .11 * b) / 255 - .45) / .5))
            px[x, y] = tuple(int(lo[i] + (hi[i] - lo[i]) * l) for i in range(3)) + (a,)
    return im


def glow(layer, sprite, at, color, radius, lights=None):
    """soft light (screen blend) around the light pixels of a sprite placed at `at`"""
    from PIL import ImageChops
    lights = lights or LIGHTS
    m = Image.new('L', layer.size); mp = m.load(); sp = sprite.load()
    for y in range(sprite.height):
        for x in range(sprite.width):
            if sp[x, y][3] and sp[x, y][:3] in lights:
                X, Y = at[0] + x, at[1] + y
                if 0 <= X < m.width and 0 <= Y < m.height: mp[X, Y] = 255
    m = m.filter(ImageFilter.GaussianBlur(radius)).point(lambda v: min(110, v * 4))
    light = Image.composite(Image.new('RGB', layer.size, hx(color)), Image.new('RGB', layer.size), m)
    rgb = ImageChops.screen(layer.convert('RGB'), light); rgb.putalpha(layer.getchannel('A')); layer.paste(rgb)


def scene(time, way):
    s = Image.new('RGBA', (SW, SH), hx(SKY[time]) + (255,))
    far, mid, edge = WORLD['hd_far_meadow'], WORLD['hd_mid_meadow'], WORLD['hd_edge_meadow']
    gtile = WORLD['ground_meadow']
    if way == 'A':
        t = TINT_A[time]; fx = lambda im: mul(im, t); hero = fx
    else:
        t = TINT_B[time]
        fx = lambda im: mul(im, t, keep_lights=True)
        bg = (lambda im: gmap(im, RAMP_B[time])) if time in RAMP_B else (lambda im: im)
        hero = lambda im: mul(im, HERO_B[time], keep_lights=True, lights=HERO_LIGHTS)
    half = lambda im: (lambda c: (c.putalpha(c.getchannel('A').point(lambda v: v // 2)), c)[1])(im.copy())
    farI = half(fx(far) if way == 'A' else bg(far)); midI = half(fx(mid) if way == 'A' else bg(mid))
    s.alpha_composite(farI, (0, GY + 4 - far.height)); s.alpha_composite(midI, (0, GY + 6 - mid.height))
    for x in range(0, SW, gtile.width): s.alpha_composite(fx(gtile).crop((0, 0, gtile.width, SH - GY)), (x, GY))
    s.alpha_composite(fx(edge), (0, GY - edge.height + 6))
    house, tree = WORLD['hd_house_0_2'], WORLD['hd_tree_meadow0']
    hp, tp = (14, GY + 2 - house.height), (96, GY + 2 - tree.height)
    s.alpha_composite(fx(tree), tp); s.alpha_composite(fx(house), hp)
    xs = 150
    heroes = [hero(h) for h in HEROES]
    for i, h in enumerate(heroes):
        s.alpha_composite(h, (xs + i * 30, GY + 4 - h.height))
    if ENEMY is not None:
        s.alpha_composite(fx(ENEMY).transpose(Image.FLIP_LEFT_RIGHT), (282, GY + 4 - ENEMY.height))
    if way == 'B' and time in ('노을', '밤'):
        glow(s, house, hp, 'ffd070', 4 if time == '밤' else 2)
        for i in (0, 3): glow(s, HEROES[i], (xs + i * 30, GY + 4 - HEROES[i].height), 'ffe8a0', 3 if time == '밤' else 1.5, HERO_LIGHTS)
        if time == '밤':
            rnd = random.Random(3)
            for _ in range(9):
                x, y = rnd.randint(4, SW - 4), rnd.randint(GY - 40, GY - 4)
                for dx, dy, a in ((0, 0, 255), (1, 0, 90), (-1, 0, 90), (0, 1, 90), (0, -1, 90)):
                    s.putpixel((x + dx, y + dy), Image.alpha_composite(Image.new('RGBA', (1, 1), s.getpixel((x + dx, y + dy))),
                                                                       Image.new('RGBA', (1, 1), (220, 250, 140, a))).getpixel((0, 0)))
    return s


def sheet(way, scale):
    pad, lab = 6, 14
    out = Image.new('RGBA', (SW * scale + pad * 2, (SH * scale + lab + pad) * 4 + pad), (40, 44, 56, 255))
    try:
        from PIL import ImageFont
        font = ImageFont.truetype(os.path.join(os.path.dirname(__file__), '..', '..', 'RatRpg', 'Assets', 'Resources', 'Fonts', 'Galmuri11.ttf'), 12)
    except Exception:
        font = None
    from PIL import ImageDraw
    d = ImageDraw.Draw(out)
    for i, t in enumerate(TIMES):
        y = pad + i * (SH * scale + lab + pad)
        d.text((pad, y), '%s  %s' % (way, t), fill=(240, 236, 220), font=font)
        out.alpha_composite(scene(t, way).resize((SW * scale, SH * scale), Image.NEAREST), (pad, y + lab))
    return out


if __name__ == '__main__':
    for way in 'AB':
        sheet(way, 2).save('/tmp/daynight_%s.png' % way)
    print('ok')
