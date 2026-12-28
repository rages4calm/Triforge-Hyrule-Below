"""Draws Mother Cluck and everything of hers through gde-mcp: python hen.py CLIENT_FOLDER SERVER.exe CONFIG.json [sprite ...]
CLIENT_FOLDER holds gde.py. The finished .aseprite files lie in the project's Art folder afterwards."""
import math, os, sys

sys.path[:0] = [sys.argv[1], os.path.dirname(os.path.abspath(__file__))]
from gde import Server, ToolError

W, H, CX, G = 124, 92, 62, 89           # the hen's canvas, its middle, the ground
HEN = {
    "rust": ["#34122A", "#6A2230", "#A03C30", "#CC6436", "#EC9848", "#FBCF7C"],
    "cream": ["#8A5058", "#C89478", "#F0D0A0", "#FFF6DC"],
    "teal": ["#10203C", "#1C4858", "#2F8070", "#74C49A"],
    "red": ["#6A0E30", "#C41E3C", "#FF6A54"],
    "gold": ["#7A3C18", "#E09428", "#FFE070"],
    "pearl": ["#7C78A8", "#D4D4EC", "#FFFFFF"],
    "lid": "#6C9CE4", "void": "#140A18",
}
BARE = {k: HEN[k] for k in ("teal", "red", "gold", "pearl", "lid", "void")} | {"skin": ["#742848", "#B8506C", "#E4868C", "#FFB4A8", "#FFE0CC"], "wool": ["#20385C", "#3C6C9C", "#74A8CC", "#C4E4EC"]}


# ---- shorthand

def ball(cx, cy, rx, ry, ramp, bias=0, **k): return dict(op="ball", cx=cx, cy=cy, rx=rx, ry=ry, ramp=ramp, bias=bias, **k)
def ell(cx, cy, rx, ry, color, **k): return dict(op="ellipse", cx=cx, cy=cy, rx=rx, ry=ry, color=color, **k)
def limb(points, ramp, bias=0, **k): return dict(op="limb", points=[list(p) for p in points], ramp=ramp, bias=bias, **k)
def poly(points, color, **k): return dict(op="poly", points=[list(p) for p in points], color=color, **k)
def line(x0, y0, x1, y1, color, **k): return dict(op="line", x0=x0, y0=y0, x1=x1, y1=y1, color=color, **k)
def curve(points, color, size=1, **k): return dict(op="curve", points=[list(p) for p in points], color=color, size=size, **k)
def rect(x, y, w, h, color, **k): return dict(op="rect", x=round(x), y=round(y), w=w, h=h, color=color, **k)
def pix(x, y, rows, key, **k): return dict(op="pixels", x=round(x), y=round(y), rows=rows, key=key, **k)
def outline(color="auto", **k): return dict(op="outline", color=color, **k)
def group(ops, **k): return dict(op="group", ops=ops, **k)
def part(ops, color="auto", **k): return group(ops + [outline(color)], **k)
def cel(frame, layer, ops): return dict(frame=frame, layer=layer, clear=True, ops=ops)
def pol(x, y, r, deg): a = math.radians(deg); return (x + r * math.cos(a), y + r * math.sin(a))


class Turn:
    """Everything of a pose is put through this: a lean, a stretch, about the foot. Only the places turn, so every shape stays clean."""
    def __init__(self, rot=0, sx=1, sy=1, dx=0, dy=0, px=CX, py=G):
        self.a, self.sx, self.sy, self.dx, self.dy, self.px, self.py = math.radians(rot), sx, sy, dx, dy, px, py

    def __call__(self, x, y):
        x, y = (x - self.px) * self.sx, (y - self.py) * self.sy
        c, s = math.cos(self.a), math.sin(self.a)
        return (self.px + x * c - y * s + self.dx, self.py + x * s + y * c + self.dy)


def shifted(o, dx, dy):
    """The same operation at another place (a group's own shift would cut off what lies beyond its canvas)."""
    o = dict(o)
    for k in ("x", "x0", "x1", "cx"):
        if k in o: o[k] += dx
    for k in ("y", "y0", "y1", "cy"):
        if k in o: o[k] += dy
    if "points" in o: o["points"] = [[q[0] + dx, q[1] + dy, *q[2:]] for q in o["points"]]
    if "ops" in o: o["ops"] = [shifted(q, dx, dy) for q in o["ops"]]
    return o


def lit(nx, ny):
    nz = math.sqrt(max(0, 1 - nx * nx - ny * ny))
    return -.5 * nx - .66 * ny + .5 * nz


def plumage(cx, cy, rx, ry, ramp, top, wide=9, high=8, low=1, bias=0):
    """A ball in rows of feathers, each over the one below it, each with its own dark hem."""
    ops = [ball(cx, cy, rx, ry, ramp, -.05)]
    rows = int(ry * 2 / (high * .62)) + 1
    for j in range(rows, -1, -1):
        y = cy - ry + j * high * .62
        n = int(rx * 2 / wide) + 2
        for i in range(n + 1):
            x = cx - rx + (i + (j % 2) * .5 - .5) * wide
            nx, ny = (x - cx) / rx, (y - cy) / ry
            if nx * nx + ny * ny > 1.25: continue
            v = lit(nx * .92, ny * .92) + bias
            c = max(low, min(top, round(low + (top - low) * (.12 + .95 * max(0, v)))))
            ops += [ell(x, y, wide * .56, high * .62, f"{ramp}.{max(0, c - 1)}", mode="inside"), ell(x - .3, y - 1.3, wide * .5, high * .55, f"{ramp}.{c}", mode="inside")]
    return ops


# ---- her pieces (she looks to the right)

def tail(T, x, y, lift=0, spread=1.0, wag=0):
    out = []
    for i, (deg, long) in enumerate(((-176, 17), (-164, 23), (-150, 28), (-134, 31), (-118, 31), (-103, 26))):
        d = deg + lift + (i - 2.5) * (spread - 1) * 20 + wag * (i + 1) * .4
        a, b, c, e = pol(x, y, 3, d), pol(x, y, long * .55, d + 9), pol(x, y, long * .88, d + 2), pol(x, y, long * 1.02, d - 14)
        out.append(part([limb([(*T(*a), 4), (*T(*b), 4.7), (*T(*c), 3.8), (*T(*e), 1.8)], "teal", .03 + .03 * (i in (2, 3))), curve([T(*a), T(*b), T(*c)], "teal.3" if i in (2, 3) else "teal.2", mode="inside")], color="teal.0"))
    return [out[k] for k in (0, 5, 1, 4, 2, 3)]


def wing(T, x, y, deg=160, long=30, spread=34, folded=True, far=False):
    """deg: where its tip points (0 right, 90 down)."""
    ops, n = [], 6
    for i in range(n):
        d = deg + (i - (n - 1) / 2) * spread / (n - 1)
        reach = long * (1 - .055 * abs(i - 1.5))
        a, b, c = pol(x, y, 4, d), pol(x, y, reach * .6, d), pol(x, y, reach, d + 3)
        s = [limb([(*T(*a), 4), (*T(*b), 4.6), (*T(*c), 3)], "rust", -.16 if far else (.04 - .035 * i) )]
        s += [ell(*T(*pol(x, y, reach - .5, d + 3)), 3.4, 3.4, "cream.1" if far or i > 3 else "cream.2", mode="inside")]
        ops.append(part(s, color="rust.0"))
    # the short ones over them
    for i in range(4):
        d = deg + (i - 1.5) * spread / 4
        ops.append(part([limb([(*T(*pol(x, y, 2, d)), 5), (*T(*pol(x, y, long * .5, d)), 4)], "rust", -.1 if far else .1 - .05 * i)], color="rust.1"))
    r = 7.5 if folded else 7
    ops.append(group([ball(*T(x, y), r, r, "rust", -.08 if far else .12)]))
    return ops


