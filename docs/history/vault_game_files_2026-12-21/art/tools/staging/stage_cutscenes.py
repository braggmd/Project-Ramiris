"""Cutscene staging files (DRAFT, art thread, 2026-12-04): set, light, bodies, beats and camera blocking for the story
thread's cutscenes. Writes data/cutscenes/staging/<id>.json for the game's CutsceneStage (see that file for the format).
The story files keep the words; these only stage them.  Run: python3 stage_cutscenes.py <game>/data/cutscenes/staging"""
import json, os, sys

def P(piece, at, yaw=0, scale=1, state='', name='', clear=None):
    d = {'piece': piece, 'at': at}
    if clear: d['clear'] = clear
    if yaw: d['yaw'] = yaw
    if scale != 1: d['scale'] = scale
    if state: d['state'] = state
    if name: d['name'] = name
    return d

def grid(piece, x0, x1, z0, z1, step, y=0, scale=1):
    out = []; x = x0
    while x <= x1 + 1e-6:
        z = z0
        while z <= z1 + 1e-6: out.append(P(piece, [x, y, z], scale=scale)); z += step
        x += step
    return out

S = {}

# ---- Act 1: Stone Day at the First King's temple (canon A9, Oriid 12/03: Act 1 opens at the temple)
S['cs_1_stone_day'] = {
    'light': 'temple_morning',
    'set': [P('DN_floor_temple', [0, 0, 8], scale=1.25), P('DN_floor_temple', [0, 0, -12], scale=1.25), P('DN_floor_temple', [0, 0, 28], scale=1.25),
            P('DN_light_edge', [0, 0, 31], scale=2.4), P('DN_door_wait', [0, 0, 29.4], scale=1.9),
            *[P('DN_pillar', [x, 0, 27.5], scale=1.7) for x in (-11, -7, 7, 11)],
            P('DN_hand_echo', [-6.5, 0, 21], scale=1.6), P('DN_hand_echo', [6.5, 0, 21], scale=1.6),
            *[P('DN_station_light', [-5.2, 0, z]) for z in (3, 9, 15)],
            P('RG_groves_road_stone', [2.2, 0, 13.6], scale=1.25),
            P('RG_crowns_quarry_face', [-22, 0, 46], 15, 4.5), P('RG_crowns_quarry_face', [20, 0, 50], -10, 5), P('RG_crowns_quarry_face', [0, 0, 62], 0, 7),
            P('RG_crowns_beech', [-14, 0, 6], scale=1.4), P('RG_crowns_beech', [13, 0, 2], scale=1.2), P('RG_crowns_beech', [15, 0, 16], scale=1.5)],
    'cast': {'teen': {'clip': 'HR_ST_wait_queue'}, 'queue': {'clip': 'HR_ST_wait_queue'}, 'keeper': {'clip': 'HR_ST_stand_still', 'pos': [3.2, 0, 13.2], 'yaw': 120}},
    'shots': {'1': {'from': [0, 5, -15], 'to': [0, 4.2, -9], 'look': [0, 8, 30], 'fov': 62},
              '2': {'from': [-7.5, 1.5, 2], 'to': [-7.2, 1.5, 3.2], 'look': [-3, 1.3, 10]},
              '3': {'from': [0.6, 1.5, 8.6], 'look': [2.2, 0.9, 13.6], 'fov': 38}},
}

