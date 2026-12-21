"""Ramiris loot models v1 (DRAFT, art thread, 2026-12-04), for the quest thread's loot list (/mnt/project-files/v9-quests/loot/loot_items.json).
* Weapons: the seven Keepers' weapons and Ysgar's Cleaver, built like the 18 proxies (grip at the origin, blade up +Y, a `tip` node),
  in weapons/<item id>.glb so ProxyArt.WeaponFile finds them by item id.
* Body armour: the seven shop armours, the seven labyrinth armours and Korrund's Mantle as worn shells, armour/<item id>.glb.
  Each shell is a node per bone (armour_Chest, armour_Spine, armour_Hips, armour_LeftUpperArm, ...) placed on the 1.75 m player
  skeleton; the game pins each node to that bone with a BoneAttachment3D (ArmourLook.Wear), scaled to the body's height.
Foe-made pieces stay grim: chitin lamellar is dark oil-green plates, Korrund's Mantle a stinking grey Pack Hunter hide.
Usage: python3 loot_models.py <out_dir>   (writes weapons/, armour/ and loot_manifest.json)"""
import os, sys, json, math
import numpy as np
from glb_kit import *
from ramiris_models import MATS, mat, grip, guard, blade, shaft, skeleton, BONES

for n, c in dict(char='#2a2220', cinder_seam='#ff7a2e', rime='#d8ecff', rime_dk='#7aa0c8', copper='#c87a3a', sea_iron='#6a8a94', bell='#a8885a', void_ash='#3a2e48',
                 shadow_steel='#2a2630', dawn_gold='#e8c870', ysgar_black='#1e1c1c', cord_grey='#6a6660', gambeson='#a8946a', gambeson_dk='#7a6a4a', brig='#6a4a30', rivet='#c8a050',
                 mail='#8a8e96', mail_dk='#5a5e66', scale_m='#8a8a7a', chitin='#1e3a24', chitin_dk='#132618', halfplate='#a8acb4', halfplate_dk='#6a6e78', gilt='#d9a23a', gilt_lt='#fff0c0',
                 lamp_coat='#5a3a2a', frost_cloth='#c8d8e8', copper_jack='#4a3a3a', tide_coat='#2a4a5a', ironroot='#5a5a52', felt='#5a4a6a', tomb_plate='#e8dcc0', tomb_trim='#b8903a',
                 hide_grey='#4a4644', hide_dk='#2a2624').items():
    if n not in MATS: mat(n, c)
for n, c, e in (('cinder_glow', '#ff8a3a', '#e8601a'), ('rime_glow', '#d8f0ff', '#96C4FF'), ('volt_glow', '#e8d0ff', '#C77DFF'), ('thrum_glow', '#c8fff0', '#3FE0B0'),
                ('draw_glow', '#c8b8f0', '#8E72C8'), ('dawn_glow', '#fff4d0', '#FFE296'), ('aqua_glow', '#c8e0ff', '#5a8ae0')):
    if n not in MATS: mat(n, c, emit=e)

# ------------------------------------------------------------------ weapons
def w_cinder():   # Cinder Warden's Brand: a charred longsword with a seam of living ember down the fuller
    g = grip(.18, 'leather', pommel='char', pr=.028) + guard(.18, 'char', .095, .022, .032); b, tip = blade(.105, .78, .05, 'char', 'point', 0, .006)
    return g + b + [P(box(.006, .7, .008), 'cinder_glow', (0, .47, 0))], tip
def w_rime():     # Rime Bride's Needle: a long frost-glass estoc on a pale grip
    g = grip(.12, 'grip_pale', pommel='rime_dk', pr=.02) + guard(.07, 'rime_dk', .07, .012, .022); b, tip = blade(.08, .38, .016, 'rime', 'point', 0, .004)
    return g + b + [P(ellipsoid(.018, .018, .018, 3, 6), 'rime_glow', (0, .075, 0))], tip
