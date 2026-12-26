import os
import random
# Generates RatRpg/Assets/Scripts/Core/PixelArt.cs and a preview PNG.
import sys
from PIL import Image

PAL_COMMON = {
 '.': None, 'k': '2b1d24', 'f': 'f6dcc8', 's': 'e2b9a0', 'e': 'b8aeb8', 'E': '8d8390', 'p': 'f2a0b0',
 'w': 'ffffff', 'b': '1a1220', 'r': 'd9475a', 't': 'e8a8b4', 'm': 'b8c4d0', 'M': '7d8a99', 'g': '9a6a3c', 'G': '6b4423',
 'y': 'ffd75e', 'o': 'f08a3c', 'l': '7fd06a', 'L': '3e8f4a', 'u': '6fb6ff',
}

# ---- rat-folk heroes (20x22), facing right. h=hair, c=cloth, d=cloth dark, x=accent
HERO_BASE = [
"....................",
"..kkk.........kkk...",
".keeek.......keeek..",
".kepek.......kepek..",
".kepeekkkkkkkeepek..",
"..keekhhhhhhhkeek...",
"...khhhhhhhhhhhk....",
"..khhhffffffhhhhk...",
"..khhffffffffffhk...",
"..khfffffffffffk....",
"..kffbwffffbwfffk...",
"..kffbbffffbbfffk...",
"..kfpfffffffffpfk...",
"...kfffffkffffk.....",
"....kkfffffffkk.....",
"....kcccxxxccck.....",
"...kfcccccccccfk....",
"...kfkccdddcckfk....",
"....kcccccccccktt...",
"....kddkkkkkddk..t..",
"....kssk...kssk.t...",
"....kkkk...kkkk.....",
]

HEROES = {
 # key: (hair, cloth, clothDark, accent, extra overlay rows)
 'digger':    ('8a5a3a', 'a8743c', '6e4a24', 'ffd75e'),
 'slinger':   ('c94f4f', '4f8a52', '2f5a34', 'e8e0c0'),
 'herbalist': ('f0e6d0', '7fb6d9', '4a7fa3', 'f2a0b0'),
 'embermage': ('3c3550', '8a4fb0', '5a2f7a', 'ff8a3c'),
}

# weapon overlays drawn on top: list of (x, y, char)
def line(x0, y0, x1, y1, ch):
    pts = []
    n = max(abs(x1-x0), abs(y1-y0))
    for i in range(n+1):
        x = round(x0 + (x1-x0)*i/max(1,n)); y = round(y0 + (y1-y0)*i/max(1,n))
        pts.append((x, y, ch))
    return pts

WEAPONS = {
 'digger': line(17, 9, 17, 19, 'G') + [(15,8,'m'),(16,8,'m'),(17,8,'m'),(18,8,'m'),(19,9,'m'),(14,9,'m')],  # shovel/pick
 'slinger': line(16, 13, 18, 10, 'G') + [(19,9,'g'),(18,9,'g'),(19,10,'M')],
 'herbalist': line(17, 7, 17, 20, 'g') + [(16,6,'l'),(17,5,'l'),(18,6,'l'),(17,6,'L'),(16,7,'L'),(18,7,'L')],
 'embermage': line(17, 8, 17, 20, 'G') + [(17,6,'o'),(16,7,'o'),(18,7,'o'),(17,7,'y'),(17,5,'r')],
}

# ---- enemies 16x16 shapes. a=main, A=dark, z=detail
SHAPES = {
 'bug': [
  "................",
  "................",
  "....k......k....",
  ".....k....k.....",
  "......kkkk......",
  "....kkAAAAkk....",
  "...kAaaaaaaAk...",
  "..kAaazaazaaAk..",
  "..kaaaaaaaaaak..",
  "..kAaaazzaaaAk..",
  "..kaaaaaaaaaak..",
  "...kAaaaaaaAk...",
  "..k.kkkkkkkk.k..",
  ".k..k..k..k...k.",
  "................",
  "................"],
 'blob': [
  "................",
  "................",
  "................",
  "......kkkk......",
  "....kkaaaakk....",
  "...kaaaaaaaak...",
  "..kaazaaaazaak..",
  "..kawbaaaawbak..",
  ".kaaaaaaaaaaaak.",
  ".kaaaaakkaaaaak.",
  ".kAaaaaaaaaaaAk.",
  ".kAAaaaaaaaaAAk.",
  "..kAAAAAAAAAAk..",
  "...kkkkkkkkkk...",
  "................",
  "................"],
 'bird': [
  "................",
  "................",
  "......kkkk......",
  ".....kaaaak.....",
  "....kawbaaak....",
  "....kaaaaaakyy..",
  "...kAaaaaaaky...",
  "..kAAaazzaaak...",
  ".kAAAazzzaaak...",
  ".kAAaaazzaaak...",
  "..kkAaaaaaak....",
  "....kaaaaak.....",
  ".....kkkkk......",
  "......y.y.......",
  ".....yy.yy......",
  "................"],
 'beast': [
  "................",
  "..kk......kk....",
  "..kak....kak....",
  "..kaakkkkaak....",
  "..kaaaaaaaak....",
  ".kaawbaaawbak...",
  ".kaaaaazaaaak...",
  ".kaaaazzzaaak...",
  "..kaaaaaaaak..k.",
  "..kzzzzzzzzk.kak",
  ".kazzzzzzzzakak.",
  ".kAzzzzzzzzAk...",
  "..kzzzzzzzzk....",
  "..kAAk..kAAk....",
  "..kkkk..kkkk....",
  "................"],
 'snake': [
  "................",
  "................",
  "..........kkk...",
  ".........kaaak..",
  "........kawbak..",
  "........kaaaakrr",
  "........kaaak...",
  "....kkkkkaak....",
  "...kaazzaaak....",
  "..kaak.kkkk.....",
  "..kaak..........",
  "..kaazkkkkkkk...",
  "...kaazzaazzak..",
  "....kkkkkkkkk...",
  "................",
  "................"],
 'bat': [
  "................",
  "................",
  "................",
  "......k..k......",
  "k....kakkak....k",
  "kk..kaaaaaak..kk",
  "kAk.kawbbwak.kAk",
  "kAAkkaaaaaakkAAk",
  "kAAAkaazzaakAAAk",
  ".kAAAkaaaakAAAk.",
  "..kAAkkaakkAAk..",
  "...kk..kk..kk...",
  "................",
  "................",
  "................",
  "................"],
 'owl': [
  "................",
  "...k........k...",
  "...kk......kk...",
  "...kakkkkkkak...",
  "..kaaaaaaaaaak..",
  "..kawwbaawwbak..",
  "..kawbbaawbbak..",
  "..kaaaayyaaaak..",
  ".kAaaaayyaaaaAk.",
  ".kAAzazazazaAAk.",
  ".kAAazazazaaAAk.",
  "..kAAzazazaAAk..",
  "...kAAAAAAAAk...",
  "....kkyykyyk....",
  "......y...y.....",
  "................"],
 'golem': [
  "................",
  "....kkkkkkkk....",
  "...kAAAAAAAAk...",
  "...kAyAAAAyAk...",
  "...kAAAAAAAAk...",
  "..kkkkkkkkkkkk..",
  ".kaaaaaaaaaaaak.",
  ".kaAaaazzaaaAak.",
  ".kaAaazzzzaaAak.",
  ".kkkaaaaaaaakkk.",
  "...kaaAAAAaak...",
  "...kaak..kaak...",
  "...kAAk..kAAk...",
  "...kkkk..kkkk...",
  "................",
  "................"],
}

