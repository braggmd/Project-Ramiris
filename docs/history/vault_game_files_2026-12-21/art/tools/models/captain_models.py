"""Ramiris Warden captains v1 (DRAFT, art thread, 2026-12-04): Ysgar the First Fang, Hessa the Widow, Korrund the Wall, from
Claude/story/Warden_rivals_v1_OPTION.md (Oriid: Wardens like Halo's Elites, leaders with honour; never flee, turn or surrender).
Each captain is the Warden v2 body (same skeleton, so every Warden clip plays on it) dressed into its own silhouette:
  Ysgar   old grey wolf, scarred pale plate, one ear torn away, grey muzzle; crook-halberd wrapped in honour cloths (one per
          worthy foe) and a belt of knotted honour cords.
  Hessa   lean black she-wolf, plate dulled with goo, a Herald's bone horn on a strap, torn Guardsmen tabards hung as trophies,
          honour cords braided from tabard strips; a long curved war-glaive.
  Korrund broad grey-brown Paviser, heavy riveted plate, a riveted tower shield (honour cords knotted through its rim rivets),
          a broad war-pick, two Hulk chains from the shield hand.
Their anim files hold the six Warden clips under the Warden names (EN_warden_*: a drop-in for cult_warden_anims.glb) plus
their duel clips EN_<captain>_<move>: challenge, spare (the one mercy), and a last stand per captain."""
import math, os, json
import numpy as np
from glb_kit import *
import ramiris_models as RM
from ramiris_models import MATS, mat, add, assemble
import anim_models as AM

H_WARDEN = next(f['H'] for f in RM.FOES if f['id'] == 'cult_warden')
mat('ys_fur', '#8a8a86'); mat('ys_muzzle', '#c4c0b6'); mat('ys_iron', '#6a6c70'); mat('ys_iron_dk', '#46484c'); mat('ys_scar', '#2a2a2c')
mat('honour_cloth_a', '#8a7a5a'); mat('honour_cloth_b', '#5a3a2a'); mat('honour_cloth_c', '#4a4a5a'); mat('honour_cloth_d', '#6a2a24'); mat('honour_cord', '#a89060')
mat('he_fur', '#1c1a1e'); mat('he_iron', '#34322e'); mat('he_iron_dk', '#22201e'); mat('he_goo', '#141016', rim=.4); mat('guard_tabard', '#2a4a7a'); mat('guard_tabard_dk', '#1e3458')
mat('ko_fur', '#5e5244'); mat('ko_iron', '#4a4a48'); mat('ko_iron_dk', '#30302e'); mat('rivet', '#8a8478')

def base():
    J, B = RM.f_warden(H_WARDEN); s = H_WARDEN / 1.75
    # drop the Warden's halberd (right hand) and Hulk chain (left hand); keep the paws
    B['RightHand'] = [p for p in B['RightHand'] if p.mat not in ('halberd_wood', 'steel', 'dark', 'warden_crest')]
    B['LeftHand'] = [p for p in B['LeftHand'] if p.mat != 'chain']
    return J, B, s

def recolour(B, m):
    for ps in B.values():
        for p in ps: p.mat = m.get(p.mat, p.mat)

def cords(B, bone, at, s, n, mats, length=.22, spread=.05, axis='x'):
    """knotted honour cords hanging from a point: a knot bead then a tapered cord, each a little different"""
    for i in range(n):
        o = (i - (n - 1) / 2) * spread * s; q = at + ([o, 0, 0] if axis == 'x' else [0, 0, o])
        L = length * s * (.8 + .4 * ((i * 7) % 5) / 4)
        add(B, bone, P(ellipsoid(.014 * s, .014 * s, .014 * s, 2, 5), 'honour_cord', q),
            P(seg(q, q + [.02 * s * math.sin(i * 1.7), -L, .015 * s * math.cos(i)], .008 * s, .004 * s, 4), mats[i % len(mats)]))

