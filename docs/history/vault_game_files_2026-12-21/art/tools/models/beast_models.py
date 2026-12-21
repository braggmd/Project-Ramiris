"""Ramiris Beast tribes v2 (DRAFT, art thread, 2026-12-04): Hollowhorn, Stiltwing, Rimeback and Brinejaw as real bodies,
replacing the v1 upright puppet stand-ins. Each one shows the weak point the combat thread built its kit on
(v9-combat 0033, BeastTribes.cs):
* Hollowhorn (plains): a bison and cattle carcass sewn into one front-heavy mass. Its horns come out through the cheeks and
  hook FORWARD and DOWN, so a whiffed drag-hoof charge drives them into the ground (EN_beast_hollowhorn_stuck).
* Stiltwing (marsh): heron and crane over a man-sized frame, standing on two long stilt legs wired at the knee. Under the
  legs it can only kick (EN_beast_stiltwing_kick); Thrum buckles the wired knees (EN_beast_stiltwing_buckle).
* Rimeback (cold hills): bear hide too tight over an elk frame, frost crusted on its front (node frost_front, which Pyre
  melts) and elk antlers wired down its spine. Its back half is raw and soft; linger there and the spine antlers rattle
  (EN_beast_rimeback_rattle).
* Brinejaw (coast): a seal body ending in an eel tail, dragging itself on finned arms, jaw unhinged back to the neck. Its
  hide is wet black; as it dries, salt crust shows in three stages (nodes dry_crust_1..3) and it slows.
Weak points are empty nodes named weak_<what> so VFX, lock-on and hit sparks can find them.

Same conventions as world_models and sea_models: metres, Y up, face +Z, feet on Y = 0, one mesh per part pivoted at its
joint, humanoid bone names (front legs = arms) + Tail and Jaw, angle-pose clips baked with anim_cast.
Vile, not colourful (Oriid 12/03): dead hide, seams, staples, black goo, milky eyes, bone showing. No strings: beasts are
stitched carcasses that hunger, not puppets.
Combat clips keep the family names (EN_beast_<tribe>_<state>) and the game's hit times (anim_models.GAME_HIT), so
ProxyArt.FoeLook and CombatAnim need no change."""
import math
import numpy as np
from glb_kit import *
from ramiris_models import MATS, mat, add, stitch, drip, staple, chain_seg
import world_models as WM

for n, c in dict(bj_dry='#b4aea0', bj_salt='#d8d4c8', bj_wet='#2c3436', rb_raw='#5a3434', hh_horn='#8a8070').items(): mat(n, c)
MATS['bj_wet']['rim'] = .5   # wet sheen

def milky(B, bone, at, r):
    add(B, bone, P(ellipsoid(r, r * .8, r * .6, 3, 6), 'eye_milk', at))

def mark(B, extra, bone, name, at): extra.setdefault(bone, []).append((name, np.asarray(at, float)))

# ------------------------------------------------------------------ Hollowhorn
def hollowhorn():
    o = dict(L=2.2, H=1.45, g=.5, c='#4a4038', neck=.12, head=.5, ears=0, tail=.5, leg=.085)
    J, B = WM.quad(o); B.clear(); X = {}; g = o['g']; s = 1.0
    J['RightFoot'] = J['RightFoot'] + [0, .07, 0]   # one hind leg short: it lurches (iron clog below)
    hips, ch = J['Hips'], J['Chest']
    add(B, 'Hips', P(ellipsoid(g * .9, g * .85, g * 1.0, 5, 10), 'hh_hide', hips + [0, 0, .05]))
    add(B, 'Spine', P(seg(hips + [0, .02, 0], ch + [0, .08, 0], g * .85, g * 1.05, 10, 1, .95), 'hh_hide'),
        P(seg(hips + [0, -g * .4, .1], ch + [0, -g * .35, 0], g * .5, g * .6, 6), 'bruise'))
    add(B, 'Chest', P(ellipsoid(g * 1.15, g * 1.15, g * 1.0, 5, 10), 'hh_mane', ch + [0, .05, 0]),
        P(ellipsoid(g * .95, g * .9, g * .95, 5, 10), 'hh_mane', ch + [0, g * .85, -g * .25]))   # the hump
    sp = (hips + ch) / 2 + [0, .05, 0]   # the hard seam round its middle, stapled
    add(B, 'Spine', P(prism(16, g * .97, g * .97, .04, sz=1.0), 'stitch', sp, rx=90))
    for k in range(12):
        a = 2 * math.pi * k / 12; staple(B, 'Spine', sp + [math.cos(a) * g * .98, math.sin(a) * g * .98, 0], 2.2, rz=math.degrees(a) + 90)
    stitch(B, 'Chest', ch + [-g * .7, g * .4, g * .6], ch + [g * .5, -g * .3, g * .75], 2.0, 8)
    add(B, 'Neck', P(seg(J['Neck'], J['Head'], g * .7, g * .5, 8), 'hh_mane'))
    hc = J['Head'] + [0, -.08, .05]
    add(B, 'Head', P(ellipsoid(.26, .24, .3, 5, 10), 'hh_mane', hc), P(seg(hc + [0, -.05, .18], hc + [0, -.18, .48], .17, .12, 8), 'hh_hide'))
    for sx in (1, -1):   # horns out through the cheeks, sweeping forward and DOWN: the charge buries them
        p0 = hc + [sx * .18, -.04, .16]; p1 = p0 + [sx * .3, .02, .18]; p2 = p1 + [sx * .1, -.2, .3]; p3 = p2 + [-sx * .04, -.24, .14]
        chain_seg(B, 'Head', [p0, p1, p2, p3], [.075, .06, .04, .005], ['hh_horn'], 7)
        add(B, 'Head', P(ellipsoid(.08, .08, .04, 3, 7), 'goo', p0), P(ellipsoid(.05, .05, .03, 3, 6), 'bruise', p0 + [0, .04, -.02]))
        milky(B, 'Head', hc + [sx * .2, .08, .14], .035)
        q0 = hc + [sx * .14, .2, -.04]; q1 = q0 + [sx * .2, .26 * (1 if sx > 0 else .45), -.12 * (1 if sx > 0 else -1)]   # a second pair stapled on crooked
        add(B, 'Head', P(seg(q0, q1, .05, .008, 6), 'bone_dull')); staple(B, 'Head', q0, 2.2, rz=30 * sx); staple(B, 'Head', q0 + [0, .05, 0], 2.2, rz=-20 * sx)
    mark(B, X, 'Head', 'weak_horns', hc + [0, -.4, .78])
    add(B, 'Jaw', P(seg(J['Jaw'] + [0, -.1, .1], J['Jaw'] + [0, -.3, .4], .09, .06, 6), 'hh_hide'))   # slack jaw
    drip(B, 'Jaw', J['Jaw'] + [0, -.33, .42], 2.0, .12); drip(B, 'Chest', ch + [.3, -.4, .45], 2.0)
    lr = .14
    for sd in ('Left', 'Right'):
        add(B, sd + 'UpperArm', P(seg(J[sd + 'UpperArm'], J[sd + 'LowerArm'], lr * 1.7, lr * 1.2, 7), 'hh_mane'))
        add(B, sd + 'LowerArm', P(seg(J[sd + 'LowerArm'], J[sd + 'Hand'], lr * 1.1, lr * .85, 6), 'hh_hide'))
        add(B, sd + 'Hand', P(box(lr * 2, J[sd + 'Hand'][1] + .02, lr * 2.2), 'hulk_dk', (J[sd + 'Hand'][0], J[sd + 'Hand'][1] / 2, J[sd + 'Hand'][2] + .03)))
        add(B, sd + 'UpperLeg', P(seg(J[sd + 'UpperLeg'], J[sd + 'LowerLeg'], lr * 1.6, lr * 1.1, 7), 'hh_hide'))
        add(B, sd + 'LowerLeg', P(seg(J[sd + 'LowerLeg'], J[sd + 'Foot'], lr * 1.0, lr * .8, 6), 'hh_hide'))
        f = J[sd + 'Foot']
        add(B, sd + 'Foot', P(box(lr * 2, f[1] + .02, lr * 2.2), 'chain' if sd == 'Right' else 'hulk_dk', (f[0], f[1] / 2, f[2] + .03)))
    add(B, 'Tail', P(seg(J['Tail'], J['Tail'] + [0, -.45, -.3], .05, .03, 5), 'hh_hide'), P(ellipsoid(.06, .1, .06, 3, 6), 'hh_mane', J['Tail'] + [0, -.5, -.32]))
    return J, B, X

