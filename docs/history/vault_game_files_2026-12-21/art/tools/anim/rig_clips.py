"""Remiris HumanRig clips (DRAFT, art thread, 2026-12-03).

Key-pose clips for the game's own character rig (HumanRig: 20 joint channels, radians), after Oriid's notes:
"the player is moving stiffly" and "we need animations for the left and right handed".

Every combat clip is authored for a weapon in the RIGHT hand (W = weapon arm, O = off / power arm, lead foot = left)
and mirrored for a weapon in the LEFT hand. Locomotion clips are hand-free.

Units:
  phase  combat clips: 0..1 windup, 1..2 active (the blade's sweep), 2..3 recover. Frame counts stay with combat
         (WeaponMovesets); the clip only shapes the motion inside each phase.
  cycle  locomotion: 0..1 is one full stride (left foot plant at 0, right at 0.5), sampled from the gait phase.
  time   seconds (idle, stance, turn, block, parry, power press).

Rig signs (HumanRig.Apply; the rig faces -Z): shoulder X + raises the arm forward and up; shoulder Z + swings the
right arm out (left arm out is -); elbow + bends; thigh X + swings the leg forward; knee - bends; spine X - leans
forward; spine Y + turns the chest left (right shoulder forward); spine Z + leans left; hip drop - lowers the hips.

Run: python3 rig_clips.py <out.json>
"""
import json, math, sys

CH = ['HipsX', 'SpineX', 'SpineY', 'ChestX', 'HeadX', 'HeadY', 'ShLX', 'ShLZ', 'ShRX', 'ShRZ', 'ElL', 'ElR',
      'ThLX', 'ThLZ', 'ThRX', 'ThRZ', 'KnL', 'KnR', 'HipDrop', 'SpineZ']
UPPER = {'SpineX', 'SpineY', 'ChestX', 'HeadX', 'HeadY', 'ShLX', 'ShLZ', 'ShRX', 'ShRZ', 'ElL', 'ElR', 'SpineZ'}
LEGS = {'HipsX', 'ThLX', 'ThLZ', 'ThRX', 'ThRZ', 'KnL', 'KnR', 'HipDrop'}

# ---- role names for right-handed authoring: W = weapon arm (right), O = off arm (left); F = lead leg (left),
# B = back leg (right).
def fix(d):
    """R() uses WX/WZ/WE, OX/OZ/OE (Z + = out for both arms), FX/FZ/FK, BX/BZ/BK (Z + = out)."""
    m = {'WX': 'ShRX', 'WZ': 'ShRZ', 'WE': 'ElR', 'OX': 'ShLX', 'OE': 'ElL', 'FX': 'ThLX', 'FK': 'KnL', 'BX': 'ThRX', 'BK': 'KnR', 'BZ': 'ThRZ'}
    out = {}
    for n, v in d.items():
        if n in m: out[m[n]] = v
        elif n == 'OZ': out['ShLZ'] = -v
        elif n == 'FZ': out['ThLZ'] = -v
        elif n == 'Coil': out['SpineY'] = -v
        elif n == 'Look': out['HeadY'] = v
        elif n in CH: out[n] = v
        else: raise KeyError(n)
    return out

def P(**k): return fix(k)

def merge(*ds):
    o = {}
    for d in ds: o.update(d)
    return o

# ---- the fighting stance (right hand): left foot leads, knees soft, weapon forward, off hand up in a loose guard
STANCE = P(WX=.75, WZ=.18, WE=.95, OX=.55, OZ=.22, OE=1.35, FX=.32, FZ=.04, FK=-.38, BX=-.2, BZ=.08, BK=-.42,
           HipDrop=-.07, SpineX=-.08, Coil=.22, Look=.18, HeadX=.06, ChestX=.02, HipsX=0., SpineZ=0.)

def lean(d, x): return merge(d, {'SpineX': d.get('SpineX', 0) + x})

