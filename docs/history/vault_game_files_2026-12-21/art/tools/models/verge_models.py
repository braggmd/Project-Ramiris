"""Ramiris Verge v1 (DRAFT, art thread, 2026-12-04): the land outside Lucendra's wall, for the quests thread's Verge trade runs and
its 21 roadside world events (data/world/road_events.json), and the raid cycle's settlements (overworld.json settlements).
Canon: the city's gold is worth less out here [Oriid Direct - 20:44 - 12/03/2026]; the Rabbit Folk were made in desperation and
distrust humans (Claude/story/Rabbit_Folk_and_the_First_King_v1_OPTION.md), so their warren is dug in, staked, watched and
short of everything; refugees only after a settlement burns; the Cult's mark is the false moon, a pale yellow-gold disc nobody
names, on dark violet; no beast works with people, so no wreck carries Cult and beast sign together. Graphic, never gory:
a wreck shows gouges and spilled cargo, not bodies. Toon bands, dusk light, no outlines, worn and grim.
Pieces VG_*; assembled places in PLACES (a road runs along X through the origin, +Z is the near verge). Metres, Y up.
States as child nodes: whole/fire/burnt/smoke on anything that burns, leaf/open on doors and shutters, bar/raised on the toll
bar, set/fixed on the broken cart, bare/grown on the warren garden, chain/open on the prisoner cart, flood on the ford,
rings on the herald's bell, scaffold on a farmhouse being rebuilt."""
import math, random
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, piece, _rot_node, PIECES
import world_models, region_models   # OW_campfire, RG_ scatter for the places

K = 'verge'
tim, timD, timL = M('#5e5040'), M('#3e352c'), M('#7a6a54')
canvas, canvasD = M('#b0a486'), M('#857a62')
iron, ironL = M('#34363e'), M('#55575e')
char, charL, ashM = M('#26221f'), M('#443a34'), M('#6a625a')
ember = M('#ff6a2a', emit='#ff6a2a')
fireM, fireL = M('#ff8a2e', emit='#ff8a2e'), M('#ffd27a', emit='#ffd27a')
smokeM = M('#4a4846')
road, roadD, grassV, grassVD = M('#7a6a52'), M('#5e5040'), M('#6a7244'), M('#525a36')
stone, stoneD, stoneL = M('#7e786c'), M('#5e5a52'), M('#9a948a')
thatch, thatchD = M('#a08a50'), M('#7a6a3e')
plaster = M('#b8ac94')
hay, hayD = M('#c8a85a'), M('#9a8040')
sack, sackD = M('#9a8a66'), M('#76684c')
cloth_r, cloth_b, cloth_g = M('#6a3a30'), M('#3a4a5a'), M('#5a5a3a')
lampG = M('#ffd27a', emit='#ffb45a')
# the Rabbit Folk: dug earth, salvage, patched hide, few colours left
earth, earthD, earthL = M('#5a4a3a'), M('#3e3328'), M('#76644e')
hide, hideD = M('#8a7458'), M('#5e4c38')
scrap, rust = M('#5e5e5a'), M('#6a4a34')
rag1, rag2 = M('#6a5e52'), M('#5a5048')
root, sprout, sproutL = M('#8a6a48'), M('#5a6a3a'), M('#7a8a48')
# the Cult: dark violet cloth, black iron, the false moon's pale yellow-gold disc
robe, robeD = M('#4a3a52'), M('#2a2232')
moonG = M('#cdb35e')
blk = M('#1a1a1e')
water, waterL, snowM, snowS = M('#3a5458'), M('#4e6a6a'), M('#e4eaf0'), M('#bccad8')

def xf(parts, rx=0, ry=0, rz=0, at=(0, 0, 0)):
    """rotate (degrees, X then Y then Z) and move a list of parts in place"""
    R = rotm(rx, ry, rz); a = np.array(at, float)
    for p in parts:
        p.V = p.V @ R.T + a
        if p.I is not None: p.I = p.I @ R.T + a
    return parts

def wheel(r, x, y, z, m=timD, hub=iron, spokes=True, broken=False):
    ps = [cyl(r, .1, m, x - .05, y, z, n=12, rz=-90)] if not broken else [cyl(r, .1, m, x - .05, y, z, n=12, rz=-90)]
    ps.append(cyl(r * .22, .16, hub, x - .08, y, z, n=8, rz=-90))
    return ps

def flames(x, y, z, s=1.0, n=3, seed=1):
    rr = random.Random(seed); out = []
    for k in range(n):
        dx, dz = (rr.random() - .5) * s, (rr.random() - .5) * s
        out += [P(prism(5, .35 * s, 0, 1.2 * s), fireM, (x + dx, y, z + dz), ry=rr.random() * 70), P(prism(5, .18 * s, 0, .8 * s), fireL, (x + dx, y + .05, z + dz))]
    return out

def puffs(x, y, z, s=1.0, n=3):
    return [P(ellipsoid(.6 * s * (1 + .3 * k), .5 * s, .6 * s, 3, 6), smokeM, (x + .3 * k * s, y + k * 1.0 * s, z - .2 * k * s)) for k in range(n)]

def burnable(whole, burnt, fire_at, smoke_at, s=1.0):
    """main geometry under 'whole', the charred version under 'burnt', flames under 'fire', a smoke column under 'smoke'"""
    return [], [Node('whole', parts=whole), Node('burnt', parts=burnt), Node('fire', parts=sum((flames(x, y, z, s, seed=k + 3) for k, (x, y, z) in enumerate(fire_at)), [])),
                Node('smoke', parts=sum((puffs(x, y, z, s) for x, y, z in smoke_at), []))]

def wagon_parts(bed=tim, side=timL, cover=canvas, hub=iron, wheelM=timD, cov=True):
    ps = [bx(1.7, .14, 3.6, bed, 0, .9), bx(.08, .5, 3.6, side, -.83, 1.04), bx(.08, .5, 3.6, side, .83, 1.04), bx(1.7, .5, .08, side, 0, 1.04, -1.76), bx(1.7, .5, .08, side, 0, 1.04, 1.76),
          bx(.12, .12, 3.4, timD, 0, .62), bx(.1, .1, 2.2, timD, 0, .7, 2.9, rx=-6)]
    for z in (-1.15, 1.15):
        for x in (-.95, .95): ps += wheel(.62, x, .62, z, wheelM, hub)
    if cov: ps.append(P(extrude([(math.cos(a) * .9, 1.5 + math.sin(a) * 1.0) for a in np.linspace(0, math.pi, 9)], 3.2), cover, (0, 0, 0)))
    return ps

def wagon_burnt():
    ps = [bx(1.7, .12, 3.0, char, 0, .5, .2, rx=4), bx(.08, .3, 2.4, charL, -.83, .6), bx(.08, .25, 1.8, char, .83, .6, .5)]
    ps += [P(seg((s * .88, .6, z), (s * .5, 2.2, z), .04), char) for z in (-1.2, 0, 1.2) for s in (-1, 1)][:4]
    ps += [cyl(.62, .1, char, -1.0, .55, -1.15, n=12, rz=-90), P(prism(12, .62, .62, .1), charL, (1.2, .05, .9), rx=0)]
    return ps

