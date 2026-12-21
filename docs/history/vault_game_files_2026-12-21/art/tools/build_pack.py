# Builds slice_production_pack.html: asset list + 3D style guide for the vertical slice (Prologue to the Pyre Keeper)
import json, html
E = html.escape

# ---------- budgets ----------
TIERS = [
 # class, examples, PC tris LOD0, Deck tris LOD0, LODs, texture PC, texture Deck, bones
 ("Hero character", "Player (child, teen), Wade, Brin, Katrina", "25k", "15k", "3 (50%, 25%)", "2048 albedo + 1024 mask", "1024 + 512", "90 (30 face)"),
 ("Named NPC", "Ysolde, temple keeper, lamp-tender, household heads, hooded child", "12k", "8k", "3", "1024", "512", "65 (12 face)"),
 ("Crowd NPC", "Festival crowd, shelter, city streets", "4k", "2.5k", "2 + impostor", "shared 1024 atlas", "shared 512 atlas", "35, no face"),
 ("Enemy, common", "Thrall, Handler, Pack Hunter", "8k to 10k", "5k to 6k", "3", "1024", "512", "55"),
 ("Enemy, warded", "Ward adept (tier 2)", "12k", "8k", "3", "1024 + ward shell", "512", "60"),
 ("Keeper boss", "Cinder Warden", "40k", "25k", "3", "2048 + emissive", "1024", "110"),
 ("Hero landmark", "Lumen pillar, Halo ring, Observatory dome, oven door, temple stone", "30k to 60k", "20k to 35k", "auto 4 + far impostor", "2048 (trim + unique)", "1024", "-"),
 ("Kit piece (modular)", "Arcade wall, stair flight, cellar wall, roof ridge", "0.5k to 3k", "same, fewer pieces placed", "auto", "shared trim sheets 2048", "1024", "-"),
 ("Prop, large", "Stall, cot row, oven, tram car, brazier", "2k to 8k", "1.5k to 5k", "auto", "shared atlas or 512 unique", "256", "-"),
 ("Prop, small", "Bell, wick, cup, ledger, blade", "0.2k to 1.5k", "0.2k to 1k", "auto, cull at 40 m", "shared atlas", "shared atlas", "-"),
]
FRAME = [
 ("Visible triangles per frame", "3.0 M", "1.2 M", "Festival plaza is the worst case"),
 ("Draw calls per view", "600 (festival 700)", "400 (festival 450)", "From the performance budget; plaza measured 330 to 410 after batching"),
 ("Draw calls, split-screen", "1,200", "700", "Co-op from the teen job only"),
 ("Skinned characters on screen", "60 full + impostors", "30 full + impostors", "Crowd rule below"),
 ("Dynamic lights per view", "32 omni (lamps)", "12 omni, rest baked/emissive", "Lamps beyond 25 m become emissive only"),
 ("Shadow-casting lights", "Sun + 4", "Sun + 1", "Lamps never cast shadows on Deck"),
 ("Texture memory", "2.5 GB", "1.2 GB", "VRAM measured 0.8 GB on the plaza bench (placeholder art)"),
 ("Target", "1080p High at 60 fps", "800p locked 40 fps (30 in split)", "Godot 4.7, Forward+"),
]

TEX = [
 ("Albedo", "T_<asset>_ALB", "sRGB, flat colour regions, no painted light or shadow, no AO baked in. The toon bands come from the shader."),
 ("Mask", "T_<asset>_MSK", "Linear. R = metal (brass and iron get a small hard highlight), G = band shift (pushes skin and cloth a band lighter), B = emissive mask, A = unused."),
 ("Emissive", "T_<asset>_EMI", "Only for lamps, ember seams, power glyphs and the Warden's head. Most assets use the mask B channel with a material colour instead."),
 ("Normal", "T_<asset>_NRM", "Avoid. Toon bands turn noisy normals into speckle. Allowed only for large stone and brick kits, at low strength (0.3), and never on faces."),
]

