#!/usr/bin/env python3
"""Lucendra district landmarks (12/10, art thread, grounded look). One signature building per district, so each district
reads by its silhouette from across the city (Oriid 12/09: know a thing by its silhouette; 1800s groundedness without stock
samey rows; Gilded Age architecture and bridges, Noble Oil stonework; NO CHIMNEYS: crystals heat the homes; no oil).
Detail at about the street-lamp ceiling for a building seen from the street, not more.
Each model: feet at y 0, front faces +Z, centred on its footprint; the extras give the footprint the game's collision box uses.
Usage: python3 city_landmarks.py <out_dir>"""
import math, os, sys
import numpy as np
import glb_kit
from glb_kit import P, Node, Part, prism, ellipsoid, box, seg, extrude, write_glb
from level_models import M
from ramiris_models import MATS
from hq_test_props import lathe

# shared palette: warm pale stone, darker stone, slate, verdigris copper, iron, brass, warm lit glass, timber
stoneL, stone, stoneD = M('#cbbfa8'), M('#a89c86'), M('#7c7262')
slate, slateD = M('#4a5260'), M('#363c48')
copper, copperD = M('#5f8f80'), M('#45695e')
iron, brass = M('#2e2c2a'), M('#a88446')
glassLit = M('#f0c886', emit='#c8823a')     # a lit window at dusk
glassDim = M('#3a4048')                     # a dark window
timber, timberD, plaster = M('#6a4e36'), M('#4a3626'), M('#d6cbb4')
crystal = M('#f6e2b4', emit='#e8b060')      # Lumen crystal, warm (the bible lamp glow)

def gable(w, h, d, mat, at=(0, 0, 0), ry=0):
    """A pitched roof: triangle w x h extruded d (ridge along Z before the turn)."""
    return P(extrude([(-w / 2, 0), (w / 2, 0), (0, h)], d), mat, at, ry=ry)

def windows(ps, w, h, face_z, y0, rows, cols, ww=1.0, wh=1.8, lit=.45, ry=0, seed=1, arch=False, cx=0.0):
    """Rows of recessed windows with sills and lintels on a wall facing +Z at face_z (turned by ry round the origin)."""
    rng = np.random.default_rng(seed)
    R = glb_kit.rotm(0, ry, 0)
    for r in range(rows):
        for c in range(cols):
            x = cx - w / 2 + (c + .5) * w / cols; y = y0 + r * h / rows + h / rows * .25
            def put(geo, mat, at, **kw):
                at = np.array(at) @ R.T; ps.append(P(geo, mat, at, ry=ry, **kw))
            put(box(ww, wh, .12), glassLit if rng.random() < lit else glassDim, (x, y + wh / 2, face_z + .02))
            put(box(ww + .3, .12, .3), stoneL, (x, y - .06, face_z + .12))
            put(box(ww + .2, .22, .22), stoneL, (x, y + wh + .11, face_z + .08))
            if arch: put(prism(10, ww / 2 + .1, ww / 2 + .1, .2, 1, 1), stoneL, (x, y + wh, face_z + .02), rx=90)

def node(name, ps, size, note, kids=None):
    return Node(name, (0, 0, 0), ps, kids or [], extras={'kit': 'lucendra_landmark', 'size': size, 'states': ['static'], 'note': note})

# ---------------------------------------------------------------- the nine landmarks
def lumen_shrine():
    """Lumen Ring: the first crystal shrine (Framer's Ramiris Core board): an open round pavilion on stepped stone,
    eight fluted columns, a shallow copper dome, and a tall faceted Lumen crystal on a plinth in the middle. 12 m across."""
    ps = []
    ps.append(P(lathe([(6, 0), (6, .35), (5.4, .35), (5.4, .7), (4.8, .7), (4.8, 1.05), (0, 1.05)], 24, math.pi / 24), stone))
    for k in range(8):
        a = k / 8 * 2 * math.pi; x, z = math.cos(a) * 4.1, math.sin(a) * 4.1
        ps.append(P(lathe([(.5, 0), (.5, .3), (.4, .42), (.34, .5), (.3, 5.2), (.38, 5.35), (.52, 5.5), (.52, 5.7), (0, 5.7)], 16), stoneL, (x, 1.05, z)))
        for f in range(6):
            b = f / 6 * 2 * math.pi
            ps.append(P(seg((x + math.cos(b) * .31, 1.6, z + math.sin(b) * .31), (x + math.cos(b) * .28, 6.1, z + math.sin(b) * .28), .04, .035, 4), stone))
    ps.append(P(lathe([(4.9, 6.75), (4.9, 7.35), (5.1, 7.45), (5.1, 7.65), (0, 7.65)], 32), stoneL))
    ps.append(P(lathe([(4.7, 7.6), (4.4, 8.4), (3.7, 9.2), (2.6, 9.9), (1.2, 10.3), (0, 10.4)], 32), copper))
    for k in range(16):
        a = k / 16 * 2 * math.pi
        ps.append(P(seg((math.cos(a) * 4.72, 7.62, math.sin(a) * 4.72), (math.cos(a) * 1.3, 10.25, math.sin(a) * 1.3), .06, .05, 4), copperD))
    ps.append(P(lathe([(.35, 10.3), (.35, 10.6), (.15, 10.9), (.25, 11.3), (0, 11.8)], 12), brass))
    ps.append(P(lathe([(1.3, 1.05), (1.3, 1.5), (1.05, 1.7), (.9, 2.4), (1.1, 2.6), (0, 2.6)], 12, math.pi / 12), stoneD))
    ps.append(P(prism(6, .55, .62, 2.6, 1, .8), crystal, (0, 2.6, 0)))
    ps.append(P(prism(6, .62, 0, 1.4, 1, .8), crystal, (0, 5.2, 0)))
    for k in range(5):
        a = k / 5 * 2 * math.pi + .4
        ps.append(P(prism(5, .2, 0, .9 + .2 * (k % 2)), crystal, (math.cos(a) * .75, 2.6, math.sin(a) * .6), rx=math.cos(a) * 25, rz=-math.sin(a) * 25))
    return node('CL_lumen_shrine', ps, '12 x 12 x 11.8', 'Lumen Ring landmark: the first crystal shrine.')

