"""Ramiris regional environment pieces v1 (DRAFT, art thread, 2026-12-04): the dress for the weather thread's climate zones.
RG_<zone>_* pieces register into level_models.PIECES (kit 'region_<zone>'), so they share the piece manifest, the fetch script
and the Godot check. SKY_* are the two moons (unit radius, the game scales and places them).
Zones (overworld.json places): ice range (W-NW), Frostshatter peaks (far SE, the White Wall), north lakes and the Mire
(Twin Mirrors and the wet ground round it), Azure coast (south, sea on the horizon), the Endless Reach (NE plains, farms).
Metres, Y up, origin at the ground centre. Trees are 9-16 m and get scattered by ClimateDress as MultiMeshes, so every
piece here is one static mesh (no movers). Colours stay in the Workshop toon bands; Cult-free, living land stays natural."""
import math, random
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, shard, piece

def rnd(seed): return random.Random(seed)
def blob(rx, ry, rz, m, x=0, y=0, z=0, seed=1, j=.25, rings=4, segs=7):
    """a lumpy ellipsoid sitting on y (rocks, bushes, mounds)"""
    V, F = ellipsoid(rx, ry, rz, rings, segs); r = rnd(seed)
    V = V * np.array([[1 + (r.random() - .5) * j] for _ in V]); return Part((V, F), m, (x, y + ry * .55, z))
def cone(r, h, m, x=0, y=0, z=0, n=7, rot=0.0, sx=1.0, sz=1.0): return Part(prism(n, r, 0, h, sx, sz, rot), m, (x, y, z))
def trunk(h, r0, r1, m, x=0, z=0, lean=(0, 0), n=6): return P(seg((x, 0, z), (x + lean[0], h, z + lean[1]), r0, r1, n), m)

# ---------------------------------------------------------------- palettes (toon bands)
IR = dict(snow='#eef3f8', snowS='#c4d2e2', ice='#9fcbe8', iceD='#5f8fc0', iceL='#dcefff', pine='#2f4a3e', pineD='#22382f', bark='#4a3a30', rock='#7a7a80', rockD='#55565e')
FS = dict(glass='#e8eef8', glassV='#c8c0e8', glassD='#8a86b0', white='#f2f0ea', whiteD='#cfcbc0', calc='#e0dcd2', calcD='#a8a49a', vein='#b8a8ff')
MR = dict(water='#3a5a5a', reed='#7a7a40', reedD='#5a5a30', cat='#5a3a24', moss='#4a6a3a', mossD='#33502c', mud='#4a3e30', will='#5a7a44', willD='#3e5a32', bark='#4a3e34', snag='#6a6258', lily='#4e7a3e', bloom='#e8d8e0', plank='#7a5e40', plankD='#5a4430')
AZ = dict(sand='#e0d0a8', sandD='#c0ac84', rock='#8a8478', rockD='#6a645a', rockL='#a8a294', coral='#e88a7a', coralL='#f0b0a0', teal='#3a9a9a', pine='#3e5e3e', pineD='#2c462e', bark='#6a5040', drift='#b0a898', driftD='#8a8274', grass='#a8a860', kelp='#4a5a2e')
RE = dict(grass='#8a9a4a', grassD='#6a7a3a', wheat='#d8b860', wheatD='#b8963e', oak='#4e6a34', oakD='#3a5228', oakL='#6a8a42', bark='#5a4632', hay='#d0b060', hayD='#a88a44', stone='#9a948a', stoneD='#76706a', flower='#e8c040', red='#b84a3a')
def mats(d): return {k: M(v) for k, v in d.items()}
ir, fs, mr, az, re_ = mats(IR), mats(FS), mats(MR), mats(AZ), mats(RE)
fs_glow = M('#b8a8ff', emit='#9a88ff')

NOTE = ' Static, scattered by ClimateDress (one MultiMesh per cell and piece).'

