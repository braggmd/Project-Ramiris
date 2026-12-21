#!/usr/bin/env python3
"""Labyrinth interiors at the street-lamp fidelity ceiling (12/10, art thread, grounded look).
Hoarfrost first: blue glacier halls, a sky of slow snow, warm light only from Edda's lantern and the player's Pyre
(hoarfrost_blockout.json art note). Same ids, frames and state nodes as level_models.py v1, so the game code is unchanged;
these files replace the v1 boxes. New ids: HF_ice_cluster, HF_icicles_hang, HF_lantern_edda.
Usage: python3 labyrinth_hq.py <out_dir>   (writes <out_dir>/<id>.glb)"""
import math, os, sys
import numpy as np
import glb_kit
from glb_kit import P, Part, Node, box, prism, ellipsoid, seg, extrude, write_glb
from level_models import M
from ramiris_models import MATS
from hq_test_props import lathe, rblock

# glacier palette (muted: grounded, not toy blue)
rockL, rock, rockD = M('#8b96a0'), M('#6c7884'), M('#48525e')
iceL, ice, iceD = M('#cfe3f2'), M('#9cc0dc'), M('#5f86aa')
iceC, iceCD = M('#7fa8cc'), M('#4f78a2')   # wall-foot clusters: deeper, they sit in the cold fill and read white otherwise
rime, snow, snowS = M('#eef5fb'), M('#e4ebf2'), M('#bfcddc')
crack = M('#3e5a78')
iron, brass = M('#33363c'), M('#a88446')
runeGlow = M('#96C4FF', emit='#5a8ad0')
lampGlow = M('#ffd08a', emit='#e8a050')
cloth = M('#4a3a40')

def rng(seed): return np.random.default_rng(seed)

def node(name, ps, kids=None, size='', states=None, note=''):
    return Node(name, (0, 0, 0), ps, kids or [], extras={'kit': 'hoarfrost', 'size': size, 'states': states or ['static'], 'note': note})

def icicle(x, y, z, h, r, m=ice):
    return P(prism(5, r, 0, h), m, (x, y, z), rx=180)

# ---------------------------------------------------------------- shell
def wall_stone():
    """4 w x 6 h x 0.8 d, both faces dressed: rough glacier rock in uneven courses, ice sheets running down from the top,
    a rime crust at the foot and frost on the ledges. Tiles side by side and stacked."""
    ps = [P(box(4, 6, .62), rockD, (0, 3, 0))]
    R = rng(11)
    for face in (1, -1):
        y = 0.0
        while y < 5.9:
            h = R.uniform(.7, 1.3); h = min(h, 6 - y)
            x = -2.0
            while x < 1.95:
                w = min(R.uniform(.9, 1.7), 2.0 - x)
                if w < .3: break
                d = R.uniform(.08, .16)
                ps.append(P(box(w - .06, h - .06, d), rock if R.random() < .6 else rockL, (x + w / 2, y + h / 2, face * (.31 + d / 2)), rz=R.uniform(-1.5, 1.5)))
                x += w
            y += h
        # ice sheets flowing down from the crown
        for k in range(1):   # one sheet a face: stacked and tiled walls repeat it, so keep it to one
            x = (.9 if face > 0 else -1.1) + R.uniform(-.2, .2); L = R.uniform(1.4, 2.4); w = R.uniform(.5, .8)
            ps.append(P(box(w, L, .06), ice, (x, 6 - L / 2, face * .49)))
            for j in range(3):
                ps.append(icicle(x - w / 2 + (j + .5) * w / 3, 6 - L, face * .5, R.uniform(.25, .6), .06, iceL))
        # rime crust at the foot
        for k in range(5):
            ps.append(P(ellipsoid(R.uniform(.35, .6), R.uniform(.12, .22), .18, 3, 7), snow, (-1.6 + k * .8 + R.uniform(-.1, .1), .05, face * .44)))
    return node('HF_wall_stone', ps, size='4 x 6', states=['none (stone)'], note='Glacier rock wall, ice sheets, rime foot (HQ 12/10).')

