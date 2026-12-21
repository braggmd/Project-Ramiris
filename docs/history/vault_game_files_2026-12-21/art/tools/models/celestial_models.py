"""Ramiris Celestial final fight v1 (DRAFT, art thread, 2026-12-04): the three tiers' places, from
Claude/story/Final_boss_Celestial_v1_OPTION.md, Level_design_moon_prison_v1_OPTION.md, art/Final_boss_Celestial_art_v1_OPTION.md
and art/Moon_prison_concept_v2_OPTION.md (look already set there; nothing here defines the Celestial's body, which stays the puppet).
Tier 1, the window room in the false moon (CE_ room pieces): black stone ribs, the window onto the dead planet, the stair of seven
under the white column and the light membrane, the iron ring, the seal stone, the tether line up the glass.
Tier 2, the stopped sky: perches (a stopped flock, a cloud), held bolt / wave / flame, the seven sin motes in their virtue power's
colour, the sky tear and the rolled horizon. Stopped things are grey-blue, low saturation (only the two fighters keep colour).
Tier 3, the crater on the Endless Reach: fused glass and ash, frozen grass rim, the cracked Reach watchtower, a frozen rider and soldiers.
Grim, toon bands, dusk light. Same conventions as level_models (metres, Y up, origin at the floor centre)."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, piece, _rot_node, PIECES

black, blackL = M('#1a181e'), M('#2c2a32')
moonS, moonSD = M('#cdbd8e'), M('#b4a478')          # the false moon's stone: smaller, slightly yellow-gold (Oriid 12/03)
glass = M('#3a3448')
white = M('#f4f0e6', emit='#e8e0c8')
memb = M('#fff4d8', emit='#ffe6a8')
violet = M('#3a1a5a', emit='#4a2070')
violetD = M('#24142e')
sludgeP, sludgeL = M('#1c1420'), M('#2e2234')
haven, havenL = M('#4a7a4a'), M('#6a9a5a')
lampG = M('#ffd27a', emit='#ffb45a')
iron, ironL = M('#3a3c44'), M('#5a5c66')
held, heldD, heldL = M('#8e9aac'), M('#66728a'), M('#c4ccd8')   # the stopped world: grey-blue
glassF, ash, ashD = M('#3a3640'), M('#5a5450'), M('#45403c')
grassF = M('#7a8a8e')                                            # frozen grass, drained
stoneR, stoneRD = M('#7a746a'), M('#5a554e')
# the seven sins and their virtue power's colour (PolarityVisuals primaries; combat's CelestialSins.Seven)
SINS = {'swallow': ('gluttony', '#E0442A'), 'lure': ('desire', '#EAF4FF'), 'lull': ('sloth', '#C77DFF'), 'mirror': ('envy', '#245CDC'),
        'gather': ('greed', '#3FE0B0'), 'fold': ('pride', '#6B4FA8'), 'sweep': ('wrath', '#FFE296')}

# ======================= tier 1: the window room =======================
K = 'celestial_room'
@piece('CE_rib', K, '24 tall dome rib, 2 thick', ['still'], 'One black stone rib of the dome: rises from the floor and curves in over the room.')
def _():
    parts = []
    for i in range(10):
        a0 = i / 10 * math.pi / 2; x = 12 - 12 * math.cos(a0); y = 22 * math.sin(a0)
        parts.append(bx(1.6, 2.6, 1.6, black if i % 2 else blackL, x, y, 0, rz=math.degrees(a0)))
    return [bx(2.4, .6, 2.4, blackL)] + parts, []

@piece('CE_window_bay', K, '12 wide x 24 tall bay', ['still'], 'A bay of the great window: stone mullions, a sill, and dark glass (the planet view sits behind it).')
def _(): return [bx(12, 1.2, 1.6, blackL, 0, 0), bx(12, .2, 1.8, moonSD, 0, 1.2)] + [bx(.6, 24, .8, black, x, 1.2) for x in (-5.7, 0, 5.7)] + [bx(12, .5, .8, black, 0, y) for y in (9, 17, 24.6)] + [bx(11, 23, .05, glass, 0, 1.2, -.2)], []

@piece('CE_planet_view', K, '60 across backdrop', ['still'], 'The view through the window: the dead planet in black-violet sludge, one green haven ringed by the grey edge-storm with the Ring\'s lamps as gold specks, and the real moon at the edge.')
def _():
    disc = [P(prism(32, 30, 30, .2), sludgeP, (0, 30, 0), rx=90)] + [P(prism(10, r, r, .25), sludgeL, (x, 30 + y, .05), rx=90) for x, y, r in ((-12, 8, 6), (9, -10, 8), (14, 12, 4), (-6, -16, 5), (-18, -4, 3))]
    disc += [bx(14, .15, .3, M('#3a3040'), x, 30 + y, .1, rz=a) for x, y, a in ((-4, 2, 20), (6, 6, -35), (-10, -8, 60))]
    hv = [P(prism(16, 3.4, 3.4, .3), M('#8a8a8e'), (5, 33, .15), rx=90), P(prism(16, 2.8, 2.8, .35), haven, (5, 33, .2), rx=90), P(prism(8, .8, .8, .4), M('#3a6a9a'), (4.2, 33.4, .25), rx=90), P(prism(5, .5, .2, .45), M('#e8eef2'), (6, 34, .3), rx=90)]
    hv += [P(prism(4, .12, .12, .5), lampG, (5 + math.cos(a) * 2, 33 + math.sin(a) * 2, .35), rx=90) for a in np.linspace(0, 6.28, 12)[:-1]]
    return disc + hv + [P(prism(16, 4, 4, .2), M('#d8d4c8'), (28, 52, -2), rx=90)], []

@piece('CE_stair_step', K, '8 x 0.6 x 3 step, socket at the front', ['dark', 'lit (socket)'], 'One step of the stair of seven: worn moon stone with a round socket that lights when the act is done.')
def _(): return [bx(8, .6, 3, moonSD), bx(7.6, .05, 2.8, moonS, 0, .6), P(prism(12, .45, .45, .12), black, (0, .6, 1.1))], [Node('glow', parts=[P(prism(12, .38, .38, .14), white, (0, .6, 1.1))])]

@piece('CE_membrane', K, '8 across round membrane', ['sealed', 'open (parted)'], 'The round membrane of light at the top of the stair, under the white column: the Celestial hangs behind it, half seen.')
def _(): return [P(prism(32, 4.4, 4.4, .6), moonSD, (0, 4.6, 0), rx=90), P(prism(32, 4.2, 4.2, .62), black, (0, 4.6, 0), rx=90)], [Node('membrane', parts=[P(prism(32, 4.1, 4.1, .1), memb, (0, 4.6, 0), rx=90)]), Node('open', parts=[P(prism(32, 4.1, 3.6, .1), memb, (0, 4.6, .1), rx=90)])]

@piece('CE_light_column', K, '3 across, 40 tall', ['still'], 'The white column of light that falls on the top of the stair.')
def _(): return [cyl(1.5, 40, white, n=16)], []

@piece('CE_iron_ring', K, '6 across ring with seven token slots', ['empty', 'set (glow)'], 'The iron ring in the west of the room: seven slots for one group\'s tokens.')
def _(): return [P(prism(24, 3, 3, .2), iron), P(prism(24, 2.4, 2.4, .22), black)] + [bx(.4, .3, .4, ironL, math.cos(a) * 2.7, .2, math.sin(a) * 2.7) for a in np.linspace(0, 6.28, 8)[:-1]], [Node('glow', parts=[P(prism(6, .15, .15, .1), lampG, (math.cos(a) * 2.7, .5, math.sin(a) * 2.7)) for a in np.linspace(0, 6.28, 8)[:-1]])]

@piece('CE_seal_stone', K, '3 x 2.4 x 2 stone by the glass', ['quiet', 'held (glow)'], 'The seal stone: a waist-high block of moon stone worn into two hand prints.')
def _(): return [rock(1.4, moonSD, 0, 0, 0, 7, .8), bx(2.2, 1.1, 1.4, moonS)] + [bx(.35, .04, .5, black, x, 1.1, 0) for x in (-.4, .4)], [Node('glow', parts=[bx(.3, .05, .45, white, x, 1.11, 0) for x in (-.4, .4)])]

@piece('CE_tether_anchor', K, 'anchor + 30 m lamp line up the glass', ['lit', 'dim (districts going out)'], 'The tether line: an iron anchor on the floor and a line of lamps running up the window glass.')
def _(): return [bx(1.4, 1, 1.4, iron), cyl(.3, .6, ironL, 0, 1)], [Node('line', parts=[bx(.08, 30, .08, M('#2a2a2e'), 0, 1.5, -.6)] + [P(prism(6, .18, .18, .3), lampG, (0, 3 + 2.2 * i, -.6)) for i in range(13)]), Node('dim', parts=[P(prism(6, .19, .19, .31), M('#4a4438'), (0, 3 + 2.2 * i, -.6)) for i in range(13)])]

@piece('CE_hardened_light_pillar', K, '1 across, 1.4 tall', ['still'], 'A low pillar of hardened light on Cassius\'s door landing (story hand-off).')
def _(): return [cyl(.5, 1.4, memb, n=6), cyl(.6, .2, moonSD, n=6)], []

# ======================= tier 2: the stopped sky =======================
K = 'celestial_sky'
@piece('CE_perch_birds', K, '6 across stopped flock', ['held'], 'A perch: a flock of birds stopped mid-wingbeat, packed close enough to stand on. Grey-blue, like everything outside time.')
def _():
    parts = []
    for k in range(46):
        a = k * 2.399; r = 2.8 * math.sqrt(k / 46); x, z, y = math.cos(a) * r, math.sin(a) * r, -.25 + .25 * math.sin(k)
        c = held if k % 3 else heldD
        parts += [P(ellipsoid(.16, .1, .3, 3, 6), c, (x, y, z), ry=math.degrees(a)), bx(.9, .03, .22, heldL if k % 2 else held, x, y + .05, z, ry=math.degrees(a) + 90, rz=12 * math.sin(k * 1.7))]
    return [bx(5, .05, 5, heldD, 0, -.35)] + parts, []

@piece('CE_perch_cloud', K, '7 across stopped cloud', ['held'], 'A perch: a cloud stopped hard enough to stand on, flat-topped, grey-blue.')
def _(): return [P(ellipsoid(r, r * .45, r * .9, 4, 9), heldL if i % 2 else held, (x, -r * .3, z)) for i, (x, z, r) in enumerate(((0, 0, 2.6), (1.8, .8, 1.8), (-1.9, .5, 1.9), (.4, -1.8, 1.7), (-.8, 1.9, 1.5)))] + [bx(4.4, .06, 4.4, heldL, 0, .18)], []

@piece('CE_held_bolt', K, '1 x 10 x 1 frozen bolt', ['held', 'thrown (spent)'], 'A lightning bolt held in the air: a pale zigzag, faintly lit from inside. Thrown into the Celestial it lands as Volt at full strength.')
def _():
    pts = [(0, 10), (.6, 8.4), (-.3, 6.8), (.7, 5), (-.4, 3.2), (.3, 1.4), (0, 0)]
    seg = [bx(.18, math.hypot(x1 - x0, y1 - y0), .18, M('#dcd8ec', emit='#9a90c8'), (x0 + x1) / 2, (y0 + y1) / 2 - math.hypot(x1 - x0, y1 - y0) / 2, 0, rz=-math.degrees(math.atan2(x1 - x0, y1 - y0))) for (x0, y0), (x1, y1) in zip(pts, pts[1:])]
    return [], [Node('held', parts=seg + [bx(.08, 1.6, .08, heldL, .9, 7, 0, rz=40), bx(.08, 1.2, .08, heldL, -.6, 4, 0, rz=-35)])]

@piece('CE_held_wave', K, '6 x 4 standing wave', ['held', 'thrown (spent)'], 'A wave stopped mid-curl, spray hanging off its lip. Thrown, it lands as Aqua.')
def _(): return [], [Node('held', parts=[bx(6, 1.6 + 2.2 * math.sin(i / 7 * math.pi * .9), .6, M('#6a7a96'), 0, 0, -1.6 + i * .5, rx=-8 * i) for i in range(7)] + [P(ellipsoid(.12, .12, .12, 2, 5), heldL, (-2.5 + .5 * k, 3.6 + .3 * math.sin(k), 1.6)) for k in range(11)])]

@piece('CE_held_flame', K, '1.6 x 3 stopped flame', ['held', 'thrown (spent)'], 'A flame stopped in the air, its tongues still. Drained grey-blue with an ember core. Thrown, it lands as Pyre.')
def _(): return [], [Node('held', parts=[P(prism(6, .7, 0, 2.6), M('#9aa0aa'), (0, 0, 0)), P(prism(6, .4, 0, 1.6), M('#b8a49a'), (.3, .6, .1), rz=-10), P(prism(6, .3, 0, 1.4), M('#b8a49a'), (-.3, .4, -.1), rz=12), P(ellipsoid(.25, .3, .25, 3, 6), M('#d08a5a', emit='#a0502a'), (0, .5, 0))])]

@piece('CE_held_rain', K, '6 x 6 x 8 hanging rain', ['held'], 'Rain stopped where it fell: hanging streaks. Scatter round the sky arena as set dressing.')
def _(): return [bx(.03, .4, .03, heldL, ((k * 1.618) % 1 - .5) * 6, (k * 0.37 % 1) * 8, ((k * 2.414) % 1 - .5) * 6) for k in range(120)], []

def sin_mote(sid):
    sin, col = SINS[sid]; c = M(col, emit=col); cD = M(col)
    crown = {'swallow': [P(prism(10, .5, .5, .06), cD, (0, .35, 0), rx=90)] + [shard(.25, .05, c, math.cos(a) * .5, .35 + math.sin(a) * .5, 0, rz=math.degrees(-a) + 90) for a in np.linspace(0, 6.28, 9)[:-1]],
             'lure': [bx(.04, .7, .04, cD, 0, .7), P(prism(8, .18, .18, .04), cD, (.18, .7, 0), rx=90)],
             'lull': [P(ellipsoid(.5, .08, .2, 3, 7), cD, (0, .35, .32))],
             'mirror': [P(prism(16, .5, .5, .03), M('#c8ccd8'), (0, .35, -.2), rx=90), P(prism(16, .45, .45, .035), cD, (0, .35, -.21), rx=90)],
             'gather': [shard(.45, .06, cD, math.cos(a) * .3, .55, math.sin(a) * .3, rx=math.degrees(math.sin(a)) * .5, rz=-math.degrees(math.cos(a)) * .5) for a in np.linspace(0, 6.28, 6)[:-1]],
             'fold': [bx(.9, .04, .5, cD, 0, .35, 0, rz=35), bx(.9, .04, .5, cD, 0, .35, 0, rz=-35)],
             'sweep': [bx(1.1, .03, .12, cD, 0, .35, 0, rz=20), shard(.3, .06, c, .55, .55, 0, rz=-70)]}[sid]
    return [P(ellipsoid(.35, .35, .35, 4, 8), c, (0, .35, 0)), P(ellipsoid(.2, .2, .2, 3, 6), M('#140c18'), (0, .35, .22))] + crown, [Node('cancel', parts=[P(prism(16, .7, .7, .02), M('#f4f0e6', emit='#f4f0e6'), (0, .35, 0), rx=90)])]

for _sid, (_sin, _col) in SINS.items():
    piece(f'CE_sin_mote_{_sid}', K, '0.7 orb + crown', ['circling', 'cancel (its virtue\'s power)'], f'The {_sin} mote ({_sid}): an orb in its virtue power\'s colour with a dark pupil and a crown that reads at a glance. Cancelled by that power.')(lambda s=_sid: sin_mote(s))

@piece('CE_sky_tear', K, '30 x 16 tear in the sky', ['open'], 'The torn sky: a jagged white tear ringed in violet with flaps of sky hanging off it. Stays torn over the Endless Reach after the fight.')
def _():
    edge = [(-15, 0), (-9, 3), (-5, -1), (0, 5), (4, 1), (9, 4), (15, 0), (9, -3), (4, -6), (-1, -2), (-6, -7), (-10, -3)]
    parts = [P(ellipsoid(13, 4.6, .1, 3, 12), white, (0, 8, 0))]
    for (x0, y0), (x1, y1) in zip(edge, edge[1:] + edge[:1]):
        L = math.hypot(x1 - x0, y1 - y0); parts.append(bx(L + .4, .8, .2, violet, (x0 + x1) / 2, 8 + (y0 + y1) / 2 - .4, .05, rz=math.degrees(math.atan2(y1 - y0, x1 - x0))))
    parts += [bx(2.2, 3.4, .1, M('#7a8aa4'), x, 8 + y - 3.4, .2, rz=r) for x, y, r in ((-8, -3, 8), (2, -4, -12), (7, -2, 15), (-3, -2, -5))]
    return parts, []

@piece('CE_rolled_horizon', K, '40 x 6 strip peeled up', ['rolled'], 'The rolled horizon: a strip of stopped sky peeled up like paper, white showing beneath it.')
def _(): return [bx(40, 6, .1, white, 0, 0, 0)] + [bx(40, 1.2, .2, M('#7a8aa4') if i % 2 else M('#8e9cb4'), 0, 6 + .8 * i, -.6 * i * i * .25, rx=-22 * i) for i in range(6)], []

# ======================= tier 3: the crater on the Endless Reach =======================
K = 'celestial_crater'
@piece('CE_crater_floor', K, '8 x 8 tile', ['still'], 'The crater bowl: fused glass plates and ash, with faint violet cracks (the glow at the bottom). Nothing here burns.')
def _(): return [bx(8, .2, 8, ash, 0, -.2)] + [bx(1.2 + (k % 3) * .5, .06, 1 + (k % 2) * .6, glassF, ((k * 1.37) % 1 - .5) * 7, 0, ((k * 2.11) % 1 - .5) * 7, ry=k * 37) for k in range(14)] + [bx(3 + (k % 2), .02, .08, M('#4a2a6a', emit='#3a1a5a'), ((k * 1.9) % 1 - .5) * 6, .01, ((k * 0.7) % 1 - .5) * 6, ry=k * 53) for k in range(5)] + [rock(.3, ashD, ((k * 3.1) % 1 - .5) * 7, 0, ((k * 1.3) % 1 - .5) * 7, 40 + k) for k in range(5)], []

@piece('CE_crater_rim', K, '8 long rim', ['still'], 'The crater rim: a lip of broken earth and frozen, drained grass standing stiff.')
def _(): return [bx(8, 1.4, 3, M('#4a4640'), 0, 0, 0, rx=-12), bx(8, .2, 2, grassF, 0, 1.4, -.8)] + [bx(.04, .5, .04, grassF, ((k * 1.618) % 1 - .5) * 7.6, 1.5, -1.6 + (k * .37 % 1) * 1.6, rx=10 * math.sin(k)) for k in range(50)], []

@piece('CE_reach_watchtower', K, '3 x 9 stone tower', ['cracked', 'broken (fell)'], 'The Reach watchtower, cracked top to bottom with its crown knocked askew. Thrum brings it down (tower_fell).')
def _():
    tower = [bx(3, 7.4, 3, stoneR), bx(3.4, .4, 3.4, stoneRD, 0, 7.4)] + [bx(.12, 7.6, .2, black, .2 + .15 * math.sin(i), i * .8, 1.52, rz=8 * math.sin(i * 2)) for i in range(1)] + [bx(.15, .9, .2, black, .3 * math.sin(i * 1.3), i * .85, 1.52, rz=20 * math.sin(i * 1.9)) for i in range(9)]
    crown = [bx(3.4, 1.4, 3.4, stoneRD, .5, 7.9, .2, rz=-12, rx=5)] + [bx(.5, .7, .5, stoneR, .5 + x, 9.2, .2 + z, rz=-12) for x in (-1.3, 1.3) for z in (-1.3, 1.3)]
    return [], [Node('tower', parts=tower + crown), Node('broken', parts=[bx(3, 2.5, 3, stoneR), rock(1.1, stoneRD, 2.4, 0, .6, 11), rock(.9, stoneR, -1.6, 0, 2.2, 12), bx(3, 1, 6, stoneRD, 1, 0, 4.5, rx=4)])]

@piece('CE_frozen_rider', K, '1 x 2.6 x 2.4', ['held'], 'A rider stopped mid-gallop, horse and man grey-blue. Cover in the crater (combat\'s FrozenRider).')
def _(): return [P(ellipsoid(.45, .5, 1.1, 4, 8), held, (0, 1.4, 0)), P(ellipsoid(.22, .25, .5, 3, 6), held, (0, 1.95, 1.2), rx=-40)] + [bx(.15, 1.1, .15, heldD, x, 0, z, rx=r) for x, z, r in ((-.25, .7, 25), (.25, .4, -10), (-.25, -.7, -25), (.25, -.5, 15))] + [bx(.4, .8, .3, heldL, 0, 1.8, -.1), P(ellipsoid(.13, .15, .13, 3, 6), heldL, (0, 2.75, -.05)), bx(.06, .06, 1.6, heldD, .3, 2.1, .4, rx=-15)], []

@piece('CE_frozen_soldier', K, '0.6 x 1.8', ['held'], 'A soldier stopped mid-stride with a raised shield. Grey-blue cover.')
def _(): return [bx(.15, .85, .15, heldD, x, 0, z, rx=r) for x, z, r in ((-.12, .1, 20), (.12, -.1, -15))] + [bx(.45, .7, .26, held, 0, .85), P(ellipsoid(.12, .14, .12, 3, 6), heldL, (0, 1.68, 0)), bx(.7, .9, .08, heldD, .1, .8, .3)], []

# ======================= assembled =======================
ARENAS = {
    'CE_window_room': [('CE_planet_view', 0, 112, 180)] + [('CE_window_bay', x, 100, 180) for x in range(-54, 55, 12)]
        + [('CE_rib', x, z, 90 if x < 0 else -90) for x, z in ((-60, 30), (60, 30), (-60, 70), (60, 70))]
        + [('CE_stair_step', 0, 50 + 3 * i, 0) for i in range(7)] + [('CE_membrane', 0, 72, 0), ('CE_light_column', 0, 72, 0)]
        + [('CE_iron_ring', -30, 12, 0), ('AR_cas_seam', -40, 50, 90), ('CE_seal_stone', 60, 85, 0), ('CE_tether_anchor', 34, 98, 0)]
        + [('CE_hardened_light_pillar', x, -2, 0) for x in (-3, 0, 3)],
    'CE_sky_arena': [('CE_sky_tear', 0, 60, 180), ('CE_rolled_horizon', 0, -60, 0), ('CE_rolled_horizon', 60, 0, -90)] + [('CE_held_rain', x, z, 0) for x, z in ((-24, 10), (20, -18), (26, 22), (-18, -26))],
    'CE_crater_arena': [('CE_crater_floor', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('CE_crater_rim', 20 * math.sin(a), 20 * math.cos(a), math.degrees(a) + 180) for a in np.linspace(0, 2 * math.pi, 17)[:-1]]
        + [('CE_frozen_soldier', x, z, y) for x, z, y in ((-4, 8, 160), (6, 9, 200), (9, -3, 250), (-8, -2, 100), (-2, -12, 20))] + [('CE_sky_tear', 0, 80, 180)],
}
# heights for the sky pieces in an assembled arena (the rest sit on the floor)
LIFT = {'CE_sky_tear': 18, 'CE_rolled_horizon': -4, 'CE_held_rain': 4, 'CE_planet_view': -8}

def build_arena(name):
    lib = {p['id']: p for p in PIECES}; kids = []
    for i, (pid, x, z, yaw) in enumerate(ARENAS[name]):
        parts, sub = lib[pid]['fn'](); n = Node(f'{pid}_{i:02d}', (0, 0, 0), parts, sub)
        if yaw: _rot_node(n, rotm(0, yaw, 0))
        n.t = n.t + np.array([x, LIFT.get(pid, 0), z], float); kids.append(n)
    return Node(name, children=kids, extras={'kit': 'celestial', 'layout': 'ARENAS in celestial_models.py'})
