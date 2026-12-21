"""Ramiris Azure Expanse coast v1 (DRAFT, art thread, 2026-12-04): shore, reef, cliffs and the sea-trade towns, for the quests
thread's sea quests (rq_sea_*, q_region_sea, the Reefborn gate). Canon from Claude/story/World_codex_and_map_text_v1_OPTION.md and
Region_questlines_v1_OPTION.md: Saltmouth, the river-mouth port where every boat ties up (its waystone on the harbour wall, its
light); the reef ringing the warm Shallows, Focusing Blooms opening on it at dusk; the Reefborn on their stilt villages; the
Drowned Legion's ships; Maren Shoal's skiff. Grim and worn, salt-stained timber and stone, toon bands, dusk light.
Kit 'region_coast' (the RG_coast_* scatter already covers pines, sea stacks, dune grass, driftwood, tide rocks and kelp).
Pieces AZ_*; assembled places AZ_saltmouth, AZ_reefborn_village, AZ_cliff_cove. Metres, Y up, origin at the floor centre."""
import math, random
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, piece, _rot_node, PIECES

sand, sandW, sandD = M('#b8a27a'), M('#8a7a5e'), M('#9a8a68')
sea, seaL, foam = M('#2a4a5a'), M('#3a6070'), M('#d8dcd4')
cliffA, cliffB, cliffC, cliffD = M('#7a6e5e'), M('#6a5e50'), M('#8a7e6a'), M('#4e463c')
grass, grassD = M('#5a6a4a'), M('#46543a')
tim, timD, timL = M('#5a4e42'), M('#3e352c'), M('#7a6a58')
stoneQ, stoneQD, stoneQL = M('#7a766c'), M('#5a564e'), M('#9a968a')
slate, slateD = M('#3a4048'), M('#2a3036')
tar = M('#2a2622')
sail, sailD = M('#c8bca0'), M('#9a8e74')
rope = M('#8a7a5a')
iron = M('#3a3c44')
coral, coralL, coralD = M('#9a7a6c'), M('#bca898'), M('#5e4a44')   # muted, salt-greyed (grim)
kelp = M('#3a4a2a')
bloom = M('#7ad8c8', emit='#3ab8a8')
lampG = M('#ffd27a', emit='#ffb45a')
fish = M('#9aa4a8')
cloth_blue, cloth_red = M('#3a5468'), M('#6a3a30')
K = 'region_coast'

def plank_deck(w, d, y, m=tim, m2=timD, gap=.04, along='x'):
    n = int(d / .3) if along == 'x' else int(w / .3)
    if along == 'x': return [bx(w, .08, .3 - gap, m if i % 3 else m2, 0, y, -d / 2 + .15 + i * .3) for i in range(n)]
    return [bx(.3 - gap, .08, d, m if i % 3 else m2, -w / 2 + .15 + i * .3, y, 0) for i in range(n)]

# ======================= the shore =======================
@piece('AZ_beach', K, '8 x 8 tile', ['dry'], 'Grey-gold sand sloping to a wet band at the waterline (+Z is seaward); a wrack line of weed.')
def _():
    rnd = random.Random(3)
    return [bx(8, .3, 6, sand, 0, -.3, -1, rx=1.5), bx(8, .3, 2.2, sandW, 0, -.42, 3, rx=3), bx(8, .02, .25, kelp, 0, -.13, 1.8)] + [rock(.12 + rnd.random() * .1, sandD, rnd.uniform(-3.8, 3.8), -.16, rnd.uniform(-4, 1.5), 50 + k) for k in range(8)] + [bx(.4, .02, .05, M('#e8e0d0'), rnd.uniform(-3.5, 3.5), -.13, rnd.uniform(-3, 2), ry=rnd.uniform(0, 180)) for k in range(6)], []

@piece('AZ_shingle', K, '8 x 4 strip', ['dry'], 'A shingle bank of grey pebbles above the sand, where the boats are hauled up.')
def _():
    rnd = random.Random(7)
    return [bx(8, .35, 4, stoneQD, 0, -.25)] + [rock(.1 + rnd.random() * .12, stoneQ if k % 3 else stoneQL, rnd.uniform(-3.9, 3.9), 0, rnd.uniform(-1.9, 1.9), 80 + k, .5) for k in range(60)], []

