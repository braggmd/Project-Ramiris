"""Ramiris proxies v4 (DRAFT, art thread): wildlife, the Celestial puppet, and open-world props. Numpy only, same conventions:
metres, Y up, face +Z, feet at Y = 0, one mesh per part pivoted at its joint.
* Wildlife: a parametric quadruped and a bird. Bone node names reuse the humanoid names so the tools stay the same
  (front legs = Left/Right UpperArm, LowerArm, Hand; hind legs = UpperLeg, LowerLeg, Foot), plus Tail and Jaw.
  Living animals keep natural colours with no seams or strings (Wildlife set v1), so they never read as Cult beasts.
* The Celestial puppet: a moon-stone body in Cult rags, smooth faceless head, violet threads up into the dark.
  Threads are child nodes thread_<Bone> (pointing up 8 m); clips keep them vertical.
* Open-world props (OW_*): raider camp, storm crystal crates, fences, fountains, canal bridges, burnable grass and brush cards,
  registered into level_models.PIECES so they share the piece manifest and page. States follow the Open-World Element Pieces kit."""
import math
import numpy as np
from glb_kit import *
from ramiris_models import BONES, PARENT
from level_models import M, bx, cyl, rock, arch, piece
from cast_models import human

QB = BONES + ['Tail', 'Jaw']
QP = dict(PARENT, Tail='Hips', Jaw='Head')

def q_assemble(name, J, B, extras):
    nodes = {}
    for b in ['Root'] + QB:
        pos = J[b] if b != 'Root' else np.zeros(3)
        for p in B.get(b, []):
            p.V = p.V - pos
            if p.I is not None: p.I = p.I - pos
        nodes[b] = Node(b, pos, B.get(b, []))
    for b in QB:
        nodes[QP[b]].children.append(nodes[b]); nodes[b].t = J[b] - (J[QP[b]] if QP[b] != 'Root' else 0)
    return Node(name, children=[nodes['Root']], extras=extras)

