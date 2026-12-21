"""Ramiris city works v1 (DRAFT, art thread, 2026-12-04): the visible stages of the gold sink Oriid chose on 12/04 (funding the
city's works toward the 100,000 goal). Data: the quests thread's city_works.json (8 works, one per district spot; archive 2
stages, the rest 3). One piece per work, CW_<id>, about 16 x 16 m, origin at the ground centre, street side +Z.
Child nodes: 'ruined' (stage 0, unfunded, shown at start), 's1' 's2' 's3' (each stage adds to the ones before, so later stages
grow: more lamps, a taller wall), 'scaffold' (shown over the current look while a stage is building, 2-5 dawns).
The game shows: stage 0 -> ruined; stage n -> s1..sn; building -> the same plus scaffold. Lucendra's palette (gen_city PAL),
toon bands, dusk light, no outlines; worn and grim when ruined, plainly better (not shiny) when restored."""
import math, random
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, piece
from level_models2 import WALL, ROOFC, GLASS, FRAME, DOOR, STEP

K = 'city_works'
brick, brickD, brickT = (M(c) for c in WALL['brick']); plas, plasD, plasT = (M(c) for c in WALL['plaster']); slateW, slateWD, _ = (M(c) for c in WALL['slate'])
roofS, roofT = M(ROOFC['slate'][0]), M(ROOFC['tile'][0])
stone, stoneD, stoneL, stoneNew = M('#8e887c'), M('#6e685e'), M('#aaa498'), M('#c4bcaa')
iron, ironD = M('#2e2a30'), M('#1e1c20')
tim, timD, timL, timNew = M('#5e5040'), M('#3e352c'), M('#7a6a54'), M('#a8906a')
mud, mudD, cobble, cobbleD = M('#5a4a3a'), M('#463a2e'), M('#8a8478'), M('#6a6660')
rubbleM, soot = M('#7a7468'), M('#2a2624')
cloth, clothW, clothR, clothB = M('#b0a486'), M('#e0dccc'), M('#8a3a2e'), M('#3a4a5a')
water, waterD = M('#3a5458'), M('#2a3a3c')
flame = M('#ffd27a', emit='#ffb45a')
bellM = M('#8a7a4a')
board = M('#4a3e30')

def rubble(n, x0, z0, spread, seed, m=rubbleM):
    r = random.Random(seed); return [rock(.15 + r.random() * .35, m if k % 3 else stoneD, x0 + r.uniform(-spread, spread), 0, z0 + r.uniform(-spread * .6, spread * .6), seed * 10 + k, .5) for k in range(n)]
def lamp_post(x, z, lit=True, h=3.2):
    return [cyl(.12, .3, iron, x, 0, z, n=6), cyl(.05, h - .3, iron, x, .3, z, n=6), bx(.3, .36, .3, flame if lit else M('#3a3a36'), x, h - .1, z), P(prism(4, .26, 0, .2, rot=math.pi / 4), iron, (x, h + .26, z))]
def scaffold_frame(w, h, d, x=0, z=0, y=0):
    """poles, ledgers, braces and plank decks round a w x d footprint up to h"""
    ps = []; xs = np.linspace(-w / 2, w / 2, max(2, int(w / 2.5) + 1)); zs = (-d / 2, d / 2)
    for px in xs:
        for pz in zs: ps.append(bx(.1, h, .1, timNew, x + px, y, z + pz))
    for ly in np.arange(1.8, h, 1.8):
        for pz in zs: ps += [bx(w, .08, .08, timNew, x, y + ly, z + pz), bx(w, .05, .5, timL, x, y + ly + .04, z + pz + (.3 if pz > 0 else -.3))]
    for k in range(len(xs) - 1):
        ps.append(P(seg((x + xs[k], y + .2, z + d / 2), (x + xs[k + 1], y + min(h, 3.4), z + d / 2), .04), timNew))
    ps += [bx(.8, .5, .5, timNew, x + w / 2 + .6, 0, z + d / 2 + 1), cyl(.2, .5, M('#8a8a86'), x + w / 2 + 1.4, 0, z + d / 2 + 1.2, n=8)]   # a stack of new timber and a lime tub
    return ps