# attack poses (one frame per shape). Same canvas and facing as the idle shape:
# most shapes face left (toward the heroes); bird/snake face right and are flipped at runtime.
SHAPES_ATK = {
 'bug': [  # rears up, mandibles snap forward
  "................",
  "..k.............",
  "...k.....k......",
  "....k...k.......",
  ".....kkkk.......",
  "...kkAAAAkk.....",
  "k.kAaaaaaaAk....",
  "kkAaazaazaaAk...",
  "wkaaaaaaaaaak...",
  "kkAaaazzaaaAk...",
  "k.kaaaaaaaaak...",
  "..kkAaaaaaaAk...",
  ".k.kkkkkkkkk.k..",
  "k..k..k..k...k..",
  "................",
  "................"],
 'blob': [  # squashes forward, mouth wide open
  "................",
  "................",
  "................",
  "................",
  "....kkkkk.......",
  "..kkaaaaakk.....",
  ".kaaaaaaaaakk...",
  "kaazaaaazaaaak..",
  "kawbaaaawbaaak..",
  "kaaakkkkaaaaaak.",
  "kaaakrrkaaaaaak.",
  "kAaaakkkaaaaaAk.",
  "kAAaaaaaaaaaAAk.",
  ".kAAAAAAAAAAAk..",
  "..kkkkkkkkkkk...",
  "................"],
 'bird': [  # wings up, beak jabs forward
  "................",
  ".kkk............",
  ".kAAkk.kkkk.....",
  "..kAAAkaaaak....",
  "...kAAawbaaak...",
  "....kAaaaaaakyyw",
  "....kAaaaaaakyy.",
  "...kAaaazzaak...",
  "...kaaazzzaak...",
  "...kaaaazzaak...",
  "....kkaaaaak....",
  ".....kaaaaak....",
  "......kkkkk.....",
  ".......y.y......",
  "......yy.yy.....",
  "................"],
 'beast': [  # leans in, paw raised with claws, mouth open
  "................",
  "..kk......kk....",
  "..kak....kak....",
  "..kaakkkkaak....",
  "..kaaaaaaaak....",
  ".kaawbaaawbak...",
  ".kaaaaazaaaak...",
  ".kaaaakrrkaak...",
  "w.kaaakkkaak..k.",
  "kkkzzzzzzzzk.kak",
  "wakzzzzzzzzakak.",
  "kkAzzzzzzzzAk...",
  "..kzzzzzzzzk....",
  "..kAAk..kAAk....",
  "..kkkk..kkkk....",
  "................"],
 'snake': [  # strikes forward, jaws open with fangs
  "................",
  "................",
  "................",
  "................",
  "................",
  "...........kkk..",
  "..........kaaak.",
  "....kkkk.kawbaak",
  "...kaazzkaaaaakw",
  "..kaak..kaakrr..",
  "..kaak..kaaakkw.",
  "..kaazkkkaak....",
  "...kaazzaazzak..",
  "....kkkkkkkkk...",
  "................",
  "................"],
 'bat': [  # wings flung up, fangs bared
  "................",
  "k..............k",
  "kk............kk",
  "kAk...k..k...kAk",
  "kAAk.kakkak.kAAk",
  "kAAAkaaaaaakAAAk",
  ".kAAkabwwbakAAk.",
  "..kAkaaaaaakAk..",
  "...kkakrrkakk...",
  ".....kwaawk.....",
  "......kaak......",
  ".......kk.......",
  "................",
  "................",
  "................",
  "................"],
 'owl': [  # wings spread, glaring, beak open
  "................",
  "...k........k...",
  "...kk......kk...",
  "...kakkkkkkak...",
  "..kaaaaaaaaaak..",
  "..kabwwaawwbak..",
  "..kabbbaabbbak..",
  "k.kaaaayyaaaak.k",
  "AkAaaaarraaaaAkA",
  "AAAAzazazazaAAAA",
  "kAAAazazazaaAAAk",
  ".k.kAzazazaAk.k.",
  "...kAAAAAAAAk...",
  "....kkyykyyk....",
  "......y...y.....",
  "................"],
 'golem': [  # punches forward, eyes flare red
  "................",
  ".....kkkkkkkk...",
  "....kAAAAAAAAk..",
  "....kArAAAArAk..",
  "....kAAAAAAAAk..",
  "...kkkkkkkkkkkk.",
  "kkkkaaaaaaaaaaak",
  "kwAAaaaazzaaaAak",
  "kwAkaaazzzzaaAak",
  "kkkkkaaaaaaaakkk",
  "....kaaAAAAaak..",
  "....kaak..kaak..",
  "....kAAk..kAAk..",
  "....kkkk..kkkk..",
  "................",
  "................"],
}

# named bosses get their own attack pose (built from the shape's attack frame + a signature move)
def shifted(rows, dx):
    w = len(rows[0])
    out = []
    for r in rows:
        r2 = ('.' * dx + r)[:w] if dx >= 0 else (r[-dx:] + '.' * (-dx))
        out.append(r2)
    return out

def overlay(rows, pts):
    g = [list(r) for r in rows]
    for (x, y, ch) in pts:
        if 0 <= y < len(g) and 0 <= x < len(g[0]): g[y][x] = ch
    return [''.join(r) for r in g]

BOSS_ATK = {
 # Toad Chief: tongue lash out of the open mouth
 'toad_chief': overlay(SHAPES_ATK['blob'], [(x, 9, 'r') for x in range(0, 4)] + [(x, 10, 'r') for x in range(0, 5)]
                      + [(0, 8, 'r'), (1, 8, 'r'), (0, 11, 'r'), (1, 11, 'r'), (4, 9, 'k'), (5, 10, 'k')]),
 # Spider Queen: spits venom drops ahead of her mandibles
 'spider_queen': overlay(SHAPES_ATK['bug'], [(0, 4, 'l'), (1, 5, 'L'), (2, 3, 'l'), (0, 10, 'l'), (1, 11, 'L'), (2, 4, 'L'), (1, 3, 'l'), (0, 14, 'L'), (1, 14, 'l'), (2, 14, 'l'), (0, 13, 'l')]),
 # Sewer Eel (faces right): chomps with a splash of sewer water
 'sewer_croc': overlay(SHAPES_ATK['snake'], [(15, 4, 'u'), (14, 3, 'u'), (12, 2, 'u'), (15, 11, 'u'), (14, 12, 'u'), (13, 13, 'u'),
                                             (1, 13, 'u'), (0, 12, 'u')]),
 # Cat Captain: steps in and swings a sword (tail tucked away)
 'cat_captain': overlay(shifted(SHAPES['beast'], 2), [
                        (1, 1, 'w'), (1, 2, 'm'), (1, 3, 'm'), (1, 4, 'm'), (1, 5, 'm'), (1, 6, 'm'), (1, 7, 'm'),  # raised blade
                        (0, 2, 'k'), (0, 3, 'k'), (0, 4, 'k'), (0, 5, 'k'), (0, 6, 'k'), (0, 7, 'k'),
                        (2, 2, 'k'), (2, 3, 'k'), (2, 4, 'k'), (2, 5, 'k'), (2, 6, 'k'), (2, 7, 'k'),
                        (0, 8, 'y'), (1, 8, 'y'), (2, 8, 'y'), (1, 9, 'G'), (0, 9, 'k'), (2, 9, 'a'), (3, 9, 'a'),  # guard, grip, paw
                        (2, 10, 'k'), (3, 10, 'k'),
                        (5, 4, 'k'), (6, 4, 'k'), (11, 4, 'k'), (12, 4, 'k'),                    # angry brows
                        (8, 7, 'k'), (9, 7, 'w'), (10, 7, 'k')]),                                  # bared fang
 # Great Owl: both wings thrown up overhead for a gust
 'great_owl': [
  "k..............k",
  "Ak.k........k.kA",
  "AAkkk......kkkAA",
  "AAAkakkkkkkakAAA",
  ".AAkaaaaaaaakAA.",
  "..kabwwaawwbak..",
  "..kabbbaabbbak..",
  "..kaaaayyaaaak..",
  ".kAaaaarraaaaAk.",
  ".kAAzazazazaAAk.",
  ".kAAazazazaaAAk.",
  "..kAAzazazaAAk..",
  "...kAAAAAAAAk...",
  "....kkyykyyk....",
  "......y...y.....",
  "................"],
}

