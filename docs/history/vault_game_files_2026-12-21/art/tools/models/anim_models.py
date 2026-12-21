"""Ramiris proxy animation clips v1 (DRAFT, art thread). Numpy only.
Bakes glTF node animations onto the proxy rigs (same bone node names as the models):
  * the player: four weapon strings, dodge, parry, block, finisher, power-hand press, ready loops,
    from the Player Moves Kit key poses (data_player_moves.json, dumped from kit/player_moves.js) at 60 fps;
  * each Cult foe family: idle, windup, strike, perilous, broken (2.2 s), finisher, from the Enemy Tells Kit poses.
Poses are solved with FK on the spine and two-bone IK on arms and legs. Rest rotations are identity, so a clip only
writes rotations (and Hips / Root translation). Clip names: PL_<string>_<step>_<move>, EN_<family>_<state>.
Run: python3 anim_models.py <out_dir>   -> <out>/anim/*.glb and <out>/anim/clips.json"""
import json, math, os, sys
import numpy as np
from glb_kit import *
import ramiris_models as RM
from ramiris_models import BONES, PARENT, MATS, assemble, add
from cast_models import human, CAST, M

FPS = 60.0
HERE = os.path.dirname(os.path.abspath(__file__))

# ---------------- maths ----------------
def Rx(deg): return rotm(deg, 0, 0)
def unit(v): v = np.asarray(v, float); n = np.linalg.norm(v); return v / n if n > 1e-9 else v
def frame(y, p):
    """columns x, y, z with y = bone direction and z = the bend side"""
    y = unit(y); z = unit(p - y * np.dot(p, y)); x = np.cross(y, z); return np.stack([x, y, z], 1)
def quat(Mx):
    m = Mx; t = np.trace(m)
    if t > 0:
        s = math.sqrt(t + 1) * 2; q = [(m[2, 1] - m[1, 2]) / s, (m[0, 2] - m[2, 0]) / s, (m[1, 0] - m[0, 1]) / s, .25 * s]
    elif m[0, 0] > m[1, 1] and m[0, 0] > m[2, 2]:
        s = math.sqrt(1 + m[0, 0] - m[1, 1] - m[2, 2]) * 2; q = [.25 * s, (m[0, 1] + m[1, 0]) / s, (m[0, 2] + m[2, 0]) / s, (m[2, 1] - m[1, 2]) / s]
    elif m[1, 1] > m[2, 2]:
        s = math.sqrt(1 + m[1, 1] - m[0, 0] - m[2, 2]) * 2; q = [(m[0, 1] + m[1, 0]) / s, .25 * s, (m[1, 2] + m[2, 1]) / s, (m[0, 2] - m[2, 0]) / s]
    else:
        s = math.sqrt(1 + m[2, 2] - m[0, 0] - m[1, 1]) * 2; q = [(m[0, 2] + m[2, 0]) / s, (m[1, 2] + m[2, 1]) / s, .25 * s, (m[1, 0] - m[0, 1]) / s]
    q = np.array(q); return q / np.linalg.norm(q)

def ik2(A, T, l1, l2, pole):
    d = T - A; L = np.linalg.norm(d); L = min(max(L, abs(l1 - l2) + 1e-3), l1 + l2 - 1e-4); u = unit(d)
    ca = (l1 * l1 + L * L - l2 * l2) / (2 * l1 * L); sa = math.sqrt(max(0, 1 - ca * ca))
    p = unit(pole - u * np.dot(pole, u)); E = A + l1 * (ca * u + sa * p); return E, A + u * L, p

class Rig:
    def __init__(self, J):
        self.J = {b: np.asarray(v, float) for b, v in J.items()}
        self.off = {b: self.J[b] - (self.J[PARENT[b]] if PARENT[b] != 'Root' else 0) for b in BONES}
        L = lambda a, b: float(np.linalg.norm(self.J[a] - self.J[b]))
        self.arm = (L('RightUpperArm', 'RightLowerArm'), L('RightLowerArm', 'RightHand'))
        self.leg = (L('RightUpperLeg', 'RightLowerLeg'), L('RightLowerLeg', 'RightFoot'))
    def fk(self, G_or_L, hips_t, root_t=np.zeros(3), mode='local'):
        """returns world positions and global rotations given local rotations (mode local)."""
        R = {'Root': np.eye(3)}; P = {'Root': np.asarray(root_t, float)}
        for b in BONES:
            pb = PARENT[b]; t = hips_t if b == 'Hips' else self.off[b]
            P[b] = P[pb] + R[pb] @ t; R[b] = R[pb] @ G_or_L.get(b, np.eye(3))
        return P, R

