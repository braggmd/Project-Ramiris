#!/usr/bin/env python3
"""Ramiris low-poly proxies v1 (DRAFT, art thread): 18 weapons to scale, five Cult hybrids and the thrall.
Usage: python3 ramiris_models.py <out_dir>   -> <out_dir>/weapons/*.glb, <out_dir>/foes/*.glb, <out_dir>/manifest.json
Weapons: origin = the hand's grip point, length runs +Y (point up), edge faces +X, flat of the blade faces Z. A child node 'tip' marks the trail end.
Foes: face +Z, feet at Y=0, a node tree named after Godot's SkeletonProfileHumanoid bones (Hips, Spine, Chest, Neck, Head, LeftUpperArm...).
Each body part is its own mesh under the bone it follows, with the bone's pivot at the joint, so the build can animate nodes now or skin later."""
import sys, os, json, math
import numpy as np
from glb_kit import *

def shade_of(h, k=.6, tint='#3a3448', m=.22):
    a = [int(h.lstrip('#')[i:i + 2], 16) for i in (0, 2, 4)]; b = [int(tint[i:i + 2], 16) for i in (1, 3, 5)]
    return '#' + ''.join('%02x' % int(min(255, x * k * (1 - m) + y * m)) for x, y in zip(a, b))
MATS = {}
def mat(name, color, **kw):
    MATS[name] = dict(color=color, shade=shade_of(color), **kw); return name

# ---- weapon materials (MET palette from the Combat Art Kit)
for n, c in dict(steel='#c8ccd6', dark='#6a6e78', brass='#b8903a', bronze='#a8743a', wood='#7a5a3a', ash='#a8875a', leather='#4a3628',
                 ore='#5a5450', stone='#9a8e80', gold='#d9a23a', grip_pale='#e8dcc0', grip_black='#1c1e2a', grip_brown='#8a6a4a', band_violet='#6B4FA8',
                 grip_dark='#2a2a30', oxblood='#4a2e2a').items(): mat(n, c)
mat('volt_crystal', '#F2E6FF', emit='#C77DFF', rim=.4)

def grip(L, m='leather', r=.016, pommel='dark', pr=.022):
    return [P(seg((0, -L / 2, 0), (0, L / 2, 0), r, r * 1.05, 6), m), P(ellipsoid(pr, pr * .9, pr, 4, 6), pommel, (0, -L / 2 - pr * .6, 0))]
def guard(w, m='brass', y=0, h=.018, d=.03):
    return [P(box(w, h, d), m, (0, y, 0))]
def blade(y0, L, w, m='steel', tip='point', curve=0.0, t=.004, single=False, n=6):
    st = []
    for i in range(n + 1):
        f = i / n; y = y0 + L * f; off = curve * L * f * f
        if tip == 'point': hw = w / 2 * (1 - max(0, (f - .75) / .25) ** 1.2) if f < 1 else 0
        elif tip == 'leaf': hw = w / 2 * math.sin(math.pi * min(1, f * 1.1 + .08)) if f < 1 else 0
        else: hw = w / 2 * (1 + .35 * f)
        if single:
            xl, xr = off - w * .15, off - w * .15 + hw * 2; xs = xl + w * .2
        else:
            xl, xr = off - hw, off + hw; xs = off
        if f == 1 and tip in ('point', 'leaf'): xl = xr = xs = off
        st.append((y, xl, xr, t * (1 - .6 * f) if f < 1 else (0 if tip in ('point', 'leaf') else t * .4), xs))
    return [P(lofts(st), m)], (st[-1][4], y0 + L)
def shaft(y0, y1, m='wood', r=.016, n=6): return [P(seg((0, y0, 0), (0, y1, 0), r, r, n), m)]

WEAPONS = []
def W(id, name, fam, length, build, who, mat_note):
    WEAPONS.append(dict(id=id, name=name, fam=fam, length=length, build=build, who=who, material=mat_note))

def w_cleaver():
    g = grip(.14) + guard(.1, 'dark', .075, .016, .028); b, tip = blade(.083, .6, .09, 'steel', 'cleaver', 0, .005, True)
    return g + b, tip
def w_knight():
    g = grip(.18, pommel='brass', pr=.03) + guard(.2, 'brass', .095, .02, .03); b, tip = blade(.105, .78, .045, 'steel', 'point', 0, .005)
    return g + b, tip
def w_hookblade():
    s = shaft(-.3, .35, 'wood', .018); b, tip = blade(.35, .4, .05, 'steel', 'point', 0, .004)
    hook = [P(seg((0, .62, 0), (.06, .68, 0), .008), 'dark'), P(seg((.06, .68, 0), (.07, .6, 0), .008), 'dark'), P(ellipsoid(.012, .012, .012, 3, 6), 'dark', (.07, .6, 0))]
    return s + b + hook + [P(box(.06, .02, .04), 'dark', (0, .345, 0))], tip
def w_sunsabre():
    g = grip(.15, 'grip_pale', pommel='gold') + guard(.12, 'gold', .08, .018, .03)
    bow = [P(seg((.0, -.075, 0), (.06, -.04, 0), .006), 'gold'), P(seg((.06, -.04, 0), (.06, .05, 0), .006), 'gold'), P(seg((.06, .05, 0), (.03, .08, 0), .006), 'gold')]
    b, tip = blade(.09, .75, .05, 'steel', 'point', .06, .004, True)
    return g + bow + b, tip
def w_sickle():
    g = grip(.16, 'grip_brown', pommel='bronze'); b, tip = blade(.08, .62, .06, 'bronze', 'point', .16, .005, True, 8)
    return g + b, tip
def w_flechette():
    g = grip(.14, 'grip_black') + [P(prism(8, .01, .045, .03), 'dark', (0, .07, 0))] + guard(.06, 'oxblood', .1, .01, .02)
    b, tip = blade(.105, .72, .018, 'steel', 'point', 0, .004)
    return g + b, tip
def w_pike():
    s = shaft(-1.0, 1.4, 'wood', .019); b, tip = blade(1.43, .28, .07, 'steel', 'leaf', 0, .006)
    return s + b + [P(prism(6, .026, .022, .06), 'dark', (0, 1.38, 0))], tip
def w_boarding():
    s = shaft(-.8, 1.0, 'ash', .018); b, tip = blade(1.03, .22, .06, 'steel', 'leaf', 0, .006)
    hook = [P(seg((0, 1.04, 0), (.08, 1.02, 0), .008), 'dark'), P(seg((.08, 1.02, 0), (.09, .93, 0), .008), 'dark')]
    return s + b + hook + [P(prism(6, .024, .02, .05), 'dark', (0, .99, 0))], tip
def w_javelin():
    s = shaft(-.6, .7, 'ash', .013); b, tip = blade(.7, .14, .04, 'dark', 'leaf', 0, .005)
    return s + b + [P(prism(6, .017, .017, .14), 'leather', (0, -.12, 0))], tip
def w_needle():
    g = grip(.11, 'grip_dark', pr=.016); b, tip = blade(.055, .24, .014, 'dark', 'point', 0, .003)
    return g + b, tip
def w_rondel():
    g = grip(.11, pr=.001) + [P(prism(8, .035, .035, .012), 'dark', (0, .055, 0), rx=90), P(prism(8, .035, .035, .012), 'dark', (0, -.065, 0), rx=90)]
    b, tip = blade(.062, .28, .028, 'steel', 'point', 0, .007)
    return g + b, tip
def w_stiletto(dx):
    g = grip(.09, pr=.015) + guard(.05, 'dark', .048, .01, .02); b, tip = blade(.053, .22, .016, 'steel', 'point', 0, .004)
    for p in g + b: p.V = p.V + np.array([dx, 0, 0])
    return g + b, (tip[0] + dx, tip[1])
def w_knuckle():
    base = [P(box(.12, .045, .04), 'dark', (0, 0, 0))]
    sp = [P(prism(4, .01, 0, .045), 'steel', (-.045 + i * .03, .022, 0)) for i in range(4)]
    bar = [P(box(.11, .015, .02), 'dark', (0, -.06, 0))] + [P(seg((-.055, 0, 0), (-.055, -.06, 0), .007), 'dark'), P(seg((.055, 0, 0), (.055, -.06, 0), .007), 'dark')]
    return base + sp + bar, (0, .067)
def w_maul():
    s = shaft(-.4, .6, 'wood', .02); h = [P(box(.28, .16, .16), 'dark', (0, .68, 0)), P(box(.29, .025, .165), 'brass', (0, .63, 0)), P(box(.29, .025, .165), 'brass', (0, .73, 0))]
    return s + h, (.14, .68)
def w_baton():
    g = grip(.14, 'grip_dark'); rod = [P(prism(8, .014, .014, .45), 'dark', (0, .07, 0))]
    cr = [P(ellipsoid(.03, .05, .03, 3, 4), 'volt_crystal', (0, .3, 0))] + [P(prism(8, .018, .018, .015), 'brass', (0, y, 0)) for y in (.25, .345)]
    return g + rod + cr, (0, .52)
def w_ore():
    s = shaft(-.35, .6, 'wood', .02); h = [P(box(.36, .14, .14), 'ore', (0, .67, 0)), P(box(.04, .145, .145), 'band_violet', (0, .67, 0))]
    return s + h, (.18, .67)
def w_staff():
    s = shaft(-.9, .9, 'ash', .02, 8); w = [P(prism(8, .023, .023, .3), 'leather', (0, -.15, 0))]
    caps = [P(prism(8, .024, .024, .04), 'dark', (0, -.92, 0)), P(prism(8, .024, .024, .04), 'dark', (0, .88, 0))]
    return s + w + caps, (0, .92)
def w_mallet():
    s = shaft(-.2, .3, 'ash', .017); h = [P(box(.2, .14, .14), 'stone', (0, .35, 0))]
    return s + h, (.1, .35)

W('street_cleaver', 'Street Cleaver', 'Slash', .75, w_cleaver, 'Player default', 'metal')
W('knights_sword', "Knight's Sword", 'Slash', .95, w_knight, "King's Guard, Veiled Flame", 'metal')
W('hookblade', "Lamplighter's Hookblade", 'Slash', .9, w_hookblade, 'Lamplighters, Lamp-Thieves', 'metal')
W('sunsabre', 'Solari Sunsabre', 'Slash', .9, w_sunsabre, 'House Solari guard', 'metal')
W('sickle_sword', 'Clan Sickle-sword', 'Slash', .8, w_sickle, 'Windborne Clans', 'bronze')
W('flechette', 'Guard Flechette', 'Pierce', .85, w_flechette, 'Veiled Flame', 'metal')
W('guard_pike', 'Guard Pike', 'Pierce', 2.6, w_pike, 'City Guard', 'wood + metal')
W('boarding_spear', 'Thalor Boarding Spear', 'Pierce', 2.0, w_boarding, 'House Thalor crews, sea crews', 'wood')
W('javelin', "Hunter's Javelin", 'Pierce', 1.4, w_javelin, 'Outskirt hunters (thrown)', 'wood')
W('shadow_needle', 'Shadow Needle', 'Jab', .35, w_needle, 'Syndicates', 'metal')
W('rondel', 'Rondel Dagger', 'Jab', .4, w_rondel, 'Anyone', 'metal')
W('twin_stilettos', 'Twin Stilettos', 'Jab', .32, None, 'Rogues, Shades', 'metal')
W('knuckle_spikes', 'Knuckle Spikes', 'Jab', .14, w_knuckle, 'Street brawlers', 'metal')
W('iron_maul', 'Iron Maul', 'Blunt', 1.1, w_maul, 'Bruisers', 'metal')
W('shock_baton', 'Shock Baton', 'Blunt', .6, w_baton, 'City Guard sergeants', 'metal + Volt crystal')
W('ore_hammer', 'Veyra Ore-Hammer', 'Blunt', 1.0, w_ore, 'House Veyra crews', 'ore-iron')
W('quarterstaff', 'Quarterstaff', 'Blunt', 1.8, w_staff, 'Pilgrims, Grove Wardens', 'wood')
W('mason_mallet', "Mason's Mallet", 'Blunt', .6, w_mallet, "Builders, the King's repair crews", 'stone head')