ENEMIES = {
 # key: (shape, main, dark, detail)
 'beetle':      ('bug',   '4f7a3a', '2e4a22', '9fd06a'),
 'slug':        ('blob',  'c8b25a', '8a7a30', 'f0e090'),
 'sparrow':     ('bird',  'a07850', '6a4a2a', 'f0e0c0'),
 'toad_chief':  ('blob',  '6aa04a', '3a6a2a', 'f0d060'),
 'shroomling':  ('blob',  'd9475a', '8a2a36', 'ffffff'),
 'spider':      ('bug',   '5a4a6a', '332a40', 'd04a6a'),
 'mole_bandit': ('beast', '6a5a50', '40342c', '3a3a5a'),
 'spider_queen':('bug',   '7a3a8a', '4a1a5a', 'ffd75e'),
 'roach':       ('bug',   '7a4a2a', '4a2a12', 'c08a5a'),
 'sludge':      ('blob',  '6a9a6a', '3a5a3a', 'a0d0a0'),
 'trap_golem':  ('golem', '8a8a9a', '5a5a6a', 'd0a040'),
 'sewer_croc':  ('snake', '4a8a5a', '2a5a3a', 'f0f0d0'),
 'cat_soldier': ('beast', 'e0a060', 'a06a30', '7d8a99'),
 'cat_archer':  ('beast', '606070', '3a3a48', '4f8a52'),
 'furball':     ('blob',  'f0e6d0', 'c0b090', 'f2a0b0'),
 'cat_captain': ('beast', 'f0f0f0', 'b0b0b8', 'd9475a'),
 'bat':         ('bat',  '4a3a5a', '2a1a3a', 'd04a6a'),
 'snake':       ('snake', '8a9a3a', '5a6a1a', 'f0e060'),
 'owl_sage':    ('owl',  '9a7a5a', '6a4a2a', '6fb6ff'),
 'great_owl':   ('owl',  'c8b8a0', '8a7a60', 'ffd75e'),
 # 12-25: a fourth species per biome, each on a new silhouette (tools/enemies36.py)
 'hopper':      ('hopper', '8ab84a', '5a8a2a', 'e8d080'),
 'puffball':    ('puff',  'c8a0d8', '8a6aa0', 'fff2b0'),
 'piranha':     ('fish',  '5a8ab0', '3a5a80', 'f0f0d0'),
 'empty_armor': ('armor', '9aa0b0', '6a7080', 'd9475a'),
 'wisp':        ('wisp',  '8ad8f0', '4a9ac0', 'ffffff'),
 # 12-25: each biome's golden runaway (BiomeDef.Rare)
 'gold_beetle': ('bug',   'f2c040', 'c8962a', 'fff2b0'),
 'gold_shroom': ('blob',  'f2c040', 'c8962a', 'ffffff'),
 'gold_fish':   ('fish',  'f2c040', 'c8962a', 'fff2b0'),
 'lucky_cat':   ('beast', 'f2c040', 'c8962a', 'd9475a'),
 'gold_bat':    ('bat',   'f2c040', 'c8962a', 'fff2b0'),
}