def sackP(x, y, z, ry=0, m=sack): return P(ellipsoid(.32, .26, .24, 3, 6), m, (x, y + .24, z), ry=ry)
def crate(s, x, y, z, ry=0, m=timL): return [bx(s, s, s, m, x, y, z, ry=ry), bx(s * 1.02, .06, s * 1.02, timD, x, y + s * .5, z, ry=ry)]
def stake(x, z, h=1.6, lean=0, m=timD): return P(seg((x, 0, z), (x + lean * .3, h, z + lean * .4), .07, .0), m)
def rail_fence(L, m=timD, m2=tim, x=0, z=0):
    n = max(2, int(L / 2) + 1); xs = np.linspace(-L / 2, L / 2, n)
    return [bx(.12, 1.2, .12, m, x + px, 0, z) for px in xs] + [bx(L, .08, .06, m2, x, y, z) for y in (.5, .95)]

# ======================= the trade post outside the wall =======================
@piece('VG_outer_wall', K, '12 x 11 wall stretch', ['static'], 'A stretch of Lucendra\'s outer wall seen from the Verge: big grey blocks, a weathered plinth, drain stains, a walk with merlons.')
def _():
    ps = [bx(12, 10, 2.4, stone), bx(12.2, 1.2, 2.8, stoneD), bx(12, .4, 2.6, stoneD, 0, 10)] + [bx(1.2, 1.0, 2.4, stone, x, 10.4) for x in np.linspace(-5.4, 5.4, 6)]
    ps += [bx(12.02, .06, 2.42, stoneD, 0, y) for y in (2.4, 4.8, 7.2)] + [bx(.6, 3.2, .04, M('#4e4a44'), x, 4.6, 1.22) for x in (-3.5, 2.8)]
    return ps, []

@piece('VG_trade_post', K, '6 x 4.6 shack', ['shut', 'open'], 'A Verge trader\'s post: plank shack under a lean-to roof, a counter front whose shutter props up into an awning (open), a hanging sign with scales burned in, a lantern, a slate of prices. City marks buy less here.')
def _():
    ps = [bx(5.6, .2, 3.6, timD, 0, 0), bx(5.6, 3, .12, tim, 0, .2, -1.75), bx(.12, 3, 3.6, tim, -2.75, .2), bx(.12, 3, 3.6, tim, 2.75, .2)]
    ps += [bx(.12, 1.1, .12, timL, x, 3.2 - .1, 1.75) for x in (-2.75, 2.75)] + [bx(5.6, 1.05, .1, tim, 0, .2, 1.75), bx(5.8, .1, .7, timL, 0, 1.25, 1.95)]
    ps += [bx(6.2, .12, 4.4, slateM, 0, 3.4, 0, rx=-9), bx(5.6, .3, .1, timD, 0, 2.95, 1.75)]
    ps += [bx(.06, .06, 1.2, iron, 2.9, 2.6, 2.3), bx(1.1, .6, .05, timL, 2.9, 1.9, 2.85), bx(.7, .03, .02, char, 2.9, 2.25, 2.88), bx(.03, .3, .02, char, 2.9, 1.95, 2.88)]
    ps += [cyl(.12, .3, iron, -2.9, 2.3, 2.2), bx(.9, .7, .04, M('#2c2e30'), -1.8, 1.4, 1.81)] + crate(.6, -1.6, 1.3, 1.95)[:1] + [sackP(1.2, 1.3, 1.95, 20)]
    ps += [bx(1.6, .05, .5, canvasD, 0, 1.31, 1.95)]
    leaf = [bx(5.6, 1.3, .08, tim, 0, 1.35, 1.82), bx(5.6, .08, .1, timD, 0, 2.0, 1.86)]
    openL = [bx(5.6, .08, 1.4, tim, 0, 2.75, 2.5, rx=-12)] + [P(seg((x, 1.3, 2.9), (x, 2.75, 3.15), .03), timD) for x in (-2.6, 2.6)]
    return ps, [Node('leaf', parts=leaf), Node('open', parts=openL), Node('flame', parts=[P(prism(6, .08, 0, .18), lampG, (-2.9, 2.36, 2.2))])]
slateM = M('#4a4e52')

@piece('VG_trade_scales', K, '1.4 x 2 table', ['static'], 'The trader\'s weighing table: a balance beam on an iron post, two pans, a tray of weights and a ledger.')
def _(): return [bx(1.4, .85, .8, tim), bx(1.5, .06, .9, timL, 0, .85), cyl(.04, 1.0, iron, 0, .9), bx(1.0, .04, .04, iron, 0, 1.9)] + [P(prism(10, .22, .2, .03), ironL, (x, 1.45, 0)) for x in (-.48, .48)] + [P(seg((x, 1.48, 0), (x, 1.9, 0), .01), iron) for x in (-.48, .48)] + [cyl(.05 + .015 * k, .06 + .02 * k, ironL, -.5 + .14 * k, .91, .25) for k in range(5)] + [bx(.4, .05, .3, cloth_r, .4, .91, .2)], []

@piece('VG_cargo_stack', K, '3 x 2.5 pile', ['static'], 'Cargo waiting for a cart: grain sacks, bolts of cloth under a tarp, metal ingots in a crate, a sealed medicine chest.')
def _():
    ps = [sackP(x, 0, z, 30 * k) for k, (x, z) in enumerate(((-1, -.6), (-.5, -.6), (-.75, -.2), (-1.1, .2)))] + [sackP(-.75, .45, -.4, 50)]
    ps += crate(.8, .5, 0, -.5) + crate(.7, .45, .8, -.45, 12) + [bx(.4, .12, .2, M('#8a8a90'), .45, 1.5, -.45 + .2 * k) for k in range(-1, 2)]
    ps += [cyl(.18, 1.1, m, x, .18, .6, n=8, rx=90) for x, m in ((-.2, cloth_r), (.2, cloth_b), (.6, cloth_g))] + [bx(1.3, .02, 1.2, canvasD, .2, .62, .2, rz=6)] + [bx(.5, .35, .35, M('#6a4a3a'), 1.2, 0, .7), bx(.08, .08, .37, M('#e0d8c8'), 1.2, .18, .7)]
    return ps, []

@piece('VG_hitch_rail', K, '4 x 1.2 rail', ['static'], 'Hitching rail with a water trough and a fork of old hay, for mules and cart horses.')
def _(): return [bx(.14, 1.2, .14, timD, x) for x in (-1.9, 1.9)] + [bx(4, .1, .1, tim, 0, 1.05), bx(2.4, .5, .6, timD, .3, 0, .7), bx(2.2, .04, .45, water, .3, .42, .7), P(ellipsoid(.6, .25, .4, 3, 6), hayD, (-1.2, .1, .6))], []

@piece('VG_toll_bar', K, '6 x 2 road bar', ['bar (down)', 'raised'], 'The wall road\'s toll bar: two posts, a counterweighted pole across the road, a stool and a coin box for the gate watch.')
def _():
    ps = [bx(.3, 1.3, .3, timD, -3), bx(.3, 1.3, .3, timD, 3), cyl(.35, .4, stoneD, -3.6, 0, n=6), bx(.4, .45, .4, tim, -2.6, 0, 1), bx(.3, .25, .25, iron, -3, 1.3, .35)]
    return ps, [Node('bar', parts=[bx(6.6, .14, .14, tim, -.1, 1.25), bx(.8, .14, .16, M('#8a3a2a'), 1.5, 1.25), bx(.8, .14, .16, M('#8a3a2a'), -.5, 1.25), cyl(.25, .5, stoneD, -3.6, 1.0, n=6, rz=-90)]),
                Node('raised', parts=[P(box(.14, 6.6, .14), tim, (-3 + .2, 1.25 + 3.2, 0), rz=-4), bx(.16, .8, .14, M('#8a3a2a'), -2.65, 4.7)])]

