"""Ramiris modular level pieces v3 (DRAFT, art thread, 2026-12-04): the Pyre labyrinth interiors, the Lamp Cellars, room by
room from Claude/story/Level_design_Pyre_Lamp_Cellars_v1_OPTION.md ("For the art thread"). v1 had only six Pyre pieces.
Low brick vaults with lamp shelves and hanging dry roots, the brass-banded sealed store as the one rich object, a round
furnace hall ringed with iron braziers, and ember orange as the only warm light.
Same conventions as level_models.py: metres, Y up, origin at the floor centre, moving or changing parts are named child
nodes (seal_a, flame, leaf, rubble...), extras.states lists the states the build drives. Importing registers the pieces."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, arch, stone_reset, piece, PY

brick, brickD, brickL = M('#6a4a3e'), M('#4e362e'), M('#86604e')
mortar = M('#3a2e2a')
pBas, pBasD, pSoot, pFlag, pFlagD, pAsh, pIron, pIronL = (M(PY[k]) for k in ('bas', 'basD', 'soot', 'flag', 'flagD', 'ash', 'iron', 'ironL'))
ember, emberL = M(PY['ember'], emit=PY['ember']), M(PY['emberL'], emit=PY['ember'])
root_, rootD, rootDry = M('#5a4430'), M('#3e2e20'), M('#8a7458')
brass, brassD = M('#b8903a'), M('#7a5a24')
oil = M('#1c1814')
wax_grey = M('#8a8a86')
wood, woodD = M('#6a4a32'), M('#4a3424')
cold = M('#3a3634')
K = 'pyre'

smokeC = M('#6a6664')
def flame(x=0, y=0, z=0, s=1.0):
    return Node('flame', (x, y, z), [P(prism(6, .09 * s, 0, .32 * s), ember), P(prism(6, .05 * s, 0, .22 * s), emberL, (0, .02, 0))])
def smoke(x=0, y=0, z=0, s=1.0):
    """the doused state: a wet, smoking wick (hidden unless doused)"""
    return Node('smoke', (x, y, z), [P(ellipsoid(.08 * s * (1 + k * .4), .06 * s, .08 * s * (1 + k * .4), 3, 6), smokeC, (.03 * k * s, (.08 + .14 * k) * s, 0)) for k in range(3)])

# ---- shell: vaults, walls, floors, stairs
@piece('PY_vault_brick', K, '4 x 4.5 (one bay, tile along Z)', ['dark', 'lamp-lit (ember)'], 'Low brick barrel vault bay with a lamp shelf on each side and dry roots hanging from the crown.')
def _():
    ps = [bx(.6, 2.6, 4, brick, -2.2), bx(.6, 2.6, 4, brick, 2.2)]
    for i in range(9):   # the barrel: 9 staves round the arc
        a0 = math.pi * i / 9; a1 = math.pi * (i + 1) / 9; am = (a0 + a1) / 2; r = 2.2
        ps.append(P(box(.5, 2 * r * math.sin((a1 - a0) / 2) + .02, 4), brick if i % 2 else brickD, (math.cos(am) * r, 2.6 + math.sin(am) * r * .75, 0), rz=math.degrees(am) - 90))
    for sx in (-1, 1):
        ps += [bx(.5, .08, 3.6, wood, sx * 1.75, 1.6), bx(.5, .04, 3.6, woodD, sx * 1.75, 1.68)]   # lamp shelves
        ps += [bx(.04, .9, .04, mortar, sx * 1.92, .7, z) for z in (-1.9, 0, 1.9)]
    for k, (x, z, L) in enumerate(((-.6, -1.2, 1.1), (.3, -.4, .7), (.8, .9, 1.3), (-.2, 1.5, .9), (0, -1.8, .6))):   # hanging dry roots
        ps.append(P(seg((x, 4.25, z), (x + .1 * (k % 2), 4.25 - L, z + .05), .05, .01, 5), rootDry))
    return ps, []

@piece('PY_wall_brick', K, '4 x 4.5', ['dark', 'lamp-lit'], 'Straight brick wall with a lamp shelf, for the square rooms.')
def _(): return [bx(4, 4.5, .6, brick)] + [bx(4.02, .06, .62, mortar, 0, y) for y in (.9, 1.8, 2.7, 3.6)] + [bx(1.4, .08, .4, wood, -.8, 1.6, .45)], []

@piece('PY_floor_brick', K, '2 x 2', ['dry', 'oil-slick', 'burning (oil)'], 'Herringbone brick floor tile.')
def _(): return [bx(.48, .12, .23, brick if (i + j) % 2 else brickD, -.75 + i * .5, -.12, -.88 + j * .25) for i in range(4) for j in range(8)], []

@piece('PY_stair_unlit', K, '4 wide x 5 long, 10 steps (0.25 up, 0.5 deep)', ['outside light', 'dark'], 'One flight of the Unlit Stair (r1): four of these drop 10 m. Origin at the top step; it goes down along +Z.')
def _(): return [bx(4, .5, .5, pBasD if i % 2 else pBas, 0, -.25 * i - .5, .25 + .5 * i) for i in range(10)] + [rock(.5, pBasD, -2.3, -2.6, 2.5, 3, .5), rock(.4, pBasD, 2.3, -2.4, 3.5, 4, .5)], []

@piece('PY_door_oven', K, '2.4 x 3', ['shut', 'open (leaf swings)'], 'The iron oven door at the top of the Unlit Stair, the way in.')
def _(): return arch(3.6, 3.6, .8, pBasD, 2.4, 3), [Node('leaf', (-1.2, 0, 0), [bx(2.4, 3, .12, pIron, 1.2)] + [bx(2.42, .08, .16, pIronL, 1.2, y) for y in (.6, 1.5, 2.4)] + [P(ellipsoid(.12, .12, .06, 3, 6), pIronL, (2.1, 1.5, .1))])]

# ---- r1: the lamp and the sconces
@piece('PY_lamp_plinth', K, '1 x 1 plinth, lamp 0.5', ['cold', 'lit', 'taken (flame in the player\'s hands)'], 'The First King\'s lamp at the foot of the stair (r1): the only light. Taking the flame grants Pyre.')
def _(): return [bx(1, 1, 1, pBas), bx(1.1, .1, 1.1, pBasD, 0, 1), cyl(.18, .12, brass, 0, 1.1, n=8, r1=.14), cyl(.06, .2, brass, 0, 1.22, n=6), cyl(.16, .1, brassD, 0, 1.42, n=8, r1=.2)], [flame(0, 1.52, 0, 1.4)]

@piece('PY_sconce', K, '0.5 x 0.6 on a wall', ['unlit', 'lit', 'doused (wet, smoking)', 'relit'], 'Wall sconce (r1 exit pair, r2 spare lamp). Origin at the wall face; it sticks out along +Z.')
def _(): return [bx(.3, .5, .06, pIron, 0, 1.6, .03), P(seg((0, 1.75, .05), (0, 1.8, .3), .025, .025, 5), pIron), cyl(.12, .1, pIronL, 0, 1.8, .32, n=8, r1=.08)], [flame(0, 1.9, .32), smoke(0, 1.9, .32)]

# ---- r2: the root door
@piece('PY_root_mass', K, '3.4 x 4 (fills a doorway)', ['whole', 'burning (5 s)', 'burnt through (open)'], 'Root mass A (r2): dry roots knotted across the exit. The strand runs from its top.')
def _():
    ps = []; rng = np.random.default_rng(21)
    for i in range(22):
        x0, x1 = rng.uniform(-1.7, 1.7), rng.uniform(-1.7, 1.7); y0, y1 = rng.uniform(0, 4), rng.uniform(0, 4)
        ps.append(P(seg((x0, y0, rng.uniform(-.2, .2)), (x1, y1, rng.uniform(-.2, .2)), rng.uniform(.05, .14), .03, 5), [root_, rootD, rootDry][i % 3]))
    return [], [Node('roots', parts=ps), Node('strand_anchor', (0, 3.8, 0))]

@piece('PY_root_column', K, '0.8 wide x 4.5', ['whole', 'burning', 'burnt through (vault falls)'], 'Root column B (r2): props the sagging vault over the entry. If it burns through, the vault falls.')
def _():
    ps = [P(seg((math.sin(k * 1.3) * .2, 0, math.cos(k * 1.3) * .2), (math.sin(k * 1.3 + 1) * .25, 4.5, math.cos(k * 1.3 + 1) * .25), .12, .1, 5), root_ if k % 2 else rootD) for k in range(6)]
    return [], [Node('column', parts=ps), Node('strand_anchor', (0, 3.8, 0))]

@piece('PY_strand_dry', K, '6 m long, hung at 3.8 m', ['whole', 'burning (fire runs along it)', 'cut'], 'The dry strand along the ceiling from A to B (r2). One jumping blade strike cuts it. Origin at the A end; it runs along +Z.')
def _():
    a = [P(seg((math.sin(z * 2) * .05, 3.8 - .25 * math.sin(math.pi * z / 6), z), (math.sin((z + .5) * 2) * .05, 3.8 - .25 * math.sin(math.pi * (z + .5) / 6), z + .5), .03, .03, 4), rootDry) for z in np.arange(0, 3, .5)]
    b = [P(seg((math.sin(z * 2) * .05, 3.8 - .25 * math.sin(math.pi * z / 6), z), (math.sin((z + .5) * 2) * .05, 3.8 - .25 * math.sin(math.pi * (z + .5) / 6), z + .5), .03, .03, 4), rootDry) for z in np.arange(3, 6, .5)]
    return [], [Node('strand_a', parts=a), Node('strand_b', parts=b)]

@piece('PY_vault_sag', K, '6 x 4.5 bay', ['holding', 'creaking (3 s dust)', 'fallen (way back shut)'], 'The sagging vault over the r2 entry: bricks bulging down. rubble is hidden until it falls.')
def _():
    ps = [bx(.6, 2.6, 6, brick, -2.7), bx(.6, 2.6, 6, brick, 2.7)]
    ps += [bx(5.4, .5, .9, brick if i % 2 else brickD, 0, 3.6 - .25 * math.sin(math.pi * (i + .5) / 6), -2.6 + .9 * i, rx=(i - 2.5) * 3) for i in range(6)]
    rub = [rock(rr, brickD if k % 2 else brick, x, 0, z, 30 + k, .6) for k, (rr, x, z) in enumerate(((.9, -1.5, -1), (1.1, .5, .3), (.8, 1.8, -1.5), (1.0, -.6, 1.8), (.7, 1.6, 1.6)))]
    return ps, [Node('rubble', parts=rub)]

# ---- r3: the oil channel
@piece('PY_oil_trough', K, '4 m segment (tile five for the 17 m trough)', ['dry', 'oiled', 'burning (runs 3 m/s)'], 'Sunken oil trough segment (r3). The fire runs along it; oil is the surface, flame the child.')
def _():
    ps = [bx(.25, .5, 4, pBas, -.55, -.5), bx(.25, .5, 4, pBas, .55, -.5), bx(1.35, .1, 4, pBasD, 0, -.6), bx(.85, .02, 4, oil, 0, -.25)]
    return ps, [Node('flame', (0, -.22, 0), [P(prism(5, .12, 0, .4), ember, (x * .2, 0, z)) for z in np.arange(-1.8, 2, .45) for x in (-1, 1)][::1])]

@piece('PY_lamp_niche', K, '1.2 x 1.6 niche', ['unlit', 'lit', 'doused (wet, smoking)', 'relit'], 'Lamp niche at each end of the trough (r3). Lighting the west one is the right answer.')
def _(): return arch(1.6, 2.2, .6, brick, 1.0, 1.4) + [bx(1.0, .1, .5, pBasD, 0, .6, .1), cyl(.14, .14, brass, 0, .7, .1, n=8, r1=.1)], [flame(0, .86, .1), smoke(0, .86, .1)]

@piece('PY_door_wick', K, '2.4 x 3 door, wick above', ['shut', 'wick lit', 'open'], 'A trough door (r3 exit, kennel, store) with the wick over it the running fire lights.')
def _(): return arch(3.6, 3.6, .7, brickD, 2.4, 3) + [P(seg((-1, 3.3, .4), (1, 3.3, .4), .03, .03, 4), rootDry)], [Node('leaf', (0, 0, 0), [bx(2.4, 3, .1, woodD)] + [bx(2.42, .1, .14, pIron, 0, y) for y in (.5, 2.5)]), flame(0, 3.33, .4)]

# ---- r4: the cold lamps (three cage shapes, a pair of each) and the three-seal door
def cage(kind):
    ps = [cyl(.08, 1.4, pIron, n=6), bx(.5, .06, .5, pIronL, 0, 1.4)]
    if kind == 'a':   # round: rings
        ps += [P(prism(12, .3, .3, .03), pIronL, (0, 1.5 + .2 * k, 0)) for k in range(4)] + [P(ellipsoid(.3, .12, .3, 3, 10), pIron, (0, 2.15, 0))]
    elif kind == 'b':   # square: a box of bars
        ps += [bx(.04, .7, .04, pIronL, x, 1.45, z) for x in (-.25, .25) for z in (-.25, .25)] + [bx(.56, .05, .56, pIronL, 0, 2.15), bx(.56, .05, .56, pIronL, 0, 1.45)]
    else:   # spiked: a tall three-sided cage with spikes up
        ps += [P(seg((math.cos(a) * .3, 1.45, math.sin(a) * .3), (math.cos(a) * .1, 2.3, math.sin(a) * .1), .025, .02, 4), pIronL) for a in (0, 2.09, 4.19)]
        ps += [P(prism(4, .05, 0, .35), pIronL, (0, 2.3, 0))] + [P(prism(4, .03, 0, .2), pIronL, (math.cos(a) * .32, 1.45, math.sin(a) * .32), rz=0) for a in (1, 3.1, 5.2)]
    return ps, [flame(0, 1.6, 0, 1.2)]
for _k, _n in (('a', 'round'), ('b', 'square'), ('c', 'spiked')):
    piece(f'PY_lamp_cage_{_k}', K, '0.6 x 2.3', ['unlit', 'lit', 'snuffed (blade)'], f'r4 cold lamp, {_n} cage. Six lamps, a pair of each shape; told apart by silhouette in grey and colourblind modes.')(lambda k=_k: cage(k))

@piece('PY_door_seals', K, '3 x 4 door, three seals', ['seal grey (none lit)', 'seal amber (one of its pair lit)', 'seal running orange (both lit: door locks 20 s)', 'open'],
       'r4 door with three wax seals (seal_a round, seal_b square, seal_c spiked, each stamped with its cage shape). Wax colours: grey #8a8a86, amber #e0a040, running orange #ff7a2e (glow).')
def _():
    kids = [Node('leaf', parts=[bx(3, 4, .15, pIron)] + [bx(3.02, .08, .2, pIronL, 0, y) for y in (.5, 3.5)])]
    for k, x in (('a', -.9), ('b', 0), ('c', .9)):
        stamp = {'a': P(prism(12, .1, .1, .02), pIronL, (0, 0, .07), rx=90), 'b': bx(.16, .16, .02, pIronL, 0, -.08, .07), 'c': P(prism(3, .12, .12, .02), pIronL, (0, 0, .07), rx=90)}[k]
        kids.append(Node('seal_' + k, (x, 2.2, .1), [P(prism(10, .22, .2, .08), wax_grey, (0, 0, 0), rx=90), stamp, P(seg((0, -.2, .02), (0, -.5, .02), .04, .02, 4), wax_grey)]))
    return arch(4.4, 4.6, .8, brickD, 3, 4), kids

# ---- r5: the smoke gallery
@piece('PY_bale_fuel', K, '1.2 x 1 x 0.9', ['dry', 'smouldering (smoke column, 4 m for 25 s)', 'ash'], 'Fuel bale (r5): dry brush bound in rope. Burning one fills a 4 m circle with smoke.')
def _():
    ps = [P(seg((-.55, .45 + .1 * math.sin(k), -.35 + .1 * k), (.55, .45 + .1 * math.cos(k), -.35 + .1 * k), .2, .2, 6), rootDry if k % 2 else root_) for k in range(8)]
    return [bx(1.3, .06, .2, woodD, 0, .02, -.3), bx(1.3, .06, .2, woodD, 0, .02, .3)], [Node('bale', parts=ps + [P(prism(12, .52, .52, .05), mortar, (x, .45, 0), rz=90) for x in (-.3, .3)]), Node('ash', parts=[bx(1.1, .08, .8, pAsh, 0, 0)])]

@piece('PY_ledge_walk', K, '4 m of ledge, 0.6 deep, 2 m up', ['solid'], 'The ledge walk on the east wall of the Smoke Gallery (r5). Origin at the wall foot; the ledge sticks out along +Z.')
def _(): return [bx(4, 6, .6, brick, 0, 0, -.3), bx(4, .25, .6, pBas, 0, 1.75, .3)] + [bx(.15, .4, .4, pBasD, x, 1.35, .2) for x in (-1.6, 0, 1.6)], []

@piece('PY_balcony', K, '6 x 3, floor 2.5 m up', ['empty', 'adept on watch'], 'The adept\'s balcony at the end of the gallery (r5), the stair up behind it.')
def _(): return [bx(6, .3, 3, pBas, 0, 2.2), bx(.4, 2.2, .4, pBasD, -2.6, 0, 1.2), bx(.4, 2.2, .4, pBasD, 2.6, 0, 1.2), bx(6, .9, .12, pIron, 0, 2.5, 1.45)] + [bx(.05, .9, .05, pIronL, -2.8 + .4 * i, 2.5, 1.45) for i in range(15)], []

# ---- r6: the sealed store and the climb
@piece('PY_store_sealed', K, '4 x 4 doors in the east wall', ['sealed', 'heating (glow, rattle, 2 s hiss)', 'blown (rubble ramp up)'], 'heat (glowing seams) and spill (4 x 2.5 oil) are child nodes. The brass-banded sealed oil store (r6), the one rich object in the Cellars: brass bands, rivets, a lamp-oil sigil.')
def _():
    leaf = [bx(1.9, 3.6, .18, wood, .95)] + [bx(1.92, .14, .22, brass, .95, y) for y in (.4, 1.3, 2.3, 3.2)] + [P(ellipsoid(.04, .04, .03, 3, 5), brass, (.1 + .3 * i, y + .07, .12)) for i in range(6) for y in (.4, 1.3, 2.3, 3.2)]
    return arch(5.2, 5, .9, brickD, 3.8, 3.8) + [P(prism(8, .4, .4, .06), brass, (0, 4.15, .45), rx=90), cyl(.08, .3, ember, 0, 4.0, .48, n=6)], \
        [Node('leaf_L', (-1.9, 0, 0), leaf), Node('leaf_R', (1.9, 0, 0), [bx(1.9, 3.6, .18, wood, -.95)] + [bx(1.92, .14, .22, brass, -.95, y) for y in (.4, 1.3, 2.3, 3.2)]),
         Node('heat', (0, 0, .12), [bx(3.6, .06, .02, ember, 0, y) for y in (1.0, 2.0, 3.0)]), Node('spill', (0, .005, 2.2), [P(prism(10, 1.6, 1.6, .01, sx=1.25, sz=.8), oil)])]

@piece('PY_blast_crack', K, '4 wide ramp, 12 m up the east wall', ['hidden (store sealed)', 'open (after the blast)'], 'The blast crack and rubble ramp up the r6 east wall, only after the store burns. Hidden until then.')
def _():
    rng = np.random.default_rng(40); rub = []
    for k in range(18):
        t = k / 17; rub.append(rock(rng.uniform(.5, .9), brickD if k % 2 else pBasD, rng.uniform(-1.4, 1.4), 12 * t - .4, -1.2 * t + rng.uniform(-.3, .3), 50 + k, .5))
    crack = [P(seg((math.sin(y) * .4, y, -2.2), (math.sin(y + 1.2) * .4, y + 1.2, -2.2), .25, .2, 5), M('#140e0c')) for y in np.arange(0, 12, 1.2)]
    return [], [Node('ramp', parts=rub + crack)]

@piece('PY_ledge_climb', K, '1.4 x 0.5 ledge', ['solid', 'crumbling (2 s)', 'fallen'], 'One of the six narrow climbing ledges on the r6 west wall (L3 and L5 crumble).')
def _(): return [], [Node('ledge', parts=[bx(1.4, .25, .5, pBas, 0, -.25, .25), bx(1.2, .12, .4, pBasD, 0, -.37, .2)] + [P(prism(4, .06, 0, .2), pBasD, (x, -.4, .2), rx=180) for x in (-.4, .1, .5)])]

@piece('PY_bridge_furnace', K, '3 x 8 span', ['standing'], 'The iron bridge from the top of the shaft into the furnace hall, with the Echo plaque post.')
def _(): return [bx(3, .2, 8, pIron, 0, -.2, 4), bx(.08, 1.0, 8, pIronL, -1.45, 0, 4), bx(.08, 1.0, 8, pIronL, 1.45, 0, 4)] + [bx(.08, 1.0, .08, pIron, x, 0, z) for x in (-1.45, 1.45) for z in (0, 2, 4, 6, 8)] + [bx(.6, .4, .08, brass, -1.2, 1.0, .1)], []

# ---- the furnace hall: the Cinder Warden
@piece('PY_furnace_wall', K, 'one sixth of the ring wall (radius 16, 12 high)', ['dark', 'brazier-lit'], 'Round furnace hall wall, a 60 degree arc. Six make the ring.')
def _():
    ps = []
    for i in range(6):
        a0 = math.radians(-30 + 10 * i); a1 = a0 + math.radians(10); am = (a0 + a1) / 2; r = 16
        w = 2 * r * math.sin((a1 - a0) / 2) + .05
        ps += [P(box(w, 12, 1.2), pBas if i % 2 else pBasD, (math.sin(am) * r, 6, math.cos(am) * r), ry=math.degrees(am)),
               P(box(w + .02, .5, 1.25), pSoot, (math.sin(am) * r, 10.5, math.cos(am) * r), ry=math.degrees(am))]
    return ps, []

@piece('PY_furnace_floor', K, 'one sixth of the hall floor (radius 16)', ['cold', 'hot (ember cracks)'], 'A 60 degree wedge of the furnace hall floor with ember cracks running to the centre.')
def _():
    V = [(0, 0, 0)] + [(math.sin(math.radians(a)) * 16, 0, math.cos(math.radians(a)) * 16) for a in range(-30, 31, 10)]
    wedge = [(v[0], v[2]) for v in V]
    ps = [P(extrude(wedge, .3), pFlagD, (0, -.15, 0), rx=90)] if False else []
    for i in range(6):
        a0, a1 = math.radians(-30 + 10 * i), math.radians(-20 + 10 * i)
        for r0 in range(0, 16, 4):
            am = (a0 + a1) / 2; rm = r0 + 2; w = 2 * rm * math.sin((a1 - a0) / 2) + .05
            ps.append(P(box(w, .3, 4), pFlag if (i + r0 // 4) % 2 else pFlagD, (math.sin(am) * rm, -.15, math.cos(am) * rm), ry=math.degrees(am)))
    ps += [P(seg((0, .01, 0), (math.sin(math.radians(a)) * 15, .01, math.cos(math.radians(a)) * 15), .06, .02, 4), ember) for a in (-18, 4, 22)]
    return ps, []

@piece('PY_brazier_great', K, '1.6 across, 1.8 tall', ['lit (heals the ward)', 'unlit / out (two blade hits)', 'doused (wet, smoking)', 'relit'], 'One of the six iron braziers on the furnace ring (radius 12). The Warden relights one every 20 s in phase 3.')
def _(): return [cyl(.2, 1.3, pIron, n=6, r1=.14)] + [P(seg((math.cos(a) * .5, 0, math.sin(a) * .5), (0, .6, 0), .06, .04, 4), pIron) for a in (0, 2.09, 4.19)] + [cyl(.8, .45, pIronL, 0, 1.3, n=10, r1=.55)], \
    [Node('flame', (0, 1.75, 0), [P(prism(7, .5, 0, .9), ember), P(prism(6, .3, 0, .6), emberL, (0, .05, 0))]), Node('coals', (0, 1.7, 0), [cyl(.5, .06, M('#5a2a1a'), n=10)]), smoke(0, 1.75, 0, 3)]

@piece('PY_vent_round', K, '4 across, in the 12 m ceiling', ['shut (dark)', 'open (dusk light falls)'], 'The round ceiling vent of the furnace hall (the buried sky). Opens on the win; dusk light falls through it.')
def _(): return [P(prism(16, 3.2, 3.2, .8), pBasD, (0, 12, 0)), P(prism(16, 2.0, 2.0, .9), pSoot, (0, 12, 0))], [Node('shutter', (0, 12.4, 0), [P(prism(16, 2.05, 2.05, .1), pIron)] + [bx(.08, .12, 4, pIronL, x, 0) for x in (-1, 0, 1)])]

@piece('PY_gate_north', K, '5 x 6', ['shut', 'open (on the win)'], 'The north exit gate of the furnace hall, up to the Crowns at dusk.')
def _(): return arch(6.6, 7, 1.2, pBasD, 5, 6), [Node('gate_L', (-2.5, 0, 0), [bx(2.5, 6, .2, pIron, 1.25)] + [bx(.08, 6, .26, pIronL, x, 0) for x in (.4, 1.25, 2.1)]), Node('gate_R', (2.5, 0, 0), [bx(2.5, 6, .2, pIron, -1.25)] + [bx(.08, 6, .26, pIronL, -x, 0) for x in (.4, 1.25, 2.1)])]

@piece('PY_reset_stone', K, '1.2 x 1.8', ['dark', 'glowing'], 'The retry stone at the furnace bridge (pyre_keeper_door).')
def _(): return stone_reset(pBas, ember), []

@piece('PY_plaque_echo', K, '0.6 x 0.4', ['blank', 'written'], 'The Echo plaque at the bridge: "He came back for it later."')
def _(): return [bx(.08, 1.1, .08, pIron), bx(.6, .4, .05, brass, 0, 1.1, .05)], []

# ---- breakables
@piece('PY_brk_cask', K, '0.8 x 1', ['whole', 'cracked (leaking oil)', 'broken (oil spill)'], 'Lamp-oil cask. Breaking it spills oil that burns.')
def _(): return [], [Node('cask', parts=[cyl(.4, 1, wood, n=10, r1=.36)] + [P(prism(10, .42, .42, .05), pIron, (0, y, 0)) for y in (.15, .5, .85)]), Node('spill', parts=[P(prism(10, 1.0, 1.0, .01), oil, (0, .005, 0))])]

@piece('PY_brk_lampshelf', K, '1.6 x 1.8', ['whole', 'cracked', 'broken'], 'A wooden lamp shelf with cold clay lamps; breaks into planks and shards.')
def _(): return [], [Node('shelf', parts=[bx(.06, 1.8, .4, woodD, x) for x in (-.77, .77)] + [bx(1.6, .05, .4, wood, 0, y) for y in (.4, 1.0, 1.6)] + [P(ellipsoid(.08, .05, .1, 3, 6), M('#8a6a4e'), (x, y + .06, 0)) for x in (-.5, 0, .5) for y in (.4, 1.0, 1.6)])]

@piece('PY_brazier_room', K, '0.8 x 1.0 x 0.8', ['unlit', 'lit', 'doused (wet, smoking)', 'relit'], 'Room brazier (the v1 PY_brazier stays for the open world): iron bowl on three legs. The six labyrinth braziers.')
def _(): return [P(seg((math.cos(a) * .3, 0, math.sin(a) * .3), (0, .55, 0), .035, .03, 4), pIron) for a in (0, 2.09, 4.19)] + [cyl(.4, .3, pIronL, 0, .6, n=10, r1=.28)], [flame(0, .9, 0, 1.8), smoke(0, .9, 0, 2)]

@piece('PY_lamp_source', K, '1.4 x 2.6', ['lit'], 'The source lamp at the Keeper end: big, brass and always lit.')
def _(): return [bx(1.4, .6, 1.4, pBasD), cyl(.25, 1.2, brass, 0, .6, n=8, r1=.18), cyl(.55, .3, brass, 0, 1.8, n=10, r1=.4)] + [P(seg((math.cos(a) * .5, 2.1, math.sin(a) * .5), (0, 2.7, 0), .03, .02, 4), brassD) for a in (0, 1.57, 3.14, 4.71)], [flame(0, 2.1, 0, 2.6)]

@piece('PY_cobweb', K, '0.6 x 0.8 x 0.1', ['intact', 'burning', 'gone'], 'Cobweb across a corner or doorway (p1_web). Burns in a flash.')
def _():
    web = M('#b8b4aa'); ps = [P(seg((0, .8, 0), (math.cos(a) * .3, .4 + math.sin(a) * .4, 0), .006, .004, 3), web) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
    for r in (.1, .2, .3): ps += [P(seg((math.cos(a) * r, .4 + math.sin(a) * r * 1.3, 0), (math.cos(a + .785) * r, .4 + math.sin(a + .785) * r * 1.3, 0), .004, .004, 3), web) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]
    return [], [Node('web', parts=ps)]

@piece('PY_hanging_wall', K, '0.1 x 2.5 x 1.5', ['intact', 'burning', 'charred'], 'A wall hanging (p5_hang): old cloth with a lamp sigil, hung from an iron rod.')
def _(): return [P(seg((-.8, 2.5, 0), (.8, 2.5, 0), .025, .025, 5), pIron)], [Node('cloth', parts=[bx(1.5, 2.3, .03, M('#5a2a24'), 0, .15), bx(1.3, .08, .04, M('#8a6a3a'), 0, 2.2), P(prism(8, .25, .25, .02), M('#8a6a3a'), (0, 1.4, .02), rx=90)]), Node('charred', parts=[bx(1.2, 1.0, .03, M('#1e1614'), 0, 1.4)])]

@piece('PY_crate', K, '0.9 cube', ['intact', 'burning', 'collapsed'], 'Store crate (p6_crate): planks and iron corners.')
def _(): return [], [Node('crate', parts=[bx(.9, .9, .9, wood)] + [bx(.92, .08, .92, woodD, 0, y) for y in (.05, .8)] + [bx(.1, .9, .1, pIron, x, 0, z) for x in (-.42, .42) for z in (-.42, .42)]), Node('collapsed', parts=[bx(.9, .12, .3, woodD, 0, 0, z, rz=8 * z) for z in (-.3, 0, .3)])]

@piece('PY_wick', K, '2 m wick on hooks', ['dry', 'burning', 'burnt'], 'A wick on iron hooks (the three trough wicks), for when it is not part of a door.')
def _(): return [P(seg((x, 0, 0), (x, -.15, 0), .015, .015, 4), pIron) for x in (-1, 0, 1)], [Node('wick', parts=[P(seg((-1, -.15, 0), (1, -.15, 0), .025, .025, 4), rootDry)])]

@piece('PY_root_drip', K, '0.4 x 1.4 from the ceiling', ['dripping'], 'A ceiling root with a drip (p2_drip); the wet floor under it is painted.')
def _(): return [P(seg((0, 0, 0), (.1, -1.1, .05), .08, .03, 5), root_), P(ellipsoid(.03, .05, .03, 3, 5), M('#5a7a8a'), (.1, -1.2, .05))], []

# ---- the other labyrinths: the props the elements thread's list adds (v9-elements Interior_props_for_art.md)
vCu, vCuL, vIron = M('#b8703a'), M('#e0a060'), M('#4a4c54')
vArc = M('#C77DFF', emit='#C77DFF')
@piece('VL_door_charge', 'volt', '3 x 4', ['shut', 'open'], 'Charge door: copper-banded, with two terminals that take a Volt charge.')
def _(): return arch(4.4, 4.8, .8, M('#6e6a66'), 3, 4) + [cyl(.18, .5, vCu, x, 2.0, .45, n=8, rx=90) for x in (-1.9, 1.9)], [Node('leaf', parts=[bx(3, 4, .15, vIron)] + [bx(3.02, .12, .2, vCu, 0, y) for y in (.6, 2.0, 3.4)]), Node('arc', parts=[P(seg((-1.9, 2.0, .7), (1.9, 2.0, .7), .03, .03, 4), vArc)])]

@piece('VL_conductor_line', 'volt', '4 m line on posts', ['dead', 'live (current crawls along it)'], 'Conductor line on two copper posts. The arc colour rises with the cast level, white-blue to violet (the build tints arc).')
def _(): return [cyl(.06, 1.4, vIron, x, n=6) for x in (-2, 2)] + [P(seg((-2, 1.4, 0), (2, 1.35, 0), .03, .03, 5), vCu)], [Node('arc', parts=[P(seg((-2 + k, 1.42, 0), (-1.5 + k, 1.48, 0), .015, .015, 3), vArc) for k in range(4)])]

@piece('TH_ironbark_trunk', 'thrum', '1.2 x 5 x 1.2', ['idle', 'ringing (shimmer, a lure)'], 'Iron-bark trunk (t2_ironbark): a short metal-barked tree. Ringing it pulls the pack.')
def _():
    bark, barkL = M('#5a5a62'), M('#8a8a94'); ring = M('#3FE0B0', emit='#3FE0B0')
    ps = [cyl(.6, 5, bark, n=9, r1=.4)] + [P(prism(9, .62 - .04 * y, .62 - .04 * y, .06), barkL, (0, y, 0)) for y in (1, 2.2, 3.4)] + [P(seg((0, 4.5, 0), (math.cos(a) * 1.2, 5.6, math.sin(a) * 1.2), .12, .04, 5), bark) for a in (0, 2.1, 4.2)]
    return ps, [Node('rings', (0, 2.5, 0), [P(prism(16, 1.0 + .3 * k, 1.0 + .3 * k, .02), ring, (0, .4 * k, 0)) for k in range(3)])]

@piece('TH_bell_iron', 'thrum', '0.8 x 1 x 0.8', ['idle', 'ringing'], 'A small iron bell on a frame (the hub bell by Thrum\'s room, and the iron that calls guards).')
def _(): return [bx(.08, 1.0, .08, M('#3a3a42'), x) for x in (-.4, .4)] + [bx(.9, .08, .1, M('#3a3a42'), 0, 1.0)], [Node('bell', (0, .96, 0), [P(prism(10, .14, .3, .45), M('#6a6a72'), (0, -.5, 0)), P(ellipsoid(.06, .06, .06, 3, 5), M('#3a3a42'), (0, -.52, 0))])]

@piece('DW_moss_patch', 'draw', '1 x 1.5 on a wall', ['dry', 'burning', 'burnt'], 'Dry moss on the tunnel wall (d5_moss). Origin at the wall face.')
def _(): return [], [Node('moss', parts=[P(ellipsoid(.25 + .05 * (k % 3), .2, .06, 3, 6), M(['#6a7a4a', '#5a6a3e', '#8a8a5a'][k % 3]), ((k % 3 - 1) * .3, .3 + .25 * k, .03)) for k in range(6)]), Node('burnt', parts=[bx(.9, 1.4, .02, M('#1e1a16'), 0, .05, .01)])]

@piece('DW_stone_loose', 'draw', '0.5 x 0.4', ['resting', 'lifted', 'dropped (cracked)'], 'A loose stone Draw can pull. Cracks when dropped (crack is a child).')
def _(): return [], [Node('stone', parts=[rock(.3, M('#7e6a56'), 0, 0, 0, 61, .7)]), Node('crack', parts=[P(seg((-.2, .25, .1), (.2, .2, .15), .02, .02, 3), M('#1a1410'))])]

@piece('DW_rubble_stair', 'draw', '3 wide x 4 long, up 2 m', ['resting (a heap)', 'built (stair)'], 'Rubble stair built from lifted stones (r6). Both states are child nodes.')
def _():
    st = M('#7e6a56'); stD = M('#5e4a38')
    heap = [rock(.4 + .1 * (k % 3), st if k % 2 else stD, (k % 4 - 1.5) * .6, 0, (k // 4) * .6 - .6, 70 + k, .6) for k in range(10)]
    stair = [bx(3, .5 * (i + 1), 1, st if i % 2 else stD, 0, 0, -1.5 + i) for i in range(4)]
    return [], [Node('heap', parts=heap), Node('stair', parts=stair)]

@piece('DW_gravity_face', 'draw', '4 x 4 marking', ['dark', 'glowing (the pull is on)'], 'A floor or wall marking for a gravity face or the gravity shaft: a ring of Draw violet with an arrow in.')
def _(): g = M('#6B4FA8', emit='#6B4FA8'); return [P(prism(16, 1.8, 1.8, .015), M('#3a2a5a')), P(prism(16, 1.6, 1.6, .02), M('#2A1A4A'))], [Node('glow', parts=[P(prism(16, 1.8, 1.8, .025), g), P(prism(16, 1.6, 1.6, .03), M('#2A1A4A'))] + [P(prism(3, .3, .3, .03), g, (math.cos(a) * 1.1, .01, math.sin(a) * 1.1), ry=-math.degrees(a) + 90) for a in (0, 1.57, 3.14, 4.71)])]

@piece('DN_dark_gap', 'dawn', '4 x 4', ['lit', 'dark'], 'A dark gap in the Waste or tomb: a cold stone tile that only lit ground lets you cross.')
def _(): return [bx(4, .2, 4, M('#6a6456'), 0, -.2)], [Node('dark', parts=[bx(3.8, .02, 3.8, M('#16141a'), 0, 0)]), Node('lit', parts=[bx(3.8, .02, 3.8, M('#FFE296', emit='#c8a850'), 0, .005)])]

@piece('DN_light_offering', 'dawn', '1 x 1.2', ['dim', 'lit'], 'A light offering stand: a stone bowl that holds a Dawnlight pool for the doors to read.')
def _(): s_ = M('#e8e0cc'); return [bx(.8, .2, .8, s_), cyl(.18, .8, s_, 0, .2, n=8), cyl(.45, .2, s_, 0, 1.0, n=10, r1=.3)], [Node('light', (0, 1.2, 0), [P(ellipsoid(.3, .12, .3, 3, 8), M('#FFE296', emit='#FFE296'))])]

# ---- the shared Keeper dais, one per power (the shared kit: each in its labyrinth's look)
DAIS = {'pyre': ('#4a4e63', '#ff7a2e'), 'hoarfrost': ('#a8a39c', '#96C4FF'), 'volt': ('#6e6a66', '#C77DFF'), 'aqua': ('#8a8a80', '#6ac0d8'),
        'thrum': ('#5a5a62', '#3FE0B0'), 'draw': ('#5e4230', '#6B4FA8'), 'dawn': ('#e8e0cc', '#FFE296')}
def dais(kit):
    st, gl = DAIS[kit]; s_, sD, g = M(st), M('#' + ''.join(f'{max(0, int(st[i:i + 2], 16) - 40):02x}' for i in (1, 3, 5))), M(gl, emit=gl)
    ps = [P(prism(12, 6, 6.4, .5), sD), P(prism(12, 4.6, 5, .5), s_, (0, .5, 0)), P(prism(12, 3.2, 3.4, .4), sD, (0, 1.0, 0))]
    ps += [bx(1.6, 1.0, .6, s_, math.sin(a) * 5.4, 0, math.cos(a) * 5.4, ry=math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 7)[:-1]]
    return ps, [Node('sigil', (0, 1.41, 0), [P(prism(12, 2.6, 2.6, .02), g)] + [bx(.14, .025, 2.4, g, 0, .01, 0, ry=a) for a in (0, 60, 120)])]
for _kit in DAIS:
    piece(f'KC_dais_{_kit}', _kit, '12.8 across, 1.4 high (three rings)', ['dormant', 'sigil lit (the Keeper wakes)', 'cleared'], f'Keeper chamber dais for the {_kit} labyrinth: three stone rings, six blocks round it, a power sigil that lights.')(lambda k=_kit: dais(k))

# ---- which child nodes start hidden (the first listed state is the default; the build shows the others when their state comes)
ALT = {'smoke', 'ash', 'charred', 'collapsed', 'burnt', 'crack', 'spill', 'heat', 'rubble', 'ramp', 'stair', 'arc', 'rings', 'lit', 'glow', 'sigil',
       # arenas (arena_models): alternate phase states
       'overturned', 'found', 'lifted', 'torn', 'broken', 'loosed', 'cleansed', 'smashed', 'run', 'surge', 'dim', 'floodline', 'rising', 'open'}
ALT |= {'cancel', 'slick'}   # Celestial sin motes (12/04)
ALT |= {'fire', 'raised', 'fixed', 'grown', 'scaffold', 's1', 's2', 's3'}   # the Verge (12/04): burning, the toll bar up, the cart mended, the warren garden, rebuilding
ALT |= {'swung', 'kicked', 'drain', 'flood', 'pulled', 'cut', 'grey'}   # story's arena props (12/04)
ALT_ARENA = {'broken'}   # (kept in ALT above; the arena 'broken' children are alternate states too)
def hidden(p, root):
    """-> child node names that are hidden at the start for this piece (stored in extras.hidden_at_start)"""
    first = (p['states'] or [''])[0].lower(); out = [c.name for c in root.children if (c.name in ALT or c.name.startswith('light_')) and not (c.name == 'lit' and first.startswith('lit'))]
    if first.startswith(('unlit', 'cold', 'dormant', 'dead')) and any(c.name == 'flame' for c in root.children): out.append('flame')
    if p['id'] == 'PY_wick' or p['id'] == 'PY_door_wick': pass
    return out
