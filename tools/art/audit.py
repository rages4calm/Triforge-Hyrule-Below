"""Draws Count Taxula with the GD Editor's MCP server and writes his files:
    python audit.py SERVER.exe CONFIG.json CLIENT_FOLDER OUT_FOLDER [PICTURES_FOLDER]
CLIENT_FOLDER holds gde.py and pen.py's folder lies beside it (tools/GdeMcp/client and demo)."""
import math, os, shutil, sys

if __name__ == "__main__":
    client = os.path.abspath(sys.argv[3])
    sys.path[:0] = [client, os.path.join(client, "..", "demo")]
from pen import *

RAMPS = {
    "suit": ["#1E1C34", "#3A3C58", "#5C6480", "#8690A4", "#B8C2C8"],     # grey flannel
    "cape": ["#120C1E", "#261A36", "#3E2C52"],
    "lining": ["#4C1028", "#94203A", "#D44848"],
    "skin": ["#54466A", "#9488A4", "#C8C4CC", "#F0F0E4"],
    "hair": ["#0E0A18", "#221C38", "#4C4870"],
    "visor": ["#0E4A3C", "#2C9A5C", "#9CE88C"],
    "gold": ["#6A3C1C", "#D09438", "#FFE890"],
    "wood": ["#2A1220", "#5A2A30", "#8E4C3C", "#C07E50"],
    "paper": ["#8C8498", "#D4CCC4", "#FCF8EC"],
    "red": "#F03830",
    "white": "#FFFFFF",
}
W, H, FLOOR, CX = 112, 92, 89, 56


def mix(a, b, t): return a + (b - a) * t


# ---- his pieces

def collar(x, y, s=1.0):
    """The two high wings behind his head: dark outside, crimson inside."""
    ops = []
    for k in (-1, 1):
        ops += [poly([(x + k * 2, y + 13), (x + k * 10 * s, y + 11), (x + k * 15 * s, y + 1), (x + k * 18 * s, y - 14), (x + k * 9 * s, y - 5), (x + k * 2, y + 2)], "cape.1"),
                poly([(x + k * 2, y + 12), (x + k * 8.5 * s, y + 10), (x + k * 13 * s, y + 1), (x + k * 15.6 * s, y - 9), (x + k * 8 * s, y - 2), (x + k * 2, y + 3)], "lining.1" if k > 0 else "lining.2"),
                line(x + k * 16.8 * s, y - 10, x + k * 14.4 * s, y + 2, "cape.2")]
    return part(ops, color="cape.0")


