"""Hortensia Furst, who climbs the same tower, and what they leave behind. Original art, drawn from nothing with the GD Editor MCP.
python tools/art/rival.py CLIENT DEMO EXE CONFIG OUT [names]: the folders of its client (gde.py) and its pen (pen.py), the
server's exe and config, a folder for the previews. The finished .aseprite files lie in the project's Art folder."""
import os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

RAMPS = {
    "coat": ["#3E1038", "#7C1E58", "#B8346E", "#E45E8A", "#FFA2B4"],
    "pack": ["#0E2A3C", "#185060", "#22807C", "#4CB494", "#A4E2B4"],
    "skin": ["#6E3030", "#C87858", "#F0AC80", "#FFD8AC"],
    "gold": ["#6E3030", "#B46C1C", "#F0B030", "#FFE888"],
    "hair": ["#3A1C18", "#94401C", "#D4742C"],
    "wool": ["#6E6480", "#B8B0C4", "#ECE8F0", "#FFFFFF"],
    "tin": ["#0E2A3C", "#6E6480", "#B8B0C4", "#ECE8F0"],
    "boot": ["#3A1C18", "#7C4428", "#B87840"],
    "red": ["#6E3030", "#D43838"],
    "glass": ["#1C3C74", "#48A0DC", "#C8F4FC"],
    "wood": ["#3A1C18", "#7C4428", "#B87840", "#F0AC80"],
    "void": "#180C1C",
}
W, H = 72, 56
FLOOR = 53
CX = 36     # where they stand


def flag(x, y, wave=0, one=True):
    """A pennant on a stick: the one thing they never put away."""
    cloth = [(x + 1, y), (x + 11, y + 1 + wave), (x + 9, y + 3.5 + wave), (x + 11, y + 6 + wave), (x + 1, y + 6)]
    ops = [part([poly(cloth, "wool.3"), line(x + 2, y + 5.5, x + 9, y + 5.5 + wave, "wool.1", mode="inside")], color="red.0")]
    return ops + ([rect(x + 4, y + 2, 1, 1, "red.1"), rect(x + 5, y + 1, 1, 5, "red.1")] if one else [])


def pack(dx=0, dy=0, wave=0, sway=0):
    """Far too much: bedroll, kettle, ladder, flag."""
    x, y = CX - 23 + dx, FLOOR - 33 + dy
    ops = [part([line(x + 3, y - 15, x + 3, y + 2, "wood.2")], color="wood.0")] + flag(x + 3, y - 15, wave)
    # a ladder nobody has ever seen them use
    ops += [part([rect(x - 3, y - 5, 1, 29, "wood.2"), rect(x + 1, y - 5, 1, 29, "wood.1"), *[rect(x - 2, y - 3 + k * 5, 3, 1, "wood.3") for k in range(5)]], color="wood.0")]
    sack = [(x + 1, y + 3), (x + 3, y), (x + 14, y), (x + 17, y + 3), (x + 18, y + 19), (x + 15, y + 24), (x + 3, y + 24), (x, y + 20)]
    ops += [part([band(sack, "pack", (x, y), (x + 17, y + 24), [3, 3, 2, 2, 1]), ball(x + 6, y + 6, 4, 4, "pack", .2, mode="inside"),
                  line(x, y + 10, x + 18, y + 10, "pack.1", mode="inside"), line(x, y + 11, x + 18, y + 11, "pack.4", mode="inside")], color="pack.0")]
    ops += [part([band([(x + 2, y + 14), (x + 11, y + 14), (x + 11, y + 21), (x + 2, y + 21)], "pack", (x, y + 13), (x + 10, y + 21), [4, 3, 2])], color="pack.0"),
            rect(x + 2, y + 16, 10, 1, "pack.1"), rect(x + 6, y + 15, 2, 3, "gold.2"), rect(x + 14, y + 1, 1, 23, "gold.1", mode="inside")]
    # the bedroll on top
    ops += [part([limb([(x + 2, y - 3, 3.4), (x + 15, y - 3, 3.4)], "gold", .02), rect(x + 6, y - 7, 2, 9, "red.1", mode="inside"), rect(x + 12, y - 7, 2, 9, "red.1", mode="inside")], color="gold.0"),
            ell(x + 1.5, y - 3, 1.7, 2.2, "gold.0"), rect(x + 1, y - 4, 1, 2, "gold.3")]
    # the kettle swings
    kx, ky = x + sway, y + 23
    ops += [part([ball(kx, ky, 3.6, 3.2, "tin", .1), limb([(kx - 3, ky, .9), (kx - 5.5, ky - 3, .7)], "tin")], color="tin.0"), rect(kx - 1, ky - 5, 2, 2, "tin.1"), rect(kx - 2, ky - 2, 1, 1, "tin.3")]
    return ops


