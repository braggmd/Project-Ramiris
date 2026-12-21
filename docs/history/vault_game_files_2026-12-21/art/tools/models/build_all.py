#!/usr/bin/env python3
"""Build every Ramiris proxy (v1 weapons and Cult foes, v2 cast, Keepers, level pieces, assembled Citadel; v3 human Cult foes, DW/DN/MH/LU pieces,
animation clips in anim/), the manifest and clips.json.
Usage: python3 build_all.py <out_dir>"""
import sys, os, json
import numpy as np
import ramiris_models as RM
from glb_kit import write_glb, iter_parts
from cast_models import build_cast, build_keepers
from level_models import build_pieces, build_citadel
import level_models2  # registers DW_, DN_, MH_, LU_ pieces
import anim_models as AM
import world_models as WM  # registers OW_ pieces
import region_models  # registers RG_ region pieces and SKY_ moons
import region_models2  # v2 (12/04): RG_crowns_, RG_groves_, RG_veil_, RG_farms_
import works_models  # registers the CW_ city works (stages of the 12/04 gold sink)
import verge_models  # registers the VG_ Verge pieces: trade posts, the Rabbit Folk warren, road-event scenes (12/04)
import coast_models  # registers the AZ_ Azure Expanse coast pieces (12/04)
import celestial_models  # registers the CE_ Celestial final fight pieces (12/04)
import staging_props  # cutscene staging props: the Observatory, the King's flame, Saiya's pin (12/04)
import act1_props  # Act 1 props: shelter cot, barrel, speakers crane, Muster post (12/04)
import festival_rooms  # registers the FE_ Festival start rooms, plaza stalls and Lockdown gate (v10, 12/04)
import arena_models  # registers the AR_ boss arena pieces (assembled arenas built below)
import level_models3  # registers the Pyre Lamp Cellars (PY_ v2), the elements thread's props and the KC_ Keeper daises
import anim_cast as AC
from ramiris_models import MATS