def build_weapon(w):
    if w['id'] == 'twin_stilettos':
        a, ta = w_stiletto(-.05); b, tb = w_stiletto(.05)
        return Node(w['id'], children=[Node('stiletto_L', (0, 0, 0), a, [Node('tip', (ta[0], ta[1], 0))]), Node('stiletto_R', (0, 0, 0), b, [Node('tip_R', (tb[0], tb[1], 0))])],
                    extras={'family': w['fam'], 'length_m': w['length']})
    parts, tip = w['build']()
    return Node(w['id'], parts=parts, children=[Node('tip', (tip[0], tip[1], 0))], extras={'family': w['fam'], 'length_m': w['length'], 'grip': 'origin'})

# ---------------- foes ----------------
for n, c in dict(goo='#0e0c10', plate='#8a8e96', plate_dk='#5b5e63', harness='#3a2e26', strings='#c8c0d8', frost_tag='#96C4FF', chain='#4a4c52',
                 hunter='#5e5646', hunter_dk='#3e382e', spots='#262420', warden='#7d8086', warden_fur='#5a5a62', hulk='#4a3e34', hulk_dk='#2e2620', horn='#d8ccb4',
                 skirler='#2a2a2c', skirler_wing='#34303a', beak='#1a181c', binder='#4b4740', coil='#5f6b4a', coil_lt='#7a8a5a', cocoon='#a89a84', wasp='#1c2030', wasp_sheen='#34405e', wasp_band='#1e6a3a', wasp_wing='#2e7a4c',
                 wasp_wing_dk='#1a4a30', mandible='#5a2e16', stinger='#0e0e12', silk='#e0d8c8', hulk_plate='#2c3340', hulk_plate_lt='#3a4352', hulk_flesh='#5a2e24',
                 thrall='#3c3a36', thrall_dk='#1e1c1a', thrall_skin='#6e6a60', halberd_wood='#4a3a2a', eye_dull='#d8d0b0', stone_ball='#5a5650').items(): mat(n, c)
mat('wasp_eye', '#5a1410', emit='#3a0a06', rim=.3); mat('wasp_glow', '#8aff9a', emit='#3aff6a'); MATS['wasp_band']['rim'] = .5; MATS['wasp_wing']['rim'] = .6; MATS['wasp_wing_dk']['rim'] = .5; MATS['wasp_sheen']['rim'] = .4; mat('hulk_glow', '#ff8a2a', emit='#e8601a'); mat('stitch', '#141010'); mat('dead_hide', '#5a564c'); mat('bone_dull', '#a8a08c'); mat('rot', '#4a4e40'); mat('warden_trim', '#5a4a30'); mat('warden_cloth', '#221a24'); mat('warden_crest', '#3a1214'); mat('warden_iron', '#3a3c40'); mat('warden_iron_dk', '#24262a'); mat('sinew', '#5a2a2a'); mat('warden_eye', '#c8d88a', emit='#7a9a2a')

BONES = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'LeftShoulder', 'LeftUpperArm', 'LeftLowerArm', 'LeftHand', 'RightShoulder', 'RightUpperArm', 'RightLowerArm', 'RightHand',
         'LeftUpperLeg', 'LeftLowerLeg', 'LeftFoot', 'RightUpperLeg', 'RightLowerLeg', 'RightFoot']
PARENT = dict(Hips='Root', Spine='Hips', Chest='Spine', Neck='Chest', Head='Neck', LeftShoulder='Chest', LeftUpperArm='LeftShoulder', LeftLowerArm='LeftUpperArm', LeftHand='LeftLowerArm',
              RightShoulder='Chest', RightUpperArm='RightShoulder', RightLowerArm='RightUpperArm', RightHand='RightLowerArm', LeftUpperLeg='Hips', LeftLowerLeg='LeftUpperLeg', LeftFoot='LeftLowerLeg',
              RightUpperLeg='Hips', RightLowerLeg='RightUpperLeg', RightFoot='RightLowerLeg')

def skeleton(H, hunch=0.0, arm_len=1.0, leg_len=1.0, sh_w=.22, hip_w=.1, digi=False, head_fwd=0.0):
    """joint positions (world, metres) for a humanoid of height H. hunch tips the chest and head forward (+Z) and down."""
    s = H / 1.75; J = {}
    hip_y = .92 * s * leg_len
    J['Hips'] = np.array([0, hip_y, 0]); J['Spine'] = J['Hips'] + [0, .12 * s, .02 * hunch * s]
    J['Chest'] = J['Spine'] + [0, .2 * s * (1 - .35 * hunch), .18 * hunch * s]; J['Neck'] = J['Chest'] + [0, .2 * s * (1 - .5 * hunch), .2 * hunch * s]
    J['Head'] = J['Neck'] + [0, .08 * s * (1 - .6 * hunch), (.1 * hunch + head_fwd) * s]
    for side, sx in (('Left', 1), ('Right', -1)):
        J[side + 'Shoulder'] = J['Chest'] + [sx * .04 * s, .14 * s * (1 - .3 * hunch), .02 * hunch * s]
        J[side + 'UpperArm'] = J[side + 'Shoulder'] + [sx * sh_w * s * .8, 0, 0]
        J[side + 'LowerArm'] = J[side + 'UpperArm'] + [sx * .03 * s, -.29 * s * arm_len, .02 * s]
        J[side + 'Hand'] = J[side + 'LowerArm'] + [0, -.26 * s * arm_len, .05 * s]
        J[side + 'UpperLeg'] = J['Hips'] + [sx * hip_w * s, -.04 * s, 0]
        knee = [sx * .01 * s, -.42 * s * leg_len, (.06 if not digi else .14) * s]
        J[side + 'LowerLeg'] = J[side + 'UpperLeg'] + knee
        J[side + 'Foot'] = J[side + 'LowerLeg'] + [0, -(J[side + 'UpperLeg'][1] + knee[1]) + .07 * s, (-.05 if not digi else -.14) * s]
    return J

def assemble(name, J, parts_by_bone, extras, sockets=None):
    """parts_by_bone: {bone: [Part in world coords]} -> Node tree with pivots at joints."""
    nodes = {}
    def make(b):
        pos = J[b] if b != 'Root' else np.zeros(3)
        ps = parts_by_bone.get(b, [])
        for p in ps:
            p.V = p.V - pos
            if p.I is not None: p.I = p.I - pos
        nodes[b] = Node(b, pos, ps)
        return nodes[b]
    make('Root')
    for b in BONES: make(b)
    for b in BONES: nodes[PARENT[b]].children.append(nodes[b])
    for b in BONES: nodes[b].t = J[b] - (J[PARENT[b]] if PARENT[b] != 'Root' else 0)
    for k, v in parts_by_bone.items():
        if k not in nodes: raise KeyError(k)
    for b, lst in (sockets or {}).items():
        for nm, wp in lst: nodes[b].children.append(Node(nm, np.array(wp, float) - J[b]))
    return Node(name, children=[nodes['Root']], extras=extras)

def limbs(J, s, m_arm, m_leg, ra=.05, rl=.065, hand='paw', m_hand=None, foot='paw', m_foot=None, la=None):
    B = {}
    for side in ('Left', 'Right'):
        B[side + 'UpperArm'] = [P(seg(J[side + 'UpperArm'], J[side + 'LowerArm'], ra * s, ra * s * .85, 6), m_arm)]
        B[side + 'LowerArm'] = [P(seg(J[side + 'LowerArm'], J[side + 'Hand'], ra * s * .85, ra * s * .7, 6), la or m_arm)]
        h = J[side + 'Hand']; B[side + 'Hand'] = [P(ellipsoid(ra * s * .9, ra * s * 1.3, ra * s * .7, 3, 6), m_hand or m_arm, h + [0, -ra * s, 0])]
        B[side + 'UpperLeg'] = [P(seg(J[side + 'UpperLeg'], J[side + 'LowerLeg'], rl * s, rl * s * .8, 6), m_leg)]
        B[side + 'LowerLeg'] = [P(seg(J[side + 'LowerLeg'], J[side + 'Foot'], rl * s * .78, rl * s * .55, 6), m_leg)]
        f = J[side + 'Foot']; B[side + 'Foot'] = [P(box(rl * s * 1.4, rl * s * .9, rl * s * 3.0), m_foot or m_leg, f + [0, -f[1] + rl * s * .45, rl * s * .9])]
    return B

def add(B, bone, *parts): B.setdefault(bone, []).extend(parts)
def strings(B, J, s):
    for side, sx in (('Left', 1), ('Right', -1)):
        a = J[side + 'UpperArm'] + [0, .05 * s, 0]; add(B, side + 'Shoulder', P(seg(a, a + [sx * .05 * s, .55 * s, -.05 * s], .004, .002, 4), 'strings'))
def goo_seam(B, bone, p0, p1, s): add(B, bone, P(seg(p0, p1, .012 * s, .012 * s, 4), 'goo'))
def frost_tag(B, J, s, bone='Chest'): add(B, bone, P(box(.06 * s, .09 * s, .01 * s), 'frost_tag', J[bone] + [.08 * s, .02 * s, .14 * s]))
def harness(B, J, s, r):
    c = J['Chest']; add(B, 'Chest', P(seg(c + [.15 * s, .12 * s, r], c + [-.15 * s, -.1 * s, r], .018 * s, .018 * s, 4), 'harness'), P(seg(c + [-.15 * s, .12 * s, -r], c + [.15 * s, -.1 * s, -r], .018 * s, .018 * s, 4), 'harness'))

def torso(B, J, s, w, d, m, belly=1.0):
    add(B, 'Hips', P(ellipsoid(w * .85 * s, .11 * s, d * .85 * s, 4, 8), m, J['Hips'] + [0, .03 * s, 0]))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], w * .78 * s * belly, w * .85 * s, 8, 1, d / w), m))
    add(B, 'Chest', P(ellipsoid(w * s, .17 * s, d * s, 4, 8), m, (J['Chest'] + J['Neck']) / 2))
    add(B, 'Neck', P(seg(J['Neck'], J['Head'], .05 * s, .045 * s, 6), m))

def snout_head(B, J, s, m, skull, snout_len, snout_r, ear='up', m2=None, jaw_open=0.0, extra=None):
    h = J['Head'] + [0, .06 * s, 0]
    add(B, 'Head', P(ellipsoid(skull * s, skull * .9 * s, skull * 1.05 * s, 4, 8), m, h))
    add(B, 'Head', P(seg(h + [0, 0, skull * .5 * s], h + [0, -.02 * s, (skull * .6 + snout_len) * s], snout_r * s, snout_r * .6 * s, 6), m2 or m))
    if jaw_open: add(B, 'Head', P(seg(h + [0, -.05 * s, skull * .5 * s], h + [0, -.05 * s - jaw_open * s, (skull * .5 + snout_len * .85) * s], snout_r * .7 * s, snout_r * .45 * s, 5), m2 or m))
    if ear:
        for sx in (1, -1): add(B, 'Head', P(prism(3, .04 * s, 0, (.12 if ear == 'up' else .06) * s), m, h + [sx * skull * .55 * s, skull * .6 * s, -.02 * s], rz=-sx * 18))
    add(B, 'Head', P(ellipsoid(.014 * s, .01 * s, .01 * s, 3, 5), 'eye_dull', h + [skull * .45 * s, skull * .2 * s, skull * .8 * s]), P(ellipsoid(.014 * s, .01 * s, .01 * s, 3, 5), 'eye_dull', h + [-skull * .45 * s, skull * .2 * s, skull * .8 * s]))
    return h

