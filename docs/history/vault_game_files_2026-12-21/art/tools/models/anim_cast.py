"""Ramiris proxy animation clips v2 (DRAFT, art thread): the cast and bosses, the seven Keepers, the Celestial puppet, wildlife.
Same method and conventions as anim_models.py (glTF node animation, LINEAR, rest = identity, 60 fps timing).
Two kinds of key pose:
  K poses  (Player Moves Kit format: hand and foot targets, weapon angle, lean, crouch) solved with two-bone IK; used for
           the companions, Wade and Cassius, who fight with weapons like the player.
  A poses  (local bone angles in degrees, + hips drop, root move, plant feet); used for Keepers, the puppet and animals.
Clip names: CP_<companion>_<move>, BS_<boss>_<move>, KP_<keeper>_<move>, WL_<animal>_<move>.
Run: python3 anim_cast.py <out_dir>  -> <out>/anim/*.glb and <out>/anim/clips_cast.json"""
import json, math, os, sys
import numpy as np
from glb_kit import *
import anim_models as AM
from anim_models import quat, solve_player, frame, FPS
from ramiris_models import BONES, PARENT, MATS, assemble
from cast_models import human, CAST, KEEPERS
import world_models as WM

# ---------------- generic rig ----------------
class Rig2:
    def __init__(self, J, bones=BONES, parent=PARENT, threads=()):
        self.J = {b: np.asarray(v, float) for b, v in J.items()}; self.bones, self.parent, self.threads = bones, parent, threads
        self.off = {b: self.J[b] - (self.J[parent[b]] if parent[b] != 'Root' else 0) for b in bones}
        L = lambda a, b: float(np.linalg.norm(self.J[a] - self.J[b]))
        self.arm = (L('RightUpperArm', 'RightLowerArm'), L('RightLowerArm', 'RightHand')); self.leg = (L('RightUpperLeg', 'RightLowerLeg'), L('RightLowerLeg', 'RightFoot'))
    def fk(self, L, hips_t, root_t=np.zeros(3)):
        R = {'Root': np.eye(3)}; P = {'Root': np.asarray(root_t, float)}
        for b in self.bones:
            pb = self.parent[b]; t = hips_t if b == 'Hips' else self.off[b]
            P[b] = P[pb] + R[pb] @ t; R[b] = R[pb] @ L.get(b, np.eye(3))
        return P, R

SH = dict(hp='Hips', sp='Spine', ch='Chest', nk='Neck', hd='Head', jw='Jaw', tl='Tail', ls='LeftShoulder', rs='RightShoulder',
          lua='LeftUpperArm', lla='LeftLowerArm', lh='LeftHand', rua='RightUpperArm', rla='RightLowerArm', rh='RightHand',
          lul='LeftUpperLeg', lll='LeftLowerLeg', lf='LeftFoot', rul='RightUpperLeg', rll='RightLowerLeg', rf='RightFoot')
def A(base=None, **kw):
    """angle pose: short bone keys -> rx or (rx, ry, rz) degrees; drop (m), root (xyz), plant (bool), scale {node: xyz}"""
    P = dict(base or {}); P['b'] = dict((base or {}).get('b', {}))
    for k, v in kw.items():
        if k in SH: P['b'][SH[k]] = (v, 0, 0) if np.isscalar(v) else tuple(v)
        else: P[k] = v
    return P

def solve_ang(rig, P, _=1):
    L = {b: rotm(*P.get('b', {}).get(b, (0, 0, 0))) for b in rig.bones}
    hips = rig.off['Hips'] + np.array([0, -P.get('drop', 0), 0]); root = np.array(P.get('root', (0, 0, 0)), float)
    if P.get('plant', True):
        Pw, _r = rig.fk(L, hips, root); feet = [b for b in ('LeftFoot', 'RightFoot', 'LeftHand', 'RightHand') if b in Pw and (b.endswith('Foot') or getattr(rig, 'quad', False))]
        low = min(Pw[b][1] for b in feet); hips[1] -= low - min(rig.J[b][1] for b in feet)
    return L, hips, root

def bake2(rig, clips):
    out = []
    for c in clips:
        times = [t for t, _ in c['keys']]; sols = []
        for _, P in c['keys']:
            if P.get('_K'): Lr, hips, root = solve_player(rig, P['_K'], c.get('scale', 1))
            else: Lr, hips, root = solve_ang(rig, P)
            sols.append((Lr, hips, root, P))
        ch = []
        for b in getattr(rig, 'bones', BONES):
            qs = []
            for Lr, *_ in sols:
                q = quat(Lr[b])
                if qs and np.dot(q, qs[-1]) < 0: q = -q
                qs.append(q)
            ch.append((b, 'rotation', times, np.array(qs)))
        ch.append(('Hips', 'translation', times, np.array([s[1] for s in sols])))
        ch.append(('Root', 'translation', times, np.array([s[2] for s in sols])))
        for th in getattr(rig, 'threads', ()):   # keep each thread pointing straight up
            bone = th[len('thread_'):]; qs = []
            for Lr, hips, root, P in sols:
                _p, R = rig.fk(Lr, hips, root); q = quat(R[bone].T)
                if qs and np.dot(q, qs[-1]) < 0: q = -q
                qs.append(q)
            ch.append((th, 'rotation', times, np.array(qs)))
            if any(th in P.get('scale', {}) for *_x, P in sols):
                ch.append((th, 'scale', times, np.array([P.get('scale', {}).get(th, (1, 1, 1)) for *_x, P in sols], float)))
        out.append({'name': c['name'], 'channels': ch, 'extras': c['meta']})
    return out

def clip(name, keys, events=(), loop=False, note='', weapon=None, scale=1, **meta):
    T = keys[-1][0]
    return dict(name=name, keys=keys, scale=scale, meta=dict(clip=name, seconds=round(T, 4), frames=round(T * FPS), fps=60, loop=loop, weapon=weapon,
                                                            events=[[e, round(t, 4)] for e, t in events], note=note, **meta))
def KP(**k): return {'_K': k}
f = lambda n: n / FPS   # frames to seconds

