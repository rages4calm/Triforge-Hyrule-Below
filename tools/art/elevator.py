"""The Lift's drawings (Content/Art/lift*.aseprite), made with the GD Editor's drawing server. All of it is our own.
python tools/art/elevator.py CLIENT_FOLDER DEMO_FOLDER SERVER_EXE CONFIG PREVIEW_FOLDER [name ...]
CLIENT_FOLDER has gde.py, DEMO_FOLDER has pen.py. The files come out in the config's root, TheLift/Art."""
import math, os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

W, H, CX, FLOOR = 116, 94, 58, 91
RAMPS = {
    "brass": ["#48202A", "#90501E", "#D2922C", "#F6CC58", "#FFF4B0"],
    "lack": ["#0E1E3C", "#143E5A", "#1E7078", "#3CA48C", "#8CDCAC"],
    "red": ["#380E30", "#74163E", "#BC2E48", "#F0685C"],
    "ivory": ["#84769A", "#D0C2CC", "#FFF8E2"],
    "glow": ["#FF8A34", "#FFD858", "#FFFFDC"],
    "iron": ["#1C1E34", "#3C4260", "#68728E", "#A4B0BE"],
    "tear": "#78C8F8", "void": "#120A1E",
}
TOP, DOOR, SILL = 27, 35, 84          # the cornice, the upper and the lower edge of the doorway
LEAF = 22                             # how wide a leaf is


def eye(x, y, side, state, look=0, down=0):
    """A porthole. side: -1 the left one."""
    ring = [ell(x, y, 9, 9, "brass.0"), ell(x, y, 8, 8, "brass.2"), curve([pol(x, y, 7.4, a) for a in (150, 190, 230, 270, 310)], "brass.4"), curve([pol(x, y, 7.4, a) for a in (-10, 30, 70, 110)], "brass.1")]
    glass = [ell(x, y, 6.4, 6.4, "brass.0"), ell(x, y, 5.6, 5.6, "ivory.2")]
    if state in ("shut", "happy"):
        bow = [(x - 4, y), (x, y + 2.5), (x + 4, y)] if state == "shut" else [(x - 4, y + 2), (x, y - 2), (x + 4, y + 2)]
        return ring + [ell(x, y, 6.4, 6.4, "brass.0"), ell(x, y, 5.6, 5.6, "lack.3"), ell(x + 1, y + 1.4, 5, 4.8, "lack.2", mode="inside"), curve(bow, "void", 2)]
    if state == "squeeze":
        return ring + glass + [line(x - side * 3, y, x + side * 3, y - 3, "void", size=2), line(x - side * 3, y, x + side * 3, y + 3, "void", size=2)]
    if state == "dizzy":
        return ring + glass + [line(x - 3, y - 3, x + 3, y + 3, "void", size=2), line(x + 3, y - 3, x - 3, y + 3, "void", size=2)]
    px_, py_ = x + look, y + down + (0 if state == "wide" else 1)
    if state == "love":
        return ring + glass + [px(round(x) - 3, round(y) - 3, [".##.##.", "#######", "#######", ".#####.", "..###..", "...#..."], {"#": "red.2"}), rect(round(x) - 2, round(y) - 2, 1, 1, "red.3")]
    r = 1.6 if state == "wide" else 3.4 if state == "wet" else 2.7
    ops = ring + glass + [ell(x + 1, y + 2, 5, 4, "ivory.1", mode="inside"), ell(x - .5, y, 5, 5, "ivory.2", mode="inside"), ell(px_, py_, r, r + (.4 if r > 2 else 0), "void")]
    if r > 2: ops += [rect(round(px_) - 1, round(py_) - 2, 2, 2, "ivory.2")]
    lid = {"sad": (3, 6), "bored": (6, 6), "angry": (7, 2), "wide": None, "open": (2, 2), "wet": (0, 5)}[state]
    if lid:                           # (its edge at the seam's side, and at the outer side)
        a, b = y - 6 + lid[0], y - 6 + lid[1]
        ops += [group([poly([(x - side * 7, y - 7), (x + side * 7, y - 7), (x + side * 7, b), (x - side * 7, a)], "lack.3", mode="inside"), line(x - side * 7, a, x + side * 7, b, "void", mode="inside")]) if False else
                poly([(x - side * 5, y - 5.6), (x + side * 5, y - 5.6), (x + side * 5.6, b), (x - side * 5.6, a)], "lack.3"), line(x - side * 5, a, x + side * 5, b, "void", size=1)]
        ops += [curve([pol(x, y, 6.6, a_) for a_ in (180, 215, 250, 290, 325, 360)], "brass.1", 1)]
    if state == "wet": ops += [rect(round(x) - 3, round(y) + 4, 7, 1, "tear")]
    return ops


