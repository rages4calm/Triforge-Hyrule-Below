"""Draws the Saturday Knight (floor 70) with the GD Editor's MCP server:
    python disco.py SERVER.exe CONFIG.json CLIENT_FOLDER [OUT_FOLDER] [--look FOLDER]
CLIENT_FOLDER: where gde.py is. OUT_FOLDER: the finished drawings are copied there. --look: preview pictures go there."""
import math, os, random, shutil, sys


# ---- shorthand for sprite_draw's operations

def ball(cx, cy, rx, ry, ramp, bias=0, **k): return dict(op="ball", cx=cx, cy=cy, rx=rx, ry=ry, ramp=ramp, bias=bias, **k)
def ell(cx, cy, rx, ry, color, **k): return dict(op="ellipse", cx=cx, cy=cy, rx=rx, ry=ry, color=color, **k)
def limb(points, ramp, bias=0, **k): return dict(op="limb", points=[list(p) for p in points], ramp=ramp, bias=bias, **k)
def poly(points, color, **k): return dict(op="poly", points=[list(p) for p in points], color=color, **k)
def band(points, ramp, a, b, stops, **k): return dict(op="poly", points=[list(p) for p in points], ramp=ramp, **{"from": list(a)}, to=list(b), stops=stops, **k)
def line(x0, y0, x1, y1, color, **k): return dict(op="line", x0=x0, y0=y0, x1=x1, y1=y1, color=color, **k)
def rect(x, y, w, h, color, **k): return dict(op="rect", x=x, y=y, w=w, h=h, color=color, **k)
def dots(x, y, rows, key, **k): return dict(op="pixels", x=round(x), y=round(y), rows=rows, key=key, **k)
def outline(color="auto", **k): return dict(op="outline", color=color, **k)
def part(ops, color="auto", **k): return dict(op="group", ops=ops + [outline(color)], **k)
def cel(frame, layer, ops): return dict(frame=frame, layer=layer, clear=True, ops=ops)


RAMPS = {
    "steel": ["#1C1A3E", "#3E4678", "#7288B4", "#B4CCE0", "#F4FCFC"],
    "cape": ["#30093C", "#74165E", "#BC2A78", "#F4608C"],
    "gold": ["#5C2C1C", "#BC742C", "#F4C444", "#FFF4AC"],
    "skin": ["#8C4850", "#DC9480", "#FCD0B0"],
    "shorts": ["#7C88B8", "#D4DCF0", "#FFFFFF"],
    "hair": ["#241018", "#5C2C24"],
    "void": "#0C0A1C",
    "blue": ["#102468", "#2458D8", "#60A4FC", "#D4F0FF"],
    "gild": ["#7C4408", "#E09C10", "#FCDC40", "#FFFCD0"],
    "pink": ["#700C4C", "#D82488", "#FC78BC", "#FFE0F0"],
    "green": ["#0C4830", "#189C50", "#5CE078", "#DCFFD4"],
}
W, H, FOOT, C = 120, 93, 89, 60
COLOURS = ["blue", "gild", "pink", "green"]
MS = 1000 / 60


# ---- his parts

def mirror(cx, cy, turn, tint=None, r=12.5):
    """The mirror ball: facets in rings, each with a light of its own, turning about the upright axis."""
    ramp = (["steel.0", "steel.1", "steel.2", "steel.3", "steel.4"] if tint is None else [tint + ".0", tint + ".1", tint + ".1", tint + ".2", tint + ".3"])
    key = {"abcde"[i]: c for i, c in enumerate(ramp)}
    n = math.ceil(r)
    rows = []
    for j in range(-n, n):
        row = ""
        for i in range(-n, n):
            x, y = (i + .5) / r, (j + .5) / r
            if x * x + y * y > 1:
                row += "."
                continue
            def ring_of(v): return math.floor((math.asin(max(-1, min(1, v))) + math.pi / 2) / math.pi * 8)
            ring = ring_of(y)
            wide = max(.2, math.sqrt(1 - y * y))
            many = max(5, round(14 * math.cos((ring + .5) / 8 * math.pi - math.pi / 2)))
            along = math.asin(max(-1, min(1, x / wide))) / math.tau * many + turn * many / 8
            facet = math.floor(along)
            light = -.5 * x - .62 * y + .55 * math.sqrt(max(0, 1 - x * x - y * y))
            spark = random.Random(facet % many * 31 + ring * 7).random()
            level = 1.75 + 1.5 * light + (spark - .5) * 1.3 + (1.4 if spark > .82 else 0)
            if tint is None and y > .1 and abs(x) < .55:
                level += .7                                          # (the moustache wants a light ground)
            if along - facet < .24 or ring_of(y + 1 / r) != ring:     # the joints between them
                level -= 1.35
            row += "abcde"[max(0, min(4, round(level)))]
        rows.append(row)
    return [part([dots(cx - n, cy - n, rows, key)], color="steel.0" if tint is None else tint + ".0"),
            part([rect(round(cx) - 2, round(cy - r) - 2, 4, 2, "gold.2"), rect(round(cx) - 2, round(cy - r) - 1, 1, 1, "gold.3"), rect(round(cx) + 1, round(cy - r) - 1, 1, 1, "gold.1")], color="gold.0")]


