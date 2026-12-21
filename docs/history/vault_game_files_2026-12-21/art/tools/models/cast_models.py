"""Ramiris proxies v2 (DRAFT, art thread): the player and main cast, and the seven Keepers. Same conventions as ramiris_models.py:
metres, Y up, face +Z, feet at Y=0, Godot humanoid bone names, one mesh per part pivoted at its joint.
Cast colours come from the companion, boss and cast kits (companions_fight.js, bosses_fight.js, keepers_fight.js)."""
import math
import numpy as np
from glb_kit import *
from ramiris_models import mat, MATS, skeleton, assemble, limbs, add, BONES

_mc = {}
def M(hexcol, **kw):
    """material named after its colour, so the cast share materials"""
    key = 'c' + hexcol.lstrip('#').lower() + ('_glow' if kw.get('emit') else '')
    if key not in MATS: mat(key, hexcol, **kw)
    return key

def human(name, H, o):
    """o: body A|B, build 0..1, garment coat|robe|plate|apron|tabard, c1 c2 c3, hair short|long|bun|mane|braid|curls, hairC, skin,
    scarf, cape, lining, belt, boots, hood, satchel, helm, metal, eye, eyeGlow, sash, hat"""
    A = o.get('body', 'B') == 'A'; b = o.get('build', .4); s = H / 1.75
    J = skeleton(H, hunch=o.get('hunch', 0), sh_w=(.19 if A else .23) + .03 * b, hip_w=.095 if A else .1)
    c1, c2, c3 = M(o['c1']), M(o.get('c2', o['c1'])), M(o.get('c3', o['c1'])); skin = M(o['skin']); boots = M(o.get('boots', '#2a2420'))
    ra, rl = (.042 if A else .048) + .012 * b, (.058 if A else .064) + .012 * b
    B = limbs(J, s, c1, c3, ra, rl, m_hand=skin, m_foot=boots)
    w, d = (.15 if A else .17) + .03 * b, .11 + .02 * b
    add(B, 'Hips', P(ellipsoid(w * .9 * s, .11 * s, d * .9 * s, 4, 8), c3, J['Hips'] + [0, .02 * s, 0]))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], w * .82 * s, w * .9 * s, 8, 1, d / w), c1))
    ch = (J['Chest'] + J['Neck']) / 2
    add(B, 'Chest', P(ellipsoid(w * s, .17 * s, d * s, 4, 8), c1, ch))
    add(B, 'Chest', P(box(w * .7 * s, .22 * s, .02 * s), c2, ch + [0, -.02 * s, d * .93 * s]))
    add(B, 'Neck', P(seg(J['Neck'], J['Head'], .042 * s, .04 * s, 6), skin))
    g = o.get('garment', 'coat'); hy = J['Hips'][1]
    if g in ('coat', 'robe'):
        L = (.42 if g == 'coat' else .8) * s
        add(B, 'Hips', P(prism(8, w * .95 * s, w * 1.25 * s, L, 1, d / w * 1.1), c1, (0, hy + .08 * s - L, 0)))
    if g == 'apron':
        add(B, 'Hips', P(box(w * 1.5 * s, .55 * s, .02 * s), c2, (0, hy - .2 * s, d * 1.05 * s)))
    if g == 'tabard':
        for z in (1, -1): add(B, 'Spine', P(box(w * 1.3 * s, .75 * s, .02 * s), c2, (0, hy - .05 * s, z * d * 1.08 * s)))
    if g == 'plate':
        mt = M(o.get('metal', '#5a5e68'))
        add(B, 'Chest', P(box(w * 2.2 * s, .32 * s, d * 2.3 * s), mt, ch + [0, -.02 * s, 0]))
        for side, sx in (('Left', 1), ('Right', -1)):
            add(B, side + 'Shoulder', P(ellipsoid(.1 * s, .06 * s, .1 * s, 3, 6), mt, J[side + 'UpperArm'] + [0, .04 * s, 0]))
            add(B, side + 'LowerLeg', P(seg(J[side + 'LowerLeg'], J[side + 'Foot'] + [0, .08 * s, 0], rl * s * 1.05, rl * s * .85, 6), mt))
            add(B, side + 'LowerArm', P(seg(J[side + 'LowerArm'], J[side + 'Hand'], ra * s * 1.15, ra * s, 6), mt))
        add(B, 'Hips', P(prism(8, w * 1.05 * s, w * 1.3 * s, .26 * s, 1, d / w * 1.1), mt, (0, hy - .2 * s, 0)))
    if o.get('belt'): add(B, 'Hips', P(prism(10, w * 1.0 * s, w * 1.0 * s, .04 * s, 1, d / w * 1.05), M(o['belt']), (0, hy + .06 * s, 0)))
    if o.get('sash'): add(B, 'Spine', P(seg(ch + [w * s, .12 * s, d * s * .9], J['Hips'] + [-w * s, .05 * s, d * s * .95], .025 * s, .025 * s, 4), M(o['sash'])))
    if o.get('scarf'): add(B, 'Neck', P(prism(8, .075 * s, .065 * s, .07 * s), M(o['scarf']), J['Neck'] + [0, -.02 * s, 0]))
    if o.get('hood'): add(B, 'Neck', P(ellipsoid(.11 * s, .06 * s, .07 * s, 3, 8), M(o['hood']), J['Neck'] + [0, 0, -.07 * s]))
    if o.get('satchel'): add(B, 'Hips', P(box(.05 * s, .16 * s, .2 * s), M(o['satchel']), (w * 1.1 * s, hy - .05 * s, 0)))
    if o.get('cape'):
        top = ch + [0, .1 * s, -d * 1.05 * s]; Lc = (top[1] - .35 * s)
        add(B, 'Chest', P(extrude([(-w * 1.2 * s, 0), (w * 1.2 * s, 0), (w * 1.6 * s, -Lc), (-w * 1.6 * s, -Lc)], .012 * s), M(o['cape']), top + [0, 0, -.012 * s]))
        if o.get('lining'): add(B, 'Chest', P(extrude([(-w * 1.15 * s, -.02), (w * 1.15 * s, -.02), (w * 1.55 * s, -Lc + .02), (-w * 1.55 * s, -Lc + .02)], .006 * s), M(o['lining']), top + [0, 0, .004 * s]))
    # head
    h = J['Head'] + [0, .07 * s, 0]; hr = .095 * s
    add(B, 'Head', P(ellipsoid(hr * .9, hr * 1.1, hr, 4, 8), skin, h), P(prism(4, .012 * s, 0, .03 * s), skin, h + [0, -.01 * s, hr * .95], rx=90))
    ec = M(o['eyeGlow'], emit=o['eyeGlow']) if o.get('eyeGlow') else M(o.get('eye', '#2a2024'))
    for sx in (1, -1): add(B, 'Head', P(ellipsoid(.011 * s, .008 * s, .006 * s, 3, 5), ec, h + [sx * .032 * s, .012 * s, hr * .9]))
    hc = M(o.get('hairC', '#2e2018')); hs = o.get('hair', 'short')
    if o.get('helm'):
        hm = M(o['helm']); add(B, 'Head', P(ellipsoid(hr * 1.02, hr * 1.18, hr * 1.08, 4, 8), hm, h + [0, .005 * s, 0]), P(box(hr * 1.4, .012 * s, .01 * s), M('#0c0a10'), h + [0, .015 * s, hr * 1.06]))
    else:
        add(B, 'Head', P(ellipsoid(hr * .97, hr * .8, hr * 1.02, 4, 8), hc, h + [0, hr * .38, -hr * .12]))
        if hs == 'long': add(B, 'Head', P(box(hr * 1.7, .26 * s, .05 * s), hc, h + [0, -.08 * s, -hr * .85]))
        if hs == 'bun': add(B, 'Head', P(ellipsoid(.045 * s, .045 * s, .045 * s, 3, 6), hc, h + [0, .06 * s, -hr * 1.05]))
        if hs == 'mane': add(B, 'Head', P(ellipsoid(hr * 1.25, hr * 1.4, hr * .9, 4, 8), hc, h + [0, -.03 * s, -hr * .6]))
        if hs == 'braid': add(B, 'Head', P(seg(h + [0, -.02 * s, -hr * .9], h + [0, -.32 * s, -hr * 1.1], .022 * s, .014 * s, 5), hc))
        if hs == 'curls': add(B, 'Head', P(ellipsoid(hr * 1.12, hr * .9, hr * 1.12, 4, 8), hc, h + [0, hr * .32, -hr * .1]))
        if hs == 'swept':   # swept back off the brow to the nape (Cassius, 12/04)
            add(B, 'Head', P(ellipsoid(hr * 1.02, hr * .62, hr * 1.12, 4, 8), hc, h + [0, hr * .55, -hr * .2]),
                P(ellipsoid(hr * .92, hr * .95, hr * .55, 4, 8), hc, h + [0, -hr * .2, -hr * .82]),
                P(ellipsoid(hr * .3, hr * .55, hr * .5, 3, 6), hc, h + [hr * .85, -hr * .05, -hr * .25]), P(ellipsoid(hr * .3, hr * .55, hr * .5, 3, 6), hc, h + [-hr * .85, -hr * .05, -hr * .25]))
    if o.get('collar'):   # a high collar, never fastened (Cassius: it does not quite hide the scars)
        cc = M(o['collar'])
        for sx in (1, -1): add(B, 'Neck', P(box(.075 * s, .13 * s, .012 * s), cc, J['Neck'] + [sx * .055 * s, .03 * s, -.02 * s], ry=sx * 35))
        add(B, 'Neck', P(box(.12 * s, .13 * s, .012 * s), cc, J['Neck'] + [0, .03 * s, -.065 * s]))
    if o.get('scar'):     # acid scars down the left of the neck
        sc = M(o['scar'])
        for k, (dy, dz) in enumerate(((.05, .01), (.0, .02), (-.04, .0))): add(B, 'Neck', P(ellipsoid(.012 * s, .022 * s, .008 * s, 3, 5), sc, J['Neck'] + [.043 * s, dy * s, dz * s]))
    if o.get('mark'):     # the hand's mark: five crimson finger bars on the chest (Cassius's five priests)
        mk = M(o['mark'])
        for k in range(5): add(B, 'Chest', P(box(.012 * s, (.05 + .025 * (2 - abs(k - 2))) * s, .008 * s), mk, ch + [(k - 2) * .022 * s, .03 * s, d * 1.0 * s + .006 * s]))
    if o.get('hat'): add(B, 'Head', P(prism(10, .17 * s, .17 * s, .015 * s), M(o['hat']), h + [0, hr * .75, 0]), P(prism(8, .085 * s, .075 * s, .09 * s), M(o['hat']), h + [0, hr * .75, 0]))
    sockets = {'RightHand': [('RightHandGrip', J['RightHand'] + [0, -ra * s, .01])], 'LeftHand': [('LeftHandGrip', J['LeftHand'] + [0, -ra * s, .01])]}
    return J, B, sockets

