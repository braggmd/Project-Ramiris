#!/usr/bin/env python3
"""Preview renderer for the Ramiris proxies: reads the .glb files themselves (so the render proves the file),
z-buffer rasterizes with the same three-band toon rule as toon_band.gdshader. Numpy + Pillow.
Usage: python3 render_glb.py <models_dir> <img_dir>"""
import sys, os, json, struct, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

def load_glb(path):
    b = open(path, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; gl = json.loads(b[20:20 + jl]); bin_ = b[20 + jl + 8:]
    def acc(i):
        a = gl['accessors'][i]; v = gl['bufferViews'][a['bufferView']]
        return np.frombuffer(bin_, np.float32, a['count'] * 3, v['byteOffset']).reshape(-1, 3)
    tris = []
    def walk(i, off):
        n = gl['nodes'][i]; o = off + np.array(n.get('translation', [0, 0, 0]))
        if 'mesh' in n:
            for p in gl['meshes'][n['mesh']]['primitives']:
                pos = acc(p['attributes']['POSITION']) + o; m = gl['materials'][p['material']]['extras']['ramiris_toon']
                emit = 'emissiveFactor' in gl['materials'][p['material']]
                for t in pos.reshape(-1, 3, 3): tris.append((t, m['color'], m['shade'], emit))
        for c in n.get('children', []): walk(c, o)
    walk(gl['scenes'][0]['nodes'][0], np.zeros(3))
    return tris, gl

def hx(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)

def render(tris, W, Hh, yaw, pitch, scale, center, light=(-.45, .75, .5), bg=None, ss=2):
    W2, H2 = W * ss, Hh * ss; img = np.zeros((H2, W2, 3)); img[:] = hx(bg or '#1c1e2a'); z = np.full((H2, W2), -1e9); cov = np.zeros((H2, W2), bool)
    cy, sy, cp, sp = math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Rx = np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]]); R = Rx @ Ry
    L = np.array(light, float); L /= np.linalg.norm(L)
    for t, col, sh, emit in tris:
        n = np.cross(t[1] - t[0], t[2] - t[0]); ln = np.linalg.norm(n)
        if ln < 1e-12: continue
        n /= ln; d = float(n @ L)
        c, s_ = hx(col), hx(sh)
        if emit: rgb = c
        elif d > .45: rgb = c
        elif d > .05: rgb = c * .45 + s_ * .55
        else: rgb = s_
        v = (t - center) @ R.T; nv = n @ R.T
        if nv[2] < 0: continue
        px = W2 / 2 + v[:, 0] * scale * ss; py = H2 / 2 - v[:, 1] * scale * ss; pz = v[:, 2]
        x0, x1 = int(max(0, math.floor(px.min()))), int(min(W2 - 1, math.ceil(px.max()))); y0, y1 = int(max(0, math.floor(py.min()))), int(min(H2 - 1, math.ceil(py.max())))
        if x1 < x0 or y1 < y0: continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        den = (py[1] - py[2]) * (px[0] - px[2]) + (px[2] - px[1]) * (py[0] - py[2])
        if abs(den) < 1e-9: continue
        a = ((py[1] - py[2]) * (X - px[2]) + (px[2] - px[1]) * (Y - py[2])) / den; b = ((py[2] - py[0]) * (X - px[2]) + (px[0] - px[2]) * (Y - py[2])) / den; g = 1 - a - b
        m = (a >= -1e-4) & (b >= -1e-4) & (g >= -1e-4); zz = a * pz[0] + b * pz[1] + g * pz[2]
        sub = z[y0:y1 + 1, x0:x1 + 1]; upd = m & (zz > sub); sub[upd] = zz[upd]
        img[y0:y1 + 1, x0:x1 + 1][upd] = rgb; cov[y0:y1 + 1, x0:x1 + 1] |= upd
    im = Image.fromarray(img.clip(0, 255).astype(np.uint8))
    return im.resize((W, Hh), Image.LANCZOS)

def font(sz):
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'):
        if os.path.exists(f): return ImageFont.truetype(f, sz)
    return ImageFont.load_default()

