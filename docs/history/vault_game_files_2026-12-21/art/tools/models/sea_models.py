"""Ramiris sea and sky charged fauna v1 (DRAFT, art thread, 2026-12-04): the Azure Expanse creatures from canon (canon.md:
Luminous Koi, Reef Wardens, Azure Drakes, Sky-Whales, Abyssal Sirens, Trench Behemoths) with the codex lines
(data/text/foe_codex.json). Same conventions as world_models: metres, Y up, face +Z, numpy only, one mesh per part
pivoted at its joint, and humanoid bone names so the tools and the game's clip lookups stay the same.

Body plans:
* swimmer (koi, sky whale, behemoth): a horizontal body along Z. Hips = rear body, Spine = mid, Chest = front, Neck and
  Head forward, Jaw = the lower jaw, Tail = the tail stalk and fluke. Arms = pectoral fins (the whale's long wing fins),
  legs = the rear fins. The body rests on Y = 0 (the game lifts it into water or sky).
* drake: the bird plan with membrane wings, a long neck and tail, horns and a snout.
* reef warden: the quadruped with a coral-crusted shell and flipper legs (a great sea turtle that stands in the breaks).
* siren: an upright eel. The torso and long arms rise from the water; the left leg chain is the eel tail lying back on
  the water, the right leg chain is a short fin. Eyeless, a needle-toothed jaw and a glowing lure: a charged beast, not a person.
Charged animals carry glowing marks (emissive), as the Thunderhoof does; living colours, no seams or strings (they are not Cult).
"""
import math
import numpy as np
from glb_kit import *
from level_models import M
import world_models as WM

def _add(B):
    def add(b, *ps): B.setdefault(b, []).extend(ps)
    return add

def fin(poly, t, mat, at, rx=0, ry=0, rz=0): return P(extrude(poly, t), mat, at, rx, ry, rz)

# ------------------------------------------------------------------ swimmers
def swimmer(o):
    """o: L length, r body radius, w width factor, head, c back, c2 belly, fc fin colour, glow, spots [(z, side, y)],
    pec (pectoral fin length), tailfin, jaw (0..1 maw size), plates (back armour), lures, barbels, grooves"""
    L, r = o['L'], o['r']; w = o.get('w', .8); y = r; J = {}
    J['Hips'] = np.array([0, y, -L * .2]); J['Spine'] = np.array([0, y, 0]); J['Chest'] = np.array([0, y, L * .18])
    J['Neck'] = np.array([0, y, L * .3]); J['Head'] = np.array([0, y, L * .36]); J['Jaw'] = np.array([0, y - r * .35, L * .4]); J['Tail'] = np.array([0, y, -L * .38])
    pec = o.get('pec', L * .2)
    for s, sx in (('Left', 1), ('Right', -1)):
        J[s + 'Shoulder'] = J['Chest'] + [sx * r * w * .5, -r * .3, 0]; J[s + 'UpperArm'] = J['Chest'] + [sx * r * w * .9, -r * .45, 0]
        J[s + 'LowerArm'] = J[s + 'UpperArm'] + [sx * pec * .5, -pec * .12, -pec * .12]; J[s + 'Hand'] = J[s + 'LowerArm'] + [sx * pec * .5, -pec * .08, -pec * .2]
        J[s + 'UpperLeg'] = J['Hips'] + [sx * r * w * .6, -r * .5, -L * .02]; J[s + 'LowerLeg'] = J[s + 'UpperLeg'] + [sx * pec * .25, -pec * .05, -pec * .12]
        J[s + 'Foot'] = J[s + 'LowerLeg'] + [sx * pec * .2, -pec * .02, -pec * .15]
    c, c2, fc = M(o['c']), M(o.get('c2', o['c'])), M(o.get('fc', o['c'])); B = {}; add = _add(B)
    glow = M(o['glow'], emit=o['glow']) if o.get('glow') else None
    sx_ = w
    add('Hips', P(seg(J['Tail'], J['Hips'], r * .32, r * .85, 10, sx_, 1), c), P(seg(J['Tail'] + [0, -r * .12, 0], J['Hips'] + [0, -r * .3, 0], r * .2, r * .55, 8, sx_, 1), c2))
    add('Spine', P(seg(J['Hips'], J['Chest'], r * .85, r, 12, sx_, 1), c), P(seg(J['Hips'] + [0, -r * .35, 0], J['Chest'] + [0, -r * .38, 0], r * .55, r * .66, 10, sx_, 1), c2))
    add('Chest', P(ellipsoid(r * w, r, L * .14, 5, 12), c, J['Chest']), P(ellipsoid(r * w * .7, r * .62, L * .12, 4, 10), c2, J['Chest'] + [0, -r * .38, 0]))
    add('Neck', P(seg(J['Chest'], J['Head'], r * .95, r * .8, 12, sx_, 1), c))
    hd = o.get('head', r * 1.1)
    add('Head', P(ellipsoid(hd * w * .8, hd * .8, hd * 1.1, 5, 12), c, J['Head'] + [0, 0, hd * .4]))
    for sx in (1, -1):
        add('Head', P(ellipsoid(hd * .09, hd * .09, hd * .07, 3, 6), M(o.get('eye', '#14100e')), J['Head'] + [sx * hd * .62 * w, hd * .2, hd * .75]))
        if o.get('barbels'): add('Jaw', P(seg(J['Jaw'] + [sx * hd * .3, 0, hd * .35], J['Jaw'] + [sx * hd * .7, -hd * .4, hd * .6], hd * .04, hd * .015, 4), fc))
    jw = o.get('jaw', .3)
    add('Jaw', P(ellipsoid(hd * w * .7, hd * .35 * (1 + jw), hd * 1.0, 4, 10), c2, J['Jaw'] + [0, -hd * .1 * jw, hd * .2]))
    if o.get('teeth'):
        for i in range(9):
            a = -1 + i / 4; add('Jaw', P(prism(4, hd * .05, 0, hd * .3), M('#e8e4da'), J['Jaw'] + [a * hd * .55 * w, hd * .25, hd * (.6 - abs(a) * .3)]))
    # tail stalk and fluke: a vertical fish tail, or a horizontal whale fluke
    tf = o.get('tailfin', r * 1.6); tail_poly = [(0, 0), (tf * .9, -tf * .2), (tf * 1.1, -tf * .9), (tf * .3, -tf * .55), (0, -tf * .4), (-tf * .3, -tf * .55), (-tf * 1.1, -tf * .9), (-tf * .9, -tf * .2)]
    if o.get('fluke'): add('Tail', P(extrude(tail_poly, r * .12), fc, J['Tail'] + [0, 0, r * .3], rx=-90))
    else: add('Tail', P(extrude(tail_poly, r * .06), fc, J['Tail'] + [0, 0, r * .3], rx=-90, rz=90))
    add('Tail', P(seg(J['Tail'] + [0, 0, r * .4], J['Tail'] + [0, 0, -r * .2], r * .32, r * .16, 8, sx_, 1), c))
    # pectoral fins (flat, outward and back) and rear fins
    for s, sx in (('Left', 1), ('Right', -1)):
        ua, la, h = J[s + 'UpperArm'], J[s + 'LowerArm'], J[s + 'Hand']; ch = o.get('pecw', pec * .35)
        add(s + 'UpperArm', P(extrude([(0, 0), (sx * np.linalg.norm(la - ua), -ch * .1), (sx * np.linalg.norm(la - ua), -ch * .9), (0, -ch)], ch * .08), fc, ua + [0, 0, ch * .5], rx=90))
        add(s + 'LowerArm', P(extrude([(0, 0), (sx * np.linalg.norm(h - la), -ch * .2), (sx * np.linalg.norm(h - la) * .9, -ch * .7), (0, -ch * .9)], ch * .07), fc, la + [0, 0, ch * .45], rx=90))
        add(s + 'Hand', P(extrude([(0, 0), (sx * ch * .5, -ch * .3), (0, -ch * .6)], ch * .05), fc, h + [0, 0, ch * .3], rx=90))
        rl, rf = J[s + 'UpperLeg'], J[s + 'LowerLeg']; rc = ch * .6
        add(s + 'UpperLeg', P(extrude([(0, 0), (sx * rc, -rc * .3), (sx * rc * .8, -rc), (0, -rc * .7)], rc * .08), fc, rl + [0, 0, rc * .3], rx=90))
    if o.get('dorsal'): add('Spine', P(extrude([(-o['dorsal'] * .6, 0), (o['dorsal'] * .4, 0), (-o['dorsal'] * .3, o['dorsal'] * .7)], r * .06), fc, J['Spine'] + [0, r * .9, 0], ry=-90))
    for z, side, yy in o.get('spots', []):
        bone = 'Chest' if z > L * .1 else 'Spine' if z > -L * .2 else 'Hips'
        sp = np.array([side * r * w * .8, y + yy * r, z])
        add(bone, P(ellipsoid(r * .22, r * .18, r * .3, 3, 6), M(o['spotC'], emit=o['spotC']) if o.get('spotGlow') else M(o['spotC']), sp))
    if glow:   # charged glow lines along the flanks
        for side in (1, -1):
            add('Spine', P(seg([side * r * w * .92, y + r * .15, -L * .18], [side * r * w * .95, y + r * .2, L * .16], r * .035, r * .035, 4), glow))
            add('Hips', P(seg([side * r * w * .6, y + r * .1, -L * .36], [side * r * w * .88, y + r * .15, -L * .18], r * .03, r * .035, 4), glow))
    for k in range(o.get('plates', 0)):   # back armour
        z = -L * .3 + k * L * .62 / max(1, o['plates'] - 1); bone = 'Chest' if z > L * .1 else 'Spine' if z > -L * .2 else 'Hips'
        add(bone, P(prism(5, r * .3, r * .05, r * .45), M(o.get('plateC', '#2a2a30')), [0, y + r * .85, z], rx=-15))
    for lx, ly, lz, ln in o.get('lures', []):
        base = J['Head'] + [lx * hd, hd * .7, hd * lz]; tip = base + [lx * hd * .3, ln, ln * .5]
        add('Head', P(seg(base, tip, hd * .04, hd * .02, 4), c), P(ellipsoid(hd * .12, hd * .12, hd * .12, 3, 6), M(o['lureC'], emit=o['lureC']), tip))
    if o.get('grooves'):
        for i in range(5): add('Chest', P(box(r * w * .9 - i * r * .08, r * .03, L * .2), M(o['grooves']), J['Chest'] + [0, -r * .92 + i * r * .02, -i * r * .05 - r * .3]))
    return J, B