MOUTHS = {"flat": (0, 0, 0), "sad": (-2, -1, 2), "smile": (3, 2, -1), "wave": (1, -2, 1), "pout": (-1, -1, 0), "grit": (0, 0, 0), "slot": (0, 0, 0), "o": (0, 0, 0)}


def mouth(seam, side, y, state):
    a, b, c = MOUTHS[state]
    if state == "slot":               # the slot its buttons come out of
        x = seam if side > 0 else seam - 9
        return [rect(x, y - 4, 9, 9, "brass.0"), rect(x if side > 0 else x + 1, y - 3, 8, 7, "void"), rect(x, y - 4, 9, 1, "brass.3")]
    if state == "o":
        x = seam if side > 0 else seam - 4
        return [rect(x, y - 3, 4, 8, "void"), rect(x if side > 0 else x + 1, y + 2, 3, 2, "red.2")]
    if state == "grit":
        x = seam if side > 0 else seam - 10
        return [rect(x, y - 2, 10, 6, "void"), rect(x if side > 0 else x + 1, y - 1, 9, 4, "ivory.2"), rect(x, y + 1, 10, 1, "ivory.0"), rect(seam + side * 3 - (side < 0), y - 1, 1, 4, "ivory.0"), rect(seam + side * 6 - (side < 0), y - 1, 1, 4, "ivory.0")]
    return [curve([(seam + (0 if side > 0 else -1), y + a), (seam + side * 6, y + b), (seam + side * 11, y + c)], "void", 2)]