def head(x, y, eyes="open", mouth="thin", look=0, sweat=False, visor=True):
    face = part([poly([(x - 7, y - 1), (x - 13, y - 4), (x - 7, y + 5)], "skin.2"), poly([(x + 7, y - 1), (x + 13, y - 4), (x + 7, y + 5)], "skin.1"),
                 ball(x, y - 4, 7.6, 9, "skin", .14), poly([(x - 7.5, y), (x + 7.5, y), (x + 4.5, y + 8), (x + 1.5, y + 11), (x - 1.5, y + 11), (x - 4.5, y + 8)], "skin.2"),
                 poly([(x - 7, y), (x - 1, y), (x - 1, y + 8), (x - 4, y + 7)], "skin.3"), line(x + 5, y + 4, x + 2, y + 9, "skin.1")], color="skin.0")
    hair = part([poly([(x - 8, y - 2), (x - 9, y - 8), (x - 7, y - 14), (x - 3, y - 15), (x, y - 13.5), (x + 3, y - 15), (x + 7, y - 14), (x + 9, y - 8), (x + 8, y - 2), (x + 6, y - 9), (x + 3, y - 10.5), (x, y - 6), (x - 3, y - 10.5), (x - 6, y - 9)], "hair.1"),
                 curve([(x - 7, y - 9), (x - 5.5, y - 12), (x - 3, y - 13)], "hair.2"), line(x + 3, y - 13, x + 5, y - 12, "hair.2")], color="hair.0")
    ops = [face, hair]
    if visor:
        ops.append(part([poly([(x - 8, y - 5), (x + 8, y - 5), (x + 11, y - 2), (x + 4, y - 1), (x - 4, y - 1), (x - 11, y - 2)], "visor.1"), line(x - 7, y - 4, x + 2, y - 4, "visor.2"), line(x + 4, y - 4, x + 6, y - 4, "visor.2")], color="visor.0"))
    ex, ey, l = round(x), round(y) + 1, look
    if eyes in ("open", "wide", "sly"):
        for k in (-1, 1):
            cx = ex + k * 4 - (1 if k < 0 else 0)
            if eyes == "wide":
                ops += [rect(cx - 1, ey - 1, 3, 4, "white"), rect(cx + max(-1, min(1, l)), ey, 1, 2, "red"), line(cx - 1, ey + 3, cx + 1, ey + 3, "skin.0")]
            elif eyes == "sly":
                ops += [rect(cx - 1, ey + 1, 3, 1, "white"), rect(cx + l, ey + 1, 1, 1, "red"), line(cx - 2, ey, cx + 2, ey, "hair.0")]
            else:
                ops += [rect(cx - 1, ey, 3, 3, "white"), rect(cx + l, ey, 1, 2, "red"), line(cx - 1, ey - 1, cx + 1, ey - 1, "hair.0"), rect(cx + l, ey + 2, 1, 1, "lining.0")]
    elif eyes == "shut":
        ops += [line(ex - 6, ey + 1, ex - 3, ey + 1, "hair.0"), line(ex + 3, ey + 1, ex + 6, ey + 1, "hair.0")]
    elif eyes == "x":
        for k in (-5, 4):
            ops.append(px(ex + k - 1, ey - 1, ["r.r", ".r.", "r.r"], {"r": "red"}))
    # the eyeglass on a chain
    if eyes != "x":
        ops.append(px(ex + 2, ey - 1, [".....", "g...g", "g...g", "g...g", ".gGg."] if eyes != "wide" else ["......"], {"g": "gold.1", "G": "gold.2"}))
        ops.append(line(ex + 7, ey + 3, ex + 8, ey + 8, "gold.1"))
    ops += [rect(ex - 1, ey + 2, 2, 2, "skin.1"), rect(ex - 1, ey + 3, 1, 1, "skin.0")]     # nose
    my = ey + 6
    if mouth == "thin": ops += [px(ex - 4, my, ["hhhhhhhh", ".wssssw.", ".w....w."], {"h": "hair.0", "w": "white", "s": "skin.0"})]
    if mouth == "grin": ops += [px(ex - 4, my - 1, ["h......h", "hhhhhhhh", ".wrrrrw.", "..hhhh.."], {"h": "hair.0", "w": "white", "r": "lining.1"})]
    if mouth == "open": ops += [px(ex - 3, my - 1, [".hhhh.", "hwrrwh", "hrrrrh", "hrrrrh", ".hhhh."], {"h": "hair.0", "w": "white", "r": "lining.1"})]
    if mouth == "wave": ops += [px(ex - 4, my, [".h..h..h", "h.hh.hh."], {"h": "hair.0"})]
    if sweat: ops += [px(ex - 13, ey - 6, [".b.", "bbb", "bwb", ".b."], {"b": "#6CB8F0", "w": "white"})]
    return ops


def glove(x, y, d, kind="fist"):
    """A white glove at the end of a sleeve that points d degrees."""
    ops = [ball(x, y, 3.2, 3.2, "paper", .1)]
    a = math.radians(d)
    if kind == "point": ops.append(limb([(x + 2 * math.cos(a), y + 2 * math.sin(a), 1.4), (x + 8 * math.cos(a), y + 8 * math.sin(a), 1)], "paper", .1))
    if kind == "open":
        for o in (-50, -18, 14, 48):
            b = math.radians(d + o)
            ops.append(limb([(x + 2 * math.cos(b), y + 2 * math.sin(b), 1.3), (x + 6.5 * math.cos(b), y + 6.5 * math.sin(b), .9)], "paper", .1))
    return part(ops, color="suit.0")