# ------------------------------------------------------------------ the drake: bird plan, membrane wings, long neck and tail
def drake(o):
    J, B = WM.bird(o); H = o['H']; add = _add(B)
    c, c2, mem, glow = M(o['c']), M(o['c2']), M(o['membrane']), M(o['glow'], emit=o['glow'])
    J['Neck'] = J['Chest'] + [0, H * .14, H * .12]; J['Head'] = J['Neck'] + [0, H * .2, H * .14]; J['Jaw'] = J['Head'] + [0, -H * .04, H * .1]; J['Tail'] = J['Hips'] + [0, 0, -H * .2]
    for b in ('Neck', 'Head', 'Jaw', 'Tail', 'LeftHand', 'RightHand', 'LeftLowerArm', 'RightLowerArm'): B[b] = []
    add('Neck', P(seg(J['Neck'], J['Head'], H * .07, H * .055, 6), c), P(seg(J['Chest'], J['Neck'], H * .1, H * .07, 6), c))
    hc = J['Head']
    add('Head', P(ellipsoid(H * .08, H * .07, H * .1, 4, 8), c, hc), P(prism(6, H * .055, H * .035, H * .16), c, hc + [0, -H * .01, H * .04], rx=90))
    for sx in (1, -1):
        add('Head', P(seg(hc + [sx * H * .05, H * .05, -H * .03], hc + [sx * H * .09, H * .1, -H * .2], H * .025, H * .006, 5), M(o['horn'])),
            P(ellipsoid(H * .018, H * .018, H * .014, 3, 5), M(o['glow'], emit=o['glow']), hc + [sx * H * .06, H * .03, H * .07]))
    add('Jaw', P(prism(6, H * .045, H * .025, H * .14, sz=.6), c2, J['Jaw'] + [0, -H * .02, 0], rx=90))
    add('Tail', P(seg(J['Tail'], J['Tail'] + [0, -H * .05, -H * .75], H * .07, H * .015, 6), c), P(extrude([(0, 0), (H * .1, -H * .08), (0, -H * .2), (-H * .1, -H * .08)], H * .015), mem, J['Tail'] + [0, -H * .05, -H * .78], rx=90))
    for s, sx in (('Left', 1), ('Right', -1)):
        la, h = J[s + 'LowerArm'], J[s + 'Hand']; span = o['span']; ch = H * .5
        add(s + 'LowerArm', P(seg(la, h, H * .025, H * .02, 5), c), P(extrude([(0, 0), (sx * abs(h[0] - la[0]), 0), (sx * abs(h[0] - la[0]) * .8, -ch), (0, -ch * .8)], H * .01), mem, la + [0, 0, 0], rx=90))
        for k, t in enumerate((.0, .45, .9)):   # finger bones out to the trailing edge
            add(s + 'Hand', P(seg(h, h + [sx * span * (.12 + .06 * k), 0, -ch * (.3 + .3 * t)], H * .015, H * .006, 4), c))
        add(s + 'Hand', P(extrude([(0, 0), (sx * span * .22, -ch * .1), (sx * span * .16, -ch * .6), (0, -ch * .75)], H * .01), mem, h, rx=90))
    for side in (1, -1): add('Spine', P(seg(J['Hips'] + [side * H * .1, H * .08, 0], J['Chest'] + [side * H * .1, H * .1, 0], H * .012, H * .012, 4), glow))
    return J, B