CAST = [
 ('player', 'The player', 1.75, dict(body='B', garment='coat', c1='#655a48', c2='#d8ccb4', c3='#4a4238', hair='short', hairC='#2e2018', skin='#c98f69', scarf='#9a5b43', belt='#3a2a20'), 'street_cleaver',
  'Default look from the Power Arts Kit. The creator changes colours, hair and body; this proxy is the default.'),
 ('saiya', 'Saiya', 1.70, dict(body='A', garment='coat', c1='#3a3d4a', c2='#2a2c36', c3='#24262e', hood='#33343c', hair='long', hairC='#ece8e0', skin='#e0c0a4', scarf='#3a3a7a', belt='#2a2018'), 'twin_stilettos', 'The knife.'),
 ('wade', 'Wade Merrick', 1.82, dict(body='B', build=.75, garment='plate', c1='#3a3638', c2='#2a2628', c3='#2a2628', metal='#5a5e68', cape='#2a2420', lining='#4a3a2e', hair='short', hairC='#5a3a24', skin='#c98f69', eye='#4a7ab0', boots='#2a2628'), 'knights_sword',
  'Guard-trained duelist in plate, a normal longsword. Visor-down helm is a separate proxy (wade_helm variant on request).'),
 ('cassius', 'Cassius Thorne, the Archon', 1.90, dict(body='B', build=.3, garment='coat', c1='#3a1e24', c2='#1e1216', c3='#141016', cape='#1a1418', lining='#7a2030', hair='swept', hairC='#d6d6d2', collar='#2a161c', scar='#b48a80', eyeGlow='#e02030', skin='#e0c0a4', belt='#2a1e1a', boots='#141014'), None,
  'Six foot three, silver hair swept back (#C8C8C8 family), scarlet eyes, acid scars on the left of the neck under an open high collar, wine and black, crimson-lined cloak.'),
 ('rhen', 'Rhen Windmane', 1.79, dict(body='B', build=.6, garment='coat', c1='#7a5232', c2='#9a6a3a', c3='#4a3424', hair='mane', hairC='#9a7a4a', skin='#a87a58', sash='#a5533a'), 'sickle_sword', "The rider's blade."),
 ('kaelin', 'Kaelin Windreed', 1.65, dict(body='A', garment='robe', c1='#8f8a6a', c2='#b8ad84', c3='#5a6a48', cape='#b8ad84', hair='bun', hairC='#2e241c', skin='#c49a7a', satchel='#6b5236'), 'quarterstaff', 'The breaker. A woman, per the cast sheet.'),
 ('lirael', 'Lirael Mossvein', 1.82, dict(body='A', garment='coat', c1='#4f6b3a', c2='#3e5a3e', c3='#2e4430', scarf='#56723f', hair='long', hairC='#7a4a2a', skin='#d9b391'), 'boarding_spear', 'The reach and the mend.'),
 ('holm', 'Sergeant Holm', 1.82, dict(body='B', build=.7, garment='coat', c1='#2e4a6b', c2='#c8c0a8', c3='#2a2a30', hair='short', hairC='#8a8680', skin='#c08a66', belt='#3a2a20', boots='#2a2420'), None,
  'Yard sergeant of the Stone Day lessons. Navy guard coat (the game greybox colour), grey crop.'),
 ('yard_knight', 'Sparring knight', 1.80, dict(body='B', build=.6, garment='tabard', c1='#4a4c56', c2='#7a2a2a', c3='#3a3c44', metal='#6a6e78', helm='#5a5e68', skin='#c98f69', boots='#2a2628'), 'knights_sword',
  'Holm\'s sparring partner in the yard: helm, mail and a red tabard.'),
]

