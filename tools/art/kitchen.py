"""The Head Chef's drawings (Content/Art/chef*.aseprite), made with the GD Editor's drawing server. All of it is our own.
python tools/art/kitchen.py CLIENT_FOLDER DEMO_FOLDER SERVER_EXE CONFIG PREVIEW_FOLDER [name ...]
CLIENT_FOLDER has gde.py, DEMO_FOLDER has pen.py. The files come out in the config's root, TheChef/Art."""
import math, os, sys
sys.path[:0] = sys.argv[1:3]
from gde import Server, ToolError
from pen import *

W, H, CX, G = 104, 96, 52, 92
RAMPS = {
    "linen": ["#4C5484", "#949CC8", "#D4DCF2", "#FFFFFF"],
    "skin": ["#6A2436", "#C45C56", "#F2A27C", "#FFD6AE"],
    "sick": ["#1C4A3A", "#4A8C48", "#94C45C", "#D8EC90"],
    "hair": ["#1C1630", "#38305C", "#6C6CA8"],
    "red": ["#400E30", "#861A3E", "#D03444", "#FF7A5C"],
    "steel": ["#22283E", "#525E80", "#94A4BE", "#D6E4EE", "#FFFFFF"],
    "copper": ["#46142C", "#8E3430", "#D26C3C", "#F6AC64", "#FFE8BC"],
    "green": ["#123C34", "#28743C", "#64B03C", "#C0E46C"],
    "wood": ["#40202A", "#7C4430", "#BC7C44", "#E8B870"],
    "gold": ["#A85A1C", "#F0A830", "#FFE070"],
    "ice": ["#4C7CC0", "#8CC4EC", "#D0F0FC"],
    "dust": ["#5A5468", "#8C8496", "#B8B0B8", "#DCD6D4"],
    "void": "#160C20",
}


def ladle(hx, hy, bx, by, full=None):
    """Held at (hx, hy), its bowl at (bx, by)."""
    ops = [part([line(hx, hy, bx, by, "steel.2", size=2), line(hx, hy, bx, by, "steel.3")], color="steel.0"),
           part([ball(bx, by, 6, 5, "steel", .1)] + ([ell(bx, by - 2, 4.4, 2, full)] if full else [ell(bx, by - 2, 4.4, 2, "steel.1")]), color="steel.0")]
    return ops


def face(x, y, eyes, lips, tone, look=0):
    """x, y: the middle of his nose."""
    dark, ops = "void", []
    for s in (-1, 1):
        ex, ey = x + s * 6 - .5, y - 5
        if eyes in ("shut", "happy"):
            bow = [(ex - 3, ey), (ex, ey + 2), (ex + 3, ey)] if eyes == "shut" else [(ex - 3, ey + 1), (ex, ey - 2), (ex + 3, ey + 1)]
            ops += [curve(bow, dark, 2)]
        elif eyes == "squeeze": ops += [line(ex - s * 3, ey, ex + s * 2, ey - 2, dark, size=2), line(ex - s * 3, ey, ex + s * 2, ey + 2, dark, size=2)]
        elif eyes == "dizzy": ops += [ell(ex, ey, 4, 4, "linen.3"), line(ex - 2, ey - 2, ex + 2, ey + 2, dark, size=2), line(ex + 2, ey - 2, ex - 2, ey + 2, dark, size=2)]
        elif eyes == "stars": ops += [ell(ex, ey, 5, 5, "void"), px(round(ex) - 3, round(ey) - 3, ["...#...", "..###..", "#######", ".#####.", ".##.##.", "#.....#"], {"#": "gold.2"})]
        else:
            r = 4 if eyes == "wide" else 3.4
            ops += [ell(ex, ey, r, r, "linen.3"), ell(ex + look, ey + (.4 if eyes != "up" else -1.6), 1.3 if eyes == "wide" else 1.8, 1.5 if eyes == "wide" else 2, dark)]
        # brows as thick as a brush
        lift, tilt = {"angry": (-4, 2.6), "wide": (-8, -1), "bored": (-3, 0), "sad": (-6, -2), "up": (-7, 0)}.get(eyes, (-6, 0))
        ops += [line(ex - s * 4, ey + lift + tilt / 2, ex + s * 4, ey + lift - tilt / 2, "hair.1", size=3), line(ex - s * 3, ey + lift + tilt / 2 - 1, ex + s * 3, ey + lift - tilt / 2 - 1, "hair.2")]
    # what is under the moustache
    if lips == "shout": ops += [ell(x, y + 9, 5.4, 4.4, "red.0"), ell(x, y + 11, 3.6, 2, "red.2"), rect(round(x) - 3, y + 5, 7, 2, "linen.3")]
    elif lips == "o": ops += [ell(x, y + 9, 2.8, 3, "red.0")]
    elif lips == "sick": ops += [curve([(x - 5, y + 10), (x - 2, y + 7), (x + 1, y + 10), (x + 5, y + 7)], "sick.0", 2), rect(round(x) + 1, y + 9, 3, 5, "red.3")]
    elif lips == "smile": ops += [curve([(x - 5, y + 6), (x, y + 10), (x + 5, y + 6)], "red.0", 2)]
    elif lips == "none": ops += [curve([(x - 3, y + 8), (x, y + 7), (x + 3, y + 8)], tone + ".0", 1)]
    # a thin moustache, waxed into two curls; when he is ill it hangs
    hang = lips == "sick"
    for s in (-1, 1):
        ends = [(x + s, y + 3), (x + s * 7, y + 5), (x + s * 13, y + 7), (x + s * 14, y + 13)] if hang else [(x + s, y + 3), (x + s * 7, y + 5), (x + s * 15, y + 4), (x + s * 20, y - 1), (x + s * 19, y - 6), (x + s * 16, y - 5)]
        ops += [curve(ends[:3], "hair.0", 3), curve(ends, "hair.0", 2), line(x + s * 3, y + 3, x + s * 7, y + 4, "hair.2")]
    return ops + [part([ball(x, y + .5, 3.2, 4.4, tone, .2), rect(round(x) - 2, round(y) - 2, 2, 1, "linen.3")], color=tone + ".0")]


