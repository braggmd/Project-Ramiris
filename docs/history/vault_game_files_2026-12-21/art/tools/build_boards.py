# Builds boards/ : one reference board per slice location, pulling the already-made concept art into one sheet each
import json, os, html, glob
from PIL import Image
E = html.escape
OUT = 'boards'; os.makedirs(OUT + '/img', exist_ok=True)
PACK = 'https://claude.ai/artifact/XRbiiWNfUcUrKsbPw2Lci1'
SRC = {  # source pages already published in the project
 'slice_places': ('Slice Places Sheet', 'https://claude.ai/artifact/LWd1cFAb3CtjSyD3RCijg8'),
 'slice_cast': ('Slice Cast Sheet', 'https://claude.ai/artifact/1SE6imUWVdu8zYBVo9AjTr'),
 'ramiris_slice_environments': ('Slice Environments', 'https://claude.ai/artifact/WL9EYf4rM8mMciNu8dVr2t'),
 'lumen_ring_crowds': ('Lumen Ring Crowds', 'https://claude.ai/artifact/4VB1VHp2rgysz19w6RTrt1'),
 'keepers_priests': ('Keepers and Priests', 'https://claude.ai/artifact/QYSZLszZjbreJ2f7e6kXEb'),
 'lucendra_landmarks': ('Lucendra Landmarks', 'https://claude.ai/artifact/MCEG9qFptLipzAH8PALmzb'),
 'labyrinth_gates': ('Labyrinth Gates', 'https://claude.ai/artifact/KFEJ5ttyRh99PJ7jn7opp7'),
 'ramiris_model_sheets': ('Model Sheets', 'https://claude.ai/artifact/9u9PU4kixucYELwgMm92vx'),
 'ramiris_bestiary': ('Bestiary', 'https://claude.ai/artifact/XQUAv4VbgwvPoukQrmMtLg'),
 'regions': ('Region Concepts', 'https://claude.ai/artifact/DFF7tT9GG1dUFVP1BHnQfb'),
 'pose': ('Slice Pose Sheets', 'https://claude.ai/artifact/1scH6Xs7vBKjK6nwjowd8H'),
 'portraits': ('Dialogue Portraits', 'https://claude.ai/artifact/Cg8NHt3smLeC7iRpxZzAPt'),
 'fx': ('Power Effects', 'https://claude.ai/artifact/1GoEBAn6kDgtQnEYkE9jTk'),
 'lumen_ring_options': ('Lumen Ring options', None), 'citadel_options': ('Citadel options', None), 'labyrinth_doors': ('Labyrinth doors', None),
 'lighting': ('Lighting Cards', 'https://claude.ai/artifact/LXo5J8Liw8cDfLGvqRm8bT'),
}
# caption lookup
CAP = {}
for f in glob.glob('cap/*/index.json'):
    for n, v in json.load(open(f)).items():
        for x in v['views']: CAP[f'{n}:{x["k"]}'] = ('cap/' + n + '/' + x['fn'], x['t'], x['d'])
for d in ['regions', 'pose', 'portraits', 'fx']:
    for i, x in enumerate(json.load(open(f'cap2d/{d}/index.json'))): CAP[f'{d}:{i}'] = (f'cap2d/{d}/' + x['fn'], x['cap'], '')
CAP['lighting:sheet'] = ('lighting_cards_sheet.jpg', 'Lighting cards', 'Dusk is the signature look; the cellars use their own lamp light')

def img(key, title=None, note=None, wide=False):
    src, t, d = CAP[key]
    page = key.split(':')[0]
    fn = key.replace(':', '__') + '.jpg'
    if not os.path.exists(f'{OUT}/img/{fn}'):
        im = Image.open(src).convert('RGB'); w = 1400 if wide else 1100
        if im.width > w: im = im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)
        im.save(f'{OUT}/img/{fn}', quality=80, optimize=True)
    return dict(fn=fn, t=title or t, d=note if note is not None else d, src=SRC.get(page, (page, None)), wide=wide)

