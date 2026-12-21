"""Ramiris regional environment pieces v2 (DRAFT, art thread, 2026-12-04): the zones and regions v1 left bare, picked by where the
quests thread's 21 road events happen most (endless_reach and east_farms 10 each, twin_mirrors 9, verdant_crowns,
whispering_groves, verdant_veil and kings_tomb 8 each). Canon: Claude/story/World_codex_and_map_text_v1_OPTION.md.
* The Verdant Crowns (Crowns zone, x < -2050): wooded hills under the Observatory, quarries in the slopes, the survey line,
  and lately hooded men tending lamps that make the wrong smoke.
* The Whispering Groves (NorthLakes zone, its own look inside the region): pale bark, mist, chimes in the branches, a grey
  ring of dead trees spreading from something buried.
* The Verdant Veil (Canopy zone): twilight under a vast canopy, trees that walk, Ironroot's roots, poisoned springs.
* The farms (east_farms, Heartland near the gate): fields and orchards, dry-stone walls, the aqueduct, ditches at dusk.
RG_<zone>_* pieces, one static mesh each (ClimateDress scatters them as MultiMeshes, so no movers). Toon bands, no outlines."""
import math, random
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, piece
from region_models import blob, cone, trunk, rnd, NOTE

# ---------------------------------------------------------------- palettes
CR = dict(beech='#5a7a3a', beechD='#44602e', beechL='#76944a', bark='#6a645a', barkD='#4e4a44', bracken='#8a6a3a', brackenD='#6a5030', lime='#bab4a2', limeD='#948e7e', limeL='#d4cebc', iron='#34363e')
GR = dict(bark='#d8d4c8', barkD='#a8a498', eye='#4a4640', leaf='#a8b48a', leafL='#c4ccaa', leafD='#7e8c66', fern='#6a7e58', moss='#5a6e4a', dead='#7a7670', deadD='#5a5652', chime='#c8b878', stone='#8a8a84')
VE = dict(bark='#3a3a30', barkD='#2a2a24', barkL='#4e4c3e', crown='#2e4a34', crownD='#22382a', crownL='#3e5e40', moss='#4a6a3a', fern='#3e5a36', glow='#7ad8c8', log='#4a4034', root='#4a4436', spring='#4a5a48')
FA = dict(leaf='#5e7e3a', leafD='#48662e', bark='#5a4632', apple='#b84a3a', soil='#5a4632', soilD='#46362a', crop='#6a8a44', cropL='#88a456', stone='#8e887c', stoneD='#6e685e', arch='#a49a86', archD='#7e7666', reed='#6e6a3e', water='#2e3c3a', straw='#c8a860', cloth='#6a3a30')
def mats(d): return {k: M(v) for k, v in d.items()}
cr, gr, ve, fa = mats(CR), mats(GR), mats(VE), mats(FA)
smoke_wrong = M('#5a4a66')       # the Cult's lamp smoke: a violet-grey that is not woodsmoke
glowcap = M('#7ad8c8', emit='#3aa898')
lamp_wrong = M('#c8a8e8', emit='#8a6ab8')

# ================================================================ the Verdant Crowns: wooded hills, quarries, the survey line
@piece('RG_crowns_beech', 'region_crowns', '9 x 13', ['static'], 'Hill beech: smooth grey trunk, a tall layered crown in three greens.' + NOTE)
def _(): return [trunk(6, .45, .3, cr['bark']), P(seg((0, 4.5, 0), (1.6, 7.5, .3), .22, .12, 6), cr['bark']), P(seg((0, 5, 0), (-1.4, 8, -.4), .2, .1, 6), cr['barkD']),
                 blob(3.4, 2.4, 3.2, cr['beech'], 0, 6.6, 0, seed=201), blob(2.6, 2.0, 2.4, cr['beechL'], .8, 8.8, .5, seed=202), blob(2.4, 1.8, 2.2, cr['beechD'], -1.4, 7.2, -.8, seed=203), blob(1.6, 1.4, 1.5, cr['beechL'], 0, 10.4, 0, seed=204)], []
@piece('RG_crowns_bracken', 'region_crowns', '2.4 x 0.9', ['green', 'burning', 'ash'], 'Bracken under the hill woods, rust at the tips.' + NOTE)
def _():
    r = rnd(211); return [P(prism(3, .3, 0, .7 + r.random() * .3, sz=.15, rot=r.random() * 6), cr['bracken'] if i % 3 else cr['brackenD'], (r.random() * 1.8 - .9, 0, r.random() * 1.8 - .9), rx=(r.random() - .5) * 50, rz=(r.random() - .5) * 50) for i in range(12)], []
