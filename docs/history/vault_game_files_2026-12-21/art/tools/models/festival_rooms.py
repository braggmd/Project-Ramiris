"""Festival escape rooms and stalls (DRAFT, art thread v10, 2026-12-04): the pieces the opening's greybox rooms needed
that no kit had. The game's FestivalCourse keeps every box for collision and logic; these sit over them.
* The family flat: FE_bed, FE_table_set, FE_shelf, FE_rug, FE_door_open, FE_wall_lamp (crystal, no oil).
* The Warrenrow shelter yard: FE_yard_stall, FE_yard_stall_rope (the third stall), FE_rope_post, FE_names_wall, FE_floor_cobble.
* The Dustveil hiding room: FE_hide_bedroll (tallow stub, tin cup, bundle), FE_floor_planks (also the flat).
* The plaza's festival stalls: FE_fest_stall (child-height, 2 x 2 at 1.1 m, the roof is the tag game's ledge).
* The Lockdown gate: FE_gate_lockdown (11.5 m iron-bound double gate, barred).
Frames: y up, origin on the floor at the footprint's centre. Stalls: counter on +Z. Doors and walls: +Z faces the street.
Toon bands, no outlines; the Workshop palette at dusk."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, piece

wood, woodL, woodD = M('#7a5a3c'), M('#9a7650'), M('#4e3a28')
plank, plankD = M('#8a6a48'), M('#6e5238')
canvasR, canvasC, canvasG = M('#9a3a2e'), M('#e2d2b0'), M('#5a6e4a')
cloth, clothB, quilt = M('#b8a888'), M('#4a5a7a'), M('#8a4a3a')
brassD = M('#8a6a2a')
iron, brass, stone, stoneD = M('#3a3c44'), M('#b8903a'), M('#86806f'), M('#77705f')
crystal = M('#fff0c8', emit='#ffc870')
tallow, flame = M('#e8dcb8'), M('#ffb050', emit='#ff9030')
fruit, fruitG, bread, rope = M('#c8502e'), M('#8aa040'), M('#c89a58'), M('#b89a68')
ash, char = M('#4a4440'), M('#241e1c')
scratch = M('#2a221a')

# ------------------------------------------------------------------ the family flat
@piece('FE_bed', 'festival', '2.0 x 0.95', ['static'], 'A family bed: timber frame, straw mattress, a red quilt half turned back, one pillow. Long axis X.')
def _():
    ps = [bx(2.0, .3, .95, wood, 0, .1, 0), bx(1.9, .14, .85, cloth, 0, .4, 0), bx(1.2, .06, .9, quilt, .3, .52, 0), bx(.4, .1, .6, canvasC, -.7, .54, 0)]
    ps += [bx(.08, .7, .95, woodD, -1.0, 0, 0), bx(.08, .45, .95, woodD, 1.0, 0, 0)]
    ps += [bx(.08, .12, .08, woodD, x, 0, z) for x in (-.95, .95) for z in (-.42, .42)]
    return ps, []

@piece('FE_table_set', 'festival', '1.4 x 0.8 table, two stools', ['static'], 'The supper table: four legs, a bowl, a loaf, two cups, a small crystal lamp; a stool each side.')
def _():
    ps = [bx(1.4, .06, .8, woodL, 0, .74, 0)] + [bx(.07, .74, .07, wood, x, 0, z) for x in (-.62, .62) for z in (-.33, .33)]
    for x in (-.95, .95): ps += [cyl(.2, .05, wood, x, .44, 0, n=8)] + [bx(.05, .44, .05, woodD, x + dx, 0, dz) for dx, dz in ((-.1, -.1), (.1, -.1), (0, .12))]
    ps += [cyl(.16, .07, M('#a8784a'), -.25, .8, .05, n=8, r1=.11), P(ellipsoid(.14, .06, .08, 3, 6), bread, (.25, .82, -.05))]
    ps += [cyl(.04, .09, iron, x, .8, .25, n=6) for x in (-.5, .45)]
    ps += [cyl(.06, .03, brass, .5, .8, -.22, n=6), P(prism(6, .035, .015, .14), crystal, (.5, .83, -.22))]
    return ps, []

@piece('FE_shelf', 'festival', '1.2 x 0.35 x 1.8', ['static'], 'A wall shelf against the back wall: three boards of pots, jars and a few books. Back on -Z.')
def _():
    ps = [bx(.06, 1.8, .35, woodD, x, 0, 0) for x in (-.6, .6)] + [bx(1.2, .04, .35, wood, 0, y, 0) for y in (.05, .62, 1.2, 1.76)]
    ps += [cyl(.09, .22, M('#a8684a'), -.35, .66, 0, n=7, r1=.07), cyl(.07, .16, M('#6a7a8a'), -.1, .66, .02, n=7), cyl(.1, .2, M('#c8b890'), .3, .66, 0, n=7, r1=.08)]
    ps += [bx(.06, .26, .2, c, -.4 + i * .08, 1.24, 0) for i, c in enumerate((quilt, clothB, canvasG, woodL, quilt))]
    ps += [cyl(.12, .1, bread, .3, 1.24, 0, n=8), cyl(.08, .18, M('#8a8070'), .0, 1.8, 0, n=6)]
    return ps, []

@piece('FE_rug', 'festival', '2.2 x 1.4', ['static'], 'A woven rug: blue field, cream border, a red stripe.')
def _():
    return [bx(2.2, .015, 1.4, canvasC, 0, 0, 0), bx(1.9, .02, 1.1, clothB, 0, 0, 0), bx(1.9, .025, .14, quilt, 0, 0, 0)], []

@piece('FE_door_open', 'festival', '1.2 x 2.2 opening', ['static'], 'A door frame for a 1.2 m opening, lintel at 2.2 m, the leaf swung open inward (-Z), a stone step out (+Z).')
def _():
    ps = [bx(.12, 2.3, .3, woodD, x, 0, 0) for x in (-.62, .62)] + [bx(1.36, .16, .32, woodD, 0, 2.2, 0)]
    leaf = [bx(.06, 2.1, .95, wood, 0, 0, -.48), bx(.08, .1, .95, woodD, 0, .4, -.48), bx(.08, .1, .95, woodD, 0, 1.6, -.48), cyl(.03, .03, brass, .05, 1.0, -.85, n=6, rz=90)]
    for p in leaf: p.V = p.V + np.array([-.56, 0, 0])
    return ps + leaf + [bx(1.3, .12, .4, stone, 0, 0, .32)], []

@piece('FE_wall_lamp', 'festival', '0.3 x 0.4', ['lit', 'dark'], 'A crystal wall lamp on a brass bracket (no oil in the world): the crystal glows warm. Wall on -Z.')
def _():
    ps = [bx(.12, .2, .04, brass, 0, 0, 0), P(seg((0, .1, .02), (0, .14, .2), .015, .015, 5), iron), cyl(.05, .03, brass, 0, .1, .2, n=6)]
    return ps, [Node('lit', parts=[P(prism(6, .05, .02, .16), crystal, (0, .13, .2))]), Node('dark', parts=[P(prism(6, .05, .02, .16), M('#8a8678'), (0, .13, .2))])]

@piece('FE_floor_planks', 'festival', '2 x 2 tile', ['static'], 'Floorboards: eight planks along X in two tones, the joints showing. Top at y 0.')
def _():
    return [bx(2.0, .05, .24, plank if i % 3 else plankD, (i % 2) * .05, -.05, -.875 + i * .25) for i in range(8)], []

# ------------------------------------------------------------------ the Warrenrow shelter yard
@piece('FE_floor_cobble', 'festival', '2 x 2 tile', ['static'], 'Worn yard flagstones, uneven, in two greys. Top at y 0.')
def _():
    ps = []
    for i in range(3):
        for j in range(3):
            w = .62 + ((i * 7 + j * 3) % 3) * .02
            ps.append(bx(w, .06 + ((i + j) % 2) * .015, w, stone if (i + j) % 2 else stoneD, -.67 + i * .67, -.06, -.67 + j * .67, ry=(i * 5 + j * 11) % 9 - 4))
    return ps, []

def _yard_stall(red):
    top = canvasR if red else canvasG
    ps = [bx(1.7, .06, 2.1, woodL, 0, .8, 0), bx(1.6, .8, .06, wood, 0, 0, -1.0)] + [bx(.08, 1.1, .08, woodD, x, 0, z) for x in (-.8, .8) for z in (-1.0, 1.0)]
    ps += [P(box(1.9, .04, 2.2), top, (0, 1.08, 0), rx=0, rz=6)]
    ps += [P(box(.5, .4, .5), wood, (-.4, .2, .5)), P(box(.4, .3, .4), woodD, (-.4, .55, .5), ry=12)]
    if red:
        for k in range(3): ps.append(P(prism(10, .2, .2, .1), rope, (.2 - k * .22, .86, -.4 + k * .4)))
    else:
        ps += [P(ellipsoid(.07, .07, .07, 3, 6), fruit if k % 2 else fruitG, (.1 + (k % 3) * .16, .9, -.5 + (k // 3) * .2)) for k in range(9)]
    return ps, []
@piece('FE_yard_stall', 'festival', '1.8 x 2.2 x 1.1', ['static'], 'A shelter-yard stall: a plank counter on four posts under a green cloth, crates, a few apples. Long axis Z.')
def _(): return _yard_stall(False)
@piece('FE_yard_stall_rope', 'festival', '1.8 x 2.2 x 1.1', ['static'], 'The third stall, the rope stall: red cloth, coils of rope on the counter. Long axis Z.')
def _(): return _yard_stall(True)

@piece('FE_rope_post', 'festival', '0.2 x 1.8', ['static'], 'The rope stall\'s post: a timber post with a coil hung on a peg and a loose end.')
def _():
    return [bx(.18, 1.8, .18, woodD, 0, 0, 0), P(prism(10, .22, .22, .08), rope, (0, 1.25, .14), rx=90), P(seg((.1, 1.1, .14), (.15, .1, .25), .02, .02, 4), rope)], []

@piece('FE_names_wall', 'festival', '2.8 x 1.3 board', ['static'], 'The names wall by the gate: weathered boards with scratched names (those who did not make the stair), stubs of tallow candles and ribbons below. Faces +Z.')
def _():
    ps = [bx(2.8, 1.3, .08, M('#8a7e68'), 0, 0, 0)] + [bx(2.8, .02, .1, woodD, 0, y, 0) for y in (.0, .43, .86, 1.28)]
    rnd = np.random.default_rng(7)
    for row in range(5):
        x = -1.25
        while x < 1.15:
            w = .18 + rnd.random() * .32
            ps.append(bx(w, .035, .02, scratch, x + w / 2, .14 + row * .23, .045)); x += w + .12
    for k in range(5):
        x = -1.1 + k * .55
        ps += [cyl(.025, .08 + (k % 3) * .04, tallow, x, -.0, .16, n=6)]
    ps += [P(box(.04, .3, .01), canvasR if k % 2 else clothB, (-1.0 + k * .7, -.2, .06), rz=8) for k in range(4)]
    return ps, [Node('flame', parts=[P(prism(5, .015, 0, .05), flame, (-1.1 + k * .55, .08 + (k % 3) * .04, .16)) for k in (0, 2, 4)])]

# ------------------------------------------------------------------ the Dustveil hiding room
@piece('FE_hide_bedroll', 'festival', '1.0 x 2.2', ['lit', 'unlit'], 'The hiding room\'s bedroll: a thin roll on sacking, a folded grey blanket, a bundle, a tin cup and a tallow stub (flame). Long axis Z.')
def _():
    ps = [bx(1.0, .05, 2.2, M('#7a6a50'), 0, 0, 0), bx(.8, .08, 1.7, cloth, 0, .04, .15), bx(.75, .06, .5, M('#6a6a70'), 0, .12, .55), P(ellipsoid(.3, .12, .2, 3, 6), cloth, (0, .12, -.85))]
    ps += [P(ellipsoid(.18, .14, .14, 3, 6), M('#6a5a40'), (.62, .14, -.7)), cyl(.04, .08, M('#9a9ca4'), .62, 0, .2, n=6), cyl(.03, .07, tallow, .65, 0, -.1, n=6)]
    return ps, [Node('flame', parts=[P(prism(5, .015, 0, .05), flame, (.65, .07, -.1))])]

# ------------------------------------------------------------------ the plaza's festival stalls
@piece('FE_fest_stall', 'festival', '2 x 2, roof 1.1', ['idle', 'burning', 'burnt'], 'A festival stall at child-ledge height (the tag game runs over its roof): a striped red and cream canvas roof at 1.1 m on four posts, a scalloped valance, a counter on +Z with fruit, ribbons and a crystal lamp. Burns (cloth) and leaves a charred frame.')
def _():
    frame = [bx(.07, 1.05, .07, woodD, x, 0, z) for x in (-.93, .93) for z in (-.93, .93)]
    frame += [bx(1.86, .7, .26, wood, 0, 0, .76), bx(1.94, .05, .34, woodL, 0, .7, .76)]
    goods = [P(ellipsoid(.07, .07, .07, 3, 6), fruit if k % 2 else fruitG, (-.7 + k * .17, .8, .72)) for k in range(5)]
    goods += [cyl(.05, .03, brass, .55, .75, .76, n=6), P(prism(6, .04, .015, .14), crystal, (.55, .78, .76))]
    roof = []
    for k in range(6):
        roof.append(P(box(2.04 / 6, .05, 2.1), canvasR if k % 2 == 0 else canvasC, (-1.02 + (k + .5) * 2.04 / 6, 1.075, 0)))
    for k in range(10):
        roof.append(P(prism(3, .1, .1, .03, rot=math.pi / 6), canvasR if k % 2 == 0 else canvasC, (-.92 + k * .204, .98, 1.06), rx=90))
    roof += [P(box(.04, .3, .01), c, (-.6 + k * .4, .82, 1.06), rz=6 * (k - 1)) for k, c in enumerate((clothB, quilt, canvasG, M('#d8b040')))]
    charred = [bx(1.9, .04, 2.0, char, 0, 1.04, 0)] + [P(box(.3, .02, .5), ash, (-.5 + k * .5, .02, -.3 + k * .2), ry=k * 20) for k in range(3)]
    return frame + goods, [Node('cloth', parts=roof), Node('charred', parts=charred)]

# ------------------------------------------------------------------ the Lockdown gate
@piece('FE_gate_lockdown', 'festival', '11.5 x 3.9', ['shut', 'open'], 'The Lockdown gate across the Spine landing: two iron-bound timber leaves, studs, a heavy bar in iron brackets. Along X, outside +Z.')
def _():
    ps = [bx(11.6, .2, .5, iron, 0, 3.75, 0)]
    for s in (-1, 1):
        for k in range(10):
            ps.append(bx(.56, 3.75, .3, wood if k % 2 else woodL, s * (.3 + k * .57), 0, 0))
        ps += [bx(5.7, .14, .36, iron, s * 2.9, y, 0) for y in (.4, 1.8, 3.2)]
        ps += [cyl(.04, .05, brass, s * (.6 + k * 1.1), y + .07, .18, n=6, rx=90) for k in range(5) for y in (.4, 1.8, 3.2)]
    bar = [bx(8.0, .28, .22, woodD, 0, 1.9, .3)] + [bx(.12, .5, .3, iron, x, 1.8, .3) for x in (-3.5, -1.2, 1.2, 3.5)]
    return ps, [Node('bar', parts=bar)]


# ------------------------------------------------------------------ the plaza's last props (v10, 12/04 later)
@piece('FE_bell_small', 'festival', '0.5 bell', ['idle', 'ringing'], 'A small brass festival bell, centred on its middle (the game rings it with a thrown pebble): flared lip, crown loop, iron clapper.')
def _():
    ps = [P(prism(10, .26, .14, .36), brass, (0, -.2, 0)), P(prism(10, .14, .05, .1), brass, (0, .16, 0)), P(prism(8, .05, .05, .06), brassD, (0, .25, 0), rx=90)]
    ps += [cyl(.025, .2, iron, 0, -.26, 0, n=5), P(ellipsoid(.045, .045, .045, 3, 5), iron, (0, -.27, 0))]
    return ps, [Node('rings', parts=[P(prism(14, .4, .4, .01), M('#ffe0a0', emit='#ffd070'), (0, -.1, 0))])]

@piece('FE_bell_post', 'festival', '0.2 x 2.6 post, 0.4 arm', ['static'], 'The bell post: a timber post with a bracket arm out on +Z and a hook where the bell hangs (0.4 out, 2.45 up), a bunting tail.')
def _():
    ps = [bx(.18, 2.6, .18, woodD, 0, 0, 0), bx(.12, .1, .55, wood, 0, 2.45, .2), P(seg((0, 2.0, .05), (0, 2.45, .35), .03, .03, 4), woodD)]
    ps += [cyl(.015, .08, iron, 0, 2.37, .4, n=5), bx(.24, .1, .24, wood, 0, 0, 0)]
    ps += [P(prism(3, .09, .09, .02, rot=math.pi / 6), c, (0, 2.3 - k * .22, .1), rx=90, rz=90) for k, c in enumerate((canvasR, canvasC, canvasR))]
    return ps, []

@piece('FE_pebble_bowl', 'festival', '0.8 x 0.5', ['static'], 'The bell game\'s pebble bowl: a squat coopered tub on a stool, heaped with river pebbles.')
def _():
    ps = [cyl(.4, .38, wood, 0, .12, 0, n=12, r1=.34), cyl(.41, .04, iron, 0, .16, 0, n=12), cyl(.38, .04, iron, 0, .44, 0, n=12), bx(.5, .12, .5, woodD, 0, 0, 0)]
    rnd = np.random.default_rng(3)
    ps += [P(ellipsoid(.05, .035, .045, 3, 5), stone if k % 2 else stoneD, (rnd.uniform(-.25, .25), .5 + rnd.uniform(0, .05), rnd.uniform(-.25, .25))) for k in range(14)]
    return ps, []

@piece('FE_balcony_deck', 'festival', '3 x 0.2 x 12 (stretch to fit)', ['static'], 'The speech gallery deck: planks across on two beams, carved bracket ends. Long along Z, top at 0.2.')
def _():
    ps = [bx(3, .06, .5, plank if k % 2 else plankD, 0, .14, -5.75 + k * .5) for k in range(24)]
    ps += [bx(.2, .16, 12, woodD, x, 0, 0) for x in (-1.2, 1.2)]
    return ps, []

@piece('FE_balcony_rail', 'festival', '0.2 x 1 x 12 (stretch to fit)', ['static'], 'The gallery balustrade: a top rail, turned balusters, and a festival cloth hung down its outer face (red and cream). Long along Z.')
def _():
    ps = [bx(.2, .08, 12, woodL, 0, .92, 0), bx(.16, .08, 12, wood, 0, 0, 0)]
    ps += [cyl(.04, .84, wood, 0, .08, -5.8 + k * .4, n=6) for k in range(30)]
    ps += [bx(.02, .9, 1.9, canvasR if k % 2 == 0 else canvasC, .12, -.9, -5 + k * 2) for k in range(6)]
    return ps, []

@piece('FE_balcony_post', 'festival', '0.2 x 3.8 (stretch to fit)', ['static'], 'A gallery post: a square timber post on a stone foot, a carved knee brace up to the deck.')
def _():
    return [bx(.36, .3, .36, stone, 0, 0, 0), bx(.2, 3.8, .2, woodD, 0, 0, 0), P(seg((0, 2.9, 0), (0, 3.75, .7), .05, .05, 4), wood), P(seg((0, 2.9, 0), (0, 3.75, -.7), .05, .05, 4), wood)], []

# ------------------------------------------------------------------ the course's last grey boxes (v10, 12/04 night)
@piece('FE_stall_backs', 'festival', '0.3 x 2.2 x 14 (along Z)', ['static'], 'The backs of the stall row on the hooded alley: plank panels between posts, stacked crates, a hung tarp and rope. Both faces dressed. Long along Z.')
def _():
    ps = [bx(.24, 2.2, .24, woodD, 0, 0, -7 + k * 2) for k in range(8)]
    ps += [bx(.12, 2.0, 1.9, plank if k % 2 else plankD, 0, 0, -6 + k * 2) for k in range(7)]
    ps += [bx(.3, .12, 14, wood, 0, 2.08, 0)]
    ps += [bx(.03, 1.1, 1.6, canvasC if k % 2 else canvasG, s * .08, .7, -4.5 + k * 4.5) for k in range(3) for s in (-1, 1)]
    ps += [P(seg((s * .1, 1.9, -6.8), (s * .1, 1.75, 6.8), .02, .02, 4), rope) for s in (-1, 1)]
    return ps, []

@piece('FE_hand_cart', 'festival', '2 x 1.0 x 1.5', ['static'], 'The hooded alley cart: a plank deck at 0.8-1.0 m on four spoked wheels, open underneath (the crawl space), shafts out on +Z, sacks and a tarp on the deck. Long along Z.')
def _():
    ps = [bx(1.5, .2, 2.0, plank, 0, .8, 0), bx(.08, .3, 2.0, woodD, -.72, 1.0, 0), bx(.08, .3, 2.0, woodD, .72, 1.0, 0)]
    for x in (-.8, .8):
        for z in (-.62, .62):
            ps += [cyl(.4, .07, woodD, x, .45, z, n=12, rz=90), cyl(.08, .1, iron, x, .45, z, n=6, rz=90)]
            ps += [P(seg((x, .45, z), (x, .45 + .36 * math.cos(a), z + .36 * math.sin(a)), .02, .02, 4), wood) for a in (0, 1.05, 2.1, 3.15, 4.2, 5.25)]
    ps += [bx(1.7, .08, .08, iron, 0, .41, z) for z in (-.62, .62)]
    ps += [P(seg((x, .85, .95), (x * .6, .55, 1.9), .04, .03, 4), wood) for x in (-.5, .5)]
    ps += [P(ellipsoid(.3, .22, .25, 3, 6), cloth, (-.3 + k * .35, 1.2, -.5 + k * .45)) for k in range(3)]
    ps += [bx(1.2, .04, .9, canvasG, .05, 1.05, .45, rz=4)]
    return ps, []

@piece('FE_stair_foot', 'festival', '2.5 x 0.4 x 4 (along Z)', ['static'], 'The foot of the halo stair: a dressed stone step in two shallow tiers, a carved riser band, worn edges, festival tallow cups on the upper tier. Long along Z, the low tier on +X.')
def _():
    ps = [bx(2.5, .2, 4, stoneD), bx(1.5, .2, 4, stone, -.5, .2, 0)]
    ps += [bx(.04, .08, 3.9, brassD, 1.25, .06, 0), bx(.04, .08, 3.9, brassD, .25, .26, 0)]
    ps += [bx(.5, .02, .9, M('#a8a090') if k % 2 else stone, -.8 + (k % 2) * .6, .4, -1.5 + k * 1.0) for k in range(4)]
    ps += [cyl(.05, .06, tallow, -.6, .4, z, n=6) for z in (-1.6, -.4, .8, 1.7)]
    return ps, [Node('flames', parts=[P(prism(5, .015, 0, .05), flame, (-.6, .46, z)) for z in (-1.6, -.4, .8, 1.7)])]

@piece('FE_fallen_frame', 'festival', '2.4 x 0.12 x 1.2', ['static'], 'The collapsed stall frame over the pinned runner: the roof frame of a festival stall fallen flat, three cross boards on two rails, a snapped post, torn striped canvas hanging off one edge. Fits a 0.12 m slab, centred.')
def _():
    ps = [bx(2.4, .06, .1, woodD, 0, -.06, z) for z in (-.5, .5)]
    ps += [bx(.18, .06, 1.2, plank if k % 2 else plankD, -1.0 + k * .5, 0, 0) for k in range(5)]
    ps += [P(seg((1.15, 0, .5), (1.6, -.05, .7), .05, .04, 4), woodD), P(seg((-1.15, 0, -.5), (-1.5, .02, -.9), .05, .04, 4), woodD)]
    ps += [P(box(.4, .01, 1.0), canvasR if k % 2 == 0 else canvasC, (-.6 + k * .4, .065, 0), rz=3 * (k - 1)) for k in range(4)]
    ps += [bx(1.0, .4, .01, canvasR, .3, -.42, .6, rx=8)]
    return ps, []

@piece('FE_satchel', 'festival', '0.4 x 0.3 x 0.2', ['static'], 'The Cult runner\'s satchel: worn leather with a flap, a strap and a brass buckle. Centred.')
def _():
    return [bx(.38, .26, .18, M('#7a5a34'), 0, -.15, 0), bx(.38, .1, .2, M('#5e4428'), 0, .02, .01, rx=-10), cyl(.025, .02, brass, 0, -.02, .1, n=6, rx=90),
            P(seg((-.17, .08, 0), (.17, .08, 0), .02, .02, 4), M('#4a3420'))], []

if __name__ == '__main__':
    import sys, os
    from level_models import PIECES
    from ramiris_models import MATS
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for p in PIECES:
        if p['id'].startswith('FE_'):
            parts, kids = p['fn']()
            root = Node(p['id'], parts=parts, children=kids, extras={'kit': p['kit'], 'size_m': p['size'], 'states': p['states']})
            print(p['id'], write_glb(f"{out}/{p['id']}.glb", root, MATS))