def toque(x, y, lean, tall=.6):
    """The hat. x, y: the middle of its band."""
    top = y - 7 - 12 * tall
    ops = [part([ball(x - 9 + lean, top + 3, 8, 8, "linen", .2), ball(x + 9 + lean, top + 4, 8.4, 7.6, "linen", -.05), ball(x + lean * 1.2, top - 1, 10.5, 9, "linen", .2), poly([(x - 9, y), (x - 12 + lean, top + 5), (x + 12 + lean, top + 5), (x + 9, y)], "linen.2")], color="linen.0")]
    for s in (-5, 0, 5): ops += [line(x + s, y - 3, x + s * 1.3 + lean * .7, top + 7, "linen.1", mode="inside")]
    return ops + [part([rect(x - 11, y - 3, 22, 7, "linen.2"), rect(x - 11, y - 3, 22, 2, "linen.3"), rect(x + 7, y - 3, 4, 7, "linen.1")], color="linen.0")]


def chef(eyes="bored", lips="none", left=(-26, -30), right=(26, -30), legs=(0, 0), sway=0, down=0, lean=0, tilt=0, tone="skin", look=0, tall=.5, hat=True, back=(), front=(), hands=True, open_=False):
    """Hands from the middle of his feet; legs: how far each foot is up; sway: his upper half to one side; down: he sinks into his knees."""
    out = {}
    hips, belly, head = CX + sway * .4, CX + sway * .7, CX + sway + tilt
    d = down
    feet = []
    for s, up in ((-1, legs[0]), (1, legs[1])):
        fx = CX + s * 9
        feet += [part([poly([(fx - 6, G - 18 + d), (fx + 6, G - 18 + d), (fx + 5, G - 4 - up), (fx - 5, G - 4 - up)], "steel.1", curved=False)] +
                      [rect(round(fx) - 6 + i * 3, G - 17 + j * 3, 2, 2, "steel.3", mode="inside") for i in range(5) for j in range(5) if (i + j) % 2], color="steel.0"),
                 part([ball(fx + s * 2, G - 3 - up, 7, 3.6, "green", 0), rect(round(fx + s * 2) - 7, G - 1 - up, 14, 1, "green.0")], color="void")]
    out["legs"] = feet
    b = G - 32 + d
    body = [part([ball(belly, b, 21, 17 - d * .3, "linen", .12), ball(belly, b - 10, 16, 10, "linen", .12)], color="linen.0")]
    if open_: body += [part([ell(belly, b + 1, 8, 9, "red.2"), ell(belly - 1, b, 6, 7, "red.3", mode="inside")], color="red.0")]
    # the apron, with what was on the menu
    body += [poly([(belly - 14, b + 3), (belly + 14, b + 3), (belly + 13, b + 15), (belly - 13, b + 15)], "linen.3", mode="inside"), curve([(belly - 20, b + 1), (belly, b + 5), (belly + 20, b + 1)], "linen.1", 2, mode="inside"),
             rect(round(belly) - 8, b + 8, 4, 3, "copper.3", mode="inside"), rect(round(belly) - 5, b + 10, 2, 2, "copper.3", mode="inside"), rect(round(belly) + 5, b + 11, 3, 2, "red.3", mode="inside")]
    for s in (-1, 1):
        for k in range(3): body += [ell(belly + s * 5 - .5, b - 9 + k * 5, 1.4, 1.4, "linen.0")]
    out["body"] = body
    n = G - 49 + d
    hy = n - 6
    out["head"] = [part([ball(head, hy - 1, 13, 13, tone, .3), ball(head, hy + 6, 17, 8.5, tone, .3), ell(head - 11, hy + 5, 3, 2, tone + ".1", mode="inside"), ell(head + 11, hy + 5, 3, 2, tone + ".1", mode="inside")], color=tone + ".0")] + face(head, hy + 1, eyes, lips, tone, look) + (toque(head, hy - 13.5, lean, tall) if hat else [part([ball(head, hy - 11, 9, 3, "hair", .1)], color="hair.0")])
    # the scarf goes over the chin
    out["body"] += [part([poly([(belly - 12, n + 5), (belly + 12, n + 5), (belly + 8, n + 11), (belly - 8, n + 11)], "gold.1"), curve([(belly - 10, n + 6), (belly, n + 8), (belly + 10, n + 6)], "gold.2", 1, mode="inside"), poly([(belly - 2, n + 9), (belly + 5, n + 10), (belly + 7, n + 17), (belly + 1, n + 16)], "gold.0")], color="wood.0")]
    arms = []
    for s, (ax, ay) in ((-1, left), (1, right)):
        x0, y0, x1, y1 = belly + s * 15, b - 11, CX + ax, G + ay
        mx, my = (x0 + x1) / 2 + s * 4, (y0 + y1) / 2 + 3
        arms += [part([limb([(x0, y0, 6), (mx, my, 5.4), (x1, y1, 5)], "linen", .1)], color="linen.0"), part([line(x1 - 4, y1 + 2, x1 + 4, y1 + 2, "linen.3", size=2)], color="linen.1")] if hands else []
        arms += [part([ball(x1, y1, 4.8, 4.6, tone, .25)], color=tone + ".0")] if hands else []
    out["arms"] = arms
    out["back"], out["front"] = list(back), list(front)
    return out