@piece('AZ_tide_pool', K, '3 across rock pool', ['still'], 'A rock pool left by the tide: a weed ring, a few limpets, still water.')
def _(): return [rock(.5, cliffB, math.cos(a) * 1.3, -.1, math.sin(a) * 1.1, 20 + k, .5) for k, a in enumerate(np.linspace(0, 6.28, 9)[:-1])] + [P(prism(12, 1.1, 1.1, .02), seaL, (0, .05, 0)), P(prism(12, 1.2, 1.2, .03), kelp, (0, .02, 0))], []

@piece('AZ_wreck', K, '10 x 4 hull ribs', ['still'], 'A wreck half sunk in the sand: black ribs, a broken keel, a snapped mast. A Legion ship, or what the Legion left.')
def _():
    ribs = []
    for i in range(9):
        z = -4.5 + i * 1.1; h = 2.6 * math.sin(math.pi * (i + 1) / 10)
        for sx in (-1, 1): ribs.append(bx(.18, h + .5, .2, tar, sx * (1.3 + .25 * math.sin(i)), -.3, z, rz=sx * 18))
    return [bx(.35, .3, 10, tar, 0, -.1, 0, rx=2), bx(.25, 4, .25, timD, .4, -.2, 1, rz=35, rx=10)] + ribs + [bx(2.8, .06, 2, timD, 0, .2, -3.5, rz=8)], []

@piece('AZ_net_rack', K, '4 x 2.2 rack', ['hung'], 'A fish-net drying rack: poles, a cross-rail, nets sagging to the sand, floats of cork.')
def _(): return [bx(.12, 2.2, .12, timD, x) for x in (-1.9, 0, 1.9)] + [bx(4, .08, .08, timD, 0, 2.1)] + [bx(1.8, 1.4, .02, M('#6a6456'), x, .7, .04, rz=s) for x, s in ((-.95, 3), (.95, -4))] + [P(ellipsoid(.07, .05, .07, 2, 5), M('#a88a5a'), (x, 1.9, .06)) for x in np.linspace(-1.7, 1.7, 9)], []

# ======================= the reef =======================
@piece('AZ_reef_shelf', K, '8 x 8 tile, 0.4 under the surface', ['still'], 'The reef flat under the warm Shallows: rough coral plates, sand runnels, kelp tufts. The water is painted over it.')
def _():
    rnd = random.Random(11)
    return [bx(8, .3, 8, coralD, 0, -.7)] + [bx(1 + rnd.random(), .2 + rnd.random() * .2, .8 + rnd.random(), coral if k % 3 else coralL, rnd.uniform(-3.4, 3.4), -.45, rnd.uniform(-3.4, 3.4), ry=rnd.uniform(0, 90)) for k in range(14)] + [shard(.6, .06, kelp, rnd.uniform(-3.8, 3.8), -.45, rnd.uniform(-3.8, 3.8), rx=rnd.uniform(-15, 15)) for k in range(10)], []

@piece('AZ_coral_head', K, '2.4 across, 1.6 tall', ['closed', 'bloom (dusk: Focusing Blooms open)'], 'A coral head on the reef; at dusk its Focusing Blooms open, a soft sea-green glow (child glow).')
def _():
    rnd = random.Random(5)
    body = [P(ellipsoid(1.1, .7, 1, 4, 8), coral, (0, .4, 0))] + [P(prism(6, .12, .06, .6 + .4 * rnd.random()), coralL if k % 2 else coral, (rnd.uniform(-.8, .8), .8, rnd.uniform(-.7, .7)), rx=rnd.uniform(-20, 20), rz=rnd.uniform(-20, 20)) for k in range(12)]
    blooms = [P(ellipsoid(.14, .06, .14, 3, 6), bloom, (math.cos(a) * .7, 1.0 + .1 * math.sin(3 * a), math.sin(a) * .6)) for a in np.linspace(0, 6.28, 8)[:-1]]
    return body, [Node('glow', parts=blooms)]

@piece('AZ_surf_break', K, '12 long foam line', ['breaking'], 'Where the swell breaks on the reef edge: a low ridge of rock under a white foam line.')
def _(): return [bx(12, .4, 1.2, cliffD, 0, -.5)] + [bx(1.6, .12, .5, foam, -5.4 + 1.2 * i, -.02, .3 * math.sin(i * 1.7), ry=10 * math.sin(i)) for i in range(10)], []