# ---------- assets ----------
# id, name, class, priority, where, notes
LOC = [
 ("L1", "The family flat", "Origin night, 0:00", [
  ("ENV_flat_shell", "Flat interior shell (two rooms under the eaves)", "Kit piece", "P1", "Plaster walls, timber beams, one window onto the festival"),
  ("PR_flat_stove", "Iron stove with fire glow", "Prop, large", "P1", "Emissive fire, the first Pyre echo"),
  ("PR_flat_table_set", "Table, three stools, bed, wool rug", "Prop, small", "P1", ""),
  ("NPC_family_parents", "Two parents (Loving family origin)", "Named NPC", "P1", "Crowd base bodies with unique heads"),
 ]),
 ("L2", "The Lumen Ring at the Festival, and the escape streets", "Festival, speech, Cascade, 0:02 to 0:26; teen job, 0:48", [
  ("LM_ring_pillar", "Lumen pillar (Inheritance light at the centre)", "Hero landmark", "P0", "Seamless pale stone, light at the top; the walk-toward light"),
  ("LM_ring_halo", "Halo viaduct ring, 184 m across, 14 m up", "Hero landmark", "P0", "Walkway on top, built as 16 repeating arch segments"),
  ("KT_ring_arcade", "Arcade kit: arch, shopfront, corner, stair", "Kit piece", "P0", "Brick and timber Rebuilt layer"),
  ("KT_street_house", "Street house kit: 3 widths, 2 to 4 floors, roof ridges, chimneys, gutters", "Kit piece", "P0", "Also the rooftop parkour route"),
  ("PR_fest_stall", "Market stall, three roof colours, a collapsed version", "Prop, large", "P0", "Low roofs at child climb height (1.2 m)"),
  ("PR_fest_dais", "The Dais and speaking stage", "Prop, large", "P0", ""),
  ("PR_fest_cart_gap", "Cart with crawl space beneath", "Prop, large", "P0", "Child hides here for the speech"),
  ("PR_fest_bellpost", "Bell post for the bell game, plus the alley bell", "Prop, small", "P0", "Bell must ring visibly (swing animation)"),
  ("PR_lamp_post", "Street lamp, lit and dark variants", "Prop, small", "P0", "Emissive glass; the lamp row goes dark down one side"),
  ("PR_fest_lanterns", "Festival lantern strings", "Prop, small", "P1", "Instanced; sway shader, no cloth sim"),
  ("PR_street_grate", "Sewer grate, closed and burst open", "Prop, small", "P0", "Thralls come up through these at the Cascade"),
  ("PR_fest_wick", "Lamp-tender's wick pole", "Prop, small", "P1", ""),
  ("NPC_ring_folk", "Eight Ring folk (lamp-tender, Guard, stall keepers)", "Named NPC", "P0", ""),
  ("CR_crowd_kit", "Crowd kit: 4 age stages, 6 jobs, district colour sets", "Crowd NPC", "P0", "See the Lumen Ring crowds page"),
  ("NPC_hooded_child", "The hooded child (face never shown)", "Named NPC", "P0", ""),
  ("NPC_cassius", "Cassius at the speech (silver hair)", "Hero character", "P0", "Cutscene only in the slice"),
 ]),
 ("L3", "The Citadel stair", "The first fight, 0:26", [
  ("KT_cit_stair", "Citadel stair kit: flight, landing, wrought rail, gate arch", "Kit piece", "P0", "Star Bastion design"),
  ("PR_cit_banner", "Guard banners (blue, gold trim)", "Prop, small", "P1", "Rigid, sway shader"),
  ("PR_corpse_blade", "Fallen Guard's blade (pickup)", "Prop, small", "P0", "The first weapon"),
  ("NPC_wade", "Wade (grey Cult tabard, longsword, scars off the face)", "Hero character", "P0", ""),
  ("NPC_katrina", "Katrina", "Hero character", "P0", ""),
  ("NPC_guard", "King's Guard (blue-grey cape)", "Named NPC", "P0", "Shared rig, three head swaps"),
 ]),
 ("L4", "The overflow shelter", "Lockdown, 0:30", [
  ("ENV_shelter_hall", "Brick hall under iron arches", "Kit piece", "P0", ""),
  ("PR_shelter_cot", "Cot (made and slept-in)", "Prop, large", "P0", "Instanced in two rows"),
  ("PR_shelter_doors", "Four household doors with lamps; Tovik's door has the only cold blue lamp", "Prop, large", "P0", ""),
  ("NPC_household_heads", "Brin, Pell, Rook, Tovik", "Named NPC", "P0", "Brin is the full household in the slice"),
  ("NPC_shelter_elder", "Shelter elder", "Named NPC", "P1", ""),
 ]),
 ("L5", "Brin's Muster Stair and the teen job", "The years and the Guard roll, 0:42 to 0:58", [
  ("KT_muster_stair", "Broad civic stair and brick Guard post", "Kit piece", "P0", "Iron notice boards, no cloth"),
  ("PR_training_set", "Training dummies, weapon rack", "Prop, large", "P1", ""),
  ("PR_pay_table", "Pay table and food stall", "Prop, large", "P0", "First wage and the first shop"),
  ("LM_crystal_shrine", "Crystal shrine (save, rest, Soul Level)", "Hero landmark", "P0", "Used across the whole game"),
  ("NPC_brin", "Brin Calder", "Hero character", "P0", "Three frames: stance, dodge, parry"),
 ]),
 ("L6", "The Warrenrow relief hall", "The Almoner, 0:38", [
  ("ENV_relief_hall", "Relief hall interior", "Kit piece", "P1", "Warm and safe on purpose"),
  ("PR_hall_ovens", "Three bread ovens, loaf tables, blanket stacks", "Prop, large", "P1", ""),
  ("NPC_ysolde", "Ysolde Varn, the Almoner", "Named NPC", "P0", ""),
 ]),
 ("L7", "The First King's temple", "The Awakening, 0:58", [
  ("LM_temple_colonnade", "Open-roof Inheritance colonnade", "Hero landmark", "P0", "Seamless pale stone, no joints"),
  ("PR_temple_seal", "Dawnlight floor seal with seven sockets", "Prop, large", "P0", "Sockets light as powers are won (later)"),
  ("PR_temple_stone", "Waist-high stone with the glowing hand mark", "Prop, large", "P0", "Emissive hand"),
  ("NPC_temple_keeper", "The temple keeper", "Named NPC", "P0", ""),
 ]),
 ("L8", "The rail, the city gate and the road to the Crowns", "The road west, 1:02", [
  ("KT_rail_platform", "Stone platform, verdigris canopy", "Kit piece", "P1", ""),
  ("VH_tram_car", "Short brick tram car", "Prop, large", "P1", "Animated doors, wheels"),
  ("KT_city_gate", "Gate arch between round towers", "Kit piece", "P1", ""),
  ("ENV_crowns_road", "Road, quarry terraces, Crowns terrain", "Kit piece", "P1", "Terrain plus 6 rock pieces"),
  ("LM_observatory", "Aetherium Observatory, green copper dome", "Hero landmark", "P1", "Seen from the road and the Pyre gate"),
  ("LM_pyre_gate", "Iron oven door in the rock (the Pyre gate)", "Hero landmark", "P0", "Riveted, warm, ember seams"),
 ]),
 ("L9", "Labyrinth 1: the Lamp Cellars (rooms 1 to 6)", "Pyre, 1:07 to 1:34", [
  ("KT_cellar", "Cellar stone kit: wall, floor, arch, stair, roots", "Kit piece", "P0", "Dark basalt, root mass and fibres"),
  ("PR_cellar_lamp", "Cellar lamp, cold and lit", "Prop, small", "P0", "The puzzle object; reads at 20 m"),
  ("PR_root_door", "Root door (burnable)", "Prop, large", "P0", "Burn states: whole, charring, gone"),
  ("PR_oil_channel", "Oil channel pieces", "Kit piece", "P0", "Fire travels along it (VFX)"),
  ("PR_cage_set", "r4 cages: round, square, three-sided, a pair each", "Prop, large", "P0", "Shapes carry the puzzle, colour-blind safe"),
  ("PR_wax_seal", "Door wax seals: grey, amber, running orange", "Prop, small", "P0", "Stamped with the cage shape"),
  ("PR_smoke_gallery", "Smoke gallery hangings and grates", "Kit piece", "P0", ""),
  ("PR_sealed_store", "Sealed store, burn and climb routes, blast crack", "Kit piece", "P0", ""),
  ("EN_thrall", "Thrall (goat-skull sludge body)", "Enemy, common", "P0", "Also the Cascade"),
  ("EN_handler", "Cult Handler", "Enemy, common", "P0", "Also the Cascade"),
  ("EN_pack_hunter", "Pack Hunter", "Enemy, common", "P0", "Also the stair"),
  ("EN_ward_adept", "Ward adept, tier 2, frost ward", "Enemy, warded", "P0", "Room 5"),
  ("NPC_echo", "The Echo (a figure of light)", "Named NPC", "P0", "Shader on the player body, no new mesh"),
 ]),
 ("L10", "The Keeper arena: the furnace hall", "The Cinder Warden, 1:34 to 1:42", [
  ("ENV_furnace_hall", "Round furnace hall with the ceiling vent", "Kit piece", "P0", "Vent shows the buried dusk sky"),
  ("PR_brazier", "Brazier, six, three states (cold, lit, feeding the Warden)", "Prop, large", "P0", ""),
  ("BS_cinder_warden", "The Cinder Warden, lamp-headed construct", "Keeper boss", "P0", "Adapting ward, phase 2 drinks fire"),
 ]),
]

