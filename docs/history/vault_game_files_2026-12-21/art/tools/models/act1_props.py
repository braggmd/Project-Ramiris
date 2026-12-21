"""Act 1 props (DRAFT, art thread, 2026-12-04): the greybox pieces left in the first two hours that no kit covered.
* LU_cot: a shelter cot (the overflow shelter's rows): timber frame on four legs, straw mattress, grey blanket folded back,
  a flat pillow. 1 x 0.5 x 2.2, to sit over SliceKit's cot blocks.
* LU_barrel: a Ring storage barrel, staves and two iron hoops, lid. 0.9 high, 0.6 across.
* LU_speakers_crane: the Equinox speakers' brass crane on the Lumen Ring (the lift that lowers the speaker to the dais).
  A lattice brass mast, a truss jib, a cab at the top, a chain and hook. Pivot at the mast's foot; the jib runs +Z.
* LU_muster_post: the Muster Stair's guard post: a squat basalt tower with a parapet, a door to the stair and a
  brazier on the top. 3 x 4 x 3 (scaled to the block).
* DN_awaken_stone: the temple's waking stone (a1_awaken): pale temple stone, a sunburst in its top that glows.
* LU_aether_telescope, LU_orrery: the Aetherium Observatory's great telescope and an orrery (review pass).
Toon bands, no outlines; static."""
import math
from glb_kit import *
from level_models import M, bx, cyl, piece

wood, woodD, straw, wool, linen = M('#8a6440'), M('#5e4228'), M('#c8b07a'), M('#6e7078'), M('#d8d0bc')
iron, brass, brassD = M('#3a3a40'), M('#c8a050'), M('#8a6a30')
basalt, basaltD, ember = M('#4a4c52'), M('#34363c'), M('#ffb050', emit='#ff8a30')

@piece('LU_cot', 'lucendra_props', '1 x 0.5 x 2.2', ['static'], 'Shelter cot: timber frame, straw mattress, grey blanket folded back, pillow.')
def _():
    ps = [bx(.08, .38, .08, woodD, x, 0, z) for x in (-.44, .44) for z in (-1.04, 1.04)]
    ps += [bx(.08, .08, 2.2, wood, x, .3, 0) for x in (-.46, .46)] + [bx(1.0, .08, .08, wood, 0, .3, z) for z in (-1.06, 1.06)]
    ps += [bx(.9, .12, 2.06, straw, 0, .36, 0), bx(.92, .06, 1.3, wool, 0, .48, .32), bx(.92, .1, .3, wool, 0, .48, -.42), bx(.6, .1, .34, linen, 0, .48, -.86)]
    return ps, []

@piece('LU_barrel', 'lucendra_props', '0.6 x 0.9', ['static'], 'Storage barrel: staves, two iron hoops, a lid.')
def _():
    ps = [cyl(.3, .9, wood, n=12, r1=.3)]
    ps += [cyl(.315, .06, iron, 0, y, 0, n=12) for y in (.16, .7)] + [cyl(.27, .03, woodD, 0, .9, 0, n=12)]
    return ps, []

@piece('LU_speakers_crane', 'lucendra_props', '1.2 x 10.5 mast, 14 m jib', ['static'], 'The Equinox speakers\' brass crane: lattice mast, truss jib, cab, chain and hook.')
def _():
    ps = []
    for x in (-.5, .5):
        for z in (-.5, .5):
            ps.append(P(seg((x, 0, z), (x * .8, 10.0, z * .8), .07, .06, 6), brass))
    for y in range(1, 10):
        ps += [bx(1.0, .06, .06, brassD, 0, y, -.5), bx(1.0, .06, .06, brassD, 0, y, .5), bx(.06, .06, 1.0, brassD, -.5, y, 0), bx(.06, .06, 1.0, brassD, .5, y, 0)]
        ps.append(P(seg((-.5, y - 1, -.5), (.5, y, -.5), .03, .03, 4), brassD))
    ps += [bx(1.6, .5, 1.6, brass, 0, 10.0, 0), bx(1.2, 1.0, 1.0, M('#6e5a3a'), 0, 10.5, -.4), bx(.5, .4, .05, M('#ffd890', emit='#ffb050'), 0, 10.9, -.92)]
    # the jib: two chords and a zigzag, out to +Z 13.5 m, offset to the mast's side as the greybox arm is
    for y in (10.0, 10.5):
        ps.append(P(seg((-.2, y, 0), (-.2, y, 13.5), .06, .06, 6), brass))
    for i in range(13):
        ps.append(P(seg((-.2, 10.0, i), (-.2, 10.5, i + 1), .03, .03, 4), brassD))
    ps += [P(seg((-.2, 10.0, 12.8), (-.2, 8.6, 12.8), .02, .02, 4), iron), P(seg((-.2, 8.6, 12.8), (-.2, 8.25, 12.95), .05, .04, 6), iron)]
    ps += [bx(.5, .5, .5, iron, -.2, 10.4, -1.2)]   # counterweight
    return ps, []