FOES = []
def F(id, name, H, build, note): FOES.append(dict(id=id, name=name, H=H, build=build, note=note))

def f_hunter(H):
    J = skeleton(H, hunch=1.0, arm_len=1.35, leg_len=.8, sh_w=.2, digi=True, head_fwd=.05); s = H / 1.75
    B = limbs(J, s, 'hunter', 'hunter_dk', .045, .055)
    torso(B, J, s, .17, .14, 'hunter'); h = snout_head(B, J, s, 'hunter', .1, .14, .055, 'up', 'hunter_dk', jaw_open=.06)
    for i, (dx, dy) in enumerate([(.08, .05), (-.07, .0), (.03, -.07), (-.1, .08)]): add(B, 'Chest', P(ellipsoid(.03 * s, .03 * s, .01 * s, 3, 5), 'spots', (J['Chest'] + J['Neck']) / 2 + [dx * s, dy * s, -.13 * s]))
    add(B, 'Neck', P(prism(4, .03 * s, .01 * s, .2 * s), 'hunter_dk', J['Neck'] + [0, .02 * s, -.04 * s], rx=-40))
    add(B, 'Hips', P(seg(J['Hips'] + [0, 0, -.1 * s], J['Hips'] + [0, -.15 * s, -.35 * s], .03 * s, .01 * s, 5), 'hunter_dk'))
    harness(B, J, s, .1 * s); strings(B, J, s); frost_tag(B, J, s); goo_seam(B, 'Spine', J['Spine'] + [.1 * s, 0, .1 * s], J['Chest'] + [.1 * s, 0, .14 * s], s)
    return J, B
def f_warden(H):
    # Warden v2 (Oriid: act like Halo's Elites, leaders with honour): a wolf war-captain standing tall and proud,
    # chest out, head high. Ornate plate with brass trim, a swept helm crest, a Cult-violet tabard and cape,
    # honour tokens on the belt. Keeps the crook-halberd and the Hulk chain (it leads the brute).
    J = skeleton(H, hunch=.0, sh_w=.3, digi=True, head_fwd=.02); s = H / 1.75
    B = limbs(J, s, 'warden_fur', 'warden_fur', .055, .07, m_hand='warden_fur', m_foot='warden_iron_dk')
    torso(B, J, s, .21, .16, 'warden_fur'); h = snout_head(B, J, s, 'warden_fur', .1, .14, .05, 'up', 'warden_fur')
    c = (J['Chest'] + J['Neck']) / 2
    # breastplate pushed out, back plate, brass trim lines
    add(B, 'Chest', P(box(.44 * s, .32 * s, .1 * s), 'warden_iron', c + [0, 0, .13 * s], rx=-8), P(box(.44 * s, .28 * s, .08 * s), 'warden_iron_dk', c + [0, 0, -.13 * s]),
        P(box(.46 * s, .025 * s, .11 * s), 'warden_trim', c + [0, .15 * s, .13 * s]), P(box(.025 * s, .3 * s, .02 * s), 'warden_trim', c + [0, 0, .19 * s], rx=-8))
    add(B, 'Spine', P(box(.36 * s, .14 * s, .3 * s), 'warden_iron_dk', J['Spine'] + [0, .07 * s, 0]))
    # tall layered pauldrons with brass edges
    for side, sx in (('Left', 1), ('Right', -1)):
        u = J[side + 'UpperArm']
        for k in range(3):
            add(B, side + 'Shoulder', P(ellipsoid((.14 - .02 * k) * s, .05 * s, .13 * s, 3, 8), 'warden_iron' if k != 1 else 'warden_trim', u + [sx * .02 * k * s, (.08 - .05 * k) * s, 0], rz=-sx * (10 + 12 * k)))
        add(B, side + 'Shoulder', P(prism(4, .03 * s, 0, .14 * s), 'warden_trim', u + [sx * .04 * s, .12 * s, 0], rz=-sx * 30))
        add(B, side + 'LowerArm', P(seg(J[side + 'LowerArm'], J[side + 'Hand'], .07 * s, .06 * s, 6), 'warden_iron'))
        add(B, side + 'LowerLeg', P(box(.11 * s, .32 * s, .06 * s), 'warden_iron', (J[side + 'LowerLeg'] + J[side + 'Foot']) / 2 + [0, .04 * s, .06 * s]))
    # helm: brow plate, cheek guards and a swept crimson crest
    add(B, 'Head', P(box(.18 * s, .05 * s, .16 * s), 'warden_iron', h + [0, .07 * s, .02 * s], rx=-10), P(box(.19 * s, .015 * s, .17 * s), 'warden_trim', h + [0, .045 * s, .03 * s], rx=-10))
    for sx in (1, -1): add(B, 'Head', P(box(.03 * s, .09 * s, .1 * s), 'warden_iron', h + [sx * .1 * s, -.01 * s, .04 * s]))
    crest = [(0, 0), (.06, .14), (-.06, .3), (-.26, .38), (-.18, .22), (-.12, .04)]
    add(B, 'Head', P(extrude([(z * s, y * s) for z, y in crest], .03 * s), 'warden_crest', h + [0, .09 * s, .04 * s], ry=-90))
    # tabard front and back, cape from the shoulders, belt with honour tokens
    hp = J['Hips']
    add(B, 'Hips', P(prism(8, .17 * s, .2 * s, .14 * s), 'warden_iron_dk', hp + [0, -.1 * s, 0]), P(prism(8, .2 * s, .2 * s, .04 * s), 'warden_trim', hp + [0, .02 * s, 0]),
        P(extrude([(-.12 * s, 0), (.12 * s, 0), (.1 * s, -.6 * s), (0, -.66 * s), (-.1 * s, -.6 * s)], .015 * s), 'warden_cloth', hp + [0, -.02 * s, .19 * s]))
    for k, x in enumerate((-.15, -.09, .09, .15)):
        add(B, 'Hips', P(prism(4, .02 * s, 0, .07 * s), 'horn', hp + [x * s, -.04 * s, .17 * s], rx=180), P(ellipsoid(.022 * s, .022 * s, .018 * s, 3, 6), 'horn', hp + [x * s, -.02 * s, .18 * s]))
    cape = [(-.24, 0), (.24, 0), (.3, -1.05), (0, -1.12), (-.3, -1.05)]
    add(B, 'Chest', P(extrude([(x * s, y * s) for x, y in cape], .02 * s), 'warden_cloth', c + [0, .14 * s, -.2 * s], rx=-6),
        P(box(.5 * s, .04 * s, .05 * s), 'warden_trim', c + [0, .14 * s, -.19 * s]))
    # crook-halberd in the right hand: shaft 2.4 m, blade and crook at the top, a crimson pennant
    hd = J['RightHand'] + [0, -.05 * s, 0]
    add(B, 'RightHand', P(seg(hd + [0, -.9, 0], hd + [0, 1.5, 0], .022, .022, 6), 'halberd_wood'), P(extrude([(0, 0), (.16, -.07), (.25, .06), (.24, .22), (.15, .34), (0, .28)], .012), 'steel', hd + [.02, 1.12, 0]),
        P(seg(hd + [0, 1.5, 0], hd + [-.12, 1.62, 0], .014, .014, 5), 'dark'), P(seg(hd + [-.12, 1.62, 0], hd + [-.2, 1.5, 0], .014, .01, 5), 'dark'),
        P(extrude([(0, 0), (-.28, -.05), (-.22, -.14), (-.3, -.24), (0, -.2)], .008), 'warden_crest', hd + [-.01, 1.05, 0]))
    # the Hulk's chain from the left hand
    lh = J['LeftHand'] + [0, -.08 * s, 0]
    for i in range(6): add(B, 'LeftHand', P(prism(4, .03, .03, .015), 'chain', lh + [.02 * i, -.05 * i, .06 * i], rx=90 if i % 2 else 0))
    # abomination: sickly eyes, torn cape, bone spurs breaking through the plate, raw sinew at the joints
    for sx in (1, -1): add(B, 'Head', P(ellipsoid(.016 * s, .011 * s, .01 * s, 3, 5), 'warden_eye', h + [sx * .045 * s, .02 * s, .1 * s]))
    for k, x in enumerate((-.2, -.07, .08, .21)): add(B, 'Chest', P(prism(3, .06 * s, 0, (.12 + .05 * (k % 2)) * s), 'warden_cloth', c + [x * s, -.95 * s, -.27 * s], rx=180))
    for (bone, at, rx, rz) in [('Chest', c + [.12 * s, .05 * s, -.2 * s], -60, -20), ('Chest', c + [-.1 * s, -.08 * s, -.22 * s], -70, 15), ('Spine', J['Spine'] + [.16 * s, .05 * s, .05 * s], 0, -70), ('LeftLowerArm', J['LeftLowerArm'] + [.05 * s, -.08 * s, -.05 * s], -60, -30)]:
        add(B, bone, P(prism(4, .025 * s, 0, .13 * s), 'horn', at, rx=rx, rz=rz))
    for side in ('Left', 'Right'):
        add(B, side + 'LowerLeg', P(ellipsoid(.05 * s, .05 * s, .05 * s, 3, 6), 'sinew', J[side + 'LowerLeg'])); add(B, side + 'LowerArm', P(ellipsoid(.045 * s, .045 * s, .045 * s, 3, 6), 'sinew', J[side + 'LowerArm']))
    strings(B, J, s); frost_tag(B, J, s); goo_seam(B, 'Spine', J['Spine'] + [-.12 * s, 0, .1 * s], J['Chest'] + [-.13 * s, 0, .1 * s], s)
    return J, B
def chain_seg(B, bone, pts, radii, mats, n=8):
    """a tapered body along a path of points, alternating materials (abdomen bands, legs)"""
    for i in range(len(pts) - 1):
        add(B, bone, P(seg(pts[i], pts[i + 1], radii[i], radii[i + 1], n), mats[i % len(mats)]))
HULK_LEFT = 'empty'  # Oriid 12/03: three variants that need different approaches: 'empty' (cult_hulk), 'claw' (cult_hulk_claw), 'shield' (cult_hulk_shield). Also drawn: 'twin_ball', 'gore_horn', 'flail'
def spike_ball(B, bone, at, r, s, n=18, skip_up=.8, m='hulk_plate'):
    add(B, bone, P(ellipsoid(r, r, r, 6, 12), m, at))
    for k in range(n):
        y = 1 - 2 * (k + .5) / n; rr = math.sqrt(1 - y * y); a = k * 2.39996; v = np.array([math.cos(a) * rr, y, math.sin(a) * rr])
        if v[1] > skip_up: continue
        add(B, bone, P(seg(at + v * r * .9, at + v * r * 1.8, .045 * s, .0, 5), 'horn'))