def floor_snow():
    """2 x 2 x 0.2, top at y 0: packed snow, soft wind ridges and a few blue-shadowed hollows. Edges stay flat to tile."""
    ps = [P(box(2, .2, 2), snow, (0, -.1, 0))]
    R = rng(3)
    for k in range(3):
        ps.append(P(ellipsoid(R.uniform(.4, .6), .02, R.uniform(.15, .25), 3, 7), M('#dfe6ee'), (R.uniform(-.55, .55), 0, R.uniform(-.55, .55)), ry=R.uniform(0, 180)))
    for k in range(2):
        ps.append(P(ellipsoid(R.uniform(.25, .35), .006, R.uniform(.2, .3), 3, 7), M('#d6dfe8'), (R.uniform(-.5, .5), .002, R.uniform(-.5, .5))))
    return node('HF_floor_snow', ps, size='2 x 2', states=['packed', 'footprints'], note='Packed snow tile (HQ 12/10).')

def floor_ice():
    """2 x 2 x 0.2: old blue ice with white frost patches and dark cracks."""
    ps = [P(box(2, .2, 2), ice, (0, -.1, 0))]
    R = rng(5)
    for k in range(4):
        a = R.uniform(0, 180); L = R.uniform(.5, 1.2)
        ps.append(P(box(L, .012, .025), crack, (R.uniform(-.5, .5), .002, R.uniform(-.5, .5)), ry=a))
    for k in range(2):
        ps.append(P(ellipsoid(R.uniform(.2, .4), .008, R.uniform(.15, .3), 3, 7), iceL, (R.uniform(-.5, .5), .003, R.uniform(-.5, .5))))
    return node('HF_floor_ice', ps, size='2 x 2', states=['dry', 'dripping (thawing)'], note='Blue ice tile with cracks (HQ 12/10).')

def icicles_hang():
    """A ceiling fringe of icicles, 4 m long; origin at the top centre, hanging down (-y). Static dressing for the caps."""
    ps = [P(box(4, .25, .5), iceD, (0, -.12, 0))]
    R = rng(7)
    for k in range(22):
        x = -1.9 + k * 3.8 / 21 + R.uniform(-.05, .05)
        h = R.uniform(.25, 1.4) * (1.4 if k % 5 == 2 else 1.0)
        ps.append(icicle(x, -.2, R.uniform(-.18, .18), h, R.uniform(.04, .09), ice if k % 3 else iceL))
    return node('HF_icicles_hang', ps, size='4 x 1.9', note='Ceiling icicle fringe, origin at the top (HQ 12/10).')

def ice_cluster():
    """A cluster of hexagonal ice crystals breaking out of a rock and snow base, about 1.6 m tall. Front +Z."""
    ps = [P(ellipsoid(.9, .3, .7, 3, 8), rockD, (0, .05, 0)), P(ellipsoid(.95, .16, .75, 3, 8), snow, (0, .12, .05))]
    R = rng(9)
    for k in range(8):
        a = k / 8 * 2 * math.pi + R.uniform(-.2, .2); r0 = .15 + .35 * (k % 3) / 2
        h = R.uniform(.6, 1.5) * (1.3 if k == 0 else 1)
        rad = R.uniform(.09, .18)
        tilt = 12 + 20 * (k % 3) / 2
        ps.append(P(prism(6, rad, rad, h * .8), iceC if k % 2 else iceCD, (math.cos(a) * r0, .1, math.sin(a) * r0), rx=math.sin(a) * tilt, rz=-math.cos(a) * tilt))
        tx, tz = math.cos(a) * r0 + math.sin(math.radians(tilt)) * math.cos(a) * h * .8, math.sin(a) * r0 + math.sin(math.radians(tilt)) * math.sin(a) * h * .8
        ps.append(P(prism(6, rad, 0, h * .3), iceC, (tx, .1 + math.cos(math.radians(tilt)) * h * .8, tz), rx=math.sin(a) * tilt, rz=-math.cos(a) * tilt))
    return node('HF_ice_cluster', ps, size='1.8 x 1.6', note='Wall-foot ice crystals (HQ 12/10).')