B = []
def board(lid, name, when, brief, sw, assets, imgs): B.append(dict(id=lid, name=name, when=when, brief=brief, sw=sw, assets=assets, imgs=imgs))

board('L1', 'The family flat', 'Origin night, 0:00 · Loving family origin', [
 'Two small rooms under the eaves, about 10 × 8 m in all, 4 m to the ridge. Plaster walls, dark timber beams, one window looking out on the festival lamps.',
 'Warmth comes from the iron stove (the first echo of Pyre) and one table lamp. The window is the only cool light.',
 'A child-height world: the table and stools are what the child climbs, so keep their tops at 0.75 m and 0.45 m.'],
 ['#D8CCB4', '#655A48', '#2B2D3A', '#E8B060', '#D89040', '#9A5B43'], ['ENV_flat_shell', 'PR_flat_stove', 'PR_flat_table_set', 'NPC_family_parents'],
 [img('slice_places:flat', wide=True), img('ramiris_slice_environments:flat')])

board('L2', 'The Lumen Ring at the Festival', 'Festival, speech, Cascade and escape, 0:02 to 0:26 · teen job, 0:48', [
 'The chosen design: the Lamp Wheel plaza with the ancient Lumen pillar at its centre, inside the raised Halo ring (184 m across, 14 m up on arches). Eight spoke streets pass under the arches. The church is to the north and the main station to the south on one axis.',
 'Two layers: the pillar and the Halo are Inheritance (seamless pale stone, glowing). Everything else is Rebuilt brick, timber, slate and iron.',
 'Festival dressing: low stalls at the child climb height of 1.2 m, the Dais, the bell post, the cart with a crawl space, lantern strings. At the Cascade the grates burst and the lamp row goes dark down one side.',
 'Budget hot spot: the crowd. Follow the crowd LOD rule (full rig under 25 m, impostors beyond 60 m).'],
 ['#E8E2D2', '#8A4E3A', '#4A4E63', '#655A48', '#E8B060', '#6D6559'],
 ['LM_ring_pillar', 'LM_ring_halo', 'KT_ring_arcade', 'KT_street_house', 'PR_fest_stall', 'PR_fest_dais', 'PR_fest_cart_gap', 'PR_fest_bellpost', 'PR_lamp_post', 'PR_fest_lanterns', 'PR_street_grate', 'NPC_ring_folk', 'CR_crowd_kit', 'NPC_hooded_child'],
 [img('lumen_ring_options:v0', 'The chosen Lumen Ring: Lamp Wheel inside the Halo', 'Round arcade plaza with the Lumen pillar inside the raised Halo; eight spoke streets under the arches', wide=True),
  img('lucendra_landmarks:ring'), img('ramiris_slice_environments:plaza'), img('slice_places:festival'),
  img('lumen_ring_crowds:street'), img('lumen_ring_crowds:ages'), img('lumen_ring_crowds:jobs'), img('lumen_ring_crowds:districts'), img('lucendra_landmarks:quarters')])

board('L3', 'The Citadel stair', 'The first fight, 0:26', [
 'The Star Bastion beside the Council Hall (revised B). The stair runs up inside the bastion: stone flights with darker landings every sixth step, wrought iron rails, Guard banners in blue with gold trim, the gate arch at the top.',
 'Steps 0.17 m high and 0.32 m deep, flights 4 m wide. The fallen Guard\'s blade lies on a landing as the first pickup.',
 'Cascade night: lit only by wall lamps and the fires below. Wade and Katrina arrive here.'],
 ['#C7B99A', '#A89878', '#2B2D3A', '#2A4A7A', '#B8903A', '#E8B060'], ['KT_cit_stair', 'PR_cit_banner', 'PR_corpse_blade', 'NPC_wade', 'NPC_katrina', 'NPC_guard'],
 [img('ramiris_slice_environments:stair', wide=True), img('citadel_options:v0', 'The Citadel: Star Bastion beside the Council Hall', 'Revised B, the chosen design'), img('lucendra_landmarks:citadel'),
  img('regions:4'), img('regions:3'), img('ramiris_model_sheets:wade'), img('portraits:2'), img('portraits:5')])

