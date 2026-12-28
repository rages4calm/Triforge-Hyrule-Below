"""The Front Desk's drawings (Content/Art/frontdesk*.aseprite), made with the GD Editor's drawing server. All of it is our own.
python tools/art/desk.py CLIENT_FOLDER DEMO_FOLDER SERVER_EXE CONFIG PREVIEW_FOLDER [name ...]
CLIENT_FOLDER has gde.py, DEMO_FOLDER has pen.py. The files come out in the config's root, FrontDesk/Art."""
import math, os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

W, H, CX, FLOOR = 128, 88, 64, 85
RAMPS = {
    "wood": ["#26122A", "#4C2236", "#7E3E36", "#AE663C", "#D89850", "#F6CE86"],
    "brass": ["#5A3420", "#A8681E", "#E8AE38", "#FFF0A0"],
    "paper": ["#6A6488", "#B4AEC4", "#ECE4D4", "#FFFCEE"],
    "steel": ["#2C3050", "#4E5C80", "#7C90AC", "#B6CCD4"],
    "fluff": ["#7C2850", "#D85884", "#FFA4B4"],
    "lamp": ["#0E4038", "#1E8058", "#70D880"],
    "red": ["#781828", "#D83838", "#FF6A50"],
    "void": "#140A1C",
}
FONT = {
    "A": "010 101 111 101 101", "B": "110 101 110 101 110", "C": "011 100 100 100 011", "D": "110 101 101 101 110", "E": "111 100 110 100 111",
    "G": "0111 1000 1011 1001 0111", "I": "1 1 1 1 1", "K": "101 101 110 101 101", "L": "100 100 100 100 111", "M": "10001 11011 10101 10001 10001",
    "N": "1001 1101 1011 1001 1001", "O": "010 101 101 101 010", "P": "110 101 110 100 100", "R": "110 101 110 101 101", "S": "011 100 010 001 110",
    "T": "111 010 010 010 010", "U": "101 101 101 101 111", "V": "101 101 101 101 010", "W": "10001 10001 10101 11011 10001", "Y": "101 101 010 010 010",
    "5": "111 100 110 001 110", " ": "00 00 00 00 00", ".": "0 0 0 0 1", "!": "1 1 1 0 1",
}


def wide(text): return sum(len(FONT[c].split()[0]) + 1 for c in text) - 1


def words(text, x, y, color, times=1, high=0, **k):
    """Letters of three by five; x is the middle."""
    x = round(x - wide(text) * times / 2)
    high = high or times
    ops = []
    for c in text:
        rows = FONT[c].split()
        for j, row in enumerate(rows):
            for i, bit in enumerate(row):
                if bit == "1": ops.append(rect(x + i * times, y + j * high, times, high, color, **k))
        x += (len(rows[0]) + 1) * times
    return ops


def slipper(side, up=0, out=0):
    """It is tired: rabbit slippers."""
    x, y = CX + side * (22 + out), FLOOR - up
    ears = [limb([(x + side * 1 + e, y - 8, 2), (x + side * 1 + e * 1.9, y - 14, 1.7)], "fluff", .06) for e in (-3, 3)]
    return part(ears + [ball(x, y - 4.5, 10, 5, "fluff", .04), rect(x - 7, y, 15, 1, "fluff.0"), rect(x - 4, y - 5, 2, 2, "void"), rect(x + 3, y - 5, 2, 2, "void"), rect(x - 1, y - 3, 3, 1, "paper.3")], color="fluff.0")