def council_hall():
    """Civic Heart: the Council Hall (canon: mid-city). A raised podium with broad steps, a six-column portico under a
    pediment, a long hall with tall arched windows, a drum and dome behind, and a clock tower at one corner. 30 x 22."""
    ps = []
    ps.append(P(box(26, 2, 18), stone, (0, 1, -1)))
    for k in range(5): ps.append(P(box(14, .4, 1.2 + k * .0), stoneL, (0, .2 + k * .4, 8 + 4 * .6 - k * .6)))
    ps.append(P(box(22, 11, 14), stoneL, (0, 2 + 5.5, -2)))
    ps.append(P(box(22.6, .8, 14.6), stone, (0, 13.4, -2)))
    windows(ps, 20, 9, 5.02, 3.0, 1, 6, ww=1.6, wh=4.2, lit=.6, seed=3, arch=True)
    for z in (-1,):
        for side in (-1, 1): windows(ps, 12, 9, 11.02, 3.0, 1, 4, ww=1.4, wh=4.2, ry=side * 90, lit=.5, seed=4 + side, arch=True, cx=2)
    for k in range(6):
        x = -6.25 + k * 2.5
        ps.append(P(lathe([(.75, 0), (.75, .4), (.6, .55), (.5, .7), (.44, 9.0), (.55, 9.2), (.75, 9.45), (.75, 9.7), (0, 9.7)], 16), stoneL, (x, 2, 7.4)))
    ps.append(P(box(16, 1.2, 3.4), stoneL, (0, 12.3, 7.0)))
    ps.append(P(extrude([(-8.4, 0), (8.4, 0), (0, 3.2)], 3.6), stone, (0, 12.9, 7.0)))
    ps.append(P(extrude([(-7.2, .35), (7.2, .35), (0, 2.6)], .2), stoneD, (0, 12.9, 8.85)))
    ps.append(gable(22.6, 4, 14.6, slate, (0, 13.8, -2), ry=90))
    ps.append(P(lathe([(5.2, 13.6), (5.2, 17.5), (5.5, 17.7), (5.5, 18.1), (0, 18.1)], 32), stoneL, (0, 0, -4)))
    windows_drum = 12
    for k in range(windows_drum):
        a = k / windows_drum * 2 * math.pi
        ps.append(P(box(.9, 2.2, .2), glassLit if k % 3 else glassDim, (math.cos(a) * 5.22, 15.6, -4 + math.sin(a) * 5.22), ry=-math.degrees(a) + 90))
    ps.append(P(lathe([(5.3, 18), (5.0, 19.6), (4.1, 21.2), (2.7, 22.4), (1.1, 23.0), (0, 23.1)], 32), copper, (0, 0, -4)))
    ps.append(P(lathe([(.9, 23), (.9, 24.4), (.4, 24.8), (0, 26)], 12), brass, (0, 0, -4)))
    tx, tz = 12.5, -8
    ps.append(P(box(5, 28, 5), stoneL, (tx, 14, tz)))
    for y in (14, 24): ps.append(P(box(5.4, .5, 5.4), stone, (tx, y, tz)))
    for s in (1, -1):
        ps.append(P(prism(24, 1.6, 1.6, .2), stoneD, (tx, 21, tz + s * 2.55), rx=90))
        ps.append(P(prism(24, 1.35, 1.35, .22), M('#e8dcc0'), (tx, 21, tz + s * 2.6), rx=90))
        ps.append(P(box(.12, 1.1, .1), iron, (tx, 21.3, tz + s * 2.75), rz=30)); ps.append(P(box(.1, .8, .1), iron, (tx + .25, 21.0, tz + s * 2.75), rz=-75))
    for x in (-1, 1):
        for z in (-1, 1): ps.append(P(prism(4, .5, 0, 3, 1, 1, math.pi / 4), stone, (tx + x * 2.2, 28, tz + z * 2.2)))
    ps.append(P(prism(4, 3.2, 0, 8, 1, 1, math.pi / 4), slate, (tx, 28, tz)))
    return node('CL_council_hall', ps, '30 x 22 x 36', 'Civic Heart landmark: the Council Hall with dome and clock tower.')

