# Spoiler-safe devlog and social content calendar (coordinator relay 23:49Z, 12/02/2026).
#   python3 content_calendar.py   writes release/Devlog_and_social_calendar_v1_OPTION.md and release/social_calendar_v1.csv
# Twelve posts over about eight weeks counted from the first post (no dates: the launch plan, the title and the channels are Oriid's calls).
# Every post is tied to a slice scene or an art page, names its image or clip and its fallback, and carries a draft of the copy. The build checks each
# draft against the press kit's spoiler guard and against the claims the project has not decided (how the game is made, price, release date, voice,
# romance, native online co-op, hour counts), and against the length of the channel it is written for.
import csv, os, re, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.dirname(HERE); MIRROR = "/mnt/project-files/v9-plan"
SPOIL = re.compile(r"celestial|\bramiri\b|remiris|\bwade\b|vestal|veiled|moon gate|false moon|\bprison\b|rabbit folk|warrenkin|ending|ascen|hollow|nine hundred years dead|cult-made|first war|immortal|\bgap\b|\bgaps\b|katrina|keeper's|seventh", re.I)
CLAIMS = re.compile(r"\bAI\b|artificial intelligence|generated|voice act|voiced|voice-over|romance|online co-?op|\d+\s*hours|hours of|price|\$\d|€|£|release date|coming (in|on)|launches?\b|wishlist|early access|kickstarter|crowdfund|console|playstation|xbox|switch\b|nintendo|mobile", re.I)
BAD = [re.compile(r"\bcombo\b", re.I), re.compile(r",\s*not\s+\w+", re.I), re.compile(r"\bnot\s+\w+,\s*but\b", re.I), re.compile(r"\b(lamp[- ]?bearer|lamp shrine|favor|color)\b", re.I)]
LIMIT = {"short": 280, "mid": 500, "long": 1500}
POSTS = []
def post(n, when, kind, channels, size, title, tie, asset, fallback, copy, alt, tags, dep, owner, measure):
    for t in (copy, alt, title):
        assert not SPOIL.search(t), (n, SPOIL.search(t).group(0), t[:60])
        assert not CLAIMS.search(t), (n, CLAIMS.search(t).group(0), t[:60])
        assert not any(b.search(t) for b in BAD), (n, t[:60])
    assert len(copy) <= LIMIT[size], (n, len(copy), LIMIT[size])
    POSTS.append(dict(n=n, when=when, kind=kind, channels=channels, size=size, title=title, tie=tie, asset=asset, fallback=fallback, copy=copy, alt=alt, tags=tags, dep=dep, owner=owner, measure=measure))

post(1, "Week 1, Monday", "Announce", "Bluesky, X, Mastodon, Discord", "short", "Equinox night",
     "Slice scene sc_p_02 (the Ring at dusk). Art: `art/tools/lumen_ring_crowds.html`, `Art_style_honing_v1_OPTION.md`",
     "Steam screenshot 1: the Ring plaza at dusk, crowd and halo viaduct, no UI (status: Built)", "Concept grid `lumen_ring_crowds_grid.jpg` (Drive), cropped to the plaza",
     "Equinox night in Lucendra. The square is full, the lamps are lit, and a child is about to learn what the city keeps under its grates.\n\n[TITLE]: an action adventure about growing up in a city that remembers.\n\nMore soon.",
     "A wide dusk view of a crowded stone plaza ringed by arcades, with a tall pillar of cyan light at its centre and iron balconies full of people.", "#indiegame #actionadventure #screenshotsaturday",
     "Title, logo and the channel handles are Oriid's. If there is no title, post with the working name only if Oriid agrees.", "Claude copy; art thread crop; game thread capture", "Follows and replies. Nothing else yet.")
