#!/usr/bin/env python3
"""Ramiris VFX build spec v1 (DRAFT, art thread). Writes Claude/art/data/vfx_spec_v1.json and the tables
in Claude/art/VFX_build_spec_v1_OPTION.md. Run from this folder: python3 vfx_spec.py
Row fields: id, name, shader (add|mix|shadow), ramp (core, mid, edge hex), life s, amount, inst (max live per view),
size m (min, max), shape (mask texture), emit, motion, light, note.
Light: None, or (colour, energy, range m, flicker) and counts against the per-view light caps."""
import json, os

PW = {  # palette (Combat HUD Kit / Power Arts Kit)
 'pyre': ('#ffd27a', '#FF7A2E', '#E0442A'), 'hoar': ('#EAF4FF', '#96C4FF', '#5a8ac0'), 'volt': ('#F2E6FF', '#C77DFF', '#7a3ab0'),
 'aqua': ('#b8e4f0', '#6ac0d8', '#245CDC'), 'thrum': ('#b8ffe8', '#3FE0B0', '#1e8a6a'), 'draw': ('#6B4FA8', '#2A1A4A', '#140e1c'),
 'dawn': ('#fff6d8', '#FFE296', '#d8a840'), 'shadow': ('#050307', '#0a0610', '#8a5ad0'),
}
G = {  # matter
 'smoke': ('#8a8480', '#6a6460', '#4a4440'), 'ash': ('#5a524c', '#3a3430', '#2a2420'), 'steam': ('#ffffff', '#e8eef4', '#c8d4e0'),
 'dust': ('#c8b8a0', '#a89a84', '#7a6e60'), 'stone': ('#b0a898', '#807868', '#5a5448'), 'wood': ('#a8865e', '#7a5a3a', '#4a3420'),
 'sludge': ('#2e3a22', '#151a12', '#0a0c08'), 'water': ('#d8ecf8', '#6ac0d8', '#245CDC'), 'glass': ('#ffffff', '#d8ecf0', '#9ab8c8'),
 'metal': ('#fff2c8', '#ffd27a', '#c88a3a'), 'cloth': ('#d8ccb4', '#a89a84', '#6a5e50'), 'snow': ('#ffffff', '#eaf4ff', '#c8d8ea'),
 'cream': ('#fff8e8', '#ffe8b0', '#e8c070'), 'crimson': ('#ff6070', '#b0182c', '#5a0a14'), 'gold': ('#fff0b0', '#e8b850', '#a87a20'),
}
L = lambda col, e, r, f='none': {'color': col, 'energy': e, 'range': r, 'flicker': f}
def R(i, n, sh, ramp, life, amt, inst, size, shape, emit, motion, light=None, note=''):
    return dict(id=i, name=n, shader=sh, ramp=list(ramp), life=life, amount=amt, inst=inst, size=list(size), shape=shape, emit=emit, motion=motion, light=light, note=note)

GROUPS = []
def group(gid, title, intro, rows): GROUPS.append(dict(id=gid, title=title, intro=intro, rows=rows))

