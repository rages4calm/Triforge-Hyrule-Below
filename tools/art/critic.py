"""The Reviewer's drawings (Content/Art/rev*.aseprite), made with the GD Editor's drawing server. All of it is our own.
python tools/art/critic.py CLIENT_FOLDER DEMO_FOLDER SERVER_EXE CONFIG PREVIEW_FOLDER [name ...]
CLIENT_FOLDER has gde.py, DEMO_FOLDER has pen.py. The files come out in the config's root, Critic/Art."""
import math, os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

W, H, CX, FLOOR = 160, 92, 80, 89
RAMPS = {
    "ink": ["#160C34", "#2C1C6C", "#4C38B0", "#8070E8"],
    "clear": ["#28466C", "#5C90A8", "#9CD0CC", "#DCF8E8"],
    "paper": ["#7C5848", "#C8A47C", "#F4E0B4", "#FFFCEC"],
    "red": ["#64122C", "#C02C3C", "#F86C50"],
    "gold": ["#70381C", "#D08820", "#FFD448", "#FFF8B0"],
    "felt": ["#1C2024", "#343C48", "#5C6C7C"],
    "wood": ["#4C2418", "#904C28", "#D08848"],
    "void": "#0E081C",
}


def star(x, y, r, color, dark=None, light=None):
    p = lambda q: [pol(x, y, q if j % 2 == 0 else q * .46, j * 36 - 90) for j in range(10)]
    ops = [poly(p(r), color, curved=False)]
    if light: ops += [poly([p(r * .8)[k] for k in (0, 9, 8, 7)] + [(x, y)], light, mode="inside", curved=False)]
    return [part(ops, color=dark)] if dark else ops


def pen(x, y, a, long=58, back=22):
    """His fountain pen, held at x, y; the nib points to a (90: down)."""
    n, t = pol(x, y, long - back, a), pol(x, y, back, a + 180)
    u, v = pol(x, y, long - back - 13, a), pol(x, y, long - back - 17, a)
    s = lambda p, w: [pol(*p, w, a - 90), pol(*p, w, a + 90)]
    A, B = s(u, 4.5), s(pol(x, y, long - back - 9, a), 5)
    return [part([limb([(*t, 3), (*pol(x, y, back - 6, a + 180), 4.6), (*v, 4.6)], "red", -.05), line(*s(v, 4)[0], *s(v, 4)[1], "gold.2", size=3), line(*s(pol(x, y, back - 7, a + 180), 4)[0], *s(pol(x, y, back - 7, a + 180), 4)[1], "gold.2", size=2),
                  poly([A[0], B[0], n, B[1], A[1]], "gold.2", curved=False), poly([A[1], B[1], n, u], "gold.1", mode="inside", curved=False), line(*u, *n, "void"), ell(*pol(x, y, long - back - 9, a), 1.2, 1.2, "void")], color="void")]


def glove(x, y, open_=False):
    ops = [ball(x, y, 4.2, 4, "paper", .3)]
    if open_: ops += [limb([(x, y, 1.6), (*pol(x, y, 7, a), 1.5)], "paper", .4) for a in (-150, -110, -70, -30)]
    return part(ops, color="void")


def arm(side, elbow, hand, open_=False):
    """Thin and black, with a white glove."""
    p = [(CX + side * 26, 56), (CX + side * elbow[0], elbow[1]), (CX + side * hand[0], hand[1])]
    return [part([limb([(*q, 2.1) for q in p], "felt", .1)], color="void"), glove(*p[-1], open_)]