# ---------------- Keepers ----------------
def k_cinder():
    H = 4.2; J = skeleton(H, hunch=.15, arm_len=1.1, sh_w=.34, hip_w=.13); s = H / 1.75
    iron, iron2, brass, grate, glass, fire = M('#3a3634'), M('#55505a'), M('#b8903a'), M('#1a1210'), M('#ffd27a', emit='#ff9a40'), M('#ff7a2e', emit='#ff5a1e')
    B = limbs(J, s, iron2, iron, .07, .08, m_hand=iron, m_foot=iron)
    ch = (J['Chest'] + J['Neck']) / 2
    add(B, 'Hips', P(prism(8, .2 * s, .24 * s, .22 * s), iron, J['Hips'] + [0, -.12 * s, 0]))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], .2 * s, .24 * s, 8), iron2))
    add(B, 'Chest', P(prism(8, .3 * s, .27 * s, .4 * s), iron, ch + [0, -.2 * s, 0]), P(box(.26 * s, .2 * s, .02 * s), grate, ch + [0, -.02 * s, .29 * s]), P(box(.22 * s, .16 * s, .01 * s), fire, ch + [0, -.02 * s, .3 * s]))
    for y in (-.15, .12): add(B, 'Chest', P(prism(8, .305 * s, .305 * s, .03 * s), brass, ch + [0, y * s, 0]))
    h = J['Head'] + [0, .1 * s, 0]
    add(B, 'Head', P(ellipsoid(.08 * s, .1 * s, .08 * s, 4, 8), glass, h), P(prism(6, .1 * s, .1 * s, .02 * s), brass, h + [0, -.11 * s, 0]), P(prism(6, .06 * s, 0, .07 * s), brass, h + [0, .1 * s, 0]))
    for i in range(6):
        a = i * math.pi / 3; add(B, 'Head', P(seg(h + [math.cos(a) * .095 * s, -.1 * s, math.sin(a) * .095 * s], h + [math.cos(a) * .07 * s, .1 * s, math.sin(a) * .07 * s], .008 * s, .008 * s, 4), brass))
    for side, sx in (('Left', 1), ('Right', -1)): add(B, side + 'Shoulder', P(box(.2 * s, .08 * s, .2 * s), iron2, J[side + 'UpperArm'] + [0, .05 * s, 0]))
    return J, B, 'Lamp-headed iron construct, 4.2 m: furnace chest with grate, brass bands, caged glass lamp head. The grate and lamp materials are emissive so the build can scale their glow with lit braziers.'