board('L4', 'The overflow shelter', 'Lockdown, 0:30', [
 'A long brick hall under black iron arches, two rows of cots down the middle. Warm wall lamps over the doors of the households (Brin, Pell, Rook).',
 'Tovik\'s door, the night-only door, has the only cold blue lamp in the room. It must read from the far end of the hall.',
 'Crowded but calm: families on cots, an elder by the door. Use the crowd kit at lockdown, in plain clothes.'],
 ['#8A4E3A', '#2B2D3A', '#7A6A55', '#5D6A78', '#E8B060', '#96C4FF'], ['ENV_shelter_hall', 'PR_shelter_cot', 'PR_shelter_doors', 'NPC_household_heads', 'NPC_shelter_elder'],
 [img('slice_places:shelter', wide=True), img('slice_cast:v1'), img('portraits:11'), img('lumen_ring_crowds:ages')])

board('L5', 'Brin\'s Muster Stair and the teen job', 'The years and the Guard roll, 0:42 to 0:58', [
 'A broad civic stair up to a brick Guard post. Iron notice boards, no cloth. Training dummies in the yard for Brin\'s three frames (stance, dodge, parry).',
 'The teen job runs over the roofs: the street house kit\'s ridges, chimneys and gutters are the parkour route, so keep ledges at 1.2 m (child) and 2.4 m (teen high climb).',
 'The pay table and a food stall sit beside each other at the post. The crystal shrine (save, rest, Soul Level) is the first one the player meets and is reused everywhere.'],
 ['#8A4E3A', '#C7B99A', '#2B2D3A', '#2A4A7A', '#9AC8E0', '#E8B060'], ['KT_muster_stair', 'PR_training_set', 'PR_pay_table', 'LM_crystal_shrine', 'NPC_brin'],
 [img('slice_places:stair', wide=True), img('regions:5'), img('slice_cast:v1'), img('slice_cast:v6'), img('ramiris_model_sheets:teen'), img('pose:2', 'King\'s Guard pose sheet', 'Walk, idle, attack, hit, death')])

board('L6', 'The Warrenrow relief hall', 'The Almoner, 0:38', [
 'Warm and safe on purpose: three bread ovens glowing along one wall, two long loaf tables, blanket stacks. Low ceiling, brick and plaster.',
 'Ysolde Varn, the Almoner, remembers the child\'s name here. Her table is the focal point; light it from the ovens.'],
 ['#8A4E3A', '#D8CCB4', '#C8964E', '#5D6A78', '#FF9A50'], ['ENV_relief_hall', 'PR_hall_ovens', 'NPC_ysolde'],
 [img('slice_places:hall', wide=True), img('slice_cast:v2')])

board('L7', 'The First King\'s temple', 'The Awakening, 0:58', [
 'An open-roof colonnade of Inheritance stone: seamless, pale, no joints. The floor carries the Dawnlight seal with seven sockets, one per labyrinth (dark until powers are won).',
 'At the centre, a waist-high stone with a glowing hand mark. "Hand on the stone." A shaft of light falls through the open roof onto it.',
 'This is also the Dawnlight gate seen at the end of the game, so the floor seal must match the labyrinth gates page.'],
 ['#E8E2D2', '#FFE296', '#C7B99A', '#2B2D3A'], ['LM_temple_colonnade', 'PR_temple_seal', 'PR_temple_stone', 'NPC_temple_keeper'],
 [img('slice_places:temple', wide=True), img('labyrinth_gates:v6'), img('slice_cast:v3')])