@piece('LU_muster_post', 'lucendra_props', '3 x 4 x 3', ['lit'], 'The Muster Stair\'s guard post: squat basalt tower, parapet, a door to the stair, a brazier on top.')
def _():
    ps = [bx(3, 3.6, 3, basalt), bx(3.3, .25, 3.3, basaltD, 0, 3.6)]
    ps += [bx(.5, .5, .5, basaltD, x, 3.85, z) for x in (-1.4, 0, 1.4) for z in (-1.4, 1.4)] + [bx(.5, .5, .5, basaltD, x, 3.85, 0) for x in (-1.4, 1.4)]
    ps += [bx(1.0, 2.0, .1, M('#2a221a'), 0, 0, -1.52), bx(.5, .25, .4, M('#1a1820'), .8, 2.4, -1.52)]
    ps += [cyl(.3, .4, iron, 0, 3.85, 0, n=8, r1=.4), P(prism(6, .22, 0, .5), ember, (0, 4.25, 0))]
    return ps, []

pale, paleD, dawn = M('#e8e0c8'), M('#bdb49c'), M('#ffe2a0', emit='#ffc860')

@piece('DN_awaken_stone', 'dawn', '1.2 x 1.1 x 1.2', ['quiet', 'woken'], 'The temple\'s waking stone (Act 1): a waist-high block of pale temple stone on a worn plinth, a sunburst cut in its top that holds a faint dawn glow, a hand print worn smooth.')
def _():
    ps = [bx(1.3, .18, 1.3, paleD), bx(1.1, .86, 1.1, pale, 0, .18), bx(1.18, .08, 1.18, paleD, 0, 1.02)]
    ps += [P(prism(12, .3, .3, .02), dawn, (0, 1.1, 0))]
    ps += [bx(.06, .02, .42, dawn, math.sin(a) * .3, 1.1, math.cos(a) * .3, ry=math.degrees(a)) for a in [i * math.pi / 4 for i in range(8)]]
    ps += [bx(.16, .01, .22, M('#d4cab0'), .3, 1.11, -.3)]
    return ps, []

# ---- the Aetherium Observatory (review pass 12/04): the room behind the Pyre gate was bare
glass, crystal = M('#9ec8d8'), M('#a8e0ff', emit='#6ac8ff')

@piece('LU_aether_telescope', 'lucendra_props', '3 x 7 x 3 (tube 6 m, raised 40 deg)', ['static'], 'The Aetherium Observatory\'s great brass telescope: a stone drum, a brass fork mount, the long tube raised to the sky, an eyepiece chair and a crystal lens cell.')
def _():
    ps = [cyl(1.5, .8, basaltD, n=16, r1=1.5), cyl(1.3, .2, brassD, 0, .8, 0, n=16)]
    ps += [bx(.25, 2.4, .5, brass, x, 1.0, 0) for x in (-.9, .9)] + [cyl(.18, 1.9, brassD, 0, 3.2, 0, n=8)]   # fork arms and the axle (lying along X)
    a = math.radians(40); d = (0, math.sin(a), math.cos(a))
    c0 = (0, 3.2 - d[1] * 2.0, -d[2] * 2.0); c1 = (0, 3.2 + d[1] * 4.0, d[2] * 4.0)
    ps.append(P(seg(c0, c1, .45, .38, 12), brass))
    ps += [P(seg((0, c0[1] + d[1] * k, c0[2] + d[2] * k), (0, c0[1] + d[1] * (k + .15), c0[2] + d[2] * (k + .15)), .5, .5, 12), brassD) for k in (.4, 2.5, 4.6)]
    ps.append(P(seg(c1, (0, c1[1] + d[1] * .1, c1[2] + d[2] * .1), .36, .36, 12), crystal))   # the lens
    ps += [P(seg(c0, (0, c0[1] - .3, c0[2] - .1), .08, .06, 6), iron), bx(.7, .5, .7, wood, 0, 0, -2.6), bx(.7, .8, .1, wood, 0, .5, -2.95)]   # eyepiece and the chair
    return ps, []

@piece('LU_orrery', 'lucendra_props', '2 x 2.2 x 2', ['static'], 'A brass orrery on a pedestal: the sun as a crystal, rings for the worlds, the false moon on its own arm.')
def _():
    ps = [cyl(.4, .9, basaltD, n=10, r1=.3), cyl(.08, .6, brass, 0, .9, n=6), P(ellipsoid(.22, .22, .22, 6, 10), crystal, (0, 1.6, 0))]
    for k, r in enumerate((.5, .75, 1.0)):
        for i in range(16):
            t0, t1 = i * math.tau / 16, (i + 1) * math.tau / 16
            ps.append(P(seg((math.cos(t0) * r, 1.6, math.sin(t0) * r), (math.cos(t1) * r, 1.6, math.sin(t1) * r), .015, .015, 4), brassD))
        t = k * 2.1
        ps.append(P(ellipsoid(.07 + .02 * k, .07 + .02 * k, .07 + .02 * k, 4, 8), [M('#8a6a50'), M('#5a7a8a'), M('#d8c890')][k], (math.cos(t) * r, 1.6, math.sin(t) * r)))
    return ps, []

if __name__ == '__main__':
    import sys, os
    from level_models import PIECES
    from ramiris_models import MATS
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for p in PIECES:
        if p['id'] in ('LU_cot', 'LU_barrel', 'LU_speakers_crane', 'LU_muster_post', 'DN_awaken_stone', 'LU_aether_telescope', 'LU_orrery'):
            parts, kids = p['fn']()
            root = Node(p['id'], parts=parts, children=kids, extras={'kit': p['kit'], 'size_m': p['size'], 'states': p['states']})
            print(p['id'], write_glb(f"{out}/{p['id']}.glb", root, MATS))
