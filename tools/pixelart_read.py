"""Read Core/PixelArt.cs back into sprites, in either form it has had, and fingerprint them.

  literal form (until 12-26):  Add("name", new Dictionary<char, string> { ... }, new[] { "row", "row", ... });
  row-table form (since):      private static readonly string[] R = { "row", ... };
                               Add("name", new Dictionary<char, string> { ... }, new[] { 12, 13, ... });

load(path)            -> {name: (rows, {char: hex or None})} in file order
fingerprint(path)     -> sha256 hex of every sprite (name, palette, rows), names sorted: equal for the two forms of the same art,
                         and equal to PixelArt.Fingerprint, which the unit test recomputes from what the game holds
python3 tools/pixelart_read.py <PixelArt.cs> [<other PixelArt.cs>]   prints count, size and fingerprint; with two files,
                         also whether every sprite is the same in both (names, palettes, rows) and what differs
"""
import hashlib
import re
import sys

_PAL = re.compile(r"\{'(.)', (null|\"[0-9a-f]{6}\")\}")
_LITERAL = re.compile(r'Add\("([^"]+)", new Dictionary<char, string> \{ (.*?) \}, new\[\]\s*\{\s*((?:"[^"]*",?\s*)+)\}\);', re.S)
_NUMBERED = re.compile(r'Add\("([^"]+)", new Dictionary<char, string> \{ (.*?) \}, new\[\] \{ ([0-9, ]+) \}\);')
_TABLE = re.compile(r'private static readonly string\[\] R =\s*\{(.*?)\n\s*\};', re.S)


def _pal(text):
    return {ch: (None if v == 'null' else v.strip('"')) for ch, v in _PAL.findall(text)}


def load(path):
    src = open(path, encoding='utf-8').read()
    out = {}
    table = _TABLE.search(src)
    if table:
        rows = re.findall(r'"([^"]*)"', table.group(1))
        for name, pal, nos in _NUMBERED.findall(src): out[name] = ([rows[int(n)] for n in nos.split(',')], _pal(pal))
    else:
        for name, pal, body in _LITERAL.findall(src): out[name] = (re.findall(r'"([^"]*)"', body), _pal(pal))
    return out


def fingerprint_of(sprites):
    """sprites: {name: (rows, {char: hex or None})}. The same bytes ContentTests.PixelArt_HoldsExactlyWhatArtPyDrew hashes."""
    h = hashlib.sha256()
    for name in sorted(sprites):
        rows, pal = sprites[name]
        h.update((name + '\n' + ','.join('%s=%s' % (c, pal[c] or 'null') for c in sorted(pal)) + '\n' + '\n'.join(rows) + '\n\n').encode('utf-8'))
    return h.hexdigest()


def fingerprint(path):
    return fingerprint_of(load(path))


if __name__ == '__main__':
    import os
    got = [load(p) for p in sys.argv[1:3]]
    for p, sp in zip(sys.argv[1:], got):
        print('%s: %d sprites, %d rows, %d bytes, fingerprint %s' % (p, len(sp), sum(len(r) for r, _ in sp.values()), os.path.getsize(p), fingerprint_of(sp)))
    if len(got) == 2:
        a, b = got
        diff = [n for n in sorted(set(a) | set(b)) if a.get(n) != b.get(n)]
        print('identical sprites (names, palettes, rows): %s' % ('YES' if not diff and list(a) == list(b) else 'NO'))
        if list(a) != list(b) and not diff: print('  (the same sprites in another order)')
        for n in diff[:20]: print('  differs: ' + n + ('' if n in a and n in b else ' (only in one file)'))
        sys.exit(1 if diff else 0)