board('L8', 'The rail, the city gate and the road to the Crowns', 'The road west, 1:02 to 1:07', [
 'A stone platform under a verdigris canopy and a short brick tram car. The city gate is an arch between two round towers.',
 'Out of the gate, the lamplit road winds up through the Verdant Crowns to the Aetherium Observatory\'s green copper dome. The Pyre gate is an iron oven door set in the rock below it: riveted, warm to the touch, ember seams glowing.',
 'First look at the open world, at dusk. No new verbs here, so the art carries the moment.'],
 ['#C7B99A', '#5F8C80', '#8A4E3A', '#2B2D3A', '#E0442A', '#FF7A2E'], ['KT_rail_platform', 'VH_tram_car', 'KT_city_gate', 'ENV_crowns_road', 'LM_observatory', 'LM_pyre_gate'],
 [img('slice_places:rail', wide=True), img('regions:0'), img('regions:1'), img('regions:2'), img('labyrinth_gates:v0'), img('labyrinth_doors:v0', 'The Ember Door under the Observatory', 'Labyrinth doors pass')])

board('L9', 'Labyrinth 1: the Lamp Cellars', 'Pyre, rooms 1 to 6, 1:07 to 1:34', [
 'Oil-dark caves under a buried sky: dark basalt walls, root masses and fibres, one lamp lit per room. Tight and underground.',
 'Room by room: r1 the Unlit Stair, r2 the Root Door (burnable, roof falls on a wrong burn), r3 the Oil Channel (fire travels), r4 the Cold Lamps with the cages (round, square, three-sided, a pair each) and the wax seals, r5 the Smoke Gallery with the tier-2 adept, r6 the Sealed Store (burn it or climb, blast crack).',
 'Puzzles read by shape, then colour. The lamps must read at 20 m in the dark band.',
 'Enemies here: Pack Hunters and Thralls (r3), the ward adept with a frost ward (r5).'],
 ['#2B2D3A', '#3A2A22', '#C8A868', '#7A6A58', '#E8B060', '#FF7A2E'],
 ['KT_cellar', 'PR_cellar_lamp', 'PR_root_door', 'PR_oil_channel', 'PR_cage_set', 'PR_wax_seal', 'PR_smoke_gallery', 'PR_sealed_store', 'EN_thrall', 'EN_handler', 'EN_pack_hunter', 'EN_ward_adept', 'NPC_echo'],
 [img('ramiris_slice_environments:pyre', wide=True), img('slice_places:cellar'), img('slice_places:cellar2'), img('slice_cast:v7'), img('slice_cast:v8'), img('slice_cast:v9'),
  img('ramiris_bestiary:tiers'), img('ramiris_bestiary:cult'), img('pose:4', 'Thrall pose sheet', 'Walk, idle, attack, hit, death'), img('fx:0', 'Pyre effects', 'Cast, hit, ward break, finisher, ultimate', wide=True)])

board('L10', 'The Keeper arena: the furnace hall', 'The Cinder Warden, 1:34 to 1:42', [
 'A round furnace hall with six braziers on the rim and a round vent in the ceiling that shows the buried dusk sky, dropping a ring of warm light on the floor.',
 'The Cinder Warden is a lamp-headed construct. It carries an adapting (tier 3) ward. In phase 2 it drinks the fire from the braziers, which glow brighter as they heal it, so the player has to switch to the blade.',
 'Braziers need three states: cold, lit, and feeding (a fire stream toward the Warden\'s head).'],
 ['#2B2D3A', '#3A2A22', '#E0442A', '#FF7A2E', '#E8B060', '#FFE296'], ['ENV_furnace_hall', 'PR_brazier', 'BS_cinder_warden'],
 [img('keepers_priests:cinder', wide=True), img('slice_places:cellar2'), img('fx:8', 'Ward shells', 'Tier 2 fixed and tier 3 adapting', wide=True)])