def leaf(side, gone, d, eyes, look, lips, down=0, tear=0):
    """One leaf of the door with its half of the face, pushed aside by so much."""
    seam = CX - (side < 0) * 0 + side * gone
    x0 = round(seam) if side > 0 else round(seam) - LEAF
    y0, h = DOOR + d, SILL - DOOR - d
    ops = [rect(x0, y0, LEAF, h, "lack.2"), rect(x0, y0, LEAF, 2, "lack.1"), rect(x0 if side < 0 else x0 + LEAF - 2, y0, 2, h, "lack.3" if side < 0 else "lack.1")]
    # a sun that comes up at the seam: the pattern of such doors
    base = y0 + h - 1
    for k, a in enumerate((8, 34, 60, 84)):
        far = pol(seam, base, 21, -a if side > 0 else 180 + a)
        ops += [line(seam + (0 if side > 0 else -1), base, far[0], far[1], "lack.3", mode="inside"), line(seam + (0 if side > 0 else -1), base + 1, far[0], far[1] + 1, "lack.1", mode="inside")]
    ops += [curve([pol(seam, base, 7, -a if side > 0 else 180 + a) for a in (0, 45, 90)], "brass.2", 2, mode="inside")]
    ops += [rect(x0, base - 1, LEAF, 2, "brass.1"), rect(x0, base - 1, LEAF, 1, "brass.3")]
    ops += [rect(round(seam) if side > 0 else round(seam) - 2, y0, 2, h, "brass.2" if side > 0 else "brass.3")]
    x, y = seam + side * 11.5 - (side < 0) * .5, y0 + 12
    ops += eye(x, y, side, eyes, look, down) + mouth(round(seam), side, y0 + 27 - d // 2, lips)
    if tear: ops += [part([ball(x + side * 3, y + 9 + tear, 2, 2.6, "ivory", .2)], color="tear")]
    return part(ops, color="lack.0")


def bulb(on, dy=0):
    """What it never shows anybody: it has a heart, 40 watts."""
    y = DOOR + 19 + dy
    heart = [".###...###.", "#####.#####", "###########", "###########", ".#########.", "..#######..", "...#####...", "....###....", ".....#....."]
    ops = [line(CX, DOOR, CX, y - 9, "brass.1"), part([rect(CX - 2, y - 9, 5, 4, "brass.2"), rect(CX - 2, y - 9, 2, 4, "brass.3")], color="brass.0")]
    c = {0: "red.1", 1: "red.2", 2: "glow.0"}[on]
    halo = [ell(CX, y, 11 + on, 11 + on, "red.1"), ell(CX, y, 8.5 + on, 8.5 + on, "red.2")] if on else []
    core = px(CX - 5, y - 5, heart, {"#": c})
    ops = halo + ops + [part([core, *([px(CX - 3, y - 4, [".#...#.", "#######", ".#####.", "..###..", "...#..."], {"#": "glow.1" if on == 2 else "red.3"}), rect(CX - 3, y - 4, 2, 2, "glow.2")] if on else [])], color="red.0")]
    return ops


def inside(d, on):
    y0, h = DOOR + d, SILL - DOOR - d
    ops = [rect(CX - LEAF, y0, 2 * LEAF, h, "red.1"), rect(CX - LEAF, y0, 2 * LEAF, 4, "red.0"), rect(CX - LEAF, y0, 3, h, "red.0"), rect(CX + LEAF - 3, y0, 3, h, "red.0")]
    for j in range(5):               # quilted, as befits the house
        for i in range(5):
            x, y = CX - 16 + i * 8 + (j % 2) * 4, y0 + 7 + j * 7
            if x < CX + 18: ops += [rect(x, y, 1, 1, "red.3"), rect(x + 1, y + 1, 1, 1, "red.0")]
    ops += bulb(on, d)
    ops += [rect(CX - 19, SILL - 13, 38, 2, "brass.3"), rect(CX - 19, SILL - 11, 38, 1, "brass.0"), poly([(CX - 19, SILL - 7), (CX + 19, SILL - 7), (CX + 22, SILL), (CX - 22, SILL)], "red.2"), rect(CX - 19, SILL - 7, 38, 1, "red.0")]
    return ops


def case(d, hop=0, tilt=0):
    """Everything round the doorway."""
    t = TOP + d
    ops = []
    for s in (-1, 1):
        x = CX - LEAF - 10 if s < 0 else CX + LEAF
        tone = [3, 2, 2, 1] if s < 0 else [2, 2, 1, 1]
        ops += [rect(x, t + 6, 10, SILL - t - 4, "brass.2"), rect(x, t + 6, 2, SILL - t - 4, "brass.3" if s < 0 else "brass.2"), rect(x + 7, t + 6, 3, SILL - t - 4, "brass.1"), rect(x + 3, t + 24, 3, SILL - t - 30, "brass.1"), rect(x + 3, t + 24, 1, SILL - t - 30, "brass.0")]
        ops += [part([rect(x + 1, t + 9, 8, 12, "iron.1")], color="brass.0")]
    posts = part(ops, color="brass.0")
    lintel = part([rect(CX - 34, t, 68, 7, "brass.2"), rect(CX - 34, t, 68, 2, "brass.4"), rect(CX - 34, t + 5, 68, 2, "brass.1"), *[rect(CX - 30 + k * 9, t + 3, 5, 1, "brass.1") for k in range(7)]], color="brass.0")
    dial = part([ell(CX, t, 16, 15, "brass.2"), ell(CX, t, 14.6, 13.6, "brass.3", mode="inside"), ell(CX + 1, t + 1, 14, 13, "brass.1", mode="inside"), ell(CX, t, 12.5, 11.8, "ivory.2"), ell(CX + 2, t + 2, 12, 11, "ivory.1", mode="inside"), ell(CX - .5, t, 11.6, 11, "ivory.2", mode="inside"),
                 *[line(*pol(CX, t, 9.5, a), *pol(CX, t, 11.5, a), "brass.0") for a in range(-170, 0, 32)], rect(CX - 20, t, 40, 20, "none", mode="erase")], color="brass.0")
    cx, cy = CX + 13 + tilt, t - 16 - hop
    cap = part([poly([(cx - 9, cy - 5), (cx + 7, cy - 8), (cx + 10, cy + 2), (cx - 7, cy + 5)], "red.2"), poly([(cx - 9, cy - 5), (cx - 4, cy - 6), (cx - 2, cy + 4), (cx - 7, cy + 5)], "red.3", mode="inside"), poly([(cx + 4, cy - 8), (cx + 7, cy - 8), (cx + 10, cy + 2), (cx + 7, cy + 3)], "red.1", mode="inside"),
                line(cx - 8, cy + 2, cx + 9, cy - 1, "brass.3", size=2), ell(cx - 1, cy - 7, 7.6, 2, "red.3"), rect(round(cx) - 2, round(cy) - 10, 3, 2, "brass.3")], color="red.0")
    scroll = [part([ball(CX + s * 28, t - 3, 4, 4, "brass", .1), rect(CX + s * 28 - 1, t - 4, 2, 2, "brass.1")], color="brass.0") for s in (-1, 1)]
    sill = part([rect(CX - 34, SILL, 68, 5, "brass.2"), rect(CX - 34, SILL, 68, 1, "brass.4"), rect(CX - 34, SILL + 3, 68, 2, "brass.1"), rect(CX - 20, SILL + 5, 40, 2, "iron.1")], color="brass.0")
    ring = part([rect(CX - 3, t - 19, 6, 4, "iron.2")], color="iron.0")
    return posts, [ring] + scroll + [dial, lintel], [cap], [sill]


def lift(o=0.0, eyes="sad", look=0, lips="sad", d=0, on=1, hop=0, tilt=0, down=0, tear=0, air=()):
    posts, top, cap, sill = case(d, hop, tilt)
    gone = o * (LEAF - 1)
    ops = [posts]
    back = [group(inside(d, on))] if o else []
    leaves = [leaf(-1, gone, d, eyes, look, lips, down, tear), leaf(1, gone, d, eyes, look, lips, down, tear)]
    return dict(back=back, case=ops + sill + top, doors=leaves, cap=cap, air=list(air))


def star(x, y, r): return [line(x - r, y, x + r, y, "glow.1"), line(x, y - r, x, y + r, "glow.1"), rect(x - 1, y - 1, 2, 2, "glow.2")]


POSES = {
    # name: (times, once, poses)
    "sulk": ([700, 500, 140, 600], False, lambda: [lift(), lift(look=-2, lips="pout"), lift(eyes="shut", lips="pout"), lift(look=2, down=1)]),
    "wind": ([110, 900], True, lambda: [lift(eyes="bored", lips="flat"), lift(eyes="angry", lips="grit", d=2)]),
    "slam": ([110, 900], True, lambda: [lift(eyes="squeeze", lips="grit", d=4, hop=3), lift(eyes="angry", lips="grit")]),
    "slot": ([120, 80, 80], False, lambda: [lift(eyes="angry", lips="slot"), lift(eyes="squeeze", lips="slot", d=2, hop=1), lift(eyes="angry", lips="slot")]),
    "travel": ([900], False, lambda: [lift(eyes="shut", lips="flat")]),
    "land": ([90, 130, 400], True, lambda: [lift(eyes="squeeze", lips="wave", d=5, hop=5), lift(eyes="shut", lips="flat", d=1, hop=1), lift(eyes="bored", lips="flat")]),
    "opens": ([90, 90, 90, 900], True, lambda: [lift(eyes="wide", lips="o", d=1), lift(.45, "wide", 0, "o", 0, 1), lift(1.12, "wide", 0, "o", 0, 2, hop=2), lift(1, "wide", 0, "wave", 0, 1)]),
    "open": ([180, 180, 180, 180], False, lambda: [lift(1, "wide", 1, "wave", 0, 2), lift(1, "wide", 1, "wave", 0, 1), lift(1, "wide", -1, "wave", 1, 2), lift(1, "wide", -1, "wave", 0, 1)]),
    "hurt": ([100, 200], True, lambda: [lift(1.12, "squeeze", 0, "wave", 4, 2, hop=5, tilt=2, air=star(CX, 54, 8)), lift(1.05, "squeeze", 0, "wave", 1, 0, hop=1, tilt=1)]),
    "shuts": ([90, 90, 200], True, lambda: [lift(.6, "angry", 0, "grit"), lift(.2, "angry", 0, "grit"), lift(0, "squeeze", 0, "grit", 1)]),
    "asks": ([420, 420], False, lambda: [lift(1, "wet", 1, "smile", 0, 1), lift(1, "wet", 1, "smile", 0, 2, down=-1)]),
    "bliss": ([260, 260, 260, 260], False, lambda: [lift(1, "happy", 0, "smile", 0, 2), lift(1, "happy", 0, "smile", 1, 1), lift(1, "love", 0, "smile", 0, 2), lift(1, "love", 0, "smile", 1, 1)]),
    "cry": ([130, 130, 130, 130], False, lambda: [lift(1, "happy", 0, "wave", k % 2, 1 + k % 2, tear=k * 5) for k in range(4)]),
    "broke": ([140, 140, 140, 140], False, lambda: [lift(1, "dizzy", 0, "wave", 3 + k % 2, k % 2, tilt=1 + k % 2, air=star(CX - 20 + k * 12, 14 - k % 2 * 3, 3)) for k in range(4)]),
    "calm": ([500, 160, 900], True, lambda: [lift(eyes="open", lips="smile"), lift(eyes="shut", lips="smile"), lift(eyes="happy", lips="smile")]),
}


def make(s, show):
    tags = [dict(name=n, times=t, **({"once": True} if once else {})) for n, (t, once, _) in POSES.items()]
    s("sprite_create", quiet=True, name="lift", width=W, height=H, ramps=RAMPS, layers=["line", "back", "case", "doors", "cap", "air"], tags=tags)
    cels, k = [], 0
    for n, (t, _, poses) in POSES.items():
        all_ = poses()
        assert len(all_) == len(t), n
        for p in all_:
            cels += [cel(k, l, p.get(l, [])) for l in ("back", "case", "doors", "cap", "air")] + [cel(k, "line", [outline("void", around="all", skip=["air"])])]
            k += 1
    for i in range(0, len(cels), 60): s("sprite_draw", quiet=True, name="lift", cels=cels[i:i + 60])
    show("lift")


def small(s, show, name, w, h, tags, frames, line_=True):
    s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "all"], tags=tags)
    cels = []
    for k, ops in enumerate(frames): cels += [cel(k, "all", ops)] + ([cel(k, "line", [outline("void", around="all")])] if line_ else [])
    s("sprite_draw", quiet=True, name=name, cels=cels)
    show(name)