def hulk_left(B, J, s, opt):
    la, lh = J['LeftLowerArm'], J['LeftHand']
    if opt == 'empty':  # a bare fist: grabs, shoves and backhands; nothing to hide behind
        add(B, 'LeftLowerArm', P(ellipsoid(.14 * s, .2 * s, .14 * s, 4, 8), 'hulk_plate_lt', (la + lh) / 2))
        f0 = lh + [0, -.1 * s, .02 * s]; add(B, 'LeftHand', P(ellipsoid(.15 * s, .15 * s, .14 * s, 5, 10), 'hulk_dk', f0))
        for k in range(4): add(B, 'LeftHand', P(prism(4, .022 * s, 0, .06 * s), 'horn', f0 + [(-.075 + .05 * k) * s, -.03 * s, .12 * s], rx=90))
    elif opt == 'shield':  # a curved shell shield, like a slice of its own back
        mid = (la + lh) / 2 + [.14 * s, -.06 * s, .12 * s]
        add(B, 'LeftLowerArm', P(ellipsoid(.08 * s, .5 * s, .34 * s, 5, 12), 'hulk_plate', mid, ry=-65),
            P(ellipsoid(.06 * s, .4 * s, .27 * s, 5, 12), 'hulk_plate_lt', mid + rotm(0, -65, 0) @ np.array([.04 * s, 0, 0]), ry=-65))
        for (y, z) in [(.3, 0), (0, .18), (0, -.18), (-.3, 0), (0, 0)]:
            q = mid + rotm(0, -65, 0) @ np.array([.08 * s, y * s, z * s]); add(B, 'LeftLowerArm', P(prism(5, .035 * s, 0, .14 * s), 'horn', q, rz=-90, ry=-65))
    elif opt == 'twin_ball':  # a second spiked ball glove: a pure brawler, both fists are weapons
        add(B, 'LeftLowerArm', P(seg(la, lh, .13 * s, .15 * s, 8), 'harness'))
        add(B, 'LeftHand', P(prism(10, .14 * s, .16 * s, .1 * s), 'harness', lh + [0, -.02 * s, .02 * s])); spike_ball(B, 'LeftHand', lh + [0, -.16 * s, .03 * s], .2 * s, s)
    elif opt == 'gore_horn':  # a great bone horn grows out along the forearm, for gore charges and upward rips
        add(B, 'LeftLowerArm', P(ellipsoid(.14 * s, .2 * s, .14 * s, 4, 8), 'hulk_plate_lt', (la + lh) / 2))
        b0 = (la + lh) / 2 + [.04 * s, 0, .08 * s]; pts = [b0, b0 + np.array([.04, -.2, .2]) * s, b0 + np.array([.06, -.25, .5]) * s, b0 + np.array([.05, -.12, .78]) * s]
        for k in range(3): add(B, 'LeftLowerArm', P(seg(pts[k], pts[k + 1], (.1 - .03 * k) * s, (.07 - .03 * k) * s if k < 2 else 0, 7), 'horn'))
        add(B, 'LeftHand', P(ellipsoid(.12 * s, .14 * s, .12 * s, 4, 8), 'hulk_dk', lh + [0, -.08 * s, 0]))
    elif opt == 'flail':  # the chain wraps the forearm and drags a spiked boulder, swung in wide arcs
        add(B, 'LeftLowerArm', P(seg(la, lh, .12 * s, .13 * s, 8), 'harness'))
        for k in range(4): add(B, 'LeftLowerArm', P(prism(10, .135 * s, .135 * s, .025 * s), 'chain', la + (lh - la) * (.15 + .22 * k)))
        p = lh + [0, -.1 * s, 0]
        g = np.array([p[0] + .25 * s, .26 * s, p[2] + .45 * s])  # the boulder rests on the ground ahead of it
        for k in range(1, 6): q = p + (g - p) * k / 6; add(B, 'LeftHand', P(prism(4, .04 * s, .04 * s, .02 * s), 'chain', q, rx=90 if k % 2 else 0))
        spike_ball(B, 'LeftHand', g, .26 * s, s, 22, 2, 'stone_ball')
    elif opt == 'claw':  # one huge crushing claw for grabs and throws
        # Oriid card 12/09: a much bigger claw so it reads apart from the empty hand at a glance
        add(B, 'LeftLowerArm', P(ellipsoid(.21 * s, .28 * s, .21 * s, 5, 10), 'hulk_plate', (la + lh) / 2))
        for k in range(3): add(B, 'LeftLowerArm', P(prism(5, .04 * s, 0, .16 * s), 'horn', la + (lh - la) * (.25 + .22 * k) + [.12 * s, 0, -.06 * s], rz=-80))
        c0 = lh + [0, -.12 * s, .06 * s]
        add(B, 'LeftHand', P(ellipsoid(.34 * s, .27 * s, .36 * s, 6, 12), 'hulk_plate_lt', c0), P(ellipsoid(.26 * s, .2 * s, .28 * s, 5, 10), 'hulk_dk', c0 + [0, -.08 * s, .08 * s]))
        for dx, L in ((.2, 2.3), (-.2, 1.9)):
            p1 = c0 + np.array([dx, -.2, .24]) * s * L / 1.5; p2 = p1 + np.array([-dx * .7, -.16, .24]) * s * L / 1.5
            add(B, 'LeftHand', P(seg(c0 + [dx * s, -.06 * s, .12 * s], p1, .12 * s, .095 * s, 8), 'hulk_plate'), P(seg(p1, p2, .095 * s, 0, 8), 'horn'))
            for k in (1, 2): add(B, 'LeftHand', P(prism(4, .025 * s, 0, .07 * s), 'horn', p1 + (p2 - p1) * (k / 3) + [-dx * .3 * s, 0, 0], rz=90 if dx > 0 else -90))
def f_hulk(H, left=None):
    # Brute v3 (Oriid: brutish like Halo's Hunters; v2 "can't tell what it is"): a hunched boar-ox giant whose back
    # is an armadillo shell of curved plates with bone spines, orange glowing flesh in the gaps. Its face pushes out
    # under a plated hood: snout, tusks, glowing eyes, short horns. A curved shell shield grows from the left forearm,
    # a knuckled bone club from the right fist.
    J = skeleton(H, hunch=1.0, arm_len=1.25, leg_len=.72, sh_w=.42, hip_w=.17, head_fwd=.08); s = H / 1.75
    B = limbs(J, s, 'hulk', 'hulk', .1, .11, m_hand='hulk_dk', m_foot='hulk_dk')
    torso(B, J, s, .3, .26, 'hulk', 1.15); c = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(.3 * s, .26 * s, .26 * s, 5, 10), 'hulk', c + [0, -.04 * s, .02 * s]), P(ellipsoid(.22 * s, .18 * s, .1 * s, 4, 8), 'hulk_flesh', c + [0, -.1 * s, .2 * s]))
    # the shell: overlapping curved plates following the back from the neck to the hips, glowing seams, a spine on each
    back = [(J['Neck'] + [0, .1 * s, -.06 * s], .3, -60), (c + [0, .14 * s, -.16 * s], .38, -35), (J['Chest'] + [0, .02 * s, -.22 * s], .4, -10),
            (J['Spine'] + [0, .02 * s, -.2 * s], .36, 10), (J['Hips'] + [0, .02 * s, -.16 * s], .3, 30)]
    for k, (p, w, rx) in enumerate(back):
        bone = 'Chest' if k < 3 else ('Spine' if k == 3 else 'Hips')
        add(B, bone, P(ellipsoid(w * 1.05 * s, .07 * s, .17 * s, 4, 10), 'hulk_glow', p + [0, -.03 * s, .02 * s], rx=rx),
            P(ellipsoid(w * s, .1 * s, .2 * s, 4, 10), 'hulk_plate' if k % 2 == 0 else 'hulk_plate_lt', p, rx=rx))
        add(B, bone, P(prism(5, .045 * s, 0, (.26 - .03 * abs(k - 1)) * s), 'horn', p + [0, .06 * s, -.03 * s], rx=rx - 30))
        for sx in (1, -1): add(B, bone, P(prism(4, .03 * s, 0, .14 * s), 'horn', p + [sx * w * .7 * s, .02 * s, -.02 * s], rx=rx - 30, rz=-sx * 40))
    # shoulders: domed shell pauldrons
    for side, sx in (('Left', 1), ('Right', -1)):
        u = J[side + 'UpperArm']
        add(B, side + 'Shoulder', P(ellipsoid(.19 * s, .15 * s, .2 * s, 5, 10), 'hulk_plate', u + [sx * .02 * s, .08 * s, -.02 * s]), P(prism(5, .04 * s, 0, .2 * s), 'horn', u + [sx * .06 * s, .2 * s, -.06 * s], rx=-20, rz=-sx * 30))
        add(B, side + 'LowerArm', P(ellipsoid(.12 * s, .17 * s, .12 * s, 4, 8), 'hulk_plate_lt', (J[side + 'LowerArm'] + J[side + 'Hand']) / 2 + [sx * .03 * s, 0, -.02 * s]))
        add(B, side + 'UpperLeg', P(ellipsoid(.15 * s, .2 * s, .15 * s, 4, 8), 'hulk_plate_lt', (J[side + 'UpperLeg'] + J[side + 'LowerLeg']) / 2 + [sx * .03 * s, 0, .03 * s]))
        add(B, side + 'LowerLeg', P(ellipsoid(.09 * s, .16 * s, .07 * s, 4, 8), 'hulk_plate', (J[side + 'LowerLeg'] + J[side + 'Foot']) / 2 + [0, .03 * s, .06 * s]))
    add(B, 'Hips', P(ellipsoid(.3 * s, .14 * s, .26 * s, 4, 10), 'hulk_dk', J['Hips'] + [0, -.05 * s, 0]))
    # head: pushed forward under a plated hood
    h = J['Head'] + [0, -.02 * s, .1 * s]
    add(B, 'Neck', P(seg(J['Neck'], J['Head'] + [0, 0, .06 * s], .12 * s, .1 * s, 8), 'hulk_flesh'))
    add(B, 'Head', P(ellipsoid(.13 * s, .12 * s, .14 * s, 5, 10), 'hulk_dk', h), P(seg(h + [0, -.02 * s, .08 * s], h + [0, -.06 * s, .26 * s], .085 * s, .06 * s, 8), 'hulk'),
        P(ellipsoid(.05 * s, .04 * s, .02 * s, 3, 6), 'hulk_dk', h + [0, -.06 * s, .27 * s]),
        P(ellipsoid(.17 * s, .08 * s, .17 * s, 4, 10), 'hulk_plate', h + [0, .09 * s, -.01 * s], rx=-12), P(prism(5, .03 * s, 0, .12 * s), 'horn', h + [0, .15 * s, -.04 * s], rx=-40))
    for sx in (1, -1):
        add(B, 'Head', P(ellipsoid(.022 * s, .016 * s, .012 * s, 3, 6), 'hulk_glow', h + [sx * .07 * s, .03 * s, .12 * s]),
            P(seg(h + [sx * .09 * s, .07 * s, 0], h + [sx * .24 * s, .14 * s, .06 * s], .03 * s, .008 * s, 5), 'horn'),
            P(seg(h + [sx * .05 * s, -.08 * s, .2 * s], h + [sx * .09 * s, .02 * s, .28 * s], .02 * s, .004 * s, 5), 'horn'))
    for i in range(10):
        a = 2 * math.pi * i / 10; add(B, 'Neck', P(prism(4, .028 * s, .028 * s, .016 * s), 'chain', J['Neck'] + [math.cos(a) * .15 * s, .0, math.sin(a) * .15 * s], rx=90, ry=math.degrees(a)))
    hulk_left(B, J, s, left or HULK_LEFT)
    # right fist: a spiked ball glove (Oriid) for charges and swings, strapped over the forearm
    rh = J['RightHand'] + [0, -.16 * s, .03 * s]
    add(B, 'RightHand', P(ellipsoid(.2 * s, .2 * s, .2 * s, 6, 12), 'hulk_plate', rh), P(prism(10, .14 * s, .16 * s, .1 * s), 'harness', J['RightHand'] + [0, -.02 * s, .02 * s]))
    for k in range(18):
        y = 1 - 2 * (k + .5) / 18; r = math.sqrt(1 - y * y); a = k * 2.39996
        n = np.array([math.cos(a) * r, y, math.sin(a) * r])
        if n[1] > .8: continue  # the wrist side stays clear
        add(B, 'RightHand', P(seg(rh + n * .18 * s, rh + n * .36 * s, .045 * s, .0, 5), 'horn'))
    add(B, 'RightLowerArm', P(seg(J['RightLowerArm'], J['RightHand'], .13 * s, .15 * s, 8), 'harness'), P(prism(10, .155 * s, .155 * s, .03 * s), 'chain', J['RightLowerArm'] + (J['RightHand'] - J['RightLowerArm']) * .4))
    strings(B, J, s); frost_tag(B, J, s); goo_seam(B, 'Chest', c + [.22 * s, -.05 * s, .14 * s], c + [.14 * s, .1 * s, .2 * s], s)
    return J, B
