"""Draws the Cleaning Staff (floor 30) through the GD Editor MCP and puts the files into Content/Art:
    python tools/art/vacuum.py CLIENT_FOLDER SERVER.exe CONFIG.json ART_ROOT PREVIEW_FOLDER [sprite ...]
CLIENT_FOLDER holds gde.py, ART_ROOT is the config's root. All of it is drawn here from nothing."""
import math, os, shutil, sys

HERE = os.path.dirname(os.path.abspath(__file__))
RAMPS = {
    "bag": ["#3A0F2E", "#701A3E", "#AA2C42", "#DA5540", "#F49A5C"],
    "steel": ["#1C2040", "#3E4C74", "#6E88AA", "#A8C6D4", "#F0FAF4"],
    "brass": ["#5A3018", "#B87C28", "#F6D05A"],
    "lamp": ["#F0B040", "#FFE88C", "#FFFFE8"],
    "brush": ["#2C1820", "#6A4030", "#A87848"],
    "dust": ["#5C5870", "#948EA2", "#D2CCD0"],
    "pink": "#F07890",
    "void": "#0C0A18",
}


# ---- shorthand for the server's drawing operations
def ball(cx, cy, rx, ry, ramp, bias=0, **k): return dict(op="ball", cx=cx, cy=cy, rx=rx, ry=ry, ramp=ramp, bias=bias, **k)
def ell(cx, cy, rx, ry, color, **k): return dict(op="ellipse", cx=cx, cy=cy, rx=rx, ry=ry, color=color, **k)
def limb(points, ramp, bias=0, **k): return dict(op="limb", points=[list(p) for p in points], ramp=ramp, bias=bias, **k)
def poly(points, color, **k): return dict(op="poly", points=[list(p) for p in points], color=color, **k)
def band(points, ramp, a, b, stops, **k): return dict(op="poly", points=[list(p) for p in points], ramp=ramp, **{"from": list(a)}, to=list(b), stops=stops, **k)
def line(x0, y0, x1, y1, color, **k): return dict(op="line", x0=x0, y0=y0, x1=x1, y1=y1, color=color, **k)
def curve(points, color, size=1, **k): return dict(op="curve", points=[list(p) for p in points], color=color, size=size, **k)
def rect(x, y, w, h, color, **k): return dict(op="rect", x=x, y=y, w=w, h=h, color=color, **k)
def px(x, y, rows, key, **k): return dict(op="pixels", x=x, y=y, rows=rows, key=key, **k)
def outline(color="auto", **k): return dict(op="outline", color=color, **k)
def part(ops, color="auto", **k): return dict(op="group", ops=ops + [outline(color)], **k)
def cel(frame, layer, ops): return dict(frame=frame, layer=layer, clear=True, ops=ops)


# ---- he himself
W, H, CX, FLOOR = 108, 104, 54, 101
BODY_TAGS = [
    dict(name="idle", times=[200, 160, 200, 160]), dict(name="roll", times=[110, 110, 110, 110]),
    dict(name="warn", times=[120, 160, 400], once=True), dict(name="suck", times=[70, 70, 70, 70]),
    dict(name="gulp", times=[90, 110, 110], once=True), dict(name="clog", times=[90, 90, 90, 90]),
    dict(name="cough", times=[140, 120, 80, 200], once=True), dict(name="soft", times=[190, 170, 190, 170]),
    dict(name="hurt", times=[70, 90, 130], once=True), dict(name="full", times=[300, 260]), dict(name="blow", times=[60, 60, 60, 60]),
    dict(name="rage", times=[60, 60, 60, 60]), dict(name="taut", times=[60, 60]),
    dict(name="off", times=[90, 130, 160, 900], once=True), dict(name="shy", times=[260, 200]),
    dict(name="burst", times=[260, 180, 160, 130, 110, 90, 80, 70], once=True),
]


def eyes(x, y, state, look=0):
    """Two eyes behind the glass of a headlamp. x, y: the glass's middle."""
    o = []
    for s in (-1, 1):
        ex = x + s * 5
        if state == "x":
            o += [line(ex - 2, y - 2, ex + 2, y + 2, "void", size=1.5), line(ex + 2, y - 2, ex - 2, y + 2, "void", size=1.5)]
        elif state == "shut":
            o += [curve([(ex - 3, y), (ex, y + 2), (ex + 3, y)], "void", 1.5)]
        elif state == "squeeze":
            o += [line(ex - s * -3, y - 3, ex - s * 2, y, "void", size=1.5), line(ex - s * -3, y + 3, ex - s * 2, y, "void", size=1.5)]
        elif state == "off":
            o += [line(ex - 3, y + 1, ex + 2, y + 1, "steel.0", size=1.5)]
        elif state == "swirl":
            o += [ell(ex, y, 3.6, 3.8, "void"), ell(ex, y, 2.3, 2.5, "lamp.2"), rect(round(ex) - 1, round(y) - 1, 2, 2, "void")]
        else:
            big = state == "wide"
            o += [ell(ex, y, 4.2 if big else 4, 5 if big else 4.6, "void"), ell(ex, y, 3.2 if big else 3, 4 if big else 3.6, "lamp.2")]
            o += [rect(round(ex + look) - 1, round(y) - 1, 2, 2, "void")] if big else [rect(round(ex + look) - 1, round(y), 2, 3, "void"), rect(round(ex + look) - 1, round(y), 1, 1, "steel.3")]
    if state in ("proud", "angry"):      # the lids: heavy and from above, or drawn together
        for s in (-1, 1):
            a, b = (x + s * 1, x + s * 10)
            ya, yb = (y - 1, y - 4) if state == "angry" else (y - 2, y - 2)
            o += [poly([(a, y - 8), (b, y - 8), (b, yb), (a, ya)], "steel.2"), line(a, ya, b, yb, "void", size=1.5)]
    return o