# ------------------------------------------------------------------ the reef warden: quadruped with a shell
def reef_warden(o):
    J, B = WM.quad(o); add = _add(B); g = o['g']
    shell, coral, coral2, glow = M(o['shell']), M('#e8806a'), M('#d8b8f0'), M('#5ae0d0', emit='#5ae0d0')
    ctr = (J['Hips'] + J['Chest']) / 2 + [0, g * .55, 0]; span = float(np.linalg.norm(J['Chest'] - J['Hips']))
    add('Spine', P(ellipsoid(g * 1.75, g * 1.35, span * .8, 6, 14), shell, ctr + [0, g * .15, -span * .1]), P(ellipsoid(g * 1.85, g * .3, span * .9, 3, 14), M(o['c2']), ctr + [0, -g * .55, 0]))
    rng = np.random.default_rng(7)
    for i in range(16):
        a, b = rng.uniform(-.8, .8), rng.uniform(-.7, .7); p = ctr + [a * g * 1.3, g * (1.4 - .9 * (a * a + b * b)), b * span * .6 - span * .1]
        add('Spine', P(prism(5, g * rng.uniform(.1, .18), 0, g * rng.uniform(.35, .7)), coral if i % 3 else coral2, p, rx=b * 30, rz=-a * 30))
    for i in range(3): add('Spine', P(seg(ctr + [-g * 1.34, g * 1.17, -span * .38 + i * span * .28], ctr + [g * 1.34, g * 1.17, -span * .38 + i * span * .28], g * .04, g * .04, 4), glow))
    for s in ('Left', 'Right'):   # flipper fronts
        sx = 1 if s == 'Left' else -1; h = J[s + 'Hand']
        add(s + 'Hand', P(extrude([(0, 0), (sx * g * 1.1, -g * .15), (sx * g * 1.0, -g * .5), (0, -g * .45)], g * .1), M(o['c']), h + [0, g * .15, g * .2], rx=90))
    return J, B

# ------------------------------------------------------------------ the siren: an upright eel
def siren(o):
    H = o['H']; J = {}
    J['Hips'] = np.array([0, H * .3, 0]); J['Spine'] = J['Hips'] + [0, H * .2, H * .02]; J['Chest'] = J['Spine'] + [0, H * .22, H * .04]
    J['Neck'] = J['Chest'] + [0, H * .12, H * .03]; J['Head'] = J['Neck'] + [0, H * .1, H * .04]; J['Jaw'] = J['Head'] + [0, -H * .05, H * .06]; J['Tail'] = J['Hips'] + [0, -H * .1, -H * .3]
    for s, sx in (('Left', 1), ('Right', -1)):
        J[s + 'Shoulder'] = J['Chest'] + [sx * H * .06, H * .06, 0]; J[s + 'UpperArm'] = J['Chest'] + [sx * H * .15, H * .06, 0]
        J[s + 'LowerArm'] = J[s + 'UpperArm'] + [sx * H * .04, -H * .26, 0]; J[s + 'Hand'] = J[s + 'LowerArm'] + [sx * H * .02, -H * .26, H * .04]
    J['LeftUpperLeg'] = J['Hips'] + [0, -H * .12, -H * .05]; J['LeftLowerLeg'] = J['LeftUpperLeg'] + [0, -H * .12, -H * .35]; J['LeftFoot'] = J['LeftLowerLeg'] + [0, -H * .02, -H * .45]
    J['RightUpperLeg'] = J['Hips'] + [0, -H * .05, H * .05]; J['RightLowerLeg'] = J['RightUpperLeg'] + [0, -H * .05, H * .05]; J['RightFoot'] = J['RightLowerLeg'] + [0, -H * .03, H * .03]
    c, c2, fc, glow, tooth = M(o['c']), M(o['c2']), M(o['fin']), M(o['glow'], emit=o['glow']), M('#e8e4da'); B = {}; add = _add(B)
    add('Hips', P(seg(J['LeftUpperLeg'], J['Spine'], H * .1, H * .09, 8), c))
    add('Spine', P(seg(J['Spine'], J['Chest'], H * .09, H * .1, 8, 1.1, .8), c), P(seg(J['Spine'] + [0, 0, H * .05], J['Chest'] + [0, 0, H * .06], H * .05, H * .06, 6), c2))
    add('Chest', P(ellipsoid(H * .13, H * .1, H * .08, 4, 8), c, J['Chest']), P(extrude([(0, 0), (H * .05, -H * .02), (0, -H * .5), (-H * .03, -H * .3)], H * .012), fc, J['Chest'] + [0, H * .12, -H * .07], ry=90))
    add('Neck', P(seg(J['Neck'], J['Head'], H * .045, H * .04, 6), c))
    hc = J['Head']
    add('Head', P(ellipsoid(H * .065, H * .07, H * .11, 4, 8), c, hc + [0, H * .01, H * .02]), P(extrude([(0, 0), (H * .03, H * .02), (H * .02, H * .14), (0, H * .1)], H * .01), fc, hc + [0, H * .05, -H * .04], ry=90))
    lure = hc + [0, H * .22, H * .14]
    add('Head', P(seg(hc + [0, H * .06, 0], hc + [0, H * .2, H * .06], H * .012, H * .008, 4), c), P(seg(hc + [0, H * .2, H * .06], lure, H * .008, H * .006, 4), c),
        P(ellipsoid(H * .03, H * .03, H * .03, 3, 6), glow, lure))
    add('Jaw', P(ellipsoid(H * .06, H * .03, H * .1, 3, 8), c2, J['Jaw'] + [0, 0, H * .02]))
    for i in range(7):
        a = -1 + i / 3; add('Jaw', P(prism(4, H * .006, 0, H * .035), tooth, J['Jaw'] + [a * H * .045, H * .02, H * (.1 - abs(a) * .04)]))
    for s, sx in (('Left', 1), ('Right', -1)):
        add(s + 'UpperArm', P(seg(J[s + 'UpperArm'], J[s + 'LowerArm'], H * .035, H * .028, 6), c), P(ellipsoid(H * .012, H * .012, H * .012, 3, 5), glow, J[s + 'UpperArm'] + [sx * H * .03, -H * .12, H * .02]))
        add(s + 'LowerArm', P(seg(J[s + 'LowerArm'], J[s + 'Hand'], H * .028, H * .02, 6), c), P(ellipsoid(H * .012, H * .012, H * .012, 3, 5), glow, J[s + 'LowerArm'] + [sx * H * .02, -H * .12, H * .02]))
        h = J[s + 'Hand']
        add(s + 'Hand', P(extrude([(0, 0), (sx * H * .05, -H * .03), (sx * H * .03, -H * .1), (0, -H * .09)], H * .008), fc, h, ry=0))
        for k in range(4): add(s + 'Hand', P(seg(h, h + [sx * H * (.01 + .014 * k), -H * .12, H * .02], H * .007, H * .002, 4), c2))
        add(s + 'Shoulder', P(ellipsoid(H * .04, H * .035, H * .04, 3, 6), c, J[s + 'UpperArm']))
    add('LeftUpperLeg', P(seg(J['LeftUpperLeg'], J['LeftLowerLeg'], H * .1, H * .08, 8), c))
    add('LeftLowerLeg', P(seg(J['LeftLowerLeg'], J['LeftFoot'], H * .08, H * .04, 8), c), P(extrude([(0, 0), (H * .02, 0), (0, -H * .45), (-H * .02, -H * .2)], H * .008), fc, J['LeftLowerLeg'] + [0, H * .07, 0], rx=-80, ry=90))
    add('LeftFoot', P(extrude([(0, 0), (H * .12, -H * .05), (0, -H * .2), (-H * .12, -H * .05)], H * .01), fc, J['LeftFoot'], rx=-90, rz=90))
    add('Tail', P(seg(J['Tail'] + [0, 0, H * .1], J['Tail'] + [0, 0, -H * .05], H * .03, H * .02, 4), c))   # a small rear fin
    for i in range(6):
        t = i / 5; p = J['LeftUpperLeg'] + (J['LeftFoot'] - J['LeftUpperLeg']) * t; bone = 'LeftUpperLeg' if t < .3 else 'LeftLowerLeg'
        for sx in (1, -1): add(bone, P(ellipsoid(H * .012, H * .012, H * .012, 3, 5), glow, p + [sx * H * (.08 - t * .04), H * .03, 0]))
    return J, B

