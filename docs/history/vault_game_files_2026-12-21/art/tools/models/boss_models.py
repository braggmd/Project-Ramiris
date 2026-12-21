"""Ramiris bosses v2 (DRAFT, art thread, 2026-12-04): the five priests (Cassius's five fingers) and Cassius's new moves.

Looks follow the boss kit (kit/bosses_fight.js FING) and the story notes: each priest wears the crimson sash and the hand's
mark (five crimson finger bars on the chest) and carries the props their Stand uses. Clips match the boss data
(data/bosses/hunt_<id>.json, archon_cassius.json): one BS_<id>_<move> clip per move whose first timing event ('hit',
'grab', 'call', 'cast', 'pull_start') sits at the move's windup, so the combat side plays it at speed 1 on a plain windup.
Plus idle, broken (stretched to the reel) and rest (the withdraw at a quarter health, or the fall).
K poses as in anim_cast.py: h = right (prop) hand [forward, height], b = left hand, w = prop angle (0 forward, -90 up,
90 down), lean, cr (crouch), rx (root travel, off in game), head.
"""
import math
import numpy as np
from glb_kit import *
from cast_models import human, M
from ramiris_models import add

CRIMSON = '#7a2030'

# ------------------------------------------------------------------ props (built on the hand, +Y from the grip)
def _grip(J, side):
    return J[side + 'Hand'] + np.array([0, -.05, .01])

def p_purse(J, s):
    g = _grip(J, 'Right'); cord, leather, coin = M('#5a4a30'), M('#6a4a2a'), M('#c8a040')
    return [P(seg(g, g + [0, .32 * s, 0], .006 * s, .006 * s, 4), cord), P(ellipsoid(.07 * s, .085 * s, .06 * s, 4, 8), leather, g + [0, .4 * s, 0]),
            P(prism(8, .025 * s, .025 * s, .012 * s), coin, g + [0, .48 * s, 0])]

def p_ledger(J, s):
    g = J['LeftHand'] + np.array([0, -.06, .05]); cov, page = M('#4a2a22'), M('#e8dcc0')
    return [P(box(.17 * s, .23 * s, .045 * s), cov, g), P(box(.155 * s, .215 * s, .05 * s), page, g + [.01 * s, 0, 0])]

def p_crook(J, s):
    g = _grip(J, 'Right'); wood = M('#6a4a2e'); top = g + [0, 1.25 * s, 0]
    parts = [P(seg(g + [0, -.45 * s, 0], top, .018 * s, .016 * s, 6), wood)]
    pts = [top + [0, .08 * s * math.sin(a), .1 * s * (1 - math.cos(a))] for a in np.linspace(0, math.pi * 1.25, 6)]
    for a, b in zip(pts[:-1], pts[1:]): parts.append(P(seg(a, b, .016 * s, .016 * s, 5), wood))
    return parts

def p_chain(J, s):
    g = J['LeftHand'] + np.array([0, -.05, 0]); iron = M('#4a4650')
    return [P(prism(8, .035 * s, .035 * s, .012 * s), iron, g + [0, -.03 * s * k, 0], rz=90 * (k % 2)) for k in range(6)]

def p_scalpel(J, s):
    g = _grip(J, 'Right'); steel, handle = M('#c8ccd4'), M('#3a3030')
    return [P(seg(g + [0, -.05 * s, 0], g + [0, .06 * s, 0], .012 * s, .012 * s, 5), handle), P(box(.006 * s, .16 * s, .022 * s), steel, g + [0, .14 * s, 0])]

def p_flask(J, s):
    g = J['LeftHand'] + np.array([0, -.08, .03]); glass, sludge, cork = M('#9ab8a0'), M('#5a7a2a', emit='#4a6a1a'), M('#8a6a4a')
    return [P(ellipsoid(.06 * s, .07 * s, .06 * s, 4, 8), sludge, g), P(ellipsoid(.066 * s, .076 * s, .066 * s, 4, 8), glass, g + [0, .004 * s, 0]),
            P(seg(g + [0, .06 * s, 0], g + [0, .13 * s, 0], .02 * s, .018 * s, 6), glass), P(prism(6, .02 * s, .02 * s, .02 * s), cork, g + [0, .13 * s, 0])]

