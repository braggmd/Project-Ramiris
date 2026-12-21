"""Ramiris townsfolk v1 (DRAFT, art thread, 2026-12-04): the living city's people by job and district, and the outer
settlements' people by region.

One animated model per (place, job, variant): tf_<place>_<job>_<a|b>_anims.glb. Variant a is body B, variant b body A
(different hair), so a street of sweepers is not one person. Each wears the place's palette (poor, working, rich, guarded
by its law) over the job's outfit, and holds the job's tool. Skin and hair are drawn in two marker colours
(SKIN #c98f6a, HAIR #2e2019) that the game swaps per person from a seed (LivingBodies.Vary), so faces vary too.

Clips (the AI thread's pose words, RegionKit.PoseOf, 12/04): TF_idle, TF_walk (1.0 s stride, 1.4 m/s), TF_work (the job at
its schedule spot), TF_run (panic, arms up), TF_cry (one shot, 1 s, as panic starts), TF_cower (loop, crouched, arms over
the head), TF_shout (one shot, 1.5 s, a guard's call or a trader's cry). K poses as in anim_cast.py.
The Rabbit Folk listener keeps the human front (canon: identity is shown only by choice): a plain hooded figure.
"""
import math, json, os, sys
import numpy as np
from glb_kit import *
from cast_models import human, M
from ramiris_models import add, MATS
from boss_models import _grip, p_ledger, p_wick_pole

SKIN, HAIR = '#c98f6a', '#2e2019'

# ------------------------------------------------------------------ tools (built on the hand, +Y from the grip)
def _shaft(g, s, L, back, mat, r=.016):
    return P(seg(g + [0, -back * s, 0], g + [0, L * s, 0], r * s, r * .9 * s, 6), mat)

def p_broom(J, s):
    g = _grip(J, 'Right'); wood, straw, band = M('#7a5a3a'), M('#c8a858'), M('#5a4a30')
    return [_shaft(g, s, 1.0, .35, wood), P(prism(8, .05 * s, .11 * s, .26 * s), straw, g + [0, 1.0 * s, 0]), P(prism(8, .05 * s, .05 * s, .03 * s), band, g + [0, 1.0 * s, 0])]

def p_hammer(J, s):
    g = _grip(J, 'Right'); wood, iron = M('#6a4a2e'), M('#4a4c54')
    return [_shaft(g, s, .3, .08, wood, .014), P(box(.05 * s, .06 * s, .14 * s), iron, g + [0, .32 * s, .02 * s])]

def p_pike(J, s):
    g = _grip(J, 'Right'); wood, steel = M('#6a4a2e'), M('#c8ccd6')
    return [_shaft(g, s, 1.45, .45, wood), P(prism(4, .03 * s, 0, .22 * s), steel, g + [0, 1.45 * s, 0])]

def p_pen(J, s):
    g = _grip(J, 'Right'); return [P(seg(g, g + [0, .16 * s, 0], .005 * s, .003 * s, 4), M('#e8e0d0'))]

def p_tray(J, s):
    g = J['LeftHand'] + np.array([0, -.02, .1]); silver, cup = M('#b8b8b0'), M('#e8e0d0')
    return [P(prism(12, .17 * s, .17 * s, .015 * s), silver, g), P(prism(8, .03 * s, .025 * s, .07 * s), cup, g + [.05 * s, .015 * s, 0])]

def p_hoe(J, s):
    g = _grip(J, 'Right'); wood, iron = M('#7a5a3a'), M('#5a5a5e')
    return [_shaft(g, s, 1.05, .3, wood), P(box(.16 * s, .03 * s, .1 * s), iron, g + [0, 1.05 * s, .05 * s])]

def p_fork(J, s):
    g = _grip(J, 'Right'); wood, iron = M('#7a5a3a'), M('#5a5a5e'); t = g + [0, 1.05 * s, 0]
    return [_shaft(g, s, 1.05, .3, wood), P(box(.14 * s, .02 * s, .02 * s), iron, t)] + [P(seg(t + [x * s, 0, 0], t + [x * s, .2 * s, 0], .006 * s, .004 * s, 4), iron) for x in (-.06, 0, .06)]