def folded_wing(T, x, y):
    """Laid along her side: long quills below, a shoulder of small feathers over them, the tips to the tail."""
    quills = []
    for i in range(4, -1, -1):
        a, b, c = (x + 8, y - 2 + i * 1.6), (x - 9 + i * 1.2, y + 2 + i * 2.6), (x - 27 + i * 4.4, y - 3 + i * 3.4)
        quills.append(part([limb([(*T(*a), 4.4), (*T(*b), 4.2), (*T(*c), 2.2)], "rust", .16 - .05 * i, flat=.45), ell(*T(*c), 3.6, 3, "cream.2" if i < 3 else "cream.1", mode="inside")], color="rust.0"))
    return quills + [part(plumage(*T(x + 4, y - 1), 13, 9.5, "rust", 5, 7, 6, 2, .1), color="rust.0")]


def leg(T, x, y, fx, fy=G, pink=False, thick=8, up=0):
    """A drumstick, a thin shank, three toes. fx, fy: the foot."""
    hx, hy = T(x, y)
    kx, ky = (hx * .45 + fx * .55), min(fy - 7, hy * .4 + fy * .6)
    shank = part([limb([(kx, ky, 2.2), (fx, fy - 2, 2)], "gold", .05), limb([(fx - 1, fy - 1.6, 1.7), (fx + 7, fy - 1.4, 1.5)], "gold", .1), limb([(fx, fy - 1.6, 1.6), (fx - 5, fy - 1.4, 1.4)], "gold", -.1)], color="gold.0")
    if pink: return [shank, part([limb([(hx, hy, thick), (kx, ky, 2.8)], "skin", 0)], color="skin.0")]
    return [shank, part(plumage(hx, hy + 1, thick + 1, thick + 1, "rust", 4, 7, 6), color="rust.0")]


def toes(x, y=G):
    return part([limb([(x - 5, y - 1.8, 1.8), (x + 5, y - 1.8, 2)], "gold", .1)], color="gold.0")


def eyes(x, y, state, look=0):
    """Two tiny furious ones: x, y the root of the beak."""
    a, b = x - 7, x + 1
    k = {"v": "void", "w": "pearl.2", "l": "lid", "g": "pearl.1", "r": "red.1"}
    if state == "cross":
        return [pix(a - 1, y - 6, ["vv.....", "lvvv...", "lllvvv.", "vwwwvv.", "vwwvvv.", ".vvvv.."], k), pix(b + 1, y - 6, ["....vv", "..vvvl", "vvvlll", "vvwwwv", "vvvwwv", ".vvvv."], k)]
    if state == "slit":
        return [pix(a - 1, y - 4, ["vvv....", "lllvvv.", "vwvvvvv", ".vvvv.."], k), pix(b + 1, y - 4, ["...vvv", "vvvlll", "vvvvwv", ".vvvv."], k)]
    if state == "shut":
        return [pix(a - 1, y - 4, ["vlllllv", "lvlllvl", "llvvvll"], k), pix(b + 1, y - 4, ["vlllv", "lvvvl"], k)]
    if state == "squeeze":
        return [pix(a - 1, y - 5, ["vv....", "..vvv.", "....vv", "..vvv.", "vv...."], k), pix(b + 1, y - 5, ["....vv", ".vvv..", "vv....", ".vvv..", "....vv"], k)]
    if state == "wide":
        return [pix(a - 2, y - 8, ["..vvvv..", ".vwwwwv.", "vwwwwwwv", "vwwwvwwv", "vwwwvwwv", "vwwwwwwv", ".vwwwwv.", "..vvvv.."], k), pix(b + 1, y - 8, [".vvvv..", "vwwwwv.", "wwwwwwv", "wwvwwwv", "wwvwwwv", "wwwwwwv", "vwwwwv.", ".vvvv.."], k)]
    if state == "dizzy":
        return [pix(a - 2, y - 7, [".vvvvv..", "vwwwwwv.", "vwvvvwwv", "vwvwvwwv", "vwvwwwwv", "vwwvvvwv", ".vvvvvv."], k), pix(b + 1, y - 7, [".vvvvv.", "vwwwwwv", "wwvvvwv", "wwvwvwv", "wwvwwwv", "wwwvvvv", ".vvvv.."], k)]
    return []


def head(x, y, state="cross", beak=0, tip=0, pink=False, comb=0, red=False):
    """tip: the beak's own angle (0 ahead, 90 down); beak: how far open."""
    skin = "skin" if pink else "rust"
    c = []
    for i, (dx, dy, r) in enumerate(((-9, -5, 3.6), (-5, -11, 4.4), (1, -13, 4.8), (7, -10, 3.8))):
        c.append(limb([(x + dx * .7, y - 5, 3.4), (x + dx - comb * (1 + i * .3), y + dy + abs(comb) * .4, r)], "red", .05))
    ops = [part(c, color="red.0")]
    face = [ball(x, y, 11.5, 10.5, skin, .08 if not pink else .1)]
    if not pink:
        for i, (dx, dy) in enumerate(((-10, 2), (-7, 7), (-1, 9))): face.append(ell(x + dx, y + dy, 3.4, 2.6, "rust.2", mode="inside")); face.append(ell(x + dx, y + dy - 1.2, 3, 2.2, "rust.3", mode="inside"))
    if red: face.append(ell(x + 1, y + 2, 11, 6, "red.1", mode="inside"))
    ops.append(part(face, color=f"{skin}.0"))
    bx, by = x + 6, y + 1
    # wattles under the beak, then the beak itself
    for dx in (0, 5): ops.append(part([limb([(bx - 2 + dx, by + 5, 2), (bx - 2 + dx - comb, by + 9 + beak * .5, 2.9)], "red", .1)], color="red.0"))
    u, v = pol(0, 0, 1, tip), pol(0, 0, 1, tip + 90)
    def at(a, b): return (bx + a * u[0] + b * v[0], by + a * u[1] + b * v[1])
    if beak: ops.append(part([poly([at(0, 1), at(9, 2 + beak * 1.1), at(1, 6 + beak * .6)], "gold.1")], color="gold.0")); ops.append(poly([at(1, 1), at(8, 1 + beak * .5), at(2, 3 + beak * .5)], "red.0"))
    ops.append(part([poly([at(-3, -4), at(4, -4), at(12, 2), at(9, 4 - beak * .3), at(-2, 4)], "gold.1"), poly([at(-2, -3), at(4, -3.4), at(10, 1), at(3, -.4)], "gold.2", mode="inside")], color="gold.0"))
    ops += eyes(x + 4, y + 1, state)
    ops.append(rect(x - 3, y + 5, 1, 1, "void"))       # (her beauty spot)
    return ops


def pearls(points, r=2.5):
    ops = []
    for x, y in points: ops.append(part([ell(x, y, r, r, "pearl.1"), rect(x - 1.5, y - 1.5, 2, 2, "pearl.2")], color="pearl.0"))
    return ops


def necklace(x, y, sag=0, wide=13):
    return pearls([(x - wide + i * wide * 2 / 6, y + (6 + sag) * math.sin(math.pi * i / 6)) for i in range(7)])