ANIM = [
 ("Player, child", "P0", "idle, walk, run, sprint, crouch-sneak, crawl, climb 1.2 m, throw, use, pick up, hide-still breathing, grab and struggle, escape shove, fall, land, cower, talk idle"),
 ("Player, teen and adult", "P0", "all of the child set at adult size, plus light combo (3), heavy (2), parry, counter, dodge (4 ways), hit (front, back, heavy), wall-run, wall kick, high climb, mantle, cast Pyre (tap, hold, release), finisher Forge Fall, death into the calcify hold pose, sit, sleep on a cot, talk gestures (6)"),
 ("Wade", "P0", "idle, walk, head turn (the speech), longsword draw, overhead strike (cutscene), stand guard"),
 ("Brin", "P0", "idle, demonstrate stance, slow attack (teaching), parry and counter, talk gestures (4)"),
 ("Named NPCs (shared rig)", "P0", "idle (3), walk, talk gestures (6), kneel, sit, point, give item, sweep, vendor call"),
 ("Crowd (shared rig)", "P0", "idle (4), walk (2 speeds), cheer, clap, flee, cower, look up, child run and tag"),
 ("King's Guard", "P0", "idle, patrol walk, alert, attack, block, death (flash and stone)"),
 ("Thrall", "P0", "shamble, lurch run, sniff and turn to noise, grab, attack, hit, death (black goo)"),
 ("Handler", "P0", "walk, command gesture, attack, hit, death"),
 ("Pack Hunter", "P0", "prowl, run, rear tell, lunge, bite, staggered by a parry, hit, death"),
 ("Ward adept", "P0", "walk, cast frost, raise ward, ward cracks reaction, hit, death"),
 ("Cinder Warden", "P0", "idle, walk, slam, sweep, lamp-head flare, drink from a brazier (phase 2), stagger, receive the finisher, collapse"),
 ("Faces (heroes and named NPCs)", "P1", "blend shapes for neutral, glad, angry, afraid, hurt; blink; jaw open for speech. Matches the dialogue portraits"),
]