def noble_manor():
    """Crown Terraces: a Great House's town manor. Three tall storeys under a mansard roof with dormers, a balustraded
    balcony over the door, a terrace with stepped garden walls, and a glass conservatory wing (crystal-warmed). 26 x 20."""
    ps = []
    ps.append(P(box(26, 1.6, 20), stone, (0, .8, -1)))
    ps.append(P(box(18, 12, 12), stoneL, (0, 1.6 + 6, -3)))
    for y in (5.6, 9.6): ps.append(P(box(18.4, .35, 12.4), stone, (0, y, -3)))
    windows(ps, 16, 12, 3.02, 1.8, 3, 7, ww=1.1, wh=2.6, lit=.55, seed=21)
    ps.append(P(box(2.2, 3.2, .3), timberD, (0, 1.6 + 1.6, 3.1)))
    ps.append(P(box(6, .3, 1.8), stone, (0, 5.75, 3.9)))
    for k in range(13): ps.append(P(lathe([(.08, 0), (.12, .15), (.06, .5), (.1, .8), (.08, .9), (0, .9)], 8), stoneL, (-2.8 + k * .47, 5.9, 4.6)))
    ps.append(P(box(6, .15, .25), stoneL, (0, 6.85, 4.6)))
    # mansard: steep lower slope and a low cap, slate, with dormers
    ps.append(P(prism(4, 13.2 * .707, 10 * .707, 3.6, 1.0, 12.8 / 18.6, math.pi / 4), slate, (0, 13.6, -3)))
    ps.append(P(prism(4, 10 * .707, 2, 1.2, 1.0, 12.8 / 18.6, math.pi / 4), slateD, (0, 17.2, -3)))
    for k in range(4):
        x = -6 + k * 4
        ps.append(P(box(1.4, 1.8, 1.4), stoneL, (x, 14.9, 2.4)))
        ps.append(P(box(.9, 1.2, .1), glassLit if k % 2 else glassDim, (x, 14.9, 3.12)))
        ps.append(gable(1.8, 1.0, 1.6, slate, (x, 15.8, 2.4), ry=0))
    for z0, h in ((6.5, 1.0), (10, .5)):
        ps.append(P(box(24, h, .5), stone, (0, 1.6 + h / 2, z0)))
    for x in (-4, 4): ps.append(P(lathe([(.4, 0), (.5, .3), (.3, 1.0), (.5, 1.3), (0, 1.4)], 10), stoneL, (x, 1.6, 6.5)))
    for k in range(4): ps.append(P(box(4, .3, 1), stone, (0, .15 + k * .3 + 0.0, 9 + 4 * 0 - k * .0 + (3 - k) * .9 - 1.6)) )
    cx, cz = -10.5, -2
    ps.append(P(box(7, .6, 9), stone, (cx, 1.9, cz)))
    for i in range(5):
        for j in (-1, 1):
            ps.append(P(box(.12, 4.2, .12), iron, (cx - 3.4 + i * 1.7, 4.3, cz + j * 4.4)))
    for i in range(6):
        ps.append(P(box(.12, 4.2, .12), iron, (cx - 3.4, 4.3, cz - 4.4 + i * 1.76)))
    ps.append(P(box(6.8, 4.0, 8.8), M('#8fb0aa', emit='#3a5048'), (cx, 4.3, cz)))
    ps.append(gable(7.2, 2.4, 9.2, M('#9fc0b8', emit='#3a5048'), (cx, 6.4, cz), ry=90))
    for i in range(6): ps.append(P(seg((cx - 3.6, 6.4, cz - 4.6 + i * 1.84), (cx, 8.8, cz - 4.6 + i * 1.84), .06, .06, 4), iron))
    return node('CL_noble_manor', ps, '26 x 20 x 18', 'Crown Terraces landmark: a Great House manor with mansard and conservatory.')

