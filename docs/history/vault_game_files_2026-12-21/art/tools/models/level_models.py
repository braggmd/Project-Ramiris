"""Ramiris modular level pieces v1 (DRAFT, art thread): Hoarfrost (HF_*), Stormheart/Volt (VL_*), Azure Shallows (AQ_*), Ironroot/Thrum (TH_*)
and the Citadel castle (CT_*). Metres, Y up, origin at the floor centre of the piece, sizes from the labyrinth kit tables (2 m grid).
Parts that move (door leaves, levers, switch blades, bridge decks) are child nodes named for what they do, pivoted where they turn.
Each piece lists its states in extras.states; the build swaps materials or moves the child nodes for them."""
import math, random
import numpy as np
from glb_kit import *
from ramiris_models import MATS, mat

def M(hexcol, **kw):
    key = 'c' + hexcol.lstrip('#').lower() + ('_glow' if kw.get('emit') else '')
    if key not in MATS: mat(key, hexcol, **kw)
    return key
HF = {"iceL": "#e4f2fc", "iceM": "#a9cfee", "iceD": "#5f8fc0", "snow": "#f2f6fa", "snowS": "#c9d8e6", "stoneL": "#cfcac2", "stoneM": "#a8a39c", "stoneD": "#76726e", "rime": "#EAF4FF", "vein": "#7fd2ff", "water": "#3c6e9a", "lamp": "#ffb45a", "brass": "#b8903a", "pyreL": "#FF7A2E"}
VL = {"grass": "#5a6a4a", "rock": "#6e6a66", "rockD": "#4a4744", "rockL": "#8e8a84", "cu": "#b8703a", "cuL": "#e0a060", "cuD": "#7a4426", "verd": "#5aa08a", "iron": "#4a4c54", "ironL": "#6a6c76", "brass": "#b8903a", "glass": "#cfe4e0", "water": "#2c4a66", "volt": "#C77DFF", "voltL": "#F2E6FF"}
AQ = {"sea": "#2a7a8a", "seaL": "#5ab0b8", "sand": "#d8c8a0", "sandW": "#a89c80", "coral": "#e8d4c0", "coralR": "#d88a7a", "coralD": "#a8786a", "stone": "#8a8a80", "stoneL": "#aaa898", "sludge": "#1a1418", "aquaL": "#6ac0d8", "heal": "#9ae8d8", "gold": "#e8b850"}
TH = {"bark": "#5a5a62", "barkL": "#7a7a84", "barkD": "#3a3a42", "rust": "#8a5a3a", "moss": "#6a8a4a", "mossL": "#8aaa5e", "mossD": "#3e5a32", "bronze": "#b8903a", "bronzeL": "#e0b860", "wood": "#6a4a32", "woodL": "#8a6a48", "thrum": "#3FE0B0", "gold": "#e8b850"}
CT = {"st": "#e2d8c4", "stM": "#c4b8a0", "stD": "#968a74", "stDD": "#6e6454", "roof": "#4e5a6e", "roofD": "#36404e", "glass": "#ffd27a", "hill": "#6a7a4a", "rock": "#8a8070", "gold": "#b8903a", "guard": "#2a4a7a"}

# ---- helpers (y = base height)
def bx(w, h, d, m, x=0, y=0, z=0, **r): return P(box(w, h, d), m, (x, y + h / 2, z), **r)
def cyl(r, h, m, x=0, y=0, z=0, n=8, r1=None, **rr): return P(prism(n, r, r if r1 is None else r1, h), m, (x, y, z), **rr)
def rock(r, m, x=0, y=0, z=0, seed=1, sy=.7):
    V, F = ellipsoid(r, r * sy, r * .9, 4, 7); rnd = random.Random(seed); V = V * np.array([[1 + (rnd.random() - .5) * .3] for _ in V])
    return Part((V, F), m, (x, y + r * sy * .6, z))
def shard(h, r, m, x=0, y=0, z=0, rx=0, rz=0): return P(prism(5, r, 0, h), m, (x, y, z), rx=rx, rz=rz)
def arch(w, h, t, m, ow, oh, x=0, z=0, y=0):
    """a wall with an arched opening ow x oh, built from blocks"""
    pw = (w - ow) / 2; ps = [bx(pw, h, t, m, -w / 2 + pw / 2 + x, y, z), bx(pw, h, t, m, w / 2 - pw / 2 + x, y, z), bx(ow, h - oh, t, m, x, y + oh, z)]
    r = ow / 2; cy = y + oh - r  # round the top of the opening: stepped blocks fill the two upper corners
    for i in range(5):
        xx = (i + .5) / 5 * r; ya = cy + math.sqrt(max(0, r * r - xx * xx)); hh = y + oh - ya
        if hh > .02:
            for sx in (1, -1): ps.append(P(box(r / 5 + .01, hh, t), m, (x + sx * xx, ya + hh / 2, z)))
    return ps
def door_leaf(w, h, t, m, x=0, z=0): return P(box(w, h, t), m, (x, h / 2, z))
def stone_reset(m_st, m_glow):
    return [bx(1.2, 1.5, .4, m_st), P(prism(5, .6, 0, .35), m_st, (0, 1.5, 0), rx=0, rz=0), bx(.5, .5, .02, m_glow, 0, .7, .21)]

PIECES = []
def piece(id, kit, size, states, note=''):
    def deco(fn): PIECES.append(dict(id=id, kit=kit, size=size, states=states, note=note, fn=fn)); return fn
    return deco