# ------------------------------------------------------------------ Stiltwing
def stiltwing():
    H = 2.7; J = {}
    J['Hips'] = np.array([0, H * .62, -.15]); J['Spine'] = J['Hips'] + [0, .08, .2]; J['Chest'] = J['Spine'] + [0, .12, .2]
    J['Neck'] = J['Chest'] + [0, .18, .12]; J['Head'] = J['Neck'] + [0, .55, .05]; J['Jaw'] = J['Head'] + [0, -.02, .1]; J['Tail'] = J['Hips'] + [0, -.05, -.25]
    for sd, sx in (('Left', 1), ('Right', -1)):
        J[sd + 'Shoulder'] = J['Chest'] + [sx * .1, .05, 0]; J[sd + 'UpperArm'] = J['Chest'] + [sx * .2, .06, -.02]
        J[sd + 'LowerArm'] = J[sd + 'UpperArm'] + [sx * .45, -.1, -.1]; J[sd + 'Hand'] = J[sd + 'LowerArm'] + [sx * .4, -.15, -.12]
        J[sd + 'UpperLeg'] = J['Hips'] + [sx * .14, -.05, .05]; J[sd + 'LowerLeg'] = J[sd + 'UpperLeg'] + [0, -H * .3, .22]   # the knee bends forward like a man's
        J[sd + 'Foot'] = np.array([sx * .16, .03, J[sd + 'LowerLeg'][2] - .2])
    B = {}; X = {}
    add(B, 'Hips', P(ellipsoid(.26, .24, .34, 5, 9), 'sw_feather', J['Hips'] + [0, 0, .08]))
    add(B, 'Chest', P(ellipsoid(.28, .3, .3, 5, 9), 'sw_feather', J['Chest']), P(ellipsoid(.2, .22, .2, 4, 8), 'sw_dk', J['Chest'] + [0, -.12, .12]))
    stitch(B, 'Chest', J['Chest'] + [-.2, .15, .22], J['Chest'] + [.16, -.18, .24], 2.4, 7)
    for k in range(6): add(B, 'Hips', P(seg(J['Hips'] + [(k - 2.5) * .05, .05, -.25], J['Hips'] + [(k - 2.5) * .1, -.25, -.75], .015, .003, 3), 'bone_dull'))   # bare tail quills
    n0 = J['Neck']; n1 = n0 + [0, .2, -.16]; n2 = n1 + [0, .16, .26]; n3 = J['Head']   # the neck folds three times
    chain_seg(B, 'Neck', [n0, n1, n2, n3], [.09, .075, .065, .06], ['sw_feather', 'sw_dk', 'sw_feather'], 7)
    for q in (n1, n2): add(B, 'Neck', P(ellipsoid(.07, .07, .07, 3, 6), 'bruise', q)); staple(B, 'Neck', q + [.06, 0, 0], 2.4, rz=90)
    h = J['Head']
    add(B, 'Head', P(ellipsoid(.1, .1, .13, 4, 8), 'sw_feather', h))
    for sx in (1, -1):   # two beaks wired side by side, one hanging lower
        add(B, 'Head', P(prism(4, .04, 0, .7), 'sw_leg', h + [sx * .035, -.02, .1], rx=92 + (9 if sx < 0 else 0)))
        milky(B, 'Head', h + [sx * .08, .04, .06], .028)
    for k in range(3): add(B, 'Head', P(prism(8, .09, .09, .016), 'chain', h + [0, -.03, .2 + .14 * k], rx=90))
    for sd, sx in (('Left', 1), ('Right', -1)):   # wings: bare quills stitched on like long fingers, held half open
        ua, la, hd = J[sd + 'UpperArm'], J[sd + 'LowerArm'], J[sd + 'Hand']
        add(B, sd + 'UpperArm', P(seg(ua, la, .045, .035, 5), 'sw_dk')); add(B, sd + 'LowerArm', P(seg(la, hd, .035, .025, 5), 'sw_dk'))
        for k in range(8):
            q = la + (hd - la) * (k / 7); L = .55 + .12 * (k % 3); tip = q + np.array([sx * .08, -1, -.25]) * L
            add(B, sd + ('Hand' if k > 3 else 'LowerArm'), P(seg(q, tip, .012, .003, 3), 'bone_dull'))
        stitch(B, sd + 'LowerArm', la + [0, -.03, 0], hd + [0, -.03, 0], 2.4, 6)
        # the stilts: long, bare, the knee wired round with chain (the weak point Thrum buckles)
        ul, ll, ft = J[sd + 'UpperLeg'], J[sd + 'LowerLeg'], J[sd + 'Foot']
        add(B, sd + 'UpperLeg', P(seg(ul, ll, .075, .04, 6), 'sw_leg'))
        add(B, sd + 'LowerLeg', P(seg(ll, ft + [0, .02, 0], .04, .03, 6), 'sw_leg'),
            P(ellipsoid(.07, .08, .07, 4, 7), 'bruise', ll), *[P(prism(10, .075, .075, .018), 'chain', ll + [0, .03 - .04 * k, 0]) for k in range(3)])
        for k in range(3): add(B, sd + 'Foot', P(seg(ft, ft + [sx * (k - 1) * .12, -.02, .3], .02, .008, 4), 'sw_leg'))
        add(B, sd + 'Foot', P(seg(ft, ft + [0, -.02, -.18], .02, .008, 4), 'sw_leg'))
        mark(B, X, sd + 'LowerLeg', 'weak_knee_' + sd[0].lower(), ll)
    drip(B, 'Head', h + [0, -.1, .6], 2.4, .1); drip(B, 'Chest', J['Chest'] + [.1, -.25, .2], 2.4)
    return J, B, X

