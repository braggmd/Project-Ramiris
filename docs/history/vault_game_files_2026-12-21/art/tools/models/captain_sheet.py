"""Warden captains v1 sheet: each captain front, three-quarter and back, then its duel moves; the plain Warden for scale.
Usage: python3 captain_sheet.py <models_dir> <out.jpg>"""
import sys, json, textwrap
from PIL import Image, ImageDraw
from render_glb import font
from beast_sheet import tile
import captain_models as CM
import arena_sheet as AS

SHOTS = {'captain_ysgar': [('challenge', 1.0, 'challenge: "Look at me"'), ('spare', 1.2, 'one mercy'), ('last_stand', 2.0, 'falls standing, cloth held out')],
         'captain_hessa': [('horn', 1.0, 'blows the Herald\'s horn'), ('challenge', 1.0, 'challenge'), ('last_stand', 2.0, 'last stand')],
         'captain_korrund': [('brace', 1.0, 'shield braced'), ('challenge', 1.0, 'challenge'), ('last_stand', 2.0, 'dies braced')]}

def sheet(md, out):
    man = json.load(open(f'{md}/anim/clips.json')); W, H, n = 230, 300, 6
    C = Image.new('RGB', (W * n, 96 + (H + 60) * len(CM.CAPTAINS) + 300 + 190), (20, 22, 26)); d = ImageDraw.Draw(C)
    d.text((16, 14), 'Warden captains  (v1 DRAFT, in-game models)', fill=(232, 184, 80), font=font(26))
    d.text((16, 54), 'Three recurring rivals on the Warden body (every Warden clip plays on them), each with its own silhouette and honour cords.', fill=(200, 196, 186), font=font(14))
    for r, (cid, name, fn, note) in enumerate(CM.CAPTAINS):
        path = f"{md}/{man['foes'][cid]['file']}"; y = 96 + r * (H + 60)
        d.text((8, y), name, fill=(236, 230, 218), font=font(16)); d.text((260, y + 2), textwrap.shorten(note, 165), fill=(150, 156, 170), font=font(12))
        shots = [('EN_warden_idle', 0, 0, 'front'), ('EN_warden_idle', 0, 35, 'three-quarter'), ('EN_warden_idle', 0, 180, 'back')] + [(f'EN_{cid}_{c}', t, 30, lab) for c, t, lab in SHOTS[cid]]
        for i, (cl, t, yaw, lab) in enumerate(shots[:n]):
            C.paste(tile(path, cl, t, W, H, yaw, 8), (i * W, y + 24)); d.text((i * W + 6, y + 26), lab, fill=(232, 184, 80), font=font(12))
    y = 96 + len(CM.CAPTAINS) * (H + 60); AW = W * n // 3
    for i, a in enumerate(('AR_duel_ysgar', 'AR_duel_hessa', 'AR_duel_korrund')):
        C.paste(AS.tile(f'{md}/pieces/{a}.glb', AW, 270, 30, 38, fill=.9), (i * AW, y)); d.text((i * AW + 6, y + 272), AS.NAMES[a], fill=(236, 230, 218), font=font(13))
    y += 300; PW = W * n // 8
    for i, (pid, show, lab) in enumerate([('DU_ysg_bell_frame', ('rings',), 'the bell rings'), ('DU_ysg_standoff_ring', (), 'pack stand-off ring'), ('DU_ysg_cloth_post', ('glow',), 'his cloth tied'),
                                          ('DU_hes_dead_lamp', (), 'dead lamp'), ('DU_hes_trophy_post', (), 'tabard trophies'), ('DU_hes_horn', ('dropped',), 'horn dropped'), ('DU_kor_gate', (), 'the gate he holds'), ('DU_kor_beacon', ('glow',), 'beacon: district lost')]):
        C.paste(AS.tile(f'{md}/pieces/{pid}.glb', PW, 160, show=show), (i * PW, y)); d.text((i * PW + 4, y + 163), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