# ======================= Pyre (Cinder Warden's labyrinth): basalt, soot, iron grates, ember light =======================
PY = {"bas": "#4a4e63", "basD": "#34364a", "basL": "#62667a", "soot": "#26222a", "flag": "#5a4636", "flagD": "#46362a", "ash": "#8a8078", "iron": "#3a3c46", "ironL": "#5a5c66", "ember": "#ff7a2e", "emberL": "#ffb070"}
pBas, pBasD, pBasL, pSoot, pFlag, pFlagD, pAsh, pIron, pIronL = (M(PY[k]) for k in ('bas', 'basD', 'basL', 'soot', 'flag', 'flagD', 'ash', 'iron', 'ironL'))
pEmber = M(PY['ember'], emit=PY['ember'])
@piece('PY_wall_basalt', 'pyre', '4 x 6', ['none (stone)', 'soot-dark'])
def _(): return [bx(4, 6, .8, pBas)] + [bx(4.05, .14, .85, pBasD, 0, y) for y in (1.2, 2.6, 4.0)] + [bx(4.02, .9, .82, pSoot, 0, 5.1), bx(.06, 1.1, .02, pEmber, -1.1, .3, .41), bx(.05, .7, .02, pEmber, .9, 2.0, .41)], []
@piece('PY_wall_soot', 'pyre', '4 x 6', ['soot-dark'])
def _(): return [bx(4, 6, .8, pBasD), bx(4.02, 2.4, .82, pSoot, 0, 3.6), bx(3.6, .2, .9, pBasL, 0, 0)], []
@piece('PY_floor_flag', 'pyre', '2 x 2', ['dry', 'ash-strewn'])
def _(): return [bx(.96, .2, .96, pFlag if (i + j) % 2 == 0 else pFlagD, -.5 + i, -.2, -.5 + j) for i in range(2) for j in range(2)] + [bx(.7, .03, .4, pAsh, .3, 0, .4)], []
@piece('PY_floor_grate', 'pyre', '2 x 2', ['ember below', 'dark'])
def _(): return [bx(2, .05, 2, pEmber, 0, -.35)] + [bx(.08, .12, 2, pIron, -.9 + i * .3, -.12) for i in range(7)] + [bx(2, .12, .1, pIron, 0, -.12, z) for z in (-.95, .95)], []
@piece('PY_brazier', 'pyre', '1 x 1.2', ['lit', 'cold'])
def _(): return [cyl(.12, 1.0, pIron, n=6), cyl(.5, .3, pIronL, 0, 1.0, n=8, r1=.3), cyl(.38, .12, pEmber, 0, 1.22, n=8)], []
@piece('PY_door_iron', 'pyre', '3 x 4', ['shut', 'open (leaf swings)'])
def _(): return [bx(.5, 4.4, .9, pBasD, -1.75), bx(.5, 4.4, .9, pBasD, 1.75), bx(4, .6, .9, pBasD, 0, 4.0)], [Node('leaf', parts=[bx(3, 4, .15, pIron)] + [bx(3.02, .1, .2, pIronL, 0, y) for y in (.8, 2.0, 3.2)])]