def spine_gate():
    """Citadel Spine: the Spine gatehouse below the Citadel: two round towers with conical slate caps, a deep arched gate
    between them under a crenellated walk, arrow slits, and the Crown's banners. 22 x 10 x 24."""
    ps = []
    for sx in (-1, 1):
        x = sx * 7.5
        ps.append(P(lathe([(4.2, 0), (4.0, 1.2), (3.6, 2), (3.6, 15), (4.0, 15.4), (4.0, 16.4), (0, 16.4)], 24), stone, (x, 0, 0)))
        for k in range(12):
            a = k / 12 * 2 * math.pi
            ps.append(P(box(1.0, 1.2, .8), stone, (x + math.cos(a) * 3.7, 17.0, math.sin(a) * 3.7), ry=-math.degrees(a)))
        ps.append(P(prism(24, 3.8, 0, 7.5), slate, (x, 17.6, 0)))
        ps.append(P(lathe([(.2, 25.1), (.2, 25.6), (0, 26.2)], 8), brass, (x, 0, 0)))
        for y in (5, 9, 13):
            for a in (60, 120):
                r = math.radians(a); ps.append(P(box(.25, 1.4, .2), glassDim, (x + math.cos(r) * 3.62 * sx * -1, y, math.sin(r) * 3.62), ry=90 - a))
        ps.append(P(box(1.4, 5, .08), M('#1f2a44'), (x, 10, 3.7)))
        ps.append(P(box(1.2, .5, .09), M('#b8903a'), (x, 9.0, 3.72)))
    ps.append(P(box(8, 4.5, 9), stone, (0, 13.75, 0)))
    for z in (-1, 1):
        for k in range(5): ps.append(P(box(.9, 1.1, .8), stone, (-3.2 + k * 1.6, 16.55, z * 4.1)))
    for sx in (-1, 1): ps.append(P(box(1.6, 11.5, 9), stone, (sx * 3.2, 5.75, 0)))
    ps.append(P(box(4.8, 2.0, 9), stone, (0, 10.5, 0)))
    for i in range(13):
        a = math.pi * i / 12
        ps.append(P(box(.9, .7, 9.2), stoneL, (-math.cos(a) * 2.55, 9.4 + math.sin(a) * 2.2, 0), rz=math.degrees(a) - 90))
    for k in range(9): ps.append(P(box(.12, 3.2, .12), iron, (-2 + k * .5, 9.9, 4.3)))
    ps.append(P(box(4.4, .14, .14), iron, (0, 8.5, 4.3)))
    return node('CL_spine_gate', ps, '22 x 10 x 26', 'Citadel Spine landmark: the Spine gatehouse below the Citadel.')

def tenement():
    """Warrenrow: a tall, leaning timber tenement. Five jettied storeys, each a little wider and a touch askew, timber frame
    over plaster, an outside stair zig-zagging up one side to galleries, washing lines strung across. 12 x 9 x 20."""
    ps = []; rng = np.random.default_rng(5)
    y = 0
    for k in range(5):
        w, d, h = 8 + k * .35, 6 + k * .3, 3.2
        sx = rng.uniform(-.15, .15)
        ps.append(P(box(w, h, d), plaster, (sx, y + h / 2, 0), rz=rng.uniform(-.6, .6)))
        for i in range(6): ps.append(P(box(.22, h, .25), timberD, (sx - w / 2 + i * w / 5, y + h / 2, d / 2 + .02)))
        ps.append(P(box(w + .2, .3, d + .2), timberD, (sx, y + h - .1, 0)))
        for i in range(4): ps.append(P(box(.18, 2.0, .2), timberD, (sx - w / 2 + (i + .5) * w / 4, y + 1.4, d / 2 + .04), rz=35 * (1 if i % 2 else -1)))
        windows(ps, w, h, d / 2 + .05, y + .2, 1, 3, ww=.9, wh=1.5, lit=.5, seed=30 + k, cx=sx)
        y += h
    ps.append(gable(10.2, 4.2, 8.6, M('#5a4434'), (0, y, 0), ry=90))
    for k in range(5):
        side = 1 if k % 2 == 0 else -1
        y0 = k * 3.2
        for j in range(8): ps.append(P(box(1.0, .12, .3), timber, (5.2, y0 + j * .4 + .2, side * (-2 + j * .5))))
        ps.append(P(box(1.2, .15, 7), timber, (5.3, y0 + 3.2, 0)))
        for j in range(8): ps.append(P(box(.08, 1.0, .08), timberD, (5.85, y0 + 3.7, -3.3 + j * .95)))
        ps.append(P(box(.08, .08, 7), timberD, (5.85, y0 + 4.2, 0)))
    for k, y1 in enumerate((6.6, 9.8, 13.0)):
        ps.append(P(seg((-4.2, y1, 3.3), (-4.2, y1 - .3, 9), .02, .02, 3), M('#8a7a60')))
        for j in range(4): ps.append(P(box(.7, rng.uniform(.6, 1.0), .03), M(['#c8b89a', '#8a5a4a', '#6a7a8a', '#d8d0c0'][j]), (-4.2, y1 - .7, 4.2 + j * 1.3)))
    return node('CL_tenement', ps, '12 x 9 x 20', 'Warrenrow landmark: a jettied, leaning timber tenement with an outside stair.')