def lamp(up, lit=True):
    """The arrow on one of its pillars."""
    rows = ["...#...", "..###..", "..###..", ".#####.", ".#####.", "#######"]
    return [px(1, 2, rows if up else rows[::-1], {"#": "glow.1" if lit else "iron.2"})] + ([rect(4, 4 if up else 3, 1, 2, "glow.2")] if lit else [])


def call_post(up, state):
    """Where one calls it. state: 0 waits, 1 waits and blinks, 2 called, 3 not now."""
    x, g = 17, 45
    ops = [part([rect(x - 7, g - 4, 14, 4, "brass.2"), rect(x - 7, g - 4, 14, 1, "brass.4"), rect(x - 7, g - 1, 14, 1, "brass.1")], color="brass.0"),
           part([rect(x - 2, g - 17, 4, 14, "brass.2"), rect(x - 2, g - 17, 1, 14, "brass.4"), rect(x + 1, g - 17, 1, 14, "brass.1")], color="brass.0"),
           part([rect(x - 11, 5, 22, 25, "lack.2"), rect(x - 11, 5, 22, 1, "lack.4"), rect(x - 11, 5, 1, 25, "lack.3"), rect(x + 9, 5, 2, 25, "lack.1"), rect(x - 11, 28, 22, 2, "lack.1")], color="brass.0")]
    face, edge, sign = {0: ("ivory.2", "ivory.0", "brass.1"), 1: ("glow.2", "glow.1", "red.2"), 2: ("glow.1", "glow.0", "red.1"), 3: ("iron.2", "iron.1", "iron.0")}[state]
    ops += [ell(x - .5, 17, 9, 9, "brass.0"), ell(x - .5, 17, 8.2, 8.2, "brass.3"), ell(x - .5, 17, 6.8, 6.8, edge), ell(x - 1, 16.5, 5.8, 5.8, face)]
    rows = ["...#...", "..###..", ".#####.", "#######"]
    ops += [px(x - 4, 14 if up else 16, rows if up else rows[::-1], {"#": sign})]
    if state == 3: ops += [rect(x - 9, 15, 18, 5, "red.2"), rect(x - 9, 15, 18, 1, "red.3"), rect(x - 6, 17, 12, 1, "ivory.2")]
    return ops