# ======================= Hoarfrost =======================
ice, iceM, iceD, snow, snowS, stL, stM, stD, rime, vein, water, lamp, brass = (M(HF[k]) for k in ('iceL', 'iceM', 'iceD', 'snow', 'snowS', 'stoneL', 'stoneM', 'stoneD', 'rime', 'vein', 'water', 'lamp', 'brass'))
@piece('HF_wall_ice', 'hoarfrost', '4 x 6', ['frozen', 'thinned (Pyre, 2 s gap)'])
def _(): return [bx(4, 6, .8, iceM)] + [shard(.6, .12, ice, -1.5 + i * .75, 6, 0) for i in range(5)], []
@piece('HF_wall_stone', 'hoarfrost', '4 x 6', ['none (stone)'])
def _(): return [bx(4, 6, .8, stM)] + [bx(4.05, .12, .85, stD, 0, y) for y in (1.5, 3, 4.5)], []
@piece('HF_wall_stone_iced', 'hoarfrost', '4 x 6', ['iced', 'rime melted (Pyre)'])
def _(): return [bx(4, 6, .8, stM)], [Node('rime_sheath', parts=[bx(3.8, 5.4, .1, rime, 0, .3, .45)] + [shard(.5, .06, ice, -1.5 + i * .6, .6, .5, rx=180) for i in range(6)])]
@piece('HF_floor_snow', 'hoarfrost', '2 x 2', ['packed', 'footprints'])
def _(): return [bx(2, .2, 2, snow, 0, -.2), bx(1.2, .06, .8, snowS, .2, 0, -.3)], []
@piece('HF_floor_ice', 'hoarfrost', '2 x 2', ['dry', 'dripping (thawing)'])
def _(): return [bx(2, .2, 2, iceM, 0, -.2)], []
@piece('HF_floor_mirror', 'hoarfrost', '2 x 2', ['mirror'], 'Give it a reflective (ScreenSpace/probe) override in the build; the toon proxy is flat.')
def _(): return [bx(2, .2, 2, ice, 0, -.2), bx(1.9, .01, 1.9, M('#f4faff'), 0, 0)], []
@piece('HF_ledge_lip', 'hoarfrost', '4 x 1', ['bare', 'frost marks (bridge holds)'])
def _(): return [bx(4, .6, 1, stM, 0, -.6), bx(4, .1, .3, rime, 0, 0, .35)], []
@piece('HF_pillar_rest', 'hoarfrost', '1.5 top x 8', ['rest stop'])
def _(): return [cyl(1.0, 7.6, stM, n=7, r1=.8), cyl(.85, .4, snow, 0, 7.6, n=7)], []
@piece('HF_vent_warm', 'hoarfrost', '3 x 3', ['steam plume'])
def _(): return [rock(1.6, stD, 0, -.6, 0, 3, .4)] + [bx(.4, .2, .4, M('#ff9a50', emit='#ff7a2e'), 0, .2, 0)], []
@piece('HF_trench_warm', 'hoarfrost', '3 wide x 4', ['glow'])
def _(): return [bx(.6, .6, 4, stD, -1.5, -.6), bx(.6, .6, 4, stD, 1.5, -.6), bx(2.4, .1, 4, M('#ff9a50', emit='#ff7a2e'), 0, -.7)], []
@piece('HF_door_frozen', 'hoarfrost', '3 x 3.6', ['frozen', 'melting (Pyre 4 s)', 'open'])
def _(): return arch(4.2, 4.4, .8, stM, 3, 3.6), [Node('ice_plug', parts=[bx(3, 3.6, .5, iceM)])]
@piece('HF_crack_narrow', 'hoarfrost', '0.7 x 6', ['open'], 'A 0.7 m gap: too narrow for a lantern.')
def _(): return [bx(2, 6, 3, stM, -1.35, 0, 0), bx(2, 6, 3, stM, 1.35, 0, 0), bx(.7, .2, 3, snow, 0, -.2)], []
@piece('HF_road_ice', 'hoarfrost', '4 wide x 4', ['ice road'])
def _(): return [bx(4, .3, 4, iceM, 0, -.3), bx(.3, .5, 4, snowS, -2.1, -.3), bx(.3, .5, 4, snowS, 2.1, -.3)], []
@piece('HF_lantern_hook', 'hoarfrost', '0.4', ['empty', 'lantern hung'])
def _(): return [cyl(.04, 2.4, brass, n=6), P(seg((0, 2.4, 0), (.4, 2.5, 0), .03, .03, 5), brass)], [Node('lantern', (.4, 2.2, 0), [bx(.2, .3, .2, M(HF['lamp'], emit=HF['lamp']))])]
@piece('HF_statue', 'hoarfrost', '1 x 2.4', ['idle', 'moving unseen', 'held 8 s'])
def _(): return [bx(1, .4, 1, stD), cyl(.25, 1.0, stM, 0, .4, n=6, r1=.3), P(ellipsoid(.3, .25, .2, 3, 6), stM, (0, 1.6, 0)), P(ellipsoid(.13, .15, .13, 3, 6), stM, (0, 2.0, 0)), P(seg((.25, 1.6, 0), (.45, 1.0, .2), .07), stM), P(seg((-.25, 1.6, 0), (-.45, 1.0, .2), .07), stM)], []
@piece('HF_vein', 'hoarfrost', '4 x 0.3', ['dormant', 'ledge 10 s', 'fading'])
def _(): return [bx(4, .3, .3, M(HF['vein'], emit='#3a8ab0'))], []
@piece('HF_steps_ice', 'hoarfrost', '1 x 0.4 per step', ['old steps'])
def _(): return [bx(1.2, .4 * (i + 1), 1, iceM, 0, 0, -i * 1.0) for i in range(4)], []
@piece('HF_arch_sealed', 'hoarfrost', '4 x 5', ['sealed', 'open (Hoarfrost)'])
def _(): return arch(5.6, 6, .9, stM, 4, 5), [Node('frost_seal', parts=[bx(4, 5, .2, rime)])]
@piece('HF_retry_stone', 'hoarfrost', '1.2 x 1.8', ['dark', 'glowing'])
def _(): return stone_reset(stM, M('#96C4FF', emit='#96C4FF')), []
@piece('HF_arch_exit', 'hoarfrost', '5 x 7', ['closed', 'open to dawn'])
def _(): return arch(7.4, 8.4, 1, stL, 5, 7), [Node('gate_L', (-2.5, 0, 0), [bx(2.5, 7, .3, iceD, 1.25)]), Node('gate_R', (2.5, 0, 0), [bx(2.5, 7, .3, iceD, -1.25)])]
@piece('HF_meltpool', 'hoarfrost', '4 across (2 to 6)', ['water', 'frozen', 'thawing'])
def _(): return [cyl(2.2, .25, stD, 0, -.3, n=10), cyl(2.0, .02, water, 0, -.08, n=10)], []
@piece('HF_brass_rail', 'hoarfrost', '2 long', ['old brass'])
def _(): return [P(seg((-1, .9, 0), (1, .9, 0), .03, .03, 6), brass), cyl(.035, .9, brass, -1, n=6), cyl(.035, .9, brass, 1, n=6)], []
@piece('HF_brk_icicles', 'hoarfrost', '1.5', ['whole', 'cracked', 'fallen'])
def _(): return [bx(1.5, .15, .4, stM, 0, 2.6)] + [shard(.5 + (i % 3) * .3, .08, ice, -.6 + i * .2, 2.6, 0, rx=180) for i in range(7)], []
@piece('HF_brk_pane', 'hoarfrost', '1.6 x 2.2', ['whole', 'cracked', 'shattered'])
def _(): return [bx(1.6, 2.2, .1, iceM), bx(1.8, .15, .2, stD), bx(1.8, .15, .2, stD, 0, 2.2)], []
@piece('HF_brk_shell', 'hoarfrost', '1.2', ['whole', 'cracked', 'shattered'])
def _(): return [P(ellipsoid(.6, .7, .6, 4, 7), iceM, (0, .65, 0))], []
@piece('HF_brk_jar', 'hoarfrost', '0.6 x 0.9', ['whole', 'cracked', 'broken'])
def _(): return [cyl(.25, .7, stL, n=8, r1=.3), cyl(.18, .2, stL, 0, .7, n=8)], []
@piece('HF_brk_cache', 'hoarfrost', '1 x 0.8', ['whole', 'cracked', 'open'])
def _(): return [bx(1, .6, .7, M('#6a4a32')), bx(1.04, .2, .74, iceM, 0, .6)], []
@piece('HF_fx_bridge', 'hoarfrost', '2 x 6', ['forming', 'held', 'cracking'], 'The Hoarfrost ice bridge a player casts; length scales in the build.')
def _(): return [bx(2, .3, 6, iceM, 0, -.3)] + [shard(.4, .08, ice, (-.8 if i % 2 else .8), -.3, -2.5 + i, rx=180) for i in range(6)], []