group('world', 'Element effects in the world', 'Fire, ice, charge, water and the rest on buildings, ground and props (Open World Element Pieces).', [
 R('fx_fire_s', 'Fire, small (a crate, a torch, grass tuft)', 'add', PW['pyre'], 0.7, 24, 12, (0.15, 0.35), 'tongue', 'sphere r0.2', 'up 1.2 m/s, gravity -0.5, turbulence 0.4', L('#ff9a40', 1.2, 4, 'fire'), 'Lights only for the nearest 6 fires in view (elements cap)'),
 R('fx_fire_m', 'Fire, medium (a cart, an awning, a tent)', 'add', PW['pyre'], 0.9, 60, 6, (0.3, 0.7), 'tongue', 'box 1.5x0.5x1.5', 'up 1.6 m/s, turbulence 0.6', L('#ff9a40', 2.0, 7, 'fire')),
 R('fx_fire_l', 'Fire, building (a hut, a stockade, a crane)', 'add', PW['pyre'], 1.2, 140, 3, (0.5, 1.4), 'tongue', 'mesh surface of the piece', 'up 2.2 m/s, turbulence 0.8', L('#ff8a2e', 3.5, 12, 'fire'), 'One light per building, not per emitter'),
 R('fx_embers', 'Embers (rides on every fire)', 'add', ('#fff0b0', '#ffd27a', '#ff6a2a'), 2.2, 30, 12, (0.02, 0.05), 'dot', 'from the fire emitter', 'up 1.5 m/s, wander, wind'),
 R('fx_smoke_fire', 'Smoke over a fire', 'mix', G['smoke'], 4.0, 24, 10, (0.8, 2.5), 'puff', 'above the fire, r0.5', 'up 0.8 m/s, grows x3, wind', None, 'Edge band at alpha 0.35; core 0.6'),
 R('fx_ash_fall', 'Ash and char (a burnt piece, 20 s)', 'mix', G['ash'], 3.0, 16, 6, (0.03, 0.08), 'flake', 'box over the piece', 'fall 0.3 m/s, flutter'),
 R('fx_frost_rim', 'Frost rim (a frozen surface)', 'add', PW['hoar'], 1.5, 12, 10, (0.04, 0.1), 'star', 'mesh edges', 'still, twinkle (alpha pulse 2 Hz)', None, 'The frost itself is a decal; particles only glint'),
 R('fx_ice_shatter', 'Ice shatter (ice block, frozen water, frozen foe)', 'mix', G['glass'], 0.9, 40, 4, (0.05, 0.25), 'shard', 'mesh volume', 'burst 4 m/s, gravity -9.8, spin', None, 'Shards bounce once; 8 mesh chunks stay 6 s'),
 R('fx_steam', 'Steam (fire meets water or ice)', 'mix', G['steam'], 2.0, 36, 6, (0.4, 1.6), 'puff', 'surface patch 2x2', 'up 1.4 m/s, grows x2.5', None, 'Blocks sight like smoke for 3 s'),
 R('fx_live_water', 'Live water (Volt through a pool)', 'add', PW['volt'], 0.12, 20, 4, (0.3, 1.2), 'streak', 'the pool surface', 'arc to a random point 0.5-2 m', L('#C77DFF', 2.5, 6, 'strobe'), 'Re-emits every 0.15 s while live; strobe light 1 per pool'),
 R('fx_volt_arc', 'Volt arc (metal fence, chain, rail)', 'add', PW['volt'], 0.1, 10, 6, (0.05, 0.1), 'streak', 'along the metal path', 'ribbon jitter 0.1 m', None, 'Use a ribbon (TRAIL) not quads'),
 R('fx_crystal_charge', 'Crystal charging', 'add', PW['volt'], 0.8, 14, 4, (0.04, 0.1), 'dot', 'sphere r1.0, inward', 'to the crystal 1.2 m/s', L('#C77DFF', 1.0, 4)),
 R('fx_crystal_blow', 'Crystal blows', 'add', PW['volt'], 0.5, 80, 2, (0.05, 0.3), 'shard', 'point', 'burst 8 m/s, drag 2', L('#F2E6FF', 6.0, 10, 'flash 0.15 s'), 'Plus a 6 m shockwave ring (fx_ring)'),
 R('fx_sludge_burn', 'Sludge burning', 'add', ('#ffb050', '#c8401e', '#3a1a10'), 1.0, 30, 4, (0.2, 0.6), 'tongue', 'the sludge patch', 'up 0.8 m/s, low', L('#c8401e', 1.0, 4, 'fire'), 'Black smoke: fx_smoke_fire with G.ash ramp'),
 R('fx_rain', 'Rain (screen-space, follows the camera)', 'mix', ('#d8e4f0', '#a8c0d8', '#6a8aa8'), 0.6, 1200, 1, (0.01, 0.4), 'streak', 'box 30x10x30 over the camera', 'fall 14 m/s, wind slant', None, 'Stretch to velocity; splashes are a second 200-count system on the ground'),
 R('fx_snow', 'Snow', 'mix', G['snow'], 6.0, 800, 1, (0.02, 0.05), 'dot', 'box 30x10x30 over the camera', 'fall 0.8 m/s, sway'),
 R('fx_thrum_ring', 'Sound rings (Thrum, chimes, bells)', 'add', PW['thrum'], 0.6, 3, 6, (0.5, 6.0), 'ring', 'point', 'grow to size, no move', None, 'Three rings 0.1 s apart'),
 R('fx_draw_pull', 'Draw pull streaks', 'shadow', PW['draw'] + (), 0.5, 24, 4, (0.05, 0.6), 'streak', 'sphere r3, aimed inward', 'to the well 6 m/s', None, 'Violet chevrons on the floor are a decal'),
 R('fx_dawn_mote', 'Dawnlight motes (shafts, lit pools)', 'add', PW['dawn'], 3.0, 20, 6, (0.02, 0.05), 'dot', 'cylinder r1 h6 (the shaft)', 'drift down 0.2 m/s'),
])

