"""Preview sheets for proxy sets v2 (cast, Keepers, level pieces). Reads the .glb files back. Uses render_glb.render."""
import math
import numpy as np
from PIL import Image, ImageDraw
from render_glb import load_glb, render, font

BG = (28, 30, 42)
def lineup(items, out, S=150, Hpx=None, yaw=25, bar=1.75):
    """items: [(name, path)] drawn side by side at one scale with a 1.75 m bar"""
    loaded = [(n, load_glb(p)[0]) for n, p in items]
    top = max(np.vstack([t for t, *_ in tr])[:, 1].max() for _, tr in loaded)
    Hpx = Hpx or int((top + .3) * S) + 20; x = 70; tiles = []
    for n, tr in loaded:
        V = np.vstack([t for t, *_ in tr]); wpx = int(max(1.0, max(np.ptp(V[:, 0]), np.ptp(V[:, 2])) + .3) * S)
        cy = Hpx / 2 / S - .12
        im = render(tr, wpx, Hpx, yaw, 4, S, np.array([(V[:, 0].max() + V[:, 0].min()) / 2, cy, (V[:, 2].max() + V[:, 2].min()) / 2]))
        tiles.append((n, im, x)); x += wpx + 10
    R = Image.new('RGB', (x + 20, Hpx + 50), BG); d = ImageDraw.Draw(R)
    for n, im, xx in tiles: R.paste(im, (xx, 0)); d.text((xx + 6, Hpx + 12), n, fill=(236, 230, 218), font=font(15))
    gy = Hpx - int(.12 * S); d.line([(28, gy), (28, gy - int(bar * S))], fill=(232, 184, 80), width=4); d.text((10, Hpx + 30), f'{bar} m', fill=(232, 220, 200), font=font(13))
    R.save(out)

def turn(path, out, yaws=(30, 90, 180), W=420, Hh=600):
    tr, _ = load_glb(path); V = np.vstack([t for t, *_ in tr]); top = V[:, 1].max(); span = max(np.ptp(V[:, 0]), np.ptp(V[:, 2]))
    S = min(540 / max(2.0, top + .3), 380 / max(.8, span)) * .92; ctr = np.array([0, top / 2 + .05, 0]); ims = []
    for y in yaws:
        im = render(tr, W, Hh, y, 6, S, ctr); d = ImageDraw.Draw(im); gy = Hh / 2 + int(ctr[1] * S)
        d.line([(18, gy), (18, gy - int(1.75 * S))], fill=(232, 184, 80), width=3); d.text((24, gy - int(1.75 * S)), '1.75 m', fill=(232, 220, 200), font=font(13)); ims.append(im)
    C = Image.new('RGB', (W * len(yaws), Hh)); [C.paste(im, (W * i, 0)) for i, im in enumerate(ims)]; C.save(out)

def piece(path, out, W=520, Hh=400, yaw=-35, pitch=24):
    """auto-framed 3/4 view with a 1.75 m person bar"""
    tr, _ = load_glb(path); V = np.vstack([t for t, *_ in tr]); ctr = (V.max(0) + V.min(0)) / 2
    cy, sy, cp, sp = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    R = np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); P = (V - ctr) @ R.T
    S = min((W - 70) / max(.1, np.ptp(P[:, 0])), (Hh - 50) / max(.1, np.ptp(P[:, 1]))); pc = (P.max(0) + P.min(0)) / 2
    ctr2 = ctr + R.T @ np.array([pc[0], pc[1], 0])
    im = render(tr, W, Hh, yaw, pitch, S, ctr2); d = ImageDraw.Draw(im)
    bh = 1.75 * S
    if bh < Hh - 30: d.line([(16, Hh - 20), (16, Hh - 20 - int(bh))], fill=(232, 184, 80), width=3); d.text((22, Hh - 20 - int(bh)), '1.75 m', fill=(232, 220, 200), font=font(12))
    else: d.text((10, Hh - 22), f'1.75 m = {int(bh)} px', fill=(232, 220, 200), font=font(12))
    im.save(out)