post(2, "Week 1, Thursday", "Art", "Bluesky, X, Mastodon", "short", "The look: a lamplit workshop",
     "Art honing doc `art/Art_style_honing_v1_OPTION.md`; page `art/tools/style_test.html`",
     "`style_round1_all.jpg` (Drive): one corner off the Lumen Ring, the same models in several lighting passes, with the locked pass marked", "Single frame of the locked pass from `style_test.html`",
     "We tested one street corner in several kinds of light before choosing a look.\n\nThe pick: a lamplit workshop. Hard light bands, no outlines, brass and walnut, and dusk on every street.\n\nWhich of these is yours?",
     "A grid of the same dusk street corner lit five different ways, brass lamps and brick houses, one frame outlined as the chosen look.", "#gamedev #pixelart #conceptart",
     "None: art is ready.", "Art thread", "Replies naming a favourite pass. Do not count likes as direction.")
post(3, "Week 2, Tuesday", "Devlog", "Steam news, project blog, Discord pin", "long", "A city that remembers",
     "Slice scenes sc_1_01 to sc_1_05 (households and the time skip); district data `data/world/districts`; art: `art/tools/city_viewer.html`",
     "City viewer fly-over, 12 seconds, Lumen Ring to Dustveil to Warrenrow (status: Built as a viewer page)", "Three stills of the viewer, one for each district named in the text",
     "Lucendra is a city of seven districts and five more areas, built on top of itself for nine centuries. The Lumen Ring is the old heart. Dustveil is a market by day and something else after dark. Warrenrow is crowded, kind and watched.\n\nThe city is not a backdrop. Households, districts, factions and the law all keep their own account of you. What a group sells you, what it says to you and which doors it opens all depend on how it has come to see you.\n\nThere is no score. The world is the scoreboard, and it does not tell you what it thinks. You find out when someone is glad to see you, or isn't.\n\nThis week we are showing the city from above. Next, we start walking around in it.",
     "A slow fly-over of a walled city on a hill at dusk, seven districts picked out in different lamp colours.", "#devlog #indiegame",
     "City viewer capture. Do not show the Old Castle spire or the ring tower in frame.", "Claude copy; game thread or art thread capture", "Steam news views; Discord replies.")
post(4, "Week 2, Friday", "Clip", "Bluesky, X, Mastodon, YouTube Shorts", "short", "The Dais",
     "Slice scene sc_p_03 (the speech); art: `slice_places.html`; Steam shot 3",
     "A 6 to 8 second silent loop: the grey figures standing on the balconies, the herald's horn lifting, cut before anything happens (status: Built)", "Still of the Dais with the balconies, from `slice_places.html`",
     "Every year the city gathers to thank a King for the peace.\n\nThis year someone is on the Dais who should not be.",
     "A stone Dais above a packed festival square, with figures in grey standing on the balconies.", "#indiegame #cinematic",
     "Game thread capture. The clip stops before the speech. Cassius's face and any line he speaks are held back.", "Game thread", "Completion rate of the loop; replies guessing who it is.")
post(5, "Week 3, Tuesday", "Clip", "Bluesky, X, Mastodon, YouTube Shorts", "short", "Embodiment",
     "Slice scene sc_1_07 (the Pyre Keeper's cellar); art: `ramiris_model_sheets.html` (embodiment auras)",
     "A 10 second clip: fire climbing the arms in the Keeper's cellar, then letting go (status: M5, not built)", "Pyre-only crop of `embodiment_auras_draft.jpg` (Drive); no other power in frame",
     "Hold a power long enough and it stops being something you do with your hands.\n\nEmbodiment: the power floods the whole body, and lasts exactly as long as you can pay for it.",
     "A figure in a stone cellar with orange fire spreading up both arms and across the shoulders.", "#indiegame #gamedev",
     "Needs the Pyre Embodiment in the build, or use the fallback concept crop. Do not show any power the slice does not teach.", "Game thread, then art thread", "Replies about powers; shares.")
