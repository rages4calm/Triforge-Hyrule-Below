# python tools/sheet.py runs/NAME/shots OUT.png [names]: the floors of an HB_SHEET run on one picture
import sys, glob, os
from PIL import Image, ImageDraw
files = sorted(glob.glob(os.path.join(sys.argv[1], '*.raw')))
want = sys.argv[3].split(',') if len(sys.argv) > 3 else None
seen, tiles = set(), []
for f in files:
    name = os.path.basename(f)[:-4]; kind = name[4:]
    if want and kind not in want or want and kind in seen: continue
    seen.add(kind)
    im = Image.frombuffer('RGBA', (512, 512), open(f, 'rb').read(), 'raw', 'RGBA', 0, 1)
    sky = Image.new('RGBA', (512, 512), (120, 160, 190, 255)); sky.alpha_composite(im)
    d = ImageDraw.Draw(sky); d.text((6, 4), name, fill=(0, 0, 0)); tiles.append(sky.resize((400, 400)))
w = 4; h = (len(tiles) + w - 1) // w
out = Image.new('RGB', (w * 400, h * 400))
for i, t in enumerate(tiles): out.paste(t.convert('RGB'), (i % w * 400, i // w * 400))
out.save(sys.argv[2])