def eyes(state, look=(0, 0), y=49, glass=True):
    ops = []
    for s in (-1, 1):
        x = CX + s * 11
        brow = {"haughty": (-1, 0), "wide": (-5, -5), "angry": (-3, 2), "sad": (1, -4), "happy": (-4, -5), "shut": (-1, -1), "squeeze": (0, 3), "dead": (0, -1), "down": (0, -1)}[state]
        if state in ("shut", "happy"): ops += [curve([(x - 6, y + (1 if state == "happy" else -1)), (x, y + (-3 if state == "happy" else 2)), (x + 6, y + (1 if state == "happy" else -1))], "void", 2)]
        elif state == "squeeze": ops += [line(x - s * 5, y - 4, x + s * 4, y, "void", size=2), line(x - s * 5, y + 4, x + s * 4, y, "void", size=2)]
        elif state == "dead": ops += [line(x - 4, y - 4, x + 4, y + 4, "void", size=2), line(x + 4, y - 4, x - 4, y + 4, "void", size=2)]
        else:
            r = 7.4 if state == "wide" else 6.6
            e = [ell(x, y, r, r, "paper.3"), ell(x + 1, y + 2, r - 1, r - 2, "paper.2", mode="inside"), ell(x - .5, y - .5, r - 1.4, r - 1.2, "paper.3", mode="inside")]
            q = 1.9 if state == "wide" else 2.8
            e += [ell(x + look[0], y + look[1] + (1 if state != "wide" else 0), q, q + .4, "void", mode="inside"), rect(round(x + look[0]) - 1, round(y + look[1]) - 1, 1, 1, "paper.3")]
            if state in ("haughty", "angry", "sad", "down"):
                o, i = {"haughty": (-1, -1), "angry": (-5, 0), "sad": (-1, -5), "down": (1, 1)}[state]
                xo, xi = x + s * 9, x - s * 9
                e += [poly([(xo, y - 9), (xi, y - 9), (xi, y + i), (xo, y + o)], "ink.2", mode="inside", curved=False), line(xo, y + o, xi, y + i, "void", mode="inside")]
            ops += [part(e, color="void")]
        ops += [limb([(x + s * 7, y - 9 + brow[0], 1.2), (x, y - 11 + (brow[0] + brow[1]) / 2, 2), (x - s * 6, y - 9 + brow[1], 1.4)], "felt", -.3)]
    if glass: ops += [curve([pol(CX + 11, y, 9, a) for a in range(0, 361, 20)], "gold.1", 2), curve([pol(CX + 11, y, 9, a) for a in range(150, 301, 15)], "gold.2", 1), curve([(CX + 19, y + 3), (CX + 23, y + 10), (CX + 21, y + 18)], "gold.1", 1), line(CX + 7, y - 5, CX + 9, y - 7, "paper.3")]
    return ops


def lips(state, k=0, y=62):
    """A moustache with a life of its own, and sometimes something under it."""
    up = {"rest": 0, "up": -5, "down": 5, "talk": -1, "open": -4, "grin": -3}[state]
    ops = []
    if state in ("talk", "open"): ops += [part([ell(CX, y + 4, 5 + (state == "open") * 2, 3 + k % 2 + (state == "open") * 2, "red.0"), ell(CX, y + 6, 4, 2, "red.1", mode="inside")], color="void")]
    if state == "grin": ops += [curve([(CX - 7, y + 3), (CX, y + 6), (CX + 7, y + 3)], "void", 2)]
    for s in (-1, 1):
        ops += [part([limb([(CX + s, y, 2.6), (CX + s * 7, y + 1, 2.8), (CX + s * 14, y + up * .5, 1.8), (CX + s * 18, y - 3 + up, 1.2), (CX + s * 15, y - 5 + up, .9)], "felt", -.1)], color="void")]
    return ops