def head(x, y, eye, look=0, lit=1, mouth=0, blow=0, blush=False, hot=False):
    """A headlamp with a brush for a moustache. y: its middle."""
    glass = {0: ["steel.1", "steel.1", "steel.2"], 1: ["lamp.0", "lamp.1", "lamp.2"], 2: ["lamp.1", "lamp.2", "lamp.2"]}[lit]
    if hot: glass = ["bag.3", "bag.4", "lamp.1"]
    shell = part([limb([(x - 13, y - 1, 3.2), (x - 18, y - 1, 2.2)], "brass"), limb([(x + 13, y - 1, 3.2), (x + 18, y - 1, 2.2)], "brass", -.1),   # the screws that hold him: ears
                  ball(x, y, 16, 13.5, "steel", .05), ell(x, y + .5, 13, 10, "brass.0"), ell(x - .5, y, 12.5, 9.5, "brass.2"), ell(x, y + .5, 12, 9.2, "brass.1"),
                  ell(x, y + .5, 11, 8.4, glass[0]), ell(x - .5, y, 10, 7.4, glass[1]), ell(x - 3, y - 2.5, 5, 3, glass[2])], color="steel.0")
    o = [shell]
    face = eyes(x, y - 1, eye, look)
    if blush: face += [ell(x - 7.5, y + 4, 2.5, 1.5, "pink"), ell(x + 7.5, y + 4, 2.5, 1.5, "pink")]
    o += face
    # the peak of a cap, as a porter has it
    o.append(part([band([(x - 12, y - 10), (x - 9, y - 16), (x + 9, y - 16), (x + 12, y - 10)], "bag", (x - 10, y - 16), (x + 10, y - 9), [4, 3, 2, 1]), rect(x - 12, y - 11, 24, 2, "brass.1"), rect(x - 12, y - 11, 12, 1, "brass.2"), rect(x - 1, y - 15, 3, 3, "brass.2")], color="bag.0"))
    if mouth: o.append(part([ell(x, y + 14.5 + mouth / 2, 4 + mouth * .5, 1.5 + mouth, "void"), ell(x, y + 15.5 + mouth, 2.5, 1.2 + mouth * .2, "bag.3", mode="inside")], color="steel.0"))
    m = []                                                                    # the moustache
    for s in (-1, 1):
        up = blow * 4
        m.append(limb([(x + s * 1.5, y + 8.5, 2.6), (x + s * 7, y + 10, 3.8), (x + s * 13, y + 9.5 - up * .5, 3), (x + s * 18, y + 5.5 - up, 1.7), (x + s * 19.5, y + 2.5 - up, 1.1)], "brush", .02 if s < 0 else -.1))
        m += [line(x + s * k, y + 11, x + s * (k + .8), y + 14.5 - k * .14 - up * k / 26, "brush.1" if k % 4 else "brush.2", size=1.2) for k in range(3, 13, 2)]
        m += [line(x + s * k, y + 9, x + s * (k + 1), y + 12 - up * k / 30, "brush.0", mode="inside") for k in (4, 8, 12)]
    o.append(part(m, color="brush.0"))
    return o