board('C', 'Cast and enemies (all locations)', 'Characters for the whole slice', [
 'Proportions: the locked blend of maquette and grounded people. Hard brows and jaw, slightly lean and tall, slightly large hands. Adults about 7 heads tall.',
 'Heights: adult player 1.79 m, teen 1.58 m, child about 1.15 m, Wade 1.97 m, Cassius 1.90 m.',
 'Wade: brown hair, blue eyes, small scars everywhere except the face, grey Cult tabard, a normal longsword. Cassius: silver hair.',
 'Faces: build the five portrait expressions as blend shapes for heroes and named NPCs.'],
 ['#D6AD8A', '#5D5141', '#9A5B43', '#2A4A7A', '#6A6A70', '#141016'],
 ['CH_player_child', 'CH_player_teen', 'NPC_wade', 'NPC_katrina', 'NPC_brin', 'NPC_cassius', 'EN_thrall', 'EN_handler', 'EN_pack_hunter', 'EN_ward_adept'],
 [img('slice_cast:v0', wide=True), img('ramiris_model_sheets:teen'), img('ramiris_model_sheets:adult'), img('ramiris_model_sheets:wade'), img('ramiris_model_sheets:cassius'),
  img('slice_cast:v5'), img('slice_cast:v4'), img('portraits:0'), img('portraits:3'),
  img('pose:0', 'Player pose sheet', 'Walk, idle, attack, hit, death'), img('pose:5', 'Wade pose sheet', 'Walk, idle, attack, hit, death'), img('pose:3', 'Cult rank and file pose sheet', ''), img('pose:1', 'Townsperson pose sheet', '')])

board('FX', 'Light and effects (all locations)', 'Shared looks', [
 'Lighting: dusk is the signature look for the Festival, the road and the Pyre gate. The cellars are lit only by their own lamps and fire. Godot values for each look are on the lighting cards.',
 'No blood: people wound with faint light; the Cult and Thralls with black goo. Death outside the city is a flash, then white stone in the same pose.'],
 ['#2D2F4D', '#C7735A', '#FFA868', '#9FB0E0', '#E9E5DC', '#141016'], [],
 [img('lighting:sheet', 'Lighting cards', 'Fourteen looks with colours and Godot sun and fog values', wide=True), img('fx:9', 'Calcification stages', 'Flash, then white stone in the same pose', wide=True)])

json.dump(B, open('boards_data.json', 'w'), indent=1)

def board_html(b):
    imgs = b['imgs']
    figs = ''.join(f'<figure class="{"wide" if i["wide"] else ""}"><img src="img/{i["fn"]}" alt="{E(i["t"])}" loading="lazy"><figcaption><b>{E(i["t"])}</b>{E(i["d"][:260])}<span class="src">From {(f"<a href=\"{i["src"][1]}\" target=\"_blank\" rel=\"noopener\">{E(i["src"][0])}</a>") if i["src"][1] else E(i["src"][0])}</span></figcaption></figure>' for i in imgs)
    sw = ''.join(f'<i style="background:{c}" title="{c}"></i>' for c in b['sw'])
    chips = ''.join(f'<code>{E(a)}</code>' for a in b['assets'])
    return f'''<section class="board" id="{b["id"]}"><div class="bh"><div><div class="lid">{b["id"]}</div><h2>{E(b["name"])}</h2><div class="when">{E(b["when"])}</div></div><div class="sw">{sw}</div></div>
<div class="brief"><ul>{"".join(f"<li>{E(x)}</li>" for x in b["brief"])}</ul>{f'<div class="chips"><span>Assets</span>{chips}</div>' if chips else ''}</div>
<div class="grid">{figs}</div></section>'''

