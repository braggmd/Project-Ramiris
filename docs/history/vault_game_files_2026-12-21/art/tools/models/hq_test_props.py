#!/usr/bin/env python3
"""Ramiris quality-bar test object (12/09, grounded look): the Lucendra crystal street lamp at hero detail.
Oriid 12/09: game objects at or just under the Oriid knight sheets; know a thing by its silhouette; no oil (crystal heat
and light). This is a TEST against the old LU_lamp_post (2 parts). Same footprint, same 'lamp' child node (the game shows
and hides it for lit / dark), smooth normals on round parts (glb_kit.SMOOTH_DEG), hard edges kept on the stone plinth.
Usage: python3 hq_test_props.py <out_dir>"""
import math, sys, os
import numpy as np
import glb_kit
from glb_kit import P, Node, Part, prism, ellipsoid, box, seg, write_glb, rotm
from level_models import M
from ramiris_models import MATS

def lathe(profile, n, rot=0.0):
    """Revolve [(r, y), ...] (bottom to top) round +Y. Faces carry an inner point on the axis so flat() orients them
    outward even on flared, non-convex profiles. Ends capped."""
    V = []
    for r, y in profile:
        for i in range(n):
            a = rot + 2 * math.pi * i / n; V.append([math.cos(a) * r, y, math.sin(a) * r])
    F, I = [], []
    for k in range(len(profile) - 1):
        ym = (profile[k][1] + profile[k + 1][1]) / 2
        for i in range(n):
            j = (i + 1) % n; a, b = k * n, (k + 1) * n
            F += [(a + i, a + j, b + j), (a + i, b + j, b + i)]; I += [[0, ym, 0]] * 2
    for k, up in ((0, -1), (len(profile) - 1, 1)):
        y = profile[k][1]
        for i in range(1, n - 1):
            F.append((k * n, k * n + i, k * n + i + 1)); I.append([0, y - up * 1.0, 0])
    return np.array(V, float), np.array(F), np.array(I, float)

# palette: iron soot-black with a warm cast, worn brass, pale Lumen-Ring sinter stone, the bible lamp glow (no power colour)
iron, ironL = M('#2b2826'), M('#46413c')
brass, brassD = M('#b08a48'), M('#7d6232')
stone, stoneD = M('#c9bfae'), M('#9b9280')
crystal = M('#f3d9a4', emit='#E8B060')

def lamp_post():
    ps = []
    # stone plinth: octagonal, stepped and chamfered (hard edges)
    ps.append(P(lathe([(.36, 0), (.36, .1), (.33, .13), (.29, .13), (.29, .24), (.25, .27), (.21, .27), (.19, .44), (.15, .47), (0, .47)], 8, math.pi / 8), stone))
    ps.append(P(lathe([(.37, -.02), (.37, .02)], 8, math.pi / 8), stoneD))
    # cast-iron post: bell foot, ring, tapering fluted shaft, collar, cup
    shaft = [(.13, .47), (.135, .52), (.115, .6), (.085, .72), (.07, .86), (.088, .9), (.09, .96), (.07, 1.0), (.058, 1.04),
             (.05, 2.4), (.064, 2.43), (.07, 2.5), (.058, 2.54), (.046, 2.58), (.046, 2.74), (.09, 2.8), (.15, 2.88), (.16, 2.92), (.14, 2.94), (0, 2.94)]
    ps.append(P(lathe(shaft, 24), iron))
    ps.append(P(lathe([(.095, .91), (.095, .95)], 24), brass))          # brass band at hand height, polished by hands
    for i in range(8):                                                   # flutes down the shaft
        a = 2 * math.pi * (i + .5) / 8; ca, sa = math.cos(a), math.sin(a)
        ps.append(P(seg((ca * .06, 1.06, sa * .06), (ca * .051, 2.38, sa * .051), .011, .009, 6), ironL))
    # ladder rest: the lamplighter's crossbar with ball ends (a Lucendra street signature)
    ps.append(P(seg((-.38, 2.66, 0), (.38, 2.66, 0), .018, .018, 10), iron))
    for x in (-.4, .4): ps.append(P(ellipsoid(.034, .034, .034, 6, 10), brass, (x, 2.66, 0)))
    # four scroll brackets from the collar up under the cup
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2; ca, sa = math.cos(a), math.sin(a)
        pts = [(.05, 2.5), (.1, 2.56), (.15, 2.66), (.16, 2.76), (.13, 2.84)]
        for (r0, y0), (r1, y1) in zip(pts, pts[1:]):
            ps.append(P(seg((ca * r0, y0, sa * r0), (ca * r1, y1, sa * r1), .014, .014, 6), iron))
        ps.append(P(ellipsoid(.022, .022, .022, 5, 8), iron, (ca * .1, 2.56, sa * .1)))
    # the lantern ('lamp' node, shown when lit): hex cage, glass, the crystal, a hex roof and a brass finial
    lp = []
    hexr0, hexr1, y0, y1 = .15, .19, 0.0, .46
    for i in range(6):
        a = 2 * math.pi * i / 6; b = 2 * math.pi * (i + 1) / 6
        lp.append(P(seg((math.cos(a) * hexr0, y0, math.sin(a) * hexr0), (math.cos(a) * hexr1, y1, math.sin(a) * hexr1), .012, .012, 6), iron))
        # open cage, no glass: the crystal is the lamp's face (and its silhouette); thin rails tie the posts
        for y, r in ((.02, hexr0 + .002), (.44, hexr1 - .003)):
            lp.append(P(seg((math.cos(a) * r, y, math.sin(a) * r), (math.cos(b) * r, y, math.sin(b) * r), .009, .009, 5), iron))
    lp.append(P(lathe([(.17, -.03), (.2, 0), (.2, .02), (.15, .03)], 6, 0), iron))       # cage foot
    lp.append(P(lathe([(.2, .46), (.25, .48), (.25, .5), (.2, .52), (.06, .68), (.03, .7), (0, .7)], 6, 0), iron))   # hex roof
    lp.append(P(lathe([(.03, .7), (.04, .72), (.04, .74), (.02, .76), (0, .76)], 12), brass))
    lp.append(P(ellipsoid(.035, .035, .035, 6, 12), brass, (0, .8, 0)))
    lp.append(P(prism(8, .012, 0, .12), brassD, (0, .83, 0)))
    cage = lp; lp = []   # 12/09 swap-in: the cage stays when the lamp goes dark; only the crystal ('lamp') hides
    # the crystal: a long hexagonal point, double ended, on an iron claw
    lp.append(P(prism(6, .06, .075, .2), crystal, (0, .12, 0)))
    lp.append(P(prism(6, .075, 0, .13), crystal, (0, .32, 0)))
    lp.append(P(prism(6, .06, 0, .09), crystal, (0, .12, 0), rx=180))
    for i in range(3):
        a = 2 * math.pi * i / 3
        lp.append(P(seg((0, .02, 0), (math.cos(a) * .05, .15, math.sin(a) * .05), .008, .006, 5), ironL))
    return ps, [Node('cage', (0, 2.94, 0), cage), Node('lamp', (0, 2.94, 0), lp)]


# ===================================================================== 12/09 round 2: the first two hours' most-seen props
# Oriid 12/09 16:40: the crystal lamp is the fidelity ceiling. Same ids, footprints and state nodes as the v10 pieces.
def rsq(half_x, half_z, rad, n=8):
    """Rounded-rectangle outline (x, z), n points per corner."""
    pts = []
    for cx, cz, a0 in ((half_x - rad, half_z - rad, 0), (-(half_x - rad), half_z - rad, 90), (-(half_x - rad), -(half_z - rad), 180), (half_x - rad, -(half_z - rad), 270)):
        for k in range(n):
            a = math.radians(a0 + 90 * k / (n - 1)); pts.append((cx + math.cos(a) * rad, cz + math.sin(a) * rad))
    return pts