def bag(x, y, rx, ry, lumps=(), limp=0, patch=True):
    """A cloth bag, its middle at x, y. limp 1: hangs in folds."""
    if limp:
        w = rx
        shape = [(x - 6, y - ry), (x + 6, y - ry), (x + w * .75, y - ry * .3), (x + w, y + ry * .55), (x + w * .8, y + ry), (x - w * .8, y + ry), (x - w, y + ry * .55), (x - w * .75, y - ry * .3)]
        o = [band(shape, "bag", (x - w, y - ry), (x + w * .8, y + ry), [4, 3, 3, 2, 2, 1], curved=True)]
        for k in (-.6, -.2, .3, .65):
            o.append(curve([(x + k * 8, y - ry + 3), (x + k * w * .8, y), (x + k * w * 1.15, y + ry - 2)], "bag.1", 1.5, mode="inside"))
        for k in (-.4, .1, .5):
            o.append(curve([(x + k * 8, y - ry + 5), (x + k * w * .9, y + 2), (x + k * w * 1.1, y + ry - 3)], "bag.4" if k < 0 else "bag.3", 1, mode="inside"))
    else:
        o = [ball(x, y, rx, ry, "bag", .05), ball(x, y + ry * .3, rx * 1.0, ry * .78, "bag", .02)]
        o += [ball(x + a * rx, y + b * ry, r, r, "bag", .08) for a, b, r in lumps]
        for k in (-.78, -.4, .4, .78):                                        # stripes that go round the belly
            o.append(curve([(x + k * rx * .42, y - ry + 1), (x + k * rx * 1.0, y - ry * .1), (x + k * rx * .8, y + ry - 1)], "brass.2" if k < 0 else "brass.1", 1.6, mode="inside"))
    o.append(curve([(x, y - ry), (x + (0 if not limp else 1.5), y), (x, y + ry)], "steel.1", 2.5, mode="inside"))          # the zip
    o += [rect(x - 1, y - ry + 3 + k * 4, 2, 2, "steel.3", mode="inside") for k in range(int(ry * 2 / 4))]
    if patch:
        bx, by = round(x - rx * .56), round(y + ry * .22)
        o += [rect(bx - 4, by - 4, 9, 8, "steel.1", mode="inside"), rect(bx - 3, by - 3, 7, 6, "steel.2", mode="inside"), line(bx - 3, by - 3, bx + 3, by - 3, "steel.3", mode="inside"), line(bx, by - 2, bx, by + 2, "steel.1", mode="inside")]
    return [part(o, color="bag.0")]


def base(x, y, spin=0, needle=-1, sag=0):
    """The cast iron foot on its four wheels, with the dial. y: the floor."""
    o = []
    for s in (-1, 1):
        wx = x + s * 31
        a = spin * math.pi / 8
        o.append(part([ell(wx, y - 9, 9, 9, "steel.0"), ell(wx - .5, y - 9.5, 7.6, 7.6, "steel.1"), ball(wx, y - 9, 4.6, 4.6, "brass", .1)] +
                      [rect(round(wx + 6.3 * math.cos(a + k * math.pi / 2)) - 1, round(y - 9 + 6.3 * math.sin(a + k * math.pi / 2)) - 1, 2, 2, "steel.3") for k in range(4)], color="void"))
    o.append(part([band([(x - 21, y - 22 + sag), (x + 21, y - 22 + sag), (x + 30, y - 13), (x + 32, y - 3), (x - 32, y - 3), (x - 30, y - 13)], "steel", (x - 10, y - 22), (x + 8, y - 2), [4, 3, 3, 2, 2, 1])], color="steel.0"))
    o.append(part([rect(x - 33, y - 6, 66, 4, "brass.1"), rect(x - 33, y - 6, 66, 1, "brass.2"), rect(x - 33, y - 3, 66, 1, "brass.0")], color="void"))
    o += [line(x - 30 + k * 4, y - 1, x - 30 + k * 4 + (k + spin) % 2, y, "brush.2" if k % 2 else "brush.1", size=1.5) for k in range(16)]
    # the dial
    d = math.radians({-1: 215, 0: 270, 1: 325, 2: 20}[needle])
    dx = x + 18
    o.append(part([ell(dx, y - 13, 6, 5.5, "lamp.2"), rect(dx + 2, y - 17, 3, 3, "bag.3", mode="inside")], color="brass.0"))
    o.append(line(dx, y - 12, dx + 4.2 * math.cos(d), y - 12.5 + 4.2 * math.sin(d), "void", size=1.4))
    o += [rect(x - 24 + k * 4, y - 11, 2, 3, "steel.0") for k in range(4)]
    return o


def handle(x, y, lean=0):
    """The bar behind his head with the grip on top."""
    return [part([limb([(x, y + 24, 2.4), (x + lean * .5, y + 6, 2.4)], "steel", -.1), curve([(x + lean - 7, y + 5), (x + lean - 8, y), (x + lean - 3, y - 3), (x + lean + 3, y - 3), (x + lean + 8, y), (x + lean + 7, y + 5), (x + lean - 7, y + 5)], "brush.1", 3.4), curve([(x + lean - 8, y + 1), (x + lean - 3, y - 4), (x + lean + 3, y - 4)], "brush.2", 1.2, mode="inside")], color="brush.0")]


def stink(x, y, n):
    """Small puffs that come out of the seams."""
    return [part([ball(x + a, y + b, r, r * .8, "dust", .1)], color="dust.0") for a, b, r in n]