def w_hook_pike():   # Linesman's Hook-pike: a copper-shod pole with a hook and a spike, Volt rings down the haft
    s = shaft(-1.0, 1.3, 'dark', .018); b, tip = blade(1.33, .24, .05, 'copper', 'leaf', 0, .006)
    hook = [P(seg((0, 1.3, 0), (.11, 1.32, 0), .009), 'copper'), P(seg((.11, 1.32, 0), (.13, 1.2, 0), .009), 'copper')]
    return s + b + hook + [P(prism(6, .024, .024, .025), 'volt_glow', (0, y, 0)) for y in (.2, .6, 1.0)], tip
def w_oar():      # Drowned Mercy's Oar-blade: a sea-iron oar ground into a broad blunt blade
    s = shaft(-.6, .5, 'wood', .02); h = [P(lofts([(.5, -.03, .03, .012, 0), (.6, -.08, .08, .014, 0), (1.05, -.1, .1, .012, 0), (1.15, -.06, .06, .01, 0)]), 'sea_iron')]
    return s + h + [P(prism(6, .026, .026, .04), 'aqua_glow', (0, .48, 0))], (0, 1.15)
def w_clapper():  # Bellwright's Clapper: a bell's iron clapper on a haft, a Thrum stone in its heart
    s = shaft(-.4, .55, 'dark', .02); h = [P(ellipsoid(.1, .13, .1, 5, 10), 'bell', (0, .68, 0)), P(prism(8, .05, .03, .06), 'bell', (0, .53, 0)), P(ellipsoid(.04, .04, .04, 3, 6), 'thrum_glow', (0, .68, .085))]
    return s + h, (0, .81)
def w_listener(): # Last Listener's Staff: a long dark staff ending in an open ring
    s = shaft(-.9, .95, 'void_ash', .018, 8); ring = [P(seg((math.cos(a) * .09, 1.06 + math.sin(a) * .09, 0), (math.cos(a + .52) * .09, 1.06 + math.sin(a + .52) * .09, 0), .012), 'void_ash') for a in np.arange(0, 6.0, .52)]
    return s + ring + [P(ellipsoid(.025, .025, .025, 3, 6), 'draw_glow', (0, 1.06, 0))], (0, 1.15)
def w_shadow():   # The King's Shadow-blade: the King's sword, black steel, dawn-gold guard
    g = grip(.19, 'grip_black', pommel='dawn_gold', pr=.03) + guard(.21, 'dawn_gold', .1, .02, .03); b, tip = blade(.11, .8, .046, 'shadow_steel', 'point', 0, .005)
    return g + b, tip
def w_ysgar():    # Ysgar's Cleaver: a notched black cleaver, honour cords knotted round the grip
    g = grip(.16, 'leather', pommel='ysgar_black') + guard(.11, 'ysgar_black', .085, .02, .03); b, tip = blade(.095, .64, .088, 'ysgar_black', 'cleaver', 0, .007, True)
    cords = [P(prism(6, .02, .02, .012), 'cord_grey', (0, y, 0)) for y in (-.05, -.02, .01, .04)] + [P(seg((0, -.03, 0), (.03, -.16, .01), .006), 'cord_grey'), P(seg((0, .02, 0), (-.02, -.13, 0), .006), 'cord_grey')]
    return g + b + cords, tip
WEAPONS = [('cinder_brand', "Cinder Warden's Brand", 'Slash', .95, w_cinder), ('rime_needle', "Rime Bride's Needle", 'Jab', .48, w_rime),
           ('linesman_hook_pike', "Linesman's Hook-pike", 'Pierce', 2.6, w_hook_pike), ('mercy_oar_blade', "Drowned Mercy's Oar-blade", 'Blunt', 1.75, w_oar),
           ('bell_clapper', "Bellwright's Clapper", 'Blunt', 1.2, w_clapper), ('listener_staff', "Last Listener's Staff", 'Blunt', 2.05, w_listener),
           ('shadow_kings_blade', "The King's Shadow-blade", 'Slash', 1.0, w_shadow), ('ysgar_cleaver', "Ysgar's Cleaver", 'Slash', .85, w_ysgar)]

