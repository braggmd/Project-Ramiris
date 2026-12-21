"""Loot models sheet: the eight new weapons, then the fifteen body armours worn on the player proxy (front and back three-quarter).
Usage: python3 loot_sheet.py <loot_out_dir> <player.glb> <out.jpg>"""
import sys, json, textwrap
import numpy as np
from PIL import Image, ImageDraw
from render_glb import load_glb, render, font
import loot_models as LM

BG = (24, 26, 36)
def fit(tris, W, H, yaw, pitch=8):
    V = np.vstack([t for t, *_ in tris]); c = (V.max(0) + V.min(0)) / 2; ext = max(np.ptp(V[:, 1]) / (H * .82), max(np.ptp(V[:, 0]), np.ptp(V[:, 2])) / (W * .82))
    return render(tris, W, H, yaw, pitch, 1 / ext, c, bg='#1c1e2a')

def sheet(d, player, out):
    man = json.load(open(f'{d}/loot_manifest.json')); body, _ = load_glb(player)
    W, H = 190, 300; cols = 8
    rows_a = (len(man['armour']) + cols - 1) // cols
    C = Image.new('RGB', (W * cols, 96 + (H + 40) + rows_a * (H + 40) + 20), BG); dr = ImageDraw.Draw(C)
    dr.text((16, 14), 'Loot models  (v1 DRAFT, in-game proxies)', fill=(232, 184, 80), font=font(26))
    dr.text((16, 54), "The Keepers' seven weapons and Ysgar's Cleaver, then every body armour worn on the player proxy. Foe-made pieces stay grim.", fill=(200, 196, 186), font=font(14))
    for i, w in enumerate(man['weapons']):
        t, _ = load_glb(f"{d}/{w['file']}"); x, y = i * W, 96
        tw = [(tri @ np.array([[1, 0, 0], [0, 1, 0], [0, 0, 1]]).T, c, s, e) for tri, c, s, e in t]
        C.paste(fit(tw, W, H, 12, 4), (x, y + 22)); dr.text((x + 6, y + 2), textwrap.shorten(w['name'], 26), fill=(236, 230, 218), font=font(12))
    for i, a in enumerate(man['armour']):
        t, _ = load_glb(f"{d}/{a['file']}"); x, y = (i % cols) * W, 96 + (H + 40) + (i // cols) * (H + 40)
        C.paste(fit(body + t, W, H, 30), (x, y + 22)); dr.text((x + 6, y + 2), textwrap.shorten(a['name'], 26), fill=(236, 230, 218), font=font(12))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2], sys.argv[3]))