# ---------------- companions, Wade, Cassius (K poses) ----------------
def companion_clips():
    C = {}
    # Saiya: twin stilettos (jab), no power. Mark: Opened up (flank cuts).
    s_st = dict(h=[.26, -1.05], w=-15, b=[.2, -1.15], ff=[.24, 0], fb=[-.3, 0], lean=12, cr=.16)
    C['saiya'] = ('twin_stilettos', [
        clip('CP_saiya_stance', [(0, KP(**s_st)), (.5, KP(**dict(s_st, cr=.19, lean=14))), (1.0, KP(**s_st))], loop=True, note='Low and forward, both blades out; she circles to the back.'),
        clip('CP_saiya_flank_cut', [(0, KP(**s_st)), (f(4), KP(h=[-.05, -.95], w=150, b=[.1, -1.2], ff=[.3, 0], fb=[-.3, 0], lean=8, cr=.2)), (f(9), KP(h=[.55, -.85], w=10, b=[.4, -1.0], ff=[.42, 0], fb=[-.26, 0], lean=20, cr=.22, rx=.3)),
                                     (f(14), KP(h=[.35, -.8], w=40, b=[.5, -.95], ff=[.42, 0], fb=[-.26, 0], lean=18, cr=.2, rx=.35)), (f(30), KP(**dict(s_st, rx=.35)))],
             [('hit', f(9)), ('mark_opened_up', f(9))], note='Low cut across the back of the knees from behind. Leaves the Opened up mark (break bar fills 25% faster for 6 s).', mark='opened_up'),
        clip('CP_saiya_salt_throw', [(0, KP(**s_st)), (f(8), KP(h=[.15, -1.0], w=-30, b=[-.35, -1.55], ff=[.22, 0], fb=[-.32, 0], lean=-6, cr=.1)), (f(13), KP(h=[.1, -1.0], w=-30, b=[.65, -1.35], ff=[.34, 0], fb=[-.26, 0], lean=14, cr=.1)), (f(32), KP(**s_st))],
             [('release', f(13))], note='Salt flask over the shoulder (Use your power here). Release socket: LeftHandGrip.'),
        clip('CP_saiya_tandem_cue', [(0, KP(**s_st)), (f(6), KP(h=[.3, -1.1], w=-40, b=[.45, -1.45], ff=[.24, 0], fb=[-.3, 0], lean=2, cr=.08, head=-6)), (f(48), KP(h=[.3, -1.1], w=-40, b=[.45, -1.45], ff=[.24, 0], fb=[-.3, 0], lean=2, cr=.08, head=-6)), (f(60), KP(**s_st))],
             [('tandem_window_open', f(6)), ('tandem_window_close', f(6) + .8)], note='Points the opened foe out to the player and steps clear for the 0.8 s tandem window.')])
    # Rhen: sickle sword (slash), Volt. Mark: Charged.
    r_st = dict(h=[.3, -1.05], w=-60, b=[.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=6, cr=.08)
    C['rhen'] = ('sickle_sword', [
        clip('CP_rhen_stance', [(0, KP(**r_st)), (.6, KP(**dict(r_st, cr=.1))), (1.2, KP(**r_st))], loop=True, note='Mid range, blade high, ready to ride in.'),
        clip('CP_rhen_wide_slash', [(0, KP(**r_st)), (f(8), KP(h=[-.3, -1.3], w=-170, b=[.3, -1.1], ff=[.28, 0], fb=[-.36, 0], lean=-10, cr=.12)), (f(14), KP(h=[.65, -1.1], w=5, b=[.1, -1.1], ff=[.4, 0], fb=[-.3, 0], lean=14, cr=.14)),
                                      (f(20), KP(h=[.2, -1.0], w=170, b=[.3, -1.15], ff=[.4, 0], fb=[-.3, 0], lean=10, cr=.12)), (f(40), KP(**r_st))], [('hit', f(14))], note='The last swing of his Slash string: a wide arc that hits two foes.'),
        clip('CP_rhen_volt_charge', [(0, KP(**r_st)), (f(10), KP(h=[.2, -1.2], w=-80, b=[-.2, -1.25], ff=[.26, 0], fb=[-.32, 0], lean=-4, cr=.1)), (f(16), KP(h=[.25, -1.2], w=-80, b=[.7, -1.3], ff=[.36, 0], fb=[-.28, 0], lean=14, cr=.1)),
                                       (f(28), KP(h=[.25, -1.2], w=-80, b=[.7, -1.3], ff=[.36, 0], fb=[-.28, 0], lean=14, cr=.1)), (f(44), KP(**r_st))], [('mark_charged', f(16))],
             note='Off hand thrown open at the foe; violet arc from LeftHandGrip (VFX). Leaves the Charged mark for 8 s.', mark='charged', power_glow='#C77DFF'),
        clip('CP_rhen_tandem_cue', [(0, KP(**r_st)), (f(6), KP(h=[.2, -1.65], w=-95, b=[.4, -1.35], ff=[.26, 0], fb=[-.3, 0], lean=0, cr=.05)), (f(54), KP(h=[.2, -1.65], w=-95, b=[.4, -1.35], ff=[.26, 0], fb=[-.3, 0], lean=0, cr=.05)), (f(66), KP(**r_st))],
             [('tandem_window_open', f(6)), ('tandem_window_close', f(6) + .8)], note='Blade raised: the charged foe is ready for Undertow or the lunge.')])
    # Kaelin: quarterstaff (blunt, two hands), Thrum. Mark: Rattled.
    k_st = dict(two=1, h=[.25, -1.0], w=-50, b=[.0, -.85], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.1)
    C['kaelin'] = ('quarterstaff', [
        clip('CP_kaelin_stance', [(0, KP(**k_st)), (.7, KP(**dict(k_st, cr=.12))), (1.4, KP(**k_st))], loop=True, note='Staff across the body, weight low.'),
        clip('CP_kaelin_staff_blow', [(0, KP(**k_st)), (f(12), KP(two=1, h=[-.05, -1.75], w=-140, b=[-.1, -1.55], ff=[.28, 0], fb=[-.34, 0], lean=-12, cr=.05)), (f(20), KP(two=1, h=[.5, -.8], w=40, b=[.35, -.9], ff=[.42, 0], fb=[-.32, 0], lean=26, cr=.24)), (f(44), KP(**k_st))],
             [('hit', f(20))], note='Slow overhead blow that fills break bars fastest.'),
        clip('CP_kaelin_thrum_ring', [(0, KP(**k_st)), (f(10), KP(two=1, h=[.25, -1.4], w=-90, b=[.25, -1.15], ff=[.24, 0], fb=[-.3, 0], lean=0, cr=.05)), (f(15), KP(two=1, h=[.35, -.7], w=-90, b=[.35, -.45], ff=[.3, 0], fb=[-.3, 0], lean=14, cr=.26)),
                                        (f(30), KP(two=1, h=[.35, -.7], w=-90, b=[.35, -.45], ff=[.3, 0], fb=[-.3, 0], lean=14, cr=.26)), (f(46), KP(**k_st))], [('mark_rattled', f(15))],
             note='Staff driven into the ground; green rings go out (VFX). Leaves Rattled (guard down 4 s).', mark='rattled', power_glow='#3FE0B0'),
        clip('CP_kaelin_tandem_cue', [(0, KP(**k_st)), (f(6), KP(two=1, h=[.3, -1.25], w=-88, b=[.3, -.95], ff=[.24, 0], fb=[-.3, 0], lean=-2, cr=.04)), (f(54), KP(two=1, h=[.3, -1.25], w=-88, b=[.3, -.95], ff=[.24, 0], fb=[-.3, 0], lean=-2, cr=.04)), (f(66), KP(**k_st))],
             [('tandem_window_open', f(6)), ('tandem_window_close', f(6) + .8)], note='Staff upright beside her: the rattled foe is open.')])
    # Lirael: boarding spear (pierce, two hands), Aqua. Mark: Wet. Mends the player once a fight.
    l_st = dict(two=1, h=[.3, -1.05], w=-8, b=[-.15, -1.0], ff=[.28, 0], fb=[-.32, 0], lean=6, cr=.1)
    C['lirael'] = ('boarding_spear', [
        clip('CP_lirael_stance', [(0, KP(**l_st)), (.6, KP(**dict(l_st, cr=.12))), (1.2, KP(**l_st))], loop=True, note='Spear level, keeping foes at the point.'),
        clip('CP_lirael_spear_thrust', [(0, KP(**l_st)), (f(6), KP(two=1, h=[.05, -1.0], w=-5, b=[-.35, -.98], ff=[.26, 0], fb=[-.36, 0], lean=0, cr=.14)), (f(11), KP(two=1, h=[.75, -1.12], w=-2, b=[.35, -1.08], ff=[.46, 0], fb=[-.3, 0], lean=18, cr=.12)), (f(30), KP(**l_st))],
             [('hit', f(11))], note='Long thrust that keeps a foe off the player.'),
        clip('CP_lirael_aqua_soak', [(0, KP(**l_st)), (f(10), KP(two=0, h=[.3, -1.0], w=-20, b=[-.3, -.8], ff=[.28, 0], fb=[-.32, 0], lean=0, cr=.12)), (f(18), KP(two=0, h=[.3, -1.0], w=-20, b=[.65, -1.25], ff=[.36, 0], fb=[-.3, 0], lean=12, cr=.1)), (f(40), KP(**l_st))],
             [('mark_wet', f(18))], note='Off hand sweeps up and out; a wave from LeftHandGrip (VFX). Leaves Wet.', mark='wet', power_glow='#245CDC'),
        clip('CP_lirael_mend', [(0, KP(**l_st)), (f(12), KP(two=0, h=[.1, -1.0], w=-80, b=[.45, -1.2], ff=[.26, 0], fb=[-.3, 0], lean=8, cr=.08)), (f(60), KP(two=0, h=[.1, -1.0], w=-80, b=[.5, -1.25], ff=[.26, 0], fb=[-.3, 0], lean=10, cr=.08)), (f(76), KP(**l_st))],
             [('mend_start', f(12)), ('mend_end', f(60))], note='Once per fight: spear grounded, open hand toward the player while water light mends them.'),
        clip('CP_lirael_tandem_cue', [(0, KP(**l_st)), (f(6), KP(two=1, h=[.3, -1.3], w=-60, b=[.1, -1.0], ff=[.26, 0], fb=[-.3, 0], lean=0, cr=.05)), (f(54), KP(two=1, h=[.3, -1.3], w=-60, b=[.1, -1.0], ff=[.26, 0], fb=[-.3, 0], lean=0, cr=.05)), (f(66), KP(**l_st))],
             [('tandem_window_open', f(6)), ('tandem_window_close', f(6) + .8)], note='Spear tip lifts toward the soaked foe.')])
    # Wade: knight's sword, silent. Mark: Held. Gestures for the camera.
    w_st = dict(h=[.32, -1.15], w=-75, b=[.3, -1.3], ff=[.26, 0], fb=[-.34, 0], lean=0, cr=.14)
    gest = {'point': dict(b=[.65, -1.45]), 'fist': dict(b=[.08, -1.85]), 'nod': dict(head=14), 'plant': dict(h=[.35, -.55], w=90, b=[.3, -.65], lean=10),
            'two': dict(b=[.45, -1.6]), 'shield': dict(h=[.3, -1.25], w=-90, b=[.32, -1.35], cr=.18), 'hand': dict(b=[.5, -1.3]), 'back': dict(b=[-.35, -1.25], head=-4)}
    wc = [clip('CP_wade_stance', [(0, KP(**w_st)), (.8, KP(**dict(w_st, cr=.16))), (1.6, KP(**w_st))], loop=True, note='Iron guard: blade upright in front, off hand on the flat.'),
          clip('CP_wade_heavy_blow', [(0, KP(**w_st)), (f(14), KP(h=[-.1, -1.75], w=-150, b=[-.02, -1.62], ff=[.3, 0], fb=[-.34, 0], lean=-10, cr=.06)), (f(22), KP(h=[.6, -.75], w=55, b=[.45, -.8], ff=[.48, 0], fb=[-.34, 0], lean=28, cr=.28)), (f(48), KP(**w_st))],
               [('hit', f(22))], note='Two-hand heavy blow.'),
          clip('CP_wade_iron_guard', [(0, KP(**w_st)), (f(6), KP(**dict(w_st, **gest['shield']))), (f(186), KP(**dict(w_st, **gest['shield']))), (f(198), KP(**w_st))],
               [('mark_held', f(6)), ('held_end', f(186))], note='Draws a foe onto him and holds it 3 s (the Held mark).', mark='held'),
          clip('CP_wade_tandem_cue', [(0, KP(**w_st)), (f(6), KP(**dict(w_st, **gest['nod']))), (f(54), KP(**dict(w_st, **gest['nod']))), (f(66), KP(**w_st))], [('tandem_window_open', f(6)), ('tandem_window_close', f(6) + .8)], note='A nod: the held foe is yours.')]
    for g, d in gest.items():
        P = dict(w_st, **d); wc.append(clip(f'CP_wade_gesture_{g}', [(0, KP(**w_st)), (f(10), KP(**P)), (f(50), KP(**P)), (f(62), KP(**w_st))], [('icon', f(10))], note=f'Wade\'s silent callout "{g}" (HUD icon {g}).'))
    C['wade'] = ('knights_sword', wc)
    return C

def cassius_clips():
    st = dict(h=[.35, -1.0], w=-20, b=[-.1, -1.15], ff=[.26, 0], fb=[-.3, 0], lean=2, cr=.04)
    return 'knights_sword', [
        clip('BS_cassius_idle', [(0, KP(**st)), (1.0, KP(**dict(st, lean=3))), (2.0, KP(**st))], loop=True, note='Upright, blade low and forward; he does not hurry.'),
        clip('BS_cassius_cut_1', [(0, KP(**st)), (f(10), KP(h=[-.15, -1.45], w=-150, b=[.1, -1.1], ff=[.26, 0], fb=[-.32, 0], lean=-6, cr=.06)), (f(15), KP(h=[.6, -1.0], w=20, b=[-.2, -1.05], ff=[.38, 0], fb=[-.3, 0], lean=12, cr=.1)), (f(34), KP(**st))],
             [('glint_start', f(4)), ('hit', f(15))], note='Downward diagonal; windup 10 frames.'),
        clip('BS_cassius_cut_2', [(0, KP(**st)), (f(6), KP(h=[.15, -.85], w=150, b=[-.1, -1.1], ff=[.28, 0], fb=[-.3, 0], lean=4, cr=.08)), (f(11), KP(h=[.55, -1.45], w=-60, b=[-.15, -1.05], ff=[.36, 0], fb=[-.3, 0], lean=10, cr=.06)), (f(30), KP(**st))],
             [('glint_start', f(0)), ('hit', f(11))], note='Rising answer, chains from cut 1.'),
        clip('BS_cassius_thrust_perilous', [(0, KP(**st)), (f(24), KP(h=[-.25, -1.05], w=-2, b=[.3, -1.15], ff=[.3, 0], fb=[-.48, 0], lean=-10, cr=.2)), (f(30), KP(h=[.8, -1.15], w=0, b=[-.5, -1.0], ff=[.7, 0], fb=[-.45, 0], lean=26, cr=.24, rx=.9)), (f(60), KP(**dict(st, rx=.9)))],
             [('tell_perilous', 0), ('glint_start', f(18)), ('hit', f(30))], scale=1, note='Perilous long thrust (dodge it), 0.9 m travel.'),
        clip('BS_cassius_overtime_raise', [(0, KP(**st)), (f(30), KP(h=[.05, -1.95], w=-92, b=[.05, -1.9], ff=[.24, 0], fb=[-.3, 0], lean=-4, cr=0, head=-12)), (f(90), KP(h=[.05, -1.95], w=-92, b=[.05, -1.9], ff=[.24, 0], fb=[-.3, 0], lean=-4, cr=0, head=-12)), (f(110), KP(**st))],
             [('overtime_start', f(30))], note='Blade raised in both hands as Overtime begins (the four doors open on this beat).'),
        clip('BS_cassius_broken', [(0, KP(**st)), (f(12), KP(h=[.3, -.6], w=70, b=[.1, -.8], ff=[.3, 0], fb=[-.3, 0], lean=30, cr=.3)), (2.2, KP(h=[.3, -.62], w=72, b=[.12, -.82], ff=[.3, 0], fb=[-.3, 0], lean=32, cr=.32)), (2.2 + f(14), KP(**st))],
             [('broken_open', f(12)), ('broken_close', 2.2)], note='Posture broken: 2.2 s window.'),
        clip('BS_cassius_kneel', [(0, KP(**st)), (f(40), KP(h=[.45, -.35], w=90, b=[.2, -.6], ff=[.35, 0], fb=[-.2, -.0], lean=24, cr=.5)), (f(120), KP(h=[.45, -.35], w=90, b=[.2, -.6], ff=[.35, 0], fb=[-.2, 0], lean=26, cr=.5))],
             note='Defeated at the door landing: down on the blade.')]

def wade_boss_clips():
    st = dict(h=[.32, -1.15], w=-75, b=[.3, -1.3], ff=[.26, 0], fb=[-.34, 0], lean=0, cr=.14)
    return 'knights_sword', [
        clip('BS_wade_guard', [(0, KP(**st)), (.8, KP(**dict(st, cr=.16))), (1.6, KP(**st))], loop=True, note='The wall: iron guard.'),
        clip('BS_wade_three_cut', [(0, KP(**st)), (f(10), KP(h=[-.1, -1.5], w=-140, b=[.2, -1.2], ff=[.28, 0], fb=[-.34, 0], lean=-6, cr=.12)), (f(15), KP(h=[.6, -1.0], w=25, b=[.1, -1.1], ff=[.36, 0], fb=[-.3, 0], lean=12, cr=.14)),
                                     (f(26), KP(h=[.15, -.85], w=150, b=[.2, -1.1], ff=[.36, 0], fb=[-.3, 0], lean=6, cr=.14)), (f(31), KP(h=[.55, -1.45], w=-60, b=[.1, -1.1], ff=[.4, 0], fb=[-.3, 0], lean=12, cr=.1)),
                                     (f(44), KP(h=[-.3, -1.3], w=-170, b=[.3, -1.1], ff=[.36, 0], fb=[-.36, 0], lean=-10, cr=.14)), (f(52), KP(h=[.65, -1.05], w=5, b=[.2, -1.1], ff=[.5, 0], fb=[-.3, 0], lean=18, cr=.18, rx=.2)), (f(80), KP(**dict(st, rx=.2)))],
             [('hit', f(15)), ('hit', f(31)), ('hit', f(52))], note='Three heavy cuts; the third steps in.'),
        clip('BS_wade_overhead_perilous', [(0, KP(**st)), (f(36), KP(h=[-.15, -1.85], w=-150, b=[-.05, -1.75], ff=[.3, 0], fb=[-.36, 0], lean=-14, cr=.04)), (f(44), KP(h=[.6, -.5], w=70, b=[.45, -.6], ff=[.5, 0], fb=[-.36, 0], lean=36, cr=.34)), (f(84), KP(**st))],
             [('tell_perilous', 0), ('glint_start', f(30)), ('hit', f(44))], note='Unblockable overhead (dodge it).'),
        clip('BS_wade_shoulder_charge', [(0, KP(**st)), (f(12), KP(h=[.1, -1.2], w=-80, b=[.0, -1.25], ff=[.3, 0], fb=[-.5, 0], lean=20, cr=.22)), (f(24), KP(h=[.2, -1.2], w=-80, b=[.1, -1.25], ff=[.6, 0], fb=[-.4, 0], lean=30, cr=.2, rx=2.5)), (f(50), KP(**dict(st, rx=2.5)))],
             [('hit', f(22))], note='Shoulder-first rush, 2.5 m.'),
        clip('BS_wade_broken', [(0, KP(**st)), (f(12), KP(h=[.3, -.55], w=80, b=[.15, -.75], ff=[.3, 0], fb=[-.3, 0], lean=28, cr=.32)), (2.2, KP(h=[.3, -.57], w=82, b=[.15, -.77], ff=[.3, 0], fb=[-.3, 0], lean=30, cr=.34)), (2.2 + f(14), KP(**st))],
             [('broken_open', f(12)), ('broken_close', 2.2)], note='2.2 s window.'),
        clip('BS_wade_formation_call', [(0, KP(**st)), (.6, KP(h=[.05, -1.95], w=75, b=[.25, -1.2], ff=[.26, 0], fb=[-.34, 0], lean=-6, cr=.1)), (1.0, KP(h=[.1, -2.1], w=85, b=[.3, -1.15], ff=[.26, 0], fb=[-.34, 0], lean=-8, cr=.08)), (1.5, KP(h=[.1, -2.1], w=85, b=[.3, -1.15], ff=[.26, 0], fb=[-.34, 0], lean=-8, cr=.08)), (2.0, KP(**st))],
             [('call', 1.0)], note='Sword raised high: his line forms up (summon; game windup 1.0 s, call at 1.0).')]

# ---------------- Keepers (A poses) ----------------
def keeper_clips():
    I = A(); out = {}
    out['keeper_cinder_warden'] = [
        clip('KP_cinder_idle', [(0, A(sp=4, lua=(-10, 0, 8), rua=(-10, 0, -8), lla=-20, rla=-20)), (1.5, A(sp=6, lua=(-10, 0, 8), rua=(-10, 0, -8), lla=-20, rla=-20, drop=.04)), (3.0, A(sp=4, lua=(-10, 0, 8), rua=(-10, 0, -8), lla=-20, rla=-20))], loop=True),
        clip('KP_cinder_lamp_slam', [(0, A(sp=4, lla=-20, rla=-20)), (.9, A(sp=-14, ch=-6, lua=-170, rua=-170, lla=-20, rla=-20, hd=-10)), (1.1, A(sp=30, ch=12, lua=-70, rua=-70, lla=-10, rla=-10, lul=-30, lll=40, rul=10, rll=30, drop=.3)), (2.2, A(sp=4, lla=-20, rla=-20))],
             [('glint_start', .9 - f(6)), ('hit', 1.1)], note='Both fists climb over the lamp head, then slam the floor (fire ring VFX).'),
        clip('KP_cinder_grate_blast', [(0, A(sp=4)), (.7, A(sp=-16, ch=-10, lua=(20, 0, 40), rua=(20, 0, -40), lla=-30, rla=-30, hd=-12)), (.85, A(sp=10, ch=8, lua=(30, 0, 50), rua=(30, 0, -50), lla=-10, rla=-10)), (1.8, A(sp=10, ch=8, lua=(30, 0, 50), rua=(30, 0, -50), lla=-10, rla=-10)), (2.4, A(sp=4))],
             [('tell_perilous', 0), ('blast_start', .85), ('blast_end', 1.8)], note='Chest thrown forward, arms back: the grate breathes fire (perilous cone).'),
        clip('KP_cinder_ember_cut', [(0, A(sp=4, lla=-20, rla=-20)), (.5, A(sp=-6, ch=(0, -35, 0), rua=(-40, 0, -95), rla=-30, lla=-20)), (.6, A(sp=10, ch=(0, 40, 0), rua=(-75, 0, -10), rla=-10, lla=-20)), (1.25, A(sp=4, lla=-20, rla=-20))],
             [('glint_start', .5 - f(6)), ('hit', .5)], note='A backhand cut of the burning fist (game windup 0.5 s, hit at 0.5).'),
        clip('KP_cinder_cinder_rush', [(0, A(sp=4, lla=-20, rla=-20)), (1.0, A(sp=-10, ch=-6, lua=(30, 0, 30), rua=(30, 0, -30), lla=-40, rla=-40, lul=-30, lll=50, rul=10, rll=40, drop=.2)), (1.15, A(sp=30, ch=14, lua=(40, 0, 20), rua=(40, 0, -20), lla=-20, rla=-20, lul=-50, lll=30, rul=20, rll=20, drop=.1)), (1.45, A(sp=30, ch=14, lua=(40, 0, 20), rua=(40, 0, -20), lla=-20, rla=-20, lul=20, lll=40, rul=-50, rll=30, drop=.1)), (2.75, A(sp=4, lla=-20, rla=-20))],
             [('tell_ordinary', 0), ('glint_start', 1.0 - f(6)), ('hit', 1.0), ('rush_end', 1.45)], note='Crouches, then charges head-first leaving cinders (the game moves the body 7 m; root motion off).'),
        clip('KP_cinder_broken', [(0, A(sp=4, lla=-20, rla=-20)), (.2, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (1.1, A(sp=40, ch=18, hd=36, lua=(18, 0, 10), rua=(18, 0, -10), lla=-12, rla=-12, lul=-28, lll=50, rul=-12, rll=34, drop=.3)), (1.9, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (2.2 + f(14), A(sp=4, lla=-20, rla=-20))],
             [('broken_open', .2), ('broken_close', 2.2)], note='Broken posture: reels 2.2 s (the finisher window), arms low.')]
    out['keeper_rime_bride'] = [
        clip('KP_rime_idle', [(0, A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30)), (1.6, A(lua=(0, 0, 14), rua=(-30, 0, -6), rla=-34, hd=4)), (3.2, A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30))], loop=True, note='Her double plays every clip 0.5 s late at half alpha.'),
        clip('KP_rime_lance_thrust', [(0, A(rua=(-30, 0, -6), rla=-30)), (.5, A(sp=-8, rua=(-10, 0, -6), rla=-110, lul=-10)), (.65, A(sp=14, rua=-85, rla=-5, lul=-25, lll=20, root=(0, 0, .8))), (1.4, A(rua=(-30, 0, -6), rla=-30, root=(0, 0, .8)))],
             [('glint_start', .5 - f(6)), ('hit', .65)], note='Icicle lance thrust with a glide (0.8 m).'),
        clip('KP_rime_veil_sweep', [(0, A(lua=(0, 0, 10))), (.45, A(sp=-6, lua=(-20, 0, 100), lla=-10, ch=(0, -30, 0))), (.65, A(sp=8, lua=(-80, 0, 60), lla=-5, ch=(0, 35, 0))), (1.3, A(lua=(0, 0, 10)))],
             [('glint_start', .45 - f(6)), ('hit', .65)], note='Left arm drags the frost veil across in a wide arc.'),
        clip('KP_rime_copy_cast', [(0, A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30)), (.7, A(sp=-6, hd=-10, lua=(-150, 0, 20), rua=(-150, 0, -20), lla=-20, rla=-20)), (1.1, A(sp=10, lua=(-85, 0, 10), rua=(-85, 0, -10), lla=-5, rla=-5)), (1.4, A(sp=10, lua=(-85, 0, 10), rua=(-85, 0, -10), lla=-5, rla=-5)), (2.2, A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30))],
             [('glint_start', 1.1 - f(6)), ('cast', 1.1)], note="Both hands up as a mirror, then thrown forward: your own last power comes back (game windup 1.1 s)."),
        clip('KP_rime_broken', [(0, A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30)), (.2, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (1.1, A(sp=40, ch=18, hd=36, lua=(18, 0, 10), rua=(18, 0, -10), lla=-12, rla=-12, lul=-28, lll=50, rul=-12, rll=34, drop=.3)), (1.9, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (2.2 + f(14), A(lua=(0, 0, 10), rua=(-30, 0, -6), rla=-30))],
             [('broken_open', .2), ('broken_close', 2.2)], note='Broken posture: reels 2.2 s (the finisher window), arms low.')]
    out['keeper_linesman'] = [
        clip('KP_linesman_idle', [(0, A(lua=(0, 0, 20), rua=(0, 0, -20), lla=-10, rla=-10)), (1.2, A(lua=(0, 0, 24), rua=(0, 0, -24), lla=-14, rla=-14, sp=3)), (2.4, A(lua=(0, 0, 20), rua=(0, 0, -20), lla=-10, rla=-10))], loop=True),
        clip('KP_linesman_arc_slam', [(0, A(lua=(0, 0, 20), rua=(0, 0, -20))), (.8, A(sp=-10, lua=(0, 0, 150), rua=(0, 0, -150), lla=0, rla=0, hd=-10)), (1.0, A(sp=40, ch=10, lua=(-60, 0, 30), rua=(-60, 0, -30), lla=-10, rla=-10, lul=-30, lll=40, drop=.4)), (2.0, A(lua=(0, 0, 20), rua=(0, 0, -20)))],
             [('glint_start', .8 - f(6)), ('hit', 1.0)], note='Long copper arms spread, then hands slam the wired floor (strikes carry on wet floor).'),
        clip('KP_linesman_mend_reach', [(0, A(lua=(0, 0, 20), rua=(0, 0, -20))), (.6, A(sp=30, ch=(0, -40, 0), rua=(-60, 0, -40), rla=-10, lul=-20, lll=30)), (2.0, A(sp=32, ch=(0, -40, 0), rua=(-62, 0, -42), rla=-12, lul=-20, lll=30)), (2.5, A(lua=(0, 0, 20), rua=(0, 0, -20)))],
             [('mend_start', .6), ('mend_end', 2.0)], note='Reaches a long arm to a switch post and mends the circuit. Cut it before 2.0 s.'),
        clip('KP_linesman_line_whip', [(0, A(lua=(0, 0, 20), rua=(0, 0, -20))), (.6, A(sp=-4, ch=(0, -40, 0), rua=(-20, 0, -120), rla=-20)), (.75, A(sp=8, ch=(0, 45, 0), rua=(-80, 0, 20), rla=0)), (1.6, A(lua=(0, 0, 20), rua=(0, 0, -20)))],
             [('glint_start', .6 - f(6)), ('hit', .6)], note='The long copper arm cracks sideways like a live line (game windup 0.6 s, 9 m reach).'),
        clip('KP_linesman_broken', [(0, A(lua=(0, 0, 20), rua=(0, 0, -20))), (.2, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (1.1, A(sp=40, ch=18, hd=36, lua=(18, 0, 10), rua=(18, 0, -10), lla=-12, rla=-12, lul=-28, lll=50, rul=-12, rll=34, drop=.3)), (1.9, A(sp=34, ch=14, hd=30, lua=(15, 0, 12), rua=(15, 0, -12), lla=-10, rla=-10, lul=-25, lll=45, rul=-10, rll=30, drop=.25)), (2.2 + f(14), A(lua=(0, 0, 20), rua=(0, 0, -20)))],
             [('broken_open', .2), ('broken_close', 2.2)], note='Broken posture: reels 2.2 s (the finisher window), arms low.')]
    out['keeper_drowned_mercy'] = [
        clip('KP_mercy_idle', [(0, A(sp=8, hd=10, plant=False)), (2.0, A(sp=12, hd=14, drop=.05, plant=False)), (4.0, A(sp=8, hd=10, plant=False))], loop=True, note='Slow, tired breathing.'),
        clip('KP_mercy_tired_sweep', [(0, A(sp=8, plant=False)), (1.0, A(sp=-6, ch=(0, -35, 0), rua=(-30, 0, -80), rla=-20, plant=False)), (1.35, A(sp=16, ch=(0, 40, 0), rua=(-70, 0, -10), rla=-10, plant=False)), (2.6, A(sp=8, plant=False))],
             [('glint_start', 1.0 - f(6)), ('hit', 1.35)], note='A heavy arm drags across the water (wave VFX).'),
        clip('KP_mercy_rest', [(0, A(sp=8, plant=False)), (2.5, A(sp=40, ch=20, hd=30, lua=(10, 0, 10), rua=(10, 0, -10), drop=.6, plant=False)), (5.0, A(sp=40, ch=20, hd=30, lua=(10, 0, 10), rua=(10, 0, -10), drop=.6, plant=False))],
             [('rest', 2.5)], note='All basins clean: she sinks and rests (the gentle win).'),
        clip('KP_mercy_drown_hold', [(0, A(sp=8, plant=False)), (1.0, A(sp=30, ch=10, hd=10, lua=(40, 0, 20), rua=(40, 0, -20), lla=-10, rla=-10, drop=.3, plant=False)), (1.2, A(sp=20, ch=6, lua=(-60, 0, 10), rua=(-60, 0, -10), lla=-50, rla=-50, drop=.15, plant=False)), (3.5, A(sp=22, ch=8, lua=(-55, 0, 8), rua=(-55, 0, -8), lla=-60, rla=-60, drop=.2, plant=False)), (4.7, A(sp=8, plant=False))],
             [('tell_perilous', 0), ('glint_start', 1.0 - f(6)), ('grab', 1.0), ('hold_end', 3.5)], note='Hands sink under the water, then close round the player and hold them under (game windup 1.0 s, hold 2.5 s).')]
    out['keeper_bellwright'] = [
        clip('KP_bell_idle', [(0, A(lua=(0, 0, 25), rua=(0, 0, -25))), (1.0, A(lua=(6, 0, 25), rua=(-6, 0, -25), hd=3)), (2.0, A(lua=(0, 0, 25), rua=(0, 0, -25)))], loop=True, note='Bells sway on the beat (1 s = one beat at 60 bpm; scale to the music).'),
        clip('KP_bell_ring_left', [(0, A(lua=(0, 0, 25))), (.5, A(lua=(40, 0, 70), lla=-10)), (.75, A(lua=(-60, 0, 40), lla=-10, ch=(0, 15, 0))), (1.5, A(lua=(0, 0, 25)))], [('glint_start', .5 - f(6)), ('ring', .75)], note='The bell that rings next swings first.'),
        clip('KP_bell_ring_right', [(0, A(rua=(0, 0, -25))), (.5, A(rua=(40, 0, -70), rla=-10)), (.75, A(rua=(-60, 0, -40), rla=-10, ch=(0, -15, 0))), (1.5, A(rua=(0, 0, -25)))], [('glint_start', .5 - f(6)), ('ring', .75)]),
        clip('KP_bell_head_toll', [(0, A()), (.6, A(hd=-30, nk=-10, sp=-6)), (.9, A(hd=35, nk=10, sp=10)), (1.8, A())], [('glint_start', .6 - f(6)), ('ring', .9)], note='The great bell over the head tolls: the beat everyone keys to.'),
        clip('KP_bell_root_stomp', [(0, A()), (.5, A(lul=-60, lll=70, sp=-6)), (.65, A(lul=-5, lll=5, sp=8, drop=.15)), (1.4, A())], [('glint_start', .5 - f(6)), ('hit', .65)], note='Root stomp: a ring of roots heaves (TH_ VFX).')]
    seat = dict(plant=False)
    out['keeper_last_listener'] = [
        clip('KP_listener_story_idle', [(0, A(sp=8, hd=6, lua=-20, lla=-60, rua=-20, rla=-60, **seat)), (1.5, A(sp=10, hd=12, lua=-30, lla=-80, rua=-15, rla=-55, **seat)), (3.0, A(sp=8, hd=0, lua=-20, lla=-60, rua=-25, rla=-75, **seat)), (4.5, A(sp=8, hd=6, lua=-20, lla=-60, rua=-20, rla=-60, **seat))],
             loop=True, note='Seated, telling the story: small hand movements, the head tips.'),
        clip('KP_listener_pull', [(0, A(sp=8, lua=-20, lla=-60, rua=-20, rla=-60, **seat)), (2.0, A(sp=14, hd=-6, rua=(-70, 0, -10), rla=-10, lua=-20, lla=-60, **seat)), (6.0, A(sp=14, hd=-6, rua=(-72, 0, -10), rla=-14, lua=-20, lla=-60, **seat)), (7.5, A(sp=8, lua=-20, lla=-60, rua=-20, rla=-60, **seat))],
             [('pull_start', 2.0), ('pull_end', 6.0)], note='One paw slowly held out: the room pulls at the player (violet threads VFX).')]
    out['keeper_kings_shadow'] = [
        clip('KP_shadow_haze_lunge', [(0, KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06)), (f(18), KP(h=[-.3, -1.0], w=-2, b=[.25, -1.1], ff=[.3, 0], fb=[-.5, 0], lean=-8, cr=.24)),
                                         (f(24), KP(h=[.8, -1.1], w=0, b=[-.5, -1.0], ff=[.7, 0], fb=[-.45, 0], lean=26, cr=.26, rx=3.0)), (f(54), KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06, rx=3.0))],
             [('glint_start', f(12)), ('hit', f(24))], note='A 3 m lunge through violet haze. Its other attacks are the player\'s own strings: PL_ clips play on this rig.'),
        clip('KP_shadow_idle', [(0, KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06)), (1.2, KP(h=[.3, -1.02], w=-18, b=[-.1, -1.12], ff=[.26, 0], fb=[-.3, 0], lean=6, cr=.09)), (2.4, KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06))],
             loop=True, note='Your own guard, mirrored, breathing.'),
        clip('KP_shadow_eclipse', [(0, KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06)), (1.6, KP(h=[.15, -2.05], w=80, b=[.05, -2.0], ff=[.2, 0], fb=[-.2, 0], lean=-8, cr=.02)), (7.6, KP(h=[.15, -2.07], w=82, b=[.05, -2.02], ff=[.2, 0], fb=[-.2, 0], lean=-10, cr=.04)), (8.6, KP(h=[.3, -1.0], w=-20, b=[-.1, -1.1], ff=[.26, 0], fb=[-.3, 0], lean=4, cr=.06))],
             [('tell_perilous', 0), ('eclipse_start', 1.6), ('eclipse_end', 7.6)], note='Blade and hand raised: the light goes out for 6 s (game windup 1.6 s).')]
    return out