# ---------------- quadrupeds ----------------
def quad(o):
    """o: L body length, H shoulder height, g girth, neck, head, leg, c (coat), c2 (belly/dark), hoof, horns, antlers, tusks, hump, ears, tail, mane"""
    L, H, g = o['L'], o['H'], o.get('g', .22 * o['H'] / .8)
    J = {}
    J['Hips'] = np.array([0, H * .96, -L / 2]); J['Spine'] = J['Hips'] + [0, H * .02, L * .4]; J['Chest'] = np.array([0, H * .98, L * .42])
    J['Neck'] = J['Chest'] + [0, H * .08, L * .12]; J['Head'] = J['Neck'] + [0, o.get('neck', .32) * H * .8, o.get('neck', .32) * H * .5]
    J['Jaw'] = J['Head'] + [0, -o['head'] * .25, o['head'] * .25]; J['Tail'] = J['Hips'] + [0, H * .02, -g * .9]
    for s, sx in (('Left', 1), ('Right', -1)):
        w = g * .75
        J[s + 'Shoulder'] = J['Chest'] + [sx * w * .3, -H * .02, 0]; J[s + 'UpperArm'] = J['Chest'] + [sx * w, -H * .12, 0]
        J[s + 'LowerArm'] = J[s + 'UpperArm'] + [0, -H * .4, -H * .03]; J[s + 'Hand'] = np.array([sx * w, H * .1, J[s + 'LowerArm'][2] + H * .02])
        J[s + 'UpperLeg'] = J['Hips'] + [sx * w, -H * .1, 0]; J[s + 'LowerLeg'] = J[s + 'UpperLeg'] + [0, -H * .38, H * .1]
        J[s + 'Foot'] = np.array([sx * w, H * .1, J[s + 'LowerLeg'][2] - H * .12])
    c, c2 = M(o['c']), M(o.get('c2', o['c'])); hoof = M(o.get('hoof', '#2a2420')); B = {}
    def add(b, *ps): B.setdefault(b, []).extend(ps)
    add('Hips', P(ellipsoid(g * .95, g * .95, g * 1.1, 4, 8), c, J['Hips']))
    add('Spine', P(seg(J['Hips'], J['Chest'], g * .95, g, 8, 1, .95), c), P(seg(J['Hips'] + [0, -g * .35, 0], J['Chest'] + [0, -g * .35, 0], g * .6, g * .65, 6), c2))
    add('Chest', P(ellipsoid(g * 1.05, g * 1.1, g * 1.0, 4, 8), c, J['Chest']))
    if o.get('hump'): add('Chest', P(ellipsoid(g * .9, g * .9, g * 1.1, 4, 8), c, J['Chest'] + [0, g * .8, -g * .2]))
    if o.get('mane'): add('Neck', P(extrude([(0, 0), (.02, 0), (.02, o['neck'] * H * .9), (0, o['neck'] * H * .9)], g * .1), M(o['mane']), J['Neck'] + [0, g * .5, -g * .3], rx=-30))
    add('Neck', P(seg(J['Neck'], J['Head'], g * .55, g * .4, 6), c))
    hd = o['head']; hc = J['Head']
    add('Head', P(ellipsoid(hd * .42, hd * .42, hd * .5, 4, 8), c, hc), P(prism(6, hd * .26, hd * .16, hd * .6), c, hc + [0, -hd * .05, hd * .25], rx=90),
        P(ellipsoid(hd * .07, hd * .06, hd * .05, 3, 5), M('#14100e'), hc + [0, -hd * .02, hd * .86]))
    for sx in (1, -1):
        add('Head', P(ellipsoid(hd * .05, hd * .05, hd * .04, 3, 5), M('#14100e'), hc + [sx * hd * .26, hd * .12, hd * .3]))
        er = o.get('ears', .3)
        if er: add('Head', P(prism(4, hd * .1, 0, hd * er * 1.4, sz=.4), c, hc + [sx * hd * .25, hd * .3, -hd * .1], rz=-sx * 15))
        if o.get('horns'): add('Head', P(seg(hc + [sx * hd * .3, hd * .25, 0], hc + [sx * hd * .75, hd * .55, hd * .1], hd * .07, hd * .02, 5), M(o['horns'])))
        if o.get('antlers'):
            ab = hc + [sx * hd * .2, hd * .35, -hd * .05]; at = ab + [sx * hd * .6, hd * 1.2, -hd * .3]; m_ = M(o['antlers'])
            add('Head', P(seg(ab, at, hd * .05, hd * .025, 5), m_))
            for t in (.35, .65): p0 = ab + (at - ab) * t; add('Head', P(seg(p0, p0 + [sx * hd * .05, hd * .35, hd * .25], hd * .03, hd * .015, 4), m_))
        if o.get('tusks'): add('Jaw', P(prism(4, hd * .04, 0, hd * .3), M('#e8e0cc'), J['Jaw'] + [sx * hd * .15, 0, hd * .2], rx=-30))
    add('Jaw', P(prism(6, hd * .18, hd * .1, hd * .45, sz=.6), c2, J['Jaw'] + [0, -hd * .05, 0], rx=90))
    lr = o.get('leg', .055) * H / .8
    for s in ('Left', 'Right'):
        add(s + 'UpperArm', P(seg(J[s + 'UpperArm'], J[s + 'LowerArm'], lr * 1.3, lr, 6), c)); add(s + 'LowerArm', P(seg(J[s + 'LowerArm'], J[s + 'Hand'], lr, lr * .75, 6), c2))
        add(s + 'Hand', P(box(lr * 1.6, J[s + 'Hand'][1], lr * 2), hoof, (J[s + 'Hand'][0], J[s + 'Hand'][1] / 2, J[s + 'Hand'][2] + lr * .3)))
        add(s + 'UpperLeg', P(seg(J[s + 'UpperLeg'], J[s + 'LowerLeg'], lr * 1.6, lr * 1.1, 6), c)); add(s + 'LowerLeg', P(seg(J[s + 'LowerLeg'], J[s + 'Foot'], lr * 1.0, lr * .75, 6), c2))
        add(s + 'Foot', P(box(lr * 1.6, J[s + 'Foot'][1], lr * 2), hoof, (J[s + 'Foot'][0], J[s + 'Foot'][1] / 2, J[s + 'Foot'][2] + lr * .3)))
    tl = o.get('tail', .3)
    add('Tail', P(seg(J['Tail'], J['Tail'] + [0, -tl * .5, -tl], g * o.get('tail_r', .18), g * .08, 5), M(o.get('tailC', o['c']))))
    if o.get('tip'): add('Tail', P(ellipsoid(g * .15, g * .15, g * .2, 3, 6), M(o['tip']), J['Tail'] + [0, -tl * .5, -tl]))
    for seam in o.get('seams', []): add('Spine', P(seg(J['Hips'] + [g * .9 * seam, g * .4, .1], J['Chest'] + [g * .9 * seam, g * .5, -.1], .015, .015, 4), M(o['seamC'], emit=o['seamC'])))
    return J, B