@piece('AZ_reef_arch', K, '6 x 4 rock arch', ['still'], 'A sea arch at the reef edge, crusted with coral at the waterline: the way through to the Veils.')
def _(): return [bx(1.4, 4, 1.6, cliffB, -2.3), bx(1.4, 4, 1.6, cliffB, 2.3), bx(6, 1.2, 1.8, cliffA, 0, 3.6), bx(6.2, .5, 1.9, coral, 0, -.2)], []

@piece('AZ_koi_buoy', K, '0.6 x 1.4 channel marker', ['dark', 'lit (Luminous Koi channel)'], 'A Reefborn channel marker: a carved float on a weighted line; lit when the Luminous Koi run the safe channel at night.')
def _(): return [cyl(.25, .8, timL, 0, -.3, n=8, r1=.18), bx(.06, .6, .06, timD, 0, .5), P(ellipsoid(.12, .12, .12, 3, 6), coralL, (0, 1.15, 0))], [Node('glow', parts=[P(ellipsoid(.13, .13, .13, 3, 6), bloom, (0, 1.15, 0))])]

# ======================= the cliffs =======================
def strata(w, h, d, x=0, z=0, seed=1):
    rnd = random.Random(seed); out = []; y = 0; k = 0
    while y < h:
        t = .8 + rnd.random() * 1.4; t = min(t, h - y)
        out.append(bx(w + rnd.uniform(-.2, .2), t, d + rnd.uniform(-.3, .4), [cliffA, cliffB, cliffC][k % 3], x + rnd.uniform(-.1, .1), y, z + rnd.uniform(-.2, .2)))
        y += t; k += 1
    return out

@piece('AZ_cliff_face', K, '8 wide x 14 tall', ['still'], 'A sea cliff in layered strata, its foot in fallen blocks; +Z faces the sea.')
def _(): return strata(8, 14, 3, seed=2) + [bx(8, .3, 3, grass, 0, 14)] + [rock(.6 + .3 * (k % 2), cliffD, -3 + 1.5 * k, 0, 2.2, 90 + k) for k in range(5)], []

@piece('AZ_cliff_corner', K, '4 x 14 corner', ['still'], 'An outside corner of the cliff line.')
def _(): return strata(3.2, 14, 3.2, seed=4) + [bx(3.2, .3, 3.2, grass, 0, 14)], []

@piece('AZ_cliff_top', K, '8 x 8 tile', ['still'], 'The cliff-top turf: sea-pinks, wind-bent grass, a path worn along the edge (+Z).')
def _():
    rnd = random.Random(9)
    return [bx(8, .3, 8, grassD, 0, -.3), bx(8, .02, 1, sandD, 0, 0, 2.6)] + [bx(.05, .3, .05, grass, rnd.uniform(-3.8, 3.8), 0, rnd.uniform(-3.8, 3.8), rz=15) for k in range(40)] + [P(ellipsoid(.06, .04, .06, 2, 5), M('#c88a9a'), (rnd.uniform(-3.8, 3.8), .03, rnd.uniform(-3.8, 3.8))) for k in range(12)], []

@piece('AZ_sea_cave', K, '8 wide x 14 tall with a cave mouth', ['still'], 'A cliff with a sea cave at its foot: smugglers\' landing or a Stormcaller shrine. The mouth is 4 wide, 5 high.')
def _(): return strata(2, 14, 3, -3, seed=6) + strata(2, 14, 3, 3, seed=7) + [bx(4, 9, 3, cliffB, 0, 5), bx(8, .3, 3, grass, 0, 14), bx(4, 5, .2, M('#0c0c10'), 0, 0, -1.2), bx(3.6, .1, 3, sea, 0, -.05, .2)], []

@piece('AZ_cliff_stair', K, '3 wide, climbs 14 over 16', ['still'], 'A stair cut into the cliff from the beach to the top, with a rope rail on iron pins.')
def _(): return [bx(3, .5 + .5 * i, 1, cliffB if i % 2 else cliffA, 0, 0, -8 + i * 1) for i in range(16)] + [bx(.05, .9, .05, iron, 1.4, .5 + .5 * i, -8 + i) for i in range(0, 16, 2)] + [bx(.03, .03, 16.5, rope, 1.4, 1.2 + 3.7, 0, rx=-41)], []