def hen(rot=0, sx=1, sy=1, dx=0, dy=0, up=0, hd=(0, 0), eye="cross", beak=0, tip=0, tl=0, tw=0, ts=1.0, wn=None, wf=None, feet=None, sit=False, puff=0, red=False, comb=0, sag=0):
    """up: how high her body is over the ground (sitting 0). hd: her head from where it is at rest. wn, wf: near and far wing (deg, long, spread). feet: [far x, near x] with heights."""
    T = Turn(rot, sx, sy, dx, dy - up)
    rx, ry = 31 + puff, 24 + puff * .8
    rump, breast = T(51, 65 - puff * .5), T(77, 63 - puff * .5)
    hx, hy = T(88, 31 - puff * .6); hx += hd[0]; hy += hd[1]
    back, front = [], []
    back += tail(T, 28 - puff, 52 - puff, tl, ts, tw)
    if wf: back += wing(T, 74, 50, *wf, folded=False, far=True)
    legs = []
    if feet:
        (fx, fu), (nx, nu) = feet
        legs = leg(T, 72, 82, fx, G - fu), leg(T, 54, 84, nx, G - nu)
        back += legs[0]
    body = part(plumage(*rump, rx * sx, ry * sy, "rust", 5, 10, 9) , color="rust.0")
    chest = part(plumage(*breast, (21 + puff * .8) * sx, (22 + puff * .7) * sy, "cream", 3, 8, 7.5, 0, .12), color="rust.0")
    fluff = [part(plumage(*T(26 - puff, 66), 9, 10, "cream", 3, 7, 6, 0, .1), color="rust.0")]      # (that enormous behind has a bow of down on it)
    front += fluff + [body]
    if feet: front += legs[1]
    front += [chest]
    if sit: front += [toes(70 + dx), toes(80 + dx)]
    # neck: hackles that fall like a shawl
    n0, n1 = T(80, 52), (hx - 1, hy + 5)
    mid = ((n0[0] + n1[0]) / 2 + 1, (n0[1] + n1[1]) / 2)
    neck = [limb([(*n0, 14), (*mid, 11.5), (*n1, 9.5)], "rust", .1)]
    if n1[1] > n0[1]:       # (head down: the shawl lies the other way)
        far = math.hypot(n1[0] - n0[0], n1[1] - n0[1])
        ux, uy = (n1[0] - n0[0]) / far, (n1[1] - n0[1]) / far
        for j in range(int(far / 5) + 2):
            for i in range(-3, 4):
                a, b = far + 2 - j * 5, i * 5 + (j % 2) * 2.5
                qx, qy = n0[0] + ux * a - uy * b, n0[1] + uy * a + ux * b
                c = 5 if b < 0 else 4 if b < 7 else 3
                neck += [ell(qx, qy, 3.4, 3.8, f"rust.{c - 2}", mode="inside"), ell(qx - .4, qy - 1.2, 3, 3.3, f"rust.{c}", mode="inside")]
    for j in range(3, -1, -1) if n1[1] <= n0[1] else ():
        t = j / 3.6
        px, py = n1[0] + (n0[0] - n1[0]) * t, n1[1] + 3 + (n0[1] + 5 - n1[1]) * t
        for i in range(-3, 4):
            w = 3.6 + t * .8
            c = 5 if i < 1 and j < 3 else 4 if i < 2 else 3
            neck += [ell(px + i * w, py + 5 - abs(i) * .7, 2.6, 5, f"rust.{c - 2}", mode="inside"), ell(px + i * w - .3, py + 3.6 - abs(i) * .7, 2.1, 4.6, f"rust.{c}", mode="inside")]
    front += [part(neck, color="rust.0")]
    front += necklace(n0[0] * .42 + n1[0] * .58 + 1, n0[1] * .42 + n1[1] * .58 + 1, sag)
    front += head(hx, hy, eye, beak, tip, comb=comb, red=red)
    near = wing(T, 62, 58, *wn, folded=False) if wn else folded_wing(T, 56, 64)
    return dict(back=back, body=front, wing=near)


def on_her_back(k=0, eye="dizzy", low=0):
    """Bowled over: the belly up, the feet in the air."""
    T = Turn()
    kick = [(0, 5), (4, 0), (5, 4), (1, 1)][k % 4]
    back = wing(T, 40, 76, 176, 30, 40, False, True) + tail(T, 34, 74, 30, .8)
    b = [part(plumage(52, 66 + low, 32, 23 - low, "rust", 4, 10, 9), color="rust.0"), part(plumage(60, 58 + low, 26, 14, "cream", 3, 8, 7, 0, .15), color="rust.0")]
    for i, (x, h) in enumerate(((48, kick[0]), (68, kick[1]))):
        fx, fy = x + (h - 2) * 1.2, 18 + h + low
        b += [part([limb([(x + 1, 40 + low, 2.2), (fx, fy + 3, 2)], "gold", .05), limb([(fx, fy + 3, 1.7), (fx - 6, fy - 2, 1.5)], "gold", .1), limb([(fx, fy + 3, 1.7), (fx + 1, fy - 4, 1.5)], "gold", .1), limb([(fx, fy + 3, 1.7), (fx + 6, fy, 1.5)], "gold", -.05)], color="gold.0"),
              part(plumage(x, 48 + low, 9, 9, "rust", 4, 7, 6), color="rust.0")]
    w = k % 2
    b += [part([limb([(78, 72, 13), (90, 76, 10)], "rust", .06)] + [ell(80 + i * 4, 70 + i % 2 * 5, 2.2, 5, "rust.4", mode="inside") for i in range(4)], color="rust.0")]
    b += pearls([(86, 63), (83, 68), (82, 74), (84, 80), (88, 84)])
    b += head(101, 73 - w, eye, 5, 10, comb=-1)
    near = wing(T, 66, 74, 32 + 4 * w, 26, 40, False)
    return dict(back=back, body=b, wing=near)


def stars(k, x=100, y=54):
    ops = []
    for i in range(3):
        a = k * 1.57 / 2 + i * 2.09
        px, py = x + 15 * math.cos(a), y + 4 * math.sin(a)
        ops.append(pix(px - 2, py - 2, ["..y..", ".yYy.", "yYYYy", ".yYy.", "..y.."], {"y": "gold.1", "Y": "gold.2"}))
    return ops


def puffs(*at): return [part([ball(x, y, r, r * .75, "pearl", .1)], color="pearl.0") for x, y, r in at]


HEN_TAGS = [dict(name="sit", times=[300, 180, 320, 180]), dict(name="huff", times=[80, 170, 120], once=True), dict(name="strain", times=[110, 110, 110, 110]),
            dict(name="plop", times=[70, 170, 180], once=True), dict(name="flick", times=[150, 300, 60, 170], once=True), dict(name="bowled", times=[70, 80, 80], once=True), dict(name="flop", times=[110, 110, 110, 110]),
            dict(name="getup", times=[130, 150], once=True), dict(name="stand", times=[280, 160, 280, 160]), dict(name="walk", times=[110, 110, 110, 110]),
            dict(name="rear", times=[110, 400], once=True), dict(name="peck", times=[50, 90], once=True), dict(name="stuck", times=[100, 100, 100, 160]), dict(name="free", times=[80, 170], once=True),
            dict(name="spread", times=[150, 400], once=True), dict(name="gust", times=[70, 70, 70, 70]), dict(name="crouch", times=[90, 300], once=True), dict(name="fly", times=[60, 60, 60, 60]),
            dict(name="drop", times=[80, 80]), dict(name="land", times=[90, 140, 160], once=True), dict(name="swell", times=[160, 150, 140, 130, 120, 110, 100, 90], once=True)]


