"""UI material, style A "wood & parchment" (chosen by the user 2026-12-18): 9-slice pieces + action icons.

9-slice (border in px, same on all four sides): ui_frame 24x24 b8 (menu window: wood frame, brass nails, parchment
inside), ui_title 24x18 b6 (wooden title board), ui_tab_on / ui_tab_off 24x16 b4, ui_card 16x16 b4 (parchment card),
ui_button 16x16 b4 (wooden button), ui_bubble 16x16 b4 (speech bubble) + ui_bubble_tail 9x6 (points down, centre).
Action icons for the row over the party (WorldArt.ActionIcon keys, hero pixel density): hd_act_skill0 (rally horn),
hd_act_skill1 (cheese), hd_act_push_on (march on), hd_act_push_off (wait), 24x24.
build_all() -> list of (name, rows, palette)
"""
from world_hd import Canvas, hx, OUT

WOOD, WOOD_D, WOOD_L = hx('8a5a34'), hx('5a3a22'), hx('b08858')
PARCH, PARCH_D, PAPER = hx('f2e6cc'), hx('e0d0b0'), hx('fbf3e0')
BRASS = hx('c8a850')

NINE = {'ui_frame': 8, 'ui_title': 6, 'ui_tab_on': 4, 'ui_tab_off': 4, 'ui_card': 4, 'ui_button': 4, 'ui_bubble': 4}


def frame():
    c = Canvas(24, 24)
    c.rect(0, 0, 23, 23, OUT)
    c.rect(1, 1, 22, 22, WOOD_D); c.rect(1, 1, 21, 21, WOOD); c.rect(2, 2, 21, 2, WOOD_L)
    for x in range(3, 21, 5): c.put(x, 4, WOOD_D); c.put(x + 2, 19, WOOD_D)        # grain
    c.rect(5, 5, 18, 18, WOOD_D); c.rect(6, 6, 17, 17, PARCH); c.rect(6, 17, 17, 17, PARCH_D)
    for (x, y) in ((3, 3), (20, 3), (3, 20), (20, 20)): c.put(x, y, BRASS)         # nails at the corners
    return c


def title():
    c = Canvas(24, 18)
    c.rect(0, 0, 23, 17, OUT); c.rect(1, 1, 22, 16, WOOD); c.rect(1, 1, 22, 1, WOOD_L); c.rect(1, 16, 22, 16, WOOD_D)
    for x in range(7, 18, 5): c.put(x, 5, WOOD_D); c.put(x + 1, 11, WOOD_D)
    c.put(3, 3, BRASS); c.put(20, 3, BRASS); c.put(3, 14, BRASS); c.put(20, 14, BRASS)
    return c


def tab(active):
    c = Canvas(24, 16)
    face, top = (WOOD_L, hx('c8a070')) if active else (hx('7a5434'), hx('8a6444'))
    c.rect(0, 0, 23, 15, OUT); c.rect(1, 1, 22, 14, face); c.rect(1, 1, 22, 1, top); c.rect(1, 14, 22, 14, WOOD_D)
    if active: c.put(2, 7, BRASS); c.put(2, 8, BRASS)                           # a little brass marker
    return c


def card():
    c = Canvas(16, 16)
    c.rect(0, 0, 15, 15, hx('a07a52')); c.rect(1, 1, 14, 14, PAPER); c.rect(1, 14, 14, 14, hx('e8dcc0'))
    return c


def button():
    c = Canvas(16, 16)
    c.rect(1, 0, 14, 15, OUT); c.rect(0, 1, 15, 14, OUT)
    c.rect(1, 1, 14, 14, WOOD_L); c.rect(1, 1, 14, 2, hx('c8a070')); c.rect(1, 12, 14, 14, WOOD)
    return c


def bubble():
    c = Canvas(16, 16)
    c.rect(1, 0, 14, 15, OUT); c.rect(0, 1, 15, 14, OUT); c.rect(1, 1, 14, 14, PAPER); c.rect(1, 13, 14, 14, hx('e8dcc0'))
    return c


def bubble_tail():
    c = Canvas(9, 6)
    for y in range(5):
        c.rect(y, y, 8 - y, y, OUT if y == 4 else PAPER)
        c.put(y, y, OUT); c.put(8 - y, y, OUT)
    c.rect(1, 0, 7, 0, PAPER)                                                       # joins the bubble's bottom edge
    return c


# ---------------- action icons (24x24, outlined, read on the gold action button)
def act(key):
    c = Canvas(24, 24)
    if key == 'skill0':                                                             # rally horn
        for x in range(4, 19):
            h = 2 + (x - 4) * 7 // 14
            c.rect(x, 12 - h // 2 - 1, x, 12 + h // 2, hx('ffd24a'))
        c.rect(19, 4, 20, 19, hx('fff0a0')); c.rect(2, 10, 4, 14, hx('e8c860'))
        for x in range(6, 18, 4): c.rect(x, 9, x, 15, hx('c8962a'))
        for (x, y) in ((22, 5), (22, 12), (22, 19)): c.put(x, y, hx('ffffff'))
    elif key == 'skill1':                                                           # cheese wedge
        for y in range(6, 19):
            c.rect(3, y, 3 + (y - 5) * 16 // 13, y, hx('ffd24a'))
        c.rect(3, 5, 6, 5, hx('e8b830'))
        for (x, y, r) in ((7, 13, 1.6), (12, 15, 1.4), (9, 9, 1.1), (15, 17, 1.0)): c.ell(x, y, r, r, hx('e8b030'))
    elif key == 'push_off':                                                         # wait: two bars
        c.rect(6, 4, 9, 19, hx('f4f0e8')); c.rect(14, 4, 17, 19, hx('f4f0e8'))
    else:                                                                           # march on: an arrow
        c.rect(3, 10, 13, 13, hx('f4f0e8'))
        for i in range(8): c.rect(13 + i, 4 + i, 13 + i, 19 - i, hx('f4f0e8'))
    c.outline()
    return c


def build_all():
    out = []
    def add(name, cv):
        rows, pal = cv.rows(); out.append((name, rows, pal))
    add('ui_frame', frame()); add('ui_title', title()); add('ui_tab_on', tab(True)); add('ui_tab_off', tab(False))
    add('ui_card', card()); add('ui_button', button()); add('ui_bubble', bubble()); add('ui_bubble_tail', bubble_tail())
    for k in ('skill0', 'skill1', 'push_on', 'push_off'): add('hd_act_' + k, act(k))
    return out