def arm(sx, sy, ex, ey, hx, hy, r=3.3, kind="fist", bias=0.0):
    d = math.degrees(math.atan2(hy - ey, hx - ex)); a = math.radians(d)
    sleeve = part([limb([(sx, sy, r + .6), (ex, ey, r), (hx, hy, r + .2)], "suit", bias), limb([(hx - 1 * math.cos(a), hy - math.sin(a), r + .3), (hx + .6 * math.cos(a), hy + .6 * math.sin(a), r + .3)], "paper", .1, flat=.5),
                   line(mix(sx, ex, .8) - 3 * math.sin(a), mix(sy, ey, .8), mix(sx, ex, .8) + 3 * math.sin(a), mix(sy, ey, .8), "lining.1", mode="inside", size=2)], color="suit.0")
    return [glove(hx + 4 * math.cos(a), hy + 4 * math.sin(a), d, kind), sleeve]


def coffin(x, y, rot=0, open_=0, s=1.0):
    """His briefcase; x, y: its handle."""
    shape = [(x - 4, y + 3), (x + 4, y + 3), (x + 8, y + 9), (x + 5, y + 25), (x - 5, y + 25), (x - 8, y + 9)]
    inner = [(mix(x, a, .72), mix(y + 14, b, .8)) for a, b in shape]
    ops = [band(shape, "wood", (x - 8, y), (x + 8, y + 25), [3, 2, 2, 1, 1])]
    if open_:
        ops += [poly(inner, "lining.0"), poly([(mix(x, a, .8), mix(y + 15, b, .85)) for a, b in inner], "lining.1")]
        lid = part([band([(p[0] - 14 * open_, p[1] + 2 * open_) for p in shape], "wood", (x - 22, y), (x - 6, y + 25), [2, 1, 1])], color="wood.0")
    else:
        ops += [poly(inner, "wood.1"), band([(a + .8, b + .8) for a, b in inner], "wood", inner[0], inner[3], [3, 2, 2], mode="inside"),
                rect(x - 1, y + 9, 2, 10, "gold.1"), rect(x - 3, y + 11, 6, 2, "gold.1"), rect(x - 1, y + 9, 1, 3, "gold.2")]
    handle = px(round(x) - 3, round(y) - 1, [".gggg.", "g....g", "g....g", "g....g"], {"g": "gold.1"})
    g = part(ops, color="wood.0")
    out = ([lid] if open_ else []) + [handle, g]
    return [group(out, rot=rot, pivot=[x, y])] if rot else out