def ground(w=16, d=16, m=cobbleD): return [bx(w, .06, d, m, 0, -.06)]

# ======================= The Lamp Rows (lumen_ring) =======================
@piece('CW_lamps', K, '16 x 10 street', ['ruined', 's1', 's2', 's3', 'scaffold'], 'The Lamp Rows: ruined = posts bent and dark, glass smashed in the gutter; s1 one row lit; s2 the other row and wall brackets; s3 lanterns strung across the lane and the lamplighters\' post.')
def _():
    base = ground(16, 10)
    ruined = [P(seg((x, 0, -3.6), (x + .6 * (k % 2 - .5), 2.6, -3.6 + .4), .05), iron) for k, x in enumerate((-6, -2, 2, 6))] + [bx(.3, .2, .3, M('#3a3a36'), x + .5, 0, -3.1) for x in (-6, 2)] + [P(prism(5, .08, 0, .05), M('#c8d0d4'), (x, .01, -2.6)) for x in (-5.6, -5.2, 1.8, 2.3)] + rubble(5, 0, -2, 6, 7)
    s1 = sum((lamp_post(x, -3.6) for x in (-6, -2, 2, 6)), [])
    s2 = sum((lamp_post(x, 3.6) for x in (-4, 0, 4)), []) + [P(seg((x, 3, -4.6), (x, 3, -4.0), .03), iron) for x in (-7.5, 7.5)] + [bx(.24, .28, .24, flame, x, 2.8, -3.95) for x in (-7.5, 7.5)]
    s3 = [P(seg((x, 3.4, -3.6), (x, 3.4, 3.6), .01), M('#6a5a3a')) for x in (-6, 2)] + [P(ellipsoid(.14, .18, .14, 3, 6), flame, (x, 3.0, z)) for x in (-6, 2) for z in (-1.8, 0, 1.8)] + [
          bx(1.6, 2.2, 1.2, timL, 7, 0, 3.8), P(prism(4, 1.2, 0, .6, rot=math.pi / 4), roofT, (7, 2.2, 3.8)), bx(.08, 2.6, .5, timD, 5.9, 0, 4.2, rz=12), cyl(.15, .3, M('#6a5a3a'), 7.4, 0, 4.6, n=8)]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=[bx(.1, 3.6, .1, timNew, x, 0, z) for x in (-6, 2) for z in (-3.2, -4)] + [bx(.6, .05, 1.0, timL, x, 2.4, -3.6) for x in (-6, 2)] + [bx(.8, .5, .5, timNew, 0, 0, 0), cyl(.2, .4, iron, 1, 0, .3, n=6)])]