def p_axe(J, s):
    g = _grip(J, 'Right'); wood, iron = M('#7a5a3a'), M('#5a5a5e')
    return [_shaft(g, s, .7, .1, wood, .017), P(extrude([(0, 0), (.13 * s, -.04 * s), (.13 * s, .1 * s), (0, .05 * s)], .02 * s), iron, g + [0, .62 * s, 0], ry=90)]

def p_crate(J, s):
    g = J['RightHand'] + np.array([-.02, .12, -.05]); wood, slat = M('#9a7a4a'), M('#7a5a3a')
    return [P(box(.42 * s, .3 * s, .36 * s), wood, g + [0, .1 * s, -.08 * s]), P(box(.44 * s, .04 * s, .38 * s), slat, g + [0, .2 * s, -.08 * s])]

def p_lute(J, s):
    g = J['LeftHand'] + np.array([-.12, -.02, .12]); body, neck = M('#a8743a'), M('#5a3e28')
    return [P(ellipsoid(.13 * s, .17 * s, .06 * s, 4, 8), body, g + [-.12 * s, -.2 * s, .02 * s]), P(seg(g + [-.08 * s, -.05 * s, 0], g + [.05 * s, .25 * s, 0], .02 * s, .016 * s, 5), neck)]

def p_bowl(J, s):
    g = J['LeftHand'] + np.array([0, -.03, .06]); return [P(prism(10, .05 * s, .08 * s, .05 * s), M('#6a5a48'), g)]

def p_basket(J, s):
    g = J['LeftHand'] + np.array([0, -.1, .06]); wick, loaf = M('#a8885a'), M('#c88a4a')
    return [P(prism(10, .12 * s, .15 * s, .14 * s), wick, g), P(ellipsoid(.07 * s, .035 * s, .04 * s, 3, 6), loaf, g + [0, .15 * s, .03 * s]), P(ellipsoid(.065 * s, .035 * s, .04 * s, 3, 6), loaf, g + [.04 * s, .15 * s, -.04 * s])]

def p_loaf(J, s):
    g = _grip(J, 'Right'); return [P(ellipsoid(.04 * s, .09 * s, .045 * s, 3, 6), M('#c88a4a'), g + [0, .07 * s, 0])]

def p_book(J, s):
    g = J['LeftHand'] + np.array([0, -.05, .06]); return [P(box(.15 * s, .2 * s, .04 * s), M('#3a4a6a'), g), P(box(.14 * s, .19 * s, .045 * s), M('#e8dcc0'), g + [.01 * s, 0, 0])]

def p_rope(J, s):
    g = J['LeftHand'] + np.array([0, -.08, .02]); rope = M('#b8a070')
    return [P(prism(10, .1 * s, .1 * s, .05 * s), rope, g), P(seg(g + [0, .05 * s, 0], g + [0, -.5 * s, .05 * s], .012 * s, .012 * s, 4), rope)]

def p_letters(J, s):
    g = J['LeftHand'] + np.array([0, -.04, .06]); return [P(box(.12 * s, .02 * s, .08 * s), M('#e8dcc0'), g), P(box(.122 * s, .022 * s, .012 * s), M('#8a2a2a'), g)]

def p_shears(J, s):
    g = _grip(J, 'Right'); iron, wood = M('#6a6c76'), M('#7a5a3a')
    return [_shaft(g, s, .14, .02, wood, .014)] + [P(box(.012 * s, .26 * s, .03 * s), iron, g + [x * s, .3 * s, 0], rz=x * 120) for x in (-.02, .02)]

def p_whip(J, s):
    g = _grip(J, 'Right'); wood, cord = M('#5a3e28'), M('#3a2a20')
    return [_shaft(g, s, .5, .05, wood, .012), P(seg(g + [0, .5 * s, 0], g + [.1 * s, .3 * s, .2 * s], .005 * s, .004 * s, 4), cord)]