VFX = [
 ("Pyre cast, hit, ward break, finisher", "P0", "Power effects page: Pyre row"),
 ("Frost ward shell, tier 2, and its crack", "P0", "Power effects page: ward shells"),
 ("Adapting ward, tier 3 (Cinder Warden)", "P0", "Power effects page: ward shells"),
 ("Death flash and white-stone calcify", "P0", "Power effects page: calcification stages"),
 ("Wounds: faint light (people), black goo (Cult and Thralls)", "P0", "Pose sheets: hit frames"),
 ("Embodiment level 1, Pyre overflow", "P1", "Model sheets: embodiment"),
 ("Lamps, lanterns, ember seams, the Lumen pillar light", "P0", "Emissive materials plus glow, no particles"),
 ("Bell ring ripple (the noise lesson)", "P0", "One ring decal, 400 ms"),
 ("Sludge from the grates (Cascade)", "P0", "Mesh plus scrolling material"),
 ("Fire along the oil channel, root door burning", "P0", "Flipbook flames in toon bands"),
 ("Smoke gallery smoke (cover)", "P0", "Large soft cards, 3 band colours"),
 ("The Echo (light figure, one lamp ahead)", "P0", "Shader on the player mesh"),
 ("Awakening: hand mark glow and the vision", "P0", "Emissive plus a full-screen dusk wash"),
 ("Brazier fire, and the Warden drinking it", "P0", "Fire stream flipbook toward the head"),
 ("Parry spark, hit spark, dust on landing", "P1", "Shared small kit"),
]

def tbl(head, rows, cls=""):
    h = "".join(f"<th>{E(x)}</th>" for x in head)
    b = "".join("<tr>" + "".join(f"<td>{x}</td>" for x in r) + "</tr>" for r in rows)
    return f'<div class="tbl {cls}"><table><thead><tr>{h}</tr></thead><tbody>{b}</tbody></table></div>'

total = sum(len(a) for _, _, _, a in LOC)
p0 = sum(1 for _, _, _, a in LOC for x in a if x[3] == "P0")

asset_html = ""
for lid, name, when, items in LOC:
    rows = [(f"<code>{E(i)}</code>", E(n), E(c), f'<span class="pr {pr}">{pr}</span>', E(note)) for i, n, c, pr, note in items]
    asset_html += f'<h3 id="{lid}">{lid}. {E(name)}</h3><div class="when">{E(when)} · <a href="https://claude.ai/artifact/MkQB5oyFbkZjpLsW5hzdPU#{lid}" target="_blank" rel="noopener">reference board {lid}</a></div>' + tbl(["Id", "Asset", "Budget class", "Priority", "Notes"], rows)

SHADER = r'''shader_type spatial;
render_mode specular_disabled;

// Workshop toon: three flat bands, no outlines. DRAFT values, tune in the slice.
uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, hint_default_white;
uniform sampler2D mask_tex : hint_default_black;      // R metal, G band shift, B emissive
uniform vec4 emissive_color : source_color = vec4(1.0, 0.72, 0.4, 1.0);
uniform float emissive_energy = 1.5;

uniform float band_shadow : hint_range(0.0, 1.0) = 0.10;  // N.L below this is the shadow band
uniform float band_light  : hint_range(0.0, 1.0) = 0.55;  // N.L above this is the lit band
uniform float tone_shadow = 0.32;  // brightness of the shadow band (from the 70/160/255 ramp)
uniform float tone_mid    = 0.63;
uniform vec3 shadow_tint : source_color = vec3(0.62, 0.69, 0.88); // dusk ambient, from the lighting cards
uniform float metal_spot : hint_range(0.0, 1.0) = 0.93;  // brass and iron hard highlight threshold

varying float v_shift;
varying float v_metal;

void fragment() {
    vec4 m = texture(mask_tex, UV);
    ALBEDO = albedo.rgb * texture(albedo_tex, UV).rgb;
    EMISSION = emissive_color.rgb * emissive_energy * m.b;
    v_shift = m.g * 0.25;
    v_metal = m.r;
}

void light() {
    float ndl = dot(NORMAL, LIGHT) + v_shift;
    float lit = ndl * ATTENUATION;                       // ATTENUATION carries the shadow map
    float t = lit < band_shadow ? tone_shadow : (lit < band_light ? tone_mid : 1.0);
    vec3 tint = mix(shadow_tint, vec3(1.0), (t - tone_shadow) / (1.0 - tone_shadow));
    DIFFUSE_LIGHT += LIGHT_COLOR * t * tint / PI;        // check the /PI against the 4.7 docs
    float h = dot(normalize(LIGHT + VIEW), NORMAL);
    if (v_metal > 0.5 && h > metal_spot && lit > band_light) {
        SPECULAR_LIGHT += LIGHT_COLOR * 0.35 / PI;
    }
}'''