@piece('RG_crowns_quarry_face', 'region_crowns', '10 x 6', ['static'], 'A quarry cut in the hillside: pale limestone in square steps, drill marks, spoil at the foot.' + NOTE)
def _():
    ps = [bx(10, 6, 3, cr['limeD'], 0, 0, -1.5)] + [bx(10 - 2.2 * k, 1.5, 1.4, cr['lime'] if k % 2 else cr['limeL'], .4 * k, 1.5 * k, .3 - 1.2 * k) for k in range(4)]
    ps += [bx(.05, 1.2, .02, cr['limeD'], x, .2, 1.01) for x in np.linspace(-4, 4, 9)] + [rock(.3 + .1 * (k % 3), cr['lime'], -3.5 + 1.2 * k, 0, 1.8, 220 + k, .5) for k in range(7)]
    return ps, []
@piece('RG_crowns_cut_blocks', 'region_crowns', '4 x 2', ['static'], 'Cut limestone blocks stacked for the carts, a lifting tripod with a rope and hook.' + NOTE)
def _(): return [bx(1.2, .8, .8, cr['lime'], x, 0, z) for x, z in ((-1.2, 0), (0, 0), (-.6, .9))] + [bx(1.2, .8, .8, cr['limeL'], -.6, .8, .4)] + [P(seg((1.6 + .6 * math.cos(a), 0, .6 * math.sin(a)), (1.6, 3.2, 0), .06), cr['barkD']) for a in (0, 2.1, 4.2)] + [P(seg((1.6, 3.2, 0), (1.6, 1.4, 0), .015), M('#8a7a5a')), bx(.15, .2, .05, cr['iron'], 1.6, 1.2, 0)], []
@piece('RG_crowns_survey_post', 'region_crowns', '0.6 x 2.4', ['static'], 'A survey-line post: a squared post with a brass sighting plate and a painted band, a cairn at its foot.' + NOTE)
def _(): return [bx(.22, 2.2, .22, cr['barkD']), bx(.24, .3, .24, M('#b8a050'), 0, 1.4), bx(.3, .3, .03, M('#b08a3a'), 0, 2.1, .12), P(prism(10, .06, .06, .02), M('#2a2a2a'), (0, 2.25, .14), rx=90)] + [rock(.2 - .04 * k, cr['lime'], 0, .16 * k, 0, 230 + k, .6) for k in range(3)], []
@piece('RG_crowns_wrong_lamp', 'region_crowns', '1 x 3.6', ['static'], 'A Cult lamp left on a hill path: iron pole, caged lamp burning a pale violet light, a stain of violet-grey smoke over it. The wrong smoke.' + NOTE)
def _(): return [cyl(.05, 2.4, cr['iron'], n=6), bx(.5, .06, .06, cr['iron'], .2, 2.4), bx(.2, .3, .2, cr['iron'], .4, 2.05), P(ellipsoid(.08, .12, .08, 3, 6), lamp_wrong, (.4, 2.2, 0))] + [P(ellipsoid(.25 + .12 * k, .2 + .05 * k, .25 + .12 * k, 3, 6), smoke_wrong, (.4 + .15 * k, 2.6 + .4 * k, -.1 * k)) for k in range(3)], []

# ================================================================ the Whispering Groves: pale bark, mist, chimes, the grey ring
def pale_tree(seed, H=11, lean=(.3, 0)):
    r = rnd(seed); ps = [trunk(H * .75, .28, .16, gr['bark'], lean=lean)]
    for k in range(5): ps.append(bx(.32, .05, .02, gr['eye'], lean[0] * (.15 + .12 * k), H * (.15 + .12 * k), .26 - .02 * k, ry=r.uniform(0, 180)))
    for k in range(4):
        y = H * (.55 + .1 * k); a = r.uniform(0, 6.28)
        ps.append(blob(1.4 - .15 * k, 1.1, 1.3 - .15 * k, [gr['leaf'], gr['leafL'], gr['leafD']][k % 3], lean[0] * .8 + math.cos(a) * .6, y, math.sin(a) * .6, seed=seed + k))
    return ps