def p_pack(J, s):   # a trader's pack frame on the back (Chest), not in a hand
    c = (J['Chest'] + J['Neck']) / 2; wood, cloth = M('#6a4a2e'), M('#8a7a5a')
    return [P(box(.32 * s, .5 * s, .2 * s), cloth, c + [0, -.08 * s, -.22 * s]), P(box(.36 * s, .04 * s, .22 * s), wood, c + [0, .18 * s, -.22 * s])]

# ------------------------------------------------------------------ jobs: outfit, tools, how they stand and work
# stance st (K pose); work = [(t, overrides)], loop; tools: [(fn, bone)]
def W(*keys): return list(keys)
JOBS = {
 'guard': dict(o=dict(garment='tabard', belt='#2a2018'), helm=True, tools=[(p_pike, 'RightHand')], st=dict(h=[.22, -1.15], w=-85, b=[.12, -1.0]),
               work=W((0, {}), (1.6, dict(head=0, lean=1)), (2.2, dict(head=-4)), (3.2, {})), shout_arm='b',
               note='Holds a pike upright; on watch he shifts and looks round.'),
 'smith': dict(o=dict(garment='apron', build=.8), tools=[(p_hammer, 'RightHand')], st=dict(h=[.2, -1.0], w=60, b=[.25, -1.05]),
               work=W((0, dict(h=[.2, -1.6], w=-80, lean=-2)), (.35, dict(h=[.45, -1.05], w=60, lean=12, b=[.4, -1.05])), (.55, dict(h=[.42, -1.15], w=30, lean=10, b=[.4, -1.05])), (1.0, dict(h=[.2, -1.6], w=-80, lean=-2))),
               note='Hammer on an anvil, one strike a second.'),
 'letter_runner': dict(o=dict(garment='coat', satchel='#6a4a2a', build=.1), tools=[(p_letters, 'LeftHand')], st=dict(h=[.1, -.98], w=80, b=[.25, -1.2]),
               work=W((0, {}), (.6, dict(b=[.55, -1.3], lean=8)), (1.4, dict(b=[.55, -1.3], lean=8)), (2.0, {})), note='Holds out a letter.'),
 'sweeper': dict(o=dict(garment='coat', scarf=True), tools=[(p_broom, 'RightHand')], st=dict(h=[.2, -1.1], w=80, b=[.3, -1.3]),
               work=W((0, dict(h=[.3, -1.0], w=70, b=[.32, -1.25], lean=10)), (.6, dict(h=[-.05, -1.0], w=110, b=[.1, -1.25], lean=6)), (1.2, dict(h=[.3, -1.0], w=70, b=[.32, -1.25], lean=10))),
               note='Sweeps side to side.'),
 'clerk': dict(o=dict(garment='coat', build=.1), tools=[(p_pen, 'RightHand'), (p_ledger, 'LeftHand')], st=dict(h=[.3, -1.3], w=-40, b=[.32, -1.35]),
               work=W((0, dict(head=12, lean=6)), (.4, dict(h=[.36, -1.32], head=12, lean=6)), (.8, dict(h=[.3, -1.3], head=12, lean=6)), (1.6, dict(head=12, lean=6))), note='Writes in a ledger.'),
 'house_servant': dict(o=dict(garment='apron', c2fix='#e8e0d0'), tools=[(p_tray, 'LeftHand')], st=dict(h=[.05, -.98], w=90, b=[.32, -1.32]),
               work=W((0, {}), (.8, dict(lean=12, head=6, h=[.15, -.98])), (1.6, {})), note='Carries a tray; a small bow.'),
 'gardener': dict(o=dict(garment='apron', hat=True), tools=[(p_shears, 'RightHand')], st=dict(h=[.2, -1.05], w=40, b=[.2, -1.1]),
               work=W((0, dict(h=[.45, -1.35], w=-10, b=[.4, -1.35], lean=8)), (.3, dict(h=[.48, -1.33], w=-25, b=[.42, -1.33], lean=8)), (.6, dict(h=[.45, -1.35], w=-10, b=[.4, -1.35], lean=8))),
               note='Clips a hedge.'),
 'stall_keeper': dict(o=dict(garment='apron', scarf=True), tools=[], st=dict(h=[.15, -1.0], w=80, b=[.15, -1.0]),
               work=W((0, dict(h=[.5, -1.15], b=[.45, -1.15], lean=10)), (.8, dict(h=[.35, -1.4], b=[.2, -1.1], lean=4)), (1.6, dict(h=[.5, -1.15], b=[.45, -1.15], lean=10))),
               note='Sets out wares and waves people over.'),
 'dock_porter': dict(o=dict(garment='coat', build=.9), tools=[(p_crate, 'RightHand')], st=dict(h=[.05, -1.75], w=-90, b=[.05, -1.72]),
               work=W((0, dict(h=[.05, -1.75], w=-90, b=[.05, -1.72])), (.8, dict(h=[.1, -1.78], w=-90, b=[.1, -1.75], lean=6, cr=.04)), (1.6, dict(h=[.05, -1.75], w=-90, b=[.05, -1.72]))),
               carry=True, note='A crate on the shoulder, even when walking.'),
 'busker': dict(o=dict(garment='coat', scarf=True, hat=True), tools=[(p_lute, 'LeftHand')], st=dict(h=[.2, -1.25], w=-20, b=[.3, -1.4]),
               work=W((0, dict(h=[.22, -1.2], head=4)), (.25, dict(h=[.22, -1.3], head=6, lean=3)), (.5, dict(h=[.22, -1.2], head=4))), note='Strums a lute.'),
 'beggar': dict(o=dict(garment='robe', hood=True, hunch=.3), tools=[(p_bowl, 'LeftHand')], st=dict(h=[.12, -.95], w=90, b=[.3, -1.15], lean=14),
               work=W((0, dict(cr=.42, lean=18, b=[.45, -1.0], head=10)), (1.5, dict(cr=.42, lean=20, b=[.5, -1.04], head=14)), (3.0, dict(cr=.42, lean=18, b=[.45, -1.0], head=10))),
               note='Kneels with the bowl held out.'),
 'fence': dict(o=dict(garment='coat', hood=True), tools=[], st=dict(h=[.15, -1.05], w=80, b=[.15, -1.05], lean=-3),
               work=W((0, dict(head=-2)), (1.5, dict(head=-2, lean=-4)), (2.4, dict(head=0, lean=-3)), (3.0, dict(head=-2))), note='Leans by a wall, watching.'),
 'farmer': dict(o=dict(garment='coat', hat=True), tools=[(p_hoe, 'RightHand')], st=dict(h=[.2, -1.1], w=-80, b=[.18, -1.32]),
               work=W((0, dict(h=[.2, -1.5], w=-40, b=[.32, -1.3], lean=0)), (.45, dict(h=[.5, -1.05], w=50, b=[.45, -1.0], lean=16)), (.8, dict(h=[.4, -1.0], w=60, b=[.35, -.98], lean=14)), (1.2, dict(h=[.2, -1.5], w=-40, b=[.32, -1.3], lean=0))),
               note='Hoes a row.'),
 'carter': dict(o=dict(garment='coat', hat=True, build=.7), tools=[(p_whip, 'RightHand')], st=dict(h=[.2, -1.05], w=-30, b=[.2, -1.05]),
               work=W((0, dict(h=[.45, -.85], b=[.45, -.85], cr=.3, lean=30)), (.6, dict(h=[.2, -1.6], w=-60, b=[.2, -1.6], cr=.02, lean=-2)), (1.3, dict(h=[.45, -.85], b=[.45, -.85], cr=.3, lean=30))),
               note='Lifts sacks onto a cart.'),
 'bread_seller': dict(o=dict(garment='apron', scarf=True), tools=[(p_basket, 'LeftHand'), (p_loaf, 'RightHand')], st=dict(h=[.15, -1.0], w=-60, b=[.3, -1.15]),
               work=W((0, {}), (.6, dict(h=[.55, -1.3], w=-20, lean=8)), (1.4, dict(h=[.55, -1.3], w=-20, lean=8)), (2.0, {})), note='Offers a loaf from her basket.'),
 'scholar': dict(o=dict(garment='robe', build=.1), tools=[(p_book, 'LeftHand')], st=dict(h=[.2, -1.05], w=60, b=[.32, -1.4]),
               work=W((0, dict(head=12, lean=4)), (1.2, dict(h=[.34, -1.4], head=12, lean=4)), (1.5, dict(h=[.2, -1.05], head=12, lean=4)), (2.4, dict(head=12, lean=4))), note='Reads, and turns a page.'),
 'lamp_trimmer': dict(o=dict(garment='tabard', hat=True), tools=[(p_wick_pole, 'RightHand')], st=dict(h=[.25, -1.12], w=-80, b=[.2, -1.25]),
               work=W((0, dict(h=[.3, -1.6], w=-75, b=[.3, -1.9], head=-16, lean=-6)), (1.0, dict(h=[.32, -1.66], w=-72, b=[.32, -1.95], head=-18, lean=-6)), (2.0, dict(h=[.3, -1.6], w=-75, b=[.3, -1.9], head=-16, lean=-6))),
               note='Reaches the pole up to a street lamp.'),
 'royal_servant': dict(o=dict(garment='tabard', belt='#b8903a'), tools=[], st=dict(h=[.05, -.97], w=90, b=[.05, -.97]),
               work=W((0, {}), (.9, dict(lean=26, head=8, h=[.12, -.98])), (1.6, dict(lean=26, head=8, h=[.12, -.98])), (2.4, {})), note='Stands at attention, then bows.'),
 'settler': dict(o=dict(garment='coat', build=.6), tools=[(p_axe, 'RightHand')], st=dict(h=[.1, -.98], w=90, b=[.1, -1.0]),
               work=W((0, dict(h=[.1, -1.9], w=-100, b=[.12, -1.85], lean=-6)), (.4, dict(h=[.6, -.85], w=60, b=[.55, -.88], lean=22, cr=.12)), (.6, dict(h=[.55, -.9], w=70, b=[.5, -.9], lean=20, cr=.12)), (1.2, dict(h=[.1, -1.9], w=-100, b=[.12, -1.85], lean=-6))),
               note='Chops wood.'),
 'stable_hand': dict(o=dict(garment='coat', build=.5), tools=[(p_fork, 'RightHand')], st=dict(h=[.2, -1.1], w=-80, b=[.18, -1.32]),
               work=W((0, dict(h=[.45, -.9], w=45, b=[.25, -1.0], lean=20, cr=.1)), (.5, dict(h=[.2, -1.5], w=-50, b=[.1, -1.35], lean=-4)), (1.1, dict(h=[.45, -.9], w=45, b=[.25, -1.0], lean=20, cr=.1))),
               note='Forks hay.'),
 'crane_worker': dict(o=dict(garment='coat', build=.8, scarf=True), tools=[(p_rope, 'LeftHand')], st=dict(h=[.15, -1.05], w=80, b=[.15, -1.1]),
               work=W((0, dict(h=[.2, -1.85], b=[.2, -1.5], lean=-6)), (.5, dict(h=[.2, -1.45], b=[.2, -1.85], lean=-4)), (1.0, dict(h=[.2, -1.85], b=[.2, -1.5], lean=-6))),
               note='Hauls a crane rope hand over hand.'),
 'rabbit_folk_listener': dict(o=dict(garment='robe', hood=True, scarf=True), tools=[], st=dict(h=[.1, -1.0], w=90, b=[.1, -1.0], lean=4),
               work=W((0, dict(head=4)), (1.2, dict(head=-2, lean=2)), (2.0, dict(head=6, lean=6)), (3.0, dict(head=4))), note='A quiet hooded figure at the well (the human front).'),
 'yard_keeper': dict(o=dict(garment='apron', belt='#3a2a20', build=.6), tools=[(p_ledger, 'LeftHand')], st=dict(h=[.15, -1.0], w=80, b=[.3, -1.35]),
               work=W((0, dict(head=8)), (.8, dict(h=[.5, -1.3], head=0, lean=6)), (1.6, dict(head=8))), note='The Lumen Ring market yard keeper: ledger and a beckon.'),
 'verge_trader': dict(o=dict(garment='coat', scarf=True, hat=True), tools=[], pack=True, st=dict(h=[.15, -1.0], w=80, b=[.15, -1.0]),
               work=W((0, {}), (.8, dict(h=[.5, -1.25], b=[.45, -1.25], lean=8)), (1.6, {})), note='A Verge trader with a pack frame, showing goods.'),
}