def covered_market():
    """Dustveil: the long covered market. An open timber arcade of braced posts under a big hipped tile roof with a raised
    lantern ridge to let the dust and heat out (no chimney), canvas awnings and stall counters along the sides. 24 x 12 x 10."""
    ps = []
    ps.append(P(box(24, .3, 12), M('#8a7a62'), (0, .15, 0)))
    for i in range(9):
        for j in (-1, 1):
            x = -11 + i * 2.75; z = j * 5.3
            ps.append(P(box(.4, 5, .4), timberD, (x, 2.8, z)))
            ps.append(P(box(.6, .3, .6), stoneD, (x, .45, z)))
            if i < 8:
                ps.append(P(seg((x, 4.3, z), (x + 1.0, 5.2, z), .1, .1, 4), timber)); ps.append(P(seg((x + 2.75, 4.3, z), (x + 1.75, 5.2, z), .1, .1, 4), timber))
    for j in (-1, 1): ps.append(P(box(24, .5, .5), timberD, (0, 5.4, j * 5.3)))
    ps.append(P(prism(4, 17.5, 4, 3.6, 1, 8.5 / 17.5 * 1.0, math.pi / 4), M('#9a5a3a'), (0, 5.6, 0)))
    ps.append(P(box(16, 1.2, 2.8), timber, (0, 9.8, 0)))
    for i in range(8): ps.append(P(box(1.4, .8, .1), glassDim, (-7 + i * 2, 9.8, 1.42)))
    ps.append(gable(3.6, 1.2, 16.4, M('#9a5a3a'), (0, 10.4, 0), ry=90))
    cols = ['#b89a68', '#8a4a3a', '#6a6a4a', '#a8a090']
    for i in range(8):
        for j in (-1, 1):
            x = -9.6 + i * 2.75
            ps.append(P(box(2.2, .1, 1.6), M(cols[(i + (j > 0)) % 4]), (x, 3.6, j * 6.3), rx=j * 18))
            ps.append(P(box(2.0, 1.0, .8), timber, (x, .8, j * 4.2)))
    return node('CL_covered_market', ps, '24 x 14 x 12', 'Dustveil landmark: the long covered market with a lantern ridge.')

def scriptorium():
    """Inkward: the scriptorium and press house. Three tall, narrow stepped gables side by side, a great round window,
    a little bell cupola, and a hanging sign with a quill. 15 x 10 x 21."""
    ps = []
    for k, (x, h) in enumerate(((-5, 13), (0, 15), (5, 12))):
        ps.append(P(box(5, h, 9), M(['#7a5a4a', '#8a6a52', '#6e5446'][k]), (x, h / 2, 0)))
        for s in range(5):
            ps.append(P(box(5 - s * .9, 1.1, .6), stone, (x, h + s * 1.1 + .55, 4.3)))
            ps.append(P(box(5 - s * .9, 1.1, .6), stone, (x, h + s * 1.1 + .55, -4.3)))
        ps.append(gable(5, 5.5, 8.6, slate, (x, h, 0)))
        windows(ps, 4.2, h - 3, 4.52, 1.2, 4 if h > 12 else 3, 2, ww=.8, wh=1.8, lit=.55, seed=40 + k, cx=x)
    ps.append(P(prism(24, 1.9, 1.9, .4), stoneL, (0, 15.5, 4.6), rx=90))
    ps.append(P(prism(24, 1.6, 1.6, .42), glassLit, (0, 15.5, 4.62), rx=90))
    for k in range(8):
        a = k / 8 * math.pi
        ps.append(P(box(3.2, .12, .1), stoneL, (0, 15.5, 4.85), rz=math.degrees(a)))
    ps.append(P(box(2, 2.4, 2), M('#6a5a4a'), (0, 21.8, -1)))
    for x in (-.8, .8):
        for z in (-.8, .8): ps.append(P(box(.2, 2.2, .2), timberD, (x, 24, -1 + z)))
    ps.append(P(lathe([(.45, 23.2), (.6, 23.6), (.4, 24.2), (0, 24.3)], 12), brass, (0, 0, -1)))
    ps.append(P(prism(4, 1.6, 0, 2.2, 1, 1, math.pi / 4), copper, (0, 25.1, -1)))
    ps.append(P(seg((7.5, 6, 3), (9.2, 6, 3), .06, .06, 6), iron))
    ps.append(P(box(1.3, 1.0, .08), M('#3a2a22'), (8.8, 5.3, 3)))
    ps.append(P(extrude([(0, 0), (.08, .6), (0, .7), (-.06, .3)], .03), M('#e8dcc0'), (8.8, 5.0, 3.05)))
    return node('CL_scriptorium', ps, '15 x 10 x 26', 'Inkward landmark: the scriptorium and press with stepped gables and a round window.')