# props
PROPS = {
 'cart': ([
  "....................",
  "......kkkkkk........",
  ".....kyyyyyyk.......",
  "....kyyoyyyoyk......",
  "...kyyyyyyyyyyk.....",
  "..kkkkkkkkkkkkkk.kk.",
  "..kgggggggggggggkGk.",
  "..kgGGgggggggGGgkk..",
  "..kggggggggggggggk..",
  "...kkkkkkkkkkkkkk...",
  "...kmk.......kmk....",
  "..kmMmk.....kmMmk...",
  "...kmk.......kmk....",
  "....k.........k.....",
  ], {}),
 'crown': ([
  "k.k.k.k",
  "kykykyk",
  "kyyyyyk",
  "kyryryk",
  "kkkkkkk",
 ], {}),
 'acorn': ([
  "...kk...",
  "..kGGk..",
  ".kGGGGk.",
  ".kkkkkk.",
  ".kgggok.",
  ".kggggk.",
  "..kggk..",
  "...kk...",
 ], {}),
 # boss trophies (12-25), 12x12: toad drum, queen's silk, croc tooth, captain's bell, owl feather
 'trophy_drum': ([
  "............",
  ".kkkkkkkkkk.",
  "kffffffffffk",
  "kkkkkkkkkkkk",
  "krgrgrgrgrgk",
  "kgrgrgrgrgrk",
  "krgrgrgrgrgk",
  "kgrgrgrgrgrk",
  "kkkkkkkkkkkk",
  "kGGGGGGGGGGk",
  ".kkkkkkkkkk.",
  "............",
 ], {}),
 'trophy_silk': ([
  "...kkkkkk...",
  "..kGGGGGGk..",
  "..kkkkkkkk..",
  ".kwewewewek.",
  ".kewewewewk.",
  ".kwewewewek.",
  ".kewewewewk.",
  ".kwewewewek.",
  "..kkkkkkkk..",
  "..kGGGGGGk..",
  "...kkkkkk.kw",
  "..........wk",
 ], {}),
 'trophy_tooth': ([
  "............",
  ".kkkkkkkkkk.",
  ".kffffffffk.",
  ".kfwwwwwwsk.",
  "..kfwwwwsk..",
  "..kfwwwwsk..",
  "...kfwwsk...",
  "...kfwwsk...",
  "....kfsk....",
  "....kfsk....",
  ".....kk.....",
  "............",
 ], {}),
 'trophy_bell': ([
  ".....kk.....",
  "....kyyk....",
  "...kkkkkk...",
  "..kyyyyyyk..",
  ".kyywyyyyok.",
  ".kywyyyyyok.",
  ".kyyyyyyyok.",
  ".kyyyyyyook.",
  "kkkkkkkkkkkk",
  "kyyyykkyyyok",
  ".kkkkkkkkkk.",
  "............",
 ], {}),
 'trophy_feather': ([
  ".........kk.",
  ".......kkGgk",
  "......kGgwgk",
  ".....kGgwggk",
  "....kGgwggk.",
  "...kGgwggk..",
  "..kGgwggk...",
  "..kgwggk....",
  ".kkgggk.....",
  ".kwkkk......",
  "kwk.........",
  "kk..........",
 ], {}),
 # zone-boss temperament badges (12-25), 7x7
 'elite_swift': ([
  "..kkk..",
  ".kyyk..",
  "kyykkk.",
  "kyyyyyk",
  ".kkkyyk",
  "..kyyk.",
  "..kkk..",
 ], {}),
 'elite_giant': ([
  ".kkkkk.",
  "kMmmmMk",
  "kmwmwmk",
  "kmmmmmk",
  "kmkkkmk",
  "kMmmmMk",
  ".kkkkk.",
 ], {}),
 'elite_caller': ([
  "k....kk",
  "kk.kkyk",
  "kykyyyk",
  "kyyyyok",
  "kykyyyk",
  "kk.kkyk",
  "k....kk",
 ], {}),
 'elite_thorned': ([
  "k..k..k",
  ".krkrk.",
  ".krrrk.",
  "krrwrrk",
  ".krrrk.",
  ".krkrk.",
  "k..k..k",
 ], {}),
 'elite_mending': ([
  "..kkk..",
  "..klk..",
  "kkklkkk",
  "klllllk",
  "kkklkkk",
  "..klk..",
  "..kkk..",
 ], {}),
 'elite_splitting': ([
  ".kk.kk.",
  "kllkllk",
  "klLkLlk",
  ".kk.kk.",
  "..k.k..",
  ".kLkLk.",
  ".kk.kk.",
 ], {}),
 'elite_frenzied': ([
  "k.....k",
  "rk...kr",
  "krk.krk",
  "krrkrrk",
  ".kwrwk.",
  ".krrrk.",
  "..kkk..",
 ], {}),
 'elite_draining': ([
  "...k...",
  "..krk..",
  "..krk..",
  ".krrrk.",
  "krwrrrk",
  "krrrrrk",
  ".kkkkk.",
 ], {}),
 'elite_stubborn': ([
  ".kk.kk.",
  "krrkrrk",
  "krrwrrk",
  "krwkwrk",
  ".krwrk.",
  "..krk..",
  "...k...",
 ], {}),
 'elite_warded': ([
  "kkkkkkk",
  "kuuwuuk",
  "kuwwwuk",
  "kuuwuuk",
  ".kuuuk.",
  "..kuk..",
  "...k...",
 ], {}),
 'armor': ([
  "kkkkkk",
  "kmmmMk",
  "kmwmMk",
  "kmmmMk",
  ".kmMk.",
  "..kk..",
 ], {}),
 'poison': ([
  "..k...",
  ".klk..",
  "kllLk.",
  "klllLk",
  "kllLLk",
  ".kkkk.",
 ], {}),
 'pebble': ([
  ".kk.",
  "kMmk",
  "kMMk",
  ".kk.",
 ], {}),
 'fireball': ([
  "..yy..",
  ".yooy.",
  "yorroy",
  "yorroy",
  ".yooy.",
  "..yy..",
 ], {}),
 'sparkle': ([
  "..l..",
  "..l..",
  "llwll",
  "..l..",
  "..l..",
 ], {}),
 'shieldfx': ([
  "..uuuu..",
  ".u....u.",
  "u......u",
  "u......u",
  "u......u",
  ".u....u.",
  "..uuuu..",
 ], {}),
 'deco_grass': ([
  "..L.....L.",
  ".LlL.L.LlL",
  "LllLLlLLll",
 ], {}),
 'deco_flower': ([
  ".ryr.",
  "..L..",
  ".LL..",
 ], {}),
 'deco_mushroom': ([
  ".kkkk.",
  "krwrrk",
  "krrrwk",
  ".kffk.",
  ".kffk.",
 ], {}),
 'deco_pipe': ([
  "kkkkkkkk",
  "kMmmmmMk",
  "kkkkkkkk",
  ".kmmMk..",
  ".kmmMk..",
  ".kmmMk..",
 ], {}),
 'deco_drip': ([
  ".u.",
  "uuu",
  ".u.",
 ], {}),
 'deco_banner': ([
  "kkkkk",
  "krrrk",
  "kryrk",
  "krrrk",
  "kr.rk",
  "k...k",
 ], {}),
 'deco_brick': ([
  "kkkkkkkk",
  "kMMkMMMk",
  "kkkkkkkk",
  "kMMMkMMk",
  "kkkkkkkk",
 ], {}),
 'deco_star': ([
  ".y.",
  "yyy",
  ".y.",
 ], {}),
 'deco_cloud': ([
  "....WWWW.........",
  "..WWWWWWWW.WWW...",
  ".WWWWWWWWWWWWWWW.",
  "WWWWWWWWWWWWWWWWW",
  "cWWWWWWWWWWWWWWWc",
  ".ccccccccccccccc.",
 ], {'W': 'f4fbff', 'c': 'd2e6f2'}),
 'deco_hill': ([
  "........hhhhh..............",
  ".....hhhhhhhhhhh...........",
  "...hhhhhhhhhhhhhhhh..hhhh..",
  ".hhhhhhhhhhhhhhhhhhhhhhhhhh",
  "hhhhhhhhhhhhhhhhhhhhhhhhhhh",
 ], {'h': '7fbf8c'}),
 'deco_moon': ([
  ".yyy.",
  "yyy..",
  "yy...",
  "yyy..",
  ".yyy.",
 ], {}),
 'deco_rock': ([
  "..kkk..",
  ".kMmmk.",
  "kMmmmmk",
  "kkkkkkk",
 ], {}),
 'hat_flower': ([
  "..r.r....",
  ".ryryr...",
  "..rrr.L..",
  "...L.LL..",
 ], {}),
 'hat_leaf': ([
  "....LL...",
  "..LLlL...",
  ".LllLL...",
  "LllL.....",
 ], {}),
 'hat_acorn': ([
  "....G....",
  ".kGGGGGk.",
  "kGgGgGgGk",
  "kkkkkkkkk",
 ], {}),
 'hat_beret': ([
  "....k....",
  ".krrrrrk.",
  "krrrrrrrk",
  ".kkkkkkk.",
 ], {}),
 'hat_helmet': ([
  "..kkkkk..",
  ".kmmmmMk.",
  "kmmwmmmMk",
  "kMMMMMMMk",
 ], {}),
 'hat_wizard': ([
  ".....kk..",
  "....kuuk.",
  "...kuyuk.",
  "..kuuuuk.",
  ".kuuuuuuk",
  "kkkkkkkkk",
 ], {}),
 'hat_bow': ([
  "kk.....kk",
  "kpk.k.kpk",
  "kppkpkppk",
  "kpk.k.kpk",
  "kk.....kk",
 ], {}),
 'hat_crown': ([
  "k..k..k..",
  "ky.ky.ky.",
  "kyykyyky.",
  "kyryyryk.",
  "kkkkkkkk.",
 ], {}),
 'hat_feather': ([
  "......wu.",
  ".....wuk.",
  "....wuk..",
  "..kkukkk.",
  ".kMMMMMk.",
  "kkkkkkkkk",
 ], {}),
 'hat_halo': ([
  "..yyyyy..",
  ".y.....y.",
  "..yyyyy..",
  ".........",
  ".........",
 ], {}),
 'hat_laurel': ([   # lap 1 (Ancient): a wreath of old gold-veined leaves
  "L.L...L.L",
  "lLlL.LlLl",
  ".lLlLlLl.",
  "..yyyyy..",
 ], {}),
 'hat_horns': ([    # lap 2 (Legendary): a horned helm
  "k.......k",
  "Hk.....kH",
  "kHk...kHk",
  ".kHkkkHk.",
  ".kmmmmMk.",
  "kmmwmmmMk",
  "kMMMMMMMk",
 ], {'H': 'f0e0c0'}),
 'hat_tiara': ([    # lap 3 (Mythic): a star tiara
  "....y....",
  "...yyy...",
  "..yywyy..",
  "...yyy...",
  "..y.u.y..",
  "kyyyyyyyk",
 ], {}),
 'deco_clover': ([   # meadow ground
  ".ll.ll.",
  "lLlllLl",
  ".llLll.",
  "..lLl..",
  "...L...",
 ], {}),
 'deco_butterfly': ([   # meadow sky
  "pp.pp",
  "ptktp",
  ".pkp.",
  "pp.pp",
 ], {}),
 'deco_fern': ([   # mushroom grove ground
  "..L.....",
  ".L.L..L.",
  "L.L.LL..",
  "..LLL...",
  "...L....",
 ], {}),
 'deco_firefly': ([   # mushroom grove sky
  ".l.",
  "lyl",
  ".l.",
 ], {}),
 'deco_puddle': ([   # sewer ground
  ".uuuuu..",
  "uwuuuuuu",
  ".uuuuuu.",
 ], {'u': '5a8a8a', 'w': 'a8d0d0'}),
 'deco_grate': ([   # sewer wall
  "kkkkkkk",
  "kMkMkMk",
  "kMkMkMk",
  "kMkMkMk",
  "kkkkkkk",
 ], {}),
 'deco_yarn': ([   # cat castle ground
  "..kkk..",
  ".krrtk.",
  "krtrrrk",
  "krrtrrk",
  ".krrtk.",
  "..kkkrr",
 ], {}),
 'deco_window': ([   # cat castle wall
  "..kkk..",
  ".kuuuk.",
  "kuuwuuk",
  "kuukuuk",
  "kkkkkkk",
  "kuukuuk",
  "kuuuuuk",
  "kkkkkkk",
 ], {}),
 'deco_books': ([   # owl tower ground
  "..kkkkk.",
  "..krrrk.",
  ".kkkkkkk",
  ".kuuuuuk",
  "kkkkkkk.",
  "kgggggk.",
  "kkkkkkk.",
 ], {}),
 'deco_feather': ([   # owl tower sky, drifting down
  "....w",
  "...we",
  "..we.",
  ".we..",
  "k....",
 ], {}),
 'coin': ([
  "..kkkk..",
  ".kyyyyk.",
  "kyyoyyyk",
  "kyoyyyyk",
  "kyyyyoyk",
  "kyyyoyyk",
  ".kyyyyk.",
  "..kkkk..",
 ], {}),
 'ore': ([
  "...kk...",
  "..kmmk..",
  ".kmMmuk.",
  "kmMmmmuk",
  "kMmmuMmk",
  ".kMmmMk.",
  "..kkkk..",
  "........",
 ], {}),
}