# ------------------------------------------------------------------ places: who works where, in what colours
# palette: c1 coat, c2 trim/apron, c3 legs, accents; guard colours by the district's law
GUARD = {'guard': ('#2e4a6b', '#c8c0a8', '#2a2a30'), 'veiled_flame': ('#4a4448', '#8a3a1e', '#2a2628'), 'house_retainers': ('#4a1e2a', '#b8903a', '#2a1e1e')}
PLACES = {   # id: (law, palette [c1, c2, c3, scarf/hat], jobs, note)
 'citadel_spine': ('guard', ['#5a5e68', '#a8a49c', '#2e3034', '#3a3a40'], ['guard', 'smith', 'letter_runner', 'sweeper'], 'Soldier town: iron greys.'),
 'civic_heart': ('veiled_flame', ['#2a2a30', '#d8d0c0', '#1e1e22', '#6a2a22'], ['clerk', 'guard', 'letter_runner', 'sweeper'], 'Clerks in black and paper.'),
 'crown_terraces': ('house_retainers', ['#2e4a3a', '#c8b48a', '#1e2a24', '#6a2a3a'], ['house_servant', 'guard', 'gardener', 'letter_runner'], 'The rich: deep green and gold.'),
 'dustveil': (None, ['#a8885a', '#7a5a3a', '#4a3a2a', '#8a4a2a'], ['stall_keeper', 'dock_porter', 'busker', 'beggar', 'fence'], 'Dust ochres, patched.'),
 'east_farms': ('guard', ['#8a7a5a', '#d8ccb0', '#4a4030', '#6a8a4a'], ['farmer', 'carter', 'bread_seller'], 'Farm linen and straw.'),
 'inkward': ('guard', ['#2a3a5a', '#e0d4b8', '#1e2430', '#4a4a7a'], ['scholar', 'letter_runner', 'lamp_trimmer', 'sweeper'], 'Ink blue and parchment.'),
 'lumen_ring': ('guard', ['#8a5a2a', '#e8d098', '#3a2a20', '#c87a2a'], ['lamp_trimmer', 'bread_seller', 'letter_runner', 'sweeper', 'busker', 'stall_keeper', 'yard_keeper'], 'The market: lamp gold and warm browns.'),
 'old_castle_town': ('veiled_flame', ['#2a3a6a', '#d8c898', '#1e2234', '#b8903a'], ['royal_servant', 'guard', 'stall_keeper'], 'Royal livery blue and cream.'),
 'outskirts': ('guard', ['#6a4a30', '#a88a60', '#3a2a20', '#5a5a3a'], ['settler', 'stable_hand', 'guard'], 'Leather and brown wool.'),
 'parkside': ('guard', ['#5a7a5a', '#e0d8c0', '#2e3a30', '#a86a5a'], ['gardener', 'bread_seller', 'letter_runner', 'busker'], 'Soft greens.'),
 'veinworks': ('guard', ['#6a4a3a', '#8a7060', '#2a2420', '#b8703a'], ['crane_worker', 'dock_porter', 'smith', 'sweeper'], 'Soot and copper.'),
 'warrenrow': ('guard', ['#5a5450', '#7a6e60', '#3a3430', '#6a5a48'], ['beggar', 'bread_seller', 'sweeper', 'rabbit_folk_listener'], 'The poor: faded greys, patched.'),
 # outer settlements (all in the Endless Reach today): plains nomad colours, sashes and wind-faded blues
 'endless_reach': (None, ['#8a7a60', '#c8b890', '#4a4030', '#3a6a8a'], ['farmer', 'carter', 'bread_seller', 'settler', 'verge_trader'], 'Reach villages: wind-faded plains colours.'),
}
HAIRS = {'a': ('short', 'B'), 'b': ('braid', 'A')}
HAIR_ALT = {'guard': 'short', 'beggar': 'long', 'busker': 'curls', 'scholar': 'bun', 'farmer': 'curls'}