# ---------------------------------------------------------------- props
def statue():
    """The Hall of Statues: a frozen knight, head bowed so no face shows, both hands on a sword point-down, a torn tabard
    and cloak stiff with rime, icicles hanging from the arms. 1 x 2.4 on its own plinth. They move only while unseen."""
    ps = [P(rblock(.5, .45, 0, .35, .04, .02, 2), rockD)]
    ps.append(P(box(1.0, .05, .9), rime, (0, .37, 0)))
    st, stL = M('#7d8792'), M('#97a2ac')
    y0 = .35
    for sx in (-1, 1):   # legs: greaves and sabatons
        ps.append(P(seg((sx * .13, y0, .02), (sx * .14, y0 + .5, 0), .085, .075, 7), st))
        ps.append(P(seg((sx * .14, y0 + .5, 0), (sx * .13, y0 + .9, -.01), .09, .085, 7), stL))
        ps.append(P(ellipsoid(.08, .06, .14, 3, 6), st, (sx * .13, y0 + .04, .06)))
    ps.append(P(lathe([(.26, y0 + .85), (.3, y0 + 1.0), (.28, y0 + 1.25), (.32, y0 + 1.45), (.24, y0 + 1.58), (0, y0 + 1.6)], 10), stL))   # cuirass
    ps.append(P(extrude([(-.2, 0), (.2, 0), (.24, -.55), (.05, -.6), (0, -.48), (-.08, -.62), (-.25, -.55)], .04), cloth, (0, y0 + 1.0, .2)))  # tabard front
    ps.append(P(extrude([(-.36, 0), (.36, 0), (.42, -1.25), (.2, -1.15), (.05, -1.3), (-.15, -1.18), (-.4, -1.28)], .05), M('#565f6a'), (0, y0 + 1.55, -.26), rx=6))  # cloak
    for sx in (-1, 1):   # pauldrons, arms down to the sword hilt
        ps.append(P(ellipsoid(.15, .1, .15, 3, 7), st, (sx * .32, y0 + 1.5, 0)))
        ps.append(P(seg((sx * .33, y0 + 1.45, 0), (sx * .2, y0 + 1.15, .16), .07, .06, 6), stL))
        ps.append(P(seg((sx * .2, y0 + 1.15, .16), (sx * .05, y0 + 1.0, .22), .06, .055, 6), stL))
        for j in range(2): ps.append(icicle(sx * (.27 - j * .08), y0 + 1.25 - j * .12, .1, .18 + .1 * j, .03, iceL))
    ps.append(P(box(.07, .07, .1), st, (0, y0 + .99, .23)))   # gauntlets on the hilt
    ps.append(P(box(.26, .04, .04), iron, (0, y0 + .93, .24)))   # crossguard
    ps.append(P(box(.06, .95, .015), M('#a6b0ba'), (0, y0 + .45, .24)))   # blade point-down
    # bowed helm: a great helm tipped forward, rime on the crown
    ps.append(P(lathe([(.13, 0), (.15, .12), (.15, .24), (.1, .3), (0, .32)], 10), st, (0, y0 + 1.56, .08), rx=28))
    ps.append(P(box(.2, .02, .03), M('#20262c'), (0, y0 + 1.7, .2), rx=28))
    ps.append(P(ellipsoid(.12, .04, .12, 3, 6), rime, (0, y0 + 1.86, .02)))
    return node('HF_statue', ps, size='1 x 2.4', states=['idle', 'moving unseen', 'held 8 s'], note='Frozen knight, head bowed (HQ 12/10).')