post(6, "Week 3, Friday", "Devlog", "Steam news, project blog, Discord pin", "long", "Why your first power fails",
     "Slice level `pyre_blockout`; Steam shot 5; systems doc `Ward_tiers` (see `systems/`)",
     "Capture: a ward cracking on an adept, the colour of the ward visible and then gone (status: M2)", "Concept: `slice_cast.html` ward adept, two states side by side",
     "Some of the people you meet on the streets of Lucendra will not burn, freeze or shock. They wear a ward, a shell of one power, and a warded foe takes far less damage from anything else.\n\nThe ward shows as a colour on the foe. Two powers answer each ward. Hit it with one of those and it breaks. Your blade will wear any ward down, slowly, and a clean parry or a finisher breaks any of them at once.\n\nIt means a fight is a question before it is a fight. Which power do you hold that answers this one? Which one do you wish you held? Some foes go further. Their ward adapts, and comes back as something the power that broke it cannot answer.\n\nNothing in the game says any of this out loud. The first adept simply refuses to burn, and the next time you try something else.\n\nWe are keeping the rest of the table for you to find.",
     "Two panels of the same grey-robed adept: left, wrapped in a blue ring of light; right, the ring shattered.", "#devlog #gamedesign",
     "Do not publish the answer table; the post deliberately omits it.", "Claude copy; game thread capture", "Steam news views; whether replies guess the answers.")
post(7, "Week 4, Tuesday", "Clip", "Bluesky, X, Mastodon, YouTube Shorts", "short", "Two players, one city",
     "Co-op design `systems/Coop_and_split_screen_v1_OPTION.md`; Steam shot 9",
     "A 10 second GIF: one player on a roof, one in the street, the screen splitting and rejoining when they meet (status: Built)", "Two stills, split and joined, from the co-op prototype",
     "A second player can join from the couch at any safe moment. One screen. It splits when you wander apart and joins again when you meet.\n\nOne of you takes the roof. The other takes the street.",
     "A split screen: on the left a player on a rooftop at dusk, on the right a player in the street below, then both on one screen.", "#couchcoop #indiegame #splitscreen",
     "Say nothing about online co-op. Remote Play Together is not named in the post.", "Game thread", "Shares; replies asking about online play (answer from the FAQ).")
post(8, "Week 4, Friday", "Character", "Bluesky, X, Mastodon", "short", "A merchant who won't say",
     "Slice talk `a1_saiya_stall`; art: `cast_lineup.html` (Saiya, hooded merchant look only)",
     "Concept still: the cloaked merchant at her cart, hood up, crescent pin at the collar. Crop out any alternate form or wings", "Cast lineup crop, hooded look only, from the lineup page",
     "\"Everything's for sale. Some things cost more if you ask what they are.\"\n\nA merchant with a cloak, a cart and an answer for every question but one. She will not say where she is from.",
     "A hooded merchant behind a cart of crates at dusk, a gold crescent pin at her collar.", "#indiegame #characterdesign",
     "The line is a real in-game line. Use the hooded merchant look only. No backstory, no second form.", "Art thread crop; Claude copy", "Replies guessing her story. Do not confirm.")
post(9, "Week 5, Tuesday", "World", "Bluesky, X, Mastodon, YouTube Shorts", "short", "The Reach is burning",
     "Slice-adjacent region `endless_reach`; art `world_regions.html` (Endless Reach view); Steam shot 8",
     "A still or 8 second clip: smoke on the plain from a raided farm, a rider at the edge of frame (status: M6, not built)", "`world_regions.html` Endless Reach view, cropped. Do not show the edge or the south-east corner",
     "North-east of the city the Reach is a sea of grass, and the farms on it are burning.\n\nThey rebuild. They burn again. Until someone stops the people who light them.",
     "A golden grass plain at sunset with a column of smoke rising from a farmhouse and a rider on the horizon.", "#indiegame #openworld",
     "Needs the raider cycle in the build, or use the fallback. Keep the world map out of frame.", "Game thread or art thread", "Shares; questions about the open world (answer from the FAQ).")