# ======================= Stormheart (Volt) =======================
cu, cuL, cuD, verd, iron, ironL, vglass, vwater, vrock, vrockD, grass, vlt = (M(VL[k]) for k in ('cu', 'cuL', 'cuD', 'verd', 'iron', 'ironL', 'glass', 'water', 'rock', 'rockD', 'grass', 'voltL'))
live = M(VL['volt'], emit=VL['volt'])
@piece('VL_pylon_dead', 'volt', '7 base x 20 tall', ['dead', 'charging', 'lit'])
def _():
    ps = []
    for sx, sz in ((1, 1), (-1, 1), (1, -1), (-1, -1)): ps.append(P(seg((sx * 3.3, 0, sz * 3.3), (sx * .6, 19, sz * .6), .18, .12, 5), iron))
    for y, r in ((5, 2.5), (10, 1.7), (15, .95)):
        for a in range(4):
            p0 = np.array([math.cos(a * math.pi / 2 + math.pi / 4), 0, math.sin(a * math.pi / 2 + math.pi / 4)]) * r * 1.41 + [0, y, 0]; p1 = np.array([math.cos((a + 1) * math.pi / 2 + math.pi / 4), 0, math.sin((a + 1) * math.pi / 2 + math.pi / 4)]) * r * 1.41 + [0, y, 0]
            ps.append(P(seg(p0, p1, .1, .1, 4), ironL))
    ps += [P(seg((-3, 17, 0), (3, 17, 0), .15, .15, 4), iron)] + [cyl(.22, .7, vglass, x, 16.3, n=6) for x in (-2.8, 2.8)]
    return ps, [Node('crown', (0, 19, 0), [P(ellipsoid(.9, 1.2, .9, 4, 6), cu)])]
@piece('VL_pylon_small', 'volt', '6 tall', ['dead', 'lit'])
def _(): return [cyl(.25, 6, iron, n=6, r1=.15), bx(1.6, .15, .15, iron, 0, 5.3)] + [cyl(.12, .4, vglass, x, 4.9, n=6) for x in (-.7, .7)], [Node('cap', (0, 6, 0), [P(ellipsoid(.3, .4, .3, 3, 6), cu)])]
@piece('VL_arch_copper', 'volt', '3.4 x 4.6', ['shut (iron bars)', 'open'])
def _(): return arch(4.8, 5.4, .7, vrock, 3.4, 4.6) + [bx(5, .2, .8, cu, 0, 5.4)], [Node('bars', parts=[cyl(.05, 4.6, iron, -1.4 + i * .4, n=5) for i in range(8)])]
@piece('VL_wire_root', 'volt', '4 long, 0.15 thick', ['cold', 'carrying', 'broken'])
def _(): return [P(seg((-2, .08, 0), (0, .12, .3), .075, .075, 5), cuD), P(seg((0, .12, .3), (2, .08, 0), .075, .075, 5), cuD)], []
@piece('VL_wire_break', 'volt', '2 gap', ['open', 'held by a cast'])
def _(): return [P(seg((-2.5, .08, 0), (-1, .1, 0), .075, .075, 5), cuD), P(seg((1, .1, 0), (2.5, .08, 0), .075, .075, 5), cuD), shard(.3, .08, cuL, -1, .1, 0, rz=-90), shard(.3, .08, cuL, 1, .1, 0, rz=90)], []
@piece('VL_switch_stone', 'volt', '1 x 1.2', ['open', 'closed', 'live', 'held by the Linesman'])
def _(): return [bx(1, 1.0, 1, vrock), bx(.6, .08, .3, cu, 0, 1.0)], [Node('blade', (.25, 1.12, 0), [bx(.06, .7, .08, cuL, 0, 0, 0, rz=0)])]
@piece('VL_board_order', 'volt', '15 wide, curved', ['five switches 3 m apart'])
def _():
    ps = []
    for i in range(5):
        a = math.radians(-24 + i * 12); x, z = math.sin(a) * 18, 18 - math.cos(a) * 18
        ps += [bx(1, 1.0, 1, vrock, x, 0, z), bx(.6, .08, .3, cu, x, 1.0, z), bx(.06, .7, .08, cuL, x + .25, 1.12, z)]
    return ps + [bx(15, .1, 2, vrockD, 0, -.1, .8)], []
