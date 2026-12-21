"""Clip set 1 for the rigged player body (12/13, DRAFT, Claude). Edits the game's data/anim/rig_clips.json in place:
  * new: HR_loco_jump_rise (take-off to apex), HR_loco_jump_fall (loop, legs reaching), HR_loco_land (0.4 s absorb);
  * weight pass on walk / run / sprint: deeper hip drop at contact, more side sway, a fuller arm swing;
  * weight pass on every right- and left-hand string step (HR_R_* / HR_L_*): the hips sink into the active phase and the
    trunk twist goes 20% further (scaled, so the left set stays the mirror of the right).
Safe to run twice (clips carry "pass": "1213").  Run: python3 clip_set_1213.py <game repo>/data/anim/rig_clips.json"""
import json, sys

P = sys.argv[1]
D = json.load(open(P))
clips = {c['name']: c for c in D['clips']}

def key(u, **v):
    return {'u': u, 'v': v}

NEW = [
    dict(name='HR_loco_jump_rise', unit='time', loop=False, note='12/13 clip set 1: take-off, tuck, apex (arms throw up then open)', keys=[
        key(0.0, ThLX=0.2, KnL=-0.3, ThRX=-0.35, KnR=-0.2, ShLX=1.2, ShRX=1.0, ElL=0.5, ElR=0.5, ShLZ=-0.2, ShRZ=0.2, SpineX=0.05, HeadX=0.0, HipDrop=0.0),
        key(0.22, ThLX=0.95, KnL=-1.5, ThRX=0.1, KnR=-0.9, ShLX=0.8, ShRX=0.6, ElL=0.6, ElR=0.6, ShLZ=-0.35, ShRZ=0.35, SpineX=-0.08, HeadX=0.06, HipDrop=0.0),
        key(0.45, ThLX=0.7, KnL=-1.2, ThRX=0.25, KnR=-1.0, ShLX=0.4, ShRX=0.4, ElL=0.5, ElR=0.5, ShLZ=-0.6, ShRZ=0.6, SpineX=-0.05, HeadX=0.04, HipDrop=0.0)]),
    dict(name='HR_loco_jump_fall', unit='time', loop=True, note='12/13 clip set 1: falling, legs reach for the ground, arms out for balance', keys=[
        key(0.0, ThLX=0.35, KnL=-0.5, ThRX=0.05, KnR=-0.3, ShLX=0.35, ShRX=0.35, ElL=0.35, ElR=0.35, ShLZ=-0.95, ShRZ=0.95, SpineX=-0.04, HeadX=0.1, HipDrop=0.0),
        key(0.3, ThLX=0.3, KnL=-0.45, ThRX=0.1, KnR=-0.35, ShLX=0.42, ShRX=0.28, ElL=0.4, ElR=0.3, ShLZ=-1.02, ShRZ=0.88, SpineX=-0.05, HeadX=0.1, HipDrop=0.0),
        key(0.6, ThLX=0.35, KnL=-0.5, ThRX=0.05, KnR=-0.3, ShLX=0.35, ShRX=0.35, ElL=0.35, ElR=0.35, ShLZ=-0.95, ShRZ=0.95, SpineX=-0.04, HeadX=0.1, HipDrop=0.0)]),
    dict(name='HR_loco_land', unit='time', loop=False, note='12/13 clip set 1: landing, knees take the weight, then stand', keys=[
        key(0.0, ThLX=0.5, KnL=-1.05, ThRX=0.42, KnR=-0.95, ShLX=0.5, ShRX=0.5, ElL=0.7, ElR=0.7, ShLZ=-0.4, ShRZ=0.4, SpineX=-0.3, HeadX=0.2, HipDrop=-0.14),
        key(0.12, ThLX=0.55, KnL=-1.2, ThRX=0.48, KnR=-1.1, ShLX=0.45, ShRX=0.45, ElL=0.75, ElR=0.75, ShLZ=-0.35, ShRZ=0.35, SpineX=-0.34, HeadX=0.22, HipDrop=-0.16),
        key(0.4, ThLX=0.02, KnL=-0.06, ThRX=-0.02, KnR=-0.06, ShLX=0.05, ShRX=0.05, ElL=0.2, ElR=0.2, ShLZ=-0.1, ShRZ=0.1, SpineX=-0.01, HeadX=0.0, HipDrop=-0.01)]),
]
for c in NEW:
    c['pass'] = '1213'
    if c['name'] in clips:
        clips[c['name']].update(c)
    else:
        D['clips'].append(c); clips[c['name']] = c

def weight_loco(c, drop, sway, swing):
    if c.get('pass') == '1213': return
    arms = [k['v'] for k in c['keys']]
    for ch in ('ShLX', 'ShRX'):
        vals = [v[ch] for v in arms if ch in v]
        if not vals: continue
        mean = sum(vals) / len(vals)
        for v in arms:
            if ch in v: v[ch] = round(mean + (v[ch] - mean) * swing, 4)
    for v in arms:
        if 'HipDrop' in v: v['HipDrop'] = round(v['HipDrop'] * drop - 0.008, 4)
        if 'SpineZ' in v: v['SpineZ'] = round(v['SpineZ'] * sway, 4)
    c['pass'] = '1213'

for n, (drop, sway, swing) in {'HR_loco_walk': (1.7, 1.8, 1.15), 'HR_loco_run': (1.5, 1.6, 1.1), 'HR_loco_sprint': (1.4, 1.4, 1.05)}.items():
    if n in clips: weight_loco(clips[n], drop, sway, swing)

STRINGS = ('slash', 'pierce', 'jab', 'blunt', 'unarmed', 'two_')
for c in D['clips']:
    n = c['name']
    if not (n.startswith('HR_R_') or n.startswith('HR_L_')) or not any(s in n for s in STRINGS) or c.get('pass') == '1213': continue
    if c.get('unit') != 'phase': continue
    for k in c['keys']:
        v = k['v']; u = k['u']
        w = max(0.0, 1.0 - abs(u - 1.5) / 0.75)   # peaks mid active phase
        if w <= 0: continue
        v['HipDrop'] = round(v.get('HipDrop', 0.0) - 0.035 * w, 4)
        if 'SpineY' in v: v['SpineY'] = round(v['SpineY'] * (1 + 0.2 * w), 4)
    c['pass'] = '1213'

json.dump(D, open(P, 'w'), indent=1)
print('clips', len(D['clips']), 'new', [c['name'] for c in NEW])
