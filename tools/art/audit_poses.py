"""Count Taxula's animations, his bats and his papers (audit.py draws the man himself)."""
import math, sys
from pen import *
A = sys.modules.get("audit") or sys.modules["__main__"]
FLOOR, CX = A.FLOOR, A.CX

FONT = {"A": "010101111101101", "B": "110101110101110", "C": "011100100100011", "D": "110101101101110", "E": "111100110100111", "F": "111100110100100", "I": "111010010010111", "L": "100100100100111",
        "N": "110101101101101", "O": "111101101101111", "P": "110101110100100", "R": "110101110101101", "T": "111010010010010", "U": "101101101101111", "V": "101101101101010", "X": "101101010101101", "Y": "101101010010010", "0": "111101101101111", "!": "010010010000010"}


def words(x, y, text, color, s=1, **k):
    return [rect(x + i * 4 * s + c % 3 * s, y + c // 3 * s, s, s, color, **k) for i, ch in enumerate(text) if ch != " " for c, on in enumerate(FONT[ch]) if on == "1"]


def shreds(t, x, y, r=18, n=4):
    """Torn papers that fly round him."""
    ops = []
    for i in range(n):
        a = t * .9 + i * math.tau / n
        px_, py = x + r * math.cos(a), y + r * .4 * math.sin(a)
        ops.append(part([poly([(px_ - 3, py - 2), (px_ + 3, py - 3 + i % 2 * 2), (px_ + 3, py + 2), (px_ - 2, py + 3)], "paper.2"), line(px_ - 1, py, px_ + 1, py, "lining.1", mode="inside")], color="suit.1"))
    return ops


def bat(x, y, up, s=1.0, body="cape", wing="cape.1", inner="lining.1", eyes=True):
    """up 1: wings high, -1: wings low."""
    ops = []
    for k in (-1, 1):
        t = y - up * 7 * s
        ops.append(part([poly([(x + k * 2 * s, y - 2 * s), (x + k * 6 * s, y - 2 * s - up * 4 * s), (x + k * 11 * s, t), (x + k * 10 * s, t + 5 * s), (x + k * 7.5 * s, y + 1 * s - up * 2 * s), (x + k * 5 * s, y + 3 * s), (x + k * 2 * s, y + 2 * s)], wing),
                         line(x + k * 3 * s, y, x + k * 9 * s, t + 3 * s, inner, mode="inside")], color="cape.0"))
    b = [ball(x, y, 3 * s, 3.4 * s, "cape", .25), poly([(x - 3 * s, y - 2 * s), (x - 2.6 * s, y - 6 * s), (x - .6 * s, y - 3 * s)], "cape.2"), poly([(x + 3 * s, y - 2 * s), (x + 2.6 * s, y - 6 * s), (x + .6 * s, y - 3 * s)], "cape.2")]
    ops.append(part(b, color="cape.0"))
    if eyes: ops += [rect(round(x) - 2, round(y) - 1, 1, 1, "red"), rect(round(x) + 1, round(y) - 1, 1, 1, "red")]
    return ops


def scroll(up=0):
    """The receipt held high: it runs over his hand and down to the floor."""
    def f(t):
        x, y = t
        return A.paper([(x - 1, y + 1), (x + 3, y - 3), (x + 7, y + 1)] + [(x + 8 + 1.2 * math.sin(i * .8 + up), y + 7 + i * 6) for i in range(int((FLOOR - 12 - y) / 6))] + [(x + 10, FLOOR - 4), (x + 17, FLOOR - 4)], w=8)
    return f


def lash(points):
    return lambda t: A.paper([(t[0], t[1])] + points)


def people():
    c = A.count
    t = A.Sheet("audit_count", foot=[CX, FLOOR + 1])
    t.tag("idle", [(260, c()), (200, c(breath=1, sway=.4)), (260, c(breath=1, sway=.8, look=1)), (200, c(sway=.4))])
    # he reads: the receipt held up, the eyeglass on it
    up = dict(r=((8, 2), (13, -14)), look=1, ribbon=8, l=((-4, 11), (-6, 22)))
    t.tag("read", [(160, c(**up, ribbonto=scroll(0))), (160, c(**up, ribbonto=scroll(1.4), mouth="open")), (160, c(**up, ribbonto=scroll(2.8))), (160, c(**up, ribbonto=scroll(4.2), mouth="grin"))])
    # j'accuse
    t.tag("point", [(130, c(lean=-2, r=((-1, 10), (-8, 6)), rk="point", ribbon=0, eyes="wide")), (60, c(lean=2, r=((9, -1), (19, -2)), rk="point", ribbon=0, mouth="open", capesway=-3)), (500, c(lean=1, r=((9, 0), (17, 0)), rk="point", ribbon=0, mouth="grin", capesway=-1))], once=True)
    # the whip: far back, then all of it out over the floor
    t.tag("whip", [(260, c(lean=-3, r=((8, -7), (7, -19)), eyes="wide", capesway=2, ribbonto=lash([(CX + 2, 8), (CX - 10, 7), (CX - 22, 8), (CX - 33, 13), (CX - 37, 25), (CX - 30, 31)]))),
                   (240, c(lean=-4, r=((8, -7), (5, -19)), eyes="wide", mouth="grin", capesway=3, ribbonto=lash([(CX, 8), (CX - 12, 7), (CX - 25, 8), (CX - 36, 14), (CX - 41, 28), (CX - 34, 36)]))),
                   (70, c(lean=4, r=((9, 4), (19, 12)), mouth="open", capesway=-6, ribbonto=lash([(CX + 38, 60), (CX + 41, 72), (CX + 44, 84), (CX + 49, 86)]))),
                   (500, c(lean=3, r=((8, 6), (16, 18)), mouth="grin", capesway=-3, ribbonto=lash([(CX + 33, 70), (CX + 36, 80), (CX + 42, 86), (CX + 48, 86)])))], once=True)
    # a form, filled in and sent off
    t.tag("throw", [(260, c(lean=-3, r=((8, -6), (9, -17)), rk="open", ribbon=0, look=1, capesway=2)), (70, c(lean=4, r=((9, 2), (19, 5)), rk="open", ribbon=0, mouth="open", capesway=-5)), (260, c(lean=2, r=((7, 7), (14, 14)), rk="open", ribbon=0, mouth="grin", capesway=-2))], once=True)
    # he files it: the case open before him, shut
    hold = dict(l=((-5, 11), (3, 17)), r=((5, 11), (-3, 17)), ribbon=0, case="front")
    t.tag("file", [(120, c(**hold, caseopen=1, eyes="wide", mouth="open")), (140, c(**hold, caseopen=.55, look=-1)), (90, c(**hold, breath=1, eyes="shut", mouth="grin")), (240, c(**hold, eyes="sly", mouth="grin"))], once=True)
    t.tag("guard", [(60, c(**hold, breath=1, eyes="sly")), (240, c(**hold, eyes="sly", mouth="grin"))], once=True)
    # struck
    t.tag("hurt", [(110, c(lean=-6, hx=-3, hy=2, eyes="x", mouth="open", l=((-8, 2), (-14, -6)), r=((8, 0), (14, -10)), rk="open", ribbon=0, caserot=20, capesway=6, spread=4)), (150, c(lean=-3, hy=1, eyes="x", mouth="wave", l=((-7, 8), (-11, 16)), r=((7, 6), (11, 14)), rk="open", ribbon=0, capesway=3))], once=True)
    # an error: both hands at his head
    def woe(i): return c(lean=(-2, 0, 2, 0)[i], breath=i % 2, eyes="wide", mouth=("open", "wave")[i % 2], look=(-1, 0, 1, 0)[i], l=((-11, -2), (-8, -12)), r=((11, -2), (8, -12)), lk="open", rk="open", case="none", ribbon=0, sweat=i < 2, visor=False, capesway=(2, 0, -2, 0)[i])
    fr = []
    for i in range(4):
        p = woe(i); p["air"] = shreds(i * .5, CX, 20, 30); p["case"] = A.coffin(CX - 25, FLOOR - 27, 0); fr.append((130, p))
    t.tag("woe", fr)
    # out of breath, one hand on the case
    t.tag("tired", [(220, c(lean=-4, hy=5, hx=-2, breath=2, eyes="shut", mouth="open", l=((-5, 12), (-7, 21)), r=((7, 9), (4, 20)), ribbon=0, sweat=True)), (220, c(lean=-4, hy=4, hx=-2, breath=1, eyes="sly", mouth="open", l=((-5, 12), (-7, 21)), r=((7, 9), (4, 20)), ribbon=0, sweat=False))])
    # the cape wide open, then he is bats
    t.tag("gone", [(110, c(l=((-9, -3), (-17, -9)), r=((9, -3), (17, -9)), lk="open", rk="open", case="none", ribbon=0, spread=14, mouth="grin", eyes="wide")),
                   (80, dict(air=bat(CX, 40, 1, 2.2) + bat(CX - 14, 60, -1, 1.1) + bat(CX + 15, 62, 1, 1.1) + bat(CX - 3, 74, -1, .9))),
                   (80, dict(air=bat(CX - 16, 30, -1, 1) + bat(CX + 14, 26, 1, 1) + bat(CX - 26, 58, 1, .9) + bat(CX + 27, 52, -1, .9) + bat(CX, 46, 1, .9)))], once=True)
    # drawn in by the loophole: long and thin, then longer and thinner
    fr = []
    for ms, sx, sy in ((130, .84, .99), (120, .56, .96), (110, .32, .84), (110, .18, .56)):
        p = c(l=((-6, -8), (-9, -18)), r=((6, -8), (9, -18)), lk="open", rk="open", case="none", ribbon=0, eyes="wide", mouth="open", collars=.8, tail=False)
        fr.append((ms, {k: [group(v, scaleX=sx, scaleY=sy, pivot=[CX, FLOOR])] for k, v in p.items() if v}))
    t.tag("sucked", fr, once=True)
    yield t

    for name, f in (("audit_round", .5), ("audit_fat", 1.0)):
        t = A.Sheet(name, foot=[CX, FLOOR + 1])
        w = 1 if f > .7 else .6
        low = dict(l=((-9, 9), (-12, 17)), r=((9, 9), (12, 17)))
        t.tag("idle", [(240, c(f, **low, mouth="grin", ribbon=4)), (240, c(f, **low, breath=1, mouth="grin", ribbon=4, sway=.5))])
        # he takes: arms wide, everything comes to him
        t.tag("take", [(110, c(f, l=((-9, -4), (-11 - 2 * w, -15)), r=((9, -4), (11 + 2 * w, -15)), lk="open", rk="open", case="none", ribbon=0, mouth="open", eyes="wide")), (110, c(f, breath=1, l=((-9, -5), (-10 - 2 * w, -17)), r=((9, -5), (10 + 2 * w, -17)), lk="open", rk="open", case="none", ribbon=0, mouth="grin", eyes="wide"))])
        # he has come down again: flat, then round again
        def flat(sy, sx, **k):
            return {a: [group(b, scaleX=sx, scaleY=sy, pivot=[CX, FLOOR])] for a, b in c(f, **{**low, **k}, case="none", ribbon=0).items() if b}
        t.tag("land", [(90, flat(.76, 1.07, eyes="shut", mouth="wave")), (90, flat(.88, 1.02, eyes="shut", mouth="wave")), (90, flat(1, 1, eyes="wide", mouth="open"))], once=True)
        pant = dict(l=((-10, 9), (-9, 18)), r=((10, 9), (9, 18)), case="none", ribbon=0)
        t.tag("tired", [(200, c(f, **pant, breath=2, hy=2, eyes="shut", mouth="open", sweat=True)), (200, c(f, **pant, breath=0, hy=1, eyes="sly", mouth="open", sweat=True)), (200, c(f, **pant, breath=1, hy=1, eyes="sly", mouth="wave"))])
        t.tag("hurt", [(110, c(f, lean=-3, hx=-3, hy=3, eyes="x", mouth="open", l=((-9, -3), (-9 - 2 * w, -13)), r=((9, -3), (11 + 2 * w, -13)), lk="open", rk="open", case="none", ribbon=0)), (140, c(f, lean=2, hx=1, eyes="x", mouth="wave", l=((-10, 4), (-13, 10)), r=((10, 4), (12, 10)), lk="open", rk="open", case="none", ribbon=0))], once=True)
        yield t


def bigbat(f, up, tired=False):
    """What becomes of him when he turns into a bat now. The wings have not grown with him."""
    x, y = 48, 40
    rx, ry = 16 + 11 * f, 15 + 9 * f
    ops = []
    for k in (-1, 1):
        a = x + k * (rx - 3)
        t = y - 6 - up * 9
        ops.append(part([poly([(a, y - 9), (a + k * 7, y - 9 - up * 5), (a + k * 16, t - 3), (a + k * 15, t + 5), (a + k * 11, y - 2 - up * 3), (a + k * 7, y + 2), (a, y - 1)], "cape.1"), line(a + k * 2, y - 5, a + k * 13, t, "lining.1", mode="inside"), line(a + k * 2, y - 4, a + k * 9, y - 2 - up * 2, "lining.1", mode="inside")], color="cape.0"))
    feet = [part([limb([(x + k * 6, y + ry - 3, 2.4), (x + k * 7, y + ry + 3, 2), (x + k * 10, y + ry + 4, 1.6)], "hair", .1)], color="hair.0") for k in (-1, 1)]
    b = [ball(x, y, rx, ry, "suit", .02, flat=.15), poly([(x - 7, y - ry), (x + 7, y - ry), (x + 6, y + ry * .5), (x, y + ry * .9), (x - 6, y + ry * .5)], "paper.2", mode="inside"), line(x + 4, y, x + 4, y + ry * .6, "paper.1", mode="inside", size=2)]
    for v in (.2, .5): b += [line(x - 6, y + ry * v, x + 6, y + ry * v + 1, "suit.1"), rect(x - 8, round(y + ry * v), 2, 2, "gold.1"), rect(x + 6, round(y + ry * v) + 1, 2, 2, "gold.1")]
    b += [poly([(x - 2, y - 2), (x + 2, y - 2), (x + 2, y + 5), (x, y + 8), (x - 2, y + 5)], "lining.1", mode="inside")]
    top = y - ry + 6
    ears = [part([poly([(x + k * 4, top - 3), (x + k * 11, top - 14), (x + k * 11, top)], "cape.1"), poly([(x + k * 6, top - 3), (x + k * 9.5, top - 9), (x + k * 9.5, top - 1)], "lining.1")], color="cape.0") for k in (-1, 1)]
    face = [part([ball(x, top + 2, 11, 9, "skin", .1)], color="skin.0")]
    marks = [part([poly([(x - 10, top - 4), (x + 10, top - 4), (x + 13, top - 1), (x - 13, top - 1)], "visor.1"), line(x - 8, top - 3, x + 3, top - 3, "visor.2")], color="visor.0")]
    for k in (-5, 3):
        marks += [rect(x + k, top + 1, 3, 3, "white"), rect(x + k + 1, top + (2 if not tired else 1), 1, 2, "red")] if not tired else [rect(x + k - 1, top, 4, 5, "white"), rect(x + k + 1, top + 3, 1, 1, "red")]
    marks += [px(x - 3, top + 6, ["hhhhhh", "w....w"], {"h": "hair.0", "w": "white"})] if not tired else [px(x - 2, top + 6, [".hh.", "hrrh", ".hh."], {"h": "hair.0", "r": "lining.1"}), px(x + 15, top - 6, [".b.", "bbb", "bwb", ".b."], {"b": "#6CB8F0", "w": "white"})]
    return dict(back=ops + feet, body=[part(b, color="suit.0")] + ears + face + marks)


def things():
    # one of his small bats, and an invoice that has learned to fly
    t = A.Sheet("audit_bat", 32, 24, layers=["line", "body"], line_=None)
    t.tag("fly", [(70, dict(body=bat(16, 13, u))) for u in (1, .2, -.8, .2)]); yield t
    t = A.Sheet("audit_bill", 36, 28, layers=["line", "body"], line_=None)
    fr = []
    for u in (1, .1, -.9, .1):
        x, y = 18, 14
        ops = []
        for k in (-1, 1):
            tip = y - u * 8
            ops.append(part([poly([(x, y - 5), (x + k * 6, y - 5 - u * 4), (x + k * 14, tip - 2), (x + k * 13, tip + 5), (x + k * 9, y + 1 - u * 3), (x + k * 6, y + 5 - u * 2), (x, y + 5)], "paper.2" if k < 0 else "paper.1"), line(x + k * 3, y - 1 - u, x + k * 10, tip + 1, "lining.1", mode="inside"), line(x + k * 3, y + 2 - u, x + k * 8, tip + 5, "paper.0", mode="inside")], color="suit.0"))
        ops += [rect(x - 3, y - 2, 2, 2, "red"), rect(x + 1, y - 2, 2, 2, "red"), rect(x - 2, y + 2, 1, 2, "white"), rect(x + 1, y + 2, 1, 2, "white"), line(x - 2, y + 1, x + 1, y + 1, "hair.0")]
        fr.append((70, dict(body=ops)))
    t.tag("fly", fr); yield t
    # what he is once he has eaten
    for name, f in (("audit_bat_round", .3), ("audit_bat_fat", 1)):
        t = A.Sheet(name, 96, 76, layers=["line", "back", "body"])
        t.tag("fly", [(60, bigbat(f, u)) for u in (1, .2, -.8, .2)]); t.tag("drop", [(90, bigbat(f, 1.1, True)), (90, bigbat(f, .8, True))]); yield t
    # a form on fire: the sum on it is written by the mod
    t = A.Sheet("audit_form", 48, 36, layers=["line", "fire", "body"], line_=None, ramps={**A.RAMPS, "fire": ["#A02818", "#F06820", "#FFC040", "#FFF4B0"]})
    fr = []
    for i in range(4):
        fire = []
        for k in range(7):
            x = 6 + k * 6; h = 3 + (k * 5 + i * 3) % 6
            fire.append(poly([(x - 4, 15), (x - 2.5, 13 - h * .5), (x + math.sin(i * 1.6 + k), 12 - h), (x + 2.5, 13 - h * .4), (x + 4, 15)], "fire.1"))
        for k in range(6):
            x = 9 + k * 6; h = 2 + (k * 3 + i * 2) % 5
            fire.append(poly([(x - 2.5, 15), (x, 12 - h), (x + 2.5, 15)], "fire.2"))
        ops = [part([rect(3, 13, 42, 17, "paper.2"), rect(3, 13, 42, 2, "fire.2", mode="inside"), rect(3, 28, 42, 2, "paper.1", mode="inside"), rect(43, 15, 2, 15, "paper.1", mode="inside")], color="fire.0")]
        fr.append((70, dict(fire=[part(fire, color="fire.0")], body=ops)))
    t.tag("fly", fr); yield t
    # what burns on the receipt
    t = A.Sheet("audit_fire", 24, 30, layers=["line", "body"], foot=[12, 27], line_=None, ramps={**A.RAMPS, "fire": ["#A02818", "#F06820", "#FFC040", "#FFF4B0"]})
    fr = []
    for i in range(4):
        w = [0, 1.5, 0, -1.5][i]; h = [0, 2, 3, 1][i]
        fr.append((70, dict(body=[part([poly([(4, 24), (3, 17), (6 + w, 10 - h % 2), (8, 15), (11 + w, 3 + (3 - h)), (15, 13), (18 + w, 8 + h), (21, 17), (20, 24), (12, 27)], "fire.1"),
                  poly([(7, 24), (7, 18), (11 + w * .6, 10 - h), (15, 16), (17, 19), (16, 24), (12, 26)], "fire.2", mode="inside"), poly([(9, 24), (10, 19), (12 + w * .3, 16), (14, 20), (14, 24)], "fire.3", mode="inside")], color="fire.0")])))
    t.tag("burn", fr); yield t
    # a taxed gift
    t = A.Sheet("audit_gift", 40, 34, layers=["line", "body"], foot=[20, 31], line_=None)
    def box(sx=1.0, sy=1.0, lid=0):
        w, h = 11 * sx, 16 * sy; b = 30
        ops = [part([rect(20 - w, b - h, 2 * w, h, "visor.1"), rect(20 - w, b - h, 3, h, "visor.2", mode="inside"), rect(20 + w - 4, b - h, 4, h, "visor.0", mode="inside"), rect(18, b - h, 4, h, "lining.2", mode="inside"), rect(21, b - h, 1, h, "lining.1", mode="inside")], color="cape.0"),
               part([rect(20 - w - 2, b - h - 4 - lid, 2 * w + 4, 5, "visor.1"), rect(20 - w - 2, b - h - 4 - lid, 2 * w + 4, 1, "visor.2", mode="inside"), rect(18, b - h - 4 - lid, 4, 5, "lining.2", mode="inside")], color="cape.0"),
               part([ell(16, b - h - 7 - lid, 3.5, 2.5, "lining.2"), ell(24, b - h - 7 - lid, 3.5, 2.5, "lining.1"), rect(18, b - h - 7 - lid, 4, 3, "lining.2")], color="cape.0")]
        return ops
    t.tag("fall", [(100, dict(body=box()))])
    t.tag("land", [(80, dict(body=box(1.25, .7))), (90, dict(body=box(.95, 1.05))), (200, dict(body=box()))], once=True)
    t.tag("burst", [(70, dict(body=box(1.1, .9, 3))), (80, dict(body=[A.group([ball(20, 22, 12, 7, "paper", .1), ball(11, 25, 6, 4, "paper"), ball(29, 25, 6, 4, "paper", -.1)])])), (80, dict(body=[ball(9, 22, 4, 3, "paper", .1), ball(31, 21, 4, 3, "paper", -.1), ball(20, 15, 4, 3, "paper", .1)]))], once=True)
    yield t
    # rubber stamps, flat on the floor
    for name, text, w in (("audit_void", "VOID", 32), ("audit_tax", "TAX", 28)):
        t = A.Sheet(name, w, w, layers=["line", "body"], line_=None)
        n = len(text) * 4 - 1
        def st(col): return dict(body=[rect(1, 1, w - 2, w - 2, col, fill=False), rect(3, 3, w - 6, w - 6, col, fill=False), rect(2, w // 2 - 6, w - 4, 12, col)] + words((w - n) // 2 - (n // 2 if text == "TAX" else 0) + 0, w // 2 - (5 if text == "TAX" else 2), text, "white", 2 if text == "TAX" else 1))
        t.tag("mark", [(90, st("red")), (90, st("lining.1"))]); yield t
    # the loophole: a loop of rope, dawn inside
    dawn = ["#5A3C8C", "#C8588C", "#F89060", "#FFD880", "#FFFCE0"]
    t = A.Sheet("audit_loop", 104, 88, layers=["line", "light", "rope", "air"], line_=None, ramps={**A.RAMPS, "dawn": dawn, "rope": ["#4A2A24", "#8C5830", "#C89048", "#F4D488"]})
    def loop(s, turn=0, r=0):
        x, y = 52, 40
        if s < .2: return dict(rope=[limb([(x - 30, 76, 2), (x, 72 - s * 30, 2), (x + 30, 76, 2)], "rope")])
        rx, ry = 25 * s, 31 * s
        light = [ell(x, y, rx, ry, "dawn.0"), ell(x, y + 1, rx * .86, ry * .86, "dawn.1"), ell(x, y + 2, rx * .68, ry * .68, "dawn.2"), ell(x, y + 3, rx * .48, ry * .48, "dawn.3"), ell(x, y + 4, rx * .26, ry * .26, "dawn.4")]
        for i in range(6):
            a = turn + i * math.tau / 6
            light.append(line(x + rx * .3 * math.cos(a), y + 4 + ry * .3 * math.sin(a), x + rx * .85 * math.cos(a + .5), y + ry * .85 * math.sin(a + .5), "dawn.3", mode="inside"))
        ring = [(x + rx * math.cos(a), y + ry * math.sin(a), 3) for a in [math.radians(100 + i * 20) for i in range(18)]]
        ring = [(x + 26 * s + 6, 82, 2.6), (x + 12 * s, 78, 2.8)] + ring[:] + [(x - 12 * s, 78, 2.8), (x - 26 * s - 6, 82, 2.6)]
        rope = [part([limb(ring, "rope", .05)] + [line(px_ - 2, py - 1, px_ + 1, py + 2, "rope.0", mode="inside") for px_, py, _ in ring[1:-1]], color="rope.0")]
        return dict(light=light, rope=rope)
    t.tag("open", [(80, loop(.1)), (80, loop(.35, 0)), (80, loop(.7, .3)), (80, loop(1.06, .6))], once=True)
    t.tag("stay", [(90, loop(1, k * .26)) for k in range(4)])
    t.tag("shut", [(70, loop(.7, .3)), (70, loop(.35)), (90, loop(.1))], once=True); yield t
    # the refund
    t = A.Sheet("audit_slip", 44, 30, layers=["line", "body"], line_=None)
    def slip(d):
        q = [(4, 9 + d), (40, 9 - d), (40, 23 - d), (4, 23 + d)]
        return dict(body=[part([poly(q, "paper.2"), line(5, 21 + d, 39, 21 - d, "paper.1", mode="inside", size=2)] + [rect(8, 11, 1, 1, "paper.2")], color="suit.1")] + [group(words(10, 13 + 0, "REFUND", "visor.0"), dy=0)])
    t.tag("fall", [(120, slip(d)) for d in (-2, -1, 0, 1, 2, 1, 0, -1)]); yield t
    t = A.Sheet("audit_case", 32, 36, layers=["line", "body"], line_=None)
    t.tag("shut", [(100, dict(body=A.coffin(16, 5)))]); yield t


def sheets():
    yield from people()
    yield from things()
