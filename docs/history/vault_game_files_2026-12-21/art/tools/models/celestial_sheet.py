"""Celestial final fight v1 sheet: the three tiers assembled, then their pieces (sky things in the stopped world's grey-blue).
Usage: python3 celestial_sheet.py <pieces_dir> <out.jpg>"""
import sys, math
from PIL import Image, ImageDraw
from render_glb import font
import celestial_models
from arena_sheet import tile

NAMES = {'CE_window_room': 'Tier 1: the window room in the false moon',
         'CE_sky_arena': 'Tier 2: the stopped sky (perches and held things placed by the fight)',
         'CE_crater_arena': 'Tier 3: the crater on the Endless Reach'}
PIECES = [('CE_stair_step', ('glow',), 'stair step, socket lit'), ('CE_membrane', (), 'the membrane'), ('CE_iron_ring', ('glow',), 'iron ring, tokens set'), ('CE_seal_stone', ('glow',), 'seal stone, held'),
          ('CE_tether_anchor', (), 'tether line'), ('CE_window_bay', (), 'window bay'), ('CE_rib', (), 'dome rib'), ('CE_hardened_light_pillar', (), 'hardened light pillar'),
          ('CE_planet_view', (), 'the dead planet view'), ('CE_perch_birds', (), 'stopped flock'), ('CE_perch_cloud', (), 'perch: stopped cloud'), ('CE_held_bolt', (), 'held bolt (Volt)'),
          ('CE_held_wave', (), 'held wave (Aqua)'), ('CE_held_flame', (), 'held flame (Pyre)'), ('CE_sky_tear', (), 'the torn sky'), ('CE_rolled_horizon', (), 'rolled horizon')] + \
         [(f'CE_sin_mote_{s}', (), f'{sin} ({s})') for s, (sin, _) in celestial_models.SINS.items()] + [('CE_sin_mote_fold', ('cancel',), 'a mote cancelled')] + \
         [('CE_crater_floor', (), 'crater glass and ash'), ('CE_crater_rim', (), 'frozen rim'), ('CE_reach_watchtower', (), 'Reach tower, cracked'), ('CE_reach_watchtower', ('broken',), 'tower fell'),
          ('CE_frozen_rider', (), 'frozen rider (cover)'), ('CE_frozen_soldier', (), 'frozen soldier')]

def sheet(pd, out):
    W, H, n, Hp = 600, 330, 8, 160; Wp = 2 * W // n
    rows = math.ceil(len(PIECES) / n)
    C = Image.new('RGB', (2 * W, 90 + 2 * (H + 30) + rows * (Hp + 24) + 20), (18, 20, 24)); d = ImageDraw.Draw(C)
    d.text((14, 12), 'The Celestial final fight v1 (DRAFT): the three tiers\' places', fill=(232, 184, 80), font=font(22))
    d.text((14, 50), 'Looks from the Celestial fight and moon prison sheets (12/02). Its body stays the puppet. Stopped things are grey-blue;\nthe seven sin motes take their virtue power\'s colour.', fill=(200, 196, 186), font=font(13))
    for i, a in enumerate(celestial_models.ARENAS):
        x, y = (i % 2) * W, 90 + (i // 2) * (H + 30)
        C.paste(tile(f'{pd}/{a}.glb', W, H, 200 if i == 0 else 30, 16 if i == 0 else 38, fill=.92), (x, y)); d.text((x + 6, y + H + 4), NAMES[a][:92], fill=(236, 230, 218), font=font(12))
    y0 = 90 + 2 * (H + 30)
    for i, (pid, show, lab) in enumerate(PIECES):
        x, y = (i % n) * Wp, y0 + (i // n) * (Hp + 24)
        C.paste(tile(f'{pd}/{pid}.glb', Wp, Hp, show=show), (x, y)); d.text((x + 4, y + Hp + 3), lab, fill=(232, 184, 80), font=font(11))
    C.save(out, quality=88); return out

if __name__ == '__main__': print(sheet(sys.argv[1], sys.argv[2]))