def ysgar():
    J, B, s = base()
    recolour(B, {'warden_fur': 'ys_fur', 'warden_iron': 'ys_iron', 'warden_iron_dk': 'ys_iron_dk'})
    h = J['Head'] + [0, .06 * s, 0]
    # one ear torn away: drop the right ear (the upper prism on the -x side) and leave a ragged stub
    B['Head'] = [p for p in B['Head'] if not (p.mat == 'ys_fur' and p.V.mean(0)[0] < h[0] - .03 * s and p.V.mean(0)[1] > h[1] + .06 * s)]
    add(B, 'Head', P(prism(3, .035 * s, .02 * s, .04 * s), 'ys_fur', h + [-.055 * s, .085 * s, -.02 * s], rz=40), P(box(.03 * s, .01 * s, .02 * s), 'ys_scar', h + [-.06 * s, .1 * s, -.02 * s]))
    # grey muzzle and a scar across the eye
    add(B, 'Head', P(seg(h + [0, -.02 * s, .1 * s], h + [0, -.03 * s, .25 * s], .052 * s, .033 * s, 6), 'ys_muzzle'), P(box(.008 * s, .1 * s, .01 * s), 'ys_scar', h + [.045 * s, .03 * s, .11 * s], rz=20))
    # scratches across the breastplate
    c = (J['Chest'] + J['Neck']) / 2
    for k in range(5): add(B, 'Chest', P(box(.2 * s, .008 * s, .01 * s), 'ys_scar', c + [(-.1 + .05 * k) * s, (-.08 + .04 * k) * s, .19 * s], rz=25 + 15 * k, rx=-8))
    # the crook-halberd, its shaft wrapped in honour cloths, one per worthy foe
    hd = J['RightHand'] + [0, -.05 * s, 0]
    add(B, 'RightHand', P(seg(hd + [0, -.9, 0], hd + [0, 1.5, 0], .024, .024, 6), 'halberd_wood'), P(extrude([(0, 0), (.16, -.07), (.25, .06), (.24, .22), (.15, .34), (0, .28)], .012), 'steel', hd + [.02, 1.12, 0]),
        P(seg(hd + [0, 1.5, 0], hd + [-.12, 1.62, 0], .014, .014, 5), 'dark'), P(seg(hd + [-.12, 1.62, 0], hd + [-.2, 1.5, 0], .014, .01, 5), 'dark'))
    cl = ['honour_cloth_a', 'honour_cloth_b', 'honour_cloth_c', 'honour_cloth_d']
    for i in range(9):
        y = .25 + .085 * i
        add(B, 'RightHand', P(prism(6, .032, .032, .05), cl[i % 4], hd + [0, y, 0], ry=i * 30))
        if i % 3 == 1: add(B, 'RightHand', P(extrude([(0, 0), (.04, 0), (.05, -.22 - .04 * i / 3), (.01, -.2)], .004), cl[(i + 1) % 4], hd + [.03, y, 0], ry=20 * i))
    # belt of knotted honour cords
    hp = J['Hips']; cords(B, 'Hips', hp + [.0, -.03 * s, .2 * s], s, 7, cl + ['honour_cord'], .26, .045)
    return J, B

def hessa():
    J, B, s = base()
    recolour(B, {'warden_fur': 'he_fur', 'warden_iron': 'he_iron', 'warden_iron_dk': 'he_iron_dk', 'warden_crest': 'he_iron_dk'})
    # lean: shave the pauldrons to one plate each (drop the outer two layers)
    for side in ('LeftShoulder', 'RightShoulder'):
        keep, n = [], 0
        for p in B[side]:
            if p.mat in ('he_iron', 'warden_trim') and n < 2 and p.V.shape[0] > 20: n += 1; continue
            keep.append(p)
        B[side] = keep
    c = (J['Chest'] + J['Neck']) / 2; hp = J['Hips']
    # goo runs dulling the plate
    for k, (x, y) in enumerate(((-.12, .08), (.05, .1), (.14, -.02), (-.04, -.06))): add(B, 'Chest', P(seg(c + [x * s, y * s, .19 * s], c + [x * s + .01, (y - .16) * s, .19 * s], .014 * s, .006 * s, 4), 'he_goo'))
    # the Herald's bone horn on a strap across the chest, worn at the left hip
    add(B, 'Chest', P(seg(c + [.2 * s, .14 * s, .12 * s], hp + [-.2 * s, .05 * s, .12 * s], .012 * s, .012 * s, 4), 'harness'))
    horn = [hp + [-.22 * s, .02 * s, .1 * s] + np.array([math.sin(t) * .14, -math.cos(t) * .05 + .04 * t, .02 * t]) * s for t in np.linspace(0, 2.4, 6)]
    for i in range(5): add(B, 'Hips', P(seg(horn[i], horn[i + 1], (.045 - .007 * i) * s, (.04 - .007 * i) * s, 6), 'horn'))
    # torn Guardsmen tabards hung as trophies from the belt and the left pauldron
    for k, x in enumerate((-.16, .02, .17)):
        add(B, 'Hips', P(extrude([(-.07 * s, 0), (.07 * s, 0), (.06 * s, -.34 * s), (.02 * s, -.28 * s), (-.02 * s, -.38 * s), (-.07 * s, -.3 * s)], .006 * s), 'guard_tabard' if k != 1 else 'guard_tabard_dk', hp + [x * s, -.03 * s, -.18 * s], ry=180 - 15 * (k - 1)))
    add(B, 'LeftShoulder', P(extrude([(-.06 * s, 0), (.06 * s, 0), (.05 * s, -.24 * s), (-.05 * s, -.2 * s)], .006 * s), 'guard_tabard', J['LeftUpperArm'] + [.08 * s, .05 * s, 0], ry=90, rz=8))
    # honour cords braided from tabard strips, at the throat
    cords(B, 'Chest', c + [0, .17 * s, .17 * s], s, 5, ['guard_tabard', 'honour_cord', 'guard_tabard_dk'], .16, .035)
    # a long curved war-glaive
    hd = J['RightHand'] + [0, -.05 * s, 0]
    add(B, 'RightHand', P(seg(hd + [0, -.8, 0], hd + [0, 1.2, 0], .02, .02, 6), 'halberd_wood'),
        P(extrude([(0, 0), (.05, .1), (.09, .3), (.08, .55), (.02, .72), (-.02, .5), (-.03, .2)], .01), 'steel', hd + [.0, 1.15, 0]))
    return J, B