SHADES = ["GGGGGGGGGGGGGGG",
          "GvvvvvvGvvvvvvG",
          "GvsvvvvGvsvvvvG",
          ".Gvsvv...Gvsvv.",
          "..GGG.....GGG.."]
TACHE = ["...hh.hh...",
         "h.hHHhHHh.h",
         "hhHHh.hHHhh",
         ".hh.....hh."]
SAD = ["....h.h....",
       "..hHHhHHh..",
       ".hHh...hHh.",
       ".hh.....hh.",
       "hh.......hh"]


def face(cx, cy, look=0, mood="cool", slip=0):
    """The shades and the moustache are all the face he has."""
    key = {"G": "gold.2", "v": "void", "s": "steel.3"}
    hair = {"h": "hair.0", "H": "hair.1"}
    ops = [dots(cx - 7 + look, cy - 3 + slip, SHADES, key)]
    if mood == "cool":
        ops.append(dots(cx - 5 + look, cy + 3, TACHE, hair))
    elif mood == "sad":
        ops.append(dots(cx - 5 + look, cy + 3, SAD, hair))
    elif mood == "ha":
        ops += [dots(cx - 5 + look, cy + 2, TACHE, hair), poly([(cx - 4 + look, cy + 6), (cx + 4 + look, cy + 6), (cx + 1 + look, cy + 9.5), (cx - 1 + look, cy + 9.5)], "void"), rect(round(cx) - 2 + look, round(cy) + 8, 4, 1, "cape.3")]
    elif mood == "oh":
        ops += [dots(cx - 5 + look, cy + 2, TACHE, hair), ell(cx + look, cy + 7.5, 2, 2.2, "void")]
    return ops


def arm(sx, sy, elbow, hand, glove="fist", aim=None):
    """elbow, hand: from the shoulder. glove: fist, point (one finger on, the way of the arm or aim), open."""
    ex, ey, hx, hy = sx + elbow[0], sy + elbow[1], sx + hand[0], sy + hand[1]
    a = math.atan2(hy - ey, hx - ex) if aim is None else math.radians(aim)
    ux, uy = math.cos(a), math.sin(a)
    ops = [part([limb([(sx, sy, 3.6), (ex, ey, 3.2)], "steel", -.06), limb([(ex, ey, 3.4), (hx, hy, 4.2)], "steel", .04)], color="steel.0"),
           part([ball(ex, ey, 3, 3, "gold", .05)], color="gold.0")]
    fingers = []
    if glove == "point":
        fingers.append(limb([(hx + ux * 3, hy + uy * 3, 2.1), (hx + ux * 11, hy + uy * 11, 1.7)], "shorts", .15))
    elif glove == "open":
        for off in (-50, -17, 17, 50):
            b = a + math.radians(off)
            fingers.append(limb([(hx + 3 * math.cos(b), hy + 3 * math.sin(b), 1.7), (hx + 8 * math.cos(b), hy + 8 * math.sin(b), 1.4)], "shorts", .12))
    ops.append(part(fingers + [ball(hx + ux * 2, hy + uy * 2, 4.2, 4, "shorts", .08)], color="steel.1"))
    ops.append(part([limb([(hx - ux * 2.5 - uy * 3, hy - uy * 2.5 + ux * 3, 1.7), (hx - ux * 2.5 + uy * 3, hy - uy * 2.5 - ux * 3, 1.7)], "gold", .05)], color="gold.0"))
    return ops


def shoulder(x, y, side):
    return part([ball(x, y, 6, 5.2, "steel", .1), ell(x - 2, y - 2.5, 1.5, 1, "steel.4"), line(x - 5, y + 3.5, x + 5, y + 3.5, "gold.2", mode="inside")], color="steel.0")


def torso(waist, chest, wide=12):
    """The breastplate: broad shoulders, no waist, an open collar of gold and the medal in it."""
    (wx, wy), (cx, cy) = waist, chest
    p = [(cx - wide, cy - 5), (cx + wide, cy - 5), (cx + wide - 1, cy + 3), (wx + 6.5, wy), (wx - 6.5, wy), (cx - wide + 1, cy + 3)]
    ops = [band(p, "steel", (cx - wide, cy - 5), (cx + wide, wy), [4, 3, 3, 2, 2, 1]),
           line(cx - wide + 3, cy + 3, wx - 1, wy - 5, "steel.1", mode="inside"), line(cx + wide - 3, cy + 3, wx + 1, wy - 5, "steel.0", mode="inside"),
           line(cx - wide + 3, cy + 2, wx - 1, wy - 6, "steel.4", mode="inside")]
    plate = part(ops, color="steel.0")
    # the open collar: skin, some hair, a medal
    shirt = [poly([(cx - 5, cy - 6), (cx + 5, cy - 6), (cx, cy + 4)], "skin.1"), poly([(cx - 4, cy - 6), (cx, cy - 6), (cx - 1, cy)], "skin.2"),
             dots(cx - 2, cy - 4, ["h.h.h", ".h.h."], {"h": "hair.1"})]
    lapels = [part([band([(cx - 2, cy + 5), (cx - 11, cy - 2), (cx - 9, cy - 8), (cx - 4, cy - 7)], "gold", (cx - 10, cy - 8), (cx, cy + 4), [3, 2, 2, 1])], color="gold.0"),
              part([band([(cx + 2, cy + 5), (cx + 11, cy - 2), (cx + 9, cy - 8), (cx + 4, cy - 7)], "gold", (cx + 2, cy - 8), (cx + 11, cy + 4), [2, 2, 1, 1])], color="gold.0")]
    medal = part([ball(cx, cy + 5, 2.8, 2.8, "gold", .2)], color="gold.0")
    return [plate] + shirt + lapels + [medal]


