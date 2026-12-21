"""Beast tribes v2 sheet: each tribe at rest from the side and at three-quarters, its perilous move and its weak point.
Usage: python3 beast_sheet.py <models_dir> <out.jpg>"""
import sys, json, textwrap
from PIL import Image, ImageDraw
from render_glb import font
import numpy as np
from render_glb import render
from render_anim import read, sample, posed_tris

def tile(path, clip, t, W, H, yaw, pitch=12, hide=()):
    gl, acc = read(path); A = {a['name']: a for a in gl['animations']}; a = A[clip]
    pose = sample(gl, acc, a, min(t, a['extras']['seconds']))
    for i, n in enumerate(gl['nodes']):
        if any(n.get('name', '').startswith(h) for h in hide): pose.setdefault(i, {})['scale'] = np.zeros(3) + 1e-4
    tr = posed_tris(gl, acc, pose); V = np.vstack([x for x, *_ in tr])
    ext = max(float(np.ptp(V[:, 1])) / (H * .8), float(max(np.ptp(V[:, 2]), np.ptp(V[:, 0]))) / (W * .8)); S_ = 1 / max(ext, 1e-3)
    c = (V.max(0) + V.min(0)) / 2
    return render(tr, W, H, yaw, pitch, S_, c, bg='#1a1e26')
import beast_models as BM

BG = (20, 22, 26)
SHOTS = {'beast_hollowhorn': [('perilous', .3, 'perilous: drag-hoof'), ('perilous', 1.2, 'the charge'), ('stuck', .5, 'weak point: horns stuck'), ('trip', .6, 'Hoarfrost trip')],
         'beast_stiltwing': [('perilous', .64, 'perilous: rears for the down-strike'), ('perilous', 1.0, 'down-strike'), ('kick', .3, 'under the legs: kick'), ('buckle', .9, 'Thrum: knees buckle')],
         'beast_rimeback': [('perilous', .62, 'perilous: rears'), ('perilous', 1.0, 'rear slam'), ('rattle', .55, 'weak point: spine rattle'), ('broken', .6, 'broken')],
         'beast_brinejaw': [('perilous', .7, 'perilous: jaw unhinged'), ('tail_lash', .6, 'tail lash'), ('idle', 0, 'drying: crust shows'), ('dry', 1.2, 'bone dry: slow, gasping')]}
HIDE = {'beast_brinejaw': ('dry_crust',)}

def sheet(md, out):
    man = json.load(open(f'{md}/anim/clips.json')); W, H, n = 250, 190, 6
    C = Image.new('RGB', (W * n, 96 + (H + 60) * len(BM.BEASTS)), BG); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Beast tribes  (v2 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 54), 'Stitched carcasses with the weak points the fight kits use. Grim hide, staples, black goo, milky eyes. Sizes not to scale across rows.', fill=(200, 196, 186), font=font(14))
    for r, (id, name, fn, kind, note) in enumerate(BM.BEASTS):
        v = man['foes'][id]; path = f"{md}/{v['file']}"; y = 96 + r * (H + 60)
        d.text((8, y), f"{name}  ({v['height_m']} m tall, {v['length_m']} m long)", fill=(236, 230, 218), font=font(16))
        d.text((380, y + 2), textwrap.shorten(note, 150), fill=(150, 156, 170), font=font(12))
        shots = [(f'EN_{id}_idle', 0, 90, 'side'), (f'EN_{id}_idle', 0, 35, 'three-quarter')] + [(f'EN_{id}_{c}', fr, 40, lab) for c, fr, lab in SHOTS[id]]
        dry = lambda lab: 'dry' in lab
        for i, (cl, fr, yaw, lab) in enumerate(shots[:n]):
            C.paste(tile(path, cl, fr, W, H, yaw, 28 if id == 'beast_brinejaw' else 12, () if dry(lab) else HIDE.get(id, ())), (i * W, y + 24)); d.text((i * W + 6, y + 26), lab, fill=(232, 184, 80), font=font(12))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