def korrund():
    J, B, s = base()
    recolour(B, {'warden_fur': 'ko_fur', 'warden_iron': 'ko_iron', 'warden_iron_dk': 'ko_iron_dk'})
    c = (J['Chest'] + J['Neck']) / 2; hp = J['Hips']
    # broad: an extra wide plate over the chest and a gorget, heavier pauldron slabs, rivets
    add(B, 'Chest', P(box(.56 * s, .34 * s, .12 * s), 'ko_iron', c + [0, 0, .15 * s], rx=-6), P(box(.36 * s, .1 * s, .3 * s), 'ko_iron_dk', c + [0, .18 * s, 0]))
    for x in (-.24, -.12, 0, .12, .24):
        for y in (-.12, .12): add(B, 'Chest', P(ellipsoid(.014 * s, .014 * s, .01 * s, 2, 5), 'rivet', c + [x * s, y * s, .215 * s]))
    for side, sx in (('Left', 1), ('Right', -1)):
        add(B, side + 'Shoulder', P(box(.24 * s, .07 * s, .26 * s), 'ko_iron', J[side + 'UpperArm'] + [sx * .04 * s, .1 * s, 0], rz=-sx * 18))
    # the riveted tower shield on the left arm, honour cords knotted through its rim rivets
    la = (J['LeftLowerArm'] + J['LeftHand']) / 2 + [.1 * s, 0, .14 * s]   # strapped to the forearm, face forward (+Z)
    add(B, 'LeftLowerArm', P(box(.62 * s, 1.25 * s, .08 * s), 'ko_iron_dk', la + [0, -.25 * s, 0]), P(box(.05 * s, 1.27 * s, .09 * s), 'ko_iron', la + [.31 * s, -.25 * s, 0]), P(box(.05 * s, 1.27 * s, .09 * s), 'ko_iron', la + [-.31 * s, -.25 * s, 0]),
        P(box(.64 * s, .05 * s, .1 * s), 'ko_iron', la + [0, -.88 * s, 0]), P(box(.64 * s, .05 * s, .1 * s), 'ko_iron', la + [0, .38 * s, 0]), P(box(.62 * s, .05 * s, .1 * s), 'ko_iron', la + [0, -.25 * s, 0]), P(box(.05 * s, 1.2 * s, .1 * s), 'ko_iron', la + [0, -.25 * s, 0]))
    for y in np.linspace(-.82, .32, 7):
        for x in (-.28, .28): add(B, 'LeftLowerArm', P(ellipsoid(.018 * s, .018 * s, .018 * s, 2, 5), 'rivet', la + [x * s, y * s, .05 * s]))
    for i, y in enumerate((.28, .0, -.3)): cords(B, 'LeftLowerArm', la + [.31 * s, y * s, .06 * s], s, 2, ['honour_cord', 'honour_cloth_b'], .18, .03, axis='z')
    # two Hulk chains from the shield hand
    lh = J['LeftHand'] + [0, -.08 * s, 0]
    for k in (0, 1):
        for i in range(7): add(B, 'LeftHand', P(prism(4, .032, .032, .016), 'chain', lh + [.03 * i + .05 * k, -.05 * i, (.06 + .02 * k) * i - .08 * k], rx=90 if i % 2 else 0))
    # a broad war-pick in the right hand
    hd = J['RightHand'] + [0, -.05 * s, 0]
    add(B, 'RightHand', P(seg(hd + [0, -.3, 0], hd + [0, .9, 0], .026, .026, 6), 'halberd_wood'), P(box(.1, .14, .12), 'ko_iron_dk', hd + [0, .86, 0]),
        P(prism(4, .06, 0, .38), 'steel', hd + [0, .93, .04], rx=90), P(box(.08, .1, .16), 'steel', hd + [0, .88, -.12]))
    # thicker greaves
    for side in ('Left', 'Right'): add(B, side + 'LowerLeg', P(box(.15 * s, .34 * s, .1 * s), 'ko_iron', (J[side + 'LowerLeg'] + J[side + 'Foot']) / 2 + [0, .04 * s, .07 * s]))
    return J, B