def to_local(G):
    G = dict(G); G['Root'] = np.eye(3); out = {}
    for b in BONES:
        g = G.get(b); pg = G.get(PARENT[b])
        out[b] = pg.T @ g
    return out

# ---------------- the player ----------------
CANVAS_ARM, CANVAS_LEG, CANVAS_TOR = .59, .94, .56

def solve_player(rig, P, travel_scale=1.0, left=False):
    """P: a Player Moves Kit pose dict -> (local rotations, hips translation, root translation).
    left=True solves the same pose for a weapon in the LEFT hand (the hand-made _L set, 12/04): the left arm takes the
    weapon key and the right arm the off / power hand, the right foot leads, and the grip is built for the left hand
    with the blade's edge still facing the cut (a mirror would turn the edge backwards, spine first)."""
    J = rig.J; ka = sum(rig.arm) / CANVAS_ARM; kl = sum(rig.leg) / CANVAS_LEG
    lean = P.get('lean', 0); cr = P.get('cr', 0); head = P.get('head', 0)
    G = {'Hips': np.eye(3), 'Spine': Rx(lean * .5), 'Chest': Rx(lean), 'Neck': Rx(lean * .5), 'Head': Rx(lean * .5 + head)}
    for s in ('Left', 'Right'): G[s + 'Shoulder'] = G['Chest']
    hips_t = rig.off['Hips'] + np.array([0, -cr * kl, 0])
    root_t = np.array([0, 0, P.get('rx', 0) * travel_scale])
    Lp = to_local({**G, **{b: np.eye(3) for b in BONES if b not in G}})
    Pw, _ = rig.fk(Lp, hips_t, root_t)
    # canvas shoulder (arm root) and hips
    Lr = math.radians(lean); hipY = -.95 + cr; shX = math.sin(Lr) * CANVAS_TOR; shY = hipY - math.cos(Lr) * CANVAS_TOR + .04
    two = bool(P.get('two'))
    # weapon hand = right (h), off hand = left (b)
    wdeg = math.radians(P.get('w', 0)); bd = np.array([0, -math.sin(wdeg), math.cos(wdeg)]); edge = np.array([0, -bd[2], bd[1]])
    W, O = ('Left', 'Right') if left else ('Right', 'Left')
    G[W + 'Hand'] = np.stack([edge, bd, np.cross(edge, bd)], 1)
    grip_off = np.array([0, -.05, .01])
    for side, key in ((W, 'h'), (O, 'b')):
        sx = 1 if side == 'Left' else -1
        c = P.get(key, [.2, -1.05]); A = Pw[side + 'UpperArm']
        lat = A[0] * (.25 if two else .55)
        T = np.array([lat, A[1] - (c[1] - shY) * ka, Pw['Root'][2] + (c[0] - shX) * ka + (Pw['Hips'][2] - Pw['Root'][2])])
        if side == W: T = T - G[W + 'Hand'] @ grip_off
        pole = np.array([sx * .45, -.55, -1.0])
        E, Wr, p = ik2(A, T, *rig.arm, pole)
        r0 = frame(J[side + 'LowerArm'] - J[side + 'UpperArm'], np.array([0, 0, -1.0]))
        G[side + 'UpperArm'] = frame(E - A, p) @ r0.T
        r1 = frame(J[side + 'Hand'] - J[side + 'LowerArm'], np.array([0, 0, -1.0]))
        G[side + 'LowerArm'] = frame(Wr - E, p) @ r1.T
        if side == O: G[O + 'Hand'] = G[O + 'LowerArm']
    for side, key in (((O, 'ff'), (W, 'fb')) if left else (('Left', 'ff'), ('Right', 'fb'))):
        sx = 1 if side == 'Left' else -1
        f = P.get(key, [.2, 0]); A = Pw[side + 'UpperLeg']
        T = np.array([J[side + 'Foot'][0], J[side + 'Foot'][1] - f[1] * kl, Pw['Root'][2] + f[0] * kl])
        E, Wr, p = ik2(A, T, *rig.leg, np.array([sx * .15, 0, 1.0]))
        r0 = frame(J[side + 'LowerLeg'] - J[side + 'UpperLeg'], np.array([0, 0, 1.0]))
        G[side + 'UpperLeg'] = frame(E - A, p) @ r0.T
        r1 = frame(J[side + 'Foot'] - J[side + 'LowerLeg'], np.array([0, 0, 1.0]))
        G[side + 'LowerLeg'] = frame(Wr - E, p) @ r1.T
        G[side + 'Foot'] = np.eye(3) if f[1] >= 0 else Rx(-15)
    return to_local(G), hips_t, root_t