nav = ''.join(f'<a href="#{b["id"]}">{b["id"]} · {E(b["name"].split(":")[0].replace("The ", ""))}</a>' for b in B)
PAGE = f'''<title>Slice Reference Boards</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cinzel:wght@700&family=Alegreya+Sans:wght@400;500;700&display=swap">
<style>
:root{{--bg:#efe7da;--fg:#2a2420;--mut:#6d6458;--line:#dccfbb;--acc:#9a5a1c;--chip:#e6dccb;--card:#f6f0e6;--disp:Cinzel,Georgia,serif;--body:"Alegreya Sans",system-ui,sans-serif}}
@media (prefers-color-scheme:dark){{:root:not([data-theme="light"]){{--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;--card:#1d1f29;color-scheme:dark}}}}
:root[data-theme="dark"]{{--bg:#15161d;--fg:#ece6da;--mut:#a9a294;--line:#33354a;--acc:#e8b060;--chip:#2a2c38;--card:#1d1f29;color-scheme:dark}}
*{{box-sizing:border-box}}
body{{margin:0;background:var(--bg);color:var(--fg);font:15px/1.5 var(--body)}}
.wrap{{max-width:1240px;margin:0 auto;padding-block:28px 60px;padding-left:max(16px,env(safe-area-inset-left,0px));padding-right:max(16px,env(safe-area-inset-right,0px))}}
.eyebrow{{font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:var(--acc)}}
h1{{font:700 32px/1.15 var(--disp);margin:4px 0 8px}} .lede{{color:var(--mut);max-width:82ch;margin:0}} .lede a{{color:var(--acc)}}
nav.jump{{display:flex;flex-wrap:wrap;gap:6px;margin:16px 0 0;position:sticky;top:0;background:var(--bg);padding:8px 0;z-index:2;border-bottom:1px solid var(--line)}}
nav.jump a{{background:var(--chip);border-radius:20px;padding:3px 11px;font-size:13px;color:var(--fg);text-decoration:none;white-space:nowrap}}
.board{{margin-top:34px;padding:18px;background:var(--card);border:1px solid var(--line);border-radius:12px;scroll-margin-top:60px}}
.bh{{display:flex;justify-content:space-between;align-items:flex-start;gap:16px;flex-wrap:wrap}}
.lid{{font:700 13px var(--body);color:var(--acc);letter-spacing:.06em}} h2{{font:700 24px/1.2 var(--disp);margin:0}} .when{{color:var(--mut);font-size:14px}}
.sw{{display:flex;gap:4px}} .sw i{{width:30px;height:30px;border-radius:5px;box-shadow:inset 0 0 0 1px #0002}}
.brief ul{{margin:10px 0 0;padding-left:20px;max-width:95ch}} .brief li{{margin-bottom:4px}}
.chips{{display:flex;flex-wrap:wrap;gap:5px;margin-top:10px;align-items:center}} .chips span{{font-size:12px;text-transform:uppercase;letter-spacing:.06em;color:var(--mut);margin-right:4px}}
.chips code{{font:12px ui-monospace,Menlo,monospace;background:var(--chip);padding:2px 7px;border-radius:4px}}
.grid{{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:14px;margin-top:16px}}
figure{{margin:0;min-width:0}} figure.wide{{grid-column:span 2}}
figure img{{display:block;width:100%;height:auto;border-radius:6px;background:#0001}}
figcaption{{font-size:13.5px;color:var(--mut);margin-top:6px}} figcaption b{{display:block;color:var(--fg)}} .src{{display:block;font-size:12px;margin-top:2px}} .src a{{color:var(--acc)}}
@media (max-width:860px){{.grid{{grid-template-columns:minmax(0,1fr)}} figure.wide{{grid-column:auto}}}}
</style>
<div class="wrap">
<div class="eyebrow">Draft · for 3D artists starting cold · vertical slice, Prologue to the Pyre Keeper</div>
<h1>Slice Reference Boards</h1>
<p class="lede">One board per slice location, pulling together the concept art already made: block-out views, cast, poses, effects and light. Each board opens with a short brief, its key colours and the asset ids to build. Budgets, the toon shader and naming are in the <a href="{PACK}" target="_blank" rel="noopener">Slice Production Pack</a>. The views are block-outs for shape, scale and light, not final detail. 1 unit = 1 m throughout.</p>
<nav class="jump">{nav}</nav>
{"".join(board_html(b) for b in B)}
</div>
'''
open(f'{OUT}/index.html', 'w').write(PAGE)
print(len(os.listdir(OUT + '/img')), 'images', sum(os.path.getsize(f'{OUT}/img/' + f) for f in os.listdir(OUT + '/img')) // 1024, 'KB')