def pose(eye="proud", look=0, rx=23, ry=20, by=0, hx=0, hy=0, spin=0, needle=-1, lit=1, mouth=0, blow=0, blush=False, hot=False, limp=0, lumps=(), lean=0, x=CX, air=(), sag=0):
    foot = FLOOR
    mid = foot - 21 - ry + 3 + by + sag
    top = mid - ry
    hyy = top - 9 + hy
    neck = part([band([(x - 7 + hx * .5, top - 2), (x + 7 + hx * .5, top - 2), (x + 8, top + 3), (x - 8, top + 3)], "brass", (x - 7, top), (x + 7, top), [2, 1, 1, 0])], color="brass.0")
    return dict(back=handle(x + hx, hyy - 22, lean), base=base(x, foot, spin, needle, sag), bag=bag(x, mid, rx, ry, lumps, limp), head=[neck] + head(x + hx, hyy, eye, look, lit, mouth, blow, blush, hot), air=list(air))


def body(s):
    s("sprite_create", name="vacuum_body", width=W, height=H, ramps=RAMPS, layers=["line", "back", "base", "bag", "head", "air"], tags=BODY_TAGS, quiet=True)
    s("sprite_frames", name="vacuum_body", foot=[CX, FLOOR + 1], quiet=True)
    cels, n = [], [0]

    def frame(**k):
        p = pose(**k)
        for l in ("back", "base", "bag", "head", "air"): cels.append(cel(n[0], l, p[l]))
        cels.append(cel(n[0], "line", [outline("void", around="all", skip=["air"])]))
        n[0] += 1

    # idle: the belly breathes, the head rides on it
    frame(rx=22, ry=18); frame(rx=23, ry=18.5, look=1); frame(rx=24, ry=19, look=1); frame(rx=23, ry=18.5)
    # roll: chin up, the wheels do the work
    for i in range(4): frame(rx=23, ry=18.5, spin=i, hx=[1, 0, -1, 0][i], hy=[0, -1, 0, -1][i], by=[0, -1, 0, -1][i], blow=.25 * (i % 2))
    # the breath before: out, small; then the lamp goes bright
    frame(rx=21, ry=16, eye="shut", hy=2); frame(rx=20, ry=15, eye="shut", hy=2, blow=.3); frame(rx=20, ry=16, eye="angry", hy=-1, lit=2, hx=1)
    # suck: the belly pumps
    for i in range(4): frame(rx=[23, 25, 26, 24][i], ry=[18, 18.5, 19, 18.5][i], eye="angry", lit=2, hx=[1, 2, 1, 2][i], hy=[0, 0, -1, 0][i], look=1, blow=[-.5, -.2, -.5, -.3][i])
    # gulp: something came through the hose
    frame(rx=24, ry=18, eye="wide", hy=-2); frame(rx=27, ry=20, eye="shut", lumps=[(.6, -.1, 10)]); frame(rx=25, ry=19, eye="shut", lumps=[(0, .4, 10)], blow=.4)
    # clog: a bucket has no business in there
    for i in range(4): frame(rx=[29, 31, 30, 31][i], ry=[20, 21, 22, 21][i], eye="wide", hot=True, hx=[-1, 1, -1, 1][i], hy=[0, -1, 0, -1][i], look=[-1, 1, 1, -1][i], lumps=[(.55, -.45, 11), (-.55, .1, 11)], blow=.8,
        air=stink(CX, 44, [(-34, 3 - i, 2.5), (33, -2 - i, 3)]))
    # cough: back, back, out
    frame(rx=31, ry=21, eye="shut", hot=True, hx=-3, hy=-1, blow=.4); frame(rx=32, ry=21.5, eye="squeeze", hot=True, hx=-4, hy=-2, blow=.6); frame(rx=20, ry=15, eye="squeeze", hx=4, hy=3, mouth=5, blow=1); frame(rx=20, ry=15, eye="wide", hx=2, hy=2, mouth=3, blow=.5, limp=1)
    # soft: nothing in it, nothing under it
    for i in range(4): frame(rx=[27, 28, 28, 28][i], ry=[13, 12.5, 12, 12.5][i], eye="swirl", limp=1, hx=[-3, -1, 2, 0][i], hy=[2, 3, 2, 3][i], lit=1, mouth=2 + (i % 2), sag=1)
    # hurt
    dusty = [(-30, 4, 5), (30, 0, 6), (24, -14, 4)]
    frame(rx=30, ry=10, eye="x", limp=1, hx=-5, hy=0, mouth=3, sag=1, blow=1, air=stink(CX, 56, dusty)); frame(rx=25, ry=14, eye="x", limp=1, hx=4, hy=-1, sag=1, air=stink(CX, 50, [(-36, 0, 6), (37, -6, 6), (28, -22, 4)])); frame(rx=27, ry=13, eye="swirl", limp=1, hx=1, hy=2, sag=1, mouth=2)
    # full of the floor
    frame(rx=30, ry=21, eye="proud", hy=1, needle=0, lumps=[(.5, -.3, 12), (-.5, .2, 12)], blow=.3); frame(rx=31, ry=21.5, eye="proud", hy=0, needle=0, lumps=[(.5, -.3, 12), (-.5, .2, 12)], blow=.5)
    # blow: all of it the other way
    for i in range(4): frame(rx=[28, 26, 28, 25][i], ry=[20, 19, 20, 18.5][i], eye="squeeze", needle=0, lit=2, hx=[2, 3, 2, 3][i], hy=[0, 1, 0, 1][i], blow=[1.2, .7, 1.2, .8][i], lumps=[(.5, -.2, 11)])
    # setting MAX
    for i in range(4): frame(rx=[24, 25, 23, 25][i], ry=[18, 19, 18, 19][i], eye="angry", hot=True, needle=2, spin=i * 2, hx=[3, 1, 3, 2][i], hy=[-1, 0, 0, -1][i], blow=[1, .2, .9, .4][i], air=stink(CX, 40, [(-34 + i, -4 - i * 2, 2 + i * .5)]))
    # the cord is at its end
    frame(rx=24, ry=18, eye="wide", needle=2, hx=6, hy=1, lit=2, spin=1, blow=1, mouth=3); frame(rx=25, ry=18, eye="wide", needle=2, hx=5, hy=1, lit=2, spin=3, blow=.7, mouth=4)
    # no power: in the middle of a word
    frame(rx=24, ry=18, eye="wide", needle=2, lit=1, mouth=4, hx=1); frame(rx=25, ry=16, eye="proud", needle=2, lit=0, mouth=2, hy=1); frame(rx=27, ry=14, eye="off", needle=-1, lit=0, limp=1, hx=-2, hy=2, sag=1); frame(rx=28, ry=12, eye="off", needle=-1, lit=0, limp=1, hx=-4, hy=4, sag=1)
    # plugged in again, by himself
    frame(rx=22, ry=17, eye="shut", blush=True, hy=1); frame(rx=23, ry=17.5, eye="wide", look=-1, blush=True, hy=1)
    # the last one
    big = [(26, 19), (28, 20), (31, 22), (29, 21), (34, 23.5), (32, 22.5), (37, 25), (39, 26)]
    for i, (rx, ry) in enumerate(big):
        frame(rx=rx, ry=ry, eye=["wide", "shut", "wide", "squeeze", "wide", "wide", "wide", "wide"][i], hot=i > 2, look=(-1) ** i, hx=[0, 0, -1, 1, -2, 2, -1, 1][i], hy=round(i * 1.6), blow=.2 * i, lumps=[(.5, -.3, 7 + i), (-.5, .2, 7 + i)], air=stink(CX, 50, [(-38, -8 - i, 1.5 + i * .3), (38, 2 - i * 2, 1.5 + i * .3)]))
    for k in range(0, len(cels), 60): s("sprite_draw", name="vacuum_body", cels=cels[k:k + 60], quiet=True)