def clip(name, unit, keys, loop=False, events=None, length=None, mask=None, note=''):
    c = {'name': name, 'unit': unit, 'loop': loop, 'keys': [{'u': round(u, 4), 'v': {k: round(v, 4) for k, v in pose.items()}} for u, pose in keys]}
    if events: c['events'] = events
    if length: c['length'] = length
    if mask: c['mask'] = sorted(mask)
    if note: c['note'] = note
    return c

# ---- a string step from five key poses: anticipation, windup (end of windup), strike (end of active), follow
# through, and back to stance. Legs: weight goes back in the windup and drives forward with the lunge.
def step(windup, strike, lunge=0., two=False, follow=None, antic=None, legs=True, heavy=False):
    st = STANCE
    wl = P(FX=.38, FK=-.25, BX=-.32, BK=-.55, HipDrop=-.10) if legs else {}
    sl = P(FX=.42 + .25 * min(lunge, 2), FK=-.42 - .15 * min(lunge, 2), BX=-.35 - .15 * min(lunge, 2), BK=-.18, HipDrop=-.12 - .03 * min(lunge, 2)) if legs else {}
    w = merge(st, wl, fix(windup))
    s = merge(st, sl, fix(strike))
    if two:
        for d in (w, s):
            d['ShLX'] = d['ShRX'] * .92; d['ShLZ'] = -d['ShRZ'] * .6 - .15; d['ElL'] = d['ElR'] + .15
    a = merge(st, {k: st[k] + (w[k] - st[k]) * .35 for k in w}) if antic is None else merge(st, fix(antic))
    f = merge(s, fix(follow)) if follow else merge(s, {k: s[k] + (s[k] - w[k]) * .12 for k in UPPER & s.keys()})
    if two:
        f['ShLX'] = f['ShRX'] * .92; f['ShLZ'] = -f['ShRZ'] * .6 - .15; f['ElL'] = f['ElR'] + .15
    hang = [(0.9, w), (1.0, w)] if heavy else [(1.0, w)]
    keys = [(0., st), (.45, a)] + hang + [(1.45, merge(w, {k: (w[k] + s[k]) / 2 for k in w})), (2.0, s), (2.35, f), (3.0, st)]
    return keys

PHASE_EVENTS = {'windup_end': 1.0, 'hit': 1.5, 'active_end': 2.0}