# ------------------------------------------------------------------ Rimeback
def rimeback():
    o = dict(L=2.1, H=1.55, g=.5, c='#3e3834', neck=.3, head=.42, ears=.12, tail=.15, leg=.07)
    J, B = WM.quad(o); B.clear(); X = {}; g = o['g']
    hips, ch = J['Hips'], J['Chest']
    add(B, 'Hips', P(ellipsoid(g * .9, g * .85, g * .95, 5, 10), 'rb_raw', hips),   # the soft back half: hide split, raw beneath
        P(ellipsoid(g * .7, g * .5, g * .6, 4, 8), 'bruise', hips + [0, -g * .25, -g * .35]))
    for k in range(4): stitch(B, 'Hips', hips + [-g * .6 + k * .3, g * .75, -g * .4], hips + [-g * .55 + k * .3, g * .2, -g * .85], 2.0, 4)
    add(B, 'Spine', P(seg(hips, ch, g * .82, g * .98, 10, 1, .92), 'rb_fur'))
    for k in range(5):   # ribs splitting through the hide
        z = -.55 + .25 * k
        for sx in (1, -1): add(B, 'Spine', P(seg(((hips + ch) / 2) + [sx * g * .75, g * .3, z], ((hips + ch) / 2) + [sx * g * .88, -g * .35, z + .05], .03, .02, 4), 'bone_dull'))
    add(B, 'Chest', P(ellipsoid(g * 1.1, g * 1.15, g * 1.0, 5, 10), 'rb_fur', ch))
    add(B, 'Neck', P(seg(J['Neck'], J['Head'], g * .55, g * .4, 7), 'rb_fur'))
    hc = J['Head']
    add(B, 'Head', P(ellipsoid(.22, .22, .26, 5, 9), 'rb_fur', hc), P(seg(hc + [0, -.04, .12], hc + [0, -.12, .42], .14, .09, 7), 'rb_fur'))
    for sx in (1, -1): milky(B, 'Head', hc + [sx * .15, .06, .16], .03)
    add(B, 'Jaw', P(seg(J['Jaw'] + [0, -.08, .08], J['Jaw'] + [0, -.22, .32], .07, .05, 6), 'rb_fur'))
    for k in range(5): add(B, 'Jaw', P(prism(4, .015, 0, .07), 'bone_dull', J['Jaw'] + [(k - 2) * .03, -.12, .3 - k % 2 * .04], rx=180))
    drip(B, 'Jaw', J['Jaw'] + [0, -.24, .34], 2.0, .14)
    # the frost: crusted on its face, chest and forelegs (frost_front: Pyre melts it, hide the node)
    rng = np.random.default_rng(5); F = []
    for i in range(16):
        a = rng.uniform(-1, 1); p = ch + [a * g * 1.0, rng.uniform(-.3, .6) * g, g * rng.uniform(.6, .95)]
        F.append(P(prism(5, rng.uniform(.04, .07), 0, rng.uniform(.12, .26)), 'rb_frost', p, rx=rng.uniform(60, 100), rz=a * 40))
    F.append(P(ellipsoid(g * 1.05, g * .9, g * .5, 4, 9), 'rb_frost', ch + [0, .05, g * .55]))
    X.setdefault('Chest', []).append(('frost_front', ch, F))
    HF = [P(ellipsoid(.2, .14, .18, 4, 8), 'rb_frost', hc + [0, .12, .12])] + [P(prism(5, .03, 0, .14), 'rb_frost', hc + [sx * .14, .16, .1], rz=-sx * 30) for sx in (1, -1)]
    X.setdefault('Head', []).append(('frost_head', hc, HF))
    # the antlers wired into its spine and down its back, like bare branches (they rattle)
    for i, (bone, base) in enumerate((('Chest', ch + [0, g * 1.05, -.1]), ('Spine', (hips + ch) / 2 + [0, g * .85, .25]), ('Spine', (hips + ch) / 2 + [0, g * .8, -.25]), ('Hips', hips + [0, g * .8, .1]))):
        sz = 1.0 - .18 * i
        for sx in (1, -1):
            b0 = base + [sx * .06, 0, 0]; b1 = b0 + np.array([sx * .3, .55, -.2]) * sz; m_ = 'bone_dull'
            add(B, bone, P(seg(b0, b1, .035 * sz, .015, 5), m_), P(prism(8, .05, .05, .02), 'chain', b0, rz=90))
            for t in (.4, .75): p0 = b0 + (b1 - b0) * t; add(B, bone, P(seg(p0, p0 + np.array([sx * .05, .22, .14]) * sz, .02, .008, 4), m_))
        staple(B, bone, base + [0, -.02, 0], 2.0, ry=90)
    mark(B, X, 'Spine', 'weak_back', hips + [0, g * .7, .2])
    mark(B, X, 'Spine', 'antler_rattle', (hips + ch) / 2 + [0, g * 1.2, 0])
    lr = o['leg'] * o['H'] / .8 * .75
    for sd in ('Left', 'Right'):
        add(B, sd + 'UpperArm', P(seg(J[sd + 'UpperArm'], J[sd + 'LowerArm'], lr * 1.7, lr * 1.2, 7), 'rb_fur'))
        add(B, sd + 'LowerArm', P(seg(J[sd + 'LowerArm'], J[sd + 'Hand'], lr * 1.1, lr * .85, 6), 'rb_fur'))
        X.setdefault(sd + 'LowerArm', []).append(('frost_' + sd[0].lower() + 'arm', J[sd + 'LowerArm'], [P(seg(J[sd + 'LowerArm'] + [0, -.05, .02], J[sd + 'Hand'] + [0, .15, .02], lr * 1.25, lr * 1.0, 6), 'rb_frost')]))
        add(B, sd + 'Hand', P(box(lr * 2.2, J[sd + 'Hand'][1] + .02, lr * 2.4), 'hulk_dk', (J[sd + 'Hand'][0], J[sd + 'Hand'][1] / 2, J[sd + 'Hand'][2] + .04)))
        for k in range(3): add(B, sd + 'Hand', P(prism(4, .02, 0, .12), 'bone_dull', J[sd + 'Hand'] + [(k - 1) * .05, -J[sd + 'Hand'][1] + .03, .14], rx=90))
        add(B, sd + 'UpperLeg', P(seg(J[sd + 'UpperLeg'], J[sd + 'LowerLeg'], lr * 1.5, lr * 1.0, 7), 'rb_raw'))
        add(B, sd + 'LowerLeg', P(seg(J[sd + 'LowerLeg'], J[sd + 'Foot'], lr * .9, lr * .7, 6), 'rb_fur'))
        f = J[sd + 'Foot']; add(B, sd + 'Foot', P(box(lr * 1.8, f[1] + .02, lr * 2), 'hulk_dk', (f[0], f[1] / 2, f[2] + .03)))
    add(B, 'Tail', P(seg(J['Tail'], J['Tail'] + [0, -.15, -.12], .07, .03, 5), 'rb_raw'))
    return J, B, X

