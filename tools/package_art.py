"""The icon and the banner of the package: our own drawing, nothing of the game. python tools/package_art.py"""
import math, os, random
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Package')
WALLS = ['#7d9a6c', '#a3945f', '#ad7d57', '#97606b', '#7a6396', '#5f6ea6', '#5488ab', '#6d7c94', '#8b7a8c', '#c0a878']   # ten blocks, from below


def rgb(c): return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))
def mix(a, b, t): return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


def sky(w, h):
    stops = [(0, '#1a1f45'), (.45, '#4a4a86'), (.72, '#d9828a'), (.88, '#ffc98a')]
    im = Image.new('RGB', (1, h))
    for y in range(h):
        t = y / h
        k = max(i for i, s in enumerate(stops) if s[0] <= t)
        a, b = stops[k], stops[min(k + 1, len(stops) - 1)]
        im.putpixel((0, y), mix(rgb(a[1]), rgb(b[1]), (t - a[0]) / max(.001, b[0] - a[0])))
    return im.resize((w, h))


def hills(d, w, h, u):
    for base, high, c, f in ((.86, .035, '#7f7fa0', 2.1), (.90, .04, '#5d8a78', 3.3), (.945, .03, '#47774f', 5.0)):
        d.polygon([(0, h)] + [(x, h * (base - high * math.sin(x / u * f + f) * math.sin(x / u * 1.3))) for x in range(0, w + 8, 8)] + [(w + 8, h)], fill=c)


def cloud(d, x, y, a, c):
    for dx, dy, r in ((-1.5, .1, .5), (-.8, -.15, .75), (0, -.3, .95), (.9, -.1, .7), (1.6, .12, .45)):
        d.ellipse((x + (dx - r) * a, y + (dy - r) * a, x + (dx + r) * a, y + (dy + r) * a), fill=c)


def tower(d, cx, top, foot, wide, r):
    """Ten blocks, each a little narrower; lit windows; the light comes from the left."""
    n, high = len(WALLS), (foot - top) / len(WALLS)
    for k, c in enumerate(WALLS):
        a = wide * (1 - .055 * k) / 2
        y1, y0 = foot - k * high, foot - (k + 1) * high
        c = rgb(c)
        for i in range(12):
            d.rectangle((cx - a + i * a / 6, y0, cx - a + (i + 1) * a / 6 + 1, y1), fill=mix(mix(c, (255, 226, 178), .28 - .02 * i), (22, 24, 58), i * .042))
        d.rectangle((cx - a - wide * .03, y0, cx + a + wide * .03, y0 + high * .16), fill=mix(c, (28, 24, 48), .55))
        d.rectangle((cx - a - wide * .03, y0, cx + a + wide * .03, y0 + high * .05), fill=mix(c, (255, 240, 210), .5))
        for i in range(5):
            if r.random() < .74:
                x, b = cx - a + (i + .5) * a / 2.5, wide * .035
                d.rectangle((x - b, y0 + high * .44, x + b, y0 + high * .80), fill='#ffd978'); d.ellipse((x - b, y0 + high * .44 - b, x + b, y0 + high * .44 + b), fill='#ffd978')
    a = wide * (1 - .055 * n) / 2 + wide * .06
    for i in range(5):
        x = cx - a + i * (2 * a - wide * .12) / 4
        d.rectangle((x, top - high * .3, x + wide * .12, top + 2), fill='#d6be8a')


def faller(d, x, y, a):
    """Somebody on the way down, arms and legs up, the hat after him."""
    line = lambda p, c, t: d.line([(x + px * a, y + py * a) for px, py in p], fill=c, width=int(a * t))
    line([(-.3, .1), (-1.0, -.7)], '#f3c9a0', .34); line([(.3, .1), (1.0, -.7)], '#f3c9a0', .34)
    line([(-.25, -.4), (-.6, -1.25)], '#5a3b2c', .36); line([(.25, -.4), (.6, -1.25)], '#5a3b2c', .36)
    d.ellipse((x - .62 * a, y - .65 * a, x + .62 * a, y + .65 * a), fill='#d8433b')
    d.ellipse((x - .5 * a, y + .35 * a, x + .5 * a, y + 1.35 * a), fill='#f3c9a0')
    for k in (-1.7, -1.2, 1.2, 1.7):
        line([(k, -1.3 + abs(k) * .3), (k, -2.5 + abs(k) * .3)], '#ffffff', .09)


def stars(d, w, h, n, r):
    for _ in range(n):
        x, y, a = r.random() * w, r.random() ** 1.6 * h * .5, h * r.uniform(.0012, .003)
        d.ellipse((x - a, y - a, x + a, y + a), fill='#fff6dc')


def main():
    r = random.Random(4)
    w = h = 1024
    im = sky(w, h); d = ImageDraw.Draw(im)
    stars(d, w, h, 60, r); hills(d, w, h, w)
    cloud(d, 170, 640, 70, '#f2b3a6')
    tower(d, 470, 150, 960, 380, r)
    cloud(d, 260, 760, 84, '#ffe3cc'); cloud(d, 760, 850, 66, '#ffeeda')
    faller(d, 830, 420, 62)
    im.resize((256, 256), Image.LANCZOS).save(os.path.join(HERE, 'icon.png'))

    r = random.Random(8)
    w, h = 3360, 960
    im = sky(w, h); d = ImageDraw.Draw(im)
    stars(d, w, h, 150, r); hills(d, w, h, h)
    cloud(d, 2180, 560, 70, '#e99f9c')
    tower(d, 2640, 90, 925, 330, r)
    cloud(d, 2440, 700, 74, '#ffe0c8'); cloud(d, 2880, 790, 60, '#ffeeda'); cloud(d, 3200, 430, 52, '#b98bb0')
    faller(d, 3010, 330, 50)
    font = lambda n: ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf', n)
    d.text((180, 150), 'Hyrule Below', font=font(262), fill='#fff3d6')
    d.text((190, 500), 'A hundred floors, new every time.', font=font(92), fill='#ffd978')
    d.text((190, 635), 'The way down is quicker.', font=font(84), fill='#ffffff')
    im.resize((1120, 320), Image.LANCZOS).save(os.path.join(HERE, 'banner.png'))


main()