# ------------------------------------------------------------------ the veil phantom: a pale drifting ray of bone and rags
def phantom(o):
    J, B = swimmer(o); add = _add(B); L, r = o['L'], o['r']
    rag, bone, ward, dark = M(o['rag']), M(o['bone']), M(o['ward'], emit=o['ward']), M('#0e0c10')
    hd = o['head']; hc = J['Head']
    B['Head'] = [P(ellipsoid(hd * .55, hd * .5, hd * .9, 4, 10), bone, hc + [0, 0, hd * .3]), P(prism(6, hd * .5, hd * .2, hd * .5), bone, hc + [0, hd * .15, -hd * .1], rx=-70)]
    for sx in (1, -1): add('Head', P(ellipsoid(hd * .14, hd * .17, hd * .1, 3, 6), dark, hc + [sx * hd * .26, hd * .08, hd * 1.05]))   # hollow sockets
    for i in range(5): add('Jaw', P(prism(4, hd * .04, 0, hd * .35), bone, J['Jaw'] + [(-1 + i / 2) * hd * .3, -hd * .1, hd * .7], rx=180))
    add('Chest', P(prism(4, r * .45, 0, r * .9), ward, J['Chest'] + [0, -r * .05, 0]), P(prism(4, r * .45, 0, r * .9), ward, J['Chest'] + [0, -r * .05, 0], rx=180))   # the fixed Dawnlight ward
    for k in range(5): add('Spine', P(seg([-r * .9, r * (1.1 + .02 * k), -L * .15 + k * L * .07], [r * .9, r * (1.1 + .02 * k), -L * .15 + k * L * .07], r * .05, r * .05, 4), bone))   # ribs through the skin
    rng = np.random.default_rng(3)
    for s, sx in (('Left', 1), ('Right', -1)):   # tattered veils hanging off the wing fins
        for bone_, n in ((s + 'LowerArm', 3), (s + 'Hand', 2), (s + 'UpperArm', 2)):
            base = J[bone_]
            for k in range(n):
                p = base + [sx * rng.uniform(.1, .9) * o['pec'] * .25, -r * .1, -rng.uniform(.0, .5) * o['pecw']]; ln = rng.uniform(.6, 1.4) * r * 2.2
                add(bone_, P(extrude([(0, 0), (r * .35, 0), (r * .25, -ln), (r * .1, -ln * .8), (-r * .05, -ln * 1.05)], r * .02), rag, p, ry=rng.uniform(-30, 30)))
    for k in range(4): add('Tail', P(extrude([(0, 0), (r * .2, 0), (0, -r * 3.2)], r * .02), rag, J['Tail'] + [(-1.5 + k) * r * .2, 0, -r * .2], rx=-60))
    return J, B

