"""Exact Change's drawings (Content/Art/vend*.aseprite), made with the GD Editor's drawing server. All of it is our own.
python tools/art/vend.py CLIENT_FOLDER DEMO_FOLDER SERVER_EXE CONFIG PREVIEW_FOLDER [name ...]
CLIENT_FOLDER has gde.py, DEMO_FOLDER has pen.py. The files come out in the config's root, Vend/Art."""
import math, os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

W, H, CX, FLOOR = 160, 92, 80, 89
RAMPS = {
    "mint": ["#0C2438", "#144E60", "#1C8480", "#44BC98", "#A8F0C0"],
    "cream": ["#6A4654", "#BC967C", "#F0DCAC", "#FFFAE4"],
    "steel": ["#2A2C50", "#50607F", "#8298B4", "#C4DCE0"],
    "red": ["#701830", "#D03038", "#FF7850"],
    "gold": ["#70341C", "#D08420", "#FFD048", "#FFF6A0"],
    "glass": ["#100E2C", "#20285C", "#3C5C98"],
    "mould": ["#1C4024", "#489038", "#A8D850"],
    "void": "#120A1C",
}


def lean(ops, k, foot=FLOOR - 5):
    """The same thing leaning over: each row moved by itself, so that every edge stays clean."""
    if not k: return ops
    s = lambda y: round((foot - y) * k)
    out = []
    for o in ops:
        o = dict(o)
        if o["op"] == "group": o["ops"] = lean(o["ops"], k, foot)
        elif o["op"] == "rect":
            for j in range(o["h"]): out.append(dict(o, x=o["x"] + s(o["y"] + j), y=o["y"] + j, h=1))
            continue
        elif "points" in o: o["points"] = [[p[0] + s(p[1]), *p[1:]] for p in o["points"]]
        elif "cx" in o: o["cx"] += s(o["cy"])
        elif "x0" in o: o["x0"] += s(o["y0"]); o["x1"] += s(o["y1"])
        out.append(o)
    return out


def shoe(side, up=0, out=0):
    """Red sneakers: he is on his feet all day."""
    x, y = CX + side * (17 + out), FLOOR - up
    return part([rect(x - 2, y - 9, 5, 5, "steel.2"), rect(x + 1, y - 9, 2, 5, "steel.1"), ell(x + side * 1, y - 3, 8, 4, "red.1"), rect(x - 8 + side, y - 1, 17, 3, "none", mode="erase"), rect(x - 8 + side, y - 1, 17, 2, "cream.3"), rect(x - 8 + side, y, 17, 1, "cream.1"),
                 ell(x + side * 6, y - 3, 3, 2.4, "cream.3", mode="inside"), rect(x - 2, y - 5, 4, 1, "cream.3"), line(x - 5 + side, y - 6, x - 1 + side, y - 6, "red.2")], color="void")


def eye(side, state, look, y=24):
    x = CX + side * 13
    if state == "shut": return [curve([(x - 7, y), (x, y + 3), (x + 7, y)], "cream.3", 2)]
    if state == "squeeze": return [line(x - side * 6, y - 5, x + side * 5, y, "cream.3", size=2), line(x - side * 6, y + 5, x + side * 5, y, "cream.3", size=2)]
    if state == "dead": return [line(x - 5, y - 5, x + 5, y + 5, "cream.3", size=2), line(x + 5, y - 5, x - 5, y + 5, "cream.3", size=2)]
    if state == "dizzy": return [ell(x, y, 8, 7, "cream.3"), curve([pol(x, y, 6 - k * .65, look * 90 + side * k * 62) for k in range(9)], "void", 1)]
    if state == "blank": return [ell(x, y, 8, 7, "cream.3"), ell(x + 1, y + 1, 7, 6, "cream.2", mode="inside"), ell(x - 1, y - 1, 6.5, 5.5, "cream.3", mode="inside"), rect(x, y, 1, 1, "void")]
    big = state in ("wide", "beg")
    ops = [ell(x, y, 8, 7, "cream.3"), ell(x + 1, y + 2, 7, 5, "cream.2", mode="inside"), ell(x - 1, y, 6.5, 6, "cream.3", mode="inside")]
    lx, ly = look if isinstance(look, tuple) else (look, 0)
    r = 4.6 if state == "beg" else 2 if state == "wide" else 3
    ops += [ell(x + lx, y + ly + (0 if big else 1), r, r + (.6 if not big else 0), "void", mode="inside"), rect(round(x + lx) - 1 - (state == "beg"), round(y + ly) - 1 - (state == "beg"), 2, 2, "cream.3", mode="inside")]
    if state == "beg": ops += [rect(round(x + lx) + 1, round(y + ly) + 2, 1, 1, "cream.3"), curve([(x - 7, y - 9), (x, y - 9.5)] if side < 0 else [(x, y - 9.5), (x + 7, y - 9)], "gold.2", 1)]
    if state in ("bored", "smug", "angry"):
        a, b = {"bored": (0, 0), "smug": (1, -2), "angry": (-4, 1)}[state]     # the lid's height outside, inside
        o, i = x + side * 9, x - side * 9
        ops += [poly([(o, y - 9), (i, y - 9), (i, y - 1 + b), (o, y - 1 + a)], "glass.2", mode="inside", curved=False), line(o, y - 1 + a, i, y - 1 + b, "void", mode="inside")]
    return ops