@piece('VG_wall_shanty', K, '3.6 x 2.6 lean-to', ['static'], 'A shanty leaning on the outer wall: odd planks, a door made of a cart tailboard, a tarp roof weighted with stones, a stovepipe. The people who could not get in.')
def _():
    rr = random.Random(5); ps = [P(box(3.6, .1, 2.6), P_ROOF, (0, 2.1, 0), rx=-14), bx(3.6, 2.1, .08, rag2, 0, 0, -1.25)]
    ps += [bx(.4 + rr.random() * .3, 1.4 + rr.random() * .5, .06, [tim, timD, timL][k % 3], -1.6 + .5 * k, 0, 1.15, rz=rr.uniform(-4, 4)) for k in range(7) if k != 3]
    ps += [bx(.8, 1.6, .06, timL, -.1, 0, 1.2), cyl(.07, 1.2, iron, 1.3, 2.0, 0)] + [rock(.12, stoneD, x, 2.3, z, 30 + k) for k, (x, z) in enumerate(((-1.2, .2), (.4, -.5), (1.1, .6)))]
    return ps, []
P_ROOF = M('#6a6450')

@piece('VG_notice_post', K, '1.2 x 2.4 post', ['static'], 'A road notice post: bounty papers, a trader\'s price slate, a torn Cult tithe notice with the gold disc scratched out.')
def _(): return [bx(.16, 2.4, .16, timD), bx(1.1, .8, .06, tim, 0, 1.4, .1)] + [bx(.3, .38, .01, M('#d8ccb0'), -.3 + .3 * k, 1.5 + .1 * (k % 2), .14, rz=(k - 1) * 4) for k in range(3)] + [bx(.28, .3, .01, robeD, .32, 1.55, .15, rz=8), P(prism(10, .07, .07, .01), moonG, (.32, 1.58, .16), rx=90), bx(.18, .03, .012, char, .32, 1.58, .17, rz=40)], []

# ======================= the Rabbit Folk warren (made in desperation; dug in, watched, short of everything) =======================
@piece('VG_rf_burrow', K, '5 x 2.4 mound', ['shut', 'open'], 'A warren burrow: a turf mound over a timber-shored mouth, patched hides for a door, a stone sill worn by feet. Small and low, built to be missed.')
def _():
    ps = [P(ellipsoid(2.5, 1.6, 2.2, 4, 9), earth, (0, 0, -.6)), P(ellipsoid(2.6, .5, 2.3, 3, 9), grassVD, (0, 1.15, -.7)), bx(1.6, .2, .6, stoneD, 0, 0, 1.55)]
    ps += [bx(.18, 1.5, .18, timD, x, 0, 1.4) for x in (-.65, .65)] + [bx(1.6, .2, .22, timD, 0, 1.45, 1.4), bx(1.1, 1.4, .05, blk, 0, .05, 1.3)]
    return ps, [Node('leaf', parts=[bx(.55, 1.35, .04, hide, -.27, .08, 1.5, rz=2), bx(.55, 1.3, .04, hideD, .28, .1, 1.5, rz=-3), bx(.12, .14, .05, rag1, 0, .8, 1.53)]),
                Node('open', parts=[bx(.3, 1.35, .05, hide, -.72, .08, 1.65, ry=60), bx(.3, 1.3, .05, hideD, .72, .1, 1.65, ry=-60)])]

@piece('VG_rf_lean_to', K, '3.4 x 2.2 lean-to', ['static'], 'A warren lean-to of salvage: a door with no house, a cart side, a sheet of rusted iron, hides stitched over the gaps. Nothing matches.')
def _():
    return [bx(1.0, 2.0, .06, timL, -1.1, 0, -.8, rz=-6), bx(1.2, 1.6, .06, tim, 0, 0, -.9, rz=3), bx(1.0, 1.8, .06, rust, 1.1, 0, -.85, rz=-2),
            P(box(3.4, .06, 2.2), hide, (0, 1.7, -.1), rx=-18), bx(1.1, .02, .9, hideD, -.9, 1.82, -.3, rx=-18), bx(.6, .02, .6, rag1, .9, 1.78, .2, rx=-18),
            bx(.1, 1.4, .1, timD, -1.6, 0, .9), bx(.1, 1.4, .1, timD, 1.6, 0, .9), bx(1.6, .12, .8, hideD, -.5, 0, -.2), bx(.5, .3, .4, scrap, 1.0, 0, -.3)], []

@piece('VG_rf_stake_ring', K, '8 m arc', ['static'], 'A ring of sharpened stakes facing out, rags tied to every third one, an old cart wheel wired across the gap. They do not trust anyone who walks up the road.')
def _():
    ps = []
    for k, a in enumerate(np.linspace(-1.2, 1.2, 15)):
        x, z = math.sin(a) * 4, math.cos(a) * 4 - 4; ps.append(P(seg((x, 0, z), (x + math.sin(a) * .7, 1.5 + .2 * (k % 2), z + math.cos(a) * .7), .08, .0), timD))
        if k % 3 == 0: ps.append(bx(.08, .3, .02, rag1 if k % 2 else rag2, x + math.sin(a) * .45, .9, z + math.cos(a) * .45, ry=math.degrees(a)))
    ps += [cyl(.6, .08, timD, -.1, .6, .05, n=12, rx=90)]
    return ps, []

@piece('VG_rf_watch_pole', K, '1.6 x 7 pole', ['static', 'ringing (alarm)'], 'A watch pole: a lashed tree trunk, foot pegs, a small slatted perch, and a string of scrap (pot lids, bolts, a cracked bell) to rattle when someone comes.')
def _():
    ps = [cyl(.16, 7, timD, n=7, r1=.11), bx(1.4, .08, 1.4, tim, 0, 5.6), bx(1.4, .6, .05, timL, 0, 5.7, .68), bx(.05, .6, 1.4, timL, .68, 5.7)] + [bx(.4, .05, .06, timL, 0, .8 + .5 * k, 0, ry=90 * (k % 2)) for k in range(9)]
    chimes = [P(prism(8, .12, .12, .02), scrap, (-.7, 4.8 - .25 * k, .3 + .1 * k), rx=80) for k in range(4)] + [P(seg((-.7, 5.6, .3), (-.7, 3.9, .6), .008), rope_)]
    return ps + chimes, [Node('rings', parts=[P(prism(8, .2 + .1 * k, .2 + .1 * k, .01), M('#d8d0b8', emit='#a89878'), (-.7, 4.4, .45), rx=80) for k in range(3)])]
rope_ = M('#8a7a5a')