# ------------------------------------------------------------------ Brinejaw
def brinejaw():
    J = {}; L = 2.8
    J['Hips'] = np.array([0, .42, -.6]); J['Spine'] = J['Hips'] + [0, .05, .4]; J['Chest'] = np.array([0, .55, .45])
    J['Neck'] = J['Chest'] + [0, .08, .25]; J['Head'] = J['Neck'] + [0, .12, .25]; J['Jaw'] = J['Head'] + [0, -.08, -.05]; J['Tail'] = J['Hips'] + [0, -.12, -.35]
    for sd, sx in (('Left', 1), ('Right', -1)):
        J[sd + 'Shoulder'] = J['Chest'] + [sx * .15, -.05, 0]; J[sd + 'UpperArm'] = J['Chest'] + [sx * .3, -.12, .05]
        J[sd + 'LowerArm'] = J[sd + 'UpperArm'] + [sx * .12, -.2, .12]; J[sd + 'Hand'] = np.array([sx * .5, .06, J[sd + 'LowerArm'][2] + .12])
        J[sd + 'UpperLeg'] = J['Hips'] + [sx * .18, -.15, -.15]; J[sd + 'LowerLeg'] = J[sd + 'UpperLeg'] + [sx * .1, -.12, -.15]; J[sd + 'Foot'] = np.array([sx * .32, .04, J[sd + 'LowerLeg'][2] - .12])
    B = {}; X = {}
    add(B, 'Hips', P(ellipsoid(.36, .3, .45, 5, 10), 'bj_wet', J['Hips'] + [0, -.02, 0]), P(ellipsoid(.3, .14, .4, 4, 8), 'bj_belly', J['Hips'] + [0, -.2, 0]))
    add(B, 'Spine', P(seg(J['Hips'], J['Chest'], .38, .44, 10, 1, .85), 'bj_wet'), P(seg(J['Hips'] + [0, -.22, 0], J['Chest'] + [0, -.25, 0], .26, .3, 6, 1, .6), 'bj_belly'))
    add(B, 'Chest', P(ellipsoid(.46, .4, .42, 5, 10), 'bj_wet', J['Chest']))
    add(B, 'Neck', P(seg(J['Neck'] + [0, 0, -.1], J['Head'], .34, .3, 8), 'bj_wet'))
    stitch(B, 'Spine', J['Hips'] + [.2, .3, 0], J['Chest'] + [.15, .38, -.05], 2.2, 9)
    rng = np.random.default_rng(3)
    for i in range(22):   # barnacles along the seams
        z = rng.uniform(J['Hips'][2], J['Chest'][2]); sx = rng.choice([1, -1]); bone = 'Spine'
        add(B, bone, P(prism(6, .035, .02, .05), 'barnacle', [sx * rng.uniform(.18, .34), .55 + rng.uniform(0, .25) - abs(z - .0) * .05, z], rz=-sx * 40))
    hc = J['Head']
    add(B, 'Head', P(ellipsoid(.3, .2, .38, 5, 9), 'bj_wet', hc + [0, .04, .1]))
    for sx in (1, -1): milky(B, 'Head', hc + [sx * .17, .1, .2], .035)
    for k in range(9): add(B, 'Head', P(prism(4, .022, 0, .1), 'bone_dull', hc + [(k - 4) * .045, -.07, .32 - abs(k - 4) * .04], rx=180))   # upper eel teeth
    # the unhinged jaw: hangs back to the neck, lined with eel teeth (the Jaw bone opens it to 110 degrees)
    jw = J['Jaw']
    add(B, 'Jaw', P(seg(jw + [0, -.04, 0], jw + [0, -.08, .5], .24, .2, 8, 1, .5), 'bj_belly'), P(ellipsoid(.2, .06, .26, 3, 7), 'rb_raw', jw + [0, .02, .26]))
    for k in range(9): add(B, 'Jaw', P(prism(4, .02, 0, .09), 'bone_dull', jw + [(k - 4) * .04, .0, .38 - abs(k - 4) * .04]))
    drip(B, 'Jaw', jw + [0, -.12, .4], 2.0, .12)
    for sd, sx in (('Left', 1), ('Right', -1)):   # finned arms it drags itself on
        add(B, sd + 'UpperArm', P(seg(J[sd + 'UpperArm'], J[sd + 'LowerArm'], .1, .08, 6), 'bj_wet'))
        add(B, sd + 'LowerArm', P(seg(J[sd + 'LowerArm'], J[sd + 'Hand'], .08, .06, 6), 'bj_wet'))
        add(B, sd + 'Hand', P(extrude([(0, 0), (sx * .22, .05), (sx * .3, .32), (0, .26)], .03), 'bj_fin', J[sd + 'Hand'] + [0, -.04, -.05], rx=90))
        for k in range(3): add(B, sd + 'Hand', P(prism(4, .015, 0, .08), 'bone_dull', J[sd + 'Hand'] + [sx * (.1 + .08 * k), -.03, .26], rx=90))
        add(B, sd + 'UpperLeg', P(seg(J[sd + 'UpperLeg'], J[sd + 'LowerLeg'], .1, .06, 5), 'bj_wet'))
        add(B, sd + 'Foot', P(extrude([(0, 0), (sx * .18, .02), (sx * .14, -.26), (0, -.2)], .025), 'bj_fin', J[sd + 'Foot'], rx=90))
    t0 = J['Tail']; t1 = t0 + [0, -.15, -.6]; t2 = t1 + [.12, -.05, -.6]; t3 = t2 + [-.05, 0, -.5]   # the eel tail
    chain_seg(B, 'Tail', [t0, t1, t2, t3], [.28, .2, .12, .03], ['bj_wet'], 8)
    add(B, 'Tail', P(extrude([(0, 0), (.0, .22), (-.9, .05), (-1.3, 0)], .02), 'bj_fin', t1 + [0, .12, 0], ry=90))
    # dry crust in three stages (dry_crust_1..3): hidden while wet, shown in turn as it dries (BeastLook.SetDry)
    stages = {1: [], 2: [], 3: []}
    for i in range(36):
        z = rng.uniform(J['Hips'][2] - .2, J['Chest'][2] + .2); a = rng.uniform(-1.1, 1.1)
        p = np.array([math.sin(a) * .4, .52 + math.cos(a) * .3 - max(0, abs(z) - .5) * .2, z])
        stages[1 + i % 3].append(P(ellipsoid(rng.uniform(.07, .13), .025, rng.uniform(.07, .14), 3, 6), 'bj_salt' if i % 4 else 'bj_dry', p, rz=-math.degrees(a)))
    for k in (1, 2, 3): X.setdefault('Spine', []).append((f'dry_crust_{k}', J['Spine'], stages[k]))
    X.setdefault('Head', []).append(('dry_crust_head', hc, [P(ellipsoid(.2, .04, .2, 3, 7), 'bj_dry', hc + [0, .19, .06])]))
    mark(B, X, 'Spine', 'weak_hide', J['Spine'] + [0, .45, 0])
    mark(B, X, 'Jaw', 'bite_grab', jw + [0, -.05, .45])
    return J, B, X