def make_hen(s):
    fr = []
    def add(p, air=()): fr.append((p, list(air)))
    sit = dict(sit=True, dy=0)
    # sit: a fortress that breathes
    add(hen(**sit)); add(hen(**sit, sy=.985, hd=(0, 0))); add(hen(**sit, sy=.97, hd=(0, 1), sag=1)); add(hen(**sit, sy=.985, tw=3))
    # huff: a sword? how droll
    add(hen(**sit, puff=2, hd=(-1, -2), eye="slit", ts=1.2)); add(hen(**sit, puff=3, hd=(-1, -3), eye="slit", ts=1.35, comb=-1)); add(hen(**sit, puff=1, eye="slit", ts=1.1))
    # strain: that behind goes up and takes aim
    for k in range(4): add(hen(rot=7, dx=1 + k % 2, dy=-4 - k % 2, hd=(1, 5), eye="squeeze", red=True, tl=18, ts=1.25, feet=[(76, 0), (56, 0)], up=4, tw=[2, -2][k % 2]))
    add(hen(rot=-4, up=10, hd=(0, -4), eye="wide", beak=3, tl=30, ts=1.4, feet=[(74, 0), (54, 0)], comb=2)); add(hen(**sit, sy=.93, sx=1.03, eye="wide", tl=4)); add(hen(**sit, sy=.98, eye="shut", hd=(0, 1)))
    # flick: the near wing far back, then through
    add(hen(**sit, wn=(200, 30, 50), eye="slit")); add(hen(**sit, wn=(232, 34, 62), rot=-3, eye="slit", hd=(-1, 0))); add(hen(**sit, wn=(20, 34, 66), rot=4, beak=3)); add(hen(**sit, wn=(48, 30, 50), rot=2, beak=2))
    # bowled over
    add(hen(rot=-24, up=12, eye="wide", beak=6, wn=(250, 28, 60), wf=(300, 28, 60), feet=[(92, 12), (76, 4)], dx=6, dy=2, hd=(-2, 2))); add(hen(rot=-46, up=14, eye="wide", beak=6, wn=(262, 24, 70), wf=(310, 22, 60), feet=[(106, 34), (96, 20)], dx=12, dy=6, hd=(4, 8))); add(on_her_back(0, "wide", 3), puffs((14, 84, 6), (110, 86, 5)))
    for k in range(4): add(on_her_back(k), stars(k))
    add(hen(rot=-14, up=3, eye="dizzy", beak=2, wn=(120, 30, 40), wf=(60, 24, 40), feet=[(82, 4), (62, 0)], dx=2)); add(hen(rot=5, up=5, eye="squeeze", feet=[(76, 0), (54, 0)], comb=2, tw=6))
    # stand, walk: she carries herself
    st = [(76, 0), (55, 0)]
    add(hen(up=11, feet=st)); add(hen(up=11, sy=.985, feet=st)); add(hen(up=10, sy=.98, feet=st, sag=1)); add(hen(up=11, sy=.985, feet=st, tw=3))
    add(hen(rot=-3, up=12, feet=[(84, 3), (52, 0)], hd=(2, 0), tw=3)); add(hen(rot=0, up=10, feet=[(78, 0), (54, 1)], hd=(-2, 1))); add(hen(rot=3, up=12, feet=[(70, 0), (62, 4)], hd=(2, -1), tw=-3)); add(hen(rot=0, up=10, feet=[(72, 0), (60, 0)], hd=(-2, 1)))
    # the beak: back, held; down; in there
    add(hen(rot=-5, up=10, feet=st, hd=(-6, -2), eye="slit", tip=-15)); add(hen(rot=-9, up=9, feet=st, hd=(-10, 3), eye="slit", tip=-28, tl=8, ts=1.2, wf=(-60, 24, 46), wn=(215, 28, 46)))
    down = dict(rot=20, up=15, hd=(2, 45), tip=84, tl=16, ts=1.25)
    add(hen(**down, feet=[(74, 0), (50, 0)], eye="cross", wn=(205, 32, 46))); add(hen(**down, feet=[(74, 0), (50, 0)], eye="wide", wn=(196, 30, 40)))
    for k in range(4):
        pull = [0, -2, -3, -1][k]
        add(hen(**{**down, "rot": 19 - pull}, dx=pull, feet=[(76, 0), (48 + k % 2 * 3, [0, 4, 0, 2][k])], eye="squeeze" if k < 3 else "wide", wn=([170, 220, 160, 210][k], 28, 50), red=k % 4 == 2, tw=[-6, 6, -6, 4][k]))
    add(hen(rot=-12, up=11, feet=st, hd=(-6, -1), eye="dizzy", beak=4, tip=-30, comb=-2, wn=(230, 26, 56), wf=(-70, 24, 50))); add(hen(up=10, feet=st, eye="dizzy", beak=2, comb=1))
    # the gust
    add(hen(up=10, feet=st, wn=(215, 32, 60), wf=(-50, 28, 56), eye="slit")); add(hen(rot=-6, up=12, feet=st, wn=(248, 36, 72), wf=(-78, 36, 66), hd=(-3, 0), eye="slit", ts=1.35))
    for k in range(4): add(hen(rot=[5, 2, -3, 1][k], up=12, feet=st, wn=([24, 66, 250, 320][k], 34, 66), wf=([10, 50, -84, -40][k], 34, 60), eye="cross", beak=4, ts=1.2, tw=k * 3 - 4))
    # up in the air
    add(hen(sy=.9, sx=1.04, up=6, feet=st, eye="slit", wn=(190, 32, 40))); add(hen(sy=.84, sx=1.07, up=5, feet=st, eye="squeeze", wn=(205, 34, 50), wf=(-30, 26, 40)))
    for k in range(4): add(hen(up=[20, 18, 16, 18][k], rot=-4, feet=[(80, 8 + k % 2 * 3), (60, 7 + (k + 1) % 2 * 3)], wn=([245, 200, 130, 190][k], 34, 66), wf=([-75, -20, 45, -10][k], 32, 60), eye="cross", beak=[0, 2, 4, 2][k], ts=1.2))
    for k in range(2): add(hen(up=16, rot=6, feet=[(82, 9), (62, 10)], wn=(250 + k * 8, 34, 60), wf=(-80 - k * 8, 34, 60), eye="slit", beak=4, tl=26, ts=1.3, comb=1))
    add(hen(sy=.76, sx=1.12, up=3, feet=[(82, 0), (48, 0)], wn=(150, 34, 50), eye="squeeze", hd=(2, 2), ts=1.3), puffs((14, 84, 8), (110, 84, 8))); add(hen(sy=.9, sx=1.04, up=8, feet=st, eye="wide", hd=(0, -2)), puffs((8, 83, 6), (116, 83, 6))); add(hen(up=11, sy=1.0, feet=st, comb=1))
    # and then it is too much
    for k in range(8):
        add(hen(up=9, puff=k * 1.15, feet=st, eye="squeeze" if k < 6 else "wide", red=True, hd=((k % 2) * 2 - 1, -k * .4), beak=0 if k < 6 else 5, ts=1 + k * .06, tw=(k % 2) * 6 - 3, sy=1 - k * .008))
    write(s, "hen", W, H, HEN, HEN_TAGS, fr, ["back", "body", "wing"], room=(14, 14))


# ---- without them

def dotted(ops_shape, cx, cy, rx, ry, dots):
    return part(ops_shape + [ell(cx + dx * rx, cy + dy * ry, 2.3, 2.3, "red.1", mode="inside") for dx, dy in dots], color="pearl.0")