def bird(o):
    H, span = o['H'], o['span']; J = {}
    J['Hips'] = np.array([0, H * .55, -H * .1]); J['Spine'] = J['Hips'] + [0, H * .05, H * .15]; J['Chest'] = J['Spine'] + [0, H * .08, H * .15]
    J['Neck'] = J['Chest'] + [0, H * .12, H * .08]; J['Head'] = J['Neck'] + [0, H * .14, H * .05]; J['Jaw'] = J['Head'] + [0, 0, H * .08]; J['Tail'] = J['Hips'] + [0, 0, -H * .15]
    for s, sx in (('Left', 1), ('Right', -1)):
        J[s + 'Shoulder'] = J['Chest'] + [sx * H * .05, H * .03, 0]; J[s + 'UpperArm'] = J['Chest'] + [sx * H * .12, H * .05, 0]
        J[s + 'LowerArm'] = J[s + 'UpperArm'] + [sx * span * .2, 0, -H * .02]; J[s + 'Hand'] = J[s + 'LowerArm'] + [sx * span * .15, 0, 0]
        J[s + 'UpperLeg'] = J['Hips'] + [sx * H * .06, -H * .05, H * .05]; J[s + 'LowerLeg'] = J[s + 'UpperLeg'] + [0, -H * .2, H * .02]; J[s + 'Foot'] = np.array([sx * H * .06, .02, J[s + 'LowerLeg'][2] + .02])
    c, c2, bk = M(o['c']), M(o.get('c2', o['c'])), M(o.get('beak', '#d8a838')); B = {}
    def add(b, *ps): B.setdefault(b, []).extend(ps)
    add('Hips', P(ellipsoid(H * .12, H * .13, H * .2, 4, 8), c, J['Hips'] + [0, 0, H * .1]))
    add('Chest', P(ellipsoid(H * .14, H * .15, H * .16, 4, 8), c, J['Chest']))
    add('Neck', P(seg(J['Neck'], J['Head'], H * .06, H * .05, 6), M(o.get('neckC', o['c']))))
    add('Head', P(ellipsoid(H * .07, H * .07, H * .09, 4, 6), M(o.get('headC', o['c'])), J['Head']), P(prism(4, H * .03, 0, H * .1, sz=.6), bk, J['Head'] + [0, -H * .01, H * .06], rx=90))
    for s, sx in (('Left', 1), ('Right', -1)):
        a, b_, h = J[s + 'UpperArm'], J[s + 'LowerArm'], J[s + 'Hand']; ch = H * .3
        add(s + 'UpperArm', P(box(abs(b_[0] - a[0]), H * .02, ch), c, ((a + b_) / 2) + [0, 0, -ch * .3]))
        add(s + 'LowerArm', P(box(abs(h[0] - b_[0]), H * .02, ch * .9), c2, ((b_ + h) / 2) + [0, 0, -ch * .3]))
        add(s + 'Hand', P(extrude([(0, 0), (sx * span * .18, -ch * .2), (sx * span * .12, -ch * .9), (0, -ch * .8)], H * .015), c2, h + [0, 0, ch * .15], rx=90))
        add(s + 'UpperLeg', P(seg(J[s + 'UpperLeg'], J[s + 'LowerLeg'], H * .03, H * .02, 5), c)); add(s + 'LowerLeg', P(seg(J[s + 'LowerLeg'], J[s + 'Foot'], H * .012, H * .012, 4), bk))
        add(s + 'Foot', P(box(H * .05, .02, H * .08), bk, J[s + 'Foot'] + [0, -.01, .01]))
    add('Tail', P(extrude([(-H * .08, 0), (H * .08, 0), (H * .12, -H * .3), (-H * .12, -H * .3)], H * .015), c2, J['Tail'], rx=95))
    return J, B