STRING_READY = {'slash': 'ready', 'pierce': 'fl_r', 'jab': 'nd_r', 'blunt': 'ml_r', 'defence': 'ready'}
CLIP_NAMES = {
    'slash': ['PL_slash_1_rising_cut', 'PL_slash_2_return_cut', 'PL_slash_3_cleave'],
    'pierce': ['PL_pierce_1_thrust', 'PL_pierce_2_twin_thrust', 'PL_pierce_3_driving_lunge'],
    'jab': ['PL_jab_1_jab_x3', 'PL_jab_2_gut_stab'],
    'blunt': ['PL_blunt_1_bash', 'PL_blunt_2_backhand', 'PL_blunt_3_overhead'],
    'defence': ['PL_dodge_back', 'PL_parry', 'PL_block', 'PL_finisher', 'PL_power_press']}
RECOVER_WORDS = ('recover', 'drop')

def player_clips(rig):
    D = json.load(open(os.path.join(HERE, 'data_player_moves.json'))); K = D['K']; clips = []
    for m in D['moves']:
        ready = K[STRING_READY[m['id']]]
        for i, r in enumerate(m['rows']):
            name = CLIP_NAMES[m['id']][i]
            phases = []; f0 = 0
            for nm, n in r['t']: phases.append([nm, f0, f0 + n]); f0 += n
            total = f0
            keys = [(k[1], K[k[2]], k[0], k[3], k[4]) for k in r['keys']]
            scale = 2.2 / .75 if 'lunge' in r['n'].lower() else 1.0
            last_f, last_P = keys[-1][0], keys[-1][1]
            rec = [p for p in phases if any(w in p[0] for w in RECOVER_WORDS)]
            if rec:
                rs, re_ = rec[0][1], rec[0][2]
                if rs > last_f: keys.append((rs, last_P, 'hold', None, None))
            else:
                re_ = min(total, last_f + 8)
            end_P = dict(ready); end_P['rx'] = last_P.get('rx', 0)
            if name == 'PL_dodge_back': end_P = dict(K['ready'], rx=last_P.get('rx', 0))
            keys.append((max(re_, keys[-1][0] + 1), end_P, 'ready', None, None))
            if total > keys[-1][0]: keys.append((total, end_P, 'ready', None, None))
            hits = [k[0] / FPS for k in keys if k[3] in ('hit', 'flash', 'block')]
            wid = keys[0][1].get('wid', m['w'])
            clips.append(dict(name=name, keys=[(f / FPS, P) for f, P, *_ in keys], scale=scale,
                              meta=dict(clip=name, string=m['id'], move=r['n'], weapon=wid, hands='both' if keys[0][1].get('two') else 'right',
                                        frames=total, seconds=round(total / FPS, 4), fps=60,
                                        keys=[[k[2], k[0], round(k[0] / FPS, 4)] for k in keys if k[2] not in ('hold',)],
                                        events=[['hit' if k[3] == 'hit' else k[3], round(k[0] / FPS, 4)] for k in keys if k[3]],
                                        phases=[[p[0], round(p[1] / FPS, 4), round(p[2] / FPS, 4)] for p in phases],
                                        power_glow=next((k[4] for k in keys if k[4]), None),
                                        root_travel_m=round(keys[-1][1].get('rx', 0) * scale, 3), loop=False)))
    for sid, pk in STRING_READY.items():
        if sid == 'defence': continue
        P0 = K[pk]; P1 = dict(P0, cr=P0.get('cr', 0) + .025, lean=P0.get('lean', 0) + 1.5)
        nm = f'PL_ready_{sid}'
        clips.append(dict(name=nm, keys=[(0, P0), (.6, P1), (1.2, P0)], scale=1,
                          meta=dict(clip=nm, string=sid, move='Ready (breathing loop)', weapon=P0['wid'], hands='both' if P0.get('two') else 'right',
                                    frames=72, seconds=1.2, fps=60, keys=[], events=[], phases=[], power_glow=None, root_travel_m=0, loop=True)))
    return clips + left_clips(clips)