# ------------------------------------------------------------------ the barnacle hulk: a rock until struck
def barnacle_hulk(o):
    J, B = WM.quad(o); add = _add(B); g = o['g']
    rock, rock2, barn, flesh, claw = M(o['rock']), M(o['rock2']), M('#c8c0b0'), M(o['flesh']), M(o['claw'])
    B['Head'] = []; B['Jaw'] = []; B['Neck'] = []
    ctr = (J['Hips'] + J['Chest']) / 2 + [0, g * .35, 0]; span = float(np.linalg.norm(J['Chest'] - J['Hips']))
    rng = np.random.default_rng(11)
    add('Spine', P(ellipsoid(g * 1.9, g * 1.25, span * .95, 5, 12), rock, ctr))
    for i in range(9):   # lumps so the shell reads as a boulder
        p = ctr + [rng.uniform(-1.3, 1.3) * g, rng.uniform(.3, .9) * g, rng.uniform(-.7, .7) * span]
        add('Spine', P(ellipsoid(g * rng.uniform(.5, .9), g * rng.uniform(.4, .7), g * rng.uniform(.5, .9), 3, 7), rock2 if i % 2 else rock, p))
    for i in range(26):
        a, b = rng.uniform(-1, 1), rng.uniform(-1, 1); p = ctr + [a * g * 1.4, g * (1.2 - .5 * (a * a + b * b)), b * span * .75]
        add('Spine', P(prism(6, g * .1, g * .05, g * .14), barn, p, rx=b * 35, rz=-a * 35))
    add('Spine', P(ellipsoid(g * 1.7, g * .45, span * .85, 3, 12), flesh, ctr + [0, -g * .75, 0]))   # the soft underside: hit what isn't shell
    hc = J['Head'] + [0, -g * .2, -g * .1]
    add('Head', P(ellipsoid(g * .6, g * .35, g * .45, 3, 8), flesh, hc))
    for sx in (1, -1):
        add('Head', P(seg(hc + [sx * g * .2, g * .2, g * .1], hc + [sx * g * .32, g * .6, g * .2], g * .05, g * .04, 5), flesh), P(ellipsoid(g * .08, g * .08, g * .08, 3, 5), M('#d8c060', emit='#a89030'), hc + [sx * g * .32, g * .62, g * .2]))
        for k in range(3): add('Jaw', P(seg(J['Jaw'] + [sx * g * (.06 + .06 * k), -g * .1, g * .1], J['Jaw'] + [sx * g * (.1 + .08 * k), -g * .4, g * .25], g * .03, g * .01, 4), flesh))
    for s, sx in (('Left', 1), ('Right', -1)):   # the claws: heavy, barnacled, one bigger
        k = 1.7 if s == 'Right' else 1.25; h = J[s + 'Hand']
        B[s + 'Hand'] = [P(ellipsoid(g * .42 * k, g * .3 * k, g * .55 * k, 4, 8), claw, h + [0, g * .3, g * .45 * k]),
                         P(prism(5, g * .14 * k, 0, g * .6 * k), claw, h + [sx * g * .1, g * .38, g * .85 * k], rx=90),
                         P(prism(5, g * .1 * k, 0, g * .5 * k), claw, h + [-sx * g * .08, g * .18, g * .8 * k], rx=80),
                         P(prism(6, g * .07, g * .04, g * .1), barn, h + [0, g * .58 * k, g * .4])]
        add(s + 'LowerArm', P(seg(J[s + 'LowerArm'], h + [0, g * .3, 0], g * .16 * k, g * .2 * k, 6), claw))
    return J, B

SEA = [   # id, name, kind, params, note (codex)
    ('luminous_koi', 'Luminous koi', 'swim', dict(L=.75, r=.09, w=.75, head=.08, c='#f4efe6', c2='#fbf7ee', fc='#f8f0e0', jaw=.1, pec=.16, pecw=.08, tailfin=.11, barbels=1, dorsal=.1,
                                                 spotC='#ffd27a', spotGlow=1, spots=[(.2, 1, .5), (.05, -1, .6), (-.1, 1, .3), (-.25, -1, .4), (.25, -1, .2)], glow='#FFE296'),
     'Shallows. White with glowing gold patches; long flowing fins. Fishers find them at night by their glow (fish_glow).'),
    ('reef_warden', 'Reef warden', 'reef', dict(L=2.0, H=.7, g=.6, c='#6a8a7a', c2='#c8c0a0', shell='#5a4a3a', neck=.55, head=.4, ears=0, tail=.25, tail_r=.2, leg=.2, hoof='#4a5a50'),
     'Guards the reef breaks. A great sea turtle with a coral-crusted shell and glowing tide lines. Aqua calms it: it sinks into its shell.'),
    ('azure_drake', 'Azure drake', 'drake', dict(H=1.6, span=4.2, c='#245CDC', c2='#9AB8F0', headC='#245CDC', neckC='#245CDC', beak='#1a2a5a', membrane='#5a86e0', horn='#e8e0d0', glow='#9ae8ff'),
     'Flies low over the Veils at dusk. Dives from the air; dodge the dive and strike as it climbs.'),
    ('sky_whale', 'Sky whale', 'swim', dict(L=24, r=2.4, w=.9, head=2.6, c='#7a8aa8', c2='#e8eef4', fc='#8a9ab8', jaw=.15, pec=9.0, pecw=2.6, tailfin=4.2, fluke=1, grooves='#c8d0dc',
                                            spotC='#d8dce4', spots=[(6, 1, .7), (2, -1, .8), (-3, 1, .6), (-7, -1, .7)], glow='#9ae8ff'),
     'Swims the sky on calm days. Never hunted (a sight, not a target). Long wing fins and soft glowing seams.'),
    ('abyssal_siren', 'Abyssal siren', 'siren', dict(H=2.4, c='#7a8a86', c2='#a8b4ae', fin='#3a4a52', glow='#7fe8ff'),
     'Abyssal Graveyard only. An eyeless eel that rises from the drowned dark; its song and lure draw you toward it.'),
    ('trench_behemoth', 'Trench behemoth', 'swim', dict(L=32, r=4.2, w=1.0, head=5.2, c='#2e3848', c2='#4a4252', fc='#343a4a', eye='#c8e8f0', jaw=1.0, teeth=1, pec=8.0, pecw=4.5, tailfin=6.0,
                                                        plates=9, plateC='#2a2a34', lureC='#3FE0B0', lures=[(-.3, .2, .3, 3.5), (.35, .1, .1, 4.5), (0, 0, -.3, 2.5)],
                                                        spotC='#3FE0B0', spotGlow=1, spots=[(z, s, .1) for z in (-8, -4, 0, 4, 8) for s in (1, -1)]),
     'One, in the deepest water of the Abyssal Graveyard. A set piece: more a place than a foe. Armoured back, a vast maw, three lures.'),
    # v1.1 (12/04): the last two Azure Expanse creatures from canon
    ('veil_phantom', 'Veil phantom', 'phantom', dict(L=3.0, r=.32, w=1.6, head=.36, c='#c8c4b8', c2='#a8aca8', fc='#b8b8b0', jaw=.2, pec=2.4, pecw=1.2, tailfin=.3, rag='#9aa0a0',
                                                     bone='#e0dccc', ward='#FFE296'),
     'A pale shape in the Deeps at night: a drifting ray of bone and rags with hollow sockets and ribs through its skin. Its ward is fixed (Dawnlight, the glowing gold core); Draw or Pyre answer it.'),
    ('barnacle_hulk', 'Barnacle hulk', 'hulk', dict(L=1.9, H=.75, g=.62, c='#6a3a38', c2='#4a2a2a', rock='#5a5650', rock2='#4a4642', flesh='#7a4a48', claw='#5e5248', neck=.2, head=.4, ears=0, tail=.1, leg=.12, hoof='#3a3230'),
     'Looks like a rock until struck. A crab-thing under a barnacled boulder: two claws (the right one bigger), eye stalks, a soft red underside. Its shell turns blades: hit what isn\'t shell.'),
]