DOTS = ((-.72, -.25), (-.38, -.62), (-.4, .08), (-.05, -.28), (-.62, .5), (-.12, .5), (.28, -.62), (.3, .12), (.62, -.25), (.2, .75), (.62, .48), (-.35, .85), (-.98, .15), (.95, .1))


def arm(T, x, y, elbow, hand, far=False):
    b = -.15 if far else .05
    a, e, h = T(x, y), elbow, hand
    ops = [limb([(*a, 4.6), (*e, 3.2), (*h, 3)], "skin", b)]
    d = math.degrees(math.atan2(h[1] - e[1], h[0] - e[0]))
    for o in (-32, 0, 32): ops.append(limb([(*h, 2.2), (*pol(*h, 5, d + o), 1.6)], "skin", b))
    return part(ops, color="skin.0")


def bare(rot=0, sx=1, sy=1, dx=0, dy=0, up=12, hd=(0, 0), eye="wide", beak=0, tip=0, feet=((74, 0), (54, 0)), near=((70, 66), (80, 58)), far=((92, 62), (98, 52)), comb=0, extra=(), red=False):
    """All that was feathers is gone: a long neck, no chest to speak of, and the behind was real."""
    T = Turn(rot, sx, sy, dx, dy - up)
    seat, chest = T(52, 70), T(72, 62)
    hx, hy = T(84, 30); hx += hd[0]; hy += hd[1]
    back = []
    # one plume is left, and it knows
    q = [T(27, 58), T(16, 48), T(10, 38), T(3, 40)]
    back += [part([limb([(*q[0], 1.6), (*q[1], 4.8), (*q[2], 4.6), (*q[3], 1.2)], "teal", .08), curve(q, "teal.3", mode="inside")] + [line(u, v, u + 1, v - 5, "teal.0", mode="inside") for u, v in ((q[1][0] - 1, q[1][1] - 2), (q[2][0] + 6, q[2][1] + 4), (q[2][0] - 1, q[2][1] + 7))], color="teal.0"), part([ball(*T(29, 60), 5, 5, "skin", 0)], color="skin.0")]
    legs = leg(T, 66, 84, *(feet[0][0], G - feet[0][1]), pink=True, thick=7), leg(T, 48, 86, *(feet[1][0], G - feet[1][1]), pink=True, thick=8)
    back += [arm(T, 76, 58, *far, far=True)] + legs[0]
    n0, n1 = T(74, 56), (hx - 1, hy + 6)
    mid = (n0[0] * .5 + n1[0] * .5 + 3, n0[1] * .5 + n1[1] * .5)
    torso = part([ball(*chest, 17 * sx, 17 * sy, "skin", .05), limb([(*n0, 9), (*mid, 6), (*n1, 6)], "skin", .05)] + [rect(*T(*q), 1, 1, "skin.2", mode="inside") for q in ((66, 52), (72, 60), (78, 56), (82, 64), (74, 48))], color="skin.0")
    front = [torso] + legs[1]
    front += [dotted([ball(*seat, 27 * sx, 21 * sy, "pearl", .12)], *seat, 27 * sx, 21 * sy, DOTS)]
    # a frill where it ends, above and at the leg
    front += [part([ell(*T(68 + i * 1.6, 55 + i * 5.4), 3, 3, "pearl.2") for i in range(6)], color="pearl.0")]
    front += [part([ell(*T(38 + i * 5.2, 89 - abs(i - 2) * .8), 3, 2.6, "pearl.1") for i in range(5)], color="pearl.0")]
    front += necklace(n0[0] * .35 + n1[0] * .65 + 2, n0[1] * .35 + n1[1] * .65, 1, 8.5)
    front += head(hx, hy, eye, beak, tip, pink=True, comb=comb, red=red)
    return dict(back=back, body=front, wing=[arm(T, 66, 60, *near)] + list(extra))


BARE_TAGS = [dict(name="freeze", times=[500, 90, 400, 90]), dict(name="shriek", times=[70, 70, 70, 70]), dict(name="cover", times=[120, 120]), dict(name="run", times=[60, 60, 60, 60]),
             dict(name="peek", times=[420, 160, 300, 160]), dict(name="wind", times=[90, 400], once=True), dict(name="throw", times=[70, 180], once=True), dict(name="pant", times=[170, 170]), dict(name="ouch", times=[120]),
             dict(name="pose", times=[140, 400], once=True), dict(name="faint", times=[130, 90, 80, 90], once=True), dict(name="lie", times=[400, 400]), dict(name="tucked", times=[420, 420]), dict(name="eye", times=[400]), dict(name="tiptoe", times=[70, 70, 70, 70])]


def lying(blanket=0, eye="shut", k=0):
    """On her back, very composed. blanket: 0 none, 1 up to the pearls."""
    T = Turn()
    ops = [part([limb([(60, 78, 9), (80, 80, 6), (92, 80, 6)], "skin", .05)], color="skin.0")]
    back = [part([limb([(24, 74, 5), (14, 66, 3)], "skin", -.05), limb([(14, 66, 2.2), (13, 60, 2)], "gold", 0), limb([(13, 60, 1.6), (8, 57, 1.5)], "gold", .1), limb([(13, 60, 1.6), (13, 54, 1.5)], "gold", .1), limb([(13, 60, 1.6), (18, 57, 1.5)], "gold", .1)], color="gold.0")]
    ops += [dotted([ball(42, 73, 25, 16, "pearl", .12)], 42, 73, 25, 16, DOTS)]
    ops += pearls([(84, 72), (82, 77), (82, 82), (85, 86)])
    ops += head(100, 78, eye, 0, -18, pink=True)
    if blanket:
        q = [(18, 87), (20, 68), (30, 57 - k), (44, 54 - k), (58, 58), (72, 68), (84, 74), (86, 88)]
        ops.append(quilt(q))
        near = [part([limb([(80, 76, 3), (88, 73, 2.6)], "skin", .1)], color="skin.0")]
    else: near = [part([limb([(70, 74, 4), (78, 64, 3), (90, 66, 3)], "skin", .05)], color="skin.0")]
    return dict(back=back if not blanket else [], body=ops, wing=near)


def quilt(q):
    s = [poly(q, "wool.1", curved=False)]
    xs = [p[0] for p in q]
    for i, x in enumerate(range(int(min(xs)) - 30, int(max(xs)) + 10, 10)):
        s.append(line(x, 92, x + 34, 48, "wool.2", mode="inside", size=2))
    for x in range(int(min(xs)) - 6, int(max(xs)) + 40, 10): s.append(line(x, 92, x - 34, 48, "wool.0", mode="inside"))
    for a, b in zip(q[1:-1], q[2:-1]): s.append(line(a[0], a[1] + 1, b[0], b[1] + 1, "wool.3", mode="inside", size=2))
    return part(s, color="wool.0")