def left_clips(right):
    """The hand-made left-hand set (12/04): every PL_ clip again as <clip>_L, solved from the same key poses with the
    weapon in the left hand (solve_player left=True), not mirrored. Same timing, events and root travel."""
    out = []
    for c in right:
        m = dict(c['meta']); m['clip'] = c['name'] + '_L'
        m['hands'] = 'both' if m['hands'] == 'both' else 'left'
        m['note'] = 'hand-made left-hand twin of ' + c['name'] + ' (weapon left, right foot leads, edge faces the cut)'
        out.append(dict(c, name=c['name'] + '_L', left=True, meta=m))
    return out

def bake(rig, clips, solver, scale_key='scale'):
    """-> glTF animations list. Each key pose solved, then rotations per bone, Hips and Root translation."""
    out = []
    for c in clips:
        kw = {'left': True} if c.get('left') else {}
        times = [t for t, _ in c['keys']]; sols = [solver(rig, P, c.get(scale_key, 1), **kw) for _, P in c['keys']]
        ch = []
        for b in BONES:
            qs = []
            for Lr, _, _ in sols:
                q = quat(Lr[b])
                if qs and np.dot(q, qs[-1]) < 0: q = -q
                qs.append(q)
            ch.append((b, 'rotation', times, np.array(qs)))
        ch.append(('Hips', 'translation', times, np.array([s[1] for s in sols])))
        ch.append(('Root', 'translation', times, np.array([s[2] for s in sols])))
        out.append({'name': c['name'], 'channels': ch, 'extras': c['meta']})
    return out

# ---------------- foes ----------------
POSE = {'idle': dict(lean=.05, arm=.2, fore=.3, legs=.12, crouch=0), 'windup': dict(lean=-.25, arm=-2.3, fore=-.6, legs=.35, crouch=.08),
        'perilous': dict(lean=-.32, arm=-2.6, fore=-.4, legs=.45, crouch=.12), 'broken': dict(lean=.55, arm=.5, fore=.2, legs=.25, crouch=.18),
        'finisher': dict(lean=.9, arm=.9, fore=.4, legs=.4, crouch=.35),
        # not drawn in the kit: the swing through after a windup, and a slumped mid-break sway
        'strike': dict(lean=.35, arm=1.25, fore=.15, legs=.4, crouch=.1), 'broken_sway': dict(lean=.62, arm=.6, fore=.3, legs=.22, crouch=.2)}

# family -> (model id, windup s, strike s, recover s, overrides, puppet). Windups from the built role cards where they exist.
FAMILIES = {
    'cultist': ('cult_cultist', .5, .15, .6, {}, False),
    'handler': ('cult_handler', .55, .18, .7, {}, False),
    'adept': ('cult_adept', .6, .2, .7, {}, False),
    'thrall': ('cult_thrall', .35, .18, .8, {'idle': dict(lean=.38, arm=.05, fore=.05, head=.6)}, True),
    'hunter': ('cult_pack_hunter', .35, .15, .6, {'idle': dict(lean=.38, arm=.05, fore=.05)}, True),
    'warden': ('cult_warden', .6, .18, .8, {'idle': dict(lean=.12, arm=.05, fore=.05)}, True),  # v2 stands proud
    'hulk': ('cult_hulk', .9, .22, 1.0, {'idle': dict(lean=.38, arm=.05, fore=.05), 'windup': dict(arm=-2.9, fore=-.8), 'perilous': dict(arm=-1.2, fore=-.3)}, True),
    'hulk_claw': ('cult_hulk_claw', .9, .22, 1.0, {'idle': dict(lean=.38, arm=.05, fore=.05), 'windup': dict(arm=-2.9, fore=-.8), 'perilous': dict(arm=-1.2, fore=-.3)}, True),
    'hulk_shield': ('cult_hulk_shield', .9, .22, 1.0, {'idle': dict(lean=.38, arm=.05, fore=.05), 'windup': dict(arm=-2.9, fore=-.8), 'perilous': dict(arm=-1.2, fore=-.3)}, True),
    'beast_hollowhorn': ('beast_hollowhorn', .8, .22, .9, {'idle': dict(lean=.38, arm=.05, fore=.05)}, True),
    'beast_stiltwing': ('beast_stiltwing', .5, .15, .7, {'idle': dict(lean=.2, arm=.05, fore=.05)}, True),
    'beast_rimeback': ('beast_rimeback', .8, .22, 1.0, {'idle': dict(lean=.38, arm=.05, fore=.05)}, True),
    'beast_brinejaw': ('beast_brinejaw', .5, .18, .8, {'idle': dict(lean=.5, arm=.3, fore=.1)}, True),
    'skirler': ('cult_skirler', .45, .15, .6, {'idle': dict(lean=.38, arm=.05, fore=.05)}, True),
    'binder': ('cult_binder', .55, .2, .7, {'idle': dict(lean=.38, arm=.05, fore=.05)}, True)}