def big_leaf():
    """What comes along the rails: half a door, as tall as a wardrobe. The seam is at its right."""
    ops = [rect(4, 3, 36, 56, "lack.2"), rect(4, 3, 3, 56, "lack.3"), rect(4, 3, 36, 3, "lack.4"), rect(8, 10, 24, 18, "lack.1"), rect(9, 11, 23, 17, "lack.3"), rect(10, 12, 22, 16, "lack.2")]
    for a in (12, 32, 52, 72):
        far = pol(38, 57, 40, 180 + a)
        ops += [line(38, 57, far[0], max(31, far[1]), "lack.3", mode="inside"), line(38, 58, far[0], max(32, far[1] + 1), "lack.1", mode="inside")]
    ops += [curve([pol(39, 57, 12, a) for a in (180, 225, 270)], "brass.2", 2, mode="inside"), rect(4, 56, 36, 3, "brass.2"), rect(4, 56, 36, 1, "brass.4"), rect(36, 3, 6, 56, "brass.2"), rect(36, 3, 2, 56, "brass.4"), rect(40, 3, 2, 56, "brass.1")]
    ops += [rect(8, 59, 5, 3, "iron.2"), rect(30, 59, 5, 3, "iron.2")]
    return [part(ops, color="lack.0")]


def shaft(k):
    """A hole with a brass rim, seen from above: opens in four pictures; the last two shine."""
    w = (10, 22, 34, 34, 34)[k]
    ops = [poly([(40 - w - 3, 4), (40 + w + 3, 4), (40 + w + 3, 32), (40 - w - 3, 32)], "brass.1"), rect(40 - w - 3, 4, 2 * w + 7, 1, "brass.3"), rect(40 - w - 3, 4, 2, 28, "brass.3"), rect(40 - w - 3, 31, 2 * w + 7, 2, "brass.0"), rect(40 - w, 7, 2 * w + 1, 23, "void")]
    if k >= 2: ops += [rect(40 - w, 7, 2 * w + 1, 6, "iron.0"), rect(40 - w, 7, 2 * w + 1, 2, "iron.1")]
    if k == 3: ops += [ell(40, 25, 20, 6, "red.1", mode="inside"), ell(40, 27, 12, 4, "glow.0", mode="inside")]
    if k == 4: ops += [ell(40, 21, 30, 9, "red.1", mode="inside"), ell(40, 22, 24, 7, "glow.0", mode="inside"), ell(40, 23, 15, 5, "glow.1", mode="inside")]
    return ops + [rect(40 - w, 30, 2 * w + 1, 1, "brass.1"), rect(40 - w - 3, 31, 2 * w + 7, 2, "brass.0")]