@piece('RG_groves_pale_tree', 'region_groves', '4 x 11', ['static'], 'Pale grove tree: white bark with dark eyes, a thin, high, silver-green crown.' + NOTE)
def _(): return pale_tree(301), []
@piece('RG_groves_chime_tree', 'region_groves', '5 x 11', ['static'], 'A grove tree hung with the Wardens\' chimes: brass tubes and bone discs on cords from the low branches.' + NOTE)
def _():
    ps = pale_tree(311, 11, (-.2, 0)) + [P(seg((0, 5.5, 0), (2.2, 6.4, .3), .1, .05, 5), gr['bark']), P(seg((0, 6.2, 0), (-1.8, 6.8, -.4), .09, .05, 5), gr['barkD'])]
    for k, (x, y, z) in enumerate(((1.2, 6.0, .2), (1.9, 6.3, .3), (-1.0, 6.5, -.2), (-1.6, 6.7, -.35), (.6, 5.8, .1))):
        L = .6 + .15 * (k % 3); ps += [P(seg((x, y, z), (x, y - .4, z), .006), M('#8a7a5a')), cyl(.025, L, gr['chime'], x, y - .4 - L, z, n=6)]
    return ps, []
@piece('RG_groves_dead_tree', 'region_groves', '3 x 9', ['static'], 'A tree of the grey ring: grey dead wood, bark sloughing off, branches like hands, nothing growing at its foot.' + NOTE)
def _():
    ps = [trunk(7, .3, .14, gr['dead']), blob(1.2, .1, 1.2, gr['deadD'], 0, 0, 0, seed=321)]
    for k, (dx, dz, y) in enumerate(((1.6, .2, 7.6), (-1.4, -.3, 8.0), (.4, 1.3, 8.6), (-.2, -1.4, 7.2))):
        ps.append(P(seg((0, y - 2.5, 0), (dx, y, dz), .1, .03, 5), gr['dead'] if k % 2 else gr['deadD']))
    return ps + [bx(.4, 1.2, .04, gr['deadD'], .2, 1.4, .3, rz=8)], []
@piece('RG_groves_fern', 'region_groves', '2 x 0.8', ['static'], 'Grove ferns and a moss hummock in the mist.' + NOTE)
def _():
    r = rnd(331); return [blob(.9, .25, .8, gr['moss'], seed=332)] + [P(prism(3, .25, 0, .7, sz=.12, rot=a), gr['fern'], (math.cos(a) * .2, .1, math.sin(a) * .2), rx=40 * math.sin(a), rz=40 * math.cos(a)) for a in np.linspace(0, 6.28, 9)[:-1]], []
@piece('RG_groves_road_stone', 'region_groves', '0.8 x 1.6', ['static'], 'An old road stone the Grove Wardens keep clear: moss on the shoulders, a chime carved into the face.' + NOTE)
def _(): return [P(prism(6, .4, .3, 1.5, rot=.4), gr['stone']), P(prism(6, .42, .4, .3, rot=.4), gr['moss'], (0, 1.2, 0)), bx(.06, .4, .02, M('#5e5e58'), 0, .7, .36), P(prism(8, .08, .08, .02), M('#5e5e58'), (0, .65, .37), rx=90)], []

# ================================================================ the Verdant Veil: twilight under the canopy, walking trees
@piece('RG_veil_giant', 'region_canopy', '14 x 26', ['static'], 'A Veil giant: a dark trunk four metres thick on buttress roots, bare for twenty metres, then a canopy that closes out the sky.' + NOTE)
def _():
    ps = [trunk(20, 2.0, 1.3, ve['bark'])] + [P(seg((0, 3.5, 0), (math.cos(a) * 5, 0, math.sin(a) * 5), .9, .3, 5), ve['barkD'] if k % 2 else ve['barkL']) for k, a in enumerate(np.linspace(0, 6.28, 7)[:-1])]
    ps += [P(seg((0, 18, 0), (math.cos(a) * 5, 22, math.sin(a) * 5), .6, .3, 5), ve['bark']) for a in (.4, 2.5, 4.5)]
    ps += [blob(7, 3, 6.5, ve['crown'], 0, 22, 0, seed=401), blob(5, 2.4, 4.6, ve['crownL'], 2.5, 24, 1.5, seed=402), blob(5, 2.2, 4.8, ve['crownD'], -3, 23, -2, seed=403)] + [bx(.05, 3 + k, .05, ve['moss'], math.cos(k) * 4, 21 - 3 - k, math.sin(k) * 4) for k in range(6)]
    return ps, []