# Combat thread's game hit times (anim_timing_corrections_v1, 2026-12-03): each windup clip's hit sits on the frame the
# game lands it, so the clips play at 1x. Glint is the last 6 frames before the hit. Missing = no such move in the game.
GAME_HIT = {'cultist': {'windup': .70, 'perilous': .75, 'strike': .18}, 'binder': {'windup': .60, 'perilous': 1.00},
            'skirler': {'windup': .45}, 'adept': {'windup': 1.50}, 'thrall': {'windup': .35}, 'warden': {'windup': .60},
            'hunter': {'windup': .25}, 'hulk': {'windup': .90}, 'hulk_claw': {'windup': .90}, 'hulk_shield': {'windup': .90},
            'beast_hollowhorn': {'windup': .45, 'perilous': .90}, 'beast_stiltwing': {'windup': .45, 'perilous': .90},
            'beast_rimeback': {'windup': .45, 'perilous': .90}, 'beast_brinejaw': {'windup': .45, 'perilous': .90}}

def foe_pose(fam, state):
    P = dict(POSE[state]); P.update(FAMILIES[fam][4].get(state, {}))
    if state in ('broken', 'broken_sway'): P['head'] = .5
    return P

def solve_foe(rig, P, _=1):
    """Enemy Tells Kit angles (radians, + = forward): lean on the spine, arm and fore on both arms (front arm full, back arm
    0.6 x arm + 0.2 as drawn), legs split front and back, crouch bends the knees; hips drop so the lower foot stays down."""
    d = math.degrees; lean = d(P['lean']); arm = d(P['arm']); fore = d(P['fore']); legs = d(P['legs']); cr = P['crouch']
    L = {b: np.eye(3) for b in BONES}
    L['Spine'] = Rx(lean * .55); L['Chest'] = Rx(lean * .45); L['Head'] = Rx(d(P.get('head', 0)) - lean * .3)
    L['RightUpperArm'] = Rx(-arm); L['RightLowerArm'] = Rx(-fore)
    L['LeftUpperArm'] = Rx(-(arm * .6 + d(.2))); L['LeftLowerArm'] = Rx(-fore * .8)
    kb = d(cr) * 2.2
    L['LeftUpperLeg'] = Rx(-(legs * .8) - kb * .5); L['LeftLowerLeg'] = Rx(kb); L['LeftFoot'] = Rx(-kb * .5 + legs * .8)
    L['RightUpperLeg'] = Rx(legs - kb * .5); L['RightLowerLeg'] = Rx(kb); L['RightFoot'] = Rx(-kb * .5 - legs)
    hips = rig.off['Hips'].copy(); Pw, _r = rig.fk(L, hips)
    low = min(Pw['LeftFoot'][1], Pw['RightFoot'][1]); hips[1] -= low - rig.J['LeftFoot'][1]
    return L, hips, np.zeros(3)