# ======================= Wells and Cisterns (veinworks) =======================
@piece('CW_wells', K, '16 x 14 yard', ['ruined', 's1', 's2', 's3', 'scaffold'], 'Wells and Cisterns: ruined = a choked well full of rubble, a split bucket, a dry trough; s1 the well rebuilt with winch and roof; s2 a vaulted cistern house; s3 the fire brigade: pump cart, hose, bucket rack, alarm bell.')
def _():
    base = ground(16, 14)
    ruined = [cyl(1.0, .6, stoneD, -4, 0, 0, n=10), P(prism(10, .8, .8, .02), rubbleM, (-4, .55, 0))] + rubble(6, -4, .5, 1.2, 11) + [bx(2.2, .5, .6, stoneD, -1, 0, 2.2, rz=4), cyl(.2, .3, timD, -2.4, 0, 1.4, n=8, rz=70)]
    s1 = [cyl(1.0, 1.0, stone, -4, 0, 0, n=10), P(prism(10, .8, .8, .02), water, (-4, .85, 0)), bx(.12, 2.6, .12, timD, -5), bx(.12, 2.6, .12, timD, -3), cyl(.12, 2, timL, -5, 2.1, 0, n=8, rz=-90),
          P(extrude([(-1.3, 0), (1.3, 0), (0, .8)], 1.8), roofT, (-4, 2.6, 0)), bx(2.4, .5, .6, stone, -1, 0, 2.2), bx(2.2, .05, .45, water, -1, .45, 2.2)]
    s2 = [bx(6, 2.6, 5, stone, 3.5, 0, -2.5), P(extrude([(-3.2, 0), (3.2, 0), (0, 1.6)], 5.2), slateW, (3.5, 2.6, -2.5)), bx(1.4, 1.8, .1, DOOR, 3.5, 0, .05), bx(1.6, .2, .2, stoneL, 3.5, 1.9, .1), bx(1.2, .6, .05, ironD, 1.2, .2, .05)]
    s3 = [bx(1.6, .5, 3, clothR, 4, .5, 4.5), bx(1.6, .1, 3.2, timD, 4, .3, 4.5)] + [cyl(.4, .1, timD, 4 + s * .85, .4, 4.5 + z, n=10, rz=90) for s in (-1, 1) for z in (-1, 1)] + [cyl(.3, 1.2, M('#8a7a5a'), 4, 1.0, 4.5, n=8, rx=90),
          P(seg((4, .9, 3), (1, .1, 2), .07), M('#3a3226'))] + [bx(2.4, .08, .3, timD, -6, y, 5) for y in (.6, 1.4)] + [cyl(.15, .35, clothR, -7 + .5 * k, .65 + .8 * (k % 2), 5, n=8) for k in range(4)] + [cyl(.05, 3, iron, -6.8, 0, 3, n=6), cyl(.25, .35, bellM, -6.8, 2.6, 3, n=8, r1=.12)]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(6.4, 3.6, 5.4, 3.5, -2.5) + scaffold_frame(2.6, 2.8, 2.2, -4, 0))]

# ======================= The Market Hall (civic_heart, the Council Hall's square) =======================
def stall(x, z, ok=True):
    if not ok: return [bx(.1, 1.1, .1, timD, x - .9, 0, z, rz=14), bx(1.8, .08, .8, timD, x, .7, z, rz=8), bx(1.6, .02, 1.0, cloth, x + .3, .02, z + .6, ry=20)]
    return [bx(1.8, .9, .8, timL, x, 0, z), bx(.08, 1.8, .08, timD, x - .9, 0, z - .4), bx(.08, 1.8, .08, timD, x + .9, 0, z - .4), bx(2.0, .04, 1.1, clothR if int(x) % 2 else clothB, x, 1.8, z, rx=10)]