def pillar_rest():
    """A rock pillar sheathed in ice, 7.6 m with a snow cap and an icicle lip; rest stop over the Melt's gap."""
    ps = [P(lathe([(1.0, 0), (.95, 1.5), (.85, 3.5), (.82, 5.5), (.9, 7.2), (1.05, 7.6), (0, 7.6)], 9), rock)]
    R = rng(13)
    for k in range(9):
        a = k / 9 * 2 * math.pi + R.uniform(-.15, .15); y = R.uniform(.3, 6.5); h = R.uniform(.6, 1.4)
        ps.append(P(box(.5, h, .1), rockL if k % 2 else rockD, (math.cos(a) * .9, y + h / 2, math.sin(a) * .9), ry=90 - math.degrees(a)))
    for k in range(4):
        a = k / 4 * 2 * math.pi + .4; L = R.uniform(2, 4.5)
        ps.append(P(box(.45, L, .08), ice, (math.cos(a) * .96, 7.6 - L / 2, math.sin(a) * .96), ry=90 - math.degrees(a)))
    ps.append(P(lathe([(1.1, 7.55), (1.0, 7.8), (.6, 7.92), (0, 7.95)], 12), snow))
    for k in range(12):
        a = k / 12 * 2 * math.pi
        ps.append(icicle(math.cos(a) * 1.0, 7.55, math.sin(a) * 1.0, R.uniform(.2, .7), .05, iceL))
    return node('HF_pillar_rest', ps, size='1.5 top x 8', states=['rest stop'], note='Ice-sheathed rock pillar (HQ 12/10).')

def door_frozen():
    """A carved stone arch (voussoirs, keystone with a frost rune) blocked by a faceted ice plug ('leaf' melts open: ProxyProps hides it on open)."""
    W, H, T, ow, oh = 4.2, 4.4, .8, 3.0, 3.6
    pw = (W - ow) / 2
    ps = [P(rblock(pw / 2, T / 2, 0, H, .03, .02, 2), rock, (-W / 2 + pw / 2, 0, 0)), P(rblock(pw / 2, T / 2, 0, H, .03, .02, 2), rock, (W / 2 - pw / 2, 0, 0))]
    ps.append(P(box(ow, H - oh + .2, T), rock, (0, oh + (H - oh) / 2 + .1, 0)))
    r = ow / 2; cy = oh - r
    for i in range(11):   # voussoir ring: wedges whose long side runs out from the centre of the round
        a = math.pi * (i + .5) / 11
        ps.append(P(box(.4, .55, T + .06), rockL if i != 5 else rockD, (-math.cos(a) * (r + .27), cy + math.sin(a) * (r + .27), 0), rz=math.degrees(a) - 90))
    for xx in range(6):   # fill the corners above the round
        x = (xx + .5) / 6 * r; ya = cy + math.sqrt(max(0, r * r - x * x)); hh = oh - ya
        for s in (1, -1):
            if hh > .02: ps.append(P(box(r / 6 + .01, hh, T), rock, (s * x, ya + hh / 2, 0)))
    ps.append(P(box(.22, .22, .02), runeGlow, (0, cy + r + .2, T / 2 + .04), rz=45))
    for s in (1, -1): ps.append(P(box(.6, .3, T + .15), rockD, (s * (ow / 2 + pw / 2), .15, 0)))
    plug = []
    R = rng(17)
    plug.append(P(box(ow - .05, oh - .1, .5), iceD, (0, (oh - .1) / 2, 0)))
    for k in range(9):   # long crystals frozen into the plug's face, mostly upright
        x = -1.15 + k * 2.3 / 8 + R.uniform(-.08, .08); h = R.uniform(1.2, 2.8)
        plug.append(P(prism(6, R.uniform(.1, .17), R.uniform(.1, .17), h), ice if k % 2 else iceL, (x, .2, .2)))
        plug.append(P(prism(6, .14, 0, .35), iceL, (x, .2 + h, .2)))
    plug.append(P(box(ow - .2, .25, .55), rime, (0, .12, 0)))
    return node('HF_door_frozen', ps, [Node('leaf', parts=plug)], size='3 x 3.6', states=['frozen', 'melting (Pyre 4 s)', 'open'], note='Stone arch with a faceted ice plug (HQ 12/10).')