def head(eyes, look, bulbs=0, d=0):
    """The lit sign over the glass is his face."""
    t = 11 + d
    ops = [part([rect(CX - 33, t, 67, 26, "gold.1"), rect(CX - 32, t, 65, 1, "gold.3"), rect(CX - 33, t + 1, 1, 24, "gold.2"), rect(CX - 33, t + 24, 67, 2, "gold.0"), *[rect(x, y, 2, 2, "none", mode="erase") for x in (CX - 33, CX + 32) for y in (t, t + 24)],
                 rect(CX - 29, t + 4, 59, 18, "glass.0"), rect(CX - 29, t + 4, 59, 1, "void"), rect(CX - 29, t + 21, 59, 1, "glass.1")], color="void")]
    n = 0
    for x in range(CX - 29, CX + 31, 8):
        for y in (t + 1, t + 22):
            ops += [rect(x, y, 2, 2, "gold.3" if (n + bulbs) % 2 else "red.1")]; n += 1
    return ops + [group(eye(-1, eyes, look, t + 13) + eye(1, eyes, look, t + 13))]


def case(bulge=0):
    ops = [rect(CX - 29, 36, 59, 48, "mint.2"), rect(CX - 29, 36, 3, 48, "mint.4"), rect(CX - 26, 36, 2, 48, "mint.3"), rect(CX + 26, 36, 4, 48, "mint.1"), rect(CX - 29, 81, 59, 3, "mint.1"),
           rect(CX - 29, 66, 59, 1, "mint.3"), rect(CX - 26, 83, 53, 1, "mint.0")]
    if bulge: ops += [ell(CX - 29, 62, 4, 14, "mint.4"), ell(CX + 30, 62, 4, 14, "mint.1")]
    # coins go in here, and stay
    x = CX + 18
    ops += [rect(x - 2, 39, 10, 25, "steel.1"), rect(x - 2, 39, 10, 1, "steel.3"), rect(x - 2, 39, 1, 25, "steel.2"), rect(x, 41, 6, 4, "void"), rect(x + 1, 42, 4, 1, "red.2"), *[rect(x + i * 2, 47 + j * 2, 1, 1, "cream.3") for i in range(3) for j in range(4)],
            rect(x, 56, 6, 6, "gold.1"), rect(x, 56, 6, 1, "gold.3"), rect(x + 2, 57, 2, 4, "void")]
    return ops


def glass(gone=False):
    """Two rows of springs with room for three things; what is for sale is laid over it by the game."""
    x0 = CX - 23
    ops = [rect(x0, 39, 37, 26, "void"), rect(x0 + 1, 40, 35, 24, "glass.1"), rect(x0 + 1, 40, 35, 2, "glass.2")]
    for y in (55, 63): ops += [rect(x0 + 1, y, 35, 1, "steel.1")]
    for k in range(3):
        x = x0 + 3 + k * 12
        ops += [ell(x + 4, y, 3.5, 2.5, "steel.2", fill=False) for y in (52.5,)] + [rect(x, 60, 8, 1, "steel.2"), rect(x + 1 + k, 59, 1, 3, "red.1")]
    return ops


def shine(): return [line(CX - 20, 48, CX - 14, 42, "glass.2", mode="inside"), line(CX - 20, 51, CX - 11, 42, "glass.2", mode="inside")]