def f_skirler(H):
    J = skeleton(H, hunch=.35, arm_len=1.25, sh_w=.2, digi=True); s = H / 1.75
    B = limbs(J, s, 'skirler', 'skirler', .035, .045, m_foot='beak')
    torso(B, J, s, .15, .12, 'skirler'); h = J['Head'] + [0, .06 * s, 0]
    add(B, 'Head', P(ellipsoid(.09 * s, .085 * s, .1 * s, 4, 8), 'skirler', h), P(prism(4, .035 * s, 0, .17 * s), 'beak', h + [0, -.01 * s, .08 * s], rx=90))
    add(B, 'Head', P(ellipsoid(.012 * s, .012 * s, .008 * s, 3, 5), 'eye_dull', h + [.05 * s, .03 * s, .07 * s]), P(ellipsoid(.012 * s, .012 * s, .008 * s, 3, 5), 'eye_dull', h + [-.05 * s, .03 * s, .07 * s]))
    for side, sx in (('Left', 1), ('Right', -1)):
        ua, la, hd = J[side + 'UpperArm'], J[side + 'LowerArm'], J[side + 'Hand']
        add(B, side + 'LowerArm', P(extrude([(0, 0), (sx * .05, -.02), (sx * .1, -.5), (0, -.62)], .008), 'skirler_wing', la + [0, 0, -.05 * s], ry=0))
        add(B, side + 'UpperArm', P(extrude([(0, 0), (sx * .02, -.3), (0, -.36), (-sx * .02, -.05)], .008), 'skirler_wing', ua + [0, 0, -.06 * s]))
    strings(B, J, s); frost_tag(B, J, s); goo_seam(B, 'Spine', J['Spine'] + [.09 * s, 0, .08 * s], J['Chest'] + [.1 * s, 0, .1 * s], s)
    return J, B
def f_binder(H):
    # Cazador-style hunting wasp: blue-black chitin, shiny green wings and bands (Oriid), swollen striped abdomen and stinger.
    # It keeps a little of the old hybrid: the long grabbing forearms (now raptorial hooks) and the upright hunch.
    J = skeleton(H, hunch=.75, arm_len=1.4, leg_len=1.05, sh_w=.16, hip_w=.09, digi=True, head_fwd=.08); s = H / 1.75
    B = {}
    # thorax and the thin waist (petiole)
    c = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(.15 * s, .15 * s, .19 * s, 5, 10), 'wasp', c, rx=-25), P(ellipsoid(.11 * s, .05 * s, .13 * s, 3, 8), 'wasp_sheen', c + [0, .12 * s, -.02 * s], rx=-25))
    add(B, 'Spine', P(seg(J['Spine'] + [0, -.04 * s, -.02 * s], J['Chest'] + [0, -.04 * s, 0], .03 * s, .05 * s, 6), 'wasp'))
    # abdomen: hangs back and down from the waist, banded black and rust, ends in a long stinger
    a0 = J['Hips'] + [0, .06 * s, -.02 * s]; pts, rad = [], []
    for k in range(8):
        t = k / 7; pts.append(a0 + np.array([0, (-.06 - .38 * t * t) * s, (-.05 - .52 * t) * s])); rad.append([.04, .12, .16, .17, .16, .13, .08, .03][k] * s)
    chain_seg(B, 'Hips', pts, rad, ['wasp', 'wasp_band'], 10)
    tip = pts[-1]; add(B, 'Hips', P(seg(tip, tip + np.array([0, -.16 * s, -.12 * s]), .025 * s, .0, 6), 'stinger'))
    add(B, 'Hips', P(ellipsoid(.03 * s, .03 * s, .03 * s, 3, 6), 'wasp_glow', tip + np.array([0, -.03 * s, -.02 * s])))
    # four wings from the back of the thorax, raised in a V, rust orange
    wing = [(0, 0), (.12, .05), (.42, .09), (.68, .05), (.74, -.01), (.6, -.07), (.3, -.08), (.08, -.04)]
    for sx in (1, -1):
        for k, (L, ry, rz) in enumerate([(1.0, 38, 32), (.72, 55, 18)]):
            poly = [(sx * x * L * s, y * L * s) for x, y in wing]
            add(B, 'Chest', P(extrude(poly, .01 * s), 'wasp_wing' if k == 0 else 'wasp_wing_dk', c + [sx * .06 * s, .1 * s, -.1 * s - k * .03 * s], rx=90, ry=sx * ry, rz=sx * rz))
    # head: wide wasp head, big compound eyes, mandibles, curled antennae
    h = J['Head'] + [0, .05 * s, .02 * s]
    add(B, 'Neck', P(seg(J['Neck'], J['Head'], .035 * s, .03 * s, 6), 'wasp'))
    add(B, 'Head', P(ellipsoid(.1 * s, .095 * s, .075 * s, 5, 10), 'wasp', h), P(box(.07 * s, .05 * s, .02 * s), 'wasp_band', h + [0, -.04 * s, .07 * s]))
    for sx in (1, -1):
        add(B, 'Head', P(ellipsoid(.05 * s, .085 * s, .055 * s, 4, 8), 'wasp_eye', h + [sx * .075 * s, .01 * s, .02 * s], rz=sx * 12))
        add(B, 'Head', P(ellipsoid(.01 * s, .01 * s, .01 * s, 3, 5), 'wasp_glow', h + [sx * .025 * s, .085 * s, .03 * s]))
        m0 = h + [sx * .045 * s, -.08 * s, .06 * s]; m1 = m0 + [sx * .02 * s, -.05 * s, .06 * s]; m2 = m1 + [-sx * .05 * s, -.01 * s, .03 * s]
        add(B, 'Head', P(seg(m0, m1, .018 * s, .014 * s, 5), 'mandible'), P(seg(m1, m2, .014 * s, .002 * s, 5), 'mandible'))
        a = [h + [sx * .025 * s, .06 * s, .07 * s]]
        for d in ([sx * .03, .1, .08], [sx * .06, .1, .07], [sx * .08, .04, .09], [sx * .05, -.04, .08]): a.append(a[-1] + np.array(d) * s)
        chain_seg(B, 'Head', a, [.009 * s, .008 * s, .007 * s, .006 * s, .005 * s], ['wasp', 'wasp', 'wasp_band', 'wasp_band'], 5)
    # forelimbs: long raptorial arms (the old Binder's grab), spined, ending in paired hooks
    for side, sx in (('Left', 1), ('Right', -1)):
        ua, la, hd = J[side + 'UpperArm'], J[side + 'LowerArm'], J[side + 'Hand']
        add(B, side + 'Shoulder', P(ellipsoid(.05 * s, .04 * s, .05 * s, 3, 6), 'wasp', ua))
        add(B, side + 'UpperArm', P(seg(ua, la, .035 * s, .03 * s, 6), 'wasp'))
        add(B, side + 'LowerArm', P(seg(la, hd, .032 * s, .02 * s, 6), 'wasp'), P(ellipsoid(.035 * s, .035 * s, .035 * s, 3, 6), 'wasp_band', la))
        for k in range(4):
            q = la + (hd - la) * (.2 + .2 * k); add(B, side + 'LowerArm', P(prism(4, .012 * s, 0, .06 * s), 'stinger', q + [0, 0, .02 * s], rx=70))
        for dz, L in ((.03, 1.0), (-.03, .75)):
            h0 = hd + [0, -.01 * s, dz * s]; h1 = h0 + np.array([sx * .01, -.1 * L, .06]) * s; h2 = h1 + np.array([0, .02, .06 * L]) * s
            add(B, side + 'Hand', P(seg(h0, h1, .016 * s, .01 * s, 5), 'wasp'), P(seg(h1, h2, .01 * s, .001 * s, 5), 'stinger'))
    # middle pair of legs, splayed from the thorax underside
    for sx in (1, -1):
        p0 = J['Chest'] + [sx * .08 * s, -.02 * s, .02 * s]; p1 = p0 + np.array([sx * .3, .06, .05]) * s; p2 = p1 + np.array([sx * .1, -.38, -.04]) * s; p3 = p2 + np.array([sx * .05, -.2, -.02]) * s
        chain_seg(B, 'Chest', [p0, p1, p2, p3], [.025 * s, .02 * s, .015 * s, .005 * s], ['wasp', 'wasp_band', 'wasp'], 6)
    # hind legs on the skeleton's legs: thin, spined, rust-banded joints
    for side, sx in (('Left', 1), ('Right', -1)):
        ul, ll, ft = J[side + 'UpperLeg'], J[side + 'LowerLeg'], J[side + 'Foot']
        add(B, side + 'UpperLeg', P(seg(ul, ll, .045 * s, .035 * s, 6), 'wasp'))
        add(B, side + 'LowerLeg', P(seg(ll, ft, .03 * s, .02 * s, 6), 'wasp'), P(ellipsoid(.04 * s, .04 * s, .04 * s, 3, 6), 'wasp_band', ll))
        for k in range(3):
            q = ll + (ft - ll) * (.25 + .25 * k); add(B, side + 'LowerLeg', P(prism(4, .01 * s, 0, .05 * s), 'stinger', q + [0, 0, -.02 * s], rx=-110))
        add(B, side + 'Foot', P(seg(ft, ft + np.array([0, -ft[1] + .015 * s, .14 * s]), .018 * s, .01 * s, 5), 'wasp'),
            P(seg(ft + np.array([0, -ft[1] + .015 * s, .14 * s]), ft + np.array([0, -ft[1], .2 * s]), .01 * s, .001 * s, 4), 'stinger'))
        add(B, 'Hips', P(ellipsoid(.06 * s, .05 * s, .05 * s, 3, 6), 'wasp', ul))
    strings(B, J, s); frost_tag(B, J, s); goo_seam(B, 'Chest', c + [.1 * s, .02 * s, .12 * s], c + [.13 * s, .1 * s, .05 * s], s)
    return J, B