def folk_body(place, job, v):
    law, pal, jobs, _ = PLACES[place]; jd = JOBS[job]; o0 = jd['o']
    c1, c2, c3, acc = pal
    if job == 'guard':
        c1, c2, c3 = GUARD[law or 'guard']
    hair, body = HAIRS[v]
    if v == 'b' and job in HAIR_ALT: hair = HAIR_ALT[job]
    o = dict(body=body, garment=o0.get('garment', 'coat'), c1=c1, c2=o0.get('c2fix', c2), c3=c3, hair=hair, hairC=HAIR, skin=SKIN, build=o0.get('build', .4 if v == 'a' else .2),
             hunch=o0.get('hunch', 0), belt=o0.get('belt', '#3a2a20'), boots='#2a2420')
    if o0.get('scarf'): o['scarf'] = acc
    if o0.get('hood'): o['hood'] = c3 if job != 'rabbit_folk_listener' else '#6a5e50'
    if o0.get('hat') and v == 'a': o['hat'] = acc if job != 'lamp_trimmer' else '#2a2420'
    if o0.get('satchel'): o['satchel'] = o0['satchel']
    if jd.get('helm'): o['helm'] = '#5a5e68' if law != 'house_retainers' else '#6a5a3a'
    H = {'a': 1.78, 'b': 1.66}[v] * (.94 if job in ('beggar', 'rabbit_folk_listener') else 1.0)
    J, B, sk = human(f'tf_{place}_{job}_{v}', H, o); s = H / 1.75
    for fn, bone in jd['tools']:
        for part in fn(J, s): add(B, bone, part)
    if jd.get('pack'):
        for part in p_pack(J, s): add(B, 'Chest', part)
    return J, B, sk, H