@piece('RG_veil_walker', 'region_canopy', '6 x 12', ['static'], 'A walking tree caught mid-step: its root mass lifted off the ground on three root legs, soil still falling from it, the path torn up behind.' + NOTE)
def _():
    ps = [trunk(9, .8, .5, ve['barkL'])]
    ps[0].V = ps[0].V + np.array([0, 1.6, 0])   # the whole tree stands on its lifted roots
    ps += [P(seg((0, 1.8, 0), (math.cos(a) * 2.6, 0, math.sin(a) * 2.6), .35, .15, 5), ve['root']) for a in (.3, 2.4, 4.4)] + [blob(1.4, .5, 1.3, ve['log'], 0, 1.4, 0, seed=411)]
    ps += [blob(3.2, 2.2, 3, ve['crown'], 0, 10.5, 0, seed=412), blob(2.2, 1.6, 2, ve['crownL'], 1, 12, .6, seed=413)] + [blob(.9, .25, 1.6, ve['log'], -1.5, 0, -2.6, seed=414)] + [P(ellipsoid(.08, .08, .08, 2, 4), ve['log'], (.3 * k - .6, 1.0 - .25 * k, .2)) for k in range(4)]
    return ps, []
@piece('RG_veil_root_arch', 'region_canopy', '8 x 4', ['static'], 'A root that came up through the path and down again, an arch you walk under, moss on its back.' + NOTE)
def _(): return [P(seg((-4 + 8 * k / 6, 3.4 * math.sin(math.pi * k / 6), 0), (-4 + 8 * (k + 1) / 6, 3.4 * math.sin(math.pi * (k + 1) / 6), 0), .5, .45, 6), ve['root']) for k in range(6)] + [blob(1.0, .3, .5, ve['moss'], x, 3.2 * math.sin(math.pi * (x + 4) / 8), 0, seed=420 + i) for i, x in enumerate((-1.5, 0, 1.5))], []
@piece('RG_veil_glowcap', 'region_canopy', '1.6 x 0.6', ['static'], 'A ring of glowcaps on a rotten stump: pale teal light, the only light on the Veil floor at dusk.' + NOTE)
def _(): return [cyl(.5, .4, ve['log'], n=8, r1=.42)] + [P(prism(8, .12, .12, .04), glowcap, (math.cos(a) * .6, .05 + .1 * (k % 3), math.sin(a) * .6)) for k, a in enumerate(np.linspace(0, 6.28, 8)[:-1])] + [P(seg((math.cos(a) * .6, 0, math.sin(a) * .6), (math.cos(a) * .6, .05 + .1 * (k % 3), math.sin(a) * .6), .02), M('#c8c0a8')) for k, a in enumerate(np.linspace(0, 6.28, 8)[:-1])], []
@piece('RG_veil_fern_bed', 'region_canopy', '3 x 1.2', ['static'], 'Deep fern bed on the forest floor, darker than the groves\'.' + NOTE)
def _():
    r = rnd(431); return [P(prism(3, .4, 0, 1.0 + r.random() * .3, sz=.12, rot=r.random() * 6), ve['fern'] if i % 2 else ve['moss'], (r.random() * 2.4 - 1.2, 0, r.random() * 2.4 - 1.2), rx=(r.random() - .5) * 70, rz=(r.random() - .5) * 70) for i in range(16)], []
@piece('RG_veil_moss_log', 'region_canopy', '7 x 1.4', ['static'], 'A fallen trunk gone to moss, a sapling growing out of it.' + NOTE)
def _(): return [P(seg((-3.5, .6, 0), (3.5, .5, .4), .65, .5, 7), ve['log']), blob(2.4, .3, .5, ve['moss'], -.5, 1.0, .2, seed=441), trunk(2, .06, .03, ve['barkL']), blob(.5, .5, .5, ve['crownL'], 0, 2.2, 0, seed=442)], []
@piece('RG_veil_sick_spring', 'region_canopy', '3 x 0.4', ['static'], 'A Veil spring gone bad: a stone lip, a film of black on the water, the ferns round it yellowed.' + NOTE)
def _(): return [rock(.4, ve['barkL'], math.cos(a) * 1.2, 0, math.sin(a) * 1.0, 450 + k, .5) for k, a in enumerate(np.linspace(0, 6.28, 8)[:-1])] + [P(prism(10, 1.0, 1.0, .03), ve['spring'], (0, .05, 0)), P(prism(7, .5, .4, .035), M('#1a1a1e'), (.2, .06, -.1)), P(prism(3, .25, 0, .6, sz=.12), M('#8a8a3a'), (1.4, 0, .3), rz=30)], []