WILDLIFE = [  # id, name, kind, params, note
    ('grey_wolf', 'Grey wolf', 'quad', dict(L=.95, H=.8, c='#7a7a78', c2='#a8a49c', neck=.3, head=.26, ears=.45, tail=.45, tail_r=.22, leg=.045, hoof='#3a3634'), 'Woods. Snap, and circles behind you (hamstring).'),
    ('red_deer', 'Red deer', 'quad', dict(L=1.15, H=1.15, c='#8a5a3a', c2='#c8a07a', neck=.5, head=.3, ears=.4, antlers='#c8b490', tail=.12, leg=.035), 'Woods. Flees; antlers drop in winter (antler node can be hidden).'),
    ('boar', 'Boar', 'quad', dict(L=1.1, H=.8, g=.3, c='#4a3e34', c2='#3a3028', neck=.15, head=.34, ears=.3, tusks=1, tail=.2, leg=.06), 'Woods. Charges in a straight line.'),
    ('bear', 'Bear', 'quad', dict(L=1.5, H=1.1, g=.42, c='#4a3424', c2='#3a2a1c', neck=.2, head=.36, ears=.18, tail=.08, leg=.09, hoof='#2a2018'), 'Woods. Rears and swipes.'),
    ('fox', 'Fox', 'quad', dict(L=.55, H=.4, c='#c86a2a', c2='#e8dcc8', neck=.32, head=.16, ears=.5, tail=.45, tail_r=.3, tip='#f4ecdc', leg=.03, hoof='#2a2018'), 'Plains and farms.'),
    ('rabbit', 'Rabbit', 'quad', dict(L=.3, H=.22, g=.08, c='#a89078', c2='#e0d4c0', neck=.2, head=.09, ears=1.2, tail=.05, tip='#f4ecdc', leg=.02, hoof='#a89078'), 'Plains and farms.'),
    ('plains_bison', 'Plains bison', 'quad', dict(L=2.3, H=1.75, g=.55, c='#5a3e2a', c2='#3e2a1c', neck=.1, head=.5, ears=.12, horns='#2a2420', hump=1, tail=.4, leg=.09), 'Plains. No crackle (unlike the Thunderhoof).'),
    ('thunderhoof', 'Thunderhoof', 'quad', dict(L=2.4, H=1.85, g=.57, c='#4a3a40', c2='#2e2630', neck=.1, head=.52, ears=.12, horns='#d8d0e8', hump=1, tail=.4, leg=.09, seams=(-1, 0, 1), seamC='#C77DFF'), 'Charged fauna (canon name). Violet crackle seams are emissive; ride or avoid in storms.'),
    ('windstrider', 'Windstrider', 'quad', dict(L=1.3, H=1.7, g=.24, c='#c8b898', c2='#e8dcc8', neck=.7, head=.24, ears=.35, mane='#cfe8f0', tail=.6, tailC='#cfe8f0', leg=.03), 'Charged fauna (canon name), never hunted. Tall plains runner with a wind-ribbon mane.'),
    # v2 (12/04, living world): every ecology.json land species gets its own body (they borrowed the deer, fox, bison and boar before)
    ('marmot', 'Marmot', 'quad', dict(L=.45, H=.22, g=.11, c='#8a6a48', c2='#c8a880', neck=.15, head=.11, ears=.15, tail=.16, tail_r=.25, leg=.028, hoof='#3a2a20'), 'Uplands. Whistles a warning: nearby herds bolt.'),
    ('coyote', 'Coyote', 'quad', dict(L=.8, H=.6, c='#a08868', c2='#d8c8a8', neck=.3, head=.2, ears=.55, tail=.4, tail_r=.22, leg=.035, hoof='#3a3020', tip='#3a2e24'), 'Farms and plains at dusk. Smaller and sandier than the wolf.'),
    ('lynx', 'Lynx', 'quad', dict(L=.75, H=.6, c='#b8a080', c2='#e8dcc8', neck=.2, head=.18, ears=.4, tail=.08, tip='#1a1414', leg=.048, hoof='#b8a080'), 'Woods. Tufted ears, a stub tail, big paws.'),
    ('elk', 'Elk', 'quad', dict(L=1.6, H=1.45, c='#8a6a48', c2='#4a3424', neck=.5, head=.36, ears=.4, antlers='#d8c8a0', tail=.1, leg=.045), 'Woods and uplands. Dark neck, wide antlers.'),
    ('caribou', 'Caribou', 'quad', dict(L=1.4, H=1.15, c='#8a7a68', c2='#e8e0d0', neck=.45, head=.3, ears=.35, antlers='#c8b490', mane='#e8e0d0', tail=.1, leg=.045), 'Ice range. Pale ruff, antlers on both sexes.'),
    ('pronghorn', 'Pronghorn', 'quad', dict(L=1.1, H=.9, c='#c08a4a', c2='#f0e8d8', neck=.45, head=.24, ears=.45, horns='#1a1414', tail=.08, tip='#f0e8d8', leg=.03), 'Reach plains. The fastest runner; white rump.'),
    ('moose', 'Moose', 'quad', dict(L=2.0, H=1.85, g=.45, c='#3a2a1e', c2='#5a4a3a', neck=.3, head=.55, ears=.3, antlers='#c8b490', hump=1, tail=.08, leg=.07), 'Wet woods. Territorial: palmate antlers, a shoulder hump.'),
    ('muskox', 'Muskox', 'quad', dict(L=1.8, H=1.3, g=.5, c='#3a2e26', c2='#2a201a', neck=.08, head=.42, ears=.08, horns='#d8ccb0', hump=1, mane='#3a2e26', tail=.1, leg=.08), 'Ice range. Shaggy, low horns; the herd rings up.'),
    ('wolverine', 'Wolverine', 'quad', dict(L=.8, H=.4, g=.17, c='#3a2e26', c2='#8a6a48', neck=.15, head=.16, ears=.15, tail=.25, tail_r=.3, leg=.045, hoof='#1a1410'), 'Ice range and peaks. Small and furious.'),
    ('beaver', 'Beaver', 'quad', dict(L=.7, H=.3, g=.15, c='#6a4a30', c2='#5a3e28', neck=.1, head=.14, ears=.1, tail=.3, tail_r=.5, tailC='#3a2e26', leg=.03, hoof='#3a2a20'), 'Rivers. Flat dark tail.'),
    ('otter', 'Otter', 'quad', dict(L=.9, H=.28, g=.1, c='#5a4030', c2='#a8906c', neck=.25, head=.1, ears=.1, tail=.45, tail_r=.35, leg=.025, hoof='#3a2a20'), 'Rivers and coast. Long and low.'),
    ('heron', 'Heron', 'bird', dict(H=1.0, span=1.7, c='#9aa0a8', c2='#6a707a', headC='#f0f0ec', neckC='#e0e0dc', beak='#d8b848'), 'Water edges. Stands still, then flushes.'),
    ('condor', 'Condor', 'bird', dict(H=1.1, span=3.0, c='#1a1a1c', c2='#2a2a2c', headC='#c87a6a', neckC='#f0ece0'), 'Peaks. Black, a white ruff, a bare head; not the Thunderbird.'),
    ('cave_bat', 'Cave bat', 'bird', dict(H=.25, span=.45, c='#3a302c', c2='#2a2220', beak='#3a302c'), 'Caves and ruins. A cloud of them flushes at light.'),
    ('thunderbird', 'Thunderbird', 'bird', dict(H=1.3, span=3.4, c='#2e2a40', c2='#4a3a6a', headC='#d8d0e8', neckC='#3a3450', beak='#C77DFF'), 'Charged fauna (ecology.json). Storm-violet; bigger than the condor.'),
    ('eagle', 'Eagle', 'bird', dict(H=.8, span=2.0, c='#4a3424', c2='#3a281c', headC='#f0ece0', neckC='#f0ece0'), 'Sky. Glides on thermals; wings are the arm bones.')]