STRINGS = {
    'slash': [
        ('rising_cut', P(WX=-.35, WZ=.35, WE=.35, Coil=.45, SpineX=.02, Look=.3), P(WX=2.45, WZ=.15, WE=.12, Coil=-.35, SpineX=-.12), .0, {}),
        ('return_cut', P(WX=1.45, WZ=.95, WE=.55, Coil=.75, Look=.4), P(WX=1.35, WZ=-.65, WE=.12, Coil=-.85, SpineX=-.1), .3, {}),
        ('cleave', P(WX=2.95, WZ=.25, WE=1.05, Coil=.5, SpineX=.12, HeadX=-.08), P(WX=-.15, WZ=-.05, WE=.08, Coil=-.55, SpineX=-.38, HeadX=.25), .5, {'heavy': True}),
    ],
    'pierce': [
        ('thrust', P(WX=1.3, WZ=.1, WE=1.75, Coil=.45), P(WX=1.58, WZ=0., WE=0., Coil=-.2, SpineX=-.15), .0, {}),
        ('twin_thrust', P(WX=1.35, WZ=.15, WE=1.6, Coil=.3), P(WX=1.52, WZ=.05, WE=0., Coil=-.25, SpineX=-.16), .4, {}),
        ('driving_lunge', P(WX=1.2, WZ=.1, WE=1.95, Coil=.65, SpineX=.1), P(WX=1.62, WZ=0., WE=0., Coil=-.35, SpineX=-.4), 2.2, {'heavy': True}),
    ],
    'jab': [
        ('jab', P(WX=.85, WZ=.15, WE=1.6, Coil=.25), P(WX=1.1, WZ=.05, WE=.05, Coil=-.15, SpineX=-.06), .0, {}),
        ('jab', P(WX=1.25, WZ=.15, WE=1.6, Coil=.25), P(WX=1.5, WZ=.05, WE=.05, Coil=-.15, SpineX=-.05), .2, {}),
        ('jab', P(WX=1.6, WZ=.15, WE=1.6, Coil=.25), P(WX=1.85, WZ=.05, WE=.05, Coil=-.15, SpineX=-.04), .2, {}),
        ('gut_stab', P(WX=.8, WZ=.2, WE=1.85, Coil=.5, SpineX=.04), P(WX=1.0, WZ=0., WE=.05, Coil=-.42, SpineX=-.32), .6, {'heavy': True}),
    ],
    'blunt': [
        ('bash', P(WX=1.2, WZ=1.05, WE=.8, Coil=.9, Look=.4), P(WX=1.2, WZ=-.5, WE=.2, Coil=-.8, SpineX=-.06), .0, {}),
        ('backhand', P(WX=1.2, WZ=-.6, WE=.8, Coil=-.8), P(WX=1.3, WZ=1.0, WE=.2, Coil=.8, SpineX=-.06), .2, {}),
        ('overhead', P(WX=3.0, WZ=.1, WE=.9, Coil=.1, SpineX=.2, HeadX=-.1), P(WX=.1, WZ=0., WE=.1, Coil=-.05, SpineX=-.42, HeadX=.25), .4, {'two': True, 'heavy': True}),
    ],
    'unarmed': [
        ('punch', P(WX=1.3, WZ=.1, WE=1.8, Coil=.35), P(WX=1.52, WZ=0., WE=0., Coil=-.22, SpineX=-.06), .0, {}),
        ('cross', P(WX=1.2, WZ=.2, WE=1.6, Coil=.5), P(WX=1.5, WZ=-.1, WE=0., Coil=-.45, SpineX=-.1), .2, {}),
        ('kick', P(WX=.6, WZ=.6, WE=1.0, Coil=.3, SpineX=.2), P(WX=.4, WZ=.8, WE=.6, Coil=-.2, SpineX=.3, BX=1.45, BK=-.1, FX=.05, FK=-.25), .3, {'kick': True}),
    ],
}

def strings():
    out = []
    for wcls, steps in STRINGS.items():
        for i, (move, wu, sk, lunge, opt) in enumerate(steps):
            keys = step(wu, sk, lunge, two=opt.get('two', False), heavy=opt.get('heavy', False))
            if opt.get('kick'):   # the kick: the back leg chambers in the windup and snaps out
                keys[2] = (1.0, merge(keys[2][1], P(BX=.9, BK=-1.6, FX=.1, FK=-.3)))
            fin = i == len(steps) - 1
            out.append(clip(f'HR_R_{wcls}_{i + 1}_{move}', 'phase', keys, events=PHASE_EVENTS,
                            note=('finisher; ' if fin else '') + f'{wcls} string step {i + 1}'))
    # Tight grip (two hands): light swing and the charged heavy (the windup holds while charging)
    light = step(P(WX=2.2, WZ=.5, WE=1.0, Coil=.6, SpineX=.05), P(WX=.6, WZ=-.4, WE=.2, Coil=-.6, SpineX=-.2), .2, two=True)
    heavy = step(P(WX=2.95, WZ=.3, WE=1.2, Coil=.7, SpineX=.18, HeadX=-.1), P(WX=-.05, WZ=-.1, WE=.1, Coil=-.65, SpineX=-.45, HeadX=.3), .5, two=True, heavy=True)
    out.append(clip('HR_R_two_light', 'phase', light, events=PHASE_EVENTS, note='Tight grip light swing'))
    out.append(clip('HR_R_two_heavy', 'phase', heavy, events=dict(PHASE_EVENTS, charge_hold=1.0), note='Tight grip heavy; hold u=1 while charging; finisher'))
    return out