def f_thrall(H):
    J = skeleton(H, hunch=.78, arm_len=1.34, head_fwd=.07); s = H / 1.75  # Oriid card 12/09: hunched, long-armed (reads apart from the upright cultist)
    J['Head'] = J['Head'] + [.03 * s, -.04 * s, 0]  # the head lags to one side
    B = limbs(J, s, 'thrall', 'thrall_dk', .04, .055, m_hand='thrall_skin')
    torso(B, J, s, .16, .11, 'thrall'); h = J['Head'] + [0, .07 * s, 0]
    add(B, 'Head', P(ellipsoid(.085 * s, .1 * s, .09 * s, 4, 8), 'thrall_skin', h), P(prism(6, .1 * s, .07 * s, .14 * s), 'thrall_dk', h + [0, -.02 * s, -.01 * s]))
    add(B, 'Hips', P(prism(7, .16 * s, .24 * s, .5 * s), 'thrall', J['Hips'] + [0, -.5 * s, 0]))
    harness(B, J, s, .1 * s); strings(B, J, s); goo_seam(B, 'Chest', J['Chest'] + [.08 * s, .05 * s, .1 * s], J['Neck'] + [.05 * s, 0, .07 * s], s)
    return J, B

def stitch(B, bone, p0, p1, s, n=6):
    """a sewn seam: a dark line with cross stitches across it"""
    p0, p1 = np.asarray(p0, float), np.asarray(p1, float); d = p1 - p0; L = np.linalg.norm(d)
    add(B, bone, P(seg(p0, p1, .01 * s, .01 * s, 4), 'stitch'))
    side = np.cross(d / L, [0, 0, 1.0]) if abs(d[2] / L) < .9 else np.cross(d / L, [1.0, 0, 0]); side = side / np.linalg.norm(side)
    for k in range(n):
        q = p0 + d * (k + .5) / n; add(B, bone, P(seg(q - side * .035 * s, q + side * .035 * s, .007 * s, .007 * s, 3), 'stitch'))
def drip(B, bone, at, s, L=.12):
    at = np.asarray(at, float); add(B, bone, P(seg(at, at + [0, -L * s, 0], .012 * s, .003 * s, 4), 'goo'), P(ellipsoid(.014 * s, .018 * s, .014 * s, 3, 5), 'goo', at + [0, -L * s, 0]))
def vile(fid, J, B, s):
    """Oriid 12/03: not colourful, evil vile abominations. Dead, sewn carcasses: seams, loose jaws, black goo, bone showing."""
    c = (J['Chest'] + J['Neck']) / 2; h = J['Head'] + [0, .06 * s, 0]
    if fid == 'cult_thrall':
        stitch(B, 'Chest', c + [-.12 * s, .1 * s, .1 * s], c + [.1 * s, -.12 * s, .11 * s], s, 7)
        stitch(B, 'Spine', J['Spine'] + [-.1 * s, .05 * s, .09 * s], J['Spine'] + [.1 * s, .02 * s, .09 * s], s, 5)
        stitch(B, 'Head', h + [-.06 * s, .06 * s, .07 * s], h + [.05 * s, -.05 * s, .08 * s], s, 4)
        add(B, 'Head', P(seg(h + [0, -.06 * s, .05 * s], h + [.01 * s, -.15 * s, .08 * s], .04 * s, .03 * s, 5), 'thrall_skin'))  # the jaw hangs open
        for sx in (1, -1): add(B, 'Head', P(ellipsoid(.016 * s, .012 * s, .008 * s, 3, 5), 'eye_dull', h + [sx * .035 * s, .01 * s, .085 * s]))
        ua, la = J['LeftUpperArm'], J['LeftLowerArm']; add(B, 'LeftUpperArm', P(seg(ua + [.02 * s, -.05 * s, .03 * s], la + [.02 * s, .05 * s, .03 * s], .012 * s, .01 * s, 4), 'bone_dull'))
        for at, bone in ((c + [.06 * s, -.12 * s, .11 * s], 'Chest'), (J['Hips'] + [-.08 * s, -.45 * s, .16 * s], 'Hips'), (h + [.01 * s, -.15 * s, .08 * s], 'Head')): drip(B, bone, at, s)
    elif fid == 'cult_pack_hunter':
        for k in range(4):  # ribs through the hide
            y = -.04 + .035 * k
            for sx in (1, -1): add(B, 'Chest', P(seg(c + [sx * .1 * s, y * s, -.08 * s], c + [sx * .16 * s, (y - .04) * s, .04 * s], .008 * s, .006 * s, 4), 'bone_dull'))
        stitch(B, 'Chest', c + [0, .12 * s, -.14 * s], c + [0, -.12 * s, -.12 * s], s, 6)
        stitch(B, 'Head', h + [-.04 * s, .07 * s, .02 * s], h + [.04 * s, .06 * s, .1 * s], s, 3)
        for at, bone in ((h + [0, -.1 * s, .2 * s], 'Head'), (c + [.1 * s, -.1 * s, .1 * s], 'Chest')): drip(B, bone, at, s, .1)
        for side, sx in (('Left', 1), ('Right', -1)): add(B, side + 'LowerArm', P(prism(4, .012 * s, 0, .07 * s), 'bone_dull', J[side + 'LowerArm'] + [0, 0, -.03 * s], rx=-100))  # elbow spur: the joint looks bent the wrong way
    elif fid == 'cult_skirler':
        for side, sx in (('Left', 1), ('Right', -1)):
            la, hd = J[side + 'LowerArm'], J[side + 'Hand']
            for k in range(3): add(B, side + 'LowerArm', P(seg(la + [0, 0, -.05 * s], la + np.array([sx * (.03 + .03 * k), -.25 - .12 * k, -.05]) * s, .006 * s, .002 * s, 3), 'bone_dull'))
            stitch(B, side + 'LowerArm', la + [sx * .02 * s, -.05 * s, -.05 * s], la + [sx * .06 * s, -.45 * s, -.05 * s], s, 5)
        stitch(B, 'Chest', c + [-.08 * s, .08 * s, .1 * s], c + [.08 * s, -.08 * s, .1 * s], s, 5)
        add(B, 'Head', P(prism(4, .025 * s, 0, .1 * s), 'beak', h + [0, -.05 * s, .07 * s], rx=120))  # lower beak hanging loose
        drip(B, 'Head', h + [0, -.09 * s, .14 * s], s, .1); drip(B, 'Chest', c + [.05 * s, -.1 * s, .1 * s], s)