def tiptoe(k):
    """A blanket with two pink legs under it that was never here."""
    b = [0, 2, 0, 2][k]
    f = [((74, 5), (52, 0)), ((66, 0), (58, 3)), ((58, 0), (68, 5)), ((56, 3), (66, 0))][k]
    ops = []
    for (x, u), hx in zip(f, (66, 52)): ops += [part([limb([(hx, 74, 4), (x, G - u - 7, 2.4)], "skin", 0), limb([(x, G - u - 7, 2), (x, G - u - 2, 1.8)], "gold", .05), limb([(x - 2, G - u - 1.6, 1.6), (x + 6, G - u - 1.5, 1.5)], "gold", .1)], color="gold.0")]
    q = [(24, 80 - b), (24, 60 - b), (34, 48 - b), (50, 44 - b), (64, 42 - b), (76, 32 - b), (88, 28 - b), (97, 36 - b), (98, 52 - b), (94, 68 - b), (92, 79 - b), (80, 76 - b), (66, 80 - b), (50, 76 - b), (38, 80 - b)]
    ops.append(quilt(q))
    ops += [ell(88, 44 - b, 7, 5, "void")] + [pix(83, 41 - b, [".ww..ww", "wwv.wwv", ".ww..ww"], {"w": "pearl.2", "v": "red.1"})]
    ops.append(part([poly([(92, 46 - b), (100, 49 - b), (92, 51 - b)], "gold.1")], color="gold.0"))
    return dict(back=[], body=ops, wing=[])


def make_bare(s):
    fr = []
    def add(p, air=()): fr.append((p, list(air)))
    stiff = dict(near=((56, 66), (48, 72)), far=((92, 58), (102, 60)))
    add(bare(**stiff)); add(bare(**stiff, eye="shut")); add(bare(**stiff, hd=(0, -1))); add(bare(**stiff, eye="shut", hd=(0, -1)))
    for k in range(4): add(bare(rot=-4, hd=((k % 2) * 2 - 1, -3 + k % 2), eye="squeeze", beak=8, tip=-24, near=((60, 40 + k % 2 * 3), (66, 22 + k % 2 * 4)), far=((98, 40), (110, 24 + k % 2 * 4)), red=True, up=13, comb=k % 2 * 2 - 1))
    # cover: one hand for the front, one for the back, and it is not enough
    for k in range(2): add(bare(rot=5, sy=.96, up=9, eye="wide", feet=((68, 0), (60, 0)), near=((44, 58), (32, 72)), far=((92, 66), (80, 76)), hd=(-2, 3), beak=2 + k, dx=k, red=True))
    run = [((90, 5), (36, 9)), ((72, 0), (54, 5)), ((44, 10), (84, 4)), ((58, 5), (70, 0))]
    for k in range(4): add(bare(rot=9, up=13 + (k % 2) * 3, eye="squeeze" if k == 1 else "wide", beak=6, feet=run[k], near=((74, 44 + k % 2 * 4), (82 + k % 2 * 4, 24 + k % 2 * 5)), far=((104, 42), (112, 24 + (k + 1) % 2 * 5)), hd=(2, 2), comb=3))
    # peek: small. smaller.
    lo = dict(up=3, sy=.9, feet=((74, 0), (56, 0)), near=((72, 66), (82, 62)), far=((96, 66), (98, 58)))
    add(bare(**lo, hd=(-2, 6), eye="slit")); add(bare(**lo, hd=(-2, 3), eye="wide")); add(bare(**lo, hd=(-4, 7), eye="slit")); add(bare(**lo, hd=(0, 4), eye="wide"))
    add(bare(rot=-4, up=10, eye="cross", near=((50, 46), (40, 32)))); add(bare(rot=-9, up=10, eye="cross", near=((48, 42), (36, 26)), beak=2, comb=-1))
    add(bare(rot=8, up=11, eye="cross", beak=6, near=((82, 54), (100, 58)), comb=2)); add(bare(rot=5, up=11, eye="cross", beak=4, near=((78, 66), (90, 76)), comb=1))
    for k in range(2): add(bare(rot=12, up=6 + k, eye="shut", beak=5, tip=22, feet=((78, 0), (50, 0)), near=((66, 74), (70, 82)), far=((92, 76), (82, 82)), hd=(3, 6 - k), red=True))
    add(bare(rot=-10, up=12, eye="squeeze", beak=7, tip=-20, near=((54, 44), (50, 30)), far=((100, 48), (110, 36)), feet=((82, 5), (52, 0)), comb=-3))
    # the end: with dignity
    add(bare(up=13, eye="shut", hd=(0, -3), near=((78, 54), (84, 40)), far=((90, 68), (84, 76)))); add(bare(rot=-3, up=13, eye="shut", hd=(-1, -3), tip=-14, near=((80, 46), (84, 27)), far=((92, 68), (86, 78)), beak=2))
    add(bare(rot=-8, up=13, eye="shut", tip=-18, near=((74, 44), (76, 26)), feet=((76, 1), (56, 0)))); add(bare(rot=-20, up=12, eye="shut", tip=-20, near=((66, 44), (66, 26)), feet=((84, 6), (66, 0)), dx=6))
    add(lying(0, "squeeze"), puffs((8, 84, 6), (117, 88, 3))); add(lying(0, "shut"))
    add(lying(0, "shut")); add(lying(0, "shut"))
    add(lying(1, "shut")); add(lying(1, "shut", 1)); add(lying(1, "cross"))
    for k in range(4): add(tiptoe(k))
    write(s, "henbare", W, H, BARE, BARE_TAGS, fr, ["back", "body", "wing"], room=(14, 14))


# ---- the small ones and the things

CHICK = {"down": ["#7A4418", "#D08C20", "#FFD038", "#FFF49C"], "gold": ["#8A3018", "#F07828"], "void": "#1C1018", "white": "#FFFFFF", "wool": BARE["wool"]}


def chick(b=0, step=0, beak=0, eye="o", flap=0, dx=0):
    x, y = 10 + dx, 17
    ops = [part([line(x - 2, y - 3, x - 2 + step, y, "gold.1"), line(x + 2, y - 3, x + 2 - step, y, "gold.1")], color="gold.0")]
    o = [ball(x - 1, y - 6 - b, 5.6, 4.6, "down", .08), ball(x + 2, y - 10.5 - b, 4.4, 4, "down", .15)]
    ops.append(part(o, color="down.0"))
    ops.append(part([poly([(x + 5, y - 11 - b - beak * .6), (x + 9, y - 9.6 - b), (x + 5, y - 8.4 - b + beak)], "gold.1")], color="gold.0"))
    if eye == "o": ops.append(pix(x + 2, y - 12 - b, ["wv", "vv"], {"v": "void", "w": "white"}))
    elif eye == "x": ops.append(pix(x + 1, y - 12 - b, ["v.v", ".v.", "v.v"], {"v": "void"}))
    else: ops.append(pix(x + 1, y - 11 - b, ["vvv"], {"v": "void"}))
    ops.append(part([limb([(x - 3, y - 7 - b, 2.4), (x - 6, y - 6 - b - flap, 1.6)], "down", -.12)], color="down.0"))
    return dict(a=ops)


def make_chick(s):
    tags = [dict(name="stand", times=[500, 120]), dict(name="walk", times=[80, 80, 80, 80]), dict(name="peep", times=[90, 90]), dict(name="tumble", times=[90, 90, 90, 90]), dict(name="sit", times=[600, 140])]
    fr = [chick(), chick(eye="-"), chick(1, 2), chick(0, 0), chick(1, -2), chick(0, 0), chick(1, 0, 2, flap=3), chick(2, 0, 2, flap=5)]
    for k in range(4): fr.append(chick([2, 4, 4, 2][k], [3, -3, 3, -3][k], 2, "x", [5, 0, 5, 0][k]))
    fr += [dict(a=[part([ball(9, 13, 6.4, 4.6, "down", .08), ball(12, 8.6, 4.4, 4, "down", .15)], color="down.0"), part([poly([(15, 8), (19, 9.4), (15, 10.6)], "gold.1")], color="gold.0"), pix(12, 7, ["wv", "vv"], {"v": "void", "w": "white"})]),
           dict(a=[part([ball(9, 13, 6.4, 4.6, "down", .08), ball(12, 8.6, 4.4, 4, "down", .15)], color="down.0"), part([poly([(15, 8), (19, 9.4), (15, 10.6)], "gold.1")], color="gold.0"), pix(12, 8, ["vvv"], {"v": "void"})])]
    write(s, "henchick", 22, 20, CHICK, tags, [(f, []) for f in fr], ["a"], room=(2, 5))