def boots(a=(0, 0), b=(0, 0), x=CX + 1):
    """Each: how far to the side, how far up."""
    ops = []
    for (ox, up), at, dark in ((b, x + 3, True), (a, x - 3, False)):
        px_, y = at + ox, FLOOR - up
        ops.append(part([limb([(at, FLOOR - 6, 2.2), (px_, y - 3.5, 1.9)], "coat", -.3), limb([(px_ - .5, y - 1.5, 1.7), (px_ + 2, y - 1.3, 1.6)], "boot", -.1 if dark else .14), rect(px_ - 2, y - 4, 4, 1, "wool.2")], color="boot.0"))
    return ops


def jacket(dy=0, x=CX + 1):
    y = FLOOR - 10 + dy
    ops = [part([ball(x, y, 7, 6, "coat", .04), *[curve([(x - 7, y - 2 + k * 4), (x, y - .5 + k * 4), (x + 7, y - 2 + k * 4)], "coat.1", mode="inside") for k in range(2)], curve([(x - 6, y - 1), (x - 2, y)], "coat.4", mode="inside")], color="coat.0")]
    return ops + [rect(x + 1, y - 3, 1, 2, "glass.1"), rect(x + 4, y - 3, 1, 2, "red.1"), rect(x, y - 1, 2, 2, "gold.2"), rect(x + 3, y - 1, 2, 2, "gold.2"), rect(x, y - 1, 1, 1, "gold.3"), rect(x + 3, y - 1, 1, 1, "gold.3"), rect(x, y + 1, 5, 1, "coat.0")]


def scarf(dy=0, x=CX + 1, flutter=0):
    y = FLOOR - 15.5 + dy
    return [part([limb([(x - 5, y + 1, 1.5), (x - 8, y + 3 + flutter, 1.5), (x - 10.5, y + 2 - flutter, 1.3)], "gold", .05)], color="gold.0"),
            part([limb([(x - 5, y, 1.7), (x, y + 1, 1.9), (x + 5, y, 1.6)], "gold", .1), *[rect(x - 4 + k * 3, y - 1, 1, 4, "gold.1", mode="inside") for k in range(4)]], color="gold.0")]


def face(dx=0, dy=0, eye="smug", mouth="smirk", hat="whole", nose=0):
    x, y = CX + 2 + dx, FLOOR - 23 + dy
    ops = [part([ball(x - 5.5, y + 2, 3, 3.4, "hair", .1), ball(x - 7.5, y + 5, 1.9, 1.9, "hair", 0)], color="hair.0")]
    # the nose: long, and always a little higher than yours
    beak = [(x + 4, y + .5), (x + 9 , y - 2.5 + nose), (x + 12, y - 5 + nose * 1.5), (x + 13, y - 4 + nose * 1.5), (x + 10.5, y + 0 + nose), (x + 5, y + 3.5)]
    ops += [part([ball(x, y, 6.6, 6.2, "skin", .18), band(beak, "skin", (x + 4, y - 4), (x + 10, y + 3), [3, 3, 2, 1])], color="skin.0"), rect(round(x + 11), round(y - 5 + nose * 1.5), 2, 2, "coat.3"), rect(x - 1, y + 2, 3, 1, "coat.4")]
    X, Y = x - 1, y - 2
    if eye == "smug":     # shut, from above
        ops += [px(X, Y, ["k...k", ".kkk."], {"k": "void"})]
    elif eye == "open":
        ops += [px(X, Y - 1, ["kkkk", "wwkk", ".wk."], {"k": "void", "w": "wool.3"})]
    elif eye == "wide":
        ops += [px(X - 1, Y - 2, [".kkkk.", "kwwwwk", "kwwkwk", "kwwwwk", ".kkkk."], {"k": "void", "w": "wool.3"})]
    elif eye == "sad":
        ops += [px(X - 1, Y - 1, ["...kk", ".kk..", "wwkw.", ".wk.."], {"k": "void", "w": "wool.3"})]
    elif eye == "happy":
        ops += [px(X, Y - 1, [".kkk.", "k...k"], {"k": "void"})]
    m = dict(k="skin.0", r="red.1", w="wool.3")
    if mouth == "smirk": ops += [px(x + 2, y + 2, ["..k", "kk."], m)]
    elif mouth == "talk": ops += [px(x + 1, y + 1, ["kkk", "krk", ".k."], m)]
    elif mouth == "wide": ops += [px(x, y + 1, ["kkkkk", "kwwwk", ".krk."], m)]
    elif mouth == "down": ops += [px(x + 2, y + 2, [".kk", "k.."], m)]
    elif mouth == "full": ops += [part([ball(x + 3, y + 3, 2.8, 2.2, "skin", .2)], color="skin.1")]
    if hat == "none":
        return ops + [part([ball(x - 1, y - 5, 6.4, 3, "hair", .16), ball(x + 2, y - 7, 2.3, 2.2, "hair", .2), ball(x - 3, y - 7.5, 2.5, 2.4, "hair", .12)], color="hair.0")]
    return ops + hat_(x, y, hat == "bitten")