# ================================================================ ice range (W-NW): snow firs, ice spires, drifts
def fir(H, r, tiers, m1, m2, snow, bark, seed=1):
    ps = [trunk(H * .3, r * .08, r * .06, bark)]; rr = rnd(seed)
    for i in range(tiers):
        y = H * (.18 + .72 * i / tiers); rad = r * (1 - .7 * i / tiers) * (1 + (rr.random() - .5) * .12); h = H * .34
        ps.append(cone(rad, h, m1 if i % 2 == 0 else m2, 0, y, 0, n=7, rot=i * .5))
        if snow: ps.append(cone(rad * .72, h * .45, snow, 0, y + h * .52, 0, n=7, rot=i * .5 + .2))
    return ps
@piece('RG_ice_fir_snow', 'region_ice_range', '5 x 14', ['static'], 'Snow-laden fir, five tiers, white caps on each tier.' + NOTE)
def _(): return fir(14, 2.6, 5, ir['pine'], ir['pineD'], ir['snow'], ir['bark'], 3), []
@piece('RG_ice_fir_bare', 'region_ice_range', '3.6 x 11', ['static'], 'Wind-stripped fir, thin and dark, little snow (the high slopes).' + NOTE)
def _(): return fir(11, 1.8, 6, ir['pineD'], ir['pine'], None, ir['bark'], 5) + [cone(.5, 1.0, ir['snow'], 0, 10.4, 0, n=6)], []
@piece('RG_ice_spire', 'region_ice_range', '4 x 7', ['static', 'shattered (Thrum)'], 'Blue ice spires breaking out of a snow drift, glacier ice: light top, dark core.' + NOTE)
def _():
    r = rnd(7); ps = [blob(2.2, .9, 1.8, ir['snow'], seed=2)]
    for i in range(6):
        a = i * 1.05 + r.random() * .4; d = .4 + r.random() * 1.1; h = 2.5 + r.random() * 4.5
        ps.append(P(prism(5, .35 + r.random() * .3, 0, h), ir['ice'] if i % 2 else ir['iceL'], (math.cos(a) * d, .2, math.sin(a) * d), rx=(r.random() - .5) * 24, rz=(r.random() - .5) * 24))
    ps.append(P(prism(5, .5, 0, 5.5), ir['iceD'], (0, .2, 0), rz=4))
    return ps, []
@piece('RG_ice_boulder_snow', 'region_ice_range', '3 x 1.8', ['static'], 'Granite boulder with a snow cap and a drift on its lee side.' + NOTE)
def _(): return [blob(1.5, 1.4, 1.3, ir['rock'], seed=11), blob(1.0, .7, .9, ir['rockD'], .9, 0, .6, seed=12), blob(1.3, .35, 1.1, ir['snow'], 0, 1.45, 0, seed=13), blob(1.6, .45, 1.0, ir['snowS'], -.6, 0, -1.3, seed=14)], []
@piece('RG_ice_drift', 'region_ice_range', '6 x 1', ['static', 'melted (Pyre)'], 'Wind-carved snow drift, crest on the windward side.' + NOTE)
def _(): return [blob(3, .7, 1.6, ir['snow'], seed=21, j=.15, segs=9), blob(2, .5, 1.0, ir['snowS'], 1.4, 0, .6, seed=22, j=.15)], []
@piece('RG_ice_cairn', 'region_ice_range', '1.2 x 2', ['static'], "Cutters' trail cairn: stacked flat stones, a strip of faded cloth.")
def _(): return [P(prism(6, .7 - i * .1, .62 - i * .1, .3), ir['rockD'] if i % 2 else ir['rock'], (0, i * .3, 0), ry=i * 20) for i in range(6)] + [bx(.05, .7, .3, M('#8a3a34'), .3, 1.4, 0, rz=10)], []

# ================================================================ Frostshatter peaks and the White Wall (far SE)
@piece('RG_fs_shard_cluster', 'region_frostshatter', '5 x 9', ['static'], 'Glassy shatter-ice crystals, pale violet core, a faint inner vein (the place where the edge storm rings the ice).' + NOTE)
def _():
    r = rnd(31); ps = []
    for i in range(9):
        a = r.random() * 6.28; d = r.random() * 1.8; h = 2 + r.random() * 7
        ps.append(P(prism(4, .3 + r.random() * .45, .05, h, rot=r.random()), [fs['glass'], fs['glassV'], fs['glassD']][i % 3], (math.cos(a) * d, 0, math.sin(a) * d), rx=(r.random() - .5) * 40, rz=(r.random() - .5) * 40))
    ps.append(P(prism(4, .12, 0, 5), fs_glow, (0, .1, 0), rz=6))
    return ps, []