group('status', 'Statuses on a body', 'Small loops that ride a skeleton or the root. Status icons on the HUD are separate (Combat HUD Kit).', [
 R('st_wet', 'Wet', 'mix', G['water'], 0.6, 6, 16, (0.03, 0.05), 'drop', 'hands and hem', 'fall, gravity -9.8', None, 'Plus a wet-shine material overlay (+0.3 specular, darker albedo)'),
 R('st_burning', 'Burning', 'add', PW['pyre'], 0.5, 18, 8, (0.1, 0.25), 'tongue', 'shoulders and back', 'up 1.4 m/s', L('#ff9a40', 0.8, 3, 'fire'), 'Counts toward the 6 fire lights; smoke trail 8 particles'),
 R('st_chilled', 'Chilled', 'mix', G['steam'], 1.2, 4, 16, (0.1, 0.2), 'puff', 'mouth', 'breath puff every 1.2 s', None, 'Frost rim overlay on the mesh edges'),
 R('st_frozen', 'Frozen', 'add', PW['hoar'], 1.0, 8, 8, (0.04, 0.08), 'star', 'mesh surface', 'still, twinkle', None, 'Ice shell is a mesh (body hull x1.06) in hoar ramp; shatter uses fx_ice_shatter'),
 R('st_charged', 'Charged (stacks 1-3)', 'add', PW['volt'], 0.2, 4, 12, (0.05, 0.15), 'streak', 'mesh surface', 'arc crawl', None, 'Amount = 4 x stacks'),
 R('st_stunned', 'Stunned', 'add', PW['volt'], 0.15, 6, 8, (0.1, 0.3), 'streak', 'whole body', 'arc crawl, faster'),
 R('st_dazzled', 'Dazzled', 'add', PW['dawn'], 0.8, 6, 8, (0.05, 0.12), 'star', 'ring round the head r0.3', 'orbit 2 rad/s'),
 R('st_rattled', 'Rattled', 'add', PW['thrum'], 0.5, 2, 8, (0.3, 0.8), 'ring', 'head', 'grow, every 0.6 s'),
 R('st_sludged', 'Sludged', 'mix', G['sludge'], 0.8, 8, 12, (0.04, 0.08), 'drop', 'arms and hem', 'fall slow, stretch'),
 R('st_calcified', 'Calcified', 'mix', G['dust'], 1.0, 6, 6, (0.03, 0.06), 'dot', 'legs', 'fall', None, 'Body material blends to white stone'),
 R('st_gripped', 'Gripped (Draw)', 'shadow', PW['draw'], 0.4, 10, 6, (0.02, 0.4), 'streak', 'body to the caster', 'ribbon threads'),
 R('st_revealed', 'Revealed', 'add', PW['dawn'], 1.0, 4, 8, (0.1, 0.2), 'star', 'outline', 'still', None, 'Gold rim on the mesh outline, no outline pass: fresnel band only'),
 R('st_shrouded', 'Shrouded (Shadow mark)', 'shadow', PW['shadow'], 1.0, 10, 8, (0.1, 0.4), 'wisp', 'hands and feet', 'hang, drift down'),
])