def build_wildlife():
    out = []
    for id, name, kind, o, note in WILDLIFE:
        J, B = quad(o) if kind == 'quad' else bird(o)
        V = np.vstack([p.V for ps in B.values() for p in ps])
        out.append(dict(id=id, name=name, kind=kind, J=J, note=note, height_m=round(float(V[:, 1].max()), 2), length_m=round(float(np.ptp(V[:, 2])), 2),
                        root=q_assemble(id, J, B, {'kind': kind, 'rig': 'humanoid bone names (front legs = arms) + Tail, Jaw'})))
    return out

# ---------------- the Celestial puppet ----------------
PUPPET_THREADS = ['Head', 'LeftHand', 'RightHand', 'LeftShoulder', 'RightShoulder', 'Hips']
def build_puppet():
    stone = '#d8d4cc'
    o = dict(body='B', build=.2, garment='robe', c1='#4a3a52', c2='#2a2232', c3='#3a2e40', skin=stone, hair='short', hairC=stone, eye=stone, boots=stone)
    J, B, sk = human('celestial_puppet', 2.0, o); s = 2.0 / 1.75
    rag = M('#4a3a52')
    for i, (x, z) in enumerate(((-.12, .1), (.1, .12), (.0, -.13), (.15, -.05))):
        B.setdefault('Hips', []).append(P(extrude([(-.05, 0), (.05, 0), (.03, -.55), (-.06, -.5)], .01), rag, J['Hips'] + [x * s, -.6 * s, z * s], ry=i * 47))
    from ramiris_models import assemble
    root = assemble('celestial_puppet', J, B, {'height_m': 2.0, 'rig': 'SkeletonProfileHumanoid names', 'threads': ['thread_' + b for b in PUPPET_THREADS]}, sk)
    vio = M('#8a5ad0', emit='#6A3A8A'); offs = {'Head': [0, .2 * s, 0], 'LeftHand': [0, -.03, 0], 'RightHand': [0, -.03, 0], 'LeftShoulder': [.1, .05, 0], 'RightShoulder': [-.1, .05, 0], 'Hips': [0, .05, -.1]}
    def find(n, name):
        if n.name == name: return n
        for c in n.children:
            r = find(c, name)
            if r: return r
    for b in PUPPET_THREADS:
        find(root, b).children.append(Node('thread_' + b, np.array(offs[b], float), [P(seg((0, 0, 0), (0, 4, 0), .008, .008, 4), vio)]))
    return J, root

# ---------------- open-world props ----------------
REG = {'timber': '#8a6a48', 'timberD': '#5e4630', 'stone': '#b0a898', 'stoneD': '#807868', 'cloth': '#c8b890', 'metal': '#b8903a', 'ground': ('#7aa050', '#5e8a3e', '#466a30')}
tm, tmD, stn, stnD, cloth, metal = M(REG['timber']), M(REG['timberD']), M(REG['stone']), M(REG['stoneD']), M(REG['cloth']), M('#5a5e68')
g0, g1, g2 = (M(c) for c in REG['ground']); rope = M('#6a5a48'); scorch = M('#2a2420')
NOTE_REG = ' Colours are the Verdant Crowns set; other regions swap materials (Open-World Element Pieces kit).'