@piece('VL_plaque_cairn', 'volt', '1.5', ['half-buried'])
def _(): return [rock(.8, vrock, 0, 0, 0, 5), bx(.9, .6, .08, cuD, 0, .5, .5, rx=-15)], []
@piece('VL_bridge_copper', 'volt', '8 long', ['down', 'rising', 'up'])
def _(): return [bx(1, 1, 1, vrock, 0, -1, 0)], [Node('deck', (0, 0, 0), [bx(2.4, .2, 8, cu, 0, -.2, 4), bx(.1, .9, 8, cuD, -1.15, 0, 4), bx(.1, .9, 8, cuD, 1.15, 0, 4)])]
@piece('VL_crevasse_edge', 'volt', '4 wide', ['edge of an 8 m gap'])
def _(): return [bx(4, 3, 3, vrock, 0, -3, -1.5), rock(.7, vrockD, -1.2, 0, -.6, 7), rock(.5, grass, 1, 0, -1.2, 8)], []
@piece('VL_pool', 'volt', '4 across (2 to 6)', ['water', 'shocked', 'frozen 15 s'])
def _(): return [cyl(2.2, .3, vrockD, 0, -.35, n=9), cyl(2.0, .02, vwater, 0, -.1, n=9)], []
@piece('VL_rock_dry', 'volt', '3 (2 to 4)', ['dry stone'])
def _(): return [rock(1.5, vrock, 0, 0, 0, 11, .45), rock(.6, vrockD, 1.2, 0, .6, 12)], []
@piece('VL_strike_spot', 'volt', '2 across', ['idle', 'glow early', 'strike', 'scorched'])
def _(): return [cyl(1.0, .05, M('#3a3640'), n=10), cyl(.6, .06, live, n=10)], []
@piece('VL_reset_stone', 'volt', '1.2 x 1.8', ['dark', 'glowing'])
def _(): return stone_reset(vrock, live), []
@piece('VL_insulator', 'volt', '1.6', ['whole', 'cracked', 'shattered (drops a live wire)'])
def _(): return [cyl(.06, .3, iron, n=6)] + [cyl(.28 - i * .02, .12, vglass, 0, .3 + i * .2, n=8, r1=.18) for i in range(6)] + [cyl(.06, .2, cu, 0, 1.5, n=6)], []
@piece('VL_jar_charge', 'volt', '0.7 x 1.4', ['whole', 'cracked', 'shattered (Volt burst)'])
def _(): return [cyl(.35, 1.1, vglass, n=8), cyl(.37, .1, cu, n=8), cyl(.3, .15, cu, 0, 1.1, n=8), cyl(.04, .3, cu, 0, 1.25, n=5), P(ellipsoid(.15, .3, .15, 3, 6), live, (0, .55, 0))], []
@piece('VL_crate_spool', 'volt', '1 x 1', ['whole', 'broken'])
def _(): return [cyl(.5, .1, M('#6a4a32'), 0, 0, n=10, rx=90), cyl(.3, .8, cu, 0, 0, n=10)], []
@piece('VL_ridge_gate', 'volt', '6 x 5', ['shut', 'open'])
def _(): return [bx(1, 5, 1, vrock, -3.5), bx(1, 5, 1, vrock, 3.5), bx(8, .5, 1, cu, 0, 5)], [Node('gate', (0, 0, 0), [bx(6, 4.6, .2, iron)])]

# ======================= Azure Shallows (Aqua) =======================
sea, seaL, sand, sandW, coral, coralR, coralD, astone, astoneL, sludge, aquaL, heal, agold = (M(AQ[k]) for k in ('sea', 'seaL', 'sand', 'sandW', 'coral', 'coralR', 'coralD', 'stone', 'stoneL', 'sludge', 'aquaL', 'heal', 'gold'))
@piece('AQ_flat', 'aqua', '10 x 10 tile', ['low tide (ankle)', 'high tide (knee)'], 'The water surface is a child node; raise it 0.4 m for high tide.')
def _(): return [bx(10, .3, 10, sand, 0, -.3), rock(.4, sandW, 2, 0, -3, 2)], [Node('water', (0, .1, 0), [bx(10, .02, 10, M(AQ['seaL']))])]
@piece('AQ_rib_coral', 'aqua', '10 tall (8 to 14)', ['static'])
def _():
    pts = [(0, 0, 0), (.6, 3, 0), (1.6, 6, 0), (3.2, 8.5, 0), (5, 10, 0)]
    return [P(seg(pts[i], pts[i + 1], .7 - i * .12, .6 - i * .12, 7), coral) for i in range(4)] + [rock(.8, coralD, 0, 0, 0, 3)], []
@piece('AQ_wall_reef', 'aqua', '6 x 6 (any x 6)', ['static'])
def _(): return [bx(6, 5, 1.6, coralD)] + [rock(.9, coral if i % 2 else coralR, -2.4 + i * 1.2, 4.6, (i % 2) * .4 - .2, 20 + i) for i in range(5)], []
@piece('AQ_pool_tide', 'aqua', '8 across, 3 deep', ['wounded crab-thing', 'healed'])
def _(): return [cyl(4.4, 3, astone, 0, -3, n=12), cyl(4.0, .02, sea, 0, -.3, n=12)], []
@piece('AQ_pool_warm', 'aqua', '4 (2 to 6)', ['steam'])
def _(): return [cyl(2.2, .3, astone, 0, -.35, n=9), cyl(2.0, .02, heal, 0, -.1, n=9)], []
@piece('AQ_hall_coral', 'aqua', '20 x 30', ['flooded', 'drained'], 'Shell of a hall: two rib walls, a coral roof spine and a floor. Water is a child node.')
def _():
    ps = [bx(20, .4, 30, sand, 0, -.4)]
    for i in range(6):
        z = -12.5 + i * 5
        for sx in (1, -1): ps += [P(seg((sx * 10, 0, z), (sx * 8, 7, z), .7, .5, 6), coral), P(seg((sx * 8, 7, z), (0, 11, z), .5, .35, 6), coral)]
    return ps + [P(seg((0, 11, -15), (0, 11, 15), .4, .4, 6), coralD)], [Node('water', (0, 2, 0), [bx(19.6, .02, 29.6, sea)])]
