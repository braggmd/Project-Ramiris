"""Pose sheets for the baked clips: reads anim/*.glb back, samples each glTF animation (linear, nlerp), applies the node
rotations and translations, hangs the clip's weapon on RightHandGrip, and draws the key frames with render_glb.render.
Usage: python3 render_anim.py <models_dir> <img_dir>"""
import sys, os, json, struct, math
import numpy as np
from PIL import Image, ImageDraw
from render_glb import load_glb, render, font

def read(path):
    b = open(path, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; gl = json.loads(b[20:20 + jl]); bn = b[20 + jl + 8:]
    def acc(i):
        a = gl['accessors'][i]; v = gl['bufferViews'][a['bufferView']]; k = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}[a['type']]
        return np.frombuffer(bn, np.float32, a['count'] * k, v['byteOffset']).reshape(-1, k) if k > 1 else np.frombuffer(bn, np.float32, a['count'], v['byteOffset'])
    return gl, acc

def qm(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def sample(gl, acc, anim, t):
    """-> {node index: {'rotation': q, 'translation': v}}"""
    out = {}
    for ch in anim['channels']:
        s = anim['samplers'][ch['sampler']]; T = acc(s['input']); V = acc(s['output'])
        i = int(np.searchsorted(T, t, 'right')) - 1
        if i < 0: v = V[0]
        elif i >= len(T) - 1: v = V[-1]
        else:
            u = (t - T[i]) / (T[i + 1] - T[i]); v = V[i] * (1 - u) + V[i + 1] * u
        out.setdefault(ch['target']['node'], {})[ch['target']['path']] = np.array(v, float)
    return out

def posed_tris(gl, acc, pose, weapon=None):
    tris = []; grip = {}
    def walk(i, R0, o0):
        n = gl['nodes'][i]; p = pose.get(i, {})
        t = p.get('translation', np.array(n.get('translation', [0, 0, 0]), float)); r = p.get('rotation', np.array(n.get('rotation', [0, 0, 0, 1]), float))
        sc = p.get('scale', np.array(n.get('scale', [1, 1, 1]), float))
        o = o0 + R0 @ t; R = R0 @ qm(r) @ np.diag(sc)
        if 'mesh' in n:
            for pr in gl['meshes'][n['mesh']]['primitives']:
                pos = acc(pr['attributes']['POSITION']) @ R.T + o; m = gl['materials'][pr['material']]
                tt = m['extras']['ramiris_toon']
                for tri in pos.reshape(-1, 3, 3): tris.append((tri, tt['color'], tt['shade'], 'emissiveFactor' in m))
        if n.get('name') in ('RightHandGrip', 'LeftHandGrip'): grip[n['name']] = (R, o)
        for c in n.get('children', []): walk(c, R, o)
    walk(gl['scenes'][0]['nodes'][0], np.eye(3), np.zeros(3))
    if weapon is not None and 'RightHandGrip' in grip:
        R, o = grip['RightHandGrip']
        for tri, c, s, e in weapon: tris.append((tri @ R.T + o, c, s, e))
    return tris

def sheet(path, clip_names, out, wdir, frames_of, yaw=78, S=150, W=230, Hh=330, title_of=None):
    gl, acc = read(path); A = {a['name']: a for a in gl.get('animations', [])}; rows = []
    for nm in clip_names:
        a = A[nm]; ex = a.get('extras', {}); wid = ex.get('weapon'); wt = load_glb(f'{wdir}/{wid}.glb')[0] if wid else None
        tiles = []
        for lab, t in frames_of(ex):
            tr = posed_tris(gl, acc, sample(gl, acc, a, t), wt); V = np.vstack([x for x, *_ in tr])
            root_z = (V[:, 2].max() + V[:, 2].min()) / 2
            cy = (Hh / 2 - 30) / S
            im = render(tr, W, Hh, yaw, 6, S, np.array([0, cy, root_z])); d = ImageDraw.Draw(im)
            d.text((8, 8), lab, fill=(236, 230, 218), font=font(13)); d.text((8, Hh - 20), f'{t:.3f} s', fill=(200, 196, 186), font=font(12))
            gy = Hh / 2 + int(cy * S); d.line([(0, gy), (W, gy)], fill=(70, 72, 96), width=1)
            tiles.append(im)
        rows.append(((title_of or (lambda e: e.get('clip')))(ex), tiles))
    n = max(len(t) for _, t in rows); C = Image.new('RGB', (W * n, (Hh + 30) * len(rows)), (28, 30, 42)); d = ImageDraw.Draw(C)
    for r, (title, tiles) in enumerate(rows):
        y = r * (Hh + 30); d.text((10, y + 7), title, fill=(232, 184, 80), font=font(15))
        for i, im in enumerate(tiles): C.paste(im, (W * i, y + 30))
    C.save(out)

def main(md, od):
    man = json.load(open(f'{md}/anim/clips.json')); made = []
    pk = lambda e: [(k[0], k[2]) for k in e['keys']]
    groups = {}
    for c in man['player']['clips']:
        if c['loop']: continue
        groups.setdefault(c['string'], []).append(c['clip'])
    for g, names in groups.items():
        out = f'{od}/anim_player_{g}.png'; sheet(f"{md}/{man['player']['file']}", names, out, f'{md}/weapons', pk, title_of=lambda e: f"{e['clip']}  ({e['frames']} f, {e['move']})"); made.append(out)
    def foe_frames(e):
        T = e['seconds']; ev = dict((k, v) for k, v in e['events'])
        if e['state'] in ('windup', 'perilous'):
            return [('start', 0), (e['state'], ev['glint_start'] + 6 / 60), ('hit', ev['hit']), ('end', T)]
        if e['state'] == 'broken': return [('start', 0), ('drop', .2), ('sway', 1.1), ('end', T)]
        if e['state'] == 'finisher': return [('broken', 0), ('impact', .18), ('down', .5)]
        return [('t0', 0), ('mid', T / 2)]
    for fam, f in man['foes'].items():
        out = f'{od}/anim_foe_{fam}.png'
        S = 150 * min(1.0, 2.0 / max(1.6, json.load(open(f"{md}/anim/clips.json"))['foes'][fam].get('h', 1.8)))
        sheet(f"{md}/{f['file']}", [c['clip'] for c in f['clips'] if c['state'] in ('windup', 'perilous', 'broken', 'finisher')], out, f'{md}/weapons', foe_frames, S=105, W=200, Hh=330,
              title_of=lambda e: f"{e['clip']}  ({e['seconds']} s)"); made.append(out)
    return made

def cast_frames(e):
    T = e['seconds']
    if e.get('loop'): return [('start', 0), ('mid', T / 2)]
    ts = [('start', 0)]
    for n, t in e['events']:
        if n in ('glint_start', 'tell_perilous', 'tell_ordinary', 'tandem_window_close', 'broken_close', 'held_end', 'mend_end', 'pull_end', 'blast_end'): continue
        if all(abs(t - x) > .05 for _, x in ts): ts.append((n.replace('_', ' '), t))
    ts = ts[:4]
    if len(ts) == 1: ts.append(('mid', T / 2))
    if all(abs(T - x) > .05 for _, x in ts): ts.append(('end', T))
    return ts

def main_cast(md, od, sets=None):
    man = json.load(open(f'{md}/anim/clips_cast.json')); made = []
    for k, v in man['sets'].items():
        if sets and k not in sets: continue
        names = [c['clip'] for c in v['clips']]
        H = 1.0 if v['kind'] in ('companion', 'boss') and k != 'celestial_puppet' else None
        gl, _ = read(f"{md}/{v['file']}")
        # scale tiles to the rig: tall Keepers and bison need a smaller scale
        V = np.vstack([t for t, *_ in load_glb(f"{md}/{v['file']}")[0]]); top = max(1.0, float(V[:, 1].max())); span = float(np.ptp(V[:, 2])) if v['kind'] == 'wildlife' else 1
        S = min(150, 250 / top, 190 / max(span, .1)); out = f'{od}/anim_{k}.png'
        if k == 'celestial_puppet': S = 80
        sheet(f"{md}/{v['file']}", names, out, f'{md}/weapons', cast_frames, S=S, W=230, Hh=330 if top * S < 300 else int(top * S + 40), title_of=lambda e: f"{e['clip']}  ({e['seconds']} s)")
        made.append(out)
    return made

if __name__ == '__main__':
    os.makedirs(sys.argv[2], exist_ok=True); print('\n'.join(main(sys.argv[1], sys.argv[2])))