# attack poses: weapon swung forward / raised with a flash
WEAPONS_ATK = {
 'digger': line(14, 15, 19, 10, 'G') + [(19,9,'m'),(18,9,'m'),(19,10,'m'),(19,11,'m'),(18,8,'w')],
 'slinger': line(15, 14, 19, 12, 'G') + [(19,11,'g'),(19,12,'M'),(18,11,'w')],
 'herbalist': line(17, 4, 17, 20, 'g') + [(16,3,'l'),(17,2,'l'),(18,3,'l'),(17,3,'w'),(15,2,'l'),(19,2,'l')],
 'embermage': line(17, 5, 17, 20, 'G') + [(17,3,'o'),(16,4,'o'),(18,4,'o'),(17,4,'y'),(17,2,'r'),(16,2,'y'),(18,2,'y'),(15,3,'o'),(19,3,'o')],
}

# portrait expressions: face overlays on the idle sprite (eyes rows 10-11, cheeks row 12, mouth row 13)
FACES = {
 # happy: eyes squeezed into ^ ^, open smile, rosy cheeks
 'happy': [(5,10,'k'),(6,10,'f'),(4,11,'k'),(6,11,'k'),(5,11,'f'),
           (12,10,'k'),(11,10,'f'),(11,11,'k'),(13,11,'k'),(12,11,'f'),
           (4,12,'p'),(13,12,'p'),
           (8,13,'k'),(9,13,'r'),(10,13,'k'),(9,14,'k')],
 # hurt: eyes shut tight, wobbly mouth, a sweat drop
 'hurt':  [(5,10,'k'),(6,10,'f'),(5,11,'f'),(6,11,'k'),(5,12,'k'),   # >
           (12,10,'k'),(11,10,'f'),(12,11,'f'),(11,11,'k'),(12,12,'k'), # <
           (4,12,'f'),(13,12,'f'),
           (8,13,'k'),(9,13,'f'),(10,13,'k'),(9,12,'k'),
           (16,8,'u'),(16,9,'u'),(15,9,'u')],
}

def hero_grid_face(key, face):
    g = [list(r) for r in hero_grid(key)]
    for (x, y, ch) in FACES[face]:
        g[y][x] = ch
    return [''.join(r) for r in g]

def hero_grid_atk(key):
    g = [list(r) for r in HERO_BASE]
    for (x, y, ch) in WEAPONS_ATK[key]:
        if 0 <= y < len(g) and 0 <= x < len(g[0]): g[y][x] = ch
    return [''.join(r) for r in g]

def hero_grid(key):
    g = [list(r) for r in HERO_BASE]
    for (x, y, ch) in WEAPONS[key]:
        if 0 <= y < len(g) and 0 <= x < len(g[0]): g[y][x] = ch
    return [''.join(r) for r in g]

def hero_pal(key):
    h, c, d, x = HEROES[key]
    p = dict(PAL_COMMON); p.update({'h': h, 'c': c, 'd': d, 'x': x}); return p

def enemy_pal(key):
    shape, a, A, z = ENEMIES[key]
    p = dict(PAL_COMMON); p.update({'a': a, 'A': A, 'z': z}); return p

# ---- lap variants: after the ending each lap re-tints its foes (body a/A, detail z). Outline and eyes stay.
import colorsys
LAP_THEMES = {  # lap: (target colour, hue/saturation pull)
 1: ('a8987a', 0.75),   # Ancient: weathered stone
 2: ('9a4ac0', 0.70),   # Legendary: venom violet
 3: ('5a9ae8', 0.70),   # Mythic: starlight blue
 4: ('e8703a', 0.70),   # World's End: sunset ember
}
def _rgb(h): return tuple(int(h[i:i+2], 16) / 255 for i in (0, 2, 4))
def _hex(c): return ''.join('%02x' % max(0, min(255, round(v * 255))) for v in c)
def lap_tint(col, lap, pull_scale=1.0):
    th, pull = LAP_THEMES[lap]; pull *= pull_scale
    h, l, sat = colorsys.rgb_to_hls(*_rgb(col))
    th_h, th_l, th_s = colorsys.rgb_to_hls(*_rgb(th))
    dh = ((th_h - h + 0.5) % 1.0) - 0.5            # shortest way round the hue wheel
    h2 = th_h if pull_scale >= 1 else (h + dh * pull) % 1.0   # body: take the lap's hue outright (no muddy in-betweens)
    s2 = sat + (th_s - sat) * pull
    l2 = l + (th_l - l) * pull * 0.3                # keep most of the original light/dark
    return _hex(colorsys.hls_to_rgb(h2, l2, s2))
# species redrawn from generated pictures (teahouse concept, tools/enemies_gen.py) bring their own body colours:
# the picture's most common body tone and its shade, so the sprite looks like the picture and the laps re-tint it
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import enemies_gen
for _k in enemies_gen.SPECIES:
    _c = enemies_gen.colours(_k)
    if _c: ENEMIES[_k] = (ENEMIES[_k][0], _c[0], _c[1], _c[2] or ENEMIES[_k][3])
# detail (z) keeps the species' own colour so each foe stays recognisable
LAP_COLORS = {k: [(lap_tint(a, n), lap_tint(A, n), z) for n in (1, 2, 3, 4)] for k, (shape, a, A, z) in ENEMIES.items()}

sprites = []
# heroes: teahouse redesign (concept revision 2026-12-25, notes/concept.md): front-facing 2-head chibi girls from
# generated base frames, snapped to the game palette and animated in tools/heroes_tea.py (same build() call).
# tools/heroes48.py (direction B, 2026-12-17) and the old 22px grids above are kept for reference and the pup.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import heroes_tea as heroes48
def hero_frames(k, style=0):
    """Every frame of one hero as (name suffix, rows, palette); style 1.. = a redrawn hair style (tools/hero_styles.py)."""
    out = []
    for suffix, pose, mood in (('', 'idle', 'open'), ('_atk', 'atk', 'open'), ('_happy', 'idle', 'happy'), ('_hurt', 'idle', 'hurt')):
        rows, pal = heroes48.build(k, pose, mood, style=style).to_rows()
        out.append((suffix, rows, pal))
        rows, pal = heroes48.build(k, pose, mood, bare=True, style=style).to_rows()   # job headwear off: a cosmetic hat is worn instead
        out.append((suffix + '_bare', rows, pal))
    for bare in (False, True):                                          # R5: breathing (2nd idle frame) and a 4-frame walk
        tail = '_bare' if bare else ''
        rows, pal = heroes48.build(k, 'breathe', 'open', bare=bare, style=style).to_rows(); out.append(('_breathe' + tail, rows, pal))
        for st in range(4):
            rows, pal = heroes48.build(k, 'idle', 'open', bare=bare, step=st, style=style).to_rows(); out.append(('_walk%d' % st + tail, rows, pal))
        # 12-25 liveliness: a blink (on both breathing frames), a wind-up before the strike, a cheer with the tool held high
        # 12-25 (B1's request): _sit = resting on her heels, eyes shut, same canvas and feet, for the idle mix
        for suffix, pose, mood in (('_blink', 'idle', 'blink'), ('_breathe_blink', 'breathe', 'blink'), ('_windup', 'windup', 'open'), ('_cheer', 'cheer', 'happy'), ('_sit', 'sit', 'open')):
            rows, pal = heroes48.build(k, pose, mood, bare=bare, style=style).to_rows(); out.append((suffix + tail, rows, pal))
    return out
for k in HEROES:
    for suffix, rows, pal in hero_frames(k): sprites.append(('hero_' + k + suffix, rows, pal))
# 12-26 hair styles for the teahouse rats (Core/MemberLook picks one per member): the founder's frame name + "~s<n>"
for k in HEROES:
    for n in range(1, heroes48.styles(k)):
        for suffix, rows, pal in hero_frames(k, n): sprites.append(('hero_' + k + suffix + '~s%d' % n, rows, pal))