def k_rime():
    H = 3.0; J = skeleton(H, arm_len=1.25, sh_w=.18, hip_w=.08); s = H / 1.75
    ice, iceM, white, veil = M('#dcecf8'), M('#b8d4ea'), M('#ffffff'), M('#eaf4ff')
    B = limbs(J, s, iceM, iceM, .035, .045, m_hand=ice)
    add(B, 'Hips', P(prism(10, .5 * s, .14 * s, J['Hips'][1] + .02, 1, .85), ice, (0, 0, 0)))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], .11 * s, .14 * s, 8), ice))
    add(B, 'Chest', P(ellipsoid(.15 * s, .16 * s, .1 * s, 4, 8), ice, (J['Chest'] + J['Neck']) / 2))
    h = J['Head'] + [0, .07 * s, 0]
    add(B, 'Head', P(ellipsoid(.08 * s, .1 * s, .085 * s, 4, 8), veil, h))
    add(B, 'Head', P(extrude([(-.12 * s, 0), (.12 * s, 0), (.35 * s, -1.1 * s), (-.35 * s, -1.1 * s)], .01), M('#cfe3ff'), h + [0, .06 * s, -.1 * s]))
    for i in range(7):
        a = -math.pi / 2 + (i - 3) * .28; add(B, 'Head', P(prism(4, .015 * s, 0, .14 * s), white, h + [math.cos(a + math.pi / 2) * .06 * s, .08 * s, -.02 * s], rz=-(i - 3) * 16))
    hd = J['RightHand']; add(B, 'RightHand', P(prism(5, .03 * s, 0, .7 * s), M('#cfe3ff'), hd + [0, -.05 * s, 0]))
    return J, B, 'Ice bride about 3 m: bell gown, long veil, crown of ice points, an icicle lance. Her double is the same file drawn at alpha one beat late.'