post(10, "Week 5, Friday", "Devlog", "Steam news, project blog, Discord pin", "long", "No blood, full violence",
     "Content sheet `release/Content_rating_sheet_v1_OPTION.md`; art `Death_violence_and_the_scale_v1_OPTION.md` (story)",
     "A calm still: a wound glowing faintly on a weapon arm; a white stone figure standing in grass (status: art concept)", "Wildlife and bestiary page stills for the style, plus the edge storm view without the haven vista",
     "Combat in this game is frequent and it can be graphic. Blows land. Limbs come off. And there is no blood and no gore anywhere in it.\n\nWounds glow, faintly, in the colour of the power that made them. The dead outside the city whiten, from the skin inwards, into white stone.\n\nIt is a deliberate style and not a limit. A fight with a glowing wound reads from across a street, in the dark, in a split-screen corner.\n\nThere is a full content sheet for anyone who wants to check before they play. It lists what the game does, so nothing in it is a surprise.",
     "A weapon arm with a faint amber glow along a wound, and beside it a pale stone figure standing in long grass.", "#devlog #gamedev",
     "The content sheet must be published with or before this post. Do not show a dead person, only the stone figure.", "Claude copy; Oriid to approve; art thread image", "Steam news views; whether replies ask about the sheet.")
post(11, "Week 6, Tuesday", "Clip", "Bluesky, X, Mastodon, YouTube Shorts", "short", "Seven labyrinths",
     "Labyrinth gates art `art/tools/labyrinth_gates.html`; slice scene sc_1_07; Steam shot 7",
     "A 10 second clip: Rime Skate on a frozen floor in the Ice Dungeon (status: M5, not built)", "Gate views for the first two labyrinths only, from `labyrinth_gates.html`",
     "The First King left seven labyrinths.\n\nEach one teaches a power through its rooms, and tests a virtue without ever telling you which.\n\nThis is the second.",
     "A figure skating across a clear blue frozen floor in a vaulted ice hall.", "#indiegame #actionadventure",
     "Show only the first two labyrinths. Do not name or show the others.", "Game thread, then art thread", "Shares; guesses about the other five.")
post(12, "Week 7, Tuesday", "Devlog", "Steam news, project blog, Discord pin", "long", "A shelter that cannot be lost",
     "Slice scenes sc_1_01 and sc_1_04 (the shelter and the time skip); homes data `data/home`; art `slice_places.html`; Steam shot 10",
     "A quiet evening in the shelter: cots, a kitchen light, a window onto the city (status: M7)", "`slice_places.html` shelter view",
     "Most games let you buy a house. This one gives you a shelter first.\n\nThe shelter in Warrenrow is yours from the first night of the lockdown. It cannot be bought and it cannot be lost. It grows with the people in it: cots, then a kitchen and a bench, then a yard, then rooms for the people who stay.\n\nOther homes come in every decent-sized settlement, rented by the week, bought, or given, and what they ask in return is often trust. They keep your things in one place and let other people stay.\n\nThe people who live with you have work, moods and needs of their own. They bring in a little, cost a little, and remember who gave them a roof.\n\nIt is the quietest part of the game, and we are very fond of it.",
     "A small warm kitchen with cots in the next room and a window showing the lit rooftops of a city at dusk.", "#devlog #indiegame",
     "Needs a home interior in the build or use the fallback. Do not show Warrenrow's lower levels.", "Claude copy; game thread capture", "Steam news views; replies about homes (answer from the FAQ).")