def retry_stone():
    """A leaning standing stone with a frost rune that glows when it holds the player's return (dark / glowing)."""
    ps = [P(rblock(.55, .3, 0, 1.7, .08, .03, 2), rock, (0, 0, 0), rz=4)]
    ps.append(P(ellipsoid(.55, .22, .3, 3, 8), rock, (.03, 1.66, 0), rz=4))
    ps.append(P(box(.28, .5, .02), runeGlow, (.05, .95, .31), rz=4))
    ps.append(P(box(.5, .05, .02), runeGlow, (.05, .95, .31), rz=4))
    ps.append(P(ellipsoid(.8, .18, .55, 3, 8), snow, (0, .04, .05)))
    return node('HF_retry_stone', ps, size='1.2 x 1.8', states=['dark', 'glowing'], note='Rune standing stone (HQ 12/10).')

def lantern_edda():
    """Edda's lantern: a brass cage round a warm crystal, ring handle; the only warm light in the labyrinth. 0.5 tall."""
    ps = [P(lathe([(.14, 0), (.14, .04), (.1, .06), (0, .06)], 8), brass)]
    for k in range(4):
        a = k / 4 * 2 * math.pi + math.pi / 4
        ps.append(P(box(.02, .3, .02), brass, (math.cos(a) * .1, .2, math.sin(a) * .1)))
    ps.append(P(prism(6, .06, .06, .2), lampGlow, (0, .08, 0)))
    ps.append(P(prism(6, .06, 0, .08), lampGlow, (0, .28, 0)))
    ps.append(P(lathe([(.13, .34), (.06, .42), (0, .43)], 8), brass))
    ps.append(P(prism(10, .07, .07, .01), brass, (0, .5, 0), rx=90))
    return node('HF_lantern_edda', ps, size='0.3 x 0.5', note='Edda\'s brass crystal lantern (HQ 12/10).')

PIECES = [wall_stone, floor_snow, floor_ice, icicles_hang, ice_cluster, statue, pillar_rest, door_frozen, retry_stone, lantern_edda]

# ================================================================ Volt (the Stormheart highland)
# open highland under a thunderhead that never moves: heath and bare rock, copper roots in the ground, dead pylons to the
# horizon; the Linesman's old works (riveted iron, verdigris copper, glass insulators, cut-stone switch posts)
vRock, vRockD, vRockL = M('#6a6862'), M('#4a4844'), M('#86837b')
heath, heathD = M('#55583e'), M('#3e4130')
vIron, vIronL = M('#3a3c42'), M('#565a62')
vCu, vCuD, verd = M('#a8683a'), M('#6e4426'), M('#5a8a7a')
vGlass = M('#b8ccc8')
vArc = M('#C77DFF', emit='#C77DFF')

def vnode(name, ps, kids=None, size='', states=None, note=''):
    return Node(name, (0, 0, 0), ps, kids or [], extras={'kit': 'volt', 'size': size, 'states': states or ['static'], 'note': note})

def insulator(x, y, z, n=4):
    return [P(prism(8, .13 - .015 * (i % 2), .1, .07), vGlass, (x, y - i * .09, z)) for i in range(n)]

