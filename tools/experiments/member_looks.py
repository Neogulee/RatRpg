"""What Core/MemberLook makes of a Look number, drawn from the same art and the same colour tables (read out of
MemberLook.cs), to look at many teahouse rats at once without running the game.

python3 tools/experiments/member_looks.py <out.png> [--scale 4] [--per 12] [--old]
  one row per class, the founder first, then <per> rats with Look = what Game.AddMember gives ids 1..: id * 2654435761 % 100000.
  --old draws them the way they looked before 12-26 (colours only: the founder's hair shape and dress).
"""
import os
import re
import sys
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
import heroes_tea as ht

SRC = open(os.path.join(HERE, '..', '..', 'RatRpg', 'Assets', 'Scripts', 'Core', 'MemberLook.cs'), encoding='utf-8').read()


def _table(name):
    body = SRC[SRC.index('private static readonly string[]' + name):]
    body = body[body.index('{'):body.index('};')]
    return body


def _pairs(name):
    return [re.findall(r'"([0-9a-f]{6})"', row) for row in re.findall(r'new\[\] \{([^{}]*)\}', _table(name))]


FUR, HAIR = _pairs('[] Fur'), _pairs('[] Hair')
OWN_EYES = re.findall(r'"([0-9a-f]{6})"', _table(' OwnEyes'))
EYES = re.findall(r'"([0-9a-f]{6})"', _table(' Eyes'))
_out = _pairs('[][] Outfit')
OUTFIT, i = [], 0
for cls in range(4):                                         # four classes x four outfits, in file order
    OUTFIT.append(_out[i:i + 4]); i += 4


def parts(cls, look, old=False):
    look = abs(look)
    fur, hair, eyes = look % len(FUR), (look // len(FUR)) % len(HAIR), (look // (len(FUR) * len(HAIR))) % len(EYES)
    if fur == 0 and hair == cls: fur = 1 + look // (len(FUR) * len(HAIR) * len(EYES)) % (len(FUR) - 1)
    if old: return fur, hair, eyes, 0, 0
    mix = (look * 2654435761) & 0xffffffff
    return fur, hair, eyes, (mix >> 9) % ht.styles(ht.HEROES[cls]), (mix >> 17) % 4


def member(cls, look, pose='idle', mood='open', old=False, scale=4):
    """-> RGBA image of that rat (None look = the founder)."""
    key = ht.HEROES[cls]
    if look is None: return ht.build(key, pose, mood).image(scale)
    fur, hair, eyes, style, outfit = parts(cls, look, old)
    fr = ht.build(key, pose, mood, style=style)
    swap = {FUR[0][0]: FUR[fur][0], FUR[0][1]: FUR[fur][1], HAIR[cls][0]: HAIR[hair][0], HAIR[cls][1]: HAIR[hair][1], OWN_EYES[cls]: EYES[eyes]}
    for a, b in zip(OUTFIT[cls][0], OUTFIT[cls][outfit]): swap[a] = b
    fr.g = [[swap.get(c, c) for c in row] for row in fr.g]
    return fr.image(scale)


if __name__ == '__main__':
    a = sys.argv[1:]
    scale, per, old = 4, 12, '--old' in a
    if old: a.remove('--old')
    if '--scale' in a: i = a.index('--scale'); scale = int(a[i + 1]); del a[i:i + 2]
    if '--per' in a: i = a.index('--per'); per = int(a[i + 1]); del a[i:i + 2]
    cw, ch = (ht.W + 3) * scale, (ht.H + 4) * scale
    sh = Image.new('RGBA', (cw * (per + 1) + 8, ch * 4 + 8), (236, 238, 242, 255))
    d = ImageDraw.Draw(sh)
    for cls in range(4):
        sh.alpha_composite(member(cls, None, scale=scale), (4, 4 + cls * ch))
        d.line([cw + 1, 4 + cls * ch, cw + 1, 4 + cls * ch + ht.H * scale], fill=(150, 150, 160, 255))
        for j in range(per):
            look = (1 + cls * per + j) * 2654435761 % 100000
            sh.alpha_composite(member(cls, look, old=old, scale=scale), (4 + (j + 1) * cw, 4 + cls * ch))
    sh.save(a[0]); print(a[0], sh.size)