def foe_clips(fam):
    mid, wu, st, rc, ov, puppet = FAMILIES[fam]; p = lambda s: foe_pose(fam, s); clips = []
    def C(state, keys, events, loop=False, note=''):
        nm = f'EN_{fam}_{state}'; T = keys[-1][0]
        clips.append(dict(name=nm, keys=keys, scale=1, meta=dict(clip=nm, family=fam, model=mid, state=state, seconds=round(T, 4), frames=round(T * FPS),
                          fps=60, events=[[e, round(t, 4)] for e, t in events], loop=loop, note=note)))
    C('idle', [(0, p('idle')), (.7, dict(p('idle'), crouch=p('idle')['crouch'] + .03, lean=p('idle')['lean'] + .04)), (1.4, p('idle'))], [], True,
      'Breathing loop. Puppets hang forward with the head lolled.' if puppet else 'Breathing loop.')
    for state, k in (('windup', 1.0), ('perilous', 1.25)):
        w = wu * k
        H = GAME_HIT.get(fam, {}).get(state)
        if H: w = H - st * .6   # re-timed so the hit lands on the game's hit time and the clip plays at 1x
        C(state, [(0, p('idle')), (w, p(state)), (w + st, p('strike')), (w + st + rc, p('idle'))],
          [('glint_start', max(0, w + st * .6 - 6 / FPS)), ('tell_' + ('ordinary' if state == 'windup' else 'perilous'), 0), ('hit', w + st * .6), ('recover', w + st)],
          note=f'Idle to the {state} pose over {w:.2f} s, the swing through ({st:.2f} s), recover ({rc:.2f} s). Glint on the weapon socket for the last 6 frames of the windup.')
    sst = GAME_HIT.get(fam, {}).get('strike', st * .6) / .6
    C('strike', [(0, p('windup')), (sst, p('strike')), (sst + rc, p('idle'))], [('hit', sst * .6)], note='From a held windup straight into the swing; use after a delayed windup.')
    br = [(0, p('idle')), (.2, p('broken')), (1.1, p('broken_sway')), (1.9, p('broken')), (2.2, p('idle'))]
    if puppet: br[1] = (.12, dict(p('broken'), crouch=.3, lean=.75))
    C('broken', br, [('broken_open', .2), ('broken_close', 2.2)], note='Broken posture: 2.2 s finisher window, weapon arm low.' + (' Puppets drop like cut strings.' if puppet else ''))
    C('finisher', [(0, p('broken')), (.18, dict(p('broken'), lean=.3, crouch=.1)), (.5, p('finisher')), (1.4, p('finisher'))],
      [('impact', .18), ('collapsed', .5)], note='Receiving the player finisher: a jolt on impact, then down to the knees. No gore; the light-line flash is VFX.')
    return mid, clips

# ---------------- human Cult foes (new proxies so cultist, handler and adept have rigs) ----------------
HUMAN_FOES = [
    ('cult_cultist', 'Cultist', 1.75, dict(body='B', garment='robe', c1='#3a3036', c2='#221c22', c3='#221c22', hood=None, hair='short', hairC='#1e1a1c', skin='#b97d58', belt='#2a2232'),
     'hookblade', 'People in Cult robes, hood down. Hooked blade in the right hand.'),
    ('cult_handler', 'Handler', 1.80, dict(body='B', build=.5, garment='robe', c1='#34302e', c2='#4a2e52', c3='#262224', hood=None, sash='#4a2e52', hair='short', hairC='#1e1a1c', skin='#a86d4b'),
     'quarterstaff', 'Drives the thralls. Violet sash; a staff (quarterstaff proxy).'),
    ('cult_adept', 'Cult Adept', 1.78, dict(body='A', garment='robe', c1='#262230', c2='#8a7a52', c3='#1c1a22', hood='#262230', belt='#8a7a52', hair='bun', hairC='#2a2024', skin='#c98f69'),
     None, 'Tier 2 caster. Gold trim; the ward shell and floor ring are VFX (KT_fx_ward_*), not part of the mesh.')]