# world art for the diorama strip (style A pastel, chosen by the user 2026-12-17), drawn in tools/world_hd.py
import world_hd
sprites.extend(world_hd.build_all())
# loot art (notes/loot.md; tag badges + wooden chests chosen by the user 2026-12-17), drawn in tools/loot_art.py
import loot_art
sprites.extend(loot_art.build_all())
# UI material, style A wood & parchment (chosen by the user 2026-12-18), drawn in tools/ui_art.py
import ui_art
sprites.extend(ui_art.build_all())
# enemies: 36px "cute creature" redesign (chosen by the user 2026-12-17), drawn in tools/enemies36.py.
# Body letters a/A/z keep the species colours (and the @lap re-tint); the old 16px SHAPES above are reference only.
import enemies36
# species listed in enemies_gen.SPECIES are redrawn from generated pictures (imported above); the rest keep their shared shapes
def _enemy(k, pose):
    shape = ENEMIES[k][0]
    if k in enemies_gen.SPECIES: rows, fixed = enemies_gen.rows(k, pose)
    else: rows, fixed = enemies36.boss_rows(k, shape) if (pose == 'atk' and k in BOSS_ATK) else enemies36.shape_rows(shape, pose)
    pal = dict(fixed); pal.update({kk: vv for kk, vv in enemy_pal(k).items() if kk in ('a', 'A', 'z', '.')})
    return rows, pal
for k in ENEMIES:
    rows, pal = _enemy(k, 'idle'); sprites.append(('enemy_' + k, rows, pal))
for k in ENEMIES:
    rows, pal = _enemy(k, 'atk'); sprites.append(('enemy_' + k + '_atk', rows, pal))
# boss-sized pictures: "hd_enemy_<key>" has twice the pixels (80x72) and is drawn at half the units by the view for
# anything boss-sized (a zone's elite, a named boss, a giant), so a boss shows pixels as fine as the party's instead
# of a minion's picture doubled. Body tones h / a / A / H; the laps re-tint all four ("hd:<key>" in LapColors).
HD_BODY = {}
for k in ENEMIES:
    if not enemies_gen.has_hd(k): continue
    h, a, A, H = enemies_gen.hd_colours(k)
    if k not in enemies_gen.SPECIES or enemies_gen.colours(k) is None: a, A = ENEMIES[k][1], ENEMIES[k][2]   # the hand-mapped pair keeps its species colours
    HD_BODY[k] = (h, a, A, H)
    for pose, suffix in (('idle', ''), ('atk', '_atk')):
        rows, fixed = enemies_gen.hd_rows(k, pose)
        pal = dict(fixed); pal.update({'.': None, 'h': h, 'a': a, 'A': A, 'H': H, 'z': ENEMIES[k][3]})
        sprites.append(('hd_enemy_' + k + suffix, rows, pal))
for k, (rows, extra) in PROPS.items():
    if k.startswith('hat_'): continue   # hats: 48px versions from tools/hats48.py below (old 9px grids kept for reference)
    p = dict(PAL_COMMON); p.update(extra); sprites.append(('prop_'+k, rows, p))
import hats48
for k in hats48.HATS:
    _hc = hats48.build(k); _r, _p = _hc.rows()
    sprites.append(('prop_hat_' + k, _r, _p))

# validate
for k, rows in BOSS_ATK.items(): assert len(rows) == 16 and all(len(r) == 16 for r in rows), k
for s in SHAPES_ATK: assert len(SHAPES_ATK[s])==len(SHAPES[s]) and len(SHAPES_ATK[s][0])==len(SHAPES[s][0]), s
for name, rows, pal in sprites:
    w = len(rows[0])
    for i, r in enumerate(rows):
        assert len(r) == w, (name, i, len(r), w)
        for ch in r:
            assert ch in pal, (name, ch)

# ---- 12x12 UI icons for the collapsed (mini) panel and borderless-window buttons
ICONS = {
 'gold': ['............', '....kkkk....', '..kkyyyykk..', '.kyywwyyyok.', '.kywyyyyyok.', 'kyyyyyyyyyok', 'kyyyyyyyyyok', 'kyyyyyyyyook', '.kyyyyyyyok.', '.kooyyyyook.', '..kkooookk..', '....kkkk....'],
 'ore': ['............', '.....kk.....', '....kuuk....', '...kuwuuk...', '..kuwuuuuk..', '..kuuuuuMk..', '.kmuuuuMMMk.', '.kmmuuMMMMk.', 'kmmmmMMMMMMk', 'kMMMMMMMMMMk', '.kkkkkkkkkk.', '............'],
 'acorn': ['.....kk.....', '....kGk.....', '..kkGGGkk...', '.kGgGgGgGk..', '.kGGGGGGGk..', '..kgggggk...', '..kgyggggk..', '..kgyggggk..', '...kgggk....', '....kgk.....', '.....k......', '............'],
 # 12-26: the party tab is the keeper's face (chestnut bob, white headband) like the app icon; it was the old pink rat face
 'tab_party': ['.kkk....kkk.', 'keeek..keeek', 'keppekkeppek', '.kekwwwwkek.', '..kggggggk..', '.kggfggfggk.', '.kgbffffbgk.', '.kgbffffbgk.', '.kgpffffpgk.', '..kgffffgk..', '...kkkkkk...', '............'],
 'tab_gear': ['..........kk', '.........kwk', '........kwmk', '.......kwmk.', '......kwmk..', '..k..kwmk...', '..kkkwmk....', '...kymk.....', '..kykkk.....', '.kGk..kk....', 'kGk.........', 'kk..........'],
 'tab_village': ['.....kk.....', '....krrk....', '...krrrrk...', '..krrrrrrk..', '.krrrrrrrrk.', 'kkkkkkkkkkkk', '.kggggggggk.', '.kguukgGGgk.', '.kguukgGGgk.', '.kggggggGGk.', '.kkkkkkkkkk.', '............'],
 'tab_migrate': ['............', '......kk....', '......klk...', '......kllk..', 'kkkkkkklllk.', 'kllllllllllk', 'kLLLLLLLLLLk', 'kkkkkkkLLLk.', '......kLLk..', '......kLk...', '......kk....', '............'],
 'tab_records': ['............', '.kkkkkkkkkk.', '.kuuuuuuukwk', '.kuyyyyyukwk', '.kuuuuuuukwk', '.kuyyyyuukwk', '.kuuuuuuukwk', '.kuuuuuuukwk', '.kkkkkkkkkwk', '..kwwwwwwwwk', '..kkkkkkkkkk', '............'],
 'tab_settings': ['....kkkk....', '..k.kmmk.k..', '.kmkkmmkkmk.', '..kmmmmmmk..', 'kkkmmkkmmkkk', 'kmmmk..kmmmk', 'kmmmk..kmmmk', 'kkkmmkkmmkkk', '..kmmmmmmk..', '.kmkkmmkkmk.', '..k.kmmk.k..', '....kkkk....'],
 'expand': ['............', '............', '............', '.....kk.....', '....kwwk....', '...kwwwwk...', '..kwwkkwwk..', '.kwwk..kwwk.', '.kkk....kkk.', '............', '............', '............'],
 'collapse': ['............', '............', '............', '.kkk....kkk.', '.kwwk..kwwk.', '..kwwkkwwk..', '...kwwwwk...', '....kwwk....', '.....kk.....', '............', '............', '............'],
 'minimize': ['............', '............', '............', '............', '............', '............', '............', '............', '.kkkkkkkkkk.', '.kwwwwwwwwk.', '.kkkkkkkkkk.', '............'],
 'close': ['.kk......kk.', 'kwwk....kwwk', 'kwwwk..kwwwk', '.kwwwkkwwwk.', '..kwwwwwwk..', '...kwwwwk...', '...kwwwwk...', '..kwwwwwwk..', '.kwwwkkwwwk.', 'kwwwk..kwwwk', 'kwwk....kwwk', '.kk......kk.'],
 'pin': ['....kkkk....', '...krrrrk...', '...krwrrk...', '...krrrrk...', '..kkrrrrkk..', '.krrrrrrrrk.', '.kkkkkkkkkk.', '.....kmk....', '.....kmk....', '.....kmk....', '.....kkk....', '............'],
 'drag': ['............', '...kk..kk...', '..kwwkkwwk..', '...kk..kk...', '............', '...kk..kk...', '..kwwkkwwk..', '...kk..kk...', '............', '...kk..kk...', '..kwwkkwwk..', '...kk..kk...'],
}
for k, rows in ICONS.items(): assert len(rows) == 12 and all(len(r) == 12 for r in rows), k