SHADER_PARAMS = [
 ("Light ramp", "70 / 160 / 255 (tone 0.32, 0.63, 1.0)", "Same 3-texel ramp as every concept viewer (MeshToonMaterial gradientMap). Shadow band starts at N·L 0.10, lit band at 0.55"),
 ("Outlines", "None", "Locked. No inverted hull, no edge post-process"),
 ("Shadow band colour", "Ambient tint, not black", "Dusk #9FB0E0, night #3A4070, midday #A8C0E0. Values per look on the lighting cards"),
 ("Specular", "Off, except a hard spot on metal", "Mask R. Brass and iron only. No specular on skin or cloth"),
 ("Rim light", "Off", "Kept for power effects and the Echo only, so they stand out"),
 ("Emissive", "Mask B times material colour", "Lamps 1.5, ember seams 2.0, Lumen pillar 3.0, power glyphs 2.5"),
 ("Sun (DirectionalLight3D)", "Dusk: elevation 4°, energy 0.9, colour #FFA868", "Shadows on, Blend Splits off, 3 splits PC, 2 Deck, max distance 120 m PC, 60 m Deck"),
 ("Shadow filter", "Hard-ish", "Soft Shadow Filter Quality: Low on PC, Hard on Deck, so the band edge stays crisp"),
 ("WorldEnvironment", "Ambient source Color, energy 0.35", "Ambient colour from the lighting card; Sky only for the background. SDFGI off, SSIL off, SSAO off (both), SSR off"),
 ("Glow", "On, threshold 0.9, intensity 0.6, bloom 0.05", "Only emissive lamps and powers cross the threshold"),
 ("Fog", "Depth fog, density from the card", "Dusk 0.01, rotting edge 0.04, the Hem 0.08. Volumetric fog off on Deck"),
 ("Tonemap", "Filmic, exposure 1.0, white 6", "Check against AgX in 4.7; keep whichever holds the band colours closest to the swatches"),
 ("Colour", "Flat albedo, no baked light", "Use the material palette below. Saturation is set by the lighting card, not the texture"),
]

PALETTE = [("Brick", "#8A4E3A"), ("Brick, dark", "#6E3E30"), ("Stone", "#C7B99A"), ("Slate roof", "#4A4E63"), ("Basalt, iron", "#2B2D3A"),
           ("Brass", "#967848"), ("Timber", "#655A48"), ("Plaster", "#D8CCB4"), ("Cellar floor", "#7A6A58"), ("Cobble", "#6D6559"),
           ("Cloth, wool", "#7A6A55"), ("Verdigris", "#5F8C80"), ("Inheritance stone", "#E8E2D2"), ("Lamp glow", "#E8B060"), ("Window glow", "#D89040"),
           ("Pyre glyph", "#FF7A2E"), ("Pyre rim", "#E0442A"), ("Calcified stone", "#E9E5DC"), ("Thrall goo", "#141016"), ("Guard blue", "#2A4A7A")]

NAMING = [
 ("Characters", "CH_ / NPC_ / CR_", "<code>NPC_brin</code>, <code>CH_player_teen</code>, <code>CR_crowd_adult_f_a</code>"),
 ("Enemies, bosses", "EN_ / BS_", "<code>EN_pack_hunter</code>, <code>BS_cinder_warden</code>"),
 ("Kits (modular)", "KT_<kit>_<piece>_<size>", "<code>KT_cellar_wall_4m</code>, <code>KT_ring_arcade_corner</code>"),
 ("Environment shells", "ENV_<place>", "<code>ENV_shelter_hall</code>"),
 ("Landmarks", "LM_<name>", "<code>LM_ring_pillar</code>"),
 ("Props", "PR_<place>_<name>_<variant>", "<code>PR_fest_stall_b</code>, <code>PR_lamp_post_dark</code>"),
 ("Vehicles", "VH_", "<code>VH_tram_car</code>"),
 ("Effects", "FX_<power or theme>_<name>", "<code>FX_pyre_cast</code>, <code>FX_ward_t2_crack</code>"),
 ("Animations", "<rig>@<action>", "<code>player_teen@parry</code>, <code>thrall@sniff</code>"),
 ("Textures", "T_<asset>_<ALB|MSK|EMI|NRM>", "<code>T_NPC_brin_ALB</code>"),
 ("Materials", "M_<asset or shared name>", "<code>M_toon_brick</code>, <code>M_toon_skin</code>"),
 ("Scenes", "same name as the asset, .tscn", "<code>EN_thrall.tscn</code> wraps <code>EN_thrall.glb</code>"),
]
FOLDERS = """res://art/
  characters/<id>/        EN_, BS_, CH_, NPC_  (.glb, .tscn, textures, LOD meshes)
  crowd/                  shared crowd rig, bodies, heads, atlas
  anim/<rig>/             animation libraries (.res) per rig
  env/<location>/         ENV_ shells and placed scenes, one folder per L1 to L10
  kits/<kit>/             KT_ pieces + trim sheets
  landmarks/<id>/         LM_
  props/<place>/          PR_
  fx/<power or theme>/    FX_ scenes, flipbooks, shaders
  shared/                 toon shader, ramp, palette atlas, materials (M_)
art_source/ (outside res://, ignored by Godot)  .blend files, high-poly, PSD"""