ARTS = [('pyre', 'Flame arc'), ('hoar', 'Shatter slam'), ('volt', 'Lightning lunge'), ('aqua', 'Undertow'), ('thrum', 'Ringing blow'), ('draw', 'Reeling hook'), ('dawn', 'Dawn cut')]
group('weave', 'Weave arts (the woven swing)', 'Each art rides the weapon trail of the swing it replaces, then adds one burst at the contact point. Power colour shows only on the art itself.', [
 R('wv_' + p, n, 'shadow' if p == 'draw' else 'add', PW[p], 0.35, 50, 2, (0.1, 0.6), {'pyre': 'tongue', 'hoar': 'shard', 'volt': 'streak', 'aqua': 'puff', 'thrum': 'ring', 'draw': 'streak', 'dawn': 'streak'}[p],
   'the weapon trail ribbon + contact point', {'pyre': 'fan 120 deg, 3 m/s', 'hoar': 'burst down into the floor, shards up', 'volt': 'line 4 m ahead, jitter', 'aqua': 'swirl round the foe, pull in', 'thrum': '3 rings, 0.08 s apart', 'draw': 'hook back to the player', 'dawn': 'thin bright arc, long trail'}[p],
   L(PW[p][1], 2.5, 6, 'flash 0.2 s') if p in ('pyre', 'volt', 'dawn') else None, 'Trail ribbon: 0.25 s, width 0.15 m, same ramp') for p, n in ARTS])

group('cast', 'Casts', 'Per power: the cast circle at the hand, then the light and heavy shots. Dual Cast uses both hands\' circles; Twin-Cast fuses them.', [
 R('cs_circle', 'Cast circle at the hand (any power)', 'add', ('#ffffff', '#ffe8b0', '#c8a056'), 0.0, 1, 2, (0.35, 0.6), 'circle', 'a quad at the palm, faces the aim', 'spin 1.5 rad/s, scale with charge', None, 'Mesh decal, not particles. Ramp is swapped to the power. Under the 40% notch: mid band only'),
 R('cs_charge', 'Charge glow (held)', 'add', ('#ffffff', '#ffe8b0', '#c8a056'), 0.4, 10, 2, (0.03, 0.08), 'dot', 'sphere r0.4, inward', 'to the hand', L('#ffe8b0', 0.6, 3), 'Power ramp; the light is the hand light, one per hand'),
 R('cs_pyre_spl', 'Pyre SPL: fireball', 'add', PW['pyre'], 0.25, 30, 6, (0.15, 0.4), 'tongue', 'trail behind the projectile', 'trail', L('#ff8a2e', 1.5, 5, 'fire'), 'Impact: fx_fire_s + 20 embers'),
 R('cs_pyre_sph', 'Pyre SPH: flame beam (5 s)', 'add', PW['pyre'], 0.4, 160, 2, (0.2, 0.9), 'tongue', 'cone 12 deg', 'out 14 m/s', L('#ff8a2e', 3.0, 8, 'fire')),
 R('cs_pyre_dph', 'Pyre DPH: mininuke (12 m)', 'add', PW['pyre'], 1.6, 400, 1, (0.5, 3.0), 'puff', 'sphere, burst', 'out then pulled back at 0.8 s', L('#ffd27a', 12.0, 16, 'flash'), 'Boss-arena budget only; smoke 60'),
 R('cs_pyre_tc', 'Pyre Twin-Cast light: Dragon\'s Breath (12 m cone)', 'add', PW['pyre'], 0.5, 220, 1, (0.3, 1.2), 'tongue', 'cone 25 deg from both hands, joined at 1.5 m', 'out 16 m/s', L('#ff8a2e', 4.0, 10, 'fire')),
 R('cs_hoar_spl', 'Hoarfrost SPL: ice shard', 'add', PW['hoar'], 0.3, 16, 6, (0.04, 0.1), 'star', 'trail', 'trail', None, 'Projectile is a mesh shard; splash at high charge: 12 shards'),
 R('cs_hoar_sph', 'Hoarfrost SPH: frost thrower', 'mix', G['snow'], 0.6, 120, 2, (0.2, 0.8), 'puff', 'cone 14 deg', 'out 9 m/s, drag 1.5'),
 R('cs_hoar_dph', 'Hoarfrost DPH: frost mist (6.5 m)', 'mix', G['steam'], 3.0, 90, 1, (1.0, 3.0), 'puff', 'sphere r3.2', 'slow churn', None, 'Blocks sight inside'),
 R('cs_volt_spl', 'Volt SPL: chain ball', 'add', PW['volt'], 0.15, 20, 6, (0.1, 0.4), 'streak', 'sphere r0.3', 'crackle', L('#C77DFF', 1.5, 5, 'strobe'), 'Chains are fx_volt_arc ribbons to each target'),
 R('cs_volt_dph', 'Volt DPH: rail gun', 'add', PW['volt'], 0.3, 60, 1, (0.05, 0.3), 'streak', 'line along the shot', 'none; beam mesh 0.15 s', L('#F2E6FF', 5.0, 10, 'flash 0.1 s')),
 R('cs_volt_tch', 'Volt Twin-Cast heavy: Thunder Clap (6 m)', 'add', PW['volt'], 0.4, 120, 1, (0.1, 0.6), 'streak', 'ring r6', 'out', L('#F2E6FF', 8.0, 12, 'flash 0.1 s'), 'Plus fx_thrum_ring in volt ramp'),
 R('cs_aqua_spl', 'Aqua SPL: heal stream', 'mix', G['water'], 0.5, 60, 2, (0.05, 0.2), 'drop', 'line to the ally', 'stream 8 m/s'),
 R('cs_aqua_dph', 'Aqua DPH: wave', 'mix', G['water'], 1.2, 200, 1, (0.2, 0.8), 'puff', 'a 10 m arc', 'forward 6 m/s', None, 'Plus a wave mesh'),
 R('cs_thrum_dpl', 'Thrum DPL: 4 m pulse', 'add', PW['thrum'], 0.5, 3, 2, (0.5, 4.0), 'ring', 'point', 'grow'),
 R('cs_thrum_dph', 'Thrum DPH: shatter wave (cone)', 'add', PW['thrum'], 0.6, 40, 1, (0.1, 0.5), 'streak', 'cone 40 deg', 'out 10 m/s'),
 R('cs_draw_dph', 'Draw DPH: gravity well', 'shadow', PW['draw'], 0.8, 60, 1, (0.05, 0.5), 'streak', 'sphere r5, inward', 'to the centre 5 m/s', None, 'Core sphere mesh, black, violet rim'),
 R('cs_dawn_spl', 'Dawnlight SPL: light beam', 'add', PW['dawn'], 0.2, 30, 2, (0.05, 0.2), 'streak', 'beam line', 'beam mesh 0.2 s', L('#FFE296', 2.0, 6)),
 R('cs_dawn_dpl', 'Dawnlight DPL: Flash Step (5 m)', 'add', PW['dawn'], 0.3, 40, 2, (0.03, 0.1), 'dot', 'the path between', 'none, fade', None, 'Afterimage: 3 ghost meshes 0.1 s apart'),
 R('cs_shadow_step', 'Shadow step', 'shadow', PW['shadow'], 0.6, 30, 2, (0.1, 0.4), 'wisp', 'the two shadow pools', 'sink, rise', None, 'Broken trail of 5 dark spots (decals)'),
])