BEASTS = [   # id (family), name, builder, rig kind, note
    ('beast_hollowhorn', 'Hollowhorn', hollowhorn, 'quad', 'Plains and roads. Sidestep the drag-hoof charge and its forward-hooked horns bury in the ground (stuck). Hoarfrost trips it.'),
    ('beast_stiltwing', 'Stiltwing', stiltwing, 'stilt', 'Marsh. Two long stilt legs wired at the knee. Close in under the legs, where it can only kick. Thrum buckles the knees.'),
    ('beast_rimeback', 'Rimeback', rimeback, 'quad', 'Cold hills. Frost crusts its front (Pyre melts it); its back half is raw and soft, but the antlers wired down its spine rattle at anyone lingering there.'),
    ('beast_brinejaw', 'Brinejaw', brinejaw, 'quad', 'Coast. Wet black seal-eel with an unhinged jaw. As it dries, salt crust shows in three stages and it slows. Volt drops it.'),
]

def assemble(id, J, B, X, note):
    root = WM.q_assemble(id, J, B, {'kind': 'beast', 'rig': 'humanoid bone names (front legs = arms) + Tail, Jaw', 'note': note})
    nodes = {}
    def walk(n):
        nodes[n.name] = n
        for c in n.children: walk(c)
    walk(root)
    for bone, items in X.items():
        for it in items:
            name, at = it[0], it[1]; parts = it[2] if len(it) > 2 else []
            for p in parts:
                p.V = p.V - at
                if p.I is not None: p.I = p.I - at
            nodes[bone].children.append(Node(name, np.asarray(at, float) - J[bone], parts))
    return root