def weight(state):
    """Its other half: a ton of iron that has slept since the house was built."""
    x = 28
    ops = [part([rect(x - 3, 1, 6, 7, "iron.2"), rect(x - 1, 3, 2, 3, "void")], color="iron.0"),
           part([poly([(x - 15, 7), (x + 15, 7), (x + 22, 14), (x + 22, 48), (x - 22, 48), (x - 22, 14)], "iron.2", curved=False), poly([(x - 15, 7), (x + 15, 7), (x + 20, 12), (x - 20, 12)], "iron.3", curved=False, mode="inside"), rect(x - 22, 14, 3, 34, "iron.3", mode="inside"), rect(x + 17, 12, 6, 36, "iron.1", mode="inside"), rect(x - 22, 43, 44, 5, "iron.1", mode="inside"),
                 rect(x - 11, 35, 22, 7, "iron.1"), px(x - 6, 36, ["##..#####", ".#....#..", ".#....#..", ".#....#..", "###...#.."], {"#": "iron.3"})], color="iron.0")]
    for s in (-1, 1):
        ex, ey = x + s * 9 - .5, 21
        if state == "sleep": ops += [curve([(ex - 4, ey), (ex, ey + 3), (ex + 4, ey)], "void", 2), line(ex - s * 4, ey - 6, ex + s * 4, ey - 5, "iron.1", size=2)]
        elif state == "ow": ops += [line(ex - s * 3, ey, ex + s * 3, ey - 3, "void", size=2), line(ex - s * 3, ey, ex + s * 3, ey + 3, "void", size=2)]
        else: ops += [ell(ex, ey, 5, 5, "iron.0"), ell(ex, ey, 4, 4, "ivory.2"), ell(ex, ey + .5, 1.6, 1.8, "void"), line(ex - s * 5, ey - 5, ex + s * 5, ey - 8, "iron.0", size=2)]
    ops += [curve([(x - 5, 30), (x, 29), (x + 4, 30)], "void", 2)] if state == "sleep" else [ell(x - .5, 30, 4, 3, "void"), rect(x - 2, 31, 4, 1, "red.2")]
    return ops


def bag(kind):
    x, g = 20, 38
    if kind == "trunk":
        return [part([rect(x - 16, g - 23, 32, 23, "red.2"), rect(x - 16, g - 23, 32, 2, "red.3"), rect(x - 16, g - 23, 2, 23, "red.3"), rect(x - 16, g - 4, 32, 4, "red.1"), rect(x + 13, g - 22, 3, 22, "red.1"), rect(x - 16, g - 15, 32, 1, "red.0"), rect(x - 10, g - 23, 4, 23, "brass.2"), rect(x - 10, g - 23, 1, 23, "brass.4"), rect(x + 6, g - 23, 4, 23, "brass.2"), rect(x + 6, g - 23, 1, 23, "brass.4"), rect(x - 2, g - 17, 4, 5, "brass.3")], color="red.0")]
    if kind == "case":
        return [part([rect(x - 5, g - 22, 10, 6, "brass.1"), rect(x - 3, g - 20, 6, 4, "none", mode="erase")], color="brass.0"), part([rect(x - 14, g - 17, 28, 17, "brass.2"), rect(x - 14, g - 17, 28, 2, "brass.3"), rect(x - 14, g - 3, 28, 3, "brass.1"), rect(x - 14, g - 17, 5, 5, "brass.1"), rect(x + 9, g - 17, 5, 5, "brass.1"), rect(x - 6, g - 12, 9, 7, "ivory.2"), rect(x - 4, g - 10, 5, 1, "red.2"), rect(x - 4, g - 8, 3, 1, "lack.2")], color="brass.0")]
    if kind == "hats":
        ops = []
        for w, y, c in ((13, g - 11, "lack"), (10, g - 20, "red"), (7, g - 27, "lack")):
            ops += [part([rect(x - w, y, 2 * w, 11 if w == 13 else 9 if w == 10 else 8, c + ".2"), rect(x - w, y, 3, 11 if w == 13 else 9 if w == 10 else 8, c + ".3"), rect(x + w - 3, y, 3, 11 if w == 13 else 9 if w == 10 else 8, c + ".1"), rect(x - w - 1, y, 2 * w + 2, 3, "ivory.2"), rect(x - w - 1, y + 2, 2 * w + 2, 1, "ivory.0"), rect(x - 1, y, 2, 8, "brass.3")], color=c + ".0")]
        return ops
    # the piano, naturally
    return [part([poly([(x - 17, g - 28), (x + 2, g - 30), (x + 17, g - 17), (x + 17, g - 8), (x - 17, g - 8)], "iron.1", curved=False), poly([(x - 15, g - 26), (x + 1, g - 28), (x + 14, g - 17), (x - 15, g - 17)], "iron.2", curved=False), rect(x - 17, g - 14, 34, 4, "ivory.2"), *[rect(x - 14 + k * 4, g - 14, 2, 2, "void") for k in range(8)], rect(x - 17, g - 10, 34, 2, "iron.0"), rect(x - 15, g - 8, 3, 8, "iron.1"), rect(x + 12, g - 8, 3, 8, "iron.1"), rect(x - 1, g - 8, 3, 6, "iron.1")], color="iron.0")]