def belt(x, y):
    return [part([rect(round(x) - 8, round(y) - 2, 16, 4, "cape.1"), rect(round(x) - 8, round(y) - 2, 16, 1, "cape.2")], color="cape.0"), part([ball(x, y, 4, 3.6, "gold", .15), ell(x, y, 1.5, 1.2, "gold.1")], color="gold.0")]


def flare(hx, hy, knee, foot, side, rip=False):
    """A leg of steel that gets wider and wider: he cannot see his feet."""
    (kx, ky), (fx, fy) = knee, foot
    shoe = part([band([(fx - 7 + side * 3, fy - 4), (fx + 7 + side * 3, fy - 4), (fx + 8 + side * 4, fy), (fx - 8 + side * 4, fy)], "cape", (0, fy - 4), (0, fy), [3, 2, 1]), rect(round(fx + side * 4) - 7, round(fy) - 2, 14, 2, "gold.1")], color="cape.0")
    p = [(hx - 5.5, hy - 2), (hx + 5.5, hy - 2), (kx + 4.6, ky), (fx + 12, fy - 3), (fx - 12, fy - 3), (kx - 4.6, ky)]
    left = min(q[0] for q in p); right = max(q[0] for q in p)
    ops = [band(p, "steel", (left, hy), (right, fy - 6), [4, 3, 3, 2, 2, 1] if side < 0 else [3, 3, 2, 2, 1, 1]),
           poly([(kx + 1, ky + 3), (fx + 4, fy - 3), (fx - 1, fy - 3)], "steel.1", mode="inside"), line(kx, ky + 3, fx - 2, fy - 4, "steel.4", mode="inside"),
           rect(round(fx) - 13, round(fy) - 5, 26, 2, "gold.2", mode="inside"), rect(round(fx) + 2, round(fy) - 5, 12, 2, "gold.1", mode="inside")]
    cop = part([ball(kx, ky - 1, 3.8, 3.2, "gold", .08)], color="gold.0")
    return [shoe, part(ops, color="steel.0"), cop]


def bare(hx, hy, knee, foot, side):
    """What was in it: a leg like a stick, a sock with its garter, the shoe."""
    (kx, ky), (fx, fy) = knee, foot
    shoe = part([band([(fx - 5 + side * 3, fy - 5), (fx + 5 + side * 3, fy - 5), (fx + 7 + side * 4, fy), (fx - 7 + side * 4, fy)], "cape", (0, fy - 5), (0, fy), [3, 2, 1]), rect(round(fx + side * 4) - 6, round(fy) - 2, 12, 2, "gold.1")], color="cape.0")
    mx, my = (kx + fx) / 2, (ky + fy) / 2
    leg = part([limb([(hx, hy, 2.8), (kx, ky, 2.5), (fx, fy - 5, 2)], "skin", .05), dots(kx - 1, ky + 3, ["h..", "..h", "h.."], {"h": "skin.0"}, mode="inside")], color="skin.0")
    sock = part([limb([(mx, my + 2, 2.3), (fx, fy - 5, 2.4)], "steel", -.1), limb([(mx - 2, my + 1, 1.2), (mx + 2, my + 1, 1.2)], "cape", .1)], color="steel.0")
    return [leg, sock, shoe]


DUCK = [".yo", "yy.", "yy."]


def shorts(x, y, lift=0):
    p = [(x - 8, y - 2), (x + 8, y - 2), (x + 10, y + 9), (x + 1.5, y + 9), (x, y + 5), (x - 1.5, y + 9), (x - 10, y + 9)]
    ops = [band(p, "shorts", (x - 9, y), (x + 9, y + 8), [2, 2, 1, 1, 0])]
    for dx, dy in ((-7, 0), (2, 1), (-3, 3), (6, 4), (-8, 5)):
        ops.append(dots(x + dx, y + dy, DUCK, {"y": "gild.2", "o": "gild.1"}, mode="inside"))
    return [part(ops, color="shorts.0")]


def cape(chest, swing=0, long=34, spread=15, flat=0):
    """Behind him, with a collar higher than good taste."""
    cx, cy = chest
    foot = cy + long
    p = [(cx - 10, cy - 6), (cx + 10, cy - 6), (cx + spread + swing * .6, cy + long * .55), (cx + spread + 3 + swing, foot - 2), (cx + spread * .4 + swing, foot + 1 - flat), (cx - spread * .3 + swing, foot - 2), (cx - spread - 3 + swing, foot), (cx - spread + swing * .5, cy + long * .5)]
    folds = [line(cx + k * 5, cy, cx + k * 8 + swing, foot, "cape.0", mode="inside", size=2) for k in (-1.6, .2, 1.7)] + [line(cx + k * 5, cy, cx + k * 8 + swing, foot, "cape.2", mode="inside") for k in (-2, -.4, 1.2)]
    collar = [part([band([(cx - 6, cy - 5), (cx - 17, cy - 17), (cx - 19, cy - 10), (cx - 12, cy - 1)], "cape", (cx - 18, cy - 16), (cx - 8, cy), [3, 2, 1])], color="cape.0"),
              part([band([(cx + 6, cy - 5), (cx + 17, cy - 17), (cx + 19, cy - 10), (cx + 12, cy - 1)], "cape", (cx + 8, cy - 14), (cx + 18, cy), [2, 1, 1])], color="cape.0")]
    return [part([band(p, "cape", (cx - spread, cy), (cx + spread, foot), [2, 1, 1, 1, 0])] + folds, color="cape.0")] + collar


