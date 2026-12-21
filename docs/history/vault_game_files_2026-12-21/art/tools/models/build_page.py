#!/usr/bin/env python3
"""Writes proxy_models.html (the renders page) from manifest.json. Usage: python3 build_page.py <models_dir> <out_html>"""
import sys, json, html
E = html.escape
def main(md, out):
    m = json.load(open(md + '/manifest.json')); n = sum(len(m.get(k, [])) for k in ('weapons', 'foes', 'cast', 'keepers', 'pieces', 'wildlife', 'bosses'))
    head = open(__file__.replace('build_page.py', '../kit/shadow_flame_src.html')).read().split('</style></head>')[0].replace('<title>Shadow Path and Veiled Flame</title>', '<title>Proxy Models</title>')
    head += '.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:12px}.grid .card{margin:0}img{width:100%;height:auto;display:block;border-radius:10px;background:#1c1e2a}.meta{font:12px "JetBrains Mono",monospace;color:var(--mute);margin-top:6px}.chips{display:flex;flex-wrap:wrap;gap:4px;margin-top:6px}.chips span{font:11px "JetBrains Mono",monospace;border:1px solid var(--line);border-radius:999px;padding:1px 7px;color:var(--mute)}</style></head>'
    b = [head, '<body><div class="wrap"><header><div class="eyebrow">Project Ramiris · Art · Low-poly proxy models v4 · DRAFT</div><h1>Proxy Models</h1>',
         f'<p class="lede">{n} Godot-ready glTF files to replace the greybox: 18 weapons at true size, nine Cult foe rigs, the player and main cast, the seven Keepers, {len([p for p in m["pieces"] if p["kit"] not in ("citadel", "openworld") and not p["kit"].startswith("lucendra")])} labyrinth and moon hall pieces, {len([p for p in m["pieces"] if p["kit"] == "openworld"])} open-world props, {len(m.get("wildlife", []))} animals, the Celestial puppet for all seven labyrinths and the false moon, {len([p for p in m["pieces"] if p["kit"].startswith("lucendra")])} Lucendra building pieces by material, the Citadel in pieces and put together, and {m["animations"]["count"]} animation clips on the player and foe rigs. Every file is made by script and passes the Khronos glTF validator with 0 errors and 0 warnings. The pictures are rendered from the .glb files themselves with the same three-band rule as the Godot shader.</p></header>',
         '<nav><a href="#use">Using them</a><a href="#anim">Player and foe clips</a><a href="#castanim">Cast, boss and Keeper clips</a><a href="#wildlife">Wildlife</a><a href="#props">Open-world props</a><a href="#lucendra">Lucendra</a><a href="#cast">Cast</a><a href="#keepers">Keepers</a><a href="#pieces">Level pieces</a><a href="#citadel">Citadel</a><a href="#weapons">Weapons</a><a href="#foes">Cult foes</a><a href="#files">Files</a></nav>',
         '<h2 id="use">Using them in Godot</h2><div class="card"><div class="spec">',
         '<div><b>Where</b>Project files <code>art/models/</code>: <code>weapons/</code>, <code>foes/</code>, <code>cast/</code>, <code>keepers/</code>, <code>pieces/</code>, <code>manifest.json</code>, <code>toon_band.gdshader</code>, <code>apply_toon.gd</code>. The same set zipped on Drive.</div>',
         '<div><b>Scale and axes</b>Metres, Y up, models face +Z (glTF). A character\'s left is +X. Feet and floors at Y = 0.</div>',
         '<div><b>Characters</b>Cast, Keepers and Cult foes are node trees with Godot humanoid bone names (Hips, Spine, Chest, Neck, Head, Left/Right UpperArm, LowerArm, Hand, UpperLeg, LowerLeg, Foot). Each part is its own mesh pivoted at its joint: pose nodes now, skin to a Skeleton3D later. Cast hands carry <code>RightHandGrip</code> and <code>LeftHandGrip</code> nodes: parent a weapon there with no offset.</div>',
         '<div><b>Weapons</b>Origin is the grip point, blade along +Y, edge to +X, child node <code>tip</code> for trails.</div>',
         '<div><b>Level pieces</b>Origin at the floor centre, sizes from the labyrinth kit tables on the 2 m grid. Moving parts (door leaves, gates, levers, switch blades, bridge decks, bells, tree halves) are child nodes pivoted where they turn. <code>extras.states</code> lists the states the build drives.</div>',
         '<div><b>Toon look</b>Materials are <code>toon_&lt;name&gt;</code>. Put <code>toon_band.gdshader</code> in <code>res://art/toon/</code> and set <code>apply_toon.gd</code> as the Import Script. Glowing parts (lamp heads, live crystals, glow stones, lit windows) carry glTF emission.</div></div>',
         '<p class="note">Proxies, not final art. Colours come from the cast, Keeper and labyrinth kits; heights from the cast sheet and enemy roster. Godot was not available in the art box, so the shader and import script have not been compiled.</p></div>']
    A = json.load(open(md + '/anim/clips.json'))
    b.append('<h2 id="anim">Animation clips</h2><div class="card"><div class="spec">'
             '<div><b>Files</b><code>anim/player_anims.glb</code> and <code>anim/&lt;foe&gt;_anims.glb</code>: the rig with its clips, which Godot imports into an AnimationPlayer. In the import dialog, save the animations out as an AnimationLibrary to share them. <code>anim/clips.json</code> lists every clip with its timing.</div>'
             '<div><b>How they were made</b>Player clips are the Player Moves Kit key poses at their 60 fps frames, solved onto the rig (spine lean, two-bone IK for hands and feet, the weapon hand turned to the weapon angle), then linear between keys. Foe clips use the Enemy Tells Kit poses.</div>'
             '<div><b>Tracks</b>A rotation track per bone, plus translation on <code>Hips</code> (crouch) and <code>Root</code> (root motion: dodge 1.0 m back, lunge 2.2 m, cleave 0.2 m). Rest pose is identity, so clips play on any rig with the same bone names. Hips height is per rig, so rebake for other heights.</div>'
             '<div><b>Names and events</b><code>PL_&lt;string&gt;_&lt;step&gt;_&lt;move&gt;</code>, <code>PL_dodge_back</code>, <code>PL_parry</code>, <code>PL_block</code>, <code>PL_finisher</code>, <code>PL_power_press</code>, <code>PL_ready_&lt;string&gt;</code> (loops); <code>EN_&lt;family&gt;_idle|windup|strike|perilous|broken|finisher</code>. Each clip carries its hit, tell-glint and window times in <code>clips.json</code> and in the glTF extras.</div></div>'
             '<p class="note">Foe windup lengths come from the built role cards where they exist (thrall 0.35 s, Pack Hunter 0.35 s, Warden 0.6 s, Hulk 0.9 s). Cultist 0.5 s, Handler 0.55 s, Adept 0.6 s, Skirler 0.45 s and Binder 0.55 s are guesses for the combat thread to tune. The strike pose and the mid-break sway are not drawn in the kit; they are new here.</p></div>')
    b.append('<h3 style="margin:18px 0 8px">Player</h3>')
    for g, t in (('slash', 'Street Cleaver string (Slash)'), ('pierce', 'Guard Flechette string (Pierce)'), ('jab', 'Shadow Needle string (Jab)'), ('blunt', 'Iron Maul string (Blunt, both hands)'), ('defence', 'Dodge, parry, block, finisher, power-hand press')):
        b.append(f'<div class="card"><div class="hd"><h3>{t}</h3><span class="tier">key frames read back from player_anims.glb</span></div><img loading="lazy" src="img/anim_player_{g}.png" alt="{t}: key frames"></div>')
    b.append('<div class="tw"><table><tr><th>Clip</th><th>Frames</th><th>Weapon</th><th>Hits (s)</th><th>Phases</th></tr>')
    for c in A['player']['clips']:
        hits = ', '.join(f'{t}' for e, t in c['events'] if e in ('hit', 'flash', 'block')) or '-'
        ph = '; '.join(f'{E(p[0])} {p[1]}-{p[2]}' for p in c['phases']) or 'loop'
        b.append(f'<tr><td><code>{c["clip"]}</code></td><td>{c["frames"]}</td><td>{c["weapon"]}</td><td>{hits}</td><td style="font-size:12px">{ph}</td></tr>')
    b.append('</table></div><h3 style="margin:18px 0 8px">Cult foes</h3>')
    for fam, f in A['foes'].items():
        b.append(f'<div class="card"><div class="hd"><h3>{fam.capitalize()}</h3><span class="tier">{f["file"]} · {len(f["clips"])} clips</span></div><img loading="lazy" src="img/anim_foe_{fam}.png" alt="{fam} windup, perilous, broken and finisher"></div>')
    AC = json.load(open(md + '/anim/clips_cast.json'))
    b.append('<h2 id="castanim">Cast, boss and Keeper clips</h2><div class="card"><div class="spec">'
             '<div><b>Companions</b><code>CP_&lt;name&gt;_stance</code> (loop), their signature attack, the move that leaves their mark (<code>mark_opened_up</code>, <code>mark_charged</code>, <code>mark_rattled</code>, <code>mark_wet</code>, <code>mark_held</code> events) and <code>CP_&lt;name&gt;_tandem_cue</code>, which opens the 0.8 s tandem window. Wade has eight silent gesture clips that match his HUD icons.</div>'
             '<div><b>Bosses</b><code>BS_cassius_*</code> (cuts, perilous thrust, Overtime raise, broken, kneel), <code>BS_wade_*</code> (the Bad-branch duel), <code>BS_puppet_*</code> (hang, beckon, catch, slack 2.2 s, thread cut, inhabited). The puppet threads have rotation tracks that keep them vertical; a cut thread scales to nothing.</div>'
             '<div><b>Keepers</b><code>KP_&lt;keeper&gt;_*</code>: each Keeper\'s signature moves from the Keeper Fight Looks kit. The King\'s Shadow also carries the player\'s Slash string, parry and dodge as <code>KP_shadow_mirror_*</code>, because it fights with your kit.</div>'
             '<div><b>Wildlife</b><code>WL_&lt;animal&gt;_idle, graze, walk, run, attack, hurt, fall</code>; the eagle has perch, glide and flap. Calcification after a fall is a material swap, no blood.</div></div>'
             '<p class="note">All the timings here are mine except the 2.2 s break window and the 0.8 s tandem window. Cassius and Wade use the knight\'s sword proxy until Cassius has his own blade. File list and every event time are in <code>anim/clips_cast.json</code>.</p></div>')
    for k, v in AC['sets'].items():
        b.append(f'<div class="card"><div class="hd"><h3>{E(k.replace("_", " ").capitalize())}</h3><span class="tier">{v["file"]} · {len(v["clips"])} clips</span></div><img loading="lazy" src="img/anim_{k}.png" alt="{E(k)} clips: key frames"></div>')
    b.append('<h2 id="wildlife">Wildlife</h2><p class="note">Living animals keep natural colours with no seams or strings, so they never read as Cult beasts. Bones reuse the humanoid names (front legs are the arm bones) plus Tail and Jaw, so the same import tools work. The Thunderhoof and Windstrider are charged fauna (canon names, looks DRAFT).</p><div class="card"><img src="img/wildlife_lineup.png" alt="Ten animals at one scale"></div><div class="grid">')
    for w in m['wildlife']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(w["name"])}</h3><span class="tier">{w["height_m"]} m tall · {w["tris"]} tris</span></div><img loading="lazy" src="img/t_{w["id"]}.png" alt="{E(w["name"])}"><p style="margin:8px 0 0;font-size:14px">{E(w["note"])}</p><div class="meta">wildlife/{w["id"]}.glb</div></div>')
    b.append('</div><h2 id="puppet">The Celestial puppet</h2>')
    for x in m['bosses']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(x["name"])}</h3><span class="tier">{x["height_m"]} m · {x["tris"]} tris</span></div><img src="img/t_{x["id"]}.png" alt="The puppet on its threads"><p style="margin:8px 0 0;font-size:14px">{E(x["note"])}</p><div class="meta">{x["file"]}</div></div>')
    b.append('<h2 id="props">Open-world props</h2><p class="note">Raider camp, storm crystal crates, fences, fountains, canal bridges and burnable grass and brush cards, with the states from the Open-World Element Pieces kit. Parts that burn, break or charge are named child nodes so the build can hide, drop or re-material them. Grass cards are crossed rows of flat blades, so they need no alpha texture.</p><div class="grid">')
    for p in [p for p in m['pieces'] if p['kit'] == 'openworld']:
        chips = ''.join(f'<span>{E(s)}</span>' for s in p['states']) + ''.join(f'<span>node: {E(x)}</span>' for x in p['movers'])
        b.append(f'<div class="card"><div class="hd"><h3 style="font-size:15px"><code>{p["id"]}</code></h3><span class="tier">{E(p["size"])} m</span></div><img loading="lazy" src="img/p_{p["id"]}.png" alt="{p["id"]}"><div class="chips">{chips}</div><p style="margin:6px 0 0;font-size:13px;color:var(--mute)">{E(p["note"])}</p><div class="meta">{p["tris"]} tris</div></div>')
    b.append('</div>')
    b.append('<h2 id="cast">The player and main cast</h2><div class="card"><img src="img/cast_lineup.png" alt="The cast side by side at one scale"></div>')
    for c in m['cast']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(c["name"])}</h3><span class="tier">{c["height_m"]} m · {c["tris"]} tris · weapon {E(str(c["default_weapon"]))}</span></div><img src="img/t_{c["id"]}.png" alt="{E(c["name"])}: front three-quarter, side and back"><p style="margin:8px 0 0;font-size:14px">{E(c["note"])}</p><div class="meta">cast/{c["id"]}.glb</div></div>')
    b.append('<h2 id="keepers">The seven Keepers</h2><div class="card"><img src="img/keepers_lineup.png" alt="The seven Keepers at one scale with a 1.75 m bar"></div>')
    for k in m['keepers']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(k["name"])}</h3><span class="tier">{k["power"]} · {k["height_m"]} m · {k["tris"]} tris</span></div><img src="img/t_{k["id"]}.png" alt="{E(k["name"])}: three views"><p style="margin:8px 0 0;font-size:14px">{E(k["note"])}</p><div class="meta">keepers/{k["id"]}.glb</div></div>')
    kits = [('hoarfrost', 'Hoarfrost labyrinth (HF_)'), ('volt', 'Stormheart, the Volt labyrinth (VL_)'), ('aqua', 'Azure Shallows, the Aqua labyrinth (AQ_)'), ('thrum', 'Ironroot, the Thrum labyrinth (TH_)'), ('draw', 'Deep Warren, the Draw labyrinth (DW_)'), ('dawn', 'Sunstone Waste, the Dawnlight labyrinth (DN_)'), ('moon', 'The false moon halls (MH_): black, pale and white stone')]
    b.append('<h2 id="pieces">Labyrinth pieces</h2>')
    for kit, title in kits:
        b.append(f'<h3 style="margin:18px 0 8px">{title}</h3><div class="grid">')
        for p in [p for p in m['pieces'] if p['kit'] == kit]:
            chips = ''.join(f'<span>{E(s)}</span>' for s in p['states']) + ''.join(f'<span>node: {E(x)}</span>' for x in p['movers'])
            b.append(f'<div class="card"><div class="hd"><h3 style="font-size:15px"><code>{p["id"]}</code></h3><span class="tier">{E(p["size"])} m</span></div><img loading="lazy" src="img/p_{p["id"]}.png" alt="{p["id"]}"><div class="chips">{chips}</div>{("<p style=\"margin:6px 0 0;font-size:13px;color:var(--mute)\">" + E(p["note"]) + "</p>") if p["note"] else ""}<div class="meta">{p["tris"]} tris</div></div>')
        b.append('</div>')
    b.append('<h2 id="lucendra">Lucendra building pieces</h2><p class="note">One storey of wall on a 3 m module (3.5 m tall, 0.4 m thick, face +Z) in each city wall material from the city plan palette: brick, timber (half-timber frame), plaster, sinter, basalt, slate, old stone and wood. Each comes plain, with a lit window, with a door (the leaf is a child node) and as a corner post. Roofs are 3 m slices of a 6 m deep building with gable ends, in slate, tile, thatch, copper and brass, plus flat. Trim: chimney, balcony, lamp post, stoop, market stall, Lumen Ring arcade bay.</p>')
    for kit in sorted({p['kit'] for p in m['pieces'] if p['kit'].startswith('lucendra')}, key=lambda k: (k in ('lucendra_roof', 'lucendra_trim', 'lucendra_market'), k)):
        b.append(f'<h3 style="margin:18px 0 8px">{kit.replace("lucendra_", "").capitalize()}</h3><div class="grid">')
        for p in [p for p in m['pieces'] if p['kit'] == kit]:
            chips = ''.join(f'<span>{E(s)}</span>' for s in p['states'] if s != 'none') + ''.join(f'<span>node: {E(x)}</span>' for x in p['movers'])
            b.append(f'<div class="card"><div class="hd"><h3 style="font-size:14px"><code>{p["id"]}</code></h3><span class="tier">{E(p["size"])} m</span></div><img loading="lazy" src="img/p_{p["id"]}.png" alt="{p["id"]}"><div class="chips">{chips}</div><div class="meta">{p["tris"]} tris</div></div>')
        b.append('</div>')
    b.append('<h2 id="citadel">The Citadel</h2><p class="note">The castle on the raised hill west of the city, in pale Inheritance stone, with the library and event halls. Its front half was never built, so the forecourt is footings, stub walls and raised columns. The pieces below are put together as <code>CT_citadel_assembled.glb</code>, gate facing the city.</p><div class="card"><img src="img/p_CT_citadel_assembled.png" alt="The Citadel assembled on its hill"></div><div class="grid">')
    for p in [p for p in m['pieces'] if p['kit'] == 'citadel' and p['id'] != 'CT_citadel_assembled']:
        b.append(f'<div class="card"><div class="hd"><h3 style="font-size:15px"><code>{p["id"]}</code></h3><span class="tier">{E(p["size"])}</span></div><img loading="lazy" src="img/p_{p["id"]}.png" alt="{p["id"]}"><div class="meta">{p["tris"]} tris</div></div>')
    b.append('</div><h2 id="weapons">Weapons to scale</h2><div class="card"><img src="img/weapons_lineup.png" alt="All 18 weapons against a metre scale"></div><div class="grid">')
    for w in m['weapons']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(w["name"])}</h3><span class="tier">{w["family"]}</span></div><img loading="lazy" src="img/w_{w["id"]}.png" alt="{E(w["name"])}"><div class="meta">{w["id"]}.glb · {w["length_m"]} m · {w["tris"]} tris</div></div>')
    b.append('</div><h2 id="foes">Cult foes</h2><div class="card"><img src="img/foes_lineup.png" alt="The nine Cult foe rigs at one scale"></div>')
    for f in m['foes']:
        b.append(f'<div class="card"><div class="hd"><h3>{E(f["name"])}</h3><span class="tier">{f["height_m"]} m · {f["tris"]} tris</span></div><img loading="lazy" src="img/f_{f["id"]}.png" alt="{E(f["name"])}"><p style="margin:8px 0 0;font-size:14px">{E(f["note"])}</p></div>')
    b.append('<h2 id="files">Files</h2><div class="tw"><table><tr><th>File</th><th>Tris</th><th>Size</th></tr>')
    for x in m['cast'] + m['keepers'] + m['pieces'] + m['weapons'] + m['foes'] + m['wildlife'] + m['bosses'] + [A['player']] + list(A['foes'].values()) + list(AC['sets'].values()):
        b.append(f'<tr><td><code>{x["file"]}</code></td><td>{x["tris"]}</td><td>{max(1, x["bytes"] // 1024)} KB</td></tr>')
    b.append('</table></div><footer>Made by script in Claude/art/tools/models/: build_all.py (everything), ramiris_models.py, cast_models.py, level_models.py, level_models2.py, anim_models.py and anim_cast.py (the clips), world_models.py (wildlife, puppet, open-world props), glb_kit.py (the glTF writer), render_all.py and render_anim.py (these pictures), build_page.py (this page). Names, sizes and looks are DRAFT.</footer></div></body></html>')
    open(out, 'w').write('\n'.join(b))
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])