@piece('AQ_sluice', 'aqua', '3 x 3.6', ['shut', 'open'])
def _(): return arch(4.4, 4.4, .9, astone, 3, 3.6), [Node('gate', (0, 0, 0), [bx(3, 3.6, .2, M('#5a5e68'))])]
@piece('AQ_lever', 'aqua', '1', ['up', 'down'])
def _(): return [bx(.6, .5, .4, astone)], [Node('handle', (0, .5, 0), [P(seg((0, 0, 0), (0, .8, .3), .04, .03, 5), M('#5a5e68')), P(ellipsoid(.08, .08, .08, 3, 6), agold, (0, .8, .3))])]
@piece('AQ_door_wounded', 'aqua', '3 x 4', ['cracked and weeping light', 'healing', 'open'])
def _(): return arch(4.4, 5, .9, coralD, 3, 4), [Node('leaf', (0, 0, 0), [bx(3, 4, .3, coral), bx(.12, 3, .32, M(AQ['heal'], emit=AQ['heal']), .2, .5, 0, rz=12)])]
@piece('AQ_channel_sludge', 'aqua', '10 long segment (6 make 60 m)', ['sludge', 'cleansing', 'current'])
def _(): return [bx(.8, 1.2, 10, astone, -2.4, -1), bx(.8, 1.2, 10, astone, 2.4, -1), bx(4, .2, 10, astone, 0, -1.2)], [Node('surface', (0, -.3, 0), [bx(4, .02, 10, sludge)])]
@piece('AQ_door_count', 'aqua', '3.4 x 4.6', ['count 5..1 (rose lamps)', '0 (opens)'])
def _(): return arch(4.8, 5.6, .9, astone, 3.4, 4.6) + [P(ellipsoid(.14, .14, .08, 3, 6), M('#d88a7a', emit='#d88a7a'), (-1.2 + i * .6, 5.1, .48)) for i in range(5)], [Node('leaf', (0, 0, 0), [bx(3.4, 4.6, .3, coralD)])]
@piece('AQ_gate_tide', 'aqua', '25 across', ['pouring', 'held back', 'frozen wall', 'frozen arch'])
def _(): return [bx(3, 10, 4, astone, -14), bx(3, 10, 4, astone, 14), bx(31, 2, 4, astone, 0, 10)], [Node('water_sheet', (0, 0, 0), [bx(25, 10, .4, M(AQ['seaL']))])]
@piece('AQ_basin', 'aqua', '3 across', ['poisoned', 'clean'], 'Drowned Mercy cleanse: five of these on the keeper rim.')
def _(): return [cyl(1.5, .6, astoneL, n=10, r1=1.6), cyl(1.3, .02, M(AQ['sludge']), 0, .55, n=10)], []
@piece('AQ_reset_stone', 'aqua', '1.2 x 1.8', ['dark', 'glowing'])
def _(): return stone_reset(astone, M(AQ['aquaL'], emit=AQ['aquaL'])), []
@piece('AQ_brk_blister', 'aqua', '1.4', ['whole', 'cracked', 'burst (slows)'])
def _(): return [P(ellipsoid(.7, .45, .7, 4, 8), M('#4a3a5a'), (0, .3, 0))], []
@piece('AQ_brk_coral', 'aqua', '1.2', ['whole', 'cracked', 'broken'])
def _(): return [P(seg((0, 0, 0), (.2, .7, 0), .15, .1, 5), coralR), P(seg((.1, .4, 0), (-.35, 1.0, .1), .1, .07, 5), coralR), P(seg((.15, .5, 0), (.5, 1.1, -.1), .1, .07, 5), coralR)], []
@piece('AQ_brk_clam', 'aqua', '1.4', ['shut', 'ajar', 'open (pearl)'])
def _(): return [P(ellipsoid(.7, .2, .55, 3, 8), coral, (0, .2, 0))], [Node('lid', (0, .3, -.5), [P(ellipsoid(.7, .2, .55, 3, 8), coralD, (0, 0, .5))])]

# ======================= Ironroot (Thrum) =======================
bark, barkL, barkD, rust, moss, mossL, mossD, tbronze, tbronzeL, twood, twoodL = (M(TH[k]) for k in ('bark', 'barkL', 'barkD', 'rust', 'moss', 'mossL', 'mossD', 'bronze', 'bronzeL', 'wood', 'woodL'))
tglow = M(TH['thrum'], emit=TH['thrum'])
def iron_tree(h, r, seed=1):
    rnd = random.Random(seed); ps = [cyl(r, h, bark, n=7, r1=r * .35), cyl(r * 1.5, .8, barkD, n=7, r1=r)]
    for i in range(5):
        y = h * (.45 + i * .1); a = rnd.random() * 6.28; l = h * (.25 - i * .03)
        ps.append(P(seg((0, y, 0), (math.cos(a) * l, y + l * .5, math.sin(a) * l), r * .3, r * .1, 5), barkL))
    ps.append(P(ellipsoid(h * .25, h * .1, h * .25, 3, 7), mossD, (0, h * .92, 0)))
    for i in range(4): ps.append(bx(r * .5, .6, .05, rust, math.cos(i) * r * .9, 2 + i * 3, math.sin(i) * r * .9))
    return ps