def hat_(x, y, bitten=False):
    crown = [(x - 6.5, y - 4), (x - 5.5, y - 9), (x - 2, y - 12), (x + 2, y - 12), (x + 5, y - 9), (x + 6, y - 4)]
    ops = [band(crown, "coat", (x - 6, y - 12), (x + 6, y - 3), [4, 3, 3, 2]), rect(x - 8, y - 9, 17, 1, "wool.3", mode="inside")]
    if bitten:
        ops += [ell(x + 4.5, y - 11, 3, 2.6, "none", mode="erase"), ell(x, y - 13, 2.4, 2, "none", mode="erase")]
    out = [part(ops, color="coat.0")]
    if not bitten:
        out += [part([ball(x, y - 13.5, 2.8, 2.7, "wool", .14)], color="wool.0")]
    # goggles, never once over the eyes
    out += [rect(x - 6, y - 6, 12, 2, "boot.0")]
    for gx in (x - 1, x + 5):
        out += [part([rect(gx - 2, y - 7, 4, 3, "glass.1")], color="gold.1"), rect(gx - 2, y - 7, 1, 2, "glass.2"), rect(gx - 2, y - 8, 4, 1, "gold.2")]
    return out


def arm(points, near=True, x=CX + 1, dy=0):
    """From the shoulder; a mitten at its end."""
    sx, sy = x + (-4 if near else 4), FLOOR - 12.5 + dy
    pts = [(sx, sy, 2.1)] + [(sx + a, sy + b, 1.9) for a, b in points]
    hx, hy, _ = pts[-1]
    return [part([limb(pts, "coat", .12 if near else -.12)], color="coat.0"), part([ball(hx, hy, 2.1, 2.1, "gold", .12)], color="gold.0")]


def mug(x, y):
    return [part([rect(x - 1, y - 2, 4, 5, "wool.2"), rect(x - 1, y - 2, 1, 5, "wool.3")], color="wool.0"), rect(x, y, 1, 2, "red.1"), rect(x, y - 2, 2, 1, "boot.1")]


def steam(x, y, t):
    return [px(x, y - 4 - t, [".s", "s.", ".s"], {"s": "wool.2"})]


def person(eye="smug", mouth="smirk", hat="whole", dy=0, head=0, hdx=0, nose=0, near=((-1, 6), (2, 9)), far=None, a=(0, 0), b=(0, 0), wave=0, sway=0, flutter=0, packdy=None, front=()):
    body = (arm(far, False, dy=dy) if far else []) + boots(a, b) + jacket(dy) + face(hdx, dy + head, eye, mouth, hat, nose) + scarf(dy, flutter=flutter) + (arm(near, True, dy=dy) if near else []) + list(front)
    return dict(pack=pack(0, dy if packdy is None else packdy, wave, sway), body=body)


HIP, AKIMBO = ((-3, 3), (1, 5)), ((-4, 2), (-1, 5))