def lid(x, y, r=17):
    """The lid of his biggest pot: a shield."""
    return [part([ball(x, y, r, r, "steel", .05), ell(x, y, r - 4, r - 4, "steel.2", mode="inside"), ball(x, y, r - 5, r - 5, "steel", .2), curve([pol(x, y, r - 3, a) for a in (190, 225, 260)], "steel.4", 2, mode="inside")], color="steel.0"),
            part([ball(x, y, 4, 4, "red", .3)], color="red.0")]


def stars(k):
    ops = []
    for i in range(3):
        a = i * 120 + k * 40
        x, y = CX + 24 * math.cos(math.radians(a)), 22 + 6 * math.sin(math.radians(a))
        ops += [px(round(x) - 2, round(y) - 2, ["..#..", ".###.", "#####", ".###.", "..#.."], {"#": "gold.2"}), rect(round(x), round(y), 1, 1, "linen.3")]
    return ops


def steps(**k):
    return [chef(legs=(4, 0), sway=-2, lean=2, **k), chef(legs=(0, 0), down=1, **k), chef(legs=(0, 4), sway=2, lean=-2, **k), chef(legs=(0, 0), down=1, **k)]


UP_L, UP_R = (-20, -76), (20, -76)
OVER = dict(left=(-15, -84), right=(15, -84))
SHIELD = dict(left=(-14, -28), front=lid(CX - 14, G - 30))
POSES = {
    "stands": ([300, 160, 300, 160], False, lambda: [chef(look=-1), chef(down=1, look=-1), chef(look=1), chef(down=1, look=1)]),
    "walks": ([110] * 4, False, lambda: steps(eyes="angry")),
    "orders": ([90, 130, 90, 130], False, lambda: [chef("angry", "shout", left=(-24, -26), right=(31, -46)), chef("angry", "shout", left=(-24, -26), right=(32, -50), down=1, lean=-1), chef("angry", "shout", left=(-24, -26), right=(31, -46)), chef("angry", "o", left=(-24, -26), right=(32, -50), down=1, lean=1)]),
    "holds": ([90, 120, 120], True, lambda: [chef("up", left=(-18, -60), right=(18, -60), down=3), chef("angry", **OVER, down=1), chef("angry", **OVER, lean=1)]),
    "throws": ([70, 110, 200], True, lambda: [chef("angry", "shout", left=(-28, -58), right=(28, -58), sway=-3, lean=3), chef("angry", "shout", left=(-25, -26), right=(25, -26), down=4, lean=-3), chef("bored", left=(-26, -28), right=(26, -28), down=2)]),
    "rolls": ([120, 120], False, lambda: [chef("angry", left=(-22, -22), right=(22, -22), down=4), chef("angry", "o", left=(-24, -14), right=(24, -14), down=6)]),
    "sniffs": ([160, 160], False, lambda: [chef("wide", "o", left=(-24, -26), right=(12, -46), lean=2), chef("wide", "o", left=(-24, -26), right=(12, -47), lean=-2, tilt=1)]),
    "tastes": ([260, 260, 300, 900], True, lambda: [
        chef("up", "o", left=(-24, -26), right=(26, -40), front=ladle(CX + 26, G - 40, CX + 14, G - 44, "green.2")),
        chef("happy", "o", left=(-24, -26), right=(24, -44), front=ladle(CX + 24, G - 44, CX + 6, G - 47, "green.2")),
        chef("shut", "smile", left=(-24, -26), right=(26, -36), front=ladle(CX + 26, G - 36, CX + 36, G - 48)),
        chef("wide", "none", left=(-24, -26), right=(26, -36), front=ladle(CX + 26, G - 36, CX + 36, G - 48))]),
    "ill": ([150, 150, 150], False, lambda: [chef("dizzy", "sick", left=(-23, -12), right=(23, -12), tone="sick", down=5, sway=k * 2, lean=-k * 3, back=[], front=stars(i)) for i, k in enumerate((-1, 0, 1))]),
    "hurt": ([90, 90], False, lambda: [chef("squeeze", "shout", left=(-30, -44), right=(30, -44), tone="skin", down=2, lean=5, sway=2), chef("squeeze", "shout", left=(-31, -40), right=(31, -40), down=3, lean=-5, sway=-2)]),
    "guards": ([300, 200], False, lambda: [chef("angry", right=(27, -34), **{**SHIELD, "front": ladle(CX + 27, G - 34, CX + 35, G - 48) + SHIELD["front"]}), chef("angry", right=(27, -33), down=1, **{**SHIELD, "front": ladle(CX + 27, G - 33, CX + 35, G - 47) + lid(CX - 14, G - 29)})]),
    "stalks": ([120] * 4, False, lambda: steps(eyes="angry", right=(27, -34), **{**SHIELD, "front": ladle(CX + 27, G - 34, CX + 35, G - 48) + SHIELD["front"]})),
    "swings": ([1000], False, lambda: [chef("angry", "shout", right=(22, -72), left=(-14, -28), down=3, lean=-3, front=ladle(CX + 22, G - 72, CX + 36, G - 82) + lid(CX - 14, G - 28))]),
    "hits": ([60, 300], True, lambda: [chef("angry", "shout", right=(30, -30), left=(-16, -30), down=4, lean=5, sway=4, front=ladle(CX + 30, G - 30, CX + 42, G - 20) + lid(CX - 16, G - 28)), chef("angry", right=(24, -16), left=(-16, -30), down=5, lean=3, sway=3, front=ladle(CX + 24, G - 16, CX + 30, G - 7) + lid(CX - 16, G - 27))]),
    "itches": ([130, 130, 110, 110, 400], True, lambda: [chef("wide", "o", left=(-24, -26), right=(8, -46), front=[]), chef("squeeze", "o", left=(-26, -30), right=(26, -30), lean=3, down=-0), chef("up", "o", left=(-28, -36), right=(28, -36), lean=5, sway=-2), chef("squeeze", "o", left=(-28, -40), right=(28, -40), lean=7, sway=-3), chef("squeeze", "o", left=(-29, -44), right=(29, -44), lean=9, sway=-4)]),
    "sneezes": ([90, 400], True, lambda: [chef("squeeze", "shout", left=(-31, -52), right=(31, -52), lean=-9, sway=4, down=7, tall=.35), chef("squeeze", "shout", left=(-30, -44), right=(30, -44), lean=-6, sway=3, down=5, tall=.45)]),
    "sniffles": ([260, 260], False, lambda: [chef("dizzy", "o", left=(-23, -10), right=(23, -10), down=6, lean=-3), chef("dizzy", "sick", left=(-23, -10), right=(23, -10), down=6, lean=3)]),
    "points": ([180, 180], False, lambda: [chef("bored", left=(-24, -28), right=(16, -84), look=1), chef("bored", left=(-24, -28), right=(18, -85), look=1, down=1)]),
    "bows": ([200, 900], True, lambda: [chef("happy", "smile", left=(-22, -14), right=(22, -30), down=3), chef("happy", "smile", left=(-24, -10), right=(24, -10), down=7, lean=2)]),
    "lifts": ([120, 1200], True, lambda: [chef("happy", "smile", left=(-18, -58), right=(18, -58)), chef("happy", "shout", **OVER)]),
    "stares": ([500, 160], False, lambda: [chef("wide", **OVER, open_=False), chef("wide", "o", **OVER, down=1)]),
    "genius": ([200, 200], False, lambda: [chef("stars", "smile", left=(-16, -46), right=(16, -46)), chef("stars", "smile", left=(-15, -47), right=(15, -47), down=1, lean=1)]),
    "kisses": ([220, 160, 700], True, lambda: [chef("happy", "o", left=(-24, -26), right=(6, -42)), chef("happy", "o", left=(-24, -26), right=(5, -43), down=1), chef("happy", "smile", left=(-24, -26), right=(32, -62), lean=2)]),
}