def k_linesman():
    H = 3.8; J = skeleton(H, arm_len=1.45, leg_len=1.2, sh_w=.2, hip_w=.08); s = H / 1.75
    cu, cu2, ir, porc = M('#b87333'), M('#8a5228'), M('#3a3640'), M('#e8e4dc')
    B = limbs(J, s, cu, cu, .028, .035, m_hand=cu2, m_foot=ir)
    add(B, 'Hips', P(box(.22 * s, .12 * s, .12 * s), ir, J['Hips']))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], .06 * s, .07 * s, 6), ir))
    add(B, 'Chest', P(box(.3 * s, .26 * s, .14 * s), ir, (J['Chest'] + J['Neck']) / 2))
    for i in range(6):
        x = (-.12 + i * .048) * s; add(B, 'Chest', P(box(.02 * s, .08 * s, .03 * s), cu2, (J['Chest'] + J['Neck']) / 2 + [x, .02 * s, .09 * s]))
    h = J['Head'] + [0, .07 * s, 0]
    add(B, 'Head', P(box(.12 * s, .16 * s, .12 * s), ir, h))
    for k in range(3): add(B, 'Head', P(prism(8, .05 * s, .04 * s, .03 * s), porc, h + [0, (.09 + k * .035) * s, 0]))
    return J, B, 'Tall iron frame on long copper limbs, about 3.8 m, six switch blades on the chest (the six switches of his ring), a stack of porcelain insulators for a head.'