# ------------------------------------------------------------------ worn armour shells on the 1.75 m player skeleton
J = skeleton(1.75, sh_w=.25, hip_w=.1)
def shell(style, m, m2, glow=None):
    """-> {bone: [parts in world coords]}. style: jack, brig, mail, scale, lamellar, half, gilt, coat, mantle, plate"""
    B = {}
    def add(b, *ps): B.setdefault(b, []).extend(ps)
    ch, sp, hp = J['Chest'], J['Spine'], J['Hips']; mid = (ch + J['Neck']) / 2
    long = style in ('coat', 'mantle'); fat = 1.12 if style in ('jack', 'coat', 'mantle') else 1.06
    add('Chest', P(ellipsoid(.205 * fat, .19, .14 * fat, 5, 10), m, mid + [0, -.01, .005]))
    add('Spine', P(seg(sp + [0, -.02, 0], ch, .18 * fat, .2 * fat, 10, 1, .72), m))
    if style in ('jack', 'coat', 'mantle', 'brig'):   # quilting / panel lines
        for k in range(4): add('Spine', P(box(.345 * fat, .008, .27 * fat), m2, sp + [0, .03 + k * .06, 0]))
    if style == 'brig':
        for x in (-.12, -.04, .04, .12):
            for y in (.05, .12, .19): add('Spine', P(ellipsoid(.008, .008, .006, 2, 4), m2, sp + [x, y, .15]))
    if style in ('mail', 'scale', 'lamellar'):   # the skirt of rings / scales / plates to mid-thigh
        add('Hips', P(seg(hp + [0, .08, 0], hp + [0, -.2, 0], .2, .23, 10, 1, .75), m))
        for k in range(3): add('Spine', P(box(.35, .012, .275), m2, sp + [0, .02 + k * .08, 0]))
    if style in ('half', 'gilt', 'plate'):   # breastplate ridge, faulds, pauldrons
        add('Chest', P(box(.03, .26, .03), m2, mid + [0, -.03, .15]))
        for k in range(3): add('Hips', P(seg(hp + [0, .08 - k * .07, 0], hp + [0, .02 - k * .07, 0], .19 + .01 * k, .2 + .01 * k, 10, 1, .75), m if k % 2 == 0 else m2))
        for s, sx in (('Left', 1), ('Right', -1)):
            add(s + 'UpperArm', P(ellipsoid(.085, .06, .085, 4, 8), m, J[s + 'UpperArm'] + [sx * .02, .03, 0]), P(ellipsoid(.075, .05, .075, 4, 8), m2, J[s + 'UpperArm'] + [sx * .03, -.03, 0]))
    if style == 'lamellar':
        for y in range(5):
            for x in range(-3, 4): add('Spine', P(box(.045, .05, .01), m2, sp + [x * .05, .0 + y * .055, .155 - abs(x) * .012], ry=x * 6))
    if style == 'scale':
        for y in range(5):
            for x in range(-3, 4): add('Spine', P(prism(5, .022, 0, .04), m2, sp + [x * .05 + (y % 2) * .025, .02 + y * .05, .152], rx=-80))
    if long:   # coat or mantle: long skirts and a collar
        add('Hips', P(seg(hp + [0, .1, 0], hp + [0, -.55 if style == 'coat' else -.7, 0], .2, .3, 10, 1, .7), m))
        add('Chest', P(prism(10, .13, .15, .1, 1, .85), m2, J['Neck'] + [0, -.06, -.01]))
        if style == 'mantle':
            add('Chest', P(seg(J['Neck'] + [0, 0, -.12], hp + [0, -.75, -.2], .22, .34, 10, 1, .4), m))
            for s, sx in (('Left', 1), ('Right', -1)): add(s + 'UpperArm', P(ellipsoid(.11, .07, .1, 4, 8), m, J[s + 'UpperArm'] + [sx * .01, .04, 0]))
    if style == 'gilt':
        for s, sx in (('Left', 1), ('Right', -1)): add('Chest', P(seg(mid + [sx * .17, .05, .1], mid + [sx * .05, -.15, .15], .012, .012, 4), m2))
    if glow:   # labyrinth pieces carry their power's mark
        add('Chest', P(prism(4, .025, 0, .05), glow, mid + [0, .02, .15], rx=90), P(prism(4, .025, 0, .05), glow, mid + [0, .02, .15], rx=-90))
    return B