# ---- a whole knight

def him(hip=(0, 0), chest=(0, 0), head=(0, 0), turn=0.0, tint=None, look=0, mood="cool", slip=0, la=((-9, 6), (-5, 14)), ra=((9, 6), (5, 14)), lg="fist", rg="fist", laim=None, raim=None,
        lk=(-7, 0), rk=(7, 0), lf=(-12, 0), rf=(12, 0), legs="flare", swing=0, long=34, spread=15, ball_on=True, ahead=False):
    hx, hy = C + hip[0], 60 + hip[1]
    cx, cy = C + chest[0], 43 + chest[1]
    qx, qy = C + head[0], 22 + head[1]
    leg = flare if legs == "flare" else bare
    l = leg(hx - 5, hy + 1, (hx + lk[0], 73 + lk[1]), (C + lf[0], FOOT + lf[1]), -1)
    r = leg(hx + 5, hy + 1, (hx + rk[0], 73 + rk[1]), (C + rf[0], FOOT + rf[1]), 1)
    trunk = r + l + (shorts(hx, hy) if legs == "bare" else [part([limb([(hx - 4, hy, 4.5), (hx + 4, hy, 4.5)], "steel", -.12)], color="steel.0")])
    body = torso((hx, hy - 3), (cx, cy)) + belt(hx, hy - 2)
    neck = [part([limb([(cx, cy - 8, 3.4), (cx + (qx - cx) * .3, cy - 11, 3.4)], "gold", -.05)], color="gold.0")] if ball_on else [part([ell(cx, cy - 7, 6.5, 3, "gold.2"), ell(cx, cy - 7, 4.6, 1.7, "void")], color="gold.0")]
    ball_ = (mirror(qx, qy, turn, tint) + face(round(qx), round(qy), look, mood, slip)) if ball_on else []
    arms = arm(cx - 12, cy - 2, *la, lg, laim) + arm(cx + 12, cy - 2, *ra, rg, raim) + [shoulder(cx - 12.5, cy - 3, -1), shoulder(cx + 12.5, cy - 3, 1)]
    if ahead:      # (bent forward his head is before his arms)
        return dict(cape=cape((cx, cy), swing, long, spread), legs=trunk, body=body + neck + arms, head=ball_, arms=[], front=[])
    return dict(cape=cape((cx, cy), swing, long, spread), legs=trunk, body=body + neck, head=ball_, arms=arms, front=[])


LAYERS = ["line", "cape", "legs", "body", "head", "arms", "front", "air"]
DOWN = (-6, 8), (-3, 17)
HIP_L, HIP_R = ((-11, 5), (-6, 13)), ((11, 5), (6, 13))       # hand on the hip


def glint(x, y, big=3):
    return [line(x - big, y, x + big, y, "steel.4"), line(x, y - big, x, y + big, "steel.4"), rect(round(x), round(y), 1, 1, "gold.3")]


class Film:
    def __init__(self):
        self.tags, self.cels, self.n = [], [], 0

    def add(self, name, times, frames, once=False):
        """times: in game frames."""
        self.tags.append(dict(name=name, times=[round(t * MS) for t in times], once=once))
        for f in frames:
            f, air = f if isinstance(f, tuple) else (f, [])
            for layer in LAYERS[1:-1]:
                self.cels.append(cel(self.n, layer, f.get(layer, [])))
            self.cels.append(cel(self.n, "air", air))
            self.cels.append(cel(self.n, "line", [outline("void", around="all", skip=["air"])]))
            self.n += 1


def groove(k, **more):
    """The four steps of one beat pair: hip out, back, other hip, back. The ball turns on."""
    s = [-1, 0, 1, 0][k]
    dip = [2, 0, 2, 0][k]
    base = dict(hip=(s * 3, dip), chest=(-s * 1, dip), head=(-s * 2, dip + (1 if s else 0)), turn=k * .5, lk=(-7 - s, 1), rk=(7 - s, 1), swing=-s * 3,
                la=HIP_L, ra=((10, [-3, 2, -3, 2][k]), (17, [-13, -5, -13, -5][k])), rg=["open", "fist"][k % 2])      # (he snaps his fingers)
    base.update(more)
    return him(**base)


def pose_sky(k, **more):
    base = dict(hip=(-4, 1), chest=(0, 0), head=(-1, 1), turn=k * .5, la=HIP_L, ra=((9, -10), (15, -22)), rg="point", raim=-62, lk=(-5, 0), rk=(9, 0), lf=(-9, 0), rf=(17, 0), swing=-4 + k % 2, spread=17)
    base.update(more)
    return him(**base)