def bottle(level, wave=0, tear=False):
    """Himself: glass, and what is left in him."""
    shape = [(CX - 9, 34), (CX + 9, 34), (CX + 11, 38), (CX + 23, 41), (CX + 28, 47), (CX + 29, 76), (CX + 25, 82), (CX - 25, 82), (CX - 29, 76), (CX - 28, 47), (CX - 23, 41), (CX - 11, 38)]
    top = round(81 - 41 * level)
    ink = [(CX - 34, top + wave), (CX - 16, top - wave), (CX, top + wave), (CX + 16, top - wave), (CX + 34, top + wave)]
    ops = [poly(shape, "clear.2", curved=False), poly([(CX + 14, 36), (CX + 34, 36), (CX + 34, 84), (CX + 14, 84)], "clear.1", mode="inside", curved=False)]
    if level > 0:
        ops += [poly(ink + [(CX + 34, 90), (CX - 34, 90)], "ink.2", mode="inside", curved=False), poly([(CX + 12, top + 1), (CX + 34, top + 1), (CX + 34, 90), (CX + 12, 90)], "ink.1", mode="inside", curved=False), curve(ink, "ink.3", 2, mode="inside"), rect(CX - 34, 78, 68, 6, "ink.1", mode="inside")]
    ops += [line(CX - 25, 48, CX - 25, 72, "clear.3", size=2, mode="inside"), rect(CX - 25, 75, 2, 2, "clear.3", mode="inside"), rect(CX + 25, 50, 1, 22, "clear.1", mode="inside"), line(CX - 20, 43, CX - 12, 40, "clear.3", mode="inside")]
    return [part(ops, color="void")]


def label():
    """Five places for five stars: the game lays them on."""
    return [part([rect(CX - 22, 69, 45, 11, "paper.2"), rect(CX - 22, 69, 45, 1, "paper.3"), rect(CX - 22, 79, 45, 1, "paper.1"), rect(CX + 21, 69, 2, 11, "paper.1")], color="void")]


def hat(dx=0, dy=0, flop=0):
    x, y = CX + dx, 32 + dy
    return [part([poly([(x - 21 - flop, y - 7), (x - 14, y - 16), (x + 2, y - 19), (x + 16, y - 15), (x + 21, y - 7), (x + 15, y - 1), (x - 14, y), (x - 22 - flop, y - 2)], "felt.1", curved=True), poly([(x - 15, y - 9), (x - 10, y - 15), (x + 2, y - 17), (x + 9, y - 14), (x - 2, y - 11)], "felt.2", mode="inside", curved=True),
                  limb([(x + 1, y - 18, 1), (x + 3, y - 22, 1)], "felt", 0), rect(x - 11, y - 3, 23, 3, "red.1"), rect(x - 11, y - 3, 23, 1, "red.2")], color="void")]


def scarf(k=0):
    return [part([limb([(CX + 9, 38, 3), (CX + 25, 41 + k % 2, 3), (CX + 37, 38 - k % 2 * 3, 3), (CX + 43, 43 - k % 2 * 4, 2.4)], "red", -.1)], color="void"),
            part([limb([(CX - 13, 36, 3.4), (CX, 39, 3.6), (CX + 13, 36, 3.4)], "red", .05), line(CX - 5, 37, CX - 6, 41, "red.0", mode="inside"), line(CX + 5, 37, CX + 6, 41, "red.0", mode="inside")], color="void")]


def foot(side, up=0, out=0):
    x = CX + side * (14 + out)
    return [part([limb([(CX + side * 13, 80, 2), (x, FLOOR - 4 - up, 2)], "felt", 0), ell(x + side * 3, FLOOR - 3 - up, 7, 3.4, "felt.1"), rect(x + side * 3 - 8, FLOOR - 1 - up, 16, 4, "none", mode="erase"), rect(x + side * 3 - 7, FLOOR - 1 - up, 14, 1, "felt.0"), rect(x + side * 3 - 3, FLOOR - 5 - up, 4, 1, "felt.2"), rect(x - 2, FLOOR - 8 - up, 4, 2, "paper.3")], color="void")]