# ---- Act 2 to 3: six faces on the Council Hall's board
hall = [*grid('AR_alm_floor', -8, 8, -8, 8, 8)]
hall += [P('LU_old_wall_window', [x, y, 5.4], 180) for x in (-7.5, -4.5, 4.5, 7.5) for y in (0, 3.5)]
hall += [P('LU_old_wall_plain', [x, y, 5.4], 180) for x in (-1.5, 1.5) for y in (0, 3.5)]
hall += [P('LU_old_wall_window', [x, y, z], yaw) for x, yaw in ((-9.2, 90), (9.2, -90)) for z in (-6, -3, 0, 3) for y in (0, 3.5)]
S['cs_3_six_faces'] = {
    'light': 'hall_morning',
    'set': hall + [P('VL_board_order', [0, 0, 4.9], 180, 1.3), P('VG_notice_post', [-2.2, 0, 4.9], 180), P('VG_notice_post', [2.2, 0, 4.9], 180)],
    'lamps': [{'at': [0, 3.2, 3.6], 'color': '#ffe0b0', 'energy': 1.2, 'range': 6}],
    'cast': {'adult': {'clip': 'HR_ST_look_up'}, 'aldric': {'clip': 'HR_ST_stand_still'}, 'crowd': {'clip': 'HR_ST_wait_queue', 'pos': [-6, 0, -1], 'yaw': 30}},
    'beats': [{'shot': 3, 'at': 0, 'actor': 'aldric', 'clip': 'HR_ST_address'}, {'shot': 4, 'at': 0, 'actor': 'adult', 'clip': 'HR_ST_stand_still'}],
    'shots': {'1': {'from': [0, 3.2, -7], 'to': [0, 2.6, -4.5], 'look': [0, 1.8, 4.9]}},
}

# ---- the five priest falls: each in its own hall (the boss arenas), kneeling in the wreck of what they did
PRIESTS = {'almoner': ('relief_hall', 'AR_almoner_arena', 'AR_alm_ledger'), 'shepherd': ('pens_dusk', 'AR_shepherd_arena', 'AR_shp_crook_rack'),
           'mender': ('lab_lamp', 'AR_mender_arena', 'AR_mnd_apron'), 'reader': ('stacks_dim', 'AR_reader_arena', 'AR_rdr_book_open'),
           'chandler': ('substation_dark', 'AR_chandler_arena', 'AR_chd_ledger')}
LAMPS = {'almoner': [{'at': [0, 6, 7], 'color': '#ffcf8a', 'energy': 3, 'range': 10}], 'shepherd': [],
         'mender': [{'at': [0.5, 2.6, 4.6], 'color': '#d8e09a', 'energy': 3.5, 'range': 7}],
         'reader': [{'at': [1.2, 1.4, 4.8], 'color': '#ffb060', 'energy': 2.5, 'range': 6}],
         'chandler': [{'at': [-1.5, 3.5, 5], 'color': '#ffd27a', 'energy': 2.4, 'range': 7}]}
PROP_STATE = {'almoner': 'found'}
for pr, (light, arena, prop) in PRIESTS.items():
    S[f'cs_hunt_{pr}_fall'] = {
        'light': light,
        'set': [P(arena, [0, 0, 4]), P(prop, [1.3, 0, 4.7], -35, state=PROP_STATE.get(pr, ''))],
        'lamps': LAMPS[pr],
        'cast': {'priest': {'model': f'priest_{pr}', 'clip': f'BS_{pr}_kneel'}, 'adult': {'clip': 'HR_ST_stand_still'}},
        'beats': [{'shot': 1, 'at': 0, 'actor': 'priest', 'clip': f'BS_{pr}_broken'}, {'shot': 1, 'at': .45, 'actor': 'priest', 'clip': f'BS_{pr}_kneel'}],
        # shot 2 is the object beat (the ledger, the crook, the apron, the book): pull back so it reads beside the kneeling priest
        'shots': {'2': {'from': [2.6, 1.5, 2.3], 'look': [0.8, 0.8, 4.5], 'fov': 46}},
    }