def twirl(k, legs):
    """Once round himself: front, side, back, side. The cape stands out."""
    out = [22, 26, 24, 26][k]
    if k == 2:
        f = him(hip=(0, 0), la=((-12, -3), (-22, -6)), ra=((12, -3), (22, -6)), lg="open", rg="open", lk=(-4, 0), rk=(4, 0), lf=(-6, 0), rf=(6, 0), legs=legs, spread=out, long=27, turn=1.0)
        f["head"] = mirror(C, 22, 1.7)
        f["front"] = f["cape"]
        f["cape"] = []
        return f
    s = [0, 1, 0, -1][k]
    return him(hip=(s, 0), chest=(s, 0), head=(s * 2, 0), look=s * 5, turn=k * 1.0, la=((-11, -4), (-20, -9)) if s <= 0 else ((-3, 5), (4, 9)), ra=((11, -4), (20, -9)) if s >= 0 else ((3, 5), (-4, 9)), lg="open", rg="open",
               lk=(-4, 0), rk=(4, 0), lf=(-6, 0), rf=(6, 0), legs=legs, swing=-s * 9, spread=out, long=27)


def whirl_lines(k):
    return [dict(op="curve", points=[[C - 34 + k * 2, 70], [C, 78 + k % 2], [C + 34 - k * 2, 68]], color="steel.3")]


def knees(k, bend=0):
    """On his knees, leaning back, arms wide, to the right; the flares trail behind him."""
    hx, hy, cx, cy = C + 2, 70, C - 8 - bend, 56
    def shin(x, y, b):
        p = [(x + 14, y - 3), (x + 15, y + 3), (x - 12, y + 6), (x - 16, y - 6)]
        return [part([limb([(hx, hy, 5.5), (x + 13, y, 4.6)], "steel", b)], color="steel.0"),
                part([band(p, "steel", (x, y - 6), (x, y + 5), [4, 3, 2, 1]), line(x - 13, y - 5, x - 10, y + 5, "gold.2", mode="inside", size=2)], color="steel.0"),
                part([ball(x + 14, y, 4, 3.6, "gold", .05)], color="gold.0")]
    legs = shin(C + 6, FOOT - 10, -.14) + shin(C + 2, FOOT - 5, .02)
    f = dict(cape=cape((cx, cy), -13 - k % 2 * 3, 25, 11), legs=legs, body=torso((hx - 1, hy - 3), (cx, cy), 11) + belt(hx - 1, hy - 2),
             head=mirror(cx - 5, cy - 19, k * .8) + face(cx - 5, cy - 19, 3, "ha" if bend == 0 else "cool"),
             arms=arm(cx - 11, cy - 2, (-8, -6), (-16, -13 - k % 2), "open") + arm(cx + 11, cy - 3, (9, -5), (18, -13 + k % 2), "open") + [shoulder(cx - 11, cy - 3, -1), shoulder(cx + 11, cy - 4, 1)])
    return f, [line(C + 20, FOOT + 1, C + 28 + k * 2, FOOT + 1, "gild.2"), rect(C + 24 - k * 3, FOOT - 3 - k, 2, 2, "gild.3"), rect(C + 14 + k * 3, FOOT - 1, 1, 1, "gild.2")] if bend == 0 else []


def teeter(k):
    """At the edge: arms like windmills, one foot over nothing."""
    a = [-70, 10, 110, 200][k]
    def way(d, r): return r * math.cos(math.radians(d)), r * math.sin(math.radians(d))
    s = [1, 3, 2, 0][k]
    return him(ahead=True, hip=(-1 + s * .5, 0), chest=(3 + s, 0), head=(7 + s, 1), look=3, mood="oh", slip=[0, -2, 0, 1][k], turn=.3, la=(way(a + 180, 9), way(a + 200, 19)), ra=(way(a, 9), way(a + 20, 19)), lg="open", rg="open",
               lk=(-4, 0), rk=(9, -3), lf=(-6, 0), rf=(19, -7 - k % 2 * 2), swing=-12 - k % 2 * 3, spread=12)


def steps(way, legs, k):
    """He shows a step: up, right, down (left is right in a mirror)."""
    b = k * 1
    common = dict(legs=legs, turn=k * .5)
    if way == "up": return him(hip=(0, b), chest=(0, b), head=(0, b), la=((-7, -10), (-9, -23)), ra=((7, -10), (9, -23)), lg="point", rg="point", laim=-90, raim=-90, lf=(-8, 0), rf=(8, 0), lk=(-5, 0), rk=(5, 0), swing=2 - 4 * k, **common)
    if way == "down": return him(hip=(0, 3 + b), chest=(0, 3 + b), head=(0, 4 + b), la=((-9, 7), (-12, 17)), ra=((9, 7), (12, 17)), lg="point", rg="point", laim=90, raim=90, lk=(-10, 2), rk=(10, 2), lf=(-15, 0), rf=(15, 0), swing=2 - 4 * k, **common)
    return him(hip=(-3, 1 + b), chest=(0, b), head=(2, b), look=3, la=HIP_L, ra=((10, -1), (20, -2)), rg="point", raim=0, lk=(-5, 0), rk=(8, 0), lf=(-10, 0), rf=(17, 0), swing=-4 - 2 * k, **common)