def tri_prism(p0, p1, p2, t, m):
    poly = [p0, p1, p2]; V = [[x, y, -t / 2] for x, y in poly] + [[x, y, t / 2] for x, y in poly]
    F = [(0, 1, 2), (3, 5, 4), (0, 3, 4), (0, 4, 1), (1, 4, 5), (1, 5, 2), (2, 5, 3), (2, 3, 0)]
    return Part((np.array(V, float), np.array(F)), m)

@piece('OW_tent_raider', 'openworld', '2.6 x 2.6 x 1.8', ['whole', 'burning', 'burnt', 'broken'], 'Raider camp tent. Burnt: hide canvas, show scorch. Broken: pole node tips 50 deg.' + NOTE_REG)
def _():
    w, h = 2.6, 1.8; V = np.array([[-w / 2, 0, -w / 2], [w / 2, 0, -w / 2], [w / 2, 0, w / 2], [-w / 2, 0, w / 2], [0, h, 0]], float)
    F = np.array([(0, 4, 1), (1, 4, 2), (2, 4, 3), (3, 4, 0)])
    return [bx(w * .8, .02, w * .8, scorch, y=-.02)], [Node('pole', parts=[cyl(.05, h + .2, tmD, n=6)]), Node('canvas', parts=[Part((V, F), cloth, (0, 0, 0)), P(box(.6, .9, .02), M('#2a2018'), (0, .45, w / 2 - .32), rx=-27)]),
                                                        Node('guy_ropes', parts=[P(seg((0, h, 0), (x * 2, 0, z * 2), .01, .01, 4), rope) for x, z in ((1, 1), (-1, 1), (1, -1), (-1, -1))])]
@piece('OW_stockade_wall', 'openworld', '3 x 2.2', ['whole', 'burning', 'burnt', 'broken'], 'Seven pointed stakes on a rail. Broken: stake_3 and stake_4 fall. Burnt: stakes scale down and swap to scorch.' + NOTE_REG)
def _():
    kids = []
    for i in range(7):
        x = -1.26 + i * .42; m = tm if i % 2 else tmD
        kids.append(Node(f'stake_{i}', (x, 0, 0), [cyl(.17, 2.0, m, n=6), P(prism(6, .17, 0, .35), m, (0, 2.0, 0))]))
    return [bx(3, .12, .1, tmD, 0, 1.55, .18)], kids
@piece('OW_stockade_gate', 'openworld', '3 x 2.6', ['shut', 'open', 'burning', 'burnt'], 'Two leaves of stakes on posts.' + NOTE_REG)
def _():
    leaf = lambda sx: [cyl(.13, 2.0, tm, sx * (.2 + .3 * i), 0, 0, n=6) for i in range(5)] + [bx(1.45, .1, .08, tmD, sx * .73, .5, .15), bx(1.45, .1, .08, tmD, sx * .73, 1.5, .15)]
    return [cyl(.2, 2.6, tmD, -1.6, n=6), cyl(.2, 2.6, tmD, 1.6, n=6), bx(3.6, .2, .3, tmD, 0, 2.5)], [Node('leaf_left', (-1.5, 0, 0), leaf(1)), Node('leaf_right', (1.5, 0, 0), leaf(-1))]
@piece('OW_watch_platform', 'openworld', '2 x 2 x 4', ['whole', 'burning', 'burnt', 'collapsed'], 'Raider lookout on four legs with a ladder.' + NOTE_REG)
def _():
    legs = [cyl(.08, 3.2, tmD, x, 0, z, n=6) for x in (-.9, .9) for z in (-.9, .9)]
    deck = [bx(2.2, .12, 2.2, tm, 0, 3.2)] + [bx(.06, .9, 2.2, tmD, x, 3.32) for x in (-1.07, 1.07)] + [bx(2.2, .9, .06, tmD, 0, 3.32, -1.07)]
    lad = [bx(.06, 3.3, .06, tmD, x, 0, 1.3) for x in (-.25, .25)] + [bx(.5, .05, .05, tm, 0, .35 * i, 1.3) for i in range(1, 10)]
    return legs + lad, [Node('deck', parts=deck)]