def main(out):
    man, _ = RM.main(out)
    for d in ('cast', 'keepers', 'pieces'): os.makedirs(f'{out}/{d}', exist_ok=True)
    def bounds(root):
        V = np.vstack([p.V for p in iter_parts(root)]); return [round(float(x), 2) for x in (V.max(0) - V.min(0))]
    for h in AM.build_human_foes():
        info = write_glb(f"{out}/foes/{h['id']}.glb", h['root'], MATS)
        man['foes'].append(dict(id=h['id'], name=h['name'], height_m=h['H'], file=f"foes/{h['id']}.glb", bones=RM.BONES, weapon=h['weapon'], sockets=['RightHandGrip', 'LeftHandGrip'], note=h['note'], **info))
    os.makedirs(f'{out}/wildlife', exist_ok=True); os.makedirs(f'{out}/bosses', exist_ok=True)
    man['wildlife'] = []
    for w in WM.build_wildlife():
        info = write_glb(f"{out}/wildlife/{w['id']}.glb", w['root'], MATS)
        man['wildlife'].append(dict(id=w['id'], name=w['name'], kind=w['kind'], height_m=w['height_m'], length_m=w['length_m'], file=f"wildlife/{w['id']}.glb", note=w['note'], **info))
    _J, pup = WM.build_puppet(); info = write_glb(f'{out}/bosses/celestial_puppet.glb', pup, MATS)
    man['bosses'] = [dict(id='celestial_puppet', name='The Celestial puppet', height_m=2.0, file='bosses/celestial_puppet.glb', threads=['thread_' + b for b in WM.PUPPET_THREADS],
                          note='Moon-stone body in Cult rags, smooth faceless head, violet emissive threads (4 m, scale Y to reach the dark) from head, hands, shoulders and hips.', **info)]
    man['cast'] = []
    for c in build_cast():
        info = write_glb(f"{out}/cast/{c['id']}.glb", c['root'], MATS)
        man['cast'].append(dict(id=c['id'], name=c['name'], height_m=c['height_m'], default_weapon=c['weapon'], file=f"cast/{c['id']}.glb", sockets=['RightHandGrip', 'LeftHandGrip'], note=c['note'], **info))
    man['keepers'] = []
    for k in build_keepers():
        info = write_glb(f"{out}/keepers/{k['id']}.glb", k['root'], MATS)
        man['keepers'].append(dict(id=k['id'], name=k['name'], power=k['power'], height_m=k['height_m'], file=f"keepers/{k['id']}.glb", note=k['note'], **info))
    man['pieces'] = []
    for p in build_pieces():
        hid = level_models3.hidden(p, p['root'])   # v3: alternate-state child nodes the build hides at the start
        if hid: p['root'].extras['hidden_at_start'] = hid
        info = write_glb(f"{out}/pieces/{p['id']}.glb", p['root'], MATS)
        man['pieces'].append(dict(id=p['id'], kit=p['kit'], size=p['size'], states=p['states'], movers=[c.name for c in p['root'].children], hidden_at_start=hid, bounds_m=bounds(p['root']), file=f"pieces/{p['id']}.glb", note=p['note'], **info))
    for an_ in arena_models.ARENAS:   # v4: the assembled boss arenas
        ar = arena_models.build_arena(an_); info = write_glb(f'{out}/pieces/{an_}.glb', ar, MATS)
        man['pieces'].append(dict(id=an_, kit='arena', size='about 32 x 32', states=[], movers=[], bounds_m=bounds(ar), file=f'pieces/{an_}.glb', note='A boss arena put together from its AR_ pieces (layout in arena_models.py). Boss starts at the centre.', **info))
    for an_ in verge_models.PLACES:   # the Verge places and road-event scenes
        ar = verge_models.build_place(an_); info = write_glb(f'{out}/pieces/{an_}.glb', ar, MATS)
        man['pieces'].append(dict(id=an_, kit='verge', size='place', states=[], movers=[], bounds_m=bounds(ar), file=f'pieces/{an_}.glb', note='A Verge place put together from its VG_ pieces (layout in verge_models.py). Road along X, +Z the near verge.', **info))
    for an_ in coast_models.PLACES:   # the Azure Expanse coast places
        ar = coast_models.build_place(an_); info = write_glb(f'{out}/pieces/{an_}.glb', ar, MATS)
        man['pieces'].append(dict(id=an_, kit='region_coast', size='place', states=[], movers=[], bounds_m=bounds(ar), file=f'pieces/{an_}.glb', note='A coast place put together from its AZ_ pieces (layout in coast_models.py). Sea at +Z.', **info))
    for an_ in celestial_models.ARENAS:   # the Celestial's three tiers
        ar = celestial_models.build_arena(an_); info = write_glb(f'{out}/pieces/{an_}.glb', ar, MATS)
        man['pieces'].append(dict(id=an_, kit='celestial', size='tier place', states=[], movers=[], bounds_m=bounds(ar), file=f'pieces/{an_}.glb', note='A Celestial tier put together from its CE_ pieces (layout in celestial_models.py).', **info))
    import city_landmarks  # the CL_ Lucendra district landmarks and canal bridge (12/10, grounded look)
    for fn in [f for _, f in city_landmarks.LANDMARKS] + city_landmarks.ADDONS:
        lm = fn(); info = write_glb(f'{out}/pieces/{lm.name}.glb', lm, MATS)
        man['pieces'].append(dict(id=lm.name, kit='lucendra_landmark', size=lm.extras['size'], states=['static'], movers=[], bounds_m=bounds(lm), file=f'pieces/{lm.name}.glb', note=lm.extras['note'], **info))
    import labyrinth_hq  # the HF_ Hoarfrost and VL_ Volt labyrinth pieces at the street-lamp ceiling (12/10, grounded look)
    for fn in labyrinth_hq.PIECES + labyrinth_hq.VOLT:
        lp = fn(); info = write_glb(f'{out}/pieces/{lp.name}.glb', lp, MATS)
        man['pieces'] = [x for x in man['pieces'] if x['id'] != lp.name]
        man['pieces'].append(dict(id=lp.name, kit='labyrinth_hq', size=lp.extras.get('size', ''), states=lp.extras.get('states', []), movers=[], bounds_m=bounds(lp), file=f'pieces/{lp.name}.glb', note=lp.extras.get('note', ''), **info))
    cit = build_citadel(); info = write_glb(f'{out}/pieces/CT_citadel_assembled.glb', cit, MATS)
    man['pieces'].append(dict(id='CT_citadel_assembled', kit='citadel', size='about 46 x 60', states=[], movers=[], bounds_m=bounds(cit), file='pieces/CT_citadel_assembled.glb', note='The castle put together from the CT_ pieces (layout in level_models.py). Gate faces +Z.', **info))
    man['materials'] = MATS
    man['piece_rules'] = 'Origin at the floor centre of the piece, Y up, sizes from the labyrinth kit tables on a 2 m grid. Moving parts are child nodes (leaf, gate, handle, blade, deck...) pivoted where they turn. extras.states lists the states the build drives.'
    an = AM.main(out); ac = AC.main(out)
    man['animations'] = dict(clips_file='anim/clips.json', player=an['player']['file'], foes={k: v['file'] for k, v in an['foes'].items()},
                             count=len(an['player']['clips']) + sum(len(v['clips']) for v in an['foes'].values()) + sum(len(v['clips']) for v in ac['sets'].values()),
                             cast_clips_file='anim/clips_cast.json', cast_sets={k: v['file'] for k, v in ac['sets'].items()}, rules=an['rules'] + ' ' + ac['rules'])
    json.dump(man, open(out + '/manifest.json', 'w'), indent=1)
    return man

if __name__ == '__main__':
    m = main(sys.argv[1])
    print({k: len(m[k]) for k in ('weapons', 'foes', 'cast', 'keepers', 'pieces', 'wildlife', 'bosses')}, m['animations']['count'], 'clips')