# ---------------- the Celestial puppet ----------------
def puppet_clips():
    hang = A(sp=12, ch=6, hd=40, nk=10, lua=(5, 0, 6), rua=(5, 0, -6), lla=-8, rla=-8, lul=-6, rul=4, lll=10, rll=14, drop=.04)
    return [
        clip('BS_puppet_hang', [(0, hang), (1.8, A(hang, hd=(46, 0, 12), lua=(10, 0, 4), sp=14)), (3.6, hang)], loop=True, note='Slack on its threads, head lolled. Silent.'),
        clip('BS_puppet_beckon', [(0, hang), (.8, A(hang, hd=(20, 0, -20), rua=(-70, 0, -20), rla=-90)), (1.2, A(hang, hd=(20, 0, -20), rua=(-70, 0, -20), rla=-40)), (1.6, A(hang, hd=(20, 0, -20), rua=(-70, 0, -20), rla=-90)), (2.4, hang)],
             note='Plays with the player: one hand curls them closer.'),
        clip('BS_puppet_catch', [(0, hang), (.6, A(hang, sp=-10, hd=0, lua=(-150, 0, 20), rua=(-150, 0, -20), lla=0, rla=0, drop=-.3)), (.75, A(sp=20, hd=10, lua=-80, rua=-80, lla=-20, rla=-20, root=(0, .0, 2.0))), (1.6, A(hang, root=(0, 0, 2.0)))],
             [('glint_start', .6 - f(6)), ('catch', .75)], note='Jerked forward on its threads, both arms wide: a catch knocks the player back 6 m.'),
        clip('BS_puppet_slack', [(0, hang), (.15, A(sp=40, ch=20, hd=60, lua=(20, 0, 2), rua=(20, 0, -2), lul=-40, lll=80, rul=-30, rll=70, drop=.6, plant=False)), (2.2, A(sp=42, ch=22, hd=62, lua=(22, 0, 2), rua=(22, 0, -2), lul=-40, lll=80, rul=-30, rll=70, drop=.62, plant=False)), (2.6, hang)],
             [('broken_open', .15), ('broken_close', 2.2)], note='Break: hangs slack 2.2 s.'),
        clip('BS_puppet_thread_cut', [(0, A(sp=40, ch=20, hd=60, drop=.6, plant=False)), (.1, A(sp=40, ch=20, hd=60, drop=.6, rua=(20, 0, -40), plant=False)), (.4, A(sp=40, ch=20, hd=60, drop=.6, rua=(40, 0, -10), plant=False, scale={'thread_RightHand': (1, .001, 1)})), (1.2, A(hang, rua=(30, 0, -4), scale={'thread_RightHand': (1, .001, 1)}))],
             [('thread_cut', .1)], note='A crushing blow cuts a thread (RightHand here; the build picks which). The thread scales to nothing; that arm then hangs dead.'),
        clip('BS_puppet_slap', [(0, hang), (.5, A(hang, hd=(20, 0, 0), sp=-4, rua=(-40, 0, -100), rla=-30)), (.62, A(hang, hd=(20, 0, 0), sp=8, ch=(0, 35, 0), rua=(-80, 0, 15), rla=-10)), (1.2, hang)],
             [('glint_start', .5 - f(6)), ('hit', .5)], note='An open-handed slap on its threads. Never meant to kill: parried, it fills the break bar.'),
        clip('BS_puppet_inhabited', [(0, hang), (1.5, A(sp=-4, hd=-6, lua=(0, 0, 70), rua=(0, 0, -70), lla=-10, rla=-10)), (4.0, A(sp=-6, hd=-10, lua=(0, 0, 75), rua=(0, 0, -75), lla=-12, rla=-12))],
             [('eyes_open', 1.5)], note='Phase 2: it straightens, arms open, as the chorus fills the space behind.')]