def cult_details(fid, J, B, o, H):
    """12/10 grounded pass (art thread): three Cult ranks with their own silhouettes at about the street-lamp ceiling, dark and worn,
    not colourful. Cultist: a deep cowl whose tail droops down the back, a rag over the mouth, knotted rope belt, torn hem, a bone charm. Handler: a matted
    fur mantle that widens the shoulders, a leather apron, one heavy hide gauntlet, a coiled whip and a hanging chain leash.
    Adept: a tall stiff collar fanned behind the head, a bone face plate, hanging sleeve ends, and a censer of pitch on a chain
    with a dull crystal ember inside (no oil in the world)."""
    s = H / 1.75; rng = np.random.default_rng(len(fid) * 7 + 3)
    h = J['Head'] + [0, .06 * s, 0]; hy = J['Hips'][1]; ch = (J['Chest'] + J['Neck']) / 2
    c1 = M(o['c1']); dark = M('#18141a'); rope = M('#5a4a36'); bone = M('#b0a68c'); hide = M('#3a2c22'); iron = M('#3a3a40')
    def hem(L0, r):
        y = hy + .08 * s - L0
        for k in range(16):
            a = k / 16 * 2 * np.pi; L = rng.uniform(.06, .16) * s
            add(B, 'Hips', P(box(.07 * s, L, .012 * s), dark, (np.cos(a) * r, y - L / 2 + .01 * s, np.sin(a) * r * .9), ry=-np.degrees(a) + 90, rz=rng.uniform(-6, 6)))
    if fid == 'cult_cultist':
        # the pointed cowl: a hood shell over the skull and a tall point that leans back
        add(B, 'Head', P(ellipsoid(.125 * s, .13 * s, .13 * s, 4, 10), c1, h + [0, .01 * s, -.015 * s]),
            P(prism(6, .09 * s, .025 * s, .2 * s), c1, h + [0, .06 * s, -.09 * s], rx=-68),
            P(box(.17 * s, .07 * s, .02 * s), dark, h + [0, -.07 * s, .1 * s]))
        for k in range(5): add(B, 'Neck', P(ellipsoid(.075 * s, .04 * s, .05 * s, 3, 6), c1, J['Neck'] + [np.cos(k * 1.26) * .07 * s, -.03 * s, np.sin(k * 1.26) * .06 * s]))
        add(B, 'Hips', P(seg(J['Hips'] + [.18 * s, .08 * s, .05 * s], J['Hips'] + [.2 * s, -.22 * s, .09 * s], .012 * s, .01 * s, 5), rope),
            P(ellipsoid(.025 * s, .025 * s, .025 * s, 3, 6), rope, J['Hips'] + [.18 * s, .07 * s, .06 * s]))
        add(B, 'Chest', P(seg(ch + [-.09 * s, .14 * s, .1 * s], ch + [0, .02 * s, .13 * s], .006 * s, .006 * s, 3), rope),
            P(seg(ch + [.09 * s, .14 * s, .1 * s], ch + [0, .02 * s, .13 * s], .006 * s, .006 * s, 3), rope),
            P(prism(4, .02 * s, 0, .07 * s), bone, ch + [0, -.03 * s, .135 * s], rx=180))
        hem(.8 * s, .19 * s)
    elif fid == 'cult_handler':
        add(B, 'Chest', P(ellipsoid(.3 * s, .09 * s, .2 * s, 4, 10), hide, J['Neck'] + [0, -.06 * s, -.01 * s]))
        for k in range(22):   # matted fur mantle round the shoulders
            a = k / 22 * 2 * np.pi
            add(B, 'Chest', P(prism(4, .05 * s, 0, rng.uniform(.15, .24) * s), hide, J['Neck'] + [np.cos(a) * .27 * s, -.08 * s, np.sin(a) * .18 * s],
                rx=np.degrees(np.sin(a)) * .9 + 180 - 70 * np.sin(a), rz=-np.degrees(np.cos(a)) * 1.2))
        add(B, 'Hips', P(box(.3 * s, .6 * s, .025 * s), hide, (0, hy - .22 * s, .17 * s)))
        add(B, 'LeftLowerArm', P(seg(J['LeftLowerArm'], J['LeftHand'], .075 * s, .07 * s, 8), hide))
        for k in range(3): add(B, 'LeftLowerArm', P(seg(J['LeftLowerArm'] + (J['LeftHand'] - J['LeftLowerArm']) * (.2 + .3 * k), J['LeftLowerArm'] + (J['LeftHand'] - J['LeftLowerArm']) * (.25 + .3 * k), .08 * s, .08 * s, 8), iron))
        c = J['Hips'] + [-.2 * s, -.05 * s, .02 * s]   # coiled whip at the right hip
        for k in range(12):
            a0, a1 = k / 12 * 2 * np.pi, (k + 1) / 12 * 2 * np.pi
            add(B, 'Hips', P(seg(c + [0, np.cos(a0) * .09 * s, np.sin(a0) * .09 * s], c + [0, np.cos(a1) * .09 * s, np.sin(a1) * .09 * s], .012 * s, .012 * s, 4), hide))
        hd = J['LeftHand']   # chain leash hanging from the left fist
        for k in range(9): add(B, 'LeftHand', P(prism(6, .018 * s, .018 * s, .035 * s, 1, .4, 90 * (k % 2)), iron, hd + [0, (-.08 - .045 * k) * s, .03 * s]))
        hem(.8 * s, .2 * s)
    elif fid == 'cult_adept':
        for k in range(7):   # tall stiff collar fanned behind the head
            a = (k - 3) * .38
            add(B, 'Neck', P(box(.07 * s, .3 * s, .015 * s), c1, J['Neck'] + [np.sin(a) * .1 * s, .16 * s, -np.cos(a) * .07 * s], ry=np.degrees(a), rx=-14))
        add(B, 'Head', P(ellipsoid(.085 * s, .1 * s, .03 * s, 3, 8), bone, h + [0, -.01 * s, .085 * s]),
            P(box(.05 * s, .008 * s, .01 * s), dark, h + [.03 * s, .01 * s, .115 * s]), P(box(.05 * s, .008 * s, .01 * s), dark, h + [-.03 * s, .01 * s, .115 * s]))
        for side, sx in (('Left', 1), ('Right', -1)):
            hd = J[side + 'Hand']
            add(B, side + 'LowerArm', P(box(.13 * s, .32 * s, .02 * s), c1, hd + [0, -.06 * s, -.05 * s], rx=8))
        hd = J['RightHand']   # the censer on a chain: pitch smoke and a dull crystal ember inside a cage
        for k in range(6): add(B, 'RightHand', P(prism(6, .012 * s, .012 * s, .03 * s, 1, .4, 90 * (k % 2)), iron, hd + [0, (-.06 - .032 * k) * s, .04 * s]))
        cz = hd + [0, -.31 * s, .04 * s]
        add(B, 'RightHand', P(ellipsoid(.06 * s, .065 * s, .06 * s, 4, 8), iron, cz), P(prism(6, .03 * s, .0, .05 * s), iron, cz + [0, .06 * s, 0]),
            P(ellipsoid(.035 * s, .035 * s, .035 * s, 3, 6), M('#c87a3a', emit='#8a3a10'), cz + [0, 0, .035 * s]))