def p_page_blade(J, s):
    g = _grip(J, 'Right'); paper, ink, hilt = M('#e8dcc0'), M('#1a1414'), M('#2a2a44')
    out = [P(seg(g + [0, -.06 * s, 0], g + [0, .05 * s, 0], .014 * s, .014 * s, 5), hilt), P(box(.06 * s, .015 * s, .05 * s), hilt, g + [0, .06 * s, 0]),
           P(box(.004 * s, .55 * s, .045 * s), paper, g + [0, .34 * s, 0])]
    for k in range(5): out.append(P(box(.006 * s, .005 * s, .03 * s), ink, g + [0, (.15 + k * .09) * s, 0]))
    return out

def p_open_book(J, s):
    g = J['LeftHand'] + np.array([0, -.04, .08]); cov, page = M('#6a2a2a'), M('#ece2c8')
    out = []
    for sx in (1, -1): out += [P(box(.13 * s, .2 * s, .012 * s), cov, g + [sx * .065 * s, 0, 0], ry=sx * 18), P(box(.12 * s, .19 * s, .016 * s), page, g + [sx * .062 * s, 0, .006 * s], ry=sx * 18)]
    return out

def p_wick_pole(J, s):
    g = _grip(J, 'Right'); pole, brass, flame = M('#3a3030'), M('#b8903a'), M('#ffb04a', emit='#ff7a1e')
    top = g + [0, 1.35 * s, 0]
    return [P(seg(g + [0, -.3 * s, 0], top, .016 * s, .014 * s, 6), pole), P(prism(8, .03 * s, .02 * s, .06 * s), brass, top),
            P(seg(top + [0, .06 * s, 0], top + [0, .06 * s, .2 * s], .006 * s, .006 * s, 4), brass), P(ellipsoid(.03 * s, .06 * s, .03 * s, 3, 6), flame, top + [0, .12 * s, .2 * s])]

def p_candle(J, s):
    g = J['LeftHand'] + np.array([0, -.02, .03]); wax, flame = M('#e8e0c8'), M('#ffd27a', emit='#ff9a40')
    return [P(prism(10, .035 * s, .035 * s, .2 * s), wax, g), P(ellipsoid(.018 * s, .04 * s, .018 * s, 3, 6), flame, g + [0, .24 * s, 0])]

# ------------------------------------------------------------------ the five fingers
PRIESTS = [
 ('almoner', 'Ysolde Varn, the Almoner', 1.68, dict(garment='robe', body='A', c1='#7a5a40', c2='#e8dcc0', c3='#4a3a2e', hair='bun', hairC='#8a7a6a', skin='#d4a07a', scarf='#c8b890', sash=CRIMSON, mark=CRIMSON, belt='#3a2a20'),
  (p_purse, p_ledger), 'Thrum (Ringing) edge. Warm and ordinary: a soup-kitchen robe, a heavy purse on a cord, the ledger with every name in it.'),
 ('shepherd', 'Radomir Kessel, the Shepherd', 1.86, dict(garment='coat', body='B', build=.6, c1='#5a5434', c2='#8a7a50', c3='#3a3428', hair='curls', hairC='#6a5a44', skin='#c98f69', hat='#3a3428', sash=CRIMSON, mark=CRIMSON, belt='#2a2018'),
  (p_crook, p_chain), 'Draw edge. A drover in a brimmed hat; the crook that binds, and the end of his Hulk\'s chain.'),
 ('mender', 'Baltasar Ondrák, the Mender', 1.72, dict(garment='apron', body='B', hunch=.25, c1='#3a4a4a', c2='#d8d0c0', c3='#2a3030', hair='short', hairC='#a8a8a0', skin='#e0b28e', satchel='#5a4a3a', sash=CRIMSON, mark=CRIMSON),
  (p_scalpel, p_flask), 'Aqua edge. An old surgeon in a stained apron: scalpel in one hand, a flask of the living sludge in the other.'),
 ('reader', 'Konstantin Ruhl, the Reader', 1.80, dict(garment='robe', body='B', build=.2, c1='#2a2a44', c2='#4a4a6a', c3='#1a1a2a', hair='short', hairC='#4a4038', skin='#ecc7a8', sash=CRIMSON, mark=CRIMSON),
  (p_page_blade, p_open_book), 'Volt edge. A thin clerk in ink-blue: a blade with a page\'s edge, and the stolen clause open in his other hand.'),
 ('chandler', 'Mathilde Saur, the Chandler', 1.70, dict(garment='tabard', body='A', c1='#4a3a2a', c2='#8a6a3a', c3='#2a2018', hair='braid', hairC='#2a1e16', skin='#b97d58', sash=CRIMSON, mark=CRIMSON, belt='#2a1e16'),
  (p_wick_pole, p_candle), 'Pyre edge. The lamplighter: a long wick pole she swings like a whip, and a candle she drinks the light from.'),
]