def build_beasts():
    out = []
    for id, name, fn, kind, note in BEASTS:
        J, B, X = fn()
        V = np.vstack([p.V for ps in B.values() for p in ps])
        out.append(dict(id=id, name=name, kind=kind, J=J, note=note, height_m=round(float(V[:, 1].max()), 2), length_m=round(float(np.ptp(V[:, 2])), 2),
                        root=assemble(id, J, B, X, note)))
    return out

# ------------------------------------------------------------------ clips (EN_<family>_<state>, angle poses)
def beast_clips(id):
    import anim_cast as AC
    from anim_models import GAME_HIT
    A, f = AC.A, AC.f; out = []
    def C(state, keys, events=(), loop=False, note=''):
        nm = f'EN_{id}_{state}'; T = keys[-1][0]
        out.append(dict(name=nm, keys=keys, scale=1, meta=dict(clip=nm, family=id, model=id, state=state, seconds=round(T, 4), frames=round(T * 60), fps=60,
                                                               events=[[e, round(t, 4)] for e, t in events], loop=loop, note=note)))
    hw, hp = GAME_HIT[id]['windup'], GAME_HIT[id]['perilous']
    def attack(state, idle, wind, hitp, hit, rec, tell):
        C(state, [(0, idle), (hit - .12, wind), (hit, hitp), (hit + rec * .4, hitp), (hit + rec, idle)],
          [('glint_start', hit - f(6)), ('tell_' + tell, 0), ('hit', hit), ('recover', hit + rec * .4)])
    def gait(idle, a, k, T, extra={}):
        s1 = A(idle, lua=-a, lla=k * .2, rua=a, rla=k, lul=a, lll=k, rul=-a, rll=k * .2, **extra)
        s2 = A(idle, lua=a, lla=k, rua=-a, rla=k * .2, lul=-a, lll=k * .2, rul=a, rll=k, **extra)
        return [(0, s1), (T / 2, s2), (T, s1)]
    if id == 'beast_hollowhorn':
        idle = A(nk=14, hd=6, jw=8, tl=6, sp=3); idle2 = A(idle, nk=18, jw=14, sp=5, hd=(0, 6, 0))
        C('idle', [(0, idle), (.9, idle2), (1.8, idle)], loop=True, note='Breathing loop: head low, slack jaw working, lurching on the short leg.')
        C('walk', gait(idle, 16, 26, 1.1, dict(hp=(0, 0, 4))), loop=True, note='A lurching walk (one hind leg short).')
        C('run', gait(A(idle, nk=30, sp=-4), 30, 50, .5), loop=True, note='Chase gallop, head down.')
        butt_w = A(idle, nk=-20, hd=-20, sp=-8, lua=-10, rua=-10, drop=-.04); butt = A(idle, nk=45, hd=25, sp=6, lua=15, rua=15)
        attack('windup', idle, butt_w, butt, hw, .7, 'ordinary'); out[-1]['meta']['note'] = 'Two-throat butt and horn hook: rears the head back, then drives it down and in.'
        drag = A(idle, nk=55, hd=30, jw=20, sp=10, lua=(-40, 0, 0), lla=60, rua=10, drop=.08)   # head down, a front hoof dragging back
        drag2 = A(drag, lua=(25, 0, 0), lla=10, rua=-30)
        lunge = A(idle, nk=70, hd=40, jw=10, sp=12, lua=-40, rua=-40, lul=30, rul=30, lll=10, rll=10, drop=.12)
        C('perilous', [(0, idle), (hp * .3, drag), (hp * .55, drag2), (hp - .12, drag), (hp, lunge), (hp + .9, lunge), (hp + 1.6, idle)],
          [('tell_perilous', 0), ('hoof_drag', hp * .3), ('hoof_drag', hp - .12), ('glint_start', hp - f(6)), ('hit', hp), ('recover', hp + .9)],
          note='Drag-hoof charge: the front hoof drags twice, then it drops its head and charges horns-first (the AI moves the body).')
        C('strike', [(0, butt_w), (.18, butt), (.8, idle)], [('hit', .12)])
        stuck = A(hp=18, sp=12, ch=8, nk=55, hd=35, jw=30, lua=-95, rua=-95, lla=120, rla=120, lul=-20, rul=-20, lll=30, rll=30, drop=.62, plant=False)
        stuck2 = A(stuck, lul=10, rul=-45, lll=5, rll=70, hp=(18, 0, 5), sp=(12, 0, -4))
        C('stuck', [(0, lunge), (.15, stuck), (.5, stuck2), (.85, stuck), (1.2, stuck2), (1.55, stuck)], [('horns_stuck', .15)], loop=True,
          note='HORNS STUCK: horns buried in the ground, hind legs scrabbling to pull free. Loop it for the recovery (BeastTribe.Stuck); the opening to punish.')
        C('trip', [(0, lunge), (.2, A(lunge, sp=40, nk=60, lua=-90, rua=-80, lla=110, rla=100, drop=.45, plant=False)), (.9, A(lunge, sp=30, nk=40, lua=-80, rua=-80, lla=120, rla=120, drop=.5, plant=False)), (1.6, idle)],
          [('trip', .2)], note='Chilled by Hoarfrost, it trips over its own uneven legs mid-charge and goes down on its knees.')
        brk = A(idle, nk=40, jw=35, sp=12, lua=-30, rua=-50, lla=70, rla=90, drop=.28); fin_ = A(brk, hp=(0, 0, 70), nk=20, lua=-20, rua=-10, drop=.55, plant=False)
    elif id == 'beast_stiltwing':
        idle = A(nk=4, lua=(0, 0, -10), rua=(0, 0, 10)); idle2 = A(idle, hd=(0, 25, 0), nk=6)
        C('idle', [(0, idle), (1.4, idle), (1.6, idle2), (3.0, idle2), (3.2, idle)], loop=True, note='Stands like a dead tree; the head jerks round on the folded neck like a rod puppet.')
        st1 = A(idle, lul=-25, lll=30, rul=15, rll=5, sp=(0, 0, 3)); st2 = A(idle, lul=15, lll=5, rul=-25, rll=30, sp=(0, 0, -3))
        C('walk', [(0, st1), (.7, st2), (1.4, st1)], loop=True, note='Stilting: one long leg lifted high at a time.')
        C('run', [(0, A(st1, sp=10, lul=-40, lll=50)), (.35, A(st2, sp=10, rul=-40, rll=50)), (.7, A(st1, sp=10, lul=-40, lll=50))], loop=True, note='Long loping strides, wings half out.')
        jab_w = A(idle, nk=-30, hd=-20, sp=-10); jab = A(idle, nk=40, hd=30, sp=14, ch=8)
        attack('windup', idle, jab_w, jab, hw, .55, 'ordinary'); out[-1]['meta']['note'] = 'Beak jab: draws the folded neck back, then stabs.'
        high = A(idle, nk=-50, hd=-35, sp=-18, ch=-8, lua=(0, 0, 40), rua=(0, 0, -40), lla=(0, 0, 30), rla=(0, 0, -30)); down = A(idle, nk=70, hd=50, sp=40, ch=20, lua=(0, 0, 10), rua=(0, 0, -10), drop=.15)
        C('perilous', [(0, idle), (hp - .25, high), (hp - .12, A(high, nk=-56)), (hp, down), (hp + .5, down), (hp + 1.4, idle)],
          [('tell_perilous', 0), ('glint_start', hp - f(6)), ('hit', hp), ('recover', hp + .5)], note='Down-strike: rears its head high with the wings spread, then drives both beaks down from its full height.')
        C('strike', [(0, jab_w), (.15, jab), (.7, idle)], [('hit', .1)])
        kick = A(idle, nk=20, hd=20, sp=10, rul=-55, rll=-10, lll=10); kw = A(idle, nk=25, hd=25, sp=8, rul=20, rll=80)
        C('kick', [(0, idle), (.18, kw), (.3, kick), (.7, idle)], [('glint_start', .3 - f(6)), ('hit', .3)], note='Knee kick: all it can do to someone under its legs. It looks down between its legs first.')
        bk = A(nk=60, hd=30, sp=30, lul=-80, rul=-80, lll=130, rll=130, lua=(0, 0, 60), rua=(0, 0, -60), plant=True)
        C('buckle', [(0, idle), (.12, A(idle, lll=40, rll=40, lul=-20, rul=-20)), (.45, bk), (1.6, A(bk, nk=70)), (2.2, idle)], [('buckle', .12), ('down', .45), ('up', 2.0)],
          note='Thrum buckles the wired knees: the stilts fold and it crashes down to the ground, head in reach.')
        brk = A(idle, nk=50, hd=40, sp=25, lll=60, rll=60, lul=-30, rul=-30, lua=(0, 0, 50), rua=(0, 0, -50)); fin_ = bk
    elif id == 'beast_rimeback':
        idle = A(nk=10, hd=-4, jw=4, tl=4); idle2 = A(idle, nk=14, sp=(0, 0, 2), ch=(0, 0, -2))
        C('idle', [(0, idle), (1.0, idle2), (2.0, idle)], loop=True, note='Heavy breathing; the frosted head low.')
        C('walk', gait(idle, 14, 24, 1.3), loop=True, note='Slow, heavy walk; slow to turn.')
        C('run', gait(A(idle, nk=20), 26, 44, .6), loop=True)
        sw_w = A(idle, lua=(-30, 0, 30), lla=40, nk=-10, ch=(0, -15, 0)); sw = A(idle, lua=(-60, 0, -25), lla=10, nk=10, ch=(0, 20, 0))
        attack('windup', idle, sw_w, sw, hw, .7, 'ordinary'); out[-1]['meta']['note'] = 'Swipe: a frosted foreleg raked across its front.'
        rear = A(idle, sp=-26, ch=-8, nk=-20, hd=-10, jw=30, lua=-110, rua=-110, lla=30, rla=30, lul=40, rul=40, lll=-20, rll=-20)
        slam = A(idle, sp=12, nk=30, jw=0, lua=-20, rua=-20, drop=.06)
        C('perilous', [(0, idle), (hp - .3, rear), (hp - .12, A(rear, sp=-29)), (hp, slam), (hp + .6, slam), (hp + 1.4, idle)],
          [('tell_perilous', 0), ('glint_start', hp - f(6)), ('hit', hp), ('recover', hp + .6)], note='Rear slam: rears onto its hind legs, frost cracking, and drops its whole front on you.')
        C('strike', [(0, sw_w), (.2, sw), (.9, idle)], [('hit', .14)])
        r1 = A(idle, sp=(0, 0, 9), hp=(0, 0, -6), ch=(0, 0, -6), tl=30, nk=20); r2 = A(r1, sp=(0, 0, -9), hp=(0, 0, 6), ch=(0, 0, 6))
        C('rattle', [(0, idle), (.3, A(idle, sp=(-8, 0, 0), nk=25)), (.45, r1), (.55, r2), (.65, r1), (.75, r2), (.85, r1), (.95, r2), (1.05, r1), (1.4, idle)],
          [('tell_perilous', 0), ('rattle_start', .3), ('glint_start', .45 - f(6)), ('hit', .45), ('hit', .75), ('hit', 1.05), ('recover', 1.05)],
          note='Spine rattle: it hunches and shakes its whole back, the wired antlers sweeping all round (a perilous sweep for anyone lingering behind).')
        C('turn', [(0, idle), (.6, A(idle, nk=(10, 30, 0), ch=(0, 15, 0), lua=-12, rul=12)), (1.2, A(idle, hd=(0, 10, 0)))], note='The slow turn: head first, then the body (read it as the window to get behind).')
        brk = A(idle, nk=40, jw=30, sp=15, lua=-50, rua=-50, lla=100, rla=100, drop=.3); fin_ = A(brk, hp=(0, 0, -70), nk=20, drop=.6, plant=False)
    else:   # brinejaw
        idle = A(nk=-10, hd=10, jw=10, tl=(0, 10, 0)); idle2 = A(idle, jw=20, tl=(0, -10, 0), nk=-14)
        C('idle', [(0, idle), (1.0, idle2), (2.0, idle)], loop=True, note='Propped on its finned arms, jaw hanging and working, the eel tail swishing.')
        d1 = A(idle, lua=-40, rua=-40, lla=30, rla=30, sp=-6, tl=(0, 20, 0)); d2 = A(idle, lua=30, rua=30, lla=-10, rla=-10, sp=8, drop=.06, tl=(0, -20, 0))
        C('walk', [(0, d1), (.5, d2), (1.0, d1)], loop=True, note='Drags itself on both fins at once, the tail swishing. Play slower as it dries (BeastTribe.Dryness).')
        C('run', [(0, d1), (.3, d2), (.6, d1)], loop=True, note='The wet scramble: fast while wet.')
        sn_w = A(idle, nk=-25, hd=-25, jw=40, sp=-6); sn = A(idle, nk=25, hd=10, jw=0, sp=8)
        attack('windup', idle, sn_w, sn, hw, .5, 'ordinary'); out[-1]['meta']['note'] = 'Snap: a quick bite.'
        gape = A(idle, nk=-35, hd=-40, jw=110, sp=-12, lua=-30, rua=-30)   # the jaw unhinges back to the neck
        bite = A(idle, nk=30, hd=10, jw=20, sp=10, lua=40, rua=40)
        C('perilous', [(0, idle), (hp - .4, gape), (hp - .12, A(gape, jw=118)), (hp, bite), (hp + .9, A(bite, jw=10)), (hp + 1.6, idle)],
          [('tell_perilous', 0), ('jaw_hiss', hp - .4), ('glint_start', hp - f(6)), ('hit', hp), ('grab', hp), ('recover', hp + .9)],
          note='Unhinged bite: the jaw drops back to its neck with a hiss, then it lunges and clamps (a perilous grab).')
        C('strike', [(0, sn_w), (.15, sn), (.7, idle)], [('hit', .1)])
        lw = A(idle, tl=(0, 60, 0), sp=(0, -15, 0), nk=(0, -15, 0)); ls = A(idle, tl=(0, -70, 0), sp=(0, 15, 0), nk=(0, 10, 0))
        C('tail_lash', [(0, idle), (.5, lw), (.62, A(lw, tl=(0, 66, 0))), (.75, ls), (1.1, ls), (1.6, idle)], [('tell_perilous', 0), ('glint_start', .75 - f(6)), ('hit', .75), ('recover', 1.1)],
          note='Tail lash: winds the eel tail round and sweeps it across (a perilous sweep).')
        gasp = A(idle, nk=10, hd=-10, jw=50, lua=-10, rua=-10, drop=.08)
        C('dry', [(0, A(idle, drop=.08)), (1.2, gasp), (2.4, A(idle, drop=.1, jw=20)), (3.2, A(idle, drop=.08))], loop=True,
          note='Bone dry: slumped, gasping with the jaw hanging. The idle once BeastTribe.Dryness passes about 0.7.')
        brk = A(idle, nk=30, hd=20, jw=60, sp=10, lua=50, rua=50, drop=.12); fin_ = A(brk, hp=(0, 0, 80), drop=.2, plant=False)
    C('broken', [(0, idle), (.15, brk), (1.1, A(brk, nk=brk['b'].get('Neck', (0, 0, 0))[0] + 8)), (1.9, brk), (2.2, idle)], [('broken_open', .15), ('broken_close', 2.2)],
      note='Broken posture: 2.2 s finisher window; it sags, head in reach.')
    C('finisher', [(0, brk), (.18, A(brk, sp=(brk['b'].get('Spine', (0, 0, 0))[0] - 10, 0, 0))), (.5, fin_), (1.4, fin_)], [('impact', .18), ('collapsed', .5)],
      note='Receiving the finisher: a jolt, then it goes down. No gore; the light-line flash is VFX.')
    return out