def grounded(fid, J, B, s):
    """12/10 grounded pass (art thread): the fodder foes get worn, real details at about the street-lamp ceiling, so they read
    as things that exist (cloth, fur, nails, talons), not as smooth prisms. Silhouettes stay as Oriid picked them on 12/09."""
    rng = np.random.default_rng({'cult_thrall': 11, 'cult_pack_hunter': 23, 'cult_skirler': 37}.get(fid, 1))
    c = (J['Chest'] + J['Neck']) / 2; h = J['Head'] + [0, .06 * s, 0]
    if fid == 'cult_thrall':
        # torn robe hem: hanging strips of cloth round the skirt, uneven lengths
        hip = J['Hips'] + [0, -.5 * s, 0]
        for k in range(14):
            a = k / 14 * 2 * np.pi + rng.uniform(-.1, .1); r = .165 * s
            top = hip + [np.cos(a) * r, .02 * s, np.sin(a) * r]; L = rng.uniform(.1, .26) * s
            add(B, 'Hips', P(box(.06 * s, L, .012 * s), 'thrall_dk' if k % 3 else 'thrall', top + [np.cos(a) * .01 * s, -L / 2, np.sin(a) * .01 * s], ry=-np.degrees(a) + 90, rz=rng.uniform(-8, 8)))
        # a rope belt and a rag cowl bunched round the neck
        add(B, 'Hips', P(seg(J['Hips'] + [.17 * s, .03 * s, 0], J['Hips'] + [-.17 * s, .02 * s, 0], .02 * s, .02 * s, 6, 1, .7), 'harness'))
        for k in range(7):
            a = k / 7 * 2 * np.pi
            add(B, 'Neck', P(ellipsoid(.06 * s, .035 * s, .04 * s, 3, 6), 'thrall', J['Neck'] + [np.cos(a) * .07 * s, -.01 * s, np.sin(a) * .06 * s], ry=-np.degrees(a)))
        # rag bindings on the forearms and the shins, grey nails on the hands
        for side, sx in (('Left', 1), ('Right', -1)):
            la, hd = J[side + 'LowerArm'], J[side + 'Hand']
            for k in range(3):
                q = la + (hd - la) * (.25 + .22 * k); add(B, side + 'LowerArm', P(seg(q, q + (hd - la) * .08, .042 * s, .04 * s, 8), 'thrall_dk' if k % 2 else 'dead_hide'))
            for k in range(4):
                add(B, side + 'Hand', P(seg(hd + [sx * (.02 - .013 * k) * s, -.08 * s, .02 * s], hd + [sx * (.02 - .013 * k) * s, -.11 * s, .035 * s], .008 * s, .004 * s, 4), 'bone_dull'))
            ll, ft = J[side + 'LowerLeg'], J[side + 'Foot']
            add(B, side + 'LowerLeg', P(seg(ll + (ft - ll) * .4, ll + (ft - ll) * .75, .06 * s, .055 * s, 8), 'dead_hide'))
    elif fid == 'cult_pack_hunter':
        # a mane of matted fur tufts along the neck and spine, flank tufts, ears, three claws per hand, teeth, a ragged tail
        for k in range(9):
            t = k / 8; at = J['Head'] * (1 - t) * .0 + (J['Neck'] * (1 - t) + J['Spine'] * t)
            for j in (-1, 1):
                add(B, 'Spine' if t > .4 else 'Neck', P(prism(4, .022 * s, 0, rng.uniform(.09, .15) * s), 'hunter_dk', at + [j * .03 * s, .02 * s, -.1 * s], rx=-(120 + rng.uniform(-15, 15)), rz=j * rng.uniform(10, 30)))
        for side, sx in (('Left', 1), ('Right', -1)):
            add(B, 'Chest', P(prism(4, .02 * s, 0, .08 * s), 'hunter_dk', c + [sx * .16 * s, -.06 * s, -.02 * s], rz=-sx * 110))
            add(B, 'Head', P(prism(3, .035 * s, 0, .09 * s, 1, .35), 'hunter_dk', h + [sx * .07 * s, .07 * s, -.03 * s], rx=-20, rz=-sx * 25))
            hd = J[side + 'Hand']
            for k in range(3):
                o = hd + [sx * (.015 - .015 * k) * s, -.07 * s, .02 * s]
                add(B, side + 'Hand', P(seg(o, o + np.array([0, -.035, .04]) * s, .009 * s, .001 * s, 4), 'bone_dull'))
        for k in range(6):
            sx = 1 if k % 2 else -1; z = .16 + .03 * (k // 2)
            add(B, 'Head', P(prism(3, .008 * s, 0, .03 * s), 'bone_dull', h + [sx * .03 * s, -.06 * s, z * s], rx=180))
        for k in range(5):
            q = J['Hips'] + np.array([0, -.03 * k, -.1 - .05 * k]) * s
            add(B, 'Hips', P(prism(4, .018 * s, 0, .06 * s), 'hunter', q, rx=-150 + rng.uniform(-10, 10), rz=rng.uniform(-30, 30)))
    elif fid == 'cult_skirler':
        # ragged feather fringe along the wing edges, quills on the crown, talons, a shredded hood of black cloth
        for side, sx in (('Left', 1), ('Right', -1)):
            la = J[side + 'LowerArm']
            for k in range(8):
                t = k / 7; q = la + np.array([sx * (.02 + .07 * t), -.08 - .5 * t, -.05]) * s
                add(B, side + 'LowerArm', P(box(.03 * s, rng.uniform(.08, .14) * s, .006 * s), 'skirler_wing', q + [sx * .03 * s, -.05 * s, 0], rz=sx * rng.uniform(5, 25)))
            ft = J[side + 'Foot']
            for k, dx in enumerate((-.03, 0, .03)):
                o = ft + np.array([dx, -ft[1] + .02, .12]) * s
                add(B, side + 'Foot', P(seg(o, o + np.array([dx * .5, -.02, .06]) * s, .01 * s, .001 * s, 4), 'beak'))
            add(B, side + 'Foot', P(seg(ft + np.array([0, -ft[1] + .02, .0]) * s, ft + np.array([0, -ft[1] + .0, -.07]) * s, .01 * s, .001 * s, 4), 'beak'))
        for k in range(6):
            add(B, 'Head', P(prism(3, .012 * s, 0, rng.uniform(.08, .13) * s), 'skirler', h + [(k - 2.5) * .012 * s, .07 * s, -.04 * s], rx=-(140 + 6 * k)))
        for k in range(9):
            a = k / 9 * 2 * np.pi
            add(B, 'Neck', P(box(.05 * s, rng.uniform(.08, .14) * s, .01 * s), 'skirler_wing', J['Neck'] + [np.cos(a) * .08 * s, -.04 * s, np.sin(a) * .07 * s], ry=-np.degrees(a) + 90, rx=rng.uniform(-10, 10)))

def vile_build(fid, f):
    def b(H):
        J, B = f(H); vile(fid, J, B, H / 1.75); grounded(fid, J, B, H / 1.75); return J, B
    return b

F('cult_pack_hunter', 'Pack Hunter', 1.25, vile_build('cult_pack_hunter', f_hunter), 'Hyena-jackal carcass, hunched on long arms, open laughing jaw (the tell), mangy grey hide, ribs through the hide, a sewn spine, goo drips, elbow spurs. Runs in threes.')
F('cult_warden', 'Warden', 2.1, f_warden, 'Captain v2 (Oriid: like Halo Elites, leaders, honour; not colourful, evil vile abominations): wolf standing tall and proud in dark grimy iron with tarnished trim, a dried-blood helm crest, a near-black torn tabard and cape, sickly glowing eyes, bone spurs through the plate, raw sinew at the joints, honour tokens on the belt; crook-halberd (2.4 m) with pennant in the right hand, the Hulk chain in the left.')
F('cult_hulk', 'Hulk', 2.6, f_hulk, 'Brute v3 (Oriid: brutish, like Halo hunters; v2 unreadable): hunched boar-ox giant, armadillo shell of curved plates with bone spines down the back, glowing orange flesh in the gaps, face pushed out under a plated hood (snout, tusks, glowing eyes, short horns), spiked ball glove on the right fist for charges and swings, bare left fist (variant: empty hand), chain collar.')
F('cult_hulk_claw', 'Hulk (claw)', 2.6, lambda H: f_hulk(H, 'claw'), 'Hulk variant: a huge crushing claw on the left arm for grabs and throws; otherwise as cult_hulk.')
F('cult_hulk_shield', 'Hulk (shield)', 2.6, lambda H: f_hulk(H, 'shield'), 'Hulk variant: a curved shell shield grown on the left forearm, blocks from the front; otherwise as cult_hulk.')
F('cult_skirler', 'Skirler', 1.6, vile_build('cult_skirler', f_skirler), 'Crow head, bat wing-arms (membrane panels on upper and lower arm), talon feet. Black on black; dead and sewn: bone wing-fingers, stitched membranes, hanging lower beak, goo drips.')
F('cult_binder', 'Binder', 1.9, f_binder, 'Wasp v2 (Oriid: 85-90% wasp, Cazador-like early-game nightmare): blue-black chitin, shiny green V wings and abdomen bands (Oriid: shiny green instead of orange), compound eyes, mandibles, curled antennae, six legs, swollen abdomen with a long stinger; keeps the long raptorial grabbing arms and the upright hunch (silk-bound victim removed on Oriid note).')
F('cult_thrall', 'Thrall', 1.7, vile_build('cult_thrall', f_thrall), 'Mindless puppet. Head lags to one side, arms hang, strings rise from the shoulders. Ashen dead skin, stitched chest and face, hanging jaw, bone showing in one arm, black goo drips.')

# ---- Beast tribes (vile pass 12/04, story brief Beast_tribes_visual_brief_v1): two animals or more, stitched with cord, wire
# or iron staples; goo seeps from every seam. Grey-brown hide, bruise purple, bone, wet black; milky eyes, slack jaws. No gore.
for n, c in dict(hh_hide='#4a4038', hh_mane='#2a241e', sw_feather='#6e6a64', sw_dk='#3a3634', sw_leg='#4e4640', rb_fur='#3e3834', rb_frost='#9aa6aa',
                 bj_skin='#2a3032', bj_belly='#4e4a48', bj_fin='#1a1e20', bruise='#4a3846', eye_milk='#c8c6b8', barnacle='#8a8478').items(): mat(n, c)
def staple(B, bone, at, s, rx=0, ry=0, rz=0):
    add(B, bone, P(box(.05 * s, .012 * s, .012 * s), 'chain', at, rx=rx, ry=ry, rz=rz))
def milky(B, at, s, r=.016):
    add(B, 'Head', P(ellipsoid(r * s, r * .8 * s, r * .6 * s, 3, 6), 'eye_milk', at))
def f_hollowhorn(H):
    # bison and cattle in one hunched, front-heavy mass; horns grow through its face and out of the cheeks, a second pair
    # stapled on crooked; a hard seam round its middle; uneven legs, so it lurches
    J = skeleton(H, hunch=1.0, arm_len=1.15, leg_len=.8, sh_w=.36, hip_w=.15, digi=True, head_fwd=.06); s = H / 1.75
    J['RightFoot'] = J['RightFoot'] + [0, .05 * s, 0]  # one leg shorter: it lurches
    B = limbs(J, s, 'hh_hide', 'hh_hide', .08, .09, m_hand='hh_mane', m_foot='hh_mane'); torso(B, J, s, .28, .24, 'hh_hide', 1.1)
    add(B, 'RightFoot', P(box(.16 * s, .1 * s, .26 * s), 'chain', J['RightFoot'] + [0, -J['RightFoot'][1] + .05 * s, .06 * s]))  # an iron clog nailed on to even the short leg
    c = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(.3 * s, .3 * s, .26 * s, 5, 10), 'hh_mane', c + [0, .1 * s, -.06 * s]), P(ellipsoid(.22 * s, .2 * s, .2 * s, 4, 8), 'hh_mane', c + [0, .25 * s, -.14 * s]),
        P(ellipsoid(.14 * s, .12 * s, .06 * s, 4, 8), 'bruise', c + [.12 * s, -.06 * s, .2 * s]))
    sp = J['Spine'] + [0, .04 * s, 0]  # the hard seam round its middle
    add(B, 'Spine', P(prism(14, .3 * s, .3 * s, .025 * s), 'stitch', sp))
    for k in range(12): a = 2 * math.pi * k / 12; staple(B, 'Spine', sp + [math.cos(a) * .3 * s, .01 * s, math.sin(a) * .26 * s], s, ry=-math.degrees(a) + 90, rz=90)
    h = J['Head'] + [0, -.02 * s, .08 * s]
    add(B, 'Head', P(ellipsoid(.13 * s, .12 * s, .15 * s, 5, 10), 'hh_mane', h), P(seg(h + [0, -.03 * s, .1 * s], h + [0, -.08 * s, .26 * s], .08 * s, .06 * s, 7), 'hh_hide'))
    for sx in (1, -1):
        p0 = h + [sx * .08 * s, -.03 * s, .1 * s]; p1 = p0 + np.array([sx * .14, .02, .08]) * s; p2 = p1 + np.array([sx * .06, .14, .06]) * s  # out of the cheeks
        add(B, 'Head', P(seg(p0, p1, .035 * s, .025 * s, 6), 'bone_dull'), P(seg(p1, p2, .025 * s, 0, 6), 'bone_dull'), P(ellipsoid(.035 * s, .035 * s, .015 * s, 3, 6), 'goo', p0))
        milky(B, h + [sx * .1 * s, .04 * s, .08 * s], s)
        q0 = h + [sx * .1 * s, .1 * s, -.02 * s]; q1 = q0 + np.array([sx * .1, .14 * (1 if sx > 0 else .4), -.08 * (1 if sx > 0 else -1)]) * s  # stapled on crooked
        add(B, 'Head', P(seg(q0, q1, .03 * s, .006 * s, 5), 'bone_dull')); staple(B, 'Head', q0, s, rz=30 * sx); staple(B, 'Head', q0 + [0, .03 * s, 0], s, rz=-20 * sx)
    add(B, 'Head', P(seg(h + [0, -.12 * s, .12 * s], h + [0, -.22 * s, .2 * s], .045 * s, .03 * s, 5), 'hh_hide'))  # slack jaw
    stitch(B, 'Chest', c + [-.2 * s, .02 * s, .2 * s], c + [.2 * s, -.06 * s, .2 * s], s, 8)
    for at, bone in ((h + [0, -.22 * s, .2 * s], 'Head'), (c + [.1 * s, -.2 * s, .2 * s], 'Chest'), (sp + [.22 * s, -.02 * s, .18 * s], 'Spine')): drip(B, bone, at, s)
    add(B, 'Hips', P(seg(J['Hips'] + [0, 0, -.18 * s], J['Hips'] + [0, -.3 * s, -.3 * s], .03 * s, .02 * s, 5), 'hh_hide'), P(ellipsoid(.04 * s, .07 * s, .04 * s, 3, 6), 'hh_mane', J['Hips'] + [0, -.33 * s, -.31 * s]))
    strings(B, J, s); return J, B
def f_stiltwing(H):
    # heron and crane over a man-sized frame: very tall and thin, a neck folded in three places, wings of bare quills
    # stitched like fingers, two beaks wired together; stands like a dead tree, head level like a rod puppet
    J = skeleton(H, hunch=.2, arm_len=1.2, leg_len=1.3, sh_w=.18, hip_w=.08, digi=True, head_fwd=.0); s = H / 1.75
    J['Head'] = J['Head'] + [0, .16 * s, .12 * s]
    B = limbs(J, s, 'sw_dk', 'sw_leg', .035, .03, m_hand='sw_leg', m_foot='sw_leg'); torso(B, J, s, .15, .17, 'sw_feather')
    c = (J['Chest'] + J['Neck']) / 2
    n0 = J['Neck']; n1 = n0 + np.array([0, .1, -.08]) * s; n2 = n1 + np.array([0, .08, .14]) * s; n3 = J['Head']  # the neck folds three times
    chain_seg(B, 'Neck', [n0, n1, n2, n3], [.04 * s, .035 * s, .03 * s, .028 * s], ['sw_feather', 'sw_dk', 'sw_feather'], 6)
    for q in (n1, n2): add(B, 'Neck', P(ellipsoid(.04 * s, .04 * s, .04 * s, 3, 6), 'bruise', q)); staple(B, 'Neck', q + [.03 * s, 0, 0], s, rz=90)
    h = J['Head'] + [0, .02 * s, 0]
    add(B, 'Head', P(ellipsoid(.05 * s, .05 * s, .07 * s, 4, 8), 'sw_feather', h))
    for sx in (1, -1):  # two beaks wired side by side, one hanging lower
        add(B, 'Head', P(prism(4, .02 * s, 0, .36 * s), 'sw_leg', h + [sx * .018 * s, -.01 * s, .05 * s], rx=92 + (8 if sx < 0 else 0)))
        milky(B, h + [sx * .04 * s, .02 * s, .03 * s], s, .012)
    for k in range(3): add(B, 'Head', P(prism(8, .045 * s, .045 * s, .008 * s), 'chain', h + [0, -.012 * s, (.1 + .07 * k) * s], rx=90))
    for side, sx in (('Left', 1), ('Right', -1)):  # wings: bare quills stitched on like long fingers
        ua, la, hd = J[side + 'UpperArm'], J[side + 'LowerArm'], J[side + 'Hand']
        for k in range(6):
            q = la + (hd - la) * (k / 6); L = (.34 + .06 * (k % 3)) * s; tip = q + np.array([sx * .05 * k / 6, -1, -.15]) * L
            add(B, side + 'LowerArm', P(seg(q, tip, .008 * s, .002 * s, 3), 'bone_dull'))
        stitch(B, side + 'LowerArm', la + [0, 0, -.02 * s], hd + [0, 0, -.02 * s], s, 6)
    stitch(B, 'Chest', c + [-.1 * s, .1 * s, .15 * s], c + [.08 * s, -.12 * s, .16 * s], s, 6)
    drip(B, 'Head', h + [0, -.1 * s, .3 * s], s, .1); drip(B, 'Chest', c + [.05 * s, -.14 * s, .15 * s], s)
    strings(B, J, s); return J, B
