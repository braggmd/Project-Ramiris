"""Boss lineup sheet: the five priests and Cassius side by side, each standing (idle) and in one key move.
Reads the baked anim/*.glb back with render_anim and draws with render_glb.render.
Usage: python3 boss_lineup.py <models_dir> <out.jpg>"""
import sys, json
import numpy as np
from PIL import Image, ImageDraw
from render_glb import load_glb, render, font
from render_anim import read, sample, posed_tris

BOSSES = [  # set, name, role line, key move clip, label
    ('priest_almoner', 'Ysolde Varn, the Almoner', 'Charity; purse and ledger', 'BS_almoner_debt_chain', 'debt chain'),
    ('priest_shepherd', 'Radomir Kessel, the Shepherd', 'Humility; crook and chain', 'BS_shepherd_crook_swing', 'crook swing'),
    ('priest_mender', 'Baltasar Ondrák, the Mender', 'Kindness; scalpel and flask', 'BS_mender_scalpel_cut', 'scalpel cut'),
    ('priest_reader', 'Konstantin Ruhl, the Reader', 'Diligence; page blade and book', 'BS_reader_seal_word', 'seal word'),
    ('priest_chandler', 'Mathilde Saur, the Chandler', 'Temperance; wick pole and candle', 'BS_chandler_lamps_out', 'lamps out'),
    ('cassius', 'Cassius', 'Archon of the Cult; First War blade', 'BS_cassius_hand_of_five', 'hand of five'),
]
HIT = ('hit', 'catch', 'ring', 'release', 'pull_start', 'grab', 'cast', 'call', 'eclipse_start')

def tile(md, man, set_id, clip, t_of, W, H, S, yaw):
    v = man['sets'][set_id]; gl, acc = read(f"{md}/{v['file']}"); A = {a['name']: a for a in gl['animations']}
    a = A[clip]; ex = a.get('extras', {}); wid = ex.get('weapon')
    wt = load_glb(f'{md}/weapons/{wid}.glb')[0] if wid else None
    t = t_of(ex); tr = posed_tris(gl, acc, sample(gl, acc, a, t), wt)
    V = np.vstack([x for x, *_ in tr]); cz = (V[:, 2].max() + V[:, 2].min()) / 2; cx = (V[:, 0].max() + V[:, 0].min()) / 2
    return render(tr, W, H, yaw, 6, S, np.array([cx, 1.02, cz]), bg='#1c1e2a')

def hit_t(ex):
    for n, t in ex.get('events', []):
        if n in HIT: return t
    return ex.get('seconds', 1) * .5

def main(md, out):
    man = json.load(open(f'{md}/anim/clips_cast.json'))
    W, H, S = 300, 420, 175; W2, H2, S2 = 300, 330, 125; top = 96
    C = Image.new('RGB', (W * len(BOSSES), top + H + H2 + 120), (24, 26, 36)); d = ImageDraw.Draw(C)
    d.text((18, 16), 'Bosses: the five priests and Cassius  (v1 DRAFT, in-game models and clips)', fill=(232, 184, 80), font=font(26))
    d.text((18, 54), 'Top: standing (idle). Bottom: one key move at its strike. Each priest bears the five-finger mark; Cassius has silver hair and the neck scar.', fill=(200, 196, 186), font=font(15))
    for i, (sid, name, role, clip, lab) in enumerate(BOSSES):
        x = W * i
        idle = [c['clip'] for c in man['sets'][sid]['clips'] if c['clip'].endswith('_idle')][0]
        C.paste(tile(md, man, sid, idle, lambda e: 0.0, W, H, S, 22), (x, top))
        C.paste(tile(md, man, sid, clip, hit_t, W2, H2, S2, 70), (x, top + H))
        d.text((x + 12, top + 8), name, fill=(236, 230, 218), font=font(16 if len(name) > 14 else 20))
        d.text((x + 12, top + H + 8), lab, fill=(232, 184, 80), font=font(15))
        d.text((x + 12, top + H + H2 + 10), role, fill=(200, 196, 186), font=font(13))
        moves = [c['clip'].split('_', 2)[2].replace('_', ' ') for c in man['sets'][sid]['clips'] if not c['clip'].endswith(('_idle', '_broken', '_rest', '_kneel'))]
        y = top + H + H2 + 32
        for j in range(0, len(moves), 3):
            d.text((x + 12, y), ', '.join(moves[j:j + 3]), fill=(150, 150, 160), font=font(12)); y += 17
        if i: d.line([(x, top), (x, C.height - 10)], fill=(46, 48, 64), width=1)
    C.convert('RGB').save(out, quality=90)
    return out

if __name__ == '__main__': print(main(sys.argv[1], sys.argv[2]))