@piece('TH_tree_iron', 'thrum', '2 wide x 24 tall (1.5-3 x 20-30)', ['still', 'ringing (green rings)'])
def _(): return iron_tree(24, 1.0, 3), []
@piece('TH_tree_split', 'thrum', '3 wide x 18 tall', ['closed', 'rings when touched', 'answered (opens)'])
def _(): return [], [Node('half_L', (-.4, 0, 0), [cyl(.9, 18, bark, -.6, n=6, r1=.3)]), Node('half_R', (.4, 0, 0), [cyl(.9, 18, barkL, .6, n=6, r1=.3)])]
@piece('TH_tree_moving', 'thrum', '2 wide x 22 tall', ['shifts every 20 s', 'leans apart'], 'Pivot at the root so the build can lean it.')
def _(): return iron_tree(22, .9, 7), []
@piece('TH_floor_moss', 'thrum', '10 x 10 tile', ['dry', 'wet if soaked'])
def _(): return [bx(10, .3, 10, moss, 0, -.3), rock(.6, mossL, 2, 0, 3, 5, .4), rock(.5, mossD, -3, 0, -2, 6, .4)], []
@piece('TH_fx_path', 'thrum', '6 m of rings', ['shown 6 s', 'fading'])
def _(): return [P(prism(12, .6, .6, .03), tglow, (0, .02, -2.5 + i * 1.25)) for i in range(5)], []
@piece('TH_door_living', 'thrum', '3 x 4.4', ['asks', 'given', 'open'])
def _(): return [cyl(.9, 6, bark, -2.2, n=6, r1=.6), cyl(.9, 6, bark, 2.2, n=6, r1=.6), P(seg((-2.2, 5, 0), (2.2, 5, 0), .5, .5, 6), barkL)], [Node('roots', (0, 0, 0), [P(seg((-1.5 + i * .5, 4.4, 0), (-1.2 + i * .45, 0, .2), .14, .1, 5), barkD) for i in range(7)])]
@piece('TH_wall_root', 'thrum', '6 x 5', ['solid', 'humming', 'burning', 'blasted', 'open'])
def _(): return [P(seg((-3 + i * .55, 0, (i % 3) * .25), (-2.6 + i * .5, 5, (i % 2) * .3), .32, .22, 5), barkD if i % 2 else bark) for i in range(11)], []
@piece('TH_bell_hung', 'thrum', '0.9 (0.6 to 1.2)', ['still', 'swinging', 'ringing'], 'Pivot at the hanging point (the node bell is at the top).')
def _(): return [], [Node('bell', (0, 2.5, 0), [cyl(.03, .4, twood, 0, -.4, n=5), cyl(.45, .7, tbronze, 0, -1.1, n=10, r1=.2), cyl(.48, .08, tbronzeL, 0, -1.1, n=10)])]
@piece('TH_canopy_climb', 'thrum', 'branches 1 m apart', ['climbable'])
def _(): return [cyl(.4, 8, bark, n=6, r1=.3)] + [P(seg((0, 1.5 + i, 0), (math.cos(i * 2.1) * 2.2, 1.7 + i, math.sin(i * 2.1) * 2.2), .14, .08, 5), barkL) for i in range(6)], []
@piece('TH_loop_marker', 'thrum', '1', ['moss stone with a chime'])
def _(): return [rock(.55, mossD, 0, 0, 0, 9, .9), cyl(.02, .3, twood, 0, 1.0, n=4), cyl(.06, .2, tbronze, 0, .8, n=6)], []
@piece('TH_door_keeper', 'thrum', '4 x 6', ['closed', 'returning gifts'])
def _(): return arch(6, 7.2, 1.2, barkD, 4, 6) + [P(prism(12, .5, .5, .1), tbronze, (0, 6.6, .6), rx=90)], [Node('leaf_L', (-2, 0, 0), [bx(2, 6, .3, bark, 1)]), Node('leaf_R', (2, 0, 0), [bx(2, 6, .3, bark, -1)])]
@piece('TH_reset_stone', 'thrum', '1.2 x 1.8', ['dark', 'glowing'])
def _(): return stone_reset(mossD, tglow), []
@piece('TH_brk_fungus', 'thrum', '1.4', ['whole', 'cracked', 'burst (spore glow)'])
def _(): return [cyl(.15, .5, M('#d8ccb4'), n=6), P(ellipsoid(.7, .25, .7, 3, 8), M('#a88a6a'), (0, .55, 0))], []
@piece('TH_brk_log', 'thrum', '2.6', ['whole', 'cracked', 'broken'])
def _(): return [P(seg((-1.3, .35, 0), (1.3, .35, 0), .35, .32, 7), twood), cyl(.33, .02, twoodL, 1.31, .35, n=7, rz=-90)], []

# ======================= The Citadel (castle on the west hill) =======================
st, stMm, stDd, stDDd, roof, roofD, cglass, cgold, hill = (M(CT[k]) for k in ('st', 'stM', 'stD', 'stDD', 'roof', 'roofD', 'glass', 'gold', 'hill'))
cglow = M(CT['glass'], emit='#ffb45a')
def crenels(w, y, d, x=0, z=0, m=None):
    n = int(w / 1.2); return [bx(.7, .8, d, m or st, x - w / 2 + .6 + i * w / n, y, z) for i in range(n)]
