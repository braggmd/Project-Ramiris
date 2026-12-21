"""Act 2 opening rooms (DRAFT, art thread v10, 2026-12-04): models for the greybox obstacle boxes of act2_spaces_blockout.json.
The game keeps every box for collision; each piece is built at its box's size (origin on the floor at the footprint's centre)
so it fits 1:1. Long pieces run along Z unless noted; a piece's working face is noted per piece.
* A2_cell_gate      6 x 3 x 0.5   the household yard's barred cell gates (two iron leaves in a stone frame, along X)
* A2_road_statue    1 x 2 x 1     the first stone statue on the trade road (a hooded watcher on a plinth)
* A2_trophy_stalls  4 x 1.2 x 10  the trophy market's stall row: counters of horns, hides and skulls, front on +X
* A2_herd_fence     1 x 1.2 x 14  the Reach herd fence: posts and three rails, a hay rack
* A2_cell_block     3 x 3 x 16    the Dustveil cells: a stone block of cells, doors and grilles on +X
* A2_well           3 x 1 x 3     the Listening Well's stone ring (open top: the water surface sits at 1 m)
* A2_lab_vats       3 x 2.5 x 8   the Mender's three vats with pipes and a catwalk rail
* A2_bar_counter    1.2 x 1.1 x 8 the tavern bar: plank top, kegs, mugs, a crystal lamp; front on +X
* A2_plinth         2 x 1 x 2     the polarity puzzle plinth: carved stone, two crystal poles
* A2_volt_pylon     1 x 6 x 1     a Volt pylon: iron lattice mast, coil, crystal head
* A2_barricade      16 x 1.5 x 1  the Spine barricade: carts, crates and stakes along X, stakes out to +Z
* A2_spine_gate     10 x 12 x 1   the Spine gate: stone arch, iron-bound leaves, along X
* A2_ransom_note    0.6 x 1 x 0.6 the ransom note's talk spot: a stool with the note pinned by a knife
Toon bands, no outlines; the Workshop palette at dusk. No oil: crystal and tallow light."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, piece

wood, woodL, woodD = M('#7a5a3c'), M('#9a7650'), M('#4e3a28')
iron, ironL, brass = M('#3a3c44'), M('#5a5c66'), M('#b8903a')
stone, stoneD, stoneL = M('#86806f'), M('#6a6458'), M('#a8a090')
crystal = M('#fff0c8', emit='#ffc870')
volt = M('#bfe6ff', emit='#7fc8ff')
hide, hideD, bone, horn = M('#8a6a4a'), M('#5a4232'), M('#e0d6bc'), M('#4a3a2c')
straw, cloth, paper = M('#c8a860'), M('#9a3a2e'), M('#e8e0c8')
sludge, glass = M('#2a2a22'), M('#6a8a7a')

@piece('A2_cell_gate', 'act2', '6 x 3 x 0.5', ['shut'], 'The household yard\'s barred cell gates: a stone frame, two iron-barred timber leaves, a cross bar. Along X.')
def _():
    ps = [bx(.6, 3, .5, stone, x, 0, 0) for x in (-2.7, 2.7)] + [bx(6, .4, .5, stoneD, 0, 2.6, 0)]
    for s in (-1, 1):
        cx = s * 1.2
        ps += [bx(2.3, .12, .14, woodD, cx, y, 0) for y in (.2, 1.3, 2.35)]
        ps += [cyl(.035, 2.5, iron, cx - 1.0 + k * .25, .1, 0, n=5) for k in range(9)]
    ps += [bx(3.2, .14, .2, iron, 0, 1.25, .18)] + [bx(.1, .3, .25, iron, x, 1.15, .16) for x in (-1.3, 1.3)]
    return ps, []

@piece('A2_road_statue', 'act2', '1 x 2 x 1', ['static'], 'The first stone statue on the trade road: a hooded watcher, hands on a sword point, on a weathered plinth. Faces +Z.')
def _():
    ps = [bx(1, .4, 1, stoneD), bx(.85, .1, .85, stone, 0, .4, 0)]
    ps += [cyl(.32, 1.1, stone, 0, .5, 0, n=8, r1=.22), P(ellipsoid(.17, .2, .17, 4, 7), stoneL, (0, 1.72, .02)), cyl(.22, .3, stone, 0, 1.55, 0, n=8, r1=.1)]
    ps += [bx(.06, .9, .04, stoneL, 0, .55, .3), bx(.3, .05, .06, stoneL, 0, 1.0, .3), bx(.22, .12, .12, stone, 0, 1.03, .26)]
    return ps, []

@piece('A2_trophy_stalls', 'act2', '4 x 1.2 x 10', ['static'], 'The trophy market\'s stall row: three plank counters of beast trophies (horn racks, hides, skulls). Along Z, front on +X.')
def _():
    ps = []
    for k, z in enumerate((-3.3, 0, 3.3)):
        ps += [bx(3.8, .9, 3.0, wood if k % 2 else woodD, 0, 0, z), bx(4, .06, 3.2, woodL, 0, .9, z)]
        ps += [bx(.08, .25, 2.8, hide if k != 1 else hideD, 1.95, .6, z)]
        ps += [P(ellipsoid(.16, .12, .2, 3, 6), bone, (.9, 1.03, z - .6 + j * .6)) for j in range(3)]
        ps += [P(seg((.2 + j * .5, .96, z + .9), (.5 + j * .5, 1.2, z + 1.25), .05, .01, 5), horn) for j in range(3)]
        ps += [bx(1.5, .04, 1.1, hide, -.8, .96, z + .3, ry=12 * (k - 1))]
    return ps, []

@piece('A2_herd_fence', 'act2', '1 x 1.2 x 14', ['static'], 'The Reach herd fence: split posts every 2 m, three rails, a hay rack at the middle. Along Z.')
def _():
    ps = [bx(.16, 1.2, .16, woodD, 0, 0, -7 + k * 2) for k in range(8)]
    ps += [bx(.08, .1, 14, wood, .1, y, 0) for y in (.3, .65, 1.0)]
    ps += [bx(.7, .5, 1.4, woodL, -.12, .1, 0), P(ellipsoid(.38, .25, .7, 3, 6), straw, (-.12, .65, 0))]
    return ps, []

@piece('A2_cell_block', 'act2', '3 x 3 x 16', ['static'], 'The Dustveil cells: a stone block of four cells, plank doors with barred grilles on +X, a roof ledge.')
def _():
    ps = [bx(3, 2.8, 16, stone), bx(3.2, .2, 16.2, stoneD, 0, 2.8, 0)]
    for k in range(4):
        z = -6 + k * 4
        ps += [bx(.08, 2.1, 1.3, woodD, 1.52, 0, z), bx(.06, .5, .7, iron, 1.57, 1.3, z)]
        ps += [cyl(.025, .5, ironL, 1.6, 1.3, z - .25 + j * .125, n=4) for j in range(5)]
        ps += [bx(.3, .12, 1.6, stoneD, 1.4, 2.1, z)]
    return ps, []

@piece('A2_well', 'act2', '3 x 1 x 3', ['static'], 'The Listening Well: a ring of dressed stone with an open top (the water sits at 1 m), a crank frame low on one side.')
def _():
    ps = []
    for k in range(12):
        a = k * math.pi / 6
        ps.append(bx(.9, 1.0, .35, stone if k % 2 else stoneL, math.sin(a) * 1.3, 0, math.cos(a) * 1.3, ry=math.degrees(a)))
    ps += [bx(.95, .1, .5, stoneD, math.sin(k * math.pi / 6) * 1.25, .95, math.cos(k * math.pi / 6) * 1.25, ry=math.degrees(k * math.pi / 6)) for k in range(12)]
    ps += [P(prism(16, 1.1, 1.1, .02), glass, (0, .85, 0))]
    return ps, []

@piece('A2_lab_vats', 'act2', '3 x 2.5 x 8', ['static'], 'The Mender\'s vats: three iron-hooped tubs of black sludge on a plinth, pipes between them, a rail. Along Z.')
def _():
    ps = [bx(3, .3, 8, stoneD)]
    for z in (-2.6, 0, 2.6):
        ps += [cyl(1.2, 1.9, iron, 0, .3, z, n=12), cyl(1.25, .1, ironL, 0, .6, z, n=12), cyl(1.25, .1, ironL, 0, 1.6, z, n=12), cyl(1.1, .02, sludge, 0, 2.17, z, n=12)]
    ps += [P(seg((0, 2.3, -2.6), (0, 2.3, 2.6), .1, .1, 6), brass)] + [cyl(.08, .3, brass, 0, 2.2, z, n=6) for z in (-2.6, 0, 2.6)]
    return ps, []

@piece('A2_bar_counter', 'act2', '1.2 x 1.1 x 8', ['static'], 'The tavern bar: a panelled front on +X, a plank top, kegs, mugs and a crystal lamp. Along Z.')
def _():
    ps = [bx(1.1, 1.02, 8, woodD), bx(1.2, .08, 8, woodL, 0, 1.02, 0)]
    ps += [bx(.04, .8, .9, wood, .56, .12, -3.5 + k) for k in range(8)]
    ps += [cyl(.05, .12, brass, .1, 1.1, -3 + k * .9, n=6) for k in range(6)]
    ps += [cyl(.28, .5, wood, -.25, 1.1, z, n=8, rz=90) for z in (2.8, 3.4)]
    ps += [cyl(.06, .06, brass, 0, 1.1, -.5, n=6), P(prism(6, .05, .02, .18), crystal, (0, 1.16, -.5))]
    return ps, []

@piece('A2_plinth', 'act2', '2 x 1 x 2', ['static'], 'The polarity puzzle plinth: a carved stone drum, a slab top with two crystal poles (warm and Volt blue).')
def _():
    ps = [cyl(1.0, .2, stoneD, 0, 0, 0, n=10), cyl(.85, .7, stone, 0, .2, 0, n=10, r1=.8), cyl(.95, .1, stoneL, 0, .9, 0, n=10)]
    ps += [P(prism(5, .1, 0, .3), crystal, (-.45, .98, 0)), P(prism(5, .1, 0, .3), volt, (.45, .98, 0))]
    ps += [bx(.06, .5, .02, stoneD, 0, .3, .86 * s, ry=0) for s in (-1, 1)]
    return ps, []

@piece('A2_volt_pylon', 'act2', '1 x 6 x 1', ['static'], 'A Volt pylon: a tapered iron lattice mast, a copper coil near the top, a blue crystal head.')
def _():
    ps = [bx(1, .3, 1, stoneD)]
    for x, z in ((-.35, -.35), (.35, -.35), (.35, .35), (-.35, .35)):
        ps.append(P(seg((x, .3, z), (x * .4, 5.3, z * .4), .05, .04, 4), iron))
    ps += [bx(.7 - y * .08, .05, .7 - y * .08, ironL, 0, .3 + y * .9, 0) for y in range(6)]
    ps += [cyl(.22, .4, brass, 0, 4.7, 0, n=8), P(prism(6, .2, 0, .7), volt, (0, 5.3, 0))]
    return ps, []

@piece('A2_barricade', 'act2', '16 x 1.5 x 1', ['static'], 'The Spine barricade: an overturned cart, crates, barrels and a plank wall, sharpened stakes leaning out to +Z. Along X.')
def _():
    ps = [bx(16, .9, .5, woodD, 0, 0, -.2)]
    ps += [bx(1.0, .9, .9, wood if k % 2 else woodL, -7 + k * 2.1, .0, 0, ry=8 * (k % 3 - 1)) for k in range(7)]
    ps += [bx(3.2, 1.2, .2, woodL, -3, .15, .35, rx=-8), cyl(.6, .15, woodD, -4.2, .6, .5, n=10, rx=90), cyl(.6, .15, woodD, -1.8, .6, .5, n=10, rx=90)]
    ps += [cyl(.3, .8, wood, 4.5 + k * .7, 0, -.1, n=8) for k in range(3)]
    ps += [P(seg((-7.5 + k * 1.0, 0, -.1), (-7.5 + k * 1.0, 1.5, .5), .07, .0, 4), woodD) for k in range(16)]
    return ps, []

@piece('A2_spine_gate', 'act2', '10 x 12 x 1', ['shut'], 'The Spine gate: a stone arch and towers in the wall, two iron-bound timber leaves, a portcullis edge. Along X.')
def _():
    ps = [bx(1.6, 12, 1, stone, x, 0, 0) for x in (-4.2, 4.2)] + [bx(10, 2.6, 1, stoneD, 0, 9.4, 0)]
    for s in (-1, 1):
        ps += [bx(.5, 9.3, .4, wood if k % 2 else woodL, s * (.27 + k * .52), 0, 0) for k in range(7)]
        ps += [bx(3.6, .2, .5, iron, s * 1.9, y, 0) for y in (1, 4.5, 8)]
    ps += [cyl(.05, 1.2, iron, -3.1 + k * .5, 8.3, .4, n=4) for k in range(13)]
    ps += [bx(10.4, .4, 1.2, stoneL, 0, 11.6, 0)]
    return ps, []

@piece('A2_ransom_note', 'act2', '0.6 x 1 x 0.6', ['static'], 'The ransom note: a three-legged stool by the door, the note pinned to a post with a knife. Faces +Z.')
def _():
    ps = [cyl(.25, .06, wood, 0, .5, 0, n=8)] + [P(seg((math.sin(a) * .18, 0, math.cos(a) * .18), (math.sin(a) * .1, .5, math.cos(a) * .1), .025, .02, 4), woodD) for a in (0, 2.1, 4.2)]
    ps += [bx(.12, 1.0, .12, woodD, 0, 0, -.25), bx(.22, .3, .01, paper, 0, .62, -.18, rz=4), bx(.02, .02, .18, iron, 0, .72, -.12), bx(.04, .04, .06, wood, 0, .72, -.02)]
    return ps, []

if __name__ == '__main__':
    import sys, os
    from level_models import PIECES
    from ramiris_models import MATS
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for p in PIECES:
        if p['id'].startswith('A2_'):
            parts, kids = p['fn']()
            root = Node(p['id'], parts=parts, children=kids, extras={'kit': p['kit'], 'size_m': p['size'], 'states': p['states']})
            print(p['id'], write_glb(f"{out}/{p['id']}.glb", root, MATS))