def loft_outline(levels):
    """levels: [(outline [(x, z)...], y), ...] same point count; capped. Inner points on the axis at face height."""
    n = len(levels[0][0]); V = []
    for pts, y in levels: V += [[x, y, z] for x, z in pts]
    F, I = [], []
    for k in range(len(levels) - 1):
        ym = (levels[k][1] + levels[k + 1][1]) / 2
        for i in range(n):
            j = (i + 1) % n; a, b = k * n, (k + 1) * n
            F += [(a + i, a + j, b + j), (a + i, b + j, b + i)]; I += [[0, ym, 0]] * 2
    for k, up in ((0, -1), (len(levels) - 1, 1)):
        for i in range(1, n - 1): F.append((k * n, k * n + i, k * n + i + 1)); I.append([0, levels[k][1] - up, 0])
    return np.array(V, float), np.array(F), np.array(I, float)

def rblock(hx, hz, y0, y1, rad, bevel=.02, n=6):
    """A block with rounded vertical corners and a small bevel top and bottom (hand-worn stone, planed timber)."""
    b = min(bevel, (y1 - y0) / 3)
    L = lambda d: rsq(hx - d, hz - d, max(rad - d, .002), n)
    return loft_outline([(L(b), y0), (L(0), y0 + b), (L(0), y1 - b), (L(b), y1)])

def turned_post(h, r, mat, x=0, z=0, n=10):
    prof = [(r * 1.5, 0), (r * 1.5, .04), (r * 1.1, .07), (r, .12), (r * .9, h * .5), (r, h - .12), (r * 1.3, h - .08), (r * 1.3, h - .04), (r * .8, h - .02), (r * .6, h), (0, h)]
    V, F, I = lathe(prof, n); return Part((V, F, I), mat, at=(x, 0, z))

wd, wdL, wdD = M('#7a5a3c'), M('#9a7650'), M('#4e3a28')
cvR, cvC, cvG, cvB, cvY = M('#9a3a2e'), M('#e2d2b0'), M('#5a6e4a'), M('#4a5a7a'), M('#d8b040')
frR, frG, brd, wick = M('#c8502e'), M('#8aa040'), M('#c89a58'), M('#b89a68')
ash, char = M('#4a4440'), M('#241e1c')

def canvas_roof(w, d, y, stripes, cols, sag=.035, seg_z=6, t=.025):
    """A striped canvas roof that sags a little between its posts (each stripe in short tilted slats)."""
    ps = []
    sw = w / stripes
    for k in range(stripes):
        x = -w / 2 + (k + .5) * sw
        for j in range(seg_z):
            z0, z1 = -d / 2 + j * d / seg_z, -d / 2 + (j + 1) * d / seg_z
            f = lambda z: -sag * math.cos(math.pi * z / d) * (1 - abs(x) / (w / 2) * .4)
            y0, y1 = y + f(z0), y + f(z1); ang = math.degrees(math.atan2(y1 - y0, z1 - z0))
            ps.append(P(box(sw * 1.002, t, (z1 - z0) * 1.01), cols[k % len(cols)], (x, (y0 + y1) / 2, (z0 + z1) / 2), rx=-ang))
    return ps

def scallops(w, y, z, cols, n, r=.1):
    return [P(prism(10, r, r, .012), cols[k % len(cols)], (-w / 2 + (k + .5) * w / n, y, z), rx=90) for k in range(n)]

def fest_stall():
    frame = [turned_post(1.05, .035, wdD, x, z) for x in (-.93, .93) for z in (-.93, .93)]
    frame += [P(seg((x, 1.02, -.93), (x, 1.02, .93), .022, .022, 8), wdD) for x in (-.93, .93)]
    # counter on +Z: boarded front, rounded top rail, a shelf, crates and goods
    frame += [Part(rblock(.93, .12, 0, .68, .02, .008, 3), wd, at=(0, 0, .76))]
    frame += [Part(rblock(.035, .008, .04, .64, .004, .003, 2), wdL if k % 2 else wdD, at=(-.84 + k * .187, 0, .885)) for k in range(10)]
    frame += [Part(rblock(.95, .17, .68, .73, .03, .01), wdL, at=(0, 0, .76)), P(seg((-.95, .73, .93), (.95, .73, .93), .02, .02, 10), wd)]
    frame += [Part(rblock(.9, .14, .25, .28, .01, .005), wdD, at=(0, 0, .7))]
    frame += [Part(rblock(.22, .17, 0, .3, .02, .01, 3), wd, at=(-.55, 0, -.4)), Part(rblock(.2, .16, .3, .56, .02, .01, 3), wdL, at=(-.5, 0, -.38))]
    goods = [P(lathe([(.12, 0), (.16, .02), (.18, .1), (.17, .12), (0, .12)], 14), wick, (-.55, .73, .72))]
    rnd = np.random.default_rng(7)
    goods += [P(ellipsoid(.045, .045, .045, 4, 7), frR if k % 3 else frG, (-.55 + rnd.uniform(-.09, .09), .86 + rnd.uniform(0, .03), .72 + rnd.uniform(-.09, .09))) for k in range(9)]
    goods += [P(ellipsoid(.11, .055, .06, 6, 10), brd, (-.05 + k * .2, .78, .74), ry=k * 25) for k in range(2)]
    goods += [P(lathe([(.04, 0), (.04, .06), (0, .06)], 12), c, (.32 + k * .1, .73, .82)) for k, c in enumerate((cvB, cvY, cvG))]
    goods += [P(lathe([(.05, 0), (.055, .02), (.03, .04), (0, .04)], 12), M('#b08a48'), (.7, .73, .74)), P(prism(6, .03, .04, .09), M('#f3d9a4', emit='#E8B060'), (.7, .77, .74)), P(prism(6, .04, 0, .07), M('#f3d9a4', emit='#E8B060'), (.7, .86, .74))]
    roof = canvas_roof(2.06, 2.12, 1.075, 6, (cvR, cvC))
    roof += scallops(2.04, .99, 1.07, (cvR, cvC), 10, .1) + scallops(2.04, .99, -1.07, (cvR, cvC), 10, .1)
    roof += [P(box(.035, .34, .008), c, (-.6 + k * .4, .82, 1.07), rz=6 * (k - 1)) for k, c in enumerate((cvB, M('#8a4a3a'), cvG, cvY))]
    charred = [P(seg((x, 1.0, -.9), (x + .05, .98, .9), .03, .02, 6), char) for x in (-.9, .9)] + [P(box(.3, .02, .5), ash, (-.5 + k * .5, .02, -.3 + k * .2), ry=k * 20) for k in range(3)]
    return frame + goods, [Node('cloth', parts=roof), Node('charred', parts=charred)]

def bell_post():
    ps = [P(lathe([(.2, 0), (.2, .06), (.17, .09), (.14, .09), (.14, .2), (.11, .22), (0, .22)], 8, math.pi / 8), M('#9b9280'))]   # stone footing
    ps.append(P(lathe([(.095, .2), (.095, 2.55), (.07, 2.6), (0, 2.62)], 8, math.pi / 8), wdD))                                 # chamfered timber post
    ps += [P(lathe([(.102, y), (.102, y + .05)], 8, math.pi / 8), M('#2b2826')) for y in (.5, 2.2)]                              # iron straps
    ps += [P(seg((0, 2.45, .05), (0, 2.45, .5), .045, .04, 8), wd), P(seg((0, 2.0, .07), (0, 2.42, .38), .028, .028, 8), wdD)]   # arm and brace
    ps += [P(ellipsoid(.05, .05, .05, 6, 10), M('#b08a48'), (0, 2.45, .52))]
    ps += [P(seg((0, 2.43, .4), (0, 2.37, .4), .01, .01, 6), M('#2b2826')), P(lathe([(.025, 0), (.03, .01), (.025, .02)], 10), M('#2b2826'), (0, 2.35, .4))]
    # bunting tail on a cord
    ps.append(P(seg((0, 2.3, .1), (0, 1.62, .16), .006, .006, 5), wick))
    ps += [P(prism(3, .085, .085, .012, rot=math.pi / 6), c, (0, 2.24 - k * .2, .13 + k * .01), rx=90, rz=90) for k, c in enumerate((cvR, cvC, cvR, cvC))]
    return ps, []