# ---------------------------------------------------------------- asset safety table (every art page)
ASSETS = [
 ("city_viewer.html", "SAFE", "The city itself. Keep the Old Castle spire and the ring tower out of frame."),
 ("lucendra_landmarks.html", "SAFE", "Landmarks and districts. Check for the Old Castle spire before use."),
 ("lumen_ring_crowds.html", "SAFE", "The Ring and its crowds. Matches the Prologue."),
 ("lumen_ring_options.html", "SAFE", "Design options for the Ring."),
 ("style_test.html", "SAFE", "The locked look, one street corner."),
 ("slice_places.html", "SAFE", "Slice places: the Ring, the Dais, the escape streets, the shelter, the Pyre."),
 ("slice_cast.html", "CROP", "Hooded child, Thrall, ward adept are fine. The Handler and anything hinting at the Cult's inner ranks are held."),
 ("ramiris_slice_environments.html", "SAFE", "Slice environments."),
 ("ramiris_hud_menus.html", "SAFE", "HUD and menus, with [TITLE] as a stand-in."),
 ("ramiris_icons.html", "SAFE", "Icon sets. Crop out any item that names a plot object."),
 ("title_logo_round2.html", "HOLD", "Title is undecided. Do not post until Oriid picks one."),
 ("ramiris_wildlife.html", "SAFE", "Wildlife set."),
 ("ramiris_bestiary.html", "SAFE", "Tier 1 and 2 foes only."),
 ("world_regions.html", "CROP", "Crowns, Groves, Ice range, Reach, Shallows, Veil and the rotting band are fine. Hold the Peaks (hidden lights) and the haven-from-the-heights view."),
 ("labyrinth_gates.html", "CROP", "The first two gates only. The other five are held."),
 ("labyrinth_doors.html", "CROP", "The first two doors only."),
 ("labyrinth_interiors.html", "CROP", "Pyre and Hoarfrost only."),
 ("cast_lineup.html", "CROP", "The player, the hooded merchant, the Guard commander and Cassius on the Dais are fine. Hold Wade, the other companions' reveals and any alternate form."),
 ("ramiris_model_sheets.html", "CROP", "The player, the Guard and the first Embodiment (Pyre) only."),
 ("citadel_options.html", "SAFE", "Citadel design options, no reveals."),
 ("overtime_course.html", "HOLD", "The Act 4 outskirts run. Late story."),
 ("hybrids.html", "HOLD", "The five hybrids. Reveals the Cult's makers."),
 ("keepers_priests.html", "HOLD", "Which priest is which."),
 ("kings_hands.html", "HOLD", "The King's hands."),
 ("rabbit_folk_warren.html", "HOLD", "The Rabbit Folk's secret."),
 ("ring_tower_gate.html", "HOLD", "The ring tower is the moon gate."),
 ("moon_prison.html", "HOLD", "The false moon."),
 ("celestial_final_fight.html", "HOLD", "The final boss."),
 ("seven_endings.html", "HOLD", "Every ending."),
 ("tomb_moon_priests.html", "HOLD", "The tomb and the moon approach."),
 ("rebirth_creator.html", "HOLD", "New Game+."),
 ("remiris_light_body.html", "HOLD", "The light body."),
 ("romance_companions.html", "HOLD", "Romance is still open with Luna."),
 ("shadow_look.html", "HOLD", "The Shadow path."),
]
tool_dir = os.path.join(ROOT, "art", "tools")
listed = {a[0] for a in ASSETS}
missing = sorted(f for f in os.listdir(tool_dir) if f.endswith(".html") and f not in listed)
assert not missing, ("classify these art pages as SAFE, CROP or HOLD", missing)

# ---------------------------------------------------------------- write
head = ["n", "when", "kind", "channels", "title", "tie_to", "asset", "fallback", "copy", "alt_text", "tags", "depends_on", "owner", "measure"]
os.makedirs(os.path.join(ROOT, "release"), exist_ok=True)
with open(os.path.join(ROOT, "release", "social_calendar_v1.csv"), "w", newline="") as f:
    w = csv.writer(f); w.writerow(head)
    for p in POSTS: w.writerow([p["n"], p["when"], p["kind"], p["channels"], p["title"], p["tie"], p["asset"], p["fallback"], p["copy"], p["alt"], p["tags"], p["dep"], p["owner"], p["measure"]])