# ---- the nozzle: sixteen ways, the mouth shut and open. The canvas's middle is the mouth.
def nozzle(s):
    N = 56
    s("sprite_create", name="vacuum_nozzle", width=N, height=N, ramps=RAMPS, layers=["body"], tags=[dict(name=f"way{k}", times=[110, 90]) for k in range(16)], quiet=True)
    cels = []
    for k in range(16):
        a = k * math.pi / 8
        ux, uy = math.cos(a), math.sin(a) * .82
        vx, vy = -math.sin(a), math.cos(a) * .82
        def at(f, w): return (N / 2 - .5 + ux * f + vx * w, N / 2 - .5 + uy * f + vy * w)
        for o in (0, 1):
            light = -.2 if uy < -.5 else .05
            neck = part([limb([(*at(-19, 0), 4.6), (*at(-8, 0), 5.4)], "steel", .02), limb([(*at(-14, 0), 5.8), (*at(-13, 0), 5.8)], "brass", .05)], color="steel.0")
            hood = part([band([at(-10, -6), at(-10, 6), at(-3, 14), at(4, 15.5), at(4, -15.5), at(-3, -14)], "bag", (N / 2 - 12, N / 2 - 12), (N / 2 + 12, N / 2 + 12), [4, 3, 3, 2, 1]), line(*at(-5, -10), *at(-5, 10), "brass.2", mode="inside", size=1.5)], color="bag.0")
            front = 4 + (7 if o else 4)
            jaw = [poly([at(2, -16), at(2, 16), at(front, 14), at(front, -14)], "brass.1"), line(*at(2, -15), *at(2, 15), "brass.2", size=1.5), poly([at(3.5, -13), at(3.5, 13), at(front - 1.5, 12), at(front - 1.5, -12)], "void")]
            if o: jaw.append(limb([(*at(4, -1), 3), (*at(front + 1, 1), 2.6)], "bag", .15, mode="inside"))
            for w in (-10, -5, 0, 5, 10):                                   # the teeth: bristles that have ambitions
                jaw.append(poly([at(3, w - 2), at(3, w + 2), at(7 if o else 6, w)], "lamp.2"))
                if o and w not in (0,): jaw.append(poly([at(front, w - 1), at(front, w + 3), at(front - 3.5, w + 1)], "lamp.2"))
            jaw = part(jaw, color="brass.0")
            order = [jaw, hood, neck] if uy < -.2 else [neck, hood, jaw]
            cels.append(cel(k * 2 + o, "body", order + [outline("void")]))
    s("sprite_draw", name="vacuum_nozzle", cels=cels, quiet=True)


