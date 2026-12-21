#!/usr/bin/env python3
"""All preview images for the proxy page. Usage: python3 render_all.py <models_dir> <img_dir>"""
import sys, os, json
import render_glb, render_anim
from render_sets import lineup, turn, piece
def main(md, od):
    os.makedirs(od, exist_ok=True); render_glb.main(md, od); m = json.load(open(md + '/manifest.json'))
    lineup([(c['name'].split(',')[0], f"{md}/{c['file']}") for c in m['cast']], od + '/cast_lineup.png', S=190)
    lineup([(k['name'], f"{md}/{k['file']}") for k in m['keepers']], od + '/keepers_lineup.png', S=72)
    for c in m['cast'] + m['keepers']: turn(f"{md}/{c['file']}", f"{od}/t_{c['id']}.png")
    for p in m['pieces']:
        big = p['id'] == 'CT_citadel_assembled'
        piece(f"{md}/{p['file']}", f"{od}/p_{p['id']}.png", W=1100 if big else 520, Hh=700 if big else 400, yaw=-30 if big else -35, pitch=18 if big else 24)
    if 'wildlife' in m:
        lineup([(w['name'], f"{md}/{w['file']}") for w in m['wildlife']], od + '/wildlife_lineup.png', S=90, yaw=70)
        for w in m['wildlife']: turn(f"{md}/{w['file']}", f"{od}/t_{w['id']}.png", yaws=(70, 20, 200))
        for b in m['bosses']: turn(f"{md}/{b['file']}", f"{od}/t_{b['id']}.png")
    if 'animations' in m:
        render_anim.main(md, od)
        if 'cast_sets' in m['animations']: render_anim.main_cast(md, od)
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