def bell_small():
    brs, brsD, irn = M('#b08a48'), M('#7d6232'), M('#2b2826')
    prof = [(.0, -.2), (.25, -.2), (.27, -.18), (.26, -.15), (.2, -.08), (.16, .02), (.15, .1), (.13, .15), (.06, .17), (0, .17)]
    ps = [P(lathe(prof, 20), brs), P(lathe([(.255, -.165), (.262, -.155), (.255, -.145)], 20), brsD)]
    ps += [P(seg((math.cos(a) * .04, .17, math.sin(a) * .04), (math.cos(a) * .02, .25, math.sin(a) * .02), .012, .012, 6), brsD) for a in (0, math.pi)]
    ps += [P(seg((0, .1, 0), (0, -.2, 0), .015, .015, 6), irn), P(ellipsoid(.04, .045, .04, 6, 10), irn, (0, -.22, 0))]
    return ps, [Node('rings', parts=[P(prism(20, .4, .4, .01), M('#ffe0a0', emit='#ffd070'), (0, -.1, 0))])]

def awaken_stone():
    # Inheritance stone (Oriid/RAM-58): seamless, no joints, warm cream #E8E0C8, smooth; only the sunburst glows #FFE2A0
    pale, paleD, dawn = M('#e8e0c8'), M('#bdb49c'), M('#ffe2a0', emit='#ffc860')
    ps = [Part(rblock(.66, .66, 0, .2, .12, .05, 8), paleD)]
    lv = []
    for y, s in ((.17, .55), (.26, .53), (.6, .515), (.96, .53), (1.06, .56), (1.1, .52)):
        lv.append((rsq(s, s, .16 * s / .55, 8), y))
    ps.append(Part(loft_outline(lv), pale))
    # the sunburst: a shallow ring and eight rays let into the top, a calm centre
    ps.append(P(lathe([(.3, 1.1), (.3, 1.105), (.25, 1.105), (.25, 1.1)], 32), dawn))
    ps.append(P(lathe([(.09, 1.1), (.09, 1.106), (0, 1.106)], 24), dawn))
    for k in range(8):
        a = k * math.pi / 4
        ps.append(P(prism(4, .025, .005, .2, rot=math.pi / 4), dawn, (math.sin(a) * .1, 1.103, math.cos(a) * .1), rx=90, ry=math.degrees(a)))
    # the hand print, worn smooth (not lit): a slight hollow sheen, off centre
    ps.append(P(ellipsoid(.08, .004, .11, 6, 12), M('#d9d0b8'), (.3, 1.101, -.3)))
    return ps, []

