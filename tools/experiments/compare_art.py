"""Before / after sheets for art changes: the same sprite names read from two PixelArt.cs files, side by side.

python3 tools/experiments/compare_art.py <old PixelArt.cs> <new PixelArt.cs> <out.png> <title> name [name ...] [--scale 6] [--cols 4]
Each cell: old on the left, new on the right, on a light and on a dark backdrop. A name missing on one side is left empty.
"""
import re
import sys
from PIL import Image, ImageDraw

ADD = re.compile(r'Add\("([^"]+)", new Dictionary<char, string> \{ (.*?) \}, new\[\]\s*\{(.*?)\}\);', re.S)


def load(path):
    out = {}
    for name, pal, rows in ADD.findall(open(path, encoding='utf-8').read()):
        p = {}
        for ch, v in re.findall(r"\{'(.)', (null|\"[0-9a-f]{6}\")\}", pal): p[ch] = None if v == 'null' else v.strip('"')
        out[name] = (re.findall(r'"([^"]*)"', rows), p)
    return out


def paint(img, ox, oy, sprite, s):
    rows, pal = sprite
    d = ImageDraw.Draw(img)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = pal.get(ch)
            if c: d.rectangle([ox + x * s, oy + y * s, ox + (x + 1) * s - 1, oy + (y + 1) * s - 1], fill=tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,))


def main():
    a = sys.argv[1:]
    scale, cols = 6, 4
    if '--scale' in a: i = a.index('--scale'); scale = int(a[i + 1]); del a[i:i + 2]
    if '--cols' in a: i = a.index('--cols'); cols = int(a[i + 1]); del a[i:i + 2]
    old, new, out, title, names = load(a[0]), load(a[1]), a[2], a[3], a[4:]
    def size(n):
        ws = [len(sp[n][0][0]) for sp in (old, new) if n in sp]; hs = [len(sp[n][0]) for sp in (old, new) if n in sp]
        return (max(ws), max(hs)) if ws else (8, 8)
    cw = max(size(n)[0] for n in names) * scale * 2 + 30
    ch = max(size(n)[1] for n in names) * scale + 12
    rows_n = (len(names) + cols - 1) // cols
    img = Image.new('RGBA', (cols * cw + 10, 26 + rows_n * (ch * 2 + 18)), (240, 236, 224, 255))
    d = ImageDraw.Draw(img)
    d.text((8, 6), title + '   (left: before, right: after; x%d)' % scale, fill=(0, 0, 0, 255))
    for k, n in enumerate(names):
        x, y = 5 + (k % cols) * cw, 26 + (k // cols) * (ch * 2 + 18)
        d.text((x + 2, y), n, fill=(0, 0, 0, 255))
        d.rectangle([x, y + 14 + ch, x + cw - 6, y + 14 + ch * 2 - 1], fill=(40, 44, 60, 255))
        w, h = size(n)
        for j, sp in enumerate((old, new)):
            if n not in sp: continue
            sw, sh = len(sp[n][0][0]), len(sp[n][0])
            ox = x + 6 + j * (w * scale + 12) + (w - sw) * scale // 2
            for oy in (y + 14 + 6 + (h - sh) * scale, y + 14 + ch + 6 + (h - sh) * scale): paint(img, ox, oy, sp[n], scale)
    img.save(out)
    print(out, img.size)


main()