def door(k=0):
    """The glass front stands open: springs, wires, and somewhere in there his heart, a small light bulb."""
    x0 = CX - 24
    ins = [rect(x0, 38, 40, 28, "void"), rect(x0 + 2, 40, 36, 24, "glass.0"), curve([(x0 + 5, 41), (x0 + 9, 48), (x0 + 5, 55), (x0 + 11, 62)], "red.1", 1), curve([(x0 + 34, 41), (x0 + 29, 50), (x0 + 34, 62)], "gold.1", 1),
           ell(x0 + 19, 51, 9 + k, 8 + k, "glass.1"), ell(x0 + 19, 51, 6 + k, 5.5 + k, "red.1"), ell(x0 + 18, 50, 3.5, 3.5, "red.2"), rect(x0 + 16, 48, 2, 2, "gold.3"), rect(x0 + 17, 57 + k, 5, 4, "steel.2"), rect(x0 + 17, 58 + k, 5, 1, "steel.1")]
    leaf = part([poly([(x0 - 1, 37), (x0 - 15, 41), (x0 - 15, 70), (x0 - 1, 66)], "steel.2", curved=False), poly([(x0 - 3, 40), (x0 - 13, 43), (x0 - 13, 66), (x0 - 3, 63)], "glass.2", curved=False), line(x0 - 12, 53, x0 - 5, 44, "steel.3"), line(x0 - 12, 57, x0 - 5, 48, "steel.3"), line(x0 - 15, 41, x0 - 15, 70, "steel.3")], color="void")
    return ins, [leaf]


def mouth(state, k=0):
    """The flap everything falls into. It bites."""
    x, y = CX - 20, 69
    box = [rect(x - 1, y - 1, 43, 13, "void")]
    teeth = lambda yy, h, up=1: [poly([(x + 2 + i * 7, yy), (x + 8 + i * 7, yy), (x + 5 + i * 7, yy + h * up)], "cream.3", curved=False) for i in range(5)]
    if state == "flat": return box + [rect(x, y, 41, 10, "steel.2"), rect(x, y, 41, 1, "steel.3"), rect(x, y + 8, 41, 2, "steel.1"), rect(x + 13, y + 3, 15, 3, "steel.1"), rect(x + 13, y + 5, 15, 1, "steel.3")]
    if state == "grin": return box + [rect(x, y, 41, 4, "steel.2"), rect(x, y, 41, 1, "steel.3"), rect(x, y + 4, 41, 7, "red.0")] + teeth(y + 4, 5) + [rect(x + 6, y + 9, 29, 2, "red.1")]
    if state == "open": return box + [rect(x, y, 41, 2, "steel.3"), rect(x, y + 2, 41, 9, "red.0"), rect(x + 3, y + 3, 35, 6, "void")] + teeth(y + 2, 3) + [ell(x + 20, y + 10, 13, 3, "red.1", mode="inside")]
    if state == "wave": return box + [rect(x, y, 41, 10, "steel.2"), rect(x, y, 41, 1, "steel.3"), curve([(x + 3 + i * 5, y + 5 + (2 if (i + k) % 2 else -1)) for i in range(8)], "void", 2)]
    if state == "tongue": return box + [rect(x, y, 41, 2, "steel.3"), rect(x, y + 2, 41, 8, "red.0")] + teeth(y + 2, 3) + [part([poly([(x + 14, y + 6), (x + 28, y + 6), (x + 28, y + 15), (x + 21, y + 18), (x + 14, y + 15)], "red.1"), line(x + 21, y + 8, x + 21, y + 14, "red.0"), rect(x + 16, y + 7, 3, 5, "red.2", mode="inside")], color="void")]
    if state == "foam": return mouth("open") + [part([ball(x + 5 + i * 8, y + 7 + (i + k) % 2 * 2, 5.5, 4.5, "cream", .15) for i in range(5)], color="cream.1")]
    if state == "full": return box + [rect(x, y, 41, 10, "steel.2"), rect(x, y, 41, 1, "steel.3"), ell(x + 20, y + 5, 9, 4, "steel.3", mode="inside"), rect(x + 14, y + 8, 13, 2, "void")]


def arm(side, *path, claw="open", k=0):
    """One of his own springs, with a grabber at its end. Places from his middle."""
    pts = [(CX + side * 29, 54)] + [(CX + side * a, b) for a, b in path]
    c = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, round(math.hypot(x1 - x0, y1 - y0) / 3))
        c += [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n)]
    x, y = pts[-1]
    d = math.degrees(math.atan2(y - pts[-2][1], x - pts[-2][0]))
    ops = [limb([(*p, 3) for p in c] + [(x, y, 3)], "steel", -.3)]
    for i, p in enumerate(c):
        u = math.radians(d if i >= len(c) - 3 else math.degrees(math.atan2(c[min(i + 1, len(c) - 1)][1] - p[1], c[min(i + 1, len(c) - 1)][0] - p[0])) if i + 1 < len(c) else d)
        nx, ny = -math.sin(u) * 2.6, math.cos(u) * 2.6
        if i % 2 == 0: ops += [line(p[0] - nx, p[1] - ny, p[0] + nx, p[1] + ny, "steel.3")]
    wide = {"open": 38, "shut": 16, "flat": 62}[claw]
    grip = []
    for s in (-1, 1):
        a, b = pol(x, y, 7, d + s * wide), pol(x, y, 12, d + s * wide * .45)
        grip += [limb([(x, y, 2.4), (*a, 2.4), (*b, 1.8)], "red", .12)]
    return [part(ops, color="void"), part(grip + [ball(x, y, 4, 4, "gold", 0)], color="void")]