ARMOUR = [   # id, name, style, main, trim, glow, note
    ('padded_jack', 'Padded Jack', 'jack', 'gambeson', 'gambeson_dk', None, 'Quilted cloth.'),
    ('leather_brigandine', 'Leather Brigandine', 'brig', 'brig', 'rivet', None, 'Leather over plates, brass rivets.'),
    ('guard_mail', 'Guard Mail Shirt', 'mail', 'mail', 'mail_dk', None, 'A City Guard mail shirt.'),
    ('scale_hauberk', 'Scale Hauberk', 'scale', 'scale_m', 'mail_dk', None, 'Overlapping scales to mid-thigh.'),
    ('chitin_lamellar', 'Chitin Lamellar', 'lamellar', 'chitin_dk', 'chitin', None, 'Binder chitin laced in rows; it looks like what it was.'),
    ('citadel_half_plate', 'Citadel Half-plate', 'half', 'halfplate', 'halfplate_dk', None, 'Breastplate, faulds and pauldrons.'),
    ('terrace_gilded_plate', 'Terrace Gilded Plate', 'gilt', 'gilt', 'gilt_lt', None, "The only bright armour in the city; nobles' work."),
    ('lampwright_coat', "Lampwright's Coat", 'coat', 'lamp_coat', 'char', 'cinder_glow', 'Pyre labyrinth trial.'),
    ('frostbound_mantle', 'Frostbound Mantle', 'mantle', 'frost_cloth', 'rime_dk', 'rime_glow', 'Hoarfrost labyrinth trial.'),
    ('copper_laced_jack', 'Copper-laced Jack', 'brig', 'copper_jack', 'copper', 'volt_glow', 'Volt labyrinth trial.'),
    ('tidewrack_coat', 'Tidewrack Coat', 'coat', 'tide_coat', 'sea_iron', 'aqua_glow', 'Aqua labyrinth trial.'),
    ('ironroot_ringmail', 'Ironroot Ringmail', 'mail', 'ironroot', 'mail_dk', 'thrum_glow', 'Thrum labyrinth trial.'),
    ('warren_felt', 'Warren Felt', 'jack', 'felt', 'void_ash', 'draw_glow', 'Draw labyrinth trial.'),
    ('tombward_plate', 'Tombward Plate', 'plate', 'tomb_plate', 'tomb_trim', 'dawn_glow', 'Dawnlight labyrinth trial.'),
    ('korrund_mantle', "Korrund's Mantle", 'mantle', 'hide_grey', 'hide_dk', None, 'A stitched cloak of Pack Hunter hide, grey and stinking.'),
]

def build_armour(a):
    id, name, style, m, m2, glow, note = a
    B = shell(style, m, m2, glow); kids = []
    for b, ps in B.items():
        pos = J[b]
        for p in ps:
            p.V = p.V - pos
            if p.I is not None: p.I = p.I - pos
        kids.append(Node('armour_' + b, pos, ps))
    return Node(id, children=kids, extras={'slot': 'body', 'name': name, 'note': note, 'rig': '1.75 m player skeleton; node armour_<Bone> sits on <Bone> (its rest position is the bone rest position)',
                                            'bones': {('armour_' + b): [round(float(x), 4) for x in J[b]] for b in B}})

def main(out):
    os.makedirs(out + '/weapons', exist_ok=True); os.makedirs(out + '/armour', exist_ok=True); man = {'weapons': [], 'armour': []}
    for id, name, fam, L, fn in WEAPONS:
        parts, tip = fn(); root = Node(id, parts=parts, children=[Node('tip', (tip[0], tip[1], 0))], extras={'family': fam, 'length_m': L, 'grip': 'origin'})
        info = write_glb(f'{out}/weapons/{id}.glb', root, MATS); man['weapons'].append(dict(id=id, name=name, family=fam, length_m=L, file=f'weapons/{id}.glb', **info))
    for a in ARMOUR:
        root = build_armour(a); info = write_glb(f'{out}/armour/{a[0]}.glb', root, MATS)
        man['armour'].append(dict(id=a[0], name=a[1], style=a[2], file=f'armour/{a[0]}.glb', note=a[6], **info))
    json.dump(man, open(out + '/loot_manifest.json', 'w'), indent=1)
    return man

if __name__ == '__main__':
    m = main(sys.argv[1]); print(len(m['weapons']), 'weapons', len(m['armour']), 'armour')
