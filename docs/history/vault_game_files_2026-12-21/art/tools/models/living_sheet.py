"""Living world sheets: townsfolk by place (each job, build a, at work) and wildlife (each species standing, plus the
pose words on a few). Reads the baked anim .glb files back with render_anim and draws with render_glb.render.
Usage: python3 living_sheet.py <models_dir> <folk_out.jpg> <wild_out.jpg>"""
import sys, json, textwrap
import numpy as np
from PIL import Image, ImageDraw
from render_glb import render, font
from render_anim import read, sample, posed_tris

BG = (24, 26, 36)

def pose(path, clip, frac, W, H, S, yaw, cy=None):
    gl, acc = read(path); A = {a['name']: a for a in gl['animations']}; a = A[clip]
    tr = posed_tris(gl, acc, sample(gl, acc, a, a['extras']['seconds'] * frac)); V = np.vstack([x for x, *_ in tr])
    c = np.array([(V[:, 0].max() + V[:, 0].min()) / 2, cy if cy is not None else V[:, 1].max() / 2, (V[:, 2].max() + V[:, 2].min()) / 2])
    return render(tr, W, H, yaw, 6, S, c, bg='#1c1e2a')

def folk_sheet(md, out):
    man = json.load(open(f'{md}/anim/clips_folk.json')); places = man['places']
    W, H, S, lw = 128, 200, 92, 170; n = max(len(p['jobs']) for p in places.values())
    C = Image.new('RGB', (lw + W * n, 90 + (H + 26) * len(places)), BG); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Townsfolk by place  (v1 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 52), 'Each job at its work, in its district\'s colours. Every job has two builds, and skin, hair and height vary per person in the game.', fill=(200, 196, 186), font=font(14))
    for r, (pid, p) in enumerate(places.items()):
        y = 90 + r * (H + 26)
        d.text((12, y + H // 2 - 18), pid.replace('_', ' ').title(), fill=(236, 230, 218), font=font(15))
        for j, ln in enumerate(textwrap.wrap(p['note'], 24)[:3]): d.text((12, y + H // 2 + 2 + 14 * j), ln, fill=(150, 150, 160), font=font(11))
        for i, job in enumerate(p['jobs']):
            k = f'tf_{pid}_{job}_{"a" if i % 2 == 0 else "b"}'; v = man['sets'][k]
            C.paste(pose(f"{md}/{v['file']}", 'TF_work', .35, W, H, S, 28, cy=.95), (lw + i * W, y + 20))
            d.text((lw + i * W + 6, y + 2), job.replace('_', ' '), fill=(232, 184, 80), font=font(12))
    C.save(out, quality=88); return out

def wild_sheet(md, out):
    man = json.load(open(f'{md}/anim/clips_cast.json')); wl = {k: v for k, v in man['sets'].items() if v['kind'] == 'wildlife'}
    W, H, cols = 200, 150, 7; rows = (len(wl) + cols - 1) // cols
    strip = [('red_deer', ['idle', 'graze', 'run', 'lie', 'hunker', 'stun', 'slip']), ('heron', ['perch', 'graze', 'flap', 'glide', 'lie', 'hunker', 'stun'])]
    C = Image.new('RGB', (W * cols, 90 + (H + 22) * (rows + len(strip)) + 30), BG); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Wildlife  (v2 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 52), 'Every species in the ecology table has its own body now. Each plays idle, walk, graze, run or fly, lie (night), hunker (storms), stun, slip and swim.', fill=(200, 196, 186), font=font(14))
    def tile(key, clip, frac):
        v = wl[key]; path = f"{md}/{v['file']}"; gl, acc = read(path); A = {a['name']: a for a in gl['animations']}; a = A[clip]
        tr = posed_tris(gl, acc, sample(gl, acc, a, a['extras']['seconds'] * frac)); V = np.vstack([x for x, *_ in tr])
        top = max(float(V[:, 1].max()), float(np.ptp(V[:, 2])) * .75, .25); S = min(115 / top, 330)
        return render(tr, W, H, 68, 8, S, np.array([0, V[:, 1].max() / 2, (V[:, 2].max() + V[:, 2].min()) / 2]), bg='#1c1e2a')
    for i, (k, v) in enumerate(wl.items()):
        id = k[3:]; names = [c['clip'] for c in v['clips']]; cl = f'WL_{id}_idle' if f'WL_{id}_idle' in names else f'WL_{id}_perch'
        x, y = (i % cols) * W, 90 + (i // cols) * (H + 22)
        C.paste(tile(k, cl, 0), (x, y + 18)); d.text((x + 6, y + 2), id.replace('_', ' '), fill=(236, 230, 218), font=font(13))
    y0 = 90 + rows * (H + 22) + 18
    d.text((16, y0 - 14), 'The pose words, on a red deer and a heron', fill=(232, 184, 80), font=font(15))
    for r, (id, words) in enumerate(strip):
        for i, w in enumerate(words):
            x, y = i * W, y0 + 8 + r * (H + 22)
            C.paste(tile('wl_' + id, f'WL_{id}_{w}', .3), (x, y + 18)); d.text((x + 6, y + 2), w if w != 'perch' else 'idle', fill=(200, 196, 186), font=font(12))
    C.save(out, quality=88); return out

if __name__ == '__main__':
    print(folk_sheet(sys.argv[1], sys.argv[2])); print(wild_sheet(sys.argv[1], sys.argv[3]))