def f_rimeback(H):
    # bear hide too tight over an elk frame, ribs splitting through; elk antlers wired into its spine and down its back
    # like bare branches; frost that never melts; rears too high
    J = skeleton(H, hunch=.6, arm_len=1.15, leg_len=.9, sh_w=.34, hip_w=.15, head_fwd=.06); s = H / 1.75
    B = limbs(J, s, 'rb_fur', 'rb_fur', .085, .095, m_hand='hulk_dk', m_foot='hulk_dk'); torso(B, J, s, .3, .26, 'rb_fur', 1.2)
    c = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(.3 * s, .26 * s, .28 * s, 5, 10), 'rb_fur', c + [0, 0, -.02 * s]))
    for k in range(4):  # ribs splitting through the hide
        y = .06 - .06 * k
        for sx in (1, -1): add(B, 'Chest', P(seg(c + [sx * .24 * s, y * s, -.1 * s], c + [sx * .31 * s, (y - .05) * s, .08 * s], .014 * s, .01 * s, 4), 'bone_dull'))
    for k, (bone, at) in enumerate((('Chest', c + [0, .18 * s, -.22 * s]), ('Chest', c + [0, 0, -.28 * s]), ('Spine', J['Spine'] + [0, .05 * s, -.26 * s]))):  # antlers down the back
        for sx in (1, -1):
            a1 = at + np.array([sx * .16, .22 - .04 * k, -.1]) * s; a2 = a1 + np.array([sx * .12, .14, -.06]) * s
            add(B, bone, P(seg(at, a1, .022 * s, .016 * s, 5), 'bone_dull'), P(seg(a1, a2, .016 * s, .004 * s, 5), 'bone_dull'), P(seg(a1, a1 + np.array([0, .12, .05]) * s, .012 * s, .003 * s, 4), 'bone_dull'))
        for w in range(3): add(B, bone, P(prism(8, .035 * s, .035 * s, .01 * s), 'chain', at + [0, (.01 * w - .01) * s, 0], rx=90))  # wired in
        add(B, bone, P(ellipsoid(.2 * s, .06 * s, .1 * s, 4, 8), 'rb_frost', at + [0, -.02 * s, .02 * s]))
    h = snout_head(B, J, s, 'rb_fur', .13, .14, .07, 'side', 'hulk_dk', jaw_open=.1)
    for sx in (1, -1): milky(B, h + [sx * .07 * s, .04 * s, .11 * s], s)
    stitch(B, 'Chest', c + [-.22 * s, -.1 * s, .22 * s], c + [.2 * s, .06 * s, .22 * s], s, 8); stitch(B, 'Spine', J['Spine'] + [-.2 * s, 0, .16 * s], J['Spine'] + [.2 * s, .04 * s, .16 * s], s, 6)
    drip(B, 'Head', h + [0, -.14 * s, .2 * s], s); drip(B, 'Spine', J['Spine'] + [.15 * s, -.04 * s, .18 * s], s)
    strings(B, J, s); return J, B
def f_brinejaw(H):
    # a seal body ending in an eel tail; the jaw unhinges too wide, back to the neck, lined with eel teeth; barnacles
    # along the seams; never dries; drags itself up the shingle in jerks
    J = skeleton(H, hunch=1.0, arm_len=1.3, leg_len=.55, sh_w=.26, hip_w=.12, head_fwd=.08); s = H / 1.75
    B = limbs(J, s, 'bj_skin', 'bj_skin', .07, .07, m_hand='bj_fin', m_foot='bj_fin'); torso(B, J, s, .26, .24, 'bj_skin', 1.2)
    c = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(.27 * s, .26 * s, .3 * s, 5, 10), 'bj_skin', c), P(ellipsoid(.2 * s, .2 * s, .12 * s, 4, 8), 'bj_belly', c + [0, -.06 * s, .2 * s]))
    for side, sx in (('Left', 1), ('Right', -1)):
        hd = J[side + 'Hand']; add(B, side + 'Hand', P(extrude([(0, 0), (sx * .1 * s, -.04 * s), (sx * .08 * s, -.22 * s), (0, -.18 * s)], .02 * s), 'bj_fin', hd + [0, -.02 * s, .02 * s]))
    pts = [J['Hips'] + [0, -.05 * s, -.1 * s]]
    for k in range(1, 7): t = k / 6; pts.append(np.array([.12 * math.sin(t * 5) * s, max(.06 * s, J['Hips'][1] * (1 - t * 1.2)), (-.1 - .9 * t) * s]))
    chain_seg(B, 'Hips', pts, [r * s for r in (.18, .16, .13, .1, .08, .05, .02)], ['bj_skin', 'bj_skin'], 8)
    add(B, 'Hips', P(extrude([(0, 0), (.2 * s, -.06 * s), (0, -.5 * s), (-.2 * s, -.06 * s)], .01 * s), 'bj_fin', pts[3] + [0, .12 * s, 0], rx=90))
    h = J['Head'] + [0, 0, .06 * s]
    add(B, 'Head', P(ellipsoid(.12 * s, .1 * s, .14 * s, 5, 10), 'bj_skin', h), P(seg(h + [0, -.0 * s, .1 * s], h + [0, .01 * s, .22 * s], .08 * s, .07 * s, 7), 'bj_skin'))
    j0 = J['Neck'] + [0, -.02 * s, .04 * s]; j1 = h + [0, -.3 * s, .24 * s]  # the lower jaw hinged back at the neck, hanging far too wide
    add(B, 'Neck', P(seg(j0, j1, .09 * s, .06 * s, 6, sx=1.3), 'bj_belly'), P(seg(j0 + [0, .03 * s, .02 * s], j1 + [0, .04 * s, 0], .07 * s, .045 * s, 6, sx=1.2), 'goo'))
    for k in range(7):
        t = k / 6; q = j0 + (j1 - j0) * t
        for sx in (1, -1): add(B, 'Neck', P(prism(3, .009 * s, 0, .05 * s), 'bone_dull', q + [sx * .06 * s, .04 * s, 0])); add(B, 'Head', P(prism(3, .008 * s, 0, .04 * s), 'bone_dull', h + [sx * .05 * s, -.06 * s, (.06 + .025 * k) * s], rx=180))
    for sx in (1, -1): milky(B, h + [sx * .08 * s, .04 * s, .1 * s], s, .02)
    stitch(B, 'Chest', c + [0, .2 * s, .2 * s], c + [0, -.2 * s, .26 * s], s, 8); stitch(B, 'Hips', pts[0] + [.1 * s, .1 * s, 0], pts[2] + [.1 * s, .1 * s, 0], s, 6)
    for k in range(9):  # barnacles along the seams
        bone, q = ('Chest', c + [(.03 if k % 2 else -.03) * s, (.18 - .045 * k) * s, (.22 + .005 * k) * s]) if k < 6 else ('Hips', pts[0] + (pts[2] - pts[0]) * ((k - 5) / 4) + [.12 * s, .1 * s, 0])
        add(B, bone, P(prism(6, .025 * s, .01 * s, .025 * s), 'barnacle', q, rx=80))
    for at, bone in ((j1, 'Neck'), (c + [-.15 * s, -.2 * s, .1 * s], 'Chest'), (c + [.15 * s, -.22 * s, .05 * s], 'Chest')): drip(B, bone, at, s, .14)
    strings(B, J, s); return J, B
F('beast_hollowhorn', 'Hollowhorn', 2.3, f_hollowhorn, 'Beast tribe (plains, roads): bison and cattle in one hunched, front-heavy mass, horns out through its cheeks, a second pair stapled on crooked, a stapled seam round its middle, one leg short (iron clog), slack jaw, milky eyes.')
F('beast_stiltwing', 'Stiltwing', 2.4, f_stiltwing, 'Beast tribe (lakes, marshes): heron and crane over a man-sized frame, very tall, neck folded in three places, two beaks wired together, wings of bare quills stitched like fingers, milky eyes.')
F('beast_rimeback', 'Rimeback', 2.4, f_rimeback, 'Beast tribe (cold hills): bear hide too tight over an elk frame, ribs splitting through, elk antlers wired into its spine and down its back, frost that never melts, slack jaw, milky eyes.')
F('beast_brinejaw', 'Brinejaw', 1.6, f_brinejaw, 'Beast tribe (coast): seal body ending in an eel tail, drags itself on finned arms, jaw unhinged back to the neck and lined with eel teeth, barnacles along the seams, never dries.')

def main(out):
    os.makedirs(out + '/weapons', exist_ok=True); os.makedirs(out + '/foes', exist_ok=True); man = {'schemaVersion': 1, 'status': 'DRAFT', 'units': 'metres, Y up, +Z forward',
        'toon': 'Materials named toon_<name>; each carries extras.ramiris_toon {color, shade}. apply_toon.gd swaps them for toon_band.gdshader on import.', 'weapons': [], 'foes': [], 'materials': MATS}
    for w in WEAPONS:
        root = build_weapon(w); info = write_glb(f"{out}/weapons/{w['id']}.glb", root, MATS)
        V = np.vstack([p.V for p in iter_parts(root)])
        man['weapons'].append(dict(id=w['id'], name=w['name'], family=w['fam'], who=w['who'], material=w['material'], length_m=w['length'], file=f"weapons/{w['id']}.glb",
                                   bounds_m=[round(float(x), 3) for x in (V.max(0) - V.min(0))], **info)); man['weapons'][-1]['_root'] = root
    for f in FOES:
        J, B = f['build'](f['H']); root = assemble(f['id'], J, B, {'height_m': f['H'], 'rig': 'SkeletonProfileHumanoid names'})
        info = write_glb(f"{out}/foes/{f['id']}.glb", root, MATS)
        V = np.vstack([p.V for p in iter_parts(root)])
        man['foes'].append(dict(id=f['id'], name=f['name'], height_m=f['H'], file=f"foes/{f['id']}.glb", bones=BONES, note=f['note'], **info)); man['foes'][-1]['_root'] = root
    roots = {x['id']: x.pop('_root') for x in man['weapons'] + man['foes']}
    json.dump(man, open(out + '/manifest.json', 'w'), indent=1)
    return man, roots

if __name__ == '__main__':
    man, _ = main(sys.argv[1] if len(sys.argv) > 1 else 'out')
    for x in man['weapons'] + man['foes']: print(x['id'], x['tris'], x['bytes'])
