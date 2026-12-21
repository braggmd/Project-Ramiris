"""Ramiris modular level pieces v2 (DRAFT, art thread): Deep Warren / Draw (DW_*), Sunstone Waste / Dawnlight (DN_*),
the false moon halls (MH_*) and Lucendra district building pieces by material (LU_*). Same conventions as level_models.py:
metres, Y up, origin at the floor centre, moving parts are named child nodes, extras.states lists the states.
Sizes from the kit tables (draw_kit_src.html, dawn_kit_src.html, moon_halls_src.html) and the city palette in gen_city.py.
Importing this module registers the pieces into level_models.PIECES."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, arch, stone_reset, piece

DW = {'earth': '#5e4230', 'earthL': '#7e5e42', 'earthD': '#3e2a1c', 'root': '#4a3424', 'rootL': '#6e5038', 'cairn': '#d8ccb4', 'cairnD': '#a89a80',
      'lamp': '#ffc46b', 'draw': '#6B4FA8', 'drawD': '#2A1A4A', 'drawL': '#b9a2ea', 'white': '#eef0f4', 'whiteS': '#c8ccd8', 'whiteD': '#8a90a0',
      'wood': '#6a4a32', 'woodL': '#8a6a48', 'iron': '#3a3640', 'ironL': '#5a5660', 'paper': '#e8dcc0'}
DN = {'sand': '#e8dcc0', 'sandL': '#f4ecd8', 'sandD': '#c8b490', 'sandS': '#a8946e', 'stone': '#f0ece4', 'stoneS': '#d4ccbc', 'stoneD': '#a89e8a',
      'gold': '#c8a048', 'goldL': '#e8c870', 'bronze': '#b8903a', 'sun': '#FFE296', 'ink': '#3a2a1a', 'wood': '#6a4a32', 'water': '#4a8ac0', 'moon': '#e8d48a', 'glass': '#d8c89a'}
MH = {'blk': '#14141e', 'blk2': '#1c1c2a', 'blk3': '#262636', 'seam': '#eef0ff', 'pale': '#bdb6a6', 'pale2': '#a29a8a', 'pale3': '#7e7768',
      'wht': '#ece8de', 'wht2': '#d8d2c4', 'wht3': '#b8b0a0', 'iron': '#1a1a1e', 'iron2': '#2e2e34', 'rivet': '#5a5a62', 'sludge': '#151a12', 'sludgeL': '#2e3a22', 'hard': '#fff6d8', 'dawn': '#FFE296'}
PW7 = ['#E0442A', '#96C4FF', '#C77DFF', '#245CDC', '#3FE0B0', '#6B4FA8', '#FFE296']

def ring(r, h, t, m, n=12, y=0, seg_=None):
    """a flat ring of n blocks (radius r, wall thickness t)"""
    out = []
    for i in range(n if seg_ is None else seg_):
        a = 2 * math.pi * (i + .5) / n; L = 2 * math.pi * r / n * 1.04
        out.append(P(box(L, h, t), m, (math.sin(a) * r, y + h / 2, math.cos(a) * r), ry=math.degrees(a)))
    return out
def disc(r, h, m, y=0, n=12, **k): return cyl(r, h, m, y=y, n=n, **k)

# ======================= Deep Warren (Draw) =======================
e, eL, eD, rt, rtL, cn, cnD = (M(DW[k]) for k in ('earth', 'earthL', 'earthD', 'root', 'rootL', 'cairn', 'cairnD'))
dlamp = M(DW['lamp'], emit=DW['lamp']); dglow = M(DW['draw'], emit=DW['draw']); dD = M(DW['drawD']); wh, whS, whD = M(DW['white']), M(DW['whiteS']), M(DW['whiteD'])
dwood, dwoodL, diron, dironL = M(DW['wood']), M(DW['woodL']), M(DW['iron']), M(DW['ironL'])

@piece('DW_door_burrow', 'draw', '3.2 round', ['closed', 'open'], 'Round wooden door in an earth face; iron boss carries charge.')
def _():
    face = [bx(1.4, 4.4, 1, eD, -2.3), bx(1.4, 4.4, 1, eD, 2.3), bx(3.2, 1.2, 1, eD, 0, 3.2)]
    leaf = [P(prism(12, 1.6, 1.6, .2), dwood, (0, 1.6, 0), rx=90), P(prism(8, .25, .2, .12), diron, (0, 1.6, .12), rx=90)] + [bx(.08, 2.8, .05, dwoodL, x, .2, .12) for x in (-.8, 0, .8)]
    return face, [Node('leaf', (-1.6, 0, 0), [Part((p.V - [-1.6, 0, 0], p.F), p.mat) for p in leaf])]
@piece('DW_floor_earth', 'draw', '10 x 10', ['dry', 'wet under drips'])
def _(): return [bx(10, .3, 10, e, 0, -.3)] + [rock(.25, eD, x, 0, z, seed=i, sy=.4) for i, (x, z) in enumerate(((-3, 2), (2.5, -3), (4, 3.5), (-4, -4)))], []
@piece('DW_floor_give', 'draw', '8 x 8', ['solid', 'cracking (2 s)', 'gone'], 'Four slabs drop on cracking; the pit below is DW_drop_side.')
def _(): return [], [Node(f'slab_{i}', (x, 0, z), [bx(3.9, .3, 3.9, eL, 0, -.3)] + [bx(.05, .02, 3.6, eD, .6 * (i - 1.5), 0)]) for i, (x, z) in enumerate(((-2, -2), (2, -2), (-2, 2), (2, 2)))]
@piece('DW_seam_draw', 'draw', '0.4 x 2', ['glowing', 'pulled to (Draw)'], 'A violet seam in the east wall of r1; Draw pulls on it.')
def _(): return [bx(3, 4, .6, eD, 0, 0, -.35), bx(.4, 2, .1, dglow, 0, .8, 0), bx(.6, 2.2, .06, dD, 0, .7, -.03)], []
@piece('DW_tunnel_crawl', 'draw', '1.2 x 0.9 section, 4 m segment of 30', ['with hand marks', 'no casting'])
def _(): return [bx(2.2, .3, 4, eD, 0, -.3), bx(.5, .9, 4, e, -.85), bx(.5, .9, 4, e, .85), bx(2.2, .5, 4, eD, 0, .9)] + [bx(.12, .16, .02, cn, -.6 + .3 * i, .45, -1 + i * .7) for i in range(4)], []
@piece('DW_cairn_listener', 'draw', '0.5 to 1.2', ['dark', 'lit (candle)'])
def _(): return [rock(.35 - .07 * i, cn if i % 2 == 0 else cnD, 0, .38 * i, 0, seed=i + 3, sy=.6) for i in range(4)], [Node('candle', (0, 1.25, 0), [cyl(.04, .14, cn, n=6), P(ellipsoid(.03, .06, .03, 3, 5), dlamp, (0, .18, 0))])]
@piece('DW_room_bent', 'draw', '12 cube', ['floor face 1', 'face 2', 'face 3', 'face 4', 'exit closed', 'exit open'], 'Gravity turns: any face can be the floor. Exit hatch in face 3.')
def _():
    s = 12; t = .4; parts = [bx(s, t, s, e, 0, -t), bx(s, t, s, eD, 0, s), bx(t, s, s, eL, -s / 2 - t / 2), bx(t, s, s, eL, s / 2 + t / 2), bx(s, s, t, eD, 0, 0, -s / 2 - t / 2)]
    parts += [bx(1.4, .06, 1.4, cn, x, 0, z) for x, z in ((-4, -4), (4, 4))] + [bx(.06, 1.4, 1.4, cn, -s / 2, 5, -3), bx(1.4, 1.4, .06, cn, 3, 7, -s / 2)]
    return parts, [Node('exit_hatch', (s / 2, 6, 3), [bx(.2, 2, 2, dwood, 0, -1)])]
@piece('DW_stone_lift', 'draw', '1 x 0.6', ['rest', 'lifted', 'placed'])
def _(): return [], [Node('stone', parts=[bx(1, .6, .7, cnD), bx(.3, .3, .02, dglow, 0, .15, .36)])]
@piece('DW_stone_great', 'draw', '4 x 2', ['rest', 'one pulling', 'two pulling', 'up'], 'Needs two Draw pulls (co-op or a companion).')
def _(): return [bx(4.4, .3, 2.4, eD)], [Node('stone', (0, .3, 0), [bx(4, 2, 2, cnD), bx(.4, .4, .02, dglow, -1, 1, 1.01), bx(.4, .4, .02, dglow, 1, 1, 1.01)])]
@piece('DW_drop_side', 'draw', '3 deep', ['spoil heap and ladder'])
def _():
    lad = [bx(.06, 3.4, .06, dwood, x, -3, 1.4) for x in (-.25, .25)] + [bx(.5, .05, .05, dwoodL, 0, -3 + .4 * i, 1.4) for i in range(1, 8)]
    return [bx(8, .3, 8, eD, 0, -3.3), bx(.4, 3, 8, e, -4.2, -3), bx(.4, 3, 8, e, 4.2, -3), bx(8, 3, .4, e, 0, -3, -4.2), bx(8, 3, .4, e, 0, -3, 4.2), rock(1.4, eL, -2, -3, -2, seed=9, sy=.5)] + lad, []
@piece('DW_board_roll', 'draw', '2 x 2.2', ['with grammar page'], 'A wooden roll board in the listening chamber, one page pinned.')
def _(): return [bx(.12, 2.2, .12, dwood, -1), bx(.12, 2.2, .12, dwood, 1), bx(2, 1.4, .06, dwoodL, 0, .6), cyl(.08, 2.1, dwood, -1.05, 2.05, 0, n=6, rz=-90)], [Node('page', (0, 1.3, .05), [bx(.5, .7, .01, M(DW['paper']))])]
@piece('DW_lamp_bracket', 'draw', '1.6', ['lit', 'live (iron carries)'])
def _(): return [bx(.12, 1.6, .06, diron), P(seg((0, 1.5, 0), (0, 1.5, .4), .025, .025, 5), dironL)], [Node('lamp', (0, 1.3, .4), [bx(.18, .22, .18, dlamp), bx(.22, .04, .22, diron, 0, .22)])]
@piece('DW_throne', 'draw', '1.8 x 3.6', ['whole', 'resisting (6 s pull)', 'falling', 'stair'], 'White stone throne at the Throne Well top. Pulled down it becomes the stair.')
def _(): return [bx(2.4, .3, 2.4, whD)], [Node('throne', (0, .3, 0), [bx(1.8, .5, 1.2, wh), bx(1.8, 3.1, .3, whS, 0, 0, -.6), bx(.25, .5, 1.1, whS, -.85, .5), bx(.25, .5, 1.1, whS, .85, .5), P(prism(4, .45, 0, .5, rot=math.pi / 4), wh, (0, 3.1, -.6))])]
@piece('DW_well_shaft', 'draw', '12 across, 60 deep (6 m slice)', ['one cold white space'], 'Stack slices to depth; one cold white space.')
def _(): return ring(6.3, 6, .6, whS, n=16) + [bx(.3, .2, 1.2, wh, math.sin(a) * 5.7, 3, math.cos(a) * 5.7, ry=math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 7)[:-1]], []
@piece('DW_brk_jar', 'draw', '1', ['whole', 'cracked', 'broken'])
def _(): return [cyl(.3, .1, cnD, n=8, r1=.38), cyl(.38, .6, cn, 0, .1, n=8, r1=.22), cyl(.2, .2, cnD, 0, .7, n=8)], []
@piece('DW_brk_roots', 'draw', '2 x 2.4', ['whole', 'cut', 'cleared'])
def _(): return [], [Node(f'root_{i}', parts=[P(seg((x, 2.4, 0), (x * .6 + .3, 0, (i % 2 - .5) * .4), .09, .05, 5), rt if i % 2 else rtL)]) for i, x in enumerate(np.linspace(-.9, .9, 6))]

# ======================= Sunstone Waste (Dawnlight) =======================
sd, sdL, sdD, sdS, ws, wsS, wsD, gd, gdL, bz = (M(DN[k]) for k in ('sand', 'sandL', 'sandD', 'sandS', 'stone', 'stoneS', 'stoneD', 'gold', 'goldL', 'bronze'))
sun = M(DN['sun'], emit=DN['sun']); nwood = M(DN['wood']); nink = M(DN['ink'])

@piece('DN_floor_temple', 'dawn', '16 across, steps down', ['closed', 'open (steps down to the Waste)'])
def _(): return [disc(8, .3, ws, -.3, n=16), disc(7.2, .02, wsS, 0, n=16)], [Node('hatch', parts=[bx(4, .3, 6, wsD, 0, -.3, 0)]), Node('steps', (0, -.3, 0), [bx(4, .3, 1, wsS, 0, -.3 * (i + 1), -2.5 + i) for i in range(6)])]
@piece('DN_sand', 'dawn', '10 x 10', ['day', 'night'])
def _(): return [bx(10, .3, 10, sd, 0, -.3), P(ellipsoid(2.5, .35, 1.6, 3, 8), sdL, (-2, 0, 1.5)), P(ellipsoid(1.8, .25, 1.2, 3, 8), sdD, (3, 0, -3))], []
@piece('DN_block_white', 'dawn', 'modular 2 m', ['whole'])
def _(): return [bx(2, 2, 2, ws), bx(2.02, .08, 2.02, wsS, 0, 1.92)], []
@piece('DN_station_light', 'dawn', '3.4 tall', ['dark', 'lit'], 'Bronze mirror on a white post, six along the sun path; metal carries.')
def _(): return [bx(.9, .3, .9, wsD), cyl(.18, 2.6, ws, 0, .3, n=8, r1=.14)], [Node('mirror', (0, 3.0, 0), [P(prism(10, .4, .4, .06), bz, (0, 0, -.03), rx=90), P(prism(10, .3, .3, .02), M('#e8c060'), (0, 0, .04), rx=90)])]
@piece('DN_door_wait', 'dawn', '3 x 4.4, sand-glass', ['counting', 'reset', 'open'])
def _(): return arch(5, 5.2, 1, ws, 3, 4.4), [Node('leaf', parts=[bx(3, 4.4, .3, wsS)]), Node('sandglass', (0, 5.4, .6), [P(prism(6, .35, .05, .45), M(DN['glass']), (0, 0, 0)), P(prism(6, .05, .35, .45), M(DN['glass']), (0, .45, 0)), bx(.8, .06, .8, bz, 0, -.05), bx(.8, .06, .8, bz, 0, .9)])]
@piece('DN_hand_echo', 'dawn', '2', ['holding the light', 'taken', 'offer up (dark path)'], 'A white stone hand raised from a plinth, palm up.')
def _(): return [bx(.8, 1, .8, wsD), P(seg((0, 1, 0), (0, 1.6, .1), .12, .1, 6), ws)], [Node('palm', (0, 1.6, .1), [bx(.32, .08, .4, ws)] + [P(seg((-.12 + .08 * i, .04, .18), (-.12 + .08 * i, .2, .26), .025, .02, 4), ws) for i in range(4)] + [P(ellipsoid(.12, .12, .12, 3, 6), sun, (0, .25, 0))])]
@piece('DN_pillar', 'dawn', '1 x 6', ['standing', 'fallen', 'rising (Draw)'], 'Pivot at the base edge (+Z) so fallen = rotate 90 about X.')
def _(): return [bx(1.4, .3, 1.4, wsD)], [Node('shaft', (0, .3, .5), [P(prism(8, .5, .45, 5.4), ws, (0, 0, -.5)), bx(1.2, .3, 1.2, wsS, 0, 5.4, -.5)])]
@piece('DN_spring', 'dawn', '3 across', ['dry', 'raised (Aqua)'])
def _(): return ring(1.5, .5, .3, ws, n=12) + [disc(1.4, .1, sdD, 0)], [Node('water', (0, .3, 0), [disc(1.35, .05, M(DN['water']))])]
@piece('DN_socket', 'dawn', '1', ['empty', 'filled with a power'], 'Seven of these at the trial; the filling takes the power colour.')
def _(): return [bx(1, 1, 1, wsS), P(prism(8, .3, .3, .05), gd, (0, 1, 0))], [Node('fill', (0, 1.05, 0), [P(ellipsoid(.22, .22, .22, 4, 8), sun)])]
@piece('DN_light_edge', 'dawn', '10 across', ['waiting', 'door dark', 'door lit'])
def _(): return [bx(10, .4, 3, ws, 0, -.4), bx(10, .06, .3, gd, 0, 0, 1.3)], [Node('door', (0, 0, -1.4), arch(4, 5, .6, wsS, 2.4, 3.8))]
@piece('DN_slot_roof', 'dawn', '2 x 6 slot', ['shaft every 60 s', 'swinging round'])
def _(): return [bx(4, .5, 8, wsS, -3, 5.5), bx(4, .5, 8, wsS, 3, 5.5), bx(2, .5, 1, wsS, 0, 5.5, -3.5), bx(2, .5, 1, wsS, 0, 5.5, 3.5)], [Node('shaft_light', (0, 0, 0), [bx(1.9, .02, 5.8, sun, 0, .01)])]
@piece('DN_seal_floor', 'dawn', '14 across', ['inlaid', 'one line finished at the win'], 'Gold inlay is metal (carries).')
def _(): return [disc(7, .2, ws, -.2, n=16), *ring(6, .02, .15, gd, n=16), *ring(3.5, .02, .12, gd, n=12)] + [bx(.12, .02, 6, gd, 0, 0, 0, ry=a) for a in (0, 60, 120)], [Node('final_line', parts=[bx(.12, .025, 6, gdL, 0, 0, 0, ry=150)])]
@piece('DN_desk_echo', 'dawn', '1.6', ['the First King writing', 'waiting'])
def _(): return [bx(1.6, .8, .8, nwood, 0, 0), bx(1.7, .06, .9, M('#8a6a48'), 0, .8), bx(.4, .02, .3, M(DN['sandL']), .2, .86), cyl(.05, .08, nink, -.4, .86, .1, n=6)], []
@piece('DN_gate_moon', 'dawn', '5 across', ['closed', 'marked', 'open (the false moon)'], 'The mark is a pale gold disc that nothing names.')
def _(): return arch(7, 7, 1.2, wsS, 5, 6), [Node('leaf_left', (-2.5, 0, 0), [bx(2.5, 6, .4, wsD, 1.25)]), Node('leaf_right', (2.5, 0, 0), [bx(2.5, 6, .4, wsD, -1.25)]), Node('mark', (0, 6.4, .62), [P(prism(16, .5, .5, .04), M(DN['moon']), (0, 0, 0), rx=90)])]
@piece('DN_brk_urn', 'dawn', '1', ['whole', 'cracked', 'broken'])
def _(): return [cyl(.22, .1, sdS, n=8, r1=.35), cyl(.35, .55, sdD, 0, .1, n=8, r1=.18), cyl(.14, .25, sdS, 0, .65, n=8, r1=.2)], []
@piece('DN_brk_crust', 'dawn', '2.8', ['whole', 'cracked', 'fallen in'])
def _(): return [], [Node(f'plate_{i}', (x, 0, z), [bx(1.35, .15, 1.35, sdD if i % 2 else sd, 0, -.15)]) for i, (x, z) in enumerate(((-.7, -.7), (.7, -.7), (-.7, .7), (.7, .7)))]

# ======================= False moon halls (MH) =======================
mb, mb2, mb3, seam, mp, mp2, mp3, mw, mw2, mw3, mi, mi2, mr, ms, msL = (M(MH[k]) for k in ('blk', 'blk2', 'blk3', 'seam', 'pale', 'pale2', 'pale3', 'wht', 'wht2', 'wht3', 'iron', 'iron2', 'rivet', 'sludge', 'sludgeL'))
seamG = M(MH['seam'], emit='#9aa0c0'); hard = M(MH['hard'], emit=MH['dawn'])
STONE = {'black': (mb2, mb3, seamG), 'pale': (mp, mp2, mp3), 'white': (mw, mw2, mw3)}

for tone, (a, b_, c) in STONE.items():
    @piece(f'MH_wall_{tone}', 'moon', '4 x 8', ['none (stone)'], f'Nave wall, {tone} stone. Black at the gate, pale where the Cult worked it, white on the ramp.')
    def _(a=a, b_=b_, c=c): return [bx(4, 8, 1, a), bx(4.02, .05, 1.02, c, 0, 2.6), bx(4.02, .05, 1.02, c, 0, 5.3), bx(.05, 8, 1.02, c, 1.2)], []
    @piece(f'MH_floor_{tone}', 'moon', '4 x 4', ['none (stone)'])
    def _(a=a, b_=b_, c=c): return [bx(4, .3, 4, b_, 0, -.3), bx(4, .01, .05, c, 0, 0, 0), bx(.05, .01, 4, c, 0, 0, 0)], []
    @piece(f'MH_arch_{tone}', 'moon', '6 x 9', ['open'])
    def _(a=a, b_=b_, c=c): return arch(6, 9, 1.2, a, 4, 7) + [bx(.3, 9, 1.24, c, -2.15), bx(.3, 9, 1.24, c, 2.15)], []
@piece('MH_ramp_long', 'moon', '6 wide x 8 long, rises 2', ['white stone'], 'The long ramp; stack to length. Brightest stone.')
def _():
    V = np.array([[-3, 0, 4], [3, 0, 4], [3, 2, -4], [-3, 2, -4], [-3, -.3, 4], [3, -.3, 4], [3, -.3, -4], [-3, -.3, -4]], float)
    F = np.array([(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6), (0, 4, 5), (0, 5, 1), (1, 5, 6), (1, 6, 2), (2, 6, 7), (2, 7, 3), (3, 7, 4), (3, 4, 0)])
    return [Part((V, F), mw), bx(.3, .9, 8, mw2, -3.15, 1), bx(.3, .9, 8, mw2, 3.15, 1)], []
@piece('MH_door_cold', 'moon', '4 x 5', ['held 0 s', 'held 1 s', 'held 2 s', 'open'], 'The seam lights one bar per second held, then the halves part.')
def _():
    bars = [Node(f'bar_{i}', (0, 1.2 + i * 1.2, .26), [bx(.06, .9, .02, seamG)]) for i in range(3)]
    return arch(6, 6.4, 1, mb2, 4, 5), [Node('half_left', (-2, 0, 0), [bx(2, 5, .5, mb3, 1)]), Node('half_right', (2, 0, 0), [bx(2, 5, .5, mb3, -1)])] + bars
@piece('MH_catwalk', 'moon', '4 x 1.2', ['whole', 'sludged', 'cut (hangs from the last bolt)'], 'Cult scaffold; iron carries.')
def _(): return [bx(.12, 3, .12, mi2, -1.9, -3, -.5), bx(.12, 3, .12, mi2, -1.9, -3, .5)], [Node('deck', (-1.9, 0, 0), [bx(4, .1, 1.2, mi, 2, -.1)] + [bx(.05, .9, .05, mi2, x + 2, 0, .58) for x in (-1.9, 0, 1.9)] + [bx(4, .05, .05, mi2, 2, .9, .58)] + [bx(.06, .02, .06, mr, 2 + x, 0, z) for x in (-1.8, 1.8) for z in (-.5, .5)]), Node('sludge', (0, 0, 0), [bx(2.2, .04, 1.1, ms, .5, 0)])]
@piece('MH_sludge_pool', 'moon', '3 across', ['slick', 'clearing (Aqua)', 'clean'])
def _(): return [P(prism(12, 1.6, 1.6, .2, sz=.7), mp3, (0, -.2, 0))], [Node('sludge', parts=[P(prism(12, 1.5, 1.5, .03, sz=.65), ms, (0, 0, 0)), P(prism(8, .4, .4, .04, sz=.7), msL, (.5, 0, .2))])]
@piece('MH_hand_marks', 'moon', '7 x 1.6 panel', ['lit per labyrinth finished', 'pale print'], 'One hand per labyrinth in power order: Pyre, Hoarfrost, Volt, Aqua, Thrum, Draw, Dawnlight. Each mark_<n> swaps to its glow material when lit.')
def _(): return [bx(7.6, 1.8, .3, mw2, 0, 0, -.15)], [Node(f'mark_{i}', (-3 + i, .9, .02), [P(ellipsoid(.18, .22, .02, 3, 6), M(PW7[i], emit=PW7[i]))] + [P(seg((-.1 + .065 * j, .15, 0), (-.12 + .08 * j, .38, 0), .03, .025, 4), M(PW7[i], emit=PW7[i])) for j in range(4)]) for i in range(7)]
@piece('MH_light_pillar', 'moon', '1.2 x 4', ['whole', 'dragged (seal pull)', 'spent'], 'Hardened light; the glow child dims when spent.')
def _(): return [bx(1.6, .3, 1.6, mw3)], [Node('pillar', (0, .3, 0), [P(prism(6, .55, .4, 3.6), mw, (0, 0, 0))]), Node('glow', (0, .3, 0), [P(prism(6, .3, .2, 3.2), hard, (0, .2, 0))])]
@piece('MH_kneel_ring', 'moon', '8 across', ['six places', 'taken (per priest)'], 'Six kneel stones round the sealed door landing.')
def _(): return [disc(4, .1, mw2, -.1, n=16)], [Node(f'place_{i}', (math.sin(a) * 3.2, 0, math.cos(a) * 3.2), [bx(.8, .2, .6, mw3)]) for i, a in enumerate(np.linspace(0, 2 * math.pi, 7)[:-1])]
@piece('MH_retry_stone', 'moon', '1 x 1.6', ['one state'], 'Retry stone at core_door.')
def _(): return [bx(1.2, .2, .8, mw3), P(prism(4, .5, .3, 1.4, rot=math.pi / 4, sz=.5), mw2, (0, .2, 0)), bx(.3, .3, .02, hard, 0, 1, .22)], []
@piece('MH_crack_seep', 'moon', '2 x 4', ['seeping'], 'A crack in pale stone with sludge seeping down.')
def _(): return [bx(2, 4, .6, mp, 0, 0, -.3)] + [bx(.06, .5, .04, ms, .2 * math.sin(i), 3.6 - .5 * i, .02, rz=15 * math.sin(i * 1.7)) for i in range(7)], []

# ======================= Lucendra building pieces by material (LU) =======================
WALL = {  # material -> (main, darker, trim) from gen_city.py PAL (wall colours)
    'brick': ('#a8624e', '#8c5646', '#d4c4a8'), 'timber': ('#d4c6a4', '#5a4630', '#4a3a28'), 'plaster': ('#cdbea0', '#b4a68a', '#8a7a62'),
    'sinter': ('#c7b99a', '#beb092', '#e8dcc0'), 'basalt': ('#464856', '#3e404e', '#8a8c9a'), 'slate': ('#626678', '#585c6e', '#9a9eb0'),
    'old': ('#86765c', '#786a54', '#a89878'), 'wood': ('#7a6448', '#6c5840', '#4e3e2c')}
ROOFC = {'slate': ('#4a4e60', '#404454'), 'tile': ('#964640', '#86403a'), 'thatch': ('#967a46', '#846c3e'), 'copper': ('#5f8c80', '#567f76'), 'flat': ('#605c5a', '#6e6a64'), 'brass': ('#96784a', '#7a6240')}
GLASS = M('#ffd27a', emit='#c08a3a'); FRAME = M('#3a2c22'); DOOR = M('#5a3e2a'); STEP = M('#9a9284')
SW, SH, ST = 3.0, 3.5, .4   # one storey module: 3 m wide, 3.5 m tall, 0.4 m wall

def lu_wall(mat, kind):
    a, b_, c = (M(x) for x in WALL[mat]); ps = []
    if kind == 'plain': ps = [bx(SW, SH, ST, a)]
    elif kind == 'window':
        ps = [bx(.9, SH, ST, a, -1.05), bx(.9, SH, ST, a, 1.05), bx(1.2, 1.0, ST, a), bx(1.2, .9, ST, a, 0, 2.6),
              bx(1.0, 1.4, .05, GLASS, 0, 1.15, -.05), bx(1.4, .12, ST + .1, c, 0, .94), bx(1.4, .12, ST + .06, c, 0, 2.54), bx(.06, 1.6, .06, FRAME, 0, 1.0, ST / 2)]
    elif kind == 'door':
        ps = [bx(.85, SH, ST, a, -1.075), bx(.85, SH, ST, a, 1.075), bx(1.3, SH - 2.5, ST, a, 0, 2.5), bx(1.5, .14, ST + .1, c, 0, 2.5), bx(1.6, .18, .5, STEP, 0, 0, .45)]
    elif kind == 'corner':
        ps = [bx(ST, SH, ST, b_), bx(ST + .04, SH, .12, c, 0, 0, ST / 2)] if mat != 'timber' else [bx(.3, SH, .3, b_)]
    if mat == 'timber' and kind != 'corner':  # half-timber frame: posts, rails and a brace on the face
        ps += [bx(.18, SH, .06, b_, x, 0, ST / 2 + .02) for x in (-1.41, 1.41)] + [bx(SW, .18, .06, b_, 0, y, ST / 2 + .02) for y in (0, SH - .18)]
        if kind == 'plain': ps.append(P(box(.14, 3.2, .06), b_, (0, SH / 2, ST / 2 + .02), rz=38))
    if mat == 'brick' and kind == 'plain': ps += [bx(SW, .04, .02, b_, 0, y, ST / 2 + .01) for y in np.arange(.3, SH, .45)]
    if mat in ('basalt', 'old', 'slate') and kind == 'plain': ps += [bx(SW + .02, .1, ST + .04, c, 0, y) for y in (0, SH - .1)]
    if mat == 'wood' and kind == 'plain': ps += [bx(SW, .03, .02, b_, 0, y, ST / 2 + .01) for y in np.arange(.25, SH, .3)]
    kids = [Node('door_leaf', (-.6, 0, 0), [bx(1.2, 2.4, .08, DOOR, .6)])] if kind == 'door' else []
    return ps, kids

for mat in WALL:
    for kind, size in (('plain', '3 x 3.5'), ('window', '3 x 3.5'), ('door', '3 x 3.5'), ('corner', '0.4 x 3.5')):
        if mat == 'timber' and kind == 'corner': size = '0.3 x 3.5'
        piece(f'LU_{mat}_wall_{kind}', f'lucendra_{mat}', size, ['open', 'shut'] if kind == 'door' else ['none'],
              f'One storey of {mat} wall, face +Z, 3 m module. Stack storeys at 3.5 m.')(lambda mat=mat, kind=kind: lu_wall(mat, kind))

def lu_roof(r, kind):
    a, b_ = M(ROOFC[r][0]), M(ROOFC[r][1]); ps = []
    if kind == 'gable':  # 3 m slice of a 6 m deep pitched roof, ridge along X
        for sz in (1, -1): ps.append(P(box(SW + .1, .14, 3.7), a, (0, 1.05, sz * 1.45), rx=sz * 35))
        ps.append(bx(SW + .1, .14, .3, b_, 0, 2.05))
    elif kind == 'end':
        V = np.array([[-.15, 0, -3.1], [-.15, 0, 3.1], [-.15, 2.1, 0], [.15, 0, -3.1], [.15, 0, 3.1], [.15, 2.1, 0]], float)
        ps = [Part((V, np.array([(0, 1, 2), (3, 5, 4), (0, 3, 4), (0, 4, 1), (1, 4, 5), (1, 5, 2), (2, 5, 3), (2, 3, 0)])), b_)]
    elif kind == 'flat': ps = [bx(SW, .2, 6, a), bx(SW, .5, .2, b_, 0, 0, 2.9), bx(SW, .5, .2, b_, 0, 0, -2.9)]
    return ps, []
for r in ROOFC:
    for kind in (('flat',) if r == 'flat' else ('gable', 'end')):
        piece(f'LU_roof_{r}_{kind}', 'lucendra_roof', '3 x 6' if kind != 'end' else '6 gable end', ['none'],
              f'{r.capitalize()} roof, {kind}: sits on a 6 m deep building, ridge along X.')(lambda r=r, kind=kind: lu_roof(r, kind))

@piece('LU_chimney', 'lucendra_trim', '0.8 x 2', ['cold', 'smoking'])
def _(): return [bx(.8, 2, .8, M(WALL['brick'][0])), bx(.95, .15, .95, M(WALL['brick'][1]), 0, 2)], [Node('smoke_socket', (0, 2.2, 0))]
@piece('LU_balcony', 'lucendra_trim', '2 x 1', ['none'])
def _(): return [bx(2, .15, 1, M('#5a4630'), 0, 0, .5)] + [bx(.05, .9, .05, FRAME, x, .15, .97) for x in np.linspace(-.95, .95, 7)] + [bx(2, .06, .08, FRAME, 0, 1.05, .97)], []
@piece('LU_lamp_post', 'lucendra_trim', '0.3 x 3.2', ['dark', 'lit'], 'Street lamp; iron carries.')
def _(): return [cyl(.12, .3, M('#2e2a30'), n=6), cyl(.05, 2.8, M('#2e2a30'), 0, .3, n=6)], [Node('lamp', (0, 3.1, 0), [bx(.28, .34, .28, GLASS), P(prism(4, .24, 0, .18, rot=math.pi / 4), M('#2e2a30'), (0, .17, 0))])]
@piece('LU_stoop_steps', 'lucendra_trim', '1.6 x 1', ['none'])
def _(): return [bx(1.6, .18 * (i + 1), .35, STEP, 0, 0, .35 * (2 - i)) for i in range(3)], []
@piece('LU_market_stall', 'lucendra_market', '3 x 2', ['open', 'shut'], 'Market district: awning colours from the city market palette.')
def _():
    aw = [M(x) for x in ('#b85c46', '#c49646', '#568078', '#964660', '#d2b46e')]
    return [bx(2.8, .9, 1.2, M('#7a6448'), 0, 0, -.2)] + [bx(.08, 2.4, .08, FRAME, x, 0, z) for x in (-1.4, 1.4) for z in (-.8, .8)], [Node('awning', (0, 2.4, 0), [P(box(.6, .06, 2), aw[i], (-1.2 + .6 * i, 0, .1), rx=-12) for i in range(5)])]
@piece('LU_arcade_arch', 'lucendra_trim', '4 x 5', ['none'], 'Lumen Ring arcade bay (sinter stone).')
def _(): return arch(4, 5, .8, M(WALL['sinter'][0]), 3, 4) + [bx(4.1, .25, .9, M(WALL['sinter'][2]), 0, 4.75)], []