group('hit', 'Hit sparks and tells', 'Contact effects. No gore: people throw cloth and dust, never blood; thralls splash sludge. Tells follow the Enemy Tells Kit.', [
 R('hit_slash', 'Slash hit (cleaver, sword)', 'add', G['cream'], 0.12, 10, 8, (0.05, 0.3), 'streak', 'contact point', 'fan 90 deg along the cut, 6 m/s'),
 R('hit_pierce', 'Pierce / Jab hit (flechette, needle)', 'add', G['cream'], 0.1, 6, 8, (0.04, 0.2), 'streak', 'contact point', 'cone 25 deg along the thrust'),
 R('hit_blunt', 'Blunt hit (maul, fists)', 'add', G['cream'], 0.15, 3, 8, (0.2, 0.8), 'ring', 'contact point', 'grow', None, 'Plus 8 dust puffs (G.dust)'),
 R('hit_metal', 'On metal (armour, blade on blade)', 'add', G['metal'], 0.3, 20, 8, (0.02, 0.05), 'dot', 'contact point', 'burst 6 m/s, gravity -9.8, bounce', L('#ffd27a', 1.0, 2, 'flash 0.05 s')),
 R('hit_cloth', 'On a person (cloth, no blood)', 'mix', G['cloth'], 0.4, 8, 8, (0.03, 0.08), 'flake', 'contact point', 'burst 2 m/s, flutter'),
 R('hit_stone', 'On stone', 'mix', G['stone'], 0.6, 12, 8, (0.03, 0.1), 'shard', 'contact point', 'burst 4 m/s, gravity', None, 'Plus 4 dust puffs'),
 R('hit_wood', 'On wood', 'mix', G['wood'], 0.6, 10, 8, (0.03, 0.12), 'shard', 'contact point', 'burst 3 m/s, gravity, spin'),
 R('hit_sludge', 'On a thrall (sludge, not blood)', 'mix', G['sludge'], 0.5, 12, 8, (0.04, 0.12), 'drop', 'contact point', 'burst 3 m/s, gravity', None, 'Leaves a sludge decal 0.4 m, 10 s'),
 R('hit_parry', 'Perfect parry star', 'add', ('#ffffff', '#fff6d8', '#ffe8b0'), 0.2, 1, 2, (0.6, 1.0), 'star4', 'contact point', 'scale pop 0 to 1 in 0.05 s', L('#ffffff', 2.0, 3, 'flash 0.08 s'), 'Hit-stop 3 frames'),
 R('hit_block', 'Block', 'add', G['cream'], 0.15, 8, 4, (0.03, 0.1), 'dot', 'the guard', 'fan 60 deg back'),
 R('tell_windup', 'Windup glint (cream)', 'add', G['cream'], 0.35, 1, 8, (0.3, 0.5), 'star4', 'weapon tip', 'scale pop', None, 'Enemy Tells Kit #ffe8b0'),
 R('tell_peril', 'Perilous (crimson + head diamond)', 'add', G['crimson'], 0.5, 1, 4, (0.4, 0.6), 'diamond', 'over the head', 'scale pop, hold', L('#b0182c', 1.0, 3), 'Diamond is a billboard mesh; body edge glow crimson'),
 R('tell_broken', 'Posture broken (gold ring)', 'add', G['gold'], 2.2, 1, 6, (0.8, 1.2), 'ring_dash', 'feet', 'shrinks to 0.65 over 2.2 s'),
 R('hit_crush', 'Crushing blow', 'add', G['gold'], 0.4, 40, 2, (0.05, 0.6), 'streak', 'contact point', 'burst 8 m/s', L('#e8b850', 3.0, 5, 'flash 0.1 s'), 'Hit-stop 6 frames, camera kick'),
])

