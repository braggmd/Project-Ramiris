"""Cutscene staging props (DRAFT, art thread, 2026-12-04): pieces the staged cutscenes needed that no kit had.
* RG_crowns_observatory: the Aetherium Observatory, small on the Crowns' western ridge (cs_1_awakening shot 4). A crag of
  Crowns limestone, a squat drum tower with a copper dome split by an open slit, a brass glass pointing at the sky.
* DN_king_flame: the First King's hand holding a flame (cs_1_awakening shot 3, Oriid 12/02: the hand is the only part of
  him shown). A forearm out of a dark sleeve, the hand cupped round a flame that lights itself (emissive), pointing west.
* CE_crescent_pin: Saiya's crescent pin left on the top step (cs_end_saiya shot 4).
Toon bands, no outlines; a static mesh each."""
import math
import numpy as np
from glb_kit import *
from level_models import M, bx, cyl, rock, piece
from region_models import blob, cone, NOTE

lime, limeD, limeL = M('#bab4a2'), M('#948e7e'), M('#d4cebc')
copper, copperD, brass, slit = M('#4e8a7a'), M('#3a6a5e'), M('#c8a050'), M('#1a1820')
win = M('#ffd890', emit='#ffb050')

@piece('RG_crowns_observatory', 'region_crowns', '16 x 22 crag + tower', ['static'], 'The Aetherium Observatory on its ridge: limestone crag, drum tower, copper dome with an open slit and a brass glass. Lit windows.' + NOTE)
def _():
    ps = [rock(7, limeD, 0, 0, 0, 901, 1.0), rock(5, lime, 2.5, 3, 1.5, 902, .9), rock(4, limeL, -2.5, 5, -1, 903, .8)]
    ps += [cyl(3.2, 7, lime, 0, 8, 0, n=12), bx(6.8, .4, 6.8, limeD, 0, 8), cyl(3.5, .5, limeD, 0, 15, 0, n=12)]
    ps += [P(ellipsoid(3.3, 2.8, 3.3, 5, 12), copper, (0, 15.4, 0)), bx(.8, 3, .3, slit, 0, 15.9, 3.05, rx=-28)]
    ps += [P(seg((0, 16.4, 1.4), (0, 19.2, 3.6), .35, .28, 8), brass)]
    ps += [bx(.5, .9, .1, win, math.sin(a) * 3.21, 10.5 + (k % 2) * 2.2, math.cos(a) * 3.21, ry=math.degrees(a)) for k, a in enumerate(np.linspace(0, 2 * math.pi, 7)[:-1])]
    return ps, []

@piece('DN_king_flame', 'dawn', '0.5 x 0.9', ['burning'], 'The First King\'s hand holding a flame, pointing west: a forearm from a dark sleeve, the flame lights itself.')
def _():
    skin, sleeve = M('#c89a78'), M('#2a2230')
    core, outer = M('#fff0b0', emit='#ffd070'), M('#ff9a40', emit='#ff6a20')
    ps = [P(seg((-.45, -.05, 0), (-.12, 0, 0), .09, .08, 8), sleeve), P(seg((-.14, 0, 0), (.02, .02, 0), .06, .055, 8), skin)]
    ps += [P(ellipsoid(.08, .05, .07, 3, 6), skin, (.06, .03, 0))]
    ps += [P(seg((.04 + .02 * i, .05, -.05 + .033 * i), (.12 + .02 * i, .11, -.05 + .033 * i), .016, .012, 5), skin) for i in range(4)]
    ps += [P(prism(6, .07, 0, .32), outer, (.1, .1, 0)), P(prism(6, .04, 0, .22), core, (.1, .11, 0)), P(prism(5, .03, 0, .16), outer, (.05, .1, .03), rz=12)]
    return ps, []

