"""Labyrinth interior pieces v3 sheet: every piece from level_models3 at three-quarters, grouped by labyrinth.
Usage: python3 lab_sheet.py <pieces_dir> <out.jpg>"""
import sys, math, textwrap
import numpy as np
from PIL import Image, ImageDraw
from render_glb import render, font
from render_anim import read, posed_tris
import level_models as L, level_models2, world_models, region_models, level_models3

def tile(path, W, H):
    gl, acc = read(path); hid = set(gl['nodes'][gl['scenes'][0]['nodes'][0]].get('extras', {}).get('hidden_at_start', []))
    pose = {i: {'scale': np.zeros(3) + 1e-4} for i, n in enumerate(gl['nodes']) if n.get('name') in hid}; tr = posed_tris(gl, acc, pose); V = np.vstack([x for x, *_ in tr])
    ext = max(float(np.ptp(V[:, 1])) / (H * .75), float(max(np.ptp(V[:, 2]), np.ptp(V[:, 0]))) / (W * .62)); c = (V.max(0) + V.min(0)) / 2
    return render(tr, W, H, 35, 22, 1 / max(ext, 1e-3), c, bg='#1c2028')

def sheet(pd, out):
    P = [p for p in L.PIECES if p['fn'].__module__ == 'level_models3' or p['id'].startswith('KC_')]
    W, H, n = 200, 170, 8; rows = math.ceil(len(P) / n)
    C = Image.new('RGB', (W * n, 90 + rows * (H + 34)), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'Labyrinth interiors v3  (DRAFT): the Lamp Cellars, the elements props, and a Keeper dais per power', fill=(232, 184, 80), font=font(22))
    d.text((14, 50), 'Each piece in its default state; moving or changing parts are child nodes. Not to scale across tiles.', fill=(200, 196, 186), font=font(13))
    for i, p in enumerate(P):
        x, y = (i % n) * W, 90 + (i // n) * (H + 34)
        C.paste(tile(f"{pd}/{p['id']}.glb", W, H), (x, y)); d.text((x + 4, y + H + 2), p['id'], fill=(236, 230, 218), font=font(12))
        d.text((x + 4, y + H + 17), textwrap.shorten(p['size'], 34), fill=(140, 146, 160), font=font(10))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