group('destroy', 'Destruction stages', 'Each breakable piece swaps meshes by stage and plays one effect at the swap (Open World Element Pieces).', [
 R('ds_wood_burning', 'Timber: whole to burning', 'add', PW['pyre'], 0.9, 60, 3, (0.3, 0.7), 'tongue', 'mesh surface', 'up', L('#ff9a40', 2.0, 7, 'fire'), 'Same as fx_fire_m/l by size; char decal spreads 0.2 m/s'),
 R('ds_wood_burnt', 'Timber: burning to burnt', 'mix', G['ash'], 3.0, 40, 3, (0.5, 1.5), 'puff', 'mesh volume', 'up 0.5 m/s', None, 'Swap to the burnt mesh at 70% smoke; embers 20 s'),
 R('ds_wood_broken', 'Timber: broken / collapse', 'mix', G['wood'], 1.2, 30, 3, (0.05, 0.3), 'shard', 'mesh volume', 'burst 3 m/s, gravity', None, 'Plus 12 dust puffs; 6 rigid planks stay 8 s'),
 R('ds_stone_crack', 'Stone wall: whole to cracked', 'mix', G['dust'], 0.8, 16, 4, (0.1, 0.4), 'puff', 'crack line', 'fall'),
 R('ds_stone_break', 'Stone wall: cracked to broken', 'mix', G['dust'], 2.0, 60, 2, (0.3, 1.5), 'puff', 'mesh volume', 'out 2 m/s, settle', None, 'Rubble mesh swap; 10 rigid chunks stay 10 s'),
 R('ds_glass', 'Glass shatters', 'mix', G['glass'], 0.8, 40, 3, (0.02, 0.12), 'shard', 'the pane', 'burst 3 m/s, gravity, spin', None, 'Glint band uses add 0.2 s'),
 R('ds_ice_melt', 'Ice melting', 'mix', G['water'], 1.0, 10, 4, (0.03, 0.06), 'drop', 'lower edge', 'drip', None, 'Mesh scales down 1%/s; puddle decal grows'),
 R('ds_fence_live', 'Metal fence goes live', 'add', PW['volt'], 0.1, 10, 4, (0.05, 0.2), 'streak', 'rails', 'ribbon jitter', L('#C77DFF', 1.0, 4, 'strobe')),
 R('ds_fence_brittle', 'Metal goes brittle (cold)', 'add', PW['hoar'], 1.2, 8, 4, (0.04, 0.08), 'star', 'rails', 'twinkle', None, 'Frost decal'),
 R('ds_fence_shatter', 'Brittle metal shatters', 'mix', ('#e8eef4', '#9aa0aa', '#5a5e68'), 0.6, 24, 2, (0.04, 0.2), 'shard', 'rails', 'burst 5 m/s, gravity'),
 R('ds_rope_cut', 'Rope bridge cut / burns through', 'mix', G['cloth'], 0.8, 12, 2, (0.03, 0.08), 'flake', 'the cut', 'fall'),
])