def k_mercy():
    J = skeleton(3.4, arm_len=1.2, sh_w=.3, hunch=.4); s = 3.4 / 1.75
    pale, paleS, dark, sore = M('#d8e4e0'), M('#b8cac6'), M('#1a1418'), M('#245CDC')
    B = limbs(J, s, paleS, pale, .05, .06, m_hand=pale)
    add(B, 'Root', P(ellipsoid(3.0, 1.0, 2.2, 4, 10), pale, (0, .2, 0)), P(ellipsoid(1.6, .9, 1.2, 4, 8), paleS, (0, 1.1, 0)))
    add(B, 'Chest', P(ellipsoid(.25 * s, .28 * s, .2 * s, 4, 8), pale, (J['Chest'] + J['Neck']) / 2))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], .2 * s, .24 * s, 8), paleS))
    h = J['Head'] + [0, .07 * s, 0]; add(B, 'Head', P(ellipsoid(.11 * s, .13 * s, .11 * s, 4, 8), pale, h), P(extrude([(-.14 * s, 0), (.14 * s, 0), (.3 * s, -.6 * s), (-.3 * s, -.6 * s)], .01), paleS, h + [0, .08 * s, -.12 * s]))
    for i, (x, z) in enumerate([(-1.6, .9), (1.2, 1.2), (-2.3, -.5), (2.2, .2)]): add(B, 'Root', P(seg((x, .1, z), (x * .4, 1.2, z * .5), .035, .02, 4), dark))
    return J, B, 'A huge draped shape, about 6 m across and 3.4 m tall, with a veiled woman rising from it. Dark seams run up the drape (sick, not evil). The five poisoned basins are level pieces (AQ_basin).'
def k_bell():
    H = 5.2; J = skeleton(H, arm_len=1.3, sh_w=.25, hip_w=.06); s = H / 1.75
    ir, ir2, bronze, bronzeD = M('#3a3640'), M('#55505a'), M('#b8903a'), M('#8a6a2a')
    B = limbs(J, s, ir, ir, .02, .03, m_hand=ir2, m_foot=ir)
    add(B, 'Hips', P(prism(6, .1 * s, .06 * s, .1 * s), ir, J['Hips'] + [0, -.05 * s, 0]))
    add(B, 'Spine', P(seg(J['Spine'], J['Neck'], .06 * s, .045 * s, 6), ir2))
    def bell(at, r, bone):
        add(B, bone, P(prism(10, r, r * .45, r * 1.6), bronze, at + [0, -r * 1.6, 0]), P(prism(10, r * 1.08, r * 1.08, r * .12), bronzeD, at + [0, -r * 1.6, 0]), P(ellipsoid(r * .2, r * .2, r * .2, 3, 6), ir, at + [0, -r * 1.75, 0]))
    bell(J['LeftHand'] + [0, -.02, 0], .38, 'LeftHand'); bell(J['RightHand'] + [0, -.02, 0], .38, 'RightHand'); bell(J['Head'] + [0, .9, 0], .48, 'Head')
    add(B, 'Head', P(seg(J['Head'], J['Head'] + [0, .9, 0], .05, .04, 6), ir))
    return J, B, 'An iron bell-frame figure about 5.2 m with three bronze bells: one in each hand and one hung over the head on a post. The bells swing from the hand and head nodes on the beat.'