def pylon_dead():
    """A dead lattice pylon, 20 m: four riveted iron legs tapering to the crown, X-bracing in every panel, two crossarms
    with glass insulator strings and snapped lines hanging, the copper crown ('crown') that wakes. 7 m base."""
    ps = []
    def leg(t): return [(1 - t) * 3.3 + t * .6, t * 19]
    for sx, sz in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        ps.append(P(seg((sx * 3.3, 0, sz * 3.3), (sx * .6, 19, sz * .6), .16, .1, 4), vIron))
        ps.append(P(box(.9, .5, .9), vRockD, (sx * 3.3, .25, sz * 3.3)))
    levels = [0, 2.6, 5.2, 7.6, 9.8, 11.8, 13.6, 15.3, 16.9, 19]
    for i in range(len(levels) - 1):
        y0, y1 = levels[i], levels[i + 1]
        r0, r1 = 3.3 - (3.3 - .6) * y0 / 19, 3.3 - (3.3 - .6) * y1 / 19
        for (ax, az), (bx_, bz) in (((1, 1), (-1, 1)), ((-1, 1), (-1, -1)), ((-1, -1), (1, -1)), ((1, -1), (1, 1))):
            ps.append(P(seg((ax * r0, y0, az * r0), (bx_ * r1, y1, bz * r1), .04, .04, 4), vIronL))
            ps.append(P(seg((bx_ * r0, y0, bz * r0), (ax * r1, y1, az * r1), .04, .04, 4), vIronL))
            ps.append(P(seg((ax * r1, y1, az * r1), (bx_ * r1, y1, bz * r1), .05, .05, 4), vIron))
    for y, half in ((14.6, 3.6), (17.2, 2.6)):
        ps.append(P(seg((-half, y, 0), (half, y, 0), .12, .12, 4), vIron))
        for x in (-half + .2, half - .2):
            ps += insulator(x, y - .1, 0)
    ps.append(P(seg((-3.4, 14.2, 0), (-2.6, 9.5, .6), .025, .025, 3), vCuD))   # a snapped line hanging
    ps.append(P(seg((3.4, 14.2, 0), (5.5, 10.8, -.4), .025, .025, 3), vCuD))
    crown = [P(lathe([(.7, 0), (.9, .5), (.6, 1.4), (.25, 1.9), (0, 2.1)], 8), verd)]
    for k in range(6):
        a = k / 6 * 2 * math.pi
        crown.append(P(seg((math.cos(a) * .7, .4, math.sin(a) * .7), (math.cos(a) * 1.1, 1.2, math.sin(a) * 1.1), .05, .02, 4), vCu))
    return vnode('VL_pylon_dead', ps, [Node('crown', (0, 19, 0), crown)], size='7 base x 20 tall', states=['dead', 'charging', 'lit'], note='Dead lattice pylon (HQ 12/10).')

def pylon_small():
    """A riveted iron line post, 6 m, with a crossarm, glass insulators and a copper cap ('cap')."""
    ps = [P(lathe([(.3, 0), (.26, .4), (.18, .6), (.14, 5.8), (0, 5.85)], 8), vIron), P(box(.8, .3, .8), vRockD, (0, .15, 0))]
    for y in (1.5, 3.0, 4.5): ps.append(P(lathe([(.19, y), (.19, y + .08), (0, y + .08)], 8), vIronL))
    ps.append(P(seg((-.9, 5.3, 0), (.9, 5.3, 0), .07, .07, 4), vIron))
    for x in (-.75, .75): ps += insulator(x, 5.25, 0, 3)
    ps.append(P(seg((0, 4.9, 0), (-.7, 5.3, 0), .03, .03, 3), vIron)); ps.append(P(seg((0, 4.9, 0), (.7, 5.3, 0), .03, .03, 3), vIron))
    cap = [P(lathe([(.22, 0), (.28, .2), (.15, .45), (0, .55)], 8), verd)]
    return vnode('VL_pylon_small', ps, [Node('cap', (0, 5.85, 0), cap)], size='6 tall', states=['dead', 'lit'], note='Iron line post (HQ 12/10).')