# ---- Cassius falls at his door on the false moon
S['cs_5_cassius_falls'] = {
    'light': 'moon_landing',
    'set': [P('AR_cassius_landing', [0, 0, 12]), P('AR_cas_priest_light', [1.7, 0, 10.9], state='lit', name='candle'), P('AR_cas_coat', [-1.6, 0, 11.2], 15),
            P('CT_wall_curtain', [0, 0, 200], 0, 3.2), P('MH_floor_pale', [0, 0, 6], scale=1)],
    'lamps': [{'at': [1.5, 1.3, 10.4], 'color': '#ffd090', 'energy': 1.6, 'range': 4, }],
    'cast': {'cassius': {'model': 'cassius', 'clip': 'BS_cassius_broken', 'weapon': 'knights_sword', 'pos': [0, 0, 10], 'yaw': 0},
             'adult': {'clip': 'HR_ST_stand_still', 'pos': [0, 0, 6], 'yaw': 180},
             'warden': {'model': 'cult_warden', 'clip': 'EN_warden_idle', 'pos': [0, 28.5, 200], 'yaw': 0}},
    'beats': [{'shot': 1, 'at': .7, 'actor': 'cassius', 'clip': 'BS_cassius_kneel'}, {'shot': 2, 'at': .5, 'piece': 'candle', 'state': 'doused'},
              {'shot': 3, 'at': .55, 'actor': 'warden', 'clip': 'EN_warden_broken'}],
    'shots': {'1': {'from': [2.4, 1.3, 7.6], 'look_actor': 'cassius'}, '2': {'from': [3.4, 1.1, 8.0], 'look': [0.9, 0.8, 10.4], 'fov': 40},
              '3': {'from': [6, 30.5, 192], 'look': [0, 29.6, 200], 'fov': 50}, '4': {'from': [1.4, 1.6, 3.6], 'look_actor': 'adult'}},
}

# ---- the window: the last hall, one whole wall of glass over the dead world
win = [P('AR_cas_floor', [x, 0, z]) for x in (-16, -8, 0, 8, 16) for z in (-8, 0, 8)]
win += [P('CE_window_bay', [x, 0, 14.2], clear=['toon_c3a3448']) for x in (-24, -12, 0, 12, 24)]
win += [P('CE_rib', [-20, 0, z], 0) for z in (-6, 4)] + [P('CE_rib', [20, 0, z], 180) for z in (-6, 4)]
win += [P('CE_planet_view', [-4, -26, 64], 180, 1.5)]   # the dead world fills the glass, its green haven low left of centre
S['cs_5_window'] = {
    'light': 'moon_window',
    'set': win,
    'lamps': [{'at': [0, 6, 12], 'color': '#9a90d0', 'energy': 2.5, 'range': 18}],
    'cast': {'adult': {'clip': 'HR_ST_look_up', 'pos': [0, 0, 11.8], 'yaw': 180}},
    'beats': [{'shot': 2, 'at': .3, 'actor': 'adult', 'clip': 'HR_ST_reach_glass'}, {'shot': 4, 'at': .25, 'actor': 'adult', 'clip': 'HR_ST_look_back'}],
    'shots': {'1': {'from': [0, 3, -9], 'to': [0, 2.6, -4], 'look': [0, 11, 40], 'fov': 80},
              '2': {'from': [-1.8, 2.0, 8.2], 'look': [0, 9, 64], 'fov': 72},
              '3': {'from': [-1.0, 1.9, 10.6], 'look': [-11.5, 23.5, 64], 'fov': 26},
              '4': {'from': [0.9, 1.75, 13.4], 'look_actor': 'adult', 'fov': 45}},
}

# ---- the nine endings: all end in the Celestial's own room on the false moon, the great window over the dead world ahead (+z)
def seal_room(extra=(), tether='lit'):
    r = [P('AR_cas_floor', [x, 0, z]) for x in (-16, -8, 0, 8, 16) for z in (-16, -8, 0, 8, 16, 24)]
    r += [P('CE_window_bay', [x, 0, 30], clear=['toon_c3a3448']) for x in (-24, -12, 0, 12, 24)]
    r += [P('CE_rib', [-22, 0, z], 0) for z in (-10, 4, 18)] + [P('CE_rib', [22, 0, z], 180) for z in (-10, 4, 18)]
    r += [P('CE_planet_view', [-4, -18, 84], 180, 1.9)]
    r += [P('CE_tether_anchor', [-9, 0, 27], 0, state=tether)]
    return r + list(extra)

STAIR = [P('CE_stair_step', [0, i * 1.44, 6 + i * 2.1], 180, state='lit') for i in range(7)] + \
        [P('CE_membrane', [0, 10.1, 19.5], 180, state='open'), P('CE_light_column', [0, 10.1, 19.5])]