@piece('CW_market', K, '16 x 14 hall', ['ruined', 's1', 's2', 's3', 'scaffold'], 'The Market Hall: ruined = a muddy lot of broken stalls and torn awnings; s1 stalls under a timber roof on posts; s2 walls on two sides and the weigh-house with its scales sign; s3 a bell cupola, banners from the far roads, a caravan wagon at the door.')
def _():
    base = ground(16, 14, mud)
    ruined = sum((stall(x, z, False) for x, z in ((-4, -2), (0, -2.5), (4, -1.5), (-2, 2))), []) + rubble(4, 2, 2, 3, 21, M('#6a5e4e'))
    s1 = sum((stall(x, z) for x in (-4, 0, 4) for z in (-2.5, 1.5)), []) + [bx(.3, 4.2, .3, timD, x, 0, z) for x in (-6.5, -2.2, 2.2, 6.5) for z in (-5, 4)] + [P(extrude([(-7.6, 0), (7.6, 0), (0, 2.6)], 10.4), roofT, (0, 4.2, -.5)), bx(14, .2, .2, timD, 0, 4.1, -5), bx(14, .2, .2, timD, 0, 4.1, 4)]
    s2 = [bx(14, 4.2, .3, plas, 0, 0, -5.2), bx(.3, 4.2, 9.4, plas, -7, 0, -.5)] + [bx(1.0, 1.4, .05, GLASS, x, 1.8, -5.0) for x in (-4, 0, 4)] + [bx(2.6, 2.8, 2.4, brick, 5.4, 0, 5.5), P(prism(4, 2, 0, 1, rot=math.pi / 4), roofS, (5.4, 2.8, 5.5)), bx(1.4, .8, .06, timL, 5.4, 2.2, 6.75), bx(.9, .04, .02, ironD, 5.4, 2.4, 6.8), bx(.03, .3, .02, ironD, 5.4, 2.25, 6.8)]
    s3 = [bx(2, 2, 2, plas, 0, 6.8), P(prism(4, 1.6, 0, 1.6, rot=math.pi / 4), roofS, (0, 8.8, 0)), cyl(.4, .5, bellM, 0, 7.4, 0, n=8, r1=.2)] + [bx(.8, 2.0, .04, c, x, 2.0, 4.2) for x, c in ((-5, clothR), (-2.5, clothB), (2.5, M('#5a6a3a')), (5, M('#8a7a3a')))] + [
          bx(1.7, .14, 3.6, tim, -4, .9, 7), P(extrude([(math.cos(a) * .9, 1.5 + math.sin(a)) for a in np.linspace(0, math.pi, 9)], 3.2), cloth, (-4, 0, 7))] + [cyl(.6, .1, timD, -4 + s * .95, .62, 7 + z, n=12, rz=90) for s in (-1, 1) for z in (-1.15, 1.15)]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(15, 5.4, 10, 0, -.5))]

# ======================= The Harbour Works (crown_terraces) =======================
def crane(x, z):
    return [bx(2.4, .4, 2.4, stoneD, x, 0, z), bx(1.8, 2.6, 1.8, tim, x, .4, z), P(prism(16, 1.2, 1.2, .3), timD, (x, 1.6, z + 1.0), rx=90), bx(.3, .3, 6, timD, x, 4.4, z + 2.6, rx=-30), bx(.03, 3.2, .03, M('#8a7a5a'), x, 2.6, z + 5.2)]
@piece('CW_harbour', K, '16 x 16 quay', ['ruined', 's1', 's2', 's3', 'scaffold'], 'The Harbour Works (water at +Z): ruined = a silted berth, rotten pier stumps, a half-sunk barge; s1 dredged: a clean quay edge with bollards and deep water; s2 two treadwheel cranes; s3 the sea wall running out with a beacon at its end.')
def _():
    base = [bx(16, 1.2, 7, stone, 0, -1.2, -4.5), bx(16, .1, 9, waterD, 0, -.9, 3.5)]
    ruined = [bx(16, .2, 9, M('#6a604c'), 0, -.85, 3.5)] + [bx(.3, 1.2 - .2 * (k % 3), .3, timD, -6 + 2 * k, -.9, 3 + (k % 2), rz=10 * (k % 3 - 1)) for k in range(7)] + [bx(2.2, .8, 6, tim, 4, -1.1, 4.5, rz=14, rx=-6), bx(16, .3, .8, rubbleM, 0, -.4, -.6, rx=20)]
    s1 = [bx(16, .3, .6, stoneL, 0, -.3, -.9), bx(16, .05, 9, water, 0, -.5, 3.5)] + [cyl(.22, .6, ironD, x, 0, -1.0, n=8, r1=.16) for x in (-6, -2, 2, 6)]
    s2 = crane(-4, -4.5) + crane(4, -4.5)
    s3 = [bx(2.4, 3, 12, stone, 7, -1.6, 7, ry=8), bx(2.6, .5, 12.2, stoneD, 7, 1.4, 7, ry=8), cyl(.8, 2.4, stoneL, 7.8, 1.4, 12.6, n=8), cyl(.6, .8, flame, 7.8, 3.8, 12.6, n=8)]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(14, 3.6, 2, 0, -2) + [bx(3, .4, 1.4, timNew, -2, -.6, 2.5)])]