EGG = {"shell": ["#6C5078", "#B090A0", "#E8D0B8", "#FFF4DC", "#FFFFFF"], "yolk": ["#B05810", "#F0A020", "#FFE060"], "void": "#2C1830", "down": CHICK["down"]}


def make_egg(s):
    tags = [dict(name="roll", times=[60] * 8), dict(name="rest", times=[300, 90, 90]), dict(name="crack", times=[140, 140, 140, 140]), dict(name="splat", times=[60, 80, 500], once=True), dict(name="shells", times=[1000])]
    def egg(rot, spot=True, cx=10, cy=11):
        o = [ball(cx, cy, 8.4, 6.8, "shell", .1, rot=rot)]
        for a, r in ((20, 4.5), (150, 5), (265, 3.4)):
            p = pol(cx, cy, r, a + rot)
            if spot: o.append(ell(*p, 1.3, 1.1, "shell.1", mode="inside"))
        return [part(o, color="shell.0"), rect(cx - 4, cy - 4, 2, 2, "shell.4")]
    fr = [dict(a=egg(k * 45)) for k in range(8)]
    fr += [dict(a=egg(90)), dict(a=egg(80)), dict(a=egg(100))]
    zig = [(3, 10), (6, 12), (8, 9), (11, 12), (13, 9), (17, 11)]
    for k in range(4):
        o = egg([82, 98, 84, 96][k])
        for a, b in list(zip(zig, zig[1:]))[:2 + k]: o.append(line(*a, *b, "void"))
        if k == 3: o.append(ell(10, 8, 2, 1.4, "void")); o.append(rect(10, 7, 1, 1, "down.3"))
        fr.append(dict(a=o))
    fr += [dict(a=[part([ell(10, 13, 6, 3, "shell.4"), ell(10, 12, 3, 2, "yolk.1")], color="shell.1")]), dict(a=[part([ell(10, 14, 8, 3.5, "shell.4"), ell(3, 13, 2, 1.4, "shell.4"), ell(10, 13, 3.6, 2.4, "yolk.1"), rect(9, 12, 2, 1, "yolk.2")], color="shell.1")]),
           dict(a=[part([ell(10, 14, 8.6, 3.6, "shell.4"), ell(10, 14, 3.8, 2.2, "yolk.1"), rect(8, 13, 2, 1, "yolk.2")], color="shell.1")])]
    fr += [dict(a=[part([poly([(2, 13), (4, 10), (6, 12), (8, 10), (9, 13), (7, 16), (4, 16)], "shell.3")], color="shell.0"), part([poly([(12, 12), (14, 14), (16, 11), (18, 13), (17, 16), (13, 16)], "shell.2")], color="shell.0")])]
    write(s, "henegg", 20, 20, EGG, tags, [(f, []) for f in fr], ["a"], room=(2, 2), below=2)


def make_feather(s):
    """One that flies (drawn for 8 ways), and one that sails down."""
    tags = [dict(name="dart", times=[100] * 8), dict(name="cream", times=[100] * 4), dict(name="sail", times=[120] * 4)]
    def f(deg, ramp, long=8, wide=2.6):
        c = (9, 9)
        a, b = pol(*c, long, deg), pol(*c, -long, deg)
        m = pol(*c, 1.5, deg)
        o = [limb([(*pol(*c, long - 1, deg), .9), (*m, wide), (*pol(*c, 3 - long, deg), wide * .8)], ramp, .12), line(*pol(*c, long - 2, deg), *pol(*c, 1 - long, deg), f"{ramp}.{1 if ramp == 'rust' else 0}", mode="inside")]
        return part(o + [line(*pol(*c, 2 - long, deg), *b, "cream.3")], color="rust.0")
    fr = [dict(a=[f(k * 45, "rust")]) for k in range(8)] + [dict(a=[f(d, "cream")]) for d in (20, 65, 110, 155)] + [dict(a=[f(d, "rust", 7, 3)]) for d in (-20, 0, 20, 0)]
    write(s, "henfeather", 18, 18, HEN, tags, [(x, []) for x in fr], ["a"], room=(2, 2), below=2)


THINGS = {"green": ["#12302C", "#246040", "#4C9C48", "#A4D45C"], "pot": ["#5C2028", "#A84C30", "#DC8448", "#F8C078"], "brass": ["#5A3414", "#B87C28", "#F4CC5C"], "shade": ["#A05070", "#E89098", "#FFD4B4", "#FFF4DC"], "rose": ["#701C48", "#C43C68", "#FF8898"], "white": ["#807CA8", "#D8D8EC", "#FFFFFF"], "void": "#1C1020"}


def make_covers(s):
    """What she hides behind. None of it is big enough."""
    tags = [dict(name="plant", times=[300, 300]), dict(name="lamp", times=[300, 300]), dict(name="parasol", times=[300, 300])]
    X, Y = 24, 53
    def plant(k):
        o = []
        for i, (d, l) in enumerate(((-160, 17), (-20, 17), (-135, 22), (-48, 22), (-112, 25), (-72, 26), (-92, 28))):
            d += k * (1 if i % 2 else -1) * 1.5
            a, b, c = (X, Y - 15), pol(X, Y - 15, l * .6, d - 6), pol(X, Y - 15, l, d + (10 if d > -90 else -10))
            o.append(part([limb([(*a, 1.6), (*b, 3.6), (*c, 1.2)], "green", .04 * (i - 3)), curve([a, b, c], "green.1", mode="inside")], color="green.0"))
        o += [part([poly([(X - 10, Y - 15), (X + 10, Y - 15), (X + 7, Y), (X - 7, Y)], "pot.1"), poly([(X - 8, Y - 14), (X - 2, Y - 14), (X - 3, Y), (X - 6, Y)], "pot.2", mode="inside"), rect(X + 5, Y - 14, 5, 14, "pot.0", mode="inside")], color="pot.0"), part([rect(X - 11, Y - 18, 23, 5, "pot.2"), rect(X - 11, Y - 18, 12, 2, "pot.3")], color="pot.0")]
        return dict(a=o)
    def lamp(k):
        return dict(a=[part([rect(X - 1, 18, 3, Y - 20, "brass.1"), rect(X - 1, 18, 1, Y - 20, "brass.2")], color="brass.0"), part([ball(X, Y - 2, 9, 3, "brass", .1)], color="brass.0"),
                       part([poly([(X - 7, 4), (X + 7, 4), (X + 13, 20), (X - 13, 20)], "shade.2"), poly([(X - 6, 4), (X, 4), (X - 2, 20), (X - 11, 20)], "shade.3", mode="inside"), poly([(X + 4, 4), (X + 7, 4), (X + 13, 20), (X + 8, 20)], "shade.1", mode="inside")] + [ell(X - 12 + i * 4.8, 21, 2, 2, "shade.1") for i in range(6)], color="shade.0"),
                       line(X + 9, 22, X + 9, 30 + k, "brass.0"), rect(X + 8, 30 + k, 3, 3, "brass.2")])
    def parasol(k):
        o = [part([line(X, 20, X, Y - 1, "brass.1", size=2)], color="brass.0"), part([ell(X, Y - 1, 5, 2, "brass.1")], color="brass.0")]
        c = [ball(X, 26, 20, 19, "rose", .1)] + [poly([(X, 6), (X + a, 28), (X + b, 28)], "white.2" if a < 6 else "white.1", mode="inside") for a, b in ((-13, -6), (2, 8), (14, 20))]
        c += [ell(X - 16 + i * 8, 28.5, 4.6, 4, "none", mode="erase") for i in range(5)] + [rect(0, 30, 48, 24, "none", mode="erase")]
        o += [part(c, color="rose.0"), part([ball(X, 6, 2, 2, "brass")], color="brass.0")]
        return dict(a=o)
    write(s, "hencover", 48, 56, THINGS, tags, [(f(k), []) for f in (plant, lamp, parasol) for k in range(2)], ["a"])