@piece('RG_fs_calcified_tree', 'region_frostshatter', '4 x 8', ['static'], 'A dead tree turned to white stone by the edge storm (calcification): bare forked limbs, no leaves.' + NOTE)
def _():
    ps = [trunk(4.2, .45, .3, fs['calc'], lean=(.3, 0))]; r = rnd(41)
    for i in range(6):
        y = 2.4 + r.random() * 2; a = r.random() * 6.28; L = 1.5 + r.random() * 2.2
        p0 = (.2, y, 0); p1 = (.2 + math.cos(a) * L, y + 1.2 + r.random() * 1.6, math.sin(a) * L)
        ps.append(P(seg(p0, p1, .16, .05, 5), fs['calc'] if i % 2 else fs['calcD']))
    ps.append(blob(1.2, .4, 1.0, fs['whiteD'], seed=42))
    return ps, []
@piece('RG_fs_white_slab', 'region_frostshatter', '8 x 12', ['static'], 'A leaning slab of the White Wall: chalk-white stone, glassy crust on the top edge.' + NOTE)
def _(): return [bx(7, 12, 2, fs['white'], 0, 0, 0, rz=8), bx(7.2, .6, 2.1, fs['glass'], -.85, 11.7, 0, rz=8), bx(5, 6, 1.6, fs['whiteD'], 3, 0, 1.4, rz=-5), P(prism(4, .4, 0, 3), fs['glassV'], (-2.5, 12, 0))], []
@piece('RG_fs_floe', 'region_frostshatter', '5 x 0.6', ['static'], 'Cracked ice floe plates, tilted against each other.' + NOTE)
def _(): return [P(prism(6, 1.8, 1.7, .4, rot=.3), fs['glass'], (0, 0, 0), rx=4), P(prism(5, 1.2, 1.1, .35), fs['glassV'], (2.1, 0, .6), rz=-14), P(prism(5, 1.0, .9, .3), fs['glassD'], (-1.9, 0, -.8), rx=-12)], []

# ================================================================ north lakes and the Mire
@piece('RG_mire_willow', 'region_mire', '9 x 10', ['static', 'burning', 'burnt'], 'Weeping willow: short bent trunk, crown of hanging fronds.' + NOTE)
def _():
    ps = [trunk(4.5, .6, .4, mr['bark'], lean=(.6, .2)), P(seg((.6, 4.3, .2), (2.4, 6.5, .6), .3, .15, 5), mr['bark']), P(seg((.6, 4.3, .2), (-1.6, 6.2, -.4), .3, .15, 5), mr['bark'])]
    ps.append(blob(3.6, 2.2, 3.4, mr['will'], .4, 5.2, .2, seed=51))
    r = rnd(52)
    for i in range(14):
        a = i / 14 * 6.28; d = 2.8 + r.random() * .9
        ps.append(P(prism(4, .55, .25, 4.8, sz=.4, rot=a), mr['willD'] if i % 2 else mr['will'], (.4 + math.cos(a) * d, 1.6 + r.random() * .8, .2 + math.sin(a) * d)))
    return ps, []