def behind(dy=0, a=0, b=0, hands=None, sway=0, wave=0):
    """From behind they are a rucksack with boots."""
    x = CX
    ops = []
    for s, up in ((-1, a), (1, b)):
        ops += [part([limb([(x + s * 4, FLOOR - 7 + dy, 2.2), (x + s * 4, FLOOR - 4 - up, 2)], "coat", -.3), limb([(x + s * 4 - .5, FLOOR - 1.6 - up, 1.8), (x + s * 4 + .5, FLOOR - 1.6 - up, 1.8)], "boot", .14), rect(x + s * 4 - 2, FLOOR - 4 - up, 4, 1, "wool.2")], color="boot.0")]
    top = [part([band([(x - 5, 22 + dy), (x - 3, 15 + dy), (x + 5, 15 + dy), (x + 7, 22 + dy)], "coat", (x - 5, 14), (x + 6, 22), [4, 3, 2]), rect(x - 8, 17 + dy, 17, 1, "wool.3", mode="inside")], color="coat.0"), part([ball(x + 1, 13 + dy, 2.8, 2.7, "wool", .14)], color="wool.0")]
    arms = []
    for s, hand in zip((-1, 1), hands or ()):
        arms += [part([limb([(x + s * 8, 34 + dy, 2), (x + s * hand[0], hand[1] + 2 + dy, 1.9)], "coat", .1)], color="coat.0"), part([ball(x + s * hand[0], hand[1] + 1 + dy, 2.1, 2.1, "gold", .12)], color="gold.0")]
    return dict(pack=ops + top + pack(14, dy + 4, wave, sway), body=arms)


def chair():
    """A folding chair. Of course they have a folding chair."""
    x, y = CX, FLOOR
    return [part([line(x - 5, y - 7, x + 6, y, "wood.2"), line(x + 6, y - 7, x - 5, y, "wood.3"), line(x - 6, y - 8, x - 8, y - 18, "wood.2")], color="wood.0"), part([rect(x - 6, y - 9, 13, 2, "red.1")], color="red.0"),
            part([band([(x - 9, y - 19), (x - 7, y - 19), (x - 5, y - 12), (x - 7, y - 12)], "coat", (x - 9, y - 19), (x - 5, y - 12), [4, 3])], color="red.0")]


def seated(eye="smug", mouth="smirk", hat="whole", near=((1, 4), (5, 4)), front=(), head=0, nose=0, swing=0):
    """The rucksack stands beside the chair, and is taller."""
    x = CX + 1
    legs = [[part([limb([(x + ox - 1, FLOOR - 7.5, 2.2), (x + ox + 5, FLOOR - 7.5, 2), (x + ox + 5.5 + s, FLOOR - 4, 1.8)], "coat", -.2), limb([(x + ox + 5 + s, FLOOR - 1.5, 1.7), (x + ox + 7.5 + s, FLOOR - 1.4, 1.6)], "boot", .14), rect(x + ox + 4 + s, FLOOR - 5, 4, 1, "wool.2")], color="boot.0")] for ox, s in ((4, -swing), (1, swing))]
    return dict(pack=[group(pack(0, 1), dx=-3)] + chair(), body=legs[0] + jacket(-2) + legs[1] + face(0, head - 2, eye, mouth, hat, nose) + scarf(-2) + arm(near, True, dy=-2) + list(front))


TAGS = [dict(name="stand", times=[620, 420]), dict(name="talk", times=[130, 110, 150, 120]), dict(name="walk", times=[110] * 4), dict(name="up", times=[120] * 4), dict(name="climb", times=[150] * 4),
        dict(name="sit", times=[900, 500, 240, 420]), dict(name="sittalk", times=[130, 120, 150, 110]), dict(name="gloat", times=[130, 130, 130, 130]), dict(name="sulk", times=[700, 500]), dict(name="wave", times=[160, 160]),
        dict(name="ouch", times=[90, 160, 160], once=True), dict(name="eat", times=[300, 260, 160, 160, 160, 160, 260], once=True), dict(name="fall", times=[110] * 4), dict(name="happy", times=[500, 400])]