def priest_body(pid):
    for id, name, H, o, props, note in PRIESTS:
        if id != pid: continue
        J, B, sk = human('priest_' + id, H, o); s = H / 1.75
        for fn, bone in zip(props, ('RightHand', 'LeftHand')):
            for part in fn(J, s): add(B, bone, part)
        return J, B, sk, H, name, note
    raise KeyError(pid)

# ------------------------------------------------------------------ clips
def _clips():
    from anim_cast import clip, KP, f
    return clip, KP, f

def strike(name, st, windup, active, recover, wind, hit, follow=None, ev='hit', note='', antic=None):
    """A move: stance -> anticipation -> windup end (the timing event) -> follow through -> stance. Times in seconds,
    from the boss data (windup, active, recover)."""
    clip, KP, f = _clips()
    def mix(x, y, t): return [p + (q - p) * t for p, q in zip(x, y)] if isinstance(x, list) else x + (y - x) * t
    a = antic or {k: mix(v, wind[k], .4) if k in wind else v for k, v in st.items()}
    keys = [(0, KP(**st)), (windup * .55, KP(**a)), (max(windup - f(5), windup * .8), KP(**wind)), (windup, KP(**hit))]
    end = windup + active
    keys.append((end, KP(**(follow or hit))))
    keys.append((end + recover, KP(**st)))
    return clip(name, keys, [('glint_start', max(0, windup - f(8))), (ev, windup)], note=note)

def hold(name, st, windup, active, recover, pose, ev='cast', note='', mid=None):
    """A cast or call: build to the pose at the windup, hold it through the active time, settle."""
    clip, KP, f = _clips()
    keys = [(0, KP(**st)), (windup * .6, KP(**(mid or pose))), (windup, KP(**pose)), (windup + max(active, f(6)), KP(**pose)), (windup + max(active, f(6)) + recover, KP(**st))]
    return clip(name, keys, [(ev, windup)], note=note)

def idle_broken_rest(pid, st, extra_rest=None):
    clip, KP, f = _clips()
    br = dict(st, lean=30, cr=.3, h=[.3, -.62], b=[.1, -.8], head=12)
    rest = extra_rest or dict(st, lean=-8, cr=.12, rx=-.8, head=-6)
    return [clip(f'BS_{pid}_idle', [(0, KP(**st)), (1.1, KP(**dict(st, lean=st.get('lean', 0) + 2, cr=st.get('cr', 0) + .02))), (2.2, KP(**st))], loop=True, note='Breathing, props held.'),
            clip(f'BS_{pid}_broken', [(0, KP(**st)), (f(12), KP(**br)), (2.2, KP(**dict(br, lean=32, cr=.32))), (2.2 + f(14), KP(**st))], [('broken_open', f(12)), ('broken_close', 2.2)], note='Posture broken: 2.2 s window, stretched to the reel.'),
            clip(f'BS_{pid}_rest', [(0, KP(**st)), (.5, KP(**rest)), (1.4, KP(**rest))], note='The withdraw at a quarter health (the chase starts), or the fall: steps back, props close to the body.')] + spent_clips(pid, st)

def spent_clips(pid, st):
    """v2 (combat 12/04, BossMoves.PriestSpent): Cassius spends a spared priest. kneel: down on both knees, head bowed, props let go;
    ash_fade: from the kneel the body slumps forward and settles low while the ash VFX (a dissolve on the material) runs from 0.3 s."""
    clip, KP, f = _clips()
    kn = dict(st, cr=.42, lean=18, head=22, h=[.18, -.55], b=[.12, -.58], ff=[.1, 0], fb=[-.1, 0])
    sl = dict(kn, cr=.5, lean=48, head=34, h=[.36, -.32], b=[.3, -.34])
    return [clip(f'BS_{pid}_kneel', [(0, KP(**st)), (.5, KP(**dict(kn, cr=.3, lean=10))), (.9, KP(**kn)), (2.0, KP(**dict(kn, head=26)))], [('knees_down', .9)], loop=False,
                 note='Spent: Cassius takes the spared priest. They kneel and bow, props dropped. Hold the last frame until ash_fade.'),
            clip(f'BS_{pid}_ash_fade', [(0, KP(**kn)), (.3, KP(**dict(kn, lean=24))), (1.4, KP(**sl)), (2.4, KP(**dict(sl, cr=.56, lean=56)))], [('ash_start', .3), ('ash_done', 2.4)],
                 note='Spent: slumps forward as they burn to ash from the edges (the dissolve is VFX/material, from ash_start to ash_done). No gore.')]