@piece('VG_rf_roots_rack', K, '2.4 x 1.8 rack', ['static'], 'A drying rack meant for a winter\'s food, holding a few thin roots and one strip of something. Most of the pegs are empty.')
def _(): return [bx(.1, 1.8, .1, timD, x) for x in (-1.1, 1.1)] + [bx(2.4, .07, .07, tim, 0, y) for y in (1.7, 1.2)] + [P(seg((x, 1.7, 0), (x + .03, 1.25, .05), .03, .01), root) for x in (-.8, -.6, .2)] + [bx(.12, .5, .02, hideD, .8, 1.15, 0)] + [bx(.02, .1, .02, timD, x, 1.6, 0) for x in np.linspace(-1, 1, 9)], []

@piece('VG_rf_garden', K, '3 x 2 plot', ['bare', 'grown (after the garden gift)'], 'A warren garden boxed with scrap boards: thin soil, a few stunted sprouts (bare). After the player\'s garden gift (sq.rabbit_garden) it is full and green (grown).')
def _():
    ps = [bx(3, .25, 2, earthD), bx(3.1, .3, .08, timL, 0, 0, 1.02), bx(3.1, .3, .08, rust, 0, 0, -1.02), bx(.08, .3, 2, tim, 1.52), bx(.08, .3, 2, scrap, -1.52)] + [bx(2.8, .04, .1, earth, 0, .24, z) for z in (-.6, 0, .6)]
    bare = [P(prism(4, .06, 0, .18), sprout, (x, .26, z)) for x, z in ((-1, -.6), (.4, 0), (1.1, .6), (-.3, .6))]
    grown = [P(ellipsoid(.22, .18, .22, 3, 6), sproutL if k % 2 else sprout, (-1.15 + .38 * (k % 7), .34, -.6 + .6 * (k // 7))) for k in range(21)] + [P(ellipsoid(.06, .06, .06, 2, 5), M('#b84a3a'), (-.8 + .5 * k, .5, 0)) for k in range(4)]
    return ps, [Node('bare', parts=bare), Node('grown', parts=grown)]

@piece('VG_rf_ration_pot', K, '2.4 across', ['lit', 'cold'], 'The warren\'s one cook-pot: dented, on a small fire of scavenged sticks, with too many empty bowls stacked beside it.')
def _(): return [cyl(.45, .55, scrap, 0, .3, n=10, r1=.5), cyl(.42, .03, M('#5a4a30'), 0, .8, n=10), bx(.9, .06, .06, iron, 0, 1.1)] + [P(seg((0, 1.1, 0), (s * .44, .85, 0), .015), iron) for s in (-1, 1)] + [rock(.12, stoneD, math.cos(a) * .55, 0, math.sin(a) * .55, 40 + k) for k, a in enumerate(np.linspace(0, 6.28, 7)[:-1])] + [cyl(.16, .07, M('#6a5a46'), .9, .07 * k, .4, n=8, r1=.12) for k in range(6)] + [cyl(.16, .07, M('#6a5a46'), -.9, .07 * k, -.3, n=8, r1=.12) for k in range(4)], [Node('flame', parts=[P(prism(5, .2, 0, .35), fireM, (0, .02, 0)), P(prism(5, .1, 0, .25), fireL, (0, .04, 0))])]

@piece('VG_rf_cairns', K, '4 x 3 plot', ['static'], 'Small cairns in a row at the warren\'s edge, a strip of cloth tucked in each. More of them than there should be.')
def _():
    ps = []
    for k in range(7):
        x, z = -1.8 + .6 * k, (k % 2) * .9 - .4
        ps += [rock(.22 - .04 * j, stoneD if j % 2 else stone, x, .22 * j, z, 60 + 4 * k + j, .6) for j in range(3)] + [bx(.05, .25, .02, rag1 if k % 2 else rag2, x + .08, .4, z + .12, rz=10)]
    return ps, []

@piece('VG_rf_scrap_heap', K, '3 x 1.5 heap', ['static'], 'What the warren drags in from the road: a broken wheel, pot lids, a split barrel, rope, a Cult helm with the disc pried off.')
def _(): return [P(ellipsoid(1.4, .6, .9, 3, 7), earthD, (0, 0, 0)), P(prism(12, .55, .55, .08), timD, (-.6, .45, .1), rx=30), bx(.5, .6, .5, tim, .7, .2, -.1, rz=20), P(prism(8, .25, .25, .02), scrap, (.2, .7, .4), rx=60), P(ellipsoid(.22, .18, .25, 3, 6), blk, (-.1, .75, -.3)), bx(.8, .05, .05, rust, .3, .62, .3, ry=40)], []

# ======================= wagons and wrecks =======================
@piece('VG_wagon', K, '2 x 4.2 wagon', ['whole', 'burning', 'burnt', 'smouldering'], 'A covered trade wagon on the road: plank bed, canvas on hoops, iron-hubbed wheels. Burns: flames, then a charred bed and ribs.')
def _(): return burnable(wagon_parts(), wagon_burnt(), [(0, 1.0, -.8), (0, 1.0, .9)], [(0, 2.5, 0)])

@piece('VG_wagon_wreck', K, '4 x 4 wreck', ['static', 'smouldering'], 'A wagon on its side, a wheel off, canvas torn open, crates split across the road. Long gouges in the boards: something big hit it.')
def _():
    ps = xf(wagon_parts(cov=False), rz=78, at=(.4, .1, 0))
    ps += [P(extrude([(math.cos(a) * .9, math.sin(a) * 1.0) for a in np.linspace(0, math.pi * .7, 7)] + [(0, 0)], 2.4), canvasD, (1.6, .2, .3), rz=78)]
    ps += [cyl(.62, .1, timD, -1.8, .05, 1.4, n=12)] + crate(.6, -1.2, 0, -1.6, 25) + [bx(.6, .5, .05, timL, -1.9, 0, -.8, ry=50, rz=70), bx(.06, .02, 1.4, blk, -.2, 1.2, .2, rx=8), bx(.06, .02, 1.2, blk, -.2, 1.0, .5, rx=8)]
    return ps, [Node('smoke', parts=puffs(.3, 1.5, 0, .8))]

@piece('VG_cart_axle', K, '1.8 x 3 cart', ['set (axle snapped)', 'fixed'], 'A two-wheeled trader\'s cart nose-down in the road: the axle snapped, one wheel flat on the ground, the load slid forward (caravan_axle). Fixed: level on both wheels.')
def _():
    def cart():
        return [bx(1.5, .12, 2.2, tim, 0, .8), bx(.07, .4, 2.2, timL, -.72, .92), bx(.07, .4, 2.2, timL, .72, .92), bx(.08, .08, 1.8, timD, -.35, .8, 1.9), bx(.08, .08, 1.8, timD, .35, .8, 1.9)] + [sackP(-.3, .92, -.4), sackP(.3, .92, .1, 40)] + crate(.5, 0, .92, .7)
    broke = xf(cart(), rx=16, at=(0, -.25, 0)) + [cyl(.6, .1, timD, .85, .6, -.1, n=12, rz=-90), P(prism(12, .6, .6, .1), timD, (-1.1, 0, .2)), bx(.1, .1, .9, timD, -.4, .1, .6, ry=30), sackP(.3, 0, 1.6, 10)]
    fixed = cart() + wheel(.6, .85, .6, -.1) + wheel(.6, -.85, .6, -.1) + [bx(1.9, .1, .1, timL, 0, .6, -.1)]
    return [], [Node('set', parts=broke), Node('fixed', parts=fixed)]

@piece('VG_spilled_cargo', K, '4 x 3 scatter', ['static'], 'Cargo across the road after a hit: split sacks with grain fanned out, a cloth bolt unrolled in the dirt, a staved-in barrel, a lost boot.')
def _(): return [sackP(-1.2, 0, -.6, 30), P(prism(9, .8, .8, .02), M('#c8b078'), (-.7, 0, -.4)), bx(2.2, .02, .6, cloth_b, .6, 0, .5, ry=-15), cyl(.18, .5, cloth_b, -.6, .18, .55, n=8, rx=90, ry=-15), cyl(.35, .9, timD, 1.4, .35, -.6, n=8, rz=90), bx(.4, .05, .3, timL, .9, 0, -1.1, ry=30), bx(.25, .3, .12, M('#3a2e26'), -1.8, 0, .9)], []

@piece('VG_hay_wagon', K, '2 x 4 hay wagon', ['whole', 'burning', 'burnt', 'smouldering'], 'A flat farm wagon heaped with hay (storm_fire: lightning finds it). Burns fast and hot.')
def _():
    w = wagon_parts(cov=False) + [P(ellipsoid(.95, .9, 1.9, 4, 8), hay, (0, 1.25, 0)), P(ellipsoid(.8, .5, 1.6, 3, 8), hayD, (0, 1.9, 0))]
    return burnable(w, wagon_burnt() + [P(ellipsoid(.8, .2, 1.4, 3, 8), ashM, (0, .55, 0))], [(0, 1.6, -1), (0, 1.8, 0), (0, 1.6, 1)], [(0, 3, 0)], 1.2)

@piece('VG_wood_cart', K, '2 x 3.4 cart', ['static'], 'A woodcutters\' cart stacked with split logs, an axe left in a stump beside it (migration_bear_wake).')
def _(): return wagon_parts(cov=False) + [cyl(.16, 3.2, M('#6a5038' if k % 2 else '#7a5e42'), -.6 + .3 * (k % 5), 1.12 + .3 * (k // 5), -1.6, n=7, rx=90) for k in range(10)] + [cyl(.4, .5, timD, 1.8, 0, 1.2, n=9), bx(.05, .7, .05, timL, 1.8, .5, 1.2, rz=30), bx(.25, .12, .03, iron, 2.0, .95, 1.2, rz=30)], []

@piece('VG_tow_barge', K, '2.6 x 9 barge', ['static'], 'A flat river barge on a tow rope, its deck stacked with sacks, and a towpath post on the bank (caravan_towpath). Water is painted, no mesh.')
def _():
    ps = [bx(2.6, .8, 9, timD, 0, -.5), bx(2.4, .08, 8.6, tim, 0, .3), bx(2.7, .14, .2, timL, 0, .3, 4.5), bx(2.7, .14, .2, timL, 0, .3, -4.5)] + [sackP(-.6 + .6 * (k % 3), .38, -2 + .8 * (k // 3), 20 * k) for k in range(9)]
    ps += [bx(.2, 1.5, .2, timD, 0, .3, 3.8), bx(.3, 1.4, .3, timD, 5, 0, 5), P(seg((0, 1.7, 3.8), (5, 1.3, 5), .02), rope_), bx(3, .1, 9.4, water, 0, -.15, 0)]
    return ps, []

@piece('VG_sledge_over', K, '1.4 x 3 sledge', ['static'], 'A goods sledge tipped over in the snow, its runners in the air, bundles spilled into a drift (snow_stranded).')
def _():
    sl = [bx(1.3, .1, 2.8, tim, 0, .4), bx(.08, .14, 3.0, timD, -.6, .2), bx(.08, .14, 3.0, timD, .6, .2)] + [bx(.08, .35, .08, timD, s * .6, .05, z) for s in (-1, 1) for z in (-1, 0, 1)] + [bx(.1, .3, .4, timD, s * .6, .3, 1.55, rx=-40) for s in (-1, 1)]
    return xf(sl, rz=100, at=(.4, .2, 0)) + [sackP(-1.0, 0, -.6, 10, canvasD), sackP(-1.3, 0, .4, 50, sack), P(ellipsoid(1.6, .35, 1.8, 3, 8), snowM, (-.2, 0, 0)), P(ellipsoid(.7, .25, .9, 3, 7), snowS, (-1.6, 0, .5))], []

# ======================= burnt settlements (the raid cycle) =======================
def farmhouse_whole():
    return [bx(6, 3, 5, plaster), bx(6.1, .4, 5.1, stoneD)] + [bx(.2, 3, .2, timD, x, 0, z) for x in (-3, 3) for z in (-2.5, 2.5)] + [bx(6, .2, .2, timD, 0, 1.6, s * 2.52) for s in (-1, 1)] + [
        P(extrude([(-3.6, 0), (3.6, 0), (0, 2.6)], 5.8), thatch, (0, 3, 0)), P(extrude([(-3.65, 0), (-3.4, 0), (0, 2.45), (0, 2.65)], 5.9), thatchD, (0, 3, 0)), bx(1.1, 2, .1, timD, .5, 0, 2.55), bx(.8, .7, .06, M('#2a2a2a'), -1.8, 1.4, 2.53), cyl(.35, 1.6, stoneD, 2.3, 4.3, -1, n=6)]
def farmhouse_burnt():
    return [bx(6.1, .4, 5.1, stoneD), bx(6, 1.2, .2, charL, 0, .2, -2.4), bx(.2, 1.6, 5, charL, -2.9, .2), bx(2.6, .9, .2, char, 1.6, .2, 2.4), bx(.2, .7, 2, char, 2.9, .2, -1)] + [
        P(seg((x, 0, z), (x + .1, h, z), .1, .08), char) for x, z, h in ((-3, -2.5, 3), (3, -2.5, 1.8), (-3, 2.5, 2.4))] + [P(seg((-3, 2.9, -2.5), (1.5, 2.2, -2.4), .09), char), cyl(.35, 3.6, stoneD, 2.3, .4, -1, n=6), P(prism(10, 2.4, 2.2, .12), ashM, (0, .35, 0)), P(seg((-1, .4, -1), (1.8, 1.6, .8), .1), char), P(seg((.5, .4, 1), (-1.6, 1.2, -1.4), .1), charL)]

@piece('VG_farmhouse', K, '6 x 5 x 5.6 house', ['whole', 'burning', 'burnt', 'smouldering', 'rebuilding'], 'A Reach farmhouse: whitewashed walls, timber frame, deep thatch, a stone chimney. Burnt: walls down to the sill, two charred posts, a fallen beam, ash. Rebuilding: the burnt shell with new scaffold poles and fresh planks.')
def _():
    parts, kids = burnable(farmhouse_whole(), farmhouse_burnt(), [(-1.5, 3.2, 0), (1.5, 3.6, .5), (0, 1, 2.5)], [(0, 5.5, 0)], 1.6)
    scaf = [bx(.12, 4.2, .12, timL, x, 0, z) for x in (-3.3, 0, 3.3) for z in (-2.8, 2.8)] + [bx(6.8, .1, .1, timL, 0, y, s * 2.8) for y in (1.5, 3) for s in (-1, 1)] + [bx(2.4, .4, .9, timL, -1.5, .2, 3.4)] + [bx(.25, 1.6, .06, timL, -2.2 + .3 * k, .2, -2.3) for k in range(6)]
    return parts, kids + [Node('scaffold', parts=scaf)]

@piece('VG_farm_fence', K, '6 m fence', ['whole', 'burning', 'burnt'], 'A post-and-rail farm fence. Burnt: blackened stubs, one rail on the ground.')
def _(): return burnable(rail_fence(6), [bx(.12, .5, .12, char, x) for x in (-3, -1, 1, 3)] + [bx(2, .08, .06, char, -1.5, .05, .3, ry=10)], [(-2, .5, 0), (1.5, .5, 0)], [(0, 1.5, 0)], .6)

@piece('VG_well', K, '2 x 3 well', ['static'], 'A stone farm well with a winch, a bucket and a little shingle roof. Survives the fires.')
def _(): return [cyl(.85, .9, stone, n=10, r1=.85), cyl(.62, .05, water, 0, .7, n=10), bx(.12, 2.2, .12, timD, -.85), bx(.12, 2.2, .12, timD, .85), cyl(.12, 1.7, timL, -.85, 1.6, n=8, rz=-90), P(extrude([(-1.1, 0), (1.1, 0), (0, .7)], 1.4), P_ROOF, (0, 2.2, 0)), cyl(.18, .3, timD, 0, 1.0, n=8), P(seg((0, 1.3, 0), (0, 1.6, 0), .01), rope_)], []

@piece('VG_ruin_heap', K, '4 x 3 heap', ['smouldering', 'cold'], 'What is left of a shed: a heap of black timbers and thatch ash, embers still showing in the first days.')
def _(): return [P(ellipsoid(1.8, .5, 1.4, 3, 8), ashM), P(seg((-1.5, .1, -.6), (1.4, .9, .4), .1), char), P(seg((-.8, .1, 1), (.6, .7, -1), .09), charL), P(seg((1.2, .1, -1), (-.2, 1.2, .2), .1), char)], [Node('smoke', parts=puffs(0, 1, 0, .7) + [P(ellipsoid(.06, .03, .06, 2, 5), ember, (x, .5, z)) for x, z in ((-.5, .2), (.4, -.3), (.1, .6), (.8, .4))])]

# ======================= refugees =======================
@piece('VG_refugee_tent', K, '2.6 x 1.5 shelter', ['static'], 'A shelter of a sheet over a rope between two poles, pegged with stones, a bedroll and a bundle under it. Not built to last.')
def _(): return [bx(.08, 1.4, .08, timD, x) for x in (-1.2, 1.2)] + [P(seg((-1.2, 1.4, 0), (1.2, 1.4, 0), .015), rope_)] + [P(box(2.4, .03, 1.5), canvasD, (0, .78, s * .62), rx=s * 58) for s in (-1, 1)] + [rock(.12, stoneD, x, 0, s * 1.15, 70 + k) for k, (x, s) in enumerate(((-1, -1), (1, -1), (-1, 1), (1, 1)))] + [cyl(.18, 1.5, cloth_g, -.2, .18, -.2, n=8, rz=90), P(ellipsoid(.3, .25, .25, 3, 6), rag1, (.6, 0, .1))], []

@piece('VG_handcart', K, '1.2 x 2.6 handcart', ['static'], 'A two-wheeled handcart piled with a life: bundles, a chair upside down, a pot, a rolled mattress, a child\'s wooden horse.')
def _(): return [bx(1.1, .1, 1.5, tim, 0, .55), bx(.06, .3, 1.5, timL, -.53, .6), bx(.06, .3, 1.5, timL, .53, .6)] + wheel(.5, .65, .5, 0) + wheel(.5, -.65, .5, 0) + [bx(.06, .06, 1.2, timD, s * .45, .6, 1.25, rx=-10) for s in (-1, 1)] + [
    P(ellipsoid(.4, .3, .35, 3, 6), rag1, (-.2, .85, -.3)), P(ellipsoid(.35, .28, .3, 3, 6), rag2, (.25, .85, .3)), cyl(.25, .9, cloth_r, 0, 1.2, -.2, n=8, rz=90), bx(.4, .04, .4, timL, .1, 1.5, .3), bx(.04, .4, .04, timL, -.08, 1.1, .12),
    bx(.04, .4, .04, timL, .28, 1.1, .48), cyl(.15, .2, scrap, -.3, 1.2, .45, n=8), bx(.3, .14, .08, M('#8a6a48'), .35, 1.3, -.4)], []

@piece('VG_bedrolls', K, '3 x 3 spread', ['static'], 'Bedrolls round a cold fire, shoes set out to dry, a cup each. Where a family slept by the road.')
def _(): return [P(prism(9, .5, .45, .04), ashM)] + [bx(.7, .12, 1.8, [cloth_g, rag1, cloth_b, rag2][k], math.cos(a) * 1.3, 0, math.sin(a) * 1.3, ry=-math.degrees(a) + 90) for k, a in enumerate((.3, 1.8, 3.4, 4.8))] + [bx(.12, .1, .26, M('#3a2e26'), .4 + .15 * k, 0, -.8) for k in range(3)] + [cyl(.06, .1, scrap, -.6 + .3 * k, 0, .7, n=6) for k in range(3)], []

# ======================= the Cult on the roads =======================
@piece('VG_cult_banner', K, '1.4 x 5 banner', ['static'], 'A Cult road banner: an iron-shod pole, a dark violet cloth hanging from a crossbar, ragged at the foot, the pale gold disc of the false moon on it. Nobody says what it is.')
def _(): return [cyl(.07, 5, blk, n=6), P(prism(6, .1, 0, .3), iron, (0, 5, 0)), bx(1.4, .07, .07, blk, 0, 4.6), bx(1.2, 2.6, .03, robe, 0, 2.0), bx(1.2, .5, .03, robeD, 0, 1.5)] + [P(prism(3, .2, 0, .5), robeD, (-.45 + .3 * k, 1.5, 0), rz=180) for k in range(4)] + [P(prism(16, .36, .36, .02), moonG, (0, 3.4, .02), rx=90)], []

@piece('VG_prisoner_cart', K, '2 x 4.2 cage cart', ['chained', 'open (freed)'], 'The Cult\'s prisoner cart: a cage of black iron bars on a heavy bed, chains run through floor rings, a dark violet hood over the driver\'s bench, the gold disc on the tailboard.')
def _():
    ps = wagon_parts(bed=timD, side=timD, wheelM=M('#2e2a26'), cov=False)
    ps += [bx(.05, 1.6, .05, blk, s * .8, 1.0, z) for s in (-1, 1) for z in np.linspace(-1.6, 1.6, 9)] + [bx(.05, 1.6, .05, blk, x, 1.0, -1.7) for x in np.linspace(-.6, .6, 5)]
    ps += [bx(1.7, .1, 3.5, blk, 0, 2.6), bx(1.7, .5, .5, robeD, 0, 1.1, 2.3), P(prism(16, .2, .2, .02), moonG, (0, 1.35, 1.78), rx=90)]
    ch = [P(seg((-.6, 1.05, z), (0, 1.5, z + .1), .025), iron) for z in (-1.2, -.2, .8)] + [P(prism(8, .08, .08, .03), ironL, (-.6, 1.06, z)) for z in (-1.2, -.2, .8)]
    door = [bx(.05, 1.6, .05, blk, x, 1.0, 1.7) for x in np.linspace(-.6, .6, 5)] + [bx(1.3, .06, .06, blk, 0, 1.8, 1.7), bx(.15, .2, .1, iron, .45, 1.5, 1.75)]
    opened = [bx(.05, 1.6, .05, blk, -.75 + .3 * k * .2, 1.0, 1.75 + .3 * k) for k in range(5)] + [bx(.06, .06, 1.3, blk, -.7, 1.8, 2.35)]
    return ps, [Node('chain', parts=ch), Node('leaf', parts=door), Node('open', parts=opened)]

@piece('VG_cult_roadblock', K, '6 x 2 barricade', ['lit', 'unlit'], 'A Cult roadblock: two spiked timber frames (black iron points), a brazier, a tithe post with the disc nailed on. The road tithe is taken here.')
def _():
    ps = []
    for x0 in (-1.8, 1.8):
        ps += [cyl(.1, 2.8, timD, x0 - 1.4, .5, 0, n=6, rz=-90)] + [P(seg((x0 + dx, .5 - .8, -.8), (x0 + dx, .5 + .8, .8), .05, .02), blk) for dx in (-1, 0, 1)] + [P(seg((x0 + dx, .5 - .8, .8), (x0 + dx, .5 + .8, -.8), .05, .02), blk) for dx in (-.5, .5)]
    ps += [cyl(.3, .5, iron, 0, .8, 1.2, n=8, r1=.42), P(seg((0, 0, 1.2), (0, .8, 1.2), .05), iron), bx(.16, 2.4, .16, timD, 0, 0, -1.2), P(prism(16, .3, .3, .02), moonG, (0, 1.9, -1.1), rx=90)]
    return ps, [Node('flame', parts=[P(prism(5, .32, 0, .7), fireM, (0, 1.3, 1.2)), P(prism(5, .16, 0, .45), fireL, (0, 1.32, 1.2))])]

@piece('VG_tithe_chest', K, '1 x 0.8 chest', ['static'], 'An iron-bound tithe chest, lid up, coins and rings in it, a tally board chalked with what each wagon "owed".')
def _(): return [bx(1, .55, .6, timD), bx(1.04, .06, .64, iron, 0, .25), P(box(1, .08, .6), timD, (0, .82, -.32), rx=-75), cyl(.35, .08, moonG, 0, .5, 0, n=10)] + [P(prism(8, .05, .05, .01), moonG, (.6 + .1 * k, 0, .3 - .1 * k)) for k in range(4)] + [bx(.05, .9, .05, timD, -.8), bx(.5, .4, .03, slateM, -.8, .6, .03)] + [bx(.03, .1, .01, M('#d8d0c0'), -.95 + .07 * k, .7, .05) for k in range(5)], []

@piece('VG_herald_bell', K, '1.6 x 3.2 carry frame', ['still', 'ringing'], 'The heralds\' bell: a cracked iron bell hung in a carry frame with shoulder poles, a dark violet streamer and the gold disc (cult_heralds).')
def _(): return [P(seg((-.7, 0, s * .5), (-.4, 3, s * .1), .05), blk) for s in (-1, 1)] + [P(seg((.7, 0, s * .5), (.4, 3, s * .1), .05), blk) for s in (-1, 1)] + [bx(1.0, .1, .1, blk, 0, 3), cyl(.32, .55, iron, 0, 2.3, n=10, r1=.15), bx(.02, .3, .02, M('#5a5a60'), .2, 2.4, .25), bx(.15, 1.2, .02, robe, -.4, 1.7, .12), P(prism(12, .14, .14, .02), moonG, (0, 2.6, .17), rx=90)] + [bx(3, .08, .08, timD, 0, 1.0, s * .55) for s in (-1, 1)], [Node('rings', parts=[P(prism(10, .45 + .15 * k, .45 + .15 * k, .01), M('#e0d8b8', emit='#b0a070'), (0, 2.5, 0)) for k in range(3)])]

@piece('VG_patrol_gear', K, '2.5 x 2 scatter', ['static'], 'What a Cult patrol leaves on the road: a dropped hood, saddlebags, a shuttered lantern, a signal horn, a tithe ledger, a broken iron-shod spear.')
def _(): return [P(ellipsoid(.3, .12, .35, 3, 6), robeD, (-.6, 0, .3)), bx(.6, .3, .25, M('#3e2e26'), .5, 0, .4), bx(.6, .3, .25, M('#3e2e26'), .5, 0, -.1), bx(.22, .3, .22, blk, -.2, 0, -.5), P(seg((.9, .08, -.8), (1.4, .1, -.4), .05, .1), M('#8a7a5a')), P(seg((-1.2, .04, -.9), (.2, .04, -1.0), .03), timD), P(prism(4, .05, 0, .3), iron, (.2, .04, -1.0), rz=-90), bx(.25, .05, .3, robe, -1, 0, .9, ry=20)], []

# ======================= small road scenes =======================
@piece('VG_road', K, '8 x 6 road strip', ['dry'], 'A Verge road strip: packed dirt, two wheel ruts, grass verges (the road runs along X).')
def _(): return [bx(8, .1, 6, grassV, 0, -.1), bx(8, .03, 3.6, road, 0, 0), bx(8, .015, .3, roadD, 0, .03, -.7), bx(8, .015, .3, roadD, 0, .03, .7)], []

@piece('VG_milestone', K, '0.8 x 1.3 stone', ['static'], 'A road milestone: a squat carved stone, its numbers half worn, lichen on the shoulder (fog_lost: the boy is found sitting on it).')
def _(): return [bx(.6, 1.0, .35, stone), P(prism(10, .3, .3, .35), stone, (0, 1.0, -.175), rx=90), bx(.4, .06, .02, stoneD, 0, .7, .18), bx(.3, .06, .02, stoneD, 0, .5, .18), bx(.35, .2, .36, M('#7a8a5a'), .15, 1.0, 0)], []

@piece('VG_ford', K, '8 x 6 ford', ['low', 'flood (high water)'], 'A shallow ford with stepping stones and a churned bank on each side (flooded_ford). Flood: brown water over the stones, foam on the line.')
def _(): return [bx(8, .1, 6, earth, 0, -.4), bx(8, .05, 3.6, water, 0, -.15)] + [rock(.3, stoneL, -3 + 1 * k, -.2, .3 * math.sin(k), 100 + k, .5) for k in range(7)] + [bx(8, .2, 1.2, grassV, 0, -.2, z) for z in (-2.4, 2.4)], [Node('flood', parts=[bx(8, .05, 4.4, M('#5a5040'), 0, .2), bx(8, .03, .3, M('#c8c0b0'), 0, .26, .8)])]

@piece('VG_herder_yurt', K, '4 across tent', ['static'], 'A herders\' round felt tent with a smoke hole and a door flap, ropes pegged out (migration_rimebacks, the drovers\' camp).')
def _(): return [cyl(2, 1.6, canvas, n=12), P(prism(12, 2.05, .35, 1.1), canvasD, (0, 1.6, 0)), cyl(.35, .2, timD, 0, 2.7, n=8), bx(.9, 1.3, .05, cloth_r, 0, 0, 2.0)] + [P(seg((math.cos(a) * 2, 1.4, math.sin(a) * 2), (math.cos(a) * 3, 0, math.sin(a) * 3), .01), rope_) for a in np.linspace(.5, 6.0, 6)], []

# ======================= assembled places (the road along X; +Z the near verge) =======================
def roadway(n=5, z=0): return [('VG_road', -8 * (n // 2) + 8 * k, z, 0) for k in range(n)]
PLACES = {
    'VG_verge_trade_post': [('VG_outer_wall', x, -12, 0) for x in (-18, -6, 6, 18)] + [('VG_wall_shanty', x, -9.5, 0) for x in (-20, -15.5, 14)] + roadway(6, 2) + [('VG_toll_bar', -4, 2, 0)]
        + [('VG_trade_post', 6, -6, 0), ('VG_trade_scales', 4.5, -2.6, 0), ('VG_cargo_stack', 9.5, -3, 10), ('VG_hitch_rail', 12, 6.5, 180), ('VG_notice_post', -7.5, -1, 0), ('VG_wagon', 2, 8, 90), ('OW_campfire', -12, 7, 0), ('VG_refugee_tent', -15, 8, 20)],
    'VG_rabbit_warren': [('VG_rf_burrow', math.sin(a) * 9, -math.cos(a) * 9, -math.degrees(a)) for a in (-1.0, -.35, .3, .95)] + [('VG_rf_lean_to', -4, 2, 15), ('VG_rf_lean_to', 4.5, 1.5, -20)]
        + [('VG_rf_stake_ring', 0, 8, 0), ('VG_rf_watch_pole', 7, 5, 0), ('VG_rf_roots_rack', -6.5, -1, 70), ('VG_rf_garden', 1, -3, 0), ('VG_rf_ration_pot', 0, 2.5, 0), ('VG_rf_cairns', -10, 4, 60), ('VG_rf_scrap_heap', 9, -2, -40)],
    'VG_farm_settlement': [('VG_farmhouse', -9, -6, 0), ('VG_farmhouse', 4, -9, 12), ('VG_farmhouse', 11, 2, -80), ('VG_well', -1, -1, 0), ('VG_farm_fence', -10, 4, 0), ('VG_farm_fence', -4, 4, 0), ('VG_farm_fence', 2, 6, 20),
                           ('VG_hay_wagon', -3, -9, 80), ('VG_ruin_heap', 3, 3, 0)] + [('RG_reach_haystack', x, z, 0) for x, z in ((-14, 1), (-13, -2))],
    'VG_refugee_camp': [('VG_refugee_tent', math.cos(a) * 6, math.sin(a) * 5, math.degrees(-a) + 90) for a in np.linspace(0, 6.28, 7)[:-1]] + [('OW_campfire', 0, 0, 0), ('VG_bedrolls', 2.5, -1.5, 30), ('VG_handcart', -3, 1.5, 70), ('VG_handcart', 8.5, 2, -20)],
    'VG_caravan_ambush': roadway(5) + [('VG_wagon_wreck', -4, .5, 10), ('VG_wagon', 5, 1, 95), ('VG_spilled_cargo', 0, 1.5, 0), ('VG_spilled_cargo', -9, -1, 140), ('VG_wagon', 12, .2, 88)],
    'VG_caravan_camp': [('VG_wagon', math.cos(a) * 7, math.sin(a) * 7, math.degrees(-a)) for a in np.linspace(0, 6.28, 6)[:-1]] + [('OW_campfire', 0, 0, 0), ('VG_bedrolls', 2, 2, 0), ('VG_cargo_stack', -2.5, -1.5, 40)],
    'VG_cult_checkpoint': roadway(5) + [('VG_cult_roadblock', 0, 0, 0), ('VG_cult_banner', -4.5, -3.5, 0), ('VG_cult_banner', 4.5, -3.5, 0), ('VG_tithe_chest', 2.5, 3.5, -20), ('VG_wagon', -8, .5, 90), ('VG_prisoner_cart', 9, -4.5, 90), ('VG_patrol_gear', -3, 4, 0)],
    'VG_drovers_camp': [('VG_herder_yurt', -5, -3, 0), ('VG_herder_yurt', 4, -5, 0), ('OW_campfire', 0, 1, 0), ('VG_hitch_rail', 5, 3, 0), ('VG_wagon', -8, 4, 30)] + [('RG_reach_grass_tuft', x, z, 0) for x, z in ((8, 8), (11, 4), (12, 9), (-12, 8), (-2, 9))],
    'VG_herders_camp': [('VG_herder_yurt', -4, -3, 0), ('VG_herder_yurt', 4, -4, 0), ('VG_sledge_over', 0, 4, 30), ('OW_campfire', 0, 0, 0)] + [('RG_ice_drift', x, z, 0) for x, z in ((-9, 3), (8, 4))],
    'VG_ford_crossing': [('VG_ford', 0, 0, 0), ('VG_handcart', -2, -4, 10), ('VG_milestone', 3, 4, 0)] + roadway(3, 7) + roadway(3, -7),
    'VG_storm_hay': roadway(4) + [('VG_hay_wagon', -3, 1, 92), ('VG_hay_wagon', 3, .8, 88), ('VG_farm_fence', 0, -4, 0)],
    'VG_towpath': [('VG_tow_barge', 0, 4, 90)] + roadway(3, -2),
    'VG_woodcutters': roadway(3) + [('VG_wood_cart', 0, 1, 90)] + [('RG_reach_oak', x, z, 0) for x, z in ((-8, -8), (7, -9))],
    'VG_refugee_column': roadway(5) + [('VG_handcart', -6, .5, 90), ('VG_handcart', 1, -.5, 85), ('VG_handcart', 8, .3, 92), ('VG_spilled_cargo', 4, 1.4, 0)],
}
LIFT = {}

# the quests thread's road events (data/world/road_events.json) -> the scene set down beside the road; None = nothing to place
ROAD_SCENES = {'caravan_hollowhorns': 'VG_caravan_ambush', 'caravan_tithe': 'VG_cult_checkpoint', 'caravan_thrall_night': 'VG_caravan_camp', 'caravan_towpath': 'VG_towpath',
               'caravan_axle': 'VG_cart_axle', 'migration_rimebacks': 'VG_herders_camp', 'migration_stiltwings': None, 'migration_hollowhorn_herd': None, 'migration_bear_wake': 'VG_woodcutters',
               'cult_patrol': 'VG_patrol_gear', 'cult_prisoners': 'VG_prisoner_cart', 'cult_heralds': 'VG_herald_bell', 'cult_patrol_passing': None, 'storm_fire': 'VG_storm_hay',
               'dry_grassfire': 'VG_drovers_camp', 'fog_ambush': None, 'flooded_ford': 'VG_ford_crossing', 'fog_lost': 'VG_milestone', 'snow_stranded': 'VG_sledge_over',
               'storm_warden_hunt': None, 'refugees_hunted': 'VG_refugee_column'}

def build_place(name):
    lib = {p['id']: p for p in PIECES}; kids = []
    for i, (pid, x, z, yaw) in enumerate(PLACES[name]):
        parts, sub = lib[pid]['fn'](); n = Node(f'{pid}_{i:02d}', (0, 0, 0), parts, sub)
        if yaw: _rot_node(n, rotm(0, yaw, 0))
        n.t = n.t + np.array([x, LIFT.get(pid, 0), z], float); kids.append(n)
    return Node(name, children=kids, extras={'kit': K, 'layout': 'PLACES in verge_models.py', 'note': 'road along X, +Z the near verge'})
