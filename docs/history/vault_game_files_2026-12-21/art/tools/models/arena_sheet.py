"""Boss arenas v1 sheet: each assembled arena from above at three-quarters, then its pieces with their phase states.
Usage: python3 arena_sheet.py <pieces_dir> <out.jpg>"""
import sys, math, textwrap
import numpy as np
from PIL import Image, ImageDraw
from render_glb import render, font
from render_anim import read, posed_tris
import level_models as L, level_models2, world_models, region_models, arena_models, level_models3 as L3

MAINOFF = {'broken': 'tower', 'swung': 'leaf', 'kicked': 'stand', 'drain': 'sludge', 'pulled': 'lever', 'cut': 'line'}
def tile(path, W, H, yaw=35, pitch=22, show=(), fill=.62):
    gl, acc = read(path)
    pose = {i: {'scale': np.zeros(3) + 1e-4} for i, n in enumerate(gl['nodes']) if (n.get('name') in L3.ALT or n.get('name', '').startswith('light_')) and n.get('name') not in show}
    off = {MAINOFF[w] for w in show if w in MAINOFF}
    pose.update({i: {'scale': np.zeros(3) + 1e-4} for i, n in enumerate(gl['nodes']) if n.get('name') in off})
    tr = posed_tris(gl, acc, pose); V = np.vstack([x for x, *_ in tr])
    ext = max(float(np.ptp(V[:, 1])) / (H * .75), float(max(np.ptp(V[:, 2]), np.ptp(V[:, 0]))) / (W * fill)); c = (V.max(0) + V.min(0)) / 2
    return render(tr, W, H, yaw, pitch, 1 / max(ext, 1e-3), c, bg='#1c1e24')

NAMES = {'AR_almoner_arena': 'The Almoner: the great relief hall', 'AR_shepherd_arena': 'The Shepherd: the pens on the Reach edge', 'AR_mender_arena': 'The Mender: the lab under the Warrenrow digs',
         'AR_reader_arena': 'The Reader: the deep stacks under Inkward', 'AR_chandler_arena': 'The Chandler: the Lumen Ring substation', 'AR_cassius_landing': 'Cassius: the door landing in the false moon',
         'AR_cassius_overtime': 'Cassius Overtime: the farmyard rite (ground greying)',
         'AR_duel_ysgar': 'Ysgar\'s last duel: the plaza edge, the bell', 'AR_duel_hessa': 'Hessa\'s last duel: an unlit district', 'AR_duel_korrund': 'Korrund\'s last duel: the district gate'}
PHASE = [('AR_alm_hostage', (), 'hostage bound'), ('AR_alm_coins', ('lifted',), 'alms storm tell'), ('AR_alm_ledger', ('found',), 'ledger found'), ('AR_shp_pen_gate', (), 'pen gate (barred)'),
         ('AR_shp_chain_post', (), 'the Hulk\'s chain'), ('AR_mnd_vat', (), 'sludge vat'), ('AR_mnd_pool', ('cleansed',), 'pool cleansed (Aqua)'), ('AR_mnd_cage', (), 'Skirler cage'),
         ('AR_rdr_shelf', ('run',), 'unwrite: ink runs'), ('AR_rdr_lectern', (), 'the stolen clause'), ('AR_rdr_seal_ring', ('glow',), 'seal word ring'), ('AR_chd_mains_lamp', ('surge',), 'mains surging'),
         ('AR_chd_lamp_drink', (), 'the lamp she drinks'), ('AR_chd_dawn_ring', ('glow',), 'false dawn'), ('AR_cas_door_seal', ('floodline',), 'seal pull'), ('AR_cas_pillar', ('crack',), 'cover pillar (cracked)'),
         ('AR_cas_five_lights', ('rising',), 'hand of five'), ('AR_cas_seam', ('open',), 'the black seam open'), ('AR_cas_priest_light', ('light_almoner',), 'a living finger\'s light'), ('AR_cas_rite_point', ('glow',), 'Overtime rite point'),
         ('AR_wade_shield_row', (), 'Wade\'s shield row'), ('AR_alm_cauldron', (), 'relief cauldron'), ('AR_shp_awning', (), 'drover\'s awning'), ('AR_shp_bale', (), 'hay bale'), ('AR_shp_watchtower', (), 'pen watchtower'),
         ('AR_alm_kitchen_door', ('swung',), 'kitchen door (she leaves)'), ('AR_alm_ladle', (), 'dropped ladle'), ('AR_mnd_vat', ('drain',), 'tank draining'), ('AR_mnd_tunnel_flood', ('flood',), 'tunnel flooding'),
         ('AR_mnd_apron', (), 'apron over a tank'), ('AR_rdr_written_door', ('glow',), 'the written door'), ('AR_rdr_aisle', (), 'moving aisle'), ('AR_rdr_lectern', ('kicked',), 'lectern kicked over'),
         ('AR_rdr_book_open', (), 'his open book'), ('AR_chd_mains_switch', ('pulled',), 'mains switch pulled'), ('AR_chd_tether', (), 'tether to the roofs'), ('AR_chd_ledger', (), 'her ledger'),
         ('AR_cas_coat', (), 'coat folded on the step'), ('AR_cas_kneel_ring', ('glow',), 'spared priest kneels'), ('AR_cas_overtime_yard', ('grey',), 'farmyard greying')]

AR = math.ceil(len(arena_models.ARENAS) / 3)
def sheet(pd, out):
    W, H = 400, 260; Wp, Hp, n = 200, 160, 8
    rows = math.ceil(len(PHASE) / n)
    C = Image.new('RGB', (W * 3 + 0, 90 + AR * (H + 30) + rows * (Hp + 24) + 20), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'Boss arenas v1 (DRAFT): the five priests\' Stands and Cassius\'s door landing', fill=(232, 184, 80), font=font(22))
    d.text((14, 50), 'Assembled arenas from their AR_ pieces (boss starts at the centre), then phase states. Dusk-lit, grim, toon bands.', fill=(200, 196, 186), font=font(13))
    for i, a in enumerate(arena_models.ARENAS):
        x, y = (i % 3) * W, 90 + (i // 3) * (H + 30)
        C.paste(tile(f'{pd}/{a}.glb', W, H, 30, 42, fill=.9), (x, y)); d.text((x + 6, y + H + 4), NAMES[a], fill=(236, 230, 218), font=font(13))
    y0 = 90 + AR * (H + 30)
    for i, (pid, show, lab) in enumerate(PHASE):
        x, y = (i % n) * (W * 3 // n), y0 + (i // n) * (Hp + 24)
        C.paste(tile(f'{pd}/{pid}.glb', W * 3 // n, Hp, show=show), (x, y)); d.text((x + 4, y + Hp + 3), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