def pot(state, k):
    """60 x 58, its foot at 54. state: calm, boils, foul."""
    x, g, soup = 32, 54, {"calm": "copper", "boils": "copper", "foul": "green"}[state]
    j = (0, 1, 0, -1)[k % 4] if state == "boils" else 0
    ops = [part([rect(x - 16 + i * 14, g - 4, 5, 4, "steel.1") for i in range(3)], color="steel.0")]
    ops += [part([rect(x - 29 + j, g - 31, 8, 9, "copper.2"), rect(x - 27 + j, g - 28, 6, 3, "none", mode="erase"), rect(x + 21 + j, g - 31, 8, 9, "copper.1"), rect(x + 21 + j, g - 28, 6, 3, "none", mode="erase")], color="copper.0")]
    ops += [part([poly([(x - 23 + j, g - 34), (x + 23 + j, g - 34), (x + 23 + j, g - 12), (x + 17 + j, g - 3), (x - 17 + j, g - 3), (x - 23 + j, g - 12)], "copper.2", curved=False),
                  rect(x - 23 + j, g - 34, 5, 24, "copper.3", mode="inside"), rect(x - 20 + j, g - 34, 2, 22, "copper.4", mode="inside"), rect(x + 11 + j, g - 34, 12, 31, "copper.1", mode="inside"), rect(x - 23 + j, g - 14, 46, 2, "copper.1", mode="inside"), rect(x - 20 + j, g - 14, 28, 1, "copper.3", mode="inside")], color="copper.0"),
            ell(x + j, g - 35, 25, 8, "copper.0"), ell(x + j, g - 35, 24, 7, "copper.3"), ell(x + j, g - 34, 21.5, 5.6, soup + ".0"), ell(x + j, g - 33.4, 21, 5, soup + (".2" if soup == "green" else ".3")), ell(x - 3 + j, g - 32.6, 16, 3.4, soup + (".3" if soup == "green" else ".2"), mode="inside")]
    spots = [(-12, 0), (3, 1), (13, -1), (-4, -2)]
    for i in range(2 if state == "calm" else 4):
        bx, by = spots[(i + k) % 4]
        r = 1.6 if state == "calm" else 3 + (i + k) % 2
        ops += [part([ball(x + bx + j, g - 34 + by - (r if state != "calm" else 0), r, r, soup, .3)], color=soup + ".0")]
    if state == "foul":
        # something looks out of it
        ops += [part([ell(x + 5, g - 40 - k % 2, 4, 4, "linen.3"), ell(x + 6, g - 40 - k % 2, 1.5, 1.6, "void")], color="green.0")]
        for i in range(3): ops += [curve([(x - 12 + i * 12, g - 44 - (k + i) % 3), (x - 15 + i * 12, g - 47 - (k + i) % 3), (x - 11 + i * 12, g - 50 - (k + i) % 3)], "green.3", 2)]
    elif state == "calm":
        for i in range(2): ops += [curve([(x - 7 + i * 13, g - 42 - (k + i) % 3), (x - 9 + i * 13, g - 46 - (k + i) % 3), (x - 6 + i * 13, g - 50 - (k + i) % 3)], "linen.2", 1)]
    return ops