def guard_clips():
    st = STANCE
    block = merge(st, P(WX=1.55, WZ=-.25, WE=1.45, OX=1.45, OZ=-.15, OE=1.55, Coil=.08, SpineX=-.12, HeadX=.12, FK=-.5, BK=-.55, HipDrop=-.12))
    breath = merge(block, {'ChestX': .03, 'HipDrop': -.13})
    parry_out = merge(st, P(WX=1.7, WZ=.75, WE=.55, OX=.9, OZ=.45, OE=1.1, Coil=-.35, SpineX=.05, BX=-.4, BK=-.35, FX=.15, FK=-.3, HipDrop=-.08))
    parry_in = merge(st, P(WX=1.5, WZ=-.35, WE=1.2, OX=.8, OZ=.3, OE=1.3, Coil=.2, SpineX=-.05))
    press_a = merge(st, P(OX=1.25, OZ=.15, OE=.9, Coil=-.12))
    press_b = merge(st, P(OX=1.75, OZ=.45, OE=.05, Coil=-.35, SpineX=-.08, Look=-.1))
    stance_b = merge(st, {'ChestX': .035, 'HipDrop': -.085, 'ShRX': st['ShRX'] + .04, 'ShLX': st['ShLX'] + .05})
    return [
        clip('HR_R_block', 'time', [(0, block), (.9, breath), (1.8, block)], loop=True, length=1.8, note='raised guard, weapon across'),
        clip('HR_R_parry', 'time', [(0, st), (.06, parry_in), (.14, parry_out), (.3, merge(parry_out, {'SpineX': -.02})), (.5, st)],
             length=.5, events={'deflect': .14}, note='quick outward beat from the guard'),
        clip('HR_R_power_press', 'time', [(0, st), (.1, press_a), (.2, press_b), (.45, press_b), (.65, st)], length=.65,
             events={'press': .2}, note='the off (power) hand flares forward, palm out; the next swing is the art'),
        clip('HR_R_stance', 'time', [(0, st), (1.2, stance_b), (2.4, st)], loop=True, length=2.4, note='combat stance idle'),
        clip('HR_R_stance_walk', 'cycle', stance_walk(), loop=True, note='guarded shuffle, lead foot stays forward'),
    ]

def stance_walk():
    st = STANCE; keys = []
    for i in range(8):
        u = i / 8; a = u * 2 * math.pi
        keys.append((u, merge(st, P(FX=.32 + .18 * math.sin(a), FK=-.38 - .22 * max(0, math.cos(a)), BX=-.2 - .16 * math.sin(a), BK=-.42 - .22 * max(0, -math.cos(a)),
                                    HipDrop=-.08 - .02 * abs(math.cos(a)), Coil=.22 + .03 * math.sin(a)))))
    keys.append((1.0, keys[0][1]))
    return keys

# ---- locomotion (hand-free): smooth stride cycles with contact, down, passing and up poses
def gait(thigh, knee_sw, knee_st, arm, elbow, lean, bob, twist, hip_tilt, back=False):
    keys = []
    for i in range(16):
        u = i / 16; a = u * 2 * math.pi
        sL = math.sin(a); cL = math.cos(a)
        # left leg forward at u=0.25 (sin peak); swing knee bends while the leg passes under (cos crossing)
        thL = thigh * sL; thR = -thigh * sL
        knL = -(knee_st + knee_sw * max(0., math.sin(a - math.pi * .5)) ** 1.5)
        knR = -(knee_st + knee_sw * max(0., math.sin(a + math.pi * .5)) ** 1.5)
        d = {
            'ThLX': thL, 'ThRX': thR, 'KnL': knL, 'KnR': knR,
            'ShLX': -arm * sL + .05, 'ShRX': arm * sL + .05, 'ElL': elbow + .1 * max(0, sL), 'ElR': elbow + .1 * max(0, -sL),
            'ShLZ': -.07, 'ShRZ': .07,
            'HipDrop': -bob * (1 - abs(math.cos(2 * a))) - .01,
            'SpineX': -lean + (.03 if back else 0), 'SpineY': -twist * sL, 'HeadX': lean * .65, 'HeadY': twist * sL * .6,
            'SpineZ': hip_tilt * math.sin(2 * a + .4), 'ChestX': .01 * math.sin(2 * a), 'HipsX': 0., 'ThLZ': -.02, 'ThRZ': .02,
        }
        keys.append((u, d))
    keys.append((1.0, keys[0][1]))
    return keys