REST = dict(left=((38, 62), (40, 70)), right=((38, 62), (40, 70)))


def him(eyes="bored", look=0, lips="flat", k=0, left=REST["left"], right=REST["right"], cl="open", cr="open", feet=((0, 0), (0, 0)), d=0, open_=False, bulge=0, tilt=0.0, lamp=False, air=(), up=0):
    """d: his face sinks so far; tilt: he leans, by so many pixels each row."""
    body = [part(case(bulge), color="void")]
    leaf = []
    if open_ is not False:
        inside, leaf = door(open_)
        body += inside
    else: body += glass()
    top = part([ell(CX, 10 + d, 5, 5, "red.2" if lamp else "red.1"), rect(CX - 6, 10 + d, 13, 6, "none", mode="erase"), rect(CX - 3, 7 + d, 2, 2, "gold.3" if lamp else "red.2"), rect(CX - 6, 9 + d, 13, 2, "steel.2")], color="void")
    p = dict(feet=[shoe(-1, *feet[0]), shoe(1, *feet[1])], back=[], body=body, face=mouth(lips, k) + [top] + head(eyes, look, k, d), arms=leaf + arm(-1, *left, claw=cl) + arm(1, *right, claw=cr), air=list(air))
    if up: p = {n: [group(v, dy=-up)] if v else [] for n, v in p.items()}
    if tilt:
        for n in ("body", "face", "arms"): p[n] = lean(p[n], tilt)
    return p


def lying(eyes="dizzy", look=0, lips="tongue", k=0, open_=0, air=(), up=0):
    """On his side, with his feet in the air."""
    p = him(eyes, look, lips, k, open_=open_, left=((36, 46), (41, 40 + k % 2 * 4)), right=((29, 55), (30, 57)), feet=((0, 0), (0, 0)))
    kick = [shoe(-1, k % 2 * 3), shoe(1, 3 - k % 2 * 3)]
    out = {}
    for n in ("feet", "body", "face", "arms"):
        # (a quarter turn: his head to the right, his right side on the floor)
        v = kick if n == "feet" else p[n]
        if n == "arms": v = v[:-2]     # (he lies on the other one)
        out[n] = [group(v, rot=90, pivot=[CX, 60], dx=-7, dy=-3 - up)]
    out.update(back=[], air=list(air))
    return out


