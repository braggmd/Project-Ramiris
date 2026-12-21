"""Sea and sky charged fauna sheet: each creature at rest from the side and at three-quarters, then its pose words.
Usage: python3 sea_sheet.py <models_dir> <out.jpg>"""
import sys, json, textwrap
import numpy as np
from PIL import Image, ImageDraw
from render_glb import render, font
from render_anim import read, sample, posed_tris
import sea_models as S

BG = (20, 26, 38)
def tile(path, clip, frac, W, H, yaw, pitch=8):
    gl, acc = read(path); A = {a['name']: a for a in gl['animations']}; a = A[clip]
    tr = posed_tris(gl, acc, sample(gl, acc, a, a['extras']['seconds'] * frac)); V = np.vstack([x for x, *_ in tr])
    ext = max(float(np.ptp(V[:, 1])) / (H * .8), float(max(np.ptp(V[:, 2]), np.ptp(V[:, 0]))) / (W * .8)); S_ = 1 / max(ext, 1e-3)
    c = (V.max(0) + V.min(0)) / 2
    return render(tr, W, H, yaw, pitch, S_, c, bg='#18202e')

def sheet(md, out, only=None):
    man = json.load(open(f'{md}/anim/clips_cast.json'))
    W, H, n = 230, 170, 7
    C = Image.new('RGB', (W * n, 96 + (H + 60) * len(S.SEA)), BG); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Azure Expanse charged fauna  (v1.1 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 54), 'All eight Azure Expanse creatures from canon, each with the living world pose words and its own moves. Sizes not to scale across rows.', fill=(200, 196, 186), font=font(14))
    rows = [x for x in S.SEA if not only or x[0] in only]
    C = Image.new('RGB', (W * n, 96 + (H + 60) * len(rows)), BG); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Azure Expanse charged fauna  (v1.1 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 54), 'All eight Azure Expanse creatures from canon, each with the living world pose words and its own moves. Sizes not to scale across rows.', fill=(200, 196, 186), font=font(14))
    for r, (id, name, kind, o, note) in enumerate(rows):
        v = man['sets']['wl_' + id]; path = f"{md}/{v['file']}"; names = [c['clip'] for c in v['clips']]
        y = 96 + r * (H + 60)
        d.text((8, y), f'{name}  ({v.get("height_m", "")} m)' if False else name, fill=(236, 230, 218), font=font(16))
        d.text((240, y + 2), textwrap.shorten(note, 150), fill=(150, 156, 170), font=font(12))
        first = f'WL_{id}_idle' if f'WL_{id}_idle' in names else f'WL_{id}_perch'
        shots = [(first, 0, 90, 'side'), (first, 0, 35, 'three-quarter')]
        extra = [c for c in names if c not in (first,)]
        pref = {'swim': ['swim', 'run', 'graze', 'hunker', 'fall'], 'drake': ['glide', 'flap', 'attack', 'lie', 'fall'], 'reef': ['walk', 'slam', 'calm', 'hunker', 'stun'],
                'siren': ['sing', 'attack', 'swim', 'lie', 'fall'], 'phantom': ['swim', 'attack', 'ward', 'hurt', 'fall'], 'hulk': ['dormant', 'wake', 'attack', 'guard', 'walk']}[kind]
        if id == 'trench_behemoth': pref = ['attack', 'lure', 'swim', 'hurt', 'fall']
        for w in pref:
            if f'WL_{id}_{w}' in names: shots.append((f'WL_{id}_{w}', .45 if w in ('attack', 'slam') else .3, 40, w))
        for i, (cl, fr, yaw, lab) in enumerate(shots[:n]):
            C.paste(tile(path, cl, fr, W, H, yaw, 32 if kind in ('phantom', 'swim') and lab != 'side' else 8), (i * W, y + 24)); d.text((i * W + 6, y + 26), lab, fill=(232, 184, 80), font=font(12))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2], sys.argv[3].split(',') if len(sys.argv) > 3 else None))