def food(kind):
    """28 x 28."""
    x, y = 13, 14
    if kind == "tomato": return [part([ball(x, y + 1, 8, 7.4, "red", .15), px(x - 4, y - 8, ["...##...", "##.##.##", ".######.", "..#..#.."], {"#": "green.2"})], color="red.0")]
    if kind == "carrot": return [part([poly([(x - 8, y + 8), (x + 1, y - 5), (x + 6, y), (x - 6, y + 9)], "copper.2"), line(x - 5, y + 4, x + 1, y - 3, "copper.3", size=2, mode="inside"), line(x - 3, y + 4, x - 1, y + 5, "copper.1"), line(x, y, x + 2, y + 1, "copper.1")], color="copper.0"), part([line(x + 4, y - 4, x + 6, y - 10, "green.2", size=3), line(x + 5, y - 3, x + 10, y - 6, "green.3", size=3)], color="green.0")]
    if kind == "fish": return [part([ball(x - 1, y, 8, 5, "ice", .2), poly([(x + 5, y), (x + 11, y - 5), (x + 10, y + 5)], "ice.1", curved=False), ell(x - 5, y - 1, 1.8, 1.8, "linen.3"), rect(x - 6, y - 2, 2, 2, "void"), curve([(x - 1, y - 3), (x + 1, y), (x - 1, y + 3)], "ice.0", 1)], color="steel.0")]
    if kind == "boot":
        return [part([poly([(x - 5, y - 10), (x + 3, y - 10), (x + 3, y + 1), (x + 9, y + 3), (x + 10, y + 8), (x - 6, y + 8)], "wood.1", curved=False), rect(x - 5, y - 10, 2, 17, "wood.2"), rect(x - 6, y + 7, 16, 3, "wood.0"), rect(x + 1, y - 6, 3, 1, "gold.2"), rect(x + 1, y - 3, 3, 1, "gold.2"), rect(x + 1, y, 3, 1, "gold.2"), ell(x + 7, y + 4, 2, 1.4, "wood.3")], color="void")]
    if kind == "sock":
        return [part([poly([(x - 5, y - 9), (x + 2, y - 9), (x + 3, y + 1), (x + 9, y + 4), (x + 8, y + 9), (x - 1, y + 9), (x - 5, y + 4)], "linen.2", curved=False)] + [rect(x - 6, y - 8 + i * 4, 10, 2, "red.2", mode="inside") for i in range(4)] + [ell(x + 6, y + 6, 1.6, 1.4, "skin.2"), rect(x - 8, y - 11, 1, 3, "green.3"), rect(x + 5, y - 9, 1, 3, "green.3")], color="linen.0")]
    # an alarm clock
    return [part([ball(x - 6, y - 8, 3.4, 2.6, "gold", .2), ball(x + 6, y - 8, 3.4, 2.6, "gold", .2), line(x - 5, y + 7, x - 7, y + 10, "steel.2", size=2), line(x + 5, y + 7, x + 7, y + 10, "steel.2", size=2)], color="gold.0"), part([ell(x, y, 8.4, 8.4, "red.2"), ell(x, y, 6.4, 6.4, "linen.3"), line(x, y, x, y - 4, "void", size=1), line(x, y, x + 3, y + 1, "void", size=1)], color="red.0")]