def him(level=.92, eye="haughty", look=(0, 0), lip="rest", k=0, left=((36, 62), (34, 74)), right=((38, 60), (41, 66)), lo=False, ro=False, pen_=None, held=(), front=(), air=(), hatat=(0, 0, 0), glass=True, feet=((0, 0), (0, 0)), sit=False, up=0):
    """pen_: which way the pen in his right hand points; held: in front of the body, behind the hands; front: over it all."""
    hand = (CX + right[1][0], right[1][1])
    p = dict(feet=foot(-1, *feet[0]) + foot(1, *feet[1]) if not sit else [], back=scarf(k)[:1], body=bottle(level, k % 2 * 2 - 1) + scarf(k)[1:] + label() + hat(*hatat), face=eyes(eye, look, glass=glass) + lips(lip, k),
             arms=list(held) + arm(-1, *left, lo) + (pen(*hand, pen_) if pen_ is not None else []) + arm(1, *right, ro), air=list(front) + list(air))
    if up: p = {n: [group(v, dy=-up)] if v else [] for n, v in p.items()}
    if sit:
        p = {n: [group(v, dy=5)] if v else [] for n, v in p.items()}
        p["air"] = [part([limb([(CX + s * 12, 84, 2.2), (CX + s * 22, 86 - k % 2, 2.2)], "felt", 0), ell(CX + s * 27, 83 - k % 2, 3.6, 5.6, "felt.1"), ell(CX + s * 27 - 1, 82 - k % 2, 1.6, 3.4, "felt.2")], color="void") for s in (-1, 1)] + p["air"]
    return p


def board(k=0):
    x, y = CX - 26, 66
    return [part([poly([(x - 11, y - 11), (x + 7, y - 14), (x + 10, y + 7), (x - 8, y + 10)], "wood.1", curved=False), poly([(x - 9, y - 9), (x + 5, y - 12), (x + 8, y + 5), (x - 6, y + 8)], "paper.3", curved=False), *[line(x - 6 + j * .5, y - 5 + j * 4, x + 3 + j * .5 - (j == 2) * (3 - k), y - 7 + j * 4, "ink.2") for j in range(3)], rect(x - 4, y - 14, 6, 3, "gold.2")], color="void")]


def horn(k=0):
    """So that nobody can say he was not told."""
    x, y = CX - 4, 66
    return [part([poly([(x, y - 3), (x - 26, y - 12 - k), (x - 26, y + 10 + k), (x, y + 3)], "red.1", curved=False), poly([(x, y - 3), (x - 26, y - 12 - k), (x - 26, y - 5), (x, y - 1)], "red.2", mode="inside", curved=False), ell(x - 26, y - 1, 4, 11 + k, "paper.2"), ell(x - 27, y - 1, 2.4, 8 + k, "void"), rect(x, y - 3, 4, 7, "gold.2")], color="void")]