@piece('RG_mire_snag', 'region_mire', '3 x 8', ['static', 'burning', 'burnt'], 'Drowned dead tree standing in the bog: grey bark, two broken limbs, moss collar.' + NOTE)
def _(): return [trunk(7, .4, .18, mr['snag'], lean=(-.4, .3)), P(seg((-.2, 4.6, .15), (1.6, 6.2, .2), .14, .05, 5), mr['snag']), P(seg((-.25, 5.6, .2), (-1.4, 6.6, -.3), .12, .04, 5), mr['snag']), blob(.9, .5, .9, mr['moss'], seed=55)], []
@piece('RG_mire_reeds', 'region_mire', '3 x 2', ['green', 'burning', 'ash', 'frozen'], 'Reed and cattail clump at the water line: flat blades plus brown cattail heads.' + NOTE)
def _():
    r = rnd(61); ps = []
    for i in range(22):
        a = r.random() * 6.28; d = r.random() * 1.3; h = 1.2 + r.random() * 1.0
        ps.append(P(prism(3, .05, 0, h, sz=.3, rot=a), mr['reed'] if i % 3 else mr['reedD'], (math.cos(a) * d, 0, math.sin(a) * d), rx=(r.random() - .5) * 20, rz=(r.random() - .5) * 20))
        if i % 4 == 0: ps.append(P(seg((math.cos(a) * d, h * .8, math.sin(a) * d), (math.cos(a) * d, h * .8 + .3, math.sin(a) * d), .05, .05, 5), mr['cat']))
    return ps, []
@piece('RG_mire_lily', 'region_mire', '3 x 0.1', ['static', 'frozen'], 'Lily pads with two pale flowers; floats on the water plane.' + NOTE)
def _():
    r = rnd(71); ps = []
    for i in range(8):
        a = r.random() * 6.28; d = r.random() * 1.3; ps.append(P(prism(9, .3 + r.random() * .2, .3, .03, rot=a), mr['lily'], (math.cos(a) * d, 0, math.sin(a) * d)))
    ps += [P(prism(6, .1, .03, .12), mr['bloom'], (.4, .03, .2)), P(prism(6, .1, .03, .12), mr['bloom'], (-.6, .03, -.5))]
    return ps, []
@piece('RG_mire_hummock', 'region_mire', '4 x 1', ['static'], 'Bog hummock: mud mound with a moss top and a few reeds.' + NOTE)
def _(): return [blob(2, .5, 1.7, mr['mud'], seed=81, j=.2), blob(1.7, .4, 1.4, mr['moss'], 0, .45, 0, seed=82), blob(1.0, .3, .8, mr['mossD'], .5, .55, .3, seed=83)] + [P(prism(3, .04, 0, 1.1, sz=.3, rot=i), mr['reed'], (-.8 + i * .3, .4, -.4)) for i in range(5)], []
@piece('RG_lake_jetty', 'region_mire', '2.4 x 8', ['whole', 'burning', 'burnt', 'frozen in'], 'Fishers\' plank jetty on posts, for the lake edge.' + NOTE)
def _(): return [bx(2.4, .12, .28, mr['plank'] if i % 2 else mr['plankD'], 0, .6, -3.8 + i * .3) for i in range(26)] + [cyl(.1, 1.6, mr['plankD'], x, -.8, z, n=6) for x in (-1.1, 1.1) for z in (-3.6, -1, 1.6, 3.9)], []

# ================================================================ Azure coast (south)
@piece('RG_coast_pine', 'region_coast', '6 x 10', ['static', 'burning', 'burnt'], 'Wind-bent maritime pine: leaning trunk, flat umbrella crown blown landward.' + NOTE)
def _(): return [P(seg((0, 0, 0), (1.2, 5, 0), .35, .25, 6), az['bark']), P(seg((1.2, 5, 0), (2.4, 8, .3), .25, .14, 6), az['bark']),
                 blob(3.0, .9, 2.4, az['pine'], 2.6, 7.6, .3, seed=91), blob(2.0, .7, 1.6, az['pineD'], 1.0, 7.3, -.6, seed=92), blob(1.6, .6, 1.4, az['pine'], 3.8, 8.0, .9, seed=93)], []
@piece('RG_coast_sea_stack', 'region_coast', '6 x 14', ['static'], 'Sea stack off the shore: layered rock, a pale guano top, a tide band at the foot.' + NOTE)
def _(): return [P(prism(7, 3.2, 2.2, 7, rot=.2), az['rock'], (0, -1, 0)), P(prism(7, 2.3, 1.4, 6, rot=.5), az['rockL'], (.2, 6, .1)), P(prism(7, 1.5, 1.2, .5, rot=.5), M('#e8e4d8'), (.25, 12, .1)), P(prism(7, 3.3, 3.25, 1.2, rot=.2), az['rockD'], (0, -1, 0))], []
@piece('RG_coast_dune_grass', 'region_coast', '3 x 1', ['green', 'burning', 'ash'], 'Dune with marram grass tufts.' + NOTE)
def _():
    r = rnd(101); ps = [blob(1.6, .5, 1.2, az['sand'], seed=102, j=.12)]
    for i in range(16):
        a = r.random() * 6.28; d = r.random() * 1.0; ps.append(P(prism(3, .04, 0, .7 + r.random() * .5, sz=.3, rot=a), az['grass'], (math.cos(a) * d, .5, math.sin(a) * d), rx=(r.random() - .5) * 30, rz=(r.random() - .5) * 30))
    return ps, []