def shy(k, legs):
    """He holds the cape before what is no longer there."""
    f = him(hip=(0, 2), chest=(-1, 2), head=(-2 + k, 3), look=-3 + k * 5, mood="sad", slip=1, la=((-8, 8), (-1, 17)), ra=((8, 8), (3, 16)), lk=(-4, 1), rk=(4, 1), lf=(-8, 0), rf=(8, 0), legs=legs, spread=11, turn=.2)
    hx = C
    p = [(hx - 9, 58), (hx + 10, 57), (hx + 13 + k, 78), (hx + 5, 80 - k), (hx - 4, 78), (hx - 12, 80 + k)]
    f["body"] = f["body"] + [part([band(p, "cape", (hx - 11, 60), (hx + 11, 76), [3, 2, 2, 1, 1]), line(hx - 2, 63, hx - 5, 78, "cape.0", mode="inside"), line(hx + 5, 63, hx + 7, 78, "cape.0", mode="inside"), line(hx - 4, 63, hx - 7, 78, "cape.3", mode="inside")], color="cape.0")]
    return f, ([dots(C + 15, 13 + k * 3, [".s.", ".s.", "sws", "sSs", ".s."], {"s": "blue.1", "S": "blue.2", "w": "blue.3"})])


def rip_frame(legs):
    f = him(hip=(0, 3), chest=(0, 2), head=(0, 2), mood="oh", slip=-3, la=((-10, -4), (-15, -14)), ra=((10, -4), (15, -14)), lg="open", rg="open", lk=(-10, 1), rk=(10, 1), lf=(-17, 0), rf=(17, 0), legs="flare", swing=0, spread=17)
    star = [(C + 17 * math.cos(math.radians(a)) * (1 if i % 2 else .45), 66 + 14 * math.sin(math.radians(a)) * (1 if i % 2 else .45)) for i, a in enumerate(range(0, 360, 20))]
    small = [(C + (x - C) * .62, 66 + (y - 66) * .62) for x, y in star]
    return f, [poly(star, "gild.2"), poly(small, "shorts.2")]


def headless(k, legs, **more):
    base = dict(ball_on=False, legs=legs, hip=(0, 1), chest=(0, 1))
    base.update(more)
    return him(**base)


def pile(k):
    """All that is left. k: how much of it still falls (3 to 0), -1 and -2: one arm has an idea."""
    up = max(0, k) * 7
    r = random.Random(4)
    back = [part([band([(C - 30, 82 - up), (C - 6, 74 - up), (C + 26, 78 - up), (C + 34, 88), (C - 34, 89)], "cape", (C - 30, 76), (C + 30, 90), [3, 2, 1, 1, 0]), line(C - 12, 79 - up, C - 20, 88, "cape.0", mode="inside"), line(C + 12, 79 - up, C + 20, 88, "cape.0", mode="inside")], color="cape.0")]
    ops = []
    for x, y, w, ang, b in ((C - 22, 85, 9, -8, 0), (C + 21, 84, 9, 14, -.08)):
        a = math.radians(ang + up * 3)
        ops.append(part([limb([(x - w * math.cos(a), y - up - w * math.sin(a), 3.4), (x + w * math.cos(a), y - up + w * math.sin(a), 4)], "steel", b), ball(x - w * math.cos(a), y - up - w * math.sin(a), 3, 3, "gold", .05)], color="steel.0"))
    chest = torso((C + 3, 87 - up * 1.4), (C, 76 - up * 1.4), 13)
    bits = [part([ball(C - 13, 86 - up * .6, 6, 5, "steel", .1)], color="steel.0"), part([ball(C + 15, 87 - up * .4, 6, 4.6, "steel", -.05)], color="steel.0")] + belt(C + 2, 88 - up)
    shoes = [part([band([(x - 6, FOOT - 6), (x + 5, FOOT - 6), (x + 7, FOOT - 1), (x - 7, FOOT - 1)], "cape", (0, FOOT - 6), (0, FOOT - 1), [3, 2, 1]), rect(x - 7, FOOT - 2, 14, 2, "gold.1")], color="cape.0") for x in (C - 38, C + 39)]
    if k <= 0:
        bits += [dict(op="group", ops=shorts(C - 12, 74), rot=-12, pivot=[C - 12, 78])]
    waves = []
    if k < 0:
        waves = arm(C + 9, 76, (3, -9), (6 + (k == -2) * 2, -22), "point", -72)
    f = dict(cape=back, legs=shoes + ops, body=waves + chest + bits)
    return f, ([ball(C - 34 + i * 23, 88 - (i % 2) * 5 - (3 - k) * 2, 5 - (3 - k), 4 - (3 - k) * .8, "shorts", -.1) for i in range(4)] if 1 <= k <= 3 else glint(C + 21, 40, 3) if k == -2 else [])