# ------------------------------------------------------------------ clips
def folk_clips(job):
    from anim_cast import clip, KP, f
    jd = JOBS[job]; st = dict(dict(ff=[.18, 0], fb=[-.18, 0], lean=1, cr=.02), **jd['st'])
    carry = jd.get('carry')
    out = [clip('TF_idle', [(0, KP(**st)), (1.4, KP(**dict(st, lean=st.get('lean', 0) + 1.5, cr=st.get('cr', 0) + .015, head=3))), (2.8, KP(**st))], loop=True, note='Breathing; the tool held.')]
    # walk: in place, 1.0 s per stride pair, arms swing unless the hands are busy
    sw = 0 if carry or job in ('beggar',) else .12; hh, bb = st['h'], st['b']
    def wk(lf, rf, s_):
        return KP(**dict(st, ff=lf, fb=rf, h=[hh[0] - s_, hh[1]] if not carry else hh, b=[bb[0] + s_, bb[1]] if jd['tools'] == [] or job in ('guard', 'smith', 'sweeper', 'farmer', 'settler', 'stable_hand', 'carter', 'lamp_trimmer', 'gardener') else bb,
                          lean=st.get('lean', 0) + 3, cr=.03))
    out.append(clip('TF_walk', [(0, wk([.26, 0], [-.26, 0], sw)), (.25, wk([0, 0], [0, -.13], 0)), (.5, wk([-.26, 0], [.26, 0], -sw)), (.75, wk([0, -.13], [0, 0], 0)), (1.0, wk([.26, 0], [-.26, 0], sw))],
                    loop=True, note='One stride pair 1.0 s at 1.4 m/s; drive the root.'))
    out.append(clip('TF_work', [(t, KP(**dict(st, **o))) for t, o in jd['work']], loop=True, note=jd['note']))
    # run (panic): arms up round the head, long strides, 0.6 s
    def rn(lf, rf, y, k):
        up = dict(h=[.22 - .14 * k, -1.32 - .12 * k], w=-60, b=[.22 + .14 * k, -1.32 + .12 * k]) if not carry else {}
        return KP(**dict(st, **up, ff=lf, fb=rf, lean=14, cr=.06 + y))
    out.append(clip('TF_run', [(0, rn([.38, 0], [-.34, -.1], 0, 1)), (.15, rn([0, 0], [0, -.3], -.03, 0)), (.3, rn([-.34, -.1], [.38, 0], 0, -1)), (.45, rn([0, -.3], [0, 0], -.03, 0)), (.6, rn([.38, 0], [-.34, -.1], 0, 1))],
                    loop=True, note='Panic run, 4.2 m/s; arms pumping high and tight.'))
    face = dict(h=[.22, -1.62], w=-90, b=[.22, -1.62], head=14, lean=10, ff=[.1, 0], fb=[-.24, 0])
    out.append(clip('TF_cry', [(0, KP(**st)), (.15, KP(**dict(st, **dict(face, lean=-6, head=-8)))), (.45, KP(**dict(st, **face))), (1.0, KP(**dict(st, **dict(face, cr=.06))))], [('cry', .15)], note='One shot, 1 s: a cry, hands to the face, as the panic starts.'))
    cw = dict(h=[.3, -1.12], w=-100, b=[.3, -1.14], cr=.42, lean=34, head=18, ff=[.22, 0], fb=[-.2, 0])
    out.append(clip('TF_cower', [(0, KP(**cw)), (.8, KP(**dict(cw, lean=36, cr=.43))), (1.6, KP(**cw))], loop=True, note='Crouched, arms over the head (shaken, or sheltering on the way in).'))
    call = dict(st, b=[.62, -1.62], head=-6, lean=-2, ff=[.28, 0]) if jd.get('shout_arm') == 'b' or any(bn == 'RightHand' for _, bn in jd['tools']) else dict(st, h=[.58, -1.62], w=-30, head=-6, lean=-2, ff=[.28, 0])
    out.append(clip('TF_shout', [(0, KP(**st)), (.25, KP(**call)), (1.1, KP(**call)), (1.5, KP(**st))], [('shout', .25)], note='One shot, 1.5 s: calls out with an arm up (a guard halts you, a trader cries wares).'))
    return out