def carpet(k):
    h = (8, 22, 38, 46)[k]
    ops = [rect(4, 0, 40, h, "red.2"), rect(4, 0, 2, h, "brass.3"), rect(42, 0, 2, h, "brass.3"), rect(8, 0, 1, h, "red.3"), rect(39, 0, 1, h, "red.1")]
    for y in range(6, h - 4, 10): ops += [px(20, y, ["...#...", "..###..", ".#####.", "..###..", "...#..."], {"#": "red.3"})]
    return ops + ([rect(3, h - 1, 42, 5, "red.1"), rect(3, h - 1, 42, 2, "red.3"), rect(3, h + 3, 42, 1, "red.0")] if k < 3 else [rect(4 + i * 3, h, 1, 3, "brass.3") for i in range(14)])


def guest(kind, step):
    """Who was in there all the time."""
    x, g = 14, 34
    l, r = (3, 0) if step else (0, 3)
    if kind == "lady":
        return [part([rect(x - 5, g - 3 - l // 2, 4, 3, "iron.1"), rect(x + 2, g - 3 - r // 2, 4, 3, "iron.1")], color="void"),
                part([poly([(x - 5, g - 17), (x + 5, g - 17), (x + 9, g - 3), (x - 9, g - 3)], "lack.2"), poly([(x - 5, g - 17), (x - 1, g - 17), (x - 4, g - 3), (x - 9, g - 3)], "lack.3", mode="inside"), rect(x - 8, g - 6, 17, 1, "lack.4", mode="inside")], color="lack.0"),
                part([ball(x, g - 22, 5.5, 5, "ivory", .15), rect(x - 3, g - 22, 2, 2, "void"), rect(x + 2, g - 22, 2, 2, "void"), rect(x - 1, g - 19, 3, 1, "red.2")], color="ivory.0"),
                part([ball(x, g - 27, 6, 3.6, "iron", .2), rect(x - 8, g - 26, 17, 2, "red.2"), rect(x + 3, g - 31, 2, 5, "red.3")], color="iron.0"), part([rect(x + 7, g - 11, 6, 6, "red.2"), rect(x + 7, g - 11, 6, 1, "brass.3")], color="red.0")]
    if kind == "clerk":
        return [part([rect(x - 4, g - 7, 3, 7 - l, "iron.1"), rect(x + 2, g - 7, 3, 7 - r, "iron.1")], color="void"),
                part([rect(x - 6, g - 19, 13, 13, "iron.2"), rect(x - 6, g - 19, 2, 13, "iron.3"), rect(x - 1, g - 19, 3, 8, "ivory.2"), rect(x, g - 18, 1, 6, "red.2")], color="iron.0"),
                part([ball(x, g - 24, 5, 5.4, "ivory", .15), rect(x - 3, g - 25, 2, 2, "void"), rect(x + 2, g - 25, 2, 2, "void"), rect(x - 3, g - 21, 7, 2, "brass.1")], color="ivory.0"),
                part([rect(x - 5, g - 32, 11, 4, "iron.1"), rect(x - 7, g - 29, 15, 2, "iron.1"), rect(x - 5, g - 30, 11, 1, "red.2")], color="void"), part([rect(x - 12, g - 14, 12, 9, "ivory.2"), rect(x - 10, g - 12, 8, 1, "ivory.0"), rect(x - 10, g - 10, 8, 1, "ivory.0"), rect(x - 10, g - 8, 5, 1, "ivory.0")], color="ivory.0")]
    # somebody who pressed the wrong button a long time ago
    y = step
    return [part([rect(x - 4, g - 8, 2, 8 - l, "ivory.2"), rect(x + 2, g - 8, 2, 8 - r, "ivory.2")], color="iron.0"), part([rect(x - 5, g - 17, 11, 9, "iron.0"), rect(x - 5, g - 16, 11, 1, "ivory.2"), rect(x - 5, g - 13, 11, 1, "ivory.2"), rect(x - 4, g - 10, 9, 1, "ivory.2"), rect(x, g - 17, 1, 9, "ivory.1")], color="iron.0"),
            part([ell(x, g - 23 + y, 6, 5.4, "ivory.2"), ell(x + 1, g - 22 + y, 5, 4.6, "ivory.1", mode="inside"), ell(x - 1, g - 24 + y, 5, 4, "ivory.2", mode="inside"), rect(x - 4, g - 24 + y, 3, 3, "void"), rect(x + 1, g - 24 + y, 3, 3, "void"), rect(x - 3, g - 18 + y, 7, 2, "ivory.2"), rect(x - 1, g - 18 + y, 1, 2, "void"), rect(x + 1, g - 18 + y, 1, 2, "void")], color="iron.0"),
            part([rect(x - 9, g - 14, 4, 5, "red.2"), rect(x - 9, g - 14, 4, 1, "brass.3")], color="red.0")]


def gate():
    """The lattice in front of whoever rides."""
    ops = []
    for k in range(-3, 6):
        a = CX - LEAF + k * 11
        ops += [line(a, DOOR, a + 24, SILL - 1, "brass.0", size=2), line(a + 24, DOOR, a, SILL - 1, "brass.0", size=2)]
    for k in range(-3, 6):
        a = CX - LEAF + k * 11
        ops += [line(a, DOOR, a + 24, SILL - 1, "brass.3"), line(a + 24, DOOR, a, SILL - 1, "brass.2")]
    ops += [rect(0, 0, CX - LEAF, H, "none", mode="erase"), rect(CX + LEAF, 0, W, H, "none", mode="erase"), rect(CX - LEAF, DOOR + 1, 2 * LEAF, 2, "brass.2"), rect(CX - LEAF, SILL - 2, 2 * LEAF, 2, "brass.2")]
    return ops


def needle(k):
    a = -168 + k * 19.5
    end, tail = pol(12, 12, 9, a), pol(12, 12, 2, a + 180)
    return [line(tail[0], tail[1], end[0], end[1], "red.1", size=2), line(12, 12, end[0], end[1], "red.2"), ell(12, 12, 2.2, 2.2, "brass.0"), rect(11, 11, 1, 1, "brass.4"), rect(0, 14, 25, 6, "none", mode="erase")]


def cap_alone():
    cx, cy = 13, 11
    return [part([poly([(cx - 9, cy - 4), (cx + 9, cy - 4), (cx + 9, cy + 4), (cx - 9, cy + 4)], "red.2", curved=False), rect(cx - 9, cy - 4, 4, 8, "red.3"), rect(cx + 6, cy - 4, 3, 8, "red.1"), rect(cx - 9, cy + 1, 18, 2, "brass.3"), ell(cx - .5, cy - 4, 8.6, 2.4, "red.3"), rect(cx - 2, cy - 8, 3, 2, "brass.3")], color="red.0")]


def main():
    client, demo, exe, config, out = sys.argv[1:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="TheLift")
        except ToolError: s("project_create", quiet=True, folder="TheLift", id="TheLift", title="The Lift", author="Hyrule Below", description="A boss of Hyrule Below")

        def show(name): s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        def fresh(name):
            if only and name not in only: return False
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            return True

        one = lambda *names: [dict(name=n, times=[100]) for n in names]
        if fresh("lift"): make(s, show)
        if fresh("lift_lamp"): small(s, show, "lift_lamp", 9, 10, one("up", "down"), [lamp(True), lamp(False)], False)
        if fresh("lift_needle"): small(s, show, "lift_needle", 25, 20, one(*[f"n{k}" for k in range(9)]), [needle(k) for k in range(9)], False)
        if fresh("lift_gate"): small(s, show, "lift_gate", W, H, one("gate"), [gate()], False)
        if fresh("lift_post"):
            tags = [t for w in ("up", "down") for t in (dict(name=w, times=[700]), dict(name=w + "_blink", times=[200, 200]), dict(name=w + "_lit", times=[100]), dict(name=w + "_off", times=[100]))]
            small(s, show, "lift_post", 36, 48, tags, [call_post(u, k) for u in (True, False) for k in (0, 1, 0, 2, 3)])
        if fresh("lift_leaf"): small(s, show, "lift_leaf", 46, 66, one("leaf"), [big_leaf()])
        if fresh("lift_shaft"): small(s, show, "lift_shaft", 81, 37, [dict(name="opens", times=[70, 70, 1000], once=True), dict(name="shines", times=[90, 90])], [shaft(k) for k in range(5)], False)
        if fresh("lift_weight"): small(s, show, "lift_weight", 56, 52, one("sleep", "ow", "awake"), [weight(k) for k in ("sleep", "ow", "awake")])
        if fresh("lift_bags"): small(s, show, "lift_bags", 42, 42, one("trunk", "case", "hats", "piano"), [bag(k) for k in ("trunk", "case", "hats", "piano")])
        if fresh("lift_carpet"): small(s, show, "lift_carpet", 48, 50, [dict(name="roll", times=[80, 80, 80, 900], once=True)], [carpet(k) for k in range(4)], False)
        if fresh("lift_guest"): small(s, show, "lift_guest", 30, 38, [dict(name=n, times=[130, 130]) for n in ("lady", "clerk", "bones")], [guest(n, k) for n in ("lady", "clerk", "bones") for k in (0, 1)])
        if fresh("lift_cap"): small(s, show, "lift_cap", 26, 18, one("cap"), [cap_alone()])


if __name__ == "__main__": main()