def scroll(k=0, long=26):
    y = 58
    return [part([rect(CX - 23, y, 46, long, "paper.2"), rect(CX - 23, y, 2, long, "paper.3"), rect(CX + 20, y, 3, long, "paper.1"), *[rect(CX - 18, y + 5 + j * 4, 34 - (j * 7 + k * 5) % 13, 1, "ink.2") for j in range((long - 6) // 4)]], color="void"),
            *[part([rect(CX - 26, q, 53, 5, "paper.1"), rect(CX - 26, q, 53, 2, "paper.3"), rect(CX - 28, q + 1, 3, 3, "wood.2"), rect(CX + 26, q + 1, 3, 3, "wood.2")], color="void") for q in (y - 3, y + long - 2)]]


def drop(x, y, r=2): return part([poly([(x, y - r * 2), (x + r, y), (x, y + r), (x - r, y)], "ink.3"), rect(round(x), round(y), 1, 1, "clear.3")], color="ink.0")
def tears(k): return [drop(CX + s * (20 + (k + j * 2) % 4 * 5), 49 + abs((k + j * 2) % 4 - 1) * 6, 2) for s in (-1, 1) for j in (0, 1)]
def spark(k): return [part(star(CX + s * (46 + i * 3), 14 + (i * 13 + k * 4) % 30, 4.8, "gold.2"), color="gold.0") for i, s in enumerate((-1, 1, -1, 1))]
def lines(side): return [line(CX + side * a, b, CX + side * (a + 7), b + c, "paper.3", size=2) for a, b, c in ((37, 26, -5), (40, 34, -1), (38, 42, 3))]


A, B, C = .92, .62, .34
REST = ((38, 54), (42, 55))
def INK(phases): return [(int(n), (A, B, C)[int(n) - 1]) for n in phases]     # what is left in him, page by page
MIDDLE = {
    **{f"idle{n}": ([420, 420, 120], False, lambda v=v: [him(v, pen_=80, right=REST), him(v, look=(-2, 0), k=1, pen_=80, right=REST), him(v, "shut", k=1, pen_=80, right=REST)]) for n, v in ((1, A), (2, B), (3, C))},
    **{f"walk{n}": ([130] * 4, False, lambda v=v: [him(v, "haughty", (0, 1), k=j, pen_=(76, 80, 84, 80)[j], right=REST, feet=(((0, 0), (4, 1)), ((0, 0), (0, 0)), ((4, 1), (0, 0)), ((0, 0), (0, 0)))[j], up=j % 2) for j in range(4)]) for n, v in INK("123")},
    "write": ([110] * 4, False, lambda: [him(A, "down", (-3, 2), k=j, held=board(j), left=((34, 68), (32, 74)), right=((34, 66), (-12 + (0, 3, 6, 2)[j], 64)), pen_=150) for j in range(4)]),
    "call": ([90, 1000], True, lambda: [him(A, "down", right=((38, 66), (42, 74)), pen_=60), him(A, "angry", (0, -2), "up", k=1, right=((38, 46), (42, 34)), pen_=-80, left=((38, 66), (30, 72)))]),
    **{f"fling{n}": ([90, 1000], True, lambda v=v: [him(v, "haughty", right=((36, 50), (40, 42)), pen_=-140), him(v, "angry", (0, 1), "up", k=1, right=((38, 46), (46, 40)), pen_=-35, left=((36, 50), (44, 46)), lo=True)]) for n, v in INK("13")},
    **{f"flung{n}": ([90, 260], True, lambda v=v: [him(v, "wide", (0, 3), "open", right=((40, 62), (46, 68)), pen_=60, left=((38, 64), (44, 70)), lo=True, air=lines(1)), him(v, "haughty", (0, 2), "rest", k=1, pen_=80, right=REST)]) for n, v in INK("13")},
    "send": ([90, 1000], True, lambda: [him(A, "haughty", (3, 0), right=((38, 52), (46, 48)), ro=True), him(A, "angry", (3, 1), "talk", k=1, right=((40, 54), (52, 56)), ro=True, left=((36, 64), (27, 64)))]),
    **{f"note{n}": ([120, 500], True, lambda v=v: [him(v, "wide", (0, 0), "up", right=REST, pen_=80, left=((36, 50), (40, 38)), lo=True, air=spark(0)), him(v, "happy", lip="grin", k=1, right=REST, pen_=80, left=((36, 52), (40, 42)), lo=True, air=spark(1))]) for n, v in INK("12")},
    **{f"outrage{n}": ([90, 600], True, lambda v=v: [him(v, "wide", lip="open", hatat=(2, -6, 2), right=((38, 48), (44, 36)), pen_=-70, left=((38, 48), (44, 36)), lo=True, up=1), him(v, "angry", lip="down", k=1, right=REST, pen_=80, left=((37, 66), (30, 72)))]) for n, v in INK("12")},
    **{f"clap{n}": ([110] * 4, False, lambda v=v: [him(v, "happy", lip="grin", k=j, glass=False, left=((34, 68), ((8, 14, 8, 15)[j], 63)), right=((34, 68), ((2, 14, 2, 15)[j], 62)), lo=j % 2 == 1, ro=j % 2 == 1, air=spark(j % 3) + tears(j)) for j in range(4)]) for n, v in INK("12")},
    **{f"hurt{n}": ([110, 150], True, lambda v=v: [him(v, "squeeze", lip="open", glass=False, hatat=(4, -8, 0), left=((40, 46), (46, 36)), right=((40, 46), (46, 36)), lo=True, ro=True, feet=((0, 4), (0, 4)), up=1), him(v, "squeeze", lip="down", k=1, glass=False, hatat=(-2, -1, 2), left=((40, 54), (45, 50)), right=((40, 54), (45, 50)), lo=True, ro=True, feet=((0, 3), (0, 3)))]) for n, v in INK("12")},
    "direct": ([130, 130], False, lambda: [him(B, "angry", (-1, 1), "talk", k=j, front=horn(j) + arm(-1, (34, 72), (12, 70)), left=((34, 70), (12, 70)), right=((40, 48), (46 + j * 3, 38)), ro=True) for j in (0, 1)]),
    "read": ([170, 170], False, lambda: [him(C, "down", (0, 3), "talk", k=j, front=scroll(j) + [glove(CX - 27, 59), glove(CX + 27, 59)], left=((37, 62), (28, 60)), right=((37, 62), (28, 60))) for j in (0, 1)]),
    "proud": ([260, 260], False, lambda: [him(C, "shut", lip="up", k=j, left=((40, 50), (49, 42 - j * 2)), right=((40, 50), (49, 42 - j * 2)), lo=True, ro=True, up=j) for j in (0, 1)]),
    "shock": ([110, 1000], True, lambda: [him(C, "wide", lip="open", hatat=(0, -8, 0), glass=False, left=((38, 44), (30, 36)), right=((38, 44), (30, 36)), lo=True, ro=True, up=2), him(C, "wide", (0, 2), "open", k=1, glass=False, left=((37, 56), (27, 60)), right=((37, 56), (27, 60)), lo=True, ro=True)]),
    "weep": ([120] * 4, False, lambda: [him(C, "sad" if j % 2 else "squeeze", (0, 2), "down", k=j, glass=False, sit=True, hatat=(-3, 1, 3), left=((36, 64), (30, 72 + j % 2 * 2)), right=((36, 64), (30, 72 + (j + 1) % 2 * 2)), air=tears(j)) for j in range(4)]),
    "weephurt": ([110, 150], True, lambda: [him(C, "squeeze", lip="open", glass=False, sit=True, hatat=(4, -8, 0), left=((40, 48), (46, 38)), right=((40, 48), (46, 38)), lo=True, ro=True), him(C, "squeeze", lip="down", k=1, glass=False, sit=True, hatat=(-3, 0, 3), left=((40, 56), (45, 52)), right=((40, 56), (45, 52)), lo=True, ro=True)]),
    "last": ([260, 260], False, lambda: [him(.16, "sad", (-2, 3), "down", k=j, sit=True, glass=False, hatat=(-3, 1, 3), held=board(j), left=((34, 68), (32, 74)), right=((34, 66), (-12 + j * 3, 64)), pen_=150) for j in (0, 1)]),
    "sigh": ([400], False, lambda: [him(.06, "shut", lip="grin", sit=True, glass=False, hatat=(-3, 1, 3), left=((36, 68), (36, 78)), right=((36, 68), (36, 78)))]),
    "empty": ([1000], False, lambda: [him(0, "dead", lip="rest", sit=True, glass=False, hatat=(-5, 2, 4), left=((36, 70), (37, 80)), right=((36, 70), (37, 80)))]),
}


def make(s, show):
    tags = [dict(name=n, times=t, **({"once": True} if once else {})) for n, (t, once, _) in MIDDLE.items()]
    s("sprite_create", quiet=True, name="rev", width=W, height=H, ramps=RAMPS, layers=["line", "back", "feet", "body", "face", "arms", "air"], tags=tags)
    cels, k = [], 0
    for n, (t, _, poses) in MIDDLE.items():
        all_ = poses()
        assert len(all_) == len(t), n
        for p in all_:
            cels += [cel(k, l, p.get(l, [])) for l in ("back", "feet", "body", "face", "arms", "air")] + [cel(k, "line", [outline("void", around="all", skip=["air"])])]
            k += 1
    for i in range(0, len(cels), 60): s("sprite_draw", quiet=True, name="rev", cels=cels[i:i + 60])
    show("rev")


def small(s, show, name, w, h, tags, frames, line_=False):
    s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "all"], tags=tags)
    cels = []
    for k, ops in enumerate(frames): cels += [cel(k, "all", ops)] + ([cel(k, "line", [outline("void", around="all")])] if line_ else [])
    s("sprite_draw", quiet=True, name=name, cels=cels)
    show(name)


def boxed(ops): return part(ops, color="void")


def stamp():
    """ONE STAR, says its foot."""
    x = 29
    return [boxed([ball(x, 11, 9, 8, "wood", .15), limb([(x, 17, 3.6), (x, 34, 5)], "wood", 0), rect(x - 8, 36, 17, 4, "gold.2"), rect(x - 8, 38, 17, 2, "gold.1")]),
            boxed([rect(x - 25, 40, 51, 11, "wood.1"), rect(x - 25, 40, 51, 2, "wood.2"), rect(x + 18, 42, 8, 9, "wood.0")]), boxed([rect(x - 25, 52, 51, 5, "red.1"), rect(x - 25, 52, 51, 1, "red.2")]), *star(x, 46, 4.4, "gold.2")]


def print_(k):
    c = ("red.1", "red.1", "red.0")[k]
    ring = lambda r, q: curve([(32 + r * math.cos(a * math.pi / 12), 20 + q * math.sin(a * math.pi / 12)) for a in range(25)], c, 2)
    ops = [ring(28, 16), ring(23, 12.4), poly([(32 + (9 if j % 2 == 0 else 4) * math.cos(math.radians(j * 36 - 90)), 20 + (7 if j % 2 == 0 else 3) * math.sin(math.radians(j * 36 - 90))) for j in range(10)], c, curved=False)]
    return ops + [rect((i * 17 + 5) % 60, (i * 11 + 3) % 38, 3 + k * 3, 1 + k, "none", mode="erase") for i in range(12 + 14 * k)]


def ring(w, h, inner, outer, g):
    """Red: here it comes down. Gold: the best seats."""
    cx, cy, ops = w / 2, h / 2, []
    n = 10
    for k in range(n):
        a = (k + g / 3) * 2 * math.pi / n
        x, y = cx + outer[0] * math.cos(a), cy + outer[1] * math.sin(a)
        ops += [part(star(x, y, 3.6, "gold.2"), color="gold.0")]
    for k in range(6):
        p = [(cx + inner[0] * math.cos(math.radians(a)), cy + inner[1] * math.sin(math.radians(a))) for a in range(k * 60 - g * 6, k * 60 + 41 - g * 6, 5)]
        ops += [curve([(x, y + 1) for x, y in p], "void", 2), curve(p, "red.2", 2)]
    return ops


def five(state, k=0):
    """One of his own five stars. They have been told so for years."""
    x, y, d = 20, 21 - (state == "awake") * (k % 2), state == "dark"
    ops = [boxed([limb([(x + s * 5, y + 9, 1.7), (x + s * 6, 36, 1.7)], "felt", 0), ell(x + s * 7, 36.5, 3, 1.7, "felt.1")]) for s in (-1, 1)] if not d else []
    if d: y = 26
    body = star(x, y, 16, "gold.2" if not d else "felt.1", "void", "gold.3" if not d else "felt.2")
    ops += body
    if state == "awake": ops += [e for s in (-1, 1) for e in (rect(x + s * 4 - 1, y - 3, 2, 4, "void"), line(x + s * 7, y - 6 + k % 2, x + s * 3, y - 5, "void"))] + [curve([(x - 3, y + 4), (x, y + 5), (x + 4, y + 3)], "void", 1)]
    elif state == "hit": ops += [e for s in (-1, 1) for e in (line(x + s * 6, y - 4, x + s * 3, y - 2, "void"), line(x + s * 6, y, x + s * 3, y - 2, "void"))] + [ell(x, y + 5, 2.4, 2.4, "red.0")]
    else: ops += [e for s in (-1, 1) for e in (line(x + s * 6, y - 1, x + s * 3, y - 1, "felt.0"),)]
    return ops


def pip(on): return star(5, 5, 4.6, "gold.2", "gold.0", "gold.3") if on else [part(star(5, 5, 4, "paper.1"), color="paper.1")]
def blob(k): return [boxed([ell(10, 10, 6 + k % 2, 6 - k % 2, "ink.2"), ell(11, 12, 4, 3, "ink.1", mode="inside"), rect(7, 6, 2, 2, "ink.3"), *[ell(*pol(10, 10, 8, a + k * 40), 1.5, 1.5, "ink.2") for a in (20, 150, 260)]])]
def splat(k): return [part([ell(22, 14, 14 - k * 3, 7.4 - k * 1.6, "ink.1"), *[ell(22 + (18 - k * 3) * math.cos(a), 14 + (10 - k * 2) * math.sin(a), 2.4 - k * .5, 1.6 - k * .3, "ink.1") for a in (0, .9, 2.2, 3.3, 4.1, 5.3)], ell(18, 12, 6 - k * 2, 2, "ink.2", mode="inside")], color="ink.0")]


def big_pen(k):
    """It runs over the floor by itself, on its nib."""
    return pen(26 + k % 2, 30, 100 - k % 2 * 4, 62, 24)


def dart(): return pen(12, 21, 90, 36, 15)


def arrow(k):
    x = 6 + k * 3
    p = [(x, 10), (x + 18, 10), (x + 18, 4), (x + 34, 15), (x + 18, 26), (x + 18, 20), (x, 20)]
    return [part([poly(p, "gold.2", curved=False), poly([(x, 10), (x + 18, 10), (x + 18, 4), (x + 34, 15), (x + 18, 13), (x, 13)], "gold.3", mode="inside", curved=False)], color="gold.0")]


def main():
    client, demo, exe, config, out = sys.argv[1:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="Critic")
        except ToolError: s("project_create", quiet=True, folder="Critic", id="Critic", title="The Reviewer", author="Hyrule Below", description="A boss of Hyrule Below")

        def show(name):
            s("sprite_info", name=name)
            s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        def fresh(name):
            if only and name not in only: return False
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            return True

        if fresh("rev"): make(s, show)
        if fresh("rev_stamp"): small(s, show, "rev_stamp", 58, 60, [dict(name="stamp", times=[100])], [stamp()])
        if fresh("rev_print"): small(s, show, "rev_print", 64, 40, [dict(name=n, times=[100]) for n in ("wet", "dry", "old")], [print_(k) for k in range(3)])
        if fresh("rev_ring"): small(s, show, "rev_ring", 120, 80, [dict(name="ring", times=[120] * 3)], [ring(120, 80, (27, 17), (54, 35), g) for g in range(3)])
        if fresh("rev_rings"): small(s, show, "rev_rings", 84, 56, [dict(name="ring", times=[120] * 3)], [ring(84, 56, (15, 10), (37, 24), g) for g in range(3)])
        if fresh("rev_star"): small(s, show, "rev_star", 40, 42, [dict(name="awake", times=[260, 260]), dict(name="hit", times=[100]), dict(name="dark", times=[100])], [five("awake"), five("awake", 1), five("hit"), five("dark")])
        if fresh("rev_pip"): small(s, show, "rev_pip", 11, 11, [dict(name=n, times=[100]) for n in ("on", "off")], [pip(True), pip(False)])
        if fresh("rev_blob"): small(s, show, "rev_blob", 21, 21, [dict(name="fly", times=[70] * 3)], [blob(k) for k in range(3)])
        if fresh("rev_splat"): small(s, show, "rev_splat", 44, 28, [dict(name=n, times=[100]) for n in ("wet", "dry", "old")], [splat(k) for k in range(3)])
        if fresh("rev_pen"): small(s, show, "rev_pen", 52, 72, [dict(name="run", times=[60, 60])], [big_pen(k) for k in (0, 1)])
        if fresh("rev_dart"): small(s, show, "rev_dart", 25, 46, [dict(name="fly", times=[100])], [dart()])
        if fresh("rev_arrow"): small(s, show, "rev_arrow", 48, 32, [dict(name="go", times=[140] * 3)], [arrow(k) for k in range(3)])


if __name__ == "__main__": main()