def film():
    f = Film()
    f.add("idle", [16] * 4, [groove(k) for k in range(4)])
    for n in COLOURS:
        f.add("call_" + n, [16] * 4, [groove(k, tint=n, la=HIP_L, ra=((10, 2 - k % 2 * 2), (18, 7 - k % 2 * 3)), rg="open", mood="ha" if k == 0 else "cool") for k in range(4)])
    f.add("pose", [4, 5, 200], [him(hip=(3, 4), chest=(2, 3), head=(1, 4), la=HIP_L, ra=((8, 7), (-3, 14)), rg="point", raim=150, lk=(-8, 2), rk=(8, 2), swing=5, spread=13), pose_sky(1), (pose_sky(0), glint(C + 34, 9, 4))], once=True)
    f.add("hold", [16] * 4, [(pose_sky(k, hip=(-4, 1 + k % 2), head=(-1, 1 + k % 2)), glint(C + 34, 9, [4, 2, 3, 1][k])) for k in range(4)])
    f.add("bow", [7, 40, 10], [him(hip=(0, 1), chest=(3, 3), head=(8, 8), look=3, la=((-9, 2), (-15, -4)), lg="open", ra=((3, 8), (-6, 11)), swing=-5),
                               him(hip=(-2, 1), chest=(8, 9), head=(21, 19), look=4, ahead=True, la=((-10, -3), (-19, -9)), lg="open", ra=((2, 8), (-8, 11)), swing=-8, long=26),
                               him(hip=(0, 1), chest=(3, 3), head=(8, 7), look=3, la=((-9, 2), (-15, -2)), lg="open", ra=((3, 8), (-6, 11)), swing=-4)], once=True)
    f.add("lights", [8] * 4, [(him(hip=(0, k % 2), chest=(0, k % 2), head=(0, k % 2 - 1), turn=k * 1.0, la=((-11, -4), (-20, -13)), ra=((11, -4), (20, -13)), lg="open", rg="open", lf=(-13, 0), rf=(13, 0), swing=[-2, 0, 2, 0][k], spread=18), glint(C + [-7, 4, 8, -3][k], [14, 11, 23, 28][k], 3)) for k in range(4)])
    f.add("crouch", [200], [him(hip=(-3, 6), chest=(4, 6), head=(9, 8), look=3, la=((-9, 5), (-18, 1)), ra=((8, 7), (16, 4)), lk=(-9, 3), rk=(10, 2), lf=(-15, 0), rf=(14, 0), swing=-9)])
    f.add("slide", [5, 5], [knees(0), knees(1)])
    f.add("getup", [200], [knees(0, 3)])
    f.add("teeter", [6] * 4, [teeter(k) for k in range(4)])
    f.add("clap", [10, 10], [him(hip=(0, 1), la=((-5, -8), (3, -20)), ra=((5, -8), (-3, -20)), lg="open", rg="open", laim=-90, raim=-90, turn=.5), him(hip=(0, 0), la=((-10, -8), (-14, -20)), ra=((10, -8), (14, -20)), lg="open", rg="open", laim=-90, raim=-90, turn=1)])
    f.add("hurt", [200], [him(hip=(2, 1), chest=(-2, 1), head=(-7, 2), look=-2, mood="oh", slip=-4, la=((-9, -5), (-17, -11)), ra=((9, -5), (17, -9)), lg="open", rg="open", swing=8, lk=(-8, 1), rk=(8, 0), rf=(14, -3))])
    for pre, legs in (("", "flare"), ("b_", "bare")):
        if pre:
            f.add("b_idle", [16] * 4, [groove(k, legs=legs) for k in range(4)])
        for way in ("up", "right", "down"):
            f.add(pre + way, [12, 200], [steps(way, legs, 1), steps(way, legs, 0)], once=True)
        f.add(pre + "ha", [7] * 4, [him(hip=(0, k % 2), chest=(-3, k % 2), head=(-6, k % 2 * 2), look=-2, mood="ha", turn=k * .2, la=((-10, 5), (-3, 11)), ra=((11, -1), (20, 1 - k % 2 * 2)), rg="point", raim=8, swing=4, legs=legs) for k in range(4)])
        f.add(pre + "twirl", [4] * 4, [(twirl(k, legs), whirl_lines(k)) for k in range(4)])
    f.add("rip", [200], [rip_frame("flare")])
    f.add("shy", [16] * 2, [shy(k, "bare") for k in range(2)])
    f.add("b_hurt", [200], [him(hip=(2, 1), chest=(-2, 1), head=(-7, 2), look=-2, mood="oh", slip=-4, la=((-9, -5), (-17, -11)), ra=((9, -5), (17, -9)), lg="open", rg="open", swing=8, lk=(-8, 1), rk=(8, 0), rf=(14, -3), legs="bare")])
    # his end
    f.add("grope", [9] * 4, [headless(k, "bare", la=((-10, -8), [(-6, -20), (2, -16), (8, -12), (2, -16)][k]), ra=((10, -8), [(6, -20), (-1, -14), (-7, -9), (-1, -14)][k]), lg="open", rg="open", laim=-90 + 20 * (k % 3), raim=-90 - 20 * (k % 3), hip=([-2, 0, 2, 0][k], 1)) for k in range(4)])
    f.add("last", [6, 200], [headless(0, "bare", la=HIP_L, ra=((8, 7), (-3, 14)), rg="point", raim=150, hip=(2, 3), chest=(1, 3)), (headless(1, "bare", hip=(-4, 1), chest=(0, 0), la=HIP_L, ra=((9, -10), (15, -22)), rg="point", raim=-62, lk=(-5, 0), rk=(9, 0), lf=(-9, 0), rf=(17, 0), swing=-4, spread=17), glint(C + 34, 9, 4))], once=True)
    f.add("falls", [4, 4, 5, 200], [pile(3), pile(2), pile(1), pile(0)], once=True)
    f.add("encore", [6, 200], [pile(-1), pile(-2)], once=True)
    return f