def frames(hat):
    p = lambda **k: person(hat=hat, **k)
    s = lambda **k: seated(hat=hat, **k)
    tea = lambda x=41, y=38: mug(x + 4, y + 2)
    high, wide_ = ((-3, -4), (-2, -11)), ((-4, -3), (-7, -9))
    out = [p(near=AKIMBO), p(near=AKIMBO, dy=1, packdy=0),
           p(mouth="talk", near=((2, 3), (8, 1))), p(near=((2, 3), (8, 2))), p(mouth="talk", nose=-1, near=((2, 2), (8, -1))), p(near=((2, 3), (8, 1))),
           p(a=(4, 0), b=(-3, 1), near=((-2, 3), (-4, 5)), far=((3, 3), (4, 4)), sway=1, wave=1), p(a=(1, 0), b=(0, 2), dy=-1, near=((-1, 4), (0, 6)), flutter=1), p(a=(-4, 1), b=(3, 0), near=((2, 3), (4, 5)), sway=-1, wave=1), p(a=(0, 2), b=(0, 0), dy=-1, near=((-1, 4), (0, 6)), flutter=1),
           behind(a=3), behind(dy=-1, a=1, sway=1), behind(b=3, wave=1), behind(dy=-1, b=1, sway=-1),
           behind(a=4, hands=((8, 15), (9, 24))), behind(dy=-1, a=2, b=1, hands=((8, 19), (9, 20)), sway=1), behind(b=4, hands=((8, 24), (9, 15)), wave=1), behind(dy=-1, a=1, b=2, hands=((8, 20), (9, 19)), sway=-1),
           s(front=tea() + steam(45, 36, 0)), s(front=tea() + steam(46, 36, 1), swing=1), s(near=((2, 1), (8, -3)), front=tea(43, 31), eye="happy"), s(near=((2, 1), (8, -4)), front=tea(43, 30), eye="happy", nose=1),
           s(front=tea(), mouth="talk"), s(front=tea()), s(front=tea(), mouth="talk", nose=-1, swing=1), s(front=tea()),
           p(mouth="wide", eye="happy", near=high, far=((3, -5), (6, -12))), p(mouth="wide", eye="happy", near=wide_, far=((5, -3), (9, -9)), dy=-3, packdy=-2, a=(-1, 3), b=(1, 3), wave=1), p(mouth="wide", eye="happy", near=high, far=((3, -5), (6, -12)), sway=1), p(mouth="wide", eye="happy", near=wide_, far=((5, -3), (9, -9)), dy=-3, packdy=-2, a=(-1, 3), b=(1, 3), wave=1),
           s(eye="sad", mouth="down", head=2, nose=3, near=((1, 4), (4, 7))), s(eye="sad", mouth="down", head=3, nose=3, near=((1, 4), (4, 7))),
           p(eye="open", mouth="talk", near=HIP, far=((5, -3), (7, -9))), p(eye="open", near=HIP, far=((6, -1), (10, -6))),
           p(eye="wide", mouth="wide", hdx=-2, dy=-2, near=((-4, -1), (-7, -5)), far=((5, -1), (8, -4)), a=(-1, 2), b=(2, 3), packdy=1), p(eye="wide", mouth="down", hdx=-1, near=((-3, 0), (-5, -2)), sway=-2), p(eye="open", mouth="down", near=AKIMBO, sway=1)]
    # they said they would eat it
    held = lambda dx, dy, bitten=False: [group(hat_(CX, 32, bitten), dx=dx, dy=dy)]
    q = lambda **k: person(hat="none", **k)
    hold = ((2, 1), (12, 0))
    out += [q(eye="open", mouth="down", near=hold, front=held(12, 11)), q(eye="sad", mouth="wide", near=((3, 0), (12, -4)), front=held(12, 7)), q(eye="smug", mouth="full", near=hold, front=held(12, 11, True)), q(eye="sad", mouth="full", head=1, near=hold, front=held(12, 11, True)), q(eye="smug", mouth="full", near=hold, front=held(12, 11, True)), q(eye="sad", mouth="full", head=1, near=hold, front=held(12, 11, True)), q(eye="smug", near=hold, front=held(12, 11, True))]
    # on the way down: seated in the air as if it were a chair
    for k in range(4):
        w = [0, 1, 0, -1][k]
        out.append(p(eye="smug" if k < 2 else "open", mouth="smirk" if k % 2 else "talk", near=((-4, -4 + w), (-6, -10 + w)), far=((5, -3 - w), (9, -8 - w)), a=(4 + w, 5), b=(6, 4 - w), packdy=-1 + (k & 1), wave=-1 - (k == 1), sway=w, flutter=-3 + w))
    return out + [p(eye="happy", near=AKIMBO), p(eye="happy", near=AKIMBO, dy=1, packdy=0)]