def paper(points, w=7, marks=True):
    """The receipt: a ribbon through these points."""
    left, right = [], []
    for i, (x, y) in enumerate(points):
        a, b = points[max(0, i - 1)], points[min(len(points) - 1, i + 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]; f = max(.01, math.hypot(dx, dy))
        left.append((x - dy / f * w / 2, y + dx / f * w / 2)); right.append((x + dy / f * w / 2, y - dx / f * w / 2))
    ops = [poly(left + right[::-1], "paper.2")]
    if marks:
        for i in range(1, len(points) - 1):
            (ax, ay), (bx, by) = left[i], right[i]
            ops.append(line(mix(ax, bx, .2), mix(ay, by, .2), mix(ax, bx, .5 + .3 * (i % 2)), mix(ay, by, .5 + .3 * (i % 2)), "lining.1" if i % 4 == 3 else "paper.0", mode="inside"))
    return part(ops, color="suit.1")


def hang(x, y, n=6, step=5, sway=0.0, curl=True):
    p = [(x + sway * math.sin(i * .9) * i * .5, y + i * step) for i in range(n)]
    if curl and p[-1][1] > FLOOR - 8:
        p = [q for q in p if q[1] < FLOOR - 4]; lx = p[-1][0]
        p += [(lx + 3, FLOOR - 3), (lx + 9, FLOOR - 3)]
    return paper(p)


def legs(f, spread=3, lx=0, rx=0, lup=0, rup=0, hip=None):
    top = hip if hip is not None else mix(60, 74, f)
    r = mix(3, 4.4, f); w = mix(spread, 14, f)
    ops = []
    for k, dx, up in ((-1, lx, lup), (1, rx, rup)):
        x = CX + k * w
        ops.append(part([limb([(CX + k * mix(3, 13, f), top, r + .6), (mix(CX + k * mix(3, 13, f), x + dx, .55) + k * .5, mix(top, FLOOR - up, .5), r), (x + dx, FLOOR - 5 - up, r - .5)], "suit", -.12)], color="suit.0"))
        tx = x + dx + k * 2
        ops.append(part([limb([(x + dx - k, FLOOR - 3 - up, 2.5), (tx + k * 5, FLOOR - 2.4 - up, 1.7)], "hair", .1), rect(round(tx + k * 1) - 1, FLOOR - 5 - up, 3, 1, "paper.2")], color="hair.0"))
    return ops


def tails(f, sway=0, spread=0, top=36):
    """The cape behind him, its hem cut like a bat's wing."""
    a, b = mix(9, 26, f), mix(15, 34, f) + spread
    y1 = mix(82, 84, f) - spread * .45
    l, r = CX - b + sway, CX + b + sway
    hem = [(l, y1 + 1)] + [(mix(l, r, t), y1 - d) for t, d in ((.13, 7), (.25, 0), (.38, 7), (.5, 1), (.62, 7), (.75, 0), (.87, 7))] + [(r, y1 + 1)]
    out = [(CX - a, top)] + [(mix(CX - a, l, .6) - 2, mix(top, y1, .5))] + hem + [(mix(CX + a, r, .6) + 2, mix(top, y1, .5)), (CX + a, top)]
    ops = [poly(out, "cape.1"), poly([(mix(CX + sway * .6, x, .8), y - (2 if y > 60 else -2)) for x, y in out], "lining.0")]
    ops += [line(mix(CX - a, l, .15), top + 8, mix(l, r, t), y1 - 2, "lining.1", mode="inside") if t < .5 else line(mix(CX + a, r, .15), top + 8, mix(l, r, t), y1 - 2, "cape.1", mode="inside") for t in (.25, .75)]
    ops += [line(CX - a - 1, top + 3, l + 1, y1 - 3, "cape.2", mode="inside")]
    return part(ops, color="cape.0")


def body(f, lean=0, breath=0):
    """f 0: a pencil in flannel. 1: a ball in the same flannel."""
    if f == 0:
        top, x = 34 + breath, CX + lean
        shape = [(x - 9, top + 2), (x - 4, top - 1), (x + 4, top - 1), (x + 9, top + 2), (x + 8, top + 12), (CX + 6 + lean * .4, top + 21), (CX + 8, 66), (CX + 2, 63), (CX, 60), (CX - 2, 63), (CX - 8, 66), (CX - 6 + lean * .4, top + 21), (x - 8, top + 12)]
        ops = [band(shape, "suit", (x - 9, top), (x + 10, top + 16), [4, 3, 3, 2, 2, 1])]
        for k in (-6, -3.5, 3.5, 6): ops.append(line(x + k, top + 4, CX + k * .9, 64, "suit.2" if k < 0 else "suit.1", mode="inside"))
        ops += [poly([(x - 4, top - 1), (x + 4, top - 1), (CX + lean * .5, top + 17)], "paper.2"), poly([(x - 5, top - 1), (x - 3, top - 1), (CX + lean * .5, top + 18), (CX - 3 + lean * .5, top + 12)], "suit.4"),
                poly([(x + 5, top - 1), (x + 3, top - 1), (CX + lean * .5, top + 18), (CX + 3 + lean * .5, top + 12)], "suit.1"),
                poly([(x - 1.5, top + 1), (x + 1.5, top + 1), (x + 1, top + 4), (x + 2, top + 10), (x, top + 14), (x - 2, top + 10), (x - 1, top + 4)], "lining.1"), rect(round(x) - 1, round(top) + 5, 1, 4, "lining.2"),
                rect(round(CX + lean * .4), 55, 1, 1, "gold.2"), rect(round(CX + lean * .3), 59, 1, 1, "gold.2")]
        return part(ops, color="suit.0")
    rx, ry = mix(14, 38, f), mix(24, 27, f) + breath
    cy = mix(55, 57, f) - breath
    x = CX + lean
    ops = [ball(x, cy, rx, ry, "suit", .02, flat=.15)]
    n = 3 if f > .7 else 2
    for k in range(-n, n + 1):
        if k == 0: continue
        u = k / (n + .75)
        ops.append(curve([(x + rx * u * .55, cy - ry * .85), (x + rx * u, cy), (x + rx * u * .7, cy + ry * .8)], "suit.2" if k < 0 else "suit.1", mode="inside"))
    # the shirt looks out where the jacket no longer closes
    g = mix(3, 8, f)
    ops += [poly([(x - 6, cy - ry), (x + 6, cy - ry), (x + g, cy - ry * .3), (x + g * .9, cy + ry * .55), (x, cy + ry * .95), (x - g * .9, cy + ry * .55), (x - g, cy - ry * .3)], "paper.2", mode="inside"),
            curve([(x - 7, cy - ry), (x - g - 1, cy - ry * .3), (x - g - .5, cy + ry * .5), (x, cy + ry)], "suit.4", mode="inside"), curve([(x + 7, cy - ry), (x + g + 1, cy - ry * .3), (x + g + .5, cy + ry * .5), (x, cy + ry)], "suit.0", mode="inside"),
            line(x + g - 2, cy - ry * .2, x + g - 2, cy + ry * .5, "paper.1", mode="inside", size=2)]
    for i, v in enumerate((-.2, .12, .44)):     # strings that hold it
        ops += [line(x - g, cy + ry * v, x + g, cy + ry * v + 1, "suit.1"), rect(round(x - g) - 1, round(cy + ry * v), 2, 2, "gold.1"), rect(round(x + g), round(cy + ry * v) + 1, 2, 2, "gold.1"), rect(round(x - g) - 1, round(cy + ry * v), 1, 1, "gold.2")]
    ops += [poly([(x - 2, cy - ry + 3), (x + 2, cy - ry + 3), (x + 2.5, cy - ry * .45), (x, cy - ry * .3), (x - 2.5, cy - ry * .45)], "lining.1", mode="inside"), rect(round(x) - 1, round(cy - ry * .8) + 1, 1, 4, "lining.2")]
    return part(ops, color="suit.0")


# ---- a pose

def count(f=0.0, eyes="open", mouth="thin", look=0, lean=0, breath=0, hx=0, hy=0, l=((-4, 11), (-6, 22)), r=((5, 10), (8, 21)), lk="fist", rk="fist", case="hang", ribbon=6, sway=0, spread=0, leg=None,
          capesway=0, sweat=False, dy=0, visor=True, caserot=0, caseopen=0, ribbonto=None, armsfront=True, collars=1.0, tail=True):
    """l, r: elbow and hand from the shoulder (left and right as one sees him). case: hang (left hand), front (before his chest), none."""
    shoulder = (mix(38, 40, f) + breath)
    sx = mix(8.5, 27, f)
    x = CX + lean + hx
    y = mix(22, 23, f) + breath + hy
    lx, ly = CX + lean - sx, shoulder
    rx_, ry_ = CX + lean + sx, shoulder
    lh = (lx + l[1][0], ly + l[1][1]); rh = (rx_ + r[1][0], ry_ + r[1][1])
    ar = mix(2.7, 4.8, f)
    la = arm(lx, ly, lx + l[0][0], ly + l[0][1], *lh, ar, lk, .04); ra = arm(rx_, ry_, rx_ + r[0][0], ry_ + r[0][1], *rh, ar, rk, -.08)
    def tip(e, h):
        a = math.atan2(h[1] - e[1], h[0] - e[0]); return h[0] + 4 * math.cos(a), h[1] + 4 * math.sin(a)
    lt, rt = tip((lx + l[0][0], ly + l[0][1]), lh), tip((rx_ + r[0][0], ry_ + r[0][1]), rh)
    p = dict(cape=[tails(f, capesway, spread)] if tail else [], legs=legs(f, **(leg or {})), body=[body(f, lean, breath)], paper=[], head=[], arms=[], case=[])
    chin = [part([ball(x, y + 11, mix(6, 11, f), mix(3, 5, f), "skin", .02)], color="skin.0")] if f > .3 else []
    p["head"] = [collar(x, y + 2, collars * mix(1, 1.18, f))] + chin + head(x, y, eyes, mouth, look, sweat, visor)
    p["arms"] = la + ra
    if ribbon: p["paper"] = [ribbonto(rt) if ribbonto else hang(rt[0] + 1, rt[1] + 2, ribbon, sway=sway)]
    if case == "hang": p["case"] = coffin(lt[0], lt[1] - 1, caserot, caseopen)
    if case == "front": p["case"] = coffin(CX + lean, shoulder + 0, caserot, caseopen)
    if dy: p = {k: [group(v, dy=dy)] if v else v for k, v in p.items()}
    return p


LAYERS = ["line", "cape", "legs", "body", "head", "paper", "arms", "case", "air"]


class Sheet:
    def __init__(self, name, w=W, h=H, foot=None, layers=LAYERS, ramps=RAMPS, skip=("air",), line_="cape.0"):
        self.name, self.w, self.h, self.foot, self.layers, self.ramps, self.skip, self.line = name, w, h, foot, layers, ramps, skip, line_
        self.tags, self.cels, self.n = [], [], 0

    def tag(self, name, frames, once=False):
        """frames: [(ms, {layer: ops})]"""
        self.tags.append(dict(name=name, times=[t for t, _ in frames], once=once))
        for _, p in frames:
            for l in self.layers[1:]:
                if p.get(l): self.cels.append(cel(self.n, l, p[l]))
            if self.line: self.cels.append(cel(self.n, "line", [outline(self.line, around="all", skip=[x for x in self.skip if x in self.layers])]))
            self.n += 1

    def make(self, s):
        try: s("sprite_delete", quiet=True, name=self.name)
        except Exception: pass
        s("sprite_create", quiet=True, name=self.name, width=self.w, height=self.h, ramps=self.ramps, layers=self.layers, tags=self.tags)
        if self.foot: s("sprite_frames", quiet=True, name=self.name, foot=self.foot)
        for i in range(0, len(self.cels), 40): s("sprite_draw", quiet=True, name=self.name, cels=self.cels[i:i + 40])


from audit_poses import sheets      # (his animations and his papers)

if __name__ == "__main__":
    from gde import Server
    out = sys.argv[4]
    pictures = sys.argv[5] if len(sys.argv) > 5 else None
    only = sys.argv[6].split(",") if len(sys.argv) > 6 and sys.argv[6] else None
    with Server(sys.argv[1], "--config", sys.argv[2]) as s:
        try: s("project_create", quiet=True, folder="Audit", id="AuditArt", title="Count Taxula", author="Hyrule Below", description="Drawings of a boss.")
        except Exception: s("project_open", quiet=True, folder="Audit")
        for sheet in sheets():
            if only and sheet.name not in only: continue
            sheet.make(s)
            if pictures: s("sprite_preview", save=os.path.join(pictures, sheet.name + ".png"), name=sheet.name, ground="stone", quiet=True)
            path = s("sprite_info", quiet=True, name=sheet.name)
            print(path[:300])