# ---- the small ones of the dust
FLUFF = {"a": "dust.0", "b": "dust.1", "c": "dust.2", "w": "lamp.2", "k": "void", "p": "pink"}


def bunnies(s):
    tags = [dict(name="sit", times=[700, 160]), dict(name="hop", times=[90, 160, 90]), dict(name="fly", times=[70, 70, 70, 70]), dict(name="free", times=[110, 170])]
    s("sprite_create", name="vacuum_bunny", width=28, height=34, ramps=RAMPS, layers=["body"], tags=tags, quiet=True)

    def one(y=0, sx=0, sy=0, ear=0, eye="open", feet=0, x=14):
        by = 25 + y
        o = []
        for s_, e in ((-1, ear), (1, ear * .6)):
            o.append(limb([(x + s_ * 3, by - 5, 2.4), (x + s_ * (3.5 + e), by - 13 + abs(e) * .7, 2.1)], "dust", .12)); o.append(line(x + s_ * 3, by - 6, x + s_ * (3.3 + e * .8), by - 11 + abs(e) * .5, "pink"))
        o += [ball(x, by, 7 + sx, 6 + sy, "dust", .14), ball(x - 6 - sx * .5, by + 2, 3, 3, "dust", .1), ball(x + 6 + sx * .5, by + 2.5, 3, 3, "dust")]
        o += [ball(x - 3.5, by + 5.5 + feet, 2.6, 1.8, "dust", .2), ball(x + 3.5, by + 5.5 + feet, 2.6, 1.8, "dust", .1)]
        o = [part(o, color="dust.0"), outline("void")]
        for s_ in (-1, 1):
            ex = x + s_ * 3
            if eye == "open": o += [rect(ex - 1, by - 2, 2, 3, "void"), rect(ex - 1, by - 2, 1, 1, "lamp.2")]
            elif eye == "glad": o += [px(ex - 1, by - 2, [".k.", "k.k"], FLUFF)]
            elif eye == "shut": o += [rect(ex - 1, by, 3, 1, "void")]
            else: o += [ell(ex, by - 1, 2, 2.3, "lamp.2"), rect(ex, by - 1, 1, 1, "void")]
        o += [rect(x, by + 1, 1, 1, "pink")]
        return o
    f = [one(), one(eye="shut", sy=-.5), one(sx=1, sy=-1.2, y=1, ear=1.5), one(y=-3, sy=1, sx=-1, ear=-1, feet=1), one(sx=1, sy=-1.2, y=1, ear=2),
         one(eye="wide", y=-2, ear=3), one(eye="wide", y=-3, ear=-3, x=15), one(eye="wide", y=-2, ear=4, feet=-1), one(eye="wide", y=-1, ear=-4, x=13), one(eye="glad", sx=1, sy=-1, y=1, ear=1), one(eye="glad", y=-4, ear=-1, sy=1, feet=1)]
    s("sprite_draw", name="vacuum_bunny", cels=[cel(i, "body", o) for i, o in enumerate(f)], quiet=True)