nd = sum(1 for p in POSTS if p["kind"] == "Devlog")
md = ["POSITION Devlog and social calendar v1 (Claude): OPTION, paper only, nothing published. Twelve spoiler-safe posts over about eight weeks, each tied to a slice scene or an art page, with an image or clip, a fallback, a draft of the copy and alt text. The title, the launch plan, every channel and every release decision are Oriid's. Luna owns final wording.", "",
      "# Devlog and social content calendar v1 (DRAFT)", "", "Claude · 2026-12-02. Data: `Claude/release/social_calendar_v1.csv`. Generated by `Claude/scripts/content_calendar.py`.", "",
      "## How to read it", "",
      "- **Weeks are counted from the first post.** There are no dates, because the title, the launch plan and the channels are Oriid's calls. Move the whole block to start when Oriid says go.",
      f"- **{len(POSTS)} posts:** {sum(1 for p in POSTS if p['kind'] != 'Devlog')} short posts and clips, and {nd} devlogs that go on Steam news and the project blog. About two a week for six weeks, then one.",
      "- **Every post is tied to something that exists.** Each cites a slice scene or an art page, the image or clip, and a fallback to use if the build is not ready by then. Clips marked M2, M5, M6 or M7 need that milestone in the build; the concept fallback is always safe to post instead.",
      "- **The copy is a draft in a plain voice.** Short, warm, nothing that sounds like an advert. `[TITLE]` is a stand-in.", "",
      "## Rules for every post", "",
      "1. **Nothing past Act 2, and nothing on the press kit's spoiler guard.** No Celestial, no false moon, no Wade, no Rabbit Folk, no map-edge gaps, no priest identities, no ending, no hint of what the Awakening grants beyond \"you can channel\".",
      "2. **Nothing Oriid has not decided.** How the game is made, the team, price, release date and platforms beyond \"PC and Steam Deck\" are not in any post. Voice acting, romance, native online co-op and hour counts are not promised either. If someone asks, answer from the FAQ's holding lines.",
      "3. **Both roads are shown evenly.** Mercy and ruthlessness are both real. No post picks one as the good ending, and none shows a score, because the game has none.",
      "4. **Screenshots:** no debug text, no placeholder boxes, subtitles on if someone speaks, and nothing off the safe list below.",
      "5. **Alt text on every image.** It is written here so it goes out with the post.",
      "6. **Do not name other games.** The team's references stay inside the team.", "",
      "## The twelve posts", ""]
for p in POSTS:
    md += [f"### {p['n']}. {p['title']} ({p['kind']}, {p['when']})", "",
           f"- **Channels:** {p['channels']}", f"- **Tied to:** {p['tie']}", f"- **Image or clip:** {p['asset']}", f"- **Fallback:** {p['fallback']}",
           f"- **Depends on:** {p['dep']}", f"- **Owner:** {p['owner']}", f"- **Watch:** {p['measure']}", f"- **Tags:** {p['tags']}", "",
           "**Copy (draft)**", ""] + ["> " + ln if ln else ">" for ln in p["copy"].split("\n")] + ["", f"**Alt text:** {p['alt']}", ""]
md += ["## Art pages: safe, crop or hold", "", "Every page in `Claude/art/tools/` is classified. The build fails if a new page is added without a row, so a spoiler cannot be posted by default.", "",
       "| Page | Use | Why |", "|---|---|---|"] + [f"| `{a}` | **{s}** | {r} |" for a, s, r in ASSETS] + ["",
       "## What I need from Oriid", "", "- **The title and logo**, and which accounts will post. Nothing goes out without them.",
       "- **Whether to post at all before a Steam page exists.** The first four posts work as a quiet announce. The devlogs assume a Steam news feed, so they can wait for the page.",
       "- **That the content sheet is published with or before post 10.** The post links to it.", "",
       "## Cadence and contingencies", "",
       "- **If a clip is late,** swap in its fallback. Do not hold the slot.",
       "- **If a post lands badly or spoils something,** the owner takes it down and tells Oriid. The copy never names a secret, so a clip is the only way a spoiler can slip out. Check the first and last second of every clip.",
       "- **After post 12,** one devlog a fortnight is enough. The topics worth saving are the districts one at a time, the first labyrinth's puzzle language, and the companions once the Steam page names them.",
       "- **Replies:** answer from the FAQ's holding lines, and never confirm a guess about the story."]
open(os.path.join(ROOT, "release", "Devlog_and_social_calendar_v1_OPTION.md"), "w").write("\n".join(md) + "\n")
if os.path.isdir(MIRROR + "/story"):
    shutil.copy(os.path.join(ROOT, "release", "Devlog_and_social_calendar_v1_OPTION.md"), MIRROR + "/story/"); shutil.copy(os.path.join(ROOT, "release", "social_calendar_v1.csv"), MIRROR + "/story/")
print(len(POSTS), "posts", nd, "devlogs", len(ASSETS), "art pages classified")