# ======================= Roads and Wayhouses (lumen_ring) =======================
@piece('CW_roads', K, '16 x 12 road', ['ruined', 's1', 's2', 's3', 'scaffold'], 'Roads and Wayhouses: ruined = a rutted mud road with potholes and a broken milestone; s1 a new rail carriage on the line; s2 the builders\' crews\' yard (timber wagon, tool shed); s3 paved road and a wayhouse with its sign.')
def _():
    base = [bx(16, .06, 12, M('#5e6a3a'), 0, -.06)]
    ruined = [bx(16, .04, 4, mud, 0, 0, 0)] + [P(prism(8, .5 + .2 * (k % 2), .5, .02), waterD, (-6 + 3 * k, .02, (k % 2) - .5)) for k in range(5)] + [bx(.5, .6, .3, stoneD, 7, 0, 2.4, rz=20)]
    s1 = [bx(16, .1, .12, ironD, 0, 0, z) for z in (-4.4, -3.6)] + [bx(16, .06, .3, timD, 0, -.03, -4) for _ in (0,)] + [bx(2.6, 2.2, 1.6, M('#5a3a2a'), -2, .4, -4), P(extrude([(-1.35, 0), (1.35, 0), (0, .5)], 4.2), roofS, (-2, 2.6, -4), ry=90), bx(.6, .7, .05, GLASS, -2.5, 1.4, -3.18), bx(.6, .7, .05, GLASS, -1.5, 1.4, -3.18)] + [cyl(.35, .1, ironD, -2 + s * 1.3, .35, -4 + z, n=10, rz=90) for s in (-1, 1) for z in (-.4, .4)]
    s2 = [bx(3, 2.4, 2.4, timL, 5.5, 0, -4), P(extrude([(-1.7, 0), (1.7, 0), (0, .8)], 2.6), roofT, (5.5, 2.4, -4)), bx(1.7, .14, 3.4, tim, 2, .8, 4.6)] + [cyl(.14, 3.2, timNew, 1.6 + .3 * k, 1.05, 4.6, n=6, rx=90) for k in range(4)] + [bx(.06, 1.2, .5, timD, 7.1, 0, -2.6, rz=10)]
    s3 = [bx(16, .05, 4, cobble, 0, .02, 0)] + [bx(16, .1, .25, cobbleD, 0, .02, z) for z in (-2.1, 2.1)] + [bx(5, 3.4, 3.4, plas, -5, 0, 4), P(extrude([(-2.8, 0), (2.8, 0), (0, 1.6)], 3.6), roofT, (-5, 3.4, 4)), bx(1, 1.9, .06, DOOR, -5, 0, 2.28), bx(.8, .5, .04, timL, -3.6, 2.4, 2.1), P(seg((-3.6, 3.0, 2.3), (-3.6, 2.65, 2.1), .02), iron), bx(.7, .8, .05, GLASS, -6.6, 1.2, 2.28)]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(5.4, 4.2, 3.8, -5, 4) + [bx(4, .5, 1, timNew, 3, 0, 0)])]