# ======================= Saltmouth, the river-mouth port =======================
@piece('AZ_quay', K, '8 x 4 stone quay', ['still'], 'A dressed-stone quay edge with iron bollards and mooring rings, weed and salt on the waterline course.')
def _(): return [bx(8, 2.4, 4, stoneQ, 0, -1.8), bx(8, .4, 4.2, stoneQD, 0, -2.2), bx(8.1, .3, .3, kelp, 0, -1.9, 2)] + [P(prism(10, .16, .2, .5), iron, (x, .6, 1.6)) for x in (-2.8, 2.8)] + [P(prism(8, .12, .12, .04), iron, (x, .3, 2.06), rx=90) for x in (-1, 1)] + [bx(.9, .02, .9, stoneQL, -3.5 + .95 * i, .6, -1.5) for i in range(8)], []

@piece('AZ_harbour_wall', K, '8 long sea wall, 5 tall', ['still'], 'The harbour wall: battered stone, a walkway with a low parapet on the sea side.')
def _(): return [bx(8, 5, 3, stoneQD), bx(8, .9, .5, stoneQ, 0, 5, 1.25), bx(8, .1, 2.5, stoneQL, 0, 5, -.25)] + [bx(.4, .5, .6, stoneQ, x, 5.9, 1.25) for x in (-3.5, -1.2, 1.2, 3.5)], []

@piece('AZ_waystone', K, '1 x 2.2 stone on the harbour wall', ['quiet', 'touched (glow)'], 'Saltmouth\'s waystone: a sea-worn standing stone worn smooth where sailors touch it before they sail and after they come home.')
def _(): return [cyl(.5, 1.9, stoneQL, n=7, r1=.38), bx(.9, .3, .9, stoneQD), P(ellipsoid(.12, .16, .03, 3, 6), stoneQ, (0, 1.3, .45))], [Node('glow', parts=[P(ellipsoid(.13, .17, .03, 3, 6), M('#a8d8e8', emit='#6ab8d8'), (0, 1.3, .46))])]

@piece('AZ_pier', K, '3 x 12 timber pier', ['still'], 'A timber pier on tarred piles running out over the water, rope rails, a ladder down.')
def _(): return plank_deck(3, 12, .9) + [bx(.3, 3, .3, tar, x, -2, z) for x in (-1.35, 1.35) for z in (-5.5, -2, 1.5, 5)] + [bx(.1, 1, .1, timD, x, .95, z) for x in (-1.4, 1.4) for z in (-5.5, -2, 1.5, 5)] + [bx(.04, .04, 11, rope, x, 1.8, 0) for x in (-1.4, 1.4)] + [bx(.6, 2.6, .05, timD, 1.6, -1.6, 5.6)], []

@piece('AZ_warehouse', K, '10 x 8, 7 tall trade house', ['shut', 'open (doors)'], 'A salt-stained trade warehouse: stone ground floor, timber loft with a hoist beam over the loading door.')
def _():
    out = [bx(10, 3.5, 8, stoneQD), bx(10.2, 2.4, 8.2, tim, 0, 3.5), P(extrude([(-5.4, 0), (5.4, 0), (0, 2.4)], 8.6), slate, (0, 5.9, 0)), bx(.4, .4, 2.4, timD, 0, 5.4, 4.6), bx(.05, 1.5, .05, rope, 0, 3.9, 5.6)]
    out += [bx(1.2, 1, .1, timD, x, 4.2, 4.12) for x in (-3, 3)] + [bx(.4, .2, .4, timD, 0, 5.2, 5.6)]
    return out, [Node('leaf', parts=[bx(1.6, 2.8, .12, timD, x, 0, 4.06) for x in (-.8, .8)]), Node('open', parts=[bx(.12, 2.8, 1.6, timD, x, 0, 4.86) for x in (-1.6, 1.6)])]

@piece('AZ_boathouse', K, '6 x 10 boathouse', ['still'], 'An open-ended boathouse on the waterline, a skiff hauled up inside on a slipway.')
def _(): return [bx(.3, 3, .3, timD, x, 0, z) for x in (-2.9, 2.9) for z in (-4.8, -1.6, 1.6, 4.8)] + [P(extrude([(-3.4, 0), (3.4, 0), (0, 2)], 10.4), slate, (0, 3, 0)), bx(6, 3, .15, tim, 0, 0, -5)] + plank_deck(4, 10, -.1, timD, tar, along='z'), []