def priest_clips():
    out = {}
    # ---- the Almoner: purse right (cord down), ledger left at the chest
    st = dict(h=[.12, -.98], w=85, b=[.3, -1.35], ff=[.2, 0], fb=[-.22, 0], lean=2, cr=.03)
    out['almoner'] = idle_broken_rest('almoner', st) + [
        strike('BS_almoner_purse_strike', st, .55, .2, .6, dict(st, h=[-.3, -1.35], w=-160, lean=-6), dict(st, h=[.62, -1.15], w=-5, lean=12, ff=[.32, 0]), dict(st, h=[.5, -.95], w=60, lean=10, ff=[.32, 0]), note='The heavy purse swung on its cord.'),
        hold('BS_almoner_ledger_call', st, 1.0, .3, .8, dict(st, b=[.4, -1.55], h=[.15, -1.9], w=-90, head=-10, lean=-4), 'call', mid=dict(st, b=[.38, -1.45], h=[.32, -1.4], w=60, head=8), note='Writes your name, then lifts the pen: two binders answer.'),
        strike('BS_almoner_hostage_bind', st, .9, .3, .9, dict(st, h=[-.15, -1.55], w=-120, lean=-8), dict(st, h=[.72, -1.4], w=0, lean=14, ff=[.34, 0]), ev='grab', note="A binder's coil thrown from her hand (grab)."),
        hold('BS_almoner_alms_storm', st, 1.3, .4, 1.0, dict(st, h=[.5, -.95], w=60, b=[.5, -.95], cr=.32, lean=22), 'cast', mid=dict(st, h=[.1, -1.9], w=-90, b=[.15, -1.85], lean=-6), note='Both hands up, then down: a ring of coins rolls out.'),
        strike('BS_almoner_debt_chain', st, 1.1, .3, 1.0, dict(st, h=[-.35, -1.7], w=-170, b=[.2, -1.3], lean=-8), dict(st, h=[.75, -1.25], w=10, b=[.2, -1.3], lean=16, ff=[.34, 0]), dict(st, h=[.3, -1.45], w=-60, lean=-4), note='The chain of seals at her wrist cracks out overhand, then drags back (the debt).')]
    # ---- the Shepherd: crook planted upright, chain end in the left hand
    st = dict(h=[.28, -1.2], w=-82, b=[.12, -1.02], ff=[.24, 0], fb=[-.28, 0], lean=3, cr=.05)
    out['shepherd'] = idle_broken_rest('shepherd', st) + [
        strike('BS_shepherd_crook_swing', st, .6, .2, .6, dict(st, h=[-.2, -1.5], w=-150, lean=-8), dict(st, h=[.62, -1.2], w=10, lean=14, ff=[.34, 0]), dict(st, h=[.45, -1.05], w=60, lean=10), note='A wide hook of the crook.'),
        strike('BS_shepherd_crook_bind', st, .9, .3, .9, dict(st, h=[.2, -1.7], w=-60, lean=-4), dict(st, h=[.82, -1.5], w=-15, lean=16, rx=.3, ff=[.36, 0]), dict(st, h=[.25, -1.35], w=-40, lean=-6, rx=.3), ev='grab', note='Reaches the hook for your neck and drags (grab).'),
        hold('BS_shepherd_release_warden', st, 1.2, .3, .8, dict(st, h=[.45, -1.0], w=-60, b=[.6, -1.0], lean=14), 'call', mid=dict(st, h=[.3, -1.6], w=-80, b=[.3, -1.6], lean=-4), note='Lifts the bar off a pen and throws it down: a Warden comes out.'),
        hold('BS_shepherd_herd_call', st, 1.0, .3, .8, dict(st, h=[.1, -2.02], w=-90, head=-14, lean=-6), 'call', note='The crook raised high: thralls come at his call.'),
        hold('BS_shepherd_chain_hulk', st, 1.6, .4, 1.0, dict(st, b=[.55, -.9], lean=10, cr=.1), 'call', mid=dict(st, b=[.4, -1.5], lean=-4, head=-6), note="Holds the Hulk's chain up, then lets it fall: the Hulk is loosed.")]
    # ---- the Mender: scalpel low in the right hand, flask in the left; an old man's stoop
    st = dict(h=[.3, -1.08], w=-15, b=[.22, -1.2], ff=[.22, 0], fb=[-.26, 0], lean=8, cr=.06)
    out['mender'] = idle_broken_rest('mender', st) + [
        strike('BS_mender_scalpel_cut', st, .5, .2, .5, dict(st, h=[.1, -1.38], w=150, lean=2), dict(st, h=[.58, -1.1], w=-35, lean=16, ff=[.32, 0]), note='Quick cuts with the thin blade.'),
        hold('BS_mender_skirler_flock', st, 1.0, .3, .8, dict(st, b=[.3, -1.95], head=-12, lean=-4), 'call', mid=dict(st, b=[.45, -1.45]), note='Opens a cage and flings it up: a flock of Skirlers.'),
        hold('BS_mender_regrow_warden', st, 1.3, .3, .8, dict(st, b=[.62, -.8], cr=.35, lean=26, head=10), 'cast', note='Kneels and pours the sludge: a Warden grows out of it.'),
        strike('BS_mender_sludge_spray', st, .9, .3, .8, dict(st, b=[-.2, -1.5], lean=-4), dict(st, b=[.72, -1.38], lean=14, ff=[.32, 0]), note='The flask swung out: a spray of sludge.'),
        hold('BS_mender_stitch', st, 1.4, .4, .8, dict(st, h=[.18, -1.02], w=95, b=[.06, -1.0], lean=14, head=16), 'cast', mid=dict(st, h=[.24, -1.1], w=60, b=[.06, -1.0], lean=12, head=16), note='Sews at his own side: mends his ward and wounds.')]
    # ---- the Reader: page blade right, the clause open in the left
    st = dict(h=[.3, -1.05], w=-30, b=[.36, -1.4], ff=[.22, 0], fb=[-.26, 0], lean=2, cr=.04)
    out['reader'] = idle_broken_rest('reader', st) + [
        strike('BS_reader_page_cut', st, .5, .2, .6, dict(st, h=[-.1, -1.45], w=-150, lean=-4), dict(st, h=[.62, -1.0], w=30, lean=12, ff=[.32, 0]), note='The page-edged blade.'),
        hold('BS_reader_read_clause', st, .9, .3, .8, dict(st, b=[.46, -1.62], h=[.62, -1.45], w=0, head=-4, lean=6), 'cast', note='Reads from the clause, right palm out: your most used power comes back.'),
        hold('BS_reader_copy_power', st, .9, .3, .8, dict(st, b=[.72, -1.5], h=[.2, -1.2], w=-50, lean=10), 'cast', mid=dict(st, h=[.36, -1.42], w=-60), note='Turns a page to your colour and thrusts the book out.'),
        hold('BS_reader_seal_word', st, 1.2, .3, .9, dict(st, h=[.72, -.98], w=65, lean=16, ff=[.32, 0]), 'cast', note='Points the blade down where you stood: a written ring.'),
        hold('BS_reader_unwrite', st, 1.4, .4, 1.0, dict(st, h=[.5, -.95], w=90, b=[.5, -.95], cr=.28, lean=24), 'hit', mid=dict(st, h=[.2, -1.7], w=-90, b=[.2, -1.7], lean=-6), note='Both hands up, then down: the ink runs off everything round him.')]
    # ---- the Chandler: the wick pole up and forward, a candle in the left hand
    st = dict(h=[.3, -1.12], w=-70, b=[.26, -1.25], ff=[.24, 0], fb=[-.28, 0], lean=4, cr=.05)
    out['chandler'] = idle_broken_rest('chandler', st) + [
        strike('BS_chandler_wick_lash', st, .6, .2, .7, dict(st, h=[-.25, -1.62], w=-170, lean=-8), dict(st, h=[.72, -1.3], w=8, lean=16, ff=[.34, 0]), dict(st, h=[.55, -1.05], w=50, lean=10), note='The lit wick swung like a whip.'),
        hold('BS_chandler_lamps_out', st, 1.4, .3, .8, dict(st, h=[.1, -2.02], w=-90, b=[.22, -1.62], head=-10, lean=-6), 'eclipse_start', note='The pole raised, the candle to her lips: the mains die one by one.'),
        hold('BS_chandler_false_dawn', st, 1.2, .3, .9, dict(st, h=[.72, -.95], w=70, lean=20, ff=[.34, 0]), 'cast', note='The pole tip down where you stood: a ring of white light.'),
        hold('BS_chandler_light_drink', st, 1.4, .4, .8, dict(st, b=[.16, -1.72], head=-16, lean=-6), 'cast', note='Drinks from the candle: her ward mends from the light.'),
        strike('BS_chandler_candle_sweep', st, 1.0, .3, .9, dict(st, h=[-.1, -.95], w=150, cr=.4, lean=16), dict(st, h=[.65, -.82], w=0, cr=.45, lean=22, ff=[.36, 0]), note='She drops low and sweeps the burning pole.')]
    return out