def drops(k, n=4): return [part([limb([(CX + s * (41 + i * 5), 16 + i * 6 + k * 3, 1), (CX + s * (42 + i * 5), 19 + i * 6 + k * 3, 1.6)], "steel", .3)], color="glass.2") for s in (-1, 1) for i in range(n // 2)]
def stars(k, x=CX, y=8, r=30): return [o for i in range(3) for o in [part([poly([pol(x + r * math.cos((i / 3 + k / 9 + .06) * 2 * math.pi), y + 2 * math.sin((i / 3 + k / 9 + .06) * 2 * math.pi), 4.4 if j % 2 == 0 else 1.9, j * 36 - 90) for j in range(10)], "gold.2", curved=False)], color="gold.0")]]
def puff(x, y, r): return [part([ball(x, y, r, r * .7, "cream", .1)], color="cream.1")]


UP = ((42, 40), (46, 28))
MIDDLE = {
    # name: (times, once, poses)
    "idle": ([460, 260, 460, 120], False, lambda: [him(), him(k=1, left=((38, 63), (40, 72)), right=((38, 63), (40, 72)), d=1), him(look=3), him("shut", d=1, k=1)]),
    "choose": ([260, 260], False, lambda: [him("smug", (0, 3), "grin", k=j, left=((44, 58), (40, 74 + j * 2)), right=((44, 58), (40, 74 + j * 2)), cl="shut", cr="shut") for j in (0, 1)]),
    "wag": ([110, 110, 110, 110], False, lambda: [him("angry", 0, "flat", k=j % 2, right=((42, 44), (42 + a, 30)), cr="shut") for j, a in enumerate((0, 4, 0, -4))]),
    "load": ([120, 1000], True, lambda: [him("bored", (0, 3), "full", d=1), him("angry", 0, "full", d=2, k=1, bulge=1, left=((42, 58), (46, 66)), right=((42, 58), (46, 66)))]),
    "spit": ([90, 130, 200], True, lambda: [him("squeeze", 0, "open", d=-2, left=((44, 50), (50, 46)), right=((44, 50), (50, 46))), him("angry", (0, 2), "open", d=1, k=1), him("smug", 0, "grin")]),
    "aim": ([120, 1000], True, lambda: [him("smug", (3, -2), "grin", right=((42, 44), (44, 32)), cr="shut"), him("angry", (0, 2), "grin", k=1, right=UP, cr="shut", left=((42, 56), (48, 50)))]),
    "toss": ([80, 260], True, lambda: [him("angry", (0, 3), "open", d=1, right=((46, 48), (56, 56)), cr="flat"), him("smug", 0, "grin", right=((42, 60), (46, 70)))]),
    "shake": ([60, 60], False, lambda: [him("squeeze", 0, "wave", k=j, bulge=1, tilt=(-.06, .06)[j], left=((42, 50), (46, 58)), right=((42, 50), (46, 58)), lamp=j == 0) for j in (0, 1)]),
    "spray": ([70, 70], False, lambda: [him("wide", 0, "foam", k=j, d=-1 + j, bulge=0, left=((44, 48), (52, 42 + j * 3)), right=((44, 48), (52, 45 - j * 3)), cl="flat", cr="flat") for j in (0, 1)]),
    "vend": ([120, 120], False, lambda: [him("wide", (0, 4), "flat", k=j, left=((40, 60), (34, 70)), right=((40, 60), (34, 70)), lamp=j == 0) for j in (0, 1)]),
    "stuckl": ([150, 150], False, lambda: [him("wide", (-4, 3), "wave", k=j, d=j, left=((44, 48), (47, 36 + j * 2)), right=((40, 60), (32, 66)), cl="flat", lamp=j == 0, air=drops(j)) for j in (0, 1)]),
    "stuckr": ([150, 150], False, lambda: [him("wide", (4, 3), "wave", k=j, d=j, right=((44, 48), (47, 36 + j * 2)), left=((40, 60), (32, 66)), cr="flat", lamp=j == 0, air=drops(j)) for j in (0, 1)]),
    "open": ([130, 130, 130, 130], False, lambda: [him("dizzy", j, "tongue", k=j, d=1 + j % 2, open_=j % 2, left=((48, 62), (50, 72 + j % 2 * 2)), right=((38, 64), (40, 74 - j % 2 * 2)), feet=((0, 3), (0, 3)), air=stars(j, y=7)) for j in range(4)]),
    "hurt": ([110, 150], True, lambda: [him("squeeze", 0, "open", d=-3, open_=1, left=((48, 44), (52, 34)), right=((44, 44), (50, 34)), cl="flat", cr="flat", feet=((0, 4), (0, 4)), tilt=.07), him("squeeze", 0, "wave", d=2, open_=0, left=((48, 52), (52, 50)), right=((44, 50), (50, 48)), feet=((0, 3), (0, 3)), tilt=-.05)]),
    "slam": ([90, 160], True, lambda: [him("angry", 0, "grin", d=3, k=1, left=((40, 48), (34, 44)), right=((40, 60), (40, 70))), him("angry", 0, "flat", d=-1)]),
    # he walks as such a machine is moved: one corner, then the other
    "lean": ([100] * 9, False, lambda: [him("angry" if abs(j) < 3 else "wide", (j, 1), "grin" if abs(j) < 3 else "wave", k=j % 2, tilt=j * .062, left=((42, 56 - j * 2), (47 + max(0, j), 52 - j * 5)), right=((42, 56 + j * 2), (47 + max(0, -j), 52 + j * 5)), cl="flat" if j > 1 else "open", cr="flat" if j < -1 else "open",
                                                      feet=((max(0, j), 0), (max(0, -j), 0)), up=min(2, abs(j)), lamp=abs(j) > 2, air=drops(0) if abs(j) > 2 else ()) for j in range(-4, 5)]),
    "tip": ([90, 70], True, lambda: [him("wide", (4, 2), "open", tilt=.36, left=((44, 44), (54, 34)), right=((42, 60), (44, 68)), cl="flat", cr="flat", feet=((5, 1), (1, 0)), up=2, lamp=True), him("squeeze", 0, "open", tilt=.6, left=((40, 44), (50, 30)), right=((36, 66), (38, 74)), cl="flat", cr="flat", feet=((6, 2), (2, 0)), up=2)]),
    "lie": ([140, 140, 140, 140], False, lambda: [lying("dizzy", j, "tongue", j, j % 2, stars(j, CX + 22, 22, 16)) for j in range(4)]),
    "liehurt": ([110, 150], True, lambda: [lying("squeeze", 0, "open", 0, 1, up=5), lying("squeeze", 0, "wave", 1, 0)]),
    "beg": ([200, 200], False, lambda: [him("beg", (0, 1), "wave", k=j, d=1 + j, left=((36, 64), (7, 60 + j)), right=((36, 64), (7, 60 + j)), cl="shut", cr="shut", air=drops(j, 2)) for j in (0, 1)]),
    "run": ([90, 90, 90, 90], False, lambda: [him("wide", (0, 2), "open", k=j % 2, tilt=(-.09, 0, .09, 0)[j], left=((44, 44), (48 + j % 2 * 3, 28)), right=((44, 44), (51 - j % 2 * 3, 28)), cl="flat", cr="flat", feet=((0, 0), (5, 0)) if j == 0 else ((5, 0), (0, 0)) if j == 2 else ((0, 0), (0, 0)), up=j % 2, air=drops(j % 2)) for j in range(4)]),
    "faint": ([120, 200, 200], False, lambda: [him("blank", 0, "tongue", k=j, d=2 + (j == 1), open_=j % 2, tilt=(.05, 0, -.05)[j], left=((36, 66), (38, 78)), right=((36, 66), (38, 78)), feet=((0, 3), (0, 3))) for j in range(3)]),
    "sway": ([200, 160, 160, 160, 160], True, lambda: [him("dead", 0, "wave", d=2, open_=0, tilt=a, left=((38, 64), (40, 76)), right=((38, 64), (40, 76)), feet=((max(0, a) * 16, 0), (max(0, -a) * 16, 0)), k=j) for j, a in enumerate((-.06, .1, -.16, .2, .3))]),
    "dead": ([1000], False, lambda: [lying("dead", 0, "wave", 0, 0)]),
    "last": ([1000], False, lambda: [lying("shut", 0, "tongue", 1, 0)]),
}


def make(s, show, only=None):
    tags = [dict(name=n, times=t, **({"once": True} if once else {})) for n, (t, once, _) in MIDDLE.items()]
    s("sprite_create", quiet=True, name="vend", width=W, height=H, ramps=RAMPS, layers=["line", "back", "body", "feet", "face", "arms", "air"], tags=tags)
    cels, k = [], 0
    for n, (t, _, poses) in MIDDLE.items():
        all_ = poses()
        assert len(all_) == len(t), n
        for p in all_:
            cels += [cel(k, l, p.get(l, [])) for l in ("feet", "body", "face", "arms", "air")] + [cel(k, "line", [outline("void", around="all", skip=["air"])])]
            k += 1
    for i in range(0, len(cels), 60): s("sprite_draw", quiet=True, name="vend", cels=cels[i:i + 60])
    show("vend")


def small(s, show, name, w, h, tags, frames, line_=True):
    s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "all"], tags=tags)
    cels = []
    for k, ops in enumerate(frames): cels += [cel(k, "all", ops)] + ([cel(k, "line", [outline("void", around="all")])] if line_ else [])
    s("sprite_draw", quiet=True, name=name, cels=cels)
    show(name)


