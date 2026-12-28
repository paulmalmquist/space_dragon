import sys, glob
from PIL import Image, ImageDraw
src, out, cols = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
names = sorted({p.split('/')[-1].rsplit('-', 1)[0] for p in glob.glob(src + '/*.png')})
tw, th = 320, 208
sheet = Image.new('RGB', (len(cols) * tw, len(names) * th), 'white'); d = ImageDraw.Draw(sheet)
for r, n in enumerate(names):
    for c, v in enumerate(cols):
        try: t = Image.open(f'{src}/{n}-{v}.png').convert('RGB')
        except FileNotFoundError: continue
        t.thumbnail((tw, th)); sheet.paste(t, (c * tw, r * th)); d.text((c * tw + 4, r * th + 4), f'{n} {v}', fill='red')
sheet.save(out, quality=82)