@piece('AZ_market_stall', K, '3 x 2 fish and trade stall', ['set'], 'A harbour stall under a salt-faded awning: fish on ice-boxes, a scale, rope coils, a chalk price board.')
def _(): return [bx(.1, 2.3, .1, timD, x, 0, z) for x in (-1.4, 1.4) for z in (-.9, .9)] + [bx(3.2, .05, 2.2, cloth_blue, 0, 2.3, 0, rx=8), bx(2.8, .9, 1, timL, 0, 0, .4), bx(2.6, .1, .9, M('#c8d0d4'), 0, .9, .4)] + [P(ellipsoid(.22, .05, .07, 3, 6), fish, (-1 + .32 * k, 1.02, .2 + .25 * (k % 2)), ry=20 * k) for k in range(7)] + [cyl(.25, .2, rope, 1.0, 0, -.5, n=10), bx(.6, .5, .03, M('#2a2a28'), -1.1, 1.2, -.85)], []

@piece('AZ_crane', K, '4 x 9 treadwheel crane', ['still'], 'A timber treadwheel crane on the quay for the cogs\' cargo: wheel house, jib, hook.')
def _(): return [bx(3, .4, 3, stoneQD), bx(2.6, 2.6, 2.6, tim, 0, .4), P(extrude([(-1.5, 0), (1.5, 0), (0, 1)], 2.8), slate, (0, 3, 0)), P(prism(16, 1.4, 1.4, .3), timD, (0, 1.7, 1.5), rx=90), bx(.3, .3, 7, timD, 0, 4.5, 3.2, rx=-35), bx(.03, 3, .03, rope, 0, 3.3, 6), bx(.2, .3, .1, iron, 0, 3.2, 6)], []

@piece('AZ_lighthouse', K, '6 across, 40 tall', ['dark', 'lit'], 'Saltmouth\'s light at the harbour mouth (the 40 m landmark): a tapering stone tower, a gallery and the lamp room.')
def _(): return [cyl(3, 34, stoneQ, n=12, r1=2.2), cyl(2.3, .3, stoneQD, 0, 12, n=12), cyl(2.3, .3, stoneQD, 0, 24, n=12), cyl(2.8, .4, stoneQD, 0, 34, n=12), cyl(1.6, 3, M('#2a2a30'), 0, 34.4, n=8), P(prism(8, 1.8, 0, 2.2), slate, (0, 37.4, 0))] + [bx(.08, 1, .08, iron, math.cos(a) * 2.7, 34.4, math.sin(a) * 2.7) for a in np.linspace(0, 6.28, 13)[:-1]] + [bx(.8, 1.6, .2, M('#1a1a1e'), 0, 0, 2.95)], [Node('flame', parts=[cyl(1.3, 2.4, lampG, 0, 34.7, n=8)])]

@piece('AZ_cog', K, '4.5 x 16 trading cog', ['moored'], 'A sea-trade cog moored at the quay: a fat round hull, castles fore and aft, one mast with the sail furled.')
def _():
    hull = [bx(4.4 - abs(z) * .12, 2.4, 1.2, tim if i % 2 else timD, 0, -.8, z) for i, z in enumerate(np.linspace(-7, 7, 12))]
    return hull + plank_deck(4, 13, 1.6) + [bx(4, 1.6, 3, timD, 0, 1.6, -6), bx(3.6, 1.2, 2.4, timD, 0, 1.6, 6.4), bx(.35, 13, .35, timD, 0, 1.6, .5), bx(5, .2, .2, timD, 0, 12, .5), bx(4.6, .6, .4, sailD, 0, 11.4, .5)] + [bx(.03, 11, .03, rope, x, 2.5, z, rx=a) for x, z, a in ((1.8, -3, 25), (-1.8, -3, 25), (1.8, 4, -25), (-1.8, 4, -25))], []