def pin(k):
    """68 x 22, seen from above and in front."""
    x, y = 34, 11
    ops = [part([rect(x - 32, y - 2, 64, 5, "red.2"), rect(x - 32, y - 2, 64, 1, "red.3")], color="red.0"), part([rect(x - 25, y - 7, 50, 15, "wood.2"), rect(x - 25, y - 7, 50, 3, "wood.3"), rect(x - 25, y + 4, 50, 4, "wood.1")], color="wood.0")]
    for i in range(4): ops += [rect(x - 22 + i * 12, y - 6 + (k * 5 + i * 3) % 12, 7, 1, "wood.1", mode="inside")]
    return ops


def plate(k):
    return [part([ell(11, 8, 10, (6.4, 3)[k], "linen.2"), ell(11, 7.4, 9, (5.4, 2.2)[k], "linen.3"), ell(11, 8, 5.4, (3.4, 1.2)[k], "ice.1"), ell(11, 8, 4.4, (2.6, .8)[k], "linen.3")], color="linen.0")]


def mill(state):
    """30 x 54, its foot at 51. state: 0 full, 1 and 2 turning, 3 empty."""
    x, g = 15, 50
    wide = {0: 0, 1: 1, 2: -1, 3: 0}[state]
    a, b, c = ("wood.1", "wood.2", "wood.3") if state < 3 else ("steel.0", "steel.1", "steel.2")
    ops = [part([poly([(x - 10, g), (x - 9, g - 8), (x - 5, g - 15), (x - 8, g - 24), (x + 8, g - 24), (x + 5, g - 15), (x + 9, g - 8), (x + 10, g)], b), rect(x - 7, g - 24, 3, 24, c, mode="inside"), rect(x + 4, g - 24, 7, 25, a, mode="inside"), rect(x - 11, g - 4, 22, 1, a, mode="inside")], color="wood.0" if state < 3 else "void"),
           part([rect(x - 8, g - 27, 16, 3, "gold.1" if state < 3 else "steel.2"), rect(x - 8, g - 27, 16, 1, "gold.2" if state < 3 else "steel.3")], color="gold.0" if state < 3 else "steel.0"),
           part([ball(x, g - 34, 8 + wide, 7 - wide * .5, "wood" if state < 3 else "steel", .1 if state < 3 else -.3), ball(x, g - 43, 4, 3.6, "gold" if state < 3 else "steel", .1)], color="wood.0" if state < 3 else "void")]
    ops += [px(x - 2, g - 14, ["###.", "#..#", "###.", "#...", "#..."], {"#": "linen.3" if state < 3 else "steel.2"})]
    return ops