def build_sea():
    out = []
    for id, name, kind, o, note in SEA:
        J, B = {'swim': swimmer, 'drake': drake, 'reef': reef_warden, 'siren': siren, 'phantom': phantom, 'hulk': barnacle_hulk}[kind](o)
        V = np.vstack([p.V for ps in B.values() for p in ps])
        out.append(dict(id=id, name=name, kind=kind, J=J, note=note, height_m=round(float(V[:, 1].max()), 2), length_m=round(float(np.ptp(V[:, 2])), 2),
                        root=WM.q_assemble(id, J, B, {'kind': kind, 'rig': 'humanoid bone names (fins and wings = arms and legs) + Tail, Jaw', 'note': note})))
    return out

# ------------------------------------------------------------------ clips (A poses on these rigs; the AI thread's pose words)
def sea_clips(id, kind):
    import anim_cast as AC
    A, clip, f = AC.A, AC.clip, AC.f; out = []
    if kind == 'phantom':
        out += sea_clips(id, 'swim')
        i1 = A(tl=(0, 8, 0), lua=(0, 0, 14), rua=(0, 0, -14), lla=(0, 0, 10), rla=(0, 0, -10), plant=False)
        wrap = A(i1, sp=20, nk=-20, lua=(0, -50, -40), rua=(0, 50, 40), lla=(0, -40, -30), rla=(0, 40, 30), jw=30, root=(0, -.6, 1.8))
        out.append(clip(f'WL_{id}_attack', [(0, i1), (.7, A(i1, sp=-15, nk=20, lua=(0, 0, 50), rua=(0, 0, -50), jw=25)), (1.0, wrap), (1.8, A(wrap, jw=0)), (2.4, A(i1, root=(0, -.6, 1.8)))],
                        [('glint_start', .7 - f(6)), ('hit', 1.0)], note='Spreads its wings, then drops on you and wraps them shut (a perilous grab: dodge out).'))
        out.append(clip(f'WL_{id}_ward', [(0, i1), (1.0, A(i1, sp=-6, lua=(0, 0, 30), rua=(0, 0, -30))), (2.0, i1)], [('ward_pulse', 1.0)], loop=True, note='The Dawnlight core pulses; its ward never changes.'))
        return out
    if kind == 'hulk':
        out += AC.quad_clips(id, 'quad'); out = [c for c in out if not c['name'].endswith(('_attack', '_lie', '_hunker'))]
        rock = A(lua=75, lla=-150, rua=75, rla=-150, lul=70, lll=-140, rul=70, rll=-140, nk=-40, drop=.34)
        out.append(clip(f'WL_{id}_dormant', [(0, rock), (4.0, rock)], loop=True, note='A rock: legs, claws and stalks drawn in. Lie and hunker play this.'))
        out.append(clip(f'WL_{id}_lie', [(0, rock), (4.0, rock)], loop=True)); out.append(clip(f'WL_{id}_hunker', [(0, rock), (4.0, rock)], loop=True))
        up = A(nk=10, lua=-20, rua=-20)
        out.append(clip(f'WL_{id}_wake', [(0, rock), (.25, A(rock, drop=.25, sp=(0, 0, 6))), (.8, A(up, lua=(-60, 0, 20), rua=(-60, 0, -20), lla=40, rla=40)), (1.2, up)], [('woke', .25)], note='Struck, it heaves up out of the rock and spreads its claws.'))
        slam = A(lua=(-110, 0, 10), rua=(-120, 0, -10), lla=20, rla=20, sp=-10, nk=-10)
        out.append(clip(f'WL_{id}_attack', [(0, up), (.55, slam), (.8, A(lua=20, rua=30, lla=10, rla=10, sp=8, nk=10, root=(0, 0, .4))), (1.5, A(up, root=(0, 0, .4)))],
                        [('glint_start', .55 - f(6)), ('hit', .8)], note='Raises both claws and hammers them down (an ordinary tell).'))
        guard = A(lua=(-40, 0, -30), rua=(-40, 0, 30), lla=90, rla=90, nk=-30, drop=.1)
        out.append(clip(f'WL_{id}_guard', [(0, up), (.2, guard), (1.5, guard)], [('shell_up', .2)], note='Claws over its face, shell to you: blades glance off. Go round, or turn it over.'))
        return out
    if kind == 'swim':
        big = id in ('sky_whale', 'trench_behemoth'); k = .45 if big else 1.0; T = 4.0 if big else 1.0
        if id == 'sky_whale':   # the whale beats its fins and its fluke up and down (rx), it does not swish
            def wave(a, fins, sp=0): return (A(tl=a, sp=-a * .3, nk=a * .15, lua=(0, 0, fins), rua=(0, 0, -fins), lla=(0, 0, fins * .5), rla=(0, 0, -fins * .5), plant=False, root=(0, sp, 0)),
                                             A(tl=-a, sp=a * .3, nk=-a * .15, lua=(0, 0, -fins), rua=(0, 0, fins), lla=(0, 0, -fins * .5), rla=(0, 0, fins * .5), plant=False, root=(0, -sp, 0)))
        else:
            def wave(a, fins, sp=0): return (A(tl=(0, a * 1.6, 0), hp=(0, 0, 0), sp=(0, -a * .5, 0), nk=(0, a * .3, 0), lua=(0, -fins, fins * .4), rua=(0, fins, -fins * .4), lul=(0, -fins * .5, 0), rul=(0, fins * .5, 0), plant=False),
                                             A(tl=(0, -a * 1.6, 0), hp=(0, 0, 0), sp=(0, a * .5, 0), nk=(0, -a * .3, 0), lua=(0, fins, -fins * .4), rua=(0, -fins, fins * .4), lul=(0, fins * .5, 0), rul=(0, -fins * .5, 0), plant=False))
        i1, i2 = wave(8 * k, 10, .3 if big else 0); out.append(clip(f'WL_{id}_idle', [(0, i1), (T * 1.5, i2), (T * 3, i1)], loop=True, note='Hanging in the water (or sky), fins sculling.'))
        s1, s2 = wave(16 * k, 18, .5 if big else 0); out.append(clip(f'WL_{id}_swim', [(0, s1), (T * .6, s2), (T * 1.2, s1)], loop=True, note='Cruising; drive the root from the speed.'))
        r1, r2 = wave(26 * k, 26, .8 if big else 0); out.append(clip(f'WL_{id}_run', [(0, r1), (T * .25, r2), (T * .5, r1)], loop=True, note='Bolting away (flee).'))
        g1 = A(i1, nk=25 if id != 'sky_whale' else 6, hd=10, jw=(14 if id == 'luminous_koi' else 6)); out.append(clip(f'WL_{id}_graze', [(0, i1), (T * .6, g1), (T * 1.2, A(g1, jw=0)), (T * 1.8, g1), (T * 2.6, i1)], loop=True, note='Nosing at the bottom (or the clouds), mouth working.'))
        rest = A(i1, tl=(0, 0, 0) if id != 'sky_whale' else -4, lua=(0, -30, 20), rua=(0, 30, -20), drop=.02 if not big else .5)
        out.append(clip(f'WL_{id}_lie', [(0, rest), (T * 2, A(rest, tl=(0, 4, 0) if id != 'sky_whale' else -6)), (T * 4, rest)], loop=True, note='Resting still at night, fins folded.'))
        hk = A(rest, sp=(0, 18, 0), tl=(0, 30, 0), nk=(0, 12, 0)) if id != 'sky_whale' else A(rest, sp=-6, nk=-8, tl=10)
        out.append(clip(f'WL_{id}_hunker', [(0, hk), (T, A(hk, nk=(0, 16, 0) if id != 'sky_whale' else -10)), (T * 2, hk)], loop=True, note='Curled and tucked against a storm.' if id != 'sky_whale' else 'Head down, riding out the weather.'))
        sn = A(i1, lua=(0, 0, 40), rua=(0, 0, -40)); out.append(clip(f'WL_{id}_stun', [(0, sn), (.06, A(sn, sp=(0, 0, 10))), (.12, A(sn, sp=(0, 0, -10))), (.18, sn)], loop=True, note='Shocked: fins flared, the body shuddering.'))
        out.append(clip(f'WL_{id}_hurt', [(0, i1), (.12 * (2 if big else 1), A(i1, sp=(0, 20, 0), tl=(0, -30, 0) if id != 'sky_whale' else 20, hd=-10)), (.6 * (2 if big else 1), i1)]))
        dn = A(hp=(0, 0, 170), lua=(0, 0, 30), rua=(0, 0, -30), plant=False, root=(0, -.6 * (8 if big else 1), 0))
        out.append(clip(f'WL_{id}_fall', [(0, i1), (T * .8, dn), (T * 2, dn)], [('down', T * .8)], note='Rolls belly-up and sinks (or drifts down). No blood.'))
        if id == 'trench_behemoth':
            gape = A(i1, nk=-10, hd=-14, jw=40); bite = A(i1, nk=8, hd=6, jw=0, root=(0, 0, 6))
            out.append(clip(f'WL_{id}_attack', [(0, i1), (2.0, gape), (2.4, bite), (4.0, A(i1, root=(0, 0, 6)))], [('glint_start', 2.0 - f(12)), ('hit', 2.4)], note='The maw: a long gape (the rhythm to learn) and a 6 m lunge.'))
            out.append(clip(f'WL_{id}_lure', [(0, i1), (2.0, A(i1, hd=-6, jw=10)), (4.0, i1)], [('lure_pulse', 1.0), ('lure_pulse', 3.0)], loop=True, note='The three lures pulse; the body goes still.'))
    elif kind == 'drake':
        base = AC.quad_clips(id, 'bird'); out += base
        gl = A(lua=(0, 0, 0), rua=(0, 0, 0), lul=40, rul=40, lll=-60, rll=-60, plant=False)
        dive = A(gl, sp=40, nk=-10, lua=(0, 0, -20), rua=(0, 0, 20), lla=(0, -40, 0), rla=(0, 40, 0), lul=-30, rul=-30, lll=60, rll=60)
        climb = A(gl, sp=-30, nk=20, lua=(0, 0, 50), rua=(0, 0, -50))
        out.append(clip(f'WL_{id}_attack', [(0, gl), (.6, A(gl, sp=-15, nk=15, jw=20)), (1.0, dive), (1.3, A(dive, jw=30, root=(0, -2, 3))), (1.8, A(climb, root=(0, 0, 5)))],
                        [('glint_start', .6), ('hit', 1.3)], note='The dive: rears and screams, folds its wings, drops 2 m along 3 m, then climbs (the opening).'))
        out.append(clip(f'WL_{id}_hurt', [(0, gl), (.12, A(gl, sp=20, nk=-20, lua=(0, 0, 50), rua=(0, 0, -50))), (.6, gl)]))
        dn = A(gl, sp=(30, 0, 70), lua=(0, 0, 60), rua=(0, 0, -10), root=(0, -1.0, 0))
        out.append(clip(f'WL_{id}_fall', [(0, gl), (.8, dn), (1.6, dn)], [('down', .8)], note='Spins down and lies on one wing. No blood.'))
        for c in out:
            if c['name'] == f'WL_{id}_flap': c['meta']['note'] = 'Also its fly and run.'
    elif kind == 'reef':
        out += AC.quad_clips(id, 'quad')
        calm = A(nk=-60, hd=40, lua=-30, rua=-30, lul=30, rul=30, drop=.25)
        out.append(clip(f'WL_{id}_calm', [(0, A(nk=8)), (1.2, calm), (4.0, A(calm, nk=-62))], loop=False, note='Aqua answers it: head and flippers draw in and it settles on the reef.'))
        slam = A(lua=-80, rua=-80, lla=10, rla=10, nk=-30, sp=-10, drop=-.15)
        out.append(clip(f'WL_{id}_slam', [(0, A(nk=8)), (.7, slam), (.95, A(lua=30, rua=30, nk=10, sp=10, drop=.1)), (1.8, A(nk=8))], [('glint_start', .7 - f(6)), ('hit', .95)],
                        note='Rears and drops its whole front on the water: a wave and a heavy hit (an ordinary tell).'))
    elif kind == 'siren':
        idle = A(sp=(0, 0, 4), ch=(0, 0, -4), hd=(0, 12, 0), lua=(0, 0, 10), rua=(0, 0, -10), lll=(0, 10, 0), plant=False)
        sway = A(idle, sp=(0, 0, -4), ch=(0, 0, 4), hd=(0, -12, 0), lll=(0, -10, 0))
        out.append(clip(f'WL_{id}_idle', [(0, idle), (2.0, sway), (4.0, idle)], loop=True, note='Risen from the water, swaying, the lure bobbing.'))
        w1 = A(idle, lul=(0, 15, 0), lll=(0, -25, 0), lf=(0, 30, 0)); w2 = A(idle, lul=(0, -15, 0), lll=(0, 25, 0), lf=(0, -30, 0))
        for n, T in (('walk', 1.2), ('swim', 1.2), ('run', .6)):
            out.append(clip(f'WL_{id}_{n}', [(0, w1), (T / 2, w2), (T, w1)], loop=True, note='The tail drives it through the water.'))
        sing = A(idle, sp=-10, nk=-20, hd=-15, jw=30, lua=(0, 0, 50), rua=(0, 0, -50), lla=-30, rla=-30)
        out.append(clip(f'WL_{id}_sing', [(0, idle), (.8, sing), (3.2, A(sing, hd=(-18, 10, 0))), (4.0, idle)], [('song_start', .8), ('song_end', 3.2)], loop=True,
                        note='The song: head back, jaw wide, arms open; the pull toward it runs while it sings.'))
        lunge = A(idle, sp=30, nk=10, jw=35, lua=(-120, 0, 30), rua=(-120, 0, -30), lla=-20, rla=-20, root=(0, 0, 1.4))
        out.append(clip(f'WL_{id}_attack', [(0, idle), (.45, A(idle, sp=-20, lua=(-160, 0, 40), rua=(-160, 0, -40), jw=20)), (.65, lunge), (1.3, A(idle, root=(0, 0, 1.4)))],
                        [('glint_start', .45 - f(6)), ('hit', .65)], note='Rears back, then lunges 1.4 m and rakes with both claws.'))
        out.append(clip(f'WL_{id}_hurt', [(0, idle), (.12, A(idle, sp=-20, hd=20, jw=20)), (.6, idle)]))
        sn = A(idle, lua=(0, 0, 70), rua=(0, 0, -70), jw=25); out.append(clip(f'WL_{id}_stun', [(0, sn), (.06, A(sn, sp=(0, 0, 8))), (.12, A(sn, sp=(0, 0, -8))), (.18, sn)], loop=True, note='Shocked: arms flung out, twitching.'))
        low = A(sp=50, ch=30, nk=-20, lua=(-40, 0, 20), rua=(-40, 0, -20), lla=-60, rla=-60, drop=.5, plant=False)
        out.append(clip(f'WL_{id}_lie', [(0, low), (2.0, A(low, hd=(0, 15, 0))), (4.0, low)], loop=True, note='Sunk low with only the lure showing.'))
        out.append(clip(f'WL_{id}_hunker', [(0, low), (1.5, A(low, sp=55)), (3.0, low)], loop=True))
        dn = A(sp=80, ch=20, nk=-30, lua=(-90, 0, 40), rua=(-90, 0, -40), drop=1.2, plant=False)
        out.append(clip(f'WL_{id}_fall', [(0, idle), (.7, dn), (1.6, dn)], [('down', .7)], note='Falls forward into the water; the lure goes dark. No blood.'))
    return out