def orangery():
    """Parkside: the glass orangery. An octagonal iron-and-glass house on a stone base, ribbed glass dome, crystal
    warmers glowing inside, potted trees at the door. 14 x 14 x 13."""
    ps = []
    ps.append(P(lathe([(7, 0), (7, .9), (6.6, 1.1), (0, 1.1)], 8, math.pi / 8), stone))
    glass = M('#a6c4bc', emit='#2e4a42')
    ps.append(P(prism(8, 6.2, 6.2, 5.5, 1, 1, math.pi / 8), glass, (0, 1.1, 0)))
    for k in range(8):
        a = math.pi / 8 + k / 8 * 2 * math.pi
        x, z = math.cos(a) * 6.25, math.sin(a) * 6.25
        ps.append(P(box(.2, 5.6, .2), iron, (x, 3.9, z)))
        b = (k + .5) / 8 * 2 * math.pi + math.pi / 8
        ps.append(P(box(.08, 5.5, .08), iron, (math.cos(b) * 5.78, 3.9, math.sin(b) * 5.78)))
    for y in (2.8, 4.6, 6.6): ps.append(P(lathe([(6.32, y), (6.32, y + .15), (0, y + .15)], 8, math.pi / 8), iron))
    ps.append(P(lathe([(6, 6.6), (5.4, 8.4), (4.2, 10), (2.4, 11.2), (.6, 11.7), (0, 11.75)], 16), glass))
    for k in range(16):
        a = k / 16 * 2 * math.pi
        pts = [(6.02, 6.6), (5.42, 8.4), (4.22, 10), (2.42, 11.2), (.62, 11.7)]
        for (r0, y0), (r1, y1) in zip(pts, pts[1:]):
            ps.append(P(seg((math.cos(a) * r0, y0, math.sin(a) * r0), (math.cos(a) * r1, y1, math.sin(a) * r1), .06, .06, 4), iron))
    ps.append(P(lathe([(.5, 11.6), (.6, 12.1), (.2, 12.5), (.3, 12.8), (0, 13.2)], 10), brass))
    for x in (-2.2, 2.2):
        ps.append(P(lathe([(.6, 0), (.7, .8), (.5, .9), (0, .9)], 10), stoneD, (x, 1.1, 7.0)))
        ps.append(P(seg((x, 2.0, 7.0), (x, 3.2, 7.0), .1, .08, 6), timberD))
        ps.append(P(ellipsoid(1.0, .9, 1.0, 5, 8), M('#4a6a3a'), (x, 3.8, 7.0)))
        for k in range(5): ps.append(P(ellipsoid(.12, .12, .12, 3, 6), M('#d8902a'), (x + math.cos(k * 1.3) * .8, 3.7 + (k % 2) * .3, 7.0 + math.sin(k * 1.3) * .8)))
    for k in range(3): ps.append(P(prism(6, .3, 0, 1.2), crystal, (math.cos(k * 2.1) * 3, 1.1, math.sin(k * 2.1) * 3)))
    return node('CL_orangery', ps, '14 x 14 x 13', 'Parkside landmark: the glass orangery, crystal-warmed.')

def refinery():
    """Veinworks: the crystal refinery. Brick halls under saw-tooth roofs, two lattice condenser towers holding stacked
    glowing crystal cores under brass cages (no smokestacks: crystal works give off light and hum, not smoke), a gantry
    crane over the yard and iron pipes between. 26 x 18 x 24."""
    ps = []
    brick, brickD = M('#7a4a3a'), M('#5a3428')
    ps.append(P(box(18, 7, 12), brick, (-3, 3.5, -2)))
    for i in range(6):
        x = -11 + i * 3
        ps.append(P(extrude([(0, 0), (3, 0), (3, .2), (0, 2.4)], 12.2), slateD, (x, 7, -2)))
        ps.append(P(box(.1, 2.1, 12), glassLit if i % 2 else glassDim, (x + .05, 8.1, -2)))
    for i in range(8): ps.append(P(box(.5, 7, .4), brickD, (-11.6 + i * 2.4, 3.5, 4.1)))
    windows(ps, 16, 6, 4.02, .6, 1, 5, ww=1.3, wh=3.0, lit=.6, seed=60, arch=True, cx=-3)
    for tx, h in ((9, 22), (9, 16)):
        tz = -5 if h == 22 else 3
        for x in (-1, 1):
            for z in (-1, 1): ps.append(P(box(.3, h, .3), iron, (tx + x * 1.8, h / 2, tz + z * 1.8)))
        for y in range(2, h, 3):
            for (a, b) in (((-1.8, -1.8), (1.8, 1.8)), ((1.8, -1.8), (-1.8, 1.8))):
                ps.append(P(seg((tx + a[0], y, tz + a[1]), (tx + b[0], y + 3, tz + b[1]), .07, .07, 4), iron))
            ps.append(P(box(3.9, .15, 3.9), iron, (tx, y, tz)))
        for y in range(3, h - 2, 4):
            ps.append(P(prism(6, .9, .9, 2.2), M('#b8a0e0', emit='#6a4aa0') if h == 16 else crystal, (tx, y, tz)))
        ps.append(P(lathe([(2.2, h), (2.2, h + .4), (1.4, h + 1.6), (.4, h + 2.4), (0, h + 2.6)], 12), brass, (tx, 0, tz)))
        for k in range(8):
            a = k / 8 * 2 * math.pi
            ps.append(P(seg((tx + math.cos(a) * 2.1, h + .3, tz + math.sin(a) * 2.1), (tx + math.cos(a) * .4, h + 2.4, tz + math.sin(a) * .4), .06, .06, 4), iron))
    for y in (2.5, 4.5): ps.append(P(seg((6, y, -2), (9, y, -2), .3, .3, 10), copperD))
    return node('CL_refinery', ps, '26 x 18 x 25', 'Veinworks landmark: the crystal refinery with condenser towers (no smokestacks).')