def market_stall():
    aw = [M(x) for x in ('#b85c46', '#c49646', '#568078', '#964660', '#d2b46e')]
    ps = [turned_post(2.4, .04, wdD, x, z) for x in (-1.4, 1.4) for z in (-.8, .8)]
    ps += [Part(rblock(1.4, .55, 0, .86, .03, .01), M('#7a6448'), at=(0, 0, -.2)), Part(rblock(1.45, .6, .86, .92, .04, .012), wdL, at=(0, 0, -.2))]
    ps += [Part(rblock(.04, .01, .06, .82, .005, .004, 2), wdD, at=(-1.3 + k * .2, 0, .36)) for k in range(14)]
    ps += [Part(rblock(.25, .2, .92, 1.08, .02, .01, 3), wd, at=(-.8 + k * .55, 0, -.25)) for k in range(4)]
    rnd = np.random.default_rng(11)
    ps += [P(ellipsoid(.05, .05, .05, 4, 7), (frR, frG, brd)[k % 3], (-.8 + (k // 6) * .55 + rnd.uniform(-.15, .15), 1.12, -.25 + rnd.uniform(-.12, .12))) for k in range(18)]
    ps += [P(seg((x, 2.4, -.8), (x, 2.4, .8), .025, .025, 8), wdD) for x in (-1.4, 1.4)]
    awn = []
    for i in range(5):
        x = -1.2 + .6 * i
        for j in range(4):
            z0, z1 = -.9 + j * .5, -.9 + (j + 1) * .5
            y0, y1 = .3 - .12 * j - .02 * math.sin(math.pi * j / 3), .3 - .12 * (j + 1) - .02 * math.sin(math.pi * (j + 1) / 3)
            awn.append(P(box(.601, .025, .51), aw[i], (x, (y0 + y1) / 2 - .3, (z0 + z1) / 2 + .1), rx=-math.degrees(math.atan2(y1 - y0, z1 - z0))))
    awn += scallops(3.0, -.52, 1.13, aw, 15, .1)
    return ps, [Node('awning', (0, 2.4, 0), awn)]

ROUND2 = {'FE_fest_stall': fest_stall, 'FE_bell_post': bell_post, 'FE_bell_small': bell_small, 'DN_awaken_stone': awaken_stone, 'LU_market_stall': market_stall}

def main2(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for name, fn in ROUND2.items():
        parts, kids = fn()
        root = Node(name, (0, 0, 0), parts, kids, extras={'note': 'Hero detail (12/09), at the crystal lamp ceiling. Same footprint and state nodes as v10.'})
        print(name, write_glb(f'{out}/{name}.glb', root, MATS))

# ---------------------------------------------------------------- round 3 (12/09): the family flat and the temple pillar
quilt, linen, sack, tin = M('#8a4a3a'), M('#d8cdb4'), M('#8a7656'), M('#9a9ca4')
tallow, flame = M('#e8dcb8'), M('#ffb050', emit='#ff9030')

def bed():
    ps = [turned_post(.78, .04, wdD, -.97, z) for z in (-.44, .44)] + [turned_post(.5, .035, wdD, .97, z) for z in (-.44, .44)]
    ps += [Part(rblock(.94, .035, .18, .34, .01, .006, 3), wd, at=(0, 0, z)) for z in (-.44, .44)]          # side rails
    ps += [Part(rblock(.03, .42, .3, .7, .01, .006, 3), wd, at=(-.97, 0, 0))]                                  # headboard
    ps += [Part(rblock(.02, .03, .3, .66, .005, .004, 2), wdD, at=(-.95, 0, -.3 + k * .15)) for k in range(5)]
    ps += [Part(rblock(.03, .42, .3, .46, .01, .006, 3), wd, at=(.97, 0, 0))]                                  # footboard
    ps += [Part(rblock(.9, .41, .32, .48, .07, .04, 6), sack)]                                                # straw mattress
    ps += [Part(rblock(.58, .44, .46, .52, .03, .015, 4), quilt, at=(.32, 0, 0)), P(seg((-.27, .52, -.44), (-.27, .52, .44), .045, .045, 10), quilt)]   # quilt, fold rolled back
    ps += [P(ellipsoid(.16, .06, .3, 6, 12), linen, (-.72, .54, 0))]
    ps += [P(seg((x, .52, -.43), (x + .02, .3, -.47), .012, .004, 5), quilt) for x in (.0, .3, .6)]           # the quilt's hem hangs over the side
    return ps, []

def table_set():
    ps = [Part(rblock(.72, .42, .71, .77, .03, .01), wdL)] + [turned_post(.71, .03, wd, x, z) for x in (-.62, .62) for z in (-.33, .33)]
    ps += [Part(rblock(.6, .015, .6, .68, .004, .003, 2), wdD, at=(0, 0, z)) for z in (-.33, .33)]
    for x in (-.98, .98):
        ps += [P(lathe([(.18, .43), (.19, .45), (.19, .47), (.17, .48), (0, .48)], 16), wd, (x, 0, 0))]
        ps += [P(seg((x + math.cos(a) * .1, .44, math.sin(a) * .1), (x + math.cos(a) * .17, 0, math.sin(a) * .17), .02, .016, 6), wdD) for a in (0.4, 2.5, 4.6)]
    ps += [P(lathe([(.06, 0), (.1, .01), (.15, .06), (.16, .08), (.145, .08), (.09, .02), (0, .02)], 16), M('#a8784a'), (-.25, .77, .05))]
    ps += [P(ellipsoid(.13, .065, .08, 6, 12), brd, (.22, .8, -.05)), P(seg((.15, .855, -.06), (.29, .855, -.04), .006, .006, 4), M('#8a6030'))]
    ps += [P(lathe([(.035, 0), (.04, .09), (.037, .09), (.032, .005), (0, .005)], 12), tin, (x, .77, .25)) for x in (-.5, .45)]
    ps += [P(lathe([(.05, 0), (.06, .015), (.035, .035), (0, .035)], 12), brass, (.5, .77, -.22)), P(prism(6, .028, .036, .08), crystal, (.5, .8, -.22)), P(prism(6, .036, 0, .06), crystal, (.5, .88, -.22))]
    return ps, []

def shelf():
    ps = [Part(rblock(.03, .17, 0, 1.8, .01, .006, 3), wdD, at=(x, 0, 0)) for x in (-.6, .6)]
    ps += [Part(rblock(.6, .175, y, y + .035, .01, .006, 3), wd) for y in (.05, .62, 1.2, 1.76)]
    ps += [Part(rblock(.58, .01, .05, 1.8, .004, .003, 2), wdD, at=(0, 0, -.165))]
    pot = lambda r, h: lathe([(r * .7, 0), (r, h * .4), (r * .95, h * .75), (r * .6, h * .9), (r * .65, h), (0, h)], 14)
    ps += [P(pot(.09, .22), M('#a8684a'), (-.35, .655, 0)), P(pot(.07, .17), M('#6a7a8a'), (-.12, .655, .02)), P(pot(.1, .2), M('#c8b890'), (.3, .655, 0))]
    for i, c in enumerate((quilt, cvB, cvG, wdL, quilt, M('#5a4a3a'))):
        ps.append(Part(rblock(.03, .1, 0, .24 - (i % 3) * .02, .006, .004, 2), c, at=(-.45 + i * .065, 1.235, 0)))
    ps.append(Part(rblock(.03, .1, 0, .22, .006, .004, 2), cvY, at=(-.03, 1.235, 0)))
    ps[-1] = P(rblock(.03, .1, 0, .22, .006, .004, 2), cvY, (-.02, 1.24, 0), rz=-18)
    ps += [P(ellipsoid(.12, .06, .1, 6, 10), brd, (.3, 1.29, 0)), P(pot(.08, .18), M('#8a8070'), (0, 1.795, 0)), P(pot(.06, .12), M('#a8684a'), (.35, 1.795, 0))]
    return ps, []

def wall_lamp():
    ps = [P(lathe([(.075, 0), (.075, .012), (.06, .02), (0, .02)], 16), brass, (0, .06, 0), rx=90)]       # round backplate on the wall
    ps += [P(seg((0, .06, .02), (0, .05, .12), .012, .012, 8), iron), P(seg((0, .05, .12), (0, .1, .2), .012, .012, 8), iron)]
    ps += [P(seg((0, .01, .02), (0, .05, .1), .008, .008, 6), iron)]
    ps += [P(lathe([(.02, 0), (.05, .01), (.055, .03), (.045, .035), (0, .035)], 14), brass, (0, .095, .2))]
    ps += [P(seg((math.cos(a) * .045, .125, .2 + math.sin(a) * .045), (math.cos(a) * .03, .24, .2 + math.sin(a) * .03), .005, .004, 4), brassD) for a in (0, 2.1, 4.2)]
    xtal = lambda m: [P(prism(6, .03, .04, .08), m, (0, .13, .2)), P(prism(6, .04, 0, .07), m, (0, .21, .2))]
    return ps, [Node('lit', parts=xtal(crystal)), Node('dark', parts=xtal(M('#8a8678')))]

def door_open():
    ps = [Part(rblock(.06, .15, 0, 2.3, .01, .008, 3), wdD, at=(x, 0, 0)) for x in (-.62, .62)]
    ps += [Part(rblock(.7, .16, 2.2, 2.38, .015, .01, 3), wdD)]
    ps += [Part(rblock(.65, .2, 0, .12, .04, .02, 5), stoneD, at=(0, 0, .32))]
    leaf = [Part(rblock(.028, .075, 0, 2.1, .006, .004, 2), wd if k % 2 else wdL, at=(-.56, 0, -.08 - k * .155)) for k in range(6)]
    leaf += [Part(rblock(.04, .47, y, y + .1, .01, .006, 3), wdD, at=(-.56, 0, -.48)) for y in (.35, 1.6)]
    leaf += [Part(rblock(.045, .2, y, y + .04, .005, .003, 2), iron, at=(-.56, 0, -.2)) for y in (.38, 1.63)]
    leaf += [P(lathe([(.04, 0), (.045, .006), (.035, .01)], 12), iron, (-.51, 1.0, -.86), rz=90), P(prism(12, .04, .04, .008), iron, (-.5, .95, -.86), rz=90)]
    return ps + leaf, []

def hide_bedroll():
    ps = [Part(rblock(.5, 1.1, 0, .03, .04, .01, 4), sack)]
    ps += [Part(rblock(.4, .85, .02, .1, .08, .04, 6), linen, at=(0, 0, .15))]
    ps += [Part(rblock(.38, .25, .1, .17, .06, .03, 6), M('#6a6a70'), at=(0, 0, .55))]
    ps += [P(seg((-.38, .2, -.85), (.38, .2, -.85), .1, .1, 12), linen)]                                      # rolled blanket for a pillow
    ps += [P(ellipsoid(.18, .14, .14, 6, 10), M('#6a5a40'), (.62, .14, -.7)), P(seg((.62, .27, -.7), (.62, .3, -.68), .03, .01, 6), wick)]
    ps += [P(lathe([(.035, 0), (.04, .08), (.036, .08), (.03, .005), (0, .005)], 12), tin, (.62, 0, .2)), P(seg((.66, .065, .2), (.68, .02, .2), .006, .006, 4), tin)]
    ps += [P(lathe([(.04, 0), (.045, .01), (0, .01)], 12), tin, (.65, 0, -.1)), P(lathe([(.025, .01), (.027, .06), (.022, .07), (0, .07)], 12), tallow, (.65, 0, -.1))]
    return ps, [Node('flame', parts=[P(lathe([(0, .07), (.012, .085), (.01, .1), (0, .125)], 8), flame, (.65, 0, -.1))])]

def pillar():
    pale, paleD = M('#d8d2c2'), M('#b0a894')
    ps = [Part(rblock(.7, .7, 0, .18, .04, .02, 4), paleD), Part(rblock(.62, .62, .18, .3, .04, .02, 4), pale)]
    prof = [(.55, 0), (.55, .06), (.5, .12), (.46, .16), (.46, .22), (.44, .26)]
    prof += [(.44 - .04 * (y / 5.0), y) for y in (.6, 1.6, 2.6, 3.6, 4.6)]
    prof += [(.4, 4.9), (.43, 4.98), (.43, 5.04), (.5, 5.2), (.56, 5.32), (.56, 5.4), (0, 5.4)]
    shaft = [P(lathe(prof, 20), pale, (0, 0, -.5))]
    shaft += [P(seg((math.cos(a) * .435, .3, -.5 + math.sin(a) * .435), (math.cos(a) * .405, 4.85, -.5 + math.sin(a) * .405), .02, .02, 4), paleD) for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)]
    shaft += [Part(rblock(.6, .6, 5.4, 5.7, .03, .02, 4), pale, at=(0, 0, -.5))]
    shaft += [P(lathe([(.46, 5.1), (.47, 5.12), (.46, 5.14)], 20), M('#c8a050'), (0, 0, -.5))]                 # a thin gold band (metal: carries)
    return ps, [Node('shaft', (0, .3, .5), shaft)]

ROUND3 = {'FE_bed': bed, 'FE_table_set': table_set, 'FE_shelf': shelf, 'FE_wall_lamp': wall_lamp, 'FE_door_open': door_open, 'FE_hide_bedroll': hide_bedroll, 'DN_pillar': pillar}

def main3(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for name, fn in ROUND3.items():
        parts, kids = fn()
        root = Node(name, (0, 0, 0), parts, kids, extras={'note': 'Hero detail (12/09 round 3), at the crystal lamp ceiling. Same footprint and state nodes as v10.'})
        print(name, write_glb(f'{out}/{name}.glb', root, MATS))

# ---------------------------------------------------------------- round 4 (12/09): the Pyre labyrinth's walk, echo and keeper rooms
def _py():
    from level_models import PY
    from level_models3 import smoke
    return PY, smoke
def flame_node(x, y, z, s):
    PY, _ = _py()
    emb, embL = M(PY['ember'], emit=PY['ember']), M(PY['emberL'], emit=PY['ember'])
    outer = lathe([(0, 0), (.08 * s, .04 * s), (.09 * s, .1 * s), (.06 * s, .2 * s), (.025 * s, .28 * s), (0, .34 * s)], 12)
    inner = lathe([(0, 0), (.045 * s, .03 * s), (.05 * s, .08 * s), (.03 * s, .15 * s), (0, .22 * s)], 10)
    return Node('flame', (x, y, z), [P(outer, emb), P(inner, embL, (0, .01, 0))])

def lamp_plinth():
    PY, _ = _py(); bas, basD = M(PY['bas']), M(PY['basD'])
    ps = [Part(rblock(.5, .5, 0, .12, .05, .025, 5), basD), Part(rblock(.45, .45, .12, .9, .04, .02, 5), bas), Part(rblock(.55, .55, .9, 1.0, .05, .025, 5), basD)]
    ps += [Part(rblock(.47, .006, .3, .7, .004, .003, 2), basD, at=(0, 0, -.452))]   # a sunk panel on the face
    ps += [P(lathe([(.17, 1.0), (.18, 1.03), (.14, 1.08), (.1, 1.12), (.06, 1.14), (.05, 1.3), (.08, 1.34), (.16, 1.4), (.2, 1.46), (.19, 1.48), (0, 1.48)], 20), brass)]   # the King's lamp: footed brass cup
    ps += [P(lathe([(.2, 1.455), (.215, 1.465), (.2, 1.475)], 20), brassD)]
    ps += [P(seg((.19, 1.42, 0), (.3, 1.36, 0), .015, .015, 6), brassD), P(seg((.3, 1.36, 0), (.3, 1.24, 0), .015, .015, 6), brassD)]   # a ring handle
    return ps, [flame_node(0, 1.48, 0, 1.4)]

def sconce():
    PY, smoke = _py(); irn, irnL = M(PY['iron']), M(PY['ironL'])
    ps = [Part(rblock(.13, .03, 1.38, 1.82, .05, .01, 5), irn, at=(0, 0, .03))]
    ps += [P(lathe([(.03, 0), (.03, .01), (0, .01)], 10), irnL, (x, y, .065), rx=90) for x in (-.08, .08) for y in (1.44, 1.76)]   # rivets
    ps += [P(seg((0, 1.62, .05), (0, 1.66, .2), .02, .02, 8), irn), P(seg((0, 1.66, .2), (0, 1.76, .3), .02, .02, 8), irn), P(seg((0, 1.5, .05), (0, 1.7, .28), .012, .012, 6), irn)]
    ps += [P(lathe([(.03, 1.74), (.1, 1.78), (.12, 1.84), (.11, 1.86), (.08, 1.8), (0, 1.8)], 14), irnL, (0, 0, .32))]
    ps += [P(lathe([(.035, 1.8), (.035, 1.88), (0, 1.89)], 10), M('#e8dcb8'), (0, 0, .32))]   # a pitch-and-tallow candle
    return ps, [flame_node(0, 1.88, .32, .8), smoke(0, 1.9, .32)]

def brazier_room():
    PY, smoke = _py(); irn, irnL = M(PY['iron']), M(PY['ironL'])
    ps = []
    for a in (0, 2.094, 4.189):
        c, s_ = math.cos(a), math.sin(a)
        ps += [P(seg((c * .34, .02, s_ * .34), (c * .2, .4, s_ * .2), .03, .025, 8), irn), P(seg((c * .2, .4, s_ * .2), (c * .24, .6, s_ * .24), .025, .025, 8), irn)]
        ps += [P(ellipsoid(.05, .025, .05, 5, 8), irn, (c * .35, .015, s_ * .35))]
    ps += [P(lathe([(.12, .58), (.26, .62), (.38, .78), (.4, .86), (.37, .86), (.24, .66), (0, .64)], 18), irnL)]
    ps += [P(lathe([(.4, .82), (.42, .84), (.4, .86)], 18), irn)]
    ps += [P(ellipsoid(.3, .07, .3, 6, 12), M('#3a1e14'), (0, .8, 0))]   # coal bed
    return ps, [flame_node(0, .82, 0, 2.0), smoke(0, .9, 0, 2)]

def brazier_great():
    PY, smoke = _py(); irn, irnL = M(PY['iron']), M(PY['ironL'])
    ps = [P(lathe([(.4, 0), (.4, .08), (.3, .14), (.2, .2), (.17, .5), (.15, 1.1), (.2, 1.18), (.22, 1.26), (0, 1.26)], 16), irn)]
    ps += [P(lathe([(.18, y), (.2, y + .02), (.18, y + .04)], 16), irnL) for y in (.55, .85)]
    for a in (0, 2.094, 4.189):
        c, s_ = math.cos(a), math.sin(a)
        ps += [P(seg((c * .55, .0, s_ * .55), (c * .18, .7, s_ * .18), .05, .035, 8), irn), P(ellipsoid(.08, .04, .08, 5, 8), irn, (c * .56, .02, s_ * .56))]
    ps += [P(lathe([(.18, 1.24), (.4, 1.3), (.72, 1.55), (.8, 1.72), (.76, 1.74), (.66, 1.6), (.38, 1.38), (0, 1.36)], 24), irnL)]
    ps += [P(lathe([(.8, 1.68), (.83, 1.7), (.8, 1.74)], 24), irn)]
    ps += [P(prism(4, .04, 0, .18), irn, (math.cos(a) * .8, 1.72, math.sin(a) * .8)) for a in np.linspace(0, 2 * math.pi, 8, endpoint=False)]   # rim spikes
    flame = flame_node(0, 1.62, 0, 4.2); flame.name = 'flame'
    return ps, [flame, Node('coals', (0, 1.6, 0), [P(ellipsoid(.62, .09, .62, 6, 14), M('#5a2a1a'))]), smoke(0, 1.75, 0, 3)]

def lamp_source():
    PY, _ = _py(); basD = M(PY['basD'])
    ps = [Part(rblock(.7, .7, 0, .5, .06, .03, 5), basD), Part(rblock(.6, .6, .5, .6, .05, .02, 5), M(PY['bas']))]
    ps += [P(lathe([(.3, .6), (.32, .64), (.24, .7), (.2, 1.0), (.17, 1.5), (.2, 1.56), (.24, 1.62), (.2, 1.66), (.28, 1.72), (.5, 1.86), (.58, 2.0), (.56, 2.06), (.48, 1.96), (0, 1.94)], 24), brass)]
    ps += [P(lathe([(.2, y), (.215, y + .02), (.2, y + .04)], 20), brassD) for y in (.9, 1.25)]
    for a in (0, 1.571, 3.142, 4.712):
        c, s_ = math.cos(a), math.sin(a)
        ps += [P(seg((c * .55, 2.04, s_ * .55), (c * .3, 2.5, s_ * .3), .025, .02, 6), brassD), P(seg((c * .3, 2.5, s_ * .3), (0, 2.72, 0), .02, .015, 6), brassD)]
    ps += [P(ellipsoid(.06, .06, .06, 6, 10), brass, (0, 2.74, 0))]
    return ps, [flame_node(0, 1.98, 0, 2.8)]

def plaque_echo():
    PY, _ = _py(); irn = M(PY['iron'])
    ps = [P(lathe([(.08, 0), (.08, .04), (.04, .06), (.035, 1.05), (.05, 1.08), (0, 1.1)], 10), irn)]
    ps += [Part(rblock(.3, .025, .9, 1.3, .03, .008, 4), brass, at=(0, 0, .05)), Part(rblock(.26, .02, .94, 1.26, .02, .005, 3), brassD, at=(0, 0, .062))]
    ps += [Part(rblock(.15 + .06 * (k % 2), .004, 1.02 + .07 * k, 1.04 + .07 * k, .002, .001, 2), M('#4a3818'), at=(-.03 * (k % 2), 0, .083)) for k in range(3)]   # the engraved line
    return ps, []

def door_oven():
    PY, _ = _py(); basD, irn, irnL = M(PY['basD']), M(PY['iron']), M(PY['ironL'])
    from level_models import arch
    frame = arch(3.6, 3.6, .8, basD, 2.4, 3)
    frame += [Part(rblock(1.3, .44, 3.0, 3.15, .03, .02, 4), M(PY['bas']))]    # lintel stone
    leaf = [Part(rblock(1.2, .06, 0, 3.0, .03, .015, 4), irn, at=(1.2, 0, 0))]
    leaf += [Part(rblock(1.22, .085, y, y + .1, .02, .01, 3), irnL, at=(1.2, 0, 0)) for y in (.55, 1.45, 2.35)]
    leaf += [P(ellipsoid(.025, .025, .02, 4, 8), irnL, (.15 + .3 * i, y + .05, .09)) for i in range(7) for y in (.55, 1.45, 2.35)]   # rivets
    leaf += [P(lathe([(.06, 0), (.13, .03), (.12, .05), (0, .05)], 16), irnL, (2.05, 1.5, .06), rx=-90), P(prism(16, .1, .1, .02), irn, (2.05, 1.38, .13), rx=90)]   # the boss and ring
    leaf += [Part(rblock(.06, .2, 2.6, 2.8, .01, .005, 2), M('#1a1410'), at=(1.2, 0, .07))]   # a soot-black vent slot
    return frame, [Node('leaf', (-1.2, 0, 0), leaf)]

ROUND4 = {'PY_lamp_plinth': lamp_plinth, 'PY_sconce': sconce, 'PY_brazier_room': brazier_room, 'PY_brazier_great': brazier_great,
          'PY_lamp_source': lamp_source, 'PY_plaque_echo': plaque_echo, 'PY_door_oven': door_oven}

def main4(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for name, fn in ROUND4.items():
        parts, kids = fn()
        root = Node(name, (0, 0, 0), parts, kids, extras={'note': 'Hero detail (12/09 round 4, Pyre labyrinth), at the crystal lamp ceiling. Same footprint and state nodes as v10. No oil: tallow and pitch.'})
        print(name, write_glb(f'{out}/{name}.glb', root, MATS))

# ---------------------------------------------------------------- round 5 (12/09): the rest of the Pyre labyrinth's walk, echo and keeper rooms
brk, brkD, brkL, mort = M('#6a4a3e'), M('#4e362e'), M('#86604e'), M('#3a2e2a')
rtA, rtD, rtDry = M('#5a4430'), M('#3e2e20'), M('#8a7458')
def courses(w, h, d, x=0, z=0, y0=0, ch=.3, axis='x'):
    """a brick face: a mortar-dark core, then raised courses in three tones, every other course shifted (bond)"""
    ps = [Part(rblock(w / 2 - .01, d / 2 - .01, y0, y0 + h, .01, .005, 2), mort, at=(x, 0, z))]
    n = int(h / ch); rng = np.random.default_rng(int(w * 100 + h * 10))
    for i in range(n):
        col = (brk, brkD, brkL)[rng.integers(0, 3)]
        ps.append(Part(rblock(w / 2, d / 2, y0 + i * ch + .012, y0 + (i + 1) * ch - .012, .02, .008, 2), col, at=(x + (.04 if i % 2 else -.04) * (axis == 'x'), 0, z + (.04 if i % 2 else -.04) * (axis == 'z'))))
    return ps

def vault_brick():
    ps = courses(.6, 2.6, 4, -2.2, 0, axis='z') + courses(.6, 2.6, 4, 2.2, 0, axis='z')
    rng = np.random.default_rng(5)
    for i in range(14):
        a0, a1 = math.pi * i / 14, math.pi * (i + 1) / 14; am = (a0 + a1) / 2; r = 2.2
        ps.append(P(box(.5, 2 * r * math.sin((a1 - a0) / 2) + .015, 4), (brk, brkD, brkL)[rng.integers(0, 3)], (math.cos(am) * r, 2.6 + math.sin(am) * r * .75, 0), rz=math.degrees(am) - 90))
    for zr in (-1.95, 1.95):   # a rib arch at each end of the bay
        for i in range(14):
            a0, a1 = math.pi * i / 14, math.pi * (i + 1) / 14; am = (a0 + a1) / 2; r = 2.05
            ps.append(P(box(.22, 2 * r * math.sin((a1 - a0) / 2) + .02, .14), brkD, (math.cos(am) * r, 2.6 + math.sin(am) * r * .75, zr), rz=math.degrees(am) - 90))
    for sx in (-1, 1):
        ps += [Part(rblock(.25, 1.8, 1.56, 1.64, .02, .01, 3), wd, at=(sx * 1.75, 0, 0)), Part(rblock(.25, 1.8, 1.64, 1.68, .01, .005, 2), wdD, at=(sx * 1.75, 0, 0))]
        ps += [P(seg((sx * 1.92, 1.56, z), (sx * 1.6, 1.2, z), .025, .02, 6), pyIron()) for z in (-1.4, 0, 1.4)]   # iron brackets
        ps += [P(lathe([(.05, 0), (.07, .03), (.04, .06), (0, .06)], 10), M('#8a6a4e'), (sx * 1.7, 1.68, z)) for z in (-1.0, .6)]   # cold clay lamps
    for k, (x, z, L) in enumerate(((-.6, -1.2, 1.1), (.3, -.4, .7), (.8, .9, 1.3), (-.2, 1.5, .9), (0, -1.8, .6))):
        pts = [(x, 4.25, z), (x + .06, 4.25 - L * .4, z + .03), (x + .1 * (k % 2), 4.25 - L, z + .05)]
        ps += [P(seg(pts[0], pts[1], .045, .03, 6), rtDry), P(seg(pts[1], pts[2], .03, .004, 6), rtDry)]
    return ps, []
def pyIron():
    from level_models import PY
    return M(PY['iron'])

def wall_brick():
    ps = courses(4, 4.5, .6)
    ps += [Part(rblock(.7, .2, 1.56, 1.64, .02, .01, 3), wd, at=(-.8, 0, .4)), P(seg((-1.3, 1.56, .32), (-1.3, 1.3, .32), .02, .02, 6), pyIron()), P(seg((-.3, 1.56, .32), (-.3, 1.3, .32), .02, .02, 6), pyIron())]
    ps += [P(lathe([(.05, 0), (.07, .03), (.04, .06), (0, .06)], 10), M('#8a6a4e'), (x, 1.64, .4)) for x in (-1.2, -.5)]
    return ps, []

def root_strands(seed, n, box_, rr):
    rng = np.random.default_rng(seed); ps = []
    for i in range(n):
        p0 = np.array([rng.uniform(*box_[0]), rng.uniform(*box_[1]), rng.uniform(*box_[2])]); p1 = np.array([rng.uniform(*box_[0]), rng.uniform(*box_[1]), rng.uniform(*box_[2])])
        mid = (p0 + p1) / 2 + rng.uniform(-.25, .25, 3); r0 = rng.uniform(*rr)
        ps += [P(seg(tuple(p0), tuple(mid), r0, r0 * .75, 7), (rtA, rtD, rtDry)[i % 3]), P(seg(tuple(mid), tuple(p1), r0 * .75, r0 * .35, 7), (rtA, rtD, rtDry)[i % 3])]
        ps.append(P(ellipsoid(r0 * 1.1, r0 * 1.1, r0 * 1.1, 5, 8), (rtA, rtD)[i % 2], tuple(mid)))   # a knot
    return ps
def root_mass():
    return [], [Node('roots', parts=root_strands(21, 20, ((-1.7, 1.7), (0, 4), (-.2, .2)), (.05, .13))), Node('strand_anchor', (0, 3.8, 0))]
def root_column():
    ps = []
    for k in range(7):
        a = k * .9
        pts = [(math.sin(a + t * 1.4) * (.2 + .06 * math.sin(t * 5)), t * 4.5, math.cos(a + t * 1.4) * (.2 + .06 * math.sin(t * 5))) for t in np.linspace(0, 1, 6)]
        ps += [P(seg(pts[j], pts[j + 1], .11 - .01 * (k % 3), .1 - .01 * (k % 3), 7), (rtA, rtD)[k % 2]) for j in range(5)]
    ps += [P(seg((math.cos(a) * .25, .05, math.sin(a) * .25), (math.cos(a) * .7, 0, math.sin(a) * .7), .08, .02, 6), rtD) for a in (0.3, 2.2, 4.1)]   # foot roots
    ps += [P(seg((math.cos(a) * .25, 4.4, math.sin(a) * .25), (math.cos(a) * .8, 4.5, math.sin(a) * .8), .07, .02, 6), rtD) for a in (1.0, 3.0, 5.0)]   # spread into the vault
    return [], [Node('column', parts=ps), Node('strand_anchor', (0, 3.8, 0))]

def brk_cask():
    staves = lathe([(.34, 0), (.38, .1), (.41, .5), (.38, .9), (.34, 1.0), (0, 1.0)], 18)
    cask = [P(staves, wd)] + [P(lathe([(r + .012, y), (r + .015, y + .025), (r + .012, y + .05)], 18), pyIron()) for r, y in ((.36, .06), (.405, .4), (.405, .56), (.36, .9))]
    cask += [P(lathe([(.33, .995), (.33, 1.005), (0, 1.005)], 18), wdD), P(seg((.0, .5, -.41), (.0, .5, -.47), .03, .03, 8), wdD)]   # lid and bung
    spill = [P(lathe([(0, 0), (1.0, 0), (1.02, .008), (0, .01)], 20), M('#1c1814'))]   # spilled pitch, black and glossy
    return [], [Node('cask', parts=cask), Node('spill', parts=spill)]

def brk_lampshelf():
    sh = [Part(rblock(.03, .2, 0, 1.8, .01, .006, 3), wdD, at=(x, 0, 0)) for x in (-.77, .77)]
    sh += [Part(rblock(.8, .2, y, y + .04, .01, .006, 3), wd) for y in (.4, 1.0, 1.6)]
    sh += [Part(rblock(.78, .01, .05, 1.8, .004, .003, 2), wdD, at=(0, 0, -.19))]
    lamp = lambda: lathe([(.05, 0), (.08, .02), (.09, .04), (.05, .06), (.02, .06), (0, .05)], 12)
    sh += [P(lamp(), M('#8a6a4e'), (x, y + .04, 0)) for x in (-.5, 0, .5) for y in (.4, 1.0, 1.6)]
    sh += [P(seg((x + .08, y + .07, 0), (x + .13, y + .08, 0), .01, .008, 5), M('#8a6a4e')) for x in (-.5, 0, .5) for y in (.4, 1.0, 1.6)]   # spouts
    return [], [Node('shelf', parts=sh)]

def crate():
    c = [Part(rblock(.44, .44, .0, .9, .015, .008, 3), wd)]
    c += [Part(rblock(.46, .02, y, y + .1, .01, .006, 2), wdD, at=(0, 0, z)) for y in (.04, .76) for z in (-.44, .44)]
    c += [Part(rblock(.02, .46, y, y + .1, .01, .006, 2), wdD, at=(x, 0, 0)) for y in (.04, .76) for x in (-.44, .44)]
    c += [P(seg((-.4, .1, -.455), (.4, .8, -.455), .03, .03, 4), wdD), P(seg((-.4, .1, .455), (.4, .8, .455), .03, .03, 4), wdD)]   # cross braces
    c += [Part(rblock(.06, .06, 0, .9, .01, .005, 2), pyIron(), at=(x, 0, z)) for x in (-.42, .42) for z in (-.42, .42)]
    col = [Part(rblock(.45, .15, 0, .1, .01, .005, 2), wdD, at=(0, 0, z)) for z in (-.3, 0, .3)]
    return [], [Node('crate', parts=c), Node('collapsed', parts=col)]

def reset_stone():
    from level_models import PY
    bas, basD = M(PY['bas']), M(PY['basD']); emb = M(PY['ember'], emit=PY['ember'])
    lv = [(rsq(.6, .2, .06, 6), 0), (rsq(.6, .2, .06, 6), 1.3), (rsq(.45, .17, .05, 6), 1.65), (rsq(.12, .1, .04, 6), 1.85)]
    ps = [Part(rblock(.7, .3, 0, .12, .04, .02, 4), basD), P(loft_outline(lv), bas, (0, .12, 0))]
    ps += [P(lathe([(.22, 0), (.22, .012), (.18, .015), (0, .015)], 20), emb, (0, .82, .2), rx=90)]   # the glowing disc, on the face (+Z, as v10)
    ps += [P(prism(4, .02, .005, .12), emb, (math.sin(a) * .3, .82 + math.cos(a) * .3, .205), rx=90, ry=0) for a in np.linspace(0, 2 * math.pi, 8, endpoint=False)]
    return ps, []

def bridge_furnace():
    from level_models import PY
    irn, irnL = M(PY['iron']), M(PY['ironL'])
    ps = [Part(rblock(1.5, 4, -.2, 0, .02, .01, 3), irn, at=(0, 0, 4))]
    ps += [Part(rblock(1.5, .03, -.015, .005, .005, .003, 2), irnL, at=(0, 0, z)) for z in np.arange(.3, 8, .45)]   # deck plates
    for sx in (-1, 1):
        ps += [P(seg((sx * 1.45, 1.0, 0), (sx * 1.45, 1.0, 8), .035, .035, 8), irnL), P(seg((sx * 1.45, .5, 0), (sx * 1.45, .5, 8), .02, .02, 6), irn)]
        ps += [P(lathe([(.05, 0), (.04, .1), (.035, .9), (.05, .95), (.04, 1.03), (0, 1.03)], 8), irn, (sx * 1.45, 0, z)) for z in (0, 2, 4, 6, 8)]
        ps += [P(seg((sx * 1.45, -.2, z), (sx * 1.2, -.9, z + 1), .04, .04, 6), irn) for z in (0, 2, 4, 6)]   # under-braces
    ps += [Part(rblock(.3, .025, .9, 1.3, .03, .008, 4), brass, at=(-1.2, 0, .1))]
    return ps, []

def hanging_wall():
    rod = [P(seg((-.85, 2.5, 0), (.85, 2.5, 0), .02, .02, 8), pyIron())] + [P(ellipsoid(.035, .035, .035, 5, 8), pyIron(), (x, 2.5, 0)) for x in (-.88, .88)]
    cl = []
    for i in range(8):   # the cloth in soft vertical folds
        x = -.7 + i * .2
        cl.append(Part(rblock(.105, .015, .05, 2.45, .01, .005, 2), M('#5a2a24') if i % 2 else M('#4e2420'), at=(x, 0, .012 * math.sin(i * 1.7))))
    cl += [Part(rblock(.75, .02, 2.18, 2.26, .01, .005, 2), M('#8a6a3a'), at=(0, 0, .02)), P(lathe([(.25, 0), (.25, .015), (0, .015)], 20), M('#8a6a3a'), (0, 1.4, .03), rx=-90)]
    cl += [P(prism(3, .06, .06, .016), M('#8a6a3a'), (0, 1.4 + .32 * math.cos(a), .03 + 0), rx=90) for a in (0,)]
    ch = [Part(rblock(.6, .015, .9, 1.9, .02, .005, 2), M('#1e1614'), at=(0, 0, 0))]
    return rod, [Node('cloth', parts=cl), Node('charred', parts=ch)]

ROUND5 = {'PY_vault_brick': vault_brick, 'PY_wall_brick': wall_brick, 'PY_root_mass': root_mass, 'PY_root_column': root_column,
          'PY_brk_cask': brk_cask, 'PY_brk_lampshelf': brk_lampshelf, 'PY_crate': crate, 'PY_reset_stone': reset_stone,
          'PY_bridge_furnace': bridge_furnace, 'PY_hanging_wall': hanging_wall}

def main5(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for name, fn in ROUND5.items():
        parts, kids = fn()
        root = Node(name, (0, 0, 0), parts, kids, extras={'note': 'Hero detail (12/09 round 5, Pyre labyrinth), at the crystal lamp ceiling. Same footprint and state nodes as v10. No oil: pitch and tallow.'})
        print(name, write_glb(f'{out}/{name}.glb', root, MATS))

# ---------------------------------------------------------------- round 6 (12/09): the Citadel Spine stair (the Prologue's bite)
def spine_stair():
    """Six worn steps up the Spine to the Citadel: 8 m wide, 0.8 m treads, 0.35 m risers, top at 2.1 m. Climbs along +Z from the
    origin at the foot; the course's six boxes keep their collision. Sinter-pale stone, nosings rounded by feet, cheek walls with
    a coping, newel posts at the foot. The steps run down into the ground (no stair melting into the street)."""
    st, stD, stL = M('#c9bfae'), M('#9b9280'), M('#d8cfbe')
    ps = []
    rng = np.random.default_rng(13)
    for i in range(6):
        y1 = .35 * (i + 1); z0 = .8 * i
        ps.append(Part(rblock(3.7, (8 - z0) / 2, -.5, y1 - .06, .02, .01, 2), stD, at=(0, 0, z0 + (8 - z0) / 2)))
        x = -3.7
        while x < 3.7:   # the tread in slabs of uneven width, nosing rounded
            w = min(rng.uniform(.9, 1.6), 3.7 - x)
            ps.append(Part(rblock(w / 2 - .01, .41, y1 - .07, y1, .03, .03, 2), (st, stL)[rng.integers(0, 2)], at=(x + w / 2, 0, z0 + .41)))
            x += w
        ps.append(P(seg((-3.7, y1 - .035, z0 + .01), (3.7, y1 - .035, z0 + .01), .035, .035, 8), st))   # worn nosing
    for sx in (-1, 1):   # cheek walls with a coping, stepped
        for i in range(6):
            y1 = .35 * (i + 1) + .45; z0 = .8 * i
            ps.append(Part(rblock(.2, .41, -.5, y1, .02, .01, 2), stD, at=(sx * 3.9, 0, z0 + .4)))
            ps.append(Part(rblock(.26, .43, y1, y1 + .08, .03, .02, 2), stL, at=(sx * 3.9, 0, z0 + .4)))
        ps.append(P(lathe([(.3, -.1), (.3, .2), (.26, .26), (.24, 1.0), (.28, 1.06), (.3, 1.14), (.22, 1.2), (.12, 1.3), (0, 1.32)], 12, math.pi / 12), st, (sx * 3.9, 0, -.25)))   # newel post at the foot
    return ps, []

def main6(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    parts, kids = spine_stair()
    root = Node('FE_spine_stair', (0, 0, 0), parts, kids, extras={'kit': 'festival', 'size': '8.6 x 8 x 2.1', 'states': ['static'], 'note': 'The Citadel Spine stair (12/09), at the lamp ceiling. Climbs along +Z from the foot.'})
    print('FE_spine_stair', write_glb(f'{out}/FE_spine_stair.glb', root, MATS))

# ---------------------------------------------------------------- round 7 (12/09): the Spine street paving and the Cascade's burst grates
def spine_paving():
    """One 8 x 8 m length of the Citadel Spine street: worn granite setts in courses (each laid a little uneven), a shallow
    centre gutter, kerbs of long stones each side. Top at y 0; tiles along +Z (the course lays one every 8 m)."""
    g1, g2, g3, gut, kerb = M('#6a645c'), M('#5c5750'), M('#77706a'), M('#3e3a36'), M('#86806f')
    rng = np.random.default_rng(17); ps = []
    for j in range(16):   # courses across the street, 0.5 m each
        z = -4 + .25 + j * .5; x = -3.55 + (.22 if j % 2 else 0)
        while x < 3.5:
            w = min(rng.uniform(.38, .55), 3.55 - x)
            if w > .12 and abs(x + w / 2) > .2:
                ps.append(P(box(w - .03, .1, .46), (g1, g2, g3)[rng.integers(0, 3)], (x + w / 2, -.05 + rng.uniform(-.008, .008), z), rx=rng.uniform(-1.2, 1.2), rz=rng.uniform(-1.2, 1.2)))
            x += w
    ps.append(P(box(.4, .08, 8), gut, (0, -.075, 0)))   # the gutter, a step lower
    for sx in (-1, 1):
        for k in range(4):
            ps.append(Part(rblock(.15, .98, -.2, .06, .02, .01, 2), kerb, at=(sx * 3.85, 0, -3 + k * 2)))
    ps.append(P(box(7.9, .1, 8), M('#2e2a28'), (0, -.11, 0)))   # bedding under the setts (no gaps to the void)
    return ps, []

def burst_grate():
    """A Cascade grate (2 x 2 m) the Thralls burst up through: a cracked stone rim, the iron grate wrenched up on one side with
    its bars bent, the shaft black below. Cold grate light (#C8CCDC) is a light the course places, not part of the piece."""
    from level_models import PY
    irn, irnL = M(PY['iron']), M(PY['ironL']); rim, rimD = M('#86806f'), M('#5c5750')
    ps = [P(box(1.7, .4, 1.7), M('#0c0a0a'), (0, -.25, 0))]   # the shaft mouth
    for k in range(4):   # cracked rim stones
        a = k * math.pi / 2
        ps.append(P(box(2.1, .12, .22), (rim, rimD)[k % 2], (math.sin(a) * .95, -.04, math.cos(a) * .95), ry=math.degrees(a), rx=(3 if k == 1 else 0)))
    ps += [P(box(.3, .06, .2), rimD, (.9 + .2, .02, -.6), ry=25, rz=12), P(box(.22, .05, .16), rim, (1.15, .02, .5), ry=-40, rz=-8)]   # broken pieces thrown out
    # the grate leaf (child node 'leaf'), hinged on -X, wrenched up 55 degrees
    hinge = [P(seg((-.82, .02, z), (-.78, .02, z), .05, .05, 8), irnL) for z in (-.6, .6)]
    return ps + hinge, [Node('leaf', (-.8, .02, 0), [P(seg(a, b, r0, r1, n), m) for (a, b, r0, r1, n, m) in _grate_bars()])]   # flat (shut); the course swings it up when the Cascade starts
def _grate_bars():
    from level_models import PY
    irn, irnL = M(PY['iron']), M(PY['ironL']); bars = []
    for i in range(7):
        bend = 0
        bars.append(((0, 0, -.75 + i * .25), (1.6, bend, -.75 + i * .25 + bend * .5), .025, .025, 6, irn))
    bars += [((x, 0, -.8), (x, 0, .8), .03, .03, 6, irnL) for x in (.05, .8, 1.55)]
    return bars

def main7(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for name, fn, size in (('FE_spine_paving', spine_paving, '8 x 8 tile'), ('FE_burst_grate', burst_grate, '2.2 x 2.2')):
        parts, kids = fn()
        root = Node(name, (0, 0, 0), parts, kids, extras={'kit': 'festival', 'size': size, 'states': ['static'], 'note': 'Lamp ceiling (12/09 round 7).'})
        print(name, write_glb(f'{out}/{name}.glb', root, MATS))

def main(out, name='LU_lamp_post_hq'):
    os.makedirs(out, exist_ok=True)
    glb_kit.SMOOTH_DEG = 40.0
    parts, kids = lamp_post()
    root = Node(name, (0, 0, 0), parts, kids, extras={'kit': 'lucendra_trim', 'size': '0.74 x 3.8', 'states': ['dark', 'lit'],
                'note': 'Crystal street lamp at hero detail (12/09). Oriid: the fidelity ceiling for props until the style locks further.'})
    info = write_glb(f'{out}/{name}.glb', root, MATS)
    print(info)

if __name__ == '__main__':
    if sys.argv[2:3] == ['round2']: main2(sys.argv[1])
    elif sys.argv[2:3] == ['round3']: main3(sys.argv[1])
    elif sys.argv[2:3] == ['round4']: main4(sys.argv[1])
    elif sys.argv[2:3] == ['round5']: main5(sys.argv[1])
    elif sys.argv[2:3] == ['round6']: main6(sys.argv[1])
    elif sys.argv[2:3] == ['round7']: main7(sys.argv[1])
    else: main(sys.argv[1], *sys.argv[2:3])   # pass LU_lamp_post to write the game's file (Oriid OK 12/09)