# ---- what lies about, and what comes out of the bag
def bits(s):
    names = ["ring", "ringb", "bulge", "plug", "socket", "socketon", "bucket", "bucketlie", "sock", "sockb", "feather", "sign", "bone", "button", "mark"]
    tags = [dict(name=n, times=[1000]) for n in names] + [dict(name="spark", times=[50, 50, 60], once=False), dict(name="puff", times=[60, 80, 90, 100, 110], once=True)]
    s("sprite_create", name="vacuum_bits", width=32, height=32, ramps=RAMPS, layers=["body"], tags=tags, quiet=True)
    c = 15.5
    end = outline("void")
    f = {}
    f["ring"] = [part([ball(c, c, 5.6, 5.6, "steel", .08)], color="steel.0"), end]
    f["ringb"] = [part([ball(c, c, 4.6, 4.6, "steel", -.22)], color="steel.0"), end]
    f["bulge"] = [part([ball(c, c, 9, 9, "steel", .12)], color="steel.0"), end]
    f["plug"] = [part([limb([(11, 16, 3.6), (18, 16, 4.6)], "steel", .12), rect(20, 12, 2, 9, "steel.1")], color="steel.0"), rect(22, 13, 5, 2, "brass.2"), rect(22, 18, 5, 2, "brass.2"), end]
    for n, on in (("socket", False), ("socketon", True)):
        f[n] = [part([band([(6, 7), (26, 7), (26, 25), (6, 25)], "brass", (6, 7), (26, 25), [2, 2, 1, 1, 0])], color="brass.0"), part([ell(c, c, 7.5, 7, "steel.4"), ], color="brass.0"),
                rect(12, 11, 2, 4, "void"), rect(18, 11, 2, 4, "void"), ell(16, 19, 1.8, 2.2 if not on else 1, "void"), rect(8, 9, 1, 1, "brass.0"), rect(23, 22, 1, 1, "brass.0"), rect(23, 9, 1, 1, "brass.0"), rect(8, 22, 1, 1, "brass.0"), end]
    f["bucket"] = [part([curve([(7, 12), (9, 5), (16, 3), (23, 5), (25, 12)], "steel.2", 1.6)], color="steel.0"), part([band([(6, 11), (26, 11), (23, 28), (9, 28)], "lamp", (6, 11), (26, 20), [1, 1, 0, 0]), poly([(20, 12), (26, 12), (23, 28), (19, 28)], "brass.1", mode="inside"), rect(6, 18, 20, 2, "bag.3", mode="inside"), rect(6, 25, 20, 1, "brass.1", mode="inside")], color="brass.0"),
                   part([ell(c + .5, 11, 10, 3.6, "lamp.1"), ell(c + .5, 11.5, 8, 2.4, "steel.1"), ell(c - 1, 11, 4, 1.2, "steel.3")], color="brass.0"), end]
    f["bucketlie"] = [part([band([(5, 9), (22, 6), (22, 27), (5, 23)], "lamp", (5, 6), (12, 27), [1, 1, 0, 0]), rect(12, 6, 2, 22, "bag.3", mode="inside")], color="brass.0"), part([ell(22, 16.5, 4, 10.5, "lamp.1"), ell(22.5, 16.5, 2.6, 8.4, "steel.1")], color="brass.0"), end]
    def sock(r, tip): return [part([limb([(13, 7, 4), (14, 16, 4), (15, 21, 4.4), (22, 24, 4)], r, .08), rect(8, 5, 11, 3, tip, mode="inside"), ell(24, 25, 4, 4, tip, mode="inside"), line(9, 11, 18, 11, tip, mode="inside", size=1.5), line(9, 15, 18, 15, tip, mode="inside", size=1.5)], color=r + ".0"), rect(16, 20, 2, 2, "pink"), end]
    f["sock"] = sock("bag", "lamp.2"); f["sockb"] = sock("steel", "brass.2")
    f["feather"] = [part([band([(5, 27), (8, 14), (16, 6), (27, 4), (25, 14), (18, 22), (9, 25)], "dust", (8, 6), (24, 22), [2, 2, 2, 1], curved=True), poly([(9, 14), (16, 6), (27, 4), (14, 17)], "lamp.2", mode="inside"), curve([(5, 27), (14, 17), (25, 6)], "dust.0", 1), line(18, 21, 15, 17, "dust.0"), line(22, 17, 19, 13, "dust.0")], color="dust.0"), end]
    f["sign"] = [part([rect(14, 17, 4, 12, "brush.1"), rect(14, 17, 1, 12, "brush.2")], color="brush.0"), part([rect(3, 4, 26, 14, "lamp.1"), rect(3, 4, 26, 1, "lamp.2"), rect(3, 17, 26, 1, "brass.1")], color="brass.0"),
                 px(5, 7, ["k...kkk.kkk.kkk", "k...k.k.k....k.", "k...k.k.kkk..k.", "k...k.k...k..k.", "kkk.kkk.kkk..k."], FLUFF), px(22, 7, ["kkk", "..k", ".k.", "...", ".k."], FLUFF), px(9, 13, ["k.k.k.k.k.k.k.k"], FLUFF), end]
    f["bone"] = [part([limb([(9, 22, 2.4), (22, 10, 2.4)], "dust", .3), ball(7, 21, 3, 3, "dust", .3), ball(10, 25, 3, 3, "dust", .25), ball(21, 7, 3, 3, "dust", .3), ball(25, 10, 3, 3, "dust", .25)], color="dust.0"), end]
    f["button"] = [part([ball(c, c, 4.5, 4.5, "brass", .15), rect(14, 14, 1, 1, "void"), rect(17, 14, 1, 1, "void"), rect(14, 17, 1, 1, "void"), rect(17, 17, 1, 1, "void")], color="brass.0"), end]
    f["mark"] = [ell(c, c, 15, 11, "bag.3"), ell(c, c, 12.6, 8.8, "none", mode="erase"), ell(c, c, 7, 5, "bag.4"), ell(c, c, 5, 3.4, "none", mode="erase")]
    cels = [cel(i, "body", f[n]) for i, n in enumerate(names)]
    k = len(names)
    bolt = lambda pts: [curve(pts, "lamp.0", 3.4), curve(pts, "lamp.2", 1.4)]
    for i, spokes in enumerate((((0, 120, 240), 7), ((40, 100, 190, 290), 12), ((15, 85, 160, 230, 310), 15))):
        o = []
        for d in spokes[0]:
            a = math.radians(d); r = spokes[1]
            o += [line(c + 2 * math.cos(a), c + 2 * math.sin(a), c + r * .5 * math.cos(a + .35), c + r * .5 * math.sin(a + .35), "lamp.0", size=2.4), line(c + r * .5 * math.cos(a + .35), c + r * .5 * math.sin(a + .35), c + r * math.cos(a), c + r * math.sin(a), "lamp.1", size=1.4)]
        cels.append(cel(k + i, "body", o + ([ell(c, c, 3.5, 3.5, "lamp.2")] if i < 2 else [])))
    for i, (r, gap) in enumerate(((7, 0), (10.5, 0), (12, 3), (11.5, 6), (10, 8))):
        o = []
        for j in range(5):
            a = j * math.tau / 5 + .5 + i * .2
            rr = max(1.2, r * .62 - gap * .55)
            o.append(ball(c + (r * .42 + gap * .6) * math.cos(a), c - i * .6 + (r * .34 + gap * .5) * math.sin(a), rr, rr * .9, "dust", .12))
        cels.append(cel(k + 3 + i, "body", [part(o, color="dust.0")]))
    s("sprite_draw", name="vacuum_bits", cels=cels, quiet=True)