# ---- the lost pup (A's event): a baby rat hugging an acorn, facing right. Outlined + padded like the heroes.
PUP_TOP = [
 "......kk.kk...",
 ".....keekeek..",
 ".....kepkepk..",
 "....kfffffffk.",
 "....kffffbwfk.",
 "....kfpffffpk.",
 ".....kfffffkk.",
 "...kkfffffkGGk",
 "kk.kffffffkook",
 ".kkfffffffkok.",
 "...kfffffk.k..",
]
PUP = {
 'pup':       PUP_TOP + ["...kfkfk......", "...kk.kk......"],
 'pup_walk0': PUP_TOP + ["..kfk..kfk....", "..kk....kk...."],
 'pup_walk1': PUP_TOP + ["....kfkfk.....", "....kkkkk....."],
 # glancing back the way it came, worried: eyes turned to the back of the head, a tear
 'pup_look':  PUP_TOP[:4] + ["....kwbffffk..", "...ukfpffffpk.", ".....kfffffkk."] + PUP_TOP[7:] + ["...kfkfk......", "...kk.kk......"],
}

# ---- glance cues (B3): tiny attention-getters for the strip edge / cart / collapsed panel. Outlined like characters.
CUES = {
 'sparkle_0': [".......", ".......", "...w...", "..wyw..", "...w...", ".......", "......."],
 'sparkle_1': ["...w...", "...w...", "..wyw..", "wwyyyww", "..wyw..", "...w...", "...w..."],
 'sparkle_2': ["...w...", "..wyw..", ".wyyyw.", "wyyyyyw", ".wyyyw.", "..wyw..", "...w..."],
 'arrow_down': ["..kkk..", "..kyk..", "..kyk..", "kkkykkk", "kyyyyyk", ".kyyyk.", "..kyk..", "...k..."],
 'arrow_up': ["...k...", "..klk..", ".klllk.", "klllllk", "kkklkkk", "..klk..", "..klk..", "..kkk.."],
 'badge': [".kkkkk.", "krrwrrk", "krrwrrk", "krrwrrk", "krrrrrk", "krrwrrk", ".kkkkk."],
}

# ---- ground strip tiles (transparent window): 16 wide, tile horizontally. Rows 0-5 surface (outline on top),
# 6-17 soil, 18-23 dither fade to nothing. The surface line the characters stand on is row 4 (GROUND_TOP_ROW).
GROUND_TOP_ROW = 4
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]
GROUNDS = {
 # biome: (profile above the surface per column, surface kind, palette)
 'meadow':    ([1, 2, 1, 0, 0, 1, 3, 1, 0, 1, 0, 2, 1, 0, 1, 1], 'grass',
               {'T': '8fd06a', 't': '6aa84f', 'D': '8a6440', 'd': '6e4e32', 'p': 'a08a70', 'c': 'f2a0b0'}),
 'mushroom':  ([0, 1, 1, 0, 0, 0, 2, 2, 0, 0, 1, 0, 0, 0, 1, 0], 'moss',
               {'T': '6f8a4a', 't': '4f6a34', 'D': '4a3a40', 'd': '382a30', 'p': '7a6a8a', 'c': 'd9475a'}),
 'sewer':     ([0] * 16, 'stone',
               {'T': '6a7a70', 't': '46544a', 'D': '343e3a', 'd': '262e2b', 'p': '5a8a8a', 'c': '5a8a8a'}),
 'catcastle': ([0] * 16, 'stone',
               {'T': 'b0a090', 't': '8a7a6a', 'D': '6e6054', 'd': '584c42', 'p': 'c8a850', 'c': 'c8a850'}),
 'owltower':  ([0] * 16, 'stone',
               {'T': '5a5a80', 't': '3a3a58', 'D': '2c2c44', 'd': '20203a', 'p': '8a8ab0', 'c': '8a8ab0'}),
}
def ground_tile(biome):
    prof, kind, _ = GROUNDS[biome]
    W, H, top = 16, 24, GROUND_TOP_ROW
    g = [['.'] * W for _ in range(H)]
    rnd = random.Random('ground_' + biome)
    for x in range(W):
        h = prof[x]
        for y in range(top - h, top + 2):            # tuft + surface band (2 rows)
            g[y][x] = 'T' if y < top + 1 else 't'
        if kind == 'moss' and h >= 2: g[top - h][x] = 'c'     # a tiny cap on the tallest moss
        if kind == 'grass' and h == 0 and x % 5 == 3: g[top][x] = 'c'  # a petal here and there
        for y in range(top + 2, H): g[y][x] = 'D'
    if kind == 'stone':                               # slabs with mortar seams, staggered per row
        for y in (top, top + 1):
            for x in range(W):
                if x % 8 == (0 if y == top else 4): g[y][x] = 'k'
    for _ in range(10):                               # soil specks and pebbles
        x, y = rnd.randrange(W), rnd.randrange(top + 3, 17)
        g[y][x] = 'd'
        if rnd.random() < 0.35: g[y][(x + 1) % W] = 'p'
    # outline: every empty cell above / beside the surface that touches it (wrapping sideways so tiles join)
    for y in range(top + 1):
        for x in range(W):
            if g[y][x] != '.': continue
            if (y + 1 < H and g[y + 1][x] not in '.k') or g[y][(x - 1) % W] not in '.k' or g[y][(x + 1) % W] not in '.k':
                g[y][x] = 'k'
    for i, y in enumerate(range(18, H)):              # ordered dither fade
        keep = 1 - (i + 1) / 7
        for x in range(W):
            if BAYER[y % 4][x % 4] / 16 >= keep: g[y][x] = '.'
    return [''.join(r) for r in g]

# ---- desktop-safe silhouettes: in the transparent window the strip floats over any wallpaper, so every
# light pixel on the edge of a character / enemy / hat gets a dark outline in the free space next to it.
# Sizes don't change; a light pixel on the very border of the canvas can't be outlined (kept to a minimum by hand).
def _lum(h):
    r, g, b = (int(h[i:i+2], 16) / 255 for i in (0, 2, 4))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b
LIGHT = 0.45
def outline_light(rows, pal):
    H, W = len(rows), len(rows[0])
    g = [list(r) for r in rows]
    def opaque(x, y): return 0 <= x < W and 0 <= y < H and pal[rows[y][x]] is not None
    for y in range(H):
        for x in range(W):
            if opaque(x, y): continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if opaque(x + dx, y + dy) and _lum(pal[rows[y + dy][x + dx]]) > LIGHT:
                    g[y][x] = 'k'
                    break
    return [''.join(r) for r in g]
def needs_outline(name): return name.startswith('hero_') or name.startswith('enemy_') or name.startswith('prop_hat_') or name.startswith('cue_') or name.startswith('pup')
# the lost pup: a toddler in the teahouse heroes' look (tools/pup_tea.py); the old 14px rat (PUP above) is kept for reference
import pup_tea
for k, (rows, pal) in pup_tea.frames().items(): sprites.append((k, rows, pal))
for k, rows in CUES.items(): sprites.append(('cue_' + k, rows, PAL_COMMON))
import fx_art
sprites.extend(fx_art.build_all())   # fx_poof_0..2, fx_burn_0/1, fx_levelup, fx_coin_0..3 (tools/fx_art.py)
for k, rows in ICONS.items(): sprites.append(('icon_' + k, rows, PAL_COMMON))
# ground_<biome> tiles now come from tools/world_hd.py (32x48, hero pixel density); GROUNDS/ground_tile kept for the palettes

# one clear pixel of margin (left, right, top) so edge pixels can be outlined too. Sprites are drawn with a
# bottom-centre pivot, so nothing moves on screen; only Hats.SpriteHeadCol counts from the padded left edge.
def pad(rows):
    w = len(rows[0]) + 2
    return ['.' * w] + ['.' + r + '.' for r in rows]
def pad2(rows):
    w = len(rows[0]) + 4
    return ['.' * w, '.' * w] + ['..' + r + '..' for r in rows]
sprites = [(n, outline_light(pad2(r), p) if n.startswith('hd_enemy_') else outline_light(pad(r), p) if needs_outline(n) else r, p) for n, r, p in sprites]