def drawer(x, y, w, h, gap=0):
    return [rect(x, y, w, h, "wood.1"), rect(x + 1, y + 1, w - 2, h - 2, "wood.3" if not gap else "wood.4"), rect(x + 1, y + 1, w - 2, 1, "wood.5" if gap else "wood.4"), rect(x + 1, y + h - 2, w - 2, 1, "wood.2"),
            rect(x + w // 2 - 2, y + h // 2 - 1, 5, 2, "brass.2"), rect(x + w // 2 - 2, y + h // 2 - 1, 2, 1, "brass.3"), rect(x + w // 2 - 2, y + h // 2 + 1, 5, 1, "wood.1")]


def eye(side, state, look, y):
    x = CX + side * 11
    if state == "shut":
        return [ell(x, y, 7, 6, "wood.2"), ell(x, y, 6, 5, "wood.4"), ell(x + 1, y + 1, 5, 4, "wood.3", mode="inside"), curve([(x - 6, y + 1), (x, y + 4), (x + 6, y + 1)], "void", 2), curve([(x - 5, y + 7), (x, y + 8.5), (x + 5, y + 7)], "wood.1")]
    if state == "squeeze":
        return [line(x - side * 5, y + 1, x + side * 5, y - 3, "void", size=2), line(x - side * 5, y + 1, x + side * 5, y + 5, "void", size=2)]
    if state == "dizzy":
        return [ell(x, y, 7, 7, "wood.1"), ell(x, y, 6, 6, "paper.3"), curve([pol(x, y, 5.2 - k * .55, look * 90 + side * k * 62) for k in range(9)], "void", 1)]
    lid = {"tired": 6, "bored": 8, "low": 9, "wide": 0, "angry": 5}[state]
    ops = [ell(x, y, 7, 7, "wood.1"), ell(x, y, 6, 6, "paper.3"), ell(x, y + 1, 5, 5, "paper.2", mode="inside"), ell(x - 1, y, 5, 5, "paper.3", mode="inside")]
    px_, py_ = x + look, y + (0 if state == "wide" else 2.5)
    ops += [ell(px_, py_, 2.2 if state != "wide" else 1.8, 2.6 if state != "wide" else 1.8, "void"), rect(round(px_) - 1, round(py_) - 2 + (state == "wide"), 1, 1, "paper.3")]
    if lid:
        ops += [poly([(x - 7, y - 7), (x + 7, y - 7), (x + 7, y - 7 + lid), (x - 7, y - 7 + lid)], "wood.3", mode="inside"), rect(x - 6, y - 7 + lid, 13, 1, "wood.0", mode="inside"), rect(x - 4, y - 6, 6, 1, "wood.4", mode="inside")]
    ops += [curve([(x - 6, y + 7), (x, y + 9), (x + 6, y + 7)], "wood.1"), curve([(x - 5, y + 9), (x, y + 11), (x + 5, y + 9)], "wood.2")]
    if state == "wide": ops += [line(x - 5, y - 11, x + 5, y - 11, "wood.0", size=2)]
    else:
        a, b = (-10, -7) if state != "angry" else (-6, -10)     # tired brows hang at the outside
        ops += [line(x - side * 5, y + a, x + side * 6, y + b, "wood.0", size=2)]
    return ops


def mouth(state, y):
    if state == "flat": return [rect(CX - 8, y, 17, 3, "wood.0"), rect(CX - 7, y + 1, 15, 1, "void"), rect(CX - 8, y + 3, 17, 1, "wood.4")]
    if state == "sad": return [curve([(CX - 8, y + 4), (CX - 3, y + 1), (CX + 3, y + 1), (CX + 8, y + 4)], "void", 2)]
    if state == "ticket": return mouth("flat", y) + [part([rect(CX - 5, y + 2, 11, 9, "paper.3"), rect(CX - 5, y + 2, 11, 1, "paper.1"), rect(CX - 3, y + 5, 7, 1, "paper.0"), rect(CX - 3, y + 7, 7, 1, "paper.0")], color="wood.0")]
    if state == "next": return [ell(CX, y + 2, 9, 5.5, "wood.0"), ell(CX, y + 2, 8, 4.5, "void"), ell(CX, y + 5, 5, 2.5, "fluff.1", mode="inside"), rect(CX - 5, y - 2, 11, 2, "paper.3")]
    if state == "o": return [ell(CX, y + 2, 4, 3.5, "wood.0"), ell(CX, y + 2, 3, 2.5, "void")]
    if state == "wave": return [curve([(CX - 9, y + 2), (CX - 5, y), (CX - 1, y + 3), (CX + 4, y), (CX + 9, y + 3)], "void", 2)]


def shutter(T, much, peek=0, bump=0):
    """Rolled down so far (0 to 1), over all of the front."""
    y1 = round(T + (77 - T) * much)
    if y1 - T < 3: return []
    ops = [rect(CX - 36, T, 73, y1 - T, "steel.2")]
    for k, y in enumerate(range(y1 - 4, T - 4, -4)):
        ops += [rect(CX - 36, y, 73, 1, "steel.3", mode="inside"), rect(CX - 36, y + 3, 73, 1, "steel.1", mode="inside")]
    ops += [rect(CX - 36, T, 73, 2, "steel.0", mode="inside"), rect(CX - 36, y1 - 3, 73, 3, "steel.1"), rect(CX - 36, y1 - 3, 73, 1, "steel.3"), rect(CX - 4, y1 - 2, 9, 1, "brass.2")]
    ops += [rect(CX - 36, T, 2, y1 - T, "steel.1"), rect(CX + 35, T, 2, y1 - T, "steel.1")]
    if peek:
        for s in (-1, 1):
            x = CX + s * 25
            ops += [ell(x, T + 9, 6, 4, "void"), ell(x, T + 9, 2.5, 2.5, "paper.3"), rect(x + peek - 1, T + 8, 2, 3, "void")]
    if much > .9 and y1 - T > 18:
        y = T + min(6, max(1, y1 - T - 20)) + bump
        ops += [part([rect(CX - 17, y, 35, 19, "paper.3"), rect(CX - 17, y + 17, 35, 2, "paper.1"), *words("BACK IN", CX + .5, y + 3, "wood.0"), *words("5 MIN", CX + .5, y + 10, "red.1")], color="wood.0"),
                rect(CX - 15, y - 4, 1, 4, "wood.0"), rect(CX + 15, y - 4, 1, 4, "wood.0")]
    return [part(ops, color="steel.0")]


def bell(y, dx=0, lit=False, tilt=0):
    """y: the counter under it."""
    x = CX + dx
    dome = [ell(x, y - 4, 10, 9, "brass.2"), ell(x + 4, y - 2, 8, 9, "brass.1", mode="inside"), ell(x - 1, y - 4, 8.4, 8.4, "brass.2", mode="inside"), rect(x - 12, y - 2, 25, 9, "none", mode="erase")]
    dome += [curve([(x - 7, y - 5), (x - 5, y - 9), (x - 2, y - 11)], "brass.3", 2)] + ([ell(x + 1, y - 7, 3, 4, "brass.3", mode="inside")] if lit else [])
    return part([rect(x + tilt - 1, y - 16, 3, 4, "brass.2"), rect(x + tilt - 1, y - 16, 1, 2, "brass.3"), group(dome), rect(x - 10, y - 3, 21, 1, "brass.3" if lit else "brass.2"),
                 rect(CX - 12, y - 2, 25, 3, "brass.0"), rect(CX - 11, y - 2, 23, 1, "brass.1")], color="brass.0")


def lamp(y, on=True):
    x = CX + 27
    ops = [part([rect(x - 5, y - 2, 11, 2, "brass.1"), rect(x, y - 11, 2, 9, "brass.2")], color="brass.0"),
           part([band([(x - 9, y - 11), (x - 6, y - 17), (x + 7, y - 17), (x + 10, y - 11)], "lamp", (x - 8, y - 17), (x + 9, y - 11), [2, 1, 1, 0] if on else [1, 0, 0])], color="lamp.0")]
    if on: ops += [rect(x - 7, y - 10, 15, 1, "brass.3")]
    return ops


def papers(y, n=5):
    ops = []
    for k in range(n):
        ops += [rect(CX - 34 + (k * 7) % 3, y - 3 - k * 2, 17, 2, "paper.3"), rect(CX - 34 + (k * 7) % 3, y - 2 - k * 2, 17, 1, "paper.1")]
    return [part(ops, color="paper.0")]


def arm(side, elbow, hand, fist="flat", y0=50, tool=None):
    """A clerk's blue sleeve with a garter, and a white glove. Places from the middle of the desk."""
    a, b, c = (CX + side * 34, y0), (CX + side * elbow[0], elbow[1]), (CX + side * hand[0], hand[1])
    d = math.atan2(c[1] - b[1], c[0] - b[0]); ux, uy = math.cos(d), math.sin(d)
    mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    sleeve = part([limb([(*a, 4.2), (*b, 4.6), (c[0] - 6 * ux, c[1] - 6 * uy, 4.4)], "steel", .06), limb([(mid[0] - 1, mid[1], 4.8), (mid[0] + 1, mid[1], 4.8)], "red", 0),
                   limb([(c[0] - 6 * ux, c[1] - 6 * uy, 4.8), (c[0] - 5 * ux, c[1] - 5 * uy, 4.8)], "paper", .1)], color="steel.0")
    x, y = c
    if fist == "flat":
        way = -side
        h = [limb([(x - way * 5, y - 1, 3.4), (x + way * 2, y - 1, 3.4)], "paper", .14)] + [limb([(x + way * 3, y - 2 + k * 2, 1.4), (x + way * (9 - abs(k - 1)), y - 1.5 + k * 2, 1.4)], "paper", .16) for k in range(3)] + [line(x + way * 4, y - 1 + k * 2, x + way * 8, y - .5 + k * 2, "paper.1") for k in range(2)]
    elif fist == "open": h = [ball(x, y, 4.6, 4.6, "paper", .12)] + [limb([(x, y, 1.9), (*pol(x, y, 9, math.degrees(d) + k), 1.7)], "paper", .16) for k in (-62, -22, 20, 60)]
    elif fist == "point": h = [ball(x, y, 4.6, 4.2, "paper", .12), limb([(x, y - 2, 1.9), (x, y - 11, 1.8)], "paper", .16), line(x - 1, y + 1, x + 3, y + 1, "paper.1")]
    else: h = [ball(x, y, 5, 4.6, "paper", .12), line(x - 2, y - 1, x + 3, y - 1, "paper.1"), line(x - 2, y + 1, x + 3, y + 1, "paper.1")]
    thing = [stamp(x, y - 5)] if tool == "stamp" else [plane(x - 2, y - 7)] if tool == "plane" else []
    return [sleeve] + thing + [part(h, color="paper.0")]


def stamp(x, y):
    """Held by its neck, the rubber up: he is about to turn it over on somebody."""
    x, y = round(x), round(y)
    return part([rect(x - 1, y - 2, 3, 9, "wood.5"), rect(x + 1, y - 2, 1, 9, "wood.3"), rect(x - 8, y - 6, 17, 4, "wood.3"), rect(x - 8, y - 6, 17, 1, "wood.5"), rect(x - 8, y - 9, 17, 3, "steel.0"), rect(x - 8, y - 9, 17, 1, "red.1"), rect(x - 3, y - 2, 7, 2, "brass.2")], color="wood.0")


def plane(x, y): return part([poly([(x + 9, y - 1), (x - 11, y - 4), (x + 5, y - 6)], "paper.3"), poly([(x + 9, y - 1), (x - 11, y - 4), (x + 2, y + 4)], "paper.1")], color="paper.0")


def desk(d=0, eyes="tired", look=0, lips="flat", shut=0.0, peek=0, hold=True, right=((40, 58), (30, 38)), rf="flat", tool=None, left=None, lit=False, bdx=0, tilt=0, on=True, feet=((0, 0), (0, 0)), gap=0, up=0, air=(), n=5, arms=True, bump=0):
    """d: pressed down by so much; up: all of it higher; shut: the shutter."""
    T, C = 47 + d, 40 + d
    f = d * 6 // 10
    body = [rect(CX - 37, T, 75, 77 - T, "wood.2"), rect(CX - 22, T, 45, 77 - T, "wood.3"), rect(CX - 22, T, 45, 3, "wood.2"), rect(CX - 22, T, 1, 77 - T, "wood.1"), rect(CX + 22, T, 1, 77 - T, "wood.1"), rect(CX - 21, T + 3, 1, 74 - T, "wood.4"),
            rect(CX - 37, T, 1, 77 - T, "wood.4"), rect(CX + 36, T, 2, 77 - T, "wood.1"), rect(CX - 37, 75, 75, 2, "wood.1")]
    high = (74 - T) // 2
    for s in (-1, 1):
        for k in range(2):
            body += drawer(CX - 35 + (57 if s > 0 else 0), T + 2 + k * (high), 13, high - 1, gap if (k + (s > 0)) % 2 else 0)
    front = [part(body, color="wood.0")]
    y = 57 + f + d // 3
    face = [] if shut >= 1 else eye(-1, eyes, look, y) + eye(1, eyes, look, y) + [part([ball(CX, y + 5, 3, 2.6, "brass", .1)], color="brass.0")] + mouth(lips, 70 + (d + 1) // 3)
    lip = part([poly([(CX - 34, C - 6), (CX + 34, C - 6), (CX + 42, C + 1), (CX - 42, C + 1)], "wood.4"), poly([(CX - 32, C - 6), (CX - 4, C - 6), (CX - 14, C + 1), (CX - 40, C + 1)], "wood.5", mode="inside"),
                rect(CX - 42, C + 1, 85, 6, "wood.3"), rect(CX - 42, C + 1, 85, 1, "wood.5"), rect(CX - 42, C + 5, 85, 2, "wood.2")], color="wood.0")
    base = C - 2
    top = [lip] + (papers(base, n) if n else []) + ([] if shut >= 1 else lamp(base, on)) + [bell(base, bdx, lit, tilt)]
    ar = []
    if arms and shut < .5:
        if left: ar += arm(-1, *left[:2], left[2] if len(left) > 2 else "open", 50 + d)
        elif hold: ar += arm(-1, (45, 30 + d), (0, 20 + d), "flat", 50 + d)
        ar += arm(1, *right, rf, 50 + d, tool)
    p = dict(feet=[slipper(-1, *feet[0]), slipper(1, *feet[1])], desk=front, face=face + shutter(T, shut, peek, bump), top=top, arms=ar)
    if up: p = {k: [group(v, dy=-up)] if v else [] for k, v in p.items()}
    p["air"] = list(air)
    return p


def shine(x, y, r=4): return [line(x - r, y, x + r, y, "brass.3"), line(x, y - r, x, y + r, "brass.3"), rect(x - 1, y - 1, 3, 3, "paper.3")]
def rings(x, y, r): return [curve([pol(x + s * 4, y, r, a) for a in ((-38, 0, 38) if s > 0 else (142, 180, 218))], "brass.3", 2 if r < 16 else 1) for s in (-1, 1)]
def puff(x, y, r): return [ball(x, y, r, r * .7, "paper", .1)]


def pile(n, tidy=True, belled=True, b=0):
    """What is left at closing time: forms, squared off."""
    ops = []
    for k in range(n):
        y, j = 82 - k * 3, 0 if tidy else (k * 5) % 7 - 3
        ops.append(part([rect(CX - 20 + j, y, 41, 3, "paper.3"), rect(CX - 20 + j, y + 2, 41, 1, "paper.1"), *([rect(CX + 12 + j, y, 6, 3, "red.1")] if k % 3 == 1 else [])], color="paper.0"))
    top = 82 - n * 3 + 3
    if tidy: ops += [rect(CX - 4, top - 1, 9, 86 - top, "red.1"), rect(CX + 3, top - 1, 2, 86 - top, "red.0")]
    return dict(desk=ops, top=[bell(top - 1, b)] if belled else [])


MIDDLE = {
    # name: (times, once, poses)
    "idle": ([420, 260, 420, 140], False, lambda: [desk(), desk(d=1, right=((40, 59), (30, 39))), desk(look=2, right=((40, 58), (30, 36))), desk(d=1, eyes="shut", right=((40, 59), (30, 39)))]),
    "ticket": ([160, 160, 500], True, lambda: [desk(d=2, eyes="shut"), desk(lips="ticket", eyes="low"), desk(lips="ticket", eyes="bored", look=-1)]),
    "wind": ([90, 1200], True, lambda: [desk(right=((44, 46), (46, 34)), rf="fist", tool="stamp"), desk(eyes="angry", right=((49, 40), (47, 20)), rf="fist", tool="stamp", lips="sad")]),
    "slam": ([90, 120, 200], True, lambda: [desk(d=4, eyes="squeeze", lips="sad", right=((46, 54), (40, 36)), rf="fist", tool="stamp", bdx=1), desk(d=2, eyes="low", right=((46, 52), (40, 34)), rf="fist", tool="stamp"), desk(eyes="bored", right=((44, 54), (38, 34)), rf="fist", tool="stamp")]),
    "aim": ([140, 1000], True, lambda: [desk(eyes="bored", look=2, right=((45, 48), (44, 30)), rf="fist", tool="plane"), desk(eyes="low", look=-2, right=((50, 42), (52, 24)), rf="fist", tool="plane")]),
    "throw": ([80, 320], True, lambda: [desk(d=1, eyes="bored", look=-2, right=((44, 38), (30, 28)), rf="open"), desk(eyes="shut", right=((42, 52), (34, 36)))]),
    "rattle": ([60, 60], False, lambda: [desk(d=1, eyes="squeeze", lips="wave", gap=1), desk(d=2, eyes="squeeze", lips="wave", gap=1, right=((41, 59), (30, 40)))]),
    "push": ([80, 600], True, lambda: [desk(d=-1, eyes="wide", lips="o", gap=1), desk(d=1, eyes="low", lips="o", gap=1)]),
    "wag": ([110, 110, 110, 110], False, lambda: [desk(eyes="bored", lips="sad", right=((46, 46), (42 + k, 30)), rf="point") for k in (0, 3, 0, -3)]),
    "next": ([110, 130, 110, 130], False, lambda: [desk(d=-1 if k % 2 == 0 else 1, eyes="wide", lips="next", lit=k % 2 == 0, tilt=(k % 2) * 2 - 1, right=((48, 46), (50 + k % 2, 32 - k % 2 * 3)), rf="open", left=((48, 46), (50 + k % 2, 32 - k % 2 * 3)),
                                                               air=shine(CX - 6, 27, 3 + k % 2 * 2) if k < 2 else shine(CX + 9, 30, 4 - k % 2)) for k in range(4)]),
    "hurt": ([110, 160], True, lambda: [desk(d=5, eyes="squeeze", lips="wave", bdx=2, tilt=2, right=((46, 40), (50, 30)), rf="open", left=((46, 40), (50, 30))), desk(d=2, eyes="squeeze", lips="wave", bdx=-1, right=((47, 46), (50, 36)), rf="open", left=((47, 46), (50, 36)))]),
    "close": ([160, 90, 90, 90, 200], True, lambda: [desk(eyes="bored", right=((44, 40), (30, 34)), rf="point"), desk(eyes="low", shut=.35), desk(shut=.7, eyes="low"), desk(d=2, shut=1), desk(shut=1)]),
    "shut": ([900, 700, 160], False, lambda: [desk(shut=1), desk(shut=1, peek=1), desk(shut=1, peek=-1)]),
    "crouch": ([90, 400], True, lambda: [desk(d=4, shut=1), desk(d=8, shut=1, peek=1, feet=((0, 2), (0, 2)))]),
    "jump": ([90, 400], True, lambda: [desk(d=-1, shut=1, tilt=0, feet=((-0, 0), (0, 0)), n=0, air=[]), desk(shut=1, d=0, feet=((-1, -2), (-1, -2)), n=0, up=2, bump=1)]),
    "squat": ([90, 130, 130, 130], False, lambda: [desk(d=[10, 9, 10, 9][k], shut=1, lit=k != 2, bdx=[0, 2, -2, 1][k], tilt=[0, 2, -2, 1][k], feet=((0, 4), (0, 4)), n=0, air=rings(CX, 36, 15 + k % 2 * 3) if k else puff(17, 79, 6) + puff(111, 79, 6)) for k in range(4)]),
    "ring": ([60, 60, 60, 60], False, lambda: [desk(d=[4, 8, 5, 7][k], shut=1, lit=True, bdx=[-2, 2, -1, 1][k], tilt=[2, -2, 2, -2][k], feet=((0, k % 2 * 2), (0, 2 - k % 2 * 2)), n=0, air=rings(CX, 30, 15 + k * 3), bump=k % 2) for k in range(4)]),
    "dizzy": ([120, 120, 120, 120], False, lambda: [desk(d=2 + k % 2, eyes="dizzy", look=k, lips="wave", lit=k % 2 == 0, bdx=k % 2, right=((46, 56), (47, 66 + k % 2)), rf="open", left=((46, 56), (47, 66 + k % 2)), n=0, feet=((0, 3), (0, 3)), air=shine(CX - 6, 30, 3 + k % 2 * 2)) for k in range(4)]),
    "tired": ([200, 260, 200, 240], True, lambda: [desk(d=3, eyes="squeeze", lips="wave", hold=False, left=((46, 58), (46, 68)), right=((46, 58), (46, 68)), rf="open"), desk(d=1, eyes="bored", lips="flat", left=((40, 58), (30, 38), "flat")),
                                                   desk(eyes="low", right=((46, 40), (32, 23)), rf="fist", left=((40, 58), (30, 38), "flat")), desk(d=1, eyes="shut", on=False, right=((46, 48), (32, 34)), rf="fist", left=((40, 58), (30, 38), "flat"))]),
    "fold": ([160, 130, 130, 160], True, lambda: [desk(d=8, eyes="shut", on=False, arms=False), desk(d=18, shut=1, arms=False, n=3, feet=((0, 5), (0, 5))), dict(**pile(10, False, True, 2), air=puff(30, 78, 8) + puff(98, 78, 8)), dict(**pile(9, False), air=puff(22, 76, 5) + puff(106, 76, 5))]),
    "pile": ([200, 200, 1000], True, lambda: [pile(9, True), pile(9, True, True, 3), pile(9, True, True, 0)]),
    "rest": ([1000], False, lambda: [pile(9, True, False)]),
}


def make(s, show):
    tags = [dict(name=n, times=t, **({"once": True} if once else {})) for n, (t, once, _) in MIDDLE.items()]
    s("sprite_create", quiet=True, name="frontdesk", width=W, height=H, ramps=RAMPS, layers=["line", "desk", "face", "feet", "top", "arms", "air"], tags=tags)
    cels, k = [], 0
    for n, (t, _, poses) in MIDDLE.items():
        all_ = poses()
        assert len(all_) == len(t), n
        for p in all_:
            cels += [cel(k, l, p.get(l, [])) for l in ("feet", "desk", "face", "top", "arms", "air")] + [cel(k, "line", [outline("void", around="all", skip=["air"])])]
            k += 1
    for i in range(0, len(cels), 70): s("sprite_draw", quiet=True, name="frontdesk", cels=cels[i:i + 70])
    show("frontdesk")


def small(s, show, name, w, h, tags, frames, line_=True):
    s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "all"], tags=tags)
    cels = []
    for k, ops in enumerate(frames): cels += [cel(k, "all", ops)] + ([cel(k, "line", [outline("void", around="all")])] if line_ else [])
    s("sprite_draw", quiet=True, name=name, cels=cels)
    show(name)


def big_stamp(d=0):
    x = 20
    return [part([ball(x, 9 + d, 7, 6.5, "red", .12), rect(x - 3, 9 + d, 2, 2, "paper.3")], color="red.0"), part([band([(x - 3, 15 + d), (x + 3, 15 + d), (x + 4, 27 + d), (x - 4, 27 + d)], "wood", (x - 4, 0), (x + 4, 0), [5, 4, 3, 2])], color="wood.0"),
            part([rect(x - 6, 26 + d, 13, 3, "brass.2"), rect(x - 6, 28 + d, 13, 1, "brass.1")], color="brass.0"),
            part([rect(x - 16, 30 + d, 33, 9 - d // 2, "wood.3"), rect(x - 16, 30 + d, 33, 2, "wood.5"), rect(x - 16, 37, 33, 2, "wood.2"), rect(x - 16, 39, 33, 3, "red.1"), rect(x - 16, 41, 33, 1, "red.0")], color="wood.0")]


def imprint(text):
    x, y = 23, 14
    ops = [rect(2, 4, 42, 21, "red.2"), rect(4, 6, 38, 17, "none", mode="erase")]
    ops += words(text, x, 10, "red.2", 2 if wide(text) * 2 < 34 else 1, 2)
    ops += [rect(a, b, 2, 1, "none", mode="erase") for a, b in ((9, 4), (30, 5), (2, 13), (42, 19), (17, 24), (36, 23))]
    return ops


def mark(g):
    ops = []
    x0, y0, x1, y1 = 2 + g, 2 + g, 41 - g, 31 - g
    for x, y, dx, dy in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        for c, o in (("void", 1), ("red.1", 0)):
            ops += [line(x + o, y + o, x + dx * 10 + o, y + o, c, size=2), line(x + o, y + o, x + o, y + dy * 8 + o, c, size=2)]
    return ops


def flyer(way):
    """A dart from above: a light wing and a dark one."""
    turn = {"e": 0, "se": 45, "s": 90, "ne": -45, "n": -90}[way]
    def at(x, y): a = math.radians(turn); return (12 + x * math.cos(a) - y * math.sin(a), 12 + x * math.sin(a) + y * math.cos(a))
    w = 6 if len(way) > 1 else 8
    nose, up, in_, low = at(9, 0), at(-w, -7), at(-4, 0), at(-w, 7)
    light, dark = ("paper.1", "paper.3") if way in ("s", "n") and turn > 0 else ("paper.3", "paper.1")
    return [part([poly([nose, up, in_], light, curved=False), poly([nose, low, in_], dark, curved=False), line(*nose, *in_, "paper.0")], color="paper.0")]


def rolling(k):
    """The bell over and over (quarter turns: nothing gets ragged)."""
    x, y = 12, 12
    b = [ell(x, y + 1, 7, 7, "brass.2"), rect(x - 8, y + 5, 17, 5, "none", mode="erase"), rect(x - 1, y - 9, 3, 4, "brass.2"), rect(x - 8, y + 4, 17, 3, "brass.0"), rect(x - 8, y + 4, 17, 1, "brass.1"), ell(x - 3, y - 2, 2, 3, "brass.3", mode="inside"), rect(x + 4, y - 3, 3, 7, "brass.1", mode="inside")]
    return [part([group(b, rot=90 * k, pivot=[x, y], dx=1)], color="brass.0")]


def board(kind):
    return [group(face_of(kind), dx=1, dy=1)]


def face_of(kind):
    ops = [part([rect(2, 2, 58, 30, "brass.1"), rect(2, 2, 58, 1, "brass.3"), rect(2, 2, 1, 30, "brass.2"), rect(2, 31, 58, 1, "brass.0"), rect(4, 4, 54, 26, "void"), rect(5, 12, 52, 17, "wood.0")], color="brass.0")]
    ops += words({"break": "BACK IN", "closed": "SORRY"}.get(kind, "NOW SERVING"), 31, 5, "brass.3" if kind != "called" else "lamp.2")
    if kind == "break": ops += words("MIN", 40, 15, "brass.2", 2)
    if kind == "closed": ops += words("CLOSED", 31, 15, "red.1", 2)
    if kind == "called": ops += [rect(4, 29, 54, 1, "lamp.1"), rect(4, 4, 1, 26, "lamp.1"), rect(57, 4, 1, 26, "lamp.1")]
    return ops


def long_drawer():
    return [group(box(), dx=1, dy=2)]


def box():
    ops = [part([rect(2, 4, 56, 5, "wood.1"), rect(3, 5, 54, 4, "void"), rect(2, 9, 58, 13, "wood.3"), rect(2, 9, 58, 2, "wood.5"), rect(2, 20, 58, 2, "wood.2"), rect(2, 11, 54, 1, "wood.4"), *[rect(8 + k * 12, 12, 1, 8, "wood.2") for k in range(4)]], color="wood.0")]
    ops += [part([poly([(8 + k * 11, 9), (8 + k * 11, 2 + k % 2), (15 + k * 11, 2 + (k + 1) % 2), (17 + k * 11, 9)], "paper.3"), line(11 + k * 11, 6, 14 + k * 11, 6, "paper.1")], color="paper.0") for k in range(4)]
    ops += [part([rect(56, 3, 6, 20, "wood.4"), rect(56, 3, 6, 2, "wood.5"), rect(60, 5, 2, 18, "wood.2")], color="wood.0"), part([ball(65, 13, 3, 3.2, "brass", .1)], color="brass.0")]
    return ops


def main():
    client, demo, exe, config, out = sys.argv[1:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="FrontDesk")
        except ToolError: s("project_create", quiet=True, folder="FrontDesk", id="FrontDesk", title="The Front Desk", author="Hyrule Below", description="A boss of Hyrule Below")

        def show(name):
            s("sprite_info", name=name)
            s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        def fresh(name):
            if only and name not in only: return False
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            return True

        one = lambda *names: [dict(name=n, times=[100]) for n in names]
        if fresh("frontdesk"): make(s, show)
        if fresh("frontdesk_stamp"): small(s, show, "frontdesk_stamp", 40, 44, [dict(name="fall", times=[100]), dict(name="press", times=[80, 200], once=True)], [big_stamp(), big_stamp(4), big_stamp(1)])
        if fresh("frontdesk_ink"): small(s, show, "frontdesk_ink", 46, 28, one("denied", "void", "late", "no"), [imprint(t) for t in ("DENIED", "VOID", "LATE", "NO!")], False)
        if fresh("frontdesk_mark"): small(s, show, "frontdesk_mark", 46, 36, [dict(name="mark", times=[130, 130, 130, 130])], [mark(g) for g in (0, 2, 4, 2)], False)
        if fresh("frontdesk_plane"): small(s, show, "frontdesk_plane", 25, 25, one("e", "se", "s", "ne", "n"), [flyer(w) for w in ("e", "se", "s", "ne", "n")])
        if fresh("frontdesk_bell"): small(s, show, "frontdesk_bell", 26, 24, [dict(name="roll", times=[70] * 4)], [rolling(k) for k in range(4)])
        if fresh("frontdesk_board"): small(s, show, "frontdesk_board", 64, 36, one("serving", "called", "break", "closed"), [board(k) for k in ("serving", "called", "break", "closed")])
        if fresh("frontdesk_drawer"): small(s, show, "frontdesk_drawer", 74, 28, one("out"), [long_drawer()])


if __name__ == "__main__": main()