@piece('CT_wall_curtain', 'citadel', '12 long x 12 high x 3 thick', ['whole'])
def _(): return [bx(12, 12, 3, st), bx(12.2, .6, 3.2, stDd, 0, 0)] + crenels(12, 12, .8, 0, 1.1) + crenels(12, 12, .8, 0, -1.1), []
@piece('CT_tower_round', 'citadel', '8 across x 26 to roof tip', ['whole'])
def _(): return [cyl(4, 20, st, n=12), cyl(4.3, .8, stDd, 0, 0, n=12), cyl(4.4, 1, stMm, 0, 19, n=12), cyl(4.2, 7, roof, 0, 20, n=12, r1=0)] + [bx(.6, 1.6, .2, cglow, math.sin(a) * 4.02, 14, math.cos(a) * 4.02, ry=math.degrees(a)) for a in (0, 2.1, 4.2)], []
@piece('CT_tower_square', 'citadel', '7 x 7 x 24', ['whole'])
def _(): return [bx(7, 18, 7, st), bx(7.6, 1, 7.6, stMm, 0, 18), P(prism(4, 5.3, 0, 6, rot=math.pi / 4), roof, (0, 19, 0))] + [bx(.7, 1.8, .2, cglow, x, 12, 3.52) for x in (-1.5, 1.5)], []
@piece('CT_gatehouse', 'citadel', '14 wide x 16 high', ['shut', 'open'])
def _(): return arch(14, 16, 6, st, 5, 8) + [cyl(3, 18, st, -7, n=10), cyl(3, 18, st, 7, n=10), cyl(3.2, 5, roof, -7, 18, n=10, r1=0), cyl(3.2, 5, roof, 7, 18, n=10, r1=0)] + crenels(8, 16, .8, 0, 2.6), [Node('portcullis', (0, 0, 2.8), [cyl(.12, 8, M('#3a3640'), -2 + i * .5, n=4) for i in range(9)])]
@piece('CT_hall_great', 'citadel', '30 x 16, 20 to ridge', ['library and event halls'])
def _():
    ps = [bx(30, 13, 16, st), bx(30.4, 1, 16.4, stDd)]
    V = np.array([[-15.5, 0, -8.6], [15.5, 0, -8.6], [15.5, 0, 8.6], [-15.5, 0, 8.6], [-15.5, 7, 0], [15.5, 7, 0]], float)
    F = np.array([[0, 1, 5], [0, 5, 4], [3, 4, 5], [3, 5, 2], [0, 4, 3], [1, 2, 5], [0, 3, 2], [0, 2, 1]])
    ps.append(Part((V, F), roof, (0, 13, 0)))
    for i in range(6): ps += [bx(1.6, 6, .2, cglow, -12.5 + i * 5, 4, 8.02), bx(1.6, 6, .2, cglow, -12.5 + i * 5, 4, -8.02), bx(.8, 13, 1.2, stMm, -10 + i * 5 - 2.5 + 2.5, 0, 8.4) if i < 5 else bx(.1, .1, .1, st)]
    return ps, []
@piece('CT_stair_flight', 'citadel', '10 wide, 12 steps, 4.2 rise', ['whole'], 'Five flights with landings make the stair from the city to the gate.')
def _(): return [bx(10, .35 * (i + 1), .6, stMm, 0, 0, -i * .6) for i in range(12)] + [bx(.8, 1.1 + .35 * 12, 7.2, stDd, x, 0, -3.3) for x in (-5.4, 5.4)], []
@piece('CT_landing', 'citadel', '10 x 6', ['whole'])
def _(): return [bx(10, .4, 6, stMm, 0, -.4), bx(.8, 1.1, 6, stDd, -5.4, 0), bx(.8, 1.1, 6, stDd, 5.4, 0)], []
@piece('CT_unbuilt_footing', 'citadel', '12 x 12', ['never built'], 'The front half was never built: footings, stub walls and a few raised columns, used as the forecourt.')
def _(): return [bx(12, .6, 1.2, stDd, 0, 0, -5.4), bx(1.2, .6, 12, stDd, -5.4), bx(4, 2.4, 1.2, stD, -3.5, 0, -5.4), bx(1.2, 1.4, 4, stD, -5.4, 0, 2)] + [cyl(.6, h, stMm, x, .6, z, n=8) for x, z, h in ((2, 2, 6), (5, 2, 3.5), (2, -2, 1.2))], []
@piece('CT_hill_terrace', 'citadel', '40 x 40 x 10', ['whole'])
def _(): return [P(prism(9, 26, 20, 10), hill, (0, -10, 0)), P(prism(9, 20.5, 20.5, .6), stDd, (0, -.6, 0))], []

def build_pieces():
    out = []
    for p in PIECES:
        parts, kids = p['fn']()
        root = Node(p['id'], parts=parts, children=kids, extras={'kit': p['kit'], 'size_m': p['size'], 'states': p['states']})
        out.append(dict(id=p['id'], kit=p['kit'], size=p['size'], states=p['states'], note=p['note'], root=root))
    return out

CITADEL_LAYOUT = [  # (piece, x, y, z, yaw deg) on the hill top, gate facing +Z (toward the city, east in the world)
 ('CT_hill_terrace', 0, 0, 0, 0), ('CT_hall_great', 0, 0, -8, 0), ('CT_tower_round', -18, 0, -16, 0), ('CT_tower_round', 18, 0, -16, 0), ('CT_tower_square', -18, 0, 2, 0), ('CT_tower_square', 18, 0, 2, 0),
 ('CT_wall_curtain', -18, 0, -7, 90), ('CT_wall_curtain', 18, 0, -7, 90), ('CT_wall_curtain', -8, 0, -18, 0), ('CT_wall_curtain', 8, 0, -18, 0), ('CT_gatehouse', 0, 0, 4, 0),
 ('CT_unbuilt_footing', -8, 0, 14, 0), ('CT_unbuilt_footing', 8, 0, 14, 0), ('CT_stair_flight', 0, -4.2, 26, 0), ('CT_landing', 0, -4.6, 29.4, 0)]

def _rot_node(n, R):
    n.t = R @ n.t
    for p in n.parts:
        p.V = p.V @ R.T
        if p.I is not None: p.I = p.I @ R.T
    for c in n.children: _rot_node(c, R)
def build_citadel():
    """the whole castle from CITADEL_LAYOUT, one child node per placed piece (rotation baked into the vertices)"""
    byid = {p['id']: p for p in PIECES}; kids = []
    for i, (pid, x, y, z, yaw) in enumerate(CITADEL_LAYOUT):
        parts, ch = byid[pid]['fn'](); n = Node(f'{pid}_{i:02d}', (0, 0, 0), parts, ch)
        if yaw: _rot_node(n, rotm(0, yaw, 0))
        n.t = n.t + np.array([x, y, z], float); kids.append(n)
    return Node('CT_citadel_assembled', children=kids, extras={'kit': 'citadel', 'layout': 'CITADEL_LAYOUT in level_models.py', 'note': 'gate faces +Z, toward the city'})