def cloud(k):
    """56 x 48: pepper."""
    x, y = 28, 24
    ops = []
    for i in range(6):
        a = i * 60 + k * 20
        ops += [ball(x + 13 * math.cos(math.radians(a)), y + 9 * math.sin(math.radians(a)), 9 + (i + k) % 3, 8 + (i + k) % 2, "dust", .1)]
    ops += [ball(x, y, 13, 11, "dust", .15)]
    for i in range(26):
        a, r = i * 137 + k * 47, 4 + i * .75
        ops += [rect(round(x + r * math.cos(math.radians(a))), round(y + r * .75 * math.sin(math.radians(a))), 1 + i % 2, 1 + i % 2, "void" if i % 2 else "hair.1")]
    return ops


def cloche(state):
    """80 x 58, its foot at 54. state: 0 stands, 1 and 2 it rings, 3 the plate alone, 4 the dome alone."""
    x, g = 40 + (0, 1, -1, 0, 0)[state], 53
    dish = [part([ell(x, g - 3, 36, 6, "steel.2"), ell(x, g - 4, 34, 5, "steel.3"), ell(x, g - 3.6, 28, 3.6, "steel.1")], color="steel.0")]
    if state == 3: return dish + [part([ball(x - 1, g - 6, 3, 2.6, "green", .2), ball(x + 3, g - 5, 2.4, 2, "green", .2)], color="green.0")]
    dome = [part([ball(x, g - 8, 29, 34, "steel", .08), rect(x - 40, g - 7, 80, 12, "none", mode="erase")], color="steel.0"), ell(x, g - 7, 29, 3.4, "steel.1", mode="inside"), curve([pol(x, g - 10, 23, a) for a in (188, 215, 240)], "steel.4", 3, mode="inside"), curve([pol(x, g - 10, 24, a) for a in (-14, -34, -50)], "steel.3", 1, mode="inside"), part([ball(x, g - 44, 4, 4, "gold", .2)], color="gold.0")]
    return dome if state == 4 else dish + dome


def souffle(k):
    """64 x 58, its foot at 52. It grows until it cannot any more."""
    x, g = 32, 51
    up = (2, 10, 19, 25)[k]
    wide = (15, 18, 22, 26)[k]
    ops = [part([ball(x, g - 12 - up * .55, wide, 8 + up * .62, "gold", .1), ball(x - wide * .4, g - 13 - up * .8, wide * .5, 5 + up * .3, "gold", .3)], color="copper.1"),
           part([rect(x - 15, g - 13, 30, 13, "linen.2")] + [rect(x - 13 + i * 5, g - 12, 2, 12, "linen.1") for i in range(6)] + [rect(x - 16, g - 14, 32, 3, "linen.3")], color="linen.0")]
    y = g - 14 - up * .6
    if k < 2: ops += [curve([(x - 6, y), (x - 4, y + 1.6), (x - 2, y)], "copper.0", 1), curve([(x + 2, y), (x + 4, y + 1.6), (x + 6, y)], "copper.0", 1)]
    else: ops += [ell(x - 6, y - 3, 3, 3 + k - 2, "linen.3"), ell(x + 6, y - 3, 3, 3 + k - 2, "linen.3"), rect(x - 7, y - 4, 2, 2, "void"), rect(x + 6, y - 4, 2, 2, "void"), ell(x, y + 5, 2 + k - 2, 2.4, "copper.0")]
    return ops


def slick(kind):
    """52 x 26, flat: what one slips on."""
    a = {"red": ("red.1", "red.2", "red.3"), "ice": ("ice.0", "ice.1", "ice.2")}[kind]
    x, y = 26, 13
    ops = []
    for c, r in ((a[0], 0), (a[1], 1.5)): ops += [ell(x, y, 19 - r, 8.6 - r, c), ell(x - 13, y + 3, 9 - r, 5 - r, c), ell(x + 14, y - 2, 9 - r, 5.6 - r, c), ell(x + 7, y + 6, 8 - r, 4.4 - r, c)]
    return ops + [ell(x - 8, y - 3, 6, 1.6, a[2]), ell(x + 13, y - 4, 3, 1, a[2]), ell(x - 16, y + 2, 2, 1, a[2])]