@piece('RG_coast_driftwood', 'region_coast', '4 x 0.6', ['static', 'burning', 'burnt', 'wet'], 'Bleached driftwood log with a root fan, half in the sand.' + NOTE)
def _(): return [P(seg((-2, .2, 0), (1.8, .3, .2), .28, .2, 6), az['drift'])] + [P(seg((-2, .3, 0), (-2.6 + .1 * i, .5 + .3 * (i % 3), -.8 + .4 * i), .1, .03, 4), az['driftD']) for i in range(5)] + [blob(1.6, .15, .6, az['sandD'], 0, 0, 0, seed=105)], []
@piece('RG_coast_tide_rocks', 'region_coast', '4 x 1.2', ['dry', 'wet'], 'Tide-pool rocks with coral-pink crust and a teal pool between.' + NOTE)
def _(): return [blob(1.3, .8, 1.0, az['rock'], -.8, 0, 0, seed=111), blob(1.0, .6, .9, az['rockD'], 1.0, 0, .3, seed=112), blob(.7, .2, .6, az['coral'], -.6, .75, .2, seed=113), blob(.5, .15, .4, az['coralL'], 1.1, .6, .4, seed=114), P(prism(8, .7, .7, .05), az['teal'], (.1, .1, -.6))], []
@piece('RG_coast_kelp_line', 'region_coast', '4 x 0.2', ['static'], 'Strand line of dried kelp and shells at the high tide mark.' + NOTE)
def _(): return [P(seg((-2 + i * .5, .03, (i % 2) * .3), (-1.6 + i * .5, .03, (i % 3) * .2), .06, .04, 4), az['kelp']) for i in range(8)] + [P(ellipsoid(.06, .03, .05, 3, 5), M('#f0e8dc'), (-1.5 + i * .7, .03, .4)) for i in range(5)], []

# ================================================================ the Endless Reach (NE plains, farms)
@piece('RG_reach_oak', 'region_reach', '10 x 12', ['static', 'burning', 'burnt'], 'Broad field oak: short thick trunk, wide round crown in three tones.' + NOTE)
def _(): return [trunk(4.5, .7, .5, re_['bark']), P(seg((0, 3.8, 0), (2.2, 6.2, .4), .35, .2, 6), re_['bark']), P(seg((0, 3.8, 0), (-2.0, 6.0, -.5), .35, .2, 6), re_['bark']),
                 blob(4.2, 2.6, 3.9, re_['oak'], 0, 5.2, 0, seed=121), blob(2.6, 1.8, 2.4, re_['oakL'], 1.8, 7.0, .8, seed=122), blob(2.4, 1.6, 2.2, re_['oakD'], -2.2, 5.6, -.9, seed=123)], []