@piece('AZ_skiff', K, '1.4 x 4.5 skiff', ['moored'], 'Maren Shoal\'s skiff: a narrow clinker boat, two oars shipped, a coil of dive rope and a weighted line.')
def _(): return [bx(1.3 - abs(z) * .15, .6, .5, tim if i % 2 else timL, 0, -.2, z) for i, z in enumerate(np.linspace(-2, 2, 9))] + [bx(1.1, .06, .25, timD, 0, .3, z) for z in (-.8, .6)] + [bx(.06, .06, 3, timL, x, .4, 0, ry=s) for x, s in ((-.4, 4), (.4, -4))] + [cyl(.22, .12, rope, 0, .1, 1.3, n=10), cyl(.1, .3, iron, .3, .1, -1.4, n=6)], []

@piece('AZ_cargo', K, '3 x 2 cargo stack', ['stacked'], 'Cargo on the quay: crates, salt barrels and a bale under a net.')
def _(): return [bx(1, 1, 1, timL, -.8, 0, 0), bx(.9, .9, .9, tim, -.8, 1, .05, ry=10), bx(1, 1, 1, timD, .4, 0, .3)] + [cyl(.35, .9, timD, x, 0, z, n=10) for x, z in ((1.3, -.4), (1.1, .5))] + [bx(1, .8, .9, sail, .4, 1, .3), bx(1.02, .82, .92, M('#6a6456'), .4, 1, .3)], []

# ======================= the Reefborn stilt village =======================
@piece('AZ_stilt_hut', K, '4 x 4 hut on 3 m stilts', ['lived in'], 'A Reefborn stilt hut over the Shallows: woven-reed walls, a coral-stone hearth, a thatch hood, dive weights hung by the door.')
def _(): return [bx(.2, 3.4, .2, timD, x, -2, z) for x in (-1.8, 1.8) for z in (-1.8, 1.8)] + plank_deck(4.2, 4.2, 1.4) + [bx(3.6, 2.2, .1, M('#8a7a5a'), 0, 1.5, z) for z in (-1.8, 1.8)] + [bx(.1, 2.2, 3.6, M('#8a7a5a'), x, 1.5, 0) for x in (-1.8,)] + [bx(.1, 2.2, 1.2, M('#8a7a5a'), 1.8, 1.5, z) for z in (-1.2, 1.2)] + [P(extrude([(-2.4, 0), (2.4, 0), (0, 1.8)], 4.6), M('#7a6a48'), (0, 3.7, 0))] + [P(ellipsoid(.1, .1, .1, 2, 5), stoneQD, (2.0, 2.5 - .25 * k, .7)) for k in range(3)] + [bx(1.6, .06, .5, coralL, 2.6, 1.2, -1.2)], []

@piece('AZ_stilt_walk', K, '1.6 x 8 boardwalk on stilts', ['still'], 'A Reefborn boardwalk on stilts linking the huts, a rope hand-line on one side.')
def _(): return plank_deck(1.6, 8, 1.4, along='x') + [bx(.15, 3.4, .15, timD, x, -2, z) for x in (-.75, .75) for z in (-3.8, 0, 3.8)] + [bx(.06, 1, .06, timD, .8, 1.4, z) for z in (-3.8, 0, 3.8)] + [bx(.03, .03, 8, rope, .8, 2.3, 0)], []

@piece('AZ_dive_platform', K, '3 x 3 platform with a dive frame', ['still'], 'The divers\' platform at the reef edge: a frame with weighted lines, baskets for what the reef gives, a bell rope.')
def _(): return plank_deck(3, 3, 1.4) + [bx(.15, 3.4, .15, timD, x, -2, z) for x in (-1.3, 1.3) for z in (-1.3, 1.3)] + [bx(.12, 2.6, .12, timD, x, 1.5, 1.3) for x in (-1.3, 1.3)] + [bx(2.8, .12, .12, timD, 0, 4, 1.3)] + [bx(.03, 3, .03, rope, x, 1, 1.4) for x in (-.6, .6)] + [cyl(.3, .45, M('#8a7a5a'), x, 1.5, -.6, n=8, r1=.35) for x in (-.7, .5)] + [cyl(.18, .3, M('#6a5a3a'), 0, 3.4, 1.3, n=10, r1=.1)], []