def canal_bridge():
    """The Lumen Canal bridges (Gilded Age, Oriid liked its bridges): a low segmental stone arch, voussoir ring and keystone
    on each face, an iron-railed balustrade between stone piers, and a crystal lamp on each corner pier. Same frame as
    OW_bridge_canal_stone (span along X, deck top at y 1.65, placed 1.6 m down), but built at the street's 8 m width."""
    ps = []; W = 8.0; hz = W / 2
    ps.append(P(box(12.4, .3, W), stoneL, (0, 1.67, 0)))
    for z in (-hz, hz):
        f = 1 if z > 0 else -1
        ps.append(P(box(12.4, 2.6, .5), stone, (0, .35, z - f * .25)))
        ps.append(P(box(8.2, 1.4, .1), M('#1a1a1e'), (0, -.3, z + f * .02)))
        for i in range(11):
            a = math.pi * (.15 + .7 * i / 10)
            x, y = -math.cos(a) * 4.4, -1.6 + math.sin(a) * 2.6
            ps.append(P(box(.5, .7 if i != 5 else .9, .14), stoneL if i != 5 else stoneD, (x, y, z + f * .05), rz=math.degrees(a) - 90))
        ps.append(P(box(12.6, .18, .7), stoneL, (0, 1.86, z - f * .1)))
        for x in (-5.9, -2, 2, 5.9):
            ps.append(P(box(.6, 1.1, .6), stone, (x, 2.3, z - f * .25)))
            ps.append(P(box(.72, .14, .72), stoneL, (x, 2.9, z - f * .25)))
        for a0, a1 in ((-5.6, -2.3), (-1.7, 1.7), (2.3, 5.6)):
            ps.append(P(box(a1 - a0, .08, .08), iron, ((a0 + a1) / 2, 2.75, z - f * .25)))
            ps.append(P(box(a1 - a0, .06, .06), iron, ((a0 + a1) / 2, 1.95, z - f * .25)))
            n = int((a1 - a0) / .22)
            for k in range(n + 1): ps.append(P(box(.035, .8, .035), iron, (a0 + k * (a1 - a0) / n, 2.35, z - f * .25)))
            for k in range(int((a1 - a0) / .66)):
                ps.append(P(prism(8, .14, .14, .03), iron, (a0 + .33 + k * .66, 2.35, z - f * .25), rx=90))
        for x in (-5.9, 5.9):
            lx, lz = x, z - f * .25
            ps.append(P(lathe([(.16, 2.97), (.16, 3.2), (.07, 3.4), (.06, 5.6), (.1, 5.7), (0, 5.7)], 8), iron, (lx, 0, lz)))
            ps.append(P(prism(6, .1, .1, .75), crystal, (lx, 5.75, lz)))
            for k in range(4):
                b = k / 4 * 2 * math.pi + math.pi / 4
                ps.append(P(box(.03, .8, .03), brass, (lx + math.cos(b) * .2, 6.1, lz + math.sin(b) * .2)))
            ps.append(P(prism(6, .3, .05, .35), brass, (lx, 6.5, lz)))
    return node('CL_canal_bridge', ps, '12.4 span x 8 wide', 'Lumen Canal bridge: Gilded Age stone arch, iron balustrade, crystal lamps.')

# ---------------------------------------------------------------- house add-ons (12/10): break the filler houses' boxes
def addon(name, ps, size, note):
    return Node(name, (0, 0, 0), ps, [], extras={'kit': 'lucendra_house_addon', 'size': size, 'states': ['static'], 'note': note})