# day/night lights (style B, chosen 2026-12-18): lit_<sprite> = only the sprite's light pixels plus a 1px halo, same
# size, drawn untinted on top of the tinted sprite (alpha = DayNight.Look.Lit) so windows, lamps and embers keep shining.
LIT_RULES = [('hd_house_', ('ffe08a',)), ('hd_gate_', ('ffe08a',)), ('hd_dock', ('ffe08a', 'ffcf70', 'fff2b0')), ('hero_digger', ('fff2b0',)), ('hero_embermage', ('ffd860',))]
LIT_HALO = 'fff0b0'
def lit(rows, pal, colours):
    h, w = len(rows), len(rows[0])
    on = [[pal.get(rows[y][x]) in colours for x in range(w)] for y in range(h)]
    if not any(any(r) for r in on): return None
    out = []
    for y in range(h):
        r = ''
        for x in range(w):
            if on[y][x]: r += 'L'
            elif any(on[y + dy][x + dx] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if 0 <= x + dx < w and 0 <= y + dy < h): r += 'h'
            else: r += '.'
        out.append(r)
    return out, {'.': None, 'L': 'fffbe0', 'h': LIT_HALO}
_lits = []
for n, r, p in sprites:
    for prefix, cols in LIT_RULES:
        if n.startswith(prefix) and '@' not in n and '~' not in n:   # a hair style ("~s1") is lit by the founder's overlay: BattleView.LitOf drops what follows "~"
            got = lit(r, p, cols)
            if got: _lits.append(('lit_' + n, got[0], got[1]))
sprites.extend(_lits)

# ---- emit C#
out = []
out.append('// <auto-generated> by tools/art.py — placeholder pixel art (original rat-folk designs). Do not edit by hand.')
out.append('using System.Collections.Generic;\n\nnamespace RatRpg.Core\n{')
out.append('    public sealed class PixelSprite\n    {\n        public string Name;\n        public string[] Rows;\n        public Dictionary<char, string> Palette; // hex RGB, null = transparent\n        public int Width { get { return Rows[0].Length; } }\n        public int Height { get { return Rows.Length; } }\n    }\n')
out.append('    public static class PixelArt\n    {')
out.append('        public static readonly Dictionary<string, PixelSprite> All = new Dictionary<string, PixelSprite>();\n')
# 12-26: every row is written once (R) and a sprite lists row numbers. The 28 frames of a hero, her hair styles and the
# day/night bands repeat most of their rows, so this is the same sprites in about a third of the text (3.2MB -> 1.1MB).
# Nothing is packed or decoded: PixelSprite.Rows holds the very same strings as before. Fingerprint (sha256 over name,
# palette and rows of every sprite, see pixelart_read.fingerprint) lets a test show that what the game holds after
# loading is exactly what was drawn here: sim/Tests ContentTests.PixelArt_HoldsExactlyWhatArtPyDrew.
import pixelart_read
_final = {}
for name, rows, pal in sprites: _final[name] = (rows, {c: pal[c] for c in sorted(set(''.join(rows)))})   # a name listed twice: the last one wins, as All[name] = ... did
_row_no, _table = {}, []
def _rid(r):
    if r not in _row_no: _row_no[r] = len(_table); _table.append(r)
    return _row_no[r]
_listed = [(name, [_rid(r) for r in _final[name][0]]) for name in dict.fromkeys(n for n, _, _ in sprites)]
out.append('        /// <summary>Every sprite row, once: a sprite is a list of row numbers (frames of one character share most rows).</summary>')
out.append('        private static readonly string[] R =\n        {')
for r in _table: out.append('"%s",' % r)
out.append('        };\n')
out.append('        /// <summary>How many sprites tools/art.py wrote, and the sha256 of all of them (name, palette, rows): the test')
out.append('        /// PixelArt_HoldsExactlyWhatArtPyDrew recomputes it from <see cref="All"/>.</summary>')
out.append('        public const int SpriteCount = %d;' % len(_listed))
out.append('        public const string Fingerprint = "%s";\n' % pixelart_read.fingerprint_of(_final))
out.append('        static PixelArt()\n        {')
for name, nos in _listed:
    pal = _final[name][1]
    pal_entries = ', '.join("{'%s', %s}" % (c, 'null' if pal[c] is None else '"%s"' % pal[c]) for c in pal)
    out.append('            Add("%s", new Dictionary<char, string> { %s }, new[] { %s });' % (name, pal_entries, ', '.join(map(str, nos))))
for k, cols in LAP_COLORS.items():
    out.append('            LapColors["%s"] = new[] { %s };' % (k, ', '.join('new[] { "%s", "%s", "%s" }' % c for c in cols)))
for k, (h, a, A, H) in HD_BODY.items():   # letters a, A, z, h, H (PixelArt.LapLetters)
    cols = [(lap_tint(a, n), lap_tint(A, n), ENEMIES[k][3], lap_tint(h, n), lap_tint(H, n)) for n in (1, 2, 3, 4)]
    out.append('            LapColors["hd:%s"] = new[] { %s };' % (k, ', '.join('new[] { "%s", "%s", "%s", "%s", "%s" }' % c for c in cols)))
out.append('        }\n')
out.append('        private static void Add(string name, Dictionary<char, string> pal, int[] rowNumbers)\n        {\n            var rows = new string[rowNumbers.Length];\n            for (int i = 0; i < rows.Length; i++) rows[i] = R[rowNumbers[i]];\n            All[name] = new PixelSprite { Name = name, Rows = rows, Palette = pal };\n        }\n')
out.append('''        // enemy key -> per lap (1..4): body, body dark, detail; "hd:<key>" (the boss-sized picture) adds highlight, deep shade
        public static readonly Dictionary<string, string[][]> LapColors = new Dictionary<string, string[][]>();
        /// <summary>The palette letters a lap re-tints, in the order of a LapColors entry.</summary>
        public const string LapLetters = "aAzhH";

        /// <summary>
        /// A sprite by name. Enemy sprites also come re-tinted for a lap after the ending:
        /// "enemy_beetle@lap2", "enemy_beetle_atk@lap2" (lap 0 or an unknown lap gives the plain sprite);
        /// the boss-sized pictures too: "hd_enemy_beetle@lap2".
        /// </summary>
        public static PixelSprite Get(string name)
        {
            PixelSprite s;
            if (All.TryGetValue(name, out s)) return s;
            int at = name.IndexOf("@lap");
            if (at < 0) return null;
            int lap;
            if (!int.TryParse(name.Substring(at + 4), out lap)) return null;
            var plain = Get(name.Substring(0, at));
            if (plain == null) return null;
            string key = plain.Name.StartsWith("enemy_") ? plain.Name.Substring(6) : plain.Name.StartsWith("hd_enemy_") ? "hd:" + plain.Name.Substring(9) : null;
            if (key != null && key.EndsWith("_atk")) key = key.Substring(0, key.Length - 4);
            string[][] laps;
            if (key == null || lap < 1 || !LapColors.TryGetValue(key, out laps)) return plain;
            var cols = laps[System.Math.Min(lap, laps.Length) - 1];
            var pal = new Dictionary<char, string>(plain.Palette);
            for (int i = 0; i < cols.Length && i < LapLetters.Length; i++)
                if (pal.ContainsKey(LapLetters[i])) pal[LapLetters[i]] = cols[i];
            s = new PixelSprite { Name = name, Rows = plain.Rows, Palette = pal };
            All[name] = s;
            return s;
        }
    }
}''')
open(sys.argv[1], 'w', encoding='utf-8').write('\n'.join(out) + '\n')

# ---- preview
scale = 4
cols = 10
cell = (max(max(len(r[0]), len(r)) for _, r, _ in sprites) + 2) * scale   # fits the biggest sprite (48px heroes)
n = len(sprites)
rowsN = (n + cols - 1) // cols
img = Image.new('RGBA', (cols * cell, rowsN * cell), (70, 90, 80, 255))
for i, (name, rows, pal) in enumerate(sprites):
    ox, oy = (i % cols) * cell + scale, (i // cols) * cell + scale
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = pal[ch]
            if c is None: continue
            rgb = tuple(int(c[j:j+2], 16) for j in (0, 2, 4))
            img.paste(rgb + (255,), (ox + x*scale, oy + y*scale, ox + (x+1)*scale, oy + (y+1)*scale))
img.save(sys.argv[2])
print(len(sprites), 'sprites')