@piece('OW_campfire', 'openworld', '1.2', ['cold', 'lit', 'doused (steam)'], 'Stone ring and logs; the flame child is emissive.')
def _(): return [rock(.14, stnD, math.cos(a) * .5, 0, math.sin(a) * .5, seed=i) for i, a in enumerate(np.linspace(0, 2 * math.pi, 9)[:-1])] + [P(seg((-.35, .08, 0), (.35, .08, 0), .06, .06, 5), tmD, ry=a) for a in (0, 60, 120)], [Node('flame', parts=[P(prism(5, .25, 0, .6), M('#ff8a2e', emit='#ff8a2e'), (0, .08, 0)), P(prism(5, .12, 0, .4), M('#ffd27a', emit='#ffd27a'), (0, .1, 0))])]
@piece('OW_crate_storm_crystal', 'openworld', '1.2 x 0.9', ['dim', 'charging', 'full', 'blown'], 'Storm crystal crate: three crystals in a wooden crate. Swap the crystals material to the live one (emissive cyan #7ae8ff, toon_cbff4ff_glow) as it charges; blown hides crate and crystals and spawns the burst VFX.')
def _():
    return [], [Node('crate', parts=[bx(1.2, .9, .9, M('#6a5a48')), bx(1.22, .1, .92, M('#4a3e32'), 0, .8), bx(1.22, .1, .92, M('#4a3e32'), 0, .1)]),
                Node('crystals', (0, .9, 0), [P(prism(5, .09, 0, h), M('#7aa8b8'), (x, 0, z)) for x, z, h in ((-.3, 0, .3), (0, .1, .45), (.3, -.1, .28))])]
M('#bff4ff', emit='#7ae8ff')  # the live crystal material, registered so the build can find it
@piece('OW_fence_metal_rail', 'openworld', '3.2 x 1.4', ['whole', 'live (Volt)', 'brittle (Hoarfrost)', 'shattered'], 'Iron rail fence: metal carries charge. Shattered: rails fall flat.')
def _(): return [cyl(.045, 1.4, metal, -1.6 + i * 3.2 / 6, n=5) for i in range(7)], [Node('rails', parts=[bx(3.2, .08, .05, metal, 0, 1.32), bx(3.2, .06, .05, metal, 0, .68)])]
@piece('OW_fence_wood', 'openworld', '3 x 1.2', ['whole', 'burning', 'ash', 'broken'], 'Split-rail farm fence; burns.' + NOTE_REG)
def _(): return [cyl(.07, 1.2, tmD, x, n=6) for x in (-1.5, 1.5)], [Node('rail_top', parts=[P(seg((-1.5, 1.0, 0), (1.5, 1.0, 0), .05, .05, 5), tm)]), Node('rail_low', parts=[P(seg((-1.5, .5, 0), (1.5, .5, 0), .05, .05, 5), tm)])]
@piece('OW_fountain_city', 'openworld', '5 across x 3', ['flowing', 'still', 'frozen', 'live (Volt: whole pool carries)'], 'Tiered city fountain (Lucendra sinter). Water children swap to ice or live materials.')
def _():
    sin, sinD = M('#c7b99a'), M('#9a8e74')
    stone = [cyl(2.5, .55, sin, n=16), cyl(.35, 1.6, sinD, 0, .55, n=8, r1=.25), cyl(1.1, .2, sin, 0, 2.0, n=12, r1=1.2), cyl(.15, .7, sinD, 0, 2.2, n=6), cyl(.4, .12, sin, 0, 2.9, n=8)]
    water = M('#4a8ac0')
    return stone, [Node('water_basin', (0, .45, 0), [cyl(2.3, .06, water, n=16)]), Node('water_bowl', (0, 2.12, 0), [cyl(1.0, .05, water, n=12)]), Node('water_spout', (0, 2.9, 0), [P(prism(6, .06, .25, 1.0, rot=0), M('#a8d8f0'), (0, -.95, 0))])]
@piece('OW_fountain_basin_small', 'openworld', '1.6 across', ['flowing', 'still', 'frozen', 'live'], 'Street well basin with a lion-less spout post.')
def _(): return [cyl(.8, .6, stn, n=10), cyl(.12, 1.3, stnD, 0, 0, -.6, n=6), P(seg((0, 1.1, -.6), (0, 1.0, -.3), .04, .03, 5), metal)], [Node('water', (0, .5, 0), [cyl(.7, .05, M('#4a8ac0'), n=10)])]
@piece('OW_bridge_canal_stone', 'openworld', '8 span x 3 wide', ['whole', 'cracked', 'broken (Thrum)'], 'Arched canal bridge in old stone; deck top at 1.65 m. Broken: keystone node drops and the deck cracks open (swap to the broken deck in the build).')
def _():
    ps = []
    for i in range(9):
        a = math.pi * i / 8; x = -4 * math.cos(a); y = 1.2 * math.sin(a)
        if i != 4: ps.append(bx(1.0, .45, 3, stn, x, y + .1))
    ps += [bx(1.5, 1.6, 3.2, stnD, -4.6), bx(1.5, 1.6, 3.2, stnD, 4.6), bx(9.4, .25, 3, stn, 0, 1.4), bx(9.4, .5, .25, stnD, 0, 1.65, 1.4), bx(9.4, .5, .25, stnD, 0, 1.65, -1.4)]
    for sx in (1, -1): ps += [bx(1.2, .9, 3, stnD, sx * 3.3, .5), bx(1.0, .5, 3, stnD, sx * 2.3, .9)]
    return ps, [Node('keystone', (0, 1.3, 0), [bx(1.0, .45, 3, stnD)])]