def strafe(side):
    """side = +1 steps right: the leading leg opens out, the trailing leg closes in (a step-together)."""
    keys = []
    for i in range(16):
        u = i / 16; a = u * 2 * math.pi
        open_ = .22 * max(0, math.sin(a)); close = .12 * max(0, -math.sin(a))
        lead, trail = ('R', 'L') if side > 0 else ('L', 'R')
        zs = {'R': 1, 'L': -1}
        d = {f'Th{lead}Z': zs[lead] * (open_ - close * .5), f'Th{trail}Z': -zs[trail] * (close - open_ * .3),
             'KnL': -.12 - .35 * max(0, math.sin(a + (0 if lead == 'L' else math.pi))) ** 2,
             'KnR': -.12 - .35 * max(0, math.sin(a + (0 if lead == 'R' else math.pi))) ** 2,
             'ThLX': .05, 'ThRX': .05, 'HipDrop': -.03 - .02 * abs(math.sin(a)), 'SpineZ': -side * .05,
             'ShLX': .12, 'ShRX': .12, 'ShLZ': -.12 - (.05 if side < 0 else 0) * abs(math.sin(a)), 'ShRZ': .12 + (.05 if side > 0 else 0) * abs(math.sin(a)),
             'ElL': .35, 'ElR': .35, 'SpineX': -.05, 'HeadY': 0., 'SpineY': 0., 'HeadX': .03, 'ChestX': 0., 'HipsX': 0.}
        keys.append((u, d))
    keys.append((1.0, keys[0][1]))
    return keys

def idle():
    keys = []
    for i in range(9):
        t = i * .5; a = t / 4 * 2 * math.pi
        keys.append((t, {'ChestX': .025 * math.sin(a * 2), 'SpineZ': .03 * math.sin(a), 'ThLZ': -.02 - .02 * math.sin(a), 'ThRZ': .02 - .02 * math.sin(a),
                         'KnL': -.06 - .05 * max(0, -math.sin(a)), 'KnR': -.06 - .05 * max(0, math.sin(a)), 'HipDrop': -.01 - .008 * abs(math.sin(a)),
                         'ShLX': .05 + .02 * math.sin(a * 2), 'ShRX': .05 - .02 * math.sin(a * 2), 'ShLZ': -.1, 'ShRZ': .1, 'ElL': .2, 'ElR': .18,
                         'HeadY': .14 * math.sin(a * .5), 'HeadX': .02 * math.sin(a), 'SpineX': -.01, 'SpineY': .02 * math.sin(a * .5), 'ThLX': .02, 'ThRX': -.02, 'HipsX': 0.}))
    return keys

def turn(side):
    """Turn in place: the spine leads, then two small steps (side = +1 turns left)."""
    keys = []
    for i in range(9):
        u = i / 8; a = u * 2 * math.pi
        keys.append((u * .8, {'SpineY': side * .18, 'HeadY': side * .25, 'ThLX': .15 * math.sin(a), 'ThRX': -.15 * math.sin(a),
                              'KnL': -.1 - .4 * max(0, math.sin(a)), 'KnR': -.1 - .4 * max(0, -math.sin(a)), 'ThLZ': -.05 * side, 'ThRZ': -.05 * side,
                              'HipDrop': -.03, 'ShLX': .1, 'ShRX': .1, 'ShLZ': -.12, 'ShRZ': .12, 'ElL': .3, 'ElR': .3, 'SpineX': -.03, 'HeadX': .02, 'ChestX': 0., 'SpineZ': 0., 'HipsX': 0.}))
    return keys