def sets():
    for place, (_, _, jobs, _) in PLACES.items():
        for job in jobs:
            for v in ('a', 'b'): yield place, job, v

def main(out):
    import anim_models as AM
    from anim_cast import bake2
    from ramiris_models import assemble
    os.makedirs(out + '/anim/folk', exist_ok=True)
    man = {'fps': 60, 'interpolation': 'LINEAR', 'status': 'DRAFT', 'markers': {'skin': SKIN, 'hair': HAIR},
           'poses': {'idle': 'TF_idle', 'walk': 'TF_walk', 'work': 'TF_work', 'run': 'TF_run', 'cry': 'TF_cry', 'cower': 'TF_cower', 'shout': 'TF_shout'},
           'places': {p: dict(law=v[0], jobs=v[2], note=v[3]) for p, v in PLACES.items()}, 'jobs': {j: v['note'] for j, v in JOBS.items()}, 'sets': {}}
    cache = {}
    for place, job, v in sets():
        J, B, sk, H = folk_body(place, job, v); rig = AM.Rig(J)
        clips = folk_clips(job)
        key = f'tf_{place}_{job}_{v}'
        root = assemble(key + '_anims', J, B, {'height_m': H, 'place': place, 'job': job, 'variant': v, 'rig': 'SkeletonProfileHumanoid names'}, sk)
        info = write_glb(f'{out}/anim/folk/{key}_anims.glb', root, MATS, animations=bake2(rig, clips))
        man['sets'][key] = dict(file=f'anim/folk/{key}_anims.glb', kind='folk', place=place, job=job, variant=v, height_m=H, tris=info['tris'], bytes=info['bytes'],
                                clips=[c['meta'] for c in clips])
    json.dump(man, open(out + '/anim/clips_folk.json', 'w'), indent=1)
    return man

if __name__ == '__main__':
    m = main(sys.argv[1]); print(len(m['sets']), 'sets', sum(s['bytes'] for s in m['sets'].values()) // 1024, 'KB')