def k_listener():
    H = 1.5; J = skeleton(H, hunch=.5, sh_w=.16, hip_w=.1, leg_len=.6); s = H / 1.75
    fur, furL, pale, shawl = M('#8a7a68'), M('#a8987e'), M('#d8c8b0'), M('#6a5a4a')
    for side, sx in (('Left', 1), ('Right', -1)):  # seated: knees forward, feet on the floor
        J[side + 'LowerLeg'] = J[side + 'UpperLeg'] + [sx * .02, -.02, .35 * s]; J[side + 'Foot'] = J[side + 'LowerLeg'] + [0, -J[side + 'LowerLeg'][1] + .04, .05]
    B = limbs(J, s, fur, fur, .05, .07, m_hand=pale, m_foot=pale)
    add(B, 'Hips', P(ellipsoid(.22 * s, .16 * s, .2 * s, 4, 8), shawl, J['Hips']))
    add(B, 'Spine', P(seg(J['Spine'], J['Chest'], .16 * s, .17 * s, 8), shawl))
    add(B, 'Chest', P(ellipsoid(.18 * s, .2 * s, .15 * s, 4, 8), shawl, (J['Chest'] + J['Neck']) / 2))
    h = J['Head'] + [0, .07 * s, 0]
    add(B, 'Head', P(ellipsoid(.1 * s, .1 * s, .11 * s, 4, 8), pale, h), P(ellipsoid(.05 * s, .04 * s, .05 * s, 3, 6), furL, h + [0, -.03 * s, .09 * s]))
    add(B, 'Head', P(seg(h + [.04 * s, .07 * s, 0], h + [.12 * s, .36 * s, -.04 * s], .03 * s, .02 * s, 5), pale), P(seg(h + [-.04 * s, .07 * s, 0], h + [-.2 * s, .28 * s, -.06 * s], .03 * s, .02 * s, 5), pale))
    return J, B, 'An old Rabbit Folk Keeper, seated (about 1.5 m standing): shawl, long ears, one ear drooping. Not a fight: she sits on a stone, so the proxy is posed seated.'
def k_shadow():
    o = dict(CAST[3][3]); blk = '#0c0a10'
    for k in ('c1', 'c2', 'c3', 'cape', 'lining', 'hairC', 'skin', 'belt', 'boots', 'collar', 'scar'): o[k] = blk
    o['eyeGlow'] = '#8a5ad0'; J, B, sk = human('kings_shadow', 1.9, o); s = 1.9 / 1.75
    hd = J['RightHand'] + [0, -.05, 0]; vio = M('#6A3A8A', emit='#6A3A8A')
    add(B, 'RightHand', P(lofts([(0, -.02, .02, .006, 0), (.9, -.022, .022, .004, 0), (1.0, 0, 0, 0, 0)]), vio, hd + [0, .05, .05], rx=70))
    return J, B, 'The shape of Cassius in the First War: the Cassius proxy in true black with violet eyes and a violet blade. Use the vfx_band_shadow look (violet rim) on its materials.'

KEEPERS = [('keeper_cinder_warden', 'Cinder Warden', 'Pyre', k_cinder), ('keeper_rime_bride', 'Rime Bride', 'Hoarfrost', k_rime), ('keeper_linesman', 'Linesman', 'Volt', k_linesman),
           ('keeper_drowned_mercy', 'Drowned Mercy', 'Aqua', k_mercy), ('keeper_bellwright', 'Bellwright', 'Thrum', k_bell), ('keeper_last_listener', 'Last Listener', 'Draw', k_listener),
           ('keeper_kings_shadow', "King's Shadow", 'Dawnlight', k_shadow)]

def build_cast():
    out = []
    for id, name, H, o, wpn, note in CAST:
        J, B, sk = human(id, H, o)
        out.append(dict(id=id, name=name, height_m=H, weapon=wpn, note=note, root=assemble(id, J, B, {'height_m': H, 'rig': 'SkeletonProfileHumanoid names', 'default_weapon': wpn}, sk)))
    return out
def build_keepers():
    out = []
    for id, name, pw, fn in KEEPERS:
        J, B, note = fn()
        V = np.vstack([p.V for ps in B.values() for p in ps]); Hh = float(V[:, 1].max())
        out.append(dict(id=id, name=name, power=pw, height_m=round(Hh, 2), note=note, root=assemble(id, J, B, {'power': pw, 'rig': 'SkeletonProfileHumanoid names'})))
    return out