@piece('OW_bridge_canal_wood', 'openworld', '6 x 2.4', ['whole', 'burning', 'burnt (gap)', 'frozen over'], 'Flat timber canal bridge on two trestles; planks are a child so a burnt bridge leaves a gap.')
def _(): return [cyl(.12, 1.2, tmD, x, -1.2, z, n=6) for x in (-1.5, 1.5) for z in (-1, 1)], [Node('deck', parts=[bx(.28, .08, 2.4, tm if i % 2 else tmD, -2.9 + i * .3, 0) for i in range(20)] + [bx(6, .06, .06, tmD, 0, .9, z) for z in (-1.15, 1.15)] + [cyl(.04, .9, tmD, x, 0, z, n=5) for x in (-2.9, 0, 2.9) for z in (-1.15, 1.15)])]
@piece('OW_canal_wall', 'openworld', '4 x 2 deep', ['dry', 'water'], 'Canal edge with coping; water child sits 0.6 m down.')
def _(): return [bx(4, 2, .6, stnD, 0, -2), bx(4, .2, .8, stn, 0, 0)], [Node('water', (0, -.6, 1.5), [bx(4, .05, 2.4, M('#3a6a9a'))])]

def grass_card(n, w, h, seed, cols):
    rnd = np.random.default_rng(seed); ps = []
    for k, ang in enumerate((0, 60, 120)):
        R = rotm(0, ang, 0)
        for i in range(n):
            x = -w / 2 + w * (i + .5) / n + rnd.uniform(-.04, .04); hh = h * rnd.uniform(.6, 1.0); bw = w / n * .9
            pr = tri_prism((x - bw / 2, 0), (x + bw / 2, 0), (x + rnd.uniform(-.06, .06), hh), .01, cols[(i + k) % len(cols)])
            pr.V = pr.V @ R.T; ps.append(pr)
    return ps
@piece('OW_grass_card', 'openworld', '1 x 0.5', ['green', 'burning', 'ash', 'wet', 'regrown'], 'Burnable grass: three crossed cards of flat blades (no alpha texture needed). Swap materials for the state; the build spreads fire card to card.' + NOTE_REG)
def _(): return [], [Node('blades', parts=grass_card(7, 1.0, .5, 3, [g0, g1]))]
@piece('OW_grass_tall_card', 'openworld', '1.2 x 1.1', ['green', 'burning', 'ash', 'wet', 'regrown'], 'Tall grass that hides a crouching player; burns fast.' + NOTE_REG)
def _(): return [], [Node('blades', parts=grass_card(6, 1.2, 1.1, 5, [g0, g1, M('#a8a060')]))]
@piece('OW_brush_card', 'openworld', '1.4 x 1', ['green', 'burning', 'ash', 'wet', 'regrown'], 'Burnable brush: a twig base and leaf clumps; clumps are children so ash can hide them.' + NOTE_REG)
def _():
    twigs = [P(seg((0, 0, 0), (math.cos(a) * .45, .7, math.sin(a) * .45), .03, .01, 4), tmD) for a in np.linspace(0, 2 * math.pi, 6)[:-1]]
    return twigs, [Node('leaves', parts=[P(ellipsoid(.32, .26, .32, 3, 6), g1 if i % 2 else g2, (math.cos(a) * .35, .6 + .1 * (i % 2), math.sin(a) * .35)) for i, a in enumerate(np.linspace(0, 2 * math.pi, 6)[:-1])] + [P(ellipsoid(.35, .3, .35, 3, 6), g0, (0, .85, 0))])]
@piece('OW_ash_patch', 'openworld', '2 x 2', ['ash', 'embers'], 'What a burnt grass or brush card leaves; place under it.')
def _(): return [P(prism(10, 1.0, .9, .03), M('#3a3430')), P(prism(7, .4, .3, .035), M('#5a524c'), (.3, 0, -.2))], [Node('embers', parts=[P(ellipsoid(.04, .02, .04, 3, 5), M('#ff6a2a', emit='#ff6a2a'), (x, .03, z)) for x, z in ((.2, .1), (-.3, .3), (.1, -.4), (-.4, -.2))])]