# ================================================================ the farms outside the gate: fields, orchards, walls, the aqueduct
@piece('RG_farms_orchard_tree', 'region_farms', '4 x 4.5', ['static'], 'An apple tree in an orchard row: short trunk, round crown, red fruit.' + NOTE)
def _(): return [trunk(1.6, .2, .14, fa['bark']), P(seg((0, 1.4, 0), (.8, 2.4, .2), .1, .05, 5), fa['bark']), blob(1.8, 1.3, 1.7, fa['leaf'], 0, 2.6, 0, seed=501), blob(1.2, .9, 1.1, fa['leafD'], .6, 3.3, .3, seed=502)] + [P(ellipsoid(.08, .08, .08, 2, 5), fa['apple'], (math.cos(a) * 1.6, 2.6 + .5 * math.sin(3 * a), math.sin(a) * 1.5)) for a in np.linspace(0, 6.28, 11)[:-1]], []
@piece('RG_farms_crop_rows', 'region_farms', '6 x 4', ['static'], 'Ploughed rows of cabbages and beans, dark soil between, the kind of field the city eats from.' + NOTE)
def _(): return [bx(6, .1, 4, fa['soilD'], 0, -.08)] + [bx(6, .12, .45, fa['soil'], 0, 0, -1.6 + .8 * k) for k in range(5)] + [P(ellipsoid(.22, .16, .22, 3, 6), fa['crop'] if (i + k) % 2 else fa['cropL'], (-2.7 + .6 * i, .2, -1.6 + .8 * k)) for k in range(5) for i in range(10)], []
@piece('RG_farms_stone_wall', 'region_farms', '8 x 1.2', ['static'], 'A dry-stone field wall with a cope of upright stones; gaps where the frost took it.' + NOTE)
def _():
    r = rnd(521); ps = []
    for i in range(16):
        if i in (6, 7) and r.random() < .9: continue
        ps.append(bx(.5, .9 + r.random() * .15, .55, fa['stone'] if i % 2 else fa['stoneD'], -3.75 + .5 * i, 0, 0, ry=r.uniform(-4, 4)))
    return ps + [bx(.14, .25, .5, fa['stoneD'], -3.8 + .26 * i, 1.0, 0, rz=r.uniform(-8, 8)) for i in range(30) if i not in range(12, 16)], []
@piece('RG_farms_aqueduct', 'region_farms', '16 x 12 span', ['static'], 'A span of the city aqueduct crossing the fields: three piers, two round arches, the water channel on top, moss on the north face.' + NOTE)
def _():
    ps = [bx(1.6, 8, 2.2, fa['arch'], x) for x in (-6.6, 0, 6.6)] + [bx(1.9, .6, 2.5, fa['archD'], x) for x in (-6.6, 0, 6.6)]
    for cx in (-3.3, 3.3):   # voussoirs round each arch (span 5, springing at 8 m)
        for k in range(8):
            a0, a1 = math.pi * k / 8, math.pi * (k + 1) / 8
            ps.append(P(seg((cx + 2.5 * math.cos(a0), 8 + 2.5 * math.sin(a0), 0), (cx + 2.5 * math.cos(a1), 8 + 2.5 * math.sin(a1), 0), .45, .45, 4, sz=2.4), fa['arch'] if k % 2 else fa['archD']))
        ps += [bx(1.2, 2.2, 2.2, fa['arch'], cx + s * 2.9, 8.4) for s in (-1, 1)]
    ps += [bx(15, 1.4, 2.4, fa['arch'], 0, 10.6), bx(15.2, .3, 2.6, fa['archD'], 0, 12), bx(14.6, .12, 1.2, fa['water'], 0, 12.2)] + [bx(1.62, 6, .06, M('#5e6e46'), x, 1, -1.12) for x in (-6.6, 0, 6.6)]
    return ps, []