def switch_stone():
    """A cut-stone switch post: weathered block with a copper contact plate and a knife-switch blade ('blade', pivot on
    the right contact) under a little hood."""
    ps = [P(rblock(.45, .4, 0, .95, .05, .03, 2), vRock), P(box(1.0, .1, .9), vRockL, (0, 1.0, 0))]
    ps.append(P(box(.7, .06, .36), vCuD, (0, 1.08, 0)))
    for x in (-.25, .25): ps.append(P(box(.08, .16, .12), vCu, (x, 1.17, 0)))
    ps.append(P(box(.12, .5, .02), vCu, (0, .55, .41)))   # copper strap down the front
    ps.append(P(extrude([(-.4, 0), (.4, 0), (.3, .18), (-.3, .18)], .5), vIron, (0, 1.55, -.25)))
    for x in (-.38, .38): ps.append(P(box(.05, .5, .05), vIron, (x, 1.3, -.2)))
    blade = [P(box(.06, .62, .06), vCu, (0, .31, 0)), P(box(.16, .06, .06), M('#2a2420'), (0, .64, 0))]
    return vnode('VL_switch_stone', ps, [Node('blade', (.25, 1.12, 0), blade)], size='1 x 1.6', states=['open', 'closed', 'live', 'held by the Linesman'], note='Cut-stone knife switch (HQ 12/10).')

def reset_stone_v():
    """A standing stone with a copper lightning sigil inlaid ('dark' / 'glowing' via the glow node)."""
    ps = [P(rblock(.5, .28, 0, 1.75, .1, .03, 2), vRock, (0, 0, 0), rz=-3), P(ellipsoid(.5, .2, .3, 3, 8), vRock, (-.02, 1.73, 0), rz=-3)]
    ps.append(P(extrude([(0, 0), (.15, .3), (.05, .3), (.18, .6), (-.05, .26), (.05, .26)], .02), vCu, (-.05, .7, .29)))
    ps.append(P(ellipsoid(.8, .15, .6, 3, 8), heathD, (0, .02, 0)))
    glow = [P(extrude([(0, 0), (.15, .3), (.05, .3), (.18, .6), (-.05, .26), (.05, .26)], .02), vArc, (-.05, .7, .31))]
    return vnode('VL_reset_stone', ps, [Node('glow', parts=glow)], size='1.2 x 1.8', states=['dark', 'glowing'], note='Sigil standing stone (HQ 12/10).')