def planted():
    """What they leave on a floor: a flag in a heap of stones."""
    heap = [part([ball(x, y, r, r * .8, "wool", b)], color="wool.0") for x, y, r, b in ((9, 28, 4, -.2), (16, 28.5, 4, -.25), (12, 26, 4, -.05))]
    return [dict(pack=[part([rect(11, 5, 1, 22, "wood.2")], color="wood.0")] + [group(flag(0, 0, w), dx=11, dy=4 + (w > 0))] + heap, body=[]) for w in (0, 1, 0, -1)]


def chest(x, y, lid=True):
    """Our own: tin on teal wood, its lid thrown back. x, y: the middle of its foot."""
    ops = []
    if lid: ops += [part([band([(x - 12, y - 24), (x + 12, y - 24), (x + 13, y - 14), (x - 13, y - 14)], "wood", (x, y - 24), (x, y - 14), [1, 1, 2]), rect(x - 13, y - 24, 3, 11, "tin.2", mode="inside"), rect(x + 11, y - 24, 3, 11, "tin.1", mode="inside"), rect(x - 12, y - 24, 25, 1, "tin.3", mode="inside")], color="wood.0")]
    return ops + [part([rect(x - 13, y - 15, 27, 5, "void")], color="wood.0")]


def chest_front(x, y):
    return [part([band([(x - 13, y - 11), (x + 13, y - 11), (x + 13, y), (x - 13, y)], "wood", (x, y - 11), (x, y), [3, 2, 2, 1]), rect(x - 13, y - 6, 27, 1, "wood.1", mode="inside"), rect(x - 13, y - 11, 4, 12, "tin.2", mode="inside"), rect(x + 10, y - 11, 4, 12, "tin.1", mode="inside"), rect(x - 13, y - 11, 27, 1, "tin.3", mode="inside"),
                  rect(x - 2, y - 10, 5, 5, "gold.2"), rect(x, y - 8, 1, 2, "void")], color="wood.0")]


def owed():
    """Empty, but for a piece of paper."""
    note = lambda k: [part([poly([(13, 13 - k), (24, 11 - k), (26, 23), (14, 24)], "wool.3"), line(16, 15 - k, 22, 14 - k, "red.1"), line(16, 18 - k, 22, 17 - k, "wool.0"), line(17, 21 - k, 21, 20 - k, "wool.0")], color="wool.0")]
    return [dict(pack=chest(19, 29), body=note(k) + chest_front(19, 29)) for k in (0, 1)] + [dict(pack=chest(19, 29), body=chest_front(19, 29))]


def stuck(a, b, lift=0, lean=0):
    """Head first in a chest: two boots, and a rucksack that waits."""
    x, y = 40, 53
    legs = []
    for s, (ox, up) in zip((1, -1), (b, a)):
        hx = x + s * 4 + ox + lean
        legs += [part([limb([(x + s * 4, y - 14 - lift, 2.6), (x + s * 5 + ox / 2, y - 21 - lift, 2.3), (hx, y - 26 - up - lift, 2)], "coat", .08), rect(hx - 2, y - 27 - up - lift, 5, 1, "wool.2"), limb([(hx - 1, y - 30 - up - lift, 2), (hx + 3, y - 30.5 - up - lift, 1.8)], "boot", .14), rect(hx - 3, y - 33 - up - lift, 8, 1, "boot.0")], color="boot.0")]
    seat = [part([ball(x, y - 13 - lift, 7, 6, "coat", .1), curve([(x - 7, y - 14 - lift), (x, y - 12 - lift), (x + 7, y - 14 - lift)], "coat.1", mode="inside")], color="coat.0")]
    return dict(pack=[group(pack(0, 0), dx=-5)] + chest(x, y), body=legs + seat + chest_front(x, y))


def podium(shared):
    """Three places. One is for them, one for a pot, and one is free. (Or somebody has painted it over.)"""
    ops = []
    font = {"1": [".#", "##", ".#", ".#", ".#"], "2": ["##.", "..#", ".#.", "#..", "###"], "3": ["##.", "..#", ".#.", "..#", "##."]}
    for x, h, n in ((2, 14, "1" if shared else "2"), (46, 10, "3"), (24, 20, "1")):
        top = 38 - h
        ops += [part([band([(x, top), (x + 21, top), (x + 21, 37), (x, 37)], "wool", (x, top), (x, 37), [2, 2, 1, 1]), rect(x, top, 22, 3, "wool.3"), rect(x + 20, top + 3, 2, 34, "wool.0", mode="inside")], color="wool.0"),
                px(x + 9, top + 5, font[n], {"#": "red.1"})]
    if shared:      # the old 2, painted over in a hurry
        ops[3:3] = [rect(9, 28, 9, 8, "wool.3"), rect(11, 36, 1, 1, "wool.3"), px(12, 29, font["1"], {"#": "red.1"})]
    return dict(pack=ops, body=[])