def cassius_extra():
    """Cassius's moves the first set did not cover (archon_cassius.json): the late third cut, a priest's pattern, the
    seal pull, the celestial mantle and the hand of five."""
    clip, KP, f = _clips()
    st = dict(h=[.35, -1.0], w=-20, b=[-.1, -1.15], ff=[.26, 0], fb=[-.3, 0], lean=2, cr=.04)
    return [
        strike('BS_cassius_cut_3', st, .85, .2, .7, dict(st, h=[.05, -1.9], w=-100, b=[.0, -1.6], lean=-8), dict(st, h=[.62, -.95], w=45, b=[.3, -1.0], lean=18, ff=[.4, 0], cr=.12), note='The third cut of the First War chain, late by 0.3 s to catch early dodgers: two hands, high to low.'),
        hold('BS_cassius_priest_pattern', st, .8, .3, .8, dict(st, b=[.48, -1.62], head=-4, lean=4), 'cast', note="A dead or living priest's colour in his left palm, held out (the pattern VFX at LeftHand)."),
        hold('BS_cassius_seal_pull', st, 1.2, 2.5, 1.0, dict(st, b=[-.05, -1.3], lean=-6, cr=.1, ff=[.2, 0], fb=[-.36, 0]), 'pull_start', mid=dict(st, b=[.72, -1.45], lean=10), note='Left hand out to the door light, then a closed fist drawn back: the player is dragged 6 m.'),
        hold('BS_cassius_celestial_mantle', st, 1.5, 2.0, .6, dict(st, h=[.25, -1.65], w=-60, b=[.25, -1.7], head=-16, lean=-8), 'cast', note="Arms open, face up to the moon's seam: the celestial ward."),
        hold('BS_cassius_hand_of_five', st, 1.4, .4, 1.2, dict(st, b=[.55, -.6], h=[.3, -.9], w=60, cr=.48, lean=30, head=12), 'hit', mid=dict(st, b=[.3, -1.8], head=-8), note='Left palm raised, then struck to the floor: five lights rise in a ring (a gap for each dead priest).'),
    ]