@piece('RG_farms_scarecrow', 'region_farms', '1.4 x 2.2', ['static'], 'A field scarecrow: a cross of poles, a sack head, a torn red coat, straw out of the cuffs.' + NOTE)
def _(): return [bx(.08, 2.2, .08, fa['bark']), bx(1.4, .08, .08, fa['bark'], 0, 1.6), P(ellipsoid(.2, .22, .18, 3, 6), M('#a89670'), (0, 2.1, 0)), bx(.7, .8, .3, fa['cloth'], 0, 1.0), bx(.3, .1, .08, fa['straw'], .7, 1.55), bx(.3, .1, .08, fa['straw'], -.7, 1.55), P(prism(6, .25, .1, .1), M('#3a2e26'), (0, 2.3, 0))], []
@piece('RG_farms_ditch', 'region_farms', '8 x 1.6', ['static'], 'A field ditch with black water and reeds along it. Things come out of the ditches at dusk now.' + NOTE)
def _():
    r = rnd(541); return [bx(8, .3, 1.6, fa['soilD'], 0, -.35), bx(8, .03, .9, fa['water'], 0, -.08)] + [P(prism(3, .04, 0, .9 + r.random() * .4, sz=.3, rot=r.random() * 6), fa['reed'], (r.uniform(-3.8, 3.8), 0, s * .7), rx=(r.random() - .5) * 20) for s in (-1, 1) for _ in range(9)], []

# ================================================================ the First King's tomb: the temple grounds (a region look inside the ice range)
TB = dict(yew='#2a3a2e', yewD='#1e2c22', yewL='#3a4a3a', bark='#5a4232', stone='#b4ae9e', stoneD='#8e887a', stoneL='#d0cabc', snow='#e8eef4', lamp='#ffd27a', ribbon='#a8402e', moss='#6a7458')
tb = mats(TB)
tomb_flame = M('#ffd27a', emit='#ffb45a')
@piece('RG_tomb_yew', 'region_tomb', '5 x 8', ['static'], 'An old temple yew: a split, hollow red trunk, a dense dark crown with snow on its shoulders. Older than the city, like the tomb.' + NOTE)
def _(): return [trunk(3, .7, .5, tb['bark'], lean=(.2, 0)), P(seg((0, 2, 0), (-.8, 3.6, .3), .35, .2, 6), tb['bark']), blob(2.4, 2.6, 2.2, tb['yew'], 0, 3.2, 0, seed=601), blob(1.8, 2.0, 1.7, tb['yewL'], .6, 4.8, .2, seed=602), blob(1.6, 1.6, 1.5, tb['yewD'], -.8, 3.0, -.6, seed=603), blob(1.5, .35, 1.4, tb['snow'], .3, 6.0, 0, seed=604), blob(1.2, .3, 1.1, tb['snow'], -.8, 4.6, -.6, seed=605)], []
@piece('RG_tomb_hand_stone', 'region_tomb', '1 x 1.4', ['static'], 'A pilgrim stone by the temple road: waist-high, its face worn into small hollows by generations of children\'s hands.' + NOTE)
def _(): return [P(prism(6, .5, .42, 1.3, rot=.3), tb['stone']), P(prism(6, .44, .4, .1, rot=.3), tb['snow'], (0, 1.3, 0))] + [P(ellipsoid(.07, .1, .02, 3, 5), tb['stoneD'], (-.2 + .13 * k, .9 + .06 * (k % 2), .43)) for k in range(4)] + [P(ellipsoid(.06, .08, .02, 3, 5), tb['stoneD'], (-.12 + .13 * k, .72, .45)) for k in range(3)], []
@piece('RG_tomb_votive_lamp', 'region_tomb', '0.6 x 0.9', ['static'], 'A small stone lamp-house on the pilgrim path, a candle stub burning inside, wax run down the sill.' + NOTE)
def _(): return [bx(.4, .5, .4, tb['stone']), bx(.5, .1, .5, tb['stoneD'], 0, .5), P(prism(4, .38, 0, .3, rot=.785), tb['stoneD'], (0, .6, 0)), bx(.22, .25, .02, M('#1a1a1e'), 0, .15, .2), P(prism(6, .03, .03, .1), M('#e8e0c8'), (0, .12, .1)), P(ellipsoid(.025, .05, .025, 3, 5), tomb_flame, (0, .27, .1))], []
@piece('RG_tomb_old_column', 'region_tomb', '1.6 x 4', ['static'], 'A broken column of the old work: pale fluted stone, older than Lucendra\'s masonry, its drum fallen beside it, snow in the flutes.' + NOTE)
def _(): return [bx(1.4, .4, 1.4, tb['stoneD']), cyl(.5, 3.2, tb['stoneL'], 0, .4, n=12, r1=.46), P(prism(12, .47, .3, .4, rot=.2), tb['stone'], (0, 3.6, 0)), cyl(.5, 1.0, tb['stone'], 1.3, .5, .6, n=12, rz=90, ry=30), blob(.6, .15, .5, tb['snow'], .1, 3.85, 0, seed=611)], []
@piece('RG_tomb_path_slabs', 'region_tomb', '3 x 6', ['static'], 'Worn paving of the temple road: big pale slabs, some heaved and tilted, moss and frost in the joints.' + NOTE)
def _():
    r = rnd(621); return [bx(1.3 + r.random() * .3, .14, 1.1 + r.random() * .3, tb['stone'] if (i + j) % 2 else tb['stoneD'], -.75 + 1.5 * i, 0, -2.5 + 1.25 * j, ry=r.uniform(-4, 4), rx=r.uniform(-3, 3)) for i in range(2) for j in range(5)] + [bx(3, .02, 6, tb['moss'], 0, -.01, 0)], []