WORDS = ['idle', 'walk', 'graze', 'run', 'fly', 'lie', 'hunker', 'stun', 'slip', 'swim', 'attack', 'hurt', 'fall']
def cast_row(id, kind, names):
    """the cast_map.json wildlife row: every pose word to a clip this body has"""
    has = lambda n: f'WL_{id}_{n}' in names
    pick = {'swim': {'walk': 'swim', 'fly': 'swim', 'slip': 'stun'}, 'drake': {'idle': 'perch', 'fly': 'flap', 'run': 'flap', 'swim': 'flap', 'slip': 'stun'},
            'reef': {}, 'siren': {'fly': 'swim', 'slip': 'stun', 'graze': 'idle'}, 'phantom': {'walk': 'swim', 'fly': 'swim', 'slip': 'stun'}, 'hulk': {}}[kind]
    row = {'set': 'wl_' + id}
    for w in WORDS + (['glide', 'flap', 'perch'] if kind == 'drake' else []) + (['calm', 'slam'] if kind == 'reef' else []) + (['sing'] if kind == 'siren' else []) + (['ward'] if kind == 'phantom' else []) + (['dormant', 'wake', 'guard'] if kind == 'hulk' else []) + (['lure'] if id == 'trench_behemoth' else []):
        c = pick.get(w, w)
        if has(c): row[w] = f'WL_{id}_{c}'
    if id == 'sky_whale': row['fly'] = f'WL_{id}_swim'
    return row