def make_throws(s):
    """Whatever a lady has at hand."""
    tags = [dict(name=n, times=[70] * 4) for n in ("slipper", "teapot", "brush", "curler")]
    C = (10, 10)
    def P(r):
        a = math.radians(r)
        return lambda x, y: (C[0] + x * math.cos(a) - y * math.sin(a), C[1] + x * math.sin(a) + y * math.cos(a))
    fr = []
    for k in range(4):
        p = P(k * 90)
        fr.append(dict(a=[part([poly([p(-9, 5), p(-9, 2), p(-2, 1), p(1, -4), p(6, -4), p(9, 1), p(9, 5)], "rose.1"), poly([p(1, -4), p(6, -4), p(8, 0), p(0, 0)], "rose.2", mode="inside"), line(*p(-9, 4.5), *p(9, 4.5), "rose.0", size=2, mode="inside")], color="rose.0"), part([ell(*p(4, -4), 2.6, 2.6, "white.2")], color="white.0")]))
    for k in range(4):
        p = P(k * 90)
        fr.append(dict(a=[part([limb([(*p(-4, 0), 1.2), (*p(-8, -2), 1.2), (*p(-7, 3), 1.2), (*p(-3, 3), 1.2)], "white", -.1), limb([(*p(4, 2), 1.6), (*p(8, -3), 1.2)], "white", .05)], color="white.0"), part([ball(*C, 6, 5.4, "white", .1), ell(*p(1, 1), 2, 2, "rose.1", mode="inside")], color="white.0"), part([ell(*p(0, -6), 1.6, 1.6, "rose.2")], color="rose.0")]))
    for k in range(4):
        p = P(k * 90)
        fr.append(dict(a=[part([limb([(*p(-8, 0), 1.4), (*p(0, 0), 1.6)], "pot", .1), limb([(*p(2, -1), 3), (*p(6, -1), 3)], "pot", .05)], color="pot.0"), line(*p(1, 4), *p(8, 4), "white.2", size=2)]))
    for k in range(4):
        p = P(k * 90)
        fr.append(dict(a=[part([limb([(*p(-5, 0), 3.4), (*p(5, 0), 3.4)], "green", .1)] + [line(*p(x, -3), *p(x, 3), "green.1", mode="inside") for x in (-4, 0, 4)], color="green.0"), part([line(*p(-7, 0), *p(7, 0), "rose.2")], color="rose.0")]))
    write(s, "henthrow", 20, 20, THINGS, tags, [(f, []) for f in fr], ["a"], room=(2, 2), below=2)


def make_marks(s):
    """On the floor: the way an egg will take, and the place where the beak or all of her comes down."""
    ramps = {"m": ["#7A2020", "#F06030", "#FFD060"], "h": ["#103018", "#48C850", "#C8F890"]}
    tags = [dict(name="way", times=[100]), dict(name="ring", times=[90, 90]), dict(name="calm", times=[100]), dict(name="here", times=[100])]
    fr = [dict(a=[part([ball(12, 12, 4, 3, "m", .3)], color="m.0")])]
    for k in range(2): fr.append(dict(a=[dict(op="ellipse", cx=12, cy=12, rx=10 - k, ry=7 - k, color="m.2", fill=False), dict(op="ellipse", cx=12, cy=12, rx=8 - k, ry=5.4 - k, color="m.1", fill=False), line(9, 12, 15, 12, "m.2"), line(12, 10, 12, 14, "m.2")]))
    fr.append(dict(a=[ell(12, 12, 2, 1.5, "m.2")]))
    fr.append(dict(a=[part([poly([(7, 8), (17, 8), (12, 15)], "h.1"), line(8, 9, 12, 9, "h.2")], color="h.0")]))
    write(s, "henmark", 24, 24, ramps, tags, [(f, []) for f in fr], ["a"], dark=None)


def make_blanket(s):
    """Hers, carried in by the chicks: only the cloth, they run under it."""
    tags = [dict(name="carried", times=[90, 90, 90, 90])]
    fr = []
    for k in range(4):
        b = [0, 1, 2, 1]
        q = [(6, 10 + b[k]), (18, 7 + b[(k + 1) % 4]), (32, 8 + b[(k + 2) % 4]), (46, 7 + b[(k + 3) % 4]), (59, 10 + b[k]), (57, 20), (44, 18 + b[k]), (30, 20), (18, 18 + b[k]), (8, 20)]
        s_ = [poly(q, "wool.1")] + [line(x, 24, x + 18, 4, "wool.2", mode="inside", size=2) for x in range(-14, 64, 9)] + [line(x, 24, x - 18, 4, "wool.0", mode="inside") for x in range(4, 84, 9)] + [line(a[0], a[1] + 1, c[0], c[1] + 1, "wool.3", mode="inside") for a, c in zip(q[:4], q[1:5])]
        fr.append(dict(a=[part(s_, color="wool.0")]))
    write(s, "henblanket", 66, 26, CHICK, tags, [(f, []) for f in fr], ["a"])


def write(s, name, w, h, ramps, tags, frames, layers, dark="void", room=(0, 0), below=0):
    """room: so much more canvas to the left and the right, and above; below: under it."""
    aside, above = room
    if aside or above:
        def moved(ops): return [shifted(o, aside, above) for o in ops]
        frames = [({k: moved(v) for k, v in p.items()}, moved(air)) for p, air in frames]
        w, h = w + 2 * aside, h + above + below
    assert len(frames) == sum(len(t["times"]) for t in tags), (name, len(frames), sum(len(t["times"]) for t in tags))
    try: s("sprite_delete", name=name, quiet=True)
    except ToolError: pass
    s("sprite_create", name=name, width=w, height=h, ramps=ramps, layers=["line"] + layers + ["air"], tags=tags, quiet=True)
    cels = []
    for n, (p, air) in enumerate(frames):
        cels += [cel(n, l, p.get(l, [])) for l in layers] + [cel(n, "air", air)]
        if dark: cels.append(cel(n, "line", [outline(dark, around="all", skip=["air"])]))
    for k in range(0, len(cels), 60): s("sprite_draw", name=name, cels=cels[k:k + 60], quiet=True)
    s("sprite_info", name=name)


ALL = dict(hen=make_hen, henbare=make_bare, henchick=make_chick, henegg=make_egg, henfeather=make_feather, hencover=make_covers, henthrow=make_throws, henmark=make_marks, henblanket=make_blanket)

if __name__ == "__main__":
    with Server(sys.argv[2], "--config", sys.argv[3]) as s:
        try: s("project_open", folder="Hen", quiet=True)
        except ToolError: s("project_create", folder="Hen", id="hen_art", title="Mother Cluck", author="Crono", description="Her drawings.")
        for name in sys.argv[4:] or ALL: ALL[name](s)