CAPS = {
 'lights': {'fire': 6, 'other_effect': 2, 'note': 'Per view. Fire lights follow the elements thread cap of 6; the nearest 6 fires get an OmniLight3D, the rest are glow only. Volt, Dawnlight, flashes and hand lights share 2 more, by priority: player hands, then nearest flash. No effect light casts shadows except in a boss arena (budget 3 shadowed lights).'},
 'particles_live_per_view': {'pc': 3000, 'split_pc': 1800, 'deck': 1500, 'note': 'Set GPUParticles3D.amount_ratio from the preset: 1.0 / 0.6 / 0.5 (Performance budget). Boss arenas double the per-effect inst caps, not the total.'},
 'gpu_ms': 1.5, 'overdraw_rule': 'No more than 4 layers of mix particles over one pixel at 1080p; big smoke uses fewer, larger quads.',
}
RULES = [
 'Every effect uses one of three shaders in tools/godot_vfx: vfx_band_add (light), vfx_band_mix (matter), vfx_band_shadow (Shadow and Draw). Copy them to res://vfx/.',
 'The toon band: three flat bands (core, mid, edge) cut from a soft mask texture at 0.66 and 0.33, soft_edge 0.03, no outlines. Over life the bands slide toward the core (life_shrink 0.5), so a puff reads as rings closing in, not a blur.',
 'Colours come only from the ramp listed per effect (core, mid, edge). Additive effects set glow_boost 1.6 so the Environment glow picks them up; matter effects stay at 1.0.',
 'Mask textures (shape): tongue, puff, dot, star, star4, streak, shard, flake, drop, ring, ring_dash, wisp, circle, diamond. 128 px, red channel only, one atlas.',
 'Use GPUParticles3D with a ParticleProcessMaterial: alpha curve 0 to 1 in the first 10%, 1 to 0 over the last 40% (it drives the bands); scale curve listed under motion.',
 'Pool every effect by its inst cap. When the cap is full, the oldest instance is recycled, never a new one made (no GC spikes).',
 'No gore anywhere: no blood colour in any ramp. People hit throw cloth and dust; thralls throw sludge.',
]

def main():
    here = os.path.dirname(os.path.abspath(__file__))
    data = dict(schemaVersion=1, status='DRAFT', source='Claude/art/VFX_build_spec_v1_OPTION.md', shaders=['vfx_band.gdshaderinc', 'vfx_band_add.gdshader', 'vfx_band_mix.gdshader', 'vfx_band_shadow.gdshader'], caps=CAPS, rules=RULES, groups=GROUPS)
    json.dump(data, open(os.path.join(here, '..', '..', 'data', 'vfx_spec_v1.json'), 'w'), indent=1)
    md = []
    for g in GROUPS:
        md.append(f"\n## {g['title']}\n\n{g['intro']}\n\n| id | Effect | Shader | Core / mid / edge | Life s | Amount | Max live | Size m | Mask | Emit | Motion | Light | Note |\n|---|---|---|---|---|---|---|---|---|---|---|---|---|")
        for r in g['rows']:
            lt = '-' if not r['light'] else f"{r['light']['color']} e{r['light']['energy']} r{r['light']['range']} {r['light']['flicker']}"
            md.append(f"| `{r['id']}` | {r['name']} | {r['shader']} | {' / '.join(r['ramp'])} | {r['life']} | {r['amount']} | {r['inst']} | {r['size'][0]}-{r['size'][1]} | {r['shape']} | {r['emit']} | {r['motion']} | {lt} | {r['note']} |")
    open(os.path.join(here, 'vfx_tables.md'), 'w').write('\n'.join(md) + '\n')
    print(sum(len(g['rows']) for g in GROUPS), 'effects')

if __name__ == '__main__':
    main()