def main(out):
    """writes <out>/anim/<id>_anims.glb and <out>/foes/<id>.glb, and replaces the beast families in <out>/anim/clips.json"""
    import os, json, anim_cast as AC
    os.makedirs(out + '/anim', exist_ok=True); os.makedirs(out + '/foes', exist_ok=True); mp = out + '/anim/clips.json'
    man = json.load(open(mp)) if os.path.exists(mp) else {'fps': 60, 'interpolation': 'LINEAR', 'player': [], 'foes': {}}
    for w in build_beasts():
        write_glb(f"{out}/foes/{w['id']}.glb", w['root'], MATS)
        rig = AC.Rig2(w['J'], WM.QB, WM.QP); rig.quad = w['kind'] == 'quad'
        w['root'].name = w['id'] + '_anims'; clips = beast_clips(w['id'])
        info = write_glb(f"{out}/anim/{w['id']}_anims.glb", w['root'], MATS, animations=AC.bake2(rig, clips))
        man['foes'][w['id']] = dict(file=f"anim/{w['id']}_anims.glb", rig=f"foes/{w['id']}.glb", **info, height_m=w['height_m'], length_m=w['length_m'],
                                    note=w['note'], clips=[c['meta'] for c in clips])
    json.dump(man, open(mp, 'w'), indent=1)
    return man

if __name__ == '__main__':
    import sys
    m = main(sys.argv[1]); print({k: [c['state'] for c in v['clips']] for k, v in m['foes'].items() if k.startswith('beast_')})