# ======================= The House of Mending (parkside) =======================
@piece('CW_mending', K, '16 x 14 house', ['ruined', 's1', 's2', 's3', 'scaffold'], 'The House of Mending: ruined = a boarded-up hall, windows broken, a door nailed shut; s1 a free ward open: the door, the mending banner (white cloth, red stitch), cots under an awning; s2 clean beds in rows, washing lines of white sheets, a herb bed; s3 the second wing and a lantern over the door.')
def _():
    hall = [bx(10, 4, 6, plas, -1, 0, -3.5), P(extrude([(-5.4, 0), (5.4, 0), (0, 2)], 6.4), roofS, (-1, 4, -3.5))]
    ruined = [bx(1.2, .8, .05, board, x, 1.6, -.48, rz=8 * (k % 2 - .5)) for k, x in enumerate((-4.5, -1, 2.5))] + [bx(1.4, 2, .05, board, -1, 0, -.46), bx(1.6, .1, .06, board, -1, 1.2, -.42, rz=20), bx(1.6, .1, .06, board, -1, .8, -.42, rz=-20), P(extrude([(-5.4, 0), (-1, 0), (-3, 1.6)], 6.5), soot, (-1, 4.05, -3.5))] + rubble(4, 3, 1.5, 2, 31)
    s1 = [bx(1.0, .8, .05, GLASS, x, 1.6, -.48) for x in (-4.5, 2.5)] + [bx(1.2, 2, .05, M('#1a1a1e'), -1, 0, -.47), bx(1.4, 1.8, .04, clothW, -3, 2, -.42), bx(.15, 1.0, .05, clothR, -3, 2.4, -.4, rz=30), bx(.15, 1.0, .05, clothR, -3, 2.4, -.39, rz=-30), bx(6, .05, 3, cloth, 1.5, 2.6, 1.3, rx=-8)] + [bx(.12, 2.6, .12, timD, x, 0, 2.8) for x in (-1.4, 4.4)] + [bx(.8, .5, 1.9, clothW, x, 0, 1.3) for x in (0, 1.5, 3)]
    s2 = [bx(.8, .5, 1.9, clothW, x, 0, 4.6) for x in (-5, -3.5, -2)] + [P(seg((4, 1.8, 3.5), (7.5, 1.8, 6.5), .01), M('#8a7a5a'))] + [bx(.9, 1.0, .02, clothW, 4.5 + .9 * k, .85, 3.9 + .8 * k, ry=-40) for k in range(4)] + [bx(3, .25, 1.4, M('#4a3a2a'), 5.5, 0, -1)] + [P(ellipsoid(.25, .2, .25, 3, 6), M('#5a7a4a'), (4.5 + .7 * k, .3, -1)) for k in range(4)]
    s3 = [bx(5, 3.4, 5, plas, 6.4, 0, -4), P(extrude([(-2.8, 0), (2.8, 0), (0, 1.6)], 5.4), roofS, (6.4, 3.4, -4), ry=90), bx(.8, 1, .05, GLASS, 6.4, 1.6, -1.48), P(seg((-1, 2.8, -.45), (-1, 2.8, .1), .03), iron), P(ellipsoid(.18, .24, .18, 3, 6), flame, (-1, 2.55, .15))]
    return hall + ground(16, 14), [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(10.6, 4.8, 6.6, -1, -3.5))]

# ======================= The Walls and Bells (citadel_spine) =======================
@piece('CW_walls', K, '16 x 6 wall', ['ruined', 's1', 's2', 's3', 'scaffold'], 'The Walls and Bells: ruined = a breached stretch, the gap full of rubble; s1 the breach mended in new pale stone; s2 a bell tower rising from the wall; s3 the wall raised a man\'s height with fresh battlements.')
def _():
    base = [bx(5, 8, 3, stone, -5.5, 0, 0), bx(5, 8, 3, stone, 5.5, 0, 0), bx(16.2, .6, 3.4, stoneD, 0, 0, 0)] + [bx(5.02, .08, 3.02, stoneD, x, y, 0) for x in (-5.5, 5.5) for y in (2.5, 5)]
    ruined = [bx(6, 2, 3, stone, 0, 0, 0)] + rubble(12, 0, 2.6, 3, 41) + [P(prism(4, .6, 0, 2, rot=.3), stone, (-2.6, 7.4, 0), rz=-20), P(prism(4, .6, 0, 2, rot=.3), stone, (2.6, 7.4, 0), rz=20)]
    s1 = [bx(6, 8, 3, stoneNew, 0, 0, 0)] + [bx(1, 1, 3, stone if k % 2 == 0 else stoneNew, -7.5 + 1.5 * k, 8, 0) for k in range(11)]
    s2 = [bx(3.4, 6, 3.4, stoneNew, 0, 8, 0), bx(.6, 2, 3.5, stoneNew, -1.4, 14, 0), bx(.6, 2, 3.5, stoneNew, 1.4, 14, 0), P(prism(4, 2.6, 0, 2.2, rot=math.pi / 4), roofS, (0, 16, 0)), cyl(.8, 1.2, bellM, 0, 14.4, 0, n=10, r1=.4)]
    s3 = [bx(16, 1.8, 3, stoneNew, 0, 8, 0)] + [bx(1, 1, 3, stoneNew, -7.5 + 1.5 * k, 9.8, 0) for k in range(11) if abs(-7.5 + 1.5 * k) > 1.8]
    return base, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('s3', parts=s3), Node('scaffold', parts=scaffold_frame(7, 9.6, 4.6, 0, 0))]