@piece('RG_tomb_offering_cairn', 'region_tomb', '1.2 x 1.2', ['static'], 'A pilgrims\' cairn with red ribbons tied round it and small offerings on top: a carved bird, a coin, a child\'s mitten.' + NOTE)
def _(): return [rock(.45 - .09 * k, tb['stone'] if k % 2 else tb['stoneD'], 0, .3 * k, 0, 630 + k, .6) for k in range(4)] + [bx(.9, .04, .04, tb['ribbon'], 0, .35, 0, ry=30), bx(.7, .04, .04, tb['ribbon'], 0, .6, 0, ry=-40), bx(.1, .08, .06, M('#8a6a48'), .05, 1.1, 0), P(prism(8, .04, .04, .01), M('#c8a84a'), (-.1, 1.08, .05)), bx(.08, .1, .04, M('#6a3a5a'), .1, 1.06, -.1)], []

ZONE_ITEMS = {   # ClimateDress additions (piece, per 200 m cell, min scale, max scale, tree); the game side copies these
    'Crowns': [('RG_crowns_beech', 22, .8, 1.3, True), ('RG_ice_fir_bare', 6, .9, 1.3, True), ('RG_crowns_bracken', 30, .8, 1.6, False), ('RG_crowns_quarry_face', .6, .9, 1.4, False),
               ('RG_crowns_cut_blocks', 1, 1, 1.2, False), ('RG_crowns_survey_post', 1, 1, 1, False), ('RG_crowns_wrong_lamp', .5, 1, 1, False)],
    'Groves': [('RG_groves_pale_tree', 26, .8, 1.3, True), ('RG_groves_chime_tree', 4, .9, 1.2, True), ('RG_groves_dead_tree', 4, .8, 1.3, True), ('RG_groves_fern', 30, .8, 1.6, False), ('RG_groves_road_stone', .6, 1, 1.2, False)],
    'Canopy': [('RG_veil_giant', 20, 1.1, 1.7, True), ('RG_veil_walker', .8, .9, 1.2, False), ('RG_veil_root_arch', 2, .8, 1.3, False), ('RG_veil_glowcap', 10, .8, 1.4, False),
               ('RG_veil_fern_bed', 36, .8, 1.6, False), ('RG_veil_moss_log', 5, .8, 1.2, False), ('RG_veil_sick_spring', .4, 1, 1.2, False)],
    'Tomb': [('RG_tomb_yew', 10, .8, 1.3, True), ('RG_ice_fir_snow', 6, .8, 1.2, True), ('RG_tomb_hand_stone', 3, .9, 1.1, False), ('RG_tomb_votive_lamp', 5, 1, 1.2, False),
             ('RG_tomb_old_column', 2, .9, 1.3, False), ('RG_tomb_path_slabs', 6, 1, 1.4, False), ('RG_tomb_offering_cairn', 3, .9, 1.2, False), ('RG_ice_drift', 6, 1, 2, False)],
    'Farms': [('RG_farms_orchard_tree', 14, .8, 1.2, True), ('RG_farms_crop_rows', 14, 1, 1.6, False), ('RG_farms_stone_wall', 10, 1, 1.4, False), ('RG_farms_aqueduct', .3, 1, 1, False),
              ('RG_farms_scarecrow', 1.5, 1, 1.1, False), ('RG_farms_ditch', 4, 1, 1.5, False), ('RG_reach_haystack', 1, 1, 1.2, False)],
}