LOD = [
 ("Props and kit pieces", "Godot automatic mesh LOD on import (Generate LODs on). Threshold 1 px on PC, 2 px on Deck (project setting rendering/mesh_lod/lod_change/threshold_pixels)."),
 ("Characters", "Hand-made LOD1 at 50% and LOD2 at 25% as separate meshes, switched with visibility ranges: LOD0 under 12 m, LOD1 12 to 35 m, LOD2 beyond. Faces lose blend shapes at LOD1."),
 ("Crowds", "Full rig under 25 m; animation at 15 Hz from 25 to 60 m; a baked impostor card beyond 60 m. Never more than 30 skinned crowd members on Deck."),
 ("Buildings and districts", "Visibility ranges (HLOD): full kit under 120 m, one merged block mesh per street from 120 to 600 m, a skyline card beyond. Lit windows survive into the block mesh as emissive."),
 ("Landmarks", "Always visible. Four auto LODs plus a far impostor for the pillar and the Halo, so they read from anywhere in the city."),
 ("Shadows", "Small props stop casting shadows beyond 30 m (visibility range on a shadow-only copy, or cast_shadow off at LOD2). Crowd impostors never cast."),
 ("Lights", "Lamp OmniLight3D beyond 25 m (PC) or 12 m (Deck) fades out; the lamp's emissive glass stays."),
 ("Culling", "Occluder instances in the cellars and the Ring arcades. Each cellar room is its own scene, loaded one room ahead."),
]

RULES = [
 "Units: 1 unit = 1 m. +Y up, -Z forward. Export glTF 2.0 binary (.glb) from Blender with transforms applied; pivot at the feet or the base centre.",
 "Scale checks: adult 1.79 m, teen 1.58 m, child about 1.15 m, Wade 1.97 m, Cassius 1.90 m (model sheets). Child climb ledge 1.2 m, doors 2.2 m, stair step 0.17 m.",
 "Proportions: the locked blend of maquette and grounded people. Hard brows and jaw, slightly lean and tall, slightly large hands. About 7 heads tall for adults.",
 "Shapes over texture: big readable silhouettes, chamfered edges (2 to 4 cm bevels that catch the band), no fine surface noise.",
 "Two layers everywhere: Inheritance (seamless pale stone, no joints, rare) and Rebuilt (brick, timber, iron, brass). No decorative gears or goggles.",
 "Light is good: lamps are the warm counterweight in every scene. Every interior has at least one warm source the player can see.",
 "No blood. People wound with faint light; the Cult and Thralls with black goo. Death outside the city is a flash, then white stone in the same pose.",
 "Modesty: costumes cover; no lingering gore. Romance content is gesture, not exposure.",
 "Colour-blind safety: puzzles read by shape first (cages, seals), colour second.",
 "Steam Deck first for budgets: build to the Deck numbers, then add PC detail through LOD0 and texture size, never the other way round.",
]

def esc_lines(s): return E(s)