def STONE_AT(z): return [P('CE_seal_stone', [0, 0, z], 180, state='held', name='stone')]
STONE = STONE_AT(1.4)
RING = [P('CE_iron_ring', [0, 0, 1.6], 0, state='set', name='ring')]
LAMP = [{'at': [0, 5, 4], 'color': '#b8b0e0', 'energy': 2.2, 'range': 16}]

def ending(light, set_, cast, beats=(), last_light=None, last_shot=None, lamps=LAMP):
    b = list(beats)
    if last_light: b.append({'shot': last_shot, 'at': 0, 'light': last_light})
    return {'light': light, 'set': set_, 'lamps': lamps, 'cast': cast, 'beats': b}

S['cs_end_ascension'] = ending('moon_window', seal_room(STAIR), {'player': {'clip': 'HR_ST_look_up'}},
    [{'shot': 4, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_stand_still'}], 'dawn_gold', 5)
S['cs_end_damnation'] = ending('moon_window', seal_room(STONE, tether='dim'), {'player': {'clip': 'HR_ST_stand_still'}},
    [{'shot': 4, 'at': .2, 'actor': 'player', 'clip': 'HR_ST_kneel_broken'}, {'shot': 3, 'at': 0, 'piece': 'stone', 'state': 'quiet'}], 'ash_grey', 3)
S['cs_end_final_king'] = ending('moon_window', seal_room(STAIR), {'player': {'clip': 'HR_ST_look_up'}},
    [{'shot': 7, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_stand_still'}], 'dawn_gold', 5)
S['cs_end_iron'] = ending('moon_window', seal_room(RING), {'player': {'clip': 'HR_ST_stand_still', 'pos': [-1.1, 0, 0.6], 'yaw': 180}},
    [{'shot': 1, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_reach_glass'}, {'shot': 2, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_stand_still'}], 'dusk_red', 3)
S['cs_end_iron']['shots'] = {'1': {'from': [1.6, 1.3, 0.2], 'look': [0, 0.6, 1.6], 'fov': 45}}
S['cs_end_parting'] = ending('moon_window', seal_room(STONE_AT(3.2)), {'vessel': {'clip': 'HR_ST_kneel', 'pos': [0, 0, 1.9], 'yaw': 180}, 'player': {'clip': 'HR_ST_stand_still', 'pos': [-1.6, 0, 0.6]}},
    [{'shot': 4, 'at': .7, 'actor': 'vessel', 'clip': 'HR_ST_stand_still'}, {'shot': 4, 'at': .5, 'piece': 'stone', 'state': 'quiet'}], 'night_moon', 4)
S['cs_end_redemption'] = ending('moon_window', seal_room(STONE), {'player': {'clip': 'HR_ST_stand_still'}},
    [{'shot': 2, 'at': .1, 'actor': 'player', 'clip': 'HR_ST_bow_head'}, {'shot': 4, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_look_back'}, {'shot': 3, 'at': .5, 'piece': 'stone', 'state': 'quiet'}], 'ash_grey', 4)
S['cs_end_saiya'] = ending('moon_window', seal_room(STAIR), {'saiya': {'clip': 'HR_ST_look_up', 'pos': [0, 10.1, 18], 'yaw': 0}, 'player': {'clip': 'HR_ST_look_up'}},
    [{'shot': 1, 'at': 0, 'actor': 'saiya', 'clip': 'HR_ST_stand_still'}], 'night_moon', 5)
S['cs_end_saiya']['set'].append(P('CE_crescent_pin', [-1.6, 9.26, 18.0], 0, 4))   # on the top step, outside the light column (scaled up so it reads)
S['cs_end_saiya']['shots'] = {'4': {'from': [-3.6, 10.3, 16.2], 'look': [-1.6, 9.3, 18.0], 'fov': 28}}   # low beside the column, on the pin
S['cs_end_unmaking'] = ending('moon_window', seal_room(STONE, tether='dim'), {'player': {'clip': 'HR_ST_look_up'}},
    [{'shot': 5, 'at': 0, 'actor': 'player', 'clip': 'HR_ST_go_down'}, {'shot': 2, 'at': .4, 'light': 'ash_grey'}], 'white_void', 5)
S['cs_end_watch'] = ending('moon_window', seal_room(STONE_AT(1.5)), {'player': {'clip': 'HR_ST_kneel', 'pos': [0, 0, 0.1], 'yaw': 180}},
    [{'shot': 4, 'at': .3, 'actor': 'player', 'clip': 'HR_ST_stand_still'}, {'shot': 2, 'at': .6, 'piece': 'stone', 'state': 'quiet'}], 'night_moon', 3)

# ---- Act 1: the awakening at the stone (anchored on the player, so the Stone Day set is laid out round them)
def shift(items, dx, dz):
    out = []
    for it in items:
        d = dict(it); d['at'] = [it['at'][0] + dx, it['at'][1], it['at'][2] + dz]; out.append(d)
    return out
_temple = [x for x in S['cs_1_stone_day']['set'] if x['piece'] not in ('RG_groves_road_stone',) and x['at'] != [-14, 0, 6]]   # that beech blocks the look west
S['cs_1_awakening'] = {
    'light': 'temple_morning',
    'set': shift(_temple, -2.2, -12.7) + [P('RG_groves_road_stone', [0, 0, 0.9], 180, 1.25),
            # the Observatory, small on the western ridge: a Citadel round tower stands in until it has its own piece
            P('RG_crowns_observatory', [-72, 0, 40], 200, 1.0),
            # the hand only (Oriid 12/02): the King's forearm and flame, pointing west; his body stays out of the scene
            P('DN_king_flame', [0, 1.35, 5.6], 90, 1.6)],
    'lamps': [{'at': [0, 1.4, 5.6], 'color': '#ff9a4a', 'energy': 2.6, 'range': 5}],
    'cast': {'teen': {'clip': 'HR_ST_reach_glass'}, 'keeper': {'clip': 'HR_ST_stand_still'}, 'king_hand': {'clip': 'HR_ST_stand_still', 'pos': [0, -60, 6]}},
    'beats': [{'shot': 3, 'at': 0, 'actor': 'teen', 'clip': 'HR_ST_look_up'}, {'shot': 5, 'at': 0, 'actor': 'teen', 'clip': 'HR_ST_look_back'},
              {'shot': 5, 'at': 0, 'actor': 'keeper', 'clip': 'HR_ST_bow_head'}],
    'shots': {'3': {'from': [0.4, 1.5, 3.4], 'look': [0, 1.5, 5.6], 'fov': 38}, '4': {'from': [-9, 3.5, -14], 'look': [-72, 12, 40], 'fov': 30}},
}

# the planet view changes with the ending: an overlay on the same frame, hidden until its shot
PV = {'cs_end_ascension': ('CE_pv_green_wide', 5, .2), 'cs_end_final_king': ('CE_pv_green_wide', 5, .3), 'cs_end_damnation': ('CE_pv_dark', 1, .5),
      'cs_end_unmaking': ('CE_pv_dark', 2, .5), 'cs_end_watch': ('CE_pv_seam_white', 3, .5), 'cs_end_parting': ('CE_pv_seam_white', 4, .3),
      'cs_end_redemption': ('CE_pv_seam_grey', 3, .4), 'cs_end_saiya': ('CE_pv_tear', 5, .2)}
for cid, (pv, shot, at) in PV.items():
    S[cid]['set'].append(P(pv, [-4, -18, 84], 180, 1.9, state='gone', name='planet_change'))
    S[cid]['beats'].append({'shot': shot, 'at': at, 'piece': 'planet_change', 'state': 'idle'})

if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for k, v in S.items():
        with open(f'{out}/{k}.json', 'w') as f:
            f.write('// [DRAFT - art thread 12/04] staging for ' + k + ' (stage_cutscenes.py in the vault). Words stay in ../' + k + '.json.\n')
            json.dump(dict(id=k, **v), f, indent=1)
    print(len(S), 'staged')