def main(mdir, odir):
    os.makedirs(odir, exist_ok=True); man = json.load(open(mdir + '/manifest.json')); out = {}
    # weapons: each lying flat, edge up, 3/4 above, at one scale (px per metre) so the row is to scale
    S = 420
    for w in man['weapons']:
        tris, _ = load_glb(mdir + '/' + w['file'])
        T = [(np.array([[p[1], p[0], -p[2]] for p in t]), c, s, e) for t, c, s, e in tris]  # rotate so length runs +X
        V = np.vstack([t for t, *_ in T]); ctr = (V.max(0) + V.min(0)) / 2
        ww = int(max(360, np.ptp(V[:, 0]) * S + 80))
        im = render(T, ww, 220, -18, 22, S, ctr); d = ImageDraw.Draw(im)
        d.line([(30, 205), (30 + int(.1 * S), 205)], fill=(232, 184, 80), width=3); d.text((30 + int(.1 * S) + 8, 196), '10 cm', fill=(232, 220, 200), font=font(14))
        p = f"{odir}/w_{w['id']}.png"; im.save(p); out[w['id']] = p
    # weapon lineup to scale
    lim = []; S2 = 160
    for w in man['weapons']:
        tris, _ = load_glb(mdir + '/' + w['file']); T = [(np.array([[p[1], p[0], -p[2]] for p in t]), c, s, e) for t, c, s, e in tris]
        V = np.vstack([t for t, *_ in T]); ctr = (V.max(0) + V.min(0)) / 2; ctr[0] = V[:, 0].min() + 2.9 / 2 - .05
        lim.append((w, render(T, int(2.9 * S2) + 40, 64, 0, 10, S2, ctr)))
    L = Image.new('RGB', (int(2.9 * S2) + 300, 64 * len(lim) + 70), (28, 30, 42)); d = ImageDraw.Draw(L)
    for i, (w, im) in enumerate(lim):
        L.paste(im, (260, 20 + 64 * i)); d.text((16, 40 + 64 * i), w['name'], fill=(236, 230, 218), font=font(16))
    for m in range(4): x = 260 + 28 + int(m * S2); d.line([(x, 14), (x, 64 * len(lim) + 24)], fill=(70, 72, 90), width=1); d.text((x + 4, 64 * len(lim) + 30), f'{m} m', fill=(200, 196, 186), font=font(14))
    L.save(odir + '/weapons_lineup.png')
    # foes: front 3/4 and side, ground ring, 1.75 m scale bar
    for f in man['foes']:
        tris, _ = load_glb(mdir + '/' + f['file']); V = np.vstack([t for t, *_ in tris]); top = V[:, 1].max(); S3 = 540 / max(2.0, top + .3) * .92
        ctr = np.array([0, top / 2 + .05, 0]); ims = []
        for yaw in (30, 90, 180):
            im = render(tris, 420, 600, yaw, 6, S3, ctr); d = ImageDraw.Draw(im); gy = 300 + int((ctr[1]) * S3)
            d.line([(18, gy), (18, gy - int(1.75 * S3))], fill=(232, 184, 80), width=3); d.text((24, gy - int(1.75 * S3)), '1.75 m', fill=(232, 220, 200), font=font(13))
            ims.append(im)
        C = Image.new('RGB', (1260, 600)); [C.paste(im, (420 * i, 0)) for i, im in enumerate(ims)]; C.save(f"{odir}/f_{f['id']}.png")
    # foe lineup to scale with a 1.75 m person bar
    S4 = 150; R = Image.new('RGB', (1500, 520), (28, 30, 42)); d = ImageDraw.Draw(R); x = 60
    for f in man['foes']:
        tris, _ = load_glb(mdir + '/' + f['file']); V = np.vstack([t for t, *_ in tris]); wpx = int(max(.8, np.ptp(V[:, 0]) + .2) * S4)
        im = render(tris, wpx, 470, 25, 4, S4, np.array([(V[:, 0].max() + V[:, 0].min()) / 2, 470 / 2 / S4 - .1, 0])); R.paste(im, (x, 0)); d.text((x + 8, 480), f['name'], fill=(236, 230, 218), font=font(15)); x += wpx + 14
    d.line([(24, 470 - int(.1 * S4) - 0), (24, 470 - int(.1 * S4) - int(1.75 * S4))], fill=(232, 184, 80), width=4); d.text((10, 485), '1.75 m', fill=(232, 220, 200), font=font(13))
    R = R.crop((0, 0, min(1500, x + 20), 520)); R.save(odir + '/foes_lineup.png')
    return out

if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