def plaque_cairn():
    """A cairn of piled stones with a tilted verdigris copper plaque set in it (the Linesman's order)."""
    ps = []
    R = rng(21)
    for k in range(9):
        r = R.uniform(.25, .45); a = k * 2.4
        ps.append(P(ellipsoid(r, r * .7, r * .9, 3, 7), vRock if k % 2 else vRockL, (math.cos(a) * .35 * (k % 3) / 2, .2 + .25 * (k // 3), math.sin(a) * .35 * (k % 3) / 2)))
    ps.append(P(box(.9, .6, .05), verd, (0, .75, .48), rx=-18))
    for k in range(4): ps.append(P(box(.6, .03, .01), vCuD, (0, .62 + k * .1, .52), rx=-18))
    return vnode('VL_plaque_cairn', ps, size='1.5', states=['half-buried'], note='Cairn with copper plaque (HQ 12/10).')

def rock_dry():
    """A heath outcrop: split grey rock in layers, lichen, heather tufts at its foot. About 3 m."""
    ps = []
    R = rng(23)
    for k in range(4):
        w, h, d = R.uniform(1.2, 2.4), R.uniform(.5, 1.1), R.uniform(1.0, 1.8)
        ps.append(P(rblock(w / 2, d / 2, 0, h, .15, .06, 2), vRock if k % 2 else vRockL, (R.uniform(-.6, .6), k * .45, R.uniform(-.5, .5)), ry=R.uniform(0, 90), rz=R.uniform(-8, 8)))
    for k in range(7):
        a = k / 7 * 2 * math.pi
        ps.append(P(ellipsoid(.35, .2, .35, 3, 6), heath if k % 2 else heathD, (math.cos(a) * 1.5, .05, math.sin(a) * 1.3)))
    ps.append(P(ellipsoid(.5, .05, .4, 3, 6), M('#8a8a5a'), (.2, 1.95, 0)))
    return vnode('VL_rock_dry', ps, size='3 (2 to 4)', states=['dry stone'], note='Heath outcrop (HQ 12/10).')

def copper_roots():
    """Copper roots breaking the heath: green-crusted copper veins arching out of the ground round a split stone, about 4 m."""
    ps = [P(ellipsoid(.7, .35, .55, 3, 7), vRockD, (0, .1, 0))]
    R = rng(25)
    for k in range(6):
        a = k / 6 * 2 * math.pi + R.uniform(-.3, .3); L = R.uniform(1.4, 2.2)
        p0 = (math.cos(a) * .4, .05, math.sin(a) * .4); pm = (math.cos(a) * L * .55, R.uniform(.1, .2), math.sin(a) * L * .55); p1 = (math.cos(a) * L, -.08, math.sin(a) * L)
        r = R.uniform(.1, .16)
        ps.append(P(seg(p0, pm, r, r * .9, 5), vCu if k % 2 else verd)); ps.append(P(seg(pm, p1, r * .9, r * .6, 5), vCu if k % 2 else verd))
    for k in range(5):
        a = k * 1.3
        ps.append(P(ellipsoid(.4, .18, .4, 3, 6), heath, (math.cos(a) * 1.7, .02, math.sin(a) * 1.5)))
    return vnode('VL_copper_roots', ps, size='4 across', note='Copper roots through the heath (HQ 12/10).')

def door_charge():
    """The charge door: a heavy cut-stone arch, an iron leaf banded in copper ('leaf'), two copper terminals with glass
    collars, and the arc between them ('arc', shown when charged)."""
    W, H, T, ow, oh = 4.4, 4.8, .8, 3.0, 4.0
    pw = (W - ow) / 2
    ps = [P(rblock(pw / 2, T / 2, 0, H, .04, .03, 2), vRock, (-W / 2 + pw / 2, 0, 0)), P(rblock(pw / 2, T / 2, 0, H, .04, .03, 2), vRock, (W / 2 - pw / 2, 0, 0))]
    ps.append(P(box(W + .3, .5, T + .1), vRockL, (0, H + .2, 0)))
    ps.append(P(box(ow, H - oh, T), vRock, (0, oh + (H - oh) / 2, 0)))
    for x in (-1.9, 1.9):
        ps.append(P(prism(8, .18, .18, .5), vCu, (x, 2.0, .4), rx=90))
        ps += [P(prism(8, .26, .22, .06), vGlass, (x, 2.0, .45 + i * .1), rx=90) for i in range(3)]
    leaf = [P(box(3, 4, .15), vIron, (0, 2, 0))]
    for y in (.6, 2.0, 3.4): leaf.append(P(box(3.02, .14, .2), vCu, (0, y, 0)))
    for x in (-1.2, -.4, .4, 1.2):
        for y in (.6, 2.0, 3.4): leaf.append(P(prism(6, .04, .04, .05), vCuD, (x, y, .11), rx=90))
    arc = [P(seg((-1.9, 2.0, .7), (-.6, 2.2, .75), .03, .03, 4), vArc), P(seg((-.6, 2.2, .75), (.5, 1.85, .7), .03, .03, 4), vArc), P(seg((.5, 1.85, .7), (1.9, 2.0, .7), .03, .03, 4), vArc)]
    return vnode('VL_door_charge', ps, [Node('leaf', parts=leaf), Node('arc', parts=arc)], size='3 x 4', states=['shut', 'open'], note='Charge door (HQ 12/10).')

VOLT = [pylon_dead, pylon_small, switch_stone, reset_stone_v, plaque_cairn, rock_dry, copper_roots, door_charge]

def main(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for fn in PIECES + VOLT:
        root = fn(); info = write_glb(f'{out}/{root.name}.glb', root, MATS)
        print(root.name, info['tris'])

if __name__ == '__main__':
    main(sys.argv[1])