# ------------------------------------------------------------------ the hookup rows (data/anim/cast_map.json)
def cast_map_rows():
    rows = {}
    for pid, clips in priest_clips().items():
        names = [c['name'] for c in clips]
        moves = {n[len(f'BS_{pid}_'):]: n for n in names if n not in (f'BS_{pid}_idle', f'BS_{pid}_broken', f'BS_{pid}_rest')}
        rows[f'hunt_{pid}'] = {'set': f'priest_{pid}', 'idle': f'BS_{pid}_idle', 'broken': f'BS_{pid}_broken', 'rest': f'BS_{pid}_rest', 'moves': moves}
    rows['archon_cassius'] = {'set': 'cassius', 'idle': 'BS_cassius_idle', 'broken': 'BS_cassius_broken',
                              'moves': {'first_war_blade': ['BS_cassius_cut_1', 'BS_cassius_cut_2', 'BS_cassius_cut_3'], 'thrust_step': 'BS_cassius_thrust_perilous',
                                        'priest_pattern': 'BS_cassius_priest_pattern', 'seal_pull': 'BS_cassius_seal_pull',
                                        'celestial_mantle': 'BS_cassius_celestial_mantle', 'hand_of_five': 'BS_cassius_hand_of_five'},
                              'gestures': {'kneel': 'BS_cassius_kneel', 'overtime': 'BS_cassius_overtime_raise'},
                              'missing': ['ward_turn (a reposition: idle is fine)']}
    return rows