def can(x, y, s=1.0):
    w, h = round(4 * s), round(12 * s)
    return [rect(x - w, y - h, 2 * w + 1, h, "red.1"), rect(x - w + 1, y - h, 2, h, "red.2"), rect(x + w - 1, y - h, 2, h, "red.0"), rect(x - w, y - h, 2 * w + 1, 1, "steel.3"), rect(x - w, y - 1, 2 * w + 1, 1, "steel.1"), rect(x - w + 1, y - h // 2 - 1, 2 * w - 1, 3, "cream.3")]


def chips(x, y, s=1.0):
    w, h = round(5 * s), round(13 * s)
    return [poly([(x - w, y - h), (x + w, y - h), (x + w - 1, y - h // 2), (x + w, y), (x - w, y), (x - w + 1, y - h // 2)], "gold.2", curved=False), rect(x - w, y - h, 2 * w + 1, 2, "gold.1"), rect(x - w, y - 1, 2 * w + 1, 2, "gold.1"),
            rect(x - w + 2, y - h + 3, 1, h - 5, "gold.3"), ell(x, y - h / 2, w * .55, w * .55, "red.1"), rect(x - 1, round(y - h / 2) - 1, 2, 2, "gold.3")]


def bar(x, y, s=1.0):
    w, h = round(3 * s), round(13 * s)
    return [rect(x - w, y - h, 2 * w + 1, h, "mould.1"), rect(x - w, y - h, 1, h, "mould.2"), rect(x + w, y - h, 1, h, "mould.0"), rect(x - w, y - h, 2 * w + 1, 2, "steel.3"), rect(x - w, y - 2, 2 * w + 1, 2, "steel.2"), rect(x - 1, y - h + 4, 2, h - 8, "cream.3")]


THINGS = dict(can=can, chips=chips, bar=bar)
def boxed(ops): return part(ops, color="void")
def turned(ops, way, c): return group(ops, rot=way, pivot=[c, c])


FONT = {"A": "010 101 111 101 101", "B": "110 101 110 101 110", "C": "011 100 100 100 011", "E": "111 100 110 100 111", "5": "111 100 110 001 110"}
def letter(c, x, y, color, n=2): return [rect(x + i * n, y + j * n, n, n, color) for j, row in enumerate(FONT[c].split()) for i, b in enumerate(row) if b == "1"]


def pad(what, state):
    """A big button in the floor, seen from above and a little from the front."""
    deep = 0 if state == "lit" else 3
    face, edge, high = {"lit": ("cream.3", "gold.1", "gold.3"), "down": ("gold.2", "gold.0", "gold.3"), "dark": ("steel.1", "steel.0", "steel.2")}[state]
    ops = [part([rect(2, 5, 48, 30, "steel.1"), rect(2, 5, 48, 1, "steel.3"), rect(2, 5, 1, 30, "steel.2"), rect(2, 33, 48, 2, "steel.0")], color="void"),
           rect(5, 8, 42, 24, "void")]
    y = 4 + deep
    ops += [rect(6, y + 3, 40, 23, edge), rect(6, y + 3, 40, 21, face), rect(6, y + 3, 40, 1, high)]
    ink = "void" if state != "dark" else "steel.0"
    if what == "e5": return ops + letter("E", 16, y + 9, "red.1" if state != "dark" else ink) + letter("5", 26, y + 9, "red.1" if state != "dark" else ink)
    ops += letter({"can": "A", "chips": "B", "bar": "C"}[what], 12, y + 9, ink)
    if state != "dark": return ops + [boxed(THINGS[what](33, y + 21))]
    return ops + [line(27, y + 8, 39, y + 19, "steel.0", size=2), line(39, y + 8, 27, y + 19, "steel.0", size=2)]     # sold out


def rolling(k):
    """A can on its side comes over the floor: its label goes round."""
    y = 4 + k * 3
    return [boxed([rect(2, 3, 15, 11, "red.1"), rect(2, 3, 15, 2, "red.2"), rect(2, 12, 15, 2, "red.0"), *([rect(4, min(13, y), 11, min(3, 14 - y), "cream.3")] if y < 14 else []), rect(1, 4, 2, 9, "steel.3"), rect(16, 4, 2, 9, "steel.1")])]


def sandwich(hop=0, squash=0, eyes="dot", look=0, k=0, love=False):
    """E5. It has been in there since the opening."""
    cx, f = 22, 45
    b = f - 8 - hop
    legs = [part([limb([(cx + s * 7, b + 2, 1.6), (cx + s * (8 + (k % 2 if s > 0 else 0)), f - 2 - (hop // 2), 1.6)], "mould", -.1), ell(cx + s * 9, f - 1 - hop // 2, 3, 1.6, "mould.0")], color="void") for s in (-1, 1)]
    low = part([poly([(cx - 15, b - 4), (cx + 15, b - 4), (cx + 14, b + 3), (cx - 14, b + 3)], "cream.1"), rect(cx - 13, b - 3, 26, 2, "cream.2")], color="void")
    fill = [part([curve([(cx - 16 + i * 4, b - 5 + (i + k) % 2 * 2) for i in range(9)], "mould.2", 3), curve([(cx - 15 + i * 4, b - 7 + (i + k + 1) % 2) for i in range(8)], "red.1", 2)], color="void")]
    if eyes != "shut": fill += [part([poly([(cx - 3, b - 5), (cx + 6, b - 5), (cx + 5, b + 2 + k % 2), (cx + 2, b + 4 + k % 2), (cx - 2, b + 2 + k % 2)], "red.2")], color="red.0")]
    t = b - 12 + squash
    top = part([poly([(cx - 15, t + 4), (cx - 14, t - 5), (cx - 5, t - 9), (cx + 6, t - 9), (cx + 14, t - 5), (cx + 15, t + 4)], "cream.1", curved=True), poly([(cx - 13, t + 2), (cx - 12, t - 4), (cx - 4, t - 8), (cx + 5, t - 8), (cx + 9, t - 5), (cx + 8, t + 2)], "cream.2", mode="inside"),
                ell(cx + 9, t - 2, 5, 4, "mould.1", mode="inside"), ell(cx + 8, t - 3, 3, 2, "mould.2", mode="inside"), ell(cx - 11, t + 2, 4, 3, "mould.1", mode="inside"), rect(cx + 1, t - 8, 3, 2, "mould.1", mode="inside")], color="void")
    e = []
    for s in (-1, 1):
        x, y = cx + s * 6, t - 9
        stalk = [limb([(cx + s * 5, t - 5, 1.6), (x, y, 1.6)], "mould", 0)]
        if love: e += [part(stalk + [poly([(x, y + 4), (x - 5, y - 1), (x - 4, y - 4), (x - 1, y - 4), (x, y - 2), (x + 1, y - 4), (x + 4, y - 4), (x + 5, y - 1)], "red.1", curved=False), rect(x - 3, y - 3, 2, 2, "red.2")], color="void")]
        elif eyes == "shut": e += [part(stalk + [ell(x, y - 1, 4, 4, "mould.1"), line(x - 3, y, x + 3, y, "void")], color="void")]
        else: e += [part(stalk + [ell(x, y - 1, 4.4, 4.4, "cream.3"), rect(x - 1 + look, y - 1 + (s > 0), 2, 3, "void")], color="void")]
    fumes = [curve([(cx + s * 17, t - 2 - k % 2 * 2), (cx + s * 19, t - 6 - k % 2 * 2), (cx + s * 17, t - 10 - k % 2 * 2)], "mould.2", 1) for s in (-1, 1)] if not love else []
    return legs + [low] + fill + [top] + e + fumes


def coin(k):
    w = (5, 3.4, 1, 3.4)[k]
    return [boxed([ell(8, 8, w, 5.4, "gold.2"), *([ell(8, 8, w - 1.6, 3.6, "gold.1"), rect(7, 5, 2, 6, "gold.3")] if w > 2 else [rect(8, 4, 1, 8, "gold.3")])])]


def mark(g):
    ops = []
    for k in range(8):
        a0, a1 = k * 45 + g * 6, k * 45 + 24 + g * 6
        p = [(23 + (19 - g) * math.cos(math.radians(a)), 14 + (10.5 - g * .6) * math.sin(math.radians(a))) for a in range(a0, a1 + 1, 6)]
        ops += [curve([(x, y + 1) for x, y in p], "void", 2), curve(p, "red.2", 2)]
    return ops


def main():
    client, demo, exe, config, out = sys.argv[1:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="Vend")
        except ToolError: s("project_create", quiet=True, folder="Vend", id="Vend", title="Exact Change", author="Hyrule Below", description="A boss of Hyrule Below")

        def show(name):
            s("sprite_info", name=name)
            s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        def fresh(name):
            if only and name not in only: return False
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            return True

        one = lambda *names: [dict(name=n, times=[100]) for n in names]
        if fresh("vend"): make(s, show)
        if fresh("vend_pad"): small(s, show, "vend_pad", 52, 38, one(*[f"{w}_{t}" for w in ("can", "chips", "bar", "e5") for t in ("lit", "down", "dark")]), [pad(w, t) for w in ("can", "chips", "bar", "e5") for t in ("lit", "down", "dark")])
        if fresh("vend_small"): small(s, show, "vend_small", 15, 17, one("can", "chips", "bar"), [[boxed(THINGS[w](7, 14, .8))] for w in ("can", "chips", "bar")])
        if fresh("vend_big"): small(s, show, "vend_big", 25, 25, [dict(name=f"{w}{'_turns' if t else ''}", times=[70] * 4 if t else [100]) for w in ("chips", "bar") for t in (0, 1)],
                                    [ops for w in ("chips", "bar") for ops in [[boxed(THINGS[w](12, 20, 1.3))]] + [[boxed([turned(THINGS[w](12, 20, 1.3), 90 * k, 12)])] for k in range(4)]])
        if fresh("vend_can"): small(s, show, "vend_can", 19, 18, [dict(name="roll", times=[60] * 4)], [rolling(k) for k in range(4)])
        if fresh("vend_e5"): small(s, show, "vend_e5", 44, 48, [dict(name="wait", times=[300, 200]), dict(name="hop", times=[110, 90, 130, 90]), dict(name="love", times=[240, 240]), dict(name="nap", times=[500, 500])],
                                   [sandwich(), sandwich(squash=1, k=1), sandwich(squash=3), sandwich(hop=4, k=1), sandwich(hop=6, squash=-2, k=1), sandwich(squash=2), sandwich(love=True), sandwich(love=True, squash=1, k=1, hop=1), sandwich(eyes="shut", squash=3), sandwich(eyes="shut", squash=4)])
        if fresh("vend_coin"): small(s, show, "vend_coin", 17, 17, [dict(name="spin", times=[80] * 4), dict(name="flat", times=[100])], [coin(k) for k in range(4)] + [coin(0)])
        if fresh("vend_mark"): small(s, show, "vend_mark", 46, 30, [dict(name="mark", times=[110] * 4)], [mark(g) for g in (0, 1, 2, 1)], False)


if __name__ == "__main__": main()