# ---- what is left of him
def rest(s):
    s("sprite_create", name="vacuum_rest", width=108, height=60, ramps=RAMPS, layers=["body"], tags=[dict(name="look", times=[700, 130, 500, 130]), dict(name="out", times=[160, 90, 160, 1500], once=True)], quiet=True)
    def heap(eye, lit, hy=0):
        x, y = 54, 57
        o = []
        for a, b, r, t in ((-34, -6, 9, -.05), (34, -6, 10, -.12), (-20, -10, 12, .05), (20, -11, 13, -.08), (0, -9, 14, 0), (-44, -3, 5, .05), (45, -3, 5, -.05)): o.append(ball(x + a, y + b, r, r * .72, "dust", t + .08))
        o = [part(o, color="dust.0")]
        o.append(part([band([(x - 30, y - 8), (x - 14, y - 20), (x + 2, y - 15), (x + 18, y - 21), (x + 32, y - 7), (x + 14, y - 3), (x - 12, y - 4)], "bag", (x - 28, y - 20), (x + 28, y - 4), [4, 3, 2, 2, 1], curved=True), curve([(x - 24, y - 9), (x - 12, y - 14), (x - 4, y - 8)], "bag.1", 1.5, mode="inside"), curve([(x + 26, y - 9), (x + 14, y - 15), (x + 8, y - 8)], "bag.1", 1.5, mode="inside")], color="bag.0"))
        o.append(part([ell(x - 40, y - 8, 8, 8, "steel.0"), ell(x - 40.5, y - 8.5, 6.6, 6.6, "steel.1"), ball(x - 40, y - 8, 4, 4, "brass", .1)], color="void"))
        o += head(x + 3, y - 25 + hy, eye, 0, lit)
        o.append(part([ball(x - 9, y - 6, 9, 5, "dust", .12), ball(x + 12, y - 5, 10, 5, "dust", .04)], color="dust.0"))
        return o + [outline("void")]
    f = [heap("wide", 1), heap("shut", 1), heap("proud", 1), heap("shut", 1), heap("proud", 0), heap("proud", 1), heap("off", 0), heap("off", 0, 2)]
    s("sprite_draw", name="vacuum_rest", cels=[cel(i, "body", o) for i, o in enumerate(f)], quiet=True)


ALL = dict(vacuum_body=body, vacuum_nozzle=nozzle, vacuum_bunny=bunnies, vacuum_bits=bits, vacuum_rest=rest)

if __name__ == "__main__":
    client, exe, config, root, looks = sys.argv[1:6]
    sys.path.insert(0, client)
    from gde import Server, ToolError
    out = os.path.join(HERE, "..", "..", "Content", "Art")
    os.makedirs(out, exist_ok=True); os.makedirs(looks, exist_ok=True)
    with Server(exe, "--config", config) as s:
        if os.path.isdir(os.path.join(root, "Vacuum")): s("project_open", folder="Vacuum", quiet=True)
        else: s("project_create", folder="Vacuum", id="Vacuum", title="Cleaning Staff", author="Carl", description="Drawings for Hyrule Below", quiet=True)
        for name in sys.argv[6:] or ALL:
            try: s("sprite_delete", name=name, quiet=True)
            except ToolError: pass
            ALL[name](s)
            print(s("sprite_info", name=name, quiet=True)[:900])
            s("sprite_preview", save=os.path.join(looks, name + ".png"), name=name, ground="stone", quiet=True)
            shutil.copy(os.path.join(root, "Vacuum", "Art", name + ".aseprite"), out)