# ---------------- wildlife (A poses on the quad / bird rigs) ----------------
def quad_clips(id, kind):
    out = []
    if kind == 'bird':
        gl = A(lua=(0, 0, 0), rua=(0, 0, 0), lul=40, rul=40, lll=-60, rll=-60, plant=False)
        up = A(gl, lua=(0, 0, 40), rua=(0, 0, -40), lla=(0, 0, -15), rla=(0, 0, 15)); dn = A(gl, lua=(0, 0, -30), rua=(0, 0, 30), lla=(0, 0, 10), rla=(0, 0, -10))
        perch = A(lua=(0, 80, -70), rua=(0, -80, 70), lla=(0, 0, -20), rla=(0, 0, 20))
        out.append(clip(f'WL_{id}_perch', [(0, perch), (1.5, A(perch, hd=(0, 30, 0))), (3.0, perch)], loop=True))
        out.append(clip(f'WL_{id}_glide', [(0, gl), (1.0, A(gl, lua=(0, 0, 6), rua=(0, 0, -6), sp=(0, 0, 4))), (2.0, gl)], loop=True))
        out.append(clip(f'WL_{id}_flap', [(0, up), (.25, dn), (.5, up)], loop=True))
        # v2 (12/04, living world pose words): hop, peck, sit, hunker, stun
        hop = A(perch, lul=-20, rul=-20, lll=30, rll=30); out.append(clip(f'WL_{id}_walk', [(0, perch), (.15, A(hop, drop=-.04)), (.3, perch)], loop=True, note='A hop.'))
        peck = A(perch, sp=30, nk=50, hd=20); out.append(clip(f'WL_{id}_graze', [(0, perch), (.3, peck), (.45, A(peck, nk=60)), (.6, peck), (1.2, perch)], loop=True, note='Pecks at the ground.'))
        sit = A(perch, lul=60, rul=60, lll=-110, rll=-110, nk=-10, plant=True); out.append(clip(f'WL_{id}_lie', [(0, sit), (2.0, A(sit, nk=-14)), (4.0, sit)], loop=True, note='Settled on the ground at night.'))
        hk = A(sit, nk=-30, hd=10, lua=(0, 70, -60), rua=(0, -70, 60)); out.append(clip(f'WL_{id}_hunker', [(0, hk), (1.5, A(hk, sp=4)), (3.0, hk)], loop=True, note='Fluffed and tucked against a storm.'))
        sn = A(perch, lua=(0, 0, 35), rua=(0, 0, -35)); out.append(clip(f'WL_{id}_stun', [(0, sn), (.08, A(sn, hd=(0, 20, 0))), (.16, A(sn, hd=(0, -20, 0))), (.24, sn)], loop=True, note='Shocked: wings half out, twitching.'))
        return out
    def gait(a, k, bob):
        s1 = A(lua=-a, lla=k * .2, rua=a, rla=k, lul=a, lll=k, rul=-a, rll=k * .2, tl=8)
        s2 = A(lua=a, lla=k, rua=-a, rla=k * .2, lul=-a, lll=k * .2, rul=a, rll=k, tl=8)
        return s1, s2
    idle = A(nk=8, tl=5); look = A(nk=-10, hd=(0, 25, 0), tl=10)
    out.append(clip(f'WL_{id}_idle', [(0, idle), (1.5, look), (3.0, idle)], loop=True))
    graze = A(nk=60, hd=30, tl=4); out.append(clip(f'WL_{id}_graze', [(0, idle), (.8, graze), (2.4, A(graze, jw=8)), (3.2, idle)]))
    s1, s2 = gait(18, 30, 0); out.append(clip(f'WL_{id}_walk', [(0, s1), (.45, s2), (.9, s1)], loop=True, note='One stride 0.9 s; drive the root from the walk speed.'))
    r1, r2 = gait(34, 55, 0); r1 = A(r1, sp=-6, nk=-6, tl=20); r2 = A(r2, sp=6, nk=4, tl=20)
    out.append(clip(f'WL_{id}_run', [(0, r1), (.2, r2), (.4, r1)], loop=True, note='Gallop cycle 0.4 s.'))
    out.append(clip(f'WL_{id}_attack', [(0, idle), (.35, A(nk=-25, hd=-20, jw=0, lua=-20, rua=-20, lul=20, rul=20, lll=40, rll=40, sp=-6)), (.5, A(nk=20, hd=10, jw=35, lua=-50, rua=-50, lul=-10, rul=-10, root=(0, 0, .6))), (1.1, A(idle, root=(0, 0, .6)))],
                    [('glint_start', .35 - f(6)), ('hit', .5)], note='Snap, gore or swipe by animal; 0.6 m lunge.'))
    out.append(clip(f'WL_{id}_hurt', [(0, idle), (.12, A(nk=-20, sp=10, tl=-10, drop=.05)), (.6, idle)]))
    # v2 (12/04, living world pose words): lie (night), hunker (storm), stun (Shock), slip (ice), swim (Flounder)
    lie = A(lua=-80, lla=150, rua=-80, rla=150, lul=70, lll=-140, rul=70, rll=-140, nk=-5, tl=-5)
    out.append(clip(f'WL_{id}_lie', [(0, lie), (2.0, A(lie, nk=-15, hd=(0, 15, 0))), (4.0, lie)], loop=True, note='Lying with the legs folded under (night).'))
    hk = A(lie, nk=-35, hd=25, tl=-20, lua=-70, rua=-70)
    out.append(clip(f'WL_{id}_hunker', [(0, hk), (1.5, A(hk, sp=4, nk=-38)), (3.0, hk)], loop=True, note='Folded down, head low and tucked, tail in: sheltering from a storm.'))
    sn = A(lua=-10, rua=10, lul=10, rul=-10, lll=-5, rll=-5, nk=-10, tl=30)
    out.append(clip(f'WL_{id}_stun', [(0, sn), (.06, A(sn, hd=(0, 0, 8), sp=(0, 0, 3))), (.12, A(sn, hd=(0, 0, -8), sp=(0, 0, -3))), (.18, sn)], loop=True, note='Shocked: legs locked stiff, shaking.'))
    sl = A(lua=-60, rua=-60, lla=20, rla=20, lul=50, rul=50, lll=-20, rll=-20, nk=-15, tl=10)
    out.append(clip(f'WL_{id}_slip', [(0, idle), (.15, A(sl, lua=(-60, 0, 20), rua=(-60, 0, -20))), (.6, sl), (1.0, A(sl, lua=(-55, 0, 25), rua=(-65, 0, -15)))], loop=True, note='Legs splayed on ice, scrambling.'))
    sw1 = A(lua=-50, lla=60, rua=10, rla=10, lul=30, lll=-40, rul=-20, rll=0, nk=-30, hd=-20, tl=-10, plant=False); sw2 = A(sw1, lua=10, lla=10, rua=-50, rla=60, lul=-20, lll=0, rul=30, rll=-40)
    out.append(clip(f'WL_{id}_swim', [(0, sw1), (.4, sw2), (.8, sw1)], loop=True, note='Paddling with the head up (the body sits in the water; Flounder).'))
    down = A(hp=(0, 0, 80), lua=(-30, 0, 0), rua=(-20, 0, 0), lul=-20, rul=-10, nk=-20, plant=False, drop=.35 if id not in ('rabbit', 'fox', 'marmot', 'coyote', 'lynx', 'wolverine', 'beaver', 'otter') else .12)
    out.append(clip(f'WL_{id}_fall', [(0, idle), (.5, down), (1.5, down)], [('down', .5)], note='Falls on its side. Calcification (fresh, calcifying, stone) is a material swap after this; no blood.'))
    return out