CAPTAINS = [('captain_ysgar', 'Ysgar, the First Fang', ysgar, 'Old grey wolf in scarred pale plate, one ear torn away, grey muzzle; crook-halberd wrapped in honour cloths (one per worthy foe); a belt of knotted honour cords.'),
            ('captain_hessa', 'Hessa, the Widow', hessa, 'Lean black she-wolf in goo-dulled plate with shaved pauldrons; a Herald\'s bone horn at the hip; torn Guardsmen tabards as trophies; honour cords braided from tabard strips; a long curved war-glaive.'),
            ('captain_korrund', 'Korrund, the Wall', korrund, 'Broad grey-brown Paviser in heavy riveted plate; a riveted tower shield with honour cords knotted through its rim; a broad war-pick; two Hulk chains.')]

# ------------------------------------------------------------------ clips
EXTRA = {   # solve_foe angles plus left-arm overrides (larm, lfore) for the duel moves
    'challenge': dict(lean=-.12, arm=1.45, fore=.1, legs=.25, crouch=.04, head=-.1, larm=-.2, lfore=.3),     # weapon levelled at the player: "Look at me"
    'spare': dict(lean=.25, arm=.25, fore=.1, legs=.15, crouch=.06, head=.45, larm=.1, lfore=.1),           # blade lowered over the downed player: one mercy
    'ysgar_last': dict(lean=.2, arm=.2, fore=.2, legs=.5, crouch=.42, head=-.15, larm=1.2, lfore=.2),       # down on one knee, head up, the cloth held out
    'hessa_horn': dict(lean=-.18, arm=.3, fore=.2, legs=.2, crouch=.04, head=-.35, larm=2.3, lfore=2.2),    # the horn raised to the muzzle
    'hessa_drop': dict(lean=-.05, arm=1.1, fore=.2, legs=.3, crouch=.08, head=0, larm=.5, lfore=.0),        # drops the horn, blade up: alone now
    'ysgar_hook_wind': dict(lean=-.15, arm=-.7, fore=.3, legs=.35, crouch=.12, head=-.1, larm=-.5, lfore=.6),  # crook drawn back low, weight on the back foot
    'ysgar_hook_sweep': dict(lean=.38, arm=.95, fore=.55, legs=.55, crouch=.24, head=-.2, larm=.9, lfore=.4),  # low sweep at the ankles, both hands on the haft
    'ysgar_hook_pull': dict(lean=-.2, arm=.35, fore=1.3, legs=.4, crouch=.14, head=-.1, larm=.4, lfore=1.2),  # the crook hauled back in: whatever it caught comes with it
    'korrund_brace': dict(lean=.3, arm=-.6, fore=-.4, legs=.6, crouch=.22, head=.1, larm=.25, lfore=.05),   # shield planted, shoulder in
}
def solve_cap(rig, P, _=1):
    L, hips, root = AM.solve_foe(rig, P)
    if 'larm' in P: L['LeftUpperArm'] = AM.Rx(-math.degrees(P['larm']))
    if 'lfore' in P: L['LeftLowerArm'] = AM.Rx(-math.degrees(P['lfore']))
    return L, hips, root