def locomotion():
    return [
        clip('HR_loco_idle', 'time', idle(), loop=True, length=4.0, note='breathing, weight shifts foot to foot, a slow look round'),
        clip('HR_loco_walk', 'cycle', gait(.38, .55, .06, .32, .28, .04, .035, .1, .025), loop=True),
        clip('HR_loco_run', 'cycle', gait(.72, 1.25, .12, .62, 1.1, .16, .06, .16, .035), loop=True),
        clip('HR_loco_sprint', 'cycle', gait(.95, 1.7, .16, .95, 1.45, .3, .075, .2, .04), loop=True),
        clip('HR_loco_back', 'cycle', gait(.28, .45, .1, .2, .35, -.02, .025, .06, .02, back=True), loop=True, note='play the cycle backwards'),
        clip('HR_loco_strafe_R', 'cycle', strafe(1), loop=True),
        clip('HR_loco_strafe_L', 'cycle', strafe(-1), loop=True),
        clip('HR_loco_turn_L', 'time', turn(1), loop=True, length=.8),
        clip('HR_loco_turn_R', 'time', turn(-1), loop=True, length=.8),
    ]

# ---- the mirror: a weapon in the left hand
SWAP = {'ShLX': 'ShRX', 'ShLZ': 'ShRZ', 'ElL': 'ElR', 'ThLX': 'ThRX', 'ThLZ': 'ThRZ', 'KnL': 'KnR'}
SWAP.update({v: k for k, v in SWAP.items()})
NEG = {'ShLZ', 'ShRZ', 'ThLZ', 'ThRZ', 'SpineY', 'HeadY', 'SpineZ'}

def mirror_pose(d):
    o = {}
    for k, v in d.items():
        k2 = SWAP.get(k, k)
        o[k2] = -v if k in NEG else v
    return o

def mirror(c):
    m = json.loads(json.dumps(c))
    m['name'] = c['name'].replace('HR_R_', 'HR_L_', 1)
    m['keys'] = [{'u': k['u'], 'v': mirror_pose(k['v'])} for k in c['keys']]
    m['note'] = (c.get('note', '') + '; mirror of ' + c['name']).strip('; ')
    return m

def build():
    right = strings() + guard_clips()
    from emote_clips import emotes   # co-op Signals emotes (2026-12-04)
    from story_clips import story     # cutscene body language and camp / town idles (2026-12-04)
    clips = right + [mirror(c) for c in right] + locomotion() + emotes() + story()
    for c in clips:
        for k in c['keys']:
            for ch in k['v']: assert ch in CH, (c['name'], ch)
    return {'schema': 1, 'status': 'DRAFT (art thread, 2026-12-03)', 'rig': 'HumanRig', 'channels': CH,
            'units': {'phase': '0-1 windup, 1-2 active, 2-3 recover', 'cycle': 'one stride, 0-1', 'time': 'seconds'},
            'naming': 'HR_<R|L>_<weapon class>_<n>_<move> (R/L = the hand holding the weapon; the last step of a string is its finisher), '
                      'HR_<R|L>_two_light|two_heavy (Tight grip), HR_<R|L>_block|parry|power_press|stance|stance_walk, HR_loco_*, HR_EM_<emote id> (co-op Signals emotes), HR_ST_<id> (cutscene body language), HR_ID_<id> (camp and town idles; '
                      'upper = upper body only, loop_from = loop after an intro, pair = partner gap and facing, root_y = body height per key, root_rx / root_rz = body pitch / roll about the feet per key)',
            'clips': clips}

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else 'rig_clips.json'
    data = build()
    with open(out, 'w') as f: json.dump(data, f, indent=1)
    print(len(data['clips']), 'clips ->', out)