def board():
    """What he writes on his board at the end. 44 x 46."""
    x, g = 22, 43
    ops = [part([line(x - 14, g, x - 11, g - 30, "wood.1", size=3), line(x + 14, g, x + 11, g - 30, "wood.1", size=3)], color="wood.0"), part([rect(x - 16, g - 38, 32, 30, "wood.2"), rect(x - 16, g - 38, 32, 1, "wood.3"), rect(x - 14, g - 36, 28, 26, "green.0")], color="wood.0")]
    return ops + [rect(x - 9, g - 33, 18, 2, "linen.2"), px(x - 5, g - 28, ["####.....", "#..#.....", "#..#.....", "#..#.....", "#..#####.", "#......##", "#.......#", "#########"], {"#": "linen.3"}), rect(x - 10, g - 17, 20, 1, "linen.1"), rect(x - 10, g - 14, 13, 1, "linen.1"), rect(x + 6, g - 14, 4, 1, "gold.2")]


def main():
    client, demo, exe, config, out = sys.argv[1:6]
    only = sys.argv[6:]
    os.makedirs(out, exist_ok=True)
    with Server(exe, "--config", config) as s:
        try: s("project_open", quiet=True, folder="TheChef")
        except ToolError: s("project_create", quiet=True, folder="TheChef", id="TheChef", title="The Head Chef", author="Hyrule Below", description="A boss of Hyrule Below")

        def show(name): s("sprite_preview", quiet=True, save=f"{out}/{name}.png", name=name)

        def small(name, w, h, tags, frames, line_=True):
            if only and name not in only: return
            try: s("sprite_delete", quiet=True, name=name)
            except ToolError: pass
            s("sprite_create", quiet=True, name=name, width=w, height=h, ramps=RAMPS, layers=["line", "all"], tags=tags)
            cels = []
            for k, ops in enumerate(frames): cels += [cel(k, "all", ops)] + ([cel(k, "line", [outline("void", around="all")])] if line_ else [])
            s("sprite_draw", quiet=True, name=name, cels=cels)
            show(name)

        if not only or "chef" in only:
            try: s("sprite_delete", quiet=True, name="chef")
            except ToolError: pass
            layers = ["back", "legs", "body", "head", "arms", "front"]
            tags = [dict(name=n, times=t, **({"once": True} if once else {})) for n, (t, once, _) in POSES.items()]
            s("sprite_create", quiet=True, name="chef", width=W, height=H, ramps=RAMPS, layers=["line"] + layers, tags=tags)
            cels, k = [], 0
            for n, (t, _, poses) in POSES.items():
                all_ = poses()
                assert len(all_) == len(t), n
                for p in all_:
                    cels += [cel(k, l, p.get(l, [])) for l in layers] + [cel(k, "line", [outline("void", around="all")])]
                    k += 1
            for i in range(0, len(cels), 70): s("sprite_draw", quiet=True, name="chef", cels=cels[i:i + 70])
            show("chef")
        one = lambda *names: [dict(name=n, times=[100]) for n in names]
        small("chef_pot", 64, 58, [dict(name="calm", times=[200] * 4), dict(name="boils", times=[60] * 4), dict(name="foul", times=[160] * 4)], [pot(n, k) for n in ("calm", "boils", "foul") for k in range(4)])
        small("chef_food", 28, 28, one("tomato", "carrot", "fish", "boot", "sock", "clock"), [food(n) for n in ("tomato", "carrot", "fish", "boot", "sock", "clock")])
        small("chef_pin", 68, 22, [dict(name="rolls", times=[60] * 3)], [pin(k) for k in range(3)])
        small("chef_plate", 22, 16, [dict(name="spins", times=[60, 60])], [plate(0), plate(1)])
        small("chef_mill", 30, 54, [dict(name="full", times=[100]), dict(name="turns", times=[60, 60]), dict(name="empty", times=[100])], [mill(k) for k in range(4)])
        small("chef_pepper", 56, 48, [dict(name="drifts", times=[90] * 3)], [cloud(k) for k in range(3)], False)
        small("chef_cloche", 80, 58, [dict(name="stands", times=[100]), dict(name="rings", times=[50, 50]), dict(name="empty", times=[100]), dict(name="dome", times=[100])], [cloche(k) for k in range(5)])
        small("chef_souffle", 64, 58, [dict(name="s%d" % k, times=[100]) for k in range(4)], [souffle(k) for k in range(4)])
        small("chef_slick", 52, 26, one("red", "ice"), [slick("red"), slick("ice")], False)
        small("chef_hat", 40, 40, one("hat"), [toque(20, 33, 0)])
        small("chef_lid", 40, 40, one("lid"), [lid(20, 20)])
        small("chef_board", 44, 46, one("board"), [board()])


if __name__ == "__main__": main()