PAGE = f'''<title>Slice Production Pack</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cinzel:wght@700&family=Alegreya+Sans:wght@400;500;700&display=swap">
<style>
:root{{--bg:#efe7da;--fg:#2a2420;--mut:#6d6458;--line:#dccfbb;--acc:#9a5a1c;--chip:#e6dccb;--card:#f6f0e6;--disp:Cinzel,Georgia,serif;--body:"Alegreya Sans",system-ui,sans-serif;--p0:#a0482e;--p1:#9a7a2e;--p2:#6d6458}}
@media (prefers-color-scheme:dark){{:root:not([data-theme="light"]){{--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;--card:#1d1f29;--p0:#e0745a;--p1:#d8b050;--p2:#a9a294;color-scheme:dark}}}}
:root[data-theme="dark"]{{--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;--card:#1d1f29;--p0:#e0745a;--p1:#d8b050;--p2:#a9a294;color-scheme:dark}}
*{{box-sizing:border-box}}
body{{margin:0;background:var(--bg);color:var(--fg);font:15px/1.5 var(--body)}}
.wrap{{max-width:1180px;margin:0 auto;padding-block:28px 60px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px))}}
.eyebrow{{font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:var(--acc)}}
h1{{font:700 32px/1.15 var(--disp);margin:4px 0 8px;text-wrap:balance}}
h2{{font:700 22px/1.3 var(--disp);margin:40px 0 6px;padding-top:16px;border-top:1px solid var(--line)}}
h3{{font:700 17px/1.3 var(--body);margin:26px 0 2px}}
p{{max-width:78ch}} .lede{{color:var(--mut);max-width:80ch;margin:0}}
.when{{font-size:13px;color:var(--acc);margin-bottom:6px}}
.toc{{display:flex;flex-wrap:wrap;gap:6px;margin:16px 0 0}} .toc a{{background:var(--chip);border-radius:20px;padding:3px 11px;font-size:13px;color:var(--fg);text-decoration:none}}
.stats{{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:10px;margin-top:18px}}
.stats div{{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:10px 12px}} .stats b{{display:block;font:700 24px var(--disp);font-variant-numeric:tabular-nums}} .stats span{{font-size:13px;color:var(--mut)}}
@media (max-width:720px){{.stats{{grid-template-columns:repeat(2,minmax(0,1fr))}}}}
.tbl{{overflow-x:auto;margin-top:8px}} table{{width:100%;border-collapse:collapse;font-size:14px}}
th,td{{text-align:left;padding:6px 8px;border-bottom:1px solid var(--line);vertical-align:top}} th{{font-size:12px;letter-spacing:.05em;text-transform:uppercase;color:var(--mut);font-weight:700;white-space:nowrap}}
td code,li code{{font:12.5px ui-monospace,Menlo,monospace;color:var(--acc);white-space:nowrap}}
.pr{{display:inline-block;font:700 12px var(--body);padding:0 7px;border-radius:10px;color:#fff}} .pr.P0{{background:var(--p0)}} .pr.P1{{background:var(--p1)}} .pr.P2{{background:var(--p2)}}
pre{{background:var(--card);border:1px solid var(--line);border-radius:8px;padding:12px 14px;overflow-x:auto;font:12.5px/1.45 ui-monospace,Menlo,monospace}}
.sw{{display:grid;grid-template-columns:repeat(auto-fill,minmax(130px,1fr));gap:8px;margin-top:10px}} .sw div{{display:flex;align-items:center;gap:8px;font-size:13px}} .sw i{{width:28px;height:28px;border-radius:5px;flex:none;box-shadow:inset 0 0 0 1px #0002}} .sw small{{display:block;color:var(--mut);font:11.5px ui-monospace,Menlo,monospace}}
ul.rules{{max-width:85ch;padding-left:20px}} ul.rules li{{margin-bottom:5px}}
.note{{background:var(--card);border-left:3px solid var(--acc);padding:8px 12px;border-radius:4px;max-width:85ch;font-size:14px}}
</style>
<div class="wrap">
<div class="eyebrow">Draft · for 3D artists starting cold · Godot 4.7, Forward+</div>
<h1>Slice Production Pack</h1>
<p class="lede">Everything a 3D artist needs to build the vertical slice, from the first frame of the Prologue to the Pyre Keeper falling (about 100 minutes of play). It holds the asset list by location with priorities, budgets for PC and Steam Deck, the Workshop toon shader in Godot terms, naming and folders, and LOD rules. Reference boards for each location are on the <a href=\"https://claude.ai/artifact/MkQB5oyFbkZjpLsW5hzdPU\" target=\"_blank\" rel=\"noopener\">Slice Reference Boards</a> page. Every number here is a draft starting point until the first frame-time bench on real hardware.</p>
<div class="stats"><div><b>{total}</b><span>assets in the slice</span></div><div><b>{p0}</b><span>are P0 (the slice can't ship without them)</span></div><div><b>10</b><span>locations, L1 to L10</span></div><div><b>{len(ANIM)}</b><span>animation sets</span></div></div>
<div class="toc"><a href="#rules">Style rules</a><a href="#budgets">Budgets</a><a href="#shader">Toon shader</a><a href="#palette">Material palette</a><a href="#naming">Naming and folders</a><a href="#lod">LOD rules</a><a href="#assets">Asset list</a><a href="#anim">Animations</a><a href="#vfx">Effects</a><a href="#order">Build order</a></div>

<h2 id="rules">Style rules</h2>
<ul class="rules">{"".join(f"<li>{E(r)}</li>" for r in RULES)}</ul>

<h2 id="budgets">Budgets</h2>
<p class="lede">Per frame, from the performance budget (DRAFT targets, only draw calls measured so far):</p>
{tbl(["Budget", "PC (recommended, High)", "Steam Deck", "Notes"], [tuple(E(x) for x in r) for r in FRAME])}
<h3>Per asset class</h3>
{tbl(["Class", "Examples", "Tris LOD0, PC", "Tris LOD0, Deck", "LODs", "Textures, PC", "Textures, Deck", "Bones"], [tuple(E(x) for x in r) for r in TIERS])}
<h3>Texture maps</h3>
{tbl(["Map", "Name", "Rule"], [(E(a), f"<code>{E(b)}</code>", E(c)) for a, b, c in TEX])}
<p class="lede">Texel density: 256 px per metre on PC for characters and props, 512 for hero faces, 128 for kit trim sheets. Steam Deck imports at half size (a per-platform import override or texture size limit), not separate files. Compression: VRAM compressed (BPTC on PC, the same on Deck). Mipmaps on, except UI.</p>

<h2 id="shader">The Workshop toon shader in Godot terms</h2>
<p class="lede">One shared spatial shader for everything except effects. It reproduces the concept viewers, which all use a three-step ramp (70, 160, 255) with no outlines. Skin and cloth use the mask's band shift to sit one band lighter than stone at the same angle.</p>
{tbl(["Setting", "Value", "Notes"], [tuple(E(x) for x in r) for r in SHADER_PARAMS])}
<h3>Shader sketch (DRAFT, untested in 4.7)</h3>
<pre>{E(SHADER)}</pre>
<div class="note">The game thread should check two things in Godot 4.7 before artists rely on this: whether <code>DIFFUSE_LIGHT</code> still expects the divide by PI, and that the ambient light (energy 0.35) lifts the shadow band without washing out the three bands. The shadow band should never go to black, and the three tones should still read on the swatches.</div>

<h2 id="palette">Material palette</h2>
<p class="lede">Flat albedo colours already used across the concept viewers. Build a shared 256 × 256 palette atlas from these so props can share one material.</p>
<div class="sw">{"".join(f'<div><i style="background:{c}"></i><span>{E(n)}<small>{c}</small></span></div>' for n, c in PALETTE)}</div>

<h2 id="naming">Naming and folders</h2>
{tbl(["What", "Prefix", "Examples"], [(E(a), f"<code>{E(b)}</code>", c) for a, b, c in NAMING])}
<pre>{E(FOLDERS)}</pre>
<p class="lede">Lower case, underscores, no spaces. One asset per .glb, wrapped by a .tscn of the same name that adds collision, LOD visibility ranges and the shared material. Check this against the game repo's existing <code>res://</code> layout before the first import; the repo wins where it already has a rule.</p>

<h2 id="lod">LOD rules</h2>
{tbl(["What", "Rule"], [(f"<b>{E(a)}</b>", E(b)) for a, b in LOD])}

<h2 id="assets">Asset list by location</h2>
<p class="lede">P0 means the slice can't ship without it. P1 should be in the slice and can ship as a block-out. P2 is polish. Ids are the asset names to use in the project.</p>
{asset_html}

<h2 id="anim">Animations</h2>
{tbl(["Rig", "Priority", "Clips"], [(E(a), f'<span class="pr {b}">{b}</span>', E(c)) for a, b, c in ANIM])}
<p class="lede">Root motion on locomotion and attacks. 30 fps authoring, loops seamless. The slice pose sheets give the key poses for walk, idle, attack, hit and death for six of these rigs.</p>

<h2 id="vfx">Effects</h2>
{tbl(["Effect", "Priority", "Reference"], [(E(a), f'<span class="pr {b}">{b}</span>', E(c)) for a, b, c in VFX])}

<h2 id="order">Build order</h2>
<ol class="rules">
<li><b>Shared first:</b> the toon shader, palette atlas, the player rig (child and teen), the shared NPC and crowd rigs.</li>
<li><b>The Lamp Cellars and the Cinder Warden (L9, L10).</b> The largest missing piece in the slice spec, and the Keeper fight is already coded.</li>
<li><b>Enemies:</b> Thrall, Handler, Pack Hunter, ward adept. They appear in the Cascade, the stair and the cellars.</li>
<li><b>The Lumen Ring (L2):</b> pillar, Halo, arcade and house kits, stalls, the crowd kit. The heaviest location for budgets; bench it on the Deck early.</li>
<li><b>Small spaces:</b> the Citadel stair, the shelter, the Muster Stair and shrine, the temple (L3 to L7).</li>
<li><b>P1 spaces:</b> the family flat, the relief hall, the rail and the road to the Crowns (L1, L6, L8).</li>
</ol>
<p class="lede">Open questions for the game thread: the slice spec calls it the road west, while the places sheet labels the rail platform the north gate. The Pyre site is in the west Crowns on map v3, so the boards use the west.</p>
</div>
'''
open('slice_production_pack.html', 'w').write(PAGE)
json.dump({"locations": [{"id": l, "name": n, "when": w, "assets": [dict(zip(["id", "name", "class", "priority", "notes"], a)) for a in items]} for l, n, w, items in LOC],
           "animations": [dict(rig=a, priority=b, clips=c) for a, b, c in ANIM],
           "vfx": [dict(effect=a, priority=b, ref=c) for a, b, c in VFX],
           "tiers": [dict(zip(["class", "examples", "pc_tris", "deck_tris", "lods", "tex_pc", "tex_deck", "bones"], t)) for t in TIERS]},
          open('slice_asset_list.json', 'w'), indent=1)
print(total, p0)