@piece('CE_crescent_pin', 'celestial', '0.06 across', ['warm'], 'Saiya\'s crescent pin on the top step, still warm: a silver crescent with a faint glow.')
def _():
    sil = M('#d8d8e8', emit='#8a8ab8')
    return [P(seg((math.cos(a) * .03, .005, math.sin(a) * .03), (math.cos(b) * .03, .005, math.sin(b) * .03), .006, .006, 4), sil)
            for a, b in zip(np.linspace(.6, 5.6, 9)[:-1], np.linspace(.6, 5.6, 9)[1:])], []

# ---- the planet view's ending changes (same frame as CE_planet_view: place them on top of it, same at/yaw/scale).
# Each hides under a child 'whole', so a staging file sets them 'gone' and a beat shows them ('idle') on the ending's shot.
def _pv(parts): return [], [Node('whole', parts=parts)]
@piece('CE_pv_green_wide', 'celestial', 'overlay on the planet view', ['gone', 'idle'], 'Ending overlay: the green haven a little wider than it was, the grey edge pushed back (Ascension, the Final King).')
def _(): return _pv([P(prism(20, 5.4, 5.4, .1), M('#9a9a9e'), (5, 33, .55), rx=90), P(prism(20, 4.7, 4.7, .12), M('#4e9a54'), (5, 33, .6), rx=90),
                     P(prism(14, 3.0, 3.0, .14), M('#5eaa5e'), (8.5, 30.5, .62), rx=90), P(prism(8, .8, .8, .16), M('#3a6a9a'), (4.2, 33.4, .66), rx=90)])
@piece('CE_pv_seam_white', 'celestial', 'overlay on the planet view', ['gone', 'idle'], 'Ending overlay: a fine white line closed across the planet\'s sky (the Watch, the Parting).')
def _(): return _pv([bx(56, .35, .1, M('#ffffff', emit='#e8e8ff'), 0, 37.8, .6, rz=-8)])
@piece('CE_pv_seam_grey', 'celestial', 'overlay on the planet view', ['gone', 'idle'], 'Ending overlay: a grey seam, neither black nor white (Redemption).')
def _(): return _pv([bx(56, .5, .1, M('#8a8a90'), 0, 37.8, .6, rz=-8)])
@piece('CE_pv_dark', 'celestial', 'overlay on the planet view', ['gone', 'idle'], 'Ending overlay: the green gone dark from the edge in, the Ring\'s lamps out (Damnation, the Unmaking).')
def _(): return _pv([P(prism(20, 3.6, 3.6, .1), M('#1a161e'), (5, 33, .6), rx=90), P(prism(12, 1.0, 1.0, .12), M('#2a3a2c'), (5.6, 32.6, .65), rx=90)])
@piece('CE_pv_tear', 'celestial', 'overlay on the planet view', ['gone', 'idle'], 'Ending overlay: a long tear in the planet\'s sky, white ringed in violet, and a new scar on the Reach (Saiya\'s Ascension).')
def _(): return _pv([P(prism(7, 1.4, 1.4, .1, sx=12, sz=1), M('#6a4a9a', emit='#4a2a7a'), (-6, 44, .58), rx=90, rz=12), P(prism(7, .8, .8, .12, sx=12, sz=1), M('#ffffff', emit='#f0e8ff'), (-6, 44, .62), rx=90, rz=12),
                     bx(5, .4, .1, M('#4a3a5a'), 8.6, 30, .64, rz=35)])

if __name__ == '__main__':
    import sys, os
    from level_models import PIECES
    from ramiris_models import MATS
    out = sys.argv[1]; os.makedirs(out, exist_ok=True)
    for p in PIECES:
        if p['id'] in ('RG_crowns_observatory', 'DN_king_flame', 'CE_crescent_pin') or p['id'].startswith('CE_pv_'):
            parts, kids = p['fn']()
            root = Node(p['id'], parts=parts, children=kids, extras={'kit': p['kit'], 'size_m': p['size'], 'states': p['states']})
            print(p['id'], write_glb(f"{out}/{p['id']}.glb", root, MATS))
