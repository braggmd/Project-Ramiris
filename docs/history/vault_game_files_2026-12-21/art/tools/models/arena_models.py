"""Ramiris boss arenas v1 (DRAFT, art thread, 2026-12-04): the five priests' Stands and Cassius's fights, from
Claude/story/Big_fight_scripts_v1_OPTION.md, Priest_hunts_v1_OPTION.md and the game's data/bosses/hunt_*.json and archon_cassius.json.
Each arena is a small kit of pieces (AR_<boss>_*) that register into level_models.PIECES, plus an assembled arena
(AR_<boss>_arena) laid out from ARENAS below, so a level can drop a whole arena or place pieces one by one.
Phase art lives on the pieces as named child nodes that the fight shows or hides (the same words ProxyProps.SetState takes):
ledger 'found', hostage 'bound'/'freed', pens 'open', chain 'loosed', vats 'cleansed', ink 'rubbed', mains 'out'/'surging',
the seal door 'pulling', pillars 'cracked'/'broken', the moon seam 'open', the five lights 'rising'.
Grim and worn, dusk-lit, toon bands; Cult sludge is black, never colourful. Same conventions as level_models."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, arch, piece, _rot_node, PIECES

stone, stoneD, stoneL = M('#6e675c'), M('#5a5348'), M('#a8a092')
plaster, plasterD = M('#b8ac94'), M('#8a7e68')
wood, woodD, woodL = M('#6a4a32'), M('#4a3424'), M('#8a6a48')
iron, ironL = M('#3a3c44'), M('#5a5c66')
brass = M('#b8903a')
sludge, sludgeL = M('#141016'), M('#2a2028')
cloth_red, cloth_dk = M('#5a2a24'), M('#3a2a2a')
paper, paperD, ink = M('#d8ccb0'), M('#a89a7e'), M('#1a1618')
mud = M('#4a3e30')
lampG = M('#ffd27a', emit='#ffb45a')
whiteG = M('#f4f0e6', emit='#e8e0c8')
seamG = M('#2a1a3a', emit='#3a1a5a')
moonS, moonSD = M('#cdbd8e'), M('#b4a478')   # the false moon: smaller, slightly yellow-gold (Oriid 12/03)
priestC = {'almoner': M('#c8a050', emit='#a07a30'), 'shepherd': M('#6a8a4a', emit='#4a6a2a'), 'mender': M('#4a6a6a', emit='#2a4a4a'),
           'reader': M('#8a6aa8', emit='#5a3a7a'), 'chandler': M('#ffb45a', emit='#ff8a2a')}

def flags(w, d, a, b, y=-.2, s=1.0):
    return [bx(s - .04, .2, s - .04, a if (i + j) % 2 else b, -w / 2 + s / 2 + i * s, y, -d / 2 + s / 2 + j * s) for i in range(int(w / s)) for j in range(int(d / s))]

# ======================= the Almoner: the great relief hall in the lower lattice =======================
K = 'arena_almoner'
@piece('AR_alm_floor', K, '8 x 8 tile', ['worn'], 'Relief hall flagstones, stained by years of soup queues.')
def _(): return flags(8, 8, stone, stoneD, s=2) + [P(prism(10, .5, .5, .01), M('#5a4a3a'), (x, .005, z)) for x, z in ((-1.5, 2), (2.2, -1.4), (.4, .6))], []

@piece('AR_alm_table', K, '5 x 1 trestle', ['set', 'overturned'], 'Long relief table with bowls and a ladle; overturned is a child node (the fight knocks them over).')
def _():
    set_ = [bx(5, .08, 1, woodL, 0, .78)] + [bx(.1, .78, .9, woodD, x) for x in (-2.2, 2.2)] + [P(ellipsoid(.13, .05, .13, 3, 7), plasterD, (x, .86, z)) for x in (-1.8, -.9, 0, .9, 1.8) for z in (-.25, .25)]
    set_ += [cyl(.3, .45, iron, -1.4, .86, 0, n=8, r1=.26), P(seg((.3, .9, 0), (.6, 1.3, .1), .02, .02, 4), iron)]
    over = [bx(5, .08, 1, woodL, 0, .5, 0, rx=80), bx(.1, .78, .9, woodD, -2.2, 0, .5, rx=80)] + [P(ellipsoid(.13, .05, .13, 3, 7), plasterD, (x, .03, .9 + .3 * (k % 2))) for k, x in enumerate((-1.6, -.4, .9, 2.0))]
    return [], [Node('set', parts=set_), Node('overturned', parts=over)]

@piece('AR_alm_ledger', K, '0.8 x 1.3 lectern', ['closed', 'found (open, the debts in gold)'], 'The ledger of debts on a lectern: the social beat ends when the player finds it.')
def _(): return [bx(.6, 1.0, .5, woodD), bx(.8, .08, .6, wood, 0, 1.0, 0, rx=-20)], [Node('book', (0, 1.1, 0), [bx(.5, .1, .38, cloth_red, 0, 0, 0, rx=-20)]), Node('found', (0, 1.12, 0), [bx(.7, .03, .4, paper, 0, 0, 0, rx=-20), bx(.5, .01, .3, priestC['almoner'], 0, .02, 0, rx=-20)])]

@piece('AR_alm_hostage', K, '1 x 2 (a sludge figure in a coil)', ['bound', 'freed'], 'A hostage the Binders hold: a slumped sludge figure in a coil ring (Ringing blow shatters the ring). Freed hides coil and figure, leaves the post.')
def _():
    fig = [P(ellipsoid(.25, .45, .2, 4, 8), sludge, (0, .7, 0)), P(ellipsoid(.13, .14, .13, 3, 7), sludge, (0, 1.25, .05)), P(seg((0, .45, 0), (.15, 0, .1), .08, .06, 5), sludge), P(seg((0, .45, 0), (-.15, 0, .05), .08, .06, 5), sludge)]
    coil = [P(prism(14, .42, .42, .06), M('#3a4a2a'), (0, y, 0)) for y in (.5, .8, 1.1)] + [P(seg((.42, .5, 0), (.42, 1.1, 0), .03, .03, 4), M('#3a4a2a'))]
    return [bx(.15, 2.2, .15, woodD, 0, 0, -.35)], [Node('figure', parts=fig), Node('coil', parts=coil)]

@piece('AR_alm_coins', K, '12 across ring', ['idle (scattered)', 'lifted (alms storm tell)', 'rolling'], 'The alms storm: coins scattered on the floor (idle) and a lifted ring of coins (the tell). The wave itself is VFX.')
def _():
    rng = np.random.default_rng(7); coin = M('#b8903a')
    sc = [P(prism(8, .05, .05, .01), coin, (rng.uniform(-5, 5), .005, rng.uniform(-5, 5))) for _ in range(60)]
    ring = [P(prism(8, .06, .06, .012), coin, (math.cos(a) * 6, .6 + .1 * math.sin(a * 5), math.sin(a) * 6), rx=90, ry=-math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 90)[:-1]]
    return [], [Node('scatter', parts=sc), Node('lifted', parts=ring)]

@piece('AR_alm_pillar', K, '1.2 x 7', ['whole', 'cracked', 'broken'], 'Hall pillar with a bread-stamp relief band (her hall\'s mark).')
def _(): return [], [Node('pillar', parts=[cyl(.6, 7, plaster, n=10, r1=.55), bx(1.4, .4, 1.4, plasterD), bx(1.4, .4, 1.4, plasterD, 0, 6.6), P(prism(10, .62, .62, .5), M('#a8904e'), (0, 3.2, 0))]), Node('crack', parts=[P(seg((.55, 1, .1), (.5, 4, -.1), .03, .02, 3), ink)]), Node('rubble', parts=[rock(.6, plasterD, x, 0, z, 9 + k, .6) for k, (x, z) in enumerate(((.5, .3), (-.6, .8), (.2, -.9)))] + [cyl(.55, 2.2, plaster, 0, 0, 0, n=10)])]

@piece('AR_alm_banner', K, '2 x 4', ['hung', 'torn'], 'A relief banner with the bread-stamp sigil, dusty gold on red.')
def _(): return [P(seg((-1.1, 4, 0), (1.1, 4, 0), .03, .03, 5), iron)], [Node('cloth', parts=[bx(2, 3.8, .03, cloth_red, 0, .1), P(prism(10, .45, .45, .02), M('#a8904e'), (0, 2.8, .03), rx=90)]), Node('torn', parts=[bx(2, 1.6, .03, cloth_red, 0, 2.3), bx(.8, 1.2, .03, cloth_red, -.5, 1.1, 0, rz=8)])]

# ======================= the Shepherd: the pens on the Reach edge near the Veinworks raid-gate =======================
K = 'arena_shepherd'
@piece('AR_shp_ground', K, '8 x 8 tile', ['trampled'], 'Trampled mud and straw in the pens.')
def _():
    rng = np.random.default_rng(3)
    return [bx(8, .2, 8, mud, 0, -.2)] + [bx(rng.uniform(.4, 1.2), .02, .05, M('#a8905a'), rng.uniform(-3.5, 3.5), 0, rng.uniform(-3.5, 3.5), ry=rng.uniform(0, 180)) for _ in range(30)], []

@piece('AR_shp_fence', K, '4 m of pen fence', ['whole', 'broken'], 'Pen fence: posts and rails, iron-banded where the beasts pushed.')
def _(): return [bx(.15, 1.6, .15, woodD, x) for x in (-2, 0, 2)], [Node('rails', parts=[bx(4, .12, .08, wood, 0, y) for y in (.4, .9, 1.4)] + [bx(.2, .3, .1, iron, 0, .8)]), Node('broken', parts=[bx(1.8, .12, .08, wood, -1, .3, .2, rz=20), bx(1.5, .12, .08, wood, 1.2, .1, .3, ry=30)])]

@piece('AR_shp_pen_gate', K, '3 x 2.4 gate in a pen front', ['barred', 'open (a Warden comes out)'], 'A barred pen gate: he unbars one to release a Warden. The bar and the gate leaf are child nodes.')
def _():
    leaf = [bx(2.8, .12, .1, wood, 1.4, y) for y in (.3, 1.1, 1.9)] + [bx(.12, 2.2, .1, woodD, x, 0) for x in (.1, 1.4, 2.7)] + [bx(2.8, .1, .1, woodD, 1.4, 1.1, 0, rz=38)]
    return [bx(.3, 2.8, .3, woodD, -1.6), bx(.3, 2.8, .3, woodD, 1.6), bx(3.6, .3, .3, woodD, 0, 2.6)], [Node('leaf', (-1.4, 0, 0), leaf), Node('bar', (0, 1.2, .2), [bx(3.4, .16, .12, iron)])]

@piece('AR_shp_chain_post', K, '1 x 2.4 post with the Hulk\'s chain', ['chained', 'loosed'], 'The iron post the Hulk is chained to; the chain runs out on chain_hulk.')
def _():
    chain = [P(prism(8, .09, .09, .03), iron, (0, 1.6 - .01 * k * k, .2 + .18 * k), rx=90 * (k % 2)) for k in range(10)]
    return [cyl(.25, 2.4, iron, n=8, r1=.2), P(prism(10, .3, .3, .1), ironL, (0, 1.6, 0))], [Node('chain', parts=chain), Node('loosed', parts=[P(prism(8, .09, .09, .03), iron, (.2 * math.cos(k), .02, .4 + .2 * k), rx=90 * (k % 2)) for k in range(6)])]

@piece('AR_shp_trough', K, '3 x 0.6', ['full (black water)'], 'A feed trough with black water: what they feed the thralls.')
def _(): return [bx(3, .5, .6, woodD), bx(2.8, .02, .45, sludge, 0, .45)], []

@piece('AR_shp_crook_rack', K, '1.4 x 2', ['racked'], 'A rack of herding crooks and coiled leads by the pens.')
def _(): return [bx(1.4, .1, .3, woodD, 0, 1.6), bx(.08, 1.7, .08, woodD, -.65), bx(.08, 1.7, .08, woodD, .65)] + [P(seg((x, 0, .1), (x, 1.9, .1), .02, .02, 4), wood) for x in (-.4, 0, .4)] + [P(prism(10, .12, .12, .02), woodL, (x, 1.95, .1), rx=90) for x in (-.4, 0, .4)], []

# ======================= the Mender: the lab under the Warrenrow digs =======================
K = 'arena_mender'
@piece('AR_mnd_floor', K, '8 x 8 tile', ['stained'], 'Lab floor: dug earth shored with boards, black sludge stains.')
def _(): return [bx(8, .2, 8, M('#5e4a38'), 0, -.2)] + [bx(.3, .03, 8, woodD, x, 0) for x in (-3, -1, 1, 3)] + [P(prism(10, r, r, .01), sludgeL, (x, .02, z)) for r, x, z in ((.9, -1.5, 1), (.6, 2, -2), (1.2, 1, 2.5))], []

@piece('AR_mnd_vat', K, '2 across, 2.2 tall', ['full (sludge)', 'draining', 'cleansed'], 'A sludge vat with gauges and a tap. The sludge surface and the cleansed water are child nodes.')
def _(): return [cyl(1.0, 1.8, ironL, n=12, r1=.95), P(prism(12, 1.05, 1.05, .1), iron, (0, 1.8, 0)), cyl(.08, .5, brass, 1.0, .8, 0, n=6, rz=90), P(prism(8, .12, .12, .03), M('#e8e0cc'), (.6, 1.4, .8), rx=90)], [Node('sludge', (0, 1.75, 0), [cyl(.92, .02, sludge, n=12)]), Node('cleansed', (0, 1.4, 0), [cyl(.92, .02, M('#5a8a8a'), n=12)]), Node('drain', (0, .5, 0), [cyl(.92, .02, sludge, n=12), cyl(.06, .4, sludge, 1.05, -.4, 0, n=6)])]

@piece('AR_mnd_pool', K, '4 across (painted fill)', ['sludge', 'cleansed (Aqua)'], 'A floor pool of sludge the Warden regrows from; cleaning it with Aqua takes away the regrowth.')
def _(): return [P(prism(12, 2.1, 2.1, .1), stoneD, (0, -.05, 0))], [Node('sludge', parts=[P(prism(12, 1.9, 1.9, .02), sludge, (0, .01, 0))] + [P(ellipsoid(.15, .08, .15, 3, 6), sludgeL, (x, .03, z)) for x, z in ((.5, .4), (-.7, -.2), (.1, -.9))]), Node('cleansed', parts=[P(prism(12, 1.9, 1.9, .02), M('#4a7a7a'), (0, .01, 0))])]

@piece('AR_mnd_table', K, '2.2 x 1', ['strapped (empty)'], 'The operating table: straps, a drain and a tray of his instruments.')
def _(): return [bx(2.2, .1, .9, ironL, 0, .85), bx(.15, .85, .15, iron, -.95, 0, -.35), bx(.15, .85, .15, iron, .95, 0, .35), bx(.15, .85, .15, iron, -.95, 0, .35), bx(.15, .85, .15, iron, .95, 0, -.35)] + [bx(.08, .02, .95, M('#4a3424'), x, .95) for x in (-.6, 0, .6)] + [bx(.6, .04, .35, brass, 1.4, .9), *[P(seg((1.2 + .1 * k, .95, -.1), (1.25 + .1 * k, .95, .12), .008, .004, 3), M('#c8ccd6')) for k in range(4)]], []

@piece('AR_mnd_cage', K, '1.2 x 1.6 cage', ['shut', 'open (a flock of Skirlers)'], 'A birdcage of bent iron for his Skirlers; the door is a child node.')
def _(): return [bx(1.2, .1, 1.2, iron), bx(1.2, .1, 1.2, iron, 0, 1.5)] + [bx(.03, 1.5, .03, ironL, -.58 + .145 * i, 0, z) for i in range(9) for z in (-.58, .58)] + [bx(.03, 1.5, .03, ironL, x, 0, -.58 + .145 * i) for i in range(9) for x in (-.58,)], [Node('door', (.58, 0, -.58), [bx(.03, 1.5, .03, ironL, 0, 0, .145 * i) for i in range(9)])]

@piece('AR_mnd_rack', K, '2 x 2', ['whole', 'smashed'], 'Shelves of flasks and jars of grey tissue in fluid.')
def _(): return [], [Node('rack', parts=[bx(.06, 2, .4, woodD, x) for x in (-.97, .97)] + [bx(2, .05, .4, wood, 0, y) for y in (.4, 1.0, 1.6)] + [cyl(.08, .25, M('#6a7a6a'), -.8 + .2 * i, y + .03, 0, n=6) for i in range(9) for y in (.4, 1.0, 1.6) if (i + int(y * 5)) % 3]), Node('smashed', parts=[bx(2, .05, .4, wood, 0, .1, .2, rz=12)] + [P(ellipsoid(.06, .02, .06, 3, 5), M('#6a7a6a'), (-.8 + .25 * i, .01, .5)) for i in range(7)])]

# ======================= the Reader: the deep stacks under Inkward =======================
K = 'arena_reader'
@piece('AR_rdr_floor', K, '8 x 8 tile', ['ink-stained', 'rubbed out (unwrite)'], 'Stack floor: dark boards with drifts of loose pages.')
def _():
    rng = np.random.default_rng(12)
    return [bx(.96, .2, 8, woodD if i % 2 else M('#3a2a20'), -3.5 + i, -.2) for i in range(8)] + [bx(.3, .01, .22, paper, rng.uniform(-3.5, 3.5), .01, rng.uniform(-3.5, 3.5), ry=rng.uniform(0, 180)) for _ in range(26)], []

@piece('AR_rdr_shelf', K, '4 x 6 stack', ['written', 'ink running (unwrite tell)', 'rubbed out'], 'A tall book stack. The ink run (unwrite) is a child node; rubbed out hides the spines.')
def _():
    sp = [bx(.06, .5, .3, [cloth_red, M('#3a4a5a'), M('#4a3a2a'), cloth_dk][k % 4], -1.9 + .07 * k, y + .05, 0) for y in (.3, 1.3, 2.3, 3.3, 4.3, 5.3) for k in range(0, 54, 1) if (k * 7 + int(y)) % 5]
    return [bx(.1, 6, .4, woodD, x) for x in (-2, 2)] + [bx(4, .06, .4, wood, 0, y) for y in (.25, 1.25, 2.25, 3.25, 4.25, 5.25, 5.95)], [Node('spines', parts=sp), Node('run', parts=[P(seg((x, 5.8, .22), (x + .05, 1.0 + .4 * (k % 3), .22), .04, .02, 4), ink) for k, x in enumerate(np.linspace(-1.8, 1.8, 9))])]

@piece('AR_rdr_lectern', K, '1 x 1.5', ['the stolen clause (glowing)', 'read back (broken)', 'kicked over'], 'The lectern with the stolen clause: read it back to break it.')
def _(): return [], [Node('stand', parts=[bx(.5, 1.1, .5, woodD), bx(.9, .08, .7, wood, 0, 1.1, 0, rx=-25)]), Node('kicked', parts=[bx(.5, 1.1, .5, woodD, .2, .25, 0, rz=88), bx(.9, .08, .7, wood, 1.3, .3, 0, rz=70), bx(.7, .02, .5, paperD, -.6, .01, .4, ry=30)]), Node('clause', (0, 1.25, 0), [bx(.7, .02, .5, paper, 0, 0, 0, rx=-25), bx(.5, .01, .3, priestC['reader'], 0, .02, 0, rx=-25)]), Node('broken', (0, 1.25, 0), [bx(.32, .02, .5, paperD, -.2, -.05, .1, rx=-25, rz=20), bx(.32, .02, .5, paperD, .25, -.2, .2, rx=-60)])]

@piece('AR_rdr_seal_ring', K, '3 across marking', ['hidden', 'written (seal word)'], 'The written ring the seal word puts under the player: a floor marking in violet ink.')
def _(): g = priestC['reader']; return [], [Node('glow', parts=[P(prism(24, 1.5, 1.5, .02), g), P(prism(24, 1.3, 1.3, .025), ink)] + [bx(.25, .03, .05, g, math.cos(a) * 1.4, .01, math.sin(a) * 1.4, ry=-math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 17)[:-1]])]

@piece('AR_rdr_ladder', K, '0.6 x 6 rolling ladder', ['parked'], 'A rolling stack ladder on a brass rail.')
def _(): return [bx(.05, 6, .05, wood, x, 0, 0, rx=-12) for x in (-.28, .28)] + [bx(.6, .04, .05, woodL, 0, .3 + .4 * i, -.06 * i * .2, rx=-12) for i in range(14)] + [P(seg((-1.5, 6, -.6), (1.5, 6, -.6), .025, .025, 4), brass)], []

# ======================= the Chandler: a substation at or under the Lumen Ring =======================
K = 'arena_chandler'
@piece('AR_chd_floor', K, '8 x 8 tile', ['grated'], 'Substation floor: iron plates and cable trenches.')
def _(): return [bx(1.96, .2, 1.96, iron if (i + j) % 2 else ironL, -3 + 2 * i, -.2, -3 + 2 * j) for i in range(4) for j in range(4)] + [bx(8, .05, .3, M('#1a1a1e'), 0, -.02, z) for z in (-1, 1)], []

@piece('AR_chd_mains_lamp', K, '0.8 x 5 lamp standard', ['lit', 'dying (flicker)', 'out (her blows land harder)', 'surging (white)'], 'A mains lamp: the mains die one by one, then surge back. lamp (warm), surge (white) are child nodes.')
def _(): return [cyl(.12, 4.6, iron, n=6, r1=.08), P(seg((0, 4.6, 0), (.6, 4.8, 0), .05, .04, 5), iron), bx(.4, .2, .4, ironL, .6, 4.5)], [Node('lamp', (.6, 4.4, 0), [bx(.35, .3, .35, lampG)]), Node('surge', (.6, 4.4, 0), [bx(.4, .35, .4, whiteG), P(ellipsoid(.6, .4, .6, 3, 8), M('#ffffff', emit='#ffffff'), (0, -.1, 0))])]

@piece('AR_chd_transformer', K, '2.4 x 2.6', ['humming', 'cut (mains out)'], 'A transformer cabinet with copper coils and a hum glow (Pyre lights the dark stretches when it is cut).')
def _(): return [bx(2.4, 2.4, 1.4, iron), bx(2.5, .2, 1.5, ironL, 0, 2.4)] + [cyl(.22, .6, M('#b8703a'), x, 2.6, 0, n=8) for x in (-.7, 0, .7)], [Node('hum', parts=[bx(1.8, .1, .02, lampG, 0, y, .71) for y in (.6, 1.2, 1.8)])]

@piece('AR_chd_lamp_drink', K, '1.2 x 2', ['full', 'drunk (dim)'], 'The great lamp she drinks from to mend her ward.')
def _(): return [bx(1.2, .5, 1.2, ironL), cyl(.3, 1, brass, 0, .5, n=8, r1=.2), P(prism(10, .55, .4, .5), brass, (0, 1.5, 0))], [Node('flame', (0, 1.6, 0), [P(ellipsoid(.4, .35, .4, 3, 8), lampG)]), Node('dim', (0, 1.6, 0), [P(ellipsoid(.25, .15, .25, 3, 8), M('#5a3a1a'))])]

@piece('AR_chd_dawn_ring', K, '3 across marking', ['hidden', 'false dawn (burning ring)'], 'The false-dawn ring: a ring of white light under the player.')
def _(): return [], [Node('glow', parts=[P(prism(24, 1.5, 1.5, .02), whiteG), P(prism(24, 1.25, 1.25, .025), M('#2a2620'))])]

@piece('AR_chd_cable', K, '4 m cable run', ['dead', 'live'], 'A cable run on brackets; arc child when the mains surge.')
def _(): return [bx(.1, .6, .1, iron, x) for x in (-1.8, 1.8)] + [P(seg((-2, .55, 0), (2, .5, 0), .05, .05, 5), M('#1a1a1e'))], [Node('arc', parts=[P(seg((-2 + k, .58, 0), (-1.6 + k, .62, 0), .02, .02, 3), whiteG) for k in range(4)])]

# ======================= Cassius: the door landing inside the false moon (sc_5_02), and Overtime's rite points (sc_4_07) =======================
K = 'arena_cassius'
@piece('AR_cas_floor', K, '8 x 8 tile', ['moon stone'], 'Door landing floor: pale gold moon stone, worn smooth, with dark seams.')
def _(): return flags(8, 8, moonS, moonSD, s=2) + [bx(8, .01, .05, seamG, 0, .005, z) for z in (-2, 2)], []

@piece('AR_cas_door_seal', K, '8 x 10 door', ['sealed', 'pulling (the door light floods the floor)', 'thrown back'], 'The seal door: a great round door in moon stone, a ring of the seven sockets, and a light that pulls (Door 2). light and floodline are child nodes.')
def _():
    ps = [P(prism(24, 5, 5, 1.2), moonSD, (0, 5, 0), rx=90), P(prism(24, 4.2, 4.2, 1.3), moonS, (0, 5, 0), rx=90)]
    ps += [P(prism(10, .35, .35, .2), stoneD, (math.cos(a) * 3.4, 5 + math.sin(a) * 3.4, .7), rx=90) for a in np.linspace(0, 2 * math.pi, 8)[:-1]]
    return ps, [Node('light', (0, 5, .75), [P(prism(24, 1.4, 1.4, .05), whiteG, (0, 0, 0), rx=90)]), Node('floodline', (0, .01, 6), [bx(1.2, .02, 12, whiteG)])]

@piece('AR_cas_pillar', K, '1.4 x 6 cover pillar', ['whole', 'cracked', 'broken'], 'Cover pillar on the landing: breaks the seal pull\'s line. States as child nodes.')
def _(): return [], [Node('pillar', parts=[cyl(.7, 6, moonS, n=8, r1=.6), bx(1.6, .5, 1.6, moonSD), bx(1.6, .4, 1.6, moonSD, 0, 5.8)]), Node('crack', parts=[P(seg((.65, .8, .1), (.55, 4.5, -.2), .04, .03, 3), seamG)]), Node('rubble', parts=[cyl(.65, 1.8, moonS, n=8)] + [rock(.6, moonSD, x, 0, z, 30 + k, .5) for k, (x, z) in enumerate(((1, .4), (-.8, .9), (.3, -1.1)))])]

@piece('AR_cas_five_lights', K, '6 across ring of five', ['hidden', 'rising (hand of five: dodge out)'], 'Hand of five: five lights rise from the floor in a ring, white at the edges. Unblockable.')
def _(): return [], [Node('rising', parts=[P(prism(8, .35, .15, 3.0), whiteG, (math.cos(a) * 3, 0, math.sin(a) * 3)) for a in np.linspace(0, 2 * math.pi, 6)[:-1]] + [P(prism(30, 3.2, 3.2, .02), M('#f4f0e6', emit='#c8c0a8'))])]

@piece('AR_cas_seam', K, '6 x 9 behind him', ['closed', 'open (celestial mantle)'], 'The moon\'s black seam that opens behind him in Door 3: a ragged vertical tear of dark violet in the moon stone.')
def _():
    tear = [P(prism(6, .5 + .5 * math.sin(t * 3.1), .4 + .5 * math.sin((t + .1) * 3.1), .9), seamG, (math.sin(t * 7) * .3, t * 9, 0)) for t in np.linspace(0, .9, 10)]
    return [bx(6, 9, .6, moonSD, 0, 0, -.4)], [Node('open', parts=tear), Node('closed', parts=[bx(.05, 8.5, .62, M('#3a2e1e'), 0, .2, -.4)])]

@piece('AR_cas_priest_light', K, '0.6 x 1.2 brazier', ['dark', 'lit (a living priest\'s colour)', 'spent (kneeling priest)'], 'One of five low braziers round the landing, one per finger; lit in that priest\'s colour while they live. Children light_<priest>.')
def _(): return [cyl(.3, .9, moonSD, n=8, r1=.22), cyl(.4, .2, iron, 0, .9, n=8)], [Node('light_' + p, (0, 1.2, 0), [P(prism(7, .25, 0, .5), priestC[p])]) for p in priestC]

@piece('AR_cas_rite_point', K, '3 across', ['quiet', 'kneeling (his guard fills)', 'broken'], 'Overtime rite-point on the outskirts: a ring of the priests\' stones round a kneeling mat, with the bar\'s steading marker.')
def _(): return [P(prism(16, 1.5, 1.5, .1), stoneD), bx(1, .05, .6, cloth_dk, 0, .1)] + [bx(.4, .8 + .2 * (k % 2), .3, stone, math.cos(a) * 1.3, 0, math.sin(a) * 1.3, ry=-math.degrees(a)) for k, a in enumerate(np.linspace(0, 2 * math.pi, 6)[:-1])], [Node('glow', parts=[P(prism(16, 1.45, 1.45, .02), M('#e8d8a8', emit='#c8b070'), (0, .11, 0))])]


# ---- perimeter walls (8 m segments; ring them round the 32 m arenas)
@piece('AR_alm_wall', 'arena_almoner', '8 x 9 hall wall', ['whole'], 'Relief hall wall: plaster over stone, a tall arched window high up, soup-smoke stains.')
def _(): return [bx(8, 9, .8, plaster), bx(8.02, 1.2, .82, plasterD), bx(8.02, 1.2, .82, M('#4a4234'), 0, 7.8)] + arch(3, 3.4, .3, plasterD, 1.6, 2.6, 0, .45, 4.2)[:0] + [bx(1.6, 2.6, .05, M('#3a3a44'), 0, 4.6, .42), bx(1.8, .2, .2, plasterD, 0, 4.4, .45)], []
@piece('AR_mnd_wall', 'arena_mender', '8 x 6 dug wall', ['whole'], 'Dug earth wall shored with planks and props, a lamp bracket, sludge weeping from a seam.')
def _(): return [bx(8, 6, 1, M('#4e3c2c')), *[bx(.25, 6, .25, woodD, x, 0, .55) for x in (-3.6, -1.2, 1.2, 3.6)], bx(8, .3, .3, woodD, 0, 5.6, .55), P(seg((2, 4, .52), (2.2, 0, .52), .12, .05, 4), sludge), bx(.3, .3, .3, lampG, -2.4, 3.2, .7)], []
@piece('AR_chd_wall', 'arena_chandler', '8 x 7 substation wall', ['whole'], 'Brick substation wall with iron ribs, insulators and a dead switchboard panel.')
def _(): return [bx(8, 7, .8, M('#5a3e34')), *[bx(.3, 7, .3, iron, x, 0, .5) for x in (-3.8, 0, 3.8)], bx(2.4, 2, .1, iron, -1.9, 1.6, .45), *[cyl(.08, .3, M('#d8d0c0'), x, 5.6, .55, n=6) for x in (-2.5, -1.5, 1.5, 2.5)]], []
@piece('AR_cas_wall', 'arena_cassius', '8 x 12 moon-stone wall', ['whole'], 'The false moon\'s inner wall: pale gold stone in curved courses with dark seams, no windows.')
def _(): return [bx(8, 12, 1.2, moonSD)] + [bx(8.02, .12, 1.22, M('#3a2e1e'), 0, y) for y in (2.5, 5.2, 8.1)] + [bx(.05, 12, 1.22, seamG, 2.3, 0)], []

# ---- combat's BossArenaChemistry stand-ins (12/04): ReliefTable, Cauldron, Awning, Bale, Watchtower, ShieldRow get their own pieces
@piece('AR_alm_cauldron', 'arena_almoner', '1.6 across, 1.3 tall', ['full (steaming)', 'broken (spilled)'], 'The relief hall\'s soup cauldron on a fire ring.')
def _(): return [P(prism(10, .9, .9, .25), stoneD)] + [rock(.25, stoneD, math.cos(a) * .8, .2, math.sin(a) * .8, 20 + k, .6) for k, a in enumerate(np.linspace(0, 6.28, 7)[:-1])], [Node('pot', parts=[cyl(.75, .9, iron, 0, .35, n=12, r1=.65), P(prism(12, .78, .78, .08), ironL, (0, 1.25, 0)), cyl(.7, .02, M('#5a4a2a'), 0, 1.2, n=12)]), Node('broken', parts=[cyl(.7, .8, iron, .5, .4, 0, n=12, rz=80), P(prism(12, 1.4, 1.4, .01), M('#5a4a2a'), (1.2, .01, 0))])]
@piece('AR_shp_awning', 'arena_shepherd', '4 x 3, 2.8 high', ['whole', 'broken'], 'A drover\'s awning on poles over the pens: torn canvas, a lamp hook.')
def _(): return [], [Node('awning', parts=[bx(.12, 2.8, .12, woodD, x, 0, z) for x in (-1.9, 1.9) for z in (-1.4, 1.4)] + [bx(4.2, .05, 3.2, M('#6a5a44'), 0, 2.75, 0, rx=6), bx(1.2, .05, 1, M('#4a3e30'), 1.2, 2.6, 1.6, rx=50)]), Node('broken', parts=[bx(.12, 2.8, .12, woodD, -1.9, 0, -1.4), bx(.12, 2.8, .12, woodD, 1.4, 0, .6, rz=75), bx(4, .05, 3, M('#6a5a44'), .3, .3, 0, rz=12)])]
@piece('AR_shp_bale', 'arena_shepherd', '1.4 x 1 x 1', ['whole', 'burning', 'ash'], 'A hay bale bound in twine (fodder for the pens).')
def _(): return [], [Node('bale', parts=[bx(1.4, 1, 1, M('#a8905a')), bx(1.42, .06, 1.02, M('#6a5a3a'), 0, .3), bx(1.42, .06, 1.02, M('#6a5a3a'), 0, .7)]), Node('ash', parts=[bx(1.2, .1, .9, M('#5a5450'))])]
@piece('AR_shp_watchtower', 'arena_shepherd', '3 x 3, 7 tall', ['standing', 'broken'], 'A rough timber watchtower over the pens, a lookout platform and a ladder.')
def _(): return [], [Node('tower', parts=[bx(.2, 6, .2, woodD, x, 0, z) for x in (-1.3, 1.3) for z in (-1.3, 1.3)] + [bx(3, .15, 3, wood, 0, 5.8), bx(3, 1, .08, woodD, 0, 5.95, 1.46), bx(3, 1, .08, woodD, 0, 5.95, -1.46), bx(3.4, .1, 3.4, M('#4a3e30'), 0, 7.2)] + [bx(.12, 1.3, .12, woodD, x, 5.95, z) for x in (-1.3, 1.3) for z in (-1.3, 1.3)] + [bx(.5, .05, .05, woodL, 0, .4 + .45 * i, 1.6) for i in range(12)]), Node('broken', parts=[bx(.2, 3, .2, woodD, x, 0, z) for x in (-1.3, 1.3) for z in (-1.3, 1.3)] + [bx(3, .15, 3, wood, .8, .4, .5, rz=30)])]
@piece('AR_wade_shield_row', 'arena_wade', '6 x 2.2 row of shields', ['standing', 'broken (shatter slam gap)'], 'One of Wade\'s shield rows: shields locked edge to edge, braced by the men behind (the men are not modelled here).')
def _():
    sh = M('#4a5a6a'); rim = M('#8a8e96')
    row = [bx(.85, 1.6, .1, sh, -2.55 + .85 * i, .3, 0) for i in range(7)] + [bx(.87, .08, .12, rim, -2.55 + .85 * i, y, 0) for i in range(7) for y in (.3, 1.9)] + [P(ellipsoid(.12, .12, .05, 3, 6), rim, (-2.55 + .85 * i, 1.1, .07)) for i in range(7)]
    return [], [Node('row', parts=row), Node('broken', parts=[bx(.85, 1.6, .1, sh, -2.55 + .85 * i, .05, .5, rx=80) for i in (2, 3, 4)] + [bx(.85, 1.6, .1, sh, -2.55 + .85 * i, .3, 0) for i in (0, 1, 5, 6)])]

# ---- story thread's props (12/04): exits, dropped things and the beats' last images
@piece('AR_alm_kitchen_door', 'arena_almoner', '1.6 x 2.6 door in a wall', ['shut', 'open (swung)'], 'The relief kitchen door the Almoner leaves through.')
def _(): return [bx(.25, 2.8, .4, plasterD, -.95), bx(.25, 2.8, .4, plasterD, .95), bx(2.15, .3, .4, plasterD, 0, 2.6)], [Node('leaf', parts=[bx(1.6, 2.55, .08, woodD), bx(.08, .08, .12, iron, .6, 1.2, .06)]), Node('swung', (-.8, 0, 0), [bx(.08, 2.55, 1.6, woodD, 0, 0, .8)])]
@piece('AR_alm_ladle', 'arena_almoner', '0.6 long', ['dropped'], 'The dropped relief ladle, soup still in the bowl.')
def _(): return [P(ellipsoid(.08, .04, .08, 3, 7), ironL, (0, .04, 0)), bx(.5, .02, .03, ironL, .28, .05, 0, rz=8), P(prism(8, .06, .06, .01), M('#6a5a3a'), (0, .07, 0))], []
@piece('AR_mnd_tunnel_flood', 'arena_mender', '4 wide tunnel mouth', ['dry', 'flooding'], 'The escape tunnel he leaves by; flooding raises black water in its mouth.')
def _(): return [bx(.5, 3.2, .6, stoneD, -2.2), bx(.5, 3.2, .6, stoneD, 2.2), bx(4.9, .5, .6, stoneD, 0, 3), bx(3.9, 3, .1, M('#0c0a0e'), 0, 0, -.6)], [Node('flood', parts=[bx(3.9, .02, 5, M('#1a1a22'), 0, .9, 2), bx(3.9, .9, .05, M('#22222c'), 0, 0, 4.5)])]
@piece('AR_mnd_apron', 'arena_mender', '0.8 x 1.1 cloth', ['laid'], 'The Mender\'s apron laid over the rim of a tank (sits on AR_mnd_vat at 1.8 m).')
def _(): return [bx(.8, .03, .5, M('#8a8270'), 0, 1.86), bx(.8, .7, .03, M('#7a725e'), 0, 1.2, 1.02, rx=-6), bx(.5, .3, .02, M('#3a2a2a'), .1, 1.25, 1.04)], []
@piece('AR_rdr_written_door', 'arena_reader', '2 x 3 door', ['plain', 'written (glow)', 'opening'], 'The door the Reader writes into the wall: plain stone until written, then glowing script, then it swings.')
def _(): return [bx(.3, 3.3, .5, stoneD, -1.15), bx(.3, 3.3, .5, stoneD, 1.15), bx(2.6, .3, .5, stoneD, 0, 3.1)], [Node('leaf', parts=[bx(2, 3.05, .15, stone)]), Node('glow', parts=[bx(.06, .5 + .3 * (k % 3), .02, priestC['reader'], -.7 + .2 * k, .9, .09) for k in range(8)]), Node('swung', (-1, 0, 0), [bx(.15, 3.05, 2, stone, 0, 0, 1)])]
@piece('AR_rdr_aisle', 'arena_reader', '0.8 x 3 x 4 on a floor rail', ['open', 'shut (moved)'], 'A rolling stack on an iron floor rail; the fight slides it shut (the code moves it, the rail stays).')
def _(): return [bx(.12, .04, 9, iron, x, 0, 2.5) for x in (-.3, .3)], [Node('stack', parts=[bx(.8, 3, 4, woodD, 0, .1), bx(.7, .04, 3.9, wood, 0, 1.1), bx(.7, .04, 3.9, wood, 0, 2.1)] + [bx(.6, .7, .1, M(c), 0, y + .05, -1.8 + .3 * i) for y in (.25, 1.15, 2.15) for i, c in enumerate(['#5a2a24', '#3a4a3a', '#4a3a2a', '#2a2a3a'] * 3)])]
@piece('AR_rdr_book_open', 'arena_reader', '0.6 x 0.4', ['left behind'], 'The Reader\'s own book left open on the floor.')
def _(): return [bx(.3, .04, .42, M('#3a2420'), -.15, 0, 0, rz=-6), bx(.3, .04, .42, M('#3a2420'), .15, 0, 0, rz=6), bx(.27, .02, .38, paper, -.14, .04, 0, rz=-6), bx(.27, .02, .38, paper, .14, .04, 0, rz=6)], []
@piece('AR_chd_mains_switch', 'arena_chandler', '0.8 x 1.8 cabinet', ['on', 'pulled'], 'The substation mains switch: a knife lever in an iron cabinet.')
def _(): return [bx(.8, 1.6, .4, iron), bx(.7, .6, .05, ironL, 0, .8, .2)], [Node('lever', (0, 1.1, .3), [bx(.06, .5, .06, brass, 0, 0, 0, rx=-20), bx(.2, .08, .08, cloth_dk, 0, .48, -.17)]), Node('pulled', (0, 1.1, .3), [bx(.06, .5, .06, brass, 0, -.45, 0, rx=200), bx(.2, .08, .08, cloth_dk, 0, -.5, .17)])]
@piece('AR_chd_tether', 'arena_chandler', 'anchor + 14 m line to a rooftop', ['taut', 'cut (slack)'], 'A tether line from a floor anchor up to the rooftops (her escape and the lamps\' feed).')
def _(): return [bx(.5, .4, .5, iron), P(prism(6, .1, .1, .5), brass, (0, .4, 0))], [Node('line', parts=[bx(.05, .05, 15, M('#2a2a2e'), 0, 5.4, 6.8, rx=-27)]), Node('cut', parts=[bx(.05, .05, 3, M('#2a2a2e'), .3, .05, 1.5, ry=12)])]
@piece('AR_chd_ledger', 'arena_chandler', '0.4 x 0.3', ['left behind'], 'The Chandler\'s ledger dropped face down, its tally of drunk lamps.')
def _(): return [bx(.42, .05, .3, M('#4a3020'), 0, 0, 0, ry=18), bx(.4, .03, .28, paperD, .03, -.02, .02, ry=22)], []
@piece('AR_cas_coat', 'arena_cassius', '0.7 x 0.5 folded', ['folded'], 'Cassius\'s long coat folded on the step before he fights: dark wool, silver clasp.')
def _(): return [bx(.7, .12, .5, M('#24222a')), bx(.68, .08, .46, M('#2e2a34'), 0, .12), bx(.08, .03, .08, M('#c8ccd4'), .2, .21, .1)], []
@piece('AR_cas_kneel_ring', 'arena_cassius', '4 across ring by the door', ['quiet', 'kneeling (a spared priest)'], 'The ring of worn stone by the seal door where spared priests kneel.')
def _(): return [P(prism(20, 2, 2, .06), moonSD), P(prism(20, 1.6, 1.6, .07), moonS)] + [bx(.6, .08, .4, cloth_dk, math.cos(a) * 1.2, .07, math.sin(a) * 1.2, ry=-math.degrees(a)) for a in np.linspace(0, 2 * math.pi, 6)[:-1]], [Node('glow', parts=[P(prism(20, 1.9, 1.9, .02), M('#e8d8a8', emit='#c8b070'), (0, .09, 0))])]
@piece('AR_cas_overtime_yard', 'arena_cassius', '8 x 8 farmyard tile', ['living', 'greying (Overtime)'], 'The Overtime farmyard on the outskirts: mud, straw, a trough and a broken fence; greying lays dead ash-grey over it.')
def _(): return [bx(8, .2, 8, mud, 0, -.2), bx(1.6, .5, .6, woodD, 2, 0, -2.5)] + [bx(.05, .02, .5, M('#a8905a'), (k * 1.37) % 7 - 3.5, .01, (k * 2.11) % 7 - 3.5, ry=k * 41) for k in range(30)] + [bx(.12, 1.1, .12, woodD, -3.8, 0, z) for z in (-3.8, -1.3, 1.3, 3.8)] + [bx(.08, .1, 2.6, wood, -3.8, .8, z) for z in (-2.5, 2.5)], [Node('grey', parts=[bx(8.02, .02, 8.02, M('#7a7874'), 0, .02), bx(1.62, .52, .62, M('#6a6864'), 2, 0, -2.5)])]

# ======================= Warden captains' last duels (12/04, Warden_rivals_v1_OPTION.md) =======================
K = 'duel'
cobD, cobL = M('#3a3a3e'), M('#4a4a4e')
@piece('DU_ysg_plaza', K, '8 x 8 tile', ['worn'], 'Plaza flagstones at the plaza\'s edge (Choke 4), where Ysgar names the day.')
def _(): return flags(8, 8, stone, stoneL, s=2), []
@piece('DU_ysg_bell_frame', K, '3 x 5.5 frame', ['still', 'ringing'], 'The plaza bell on a timber frame: "At the plaza, when the bell rings."')
def _(): return [bx(.3, 5.2, .3, woodD, x) for x in (-1.3, 1.3)] + [bx(3, .3, .4, woodD, 0, 5.1), bx(.08, .5, .08, iron, 0, 4.6)], [Node('bell', parts=[cyl(.55, .9, M('#6a5a3a'), 0, 3.7, n=12, r1=.3)]), Node('rings', parts=[P(prism(16, 1.2, 1.2, .02), M('#e8d8a8', emit='#c8b070'), (0, 4.1, 0), rx=90)])]
@piece('DU_ysg_standoff_ring', K, '14 across ring', ['marked'], 'The ring the pack stands off on: a wide circle scored into the stones, the pack\'s spear-butts marking it.')
def _(): return [bx(1.2, .02, .12, ink, math.cos(a) * 7, .01, math.sin(a) * 7, ry=-math.degrees(a) + 90) for a in np.linspace(0, 6.28, 37)[:-1]] + [bx(.06, 1.6, .06, woodD, math.cos(a) * 7.6, 0, math.sin(a) * 7.6, rx=6) for a in np.linspace(0, 6.28, 9)[:-1]], []
@piece('DU_ysg_cloth_post', K, '0.3 x 2.4 post', ['bare', 'tied (his cloth)'], 'A hitching post at the plaza edge; after Ysgar falls worthy, his cloth can be tied here.')
def _(): return [bx(.25, 2.2, .25, woodD), bx(.5, .12, .3, woodD, 0, 2.1)], [Node('glow', parts=[bx(.28, .25, .28, M('#8a7a5a'), 0, 1.6), bx(.12, .7, .02, M('#8a7a5a'), .1, .9, .15, rz=6)])]
@piece('DU_hes_street', K, '8 x 8 tile', ['dark'], 'An unlit district street: wet black cobbles, no lamp burning.')
def _(): return flags(8, 8, cobD, cobL, s=1) + [P(prism(10, .7, .7, .01), M('#22222a'), (x, .005, z)) for x, z in ((-2, 1), (2.5, -2), (.5, 3))], []
@piece('DU_hes_dead_lamp', K, '0.6 x 4.5 lamp post', ['dead'], 'A Lumen Ring lamp post gone out in the dark districts, glass cracked.')
def _(): return [bx(.18, 4, .18, iron), bx(.6, .7, .6, M('#2a2a30'), 0, 4), bx(.7, .1, .7, iron, 0, 4.7), bx(.4, .2, .4, M('#3a3a44'), 0, 0)], []
@piece('DU_hes_trophy_post', K, '0.4 x 3 spear', ['hung'], 'A spear driven into the street with torn Guardsmen tabards hung from it: Hessa\'s count.')
def _(): return [bx(.06, 3, .06, woodD, 0, 0, 0, rz=4)] + [bx(.5, .7 + .1 * k, .02, M('#2a4a7a' if k % 2 else '#1e3458'), .1, 2.2 - .45 * k, .05 * k, ry=40 * k) for k in range(4)], []
@piece('DU_hes_horn', K, '0.6 bone horn', ['carried (hidden)', 'dropped'], 'Hessa\'s Herald horn on the cobbles once she drops it and fights alone.')
def _(): return [], [Node('dropped', parts=[P(seg((-.25 + .1 * i, .06, .03 * i * i), (-.15 + .1 * i, .06, .03 * (i + 1) ** 2), .07 - .01 * i, .06 - .01 * i, 6), M('#d8ccb4')) for i in range(5)])]
@piece('DU_kor_gate', K, '6 x 5 district gate', ['held', 'broken (he fell)'], 'The district gate Korrund holds in the District Price: stone posts, an iron gate leaf behind him.')
def _(): return [bx(1.2, 5.5, 1.2, stoneD, x) for x in (-3.6, 3.6)] + [bx(8.4, 1, 1.2, stoneD, 0, 5.2)], [Node('leaf', parts=[bx(.12, 4.6, .1, iron, x, 0, -.3) for x in np.linspace(-2.8, 2.8, 12)] + [bx(6, .15, .12, iron, 0, y, -.3) for y in (1, 2.6, 4.2)]), Node('broken', parts=[bx(6, .15, 4.6, iron, 0, .1, 2, rx=4)])]
@piece('DU_kor_shield_wall', K, '4 x 1.6 planted shields', ['standing'], 'His band\'s tower shields planted edge to edge either side of the gate.')
def _(): return [bx(.85, 1.6, .1, M('#30302e'), -1.5 + i, 0, 0, rx=-6) for i in range(4)] + [P(ellipsoid(.05, .05, .03, 2, 5), M('#8a8478'), (-1.5 + i, 1.3, .06)) for i in range(4)], []
@piece('DU_kor_beacon', K, '1.2 x 3 district beacon', ['dark', 'lit (district lost)'], 'The district beacon by the gate: it lights when the counter runs out and the district is lost.')
def _(): return [bx(.4, 2.4, .4, stoneD), cyl(.6, .4, iron, 0, 2.4, n=8, r1=.45)], [Node('glow', parts=[P(prism(6, .4, .1, .8), M('#ff8a2a', emit='#e8601a'), (0, 2.8, 0))])]

# ======================= assembled arenas =======================
DUEL = {
    'AR_duel_ysgar': [('DU_ysg_plaza', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('DU_ysg_standoff_ring', 0, 0, 0), ('DU_ysg_bell_frame', 0, 13, 0), ('DU_ysg_cloth_post', 9, -9, 0), ('AR_alm_pillar', -12, 12, 0), ('AR_alm_pillar', 12, 12, 0)],
    'AR_duel_hessa': [('DU_hes_street', x, z, 0) for x in (-4, 4) for z in (-12, -4, 4, 12)] + [('DU_hes_dead_lamp', x, z, 0) for x in (-7, 7) for z in (-10, 0, 10)] + [('DU_hes_trophy_post', -3, 11, 0), ('DU_hes_horn', 1.5, 2, 30)] + [('LU_old_wall_window' if k % 3 == 1 else 'LU_old_wall_door' if k % 5 == 3 else 'LU_old_wall_plain', x, -15 + 3 * k, y) for x, y in ((-8.3, 90), (8.3, -90)) for k in range(11)],
    'AR_duel_korrund': [('DU_ysg_plaza', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('DU_kor_gate', 0, 12, 0), ('DU_kor_shield_wall', -6.5, 11, 0), ('DU_kor_shield_wall', 6.5, 11, 0), ('DU_kor_beacon', 10, 13, 0)],
}
ARENAS = {   # arena -> [(piece, x, z, yaw)]; floor tiles fill a square; centre is where the boss starts, the door is at -Z
    'AR_almoner_arena': [('AR_alm_floor', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('AR_alm_pillar', x, z, 0) for x in (-10, 10) for z in (-10, 0, 10)]
        + [('AR_alm_table', -6, z, 0) for z in (-6, 6)] + [('AR_alm_table', 6, z, 0) for z in (-6, 6)] + [('AR_alm_ledger', 0, 12, 180), ('AR_alm_coins', 0, 0, 0)]
        + [('AR_alm_hostage', x, z, 0) for x, z in ((-8, 3), (8, 3), (0, 9))] + [('AR_alm_banner', x, 15.6, 180) for x in (-6, 6)] + [('AR_alm_kitchen_door', 0, 15.7, 180), ('AR_alm_ladle', -5, -4.6, 30)],
    'AR_shepherd_arena': [('AR_shp_ground', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('AR_shp_pen_gate', x, 14, 180) for x in (-8, 0, 8)]
        + [('AR_shp_fence', x, 14, 0) for x in (-12, -4, 4, 12)] + [('AR_shp_fence', s * 16, z, 90) for s in (-1, 1) for z in (-12, -4, 4, 12)] + [('AR_shp_chain_post', 10, 6, 0), ('AR_shp_trough', -10, 6, 0), ('AR_shp_crook_rack', -14, -10, 90)],
    'AR_mender_arena': [('AR_mnd_floor', x, z, 0) for x in (-8, 0, 8) for z in (-8, 0, 8)] + [('AR_mnd_pool', x, z, 0) for x, z in ((-6, 4), (6, 4), (0, -6))] + [('AR_mnd_vat', x, 10, 0) for x in (-6, -2, 2, 6)]
        + [('AR_mnd_table', 0, 3, 0), ('AR_mnd_cage', -9, -2, 0), ('AR_mnd_cage', 9, -2, 0), ('AR_mnd_rack', -11, 6, 90), ('AR_mnd_rack', 11, 6, -90), ('AR_mnd_tunnel_flood', -6, -11.5, 0), ('AR_mnd_apron', 2, 10, 0)],
    'AR_reader_arena': [('AR_rdr_floor', x, z, 0) for x in (-8, 0, 8) for z in (-8, 0, 8)] + [('AR_rdr_shelf', x, z, 90) for x in (-11, 11) for z in (-8, -4, 0, 4, 8)] + [('AR_rdr_shelf', x, 11.5, 0) for x in (-6, -2, 2, 6)]
        + [('AR_rdr_lectern', 0, 8, 180), ('AR_rdr_written_door', 0, 15, 180), ('AR_rdr_aisle', -6, -4, 0), ('AR_rdr_aisle', 6, -4, 0), ('AR_rdr_book_open', 1.5, 7, 0), ('AR_rdr_ladder', -9.5, 2, 90), ('AR_rdr_seal_ring', 0, 0, 0)],
    'AR_chandler_arena': [('AR_chd_floor', x, z, 0) for x in (-8, 0, 8) for z in (-8, 0, 8)] + [('AR_chd_mains_lamp', x, z, 0) for x in (-10, 10) for z in (-8, 0, 8)] + [('AR_chd_transformer', x, 11, 0) for x in (-7, 7)]
        + [('AR_chd_lamp_drink', 0, 10, 0), ('AR_chd_cable', -4, 11.5, 0), ('AR_chd_cable', 4, 11.5, 0), ('AR_chd_dawn_ring', 0, 0, 0), ('AR_chd_mains_switch', 9, 11, 180), ('AR_chd_tether', -12, -12, 0), ('AR_chd_tether', 12, -12, 0), ('AR_chd_ledger', 1, 8.5, 0)],
    'AR_cassius_landing': [('AR_cas_floor', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('AR_cas_door_seal', 0, 16, 180), ('AR_cas_seam', -10, 15, 0), ('AR_cas_five_lights', 0, 0, 0)]
        + [('AR_cas_pillar', x, z, 0) for x, z in ((-6, 6), (6, 6), (-9, -3), (9, -3), (0, -8))] + [('AR_cas_priest_light', math.cos(a) * 13, math.sin(a) * 13, 0) for a in np.linspace(.3, 2 * math.pi + .3, 6)[:-1]]
        + [('AR_cas_kneel_ring', 7, 12, 0), ('AR_cas_coat', -2.5, 14.2, 0)],
    'AR_cassius_overtime': [('AR_cas_overtime_yard', x, z, 0) for x in (-12, -4, 4, 12) for z in (-12, -4, 4, 12)] + [('AR_cas_rite_point', 0, 0, 0), ('AR_shp_trough', -6, 8, 30), ('AR_shp_bale', 7, -6, 15), ('AR_shp_bale', 8.6, -5.4, 70), ('AR_shp_awning', 9, 9, 0)],
}

def ring(piece, half=16, skip_back=False):
    out = [(piece, x, half, 180) for x in (-12, -4, 4, 12)] + [(piece, s * half, z, -90 * s) for s in (-1, 1) for z in (-12, -4, 4, 12)]
    return out + ([] if skip_back else [(piece, x, -half, 0) for x in (-12, 12)])   # the way in at -Z stays open
ARENAS.update(DUEL)
ARENAS['AR_almoner_arena'] += ring('AR_alm_wall'); ARENAS['AR_mender_arena'] += [(p, x * .75, z * .75, y) for p, x, z, y in ring('AR_mnd_wall')]
ARENAS['AR_chandler_arena'] += [(p, x * .75, z * .75, y) for p, x, z, y in ring('AR_chd_wall')]; ARENAS['AR_cassius_landing'] += [(p, x, z, y) for p, x, z, y in ring('AR_cas_wall') if not (p and abs(z - 16) < .1 and abs(x) < 5)]

def build_arena(name):
    byid = {p['id']: p for p in PIECES}; kids = []
    for i, (pid, x, z, yaw) in enumerate(ARENAS[name]):
        parts, ch = byid[pid]['fn'](); n = Node(f'{pid}_{i:02d}', (0, 0, 0), parts, ch)
        if yaw: _rot_node(n, rotm(0, yaw, 0))
        n.t = n.t + np.array([x, 0, z], float); kids.append(n)
    return Node(name, children=kids, extras={'kit': 'arena', 'layout': 'ARENAS in arena_models.py', 'note': 'boss starts at the centre, the way in is at -Z'})