# ---- small things

def signs():
    """What he holds up: the four colours, each with a shape of its own, and the four steps (dark, and lit)."""
    from_shape = dict(blue=lambda c: [ell(12, 12, 5.6, 5.6, c)],
                      gild=lambda c: [poly([(12 + (7 if i % 2 == 0 else 3) * math.sin(i * math.pi / 5), 12.6 - (7 if i % 2 == 0 else 3) * math.cos(i * math.pi / 5)) for i in range(10)], c)],
                      pink=lambda c: [ell(9.2, 10, 3.3, 3.3, c), ell(14.8, 10, 3.3, 3.3, c), poly([(6.2, 11.4), (17.8, 11.4), (12, 18)], c)],
                      green=lambda c: [poly([(12, 5.5), (18.4, 17), (5.6, 17)], c)])
    cels, tags = [], []
    def panel(ramp): return [part([rect(3, 3, 18, 18, ramp + ".1"), rect(3, 3, 18, 2, ramp + ".2"), rect(3, 19, 18, 2, ramp + ".0")], color=ramp + ".0"), rect(2, 2, 1, 1, "none", mode="erase")]
    for n in COLOURS:
        cels.append(cel(len(tags), "body", panel(n) + from_shape[n](n + ".3")))
        tags.append(dict(name=n, times=[1000]))
    arrow = {"up": [(12, 5), (18.5, 12), (14.2, 12), (14.2, 19), (9.8, 19), (9.8, 12), (5.5, 12)]}
    arrow["down"] = [(x, 24 - y) for x, y in arrow["up"]]
    arrow["left"] = [(y, x) for x, y in arrow["up"]]
    arrow["right"] = [(24 - y, x) for x, y in arrow["up"]]
    for state, ramp, ink in (("", "steel", "steel.4"), ("_on", "gild", "void"), ("_done", "green", "green.3"), ("_bad", "cape", "cape.3")):
        for way in ("up", "right", "down", "left"):
            cels.append(cel(len(tags), "body", panel(ramp) + [poly(arrow[way], ink)]))
            tags.append(dict(name=way + state, times=[1000]))
    return cels, tags


def loose_ball():
    """The head on its own: rolling, with the shades still on."""
    cels, tags = [], [dict(name="roll", times=[80] * 8)]
    for k in range(8):
        a = k * 45
        ops = mirror(20, 20, 0, None)[:1] + [dict(op="group", ops=face(20, 20, 0, "oh"), rot=a, pivot=[20, 20])]
        cels.append(cel(k, "body", ops + [outline("void")]))
    return cels, tags


def main(server, config, client, out=None, look=None):
    sys.path.insert(0, client)
    from gde import Server, ToolError
    with Server(server, "--config", config) as s:
        def quiet(t, **a): return s(t, quiet=True, **a)
        try: quiet("project_open", folder="Disco")
        except ToolError: quiet("project_create", folder="Disco", id="SaturdayKnight", title="Saturday Knight", author="Crono", description="The boss of floor 70.")
        f = film()
        made = {"disco_knight": (W, H, LAYERS, f.tags, f.cels), "disco_signs": (24, 24, ["body"], *reversed(signs())), "disco_ball": (40, 40, ["body"], *reversed(loose_ball()))}
        for name, (w, h, layers, tags, cels) in made.items():
            try: quiet("sprite_delete", name=name)
            except ToolError: pass
            quiet("sprite_create", name=name, width=w, height=h, ramps=RAMPS, layers=layers, tags=tags)
            for i in range(0, len(cels), 160):
                quiet("sprite_draw", name=name, cels=cels[i:i + 160])
            print(s("sprite_info", quiet=True, name=name)[:1500])
        if look:
            for name, tags in (("a", ["idle", "call_blue", "pose", "hold", "bow", "lights"]), ("b", ["crouch", "slide", "getup", "teeter", "clap", "hurt", "up", "right", "down"]), ("c", ["ha", "twirl", "rip", "shy", "b_idle", "b_ha", "b_twirl"]), ("d", ["b_up", "b_right", "b_down", "b_hurt", "grope", "last", "falls", "encore"])):
                s("sprite_preview", save=os.path.join(look, name + ".png"), quiet=True, name="disco_knight", tags=tags, ground="stone")
            s("sprite_preview", save=os.path.join(look, "shape.png"), quiet=True, name="disco_knight", tags=["idle", "pose", "slide", "teeter", "twirl", "shy"], shape=True)
            s("sprite_preview", save=os.path.join(look, "signs.png"), quiet=True, name="disco_signs", ground="dark")
            s("sprite_preview", save=os.path.join(look, "ball.png"), quiet=True, name="disco_ball", ground="dark")
        if out:
            import json
            root = json.load(open(config, encoding="utf-8"))["root"]
            os.makedirs(out, exist_ok=True)
            for name in made:
                shutil.copy(os.path.join(root, "Disco", "Art", name + ".aseprite"), out)


if __name__ == "__main__":
    a = sys.argv[1:]
    look = a.pop(a.index("--look") + 1) if "--look" in a else None
    main(*[x for x in a if x != "--look"], look=look)