@piece('RG_reach_haystack', 'region_reach', '3 x 3', ['whole', 'burning', 'ash', 'wet'], 'Round haystack on a stone foot with a pole through the top (burns hot).' + NOTE)
def _(): return [P(prism(8, 1.5, 1.4, 1.6), re_['hay'], (0, .2, 0)), cone(1.45, 1.6, re_['hayD'], 0, 1.8, 0, n=8), P(prism(8, 1.6, 1.6, .2), re_['stoneD'], (0, 0, 0)), cyl(.05, 4, re_['bark'], 0, 0, 0, n=5)], []
@piece('RG_reach_wheat', 'region_reach', '4 x 1.1', ['ripe', 'burning', 'stubble'], 'A patch of standing wheat in rows (field filler).' + NOTE)
def _():
    r = rnd(131); ps = []
    for i in range(36):
        x = -1.8 + (i % 9) * .45 + r.random() * .1; z = -1.5 + (i // 9) * .9 + r.random() * .1; h = .9 + r.random() * .2
        ps.append(P(prism(3, .04, .02, h), re_['wheatD'], (x, 0, z))); ps.append(P(ellipsoid(.05, .12, .05, 3, 4), re_['wheat'], (x, h, z)))
    return ps, []
@piece('RG_reach_standing_stone', 'region_reach', '1.4 x 3.4', ['static'], 'An old standing stone in the grass, lichen band, one of the Herds\' Highway markers.' + NOTE)
def _(): return [P(prism(5, .7, .45, 3.4, rot=.3), re_['stone'], (0, 0, 0), rz=4), P(prism(5, .72, .7, .4, rot=.3), M('#8a9a5a'), (0, .8, 0)), blob(1.0, .3, .8, re_['grassD'], seed=133)], []
@piece('RG_reach_shrub', 'region_reach', '2 x 1.4', ['green', 'burning', 'ash'], 'Gorse shrub with yellow flowers (burns fast).' + NOTE)
def _(): return [blob(1.1, .7, 1.0, re_['oakD'], seed=141), blob(.8, .5, .7, re_['oak'], .4, .4, .2, seed=142)] + [P(ellipsoid(.08, .06, .08, 3, 4), re_['flower'], (math.cos(i) * .8, .8 + (i % 3) * .15, math.sin(i) * .7)) for i in range(8)], []
@piece('RG_reach_grass_tuft', 'region_reach', '1.6 x 0.6', ['green', 'burning', 'ash'], 'Meadow tuft and two poppies (filler between oaks).' + NOTE)
def _():
    r = rnd(151); ps = [P(prism(3, .04, 0, .4 + r.random() * .3, sz=.3, rot=r.random() * 6), re_['grass'] if i % 2 else re_['grassD'], (r.random() * 1.2 - .6, 0, r.random() * 1.2 - .6), rx=(r.random() - .5) * 30) for i in range(14)]
    return ps + [P(ellipsoid(.07, .04, .07, 3, 5), re_['red'], (.3, .55, .1)), P(ellipsoid(.07, .04, .07, 3, 5), re_['red'], (-.2, .5, -.3))], []

# ================================================================ the two moons (unit radius; WeatherLook scales and places them)
def moon(base, dark, light, seed, craters=9):
    r = rnd(seed); ps = [Part(ellipsoid(1, 1, 1, 10, 16), base)]
    for i in range(craters):
        th = r.random() * 6.28; ph = math.acos(r.random() * 2 - 1); d = np.array([math.sin(ph) * math.cos(th), math.cos(ph), math.sin(ph) * math.sin(th)])
        rr = .1 + r.random() * .18; V, F = ellipsoid(rr, rr * .25, rr, 3, 8)
        y = d; ref = np.array([1.0, 0, 0]) if abs(y[0]) < .9 else np.array([0, 0, 1.0]); x = np.cross(y, ref); x /= np.linalg.norm(x); z = np.cross(x, y)
        ps.append(Part((V @ np.stack([x, y, z], 1).T, F), dark if i % 3 else light, d * .985))
    return ps
@piece('SKY_true_moon', 'sky', 'unit radius', ['phases by shader'], 'The planet\'s own moon: warm cream, grey maria and craters (canon 12/02). Rises east, sets west, phases; drawn a little larger than the false moon.')
def _(): return moon(M('#ece4cc', emit='#4a4234'), M('#b8b0a0'), M('#f8f2e2', emit='#4a4234'), 201, 11), []   # v10: a faint glow of its own, like the false moon, so it never reads as a grey disc
@piece('SKY_false_moon', 'sky', 'unit radius', ['steady'], 'The false moon, the Celestial\'s prison: looks like a real moon but slightly yellow-gold and smaller (Oriid 12/03 14:50). Fixed high in the southern sky.')
def _(): return moon(M('#e8c878', emit='#4a3a10'), M('#c8a456'), M('#f6dc98'), 207, 8), []