def build_human_foes():
    out = []
    for fid, name, H, o, wpn, note in HUMAN_FOES:
        J, B, sk = human(fid, H, o)
        cult_details(fid, J, B, o, H)
        out.append(dict(id=fid, name=name, H=H, J=J, root=assemble(fid, J, B, {'height_m': H, 'rig': 'SkeletonProfileHumanoid names', 'weapon': wpn}, sk), weapon=wpn, note=note))
    return out

def foe_rig(mid):
    for f in RM.FOES:
        if f['id'] == mid:
            J, B = f['build'](f['H']); return J, assemble(mid, J, B, {'height_m': f['H'], 'rig': 'SkeletonProfileHumanoid names'})
    for h in build_human_foes():
        if h['id'] == mid: return h['J'], h['root']
    raise KeyError(mid)

def main(out):
    os.makedirs(out + '/anim', exist_ok=True); man = {'fps': 60, 'interpolation': 'LINEAR', 'player': [], 'foes': {}}
    pl = next(c for c in CAST if c[0] == 'player'); J, B, sk = human('player', pl[2], pl[3])
    rig = Rig(J); root = assemble('player_anims', J, B, {'height_m': pl[2], 'rig': 'SkeletonProfileHumanoid names', 'clips': 'see anim/clips.json'}, sk)
    clips = player_clips(rig); anims = bake(rig, clips, solve_player)
    info = write_glb(f'{out}/anim/player_anims.glb', root, MATS, animations=anims)
    man['player'] = dict(file='anim/player_anims.glb', rig='cast/player.glb', **info, clips=[c['meta'] for c in clips])
    for fam in FAMILIES:
        mid, fc = foe_clips(fam); J, root = foe_rig(mid); rig = Rig(J)
        root.name = f'{mid}_anims'
        info = write_glb(f'{out}/anim/{mid}_anims.glb', root, MATS, animations=bake(rig, fc, solve_foe))
        man['foes'][fam] = dict(file=f'anim/{mid}_anims.glb', rig=f'foes/{mid}.glb', **info, clips=[c['meta'] for c in fc])
    man['rules'] = ('Clips are node animations on the proxy bone nodes (rotation per bone, translation on Hips and Root). Rest pose is identity, so a clip '
                    'plays on any rig with the same node names; Hips height and Root travel are per rig, rebake for other heights. Root translation is '
                    'root motion (dodge -1.0 m, lunge 2.2 m, cleave 0.2 m). Times in seconds; events list hit, tell and window times for the combat code.')
    json.dump(man, open(out + '/anim/clips.json', 'w'), indent=1)
    return man

if __name__ == '__main__':
    m = main(sys.argv[1])
    print(len(m['player']['clips']), 'player clips;', {k: len(v['clips']) for k, v in m['foes'].items()})