def tented(w):
    """In a fall with some sense: the tent is a parachute as well."""
    top = [part([band([(4, 30), (7, 17), (17, 7), (36, 3), (55, 7), (65, 17), (68, 30), (52, 26), (36, 30), (20, 26)], "gold", (4, 4), (66, 30), [3, 2, 2, 1]), band([(20, 26), (25, 12), (36, 3), (47, 12), (52, 26), (36, 30)], "coat", (20, 4), (52, 30), [4, 3, 2]), line(36, 3, 36, 30, "coat.1", mode="inside")], color="gold.0")]
    ropes = [line(5, 30, 30 + w, 74, "wool.2"), line(20, 26, 33 + w, 72, "wool.2"), line(52, 26, 38 + w, 72, "wool.2"), line(67, 30, 41 + w, 74, "wool.2")]
    p = person(eye="smug" if w < 1 else "happy", near=((-3, -5), (-2, -12)), far=((3, -5), (4, -12)), a=(3 + w, 4), b=(5, 3 - w), packdy=-1, sway=w, flutter=-2)
    return dict(pack=ropes + top + [group(p["pack"], dx=w, dy=38)], body=[group(p["body"], dx=w, dy=38)])


def medal():
    return dict(pack=[part([poly([(3, 2), (7, 2), (9, 8), (6, 9)], "red.1"), poly([(9, 2), (13, 2), (10, 9), (7, 8)], "glass.1")], color="void"), part([ball(8, 12, 4, 4, "wool", .1), rect(7, 10, 2, 1, "wool.0"), rect(8, 11, 1, 1, "wool.0"), rect(7, 12, 1, 1, "wool.0"), rect(7, 13, 3, 1, "wool.0")], color="wool.0")], body=[])


def cels_of(all_):
    cels = []
    for n, f in enumerate(all_):
        cels += [cel(n, "pack", f["pack"]), cel(n, "body", f["body"]), cel(n, "line", [outline("void", around="all")])]
    return cels


def main():
    exe, config, out = sys.argv[3:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="Rival")
        except ToolError: s("project_create", quiet=True, folder="Rival", id="Rival", title="Hortensia Furst", author="Hyrule Below", description="Somebody else climbs the tower")

        def sprite(name, w, h, tags, all_, foot=None):
            if only and name not in only: return
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "pack", "body"], tags=tags)
            s("sprite_frames", quiet=True, name=name, foot=foot or [w // 2, h - 2])
            c = cels_of(all_)
            for k in range(0, len(c), 30): s("sprite_draw", quiet=True, name=name, cels=c[k:k + 30])
            s("sprite_info", name=name)
            s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        one = lambda name, *times: dict(name=name, times=list(times))
        sprite("rival", W, H, TAGS, frames("whole"))
        sprite("rival_bitten", W, H, TAGS, frames("bitten"))
        sprite("rival_flag", 26, 34, [one("wave", 220, 160, 220, 160)], planted(), [12, 32])
        sprite("rival_iou", 38, 32, [one("owed", 500, 500), one("empty", 500)], owed())
        kicks = [stuck((-2, 2), (3, 0)), stuck((-4, -1), (2, 3)), stuck((-1, 1), (5, -1)), stuck((-3, 3), (1, 1))]
        sprite("rival_stuck", 72, 56, [one("rest", 900, 200, 900, 200), one("kick", 70, 70, 70, 70), one("pull", 90, 120, 120)], [kicks[0], stuck((-3, 2), (3, 0)), kicks[0], stuck((-2, 2), (4, 1))] + kicks + [stuck((-1, 0), (1, 0), 3), stuck((0, 1), (2, 1), 6, 1), stuck((-1, 0), (1, 0), 2)], [40, 54])
        sprite("rival_podium", 70, 40, [one("second", 100), one("shared", 100)], [podium(False), podium(True)])
        sprite("rival_tent", W, 94, [one("glide", 200, 160, 200, 160)], [tented(k) for k in (0, 1, 0, -1)])
        sprite("rival_medal", 16, 19, [one("medal", 100)], [medal()])


if __name__ == "__main__": main()