# ---------------- build ----------------
def main(out):
    os.makedirs(out + '/anim', exist_ok=True); man = {'fps': 60, 'interpolation': 'LINEAR', 'sets': {}}
    def put(key, file, root, rig, clips, weapon=None, kind='cast'):
        for c in clips:
            if weapon and not c['meta'].get('weapon'): c['meta']['weapon'] = weapon
        info = write_glb(f'{out}/anim/{file}', root, MATS, animations=bake2(rig, clips))
        man['sets'][key] = dict(file=f'anim/{file}', kind=kind, **info, clips=[c['meta'] for c in clips])
    comp = companion_clips(); cast = {c[0]: c for c in CAST}
    for cid, (wpn, clips) in comp.items():
        J, B, sk = human(cid, cast[cid][2], cast[cid][3]); rig = AM.Rig(J)
        put(cid, f'{cid}_anims.glb', assemble(f'{cid}_anims', J, B, {'height_m': cast[cid][2], 'rig': 'SkeletonProfileHumanoid names'}, sk), rig, clips, wpn, 'companion')
    import boss_models as BM   # v2 (12/04): Cassius's new moves and the five priests
    cw, cc = cassius_clips()
    for cid, (wpn, clips) in (('cassius', (cw, cc + BM.cassius_extra())), ('wade_boss', wade_boss_clips())):
        src = 'cassius' if cid == 'cassius' else 'wade'; J, B, sk = human(src, cast[src][2], cast[src][3]); rig = AM.Rig(J)
        put(cid, f'{cid}_anims.glb', assemble(f'{cid}_anims', J, B, {'height_m': cast[src][2], 'rig': 'SkeletonProfileHumanoid names'}, sk), rig, clips, wpn, 'boss')
    for pid, clips in BM.priest_clips().items():
        J, B, sk, H, name, note = BM.priest_body(pid); rig = AM.Rig(J)
        put(f'priest_{pid}', f'priest_{pid}_anims.glb', assemble(f'priest_{pid}_anims', J, B, {'height_m': H, 'name': name, 'note': note, 'rig': 'SkeletonProfileHumanoid names'}, sk), rig, clips, None, 'boss')
    kc = keeper_clips()
    for kid, name, pw, fn in KEEPERS:
        J, B, note = fn(); rig = AM.Rig(J) if kid == 'keeper_kings_shadow' else Rig2(J); rig.quad = False
        if kid == 'keeper_kings_shadow':
            pl = AM.player_clips(rig)
            extra = [c for c in pl if c['name'].startswith('PL_slash') or c['name'] in ('PL_parry', 'PL_dodge_back')]
            for c in extra: c['name'] = c['name'].replace('PL_', 'KP_shadow_mirror_'); c['meta'] = dict(c['meta'], clip=c['name'], note='The player\'s own move, as the King\'s Shadow plays it.')
            clips = kc[kid] + extra
            Jr = J; root = assemble(f'{kid}_anims', J, B, {'power': pw}, None)
            for c in kc[kid]: c['meta']['weapon'] = None
            info = write_glb(f'{out}/anim/{kid}_anims.glb', root, MATS, animations=AM.bake(rig, extra, AM.solve_player) + bake2(rig, kc[kid]))
            man['sets'][kid] = dict(file=f'anim/{kid}_anims.glb', kind='keeper', **info, clips=[c['meta'] for c in kc[kid] + extra]); continue
        put(kid, f'{kid}_anims.glb', assemble(f'{kid}_anims', J, B, {'power': pw}, None), rig, kc[kid], None, 'keeper')
    J, root = WM.build_puppet(); root.name = 'celestial_puppet_anims'; rig = Rig2(J, threads=['thread_' + b for b in WM.PUPPET_THREADS]); rig.quad = False
    put('celestial_puppet', 'celestial_puppet_anims.glb', root, rig, puppet_clips(), None, 'boss')
    for w in WM.build_wildlife():
        rig = Rig2(w['J'], WM.QB, WM.QP); rig.quad = True; w['root'].name = w['id'] + '_anims'
        put('wl_' + w['id'], f"wl_{w['id']}_anims.glb", w['root'], rig, quad_clips(w['id'], w['kind']), None, 'wildlife')
    man['rules'] = ('Same as clips.json. Marks: CP_<id>_mark clips carry mark_<name> events (opened_up, charged, rattled, wet, held); tandem cues open a 0.8 s '
                    'window. Puppet threads stay vertical (rotation tracks on thread_<Bone>); a cut thread scales to nothing.')
    json.dump(man, open(out + '/anim/clips_cast.json', 'w'), indent=1)
    return man

if __name__ == '__main__':
    m = main(sys.argv[1]); print({k: len(v['clips']) for k, v in m['sets'].items()}, sum(len(v['clips']) for v in m['sets'].values()))