def captain_clips(cid):
    short = cid.split('_')[1]
    _, std = AM.foe_clips('warden')             # the six Warden clips, same names: a drop-in for cult_warden_anims.glb
    out = [dict(c, meta=dict(c['meta'], model=cid)) for c in std]
    idle = AM.foe_pose('warden', 'idle')
    def C(move, keys, events, loop=False, note=''):
        nm = f'EN_{cid}_{move}'; T = keys[-1][0]
        out.append(dict(name=nm, keys=keys, scale=1, meta=dict(clip=nm, family=cid, model=cid, state=move, seconds=round(T, 4), frames=round(T * 60), fps=60,
                                                               events=[[e, round(t, 4)] for e, t in events], loop=loop, note=note)))
    X = lambda k: dict(idle, **EXTRA[k])
    C('challenge', [(0, idle), (.45, X('challenge')), (1.8, X('challenge')), (2.3, idle)], [('challenge_called', .45), ('pack_stand_off', .9)], note='Levels the weapon at the player and calls the challenge. The pack stands off on pack_stand_off.')
    C('spare', [(0, idle), (.5, X('spare')), (2.4, X('spare')), (3.0, idle)], [('mercy', .5), ('turn_away', 2.4)], note='The Law\'s one mercy: weapon lowered over the beaten player, head bowed, then it turns away.')
    if short == 'ysgar':
        C('last_stand', [(0, idle), (.6, dict(X('ysgar_last'), larm=.4)), (1.4, X('ysgar_last')), (4.0, X('ysgar_last'))], [('knee_down', .6), ('cloth_out', 1.4)], note='"Tell your King a wolf fell standing." Down on one knee, never further; holds out a strip of cloth (warden.ysgar.worthy). Holds on the last frame.')
        C('hook', [(0, idle), (.45, X('ysgar_hook_wind')), (.7, X('ysgar_hook_sweep')), (1.05, X('ysgar_hook_pull')), (1.5, idle)], [('hook_wind', .2), ('hook_sweep', .62), ('hook_pull', 1.05)],
          note='The crook sweep: draws the crook-halberd back low, sweeps it at the ankles (hit on hook_sweep) and hauls it back in (a caught player is pulled in on hook_pull).')
    if short == 'hessa':
        C('horn', [(0, idle), (.4, X('hessa_horn')), (1.6, X('hessa_horn')), (2.0, idle)], [('horn_up', .4), ('horn_call', .55)], note='Blows the Herald\'s horn: a pack wave comes on horn_call.')
        C('drop_horn', [(0, X('hessa_horn')), (.3, X('hessa_drop')), (1.2, idle)], [('horn_dropped', .3)], note='Drops the horn and fights alone (her last duel\'s final wave).')
        C('last_stand', [(0, idle), (.5, dict(idle, lean=.3, crouch=.3, head=-.2)), (3.0, dict(idle, lean=.32, crouch=.32, head=-.2))], [('knee_down', .5)], note='"As I said. Your kind." Sinks but holds her head up. Holds on the last frame.')
    if short == 'korrund':
        C('brace', [(0, idle), (.35, X('korrund_brace')), (2.0, X('korrund_brace')), (2.4, idle)], [('braced', .35), ('unbrace', 2.0)], loop=False, note='Plants the tower shield and leans in: frontal hits glance off while braced.')
        C('last_stand', [(0, X('korrund_brace')), (.6, dict(X('korrund_brace'), crouch=.4, lean=.45)), (3.0, dict(X('korrund_brace'), crouch=.42, lean=.48))], [('knee_down', .6)], note='"Something... got through." Dies braced behind the shield. Holds on the last frame.')
    return out

def main(out):
    os.makedirs(out + '/anim', exist_ok=True); os.makedirs(out + '/foes', exist_ok=True); mp = out + '/anim/clips.json'
    man = json.load(open(mp)); rows = []
    for cid, name, fn, note in CAPTAINS:
        J, B = fn(); root = assemble(cid, J, B, {'height_m': H_WARDEN, 'rig': 'SkeletonProfileHumanoid names', 'captain': name, 'note': note})
        info = write_glb(f'{out}/foes/{cid}.glb', root, MATS)
        clips = captain_clips(cid); rig = AM.Rig(J); root.name = f'{cid}_anims'
        ainfo = write_glb(f'{out}/anim/{cid}_anims.glb', root, MATS, animations=AM.bake(rig, clips, solve_cap))
        man['foes'][cid] = dict(file=f'anim/{cid}_anims.glb', rig=f'foes/{cid}.glb', **ainfo, name=name, note=note + ' Holds the six EN_warden_* clips (drop-in for cult_warden_anims.glb) plus its duel clips.', clips=[c['meta'] for c in clips])
        rows.append(dict(id=cid, name=name, height_m=H_WARDEN, file=f'foes/{cid}.glb', bones=RM.BONES, note=note, **info))
    json.dump(man, open(mp, 'w'), indent=1)
    return rows

if __name__ == '__main__':
    import sys
    for r in main(sys.argv[1]): print(r['id'], r['tris'])