def main(out):
    """writes <out>/anim/wl_<id>_anims.glb and adds the sets to <out>/anim/clips_cast.json (kept as it is otherwise)"""
    import os, json, anim_cast as AC
    os.makedirs(out + '/anim', exist_ok=True); mp = out + '/anim/clips_cast.json'
    man = json.load(open(mp)) if os.path.exists(mp) else {'fps': 60, 'interpolation': 'LINEAR', 'sets': {}}
    rows = {}
    for w in build_sea():
        rig = AC.Rig2(w['J'], WM.QB, WM.QP); rig.quad = w['kind'] in ('reef', 'hulk'); w['root'].name = w['id'] + '_anims'
        clips = sea_clips(w['id'], w['kind'])
        info = write_glb(f"{out}/anim/wl_{w['id']}_anims.glb", w['root'], AC.MATS, animations=AC.bake2(rig, clips))
        man['sets']['wl_' + w['id']] = dict(file=f"anim/wl_{w['id']}_anims.glb", kind='wildlife', **info, clips=[c['meta'] for c in clips])
        rows[w['id']] = cast_row(w['id'], w['kind'], {c['name'] for c in clips})
    json.dump(man, open(mp, 'w'), indent=1)
    return man, rows

if __name__ == '__main__':
    import sys, json
    m, rows = main(sys.argv[1]); json.dump(rows, open(sys.argv[1] + '/anim/sea_cast_rows.json', 'w'), indent=1); print({k: len(v) for k, v in rows.items()})