# ======================= The Open Archive (inkward) =======================
@piece('CW_archive', K, '16 x 14 front', ['ruined', 's1', 's2', 'scaffold'], 'The Open Archive: ruined = the Scholars\' doors chained shut with a notice nailed over the lock; s1 the doors open, steps swept, a banner of an open book; s2 a copyist\'s platform in the square with a lectern and benches, where the copyists read at noon.')
def _():
    front = [bx(12, 7, 4, slateW, 0, 0, -5), bx(12.4, .6, 4.4, slateWD, 0, 7, -5), P(extrude([(-6.4, 0), (6.4, 0), (0, 2)], 4.4), roofS, (0, 7.6, -5))] + [cyl(.4, 5, stoneL, x, .8, -2.7, n=10) for x in (-4.5, -1.5, 1.5, 4.5)] + [bx(10, .8, 1.4, STEP, 0, 0, -2.4), bx(10, .4, .8, STEP, 0, 0, -1.4), bx(11, .4, 2.4, slateWD, 0, 5.8, -2.6)] + ground(16, 14, cobble)
    ruined = [bx(2.4, 3.2, .1, DOOR, 0, .8, -2.96), P(seg((-1.1, 2, -2.88), (1.1, 1.6, -2.88), .04), iron), P(seg((-1.1, 1.6, -2.88), (1.1, 2.1, -2.88), .04), iron), bx(.3, .3, .1, ironD, 0, 1.8, -2.84), bx(.5, .7, .01, M('#d8ccb0'), .5, 2.4, -2.88)] + rubble(3, 3, 0, 1.5, 51)
    s1 = [bx(2.4, 3.2, .1, M('#0e0e12'), 0, .8, -2.98), bx(.2, 3.2, 1.2, DOOR, -1.3, .8, -2.4, ry=-70), bx(.2, 3.2, 1.2, DOOR, 1.3, .8, -2.4, ry=70), bx(2, 2.6, .04, clothB, 3, 3.2, -2.6), bx(1.0, .6, .02, clothW, 3, 4.2, -2.56), bx(.04, .6, .02, clothB, 3, 4.2, -2.54)]
    s2 = [bx(3, .8, 2, timL, 0, 0, 4), cyl(.1, 1.2, timD, 0, .8, 4, n=6), bx(.7, .05, .5, timD, 0, 2, 4, rx=-20), bx(.6, .04, .4, clothW, 0, 2.03, 4.02, rx=-20)] + [bx(3, .45, .4, timD, x, 0, z) for x in (-3.5, 3.5) for z in (5.5, 6.5)]
    return front, [Node('ruined', parts=ruined), Node('s1', parts=s1), Node('s2', parts=s2), Node('scaffold', parts=scaffold_frame(12.6, 7.6, 1.4, 0, -2.6))]

WORKS = ['lamps', 'wells', 'market', 'harbour', 'roads', 'mending', 'walls', 'archive']