# ======================= the sea quests' places (quests thread 12/04: q_az_reef_warden, q_az_siren, q_az_behemoth, q_az_sky_whale)
sludgeB, slick = M('#141016'), M('#1a141e')
@piece('AZ_reef_break', K, '12 x 8 reef gap', ['clean', 'slick (sludge on the coral while the dumpers live)'], 'A gap in the reef with surf breaking either side; the Cult\'s dumpers foul it. Child slick: a dark sheen over the coral.')
def _(): return [bx(4, .6, 8, cliffD, x, -.6, 0) for x in (-4.5, 4.5)] + [bx(1.4, .12, .5, foam, x, 0, -3 + 1.5 * i) for x in (-3, 3) for i in range(5)] + [bx(5, .3, 8, coralD, 0, -1.1)] + [P(ellipsoid(.5, .3, .5, 3, 6), coral, (x, -.6, z)) for x, z in ((-1.5, -2), (1.2, 1.5), (-.4, 3))], [Node('slick', parts=[P(prism(14, 2.6, 2.6, .02), slick, (0, -.5, .5)), P(prism(10, 1.2, 1.2, .02), slick, (2.8, -.3, -2.5))])]
@piece('AZ_dumper_boat', K, '3 x 9 Cult boat', ['moored'], 'The sludge-dumpers\' boat: a tarred barge with stacked sludge barrels, a tipping chute over the side, Cult violet rag on the bow.')
def _():
    hull = [bx(2.8 - abs(z) * .1, 1, .9, tar, 0, -.4, z) for z in np.linspace(-4, 4, 9)]
    barrels = [cyl(.32, .8, timD, x, .6 + .8 * (k // 4), z, n=8) for k, (x, z) in enumerate([(-.7, -2), (0, -2), (.7, -2), (-.35, -1.3), (-.7, 1), (0, 1), (.7, 1), (.35, 1.7)])]
    return hull + plank_deck(2.6, 8, .5) + barrels + [P(prism(8, .33, .33, .02), sludgeB, (x, 1.4, -2)) for x in (-.7, 0, .7)] + [bx(.6, .05, 2.4, iron, 1.6, .5, 0, rz=-30), bx(.5, .6, .02, M('#3a1a3a'), 0, 1.3, 4.2)], []
@piece('AZ_drowned_hull', K, '4 x 14 half-sunk hull', ['drowned', 'singing (the siren lives)'], 'One hull of the drowned fleet, half sunk and listing, a mast standing out of the water; walkable along the rail at night. Child glow: a pale shimmer while the siren sings.')
def _():
    hull = [bx(3.8 - abs(z) * .12, 2.2, 1.3, tar if i % 2 else timD, 0, -1.6, z) for i, z in enumerate(np.linspace(-6, 6, 10))]
    return _tilt(hull + plank_deck(3.4, 11, .55, timD, tar) + [bx(.3, 12, .3, timD, 0, .5, 1), bx(4, .2, .2, timD, 0, 9, 1), bx(2.6, 2.4, .05, sailD, .3, 6.4, 1.1, rz=6)], 14), [Node('glow', parts=_tilt([P(prism(10, .25, .25, 1.4), M('#c8e0e8', emit='#8ab8c8'), (0, 12.2, 1))], 14))]
def _tilt(parts, deg):
    R = rotm(0, 0, deg)
    for p in parts: p.V = p.V @ R.T
    return parts
@piece('AZ_trench_ledge', K, '10 x 6 ledge over a drop', ['dark', 'lures (faint lights below)'], 'The trench under the Graveyard: a rock ledge to fight on, then a sheer drop; faint lure lights far below (child glow).')
def _(): return [bx(10, 1.2, 6, cliffD, 0, -1.2), bx(10, 30, 1.5, M('#24242a'), 0, -31, 3.6)] + [rock(.5, cliffB, x, 0, -2.2, 60 + k) for k, x in enumerate((-4, -1, 3.5))], [Node('glow', parts=[P(ellipsoid(.2, .2, .2, 2, 5), M('#a8e8d8', emit='#5ab8a8'), (x, -18 - 6 * (k % 3), 6 + k)) for k, x in enumerate((-3, 1, 4, -1.5, 2.5))])]
@piece('AZ_windwatch_post', K, '3 x 3 cliff-top platform', ['still'], 'The windwatchers\' post: a small timber platform on the cliff top facing open sky, a wind vane on a pole, a weathered bench.')
def _(): return plank_deck(3, 3, .3) + [bx(.15, .5, .15, timD, x, -.2, z) for x in (-1.4, 1.4) for z in (-1.4, 1.4)] + [bx(.12, 4, .12, timD, -1.2, .3, -1.2), bx(.9, .5, .03, iron, -.8, 4.1, -1.2), P(prism(4, .1, 0, .4), iron, (-1.2, 4.3, -1.2), rz=90), bx(2, .1, .45, timL, .3, .75, -.9)] + [bx(.1, .45, .4, timD, x, .3, -.9) for x in (-.6, 1.2)], []

# ======================= assembled =======================
PLACES = {
    'AZ_saltmouth': [('AZ_quay', x, 8, 0) for x in (-20, -12, -4, 4, 12, 20)] + [('AZ_harbour_wall', 28, z, 90) for z in (12, 20, 28, 36)] + [('AZ_harbour_wall', x, 40, 0) for x in (12, 20)]
        + [('AZ_lighthouse', 28, 44, 0), ('AZ_waystone', 24, 8, 0), ('AZ_pier', -10, 18, 0), ('AZ_pier', 6, 18, 0), ('AZ_cog', 0, 16, 0), ('AZ_skiff', -12.5, 16, 5), ('AZ_skiff', -7.6, 21, -8)]
        + [('AZ_warehouse', x, -2, 180) for x in (-16, -4)] + [('AZ_boathouse', 12, -1, 0), ('AZ_crane', 10, 6.5, 0), ('AZ_cargo', 3, 7, 0), ('AZ_cargo', -10, 7, 30)]
        + [('AZ_market_stall', x, -9, 0) for x in (-14, -9, -4)] + [('AZ_net_rack', 18, -6, 0), ('AZ_shingle', -24, -2, 90)],
    'AZ_reefborn_village': [('AZ_reef_shelf', x, z, 0) for x in (-12, -4, 4, 12) for z in (-8, 0, 8)] + [('AZ_stilt_hut', x, z, 0) for x, z in ((-8, -4), (0, -6), (8, -3), (-4, 6), (6, 7))]
        + [('AZ_stilt_walk', x, z, 90) for x, z in ((-4, -5), (4, -4.5))] + [('AZ_stilt_walk', x, z, 0) for x, z in ((-6, 1), (2, 1), (8, 2))] + [('AZ_dive_platform', 0, 12, 0)]
        + [('AZ_coral_head', x, z, 0) for x, z in ((-12, 10), (-7, 13), (10, 11), (14, -6), (-14, -8))] + [('AZ_koi_buoy', x, 15, 0) for x in (-9, -3, 3, 9)] + [('AZ_surf_break', x, 17, 0) for x in (-12, 0, 12)],
    'AZ_cliff_cove': [('AZ_beach', x, z, 0) for x in (-12, -4, 4, 12) for z in (0, 8)] + [('AZ_cliff_face', x, -9.5, 0) for x in (-12, 12)] + [('AZ_sea_cave', -4, -9.5, 0), ('AZ_cliff_stair', 4.5, -12, 0)]
        + [('AZ_cliff_corner', s * 17.6, -9.5, 0) for s in (-1, 1)] + [('AZ_cliff_top', x, -16, 0) for x in (-12, -4, 4, 12)] + [('AZ_wreck', 8, 6, 25), ('AZ_tide_pool', -9, 9, 0), ('AZ_reef_arch', 0, 18, 0), ('AZ_net_rack', -12, 2, 10)],
}
LIFT = {'AZ_cliff_top': 14}
PLACES['AZ_drowned_fleet'] = [('AZ_drowned_hull', 14 * math.cos(a), 14 * math.sin(a), math.degrees(-a) + 90 + 20 * k) for k, a in enumerate(np.linspace(0, 6.28, 5)[:-1])] + [('AZ_reef_shelf', 0, 0, 0)]

def build_place(name):
    lib = {p['id']: p for p in PIECES}; kids = []
    for i, (pid, x, z, yaw) in enumerate(PLACES[name]):
        parts, sub = lib[pid]['fn'](); n = Node(f'{pid}_{i:02d}', (0, 0, 0), parts, sub)
        if yaw: _rot_node(n, rotm(0, yaw, 0))
        n.t = n.t + np.array([x, LIFT.get(pid, 0), z], float); kids.append(n)
    return Node(name, children=kids, extras={'kit': 'region_coast', 'layout': 'PLACES in coast_models.py', 'note': 'sea at +Z'})