def turret_body():
    """A round corner turret's shaft, 1 m tall (the game stretches it to the eaves): stone drum r 1.6 with a string course."""
    ps = [P(lathe([(1.6, 0), (1.6, 1.0), (0, 1.0)], 16), stone)]
    ps.append(P(lathe([(1.66, .9), (1.66, 1.0), (0, 1.0)], 16), stoneL))
    return addon('CL_turret_body', ps, 'r 1.6 x 1 (stretched)', 'House turret shaft, stretched in y to the eaves.')

def turret_cap():
    """The turret's top: a window band, corbelled eave and a tall slate cone with a brass finial (no chimney)."""
    ps = [P(lathe([(1.6, 0), (1.6, 1.6), (1.85, 1.8), (1.85, 2.0), (0, 2.0)], 16), stone)]
    for k in range(6):
        a = k / 6 * 2 * math.pi
        ps.append(P(box(.5, 1.0, .1), glassLit if k % 2 else glassDim, (math.cos(a) * 1.62, .9, math.sin(a) * 1.62), ry=90 - math.degrees(a)))
    ps.append(P(prism(16, 2.0, 0, 4.2), slate, (0, 2.0, 0)))
    ps.append(P(lathe([(.1, 6.1), (.12, 6.5), (0, 6.9)], 6), brass))
    return addon('CL_turret_cap', ps, 'r 1.85 x 6.9', 'House turret top: window band and slate cone.')

def dormer():
    """A roof dormer: a little gabled box with a lit or dark window, its back buried in the roof; front +Z."""
    ps = [P(box(1.5, 1.5, 2.0), stoneL, (0, .75, -.5))]
    ps.append(P(box(.8, 1.0, .1), glassLit, (0, .8, .52)))
    ps.append(P(box(1.1, .12, .2), stone, (0, .28, .55)))
    ps.append(gable(1.9, 1.0, 2.3, slate, (0, 1.5, -.45)))
    return addon('CL_dormer', ps, '1.9 x 2.5 x 2.3', 'Roof dormer; back sinks into the roof slope.')

def balcony():
    """A Gilded Age iron balcony, 3 m wide, 0.9 deep, on stone brackets; floor at y 0, wall at z 0."""
    ps = [P(box(3.0, .18, .9), stoneL, (0, 0, .45))]
    for x in (-1.1, 1.1): ps.append(P(extrude([(0, 0), (.7, 0), (0, -.6)], .2), stone, (x - .1, -.09, 0), ry=-90))
    ps.append(P(box(3.0, .06, .06), iron, (0, 1.0, .87)))
    for x in (-1.5, 1.5): ps.append(P(box(.06, .06, .9), iron, (x, 1.0, .45)))
    for k in range(15): ps.append(P(box(.03, .9, .03), iron, (-1.4 + k * .2, .55, .87)))
    for k in range(3): ps.append(P(prism(8, .15, .15, .03), iron, (-1 + k, .55, .88), rx=90))
    return addon('CL_balcony', ps, '3 x 1 x 0.9', 'Iron balcony on stone brackets.')

def oriel():
    """A timber oriel: a jettied bay of windows on carved brackets with its own little roof, 2.4 wide, 0.9 out, 2.6 tall."""
    ps = [P(box(2.4, 2.2, .9), plaster, (0, 1.3, .45))]
    for x in (-.8, 0, .8): ps.append(P(box(.6, 1.2, .1), glassLit if x == 0 else glassDim, (x, 1.4, .92)))
    for x in (-1.2, -.4, .4, 1.2): ps.append(P(box(.12, 2.2, .14), timberD, (x, 1.3, .93)))
    ps.append(P(box(2.6, .16, 1.0), timberD, (0, .16, .5)))
    for x in (-1.0, 1.0): ps.append(P(seg((x, .1, .9), (x, -.6, .05), .07, .07, 4), timberD))
    ps.append(P(extrude([(0, 0), (1.0, 0), (0, .6)], 2.6), M('#5a4434'), (1.3, 2.4, -.05), ry=-90))
    return addon('CL_oriel', ps, '2.6 x 3 x 1', 'Timber oriel bay with its own roof.')

ADDONS = [turret_body, turret_cap, dormer, balcony, oriel]

LANDMARKS = [('lumen_ring', lumen_shrine), ('civic_heart', council_hall), ('crown_terraces', noble_manor), ('citadel_spine', spine_gate),
             ('warrenrow', tenement), ('dustveil', covered_market), ('inkward', scriptorium), ('parkside', orangery), ('veinworks', refinery), ('canal', canal_bridge)]

def main(out):
    os.makedirs(out, exist_ok=True); glb_kit.SMOOTH_DEG = 40.0
    for district, fn in LANDMARKS:
        root = fn(); info = write_glb(f'{out}/{root.name}.glb', root, MATS)
        print(district, root.name, info)
    for fn in ADDONS:
        root = fn(); print('addon', root.name, write_glb(f'{out}/{root.name}.glb', root, MATS)['tris'])

if __name__ == '__main__':
    main(sys.argv[1])
